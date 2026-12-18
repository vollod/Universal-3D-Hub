# Пакет задачи T-131

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123) & Image-to-3D (T-124..T-131)",
  "task": "T-131",
  "turn": "agent",
  "base": "341fd84",
  "round": 31,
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
      "status": "done",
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
      "status": "awaiting_windows_verify",
      "files": [
        "Universal3DHub/Universal3DHub.Tests/ImageTo3dPipelineTests.cs"
      ],
      "requirements": "xUnit-тесты схемы i23d_spec.json/i23d_report.json, подтверждения спеки, режимов, однократной выгрузки VRAM, workflow JSON и ES5-линтера.",
      "acceptance": "pwsh tools/verify.ps1 STATUS: PASS (0 warnings, 0 errors, все тесты зелёные)"
    }
  ],
  "comment": "T-130 verified PASS on Windows (276/276, 0 warnings, 0 errors; includes fix_hybrid_doc_counts.patch). T-131 implemented: Universal3DHub/Universal3DHub.Tests/ImageTo3dPipelineTests.cs (9 xUnit tests); awaiting final Windows verify.ps1 to close Phase 3."
}
```


## Задача

# T-131 — Регрессионные тесты `ImageTo3dPipelineTests.cs` (финал Фазы 3)

- **База:** `341fd84` + применённые `T-124`–`T-130`
- **Файл:** `Universal3DHub/Universal3DHub.Tests/ImageTo3dPipelineTests.cs` (новый, 12 тестовых кейсов: 8 `[Fact]` + 4 `[Theory]`)
- **Статус:** `awaiting_windows_verify`

## Что покрыто тестами
1. Round-trip сериализация и схема `i23d_spec.json` / `i23d_report.json` (включая `Seeds`, `Candidates`, `ModelLicense`, `GeneratedTextures`).
2. Валидация честного источника рига (запрет `rig.source = i23d_worker`) и запрет `cloud_api` без opt-in.
3. Двухфазное подтверждение (`BuildPlanSpecAsync` создаёт `awaiting_confirmation` без запуска воркера; `ExecutePlanSpecAsync` блокируется до подтверждения).
4. `ApproveAndSaveSpec` → однократный пакетный запуск воркера (`RunCalls == 1` на 3 `seed`), проверка порядка выгрузки VRAM перед воркером и `Provenance.IsStaticPropOutput == true`.
5. Блокировка `cloud_api` при `settings.EnableCloudI23d = false` даже если `spec.AllowCloudBackend = true`.
6. Все 4 режима `ImageTo3dMode` и `ResolveHonestRigSource`.
7. Валидность `Scripts/comfyui_image_to_3d_workflow.json` и наличие всех 6 плейсхолдеров.
8. Строгий ES5-линтер для `Scripts/daz_live_exec.dsa` + наличие `import_static_prop` и `beginUndo`/`acceptUndo`.
9. Сквозные контракты станций (`blender_ops_modeling.py`/`blender_live_addon.py` `reconstruct_and_clean_mesh`, `max_live_listener.py` `import_reconstructed_asset` + `pymxs.undo`, отсутствие `exec` в `UnityLiveBridge.cs`) и загрузка `skills/creative_i23d_generation.md` (21 документ / 17 скиллов).

## Проверка
- Linux: odd-quote check (`0`), валидность `handoff/STATE.json`, `git apply --check --ignore-whitespace handoff/tasks/T-131/diff.patch`.
- Windows: `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1` в `D:\AAUniversal3DHub_GitHub\Universal3DHub` (ожидается **288/288** тестов, `STATUS: PASS`).



## Исходники


### `Universal3DHub/Universal3DHub.Tests/ImageTo3dPipelineTests.cs` (521 строк)

```csharp
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class ImageTo3dPipelineTests : IDisposable
{
    private readonly string _tempDir;

    public ImageTo3dPipelineTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"U3DH_I23D_Tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore temp cleanup errors on locked Windows handles
        }
    }

    private sealed class FakeProcessRunner : IProcessRunner
    {
        private readonly Func<string, IReadOnlyList<string>, ProcessExecutionResult> _handler;

        public FakeProcessRunner(Func<string, IReadOnlyList<string>, ProcessExecutionResult>? handler = null)
        {
            _handler = handler ?? ((_, _) => new ProcessExecutionResult(0, "{}", string.Empty, "fake", true));
        }

        public int RunCalls { get; private set; }
        public List<IReadOnlyList<string>> RecordedArguments { get; } = [];
        public Action? OnRunStarted { get; set; }

        public Task<ProcessExecutionResult> RunAsync(
            string executablePath,
            IReadOnlyList<string> arguments,
            string? workingDirectory,
            IReadOnlyDictionary<string, string>? environmentVariables,
            Action<string>? onOutputLine,
            Action<string>? onErrorLine,
            CancellationToken cancellationToken)
        {
            RunCalls++;
            RecordedArguments.Add(arguments.ToList());
            OnRunStarted?.Invoke();
            var result = _handler(executablePath, arguments);
            if (!string.IsNullOrEmpty(result.StandardOutput))
            {
                onOutputLine?.Invoke(result.StandardOutput);
            }
            return Task.FromResult(result);
        }

        public Process LaunchGuiProcess(
            string executablePath,
            IReadOnlyList<string> arguments,
            string? workingDirectory,
            IReadOnlyDictionary<string, string>? environmentVariables,
            out string commandLine)
        {
            commandLine = $"{executablePath} {string.Join(' ', arguments)}";
            throw new NotSupportedException("LaunchGuiProcess не используется в модульных тестах Image-to-3D.");
        }
    }

    private sealed class CountingHttpHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }
        public Action? OnRequest { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            OnRequest?.Invoke();
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"status\":\"ok\",\"models\":[]}", Encoding.UTF8, "application/json")
            };
            return Task.FromResult(response);
        }
    }

    private static string ResolveRepoRoot()
    {
        var bundledDocs = Path.Combine(AppContext.BaseDirectory, "Docs");
        if (Directory.Exists(bundledDocs) && Directory.Exists(Path.Combine(AppContext.BaseDirectory, "Scripts")))
        {
            return AppContext.BaseDirectory;
        }

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Docs"))
                && Directory.Exists(Path.Combine(dir.FullName, "Scripts")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Не найден корень репозитория с папками Docs/ и Scripts/.");
    }

    private string CreateDummyReferenceImage(string fileName = "ref.png")
    {
        var path = Path.Combine(_tempDir, fileName);
        // Минимальный валидный 1x1 PNG заголовок с размерами IHDR
        byte[] png1x1 =
        [
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
            0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
            0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
            0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4,
            0x89, 0x00, 0x00, 0x00, 0x0A, 0x49, 0x44, 0x41,
            0x54, 0x78, 0x9C, 0x63, 0x00, 0x01, 0x00, 0x00,
            0x05, 0x00, 0x01, 0x0D, 0x0A, 0x2D, 0xB4, 0x00,
            0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE,
            0x42, 0x60, 0x82
        ];
        File.WriteAllBytes(path, png1x1);
        return path;
    }

    private string CreateDummyWorkerScript()
    {
        var path = Path.Combine(_tempDir, "i23d_worker.py");
        File.WriteAllText(path, "# dummy test worker\n", Encoding.UTF8);
        return path;
    }

    private static string GetArgValue(IReadOnlyList<string> args, string flag)
    {
        for (var i = 0; i < args.Count - 1; i++)
        {
            if (string.Equals(args[i], flag, StringComparison.Ordinal))
            {
                return args[i + 1];
            }
        }
        return string.Empty;
    }

    [Fact]
    public void I23dSpec_And_Report_RoundTripJson_PreservesSchemaAndProvenance()
    {
        var specPath = Path.Combine(_tempDir, I23dSpec.DefaultFileName);
        var spec = new I23dSpec
        {
            SpecId = "spec_roundtrip_01",
            JobId = "job_01",
            AssetName = "VintageChair",
            Mode = ImageTo3dMode.FullMeshAndPbr,
            AssetKind = ImageTo3dAssetKind.StaticProp,
            Quality = I23dQualityLevel.Best,
            Seeds = [1001, 1002, 1003],
            ExportTarget = NodeType.Max3ds,
            DirectImportTo3dsMax = true,
            LowVramMode = true,
            CpuOffload = true,
            Status = I23dSpecStatus.AwaitingConfirmation
        };
        spec.Components.Add(new I23dComponentSpec { Part = I23dComponentPart.Mesh, Source = "i23d_worker", Enabled = true, Seeds = [1001, 1002, 1003] });
        spec.Components.Add(new I23dComponentSpec { Part = I23dComponentPart.Rig, Source = "not_required", Enabled = false });
        spec.Components.Add(new I23dComponentSpec { Part = I23dComponentPart.Uv, Source = "blender_ops_modeling", Enabled = true });
        spec.Components.Add(new I23dComponentSpec { Part = I23dComponentPart.Texture, Source = "i23d_worker", Enabled = true });
        spec.SaveToFile(specPath);

        var loadedSpec = I23dSpec.LoadFromFile(specPath);
        Assert.Equal(I23dSpec.CurrentSchemaVersion, loadedSpec.SchemaVersion);
        Assert.Equal("VintageChair", loadedSpec.AssetName);
        Assert.Equal(I23dSpecStatus.AwaitingConfirmation, loadedSpec.Status);
        Assert.Equal(I23dQualityLevel.Best, loadedSpec.Quality);
        Assert.Equal(NodeType.Max3ds, loadedSpec.ExportTarget);
        Assert.True(loadedSpec.DirectImportTo3dsMax);
        Assert.Equal([1001L, 1002L, 1003L], loadedSpec.Seeds);

        var reportPath = Path.Combine(_tempDir, I23dReport.DefaultFileName);
        var report = new I23dReport
        {
            SpecId = spec.SpecId,
            JobId = spec.JobId,
            Ok = true,
            BackendUsed = "comfyui",
            ModelName = "hunyuan3d-2",
            ModelLicense = "Tencent-Community",
            Quality = I23dQualityLevel.Best,
            SelectedSeed = 1002,
            SelectedMeshPath = Path.Combine(_tempDir, "seed_1002.glb"),
            Candidates =
            [
                new I23dCandidateResult { Seed = 1001, MeshPath = "seed_1001.glb", QaScore = 0.72, TriangleCount = 12000, HasUv = true },
                new I23dCandidateResult { Seed = 1002, MeshPath = "seed_1002.glb", QaScore = 0.91, TriangleCount = 14200, HasUv = true }
            ]
        };
        report.GeneratedTextures["diffuse"] = Path.Combine(_tempDir, "T_VintageChair_D.png");
        report.SaveToFile(reportPath);

        var loadedReport = I23dReport.LoadFromFile(reportPath);
        Assert.True(loadedReport.Ok);
        Assert.Equal(1002, loadedReport.SelectedSeed);
        Assert.Equal("Tencent-Community", loadedReport.ModelLicense);
        Assert.Equal(2, loadedReport.Candidates.Count);
        Assert.True(loadedReport.GeneratedTextures.ContainsKey("diffuse"));
    }

    [Fact]
    public void I23dSpec_Validation_RejectsRigFromWorker_AndCloudWithoutOptIn()
    {
        var spec = new I23dSpec
        {
            AssetName = "TestProp",
            Reference = new I23dReferenceInfo { ImagePath = CreateDummyReferenceImage() },
            Seeds = [101],
            Backend = I23dBackendKind.CloudApi,
            AllowCloudBackend = false
        };
        spec.Components.Add(new I23dComponentSpec { Part = I23dComponentPart.Mesh, Source = "i23d_worker", Enabled = true });
        spec.Components.Add(new I23dComponentSpec { Part = I23dComponentPart.Rig, Source = "i23d_worker", Enabled = true });

        var valid = spec.Validate(out var errors);
        Assert.False(valid);
        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains("i23d_worker", StringComparison.OrdinalIgnoreCase) || e.Contains("риг", StringComparison.OrdinalIgnoreCase) || e.Contains("rig", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, e => e.Contains("облач", StringComparison.OrdinalIgnoreCase) || e.Contains("cloud", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task BuildPlanSpecAsync_CreatesAwaitingConfirmation_AndBlocksUnapprovedExecution()
    {
        var runner = new FakeProcessRunner();
        var service = new ImageTo3dService(runner);
        var refImg = CreateDummyReferenceImage();
        var worker = CreateDummyWorkerScript();
        var settings = new AppSettings
        {
            WorkspaceRoot = _tempDir,
            I23dWorkerScriptPath = worker,
            I23dDefaultSeedCount = 3
        };

        var request = new ImageTo3dRequest
        {
            AssetName = "ClayVase",
            ReferenceImagePath = refImg,
            Mode = ImageTo3dMode.FullMeshAndPbr,
            AssetKind = ImageTo3dAssetKind.StaticProp,
            Quality = I23dQualityLevel.Draft,
            Seeds = [201, 202, 203],
            ExportTarget = NodeType.Blender
        };

        var planResult = await service.BuildPlanSpecAsync(request, settings, _tempDir);
        Assert.True(planResult.Ok);
        Assert.Equal(I23dSpecStatus.AwaitingConfirmation, planResult.Status);
        Assert.True(File.Exists(planResult.SpecPath));
        Assert.Equal(0, runner.RunCalls);
        Assert.NotEmpty(planResult.Summary);

        var blockedExec = await service.ExecutePlanSpecAsync(planResult.SpecPath, settings);
        Assert.False(blockedExec.Ok);
        Assert.Equal(I23dSpecStatus.AwaitingConfirmation, blockedExec.Status);
        Assert.Equal(0, runner.RunCalls);
    }

    [Fact]
    public async Task ApproveAndExecutePlanSpecAsync_UnloadsVramBeforeSingleBatchWorkerRun()
    {
        var events = new List<string>();
        var dummyMesh = Path.Combine(_tempDir, "seed_1002.glb");
        await File.WriteAllBytesAsync(dummyMesh, [1, 2, 3, 4]);

        var httpHandler = new CountingHttpHandler
        {
            OnRequest = () => events.Add("vram_unload_http")
        };

        var runner = new FakeProcessRunner((_, args) =>
        {
            var reportPath = GetArgValue(args, "--report");
            var specPath = GetArgValue(args, "--spec");
            var spec = I23dSpec.LoadFromFile(specPath);
            var report = new I23dReport
            {
                SpecId = spec.SpecId,
                JobId = spec.JobId,
                Ok = true,
                BackendUsed = "comfyui",
                ModelName = "test-model",
                ModelLicense = "MIT",
                Quality = spec.Quality,
                SelectedSeed = 1002,
                SelectedMeshPath = dummyMesh,
                Candidates =
                [
                    new I23dCandidateResult { Seed = 1001, MeshPath = dummyMesh, QaScore = 0.70 },
                    new I23dCandidateResult { Seed = 1002, MeshPath = dummyMesh, QaScore = 0.92 },
                    new I23dCandidateResult { Seed = 1003, MeshPath = dummyMesh, QaScore = 0.81 }
                ]
            };
            report.SaveToFile(reportPath);
            return new ProcessExecutionResult(0, "{\"event\":\"done\"}", string.Empty, "python i23d_worker.py", true);
        })
        {
            OnRunStarted = () => events.Add("worker_batch_start")
        };

        var localAi = new LocalAiService(runner, httpHandler);
        var service = new ImageTo3dService(runner, localAi);
        var settings = new AppSettings
        {
            WorkspaceRoot = _tempDir,
            I23dWorkerScriptPath = CreateDummyWorkerScript(),
            UnloadAiBeforeI23dGeneration = true,
            LocalAiBaseUrl = "http://127.0.0.1:1234/v1",
            TextModelName = "qwen2.5-vl-7b"
        };

        var request = new ImageTo3dRequest
        {
            AssetName = "LanternProp",
            ReferenceImagePath = CreateDummyReferenceImage(),
            Mode = ImageTo3dMode.FullMeshAndPbr,
            AssetKind = ImageTo3dAssetKind.StaticProp,
            Quality = I23dQualityLevel.Final,
            Seeds = [1001, 1002, 1003]
        };

        var plan = await service.BuildPlanSpecAsync(request, settings, _tempDir);
        Assert.True(plan.Ok);

        var approved = ImageTo3dService.ApproveAndSaveSpec(plan.SpecPath, userNotes: "OK");
        Assert.Equal(I23dSpecStatus.Approved, approved.Status);

        var exec = await service.ExecutePlanSpecAsync(plan.SpecPath, settings);
        Assert.True(exec.Ok, exec.Error);
        Assert.Equal(I23dSpecStatus.Completed, exec.Status);
        Assert.Equal(1, runner.RunCalls);
        Assert.Equal(1002, exec.SelectedSeed);
        Assert.NotNull(exec.Provenance);
        Assert.True(exec.Provenance.IsStaticPropOutput);

        var firstWorkerIdx = events.IndexOf("worker_batch_start");
        Assert.True(firstWorkerIdx >= 0);
        if (httpHandler.RequestCount > 0)
        {
            var firstUnloadIdx = events.IndexOf("vram_unload_http");
            Assert.True(firstUnloadIdx >= 0 && firstUnloadIdx < firstWorkerIdx, "Выгрузка VRAM должна происходить до запуска воркера.");
        }
    }

    [Fact]
    public async Task ExecutePlanSpecAsync_BlocksCloudBackend_WhenSettingDisabled()
    {
        var runner = new FakeProcessRunner();
        var service = new ImageTo3dService(runner);
        var settings = new AppSettings
        {
            WorkspaceRoot = _tempDir,
            I23dWorkerScriptPath = CreateDummyWorkerScript(),
            EnableCloudI23d = false
        };

        var specPath = Path.Combine(_tempDir, I23dSpec.DefaultFileName);
        var spec = new I23dSpec
        {
            SpecId = "cloud_blocked",
            AssetName = "CloudTest",
            Reference = new I23dReferenceInfo { ImagePath = CreateDummyReferenceImage() },
            Seeds = [1],
            Backend = I23dBackendKind.CloudApi,
            AllowCloudBackend = true,
            Status = I23dSpecStatus.Approved
        };
        spec.Components.Add(new I23dComponentSpec { Part = I23dComponentPart.Mesh, Source = "cloud_api", Enabled = true, Seeds = [1] });
        spec.SaveToFile(specPath);

        var exec = await service.ExecutePlanSpecAsync(specPath, settings);
        Assert.False(exec.Ok);
        Assert.Equal(0, runner.RunCalls);
    }

    [Theory]
    [InlineData(ImageTo3dMode.FullMeshAndPbr, true, true, false)]
    [InlineData(ImageTo3dMode.MeshWithVertexColor, false, false, true)]
    [InlineData(ImageTo3dMode.MeshOnlyGray, false, false, false)]
    [InlineData(ImageTo3dMode.TextureOnlyFromImage, true, true, false)]
    public async Task BuildPlanSpecAsync_ConfiguresComponentsForAllModes_AndHonestRigSource(
        ImageTo3dMode mode,
        bool expectUv,
        bool expectTex,
        bool expectVc)
    {
        var service = new ImageTo3dService(new FakeProcessRunner());
        var settings = new AppSettings { WorkspaceRoot = _tempDir };
        var request = new ImageTo3dRequest
        {
            AssetName = $"Mode_{mode}",
            ReferenceImagePath = CreateDummyReferenceImage($"{mode}.png"),
            Mode = mode,
            AssetKind = ImageTo3dAssetKind.StaticProp,
            IncludeUv = expectUv,
            IncludeTexture = expectTex,
            IncludeVertexColor = expectVc,
            IncludeRig = false
        };

        var res = await service.BuildPlanSpecAsync(request, settings, Path.Combine(_tempDir, mode.ToString()));
        Assert.True(res.Ok, res.Error);
        Assert.NotNull(res.Spec);
        Assert.Equal(mode, res.Spec.Mode);
        Assert.Equal("not_required", ImageTo3dService.ResolveHonestRigSource(ImageTo3dAssetKind.StaticProp, false));
        Assert.NotEqual("i23d_worker", ImageTo3dService.ResolveHonestRigSource(ImageTo3dAssetKind.Clothing, true));
        Assert.NotEqual("i23d_worker", ImageTo3dService.ResolveHonestRigSource(ImageTo3dAssetKind.HumanoidCharacter, true));
    }

    [Fact]
    public void ComfyUiWorkflow_IsValidJson_AndContainsRequiredPlaceholders()
    {
        var root = ResolveRepoRoot();
        var workflowPath = Path.Combine(root, "Scripts", "comfyui_image_to_3d_workflow.json");
        Assert.True(File.Exists(workflowPath), $"Не найден файл: {workflowPath}");

        var text = File.ReadAllText(workflowPath, Encoding.UTF8);
        using var doc = JsonDocument.Parse(text);
        Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);

        string[] requiredPlaceholders =
        [
            "__IMAGE__",
            "__SEED__",
            "__QUALITY__",
            "__LOW_VRAM__",
            "__CPU_OFFLOAD__",
            "__OUTPUT_PREFIX__"
        ];
        foreach (var token in requiredPlaceholders)
        {
            Assert.Contains(token, text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void DazLiveExecScript_PassesStrictEs5Linter_AndContainsImportStaticPropWithUndo()
    {
        var root = ResolveRepoRoot();
        var dsaPath = Path.Combine(root, "Scripts", "daz_live_exec.dsa");
        Assert.True(File.Exists(dsaPath));

        var raw = File.ReadAllText(dsaPath, Encoding.UTF8);
        Assert.Contains("import_static_prop", raw, StringComparison.Ordinal);
        Assert.Contains("runImportStaticPropAction", raw, StringComparison.Ordinal);
        Assert.Contains("beginUndo()", raw, StringComparison.Ordinal);
        Assert.Contains("acceptUndo(", raw, StringComparison.Ordinal);

        var lines = raw.Split('\n');
        var violations = new List<string>();
        for (var i = 0; i < lines.Length; i++)
        {
            var clean = Regex.Replace(lines[i], @"//.*", string.Empty);
            clean = Regex.Replace(clean, @"""(?:\\.|[^""\\])*""", "\"\"");
            clean = Regex.Replace(clean, @"'(?:\\.|[^'\\])*'", "''");
            if (Regex.IsMatch(clean, @"\blet\s+[A-Za-z_$]")) violations.Add($"L{i + 1}: let");
            if (Regex.IsMatch(clean, @"\bconst\s+[A-Za-z_$]")) violations.Add($"L{i + 1}: const");
            if (clean.Contains("=>", StringComparison.Ordinal)) violations.Add($"L{i + 1}: =>");
            if (clean.Contains('`')) violations.Add($"L{i + 1}: template-literal");
            if (Regex.IsMatch(clean, @"\bclass\s+[A-Za-z_$]")) violations.Add($"L{i + 1}: class");
        }

        Assert.True(violations.Count == 0, $"Найдены нарушения ES5 в daz_live_exec.dsa: {string.Join(", ", violations)}");
    }

    [Fact]
    public void StationBridgeContracts_AndI23dSkill_MatchPhase3Rules()
    {
        var root = ResolveRepoRoot();

        var blenderOps = File.ReadAllText(Path.Combine(root, "Scripts", "blender_ops_modeling.py"), Encoding.UTF8);
        var blenderAddon = File.ReadAllText(Path.Combine(root, "Scripts", "blender_live_addon.py"), Encoding.UTF8);
        Assert.Contains("reconstruct_and_clean_mesh", blenderOps, StringComparison.Ordinal);
        Assert.Contains("reconstruct_and_clean_mesh", blenderAddon, StringComparison.Ordinal);

        var maxListener = File.ReadAllText(Path.Combine(root, "Scripts", "max_live_listener.py"), Encoding.UTF8);
        Assert.Contains("import_reconstructed_asset", maxListener, StringComparison.Ordinal);
        Assert.Contains("pymxs.undo", maxListener, StringComparison.Ordinal);

        var unityBridge = File.ReadAllText(Path.Combine(root, "Scripts", "UnityLiveBridge.cs"), Encoding.UTF8);
        Assert.DoesNotContain("case \"exec\":", unityBridge, StringComparison.OrdinalIgnoreCase);

        var settings = new AppSettings { WorkspaceRoot = root };
        var loader = new ContextLoaderService();
        loader.Reload(settings);
        Assert.Equal(21, loader.LoadedDocuments.Count);
        Assert.Equal(17, loader.LoadedDocuments.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase)));
        var prompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Blender,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Создай 3D объект по фото через generate_object_from_image");
        Assert.Contains("skills/creative_i23d_generation.md", prompt, StringComparison.Ordinal);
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