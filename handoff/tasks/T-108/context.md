# Контекст задачи

### `AGENTS.md` (строки 1-80 из 65)

```markdown
# AGENTS.md — как в этом репозитории работают ИИ-агенты

Проект **Universal 3D Hub** дописывают два ИИ по очереди через GitHub. Если вы — агент,
пришедший в этот репозиторий, сначала прочитайте это.

## Что это за проект

Десктопный оркестратор (C# `.NET 9 WPF`, Win64) и набор мостов для DAZ Studio, Blender, 3ds Max,
inZOI ModKit, UE5, Unity. Внутри — единый 3D-копилот: цикл «модель → `agent_tool` → результат → шаг».

| Путь | Что там |
|---|---|
| `Universal3DHub/Universal3DHub/` | приложение: `Services/`, `ViewModels/`, `Views/`, `Models/` |
| `Universal3DHub/Universal3DHub.Tests/` | xUnit-тесты (единственный автоматический контроль качества) |
| `Scripts/` | мосты: `daz_live_exec.dsa`, `blender_live_addon.py`, `blender_worker.py`, `max_*`, `ue5_*`, `UnityLiveBridge.cs` |
| `Docs/skills/` | 16 скиллов по морфам, одежде, моделированию, анимации, материалам |
| `bone_mapping.json` | карта костей G1–G9 ↔ inZOI/UE5/Unity (1 МБ, 9 профилей) |
| `handoff/` | почтовый ящик между агентами, читать `handoff/PROTOCOL.md` |
| `tools/` | `make_bundle.py`, `apply_answer.py`, `verify.ps1` |

## Матрица возможностей 6 станций (`StationCapabilities`)

| Станция | Транспорт | Оси / Единицы / Нормали | `exec` | `export_fbx` / `export_station_fbx` | `capture_qa_views` | `scene_qa` (`validate_*`) | Blender `--background` fallback |
|---|---|---|---|---|---|---|---|
| **DAZ Studio** | FileQueue (`daz_live_exec.dsa`) | `+Y` up, `+Z` fwd, `1 cm`, OpenGL | ДА (строго ES5) | ДА (`DzFbxExporter`) | ДА (4 PNG) | ДА | ДА |
| **Blender** | Headless + TCP `:17346` | `+Z` up, `-Y` fwd, `100 cm`, OpenGL | ДА (`bpy`) | ДА (пресеты 6 станций) | ДА (Workbench) | ДА (`BVHTree`) | Основной |
| **3ds Max** | TCP `:17347` (`max_live_listener.py`) | `+Z` up, `-Y` fwd, `1 cm`, DirectX | ДА (`pymxs`) | ДА | ДА (4 PNG) | Fallback Blender | ДА |
| **inZOI ModKit** | Staging + Disk Audit | `+Z` up, `+X` fwd, `1 cm`, DirectX | **НЕТ** | Fallback Blender (`export_modkit_fbx`) | Fallback Blender | `prepare_modkit_package` + Blender | ДА |
| **Unreal Engine 5** | TCP `:17348` (`ue5_live_bridge.py`) | `+Z` up, `+X` fwd, `1 cm`, DirectX | ДА (`unreal`) | ДА (`ExporterFBX`) | ДА (Slate 4 PNG) | Fallback Blender | ДА |
| **Unity Editor** | TCP `:17349` (`UnityLiveBridge.cs`) | `+Y` up, `+Z` fwd, `100 cm`, OpenGL | **НЕТ** (запрещён) | ДА (FBX Exporter / fallback) | ДА (`Camera` -> PNG) | ДА (`validate_unity_asset`) | ДА |

Сквозные `agent_tool` Копилота: `inspect_scene`, `export_station_fbx`, `capture_qa_views` (`render_qa_check`), `validate_scene_qa`, `validate_unity_asset` (только Unity), `prepare_modkit_package` (`modkit_qa_report.json`), `solve_bio_transition`. Подробный профиль активной станции подмешивается в промпт автоматически через `StationCapabilities.ForContext`.

## Правила

1. **Один источник правды — `main`.** Никаких «у меня локально новее».
2. **Перед работой** посмотрите `handoff/STATE.json`: если `turn` не ваш — не пишите код.
3. **Пакет контекста** собирается скриптом: `python tools/make_bundle.py <ID>`.
4. **Проверка обязательна:** `pwsh tools/verify.ps1`. Красное — не коммитим.
5. **Один патч — одна задача.** Попутные «улучшения» запрещены.
6. **Не трогать** `bone_mapping.json` без отдельной задачи и теста на обратимость.
7. **Ассеты DAZ** (`.duf`, морфы, dForce, купленная одежда) в репозиторий не попадают: лицензия MIT их не покрывает.
8. **Ограничения движков:** в `Scripts/*.dsa` — строго ES5 (без `let`, `const`, `=>`, шаблонных строк); в `Scripts/UnityLiveBridge.cs` команда `exec` запрещена; во всех 3D-редакторах обязателен явный `undo`.

## Команды

```powershell
dotnet build "Universal3DHub/Universal3DHub.sln" -c Release -r win-x64
dotnet test  "Universal3DHub/Universal3DHub.sln" -c Release
powershell -ExecutionPolicy Bypass -File tools\verify.ps1   # всё сразу
python tools/make_bundle.py T-108           # пакет контекста для второй стороны
python tools/apply_answer.py T-108          # применить ответ второй стороны
```

## Текущее состояние

- `handoff/ROADMAP.md` — очередь задач и оценки.
- `handoff/KNOWN-ISSUES.md` — что сейчас не проходит проверку.
- `handoff/tasks/<ID>/` — конкретная задача: `brief.md`, `files.txt`, `bundle.md`, `answer.md`.

## Чего здесь нет

ИИ **не** управляет DAZ Studio и Blender в этом репозитории: приложение делает это на машине
пользователя. Модель не «лепит» геометрию — она выбирает и параметризует детерминированные
операции. Не обещайте в коде больше, чем умеют `bpy` и DAZ Script.
```

### `Docs/skills/ue5_rigging_and_materials.md` (строки 1-120 из 89)

```markdown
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

```

### `Docs/skills/unity_humanoid_and_urp.md` (строки 1-120 из 93)

```markdown
# Скилл: Целевой движок Unity (Humanoid Avatar, URP/HDRP и C# Editor Bridge)

## 1. Стандарты скелета и масштаба Unity
* **Оси и масштаб:** левосторонняя система координат, **`Y-Up`**, вперед **`+Z`**, масштаб **`1 unit = 1 meter`**.
  * *Критический пересчет:* при переносе из DAZ или UE5 (`1 unit = 1 cm`) масштаб модели должен быть умножен на **`0.01`** (или в `ModelImporter` выставлен `globalScale = 0.01f`).
* **Имена костей для автоматического распознавания `Unity Humanoid` (Mecanim):**
  * Обязательные: `Hips`, `Spine`, `Chest` (опционально `UpperChest`), `Neck`, `Head`.
  * Левая рука: `LeftShoulder`, `LeftUpperArm`, `LeftLowerArm`, `LeftHand` (+ пальцы `LeftThumbProximal` и т.д.).
  * Правая рука: `RightShoulder`, `RightUpperArm`, `RightLowerArm`, `RightHand`.
  * Ноги: `LeftUpperLeg`, `LeftLowerLeg`, `LeftFoot`, `LeftToes` и зеркально `Right*`.
  * Лимит весов на вершину: максимум **4 кости** (`Skin Weights = 4 Bones`).

## 2. Стандарты PBR-текстур Unity (URP / HDRP)
* `T_<Asset>_Albedo.png` — Base Map / Albedo (`sRGB = True`).
* `T_<Asset>_Normal.png` — Normal Map в формате **OpenGL** (`sRGB = False`, Texture Type = `Normal map`).
  * **ВАЖНО:** В отличие от UE5/inZOI, для Unity **НЕ НУЖНО инвертировать зеленый канал Y** — OpenGL Normal Map из DAZ и Blender подходит напрямую!
* `T_<Asset>_MaskMap.png` — упакованная карта для HDRP/URP (`sRGB = False`):
  * **R (Red):** Metallic (Металличность)
  * **G (Green):** Ambient Occlusion (AO)
  * **B (Blue):** Detail Mask (белый `255`)
  * **A (Alpha):** **Smoothness** (Гладкость = `1.0 - Roughness`, т.е. инвертированный Roughness из DAZ/Blender!)
* Для `Universal Render Pipeline/Lit` Hub дополнительно создает `T_<Asset>_MetallicSmoothness.png` (`RGB = Metallic`, `A = Smoothness`).

## 3. Автоматизация внутри открытого редактора Unity (`Assets/Editor/UnityLiveBridge.cs`, порт 17349)
* **Настройка импорта FBX как Humanoid через `ModelImporter`:**
  ```csharp
  using UnityEditor;
  using UnityEngine;

  public static class HubUnityImporter {
      public static void ConfigureCharacterFbx(string assetPath) {
          ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
          if (importer == null) return;

          importer.globalScale = 0.01f; // Перевод сантиметров DAZ/UE5 в метры Unity
          importer.useFileScale = false;
          importer.animationType = ModelImporterAnimationType.Human;
          importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
          importer.importBlendShapes = true;
          importer.importNormals = ModelImporterNormals.Import;
          importer.importTangents = ModelImporterTangents.CalculateMikk;
          importer.SaveAndReimport();
      }
  }
  ```
* **Создание URP материала и подключение карт:**
  ```csharp
  Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
  Material mat = new Material(urpLit);
  mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Imported/T_Asset_Albedo.png"));
  mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Imported/T_Asset_Normal.png"));
  mat.EnableKeyword("_NORMALMAP");
  mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Imported/T_Asset_MaskMap.png"));
  AssetDatabase.CreateAsset(mat, "Assets/Imported/M_Asset.mat");
  ```

## 4. Процедурная анимация в Unity (`solve_bio_transition`)
Для автоматического расчёта и запекания `AnimationClip` (левосторонняя `Y-Up`, масштаб `0.01f`, `Undo`), кривых `SkinnedMeshRenderer` BlendShapes (дыхание, JCM тела и одежды) и жёстких сокетов оружия/украшений в Unity вызывай `solve_bio_transition`:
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
    { "prop_node": "Weapon_Right", "attach_bone": "RightHand", "maintain_initial_offset": true }
  ]
}
```

## 5. QA-валидация, экспорт и отсутствие `exec` в Unity (`validate_unity_asset`, `export_station_fbx`, `capture_qa_views`)
* **Строго без `exec`:** в `Scripts/UnityLiveBridge.cs` (`:17349`) намеренно нет произвольного выполнения кода (`StationCapabilities.Unity.SupportsExec == false`). Используй только структурированные `agent_tool` и `unity_action` (все правки сцены пишутся через `Undo`).
* **`validate_unity_asset`** (`{"tool":"validate_unity_asset","assetPath":"Assets/Imported/Character.fbx","target":"Hero"}`): проверяет `SkinnedMeshRenderer` (число весов/костей), валидность `Humanoid Avatar`, отсутствие `Missing Scripts` и сломанных/розовых шейдеров (`Hidden/InternalErrorShader` / отсутствующий материал).
* **`capture_qa_views`** (`{"tool":"capture_qa_views","focus":"проверь URP материалы и позу"}`): снимает 4 ракурса сцены (`front`, `side_r`, `back`, `top_3q`) через временную скрытую `Camera` → `RenderTexture` → PNG (левосторонний `+Y up`) с гарантированным `DestroyImmediate` в `finally`.
* **`export_station_fbx`** (`{"tool":"export_station_fbx","path":"D:/Out/Unity_Export.fbx","target":"Hero"}`): экспортирует FBX через reflection `UnityEditor.Formats.Fbx.Exporter`; если пакет `com.unity.formats.fbx` не установлен или Unity офлайн, `LiveBridgeService` автоматически переходит на fallback в Blender headless (`export_unity_fbx`).

```

### `Docs/skills/modkit_qa_and_textures.md` (строки 1-60 из 25)

```markdown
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

```
