# Задача T-015b — Точечная смена материалов Iray/PBR, цвета, прозрачности и карт текстур в DAZ Studio (`set_surface_material`)

- **Статус:** проверена на Windows (`verify.ps1`: 132/132 PASS) и закрыта.
- **Цель:** дать ИИ-Копилоту и рецептам детерминированное управление поверхностями (`DzMaterial`) в DAZ Studio для персонажа, одежды, белья, обуви, украшений и мебели с поддержкой Undo, `Cutout Opacity`, карт `DzImageMgr` и `.duf` material-пресетов.

## Что сделано
1. **`Scripts/daz_live_exec.dsa` (строгий ES5):**
   - Добавлено действие `set_surface_material` (алиасы `daz_material_swap`, `material_texture_swap`) и инспекция `subAction: "list_surfaces"` (без `Undo`).
   - Реализован подбор целевых узлов и поверхностей (`collectSurfaceTargets`) по `target` (точное имя/wildcard), `targetCategory`/`category` (`body`, `clothing`, `underwear`, `shoes`, `jewelry`, `accessories`, `furniture`), `material`/`slot`, `slotPattern`/`pattern` и `slotIndex`.
   - Реализованы 10 пресетов `DAZ_MATERIAL_PRESETS`, изменение цвета `Base Color`/`Diffuse Color`, `Glossy Roughness`, `Metallic Weight`, `Refraction Index`, `Cutout Opacity`, `Translucency Weight`, `Top Coat Weight`, `Emission Color`/`Luminance`, подвязка карт через `App.getImageMgr().getImage(...)` (`diffusePath`, `roughnessPath`, `metallicPath`, `normalPath`, `bumpPath`, `opacityPath`, `emissionPath`) и применение `.duf` пресетов через `applyMaterialPresetDuf` (`ContentMgr.openFile`) с предварительным выделением узла и поверхностей.
   - Мутации обёрнуты в `beginUndo()` / `acceptUndo("Universal3DHub set_surface_material")` / `cancelUndo()`.
2. **C# сервисы, рецепты и Копилот:**
   - `LiveBridgeService.cs`: добавлены `BuildDazMaterialSwapPayload` и `ExecuteDazMaterialSwapAsync`.
   - `PipelineRecipeService.cs`: расширен `CompileMaterialSwap` поддержкой `NodeType.DAZ` (`set_surface_material`, `cutoutOpacity`, `bumpPath`, `opacityPath`, `presetPath`, `subAction: "list_surfaces"`).
   - `AiCopilotViewModel.cs`: подключена маршрутизация `set_surface_material`, `daz_material_swap`, `list_surfaces` и `material_texture_swap` в контексте `DAZ`.
   - `ContextLoaderService.cs` и `Docs/skills/creative_materials_nodes.md`: обновлены инструкции DAZ, примеры `agent_tool` и ключевые слова автоподгрузки скилла материалов.
3. **Тесты:**
   - `Universal3DHub/Universal3DHub.Tests/DazMaterialSwapTests.cs`: проверка `BuildDazMaterialSwapPayload`, компиляции `material_swap` для DAZ, строгого ES5 в `daz_live_exec.dsa`, промпта `ContextLoaderService` и роутинга `AiCopilotViewModel`.

## Приёмка
- На Windows подтверждено `pwsh tools/verify.ps1`: `dotnet build` 0 ошибок/предупреждений, `dotnet test` 132/132 PASS.
