"""
Universal 3D Hub — Live Command Bridge Addon for Blender 4.2 – 5.x (Этап 4+)

Установка:
  Edit -> Preferences -> Add-ons -> Install from Disk -> Scripts/blender_live_addon.py
  Панель управления находится в 3D Viewport -> боковое меню N -> вкладка "3D Hub".

Возможности:
  - Поднимает локальный TCP JSON-сервер на 127.0.0.1:17346.
  - Безопасно выполняет bpy-скрипты и атомарные команды (inspect_scene, action) в главном потоке через bpy.app.timers.
  - Перед каждым выполнением принудительно создает шаг отката (bpy.ops.ed.undo_push).
"""

bl_info = {
    "name": "Universal 3D Hub Live Bridge",
    "author": "Universal 3D Hub",
    "version": (1, 5, 0),
    "blender": (4, 2, 0),
    "location": "View3D > Sidebar (N) > 3D Hub",
    "description": "Живой мост TCP для агента Blender 4.2–5.x из Universal 3D Hub (inspect_scene с аддонами/морфами/материалами/ключами, creative action, exec + Undo)",
    "category": "3D View",
}

import contextlib
import io
import json
import math
import os
import queue
import re
import socket
import sys
import tempfile
import threading
import time
import traceback

_SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if _SCRIPT_DIR and _SCRIPT_DIR not in sys.path:
    sys.path.insert(0, _SCRIPT_DIR)

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector
try:
    from mathutils.bvhtree import BVHTree
except Exception:
    BVHTree = None

try:
    import blender_ops_modeling as _modeling_ops
except Exception:
    _modeling_ops = None

HOST = "127.0.0.1"
DEFAULT_PORT = 17346

_server_socket = None
_server_thread = None
_running = False
_cmd_queue: "queue.Queue[tuple[dict, threading.Event, dict]]" = queue.Queue()
_state = {
    "connected": False,
    "port": DEFAULT_PORT,
    "last_command": "Ожидание команд...",
    "last_time": "-",
    "commands_count": 0,
}

_SUFFIX_RE = re.compile(r"\.\d{3,}$")


def _mark_command(label: str) -> None:
    _state["commands_count"] += 1
    _state["last_time"] = time.strftime("%H:%M:%S")
    _state["last_command"] = label


def _collect_enabled_addons() -> list[str]:
    addons = []
    with contextlib.suppress(Exception):
        for addon in bpy.context.preferences.addons:
            addons.append(str(addon.module))
    return sorted(addons)[:60]


def _collect_materials_summary(max_mats: int = 35) -> list[dict]:
    mats = []
    for mat in list(bpy.data.materials)[:max_mats]:
        info = {"name": mat.name, "useNodes": bool(mat.use_nodes), "textures": []}
        if mat.use_nodes and mat.node_tree:
            for node in mat.node_tree.nodes:
                if node.type == "TEX_IMAGE" and getattr(node, "image", None):
                    info["textures"].append(node.image.name)
                elif node.type == "BSDF_PRINCIPLED":
                    base_col = node.inputs.get("Base Color")
                    rough = node.inputs.get("Roughness")
                    metal = node.inputs.get("Metallic")
                    em_str = node.inputs.get("Emission Strength")
                    if base_col:
                        info["baseColor"] = [round(float(c), 3) for c in base_col.default_value[:4]]
                    if rough:
                        info["roughness"] = round(float(rough.default_value), 3)
                    if metal:
                        info["metallic"] = round(float(metal.default_value), 3)
                    if em_str:
                        info["emissionStrength"] = round(float(em_str.default_value), 3)
        mats.append(info)
    return mats


def _collect_actions_summary(max_actions: int = 20) -> list[dict]:
    items = []
    for act in list(bpy.data.actions)[:max_actions]:
        entry = {
            "name": act.name,
            "frameRange": [round(float(act.frame_range[0]), 2), round(float(act.frame_range[1]), 2)],
        }
        # Совместимость со старым API (fcurves) и новым Slotted Actions (Blender 4.4–5.x)
        with contextlib.suppress(Exception):
            if hasattr(act, "layers"):
                entry["layersCount"] = len(act.layers)
                entry["slotsCount"] = len(getattr(act, "slots", []))
            elif hasattr(act, "fcurves"):
                entry["fcurvesCount"] = len(act.fcurves)
        items.append(entry)
    return items


