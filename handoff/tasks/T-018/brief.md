# Задача T-018 — Прямая конвертация моделей и одежды Genesis ↔ Genesis (`G1`–`G9`)

- **Статус:** проверено и закрыто (`verify.ps1` `STATUS: PASS`, `dotnet test` 157/157, 2026-12-16).
- **Цель:** обеспечить прямую конвертацию персонажей, волос и одежды между любыми поколениями DAZ Genesis (`G1`–`G9`: `G3 ↔ G8`, `G8 ↔ G9`, `G2 ↔ G8` и др.) через существующий транзитный мост `bone_mapping.json` с автоматическим пересчётом `T-Pose ↔ A-Pose` при сохранении Shape Keys и экспортом FBX обратно в DAZ Studio.

## Что сделано
1. **`BoneMappingModels.cs` и `BoneMappingService.cs`:**
   - Добавлена десериализация `coordinateSystem` и `referencePoseDelta` в профилях `bone_mapping.json` (`bone_mapping.json` не изменялся).
   - Добавлены `TryParseGenesisSkeleton` (поддержка алиасов `G1..G9`, `G8F`, `Genesis 9`), `IsGenesisSkeleton`, `ResolveCrossGenesisPoseDelta` (расчёт дельт углов плеч/локтей/бёдер и масштаба между поколениями) и `ResolveCrossGenesisBoneMap` (`SourceGenesis → InzoiBase → TargetGenesis` с сохранением общих вторичных костей DAZ `pelvis`, глаз, ушей, челюсти, стоп и флагов `ForceMergeTwistToParent` / `PreservePectoralBones`).
   - `ResolveEffectiveBoneMap` автоматически делегирует в `ResolveCrossGenesisBoneMap`, когда оба скелета относятся к семейству Genesis.
2. **`Scripts/blender_worker.py` и `Scripts/blender_live_addon.py`:**
   - Реализовано Shape-Key-безопасное запекание позы в rest-позу (`_bake_armature_pose_onto_meshes` и `_bake_pose_and_apply_rest_preserve_shape_keys`: обновление `Basis` и смещение всех `Shape Keys` на ту же дельту перед `armature_apply`).
   - В `blender_live_addon.py` добавлены `convert_genesis` (`_convert_genesis`), выравнивание `T-Pose (G1–G3) ↔ A-Pose (G8–G9)`, слияние/переименование вертекс-групп и костей по `bone_mapping.json`, опциональная подгонка одежды (`Shrinkwrap + DataTransfer + CorrectiveSmooth`), встроенная `validate_scene_qa` и Y-Up FBX экспорт для DAZ (`export_daz_fbx`).
   - В `blender_worker.py` поддержаны `compute_cross_genesis_pose_delta`, `get_cross_genesis_bone_map`, `apply_a_pose_correction` с `target_profile`, `GenesisToGenesis` в `remap_armature_bones` и экспорт через `export_fbx_for_daz`.
3. **C# сервисы, рецепты, Копилот и база знаний:**
   - `LiveBridgeService.cs`: добавлены `BuildConvertGenesisPayload` и `ExecuteBlenderConvertGenesisAsync`.
   - `PipelineRecipeService.cs`: `CompileConvertModel` поддержал кросс-поколенческую конвертацию при указании `targetGeneration` / `targetSkeleton` (или `targetEngine` вида `G9`/`Genesis8Female`), сохранив обратную совместимость `modkit`/`ue5`/`unity`.
   - `AiCopilotViewModel.cs`: маршрутизация `convert_genesis` (и проброс `boneMappingPath` в `run_recipe`) на Blender.
   - `ContextLoaderService.cs` и `Docs/skills/daz_cross_gen_clothing.md`: документирован `convert_genesis` / `export_daz_fbx` (раздел 5), расширены ключевые слова и квота подгрузки скилла.
4. **Тесты:**
   - `Universal3DHub/Universal3DHub.Tests/CrossGenesisConversionTests.cs`: проверка `TryParseGenesisSkeleton`, `ResolveCrossGenesisBoneMap` (`G3↔G8`, `G8↔G9`, `G2↔G8`, `G1↔G9`), `ResolveCrossGenesisPoseDelta`, компиляции `convert_model` в `PipelineRecipeService`, билдера `LiveBridgeService` и связности скриптов Blender/Копилота.

## Приёмка
- На Windows подтверждено `pwsh tools/verify.ps1`: `dotnet build` 0 ошибок/предупреждений, `dotnet test` **157/157 PASS**, `py_compile` и `bone_mapping.json` ok.
