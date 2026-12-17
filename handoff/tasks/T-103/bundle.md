# Пакет задачи T-103

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-103",
  "turn": "agent",
  "base": "0f1f980",
  "round": 3,
  "bounces": 0,
  "updated": "2026-12-17T12:46:00-08:00",
  "instructions_for_next_agent": [
    "1. Обязательно начинайте сессию с чтения AGENTS.md и handoff/STATE.json.",
    "2. Выполняйте строго 1–2 атомарных шага за раз (максимум 1–2 файла кода за шаг).",
    "3. Соблюдайте ограничения движков: строго ES5 для Scripts/*.dsa (запрещены let, const, =>, шаблонные строки `...`), явный undo во всех 3D-редакторах и корректные координатные оси станций.",
    "4. После завершения шага обновите handoff/STATE.json (переведите status выполненного шага в 'done', установите следующий task, сохраняйте turn = 'agent' или 'gemini'), прогоните 'dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64' и 'dotnet test Universal3DHub/Universal3DHub.sln -c Release' (и pwsh tools/verify.ps1) и сообщите пользователю о готовности к коммиту/проверке на Windows."
  ],
  "steps": [
    {
      "id": "T-101",
      "title": "DAZ Studio: export_fbx и расширенный inspect_scene",
      "status": "done",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5 (без let, const, =>, `...`). Добавить action='export_fbx' через App.getExportMgr() (DzFbxExporter, FBX Binary, без камер/света, с морфами, учёт осей DAZ +Y up, в beginUndo/acceptUndo/cancelUndo) и расширить inspectCurrentScene (inspect_scene) списком ненулевых морфов (nonZeroMorphs) и проверкой свежести daz_heartbeat.txt (heartbeat).",
      "acceptance": "ES5-проверка (нет let/const/=>/`), dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64, dotnet test Universal3DHub/Universal3DHub.sln -c Release, pwsh tools/verify.ps1"
    },
    {
      "id": "T-102",
      "title": "3ds Max: capture_qa_views (4 ракурса PNG)",
      "status": "done",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить action='capture_qa_views' (захват 4 ракурсов вьюпорта front/side_r/back/top_3q в PNG в outputDir с возвратом путей для VLM, учёт +Z up в 3ds Max, pymxs.undo / восстановление камеры и ракурса в try/finally).",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-103",
      "title": "Unreal Engine 5: export_fbx и capture_qa_views",
      "status": "awaiting_windows_verify",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='export_fbx' (unreal.AssetExportTask + unreal.ExporterFBX без диалогов, в ScopedEditorTransaction, координаты +Z up / см) и action='capture_qa_views' (захват 3–4 ракурсов уровня в PNG через Slate post-tick callback с восстановлением положения камеры).",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-104",
      "title": "Unity Editor: capture_qa_views, export_fbx и validate_unity_asset",
      "status": "pending",
      "files": [
        "Scripts/UnityLiveBridge.cs"
      ],
      "requirements": "Без добавления команды exec! Реализовать action='capture_qa_views' (скрытая Camera -> RenderTexture -> PNG в +Y up с DestroyImmediate в finally), action='export_fbx' (через reflection UnityEditor.Formats.Fbx.Exporter с понятным статусом при отсутствии пакета, Undo для сцены) и action='validate_unity_asset' (проверка SkinnedMeshRenderer, Humanoid Avatar, Missing Scripts, розовых/InternalErrorShader материалов).",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release, проверка отсутствия exec в Scripts/UnityLiveBridge.cs"
    },
    {
      "id": "T-105",
      "title": "C# Матрица StationCapabilities и fallback через Blender headless",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Models/StationCapabilities.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Создать StationCapabilities для 6 станций (SupportsExec, SupportsDirectExportFbx, SupportsCaptureQaViews, UpAxis, ForwardAxis, UnitScaleCm) и добавить в LiveBridgeService прозрачный fallback через Blender headless (--background), если станция не поддерживает операцию напрямую.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-106",
      "title": "C# Конвейер prepare_modkit_package и modkit_qa_report.json",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs"
      ],
      "requirements": "Добавить PrepareModKitPackageAsync (prepare_modkit_package) по Docs/modkit_rules.md: проверка/подготовка костей InzoiBase, <=4 веса + Normalize All, root в (0,0,0), UV1, UCX_, проверка/конвертация текстур _D/_N DirectX/_ORM с сохранением modkit_qa_report.json.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-107",
      "title": "C# Интеграция инструментов в AiCopilotViewModel и ContextLoaderService",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs",
        "Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs"
      ],
      "requirements": "Зарегистрировать agent_tool: export_station_fbx, validate_unity_asset, prepare_modkit_package, расширенный capture_qa_views; подмешивать StationCapabilities только активной станции в системный промпт Копилота.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-108",
      "title": "Документация AGENTS.md и актуализация скиллов Docs/skills/*",
      "status": "pending",
      "files": [
        "AGENTS.md",
        "Docs/skills/ue5_rigging_and_materials.md",
        "Docs/skills/unity_humanoid_and_urp.md",
        "Docs/skills/modkit_qa_and_textures.md"
      ],
      "requirements": "Актуализировать таблицы инструментов/возможностей в AGENTS.md и скиллах UE5/Unity/ModKit (без изменения общего числа документов 20 и скиллов 16).",
      "acceptance": "dotnet test -c Release (включая ContextLoader_LoadsAll20KnowledgeDocumentsIncluding16Skills)"
    },
    {
      "id": "T-109",
      "title": "Юнит-тесты StationCapabilities, ModKit QA и ES5-линтер для DAZ",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub.Tests/StationCapabilitiesAndModKitTests.cs",
        "Universal3DHub/Universal3DHub.Tests/DazScriptEs5LinterTests.cs"
      ],
      "requirements": "Добавить тесты на StationCapabilities и fallback, тесты на prepare_modkit_package (коллизии, DirectX-нормали, отчёт) и автоматический тест-линтер синтаксиса ES5 для Scripts/daz_live_exec.dsa (запрет let, const, =>, шаблонных строк `...`).",
      "acceptance": "pwsh tools/verify.ps1 STATUS: PASS (0 warnings, 0 errors, все тесты зелёные)"
    },
    {
      "id": "T-110",
      "title": "DAZ Studio: preflight перед экспортом и detect_generation",
      "status": "pending",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5. Добавить action='preflight_export' (скрытие ресниц/бровей/геошеллов, SubD=0, заморозка dForce в beginUndo/acceptUndo) и action='detect_generation' (определение Genesis 1–9 и коллизий имён узлов).",
      "acceptance": "ES5-проверка, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-111",
      "title": "DAZ Studio: extract_materials_spec (Iray в JSON)",
      "status": "pending",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5. Добавить action='extract_materials_spec' для экспорта поверхностей Iray (Base Color, Roughness, Metallic, Normal, Cutout Opacity и пути карт) в формат materials_spec.json.",
      "acceptance": "ES5-проверка, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-112",
      "title": "Blender: единый пресетный export_fbx под все 6 станций",
      "status": "pending",
      "files": [
        "Scripts/blender_live_addon.py"
      ],
      "requirements": "Добавить action='export_fbx' с параметром targetEngine/preset (modkit, ue5, unity, daz, max), корректными осями, масштабом, armature_nodetype='NULL' для ModKit и undo_push.",
      "acceptance": "python -m py_compile Scripts/blender_live_addon.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-113",
      "title": "Blender: генераторы коллизий UCX и LOD-уровней",
      "status": "pending",
      "files": [
        "Scripts/blender_ops_modeling.py",
        "Scripts/blender_live_addon.py"
      ],
      "requirements": "Добавить actions 'generate_collision_ucx' (упрощённые выпуклые UCX_<Mesh> для UE5/ModKit) и 'generate_lods' (LOD0/LOD1/LOD2 с защитой Shape Keys и undo_push, без use_auto_smooth).",
      "acceptance": "python -m py_compile Scripts/blender_ops_modeling.py Scripts/blender_live_addon.py, dotnet test -c Release"
    },
    {
      "id": "T-114",
      "title": "3ds Max: apply_materials_spec и extract_materials_spec",
      "status": "pending",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить actions 'apply_materials_spec' и 'extract_materials_spec' для PhysicalMaterial (текстуры _D/_N/_ORM, параметры PBR) с pymxs.undo.",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet test -c Release"
    },
    {
      "id": "T-115",
      "title": "3ds Max: validate_scene_qa и модификаторы оптимизации/пивота",
      "status": "pending",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить action='validate_scene_qa' (лимит весов Skin <= 4, UV1, XForm, нормали) и детерминированные actions 'optimize_mesh_prooptimizer' / 'align_pivot_origin' с pymxs.undo.",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet test -c Release"
    },
    {
      "id": "T-116",
      "title": "UE5: import_animation_fbx и авто-флаги текстур/масок",
      "status": "pending",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='import_animation_fbx' на указанный Skeleton и в import_textures_ue5 / apply_materials_spec проставлять sRGB=False, TC_Masks (_ORM), TC_Normalmap (_N), BLEND_Masked в ScopedEditorTransaction.",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet test -c Release"
    },
    {
      "id": "T-117",
      "title": "UE5: validate_ue5_asset и extract_materials_spec",
      "status": "pending",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='validate_ue5_asset' (PhysicsAsset, Lightmap UV1, пустые слоты материалов, перебор слотов) и action='extract_materials_spec' для MaterialInstance.",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet test -c Release"
    },
    {
      "id": "T-118",
      "title": "Unity: Humanoid bone remapping, import_animation_clip, Prefab и волосы/кожа",
      "status": "pending",
      "files": [
        "Scripts/UnityLiveBridge.cs"
      ],
      "requirements": "Без exec! Расширить import_fbx_humanoid маппингом костей из bone_mapping.json в HumanDescription, добавить 'import_animation_clip', 'create_prefab_from_selection' (коллайдер/LODGroup) и профили Alpha Clip/Double-Sided.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release, проверка отсутствия exec"
    },
    {
      "id": "T-119",
      "title": "C# Сквозной конвертер материалов и PBR-карт между 6 станциями",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Services/TexturePipelineService.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Добавить конвертацию OpenGL<->DirectX Y-flip, SpecGloss<->MetalRough и упаковку/распаковку _ORM <-> Unity _MaskMap для кросс-станционного переноса materials_spec.json.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-120",
      "title": "C# Метаданные AssetProvenance и чекпоинты сцен save/restore",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Models/PipelineManifest.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Добавить AssetProvenance (оси, масштаб, формат нормалей, запечённые морфы) и методы SaveSceneCheckpointAsync / RestoreSceneCheckpointAsync перед длинными рецептами.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-121",
      "title": "C# Диспетчер VRAM-бюджета и progress/heartbeat долгих команд",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Services/LocalAiService.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Обеспечить гарантированную выгрузку LLM/VLM перед тяжёлым шагом UE5/DAZ Iray при включенном профиле 8-12 ГБ VRAM и отслеживание progress/heartbeat без ложных таймаутов.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-122",
      "title": "inZOI ModKit: сверка A-позы/роста Zoi, дескрипторы и обратный разбор",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs",
        "Scripts/blender_worker.py"
      ],
      "requirements": "Добавить проверку роста Zoi (165-175 см), углов A-позы и смещения каблука, генерацию метаданных мода и обратный перенос из ModKit FBX + текстур в Blender/DAZ.",
      "acceptance": "python -m py_compile Scripts/blender_worker.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-123",
      "title": "Интеграция Фазы 2 в Копилот и регрессионные тесты",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs",
        "Universal3DHub/Universal3DHub.Tests/CrossStationExtendedTests.cs"
      ],
      "requirements": "Зарегистрировать новые agent_tool Фазы 2 в Копилоте и добавить полный набор юнит-тестов для материалов, чекпоинтов, VRAM-диспетчера, UCX/LOD и ModKit.",
      "acceptance": "pwsh tools/verify.ps1 STATUS: PASS (0 warnings, 0 errors, все тесты зелёные)"
    }
  ],
  "comment": "T-102 verified PASS on Windows (250/250 tests). T-103 implemented in Scripts/ue5_live_bridge.py (AssetExportTask/ExporterFBX in ScopedEditorTransaction + Slate post-tick capture_qa_views with camera restore) with clean patch handoff/tasks/T-103/diff.patch against 0f1f980; awaiting Windows verify.ps1."
}
```


## Задача

# T-103 — Unreal Engine 5: `export_fbx` и `capture_qa_views`

- **Статус:** `awaiting_windows_verify`
- **База:** `0f1f980`
- **Целевой файл:** `Scripts/ue5_live_bridge.py`
- **Патч относительно `0f1f980`:** `handoff/tasks/T-103/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-103/diff.patch`)

## Цель
Добавить в `Scripts/ue5_live_bridge.py`:
1. **`action = "export_fbx"`** внутри `unreal.ScopedEditorTransaction`:
   - `unreal.AssetExportTask` + `unreal.ExporterFBX` + `unreal.FbxExportOption` (Binary `FBX 2014`, без диалогов `prompt=False, automated=True`, поддержка морфов `export_morph_targets`, учёт осей UE5 `+Z up`, `+X forward`, см);
   - разрешение объекта по `assetPath`, выделенным ассетам Content Browser, `target` актору или текущему уровню.
2. **`action = "capture_qa_views"`**:
   - пошаговый неблокирующий захват 3–4 ракурсов уровня (`front`, `side_r`, `back`, `top_3q`) в PNG в `outputDir` через зарегистрированный Slate post-tick callback (`_slate_tick` -> `_step_qa_capture_job`);
   - расчёт `center` и `radius` уровня/цели (`get_actor_bounds`), наведение камеры через `MathLibrary.find_look_at_rotation`, сохранение PNG (`AutomationLibrary.take_high_res_screenshot` / fallback `EditorLevelLibrary.editor_screenshot`);
   - гарантированное восстановление исходного положения и вращения камеры вьюпорта (`saved_loc`, `saved_rot`) при завершении, ошибке или остановке моста.

## Критерии приёмки
1. `python -m py_compile Scripts/ue5_live_bridge.py` завершается без ошибок.
2. `dotnet build Universal3DHub/Universal3DHub.sln -c Release`, `dotnet test Universal3DHub/Universal3DHub.sln -c Release` и `pwsh tools/verify.ps1` завершаются со статусом `STATUS: PASS`.



## Исходники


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



## Контракт ответа (обязателен)

## 5. Формат ответа Gemini

Ровно четыре блока, в таком порядке. Без преамбул и извинений.

````markdown
## ПЛАН
1–5 пунктов: что и зачем.

## ПАТЧ
```diff
--- a/путь/файл.cs
+++ b/путь/файл.cs
@@ ...
```
Новый файл целиком — блоком ```file path=путь/файл.cs

## ПРОВЕРКА
Команды и критерии, по которым видно, что готово.

## РИСКИ
Что может сломаться и куда смотреть глазами.
````

Правила:
- **Один патч — одна задача.** Не «заодно поправил ещё пять файлов».
- **Не выдумывать API.** Ссылаться только на то, что есть в `context.md`.
- **Unified diff обязателен**; при сомнении — полный файл в блоке `file`.
- Если данных не хватает — блок `## ПЛАН` с одним пунктом «нужен файл X» и пустой `## ПАТЧ`.