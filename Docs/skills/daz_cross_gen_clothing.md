# Скилл: Одежда, волосы и анатомия между поколениями DAZ (G1–G9)

Используй эти правила при надевании одежды, волос или анатомических мешей (гениталий, эльфийских ушей, хвостов) на фигуру DAZ и последующем переносе в Blender / inZOI ModKit.

## 1. Быстрый вызов через `wardrobe_action` и `load_and_fit` (рекомендуется)
1. Сначала проверь текущие слои на фигуре через `list_attached_items` (`wardrobe_action`):
```agent_tool
{"tool":"wardrobe_action","subAction":"list_attached_items","target":"Genesis8Female"}
```
2. Чтобы снять (`"remove": true`) или скрыть (`"remove": false`) предмет/категорию (`underwear`, `clothing`, `shoes`, `accessories`, `jewelry`, `all_clothing`), используй `remove_or_hide_items`:
```agent_tool
{"tool":"wardrobe_action","subAction":"remove_or_hide_items","target":"Genesis8Female","category":"shoes","remove":false}
```
3. Найди нужный `.duf` / `.dsa` в библиотеке через `search_library` (не угадывай путь) и надень с автоподгонкой (`equip_and_fit` или `load_and_fit`):
```agent_tool
{"tool":"wardrobe_action","subAction":"equip_and_fit","path":"D:/DAZLibrary/.../Heels.duf","target":"Genesis8Female","replaceSameCategory":true,"compensateHeelHeight":true}
```
* Для украшений/очков/аксессуаров без скелета передай `"attachToBone": "head"` (или `neck`, `hand_l`, `hand_r`).
* При надевании обуви `compensateHeelHeight: true` (или явный `heelHeightCm`) автоматически сдвигает фигуру по Y так, чтобы каблук/подошва стояли на полу (`floorZ`), а при снятии обуви возвращает опору обратно.
* Внутри скрипта `ContentMgr.openFile(path, true)` открывает файл в режиме **Merge** (не стирая сцену), а `oNew.setFollowTarget(oTarget)` привязывает фигуру к родителю (`Fit To`).

## 2. Кросс-поколение (например, одежда G8 на G9 или G3 на G8)
* В DAZ Studio `setFollowTarget(oTarget)` автоматически привязывает совместимую фигуру.
* Если меш другого поколения требует ручного Auto-Fit или Transfer Utility (несовпадение иерархии `G8 <-> G9`), проверь через `inspect_scene` / `list_attached_items`, появился ли узел с `followTarget` и корректной посадкой, и при необходимости передай эстафету в Blender (`fit_clothing_cross_gen`).

## 3. Проброс анатомии и Shape Keys дальше в Blender -> inZOI ModKit
* Для переноса нестандартной анатомии (женщина с мужскими гениталиями / мужчина с женскими / эльф / карлик) в Blender и ModKit:
  * Морфы пропорций (рост, уши) **всегда** запекаются в геометрию FBX.
  * Для сохранения дочерних генитальных мешей при экспорте из Hub должна быть включена настройка **`Сохранять анатомические меши` (`ExportAnatomicalMeshes = true`)** — при `ToModKit` их доп. кости сольются в `pelvis`.
  * При желании редактировать ползунки в Blender включите **`Экспортировать морфы` (`ExportMorphs = true`)**.

## 4. Послойная подгонка в Blender (`fit_clothing_layers` и `rigid_bone_attach`)
* Используй приоритет стека слоёв: **`body` → `underwear` (~`0.002` м) → `clothing` (~`0.0045` м) → `armor`/`outerwear` (~`0.007` м) → `shoes` → `jewelry` (жёстко)**.
* Для послойной посадки вызывай `fit_clothing_layers` (или рецепт `fit_clothing` с `layers`), который применяет `Shrinkwrap` (`OUTSIDE_SURFACE` по телу + `OUTSIDE` по нижним слоям с защитой Shape Keys через depsgraph), перенос весов `Data Transfer` (+ `KDTree` fallback) и `Corrective Smooth`, а затем проверяет клиппинг через `validate_scene_qa`:
```agent_tool
{"tool":"fit_clothing_layers","bodyTarget":"ZoiFemale_Body","layers":[{"name":"Lingerie_Bra","layer":"underwear","offset":0.002},{"name":"Silk_Dress","layer":"clothing","offset":0.005},{"name":"Glasses_Mesh","layer":"jewelry","mode":"rigid","bone":"head"}]}
```
* **ВАЖНО для украшений, серёг, очков, колец, часов и корон:** НИКОГДА не искажай их `Shrinkwrap`-ом! Используй `mode: "rigid"` внутри `fit_clothing_layers` или прямой инструмент `rigid_bone_attach` к целевой кости (`head`, `neck_01`, `hand_l`, `hand_r`):
```agent_tool
{"tool":"rigid_bone_attach","object":"Earring_L","bone":"head","attachMode":"bone_parent"}
```

## 5. Прямая конвертация поколений Genesis ↔ Genesis (`G1–G9`) в Blender (`convert_genesis`)
* Для переноса всей фигуры, волос или одежды между любыми поколениями DAZ (`G1–G9`: например, `G3 ↔ G8`, `G8 ↔ G9`, `G2 ↔ G8`) через транзитный мост `SourceGenesis → InzoiBase → TargetGenesis` в **`bone_mapping.json`** вызывай `convert_genesis` (или `run_recipe` `"convert_model"` с `targetGeneration`):
```agent_tool
{"tool":"convert_genesis","target":"Genesis8Female","sourceGeneration":"G8F","targetGeneration":"G9","convertPose":true,"remapBones":true,"exportPath":"D:/Out/Converted_G9.fbx"}
```
* Инструмент автоматически:
  1. Вычисляет дельту позы (`T-Pose G1–G3 ↔ A-Pose G8–G9`) и выполняет `Apply Pose as Rest Pose`, сохраняя **Shape Keys** без искажения геометрии;
  2. Сливает и переименовывает вертекс-группы и кости через `bone_mapping.json` (с очисткой `.001+` и нормализацией весов);
  3. При `fitClothing: true` (или `bodyTarget`) подгоняет одежду через `Shrinkwrap + DataTransfer + CorrectiveSmooth` и при указании `exportPath` экспортирует Y-Up FBX обратно в DAZ Studio (`export_daz_fbx`).

