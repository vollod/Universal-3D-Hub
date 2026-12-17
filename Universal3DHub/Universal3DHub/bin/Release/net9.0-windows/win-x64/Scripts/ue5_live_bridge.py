"""
Universal 3D Hub — Live Command Bridge for Unreal Engine 5 (Этап 5)

Установка и запуск в открытом редакторе UE5 (требуется включенный Python Editor Script Plugin):
  1. Tools -> Execute Python Script... -> выбрать Scripts/ue5_live_bridge.py
  2. Либо добавить путь к скрипту в Project Settings -> Plugins -> Python -> Startup Scripts.

Возможности:
  - Поднимает локальный TCP JSON-сервер на 127.0.0.1:17348.
  - Безопасно выполняет команды в главном Slate-потоке через unreal.register_slate_post_tick_callback.
  - Автоматически оборачивает изменения в unreal.ScopedEditorTransaction (Undo).
  - Поддерживает: ping, inspect_scene (акторы уровня, Content Browser, SkeletalMesh, плагины), action (импорт FBX/текстур, MaterialInstance, настройки скелета), exec.
"""

from __future__ import annotations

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

try:
    import unreal  # type: ignore
except ImportError:
    unreal = None

HOST = "127.0.0.1"
DEFAULT_PORT = 17348

_server_socket = None
_server_thread = None
_running = False
_tick_handle = None
_qa_capture_job: dict | None = None
_cmd_queue: "queue.Queue[tuple[dict, threading.Event, dict]]" = queue.Queue()
_state = {
    "port": DEFAULT_PORT,
    "commands_count": 0,
    "last_command": "idle",
    "last_time": "-",
}


def _mark_command(label: str) -> None:
    _state["commands_count"] += 1
    _state["last_command"] = label
    _state["last_time"] = time.strftime("%H:%M:%S")


def _discover_enabled_plugins() -> list[str]:
    plugins: list[str] = []
    if unreal is None:
        return plugins
    with contextlib.suppress(Exception):
        proj_file = unreal.Paths.get_project_file_path()
        if proj_file and os.path.exists(proj_file):
            with open(proj_file, "r", encoding="utf-8", errors="ignore") as fh:
                pdata = json.load(fh)
            for p in pdata.get("Plugins", []):
                if p.get("Enabled", False):
                    plugins.append(str(p.get("Name", "")))
    return [p for p in plugins if p][:40]


def _inspect_scene(payload: dict) -> dict:
    if unreal is None:
        return {"ok": False, "output": "", "error": "Модуль unreal недоступен (скрипт должен быть запущен внутри Unreal Engine 5 Editor)."}

    max_objects = int(payload.get("maxObjects", 60))

    editor_subsys = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    actors = list(editor_subsys.get_all_level_actors()) if editor_subsys else []
    selected_actors = list(editor_subsys.get_selected_level_actors()) if editor_subsys else []

    actor_entries = []
    for actor in actors[:max_objects]:
        loc = actor.get_actor_location()
        actor_entries.append({
            "name": actor.get_actor_label(),
            "class": actor.get_class().get_name(),
            "location": [round(float(loc.x), 2), round(float(loc.y), 2), round(float(loc.z), 2)],
        })

    selected_assets = []
    with contextlib.suppress(Exception):
        for asset in unreal.EditorUtilityLibrary.get_selected_assets()[:20]:
            selected_assets.append({
                "name": asset.get_name(),
                "class": asset.get_class().get_name(),
                "path": asset.get_path_name(),
            })

    imported_assets = []
    skeletal_meshes = []
    with contextlib.suppress(Exception):
        asset_lib = unreal.EditorAssetLibrary
        for asset_path in asset_lib.list_assets("/Game/Imported", recursive=True)[:60]:
            loaded = asset_lib.load_asset(asset_path)
            if not loaded:
                continue
            cls_name = loaded.get_class().get_name()
            imported_assets.append({"path": asset_path, "class": cls_name})
            if cls_name == "SkeletalMesh":
                morph_names = []
                with contextlib.suppress(Exception):
                    morph_names = [str(m.get_name()) for m in loaded.get_all_morph_target_names()[:25]]
                skeletal_meshes.append({
                    "name": loaded.get_name(),
                    "path": asset_path,
                    "skeleton": loaded.skeleton.get_name() if getattr(loaded, "skeleton", None) else None,
                    "morphTargets": morph_names,
                })

    enabled_plugins = _discover_enabled_plugins()
    engine_version = "UE5"
    with contextlib.suppress(Exception):
        engine_version = str(unreal.SystemLibrary.get_engine_version())

    data = {
        "engineVersion": engine_version,
        "projectName": unreal.SystemLibrary.get_game_name(),
        "totalActorsInLevel": len(actors),
        "selectedActors": [a.get_actor_label() for a in selected_actors[:20]],
        "actors": actor_entries,
        "selectedAssets": selected_assets,
        "importedAssets": imported_assets,
        "skeletalMeshes": skeletal_meshes,
        "enabledProjectPlugins": enabled_plugins,
    }

    summary = (
        f"Unreal Engine ({engine_version}): акторов={len(actors)}, "
        f"выделено акторов={len(selected_actors)}, ассетов в /Game/Imported={len(imported_assets)}"
    )
    _mark_command("inspect_scene")
    return {"ok": True, "output": summary, "error": "", "data": data}


def _ue_safe_float(val, default: float = 0.0) -> float:
    try:
        f = float(val)
        return f if math.isfinite(f) else default
    except Exception:
        return default


def _ue_vec_to_solver(v) -> dict:
    return {
        "x": round(_ue_safe_float(getattr(v, "x", 0.0)), 4),
        "y": round(_ue_safe_float(getattr(v, "y", 0.0)), 4),
        "z": round(_ue_safe_float(getattr(v, "z", 0.0)), 4),
    }


