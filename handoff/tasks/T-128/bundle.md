# Пакет задачи T-128

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123) & Image-to-3D (T-124..T-131)",
  "task": "T-128",
  "turn": "agent",
  "base": "341fd84",
  "round": 28,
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
  "comment": "T-127 verified PASS on Windows (276/276, 0 warnings, 0 errors, py_compile all OK). T-128 implemented: GenerateObjectFromImageAsync (LiveBridgeService.cs), ES5 import_static_prop (Scripts/daz_live_exec.dsa), third-party licensing (README.md); awaiting Windows verify.ps1 before T-129."
}
```


## Задача

# T-128 — `GenerateObjectFromImageAsync`, DAZ static prop и лицензии в `README.md`

- **База:** `341fd84` (`main` HEAD)
- **Файлы:** `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`, `Scripts/daz_live_exec.dsa`, `README.md`
- **Статус:** `awaiting_windows_verify`

## Что сделано
1. **`Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`:**
   - Добавлен сквозной двухфазный метод `GenerateObjectFromImageAsync`:
     - Фаза 1 (пустой `specPathToExecute`): вызывает `ImageTo3dService.BuildPlanSpecAsync` и возвращает `i23d_spec.json` со статусом `awaiting_confirmation` без запуска воркера.
     - Фаза 2 (передан `specPathToExecute`): при `confirmApproved == true` вызывает `ImageTo3dService.ApproveAndSaveSpec`, затем `ImageTo3dService.ExecutePlanSpecAsync`, после чего маршрутизирует статический ассет:
       - `Blender` — `reconstruct_and_clean_mesh`;
       - `Max3ds` — при `.glb`/`.gltf` сначала Blender `reconstruct_and_clean_mesh`, затем `import_reconstructed_asset`;
       - `DAZ` — при `.glb`/`.gltf` сначала Blender `reconstruct_and_clean_mesh`, затем `import_static_prop` (честно как статический пропс, не фигура);
       - `Unreal` / `Unity` / `ModKit` — очистка в Blender и экспорт FBX через `ExportStationFbxAsync` с предупреждением, что правки делаются в Blender/3ds Max.
   - Добавлен приватный хелпер `TryReadJsonStringField` для безопасного извлечения `selectedMeshPath` / `bakedDiffusePath`.
2. **`Scripts/daz_live_exec.dsa` (строго ES5):**
   - Добавлены `dazNodeExistsInListEs5`, `setDazControlFloatSafeEs5`, `runImportStaticPropAction` и зарегистрированы алиасы `import_static_prop`, `import_reconstructed_prop`, `i23d_import_prop` внутри существующего блока `beginUndo()` / `acceptUndo()` / `cancelUndo()`.
   - Импортирует `.fbx`/`.obj` (отклоняет `.glb`/`.gltf` с честной ошибкой), выравнивает нижнюю центральную точку bbox к `(0, floorY, 0)` (`+Y up`, cm) и `setOrigin(new DzVec3(0, floorY, 0))`, применяет Iray `Base Color` и карты текстур (`Diffuse`/`Normal`/`Roughness`/`Metallic`) через существующие хелперы `setMaterialColorProp`/`setMaterialTextureProp`.
3. **`README.md`:**
   - Добавлен раздел **«Лицензии стороннего ПО и ответственность»**: границы лицензии MIT, ассеты DAZ (`.duf`/морфы/dForce), запрет использования студенческих лицензий (3ds Max Education) для коммерции, статус сгенерированных объектов как статических пропсов и ответственность пользователя за EULA и авторские права.

## Проверка
- Linux: строгий ES5-линтер и проверка баланса скобок `Scripts/daz_live_exec.dsa` (`0` нарушений, `brace=0, paren=0`), валидность `handoff/STATE.json`, `git apply --check --ignore-whitespace handoff/tasks/T-128/diff.patch`.
- Windows: `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1` в `D:\AAUniversal3DHub_GitHub\Universal3DHub`.



## Исходники


### `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs` (4642 строк)

```csharp
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public sealed record LiveExecutionResult(bool Ok, string Output, string Error, string? DataJson = null);

public sealed record BlenderHeadlessContext(string? SceneBlendPath = null, string? SeedFbxPath = null);

public sealed record SceneQaIssue(
    string Code,
    string Severity,
    string ObjectName,
    string Zone,
    string Detail);

public sealed record SceneQaReport(
    bool Passed,
    int IssueCount,
    int UnmappedBones,
    int NanMatricesCount,
    int EmptyMaterialSlotsCount,
    int ClippingPairCount,
    double? MinZ,
    double? FloorDelta,
    IReadOnlyList<SceneQaIssue> Issues);

public sealed record ScenePoseHierarchyCaptureResult(
    bool Ok,
    ScenePoseHierarchy? Hierarchy,
    string Output,
    string Error,
    string? DataJson = null);

public sealed record SceneCheckpointResult(
    bool Ok,
    SceneCheckpointRecord? Checkpoint,
    string Output,
    string Error,
    string? DataJson = null);

public sealed record AssetProvenanceValidationResult(
    bool IsCompatible,
    IReadOnlyList<string> Warnings,
    string Summary);

public sealed record StationCommandProgress(
    NodeType Station,
    string Operation,
    string Phase,
    double? ProgressPercent,
    string Message,
    bool IsHeartbeat,
    DateTimeOffset TimestampUtc);

public sealed record CommandHeartbeatPolicy(
    int InactivityTimeoutSeconds,
    int MaxWallClockSeconds,
    int PollIntervalMs = 200,
    int? InactivityTimeoutMs = null,
    int? MaxWallClockMs = null)
{
    public TimeSpan EffectiveInactivityTimeout =>
        TimeSpan.FromMilliseconds(Math.Max(50, InactivityTimeoutMs ?? Math.Max(1, InactivityTimeoutSeconds) * 1000L));

    public TimeSpan EffectiveMaxWallClock =>
        TimeSpan.FromMilliseconds(Math.Max(
            Math.Max(50, MaxWallClockMs ?? Math.Max(1, MaxWallClockSeconds) * 1000L),
            (long)EffectiveInactivityTimeout.TotalMilliseconds));
}

