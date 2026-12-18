# Задача T-116: UE5 — `import_animation_fbx` и авто-флаги текстур/масок (`sRGB=False`, `TC_Masks`, `TC_Normalmap`, `BLEND_Masked`)

## Контекст
Предыдущий шаг `T-115` закрыт на Windows (`verify.ps1 STATUS: PASS`, `264/264` тестов, 0 предупреждений).
В `Scripts/ue5_live_bridge.py` реализуется импорт анимационных FBX-клипов на целевой `Skeleton` и единая автоконфигурация PBR-текстур/масок и режима `BLEND_Masked` внутри `unreal.ScopedEditorTransaction`.

## Что сделано
- В `Scripts/ue5_live_bridge.py` (внутри `unreal.ScopedEditorTransaction`):
  - **`import_animation_fbx`** (синоним `import_anim_fbx`):
    - Разрешение целевого `Skeleton` по `skeletonPath`/`skeleton` (принимает как `Skeleton`, так и `SkeletalMesh`), по `target` актору на уровне или по выделению в Content Browser (`_resolve_ue5_skeleton`).
    - Импорт `AnimSequence` через `unreal.AssetImportTask` + `unreal.FbxImportUI` (`FBXIT_ANIMATION`, `import_mesh=False`, `import_animations=True`, `anim_sequence_import_data` с настройкой `import_bone_tracks`, `import_custom_attribute`/`importMorphs`, `animation_length` `exported_time`/`animated_time`/`set_range`, `custom_sample_rate` при заданном `fps`, `convert_scene`).
    - Опциональный `applyToTarget=True` для мгновенного предпросмотра клипа на `SkeletalMeshComponent` в режиме `ANIMATION_SINGLE_NODE`.
  - **Авто-флаги текстур (`_classify_ue5_texture_role`, `_apply_ue5_texture_flags`)**:
    - Расширена и унифицирована настройка `Texture2D` в `import_textures_ue5`, `create_material_instance` и `apply_materials_spec`:
      - карты нормалей (`_N`, `_NORM`, `_NRM`, `_NORMAL`, `_DX`) -> `sRGB = False`, `TextureCompressionSettings.TC_NORMALMAP` (плюс опциональный `flipNormalGreen`);
      - упакованные и масочные карты (`_ORM`, `_ARM`, `_MRA`, `_M`, `_MASK`, `_OPACITY`, `_ALPHA`, `_ROUGHNESS`, `_METALLIC`, `_AO`) -> `sRGB = False`, `TextureCompressionSettings.TC_MASKS`;
      - поддержка передачи явного списка файлов `textures`/`files` в `import_textures_ue5` наряду с `texturesDir`.
  - **Авто-режим `BLEND_Masked` (`_should_use_masked_blend`, `_apply_ue5_blend_masked`)**:
    - В `apply_materials_spec` и `create_material_instance` для материалов с `blendMode="masked"`/`alpha_clip`, `cutoutOpacity < 1`, картой прозрачности (`OpacityMask` / `_M` / `_MASK` / `_OPACITY` / `_ALPHA`) или характерными слотами (`hair`, `lash`, `brow`, `lace`, `foliage`, `veil`, `cutout`) выставляются `base_property_overrides` (`override_blend_mode=True`, `blend_mode=BLEND_MASKED`, `two_sided`, `opacity_mask_clip_value`).

## Критерий приёмки
- `python -m py_compile Scripts/ue5_live_bridge.py` без ошибок.
- Чистое наложение патча `handoff/tasks/T-116/diff.patch` поверх `main` (`a1c29a5`, `git apply --check --ignore-whitespace`).
- `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1` → `STATUS: PASS`.
