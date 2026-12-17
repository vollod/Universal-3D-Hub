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

