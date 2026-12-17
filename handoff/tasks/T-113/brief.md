# T-113 — Blender: генераторы коллизий `UCX` и `LOD`-уровней

- **Статус:** `awaiting_windows_verify`
- **База:** `409b0d8` + `T-112` (`Scripts/blender_live_addon.py`)
- **Целевые файлы:**
  - `Scripts/blender_ops_modeling.py`
  - `Scripts/blender_live_addon.py`
- **Патч поверх `T-112`:** `handoff/tasks/T-113/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-113/diff.patch`)

## Цель
1. Добавить `generate_collision_ucx` (алиасы `generate_ucx`, `create_collision_ucx`) в `Scripts/blender_ops_modeling.py` + `Scripts/blender_live_addon.py`:
   - построение упрощённых выпуклых коллизий `UCX_<Mesh>` (`bmesh.ops.convex_hull` или `box`, пересчёт нормалей, при превышении `maxFaces` упрощение Decimate + повторный `convex_hull`), wireframe-отображение, скрытие от рендера, очистка материалов и `bpy.ops.ed.undo_push`.
2. Добавить `generate_lods` (алиас `create_lods`) в `Scripts/blender_ops_modeling.py` + `Scripts/blender_live_addon.py`:
   - генерация `<Mesh>_LOD0` / `<Mesh>_LOD1` / `<Mesh>_LOD2` (настраиваемые `ratios`, по умолчанию `[1.0, 0.5, 0.25]`);
   - защита Shape Keys (`shapeKeyStrategy="protect_stack"` по умолчанию оставляет `DECIMATE` в стеке без разрушительного `modifier_apply`, исходный меш не изменяется);
   - полигональное сглаживание через `_set_smooth_shading` без устаревшего API Blender, с `bpy.ops.ed.undo_push`.

## Критерии приёмки
1. `python -m py_compile Scripts/blender_ops_modeling.py Scripts/blender_live_addon.py` и отсутствие устаревшего `use_auto_smooth`.
2. `pwsh tools/verify.ps1` возвращает `STATUS: PASS` (0 warnings, 0 errors, 264/264 теста зелёные).