/// <summary>
/// Живой мост команд (Live Command Bridge) для всех 6 станций:
/// - Blender 4.x/5.x (TCP 127.0.0.1:17346 -> Scripts/blender_live_addon.py)
/// - 3ds Max 2024+ (TCP 127.0.0.1:17347 -> Scripts/max_live_listener.py)
/// - Unreal Engine 5 (TCP 127.0.0.1:17348 -> Scripts/ue5_live_bridge.py)
/// - Unity Editor (TCP 127.0.0.1:17349 -> Scripts/UnityLiveBridge.cs)
/// - DAZ Studio (двусторонняя очередь %LOCALAPPDATA%\Universal3DHub\LiveBridge -> Scripts/daz_live_exec.dsa)
/// - inZOI ModKit (аудит FBX / текстур UE5 / слотов / папки ModKitProjectsDir)
/// </summary>
public sealed partial class LiveBridgeService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private static readonly JsonSerializerOptions SolverJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IProcessRunner _processRunner;
    private readonly DazLibraryIndexService _dazLibraryIndex;
    private readonly string? _customDazIndexPath;
    private readonly TexturePipelineService _texturePipeline = new();
    private readonly AsyncLocal<IProgress<StationCommandProgress>?> _scopedProgress = new();
    private readonly AsyncLocal<CommandHeartbeatPolicy?> _scopedHeartbeatPolicy = new();
    private LocalAiService? _vramDispatcher;
    private LocalAiService? _ownedVramDispatcher;

    public string? DazBridgeDirectoryOverride { get; set; }
    public bool AutoEnsureVramBeforeHeavySteps { get; set; } = true;

    public event Action<StationCommandProgress>? CommandProgressChanged;

    public LiveBridgeService(IProcessRunner processRunner)
        : this(processRunner, new DazLibraryIndexService(), null, null)
    {
    }

    public LiveBridgeService(IProcessRunner processRunner, LocalAiService vramDispatcher)
        : this(processRunner, new DazLibraryIndexService(), null, vramDispatcher)
    {
    }

    public LiveBridgeService(
        IProcessRunner processRunner,
        DazLibraryIndexService dazLibraryIndex,
        string? customDazIndexPath = null)
        : this(processRunner, dazLibraryIndex, customDazIndexPath, null)
    {
    }

    public LiveBridgeService(
        IProcessRunner processRunner,
        DazLibraryIndexService dazLibraryIndex,
        string? customDazIndexPath,
        LocalAiService? vramDispatcher)
    {
        _processRunner = processRunner;
        _dazLibraryIndex = dazLibraryIndex;
        _customDazIndexPath = customDazIndexPath;
        _vramDispatcher = vramDispatcher;
    }

    public void AttachVramBudgetDispatcher(LocalAiService vramDispatcher)
    {
        ArgumentNullException.ThrowIfNull(vramDispatcher);
        _vramDispatcher = vramDispatcher;
    }

    public static CommandHeartbeatPolicy ResolveHeartbeatPolicy(
        NodeType station,
        string? operationName,
        int baseTimeoutSeconds)
    {
        var inactivitySec = Math.Max(15, baseTimeoutSeconds);
        var token = (operationName ?? string.Empty).Trim().ToLowerInvariant();
        var isHeavy = LocalAiService.ClassifyHeavyWorkload(station, token) != VramWorkloadKind.Standard
            || token.Contains("checkpoint", StringComparison.Ordinal)
            || token.Contains("apply_baked", StringComparison.Ordinal);

        var maxWallClockSec = isHeavy
            ? Math.Max(inactivitySec * 6, 900)
            : Math.Max(inactivitySec * 3, 180);

        return new CommandHeartbeatPolicy(inactivitySec, maxWallClockSec, PollIntervalMs: 200);
    }

    public async Task<LiveExecutionResult> ExecuteStationCommandWithProgressAsync(
        NodeType station,
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        IProgress<StationCommandProgress>? progress = null,
        CommandHeartbeatPolicy? heartbeatPolicyOverride = null,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null,
        bool fallbackToBlenderIfUnavailable = true)
    {
        var prevProgress = _scopedProgress.Value;
        var prevPolicy = _scopedHeartbeatPolicy.Value;
        _scopedProgress.Value = progress;
        _scopedHeartbeatPolicy.Value = heartbeatPolicyOverride;
        try
        {
            return await ExecuteStationStructuredActionAsync(
                station,
                actionPayload,
                settings,
                ct,
                timeoutMs,
                headlessContext,
                fallbackToBlenderIfUnavailable).ConfigureAwait(false);
        }
        finally
        {
            _scopedProgress.Value = prevProgress;
            _scopedHeartbeatPolicy.Value = prevPolicy;
        }
    }

    private void NotifyCommandProgress(StationCommandProgress progress)
    {
        try
        {
            _scopedProgress.Value?.Report(progress);
            CommandProgressChanged?.Invoke(progress);
        }
        catch
        {
            // Не позволяем сбою UI-подписчика прервать 3D-операцию
        }
    }

    private async Task EnsurePreStepVramBudgetAsync(
        NodeType station,
        string? actionOrCode,
        AppSettings settings,
        CancellationToken ct)
    {
        if (!LocalAiService.RequiresPreStepVramUnload(settings, station, actionOrCode))
        {
            return;
        }

        var dispatcher = _vramDispatcher;
        if (dispatcher is null)
        {
            if (!AutoEnsureVramBeforeHeavySteps || !LocalAiService.IsHeavyUe5OrDazIrayStep(station, actionOrCode))
            {
                return;
            }

            dispatcher = _ownedVramDispatcher ??= new LocalAiService(_processRunner);
        }

        var opName = string.IsNullOrWhiteSpace(actionOrCode) ? "heavy_step" : actionOrCode.Trim();
        NotifyCommandProgress(new StationCommandProgress(
            station,
            opName,
            "vram_unload",
            0,
            $"Подготовка VRAM (профиль 8-12 ГБ) перед {station}...",
            IsHeartbeat: false,
            DateTimeOffset.UtcNow));

        var unloadResult = await dispatcher.PrepareVramForHeavyStepAsync(
            settings,
            station,
            actionOrCode,
            msg => NotifyCommandProgress(new StationCommandProgress(
                station,
                opName,
                "vram_unload",
                null,
                msg,
                IsHeartbeat: false,
                DateTimeOffset.UtcNow)),
            ct).ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(unloadResult.Message))
        {
            NotifyCommandProgress(new StationCommandProgress(
                station,
                opName,
                "vram_ready",
                5,
                unloadResult.Message,
                IsHeartbeat: false,
                DateTimeOffset.UtcNow));
        }
    }

    public static bool TryParseStreamProgressFrame(
        string rawLine,
        NodeType station,
        string operation,
        out StationCommandProgress? progress)
    {
        progress = null;
        if (string.IsNullOrWhiteSpace(rawLine))
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(rawLine);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            var root = doc.RootElement;
            var typeToken = root.TryGetProperty("type", out var tProp) && tProp.ValueKind == JsonValueKind.String
                ? tProp.GetString()?.Trim().ToLowerInvariant()
                : null;
            var statusToken = root.TryGetProperty("status", out var sProp) && sProp.ValueKind == JsonValueKind.String
                ? sProp.GetString()?.Trim().ToLowerInvariant()
                : null;
            var hasExplicitOk = root.TryGetProperty("ok", out _);
            var isFinalFlag = root.TryGetProperty("isFinal", out var fProp) && fProp.ValueKind == JsonValueKind.True;
            if (isFinalFlag)
            {
                return false;
            }

            var isHeartbeatProp = root.TryGetProperty("heartbeat", out var hbProp) && hbProp.ValueKind == JsonValueKind.True;
            var isProgressType = typeToken is "progress" or "heartbeat" or "status";
            var isRunningStatus = statusToken is "running" or "in_progress" or "progress" or "heartbeat" or "working";

            if (!isProgressType && !(isHeartbeatProp && !hasExplicitOk) && !(isRunningStatus && !hasExplicitOk))
            {
                return false;
            }

            double? percent = null;
            foreach (var pKey in new[] { "progress", "percent", "progressPercent" })
            {
                if (root.TryGetProperty(pKey, out var valProp) && valProp.TryGetDouble(out var dVal))
                {
                    percent = Math.Clamp(dVal, 0.0, 100.0);
                    break;
                }
            }

            var phase = root.TryGetProperty("phase", out var phProp) && phProp.ValueKind == JsonValueKind.String
                ? phProp.GetString() ?? (isHeartbeatProp ? "heartbeat" : "running")
                : (root.TryGetProperty("step", out var stProp) && stProp.ValueKind == JsonValueKind.String
                    ? stProp.GetString() ?? "running"
                    : (typeToken == "heartbeat" || isHeartbeatProp ? "heartbeat" : "running"));

            var message = string.Empty;
            foreach (var mKey in new[] { "message", "output", "detail", "statusText" })
            {
                if (root.TryGetProperty(mKey, out var mProp) && mProp.ValueKind == JsonValueKind.String)
                {
                    message = mProp.GetString() ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(message))
                    {
                        break;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                message = percent.HasValue
                    ? $"{station}/{operation}: {phase} ({percent.Value:F0}%)"
                    : $"{station}/{operation}: {phase}";
            }

            var isHb = isHeartbeatProp || typeToken == "heartbeat" || statusToken == "heartbeat";
            progress = new StationCommandProgress(
                station,
                operation,
                phase,
                percent,
                message,
                isHb,
                DateTimeOffset.UtcNow);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private sealed class BridgeWireResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("ok")]
        public bool Ok { get; set; }

        [JsonPropertyName("output")]
        public string Output { get; set; } = string.Empty;

        [JsonPropertyName("error")]
        public string Error { get; set; } = string.Empty;

        [JsonPropertyName("data")]
        public JsonElement? Data { get; set; }
    }

    public async Task<LiveBridgeStatus> CheckStatusesAsync(AppSettings settings, CancellationToken ct)
    {
        var blenderTask = PingTcpBridgeAsync(settings.BlenderLivePort, ct);
        var maxTask = PingTcpBridgeAsync(settings.MaxLivePort, ct);
        var ue5Task = PingTcpBridgeAsync(settings.UnrealLivePort, ct);
        var unityTask = PingTcpBridgeAsync(settings.UnityLivePort, ct);
        await Task.WhenAll(blenderTask, maxTask, ue5Task, unityTask).ConfigureAwait(false);

        var (bOk, bMsg) = blenderTask.Result;
        var (mOk, mMsg) = maxTask.Result;
        var (uOk, uMsg) = ue5Task.Result;
        var (unOk, unMsg) = unityTask.Result;
        var (dOk, dMsg) = CheckDazWatchStatus();

        if (IsBlenderHeadlessAvailable(settings))
        {
            if (bOk)
            {
                bMsg = settings.PreferBlenderHeadless
                    ? "Headless (--background) + Live (:17346)"
                    : "Live (:17346) + Headless";
            }
            else if (settings.PreferBlenderHeadless)
            {
                bOk = true;
                bMsg = "Headless (--background) готов";
            }
            else
            {
                bMsg = "Live OFF (Headless fallback готов)";
            }
        }

        return new LiveBridgeStatus(bOk, bMsg, mOk, mMsg, dOk, dMsg, uOk, uMsg, unOk, unMsg);
    }

    public Task<LiveExecutionResult> ExecuteInLiveEditorAsync(
        NodeType targetTool,
        string scriptCode,
        AppSettings settings,
        CancellationToken ct)
    {
        return ExecuteInLiveEditorAsync(targetTool, scriptCode, settings, ct, blenderHeadlessContext: null);
    }

    public async Task<LiveExecutionResult> ExecuteInLiveEditorAsync(
        NodeType targetTool,
        string scriptCode,
        AppSettings settings,
        CancellationToken ct,
        BlenderHeadlessContext? blenderHeadlessContext)
    {
        var caps = StationCapabilities.ForStation(targetTool);
        if (!caps.SupportsExec)
        {
            return new LiveExecutionResult(
                false,
                string.Empty,
                $"Прямое выполнение скриптов (exec) не поддерживается для {caps.DisplayName} ({targetTool}) — используйте структурированные action или Blender headless fallback.");
        }

        await EnsurePreStepVramBudgetAsync(targetTool, scriptCode, settings, ct).ConfigureAwait(false);

        return targetTool switch
        {
            NodeType.Blender => await ExecuteBlenderCommandAsync(new { cmd = "exec", code = scriptCode }, settings, blenderHeadlessContext, ct, timeoutMs: 120000).ConfigureAwait(false),
            NodeType.Max3ds => await SendTcpCommandAsync(NodeType.Max3ds, settings.MaxLivePort, new { cmd = "exec", code = scriptCode }, ct, operationName: "exec").ConfigureAwait(false),
            NodeType.Unreal => await SendTcpCommandAsync(NodeType.Unreal, settings.UnrealLivePort, new { cmd = "exec", code = scriptCode }, ct, timeoutMs: 120000, operationName: "exec").ConfigureAwait(false),
            NodeType.DAZ => await SendDazBridgePayloadAsync(
                new { action = "exec", code = scriptCode },
                settings,
                timeoutSeconds: 90,
                ct).ConfigureAwait(false),
            _ => new LiveExecutionResult(false, string.Empty, $"Прямое выполнение скриптов через живой мост не поддерживается для {targetTool}.")
        };
    }

    public Task<LiveExecutionResult> InspectDazSceneAsync(AppSettings settings, CancellationToken ct, int maxPropsPerNode = 60)
    {
        return SendDazBridgePayloadAsync(
            new { action = "inspect_scene", maxPropsPerNode },
            settings,
            timeoutSeconds: 25,
            ct);
    }

    public async Task<LiveExecutionResult> SearchDazLibraryAsync(
        string query,
        AppSettings settings,
        CancellationToken ct,
        int limit = 25,
        string? category = null,
        string? generation = null,
        string? gender = null,
        bool forceRefreshIndex = false)
    {
        var priorityDirs = DazLibraryIndexService.ResolveLibraryRoots(settings);
        if (priorityDirs.Count > 0)
        {
            var indexResult = await _dazLibraryIndex.SearchAsync(
                priorityDirs,
                query,
                new DazLibrarySearchFilter(category, generation, gender, limit),
                _customDazIndexPath,
                forceRefreshIndex,
                ct).ConfigureAwait(false);

            if (!indexResult.IndexWasEmpty)
            {
                var payload = new
                {
                    source = "daz_library_index",
                    query,
                    category = DazLibraryIndexService.NormalizeCategoryFilter(category) ?? string.Empty,
                    generation = DazLibraryIndexService.NormalizeGenerationFilter(generation) ?? string.Empty,
                    gender = DazLibraryIndexService.NormalizeGenderFilter(gender) ?? string.Empty,
                    indexedCount = indexResult.IndexedEntryCount,
                    elapsedMs = indexResult.ElapsedMilliseconds,
                    matchCount = indexResult.Matches.Count,
                    matches = indexResult.Matches.Select(m => new
                    {
                        fileName = m.Entry.FileName,
                        relativePath = m.Entry.RelativePath,
                        fullPath = m.Entry.FullPath,
                        libraryRoot = m.Entry.LibraryRoot,
                        category = m.Entry.Category,
                        generation = m.Entry.Generation,
                        gender = m.Entry.Gender,
                        score = m.Score
                    })
                };

                var dataJson = JsonSerializer.Serialize(payload, JsonOptions);
                var summary = $"Индекс DAZ ({indexResult.IndexedEntryCount} файлов, {indexResult.ElapsedMilliseconds} мс): найдено {indexResult.Matches.Count}.";
                return new LiveExecutionResult(true, summary, string.Empty, dataJson);
            }
        }

        return await SendDazBridgePayloadAsync(
            new { action = "search_library", query, limit, priorityDirs },
            settings,
            timeoutSeconds: 30,
            ct).ConfigureAwait(false);
    }

    public Task<LiveExecutionResult> SearchDazMorphsAsync(
        string query,
        string target,
        AppSettings settings,
        CancellationToken ct,
        int limit = 40,
        string? category = null,
        bool activeOnly = false)
    {
        return SendDazBridgePayloadAsync(
            new { action = "search_morphs", query, target, limit, category = category ?? string.Empty, activeOnly },
            settings,
            timeoutSeconds: 20,
            ct);
    }

    public Task<LiveExecutionResult> GetDazActiveMorphsAsync(
        string target,
        AppSettings settings,
        CancellationToken ct,
        int limit = 80,
        string? category = null,
        string? query = null)
    {
        return SendDazBridgePayloadAsync(
            new { action = "get_active_morphs", target, query = query ?? string.Empty, limit, category = category ?? string.Empty, activeOnly = true },
            settings,
            timeoutSeconds: 20,
            ct);
    }

    public Task<LiveExecutionResult> ExecuteDazStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutSeconds = 60)
    {
        return SendDazBridgePayloadAsync(actionPayload, settings, timeoutSeconds, ct);
    }

    public static Dictionary<string, object?> BuildDazWardrobePayload(
        string subAction,
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "wardrobe_action";
        if (!string.IsNullOrWhiteSpace(subAction))
        {
            payload["subAction"] = subAction.Trim();
        }
        else if (!payload.ContainsKey("subAction") && !payload.ContainsKey("operation") && !payload.ContainsKey("mode"))
        {
            payload["subAction"] = "list_attached_items";
        }

        return payload;
    }

    public Task<LiveExecutionResult> ExecuteDazWardrobeActionAsync(
        string subAction,
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 60)
    {
        var payload = BuildDazWardrobePayload(subAction, parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public static Dictionary<string, object?> BuildDazMaterialSwapPayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "set_surface_material";
        return payload;
    }

    public Task<LiveExecutionResult> ExecuteDazMaterialSwapAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 60)
    {
        var payload = BuildDazMaterialSwapPayload(parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public static Dictionary<string, object?> BuildDazPoseAnimatePayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "pose_to_pose_animate";
        return payload;
    }

    public Task<LiveExecutionResult> ExecuteDazPoseAnimateAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 60)
    {
        var payload = BuildDazPoseAnimatePayload(parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public static Dictionary<string, object?> BuildBlenderFitLayersPayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        var subAction = payload.GetValueOrDefault("subAction")?.ToString()?.Trim();
        if (string.Equals(subAction, "rigid_bone_attach", StringComparison.OrdinalIgnoreCase)
            || string.Equals(subAction, "attach_rigid_to_bone", StringComparison.OrdinalIgnoreCase))
        {
            payload["action"] = "rigid_bone_attach";
        }
        else
        {
            payload["action"] = "fit_clothing_layers";
        }

        return payload;
    }

    public static Dictionary<string, object?> BuildBlenderRigidBoneAttachPayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "rigid_bone_attach";
        return payload;
    }

    public Task<LiveExecutionResult> ExecuteBlenderFitLayersAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildBlenderFitLayersPayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public Task<LiveExecutionResult> ExecuteBlenderRigidBoneAttachAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 60000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildBlenderRigidBoneAttachPayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildConvertGenesisPayload(
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? boneMappingPath = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload.Remove("station");
        payload["action"] = "convert_genesis";

        if (!string.IsNullOrWhiteSpace(boneMappingPath)
            && !payload.ContainsKey("boneMappingPath"))
        {
            payload["boneMappingPath"] = boneMappingPath.Trim();
        }

        return payload;
    }

    public Task<LiveExecutionResult> ExecuteBlenderConvertGenesisAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildConvertGenesisPayload(parameters, settings.BoneMappingFilePath);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildAssembleHybridCreaturePayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var raw = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        var archetypeQuery = raw.GetValueOrDefault("archetype")?.ToString()
            ?? raw.GetValueOrDefault("species")?.ToString()
            ?? raw.GetValueOrDefault("hybridType")?.ToString();

        if (!string.IsNullOrWhiteSpace(archetypeQuery)
            && HybridCreatureSpecService.TryResolveSpec(archetypeQuery, null, out var spec))
        {
            return HybridCreatureSpecService.BuildAssembleHybridPayload(spec, raw);
        }

        raw.Remove("tool");
        raw.Remove("station");
        raw["action"] = "assemble_hybrid_creature";
        return raw;
    }

    public Task<LiveExecutionResult> ExecuteBlenderAssembleHybridCreatureAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildAssembleHybridCreaturePayload(parameters);
        if (!string.IsNullOrWhiteSpace(settings.WorkspaceRoot) && !payload.ContainsKey("profilesPath"))
        {
            var profilesPath = Path.Combine(settings.WorkspaceRoot, "Docs", "hybrid_creature_profiles.json");
            if (File.Exists(profilesPath))
            {
                payload["profilesPath"] = profilesPath;
            }
        }

        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildBlenderMaterialSwapPayload(
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? jobDir = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "material_texture_swap";

        if (!string.IsNullOrWhiteSpace(jobDir)
            && !payload.ContainsKey("jobDir")
            && !payload.ContainsKey("taskDir")
            && !payload.ContainsKey("materialsSpecPath"))
        {
            payload["jobDir"] = jobDir.Trim();
        }

        return payload;
    }

    public Task<LiveExecutionResult> ExecuteBlenderMaterialSwapAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? jobDir = null,
        CancellationToken ct = default,
        int timeoutMs = 60000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildBlenderMaterialSwapPayload(parameters, jobDir);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildBlenderPoseAnimatePayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "pose_to_pose_animate";
        return payload;
    }

    public Task<LiveExecutionResult> ExecuteBlenderPoseAnimateAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildBlenderPoseAnimatePayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildInspectSceneSpatialPayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload.Remove("station");
        payload["action"] = "inspect_scene_spatial";
        return payload;
    }

    public static Dictionary<string, object?> BuildFitPoseToSurfacePayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload.Remove("station");
        payload["action"] = "fit_pose_to_surface";
        return payload;
    }

    public Task<LiveExecutionResult> InspectBlenderSceneSpatialAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 30000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildInspectSceneSpatialPayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public Task<LiveExecutionResult> InspectDazSceneSpatialAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 30)
    {
        var payload = BuildInspectSceneSpatialPayload(parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public Task<LiveExecutionResult> ExecuteBlenderFitPoseToSurfaceAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 90000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildFitPoseToSurfacePayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public Task<LiveExecutionResult> ExecuteDazFitPoseToSurfaceAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 60)
    {
        var payload = BuildFitPoseToSurfacePayload(parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public Task<LiveExecutionResult> InspectBlenderSceneAsync(
        AppSettings settings,
        CancellationToken ct,
        int maxObjects = 60,
        BlenderHeadlessContext? headlessContext = null)
    {
        return ExecuteBlenderCommandAsync(
            new { cmd = "inspect_scene", maxObjects },
            settings,
            headlessContext,
            ct,
            timeoutMs: 30000);
    }

    public Task<LiveExecutionResult> ExecuteBlenderStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return ExecuteBlenderCommandAsync(payload, settings, headlessContext, ct, timeoutMs);
    }

    public static bool IsBlenderHeadlessAvailable(AppSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.BlenderExePath) || string.IsNullOrWhiteSpace(settings.ScriptsDirectory))
        {
            return false;
        }

        var addonScript = Path.Combine(settings.ScriptsDirectory, "blender_live_addon.py");
        return File.Exists(settings.BlenderExePath) && File.Exists(addonScript);
    }

    public static IReadOnlyList<string> BuildBlenderHeadlessArguments(
        string addonScriptPath,
        string commandJsonPath,
        string resultJsonPath,
        string? sceneBlendPath = null,
        string? seedFbxPath = null)
    {
        var args = new List<string>
        {
            "--background",
            "--python",
            addonScriptPath,
            "--",
            "--hub-command",
            commandJsonPath,
            "--hub-result",
            resultJsonPath
        };

        if (!string.IsNullOrWhiteSpace(sceneBlendPath))
        {
            args.Add("--hub-scene");
            args.Add(sceneBlendPath);
        }

        if (!string.IsNullOrWhiteSpace(seedFbxPath))
        {
            args.Add("--hub-seed-fbx");
            args.Add(seedFbxPath);
        }

        return args;
    }

    private async Task<LiveExecutionResult> ExecuteBlenderCommandAsync(
        object payload,
        AppSettings settings,
        BlenderHeadlessContext? headlessContext,
        CancellationToken ct,
        int timeoutMs)
    {
        var opName = ExtractOperationToken(payload);
        if (_vramDispatcher is not null)
        {
            await EnsurePreStepVramBudgetAsync(NodeType.Blender, opName, settings, ct).ConfigureAwait(false);
        }

        var headlessReady = IsBlenderHeadlessAvailable(settings);
        if (settings.PreferBlenderHeadless && headlessReady)
        {
            return await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs).ConfigureAwait(false);
        }

        var tcpResult = await SendTcpCommandAsync(NodeType.Blender, settings.BlenderLivePort, payload, ct, timeoutMs, opName).ConfigureAwait(false);
        if (tcpResult.Ok || !headlessReady)
        {
            return tcpResult;
        }

        if (tcpResult.Error.Contains("Нет подключения к порту", StringComparison.Ordinal))
        {
            return await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs).ConfigureAwait(false);
        }

        return tcpResult;
    }

    public async Task<LiveExecutionResult> ExecuteBlenderHeadlessAsync(
        object payload,
        AppSettings settings,
        BlenderHeadlessContext? headlessContext = null,
        CancellationToken ct = default,
        int timeoutMs = 120000)
    {
        var addonScript = Path.Combine(settings.ScriptsDirectory, "blender_live_addon.py");
        if (!File.Exists(settings.BlenderExePath))
        {
            return new LiveExecutionResult(false, string.Empty, $"Blender не найден по пути: {settings.BlenderExePath}");
        }

        if (!File.Exists(addonScript))
        {
            return new LiveExecutionResult(false, string.Empty, $"Скрипт Blender не найден: {addonScript}");
        }

        var opName = ExtractOperationToken(payload);
        var policy = _scopedHeartbeatPolicy.Value ?? ResolveHeartbeatPolicy(NodeType.Blender, opName, Math.Max(15, timeoutMs / 1000));
        var inactivitySpan = _scopedHeartbeatPolicy.Value is not null
            ? policy.EffectiveInactivityTimeout
            : TimeSpan.FromMilliseconds(Math.Max(15000, timeoutMs));
        var maxWallSpan = _scopedHeartbeatPolicy.Value is not null
            ? policy.EffectiveMaxWallClock
            : TimeSpan.FromMilliseconds(Math.Max((long)inactivitySpan.TotalMilliseconds * 5, 900_000));

        var tempDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Universal3DHub",
            "Headless",
            $"Cmd_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        var cmdPath = Path.Combine(tempDir, "command.json");
        var resPath = Path.Combine(tempDir, "result.json");
        try
        {
            var payloadJson = JsonSerializer.Serialize(payload, JsonOptions);
            await File.WriteAllTextAsync(cmdPath, payloadJson, Encoding.UTF8, ct).ConfigureAwait(false);

            var seedFbx = !string.IsNullOrWhiteSpace(headlessContext?.SeedFbxPath) && File.Exists(headlessContext.SeedFbxPath)
                ? headlessContext.SeedFbxPath
                : null;
            var args = BuildBlenderHeadlessArguments(
                addonScript,
                cmdPath,
                resPath,
                headlessContext?.SceneBlendPath,
                seedFbx);

            var workingDir = !string.IsNullOrWhiteSpace(settings.WorkspaceRoot) && Directory.Exists(settings.WorkspaceRoot)
                ? settings.WorkspaceRoot
                : Path.GetDirectoryName(addonScript);

            using var inactivityCts = new CancellationTokenSource(inactivitySpan);
            using var maxWallCts = new CancellationTokenSource(maxWallSpan);
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, inactivityCts.Token, maxWallCts.Token);

            void HandleHeadlessLine(string line)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    return;
                }

                try
                {
                    inactivityCts.CancelAfter(inactivitySpan);
                }
                catch (ObjectDisposedException)
                {
                }

                if (TryParseStreamProgressFrame(line, NodeType.Blender, opName, out var jsonProgress) && jsonProgress is not null)
                {
                    NotifyCommandProgress(jsonProgress);
                }
                else if (line.Contains("[PROGRESS]", StringComparison.OrdinalIgnoreCase)
                         || line.Contains("Fra:", StringComparison.OrdinalIgnoreCase)
                         || line.Contains("Sample ", StringComparison.OrdinalIgnoreCase)
                         || line.Contains("[HUB]", StringComparison.OrdinalIgnoreCase))
                {
                    NotifyCommandProgress(new StationCommandProgress(
                        NodeType.Blender,
                        opName,
                        "headless_activity",
                        null,
                        line.Trim(),
                        IsHeartbeat: true,
                        DateTimeOffset.UtcNow));
                }
            }

            ProcessExecutionResult procResult;
            try
            {
                procResult = await _processRunner.RunAsync(
                    settings.BlenderExePath,
                    args,
                    workingDir,
                    environmentVariables: null,
                    onOutputLine: HandleHeadlessLine,
                    onErrorLine: null,
                    linkedCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                var reason = maxWallCts.IsCancellationRequested
                    ? $"Таймаут общего лимита Blender headless ({(int)maxWallSpan.TotalSeconds} с) для '{opName}'."
                    : $"Таймаут бездействия Blender headless ({(int)inactivitySpan.TotalSeconds} с без вывода прогресса) для '{opName}'.";
                return new LiveExecutionResult(false, string.Empty, reason);
            }

            if (File.Exists(resPath))
            {
                var raw = await File.ReadAllTextAsync(resPath, Encoding.UTF8, ct).ConfigureAwait(false);
                var parsed = JsonSerializer.Deserialize<BridgeWireResponse>(raw, JsonOptions);
                if (parsed is not null)
                {
                    var dataJson = parsed.Data.HasValue && parsed.Data.Value.ValueKind != JsonValueKind.Null
                        ? JsonSerializer.Serialize(parsed.Data.Value, JsonOptions)
                        : null;
                    return new LiveExecutionResult(parsed.Ok, parsed.Output, parsed.Error, dataJson);
                }
            }

            if (!procResult.IsSuccess)
            {
                var detail = string.IsNullOrWhiteSpace(procResult.StandardError)
                    ? procResult.StandardOutput
                    : procResult.StandardError;
                return new LiveExecutionResult(
                    false,
                    procResult.StandardOutput,
                    $"Blender headless завершился с кодом {procResult.ExitCode}: {detail}");
            }

            return new LiveExecutionResult(false, procResult.StandardOutput, "Blender headless не записал файл результата.");
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
            catch
            {
                // Игнорируем ошибку очистки временной папки
            }
        }
    }

    public static readonly string[] DefaultQaViews = ["front", "side_r", "back", "top_3q"];

    public static IReadOnlyList<QaCapturedView> BuildExpectedQaViewPaths(
        string outputDir,
        string prefix = "qa",
        IReadOnlyList<string>? views = null)
    {
        var cleanDir = outputDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var cleanPrefix = string.IsNullOrWhiteSpace(prefix) ? "qa" : prefix.Trim();
        var viewList = (views is { Count: > 0 } ? views : DefaultQaViews);

        return viewList
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v =>
            {
                var key = v.Trim().ToLowerInvariant();
                var path = Path.Combine(cleanDir, $"{cleanPrefix}_{key}.png").Replace('\\', '/');
                return new QaCapturedView(key, path);
            })
            .ToArray();
    }

    public static IReadOnlyList<QaCapturedView> ParseQaCaptureViews(string? dataJson)
    {
        if (string.IsNullOrWhiteSpace(dataJson))
        {
            return [];
        }

        try
        {
            using var doc = JsonDocument.Parse(dataJson);
            var root = doc.RootElement;
            var results = new List<QaCapturedView>();

            if (root.TryGetProperty("views", out var viewsProp) && viewsProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in viewsProp.EnumerateArray())
                {
                    var view = item.TryGetProperty("view", out var vProp) ? vProp.GetString() ?? string.Empty : string.Empty;
                    var path = item.TryGetProperty("path", out var pProp) ? pProp.GetString() ?? string.Empty : string.Empty;
                    if (!string.IsNullOrWhiteSpace(path))
                    {
                        results.Add(new QaCapturedView(string.IsNullOrWhiteSpace(view) ? "view" : view, path));
                    }
                }
            }

            if (results.Count == 0 && root.TryGetProperty("imagePaths", out var imgsProp) && imgsProp.ValueKind == JsonValueKind.Array)
            {
                var idx = 0;
                foreach (var item in imgsProp.EnumerateArray())
                {
                    var path = item.GetString() ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(path))
                    {
                        var label = idx < DefaultQaViews.Length ? DefaultQaViews[idx] : $"view_{idx + 1}";
                        results.Add(new QaCapturedView(label, path));
                    }
                    idx++;
                }
            }

            return results;
        }
        catch
        {
            return [];
        }
    }

    public Task<LiveExecutionResult> CaptureBlenderQaViewsAsync(
        AppSettings settings,
        string outputDir,
        string? target = null,
        IReadOnlyList<string>? views = null,
        string prefix = "qa",
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["action"] = "render_qa_views",
            ["outputDir"] = outputDir,
            ["prefix"] = prefix,
            ["views"] = views is { Count: > 0 } ? views : DefaultQaViews,
            ["resolution"] = new[] { 512, 512 }
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 60000, headlessContext);
    }

    public Task<LiveExecutionResult> CaptureDazQaViewsAsync(
        AppSettings settings,
        string outputDir,
        string? target = null,
        IReadOnlyList<string>? views = null,
        string prefix = "qa",
        CancellationToken ct = default)
    {
        var payload = new Dictionary<string, object?>
        {
            ["action"] = "capture_qa_views",
            ["outputDir"] = outputDir,
            ["prefix"] = prefix,
            ["views"] = views is { Count: > 0 } ? views : DefaultQaViews
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }
        return ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 45);
    }

    public Task<LiveExecutionResult> ValidateBlenderSceneQaAsync(
        AppSettings settings,
        string? target = null,
        double floorZ = 0.0,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["action"] = "validate_scene_qa",
            ["floorZ"] = floorZ
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 45000, headlessContext);
    }

    public Task<LiveExecutionResult> ValidateDazSceneQaAsync(
        AppSettings settings,
        string? target = null,
        double floorZ = 0.0,
        CancellationToken ct = default)
    {
        var payload = new Dictionary<string, object?>
        {
            ["action"] = "validate_scene_qa",
            ["floorZ"] = floorZ
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }
        return ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 30);
    }

    public static StationCapabilities GetStationCapabilities(NodeType station)
        => StationCapabilities.ForStation(station);

    public static IReadOnlyList<StationCapabilities> GetAllStationCapabilities()
        => StationCapabilities.All;

    public static bool ShouldFallbackToBlenderHeadless(
        NodeType station,
        string operationKind,
        LiveExecutionResult? directResult,
        AppSettings settings,
        BlenderHeadlessContext? headlessContext)
    {
        var caps = StationCapabilities.ForStation(station);
        if (!caps.SupportsBlenderHeadlessFallback || !IsBlenderHeadlessAvailable(settings))
        {
            return false;
        }

        var op = (operationKind ?? string.Empty).Trim().ToLowerInvariant();
        var directlySupported = op switch
        {
            "capture_qa_views" or "render_qa_views" => caps.SupportsCaptureQaViews,
            "export_fbx" => caps.SupportsDirectExportFbx,
            "validate_scene_qa" or "validate_unity_asset" => caps.SupportsDirectSceneQa,
            "exec" => caps.SupportsExec,
            _ => station != NodeType.ModKit && station != NodeType.LocalAI
        };

        if (!directlySupported && op != "exec")
        {
            return true;
        }

        if (directResult is null || directResult.Ok)
        {
            return false;
        }

        if (op == "export_fbx"
            && station == NodeType.Unity
            && !string.IsNullOrWhiteSpace(directResult.DataJson)
            && directResult.DataJson.Contains("packageMissing", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!HasUsableHeadlessContext(headlessContext))
        {
            return false;
        }

        return directResult.Error.Contains("Нет подключения к порту", StringComparison.OrdinalIgnoreCase)
            || directResult.Error.Contains("не активен", StringComparison.OrdinalIgnoreCase)
            || directResult.Error.Contains("Таймаут", StringComparison.OrdinalIgnoreCase)
            || directResult.Error.Contains("Offline", StringComparison.OrdinalIgnoreCase)
            || directResult.Error.Contains("не найден", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<LiveExecutionResult> CaptureStationQaViewsAsync(
        NodeType station,
        AppSettings settings,
        string outputDir,
        string? target = null,
        IReadOnlyList<string>? views = null,
        string prefix = "qa",
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null,
        bool fallbackToBlenderIfUnavailable = true)
    {
        var caps = StationCapabilities.ForStation(station);
        if (!caps.SupportsCaptureQaViews)
        {
            if (!caps.SupportsBlenderHeadlessFallback)
            {
                return new LiveExecutionResult(
                    false,
                    string.Empty,
                    $"Станция {caps.DisplayName} не поддерживает capture_qa_views и Blender headless fallback.");
            }

            return await ExecuteQaRenderViaBlenderFallbackAsync(
                station,
                settings,
                outputDir,
                target,
                views,
                prefix,
                ct,
                headlessContext).ConfigureAwait(false);
        }

        var payload = new Dictionary<string, object?>
        {
            ["action"] = "capture_qa_views",
            ["outputDir"] = outputDir,
            ["prefix"] = prefix,
            ["views"] = views is { Count: > 0 } ? views : DefaultQaViews,
            ["resolution"] = new[] { 512, 512 }
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }

        LiveExecutionResult directResult = station switch
        {
            NodeType.Blender => await CaptureBlenderQaViewsAsync(settings, outputDir, target, views, prefix, ct, headlessContext).ConfigureAwait(false),
            NodeType.DAZ => await CaptureDazQaViewsAsync(settings, outputDir, target, views, prefix, ct).ConfigureAwait(false),
            NodeType.Max3ds => await ExecuteMaxStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false),
            NodeType.Unreal => await ExecuteUnrealStructuredActionAsync(payload, settings, ct, timeoutMs: 90000).ConfigureAwait(false),
            NodeType.Unity => await ExecuteUnityStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false),
            _ => new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает capture_qa_views.")
        };

        if (!directResult.Ok
            && fallbackToBlenderIfUnavailable
            && station != NodeType.Blender
            && ShouldFallbackToBlenderHeadless(station, "capture_qa_views", directResult, settings, headlessContext))
        {
            return await ExecuteQaRenderViaBlenderFallbackAsync(
                station,
                settings,
                outputDir,
                target,
                views,
                prefix,
                ct,
                headlessContext,
                directResult.Error).ConfigureAwait(false);
        }

        return directResult;
    }

    public async Task<LiveExecutionResult> ExportStationFbxAsync(
        NodeType station,
        AppSettings settings,
        string exportPath,
        string? target = null,
        bool selectedOnly = false,
        bool bakeAnim = true,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null,
        bool fallbackToBlenderIfUnavailable = true)
    {
        if (string.IsNullOrWhiteSpace(exportPath))
        {
            return new LiveExecutionResult(false, string.Empty, "Для export_fbx требуется непустой путь экспорта.");
        }

        var caps = StationCapabilities.ForStation(station);
        if (!caps.SupportsDirectExportFbx)
        {
            if (!caps.SupportsBlenderHeadlessFallback)
            {
                return new LiveExecutionResult(
                    false,
                    string.Empty,
                    $"Станция {caps.DisplayName} не поддерживает экспорт FBX.");
            }

            return await ExecuteExportFbxViaBlenderFallbackAsync(
                station,
                caps.BlenderFallbackExportAction,
                settings,
                exportPath,
                selectedOnly,
                bakeAnim,
                ct,
                headlessContext).ConfigureAwait(false);
        }

        if (station == NodeType.Blender)
        {
            var blenderPayload = new Dictionary<string, object?>
            {
                ["action"] = caps.BlenderFallbackExportAction,
                ["path"] = exportPath,
                ["selectedOnly"] = selectedOnly,
                ["bakeAnim"] = bakeAnim
            };
            if (!string.IsNullOrWhiteSpace(target))
            {
                blenderPayload["target"] = target;
            }
            return await ExecuteBlenderStructuredActionAsync(blenderPayload, settings, ct, timeoutMs: 120000, headlessContext).ConfigureAwait(false);
        }

        var payload = new Dictionary<string, object?>
        {
            ["action"] = "export_fbx",
            ["path"] = exportPath,
            ["selectedOnly"] = selectedOnly,
            ["bakeAnim"] = bakeAnim
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }

        LiveExecutionResult directResult = station switch
        {
            NodeType.DAZ => await ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 90).ConfigureAwait(false),
            NodeType.Max3ds => await ExecuteMaxStructuredActionAsync(payload, settings, ct, timeoutMs: 90000).ConfigureAwait(false),
            NodeType.Unreal => await ExecuteUnrealStructuredActionAsync(payload, settings, ct, timeoutMs: 120000).ConfigureAwait(false),
            NodeType.Unity => await ExecuteUnityStructuredActionAsync(payload, settings, ct, timeoutMs: 90000).ConfigureAwait(false),
            _ => new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает export_fbx.")
        };

        if (!directResult.Ok
            && fallbackToBlenderIfUnavailable
            && ShouldFallbackToBlenderHeadless(station, "export_fbx", directResult, settings, headlessContext))
        {
            return await ExecuteExportFbxViaBlenderFallbackAsync(
                station,
                caps.BlenderFallbackExportAction,
                settings,
                exportPath,
                selectedOnly,
                bakeAnim,
                ct,
                headlessContext,
                directResult.Error).ConfigureAwait(false);
        }

        return directResult;
    }

    public async Task<LiveExecutionResult> ValidateStationSceneQaAsync(
        NodeType station,
        AppSettings settings,
        string? target = null,
        string? assetPath = null,
        double floorZ = 0.0,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null,
        bool fallbackToBlenderIfUnavailable = true)
    {
        var caps = StationCapabilities.ForStation(station);
        if (!caps.SupportsDirectSceneQa)
        {
            if (!caps.SupportsBlenderHeadlessFallback)
            {
                return new LiveExecutionResult(
                    false,
                    string.Empty,
                    $"Станция {caps.DisplayName} не поддерживает validate_scene_qa.");
            }

            return await ExecuteValidateQaViaBlenderFallbackAsync(
                station,
                settings,
                target,
                floorZ,
                ct,
                headlessContext).ConfigureAwait(false);
        }

        LiveExecutionResult directResult;
        if (station == NodeType.Blender)
        {
            directResult = await ValidateBlenderSceneQaAsync(settings, target, floorZ, ct, headlessContext).ConfigureAwait(false);
        }
        else if (station == NodeType.DAZ)
        {
            directResult = await ValidateDazSceneQaAsync(settings, target, floorZ, ct).ConfigureAwait(false);
        }
        else if (station == NodeType.Unity)
        {
            var unityPayload = new Dictionary<string, object?>
            {
                ["action"] = "validate_unity_asset"
            };
            if (!string.IsNullOrWhiteSpace(target)) unityPayload["target"] = target;
            if (!string.IsNullOrWhiteSpace(assetPath)) unityPayload["assetPath"] = assetPath;
            directResult = await ExecuteUnityStructuredActionAsync(unityPayload, settings, ct, timeoutMs: 60000).ConfigureAwait(false);
        }
        else
        {
            directResult = new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает прямую QA-валидацию.");
        }

        if (!directResult.Ok
            && fallbackToBlenderIfUnavailable
            && station != NodeType.Blender
            && ShouldFallbackToBlenderHeadless(station, "validate_scene_qa", directResult, settings, headlessContext))
        {
            return await ExecuteValidateQaViaBlenderFallbackAsync(
                station,
                settings,
                target,
                floorZ,
                ct,
                headlessContext,
                directResult.Error).ConfigureAwait(false);
        }

        return directResult;
    }

    public async Task<LiveExecutionResult> ExecuteStationStructuredActionAsync(
        NodeType station,
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null,
        bool fallbackToBlenderIfUnavailable = true)
    {
        ArgumentNullException.ThrowIfNull(actionPayload);

        var actionName = actionPayload.TryGetValue("action", out var rawAction) && rawAction is not null
            ? rawAction.ToString()?.Trim() ?? string.Empty
            : string.Empty;
        var actionLower = actionName.ToLowerInvariant();

        if (actionLower is "capture_qa_views" or "render_qa_views")
        {
            var outDir = actionPayload.TryGetValue("outputDir", out var od) && od is not null ? od.ToString() ?? string.Empty : string.Empty;
            var target = actionPayload.TryGetValue("target", out var tg) ? tg?.ToString() : null;
            var prefix = actionPayload.TryGetValue("prefix", out var px) && px is not null ? px.ToString() ?? "qa" : "qa";
            return await CaptureStationQaViewsAsync(station, settings, outDir, target, null, prefix, ct, headlessContext, fallbackToBlenderIfUnavailable).ConfigureAwait(false);
        }

        if (actionLower == "export_fbx")
        {
            var exportPath = actionPayload.TryGetValue("path", out var pVal) && pVal is not null
                ? pVal.ToString() ?? string.Empty
                : (actionPayload.TryGetValue("exportPath", out var epVal) && epVal is not null ? epVal.ToString() ?? string.Empty : string.Empty);
            var target = actionPayload.TryGetValue("target", out var tg) ? tg?.ToString() : null;
            var selectedOnly = actionPayload.TryGetValue("selectedOnly", out var so) && so is not null && Convert.ToBoolean(so);
            var bakeAnim = !actionPayload.TryGetValue("bakeAnim", out var ba) || ba is null || Convert.ToBoolean(ba);
            return await ExportStationFbxAsync(station, settings, exportPath, target, selectedOnly, bakeAnim, ct, headlessContext, fallbackToBlenderIfUnavailable).ConfigureAwait(false);
        }

        if (actionLower is "validate_scene_qa" or "validate_unity_asset")
        {
            var target = actionPayload.TryGetValue("target", out var tg) ? tg?.ToString() : null;
            var assetPath = actionPayload.TryGetValue("assetPath", out var ap) ? ap?.ToString() : null;
            var floorZ = actionPayload.TryGetValue("floorZ", out var fz) && fz is not null ? Convert.ToDouble(fz) : 0.0;
            return await ValidateStationSceneQaAsync(station, settings, target, assetPath, floorZ, ct, headlessContext, fallbackToBlenderIfUnavailable).ConfigureAwait(false);
        }

        if (actionLower == "convert_materials_spec")
        {
            var specPath = GetOptionalString(actionPayload, "specPath", "path", "materialsSpecPath") ?? string.Empty;
            var outDir = GetOptionalString(actionPayload, "outputDir");
            var outSpec = GetOptionalString(actionPayload, "outputSpecPath");
            var dstStationStr = GetOptionalString(actionPayload, "targetStation", "targetEngine");
            var dstStation = !string.IsNullOrWhiteSpace(dstStationStr) ? ParseStationToken(dstStationStr, station) : station;
            var srcStationStr = GetOptionalString(actionPayload, "sourceStation");
            NodeType? srcStation = !string.IsNullOrWhiteSpace(srcStationStr) ? ParseStationToken(srcStationStr, NodeType.DAZ) : null;
            var wfStr = GetOptionalString(actionPayload, "targetWorkflow", "workflow");
            PbrWorkflow? targetWf = ParseWorkflowToken(wfStr);
            try
            {
                var conv = ConvertMaterialsSpecForStation(specPath, dstStation, outDir, outSpec, srcStation, targetWf);
                var dataJson = JsonSerializer.Serialize(conv, JsonOptions);
                return new LiveExecutionResult(
                    true,
                    $"Конвертировано материалов для {dstStation}: {conv.MaterialCount} шт. (Normal Y-flip={conv.NormalMapsConvertedCount}, ORM/MaskMap={conv.OrmMaskMapConvertedCount}, Workflow={conv.WorkflowConvertedCount}).",
                    string.Empty,
                    dataJson);
            }
            catch (Exception ex)
            {
                return new LiveExecutionResult(false, string.Empty, $"Ошибка конвертации materials_spec.json: {ex.Message}");
            }
        }

        if (actionLower is "extract_materials_spec" or "extract_materials")
        {
            var outPath = GetOptionalString(actionPayload, "path", "outputPath", "specPath");
            if (string.IsNullOrWhiteSpace(outPath))
            {
                var outDir = GetOptionalString(actionPayload, "outputDir");
                if (!string.IsNullOrWhiteSpace(outDir))
                {
                    outPath = Path.Combine(outDir, "materials_spec.json");
                }
            }
            var target = GetOptionalString(actionPayload, "target");
            var slotPattern = GetOptionalString(actionPayload, "slotPattern", "filter");
            return await ExtractStationMaterialsSpecAsync(station, settings, outPath, target, slotPattern, ct, headlessContext, fallbackToBlenderIfUnavailable).ConfigureAwait(false);
        }

        if (actionLower == "apply_materials_spec")
        {
            var specPath = GetOptionalString(actionPayload, "specPath", "path", "materialsSpecPath") ?? string.Empty;
            var texDir = GetOptionalString(actionPayload, "texturesDir", "texturesDestination");
            var matDir = GetOptionalString(actionPayload, "materialsDir", "destinationPath");
            var srcStationStr = GetOptionalString(actionPayload, "sourceStation");
            NodeType? srcStation = !string.IsNullOrWhiteSpace(srcStationStr) ? ParseStationToken(srcStationStr, NodeType.DAZ) : null;
            var wfStr = GetOptionalString(actionPayload, "targetWorkflow", "workflow");
            PbrWorkflow? targetWf = ParseWorkflowToken(wfStr);
            var autoConvert = !actionPayload.TryGetValue("autoConvert", out var acVal) || acVal is null || Convert.ToBoolean(acVal);
            return await ApplyMaterialsSpecToStationAsync(
                station,
                settings,
                specPath,
                texDir,
                matDir,
                srcStation,
                targetWf,
                autoConvert,
                ct,
                headlessContext,
                fallbackToBlenderIfUnavailable).ConfigureAwait(false);
        }

        if (actionLower is "save_checkpoint" or "save_scene_checkpoint")
        {
            var checkpointDir = GetOptionalString(actionPayload, "checkpointDir", "outputDir", "path")
                ?? GetDefaultCheckpointDirectory(settings, null);
            var label = GetOptionalString(actionPayload, "label", "name");
            var target = GetOptionalString(actionPayload, "target");
            var includeFbx = !actionPayload.TryGetValue("includeFbxSnapshot", out var ifVal) || ifVal is null || Convert.ToBoolean(ifVal);
            var includePose = !actionPayload.TryGetValue("includePoseHierarchy", out var ipVal) || ipVal is null || Convert.ToBoolean(ipVal);
            var includeMats = !actionPayload.TryGetValue("includeMaterialsSpec", out var imVal) || imVal is null || Convert.ToBoolean(imVal);
            var allowOffline = !actionPayload.TryGetValue("allowOfflineSnapshotFallback", out var aoVal) || aoVal is null || Convert.ToBoolean(aoVal);

            var cpRes = await SaveSceneCheckpointAsync(
                station,
                settings,
                checkpointDir,
                label,
                manifest: null,
                target: target,
                ct: ct,
                headlessContext: headlessContext,
                includeFbxSnapshot: includeFbx,
                includePoseHierarchy: includePose,
                includeMaterialsSpec: includeMats,
                allowOfflineSnapshotFallback: allowOffline).ConfigureAwait(false);
            return new LiveExecutionResult(cpRes.Ok, cpRes.Output, cpRes.Error, cpRes.DataJson);
        }

        if (actionLower is "restore_checkpoint" or "restore_scene_checkpoint")
        {
            var checkpointPath = GetOptionalString(actionPayload, "checkpointPath", "checkpointDir", "checkpointId", "path");
            if (string.IsNullOrWhiteSpace(checkpointPath))
            {
                return new LiveExecutionResult(false, string.Empty, "Для restore_checkpoint требуется checkpointPath или checkpointId.");
            }

            if (!Path.IsPathRooted(checkpointPath) && !Directory.Exists(checkpointPath) && !File.Exists(checkpointPath))
            {
                var baseDir = GetOptionalString(actionPayload, "baseDir") ?? GetDefaultCheckpointDirectory(settings, null);
                checkpointPath = Path.Combine(baseDir, checkpointPath);
            }

            var restoreRes = await RestoreSceneCheckpointAsync(checkpointPath, settings, manifest: null, ct, headlessContext).ConfigureAwait(false);
            return new LiveExecutionResult(restoreRes.Ok, restoreRes.Output, restoreRes.Error, restoreRes.DataJson);
        }

        if (actionLower is "list_checkpoints" or "list_scene_checkpoints")
        {
            var checkpointDir = GetOptionalString(actionPayload, "checkpointDir", "outputDir", "path")
                ?? GetDefaultCheckpointDirectory(settings, null);
            var list = ListSceneCheckpoints(checkpointDir);
            var dataJson = JsonSerializer.Serialize(new { checkpointDir, count = list.Count, checkpoints = list }, JsonOptions);
            return new LiveExecutionResult(true, $"Найдено чекпоинтов сцены: {list.Count} ({checkpointDir}).", string.Empty, dataJson);
        }

        if (actionLower == "record_provenance")
        {
            var srcStationStr = GetOptionalString(actionPayload, "sourceStation");
            var dstStationStr = GetOptionalString(actionPayload, "targetStation", "targetEngine");
            var srcStation = !string.IsNullOrWhiteSpace(srcStationStr) ? ParseStationToken(srcStationStr, NodeType.DAZ) : station;
            var dstStation = !string.IsNullOrWhiteSpace(dstStationStr) ? ParseStationToken(dstStationStr, station) : station;
            var srcPath = GetOptionalString(actionPayload, "sourceAssetPath", "assetPath", "path");
            var skelGen = GetOptionalString(actionPayload, "skeletonGeneration", "skeleton");
            var provenance = AssetProvenance.CreateForTransfer(srcStation, dstStation, srcPath, null, null, skelGen);
            var validation = ValidateAssetProvenance(provenance, dstStation);
            var dataJson = JsonSerializer.Serialize(new { provenance, validation }, JsonOptions);
            return new LiveExecutionResult(true, validation.Summary, string.Empty, dataJson);
        }

        var caps = StationCapabilities.ForStation(station);
        if (station == NodeType.ModKit)
        {
            if (!caps.SupportsBlenderHeadlessFallback)
            {
                return new LiveExecutionResult(false, string.Empty, $"Станция {caps.DisplayName} не поддерживает действие '{actionName}'.");
            }

            var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
            {
                ["cmd"] = "action"
            };
            var fallbackRes = await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs).ConfigureAwait(false);
            return FormatBlenderFallbackResult(station, fallbackRes);
        }

        LiveExecutionResult directResult = station switch
        {
            NodeType.Blender => await ExecuteBlenderStructuredActionAsync(actionPayload, settings, ct, timeoutMs, headlessContext).ConfigureAwait(false),
            NodeType.DAZ => await ExecuteDazStructuredActionAsync(actionPayload, settings, ct, Math.Max(15, timeoutMs / 1000)).ConfigureAwait(false),
            NodeType.Max3ds => await ExecuteMaxStructuredActionAsync(actionPayload, settings, ct, timeoutMs).ConfigureAwait(false),
            NodeType.Unreal => await ExecuteUnrealStructuredActionAsync(actionPayload, settings, ct, timeoutMs).ConfigureAwait(false),
            NodeType.Unity => await ExecuteUnityStructuredActionAsync(actionPayload, settings, ct, timeoutMs).ConfigureAwait(false),
            _ => new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает структурированное действие '{actionName}'.")
        };

        if (!directResult.Ok
            && fallbackToBlenderIfUnavailable
            && station != NodeType.Blender
            && ShouldFallbackToBlenderHeadless(station, actionName, directResult, settings, headlessContext))
        {
            var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
            {
                ["cmd"] = "action"
            };
            var fallbackRes = await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs).ConfigureAwait(false);
            return FormatBlenderFallbackResult(station, fallbackRes, directResult.Error);
        }

        return directResult;
    }

    private static bool HasUsableHeadlessContext(BlenderHeadlessContext? headlessContext)
    {
        if (headlessContext is null)
        {
            return false;
        }

        return (!string.IsNullOrWhiteSpace(headlessContext.SceneBlendPath) && File.Exists(headlessContext.SceneBlendPath))
            || (!string.IsNullOrWhiteSpace(headlessContext.SeedFbxPath) && File.Exists(headlessContext.SeedFbxPath));
    }

    private async Task<LiveExecutionResult> ExecuteQaRenderViaBlenderFallbackAsync(
        NodeType sourceStation,
        AppSettings settings,
        string outputDir,
        string? target,
        IReadOnlyList<string>? views,
        string prefix,
        CancellationToken ct,
        BlenderHeadlessContext? headlessContext,
        string? directError = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["cmd"] = "action",
            ["action"] = "render_qa_views",
            ["outputDir"] = outputDir,
            ["prefix"] = prefix,
            ["views"] = views is { Count: > 0 } ? views : DefaultQaViews,
            ["resolution"] = new[] { 512, 512 }
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }

        var res = await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs: 60000).ConfigureAwait(false);
        return FormatBlenderFallbackResult(sourceStation, res, directError);
    }

    private async Task<LiveExecutionResult> ExecuteExportFbxViaBlenderFallbackAsync(
        NodeType sourceStation,
        string blenderExportAction,
        AppSettings settings,
        string exportPath,
        bool selectedOnly,
        bool bakeAnim,
        CancellationToken ct,
        BlenderHeadlessContext? headlessContext,
        string? directError = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["cmd"] = "action",
            ["action"] = string.IsNullOrWhiteSpace(blenderExportAction) ? "export_ue5_fbx" : blenderExportAction,
            ["path"] = exportPath,
            ["selectedOnly"] = selectedOnly,
            ["bakeAnim"] = bakeAnim
        };

        var res = await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs: 120000).ConfigureAwait(false);
        return FormatBlenderFallbackResult(sourceStation, res, directError);
    }

    private async Task<LiveExecutionResult> ExecuteValidateQaViaBlenderFallbackAsync(
        NodeType sourceStation,
        AppSettings settings,
        string? target,
        double floorZ,
        CancellationToken ct,
        BlenderHeadlessContext? headlessContext,
        string? directError = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["cmd"] = "action",
            ["action"] = "validate_scene_qa",
            ["floorZ"] = floorZ
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }

        var res = await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs: 45000).ConfigureAwait(false);
        return FormatBlenderFallbackResult(sourceStation, res, directError);
    }

    private static LiveExecutionResult FormatBlenderFallbackResult(
        NodeType sourceStation,
        LiveExecutionResult fallbackResult,
        string? directError = null)
    {
        if (!fallbackResult.Ok)
        {
            var err = string.IsNullOrWhiteSpace(directError)
                ? fallbackResult.Error
                : $"{directError} | Blender headless fallback: {fallbackResult.Error}";
            return fallbackResult with { Error = err };
        }

        var output = string.IsNullOrWhiteSpace(fallbackResult.Output)
            ? $"[Blender headless fallback для {sourceStation}] Выполнено."
            : $"[Blender headless fallback для {sourceStation}] {fallbackResult.Output}";
        return fallbackResult with { Output = output };
    }

    public static SceneQaReport? ParseSceneQaReport(string? dataJson)
    {
        if (string.IsNullOrWhiteSpace(dataJson))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(dataJson);
            var root = doc.RootElement;

            var passed = root.TryGetProperty("passed", out var pProp) && pProp.ValueKind == JsonValueKind.True;
            var issueCount = root.TryGetProperty("issueCount", out var icProp) && icProp.TryGetInt32(out var ic) ? ic : 0;
            var unmappedBones = root.TryGetProperty("unmappedBones", out var ubProp) && ubProp.TryGetInt32(out var ub) ? ub : 0;
            var nanMatrices = root.TryGetProperty("nanMatricesCount", out var nmProp) && nmProp.TryGetInt32(out var nm) ? nm : 0;
            var emptyMats = root.TryGetProperty("emptyMaterialSlotsCount", out var emProp) && emProp.TryGetInt32(out var em) ? em : 0;
            var clippingPairs = root.TryGetProperty("clippingPairCount", out var cpProp) && cpProp.TryGetInt32(out var cp) ? cp : 0;
            double? minZ = root.TryGetProperty("minZ", out var mzProp) && mzProp.ValueKind == JsonValueKind.Number ? mzProp.GetDouble() : null;
            double? floorDelta = root.TryGetProperty("floorDelta", out var fdProp) && fdProp.ValueKind == JsonValueKind.Number ? fdProp.GetDouble() : null;

            var issues = new List<SceneQaIssue>();
            if (root.TryGetProperty("issues", out var issuesProp) && issuesProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in issuesProp.EnumerateArray())
                {
                    var code = item.TryGetProperty("code", out var cProp) ? cProp.GetString() ?? string.Empty : string.Empty;
                    var severity = item.TryGetProperty("severity", out var sProp) ? sProp.GetString() ?? "warning" : "warning";
                    var objName = item.TryGetProperty("object", out var oProp) ? oProp.GetString() ?? string.Empty : string.Empty;
                    var zone = item.TryGetProperty("zone", out var zProp) ? zProp.GetString() ?? string.Empty : string.Empty;
                    var detail = item.TryGetProperty("detail", out var dProp) ? dProp.GetString() ?? string.Empty : string.Empty;
                    issues.Add(new SceneQaIssue(code, severity, objName, zone, detail));
                }
            }

            if (issueCount == 0 && issues.Count > 0)
            {
                issueCount = issues.Count;
            }

            return new SceneQaReport(
                passed && issueCount == 0,
                issueCount,
                unmappedBones,
                nanMatrices,
                emptyMats,
                clippingPairs,
                minZ,
                floorDelta,
                issues);
        }
        catch
        {
            return null;
        }
    }

    public static string FormatSceneQaSummary(SceneQaReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Статус QA: {(report.Passed ? "PASS" : "FAIL")} | Замечаний: {report.IssueCount}");
        sb.AppendLine($"Метрики: unmappedBones={report.UnmappedBones}, nanMatrices={report.NanMatricesCount}, emptyMaterials={report.EmptyMaterialSlotsCount}, clippingPairs={report.ClippingPairCount}");
        if (report.FloorDelta.HasValue)
        {
            sb.AppendLine($"Контакт с полом (minZ={report.MinZ?.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) ?? "-"}): delta={report.FloorDelta.Value.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)} м");
        }
        foreach (var issue in report.Issues.Take(15))
        {
            sb.AppendLine($"- [{issue.Severity.ToUpperInvariant()}] ({issue.Code} / {issue.Zone}) {issue.ObjectName}: {issue.Detail}");
        }
        return sb.ToString().TrimEnd();
    }

    public Task<LiveExecutionResult> InspectMaxSceneAsync(AppSettings settings, CancellationToken ct, int maxObjects = 60)
    {
        return SendTcpCommandAsync(NodeType.Max3ds, settings.MaxLivePort, new { cmd = "inspect_scene", maxObjects }, ct, timeoutMs: 20000, operationName: "inspect_scene");
    }

    public async Task<LiveExecutionResult> ExecuteMaxStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000)
    {
        var actionName = GetOptionalString(actionPayload, "action") ?? "action";
        if (_vramDispatcher is not null)
        {
            await EnsurePreStepVramBudgetAsync(NodeType.Max3ds, actionName, settings, ct).ConfigureAwait(false);
        }

        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return await SendTcpCommandAsync(NodeType.Max3ds, settings.MaxLivePort, payload, ct, timeoutMs, actionName).ConfigureAwait(false);
    }

    public Task<LiveExecutionResult> InspectUnrealSceneAsync(AppSettings settings, CancellationToken ct, int maxObjects = 60)
    {
        return SendTcpCommandAsync(NodeType.Unreal, settings.UnrealLivePort, new { cmd = "inspect_scene", maxObjects }, ct, timeoutMs: 20000, operationName: "inspect_scene");
    }

    public async Task<LiveExecutionResult> ExecuteUnrealStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000)
    {
        var actionName = GetOptionalString(actionPayload, "action") ?? "action";
        await EnsurePreStepVramBudgetAsync(NodeType.Unreal, actionName, settings, ct).ConfigureAwait(false);

        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return await SendTcpCommandAsync(NodeType.Unreal, settings.UnrealLivePort, payload, ct, timeoutMs, actionName).ConfigureAwait(false);
    }

    public Task<LiveExecutionResult> InspectUnitySceneAsync(AppSettings settings, CancellationToken ct, int maxObjects = 60)
    {
        return SendTcpCommandAsync(NodeType.Unity, settings.UnityLivePort, new { cmd = "inspect_scene", maxObjects }, ct, timeoutMs: 20000, operationName: "inspect_scene");
    }

    public async Task<LiveExecutionResult> ExecuteUnityStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000)
    {
        var actionName = GetOptionalString(actionPayload, "action") ?? "action";
        if (_vramDispatcher is not null)
        {
            await EnsurePreStepVramBudgetAsync(NodeType.Unity, actionName, settings, ct).ConfigureAwait(false);
        }

        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return await SendTcpCommandAsync(NodeType.Unity, settings.UnityLivePort, payload, ct, timeoutMs, actionName).ConfigureAwait(false);
    }

    public static Dictionary<string, object?> BuildCaptureScenePoseHierarchyPayload(
        string? targetArmature = null,
        SkeletonType skeletonHint = SkeletonType.None)
    {
        var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["action"] = "capture_scene_pose_hierarchy"
        };

        if (!string.IsNullOrWhiteSpace(targetArmature))
        {
            var trimmed = targetArmature.Trim();
            payload["target"] = trimmed;
            payload["armatureName"] = trimmed;
        }

        if (skeletonHint != SkeletonType.None)
        {
            payload["skeletonHint"] = skeletonHint.ToString();
        }

        return payload;
    }

    public static Dictionary<string, object?> BuildApplyBakedAnimationPayload(
        BakedAnimationTrack track,
        string? targetName = null,
        bool clearRange = true)
    {
        ArgumentNullException.ThrowIfNull(track);

        var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["action"] = "apply_baked_animation",
            ["station"] = track.Station.ToString(),
            ["skeleton_type"] = track.SkeletonType.ToString(),
            ["fps"] = track.Fps,
            ["start_frame"] = track.StartFrame,
            ["end_frame"] = track.EndFrame,
            ["unit_scale_from_cm"] = track.UnitScaleFromCm,
            ["rotation_format"] = string.IsNullOrWhiteSpace(track.RotationFormat) ? "Quaternion" : track.RotationFormat,
            ["clear_range"] = clearRange,
            ["frames"] = track.Frames
        };

        if (!string.IsNullOrWhiteSpace(targetName))
        {
            payload["target"] = targetName.Trim();
        }

        return payload;
    }

    public static ScenePoseHierarchy? ParseScenePoseHierarchy(
        string? dataJson,
        NodeType defaultStation = NodeType.Blender,
        SkeletonType defaultSkeleton = SkeletonType.Genesis8Female)
    {
        if (string.IsNullOrWhiteSpace(dataJson))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(dataJson);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("hierarchy", out var nested) && nested.ValueKind == JsonValueKind.Object)
            {
                root = nested;
            }
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var rawObjectJson = root.GetRawText();
            ScenePoseHierarchy? parsed = null;
            try
            {
                parsed = JsonSerializer.Deserialize<ScenePoseHierarchy>(rawObjectJson, SolverJsonOptions);
            }
            catch
            {
                // Повтор ниже с нормализацией строковых перечислений
            }

            if (parsed is null)
            {
                var nodeDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(rawObjectJson, SolverJsonOptions)
                    ?? new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);

                var activeStation = defaultStation;
                if (TryGetStringCaseInsensitive(nodeDict, "active_station", out var stStr)
                    || TryGetStringCaseInsensitive(nodeDict, "station", out stStr))
                {
                    activeStation = ParseStationToken(stStr, defaultStation);
                }

                var skelType = defaultSkeleton;
                if (TryGetStringCaseInsensitive(nodeDict, "skeleton_type", out var skStr)
                    || TryGetStringCaseInsensitive(nodeDict, "skeletonType", out skStr))
                {
                    skelType = ParseSkeletonToken(skStr, defaultSkeleton);
                }

                parsed = new ScenePoseHierarchy
                {
                    ActiveStation = activeStation,
                    SkeletonType = skelType,
                    Archetype = TryGetStringCaseInsensitive(nodeDict, "archetype", out var archStr) && !string.IsNullOrWhiteSpace(archStr)
                        ? archStr
                        : "humanoid",
                    ArmatureName = (TryGetStringCaseInsensitive(nodeDict, "armature_name", out var armStr) || TryGetStringCaseInsensitive(nodeDict, "armatureName", out armStr))
                        ? armStr
                        : string.Empty,
                    Bones = DeserializeCollectionMember<SceneBoneNode>(nodeDict, "bones"),
                    KeyframePoses = DeserializeCollectionMember<SceneKeyframePose>(nodeDict, "keyframe_poses", "keyframePoses"),
                    PropNodes = DeserializeCollectionMember<ScenePropNode>(nodeDict, "prop_nodes", "propNodes"),
                    MorphTargets = DeserializeCollectionMember<SceneMorphTarget>(nodeDict, "morph_targets", "morphTargets")
                };
            }
            else
            {
                if (!root.TryGetProperty("active_station", out _) && !root.TryGetProperty("ActiveStation", out _))
                {
                    parsed.ActiveStation = defaultStation;
                }
                if (parsed.SkeletonType == SkeletonType.None && defaultSkeleton != SkeletonType.None)
                {
                    parsed.SkeletonType = defaultSkeleton;
                }
                if (string.IsNullOrWhiteSpace(parsed.Archetype))
                {
                    parsed.Archetype = "humanoid";
                }
            }

            return parsed;
        }
        catch
        {
            return null;
        }
    }

    public async Task<ScenePoseHierarchyCaptureResult> CaptureScenePoseHierarchyAsync(
        NodeType station,
        AppSettings settings,
        SkeletonType skeletonHint = SkeletonType.Genesis8Female,
        string? targetArmature = null,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildCaptureScenePoseHierarchyPayload(targetArmature, skeletonHint);
        LiveExecutionResult exec = station switch
        {
            NodeType.DAZ => await ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 45).ConfigureAwait(false),
            NodeType.Blender => await ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 60000, headlessContext).ConfigureAwait(false),
            NodeType.Max3ds => await ExecuteMaxStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false),
            NodeType.Unreal => await ExecuteUnrealStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false),
            NodeType.Unity => await ExecuteUnityStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false),
            _ => new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает capture_scene_pose_hierarchy.")
        };

        if (!exec.Ok)
        {
            return new ScenePoseHierarchyCaptureResult(false, null, exec.Output, exec.Error, exec.DataJson);
        }

        var fallbackSkeleton = skeletonHint == SkeletonType.None ? SkeletonType.Genesis8Female : skeletonHint;
        var hierarchy = ParseScenePoseHierarchy(exec.DataJson, station, fallbackSkeleton);
        if (hierarchy is null)
        {
            return new ScenePoseHierarchyCaptureResult(
                false,
                null,
                exec.Output,
                $"Станция {station} вернула пустую или некорректную иерархию позы.",
                exec.DataJson);
        }

        return new ScenePoseHierarchyCaptureResult(true, hierarchy, exec.Output, exec.Error, exec.DataJson);
    }

    public Task<LiveExecutionResult> ApplyBakedAnimationAsync(
        NodeType station,
        BakedAnimationTrack track,
        AppSettings settings,
        string? targetName = null,
        bool clearRange = true,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        ArgumentNullException.ThrowIfNull(track);

        var payload = BuildApplyBakedAnimationPayload(track, targetName, clearRange);
        return station switch
        {
            NodeType.DAZ => ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 120),
            NodeType.Blender => ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 120000, headlessContext),
            NodeType.Max3ds => ExecuteMaxStructuredActionAsync(payload, settings, ct, timeoutMs: 120000),
            NodeType.Unreal => ExecuteUnrealStructuredActionAsync(payload, settings, ct, timeoutMs: 120000),
            NodeType.Unity => ExecuteUnityStructuredActionAsync(payload, settings, ct, timeoutMs: 120000),
            _ => Task.FromResult(new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает apply_baked_animation."))
        };
    }

    private static bool TryGetStringCaseInsensitive(
        IReadOnlyDictionary<string, JsonElement> dict,
        string key,
        out string value)
    {
        if (dict.TryGetValue(key, out var elem) && elem.ValueKind == JsonValueKind.String)
        {
            value = elem.GetString() ?? string.Empty;
            return true;
        }
        value = string.Empty;
        return false;
    }

    private static List<T> DeserializeCollectionMember<T>(
        IReadOnlyDictionary<string, JsonElement> dict,
        params string[] candidateKeys)
    {
        foreach (var key in candidateKeys)
        {
            if (dict.TryGetValue(key, out var elem) && elem.ValueKind == JsonValueKind.Array)
            {
                return JsonSerializer.Deserialize<List<T>>(elem.GetRawText(), SolverJsonOptions) ?? [];
            }
        }
        return [];
    }

    private static NodeType ParseStationToken(string raw, NodeType fallback)
    {
        if (Enum.TryParse<NodeType>(raw, ignoreCase: true, out var parsed))
        {
            return parsed;
        }
        return raw.Trim().ToLowerInvariant() switch
        {
            "daz" or "daz studio" => NodeType.DAZ,
            "blender" => NodeType.Blender,
            "max" or "3ds max" or "max3ds" => NodeType.Max3ds,
            "ue5" or "unreal" or "unreal engine" => NodeType.Unreal,
            "unity" => NodeType.Unity,
            _ => fallback
        };
    }

    private static SkeletonType ParseSkeletonToken(string raw, SkeletonType fallback)
    {
        if (Enum.TryParse<SkeletonType>(raw, ignoreCase: true, out var parsed))
        {
            return parsed;
        }
        var compact = raw.Replace(" ", string.Empty, StringComparison.Ordinal).ToLowerInvariant();
        return compact switch
        {
            "genesis8female" or "genesis8" or "g8f" => SkeletonType.Genesis8Female,
            "genesis8male" or "g8m" => SkeletonType.Genesis8Male,
            "genesis9" or "g9" => SkeletonType.Genesis9,
            "genesis3female" or "genesis3" or "g3f" => SkeletonType.Genesis3Female,
            "genesis3male" or "g3m" => SkeletonType.Genesis3Male,
            "genesis2female" or "g2f" => SkeletonType.Genesis2Female,
            "genesis2male" or "g2m" => SkeletonType.Genesis2Male,
            "genesis1female" or "genesis1" or "genesis" or "g1" or "g1f" => SkeletonType.Genesis1Female,
            "genesis1male" or "g1m" => SkeletonType.Genesis1Male,
            "ue5mannequin" or "ue5" => SkeletonType.Ue5Mannequin,
            "unityhumanoid" or "unity" => SkeletonType.UnityHumanoid,
            "inzoibase" or "inzoi" => SkeletonType.InzoiBase,
            _ => fallback
        };
    }

    public Task<LiveExecutionResult> InspectModKitWorkspaceAsync(
        AppSettings settings,
        PipelineManifest? manifest,
        string? fallbackFbxPath,
        string? fallbackTexturesDir,
        string? fallbackAssetName,
        CancellationToken ct)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            var assetName = !string.IsNullOrWhiteSpace(manifest?.AssetName)
                ? manifest.AssetName
                : (string.IsNullOrWhiteSpace(fallbackAssetName) ? "ModKit_Asset" : fallbackAssetName.Trim());
            var cleanAsset = SanitizeToken(assetName);
            var fbxPath = !string.IsNullOrWhiteSpace(manifest?.FbxFilePath) ? manifest.FbxFilePath : (fallbackFbxPath ?? string.Empty);
            var texDir = !string.IsNullOrWhiteSpace(manifest?.TexturesDir) ? manifest.TexturesDir : (fallbackTexturesDir ?? string.Empty);
            var modKitProjectDir = Path.Combine(settings.ModKitProjectsDir, cleanAsset);
            var stagedFbxPath = Path.Combine(modKitProjectDir, $"{cleanAsset}.fbx");

            var fbxExists = !string.IsNullOrWhiteSpace(fbxPath) && File.Exists(fbxPath);
            var fbxSizeKb = fbxExists ? Math.Round(new FileInfo(fbxPath).Length / 1024.0, 1) : 0.0;

            var texExists = !string.IsNullOrWhiteSpace(texDir) && Directory.Exists(texDir);
            var textureFiles = texExists
                ? Directory.GetFiles(texDir, "*.*", SearchOption.TopDirectoryOnly)
                    .Select(Path.GetFileName)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Cast<string>()
                    .Take(40)
                    .ToList()
                : [];

            var hasDiffuseD = textureFiles.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_D", StringComparison.OrdinalIgnoreCase));
            var hasNormalN = textureFiles.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_N", StringComparison.OrdinalIgnoreCase));
            var hasOrm = textureFiles.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_ORM", StringComparison.OrdinalIgnoreCase));
            var hasMaskM = textureFiles.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_M", StringComparison.OrdinalIgnoreCase));

            var materialSlots = manifest?.MaterialSlots ?? [];
            var invalidSlots = materialSlots.Where(s => !ValidSlotRegex().IsMatch(s)).ToList();
            var unmappedBones = manifest?.UnmappedBones ?? [];

            var issues = new List<string>();
            if (!fbxExists)
                issues.Add($"Рабочий FBX не найден ({(string.IsNullOrWhiteSpace(fbxPath) ? "путь не задан" : fbxPath)}).");
            if (unmappedBones.Count > 0)
                issues.Add($"Немаппированные кости ({unmappedBones.Count}): {string.Join(", ", unmappedBones.Take(15))}");
            if (invalidSlots.Count > 0)
                issues.Add($"Некорректные слоты материалов (пробелы/не-латиница): {string.Join(", ", invalidSlots)}");
            if (!texExists || textureFiles.Count == 0)
            {
                issues.Add("Папка текстур пуста или не указана.");
            }
            else
            {
                if (!hasDiffuseD) issues.Add("Отсутствует BaseColor с суффиксом _D.");
                if (!hasNormalN) issues.Add("Отсутствует DirectX Normal Map с суффиксом _N.");
                if (!hasOrm) issues.Add("Отсутствует упакованная карта _ORM (AO/Roughness/Metallic).");
            }

            var reportObj = new
            {
                assetName,
                assetType = manifest?.AssetType.ToString() ?? "Unknown",
                direction = manifest?.Direction.ToString() ?? "ToModKit",
                fbxPath,
                fbxExists,
                fbxSizeKb,
                texturesDir = texDir,
                texturesDirExists = texExists,
                textureFiles,
                ue5Pbr = new { hasDiffuseD, hasNormalN, hasOrm, hasMaskM },
                materialSlots,
                invalidMaterialSlots = invalidSlots,
                unmappedBones,
                modKitProjectDir,
                modKitProjectDirExists = Directory.Exists(modKitProjectDir),
                stagedFbxPath,
                stagedFbxExists = File.Exists(stagedFbxPath),
                issues
            };

            var summary = issues.Count == 0
                ? $"inZOI ModKit QA [{cleanAsset}]: FBX={(fbxExists ? $"{fbxSizeKb} KB" : "нет")}, текстур={textureFiles.Count} (_D={hasDiffuseD}, _N={hasNormalN}, _ORM={hasOrm}), замечаний нет."
                : $"inZOI ModKit QA [{cleanAsset}]: найдено замечаний ({issues.Count}): {string.Join(" | ", issues.Take(3))}";

            return new LiveExecutionResult(true, summary, string.Empty, JsonSerializer.Serialize(reportObj, JsonOptions));
        }, ct);
    }

    public async Task<LiveExecutionResult> InspectUnityWorkspaceOrLiveAsync(
        AppSettings settings,
        PipelineManifest? manifest,
        string? fallbackFbxPath,
        string? fallbackTexturesDir,
        string? fallbackAssetName,
        CancellationToken ct)
    {
        var live = await InspectUnitySceneAsync(settings, ct).ConfigureAwait(false);
        var assetName = !string.IsNullOrWhiteSpace(manifest?.AssetName)
            ? manifest.AssetName
            : (string.IsNullOrWhiteSpace(fallbackAssetName) ? "Unity_Asset" : fallbackAssetName.Trim());
        var texDir = !string.IsNullOrWhiteSpace(manifest?.TexturesDir) ? manifest.TexturesDir : (fallbackTexturesDir ?? string.Empty);
        var texFiles = !string.IsNullOrWhiteSpace(texDir) && Directory.Exists(texDir)
            ? Directory.GetFiles(texDir, "*.png", SearchOption.TopDirectoryOnly).Select(Path.GetFileName).Where(n => n is not null).Cast<string>().Take(30).ToList()
            : [];

        var hasAlbedo = texFiles.Any(t => t.Contains("_Albedo", StringComparison.OrdinalIgnoreCase));
        var hasNormal = texFiles.Any(t => t.Contains("_Normal", StringComparison.OrdinalIgnoreCase));
        var hasMaskMap = texFiles.Any(t => t.Contains("_MaskMap", StringComparison.OrdinalIgnoreCase));

        var diskReport = new
        {
            assetName,
            unityProjectsDir = settings.UnityProjectsDir,
            liveConnected = live.Ok,
            liveData = live.Ok && !string.IsNullOrWhiteSpace(live.DataJson) ? JsonDocument.Parse(live.DataJson).RootElement : default,
            unityTextures = new { hasAlbedo, hasNormal, hasMaskMap, files = texFiles }
        };

        var summary = live.Ok
            ? $"{live.Output} | Unity текстуры: _Albedo={hasAlbedo}, OpenGL _Normal={hasNormal}, _MaskMap={hasMaskMap}"
            : $"Unity Live Bridge офлайн (:{settings.UnityLivePort}). Ассет [{assetName}] к выгрузке в {settings.UnityProjectsDir} (_Albedo={hasAlbedo}, _Normal={hasNormal}, _MaskMap={hasMaskMap}).";
        return new LiveExecutionResult(true, summary, string.Empty, JsonSerializer.Serialize(diskReport, JsonOptions));
    }

    private async Task<(bool Ok, string Detail)> PingTcpBridgeAsync(int port, CancellationToken ct)
    {
        var res = await SendTcpCommandAsync(NodeType.LocalAI, port, new { cmd = "ping" }, ct, timeoutMs: 1200, operationName: "ping").ConfigureAwait(false);
        return res.Ok
            ? (true, string.IsNullOrWhiteSpace(res.Output) ? $"Online (:{port})" : res.Output)
            : (false, $"Offline (:{port})");
    }

    private Task<LiveExecutionResult> SendTcpCommandAsync(
        int port,
        object payload,
        CancellationToken ct,
        int timeoutMs = 60000)
        => SendTcpCommandAsync(NodeType.LocalAI, port, payload, ct, timeoutMs, ExtractOperationToken(payload));

    private async Task<LiveExecutionResult> SendTcpCommandAsync(
        NodeType station,
        int port,
        object payload,
        CancellationToken ct,
        int timeoutMs = 60000,
        string? operationName = null)
    {
        var opName = string.IsNullOrWhiteSpace(operationName) ? ExtractOperationToken(payload) : operationName.Trim();
        var policyOverride = _scopedHeartbeatPolicy.Value;
        var inactivitySpan = policyOverride is not null
            ? policyOverride.EffectiveInactivityTimeout
            : TimeSpan.FromMilliseconds(Math.Max(500, timeoutMs));
        var maxWallSpan = policyOverride is not null
            ? policyOverride.EffectiveMaxWallClock
            : (timeoutMs >= 5000
                ? TimeSpan.FromMilliseconds(Math.Max((long)timeoutMs * 6, 900_000))
                : TimeSpan.FromMilliseconds(Math.Max(500, timeoutMs)));

        try
        {
            using var client = new TcpClient();
            using (var connectCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                connectCts.CancelAfter(inactivitySpan);
                await client.ConnectAsync("127.0.0.1", port, connectCts.Token).ConfigureAwait(false);
            }

            await using var stream = client.GetStream();
            var requestLine = JsonSerializer.Serialize(payload) + "\n";
            var reqBytes = Encoding.UTF8.GetBytes(requestLine);

            using (var writeCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                writeCts.CancelAfter(inactivitySpan);
                await stream.WriteAsync(reqBytes, writeCts.Token).ConfigureAwait(false);
                await stream.FlushAsync(writeCts.Token).ConfigureAwait(false);
            }

            if (station != NodeType.LocalAI)
            {
                NotifyCommandProgress(new StationCommandProgress(
                    station,
                    opName,
                    "dispatched",
                    10,
                    $"{station}/{opName}: команда отправлена на :{port}, ожидание ответа/heartbeat...",
                    IsHeartbeat: false,
                    DateTimeOffset.UtcNow));
            }

            using var reader = new StreamReader(stream, Encoding.UTF8);
            var startUtc = DateTime.UtcNow;
            var lastActivityUtc = startUtc;
            var maxDeadlineUtc = startUtc + maxWallSpan;

            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var nowUtc = DateTime.UtcNow;
                var inactivityDeadlineUtc = lastActivityUtc + inactivitySpan;
                var effectiveDeadlineUtc = inactivityDeadlineUtc < maxDeadlineUtc ? inactivityDeadlineUtc : maxDeadlineUtc;
                var remaining = effectiveDeadlineUtc - nowUtc;
                if (remaining <= TimeSpan.Zero)
                {
                    var timeoutReason = nowUtc >= maxDeadlineUtc
                        ? $"Таймаут общего лимита ожидания от порта 127.0.0.1:{port} ({(int)maxWallSpan.TotalSeconds} с) для '{opName}'."
                        : $"Таймаут ожидания heartbeat/ответа от порта 127.0.0.1:{port} ({(int)inactivitySpan.TotalMilliseconds} мс без активности).";
                    return new LiveExecutionResult(false, string.Empty, timeoutReason);
                }

                using var readCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                readCts.CancelAfter(remaining);

                string? responseLine;
                try
                {
                    responseLine = await reader.ReadLineAsync(readCts.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    var nowCancel = DateTime.UtcNow;
                    var timeoutReason = nowCancel >= maxDeadlineUtc
                        ? $"Таймаут общего лимита ожидания от порта 127.0.0.1:{port} ({(int)maxWallSpan.TotalSeconds} с) для '{opName}'."
                        : $"Таймаут ожидания heartbeat/ответа от порта 127.0.0.1:{port} ({(int)inactivitySpan.TotalMilliseconds} мс без активности).";
                    return new LiveExecutionResult(false, string.Empty, timeoutReason);
                }

                if (responseLine is null)
                {
                    return new LiveExecutionResult(false, string.Empty, $"Пустой ответ от порта {port}.");
                }

                if (string.IsNullOrWhiteSpace(responseLine))
                {
                    lastActivityUtc = DateTime.UtcNow;
                    continue;
                }

                if (TryParseStreamProgressFrame(responseLine, station, opName, out var progressFrame) && progressFrame is not null)
                {
                    lastActivityUtc = DateTime.UtcNow;
                    NotifyCommandProgress(progressFrame);
                    continue;
                }

                var parsed = JsonSerializer.Deserialize<BridgeWireResponse>(responseLine, JsonOptions);
                if (parsed is null)
                {
                    return new LiveExecutionResult(false, string.Empty, "Некорректный JSON от Live Bridge.");
                }

                var dataJson = parsed.Data.HasValue && parsed.Data.Value.ValueKind != JsonValueKind.Null
                    ? JsonSerializer.Serialize(parsed.Data.Value, JsonOptions)
                    : null;

                if (station != NodeType.LocalAI)
                {
                    NotifyCommandProgress(new StationCommandProgress(
                        station,
                        opName,
                        parsed.Ok ? "completed" : "failed",
                        parsed.Ok ? 100 : null,
                        parsed.Ok ? (string.IsNullOrWhiteSpace(parsed.Output) ? "Выполнено" : parsed.Output) : parsed.Error,
                        IsHeartbeat: false,
                        DateTimeOffset.UtcNow));
                }

                return new LiveExecutionResult(parsed.Ok, parsed.Output, parsed.Error, dataJson);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new LiveExecutionResult(
                false,
                string.Empty,
                $"Нет подключения к порту 127.0.0.1:{port} ({ex.Message}). Убедитесь, что Live-аддон/слушатель запущен в редакторе.");
        }
    }

    private string GetEffectiveDazBridgeDir()
    {
        if (!string.IsNullOrWhiteSpace(DazBridgeDirectoryOverride))
        {
            Directory.CreateDirectory(DazBridgeDirectoryOverride);
            return DazBridgeDirectoryOverride;
        }

        return GetDazBridgeDir();
    }

    private static string GetDazBridgeDir()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var dir = Path.Combine(appData, "Universal3DHub", "LiveBridge");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private (bool Ok, string Detail) CheckDazWatchStatus()
    {
        var hbPath = Path.Combine(GetEffectiveDazBridgeDir(), "daz_heartbeat.txt");
        if (!File.Exists(hbPath))
        {
            return (false, "Queue / CLI (daz_live_exec.dsa)");
        }

        var age = DateTime.UtcNow - File.GetLastWriteTimeUtc(hbPath);
        return age.TotalSeconds < 30.0
            ? (true, "Live Watch активен")
            : (false, "Queue / CLI (daz_live_exec.dsa)");
    }

    private async Task<LiveExecutionResult> SendDazBridgePayloadAsync(
        object commandPayload,
        AppSettings settings,
        int timeoutSeconds,
        CancellationToken ct)
    {
        var rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(JsonSerializer.Serialize(commandPayload)) ?? [];
        var actionName = GetOptionalString(rawDict, "action") ?? "exec";
        var codeSnippet = GetOptionalString(rawDict, "code");
        var vramCheckToken = string.Equals(actionName, "exec", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(codeSnippet)
            ? codeSnippet
            : actionName;

        await EnsurePreStepVramBudgetAsync(NodeType.DAZ, vramCheckToken, settings, ct).ConfigureAwait(false);

        var bridgeDir = GetEffectiveDazBridgeDir();
        var cmdPath = Path.Combine(bridgeDir, "daz_command.json");
        var resPath = Path.Combine(bridgeDir, "daz_result.json");
        var progressPath = Path.Combine(bridgeDir, "daz_progress.json");
        var hbPath = Path.Combine(bridgeDir, "daz_heartbeat.txt");
        var cmdId = Guid.NewGuid().ToString("N");

        if (File.Exists(resPath))
        {
            File.Delete(resPath);
        }

        if (File.Exists(progressPath))
        {
            try
            {
                File.Delete(progressPath);
            }
            catch (IOException)
            {
            }
        }

        rawDict["id"] = cmdId;
        var payloadJson = JsonSerializer.Serialize(rawDict, JsonOptions);
        await File.WriteAllTextAsync(cmdPath, payloadJson, ct).ConfigureAwait(false);

        var (watchActive, _) = CheckDazWatchStatus();
        if (!watchActive)
        {
            var dazScript = Path.Combine(settings.ScriptsDirectory, "daz_live_exec.dsa");
            if (File.Exists(settings.DazExePath) && File.Exists(dazScript))
            {
                // Запускаем отвязанно (/min) через скрытый cmd, чтобы при закрытии временного лаунчера Windows не возвращала фокус окну Hub поверх DAZ
                try
                {
                    using var launcher = new System.Diagnostics.Process
                    {
                        StartInfo = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "cmd.exe",
                            Arguments = $"/c start \"\" /min \"{settings.DazExePath}\" \"{dazScript}\"",
                            WorkingDirectory = settings.WorkspaceRoot,
                            CreateNoWindow = true,
                            UseShellExecute = false
                        }
                    };
                    launcher.Start();
                }
                catch
                {
                    _ = _processRunner.LaunchGuiProcess(settings.DazExePath, [dazScript], settings.WorkspaceRoot, null, out _);
                }
            }
            else
            {
                return new LiveExecutionResult(
                    false,
                    string.Empty,
                    $"Команда записана в {cmdPath}, но DAZ Live Watch не активен. Запустите Scripts/daz_live_exec.dsa внутри DAZ Studio.");
            }
        }

        var policy = _scopedHeartbeatPolicy.Value ?? ResolveHeartbeatPolicy(NodeType.DAZ, vramCheckToken, timeoutSeconds);
        var inactivitySpan = policy.EffectiveInactivityTimeout;
        var maxWallSpan = policy.EffectiveMaxWallClock;
        var pollDelayMs = Math.Clamp(policy.PollIntervalMs, 20, 1000);

        var dispatchUtc = DateTime.UtcNow;
        var lastActivityUtc = dispatchUtc;
        var maxDeadlineUtc = dispatchUtc + maxWallSpan;

        var lastSeenHbWriteUtc = File.Exists(hbPath) ? File.GetLastWriteTimeUtc(hbPath) : DateTime.MinValue;
        var lastSeenHbText = ReadSmallFileTrimmed(hbPath);
        var lastSeenProgressWriteUtc = DateTime.MinValue;
        var lastSeenProgressRaw = string.Empty;
        var lastHbNotificationUtc = DateTime.MinValue;

        NotifyCommandProgress(new StationCommandProgress(
            NodeType.DAZ,
            actionName,
            "dispatched",
            10,
            $"DAZ Studio ({actionName}): ожидание выполнения и heartbeat...",
            IsHeartbeat: false,
            DateTimeOffset.UtcNow));

        while (true)
        {
            ct.ThrowIfCancellationRequested();

            if (File.Exists(resPath))
            {
                try
                {
                    var raw = await File.ReadAllTextAsync(resPath, ct).ConfigureAwait(false);
                    var parsed = JsonSerializer.Deserialize<BridgeWireResponse>(raw, JsonOptions);
                    if (parsed is not null && (string.IsNullOrEmpty(parsed.Id) || parsed.Id == cmdId))
                    {
                        var dataJson = parsed.Data.HasValue && parsed.Data.Value.ValueKind != JsonValueKind.Null
                            ? JsonSerializer.Serialize(parsed.Data.Value, JsonOptions)
                            : null;

                        NotifyCommandProgress(new StationCommandProgress(
                            NodeType.DAZ,
                            actionName,
                            parsed.Ok ? "completed" : "failed",
                            parsed.Ok ? 100 : null,
                            parsed.Ok ? (string.IsNullOrWhiteSpace(parsed.Output) ? "Выполнено" : parsed.Output) : parsed.Error,
                            IsHeartbeat: false,
                            DateTimeOffset.UtcNow));

                        return new LiveExecutionResult(parsed.Ok, parsed.Output, parsed.Error, dataJson);
                    }
                }
                catch (IOException)
                {
                    // Файл еще дописывается DAZ Studio — подождем следующую итерацию
                }
            }

            var nowUtc = DateTime.UtcNow;

            if (File.Exists(progressPath))
            {
                var progWriteUtc = File.GetLastWriteTimeUtc(progressPath);
                var progRaw = ReadSmallFileTrimmed(progressPath);
                if (!string.IsNullOrWhiteSpace(progRaw)
                    && (progWriteUtc > lastSeenProgressWriteUtc || !string.Equals(progRaw, lastSeenProgressRaw, StringComparison.Ordinal)))
                {
                    lastSeenProgressWriteUtc = progWriteUtc;
                    lastSeenProgressRaw = progRaw;

                    if (TryParseDazProgressPayload(progRaw, cmdId, actionName, out var dazProgress) && dazProgress is not null)
                    {
                        lastActivityUtc = nowUtc;
                        NotifyCommandProgress(dazProgress);
                    }
                }
            }

            if (File.Exists(hbPath))
            {
                var hbWriteUtc = File.GetLastWriteTimeUtc(hbPath);
                var hbText = ReadSmallFileTrimmed(hbPath);
                var hbChanged = hbWriteUtc > lastSeenHbWriteUtc
                    || (!string.IsNullOrWhiteSpace(hbText) && !string.Equals(hbText, lastSeenHbText, StringComparison.Ordinal));

                if (hbChanged)
                {
                    lastSeenHbWriteUtc = hbWriteUtc;
                    lastSeenHbText = hbText;
                    lastActivityUtc = nowUtc;

                    if ((nowUtc - lastHbNotificationUtc).TotalSeconds >= 2.0)
                    {
                        lastHbNotificationUtc = nowUtc;
                        NotifyCommandProgress(new StationCommandProgress(
                            NodeType.DAZ,
                            actionName,
                            "heartbeat",
                            null,
                            $"DAZ Studio ({actionName}): получен свежий heartbeat, выполнение продолжается...",
                            IsHeartbeat: true,
                            DateTimeOffset.UtcNow));
                    }
                }
            }

            var inactivityDeadlineUtc = lastActivityUtc + inactivitySpan;
            var effectiveDeadlineUtc = inactivityDeadlineUtc < maxDeadlineUtc ? inactivityDeadlineUtc : maxDeadlineUtc;
            if (nowUtc >= effectiveDeadlineUtc)
            {
                var reason = nowUtc >= maxDeadlineUtc
                    ? $"Таймаут общего лимита ожидания ответа от DAZ Studio ({(int)maxWallSpan.TotalSeconds} с) для '{actionName}'."
                    : $"Таймаут ожидания ответа/heartbeat от DAZ Studio ({(int)inactivitySpan.TotalSeconds} с без активности). Запустите Scripts/daz_live_exec.dsa в открытом окне DAZ.";
                return new LiveExecutionResult(false, string.Empty, reason);
            }

            await Task.Delay(pollDelayMs, ct).ConfigureAwait(false);
        }
    }

    private static string ReadSmallFileTrimmed(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path).Trim() : string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static bool TryParseDazProgressPayload(
        string rawJson,
        string cmdId,
        string actionName,
        out StationCommandProgress? progress)
    {
        progress = null;
        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            var root = doc.RootElement;
            if (root.TryGetProperty("id", out var idProp) && idProp.ValueKind == JsonValueKind.String)
            {
                var msgId = idProp.GetString();
                if (!string.IsNullOrWhiteSpace(msgId) && !string.Equals(msgId, cmdId, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            double? percent = null;
            foreach (var key in new[] { "progress", "percent", "progressPercent" })
            {
                if (root.TryGetProperty(key, out var pProp) && pProp.TryGetDouble(out var dVal))
                {
                    percent = Math.Clamp(dVal, 0.0, 100.0);
                    break;
                }
            }

            var phase = root.TryGetProperty("phase", out var phProp) && phProp.ValueKind == JsonValueKind.String
                ? phProp.GetString() ?? "running"
                : "running";

            var message = root.TryGetProperty("message", out var mProp) && mProp.ValueKind == JsonValueKind.String
                ? mProp.GetString() ?? string.Empty
                : $"DAZ Studio ({actionName}): {phase}";

            var isHb = root.TryGetProperty("heartbeat", out var hbProp) && hbProp.ValueKind == JsonValueKind.True;
            progress = new StationCommandProgress(
                NodeType.DAZ,
                actionName,
                phase,
                percent,
                message,
                isHb,
                DateTimeOffset.UtcNow);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string ExtractOperationToken(object payload)
    {
        if (payload is IDictionary<string, object?> dict)
        {
            return GetOptionalString(new Dictionary<string, object?>(dict, StringComparer.OrdinalIgnoreCase), "action", "cmd") ?? "command";
        }

        try
        {
            var json = JsonSerializer.Serialize(payload);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (doc.RootElement.TryGetProperty("action", out var aProp) && aProp.ValueKind == JsonValueKind.String)
                {
                    return aProp.GetString() ?? "command";
                }
                if (doc.RootElement.TryGetProperty("cmd", out var cProp) && cProp.ValueKind == JsonValueKind.String)
                {
                    return cProp.GetString() ?? "command";
                }
            }
        }
        catch
        {
        }

        return "command";
    }

    public MaterialSpecConversionResult ConvertMaterialsSpecForStation(
        string sourceSpecPath,
        NodeType targetStation,
        string? outputDir = null,
        string? outputSpecPath = null,
        NodeType? sourceStationOverride = null,
        PbrWorkflow? targetWorkflowOverride = null)
        => _texturePipeline.ConvertMaterialsSpecForStation(
            sourceSpecPath,
            targetStation,
            outputDir,
            outputSpecPath,
            sourceStationOverride,
            targetWorkflowOverride);

    public async Task<LiveExecutionResult> ExtractStationMaterialsSpecAsync(
        NodeType station,
        AppSettings settings,
        string? outputSpecPath = null,
        string? target = null,
        string? slotPattern = null,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null,
        bool fallbackToBlenderIfUnavailable = true)
    {
        var payload = new Dictionary<string, object?>
        {
            ["action"] = "extract_materials_spec"
        };
        if (!string.IsNullOrWhiteSpace(outputSpecPath))
        {
            payload["path"] = outputSpecPath;
            payload["specPath"] = outputSpecPath;
        }
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }
        if (!string.IsNullOrWhiteSpace(slotPattern))
        {
            payload["slotPattern"] = slotPattern;
        }

        LiveExecutionResult directResult;
        if (station == NodeType.DAZ)
        {
            directResult = await ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 45).ConfigureAwait(false);
        }
        else if (station == NodeType.Max3ds)
        {
            directResult = await ExecuteMaxStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false);
        }
        else if (station == NodeType.Unreal)
        {
            directResult = await ExecuteUnrealStructuredActionAsync(payload, settings, ct, timeoutMs: 90000).ConfigureAwait(false);
        }
        else if (station == NodeType.Blender)
        {
            var pyCode = BuildBlenderExtractMaterialsSpecScript(target, slotPattern, outputSpecPath);
            directResult = await ExecuteBlenderCommandAsync(new { cmd = "exec", code = pyCode }, settings, headlessContext, ct, timeoutMs: 60000).ConfigureAwait(false);
        }
        else if (station == NodeType.ModKit)
        {
            var caps = StationCapabilities.ForStation(station);
            if (!caps.SupportsBlenderHeadlessFallback || !IsBlenderHeadlessAvailable(settings))
            {
                return new LiveExecutionResult(false, string.Empty, "inZOI ModKit не поддерживает прямое извлечение материалов без Blender headless.");
            }
            var pyCode = BuildBlenderExtractMaterialsSpecScript(target, slotPattern, outputSpecPath);
            var fallback = await ExecuteBlenderHeadlessAsync(new { cmd = "exec", code = pyCode }, settings, headlessContext, ct, timeoutMs: 60000).ConfigureAwait(false);
            directResult = FormatBlenderFallbackResult(station, fallback);
        }
        else
        {
            directResult = new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает прямое извлечение materials_spec.");
        }

        if (!directResult.Ok
            && fallbackToBlenderIfUnavailable
            && station is not NodeType.Blender and not NodeType.ModKit
            && ShouldFallbackToBlenderHeadless(station, "extract_materials_spec", directResult, settings, headlessContext))
        {
            var pyCode = BuildBlenderExtractMaterialsSpecScript(target, slotPattern, outputSpecPath);
            var fallback = await ExecuteBlenderHeadlessAsync(new { cmd = "exec", code = pyCode }, settings, headlessContext, ct, timeoutMs: 60000).ConfigureAwait(false);
            directResult = FormatBlenderFallbackResult(station, fallback, directResult.Error);
        }

        if (directResult.Ok)
        {
            if (string.IsNullOrWhiteSpace(directResult.DataJson)
                && !string.IsNullOrWhiteSpace(outputSpecPath)
                && File.Exists(outputSpecPath))
            {
                var specJson = await File.ReadAllTextAsync(outputSpecPath, Encoding.UTF8, ct).ConfigureAwait(false);
                directResult = directResult with { DataJson = specJson };
            }
            else if (string.IsNullOrWhiteSpace(directResult.DataJson)
                && !string.IsNullOrWhiteSpace(directResult.Output))
            {
                var lines = directResult.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                for (var i = lines.Length - 1; i >= 0; i--)
                {
                    if (lines[i].StartsWith('{') && lines[i].EndsWith('}'))
                    {
                        directResult = directResult with { DataJson = lines[i] };
                        break;
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(outputSpecPath)
                && !File.Exists(outputSpecPath)
                && !string.IsNullOrWhiteSpace(directResult.DataJson))
            {
                var dir = Path.GetDirectoryName(Path.GetFullPath(outputSpecPath));
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                await File.WriteAllTextAsync(outputSpecPath, directResult.DataJson, Encoding.UTF8, ct).ConfigureAwait(false);
            }
        }

        return directResult;
    }

    public async Task<LiveExecutionResult> ApplyMaterialsSpecToStationAsync(
        NodeType targetStation,
        AppSettings settings,
        string specPath,
        string? texturesDir = null,
        string? materialsDir = null,
        NodeType? sourceStationOverride = null,
        PbrWorkflow? targetWorkflowOverride = null,
        bool autoConvertMaps = true,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null,
        bool fallbackToBlenderIfUnavailable = true)
    {
        if (string.IsNullOrWhiteSpace(specPath) || !File.Exists(specPath))
        {
            return new LiveExecutionResult(false, string.Empty, $"Файл materials_spec.json не найден: {specPath}");
        }

        var effectiveSpecPath = specPath;
        var effectiveTexturesDir = texturesDir;
        MaterialSpecConversionResult? conversion = null;

        if (autoConvertMaps)
        {
            var specDir = Path.GetDirectoryName(Path.GetFullPath(specPath)) ?? Path.GetTempPath();
            var stagingDir = Path.Combine(specDir, $"Converted_{targetStation}");
            var stagingSpecPath = Path.Combine(stagingDir, "materials_spec.json");
            conversion = ConvertMaterialsSpecForStation(
                specPath,
                targetStation,
                outputDir: stagingDir,
                outputSpecPath: stagingSpecPath,
                sourceStationOverride: sourceStationOverride,
                targetWorkflowOverride: targetWorkflowOverride);
            effectiveSpecPath = conversion.OutputSpecPath;
            if (string.IsNullOrWhiteSpace(effectiveTexturesDir))
            {
                effectiveTexturesDir = conversion.OutputDir;
            }
        }

        if (targetStation == NodeType.ModKit)
        {
            var modSummary = conversion is not null
                ? $"Подготовлены материалы и текстуры DirectX + ORM для inZOI ModKit: {conversion.MaterialCount} шт. ({conversion.OutputDir})."
                : $"Подготовлена спецификация материалов для inZOI ModKit: {effectiveSpecPath}.";
            return new LiveExecutionResult(
                true,
                modSummary,
                string.Empty,
                conversion is not null ? JsonSerializer.Serialize(conversion, JsonOptions) : null);
        }

        LiveExecutionResult result;
        if (targetStation == NodeType.Unreal)
        {
            var payload = new Dictionary<string, object?>
            {
                ["action"] = "apply_materials_spec",
                ["specPath"] = effectiveSpecPath,
                ["destinationPath"] = string.IsNullOrWhiteSpace(materialsDir) ? "/Game/Imported/Materials" : materialsDir,
                ["texturesDestination"] = string.IsNullOrWhiteSpace(texturesDir) ? "/Game/Imported/Textures" : texturesDir,
                ["autoFlags"] = true,
                ["flipNormalGreen"] = false
            };
            result = await ExecuteUnrealStructuredActionAsync(payload, settings, ct, timeoutMs: 120000).ConfigureAwait(false);
        }
        else if (targetStation == NodeType.Unity)
        {
            var payload = new Dictionary<string, object?>
            {
                ["action"] = "apply_materials_spec",
                ["specPath"] = effectiveSpecPath,
                ["materialsDir"] = string.IsNullOrWhiteSpace(materialsDir) ? "Assets/Imported/Materials" : materialsDir,
                ["texturesDir"] = string.IsNullOrWhiteSpace(effectiveTexturesDir) ? "Assets/Imported/Textures" : effectiveTexturesDir
            };
            result = await ExecuteUnityStructuredActionAsync(payload, settings, ct, timeoutMs: 120000).ConfigureAwait(false);
        }
        else if (targetStation == NodeType.Max3ds)
        {
            var payload = new Dictionary<string, object?>
            {
                ["action"] = "apply_materials_spec",
                ["specPath"] = effectiveSpecPath,
                ["texturesDir"] = effectiveTexturesDir ?? string.Empty,
                ["normalFormat"] = "DirectX",
                ["invertNormalY"] = false
            };
            result = await ExecuteMaxStructuredActionAsync(payload, settings, ct, timeoutMs: 120000).ConfigureAwait(false);
        }
        else if (targetStation == NodeType.Blender)
        {
            result = await ApplyMaterialsSpecToBlenderAsync(settings, effectiveSpecPath, ct, headlessContext).ConfigureAwait(false);
        }
        else if (targetStation == NodeType.DAZ)
        {
            result = await ApplyMaterialsSpecToDazAsync(settings, effectiveSpecPath, ct).ConfigureAwait(false);
        }
        else
        {
            result = new LiveExecutionResult(false, string.Empty, $"Станция {targetStation} не поддерживает apply_materials_spec.");
        }

        if (!result.Ok
            && fallbackToBlenderIfUnavailable
            && targetStation != NodeType.Blender
            && ShouldFallbackToBlenderHeadless(targetStation, "apply_materials_spec", result, settings, headlessContext))
        {
            var fallback = await ApplyMaterialsSpecToBlenderAsync(settings, effectiveSpecPath, ct, headlessContext).ConfigureAwait(false);
            result = FormatBlenderFallbackResult(targetStation, fallback, result.Error);
        }

        return result;
    }

    public async Task<LiveExecutionResult> TransferMaterialsBetweenStationsAsync(
        NodeType sourceStation,
        NodeType targetStation,
        AppSettings settings,
        string workDir,
        string? target = null,
        PbrWorkflow? targetWorkflowOverride = null,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workDir);
        Directory.CreateDirectory(workDir);

        var sourceSpecPath = Path.Combine(workDir, $"materials_spec_{sourceStation}.json");
        var extractRes = await ExtractStationMaterialsSpecAsync(
            sourceStation,
            settings,
            sourceSpecPath,
            target,
            slotPattern: null,
            ct,
            headlessContext,
            fallbackToBlenderIfUnavailable: true).ConfigureAwait(false);

        if (!extractRes.Ok)
        {
            return extractRes;
        }

        if (!File.Exists(sourceSpecPath))
        {
            return new LiveExecutionResult(
                false,
                extractRes.Output,
                $"Станция {sourceStation} завершила extract_materials_spec, но файл {sourceSpecPath} не создан.");
        }

        return await ApplyMaterialsSpecToStationAsync(
            targetStation,
            settings,
            sourceSpecPath,
            texturesDir: null,
            materialsDir: null,
            sourceStationOverride: sourceStation,
            targetWorkflowOverride: targetWorkflowOverride,
            autoConvertMaps: true,
            ct: ct,
            headlessContext: headlessContext,
            fallbackToBlenderIfUnavailable: true).ConfigureAwait(false);
    }

    private async Task<LiveExecutionResult> ApplyMaterialsSpecToBlenderAsync(
        AppSettings settings,
        string specPath,
        CancellationToken ct,
        BlenderHeadlessContext? headlessContext)
    {
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(specPath, ct).ConfigureAwait(false));
        if (!doc.RootElement.TryGetProperty("materials", out var matsEl) || matsEl.ValueKind != JsonValueKind.Array || matsEl.GetArrayLength() == 0)
        {
            return new LiveExecutionResult(true, "Список материалов для Blender пуст.", string.Empty);
        }

        var applied = 0;
        var errors = new List<string>();
        foreach (var mat in matsEl.EnumerateArray())
        {
            var matName = mat.TryGetProperty("name", out var nEl) ? nEl.GetString() ?? string.Empty : string.Empty;
            var payload = new Dictionary<string, object?>
            {
                ["materialsSpecPath"] = specPath
            };
            if (!string.IsNullOrWhiteSpace(matName))
            {
                payload["material"] = matName;
                payload["slotPattern"] = matName;
            }
            if (mat.TryGetProperty("baseColor", out var bcEl) && bcEl.ValueKind == JsonValueKind.Array)
            {
                payload["baseColor"] = JsonSerializer.Deserialize<double[]>(bcEl.GetRawText());
            }
            if (mat.TryGetProperty("roughness", out var rEl) && rEl.TryGetDouble(out var rVal))
            {
                payload["roughness"] = rVal;
            }
            if (mat.TryGetProperty("metallic", out var mEl) && mEl.TryGetDouble(out var mVal))
            {
                payload["metallic"] = mVal;
            }
            if (mat.TryGetProperty("textures", out var texEl) && texEl.ValueKind == JsonValueKind.Object)
            {
                CopyTextureIfPresent(texEl, "diffuse", payload, "diffusePath");
                CopyTextureIfPresent(texEl, "normal", payload, "normalPath");
                CopyTextureIfPresent(texEl, "roughness", payload, "roughnessPath");
                CopyTextureIfPresent(texEl, "metallic", payload, "metallicPath");
                CopyTextureIfPresent(texEl, "ao", payload, "aoPath");
                CopyTextureIfPresent(texEl, "emission", payload, "emissionPath");
            }

            var stepRes = await ExecuteBlenderMaterialSwapAsync(settings, payload, jobDir: Path.GetDirectoryName(specPath), ct, timeoutMs: 60000, headlessContext).ConfigureAwait(false);
            if (stepRes.Ok)
            {
                applied++;
            }
            else if (!string.IsNullOrWhiteSpace(stepRes.Error))
            {
                errors.Add($"{matName}: {stepRes.Error}");
            }
        }

        return applied > 0 || errors.Count == 0
            ? new LiveExecutionResult(true, $"Применено материалов в Blender по materials_spec.json: {applied} шт.", string.Join(" | ", errors))
            : new LiveExecutionResult(false, string.Empty, string.Join(" | ", errors));
    }

    private async Task<LiveExecutionResult> ApplyMaterialsSpecToDazAsync(
        AppSettings settings,
        string specPath,
        CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(specPath, ct).ConfigureAwait(false));
        if (!doc.RootElement.TryGetProperty("materials", out var matsEl) || matsEl.ValueKind != JsonValueKind.Array || matsEl.GetArrayLength() == 0)
        {
            return new LiveExecutionResult(true, "Список материалов для DAZ Studio пуст.", string.Empty);
        }

        var applied = 0;
        var errors = new List<string>();
        foreach (var mat in matsEl.EnumerateArray())
        {
            var matName = mat.TryGetProperty("name", out var nEl) ? nEl.GetString() ?? string.Empty : string.Empty;
            var payload = new Dictionary<string, object?>
            {
                ["materialsSpecPath"] = specPath
            };
            if (!string.IsNullOrWhiteSpace(matName))
            {
                payload["surface"] = matName;
                payload["slotPattern"] = matName;
            }
            if (mat.TryGetProperty("roughness", out var rEl) && rEl.TryGetDouble(out var rVal))
            {
                payload["roughness"] = rVal;
            }
            if (mat.TryGetProperty("metallic", out var mEl) && mEl.TryGetDouble(out var mVal))
            {
                payload["metallic"] = mVal;
            }
            if (mat.TryGetProperty("textures", out var texEl) && texEl.ValueKind == JsonValueKind.Object)
            {
                CopyTextureIfPresent(texEl, "diffuse", payload, "diffusePath");
                CopyTextureIfPresent(texEl, "normal", payload, "normalPath");
                CopyTextureIfPresent(texEl, "roughness", payload, "roughnessPath");
                CopyTextureIfPresent(texEl, "metallic", payload, "metallicPath");
            }

            var stepRes = await ExecuteDazMaterialSwapAsync(settings, payload, ct, timeoutSeconds: 45).ConfigureAwait(false);
            if (stepRes.Ok)
            {
                applied++;
            }
            else if (!string.IsNullOrWhiteSpace(stepRes.Error))
            {
                errors.Add($"{matName}: {stepRes.Error}");
            }
        }

        return applied > 0 || errors.Count == 0
            ? new LiveExecutionResult(true, $"Применено материалов в DAZ Studio по materials_spec.json: {applied} шт.", string.Join(" | ", errors))
            : new LiveExecutionResult(false, string.Empty, string.Join(" | ", errors));
    }

    private static void CopyTextureIfPresent(
        JsonElement texEl,
        string sourceKey,
        Dictionary<string, object?> payload,
        string targetKey)
    {
        if (texEl.TryGetProperty(sourceKey, out var pathEl) && pathEl.ValueKind == JsonValueKind.String)
        {
            var path = pathEl.GetString();
            if (!string.IsNullOrWhiteSpace(path))
            {
                payload[targetKey] = path;
            }
        }
    }

    private static string BuildBlenderExtractMaterialsSpecScript(string? target, string? slotPattern, string? outputSpecPath)
    {
        var targetLit = JsonSerializer.Serialize(target ?? string.Empty);
        var patternLit = JsonSerializer.Serialize(slotPattern ?? string.Empty);
        var outLit = JsonSerializer.Serialize(outputSpecPath ?? string.Empty);

        return $@"import json, os, fnmatch, bpy
target_q = {targetLit}.strip().lower()
pattern_q = {patternLit}.strip().lower()
out_path = {outLit}.strip()
specs = []
unique_tex = []
def _reg(p):
    clean = str(p or '').strip().replace('\\', '/')
    if clean and clean not in unique_tex:
        unique_tex.append(clean)
    return clean
def _linked_img(inp):
    if inp and inp.is_linked:
        src = inp.links[0].from_node
        if src.type == 'TEX_IMAGE' and getattr(src, 'image', None):
            return _reg(bpy.path.abspath(src.image.filepath or src.image.filepath_raw))
        if src.type == 'NORMAL_MAP':
            c_in = src.inputs.get('Color')
            if c_in and c_in.is_linked and c_in.links[0].from_node.type == 'TEX_IMAGE':
                img = c_in.links[0].from_node.image
                if img:
                    return _reg(bpy.path.abspath(img.filepath or img.filepath_raw))
    return ''
for obj in bpy.data.objects:
    if obj.type != 'MESH':
        continue
    if target_q and target_q not in obj.name.lower():
        continue
    for idx, slot in enumerate(obj.material_slots):
        mat = slot.material
        if mat is None:
            continue
        if pattern_q and not fnmatch.fnmatch(mat.name.lower(), pattern_q):
            continue
        bsdf = None
        if mat.use_nodes and mat.node_tree:
            for n in mat.node_tree.nodes:
                if n.type == 'BSDF_PRINCIPLED':
                    bsdf = n
                    break
        bc = list(bsdf.inputs['Base Color'].default_value) if bsdf and 'Base Color' in bsdf.inputs else [0.8, 0.8, 0.8, 1.0]
        r_val = float(bsdf.inputs['Roughness'].default_value) if bsdf and 'Roughness' in bsdf.inputs else 0.5
        m_val = float(bsdf.inputs['Metallic'].default_value) if bsdf and 'Metallic' in bsdf.inputs else 0.0
        tex = {{
            'diffuse': _linked_img(bsdf.inputs.get('Base Color')) if bsdf else '',
            'roughness': _linked_img(bsdf.inputs.get('Roughness')) if bsdf else '',
            'metallic': _linked_img(bsdf.inputs.get('Metallic')) if bsdf else '',
            'normal': _linked_img(bsdf.inputs.get('Normal')) if bsdf else '',
            'emission': _linked_img(bsdf.inputs.get('Emission Color') or bsdf.inputs.get('Emission')) if bsdf else '',
        }}
        specs.append({{
            'name': mat.name,
            'nodeName': obj.name,
            'slotIndex': idx,
            'baseColor': [round(float(v), 4) for v in bc[:4]],
            'roughness': round(r_val, 4),
            'metallic': round(m_val, 4),
            'alpha': round(float(bsdf.inputs['Alpha'].default_value) if bsdf and 'Alpha' in bsdf.inputs else 1.0, 4),
            'textures': tex,
        }})
result_obj = {{
    'schema': 1,
    'sourceStation': 'blender',
    'normalFormat': 'OpenGL',
    'workflow': 'MetalRough',
    'materialsCount': len(specs),
    'textureFiles': unique_tex,
    'materials': specs,
}}
if out_path:
    os.makedirs(os.path.dirname(os.path.abspath(out_path)), exist_ok=True)
    with open(out_path, 'w', encoding='utf-8') as fh:
        json.dump(result_obj, fh, ensure_ascii=False, indent=2)
print(json.dumps(result_obj, ensure_ascii=False))
";
    }

    public static AssetProvenance RecordAssetProvenance(
        PipelineManifest manifest,
        NodeType sourceStation,
        NodeType targetStation,
        string? sourceAssetPath = null,
        IEnumerable<string>? bakedMorphs = null,
        IDictionary<string, double>? activeMorphValues = null,
        string? skeletonGeneration = null)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        return manifest.RecordProvenance(
            sourceStation,
            targetStation,
            sourceAssetPath,
            bakedMorphs,
            activeMorphValues,
            skeletonGeneration);
    }

    public static AssetProvenanceValidationResult ValidateAssetProvenance(
        AssetProvenance provenance,
        NodeType targetStation)
    {
        ArgumentNullException.ThrowIfNull(provenance);
        var targetCaps = StationCapabilities.ForStation(targetStation);
        var warnings = new List<string>();

        if (!string.Equals(provenance.NormalFormat, targetCaps.NormalConvention, StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add($"Формат нормалей '{provenance.NormalFormat}' не совпадает с целевой станцией {targetStation} ({targetCaps.NormalConvention}).");
        }

        if (!string.Equals(provenance.TargetUpAxis, targetCaps.UpAxis, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(provenance.TargetForwardAxis, targetCaps.ForwardAxis, StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add($"Оси в метаданных provenance ({provenance.TargetUpAxis}/{provenance.TargetForwardAxis}) отличаются от {targetStation} ({targetCaps.UpAxis}/{targetCaps.ForwardAxis}).");
        }

        if (provenance.UnitScaleCm <= 0.0 || Math.Abs(provenance.UnitScaleCm - targetCaps.UnitScaleCm) > 0.001)
        {
            warnings.Add($"Единицы масштаба ({provenance.UnitScaleCm} см) отличаются от целевой станции {targetStation} ({targetCaps.UnitScaleCm} см).");
        }

        var compatible = warnings.Count == 0;
        var summary = compatible
            ? $"Provenance совместим с {targetStation}: {targetCaps.UpAxis}/{targetCaps.ForwardAxis}, 1 unit = {targetCaps.UnitScaleCm} cm, Normal={targetCaps.NormalConvention}, запечено морфов={provenance.BakedMorphs.Count}."
            : $"Предупреждения совместимости Provenance для {targetStation}: {string.Join(" ", warnings)}";

        return new AssetProvenanceValidationResult(compatible, warnings, summary);
    }

    public async Task<SceneCheckpointResult> SaveSceneCheckpointAsync(
        NodeType station,
        AppSettings settings,
        string checkpointDir,
        string? label = null,
        PipelineManifest? manifest = null,
        string? target = null,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null,
        bool includeFbxSnapshot = true,
        bool includePoseHierarchy = true,
        bool includeMaterialsSpec = true,
        bool allowOfflineSnapshotFallback = true)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var rootDir = string.IsNullOrWhiteSpace(checkpointDir)
            ? GetDefaultCheckpointDirectory(settings, manifest)
            : Path.GetFullPath(checkpointDir);
        Directory.CreateDirectory(rootDir);

        var safeLabel = string.IsNullOrWhiteSpace(label) ? $"{station}_checkpoint" : label.Trim();
        var checkpointId = $"cp_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N")[..8]}";
        var cpFolder = Path.Combine(rootDir, checkpointId);
        Directory.CreateDirectory(cpFolder);

        var record = new SceneCheckpointRecord
        {
            CheckpointId = checkpointId,
            Label = safeLabel,
            Station = station,
            CreatedAtUtc = DateTime.UtcNow.ToString("O")
        };

        var notes = new List<string>();
        var primaryOk = false;
        var primaryError = string.Empty;

        var fbxPath = Path.Combine(cpFolder, "scene_snapshot.fbx");
        var posePath = Path.Combine(cpFolder, "pose_hierarchy.json");
        var matSpecPath = Path.Combine(cpFolder, "materials_spec.json");
        var manifestBackupPath = Path.Combine(cpFolder, "manifest_backup.json");
        var checkpointJsonPath = Path.Combine(cpFolder, "checkpoint.json");

        if (station == NodeType.Blender)
        {
            var blendBackupPath = Path.Combine(cpFolder, "scene_backup.blend");
            var pyCode = BuildBlenderSaveCheckpointScript(blendBackupPath);
            var blendRes = await ExecuteBlenderCommandAsync(
                new { cmd = "exec", code = pyCode },
                settings,
                headlessContext,
                ct,
                timeoutMs: 60000).ConfigureAwait(false);

            if (blendRes.Ok && File.Exists(blendBackupPath))
            {
                primaryOk = true;
                record.Strategy = "BlenderSaveMainfileCopy";
                record.SceneBackupPath = blendBackupPath;
                notes.Add($"Сохранен .blend снимок: {blendBackupPath}");
            }
            else
            {
                primaryError = blendRes.Error;
                if (includeFbxSnapshot)
                {
                    var fbxRes = await ExportStationFbxAsync(
                        NodeType.Blender,
                        settings,
                        fbxPath,
                        target,
                        selectedOnly: false,
                        bakeAnim: true,
                        ct,
                        headlessContext,
                        fallbackToBlenderIfUnavailable: false).ConfigureAwait(false);
                    if (fbxRes.Ok && File.Exists(fbxPath))
                    {
                        primaryOk = true;
                        record.Strategy = "BlenderFbxSnapshot";
                        record.SnapshotPath = fbxPath;
                        notes.Add($"Сохранен FBX снимок: {fbxPath}");
                    }
                    else if (!string.IsNullOrWhiteSpace(fbxRes.Error))
                    {
                        primaryError = string.IsNullOrWhiteSpace(primaryError) ? fbxRes.Error : $"{primaryError} | {fbxRes.Error}";
                    }
                }
            }
        }
        else if (station == NodeType.DAZ)
        {
            var dufBackupPath = Path.Combine(cpFolder, "scene_backup.duf");
            var dsaCode = BuildDazSaveCheckpointScript(dufBackupPath);
            var dufRes = await SendDazBridgePayloadAsync(
                new { action = "exec", code = dsaCode },
                settings,
                timeoutSeconds: 60,
                ct).ConfigureAwait(false);

            if (dufRes.Ok && File.Exists(dufBackupPath))
            {
                primaryOk = true;
                record.Strategy = "DazSaveDuf";
                record.SceneBackupPath = dufBackupPath;
                notes.Add($"Сохранен .duf снимок: {dufBackupPath}");
            }
            else
            {
                primaryError = dufRes.Error;
                if (includeFbxSnapshot)
                {
                    var fbxRes = await ExportStationFbxAsync(
                        NodeType.DAZ,
                        settings,
                        fbxPath,
                        target,
                        selectedOnly: false,
                        bakeAnim: true,
                        ct,
                        headlessContext,
                        fallbackToBlenderIfUnavailable: false).ConfigureAwait(false);
                    if (fbxRes.Ok && File.Exists(fbxPath))
                    {
                        primaryOk = true;
                        record.Strategy = "DazFbxSnapshot";
                        record.SnapshotPath = fbxPath;
                        notes.Add($"Сохранен DAZ FBX снимок: {fbxPath}");
                    }
                    else if (!string.IsNullOrWhiteSpace(fbxRes.Error))
                    {
                        primaryError = string.IsNullOrWhiteSpace(primaryError) ? fbxRes.Error : $"{primaryError} | {fbxRes.Error}";
                    }
                }
            }
        }
        else if (station == NodeType.Max3ds)
        {
            var maxBackupPath = Path.Combine(cpFolder, "scene_backup.max");
            var maxPyCode = BuildMaxSaveCheckpointScript(maxBackupPath);
            var maxRes = await SendTcpCommandAsync(
                settings.MaxLivePort,
                new { cmd = "exec", code = maxPyCode },
                ct,
                timeoutMs: 60000).ConfigureAwait(false);

            if (maxRes.Ok && File.Exists(maxBackupPath))
            {
                primaryOk = true;
                record.Strategy = "MaxSaveLoadFile";
                record.SceneBackupPath = maxBackupPath;
                notes.Add($"Сохранен .max снимок: {maxBackupPath}");
            }
            else
            {
                primaryError = maxRes.Error;
                if (includeFbxSnapshot)
                {
                    var fbxRes = await ExportStationFbxAsync(
                        NodeType.Max3ds,
                        settings,
                        fbxPath,
                        target,
                        selectedOnly: false,
                        bakeAnim: true,
                        ct,
                        headlessContext,
                        fallbackToBlenderIfUnavailable: false).ConfigureAwait(false);
                    if (fbxRes.Ok && File.Exists(fbxPath))
                    {
                        primaryOk = true;
                        record.Strategy = "MaxFbxSnapshot";
                        record.SnapshotPath = fbxPath;
                        notes.Add($"Сохранен 3ds Max FBX снимок: {fbxPath}");
                    }
                    else if (!string.IsNullOrWhiteSpace(fbxRes.Error))
                    {
                        primaryError = string.IsNullOrWhiteSpace(primaryError) ? fbxRes.Error : $"{primaryError} | {fbxRes.Error}";
                    }
                }
            }
        }
        else if (station == NodeType.Unreal)
        {
            var ueStatePath = Path.Combine(cpFolder, "ue5_level_state.json");
            var uePyCode = BuildUnrealSaveCheckpointScript(ueStatePath);
            var ueRes = await SendTcpCommandAsync(
                settings.UnrealLivePort,
                new { cmd = "exec", code = uePyCode },
                ct,
                timeoutMs: 60000).ConfigureAwait(false);

            if (ueRes.Ok && File.Exists(ueStatePath))
            {
                primaryOk = true;
                record.Strategy = "Ue5LevelAndFbxSnapshot";
                record.SceneBackupPath = ueStatePath;
                notes.Add($"Сохранено состояние уровня UE5: {ueStatePath}");
            }
            else
            {
                primaryError = ueRes.Error;
            }

            if (includeFbxSnapshot)
            {
                var fbxRes = await ExportStationFbxAsync(
                    NodeType.Unreal,
                    settings,
                    fbxPath,
                    target,
                    selectedOnly: false,
                    bakeAnim: true,
                    ct,
                    headlessContext,
                    fallbackToBlenderIfUnavailable: false).ConfigureAwait(false);
                if (fbxRes.Ok && File.Exists(fbxPath))
                {
                    primaryOk = true;
                    if (string.IsNullOrWhiteSpace(record.Strategy))
                    {
                        record.Strategy = "Ue5FbxSnapshot";
                    }
                    record.SnapshotPath = fbxPath;
                    notes.Add($"Сохранен UE5 FBX снимок: {fbxPath}");
                }
                else if (!primaryOk && !string.IsNullOrWhiteSpace(fbxRes.Error))
                {
                    primaryError = string.IsNullOrWhiteSpace(primaryError) ? fbxRes.Error : $"{primaryError} | {fbxRes.Error}";
                }
            }
        }
        else if (station == NodeType.Unity)
        {
            // Unity строго без exec: только структурированный экспорт FBX + JSON-снимки позы и материалов
            if (includeFbxSnapshot)
            {
                var fbxRes = await ExportStationFbxAsync(
                    NodeType.Unity,
                    settings,
                    fbxPath,
                    target,
                    selectedOnly: false,
                    bakeAnim: true,
                    ct,
                    headlessContext,
                    fallbackToBlenderIfUnavailable: false).ConfigureAwait(false);
                if (fbxRes.Ok && File.Exists(fbxPath))
                {
                    primaryOk = true;
                    record.Strategy = "UnityFbxAndPoseSnapshot";
                    record.SnapshotPath = fbxPath;
                    notes.Add($"Сохранен Unity FBX снимок (без exec): {fbxPath}");
                }
                else
                {
                    primaryError = fbxRes.Error;
                }
            }
        }
        else if (station == NodeType.ModKit)
        {
            var copiedCount = CopyLocalSnapshotArtifacts(cpFolder, manifest, headlessContext, record, notes);
            if (copiedCount > 0 || manifest is not null)
            {
                primaryOk = true;
                record.Strategy = "ModKitDiskSnapshot";
            }
            else
            {
                primaryError = "Для чекпоинта ModKit отсутствуют локальные артефакты (manifest или FBX/.blend).";
            }
        }

        if (includePoseHierarchy && station != NodeType.ModKit && station != NodeType.LocalAI)
        {
            var poseRes = await CaptureScenePoseHierarchyAsync(
                station,
                settings,
                manifest?.CurrentSkeleton ?? SkeletonType.Genesis8Female,
                target,
                ct,
                headlessContext).ConfigureAwait(false);
            if (poseRes.Ok && !string.IsNullOrWhiteSpace(poseRes.DataJson))
            {
                await File.WriteAllTextAsync(posePath, poseRes.DataJson, Encoding.UTF8, ct).ConfigureAwait(false);
                record.PoseHierarchyJsonPath = posePath;
                notes.Add("Сохранена иерархия позы/костей (pose_hierarchy.json).");
                if (!primaryOk && station == NodeType.Unity)
                {
                    primaryOk = true;
                    record.Strategy = "UnityFbxAndPoseSnapshot";
                }
            }
        }

        if (includeMaterialsSpec && station != NodeType.ModKit && station != NodeType.LocalAI)
        {
            var matRes = await ExtractStationMaterialsSpecAsync(
                station,
                settings,
                matSpecPath,
                target,
                slotPattern: null,
                ct,
                headlessContext,
                fallbackToBlenderIfUnavailable: false).ConfigureAwait(false);
            if (matRes.Ok && File.Exists(matSpecPath))
            {
                record.MaterialsSpecPath = matSpecPath;
                notes.Add("Сохранена спецификация материалов (materials_spec.json).");
            }
        }

        if (!primaryOk && allowOfflineSnapshotFallback && station != NodeType.ModKit)
        {
            var copiedCount = CopyLocalSnapshotArtifacts(cpFolder, manifest, headlessContext, record, notes);
            if (copiedCount > 0 || manifest is not null)
            {
                primaryOk = true;
                record.Strategy = "OfflineManifestAndFileSnapshot";
                if (!string.IsNullOrWhiteSpace(primaryError))
                {
                    notes.Add($"Живой мост {station} оффлайн ({primaryError}); выполнен локальный снимок артефактов.");
                }
            }
        }

        if (!primaryOk)
        {
            var failMsg = string.IsNullOrWhiteSpace(primaryError)
                ? $"Станция {station} недоступна и не переданы локальные файлы/manifest для чекпоинта."
                : $"Не удалось создать чекпоинт сцены {station}: {primaryError}";
            return new SceneCheckpointResult(false, null, string.Empty, failMsg);
        }

        if (manifest is not null)
        {
            if (manifest.Provenance.CapturedAtUtc.Length == 0)
            {
                manifest.RecordProvenance(station, station, manifest.FbxFilePath);
            }
            record.ManifestSnapshotPath = manifestBackupPath;
            manifest.SceneCheckpoints.Add(record);
            record.Notes = string.Join(" ", notes);
            manifest.SaveToFile(manifestBackupPath);
        }
        else
        {
            record.Notes = string.Join(" ", notes);
        }

        var cpJson = JsonSerializer.Serialize(record, JsonOptions);
        await File.WriteAllTextAsync(checkpointJsonPath, cpJson, Encoding.UTF8, ct).ConfigureAwait(false);

        var outputSummary = $"Чекпоинт {record.CheckpointId} ({record.Station} / {record.Strategy}) сохранён в {cpFolder}.";
        return new SceneCheckpointResult(true, record, outputSummary, string.Empty, cpJson);
    }

    public async Task<SceneCheckpointResult> RestoreSceneCheckpointAsync(
        string checkpointPathOrDir,
        AppSettings settings,
        PipelineManifest? manifest = null,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        if (string.IsNullOrWhiteSpace(checkpointPathOrDir))
        {
            return new SceneCheckpointResult(false, null, string.Empty, "Не указан путь к чекпоинту сцены.");
        }

        var jsonPath = Directory.Exists(checkpointPathOrDir)
            ? Path.Combine(checkpointPathOrDir, "checkpoint.json")
            : checkpointPathOrDir;

        if (!File.Exists(jsonPath))
        {
            return new SceneCheckpointResult(false, null, string.Empty, $"Файл чекпоинта checkpoint.json не найден: {jsonPath}");
        }

        SceneCheckpointRecord? record;
        try
        {
            var rawJson = await File.ReadAllTextAsync(jsonPath, Encoding.UTF8, ct).ConfigureAwait(false);
            record = JsonSerializer.Deserialize<SceneCheckpointRecord>(rawJson, JsonOptions);
        }
        catch (Exception ex)
        {
            return new SceneCheckpointResult(false, null, string.Empty, $"Ошибка чтения чекпоинта {jsonPath}: {ex.Message}");
        }

        if (record is null)
        {
            return new SceneCheckpointResult(false, null, string.Empty, $"Пустой файл чекпоинта: {jsonPath}");
        }

        return await RestoreSceneCheckpointAsync(record, settings, manifest, ct, headlessContext).ConfigureAwait(false);
    }

    public async Task<SceneCheckpointResult> RestoreSceneCheckpointAsync(
        SceneCheckpointRecord checkpoint,
        AppSettings settings,
        PipelineManifest? manifest = null,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        ArgumentNullException.ThrowIfNull(checkpoint);
        ArgumentNullException.ThrowIfNull(settings);

        var restoredSteps = new List<string>();
        var station = checkpoint.Station;

        if (station == NodeType.Blender
            && !string.IsNullOrWhiteSpace(checkpoint.SceneBackupPath)
            && File.Exists(checkpoint.SceneBackupPath)
            && string.Equals(Path.GetExtension(checkpoint.SceneBackupPath), ".blend", StringComparison.OrdinalIgnoreCase))
        {
            var pyCode = BuildBlenderRestoreCheckpointScript(checkpoint.SceneBackupPath);
            var openRes = await ExecuteBlenderCommandAsync(
                new { cmd = "exec", code = pyCode },
                settings,
                headlessContext,
                ct,
                timeoutMs: 60000).ConfigureAwait(false);
            if (!openRes.Ok)
            {
                return new SceneCheckpointResult(false, checkpoint, openRes.Output, $"Ошибка восстановления .blend чекпоинта: {openRes.Error}");
            }
            restoredSteps.Add($"Открыт .blend: {checkpoint.SceneBackupPath}");
        }
        else if (station == NodeType.DAZ
            && !string.IsNullOrWhiteSpace(checkpoint.SceneBackupPath)
            && File.Exists(checkpoint.SceneBackupPath)
            && string.Equals(Path.GetExtension(checkpoint.SceneBackupPath), ".duf", StringComparison.OrdinalIgnoreCase))
        {
            var dsaCode = BuildDazRestoreCheckpointScript(checkpoint.SceneBackupPath);
            var dazRes = await SendDazBridgePayloadAsync(
                new { action = "exec", code = dsaCode },
                settings,
                timeoutSeconds: 60,
                ct).ConfigureAwait(false);
            if (!dazRes.Ok)
            {
                return new SceneCheckpointResult(false, checkpoint, dazRes.Output, $"Ошибка восстановления .duf чекпоинта DAZ: {dazRes.Error}");
            }
            restoredSteps.Add($"Загружена .duf сцена DAZ: {checkpoint.SceneBackupPath}");
        }
        else if (station == NodeType.Max3ds
            && !string.IsNullOrWhiteSpace(checkpoint.SceneBackupPath)
            && File.Exists(checkpoint.SceneBackupPath)
            && string.Equals(Path.GetExtension(checkpoint.SceneBackupPath), ".max", StringComparison.OrdinalIgnoreCase))
        {
            var maxPy = BuildMaxRestoreCheckpointScript(checkpoint.SceneBackupPath);
            var maxRes = await SendTcpCommandAsync(
                settings.MaxLivePort,
                new { cmd = "exec", code = maxPy },
                ct,
                timeoutMs: 60000).ConfigureAwait(false);
            if (!maxRes.Ok)
            {
                return new SceneCheckpointResult(false, checkpoint, maxRes.Output, $"Ошибка восстановления .max чекпоинта 3ds Max: {maxRes.Error}");
            }
            restoredSteps.Add($"Загружена .max сцена: {checkpoint.SceneBackupPath}");
        }
        else if (station == NodeType.Unreal
            && !string.IsNullOrWhiteSpace(checkpoint.SceneBackupPath)
            && File.Exists(checkpoint.SceneBackupPath)
            && string.Equals(Path.GetExtension(checkpoint.SceneBackupPath), ".json", StringComparison.OrdinalIgnoreCase))
        {
            var ueStateRaw = await File.ReadAllTextAsync(checkpoint.SceneBackupPath, Encoding.UTF8, ct).ConfigureAwait(false);
            using var ueDoc = JsonDocument.Parse(ueStateRaw);
            var levelPath = ueDoc.RootElement.TryGetProperty("levelPackage", out var lpEl) ? lpEl.GetString() : null;
            if (!string.IsNullOrWhiteSpace(levelPath))
            {
                var uePy = BuildUnrealRestoreCheckpointScript(levelPath);
                var ueRes = await SendTcpCommandAsync(
                    settings.UnrealLivePort,
                    new { cmd = "exec", code = uePy },
                    ct,
                    timeoutMs: 60000).ConfigureAwait(false);
                if (!ueRes.Ok)
                {
                    return new SceneCheckpointResult(false, checkpoint, ueRes.Output, $"Ошибка восстановления уровня UE5: {ueRes.Error}");
                }
                restoredSteps.Add($"Восстановлен уровень UE5: {levelPath}");
            }
        }
        else if (station == NodeType.Unity
            && !string.IsNullOrWhiteSpace(checkpoint.SnapshotPath)
            && File.Exists(checkpoint.SnapshotPath))
        {
            // Unity строго без exec: структурированный импорт FBX
            var importPayload = new Dictionary<string, object?>
            {
                ["action"] = "import_fbx_humanoid",
                ["fbxPath"] = checkpoint.SnapshotPath
            };
            var unityRes = await ExecuteUnityStructuredActionAsync(importPayload, settings, ct, timeoutMs: 90000).ConfigureAwait(false);
            if (!unityRes.Ok)
            {
                return new SceneCheckpointResult(false, checkpoint, unityRes.Output, $"Ошибка восстановления Unity FBX снимка: {unityRes.Error}");
            }
            restoredSteps.Add($"Импортирован FBX снимок Unity (без exec): {checkpoint.SnapshotPath}");
        }

        if (!string.IsNullOrWhiteSpace(checkpoint.MaterialsSpecPath)
            && File.Exists(checkpoint.MaterialsSpecPath)
            && station != NodeType.ModKit
            && checkpoint.Strategy is not "OfflineManifestAndFileSnapshot" and not "ModKitDiskSnapshot")
        {
            var matRes = await ApplyMaterialsSpecToStationAsync(
                station,
                settings,
                checkpoint.MaterialsSpecPath,
                texturesDir: null,
                materialsDir: null,
                sourceStationOverride: station,
                targetWorkflowOverride: null,
                autoConvertMaps: false,
                ct: ct,
                headlessContext: headlessContext,
                fallbackToBlenderIfUnavailable: false).ConfigureAwait(false);
            if (matRes.Ok)
            {
                restoredSteps.Add("Применены материалы из materials_spec.json.");
            }
        }

        if (manifest is not null && !string.IsNullOrWhiteSpace(checkpoint.ManifestSnapshotPath) && File.Exists(checkpoint.ManifestSnapshotPath))
        {
            var restoredManifest = PipelineManifest.LoadFromFile(checkpoint.ManifestSnapshotPath);
            manifest.FbxFilePath = restoredManifest.FbxFilePath;
            manifest.TexturesDir = restoredManifest.TexturesDir;
            manifest.MaterialSlots = restoredManifest.MaterialSlots;
            manifest.MaterialSpecsPath = restoredManifest.MaterialSpecsPath;
            manifest.CreativeContext = restoredManifest.CreativeContext;
            manifest.Provenance = restoredManifest.Provenance;
            if (!string.IsNullOrWhiteSpace(checkpoint.SnapshotPath) && File.Exists(checkpoint.SnapshotPath))
            {
                var targetFbx = string.IsNullOrWhiteSpace(manifest.FbxFilePath)
                    ? checkpoint.SnapshotPath
                    : manifest.FbxFilePath;
                if (!string.Equals(Path.GetFullPath(checkpoint.SnapshotPath), Path.GetFullPath(targetFbx), StringComparison.OrdinalIgnoreCase))
                {
                    var fbxDir = Path.GetDirectoryName(targetFbx);
                    if (!string.IsNullOrWhiteSpace(fbxDir))
                    {
                        Directory.CreateDirectory(fbxDir);
                    }
                    File.Copy(checkpoint.SnapshotPath, targetFbx, overwrite: true);
                }
            }
            restoredSteps.Add("Восстановлен state manifest.json из backup.");
        }
        else if (restoredSteps.Count == 0
            && !string.IsNullOrWhiteSpace(checkpoint.SnapshotPath)
            && File.Exists(checkpoint.SnapshotPath))
        {
            restoredSteps.Add($"Подтверждён локальный FBX снимок: {checkpoint.SnapshotPath}");
        }

        if (restoredSteps.Count == 0)
        {
            return new SceneCheckpointResult(
                false,
                checkpoint,
                string.Empty,
                $"Чекпоинт {checkpoint.CheckpointId} не содержит существующих файлов для восстановления ({checkpoint.Strategy}).");
        }

        var dataJson = JsonSerializer.Serialize(new { checkpoint, restoredSteps }, JsonOptions);
        return new SceneCheckpointResult(
            true,
            checkpoint,
            $"Восстановлен чекпоинт {checkpoint.CheckpointId} ({station}): {string.Join(" ", restoredSteps)}",
            string.Empty,
            dataJson);
    }

    public static IReadOnlyList<SceneCheckpointRecord> ListSceneCheckpoints(string checkpointDir)
    {
        if (string.IsNullOrWhiteSpace(checkpointDir) || !Directory.Exists(checkpointDir))
        {
            return [];
        }

        var results = new List<SceneCheckpointRecord>();
        foreach (var file in Directory.EnumerateFiles(checkpointDir, "checkpoint.json", SearchOption.AllDirectories))
        {
            try
            {
                var raw = File.ReadAllText(file, Encoding.UTF8);
                var rec = JsonSerializer.Deserialize<SceneCheckpointRecord>(raw, JsonOptions);
                if (rec is not null && !string.IsNullOrWhiteSpace(rec.CheckpointId))
                {
                    results.Add(rec);
                }
            }
            catch
            {
                // Пропускаем поврежденные файлы чекпоинтов
            }
        }

        return results
            .OrderByDescending(r => r.CreatedAtUtc, StringComparer.Ordinal)
            .ToArray();
    }

    private static int CopyLocalSnapshotArtifacts(
        string cpFolder,
        PipelineManifest? manifest,
        BlenderHeadlessContext? headlessContext,
        SceneCheckpointRecord record,
        List<string> notes)
    {
        var copied = 0;

        var fbxCandidate = !string.IsNullOrWhiteSpace(manifest?.FbxFilePath) && File.Exists(manifest.FbxFilePath)
            ? manifest.FbxFilePath
            : (!string.IsNullOrWhiteSpace(headlessContext?.SeedFbxPath) && File.Exists(headlessContext.SeedFbxPath)
                ? headlessContext.SeedFbxPath
                : null);

        if (!string.IsNullOrWhiteSpace(fbxCandidate))
        {
            var destFbx = Path.Combine(cpFolder, "scene_snapshot.fbx");
            File.Copy(fbxCandidate, destFbx, overwrite: true);
            record.SnapshotPath = destFbx;
            copied++;
            notes.Add($"Скопирован локальный FBX снимок: {destFbx}");
        }

        if (!string.IsNullOrWhiteSpace(headlessContext?.SceneBlendPath) && File.Exists(headlessContext.SceneBlendPath))
        {
            var destBlend = Path.Combine(cpFolder, "scene_backup.blend");
            File.Copy(headlessContext.SceneBlendPath, destBlend, overwrite: true);
            record.SceneBackupPath = destBlend;
            copied++;
            notes.Add($"Скопирован локальный .blend снимок: {destBlend}");
        }

        if (!string.IsNullOrWhiteSpace(manifest?.MaterialSpecsPath) && File.Exists(manifest.MaterialSpecsPath))
        {
            var destSpec = Path.Combine(cpFolder, "materials_spec.json");
            File.Copy(manifest.MaterialSpecsPath, destSpec, overwrite: true);
            record.MaterialsSpecPath = destSpec;
            copied++;
            notes.Add($"Скопирован materials_spec.json: {destSpec}");
        }

        return copied;
    }

    private static string GetDefaultCheckpointDirectory(AppSettings settings, PipelineManifest? manifest)
    {
        if (!string.IsNullOrWhiteSpace(manifest?.FbxFilePath))
        {
            var parent = Path.GetDirectoryName(manifest.FbxFilePath);
            if (!string.IsNullOrWhiteSpace(parent))
            {
                return Path.Combine(parent, "checkpoints");
            }
        }

        if (!string.IsNullOrWhiteSpace(settings.WorkspaceRoot))
        {
            return Path.Combine(settings.WorkspaceRoot, "Checkpoints");
        }

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Universal3DHub",
            "Checkpoints");
    }

    private static string BuildBlenderSaveCheckpointScript(string blendPath)
    {
        var pathLit = JsonSerializer.Serialize(Path.GetFullPath(blendPath));
        return $@"import os, bpy
dst = {pathLit}
os.makedirs(os.path.dirname(dst), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=dst, copy=True)
print('SAVED_BLEND:' + dst)
";
    }

    private static string BuildBlenderRestoreCheckpointScript(string blendPath)
    {
        var pathLit = JsonSerializer.Serialize(Path.GetFullPath(blendPath));
        return $@"import os, bpy
src = {pathLit}
if not os.path.exists(src):
    raise FileNotFoundError(src)
bpy.ops.wm.open_mainfile(filepath=src)
print('RESTORED_BLEND:' + src)
";
    }

    private static string BuildDazSaveCheckpointScript(string dufPath)
    {
        var pathLit = JsonSerializer.Serialize(Path.GetFullPath(dufPath).Replace('\\', '/'));
        return $@"var sPath = {pathLit};
var oIo = App.getAssetIOMgr();
var oFilter = oIo ? oIo.findFilter('DzSceneAssetFilter') : null;
if (!oFilter) {{ throw new Error('DzSceneAssetFilter not found'); }}
var oOpts = new DzFileIOSettings();
oOpts.setBoolValue('CompressOutput', false);
var oErr = oIo.doSaveWithOptions(oFilter, oOpts, false, sPath);
if (oErr && oErr.valueOf && oErr.valueOf() !== 0) {{ throw new Error('DAZ save error: ' + String(oErr)); }}
print('SAVED_DUF:' + sPath);
";
    }

    private static string BuildDazRestoreCheckpointScript(string dufPath)
    {
        var pathLit = JsonSerializer.Serialize(Path.GetFullPath(dufPath).Replace('\\', '/'));
        return $@"var sPath = {pathLit};
var oContentMgr = App.getContentMgr();
var bOk = oContentMgr.openFile(sPath, false);
if (!bOk) {{ throw new Error('Не удалось открыть DUF чекпоинт: ' + sPath); }}
print('RESTORED_DUF:' + sPath);
";
    }

    private static string BuildMaxSaveCheckpointScript(string maxPath)
    {
        var pathLit = JsonSerializer.Serialize(Path.GetFullPath(maxPath));
        return $@"import os, pymxs
dst = {pathLit}
os.makedirs(os.path.dirname(dst), exist_ok=True)
ok = pymxs.runtime.saveMaxFile(dst, clearNeedSaveFlag=False, useNewFile=False)
if not ok:
    raise RuntimeError('saveMaxFile returned False for ' + dst)
print('SAVED_MAX:' + dst)
";
    }

    private static string BuildMaxRestoreCheckpointScript(string maxPath)
    {
        var pathLit = JsonSerializer.Serialize(Path.GetFullPath(maxPath));
        return $@"import os, pymxs
src = {pathLit}
if not os.path.exists(src):
    raise FileNotFoundError(src)
with pymxs.undo(True, 'Universal3DHub Restore Checkpoint'):
    ok = pymxs.runtime.loadMaxFile(src, quiet=True)
    if not ok:
        raise RuntimeError('loadMaxFile returned False for ' + src)
print('RESTORED_MAX:' + src)
";
    }

    private static string BuildUnrealSaveCheckpointScript(string stateJsonPath)
    {
        var pathLit = JsonSerializer.Serialize(Path.GetFullPath(stateJsonPath));
        return $@"import json, os, unreal
dst = {pathLit}
os.makedirs(os.path.dirname(dst), exist_ok=True)
unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
sub = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
world = sub.get_editor_world() if sub else None
pkg = world.get_outermost().get_name() if world else ''
with open(dst, 'w', encoding='utf-8') as fh:
    json.dump({{'levelPackage': pkg}}, fh, ensure_ascii=False, indent=2)
print('SAVED_UE5:' + pkg)
";
    }

    private static string BuildUnrealRestoreCheckpointScript(string levelPackage)
    {
        var pkgLit = JsonSerializer.Serialize(levelPackage);
        return $@"import unreal
pkg = {pkgLit}
sub = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if sub and pkg:
    sub.load_level(pkg)
print('RESTORED_UE5:' + pkg)
";
    }


    /// <summary>
    /// Сквозной двухфазный поток генерации 3D-объекта по фото/скриншоту:
    /// Фаза 1 (<paramref name="specPathToExecute"/> пуст) создаёт <c>i23d_spec.json</c> со статусом <c>awaiting_confirmation</c> без запуска воркера.
    /// Фаза 2 (после подтверждения) запускает <see cref="ImageTo3dService.ExecutePlanSpecAsync"/> и направляет статический ассет
    /// в цех доводки (Blender / 3ds Max / DAZ пропс) и, при необходимости, экспортирует FBX в движок (UE5 / Unity / ModKit).
    /// </summary>
    public async Task<ImageTo3dResult> GenerateObjectFromImageAsync(
        ImageTo3dRequest request,
        AppSettings settings,
        string? specPathToExecute = null,
        bool confirmApproved = false,
        PipelineManifest? manifest = null,
        NodeType? postImportStation = null,
        string? jobDir = null,
        Action<string>? log = null,
        bool dryRun = false,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(settings);

        var sink = log ?? (_ => { });
        var i23dService = new ImageTo3dService(_processRunner, _vramDispatcher);

        // Фаза 1: только планирование и сохранение спеки со статусом awaiting_confirmation
        if (string.IsNullOrWhiteSpace(specPathToExecute))
        {
            sink("Фаза 1: подготовка плана реконструкции i23d_spec.json...");
            return await i23dService.BuildPlanSpecAsync(request, settings, jobDir, sink, ct).ConfigureAwait(false);
        }

        // Фаза 2: подтверждение (если передано явно) и пакетная генерация
        if (confirmApproved && File.Exists(specPathToExecute))
        {
            ImageTo3dService.ApproveAndSaveSpec(specPathToExecute, request.UserNotes);
        }

        var execResult = await i23dService.ExecutePlanSpecAsync(
            specPathToExecute,
            settings,
            manifest,
            sink,
            dryRun,
            ct).ConfigureAwait(false);

        if (!execResult.Ok || dryRun || execResult.Spec is null)
        {
            return execResult;
        }

        var spec = execResult.Spec;
        var targetStation = postImportStation ?? spec.ExportTarget;
        var meshForStation = execResult.SelectedMeshPath;
        var warnings = new List<string>(execResult.Warnings);
        var outputFiles = new List<string>(execResult.OutputFiles);
        var summaryNotes = new List<string>();
        if (!string.IsNullOrWhiteSpace(execResult.Summary))
        {
            summaryNotes.Add(execResult.Summary);
        }

        var meshExt = string.IsNullOrWhiteSpace(meshForStation)
            ? string.Empty
            : Path.GetExtension(meshForStation).ToLowerInvariant();
        var needsBlenderPrep = targetStation is NodeType.Blender or NodeType.Unreal or NodeType.Unity or NodeType.ModKit
            || (targetStation is NodeType.Max3ds or NodeType.DAZ && meshExt is ".glb" or ".gltf");

        var bakedDiffusePath = string.Empty;
        if (needsBlenderPrep && !string.IsNullOrWhiteSpace(meshForStation) && File.Exists(meshForStation))
        {
            var blenderPayload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["action"] = "reconstruct_and_clean_mesh",
                ["specPath"] = execResult.SpecPath,
                ["reportPath"] = execResult.ReportPath,
                ["meshPath"] = meshForStation,
                ["assetName"] = spec.AssetName,
                ["mode"] = spec.Mode.ToString(),
                ["assetKind"] = spec.AssetKind.ToString(),
                ["outputDir"] = Path.GetDirectoryName(execResult.SpecPath) ?? string.Empty
            };

            sink("Постобработка в Blender: reconstruct_and_clean_mesh...");
            var blenderRes = await ExecuteBlenderStructuredActionAsync(
                blenderPayload,
                settings,
                ct,
                timeoutMs: Math.Clamp(spec.TimeoutSeconds, 60, 1800) * 1000).ConfigureAwait(false);

            if (!blenderRes.Ok)
            {
                warnings.Add($"Blender reconstruct_and_clean_mesh завершился с ошибкой: {blenderRes.Error}");
            }
            else
            {
                summaryNotes.Add($"Blender: {blenderRes.Output}");
                var extractedMesh = TryReadJsonStringField(blenderRes.DataJson, "selectedMeshPath");
                if (!string.IsNullOrWhiteSpace(extractedMesh) && File.Exists(extractedMesh))
                {
                    meshForStation = extractedMesh;
                    if (!outputFiles.Contains(extractedMesh, StringComparer.OrdinalIgnoreCase))
                    {
                        outputFiles.Add(extractedMesh);
                    }
                }
                bakedDiffusePath = TryReadJsonStringField(blenderRes.DataJson, "bakedDiffusePath") ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(bakedDiffusePath) && File.Exists(bakedDiffusePath)
                    && !outputFiles.Contains(bakedDiffusePath, StringComparer.OrdinalIgnoreCase))
                {
                    outputFiles.Add(bakedDiffusePath);
                }
            }
        }

        // Маршрутизация к целевой станции (авторы: Blender/Max/DAZ; движки: UE5/Unity/ModKit получают готовый FBX)
        if (targetStation == NodeType.Max3ds)
        {
            var maxPayload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["action"] = "import_reconstructed_asset",
                ["specPath"] = execResult.SpecPath,
                ["reportPath"] = execResult.ReportPath,
                ["meshPath"] = meshForStation,
                ["assetName"] = spec.AssetName,
                ["mode"] = spec.Mode.ToString(),
                ["assetKind"] = spec.AssetKind.ToString()
            };
            if (!string.IsNullOrWhiteSpace(bakedDiffusePath))
            {
                maxPayload["textures"] = new Dictionary<string, string> { ["diffuse"] = bakedDiffusePath };
            }

            sink("Импорт в 3ds Max: import_reconstructed_asset...");
            var maxRes = await ExecuteMaxStructuredActionAsync(maxPayload, settings, ct, timeoutMs: 180000).ConfigureAwait(false);
            if (maxRes.Ok)
            {
                summaryNotes.Add($"3ds Max: {maxRes.Output}");
            }
            else
            {
                warnings.Add($"3ds Max import_reconstructed_asset: {maxRes.Error}");
            }
        }
        else if (targetStation == NodeType.DAZ)
        {
            var dazPayload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["action"] = "import_static_prop",
                ["path"] = meshForStation,
                ["assetName"] = spec.AssetName,
                ["alignPivot"] = true,
                ["moveToOrigin"] = true
            };
            if (!string.IsNullOrWhiteSpace(bakedDiffusePath))
            {
                dazPayload["diffuseMap"] = bakedDiffusePath;
            }
            if (execResult.Report?.GeneratedTextures is { Count: > 0 } genTex)
            {
                if (string.IsNullOrWhiteSpace(bakedDiffusePath) && genTex.TryGetValue("diffuse", out var diffPath))
                {
                    dazPayload["diffuseMap"] = diffPath;
                }
                if (genTex.TryGetValue("normal", out var nrmPath))
                {
                    dazPayload["normalMap"] = nrmPath;
                }
                if (genTex.TryGetValue("roughness", out var rghPath))
                {
                    dazPayload["roughnessMap"] = rghPath;
                }
                if (genTex.TryGetValue("metallic", out var metPath))
                {
                    dazPayload["metallicMap"] = metPath;
                }
            }

            sink("Импорт статического пропса в DAZ Studio: import_static_prop...");
            var dazRes = await ExecuteDazStructuredActionAsync(dazPayload, settings, ct, timeoutSeconds: 120).ConfigureAwait(false);
            if (dazRes.Ok)
            {
                summaryNotes.Add($"DAZ (статический пропс): {dazRes.Output}");
            }
            else
            {
                warnings.Add($"DAZ import_static_prop: {dazRes.Error}");
            }
        }
        else if (targetStation is NodeType.Unreal or NodeType.Unity or NodeType.ModKit)
        {
            var outDir = Path.GetDirectoryName(execResult.SpecPath) ?? settings.StagingDir;
            var exportFbxPath = Path.Combine(outDir, $"{SanitizeToken(spec.AssetName)}_{targetStation}.fbx");
            sink($"Экспорт очищенного FBX из Blender под {targetStation}...");
            var exportRes = await ExportStationFbxAsync(
                NodeType.Blender,
                settings,
                exportFbxPath,
                target: null,
                selectedOnly: false,
                bakeAnim: false,
                ct: ct).ConfigureAwait(false);

            if (exportRes.Ok)
            {
                summaryNotes.Add($"Экспорт FBX для {targetStation}: {exportFbxPath}");
                if (!outputFiles.Contains(exportFbxPath, StringComparer.OrdinalIgnoreCase))
                {
                    outputFiles.Add(exportFbxPath);
                }
                meshForStation = exportFbxPath;
            }
            else
            {
                warnings.Add($"Экспорт FBX под {targetStation} не выполнен: {exportRes.Error}");
            }

            warnings.Add($"Движок {targetStation} является конечной точкой: правки геометрии выполняйте в Blender/3ds Max с повторным экспортом.");
        }

        return new ImageTo3dResult
        {
            Ok = execResult.Ok,
            Error = execResult.Error,
            SpecPath = execResult.SpecPath,
            ReportPath = execResult.ReportPath,
            Status = execResult.Status,
            Spec = execResult.Spec,
            Report = execResult.Report,
            SelectedMeshPath = meshForStation,
            SelectedSeed = execResult.SelectedSeed,
            BackendUsed = execResult.BackendUsed,
            OutputFiles = outputFiles,
            Provenance = execResult.Provenance,
            Summary = string.Join(Environment.NewLine, summaryNotes),
            Warnings = warnings
        };
    }

    private static string? TryReadJsonStringField(string? json, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(json) || string.IsNullOrWhiteSpace(propertyName))
        {
            return null;
        }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (string.Equals(prop.Name, propertyName, StringComparison.OrdinalIgnoreCase)
                    && prop.Value.ValueKind == JsonValueKind.String)
                {
                    return prop.Value.GetString();
                }
            }
        }
        catch
        {
            return null;
        }
        return null;
    }

    private static string? GetOptionalString(IReadOnlyDictionary<string, object?> dict, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (dict.TryGetValue(key, out var val) && val is not null)
            {
                var str = val.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(str))
                {
                    return str;
                }
            }
        }
        return null;
    }

    private static PbrWorkflow? ParseWorkflowToken(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }
        if (raw.Contains("spec", StringComparison.OrdinalIgnoreCase) || raw.Contains("gloss", StringComparison.OrdinalIgnoreCase))
        {
            return PbrWorkflow.SpecGloss;
        }
        if (raw.Contains("metal", StringComparison.OrdinalIgnoreCase) || raw.Contains("rough", StringComparison.OrdinalIgnoreCase))
        {
            return PbrWorkflow.MetalRough;
        }
        return null;
    }

    private static string SanitizeToken(string raw)
    {
        var cleaned = Regex.Replace(raw.Trim(), @"[^A-Za-z0-9_\-]+", "_");
        return string.IsNullOrWhiteSpace(cleaned) ? "ModKit_Asset" : cleaned;
    }

    [GeneratedRegex(@"^[A-Za-z0-9_]+$")]
    private static partial Regex ValidSlotRegex();
}
```

### `README.md` (167 строк)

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
- **Модульная база знаний (`Docs/`: 20 документов, 16 скиллов):** компактные скиллы подгружаются точечно по активной станции и ключевым словам в запросе пользователя (анимация, позы, морфы, моделирование, материалы + локальная генерация SD/Flux, свет, звук, пропорции и гибриды, UE5, Unity).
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
- **Автотесты и CI (`.github/workflows/ci.yml`):** проект **`Universal3DHub.Tests`** (xUnit, **200/200 зелёных тестов**) проверяет маппинг костей `G1–G9` × `InzoiBase`/`Ue5Mannequin`/`UnityHumanoid`, парсер JSON и `<think>`-блоков, загрузку всех 20 документов `Docs/` (16 скиллов), PBR-конвейер и генерацию SD/Flux, рецепты, одежду, материалы, гибридов и QA-валидацию.
- **Веб-инспектор (`WebVisualizer`):** интерактивная 2D-проекция скелетов и таблица маппинга с переключателем исходного профиля (`G1–G9`) и **целевого движка (`InzoiBase` / `Ue5Mannequin` / `UnityHumanoid`)**, а также экспортом чистого репозитория для GitHub в `.zip`.

---

## Структура репозитория

```text
Universal3DHub/
├── README.md                        # Описание проекта для GitHub и Nexus Mods
├── USER_GUIDE.md                    # Подробное пошаговое руководство по всем действиям
├── bone_mapping.json                # Мульти-движковый контракт v3.0.0 (G1–G9 <-> InzoiBase / UE5 / Unity)
├── bone_mapping_spec.md             # Математическая спецификация осей (Y-Up <-> Z-Up) и A-позы
├── Docs/                            # База знаний (4 справочника + 15 скиллов + скриншот)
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
│       └── creative_proportions_fantasy.md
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

При сборке рядом с `Universal3DHub.exe` автоматически копируются `bone_mapping.json`, `Scripts\` (11 файлов) и `Docs\` (20 документов / 16 скиллов). Для проверки веб-инспектора и синтаксиса скриптов в репозитории также настроен `.github/workflows/ci.yml`.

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