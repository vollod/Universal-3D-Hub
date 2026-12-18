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

## 5. Биомеханический C#-солвер (`solve_bio_transition` для всех 5 станций)
Для переходов, требующих калибровки длин морфированных костей, Multi-Limb IK (`0/2/4/6–8` конечностей), волны позвоночника, хвостов/крыльев, авто-JCM (тело и одежда), пружинной физики (`breathing`, `pectorals`, `hair`, `clothing`, `jewelry_pendulums`) и жёстких сокетов пропсов выдавай **один компактный JSON-контракт** (вычисления идут в C# `AnimationSolverService`, а затем запекаются с `Undo` в активную станцию DAZ / Blender / 3ds Max / UE5 / Unity):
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
