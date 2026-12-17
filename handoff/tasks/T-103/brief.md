# T-103 — Unreal Engine 5: `export_fbx` и `capture_qa_views`

- **Статус:** `done` (проверено на Windows: `verify.ps1 STATUS: PASS`, `250/250` тестов)
- **База:** `0f1f980`
- **Целевой файл:** `Scripts/ue5_live_bridge.py`
- **Патч относительно `0f1f980`:** `handoff/tasks/T-103/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-103/diff.patch`)

## Цель
Добавить в `Scripts/ue5_live_bridge.py`:
1. **`action = "export_fbx"`** внутри `unreal.ScopedEditorTransaction`:
   - `unreal.AssetExportTask` + `unreal.ExporterFBX` + `unreal.FbxExportOption` (Binary `FBX 2014`, без диалогов `prompt=False, automated=True`, поддержка морфов `export_morph_targets`, учёт осей UE5 `+Z up`, `+X forward`, см);
   - разрешение объекта по `assetPath`, выделенным ассетам Content Browser, `target` актору или текущему уровню.
2. **`action = "capture_qa_views"`**:
   - пошаговый неблокирующий захват 3–4 ракурсов уровня (`front`, `side_r`, `back`, `top_3q`) в PNG в `outputDir` через зарегистрированный Slate post-tick callback (`_slate_tick` -> `_step_qa_capture_job`);
   - расчёт `center` и `radius` уровня/цели (`get_actor_bounds`), наведение камеры через `MathLibrary.find_look_at_rotation`, сохранение PNG (`AutomationLibrary.take_high_res_screenshot` / fallback `EditorLevelLibrary.editor_screenshot`);
   - гарантированное восстановление исходного положения и вращения камеры вьюпорта (`saved_loc`, `saved_rot`) при завершении, ошибке или остановке моста.

## Критерии приёмки
1. `python -m py_compile Scripts/ue5_live_bridge.py` завершается без ошибок.
2. `dotnet build Universal3DHub/Universal3DHub.sln -c Release`, `dotnet test Universal3DHub/Universal3DHub.sln -c Release` и `pwsh tools/verify.ps1` завершаются со статусом `STATUS: PASS`.
