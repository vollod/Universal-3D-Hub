# T-102 — 3ds Max: `capture_qa_views` (4 ракурса PNG)

- **Статус:** `done` (проверено на Windows: `verify.ps1 STATUS: PASS`, `250/250` тестов)
- **База:** `0f1f980`
- **Целевой файл:** `Scripts/max_live_listener.py`
- **Патч относительно `0f1f980`:** `handoff/tasks/T-102/diff.patch` (`git apply handoff/tasks/T-102/diff.patch`)

## Цель
Добавить в `Scripts/max_live_listener.py`:
1. **`action = "capture_qa_views"`** в `_run_structured_action` (внутри `with pymxs.undo(True, ...)`):
   - захват 4 ракурсов (`front`, `side_r`, `back`, `top_3q`) в PNG в папку `outputDir` (с префиксом `prefix`, разрешением `resolution`, по умолчанию `[512, 512]`);
   - расчёт центра и радиуса цели/выделения/сцены в системных единицах 3ds Max (`+Z up`, `-Y forward`, дистанция минимум ~85 см);
   - быстрый захват вьюпорта через `rt.gw.getViewportDib()` (или `rt.viewport.getViewportDib()`) с масштабированием через `rt.copy` и fallback в offscreen `rt.render(..., vfb=False)`;
   - сохранение и гарантированное восстановление исходной камеры, типа вьюпорта, матрицы вида (`prev_cam`, `prev_type`, `prev_tm`) и удаление временной камеры `_Hub_QA_Cam` + цели в `try/finally`;
   - возврат совместимой с DAZ/Blender структуры `{ outputDir, views, imagePaths, resolution, captureMode, coordinateSystem }`.

## Критерии приёмки
1. `python -m py_compile Scripts/max_live_listener.py` завершается без ошибок.
2. `dotnet test Universal3DHub/Universal3DHub.sln -c Release` и `pwsh tools/verify.ps1` завершаются со статусом `STATUS: PASS`.