def _inspect_scene(payload: dict) -> dict:
    scene = bpy.context.scene
    active = bpy.context.active_object
    selected_names = [obj.name for obj in bpy.context.selected_objects[:20]]
    max_objects = int(payload.get("maxObjects", 60))

    objects_info = []
    mesh_count = 0
    armature_count = 0
    over_limit_meshes = []

    for obj in list(scene.objects)[:max_objects]:
        entry = {
            "name": obj.name,
            "type": obj.type,
            "parent": obj.parent.name if obj.parent else None,
            "visible": bool(obj.visible_get()),
            "location": [round(float(v), 4) for v in obj.location],
            "dimensions": [round(float(v), 4) for v in obj.dimensions],
            "modifiers": [f"{m.type}:{m.name}" for m in obj.modifiers[:10]],
        }
        if obj.animation_data and obj.animation_data.action:
            entry["activeAction"] = obj.animation_data.action.name

        if obj.type == "MESH" and obj.data is not None:
            mesh_count += 1
            mesh = obj.data
            max_inf = 0
            if len(obj.vertex_groups) > 0 and len(mesh.vertices) > 0:
                step = max(1, len(mesh.vertices) // 2000)
                for idx in range(0, len(mesh.vertices), step):
                    cnt = len(mesh.vertices[idx].groups)
                    if cnt > max_inf:
                        max_inf = cnt
            if max_inf > 4:
                over_limit_meshes.append(f"{obj.name}({max_inf})")

            entry["vertexCount"] = len(mesh.vertices)
            entry["polyCount"] = len(mesh.polygons)
            entry["uvLayers"] = [uv.name for uv in mesh.uv_layers]
            entry["materialSlots"] = [
                (slot.material.name if slot.material else "<Empty>")
                for slot in obj.material_slots[:20]
            ]
            entry["vertexGroupsCount"] = len(obj.vertex_groups)
            entry["sampleVertexGroups"] = [vg.name for vg in obj.vertex_groups[:25]]
            entry["maxBoneInfluencesSampled"] = max_inf
            if mesh.shape_keys:
                entry["shapeKeysCount"] = len(mesh.shape_keys.key_blocks)
                entry["shapeKeys"] = [
                    {"name": kb.name, "value": round(float(kb.value), 3)}
                    for kb in list(mesh.shape_keys.key_blocks)[:35]
                ]
            else:
                entry["shapeKeysCount"] = 0
        elif obj.type == "ARMATURE" and obj.data is not None:
            armature_count += 1
            bones = obj.data.bones
            has_root = "root" in bones
            root_at_origin = False
            if has_root:
                head = bones["root"].head_local
                root_at_origin = head.length < 0.001
            entry["boneCount"] = len(bones)
            entry["hasRootBone"] = has_root
            entry["rootAtOrigin"] = root_at_origin
            entry["sampleBones"] = [b.name for b in list(bones)[:40]]

        objects_info.append(entry)

    enabled_addons = _collect_enabled_addons()
    materials_summary = _collect_materials_summary()
    actions_summary = _collect_actions_summary()

    data = {
        "blenderVersion": bpy.app.version_string,
        "sceneName": scene.name,
        "unitSystem": scene.unit_settings.system,
        "unitScale": float(scene.unit_settings.scale_length),
        "fps": int(scene.render.fps),
        "frameCurrent": int(scene.frame_current),
        "frameRange": [int(scene.frame_start), int(scene.frame_end)],
        "activeObject": active.name if active else None,
        "selectedObjects": selected_names,
        "totalObjectsInScene": len(scene.objects),
        "meshCount": mesh_count,
        "armatureCount": armature_count,
        "meshesExceeding4BoneLimit": over_limit_meshes,
        "enabledAddons": enabled_addons,
        "materials": materials_summary,
        "actions": actions_summary,
        "objects": objects_info,
    }

    summary = (
        f"Blender {bpy.app.version_string}: объектов={len(scene.objects)} "
        f"(Mesh={mesh_count}, Armature={armature_count}), аддонов={len(enabled_addons)}, "
        f"материалов={len(materials_summary)}, экшенов={len(actions_summary)}, активный={data['activeObject']}"
    )
    if over_limit_meshes:
        summary += f", >4 весов: {', '.join(over_limit_meshes)}"

    _mark_command("inspect_scene")
    return {"ok": True, "output": summary, "error": "", "data": data}


def _resolve_target_meshes(target_name: str | None) -> list:
    if target_name:
        obj = bpy.data.objects.get(target_name)
        if obj and obj.type == "MESH":
            return [obj]
        return []
    selected = [o for o in bpy.context.selected_objects if o.type == "MESH"]
    if selected:
        return selected
    return [o for o in bpy.context.scene.objects if o.type == "MESH"]


def _run_structured_action(payload: dict) -> dict:
    action = str(payload.get("action", "")).strip().lower()
    if not action:
        return {"ok": False, "output": "", "error": "Не указано поле action."}

    with contextlib.suppress(Exception):
        bpy.ops.ed.undo_push(message=f"Universal3DHub Action: {action}")

    if action == "limit_weights_and_normalize":
        limit = int(payload.get("limit", 4))
        target_name = payload.get("target")
        meshes = _resolve_target_meshes(target_name)
        if not meshes:
            return {"ok": False, "output": "", "error": "Подходящие Mesh-объекты не найдены."}

        prev_active = bpy.context.view_layer.objects.active
        processed = []
        for obj in meshes:
            if len(obj.vertex_groups) == 0:
                continue
            bpy.ops.object.select_all(action="DESELECT")
            obj.select_set(True)
            bpy.context.view_layer.objects.active = obj
            with contextlib.suppress(Exception):
                if bpy.context.mode != "OBJECT":
                    bpy.ops.object.mode_set(mode="OBJECT")
            bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=limit)
            bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
            processed.append(obj.name)

        bpy.context.view_layer.objects.active = prev_active
        _mark_command(action)
        return {
            "ok": True,
            "output": f"Веса ограничены до <= {limit} и нормализованы на мешах: {', '.join(processed) or 'нет групп вершин'}.",
            "error": "",
            "data": {"processed": processed, "limit": limit},
        }

    if action == "cleanup_bone_suffixes":
        target_name = payload.get("target")
        meshes = _resolve_target_meshes(target_name)
        if not meshes:
            return {"ok": False, "output": "", "error": "Mesh-объекты не найдены."}

        renamed_count = 0
        merged_count = 0
        for obj in meshes:
            mesh = obj.data
            groups = list(obj.vertex_groups)
            for vg in groups:
                clean_name = _SUFFIX_RE.sub("", vg.name)
                if clean_name == vg.name:
                    continue
                existing = obj.vertex_groups.get(clean_name)
                if existing is None:
                    vg.name = clean_name
                    renamed_count += 1
                else:
                    src_idx = vg.index
                    for v in mesh.vertices:
                        for g in v.groups:
                            if g.group == src_idx and g.weight > 0.0:
                                existing.add([v.index], g.weight, "ADD")
                    obj.vertex_groups.remove(vg)
                    merged_count += 1

        _mark_command(action)
        return {
            "ok": True,
            "output": f"Очистка суффиксов (.001+): переименовано {renamed_count}, объединено {merged_count}.",
            "error": "",
            "data": {"renamed": renamed_count, "merged": merged_count},
        }

    if action == "ensure_uv1_lightmap":
        target_name = payload.get("target")
        meshes = _resolve_target_meshes(target_name)
        if not meshes:
            return {"ok": False, "output": "", "error": "Mesh-объекты не найдены."}

        created_uv1 = []
        for obj in meshes:
            uvs = obj.data.uv_layers
            if len(uvs) >= 2:
                continue
            uv_layer = uvs.new(name="UV1")
            uvs.active = uv_layer
            bpy.ops.object.select_all(action="DESELECT")
            obj.select_set(True)
            bpy.context.view_layer.objects.active = obj
            with contextlib.suppress(Exception):
                bpy.ops.object.mode_set(mode="EDIT")
                bpy.ops.mesh.select_all(action="SELECT")
                bpy.ops.uv.lightmap_pack(PREF_CONTEXT="ALL_FACES", PREF_PACK_IN_ONE=True, PREF_MARGIN_DIV=0.2)
                bpy.ops.object.mode_set(mode="OBJECT")
            created_uv1.append(obj.name)

        _mark_command(action)
        return {
            "ok": True,
            "output": f"Канал UV1 проверен/добавлен: {', '.join(created_uv1) if created_uv1 else 'у всех мешей уже есть >= 2 UV'}.",
            "error": "",
            "data": {"updatedMeshes": created_uv1},
        }

    if action == "import_fbx":
        fbx_path = str(payload.get("path", "")).strip()
        if not fbx_path or not os.path.exists(fbx_path):
            return {"ok": False, "output": "", "error": f"FBX-файл не найден: {fbx_path}"}

        bpy.ops.import_scene.fbx(
            filepath=fbx_path,
            use_anim=bool(payload.get("useAnim", True)),
            automatic_bone_orientation=False,
        )
        _mark_command(action)
        return {
            "ok": True,
            "output": f"FBX импортирован в Blender: {fbx_path}",
            "error": "",
            "data": {"importedPath": fbx_path, "totalObjects": len(bpy.context.scene.objects)},
        }

    if action in ("export_modkit_fbx", "export_ue5_fbx"):
        fbx_path = str(payload.get("path", "")).strip()
        if not fbx_path:
            return {"ok": False, "output": "", "error": "Не указан путь экспорта (path)."}

        os.makedirs(os.path.dirname(os.path.abspath(fbx_path)), exist_ok=True)
        bpy.ops.export_scene.fbx(
            filepath=fbx_path,
            use_selection=bool(payload.get("selectedOnly", False)),
            global_scale=1.0,
            apply_unit_scale=True,
            axis_forward="-Y",
            axis_up="Z",
            armature_nodetype="NULL",
            add_leaf_bones=False,
            mesh_smooth_type="FACE",
            use_mesh_modifiers=bool(payload.get("applyMeshModifiers", False)),
            bake_anim=bool(payload.get("bakeAnim", True)),
        )
        _mark_command(action)
        return {
            "ok": True,
            "output": f"FBX экспортирован по правилам UE5 / inZOI ModKit: {fbx_path}",
            "error": "",
            "data": {"exportedPath": fbx_path},
        }

    if action == "export_unity_fbx":
        fbx_path = str(payload.get("path", "")).strip()
        if not fbx_path:
            return {"ok": False, "output": "", "error": "Не указан путь экспорта (path)."}

        os.makedirs(os.path.dirname(os.path.abspath(fbx_path)), exist_ok=True)
        unit_scale = float(bpy.context.scene.unit_settings.scale_length)
        scale_val = 0.01 if abs(unit_scale - 0.01) < 1e-4 else float(payload.get("globalScale", 1.0))
        bpy.ops.export_scene.fbx(
            filepath=fbx_path,
            use_selection=bool(payload.get("selectedOnly", False)),
            global_scale=scale_val,
            apply_unit_scale=True,
            apply_scale_options="FBX_SCALE_UNITS",
            axis_forward="-Z",
            axis_up="Y",
            armature_nodetype="NULL",
            add_leaf_bones=False,
            mesh_smooth_type="FACE",
            use_mesh_modifiers=bool(payload.get("applyMeshModifiers", False)),
            bake_anim=bool(payload.get("bakeAnim", True)),
        )
        _mark_command(action)
        return {
            "ok": True,
            "output": f"FBX экспортирован для Unity (Y-Up, global_scale={scale_val}): {fbx_path}",
            "error": "",
            "data": {"exportedPath": fbx_path, "globalScale": scale_val},
        }

    if action == "list_addons":
        addons = _collect_enabled_addons()
        _mark_command(action)
        return {
            "ok": True,
            "output": f"Активных аддонов Blender: {len(addons)}",
            "error": "",
            "data": {"enabledAddons": addons},
        }

    if action == "set_shape_keys":
        target_name = payload.get("target")
        meshes = _resolve_target_meshes(target_name)
        if not meshes:
            return {"ok": False, "output": "", "error": "Целевой Mesh-объект не найден."}
        mesh_obj = meshes[0]
        if not mesh_obj.data.shape_keys:
            mesh_obj.shape_key_add(name="Basis", from_mix=False)

        shape_items = payload.get("shapes") or payload.get("shapeKeys") or {}
        if isinstance(shape_items, list):
            items_iter = [(str(x.get("name", "")), float(x.get("value", 0.0))) for x in shape_items if isinstance(x, dict)]
        elif isinstance(shape_items, dict):
            items_iter = [(str(k), float(v)) for k, v in shape_items.items()]
        else:
            s_name = str(payload.get("name", "")).strip()
            items_iter = [(s_name, float(payload.get("value", 1.0)))] if s_name else []

        if not items_iter:
            return {"ok": False, "output": "", "error": "Не указаны Shape Keys для изменения."}

        frame = payload.get("frame")
        applied = []
        missing = []
        for sk_name, sk_val in items_iter:
            kb = mesh_obj.data.shape_keys.key_blocks.get(sk_name)
            if kb is None:
                missing.append(sk_name)
                continue
            kb.value = sk_val
            if frame is not None:
                kb.keyframe_insert(data_path="value", frame=int(frame))
            applied.append(f"{sk_name}={sk_val}")

        _mark_command(action)
        return {
            "ok": True,
            "output": f"Shape Keys на {mesh_obj.name}: {', '.join(applied) or 'не найдены'}" + (f" (пропущено: {', '.join(missing)})" if missing else ""),
            "error": "",
            "data": {"mesh": mesh_obj.name, "applied": applied, "missing": missing},
        }

    if action == "pose_bone_keyframe":
        import math
        target_name = payload.get("target")
        arm_obj = bpy.data.objects.get(target_name) if target_name else None
        if arm_obj is None:
            arm_obj = bpy.context.active_object if (bpy.context.active_object and bpy.context.active_object.type == "ARMATURE") else next((o for o in bpy.context.scene.objects if o.type == "ARMATURE"), None)
        if arm_obj is None or arm_obj.type != "ARMATURE":
            return {"ok": False, "output": "", "error": "Арматура не найдена."}

        keyframes = payload.get("keyframes")
        if not isinstance(keyframes, list) or not keyframes:
            keyframes = [payload]

        bpy.ops.object.select_all(action="DESELECT")
        arm_obj.select_set(True)
        bpy.context.view_layer.objects.active = arm_obj
        bpy.ops.object.mode_set(mode="POSE")

        applied = []
        missing = []
        for kf in keyframes:
            bone_name = str(kf.get("bone", "")).strip()
            pbone = arm_obj.pose.bones.get(bone_name)
            if pbone is None:
                missing.append(bone_name)
                continue
            pbone.rotation_mode = "XYZ"
            if "rotationDeg" in kf and isinstance(kf["rotationDeg"], (list, tuple)) and len(kf["rotationDeg"]) == 3:
                pbone.rotation_euler = Euler([math.radians(float(a)) for a in kf["rotationDeg"]], "XYZ")
            if "location" in kf and isinstance(kf["location"], (list, tuple)) and len(kf["location"]) == 3:
                pbone.location = Vector([float(v) for v in kf["location"]])
            if "scale" in kf and isinstance(kf["scale"], (list, tuple)) and len(kf["scale"]) == 3:
                pbone.scale = Vector([float(v) for v in kf["scale"]])

            frame = kf.get("frame")
            if frame is not None:
                f_int = int(frame)
                bpy.context.scene.frame_set(f_int)
                if "rotationDeg" in kf:
                    pbone.keyframe_insert(data_path="rotation_euler", frame=f_int)
                if "location" in kf:
                    pbone.keyframe_insert(data_path="location", frame=f_int)
                if "scale" in kf:
                    pbone.keyframe_insert(data_path="scale", frame=f_int)
            applied.append(bone_name)

        _mark_command(action)
        return {
            "ok": True,
            "output": f"Поза/ключи обновлены на {arm_obj.name}: {', '.join(applied) or '0 костей'}" + (f" (не найдены: {', '.join(missing)})" if missing else ""),
            "error": "",
            "data": {"armature": arm_obj.name, "applied": applied, "missing": missing},
        }

    if action == "assign_pbr_material":
        mat_name = str(payload.get("material", "MI_Hub_Material")).strip()
        mat = bpy.data.materials.get(mat_name) or bpy.data.materials.new(name=mat_name)
        mat.use_nodes = True
        nt = mat.node_tree
        bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf is None:
            nt.nodes.clear()
            out_node = nt.nodes.new("ShaderNodeOutputMaterial")
            bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
            nt.links.new(bsdf.outputs["BSDF"], out_node.inputs["Surface"])

        if "baseColor" in payload and isinstance(payload["baseColor"], (list, tuple)) and len(payload["baseColor"]) >= 3:
            c = [float(x) for x in payload["baseColor"][:3]] + [float(payload["baseColor"][3]) if len(payload["baseColor"]) > 3 else 1.0]
            bsdf.inputs["Base Color"].default_value = c
        if "roughness" in payload and "Roughness" in bsdf.inputs:
            bsdf.inputs["Roughness"].default_value = float(payload["roughness"])
        if "metallic" in payload and "Metallic" in bsdf.inputs:
            bsdf.inputs["Metallic"].default_value = float(payload["metallic"])
        if "emissionColor" in payload and isinstance(payload["emissionColor"], (list, tuple)) and "Emission Color" in bsdf.inputs:
            ec = [float(x) for x in payload["emissionColor"][:3]] + [1.0]
            bsdf.inputs["Emission Color"].default_value = ec
        if "emissionStrength" in payload and "Emission Strength" in bsdf.inputs:
            bsdf.inputs["Emission Strength"].default_value = float(payload["emissionStrength"])
        if "specular" in payload:
            # Blender 4.0–5.x использует 'Specular IOR Level' вместо 'Specular'
            spec_sock = bsdf.inputs.get("Specular IOR Level") or bsdf.inputs.get("Specular")
            if spec_sock:
                spec_sock.default_value = float(payload["specular"])

        target_name = payload.get("target")
        if target_name:
            meshes = _resolve_target_meshes(target_name)
            if meshes:
                if len(meshes[0].data.materials) == 0:
                    meshes[0].data.materials.append(mat)
                else:
                    meshes[0].data.materials[0] = mat

        _mark_command(action)
        return {
            "ok": True,
            "output": f"Материал Principled BSDF обновлен: {mat.name}",
            "error": "",
            "data": {"material": mat.name},
        }

    if action == "pose_to_pose_ik" or action == "apply_foot_ik_contacts":
        return _apply_foot_ik_contacts(payload)

    if action in ("fit_clothing_cross_gen", "cross_gen_fit_clothing", "fit_cross_gen"):
        return _fit_clothing_cross_gen(payload)

    if action in ("create_primitive_part", "edit_mesh_bmesh", "add_or_apply_modifier"):
        global _modeling_ops
        if _modeling_ops is None:
            if _SCRIPT_DIR and _SCRIPT_DIR not in sys.path:
                sys.path.insert(0, _SCRIPT_DIR)
            import blender_ops_modeling as _modeling_ops
        fn = getattr(_modeling_ops, action)
        res = fn(payload)
        if res.get("ok"):
            _mark_command(action)
        return res

    if action == "render_qa_views":
        return _render_qa_views(payload)

    if action == "validate_scene_qa":
        return _validate_scene_qa(payload)

    return {"ok": False, "output": "", "error": f"Неизвестное действие Blender: {action}"}


