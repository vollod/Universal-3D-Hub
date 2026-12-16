# T-013 — Условный морфинг (`morph_by_condition`) в DAZ и Blender

- **Статус:** проверено и закрыто (`pwsh tools/verify.ps1` на Windows: `104/104 PASS`)
- **База:** `0c1c726` + закрытый `T-012b` (`100/100 PASS`)
- **Тип:** морфинг, инспекция по категориям, клэмпинг и защита Shape Keys
- **Оценка:** 2–3 дня

## Цель
Обеспечить детерминированный и безопасный подбор/применение морфов и Shape Keys в DAZ Studio и Blender по условию пользователя (`morph_by_condition`), с поиском по категориям, возвратом активных морфов, клэмпингом пределов, ключеванием по кадрам и защитой Shape Keys от `Decimate`/`Remesh`.

## Что сделано
1. `Scripts/daz_live_exec.dsa` (ES5):
   - Расширен `searchNodeMorphs`: фильтрация по `category` (путь/группа `Shapes/`, `Pose Controls/`, `Expressions/`) и `activeOnly`.
   - Добавлен action `get_active_morphs` для возврата всех текущих ненулевых морфов/свойств.
   - В `runSetMorphsAction` добавлены `clampToLimits` (по `getMin`/`getMax` + `clampMin`/`clampMax`), `resetOthers` и ключевание морфов по кадрам `frame` с авто-расширением `Scene.setAnimRange`.
2. `Scripts/blender_live_addon.py` и `Scripts/blender_ops_modeling.py`:
   - В `blender_live_addon.py` добавлены actions `search_shape_keys` и `get_active_shape_keys` (фильтрация по `category` и `activeOnly`).
   - В `set_shape_keys` добавлены поиск по подстрокам и синонимам (`_resolve_shape_key_block`), клэмпинг `slider_min..slider_max` (`clampToLimits`), `resetOthers` и ключевание `keyframe_insert("value", frame=...)`.
   - В `blender_ops_modeling.py` добавлен `REMESH` в `_SUPPORTED_MODIFIERS` / `_TOPOLOGY_CHANGING_MODIFIERS` и строгая блокировка `DECIMATE`/`REMESH` при наличии Shape Keys на меше.
3. C#-оркестратор и знания:
   - `LiveBridgeService.cs`: поддержка `category`/`activeOnly` в `SearchDazMorphsAsync` и новый метод `GetDazActiveMorphsAsync`.
   - `PipelineRecipeService.cs`: `CompileMorphByCondition` пробрасывает `clampToLimits`, `resetOthers`, `matchBySubstring`, `category` и `frame` в Blender и DAZ.
   - `AiCopilotViewModel.cs`: поддержка `category`/`activeOnly` в `search_morphs` (для DAZ и Blender) и новый инструмент `get_active_morphs`.
   - `ContextLoaderService.cs` и `Docs/skills/creative_morphs_shapekeys.md`: документация инструментов, категорий и защиты от `Decimate`/`Remesh`.
4. `Universal3DHub/Universal3DHub.Tests/MorphByConditionTests.cs`: добавлены 4 юнит-теста.

## Критерии приёмки
1. `pwsh tools/verify.ps1` на Windows полностью зелёный (`STATUS: PASS`, 104/104 тестов).
2. `Scripts/daz_live_exec.dsa` соответствует строгому ES5, `py_compile` на `Scripts/*.py` без ошибок.
