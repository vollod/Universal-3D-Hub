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
import fnmatch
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

    if action in ("search_shape_keys", "get_active_shape_keys"):
        import re as _re
        target_name = payload.get("target")
        meshes = _resolve_target_meshes(target_name) if target_name else [o for o in bpy.context.scene.objects if o.type == "MESH"]
        if not meshes:
            return {"ok": False, "output": "", "error": "Mesh-объекты в сцене не найдены."}

        query_raw = str(payload.get("query") or "").strip().lower()
        category_raw = str(payload.get("category") or "").strip().lower()
        active_only = bool(payload.get("activeOnly", action == "get_active_shape_keys"))
        limit = max(1, int(payload.get("limit", 60)))
        query_tokens = [t for t in _re.split(r"[\s,;|]+", query_raw) if t]

        def _infer_sk_category(sk_name: str) -> str:
            low = sk_name.lower()
            if any(p in low for p in ("facs_", "phm", "smile", "frown", "brow", "blink", "eye", "jaw", "mouth", "lip", "cheek", "nose", "tongue", "expr")):
                return "expressions"
            if any(p in low for p in ("fbm", "pbm", "body", "athletic", "muscular", "heavy", "thin", "slim", "waist", "hip", "chest", "torso", "leg", "arm", "ear")):
                return "shapes"
            if any(p in low for p in ("jcm", "cbs", "mcm", "pose", "corrective")):
                return "pose_controls"
            return "general"

        matches = []
        for m_obj in meshes:
            sk_data = getattr(m_obj.data, "shape_keys", None)
            if not sk_data:
                continue
            for kb in sk_data.key_blocks:
                if kb.name == "Basis":
                    continue
                is_active = abs(float(kb.value)) > 1e-4
                if active_only and not is_active:
                    continue
                sk_cat = _infer_sk_category(kb.name)
                if category_raw and category_raw not in sk_cat and category_raw not in kb.name.lower():
                    continue
                hay = f"{kb.name} {sk_cat}".lower()
                if query_tokens and not all(tok in hay for tok in query_tokens):
                    continue
                matches.append({
                    "mesh": m_obj.name,
                    "name": kb.name,
                    "category": sk_cat,
                    "value": round(float(kb.value), 5),
                    "min": round(float(kb.slider_min), 5),
                    "max": round(float(kb.slider_max), 5),
                    "active": is_active,
                })
                if len(matches) >= limit:
                    break
            if len(matches) >= limit:
                break

        _mark_command(action)
        return {
            "ok": True,
            "output": f"Shape Keys ({'активные' if active_only else 'поиск'}): найдено {len(matches)}.",
            "error": "",
            "data": {"matchCount": len(matches), "activeOnly": active_only, "category": category_raw, "matches": matches},
        }

    if action == "set_shape_keys":
        import re as _re
        target_name = payload.get("target")
        meshes = _resolve_target_meshes(target_name)
        if not meshes:
            return {"ok": False, "output": "", "error": "Целевой Mesh-объект не найден."}
        mesh_obj = meshes[0]
        if not mesh_obj.data.shape_keys:
            mesh_obj.shape_key_add(name="Basis", from_mix=False)

        shape_items = payload.get("shapes") or payload.get("shapeKeys") or payload.get("morphs") or {}
        if isinstance(shape_items, list):
            items_iter = [
                (str(x.get("name", "")).strip(), float(x.get("value", 0.0)), x.get("frame"))
                for x in shape_items
                if isinstance(x, dict) and str(x.get("name", "")).strip()
            ]
        elif isinstance(shape_items, dict):
            items_iter = [(str(k).strip(), float(v), None) for k, v in shape_items.items() if str(k).strip()]
        else:
            s_name = str(payload.get("name", "")).strip()
            items_iter = [(s_name, float(payload.get("value", 1.0)), None)] if s_name else []

        if not items_iter:
            return {"ok": False, "output": "", "error": "Не указаны Shape Keys для изменения."}

        def _norm_sk(s: str) -> str:
            return _re.sub(r"[\s_\-]+", "", s.strip().lower())

        _SYNONYMS = {
            "elfears": ["elf", "earpoint", "pointedear", "ear"],
            "pointedears": ["earpoint", "elf", "pointed", "ear"],
            "smile": ["smile", "grin", "happy", "mouthsmile"],
            "frown": ["frown", "sad", "scowl"],
            "blink": ["blink", "eyesclosed", "eyeclose"],
            "athletic": ["athletic", "fitness", "muscular", "tone"],
            "muscular": ["muscular", "fitness", "athletic", "bodybuilder"],
            "slim": ["slim", "thin", "slender"],
            "heavy": ["heavy", "voluptuous", "weight"],
            "fangs": ["fang", "canine", "vampire"],
        }

        def _resolve_shape_key_block(key_blocks, query_name: str):
            exact = key_blocks.get(query_name)
            if exact is not None:
                return exact
            q_norm = _norm_sk(query_name)
            candidates = [kb for kb in key_blocks if kb.name != "Basis"]
            for kb in candidates:
                if _norm_sk(kb.name) == q_norm:
                    return kb
            if match_by_substring:
                q_tokens = [t for t in _re.split(r"[\s_\-]+", query_name.strip().lower()) if t]
                sub_hits = [kb for kb in candidates if all(tok in kb.name.lower() for tok in q_tokens)]
                if sub_hits:
                    sub_hits.sort(key=lambda kb: len(kb.name))
                    return sub_hits[0]
                syn_terms = _SYNONYMS.get(q_norm, [])
                if syn_terms:
                    syn_hits = [kb for kb in candidates if any(term in _norm_sk(kb.name) for term in syn_terms)]
                    if syn_hits:
                        syn_hits.sort(key=lambda kb: len(kb.name))
                        return syn_hits[0]
            return None

        clamp_to_limits = bool(payload.get("clampToLimits", True))
        match_by_substring = bool(payload.get("matchBySubstring", True))
        reset_others = bool(payload.get("resetOthers", payload.get("reset_others", False)))
        clamp_min_override = payload.get("clampMin")
        clamp_max_override = payload.get("clampMax")
        default_frame = payload.get("frame")

        applied = []
        clamped = []
        reset_keys = []
        missing = []
        touched_names = set()

        for sk_name, sk_val, item_frame in items_iter:
            kb = _resolve_shape_key_block(mesh_obj.data.shape_keys.key_blocks, sk_name)
            if kb is None:
                missing.append(sk_name)
                continue

            val = float(sk_val)
            if clamp_to_limits:
                orig_val = val
                s_min = float(kb.slider_min)
                s_max = float(kb.slider_max)
                if s_max > s_min:
                    val = max(s_min, min(s_max, val))
                if clamp_min_override is not None:
                    val = max(float(clamp_min_override), val)
                if clamp_max_override is not None:
                    val = min(float(clamp_max_override), val)
                if abs(val - orig_val) > 1e-6:
                    clamped.append(f"{kb.name}: {orig_val} -> {val}")

            kb.value = val
            eff_frame = item_frame if item_frame is not None else default_frame
            if eff_frame is not None:
                f_int = int(eff_frame)
                bpy.context.scene.frame_set(f_int)
                kb.keyframe_insert(data_path="value", frame=f_int)

            touched_names.add(kb.name)
            applied.append(f"{kb.name}={val}")

        if reset_others:
            for kb in mesh_obj.data.shape_keys.key_blocks:
                if kb.name == "Basis" or kb.name in touched_names:
                    continue
                if abs(float(kb.value)) > 1e-4:
                    kb.value = 0.0
                    if default_frame is not None:
                        kb.keyframe_insert(data_path="value", frame=int(default_frame))
                    reset_keys.append(kb.name)

        _mark_command(action)
        return {
            "ok": True,
            "output": (
                f"Shape Keys на {mesh_obj.name}: {', '.join(applied) or 'не найдены'}"
                + (f" (ограничено: {len(clamped)})" if clamped else "")
                + (f" (сброшено: {len(reset_keys)})" if reset_keys else "")
                + (f" (пропущено: {', '.join(missing)})" if missing else "")
            ),
            "error": "",
            "data": {
                "mesh": mesh_obj.name,
                "applied": applied,
                "clamped": clamped,
                "reset": reset_keys,
                "missing": missing,
            },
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

    if action in ("assign_pbr_material", "material_texture_swap", "swap_material", "set_material_pbr"):
        return _material_texture_swap(payload)

    if action == "pose_to_pose_ik" or action == "apply_foot_ik_contacts":
        return _apply_foot_ik_contacts(payload)

    if action in ("fit_clothing_cross_gen", "cross_gen_fit_clothing", "fit_cross_gen"):
        return _fit_clothing_cross_gen(payload)

    if action in ("fit_clothing_layers", "fit_layers", "layered_fit_clothing"):
        return _fit_clothing_layers(payload)

    if action in ("rigid_bone_attach", "attach_rigid_to_bone", "bone_attach_rigid"):
        return _rigid_bone_attach(payload)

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


_WARDROBE_LAYER_PRIORITY = {
    "body": 0,
    "underwear": 1,
    "clothing": 2,
    "armor": 3,
    "outerwear": 3,
    "accessories": 3,
    "shoes": 4,
    "jewelry": 5,
}

_DEFAULT_LAYER_OFFSET_M = {
    "underwear": 0.002,
    "clothing": 0.0045,
    "armor": 0.007,
    "outerwear": 0.0065,
    "accessories": 0.005,
    "shoes": 0.0035,
    "jewelry": 0.0,
}

_RIGID_BONE_ALIASES = {
    "head": ("head", "Head", "head_01"),
    "neck": ("neck_01", "neck", "Neck", "neckLower", "neckUpper"),
    "neck_01": ("neck_01", "neck", "Neck", "neckLower", "neckUpper"),
    "hand_l": ("hand_l", "lHand", "l_hand", "LeftHand", "mixamorig:LeftHand"),
    "hand_r": ("hand_r", "rHand", "r_hand", "RightHand", "mixamorig:RightHand"),
    "foot_l": ("foot_l", "lFoot", "l_foot", "LeftFoot", "mixamorig:LeftFoot"),
    "foot_r": ("foot_r", "rFoot", "r_foot", "RightFoot", "mixamorig:RightFoot"),
    "spine_01": ("spine_01", "abdomenLower", "abdomen", "Spine", "spine"),
    "spine_02": ("spine_02", "abdomenUpper", "chestLower", "chest", "Spine1"),
    "spine_03": ("spine_03", "chestUpper", "chest", "UpperChest", "Spine2"),
    "pelvis": ("pelvis", "hip", "Hips", "Pelvis"),
    "lowerarm_l": ("lowerarm_l", "lForearm", "lForeArm", "l_forearm", "LeftForeArm"),
    "lowerarm_r": ("lowerarm_r", "rForearm", "rForeArm", "r_forearm", "RightForeArm"),
    "clavicle_l": ("clavicle_l", "lCollar", "l_collar", "LeftShoulder"),
    "clavicle_r": ("clavicle_r", "rCollar", "r_collar", "RightShoulder"),
}


def _normalize_wardrobe_layer(raw_layer: str | None, obj_name: str = "") -> str:
    text = (raw_layer or "").strip().lower()
    if text:
        if any(k in text for k in ("underwear", "lingerie", "panties", "briefs", "bra", "bikini", "under", "бель")):
            return "underwear"
        if any(k in text for k in ("jewel", "ring", "earring", "glass", "eyewear", "choker", "necklace", "crown", "tiara", "watch", "piercing", "rigid", "украш", "очк", "серьг", "кольц")):
            return "jewelry"
        if any(k in text for k in ("shoe", "heel", "boot", "sneaker", "sandal", "footwear", "обув", "туфл", "сапог", "каблук")):
            return "shoes"
        if any(k in text for k in ("armor", "outer", "coat", "jacket", "cape", "cloak", "belt", "broach", "брон", "пальт", "плащ", "куртк")):
            return "armor"
        if any(k in text for k in ("accessor", "prop", "аксессуар")):
            return "accessories"
        if any(k in text for k in ("body", "skin", "тело", "кож")):
            return "body"
        if any(k in text for k in ("cloth", "dress", "shirt", "pants", "skirt", "top", "одежд", "плать")):
            return "clothing"

    lower = obj_name.lower()
    if any(k in lower for k in ("chair", "sofa", "couch", "bed", "table", "desk", "bench", "stool", "throne", "furniture")):
        return "furniture"
    if any(k in lower for k in ("earring", "necklace", "bracelet", "choker", "glasses", "eyewear", "sunglass", "tiara", "crown", "hairpin", "broach", "pendant", "piercing", "jewelry", "ring")):
        return "jewelry"
    if any(k in lower for k in ("shoe", "heel", "boot", "sneaker", "sandal", "pump", "loafer", "slipper", "stiletto", "footwear")):
        return "shoes"
    if any(k in lower for k in ("underwear", "lingerie", "panties", "briefs", "bra", "bikini", "boxer", "thong")):
        return "underwear"
    if any(k in lower for k in ("armor", "cuirass", "pauldron", "trench", "overcoat", "cape", "cloak", "shield", "holster")):
        return "armor"
    if any(k in lower for k in ("body", "skin", "genesis", "zoi_female", "zoi_male", "character_base")):
        return "body"
    return "clothing"


def _infer_default_bone_for_accessory(obj, body_obj=None) -> str:
    lower = obj.name.lower()
    if any(k in lower for k in ("earring", "ear", "glass", "eyewear", "sunglass", "tiara", "crown", "hair", "hat", "cap", "helm", "head", "nose", "lip")):
        return "head"
    if any(k in lower for k in ("necklace", "choker", "collar", "pendant", "neck")):
        return "neck_01"
    if any(k in lower for k in ("ring_l", "l_ring", "bracelet_l", "watch_l", "glove_l", "hand_l", "lhand")):
        return "hand_l"
    if any(k in lower for k in ("ring_r", "r_ring", "bracelet_r", "watch_r", "glove_r", "hand_r", "rhand")):
        return "hand_r"
    if any(k in lower for k in ("ring", "bracelet", "watch")):
        return "hand_l"
    if any(k in lower for k in ("shoe_l", "boot_l", "heel_l", "anklet_l", "foot_l", "lfoot")):
        return "foot_l"
    if any(k in lower for k in ("shoe_r", "boot_r", "heel_r", "anklet_r", "foot_r", "rfoot")):
        return "foot_r"
    if any(k in lower for k in ("belt", "waist", "hip", "holster", "pelvis")):
        return "pelvis"

    if body_obj is not None and obj.bound_box and body_obj.bound_box:
        body_zs = [(body_obj.matrix_world @ Vector(c)).z for c in body_obj.bound_box]
        obj_zs = [(obj.matrix_world @ Vector(c)).z for c in obj.bound_box]
        if body_zs and obj_zs:
            bmin, bmax = min(body_zs), max(body_zs)
            span = max(bmax - bmin, 0.05)
            obj_center_z = (min(obj_zs) + max(obj_zs)) * 0.5
            frac = (obj_center_z - bmin) / span
            if frac >= 0.86:
                return "head"
            if frac >= 0.78:
                return "neck_01"
            if frac >= 0.56:
                return "spine_02"
            if frac >= 0.40:
                return "pelvis"
            return "foot_l"
    return "head"


def _resolve_armature_bone_name(arm_obj, requested_bone: str | None) -> str | None:
    if arm_obj is None or arm_obj.data is None or not arm_obj.data.bones:
        return None
    req = (requested_bone or "").strip()
    bones = arm_obj.data.bones
    if not req:
        req = "head"

    if req in bones:
        return req

    lower_map = {b.name.lower(): b.name for b in bones}
    req_low = req.lower()
    if req_low in lower_map:
        return lower_map[req_low]

    stripped_map = {_SUFFIX_RE.sub("", b.name).lower(): b.name for b in bones}
    if req_low in stripped_map:
        return stripped_map[req_low]

    candidates = _RIGID_BONE_ALIASES.get(req_low, (req,))
    for cand in candidates:
        if cand in bones:
            return cand
        c_low = cand.lower()
        if c_low in lower_map:
            return lower_map[c_low]
        if c_low in stripped_map:
            return stripped_map[c_low]

    for b in bones:
        if req_low in b.name.lower():
            return b.name
    return None


def _transfer_weights_with_shape_key_safety(
    src_mesh,
    dst_mesh,
    target_arm=None,
    clear_existing: bool = True,
    limit_weights: int = 4,
) -> tuple[bool, str]:
    if src_mesh is None or len(src_mesh.vertex_groups) == 0:
        return False, "none"

    if clear_existing:
        dst_mesh.vertex_groups.clear()

    transfer_method = "none"
    weights_done = False
    has_shape_keys = bool(dst_mesh.data.shape_keys and len(dst_mesh.data.shape_keys.key_blocks) > 0)

    if not has_shape_keys:
        try:
            bpy.ops.object.select_all(action="DESELECT")
            dst_mesh.select_set(True)
            bpy.context.view_layer.objects.active = dst_mesh
            dt = dst_mesh.modifiers.new(name="Hub_CrossGen_WeightTransfer", type="DATA_TRANSFER")
            dt.object = src_mesh
            dt.use_vert_data = True
            dt.data_types_verts = {"VGROUP_WEIGHTS"}
            dt.vert_mapping = "POLYINTERP_NEAREST"
            bpy.ops.object.datalayout_transfer(modifier=dt.name)
            bpy.ops.object.modifier_apply(modifier=dt.name)
            transfer_method = "DATA_TRANSFER"
            weights_done = True
        except Exception:
            with contextlib.suppress(Exception):
                m_dt = dst_mesh.modifiers.get("Hub_CrossGen_WeightTransfer")
                if m_dt is not None:
                    dst_mesh.modifiers.remove(m_dt)
            _transfer_weights_kdtree_fallback(src_mesh, dst_mesh, clear_existing=clear_existing)
            transfer_method = "KDTree"
            weights_done = True
    else:
        try:
            bpy.ops.object.select_all(action="DESELECT")
            dst_mesh.select_set(True)
            src_mesh.select_set(True)
            bpy.context.view_layer.objects.active = src_mesh
            bpy.ops.object.data_transfer(
                data_type="VGROUP_WEIGHTS",
                vert_mapping="POLYINTERP_NEAREST",
                layers_select_src="ALL",
                layers_select_dst="NAME",
            )
            if len(dst_mesh.vertex_groups) > 0:
                transfer_method = "op_data_transfer"
                weights_done = True
            else:
                _transfer_weights_kdtree_fallback(src_mesh, dst_mesh, clear_existing=clear_existing)
                transfer_method = "KDTree"
                weights_done = True
        except Exception:
            _transfer_weights_kdtree_fallback(src_mesh, dst_mesh, clear_existing=clear_existing)
            transfer_method = "KDTree"
            weights_done = True

    if target_arm is not None:
        arm_mod = next((m for m in dst_mesh.modifiers if m.type == "ARMATURE"), None)
        if arm_mod is None:
            arm_mod = dst_mesh.modifiers.new(name="Armature", type="ARMATURE")
        arm_mod.object = target_arm
        if dst_mesh.parent != target_arm or dst_mesh.parent_type == "BONE":
            saved_mw = dst_mesh.matrix_world.copy()
            dst_mesh.parent = target_arm
            dst_mesh.parent_type = "OBJECT"
            dst_mesh.matrix_world = saved_mw

    if len(dst_mesh.vertex_groups) > 0:
        bpy.ops.object.select_all(action="DESELECT")
        dst_mesh.select_set(True)
        bpy.context.view_layer.objects.active = dst_mesh
        bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=limit_weights)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)

    return weights_done, transfer_method