def _find_bone_by_candidates(arm_obj, candidates: tuple[str, ...]):
    pbones = arm_obj.pose.bones
    for name in candidates:
        if name in pbones:
            return pbones[name]

    lower_map = {pb.name.lower(): pb for pb in pbones}
    for name in candidates:
        hit = lower_map.get(name.lower())
        if hit is not None:
            return hit

    stripped_map = {_SUFFIX_RE.sub("", pb.name).lower(): pb for pb in pbones}
    for name in candidates:
        hit = stripped_map.get(name.lower())
        if hit is not None:
            return hit
    return None


def _resolve_leg_chains(arm_obj) -> dict:
    pelvis = _find_bone_by_candidates(arm_obj, ("pelvis", "hip", "hips", "root_motion", "spine_00"))
    left = {
        "side": "left",
        "thigh": _find_bone_by_candidates(arm_obj, ("thigh_l", "lThighBend", "lThigh", "l_thigh", "LeftUpperLeg", "LeftUpLeg", "thigh.L", "Thigh_L")),
        "shin": _find_bone_by_candidates(arm_obj, ("calf_l", "lShin", "l_shin", "LeftLowerLeg", "LeftLeg", "shin.L", "Calf_L")),
        "foot": _find_bone_by_candidates(arm_obj, ("foot_l", "lFoot", "l_foot", "LeftFoot", "foot.L", "Foot_L")),
        "toe": _find_bone_by_candidates(arm_obj, ("ball_l", "lToe", "l_toes", "LeftToes", "toe.L", "Ball_L")),
    }
    right = {
        "side": "right",
        "thigh": _find_bone_by_candidates(arm_obj, ("thigh_r", "rThighBend", "rThigh", "r_thigh", "RightUpperLeg", "RightUpLeg", "thigh.R", "Thigh_R")),
        "shin": _find_bone_by_candidates(arm_obj, ("calf_r", "rShin", "r_shin", "RightLowerLeg", "RightLeg", "shin.R", "Calf_R")),
        "foot": _find_bone_by_candidates(arm_obj, ("foot_r", "rFoot", "r_foot", "RightFoot", "foot.R", "Foot_R")),
        "toe": _find_bone_by_candidates(arm_obj, ("ball_r", "rToe", "r_toes", "RightToes", "toe.R", "Ball_R")),
    }

    skeleton_type = "Custom"
    if left["thigh"] and left["thigh"].name == "thigh_l":
        skeleton_type = "InzoiBase/UE5"
    elif left["thigh"] and left["thigh"].name in ("lThighBend", "lThigh", "l_thigh"):
        skeleton_type = "Genesis/DAZ"
    elif left["thigh"] and left["thigh"].name == "LeftUpperLeg":
        skeleton_type = "UnityHumanoid"
    elif left["thigh"] and left["thigh"].name == "thigh.L":
        skeleton_type = "Rigify"

    return {
        "skeletonType": skeleton_type,
        "pelvis": pelvis,
        "left": left,
        "right": right,
    }


def _collect_action_keyframe_frames(arm_obj) -> list[int]:
    frames = set()
    ad = getattr(arm_obj, "animation_data", None)
    act = ad.action if ad else None
    if act is not None:
        # Blender 4.4–5.2 Slotted Actions API
        if hasattr(act, "layers"):
            for layer in act.layers:
                for strip in getattr(layer, "strips", []):
                    for bag in getattr(strip, "channelbags", []):
                        for fc in getattr(bag, "fcurves", []):
                            for kp in getattr(fc, "keyframe_points", []):
                                frames.add(int(round(float(kp.co[0]))))
        if hasattr(act, "fcurves"):
            for fc in act.fcurves:
                for kp in getattr(fc, "keyframe_points", []):
                    frames.add(int(round(float(kp.co[0]))))
    if not frames:
        frames.add(int(bpy.context.scene.frame_current))
    return sorted(frames)


def _estimate_character_mesh_z_bounds(arm_obj) -> tuple[float | None, float | None]:
    min_z = None
    max_z = None
    for obj in bpy.context.scene.objects:
        if obj.type != "MESH" or obj.data is None:
            continue
        bound_to_arm = obj.parent == arm_obj or any(
            m.type == "ARMATURE" and m.object == arm_obj for m in obj.modifiers
        )
        if not bound_to_arm:
            continue
        with contextlib.suppress(Exception):
            for corner in obj.bound_box:
                wpt = obj.matrix_world @ Vector(corner)
                if math.isfinite(float(wpt.z)):
                    z_val = float(wpt.z)
                    min_z = z_val if min_z is None else min(min_z, z_val)
                    max_z = z_val if max_z is None else max(max_z, z_val)
    return min_z, max_z


def _compute_knee_pole_world(arm_obj, chain: dict, fallback_forward: Vector) -> Vector:
    thigh_w = arm_obj.matrix_world @ chain["thigh"].head
    knee_w = arm_obj.matrix_world @ chain["shin"].head
    ankle_w = arm_obj.matrix_world @ chain["foot"].head

    leg_vec = ankle_w - thigh_w
    leg_len = max(leg_vec.length, 0.05)
    if leg_vec.length > 1e-5:
        leg_axis = leg_vec.normalized()
        to_knee = knee_w - thigh_w
        bend_dir = to_knee - leg_axis * to_knee.dot(leg_axis)
    else:
        bend_dir = Vector((0.0, 0.0, 0.0))

    if bend_dir.length < max(0.005, leg_len * 0.02):
        bend_dir = fallback_forward.copy()
        bend_dir.z = 0.0
    if bend_dir.length < 1e-5:
        bend_dir = Vector((0.0, -1.0, 0.0))

    return knee_w + bend_dir.normalized() * max(0.35, leg_len * 0.75)


def _insert_pose_bone_rotation_key(pbone, frame_int: int) -> None:
    if pbone.rotation_mode == "QUATERNION":
        pbone.keyframe_insert(data_path="rotation_quaternion", frame=frame_int)
    elif pbone.rotation_mode == "AXIS_ANGLE":
        pbone.keyframe_insert(data_path="rotation_axis_angle", frame=frame_int)
    else:
        pbone.keyframe_insert(data_path="rotation_euler", frame=frame_int)


