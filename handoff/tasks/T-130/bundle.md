# Пакет задачи T-130

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123) & Image-to-3D (T-124..T-131)",
  "task": "T-130",
  "turn": "agent",
  "base": "341fd84",
  "round": 30,
  "bounces": 0,
  "updated": "2026-12-18",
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
      "status": "done",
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
      "status": "done",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Прямой импорт .fbx/.obj внутри pymxs.undo, ResetXForm, пивот (0,0,0), ProOptimizer, PhysicalMaterial и модификаторы Skin Wrap / Cloth.",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet test -c Release"
    },
    {
      "id": "T-128",
      "title": "Фаза 3: GenerateObjectFromImageAsync, DAZ static prop и лицензии в README.md",
      "status": "done",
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
      "status": "done",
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
      "status": "awaiting_windows_verify",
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
  "comment": "T-129 verified PASS on Windows (276/276, 0 warnings, 0 errors). T-130 implemented: Docs/skills/creative_i23d_generation.md (17th skill / 21 docs), ContextLoaderService.cs, ContextLoaderAndCopilotTests.cs, AGENTS.md, README.md; awaiting Windows verify.ps1 before T-131."
}
```


## Задача

# T-130 — Скилл `creative_i23d_generation.md` и обновление счётчика базы знаний

- **База:** `341fd84` + применённые `T-124`–`T-129`
- **Файлы:** `Docs/skills/creative_i23d_generation.md`, `Services/ContextLoaderService.cs`, `ContextLoaderAndCopilotTests.cs`, `AGENTS.md`, `README.md`
- **Статус:** `awaiting_windows_verify`

## Что сделано
1. Добавлен 17-й скилл **`Docs/skills/creative_i23d_generation.md`** (двухфазная схема `i23d_spec.json`, запрет сырых вершин, режимы/качество/VRAM-дисциплина, честный источник рига, маршрут Blender/Max/DAZ -> движки, лицензии и пример `agent_tool` `generate_object_from_image`).
2. **`ContextLoaderService.cs`:** зарегистрирован `skills/creative_i23d_generation.md` в списке скиллов и добавлена точечная подгрузка по ключевым словам `wantsI23d`.
3. **`ContextLoaderAndCopilotTests.cs`:** обновлены проверки счётчика с `20`/`16` на `21`/`17` (переименован тест `ContextLoader_LoadsAll21KnowledgeDocumentsIncluding17Skills`).
4. **`AGENTS.md` и `README.md`:** обновлены счётчики до `21` документа / `17` скиллов и добавлены `creative_modeling_blender.md` / `creative_i23d_generation.md` в дерево `README.md`.

## Проверка
- Linux: `git apply --check --ignore-whitespace handoff/tasks/T-130/diff.patch` против точного состояния после `T-129` (`rc=0`), валидность `handoff/STATE.json`.
- Windows: `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1` в `D:\AAUniversal3DHub_GitHub\Universal3DHub`.



## Исходники


### `Docs/skills/creative_i23d_generation.md` (30 строк)

```markdown
# Скилл: Двухфазная реконструкция объектов по фото/скриншоту (Image-to-3D)

## 1. Главное правило: две фазы и запрет сырых вершин
* **Никогда не генерируй сырые списки координат вершин.**
  * Параметрические формы (мебель, посуда, техника) — процедурный `bpy` или `blender_ops_*`.
  * Форма по фото / скриншоту (F9) — локальный воркер `Scripts/i23d_worker.py` (ComfyUI `:8188` / GradioPinokio `:7861`; облачный `cloud_api` **выключен по умолчанию** и включается только пользователем).
* **Обязательная двухфазная схема (`i23d_spec.json`):**
  1. **Фаза 1 (`awaiting_confirmation`)** — собери `i23d_spec.json`, покажи пользователю понятный план (что генерируется, режим, качество, количество `seed`, честный источник рига, целевая станция) и **останови цикл до явного подтверждения**.
  2. **Фаза 2 (`approved` -> `running` -> `completed`)** — запускается только после подтверждения пользователя (кнопка «Подтвердить и запустить» в панели Image→3D Копилота либо `confirm: true` с существующим `specPath`).

```agent_tool
{"tool":"generate_object_from_image","imagePath":"D:/Refs/chair.png","assetName":"VintageChair","mode":"FullMeshAndPbr","assetKind":"StaticProp","quality":"draft","seedCount":3,"exportTarget":"Blender"}
```

## 2. Режимы, качество и VRAM-дисциплина
* **Режимы (`mode`):** `FullMeshAndPbr` (меш + UV + PBR), `MeshWithVertexColor` (цвет в вершинах, `Vertex_Color(channel=0)`), `MeshOnlyGray` (нейтральный серый меш для доработки), `TextureOnlyFromImage` (только текстуры на выбранный меш).
* **Качество (`quality`):** `draft` (быстрый отбор), `final`, `best`.
* **Пакетный прогон `seeds`:** генерируй все `3–4` seed за один запуск воркера **после однократной выгрузки LLM из VRAM** — без пинг-понга «seed → LLM → seed».
* **Provenance обязателен:** фиксируй `model`, `seed`, `referenceImagePath`, `quality`, `license`, `isStaticPropOutput = true` в `i23d_report.json` и манифесте задачи.

## 3. Честный источник рига и маршрут между станциями
* Результат воркера — **статический пропс** (`.glb`/`.obj`/`.fbx`): без рига, морфов и весов Genesis.
* Не обещай кости от `i23d_worker`: источник рига указывается честно (`not_required`, `fit_clothing_layers` или отдельные скиллы риггинга).
* **Blender** (`reconstruct_and_clean_mesh`) — импорт кандидатов, выравнивание pivot `(0,0,0)`, Remesh/Decimate, UV0/UV1 >= 95%, запекание цвета / Vertex Color, опц. одежда/риг, сравнение 4 QA-ракурсов (до 3 итераций).
* **Autodesk 3ds Max** (`import_reconstructed_asset`) — внутри `pymxs.undo`, тихий импорт `.fbx`/`.obj` (`.glb`/`.gltf` сначала через Blender), `ResetXForm` без коллапса `Skin`, pivot `(0,0,floorZ)`, `ProOptimizer` (`KeepTextures = true`), `PhysicalMaterial`, `Skin_Wrap` / `Cloth`, `Skin.bone_Limit = 4`.
* **DAZ Studio** (`import_static_prop`, строго ES5) — импорт как **статический пропс** (не фигура!), `+Y up`, cm, pivot `(0,0,0)`, Iray `Base Color` внутри `beginUndo()`/`acceptUndo()`.
* **UE5 / Unity / inZOI ModKit** — только конечные точки: правки делаются в Blender/3ds Max, затем реэкспорт FBX.

## 4. Лицензии и ответственность
* Проверяй лицензию выбранного бэкенда; образовательные лицензии (например, 3ds Max Education) не подходят для коммерции; брендированные объекты по чужим фото не предназначены для распространения; пользователь сам отвечает за соблюдение EULA стороннего ПО.
```

### `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs` (452 строк)

```csharp
using System.IO;
using System.Text;
using System.Text.Json;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public sealed record LoadedKnowledgeDoc(string FileName, string FullPath, int CharLength);

/// <summary>
/// Загружает локальную базу знаний из папки Docs/ (включая компактные скиллы Docs/skills/*.md)
/// и формирует экономный системный промпт для активного Агента-Помощника (DAZ / Blender / 3ds Max / inZOI ModKit).
/// </summary>
public sealed class ContextLoaderService
{
    private readonly Dictionary<string, string> _docsCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<LoadedKnowledgeDoc> _loadedMeta = [];

    // Без UnsafeRelaxedJsonEscaping кириллица уходит в промпт как \u0412\u0435..., модель читает хуже,
    // а токенов на русском тексте тратится примерно втрое больше.
    private static readonly JsonSerializerOptions PromptJsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public IReadOnlyList<LoadedKnowledgeDoc> LoadedDocuments => _loadedMeta;

    public string DocsSummaryText => _loadedMeta.Count == 0
        ? "База Docs/ не найдена"
        : $"Docs: {_loadedMeta.Count} ({_loadedMeta.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase))} скиллов)";

    public void Reload(AppSettings settings)
    {
        _docsCache.Clear();
        _loadedMeta.Clear();

        var searchDirs = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Docs"),
            Path.Combine(settings.WorkspaceRoot, "Docs"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Docs"))
        };

        var targetFiles = new[]
        {
            "modkit_rules.md",
            "api_examples_ref.txt",
            "bone_mapping_spec.md",
            "daz_agent_api_ref.txt",
            "skills/daz_cross_gen_clothing.md",
            "skills/daz_morphs_and_faces.md",
            "skills/daz_animation_and_mocap.md",
            "skills/blender_modkit_rigging.md",
            "skills/max_cloth_and_skin.md",
            "skills/modkit_qa_and_textures.md",
            "skills/creative_animation_timeline.md",
            "skills/creative_morphs_shapekeys.md",
            "skills/creative_materials_nodes.md",
            "skills/creative_lighting_hdri.md",
            "skills/creative_audio_lipsync.md",
            "skills/creative_posing_mirror.md",
            "skills/creative_proportions_fantasy.md",
            "skills/creative_modeling_blender.md",
            "skills/creative_i23d_generation.md",
            "skills/ue5_rigging_and_materials.md",
            "skills/unity_humanoid_and_urp.md"
        };

        foreach (var relPath in targetFiles)
        {
            foreach (var dir in searchDirs)
            {
                var candidate = Path.Combine(dir, relPath.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(candidate)) continue;

                var content = File.ReadAllText(candidate, Encoding.UTF8);
                _docsCache[relPath] = content;
                _loadedMeta.Add(new LoadedKnowledgeDoc(relPath, candidate, content.Length));
                break;
            }
        }
    }

