# Скилл: Autodesk 3ds Max 2024+ (pymxs, Skin, Cloth, FBX)

## 1. Правила pymxs в Live Bridge
* Всегда используй `import pymxs; rt = pymxs.runtime`.
* Модификации сцены оборачивай в `with pymxs.undo(True, "Universal3DHub"):` и в конце вызывай `rt.redrawViews()`.
* Перед получением сцены вызывай инструмент `inspect_scene`, чтобы увидеть реальные имена узлов, модификатор `Skin` и значение `bone_Limit`.

## 2. Лимит весов Skin и XForm
* Для UE5 / inZOI ModKit у модификатора `Skin` должно быть `skinMod.bone_Limit = 4`. Готовый инструмент: `max_action` (`set_skin_bone_limit`).
* Перед экспортом статичных пропов и одежды выполняй `ResetXForm` + `collapseStack` (но не коллапсируй `Skin`!), пивот строго в `(0, 0, 0)`. Инструмент: `max_action` (`reset_xform_and_pivot`).

## 3. Симуляция ткани (Cloth) и FBX
* Единицы измерения: `cm` (`rt.units.SystemType = rt.name("Centimeters")`), ось `Z-Up`, масштаб FBX = `1.0`.
* Для симуляции ткани на одежде: добавляй `rt.Cloth()`, коллизию с телом Zoi (`Zoi_Female_Body` / `Zoi_Male_Body`), а после симуляции конвертируй/фиксируй в сетку с переносом `Skin Wrap` → `Skin` (`bone_Limit = 4`).
* Для импорта/экспорта FBX используй `max_action` (`import_fbx` / `export_fbx`) с `UpAxis = "Z"`, `ConvertUnit = "cm"`, `Skin = True`, `SmoothingGroups = True`.
