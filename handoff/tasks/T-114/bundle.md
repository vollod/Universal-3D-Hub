# Пакет задачи T-114

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-114",
  "turn": "agent",
  "base": "409b0d8",
  "round": 14,
  "bounces": 0,
  "updated": "2026-12-17T14:00:00-08:00",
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
      "status": "awaiting_windows_verify",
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
  "comment": "T-113 verified PASS on Windows (264/264 tests, 0 warnings, 0 errors). T-114 implemented in Scripts/max_live_listener.py: added apply_materials_spec (under pymxs.undo) and extract_materials_spec (read-only) for PhysicalMaterial + Standardmaterial fallback, _D/_N/_ORM/_R/_M/_Opacity texture resolution, DirectX/OpenGL Normal_Bump flipgreen awareness, ORM Color_Correction channel extraction, Multimaterial traversal, and JSON export; patch handoff/tasks/T-114/diff.patch awaiting Windows verify.ps1."
}
```


## Задача

# Задача T-114: 3ds Max — `apply_materials_spec` и `extract_materials_spec` (`PhysicalMaterial`)

## Контекст
Предыдущий шаг `T-113` закрыт на Windows (`verify.ps1 STATUS: PASS`, `264/264` тестов, 0 предупреждений).
В `Scripts/max_live_listener.py` отсутствовала двусторонняя синхронизация материалов в едином кросс-станционном формате `materials_spec.json` (`PhysicalMaterial` + карты `_D`/`_N`/`_ORM`).

## Что сделано
- В `Scripts/max_live_listener.py` добавлены два структурированных `action` (с синонимами `apply_materials` / `extract_materials`):
  - **`apply_materials_spec`** (выполняется внутри `with pymxs.undo(True, "Universal3DHub: apply_materials_spec"):`):
    - Читает `specPath` (`materials_spec.json`) или встроенный массив `materials`, а также `texturesDir` (с автопоиском соседней папки `Textures/`).
    - Создаёт/обновляет `rt.PhysicalMaterial` (и при необходимости конвертирует `Standardmaterial`, сохраняя привязку к узлам и слотам `Multimaterial`).
    - Выставляет PBR-параметры: `Base_Color`, `Roughness` (`roughness_inv=False`), `metalness`, `reflectivity`, `IOR`, `emit_color`/`emission`, `coat_weight`, `subsurface_weight`, `transparency` (`alphaMode == "BLEND"`).
    - Загружает текстуры из `textures` dict или по суффиксам `_D`/`_Albedo`, `_N`/`_Normal` (через `rt.Normal_Bump` с учётом `normalFormat`: `OpenGL` → `flipgreen=True`, `DirectX` → `flipgreen=False`), `_ORM`/`_MaskMap` (распаковка каналов G=Roughness, B=Metallic через `rt.Color_Correction`), отдельные `_R`/`_M`/`_Opacity`/`_E` с `gamma=1.0` для data-карт и `rt.showTextureMap`.
  - **`extract_materials_spec`** (только чтение, без лишней undo-транзакции):
    - Обходит выбранные узлы `target`, слоты `Multimaterial` и `rt.sceneMaterials` с поддержкой фильтра `slotPattern`.
    - Извлекает параметры `PhysicalMaterial` (и fallback для `Standardmaterial`), разворачивает пути текстур из `Bitmaptexture`, `Normal_Bump` и `Color_Correction`.
    - Возвращает и при наличии `path`/`outputPath`/`specPath`/`outputDir` сохраняет `materials_spec.json` (`schema: 1`, `sourceStation: "3ds_max"`, `normalFormat: "DirectX"`).

## Критерий приёмки
- `python -m py_compile Scripts/max_live_listener.py` без ошибок.
- Чистое наложение патча `handoff/tasks/T-114/diff.patch` поверх `main` (`git apply --check --ignore-whitespace`).
- `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1` → `STATUS: PASS`.



## Исходники


### `Scripts/max_live_listener.py` (1888 строк)

```python
r"""
Universal 3D Hub — Live Command Listener for Autodesk 3ds Max 2024+ (Этап 4+)

Запуск в уже открытом 3ds Max:
  Scripting -> Run Script... -> Scripts/max_live_listener.py
  Либо через меню Listener: python.ExecuteFile @"D:\...\Scripts\max_live_listener.py"

Возможности:
  - Слушает TCP JSON-команды на 127.0.0.1:17347.
  - Поддерживает ping, inspect_scene, атомарные action (включая capture_scene_pose_hierarchy, apply_baked_animation, apply_materials_spec, extract_materials_spec и capture_qa_views) и произвольный exec в главном Qt-потоке.
  - Автоматически оборачивает выполнение в pymxs.undo(True, "AI Bio Animation" / "Universal3DHub: ...").
"""

import contextlib
import fnmatch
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


def _max_to_cm_factor() -> float:
    scale = 1.0
    unit_type = "Centimeters"
    with contextlib.suppress(Exception):
        scale = float(rt.units.SystemScale)
        unit_type = str(rt.units.SystemType)
    table = {
        "Millimeters": 0.1,
        "Centimeters": 1.0,
        "Meters": 100.0,
        "Kilometers": 100000.0,
        "Inches": 2.54,
        "Feet": 30.48,
        "Miles": 160934.4,
    }
    for key, factor in table.items():
        if key.lower() in unit_type.lower():
            return factor * scale
    return scale


def _safe_float(val, default: float = 0.0) -> float:
    try:
        f = float(val)
        return f if math.isfinite(f) else default
    except Exception:
        return default


def _max_vec_to_solver(pt, factor_cm: float) -> dict:
    return {
        "x": round(_safe_float(getattr(pt, "x", 0.0)) * factor_cm, 4),
        "y": round(_safe_float(getattr(pt, "y", 0.0)) * factor_cm, 4),
        "z": round(_safe_float(getattr(pt, "z", 0.0)) * factor_cm, 4),
    }


