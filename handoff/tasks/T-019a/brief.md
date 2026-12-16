# Задача T-019a — Контракт и рецепты гибридных существ (`HybridCreatureSpec`)

- **Статус:** реализовано, ожидает прогона `pwsh tools/verify.ps1` на Windows.
- **Цель:** описать детерминированный контракт, JSON-справочник профилей, C#-валидатор и компилятор рецепта `transform_species_hybrid` для сборки 4 фэнтези-архетипов (`centaur`, `fairy_winged`, `harpy`, `naga_lamia`) с гарантией сохранения лица и Shape Keys перед реализацией Blender-сборщика в `T-019b`.

## Что сделано
1. **`Docs/hybrid_creature_profiles.json`:**
   - Определены схемы сборки 4 архетипов (`centaur`, `fairy_winged`, `harpy`, `naga_lamia`): зоны обрезки `upperCut`/`lowerCut` (кости сохранения/удаления, плоскости разреза), параметры шва `seam` (`bridge_edge_loops`/`attach_and_blend`, ширина полосы сглаживания, `preserveFaceVertices: true`, `preserveShapeKeys: true`), привязка скелетов `rigJoin` и цепочки костей (`wing_l_1..4`, `wing_r_1..4`, `bird_thigh_*`/`bird_talon_*`, `tail_01..tail_12`), а также `floorAlignment` (`Z=0`).
2. **`Models/HybridCreatureSpec.cs` и `Services/HybridCreatureSpecService.cs`:**
   - Добавлена модель `HybridArchetype` и структуры `HybridCreatureCatalog`/`HybridCreatureSpec`/`HybridCutZoneConfig`/`HybridSeamConfig`/`HybridRigJoinConfig`/`HybridFloorAlignmentConfig`.
   - Реализованы `LoadCatalog`, `TryParseArchetype` (RU/EN алиасы), `TryResolveSpec`, `ValidateSpec` и `BuildAssembleHybridPayload`.
3. **Рецепты и база знаний:**
   - `PipelineRecipeModels.cs` и `PipelineRecipeService.cs`: добавлен `PipelineRecipeType.TransformSpeciesHybrid` и компилятор `CompileTransformSpeciesHybrid` (запрещающий отключение защиты лица/Shape Keys и выполнение на станции DAZ).
   - `LiveBridgeService.cs`: добавлен `BuildAssembleHybridCreaturePayload`.
   - `Docs/skills/creative_proportions_fantasy.md` (раздел 5) и `ContextLoaderService.cs`: документированы 4 архетипа и `transform_species_hybrid`, расширены ключевые слова и лимит подгрузки скилла без нарушения количества документов (`20/16`).
4. **Тесты:**
   - `Universal3DHub/Universal3DHub.Tests/HybridCreatureSpecTests.cs`: проверка загрузки и валидации всех 4 профилей, RU/EN алиасов, компиляции `transform_species_hybrid`, защиты лица/Shape Keys и `ContextLoaderService`.

## Приёмка
- На Windows: ожидается подтверждение `pwsh tools/verify.ps1` (`dotnet build` + `dotnet test`, `py_compile`, `bone_mapping.json ok`, `STATE.json`), затем переход к `T-019b` (Blender-сборщик `Scripts/blender_ops_hybrid.py` + `assemble_hybrid_creature`).
