# T-127 — 3ds Max: `import_reconstructed_asset`

- **База:** `341fd84` (`main` HEAD)
- **Файл:** `Scripts/max_live_listener.py`
- **Статус:** `awaiting_windows_verify`

## Что сделано
1. В `_run_structured_action` (внутри существующего `with pymxs.undo(True, ...):`) зарегистрирована команда `import_reconstructed_asset` (алиас `i23d_import_reconstructed_asset`).
2. Добавлены хелперы `_load_json_dict`, `_node_unique_key`, `_normalize_i23d_token`, `_extract_active_spec_components`, `_configure_silent_max_importer`, `_node_has_modifier_class`, `_find_node_modifier_by_class`, `_build_reconstructed_physical_material` и основной обработчик `_import_reconstructed_asset`.
3. Поддержано:
   - Безопасная установка единиц `Centimeters`, восстановление `selection` и `maxCommandPanelMode` и `rt.redrawViews()` в `try/finally`.
   - Чтение опциональных `i23d_spec.json` (`specPath`) и `i23d_report.json` (`reportPath`) с явными оверрайдами из payload.
   - Прямой тихий импорт `.fbx` / `.obj` через `rt.importFile(..., rt.name("noPrompt"))` с трекингом новых Geometry-узлов (для `.glb`/`.gltf` возвращается честная ошибка с указанием пройти через Blender `reconstruct_and_clean_mesh`).
   - Поддержка режима `TextureOnlyFromImage` без `meshPath` (наложение материалов на существующие `target`-узлы).
   - `ResetXForm` + `collapseStack` только при отсутствии `Skin`, выравнивание pivot к нижней центральной точке и перенос в `(0, 0, floorZ)`.
   - Опциональный `ProOptimizer` с `KeepTextures = True`, `KeepUV`, `KeepNormals`, `KeepVC`, `VertexPercent`/`VertexCount` (перед `Skin`, если он есть).
   - Сборка `PhysicalMaterial` по активным компонентам спеки: серый студийный материал для `MeshOnlyGray`, карта `Vertex_Color(channel=0)` для `MeshWithVertexColor`/`colors`, PBR-карты `_D`, `_N` (DirectX по умолчанию, инверсия Y только для OpenGL), `_ORM` (`Roughness_G` / `Metallic_B`), `_R`, `_M`, `_Opacity`, `_E` с переиспользованием `_create_max_bitmap_tex`, `_wrap_normal_bump`, `_wrap_orm_channel`.
   - Модификаторы по правилам `Docs/skills/max_cloth_and_skin.md`: `Edit_Poly` (опц.), `Skin_Wrap` с реальным поиском `skinWrapTarget` в сцене (честное предупреждение, если меш не найден), `Cloth` с опциональной коллизией `collisionBody`, и принудительный `Skin.bone_Limit = 4`.

## Проверка
- Linux: `python3 -m py_compile Scripts/max_live_listener.py`, `git apply --check --ignore-whitespace handoff/tasks/T-127/diff.patch`.
- Windows: `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1` в `D:\AAUniversal3DHub_GitHub\Universal3DHub`.
