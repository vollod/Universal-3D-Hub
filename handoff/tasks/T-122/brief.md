# T-122 — inZOI ModKit: сверка A-позы/роста Zoi, дескрипторы и обратный разбор

- **Цель:** Добавить детерминированную сверку роста Zoi (`165–175` см), углов эталонной A-позы и смещения каблука (`heelOffsetCm`), генерацию метаданных мода (`mod_descriptor.json`), а также полный обратный разбор пакетов inZOI ModKit (`.fbx` + PBR-текстуры `_D` / DirectX `_N` / `_ORM` / `_M`) обратно в Blender / DAZ Studio.

## Что реализовано

1. **`Scripts/blender_worker.py`:**
   - Добавлена функция `measure_zoi_posture_and_heel` (замер роста `totalHeightCm` в пределах `165–175` см, углов A-позы `upperArmDownDeg` ≈ `-49.97°`, `elbowForwardBendDeg` ≈ `+35.92°`, `thighOutwardSplayDeg` ≈ `+2.50°` с допусками, нижней точки `minZCm` и `heelOffsetCm` с записью `zoi_posture_metrics.json`).
   - Добавлена функция `apply_heel_offset_grounding`: выравнивание мешей по полу `Z=0` и компенсация каблука `heelOffsetCm` (при сохранении `root=(0,0,0)` для скелета).
   - Добавлена функция `build_mod_descriptor_payload` для формирования `mod_descriptor.json` рядом с `manifest.json`.
   - Реализованы `strip_ucx_collision_meshes` и операция `operation == "unpack_modkit"` + исправление порядка осей для `ToDaz` (`Z-Up` для коррекции позы, обратного масштаба `uniformHeightScaleToDaz` ≈ `1.0593` и ре-таргетинга `InzoiBase -> Genesis`, и только затем разворот `Z-Up -> Y-Up` перед `export_fbx_for_daz`).

2. **`Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs`:**
   - Расширены модели `ModKitPrepareOptions`, `ModKitQaChecks`, `ModKitQaReport`, `ModKitPackageResult` (обратно-совместимо со значениями по умолчанию) и добавлены `ModKitZoiPostureMetrics`, `ModKitModDescriptor`, `ModKitUnpackProvenance`, `ModKitUnpackResult`.
   - В `PrepareModKitPackageAsync` добавлена сверка роста Zoi (`165–175` см, защита от метрового масштаба `< 5` см), углов A-позы, смещения каблука `heelOffsetCm` и приземления по `MinZ`, а также генерация `mod_descriptor.json` (с копированием в `Outbox/Job_<JobId>/`).
   - Реализован `UnpackModKitAssetAsync` (и интеграция в `ExportToWorkspaceAsync` в `Auto`-режиме): копирование FBX, чтение `mod_descriptor.json`, опциональный Blender `unpack_modkit`, обратная распаковка текстур (`_D` -> Diffuse, DirectX `_N` -> OpenGL Normal с Y-инверсией зелёного канала, `_ORM` -> `_AO` / `_Roughness` / `_Metallic`, `_M` -> Opacity), формирование OpenGL `materials_spec.json` и сохранение `modkit_unpack_provenance.json`.
