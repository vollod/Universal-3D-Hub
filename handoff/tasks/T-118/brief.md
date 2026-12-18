# T-118 — Unity: Humanoid bone remapping, `import_animation_clip`, Prefab и волосы/кожа

- **Цель:** Расширить `Scripts/UnityLiveBridge.cs` полноценным маппингом костей в `HumanDescription` из `bone_mapping.json`, импортом анимационных клипов (`import_animation_clip`), сборкой Prefab с коллайдером и `LODGroup` (`create_prefab_from_selection`), а также профилями материалов **Alpha Clip / Double-Sided / Skin** (`setup_urp_hdrp_material`, `apply_materials_spec`, `setup_material_profile`).
- **Ограничения безопасности:** Строго **без `exec`** (`cmd == "exec"` / `action == "exec"` / `case "exec"` запрещены).

## Что реализовано

1. **`import_fbx_humanoid` → `ImportFbxHumanoid` + `bone_mapping.json` → `HumanDescription`:**
   - Автоматический поиск `bone_mapping.json` (или явный `boneMappingPath`), парсинг `targetProfiles.UnityHumanoid.canonicalToTargetMap` и всех профилей DAZ G1–G9 (`profiles.*.primaryPairs`), плюс встроенная fallback-таблица и `boneMap`-переопределения.
   - Штрафы `ComputeBonePenalty` гарантируют приоритет основных анатомических костей над twist/corrective/metacarpal/secondary узлами; сборка `HumanBone[]` по `HumanTrait.BoneName` + повторный `SaveAndReimport()`.
2. **`import_animation_clip` (алиас `import_animation_fbx`):**
   - Импорт FBX с анимацией (`globalScale = 0.01f`, `Humanoid` / `Generic`), привязка `sourceAvatar` по `avatarPath` или активному `Animator` сцены, настройка `loopTime` и флагов Root Motion (`lockRootRotation`, `lockRootHeightY`, `lockRootPositionXZ`), отчёт по всем `AnimationClip`.
3. **`create_prefab_from_selection` (алиас `create_prefab`):**
   - Построение `CapsuleCollider` (для персонажей с `Animator`/`SkinnedMeshRenderer`) или `BoxCollider` по точным локальным границам мешей, добавление `LODGroup` (с авто-группировкой `_LOD0.._LODN` рендереров), сохранение префаба через `PrefabUtility.SaveAsPrefabAssetAndConnect` под `Undo`.
4. **Профили материалов `Alpha Clip / Double-Sided / Skin`:**
   - `ApplyMaterialProfileAndRenderState` выставляет `_AlphaClip` / `_ALPHATEST_ON` / `_Cutoff` (`alphaCutoff`), двусторонний рендер (`_Cull = 0`, `_DoubleSidedEnable`, `_DOUBLESIDED_ON`, `doubleSidedGI`) и параметры кожи (`_SubsurfaceMask`, `_TransmissionMask`, ограничение `_Smoothness`), поддерживает `setup_material_profile`, `setup_urp_hdrp_material` и пер-слотовую загрузку текстур в `apply_materials_spec`.
