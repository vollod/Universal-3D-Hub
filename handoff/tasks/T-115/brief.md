# Задача T-115: 3ds Max — `validate_scene_qa` и детерминированные модификаторы (`ProOptimizer`, `Edit_Poly`, `align_pivot_origin`)

## Контекст
Предыдущий шаг `T-114` закрыт на Windows (`verify.ps1 STATUS: PASS`, `264/264` тестов, 0 предупреждений).
В `Scripts/max_live_listener.py` добавляется полный геометрический QA-аудит сцены 3ds Max и безопасные операции оптимизации/выравнивания пивота.

## Что сделано
- В `Scripts/max_live_listener.py` добавлены:
  - **`validate_scene_qa`** (read-only с восстановлением выделения/панели в `try/finally`):
    - **Skin (`<= 4` влияний)**: проверка `m.bone_Limit` и выборочный аудит `skinOps.GetVertexWeightCount` + суммы весов вершин (`skin_bone_limit_exceeded`, `skin_vertex_influences_exceeded`, `unnormalized_skin_weights`).
    - **UV / UV1**: проверка базового UV0 (`Map Channel 1`) и Lightmap UV1 (`Map Channel 2`, строго `error` при `requireUv1=True`).
    - **XForm**: проверка `NaN/Inf`, отрицательного масштаба/детерминанта (`negative_scale_xform`), несброшенного масштаба (`unreset_xform`) и поворота на скинутых узлах.
    - **Нормали и сглаживание**: NaN вершин/нормалей граней и доля граней без Smoothing Groups.
    - **Материалы и пол**: пустые слоты / `Multimaterial` (`None`) и зазор относительно `floorZ` (в см).
  - **`optimize_mesh_prooptimizer`** (синонимы `prooptimizer`, `optimize_mesh`, внутри `pymxs.undo`): добавляет `rt.ProOptimizer` (аккуратно перед `Skin`, если `preserveSkin=True`), сохраняет UV/нормали/границы (`KeepUV`, `KeepNormals`, `MergePoints`, `KeepMaterialBoundaries`), вызывает `Calculate = True` и опционально `Edit_Poly` / `collapseStack`.
  - **`align_pivot_origin`** (синонимы `align_pivot`, `center_pivot_origin`, внутри `pymxs.undo`): выравнивает `pivot` (`origin`, `bottom_center`, `center`, `custom`), поддерживает `moveToOrigin`, безопасный `resetXForm` (с защитой от поломки `Skin`) и `addEditPoly`.
  - **`add_edit_poly`** (синоним `edit_poly`, внутри `pymxs.undo`): добавляет модификатор `rt.Edit_Poly()` к целевым `GeometryClass`-объектам.

## Критерий приёмки
- `python -m py_compile Scripts/max_live_listener.py` без ошибок.
- Чистое наложение патча `handoff/tasks/T-115/diff.patch` поверх состояния `T-114` (`git apply --check --ignore-whitespace`).
- `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1` → `STATUS: PASS`.