def _apply_foot_ik_contacts(payload: dict) -> dict:
    scene = bpy.context.scene
    target_name = payload.get("target")
    arm_obj = bpy.data.objects.get(target_name) if target_name else None
    if arm_obj is None:
        arm_obj = (
            bpy.context.active_object
            if (bpy.context.active_object and bpy.context.active_object.type == "ARMATURE")
            else next((o for o in scene.objects if o.type == "ARMATURE"), None)
        )
    if arm_obj is None or arm_obj.type != "ARMATURE":
        return {"ok": False, "output": "", "error": "Арматура для IK/контактов стоп не найдена."}

    feet_mode = str(payload.get("feet", "both")).strip().lower()
    if feet_mode in ("none", "off", "false"):
        return {
            "ok": True,
            "output": "IK/контакты стоп пропущены (feet=none).",
            "error": "",
            "data": {"armature": arm_obj.name, "skipped": True},
        }
    if feet_mode in ("true", "all"):
        feet_mode = "both"

    pin_mode = str(payload.get("pinMode", "hybrid")).strip().lower()
    if pin_mode not in ("lock_world", "snap_floor", "hybrid"):
        return {
            "ok": False,
            "output": "",
            "error": f"Неподдерживаемый pinMode='{pin_mode}'. Допустимы: lock_world, snap_floor, hybrid.",
        }

    floor_z = float(payload.get("floorZ", 0.0))
    bake_to_keyframes = bool(payload.get("bakeToKeyframes", True))
    adjust_pelvis_z = bool(payload.get("adjustPelvisZ", True))
    lock_rotation = bool(payload.get("lockRotation", True))
    explicit_sole_offset = payload.get("soleOffsetZ")

    raw_frames = payload.get("frames")
    frames: list[int] = []
    if isinstance(raw_frames, (list, tuple)) and len(raw_frames) > 0:
        frames = sorted({int(f) for f in raw_frames})
    elif payload.get("frameStart") is not None and payload.get("frameEnd") is not None:
        f_start = int(payload["frameStart"])
        f_end = int(payload["frameEnd"])
        f_step = max(1, int(payload.get("frameStep", 1)))
        frames = list(range(min(f_start, f_end), max(f_start, f_end) + 1, f_step))
    else:
        frames = _collect_action_keyframe_frames(arm_obj)

    if not frames:
        frames = [int(scene.frame_current)]

    dense_step = payload.get("denseSampleStep")
    if dense_step is not None and len(frames) >= 2:
        step_val = max(1, int(dense_step))
        sampled = set(frames)
        sampled.update(range(frames[0], frames[-1] + 1, step_val))
        frames = sorted(sampled)

    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="POSE")

    rig = _resolve_leg_chains(arm_obj)
    active_sides: list[str] = []
    if feet_mode in ("both", "left", "l"):
        active_sides.append("left")
    if feet_mode in ("both", "right", "r"):
        active_sides.append("right")

    valid_chains: dict[str, dict] = {}
    for side in active_sides:
        ch = rig[side]
        if ch["thigh"] is not None and ch["shin"] is not None and ch["foot"] is not None:
            valid_chains[side] = ch

    if not valid_chains:
        return {
            "ok": False,
            "output": "",
            "error": f"Не найдены цепочки костей ног (thigh/calf/foot) у арматуры '{arm_obj.name}'.",
        }

    prev_frame = int(scene.frame_current)
    ref_frame = frames[0]
    scene.frame_set(ref_frame)
    bpy.context.view_layer.update()

    # Определяем прямую ось персонажа (-Y для ModKit/Blender) и масштаб сцены
    arm_rot3 = arm_obj.matrix_world.to_3x3()
    char_forward = (arm_rot3 @ Vector((0.0, -1.0, 0.0))).normalized()

    sample_chain = next(iter(valid_chains.values()))
    thigh_len = ((arm_obj.matrix_world @ sample_chain["shin"].head) - (arm_obj.matrix_world @ sample_chain["thigh"].head)).length
    shin_len = ((arm_obj.matrix_world @ sample_chain["foot"].head) - (arm_obj.matrix_world @ sample_chain["shin"].head)).length
    leg_len = max(thigh_len + shin_len, 0.1)

    # Высота лодыжки над подошвой меша на опорном кадре
    mesh_min_z_ref, mesh_max_z_ref = _estimate_character_mesh_z_bounds(arm_obj)
    sole_offsets: dict[str, float] = {}
    for side, ch in valid_chains.items():
        if explicit_sole_offset is not None:
            sole_offsets[side] = float(explicit_sole_offset)
        else:
            ankle_z = float((arm_obj.matrix_world @ ch["foot"].head).z)
            if ch["toe"] is not None:
                toe_z = float((arm_obj.matrix_world @ ch["toe"].head).z)
                lowest_bone_z = min(ankle_z, toe_z)
            else:
                lowest_bone_z = ankle_z
            if mesh_min_z_ref is not None:
                est = max(0.0, ankle_z - mesh_min_z_ref)
                sole_offsets[side] = min(est, leg_len * 0.35)
            else:
                sole_offsets[side] = max(0.0, ankle_z - lowest_bone_z)

    # Индексируем явные контакты (если переданы)
    raw_contacts = payload.get("contacts")
    explicit_contacts: dict[tuple[str, int], dict] = {}
    if isinstance(raw_contacts, list):
        for c_item in raw_contacts:
            if not isinstance(c_item, dict):
                continue
            c_side = str(c_item.get("foot", "both")).strip().lower()
            target_sides = list(valid_chains.keys()) if c_side in ("both", "all") else (["left"] if c_side in ("left", "l") else (["right"] if c_side in ("right", "r") else []))
            if c_item.get("frame") is not None:
                c_frames = [int(c_item["frame"])]
            elif c_item.get("startFrame") is not None and c_item.get("endFrame") is not None:
                fs = int(c_item["startFrame"])
                fe = int(c_item["endFrame"])
                c_frames = [f for f in frames if min(fs, fe) <= f <= max(fs, fe)] or [fs, fe]
            else:
                c_frames = frames
            for ts in target_sides:
                if ts not in valid_chains:
                    continue
                for cf in c_frames:
                    explicit_contacts[(ts, int(cf))] = c_item

    # Снимаем опорные позиции стоп и их исходное поведение до IK
    anchor_world: dict[str, Vector] = {}
    anchor_rot_euler: dict[str, Euler] = {}
    fk_foot_positions: dict[tuple[str, int], Vector] = {}
    fk_foot_rotations: dict[tuple[str, int], Euler] = {}

    for f in frames:
        scene.frame_set(f)
        bpy.context.view_layer.update()
        for side, ch in valid_chains.items():
            foot_w = arm_obj.matrix_world @ ch["foot"].matrix
            pos = foot_w.to_translation()
            rot = foot_w.to_euler("XYZ")
            fk_foot_positions[(side, f)] = pos.copy()
            fk_foot_rotations[(side, f)] = rot.copy()
            if side not in anchor_world:
                anchored = pos.copy()
                anchored.z = floor_z + sole_offsets[side]
                anchor_world[side] = anchored
                anchor_rot_euler[side] = rot.copy()

    def _calc_drift(pos_map: dict[tuple[str, int], Vector]) -> float:
        max_d = 0.0
        for side in valid_chains:
            base = anchor_world[side]
            for f in frames:
                p = pos_map[(side, f)]
                spec = explicit_contacts.get((side, f))
                check_pin = (pin_mode == "lock_world") or (spec is not None and bool(spec.get("pinXY", True)))
                if check_pin:
                    d_xy = math.hypot(p.x - base.x, p.y - base.y)
                    d_z = abs(p.z - (floor_z + sole_offsets[side]))
                    max_d = max(max_d, math.sqrt(d_xy * d_xy + d_z * d_z))
                else:
                    max_d = max(max_d, abs(p.z - (floor_z + sole_offsets[side])))
        return max_d

    drift_before = _calc_drift(fk_foot_positions)

    # Создаём временные IK-таргеты, полюса и ограничения
    created_empties = []
    created_constraints = []
    ik_targets: dict[str, object] = {}
    ik_poles: dict[str, object] = {}

    try:
        scene.frame_set(ref_frame)
        bpy.context.view_layer.update()

        for side, ch in valid_chains.items():
            tag = "L" if side == "left" else "R"
            tgt_empty = bpy.data.objects.new(f"_Hub_IK_Target_{tag}", None)
            tgt_empty.empty_display_type = "PLAIN_AXES"
            tgt_empty.empty_display_size = max(0.05, leg_len * 0.12)
            tgt_empty.location = anchor_world[side]
            tgt_empty.rotation_euler = anchor_rot_euler[side]
            scene.collection.objects.link(tgt_empty)
            created_empties.append(tgt_empty)
            ik_targets[side] = tgt_empty

            pole_empty = bpy.data.objects.new(f"_Hub_IK_Pole_{tag}", None)
            pole_empty.empty_display_type = "SPHERE"
            pole_empty.empty_display_size = max(0.03, leg_len * 0.08)
            pole_empty.location = _compute_knee_pole_world(arm_obj, ch, char_forward)
            scene.collection.objects.link(pole_empty)
            created_empties.append(pole_empty)
            ik_poles[side] = pole_empty

            # Калибруем pole_angle так, чтобы колено не проворачивалось при включении IK
            shin_pb = ch["shin"]
            orig_knee_w = (arm_obj.matrix_world @ shin_pb.head).copy()
            orig_foot_w = (arm_obj.matrix_world @ ch["foot"].head).copy()
            tgt_empty.location = orig_foot_w

            ik_c = shin_pb.constraints.new(type="IK")
            ik_c.name = f"_Hub_FootIK_{tag}"
            ik_c.target = tgt_empty
            ik_c.pole_target = pole_empty
            ik_c.chain_count = 2
            ik_c.use_tail = True
            created_constraints.append((shin_pb, ik_c))

            best_angle = 0.0
            best_dist = 1e9
            for deg_candidate in (-90, -45, 0, 45, 90, 135, 180, -135):
                ik_c.pole_angle = math.radians(deg_candidate)
                bpy.context.view_layer.update()
                eval_knee_w = arm_obj.matrix_world @ shin_pb.head
                d = (eval_knee_w - orig_knee_w).length
                if d < best_dist:
                    best_dist = d
                    best_angle = float(ik_c.pole_angle)
            ik_c.pole_angle = best_angle

            if lock_rotation:
                rot_c = ch["foot"].constraints.new(type="COPY_ROTATION")
                rot_c.name = f"_Hub_FootRot_{tag}"
                rot_c.target = tgt_empty
                rot_c.target_space = "WORLD"
                rot_c.owner_space = "WORLD"
                created_constraints.append((ch["foot"], rot_c))

        # Проход 1: решаем IK на каждом кадре (при необходимости компенсируя высоту pelvis)
        solved_frame_data: dict[int, dict] = {}
        pelvis_pb = rig["pelvis"]

        for f in frames:
            scene.frame_set(f)
            bpy.context.view_layer.update()

            frame_targets: dict[str, tuple[Vector, Euler, bool]] = {}
            max_down_shift = 0.0
            max_up_shift = 0.0

            for side, ch in valid_chains.items():
                fk_pos = fk_foot_positions[(side, f)]
                fk_rot = fk_foot_rotations[(side, f)]
                spec = explicit_contacts.get((side, f))
                f_floor = float(spec["floorZ"]) if (spec and spec.get("floorZ") is not None) else floor_z
                target_z = f_floor + sole_offsets[side]

                if spec and isinstance(spec.get("anchorWorld"), (list, tuple)) and len(spec["anchorWorld"]) >= 3:
                    aw = spec["anchorWorld"]
                    t_pos = Vector((float(aw[0]), float(aw[1]), float(aw[2]) + (sole_offsets[side] if explicit_sole_offset is not None else 0.0)))
                elif pin_mode == "lock_world" or (spec is not None and bool(spec.get("pinXY", True))):
                    base = anchor_world[side]
                    t_pos = Vector((base.x, base.y, target_z))
                elif pin_mode == "snap_floor":
                    t_pos = Vector((fk_pos.x, fk_pos.y, target_z))
                else:
                    # hybrid: удерживаем X/Y если нога близко к полу (<= 8% длины ноги), и всегда прижимаем к floorZ при провале
                    z_snap_band = max(0.04, leg_len * 0.08)
                    if abs(fk_pos.z - target_z) <= z_snap_band:
                        base = anchor_world[side]
                        t_pos = Vector((base.x, base.y, target_z))
                    else:
                        t_pos = Vector((fk_pos.x, fk_pos.y, max(fk_pos.z, target_z)))

                use_rot_lock = bool(spec.get("lockRotation", lock_rotation)) if spec else lock_rotation
                t_rot = anchor_rot_euler[side] if (use_rot_lock and pin_mode != "snap_floor") else fk_rot
                frame_targets[side] = (t_pos, t_rot, use_rot_lock)

                if adjust_pelvis_z and pelvis_pb is not None:
                    thigh_w = arm_obj.matrix_world @ ch["thigh"].head
                    need_dist = (thigh_w - t_pos).length
                    safe_reach = max(0.05, (thigh_len + shin_len) * 0.985)
                    if need_dist > safe_reach:
                        # Опускаем таз, если нога не дотягивается до пола
                        dz = thigh_w.z - t_pos.z
                        horiz2 = max(0.0, (thigh_w.x - t_pos.x) ** 2 + (thigh_w.y - t_pos.y) ** 2)
                        max_dz = math.sqrt(max(0.0, safe_reach * safe_reach - horiz2))
                        shift = max(0.0, dz - max_dz)
                        max_down_shift = max(max_down_shift, min(shift, leg_len * 0.45))
                    elif fk_pos.z < target_z - 1e-4:
                        max_up_shift = max(max_up_shift, min(target_z - fk_pos.z, leg_len * 0.45))

            pelvis_world_mat = None
            if adjust_pelvis_z and pelvis_pb is not None and (max_down_shift > 1e-5 or max_up_shift > 1e-5):
                pelvis_shift_z = max_up_shift - max_down_shift
                pw = (arm_obj.matrix_world @ pelvis_pb.matrix).copy()
                pw.translation.z += pelvis_shift_z
                pelvis_pb.matrix = arm_obj.matrix_world.inverted() @ pw
                bpy.context.view_layer.update()
                pelvis_world_mat = pelvis_pb.matrix.copy()

            for side, (t_pos, t_rot, use_rot_lock) in frame_targets.items():
                ik_targets[side].location = t_pos
                ik_targets[side].rotation_euler = t_rot
                ik_poles[side].location = _compute_knee_pole_world(arm_obj, valid_chains[side], char_forward)
                for pb_c, c_obj in created_constraints:
                    if c_obj.type == "COPY_ROTATION" and pb_c == valid_chains[side]["foot"]:
                        c_obj.mute = not use_rot_lock

            bpy.context.view_layer.update()

            frame_bones = {}
            if pelvis_world_mat is not None and pelvis_pb is not None:
                frame_bones[pelvis_pb.name] = ("pelvis", pelvis_world_mat)
            for side, ch in valid_chains.items():
                for role in ("thigh", "shin", "foot"):
                    pb = ch[role]
                    frame_bones[pb.name] = (role, pb.matrix.copy())

            solved_frame_data[f] = {
                "bones": frame_bones,
                "targets": frame_targets,
            }

            if not bake_to_keyframes:
                for side, (t_pos, t_rot, _) in frame_targets.items():
                    ik_targets[side].keyframe_insert(data_path="location", frame=f)
                    ik_targets[side].keyframe_insert(data_path="rotation_euler", frame=f)
                if pelvis_world_mat is not None and pelvis_pb is not None:
                    pelvis_pb.keyframe_insert(data_path="location", frame=f)

        # Проход 2: при bakeToKeyframes удаляем временные IK-объекты и запекаем прямые ключи костей
        if bake_to_keyframes:
            for pb, c_obj in created_constraints:
                with contextlib.suppress(Exception):
                    pb.constraints.remove(c_obj)
            created_constraints.clear()
            for emp in created_empties:
                with contextlib.suppress(Exception):
                    bpy.data.objects.remove(emp, do_unlink=True)
            created_empties.clear()

            for f in frames:
                scene.frame_set(f)
                bpy.context.view_layer.update()
                bone_mats = solved_frame_data[f]["bones"]

                if pelvis_pb is not None and pelvis_pb.name in bone_mats:
                    _, pmat = bone_mats[pelvis_pb.name]
                    pelvis_pb.matrix = pmat
                    bpy.context.view_layer.update()
                    pelvis_pb.keyframe_insert(data_path="location", frame=f)

                for side, ch in valid_chains.items():
                    for role in ("thigh", "shin", "foot"):
                        pb = ch[role]
                        _, smat = bone_mats[pb.name]
                        pb.matrix = smat
                        bpy.context.view_layer.update()
                        _insert_pose_bone_rotation_key(pb, f)

        # Замеряем остаточный дрифт стоп после IK
        after_positions: dict[tuple[str, int], Vector] = {}
        for f in frames:
            scene.frame_set(f)
            bpy.context.view_layer.update()
            for side, ch in valid_chains.items():
                after_positions[(side, f)] = (arm_obj.matrix_world @ ch["foot"].matrix).to_translation().copy()
        drift_after = _calc_drift(after_positions)
    finally:
        if bake_to_keyframes:
            for pb, c_obj in created_constraints:
                with contextlib.suppress(Exception):
                    pb.constraints.remove(c_obj)
            for emp in created_empties:
                with contextlib.suppress(Exception):
                    bpy.data.objects.remove(emp, do_unlink=True)
        with contextlib.suppress(Exception):
            scene.frame_set(prev_frame)
            bpy.context.view_layer.update()

    _mark_command("apply_foot_ik_contacts")
    return {
        "ok": True,
        "output": (
            f"IK и контакты стоп ({rig['skeletonType']}, pinMode={pin_mode}, floorZ={floor_z:.3f}) "
            f"применены к {len(frames)} кадрам; отклонение стоп: {drift_before:.4f} -> {drift_after:.4f} (baked={bake_to_keyframes})."
        ),
        "error": "",
        "data": {
            "armature": arm_obj.name,
            "skeletonType": rig["skeletonType"],
            "feet": feet_mode,
            "pinMode": pin_mode,
            "floorZ": floor_z,
            "soleOffsetZ": {k: round(v, 4) for k, v in sole_offsets.items()},
            "framesSolved": frames,
            "bakedToKeyframes": bake_to_keyframes,
            "maxFootDriftBefore": round(drift_before, 5),
            "maxFootDriftAfter": round(drift_after, 5),
            "chains": {
                s: {k: (v.name if v is not None else None) for k, v in ch.items() if k != "side"}
                for s, ch in valid_chains.items()
            },
        },
    }


