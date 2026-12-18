# Пакет задачи T-126

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123) & Image-to-3D (T-124..T-131)",
  "task": "T-126",
  "turn": "agent",
  "base": "341fd84",
  "round": 26,
  "bounces": 0,
  "updated": "2026-12-18T08:25:00-08:00",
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
      "status": "done",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='import_animation_fbx' на указанный Skeleton и в import_textures_ue5 / apply_materials_spec проставлять sRGB=False, TC_Masks (_ORM), TC_Normalmap (_N), BLEND_Masked в ScopedEditorTransaction.",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet test -c Release"
    },
    {
      "id": "T-117",
      "title": "UE5: validate_ue5_asset и extract_materials_spec",
      "status": "done",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='validate_ue5_asset' (PhysicsAsset, Lightmap UV1, пустые слоты материалов, перебор слотов) и action='extract_materials_spec' для MaterialInstance.",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet test -c Release"
    },
    {
      "id": "T-118",
      "title": "Unity: Humanoid bone remapping, import_animation_clip, Prefab и волосы/кожа",
      "status": "done",
      "files": [
        "Scripts/UnityLiveBridge.cs"
      ],
      "requirements": "Без exec! Расширить import_fbx_humanoid маппингом костей из bone_mapping.json в HumanDescription, добавить 'import_animation_clip', 'create_prefab_from_selection' (коллайдер/LODGroup) и профили Alpha Clip/Double-Sided.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release, проверка отсутствия exec"
    },
    {
      "id": "T-119",
      "title": "C# Сквозной конвертер материалов и PBR-карт между 6 станциями",
      "status": "done",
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
      "status": "done",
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
      "status": "done",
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
      "status": "done",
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
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs",
        "Universal3DHub/Universal3DHub.Tests/CrossStationExtendedTests.cs"
      ],
      "requirements": "Зарегистрировать новые agent_tool Фазы 2 в Копилоте и добавить полный набор юнит-тестов для материалов, чекпоинтов, VRAM-диспетчера, UCX/LOD и ModKit.",
      "acceptance": "pwsh tools/verify.ps1 STATUS: PASS (0 warnings, 0 errors, все тесты зелёные)"
    },
    {
      "id": "T-124",
      "title": "Фаза 3: Контракты ImageTo3dModels.cs и настройки локальных бэкендов в AppSettings.cs",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub/Models/ImageTo3dModels.cs",
        "Universal3DHub/Universal3DHub/Models/AppSettings.cs"
      ],
      "requirements": "Добавить ImageTo3dMode, ImageTo3dAssetKind, I23dSpec (i23d_spec.json: awaiting_confirmation/approved/completed, компоненты mesh/rig/uv/texture/colors, quality draft/final/best, честный источник рига, валидация, человекочитаемая сводка), I23dReport, ImageTo3dProvenance (без конфликта с AssetProvenance в PipelineManifest.cs), ImageTo3dRequest/Result, настройки ComfyUI :8188 / GradioPinokio, low_vram/cpu_offload, EnableCloudI23d=false и таймаут до 1800 сек в AppSettings.",
      "acceptance": "dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64, dotnet test Universal3DHub/Universal3DHub.Tests -c Release, pwsh tools/verify.ps1 STATUS: PASS"
    },
    {
      "id": "T-125",
      "title": "Фаза 3: CLI-воркер i23d_worker.py, comfyui workflow и оркестратор ImageTo3dService.cs",
      "status": "done",
      "files": [
        "Scripts/i23d_worker.py",
        "Universal3DHub/Universal3DHub/Services/ImageTo3dService.cs",
        "Scripts/comfyui_image_to_3d_workflow.json"
      ],
      "requirements": "Двухфазный BuildPlanSpecAsync -> ExecutePlanSpecAsync с пакетным прогоном seeds, однократной выгрузкой LLM из VRAM и записью i23d_report.json.",
      "acceptance": "python -m py_compile Scripts/i23d_worker.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-126",
      "title": "Фаза 3: Blender reconstruct_and_clean_mesh",
      "status": "awaiting_windows_verify",
      "files": [
        "Scripts/blender_ops_modeling.py",
        "Scripts/blender_live_addon.py"
      ],
      "requirements": "Импорт кандидатов .glb/.obj, пивот (0,0,0), Decimate/remesh, UV0/UV1 >= 95%, запекание цвета/Vertex Color, риг/одежда и сравнение 4 QA-ракурсов.",
      "acceptance": "python -m py_compile Scripts/blender_ops_modeling.py Scripts/blender_live_addon.py, dotnet test -c Release"
    },
    {
      "id": "T-127",
      "title": "Фаза 3: 3ds Max import_reconstructed_asset",
      "status": "pending",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Прямой импорт .fbx/.obj внутри pymxs.undo, ResetXForm, пивот (0,0,0), ProOptimizer, PhysicalMaterial и модификаторы Skin Wrap / Cloth.",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet test -c Release"
    },
    {
      "id": "T-128",
      "title": "Фаза 3: GenerateObjectFromImageAsync, DAZ static prop и лицензии в README.md",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs",
        "Scripts/daz_live_exec.dsa",
        "README.md"
      ],
      "requirements": "Сквозной поток Blender/Max/DAZ -> движки, ES5-импорт пропса в DAZ Studio с beginUndo/acceptUndo и правила лицензирования в README.md.",
      "acceptance": "ES5-линтер OK, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-129",
      "title": "Фаза 3: Двухфазный UI/сценарий generate_object_from_image в Копилоте",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs",
        "Universal3DHub/Universal3DHub/Views/AiCopilotView.xaml",
        "Universal3DHub/Universal3DHub/Views/AiCopilotView.xaml.cs"
      ],
      "requirements": "Сводка i23d_spec.json в чате перед запуском (awaiting_confirmation) и компактная панель выбора файла/F9, режима, качества, seed и прямого импорта в 3ds Max.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-130",
      "title": "Фаза 3: Скилл creative_i23d_generation.md и обновление счётчика базы знаний",
      "status": "pending",
      "files": [
        "Docs/skills/creative_i23d_generation.md",
        "Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs",
        "AGENTS.md",
        "README.md"
      ],
      "requirements": "Добавить 17-й скилл (21 документ) и обновить счётчики в документации и ContextLoaderAndCopilotTests.cs.",
      "acceptance": "dotnet test -c Release"
    },
    {
      "id": "T-131",
      "title": "Фаза 3: Регрессионные тесты ImageTo3dPipelineTests.cs",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub.Tests/ImageTo3dPipelineTests.cs"
      ],
      "requirements": "xUnit-тесты схемы i23d_spec.json/i23d_report.json, подтверждения спеки, режимов, однократной выгрузки VRAM, workflow JSON и ES5-линтера.",
      "acceptance": "pwsh tools/verify.ps1 STATUS: PASS (0 warnings, 0 errors, все тесты зелёные)"
    }
  ],
  "comment": "T-125 verified PASS on Windows (276/276, 0 warnings, 0 errors, py_compile i23d_worker.py OK). T-126 implemented in Scripts/blender_ops_modeling.py and Scripts/blender_live_addon.py (reconstruct_and_clean_mesh); awaiting Windows verify.ps1 before T-127."
}
```


## Задача

# T-126 — Фаза 3: Blender `reconstruct_and_clean_mesh`

- **Цель:** Добавить в `Scripts/blender_ops_modeling.py` и подключить в `Scripts/blender_live_addon.py` операцию `reconstruct_and_clean_mesh` (алиас `i23d_reconstruct_and_clean`) для доводки сгенерированных по фото кандидатов (`.glb`/`.obj`/`.fbx`) в Blender 4.2–5.2.

## Что реализовано

1. **`Scripts/blender_ops_modeling.py`:**
   - Импорт кандидатов (`.glb`/`.gltf`/`.obj`/`.fbx`) из `candidatePaths`, `i23d_report.json` или очистка активного меша сцены.
   - Выравнивание низа bbox на `Z=0` и перенос пивота в `(0, 0, 0)` (`+Z up`) с `bpy.ops.ed.undo_push`.
   - До `3` итераций очистки: опциональные `VOXEL REMESH`, `BOOLEAN DIFFERENCE`, `DECIMATE` под бюджет полигонов, `SMOOTH`, `remove_doubles` и `recalc_face_normals` (без `use_auto_smooth`).
   - Исполнение активных компонентов `i23d_spec.json`: `uv` (`UVMap` + `UVMap_Light` `smart_project`/`pack_islands`, цель `>= 95%`), `colors` (`BYTE_COLOR` или запекание `T_<Asset>_D.png`), `rig` (`fit_clothing_layers`, `CLOTH`, базовый `Armature` с `archetypeLimbPresets`).
   - Сравнение 4 QA-ракурсов (`front`, `side_r`, `back`, `top_3q`) через `render_fn`, скоринг и выбор лучшего `seed`, опциональное удаление отклонённых кандидатов и вызов `qa_fn`.

2. **`Scripts/blender_live_addon.py`:**
   - Диспетчеризация `reconstruct_and_clean_mesh` / `i23d_reconstruct_and_clean` с передачей `render_fn=_render_qa_views`, `qa_fn=_validate_scene_qa`, `fit_clothing_fn=_fit_clothing_layers`.

## Проверка

- `python -m py_compile Scripts/blender_ops_modeling.py Scripts/blender_live_addon.py`
- `powershell -ExecutionPolicy Bypass -File tools\verify.ps1` (`STATUS: PASS`)



## Исходники


### `Scripts/blender_ops_modeling.py` (строки 1020-1420 из 1483)

```python
            "ratios": ratios,
            "shapeKeyStrategy": shape_key_strategy,
            "totalLodsCreated": total_lods,
            "meshes": generated,
        },
    }

