# Очередь задач — Выравнивание возможностей 6 станций (`T-101`–`T-123`)

> **Статус очереди:** **`T-101`–`T-131`** полностью закрыты — **Фаза 3 завершена** (`verify.ps1 STATUS: PASS`, `288/288` тестов, 0 предупреждений, 0 ошибок) (`turn = "agent"` в `handoff/STATE.json`).
> **История предыдущих этапов:** перенесена в `CHANGELOG.md` (`T-001`–`T-019b` + `T-009`: `200/200 PASS`; `AnimationSolverService` `T-020`–`T-026`: `249/249 PASS`).

## Правила работы

- Начинать сессию строго с чтения `AGENTS.md` и `handoff/STATE.json`.
- Выполнять **1–2 атомарных шага за раз** (максимум 1–2 файла кода за шаг).
- Соблюдать ограничения движков: **строго ES5** в `Scripts/*.dsa` (никаких `let`, `const`, `=>`, шаблонных строк `` `...` ``), обязательный `undo` во всех 3D-редакторах (`beginUndo`/`acceptUndo`, `pymxs.undo`, `ScopedEditorTransaction`, `Undo`), корректные оси координат каждой станции.
- После шага обновить `handoff/STATE.json` (`turn` остаётся `"agent"` или `"gemini"`), прогнать `dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64`, `dotnet test Universal3DHub/Universal3DHub.sln -c Release` (и `pwsh tools/verify.ps1`).

## Фаза 1 — Базовое выравнивание 6 станций (`T-101`–`T-109`)

