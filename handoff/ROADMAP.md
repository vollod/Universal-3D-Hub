# Очередь задач — Выравнивание возможностей 6 станций (`T-101`–`T-123`)

> **Статус очереди:** активный шаг — **`T-106`** (`turn = "agent"` в `handoff/STATE.json`; `T-101`–`T-105` закрыты `250/250 PASS`).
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
| **T-106** | C# Конвейер `prepare_modkit_package` и `modkit_qa_report.json` | `awaiting_windows_verify` | `Services/Nodes/ModKitAdapter.cs` (`handoff/tasks/T-106/diff.patch`) | Единый QA-пайплайн по `Docs/modkit_rules.md` + `modkit_qa_report.json`; ждёт `verify.ps1` |
| **T-107** | Интеграция в `AiCopilotViewModel` и `ContextLoaderService` | `pending` | `ViewModels/AiCopilotViewModel.cs`, `Services/ContextLoaderService.cs` | Новые `agent_tool` (`export_station_fbx`, `validate_unity_asset`, `prepare_modkit_package`, `capture_qa_views`) + фильтр `StationCapabilities`; `dotnet build` + `dotnet test` |
| **T-108** | Обновление `AGENTS.md` и скиллов `Docs/skills/*` | `pending` | `AGENTS.md`, `Docs/skills/{ue5_rigging_and_materials,unity_humanoid_and_urp,modkit_qa_and_textures}.md` | Актуализация (сохранить 20 документов / 16 скиллов); `dotnet test` |
| **T-109** | Юнит-тесты `StationCapabilities`, ModKit QA и ES5-линтер | `pending` | `Universal3DHub.Tests/{StationCapabilitiesAndModKitTests,DazScriptEs5LinterTests}.cs` | Тесты + ES5-линтер `daz_live_exec.dsa`; полный `pwsh tools/verify.ps1` (`STATUS: PASS`) |

## Фаза 2 — Полный паритет материалов, анимаций, чекпоинтов и QA (`T-110`–`T-123`)

| ID | Название | Статус | Целевые файлы | Критерий приёмки |
|---|---|---|---|---|
| **T-110** | DAZ Studio: `preflight_export` и `detect_generation` | `pending` | `Scripts/daz_live_exec.dsa` | Строго ES5, скрытие ресниц/геошеллов, `SubD=0`, заморозка dForce в `beginUndo`/`acceptUndo` + определение `G1`–`G9`; ES5-чек + `dotnet test` |
| **T-111** | DAZ Studio: `extract_materials_spec` (Iray → JSON) | `pending` | `Scripts/daz_live_exec.dsa` | Строго ES5, экспорт поверхностей Iray (`Base Color`, `Roughness`, `Metallic`, `Normal`, `Cutout Opacity`) в формат `materials_spec.json`; ES5-чек + `dotnet test` |
| **T-112** | Blender: единый пресетный `export_fbx` под 6 станций | `pending` | `Scripts/blender_live_addon.py` | Пресеты `modkit`, `ue5`, `unity`, `daz`, `max` с корректными осями, масштабом, `armature_nodetype='NULL'` для ModKit и `undo_push`; `py_compile` + `dotnet test` |
| **T-113** | Blender: `generate_collision_ucx` и `generate_lods` | `pending` | `Scripts/blender_ops_modeling.py`, `Scripts/blender_live_addon.py` | Генерация `UCX_<Mesh>` (convex hull) и LOD0/LOD1/LOD2 с защитой Shape Keys и `undo_push`; `py_compile` + `dotnet test` |
| **T-114** | 3ds Max: `apply_materials_spec` и `extract_materials_spec` | `pending` | `Scripts/max_live_listener.py` | Двусторонняя работа с `PhysicalMaterial` и PBR-картами (`_D`/`_N`/`_ORM`) с `pymxs.undo`; `py_compile` + `dotnet test` |
| **T-115** | 3ds Max: `validate_scene_qa` и модификаторы сцены | `pending` | `Scripts/max_live_listener.py` | Проверка `Skin <= 4`, `UV1`, `Reset XForm`, нормалей + безопасные actions (`ProOptimizer`, `Edit_Poly`, pivot `(0,0,0)`) с `pymxs.undo`; `py_compile` + `dotnet test` |
| **T-116** | UE5: `import_animation_fbx` и авто-флаги текстур/масок | `pending` | `Scripts/ue5_live_bridge.py` | Импорт анимации на `Skeleton` и автопереключение `sRGB=False` / `TC_Masks` / `TC_Normalmap` / `BLEND_Masked` в `ScopedEditorTransaction`; `py_compile` + `dotnet test` |
| **T-117** | UE5: `validate_ue5_asset` и `extract_materials_spec` | `pending` | `Scripts/ue5_live_bridge.py` | Проверка `PhysicsAsset`, `UV1`, пустых слотов и выгрузка параметров `MaterialInstance` в `materials_spec.json`; `py_compile` + `dotnet test` |
| **T-118** | Unity: Humanoid remapping, `import_animation_clip`, Prefab и волосы/кожа | `pending` | `Scripts/UnityLiveBridge.cs` | Без `exec`! Маппинг костей из `bone_mapping.json` в `HumanDescription`, клип анимации, Prefab с коллайдером/`LODGroup`, `Alpha Clip` + `Double-Sided`; `dotnet build` + `dotnet test` |
| **T-119** | C# Сквозной конвертер `MaterialSpecBridgeService` | `pending` | `Services/TexturePipelineService.cs`, `Services/LiveBridgeService.cs` | OpenGL↔DirectX Y-flip, `SpecGloss↔MetalRough`, упаковка/распаковка `_ORM` ↔ Unity `_MaskMap` между любыми станциями; `dotnet build` + `dotnet test` |
| **T-120** | C# `AssetProvenance` и чекпоинты `save_checkpoint`/`restore_checkpoint` | `pending` | `Models/PipelineManifest.cs`, `Services/LiveBridgeService.cs` | История происхождения ассета (оси, масштаб, нормали, запечённые морфы) и единый откат сцены на 6 станциях; `dotnet build` + `dotnet test` |
| **T-121** | C# Диспетчер VRAM-бюджета и progress/heartbeat долгих команд | `pending` | `Services/LocalAiService.cs`, `Services/LiveBridgeService.cs` | Гарантированная выгрузка LLM/VLM перед тяжёлым шагом UE5/DAZ и статус-heartbeat без ложных таймаутов; `dotnet build` + `dotnet test` |
| **T-122** | inZOI ModKit: сверка A-позы/роста/каблуков, дескрипторы и обратный разбор | `pending` | `Services/Nodes/ModKitAdapter.cs`, `Scripts/blender_worker.py` | Проверка роста Zoi (`165–175` см), углов A-позы, генерация манифеста мода и unpack FBX обратно в Blender/DAZ; `py_compile` + `dotnet test` |
| **T-123** | Интеграция Фазы 2 в Копилот и регрессионные тесты | `pending` | `ViewModels/AiCopilotViewModel.cs`, `Universal3DHub.Tests/CrossStationExtendedTests.cs` | Новые `agent_tool` для Копилота + полный набор тестов Фазы 2; финальный `pwsh tools/verify.ps1` (`STATUS: PASS`) |
