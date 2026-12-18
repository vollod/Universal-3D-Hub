# Пакет задачи T-116

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-116",
  "turn": "agent",
  "base": "a1c29a5",
  "round": 16,
  "bounces": 0,
  "updated": "2026-12-18T03:19:00-08:00",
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
      "status": "done",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='export_fbx' (unreal.AssetExportTask + unreal.ExporterFBX без диалогов, в ScopedEditorTransaction, координаты +Z up / см) и action='capture_qa_views' (захват 3–4 ракурсов уровня в PNG через Slate post-tick callback с восстановлением положения камеры).",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-104",
      "title": "Unity Editor: capture_qa_views, export_fbx и validate_unity_asset",
      "status": "done",
      "files": [
        "Scripts/UnityLiveBridge.cs"
      ],
      "requirements": "Без добавления команды exec! Реализовать action='capture_qa_views' (скрытая Camera -> RenderTexture -> PNG в +Y up с DestroyImmediate в finally), action='export_fbx' (через reflection UnityEditor.Formats.Fbx.Exporter с понятным статусом при отсутствии пакета, Undo для сцены) и action='validate_unity_asset' (проверка SkinnedMeshRenderer, Humanoid Avatar, Missing Scripts, розовых/InternalErrorShader материалов).",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release, проверка отсутствия exec в Scripts/UnityLiveBridge.cs"
    },
    {
      "id": "T-105",
      "title": "C# Матрица StationCapabilities и fallback через Blender headless",
      "status": "done",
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
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs"
      ],
      "requirements": "Добавить PrepareModKitPackageAsync (prepare_modkit_package) по Docs/modkit_rules.md: проверка/подготовка костей InzoiBase, <=4 веса + Normalize All, root в (0,0,0), UV1, UCX_, проверка/конвертация текстур _D/_N DirectX/_ORM с сохранением modkit_qa_report.json.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-107",
      "title": "C# Интеграция инструментов в AiCopilotViewModel и ContextLoaderService",
      "status": "done",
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
      "status": "done",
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
      "status": "done",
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
      "status": "done",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5. Добавить action='preflight_export' (скрытие ресниц/бровей/геошеллов, SubD=0, заморозка dForce в beginUndo/acceptUndo) и action='detect_generation' (определение Genesis 1–9 и коллизий имён узлов).",
      "acceptance": "ES5-проверка, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-111",
      "title": "DAZ Studio: extract_materials_spec (Iray в JSON)",
      "status": "done",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5. Добавить action='extract_materials_spec' для экспорта поверхностей Iray (Base Color, Roughness, Metallic, Normal, Cutout Opacity и пути карт) в формат materials_spec.json.",
      "acceptance": "ES5-проверка, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-112",
      "title": "Blender: единый пресетный export_fbx под все 6 станций",
      "status": "done",
      "files": [
        "Scripts/blender_live_addon.py"
      ],
      "requirements": "Добавить action='export_fbx' с параметром targetEngine/preset (modkit, ue5, unity, daz, max), корректными осями, масштабом, armature_nodetype='NULL' для ModKit и undo_push.",
      "acceptance": "python -m py_compile Scripts/blender_live_addon.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-113",
      "title": "Blender: генераторы коллизий UCX и LOD-уровней",
      "status": "done",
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
      "status": "done",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить actions 'apply_materials_spec' и 'extract_materials_spec' для PhysicalMaterial (текстуры _D/_N/_ORM, параметры PBR) с pymxs.undo.",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet test -c Release"
    },
    {
      "id": "T-115",
      "title": "3ds Max: validate_scene_qa и модификаторы оптимизации/пивота",
      "status": "done",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить action='validate_scene_qa' (лимит весов Skin <= 4, UV1, XForm, нормали) и детерминированные actions 'optimize_mesh_prooptimizer' / 'align_pivot_origin' с pymxs.undo.",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet test -c Release"
    },
    {
      "id": "T-116",
      "title": "UE5: import_animation_fbx и авто-флаги текстур/масок",
      "status": "awaiting_windows_verify",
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
  "comment": "T-115 verified PASS on Windows (264/264 tests, 0 warnings, 0 errors, STATUS: PASS). T-116 implemented in Scripts/ue5_live_bridge.py inside ScopedEditorTransaction: added action='import_animation_fbx' on target Skeleton (FBXIT_ANIMATION, FbxAnimSequenceImportData, sample rate / frame range, optional applyToTarget) and unified auto-flags sRGB=False, TC_Normalmap (_N), TC_Masks (_ORM/_M/masks), BLEND_Masked (+ TwoSided/clip) across import_textures_ue5, create_material_instance, and apply_materials_spec; patch handoff/tasks/T-116/diff.patch relative to main (a1c29a5) awaiting Windows verify.ps1."
}
```


## Задача

# Задача T-116: UE5 — `import_animation_fbx` и авто-флаги текстур/масок (`sRGB=False`, `TC_Masks`, `TC_Normalmap`, `BLEND_Masked`)

## Контекст
Предыдущий шаг `T-115` закрыт на Windows (`verify.ps1 STATUS: PASS`, `264/264` тестов, 0 предупреждений).
В `Scripts/ue5_live_bridge.py` реализуется импорт анимационных FBX-клипов на целевой `Skeleton` и единая автоконфигурация PBR-текстур/масок и режима `BLEND_Masked` внутри `unreal.ScopedEditorTransaction`.

## Что сделано
- В `Scripts/ue5_live_bridge.py` (внутри `unreal.ScopedEditorTransaction`):
  - **`import_animation_fbx`** (синоним `import_anim_fbx`):
    - Разрешение целевого `Skeleton` по `skeletonPath`/`skeleton` (принимает как `Skeleton`, так и `SkeletalMesh`), по `target` актору на уровне или по выделению в Content Browser (`_resolve_ue5_skeleton`).
    - Импорт `AnimSequence` через `unreal.AssetImportTask` + `unreal.FbxImportUI` (`FBXIT_ANIMATION`, `import_mesh=False`, `import_animations=True`, `anim_sequence_import_data` с настройкой `import_bone_tracks`, `import_custom_attribute`/`importMorphs`, `animation_length` `exported_time`/`animated_time`/`set_range`, `custom_sample_rate` при заданном `fps`, `convert_scene`).
    - Опциональный `applyToTarget=True` для мгновенного предпросмотра клипа на `SkeletalMeshComponent` в режиме `ANIMATION_SINGLE_NODE`.
  - **Авто-флаги текстур (`_classify_ue5_texture_role`, `_apply_ue5_texture_flags`)**:
    - Расширена и унифицирована настройка `Texture2D` в `import_textures_ue5`, `create_material_instance` и `apply_materials_spec`:
      - карты нормалей (`_N`, `_NORM`, `_NRM`, `_NORMAL`, `_DX`) -> `sRGB = False`, `TextureCompressionSettings.TC_NORMALMAP` (плюс опциональный `flipNormalGreen`);
      - упакованные и масочные карты (`_ORM`, `_ARM`, `_MRA`, `_M`, `_MASK`, `_OPACITY`, `_ALPHA`, `_ROUGHNESS`, `_METALLIC`, `_AO`) -> `sRGB = False`, `TextureCompressionSettings.TC_MASKS`;
      - поддержка передачи явного списка файлов `textures`/`files` в `import_textures_ue5` наряду с `texturesDir`.
  - **Авто-режим `BLEND_Masked` (`_should_use_masked_blend`, `_apply_ue5_blend_masked`)**:
    - В `apply_materials_spec` и `create_material_instance` для материалов с `blendMode="masked"`/`alpha_clip`, `cutoutOpacity < 1`, картой прозрачности (`OpacityMask` / `_M` / `_MASK` / `_OPACITY` / `_ALPHA`) или характерными слотами (`hair`, `lash`, `brow`, `lace`, `foliage`, `veil`, `cutout`) выставляются `base_property_overrides` (`override_blend_mode=True`, `blend_mode=BLEND_MASKED`, `two_sided`, `opacity_mask_clip_value`).

## Критерий приёмки
- `python -m py_compile Scripts/ue5_live_bridge.py` без ошибок.
- Чистое наложение патча `handoff/tasks/T-116/diff.patch` поверх `main` (`a1c29a5`, `git apply --check --ignore-whitespace`).
- `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1` → `STATUS: PASS`.



## Исходники


### `Scripts/ue5_live_bridge.py` (1698 строк)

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
  - Поддерживает: ping, inspect_scene (акторы уровня, Content Browser, SkeletalMesh, плагины), action (импорт/экспорт FBX и анимаций, авто-флаги текстур sRGB/TC_Masks/TC_Normalmap, MaterialInstance с BLEND_Masked, capture_qa_views), exec.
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

        if action in ("import_animation_fbx", "import_anim_fbx"):
            return _import_animation_fbx_ue5(payload)

        if action == "import_textures_ue5":
            tex_dir = str(payload.get("texturesDir", "")).strip()
            explicit_files = payload.get("textures") or payload.get("files") or []
            dest_path = str(payload.get("destinationPath", "/Game/Imported/Textures")).strip() or "/Game/Imported/Textures"
            auto_flags = bool(payload.get("autoFlags", True))
            flip_normal_green = bool(payload.get("flipNormalGreen", False))

            source_paths: list[str] = []
            if isinstance(explicit_files, list) and explicit_files:
                for fp in explicit_files:
                    s_fp = str(fp or "").strip()
                    if s_fp and os.path.isfile(s_fp):
                        source_paths.append(s_fp)
            elif tex_dir and os.path.isdir(tex_dir):
                for fname in sorted(os.listdir(tex_dir)):
                    if fname.lower().endswith((".png", ".tga", ".jpg", ".jpeg", ".exr")):
                        source_paths.append(os.path.join(tex_dir, fname))
            else:
                return {"ok": False, "output": "", "error": f"Папка текстур не найдена: {tex_dir}"}

            if not source_paths:
                return {"ok": False, "output": "", "error": "Подходящие текстуры не найдены."}

            tasks = []
            for src_fp in source_paths:
                t = unreal.AssetImportTask()
                t.filename = os.path.abspath(src_fp).replace("\\", "/")
                t.destination_path = dest_path
                t.replace_existing = True
                t.automated = True
                t.save = True
                tasks.append(t)

            unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks(tasks)
            imported = []
            configured_textures = []
            for t in tasks:
                for p in getattr(t, "imported_object_paths", []) or []:
                    tex = unreal.EditorAssetLibrary.load_asset(p)
                    if tex and isinstance(tex, unreal.Texture2D) and auto_flags:
                        flag_info = _apply_ue5_texture_flags(tex, flip_normal_green=flip_normal_green)
                        unreal.EditorAssetLibrary.save_loaded_asset(tex)
                        configured_textures.append({"path": p, **flag_info})
                    imported.append(p)

            _mark_command(action)
            return {
                "ok": True,
                "output": f"Импортировано текстур UE5: {len(imported)} в {dest_path} (авто-флаги={len(configured_textures)}).",
                "error": "",
                "data": {
                    "importedTextures": imported,
                    "configuredTextures": configured_textures,
                },
            }

        if action == "create_material_instance":
            mi_name = str(payload.get("name", "MI_Hub_Asset")).strip()
            dest_path = str(payload.get("destinationPath", "/Game/Imported/Materials")).strip()
            parent_path = str(payload.get("parentMaterial", "")).strip()
            tex_params = payload.get("textures") or {}
            auto_flags = bool(payload.get("autoFlags", True))
            flip_normal_green = bool(payload.get("flipNormalGreen", False))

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

            has_opacity_tex = False
            if isinstance(tex_params, dict):
                for param_name, tex_asset_path in tex_params.items():
                    tex = unreal.EditorAssetLibrary.load_asset(str(tex_asset_path))
                    if tex:
                        p_low = str(param_name).lower()
                        if any(tok in p_low for tok in ("opacity", "mask", "alpha")):
                            has_opacity_tex = True
                        if auto_flags and isinstance(tex, unreal.Texture2D):
                            role_hint = (
                                "normal" if "norm" in p_low
                                else ("orm" if any(tok in p_low for tok in ("orm", "mask", "opacity", "alpha", "rough", "metal", "ao")) else "")
                            )
                            _apply_ue5_texture_flags(tex, role_hint=role_hint, flip_normal_green=flip_normal_green)
                            unreal.EditorAssetLibrary.save_loaded_asset(tex)
                        unreal.MaterialEditingLibrary.set_material_instance_texture_parameter_value(
                            mi, str(param_name), tex
                        )

            blend_applied = None
            if _should_use_masked_blend(payload, mi_name, tex_params if isinstance(tex_params, dict) else {}, has_opacity_tex):
                two_sided = bool(payload.get("twoSided", payload.get("doubleSided", True)))
                clip_val = _ue_safe_float(payload.get("opacityMaskClipValue", payload.get("alphaCutoff", 0.333)), 0.333)
                if _apply_ue5_blend_masked(mi, two_sided=two_sided, clip_value=clip_val):
                    blend_applied = "BLEND_Masked"

            with contextlib.suppress(Exception):
                unreal.MaterialEditingLibrary.update_material_instance(mi)
            unreal.EditorAssetLibrary.save_loaded_asset(mi)
            _mark_command(action)
            return {
                "ok": True,
                "output": f"MaterialInstance настроен и сохранен: {asset_path}" + (f" ({blend_applied})" if blend_applied else ""),
                "error": "",
                "data": {"materialInstancePath": asset_path, "blendMode": blend_applied},
            }

        if action == "apply_materials_spec":
            spec_path = str(payload.get("specPath", "")).strip()
            dest_path = str(payload.get("destinationPath", "/Game/Imported/Materials")).strip()
            textures_dest = str(payload.get("texturesDestination", "/Game/Imported/Textures")).strip()
            parent_path = str(payload.get("parentMaterial", "")).strip()
            auto_flags = bool(payload.get("autoFlags", True))
            flip_normal_green = bool(payload.get("flipNormalGreen", False))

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
            masked_mats: list[str] = []
            configured_textures: list[dict] = []
            configured_paths_seen: set[str] = set()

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

                mat_parent = str(m.get("parentMaterial") or parent_path).strip()
                if mat_parent:
                    parent_mat = unreal.EditorAssetLibrary.load_asset(mat_parent)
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

                m_tex_map = m.get("textures") if isinstance(m.get("textures"), dict) else {}
                mat_stem = mi_name.replace("MI_", "").replace("M_", "").lower()
                has_opacity_tex = False

                slot_defs = (
                    (("baseColor", "albedo", "diffuse"), ("_D", "_ALBEDO", "_BASECOLOR"), "BaseColor", "albedo"),
                    (("normal", "normalMap"), ("_N", "_NORM", "_NORMAL"), "Normal", "normal"),
                    (("orm", "arm", "roughness", "metallic", "ao"), ("_ORM", "_ARM", "_MRA"), "ORM", "orm"),
                    (("opacityMask", "opacity", "mask", "alpha", "cutout"), ("_M", "_MASK", "_OPACITY", "_ALPHA"), "OpacityMask", "orm"),
                )

                for spec_keys, suffixes, param_name, role_hint in slot_defs:
                    matched = None
                    for sk in spec_keys:
                        val = m_tex_map.get(sk)
                        if val and str(val).startswith("/Game"):
                            matched = str(val)
                            break
                    if matched is None:
                        matched = _match_ue5_texture_asset(tex_assets, mat_stem, suffixes)
                    if matched:
                        tex_obj = unreal.EditorAssetLibrary.load_asset(matched)
                        if tex_obj:
                            if param_name == "OpacityMask":
                                has_opacity_tex = True
                            if auto_flags and isinstance(tex_obj, unreal.Texture2D):
                                flag_info = _apply_ue5_texture_flags(tex_obj, role_hint=role_hint, flip_normal_green=flip_normal_green)
                                unreal.EditorAssetLibrary.save_loaded_asset(tex_obj)
                                if matched not in configured_paths_seen:
                                    configured_paths_seen.add(matched)
                                    configured_textures.append({"path": matched, **flag_info})
                            with contextlib.suppress(Exception):
                                unreal.MaterialEditingLibrary.set_material_instance_texture_parameter_value(mi, param_name, tex_obj)

                if _should_use_masked_blend(m, mi_name, m_tex_map, has_opacity_tex):
                    two_sided = bool(m.get("twoSided", m.get("doubleSided", True)))
                    clip_val = _ue_safe_float(m.get("opacityMaskClipValue", m.get("alphaCutoff", m.get("cutoutOpacity", 0.333))), 0.333)
                    clip_val = max(0.01, min(0.99, clip_val))
                    if _apply_ue5_blend_masked(mi, two_sided=two_sided, clip_value=clip_val):
                        masked_mats.append(asset_path)
                    with contextlib.suppress(Exception):
                        unreal.MaterialEditingLibrary.set_material_instance_scalar_parameter_value(mi, "OpacityMaskClipValue", clip_val)
                        if has_opacity_tex:
                            unreal.MaterialEditingLibrary.set_material_instance_scalar_parameter_value(mi, "UseOpacityMask", 1.0)

                with contextlib.suppress(Exception):
                    unreal.MaterialEditingLibrary.update_material_instance(mi)
                unreal.EditorAssetLibrary.save_loaded_asset(mi)
                created_mats.append(asset_path)

            _mark_command(action)
            return {
                "ok": True,
                "output": f"Собрано UE5 MaterialInstance по materials_spec.json: {len(created_mats)} шт. (BLEND_Masked={len(masked_mats)}, авто-флагов текстур={len(configured_textures)}).",
                "error": "",
                "data": {
                    "materials": created_mats,
                    "maskedMaterials": masked_mats,
                    "configuredTextures": configured_textures,
                },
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


def _classify_ue5_texture_role(name_or_path: str) -> str:
    stem = os.path.splitext(str(name_or_path or "").replace("\\", "/").split("/")[-1])[0].upper()
    if any(stem.endswith(s) for s in ("_N", "_NORM", "_NRM", "_NORMAL", "_NORMALMAP", "_DX", "_DDN")):
        return "normal"
    if any(stem.endswith(s) for s in ("_ORM", "_ARM", "_MRA", "_MASK", "_MASKS", "_M", "_OPACITY", "_ALPHA", "_ROUGHNESS", "_ROUGH", "_R", "_METALLIC", "_METAL", "_AO", "_OCCLUSION", "_SPECULAR")):
        return "orm"
    if any(stem.endswith(s) for s in ("_D", "_DIFFUSE", "_ALBEDO", "_BASECOLOR", "_BC", "_COLOR", "_C", "_E", "_EMISSIVE", "_EMISSION")):
        return "albedo"
    return "default"


def _apply_ue5_texture_flags(tex, role_hint: str = "", flip_normal_green: bool = False) -> dict:
    role = role_hint or _classify_ue5_texture_role(tex.get_name() if hasattr(tex, "get_name") else "")
    srgb = True
    compression_label = "TC_Default"
    compression_enum = None

    with contextlib.suppress(Exception):
        tex.modify()

    if role == "normal":
        srgb = False
        compression_label = "TC_Normalmap"
        compression_enum = getattr(unreal.TextureCompressionSettings, "TC_NORMALMAP", None)
        if flip_normal_green:
            with contextlib.suppress(Exception):
                tex.set_editor_property("flip_green_channel", True)
    elif role == "orm":
        srgb = False
        compression_label = "TC_Masks"
        compression_enum = getattr(unreal.TextureCompressionSettings, "TC_MASKS", None)

    if role in ("normal", "orm"):
        with contextlib.suppress(Exception):
            tex.set_editor_property("srgb", False)
        with contextlib.suppress(Exception):
            tex.srgb = False
        if compression_enum is not None:
            with contextlib.suppress(Exception):
                tex.set_editor_property("compression_settings", compression_enum)
            with contextlib.suppress(Exception):
                tex.compression_settings = compression_enum

    return {
        "role": role,
        "srgb": srgb,
        "compressionSettings": compression_label,
    }


def _match_ue5_texture_asset(tex_assets: list[str], mat_stem: str, suffixes: tuple[str, ...]) -> str | None:
    if not tex_assets:
        return None
    if mat_stem:
        for tp in tex_assets:
            base = tp.split("/")[-1].split(".")[0]
            upper = base.upper()
            if mat_stem in base.lower() and any(upper.endswith(suf) for suf in suffixes):
                return tp
    for tp in tex_assets:
        upper = tp.split("/")[-1].split(".")[0].upper()
        if any(upper.endswith(suf) for suf in suffixes):
            return tp
    return None


def _should_use_masked_blend(mat_spec: dict, mi_name: str, tex_map: dict, has_opacity_tex: bool) -> bool:
    blend_str = str(mat_spec.get("blendMode") or mat_spec.get("alphaMode") or "").strip().lower()
    if blend_str in ("opaque", "blend_opaque"):
        return False
    if blend_str in ("masked", "blend_masked", "mask", "alpha_clip", "alphaclip", "cutout"):
        return True
    if bool(mat_spec.get("isMasked", False)) or bool(mat_spec.get("hasOpacityMask", False)) or bool(mat_spec.get("alphaClip", False)):
        return True
    if has_opacity_tex:
        return True
    if isinstance(tex_map, dict) and any(k.lower() in ("opacity", "opacitymask", "mask", "alpha", "cutout") and tex_map.get(k) for k in tex_map):
        return True
    cutout_val = mat_spec.get("cutoutOpacity")
    if cutout_val is not None and _ue_safe_float(cutout_val, 1.0) < 0.99:
        return True
    low_name = mi_name.lower()
    return any(tok in low_name for tok in ("hair", "lash", "eyelash", "brow", "eyebrow", "beard", "fur", "feather", "lace", "foliage", "leaf", "leaves", "veil", "cutout", "alpha"))


def _apply_ue5_blend_masked(mi, two_sided: bool = True, clip_value: float = 0.333) -> bool:
    applied = False
    blend_masked = getattr(unreal.BlendMode, "BLEND_MASKED", None)
    if blend_masked is None:
        return False

    with contextlib.suppress(Exception):
        mi.modify()

    if isinstance(mi, getattr(unreal, "MaterialInstance", object)):
        with contextlib.suppress(Exception):
            overrides = mi.get_editor_property("base_property_overrides")
            overrides.set_editor_property("override_blend_mode", True)
            overrides.set_editor_property("blend_mode", blend_masked)
            if two_sided:
                overrides.set_editor_property("override_two_sided", True)
                overrides.set_editor_property("two_sided", True)
            overrides.set_editor_property("override_opacity_mask_clip_value", True)
            overrides.set_editor_property("opacity_mask_clip_value", float(clip_value))
            mi.set_editor_property("base_property_overrides", overrides)
            applied = True

    if not applied:
        with contextlib.suppress(Exception):
            mi.set_editor_property("blend_mode", blend_masked)
            if two_sided:
                mi.set_editor_property("two_sided", True)
            mi.set_editor_property("opacity_mask_clip_value", float(clip_value))
            applied = True

    return applied


def _resolve_ue5_skeleton(payload: dict):
    skel_path = str(payload.get("skeletonPath") or payload.get("skeleton") or "").strip()
    if skel_path:
        loaded = unreal.EditorAssetLibrary.load_asset(skel_path)
        if loaded is None:
            raise ValueError(f"Skeleton UE5 не найден по пути: {skel_path}")
        if isinstance(loaded, unreal.Skeleton):
            return loaded, str(loaded.get_path_name())
        sk = getattr(loaded, "skeleton", None)
        if sk is not None:
            return sk, str(sk.get_path_name())
        raise ValueError(f"Ассет '{skel_path}' не является Skeleton или SkeletalMesh.")

    target_hint = str(payload.get("target") or payload.get("armatureName") or "").strip() or None
    if target_hint:
        actor, sk_comp, _ = _find_target_skeletal_actor(target_hint)
        if sk_comp is not None:
            sk_mesh = getattr(sk_comp, "skinned_asset", None) or getattr(sk_comp, "skeletal_mesh", None)
            sk = getattr(sk_mesh, "skeleton", None) if sk_mesh is not None else None
            if sk is not None:
                return sk, str(sk.get_path_name())

    with contextlib.suppress(Exception):
        for asset in unreal.EditorUtilityLibrary.get_selected_assets() or []:
            if isinstance(asset, unreal.Skeleton):
                return asset, str(asset.get_path_name())
            sk = getattr(asset, "skeleton", None)
            if sk is not None:
                return sk, str(sk.get_path_name())

    actor, sk_comp, _ = _find_target_skeletal_actor(None)
    if sk_comp is not None:
        sk_mesh = getattr(sk_comp, "skinned_asset", None) or getattr(sk_comp, "skeletal_mesh", None)
        sk = getattr(sk_mesh, "skeleton", None) if sk_mesh is not None else None
        if sk is not None:
            return sk, str(sk.get_path_name())

    raise ValueError("Для import_animation_fbx требуется указать skeletonPath (или выделить Skeleton/SkeletalMesh).")


def _import_animation_fbx_ue5(payload: dict) -> dict:
    fbx_path = str(payload.get("path") or payload.get("fbxPath") or "").strip()
    if not fbx_path or not os.path.exists(fbx_path):
        return {"ok": False, "output": "", "error": f"FBX-файл анимации не найден: {fbx_path}"}

    try:
        skeleton, skeleton_path = _resolve_ue5_skeleton(payload)
    except Exception as exc:
        return {"ok": False, "output": "", "error": str(exc)}

    dest_path = str(payload.get("destinationPath", "/Game/Imported/Animations")).strip() or "/Game/Imported/Animations"
    dest_name = str(payload.get("destinationName", "")).strip()
    if not dest_name:
        dest_name = os.path.splitext(os.path.basename(fbx_path))[0]

    task = unreal.AssetImportTask()
    task.filename = os.path.abspath(fbx_path).replace("\\", "/")
    task.destination_path = dest_path
    task.destination_name = dest_name
    task.replace_existing = bool(payload.get("replaceExisting", True))
    task.automated = True
    task.save = True

    options = unreal.FbxImportUI()
    options.import_mesh = False
    options.import_as_skeletal = False
    options.import_animations = True
    options.import_materials = False
    options.import_textures = False
    options.skeleton = skeleton
    with contextlib.suppress(Exception):
        options.mesh_type_to_import = unreal.FBXImportType.FBXIT_ANIMATION

    anim_data = getattr(options, "anim_sequence_import_data", None)
    if anim_data is not None:
        with contextlib.suppress(Exception):
            anim_data.import_bone_tracks = True
        with contextlib.suppress(Exception):
            anim_data.import_custom_attribute = bool(payload.get("importMorphs", payload.get("importCustomAttribute", True)))
        with contextlib.suppress(Exception):
            anim_data.import_meshes_in_bone_hierarchy = False
        with contextlib.suppress(Exception):
            anim_data.snap_to_closest_frame_boundary = bool(payload.get("snapToClosestFrameBoundary", True))
        with contextlib.suppress(Exception):
            anim_data.convert_scene = bool(payload.get("convertScene", True))
        with contextlib.suppress(Exception):
            anim_data.convert_scene_unit = bool(payload.get("convertSceneUnit", False))
        with contextlib.suppress(Exception):
            anim_data.do_not_import_curve_with_zero = False
        with contextlib.suppress(Exception):
            anim_data.remove_redundant_keys = bool(payload.get("removeRedundantKeys", False))

        len_mode = str(payload.get("animationLength", "exported_time")).strip().lower()
        with contextlib.suppress(Exception):
            if len_mode in ("animated", "animated_time"):
                anim_data.animation_length = unreal.FBXAnimationLengthImportType.FBXALIT_ANIMATED_TIME
            elif len_mode in ("range", "set_range"):
                anim_data.animation_length = unreal.FBXAnimationLengthImportType.FBXALIT_SET_RANGE
                if "startFrame" in payload and "endFrame" in payload:
                    anim_data.frame_import_range = unreal.Int32Interval(
                        min=int(payload["startFrame"]),
                        max=int(payload["endFrame"]),
                    )
            else:
                anim_data.animation_length = unreal.FBXAnimationLengthImportType.FBXALIT_EXPORTED_TIME

        fps_val = payload.get("fps", payload.get("sampleRate"))
        if fps_val is not None:
            with contextlib.suppress(Exception):
                anim_data.use_default_sample_rate = False
                anim_data.custom_sample_rate = max(1, min(240, int(fps_val)))

    task.options = options
    unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks([task])

    imported_paths = list(task.imported_object_paths) if getattr(task, "imported_object_paths", None) else []
    fallback_asset_path = f"{dest_path.rstrip('/')}/{dest_name}"
    if not imported_paths and unreal.EditorAssetLibrary.does_asset_exist(fallback_asset_path):
        imported_paths = [fallback_asset_path]

    if not imported_paths:
        return {"ok": False, "output": "", "error": f"Не удалось импортировать AnimSequence из '{fbx_path}' на Skeleton '{skeleton_path}'."}

    anim_seq_path = imported_paths[0]
    anim_seq = None
    num_frames = None
    play_length = None
    with contextlib.suppress(Exception):
        anim_seq = unreal.EditorAssetLibrary.load_asset(anim_seq_path)
        if anim_seq is not None:
            unreal.EditorAssetLibrary.save_loaded_asset(anim_seq)
            with contextlib.suppress(Exception):
                num_frames = int(anim_seq.get_number_of_sampled_keys())
            with contextlib.suppress(Exception):
                play_length = round(float(anim_seq.get_play_length()), 4)

    applied_to_actor = None
    if bool(payload.get("applyToTarget", False)) and anim_seq is not None:
        target_hint = str(payload.get("target") or payload.get("armatureName") or "").strip() or None
        actor, sk_comp, _ = _find_target_skeletal_actor(target_hint)
        if actor is not None and sk_comp is not None:
            with contextlib.suppress(Exception):
                sk_comp.set_animation_mode(unreal.AnimationMode.ANIMATION_SINGLE_NODE)
                sk_comp.set_animation(anim_seq)
                applied_to_actor = actor.get_actor_label()

    _mark_command("import_animation_fbx")
    return {
        "ok": True,
        "output": f"AnimSequence импортирована в UE5 ({anim_seq_path}) на Skeleton {skeleton_path}.",
        "error": "",
        "data": {
            "importedPaths": imported_paths,
            "animSequencePath": anim_seq_path,
            "skeletonPath": skeleton_path,
            "numFrames": num_frames,
            "playLengthSeconds": play_length,
            "appliedToActor": applied_to_actor,
            "coordinateSystem": {
                "upAxis": "+Z",
                "forwardAxis": "+X",
                "unitScaleCm": 1.0,
            },
        },
    }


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