def _rigid_bone_attach_single(
    obj,
    arm_obj,
    requested_bone: str | None,
    attach_mode: str = "bone_parent",
    remove_shrinkwrap: bool = True,
    snap_to_bone: bool = False,
    location_offset=None,
    rotation_offset_deg=None,
    body_obj=None,
) -> dict:
    if remove_shrinkwrap:
        for m in list(obj.modifiers):
            if m.type == "SHRINKWRAP" or m.name.startswith("Hub_CrossGen_Shrinkwrap") or m.name.startswith("Hub_Layer_Shrinkwrap"):
                obj.modifiers.remove(m)

    bone_query = requested_bone or _infer_default_bone_for_accessory(obj, body_obj)
    resolved_bone = _resolve_armature_bone_name(arm_obj, bone_query)
    if not resolved_bone:
        raise ValueError(f"Целевая кость '{bone_query}' не найдена в скелете '{arm_obj.name}'.")

    mode_clean = (attach_mode or "bone_parent").strip().lower()
    if mode_clean not in ("bone_parent", "child_of", "vertex_group"):
        mode_clean = "bone_parent"

    pbone = arm_obj.pose.bones.get(resolved_bone)
    bone_obj = arm_obj.data.bones.get(resolved_bone)

    # Очищаем старый CHILD_OF, если переключаемся
    for c in list(obj.constraints):
        if c.type == "CHILD_OF" and c.name.startswith("Hub_RigidAttach"):
            obj.constraints.remove(c)

    if mode_clean == "bone_parent":
        # Удаляем Armature-модификатор с украшения, чтобы оно не растягивалось скином
        for m in list(obj.modifiers):
            if m.type == "ARMATURE":
                obj.modifiers.remove(m)
        saved_mw = obj.matrix_world.copy()
        obj.parent = arm_obj
        obj.parent_type = "BONE"
        obj.parent_bone = resolved_bone
        if snap_to_bone and bone_obj is not None:
            bone_world_pos = arm_obj.matrix_world @ (pbone.head if pbone else bone_obj.head_local)
            obj.matrix_world = Matrix.Translation(bone_world_pos)
        else:
            obj.matrix_world = saved_mw
    elif mode_clean == "child_of":
        for m in list(obj.modifiers):
            if m.type == "ARMATURE":
                obj.modifiers.remove(m)
        if obj.parent == arm_obj and obj.parent_type == "BONE":
            saved_mw = obj.matrix_world.copy()
            obj.parent = None
            obj.parent_type = "OBJECT"
            obj.matrix_world = saved_mw
        con = obj.constraints.new(type="CHILD_OF")
        con.name = f"Hub_RigidAttach_{resolved_bone}"
        con.target = arm_obj
        con.subtarget = resolved_bone
        if snap_to_bone and pbone is not None:
            con.inverse_matrix = Matrix.Identity(4)
        elif pbone is not None:
            bone_world = arm_obj.matrix_world @ pbone.matrix
            with contextlib.suppress(Exception):
                con.inverse_matrix = bone_world.inverted()
    else:
        # rigid vertex_group (1.0 вес одной кости — безопасно для экспорта в FBX/UE5/Unity без деформации Shrinkwrap)
        if obj.type == "MESH" and obj.data is not None:
            obj.vertex_groups.clear()
            vg = obj.vertex_groups.new(name=resolved_bone)
            all_indices = [v.index for v in obj.data.vertices]
            if all_indices:
                vg.add(all_indices, 1.0, "REPLACE")
            arm_mod = next((m for m in obj.modifiers if m.type == "ARMATURE"), None)
            if arm_mod is None:
                arm_mod = obj.modifiers.new(name="Armature", type="ARMATURE")
            arm_mod.object = arm_obj
            saved_mw = obj.matrix_world.copy()
            obj.parent = arm_obj
            obj.parent_type = "OBJECT"
            obj.matrix_world = saved_mw

    if isinstance(location_offset, (list, tuple)) and len(location_offset) == 3:
        obj.location = (
            float(obj.location[0]) + float(location_offset[0]),
            float(obj.location[1]) + float(location_offset[1]),
            float(obj.location[2]) + float(location_offset[2]),
        )

    if isinstance(rotation_offset_deg, (list, tuple)) and len(rotation_offset_deg) == 3:
        obj.rotation_euler = (
            float(obj.rotation_euler[0]) + math.radians(float(rotation_offset_deg[0])),
            float(obj.rotation_euler[1]) + math.radians(float(rotation_offset_deg[1])),
            float(obj.rotation_euler[2]) + math.radians(float(rotation_offset_deg[2])),
        )

    return {
        "mesh": obj.name,
        "layer": _normalize_wardrobe_layer(None, obj.name),
        "mode": "rigid_bone_attach",
        "attachMode": mode_clean,
        "bone": resolved_bone,
        "armature": arm_obj.name,
        "shrinkwrapRemoved": remove_shrinkwrap,
        "shapeKeysCount": len(obj.data.shape_keys.key_blocks) if (obj.type == "MESH" and obj.data and obj.data.shape_keys) else 0,
    }


