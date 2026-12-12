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
