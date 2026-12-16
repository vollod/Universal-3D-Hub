# Задача T-014b — Послойная подгонка одежды и жёсткое крепление украшений в Blender (`fit_clothing_layers` / `rigid_bone_attach`)

- **Статус:** проверено и закрыто (`verify.ps1` на Windows: `dotnet build` 0 ошибок, `dotnet test` 118/118 PASS, `py_compile` и `bone_mapping.json ok`; `STATE.json` `turn` исправлен обратно на `agent`).
- **Цель:** обеспечить в Blender детерминированную послойную посадку гардероба (`body → underwear → clothing → armor/accessories → shoes → jewelry`) с защитой Shape Keys, жёсткой привязкой украшений/очков/серёг к костям без `Shrinkwrap` и проверкой клиппинга через `validate_scene_qa`.

## Что сделано
1. **`Scripts/blender_live_addon.py`:**
   - Добавлен стек приоритетов слоёв (`_WARDROBE_LAYER_PRIORITY`: `body(0) → underwear(1) → clothing(2) → armor(3) → shoes(4) → jewelry(5)`) и дефолтные отступы `_DEFAULT_LAYER_OFFSET_M` (`underwear=0.002 м`, `clothing=0.0045 м`, `armor=0.007 м`, `shoes=0.0035 м`).
   - Реализовано действие `fit_clothing_layers`:
     - упорядочивает слои (явный массив `layers`, `items` или автообнаружение);
     - для мягких слоёв применяет `SHRINKWRAP` (`OUTSIDE_SURFACE` по телу и `OUTSIDE` по уже посаженным внутренним слоям) с сохранением Shape Keys через `_apply_or_bake_modifier_safe` (`depsgraph` → `Basis`), переносит веса (`_transfer_weights_with_shape_key_safety`: `DATA_TRANSFER` / `op_data_transfer` / `KDTree` fallback + `Armature` + `limit/normalize`), добавляет/запекает `CORRECTIVE_SMOOTH` (`ORCO`, `use_pin_boundary=True`) и замеряет пересечения `BVHTree`;
     - для `jewelry` / `mode="rigid"` / при указанной кости автоматически вызывает жёсткое крепление вместо `Shrinkwrap`;
     - при `validateQa: true` запускает `_validate_scene_qa` для проверки отсутствия просвечивания кожи и нижнего белья.
   - Реализовано действие `rigid_bone_attach` (алиасы `attach_rigid_to_bone`, `bone_attach_rigid`): очищает `SHRINKWRAP`, подбирает целевую кость (`head`, `neck_01`, `hand_l`/`hand_r`, `foot_l`/`foot_r`, `pelvis`, `spine_*`) с учётом алиасов скелетов DAZ/UE5/Unity и крепит объект в режиме `bone_parent`, `child_of` или `vertex_group` (вес `1.0`).
   - Расширены `_classify_qa_layer` и `_validate_scene_qa` для проверки клиппинга `body ↔ (underwear/clothing/armor/shoes/furniture)` и `underwear ↔ (clothing/armor)`.
2. **C# сервисы, рецепты и Копилот:**
   - `LiveBridgeService.cs`: добавлены `BuildBlenderFitLayersPayload`, `BuildBlenderRigidBoneAttachPayload`, `ExecuteBlenderFitLayersAsync`, `ExecuteBlenderRigidBoneAttachAsync`.
   - `PipelineRecipeService.cs`: расширен рецепт `fit_clothing` поддержкой параметра `layers` (валидация категорий, `offset`, `mode`, `wrapMode`, `bone`) и генерацией шага `fit_clothing_layers`.
   - `AiCopilotViewModel.cs`: подключена маршрутизация инструментов `fit_clothing_layers`, `fit_layers`, `layered_fit_clothing`, `rigid_bone_attach`, `attach_rigid_to_bone` с автовыводом QA-отчёта.
   - `ContextLoaderService.cs` и `Docs/skills/daz_cross_gen_clothing.md`: добавлены инструкции и примеры `fit_clothing_layers` и `rigid_bone_attach`, а скилл одежды теперь подгружается и в контексте `Blender`.
3. **Тесты:**
   - `Universal3DHub/Universal3DHub.Tests/BlenderLayeredClothingTests.cs`: проверка нормализации payload, компиляции рецептов с `layers`, валидации неверных параметров, наличия всех ключевых узлов в `blender_live_addon.py`, промпта `ContextLoaderService` и роутинга `AiCopilotViewModel`.

## Приёмка
- Windows `verify.ps1`: `dotnet build` (`0` предупреждений, `0` ошибок), `dotnet test` (**118/118 PASS**), `py_compile`, `bone_mapping.json ok`. Единственное падение было связано с тем, что в `handoff/STATE.json` стояло `"turn": "verify"` вместо `"agent"`/`"gemini"` — исправлено на `"turn": "agent"` и закрыто на `T-014b`.
