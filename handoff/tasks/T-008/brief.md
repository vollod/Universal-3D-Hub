# T-008 — Кросс-поколенческая посадка одежды (`shrinkwrap + transfer weights + corrective smooth`)

- **Статус:** проверена и закрыта (`verify.ps1`: `STATUS: PASS`, 95/95)
- **База:** `9064fe7` + локальные патчи `T-001`..`T-007`
- **Тип:** одежда / скиннинг / детерминированный пайплайн
- **Оценка:** 5–8 дней

## Симптом или цель

Одежда от другого поколения или базового тела (например, `G8 ↔ G9` или `DAZ → InzoiBase`) без ручного DAZ Auto-Fit клиппит с телом, имеет несовместимые группы весов и заломы при деформации суставов.
Нужен автоматический детерминированный шаг в Blender: `Shrinkwrap` по целевому телу → перенос весов `DATA_TRANSFER` (с безопасным fallback для Shape Keys) → привязка `ARMATURE` и ограничение до `limitWeights` (по умолчанию `4`) → сглаживание `CORRECTIVE_SMOOTH` после `Armature` с замером пересечений `BVHTree` до/после.

## Что сделано

1. `Scripts/blender_live_addon.py` — добавлено структурированное действие `fit_clothing_cross_gen` (и алиасы `cross_gen_fit_clothing`, `fit_cross_gen`):
   - автопоиск целевого меша тела (`bodyTarget`/`target`, включая fallback по `ARMATURE` и слою `_classify_qa_layer == "body"`) и мешей одежды (`itemName`/`items`/`clothing` или видимые слои `clothing`/`underwear`);
   - шаг 1 (`shrinkwrap`): модификатор `SHRINKWRAP` (`NEAREST_SURFACEPOINT`, режимы `OUTSIDE_SURFACE` / `ON_SURFACE` / `ABOVE_SURFACE`, масштабно-независимый `shrinkwrapOffset`) с временным отключением `ARMATURE` во время посадки и shape-key-safe запеканием через `evaluated_depsgraph_get()` (`_apply_or_bake_modifier_safe`);
   - шаг 2 (`transferWeights`): перенос `VGROUP_WEIGHTS` (`POLYINTERP_NEAREST` через `DATA_TRANSFER` / `bpy.ops.object.data_transfer` + fallback на обратновзвешенный `KDTree`), перепривязка `ARMATURE` на целевой скелет, `vertex_group_limit_total(limitWeights)` и `vertex_group_normalize_all`;
   - шаг 3 (`correctiveSmooth`): модификатор `CORRECTIVE_SMOOTH` после `ARMATURE` (`factor`, `iterations`, `use_pin_boundary=True`, `rest_source='ORCO'`, опциональное запекание при `keepCorrectiveSmoothModifier=false`);
   - замер пересечений граней `BVHTree` до и после посадки (`overlapBefore` / `overlapAfter`) для QA-отчёта.
2. `Universal3DHub/Universal3DHub/Services/PipelineRecipeService.cs` — расширен `CompileFitClothing`:
   - добавлена поддержка параметров `crossGen`, `fitCrossGen`, `bodyTarget`/`bodyMesh`, `items`, `sourceGeneration`, `targetGeneration`, `shrinkwrap`, `shrinkwrapOffset`, `wrapMode`, `transferWeights`, `clearExistingWeights`, `correctiveSmooth`, `smoothFactor`, `smoothIterations`, `keepCorrectiveSmoothModifier` с валидацией диапазонов;
   - при активном cross-gen на Blender генерирует детерминированную цепочку `import_fbx? -> fit_clothing_cross_gen -> cleanup_bone_suffixes? -> limit_weights_and_normalize`, а без T-008 флагов полностью сохраняет обратную совместимость (3 шага);
   - на станции DAZ с cross-gen опциями добавляет предупреждение о перенаправлении тяжёлой посадки в Blender, сохраняя `load_and_fit` при наличии `.duf`.
3. `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs` — документированы `fit_clothing` с `crossGen` и действие `fit_clothing_cross_gen` в промпте агента Blender.
4. `Universal3DHub/Universal3DHub.Tests/CrossGenClothingTests.cs` — добавлены 12 тестовых кейсов (7 методов) на компиляцию, обратную совместимость, валидацию ошибок, предупреждение DAZ, промпт и наличие поддержки в `Scripts/blender_live_addon.py`.

## Критерии приёмки

1. `pwsh tools/verify.ps1` полностью зелёный (`STATUS: PASS`, все тесты проходят).
2. `fit_clothing` с cross-gen параметрами компилирует детерминированный шаг `fit_clothing_cross_gen`, а без них сохраняет прежнюю цепочку из 3 шагов.
3. В `Scripts/blender_live_addon.py` `fit_clothing_cross_gen` выполняет `SHRINKWRAP` + перенос весов + `CORRECTIVE_SMOOTH` с замером `BVHTree` до/после и защитой Shape Keys.
