r"""
Universal 3D Hub — Live Command Listener for Autodesk 3ds Max 2024+ (Этап 4+)

Запуск в уже открытом 3ds Max:
  Scripting -> Run Script... -> Scripts/max_live_listener.py
  Либо через меню Listener: python.ExecuteFile @"D:\...\Scripts\max_live_listener.py"

Возможности:
  - Слушает TCP JSON-команды на 127.0.0.1:17347.
  - Поддерживает ping, inspect_scene, атомарные action (включая capture_scene_pose_hierarchy и apply_baked_animation) и произвольный exec в главном Qt-потоке.
  - Автоматически оборачивает выполнение в pymxs.undo(True, "AI Bio Animation").
"""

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
import traceback

import pymxs

rt = pymxs.runtime

try:
    from PySide6 import QtCore
except ImportError:
    from PySide2 import QtCore  # type: ignore

HOST = "127.0.0.1"
PORT = 17347

_cmd_queue: "queue.Queue[tuple[dict, threading.Event, dict]]" = queue.Queue()
_server_socket = None
_running = False
_qt_timer = None


def _inspect_scene(payload: dict) -> dict:
    max_objects = int(payload.get("maxObjects", 60))
    all_objects = list(rt.objects)
    objects_info = []
    skin_issues = []

    for obj in all_objects[:max_objects]:
        mods = []
        skin_info = None
        morpher_channels = []
        with contextlib.suppress(Exception):
            for m in obj.modifiers:
                mod_name = str(m.name)
                mods.append(mod_name)
                mod_class = str(rt.classOf(m))
                if mod_class == "Skin":
                    bone_count = 0
                    bone_limit = 0
                    sample_bones = []
                    with contextlib.suppress(Exception):
                        bone_limit = int(m.bone_Limit)
                    with contextlib.suppress(Exception):
                        bone_count = int(rt.skinOps.GetNumberBones(m))
                        for b_idx in range(1, min(bone_count, 35) + 1):
                            sample_bones.append(str(rt.skinOps.GetBoneName(m, b_idx, 1)))
                    skin_info = {
                        "boneCount": bone_count,
                        "boneLimit": bone_limit,
                        "sampleBones": sample_bones,
                    }
                    if bone_limit == 0 or bone_limit > 4:
                        skin_issues.append(f"{obj.name}(bone_Limit={bone_limit})")
                elif mod_class == "Morpher":
                    with contextlib.suppress(Exception):
                        for ch in range(1, 51):
                            if rt.WM3_MC_HasData(m, ch):
                                ch_name = str(rt.WM3_MC_GetName(m, ch))
                                ch_val = float(rt.WM3_MC_GetValue(m, ch))
                                morpher_channels.append({"index": ch, "name": ch_name, "value": round(ch_val, 2)})

        num_verts = 0
        num_faces = 0
        with contextlib.suppress(Exception):
            if rt.superClassOf(obj) == rt.GeometryClass:
                num_verts = int(rt.getNumVerts(obj.mesh))
                num_faces = int(rt.getNumFaces(obj.mesh))

        pos = [0.0, 0.0, 0.0]
        with contextlib.suppress(Exception):
            pos = [round(float(obj.pos.x), 3), round(float(obj.pos.y), 3), round(float(obj.pos.z), 3)]

        entry = {
            "name": str(obj.name),
            "className": str(rt.classOf(obj)),
            "superClass": str(rt.superClassOf(obj)),
            "parent": str(obj.parent.name) if obj.parent else None,
            "hidden": bool(obj.isHidden),
            "position": pos,
            "numVerts": num_verts,
            "numFaces": num_faces,
            "material": str(obj.material.name) if obj.material else None,
            "modifiers": mods,
            "isAnimated": bool(getattr(obj, "isAnimated", False)),
        }
        if skin_info is not None:
            entry["skin"] = skin_info
        if morpher_channels:
            entry["morpherChannels"] = morpher_channels

        objects_info.append(entry)

    scene_materials = []
    with contextlib.suppress(Exception):
        for mat in list(rt.sceneMaterials)[:30]:
            scene_materials.append({"name": str(mat.name), "className": str(rt.classOf(mat))})

    plugin_paths = []
    with contextlib.suppress(Exception):
        for p_idx in range(1, min(int(rt.pluginPaths.count()), 25) + 1):
            plugin_paths.append(str(rt.pluginPaths.get(p_idx)))

    anim_start = int(rt.animationRange.start.frame) if hasattr(rt.animationRange.start, "frame") else 0
    anim_end = int(rt.animationRange.end.frame) if hasattr(rt.animationRange.end, "frame") else 100

    sel_names = [str(o.name) for o in list(rt.selection)[:20]]
    data = {
        "maxVersion": str(rt.maxVersion()[0]),
        "systemUnitType": str(rt.units.SystemType),
        "systemUnitScale": float(rt.units.SystemScale),
        "fps": int(rt.frameRate),
        "frameRange": [anim_start, anim_end],
        "activeRenderer": str(rt.classOf(rt.renderers.current)) if rt.renderers.current else None,
        "pluginPaths": plugin_paths,
        "materials": scene_materials,
        "selection": sel_names,
        "totalObjects": len(all_objects),
        "skinLimitWarnings": skin_issues,
        "objects": objects_info,
    }

    summary = (
        f"3ds Max: объектов={len(all_objects)}, выделено={len(sel_names)}, "
        f"материалов={len(scene_materials)}, кадры={anim_start}..{anim_end} ({int(rt.frameRate)} fps)"
    )
    if skin_issues:
        summary += f", Skin bone_Limit > 4: {', '.join(skin_issues)}"

    return {"ok": True, "output": summary, "error": "", "data": data}


