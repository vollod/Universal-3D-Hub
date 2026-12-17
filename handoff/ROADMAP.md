# Очередь задач — Этап `AnimationSolverService`

Порядок — приоритет. Задача берётся в работу только когда `handoff/STATE.json` свободен (`turn` = `"agent"` или `"gemini"`).
Детальный архитектурный контракт и эталонный JSON `solve_bio_transition` описаны в корневом **`PROMT.md`**.

## В работе

- **T-023 (Шаг 4)** — Единые методы `CaptureScenePoseHierarchyAsync` и `ApplyBakedAnimationAsync` в `LiveBridgeService.cs` + приёмники DAZ (`daz_live_exec.dsa`, строго ES5, `beginUndo/acceptUndo`) и Blender (`blender_live_addon.py`, Slotted Actions) (см. `tasks/T-023/brief.md`).

## Выполнено на этапе

- **T-020 (Шаг 1)** `[x]` — Расширение `bone_mapping.json` (`v3.1.0`), `BoneMappingModels.cs`, `BoneMappingService.cs`, `BoneMappingServiceTests.cs` (`STATUS: PASS`, `220/220` тестов).
- **T-021 (Шаг 2)** `[x]` — Модели солвера `AnimationSolverModels.cs`, ядро `AnimationSolverService.cs` (калибровка длин, `Slerp`/`Squad` + easing, волна `spineChain`, Multi-Limb Analytical IK для `0/2/4/8` конечностей) и `AnimationSolverServiceTests.cs` (`STATUS: PASS`, `225/225` тестов).
- **T-022 (Шаг 3)** `[x]` — Генераторы анатомии (`tail_wave`, `wing_flap`), авто-триггер `poseDrivenJcmRules`, физика (`breathing`, Spring-Damper + Chain Delay, `jewelry_pendulums`), жёсткие сокеты пропсов (`SolveRigidSockets`) и `ConvertTrackForStation` под 5 станций (`STATUS: PASS`, `231/231` тестов).

## Следующие шаги очереди (по порядку)

| ID | Шаг | Зачем | Основные файлы |
|---|---|---|---|
| **T-024** | Шаг 5 | Приёмники `capture_scene_pose_hierarchy` и `apply_baked_animation` в 3ds Max (`max_live_listener.py`), UE5 (`ue5_live_bridge.py`) и Unity (`UnityLiveBridge.cs`) | `Scripts/max_live_listener.py`, `Scripts/ue5_live_bridge.py`, `Scripts/UnityLiveBridge.cs` |
| **T-025** | Шаг 6 | Перехват JSON-интента `solve_bio_transition` в `AiCopilotViewModel.cs` (любая активная станция), обновление `ContextLoaderService.cs` и эталонный контракт в 6 скиллах `Docs/skills/` | `ViewModels/AiCopilotViewModel.cs`, `Services/ContextLoaderService.cs`, `Docs/skills/*.md` |
| **T-026** | Шаг 7 | Полный набор xUnit-тестов солвера, физики, сокетов и кросс-движковой конвертации (`AnimationSolverServiceTests.cs`) + финальный прогон `pwsh tools/verify.ps1` | `Universal3DHub.Tests/`, `handoff/` |

## Правила ведения

- Один шаг (`T-02X`) — один патч — одна проверка `pwsh tools/verify.ps1`.
- Значение `turn` в `handoff/STATE.json` всегда строго `"agent"` или `"gemini"`.
- Предыдущий этап (`T-001`–`T-019b` + `T-009`, `200/200` PASS) полностью завершён и архивирован.
