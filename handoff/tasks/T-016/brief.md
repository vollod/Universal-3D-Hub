# Задача T-016 — Полная анимация `pose_to_pose` от позы A до позы Б (`pose_to_pose_animate`)

- **Статус:** проверена на Windows (`verify.ps1`: 142/142 PASS) и закрыта.
- **Цель:** обеспечить детерминированную анимацию от позы A до позы Б с брейкдаунами (`poses[]` / `frames[]` / `startPose`..`endPose` / `keyframes[]`), 30 FPS по умолчанию, поддержкой **Slotted Actions (Blender 4.4–5.2)**, плавными кривыми `BEZIER` / `AUTO_CLAMPED` (Blender) и `TCB` / `Linear` (DAZ), очисткой диапазона (`clearRange`), опциональным IK-пиннингом кистей рук (`handContacts`) и стоп/удержанием стоп на полу (`keepFeetOnFloor` / `footContacts` / компенсация высоты таза).

## Что сделано
1. **`Scripts/blender_live_addon.py`:**
   - Добавлен роутер `pose_to_pose_animate` / `animate_pose_to_pose` / `pose_to_pose_animation` -> `_pose_to_pose_animate`.
   - Реализован helper `_iter_action_fcurves(arm_obj)` с поддержкой **Slotted Actions (Blender 4.4–5.2)** (`act.layers -> strip.channelbags / strip.channelbag(slot) -> bag.fcurves`) и legacy `act.fcurves`.
   - Добавлены `_apply_action_curve_interpolation` (`BEZIER`/`LINEAR`/`CONSTANT` + `AUTO_CLAMPED`), `_clear_action_range`, `_resolve_hand_chains` и `_apply_hand_ik_pins` (2-костный IK кистей + запекание ключей).
   - `_pose_to_pose_animate` устанавливает `30 FPS`, применяет `poses`/`startPose`/`endPose`/`keyframes`, `rootLocation`/`pelvisLocation`, очищает диапазон при `clearRange`, выполняет пиннинг кистей и стоп (`keepFeetOnFloor` / `_apply_foot_ik_contacts`), а затем сглаживает кривые.
2. **`Scripts/daz_live_exec.dsa` (строгий ES5):**
   - Добавлены `clearControlKeysInRange`, `applyDazControlInterpolation` (`TCB` / `Linear` / `Constant`), `applyDazBoneAxisValue`.
   - Обновлена `runPoseAndKeyframeAction` и подключён `pose_to_pose_animate` (внутри `beginUndo()` / `acceptUndo`): поддержка `fps` (`Scene.setTimeStep`), `poses`/`frames`/`startPose`/`endPose`, `clearRange`, `interpolation`, `rotationDeg` и `keepFeetOnFloor` (`Y=0` / `floorZ` с учётом видимой обуви).
3. **C# сервисы, рецепты и Копилот:**
   - `LiveBridgeService.cs`: добавлены `BuildBlenderPoseAnimatePayload`, `ExecuteBlenderPoseAnimateAsync`, `BuildDazPoseAnimatePayload`, `ExecuteDazPoseAnimateAsync`.
   - `PipelineRecipeService.cs`: расширен `CompilePoseToPose` для `poses`, `frames`, `fps` (1..240), `interpolation`, `handleType`, `clearRange`/`resetRange`, `keepFeetOnFloor`, `handContacts`/`pinHands`, `rootLocation`/`pelvisLocation` с сохранением 100% обратной совместимости классического `pose_to_pose` (`pose_bone_keyframe` + `apply_foot_ik_contacts`).
   - `AiCopilotViewModel.cs`: добавлена прямая маршрутизация `pose_to_pose_animate` (`Blender` и `DAZ`).
   - `ContextLoaderService.cs`, `Docs/skills/creative_animation_timeline.md`, `Docs/skills/daz_animation_and_mocap.md`: обновлены инструкции, примеры `agent_tool` и триггеры подгрузки скиллов.
4. **Тесты:**
   - `Universal3DHub/Universal3DHub.Tests/PoseToPoseAnimationTests.cs`: проверка `LiveBridgeService` билдеров, компиляции `pose_to_pose` для Blender и DAZ, валидации невалидных параметров, наличия Slotted Actions / `AUTO_CLAMPED` / hand IK в `blender_live_addon.py`, строгого ES5 в `daz_live_exec.dsa` и роутинга в `ContextLoaderService` / `AiCopilotViewModel`.

## Приёмка
- На Windows подтверждено `pwsh tools/verify.ps1`: `dotnet build` 0 ошибок/предупреждений, `dotnet test` 142/142 PASS.
