"""
Universal 3D Hub — Live Command Bridge Addon for Blender 4.2 – 5.x (Этап 4)

Установка:
  Edit -> Preferences -> Add-ons -> Install from Disk -> Scripts/blender_live_addon.py
  Панель управления находится в 3D Viewport -> боковое меню N -> вкладка "3D Hub".

Возможности:
  - Поднимает локальный TCP JSON-сервер на 127.0.0.1:17346.
  - Безопасно выполняет bpy-скрипты от ИИ-копилота в главном потоке через bpy.app.timers.
  - Перед каждым выполнением принудительно создает шаг отката (bpy.ops.ed.undo_push).
"""

bl_info = {
    "name": "Universal 3D Hub Live Bridge",
    "author": "Universal 3D Hub",
    "version": (1, 0, 0),
    "blender": (4, 2, 0),
    "location": "View3D > Sidebar (N) > 3D Hub",
    "description": "Живой мост TCP для выполнения AI-скриптов из Universal 3D Hub с поддержкой Undo",
    "category": "3D View",
}

import contextlib
import io
import json
import queue
import socket
import threading
import time
import traceback

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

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

    if cmd != "exec":
        return {"ok": False, "output": "", "error": f"Неизвестная команда: {cmd}"}

    code = str(payload.get("code", ""))
    if not code.strip():
        return {"ok": False, "output": "", "error": "Пустой код скрипта."}

    # Обязательный шаг Undo перед запуском AI-скрипта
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

    _state["commands_count"] += 1
    _state["last_time"] = time.strftime("%H:%M:%S")
    _state["last_command"] = "OK" if ok else "Ошибка выполнения"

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
