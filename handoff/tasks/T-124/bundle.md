# Пакет задачи T-124

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123) & Image-to-3D (T-124..T-131)",
  "task": "T-124",
  "turn": "agent",
  "base": "341fd84",
  "round": 24,
  "bounces": 0,
  "updated": "2026-12-18T07:54:00-08:00",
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
      "status": "awaiting_windows_verify",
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
      "status": "pending",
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
  "comment": "T-123 verified PASS on Windows (verify.ps1 STATUS: PASS). Phase 3 queue (T-124..T-131) added from updated PROMT.md (341fd84). T-124 implemented in ImageTo3dModels.cs and AppSettings.cs (using ImageTo3dProvenance to avoid colliding with AssetProvenance in PipelineManifest.cs); awaiting Windows verify.ps1 before T-125."
}
```


## Задача

# T-124 — Фаза 3: Контракты `ImageTo3dModels.cs` и настройки в `AppSettings.cs`

- **Цель:** Добавить строгие C#-контракты двухфазной реконструкции 3D-ассетов по фото/скриншоту (`i23d_spec.json` и `i23d_report.json`) и настройки локальных бэкендов (ComfyUI `:8188`, GradioPinokio) в `AppSettings.cs`.

## Что реализовано

1. **`Universal3DHub/Universal3DHub/Models/ImageTo3dModels.cs`:**
   - Перечисления: `ImageTo3dMode` (`FullMeshAndPbr`, `MeshWithVertexColor`, `MeshOnlyGray`, `TextureOnlyFromImage`), `ImageTo3dAssetKind` (`StaticProp`, `HumanoidCharacter`, `QuadrupedAnimal`, `Clothing`, `ClothSimMesh`), `I23dQualityLevel` (`draft`/`final`/`best`), `I23dComponentPart` (`mesh`/`rig`/`uv`/`texture`/`colors`), `I23dSpecStatus` (`awaiting_confirmation`/`approved`/`running`/`completed`/`failed`/`cancelled`), `I23dBackendKind` (`auto`/`comfyui`/`gradio_pinokio`/`cloud_api`).
   - Схема двухфазной план-спеки `I23dSpec` (`i23d_spec.json`) с `Reference`, `Analysis`, `Components`, `Seeds`, `Quality`, `Qa`, `ExportTarget`, `DirectImportTo3dsMax`, `LowVramMode`, `CpuOffload`, `AllowCloudBackend`, `TimeoutSeconds` (до `1800` сек), методами `GetComponent`, `SetComponentEnabled`, `MarkApproved`, `Validate` (включая проверку честного источника рига — не `i23d_worker` — и запрет облака без явного разрешения), `BuildHumanReadableSummary`, `SaveToFile`/`LoadFromFile`.
   - Контракт отчёта воркера `I23dReport` (`i23d_report.json`) и кандидатов `I23dCandidateResult` (`SaveToFile`/`LoadFromFile`).
   - Контракт происхождения сгенерированного ассета `ImageTo3dProvenance` (назван отдельно от существующего `AssetProvenance` в `PipelineManifest.cs`, чтобы исключить коллизию типов `CS0101`).
   - Запрос/результат сервиса: `ImageTo3dRequest` и `ImageTo3dResult`.

2. **`Universal3DHub/Universal3DHub/Models/AppSettings.cs`:**
   - Константы таймаута (`60..1800` сек, по умолчанию `1800`) и числа `seed` (`1..8`, по умолчанию `3`).
   - Настройки локальных бэкендов: `I23dBackend = "auto"`, `I23dComfyUiBaseUrl = "http://127.0.0.1:8188"`, `I23dComfyUiWorkflowPath`, `I23dGradioPinokioBaseUrl = "http://127.0.0.1:7861"`, `I23dPythonExePath`, `I23dWorkerScriptPath`, `I23dLowVramMode = true`, `I23dCpuOffload = true`, `UnloadAiBeforeI23dGeneration = true`, `EnableCloudI23d = false`, `CloudI23dBaseUrl`, `I23dTimeoutSeconds = 1800`, `I23dDefaultSeedCount = 3`, `I23dDefaultQuality = Draft`, `I23dDefaultMode = FullMeshAndPbr`, `I23dDirectImportTo3dsMax = false`.
   - Нормализаторы `NormalizeI23dTimeoutSeconds` и `NormalizeI23dSeedCount`, подключённые в `NormalizeCopilotSettings()`.

## Проверка

- `dotnet build "Universal3DHub/Universal3DHub.sln" -c Release -r win-x64`
- `dotnet test "Universal3DHub/Universal3DHub.sln" -c Release`
- `powershell -ExecutionPolicy Bypass -File tools\verify.ps1` (`STATUS: PASS`)



## Исходники


### `Universal3DHub/Universal3DHub/Models/ImageTo3dModels.cs` (629 строк)

```csharp
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Universal3DHub.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ImageTo3dMode
{
    FullMeshAndPbr,
    MeshWithVertexColor,
    MeshOnlyGray,
    TextureOnlyFromImage
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ImageTo3dAssetKind
{
    StaticProp,
    HumanoidCharacter,
    QuadrupedAnimal,
    Clothing,
    ClothSimMesh
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum I23dQualityLevel
{
    [JsonStringEnumMemberName("draft")]
    Draft,
    [JsonStringEnumMemberName("final")]
    Final,
    [JsonStringEnumMemberName("best")]
    Best
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum I23dComponentPart
{
    [JsonStringEnumMemberName("mesh")]
    Mesh,
    [JsonStringEnumMemberName("rig")]
    Rig,
    [JsonStringEnumMemberName("uv")]
    Uv,
    [JsonStringEnumMemberName("texture")]
    Texture,
    [JsonStringEnumMemberName("colors")]
    Colors
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum I23dSpecStatus
{
    [JsonStringEnumMemberName("awaiting_confirmation")]
    AwaitingConfirmation,
    [JsonStringEnumMemberName("approved")]
    Approved,
    [JsonStringEnumMemberName("running")]
    Running,
    [JsonStringEnumMemberName("completed")]
    Completed,
    [JsonStringEnumMemberName("failed")]
    Failed,
    [JsonStringEnumMemberName("cancelled")]
    Cancelled
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum I23dBackendKind
{
    [JsonStringEnumMemberName("auto")]
    Auto,
    [JsonStringEnumMemberName("comfyui")]
    ComfyUi,
    [JsonStringEnumMemberName("gradio_pinokio")]
    GradioPinokio,
    [JsonStringEnumMemberName("cloud_api")]
    CloudApi
}

public sealed class I23dReferenceInfo
{
    [JsonPropertyName("imagePath")]
    public string ImagePath { get; set; } = string.Empty;

    [JsonPropertyName("sourceKind")]
    public string SourceKind { get; set; } = "file";

    [JsonPropertyName("width")]
    public int Width { get; set; }

    [JsonPropertyName("height")]
    public int Height { get; set; }

    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = string.Empty;

    [JsonPropertyName("capturedAtUtc")]
    public string CapturedAtUtc { get; set; } = string.Empty;

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;
}

public sealed class I23dAnalysisInfo
{
    [JsonPropertyName("summary")]
    public string Summary { get; set; } = string.Empty;

    [JsonPropertyName("detectedAssetKind")]
    public ImageTo3dAssetKind DetectedAssetKind { get; set; } = ImageTo3dAssetKind.StaticProp;

    [JsonPropertyName("hasMultipleViews")]
    public bool HasMultipleViews { get; set; }

    [JsonPropertyName("hasCleanBackground")]
    public bool HasCleanBackground { get; set; }

    [JsonPropertyName("estimatedPolyBudget")]
    public int EstimatedPolyBudget { get; set; } = 15000;

    [JsonPropertyName("recommendedMode")]
    public ImageTo3dMode RecommendedMode { get; set; } = ImageTo3dMode.FullMeshAndPbr;

    [JsonPropertyName("warnings")]
    public List<string> Warnings { get; set; } = [];
}

public sealed class I23dComponentSpec
{
    [JsonPropertyName("part")]
    public I23dComponentPart Part { get; set; }

    [JsonPropertyName("source")]
    public string Source { get; set; } = "i23d_worker";

    [JsonPropertyName("seeds")]
    public List<long> Seeds { get; set; } = [];

    [JsonPropertyName("quality")]
    public I23dQualityLevel Quality { get; set; } = I23dQualityLevel.Draft;

    [JsonPropertyName("maps")]
    public List<string> Maps { get; set; } = [];

    [JsonPropertyName("check")]
    public string Check { get; set; } = string.Empty;

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("parameters")]
    public Dictionary<string, string> Parameters { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class I23dQaSettings
{
    [JsonPropertyName("captureViews")]
    public bool CaptureViews { get; set; } = true;

    [JsonPropertyName("viewCount")]
    public int ViewCount { get; set; } = 4;

    [JsonPropertyName("minUvNonOverlapPercent")]
    public double MinUvNonOverlapPercent { get; set; } = 95.0;

    [JsonPropertyName("maxRefinementIterations")]
    public int MaxRefinementIterations { get; set; } = 3;

    [JsonPropertyName("requireWatertightCheck")]
    public bool RequireWatertightCheck { get; set; } = true;

    [JsonPropertyName("compareSeedPreviews")]
    public bool CompareSeedPreviews { get; set; } = true;
}

public sealed class ImageTo3dProvenance
{
    [JsonPropertyName("backendModel")]
    public string BackendModel { get; set; } = string.Empty;

    [JsonPropertyName("backendKind")]
    public string BackendKind { get; set; } = string.Empty;

    [JsonPropertyName("license")]
    public string License { get; set; } = string.Empty;

    [JsonPropertyName("seed")]
    public long Seed { get; set; }

    [JsonPropertyName("referenceImagePath")]
    public string ReferenceImagePath { get; set; } = string.Empty;

    [JsonPropertyName("referenceSha256")]
    public string ReferenceSha256 { get; set; } = string.Empty;

    [JsonPropertyName("generatedAtUtc")]
    public string GeneratedAtUtc { get; set; } = string.Empty;

    [JsonPropertyName("quality")]
    public I23dQualityLevel Quality { get; set; } = I23dQualityLevel.Draft;

    [JsonPropertyName("mode")]
    public ImageTo3dMode Mode { get; set; } = ImageTo3dMode.FullMeshAndPbr;

    [JsonPropertyName("assetKind")]
    public ImageTo3dAssetKind AssetKind { get; set; } = ImageTo3dAssetKind.StaticProp;

    [JsonPropertyName("exportTarget")]
    public NodeType ExportTarget { get; set; } = NodeType.Blender;

    [JsonPropertyName("isStaticPropOutput")]
    public bool IsStaticPropOutput { get; set; } = true;

    [JsonPropertyName("rigSource")]
    public string RigSource { get; set; } = "not_required";

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;
}

public sealed class I23dSpec
{
    public const string DefaultFileName = "i23d_spec.json";
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    [JsonPropertyName("specId")]
    public string SpecId { get; set; } = string.Empty;

    [JsonPropertyName("jobId")]
    public string JobId { get; set; } = string.Empty;

    [JsonPropertyName("assetName")]
    public string AssetName { get; set; } = "Generated_Object";

    [JsonPropertyName("task")]
    public string Task { get; set; } = string.Empty;

    [JsonPropertyName("mode")]
    public ImageTo3dMode Mode { get; set; } = ImageTo3dMode.FullMeshAndPbr;

    [JsonPropertyName("assetKind")]
    public ImageTo3dAssetKind AssetKind { get; set; } = ImageTo3dAssetKind.StaticProp;

    [JsonPropertyName("reference")]
    public I23dReferenceInfo Reference { get; set; } = new();

    [JsonPropertyName("analysis")]
    public I23dAnalysisInfo Analysis { get; set; } = new();

    [JsonPropertyName("components")]
    public List<I23dComponentSpec> Components { get; set; } = [];

    [JsonPropertyName("seeds")]
    public List<long> Seeds { get; set; } = [];

    [JsonPropertyName("quality")]
    public I23dQualityLevel Quality { get; set; } = I23dQualityLevel.Draft;

    [JsonPropertyName("qa")]
    public I23dQaSettings Qa { get; set; } = new();

    [JsonPropertyName("exportTarget")]
    public NodeType ExportTarget { get; set; } = NodeType.Blender;

    [JsonPropertyName("directImportTo3dsMax")]
    public bool DirectImportTo3dsMax { get; set; }

    [JsonPropertyName("backend")]
    public I23dBackendKind Backend { get; set; } = I23dBackendKind.Auto;

    [JsonPropertyName("lowVramMode")]
    public bool LowVramMode { get; set; } = true;

    [JsonPropertyName("cpuOffload")]
    public bool CpuOffload { get; set; } = true;

    [JsonPropertyName("allowCloudBackend")]
    public bool AllowCloudBackend { get; set; }

    [JsonPropertyName("timeoutSeconds")]
    public int TimeoutSeconds { get; set; } = AppSettings.DefaultI23dTimeoutSeconds;

    [JsonPropertyName("status")]
    public I23dSpecStatus Status { get; set; } = I23dSpecStatus.AwaitingConfirmation;

    [JsonPropertyName("createdAtUtc")]
    public string CreatedAtUtc { get; set; } = string.Empty;

    [JsonPropertyName("updatedAtUtc")]
    public string UpdatedAtUtc { get; set; } = string.Empty;

    [JsonPropertyName("userNotes")]
    public string UserNotes { get; set; } = string.Empty;

    public I23dComponentSpec? GetComponent(I23dComponentPart part)
    {
        return Components.FirstOrDefault(c => c.Part == part);
    }

    public bool SetComponentEnabled(I23dComponentPart part, bool enabled)
    {
        var comp = GetComponent(part);
        if (comp is null)
        {
            return false;
        }

        comp.Enabled = enabled;
        UpdatedAtUtc = DateTime.UtcNow.ToString("O");
        return true;
    }

    public void MarkApproved(string? userNotes = null)
    {
        Status = I23dSpecStatus.Approved;
        if (!string.IsNullOrWhiteSpace(userNotes))
        {
            UserNotes = userNotes.Trim();
        }
        UpdatedAtUtc = DateTime.UtcNow.ToString("O");
    }

    public bool Validate(out List<string> errors)
    {
        errors = [];

        if (string.IsNullOrWhiteSpace(Task))
        {
            errors.Add("Поле 'task' не должно быть пустым.");
        }

        if (string.IsNullOrWhiteSpace(AssetName))
        {
            errors.Add("Поле 'assetName' не должно быть пустым.");
        }

        if (string.IsNullOrWhiteSpace(Reference.ImagePath))
        {
            errors.Add("Не указан путь к референсному изображению (reference.imagePath).");
        }

        if (Components.Count == 0)
        {
            errors.Add("Список компонентов 'components' пуст.");
        }

        if (TimeoutSeconds < AppSettings.MinI23dTimeoutSeconds || TimeoutSeconds > AppSettings.MaxI23dTimeoutSecondsLimit)
        {
            errors.Add($"timeoutSeconds должен быть в диапазоне {AppSettings.MinI23dTimeoutSeconds}–{AppSettings.MaxI23dTimeoutSecondsLimit} сек.");
        }

        if (Backend == I23dBackendKind.CloudApi && !AllowCloudBackend)
        {
            errors.Add("Облачный бэкенд запрещён без явного разрешения пользователя (allowCloudBackend = true).");
        }

        var meshComp = GetComponent(I23dComponentPart.Mesh);
        if (meshComp is { Enabled: true })
        {
            var effectiveSeeds = meshComp.Seeds.Count > 0 ? meshComp.Seeds : Seeds;
            if (effectiveSeeds.Count == 0)
            {
                errors.Add("Для генерации меша необходимо указать хотя бы один seed.");
            }
        }

        var rigComp = GetComponent(I23dComponentPart.Rig);
        if (rigComp is { Enabled: true }
            && string.Equals(rigComp.Source?.Trim(), "i23d_worker", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add("Воркер image-to-3D не генерирует риг напрямую: для 'rig' укажите честный источник (blender_rigging, fit_clothing_layers или not_required).");
        }

        if (ExportTarget == NodeType.ModKit || ExportTarget == NodeType.Unreal || ExportTarget == NodeType.Unity)
        {
            var hasEnabledMesh = meshComp is { Enabled: true };
            var hasEnabledTex = GetComponent(I23dComponentPart.Texture) is { Enabled: true };
            if (!hasEnabledMesh && !hasEnabledTex)
            {
                errors.Add("В спеке должен быть включён хотя бы один компонент (mesh или texture).");
            }
        }

        return errors.Count == 0;
    }

    public string BuildHumanReadableSummary()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"План генерации по фото: {AssetName} ({SpecId})");
        sb.AppendLine($"Статус: {FormatStatusRu(Status)} | Режим: {Mode} | Тип: {AssetKind}");
        sb.AppendLine($"Качество: {Quality} | Целевая станция: {ExportTarget}{(DirectImportTo3dsMax ? " (прямой импорт в 3ds Max)" : string.Empty)}");
        sb.AppendLine($"Референс: {Reference.ImagePath}");
        sb.AppendLine($"Seeds ({Seeds.Count}): {(Seeds.Count > 0 ? string.Join(", ", Seeds) : "не заданы")}");
        sb.AppendLine($"Бэкенд: {Backend} | low_vram={LowVramMode} | cpu_offload={CpuOffload} | таймаут={TimeoutSeconds} с");
        sb.AppendLine("Компоненты:");
        foreach (var comp in Components)
        {
            var state = comp.Enabled ? "[ВКЛ]" : "[ВЫКЛ]";
            var mapsText = comp.Maps.Count > 0 ? $", карты: {string.Join("/", comp.Maps)}" : string.Empty;
            var checkText = !string.IsNullOrWhiteSpace(comp.Check) ? $", проверка: {comp.Check}" : string.Empty;
            sb.AppendLine($"  - {state} {comp.Part}: источник={comp.Source}, качество={comp.Quality}{mapsText}{checkText}");
        }

        if (Analysis.Warnings.Count > 0)
        {
            sb.AppendLine("Предупреждения:");
            foreach (var warning in Analysis.Warnings)
            {
                sb.AppendLine($"  - {warning}");
            }
        }

        return sb.ToString().TrimEnd();
    }

    private static string FormatStatusRu(I23dSpecStatus status) => status switch
    {
        I23dSpecStatus.AwaitingConfirmation => "ожидает подтверждения",
        I23dSpecStatus.Approved => "подтверждён",
        I23dSpecStatus.Running => "выполняется",
        I23dSpecStatus.Completed => "завершён",
        I23dSpecStatus.Failed => "ошибка",
        I23dSpecStatus.Cancelled => "отменён",
        _ => status.ToString()
    };

    public void SaveToFile(string specPath)
    {
        var dir = Path.GetDirectoryName(specPath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        UpdatedAtUtc = DateTime.UtcNow.ToString("O");
        if (string.IsNullOrWhiteSpace(CreatedAtUtc))
        {
            CreatedAtUtc = UpdatedAtUtc;
        }

        var json = JsonSerializer.Serialize(this, JsonOptions);
        File.WriteAllText(specPath, json, Encoding.UTF8);
    }

    public static I23dSpec LoadFromFile(string specPath)
    {
        var json = File.ReadAllText(specPath, Encoding.UTF8);
        return JsonSerializer.Deserialize<I23dSpec>(json, JsonOptions)
            ?? throw new InvalidDataException($"Не удалось десериализовать i23d_spec.json: {specPath}");
    }
}

public sealed class I23dCandidateResult
{
    [JsonPropertyName("seed")]
    public long Seed { get; set; }

    [JsonPropertyName("meshPath")]
    public string MeshPath { get; set; } = string.Empty;

    [JsonPropertyName("previewImages")]
    public List<string> PreviewImages { get; set; } = [];

    [JsonPropertyName("triangleCount")]
    public int TriangleCount { get; set; }

    [JsonPropertyName("vertexCount")]
    public int VertexCount { get; set; }

    [JsonPropertyName("hasVertexColors")]
    public bool HasVertexColors { get; set; }

    [JsonPropertyName("hasUv")]
    public bool HasUv { get; set; }

    [JsonPropertyName("qaScore")]
    public double QaScore { get; set; }

    [JsonPropertyName("elapsedSeconds")]
    public double ElapsedSeconds { get; set; }

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;
}

public sealed class I23dReport
{
    public const string DefaultFileName = "i23d_report.json";
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    [JsonPropertyName("specId")]
    public string SpecId { get; set; } = string.Empty;

    [JsonPropertyName("jobId")]
    public string JobId { get; set; } = string.Empty;

    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("error")]
    public string Error { get; set; } = string.Empty;

    [JsonPropertyName("backendUsed")]
    public string BackendUsed { get; set; } = string.Empty;

    [JsonPropertyName("modelName")]
    public string ModelName { get; set; } = string.Empty;

    [JsonPropertyName("modelLicense")]
    public string ModelLicense { get; set; } = string.Empty;

    [JsonPropertyName("quality")]
    public I23dQualityLevel Quality { get; set; } = I23dQualityLevel.Draft;

    [JsonPropertyName("selectedSeed")]
    public long? SelectedSeed { get; set; }

    [JsonPropertyName("selectedMeshPath")]
    public string SelectedMeshPath { get; set; } = string.Empty;

    [JsonPropertyName("candidates")]
    public List<I23dCandidateResult> Candidates { get; set; } = [];

    [JsonPropertyName("generatedTextures")]
    public Dictionary<string, string> GeneratedTextures { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("warnings")]
    public List<string> Warnings { get; set; } = [];

    [JsonPropertyName("totalElapsedSeconds")]
    public double TotalElapsedSeconds { get; set; }

    [JsonPropertyName("completedAtUtc")]
    public string CompletedAtUtc { get; set; } = string.Empty;

    [JsonPropertyName("provenance")]
    public ImageTo3dProvenance? Provenance { get; set; }

    public void SaveToFile(string reportPath)
    {
        var dir = Path.GetDirectoryName(reportPath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        if (string.IsNullOrWhiteSpace(CompletedAtUtc))
        {
            CompletedAtUtc = DateTime.UtcNow.ToString("O");
        }

        var json = JsonSerializer.Serialize(this, JsonOptions);
        File.WriteAllText(reportPath, json, Encoding.UTF8);
    }

    public static I23dReport LoadFromFile(string reportPath)
    {
        var json = File.ReadAllText(reportPath, Encoding.UTF8);
        return JsonSerializer.Deserialize<I23dReport>(json, JsonOptions)
            ?? throw new InvalidDataException($"Не удалось десериализовать i23d_report.json: {reportPath}");
    }
}

public sealed class ImageTo3dRequest
{
    public string Task { get; set; } = string.Empty;
    public string AssetName { get; set; } = "Generated_Object";
    public string ReferenceImagePath { get; set; } = string.Empty;
    public string ReferenceSourceKind { get; set; } = "file";
    public string OutputDir { get; set; } = string.Empty;
    public ImageTo3dMode Mode { get; set; } = ImageTo3dMode.FullMeshAndPbr;
    public ImageTo3dAssetKind AssetKind { get; set; } = ImageTo3dAssetKind.StaticProp;
    public I23dQualityLevel Quality { get; set; } = I23dQualityLevel.Draft;
    public List<long> Seeds { get; set; } = [];
    public NodeType ExportTarget { get; set; } = NodeType.Blender;
    public bool DirectImportTo3dsMax { get; set; }
    public bool IncludeRig { get; set; }
    public bool IncludeUv { get; set; } = true;
    public bool IncludeTexture { get; set; } = true;
    public bool IncludeVertexColor { get; set; }
    public I23dBackendKind? BackendOverride { get; set; }
    public bool LowVramMode { get; set; } = true;
    public bool CpuOffload { get; set; } = true;
    public int TimeoutSeconds { get; set; } = AppSettings.DefaultI23dTimeoutSeconds;
    public string UserNotes { get; set; } = string.Empty;
}

public sealed class ImageTo3dResult
{
    public bool Ok { get; init; }
    public string Error { get; init; } = string.Empty;
    public string SpecPath { get; init; } = string.Empty;
    public string ReportPath { get; init; } = string.Empty;
    public I23dSpecStatus Status { get; init; } = I23dSpecStatus.AwaitingConfirmation;
    public I23dSpec? Spec { get; init; }
    public I23dReport? Report { get; init; }
    public string SelectedMeshPath { get; init; } = string.Empty;
    public long? SelectedSeed { get; init; }
    public string BackendUsed { get; init; } = string.Empty;
    public IReadOnlyList<string> OutputFiles { get; init; } = [];
    public ImageTo3dProvenance? Provenance { get; init; }
    public string Summary { get; init; } = string.Empty;
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
```

### `Universal3DHub/Universal3DHub/Models/AppSettings.cs` (351 строк)

```csharp
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace Universal3DHub.Models;

public sealed class AppSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    // Интерфейс и поведение окна
    public AppThemeMode ThemeMode { get; set; } = AppThemeMode.System;
    public bool AutoYieldTo3DEditor { get; set; } = true;
    public double? FloatingCommandLeft { get; set; }
    public double? FloatingCommandTop { get; set; }
    public double FloatingCommandWidth { get; set; } = 420;
    public double FloatingCommandHeight { get; set; } = 310;

    // Рабочие директории
    public string WorkspaceRoot { get; set; } = @"D:\Ai_Box\3D_Hub_Workspace";
    public string ScriptsDirectory { get; set; } = @"D:\Ai_Box\3D_Hub_Workspace\Scripts";
    public string BoneMappingFilePath { get; set; } = Path.Combine(AppContext.BaseDirectory, "bone_mapping.json");

    // Исполняемые файлы 3D-пакетов и личные библиотеки DAZ
    public string BlenderExePath { get; set; } = @"C:\Program Files\Blender Foundation\Blender 4.2\blender.exe";
    public string MaxExePath { get; set; } = @"C:\Program Files\Autodesk\3ds Max 2024\3dsmax.exe";
    public string MaxBatchExePath { get; set; } = @"C:\Program Files\Autodesk\3ds Max 2024\3dsmaxbatch.exe";
    public string DazExePath { get; set; } = @"C:\Program Files\DAZ 3D\DAZStudio4\DAZStudio.exe";
    public string DazCustomLibrary1Dir { get; set; } = string.Empty;
    public string DazCustomLibrary2Dir { get; set; } = string.Empty;
    public string ModKitProjectsDir { get; set; } = @"D:\inZOI_ModKit\Projects";
    public string UnrealProjectsDir { get; set; } = @"D:\UE5_Projects\Imported";
    public string UnityProjectsDir { get; set; } = @"D:\Unity_Projects\MyProject\Assets\Imported";

    // Эталонные FBX-меши и скелет inZOI для автоподгонки одежды и переноса весов (Этап 3)
    public string ZoiFemaleBodyFbxPath { get; set; } = @"D:\inZOI_ModKit\Reference\Zoi_Female_Body.fbx";
    public string ZoiMaleBodyFbxPath { get; set; } = @"D:\inZOI_ModKit\Reference\Zoi_Male_Body.fbx";
    public string ZoiBaseSkeletonFbxPath { get; set; } = @"D:\inZOI_ModKit\Reference\Zoi_Base_Skeleton.fbx";

    // Настройки скелета и скиннинга
    public bool ForceMergeTwistToParent { get; set; } = false;
    public bool PreservePectoralBones { get; set; } = false;
    public bool ExportAnatomicalMeshes { get; set; } = false;
    public bool ExportMorphs { get; set; } = false;
    public bool PreserveCustomProportions { get; set; } = false;
    public int MaxBoneInfluencesPerVertex { get; set; } = 4;
    public int TargetAnimationFps { get; set; } = 30;
    public bool AutoConvertTexturesToUe5Pbr { get; set; } = true;
    public TargetTextureProfile TextureProfile { get; set; } = TargetTextureProfile.Ue5Inzoi;

    // Локальный ИИ (OpenAI-compatible API: LM Studio / Ollama / AgentOrchestrator) и Live Bridge
    public string LocalAiBaseUrl { get; set; } = "http://localhost:1234/v1";
    public string TextModelName { get; set; } = "qwen2.5-coder-14b-instruct";
    public string VlmModelName { get; set; } = "qwen2.5-vl-7b-instruct";
    public string LocalAiApiKey { get; set; } = "lm-studio";
    public bool UnloadModelBeforeHeavy3DStep { get; set; } = true;
    public string CustomUnloadEndpointUrl { get; set; } = string.Empty;
    public bool UseAgentOrchestratorFastForCopilot { get; set; } = true;
    public bool PreferBlenderHeadless { get; set; } = true;
    public string LocalSdBaseUrl { get; set; } = "http://127.0.0.1:7860";
    public string LocalSdBackend { get; set; } = "auto";
    public int LocalSdDefaultSize { get; set; } = 1024;
    public int LocalSdSteps { get; set; } = 20;
    public bool UnloadAiBeforeSdGeneration { get; set; } = true;

    // Генерация 3D по фото/скриншоту (Фаза 3: локальные бэкенды ComfyUI :8188 / GradioPinokio; облачные выключены по умолчанию)
    public const int DefaultI23dTimeoutSeconds = 1800;
    public const int MinI23dTimeoutSeconds = 60;
    public const int MaxI23dTimeoutSecondsLimit = 1800;
    public const int DefaultI23dSeedCount = 3;
    public const int MinI23dSeedCount = 1;
    public const int MaxI23dSeedCountLimit = 8;

    public string I23dBackend { get; set; } = "auto";
    public string I23dComfyUiBaseUrl { get; set; } = "http://127.0.0.1:8188";
    public string I23dComfyUiWorkflowPath { get; set; } = string.Empty;
    public string I23dGradioPinokioBaseUrl { get; set; } = "http://127.0.0.1:7861";
    public string I23dPythonExePath { get; set; } = "python";
    public string I23dWorkerScriptPath { get; set; } = string.Empty;
    public bool I23dLowVramMode { get; set; } = true;
    public bool I23dCpuOffload { get; set; } = true;
    public bool UnloadAiBeforeI23dGeneration { get; set; } = true;
    public bool EnableCloudI23d { get; set; } = false;
    public string CloudI23dBaseUrl { get; set; } = string.Empty;
    public int I23dTimeoutSeconds { get; set; } = DefaultI23dTimeoutSeconds;
    public int I23dDefaultSeedCount { get; set; } = DefaultI23dSeedCount;
    public I23dQualityLevel I23dDefaultQuality { get; set; } = I23dQualityLevel.Draft;
    public ImageTo3dMode I23dDefaultMode { get; set; } = ImageTo3dMode.FullMeshAndPbr;
    public bool I23dDirectImportTo3dsMax { get; set; } = false;

    public const int DefaultMaxCopilotAgentSteps = 14;
    public const int MinCopilotAgentSteps = 5;
    public const int MaxCopilotAgentStepsLimit = 30;

    public int AiTimeoutSeconds { get; set; } = 120;
    public int MaxAiRetries { get; set; } = 2;
    public int MaxCopilotAgentSteps { get; set; } = DefaultMaxCopilotAgentSteps;
    public int BlenderLivePort { get; set; } = 17346;
    public int MaxLivePort { get; set; } = 17347;
    public int UnrealLivePort { get; set; } = 17348;
    public int UnityLivePort { get; set; } = 17349;

    public string InboxDir => Path.Combine(WorkspaceRoot, "Inbox");
    public string StagingDir => Path.Combine(WorkspaceRoot, "Staging");
    public string OutboxDir => Path.Combine(WorkspaceRoot, "Outbox");
    public string BackupsDir => Path.Combine(WorkspaceRoot, "Backups");

    public void EnsureWorkspaceDirectories()
    {
        Directory.CreateDirectory(WorkspaceRoot);
        Directory.CreateDirectory(InboxDir);
        Directory.CreateDirectory(StagingDir);
        Directory.CreateDirectory(OutboxDir);
        Directory.CreateDirectory(BackupsDir);
        Directory.CreateDirectory(ScriptsDirectory);

        SyncBundledScripts();
        SyncBundledDocsIfMissing();
    }

    private void SyncBundledScripts()
    {
        var bundledScriptsDir = Path.Combine(AppContext.BaseDirectory, "Scripts");
        SyncBundledDirectoryWithBackup(
            bundledScriptsDir,
            ScriptsDirectory,
            Path.Combine(BackupsDir, "Scripts"),
            SearchOption.TopDirectoryOnly);
    }

    public static int SyncBundledDirectoryWithBackup(
        string sourceDir,
        string destDir,
        string backupsDir,
        SearchOption searchOption = SearchOption.TopDirectoryOnly)
    {
        if (string.IsNullOrWhiteSpace(sourceDir) || !Directory.Exists(sourceDir))
        {
            return 0;
        }

        Directory.CreateDirectory(destDir);
        var updatedCount = 0;

        foreach (var srcFile in Directory.GetFiles(sourceDir, "*.*", searchOption))
        {
            var relPath = Path.GetRelativePath(sourceDir, srcFile);
            var destFile = Path.Combine(destDir, relPath);
            var destParent = Path.GetDirectoryName(destFile);
            if (!string.IsNullOrWhiteSpace(destParent))
            {
                Directory.CreateDirectory(destParent);
            }

            if (!File.Exists(destFile))
            {
                File.Copy(srcFile, destFile, overwrite: false);
                updatedCount++;
                continue;
            }

            if (FilesHaveIdenticalContent(srcFile, destFile))
            {
                continue;
            }

            Directory.CreateDirectory(backupsDir);
            var baseName = Path.GetFileNameWithoutExtension(destFile);
            var ext = Path.GetExtension(destFile);
            var stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmssfff");
            var backupPath = Path.Combine(backupsDir, $"{baseName}_{stamp}{ext}.bak");
            var suffix = 1;
            while (File.Exists(backupPath))
            {
                backupPath = Path.Combine(backupsDir, $"{baseName}_{stamp}_{suffix++}{ext}.bak");
            }

            File.Copy(destFile, backupPath, overwrite: false);
            File.Copy(srcFile, destFile, overwrite: true);
            updatedCount++;
        }

        return updatedCount;
    }

    private static bool FilesHaveIdenticalContent(string firstPath, string secondPath)
    {
        var firstInfo = new FileInfo(firstPath);
        var secondInfo = new FileInfo(secondPath);
        if (firstInfo.Length != secondInfo.Length)
        {
            return false;
        }

        using var firstStream = File.OpenRead(firstPath);
        using var secondStream = File.OpenRead(secondPath);
        var firstHash = SHA256.HashData(firstStream);
        var secondHash = SHA256.HashData(secondStream);
        return firstHash.AsSpan().SequenceEqual(secondHash);
    }

    private void SyncBundledDocsIfMissing()
    {
        var bundledDocsDir = Path.Combine(AppContext.BaseDirectory, "Docs");
        if (!Directory.Exists(bundledDocsDir)) return;

        var targetDocsDir = Path.Combine(WorkspaceRoot, "Docs");
        Directory.CreateDirectory(targetDocsDir);
        foreach (var srcFile in Directory.GetFiles(bundledDocsDir, "*.*", SearchOption.AllDirectories))
        {
            var relPath = Path.GetRelativePath(bundledDocsDir, srcFile);
            var destFile = Path.Combine(targetDocsDir, relPath);
            var destParent = Path.GetDirectoryName(destFile);
            if (!string.IsNullOrWhiteSpace(destParent))
            {
                Directory.CreateDirectory(destParent);
            }
            if (!File.Exists(destFile))
            {
                File.Copy(srcFile, destFile, overwrite: false);
            }
        }
    }

    public static int NormalizeCopilotAgentSteps(int value)
    {
        return value <= 0
            ? DefaultMaxCopilotAgentSteps
            : Math.Clamp(value, MinCopilotAgentSteps, MaxCopilotAgentStepsLimit);
    }

    public static int NormalizeSdResolution(int size)
    {
        if (size <= 0)
        {
            return 1024;
        }

        var clamped = Math.Clamp(size, 256, 2048);
        return Math.Clamp((int)Math.Round(clamped / 64.0) * 64, 256, 2048);
    }

    public static int NormalizeSdSteps(int steps)
    {
        return steps <= 0
            ? 20
            : Math.Clamp(steps, 1, 80);
    }

    public static int NormalizeI23dTimeoutSeconds(int seconds)
    {
        return seconds <= 0
            ? DefaultI23dTimeoutSeconds
            : Math.Clamp(seconds, MinI23dTimeoutSeconds, MaxI23dTimeoutSecondsLimit);
    }

    public static int NormalizeI23dSeedCount(int count)
    {
        return count <= 0
            ? DefaultI23dSeedCount
            : Math.Clamp(count, MinI23dSeedCount, MaxI23dSeedCountLimit);
    }

    public void NormalizeCopilotSettings()
    {
        MaxCopilotAgentSteps = NormalizeCopilotAgentSteps(MaxCopilotAgentSteps);
        LocalSdDefaultSize = NormalizeSdResolution(LocalSdDefaultSize);
        LocalSdSteps = NormalizeSdSteps(LocalSdSteps);
        I23dTimeoutSeconds = NormalizeI23dTimeoutSeconds(I23dTimeoutSeconds);
        I23dDefaultSeedCount = NormalizeI23dSeedCount(I23dDefaultSeedCount);
    }

    public AppSettings Clone()
    {
        var json = JsonSerializer.Serialize(this, JsonOptions);
        return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
    }

    public static string GetDefaultSettingsFilePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "Universal3DHub", "settings.json");
    }

    public static AppSettings Load(string? filePath = null)
    {
        var target = filePath ?? GetDefaultSettingsFilePath();
        if (!File.Exists(target))
        {
            var defaults = new AppSettings();
            defaults.ResolveBoneMappingDefault();
            defaults.NormalizeCopilotSettings();
            return defaults;
        }

        try
        {
            var json = File.ReadAllText(target);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            loaded.ResolveBoneMappingDefault();
            loaded.NormalizeCopilotSettings();
            return loaded;
        }
        catch
        {
            var fallback = new AppSettings();
            fallback.ResolveBoneMappingDefault();
            fallback.NormalizeCopilotSettings();
            return fallback;
        }
    }

    public void Save(string? filePath = null)
    {
        NormalizeCopilotSettings();

        var target = filePath ?? GetDefaultSettingsFilePath();
        var dir = Path.GetDirectoryName(target);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(this, JsonOptions);
        File.WriteAllText(target, json);
    }

    private void ResolveBoneMappingDefault()
    {
        if (!string.IsNullOrWhiteSpace(BoneMappingFilePath) && File.Exists(BoneMappingFilePath))
        {
            return;
        }

        var localCandidate = Path.Combine(AppContext.BaseDirectory, "bone_mapping.json");
        if (File.Exists(localCandidate))
        {
            BoneMappingFilePath = localCandidate;
            return;
        }

        var workspaceCandidate = Path.Combine(WorkspaceRoot, "bone_mapping.json");
        if (File.Exists(workspaceCandidate))
        {
            BoneMappingFilePath = workspaceCandidate;
        }
    }
}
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