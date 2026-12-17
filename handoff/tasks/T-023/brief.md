# T-023 (Шаг 4) — Унификация в `LiveBridgeService.cs` + приёмники DAZ (`daz_live_exec.dsa`) и Blender (`blender_live_addon.py`)

- **Статус:** `[x] PASS (236/236)`
- **Этап:** Математический движок анимации, морфинга и физики (`AnimationSolverService`)
- **Оценка:** 1 сеанс (завершено)

## Цель шага

Реализовать единый транспортный контракт захвата иерархии сцены и пакетного запекания анимации в `LiveBridgeService.cs` для всех 5 станций и добавить полные приёмники на стороне **DAZ Studio (`daz_live_exec.dsa`)** и **Blender 4.2–5.2 (`blender_live_addon.py`)**.

## Что нужно сделать

1. **`Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`:**
   - Добавить `ScenePoseHierarchyCaptureResult`, `BuildCaptureScenePoseHierarchyPayload`, `BuildApplyBakedAnimationPayload`, `ParseScenePoseHierarchy`.
   - Реализовать единые методы `CaptureScenePoseHierarchyAsync` и `ApplyBakedAnimationAsync`, маршрутизирующие вызовы на все 5 станций (`DAZ`, `Blender`, `Max3ds`, `Unreal`, `Unity`).
2. **`Scripts/daz_live_exec.dsa` (строго ES5):**
   - Добавить обработчик `capture_scene_pose_hierarchy`: сбор костей активной фигуры (world/local позиции в см и кватернионы), существующих ключевых поз, прикреплённых пропсов (`prop_nodes`) и морфов тела + привязанной одежды (`is_clothing_mesh`).
   - Добавить обработчик `apply_baked_animation` внутри `beginUndo()` / `acceptUndo()`: предварительно до цикла по кадрам кэшировать словари `DzNode`, контролы вращения/перемещения и контролы морфов (тела и одежды), запекать позы костей, пропсы и морфы с очисткой диапазона при `clear_range`.
3. **`Scripts/blender_live_addon.py`:**
   - Добавить `_capture_scene_pose_hierarchy` (регистрация в `_run_structured_action` и `read_only_actions`): сбор арматуры (позиции в см, кватернионы), ключевых кадров, пропсов и `shape_keys.key_blocks` на мешах тела и одежды.
   - Добавить `_apply_baked_animation` (регистрация в `_run_structured_action` с `bpy.ops.ed.undo_push`): поддержка **Slotted Actions** Blender 4.4–5.x, запекание кватернионных/корневых поз костей (см -> метры сцены), пропсов и `shape_keys.key_blocks`.
4. **Контрактные тесты (`Universal3DHub/Universal3DHub.Tests/LiveBridgeAnimationContractTests.cs`):**
   - Проверить сериализацию/парсинг `CaptureScenePoseHierarchy` и `ApplyBakedAnimation` across all 5 stations + round-trip в `AnimationSolverService`.
   - Статический аудит `Scripts/daz_live_exec.dsa` (отсутствие ES6 `let`/`const`/`=>`/шаблонных строк, наличие `beginUndo`/`acceptUndo`) и `Scripts/blender_live_addon.py`.
