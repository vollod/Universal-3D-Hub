# Пакет задачи T-125

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123) & Image-to-3D (T-124..T-131)",
  "task": "T-125",
  "turn": "agent",
  "base": "341fd84",
  "round": 25,
  "bounces": 0,
  "updated": "2026-12-18T08:16:00-08:00",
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
      "status": "awaiting_windows_verify",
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
      "status": "pending",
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
  "comment": "T-124 verified PASS on Windows (276/276, 0 warnings, 0 errors; including CrossStationExtendedTests StagingDir fix). T-125 implemented in Scripts/i23d_worker.py, Scripts/comfyui_image_to_3d_workflow.json, Services/ImageTo3dService.cs, and AGENTS.md; awaiting Windows verify.ps1 before T-126."
}
```


## Задача

# T-125 — Фаза 3: CLI-воркер `i23d_worker.py`, ComfyUI workflow и оркестратор `ImageTo3dService.cs`

- **Цель:** Реализовать двухфазный конвейер генерации 3D-ассетов по фото/скриншоту:
  1. `BuildPlanSpecAsync` — сборка `i23d_spec.json` (`status = awaiting_confirmation`) с честным указанием источника каждого компонента (`i23d_worker` для `mesh`/`uv`, `blender_rigging` / `fit_clothing_layers` / `blender_cloth_sim` для `rig`, `generative_texture_service` для `texture`/`colors`).
  2. `ExecutePlanSpecAsync` — однократная выгрузка LLM/VLM из VRAM (`LocalAiService.UnloadVramWithReportAsync`), пакетный запуск `Scripts/i23d_worker.py --spec i23d_spec.json` по всем `seeds`, достройка companion PBR-карт (`GenerativeTextureService.SynthesizeCompanionPbrMaps`) и запись `ImageTo3dProvenance` / `AssetProvenance`.

## Что реализовано

1. **`Scripts/comfyui_image_to_3d_workflow.json`:** шаблон ComfyUI API workflow с подстановкой `__IMAGE__`, `__SEED__`, `__QUALITY__`, `__LOW_VRAM__`, `__CPU_OFFLOAD__`, `__OUTPUT_PREFIX__`.
2. **`Scripts/i23d_worker.py`:** stdlib-only CLI-воркер (`--spec`, `--report`, `--comfy-url`, `--gradio-url`, `--workflow`, `--timeout`, `--dry-run`). Проверяет `status == approved`, запрещает `cloud_api` без `allowCloudBackend`, не позволяет `rig` ссылаться на `i23d_worker`, гоняет все `seeds` пакетом за один запуск и пишет `i23d_report.json` + JSON-прогресс в stdout.
3. **`Universal3DHub/Universal3DHub/Services/ImageTo3dService.cs`:** методы `BuildPlanSpecAsync`, `ApproveAndSaveSpec`, `ExecutePlanSpecAsync`, `ResolveHonestRigSource`.
4. **`AGENTS.md`:** добавлено упоминание `ImageTo3dService.cs`, `i23d_worker.py` и `comfyui_image_to_3d_workflow.json`.

## Проверка

- `python -m py_compile Scripts/i23d_worker.py`
- `dotnet build "Universal3DHub/Universal3DHub.sln" -c Release -r win-x64`
- `dotnet test "Universal3DHub/Universal3DHub.sln" -c Release`
- `powershell -ExecutionPolicy Bypass -File tools\verify.ps1` (`STATUS: PASS`)



## Исходники


### `Scripts/i23d_worker.py` (580 строк)

```python
#!/usr/bin/env python3
"""CLI-воркер пакетной генерации 3D-ассетов по фото/скриншоту (Фаза 3, T-125).

Использование:
    python Scripts/i23d_worker.py --spec path/to/i23d_spec.json [--report path/to/i23d_report.json]
                                  [--comfy-url http://127.0.0.1:8188]
                                  [--gradio-url http://127.0.0.1:7861]
                                  [--workflow Scripts/comfyui_image_to_3d_workflow.json]
                                  [--timeout 1800] [--dry-run]

Принципы:
- Только stdlib Python 3 (без жёстких зависимостей от тяжёлых ML-пакетов в оркестраторе).
- Строго двухфазная дисциплина: отказывается запускать генерацию, если spec.status != "approved"
  (кроме режима --dry-run).
- Облачный бэкенд запрещён, если spec.allowCloudBackend != true.
- Пакетный прогон ВСЕХ seeds за один запуск воркера (без пинг-понга с LLM в VRAM).
- Эмитит JSON-строки heartbeat/progress в stdout и всегда записывает i23d_report.json.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import mimetypes
import os
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from datetime import datetime, timezone
from pathlib import Path
from typing import Any


def utc_now_iso() -> str:
    return datetime.now(timezone.utc).isoformat()


def emit_progress(phase: str, percent: float, message: str, seed: int | None = None) -> None:
    payload: dict[str, Any] = {
        "type": "progress",
        "phase": phase,
        "progress": round(max(0.0, min(100.0, percent)), 1),
        "message": message,
        "timestampUtc": utc_now_iso(),
    }
    if seed is not None:
        payload["seed"] = seed
    print(json.dumps(payload, ensure_ascii=False), flush=True)


def compute_sha256(path: Path) -> str:
    if not path.is_file():
        return ""
    h = hashlib.sha256()
    with path.open("rb") as fh:
        for chunk in iter(lambda: fh.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def write_json(path: Path, data: dict[str, Any]) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")


def http_get_json(url: str, timeout: float = 5.0) -> tuple[bool, Any, str]:
    req = urllib.request.Request(url, headers={"Accept": "application/json", "User-Agent": "Universal3DHub-i23d"})
    try:
        with urllib.request.urlopen(req, timeout=timeout) as resp:
            raw = resp.read().decode("utf-8", errors="replace")
            return True, json.loads(raw) if raw.strip() else {}, ""
    except urllib.error.HTTPError as exc:
        return False, None, f"HTTP {exc.code}: {exc.reason}"
    except Exception as exc:  # noqa: BLE001
        return False, None, str(exc)


def http_post_json(url: str, body: dict[str, Any], timeout: float = 30.0) -> tuple[bool, Any, str]:
    data = json.dumps(body).encode("utf-8")
    req = urllib.request.Request(
        url,
        data=data,
        method="POST",
        headers={"Content-Type": "application/json", "Accept": "application/json", "User-Agent": "Universal3DHub-i23d"},
    )
    try:
        with urllib.request.urlopen(req, timeout=timeout) as resp:
            raw = resp.read().decode("utf-8", errors="replace")
            return True, json.loads(raw) if raw.strip() else {}, ""
    except urllib.error.HTTPError as exc:
        detail = ""
        try:
            detail = exc.read().decode("utf-8", errors="replace")[:400]
        except Exception:  # noqa: BLE001
            pass
        return False, None, f"HTTP {exc.code}: {exc.reason} {detail}".strip()
    except Exception as exc:  # noqa: BLE001
        return False, None, str(exc)


def upload_image_comfyui(base_url: str, image_path: Path, timeout: float = 30.0) -> tuple[bool, str, str]:
    boundary = f"----U3DHBoundary{int(time.time() * 1000)}"
    mime_type = mimetypes.guess_type(str(image_path))[0] or "image/png"
    file_bytes = image_path.read_bytes()

    parts = [
        f"--{boundary}\r\n".encode("utf-8"),
        f'Content-Disposition: form-data; name="image"; filename="{image_path.name}"\r\n'.encode("utf-8"),
        f"Content-Type: {mime_type}\r\n\r\n".encode("utf-8"),
        file_bytes,
        b"\r\n",
        f"--{boundary}\r\n".encode("utf-8"),
        b'Content-Disposition: form-data; name="overwrite"\r\n\r\ntrue\r\n',
        f"--{boundary}--\r\n".encode("utf-8"),
    ]
    payload = b"".join(parts)
    url = base_url.rstrip("/") + "/upload/image"
    req = urllib.request.Request(
        url,
        data=payload,
        method="POST",
        headers={"Content-Type": f"multipart/form-data; boundary={boundary}", "User-Agent": "Universal3DHub-i23d"},
    )
    try:
        with urllib.request.urlopen(req, timeout=timeout) as resp:
            data = json.loads(resp.read().decode("utf-8", errors="replace"))
            name = data.get("name") or image_path.name
            subfolder = data.get("subfolder") or ""
            return True, f"{subfolder}/{name}".lstrip("/"), ""
    except Exception as exc:  # noqa: BLE001
        return False, "", str(exc)


def substitute_workflow_tokens(obj: Any, tokens: dict[str, Any]) -> Any:
    if isinstance(obj, dict):
        return {k: substitute_workflow_tokens(v, tokens) for k, v in obj.items() if k != "_meta"}
    if isinstance(obj, list):
        return [substitute_workflow_tokens(v, tokens) for v in obj]
    if isinstance(obj, str) and obj in tokens:
        return tokens[obj]
    return obj


def download_comfy_file(base_url: str, filename: str, subfolder: str, file_type: str, target_path: Path, timeout: float = 60.0) -> bool:
    query = urllib.parse.urlencode({"filename": filename, "subfolder": subfolder, "type": file_type})
    url = f"{base_url.rstrip('/')}/view?{query}"
    try:
        with urllib.request.urlopen(url, timeout=timeout) as resp:
            target_path.parent.mkdir(parents=True, exist_ok=True)
            target_path.write_bytes(resp.read())
            return True
    except Exception:  # noqa: BLE001
        return False


def resolve_effective_seeds(spec: dict[str, Any]) -> list[int]:
    for comp in spec.get("components") or []:
        if str(comp.get("part", "")).lower() == "mesh" and comp.get("enabled", True):
            comp_seeds = comp.get("seeds") or []
            if comp_seeds:
                return [int(s) for s in comp_seeds]
    raw = spec.get("seeds") or []
    if raw:
        return [int(s) for s in raw]
    return [101, 202, 303] if str(spec.get("quality", "draft")).lower() == "best" else [101]


def resolve_rig_source(spec: dict[str, Any]) -> str:
    for comp in spec.get("components") or []:
        if str(comp.get("part", "")).lower() == "rig":
            if not comp.get("enabled", False):
                return "not_required"
            return str(comp.get("source") or "blender_rigging")
    return "not_required"


def build_provenance(
    spec: dict[str, Any],
    backend_kind: str,
    model_name: str,
    model_license: str,
    selected_seed: int,
    ref_sha256: str,
    notes: str = "",
) -> dict[str, Any]:
    ref = spec.get("reference") or {}
    return {
        "backendModel": model_name,
        "backendKind": backend_kind,
        "license": model_license,
        "seed": int(selected_seed),
        "referenceImagePath": str(ref.get("imagePath") or ""),
        "referenceSha256": ref_sha256,
        "generatedAtUtc": utc_now_iso(),
        "quality": str(spec.get("quality") or "draft").lower(),
        "mode": str(spec.get("mode") or "FullMeshAndPbr"),
        "assetKind": str(spec.get("assetKind") or "StaticProp"),
        "exportTarget": str(spec.get("exportTarget") or "Blender"),
        "isStaticPropOutput": True,
        "rigSource": resolve_rig_source(spec),
        "notes": notes,
    }


def make_base_report(spec: dict[str, Any]) -> dict[str, Any]:
    return {
        "schemaVersion": 1,
        "specId": str(spec.get("specId") or ""),
        "jobId": str(spec.get("jobId") or ""),
        "ok": False,
        "error": "",
        "backendUsed": "",
        "modelName": "",
        "modelLicense": "",
        "quality": str(spec.get("quality") or "draft").lower(),
        "selectedSeed": None,
        "selectedMeshPath": "",
        "candidates": [],
        "generatedTextures": {},
        "warnings": [],
        "totalElapsedSeconds": 0.0,
        "completedAtUtc": utc_now_iso(),
        "provenance": None,
    }


def validate_spec_for_execution(spec: dict[str, Any], dry_run: bool) -> list[str]:
    errs: list[str] = []
    status = str(spec.get("status") or "").lower()
    if not dry_run and status != "approved":
        errs.append(
            f"Спека имеет статус '{status}', ожидается 'approved'. Подтвердите план перед запуском воркера."
        )
    backend = str(spec.get("backend") or "auto").lower()
    if backend == "cloud_api" and not bool(spec.get("allowCloudBackend", False)):
        errs.append("Облачный бэкенд запрещён без явного разрешения (allowCloudBackend = true).")

    for comp in spec.get("components") or []:
        if str(comp.get("part", "")).lower() == "rig" and comp.get("enabled", False):
            src = str(comp.get("source") or "").strip().lower()
            if src == "i23d_worker":
                errs.append(
                    "Воркер image-to-3D не создаёт риг напрямую: укажите честный источник для rig (blender_rigging / fit_clothing_layers)."
                )
    return errs


def run_comfyui_batch(
    spec: dict[str, Any],
    base_url: str,
    workflow_path: Path,
    output_dir: Path,
    seeds: list[int],
    ref_path: Path,
    deadline: float,
) -> tuple[bool, list[dict[str, Any]], dict[str, str], list[str], str]:
    warnings: list[str] = []
    if not workflow_path.is_file():
        return False, [], {}, warnings, f"Не найден workflow ComfyUI: {workflow_path}"

    raw_workflow = json.loads(workflow_path.read_text(encoding="utf-8"))
    ok_up, uploaded_name, err_up = upload_image_comfyui(base_url, ref_path)
    if not ok_up:
        return False, [], {}, warnings, f"Не удалось загрузить референс в ComfyUI: {err_up}"

    asset_slug = "".join(ch if ch.isalnum() or ch in ("_", "-") else "_" for ch in str(spec.get("assetName") or "Asset"))
    quality = str(spec.get("quality") or "draft").lower()
    low_vram = bool(spec.get("lowVramMode", True))
    cpu_offload = bool(spec.get("cpuOffload", True))

    candidates: list[dict[str, Any]] = []
    generated_textures: dict[str, str] = {}

    for idx, seed in enumerate(seeds):
        remaining = deadline - time.monotonic()
        if remaining <= 0:
            warnings.append(f"Таймаут достигнут перед seed={seed}.")
            break

        seed_start = time.monotonic()
        pct = 10.0 + (idx / max(1, len(seeds))) * 80.0
        emit_progress("comfyui_seed", pct, f"ComfyUI генерация seed={seed} ({idx + 1}/{len(seeds)})", seed=seed)

        prompt_graph = substitute_workflow_tokens(
            raw_workflow,
            {
                "__IMAGE__": uploaded_name,
                "__SEED__": int(seed),
                "__QUALITY__": quality,
                "__LOW_VRAM__": low_vram,
                "__CPU_OFFLOAD__": cpu_offload,
                "__OUTPUT_PREFIX__": f"{asset_slug}_s{seed}",
            },
        )
        ok_p, p_resp, err_p = http_post_json(f"{base_url.rstrip('/')}/prompt", {"prompt": prompt_graph})
        if not ok_p or not isinstance(p_resp, dict) or "prompt_id" not in p_resp:
            warnings.append(f"ComfyUI /prompt ошибка для seed={seed}: {err_p or p_resp}")
            continue

        prompt_id = str(p_resp["prompt_id"])
        hist_outputs: dict[str, Any] | None = None
        while time.monotonic() < deadline:
            ok_h, h_resp, _ = http_get_json(f"{base_url.rstrip('/')}/history/{prompt_id}", timeout=10.0)
            if ok_h and isinstance(h_resp, dict) and prompt_id in h_resp:
                entry = h_resp[prompt_id] or {}
                hist_outputs = entry.get("outputs") or {}
                break
            emit_progress("comfyui_wait", pct + 2.0, f"Ожидание ComfyUI prompt_id={prompt_id}", seed=seed)
            time.sleep(2.0)

        if hist_outputs is None:
            warnings.append(f"Таймаут ожидания ComfyUI для seed={seed} (prompt_id={prompt_id}).")
            continue

        seed_dir = output_dir / f"seed_{seed}"
        seed_dir.mkdir(parents=True, exist_ok=True)
        mesh_path = ""
        previews: list[str] = []

        for _node_id, node_out in hist_outputs.items():
            if not isinstance(node_out, dict):
                continue
            for item in node_out.get("meshes") or node_out.get("files") or []:
                fname = str(item.get("filename") or "")
                if not fname:
                    continue
                target = seed_dir / fname
                if download_comfy_file(base_url, fname, str(item.get("subfolder") or ""), str(item.get("type") or "output"), target):
                    if not mesh_path and target.suffix.lower() in (".glb", ".obj", ".fbx", ".gltf"):
                        mesh_path = str(target)
            for item in node_out.get("images") or []:
                fname = str(item.get("filename") or "")
                if not fname:
                    continue
                target = seed_dir / fname
                if download_comfy_file(base_url, fname, str(item.get("subfolder") or ""), str(item.get("type") or "output"), target):
                    previews.append(str(target))
                    lower = fname.lower()
                    if ("_d." in lower or "albedo" in lower or "diffuse" in lower) and "D" not in generated_textures:
                        generated_textures["D"] = str(target)

        candidates.append(
            {
                "seed": int(seed),
                "meshPath": mesh_path,
                "previewImages": previews,
                "triangleCount": 0,
                "vertexCount": 0,
                "hasVertexColors": str(spec.get("mode", "")).lower() == "meshwithvertexcolor",
                "hasUv": bool(mesh_path),
                "qaScore": round(1.0 if mesh_path else 0.0, 3),
                "elapsedSeconds": round(time.monotonic() - seed_start, 2),
                "notes": f"prompt_id={prompt_id}" if mesh_path else "Меш не найден в ответах ComfyUI.",
            }
        )

    ok_any = any(c.get("meshPath") for c in candidates)
    err_msg = "" if ok_any else "ComfyUI не вернул ни одного готового 3D-файла (.glb/.obj/.fbx)."
    return ok_any, candidates, generated_textures, warnings, err_msg


def run_gradio_batch(
    spec: dict[str, Any],
    base_url: str,
    seeds: list[int],
    deadline: float,
) -> tuple[bool, list[dict[str, Any]], dict[str, str], list[str], str]:
    warnings: list[str] = []
    ok_cfg, cfg_data, err_cfg = http_get_json(f"{base_url.rstrip('/')}/config", timeout=5.0)
    if not ok_cfg:
        return False, [], {}, warnings, f"Gradio/Pinokio недоступен ({base_url}): {err_cfg}"

    api_hint = ""
    if isinstance(cfg_data, dict):
        api_hint = str(cfg_data.get("title") or cfg_data.get("version") or "gradio")

    # Проверяем наличие endpoints, не выдумывая несовместимую схему запроса.
    warnings.append(
        f"Обнаружен локальный Gradio/Pinokio ({api_hint}), но адаптер конкретного API-метода "
        f"требует настройки под выбранный workflow (seeds={seeds}, remaining={int(max(0, deadline - time.monotonic()))}s)."
    )
    return False, [], {}, warnings, "Gradio/Pinokio обнаружен, настройте ComfyUI workflow или конкретный endpoint Gradio."


def run_dry_run_batch(
    spec: dict[str, Any],
    output_dir: Path,
    seeds: list[int],
) -> tuple[list[dict[str, Any]], dict[str, str]]:
    output_dir.mkdir(parents=True, exist_ok=True)
    candidates: list[dict[str, Any]] = []
    for idx, seed in enumerate(seeds):
        emit_progress("dry_run_seed", 20.0 + (idx / max(1, len(seeds))) * 70.0, f"Dry-run симуляция seed={seed}", seed=seed)
        mesh_stub = output_dir / f"dry_run_seed_{seed}.json"
        write_json(
            mesh_stub,
            {
                "dryRun": True,
                "seed": int(seed),
                "assetName": spec.get("assetName"),
                "lowVramMode": bool(spec.get("lowVramMode", True)),
                "cpuOffload": bool(spec.get("cpuOffload", True)),
                "note": "Тестовый маркер без вызова GPU.",
            },
        )
        candidates.append(
            {
                "seed": int(seed),
                "meshPath": str(mesh_stub),
                "previewImages": [],
                "triangleCount": 0,
                "vertexCount": 0,
                "hasVertexColors": str(spec.get("mode", "")).lower() == "meshwithvertexcolor",
                "hasUv": True,
                "qaScore": round(0.8 + (idx * 0.01), 3),
                "elapsedSeconds": 0.01,
                "notes": "dry-run (GPU не вызывался)",
            }
        )
    return candidates, {}


def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if hasattr(sys.stderr, "reconfigure"):
        sys.stderr.reconfigure(encoding="utf-8", errors="replace")

    parser = argparse.ArgumentParser(description="Universal 3D Hub — локальный воркер image-to-3D")
    parser.add_argument("--spec", required=True, help="Путь к i23d_spec.json")
    parser.add_argument("--report", default="", help="Путь к выходному i23d_report.json")
    parser.add_argument("--comfy-url", default="http://127.0.0.1:8188", help="URL локального ComfyUI")
    parser.add_argument("--gradio-url", default="http://127.0.0.1:7861", help="URL локального Gradio/Pinokio")
    parser.add_argument(
        "--workflow",
        default=str(Path(__file__).resolve().parent / "comfyui_image_to_3d_workflow.json"),
        help="Путь к шаблону workflow ComfyUI",
    )
    parser.add_argument("--timeout", type=int, default=0, help="Таймаут в секундах (по умолчанию из спеки, макс 1800)")
    parser.add_argument("--dry-run", action="store_true", help="Тестовый прогон без обращения к GPU-серверу")
    args = parser.parse_args()

    started = time.monotonic()
    spec_path = Path(args.spec).resolve()
    if not spec_path.is_file():
        print(f"Спека не найдена: {spec_path}", file=sys.stderr)
        return 2

    spec = json.loads(spec_path.read_text(encoding="utf-8"))
    report_path = Path(args.report).resolve() if args.report else spec_path.parent / "i23d_report.json"
    output_dir = spec_path.parent / "candidates"
    report = make_base_report(spec)

    validation_errors = validate_spec_for_execution(spec, args.dry_run)
    if validation_errors:
        report["error"] = " | ".join(validation_errors)
        report["completedAtUtc"] = utc_now_iso()
        write_json(report_path, report)
        emit_progress("error", 0.0, report["error"])
        return 2

    ref_info = spec.get("reference") or {}
    ref_path = Path(str(ref_info.get("imagePath") or ""))
    ref_sha = str(ref_info.get("sha256") or "") or compute_sha256(ref_path)
    seeds = resolve_effective_seeds(spec)
    timeout_s = args.timeout if args.timeout > 0 else int(spec.get("timeoutSeconds") or 1800)
    timeout_s = max(60, min(1800, timeout_s))
    deadline = started + timeout_s

    emit_progress(
        "start",
        5.0,
        f"Старт пакетной генерации: seeds={seeds}, low_vram={spec.get('lowVramMode', True)}, cpu_offload={spec.get('cpuOffload', True)}",
    )

    if args.dry_run:
        candidates, textures = run_dry_run_batch(spec, output_dir, seeds)
        best = max(candidates, key=lambda c: float(c.get("qaScore") or 0.0)) if candidates else None
        report["ok"] = bool(candidates)
        report["backendUsed"] = "dry_run"
        report["modelName"] = "dry_run_validator"
        report["modelLicense"] = "MIT"
        report["candidates"] = candidates
        report["generatedTextures"] = textures
        report["selectedSeed"] = best["seed"] if best else None
        report["selectedMeshPath"] = best["meshPath"] if best else ""
        report["totalElapsedSeconds"] = round(time.monotonic() - started, 2)
        report["completedAtUtc"] = utc_now_iso()
        if best:
            report["provenance"] = build_provenance(
                spec,
                backend_kind="dry_run",
                model_name="dry_run_validator",
                model_license="MIT",
                selected_seed=int(best["seed"]),
                ref_sha256=ref_sha,
                notes="Dry-run проверка схемы без GPU.",
            )
        write_json(report_path, report)
        emit_progress("done", 100.0, f"Dry-run завершён: {len(candidates)} кандидатов.")
        return 0

    if not ref_path.is_file():
        report["error"] = f"Референсное изображение не найдено: {ref_path}"
        report["totalElapsedSeconds"] = round(time.monotonic() - started, 2)
        report["completedAtUtc"] = utc_now_iso()
        write_json(report_path, report)
        emit_progress("error", 0.0, report["error"])
        return 2

    requested_backend = str(spec.get("backend") or "auto").lower()
    errors: list[str] = []
    ok = False
    candidates: list[dict[str, Any]] = []
    textures: dict[str, str] = {}
    warnings: list[str] = []
    backend_used = ""

    if requested_backend in ("auto", "comfyui"):
        ok_sys, _sys_info, err_sys = http_get_json(f"{args.comfy_url.rstrip('/')}/system_stats", timeout=4.0)
        if ok_sys:
            ok, candidates, textures, warnings, err_msg = run_comfyui_batch(
                spec, args.comfy_url, Path(args.workflow), output_dir, seeds, ref_path, deadline
            )
            backend_used = "comfyui"
            if err_msg:
                errors.append(err_msg)
        else:
            errors.append(f"ComfyUI ({args.comfy_url}) недоступен: {err_sys}")

    if not ok and requested_backend in ("auto", "gradio_pinokio"):
        ok_g, cand_g, tex_g, warn_g, err_g = run_gradio_batch(spec, args.gradio_url, seeds, deadline)
        warnings.extend(warn_g)
        if ok_g:
            ok = True
            candidates = cand_g
            textures = tex_g
            backend_used = "gradio_pinokio"
        elif err_g:
            errors.append(err_g)

    report["ok"] = ok
    report["backendUsed"] = backend_used or requested_backend
    report["modelName"] = "local_comfyui_i23d" if backend_used == "comfyui" else backend_used
    report["modelLicense"] = "verify-local-model-license"
    report["candidates"] = candidates
    report["generatedTextures"] = textures
    report["warnings"] = warnings
    report["totalElapsedSeconds"] = round(time.monotonic() - started, 2)
    report["completedAtUtc"] = utc_now_iso()

    if ok and candidates:
        valid_candidates = [c for c in candidates if c.get("meshPath")]
        best = max(valid_candidates or candidates, key=lambda c: float(c.get("qaScore") or 0.0))
        report["selectedSeed"] = best["seed"]
        report["selectedMeshPath"] = best["meshPath"]
        report["provenance"] = build_provenance(
            spec,
            backend_kind=backend_used,
            model_name=report["modelName"],
            model_license=report["modelLicense"],
            selected_seed=int(best["seed"]),
            ref_sha256=ref_sha,
            notes="Статический меш без рига; кости/одежда добавляются отдельным шагом.",
        )
        write_json(report_path, report)
        emit_progress("done", 100.0, f"Готово: выбран seed={best['seed']}, кандидатов={len(candidates)}", seed=int(best["seed"]))
        return 0

    report["error"] = " | ".join(errors) if errors else "Не удалось получить ответ от локального image-to-3D бэкенда."
    write_json(report_path, report)
    emit_progress("error", 0.0, report["error"])
    return 2


if __name__ == "__main__":
    raise SystemExit(main())
```

### `Scripts/comfyui_image_to_3d_workflow.json` (56 строк)

```json
{
  "_meta": {
    "description": "Шаблон локального workflow ComfyUI для пакетной генерации image-to-3D (Scripts/i23d_worker.py).",
    "schemaVersion": 1,
    "notes": "Замените имена моделей/нод под установленный локальный пакет (TripoSR / Hunyuan3D / SF3D) в настройках ComfyUI. Поля __IMAGE__, __SEED__, __QUALITY__, __LOW_VRAM__, __CPU_OFFLOAD__, __OUTPUT_PREFIX__ подставляются воркером i23d_worker.py."
  },
  "1": {
    "class_type": "LoadImage",
    "inputs": {
      "image": "__IMAGE__",
      "upload": "image"
    },
    "_meta": {
      "title": "Load Reference Image"
    }
  },
  "2": {
    "class_type": "I23DPreprocessImage",
    "inputs": {
      "image": ["1", 0],
      "remove_background": true,
      "foreground_ratio": 0.85
    },
    "_meta": {
      "title": "Preprocess & Remove Background"
    }
  },
  "3": {
    "class_type": "I23DGenerateMesh",
    "inputs": {
      "image": ["2", 0],
      "seed": "__SEED__",
      "quality": "__QUALITY__",
      "low_vram": "__LOW_VRAM__",
      "cpu_offload": "__CPU_OFFLOAD__",
      "texture_resolution": 1024,
      "bake_vertex_colors": true
    },
    "_meta": {
      "title": "Generate 3D Mesh (Local Image-to-3D)"
    }
  },
  "4": {
    "class_type": "I23DSaveMeshAndPreviews",
    "inputs": {
      "mesh": ["3", 0],
      "filename_prefix": "__OUTPUT_PREFIX__",
      "export_format": "glb",
      "render_qa_views": true,
      "view_count": 4
    },
    "_meta": {
      "title": "Save GLB & Preview Views"
    }
  }
}
```

### `Universal3DHub/Universal3DHub/Services/ImageTo3dService.cs` (795 строк)

```csharp
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

/// <summary>
/// Двухфазный оркестратор генерации 3D-ассетов по фото/скриншоту (Фаза 3, T-125):
/// 1) <see cref="BuildPlanSpecAsync"/> — сборка и сохранение <c>i23d_spec.json</c> (status = awaiting_confirmation)
///    с честным указанием исполнителя каждой части (i23d_worker / blender_rigging / fit_clothing_layers / generative_texture_service).
/// 2) <see cref="ExecutePlanSpecAsync"/> — однократная выгрузка LLM из VRAM, пакетный запуск
///    <c>Scripts/i23d_worker.py</c> по всем seeds, достройка PBR-карт и запись provenance.
/// </summary>
public sealed class ImageTo3dService
{
    private readonly IProcessRunner _processRunner;
    private readonly LocalAiService? _localAiService;

    public ImageTo3dService(IProcessRunner processRunner, LocalAiService? localAiService = null)
    {
        ArgumentNullException.ThrowIfNull(processRunner);
        _processRunner = processRunner;
        _localAiService = localAiService;
    }

    public Task<ImageTo3dResult> BuildPlanSpecAsync(
        ImageTo3dRequest request,
        AppSettings settings,
        string? jobDir = null,
        Action<string>? log = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(settings);
        ct.ThrowIfCancellationRequested();

        var sink = log ?? (_ => { });
        var effectiveAssetName = SanitizeAssetName(request.AssetName);
        var jobId = $"Job_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{effectiveAssetName}";
        var specId = $"i23d_{DateTime.UtcNow:yyyyMMdd_HHmmssfff}";

        var targetDir = !string.IsNullOrWhiteSpace(request.OutputDir)
            ? request.OutputDir.Trim()
            : !string.IsNullOrWhiteSpace(jobDir)
                ? Path.Combine(jobDir.Trim(), "ImageTo3D")
                : Path.Combine(settings.StagingDir, jobId, "ImageTo3D");

        Directory.CreateDirectory(targetDir);

        var refPath = request.ReferenceImagePath?.Trim() ?? string.Empty;
        var (refWidth, refHeight) = TryReadImageDimensions(refPath);
        var refSha = ComputeSha256(refPath);

        var seedList = ResolveSeedBatch(request, settings);
        var effectiveQuality = request.Quality;
        var effectiveBackend = request.BackendOverride ?? ParseBackendKind(settings.I23dBackend);
        var effectiveTimeout = AppSettings.NormalizeI23dTimeoutSeconds(
            request.TimeoutSeconds > 0 ? request.TimeoutSeconds : settings.I23dTimeoutSeconds);

        var analysisWarnings = new List<string>();
        if (string.IsNullOrWhiteSpace(refPath) || !File.Exists(refPath))
        {
            analysisWarnings.Add($"Файл референса не найден на диске: {refPath}");
        }
        if (request.AssetKind is ImageTo3dAssetKind.HumanoidCharacter or ImageTo3dAssetKind.QuadrupedAnimal)
        {
            analysisWarnings.Add("Генератор выдаёт статический меш без рига; кости и веса навешиваются отдельным шагом в Blender.");
        }
        if (request.ExportTarget == NodeType.DAZ)
        {
            analysisWarnings.Add("В DAZ Studio результат импортируется как статический пропс (+Y up, см, пивот в (0,0,0)), не как Genesis-фигура.");
        }
        if (request.ExportTarget is NodeType.Unity or NodeType.Unreal or NodeType.ModKit)
        {
            analysisWarnings.Add($"Станция {request.ExportTarget} — конечная точка: правки меша/UV выполняются в Blender/Max перед экспортом.");
        }

        var spec = new I23dSpec
        {
            SchemaVersion = I23dSpec.CurrentSchemaVersion,
            SpecId = specId,
            JobId = jobId,
            AssetName = effectiveAssetName,
            Task = string.IsNullOrWhiteSpace(request.Task)
                ? $"Реконструкция 3D-ассета '{effectiveAssetName}' по изображению."
                : request.Task.Trim(),
            Mode = request.Mode,
            AssetKind = request.AssetKind,
            Reference = new I23dReferenceInfo
            {
                ImagePath = refPath,
                SourceKind = string.IsNullOrWhiteSpace(request.ReferenceSourceKind) ? "file" : request.ReferenceSourceKind.Trim(),
                Width = refWidth,
                Height = refHeight,
                Sha256 = refSha,
                CapturedAtUtc = DateTime.UtcNow.ToString("O")
            },
            Analysis = new I23dAnalysisInfo
            {
                Summary = $"Подготовлен план генерации ({request.Mode}) для типа {request.AssetKind} с пакетом из {seedList.Count} seed.",
                DetectedAssetKind = request.AssetKind,
                HasMultipleViews = false,
                HasCleanBackground = false,
                EstimatedPolyBudget = request.AssetKind == ImageTo3dAssetKind.StaticProp ? 12000 : 25000,
                RecommendedMode = request.Mode,
                Warnings = analysisWarnings
            },
            Components = BuildComponentList(request, seedList, effectiveQuality),
            Seeds = seedList,
            Quality = effectiveQuality,
            Qa = new I23dQaSettings
            {
                CaptureViews = true,
                ViewCount = 4,
                MinUvNonOverlapPercent = 95.0,
                MaxRefinementIterations = 3,
                RequireWatertightCheck = request.AssetKind == ImageTo3dAssetKind.StaticProp,
                CompareSeedPreviews = seedList.Count > 1 || effectiveQuality == I23dQualityLevel.Best
            },
            ExportTarget = request.DirectImportTo3dsMax ? NodeType.Max3ds : request.ExportTarget,
            DirectImportTo3dsMax = request.DirectImportTo3dsMax,
            Backend = effectiveBackend,
            LowVramMode = request.LowVramMode && settings.I23dLowVramMode,
            CpuOffload = request.CpuOffload && settings.I23dCpuOffload,
            AllowCloudBackend = settings.EnableCloudI23d,
            TimeoutSeconds = effectiveTimeout,
            Status = I23dSpecStatus.AwaitingConfirmation,
            CreatedAtUtc = DateTime.UtcNow.ToString("O"),
            UpdatedAtUtc = DateTime.UtcNow.ToString("O"),
            UserNotes = request.UserNotes?.Trim() ?? string.Empty
        };

        if (!spec.Validate(out var validationErrors))
        {
            var errMsg = string.Join(" ", validationErrors);
            sink($"[i23d] Ошибка валидации спеки: {errMsg}");
            return Task.FromResult(new ImageTo3dResult
            {
                Ok = false,
                Error = errMsg,
                Status = I23dSpecStatus.Failed,
                Spec = spec,
                Warnings = validationErrors
            });
        }

        var specPath = Path.Combine(targetDir, I23dSpec.DefaultFileName);
        spec.SaveToFile(specPath);

        var summary = spec.BuildHumanReadableSummary();
        sink($"[i23d] Спека сохранена (ожидает подтверждения): {specPath}");

        return Task.FromResult(new ImageTo3dResult
        {
            Ok = true,
            SpecPath = specPath,
            Status = spec.Status,
            Spec = spec,
            OutputFiles = [specPath],
            Summary = summary,
            Warnings = analysisWarnings
        });
    }

    public static I23dSpec ApproveAndSaveSpec(
        string specPath,
        string? userNotes = null,
        IReadOnlyDictionary<I23dComponentPart, bool>? componentOverrides = null,
        IReadOnlyList<long>? seedsOverride = null)
    {
        var spec = I23dSpec.LoadFromFile(specPath);
        if (componentOverrides is not null)
        {
            foreach (var kv in componentOverrides)
            {
                spec.SetComponentEnabled(kv.Key, kv.Value);
            }
        }
        if (seedsOverride is { Count: > 0 })
        {
            spec.Seeds = [.. seedsOverride];
            var meshComp = spec.GetComponent(I23dComponentPart.Mesh);
            if (meshComp is not null)
            {
                meshComp.Seeds = [.. seedsOverride];
            }
        }
        spec.MarkApproved(userNotes);
        spec.SaveToFile(specPath);
        return spec;
    }

    public async Task<ImageTo3dResult> ExecutePlanSpecAsync(
        string specPath,
        AppSettings settings,
        PipelineManifest? manifest = null,
        Action<string>? log = null,
        bool dryRun = false,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(specPath);
        ArgumentNullException.ThrowIfNull(settings);

        var sink = log ?? (_ => { });
        if (!File.Exists(specPath))
        {
            return new ImageTo3dResult
            {
                Ok = false,
                Error = $"Файл спеки i23d_spec.json не найден: {specPath}",
                SpecPath = specPath,
                Status = I23dSpecStatus.Failed
            };
        }

        I23dSpec spec;
        try
        {
            spec = I23dSpec.LoadFromFile(specPath);
        }
        catch (Exception ex)
        {
            return new ImageTo3dResult
            {
                Ok = false,
                Error = $"Ошибка чтения i23d_spec.json: {ex.Message}",
                SpecPath = specPath,
                Status = I23dSpecStatus.Failed
            };
        }

        if (!dryRun && spec.Status != I23dSpecStatus.Approved)
        {
            return new ImageTo3dResult
            {
                Ok = false,
                Error = $"Генерация заблокирована: статус спеки '{spec.Status}'. Сначала подтвердите план (status = approved).",
                SpecPath = specPath,
                Status = spec.Status,
                Spec = spec,
                Summary = spec.BuildHumanReadableSummary()
            };
        }

        if (spec.Backend == I23dBackendKind.CloudApi && (!spec.AllowCloudBackend || !settings.EnableCloudI23d))
        {
            return new ImageTo3dResult
            {
                Ok = false,
                Error = "Облачный бэкенд image-to-3D отключён в настройках (EnableCloudI23d = false).",
                SpecPath = specPath,
                Status = I23dSpecStatus.Failed,
                Spec = spec
            };
        }

        if (!spec.Validate(out var validationErrors))
        {
            return new ImageTo3dResult
            {
                Ok = false,
                Error = string.Join(" ", validationErrors),
                SpecPath = specPath,
                Status = I23dSpecStatus.Failed,
                Spec = spec,
                Warnings = validationErrors
            };
        }

        var outputDir = Path.GetDirectoryName(Path.GetFullPath(specPath)) ?? settings.StagingDir;
        var reportPath = Path.Combine(outputDir, I23dReport.DefaultFileName);
        var workerScript = ResolveWorkerScriptPath(settings);
        if (string.IsNullOrWhiteSpace(workerScript) || !File.Exists(workerScript))
        {
            return new ImageTo3dResult
            {
                Ok = false,
                Error = $"Скрипт воркера i23d_worker.py не найден (проверьте ScriptsDirectory / I23dWorkerScriptPath).",
                SpecPath = specPath,
                ReportPath = reportPath,
                Status = I23dSpecStatus.Failed,
                Spec = spec
            };
        }

        var pythonExe = ResolvePythonExecutable(settings.I23dPythonExePath);
        var effectiveTimeout = AppSettings.NormalizeI23dTimeoutSeconds(
            Math.Min(spec.TimeoutSeconds > 0 ? spec.TimeoutSeconds : AppSettings.DefaultI23dTimeoutSeconds,
                settings.I23dTimeoutSeconds > 0 ? settings.I23dTimeoutSeconds : AppSettings.DefaultI23dTimeoutSeconds));

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(effectiveTimeout));

        // Однократная выгрузка LLM/VLM из VRAM перед пакетным запуском воркера (правило VRAM-дисциплины).
        if (!dryRun && settings.UnloadAiBeforeI23dGeneration && _localAiService is not null)
        {
            sink("[i23d] Однократная выгрузка LLM/VLM из VRAM перед пакетным запуском i23d_worker.py...");
            await _localAiService.UnloadVramWithReportAsync(
                settings,
                VramWorkloadKind.Heavy3DStep,
                sink,
                timeoutCts.Token,
                force: false,
                stepDetail: "i23d_worker_batch").ConfigureAwait(false);
        }

        spec.Status = I23dSpecStatus.Running;
        spec.SaveToFile(specPath);

        var args = new List<string>
        {
            workerScript,
            "--spec", specPath,
            "--report", reportPath,
            "--comfy-url", settings.I23dComfyUiBaseUrl,
            "--gradio-url", settings.I23dGradioPinokioBaseUrl,
            "--timeout", effectiveTimeout.ToString()
        };

        var workflowPath = ResolveWorkflowPath(settings, workerScript);
        if (!string.IsNullOrWhiteSpace(workflowPath) && File.Exists(workflowPath))
        {
            args.Add("--workflow");
            args.Add(workflowPath);
        }
        if (dryRun)
        {
            args.Add("--dry-run");
        }

        sink($"[i23d] Запуск пакетного воркера: {pythonExe} ({spec.Seeds.Count} seeds, low_vram={spec.LowVramMode}, cpu_offload={spec.CpuOffload}, timeout={effectiveTimeout}s)");

        var procRes = await _processRunner.RunAsync(
            pythonExe,
            args,
            outputDir,
            environmentVariables: null,
            onOutputLine: line => ForwardWorkerProgress(line, sink),
            onErrorLine: line => { if (!string.IsNullOrWhiteSpace(line)) sink($"[i23d:stderr] {line}"); },
            timeoutCts.Token).ConfigureAwait(false);

        I23dReport? report = null;
        if (File.Exists(reportPath))
        {
            try
            {
                report = I23dReport.LoadFromFile(reportPath);
            }
            catch (Exception ex)
            {
                sink($"[i23d] Не удалось прочитать i23d_report.json: {ex.Message}");
            }
        }

        var warnings = new List<string>();
        if (report is not null)
        {
            warnings.AddRange(report.Warnings);
        }

        var outputFiles = new List<string> { specPath };
        if (File.Exists(reportPath))
        {
            outputFiles.Add(reportPath);
        }

        var ok = procRes.IsSuccess && report is { Ok: true };
        if (!ok)
        {
            spec.Status = I23dSpecStatus.Failed;
            spec.SaveToFile(specPath);

            var errorMessage = !string.IsNullOrWhiteSpace(report?.Error)
                ? report.Error
                : !string.IsNullOrWhiteSpace(procRes.StandardError)
                    ? procRes.StandardError.Trim()
                    : $"i23d_worker.py завершился с кодом {procRes.ExitCode}.";

            return new ImageTo3dResult
            {
                Ok = false,
                Error = errorMessage,
                SpecPath = specPath,
                ReportPath = reportPath,
                Status = I23dSpecStatus.Failed,
                Spec = spec,
                Report = report,
                OutputFiles = outputFiles,
                Warnings = warnings
            };
        }

        // Если включён компонент текстур и есть Diffuse без карт-компаньонов, достраиваем PBR-набор.
        var texComp = spec.GetComponent(I23dComponentPart.Texture);
        if (!dryRun
            && texComp is { Enabled: true }
            && report is not null
            && report.GeneratedTextures.TryGetValue("D", out var diffusePath)
            && File.Exists(diffusePath)
            && !report.GeneratedTextures.ContainsKey("N"))
        {
            try
            {
                var pbrDir = Path.Combine(outputDir, "textures");
                Directory.CreateDirectory(pbrDir);
                var (nPath, rPath, mPath, aoPath) = GenerativeTextureService.SynthesizeCompanionPbrMaps(
                    diffusePath,
                    pbrDir,
                    $"T_{spec.AssetName}");
                report.GeneratedTextures["N"] = nPath;
                report.GeneratedTextures["R"] = rPath;
                report.GeneratedTextures["M"] = mPath;
                report.GeneratedTextures["AO"] = aoPath;

                var validation = GenerativeTextureService.ValidatePbrTextureSet(
                [
                    (PbrMapKind.Diffuse, diffusePath),
                    (PbrMapKind.Normal, nPath),
                    (PbrMapKind.Roughness, rPath),
                    (PbrMapKind.Metallic, mPath),
                    (PbrMapKind.Ao, aoPath)
                ]);
                if (!validation.Passed)
                {
                    warnings.Add($"PBR-валидация: {validation.Summary}");
                }
                outputFiles.AddRange([diffusePath, nPath, rPath, mPath, aoPath]);
            }
            catch (Exception ex)
            {
                warnings.Add($"Не удалось синтезировать companion PBR-карты: {ex.Message}");
            }
        }

        if (report is not null)
        {
            report.Provenance ??= new ImageTo3dProvenance
            {
                BackendModel = report.ModelName,
                BackendKind = report.BackendUsed,
                License = report.ModelLicense,
                Seed = report.SelectedSeed ?? spec.Seeds.FirstOrDefault(),
                ReferenceImagePath = spec.Reference.ImagePath,
                ReferenceSha256 = spec.Reference.Sha256,
                GeneratedAtUtc = DateTime.UtcNow.ToString("O"),
                Quality = spec.Quality,
                Mode = spec.Mode,
                AssetKind = spec.AssetKind,
                ExportTarget = spec.ExportTarget,
                IsStaticPropOutput = true,
                RigSource = ResolveHonestRigSource(spec.AssetKind, spec.GetComponent(I23dComponentPart.Rig)?.Enabled == true)
            };
            report.Warnings = warnings;
            report.SaveToFile(reportPath);

            if (!string.IsNullOrWhiteSpace(report.SelectedMeshPath))
            {
                outputFiles.Add(report.SelectedMeshPath);
            }
        }

        if (manifest is not null && report is not null)
        {
            manifest.FbxFilePath = report.SelectedMeshPath;
            manifest.CreativeContext.StationWorkLog.Add(
                $"[i23d] Сгенерирован '{spec.AssetName}' (backend={report.BackendUsed}, seed={report.SelectedSeed}, quality={spec.Quality}).");
            manifest.RecordProvenance(
                sourceStation: NodeType.Blender,
                targetStation: spec.ExportTarget,
                sourceAssetPath: spec.Reference.ImagePath,
                skeletonGeneration: "StaticProp");
        }

        spec.Status = I23dSpecStatus.Completed;
        spec.SaveToFile(specPath);

        return new ImageTo3dResult
        {
            Ok = true,
            SpecPath = specPath,
            ReportPath = reportPath,
            Status = I23dSpecStatus.Completed,
            Spec = spec,
            Report = report,
            SelectedMeshPath = report?.SelectedMeshPath ?? string.Empty,
            SelectedSeed = report?.SelectedSeed,
            BackendUsed = report?.BackendUsed ?? string.Empty,
            OutputFiles = outputFiles.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            Provenance = report?.Provenance,
            Summary = $"Готово: {spec.AssetName}, backend={report?.BackendUsed}, seed={report?.SelectedSeed}.",
            Warnings = warnings
        };
    }

    public static string ResolveHonestRigSource(ImageTo3dAssetKind assetKind, bool includeRig)
    {
        if (assetKind == ImageTo3dAssetKind.Clothing)
        {
            return "fit_clothing_layers";
        }
        if (assetKind == ImageTo3dAssetKind.ClothSimMesh)
        {
            return "blender_cloth_sim";
        }
        if (assetKind is ImageTo3dAssetKind.HumanoidCharacter or ImageTo3dAssetKind.QuadrupedAnimal)
        {
            return includeRig ? "blender_rigging" : "not_required";
        }
        return includeRig ? "blender_rigging" : "not_required";
    }

    private static List<I23dComponentSpec> BuildComponentList(
        ImageTo3dRequest request,
        List<long> seeds,
        I23dQualityLevel quality)
    {
        var wantsMesh = request.Mode != ImageTo3dMode.TextureOnlyFromImage;
        var wantsPbr = request.Mode == ImageTo3dMode.FullMeshAndPbr
            || request.Mode == ImageTo3dMode.TextureOnlyFromImage
            || request.IncludeTexture;
        var wantsVertexColors = request.Mode == ImageTo3dMode.MeshWithVertexColor || request.IncludeVertexColor;
        var wantsRig = request.IncludeRig
            || request.AssetKind is ImageTo3dAssetKind.HumanoidCharacter or ImageTo3dAssetKind.QuadrupedAnimal or ImageTo3dAssetKind.Clothing;

        var rigSource = ResolveHonestRigSource(request.AssetKind, wantsRig);

        return
        [
            new I23dComponentSpec
            {
                Part = I23dComponentPart.Mesh,
                Source = "i23d_worker",
                Seeds = [.. seeds],
                Quality = quality,
                Check = "watertight_or_qa_views",
                Enabled = wantsMesh,
                Description = "Базовая 3D-геометрия (статический пропс без рига и морфов)."
            },
            new I23dComponentSpec
            {
                Part = I23dComponentPart.Uv,
                Source = "i23d_worker",
                Seeds = [],
                Quality = quality,
                Check = "non_overlap >= 95%",
                Enabled = wantsMesh && request.IncludeUv,
                Description = "Автоматическая UV0/UV1-развёртка (доводка в Blender)."
            },
            new I23dComponentSpec
            {
                Part = I23dComponentPart.Colors,
                Source = wantsVertexColors ? "i23d_worker" : "generative_texture_service",
                Seeds = [],
                Quality = quality,
                Maps = wantsVertexColors ? ["VertexColor"] : ["D"],
                Check = "color_coverage",
                Enabled = wantsVertexColors || wantsPbr,
                Description = wantsVertexColors ? "Цвет вершин (Vertex Color)." : "Базовый цвет для запекания в текстуру _D."
            },
            new I23dComponentSpec
            {
                Part = I23dComponentPart.Texture,
                Source = "generative_texture_service",
                Seeds = [],
                Quality = quality,
                Maps = ["D", "N", "ORM"],
                Check = "pbr_validation",
                Enabled = wantsPbr,
                Description = "PBR-набор текстур (_D, _N, _ORM) через GenerativeTextureService."
            },
            new I23dComponentSpec
            {
                Part = I23dComponentPart.Rig,
                Source = rigSource,
                Seeds = [],
                Quality = quality,
                Check = "max_weights <= 4",
                Enabled = wantsRig && !string.Equals(rigSource, "not_required", StringComparison.OrdinalIgnoreCase),
                Description = rigSource switch
                {
                    "fit_clothing_layers" => "Подгонка одежды и перенос весов через fit_clothing_layers в Blender.",
                    "blender_cloth_sim" => "Настройка ткани/CLOTH в Blender.",
                    "blender_rigging" => "Отдельный шаг авто-риггинга по bone_mapping.json в Blender (не воркер).",
                    _ => "Риг не требуется (статический пропс)."
                }
            }
        ];
    }

    private static List<long> ResolveSeedBatch(ImageTo3dRequest request, AppSettings settings)
    {
        if (request.Seeds.Count > 0)
        {
            return [.. request.Seeds.Distinct()];
        }

        var count = AppSettings.NormalizeI23dSeedCount(settings.I23dDefaultSeedCount);
        if (request.Quality == I23dQualityLevel.Best && count < 3)
        {
            count = 3;
        }

        var seeds = new List<long>(count);
        for (var i = 0; i < count; i++)
        {
            seeds.Add(101 + (i * 101));
        }
        return seeds;
    }

    private static I23dBackendKind ParseBackendKind(string? value)
    {
        return (value ?? "auto").Trim().ToLowerInvariant() switch
        {
            "comfyui" or "comfy" => I23dBackendKind.ComfyUi,
            "gradio" or "gradio_pinokio" or "pinokio" => I23dBackendKind.GradioPinokio,
            "cloud" or "cloud_api" => I23dBackendKind.CloudApi,
            _ => I23dBackendKind.Auto
        };
    }

    private static string ResolveWorkerScriptPath(AppSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.I23dWorkerScriptPath) && File.Exists(settings.I23dWorkerScriptPath))
        {
            return settings.I23dWorkerScriptPath;
        }

        var inWorkspaceScripts = Path.Combine(settings.ScriptsDirectory, "i23d_worker.py");
        if (File.Exists(inWorkspaceScripts))
        {
            return inWorkspaceScripts;
        }

        var bundled = Path.Combine(AppContext.BaseDirectory, "Scripts", "i23d_worker.py");
        return File.Exists(bundled) ? bundled : inWorkspaceScripts;
    }

    private static string ResolveWorkflowPath(AppSettings settings, string workerScriptPath)
    {
        if (!string.IsNullOrWhiteSpace(settings.I23dComfyUiWorkflowPath) && File.Exists(settings.I23dComfyUiWorkflowPath))
        {
            return settings.I23dComfyUiWorkflowPath;
        }

        var sibling = Path.Combine(
            Path.GetDirectoryName(workerScriptPath) ?? settings.ScriptsDirectory,
            "comfyui_image_to_3d_workflow.json");
        if (File.Exists(sibling))
        {
            return sibling;
        }

        return Path.Combine(AppContext.BaseDirectory, "Scripts", "comfyui_image_to_3d_workflow.json");
    }

    private static string ResolvePythonExecutable(string? configured)
    {
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured))
        {
            return configured;
        }

        var candidateName = string.IsNullOrWhiteSpace(configured) ? "python" : configured.Trim();
        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        var sep = OperatingSystem.IsWindows() ? ';' : ':';
        var exts = OperatingSystem.IsWindows() && !candidateName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? new[] { ".exe", string.Empty }
            : new[] { string.Empty };

        foreach (var dir in pathEnv.Split(sep, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            foreach (var ext in exts)
            {
                try
                {
                    var full = Path.Combine(dir, candidateName + ext);
                    if (File.Exists(full))
                    {
                        return full;
                    }
                }
                catch
                {
                    // Пропускаем некорректные записи PATH.
                }
            }
        }

        return candidateName;
    }

    private static void ForwardWorkerProgress(string line, Action<string> sink)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return;
        }

        try
        {
            using var doc = JsonDocument.Parse(line);
            if (doc.RootElement.ValueKind == JsonValueKind.Object
                && doc.RootElement.TryGetProperty("message", out var msgProp))
            {
                var pct = doc.RootElement.TryGetProperty("progress", out var pctProp) && pctProp.TryGetDouble(out var p)
                    ? $"{p:0}%"
                    : string.Empty;
                sink($"[i23d {pct}] {msgProp.GetString()}");
                return;
            }
        }
        catch
        {
            // Обычная текстовая строка лога.
        }

        sink($"[i23d] {line}");
    }

    private static string SanitizeAssetName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Generated_Object";
        }

        var sb = new StringBuilder(name.Length);
        foreach (var ch in name.Trim())
        {
            sb.Append(char.IsLetterOrDigit(ch) || ch is '_' or '-' ? ch : '_');
        }
        var cleaned = sb.ToString().Trim('_');
        return string.IsNullOrWhiteSpace(cleaned) ? "Generated_Object" : cleaned;
    }

    private static string ComputeSha256(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return string.Empty;
        }

        try
        {
            using var stream = File.OpenRead(filePath);
            var hash = SHA256.HashData(stream);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
        catch
        {
            return string.Empty;
        }
    }

    private static (int Width, int Height) TryReadImageDimensions(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return (0, 0);
        }

        try
        {
            using var fs = File.OpenRead(filePath);
            if (fs.Length < 24)
            {
                return (0, 0);
            }

            Span<byte> header = stackalloc byte[24];
            if (fs.Read(header) < 24)
            {
                return (0, 0);
            }

            // PNG signature + IHDR chunk
            if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                && header[12] == (byte)'I' && header[13] == (byte)'H' && header[14] == (byte)'D' && header[15] == (byte)'R')
            {
                var w = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
                var h = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
                return (w, h);
            }
        }
        catch
        {
            // Игнорируем неподдерживаемый формат заголовка.
        }

        return (0, 0);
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
| `Docs/skills/` | 16 скиллов по морфам, одежде, моделированию, анимации и материалам (при добавлении нового скилла в Фазе 3 обновить до 17 и сверить по `ContextLoaderAndCopilotTests`) |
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