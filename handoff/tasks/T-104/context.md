# Контекст задачи

### `Scripts/UnityLiveBridge.cs` (строки 1-50 из 1192)

```csharp
// Universal 3D Hub — Live Command Bridge for Unity Editor (Stage 5)
//
// Установка в проекте Unity:
//   Скопируйте этот файл в папку Assets/Editor/UnityLiveBridge.cs вашего Unity-проекта.
//   Окно состояния: Window -> Universal 3D Hub -> Live Bridge (порт 127.0.0.1:17349).
//
// Возможности:
//   - Слушает TCP JSON-команды на 127.0.0.1:17349 (без конфликта с UE5 на 17348).
//   - Выполняет все операции Unity API строго в главном потоке через EditorApplication.update.
//   - Поддерживает: ping, inspect_scene, import_fbx_humanoid, setup_urp_hdrp_material, set_blendshapes.

#if UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Universal3DHub.UnityBridge
{
    [InitializeOnLoad]
    public static class HubLiveServer
    {
        public const string Host = "127.0.0.1";
        public const int Port = 17349;

        private sealed class PendingRequest
        {
            public string RawJson;
            public ManualResetEventSlim Done = new ManualResetEventSlim(false);
            public string ResponseJson;
        }

        private static TcpListener _listener;
        private static Thread _listenerThread;
        private static volatile bool _running;
        private static readonly ConcurrentQueue<PendingRequest> Queue = new ConcurrentQueue<PendingRequest>();

        public static bool IsRunning => _running;
        public static int CommandCount { get; private set; }
        public static string LastCommand { get; private set; } = "Ожидание команд...";

        static HubLiveServer()
```

### `Scripts/UnityLiveBridge.cs` (строки 455-990 из 1192)