def _resolve_target_nodes(target_name: str | None) -> list:
    if target_name:
        node = rt.getNodeByName(target_name)
        return [node] if node is not None else []
    sel = list(rt.selection)
    return sel if sel else list(rt.objects)


def _max_to_cm_factor() -> float:
    scale = 1.0
    unit_type = "Centimeters"
    with contextlib.suppress(Exception):
        scale = float(rt.units.SystemScale)
        unit_type = str(rt.units.SystemType)
    table = {
        "Millimeters": 0.1,
        "Centimeters": 1.0,
        "Meters": 100.0,
        "Kilometers": 100000.0,
        "Inches": 2.54,
        "Feet": 30.48,
        "Miles": 160934.4,
    }
    for key, factor in table.items():
        if key.lower() in unit_type.lower():
            return factor * scale
    return scale


def _safe_float(val, default: float = 0.0) -> float:
    try:
        f = float(val)
        return f if math.isfinite(f) else default
    except Exception:
        return default


def _max_vec_to_solver(pt, factor_cm: float) -> dict:
    return {
        "x": round(_safe_float(getattr(pt, "x", 0.0)) * factor_cm, 4),
        "y": round(_safe_float(getattr(pt, "y", 0.0)) * factor_cm, 4),
        "z": round(_safe_float(getattr(pt, "z", 0.0)) * factor_cm, 4),
    }


