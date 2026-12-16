# Скилл: Создание и редактирование анимации на таймлайне (DAZ / Blender 5.x / Движки)

## 1. Общие правила
* **FPS:** для игр (inZOI, UE5, Unity) всегда используй **30 FPS**.
* **Безопасность:** перед изменением ключей всегда создавай шаг `Undo` (`clearRange: true` перед перезаписью отрезка).
* **Запекание:** перед экспортом в движок процедурные ограничения (`IK`, `Copy Rotation`) должны быть запечены в ключи костей.

## 2. DAZ Studio (`.dsa` — `pose_to_pose_animate` / `pose_and_keyframe`)
* **Полная анимация (`pose_to_pose_animate` или `run_recipe` `pose_to_pose`):** `fps: 30` (`Scene.setTimeStep`), `poses`/`frames`, `clearRange`, `interpolation` (`TCB`/`Linear`/`Constant`) и `keepFeetOnFloor: true` (`Y=0` с учётом обуви).
  ```agent_tool
  {"tool":"pose_to_pose_animate","target":"Genesis8Female","fps":30,"interpolation":"TCB","clearRange":true,"keepFeetOnFloor":true,"poses":[{"frame":0,"bones":{"lForearmBend":[0,-15,0]}},{"frame":15,"bones":{"lForearmBend":[0,-55,0]}},{"frame":30,"bones":{"lForearmBend":[0,-10,0]}}]}
  ```
* **Raw DAZ Script:** `nTick = Scene.getTimeStep(); Scene.setTime(nFrame * nTick);`, `oNode.getXRotControl().setValue(nFrame * nTick, -45.0)`, `Scene.setAnimRange(new DzTimeRange(0, nEndFrame * nTick))`.

## 3. Blender 4.2 – 5.x (`bpy` — `pose_to_pose_animate`)
* **Полная анимация (`pose_to_pose_animate` / `run_recipe` `pose_to_pose`):** ставит **30 FPS**, `BEZIER` + `AUTO_CLAMPED` (без выбросов), поддерживает **Slotted Actions (Blender 4.4–5.2)** (`action.layers[...].strips[...].channelbag(slot).fcurves`) и legacy `act.fcurves`, `poses[]` (`rootLocation`, `pelvisLocation`), `clearRange`, `handContacts` (IK кистей) и `keepFeetOnFloor` / `footContacts` (IK стоп).
  ```agent_tool
  {"tool":"pose_to_pose_animate","target":"Armature","fps":30,"interpolation":"BEZIER","handleType":"AUTO_CLAMPED","clearRange":true,"keepFeetOnFloor":true,"poses":[{"frame":0,"bones":{"spine_01":[0,0,0]}},{"frame":15,"bones":{"spine_01":[10,0,0]}},{"frame":30,"bones":{"spine_01":[0,0,0]}}]}
  ```
* **Плавность в raw `bpy` (Slotted Actions 4.4–5.2):** проверяй `hasattr(act, "layers")` и иди через `action.layers[...].strips[...].channelbag(slot).fcurves` (fallback `act.fcurves`); для плавности ставь `kf.interpolation = 'BEZIER'` и `AUTO_CLAMPED`.
* **Запекание:** `bpy.ops.nla.bake(frame_start=1, frame_end=60, only_selected=False, visual_keying=True, clear_constraints=True, bake_types={'POSE'})`.

## 4. Игровые движки (UE5 / inZOI ModKit / Unity)
* **Root Motion:** анимируй корневую кость `root` (UE5/inZOI) или `Hips` (Unity), а не объект арматуры.
