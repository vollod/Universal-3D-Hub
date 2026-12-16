# Задача T-015a — Точечная замена материалов, цветов, пресетов и PBR-текстур в Blender (`material_texture_swap`)

- **Статус:** проверено и закрыто (`pwsh tools/verify.ps1` на Windows: `127/127 PASS`).
- **Цель:** дать ИИ-Копилоту и рецептам надёжное точечное управление материалами в Blender (персонаж, одежда, бельё, обувь, украшения, аксессуары, мебель) с сохранением UV-привязки, корректным `Non-Color` для технических PBR-карт, совместимостью с Blender 4.2–5.2 и автообновлением `materials_spec.json`.

## Что сделано
1. **`Scripts/blender_live_addon.py`:**
   - Унифицировано действие `material_texture_swap` (алиасы `assign_pbr_material`, `swap_material`, `set_material_pbr`).
   - Добавлена фильтрация целей `_resolve_material_swap_targets`:
     - по точному имени объекта или wildcard (`target="Chair_*"`),
     - по категории (`targetCategory`: `body`, `clothing`, `underwear`, `armor`, `shoes`, `jewelry`, `furniture`, `accessories`),
     - по точному имени слота (`material` / `slot`), паттерну (`slotPattern` / `pattern`, например `*skin*`, `*leather*`, `*sofa*`) и индексу `slotIndex`.
   - Добавлены 10 готовых PBR-пресетов (`_MATERIAL_PRESETS`: `skin`, `silk`, `denim`, `fabric`, `leather`, `gold`, `silver`, `chrome`, `wood`, `glass`) и безопасный парсинг цветов `#RRGGBB`/`#RRGGBBAA`/`[0..1]`/`[0..255]`.
   - Реализована подвязка карт (`diffusePath`/`baseColorPath`/`albedoPath`, `roughnessPath`, `metallicPath`, `normalPath`, `aoPath`, `emissionPath`) через `_bind_pbr_texture_slot` с переиспользованием существующих `TEX_IMAGE`/`Mapping`/`UV` нод, умножением `aoPath` на Base Color (`ShaderNodeMix` RGBA `MULTIPLY`), добавлением `ShaderNodeNormalMap` и установкой `Non-Color` (с fallback `Linear`/`Raw`) для технических карт.
   - Совместимость с Blender 4.2–5.2 через `_get_bsdf_input` (`Specular IOR Level`, `Coat Weight`, `Subsurface Weight`, `Transmission Weight`, `Emission Color`, `IOR`, `Alpha`).
   - Добавлена автосинхронизация `_auto_update_materials_spec_json` в `materials_spec.json` (`materialsSpecPath`, `jobDir`, `taskDir` или каталог `.blend`-сцены).
2. **C# сервисы, рецепты и Копилот:**
   - `LiveBridgeService.cs`: добавлены `BuildBlenderMaterialSwapPayload` (очистка `tool`, нормализация `action="material_texture_swap"`, автоподстановка `jobDir`) и `ExecuteBlenderMaterialSwapAsync`.
   - `PipelineRecipeService.cs`: расширен `CompileMaterialSwap` поддержкой `slot`, `slotPattern`, `targetCategory`, `slotIndex`, `preset`, `ior`, `alpha`, `subsurfaceWeight`, `coatWeight`, `transmissionWeight`, `normalStrength`, PBR-карт `*_Path`, `tintTexture`, `jobDir`, `materialsSpecPath` при сохранении обратной совместимости `assign_pbr_material` для базовых вызовов.
   - `AiCopilotViewModel.cs`: подключён прямой роутинг инструментов `material_texture_swap`, `swap_material`, `set_material_pbr`, а также автоподстановка активного `jobDir` и в прямых вызовах, и в цикле `run_recipe`.
   - `ContextLoaderService.cs` и `Docs/skills/creative_materials_nodes.md`: обновлены инструкции, примеры `agent_tool` и ключевые слова автоподгрузки скилла материалов.
3. **Тесты:**
   - `Universal3DHub/Universal3DHub.Tests/BlenderMaterialSwapTests.cs`: тесты `BuildBlenderMaterialSwapPayload`, компиляции расширенного `material_swap`, валидации границ `preset`/`ior`/`alpha`/`normalStrength`/`slotIndex`, проверок реализации в `blender_live_addon.py`, подгрузки скилла в `ContextLoaderService` и маршрутизации в `AiCopilotViewModel`.

## Приёмка
- Локально: `py_compile` Python-скриптов, валидация `handoff/STATE.json` (`turn="agent"`) и `bone_mapping.json`, проверка WebVisualizer (`compile_applet` + `lint_applet`).
- На Windows: ожидается подтверждение `pwsh tools/verify.ps1` (`dotnet build` + `dotnet test`).
