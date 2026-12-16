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
import tempfile
import threading
import time
import traceback

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector
try:
    from mathutils.bvhtree import BVHTree
except Exception:
    BVHTree = None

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

    if action == "render_qa_views":
        return _render_qa_views(payload)

    if action == "validate_scene_qa":
        return _validate_scene_qa(payload)

    return {"ok": False, "output": "", "error": f"Неизвестное действие Blender: {action}"}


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
    start_bridge(DEFAULT_PORT)


def unregister():
    stop_bridge()
    for cls in reversed(CLASSES):
        bpy.utils.unregister_class(cls)


if __name__ == "__main__":
    register()