def _max_quat_to_solver(q) -> dict:
    qx = _safe_float(getattr(q, "x", 0.0), 0.0)
    qy = _safe_float(getattr(q, "y", 0.0), 0.0)
    qz = _safe_float(getattr(q, "z", 0.0), 0.0)
    qw = _safe_float(getattr(q, "w", 1.0), 1.0)
    norm = math.sqrt(qx * qx + qy * qy + qz * qz + qw * qw)
    if norm < 1e-8:
        return {"x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0}
    return {
        "x": round(qx / norm, 6),
        "y": round(qy / norm, 6),
        "z": round(qz / norm, 6),
        "w": round(qw / norm, 6),
    }


def _detect_max_skeleton_type(bone_names: list[str], hint: str | None) -> str:
    if hint:
        return hint
    lowered = {b.lower() for b in bone_names}
    if "thigh_l" in lowered and "calf_l" in lowered:
        return "Ue5Mannequin"
    if "hips" in lowered and ("leftupperleg" in lowered or "leftfoot" in lowered):
        return "UnityHumanoid"
    if "l_thigh" in lowered or "l_forearm" in lowered:
        return "Genesis9"
    if "lthighbend" in lowered or "lforearmbend" in lowered:
        return "Genesis8Female"
    return "Genesis8Female"


def _collect_max_skeleton_and_meshes(target_hint: str | None):
    all_objects = list(rt.objects)
    skin_bone_names: list[str] = []
    skinned_meshes = []

    for obj in all_objects:
        with contextlib.suppress(Exception):
            for m in obj.modifiers:
                if str(rt.classOf(m)) == "Skin":
                    skinned_meshes.append(obj)
                    b_count = int(rt.skinOps.GetNumberBones(m))
                    for b_idx in range(1, b_count + 1):
                        b_name = str(rt.skinOps.GetBoneName(m, b_idx, 1))
                        if b_name and b_name not in skin_bone_names:
                            skin_bone_names.append(b_name)

    bone_set: dict[str, object] = {}
    for b_name in skin_bone_names:
        node = rt.getNodeByName(b_name)
        if node is not None:
            bone_set[str(node.name)] = node

    if not bone_set:
        root_hint = rt.getNodeByName(target_hint) if target_hint else None
        candidates = [root_hint] if root_hint is not None else all_objects
        for obj in candidates:
            cls = ""
            with contextlib.suppress(Exception):
                cls = str(rt.classOf(obj))
            if cls in ("BoneGeometry", "Biped_Object") or (root_hint is not None and obj.parent == root_hint):
                bone_set[str(obj.name)] = obj

    ordered_bones: list = []
    visited: set[str] = set()

    def _visit(node) -> None:
        n_name = str(node.name)
        if n_name in visited:
            return
        parent = getattr(node, "parent", None)
        if parent is not None and str(parent.name) in bone_set:
            _visit(parent)
        visited.add(n_name)
        ordered_bones.append(node)

    for node in bone_set.values():
        _visit(node)

    return ordered_bones, skinned_meshes, all_objects


def _capture_scene_pose_hierarchy(payload: dict) -> dict:
    target_hint = str(payload.get("target") or payload.get("armatureName") or "").strip() or None
    skeleton_hint = str(payload.get("skeletonHint") or "").strip() or None

    ordered_bones, skinned_meshes, all_objects = _collect_max_skeleton_and_meshes(target_hint)
    if not ordered_bones:
        return {"ok": False, "output": "", "error": "Скелет/кости для capture_scene_pose_hierarchy в 3ds Max не найдены."}

    factor_cm = _max_to_cm_factor()
    bone_names = [str(b.name) for b in ordered_bones]
    bone_name_set = set(bone_names)
    skeleton_type = _detect_max_skeleton_type(bone_names, skeleton_hint)

    world_pos_by_name = {}
    bones_out = []
    for node in ordered_bones:
        b_name = str(node.name)
        parent = getattr(node, "parent", None)
        parent_name = str(parent.name) if (parent is not None and str(parent.name) in bone_name_set) else None

        tm = node.transform
        w_pos = tm.pos
        w_rot = tm.rotationPart
        w_pos_obj = _max_vec_to_solver(w_pos, factor_cm)
        world_pos_by_name[b_name] = w_pos_obj

        if parent_name and parent is not None:
            local_tm = tm * rt.inverse(parent.transform)
            l_pos = local_tm.pos
            l_rot = local_tm.rotationPart
            p_pos = world_pos_by_name[parent_name]
            dx = w_pos_obj["x"] - p_pos["x"]
            dy = w_pos_obj["y"] - p_pos["y"]
            dz = w_pos_obj["z"] - p_pos["z"]
            cal_len_cm = math.sqrt(dx * dx + dy * dy + dz * dz)
        else:
            l_pos = w_pos
            l_rot = w_rot
            cal_len_cm = 0.0

        s_val = getattr(node, "scale", rt.Point3(1.0, 1.0, 1.0))
        bones_out.append({
            "name": b_name,
            "parent_name": parent_name,
            "world_position": w_pos_obj,
            "world_rotation": _max_quat_to_solver(w_rot),
            "local_position": _max_vec_to_solver(l_pos, factor_cm),
            "local_rotation": _max_quat_to_solver(l_rot),
            "scale": {
                "x": round(_safe_float(getattr(s_val, "x", 1.0), 1.0), 4),
                "y": round(_safe_float(getattr(s_val, "y", 1.0), 1.0), 4),
                "z": round(_safe_float(getattr(s_val, "z", 1.0), 1.0), 4),
            },
            "calibrated_length_cm": round(cal_len_cm, 3),
        })

    frame_set: set[int] = set()
    for node in ordered_bones:
        with contextlib.suppress(Exception):
            rot_ctrl = node.rotation.controller
            for k in list(rot_ctrl.keys):
                frame_set.add(int(round(float(k.time.frame))))
    sampled_frames = sorted(frame_set)[:24]
    keyframe_poses = []
    for f_int in sampled_frames:
        pose_bones = {}
        with pymxs.attime(rt.Time(f_int)):
            for node in ordered_bones:
                b_name = str(node.name)
                parent = getattr(node, "parent", None)
                if parent is not None and str(parent.name) in bone_name_set:
                    ltm = node.transform * rt.inverse(parent.transform)
                else:
                    ltm = node.transform
                pose_bones[b_name] = {
                    "local_position": _max_vec_to_solver(ltm.pos, factor_cm),
                    "local_rotation": _max_quat_to_solver(ltm.rotationPart),
                }
        keyframe_poses.append({"frame": f_int, "bones": pose_bones})

    skinned_names = {str(o.name) for o in skinned_meshes}
    body_mesh_name = None
    max_verts = -1
    for m_obj in all_objects:
        with contextlib.suppress(Exception):
            if rt.superClassOf(m_obj) != rt.GeometryClass:
                continue
            v_cnt = int(rt.getNumVerts(m_obj.mesh))
            low = str(m_obj.name).lower()
            if not any(t in low for t in ("cloth", "dress", "shirt", "jacket", "skirt", "pants", "shoes", "hair")):
                if v_cnt > max_verts:
                    max_verts = v_cnt
                    body_mesh_name = str(m_obj.name)

    morph_targets = []
    for obj in all_objects:
        obj_name = str(obj.name)
        is_cloth = obj_name != body_mesh_name and any(
            t in obj_name.lower() for t in ("cloth", "dress", "shirt", "jacket", "skirt", "pants", "shoes", "hair")
        )
        with contextlib.suppress(Exception):
            for m in obj.modifiers:
                if str(rt.classOf(m)) != "Morpher":
                    continue
                for ch_idx in range(1, 101):
                    if not rt.WM3_MC_HasData(m, ch_idx):
                        continue
                    ch_name = str(rt.WM3_MC_GetName(m, ch_idx))
                    if not ch_name:
                        continue
                    ch_val = _safe_float(rt.WM3_MC_GetValue(m, ch_idx), 0.0) / 100.0
                    morph_targets.append({
                        "mesh_name": obj_name,
                        "morph_name": ch_name,
                        "value": round(ch_val, 4),
                        "is_clothing_mesh": is_cloth,
                    })

    prop_nodes = []
    for obj in all_objects:
        o_name = str(obj.name)
        if o_name in bone_name_set or o_name in skinned_names:
            continue
        with contextlib.suppress(Exception):
            sc = str(rt.superClassOf(obj))
            if sc in ("camera", "light"):
                continue
        parent = getattr(obj, "parent", None)
        tm = obj.transform
        s_val = getattr(obj, "scale", rt.Point3(1.0, 1.0, 1.0))
        prop_nodes.append({
            "name": o_name,
            "parent_name": str(parent.name) if parent is not None else None,
            "world_position": _max_vec_to_solver(tm.pos, factor_cm),
            "world_rotation": _max_quat_to_solver(tm.rotationPart),
            "scale": {
                "x": round(_safe_float(getattr(s_val, "x", 1.0), 1.0), 4),
                "y": round(_safe_float(getattr(s_val, "y", 1.0), 1.0), 4),
                "z": round(_safe_float(getattr(s_val, "z", 1.0), 1.0), 4),
            },
        })

    armature_name = target_hint or (str(ordered_bones[0].name) if ordered_bones else "MaxSkeleton")
    data = {
        "active_station": "Max3ds",
        "skeleton_type": skeleton_type,
        "archetype": "humanoid",
        "armature_name": armature_name,
        "bones": bones_out,
        "keyframe_poses": keyframe_poses,
        "prop_nodes": prop_nodes,
        "morph_targets": morph_targets,
    }
    return {
        "ok": True,
        "output": f"Захвачена иерархия позы 3ds Max ({armature_name}): костей={len(bones_out)}, пропсов={len(prop_nodes)}, морфов={len(morph_targets)}.",
        "error": "",
        "data": data,
    }


def _apply_baked_animation(payload: dict) -> dict:
    frames = payload.get("frames")
    if not isinstance(frames, list) or len(frames) == 0:
        return {"ok": False, "output": "", "error": "apply_baked_animation требует непустой массив frames."}

    target_hint = str(payload.get("target") or "").strip() or None
    ordered_bones, _, all_objects = _collect_max_skeleton_and_meshes(target_hint)

    fps_val = max(1, min(240, int(payload.get("fps", 30))))
    factor_cm = _max_to_cm_factor()
    cm_to_max = 1.0 / factor_cm if factor_cm > 1e-6 else 1.0
    clear_range = bool(payload.get("clear_range", True))

    sorted_frames = sorted((f for f in frames if isinstance(f, dict)), key=lambda f: int(f.get("frame", 0)))
    frame_nums = [int(f.get("frame", 0)) for f in sorted_frames]
    frame_min = min(frame_nums)
    frame_max = max(frame_nums)

    # Предварительное кэширование словарей костей, пропсов и каналов Morpher до цикла по кадрам
    bone_cache: dict[str, object] = {}
    for b in ordered_bones:
        b_name = str(b.name)
        bone_cache[b_name] = b
        bone_cache[b_name.lower()] = b

    prop_cache: dict[str, object] = {}
    morph_cache: dict[str, list[tuple]] = {}
    for obj in all_objects:
        o_name = str(obj.name)
        prop_cache[o_name] = obj
        prop_cache[o_name.lower()] = obj
        with contextlib.suppress(Exception):
            for m in obj.modifiers:
                if str(rt.classOf(m)) != "Morpher":
                    continue
                for ch_idx in range(1, 101):
                    if not rt.WM3_MC_HasData(m, ch_idx):
                        continue
                    ch_name = str(rt.WM3_MC_GetName(m, ch_idx))
                    if not ch_name:
                        continue
                    morph_cache.setdefault(ch_name, []).append((m, ch_idx))
                    morph_cache.setdefault(ch_name.lower(), []).append((m, ch_idx))

    applied_bone_keys = 0
    applied_prop_keys = 0
    applied_morph_keys = 0
    missing_bones: list[str] = []
    missing_props: list[str] = []

    with pymxs.undo(True, "AI Bio Animation"):
        with contextlib.suppress(Exception):
            rt.frameRate = fps_val
            cur_start = int(rt.animationRange.start.frame) if hasattr(rt.animationRange.start, "frame") else 0
            cur_end = int(rt.animationRange.end.frame) if hasattr(rt.animationRange.end, "frame") else 100
            if frame_min < cur_start or frame_max > cur_end:
                rt.animationRange = rt.interval(min(cur_start, frame_min), max(cur_end, frame_max))

        if clear_range:
            for b in ordered_bones:
                for ctrl_prop in ("position", "rotation"):
                    with contextlib.suppress(Exception):
                        ctrl = getattr(b, ctrl_prop).controller
                        for k_idx in range(ctrl.keys.count, 0, -1):
                            k_f = float(ctrl.keys[k_idx - 1].time.frame)
                            if frame_min <= k_f <= frame_max:
                                rt.deleteKey(ctrl, k_idx)

        with pymxs.animate(True):
            for fr in sorted_frames:
                f_int = int(fr.get("frame", 0))
                with pymxs.attime(rt.Time(f_int)):
                    bones_map = fr.get("bones") if isinstance(fr.get("bones"), dict) else {}
                    for b_key, b_val in bones_map.items():
                        if not isinstance(b_val, dict):
                            continue
                        b_node = bone_cache.get(str(b_key)) or bone_cache.get(str(b_key).lower())
                        if b_node is None:
                            b_node = rt.getNodeByName(str(b_key))
                        if b_node is None:
                            if str(b_key) not in missing_bones:
                                missing_bones.append(str(b_key))
                            continue

                        parent = getattr(b_node, "parent", None)
                        is_root = parent is None or str(b_node.name).lower() in ("hip", "hips", "pelvis", "root")
                        wr = b_val.get("world_rotation")
                        lr = b_val.get("local_rotation")
                        wp = b_val.get("world_position")

                        cur_tm = b_node.transform
                        target_pos = (
                            rt.Point3(
                                _safe_float(wp.get("x", 0.0)) * cm_to_max,
                                _safe_float(wp.get("y", 0.0)) * cm_to_max,
                                _safe_float(wp.get("z", 0.0)) * cm_to_max,
                            )
                            if (is_root and isinstance(wp, dict))
                            else cur_tm.pos
                        )

                        if isinstance(wr, dict):
                            q = rt.Quat(
                                _safe_float(wr.get("x", 0.0)),
                                _safe_float(wr.get("y", 0.0)),
                                _safe_float(wr.get("z", 0.0)),
                                _safe_float(wr.get("w", 1.0), 1.0),
                            )
                            rot_mat = q.toMatrix()
                            rot_mat.pos = target_pos
                            b_node.transform = rot_mat
                            applied_bone_keys += 1
                        elif isinstance(lr, dict):
                            lq = rt.Quat(
                                _safe_float(lr.get("x", 0.0)),
                                _safe_float(lr.get("y", 0.0)),
                                _safe_float(lr.get("z", 0.0)),
                                _safe_float(lr.get("w", 1.0), 1.0),
                            )
                            rot_mat = lq.toMatrix()
                            if parent is not None:
                                rot_mat = rot_mat * parent.transform
                            if not (is_root and isinstance(wp, dict)):
                                rot_mat.pos = cur_tm.pos
                            else:
                                rot_mat.pos = target_pos
                            b_node.transform = rot_mat
                            applied_bone_keys += 1

                    props_map = fr.get("props") if isinstance(fr.get("props"), dict) else {}
                    for p_key, p_val in props_map.items():
                        if not isinstance(p_val, dict):
                            continue
                        p_node = prop_cache.get(str(p_key)) or prop_cache.get(str(p_key).lower()) or rt.getNodeByName(str(p_key))
                        if p_node is None:
                            if str(p_key) not in missing_props:
                                missing_props.append(str(p_key))
                            continue
                        p_tm = p_node.transform
                        p_wp = p_val.get("world_position")
                        p_wr = p_val.get("world_rotation")
                        new_pos = (
                            rt.Point3(
                                _safe_float(p_wp.get("x", 0.0)) * cm_to_max,
                                _safe_float(p_wp.get("y", 0.0)) * cm_to_max,
                                _safe_float(p_wp.get("z", 0.0)) * cm_to_max,
                            )
                            if isinstance(p_wp, dict)
                            else p_tm.pos
                        )
                        if isinstance(p_wr, dict):
                            pq = rt.Quat(
                                _safe_float(p_wr.get("x", 0.0)),
                                _safe_float(p_wr.get("y", 0.0)),
                                _safe_float(p_wr.get("z", 0.0)),
                                _safe_float(p_wr.get("w", 1.0), 1.0),
                            )
                            p_mat = pq.toMatrix()
                            p_mat.pos = new_pos
                            p_node.transform = p_mat
                        elif isinstance(p_wp, dict):
                            p_node.pos = new_pos
                        applied_prop_keys += 1

                    morphs_map = fr.get("morphs") if isinstance(fr.get("morphs"), dict) else {}
                    for m_key, m_val in morphs_map.items():
                        targets = morph_cache.get(str(m_key)) or morph_cache.get(str(m_key).lower())
                        if not targets:
                            continue
                        raw_v = _safe_float(m_val, 0.0)
                        pct_v = raw_v * 100.0 if abs(raw_v) <= 1.0001 else raw_v
                        for mod_obj, ch_idx in targets:
                            with contextlib.suppress(Exception):
                                rt.WM3_MC_SetValue(mod_obj, ch_idx, pct_v)
                                applied_morph_keys += 1

        rt.redrawViews()

    return {
        "ok": True,
        "output": (
            f"Запечена анимация apply_baked_animation в 3ds Max ({fps_val} FPS, кадры {frame_min}..{frame_max}): "
            f"костей={applied_bone_keys}, пропсов={applied_prop_keys}, морфов={applied_morph_keys}."
        ),
        "error": "",
        "data": {
            "fps": fps_val,
            "start_frame": frame_min,
            "end_frame": frame_max,
            "frames_count": len(sorted_frames),
            "applied_bone_keys": applied_bone_keys,
            "applied_prop_keys": applied_prop_keys,
            "applied_morph_keys": applied_morph_keys,
            "missing_bones": missing_bones,
            "missing_props": missing_props,
        },
    }


def _run_structured_action(payload: dict) -> dict:
    action = str(payload.get("action", "")).strip().lower()
    if not action:
        return {"ok": False, "output": "", "error": "Не указано поле action."}

    if action == "capture_scene_pose_hierarchy":
        return _capture_scene_pose_hierarchy(payload)

    if action == "apply_baked_animation":
        return _apply_baked_animation(payload)

    with pymxs.undo(True, f"Universal3DHub: {action}"):
        if action == "set_skin_bone_limit":
            limit = int(payload.get("limit", 4))
            nodes = _resolve_target_nodes(payload.get("target"))
            updated = []
            for obj in nodes:
                with contextlib.suppress(Exception):
                    for m in obj.modifiers:
                        if str(rt.classOf(m)) == "Skin":
                            m.bone_Limit = limit
                            updated.append(str(obj.name))
            rt.redrawViews()
            if not updated:
                return {"ok": False, "output": "", "error": "Модификатор Skin не найден на целевых объектах."}
            return {
                "ok": True,
                "output": f"Skin.bone_Limit = {limit} установлен на: {', '.join(updated)}",
                "error": "",
                "data": {"updated": updated, "limit": limit},
            }

        if action == "reset_xform_and_pivot":
            nodes = _resolve_target_nodes(payload.get("target"))
            reset_names = []
            for obj in nodes:
                if rt.superClassOf(obj) != rt.GeometryClass:
                    continue
                rt.ResetXForm(obj)
                rt.collapseStack(obj)
                obj.pivot = rt.Point3(0.0, 0.0, 0.0)
                reset_names.append(str(obj.name))
            rt.redrawViews()
            return {
                "ok": True,
                "output": f"ResetXForm + Pivot(0,0,0) выполнен для: {', '.join(reset_names) or 'нет Geometry-узлов'}",
                "error": "",
                "data": {"resetObjects": reset_names},
            }

        if action == "import_fbx":
            fbx_path = str(payload.get("path", "")).strip()
            if not fbx_path or not os.path.exists(fbx_path):
                return {"ok": False, "output": "", "error": f"FBX-файл не найден: {fbx_path}"}

            rt.FBXImporterSetParam("ScaleFactor", 1.0)
            rt.FBXImporterSetParam("ConvertUnit", "cm")
            rt.FBXImporterSetParam("UpAxis", "Z")
            rt.importFile(fbx_path, rt.name("noPrompt"))
            rt.redrawViews()
            return {
                "ok": True,
                "output": f"FBX импортирован в 3ds Max: {fbx_path}",
                "error": "",
                "data": {"importedPath": fbx_path, "totalObjects": len(rt.objects)},
            }

        if action == "export_fbx":
            fbx_path = str(payload.get("path", "")).strip()
            if not fbx_path:
                return {"ok": False, "output": "", "error": "Не указан путь экспорта (path)."}

            os.makedirs(os.path.dirname(os.path.abspath(fbx_path)), exist_ok=True)
            rt.FBXExporterSetParam("ASCII", False)
            rt.FBXExporterSetParam("ScaleFactor", 1.0)
            rt.FBXExporterSetParam("ConvertUnit", "cm")
            rt.FBXExporterSetParam("UpAxis", "Z")
            rt.FBXExporterSetParam("Skin", True)
            rt.FBXExporterSetParam("SmoothingGroups", True)
            rt.FBXExporterSetParam("Animation", True)
            selected_only = bool(payload.get("selectedOnly", False))
            rt.exportFile(fbx_path, rt.name("noPrompt"), selectedOnly=selected_only)
            return {
                "ok": True,
                "output": f"FBX экспортирован из 3ds Max: {fbx_path}",
                "error": "",
                "data": {"exportedPath": fbx_path},
            }

        if action == "set_morpher_channels":
            nodes = _resolve_target_nodes(payload.get("target"))
            channels = payload.get("channels") or {}
            updated = []
            for obj in nodes:
                for m in obj.modifiers:
                    if str(rt.classOf(m)) != "Morpher":
                        continue
                    for ch_idx in range(1, 51):
                        if not rt.WM3_MC_HasData(m, ch_idx):
                            continue
                        ch_name = str(rt.WM3_MC_GetName(m, ch_idx))
                        if isinstance(channels, dict) and ch_name in channels:
                            rt.WM3_MC_SetValue(m, ch_idx, float(channels[ch_name]))
                            updated.append(f"{obj.name}.{ch_name}={channels[ch_name]}")
            rt.redrawViews()
            return {
                "ok": True,
                "output": f"Morpher каналы обновлены: {', '.join(updated) or 'совпадений не найдено'}",
                "error": "",
                "data": {"updated": updated},
            }

        if action == "capture_qa_views":
            return _capture_qa_views(payload)

    return {"ok": False, "output": "", "error": f"Неизвестное действие 3ds Max: {action}"}


def _collect_qa_target_meshes(target_name: str | None) -> list:
    candidates: list = []
    if target_name:
        root = rt.getNodeByName(str(target_name).strip())
        if root is not None:
            stack = [root]
            seen = set()
            while stack:
                node = stack.pop()
                node_id = str(getattr(node, "handle", None) or node.name)
                if node_id in seen:
                    continue
                seen.add(node_id)
                candidates.append(node)
                with contextlib.suppress(Exception):
                    for ch in list(node.children):
                        stack.append(ch)
    if not candidates:
        sel = list(rt.selection)
        candidates = sel if sel else list(rt.objects)

    meshes = []
    for obj in candidates:
        with contextlib.suppress(Exception):
            if rt.superClassOf(obj) == rt.GeometryClass and not bool(obj.isHidden):
                meshes.append(obj)
    if not meshes:
        meshes = [obj for obj in candidates if not bool(getattr(obj, "isHidden", False))]
    return meshes


def _compute_qa_bounds(target_name: str | None) -> tuple[tuple[float, float, float], float]:
    meshes = _collect_qa_target_meshes(target_name)
    xs: list[float] = []
    ys: list[float] = []
    zs: list[float] = []

    for obj in meshes:
        with contextlib.suppress(Exception):
            bmin = obj.min
            bmax = obj.max
            vals = (
                float(bmin.x), float(bmax.x),
                float(bmin.y), float(bmax.y),
                float(bmin.z), float(bmax.z),
            )
            if all(math.isfinite(v) for v in vals):
                xs.extend((vals[0], vals[1]))
                ys.extend((vals[2], vals[3]))
                zs.extend((vals[4], vals[5]))

    if xs and ys and zs:
        min_x, max_x = min(xs), max(xs)
        min_y, max_y = min(ys), max(ys)
        min_z, max_z = min(zs), max(zs)
        center = (
            (min_x + max_x) * 0.5,
            (min_y + max_y) * 0.5,
            (min_z + max_z) * 0.5,
        )
        dx = max_x - min_x
        dy = max_y - min_y
        dz = max_z - min_z
        radius = max(0.25, 0.5 * math.sqrt(dx * dx + dy * dy + dz * dz))
        return center, radius

    return (0.0, 0.0, 90.0), 95.0


def _capture_qa_views(payload: dict) -> dict:
    output_dir = str(payload.get("outputDir") or os.path.join(tempfile.gettempdir(), "Universal3DHub_QA")).strip()
    os.makedirs(output_dir, exist_ok=True)
    prefix = re.sub(r"[^A-Za-z0-9_\-]+", "_", str(payload.get("prefix") or "qa")).strip("_") or "qa"

    req_views = payload.get("views")
    if not isinstance(req_views, list) or not req_views:
        req_views = ["front", "side_r", "back", "top_3q"]

    res_raw = payload.get("resolution")
    width, height = 512, 512
    if isinstance(res_raw, (list, tuple)) and len(res_raw) >= 2:
        width = max(256, min(1024, int(res_raw[0])))
        height = max(256, min(1024, int(res_raw[1])))

    center, radius = _compute_qa_bounds(payload.get("target"))

    # Учёт +Z up и единиц сцены 3ds Max: дистанция не менее ~85 см в системных единицах
    unit_cm = 1.0
    with contextlib.suppress(Exception):
        unit_scale = float(rt.units.SystemScale)
        unit_type = str(rt.units.SystemType)
        unit_table = {
            "Millimeters": 0.1,
            "Centimeters": 1.0,
            "Meters": 100.0,
            "Kilometers": 100000.0,
            "Inches": 2.54,
            "Feet": 30.48,
            "Miles": 160934.4,
        }
        unit_cm = max(1e-4, unit_table.get(unit_type, 1.0) * unit_scale)

    dist = max(radius * 2.45, 85.0 / unit_cm)
    view_offsets = {
        "front": (0.0, -dist, 0.0),
        "side_r": (dist, 0.0, 0.0),
        "back": (0.0, dist, 0.0),
        "top_3q": (dist * 0.65, -dist * 0.65, dist * 0.55),
    }

    prev_cam = None
    prev_type = None
    prev_tm = None
    with contextlib.suppress(Exception):
        prev_cam = rt.viewport.getCamera()
    with contextlib.suppress(Exception):
        prev_type = rt.viewport.getType()
    with contextlib.suppress(Exception):
        prev_tm = rt.viewport.getTM()

    center_pt = rt.Point3(center[0], center[1], center[2])
    qa_target = rt.Targetobject(name="_Hub_QA_CamTarget", position=center_pt)
    qa_cam = rt.Targetcamera(name="_Hub_QA_Cam", target=qa_target, position=rt.Point3(center[0], center[1] - dist, center[2]))
    with contextlib.suppress(Exception):
        qa_cam.fov = 45.0

    rendered_views = []
    image_paths = []
    capture_mode = "viewport_dib"

    try:
        rt.viewport.setCamera(qa_cam)
        for raw_view in req_views:
            view_key = str(raw_view).strip().lower()
            off = view_offsets.get(view_key)
            if off is None:
                continue

            qa_target.pos = rt.Point3(center[0], center[1], center[2])
            qa_cam.pos = rt.Point3(center[0] + off[0], center[1] + off[1], center[2] + off[2])
            rt.redrawViews()

            out_path = os.path.join(output_dir, f"{prefix}_{view_key}.png").replace("\\", "/")
            saved = False

            dib = None
            with contextlib.suppress(Exception):
                dib = rt.gw.getViewportDib()
            if dib is None:
                with contextlib.suppress(Exception):
                    dib = rt.viewport.getViewportDib()

            if dib is not None:
                dest_bmp = None
                try:
                    if int(dib.width) != width or int(dib.height) != height:
                        dest_bmp = rt.bitmap(width, height)
                        rt.copy(dib, dest_bmp)
                        dest_bmp.filename = out_path
                        rt.save(dest_bmp)
                    else:
                        dib.filename = out_path
                        rt.save(dib)
                    saved = True
                finally:
                    with contextlib.suppress(Exception):
                        if dest_bmp is not None:
                            rt.close(dest_bmp)
                    with contextlib.suppress(Exception):
                        rt.close(dib)

            if not saved:
                capture_mode = "offscreen_render"
                rt.render(
                    camera=qa_cam,
                    outputSize=rt.Point2(width, height),
                    outputFile=out_path,
                    vfb=False,
                )

            rendered_views.append({"view": view_key, "path": out_path})
            image_paths.append(out_path)
    finally:
        with contextlib.suppress(Exception):
            if prev_cam is not None and rt.isValidNode(prev_cam):
                rt.viewport.setCamera(prev_cam)
            elif prev_type is not None:
                rt.viewport.setType(prev_type)
                if prev_tm is not None:
                    rt.viewport.setTM(prev_tm)
        with contextlib.suppress(Exception):
            if rt.isValidNode(qa_cam):
                rt.delete(qa_cam)
        with contextlib.suppress(Exception):
            if rt.isValidNode(qa_target):
                rt.delete(qa_target)
        with contextlib.suppress(Exception):
            rt.redrawViews()

    return {
        "ok": True,
        "output": f"Снято {len(rendered_views)} QA-ракурсов 3ds Max ({capture_mode}) в {output_dir}.",
        "error": "",
        "data": {
            "outputDir": output_dir.replace("\\", "/"),
            "views": rendered_views,
            "imagePaths": image_paths,
            "resolution": [width, height],
            "captureMode": capture_mode,
            "coordinateSystem": {
                "upAxis": "+Z",
                "forwardAxis": "-Y",
                "unitScaleCm": unit_cm,
            },
        },
    }


def _execute_max_command(payload: dict) -> dict:
    cmd = str(payload.get("cmd", "ping")).strip().lower()
    if cmd == "ping":
        sel_count = len(rt.selection)
        return {
            "ok": True,
            "app": "3dsMax",
            "version": str(rt.maxVersion()[0]),
            "objectCount": len(rt.objects),
            "selectedCount": sel_count,
            "output": f"3ds Max готов (объектов: {len(rt.objects)}, выделено: {sel_count}).",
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

    stdout_buf = io.StringIO()
    stderr_buf = io.StringIO()
    exec_globals = {
        "__builtins__": __builtins__,
        "pymxs": pymxs,
        "rt": rt,
    }

    ok = True
    error_text = ""
    try:
        with pymxs.undo(True, "Universal3DHub AI Command"):
            with contextlib.redirect_stdout(stdout_buf), contextlib.redirect_stderr(stderr_buf):
                exec(compile(code, "<universal3d_hub_max_ai>", "exec"), exec_globals)
        rt.redrawViews()
    except Exception:
        ok = False
        error_text = traceback.format_exc()

    err_combined = stderr_buf.getvalue()
    if error_text:
        err_combined = f"{err_combined}\n{error_text}".strip()

    return {
        "ok": ok,
        "output": stdout_buf.getvalue().strip(),
        "error": err_combined,
    }


def _poll_queue() -> None:
    while not _cmd_queue.empty():
        payload, done_event, result_holder = _cmd_queue.get_nowait()
        try:
            result_holder["data"] = _execute_max_command(payload)
        except Exception as exc:
            result_holder["data"] = {"ok": False, "output": "", "error": str(exc)}
        finally:
            done_event.set()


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
            resp = {"ok": False, "output": "", "error": "Таймаут выполнения в главном потоке 3ds Max."}
        else:
            resp = result_holder.get("data", {"ok": False, "output": "", "error": "Нет ответа."})

        conn.sendall((json.dumps(resp, ensure_ascii=False) + "\n").encode("utf-8"))
    except Exception as exc:
        with contextlib.suppress(Exception):
            conn.sendall((json.dumps({"ok": False, "output": "", "error": str(exc)}, ensure_ascii=False) + "\n").encode("utf-8"))
    finally:
        with contextlib.suppress(Exception):
            conn.close()


def _server_loop() -> None:
    global _server_socket
    try:
        srv = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        srv.bind((HOST, PORT))
        srv.listen(8)
        srv.settimeout(0.5)
        _server_socket = srv

        while _running:
            try:
                conn, _ = srv.accept()
                threading.Thread(target=_handle_client, args=(conn,), daemon=True).start()
            except socket.timeout:
                continue
            except OSError:
                break
    except Exception as exc:
        print(f"[max_live_listener] Ошибка TCP-сервера: {exc}", flush=True)
    finally:
        if _server_socket is not None:
            with contextlib.suppress(Exception):
                _server_socket.close()
            _server_socket = None


def stop_max_live_listener() -> None:
    global _running, _qt_timer, _server_socket
    _running = False
    if _qt_timer is not None:
        _qt_timer.stop()
        _qt_timer = None
    if _server_socket is not None:
        with contextlib.suppress(Exception):
            _server_socket.close()
        _server_socket = None
    print("[max_live_listener] Слушатель остановлен.", flush=True)


def start_max_live_listener() -> None:
    global _running, _qt_timer
    stop_max_live_listener()
    _running = True

    _qt_timer = QtCore.QTimer()
    _qt_timer.timeout.connect(_poll_queue)
    _qt_timer.start(80)

    threading.Thread(target=_server_loop, daemon=True).start()
    print(f"[max_live_listener] Live Bridge активен на {HOST}:{PORT} (с поддержкой Undo).", flush=True)


if __name__ == "__main__":
    start_max_live_listener()
