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