def _parse_bool_flag(raw, default: bool) -> bool:
    if raw is None:
        return default
    if isinstance(raw, bool):
        return raw
    s = str(raw).strip().lower()
    if s in ("true", "1", "yes", "on", "da", "да"):
        return True
    if s in ("false", "0", "no", "off", "net", "нет"):
        return False
    return default


def _count_mesh_bvh_overlap(mesh_a, mesh_b) -> int | None:
    if BVHTree is None:
        return None
    with contextlib.suppress(Exception):
        depsgraph = bpy.context.evaluated_depsgraph_get()
        bvh_a = BVHTree.FromObject(mesh_a, depsgraph)
        bvh_b = BVHTree.FromObject(mesh_b, depsgraph)
        return len(bvh_a.overlap(bvh_b))
    return None


def _apply_or_bake_modifier_safe(mesh_obj, mod_name: str) -> None:
    mod = mesh_obj.modifiers.get(mod_name)
    if mod is None:
        return

    with contextlib.suppress(Exception):
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")

    bpy.ops.object.select_all(action="DESELECT")
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_obj

    has_shape_keys = bool(mesh_obj.data.shape_keys and len(mesh_obj.data.shape_keys.key_blocks) > 0)
    if not has_shape_keys:
        bpy.ops.object.modifier_apply(modifier=mod_name)
        return

    # При наличии Shape Keys modifier_apply запрещён: переносим результат в Basis через depsgraph
    saved_vis = [(m, m.show_viewport) for m in mesh_obj.modifiers]
    try:
        for m, _ in saved_vis:
            m.show_viewport = (m.name == mod_name)
        bpy.context.view_layer.update()
        depsgraph = bpy.context.evaluated_depsgraph_get()
        eval_obj = mesh_obj.evaluated_get(depsgraph)
        eval_mesh = eval_obj.to_mesh()
        try:
            basis = mesh_obj.data.shape_keys.key_blocks[0]
            if len(eval_mesh.vertices) == len(basis.data):
                for idx, ev in enumerate(eval_mesh.vertices):
                    basis.data[idx].co = ev.co.copy()
        finally:
            eval_obj.to_mesh_clear()
    finally:
        for m, vis in saved_vis:
            with contextlib.suppress(Exception):
                m.show_viewport = vis
        with contextlib.suppress(Exception):
            mesh_obj.modifiers.remove(mod)


def _transfer_weights_kdtree_fallback(src_body, dst_cloth, clear_existing: bool = True) -> int:
    from mathutils.kdtree import KDTree

    if clear_existing:
        dst_cloth.vertex_groups.clear()

    src_verts = src_body.data.vertices
    if len(src_verts) == 0 or len(src_body.vertex_groups) == 0:
        return 0

    src_group_names = {vg.index: vg.name for vg in src_body.vertex_groups}
    kd = KDTree(len(src_verts))
    src_world = src_body.matrix_world
    for idx, v in enumerate(src_verts):
        kd.insert(src_world @ v.co, idx)
    kd.balance()

    dst_groups: dict[str, object] = {vg.name: vg for vg in dst_cloth.vertex_groups}
    dst_world = dst_cloth.matrix_world
    transferred_verts = 0

    for dv in dst_cloth.data.vertices:
        w_pos = dst_world @ dv.co
        nearest = kd.find_n(w_pos, 4)
        if not nearest:
            continue
        accum: dict[str, float] = {}
        total_w = 0.0
        for _, src_idx, dist in nearest:
            inv_d = 1.0 / max(float(dist), 1e-5)
            total_w += inv_d
            for g in src_verts[src_idx].groups:
                if g.weight <= 0.0:
                    continue
                g_name = src_group_names.get(g.group)
                if not g_name:
                    continue
                accum[g_name] = accum.get(g_name, 0.0) + float(g.weight) * inv_d

        if not accum or total_w <= 0.0:
            continue
        norm_sum = sum(accum.values())
        if norm_sum <= 0.0:
            continue
        for g_name, raw_w in accum.items():
            vg = dst_groups.get(g_name)
            if vg is None:
                vg = dst_cloth.vertex_groups.new(name=g_name)
                dst_groups[g_name] = vg
            vg.add([dv.index], raw_w / norm_sum, "REPLACE")
        transferred_verts += 1

    return transferred_verts


def _resolve_cross_gen_body_and_armature(payload: dict):
    scene = bpy.context.scene
    body_name = str(payload.get("bodyTarget") or payload.get("bodyMesh") or payload.get("target") or "").strip()

    body_obj = None
    target_arm = None

    if body_name:
        cand = bpy.data.objects.get(body_name)
        if cand is not None:
            if cand.type == "MESH":
                body_obj = cand
            elif cand.type == "ARMATURE":
                target_arm = cand
                bound_meshes = [
                    o
                    for o in scene.objects
                    if o.type == "MESH"
                    and o.data is not None
                    and (
                        o.parent == target_arm
                        or any(m.type == "ARMATURE" and m.object == target_arm for m in o.modifiers)
                    )
                ]
                body_cands = [o for o in bound_meshes if _classify_qa_layer(o.name) == "body"]
                pool = body_cands or bound_meshes
                if pool:
                    body_obj = max(pool, key=lambda o: len(o.data.vertices))

    if body_obj is None:
        visible_meshes = [o for o in scene.objects if o.type == "MESH" and o.data is not None and o.visible_get()]
        body_cands = [o for o in visible_meshes if _classify_qa_layer(o.name) == "body"]
        if body_cands:
            body_obj = max(body_cands, key=lambda o: len(o.data.vertices))

    if body_obj is not None and target_arm is None:
        arm_mod = next((m for m in body_obj.modifiers if m.type == "ARMATURE" and m.object), None)
        if arm_mod is not None:
            target_arm = arm_mod.object
        elif body_obj.parent is not None and body_obj.parent.type == "ARMATURE":
            target_arm = body_obj.parent
        else:
            target_arm = next((o for o in scene.objects if o.type == "ARMATURE"), None)

    return body_obj, target_arm


def _resolve_cross_gen_clothing_meshes(payload: dict, body_obj) -> list:
    scene = bpy.context.scene
    requested_names: list[str] = []

    raw_items = payload.get("items")
    if isinstance(raw_items, (list, tuple)):
        for it in raw_items:
            s = str(it).strip()
            if s:
                requested_names.append(s)

    for key in ("itemName", "clothing", "clothMesh", "garment"):
        raw_val = payload.get(key)
        if raw_val:
            for part in str(raw_val).split(","):
                s = part.strip()
                if s and s not in requested_names:
                    requested_names.append(s)

    resolved: list = []
    if requested_names:
        for name in requested_names:
            obj = bpy.data.objects.get(name)
            if obj is None:
                continue
            if obj.type == "MESH" and obj != body_obj:
                if obj not in resolved:
                    resolved.append(obj)
            elif obj.type in ("ARMATURE", "EMPTY"):
                for child in scene.objects:
                    if child.type == "MESH" and child != body_obj and child.parent == obj and child not in resolved:
                        resolved.append(child)
        return resolved

    for obj in scene.objects:
        if obj.type != "MESH" or obj.data is None or obj == body_obj or not obj.visible_get():
            continue
        if _classify_qa_layer(obj.name) in ("clothing", "underwear"):
            resolved.append(obj)
    return resolved


