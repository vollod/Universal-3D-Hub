# T-012a — Параметрическое моделирование ИИ-моделью в Blender (геометрия и модификаторы)

- **Статус:** проверена и закрыта (`verify.ps1`: `STATUS: PASS`, 99/99)
- **База:** `9064fe7` + локальные патчи `T-001`..`T-008`
- **Тип:** моделирование / геометрия / Blender `bpy` + `bmesh`
- **Оценка:** 2–3 дня (подшаг 1 из 2; следующий — `T-012b`)

## Симптом или цель

Локальная ИИ-модель должна создавать пропсы, детали одежды, аксессуары и части существ через структурированные и отменяемые (`Undo`) JSON-инструменты вместо хрупкого сырого `exec_blender`, с гарантией совместимости с Blender 4.2–5.2 (без `use_auto_smooth`) и защитой существующих Shape Keys.

## Что сделано

1. `Scripts/blender_ops_modeling.py` (новый модуль, автоматически копируется в билд и синхронизируется `AppSettings.SyncBundledScripts`):
   - `create_primitive_part` — создание `cube`, `cylinder`, `sphere`, `icosphere`, `cone`, `torus`, `plane`, `grid` и 3D-кривых Безье/NURBS (`bezier_curve`/`curve` с `bevelDepth`/`points`/`cyclic`), настройка габаритов, гладкого шейдинга без `use_auto_smooth` и опциональная жёсткая привязка к объекту или конкретной кости арматуры (`parent_type='BONE'`);
   - `edit_mesh_bmesh` — параметрическое редактирование `bmesh` по зонам (`all`, `bbox`, `vertex_group`, `side`) для операций `translate` (с `proportionalRadius`), `scale`, `rotate`, `smooth`, `inflate`/`taper`, `extrude`, `inset`, `bevel`, `bisect`, `recalc_normals` с блокировкой деструктивных топологических операций при наличии Shape Keys;
   - `add_or_apply_modifier` — добавление, настройка, удаление и применение `SUBSURF`, `SOLIDIFY`, `MIRROR`, `BEVEL`, `SHRINKWRAP`, `BOOLEAN`, `DISPLACE`, `LATTICE`, `DATA_TRANSFER`, `DECIMATE`, `SMOOTH`, `CORRECTIVE_SMOOTH`, `WEIGHTED_NORMAL`, `TRIANGULATE` с блокировкой `modifier_apply` для модификаторов смены топологии при наличии Shape Keys и безопасным запеканием деформационных модификаторов в `Basis` через `evaluated_depsgraph_get()`.
2. `Scripts/blender_live_addon.py` — подключён импорт `blender_ops_modeling` и маршрутизация действий `create_primitive_part`, `edit_mesh_bmesh`, `add_or_apply_modifier` в `_run_structured_action`.
3. `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs` — добавлены примеры вызова 3 действий моделирования в системный промпт агента Blender.
4. `Universal3DHub/Universal3DHub.Tests/BlenderModelingOpsTests.cs` — добавлены 4 юнит-теста на наличие операций/модификаторов, защиту Shape Keys, диспетчеризацию в `blender_live_addon.py`, промпт и синхронизацию нового модуля.

## Критерии приёмки

1. `pwsh tools/verify.ps1` полностью зелёный (`STATUS: PASS`, все тесты и `py_compile` проходят).
2. `blender_ops_modeling.py` синхронизируется `AppSettings.EnsureWorkspaceDirectories` в `ScriptsDirectory`.
3. Деструктивные операции `edit_mesh_bmesh` и `add_or_apply_modifier` защищают Shape Keys и не используют удалённый `mesh.use_auto_smooth`.