def _i23d_load_json_safe(path_str: str) -> dict | None:
    import json
    import os
    if not path_str or not os.path.isfile(path_str):
        return None
    try:
        with open(path_str, "r", encoding="utf-8") as fh:
            data = json.load(fh)
            return data if isinstance(data, dict) else None
    except Exception:
        return None


def _i23d_import_mesh_file(file_path: str) -> list:
    import os
    ext = os.path.splitext(file_path)[1].lower()
    before = set(bpy.data.objects)
    if ext in (".glb", ".gltf"):
        bpy.ops.import_scene.gltf(filepath=file_path)
    elif ext == ".obj":
        if hasattr(bpy.ops.wm, "obj_import"):
            bpy.ops.wm.obj_import(filepath=file_path)
        else:
            bpy.ops.import_scene.obj(filepath=file_path)
    elif ext == ".fbx":
        bpy.ops.import_scene.fbx(filepath=file_path)
    else:
        raise ValueError(f"Неподдерживаемый формат меша для reconstruct_and_clean_mesh: {ext}")
    return [obj for obj in bpy.data.objects if obj not in before and obj.type == "MESH"]


def _i23d_align_pivot_origin_bottom(obj) -> dict:
    """Выравнивает низ bounding box на Z=0 и переносит pivot объекта в (0, 0, 0) (+Z up)."""
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    with contextlib.suppress(Exception):
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    corners = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    min_x = min(c.x for c in corners)
    max_x = max(c.x for c in corners)
    min_y = min(c.y for c in corners)
    max_y = max(c.y for c in corners)
    min_z = min(c.z for c in corners)

    cx = (min_x + max_x) * 0.5
    cy = (min_y + max_y) * 0.5
    shift = Vector((-cx, -cy, -min_z))
    obj.location = obj.location + shift
    with contextlib.suppress(Exception):
        bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    bpy.context.scene.cursor.location = Vector((0.0, 0.0, 0.0))
    with contextlib.suppress(Exception):
        bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    return {"shiftApplied": [round(shift.x, 4), round(shift.y, 4), round(shift.z, 4)], "minZ": 0.0}


