# T-123 — Интеграция Фазы 2 в Копилот и регрессионные тесты

- **Цель:** Зарегистрировать в `AiCopilotViewModel` все новые кросс-станционные инструменты Фазы 2 (`T-110`–`T-122`), подключить `LocalAiService` в качестве VRAM-диспетчера `LiveBridgeService` и добавить полный набор регрессионных xUnit-тестов в `Universal3DHub/Universal3DHub.Tests/CrossStationExtendedTests.cs`.

## Что реализовано

1. **`Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs`:**
   - В конструкторе вызван `_liveBridge.AttachVramBudgetDispatcher(_localAiService)` для автоматического контроля VRAM (профиль 8–12 ГБ) при выполнении тяжёлых 3D-операций через живые мосты.
   - Обновлён инструмент `prepare_modkit_package`: добавлено чтение опциональных полей Zoi-метрик и дескриптора из JSON (`knownHeightCm`/`heightCm`, `knownUpperArmDownDeg`/`upperArmDownDeg`, `knownElbowForwardBendDeg`/`elbowForwardBendDeg`, `knownThighOutwardSplayDeg`/`thighOutwardSplayDeg`, `knownHeelOffsetCm`/`heelOffsetCm`, `knownMinZCm`/`minZCm`, `generateModDescriptor`, `modVersion`/`version`, `requireZoiHeightAndPoseCheck`) и вывод пути `mod_descriptor.json`.
   - Зарегистрированы новые `agent_tool`:
     - `unpack_modkit_package` / `unpack_modkit` — обратный разбор пакета inZOI ModKit (`ModKitAdapter.UnpackModKitAssetAsync`);
     - `extract_materials_spec`, `apply_materials_spec`, `convert_materials_spec`, `transfer_materials` / `transfer_materials_between_stations` — сквозной кросс-станционный пайплайн материалов (`materials_spec.json`, `OpenGL <-> DirectX`, `_ORM <-> _MaskMap`, `SpecGloss <-> MetalRough`);
     - `save_checkpoint` / `save_scene_checkpoint`, `restore_checkpoint` / `restore_scene_checkpoint`, `list_checkpoints` / `list_scene_checkpoints` — чекпоинты сцен и откат изменений;
     - `record_provenance`, `validate_provenance` — запись и валидация `AssetProvenance` в `manifest.json`;
     - `prepare_vram` / `prepare_vram_for_heavy_step`, `unload_vram` — явное управление выгрузкой LLM/VLM через `LocalAiService`.

2. **`Universal3DHub/Universal3DHub.Tests/CrossStationExtendedTests.cs`:**
   - Регрессионные тесты Фазы 2 (`TexturePipelineService` normal Y-flip / `_ORM` <-> `_MaskMap` / `ConvertMaterialsSpecForStation`, `AssetProvenance`, `SaveSceneCheckpointAsync` / `ListSceneCheckpoints` / `RestoreSceneCheckpointAsync`, `LocalAiService` VRAM dispatcher + дедупликация, `CommandHeartbeatPolicy` + `TryParseStreamProgressFrame`, `ModKitAdapter` Zoi 165–175 см / A-pose / `heelOffsetCm` / `mod_descriptor.json` / `UnpackModKitAssetAsync`, e2e-роутинг `AiCopilotViewModel` для инструментов Фазы 2 и контрактная проверка скриптов всех 6 станций, включая запрет `exec` в `UnityLiveBridge.cs`).
