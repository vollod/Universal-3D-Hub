# T-026 (Шаг 7) — Полный регрессионный набор xUnit-тестов в `Universal3DHub.Tests` и финальная приёмка этапа

- **Статус:** `[x] PASS (249/249)`
- **Этап:** Математический движок анимации, морфинга и физики (`AnimationSolverService`)
- **Оценка:** 1 сеанс (завершено)

## Цель шага

Закрыть этап `AnimationSolverService` полным регрессионным покрытием в `Universal3DHub.Tests`, проверить отсутствие заглушек/`double.NaN`, перепроверить контракты всех 5 станций и зафиксировать финальный `STATUS: PASS` (`0` ошибок, `0` предупреждений) по `pwsh tools/verify.ps1`.

## Что нужно сделать

1. **`Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs`:**
   - Расширить регрессионное покрытие:
     - Калибровка длин костей после морфинга + Multi-Limb IK (`0`, `2`, `4`, `8` конечностей с `Pole Vector` и `floor_level`).
     - Процедурная анатомия (`tail_wave` без проваливания под `floor_level` для хвоста/наги, `wing_flap` с фазовой задержкой перьев).
     - Жёсткий сокет пропса (`SolveRigidSockets`) при одновременном вращении и смещении родительской кости руки.
     - Триггер `poseDrivenJcmRules` для тела и одежды (`include_clothing_meshes: true/false`).
     - Пружинная физика (`breathing`, `pectorals`, `hair`, `clothing` с `min_inward_angle_deg`, `jewelry_pendulums`) и проверка отсутствия `NaN`/`Infinity` в итоговых треках.
     - Конвертация координат/осей/масштаба (`ConvertTrackForStation`) под все 5 станций (`DAZ`, `Blender`, `Max3ds`, `Unreal`, `Unity`).
2. **`Universal3DHub/Universal3DHub.Tests/LiveBridgeAnimationContractTests.cs`:**
   - Дополнить проверку контрактов всех 5 мостов (`daz_live_exec.dsa`, `blender_live_addon.py`, `max_live_listener.py`, `ue5_live_bridge.py`, `UnityLiveBridge.cs`) и round-trip пайплайна с `BoneMappingService` (`v3.1.0`).
3. **Финальная фиксация этапа:**
   - После прохождения `pwsh tools/verify.ps1` на Windows (`0` ошибок, `0` предупреждений) закрыть `[x] Шаг 7 (T-026)` в `PROMT.md`, `handoff/ROADMAP.md`, `handoff/KNOWN-ISSUES.md` и `handoff/STATE.json`.
