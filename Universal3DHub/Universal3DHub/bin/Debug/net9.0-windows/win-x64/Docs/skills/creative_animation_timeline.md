# Скилл: Создание и редактирование анимации на таймлайне (DAZ / Blender 5.x / Движки)

## 1. Общие правила для всех станций
* **Частота кадров (FPS):** для игр (inZOI, UE5, Unity) всегда устанавливай **30 FPS**.
* **Безопасность:** перед изменением ключей анимации всегда создавай шаг `Undo`.
* **Запекание (Baking):** перед передачей анимации через Hub в игровой движок все процедурные ограничения (IK, Copy Rotation, кривые) должны быть запечены в прямые ключи костей.

## 2. DAZ Studio (DAZ Script `.dsa`)
* **Управление временем:** `var nTick = Scene.getTimeStep();` (1 кадр = `nTick`, время в тиках: `nFrame * nTick`). Установка кадра: `Scene.setTime(nFrame * nTick);`.
* **Установка ключа на кость:**
  ```javascript
  var oNode = Scene.findNodeByName("lForearmBend");
  if (oNode) {
      var oCtrl = oNode.getXRotControl(); // getYRotControl(), getZRotControl()
      oCtrl.setValue(nFrame * Scene.getTimeStep(), -45.0);
  }
  ```
* **Диапазон анимации:** `Scene.setAnimRange(new DzTimeRange(0, nEndFrame * Scene.getTimeStep()));`.

## 3. Blender 4.2 – 5.x (`bpy`)
* **Постановка ключей в Pose Mode:**
  ```python
  import bpy
  arm = bpy.context.active_object
  bpy.context.scene.frame_set(15)
  pbone = arm.pose.bones["upperarm_l"]
  pbone.rotation_mode = 'XYZ'
  pbone.rotation_euler = (0.2, 0.0, -0.5)
  pbone.keyframe_insert(data_path="rotation_euler", frame=15)
  ```
* **Плавность кривых (F-Curves и Slotted Actions в Blender 4.4–5.2):**
  * В Blender 5.x кривые лежат в `action.layers[...].strips[...].channelbag(slot).fcurves` (проверяй `hasattr(act, "layers")` перед обращением к `act.fcurves`).
  * Для плавных движений ставь `kf.interpolation = 'BEZIER'`, для механических/линейных — `'LINEAR'`.
* **Запекание анимации перед экспортом:**
  ```python
  bpy.ops.nla.bake(frame_start=1, frame_end=60, only_selected=False, visual_keying=True, clear_constraints=True, bake_types={'POSE'})
  ```

## 4. Игровые движки (UE5 / inZOI ModKit / Unity)
* **Root Motion:** если персонаж перемещается в пространстве, анимируй корневую кость `root` (в UE5/inZOI) или `Hips` (в Unity), а не сам объект арматуры.
