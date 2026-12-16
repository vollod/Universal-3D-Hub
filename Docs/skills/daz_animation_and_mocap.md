# Скилл: Позирование, ключевые кадры и импорт анимаций (BVH / Mixamo FBX)

## 1. Быстрая расстановка ключевых кадров и полная анимация (`pose_to_pose_animate` / `pose_and_keyframe`)
Для полной анимации от позы A к позе Б с брейкдаунами, контролем 30 FPS (`Scene.setTimeStep`), очисткой старых ключей (`clearRange`), интерполяцией (`TCB` / `Linear` / `Constant`) и удержанием стоп на полу `Y=0` (`keepFeetOnFloor`) используй `pose_to_pose_animate` (или `run_recipe` `pose_to_pose`):
```agent_tool
{
  "tool": "pose_to_pose_animate",
  "target": "Genesis8Female",
  "fps": 30,
  "interpolation": "TCB",
  "clearRange": true,
  "keepFeetOnFloor": true,
  "poses": [
    {"frame": 0, "bones": {"lForearmBend": [0, 0, 0]}},
    {"frame": 15, "bones": {"lForearmBend": [0, -65, 0]}},
    {"frame": 30, "bones": {"lForearmBend": [0, 0, 0]}}
  ]
}
```
Для точечной установки отдельных ключей также работает `pose_and_keyframe` (`keyframes` / `frames`):
```agent_tool
{
  "tool": "pose_and_keyframe",
  "target": "Genesis8Female",
  "keyframes": [
    {"frame": 0, "bone": "lForearmBend", "XRotate": 0, "YRotate": 0},
    {"frame": 15, "bone": "lForearmBend", "YRotate": -65},
    {"frame": 30, "bone": "lForearmBend", "YRotate": 0}
  ]
}
```
* Можно анимировать и сам узел без кости (не указывай `bone`, задай `rootLocation` или `XTranslate`/`YTranslate`/`ZTranslate`/`YRotate` прямо для выбранного пропса или фигуры).

## 2. Имена основных костей конечностей (DAZ G1–G9)
* **G1 / G2:** `hip`, `pelvis`, `abdomen`, `abdomen2`, `chest`, `neck`, `head`, `lCollar`, `lShldr`, `lForeArm`, `lHand`, `lThigh`, `lShin`, `lFoot`, `lToe`
* **G3 / G8:** `hip`, `pelvis`, `abdomenLower`, `abdomenUpper`, `chestLower`, `chestUpper`, `neckLower`, `neckUpper`, `head`, `lCollar`, `lShldrBend`, `lShldrTwist`, `lForearmBend`, `lForearmTwist`, `lHand`, `lThighBend`, `lThighTwist`, `lShin`, `lFoot`, `lToe`
* **G9 (snake_case):** `hip`, `pelvis`, `spine1..4`, `neck1..2`, `head`, `l_shoulder`, `l_upperarm`, `l_upperarmtwist1..2`, `l_forearm`, `l_forearmtwist1..2`, `l_hand`, `l_thigh`, `l_thightwist1..2`, `l_shin`, `l_foot`, `l_toes`

## 3. Импорт Mixamo FBX / BVH / OBJ в DAZ (`import_3d_file`)
Для загрузки внешней анимации (`.bvh` / `.fbx`) или пропса (`.obj`):
```agent_tool
{"tool":"import_3d_file","path":"D:/Mocap/walk.bvh"}
```
* **При переносе анимации в Blender / inZOI:** в анимации DAZ кость `hip` отвечает за глобальное смещение таза (`InzoiBase` `pelvis` под `root` в `(0,0,0)`).