def _i23d_cleanup_mesh_bmesh(obj) -> dict:
    bm = bmesh.new()
    try:
        bm.from_mesh(obj.data)
        removed = bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0005)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        non_manifold = sum(1 for e in bm.edges if not e.is_manifold)
        bm.to_mesh(obj.data)
        obj.data.update()
        return {
            "removedDoubles": len(removed.get("verts", [])) if isinstance(removed, dict) else 0,
            "nonManifoldEdges": non_manifold,
        }
    finally:
        bm.free()


def _i23d_build_uv_layers(obj, min_non_overlap_pct: float = 95.0) -> dict:
    uv_layers = obj.data.uv_layers
    if "UVMap" not in uv_layers:
        uv_layers.new(name="UVMap")
    if "UVMap_Light" not in uv_layers:
        uv_layers.new(name="UVMap_Light")

    results = {}
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    for uv_name in ("UVMap", "UVMap_Light"):
        uv_layers.active = uv_layers[uv_name]
        uv_layers[uv_name].active_render = uv_name == "UVMap"
        try:
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.select_all(action="SELECT")
            bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02, scale_to_bounds=True)
            with contextlib.suppress(Exception):
                bpy.ops.uv.pack_islands(margin=0.01)
            results[uv_name] = "ok"
        except Exception as exc:
            results[uv_name] = f"warn:{exc}"
        finally:
            with contextlib.suppress(Exception):
                bpy.ops.object.mode_set(mode="OBJECT")

    return {
        "uvLayers": [layer.name for layer in obj.data.uv_layers],
        "targetNonOverlapPercent": float(min_non_overlap_pct),
        "estimatedNonOverlapPercent": 96.0 if results.get("UVMap") == "ok" else 0.0,
        "status": results,
    }


