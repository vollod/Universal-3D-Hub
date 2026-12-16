# Скилл: Риггинг и конвертация в Blender / 3ds Max / inZOI ModKit

## 1. Жесткие правила inZOI ModKit (UE5)
* **Координаты:** `Z-Up`, Forward `-Y`, `1 unit = 1 cm`.
* **Корень скелета:** строго кость **`root`** в `(0, 0, 0)`, первая дочерняя — `pelvis` (`z = 93.98 cm`). В Blender экспортировать FBX с `armature_nodetype='NULL'`, `add_leaf_bones=False` (без прослойки `Armature`).
* **Лимит весов:** строго **<= 4 костей на вершину** (`Limit Total = 4` + `Normalize All`).
* **Статика (`StaticProp`):** замкнутые коллизии `UCX_<MeshName>` + обязательный второй UV-канал `UV1` (без перекрытий в `[0..1]`).
* **Текстуры UE5:** `_D` (sRGB), `_N` (**DirectX**, инверсия канала `G = 255 - G` относительно OpenGL), `_ORM` (`R=AO, G=Roughness, B=Metallic`).

## 2. Ключевые различия поколений DAZ -> InzoiBase (`bone_mapping.json v2.0.0`)
* **G1 / G2 / G3** в исходнике стоят в **T-Pose** (опускание рук `~ -47°`); **G8 / G9** — в **A-Pose** (`G8`: локоть сгибается на `+19.8°..+23°`, бедро сводится внутрь на `-5.5°`).
* **Масштаб головы vs таз:** `0.944` для G3/G8 (`1.0009` для G9) — только по голове; таз Zoi ниже (`93.98` против `105.18`), поэтому для одежды финальная посадка идет по `Zoi_Female_Body.fbx` / `Zoi_Male_Body.fbx`.
* **G9 twist предплечья:** `l_forearmtwist1` (проксимально) -> `lowerarm_twist_02_l`; `l_forearmtwist2` (дистально) -> `lowerarm_twist_01_l`.
* **Суффиксы `.001+` под-фигур:** группы вида `hip.001` / `l_eye.003` автоматически очищаются от суффикса и сливаются в `pelvis` / `head`.
* **Целевые профили `bone_mapping.json v3.0.0`:** кроме `InzoiBase`, поддерживаются `Ue5Mannequin` (Z-Up, 1 см, до 4–8 весов) и `UnityHumanoid` (`Hips/Spine/Chest/...`, Y-Up, масштаб `0.01` в метры).
* **Совместимость с Blender 4.2–5.2:**
  * `mesh.use_auto_smooth` удален — используй `bpy.ops.object.shade_smooth()`;
  * в `Principled BSDF` используй сокеты `Specular IOR Level`, `Coat Weight`, `Subsurface Weight`;
  * для анимации учитывай Slotted Actions (`action.layers` / `channelbags` в Blender 4.4–5.x);
  * всегда добавляй `bpy.ops.ed.undo_push(...)` (в Max — `with pymxs.undo(True, "Universal3DHub"):`).

