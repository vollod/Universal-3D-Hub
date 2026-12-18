# T-119 — C# Сквозной конвертер материалов и PBR-карт между 6 станциями

- **Цель:** Добавить сквозную конвертацию материалов (`materials_spec.json`) и PBR-текстур между всеми 6 станциями (**DAZ Studio ↔ Blender ↔ 3ds Max ↔ Unreal Engine 5 ↔ inZOI ModKit ↔ Unity**).

## Что реализовано

1. **`Universal3DHub/Universal3DHub/Services/TexturePipelineService.cs`:**
   - Добавлены перечисления `NormalMapConvention` (`Auto`, `OpenGL`, `DirectX`) и `PbrWorkflow` (`Auto`, `MetalRough`, `SpecGloss`), а также модели `PackedChannelPaths` и `MaterialSpecConversionResult`.
   - **`ConvertNormalMapFormat` / `EnsureNormalMapForStation` / `DetectNormalMapConvention` / `ResolveStationNormalConvention`:** автоматическое определение конвенции исходной нормали (по имени файла, метаданным `normalFormat` или `StationCapabilities.ForStation(station).NormalConvention`) и инверсия зелёного канала Y (`255 - G`) только при переходе между `OpenGL` (`DAZ`, `Blender`, `Unity`) и `DirectX` (`Max3ds`, `ModKit`, `Unreal`).
   - **`ConvertOrmToUnityMaskMap` & `ConvertUnityMaskMapToOrm` & `UnpackOrmChannels` & `UnpackUnityMaskMapChannels`:** двунаправленное перепаковывание каналов `_ORM` (`R=AO, G=Roughness, B=Metallic, A=255`) ↔ Unity `_MaskMap` (`R=Metallic, G=AO, B=255, A=Smoothness`) + URP `_MetallicSmoothness`, а также покомпонентная распаковка `*_AO.png`, `*_Roughness.png`, `*_Metallic.png`, `*_Smoothness.png` для Blender / DAZ.
   - **`ConvertSpecGlossToMetalRoughMaps` & `ConvertMetalRoughToSpecGlossMaps`:** попиксельное sRGB ↔ Linear преобразование по формуле glTF 2.0 (`dielectric F0 = 0.04`, `Roughness = 1 - Glossiness`).
   - **`ConvertMaterialsSpecForStation`:** сквозная трансформация `materials_spec.json` и всех привязанных карт (скалярные параметры, SpecGloss ↔ MetalRough, Normal Y-flip, `_ORM` ↔ `_MaskMap`, обновление `coordinateSystem`, `normalFormat`, `workflow`, `targetStation`).

2. **`Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`:**
   - Добавлены методы `ConvertMaterialsSpecForStation`, `ExtractStationMaterialsSpecAsync`, `ApplyMaterialsSpecToStationAsync` и `TransferMaterialsBetweenStationsAsync`.
   - В `ExecuteStationStructuredActionAsync` добавлена маршрутизация структурированных действий `convert_materials_spec`, `extract_materials_spec` и `apply_materials_spec` для всех 6 станций с автоматическим пре-конвертером карт и Blender headless fallback.
