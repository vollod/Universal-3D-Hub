# T-126 — Фаза 3: Blender `reconstruct_and_clean_mesh`

- **Цель:** Добавить в `Scripts/blender_ops_modeling.py` и подключить в `Scripts/blender_live_addon.py` операцию `reconstruct_and_clean_mesh` (алиас `i23d_reconstruct_and_clean`) для доводки сгенерированных по фото кандидатов (`.glb`/`.obj`/`.fbx`) в Blender 4.2–5.2.

## Что реализовано

1. **`Scripts/blender_ops_modeling.py`:**
   - Импорт кандидатов (`.glb`/`.gltf`/`.obj`/`.fbx`) из `candidatePaths`, `i23d_report.json` или очистка активного меша сцены.
   - Выравнивание низа bbox на `Z=0` и перенос пивота в `(0, 0, 0)` (`+Z up`) с `bpy.ops.ed.undo_push`.
   - До `3` итераций очистки: опциональные `VOXEL REMESH`, `BOOLEAN DIFFERENCE`, `DECIMATE` под бюджет полигонов, `SMOOTH`, `remove_doubles` и `recalc_face_normals` (без `use_auto_smooth`).
   - Исполнение активных компонентов `i23d_spec.json`: `uv` (`UVMap` + `UVMap_Light` `smart_project`/`pack_islands`, цель `>= 95%`), `colors` (`BYTE_COLOR` или запекание `T_<Asset>_D.png`), `rig` (`fit_clothing_layers`, `CLOTH`, базовый `Armature` с `archetypeLimbPresets`).
   - Сравнение 4 QA-ракурсов (`front`, `side_r`, `back`, `top_3q`) через `render_fn`, скоринг и выбор лучшего `seed`, опциональное удаление отклонённых кандидатов и вызов `qa_fn`.

2. **`Scripts/blender_live_addon.py`:**
   - Диспетчеризация `reconstruct_and_clean_mesh` / `i23d_reconstruct_and_clean` с передачей `render_fn=_render_qa_views`, `qa_fn=_validate_scene_qa`, `fit_clothing_fn=_fit_clothing_layers`.

## Проверка

- `python -m py_compile Scripts/blender_ops_modeling.py Scripts/blender_live_addon.py`
- `powershell -ExecutionPolicy Bypass -File tools\verify.ps1` (`STATUS: PASS`)