| ID | Название | Статус | Целевые файлы | Критерий приёмки |
|---|---|---|---|---|
| **T-101** | DAZ Studio: `export_fbx` и расширенный `inspect_scene` | `done` | `Scripts/daz_live_exec.dsa` | Закрыто (`verify.ps1 STATUS: PASS`, `250/250` тестов) |
| **T-102** | 3ds Max: `capture_qa_views` (4 ракурса в PNG) | `done` | `Scripts/max_live_listener.py` | Закрыто (`verify.ps1 STATUS: PASS`, `250/250` тестов) |
| **T-103** | Unreal Engine 5: `export_fbx` и `capture_qa_views` | `done` | `Scripts/ue5_live_bridge.py` | Закрыто (`verify.ps1 STATUS: PASS`, `250/250` тестов) |
| **T-104** | Unity Editor: `capture_qa_views`, `export_fbx` и `validate_unity_asset` | `done` | `Scripts/UnityLiveBridge.cs` | Закрыто (`verify.ps1 STATUS: PASS`, `250/250` тестов, без `exec`) |
| **T-105** | C# Матрица `StationCapabilities` и fallback через Blender headless | `done` | `Models/StationCapabilities.cs`, `Services/LiveBridgeService.cs` | Закрыто (`verify.ps1 STATUS: PASS`, `250/250` тестов) |
| **T-106** | C# Конвейер `prepare_modkit_package` и `modkit_qa_report.json` | `done` | `Services/Nodes/ModKitAdapter.cs` (`handoff/tasks/T-106/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `250/250` тестов) |
| **T-107** | Интеграция в `AiCopilotViewModel` и `ContextLoaderService` | `done` | `ViewModels/AiCopilotViewModel.cs`, `Services/ContextLoaderService.cs` (`handoff/tasks/T-107/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `250/250` тестов) |
| **T-108** | Обновление `AGENTS.md` и скиллов `Docs/skills/*` | `done` | `AGENTS.md`, `Docs/skills/{ue5_rigging_and_materials,unity_humanoid_and_urp,modkit_qa_and_textures}.md` (`handoff/tasks/T-108/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `250/250` тестов) |
| **T-109** | Юнит-тесты `StationCapabilities`, ModKit QA и ES5-линтер | `done` | `Universal3DHub.Tests/{StationCapabilitiesAndModKitTests,DazScriptEs5LinterTests}.cs` (`handoff/tasks/T-109/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `264/264` тестов, 0 предупреждений) |

## Фаза 2 — Полный паритет материалов, анимаций, чекпоинтов и QA (`T-110`–`T-123`)

| ID | Название | Статус | Целевые файлы | Критерий приёмки |
|---|---|---|---|---|
| **T-110** | DAZ Studio: `preflight_export` и `detect_generation` | `done` | `Scripts/daz_live_exec.dsa` (`handoff/tasks/T-110/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `264/264` тестов, ES5-линтер OK) |
| **T-111** | DAZ Studio: `extract_materials_spec` (Iray → JSON) | `done` | `Scripts/daz_live_exec.dsa` (`handoff/tasks/T-111/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `264/264` тестов, ES5-линтер OK) |
| **T-112** | Blender: единый пресетный `export_fbx` под 6 станций | `done` | `Scripts/blender_live_addon.py` (`handoff/tasks/T-112/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `264/264` тестов, `py_compile` OK) |
| **T-113** | Blender: `generate_collision_ucx` и `generate_lods` | `done` | `Scripts/blender_ops_modeling.py`, `Scripts/blender_live_addon.py` (`handoff/tasks/T-113/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `264/264` тестов, `py_compile` OK) |
| **T-114** | 3ds Max: `apply_materials_spec` и `extract_materials_spec` | `done` | `Scripts/max_live_listener.py` (`handoff/tasks/T-114/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `264/264` тестов, `py_compile` OK) |
| **T-115** | 3ds Max: `validate_scene_qa` и модификаторы сцены | `done` | `Scripts/max_live_listener.py` (`handoff/tasks/T-115/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `264/264` тестов, 0 предупреждений, `py_compile` OK) |
| **T-116** | UE5: `import_animation_fbx` и авто-флаги текстур/масок | `done` | `Scripts/ue5_live_bridge.py` (`handoff/tasks/T-116/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `264/264` тестов, 0 предупреждений, `py_compile` OK) |
| **T-117** | UE5: `validate_ue5_asset` и `extract_materials_spec` | `done` | `Scripts/ue5_live_bridge.py` (`handoff/tasks/T-117/diff.patch`) | Проверка `PhysicsAsset`, `UV1`, пустых слотов/перебора слотов + выгрузка параметров `MaterialInstance` в `materials_spec.json` |
| **T-118** | Unity: Humanoid remapping, `import_animation_clip`, Prefab и волосы/кожа | `done` | `Scripts/UnityLiveBridge.cs` (`handoff/tasks/T-118/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `264/264` тестов, 0 предупреждений, без `exec`) |
| **T-119** | C# Сквозной конвертер `MaterialSpecBridgeService` | `done` | `Services/TexturePipelineService.cs`, `Services/LiveBridgeService.cs` (`handoff/tasks/T-119/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `264/264` тестов, 0 предупреждений) |
| **T-120** | C# `AssetProvenance` и чекпоинты `save_checkpoint`/`restore_checkpoint` | `done` | `Models/PipelineManifest.cs`, `Services/LiveBridgeService.cs` (`handoff/tasks/T-120/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `264/264` тестов, 0 предупреждений) |
| **T-121** | C# Диспетчер VRAM-бюджета и progress/heartbeat долгих команд | `done` | `Services/LocalAiService.cs`, `Services/LiveBridgeService.cs` (`handoff/tasks/T-121/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `264/264` тестов, 0 предупреждений) |
| **T-122** | inZOI ModKit: сверка A-позы/роста/каблуков, дескрипторы и обратный разбор | `done` | `Services/Nodes/ModKitAdapter.cs`, `Scripts/blender_worker.py` (`handoff/tasks/T-122/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `264/264` тестов, `py_compile` OK) |
| **T-123** | Интеграция Фазы 2 в Копилот и регрессионные тесты | `done` | `ViewModels/AiCopilotViewModel.cs`, `Universal3DHub.Tests/CrossStationExtendedTests.cs` (`handoff/tasks/T-123/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, 0 предупреждений) |

## Фаза 3 — Двухфазная реконструкция по фото/скриншоту (`T-124`–`T-131`)

| ID | Название | Статус | Целевые файлы | Критерий приёмки |
|---|---|---|---|---|
| **T-124** | Контракты `ImageTo3dModels.cs` и настройки в `AppSettings.cs` | `done` | `Models/ImageTo3dModels.cs`, `Models/AppSettings.cs` (`handoff/tasks/T-124/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `276/276` тестов, 0 предупреждений) |
| **T-125** | CLI-воркер `i23d_worker.py`, workflow и `ImageTo3dService.cs` | `done` | `Scripts/i23d_worker.py`, `Services/ImageTo3dService.cs`, `Scripts/comfyui_image_to_3d_workflow.json`, `AGENTS.md` (`handoff/tasks/T-125/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `276/276` тестов, `py_compile` OK) |
| **T-126** | Blender: `reconstruct_and_clean_mesh` | `done` | `Scripts/blender_ops_modeling.py`, `Scripts/blender_live_addon.py` (`handoff/tasks/T-126/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `276/276` тестов, 0 предупреждений) |
| **T-127** | 3ds Max: `import_reconstructed_asset` | `done` | `Scripts/max_live_listener.py` (`handoff/tasks/T-127/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `276/276` тестов, 0 предупреждений) |
| **T-128** | `GenerateObjectFromImageAsync`, DAZ пропс и лицензии в `README.md` | `done` | `Services/LiveBridgeService.cs`, `Scripts/daz_live_exec.dsa`, `README.md` (`handoff/tasks/T-128/diff.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `276/276` тестов, 0 предупреждений) |
| **T-129** | Двухфазный UI/инструмент `generate_object_from_image` в Копилоте | `done` | `ViewModels/AiCopilotViewModel.cs`, `Views/AiCopilotView.xaml`, `Views/AiCopilotView.xaml.cs` (`handoff/tasks/T-129/diff.patch`, `fix_newlines.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `276/276` тестов, 0 предупреждений) |
| **T-130** | Скилл `creative_i23d_generation.md` и обновление счётчика базы знаний | `done` | `Docs/skills/creative_i23d_generation.md`, `Services/ContextLoaderService.cs`, `ContextLoaderAndCopilotTests.cs`, `HybridCreatureSpecTests.cs`, `AGENTS.md`, `README.md` (`handoff/tasks/T-130/diff.patch`, `fix_hybrid_doc_counts.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `276/276` тестов, 0 предупреждений) |
| **T-131** | Тесты `ImageTo3dPipelineTests.cs` | `done` | `Universal3DHub.Tests/ImageTo3dPipelineTests.cs` (`handoff/tasks/T-131/diff.patch`, `fix_using_xunit.patch`, `fix_settings_props.patch`) | Закрыто (`verify.ps1 STATUS: PASS`, `288/288` тестов, 0 предупреждений) |
