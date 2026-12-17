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

## 4. Локальная генерация бесшовных PBR-текстур (`generate_pbr_texture` — SD A1111 / Forge / ComfyUI Flux)
* Перед вызовом генерации при активной опции **Выгружать LLM/VLM из VRAM перед запуском SD/Flux** хаб автоматически освобождает видеопамять (критично для карт 8 ГБ VRAM).
* Сервис `GenerativeTextureService` поддерживает **A1111 / Forge** (`POST /sdapi/v1/txt2img`, `tiling: true`) и **ComfyUI / Flux** (`POST /prompt`, `GET /history/{id}`, `GET /view`), синтезирует companion PBR-карты (`*_diffuse.png`, OpenGL tangent-space `*_normal.png` с Sobel 3x3, `*_roughness.png`, `*_metallic.png`, `*_ao.png`) с учётом `materialHint` (`fabric`/`silk`/`leather`/`gold`/`silver`/`chrome`/`skin`/`wood`/`glass`) и сразу запускает детерминированную PBR-валидацию (POT-разрешение, проверка не-пустого `Diffuse`, `Normal` `meanB >= 120`, grayscale-согласованность, совпадение размеров набора).
* Параметры `generate_pbr_texture`:
  * `prompt`, `negativePrompt`, `assetName`, `outputDir`, `width` / `height` (256..2048, шаг 64), `steps` (1..80), `cfgScale`, `seed`, `seamless` (`true`/`false`), `generatePbrMaps` (`true`/`false`), `materialHint`, `backend` (`auto`/`a1111`/`comfyui`).
  * `convertForTarget: true` + `targetProfile` (`ue5` / `unity_urp` / `unity_hdrp`) — сразу упаковывает карты через `TexturePipelineService` в `_D/_N/_ORM` или `_Albedo/_Normal/_MaskMap`.
  * `applyToTarget: true` (или фильтры `target` / `targetCategory` / `slotPattern`) на станции **Blender** или **DAZ** — автоматически применяет сгенерированный PBR-набор к материалам в сцене.
  ```agent_tool
  {"tool":"generate_pbr_texture","prompt":"seamless aged brown leather grain, studio lighting, flat diffuse albedo","assetName":"Jacket_Leather","materialHint":"leather","width":1024,"height":1024,"seamless":true,"generatePbrMaps":true,"applyToTarget":true,"targetCategory":"clothing","slotPattern":"*leather*"}
  ```
