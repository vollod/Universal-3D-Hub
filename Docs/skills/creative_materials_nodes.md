# Скилл: Материалы, ноды PBR и шейдеры (DAZ / Blender 5.x / UE5 / Unity)

## 1. Blender 4.2 – 5.2 (Principled BSDF — важные изменения API)
* **Сокеты Blender 4.0–5.2:**
  * Используй **`Specular IOR Level`** (старое имя `Specular` удалено).
  * Используй **`Coat Weight`** / **`Coat Roughness`** (вместо `Clearcoat`), **`Subsurface Weight`** (вместо `Subsurface`), **`Transmission Weight`**, **`Emission Color`** + **`Emission Strength`**.
  * Настройка сглаживания: **`mesh.use_auto_smooth` удален в 4.1+**; используй `bpy.ops.object.shade_smooth()` или модификатор Smooth by Angle.
* **Подключение PBR-карты в Shader Node Tree:**
  ```python
  import bpy
  mat = bpy.data.materials.new(name="MI_Character_Cloth")
  mat.use_nodes = True
  nt = mat.node_tree
  bsdf = nt.nodes.get("Principled BSDF")
  bsdf.inputs["Base Color"].default_value = (0.75, 0.2, 0.2, 1.0)
  bsdf.inputs["Roughness"].default_value = 0.45
  bsdf.inputs["Specular IOR Level"].default_value = 0.5
  ```
* **Быстрая замена материала/цвета/PBR-карт (`material_texture_swap` с Undo и обновлением `materials_spec.json`):**
  * Фильтры цели: `target` (имя/маска объекта), `targetCategory` (`body`/`clothing`/`shoes`/`jewelry`/`furniture`), `slotPattern` (`*skin*`, `*leather*`, `*sofa*`) или `slotIndex`.
  * Пресеты `preset`: `skin`, `silk`, `denim`, `gold`, `silver`, `chrome`, `wood`, `fabric`, `glass`, `leather`.
  * Карты текстур: `diffusePath` (`sRGB`), `roughnessPath`, `metallicPath`, `normalPath`, `aoPath` (автоматически выставляется `Non-Color`, UV не сбиваются):
  ```agent_tool
  {"tool":"material_texture_swap","targetCategory":"shoes","slotPattern":"*leather*","preset":"leather","baseColor":"#3B1E1A","normalPath":"D:/Tex/Leather_N.png"}
  ```

## 2. DAZ Studio (Iray / PBR Поверхности `.dsa`)
* Пресеты материалов (`.duf`) загружаются через `App.getContentMgr().openFile(path, true)` на выделенную фигуру.
* Прямой доступ к поверхностям объекта: `oObj.getCurrentShape().getNumMaterials()` -> `getMaterial(i)`.

## 3. Упаковка и стандарты текстур игровых движков
* **Unreal Engine 5 / inZOI ModKit:**
  * `T_<Name>_D.png` (sRGB = True)
  * `T_<Name>_N.png` (**DirectX**, инвертированный канал Y `G = 255 - G`, sRGB = False)
  * `T_<Name>_ORM.png` (`R = AO`, `G = Roughness`, `B = Metallic`, sRGB = False)
* **Unity URP / HDRP:**
  * `T_<Name>_Albedo.png` (sRGB = True)
  * `T_<Name>_Normal.png` (**OpenGL**, **БЕЗ инверсии канала Y**, Texture Type = Normal map)
  * `T_<Name>_MaskMap.png` (`R = Metallic`, `G = AO`, `B = Detail (255)`, `A = Smoothness = 255 - Roughness`)
  * `T_<Name>_MetallicSmoothness.png` для стандартного `Universal Render Pipeline/Lit` (`RGB = Metallic`, `A = Smoothness`).
