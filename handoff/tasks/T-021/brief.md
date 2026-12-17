# T-021 (Шаг 2) — Модели солвера (`AnimationSolverModels.cs`) и ядро `AnimationSolverService`

- **Статус:** `[x] PASS (225/225)`
- **Этап:** Математический движок анимации, морфинга и физики (`AnimationSolverService`)
- **Оценка:** 1 сеанс

## Цель шага

Создать C#-контракты данных солвера анимации (`AnimationSolverModels.cs`) и потокобезопасное математическое ядро `AnimationSolverService.cs` на базе `System.Numerics` (`Vector3`, `Quaternion`, `Matrix4x4`):
- динамическая калибровка длин костей по реальным мировым координатам после морфинга/масштабирования;
- гладкая интерполяция траекторий (`Quaternion.Slerp`, `Squad` при 3+ ключах и easing-кривые `linear`, `ease_in_out_cubic`, `ease_in_out_back`);
- волновая задержка инерции позвоночника (`spineChain` follow-through);
- аналитический `SolveMultiLimbIK` (Two-Bone Analytical IK по теореме косинусов + Pole Vector) для любого числа опорных конечностей (`0` у змеи/наги, `2` у гуманоида, `4` у четвероногого/кентавра, `6–8` у арахнида) с защитой от проваливания ниже `floor_level`.

## Что нужно сделать

1. **`Universal3DHub/Universal3DHub/Models/AnimationSolverModels.cs` (новый):**
   - `BioTransitionRequest` и вложенные настройки (`SpineFollowThroughSettings`, `IkLimbsSettings`, `ProceduralAnatomySettings`, `TailWaveSettings`, `WingFlapSettings`, `AutoJcmMorphsSettings`, `ProceduralPhysicsSettings`, `RigidSocketSpec` и др.), 100% совместимые с JSON-контрактом `solve_bio_transition` из `PROMT.md` (оба формата `snake_case` и PascalCase десериализации через `[JsonPropertyName]`).
   - `ScenePoseHierarchy` (`ActiveStation`, `SkeletonType`, `Archetype`, `Bones`, `PropNodes`, `MorphTargets`, `ClothingMeshes`), где у каждой кости есть `Name`, `ParentName`, `WorldPositionCm`, `WorldRotation`, `LocalPositionCm`, `LocalRotation`, `Scale`, `RestDirection` / `CalibratedLengthCm`.
   - `BakedAnimationTrack` (`Station`, `Fps`, `StartFrame`, `EndFrame`, `SolveTimeMs`, `Warnings`, `Frames`: список `BakedAnimationFrame` с трансформациями костей, пропсов и значениями морфов, без `NaN`/`Infinity`).
2. **`Universal3DHub/Universal3DHub/Services/AnimationSolverService.cs` (новый):**
   - Конструктор с опциональным `BoneMappingService` + загрузка `BoneMappingDocument`.
   - `SolveTransition(BioTransitionRequest request, ScenePoseHierarchy startHierarchy, ScenePoseHierarchy? targetHierarchy, BoneMappingDocument mappingDoc)`: полный конвейер Шага 2 (нормализация входа -> калибровка длин костей -> сэмплирование ключевых кадров с easing / `Slerp` / `Squad` -> `spineChain` follow-through -> `SolveMultiLimbIK`).
   - Статические и чистые методы для удобного модульного тестирования:
     - `CalibrateBoneLengths(ScenePoseHierarchy hierarchy)`
     - `EvaluateEasing(string? easingName, float t)`
     - `InterpolateRotation(IReadOnlyList<Quaternion> keys, IReadOnlyList<float> normalizedTimes, float t)` (`Slerp` для 2 ключей, кубический `Squad` для 3+ ключей)
     - `ApplySpineFollowThrough(...)`
     - `SolveMultiLimbIK(...)` / `SolveTwoBoneAnalyticalIK(...)`
3. **`Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs` (новый):**
   - Тесты динамической калибровки длин костей после экстремального морфинга (длинные ноги/шея) — проверка сохранения геометрической длины без растяжения/вывиха.
   - Тесты easing-функций (`linear`, `ease_in_out_cubic`, `ease_in_out_back`) и `Slerp`/`Squad`.
   - Тесты `spineChain` follow-through (верхние звенья отстают от `pelvis` на заданную задержку кадров).
   - Тесты `SolveMultiLimbIK` для `0` конечностей (`naga`), `2` конечностей (`humanoid`), `4` конечностей (`quadruped`/`centaur`) и `8` конечностей (`arachnid`) с контролем `floor_level` и `NaN`-free выхода.

## Ограничения

- Выполнять **только Шаг 2 (`T-021`)**: генераторы волн крыльев/хвостов, авто-JCM морфы, пружинная физика, сокеты пропсов и конвертер станций `ConvertTrackForStation` планируются в **Шаге 3 (`T-022`)**, мосты и Copilot — в **Шагах 4–6 (`T-023..T-025`)**.
- Строго использовать `System.Numerics` (`Vector3`, `Quaternion`, `Matrix4x4`), гарантировать отсутствие `NaN`/`Infinity` во всех выходных данных.