def _fit_clothing_cross_gen(payload: dict) -> dict:
    scene = bpy.context.scene
    body_obj, target_arm = _resolve_cross_gen_body_and_armature(payload)
    if body_obj is None:
        return {
            "ok": False,
            "output": "",
            "error": "Целевой меш тела (bodyTarget/target) не найден в сцене Blender.",
        }

    clothing_meshes = _resolve_cross_gen_clothing_meshes(payload, body_obj)
    if not clothing_meshes:
        return {
            "ok": False,
            "output": "",
            "error": "Меши одежды для кросс-поколенческой посадки не найдены (укажите itemName/clothing).",
        }

    wrap_mode = str(payload.get("wrapMode", "OUTSIDE_SURFACE")).strip().upper()
    if wrap_mode not in ("OUTSIDE_SURFACE", "ON_SURFACE", "ABOVE_SURFACE"):
        return {
            "ok": False,
            "output": "",
            "error": f"Недопустимый wrapMode='{wrap_mode}'. Допустимы: OUTSIDE_SURFACE, ON_SURFACE, ABOVE_SURFACE.",
        }

    body_zs = [(body_obj.matrix_world @ Vector(c)).z for c in body_obj.bound_box]
    body_height = max(body_zs) - min(body_zs) if body_zs else 1.7
    unit_scale_ratio = max(body_height / 1.7, 0.01)

    do_shrinkwrap = _parse_bool_flag(payload.get("shrinkwrap"), True)
    raw_offset = payload.get("shrinkwrapOffset")
    shrinkwrap_offset = float(raw_offset) if raw_offset is not None else round(0.004 * unit_scale_ratio, 5)
    if not math.isfinite(shrinkwrap_offset) or shrinkwrap_offset < 0.0:
        return {
            "ok": False,
            "output": "",
            "error": f"Некорректный shrinkwrapOffset={shrinkwrap_offset} (должен быть >= 0).",
        }

    do_transfer = _parse_bool_flag(payload.get("transferWeights"), True)
    clear_existing_weights = _parse_bool_flag(payload.get("clearExistingWeights"), True)
    limit_weights = max(1, min(8, int(payload.get("limitWeights", 4))))

    do_corrective = _parse_bool_flag(payload.get("correctiveSmooth"), True)
    smooth_factor = max(0.0, min(1.0, float(payload.get("smoothFactor", 0.5))))
    smooth_iterations = max(1, min(30, int(payload.get("smoothIterations", 5))))
    keep_corrective = _parse_bool_flag(payload.get("keepCorrectiveSmoothModifier"), True)

    source_gen = str(payload.get("sourceGeneration") or "").strip()
    target_gen = str(payload.get("targetGeneration") or "").strip()

    prev_active = bpy.context.view_layer.objects.active
    with contextlib.suppress(Exception):
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")

    fitted_details = []
    total_overlap_before = 0
    total_overlap_after = 0
    bvh_available = BVHTree is not None

    try:
        for cloth in clothing_meshes:
            overlap_before = _count_mesh_bvh_overlap(body_obj, cloth)
            if overlap_before is not None:
                total_overlap_before += overlap_before

            # 1) Shrinkwrap по целевому телу
            shrinkwrap_done = False
            if do_shrinkwrap:
                saved_arm_vis = []
                for m in cloth.modifiers:
                    if m.type == "ARMATURE":
                        saved_arm_vis.append((m, m.show_viewport))
                        m.show_viewport = False

                sw_name = "Hub_CrossGen_Shrinkwrap"
                old_sw = cloth.modifiers.get(sw_name)
                if old_sw is not None:
                    cloth.modifiers.remove(old_sw)

                sw = cloth.modifiers.new(name=sw_name, type="SHRINKWRAP")
                sw.target = body_obj
                sw.wrap_method = "NEAREST_SURFACEPOINT"
                sw.wrap_mode = wrap_mode
                sw.offset = shrinkwrap_offset
                sw.use_negative_direction = False
                with contextlib.suppress(Exception):
                    idx = cloth.modifiers.find(sw.name)
                    if idx > 0:
                        cloth.modifiers.move(idx, 0)

                try:
                    _apply_or_bake_modifier_safe(cloth, sw.name)
                    shrinkwrap_done = True
                finally:
                    for m, vis in saved_arm_vis:
                        with contextlib.suppress(Exception):
                            m.show_viewport = vis

            # 2) Перенос весов с тела (DATA_TRANSFER / KDTree fallback) + перепривязка Armature + limit/normalize
            weights_done = False
            transfer_method = "none"
            if do_transfer and len(body_obj.vertex_groups) > 0:
                if clear_existing_weights:
                    cloth.vertex_groups.clear()

                has_shape_keys = bool(cloth.data.shape_keys and len(cloth.data.shape_keys.key_blocks) > 0)
                if not has_shape_keys:
                    try:
                        bpy.ops.object.select_all(action="DESELECT")
                        cloth.select_set(True)
                        bpy.context.view_layer.objects.active = cloth
                        dt = cloth.modifiers.new(name="Hub_CrossGen_WeightTransfer", type="DATA_TRANSFER")
                        dt.object = body_obj
                        dt.use_vert_data = True
                        dt.data_types_verts = {"VGROUP_WEIGHTS"}
                        dt.vert_mapping = "POLYINTERP_NEAREST"
                        bpy.ops.object.datalayout_transfer(modifier=dt.name)
                        bpy.ops.object.modifier_apply(modifier=dt.name)
                        transfer_method = "DATA_TRANSFER"
                        weights_done = True
                    except Exception:
                        with contextlib.suppress(Exception):
                            m_dt = cloth.modifiers.get("Hub_CrossGen_WeightTransfer")
                            if m_dt is not None:
                                cloth.modifiers.remove(m_dt)
                        _transfer_weights_kdtree_fallback(body_obj, cloth, clear_existing=clear_existing_weights)
                        transfer_method = "KDTree"
                        weights_done = True
                else:
                    try:
                        bpy.ops.object.select_all(action="DESELECT")
                        cloth.select_set(True)
                        body_obj.select_set(True)
                        bpy.context.view_layer.objects.active = body_obj
                        bpy.ops.object.data_transfer(
                            data_type="VGROUP_WEIGHTS",
                            vert_mapping="POLYINTERP_NEAREST",
                            layers_select_src="ALL",
                            layers_select_dst="NAME",
                        )
                        if len(cloth.vertex_groups) > 0:
                            transfer_method = "op_data_transfer"
                            weights_done = True
                        else:
                            _transfer_weights_kdtree_fallback(body_obj, cloth, clear_existing=clear_existing_weights)
                            transfer_method = "KDTree"
                            weights_done = True
                    except Exception:
                        _transfer_weights_kdtree_fallback(body_obj, cloth, clear_existing=clear_existing_weights)
                        transfer_method = "KDTree"
                        weights_done = True

                if target_arm is not None:
                    arm_mod = next((m for m in cloth.modifiers if m.type == "ARMATURE"), None)
                    if arm_mod is None:
                        arm_mod = cloth.modifiers.new(name="Armature", type="ARMATURE")
                    arm_mod.object = target_arm
                    if cloth.parent != target_arm:
                        saved_mw = cloth.matrix_world.copy()
                        cloth.parent = target_arm
                        cloth.matrix_world = saved_mw

                if len(cloth.vertex_groups) > 0:
                    bpy.ops.object.select_all(action="DESELECT")
                    cloth.select_set(True)
                    bpy.context.view_layer.objects.active = cloth
                    bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=limit_weights)
                    bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)

            # 3) Corrective Smooth после Armature
            corrective_done = False
            if do_corrective:
                cs_name = "Hub_CrossGen_CorrectiveSmooth"
                old_cs = cloth.modifiers.get(cs_name)
                if old_cs is not None:
                    cloth.modifiers.remove(old_cs)
                cs = cloth.modifiers.new(name=cs_name, type="CORRECTIVE_SMOOTH")
                cs.factor = smooth_factor
                cs.iterations = smooth_iterations
                cs.smooth_type = "SIMPLE"
                cs.use_pin_boundary = True
                cs.rest_source = "ORCO"
                if not keep_corrective:
                    _apply_or_bake_modifier_safe(cloth, cs.name)
                corrective_done = True

            bpy.context.view_layer.update()
            overlap_after = _count_mesh_bvh_overlap(body_obj, cloth)
            if overlap_after is not None:
                total_overlap_after += overlap_after

            fitted_details.append({
                "mesh": cloth.name,
                "vertexGroupsCount": len(cloth.vertex_groups),
                "shrinkwrapApplied": shrinkwrap_done,
                "weightsTransferred": weights_done,
                "weightTransferMethod": transfer_method,
                "correctiveSmoothApplied": corrective_done,
                "keepCorrectiveSmoothModifier": keep_corrective,
                "overlapBefore": overlap_before,
                "overlapAfter": overlap_after,
            })
    finally:
        with contextlib.suppress(Exception):
            bpy.context.view_layer.objects.active = prev_active

    gen_label = f" ({source_gen} -> {target_gen})" if (source_gen or target_gen) else ""
    bvh_note = f", пересечения граней BVHTree: {total_overlap_before} -> {total_overlap_after}" if bvh_available else ""
    _mark_command("fit_clothing_cross_gen")
    return {
        "ok": True,
        "output": (
            f"Кросс-поколенческая посадка одежды{gen_label} выполнена на {len(fitted_details)} мешах "
            f"относительно '{body_obj.name}' (shrinkwrap={do_shrinkwrap}, transferWeights={do_transfer}, "
            f"correctiveSmooth={do_corrective}, limitWeights={limit_weights}{bvh_note})."
        ),
        "error": "",
        "data": {
            "bodyMesh": body_obj.name,
            "targetArmature": target_arm.name if target_arm is not None else None,
            "sourceGeneration": source_gen or None,
            "targetGeneration": target_gen or None,
            "wrapMode": wrap_mode,
            "shrinkwrapOffset": shrinkwrap_offset,
            "shrinkwrapApplied": do_shrinkwrap,
            "weightsTransferred": do_transfer,
            "correctiveSmoothApplied": do_corrective,
            "limitWeights": limit_weights,
            "overlapBefore": total_overlap_before if bvh_available else None,
            "overlapAfter": total_overlap_after if bvh_available else None,
            "fittedMeshes": fitted_details,
        },
    }


def _classify_qa_layer(obj_name: str) -> str:
    lower = obj_name.lower()
    if any(k in lower for k in ("chair", "sofa", "couch", "bed", "table", "desk", "bench", "stool", "throne", "furniture")):
        return "furniture"
    if any(k in lower for k in ("underwear", "lingerie", "panties", "briefs", "bra", "bikini")):
        return "underwear"
    if any(k in lower for k in ("body", "skin", "genesis", "zoi_female", "zoi_male", "character_base")):
        return "body"
    return "clothing"


def _infer_clip_zone(z_val: float, body_min_z: float, body_max_z: float) -> str:
    span = max(body_max_z - body_min_z, 0.05)
    frac = (z_val - body_min_z) / span
    if frac < 0.14:
        return "feet"
    if frac < 0.46:
        return "thigh"
    if frac < 0.60:
        return "pelvis"
    if frac < 0.85:
        return "chest"
    return "head_neck"