def _max_quat_to_solver(q) -> dict:
    qx = _safe_float(getattr(q, "x", 0.0), 0.0)
    qy = _safe_float(getattr(q, "y", 0.0), 0.0)
    qz = _safe_float(getattr(q, "z", 0.0), 0.0)
    qw = _safe_float(getattr(q, "w", 1.0), 1.0)
    norm = math.sqrt(qx * qx + qy * qy + qz * qz + qw * qw)
    if norm < 1e-8:
        return {"x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0}
    return {
        "x": round(qx / norm, 6),
        "y": round(qy / norm, 6),
        "z": round(qz / norm, 6),
        "w": round(qw / norm, 6),
    }


def _detect_max_skeleton_type(bone_names: list[str], hint: str | None) -> str:
    if hint:
        return hint
    lowered = {b.lower() for b in bone_names}
    if "thigh_l" in lowered and "calf_l" in lowered:
        return "Ue5Mannequin"
    if "hips" in lowered and ("leftupperleg" in lowered or "leftfoot" in lowered):
        return "UnityHumanoid"
    if "l_thigh" in lowered or "l_forearm" in lowered:
        return "Genesis9"
    if "lthighbend" in lowered or "lforearmbend" in lowered:
        return "Genesis8Female"
    return "Genesis8Female"


def _collect_max_skeleton_and_meshes(target_hint: str | None):
    all_objects = list(rt.objects)
    skin_bone_names: list[str] = []
    skinned_meshes = []

    for obj in all_objects:
        with contextlib.suppress(Exception):
            for m in obj.modifiers:
                if str(rt.classOf(m)) == "Skin":
                    skinned_meshes.append(obj)
                    b_count = int(rt.skinOps.GetNumberBones(m))
                    for b_idx in range(1, b_count + 1):
                        b_name = str(rt.skinOps.GetBoneName(m, b_idx, 1))
                        if b_name and b_name not in skin_bone_names:
                            skin_bone_names.append(b_name)

    bone_set: dict[str, object] = {}
    for b_name in skin_bone_names:
        node = rt.getNodeByName(b_name)
        if node is not None:
            bone_set[str(node.name)] = node

    if not bone_set:
        root_hint = rt.getNodeByName(target_hint) if target_hint else None
        candidates = [root_hint] if root_hint is not None else all_objects
        for obj in candidates:
            cls = ""
            with contextlib.suppress(Exception):
                cls = str(rt.classOf(obj))
            if cls in ("BoneGeometry", "Biped_Object") or (root_hint is not None and obj.parent == root_hint):
                bone_set[str(obj.name)] = obj

    ordered_bones: list = []
    visited: set[str] = set()

    def _visit(node) -> None:
        n_name = str(node.name)
        if n_name in visited:
            return
        parent = getattr(node, "parent", None)
        if parent is not None and str(parent.name) in bone_set:
            _visit(parent)
        visited.add(n_name)
        ordered_bones.append(node)

    for node in bone_set.values():
        _visit(node)

    return ordered_bones, skinned_meshes, all_objects


def _capture_scene_pose_hierarchy(payload: dict) -> dict:
    target_hint = str(payload.get("target") or payload.get("armatureName") or "").strip() or None
    skeleton_hint = str(payload.get("skeletonHint") or "").strip() or None

    ordered_bones, skinned_meshes, all_objects = _collect_max_skeleton_and_meshes(target_hint)
    if not ordered_bones:
        return {"ok": False, "output": "", "error": "Скелет/кости для capture_scene_pose_hierarchy в 3ds Max не найдены."}

    factor_cm = _max_to_cm_factor()
    bone_names = [str(b.name) for b in ordered_bones]
    bone_name_set = set(bone_names)
    skeleton_type = _detect_max_skeleton_type(bone_names, skeleton_hint)

    world_pos_by_name = {}
    bones_out = []
    for node in ordered_bones:
        b_name = str(node.name)
        parent = getattr(node, "parent", None)
        parent_name = str(parent.name) if (parent is not None and str(parent.name) in bone_name_set) else None

        tm = node.transform
        w_pos = tm.pos
        w_rot = tm.rotationPart
        w_pos_obj = _max_vec_to_solver(w_pos, factor_cm)
        world_pos_by_name[b_name] = w_pos_obj

        if parent_name and parent is not None:
            local_tm = tm * rt.inverse(parent.transform)
            l_pos = local_tm.pos
            l_rot = local_tm.rotationPart
            p_pos = world_pos_by_name[parent_name]
            dx = w_pos_obj["x"] - p_pos["x"]
            dy = w_pos_obj["y"] - p_pos["y"]
            dz = w_pos_obj["z"] - p_pos["z"]
            cal_len_cm = math.sqrt(dx * dx + dy * dy + dz * dz)
        else:
            l_pos = w_pos
            l_rot = w_rot
            cal_len_cm = 0.0

        s_val = getattr(node, "scale", rt.Point3(1.0, 1.0, 1.0))
        bones_out.append({
            "name": b_name,
            "parent_name": parent_name,
            "world_position": w_pos_obj,
            "world_rotation": _max_quat_to_solver(w_rot),
            "local_position": _max_vec_to_solver(l_pos, factor_cm),
            "local_rotation": _max_quat_to_solver(l_rot),
            "scale": {
                "x": round(_safe_float(getattr(s_val, "x", 1.0), 1.0), 4),
                "y": round(_safe_float(getattr(s_val, "y", 1.0), 1.0), 4),
                "z": round(_safe_float(getattr(s_val, "z", 1.0), 1.0), 4),
            },
            "calibrated_length_cm": round(cal_len_cm, 3),
        })

    frame_set: set[int] = set()
    for node in ordered_bones:
        with contextlib.suppress(Exception):
            rot_ctrl = node.rotation.controller
            for k in list(rot_ctrl.keys):
                frame_set.add(int(round(float(k.time.frame))))
    sampled_frames = sorted(frame_set)[:24]
    keyframe_poses = []
    for f_int in sampled_frames:
        pose_bones = {}
        with pymxs.attime(rt.Time(f_int)):
            for node in ordered_bones:
                b_name = str(node.name)
                parent = getattr(node, "parent", None)
                if parent is not None and str(parent.name) in bone_name_set:
                    ltm = node.transform * rt.inverse(parent.transform)
                else:
                    ltm = node.transform
                pose_bones[b_name] = {
                    "local_position": _max_vec_to_solver(ltm.pos, factor_cm),
                    "local_rotation": _max_quat_to_solver(ltm.rotationPart),
                }
        keyframe_poses.append({"frame": f_int, "bones": pose_bones})

    skinned_names = {str(o.name) for o in skinned_meshes}
    body_mesh_name = None
    max_verts = -1
    for m_obj in all_objects:
        with contextlib.suppress(Exception):
            if rt.superClassOf(m_obj) != rt.GeometryClass:
                continue
            v_cnt = int(rt.getNumVerts(m_obj.mesh))
            low = str(m_obj.name).lower()
            if not any(t in low for t in ("cloth", "dress", "shirt", "jacket", "skirt", "pants", "shoes", "hair")):
                if v_cnt > max_verts:
                    max_verts = v_cnt
                    body_mesh_name = str(m_obj.name)

    morph_targets = []
    for obj in all_objects:
        obj_name = str(obj.name)
        is_cloth = obj_name != body_mesh_name and any(
            t in obj_name.lower() for t in ("cloth", "dress", "shirt", "jacket", "skirt", "pants", "shoes", "hair")
        )
        with contextlib.suppress(Exception):
            for m in obj.modifiers:
                if str(rt.classOf(m)) != "Morpher":
                    continue
                for ch_idx in range(1, 101):
                    if not rt.WM3_MC_HasData(m, ch_idx):
                        continue
                    ch_name = str(rt.WM3_MC_GetName(m, ch_idx))
                    if not ch_name:
                        continue
                    ch_val = _safe_float(rt.WM3_MC_GetValue(m, ch_idx), 0.0) / 100.0
                    morph_targets.append({
                        "mesh_name": obj_name,
                        "morph_name": ch_name,
                        "value": round(ch_val, 4),
                        "is_clothing_mesh": is_cloth,
                    })

    prop_nodes = []
    for obj in all_objects:
        o_name = str(obj.name)
        if o_name in bone_name_set or o_name in skinned_names:
            continue
        with contextlib.suppress(Exception):
            sc = str(rt.superClassOf(obj))
            if sc in ("camera", "light"):
                continue
        parent = getattr(obj, "parent", None)
        tm = obj.transform
        s_val = getattr(obj, "scale", rt.Point3(1.0, 1.0, 1.0))
        prop_nodes.append({
            "name": o_name,
            "parent_name": str(parent.name) if parent is not None else None,
            "world_position": _max_vec_to_solver(tm.pos, factor_cm),
            "world_rotation": _max_quat_to_solver(tm.rotationPart),
            "scale": {
                "x": round(_safe_float(getattr(s_val, "x", 1.0), 1.0), 4),
                "y": round(_safe_float(getattr(s_val, "y", 1.0), 1.0), 4),
                "z": round(_safe_float(getattr(s_val, "z", 1.0), 1.0), 4),
            },
        })

    armature_name = target_hint or (str(ordered_bones[0].name) if ordered_bones else "MaxSkeleton")
    data = {
        "active_station": "Max3ds",
        "skeleton_type": skeleton_type,
        "archetype": "humanoid",
        "armature_name": armature_name,
        "bones": bones_out,
        "keyframe_poses": keyframe_poses,
        "prop_nodes": prop_nodes,
        "morph_targets": morph_targets,
    }
    return {
        "ok": True,
        "output": f"Захвачена иерархия позы 3ds Max ({armature_name}): костей={len(bones_out)}, пропсов={len(prop_nodes)}, морфов={len(morph_targets)}.",
        "error": "",
        "data": data,
    }


def _apply_baked_animation(payload: dict) -> dict:
    frames = payload.get("frames")
    if not isinstance(frames, list) or len(frames) == 0:
        return {"ok": False, "output": "", "error": "apply_baked_animation требует непустой массив frames."}

    target_hint = str(payload.get("target") or "").strip() or None
    ordered_bones, _, all_objects = _collect_max_skeleton_and_meshes(target_hint)

    fps_val = max(1, min(240, int(payload.get("fps", 30))))
    factor_cm = _max_to_cm_factor()
    cm_to_max = 1.0 / factor_cm if factor_cm > 1e-6 else 1.0
    clear_range = bool(payload.get("clear_range", True))

    sorted_frames = sorted((f for f in frames if isinstance(f, dict)), key=lambda f: int(f.get("frame", 0)))
    frame_nums = [int(f.get("frame", 0)) for f in sorted_frames]
    frame_min = min(frame_nums)
    frame_max = max(frame_nums)

    # Предварительное кэширование словарей костей, пропсов и каналов Morpher до цикла по кадрам
    bone_cache: dict[str, object] = {}
    for b in ordered_bones:
        b_name = str(b.name)
        bone_cache[b_name] = b
        bone_cache[b_name.lower()] = b

    prop_cache: dict[str, object] = {}
    morph_cache: dict[str, list[tuple]] = {}
    for obj in all_objects:
        o_name = str(obj.name)
        prop_cache[o_name] = obj
        prop_cache[o_name.lower()] = obj
        with contextlib.suppress(Exception):
            for m in obj.modifiers:
                if str(rt.classOf(m)) != "Morpher":
                    continue
                for ch_idx in range(1, 101):
                    if not rt.WM3_MC_HasData(m, ch_idx):
                        continue
                    ch_name = str(rt.WM3_MC_GetName(m, ch_idx))
                    if not ch_name:
                        continue
                    morph_cache.setdefault(ch_name, []).append((m, ch_idx))
                    morph_cache.setdefault(ch_name.lower(), []).append((m, ch_idx))

    applied_bone_keys = 0
    applied_prop_keys = 0
    applied_morph_keys = 0
    missing_bones: list[str] = []
    missing_props: list[str] = []

    with pymxs.undo(True, "AI Bio Animation"):
        with contextlib.suppress(Exception):
            rt.frameRate = fps_val
            cur_start = int(rt.animationRange.start.frame) if hasattr(rt.animationRange.start, "frame") else 0
            cur_end = int(rt.animationRange.end.frame) if hasattr(rt.animationRange.end, "frame") else 100
            if frame_min < cur_start or frame_max > cur_end:
                rt.animationRange = rt.interval(min(cur_start, frame_min), max(cur_end, frame_max))

        if clear_range:
            for b in ordered_bones:
                for ctrl_prop in ("position", "rotation"):
                    with contextlib.suppress(Exception):
                        ctrl = getattr(b, ctrl_prop).controller
                        for k_idx in range(ctrl.keys.count, 0, -1):
                            k_f = float(ctrl.keys[k_idx - 1].time.frame)
                            if frame_min <= k_f <= frame_max:
                                rt.deleteKey(ctrl, k_idx)

        with pymxs.animate(True):
            for fr in sorted_frames:
                f_int = int(fr.get("frame", 0))
                with pymxs.attime(rt.Time(f_int)):
                    bones_map = fr.get("bones") if isinstance(fr.get("bones"), dict) else {}
                    for b_key, b_val in bones_map.items():
                        if not isinstance(b_val, dict):
                            continue
                        b_node = bone_cache.get(str(b_key)) or bone_cache.get(str(b_key).lower())
                        if b_node is None:
                            b_node = rt.getNodeByName(str(b_key))
                        if b_node is None:
                            if str(b_key) not in missing_bones:
                                missing_bones.append(str(b_key))
                            continue

                        parent = getattr(b_node, "parent", None)
                        is_root = parent is None or str(b_node.name).lower() in ("hip", "hips", "pelvis", "root")
                        wr = b_val.get("world_rotation")
                        lr = b_val.get("local_rotation")
                        wp = b_val.get("world_position")

                        cur_tm = b_node.transform
                        target_pos = (
                            rt.Point3(
                                _safe_float(wp.get("x", 0.0)) * cm_to_max,
                                _safe_float(wp.get("y", 0.0)) * cm_to_max,
                                _safe_float(wp.get("z", 0.0)) * cm_to_max,
                            )
                            if (is_root and isinstance(wp, dict))
                            else cur_tm.pos
                        )

                        if isinstance(wr, dict):
                            q = rt.Quat(
                                _safe_float(wr.get("x", 0.0)),
                                _safe_float(wr.get("y", 0.0)),
                                _safe_float(wr.get("z", 0.0)),
                                _safe_float(wr.get("w", 1.0), 1.0),
                            )
                            rot_mat = q.toMatrix()
                            rot_mat.pos = target_pos
                            b_node.transform = rot_mat
                            applied_bone_keys += 1
                        elif isinstance(lr, dict):
                            lq = rt.Quat(
                                _safe_float(lr.get("x", 0.0)),
                                _safe_float(lr.get("y", 0.0)),
                                _safe_float(lr.get("z", 0.0)),
                                _safe_float(lr.get("w", 1.0), 1.0),
                            )
                            rot_mat = lq.toMatrix()
                            if parent is not None:
                                rot_mat = rot_mat * parent.transform
                            if not (is_root and isinstance(wp, dict)):
                                rot_mat.pos = cur_tm.pos
                            else:
                                rot_mat.pos = target_pos
                            b_node.transform = rot_mat
                            applied_bone_keys += 1

                    props_map = fr.get("props") if isinstance(fr.get("props"), dict) else {}
                    for p_key, p_val in props_map.items():
                        if not isinstance(p_val, dict):
                            continue
                        p_node = prop_cache.get(str(p_key)) or prop_cache.get(str(p_key).lower()) or rt.getNodeByName(str(p_key))
                        if p_node is None:
                            if str(p_key) not in missing_props:
                                missing_props.append(str(p_key))
                            continue
                        p_tm = p_node.transform
                        p_wp = p_val.get("world_position")
                        p_wr = p_val.get("world_rotation")
                        new_pos = (
                            rt.Point3(
                                _safe_float(p_wp.get("x", 0.0)) * cm_to_max,
                                _safe_float(p_wp.get("y", 0.0)) * cm_to_max,
                                _safe_float(p_wp.get("z", 0.0)) * cm_to_max,
                            )
                            if isinstance(p_wp, dict)
                            else p_tm.pos
                        )
                        if isinstance(p_wr, dict):
                            pq = rt.Quat(
                                _safe_float(p_wr.get("x", 0.0)),
                                _safe_float(p_wr.get("y", 0.0)),
                                _safe_float(p_wr.get("z", 0.0)),
                                _safe_float(p_wr.get("w", 1.0), 1.0),
                            )
                            p_mat = pq.toMatrix()
                            p_mat.pos = new_pos
                            p_node.transform = p_mat
                        elif isinstance(p_wp, dict):
                            p_node.pos = new_pos
                        applied_prop_keys += 1

                    morphs_map = fr.get("morphs") if isinstance(fr.get("morphs"), dict) else {}
                    for m_key, m_val in morphs_map.items():
                        targets = morph_cache.get(str(m_key)) or morph_cache.get(str(m_key).lower())
                        if not targets:
                            continue
                        raw_v = _safe_float(m_val, 0.0)
                        pct_v = raw_v * 100.0 if abs(raw_v) <= 1.0001 else raw_v
                        for mod_obj, ch_idx in targets:
                            with contextlib.suppress(Exception):
                                rt.WM3_MC_SetValue(mod_obj, ch_idx, pct_v)
                                applied_morph_keys += 1

        rt.redrawViews()

    return {
        "ok": True,
        "output": (
            f"Запечена анимация apply_baked_animation в 3ds Max ({fps_val} FPS, кадры {frame_min}..{frame_max}): "
            f"костей={applied_bone_keys}, пропсов={applied_prop_keys}, морфов={applied_morph_keys}."
        ),
        "error": "",
        "data": {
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
    action = str(payload.get("action", "")).strip().lower()
    if not action:
        return {"ok": False, "output": "", "error": "Не указано поле action."}

    if action == "capture_scene_pose_hierarchy":
        return _capture_scene_pose_hierarchy(payload)

    if action == "apply_baked_animation":
        return _apply_baked_animation(payload)

    if action in ("extract_materials_spec", "extract_materials"):
        return _extract_materials_spec(payload)

    with pymxs.undo(True, f"Universal3DHub: {action}"):
        if action in ("apply_materials_spec", "apply_materials"):
            return _apply_materials_spec(payload)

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


_MAX_IMAGE_EXTS = (".png", ".tga", ".jpg", ".jpeg", ".tif", ".tiff", ".exr", ".bmp", ".dds")


def _set_mxs_attr(obj, attr_name: str, value) -> bool:
    try:
        setattr(obj, attr_name, value)
        return True
    except Exception:
        return False


def _get_mxs_attr(obj, attr_name: str, default=None):
    try:
        return getattr(obj, attr_name)
    except Exception:
        return default


def _norm_token(text: str) -> str:
    return re.sub(r"[^a-z0-9]+", "", str(text or "").lower())


def _find_max_texture_files(textures_dir: str | None) -> list[str]:
    if not textures_dir:
        return []
    root = str(textures_dir).strip()
    if not root or not os.path.isdir(root):
        return []
    found: list[str] = []
    for dirpath, _, filenames in os.walk(root):
        for fname in sorted(filenames):
            if os.path.splitext(fname)[1].lower() in _MAX_IMAGE_EXTS:
                found.append(os.path.join(dirpath, fname).replace("\\", "/"))
    return found


def _resolve_tex_candidate_path(raw_path: str | None, base_dirs: list[str]) -> str:
    candidate = str(raw_path or "").strip()
    if not candidate:
        return ""
    if os.path.exists(candidate):
        return os.path.abspath(candidate).replace("\\", "/")
    norm_rel = candidate.replace("\\", "/").lstrip("/")
    fname = os.path.basename(norm_rel)
    for bdir in base_dirs:
        if not bdir:
            continue
        p1 = os.path.join(bdir, norm_rel)
        if os.path.exists(p1):
            return os.path.abspath(p1).replace("\\", "/")
        p2 = os.path.join(bdir, fname)
        if fname and os.path.exists(p2):
            return os.path.abspath(p2).replace("\\", "/")
    return ""


def _match_max_texture_for_material(tex_files: list[str], mat_name: str, suffixes: tuple[str, ...]) -> str:
    if not tex_files:
        return ""
    mat_tok = _norm_token(mat_name)
    scored: list[tuple[int, str]] = []
    for path in tex_files:
        stem = os.path.splitext(os.path.basename(path))[0]
        stem_lower = stem.lower()
        stem_tok = _norm_token(stem)
        matched_suffix = False
        for sfx in suffixes:
            sfx_low = sfx.lower()
            if stem_lower.endswith(sfx_low):
                matched_suffix = True
                break
        if not matched_suffix:
            continue
        score = 2 if (mat_tok and mat_tok in stem_tok) else 1
        scored.append((score, path))
    if not scored:
        return ""
    scored.sort(key=lambda item: (-item[0], len(os.path.basename(item[1]))))
    best_score, best_path = scored[0]
    if best_score >= 2:
        return best_path
    # При наличии нескольких разных текстур одного типа в папке не подставляем чужую карту без совпадения имени
    if len(scored) == 1:
        return best_path
    return ""


def _create_max_bitmap_tex(file_path: str, is_data: bool = False):
    if not file_path or not os.path.exists(file_path):
        return None
    norm_path = os.path.abspath(file_path).replace("\\", "/")
    bmp = rt.Bitmaptexture()
    if is_data:
        loaded = None
        with contextlib.suppress(Exception):
            loaded = rt.openBitMap(norm_path, gamma=1.0)
        if loaded is not None:
            _set_mxs_attr(bmp, "bitmap", loaded)
    _set_mxs_attr(bmp, "filename", norm_path)
    _set_mxs_attr(bmp, "name", os.path.splitext(os.path.basename(norm_path))[0])
    return bmp


def _wrap_normal_bump(bitmap_tex, mult: float = 1.0, flip_green: bool = False):
    if bitmap_tex is None:
        return None
    try:
        nb = rt.Normal_Bump()
        nb.normal_map = bitmap_tex
        _set_mxs_attr(nb, "mult_spin", float(mult))
        _set_mxs_attr(nb, "flipgreen", bool(flip_green))
        return nb
    except Exception:
        return bitmap_tex


def _wrap_orm_channel(orm_tex, channel_index: int, suffix_label: str):
    if orm_tex is None:
        return None
    try:
        cc = rt.Color_Correction()
        cc.map = orm_tex
        _set_mxs_attr(cc, "name", f"{getattr(orm_tex, 'name', 'ORM')}_{suffix_label}")
        # rewireMode = 1 (Custom): 0=Red (AO), 1=Green (Roughness), 2=Blue (Metallic)
        _set_mxs_attr(cc, "rewireMode", 1)
        _set_mxs_attr(cc, "rewireR", int(channel_index))
        _set_mxs_attr(cc, "rewireG", int(channel_index))
        _set_mxs_attr(cc, "rewireB", int(channel_index))
        _set_mxs_attr(cc, "rewireA", 3)
        return cc
    except Exception:
        return orm_tex


def _unwrap_max_tex_path(tex_obj, depth: int = 0) -> tuple[str, bool]:
    if tex_obj is None or depth > 6:
        return "", False
    cls_name = ""
    with contextlib.suppress(Exception):
        cls_name = str(rt.classOf(tex_obj))
    is_normal_node = "normal" in cls_name.lower()

    fname = _get_mxs_attr(tex_obj, "filename", None)
    if fname:
        p = str(fname).strip().replace("\\", "/")
        if p:
            return p, is_normal_node

    bmp = _get_mxs_attr(tex_obj, "bitmap", None)
    if bmp is not None:
        bf = _get_mxs_attr(bmp, "filename", None)
        if bf:
            p = str(bf).strip().replace("\\", "/")
            if p:
                return p, is_normal_node

    for sub_attr in ("normal_map", "bump_map", "map", "map1", "color_map"):
        sub = _get_mxs_attr(tex_obj, sub_attr, None)
        if sub is not None:
            p, sub_is_norm = _unwrap_max_tex_path(sub, depth + 1)
            if p:
                return p, (is_normal_node or sub_is_norm)

    return "", is_normal_node


def _parse_rgba_to_floats(val, default: tuple[float, float, float, float] = (0.8, 0.8, 0.8, 1.0)) -> list[float]:
    if isinstance(val, str):
        hx = val.strip().lstrip("#")
        if len(hx) in (6, 8) and re.fullmatch(r"[0-9a-fA-F]+", hx):
            r = int(hx[0:2], 16) / 255.0
            g = int(hx[2:4], 16) / 255.0
            b = int(hx[4:6], 16) / 255.0
            a = int(hx[6:8], 16) / 255.0 if len(hx) == 8 else 1.0
            return [round(r, 4), round(g, 4), round(b, 4), round(a, 4)]
    if isinstance(val, dict):
        vals = [
            _safe_float(val.get("r", default[0]), default[0]),
            _safe_float(val.get("g", default[1]), default[1]),
            _safe_float(val.get("b", default[2]), default[2]),
            _safe_float(val.get("a", default[3]), default[3]),
        ]
    elif isinstance(val, (list, tuple)) and len(val) >= 3:
        vals = [
            _safe_float(val[0], default[0]),
            _safe_float(val[1], default[1]),
            _safe_float(val[2], default[2]),
            _safe_float(val[3], default[3]) if len(val) > 3 else default[3],
        ]
    else:
        return [default[0], default[1], default[2], default[3]]

    if max(vals[:3]) > 1.001:
        vals = [vals[0] / 255.0, vals[1] / 255.0, vals[2] / 255.0, (vals[3] / 255.0 if vals[3] > 1.001 else vals[3])]
    return [round(max(0.0, min(1.0, c)), 4) for c in vals]


def _floats_to_max_color(rgba: list[float]):
    r = max(0.0, min(255.0, _safe_float(rgba[0], 0.8) * 255.0))
    g = max(0.0, min(255.0, _safe_float(rgba[1], 0.8) * 255.0))
    b = max(0.0, min(255.0, _safe_float(rgba[2], 0.8) * 255.0))
    return rt.Color(r, g, b)


def _max_color_to_rgba(col, alpha: float = 1.0) -> list[float]:
    if col is None:
        return [0.8, 0.8, 0.8, round(max(0.0, min(1.0, alpha)), 4)]
    r = _safe_float(_get_mxs_attr(col, "r", 204.0), 204.0)
    g = _safe_float(_get_mxs_attr(col, "g", 204.0), 204.0)
    b = _safe_float(_get_mxs_attr(col, "b", 204.0), 204.0)
    if max(r, g, b) > 1.001:
        r /= 255.0
        g /= 255.0
        b /= 255.0
    return [
        round(max(0.0, min(1.0, r)), 4),
        round(max(0.0, min(1.0, g)), 4),
        round(max(0.0, min(1.0, b)), 4),
        round(max(0.0, min(1.0, alpha)), 4),
    ]


def _classify_max_alpha_mode(mat_name: str, alpha_val: float, has_opacity_map: bool) -> str:
    low = str(mat_name or "").lower()
    if any(k in low for k in ("glass", "cornea", "water", "tear", "eye_moisture", "eyemoisture")):
        return "BLEND"
    if has_opacity_map or any(k in low for k in ("hair", "lash", "brow", "lace", "eyebrow", "eyelash")):
        return "MASK"
    if alpha_val < 0.99:
        return "BLEND"
    return "OPAQUE"


def _collect_materials_from_nodes_and_scene(target_name: str | None, include_scene_fallback: bool = True) -> list[dict]:
    """
    Возвращает упорядоченный список записей:
      {"material": mat, "name": str, "nodes": [node, ...], "multiSub": (multi_mat, slot_idx) | None}
    """
    nodes = _resolve_target_nodes(target_name) if target_name else list(rt.selection)
    if not nodes and include_scene_fallback:
        nodes = list(rt.objects)

    records: list[dict] = []
    seen_handles: set[str] = set()

    def _mat_key(mat_obj, mat_name: str) -> str:
        handle = _get_mxs_attr(mat_obj, "handle", None)
        if handle is not None:
            return f"h:{handle}"
        return f"id:{id(mat_obj)}:{mat_name}"

    def _register(mat_obj, node=None, multi_ref=None) -> None:
        if mat_obj is None:
            return
        cls_str = ""
        with contextlib.suppress(Exception):
            cls_str = str(rt.classOf(mat_obj))
        if cls_str == "Multimaterial":
            sub_list = _get_mxs_attr(mat_obj, "materialList", None)
            if sub_list is not None:
                for idx, sub in enumerate(list(sub_list)):
                    if sub is not None:
                        _register(sub, node=node, multi_ref=(mat_obj, idx))
            return
        m_name = str(_get_mxs_attr(mat_obj, "name", "") or "Material")
        key = _mat_key(mat_obj, m_name)
        if key in seen_handles:
            for rec in records:
                if rec["key"] == key and node is not None and node not in rec["nodes"]:
                    rec["nodes"].append(node)
            return
        seen_handles.add(key)
        records.append({
            "key": key,
            "material": mat_obj,
            "name": m_name,
            "nodes": [node] if node is not None else [],
            "multiRef": multi_ref,
        })

    for obj in nodes:
        mat = _get_mxs_attr(obj, "material", None)
        if mat is not None:
            _register(mat, node=obj)

    if include_scene_fallback and not target_name:
        with contextlib.suppress(Exception):
            for sm in list(rt.sceneMaterials):
                _register(sm, node=None)

    return records


def _replace_or_assign_material(old_rec: dict | None, new_mat, target_nodes: list) -> None:
    if new_mat is None:
        return
    if old_rec is not None:
        multi_ref = old_rec.get("multiRef")
        if multi_ref is not None:
            multi_mat, slot_idx = multi_ref
            with contextlib.suppress(Exception):
                # MaxScript arrays are 1-based; Python wrapper on materialList supports index or 1-based Array
                multi_mat.materialList[slot_idx] = new_mat
        for node in old_rec.get("nodes", []):
            with contextlib.suppress(Exception):
                cur = _get_mxs_attr(node, "material", None)
                if cur is None or str(rt.classOf(cur)) != "Multimaterial":
                    node.material = new_mat
    for node in target_nodes:
        with contextlib.suppress(Exception):
            if rt.superClassOf(node) == rt.GeometryClass and _get_mxs_attr(node, "material", None) is None:
                node.material = new_mat


def _apply_materials_spec(payload: dict) -> dict:
    spec_path = str(payload.get("specPath") or payload.get("path") or payload.get("materialsSpecPath") or "").strip()
    inline_materials = payload.get("materials")
    spec_data: dict = {}

    if spec_path:
        if not os.path.exists(spec_path):
            return {"ok": False, "output": "", "error": f"Файл materials_spec.json не найден: {spec_path}"}
        with open(spec_path, "r", encoding="utf-8") as fh:
            spec_data = json.load(fh)
        if not isinstance(spec_data, dict):
            return {"ok": False, "output": "", "error": f"Некорректная структура JSON в {spec_path}"}
        mat_entries = spec_data.get("materials")
    elif isinstance(inline_materials, list):
        mat_entries = inline_materials
    else:
        return {"ok": False, "output": "", "error": "apply_materials_spec требует specPath к materials_spec.json или непустой массив materials."}

    if not isinstance(mat_entries, list) or len(mat_entries) == 0:
        return {"ok": True, "output": "Список материалов в materials_spec.json пуст.", "error": "", "data": {"materialsCount": 0, "materials": []}}

    spec_dir = os.path.dirname(os.path.abspath(spec_path)) if spec_path else ""
    textures_dir = str(payload.get("texturesDir") or "").strip()
    if not textures_dir and spec_dir:
        candidate_tex = os.path.join(spec_dir, "Textures")
        textures_dir = candidate_tex if os.path.isdir(candidate_tex) else spec_dir

    base_search_dirs = [d for d in (textures_dir, spec_dir) if d]
    discovered_tex_files = _find_max_texture_files(textures_dir)
    if not discovered_tex_files and spec_dir and spec_dir != textures_dir:
        discovered_tex_files = _find_max_texture_files(spec_dir)

    source_normal_fmt = str(payload.get("normalFormat") or spec_data.get("normalFormat") or "DirectX").strip()
    if "invertNormalY" in payload:
        flip_normal_green = bool(payload.get("invertNormalY"))
    else:
        flip_normal_green = source_normal_fmt.lower() == "opengl"

    target_name = str(payload.get("target") or "").strip() or None
    assign_to_target = bool(payload.get("assignToTarget", True))
    convert_to_physical = bool(payload.get("convertToPhysical", True))
    target_nodes = _resolve_target_nodes(target_name) if (target_name or assign_to_target) else []

    existing_records = _collect_materials_from_nodes_and_scene(target_name, include_scene_fallback=True)
    by_name: dict[str, dict] = {}
    for rec in existing_records:
        by_name.setdefault(rec["name"].lower(), rec)

    created_count = 0
    updated_count = 0
    applied_list: list[dict] = []

    for idx, entry in enumerate(mat_entries):
        if not isinstance(entry, dict):
            continue
        mat_name = str(entry.get("name") or f"Hub_Mat_{idx + 1}").strip() or f"Hub_Mat_{idx + 1}"
        existing_rec = by_name.get(mat_name.lower())

        phys_mat = None
        is_new = False
        if existing_rec is not None:
            cand_mat = existing_rec["material"]
            if str(rt.classOf(cand_mat)) == "PhysicalMaterial":
                phys_mat = cand_mat
            elif convert_to_physical:
                phys_mat = rt.PhysicalMaterial()
                phys_mat.name = mat_name
                _replace_or_assign_material(existing_rec, phys_mat, target_nodes if assign_to_target else [])
                created_count += 1
                is_new = True
            else:
                phys_mat = cand_mat
        else:
            phys_mat = rt.PhysicalMaterial()
            phys_mat.name = mat_name
            created_count += 1
            is_new = True

        if not is_new:
            updated_count += 1

        # Назначение на целевой узел при явном target или если материал ещё не привязан ни к чему
        if assign_to_target:
            node_override_name = str(entry.get("nodeName") or "").strip()
            entry_nodes = _resolve_target_nodes(node_override_name) if node_override_name else target_nodes
            if len(mat_entries) == 1:
                for nd in entry_nodes:
                    with contextlib.suppress(Exception):
                        if rt.superClassOf(nd) == rt.GeometryClass and (existing_rec is None or _get_mxs_attr(nd, "material", None) is None):
                            nd.material = phys_mat
            elif existing_rec is None and entry_nodes:
                for nd in entry_nodes:
                    with contextlib.suppress(Exception):
                        if rt.superClassOf(nd) == rt.GeometryClass and _get_mxs_attr(nd, "material", None) is None:
                            nd.material = phys_mat

        # PBR-параметры PhysicalMaterial
        base_color = _parse_rgba_to_floats(entry.get("baseColor", entry.get("base_color")), (0.8, 0.8, 0.8, 1.0))
        metallic = max(0.0, min(1.0, _safe_float(entry.get("metallic", entry.get("metalness", 0.0)), 0.0)))
        roughness = max(0.0, min(1.0, _safe_float(entry.get("roughness", 0.5), 0.5)))
        specular = max(0.0, min(1.0, _safe_float(entry.get("specular", 0.5), 0.5)))
        ior_val = max(1.0, _safe_float(entry.get("ior", 1.52), 1.52))
        em_strength = max(0.0, _safe_float(entry.get("emissionStrength", 0.0), 0.0))
        em_color = _parse_rgba_to_floats(entry.get("emissionColor"), (0.0, 0.0, 0.0, 1.0))
        alpha_val = max(0.0, min(1.0, _safe_float(entry.get("alpha", entry.get("cutoutOpacity", 1.0)), 1.0)))
        alpha_mode = str(entry.get("alphaMode") or _classify_max_alpha_mode(mat_name, alpha_val, False)).strip().upper()
        coat_val = max(0.0, min(1.0, _safe_float(entry.get("coatWeight", 0.0), 0.0)))
        sss_val = max(0.0, min(1.0, _safe_float(entry.get("subsurfaceWeight", 0.0), 0.0)))

        _set_mxs_attr(phys_mat, "Base_Color", _floats_to_max_color(base_color))
        _set_mxs_attr(phys_mat, "Roughness", roughness)
        _set_mxs_attr(phys_mat, "roughness_inv", False)
        _set_mxs_attr(phys_mat, "metalness", metallic)
        _set_mxs_attr(phys_mat, "reflectivity", specular)
        _set_mxs_attr(phys_mat, "IOR", ior_val)
        _set_mxs_attr(phys_mat, "emit_color", _floats_to_max_color(em_color))
        _set_mxs_attr(phys_mat, "emission", em_strength)
        if coat_val > 0.0:
            _set_mxs_attr(phys_mat, "coat_weight", coat_val)
        if sss_val > 0.0:
            _set_mxs_attr(phys_mat, "subsurface_weight", sss_val)

        if alpha_mode == "BLEND":
            _set_mxs_attr(phys_mat, "transparency", max(0.0, min(1.0, 1.0 - alpha_val)))
        else:
            _set_mxs_attr(phys_mat, "transparency", 0.0)

        # Разрешение текстур (явные из textures dict -> автопоиск _D / _N / _ORM / _R / _M / _Opacity в texturesDir)
        tex_dict = entry.get("textures") if isinstance(entry.get("textures"), dict) else {}

        diffuse_path = _resolve_tex_candidate_path(
            tex_dict.get("diffuse") or tex_dict.get("albedo") or tex_dict.get("baseColor"),
            base_search_dirs,
        ) or _match_max_texture_for_material(discovered_tex_files, mat_name, ("_d", "_albedo", "_basecolor", "_diffuse", "_color"))

        normal_path = _resolve_tex_candidate_path(
            tex_dict.get("normal") or tex_dict.get("normalMap"),
            base_search_dirs,
        ) or _match_max_texture_for_material(discovered_tex_files, mat_name, ("_n", "_normal", "_nm", "_nrm"))

        bump_path = "" if normal_path else (
            _resolve_tex_candidate_path(tex_dict.get("bump"), base_search_dirs)
            or _match_max_texture_for_material(discovered_tex_files, mat_name, ("_b", "_bump", "_height"))
        )

        orm_path = _resolve_tex_candidate_path(
            tex_dict.get("orm") or tex_dict.get("maskMap") or tex_dict.get("packed"),
            base_search_dirs,
        ) or _match_max_texture_for_material(discovered_tex_files, mat_name, ("_orm", "_mra", "_maskmap"))

        rough_path = _resolve_tex_candidate_path(
            tex_dict.get("roughness"),
            base_search_dirs,
        ) or _match_max_texture_for_material(discovered_tex_files, mat_name, ("_r", "_roughness", "_rough"))

        metal_path = _resolve_tex_candidate_path(
            tex_dict.get("metallic") or tex_dict.get("metalness"),
            base_search_dirs,
        ) or _match_max_texture_for_material(discovered_tex_files, mat_name, ("_m", "_metallic", "_metalness", "_metal"))

        opacity_path = _resolve_tex_candidate_path(
            tex_dict.get("opacity") or tex_dict.get("cutout") or tex_dict.get("alpha"),
            base_search_dirs,
        ) or _match_max_texture_for_material(discovered_tex_files, mat_name, ("_opacity", "_alpha", "_cutout"))

        emission_path = _resolve_tex_candidate_path(
            tex_dict.get("emission") or tex_dict.get("emissive"),
            base_search_dirs,
        ) or _match_max_texture_for_material(discovered_tex_files, mat_name, ("_e", "_emissive", "_emission"))

        applied_maps: dict[str, str] = {}

        if diffuse_path:
            bmp_d = _create_max_bitmap_tex(diffuse_path, is_data=False)
            if bmp_d is not None and _set_mxs_attr(phys_mat, "base_color_map", bmp_d):
                applied_maps["diffuse"] = diffuse_path

        if normal_path:
            bmp_n = _create_max_bitmap_tex(normal_path, is_data=True)
            if bmp_n is not None:
                nb = _wrap_normal_bump(bmp_n, mult=1.0, flip_green=flip_normal_green)
                if _set_mxs_attr(phys_mat, "bump_map", nb):
                    _set_mxs_attr(phys_mat, "bump_map_amt", 1.0)
                    applied_maps["normal"] = normal_path
        elif bump_path:
            bmp_b = _create_max_bitmap_tex(bump_path, is_data=True)
            if bmp_b is not None and _set_mxs_attr(phys_mat, "bump_map", bmp_b):
                _set_mxs_attr(phys_mat, "bump_map_amt", 0.3)
                applied_maps["bump"] = bump_path

        if orm_path:
            bmp_orm = _create_max_bitmap_tex(orm_path, is_data=True)
            if bmp_orm is not None:
                if not rough_path:
                    r_node = _wrap_orm_channel(bmp_orm, 1, "Roughness_G")
                    if _set_mxs_attr(phys_mat, "roughness_map", r_node):
                        applied_maps["orm"] = orm_path
                        applied_maps["roughness"] = orm_path
                if not metal_path:
                    m_node = _wrap_orm_channel(bmp_orm, 2, "Metallic_B")
                    if _set_mxs_attr(phys_mat, "metalness_map", m_node):
                        applied_maps["orm"] = orm_path
                        applied_maps["metallic"] = orm_path

        if rough_path:
            bmp_r = _create_max_bitmap_tex(rough_path, is_data=True)
            if bmp_r is not None and _set_mxs_attr(phys_mat, "roughness_map", bmp_r):
                applied_maps["roughness"] = rough_path

        if metal_path:
            bmp_m = _create_max_bitmap_tex(metal_path, is_data=True)
            if bmp_m is not None and _set_mxs_attr(phys_mat, "metalness_map", bmp_m):
                applied_maps["metallic"] = metal_path

        if opacity_path:
            bmp_o = _create_max_bitmap_tex(opacity_path, is_data=True)
            if bmp_o is not None and _set_mxs_attr(phys_mat, "cutout_map", bmp_o):
                applied_maps["opacity"] = opacity_path

        if emission_path:
            bmp_e = _create_max_bitmap_tex(emission_path, is_data=False)
            if bmp_e is not None and _set_mxs_attr(phys_mat, "emit_color_map", bmp_e):
                if em_strength <= 0.0:
                    _set_mxs_attr(phys_mat, "emission", 1.0)
                applied_maps["emission"] = emission_path

        with contextlib.suppress(Exception):
            rt.showTextureMap(phys_mat, True)

        applied_list.append({
            "name": str(_get_mxs_attr(phys_mat, "name", mat_name)),
            "className": str(rt.classOf(phys_mat)),
            "created": is_new,
            "roughness": roughness,
            "metallic": metallic,
            "alphaMode": alpha_mode,
            "flipNormalGreen": flip_normal_green,
            "appliedMaps": applied_maps,
        })

    rt.redrawViews()
    return {
        "ok": True,
        "output": (
            f"Применена PBR-спецификация PhysicalMaterial в 3ds Max: "
            f"всего={len(applied_list)} (создано={created_count}, обновлено={updated_count})."
        ),
        "error": "",
        "data": {
            "specPath": spec_path.replace("\\", "/") if spec_path else "",
            "texturesDir": textures_dir.replace("\\", "/") if textures_dir else "",
            "normalFormatInput": source_normal_fmt,
            "flipNormalGreen": flip_normal_green,
            "materialsCount": len(applied_list),
            "createdCount": created_count,
            "updatedCount": updated_count,
            "materials": applied_list,
        },
    }


def _extract_materials_spec(payload: dict) -> dict:
    target_name = str(payload.get("target") or "").strip() or None
    slot_pattern = str(payload.get("slotPattern") or payload.get("filter") or "").strip()
    include_all = bool(payload.get("includeAllSceneMaterials", True))

    records = _collect_materials_from_nodes_and_scene(target_name, include_scene_fallback=include_all)
    specs: list[dict] = []
    unique_textures: list[str] = []

    def _reg_tex(path: str) -> str:
        clean = str(path or "").strip().replace("\\", "/")
        if clean and clean not in unique_textures:
            unique_textures.append(clean)
        return clean

    for slot_idx, rec in enumerate(records):
        mat = rec["material"]
        mat_name = rec["name"]
        if slot_pattern and not fnmatch.fnmatch(mat_name.lower(), slot_pattern.lower()):
            continue

        cls_name = ""
        with contextlib.suppress(Exception):
            cls_name = str(rt.classOf(mat))
        is_physical = "physical" in cls_name.lower()

        if is_physical:
            transparency = max(0.0, min(1.0, _safe_float(_get_mxs_attr(mat, "transparency", 0.0), 0.0)))
            alpha_val = round(1.0 - transparency, 4)
            base_color = _max_color_to_rgba(_get_mxs_attr(mat, "Base_Color", None), alpha=alpha_val)
            roughness = round(max(0.0, min(1.0, _safe_float(_get_mxs_attr(mat, "Roughness", 0.5), 0.5))), 4)
            if bool(_get_mxs_attr(mat, "roughness_inv", False)):
                roughness = round(1.0 - roughness, 4)
            metallic = round(max(0.0, min(1.0, _safe_float(_get_mxs_attr(mat, "metalness", 0.0), 0.0))), 4)
            specular = round(max(0.0, min(1.0, _safe_float(_get_mxs_attr(mat, "reflectivity", 0.5), 0.5))), 4)
            ior_val = round(max(1.0, _safe_float(_get_mxs_attr(mat, "IOR", 1.52), 1.52)), 4)
            em_strength = round(max(0.0, _safe_float(_get_mxs_attr(mat, "emission", 0.0), 0.0)), 4)
            em_color = _max_color_to_rgba(_get_mxs_attr(mat, "emit_color", None), alpha=1.0)
            coat_val = round(max(0.0, min(1.0, _safe_float(_get_mxs_attr(mat, "coat_weight", 0.0), 0.0))), 4)
            sss_val = round(max(0.0, min(1.0, _safe_float(_get_mxs_attr(mat, "subsurface_weight", 0.0), 0.0))), 4)

            diff_tex, _ = _unwrap_max_tex_path(_get_mxs_attr(mat, "base_color_map", None))
            rough_tex, _ = _unwrap_max_tex_path(_get_mxs_attr(mat, "roughness_map", None))
            metal_tex, _ = _unwrap_max_tex_path(_get_mxs_attr(mat, "metalness_map", None))
            bump_raw_tex, is_norm_bump = _unwrap_max_tex_path(_get_mxs_attr(mat, "bump_map", None))
            opac_tex, _ = _unwrap_max_tex_path(_get_mxs_attr(mat, "cutout_map", None))
            emit_tex, _ = _unwrap_max_tex_path(_get_mxs_attr(mat, "emit_color_map", None))
        else:
            # Graceful fallback для Standardmaterial / импортированных FBX-материалов
            opac_pct = max(0.0, min(100.0, _safe_float(_get_mxs_attr(mat, "opacity", 100.0), 100.0)))
            alpha_val = round(opac_pct / 100.0, 4)
            base_color = _max_color_to_rgba(_get_mxs_attr(mat, "diffuse", None), alpha=alpha_val)
            gloss = max(0.0, min(100.0, _safe_float(_get_mxs_attr(mat, "glossiness", 50.0), 50.0)))
            roughness = round(max(0.0, min(1.0, 1.0 - (gloss / 100.0))), 4)
            spec_lvl = max(0.0, _safe_float(_get_mxs_attr(mat, "specularLevel", 50.0), 50.0))
            specular = round(max(0.0, min(1.0, spec_lvl / 100.0)), 4)
            metallic = 0.0
            ior_val = round(max(1.0, _safe_float(_get_mxs_attr(mat, "ior", 1.5), 1.5)), 4)
            em_amt = max(0.0, _safe_float(_get_mxs_attr(mat, "selfIllumAmount", 0.0), 0.0)) / 100.0
            em_strength = round(em_amt, 4)
            em_color = _max_color_to_rgba(_get_mxs_attr(mat, "selfIllumColor", None), alpha=1.0)
            coat_val = 0.0
            sss_val = 0.0

            diff_tex, _ = _unwrap_max_tex_path(_get_mxs_attr(mat, "diffuseMap", None))
            rough_tex, _ = _unwrap_max_tex_path(_get_mxs_attr(mat, "glossinessMap", None))
            metal_tex, _ = _unwrap_max_tex_path(_get_mxs_attr(mat, "reflectionMap", None))
            bump_raw_tex, is_norm_bump = _unwrap_max_tex_path(_get_mxs_attr(mat, "bumpMap", None))
            opac_tex, _ = _unwrap_max_tex_path(_get_mxs_attr(mat, "opacityMap", None))
            emit_tex, _ = _unwrap_max_tex_path(_get_mxs_attr(mat, "selfIllumMap", None))

        normal_tex = ""
        bump_tex = ""
        if bump_raw_tex:
            bump_stem = os.path.splitext(os.path.basename(bump_raw_tex))[0].lower()
            if is_norm_bump or bump_stem.endswith(("_n", "_normal", "_nm", "_nrm")):
                normal_tex = bump_raw_tex
            else:
                bump_tex = bump_raw_tex

        orm_tex = ""
        for cand in (rough_tex, metal_tex):
            if cand and any(tag in os.path.basename(cand).lower() for tag in ("_orm", "_mra", "_maskmap")):
                orm_tex = cand
                break

        diff_tex = _reg_tex(diff_tex)
        rough_tex = _reg_tex(rough_tex)
        metal_tex = _reg_tex(metal_tex)
        normal_tex = _reg_tex(normal_tex)
        bump_tex = _reg_tex(bump_tex)
        opac_tex = _reg_tex(opac_tex)
        emit_tex = _reg_tex(emit_tex)
        orm_tex = _reg_tex(orm_tex)

        alpha_mode = _classify_max_alpha_mode(mat_name, alpha_val, bool(opac_tex))
        node_names = [str(_get_mxs_attr(nd, "name", "")) for nd in rec.get("nodes", []) if _get_mxs_attr(nd, "name", None)]

        textures_block = {
            "diffuse": diff_tex,
            "roughness": rough_tex,
            "metallic": metal_tex,
            "normal": normal_tex,
            "bump": bump_tex,
            "opacity": opac_tex,
            "emission": emit_tex,
        }
        if orm_tex:
            textures_block["orm"] = orm_tex

        specs.append({
            "name": mat_name,
            "className": cls_name,
            "nodeName": node_names[0] if node_names else "",
            "nodes": node_names,
            "slotIndex": rec["multiRef"][1] if rec.get("multiRef") is not None else slot_idx,
            "baseColor": base_color,
            "metallic": metallic,
            "roughness": roughness,
            "specular": specular,
            "ior": ior_val,
            "emissionColor": em_color,
            "emissionStrength": em_strength,
            "subsurfaceWeight": sss_val,
            "coatWeight": coat_val,
            "alpha": alpha_val,
            "cutoutOpacity": alpha_val,
            "alphaMode": alpha_mode,
            "textures": textures_block,
        })

    result_data = {
        "schema": 1,
        "sourceStation": "3ds_max",
        "normalFormat": "DirectX",
        "coordinateSystem": {
            "upAxis": "+Z",
            "forwardAxis": "-Y",
            "unitScaleCm": round(_max_to_cm_factor(), 4),
        },
        "materialsCount": len(specs),
        "textureFilesCount": len(unique_textures),
        "textureFiles": unique_textures,
        "specPath": "",
        "materials": specs,
    }

    raw_out = str(payload.get("path") or payload.get("outputPath") or payload.get("specPath") or "").strip()
    if not raw_out and payload.get("outputDir"):
        out_dir = str(payload.get("outputDir")).strip().rstrip("\\/")
        if out_dir:
            raw_out = os.path.join(out_dir, "materials_spec.json")

    if raw_out:
        norm_out = os.path.abspath(raw_out).replace("\\", "/")
        os.makedirs(os.path.dirname(norm_out), exist_ok=True)
        with open(norm_out, "w", encoding="utf-8") as fh:
            json.dump(result_data, fh, ensure_ascii=False, indent=2)
        result_data["specPath"] = norm_out

    return {
        "ok": True,
        "output": (
            f"Извлечена спецификация материалов 3ds Max: слотов={len(specs)}, "
            f"текстур={len(unique_textures)}"
            + (f" ({result_data['specPath']})" if result_data["specPath"] else "")
            + "."
        ),
        "error": "",
        "data": result_data,
    }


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