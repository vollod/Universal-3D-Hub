# Скилл: Аудит inZOI ModKit (UE5) и PBR-текстуры

## 1. Чек-лист перед импортом в inZOI ModKit
* **Геометрия и трансформации:** `1 unit = 1 cm`, `Z-Up`, Scale `(1,1,1)`, группы сглаживания (Smoothing Groups), вывернутые наружу нормали.
* **Скелет и веса:** корень `root` в `(0,0,0)`, без прослойки `Armature`, без Leaf Bones, максимум **4 влияния на вершину**, `UnmappedBones` пустой.
* **Статика (`StaticProp`):** обязателен второй UV-канал `UV1` без перекрытий в `[0..1]`, коллизии `UCX_<MeshName>`.
* **Бюджеты:** декор `500–3k tris`, мебель `2k–15k tris`, одежда/волосы `8k–25k tris` (DAZ > 50k прогонять через Decimate).

## 2. Материалы и текстуры PBR (UE5)
* Слоты материалов: только латиница без пробелов (например `MI_Jacket_Fabric`, `MI_Metal`), оптимально 1–5 слотов.
* Имена файлов текстур (PNG/TGA, разрешение 512 / 1024 / 2048 / 4096):
  * `T_<Asset>_D.png` — BaseColor / Diffuse (sRGB ON)
  * `T_<Asset>_N.png` — Normal Map **DirectX** (инверсия G-канала при переносе из OpenGL/DAZ/Blender)
  * `T_<Asset>_ORM.png` — `R=AO`, `G=Roughness`, `B=Metallic` (sRGB OFF)
  * `T_<Asset>_M.png` — Opacity / Mask для кружев и волос

## 3. Действия агента ModKit (`prepare_modkit_package`, `modkit_qa_report.json` и fallback)
* Сначала вызывай `inspect_scene` (аудит `manifest.json`, FBX, `UnmappedBones`, `MaterialSlots`, текстур и папки ModKit).
* Если не хватает `_D`/`_N`/`_ORM` — вызывай `convert_textures_ue5`.
* Для финальной сборки вызывай `prepare_modkit_package` (`PrepareModKitPackageAsync` в `ModKitAdapter.cs`):
  * при доступности Blender headless прогоняет `cleanup_bone_suffixes`, `limit_weights_and_normalize` (`<= 4` + `Normalize All`), `ensure_uv1_lightmap` (`UV1`) и `export_modkit_fbx`;
  * проверяет целевой скелет `InzoiBase`, наличие корневой кости `root` в `(0, 0, 0)` без прослойки `Armature`, `UV1`, коллизии `UCX_<MeshName>` (для `StaticProp`), латиницу без пробелов и `<= 5` слотов материалов;
  * конвертирует/проверяет текстуры `_D`, DirectX `_N` (Y-инверсия), `_ORM`, `_M` (POT `512..4096`) и сохраняет **`modkit_qa_report.json`** в папку пакета ModKit (и в `Outbox/Job_<JobId>/`).
* Для `inZOI ModKit` команды `exec` нет; вызовы `capture_qa_views`, `export_station_fbx` и `validate_scene_qa` выполняются прозрачно через Blender headless fallback. При критических ошибках костей/UV/весов предложи пользователю эстафету возврата в Blender или 3ds Max через `request_hub_handoff`.