def _validate_scene_qa(payload: dict) -> dict:
    scene = bpy.context.scene
    floor_z = float(payload.get("floorZ", 0.0))
    check_bones = bool(payload.get("checkBones", True))
    check_materials = bool(payload.get("checkMaterials", True))
    check_clipping = bool(payload.get("checkClipping", True))
    check_floor = bool(payload.get("checkFloor", True))
    target_name = str(payload.get("target") or "").strip()

    issues = []
    unmapped_bones = []
    nan_items = []
    empty_material_items = []
    clipping_items = []

    visible_meshes = []
    armatures = []
    for obj in scene.objects:
        if target_name and obj.name != target_name and (obj.parent is None or obj.parent.name != target_name):
            # Если указан target, всё равно проверяем его меши/арматуру и связанные объекты сцены при клиппинге
            pass
        mat_bad = False
        for row in obj.matrix_world:
            for val in row:
                if not math.isfinite(float(val)):
                    mat_bad = True
                    break
            if mat_bad:
                break
        if mat_bad:
            nan_items.append(obj.name)
            issues.append({
                "code": "nan_matrix",
                "severity": "error",
                "object": obj.name,
                "zone": "transform",
                "detail": f"Объект '{obj.name}' содержит NaN/Inf в matrix_world.",
            })

        if obj.type == "ARMATURE" and obj.data is not None:
            armatures.append(obj)
        elif obj.type == "MESH" and obj.data is not None and obj.visible_get():
            visible_meshes.append(obj)

    if check_bones:
        primary_arm = armatures[0] if armatures else None
        for arm in armatures:
            bone_names = set(arm.data.bones.keys())
            for bone in arm.data.bones:
                if _SUFFIX_RE.search(bone.name):
                    unmapped_bones.append(f"{arm.name}:{bone.name}")
                    issues.append({
                        "code": "bone_suffix",
                        "severity": "warning",
                        "object": arm.name,
                        "zone": bone.name,
                        "detail": f"У кости '{bone.name}' не снят суффикс .001+.",
                    })
                coords_ok = all(math.isfinite(float(c)) for c in bone.head_local) and all(
                    math.isfinite(float(c)) for c in bone.tail_local
                )
                if not coords_ok:
                    nan_items.append(f"{arm.name}:{bone.name}")
                    issues.append({
                        "code": "nan_bone",
                        "severity": "error",
                        "object": arm.name,
                        "zone": bone.name,
                        "detail": f"Кость '{bone.name}' содержит NaN/Inf координаты.",
                    })

        for mesh_obj in visible_meshes:
            arm_mod = next((m for m in mesh_obj.modifiers if m.type == "ARMATURE" and m.object), None)
            ref_arm = arm_mod.object if arm_mod else (mesh_obj.parent if mesh_obj.parent and mesh_obj.parent.type == "ARMATURE" else primary_arm)
            if ref_arm and ref_arm.data and len(mesh_obj.vertex_groups) > 0:
                valid_bones = set(ref_arm.data.bones.keys())
                for vg in mesh_obj.vertex_groups:
                    if vg.name not in valid_bones:
                        unmapped_bones.append(f"{mesh_obj.name}:{vg.name}")
                        issues.append({
                            "code": "unmapped_bone",
                            "severity": "error",
                            "object": mesh_obj.name,
                            "zone": vg.name,
                            "detail": f"Группа вершин '{vg.name}' не найдена в скелете '{ref_arm.name}'.",
                        })

    if check_materials:
        for mesh_obj in visible_meshes:
            mesh = mesh_obj.data
            if len(mesh.materials) == 0:
                empty_material_items.append(mesh_obj.name)
                issues.append({
                    "code": "no_materials",
                    "severity": "error",
                    "object": mesh_obj.name,
                    "zone": "materials",
                    "detail": f"У меша '{mesh_obj.name}' отсутствуют слоты материалов.",
                })
                continue
            for idx, mat in enumerate(mesh.materials):
                if mat is None:
                    empty_material_items.append(f"{mesh_obj.name}[{idx}]")
                    issues.append({
                        "code": "empty_material_slot",
                        "severity": "error",
                        "object": mesh_obj.name,
                        "zone": f"slot_{idx}",
                        "detail": f"Пустой слот материала [{idx}] у меша '{mesh_obj.name}'.",
                    })
                elif mat.use_nodes and (mat.node_tree is None or len(mat.node_tree.nodes) == 0):
                    empty_material_items.append(f"{mesh_obj.name}:{mat.name}")
                    issues.append({
                        "code": "empty_material_graph",
                        "severity": "warning",
                        "object": mesh_obj.name,
                        "zone": mat.name,
                        "detail": f"Материал '{mat.name}' не содержит узлов шейдера.",
                    })

    min_z = None
    body_min_z = 0.0
    body_max_z = 1.7
    body_found = False

    for mesh_obj in visible_meshes:
        layer = _classify_qa_layer(mesh_obj.name)
        for corner in mesh_obj.bound_box:
            wpt = mesh_obj.matrix_world @ Vector(corner)
            if math.isfinite(wpt.z):
                if min_z is None or wpt.z < min_z:
                    min_z = float(wpt.z)
                if layer == "body":
                    if not body_found:
                        body_min_z = float(wpt.z)
                        body_max_z = float(wpt.z)
                        body_found = True
                    else:
                        body_min_z = min(body_min_z, float(wpt.z))
                        body_max_z = max(body_max_z, float(wpt.z))

    if not body_found and min_z is not None:
        body_min_z = min_z
        body_max_z = min_z + 1.6

    floor_delta = (min_z - floor_z) if min_z is not None else None
    if check_floor and floor_delta is not None:
        if floor_delta > 0.03:
            issues.append({
                "code": "floating_above_floor",
                "severity": "warning",
                "object": visible_meshes[0].name if visible_meshes else "scene",
                "zone": "feet",
                "detail": f"Модель парит над полом Z={floor_z:.3f} (зазор {floor_delta:.3f} м).",
            })
        elif floor_delta < -0.02:
            issues.append({
                "code": "sunk_below_floor",
                "severity": "warning",
                "object": visible_meshes[0].name if visible_meshes else "scene",
                "zone": "feet",
                "detail": f"Модель проваливается ниже пола Z={floor_z:.3f} (глубина {abs(floor_delta):.3f} м).",
            })

    if check_clipping and BVHTree is not None and len(visible_meshes) >= 2:
        depsgraph = bpy.context.evaluated_depsgraph_get()
        bvhs = {}
        layers = {o.name: _classify_qa_layer(o.name) for o in visible_meshes}
        for obj in visible_meshes:
            with contextlib.suppress(Exception):
                bvhs[obj.name] = BVHTree.FromObject(obj, depsgraph)

        checked_pairs = set()
        for a_obj in visible_meshes:
            for b_obj in visible_meshes:
                if a_obj == b_obj:
                    continue
                pair_key = tuple(sorted((a_obj.name, b_obj.name)))
                if pair_key in checked_pairs:
                    continue
                checked_pairs.add(pair_key)

                la = layers[a_obj.name]
                lb = layers[b_obj.name]
                should_check = (
                    (la == "body" and lb in ("clothing", "underwear", "furniture"))
                    or (lb == "body" and la in ("clothing", "underwear", "furniture"))
                    or (la in ("clothing", "underwear") and lb == "furniture")
                    or (lb in ("clothing", "underwear") and la == "furniture")
                )
                if not should_check or a_obj.name not in bvhs or b_obj.name not in bvhs:
                    continue

                overlaps = bvhs[a_obj.name].overlap(bvhs[b_obj.name])
                if len(overlaps) > 0:
                    # Определяем зону по средней высоте пересечённых полигонов первого меша
                    sample_z = []
                    poly_count = len(a_obj.data.polygons)
                    for p_idx, _ in overlaps[:48]:
                        if 0 <= p_idx < poly_count:
                            center_w = a_obj.matrix_world @ a_obj.data.polygons[p_idx].center
                            sample_z.append(float(center_w.z))
                    zone = _infer_clip_zone(sum(sample_z) / len(sample_z), body_min_z, body_max_z) if sample_z else "pelvis"
                    clipping_items.append({
                        "meshA": a_obj.name,
                        "meshB": b_obj.name,
                        "overlapFaces": len(overlaps),
                        "zone": zone,
                    })
                    issues.append({
                        "code": "mesh_clipping",
                        "severity": "warning",
                        "object": f"{a_obj.name} <-> {b_obj.name}",
                        "zone": zone,
                        "detail": f"Пересечение BVHTree между '{a_obj.name}' и '{b_obj.name}' ({len(overlaps)} граней, зона: {zone}).",
                    })

    passed = len(issues) == 0
    summary = (
        f"QA-проверка пройдена без замечаний (мешей={len(visible_meshes)}, unmappedBones=0)."
        if passed
        else f"QA-проверка нашла {len(issues)} замечаний (unmappedBones={len(unmapped_bones)}, emptyMats={len(empty_material_items)}, clipping={len(clipping_items)})."
    )
    _mark_command("validate_scene_qa")
    return {
        "ok": True,
        "output": summary,
        "error": "",
        "data": {
            "passed": passed,
            "issueCount": len(issues),
            "unmappedBones": len(unmapped_bones),
            "nanMatricesCount": len(nan_items),
            "emptyMaterialSlotsCount": len(empty_material_items),
            "clippingPairCount": len(clipping_items),
            "minZ": round(min_z, 4) if min_z is not None else None,
            "floorDelta": round(floor_delta, 4) if floor_delta is not None else None,
            "issues": issues[:60],
        },
    }


def _compute_qa_bounds(target_name: str | None) -> tuple[Vector, float]:
    objs = []
    if target_name:
        obj = bpy.data.objects.get(str(target_name))
        if obj:
            objs.append(obj)
            for child in bpy.data.objects:
                if child.parent == obj:
                    objs.append(child)

    if not objs:
        objs = [
            o
            for o in bpy.context.scene.objects
            if o.type in ("MESH", "ARMATURE") and o.visible_get()
        ]

    min_v = Vector((1e9, 1e9, 1e9))
    max_v = Vector((-1e9, -1e9, -1e9))
    found = False

    for obj in objs:
        with contextlib.suppress(Exception):
            for corner in obj.bound_box:
                world_pt = obj.matrix_world @ Vector(corner)
                min_v.x = min(min_v.x, world_pt.x)
                min_v.y = min(min_v.y, world_pt.y)
                min_v.z = min(min_v.z, world_pt.z)
                max_v.x = max(max_v.x, world_pt.x)
                max_v.y = max(max_v.y, world_pt.y)
                max_v.z = max(max_v.z, world_pt.z)
                found = True

    if not found:
        return Vector((0.0, 0.0, 0.9)), 1.0

    center = (min_v + max_v) * 0.5
    radius = max((max_v - min_v).length * 0.5, 0.25)
    return center, radius


def _render_qa_views(payload: dict) -> dict:
    scene = bpy.context.scene
    output_dir = str(payload.get("outputDir") or os.path.join(tempfile.gettempdir(), "Universal3DHub_QA")).strip()
    os.makedirs(output_dir, exist_ok=True)
    prefix = re.sub(r"[^A-Za-z0-9_\-]+", "_", str(payload.get("prefix") or "qa")).strip("_") or "qa"
    target_name = payload.get("target")

    req_views = payload.get("views")
    if not isinstance(req_views, list) or not req_views:
        req_views = ["front", "side_r", "back", "top_3q"]

    res_raw = payload.get("resolution")
    width, height = 512, 512
    if isinstance(res_raw, (list, tuple)) and len(res_raw) >= 2:
        width = max(256, min(1024, int(res_raw[0])))
        height = max(256, min(1024, int(res_raw[1])))

    center, radius = _compute_qa_bounds(target_name)
    dist = max(radius * 2.45, 0.85)

    view_offsets = {
        "front": Vector((0.0, -dist, 0.0)),
        "side_r": Vector((dist, 0.0, 0.0)),
        "back": Vector((0.0, dist, 0.0)),
        "top_3q": Vector((dist * 0.65, -dist * 0.65, dist * 0.55)),
    }

    render = scene.render
    prev_engine = render.engine
    prev_res_x = render.resolution_x
    prev_res_y = render.resolution_y
    prev_res_pct = render.resolution_percentage
    prev_filepath = render.filepath
    prev_format = render.image_settings.file_format
    prev_camera = scene.camera

    cam_data = bpy.data.cameras.new(name="_Hub_QA_CamData")
    cam_data.lens = 42.0
    cam_data.clip_start = 0.01
    cam_data.clip_end = max(100.0, dist * 20.0)
    cam_obj = bpy.data.objects.new(name="_Hub_QA_Cam", object_data=cam_data)
    scene.collection.objects.link(cam_obj)

    rendered_views = []
    image_paths = []
    try:
        # Предпочитаем Workbench (0.2-0.4 сек на кадр, минимальный расход 8 ГБ VRAM)
        with contextlib.suppress(Exception):
            render.engine = "BLENDER_WORKBENCH"
        if render.engine != "BLENDER_WORKBENCH":
            with contextlib.suppress(Exception):
                render.engine = "BLENDER_EEVEE_NEXT"
        if render.engine not in ("BLENDER_WORKBENCH", "BLENDER_EEVEE_NEXT"):
            with contextlib.suppress(Exception):
                render.engine = "BLENDER_EEVEE"

        render.resolution_x = width
        render.resolution_y = height
        render.resolution_percentage = 100
        render.image_settings.file_format = "PNG"
        scene.camera = cam_obj

        for raw_view in req_views:
            view_key = str(raw_view).strip().lower()
            if view_key not in view_offsets:
                continue
            cam_pos = center + view_offsets[view_key]
            cam_obj.location = cam_pos
            direction = (center - cam_pos).normalized()
            cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()

            out_path = os.path.join(output_dir, f"{prefix}_{view_key}.png").replace("\\", "/")
            render.filepath = out_path
            bpy.ops.render.render(write_still=True)

            rendered_views.append({"view": view_key, "path": out_path})
            image_paths.append(out_path)
    finally:
        render.engine = prev_engine
        render.resolution_x = prev_res_x
        render.resolution_y = prev_res_y
        render.resolution_percentage = prev_res_pct
        render.filepath = prev_filepath
        render.image_settings.file_format = prev_format
        scene.camera = prev_camera
        with contextlib.suppress(Exception):
            bpy.data.objects.remove(cam_obj, do_unlink=True)
        with contextlib.suppress(Exception):
            bpy.data.cameras.remove(cam_data)

    _mark_command("render_qa_views")
    return {
        "ok": True,
        "output": f"Снято {len(rendered_views)} QA-ракурсов ({render.engine}) в {output_dir}.",
        "error": "",
        "data": {
            "outputDir": output_dir.replace("\\", "/"),
            "views": rendered_views,
            "imagePaths": image_paths,
        },
    }


