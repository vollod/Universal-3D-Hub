# Скилл: Целевой движок Unreal Engine 5 (Риггинг, Материалы и Python Bridge)

## 1. Стандарты скелета и геометрии UE5
* **Оси и масштаб:** правая система координат, **`Z-Up`**, вперед **`+X` / `-Y`**, масштаб **`1 unit = 1 cm`**.
* **Иерархия скелета (`Ue5Mannequin` / `MetaHuman` / `InzoiBase`):**
  * Корневая кость строго **`root`** в `(0, 0, 0)`. Без родительского узла `Armature` (`armature_nodetype='NULL'`) и без концевых костей (`add_leaf_bones=False`).
  * Лимит весов на вершину: максимум **4 кости** (или до **8** для высокодетализированных персонажей UE5, если не включена совместимость с inZOI), обязательно `Normalize All`.
* **Коллизии и UV для Static Mesh:**
  * Префиксы коллизий: `UCX_<Name>` (выпуклая оболочка), `UBX_<Name>` (бокс), `USP_<Name>` (сфера), `UCP_<Name>` (капсула).
  * Второй UV-канал **`UV1`** без перекрытий для запекания света (Lightmap).

## 2. Стандарты PBR-текстур UE5
* `T_<Asset>_D.png` — Base Color / Albedo (`sRGB = True`).
* `T_<Asset>_N.png` — Normal Map в формате **DirectX** (`sRGB = False`, **обязательна инверсия зеленого канала Y** при переносе из DAZ/Blender).
* `T_<Asset>_ORM.png` — упакованная карта (`sRGB = False`): **R = AO**, **G = Roughness**, **B = Metallic**.
* `T_<Asset>_M.png` — Opacity / Mask (`sRGB = False`).

## 3. Автоматизация внутри открытого редактора UE5 (Python Editor Script Plugin, порт 17348)
* **Импорт FBX через `unreal.AssetImportTask`:**
  ```python
  import unreal

  task = unreal.AssetImportTask()
  task.filename = "D:/Workspace/Outbox/Hero_Character.fbx"
  task.destination_path = "/Game/Imported/Characters"
  task.destination_name = "SK_Hero_Character"
  task.replace_existing = True
  task.automated = True
  task.save = True

  options = unreal.FbxImportUI()
  options.import_mesh = True
  options.import_as_skeletal = True
  options.import_materials = False # Материалы собираем чисто через Material Instance
  options.import_textures = False
  options.skeletal_mesh_import_data.import_morph_targets = True
  options.skeletal_mesh_import_data.normal_import_method = unreal.FBXNormalImportMethod.FBXNIM_IMPORT_NORMALS_AND_TANGENTS
  task.options = options

  unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks([task])
  ```
* **Создание `MaterialInstanceConstant` и назначение текстур:**
  ```python
  asset_tools = unreal.AssetToolsHelpers.get_asset_tools()
  mi_factory = unreal.MaterialInstanceConstantFactoryNew()
  mi = asset_tools.create_asset("MI_Hero_Cloth", "/Game/Imported/Materials", unreal.MaterialInstanceConstant, mi_factory)
  base_mat = unreal.EditorAssetLibrary.load_asset("/Game/MasterMaterials/M_Standard_PBR")
  unreal.MaterialEditingLibrary.set_material_instance_parent(mi, base_mat)
  tex_d = unreal.EditorAssetLibrary.load_asset("/Game/Imported/Textures/T_Hero_D")
  unreal.MaterialEditingLibrary.set_material_instance_texture_parameter_value(mi, "BaseColor", tex_d)
  ```

## 4. Процедурная анимация и MorphTarget-кривые в UE5 (`solve_bio_transition`)
Для запекания плавной анимации (`AnimSequence` 30 FPS, `Z-Up` см), удержания конечностей на полу, авто-JCM `MorphTarget` кривых, физики одежды/волос и жёстких сокетов пропсов в открытом UE5 внутри `ScopedEditorTransaction` используй декларативный JSON-контракт `solve_bio_transition`:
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
    { "prop_node": "Weapon_Right", "attach_bone": "hand_r", "maintain_initial_offset": true }
  ]
}
```

## 5. Сквозной экспорт FBX и QA-рендер в UE5 (`export_station_fbx`, `capture_qa_views`)
* `Scripts/ue5_live_bridge.py` (`:17348`, все изменения в `unreal.ScopedEditorTransaction`) поддерживает прямые действия:
  * **`export_fbx`** (в Копилоте — `{"tool":"export_station_fbx","path":"D:/Out/UE5_Asset.fbx","target":"/Game/..."}`): бездиалоговый экспорт через `unreal.AssetExportTask` + `unreal.ExporterFBX` в координатах `+Z up` (см).
  * **`capture_qa_views`** (в Копилоте — `{"tool":"capture_qa_views","focus":"проверь материалы и позу"}`): съёмка 4 ракурсов уровня (`front`, `side_r`, `back`, `top_3q`) в PNG через Slate post-tick callback с восстановлением положения камеры.
* Если редактор UE5 офлайн (и доступен `.blend`/FBX контекст) или вызван `validate_scene_qa`, `LiveBridgeService` прозрачно выполняет fallback через Blender headless (`--background`).

