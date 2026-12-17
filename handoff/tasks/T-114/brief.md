# Задача T-114: 3ds Max — `apply_materials_spec` и `extract_materials_spec` (`PhysicalMaterial`)

## Контекст
Предыдущий шаг `T-113` закрыт на Windows (`verify.ps1 STATUS: PASS`, `264/264` тестов, 0 предупреждений).
В `Scripts/max_live_listener.py` отсутствовала двусторонняя синхронизация материалов в едином кросс-станционном формате `materials_spec.json` (`PhysicalMaterial` + карты `_D`/`_N`/`_ORM`).

## Что сделано
- В `Scripts/max_live_listener.py` добавлены два структурированных `action` (с синонимами `apply_materials` / `extract_materials`):
  - **`apply_materials_spec`** (выполняется внутри `with pymxs.undo(True, "Universal3DHub: apply_materials_spec"):`):
    - Читает `specPath` (`materials_spec.json`) или встроенный массив `materials`, а также `texturesDir` (с автопоиском соседней папки `Textures/`).
    - Создаёт/обновляет `rt.PhysicalMaterial` (и при необходимости конвертирует `Standardmaterial`, сохраняя привязку к узлам и слотам `Multimaterial`).
    - Выставляет PBR-параметры: `Base_Color`, `Roughness` (`roughness_inv=False`), `metalness`, `reflectivity`, `IOR`, `emit_color`/`emission`, `coat_weight`, `subsurface_weight`, `transparency` (`alphaMode == "BLEND"`).
    - Загружает текстуры из `textures` dict или по суффиксам `_D`/`_Albedo`, `_N`/`_Normal` (через `rt.Normal_Bump` с учётом `normalFormat`: `OpenGL` → `flipgreen=True`, `DirectX` → `flipgreen=False`), `_ORM`/`_MaskMap` (распаковка каналов G=Roughness, B=Metallic через `rt.Color_Correction`), отдельные `_R`/`_M`/`_Opacity`/`_E` с `gamma=1.0` для data-карт и `rt.showTextureMap`.
  - **`extract_materials_spec`** (только чтение, без лишней undo-транзакции):
    - Обходит выбранные узлы `target`, слоты `Multimaterial` и `rt.sceneMaterials` с поддержкой фильтра `slotPattern`.
    - Извлекает параметры `PhysicalMaterial` (и fallback для `Standardmaterial`), разворачивает пути текстур из `Bitmaptexture`, `Normal_Bump` и `Color_Correction`.
    - Возвращает и при наличии `path`/`outputPath`/`specPath`/`outputDir` сохраняет `materials_spec.json` (`schema: 1`, `sourceStation: "3ds_max"`, `normalFormat: "DirectX"`).

## Критерий приёмки
- `python -m py_compile Scripts/max_live_listener.py` без ошибок.
- Чистое наложение патча `handoff/tasks/T-114/diff.patch` поверх `main` (`git apply --check --ignore-whitespace`).
- `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1` → `STATUS: PASS`.
