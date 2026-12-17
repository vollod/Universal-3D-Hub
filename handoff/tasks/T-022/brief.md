# T-022 (Шаг 3) — Процедурная анатомия, авто-JCM, пружинная физика, сокеты и конвертер 5 станций

- **Статус:** `[x] PASS (231/231)`
- **Этап:** Математический движок анимации, морфинга и физики (`AnimationSolverService`)
- **Оценка:** 1 сеанс (завершено)

## Цель шага

Дополнить математический движок `AnimationSolverService.cs` полной процедурной биомеханикой, физикой вторичных узлов, жёсткими сокетами пропсов и универсальным конвертером запечённых дорожек под все 5 станций:
- **`SolveProceduralAnatomy`:** бегущая синусоида по цепям `tailChains` (хвост, тело змеи/наги, щупальца) с защитой от проваливания под `floor_level`; симметричная маховая биомеханика `wingChains` с фазовой задержкой перьев.
- **`SolvePoseDrivenMorphs`:** расчёт `SmoothStep` корректирующих морфов (`pJCM*`, `JCM*`, складки одежды) по углам костей и правилам `poseDrivenJcmRules`.
- **`ApplyProceduralPhysics`:** дыхание (`breathing`), полунеявный Эйлер Spring-Damper для `pectorals`, `hair` и `clothing` с `chain_delay` и ограничением `min_inward_angle_deg`, маятниковая динамика `jewelry_pendulums`.
- **`SolveRigidSockets`:** матричная привязка пропсов ($M_{local} = M_{parent}^{-1} \cdot M_{prop}$, $M_{prop}(t) = M_{parent}(t) \cdot M_{local}$) к костям кисти/головы/спины без отставания и сползания при вращении.
- **`ConvertTrackForStation`:** экспорт `BakedAnimationTrack` между станциями (`DAZ`, `Blender`, `3ds Max`, `UE5`, `Unity`) с пересчётом осей, масштаба (`0.01` м для Unity), имён костей и формата вращений.

## Что нужно сделать

1. Расширить `Universal3DHub/Universal3DHub/Services/AnimationSolverService.cs` и интегрировать проходы `SolveProceduralAnatomy`, `ApplyProceduralPhysics`, `SolveRigidSockets`, `SolvePoseDrivenMorphs` и `ConvertTrackForStation` в основной пайплайн `SolveTransition`.
2. Проверить/уточнить `AnimationSolverModels.cs`, если требуются вспомогательные поля на `BakedAnimationTrack` (например, `PropNodes` или метаданные конвертации).
3. Добавить в `Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs` тесты:
   - бегущей волны `tail_wave` наги с удержанием всех звеньев $\ge$ `floor_level`;
   - махов крыльев `wing_flap` с лево/правой симметрией и задержкой дистальных звеньев;
   - жёсткого сокета пропса в руке при наклоне/вращении запястья (`M_local` инвариантен!);
   - срабатывания `poseDrivenJcmRules` (`SmoothStep`) одновременно для морфов тела и одежды;
   - пружинной физики `pectorals`, `hair`, `clothing` (`min_inward_angle_deg`) и `jewelry_pendulums`;
   - конвертации готового `BakedAnimationTrack` под все 5 станций (`DAZ`, `Blender`, `Max3ds`, `Unreal`, `Unity`).