def _rigid_bone_attach(payload: dict) -> dict:
    body_obj, target_arm = _resolve_cross_gen_body_and_armature(payload)
    if target_arm is None:
        return {
            "ok": False,
            "output": "",
            "error": "Целевой скелет (Armature) для жёсткого крепления украшения не найден в сцене Blender.",
        }

    candidate_names: list[str] = []
    for key in ("object", "itemName", "targetMesh", "name", "accessory", "jewelry"):
        val = payload.get(key)
        if val and str(val).strip():
            for part in str(val).split(","):
                s = part.strip()
                if s and s not in candidate_names:
                    candidate_names.append(s)

    raw_items = payload.get("items")
    if isinstance(raw_items, (list, tuple)):
        for it in raw_items:
            s = str(it).strip()
            if s and s not in candidate_names:
                candidate_names.append(s)

    if not candidate_names:
        return {
            "ok": False,
            "output": "",
            "error": "Укажите object / itemName / items (имя украшения или аксессуара в сцене) для rigid_bone_attach.",
        }

    requested_bone = str(payload.get("bone") or payload.get("attachToBone") or "").strip() or None
    attach_mode = str(payload.get("attachMode") or "bone_parent").strip().lower()
    remove_shrinkwrap = _parse_bool_flag(payload.get("removeShrinkwrap"), True)
    snap_to_bone = _parse_bool_flag(payload.get("snapToBone"), False)
    location_offset = payload.get("locationOffset")
    rotation_offset_deg = payload.get("rotationOffsetDeg")

    prev_active = bpy.context.view_layer.objects.active
    with contextlib.suppress(Exception):
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")

    attached = []
    try:
        for obj_name in candidate_names:
            obj = bpy.data.objects.get(obj_name)
            if obj is None or obj == body_obj or obj == target_arm:
                return {
                    "ok": False,
                    "output": "",
                    "error": f"Объект украшения/аксессуара '{obj_name}' не найден в сцене Blender.",
                }
            res_item = _rigid_bone_attach_single(
                obj=obj,
                arm_obj=target_arm,
                requested_bone=requested_bone,
                attach_mode=attach_mode,
                remove_shrinkwrap=remove_shrinkwrap,
                snap_to_bone=snap_to_bone,
                location_offset=location_offset,
                rotation_offset_deg=rotation_offset_deg,
                body_obj=body_obj,
            )
            attached.append(res_item)
        bpy.context.view_layer.update()
    except ValueError as ve:
        return {"ok": False, "output": "", "error": str(ve)}
    finally:
        with contextlib.suppress(Exception):
            bpy.context.view_layer.objects.active = prev_active

    _mark_command("rigid_bone_attach")
    bones_desc = ", ".join(f"{a['mesh']}->{a['bone']}" for a in attached)
    return {
        "ok": True,
        "output": f"Жёсткое крепление к кости ({attach_mode}) без искажения Shrinkwrap выполнено: {bones_desc}.",
        "error": "",
        "data": {
            "armature": target_arm.name,
            "attachMode": attach_mode,
            "attachedItems": attached,
        },
    }


