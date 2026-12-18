# Задача T-117: UE5 — `validate_ue5_asset` и `extract_materials_spec`

## Контекст
Предыдущий шаг `T-116` закрыт на Windows (`verify.ps1 STATUS: PASS`, `264/264` тестов, 0 предупреждений).
В `Scripts/ue5_live_bridge.py` добавляется полный QA-аудит ассетов Unreal Engine 5 и извлечение спецификации `MaterialInstance` в формат `materials_spec.json`.

## Что сделано
- В `Scripts/ue5_live_bridge.py` добавлены read-only команды:
  - **`validate_ue5_asset`** (синоним `validate_asset`):
    - Разрешение ассетов по `assetPath`/`objectPath`/`assets`, по `target`-актору уровня, выделению в Content Browser / на уровне или `/Game/Imported`.
    - Для `SkeletalMesh`: проверка `Skeleton`, `PhysicsAsset` и наличия тел в `skeletal_body_setups`, UV0, пустых слотов материалов (`empty_material_slot`), отсутствия слотов (`no_materials`), перебора слотов (`> maxMaterialSlots`) и соответствия флагов текстур (`sRGB=False` / `TC_Normalmap` / `TC_Masks`).
    - Для `StaticMesh`: проверка UV0, Lightmap UV1 (`>= 2` UV-канала + `LightmapCoordinateIndex`), примитивов коллизии (`BodySetup.agg_geom`), пустых слотов и перебора слотов.
    - Для компонентов акторов на уровне: проверка override-слотов материалов.
  - **`extract_materials_spec`** (синоним `extract_materials`):
    - Сбор `MaterialInstance` / `Material` по пути, папке, `target`-актору, выделению или из слотов `SkeletalMesh`/`StaticMesh`.
    - Выгрузка `parentMaterial`, scalar/vector/texture параметров, `asset_import_data` исходных путей текстур, `BLEND_Masked`/`BLEND_Translucent`/`BLEND_Opaque`, `twoSided`, `opacityMaskClipValue`, `normalFormat="DirectX"` и координат UE5 (`+Z`, `+X`, `1.0`).
    - Опциональная запись `materials_spec.json` по `path`/`outputPath`/`specPath`/`outputDir`.

## Критерий приёмки
- `python -m py_compile Scripts/ue5_live_bridge.py` без ошибок.
- Чистое наложение патча `handoff/tasks/T-117/diff.patch` поверх `T-116` (`git apply --check --ignore-whitespace`).
- `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1` → `STATUS: PASS`.
