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
    "version": (1, 2, 0),
    "blender": (4, 2, 0),
    "location": "View3D > Sidebar (N) > 3D Hub",
    "description": "Живой мост TCP для агента Blender из Universal 3D Hub (inspect_scene, action, exec + Undo)",
    "category": "3D View",
}

import contextlib
import io
import json
import os
import queue
import re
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

_SUFFIX_RE = re.compile(r"\.\d{3,}$")


def _mark_command(label: str) -> None:
    _state["commands_count"] += 1
    _state["last_time"] = time.strftime("%H:%M:%S")
    _state["last_command"] = label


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
            entry["shapeKeysCount"] = len(mesh.shape_keys.key_blocks) if mesh.shape_keys else 0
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
        "objects": objects_info,
    }

    summary = (
        f"Blender {bpy.app.version_string}: объектов={len(scene.objects)} "
        f"(Mesh={mesh_count}, Armature={armature_count}), активный={data['activeObject']}"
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

    if action == "export_modkit_fbx":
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
            bake_anim=bool(payload.get("bakeAnim", True)),
        )
        _mark_command(action)
        return {
            "ok": True,
            "output": f"FBX экспортирован по правилам inZOI ModKit: {fbx_path}",
            "error": "",
            "data": {"exportedPath": fbx_path},
        }

    return {"ok": False, "output": "", "error": f"Неизвестное действие Blender: {action}"}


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