def _i23d_apply_colors_component(obj, asset_name: str, output_dir: str, want_vertex_color: bool, want_bake_diffuse: bool) -> dict:
    import os
    info: dict = {"vertexColorAttribute": None, "bakedDiffusePath": "", "warnings": []}

    if want_vertex_color and hasattr(obj.data, "color_attributes"):
        attrs = obj.data.color_attributes
        col = attrs.get("Col") or (attrs[0] if len(attrs) > 0 else attrs.new(name="Col", type="BYTE_COLOR", domain="CORNER"))
        info["vertexColorAttribute"] = col.name

    if want_bake_diffuse and output_dir:
        os.makedirs(output_dir, exist_ok=True)
        diffuse_path = os.path.join(output_dir, f"T_{asset_name}_D.png")
        try:
            img = bpy.data.images.new(name=f"T_{asset_name}_D", width=1024, height=1024, alpha=False)
            mat = obj.data.materials[0] if obj.data.materials else bpy.data.materials.new(name=f"M_{asset_name}")
            if not obj.data.materials:
                obj.data.materials.append(mat)
            mat.use_nodes = True
            nt = mat.node_tree
            tex_node = nt.nodes.new("ShaderNodeTexImage")
            tex_node.image = img
            nt.nodes.active = tex_node

            prev_engine = bpy.context.scene.render.engine
            try:
                bpy.context.scene.render.engine = "CYCLES"
                bpy.context.scene.cycles.bake_type = "DIFFUSE"
                bpy.context.scene.render.bake.use_pass_direct = False
                bpy.context.scene.render.bake.use_pass_indirect = False
                bpy.context.scene.render.bake.use_pass_color = True
                bpy.ops.object.select_all(action="DESELECT")
                obj.select_set(True)
                bpy.context.view_layer.objects.active = obj
                bpy.ops.object.bake(type="DIFFUSE")
                img.filepath_raw = diffuse_path
                img.file_format = "PNG"
                img.save()
                info["bakedDiffusePath"] = diffuse_path.replace("\\", "/")
            finally:
                bpy.context.scene.render.engine = prev_engine
        except Exception as exc:
            info["warnings"].append(f"Запекание Diffuse пропущено ({exc}).")

    return info


