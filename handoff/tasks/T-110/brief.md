# T-110 — DAZ Studio: `preflight_export` и `detect_generation`

- **Статус:** `awaiting_windows_verify`
- **База:** `409b0d8` (`409b0d82e985ff8001e4261090907472348cd495`)
- **Целевые файлы:**
  - `Scripts/daz_live_exec.dsa`
- **Патч относительно `409b0d8`:** `handoff/tasks/T-110/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-110/diff.patch`)

## Цель
1. Добавить read-only `action="detect_generation"` в `Scripts/daz_live_exec.dsa`:
   - определение поколения фигуры Genesis 1–9 (`G1`, `G2F`/`G2M`, `G3F`/`G3M`, `G8F`/`G8M`, `G8.1F`/`G8.1M`, `G9`/`G9F`/`G9M`) по костям, модификаторам (FACS/Genesis) и URI/именам;
   - аудит коллизий имён и меток узлов в сцене перед экспортом (`nameCollisions`, `caseInsensitiveNameCollisions`, `labelCollisions`, выборка совпадений имён костей).
2. Добавить mutating `action="preflight_export"` в `Scripts/daz_live_exec.dsa` внутри `beginUndo()` / `acceptUndo()` / `cancelUndo()`:
   - скрытие ресниц/слёзных оболочек (`eyelash`, `lashes`, `tear`, `eyemoisture`), бровей (`eyebrow`, `brow`) и геошеллов (`DzGeometryShellNode`) без скрытия корневой фигуры персонажа;
   - сброс `Mesh Resolution` -> `Base` (`0`) и свойств/модификаторов `SubDivision Level` / `ViewSubDLevel` / `RenderSubDLevel` -> `0`;
   - программная заморозка/отключение dForce симуляции (`Freeze Simulation = true`, `Visible in Simulation = false` на узле, dForce-модификаторах и свойствах симуляции материалов без открытия модальных диалогов);
   - возврат отчёта (`hiddenNodes`, `subdResetNodes`, `dforceFrozenItems`, `generation`).

## Критерии приёмки
1. Строгий синтаксис ES5 (без `let`, `const`, `=>`, шаблонных строк `` `...` `` вне комментариев и строковых литералов) — проверяется `DazScriptEs5LinterTests`.
2. `pwsh tools/verify.ps1` возвращает `STATUS: PASS` (0 warnings, 0 errors, все тесты зелёные).
