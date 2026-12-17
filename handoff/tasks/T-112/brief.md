# T-112 — Blender: единый пресетный `export_fbx` под все 6 станций

- **Статус:** `awaiting_windows_verify`
- **База:** `409b0d8` (`Scripts/blender_live_addon.py`)
- **Целевые файлы:**
  - `Scripts/blender_live_addon.py`
- **Патч относительно `409b0d8`:** `handoff/tasks/T-112/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-112/diff.patch`)

## Цель
1. Добавить единый `action="export_fbx"` в `Scripts/blender_live_addon.py` с параметром `targetEngine`/`preset` (`modkit`, `ue5`, `unity`, `daz`, `max`, `blender`), осями (`axis_forward`/`axis_up`), масштабом (`FBX_SCALE_UNITS` для Unity, `FBX_SCALE_NONE` для остальных), `armature_nodetype="NULL"` (принудительно для ModKit), `add_leaf_bones=False`, `mesh_smooth_type="FACE"`, изоляцией выделения по `target` (с восстановлением в `finally`) и `bpy.ops.ed.undo_push`.
2. Сохранить обратную совместимость `export_modkit_fbx`, `export_ue5_fbx`, `export_unity_fbx`, `export_daz_fbx` через единый helper `_export_fbx_with_preset`.

## Критерии приёмки
1. `python -m py_compile Scripts/blender_live_addon.py`.
2. `pwsh tools/verify.ps1` возвращает `STATUS: PASS` (0 warnings, 0 errors, 264/264 теста зелёные).
