# T-007 — IK и контакты стоп для `pose_to_pose`

- **Статус:** проверена и закрыта (`verify.ps1`: `STATUS: PASS`, 83/83)
- **База:** `9064fe7` + локальные патчи `T-001`..`T-006`
- **Тип:** анимация / риггинг / детерминированный пайплайн
- **Оценка:** 4–6 дней

## Симптом или цель

При переходе от позы к позе (`pose_to_pose`) в FK-ключевании и при наклонах/приседании таза (`pelvis`/`hip`) стопы «плывут» (проскальзывают по X/Y, уходят ниже `floorZ` или зависают в воздухе).
Нужно добавить в Blender 2-костный IK ног с калибровкой полюса колена, удержанием опорных координат/плоскости пола и запеканием чистых ключей костей, а также подключить его к рецепту `pose_to_pose`.

## Что сделано

1. `Scripts/blender_live_addon.py` — добавлено действие `apply_foot_ik_contacts` (и алиас `pose_to_pose_ik`):
   - автоопределение цепочек ног для `InzoiBase/UE5`, `Genesis/DAZ`, `UnityHumanoid`, `Rigify` и кастомных скелетов (с fallback по суффиксам `.001+`);
   - расчёт полюсов колена и авто-калибровка `pole_angle` без скручивания ноги;
   - режимы `pinMode`: `lock_world`, `snap_floor`, `hybrid` + пофазовые окна `contacts` (`frame` / `startFrame..endFrame` / `anchorWorld` / `pinXY` / `lockRotation`), авто-оценка высоты подошвы `soleOffsetZ`, `denseSampleStep` и вертикальная компенсация `pelvis`;
   - 2-проходное запекание результата IK на ключи костей (`thigh`, `calf`/`shin`, `foot`, `pelvis`) с удалением временных пустышек и ограничений (совместимо со Slotted Actions 4.4–5.2).
2. `Universal3DHub/Universal3DHub/Services/PipelineRecipeService.cs` — в `pose_to_pose` добавлены опциональные параметры `footContacts`, `pinFeet`, `groundFeet`, `ik`, `pinMode`, `soleOffsetZ`, `adjustPelvisZ`, `lockRotation`, `bakeToKeyframes`, `denseSampleStep` с валидацией и генерацией шага `apply_foot_ik_contacts` для Blender (с сохранением обратной совместимости и предупреждением для DAZ).
3. `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs` — документированы `footContacts` / `apply_foot_ik_contacts` в промпте агента Blender.
4. `Universal3DHub/Universal3DHub.Tests/PoseFootIkTests.cs` — добавлены 11 кейсов (7 тестов) на компиляцию, фазовые контакты, валидацию ошибок, предупреждение DAZ, промпт и наличие поддержки в `Scripts/blender_live_addon.py`.

## Критерии приёмки

1. `pwsh tools/verify.ps1` полностью зелёный (`STATUS: PASS`, все тесты проходят).
2. `pose_to_pose` с параметрами контакта стоп компилирует детерминированную последовательность `[pose_bone_keyframe, apply_foot_ik_contacts]`, а без них сохраняет обратную совместимость (`1` шаг).
3. В `Scripts/blender_live_addon.py` `apply_foot_ik_contacts` замеряет и снижает дрифт стоп до/после решения IK и запекает чистые ключи без временных ограничений.
