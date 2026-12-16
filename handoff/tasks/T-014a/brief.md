# T-014a — DAZ слои и управление гардеробом (`daz_wardrobe`)

- **Статус:** проверено и закрыто (`pwsh tools/verify.ps1` на Windows: `108/108 PASS`)
- **База:** `0c1c726` + закрытый `T-013` (`104/104 PASS`)
- **Тип:** гардероб DAZ (`list_attached_items`, `remove_or_hide_items`, `equip_and_fit`, компенсация каблука)
- **Оценка:** 2–3 дня (подшаг 1 из 2 для `T-014`)

## Цель
Дать Копилоту детерминированное управление слоями гардероба на фигуре DAZ Studio (`underwear`, `clothing`, `shoes`, `accessories`, `jewelry`, `hair`, `anatomy`): инвентаризацию, снятие/скрытие и надевание `.duf` с `Fit To`, привязкой жёстких аксессуаров к костям и компенсацией высоты пола при надевании/снятии обуви на каблуке.

## Что сделано
1. `Scripts/daz_live_exec.dsa` (строгий ES5):
   - Добавлена классификация узлов (`classifyWardrobeCategory`, `matchesWardrobeCategoryFilter` включая `all_clothing`).
   - Реализован action `wardrobe_action` (`daz_wardrobe`):
     - `list_attached_items` (без `Undo`): возвращает все привязанные фигуры (`getFollowTarget`) и дочерние узлы на костях с категориями, видимостью и `worldBoxMinYCm`.
     - `remove_or_hide_items` (с `beginUndo()`/`acceptUndo()`): снимает (`Scene.removeNode`) или скрывает/показывает по именам и/или категории с поддержкой `exclude` и возвратом опоры пола при снятии обуви.
     - `equip_and_fit` (с `beginUndo()`/`acceptUndo()`): загружает `.duf` в режиме Merge, при необходимости заменяет тот же слой (`replaceSameCategory`), выполняет `setFollowTarget` или привязку к кости (`attachToBone`) и компенсирует высоту пола/каблука (`adjustTargetFloorCompensationCm`).
2. `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs` и `ViewModels/AiCopilotViewModel.cs`: добавлены `BuildDazWardrobePayload`, `ExecuteDazWardrobeActionAsync` и маршрутизация `wardrobe_action` (+ алиасов `list_attached_items`, `remove_or_hide_items`, `equip_and_fit`).
3. `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs` и `Docs/skills/daz_cross_gen_clothing.md`: документированы инструменты гардероба и расширены триггеры `wantsClothing`.
4. `Universal3DHub/Universal3DHub.Tests/DazWardrobeTests.cs`: добавлены 4 юнит-теста.

## Критерии приёмки
1. `pwsh tools/verify.ps1` на Windows полностью зелёный (`STATUS: PASS`, 108/108 тестов).
2. `Scripts/daz_live_exec.dsa` соответствует строгому ES5, мутации гардероба обёрнуты в `beginUndo()` / `acceptUndo(...)`.