def _ue_quat_to_solver(q) -> dict:
    qx = _ue_safe_float(getattr(q, "x", 0.0), 0.0)
    qy = _ue_safe_float(getattr(q, "y", 0.0), 0.0)
    qz = _ue_safe_float(getattr(q, "z", 0.0), 0.0)
    qw = _ue_safe_float(getattr(q, "w", 1.0), 1.0)
    norm = math.sqrt(qx * qx + qy * qy + qz * qz + qw * qw)
    if norm < 1e-8:
        return {"x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0}
    return {
        "x": round(qx / norm, 6),
        "y": round(qy / norm, 6),
        "z": round(qz / norm, 6),
        "w": round(qw / norm, 6),
    }


def _detect_ue5_skeleton_type(bone_names: list[str], hint: str | None) -> str:
    if hint:
        return hint
    lowered = {b.lower() for b in bone_names}
    if "thigh_l" in lowered or "upperarm_l" in lowered or "pelvis" in lowered:
        return "Ue5Mannequin"
    if "l_thigh" in lowered or "l_forearm" in lowered:
        return "Genesis9"
    if "lthighbend" in lowered or "lforearmbend" in lowered:
        return "Genesis8Female"
    return "Ue5Mannequin"


def _find_target_skeletal_actor(target_hint: str | None):
    editor_subsys = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    actors = list(editor_subsys.get_all_level_actors()) if editor_subsys else []
    selected = list(editor_subsys.get_selected_level_actors()) if editor_subsys else []

    def _get_skel_comp(actor):
        with contextlib.suppress(Exception):
            comp = actor.get_component_by_class(unreal.SkeletalMeshComponent)
            if comp and getattr(comp, "skeletal_mesh", None) is not None:
                return comp
            if comp and getattr(comp, "skinned_asset", None) is not None:
                return comp
        return None

    if target_hint:
        low = target_hint.lower()
        for a in actors:
            if a.get_actor_label().lower() == low or a.get_name().lower() == low:
                comp = _get_skel_comp(a)
                if comp is not None:
                    return a, comp, actors

    for a in selected:
        comp = _get_skel_comp(a)
        if comp is not None:
            return a, comp, actors

    for a in actors:
        comp = _get_skel_comp(a)
        if comp is not None:
            return a, comp, actors

    return None, None, actors


def _capture_scene_pose_hierarchy(payload: dict) -> dict:
    if unreal is None:
        return {"ok": False, "output": "", "error": "Модуль unreal недоступен."}

    target_hint = str(payload.get("target") or payload.get("armatureName") or "").strip() or None
    skeleton_hint = str(payload.get("skeletonHint") or "").strip() or None

    actor, sk_comp, all_actors = _find_target_skeletal_actor(target_hint)
    if actor is None or sk_comp is None:
        return {"ok": False, "output": "", "error": "SkeletalMeshActor с активным SkeletalMesh не найден на уровне UE5."}

    sk_mesh = getattr(sk_comp, "skinned_asset", None) or getattr(sk_comp, "skeletal_mesh", None)
    num_bones = int(sk_comp.get_num_bones())
    bone_names = [str(sk_comp.get_bone_name(i)) for i in range(num_bones)]
    skeleton_type = _detect_ue5_skeleton_type(bone_names, skeleton_hint)

    world_pos_by_name: dict[str, dict] = {}
    world_xf_by_name: dict[str, object] = {}
    bones_out = []

    ref_skeleton = sk_mesh.get_editor_property("skeleton") if sk_mesh else None
    for idx in range(num_bones):
        b_name = bone_names[idx]
        w_xf = sk_comp.get_socket_transform(b_name, unreal.RelativeTransformSpace.RTS_WORLD)
        world_xf_by_name[b_name] = w_xf
        w_loc = w_xf.translation
        w_rot = w_xf.rotation
        w_scale = w_xf.scale3d
        w_pos_obj = _ue_vec_to_solver(w_loc)
        world_pos_by_name[b_name] = w_pos_obj

        parent_name = None
        with contextlib.suppress(Exception):
            p_name_raw = str(sk_comp.get_parent_bone(b_name))
            if p_name_raw and p_name_raw != "None":
                parent_name = p_name_raw

        if parent_name and parent_name in world_xf_by_name:
            p_xf = world_xf_by_name[parent_name]
            l_xf = w_xf.make_relative(p_xf)
            l_loc = l_xf.translation
            l_rot = l_xf.rotation
            p_pos = world_pos_by_name[parent_name]
            dx = w_pos_obj["x"] - p_pos["x"]
            dy = w_pos_obj["y"] - p_pos["y"]
            dz = w_pos_obj["z"] - p_pos["z"]
            cal_len_cm = math.sqrt(dx * dx + dy * dy + dz * dz)
        else:
            l_loc = w_loc
            l_rot = w_rot
            cal_len_cm = 0.0

        bones_out.append({
            "name": b_name,
            "parent_name": parent_name,
            "world_position": w_pos_obj,
            "world_rotation": _ue_quat_to_solver(w_rot),
            "local_position": _ue_vec_to_solver(l_loc),
            "local_rotation": _ue_quat_to_solver(l_rot),
            "scale": _ue_vec_to_solver(w_scale),
            "calibrated_length_cm": round(cal_len_cm, 3),
        })

    morph_targets = []
    mesh_comps = []
    with contextlib.suppress(Exception):
        mesh_comps = list(actor.get_components_by_class(unreal.SkeletalMeshComponent))
    if not mesh_comps:
        mesh_comps = [sk_comp]

    for m_comp in mesh_comps:
        m_asset = getattr(m_comp, "skinned_asset", None) or getattr(m_comp, "skeletal_mesh", None)
        if m_asset is None:
            continue
        m_name = str(m_asset.get_name())
        low_m = (m_comp.get_name() + "_" + m_name).lower()
        is_cloth = (m_comp != sk_comp) or any(t in low_m for t in ("cloth", "dress", "shirt", "jacket", "skirt", "pants", "hair"))
        with contextlib.suppress(Exception):
            for mt_name in m_asset.get_all_morph_target_names():
                mt_str = str(mt_name)
                cur_val = _ue_safe_float(m_comp.get_morph_target(mt_name), 0.0)
                morph_targets.append({
                    "mesh_name": m_name,
                    "morph_name": mt_str,
                    "value": round(cur_val, 4),
                    "is_clothing_mesh": is_cloth,
                })

    prop_nodes = []
    for a in all_actors:
        if a == actor:
            continue
        cls_name = a.get_class().get_name()
        if cls_name in ("CameraActor", "CineCameraActor", "DirectionalLight", "PointLight", "SpotLight", "SkyLight"):
            continue
        a_xf = a.get_actor_transform()
        p_actor = None
        with contextlib.suppress(Exception):
            p_actor = a.get_attach_parent_actor()
        prop_nodes.append({
            "name": a.get_actor_label(),
            "parent_name": p_actor.get_actor_label() if p_actor is not None else None,
            "world_position": _ue_vec_to_solver(a_xf.translation),
            "world_rotation": _ue_quat_to_solver(a_xf.rotation),
            "scale": _ue_vec_to_solver(a_xf.scale3d),
        })

    armature_name = actor.get_actor_label()
    data = {
        "active_station": "Unreal",
        "skeleton_type": skeleton_type,
        "archetype": "humanoid",
        "armature_name": armature_name,
        "bones": bones_out,
        "keyframe_poses": [],
        "prop_nodes": prop_nodes,
        "morph_targets": morph_targets,
    }
    _mark_command("capture_scene_pose_hierarchy")
    return {
        "ok": True,
        "output": f"Захвачена иерархия позы UE5 ({armature_name}): костей={len(bones_out)}, пропсов={len(prop_nodes)}, морфов={len(morph_targets)}.",
        "error": "",
        "data": data,
    }


def _apply_baked_animation(payload: dict) -> dict:
    if unreal is None:
        return {"ok": False, "output": "", "error": "Модуль unreal недоступен."}

    frames = payload.get("frames")
    if not isinstance(frames, list) or len(frames) == 0:
        return {"ok": False, "output": "", "error": "apply_baked_animation требует непустой массив frames."}

    target_hint = str(payload.get("target") or "").strip() or None
    actor, sk_comp, all_actors = _find_target_skeletal_actor(target_hint)
    if actor is None or sk_comp is None:
        return {"ok": False, "output": "", "error": "SkeletalMeshActor для apply_baked_animation в UE5 не найден."}

    sk_mesh = getattr(sk_comp, "skinned_asset", None) or getattr(sk_comp, "skeletal_mesh", None)
    skeleton = sk_mesh.skeleton if (sk_mesh and getattr(sk_mesh, "skeleton", None)) else None

    fps_val = max(1, min(240, int(payload.get("fps", 30))))
    sorted_frames = sorted((f for f in frames if isinstance(f, dict)), key=lambda f: int(f.get("frame", 0)))
    frame_nums = [int(f.get("frame", 0)) for f in sorted_frames]
    frame_min = min(frame_nums)
    frame_max = max(frame_nums)

    # Кэш костей, пропсов и SkeletalMeshComponent до цикла по кадрам
    bone_names = [str(sk_comp.get_bone_name(i)) for i in range(int(sk_comp.get_num_bones()))]
    bone_lookup = {b.lower(): b for b in bone_names}
    prop_lookup: dict[str, object] = {}
    for a in all_actors:
        prop_lookup[a.get_actor_label()] = a
        prop_lookup[a.get_actor_label().lower()] = a
        prop_lookup[a.get_name().lower()] = a

    mesh_comps = []
    with contextlib.suppress(Exception):
        mesh_comps = list(actor.get_components_by_class(unreal.SkeletalMeshComponent))
    if not mesh_comps:
        mesh_comps = [sk_comp]

    # Создаем или обновляем AnimSequence с ключевыми дорожками костей и MorphTarget-кривыми
    anim_asset_path = ""
    anim_seq = None
    if skeleton is not None:
        with contextlib.suppress(Exception):
            dest_pkg = "/Game/Imported/Animations"
            seq_name = f"AS_{actor.get_actor_label()}_BioTransition"
            anim_asset_path = f"{dest_pkg}/{seq_name}"
            if unreal.EditorAssetLibrary.does_asset_exist(anim_asset_path):
                anim_seq = unreal.EditorAssetLibrary.load_asset(anim_asset_path)
            else:
                factory = unreal.AnimSequenceFactory()
                factory.target_skeleton = skeleton
                anim_seq = unreal.AssetToolsHelpers.get_asset_tools().create_asset(
                    seq_name, dest_pkg, unreal.AnimSequence, factory
                )

    controller = getattr(anim_seq, "controller", None) if anim_seq is not None else None
    applied_bone_keys = 0
    applied_prop_keys = 0
    applied_morph_keys = 0
    missing_bones: list[str] = []
    missing_props: list[str] = []

    bone_positions_per_track: dict[str, list] = {}
    bone_rotations_per_track: dict[str, list] = {}
    bone_scales_per_track: dict[str, list] = {}
    morph_curves_per_name: dict[str, list[tuple[float, float]]] = {}

    for fr in sorted_frames:
        f_int = int(fr.get("frame", 0))
        t_sec = float(f_int - frame_min) / float(fps_val)

        bones_map = fr.get("bones") if isinstance(fr.get("bones"), dict) else {}
        for b_key, b_val in bones_map.items():
            if not isinstance(b_val, dict):
                continue
            resolved_bone = bone_lookup.get(str(b_key).lower())
            if resolved_bone is None:
                if str(b_key) not in missing_bones:
                    missing_bones.append(str(b_key))
                continue

            lp = b_val.get("local_position") or {}
            lr = b_val.get("local_rotation") or {}
            bone_positions_per_track.setdefault(resolved_bone, []).append(
                unreal.Vector(
                    _ue_safe_float(lp.get("x", 0.0)),
                    _ue_safe_float(lp.get("y", 0.0)),
                    _ue_safe_float(lp.get("z", 0.0)),
                )
            )
            bone_rotations_per_track.setdefault(resolved_bone, []).append(
                unreal.Quat(
                    _ue_safe_float(lr.get("x", 0.0)),
                    _ue_safe_float(lr.get("y", 0.0)),
                    _ue_safe_float(lr.get("z", 0.0)),
                    _ue_safe_float(lr.get("w", 1.0), 1.0),
                )
            )
            bone_scales_per_track.setdefault(resolved_bone, []).append(unreal.Vector(1.0, 1.0, 1.0))
            applied_bone_keys += 1

        morphs_map = fr.get("morphs") if isinstance(fr.get("morphs"), dict) else {}
        for m_key, m_val in morphs_map.items():
            f_val = _ue_safe_float(m_val, 0.0)
            morph_curves_per_name.setdefault(str(m_key), []).append((t_sec, f_val))
            applied_morph_keys += 1

        props_map = fr.get("props") if isinstance(fr.get("props"), dict) else {}
        for p_key, p_val in props_map.items():
            if str(p_key) not in prop_lookup and str(p_key).lower() not in prop_lookup:
                if str(p_key) not in missing_props:
                    missing_props.append(str(p_key))
            else:
                applied_prop_keys += 1

    if controller is not None:
        with contextlib.suppress(Exception):
            controller.open_bracket("Apply Baked Animation", False)
            controller.remove_all_bone_tracks(False)
            controller.set_frame_rate(unreal.FrameRate(fps_val, 1), False)
            controller.set_number_of_frames(max(1, len(sorted_frames) - 1), False)
            for b_name, pos_keys in bone_positions_per_track.items():
                controller.add_bone_curve(b_name, False)
                controller.set_bone_track_keys(
                    b_name,
                    pos_keys,
                    bone_rotations_per_track[b_name],
                    bone_scales_per_track[b_name],
                    False,
                )
            for mt_name, pts in morph_curves_per_name.items():
                curve_id = unreal.AnimationCurveIdentifier(mt_name, unreal.RawCurveTrackTypes.RCT_FLOAT)
                controller.add_curve(curve_id, 4, False)
                for t_val, y_val in pts:
                    controller.set_curve_key(curve_id, unreal.RichCurveKey(t_val, y_val), False)
            controller.notify_populated()
            controller.close_bracket(False)
            unreal.EditorAssetLibrary.save_loaded_asset(anim_seq)

    # Применяем финальный кадр на уровень (актор, пропсы и MorphTarget для мгновенного превью во вьюпорте)
    last_frame = sorted_frames[-1]
    last_morphs = last_frame.get("morphs") if isinstance(last_frame.get("morphs"), dict) else {}
    for m_key, m_val in last_morphs.items():
        f_val = _ue_safe_float(m_val, 0.0)
        for m_comp in mesh_comps:
            with contextlib.suppress(Exception):
                m_comp.set_morph_target(str(m_key), f_val)

    last_props = last_frame.get("props") if isinstance(last_frame.get("props"), dict) else {}
    for p_key, p_val in last_props.items():
        if not isinstance(p_val, dict):
            continue
        p_actor = prop_lookup.get(str(p_key)) or prop_lookup.get(str(p_key).lower())
        if p_actor is None:
            continue
        p_wp = p_val.get("world_position")
        p_wr = p_val.get("world_rotation")
        new_loc = (
            unreal.Vector(
                _ue_safe_float(p_wp.get("x", 0.0)),
                _ue_safe_float(p_wp.get("y", 0.0)),
                _ue_safe_float(p_wp.get("z", 0.0)),
            )
            if isinstance(p_wp, dict)
            else p_actor.get_actor_location()
        )
        new_rot = (
            unreal.Quat(
                _ue_safe_float(p_wr.get("x", 0.0)),
                _ue_safe_float(p_wr.get("y", 0.0)),
                _ue_safe_float(p_wr.get("z", 0.0)),
                _ue_safe_float(p_wr.get("w", 1.0), 1.0),
            ).rotator()
            if isinstance(p_wr, dict)
            else p_actor.get_actor_rotation()
        )
        with contextlib.suppress(Exception):
            p_actor.set_actor_location_and_rotation(new_loc, new_rot, False, True)

    if anim_seq is not None:
        with contextlib.suppress(Exception):
            sk_comp.set_animation_mode(unreal.AnimationMode.ANIMATION_SINGLE_NODE)
            sk_comp.set_animation(anim_seq)

    _mark_command("apply_baked_animation")
    return {
        "ok": True,
        "output": (
            f"Запечена анимация apply_baked_animation в UE5 ({fps_val} FPS, кадры {frame_min}..{frame_max}): "
            f"костей={applied_bone_keys}, пропсов={applied_prop_keys}, MorphTarget={applied_morph_keys}."
        ),
        "error": "",
        "data": {
            "armature": actor.get_actor_label(),
            "animSequencePath": anim_asset_path,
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
    if unreal is None:
        return {"ok": False, "output": "", "error": "Модуль unreal недоступен."}

    action = str(payload.get("action", "")).strip().lower()
    if not action:
        return {"ok": False, "output": "", "error": "Не указано поле action."}

    if action == "capture_scene_pose_hierarchy":
        return _capture_scene_pose_hierarchy(payload)

    with unreal.ScopedEditorTransaction(f"Universal3DHub: {action}"):
        if action == "apply_baked_animation":
            return _apply_baked_animation(payload)
        if action == "list_plugins":
            plugins = _discover_enabled_plugins()
            _mark_command(action)
            return {
                "ok": True,
                "output": f"Активных плагинов проекта UE5: {len(plugins)}",
                "error": "",
                "data": {"plugins": plugins},
            }

        if action == "import_fbx":
            fbx_path = str(payload.get("path", "")).strip()
            if not fbx_path or not os.path.exists(fbx_path):
                return {"ok": False, "output": "", "error": f"FBX-файл не найден: {fbx_path}"}

            dest_path = str(payload.get("destinationPath", "/Game/Imported/Characters")).strip() or "/Game/Imported/Characters"
            dest_name = str(payload.get("destinationName", "")).strip()
            if not dest_name:
                dest_name = os.path.splitext(os.path.basename(fbx_path))[0]

            as_skeletal = bool(payload.get("skeletal", True))
            import_morphs = bool(payload.get("importMorphs", True))
            skeleton_path = str(payload.get("skeletonPath", "")).strip()

            task = unreal.AssetImportTask()
            task.filename = fbx_path
            task.destination_path = dest_path
            task.destination_name = dest_name
            task.replace_existing = True
            task.automated = True
            task.save = True

            options = unreal.FbxImportUI()
            options.import_mesh = True
            options.import_as_skeletal = as_skeletal
            options.import_animations = bool(payload.get("importAnim", False))
            options.import_materials = False
            options.import_textures = False
            if as_skeletal:
                options.skeletal_mesh_import_data.import_morph_targets = import_morphs
                options.skeletal_mesh_import_data.normal_import_method = (
                    unreal.FBXNormalImportMethod.FBXNIM_IMPORT_NORMALS_AND_TANGENTS
                )
                if skeleton_path:
                    skel = unreal.EditorAssetLibrary.load_asset(skeleton_path)
                    if skel:
                        options.skeleton = skel
            else:
                options.static_mesh_import_data.combine_meshes = True
                options.static_mesh_import_data.generate_lightmap_u_vs = False

            task.options = options
            unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks([task])

            imported_paths = list(task.imported_object_paths) if getattr(task, "imported_object_paths", None) else []
            _mark_command(action)
            return {
                "ok": True,
                "output": f"FBX импортирован в UE5 ({dest_path}/{dest_name}): {', '.join(imported_paths) or 'готово'}",
                "error": "",
                "data": {"importedPaths": imported_paths, "destination": f"{dest_path}/{dest_name}"},
            }

        if action == "import_textures_ue5":
            tex_dir = str(payload.get("texturesDir", "")).strip()
            dest_path = str(payload.get("destinationPath", "/Game/Imported/Textures")).strip() or "/Game/Imported/Textures"
            if not tex_dir or not os.path.isdir(tex_dir):
                return {"ok": False, "output": "", "error": f"Папка текстур не найдена: {tex_dir}"}

            tasks = []
            for fname in os.listdir(tex_dir):
                if not fname.lower().endswith((".png", ".tga", ".jpg", ".jpeg")):
                    continue
                t = unreal.AssetImportTask()
                t.filename = os.path.join(tex_dir, fname)
                t.destination_path = dest_path
                t.replace_existing = True
                t.automated = True
                t.save = True
                tasks.append(t)

            if not tasks:
                return {"ok": False, "output": "", "error": "Подходящие текстуры не найдены."}

            unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks(tasks)
            imported = []
            for t in tasks:
                for p in getattr(t, "imported_object_paths", []) or []:
                    tex = unreal.EditorAssetLibrary.load_asset(p)
                    if tex and isinstance(tex, unreal.Texture2D):
                        upper_name = tex.get_name().upper()
                        if upper_name.endswith("_N"):
                            tex.srgb = False
                            tex.compression_settings = unreal.TextureCompressionSettings.TC_NORMALMAP
                        elif upper_name.endswith("_ORM") or upper_name.endswith("_M"):
                            tex.srgb = False
                            tex.compression_settings = unreal.TextureCompressionSettings.TC_MASKS
                        unreal.EditorAssetLibrary.save_loaded_asset(tex)
                    imported.append(p)

            _mark_command(action)
            return {
                "ok": True,
                "output": f"Импортировано текстур UE5: {len(imported)} в {dest_path}",
                "error": "",
                "data": {"importedTextures": imported},
            }

        if action == "create_material_instance":
            mi_name = str(payload.get("name", "MI_Hub_Asset")).strip()
            dest_path = str(payload.get("destinationPath", "/Game/Imported/Materials")).strip()
            parent_path = str(payload.get("parentMaterial", "")).strip()
            tex_params = payload.get("textures") or {}

            asset_path = f"{dest_path.rstrip('/')}/{mi_name}"
            mi = None
            if unreal.EditorAssetLibrary.does_asset_exist(asset_path):
                mi = unreal.EditorAssetLibrary.load_asset(asset_path)
            else:
                factory = unreal.MaterialInstanceConstantFactoryNew()
                mi = unreal.AssetToolsHelpers.get_asset_tools().create_asset(
                    mi_name, dest_path, unreal.MaterialInstanceConstant, factory
                )

            if mi is None:
                return {"ok": False, "output": "", "error": f"Не удалось создать MaterialInstance {asset_path}"}

            if parent_path:
                parent_mat = unreal.EditorAssetLibrary.load_asset(parent_path)
                if parent_mat:
                    unreal.MaterialEditingLibrary.set_material_instance_parent(mi, parent_mat)

            if isinstance(tex_params, dict):
                for param_name, tex_asset_path in tex_params.items():
                    tex = unreal.EditorAssetLibrary.load_asset(str(tex_asset_path))
                    if tex:
                        unreal.MaterialEditingLibrary.set_material_instance_texture_parameter_value(
                            mi, str(param_name), tex
                        )

            unreal.EditorAssetLibrary.save_loaded_asset(mi)
            _mark_command(action)
            return {
                "ok": True,
                "output": f"MaterialInstance настроен и сохранен: {asset_path}",
                "error": "",
                "data": {"materialInstancePath": asset_path},
            }

        if action == "apply_materials_spec":
            spec_path = str(payload.get("specPath", "")).strip()
            dest_path = str(payload.get("destinationPath", "/Game/Imported/Materials")).strip()
            textures_dest = str(payload.get("texturesDestination", "/Game/Imported/Textures")).strip()
            parent_path = str(payload.get("parentMaterial", "")).strip()

            if not spec_path or not os.path.exists(spec_path):
                return {"ok": False, "output": "", "error": f"Файл materials_spec.json не найден: {spec_path}"}

            with open(spec_path, "r", encoding="utf-8") as fh:
                spec_data = json.load(fh)
            materials = spec_data.get("materials", [])
            if not materials:
                return {"ok": True, "output": "Список материалов в materials_spec.json пуст.", "error": ""}

            tex_assets: list[str] = []
            with contextlib.suppress(Exception):
                tex_assets = list(unreal.EditorAssetLibrary.list_assets(textures_dest, recursive=True))

            created_mats: list[str] = []
            for m in materials:
                mi_name = str(m.get("name", "MI_Hub_Mat")).strip() or "MI_Hub_Mat"
                asset_path = f"{dest_path.rstrip('/')}/{mi_name}"
                mi = (
                    unreal.EditorAssetLibrary.load_asset(asset_path)
                    if unreal.EditorAssetLibrary.does_asset_exist(asset_path)
                    else unreal.AssetToolsHelpers.get_asset_tools().create_asset(
                        mi_name, dest_path, unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew()
                    )
                )
                if mi is None:
                    continue

                if parent_path:
                    parent_mat = unreal.EditorAssetLibrary.load_asset(parent_path)
                    if parent_mat:
                        unreal.MaterialEditingLibrary.set_material_instance_parent(mi, parent_mat)

                with contextlib.suppress(Exception):
                    unreal.MaterialEditingLibrary.set_material_instance_scalar_parameter_value(mi, "Roughness", float(m.get("roughness", 0.5)))
                    unreal.MaterialEditingLibrary.set_material_instance_scalar_parameter_value(mi, "Metallic", float(m.get("metallic", 0.0)))
                    unreal.MaterialEditingLibrary.set_material_instance_scalar_parameter_value(mi, "Specular", float(m.get("specular", 0.5)))
                    em_strength = float(m.get("emissionStrength", 0.0))
                    if em_strength > 0.0:
                        unreal.MaterialEditingLibrary.set_material_instance_scalar_parameter_value(mi, "EmissiveStrength", em_strength)
                        ec = m.get("emissionColor", [0.0, 0.0, 0.0, 1.0])
                        unreal.MaterialEditingLibrary.set_material_instance_vector_parameter_value(
                            mi, "EmissiveColor", unreal.LinearColor(ec[0], ec[1], ec[2], ec[3] if len(ec) > 3 else 1.0)
                        )
                    bc = m.get("baseColor", [0.8, 0.8, 0.8, 1.0])
                    unreal.MaterialEditingLibrary.set_material_instance_vector_parameter_value(
                        mi, "BaseColor", unreal.LinearColor(bc[0], bc[1], bc[2], bc[3] if len(bc) > 3 else 1.0)
                    )

                for suffix, param_name in (("_D", "BaseColor"), ("_N", "Normal"), ("_ORM", "ORM"), ("_M", "OpacityMask")):
                    matched = next((tp for tp in tex_assets if tp.split("/")[-1].split(".")[0].upper().endswith(suffix)), None)
                    if matched:
                        tex_obj = unreal.EditorAssetLibrary.load_asset(matched)
                        if tex_obj:
                            with contextlib.suppress(Exception):
                                unreal.MaterialEditingLibrary.set_material_instance_texture_parameter_value(mi, param_name, tex_obj)

                unreal.EditorAssetLibrary.save_loaded_asset(mi)
                created_mats.append(asset_path)

            _mark_command(action)
            return {
                "ok": True,
                "output": f"Собрано UE5 MaterialInstance по materials_spec.json: {len(created_mats)} шт.",
                "error": "",
                "data": {"materials": created_mats},
            }

        if action == "export_fbx":
            return _export_fbx_ue5(payload)

        if action == "capture_qa_views":
            return {
                "ok": False,
                "output": "",
                "error": "capture_qa_views требует асинхронного выполнения через Slate post-tick callback (_slate_tick).",
            }

    return {"ok": False, "output": "", "error": f"Неизвестное действие UE5: {action}"}


def _resolve_ue5_export_object(payload: dict):
    asset_path = str(payload.get("assetPath") or payload.get("objectPath") or "").strip()
    if asset_path:
        obj = unreal.EditorAssetLibrary.load_asset(asset_path)
        if obj is not None:
            return obj, asset_path
        raise ValueError(f"Ассет UE5 для export_fbx не найден: {asset_path}")

    with contextlib.suppress(Exception):
        selected_assets = list(unreal.EditorUtilityLibrary.get_selected_assets() or [])
        if selected_assets:
            return selected_assets[0], str(selected_assets[0].get_path_name())

    target_name = str(payload.get("target") or "").strip()
    with contextlib.suppress(Exception):
        actor_subsys = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
        actors = list(actor_subsys.get_all_level_actors() or []) if actor_subsys else []
        if target_name:
            t_low = target_name.lower()
            for actor in actors:
                if actor.get_actor_label().lower() == t_low or actor.get_name().lower() == t_low:
                    for comp_cls in (unreal.SkeletalMeshComponent, unreal.StaticMeshComponent):
                        comp = actor.get_component_by_class(comp_cls)
                        if comp is not None:
                            mesh = getattr(comp, "skeletal_mesh", None) or getattr(comp, "static_mesh", None)
                            if mesh is not None:
                                return mesh, str(mesh.get_path_name())
                    return actor.get_world(), str(actor.get_world().get_path_name())
        sel_actors = list(actor_subsys.get_selected_level_actors() or []) if actor_subsys else []
        if sel_actors:
            actor = sel_actors[0]
            for comp_cls in (unreal.SkeletalMeshComponent, unreal.StaticMeshComponent):
                comp = actor.get_component_by_class(comp_cls)
                if comp is not None:
                    mesh = getattr(comp, "skeletal_mesh", None) or getattr(comp, "static_mesh", None)
                    if mesh is not None:
                        return mesh, str(mesh.get_path_name())

    with contextlib.suppress(Exception):
        ue_subsys = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
        world = ue_subsys.get_editor_world() if ue_subsys else None
        if world is not None:
            return world, str(world.get_path_name())
    with contextlib.suppress(Exception):
        world = unreal.EditorLevelLibrary.get_editor_world()
        if world is not None:
            return world, str(world.get_path_name())

    raise ValueError("Не найден ассет или уровень UE5 для export_fbx (укажите assetPath или выделите ассет в Content Browser).")


def _export_fbx_ue5(payload: dict) -> dict:
    raw_path = str(payload.get("path") or payload.get("exportPath") or "").strip()
    if not raw_path:
        return {"ok": False, "output": "", "error": "Для export_fbx требуется параметр path."}

    out_path = os.path.abspath(raw_path).replace("\\", "/")
    os.makedirs(os.path.dirname(out_path), exist_ok=True)

    try:
        export_obj, resolved_path = _resolve_ue5_export_object(payload)
    except Exception as exc:
        return {"ok": False, "output": "", "error": str(exc)}

    opts = unreal.FbxExportOption()
    with contextlib.suppress(Exception):
        opts.ascii = bool(payload.get("ascii", False))
    with contextlib.suppress(Exception):
        opts.fbx_export_compatibility = unreal.FbxExportCompatibility.FBX_2014
    with contextlib.suppress(Exception):
        opts.export_morph_targets = bool(payload.get("exportMorphs", True))
    with contextlib.suppress(Exception):
        opts.vertex_color = True
    with contextlib.suppress(Exception):
        opts.collision = False
    with contextlib.suppress(Exception):
        opts.level_of_detail = bool(payload.get("exportLod", False))
    with contextlib.suppress(Exception):
        opts.export_preview_mesh = False
    with contextlib.suppress(Exception):
        opts.map_skeletal_motion_to_root = bool(payload.get("mapMotionToRoot", False))

    task = unreal.AssetExportTask()
    task.object = export_obj
    with contextlib.suppress(Exception):
        task.exporter = unreal.ExporterFBX()
    task.filename = out_path
    task.selected = bool(payload.get("selectedOnly", False))
    task.replace_identical = True
    task.prompt = False
    task.automated = True
    task.options = opts

    exported_ok = bool(unreal.Exporter.run_asset_export_task(task))
    if not exported_ok or not os.path.exists(out_path):
        return {"ok": False, "output": "", "error": f"Unreal ExporterFBX не смог экспортировать '{resolved_path}' в '{out_path}'."}

    _mark_command("export_fbx")
    return {
        "ok": True,
        "output": f"FBX экспортирован из UE5 ({resolved_path}) -> {out_path}",
        "error": "",
        "data": {
            "exportedPath": out_path,
            "assetPath": resolved_path,
            "fbxFormat": "FBX 2014 ASCII" if getattr(opts, "ascii", False) else "FBX 2014 Binary",
            "coordinateSystem": {
                "upAxis": "+Z",
                "forwardAxis": "+X",
                "unitScaleCm": 1.0,
            },
        },
    }


def _get_level_viewport_camera_state() -> tuple:
    with contextlib.suppress(Exception):
        ue_subsys = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
        if ue_subsys is not None:
            return ue_subsys.get_level_viewport_camera_info()
    with contextlib.suppress(Exception):
        return unreal.EditorLevelLibrary.get_level_viewport_camera_info()
    return (unreal.Vector(0.0, 0.0, 90.0), unreal.Rotator(0.0, 0.0, 0.0))


def _set_level_viewport_camera_state(loc, rot) -> None:
    with contextlib.suppress(Exception):
        ue_subsys = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
        if ue_subsys is not None:
            ue_subsys.set_level_viewport_camera_info(loc, rot)
            return
    with contextlib.suppress(Exception):
        unreal.EditorLevelLibrary.set_level_viewport_camera_info(loc, rot)


def _compute_ue5_qa_bounds(target_name: str | None) -> tuple[tuple[float, float, float], float]:
    actors = []
    with contextlib.suppress(Exception):
        actor_subsys = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
        if actor_subsys is not None:
            all_actors = list(actor_subsys.get_all_level_actors() or [])
            if target_name:
                t_low = str(target_name).strip().lower()
                actors = [a for a in all_actors if a.get_actor_label().lower() == t_low or a.get_name().lower() == t_low]
            if not actors:
                actors = list(actor_subsys.get_selected_level_actors() or [])
            if not actors:
                actors = all_actors

    xs: list[float] = []
    ys: list[float] = []
    zs: list[float] = []
    for actor in actors[:80]:
        with contextlib.suppress(Exception):
            cls_name = actor.get_class().get_name()
            if cls_name in ("SkyAtmosphere", "DirectionalLight", "SkyLight", "ExponentialHeightFog", "PostProcessVolume", "LightmassImportanceVolume"):
                continue
            origin, extent = actor.get_actor_bounds(False)
            ex, ey, ez = float(extent.x), float(extent.y), float(extent.z)
            if ex <= 0.1 and ey <= 0.1 and ez <= 0.1:
                continue
            if ex > 10000.0 or ey > 10000.0 or ez > 10000.0:
                continue
            ox, oy, oz = float(origin.x), float(origin.y), float(origin.z)
            xs.extend((ox - ex, ox + ex))
            ys.extend((oy - ey, oy + ey))
            zs.extend((oz - ez, oz + ez))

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
        radius = max(25.0, 0.5 * math.sqrt(dx * dx + dy * dy + dz * dz))
        return center, radius

    return (0.0, 0.0, 90.0), 95.0


def _finish_qa_capture_job(ok: bool, result: dict) -> None:
    global _qa_capture_job
    job = _qa_capture_job
    if job is None:
        return
    try:
        saved_loc = job.get("saved_loc")
        saved_rot = job.get("saved_rot")
        if unreal is not None and saved_loc is not None and saved_rot is not None:
            _set_level_viewport_camera_state(saved_loc, saved_rot)
    finally:
        if ok:
            _mark_command("capture_qa_views")
        job["result_holder"]["data"] = result
        job["done_event"].set()
        _qa_capture_job = None


def _begin_qa_capture_job(payload: dict, done_event: threading.Event, result_holder: dict) -> None:
    global _qa_capture_job
    if unreal is None:
        result_holder["data"] = {"ok": False, "output": "", "error": "Модуль unreal недоступен."}
        done_event.set()
        return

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

    center, radius = _compute_ue5_qa_bounds(payload.get("target"))
    dist = max(radius * 2.45, 110.0)
    # UE5: +Z up, +X forward, +Y right (см)
    view_offsets = {
        "front": (dist, 0.0, 0.0),
        "side_r": (0.0, dist, 0.0),
        "back": (-dist, 0.0, 0.0),
        "top_3q": (dist * 0.65, dist * 0.65, dist * 0.55),
    }

    plan = []
    for raw_v in req_views:
        v_key = str(raw_v).strip().lower()
        off = view_offsets.get(v_key)
        if off is not None:
            out_path = os.path.join(output_dir, f"{prefix}_{v_key}.png").replace("\\", "/")
            plan.append((v_key, off, out_path))

    if not plan:
        result_holder["data"] = {"ok": False, "output": "", "error": "Не задано ни одного допустимого QA-ракурса для UE5."}
        done_event.set()
        return

    saved_loc, saved_rot = _get_level_viewport_camera_state()
    _qa_capture_job = {
        "done_event": done_event,
        "result_holder": result_holder,
        "output_dir": output_dir.replace("\\", "/"),
        "width": width,
        "height": height,
        "center": center,
        "plan": plan,
        "index": 0,
        "phase": "move",
        "wait_ticks": 0,
        "saved_loc": saved_loc,
        "saved_rot": saved_rot,
        "rendered_views": [],
        "image_paths": [],
    }


def _step_qa_capture_job() -> None:
    job = _qa_capture_job
    if job is None:
        return
    try:
        idx = int(job["index"])
        plan = job["plan"]
        if idx >= len(plan):
            _finish_qa_capture_job(
                True,
                {
                    "ok": True,
                    "output": f"Снято {len(job['rendered_views'])} QA-ракурсов UE5 в {job['output_dir']}.",
                    "error": "",
                    "data": {
                        "outputDir": job["output_dir"],
                        "views": job["rendered_views"],
                        "imagePaths": job["image_paths"],
                        "resolution": [job["width"], job["height"]],
                        "coordinateSystem": {
                            "upAxis": "+Z",
                            "forwardAxis": "+X",
                            "unitScaleCm": 1.0,
                        },
                    },
                },
            )
            return

        v_key, off, out_path = plan[idx]
        phase = job["phase"]

        if phase == "move":
            cx, cy, cz = job["center"]
            cam_loc = unreal.Vector(cx + off[0], cy + off[1], cz + off[2])
            target_loc = unreal.Vector(cx, cy, cz)
            cam_rot = unreal.MathLibrary.find_look_at_rotation(cam_loc, target_loc)
            _set_level_viewport_camera_state(cam_loc, cam_rot)
            with contextlib.suppress(Exception):
                unreal.LevelEditorSubsystem().editor_invalidate_viewports()
            job["phase"] = "settle"
            job["wait_ticks"] = 2
            return

        if phase == "settle":
            job["wait_ticks"] -= 1
            if job["wait_ticks"] > 0:
                return
            with contextlib.suppress(Exception):
                if os.path.exists(out_path):
                    os.remove(out_path)
            took_shot = False
            with contextlib.suppress(Exception):
                unreal.AutomationLibrary.take_high_res_screenshot(job["width"], job["height"], out_path)
                took_shot = True
            if not took_shot:
                with contextlib.suppress(Exception):
                    unreal.EditorLevelLibrary.editor_screenshot(out_path)
                    took_shot = True
            if not took_shot:
                raise RuntimeError("В UE5 недоступны AutomationLibrary.take_high_res_screenshot и EditorLevelLibrary.editor_screenshot.")
            job["phase"] = "flush"
            job["wait_ticks"] = 0
            return

        if phase == "flush":
            job["wait_ticks"] += 1
            if not os.path.exists(out_path) and job["wait_ticks"] < 20:
                return
            job["rendered_views"].append({"view": v_key, "path": out_path})
            job["image_paths"].append(out_path)
            job["index"] = idx + 1
            job["phase"] = "move"
    except Exception as exc:
        _finish_qa_capture_job(False, {"ok": False, "output": "", "error": f"Ошибка capture_qa_views UE5: {exc}"})


def _execute_in_main_thread(payload: dict) -> dict:
    cmd = str(payload.get("cmd", "ping")).strip().lower()
    if cmd == "ping":
        ver = "UE5"
        if unreal is not None:
            with contextlib.suppress(Exception):
                ver = str(unreal.SystemLibrary.get_engine_version())
        return {
            "ok": True,
            "app": "UnrealEngine5",
            "version": ver,
            "output": f"Unreal Engine ({ver}) Live Bridge активен на :{DEFAULT_PORT}",
            "error": "",
        }

    if cmd == "inspect_scene":
        return _inspect_scene(payload)

    if cmd == "action":
        return _run_structured_action(payload)

    if cmd != "exec":
        return {"ok": False, "output": "", "error": f"Неизвестная команда UE5: {cmd}"}

    code = str(payload.get("code", ""))
    if not code.strip():
        return {"ok": False, "output": "", "error": "Пустой Python-код для UE5."}
    if unreal is None:
        return {"ok": False, "output": "", "error": "Модуль unreal недоступен."}

    stdout_buf = io.StringIO()
    stderr_buf = io.StringIO()
    exec_globals = {
        "__builtins__": __builtins__,
        "unreal": unreal,
    }

    ok = True
    error_text = ""
    try:
        with unreal.ScopedEditorTransaction("Universal3DHub UE5 AI Command"):
            with contextlib.redirect_stdout(stdout_buf), contextlib.redirect_stderr(stderr_buf):
                exec(compile(code, "<universal3d_hub_ue5_ai>", "exec"), exec_globals)
    except Exception:
        ok = False
        error_text = traceback.format_exc()

    _mark_command("exec OK" if ok else "Ошибка exec")
    err_combined = stderr_buf.getvalue()
    if error_text:
        err_combined = f"{err_combined}\n{error_text}".strip()

    return {
        "ok": ok,
        "output": stdout_buf.getvalue().strip() or ("Скрипт UE5 выполнен успешно." if ok else ""),
        "error": err_combined,
    }


def _slate_tick(_delta_seconds: float) -> None:
    if not _running:
        return
    if _qa_capture_job is not None:
        _step_qa_capture_job()
        return
    while not _cmd_queue.empty():
        payload, done_event, result_holder = _cmd_queue.get_nowait()
        cmd = str(payload.get("cmd", "ping")).strip().lower()
        action = str(payload.get("action", "")).strip().lower()
        if cmd == "action" and action == "capture_qa_views":
            _begin_qa_capture_job(payload, done_event, result_holder)
            return
        try:
            result_holder["data"] = _execute_in_main_thread(payload)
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
            resp = {"ok": False, "output": "", "error": "Таймаут выполнения команды в главном потоке UE5."}
        else:
            resp = result_holder.get("data", {"ok": False, "output": "", "error": "Нет ответа от UE5."})

        conn.sendall((json.dumps(resp, ensure_ascii=False) + "\n").encode("utf-8"))
    except Exception as exc:
        with contextlib.suppress(Exception):
            conn.sendall((json.dumps({"ok": False, "output": "", "error": str(exc)}, ensure_ascii=False) + "\n").encode("utf-8"))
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

        while _running:
            try:
                conn, _ = srv.accept()
                threading.Thread(target=_handle_client, args=(conn,), daemon=True).start()
            except socket.timeout:
                continue
            except OSError:
                break
    except Exception as exc:
        print(f"[ue5_live_bridge] Ошибка сокета: {exc}", flush=True)
    finally:
        if _server_socket is not None:
            with contextlib.suppress(Exception):
                _server_socket.close()
            _server_socket = None


def stop_ue5_bridge() -> None:
    global _running, _tick_handle, _server_socket
    _running = False
    if _qa_capture_job is not None:
        with contextlib.suppress(Exception):
            _finish_qa_capture_job(False, {"ok": False, "output": "", "error": "Мост UE5 остановлен во время capture_qa_views."})
    if _server_socket is not None:
        with contextlib.suppress(Exception):
            _server_socket.close()
        _server_socket = None
    if unreal is not None and _tick_handle is not None:
        with contextlib.suppress(Exception):
            unreal.unregister_slate_post_tick_callback(_tick_handle)
        _tick_handle = None
    print("[ue5_live_bridge] Live Bridge остановлен.", flush=True)


def start_ue5_bridge(port: int = DEFAULT_PORT) -> None:
    global _running, _server_thread, _tick_handle
    stop_ue5_bridge()
    _state["port"] = port
    _running = True

    if unreal is not None:
        _tick_handle = unreal.register_slate_post_tick_callback(_slate_tick)

    _server_thread = threading.Thread(target=_server_loop, args=(port,), daemon=True)
    _server_thread.start()
    print(f"[ue5_live_bridge] Live Bridge активен на {HOST}:{port} (с поддержкой Undo).", flush=True)


if __name__ == "__main__":
    start_ue5_bridge()