def _fit_clothing_layers(payload: dict) -> dict:
    scene = bpy.context.scene
    body_obj, target_arm = _resolve_cross_gen_body_and_armature(payload)
    if body_obj is None:
        return {
            "ok": False,
            "output": "",
            "error": "Целевой меш тела (bodyTarget/target) не найден в сцене Blender.",
        }

    default_wrap_mode = str(payload.get("wrapMode", "OUTSIDE_SURFACE")).strip().upper()
    if default_wrap_mode not in ("OUTSIDE_SURFACE", "ON_SURFACE", "ABOVE_SURFACE", "OUTSIDE"):
        return {
            "ok": False,
            "output": "",
            "error": f"Недопустимый wrapMode='{default_wrap_mode}'. Допустимы: OUTSIDE_SURFACE, ON_SURFACE, ABOVE_SURFACE, OUTSIDE.",
        }

    body_zs = [(body_obj.matrix_world @ Vector(c)).z for c in body_obj.bound_box]
    body_height = max(body_zs) - min(body_zs) if body_zs else 1.7
    unit_scale_ratio = max(body_height / 1.7, 0.01)

    global_offset_override = payload.get("shrinkwrapOffset")
    if global_offset_override is not None:
        global_offset_override = float(global_offset_override)
        if not math.isfinite(global_offset_override) or global_offset_override < 0.0:
            return {
                "ok": False,
                "output": "",
                "error": f"Некорректный shrinkwrapOffset={global_offset_override} (должен быть >= 0).",
            }

    do_shrinkwrap = _parse_bool_flag(payload.get("shrinkwrap"), True)
    do_transfer = _parse_bool_flag(payload.get("transferWeights"), True)
    clear_existing_weights = _parse_bool_flag(payload.get("clearExistingWeights"), True)
    limit_weights = max(1, min(8, int(payload.get("limitWeights", 4))))
    do_corrective = _parse_bool_flag(payload.get("correctiveSmooth"), True)
    smooth_factor = max(0.0, min(1.0, float(payload.get("smoothFactor", 0.5))))
    smooth_iterations = max(1, min(30, int(payload.get("smoothIterations", 5))))
    keep_corrective = _parse_bool_flag(payload.get("keepCorrectiveSmoothModifier"), True)
    default_attach_mode = str(payload.get("attachMode") or "bone_parent").strip().lower()
    default_weight_source = str(payload.get("weightSource") or "auto").strip().lower()
    run_qa = _parse_bool_flag(payload.get("validateQa"), True)
    floor_z = float(payload.get("floorZ", 0.0))

    raw_layers = payload.get("layers")
    layer_specs: list[dict] = []

    if isinstance(raw_layers, (list, tuple)) and len(raw_layers) > 0:
        for idx, entry in enumerate(raw_layers):
            if isinstance(entry, str):
                name = entry.strip()
                if not name:
                    continue
                obj = bpy.data.objects.get(name)
                if obj is None or obj == body_obj:
                    continue
                layer_kind = _normalize_wardrobe_layer(None, obj.name)
                layer_specs.append({
                    "obj": obj,
                    "layer": layer_kind,
                    "priority": _WARDROBE_LAYER_PRIORITY.get(layer_kind, 2),
                    "index": idx,
                    "raw": {},
                })
            elif isinstance(entry, dict):
                obj_name = str(entry.get("name") or entry.get("itemName") or entry.get("object") or entry.get("mesh") or "").strip()
                if not obj_name:
                    continue
                obj = bpy.data.objects.get(obj_name)
                if obj is None or obj == body_obj:
                    continue
                layer_kind = _normalize_wardrobe_layer(entry.get("layer") or entry.get("category"), obj.name)
                explicit_prio = entry.get("priority")
                prio = int(explicit_prio) if explicit_prio is not None else _WARDROBE_LAYER_PRIORITY.get(layer_kind, 2)
                layer_specs.append({
                    "obj": obj,
                    "layer": layer_kind,
                    "priority": prio,
                    "index": idx,
                    "raw": entry,
                })
    else:
        has_explicit_items = bool(
            payload.get("items")
            or payload.get("itemName")
            or payload.get("clothing")
            or payload.get("clothMesh")
            or payload.get("garment")
        )
        meshes = _resolve_cross_gen_clothing_meshes(payload, body_obj) if has_explicit_items else []
        if not has_explicit_items:
            # Автообнаружение всех видимых слоёв (бельё, одежда, броня, обувь, украшения) в сцене
            for o in scene.objects:
                if o.type != "MESH" or o.data is None or o == body_obj or not o.visible_get():
                    continue
                lk = _normalize_wardrobe_layer(None, o.name)
                if lk not in ("body", "furniture"):
                    meshes.append(o)
        for idx, obj in enumerate(meshes):
            layer_kind = _normalize_wardrobe_layer(None, obj.name)
            layer_specs.append({
                "obj": obj,
                "layer": layer_kind,
                "priority": _WARDROBE_LAYER_PRIORITY.get(layer_kind, 2),
                "index": idx,
                "raw": {},
            })

    if not layer_specs:
        return {
            "ok": False,
            "output": "",
            "error": "Слои одежды/обуви/украшений для послойной подгонки не найдены (укажите layers или items).",
        }

    # Детерминированная сортировка по стеку: body(0) -> underwear(1) -> clothing(2) -> armor(3) -> shoes(4) -> jewelry(5)
    layer_specs.sort(key=lambda s: (s["priority"], s["index"]))

    prev_active = bpy.context.view_layer.objects.active
    with contextlib.suppress(Exception):
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")

    fitted_surface_chain: list[tuple[object, float]] = [(body_obj, 0.0)]
    fitted_details = []
    rigid_details = []
    bvh_available = BVHTree is not None

    try:
        for spec in layer_specs:
            cloth = spec["obj"]
            layer_kind = spec["layer"]
            entry = spec["raw"]

            explicit_mode = str(entry.get("mode") or "auto").strip().lower()
            requested_bone = str(entry.get("bone") or entry.get("attachToBone") or "").strip() or None
            is_rigid = (
                explicit_mode == "rigid"
                or (explicit_mode != "shrinkwrap" and (layer_kind == "jewelry" or requested_bone is not None))
            )

            if is_rigid:
                if target_arm is None:
                    return {
                        "ok": False,
                        "output": "",
                        "error": f"Для жёсткого крепления '{cloth.name}' требуется скелет (Armature), но он не найден.",
                    }
                rigid_info = _rigid_bone_attach_single(
                    obj=cloth,
                    arm_obj=target_arm,
                    requested_bone=requested_bone,
                    attach_mode=str(entry.get("attachMode") or default_attach_mode),
                    remove_shrinkwrap=_parse_bool_flag(entry.get("removeShrinkwrap"), True),
                    snap_to_bone=_parse_bool_flag(entry.get("snapToBone"), False),
                    location_offset=entry.get("locationOffset"),
                    rotation_offset_deg=entry.get("rotationOffsetDeg"),
                    body_obj=body_obj,
                )
                rigid_details.append(rigid_info)
                fitted_details.append(rigid_info)
                continue

            raw_layer_offset = entry.get("offset") if entry.get("offset") is not None else entry.get("shrinkwrapOffset")
            if raw_layer_offset is not None:
                layer_offset = float(raw_layer_offset)
            elif global_offset_override is not None:
                layer_offset = float(global_offset_override)
            else:
                base_off = _DEFAULT_LAYER_OFFSET_M.get(layer_kind, 0.0045)
                layer_offset = round(base_off * unit_scale_ratio, 5)

            if not math.isfinite(layer_offset) or layer_offset < 0.0:
                return {
                    "ok": False,
                    "output": "",
                    "error": f"Некорректный offset={layer_offset} для слоя '{cloth.name}'.",
                }

            item_wrap_mode = str(entry.get("wrapMode") or default_wrap_mode).strip().upper()
            item_shrinkwrap = _parse_bool_flag(entry.get("shrinkwrap"), do_shrinkwrap)
            item_transfer = _parse_bool_flag(entry.get("transferWeights"), do_transfer)
            item_corrective = _parse_bool_flag(entry.get("correctiveSmooth"), do_corrective)
            item_keep_cs = _parse_bool_flag(entry.get("keepCorrectiveSmoothModifier"), keep_corrective)
            item_limit_weights = max(1, min(8, int(entry.get("limitWeights", limit_weights))))
            item_weight_source = str(entry.get("weightSource") or default_weight_source).strip().lower()

            overlap_body_before = _count_mesh_bvh_overlap(body_obj, cloth)
            prev_layer_obj = fitted_surface_chain[-1][0] if len(fitted_surface_chain) > 1 else None
            overlap_prev_before = _count_mesh_bvh_overlap(prev_layer_obj, cloth) if prev_layer_obj is not None else None

            # 1) Послойный Shrinkwrap с сохранением Shape Keys:
            #    сначала по body_obj (базовая форма), затем OUTSIDE по всем предыдущим слоям (чтобы не просвечивали)
            shrinkwrap_targets_applied: list[str] = []
            if item_shrinkwrap:
                saved_arm_vis = []
                for m in cloth.modifiers:
                    if m.type == "ARMATURE":
                        saved_arm_vis.append((m, m.show_viewport))
                        m.show_viewport = False

                try:
                    for idx_ref, (ref_obj, ref_offset) in enumerate(fitted_surface_chain):
                        sw_name = f"Hub_Layer_Shrinkwrap_{idx_ref}"
                        old_sw = cloth.modifiers.get(sw_name)
                        if old_sw is not None:
                            cloth.modifiers.remove(old_sw)

                        sw = cloth.modifiers.new(name=sw_name, type="SHRINKWRAP")
                        sw.target = ref_obj
                        sw.wrap_method = "NEAREST_SURFACEPOINT"
                        if idx_ref == 0:
                            sw.wrap_mode = item_wrap_mode
                            sw.offset = layer_offset
                        else:
                            # Для поверх-лежащих слоёв выталкиваем только провалившиеся внутрь вершины (OUTSIDE)
                            sw.wrap_mode = "OUTSIDE"
                            sw.offset = max(round(0.0015 * unit_scale_ratio, 5), round(abs(layer_offset - ref_offset), 5))
                        sw.use_negative_direction = False
                        with contextlib.suppress(Exception):
                            idx_mod = cloth.modifiers.find(sw.name)
                            if idx_mod > 0:
                                cloth.modifiers.move(idx_mod, 0)

                        _apply_or_bake_modifier_safe(cloth, sw.name)
                        shrinkwrap_targets_applied.append(ref_obj.name)
                finally:
                    for m, vis in saved_arm_vis:
                        with contextlib.suppress(Exception):
                            m.show_viewport = vis

            # 2) Перенос весов от предыдущего слоя (если указан previous_layer и есть группы) или тела + Armature
            weight_src = (
                prev_layer_obj
                if (item_weight_source == "previous_layer" and prev_layer_obj is not None and len(prev_layer_obj.vertex_groups) > 0)
                else body_obj
            )
            weights_done = False
            transfer_method = "none"
            if item_transfer:
                weights_done, transfer_method = _transfer_weights_with_shape_key_safety(
                    src_mesh=weight_src,
                    dst_mesh=cloth,
                    target_arm=target_arm,
                    clear_existing=clear_existing_weights,
                    limit_weights=item_limit_weights,
                )

            # 3) Corrective Smooth после Armature (защищая Shape Keys при отключённом keepCorrectiveSmoothModifier)
            corrective_done = False
            if item_corrective:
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
                if not item_keep_cs:
                    _apply_or_bake_modifier_safe(cloth, cs.name)
                corrective_done = True

            bpy.context.view_layer.update()
            overlap_body_after = _count_mesh_bvh_overlap(body_obj, cloth)
            overlap_prev_after = _count_mesh_bvh_overlap(prev_layer_obj, cloth) if prev_layer_obj is not None else None

            fitted_surface_chain.append((cloth, layer_offset))
            fitted_details.append({
                "mesh": cloth.name,
                "layer": layer_kind,
                "priority": spec["priority"],
                "mode": "layered_shrinkwrap",
                "shrinkwrapOffset": layer_offset,
                "shrinkwrapTargets": shrinkwrap_targets_applied,
                "weightsTransferred": weights_done,
                "weightSource": weight_src.name if weights_done else None,
                "weightTransferMethod": transfer_method,
                "correctiveSmoothApplied": corrective_done,
                "keepCorrectiveSmoothModifier": item_keep_cs,
                "shapeKeysCount": len(cloth.data.shape_keys.key_blocks) if (cloth.data and cloth.data.shape_keys) else 0,
                "overlapBodyBefore": overlap_body_before,
                "overlapBodyAfter": overlap_body_after,
                "overlapPrevBefore": overlap_prev_before,
                "overlapPrevAfter": overlap_prev_after,
            })
    except ValueError as ve:
        return {"ok": False, "output": "", "error": str(ve)}
    finally:
        with contextlib.suppress(Exception):
            bpy.context.view_layer.objects.active = prev_active

    qa_data = None
    qa_note = ""
    if run_qa:
        qa_res = _validate_scene_qa({
            "target": body_obj.name,
            "floorZ": floor_z,
            "checkBones": True,
            "checkMaterials": _parse_bool_flag(payload.get("checkMaterials"), False),
            "checkClipping": True,
            "checkFloor": _parse_bool_flag(payload.get("checkFloor"), False),
        })
        if qa_res.get("ok"):
            qa_data = qa_res.get("data")
            clip_pairs = qa_data.get("clippingPairCount", 0) if isinstance(qa_data, dict) else 0
            qa_note = f", validate_scene_qa clippingPairs={clip_pairs}"

    _mark_command("fit_clothing_layers")
    stack_summary = " -> ".join(f"{d['mesh']}({d['layer']})" for d in fitted_details)
    return {
        "ok": True,
        "output": (
            f"Послойная подгонка выполнена на {len(fitted_details)} слоях относительно '{body_obj.name}': "
            f"{stack_summary} (жёстких креплений={len(rigid_details)}{qa_note})."
        ),
        "error": "",
        "data": {
            "bodyMesh": body_obj.name,
            "targetArmature": target_arm.name if target_arm is not None else None,
            "bvhAvailable": bvh_available,
            "fittedLayers": fitted_details,
            "rigidAttachments": rigid_details,
            "qaReport": qa_data,
        },
    }


