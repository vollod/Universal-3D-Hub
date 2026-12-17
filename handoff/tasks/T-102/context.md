# Контекст задачи

### `Scripts/max_live_listener.py` (строки 1-50 из 648)

```python
"""
Universal 3D Hub — Live Command Listener for Autodesk 3ds Max 2024+ (Этап 4+)

Запуск в уже открытом 3ds Max:
  Scripting -> Run Script... -> Scripts/max_live_listener.py
  Либо через меню Listener: python.ExecuteFile @"D:\...\Scripts\max_live_listener.py"

Возможности:
  - Слушает TCP JSON-команды на 127.0.0.1:17347.
  - Поддерживает ping, inspect_scene, атомарные action и произвольный exec в главном Qt-потоке.
  - Автоматически оборачивает выполнение в pymxs.undo(True, "Universal3DHub AI").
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
```

### `Scripts/max_live_listener.py` (строки 240-495 из 648)

```python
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
```
