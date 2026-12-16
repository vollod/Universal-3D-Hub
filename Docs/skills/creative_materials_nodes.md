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

## 2. DAZ Studio (Iray / PBR Поверхности `.dsa` — `set_surface_material`)
* Для точечной или массовой правки поверхностей (`DzMaterial`) используй инструмент **`set_surface_material`** (с `Undo`, без зависающих диалогов):
  * Фильтры: `target` (имя/маска узла), `targetCategory` (`body`/`clothing`/`underwear`/`shoes`/`jewelry`/`furniture`), `material`/`slot`, `slotPattern` (`*skin*`, `*leather*`, `*sofa*`), `slotIndex`.
  * Параметры Iray/PBR: `preset` (`skin`, `silk`, `denim`, `gold`, `silver`, `chrome`, `wood`, `fabric`, `glass`, `leather`), `baseColor` (`#RRGGBB`), `roughness` (`Glossy Roughness`), `metallic` (`Metallic Weight`), `cutoutOpacity` (`Cutout Opacity` — кружево/стекло), `ior`.
  * Карты текстур (`DzImageMgr`): `diffusePath`, `roughnessPath`, `metallicPath`, `normalPath`, `bumpPath`, `opacityPath`, `emissionPath`.
  * Локальный material-пресет `.duf`: `presetPath` (автоматически выделяет узел и нужные поверхности, затем вызывает `App.getContentMgr().openFile(path, true)`).
  * Инвентаризация поверхностей без изменений: `{"tool":"set_surface_material","subAction":"list_surfaces","target":"Genesis8Female"}`.
  ```agent_tool
  {"tool":"set_surface_material","targetCategory":"clothing","slotPattern":"*lace*","baseColor":"#1E1E24","cutoutOpacity":0.65,"roughness":0.35}
  ```
* Прямой доступ в произвольном ES5-коде: `oObj.getCurrentShape().getNumMaterials()` -> `getMaterial(i)`.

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
