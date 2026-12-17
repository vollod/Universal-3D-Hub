# T-020 (Шаг 1) — Расширение контракта `bone_mapping.json` (v3.1.0) и C#-моделей (`BoneMappingModels.cs`)

- **Статус:** `[x] PASS (220/220)`
- **Этап:** Математический движок анимации, морфинга и физики (`AnimationSolverService`)
- **Оценка:** 1 сеанс

## Цель шага

Расширить контракт маппинга скелетов `bone_mapping.json` до версии `v3.1.0` и C#-модели `BoneMappingModels.cs` / `BoneMappingService.cs`, добавив описания кинематических цепей, узлов вторичной физики и правил pose-driven JCM-морфов для гуманоидов и нестандартных существ с сохранением 100% обратной совместимости.

## Что нужно сделать

1. **`bone_mapping.json` (версия `"3.1.0"`):**
   - В корень (универсальные правила/автопаттерны), в каждый исходный профиль `profiles` (`Genesis1Female..Genesis9`) и в целевые `targetProfiles` (`InzoiBase`, `Ue5Mannequin`, `UnityHumanoid`) добавить секции:
     - `kinematicChains`:
       - `spineChain` (массив костей позвоночника от таза до головы для follow-through);
       - `ikLimbs` (словарь опорных конечностей: `{ "root": "...", "mid": "...", "effector": "..." }` для гуманоидов `left_leg`/`right_leg`, кентавра, арахнида и пустого словаря для наги);
       - `wingChains` и `tailChains` (паттерны поиска `wing_*`, `lWing*`, `rWing*`, `tail_*`, `tentacle_*`, `naga_*`).
     - `secondaryPhysicsNodes`: паттерны костей/морфов (`pectorals`, `breathingBones`, `hairBones`, `clothBones`, `jewelryPendulums`).
     - `poseDrivenJcmRules`: правила связки «угол кости (`minAngle`..`maxAngle`) → корректирующий морф тела/одежды (`0.0..1.0`: `pJCM*`, `JCM*`, `Fix*`, складки)».
2. **`Universal3DHub/Universal3DHub/Models/BoneMappingModels.cs` и `Services/BoneMappingService.cs`:**
   - Добавить C#-классы и свойства десериализации с безопасными пустыми значениями по умолчанию (`= new()`, `= []`).
   - Реализовать вспомогательные методы двустороннего сопоставления имён костей/морфов между каноническим пространством солвера и активным скелетом 5 станций (`DAZ`, `Blender`, `3ds Max`, `UE5`, `Unity`), включая преобразование осей (`Y-Up ↔ Z-Up`) и масштаба (`1 cm ↔ 0.01 m` для Unity).
3. **`Universal3DHub/Universal3DHub.Tests/BoneMappingServiceTests.cs`:**
   - Добавить юнит-тесты загрузки `bone_mapping.json v3.1.0`, наличия `kinematicChains` / `secondaryPhysicsNodes` / `poseDrivenJcmRules`, двустороннего разрешения имён/осей для всех 5 станций и сохранности обратимости `ToModKit ↔ ToDaz`.

## Ограничения

- НЕ менять существующие `directBoneMap`, `weightMergeRules`, `primaryPairs` и коэффициенты масштаба/осей профилей — все старые тесты маппинга и обратимости `G1–G9` обязаны остаться зелёными.
- Выполнять **только Шаг 1 (`T-020`)** — не начинать `AnimationSolverService.cs` или мосты (`T-021`–`T-026`).

## Критерии приёмки

1. `pwsh tools/verify.ps1` на Windows возвращает `STATUS: PASS` (`0` ошибок и предупреждений, старые + новые тесты `BoneMappingServiceTests` проходят).
2. `bone_mapping.json` валиден как JSON (`schemaVersion == "3.1.0"`).
