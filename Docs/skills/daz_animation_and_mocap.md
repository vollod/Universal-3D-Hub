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

## 4. Биомеханический C#-солвер для DAZ Studio (`solve_bio_transition`)
Чтобы не перегружать ES5-движок DAZ тяжёлой тригонометрией, используй `solve_bio_transition`: Hub захватит иерархию (`Y-Up`, см), рассчитает IK/волны/физику/JCM/сокеты пропсов за миллисекунды в C# и пакетно запишет ключи в DAZ с кэшем `DzNode`/`DzProperty` и единым шагом `Undo`:
```agent_tool
{
  "action": "solve_bio_transition",
  "archetype": "humanoid",
  "fps": 30,
  "start_frame": 0,
  "end_frame": 60,
  "easing": "ease_in_out_back",
  "calibrate_morphed_bone_lengths": true,
  "spine_follow_through": { "enabled": true, "delay_frames_per_joint": 2.5 },
  "ik_limbs": { "floor_level": 0.0, "locked_effectors": ["left_leg", "right_leg"] },
  "procedural_anatomy": {
    "tail_wave": { "enabled": false, "frequency_hz": 1.2, "amplitude_deg": 15.0, "keep_above_floor": true },
    "wing_flap": { "enabled": false, "frequency_hz": 1.5, "amplitude_deg": 35.0, "feather_phase_delay": 0.12 }
  },
  "auto_jcm_morphs": { "enabled": true, "include_clothing_meshes": true, "strength_multiplier": 1.0 },
  "procedural_physics": {
    "breathing": { "enabled": true, "rate_hz": 0.25, "amplitude": 0.8 },
    "pectorals": { "enabled": true, "stiffness": 140.0, "damping": 9.0 },
    "hair": { "enabled": true, "stiffness": 95.0, "damping": 6.5, "chain_delay": 0.08 },
    "clothing": { "enabled": true, "stiffness": 110.0, "damping": 7.5, "chain_delay": 0.1, "min_inward_angle_deg": -5.0 },
    "jewelry_pendulums": { "enabled": true, "gravity": 9.81, "damping": 0.92 }
  },
  "rigid_sockets": [
    { "prop_node": "Weapon_Right", "attach_bone": "rHand", "maintain_initial_offset": true }
  ]
}
```
