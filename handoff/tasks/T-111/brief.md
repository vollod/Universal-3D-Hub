# T-111 — DAZ Studio: `extract_materials_spec` (Iray → JSON)

- **Статус:** `awaiting_windows_verify`
- **База:** `409b0d8` + `T-110` (`Scripts/daz_live_exec.dsa`)
- **Целевые файлы:**
  - `Scripts/daz_live_exec.dsa`
- **Патч поверх `T-110`:** `handoff/tasks/T-111/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-111/diff.patch`)

## Цель
1. Добавить read-only `action="extract_materials_spec"` (алиас `extract_materials`) в `Scripts/daz_live_exec.dsa` (строго ES5):
   - извлечение параметров поверхностей `DzMaterial` / `DzIrayUberMaterial` (`Base Color`, `Roughness` / fallback `1 - Glossiness`, `Metallic`, `Specular`, `IOR`, `Cutout Opacity`, `Subsurface Weight`, `Coat Weight`, `Emission Color`/`Strength`);
   - извлечение абсолютных путей текстур (`textures`: `diffuse`, `roughness`, `metallic`, `normal`, `bump`, `opacity`, `emission`) и сводного списка `textureFiles`;
   - классификация `alphaMode` (`OPAQUE` / `MASK` / `BLEND`), дедупликация с сохранением различных текстур и опциональная запись `materials_spec.json` на диск (`path`/`outputPath`/`specPath`/`outputDir`).

## Критерии приёмки
1. Строгий синтаксис ES5 (без `let`, `const`, `=>`, шаблонных строк `` `...` `` вне комментариев и строковых литералов).
2. `pwsh tools/verify.ps1` возвращает `STATUS: PASS` (0 warnings, 0 errors, 264/264 теста зелёные).