_MATERIAL_PRESETS = {
    "skin": {"roughness": 0.48, "metallic": 0.0, "ior": 1.4, "specular": 0.45, "subsurfaceWeight": 0.15, "coatWeight": 0.05},
    "silk": {"roughness": 0.22, "metallic": 0.0, "ior": 1.55, "specular": 0.6, "coatWeight": 0.1},
    "denim": {"roughness": 0.82, "metallic": 0.0, "ior": 1.45, "specular": 0.25, "defaultColor": [0.16, 0.25, 0.42, 1.0]},
    "fabric": {"roughness": 0.85, "metallic": 0.0, "ior": 1.45, "specular": 0.25},
    "leather": {"roughness": 0.38, "metallic": 0.0, "ior": 1.5, "specular": 0.5, "coatWeight": 0.12, "defaultColor": [0.22, 0.13, 0.08, 1.0]},
    "gold": {"roughness": 0.18, "metallic": 1.0, "ior": 1.5, "specular": 0.5, "defaultColor": [0.85, 0.65, 0.22, 1.0]},
    "silver": {"roughness": 0.16, "metallic": 1.0, "ior": 1.5, "specular": 0.5, "defaultColor": [0.88, 0.89, 0.91, 1.0]},
    "chrome": {"roughness": 0.06, "metallic": 1.0, "ior": 1.5, "specular": 0.8, "defaultColor": [0.92, 0.93, 0.95, 1.0]},
    "wood": {"roughness": 0.62, "metallic": 0.0, "ior": 1.5, "specular": 0.4, "defaultColor": [0.36, 0.22, 0.11, 1.0]},
    "glass": {"roughness": 0.05, "metallic": 0.0, "ior": 1.52, "specular": 0.5, "transmissionWeight": 0.92, "alpha": 0.25, "defaultColor": [0.92, 0.97, 1.0, 1.0]},
}


def _parse_rgba_value(raw) -> list[float] | None:
    if raw is None:
        return None
    if isinstance(raw, str):
        s = raw.strip()
        if s.startswith("#"):
            s = s[1:]
        if len(s) in (6, 8) and all(ch in "0123456789abcdefABCDEF" for ch in s):
            r = int(s[0:2], 16) / 255.0
            g = int(s[2:4], 16) / 255.0
            b = int(s[4:6], 16) / 255.0
            a = int(s[6:8], 16) / 255.0 if len(s) == 8 else 1.0
            return [round(r, 4), round(g, 4), round(b, 4), round(a, 4)]
        return None
    if isinstance(raw, (list, tuple)) and len(raw) >= 3:
        vals = [float(x) for x in raw[:4]]
        if any(v > 1.0 for v in vals[:3]):
            vals = [v / 255.0 for v in vals[:3]] + ([vals[3] / 255.0 if vals[3] > 1.0 else vals[3]] if len(vals) > 3 else [1.0])
        elif len(vals) == 3:
            vals.append(1.0)
        return [max(0.0, min(1.0, round(v, 4))) for v in vals[:4]]
    return None