    public string BuildCopilotSystemPrompt(
        CopilotContext context,
        PipelineManifest? activeManifest,
        AppSettings settings,
        bool isAgentLoopEnabled = false,
        string? latestSceneSnapshot = null,
        string? latestUserPrompt = null,
        IReadOnlyList<AgentHandoffNote>? handoffs = null)
    {
        if (_docsCache.Count == 0)
        {
            Reload(settings);
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Ты — единый сквозной 3D-Копилот и профильный напарник [{GetAgentTitle(context)}] внутри системы Universal 3D Hub.");
        sb.AppendLine("Ты не только помогаешь с экспортом/конвертацией, но и полноценно создаешь анимацию, морфинг, позы, материалы/свет/звук и применяешь плагины прямо в активной программе.");
        sb.AppendLine("В каждый момент активен только ты; при переходе в другой редактор память проекта (CreativeContext) сохраняется, а старый мост отключается для экономии 8 ГБ VRAM.");
        sb.AppendLine("Отвечай по-русски, кратко и по делу. Выдавай код строго для ТЕКУЩЕЙ активной станции:");
        sb.AppendLine("- Blender 4.2–5.2: ```python (bpy + undo_push; без use_auto_smooth; Principled 'Specular IOR Level')");
        sb.AppendLine("- 3ds Max 2024+: ```pymxs (import pymxs; rt = pymxs.runtime; with pymxs.undo)");
        sb.AppendLine("- DAZ Studio: ```daz (строгий ES5: var/function без let/const/=>; есть Scene, App, ContentMgr, hubPrint, hubData)");
        sb.AppendLine("- Unreal Engine 5: ```ue5 (import unreal + unreal.ScopedEditorTransaction)");
        sb.AppendLine("- Unity Editor: ```csharp (UnityEditor C# скрипт или Unity action)");
        sb.AppendLine();
        sb.AppendLine($"Станция: {FormatContextDescription(context)}.");
        sb.AppendLine($"Режим Blender: {(settings.PreferBlenderHeadless ? "Headless (--background) основной исполнитель с авто-сохранением сцены; DAZ — поиск ассетов, морфы и экспорт FBX" : "Live TCP (:17346) с headless fallback")}.");
        sb.AppendLine($"Риггинг и текстуры: TargetProfile={settings.TextureProfile}, TwistMerge={settings.ForceMergeTwistToParent}, Pec1to1={settings.PreservePectoralBones}, KeepAnatomical={settings.ExportAnatomicalMeshes}, ExportMorphs={settings.ExportMorphs}, MaxInf={settings.MaxBoneInfluencesPerVertex}.");

        var activeStationCapabilities = StationCapabilities.ForContext(context);
        if (activeStationCapabilities is not null)
        {
            sb.AppendLine();
            sb.AppendLine(activeStationCapabilities.FormatPromptSummary());
        }

        if (isAgentLoopEnabled)
        {
            AppendAgentToolsPrompt(sb, context, settings.PreferBlenderHeadless);
        }

        if (handoffs is { Count: > 0 })
        {
            sb.AppendLine();
            sb.AppendLine("=== ЭСТАФЕТА ОТ ПРЕДЫДУЩИХ СТАНЦИЙ (HANDOFF) ===");
            foreach (var h in handoffs.TakeLast(5))
            {
                sb.AppendLine($"- [{h.Timestamp}] {h.FromAgent} -> {h.ToAgent}: {h.Summary}");
            }
        }

        if (activeManifest?.CreativeContext is not null && !IsCreativeContextEmpty(activeManifest.CreativeContext))
        {
            sb.AppendLine();
            sb.AppendLine("=== ОБЩАЯ ТВОРЧЕСКАЯ ПАМЯТЬ ПРОЕКТА (CREATIVE CONTEXT) ===");
            sb.AppendLine(JsonSerializer.Serialize(activeManifest.CreativeContext, PromptJsonOptions));
        }

        if (!string.IsNullOrWhiteSpace(latestSceneSnapshot))
        {
            sb.AppendLine();
            sb.AppendLine($"=== СНИМОК ТЕКУЩЕЙ СЦЕНЫ / ПЛАГИНОВ / РЕСУРСОВ ({context}) ===");
            sb.AppendLine(latestSceneSnapshot.Length <= 5200
                ? latestSceneSnapshot
                : latestSceneSnapshot[..5200] + "\n...[снимок сокращен]");
        }

        if (activeManifest is not null)
        {
            sb.AppendLine();
            sb.AppendLine("=== MANIFEST.JSON ===");
            sb.AppendLine(JsonSerializer.Serialize(new
            {
                activeManifest.AssetName,
                activeManifest.AssetType,
                activeManifest.Direction,
                activeManifest.CurrentSkeleton,
                activeManifest.TargetSkeleton,
                activeManifest.FbxFilePath,
                activeManifest.MaterialSlots,
                activeManifest.UnmappedBones
            }, PromptJsonOptions));
        }

        sb.AppendLine();
        sb.AppendLine("=== РЕЛЕВАНТНЫЕ СКИЛЛЫ И ПРАВИЛА (КОМПАКТНЫЙ КОНТЕКСТ) ===");
        AppendContextScopedDocs(sb, context, isAgentLoopEnabled, latestUserPrompt);

        return sb.ToString();
    }

    private static bool IsCreativeContextEmpty(CreativeContextState cc) =>
        string.IsNullOrWhiteSpace(cc.CurrentGoal)
        && cc.AppliedMorphsAndShapeKeys.Count == 0
        && cc.AnimationAndPoseNotes.Count == 0
        && cc.MaterialAndLightingEdits.Count == 0
        && cc.StationWorkLog.Count == 0
        && cc.DiscoveredPluginsByStation.Count == 0;

    private static void AppendAgentToolsPrompt(StringBuilder sb, CopilotContext context, bool preferBlenderHeadless = true)
    {
        sb.AppendLine();
        switch (context)
        {
            case CopilotContext.DAZ:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА DAZ STUDIO (АССЕТЫ, МОРФЫ И ЭКСПОРТ) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены (активные морфы, материалы, кости, плагины, ключи): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Мгновенный поиск морфов/модификаторов НА ЗАГРУЖЕННОЙ ФИГУРЕ (поддерживает `category`: `Shapes`/`Pose Controls`/`Expressions` и `activeOnly`): ```agent_tool\n{\"tool\":\"search_morphs\",\"query\":\"ear\",\"category\":\"Shapes\"}\n``` | активные сейчас: ```agent_tool\n{\"tool\":\"get_active_morphs\"}\n```");
                sb.AppendLine("3) Поиск .duf/.dsa в личных библиотеках DAZ по словам (с опциональными фильтрами `category`, `generation`, `gender`): ```agent_tool\n{\"tool\":\"search_library\",\"query\":\"elf ear\",\"category\":\"morph\",\"generation\":\"G8\"}\n```");
                sb.AppendLine("4) Изменить морфы/масштаб/кости (с `clampToLimits: true`, `resetOthers` и ключеванием `frame`): ```agent_tool\n{\"tool\":\"set_morphs\",\"target\":\"Genesis8Female\",\"clampToLimits\":true,\"frame\":15,\"morphs\":[{\"name\":\"Scale\",\"value\":0.75}]}\n```");
                sb.AppendLine("5) Загрузить .duf и привязать (Fit To): ```agent_tool\n{\"tool\":\"load_and_fit\",\"path\":\"...\",\"target\":\"Genesis8Female\",\"fitTo\":true}\n```");
                sb.AppendLine("   - Управление гардеробом/слоями (`wardrobe_action` — `list_attached_items`, `remove_or_hide_items`, `equip_and_fit` с `attachToBone`/`replaceSameCategory`/`heelHeightCm`):");
                sb.AppendLine("     * Инвентаризация: ```agent_tool\n{\"tool\":\"wardrobe_action\",\"subAction\":\"list_attached_items\",\"target\":\"Genesis8Female\"}\n```");
                sb.AppendLine("     * Снять/скрыть слой (`underwear`/`clothing`/`shoes`/`accessories`/`jewelry`/`all_clothing`): ```agent_tool\n{\"tool\":\"wardrobe_action\",\"subAction\":\"remove_or_hide_items\",\"category\":\"shoes\",\"remove\":false}\n```");
                sb.AppendLine("     * Надеть с подгонкой и компенсацией высоты каблука: ```agent_tool\n{\"tool\":\"wardrobe_action\",\"subAction\":\"equip_and_fit\",\"path\":\"...\",\"target\":\"Genesis8Female\",\"replaceSameCategory\":true,\"compensateHeelHeight\":true}\n```");
                sb.AppendLine("6) Поза и полная покадровая анимация (30 fps, `poses`/`frames`, `clearRange`, `interpolation`=`TCB`/`Linear`/`Constant`, `keepFeetOnFloor` для `Y=0`): ```agent_tool\n{\"tool\":\"pose_to_pose_animate\",\"target\":\"Genesis8Female\",\"fps\":30,\"interpolation\":\"TCB\",\"clearRange\":true,\"keepFeetOnFloor\":true,\"poses\":[{\"frame\":0,\"bones\":{\"lForearmBend\":[0,-15,0]}},{\"frame\":30,\"bones\":{\"lForearmBend\":[0,-55,0]}}]}\n``` (или простой `pose_and_keyframe`)");
                sb.AppendLine("   - Смысловое позирование в сцене (ступ/диван/кровать/мостик без угадывания координат): сначала ```agent_tool\n{\"tool\":\"inspect_scene_spatial\"}\n``` (`world_bbox`, `seatTopYCm`, `contactZones`), затем ```agent_tool\n{\"tool\":\"fit_pose_to_surface\",\"mode\":\"sit_on_object\",\"targetObject\":\"Chair\"}\n``` (`sit_on_object` / `lie_on_object` / `bridge_on_floor` / `stand_on_surface`)");
                sb.AppendLine("   - **Биомеханический C#-солвер (`solve_bio_transition`)** — для плавной анимации с калибровкой длин морфированных костей, удержанием стоп/рук (`ik_limbs`), волной позвоночника, авто-JCM, физикой груди/волос/одежды/украшений и жёсткими сокетами пропсов в руках выводи декларативный JSON (Hub сам посчитает кадры и запечёт их в DAZ с `Undo`): ```agent_tool\n{\"action\":\"solve_bio_transition\",\"archetype\":\"humanoid\",\"fps\":30,\"start_frame\":0,\"end_frame\":60,\"easing\":\"ease_in_out_back\",\"ik_limbs\":{\"floor_level\":0.0,\"locked_effectors\":[\"left_leg\",\"right_leg\"]},\"auto_jcm_morphs\":{\"enabled\":true,\"include_clothing_meshes\":true},\"procedural_physics\":{\"breathing\":{\"enabled\":true},\"clothing\":{\"enabled\":true,\"min_inward_angle_deg\":-5.0}},\"rigid_sockets\":[{\"prop_node\":\"Weapon_Right\",\"attach_bone\":\"rHand\",\"maintain_initial_offset\":true}]}\n```");
                sb.AppendLine("7) Смена материалов Iray/PBR, цвета, прозрачности, карт текстур и пресетов `.duf` (`set_surface_material`, с Undo): фильтр `target`/`targetCategory`/`slotPattern`, параметры `preset`/`baseColor`/`roughness`/`metallic`/`cutoutOpacity`, карты `diffusePath`/`roughnessPath`/`normalPath`/`opacityPath`, `.duf` `presetPath` или `subAction:\"list_surfaces\"`: ```agent_tool\n{\"tool\":\"set_surface_material\",\"targetCategory\":\"clothing\",\"slotPattern\":\"*dress*\",\"preset\":\"silk\",\"baseColor\":\"#8B1E3F\",\"cutoutOpacity\":0.95}\n```");
                sb.AppendLine("   - Локальная генерация бесшовных PBR-текстур через SD / Flux + валидация + опциональное применение на поверхности (`generate_pbr_texture`): ```agent_tool\n{\"tool\":\"generate_pbr_texture\",\"prompt\":\"seamless dark velvet gold embroidery fabric\",\"assetName\":\"Velvet_Dress\",\"materialHint\":\"silk\",\"width\":1024,\"height\":1024,\"seamless\":true,\"applyToTarget\":true,\"targetCategory\":\"clothing\"}\n```");
                sb.AppendLine("8) Импорт .fbx / .bvh (Mixamo) / .obj: ```agent_tool\n{\"tool\":\"import_3d_file\",\"path\":\"D:/anim.bvh\"}\n```");
                sb.AppendLine("   - Сквозной экспорт FBX (`export_station_fbx`, напрямую или через Blender headless fallback): ```agent_tool\n{\"tool\":\"export_station_fbx\",\"path\":\"D:/Out/DAZ_Export.fbx\",\"selectedOnly\":false,\"bakeAnim\":true}\n```");
                sb.AppendLine("9) Визуальная QA-проверка 4 ракурсов + VLM (`capture_qa_views` / `render_qa_check`): ```agent_tool\n{\"tool\":\"capture_qa_views\",\"focus\":\"проверь посадку и позу\"}\n``` (или `render_qa_check`)");
                sb.AppendLine("10) Геометрическая QA-валидация (полы, NaN, материалы, кости): ```agent_tool\n{\"tool\":\"validate_scene_qa\"}\n```");
                sb.AppendLine("11) Детерминированный JSON-рецепт (`pose_to_pose`, `fit_clothing`, `morph_by_condition`, `material_swap`, `convert_model` с авто-QA — предпочитай его произвольному коду!): ```agent_tool\n{\"tool\":\"run_recipe\",\"recipe\":\"pose_to_pose\",\"target\":\"Genesis8Female\",\"fps\":30,\"interpolation\":\"TCB\",\"clearRange\":true,\"keepFeetOnFloor\":true,\"poses\":[{\"frame\":0,\"bones\":{\"lForearmBend\":[0,-25,0]}},{\"frame\":30,\"bones\":{\"lForearmBend\":[0,-55,0]}}]}\n```");
                sb.AppendLine("12) Произвольный ES5-код (только короткие бездиалоговые операции сцены/света/плагинов — БЕЗ dForce UI-диалогов!): ```agent_tool\n{\"tool\":\"exec_daz\",\"code\":\"...\"}\n```");
                sb.AppendLine("13) Передать эстафету (Blender headless / Max3ds / ModKit / Unreal / Unity): ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                sb.AppendLine("Правила: DAZ Script UI-зависим (dForce и тяжёлые модальные диалоги зависают). Используй DAZ для поиска ассетов (`search_library`/`search_morphs`), загрузки `.duf`, базовых морфов, `solve_bio_transition`, точечной настройки поверхностей (`set_surface_material`) и экспорта FBX; тяжёлую геометрию, посадку/симуляцию одежды, веса и QA передавай в Blender headless через `request_hub_handoff` -> `Blender`. Для типовых операций предпочитай `solve_bio_transition`, `run_recipe` или структурированные инструменты.");
                break;

            case CopilotContext.Blender:
                var blenderModeNote = preferBlenderHeadless
                    ? "HEADLESS --background (основной исполнитель с .blend сценой)"
                    : "LIVE TCP :17346 + HEADLESS FALLBACK";
                sb.AppendLine($"=== АВТО-ЦИКЛ АГЕНТА BLENDER 4.2–5.2 ({blenderModeNote}) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены (меши, Shape Keys, аддоны, материалы, экшены, весовые группы): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Детерминированный JSON-рецепт (`pose_to_pose` с `poses` / `fps: 30` / `interpolation: \"BEZIER\"` / `handleType: \"AUTO_CLAMPED\"` / `clearRange` / `keepFeetOnFloor` / `footContacts` / `handContacts`, `fit_clothing` с `crossGen`, `morph_by_condition`, `material_swap`, `convert_model`, `transform_species_hybrid` с авто `validate_scene_qa` — предпочитай его длинному `exec_blender`!): ```agent_tool\n{\"tool\":\"run_recipe\",\"recipe\":\"pose_to_pose\",\"target\":\"root\",\"fps\":30,\"interpolation\":\"BEZIER\",\"handleType\":\"AUTO_CLAMPED\",\"clearRange\":true,\"keepFeetOnFloor\":true,\"footContacts\":\"both\",\"pinMode\":\"hybrid\",\"poses\":[{\"frame\":0,\"bones\":{\"spine_01\":[0,0,0]}},{\"frame\":15,\"bones\":{\"spine_01\":[8,0,0]}},{\"frame\":30,\"bones\":{\"spine_01\":[15,0,0]}}]}\n```");
                sb.AppendLine("3) Творческие и риг-действия Blender:");
                sb.AppendLine("   - Поиск/аудит Shape Keys (`search_shape_keys` / `get_active_shape_keys`, поддерживаются `category`=`expressions`/`shapes`/`pose_controls` и `get_active_morphs`): ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"search_shape_keys\",\"query\":\"smile\",\"category\":\"expressions\"}\n```");
                sb.AppendLine("   - Изменить/анимировать Shape Keys (подстроки/синонимы, `clampToLimits: true`, `resetOthers`, `frame`): ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"set_shape_keys\",\"target\":\"Mesh\",\"clampToLimits\":true,\"shapes\":{\"Smile\":1.0},\"frame\":15}\n```");
                sb.AppendLine("   - Полная анимация от позы к позе с Slotted Actions (Blender 4.4–5.2), `AUTO_CLAMPED`, пиннингом рук `handContacts` и стоп `keepFeetOnFloor`/`footContacts`: ```agent_tool\n{\"tool\":\"pose_to_pose_animate\",\"target\":\"Armature\",\"fps\":30,\"interpolation\":\"BEZIER\",\"handleType\":\"AUTO_CLAMPED\",\"clearRange\":true,\"keepFeetOnFloor\":true,\"poses\":[{\"frame\":0,\"bones\":{\"spine_01\":[0,0,0]}},{\"frame\":30,\"bones\":{\"spine_01\":[15,0,0]}}]}\n``` (или точечные ключи `pose_bone_keyframe`)");
                sb.AppendLine("   - **Биомеханический C#-солвер (`solve_bio_transition`)**: для Multi-Limb IK (`0/2/4/6–8` конечностей), волны хвоста/наги (`tail_wave`), махов крыльев (`wing_flap`), дыхания/физики груди/волос/одежды/украшений, авто-JCM (тело + одежда) и сокетов пропсов выводи декларативный JSON — Hub сам запечёт ключи в Slotted Action Blender: ```agent_tool\n{\"action\":\"solve_bio_transition\",\"archetype\":\"humanoid\",\"fps\":30,\"start_frame\":0,\"end_frame\":60,\"easing\":\"ease_in_out_back\",\"calibrate_morphed_bone_lengths\":true,\"ik_limbs\":{\"floor_level\":0.0,\"locked_effectors\":[\"left_leg\",\"right_leg\"]},\"auto_jcm_morphs\":{\"enabled\":true,\"include_clothing_meshes\":true},\"procedural_physics\":{\"breathing\":{\"enabled\":true},\"clothing\":{\"enabled\":true,\"min_inward_angle_deg\":-5.0}},\"rigid_sockets\":[{\"prop_node\":\"Weapon_Right\",\"attach_bone\":\"hand_r\",\"maintain_initial_offset\":true}]}\n```");
                sb.AppendLine("   - IK и фиксация стоп на полу (против скольжения при смене позы/анимации): ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"apply_foot_ik_contacts\",\"feet\":\"both\",\"pinMode\":\"hybrid\",\"floorZ\":0.0,\"bakeToKeyframes\":true}\n```");
                sb.AppendLine("   - Смысловое позирование в сцене (стул, диван, кровать, мостик без проваливания и левитации): сначала запроси `world_bbox` (`seatTopZ`) и `contactZones` через ```agent_tool\n{\"tool\":\"inspect_scene_spatial\"}\n```, затем примени ```agent_tool\n{\"tool\":\"fit_pose_to_surface\",\"mode\":\"sit_on_object\",\"targetObject\":\"Chair\"}\n``` (`mode`: `sit_on_object` / `lie_on_object` / `bridge_on_floor` / `stand_on_surface` с `BVHTree` анти-клиппингом и авто-`validate_scene_qa`)");
                sb.AppendLine("   - Кросс-поколенческая посадка одежды (Shrinkwrap + перенос весов + Corrective Smooth, G8↔G9 без Auto-Fit): ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"fit_clothing_cross_gen\",\"bodyTarget\":\"Genesis9_Body\",\"itemName\":\"G8_Jacket\",\"shrinkwrap\":true,\"transferWeights\":true,\"correctiveSmooth\":true}\n``` (или через `run_recipe` `fit_clothing` с `\"crossGen\": true`)");
                sb.AppendLine("   - Прямая конвертация поколений Genesis ↔ Genesis (`G1–G9`: T/A-Pose с защитой Shape Keys + ремаппинг костей через `bone_mapping.json` + опциональный FBX экспорт для DAZ): ```agent_tool\n{\"tool\":\"convert_genesis\",\"target\":\"Genesis8Female\",\"sourceGeneration\":\"G8F\",\"targetGeneration\":\"G9\",\"convertPose\":true,\"remapBones\":true,\"exportPath\":\"D:/Out/Converted_G9.fbx\"}\n``` (или `run_recipe` `convert_model` с `\"targetGeneration\": \"G9\"`)");
                sb.AppendLine("   - Сборка гибридных существ (`assemble_hybrid_creature`: `centaur`, `fairy_winged`, `harpy`, `naga_lamia` — обрезка без порчи лица и Shape Keys, `bridge_edge_loops`, `join_armatures`, перенос весов на шве, `Z=0` и авто-QA): ```agent_tool\n{\"tool\":\"assemble_hybrid_creature\",\"archetype\":\"centaur\",\"upperObject\":\"Human_Body\",\"lowerObject\":\"Horse_Body\",\"floorZ\":0.0}\n``` (или `run_recipe` `transform_species_hybrid`)");
                sb.AppendLine("   - Послойная подгонка стека `body → underwear → clothing → armor → shoes → jewelry` (`fit_clothing_layers` с Shrinkwrap `0.002–0.006` м + Data Transfer весов + Corrective Smooth + авто-QA клиппинга; украшения и очки автоматически крепятся жёстко без Shrinkwrap): ```agent_tool\n{\"tool\":\"fit_clothing_layers\",\"bodyTarget\":\"ZoiFemale_Body\",\"layers\":[{\"name\":\"Bra_Mesh\",\"layer\":\"underwear\",\"offset\":0.002},{\"name\":\"Dress_Mesh\",\"layer\":\"clothing\",\"offset\":0.005},{\"name\":\"Earrings_Mesh\",\"layer\":\"jewelry\",\"bone\":\"head\"}]}\n```");
                sb.AppendLine("   - Жёсткое крепление украшения/аксессуара/очков/серёг к кости БЕЗ деформации Shrinkwrap (`rigid_bone_attach`): ```agent_tool\n{\"tool\":\"rigid_bone_attach\",\"object\":\"Glasses_Mesh\",\"bone\":\"head\",\"attachMode\":\"bone_parent\"}\n```");
                sb.AppendLine("   - Параметрическое моделирование ИИ (`create_primitive_part`, `edit_mesh_bmesh`, `add_or_apply_modifier` с защитой Shape Keys): ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"create_primitive_part\",\"primitive\":\"torus\",\"name\":\"Waist_Belt\",\"location\":[0,0,0.95],\"dimensions\":[0.34,0.24,0.06],\"parent\":\"root\",\"bone\":\"spine_01\"}\n``` | правка `edit_mesh_bmesh` (`operation`: `translate`/`scale`/`extrude`/`smooth`/`bisect`/`inset`/`bevel`) | стек `add_or_apply_modifier` (`type`: `SUBSURF`/`SOLIDIFY`/`MIRROR`/`BEVEL`/`SHRINKWRAP`/`BOOLEAN`/`DISPLACE`/`LATTICE`/`DATA_TRANSFER`, `mode`: `add`/`apply`)");
                sb.AppendLine("   - Смена цвета, материала и PBR-текстур (`material_texture_swap` / `assign_pbr_material`: фильтр `target`/`targetCategory`/`slotPattern` например `*skin*`/`*leather*`/`*sofa*`, `preset`=`skin`/`silk`/`denim`/`gold`/`silver`/`wood`/`fabric`/`glass`, `#RRGGBB`, карты `diffusePath`/`roughnessPath`/`metallicPath`/`normalPath` с авто-Non-Color и обновлением `materials_spec.json`): ```agent_tool\n{\"tool\":\"material_texture_swap\",\"targetCategory\":\"clothing\",\"slotPattern\":\"*dress*\",\"preset\":\"silk\",\"baseColor\":\"#8B1E3F\"}\n```");
                sb.AppendLine("   - Локальная генерация PBR-текстур (A1111/ComfyUI Flux) + синтез Normal/Roughness/Metallic/AO + проверка качества + применение в Blender (`generate_pbr_texture`): ```agent_tool\n{\"tool\":\"generate_pbr_texture\",\"prompt\":\"seamless worn brown leather texture\",\"assetName\":\"Jacket_Leather\",\"materialHint\":\"leather\",\"width\":1024,\"height\":1024,\"seamless\":true,\"applyToTarget\":true,\"targetCategory\":\"clothing\",\"slotPattern\":\"*leather*\"}\n```");
                sb.AppendLine("   - Лимит весов + нормализация: ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"limit_weights_and_normalize\",\"limit\":4}\n```");
                sb.AppendLine("   - Очистка суффиксов .001+ / UV1: action=`cleanup_bone_suffixes` или `ensure_uv1_lightmap`");
                sb.AppendLine("   - Экспорт FBX: ```agent_tool\n{\"tool\":\"export_station_fbx\",\"path\":\"D:/Out/Asset.fbx\",\"selectedOnly\":false,\"bakeAnim\":true}\n``` (или `blender_action` с `export_modkit_fbx`/`export_ue5_fbx`/`export_unity_fbx`/`export_daz_fbx`)");
                sb.AppendLine("4) Быстрый авто-рендер 4 ракурсов + VLM-проверка (`capture_qa_views` / `render_qa_check`, Workbench): ```agent_tool\n{\"tool\":\"capture_qa_views\",\"focus\":\"проверь геометрию, одежду и позу\"}\n``` (алиас: `render_qa_check`)");
                sb.AppendLine("5) Геометрический QA-аудит (`unmappedBones`, NaN матриц, материалы, `BVHTree` клиппинг, стопы на полу): ```agent_tool\n{\"tool\":\"validate_scene_qa\"}\n```");
                sb.AppendLine("6) Произвольный bpy-скрипт (аддоны, анимация, модификаторы, HDRI, VSE звук): ```agent_tool\n{\"tool\":\"exec_blender\",\"code\":\"import bpy\\n...\"}\n```");
                sb.AppendLine("7) Запросить передачу эстафеты в Unreal / Unity / ModKit / DAZ / Max3ds: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Unreal\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.Max3ds:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА 3DS MAX (ВЫЗОВ ИНСТРУМЕНТОВ С UNDO) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены 3ds Max (объекты, Skin, Morpher, плагины, материалы, таймлайн): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Готовые действия 3ds Max (с Undo):");
                sb.AppendLine("   - Лимит Skin до 4 костей: ```agent_tool\n{\"tool\":\"max_action\",\"action\":\"set_skin_bone_limit\",\"limit\":4}\n```");
                sb.AppendLine("   - Изменить Morpher каналы: ```agent_tool\n{\"tool\":\"max_action\",\"action\":\"set_morpher_channels\",\"channels\":{\"Smile\":85}}\n```");
                sb.AppendLine("   - ResetXForm + Pivot(0,0,0) / сквозной экспорт FBX: ```agent_tool\n{\"tool\":\"export_station_fbx\",\"path\":\"D:/Out/Max_Asset.fbx\",\"selectedOnly\":false,\"bakeAnim\":true}\n``` (или `max_action` с `reset_xform_and_pivot`)");
                sb.AppendLine("   - **Биомеханический C#-солвер (`solve_bio_transition`)**: для процедурной анимации, Multi-Limb IK, физики и Morpher-ключей выводи JSON `solve_bio_transition` — Hub сам выполнит расчёт и запечёт ключи в 3ds Max внутри `pymxs.undo`/`animate`: ```agent_tool\n{\"action\":\"solve_bio_transition\",\"archetype\":\"humanoid\",\"fps\":30,\"start_frame\":0,\"end_frame\":60,\"easing\":\"ease_in_out_back\",\"ik_limbs\":{\"floor_level\":0.0,\"locked_effectors\":[\"left_leg\",\"right_leg\"]},\"auto_jcm_morphs\":{\"enabled\":true,\"include_clothing_meshes\":true},\"procedural_physics\":{\"breathing\":{\"enabled\":true},\"clothing\":{\"enabled\":true,\"min_inward_angle_deg\":-5.0}}}\n```");
                sb.AppendLine("3) Визуальная и геометрическая QA-проверка (4 ракурса PNG в 3ds Max + VLM; `validate_scene_qa` через Blender headless fallback): ```agent_tool\n{\"tool\":\"capture_qa_views\",\"focus\":\"проверь скин, оси +Z up и посадку\"}\n``` | ```agent_tool\n{\"tool\":\"validate_scene_qa\"}\n```");
                sb.AppendLine("4) Произвольный pymxs-скрипт: ```agent_tool\n{\"tool\":\"exec_max\",\"code\":\"import pymxs\\nrt = pymxs.runtime\\n...\"}\n```");
                sb.AppendLine("5) Запросить передачу эстафеты: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Unreal\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.ModKit:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА INZOI MODKIT (QA-ИНСПЕКТОР И УПАКОВКА UE5) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг:");
                sb.AppendLine("1) Полный аудит FBX, костей, слотов и текстур: ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Конвертация текстур в UE5 PBR (_D, DirectX _N, _ORM): ```agent_tool\n{\"tool\":\"convert_textures_ue5\"}\n```");
                sb.AppendLine("3) Финальная сборка, Blender headless-подготовка и запись `modkit_qa_report.json` в ModKitProjectsDir: ```agent_tool\n{\"tool\":\"prepare_modkit_package\",\"convertTextures\":true,\"runBlenderHeadlessPass\":true,\"requireUcxCollisionForStaticProp\":true,\"requireUv1\":true}\n```");
                sb.AppendLine("4) Визуальный QA / экспорт FBX / геом-аудит через Blender headless fallback: ```agent_tool\n{\"tool\":\"capture_qa_views\",\"focus\":\"проверь скин InzoiBase, коллизии UCX_ и материалы\"}\n``` | ```agent_tool\n{\"tool\":\"export_station_fbx\",\"path\":\"D:/Out/ModKit_Ready.fbx\"}\n``` | ```agent_tool\n{\"tool\":\"validate_scene_qa\"}\n```");
                sb.AppendLine("5) Передать эстафету в Blender / DAZ / Unreal / Unity: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.Unreal:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА UNREAL ENGINE 5 (PYTHON LIVE BRIDGE :17348) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг:");
                sb.AppendLine("1) Снимок сцены и Content Browser UE5 (акторы, SkeletalMeshes, морфы, плагины): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Конвертация текстур в стандарт UE5 (_D, DirectX _N, _ORM): ```agent_tool\n{\"tool\":\"convert_textures_ue5\"}\n``` (или генерация PBR с нуля: `{\"tool\":\"generate_pbr_texture\",\"prompt\":\"...\",\"convertForTarget\":true,\"targetProfile\":\"ue5\"}`)");
                sb.AppendLine("3) Действия в открытом редакторе UE5 (с ScopedEditorTransaction Undo):");
                sb.AppendLine("   - Импорт FBX: ```agent_tool\n{\"tool\":\"ue5_action\",\"action\":\"import_fbx\",\"path\":\"D:/out.fbx\",\"destinationPath\":\"/Game/Imported/Characters\",\"skeletal\":true,\"importMorphs\":true}\n```");
                sb.AppendLine("   - Импорт PBR текстур: ```agent_tool\n{\"tool\":\"ue5_action\",\"action\":\"import_textures_ue5\",\"texturesDir\":\"D:/tex\",\"destinationPath\":\"/Game/Imported/Textures\"}\n```");
                sb.AppendLine("   - Создать MaterialInstance: ```agent_tool\n{\"tool\":\"ue5_action\",\"action\":\"create_material_instance\",\"name\":\"MI_Hero\",\"parentMaterial\":\"/Game/M_Base\",\"textures\":{\"BaseColor\":\"/Game/Imported/Textures/T_Hero_D\"}}\n```");
                sb.AppendLine("   - Сквозной экспорт FBX из UE5 и QA-рендер 4 ракурсов уровня (+Z up, fallback в Blender при офлайне): ```agent_tool\n{\"tool\":\"export_station_fbx\",\"path\":\"D:/Out/UE5_Export.fbx\",\"target\":\"/Game/Imported/Characters/Hero\"}\n``` | ```agent_tool\n{\"tool\":\"capture_qa_views\",\"focus\":\"проверь SkeletalMesh и материалы UE5\"}\n```");
                sb.AppendLine("   - **Биомеханический C#-солвер (`solve_bio_transition`)**: запекает плавный `AnimSequence`, кривые `MorphTarget` и пропсы в UE5 внутри `ScopedEditorTransaction`: ```agent_tool\n{\"action\":\"solve_bio_transition\",\"archetype\":\"humanoid\",\"fps\":30,\"start_frame\":0,\"end_frame\":60,\"easing\":\"ease_in_out_back\",\"ik_limbs\":{\"floor_level\":0.0,\"locked_effectors\":[\"left_leg\",\"right_leg\"]},\"auto_jcm_morphs\":{\"enabled\":true,\"include_clothing_meshes\":true},\"procedural_physics\":{\"breathing\":{\"enabled\":true},\"clothing\":{\"enabled\":true}}}\n```");
                sb.AppendLine("4) Произвольный unreal Python-код: ```agent_tool\n{\"tool\":\"exec_ue5\",\"code\":\"import unreal\\n...\"}\n```");
                sb.AppendLine("5) Передать эстафету: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.Unity:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА UNITY (HUMANOID / URP / HDRP BRIDGE :17349) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг (ВНИМАНИЕ: в Unity нет команды exec — используй только структурированные инструменты и action):");
                sb.AppendLine("1) Снимок сцены Unity (Render Pipeline URP/HDRP, Animators/Humanoid, BlendShapes, пакеты): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Конвертация текстур под Unity (_Albedo, OpenGL _Normal БЕЗ инверсии Y, _MaskMap [R=Metal, G=AO, A=Smoothness]): ```agent_tool\n{\"tool\":\"convert_textures_unity\"}\n``` (или генерация PBR с нуля: `{\"tool\":\"generate_pbr_texture\",\"prompt\":\"...\",\"convertForTarget\":true,\"targetProfile\":\"unity_urp\"}`)");
                sb.AppendLine("3) Действия и QA в открытом редакторе Unity:");
                sb.AppendLine("   - Импорт FBX как Humanoid (scale 0.01): ```agent_tool\n{\"tool\":\"unity_action\",\"action\":\"import_fbx_humanoid\",\"path\":\"D:/out.fbx\",\"assetPath\":\"Assets/Imported/Character.fbx\",\"humanoid\":true,\"globalScale\":0.01}\n```");
                sb.AppendLine("   - Настроить URP/HDRP материал: ```agent_tool\n{\"tool\":\"unity_action\",\"action\":\"setup_urp_hdrp_material\",\"materialPath\":\"Assets/Imported/M_Hero.mat\",\"albedoPath\":\"Assets/Imported/Textures/T_Hero_Albedo.png\"}\n```");
                sb.AppendLine("   - Установить BlendShape: ```agent_tool\n{\"tool\":\"unity_action\",\"action\":\"set_blendshapes\",\"target\":\"Hero\",\"shape\":\"Smile\",\"weight\":85}\n```");
                sb.AppendLine("   - QA-валидация Unity ассета (SkinnedMeshRenderer, Humanoid Avatar, Missing Scripts, розовые шейдеры): ```agent_tool\n{\"tool\":\"validate_unity_asset\",\"assetPath\":\"Assets/Imported/Character.fbx\",\"target\":\"Hero\"}\n```");
                sb.AppendLine("   - Сквозной экспорт FBX (+ авто-fallback в Blender, если не установлен FBX Exporter) и QA-рендер 4 ракурсов: ```agent_tool\n{\"tool\":\"export_station_fbx\",\"path\":\"D:/Out/Unity_Export.fbx\",\"target\":\"Hero\"}\n``` | ```agent_tool\n{\"tool\":\"capture_qa_views\",\"focus\":\"проверь URP/HDRP материалы и Humanoid позу\"}\n```");
                sb.AppendLine("   - **Биомеханический C#-солвер (`solve_bio_transition`)**: расчёт в C# и запекание `AnimationClip` (Y-Up, scale `0.01`) + BlendShapes в Unity с `Undo`: ```agent_tool\n{\"action\":\"solve_bio_transition\",\"archetype\":\"humanoid\",\"fps\":30,\"start_frame\":0,\"end_frame\":60,\"easing\":\"ease_in_out_back\",\"ik_limbs\":{\"floor_level\":0.0,\"locked_effectors\":[\"left_leg\",\"right_leg\"]},\"auto_jcm_morphs\":{\"enabled\":true,\"include_clothing_meshes\":true},\"procedural_physics\":{\"breathing\":{\"enabled\":true},\"clothing\":{\"enabled\":true}}}\n```");
                sb.AppendLine("4) Передать эстафету: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                break;

            default:
                sb.AppendLine("=== РЕЖИМ ДИСПЕТЧЕРА UNIVERSAL 3D HUB ===");
                sb.AppendLine("Можешь запросить снимок через ```agent_tool\n{\"tool\":\"inspect_scene\"}\n``` или передачу эстафеты в DAZ / Blender / Max3ds / ModKit / Unreal / Unity.");
                break;
        }
    }

    private void AppendContextScopedDocs(
        StringBuilder sb,
        CopilotContext context,
        bool isAgentLoopEnabled,
        string? latestUserPrompt)
    {
        var promptLower = (latestUserPrompt ?? string.Empty).ToLowerInvariant();
        var wantsAnim = ContainsAny(promptLower, "аним", "ключ", "кадр", "bvh", "mixamo", "mocap", "таймлайн", "брейкдаун", "плавн", "fps", "anim", "frame", "pose_to_pose", "pose_to_pose_animate", "keepfeetonfloor", "handcontacts", "slotted", "bezier", "auto_clamped", "clearrange", "tcb", "solve_bio_transition", "solve_bio", "bio_transition", "tail_wave", "wing_flap", "rigid_sockets", "auto_jcm", "breathing", "pectorals", "jewelry_pendulums", "дыхан", "физик", "маятник", "крыл", "хвост", "нага", "сокет", "jcm", "ik");
        var wantsPose = ContainsAny(promptLower, "поз", "зеркал", "pose", "mirror", "rest", "pose_to_pose", "handcontacts", "footcontacts", "стул", "диван", "кресл", "кроват", "мостик", "посад", "сяд", "сид", "ляг", "леж", "поверхност", "опор", "sit", "chair", "sofa", "couch", "bed", "lie", "bridge", "semantic_pose", "inspect_scene_spatial", "fit_pose_to_surface");
        var wantsMorph = ContainsAny(promptLower, "морф", "уш", "карлик", "гигант", "рост", "лиц", "эмоц", "клык", "вампир", "фигур", "пропорц", "атлет", "худе", "толст", "возраст", "мышеч", "shapekey", "shape key", "blendshape", "morph", "morph_by_condition", "ear", "dwarf", "scale", "face");
        var wantsMat = ContainsAny(promptLower, "материал", "шейдер", "текстур", "поверхност", "прозрач", "pbr", "node", "emission", "iray", "rough", "normal", "maskmap", "orm", "цвет", "перекрас", "золот", "серебр", "шелк", "шёлк", "джинс", "стекл", "дерев", "color", "tint", "silk", "leather", "gold", "silver", "denim", "wood", "glass", "surface", "cutout", "opacity", "material_texture_swap", "material_swap", "set_surface_material", "daz_material_swap", "generate_pbr_texture", "sd", "flux", "comfy", "a1111", "сгенерируй", "тайл");
        var wantsLight = ContainsAny(promptLower, "свет", "hdri", "ламп", "освещ", "light", "world", "render");
        var wantsAudio = ContainsAny(promptLower, "звук", "аудио", "wav", "голос", "липсинк", "lipsync", "sound", "audio");
        var wantsClothing = ContainsAny(promptLower, "одежд", "волос", "генит", "фит", "надет", "одет", "одень", "раздет", "разден", "снят", "сним", "гардероб", "бель", "туфл", "сапог", "ботин", "обув", "каблук", "украшен", "кольц", "серьг", "очк", "подгон", "cloth", "hair", "genital", "fit", "duf", "transfer", "переслать", "блендер", "wardrobe", "undress", "dress", "underwear", "lingerie", "shoes", "heels", "jewelry", "accessories", "genesis", "convert_genesis", "поколен", "конверт", "t-pose", "a-pose");
        var wantsModeling = ContainsAny(promptLower, "модел", "пропс", "примитив", "экструд", "выдав", "ремень", "пояс", "кольц", "рог", "крыл", "мебел", "стул", "диван", "аксессуар", "украшен", "bmesh", "subsurf", "solidify", "bevel", "boolean", "mirror", "lattice", "primitive", "modeling", "sculpt", "prop");
        var wantsI23d = ContainsAny(promptLower, "image-to-3d", "image_to_3d", "i23d", "по фото", "из фото", "по скриншот", "из скриншот", "реконструкц", "generate_object_from_image", "import_reconstructed_asset", "import_static_prop", "reconstruct_and_clean_mesh", "comfyui", "pinokio", "gradio", "vertex color", "статический пропс");

        // Творческие скиллы подгружаем точечно по намерению пользователя (экономия токенов под 8 ГБ VRAM)
        if (wantsAnim) AppendDocSection(sb, "skills/creative_animation_timeline.md", 5600);
        if (wantsPose) AppendDocSection(sb, "skills/creative_posing_mirror.md", 3400);
        if (wantsMorph || ContainsAny(promptLower, "кентавр", "фея", "гарпия", "нага", "ламия", "гибрид", "крыль", "хвост", "centaur", "fairy", "harpy", "naga", "lamia", "hybrid", "transform_species_hybrid", "assemble_hybrid_creature"))
        {
            if (wantsMorph) AppendDocSection(sb, "skills/creative_morphs_shapekeys.md", 1900);
            if (ContainsAny(promptLower, "карлик", "гигант", "уш", "клык", "вампир", "рост", "dwarf", "ear", "кентавр", "фея", "гарпия", "нага", "ламия", "гибрид", "крыль", "хвост", "centaur", "fairy", "harpy", "naga", "lamia", "hybrid", "transform_species_hybrid", "assemble_hybrid_creature"))
                AppendDocSection(sb, "skills/creative_proportions_fantasy.md", 7400);
        }
        if (wantsMat) AppendDocSection(sb, "skills/creative_materials_nodes.md", 2800);
        if (wantsLight) AppendDocSection(sb, "skills/creative_lighting_hdri.md", 1800);
        if (wantsAudio) AppendDocSection(sb, "skills/creative_audio_lipsync.md", 1800);
        if (wantsModeling) AppendDocSection(sb, "skills/creative_modeling_blender.md", 2100);
        if (wantsI23d) AppendDocSection(sb, "skills/creative_i23d_generation.md", 2600);

        if (context == CopilotContext.DAZ)
        {
            var anySpecific = wantsAnim || wantsMorph || wantsClothing || wantsPose || wantsMat || wantsLight || wantsAudio;
            if (!anySpecific || wantsClothing)
                AppendDocSection(sb, "skills/daz_cross_gen_clothing.md", 7400);
            if (!anySpecific || wantsMorph)
                AppendDocSection(sb, "skills/daz_morphs_and_faces.md", 2000);
            if (!anySpecific || wantsAnim)
                AppendDocSection(sb, "skills/daz_animation_and_mocap.md", 4800);

            if (!isAgentLoopEnabled || ContainsAny(promptLower, "скрипт", "код", "dsa", "exec_daz"))
                AppendDocSection(sb, "daz_agent_api_ref.txt", 2400);
            return;
        }

        if (context == CopilotContext.Blender)
        {
            AppendDocSection(sb, "skills/blender_modkit_rigging.md", 2200);
            if (wantsClothing)
                AppendDocSection(sb, "skills/daz_cross_gen_clothing.md", 7400);
            if (!wantsMat && !wantsAnim && !wantsMorph && !wantsPose && !wantsModeling)
                AppendDocSection(sb, "skills/modkit_qa_and_textures.md", 1600);
            if (!isAgentLoopEnabled || ContainsAny(promptLower, "скрипт", "код", "bpy", "exec"))
                AppendDocSection(sb, "api_examples_ref.txt", 2400);
            return;
        }

        if (context == CopilotContext.Max3ds)
        {
            AppendDocSection(sb, "skills/max_cloth_and_skin.md", 2200);
            AppendDocSection(sb, "skills/blender_modkit_rigging.md", 1600);
            if (!isAgentLoopEnabled || ContainsAny(promptLower, "скрипт", "код", "pymxs", "cloth", "skin"))
                AppendDocSection(sb, "api_examples_ref.txt", 2200);
            return;
        }

        if (context == CopilotContext.ModKit)
        {
            AppendDocSection(sb, "skills/modkit_qa_and_textures.md", 2200);
            AppendDocSection(sb, "modkit_rules.md", 3400);
            AppendDocSection(sb, "bone_mapping_spec.md", 1600);
            return;
        }

        if (context == CopilotContext.Unreal)
        {
            AppendDocSection(sb, "skills/ue5_rigging_and_materials.md", 5200);
            AppendDocSection(sb, "skills/modkit_qa_and_textures.md", 1600);
            return;
        }

        if (context == CopilotContext.Unity)
        {
            AppendDocSection(sb, "skills/unity_humanoid_and_urp.md", 5600);
            AppendDocSection(sb, "bone_mapping_spec.md", 1400);
            return;
        }

        // General Hub Dispatcher
        AppendDocSection(sb, "skills/blender_modkit_rigging.md", 1600);
        AppendDocSection(sb, "skills/ue5_rigging_and_materials.md", 1500);
        AppendDocSection(sb, "skills/unity_humanoid_and_urp.md", 1500);
        AppendDocSection(sb, "bone_mapping_spec.md", 1600);
    }

    private static string GetAgentTitle(CopilotContext context) => context switch
    {
        CopilotContext.DAZ => "DAZ Studio",
        CopilotContext.Blender => "Blender 4.2–5.2",
        CopilotContext.Max3ds => "Autodesk 3ds Max",
        CopilotContext.ModKit => "inZOI ModKit",
        CopilotContext.Unreal => "Unreal Engine 5",
        CopilotContext.Unity => "Unity URP/HDRP",
        _ => "Диспетчер Universal 3D Hub"
    };

    private static bool ContainsAny(string text, params string[] needles)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        foreach (var needle in needles)
        {
            if (text.Contains(needle, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private void AppendDocSection(StringBuilder sb, string docName, int maxChars)
    {
        if (!_docsCache.TryGetValue(docName, out var text) || string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        sb.AppendLine();
        sb.AppendLine($"--- {docName} ---");
        sb.AppendLine(text.Length <= maxChars ? text : text[..maxChars] + "\n...[сокращено]");
    }

    private static string FormatContextDescription(CopilotContext context) => context switch
    {
        CopilotContext.DAZ => "DAZ Studio (Genesis 1/2/3/8/9, Y-Up, см, морфы, позы, таймлайн 30fps, материалы Iray, .dsa)",
        CopilotContext.Blender => "Blender 4.2–5.2 (bpy, Shape Keys, Pose Mode, Principled BSDF, VSE аудио, Z-Up, UV1, UCX_)",
        CopilotContext.Max3ds => "Autodesk 3ds Max 2024+ (pymxs, см, Z-Up, Skin bone_Limit=4, Morpher, Cloth)",
        CopilotContext.ModKit => "inZOI ModKit / UE5 Base (root в 0,0,0, макс. 4 кости, DirectX _N, _ORM, слоты MI_)",
        CopilotContext.Unreal => "Unreal Engine 5 (UE5_Mannequin/MetaHuman, Z-Up см, 4–8 весов, DirectX _N, _ORM, ue5_live_bridge.py :17348)",
        CopilotContext.Unity => "Unity URP/HDRP (UnityHumanoid Mecanim, Y-Up метры scale=0.01, OpenGL _Normal БЕЗ инверсии Y, _MaskMap, UnityLiveBridge.cs :17349)",
        _ => "Единый диспетчер маршрута DAZ <-> Blender 5.2 <-> 3ds Max <-> ModKit / UE5 / Unity"
    };
}
```

### `Universal3DHub/Universal3DHub.Tests/ContextLoaderAndCopilotTests.cs` (590 строк)

```csharp
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.ViewModels;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class ContextLoaderAndCopilotTests
{
    private static string ResolveWorkspaceRootWithDocs()
    {
        var bundledDocs = Path.Combine(AppContext.BaseDirectory, "Docs");
        if (Directory.Exists(bundledDocs)) return AppContext.BaseDirectory;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Docs"))) return dir.FullName;
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Папка Docs не найдена для тестов.");
    }

    private static string ResolveBoneMappingFileForTests()
    {
        var docsRoot = ResolveWorkspaceRootWithDocs();
        var candidate = Path.Combine(docsRoot, "bone_mapping.json");
        if (File.Exists(candidate)) return candidate;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var repoCandidate = Path.Combine(dir.FullName, "bone_mapping.json");
            if (File.Exists(repoCandidate)) return repoCandidate;
            dir = dir.Parent;
        }

        throw new FileNotFoundException("Файл bone_mapping.json не найден для тестов.");
    }

    [Fact]
    public void ContextLoader_LoadsAll21KnowledgeDocumentsIncluding17Skills()
    {
        var settings = new AppSettings
        {
            WorkspaceRoot = ResolveWorkspaceRootWithDocs()
        };

        var loader = new ContextLoaderService();
        loader.Reload(settings);

        Assert.Equal(21, loader.LoadedDocuments.Count);
        Assert.Equal(17, loader.LoadedDocuments.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void BuildCopilotSystemPrompt_InjectsCreativeContextAndStationSkills()
    {
        var settings = new AppSettings
        {
            WorkspaceRoot = ResolveWorkspaceRootWithDocs()
        };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var manifest = new PipelineManifest
        {
            AssetName = "VampireDwarfArmor",
            AssetType = AssetType.Clothing,
            CreativeContext = new CreativeContextState
            {
                CurrentGoal = "Сделать карлика с эльфийскими ушами",
                AppliedMorphsAndShapeKeys = ["Elf_Ears: 1.0", "Dwarf_Short: 0.7"]
            }
        };

        var prompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Unity,
            manifest,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Создай URP материал и сделай эльфийские уши",
            handoffs: [new AgentHandoffNote { FromAgent = "Blender", ToAgent = "Unity", Summary = "Экспортирован FBX" }]);

        Assert.Contains("Unity URP/HDRP", prompt);
        Assert.Contains("Сделать карлика с эльфийскими ушами", prompt);
        Assert.Contains("Blender -> Unity", prompt);
        Assert.Contains("skills/unity_humanoid_and_urp.md", prompt);
        Assert.Contains("skills/creative_proportions_fantasy.md", prompt);
    }

    [Fact]
    public void BuildCopilotSystemPrompt_AndSixSkills_IncludeSolveBioTransitionContract()
    {
        var docsRoot = ResolveWorkspaceRootWithDocs();
        var settings = new AppSettings
        {
            WorkspaceRoot = docsRoot
        };

        var loader = new ContextLoaderService();
        loader.Reload(settings);

        Assert.Equal(21, loader.LoadedDocuments.Count);
        Assert.Equal(17, loader.LoadedDocuments.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase)));

        var activeStations = new[]
        {
            CopilotContext.DAZ,
            CopilotContext.Blender,
            CopilotContext.Max3ds,
            CopilotContext.Unreal,
            CopilotContext.Unity
        };

        foreach (var station in activeStations)
        {
            var prompt = loader.BuildCopilotSystemPrompt(
                station,
                activeManifest: null,
                settings,
                isAgentLoopEnabled: true,
                latestUserPrompt: "Настрой дыхание, авто-JCM, физику одежды и жёсткий сокет оружия через solve_bio_transition");

            Assert.Contains("solve_bio_transition", prompt, StringComparison.Ordinal);
            Assert.Contains("skills/creative_animation_timeline.md", prompt, StringComparison.Ordinal);
        }

        var requiredSkills = new[]
        {
            "creative_animation_timeline.md",
            "daz_animation_and_mocap.md",
            "daz_cross_gen_clothing.md",
            "creative_proportions_fantasy.md",
            "ue5_rigging_and_materials.md",
            "unity_humanoid_and_urp.md"
        };

        foreach (var skillFile in requiredSkills)
        {
            var path = Path.Combine(docsRoot, "Docs", "skills", skillFile);
            var content = File.ReadAllText(path, Encoding.UTF8);
            Assert.Contains("solve_bio_transition", content, StringComparison.Ordinal);
            Assert.Contains("procedural_physics", content, StringComparison.Ordinal);
            Assert.Contains("auto_jcm_morphs", content, StringComparison.Ordinal);
            Assert.Contains("rigid_sockets", content, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task ExecuteAgentToolJsonAsync_InterceptsSolveBioTransitionAcrossStations()
    {
        var docsRoot = ResolveWorkspaceRootWithDocs();
        var mappingPath = ResolveBoneMappingFileForTests();
        var logs = new List<string>();
        var cliErrors = new List<string>();

        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var receivedActions = new List<string>();
        var appliedPayloads = new List<string>();

        using var serverCts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var serverTask = Task.Run(async () =>
        {
            for (var i = 0; i < 4 && !serverCts.IsCancellationRequested; i++)
            {
                using var client = await listener.AcceptTcpClientAsync(serverCts.Token);
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
                var line = await reader.ReadLineAsync(serverCts.Token);
                if (string.IsNullOrWhiteSpace(line)) continue;

                using var doc = JsonDocument.Parse(line);
                var action = doc.RootElement.TryGetProperty("action", out var aProp) ? aProp.GetString() ?? string.Empty : string.Empty;
                receivedActions.Add(action);

                string responseJson;
                if (action == "capture_scene_pose_hierarchy")
                {
                    var isUnity = i >= 2;
                    if (isUnity)
                    {
                        responseJson = JsonSerializer.Serialize(new
                        {
                            ok = true,
                            output = "Captured Unity scene",
                            error = "",
                            data = new
                            {
                                active_station = "Unity",
                                skeleton_type = "UnityHumanoid",
                                archetype = "humanoid",
                                armature_name = "HeroUnityRig",
                                bones = new[]
                                {
                                    new
                                    {
                                        name = "Hips",
                                        parent_name = (string?)null,
                                        world_position = new { x = 0.0, y = 0.95, z = 0.0 },
                                        world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        local_position = new { x = 0.0, y = 0.95, z = 0.0 },
                                        local_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        scale = new { x = 1.0, y = 1.0, z = 1.0 },
                                        calibrated_length_cm = 0.0
                                    },
                                    new
                                    {
                                        name = "RightHand",
                                        parent_name = (string?)"Hips",
                                        world_position = new { x = 0.35, y = 1.25, z = 0.0 },
                                        world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        local_position = new { x = 0.35, y = 0.30, z = 0.0 },
                                        local_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        scale = new { x = 1.0, y = 1.0, z = 1.0 },
                                        calibrated_length_cm = 25.0
                                    }
                                },
                                prop_nodes = new[]
                                {
                                    new
                                    {
                                        name = "Weapon_Right",
                                        parent_name = "Hips",
                                        world_position = new { x = 0.38, y = 1.25, z = 0.10 },
                                        world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        scale = new { x = 1.0, y = 1.0, z = 1.0 }
                                    }
                                }
                            }
                        });
                    }
                    else
                    {
                        responseJson = JsonSerializer.Serialize(new
                        {
                            ok = true,
                            output = "Captured Blender scene",
                            error = "",
                            data = new
                            {
                                active_station = "Blender",
                                skeleton_type = "Genesis8Female",
                                archetype = "humanoid",
                                armature_name = "Genesis8Rig",
                                bones = new[]
                                {
                                    new
                                    {
                                        name = "pelvis",
                                        parent_name = (string?)null,
                                        world_position = new { x = 0.0, y = 0.0, z = 95.0 },
                                        world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        local_position = new { x = 0.0, y = 0.0, z = 95.0 },
                                        local_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        scale = new { x = 1.0, y = 1.0, z = 1.0 },
                                        calibrated_length_cm = 0.0
                                    },
                                    new
                                    {
                                        name = "hand_r",
                                        parent_name = (string?)"pelvis",
                                        world_position = new { x = 35.0, y = 0.0, z = 125.0 },
                                        world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        local_position = new { x = 35.0, y = 0.0, z = 30.0 },
                                        local_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        scale = new { x = 1.0, y = 1.0, z = 1.0 },
                                        calibrated_length_cm = 25.0
                                    }
                                },
                                prop_nodes = new[]
                                {
                                    new
                                    {
                                        name = "Weapon_Right",
                                        parent_name = "pelvis",
                                        world_position = new { x = 38.0, y = -8.0, z = 125.0 },
                                        world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        scale = new { x = 1.0, y = 1.0, z = 1.0 }
                                    }
                                }
                            }
                        });
                    }
                }
                else
                {
                    appliedPayloads.Add(line);
                    responseJson = JsonSerializer.Serialize(new
                    {
                        ok = true,
                        output = $"Applied {action}",
                        error = ""
                    });
                }

                var respBytes = Encoding.UTF8.GetBytes(responseJson + "\n");
                await stream.WriteAsync(respBytes, serverCts.Token);
                await stream.FlushAsync(serverCts.Token);
            }
        }, serverCts.Token);

        try
        {
            var settings = new AppSettings
            {
                WorkspaceRoot = docsRoot,
                BoneMappingFilePath = mappingPath,
                PreferBlenderHeadless = false,
                BlenderExePath = string.Empty,
                BlenderLivePort = port,
                UnityLivePort = port,
                UnloadModelBeforeHeavy3DStep = false,
                AutoYieldTo3DEditor = false
            };

            var processRunner = new ProcessRunnerService();
            using var localAi = new LocalAiService(processRunner);
            var vm = new AiCopilotViewModel(
                () => settings,
                () => null,
                () => null,
                () => new DraftAssetSnapshot("HeroAsset", AssetType.Character, TransferDirection.ToModKit, SkeletonType.Genesis8Female, SkeletonType.InzoiBase, string.Empty, string.Empty),
                localAi,
                processRunner,
                msg => logs.Add(msg),
                err => cliErrors.Add(err));

            const string agentToolReply = """
            ```agent_tool
            {
              "action": "solve_bio_transition",
              "archetype": "humanoid",
              "fps": 30,
              "start_frame": 0,
              "end_frame": 12,
              "easing": "ease_in_out_back",
              "calibrate_morphed_bone_lengths": true,
              "ik_limbs": { "floor_level": 0.0, "locked_effectors": [] },
              "auto_jcm_morphs": { "enabled": true, "include_clothing_meshes": true },
              "procedural_physics": { "breathing": { "enabled": true } },
              "rigid_sockets": [
                { "prop_node": "Weapon_Right", "attach_bone": "hand_r", "maintain_initial_offset": true }
              ]
            }
            ```
            """;

            var blenderResult = await vm.ExecuteAgentToolJsonAsync(CopilotContext.Blender, agentToolReply, settings);
            Assert.False(blenderResult.StopLoop);
            Assert.Contains("[РЕЗУЛЬТАТ solve_bio_transition OK]", blenderResult.Observation, StringComparison.Ordinal);
            Assert.Contains("Кадров=13", blenderResult.Observation, StringComparison.Ordinal);
            Assert.Contains("Сокетов=1", blenderResult.Observation, StringComparison.Ordinal);

            const string unityJsonFallback = """
            ```json
            {
              "action": "solve_bio_transition",
              "archetype": "humanoid",
              "fps": 30,
              "start_frame": 0,
              "end_frame": 8,
              "ik_limbs": { "floor_level": 0.0, "locked_effectors": [] },
              "rigid_sockets": [
                { "prop_node": "Weapon_Right", "attach_bone": "RightHand", "maintain_initial_offset": true }
              ]
            }
            ```
            """;

            var unityResult = await vm.ExecuteAgentToolJsonAsync(CopilotContext.Unity, unityJsonFallback, settings);
            Assert.False(unityResult.StopLoop);
            Assert.Contains("[РЕЗУЛЬТАТ solve_bio_transition OK]", unityResult.Observation, StringComparison.Ordinal);
            Assert.Contains("Unity", unityResult.Observation, StringComparison.Ordinal);
            Assert.Contains("Кадров=9", unityResult.Observation, StringComparison.Ordinal);

            var modKitResult = await vm.ExecuteAgentToolJsonAsync(CopilotContext.ModKit, agentToolReply, settings);
            Assert.Contains("[ОШИБКА solve_bio_transition]", modKitResult.Observation, StringComparison.Ordinal);

            await serverTask;
            Assert.Equal(4, receivedActions.Count);
            Assert.Equal("capture_scene_pose_hierarchy", receivedActions[0]);
            Assert.Equal("apply_baked_animation", receivedActions[1]);
            Assert.Equal("capture_scene_pose_hierarchy", receivedActions[2]);
            Assert.Equal("apply_baked_animation", receivedActions[3]);
            Assert.Equal(2, appliedPayloads.Count);
            Assert.Contains("\"Weapon_Right\"", appliedPayloads[0], StringComparison.Ordinal);
            Assert.Contains("\"Weapon_Right\"", appliedPayloads[1], StringComparison.Ordinal);
            Assert.Empty(cliErrors);
        }
        finally
        {
            serverCts.Cancel();
            listener.Stop();
        }
    }

    [Fact]
    public void ParseMessageSegments_InfersEditorTargetsAndSkipsAgentToolFence()
    {
        var markdown = """
                       Сначала выполним шаг агента:
                       ```agent_tool
                       {"tool":"inspect_scene"}
                       ```
                       Вот готовый скрипт Blender:
                       ```python
                       import bpy
                       bpy.ops.object.select_all(action='SELECT')
                       ```
                       И скрипт для Unity:
                       ```csharp
                       using UnityEditor;
                       public class TestImport {}
                       ```
                       """;

        var segments = AiCopilotViewModel.ParseMessageSegments(markdown, CopilotContext.General);

        var codeBlocks = segments.Where(s => s.IsCode).Select(s => s.CodeBlock!).ToList();
        Assert.Equal(2, codeBlocks.Count);
        Assert.Equal(NodeType.Blender, codeBlocks[0].TargetTool);
        Assert.Equal(NodeType.Unity, codeBlocks[1].TargetTool);
        Assert.DoesNotContain(segments, s => (s.Text ?? string.Empty).Contains("inspect_scene", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(-5, 14)]
    [InlineData(0, 14)]
    [InlineData(1, 5)]
    [InlineData(5, 5)]
    [InlineData(14, 14)]
    [InlineData(22, 22)]
    [InlineData(30, 30)]
    [InlineData(99, 30)]
    public void NormalizeCopilotAgentSteps_ClampsOutOfRangeValues(int rawSteps, int expectedSteps)
    {
        Assert.Equal(expectedSteps, AppSettings.NormalizeCopilotAgentSteps(rawSteps));
    }

    [Fact]
    public void AppSettings_SaveAndLoad_ClampsMaxCopilotAgentStepsAndUsesDefaultWhenMissing()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"U3DH_SettingsTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var settingsPath = Path.Combine(tempDir, "settings.json");

            var defaults = new AppSettings();
            Assert.Equal(AppSettings.DefaultMaxCopilotAgentSteps, defaults.MaxCopilotAgentSteps);

            defaults.MaxCopilotAgentSteps = 99;
            defaults.Save(settingsPath);

            var reloaded = AppSettings.Load(settingsPath);
            Assert.Equal(AppSettings.MaxCopilotAgentStepsLimit, reloaded.MaxCopilotAgentSteps);

            File.WriteAllText(settingsPath, """{"MaxCopilotAgentSteps": 2}""");
            var tooLow = AppSettings.Load(settingsPath);
            Assert.Equal(AppSettings.MinCopilotAgentSteps, tooLow.MaxCopilotAgentSteps);

            File.WriteAllText(settingsPath, """{"LocalAiBaseUrl": "http://localhost:1234/v1"}""");
            var missingField = AppSettings.Load(settingsPath);
            Assert.Equal(AppSettings.DefaultMaxCopilotAgentSteps, missingField.MaxCopilotAgentSteps);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void BuildAgentToolSignature_IgnoresWhitespaceAndPropertyOrder()
    {
        var sigA = AiCopilotViewModel.BuildAgentToolSignature(
            "set_morphs",
            """{ "tool": "set_morphs", "target": "Genesis8Female", "morphs": { "WaistWidth": 0.4, "EarPointed": 1.0 } }""");

        var sigB = AiCopilotViewModel.BuildAgentToolSignature(
            "SET_MORPHS",
            """{"morphs":{"EarPointed":1.0,"WaistWidth":0.4},"target":"Genesis8Female","tool":"SET_MORPHS"}""");

        var sigDifferent = AiCopilotViewModel.BuildAgentToolSignature(
            "set_morphs",
            """{"tool":"set_morphs","target":"Genesis8Female","morphs":{"EarPointed":0.5,"WaistWidth":0.4}}""");

        Assert.Equal(sigA, sigB);
        Assert.NotEqual(sigA, sigDifferent);
    }

    [Fact]
    public void EvaluateConsecutiveToolCall_DetectsRepeatAndBreaksOnThirdConsecutiveCall()
    {
        var first = AiCopilotViewModel.EvaluateConsecutiveToolCall(
            "inspect_scene",
            """{"tool":"inspect_scene"}""",
            previousSignature: null,
            previousRepeatCount: 0);
        Assert.False(first.IsDuplicateLoop);
        Assert.False(first.ShouldBreakLoop);
        Assert.Equal(1, first.RepeatCount);

        var second = AiCopilotViewModel.EvaluateConsecutiveToolCall(
            "inspect_scene",
            "{ \n \"tool\" : \"INSPECT_SCENE\" \n}",
            first.Signature,
            first.RepeatCount);
        Assert.True(second.IsDuplicateLoop);
        Assert.False(second.ShouldBreakLoop);
        Assert.Equal(2, second.RepeatCount);

        var third = AiCopilotViewModel.EvaluateConsecutiveToolCall(
            "inspect_scene",
            """{"tool":"inspect_scene"}""",
            second.Signature,
            second.RepeatCount);
        Assert.True(third.IsDuplicateLoop);
        Assert.True(third.ShouldBreakLoop);
        Assert.Equal(3, third.RepeatCount);

        var changed = AiCopilotViewModel.EvaluateConsecutiveToolCall(
            "search_morphs",
            """{"tool":"search_morphs","query":"ears"}""",
            third.Signature,
            third.RepeatCount);
        Assert.False(changed.IsDuplicateLoop);
        Assert.False(changed.ShouldBreakLoop);
        Assert.Equal(1, changed.RepeatCount);
    }

    [Fact]
    public async Task FloatingAgentStepStatus_And_LatestAgentOutputText_TrackStationSwitchToolAndClear()
    {
        var docsRoot = ResolveWorkspaceRootWithDocs();
        var mappingPath = ResolveBoneMappingFileForTests();
        var settings = new AppSettings
        {
            WorkspaceRoot = docsRoot,
            BoneMappingFilePath = mappingPath,
            UnloadModelBeforeHeavy3DStep = false,
            AutoYieldTo3DEditor = false
        };

        var processRunner = new ProcessRunnerService();
        using var localAi = new LocalAiService(processRunner);
        var vm = new AiCopilotViewModel(
            () => settings,
            () => null,
            () => null,
            () => new DraftAssetSnapshot("FloatingTest", AssetType.Character, TransferDirection.ToModKit, SkeletonType.Genesis8Female, SkeletonType.InzoiBase, string.Empty, string.Empty),
            localAi,
            processRunner,
            _ => { },
            _ => { });

        Assert.Contains("DAZ", vm.FloatingAgentStepStatus, StringComparison.Ordinal);

        vm.SelectedContext = CopilotContext.Blender;
        Assert.Contains("Blender", vm.FloatingAgentStepStatus, StringComparison.Ordinal);

        Assert.True(vm.HasLatestAgentOutput);

        var modKitRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.ModKit,
            """
            ```agent_tool
            {"action":"solve_bio_transition"}
            ```
            """,
            settings);
        Assert.Contains("[ОШИБКА solve_bio_transition]", modKitRes.Observation, StringComparison.Ordinal);

        Assert.True(vm.ClearChatCommand.CanExecute(null));
        vm.ClearChatCommand.Execute(null);
        Assert.False(vm.HasLatestAgentOutput);
        Assert.Equal(string.Empty, vm.LatestAgentOutputText);
        Assert.Contains("Blender", vm.FloatingAgentStepStatus, StringComparison.Ordinal);
    }
}

```

### `AGENTS.md` (96 строк)

```markdown
# AGENTS.md — как в этом репозитории работают ИИ-агенты

Проект **Universal 3D Hub** дописывают два ИИ по очереди через GitHub. Если вы — агент,
пришедший в этот репозиторий, сначала прочитайте это.

## Что это за проект

Десктопный оркестратор (C# `.NET 9 WPF`, Win64) и набор мостов для DAZ Studio, Blender, 3ds Max,
inZOI ModKit, UE5, Unity. Внутри — единый 3D-копилот: цикл «модель → `agent_tool` → результат → шаг».

| Путь | Что там |
|---|---|
| `Universal3DHub/Universal3DHub/` | приложение: `Services/` (включая `ImageTo3dService.cs`), `ViewModels/`, `Views/`, `Models/` |
| `Universal3DHub/Universal3DHub.Tests/` | xUnit-тесты (единственный автоматический контроль качества) |
| `Scripts/` | мосты и воркеры: `daz_live_exec.dsa`, `blender_live_addon.py`, `blender_worker.py`, `i23d_worker.py`, `comfyui_image_to_3d_workflow.json`, `max_*`, `ue5_*`, `UnityLiveBridge.cs` |
| `Docs/skills/` | 17 скиллов по морфам, одежде, моделированию, анимации, материалам и image-to-3D (сверено по `ContextLoaderAndCopilotTests`) |
| `bone_mapping.json` | карта костей G1–G9 ↔ inZOI/UE5/Unity (1 МБ, 9 профилей) |
| `handoff/` | почтовый ящик между агентами, читать `handoff/PROTOCOL.md` |
| `tools/` | `make_bundle.py`, `apply_answer.py`, `verify.ps1` |

## Матрица возможностей 6 станций (`StationCapabilities`)

| Станция | Транспорт | Оси / Единицы / Нормали | `exec` | `export_fbx` / `export_station_fbx` | `capture_qa_views` | `scene_qa` (`validate_*`) | Blender `--background` fallback |
|---|---|---|---|---|---|---|---|
| **DAZ Studio** | FileQueue (`daz_live_exec.dsa`) | `+Y` up, `+Z` fwd, `1 cm`, OpenGL | ДА (строго ES5) | ДА (`DzFbxExporter`) | ДА (4 PNG) | ДА | ДА |
| **Blender** | Headless + TCP `:17346` | `+Z` up, `-Y` fwd, `100 cm`, OpenGL | ДА (`bpy`) | ДА (пресеты 6 станций) | ДА (Workbench) | ДА (`BVHTree`) | Основной |
| **3ds Max** | TCP `:17347` (`max_live_listener.py`) | `+Z` up, `-Y` fwd, `1 cm`, DirectX | ДА (`pymxs`) | ДА | ДА (4 PNG) | Fallback Blender | ДА |
| **inZOI ModKit** | Staging + Disk Audit | `+Z` up, `+X` fwd, `1 cm`, DirectX | **НЕТ** | Fallback Blender (`export_modkit_fbx`) | Fallback Blender | `prepare_modkit_package` + Blender | ДА |
| **Unreal Engine 5** | TCP `:17348` (`ue5_live_bridge.py`) | `+Z` up, `+X` fwd, `1 cm`, DirectX | ДА (`unreal`) | ДА (`ExporterFBX`) | ДА (Slate 4 PNG) | Fallback Blender | ДА |
| **Unity Editor** | TCP `:17349` (`UnityLiveBridge.cs`) | `+Y` up, `+Z` fwd, `100 cm`, OpenGL | **НЕТ** (запрещён) | ДА (FBX Exporter / fallback) | ДА (`Camera` -> PNG) | ДА (`validate_unity_asset`) | ДА |

Сквозные `agent_tool` Копилота: `inspect_scene`, `export_station_fbx`, `capture_qa_views` (`render_qa_check`), `validate_scene_qa`, `validate_unity_asset` (только Unity), `prepare_modkit_package` (`modkit_qa_report.json`), `solve_bio_transition` (инструмент image-to-3D добавляется в Фазе 3). Подробный профиль активной станции подмешивается в промпт автоматически через `StationCapabilities.ForContext`.

## Правила

1. **Один источник правды — `main`.** Никаких «у меня локально новее».
2. **Перед работой** посмотрите `handoff/STATE.json`: если `turn` не ваш — не пишите код.
3. **Пакет контекста** собирается скриптом: `python tools/make_bundle.py <ID>`.
4. **Проверка обязательна:** `pwsh tools/verify.ps1`. Красное — не коммитим.
5. **Один патч — одна задача.** Попутные «улучшения» запрещены.
6. **Не трогать** `bone_mapping.json` без отдельной задачи и теста на обратимость.
7. **Ассеты DAZ** (`.duf`, морфы, dForce, купленная одежда) в репозиторий не попадают: лицензия MIT их не покрывает.
8. **Ограничения движков:** в `Scripts/*.dsa` — строго ES5 (без `let`, `const`, `=>`, шаблонных строк); в `Scripts/UnityLiveBridge.cs` команда `exec` запрещена; во всех 3D-редакторах обязателен явный `undo`.

## Команды

```powershell
dotnet build "Universal3DHub/Universal3DHub.sln" -c Release -r win-x64
dotnet test  "Universal3DHub/Universal3DHub.sln" -c Release
powershell -ExecutionPolicy Bypass -File tools\verify.ps1   # всё сразу
python tools/make_bundle.py T-108           # пакет контекста для второй стороны
python tools/apply_answer.py T-108          # применить ответ второй стороны
```

## Текущее состояние

- `handoff/ROADMAP.md` — очередь задач и оценки.
- `handoff/KNOWN-ISSUES.md` — что сейчас не проходит проверку.
- `handoff/tasks/<ID>/` — конкретная задача: `brief.md`, `files.txt`, `bundle.md`, `answer.md`.

## Чего здесь нет и правила генерации

ИИ **не** управляет DAZ Studio и Blender в этом репозитории: приложение делает это на
машине пользователя. Не обещайте в коде больше, чем умеют `bpy`, `pymxs` и DAZ Script.

Правила геометрии и генерации (для всех агентов):

1. **Сырые вершины запрещены.** Модель не выдаёт списки координат: геометрия создаётся
   либо детерминированными операциями (`blender_ops_*`, рецепты `PipelineRecipeService`),
   либо процедурным `bpy`-скриптом со всеми размерами как константами вверху файла,
   либо через локальный image-to-3D бэкенд (планируется в Фазе 3, `T-124`–`T-131`;
   локальные бэкенды — основной путь, облачные включаются только пользователем).
2. **Выбор инструмента:** параметрическая форма (мебель, посуда, техника) — процедурный
   `bpy` или операции; форма с фото/скрина — image-to-3D генерация (батч 3–4 `seed`,
   выбор лучшего по QA-рендеру). Для органики генератор даёт черновую базу, детальная
   проработка — скульптурные операции Blender и существующие скиллы морфов/одежды.
3. **Спека перед генерацией:** перед запуском image-to-3D собирается `i23d_spec.json`,
   пользователю показывается план простым языком (что генерируется, чем, в каком порядке)
   и ожидается подтверждение (`status = awaiting_confirmation`). Кости/риг спека не обещает
   от воркера — их источник указывается честно (скиллы риггинга, `fit_clothing_layers` или «не требуется»).
4. **Направление потока:** Blender / 3ds Max / DAZ — источники и цех доводки;
   Unity / UE5 / ModKit — только конечные точки после обработки. Не редактируйте
   контент «на месте» в движках: правка — в Blender/Max, затем реэкспорт.
5. **Результат генератора — статический пропс** (GLB/FBX): без рига, морфов и
   Genesis-веса; кости, одежда и ткань навешиваются отдельным шагом в Blender/Max/DAZ при выборе
   в спеке. В DAZ это пропс, не фигура. Provenance обязателен: модель, `seed`,
   путь к референсу, качество (`draft`/`final`/`best`).
6. **VRAM-дисциплина:** генерация всегда пакетом (все `seed` за один запуск воркера),
   без пинг-понга «генерация → вопрос к LLM → генерация». Перед запуском воркера
   LLM-станция выгружается через диспетчер VRAM.
7. **Лицензии и ответственность:** проверяйте лицензию выбранного бэкенда в реестре;
   студенческие лицензии 3ds Max не годятся для коммерческих ассетов; сгенерированные
   по чужим фото брендированные объекты — не для распространения; пользователь самостоятельно
   несёт полную ответственность за соблюдение EULA стороннего ПО.
8. **Ассеты DAZ** (`.duf`, морфы, dForce, купленная одежда) в репозиторий не попадают:
   лицензия MIT их не покрывает (правило №7 из общего списка сохраняется).
```

### `README.md` (169 строк)

```markdown
# Universal 3D Hub — Мульти-движковая 3D-платформа и Единый 3D-Копилот (DAZ ↔ Blender 4.2–5.2 ↔ 3ds Max ↔ inZOI ModKit / UE5 / Unity)

![Universal 3D Hub — главное окно и 3D-Копилот](Docs/screenshot.jpg)

**Universal 3D Hub** — это настольный оркестратор для Windows (C# `.NET 9.0 WPF`, Win64), набор 3D-скриптов (`bpy`, `pymxs`, DAZ Script, UE5 Python, Unity C# Editor) и единый сквозной **3D-Копилот (VLM + LLM)** для автоматизированной и творческой работы с персонажами, одеждой, волосами, пропсами, позами, мимикой и анимациями между **DAZ Studio (Genesis 1 / 2 / 3 / 8 / 9)**, **Blender 4.2–5.2**, **Autodesk 3ds Max 2024+**, **inZOI ModKit**, **Unreal Engine 5** и **Unity (URP / HDRP)**.

> **Статус проекта: Открытое тестирование (Этап 5)**  
> Репозиторий и пакет предназначены для моддеров inZOI, 3D-художников и инди-разработчиков на UE5 / Unity. При любых сбоях используйте кнопку **«Скопировать полный отчет об ошибке»** и приложите текст в GitHub Issues или комментарии на Nexus Mods.

**Архитектура и разработка с помощью ИИ**
> Концепция Hub-and-Spoke маршрутизатора, контракт данных (`Docs/modkit_rules.md`), методика снятия эталонных дампов скелетов (`inzoi_skeleton_spec`, `daz_g8_spec`) и поэтапная спецификация разработки подготовлены при участии **Google Gemini**.  
> Архитектура пайплайна, математика пересчета скелетов, WPF-приложение и скрипты-бриджи разработаны в **[Google AI Studio](https://aistudio.google.com/)** с использованием модели **Gemini**.

---

## Основные возможности (Этап 5)

### 1. Визуальный конструктор маршрутов (`Auto` и `Manual`)
- Свободная сборка цепочки из **7 узлов**: **`DAZ`**, **`Blender`**, **`Max3ds`**, **`LocalAI`**, **`ModKit`**, **`Unreal`** и **`Unity`** с сохранением состояния и творческой памяти в `manifest.json`.
- **5 готовых пресетов в один клик:**
  - **`DAZ → Blender → AI → Max → ModKit`** — полный цикл с VLM-инспекцией и ручной симуляцией ткани/проверкой в 3ds Max;
  - **`DAZ → Blender → ModKit`** — ускоренный автоматический перенос в inZOI ModKit;
  - **`DAZ → Blender → UE5`** — подготовка `SK_`/`SM_`/`A_` FBX, DirectX PBR текстур и авто-импорт в Unreal Engine 5;
  - **`DAZ → Blender → Unity`** — пересчёт в `Y-Up` метры (`0.01`), `UnityHumanoid` и URP/HDRP текстур + настройка `ModelImporter`;
  - **`ModKit → Blender → AI → DAZ`** — обратный перенос ассетов игры на любое поколение DAZ Genesis 1–9.
- Режим **`Auto` / `Manual`** на каждом узле с автоматическими резервными копиями FBX в `Backups/` перед ручными и ИИ-шагами.

### 2. Мульти-движковый маппинг скелетов (`bone_mapping.json` v3.0.0)
- **9 исходных профилей DAZ:** `Genesis 1` (`F/M`, T-Pose, 72 кости), `Genesis 2` (`F/M`, T-Pose, 80 костей), `Genesis 3` (`F/M`, T-Pose, 172 кости), `Genesis 8` (`F/M`, A-Pose, 170 костей), `Genesis 9` (`Unisex`, A-Pose, 143 кости). Автоопределение по костям сцены и склейка `.001+` дубликатов.
- **3 целевых профиля движков (`targetProfiles`):**
  - **`InzoiBase` (`inZOI ModKit`):** `Z-Up`, `-Y` вперёд, `1 unit = 1 cm`, корень `root`, A-Pose, лимит **4 кости** на вершину + `Normalize All`, поправка роста по эталону `Zoi_*_Body.fbx` (отключается опцией **`PreserveCustomProportions`** для карликов, детей и гигантов).
  - **`Ue5Mannequin` (`Unreal Engine 5`):** `Z-Up`, `-Y` вперёд, `1 unit = 1 cm`, корень `root`, лимит 4–8 костей, поддержка IK-helper костей (`ik_foot_*`, `ik_hand_*`) и `Ue5Mannequin` маппинга.
  - **`UnityHumanoid` (`Unity URP / HDRP`):** левосторонняя **`Y-Up`**, `+Z` вперёд, **`1 unit = 1 m`** (автоматический `global_scale = 0.01` при экспорте из Blender и `ModelImporter.globalScale = 0.01f` в Unity), имена костей стандарта **Mecanim Humanoid** (`Hips`, `Spine`, `Chest`, `UpperChest`, `Neck`, `Head`, `LeftUpperArm` и т.д.).
- **Гибкие правила слияния весов:**
  - **Twist-кости:** 1:1 по умолчанию или слияние в родителя;
  - **Грудные кости (`lPectoral/rPectoral`):** слияние в `spine_05` по умолчанию (для одежды) или сохранение 1:1 (`clavicle_pec_l/r`);
  - **Лицо и анатомия:** 77 лицевых костей DAZ G8 при риге без мимики сливаются в `head` (при этом флаг `ExportMorphs = true` сохраняет все морфы как BlendShapes/Shape Keys); флаг `ExportAnatomicalMeshes` пробрасывает анатомические дополнения со слиянием лишних костей в `pelvis`.

### 3. Одежда, статика (`UCX_`, `UV1`), Автоперенос материалов (`materials_spec.json`) и PBR
- **Авто-подгонка одежды (`Clothing`/`Hair`):** перенос весов и подгонка посадки по `Zoi_Female_Body.fbx` / `Zoi_Male_Body.fbx` (с уважением `PreserveCustomProportions`).
- **Статические пропсы (`StaticProp`):** авто-генерация коллизий **`UCX_<MeshName>`** и второго UV-канала лайтмапы **`UV1`**.
- **Автоперенос параметров материалов (`materials_spec.json`):** `blender_worker.py` извлекает значения `Principled BSDF` (`baseColor`, `metallic`, `roughness`, `specular`, `emissionColor`, `emissionStrength`, `alphaMode`), сохраняет `materials_spec.json` в папку задачи и автоматически создаёт/настраивает `MaterialInstanceConstant` в UE5 или URP/HDRP `.mat` в Unity при активном Live Bridge.
- **Конвейер текстур (`TexturePipelineService`) для 3 стандартов (`TargetTextureProfile`):**
  - **`Ue5Inzoi` (UE5 & inZOI ModKit):** `_D` (Albedo), `_N` (**авто-инверсия канала Y** OpenGL → DirectX), `_ORM` (`R=AO, G=Roughness, B=Metallic`), `_M` (Opacity/Mask).
  - **`UnityHdrp` (Unity HDRP):** `_Albedo`, OpenGL `_Normal` (**без инверсии Y**), `_MaskMap` (`R=Metallic, G=AO, B=255, A=Smoothness = 255 - Roughness`).
  - **`UnityUrp` (Unity URP):** `_Albedo`, OpenGL `_Normal` (**без инверсии Y**), `_MetallicSmoothness` (`RGB=Metallic, A=Smoothness`).
- **Вкладка «Превью и текстуры» и «Пакетная очередь»:** встроенный галерейный просмотр `preview_*.png` и PBR-текстур с размерами и QA-статусом, а также пакетная обработка очереди FBX-файлов/папок.

### 4. Единый сквозной 3D-Копилот (`Stateful Copilot`), Творческая память и Эстафета на 6 станций
- **Единый напарник (1 активная станция за раз под 8 ГБ VRAM):** переключение между **`DAZ 3D`**, **`Blender`**, **`3ds Max`**, **`inZOI ModKit`**, **`Unreal UE5`**, **`Unity`** и диспетчером **`Hub`**. При переходе Hub отключает предыдущую станцию, выгружает VRAM (если включено), экспортирует/проверяет/импортирует ассет и передаёт эстафету следующему агенту.
- **Общая творческая память проекта (`CreativeContext` в `manifest.json`):** сквозной контекст хранит текущую цель, целевой движок, применённые морфы/Shape Keys, правки анимации и поз, изменения материалов/света, список обнаруженных плагинов/аддонов на каждой станции и историю переходов (`HandoffHistory`). При смене станции чужие блоки кода автоматически скрываются из промпта, чтобы модель не путала синтаксис (`bpy` / `pymxs` / `.dsa` / `unreal` / `UnityEditor`).
- **Интерактивное творчество в сцене (не только экспорт):**
  - инспекция **установленных плагинов/аддонов**, морфов/Shape Keys, материалов и ключевых кадров/Actions;
  - создание и правка **анимаций на таймлайне (30 FPS)**, **поз и зеркалирования**, **Shape Keys / Morpher / BlendShapes**, **материалов (Principled BSDF / `Specular IOR Level` в Blender 4.2–5.2 / URP-HDRP / UE5 MaterialInstance)**, **света/HDRI**, **WAV-звука**, а также работа с **нестандартными пропорциями (карлик/гигант, уши, клыки)**;
  - поддержка **Blender 4.2–5.2** (без устаревшего `use_auto_smooth`, корректные **Slotted Actions** для Blender 4.4–5.x).
- **Модульная база знаний (`Docs/`: 21 документ, 17 скиллов):** компактные скиллы подгружаются точечно по активной станции и ключевым словам в запросе пользователя (анимация, позы, морфы, моделирование, материалы + локальная генерация SD/Flux, свет, звук, пропорции и гибриды, UE5, Unity).
- **Расширенные инструменты Копилота (завершенный этап `T-001`–`T-019b` + `T-009`):** быстрый индекс библиотек DAZ (`DazLibraryIndexService`), 4-ракурсный QA-рендер для VLM (`render_qa_check`), геометрический аудит (`validate_scene_qa`), Blender `--background` headless режим, JSON-рецепты (`run_recipe`), 2-костный IK стоп, послойная подгонка одежды/гардероба, смена материалов в Blender/DAZ, смысловое позирование по `world_bbox`, кросс-конвертация Genesis `G1–G9`, сборка гибридных существ (`centaur`, `fairy_winged`, `harpy`, `naga_lamia`) и локальная генерация/валидация PBR-текстур SD/Flux (`generate_pbr_texture`).
- **Живой стриминг SSE, кнопка «Стоп» и автосохранение чата:** ответы Копилота выводятся в реальном времени по мере генерации токенов, прерываются кнопкой **«Стоп»**, а история диалога автоматически сохраняется в `%LOCALAPPDATA%\Universal3DHub\copilot_history.json` и папке активной задачи.
- **Быстрый интерактивный режим для Agent Orchestrator:** при подключении к `:5055/v1` включённая опция **`UseAgentOrchestratorFastForCopilot`** автоматически использует `agent-orchestrator-fast` в живом чате (ускоренные ответы без ожидания 3 ролей), оставляя `agent-orchestrator-auto` для автономного узла `LocalAI` в маршруте.

### 5. Шесть Живых мостов (`Live Command Bridge`) с 1-клик установкой и безопасным Undo
- **Быстрая установка прямо из «Настроек» (вкладка 1):** кнопки **`Установить аддон в Blender`** (во все найденные версии `%APPDATA%\Blender Foundation\Blender\*`), **`Установить UnityLiveBridge.cs`** (в `<UnityProject>\Assets\Editor\`) и **`Скопировать мост UE5 (.py)`** (в папку проектов UE5 + путь в буфер обмена для *Startup Scripts*).

| Станция | Адрес / Механизм | Скрипт-мост | Ключевые возможности |
| --- | --- | --- | --- |
| **Blender 4.2–5.x** | TCP `127.0.0.1:17346` | `Scripts/blender_live_addon.py` (v1.5.0) | `bpy.app.timers` + `undo_push`; инспекция аддонов/Shape Keys/материалов/Slotted Actions; экспорт под ModKit, UE5 и Unity (`0.01`). |
| **Autodesk 3ds Max 2024+** | TCP `127.0.0.1:17347` | `Scripts/max_live_listener.py` | `PySide` + `pymxs.undo`; инспекция `Skin`, `Morpher`, плагинов, рендера и материалов; `set_morpher_channels`. |
| **Unreal Engine 5** | TCP `127.0.0.1:17348` | `Scripts/ue5_live_bridge.py` | Slate post-tick + `ScopedEditorTransaction`; импорт FBX/текстур, автонастройка `MaterialInstanceConstant` по `materials_spec.json` (`apply_materials_spec`). |
| **Unity Editor** | TCP `127.0.0.1:17349` | `Scripts/UnityLiveBridge.cs` | `InitializeOnLoad` + `EditorApplication.update` + `Undo`; `Humanoid ModelImporter (0.01)`, авто-создание URP/HDRP `.mat` по `materials_spec.json`, BlendShapes. |
| **DAZ Studio 4.x** | Watch / Queue (`%LOCALAPPDATA%`) | `Scripts/daz_live_exec.dsa` | `beginUndo()/acceptUndo()`; мгновенный поиск морфов сцены (`search_morphs`), поиск по 2 личным библиотекам DAZ, плагины `App.getPluginMgr()`, позы и ключи. |
| **inZOI ModKit** | Workspace QA | `LiveBridgeService.InspectModKitWorkspaceAsync` | Аудит FBX, `UnmappedBones`, слотов материалов `MI_*` и карт UE5 (`_D`, `_N`, `_ORM`, `_M`). |

### 6. Удобство работы рядом с 3D-редактором, Диагностика, Автотесты (`xUnit`) и Веб-инспектор
- **Работа без перекрытия 3D-редактора (`Не перекрывать 3D` + `Мини-чат` + `Окошко команд`):** переключатель в верхней панели (включён по умолчанию) уводит Hub на задний план (`HWND_BOTTOM`) после живых команд и запускает команды DAZ отвязанно, чтобы Hub не всплывал поверх DAZ/Blender; **`Мини-чат`** оставляет компактный чат, а кнопка **`Окошко команд`** открывает отдельное перетаскиваемое плавающее окно поверх любой 3D-программы (только ввод команд, `Ctrl+Enter`, `Стоп` и `Скриншот F9`). В Копилоте увеличено поле ввода команд, а панель ошибок уменьшена и оснащена `GridSplitter`.
- **2 личные библиотеки DAZ и мгновенный поиск морфов:** в Настройках задаются 2 приоритетных каталога контента DAZ (без долгого сканирования всех стандартных папок и внутренних `.dsf`), а инструмент **`search_morphs`** за секунды находит нужный модификатор прямо в памяти сцены.
- **Скриншот активного окна (`F9` / глобально `Ctrl+Shift+F9`)** отправляется в VLM-модель для анализа сетки, рига или ошибок.
- **Темы оформления:** `Система` / `Светлая` / `Темная` с поддержкой тёмной рамки окна Windows (DWM API).
- **Диагностика (`Doctor`)** проверяет пути, все 9 скриптов-бриджей, `bone_mapping.json v3.0.0` (9 исходных + 3 целевых профиля), базу `Docs/`, подключение ИИ и все 6 живых мостов.
- **Автотесты и CI (`.github/workflows/ci.yml`):** проект **`Universal3DHub.Tests`** (xUnit, **200/200 зелёных тестов**) проверяет маппинг костей `G1–G9` × `InzoiBase`/`Ue5Mannequin`/`UnityHumanoid`, парсер JSON и `<think>`-блоков, загрузку всех 21 документа `Docs/` (17 скиллов), PBR-конвейер и генерацию SD/Flux, рецепты, одежду, материалы, гибридов и QA-валидацию.
- **Веб-инспектор (`WebVisualizer`):** интерактивная 2D-проекция скелетов и таблица маппинга с переключателем исходного профиля (`G1–G9`) и **целевого движка (`InzoiBase` / `Ue5Mannequin` / `UnityHumanoid`)**, а также экспортом чистого репозитория для GitHub в `.zip`.

---

## Структура репозитория

```text
Universal3DHub/
├── README.md                        # Описание проекта для GitHub и Nexus Mods
├── USER_GUIDE.md                    # Подробное пошаговое руководство по всем действиям
├── bone_mapping.json                # Мульти-движковый контракт v3.0.0 (G1–G9 <-> InzoiBase / UE5 / Unity)
├── bone_mapping_spec.md             # Математическая спецификация осей (Y-Up <-> Z-Up) и A-позы
├── Docs/                            # База знаний (4 справочника + 17 скиллов + скриншот)
│   ├── modkit_rules.md
│   ├── api_examples_ref.txt
│   ├── bone_mapping_spec.md
│   ├── daz_agent_api_ref.txt
│   ├── screenshot.jpg
│   └── skills/
│       ├── daz_cross_gen_clothing.md
│       ├── daz_morphs_and_faces.md
│       ├── daz_animation_and_mocap.md
│       ├── blender_modkit_rigging.md
│       ├── max_cloth_and_skin.md
│       ├── modkit_qa_and_textures.md
│       ├── ue5_rigging_and_materials.md
│       ├── unity_humanoid_and_urp.md
│       ├── creative_animation_timeline.md
│       ├── creative_morphs_shapekeys.md
│       ├── creative_materials_nodes.md
│       ├── creative_lighting_hdri.md
│       ├── creative_audio_lipsync.md
│       ├── creative_posing_mirror.md
│       ├── creative_proportions_fantasy.md
│       ├── creative_modeling_blender.md
│       └── creative_i23d_generation.md
├── Scripts/                         # 9 скриптов-воркеров и Живых мостов
│   ├── blender_worker.py            # Фоновый воркер Blender (--background)
│   ├── blender_live_addon.py        # Живой мост Blender 4.2–5.2 (:17346)
│   ├── max_worker.py                # Фоновый воркер 3ds Max (3dsmaxbatch.exe)
│   ├── max_manual_open.py           # Интерактивная сцена 3ds Max + X-Ray манекен
│   ├── max_live_listener.py         # Живой мост 3ds Max (:17347)
│   ├── ue5_live_bridge.py           # Живой мост Unreal Engine 5 (:17348)
│   ├── UnityLiveBridge.cs           # Живой мост Unity Editor (:17349)
│   ├── daz_bridge.dsa               # Экспорт/импорт DAZ Studio
│   └── daz_live_exec.dsa            # Живой исполнитель и Watch-диалог DAZ Studio
├── .github/workflows/ci.yml         # CI (Windows .NET build/test + Python/Web проверки)
├── Universal3DHub/                  # Решение Visual Studio (.NET 9.0 WPF Win64)
│   ├── Universal3DHub/
│   │   ├── Models/                  # AppSettings, PipelineManifest (+CreativeContext), BoneMappingModels, CopilotModels
│   │   ├── Services/                # PipelineRouter, TexturePipelineService, LiveBridgeService, ContextLoaderService, LocalAiService
│   │   ├── Services/Nodes/          # DazAdapter, BlenderAdapter, MaxAdapter, ModKitAdapter, UnrealAdapter, UnityAdapter, LocalAiAdapter
│   │   ├── ViewModels/              # MainViewModel, AiCopilotViewModel, SettingsViewModel
│   │   └── Views/                   # MainWindow.xaml, AiCopilotView.xaml, SettingsWindow.xaml
│   └── Universal3DHub.Tests/        # Юнит-тесты xUnit (маппинг G1–G9, LocalAI JSON, ContextLoader, PBR-текстуры)
└── src/                             # Веб-инспектор маппинга (React + TypeScript + Vite)
```

---

## Системные требования и сборка (Windows x64)

- **ОС:** Windows 10 / Windows 11 (64-bit)
- **Сборка и запуск:** [.NET 9.0 Desktop Runtime / SDK (x64)](https://dotnet.microsoft.com/download/dotnet/9.0) и Visual Studio 2022/2026 (`.NET Desktop Development`)
- **3D-пакеты и движки (нужны только те, с которыми вы работаете):**
  - **Blender 4.2 – 5.2** (основной конвейер риггинга/весов/коллизий)
  - **DAZ Studio 4.x** (опционально: источник/приёмник Genesis 1–9)
  - **Autodesk 3ds Max 2024+** (опционально: симуляция ткани / доводка)
  - **inZOI ModKit** / **Unreal Engine 5** (с включённым *Python Editor Script Plugin* для Живого моста) / **Unity 2022+ / Unity 6** (URP или HDRP)
- **Локальный или облачный ИИ (опционально):** встроенные пресеты в 1 клик для **Agent Orchestrator** (`http://127.0.0.1:5055/v1` + `AO_LOCAL_API_KEY` при включённой авторизации), **LM Studio** (`:1234`), **Ollama** (`:11434`), **Strata** (`:8080`) и **OpenAI API**.

```bat
cd Universal3DHub
dotnet build Universal3DHub.sln -c Release -r win-x64
dotnet test Universal3DHub.sln -c Release
```

При сборке рядом с `Universal3DHub.exe` автоматически копируются `bone_mapping.json`, `Scripts\` (11 файлов) и `Docs\` (21 документ / 17 скиллов). Для проверки веб-инспектора и синтаксиса скриптов в репозитории также настроен `.github/workflows/ci.yml`.

> **Подробная пошаговая инструкция** по настройке каждого редактора, 1-клик установке мостов, работе с «Превью и текстурами», «Пакетной очередью», `materials_spec.json`, тестами `Universal3DHub.Tests` и инструментами Копилота приведена в **[`USER_GUIDE.md`](USER_GUIDE.md)**.

---

## Лицензии стороннего ПО и ответственность

- Код **Universal 3D Hub** распространяется под лицензией MIT, однако лицензия репозитория **не распространяется** на стороннее ПО, драйверы, модели, плагины и контент.
- **Ассеты DAZ Studio** (`.duf`, морфы, симуляции dForce, купленная одежда и персонажи) в репозиторий не включаются и подчиняются лицензиям DAZ 3D / авторов контента.
- **Студенческие / некоммерческие лицензии** (например, образовательные лицензии Autodesk 3ds Max) **не допускаются** для создания коммерческих ассетов.
- **Сгенерированные 3D-объекты по фото/скриншотам** являются статическими пропсами (без рига, морфов и весов Genesis); брендированные или защищённые авторским правом объекты, восстановленные по чужим фотографиям, **не предназначены для распространения**.
- Перед использованием локальных или облачных image-to-3D бэкендов (ComfyUI, Gradio/Pinokio и др.) проверяйте лицензию выбранной модели. **Пользователь самостоятельно несёт полную ответственность** за соблюдение EULA стороннего ПО и авторских прав на исходные изображения.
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