```csharp
                if (idx < 0) return BuildResponse(false, "", $"BlendShape '{shapeName}' не найден на {go.name}.");

                Undo.RecordObject(smr, "Universal3DHub BlendShape");
                smr.SetBlendShapeWeight(idx, weight);
                return BuildResponse(true, $"BlendShape '{shapeName}' = {weight} на {go.name}", "");
            }

            if (action == "capture_qa_views")
            {
                return CaptureQaViews(dict);
            }

            if (action == "export_fbx")
            {
                return ExportFbxViaReflection(dict);
            }

            if (action == "validate_unity_asset")
            {
                return ValidateUnityAsset(dict);
            }

            return BuildResponse(false, "", $"Неизвестное действие Unity: {action}");
        }

        private static string CaptureQaViews(Dictionary<string, object> dict)
        {
            var outputDir = GetStr(dict, "outputDir", "");
            if (string.IsNullOrWhiteSpace(outputDir))
            {
                outputDir = Path.Combine(Path.GetTempPath(), "Universal3DHub_QA");
            }
            Directory.CreateDirectory(outputDir);

            var rawPrefix = GetStr(dict, "prefix", "qa");
            var prefixSb = new StringBuilder();
            foreach (var ch in rawPrefix)
            {
                prefixSb.Append(char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' ? ch : '_');
            }
            var prefix = prefixSb.ToString().Trim('_');
            if (string.IsNullOrEmpty(prefix)) prefix = "qa";

            var reqViews = new List<string>();
            if (dict.TryGetValue("views", out var vObj) && vObj is List<object> vList && vList.Count > 0)
            {
                foreach (var item in vList)
                {
                    if (item != null) reqViews.Add(item.ToString().Trim().ToLowerInvariant());
                }
            }
            if (reqViews.Count == 0)
            {
                reqViews.AddRange(new[] { "front", "side_r", "back", "top_3q" });
            }

            int width = 512;
            int height = 512;
            if (dict.TryGetValue("resolution", out var rObj) && rObj is List<object> rList && rList.Count >= 2)
            {
                width = Mathf.Clamp(Convert.ToInt32(rList[0]), 256, 1024);
                height = Mathf.Clamp(Convert.ToInt32(rList[1]), 256, 1024);
            }

            var targetName = GetStr(dict, "target", "");
            ComputeUnityQaBounds(targetName, out var center, out var radius);
            var dist = Mathf.Max(radius * 2.45f, 1.1f);

            // Unity: +Y up, +Z forward, +X right (метры, unitScaleCm = 100.0)
            var viewOffsets = new Dictionary<string, Vector3>(StringComparer.OrdinalIgnoreCase)
            {
                ["front"] = new Vector3(0f, 0f, dist),
                ["side_r"] = new Vector3(dist, 0f, 0f),
                ["back"] = new Vector3(0f, 0f, -dist),
                ["top_3q"] = new Vector3(dist * 0.65f, dist * 0.55f, dist * 0.65f),
            };

            var prevActiveRt = RenderTexture.active;
            GameObject camGo = null;
            RenderTexture rt = null;
            Texture2D tex = null;

            var renderedViews = new List<string>();
            var imagePaths = new List<string>();

            try
            {
                camGo = new GameObject("_Hub_QA_Cam")
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                var cam = camGo.AddComponent<Camera>();
                cam.enabled = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.18f, 0.2f, 0.24f, 1f);
                cam.fieldOfView = 45f;
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = Mathf.Max(100f, dist * 20f);

                rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                rt.Create();
                tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

                foreach (var viewKey in reqViews)
                {
                    if (!viewOffsets.TryGetValue(viewKey, out var offset)) continue;

                    camGo.transform.position = center + offset;
                    camGo.transform.LookAt(center, Vector3.up);

                    cam.targetTexture = rt;
                    RenderTexture.active = rt;
                    cam.Render();

                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();

                    var outPath = Path.Combine(outputDir, $"{prefix}_{viewKey}.png").Replace('\\', '/');
                    File.WriteAllBytes(outPath, tex.EncodeToPNG());
                    renderedViews.Add("{\"view\":" + JsonEscape(viewKey) + ",\"path\":" + JsonEscape(outPath) + "}");
                    imagePaths.Add(outPath);
                }
            }
            finally
            {
                RenderTexture.active = prevActiveRt;
                if (camGo != null)
                {
                    var camComp = camGo.GetComponent<Camera>();
                    if (camComp != null) camComp.targetTexture = null;
                    UnityEngine.Object.DestroyImmediate(camGo);
                }
                if (rt != null)
                {
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }
                if (tex != null)
                {
                    UnityEngine.Object.DestroyImmediate(tex);
                }
            }

            var dataJson = "{"
                + "\"outputDir\":" + JsonEscape(outputDir.Replace('\\', '/')) + ","
                + "\"views\":[" + string.Join(",", renderedViews) + "],"
                + "\"imagePaths\":" + JsonStringArray(imagePaths) + ","
                + "\"resolution\":[" + width + "," + height + "],"
                + "\"coordinateSystem\":{\"upAxis\":\"+Y\",\"forwardAxis\":\"+Z\",\"unitScaleCm\":100.0}"
                + "}";

            return BuildResponse(true, $"Снято {imagePaths.Count} QA-ракурсов Unity в {outputDir}.", "", dataJson);
        }

        private static void ComputeUnityQaBounds(string targetName, out Vector3 center, out float radius)
        {
            var targets = new List<GameObject>();
            if (!string.IsNullOrWhiteSpace(targetName))
            {
                var found = GameObject.Find(targetName);
                if (found != null) targets.Add(found);
            }
            if (targets.Count == 0 && Selection.activeGameObject != null)
            {
                targets.Add(Selection.activeGameObject);
            }
            if (targets.Count == 0)
            {
                targets.AddRange(UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects());
            }

            var hasBounds = false;
            var combined = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var root in targets)
            {
                if (root == null) continue;
                foreach (var r in root.GetComponentsInChildren<Renderer>(false))
                {
                    if (r == null || !r.enabled) continue;
                    var b = r.bounds;
                    if (b.size.sqrMagnitude <= 1e-8f) continue;
                    if (!hasBounds)
                    {
                        combined = b;
                        hasBounds = true;
                    }
                    else
                    {
                        combined.Encapsulate(b);
                    }
                }
            }

            if (hasBounds)
            {
                center = combined.center;
                radius = Mathf.Max(0.25f, combined.extents.magnitude);
                return;
            }

            center = new Vector3(0f, 0.9f, 0f);
            radius = 0.95f;
        }

        private static Type FindUnityFbxExporterType()
        {
            const string fullTypeName = "UnityEditor.Formats.Fbx.Exporter.ModelExporter";
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullTypeName, throwOnError: false);
                if (t != null) return t;
            }
            return null;
        }

        private static string ExportFbxViaReflection(Dictionary<string, object> dict)
        {
            var rawPath = GetStr(dict, "path", "");
            if (string.IsNullOrWhiteSpace(rawPath))
            {
                rawPath = GetStr(dict, "exportPath", "");
            }
            if (string.IsNullOrWhiteSpace(rawPath))
            {
                return BuildResponse(false, "", "Для export_fbx требуется параметр path.");
            }

            var exporterType = FindUnityFbxExporterType();
            if (exporterType == null)
            {
                const string missingData = "{\"packageMissing\":true,\"requiredPackage\":\"com.unity.formats.fbx\"}";
                return BuildResponse(
                    false,
                    "",
                    "Пакет Unity FBX Exporter (com.unity.formats.fbx / UnityEditor.Formats.Fbx.Exporter) не установлен в проекте Unity. Установите его через Package Manager или используйте Blender headless fallback.",
                    missingData);
            }

            var outPath = Path.GetFullPath(rawPath).Replace('\\', '/');
            var parentDir = Path.GetDirectoryName(outPath);
            if (!string.IsNullOrWhiteSpace(parentDir))
            {
                Directory.CreateDirectory(parentDir);
            }

            var targetName = GetStr(dict, "target", "");
            var assetPath = GetStr(dict, "assetPath", "");
            var exportTargets = new List<UnityEngine.Object>();

            if (!string.IsNullOrWhiteSpace(assetPath))
            {
                var mainAsset = AssetDatabase.LoadMainAssetAtPath(assetPath);
                if (mainAsset != null) exportTargets.Add(mainAsset);
            }
            if (exportTargets.Count == 0 && !string.IsNullOrWhiteSpace(targetName))
            {
                var go = GameObject.Find(targetName);
                if (go != null) exportTargets.Add(go);
            }
            if (exportTargets.Count == 0 && Selection.activeGameObject != null)
            {
                exportTargets.Add(Selection.activeGameObject);
            }
            if (exportTargets.Count == 0 && Selection.activeObject != null)
            {
                exportTargets.Add(Selection.activeObject);
            }
            if (exportTargets.Count == 0)
            {
                foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    if (root != null && root.GetComponent<Camera>() == null && root.GetComponent<Light>() == null)
                    {
                        exportTargets.Add(root);
                    }
                }
            }

            if (exportTargets.Count == 0)
            {
                return BuildResponse(false, "", "Не найден объект/ассет сцены Unity для export_fbx.");
            }

            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Universal3DHub Export FBX");
            var prevSelection = Selection.objects;

            try
            {
                object exportedRes = null;
                var exportObjectsMethod = exporterType.GetMethod(
                    "ExportObjects",
                    BindingFlags.Public | BindingFlags.Static,
                    null,
                    new[] { typeof(string), typeof(UnityEngine.Object[]) },
                    null);
                var exportObjectMethod = exporterType.GetMethod(
                    "ExportObject",
                    BindingFlags.Public | BindingFlags.Static,
                    null,
                    new[] { typeof(string), typeof(UnityEngine.Object) },
                    null);

                if (exportObjectsMethod != null && (exportTargets.Count > 1 || exportObjectMethod == null))
                {
                    exportedRes = exportObjectsMethod.Invoke(null, new object[] { outPath, exportTargets.ToArray() });
                }
                else if (exportObjectMethod != null)
                {
                    exportedRes = exportObjectMethod.Invoke(null, new object[] { outPath, exportTargets[0] });
                }
                else
                {
                    return BuildResponse(false, "", "В UnityEditor.Formats.Fbx.Exporter.ModelExporter не найдены методы ExportObject/ExportObjects.");
                }

                if (exportedRes == null && !File.Exists(outPath))
                {
                    return BuildResponse(false, "", $"ModelExporter не создал FBX-файл: {outPath}");
                }

                var dataJson = "{"
                    + "\"exportedPath\":" + JsonEscape(outPath) + ","
                    + "\"exportedCount\":" + exportTargets.Count + ","
                    + "\"primaryObject\":" + JsonEscape(exportTargets[0].name) + ","
                    + "\"fbxFormat\":\"Unity FbxExporter\","
                    + "\"coordinateSystem\":{\"upAxis\":\"+Y\",\"forwardAxis\":\"+Z\",\"unitScaleCm\":100.0}"
                    + "}";

                return BuildResponse(true, $"FBX экспортирован из Unity ({exportTargets[0].name}) -> {outPath}", "", dataJson);
            }
            catch (TargetInvocationException tie)
            {
                var msg = tie.InnerException != null ? tie.InnerException.Message : tie.Message;
                return BuildResponse(false, "", $"Ошибка Unity ModelExporter: {msg}");
            }
            finally
            {
                Selection.objects = prevSelection;
                Undo.CollapseUndoOperations(undoGroup);
            }
        }

        private static string ValidateUnityAsset(Dictionary<string, object> dict)
        {
            var targetName = GetStr(dict, "target", "");
            var assetPath = GetStr(dict, "assetPath", "");
            var requireHumanoid = !dict.ContainsKey("requireHumanoid") || Convert.ToBoolean(dict["requireHumanoid"]);

            var roots = new List<GameObject>();
            if (!string.IsNullOrWhiteSpace(assetPath))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (prefab != null) roots.Add(prefab);
            }
            if (roots.Count == 0 && !string.IsNullOrWhiteSpace(targetName))
            {
                var go = GameObject.Find(targetName);
                if (go != null) roots.Add(go);
            }
            if (roots.Count == 0 && Selection.activeGameObject != null)
            {
                roots.Add(Selection.activeGameObject);
            }
            if (roots.Count == 0)
            {
                roots.AddRange(UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects());
            }

            if (roots.Count == 0)
            {
                return BuildResponse(false, "", "Нет объектов для проверки validate_unity_asset.");
            }

            var issuesJson = new List<string>();
            int skinnedCount = 0;
            int brokenSkinnedCount = 0;
            int animatorCount = 0;
            bool hasValidHumanoidAvatar = false;
            int missingScriptsCount = 0;
            int pinkOrErrorMaterialCount = 0;
            int emptyMaterialSlotsCount = 0;

            void AddIssue(string code, string severity, string objName, string detail)
            {
                issuesJson.Add("{"
                    + "\"code\":" + JsonEscape(code) + ","
                    + "\"severity\":" + JsonEscape(severity) + ","
                    + "\"object\":" + JsonEscape(objName) + ","
                    + "\"detail\":" + JsonEscape(detail)
                    + "}");
            }

            if (!string.IsNullOrWhiteSpace(assetPath))
            {
                var mi = AssetImporter.GetAtPath(assetPath) as ModelImporter;
                if (mi != null && requireHumanoid && mi.animationType != ModelImporterAnimationType.Human)
                {
                    AddIssue("importer_not_humanoid", "warning", assetPath, $"ModelImporter.animationType={mi.animationType} (ожидался Humanoid).");
                }
            }

            foreach (var root in roots)
            {
                if (root == null) continue;

                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                {
                    int miss = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
                    if (miss > 0)
                    {
                        missingScriptsCount += miss;
                        AddIssue("missing_scripts", "error", tr.gameObject.name, $"Найдено Missing Scripts: {miss}");
                    }
                }

                foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    skinnedCount++;
                    if (smr.sharedMesh == null)
                    {
                        brokenSkinnedCount++;
                        AddIssue("missing_shared_mesh", "error", smr.gameObject.name, "SkinnedMeshRenderer.sharedMesh == null.");
                        continue;
                    }
                    if (smr.sharedMesh.bindposes != null && smr.sharedMesh.bindposes.Length > 0 && (smr.bones == null || smr.bones.Length == 0))
                    {
                        brokenSkinnedCount++;
                        AddIssue("missing_skin_bones", "error", smr.gameObject.name, "У SkinnedMeshRenderer отсутствует массив bones при наличии bindposes.");
                    }
                    if (smr.rootBone == null)
                    {
                        AddIssue("missing_root_bone", "warning", smr.gameObject.name, "У SkinnedMeshRenderer не назначена rootBone.");
                    }
                }

                foreach (var anim in root.GetComponentsInChildren<Animator>(true))
                {
                    animatorCount++;
                    if (anim.avatar == null)
                    {
                        AddIssue("missing_avatar", requireHumanoid ? "error" : "warning", anim.gameObject.name, "У Animator отсутствует Avatar.");
                        continue;
                    }
                    if (!anim.avatar.isValid)
                    {
                        AddIssue("invalid_avatar", "error", anim.gameObject.name, $"Avatar '{anim.avatar.name}' помечен невалидным.");
                        continue;
                    }
                    if (anim.avatar.isHuman)
                    {
                        hasValidHumanoidAvatar = true;
                    }
                    else if (requireHumanoid)
                    {
                        AddIssue("avatar_not_humanoid", "error", anim.gameObject.name, $"Avatar '{anim.avatar.name}' не является Humanoid.");
                    }
                }

                foreach (var ren in root.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = ren.sharedMaterials;
                    if (mats == null || mats.Length == 0)
                    {
                        emptyMaterialSlotsCount++;
                        AddIssue("no_materials", "warning", ren.gameObject.name, "У Renderer нет ни одного материала.");
                        continue;
                    }

                    for (int mIdx = 0; mIdx < mats.Length; mIdx++)
                    {
                        var mat = mats[mIdx];
                        if (mat == null)
                        {
                            emptyMaterialSlotsCount++;
                            AddIssue("empty_material_slot", "error", ren.gameObject.name, $"Пустой слот материала #{mIdx}.");
                            continue;
                        }
                        var shader = mat.shader;
                        var shaderName = shader != null ? shader.name : "";
                        bool isPink = shader == null
                            || shaderName == "Hidden/InternalErrorShader"
                            || shaderName.IndexOf("InternalErrorShader", StringComparison.OrdinalIgnoreCase) >= 0
                            || !shader.isSupported;
                        if (isPink)
                        {
                            pinkOrErrorMaterialCount++;
                            AddIssue("pink_or_error_shader", "error", $"{ren.gameObject.name}:{mat.name}", $"Розовый/битый шейдер: '{shaderName}'.");
                        }
                    }
                }
            }

            bool humanoidMissingOnRig = requireHumanoid && (skinnedCount > 0 || animatorCount > 0) && !hasValidHumanoidAvatar;
            if (humanoidMissingOnRig && animatorCount == 0)
            {
                AddIssue("missing_animator", "error", roots[0].name, "На персонаже с SkinnedMeshRenderer не найден Animator с Humanoid Avatar.");
            }

            bool passed = missingScriptsCount == 0
                && brokenSkinnedCount == 0
                && pinkOrErrorMaterialCount == 0
                && emptyMaterialSlotsCount == 0
                && !humanoidMissingOnRig;

            var dataJson = "{"
                + "\"passed\":" + (passed ? "true" : "false") + ","
                + "\"issueCount\":" + issuesJson.Count + ","
                + "\"skinnedMeshCount\":" + skinnedCount + ","
                + "\"brokenSkinnedMeshCount\":" + brokenSkinnedCount + ","
                + "\"animatorCount\":" + animatorCount + ","
                + "\"hasValidHumanoidAvatar\":" + (hasValidHumanoidAvatar ? "true" : "false") + ","
                + "\"missingScriptsCount\":" + missingScriptsCount + ","
                + "\"pinkOrErrorMaterialCount\":" + pinkOrErrorMaterialCount + ","
                + "\"emptyMaterialSlotsCount\":" + emptyMaterialSlotsCount + ","
                + "\"issues\":[" + string.Join(",", issuesJson) + "],"
                + "\"coordinateSystem\":{\"upAxis\":\"+Y\",\"forwardAxis\":\"+Z\",\"unitScaleCm\":100.0}"
                + "}";

            var summary = passed
                ? $"QA-проверка Unity пройдена (SkinnedMesh={skinnedCount}, Humanoid={hasValidHumanoidAvatar}, MissingScripts=0, PinkMats=0)."
                : $"QA-проверка Unity выявила проблемы ({issuesJson.Count}): MissingScripts={missingScriptsCount}, PinkMats={pinkOrErrorMaterialCount}, BrokenSMR={brokenSkinnedCount}, Humanoid={hasValidHumanoidAvatar}.";

            return BuildResponse(true, summary, "", dataJson);
        }

        private static Texture2D FindUnityTextureBySuffix(string folder, string suffix)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) return null;
            foreach (var file in Directory.GetFiles(folder, "*.png", SearchOption.TopDirectoryOnly))
            {
                if (Path.GetFileNameWithoutExtension(file).EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    var norm = file.Replace('\\', '/');
                    var idx = norm.IndexOf("/Assets/", StringComparison.OrdinalIgnoreCase);
```