def _get_bsdf_input(bsdf, *names: str):
    for n in names:
        sock = bsdf.inputs.get(n)
        if sock is not None:
            return sock
    return None


def _set_image_colorspace_safe(img, is_non_color: bool) -> str:
    candidates = ("Non-Color", "Linear", "Raw") if is_non_color else ("sRGB",)
    for cs_name in candidates:
        try:
            img.colorspace_settings.name = cs_name
            return cs_name
        except Exception:
            continue
    return getattr(img.colorspace_settings, "name", "")


def _ensure_principled_tree(mat):
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
    out_node = next((n for n in nt.nodes if n.type == "OUTPUT_MATERIAL"), None)
    if bsdf is None:
        nt.nodes.clear()
        out_node = nt.nodes.new("ShaderNodeOutputMaterial")
        bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
        nt.links.new(bsdf.outputs["BSDF"], out_node.inputs["Surface"])
    elif out_node is None:
        out_node = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(bsdf.outputs["BSDF"], out_node.inputs["Surface"])
    return nt, bsdf


def _find_or_create_uv_node(nt):
    tex_coord = next((n for n in nt.nodes if n.type == "TEX_COORD"), None)
    if tex_coord is None:
        tex_coord = nt.nodes.new("ShaderNodeTexCoord")
        tex_coord.location = (-780, 0)
    return tex_coord


def _find_upstream_tex_image(socket, visited=None):
    if socket is None or not socket.is_linked:
        return None
    if visited is None:
        visited = set()
    for link in socket.links:
        src_node = link.from_node
        if src_node in visited:
            continue
        visited.add(src_node)
        if src_node.type == "TEX_IMAGE":
            return src_node
        for inp in src_node.inputs:
            found = _find_upstream_tex_image(inp, visited)
            if found is not None:
                return found
    return None


def _bind_pbr_texture_slot(nt, bsdf, slot_kind: str, image_path: str, normal_strength: float = 1.0) -> dict:
    abs_path = os.path.abspath(image_path.strip())
    if not os.path.isfile(abs_path):
        raise ValueError(f"Файл текстуры ({slot_kind}) не найден: {image_path}")

    img = bpy.data.images.load(abs_path, check_existing=True)
    is_non_color = slot_kind in ("normal", "roughness", "metallic", "ao")
    applied_cs = _set_image_colorspace_safe(img, is_non_color=is_non_color)
    tex_coord = _find_or_create_uv_node(nt)

    if slot_kind == "normal":
        norm_sock = _get_bsdf_input(bsdf, "Normal")
        if norm_sock is None:
            raise ValueError("У Principled BSDF отсутствует сокет Normal.")
        existing_nmap = norm_sock.links[0].from_node if norm_sock.is_linked and norm_sock.links[0].from_node.type == "NORMAL_MAP" else None
        existing_tex = _find_upstream_tex_image(norm_sock)
        if existing_tex is not None:
            existing_tex.image = img
            tex_node = existing_tex
            nmap_node = existing_nmap
        else:
            nmap_node = existing_nmap or nt.nodes.new("ShaderNodeNormalMap")
            nmap_node.location = (-220, -240)
            tex_node = nt.nodes.new("ShaderNodeTexImage")
            tex_node.location = (-520, -240)
            tex_node.image = img
            if "UV" in tex_coord.outputs:
                nt.links.new(tex_coord.outputs["UV"], tex_node.inputs["Vector"])
            nt.links.new(tex_node.outputs["Color"], nmap_node.inputs["Color"])
            nt.links.new(nmap_node.outputs["Normal"], norm_sock)
        if nmap_node is not None and "Strength" in nmap_node.inputs:
            nmap_node.inputs["Strength"].default_value = float(normal_strength)
        return {"slot": "normal", "path": abs_path.replace("\\", "/"), "colorspace": applied_cs, "image": img.name}

    if slot_kind == "ao":
        base_sock = _get_bsdf_input(bsdf, "Base Color")
        if base_sock is None:
            return {"slot": "ao", "path": abs_path.replace("\\", "/"), "colorspace": applied_cs, "image": img.name}
        tex_node = next((n for n in nt.nodes if n.type == "TEX_IMAGE" and n.label == "Hub_AO_Map"), None)
        if tex_node is None:
            tex_node = nt.nodes.new("ShaderNodeTexImage")
            tex_node.label = "Hub_AO_Map"
            tex_node.location = (-520, 420)
            if "UV" in tex_coord.outputs:
                nt.links.new(tex_coord.outputs["UV"], tex_node.inputs["Vector"])
        tex_node.image = img
        mix_node = next((n for n in nt.nodes if n.type == "MIX" and n.label == "Hub_AO_Multiply"), None)
        if mix_node is None and base_sock.is_linked:
            with contextlib.suppress(Exception):
                mix_node = nt.nodes.new("ShaderNodeMix")
                mix_node.data_type = "RGBA"
                mix_node.blend_type = "MULTIPLY"
                mix_node.label = "Hub_AO_Multiply"
                mix_node.location = (-220, 260)
                prev_from = base_sock.links[0].from_socket
                nt.links.remove(base_sock.links[0])
                nt.links.new(prev_from, mix_node.inputs[6])  # A (RGBA)
                nt.links.new(tex_node.outputs["Color"], mix_node.inputs[7])  # B (RGBA)
                mix_node.inputs[0].default_value = 1.0  # Factor
                nt.links.new(mix_node.outputs[2], base_sock)  # Result (RGBA)
        return {"slot": "ao", "path": abs_path.replace("\\", "/"), "colorspace": applied_cs, "image": img.name}

    sock_map = {
        "diffuse": ("Base Color",),
        "roughness": ("Roughness",),
        "metallic": ("Metallic",),
        "emission": ("Emission Color", "Emission"),
    }
    pos_map = {
        "diffuse": (-520, 240),
        "roughness": (-520, 20),
        "metallic": (-520, -100),
        "emission": (-520, -380),
    }
    target_sock = _get_bsdf_input(bsdf, *sock_map[slot_kind])
    if target_sock is None:
        raise ValueError(f"У Principled BSDF отсутствует сокет для {slot_kind}.")

    existing_tex = _find_upstream_tex_image(target_sock)
    if existing_tex is not None:
        existing_tex.image = img
        tex_node = existing_tex
    else:
        for old_link in list(target_sock.links):
            nt.links.remove(old_link)
        tex_node = nt.nodes.new("ShaderNodeTexImage")
        tex_node.location = pos_map.get(slot_kind, (-520, 0))
        tex_node.image = img
        if "UV" in tex_coord.outputs:
            nt.links.new(tex_coord.outputs["UV"], tex_node.inputs["Vector"])
        nt.links.new(tex_node.outputs["Color"], target_sock)

    return {"slot": slot_kind, "path": abs_path.replace("\\", "/"), "colorspace": applied_cs, "image": img.name}


def _matches_wildcard_or_substring(candidate: str, pattern: str) -> bool:
    c_low = (candidate or "").strip().lower()
    p_low = (pattern or "").strip().lower()
    if not p_low:
        return True
    if any(ch in p_low for ch in ("*", "?", "[")):
        return fnmatch.fnmatchcase(c_low, p_low)
    return p_low == c_low or p_low in c_low