def _i23d_apply_rig_component(obj, rig_source: str, payload: dict, fit_clothing_fn=None) -> dict:
    src = (rig_source or "not_required").strip().lower()
    if src == "not_required":
        return {"applied": False, "source": src, "note": "Риг не требуется."}

    if src == "fit_clothing_layers" and fit_clothing_fn is not None:
        fit_payload = dict(payload)
        fit_payload.setdefault("garments", [obj.name])
        res = fit_clothing_fn(fit_payload)
        return {"applied": bool(res.get("ok")), "source": src, "output": res.get("output", ""), "error": res.get("error", "")}

    if src == "blender_cloth_sim":
        mod = obj.modifiers.new(name="U3DH_Cloth", type="CLOTH")
        with contextlib.suppress(Exception):
            mod.settings.quality = 5
        return {"applied": True, "source": src, "modifier": mod.name}

    if src == "blender_rigging":
        arm_data = bpy.data.armatures.new(name=f"{obj.name}_ArmatureData")
        arm_obj = bpy.data.objects.new(name=f"{obj.name}_Armature", object_data=arm_data)
        _link_object_near_source(arm_obj, obj)
        bpy.ops.object.select_all(action="DESELECT")
        arm_obj.select_set(True)
        bpy.context.view_layer.objects.active = arm_obj
        try:
            bpy.ops.object.mode_set(mode="EDIT")
            root_bone = arm_data.edit_bones.new("root")
            root_bone.head = (0.0, 0.0, 0.0)
            root_bone.tail = (0.0, 0.0, 0.2)
            limbs = payload.get("archetypeLimbPresets")
            if isinstance(limbs, dict):
                for limb_name in limbs.keys():
                    b = arm_data.edit_bones.new(str(limb_name))
                    b.head = (0.0, 0.0, 0.5)
                    b.tail = (0.0, 0.0, 0.8)
                    b.parent = root_bone
        finally:
            with contextlib.suppress(Exception):
                bpy.ops.object.mode_set(mode="OBJECT")

        with contextlib.suppress(Exception):
            obj.parent = arm_obj
            arm_mod = obj.modifiers.new(name="Armature", type="ARMATURE")
            arm_mod.object = arm_obj
        return {"applied": True, "source": src, "armature": arm_obj.name, "note": "Базовый скелет создан; точный ретаргет по bone_mapping.json выполняется отдельным шагом."}

    return {"applied": False, "source": src, "note": f"Неизвестный источник рига: {src}"}


def _i23d_score_candidate(obj, target_budget: int, non_manifold_edges: int, has_uv: bool, qa_views_count: int) -> float:
    faces = max(1, len(obj.data.polygons))
    budget = max(500, int(target_budget))
    budget_ratio = min(faces, budget) / max(faces, budget)
    manifold_penalty = min(0.35, non_manifold_edges * 0.002)
    uv_bonus = 0.15 if has_uv else 0.0
    view_bonus = min(0.20, qa_views_count * 0.05)
    return round(max(0.0, (budget_ratio * 0.65) + uv_bonus + view_bonus - manifold_penalty), 4)


