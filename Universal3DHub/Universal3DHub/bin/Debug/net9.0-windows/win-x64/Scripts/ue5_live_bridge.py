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
import os
import queue
import socket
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


def _run_structured_action(payload: dict) -> dict:
    if unreal is None:
        return {"ok": False, "output": "", "error": "Модуль unreal недоступен."}

    action = str(payload.get("action", "")).strip().lower()
    if not action:
        return {"ok": False, "output": "", "error": "Не указано поле action."}

    with unreal.ScopedEditorTransaction(f"Universal3DHub: {action}"):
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

    return {"ok": False, "output": "", "error": f"Неизвестное действие UE5: {action}"}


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
    while not _cmd_queue.empty():
        payload, done_event, result_holder = _cmd_queue.get_nowait()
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
