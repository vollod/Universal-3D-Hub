# Контекст задачи

### `Scripts/ue5_live_bridge.py` (строки 1-50 из 908)

```python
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

```

### `Scripts/ue5_live_bridge.py` (строки 365-800 из 908)

```python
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
```