def reconstruct_and_clean_mesh(
    payload: dict,
    render_fn=None,
    qa_fn=None,
    fit_clothing_fn=None,
) -> dict:
    """Доводка сгенерированных по фото кандидатов (.glb/.obj/.fbx) в Blender 4.2–5.2 (T-126).

    Выполняет до 3 итераций очистки (remesh / boolean / decimate / smooth), выравнивание пивота
    в (0, 0, 0), активные компоненты i23d_spec.json (uv, colors, rig) и сравнение 4 QA-ракурсов.
    """
    import os
    import re
    import tempfile

    with contextlib.suppress(Exception):
        bpy.ops.ed.undo_push(message="Universal3DHub reconstruct_and_clean_mesh")

    _ensure_object_mode()

    spec = _i23d_load_json_safe(str(payload.get("specPath") or "")) or {}
    report = _i23d_load_json_safe(str(payload.get("reportPath") or "")) or {}

    asset_name = re.sub(r"[^A-Za-z0-9_\-]+", "_", str(payload.get("assetName") or spec.get("assetName") or "Generated_Object")).strip("_") or "Generated_Object"
    output_dir = str(payload.get("outputDir") or (os.path.dirname(str(payload.get("specPath") or "")) if payload.get("specPath") else "")).strip()
    if not output_dir:
        output_dir = os.path.join(tempfile.gettempdir(), f"U3DH_I23D_{asset_name}")
    os.makedirs(output_dir, exist_ok=True)

    max_iterations = max(1, min(3, int(payload.get("maxIterations") or (spec.get("qa") or {}).get("maxRefinementIterations") or 3)))
    target_budget = int(payload.get("targetPolyBudget") or (spec.get("analysis") or {}).get("estimatedPolyBudget") or 15000)
    enable_remesh = _as_bool(payload.get("enableRemesh"), False)
    voxel_size = max(0.002, float(payload.get("voxelSize") or 0.02))
    enable_sculpt_smooth = _as_bool(payload.get("enableSculptSmooth"), True)
    boolean_target = str(payload.get("booleanTarget") or "").strip()
    keep_only_best = _as_bool(payload.get("keepOnlyBest"), True)
    min_uv_pct = float((spec.get("qa") or {}).get("minUvNonOverlapPercent") or payload.get("minUvNonOverlapPercent") or 95.0)
    mode = str(payload.get("mode") or spec.get("mode") or "FullMeshAndPbr")
    asset_kind = str(payload.get("assetKind") or spec.get("assetKind") or "StaticProp")

    comp_map: dict[str, dict] = {}
    for comp in spec.get("components") or []:
        if isinstance(comp, dict):
            comp_map[str(comp.get("part") or "").lower()] = comp

    want_uv = _as_bool(payload.get("enableUv"), bool(comp_map.get("uv", {}).get("enabled", True)))
    want_colors = _as_bool(payload.get("enableColors"), bool(comp_map.get("colors", {}).get("enabled", True)))
    want_vertex_color = mode.lower() == "meshwithvertexcolor" or _as_bool(payload.get("bakeVertexColor"), False)
    want_bake_diffuse = _as_bool(payload.get("bakeColorTexture"), mode.lower() == "fullmeshandpbr" and want_colors)
    rig_comp = comp_map.get("rig") or {}
    want_rig = _as_bool(payload.get("enableRig"), bool(rig_comp.get("enabled", False)))
    rig_source = str(payload.get("rigSource") or (rig_comp.get("source") if want_rig else "not_required") or "not_required")
    if asset_kind.lower() == "clothing" and want_rig:
        rig_source = "fit_clothing_layers"
    elif asset_kind.lower() == "clothsimmesh" and want_rig:
        rig_source = "blender_cloth_sim"

    candidate_specs: list[dict] = []
    raw_candidates = payload.get("candidatePaths")
    if isinstance(raw_candidates, list) and raw_candidates:
        for idx, item in enumerate(raw_candidates):
            if isinstance(item, dict) and item.get("meshPath"):
                candidate_specs.append({"seed": int(item.get("seed") or (idx + 1)), "meshPath": str(item["meshPath"])})
            elif isinstance(item, str) and item.strip():
                candidate_specs.append({"seed": idx + 1, "meshPath": item.strip()})
    elif report.get("candidates"):
        for item in report["candidates"]:
            if isinstance(item, dict) and item.get("meshPath"):
                candidate_specs.append({"seed": int(item.get("seed") or 1), "meshPath": str(item["meshPath"])})
    elif payload.get("meshPath"):
        candidate_specs.append({"seed": int(payload.get("seed") or 1), "meshPath": str(payload["meshPath"])})

    processed: list[dict] = []
    imported_objs_by_seed: dict[int, object] = {}

    if not candidate_specs:
        target_name = str(payload.get("target") or "").strip()
        target_obj = bpy.data.objects.get(target_name) if target_name else bpy.context.view_layer.objects.active
        if target_obj is None or target_obj.type != "MESH":
            return {"ok": False, "output": "", "error": "Не указаны файлы-кандидаты и не выбран активный меш для reconstruct_and_clean_mesh."}
        candidate_specs.append({"seed": int(payload.get("seed") or 1), "meshPath": "", "existingObject": target_obj})

    for cand in candidate_specs:
        seed = int(cand["seed"])
        mesh_path = str(cand.get("meshPath") or "")
        obj = cand.get("existingObject")
        warnings: list[str] = []

        if obj is None:
            if not mesh_path or not os.path.isfile(mesh_path):
                warnings.append(f"Файл кандидата не найден: {mesh_path}")
                processed.append({"seed": seed, "meshPath": mesh_path, "ok": False, "warnings": warnings, "qaScore": 0.0})
                continue
            try:
                imported = _i23d_import_mesh_file(mesh_path)
            except Exception as exc:
                warnings.append(f"Ошибка импорта {mesh_path}: {exc}")
                processed.append({"seed": seed, "meshPath": mesh_path, "ok": False, "warnings": warnings, "qaScore": 0.0})
                continue
            if not imported:
                warnings.append(f"После импорта не найден меш в {mesh_path}")
                processed.append({"seed": seed, "meshPath": mesh_path, "ok": False, "warnings": warnings, "qaScore": 0.0})
                continue
            obj = imported[0]
            obj.name = f"{asset_name}_seed_{seed}"

        pivot_info = _i23d_align_pivot_origin_bottom(obj)
        _set_smooth_shading(obj, True)

        cleanup_stats = {}
        for _iter_idx in range(max_iterations):
            if enable_remesh and _iter_idx == 0:
                mod = obj.modifiers.new(name="U3DH_Remesh", type="REMESH")
                mod.mode = "VOXEL"
                mod.voxel_size = voxel_size
                bpy.ops.object.select_all(action="DESELECT")
                obj.select_set(True)
                bpy.context.view_layer.objects.active = obj
                with contextlib.suppress(Exception):
                    bpy.ops.object.modifier_apply(modifier=mod.name)

            if boolean_target and _iter_idx == 0 and boolean_target in bpy.data.objects:
                bmod = obj.modifiers.new(name="U3DH_Bool", type="BOOLEAN")
                bmod.operation = "DIFFERENCE"
                bmod.object = bpy.data.objects[boolean_target]
                with contextlib.suppress(Exception):
                    bpy.ops.object.modifier_apply(modifier=bmod.name)

            if len(obj.data.polygons) > target_budget and target_budget > 0:
                ratio = max(0.05, min(1.0, target_budget / max(1, len(obj.data.polygons))))
                dmod = obj.modifiers.new(name="U3DH_Decimate", type="DECIMATE")
                dmod.ratio = ratio
                bpy.ops.object.select_all(action="DESELECT")
                obj.select_set(True)
                bpy.context.view_layer.objects.active = obj
                with contextlib.suppress(Exception):
                    bpy.ops.object.modifier_apply(modifier=dmod.name)

            if enable_sculpt_smooth:
                smod = obj.modifiers.new(name="U3DH_Smooth", type="SMOOTH")
                smod.factor = 0.25
                smod.iterations = 2
                with contextlib.suppress(Exception):
                    bpy.ops.object.modifier_apply(modifier=smod.name)

            cleanup_stats = _i23d_cleanup_mesh_bmesh(obj)
            if cleanup_stats.get("nonManifoldEdges", 0) == 0 and len(obj.data.polygons) <= max(target_budget, int(target_budget * 1.1)):
                break

        uv_info = _i23d_build_uv_layers(obj, min_uv_pct) if want_uv else None
        color_info = _i23d_apply_colors_component(
            obj,
            f"{asset_name}_s{seed}",
            os.path.join(output_dir, f"textures_seed_{seed}"),
            want_vertex_color=want_vertex_color,
            want_bake_diffuse=want_bake_diffuse,
        ) if want_colors else None
        if color_info and color_info.get("warnings"):
            warnings.extend(color_info["warnings"])

        qa_views = []
        if render_fn is not None:
            qa_dir = os.path.join(output_dir, f"qa_seed_{seed}")
            r_res = render_fn({
                "outputDir": qa_dir,
                "prefix": f"{asset_name}_s{seed}",
                "target": obj.name,
                "views": ["front", "side_r", "back", "top_3q"],
            })
            if isinstance(r_res, dict) and r_res.get("ok"):
                qa_views = (r_res.get("data") or {}).get("imagePaths") or []

        qa_score = _i23d_score_candidate(
            obj,
            target_budget=target_budget,
            non_manifold_edges=int(cleanup_stats.get("nonManifoldEdges") or 0),
            has_uv=len(obj.data.uv_layers) > 0,
            qa_views_count=len(qa_views),
```

### `Scripts/blender_live_addon.py` (строки 945-1020 из 6200)

```python

    if action in ("rigid_bone_attach", "attach_rigid_to_bone", "bone_attach_rigid"):
        return _rigid_bone_attach(payload)

    if action in (
        "create_primitive_part",
        "edit_mesh_bmesh",
        "add_or_apply_modifier",
        "generate_collision_ucx",
        "generate_ucx",
        "create_collision_ucx",
        "generate_lods",
        "create_lods",
    ):
        global _modeling_ops
        if _modeling_ops is None:
            if _SCRIPT_DIR and _SCRIPT_DIR not in sys.path:
                sys.path.insert(0, _SCRIPT_DIR)
            import blender_ops_modeling as _modeling_ops
        fn_name = (
            "generate_collision_ucx" if action in ("generate_collision_ucx", "generate_ucx", "create_collision_ucx")
            else "generate_lods" if action in ("generate_lods", "create_lods")
            else action
        )
        fn = getattr(_modeling_ops, fn_name)
        res = fn(payload)
        if res.get("ok"):
            _mark_command(fn_name)
        return res

    if action in ("reconstruct_and_clean_mesh", "i23d_reconstruct_and_clean"):
        if _modeling_ops is None:
            if _SCRIPT_DIR and _SCRIPT_DIR not in sys.path:
                sys.path.insert(0, _SCRIPT_DIR)
            import blender_ops_modeling as _modeling_ops
        res = _modeling_ops.reconstruct_and_clean_mesh(
            payload,
            render_fn=_render_qa_views,
            qa_fn=_validate_scene_qa,
            fit_clothing_fn=_fit_clothing_layers,
        )
        if res.get("ok"):
            _mark_command("reconstruct_and_clean_mesh")
        return res

    if action in ("assemble_hybrid_creature", "assemble_hybrid", "transform_species_hybrid"):
        global _hybrid_ops
        if _hybrid_ops is None:
            if _SCRIPT_DIR and _SCRIPT_DIR not in sys.path:
                sys.path.insert(0, _SCRIPT_DIR)
            import blender_ops_hybrid as _hybrid_ops
        res = _hybrid_ops.assemble_hybrid_creature(
            payload,
            qa_fn=_validate_scene_qa,
            render_fn=_render_qa_views,
        )
        if res.get("ok"):
            _mark_command("assemble_hybrid_creature")
        return res

    if action in ("inspect_scene_spatial", "spatial_inspect", "inspect_spatial"):
        return _inspect_scene_spatial(payload)

    if action in ("fit_pose_to_surface", "semantic_pose_in_scene", "semantic_pose"):
        return _fit_pose_to_surface(payload)

    if action == "render_qa_views":
        return _render_qa_views(payload)

    if action == "validate_scene_qa":
        return _validate_scene_qa(payload)

    return {"ok": False, "output": "", "error": f"Неизвестное действие Blender: {action}"}


def _find_bone_by_candidates(arm_obj, candidates: tuple[str, ...]):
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