# Скилл: Создание, зеркалирование и правка поз (DAZ / Blender 5.x)

## 1. Общие правила постановки поз
* **Безопасность:** перед любым изменением поворотов или позиций костей обязательно создавай шаг `Undo`.
* **Анатомические лимиты:** не выворачивай суставы за естественные пределы (колено и локоть сгибаются только по одной основной оси; для естественной позы всегда слегка наклоняй таз `pelvis` и грудную клетку `spine` в противоход).
* **Опора на пол:** после изменения позы ног проверяй, чтобы подошвы (`foot` / `ball`) касались нулевой плоскости пола (`Y = 0` в DAZ, `Z = 0` в Blender) без проваливания под землю.

## 2. DAZ Studio (Управление позами `.dsa`)
* **Поворот кости по локальным осям (в градусах):**
  ```javascript
  var oBone = Scene.findNodeByName("rShldrBend");
  if (oBone) {
      oBone.getXRotControl().setValue(Scene.getTime(), 15.0);  // Вперед/назад
      oBone.getYRotControl().setValue(Scene.getTime(), -10.0); // Скручивание (Twist)
      oBone.getZRotControl().setValue(Scene.getTime(), 45.0);  // Подъем/опускание руки
  }
  ```
* **Применение готового пресета позы (`.duf`) из библиотеки на выделенную фигуру:**
  ```javascript
  var oContentMgr = App.getContentMgr();
  oContentMgr.openFile("D:/DAZ/Library/People/Genesis 8 Female/Poses/MyPose.duf", true);
  ```
* **Сброс позы в исходную (Zero Figure Pose):**
  ```javascript
  var oAction = MainWindow.getActionMgr().findAction("DzZeroFigureAction");
  if (oAction) oAction.trigger();
  ```

## 3. Blender 4.2 – 5.x (Pose Mode в `bpy`)
* **Установка позы через углы Эйлера (в радианах):**
  ```python
  import bpy, math
  arm = bpy.context.active_object
  bpy.ops.object.mode_set(mode='POSE')
  pbone = arm.pose.bones["lowerarm_l"]
  pbone.rotation_mode = 'XYZ'
  pbone.rotation_euler = (math.radians(35.0), 0.0, 0.0)
  ```
* **Зеркальное копирование позы с левой стороны на правую (или наоборот):**
  ```python
  # Выделить левые кости (*_l) в Pose Mode:
  bpy.ops.pose.copy()
  bpy.ops.pose.paste(flipped=True)
  ```
* **Полный сброс позы в Rest Pose:**
  ```python
  bpy.ops.pose.select_all(action='SELECT')
  bpy.ops.pose.rot_clear()
  bpy.ops.pose.loc_clear()
  bpy.ops.pose.scale_clear()
  ```

## 4. Передача статичной позы в игровые движки (inZOI / UE5 / Unity)
* **Как поза для аниматора (`AnimSequence` / `AnimationClip`):** зафиксируй позу ключами на 1-м кадре (`frame = 1`) и экспортируй только скелет.
* **Как статичная статуя/манекен (`StaticMesh`):** в Blender примени модификатор `Armature` (`bpy.ops.object.modifier_apply(modifier="Armature")`), удали арматуру и экспортируй как статичный пропс с коллизией `UCX_`.
