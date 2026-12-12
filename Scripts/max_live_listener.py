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
import os
import queue
import socket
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


def _run_structured_action(payload: dict) -> dict:
    action = str(payload.get("action", "")).strip().lower()
    if not action:
        return {"ok": False, "output": "", "error": "Не указано поле action."}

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

    return {"ok": False, "output": "", "error": f"Неизвестное действие 3ds Max: {action}"}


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
