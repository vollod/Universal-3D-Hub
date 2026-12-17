# T-101 — DAZ Studio: `export_fbx` и расширенный `inspect_scene`

- **Статус:** `done` (проверено на Windows: `verify.ps1 STATUS: PASS`, `250/250` тестов)
- **База:** `0f1f980`
- **Целевой файл:** `Scripts/daz_live_exec.dsa`
- **Патч относительно `0f1f980`:** `handoff/tasks/T-101/diff.patch` (`git apply handoff/tasks/T-101/diff.patch`)

## Цель
Добавить в `Scripts/daz_live_exec.dsa`:
1. **`action = "export_fbx"`** через `App.getExportMgr().findExporterByClassName("DzFbxExporter")` (по аналогии с `Scripts/daz_bridge.dsa:257-360`):
   - экспорт в **FBX Binary** (`FBX 2014 -- Binary`), без камер и света, с поддержкой морфов (`doMorphs`), с управляемыми флагами выделенных узлов / `target` (с сохранением/восстановлением выделения в `finally`) и учётом осей (`+Y up`, `+Z forward`, `1.0` см);
   - выполнение строго внутри `beginUndo()` / `acceptUndo("Universal3DHub export_fbx")` (и `cancelUndo()` в `catch`).
   - вернуть `{ ok: true, output: "...", data: { exportedPath, nodeCount, selectedOnly, includeMorphs, includeAnimation, fbxFormat, coordinateSystem } }`.
2. **Расширенный `inspect_scene` (`inspectCurrentScene`):**
   - добавить сводный список **ненулевых морфов/свойств** по сцене (`collectSceneNonZeroMorphs` -> `nonZeroMorphsCount`, `nonZeroMorphs`);
   - добавить проверку файла `daz_heartbeat.txt` в папке моста (`readHeartbeatStatus` -> `heartbeat: { path, exists, lastBeatMs, ageMs, alive }`) и `coordinateSystem`.

## Ограничения
- **Строго ES5!** Никаких `let`, `const`, стрелочных функций `=>`, шаблонных строк `` `...` ``, деструктуризации или default-параметров.
- Не менять формат существующих `actions` (`set_morphs`, `capture_qa_views`, `daz_material_swap`, `apply_baked_animation`, `wardrobe_action`).
- Не включать в патч никакие бинарные/контентные ассеты DAZ (`.duf`, морфы, текстуры).

## Критерии приёмки
1. В `Scripts/daz_live_exec.dsa` реализованы `export_fbx` и поля `nonZeroMorphs` + `heartbeat` в `inspectCurrentScene`.
2. Синтаксическая проверка не находит ни одного `let`, `const`, `=>` или `` ` `` вне комментариев/строк (`ES5_ISSUES: 0`).
3. `dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64` и `dotnet test Universal3DHub/Universal3DHub.sln -c Release` (или `pwsh tools/verify.ps1`) завершаются со статусом `PASS` (`0` ошибок, `0` предупреждений).