def _execute_in_main_thread(payload: dict) -> dict:
    cmd = str(payload.get("cmd", "ping")).strip().lower()
    if cmd == "ping":
        active_name = bpy.context.active_object.name if bpy.context.active_object else "None"
        return {
            "ok": True,
            "app": "Blender",
            "version": bpy.app.version_string,
            "activeObject": active_name,
            "objectCount": len(bpy.data.objects),
            "output": f"Blender {bpy.app.version_string} готов (активный объект: {active_name}).",
            "error": "",
        }

    if cmd == "inspect_scene":
        return _inspect_scene(payload)

    if cmd == "action":
        return _run_structured_action(payload)

    if cmd != "exec":
        return {"ok": False, "output": "", "error": f"Неизвестная команда: {cmd}"}

    code = str(payload.get("code", ""))
    if not code.strip():
        return {"ok": False, "output": "", "error": "Пустой код скрипта."}

    try:
        bpy.ops.ed.undo_push(message="Universal3DHub AI Command")
    except Exception:
        pass

    stdout_buf = io.StringIO()
    stderr_buf = io.StringIO()
    exec_globals = {
        "__builtins__": __builtins__,
        "bpy": bpy,
        "bmesh": bmesh,
        "Vector": Vector,
        "Matrix": Matrix,
        "Euler": Euler,
        "C": bpy.context,
        "D": bpy.data,
    }

    ok = True
    error_text = ""
    try:
        with contextlib.redirect_stdout(stdout_buf), contextlib.redirect_stderr(stderr_buf):
            exec(compile(code, "<universal3d_hub_ai>", "exec"), exec_globals)
    except Exception:
        ok = False
        error_text = traceback.format_exc()

    _mark_command("exec OK" if ok else "Ошибка exec")

    err_combined = stderr_buf.getvalue()
    if error_text:
        err_combined = f"{err_combined}\n{error_text}".strip()

    return {
        "ok": ok,
        "output": stdout_buf.getvalue().strip(),
        "error": err_combined,
    }


def _timer_poll():
    if not _running:
        return None

    processed = False
    while not _cmd_queue.empty():
        payload, done_event, result_holder = _cmd_queue.get_nowait()
        try:
            result_holder["data"] = _execute_in_main_thread(payload)
        except Exception as exc:
            result_holder["data"] = {"ok": False, "output": "", "error": str(exc)}
        finally:
            done_event.set()
            processed = True

    if processed:
        for window in bpy.context.window_manager.windows:
            for area in window.screen.areas:
                if area.type == "VIEW_3D":
                    area.tag_redraw()

    return 0.08


def _handle_client(conn: socket.socket) -> None:
    try:
        chunks = []
        while True:
            data = conn.recv(65536)
            if not data:
                break
            chunks.append(data)
            if b"\n" in data:
                break

        raw = b"".join(chunks).decode("utf-8", errors="replace").strip()
        if not raw:
            return

        payload = json.loads(raw)
        done_event = threading.Event()
        result_holder: dict = {}
        _cmd_queue.put((payload, done_event, result_holder))

        if not done_event.wait(timeout=120.0):
            resp = {"ok": False, "output": "", "error": "Таймаут выполнения в главном потоке Blender."}
        else:
            resp = result_holder.get("data", {"ok": False, "output": "", "error": "Нет ответа."})

        conn.sendall((json.dumps(resp, ensure_ascii=False) + "\n").encode("utf-8"))
    except Exception as exc:
        with contextlib.suppress(Exception):
            err_json = json.dumps({"ok": False, "output": "", "error": str(exc)}, ensure_ascii=False) + "\n"
            conn.sendall(err_json.encode("utf-8"))
    finally:
        with contextlib.suppress(Exception):
            conn.close()


def _server_loop(port: int) -> None:
    global _server_socket
    try:
        srv = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        srv.bind((HOST, port))
        srv.listen(8)
        srv.settimeout(0.5)
        _server_socket = srv
        _state["connected"] = True

        while _running:
            try:
                conn, _ = srv.accept()
                threading.Thread(target=_handle_client, args=(conn,), daemon=True).start()
            except socket.timeout:
                continue
            except OSError:
                break
    except Exception as exc:
        _state["last_command"] = f"Ошибка сокета: {exc}"
    finally:
        _state["connected"] = False
        if _server_socket is not None:
            with contextlib.suppress(Exception):
                _server_socket.close()
            _server_socket = None


def start_bridge(port: int = DEFAULT_PORT) -> None:
    global _running, _server_thread
    if _running:
        return
    _state["port"] = port
    _running = True
    _server_thread = threading.Thread(target=_server_loop, args=(port,), daemon=True)
    _server_thread.start()
    if not bpy.app.timers.is_registered(_timer_poll):
        bpy.app.timers.register(_timer_poll, first_interval=0.08, persistent=True)


def stop_bridge() -> None:
    global _running, _server_socket
    _running = False
    _state["connected"] = False
    if _server_socket is not None:
        with contextlib.suppress(Exception):
            _server_socket.close()
        _server_socket = None
    if bpy.app.timers.is_registered(_timer_poll):
        bpy.app.timers.unregister(_timer_poll)


class HUB_OT_ToggleBridge(bpy.types.Operator):
    bl_idname = "hub_live.toggle_bridge"
    bl_label = "Вкл / Выкл Live Bridge"
    bl_description = "Запустить или остановить TCP-сервер для связи с Universal 3D Hub"

    def execute(self, context):
        if _running:
            stop_bridge()
            self.report({"INFO"}, "Live Bridge остановлен.")
        else:
            start_bridge(DEFAULT_PORT)
            self.report({"INFO"}, f"Live Bridge запущен на {HOST}:{DEFAULT_PORT}")
        return {"FINISHED"}


class HUB_PT_LivePanel(bpy.types.Panel):
    bl_label = "Universal 3D Hub"
    bl_idname = "HUB_PT_live_panel"
    bl_space_type = "VIEW_3D"
    bl_region_type = "UI"
    bl_category = "3D Hub"

    def draw(self, context):
        layout = self.layout
        box = layout.box()
        status_text = "ПОДКЛЮЧЕНО (Live)" if _state["connected"] else "ОСТАНОВЛЕН"
        box.label(text=f"Статус: {status_text}", icon="LINKED" if _state["connected"] else "UNLINKED")
        box.label(text=f"Порт: {HOST}:{_state['port']}")
        box.label(text=f"Команд выполнено: {_state['commands_count']}")
        box.label(text=f"Последняя: {_state['last_command']} ({_state['last_time']})")

        btn_label = "Остановить Live Bridge" if _running else "Запустить Live Bridge"
        layout.operator("hub_live.toggle_bridge", text=btn_label, icon="PLAY" if not _running else "PAUSE")


CLASSES = (
    HUB_OT_ToggleBridge,
    HUB_PT_LivePanel,
)


def register():
    for cls in CLASSES:
        bpy.utils.register_class(cls)
    if not bpy.app.background:
        start_bridge(DEFAULT_PORT)


def unregister():
    stop_bridge()
    for cls in reversed(CLASSES):
        bpy.utils.unregister_class(cls)


def _parse_headless_args() -> dict:
    argv = sys.argv
    extra = argv[argv.index("--") + 1 :] if "--" in argv else []
    parsed = {
        "command": "",
        "result": "",
        "scene": "",
        "seed_fbx": "",
        "reset_scene": False,
    }
    i = 0
    while i < len(extra):
        tok = extra[i]
        if tok == "--hub-command" and i + 1 < len(extra):
            parsed["command"] = extra[i + 1]
            i += 2
        elif tok == "--hub-result" and i + 1 < len(extra):
            parsed["result"] = extra[i + 1]
            i += 2
        elif tok == "--hub-scene" and i + 1 < len(extra):
            parsed["scene"] = extra[i + 1]
            i += 2
        elif tok == "--hub-seed-fbx" and i + 1 < len(extra):
            parsed["seed_fbx"] = extra[i + 1]
            i += 2
        elif tok == "--hub-reset-scene":
            parsed["reset_scene"] = True
            i += 1
        else:
            i += 1
    return parsed


def _run_headless_cli() -> int:
    args = _parse_headless_args()
    cmd_path = str(args.get("command") or "").strip()
    res_path = str(args.get("result") or "").strip()
    scene_path = str(args.get("scene") or "").strip()
    seed_fbx = str(args.get("seed_fbx") or "").strip()
    reset_scene = bool(args.get("reset_scene"))

    def _write_result(payload_out: dict) -> None:
        if not res_path:
            return
        parent = os.path.dirname(os.path.abspath(res_path))
        if parent:
            os.makedirs(parent, exist_ok=True)
        with open(res_path, "w", encoding="utf-8") as fh:
            json.dump(payload_out, fh, ensure_ascii=False, indent=2)

    try:
        if not cmd_path or not os.path.exists(cmd_path):
            _write_result({"ok": False, "output": "", "error": f"Файл команды не найден: {cmd_path}"})
            return 1

        with open(cmd_path, "r", encoding="utf-8-sig") as fh:
            payload = json.load(fh)

        scene_loaded_from_blend = False
        seeded_from_fbx = False
        if scene_path and os.path.exists(scene_path) and not reset_scene:
            bpy.ops.wm.open_mainfile(filepath=scene_path)
            scene_loaded_from_blend = True
        elif seed_fbx and os.path.exists(seed_fbx):
            cmd_name = str(payload.get("cmd", "")).strip().lower()
            action_name = str(payload.get("action", "")).strip().lower()
            if not (cmd_name == "action" and action_name == "import_fbx"):
                for obj in list(bpy.data.objects):
                    bpy.data.objects.remove(obj, do_unlink=True)
                bpy.ops.import_scene.fbx(
                    filepath=seed_fbx,
                    use_anim=True,
                    automatic_bone_orientation=False,
                )
                seeded_from_fbx = True

        result = _execute_in_main_thread(payload)

        if result.get("ok") and scene_path:
            cmd_name = str(payload.get("cmd", "ping")).strip().lower()
            action_name = str(payload.get("action", "")).strip().lower()
            read_only_actions = {"inspect_scene", "render_qa_views", "validate_scene_qa", "list_addons"}
            should_save = (
                cmd_name == "exec"
                or (cmd_name == "action" and action_name not in read_only_actions)
                or (seeded_from_fbx and not scene_loaded_from_blend)
            )
            if should_save:
                scene_parent = os.path.dirname(os.path.abspath(scene_path))
                if scene_parent:
                    os.makedirs(scene_parent, exist_ok=True)
                bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(scene_path))

        _write_result(result)
        return 0
    except Exception as exc:
        _write_result(
            {
                "ok": False,
                "output": "",
                "error": f"Headless Blender ошибка: {exc}",
            }
        )
        return 1


if __name__ == "__main__":
    if "--hub-command" in sys.argv:
        sys.exit(_run_headless_cli())
    if not bpy.app.background:
        register()
