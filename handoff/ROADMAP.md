# Очередь задач — Этап `AnimationSolverService`

Порядок — приоритет. Задача берётся в работу только когда `handoff/STATE.json` свободен (`turn` = `"agent"` или `"gemini"`).
Детальный архитектурный контракт и эталонный JSON `solve_bio_transition` описаны в корневом **`PROMT.md`**.

## В работе

- *(Этап `AnimationSolverService` (`T-020`..`T-026`) полностью завершён — открытых задач в очереди нет.)*

## Выполнено на этапе

- **T-020 (Шаг 1)** `[x]` — Расширение `bone_mapping.json` (`v3.1.0`), `BoneMappingModels.cs`, `BoneMappingService.cs`, `BoneMappingServiceTests.cs` (`STATUS: PASS`, `220/220` тестов).
- **T-021 (Шаг 2)** `[x]` — Модели солвера `AnimationSolverModels.cs`, ядро `AnimationSolverService.cs` (калибровка длин, `Slerp`/`Squad` + easing, волна `spineChain`, Multi-Limb Analytical IK для `0/2/4/8` конечностей) и `AnimationSolverServiceTests.cs` (`STATUS: PASS`, `225/225` тестов).
- **T-022 (Шаг 3)** `[x]` — Генераторы анатомии (`tail_wave`, `wing_flap`), авто-триггер `poseDrivenJcmRules`, физика (`breathing`, Spring-Damper + Chain Delay, `jewelry_pendulums`), жёсткие сокеты пропсов (`SolveRigidSockets`) и `ConvertTrackForStation` под 5 станций (`STATUS: PASS`, `231/231` тестов).
- **T-023 (Шаг 4)** `[x]` — Единые методы `CaptureScenePoseHierarchyAsync` и `ApplyBakedAnimationAsync` в `LiveBridgeService.cs` + приёмники DAZ (`daz_live_exec.dsa`, строго ES5, `beginUndo/acceptUndo`) и Blender (`blender_live_addon.py`, Slotted Actions) (`STATUS: PASS`, `236/236` тестов).
- **T-024 (Шаг 5)** `[x]` — Приёмники `capture_scene_pose_hierarchy` и `apply_baked_animation` в 3ds Max (`max_live_listener.py`), UE5 (`ue5_live_bridge.py`) и Unity (`UnityLiveBridge.cs`) + контрактные тесты (`STATUS: PASS`, `240/240` тестов).
- **T-025 (Шаг 6)** `[x]` — Перехват `solve_bio_transition` в `AiCopilotViewModel.cs`, обновление `ContextLoaderService.cs` (`20` документов / `16` скиллов), эталонный JSON-контракт в 6 скиллах `Docs/skills/` и интеграционные тесты (`STATUS: PASS`, `242/242` тестов; 2 предупреждения `CS8619` устранены).
- **T-026 (Шаг 7)** `[x]` — Полный регрессионный набор xUnit-тестов солвера, физики, сокетов, TCP-мостов и кросс-движковой конвертации + финальная приёмка этапа по `pwsh tools/verify.ps1` (`STATUS: PASS`, `0` ошибок, `0` предупреждений, `249/249` тестов).

## Следующие шаги очереди (по порядку)

| ID | Шаг | Зачем | Основные файлы |
|---|---|---|---|
| — | Завершено | Все шаги этапа `T-020`..`T-026` выполнены и приняты (`249/249 PASS`) | `PROMT.md`, `handoff/` |

## Правила ведения

- Один шаг (`T-02X`) — один патч — одна проверка `pwsh tools/verify.ps1`.
- Значение `turn` в `handoff/STATE.json` всегда строго `"agent"` или `"gemini"`.
- Предыдущий этап (`T-001`–`T-019b` + `T-009`, `200/200` PASS) полностью завершён и архивирован.
