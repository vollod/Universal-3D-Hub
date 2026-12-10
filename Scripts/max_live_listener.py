"""
Universal 3D Hub — Live Command Listener for Autodesk 3ds Max 2024+ (Этап 4)

Запуск в уже открытом 3ds Max:
  Scripting -> Run Script... -> Scripts/max_live_listener.py
  Либо через меню Listener: python.ExecuteFile @"D:\...\Scripts\max_live_listener.py"

Возможности:
  - Слушает TCP JSON-команды на 127.0.0.1:17347.
  - Диспетчеризирует выполнение pymxs-скриптов в главный Qt-поток через QTimer.
  - Автоматически оборачивает выполнение в pymxs.undo(True, "Universal3DHub AI").
"""

import contextlib
import io
import json
import queue
import socket
import threading
import time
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
        # Гарантируем создание шага Undo в стеке 3ds Max перед выполнением скрипта от ИИ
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
