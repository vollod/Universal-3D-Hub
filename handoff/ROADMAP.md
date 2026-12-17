# Очередь задач — Выравнивание возможностей 6 станций (`T-101`–`T-123`)

> **Статус очереди:** активный шаг — **`T-115`** (`turn = "agent"` в `handoff/STATE.json`; `T-101`–`T-114` закрыты `264/264 PASS`).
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
| **T-115** | 3ds Max: `validate_scene_qa` и модификаторы сцены | `awaiting_windows_verify` | `Scripts/max_live_listener.py` (`handoff/tasks/T-115/diff.patch`) | Проверка `Skin <= 4`, `UV1`, `Reset XForm`, нормалей + безопасные actions (`ProOptimizer`, `Edit_Poly`, pivot `(0,0,0)`) с `pymxs.undo`; ждёт `verify.ps1` |
| **T-116** | UE5: `import_animation_fbx` и авто-флаги текстур/масок | `pending` | `Scripts/ue5_live_bridge.py` | Импорт анимации на `Skeleton` и автопереключение `sRGB=False` / `TC_Masks` / `TC_Normalmap` / `BLEND_Masked` в `ScopedEditorTransaction`; `py_compile` + `dotnet test` |
| **T-117** | UE5: `validate_ue5_asset` и `extract_materials_spec` | `pending` | `Scripts/ue5_live_bridge.py` | Проверка `PhysicsAsset`, `UV1`, пустых слотов и выгрузка параметров `MaterialInstance` в `materials_spec.json`; `py_compile` + `dotnet test` |
| **T-118** | Unity: Humanoid remapping, `import_animation_clip`, Prefab и волосы/кожа | `pending` | `Scripts/UnityLiveBridge.cs` | Без `exec`! Маппинг костей из `bone_mapping.json` в `HumanDescription`, клип анимации, Prefab с коллайдером/`LODGroup`, `Alpha Clip` + `Double-Sided`; `dotnet build` + `dotnet test` |
| **T-119** | C# Сквозной конвертер `MaterialSpecBridgeService` | `pending` | `Services/TexturePipelineService.cs`, `Services/LiveBridgeService.cs` | OpenGL↔DirectX Y-flip, `SpecGloss↔MetalRough`, упаковка/распаковка `_ORM` ↔ Unity `_MaskMap` между любыми станциями; `dotnet build` + `dotnet test` |
| **T-120** | C# `AssetProvenance` и чекпоинты `save_checkpoint`/`restore_checkpoint` | `pending` | `Models/PipelineManifest.cs`, `Services/LiveBridgeService.cs` | История происхождения ассета (оси, масштаб, нормали, запечённые морфы) и единый откат сцены на 6 станциях; `dotnet build` + `dotnet test` |
| **T-121** | C# Диспетчер VRAM-бюджета и progress/heartbeat долгих команд | `pending` | `Services/LocalAiService.cs`, `Services/LiveBridgeService.cs` | Гарантированная выгрузка LLM/VLM перед тяжёлым шагом UE5/DAZ и статус-heartbeat без ложных таймаутов; `dotnet build` + `dotnet test` |
| **T-122** | inZOI ModKit: сверка A-позы/роста/каблуков, дескрипторы и обратный разбор | `pending` | `Services/Nodes/ModKitAdapter.cs`, `Scripts/blender_worker.py` | Проверка роста Zoi (`165–175` см), углов A-позы, генерация манифеста мода и unpack FBX обратно в Blender/DAZ; `py_compile` + `dotnet test` |
| **T-123** | Интеграция Фазы 2 в Копилот и регрессионные тесты | `pending` | `ViewModels/AiCopilotViewModel.cs`, `Universal3DHub.Tests/CrossStationExtendedTests.cs` | Новые `agent_tool` для Копилота + полный набор тестов Фазы 2; финальный `pwsh tools/verify.ps1` (`STATUS: PASS`) |
