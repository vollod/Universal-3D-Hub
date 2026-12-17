# Скилл: Создание, зеркалирование и смысловое позирование в сцене (DAZ / Blender 5.x)

## 1. Общие правила постановки поз
* **Безопасность и анатомия:** перед правкой создавай `Undo`. Не выворачивай колени/локти за пределы сустава; компенсируй таз `pelvis` и грудную клетку `spine` в противоход.
* **Опора на пол:** подошвы (`foot` / `ball`) должны касаться пола (`Y = 0` см в DAZ, `Z = 0` м в Blender) без левитации и проваливания.

## 2. DAZ Studio (`.dsa`) и пресеты `.duf`
* **Поворот кости (градусы):**
  ```javascript
  var oBone = Scene.findNodeByName("rShldrBend");
  if (oBone) {
      oBone.getXRotControl().setValue(Scene.getTime(), 15.0);
      oBone.getYRotControl().setValue(Scene.getTime(), -10.0);
      oBone.getZRotControl().setValue(Scene.getTime(), 45.0);
  }
  ```
* **Пресет `.duf` / сброс позы:** `App.getContentMgr().openFile(".../MyPose.duf", true);` | сброс: `MainWindow.getActionMgr().findAction("DzZeroFigureAction").trigger();`.

## 3. Blender 4.2–5.x (Pose Mode в `bpy`)
* **Углы Эйлера (радианы) и зеркало:**
  ```python
  pbone = bpy.context.active_object.pose.bones["lowerarm_l"]
  pbone.rotation_mode = 'XYZ'
  pbone.rotation_euler = (math.radians(35.0), 0.0, 0.0)
  bpy.ops.pose.copy(); bpy.ops.pose.paste(flipped=True)
  ```
* **Сброс в Rest Pose:** `bpy.ops.pose.select_all(action='SELECT'); bpy.ops.pose.rot_clear(); bpy.ops.pose.loc_clear()`.

## 4. Смысловое позирование в сцене (`inspect_scene_spatial` → `fit_pose_to_surface`)
При задачах «посади на стул/диван», «уложи на кровать», «поставь на мостик» **НИКОГДА не угадывай координаты на глаз**:
1. Сначала вызови `inspect_scene_spatial` — он вернёт точный `world_bbox` объектов (`min`, `max`, `center`, `dimensions`, `seatTopZ` / `seatCenter` для мебели) и точки контакта персонажа (`contactZones`: `pelvis`, `leftHeel`/`rightHeel`, `scapulae`, `leftPalm`/`rightPalm`, `head`).
2. Затем вызови `fit_pose_to_surface`:
   * `sit_on_object` — сажает на `targetObject` (по `seatTopZ` + запас, сгибает бёдра/голени, фиксирует стопы на полу через `_apply_foot_ik_contacts`, поднимает от клиппинга через `BVHTree`).
   * `lie_on_object` — укладывает спиной на длинную ось дивана/кровати по `seatTopZ`.
   * `bridge_on_floor` — ставит в гимнастический мостик на `floorZ` с опорой ладоней и стоп.
   * `stand_on_surface` — ставит на поверхность объекта или `floorZ` без провала.
3. Проверь авто-`qaReport` или сделай `render_qa_check`.

## 5. Экспорт в игровые движки (inZOI / UE5 / Unity)
* Как `AnimSequence`/`AnimationClip`: ключевые кадры на `frame=1`. Как `StaticMesh`: примени модификатор `Armature` и добавь коллизию `UCX_`.