def _resolve_material_swap_targets(payload: dict):
    scene = bpy.context.scene
    target_raw = str(payload.get("target") or "").strip()
    target_category = str(payload.get("targetCategory") or payload.get("category") or "").strip().lower()
    slot_pattern = str(
        payload.get("slotPattern")
        or payload.get("pattern")
        or payload.get("slot")
        or payload.get("material")
        or ""
    ).strip()
    slot_index_raw = payload.get("slotIndex")
    slot_index = int(slot_index_raw) if slot_index_raw is not None else None

    all_meshes = [o for o in scene.objects if o.type == "MESH" and o.data is not None and not o.name.startswith("UCX_")]
    filtered_meshes = []

    known_categories = {"body", "clothing", "underwear", "armor", "shoes", "jewelry", "furniture", "accessories"}
    if target_raw and not target_category and target_raw.lower() in known_categories and bpy.data.objects.get(target_raw) is None:
        target_category = target_raw.lower()
        target_raw = ""

    for m_obj in all_meshes:
        if target_raw:
            if not _matches_wildcard_or_substring(m_obj.name, target_raw):
                parent_ok = m_obj.parent is not None and _matches_wildcard_or_substring(m_obj.parent.name, target_raw)
                if not parent_ok:
                    continue
        if target_category:
            cat = _normalize_wardrobe_layer(None, m_obj.name)
            cat_match = (
                cat == target_category
                or (target_category == "clothing" and cat in ("clothing", "underwear", "armor"))
                or (target_category == "accessories" and cat in ("accessories", "armor", "jewelry"))
            )
            if not cat_match:
                continue
        filtered_meshes.append(m_obj)

    matched_slots: list[tuple[object, int, object]] = []
    for m_obj in filtered_meshes:
        for idx, slot in enumerate(m_obj.material_slots):
            if slot_index is not None and idx != slot_index:
                continue
            mat = slot.material
            mat_or_slot_name = (mat.name if mat is not None else slot.name) or f"slot_{idx}"
            if slot_pattern and not _matches_wildcard_or_substring(mat_or_slot_name, slot_pattern):
                continue
            if mat is None:
                new_mat_name = slot_pattern if (slot_pattern and not any(ch in slot_pattern for ch in "*?[")) else f"MI_{m_obj.name}_{idx}"
                mat = bpy.data.materials.get(new_mat_name) or bpy.data.materials.new(name=new_mat_name)
                slot.material = mat
            matched_slots.append((m_obj, idx, mat))

    return filtered_meshes, matched_slots


def _serialize_material_spec_entry(mat) -> dict:
    bsdf = None
    if getattr(mat, "use_nodes", False) and mat.node_tree:
        bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)

    def _sfloat(sock_names, default_val):
        sock = _get_bsdf_input(bsdf, *sock_names) if bsdf else None
        if sock is None:
            return default_val
        try:
            return round(float(sock.default_value), 4)
        except Exception:
            return default_val

    def _srgba(sock_names, default_val):
        sock = _get_bsdf_input(bsdf, *sock_names) if bsdf else None
        if sock is None:
            return default_val
        try:
            return [round(float(x), 4) for x in list(sock.default_value)[:4]]
        except Exception:
            return default_val

    def _linked_path(sock_names):
        if bsdf is None:
            return None
        sock = _get_bsdf_input(bsdf, *sock_names)
        tex = _find_upstream_tex_image(sock)
        if tex is not None and getattr(tex, "image", None) is not None and getattr(tex.image, "filepath", ""):
            return bpy.path.abspath(tex.image.filepath).replace("\\", "/")
        return None

    alpha_val = _sfloat(("Alpha",), 1.0)
    alpha_sock = _get_bsdf_input(bsdf, "Alpha") if bsdf else None
    alpha_linked = bool(alpha_sock and alpha_sock.is_linked)
    lower_name = mat.name.lower()
    alpha_mode = "OPAQUE"
    if alpha_linked or alpha_val < 0.99 or any(k in lower_name for k in ("hair", "lash", "brow", "glass", "cornea", "lace", "transparent")):
        alpha_mode = "BLEND" if any(k in lower_name for k in ("glass", "cornea", "water")) else "MASK"

    em_strength = _sfloat(("Emission Strength",), 0.0)
    em_rgba = _srgba(("Emission Color", "Emission"), [0.0, 0.0, 0.0, 1.0])

    entry = {
        "name": mat.name,
        "baseColor": _srgba(("Base Color",), [0.8, 0.8, 0.8, 1.0]),
        "metallic": _sfloat(("Metallic",), 0.0),
        "roughness": _sfloat(("Roughness",), 0.5),
        "ior": _sfloat(("IOR",), 1.5),
        "specular": _sfloat(("Specular IOR Level", "Specular"), 0.5),
        "emissionColor": em_rgba,
        "emissionStrength": em_strength,
        "alpha": alpha_val,
        "alphaMode": alpha_mode,
    }
    diff_p = _linked_path(("Base Color",))
    rough_p = _linked_path(("Roughness",))
    met_p = _linked_path(("Metallic",))
    norm_p = _linked_path(("Normal",))
    if diff_p:
        entry["diffusePath"] = diff_p
    if rough_p:
        entry["roughnessPath"] = rough_p
    if met_p:
        entry["metallicPath"] = met_p
    if norm_p:
        entry["normalPath"] = norm_p
    return entry


def _auto_update_materials_spec_json(payload: dict, touched_materials: list) -> str | None:
    if not _parse_bool_flag(payload.get("autoSaveMaterialsSpec"), True):
        return None

    explicit_spec = str(payload.get("materialsSpecPath") or "").strip()
    job_dir = str(payload.get("jobDir") or payload.get("taskDir") or "").strip()

    if explicit_spec:
        spec_path = explicit_spec
    elif job_dir:
        spec_path = os.path.join(job_dir, "materials_spec.json")
    elif getattr(bpy.data, "filepath", ""):
        spec_path = os.path.join(os.path.dirname(os.path.abspath(bpy.data.filepath)), "materials_spec.json")
    else:
        return None

    existing_specs: list[dict] = []
    if os.path.isfile(spec_path):
        with contextlib.suppress(Exception):
            with open(spec_path, "r", encoding="utf-8") as fh:
                loaded = json.load(fh)
            if isinstance(loaded, dict) and isinstance(loaded.get("materials"), list):
                existing_specs = [dict(x) for x in loaded["materials"] if isinstance(x, dict) and x.get("name")]

    by_name = {entry["name"]: idx for idx, entry in enumerate(existing_specs)}
    for mat in touched_materials:
        updated = _serialize_material_spec_entry(mat)
        if mat.name in by_name:
            existing_specs[by_name[mat.name]] = updated
        else:
            by_name[mat.name] = len(existing_specs)
            existing_specs.append(updated)

    if not existing_specs:
        return None

    spec_dir = os.path.dirname(os.path.abspath(spec_path))
    if spec_dir:
        os.makedirs(spec_dir, exist_ok=True)
    with open(spec_path, "w", encoding="utf-8") as fh:
        json.dump({"materials": existing_specs}, fh, ensure_ascii=False, indent=2)
    return spec_path.replace("\\", "/")


def _material_texture_swap(payload: dict) -> dict:
    preset_raw = str(payload.get("preset") or "").strip().lower()
    preset_cfg = _MATERIAL_PRESETS.get(preset_raw)
    if preset_raw and preset_cfg is None:
        return {
            "ok": False,
            "output": "",
            "error": f"Неизвестный пресет материала '{preset_raw}'. Доступные: {', '.join(sorted(_MATERIAL_PRESETS.keys()))}.",
        }

    filtered_meshes, matched_slots = _resolve_material_swap_targets(payload)
    touched_materials = []
    seen_mat_names = set()
    assigned_info = []

    if not matched_slots:
        # Обратная совместимость assign_pbr_material: если задано точное имя материала без масок, создаем/берём его
        fallback_name = str(payload.get("material") or payload.get("slot") or "").strip()
        has_wildcard = any(ch in fallback_name for ch in "*?[")
        if fallback_name and not has_wildcard:
            mat = bpy.data.materials.get(fallback_name) or bpy.data.materials.new(name=fallback_name)
            touched_materials.append(mat)
            seen_mat_names.add(mat.name)
            if filtered_meshes:
                m0 = filtered_meshes[0]
                if len(m0.data.materials) == 0:
                    m0.data.materials.append(mat)
                else:
                    m0.data.materials[0] = mat
                assigned_info.append({"mesh": m0.name, "slotIndex": 0, "material": mat.name})
        elif not fallback_name and not payload.get("target") and not payload.get("targetCategory") and not payload.get("category") and not payload.get("slotPattern"):
            mat = bpy.data.materials.get("MI_Hub_Material") or bpy.data.materials.new(name="MI_Hub_Material")
            touched_materials.append(mat)
            seen_mat_names.add(mat.name)
        else:
            return {
                "ok": False,
                "output": "",
                "error": "Подходящие слоты материалов по заданному фильтру (target/category/slotPattern) не найдены.",
            }
    else:
        for m_obj, idx, mat in matched_slots:
            assigned_info.append({"mesh": m_obj.name, "slotIndex": idx, "material": mat.name})
            if mat.name not in seen_mat_names:
                seen_mat_names.add(mat.name)
                touched_materials.append(mat)

    base_color_rgba = _parse_rgba_value(payload.get("baseColor") if "baseColor" in payload else payload.get("color"))
    emission_rgba = _parse_rgba_value(payload.get("emissionColor"))
    tint_texture = _parse_bool_flag(payload.get("tintTexture"), False)

    tex_inputs = {
        "diffuse": str(payload.get("diffusePath") or payload.get("baseColorPath") or payload.get("albedoPath") or "").strip(),
        "roughness": str(payload.get("roughnessPath") or "").strip(),
        "metallic": str(payload.get("metallicPath") or "").strip(),
        "normal": str(payload.get("normalPath") or "").strip(),
        "ao": str(payload.get("aoPath") or "").strip(),
        "emission": str(payload.get("emissionPath") or "").strip(),
    }
    normal_strength = float(payload.get("normalStrength", 1.0))

    try:
        tex_reports = []
        for mat in touched_materials:
            nt, bsdf = _ensure_principled_tree(mat)

            if preset_cfg:
                if base_color_rgba is None and not tex_inputs["diffuse"] and "defaultColor" in preset_cfg:
                    bc_sock = _get_bsdf_input(bsdf, "Base Color")
                    if bc_sock is not None:
                        bc_sock.default_value = preset_cfg["defaultColor"]
                if "roughness" not in payload and "roughness" in preset_cfg:
                    r_sock = _get_bsdf_input(bsdf, "Roughness")
                    if r_sock is not None:
                        r_sock.default_value = float(preset_cfg["roughness"])
                if "metallic" not in payload and "metallic" in preset_cfg:
                    m_sock = _get_bsdf_input(bsdf, "Metallic")
                    if m_sock is not None:
                        m_sock.default_value = float(preset_cfg["metallic"])
                if "ior" not in payload and "ior" in preset_cfg:
                    ior_sock = _get_bsdf_input(bsdf, "IOR")
                    if ior_sock is not None:
                        ior_sock.default_value = float(preset_cfg["ior"])
                if "specular" not in payload and "specular" in preset_cfg:
                    sp_sock = _get_bsdf_input(bsdf, "Specular IOR Level", "Specular")
                    if sp_sock is not None:
                        sp_sock.default_value = float(preset_cfg["specular"])
                if "subsurfaceWeight" not in payload and "subsurfaceWeight" in preset_cfg:
                    ss_sock = _get_bsdf_input(bsdf, "Subsurface Weight", "Subsurface")
                    if ss_sock is not None:
                        ss_sock.default_value = float(preset_cfg["subsurfaceWeight"])
                if "coatWeight" not in payload and "coatWeight" in preset_cfg:
                    cw_sock = _get_bsdf_input(bsdf, "Coat Weight", "Clearcoat")
                    if cw_sock is not None:
                        cw_sock.default_value = float(preset_cfg["coatWeight"])
                if "transmissionWeight" not in payload and "transmissionWeight" in preset_cfg:
                    tr_sock = _get_bsdf_input(bsdf, "Transmission Weight", "Transmission")
                    if tr_sock is not None:
                        tr_sock.default_value = float(preset_cfg["transmissionWeight"])
                if "alpha" not in payload and "opacity" not in payload and "alpha" in preset_cfg:
                    al_sock = _get_bsdf_input(bsdf, "Alpha")
                    if al_sock is not None:
                        al_sock.default_value = float(preset_cfg["alpha"])

            if base_color_rgba is not None:
                bc_sock = _get_bsdf_input(bsdf, "Base Color")
                if bc_sock is not None:
                    if bc_sock.is_linked and not tex_inputs["diffuse"]:
                        if tint_texture:
                            with contextlib.suppress(Exception):
                                mix_tint = nt.nodes.new("ShaderNodeMix")
                                mix_tint.data_type = "RGBA"
                                mix_tint.blend_type = "MULTIPLY"
                                mix_tint.label = "Hub_Color_Tint"
                                mix_tint.location = (-220, 200)
                                prev_sock = bc_sock.links[0].from_socket
                                nt.links.remove(bc_sock.links[0])
                                nt.links.new(prev_sock, mix_tint.inputs[6])
                                mix_tint.inputs[7].default_value = base_color_rgba
                                mix_tint.inputs[0].default_value = 1.0
                                nt.links.new(mix_tint.outputs[2], bc_sock)
                        else:
                            for l in list(bc_sock.links):
                                nt.links.remove(l)
                            bc_sock.default_value = base_color_rgba
                    else:
                        bc_sock.default_value = base_color_rgba

            if "roughness" in payload:
                r_sock = _get_bsdf_input(bsdf, "Roughness")
                if r_sock is not None:
                    r_sock.default_value = max(0.0, min(1.0, float(payload["roughness"])))
            if "metallic" in payload:
                m_sock = _get_bsdf_input(bsdf, "Metallic")
                if m_sock is not None:
                    m_sock.default_value = max(0.0, min(1.0, float(payload["metallic"])))
            if "ior" in payload:
                ior_sock = _get_bsdf_input(bsdf, "IOR")
                if ior_sock is not None:
                    ior_sock.default_value = max(1.0, float(payload["ior"]))
            if "specular" in payload:
                spec_sock = _get_bsdf_input(bsdf, "Specular IOR Level", "Specular")
                if spec_sock is not None:
                    spec_sock.default_value = max(0.0, min(1.0, float(payload["specular"])))
            if "alpha" in payload or "opacity" in payload:
                al_val = float(payload.get("alpha", payload.get("opacity", 1.0)))
                al_sock = _get_bsdf_input(bsdf, "Alpha")
                if al_sock is not None:
                    al_sock.default_value = max(0.0, min(1.0, al_val))
            if "subsurfaceWeight" in payload or "subsurface" in payload:
                ss_val = float(payload.get("subsurfaceWeight", payload.get("subsurface", 0.0)))
                ss_sock = _get_bsdf_input(bsdf, "Subsurface Weight", "Subsurface")
                if ss_sock is not None:
                    ss_sock.default_value = max(0.0, min(1.0, ss_val))
            if "coatWeight" in payload:
                cw_sock = _get_bsdf_input(bsdf, "Coat Weight", "Clearcoat")
                if cw_sock is not None:
                    cw_sock.default_value = max(0.0, min(1.0, float(payload["coatWeight"])))
            if "transmissionWeight" in payload:
                tr_sock = _get_bsdf_input(bsdf, "Transmission Weight", "Transmission")
                if tr_sock is not None:
                    tr_sock.default_value = max(0.0, min(1.0, float(payload["transmissionWeight"])))
            if emission_rgba is not None:
                ec_sock = _get_bsdf_input(bsdf, "Emission Color", "Emission")
                if ec_sock is not None:
                    ec_sock.default_value = emission_rgba
            if "emissionStrength" in payload:
                es_sock = _get_bsdf_input(bsdf, "Emission Strength")
                if es_sock is not None:
                    es_sock.default_value = max(0.0, float(payload["emissionStrength"]))

            for skind in ("diffuse", "roughness", "metallic", "normal", "ao", "emission"):
                if tex_inputs[skind]:
                    tex_rep = _bind_pbr_texture_slot(nt, bsdf, skind, tex_inputs[skind], normal_strength=normal_strength)
                    tex_reports.append({"material": mat.name, **tex_rep})
    except ValueError as ve:
        return {"ok": False, "output": "", "error": str(ve)}

    updated_spec_path = _auto_update_materials_spec_json(payload, touched_materials)
    mat_names = [m.name for m in touched_materials]
    action_label = str(payload.get("action") or "material_texture_swap").strip().lower()
    _mark_command(action_label)
    spec_note = f", обновлен materials_spec.json" if updated_spec_path else ""
    tex_note = f", текстур={len(tex_reports)}" if tex_reports else ""
    preset_note = f", preset={preset_raw}" if preset_raw else ""
    return {
        "ok": True,
        "output": f"Материалы Principled BSDF обновлены ({len(mat_names)}): {', '.join(mat_names)}{preset_note}{tex_note}{spec_note}.",
        "error": "",
        "data": {
            "material": mat_names[0] if len(mat_names) == 1 else mat_names,
            "materials": mat_names,
            "preset": preset_raw or None,
            "assignedSlots": assigned_info,
            "texturesBound": tex_reports,
            "materialsSpecPath": updated_spec_path,
        },
    }


def _classify_qa_layer(obj_name: str) -> str:
    lower = obj_name.lower()
    if any(k in lower for k in ("chair", "sofa", "couch", "bed", "table", "desk", "bench", "stool", "throne", "furniture")):
        return "furniture"
    if any(k in lower for k in ("underwear", "lingerie", "panties", "briefs", "bra", "bikini", "boxer", "thong")):
        return "underwear"
    if any(k in lower for k in ("earring", "necklace", "bracelet", "choker", "glasses", "eyewear", "sunglass", "tiara", "crown", "hairpin", "broach", "pendant", "piercing", "jewelry")):
        return "jewelry"
    if any(k in lower for k in ("shoe", "heel", "boot", "sneaker", "sandal", "pump", "loafer", "slipper", "stiletto", "footwear")):
        return "shoes"
    if any(k in lower for k in ("armor", "cuirass", "pauldron", "cape", "cloak", "trench", "overcoat")):
        return "armor"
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
                    (la == "body" and lb in ("clothing", "underwear", "armor", "shoes", "furniture"))
                    or (lb == "body" and la in ("clothing", "underwear", "armor", "shoes", "furniture"))
                    or (la == "underwear" and lb in ("clothing", "armor", "furniture"))
                    or (lb == "underwear" and la in ("clothing", "armor", "furniture"))
                    or (la in ("clothing", "armor", "shoes") and lb == "furniture")
                    or (lb in ("clothing", "armor", "shoes") and la == "furniture")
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
