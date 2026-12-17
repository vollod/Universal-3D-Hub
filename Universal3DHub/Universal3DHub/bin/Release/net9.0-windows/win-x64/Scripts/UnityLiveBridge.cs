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
using System.Globalization;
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
        {
            Start();
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Stop;
        }

        public static void Start()
        {
            if (_running) return;
            try
            {
                _running = true;
                _listener = new TcpListener(IPAddress.Parse(Host), Port);
                _listener.Start();

                _listenerThread = new Thread(AcceptLoop) { IsBackground = true };
                _listenerThread.Start();

                EditorApplication.update -= DrainMainThreadQueue;
                EditorApplication.update += DrainMainThreadQueue;
                Debug.Log($"[Universal3DHub] Unity Live Bridge запущен на {Host}:{Port}");
            }
            catch (Exception ex)
            {
                _running = false;
                Debug.LogWarning($"[Universal3DHub] Не удалось запустить Unity Live Bridge на :{Port}: {ex.Message}");
            }
        }

        public static void Stop()
        {
            _running = false;
            EditorApplication.update -= DrainMainThreadQueue;
            try { _listener?.Stop(); } catch { /* ignore */ }
            _listener = null;
        }

        private static void AcceptLoop()
        {
            while (_running && _listener != null)
            {
                try
                {
                    var client = _listener.AcceptTcpClient();
                    var t = new Thread(() => HandleClient(client)) { IsBackground = true };
                    t.Start();
                }
                catch
                {
                    if (!_running) break;
                    Thread.Sleep(50);
                }
            }
        }

        private static void HandleClient(TcpClient client)
        {
            using (client)
            using (var stream = client.GetStream())
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                try
                {
                    var line = reader.ReadLine();
                    if (string.IsNullOrWhiteSpace(line)) return;

                    var req = new PendingRequest { RawJson = line };
                    Queue.Enqueue(req);

                    if (!req.Done.Wait(120000))
                    {
                        req.ResponseJson = "{\"ok\":false,\"output\":\"\",\"error\":\"Таймаут выполнения в главном потоке Unity.\"}";
                    }

                    var outBytes = Encoding.UTF8.GetBytes((req.ResponseJson ?? "{\"ok\":false,\"error\":\"Empty\"}") + "\n");
                    stream.Write(outBytes, 0, outBytes.Length);
                    stream.Flush();
                }
                catch (Exception ex)
                {
                    var err = "{\"ok\":false,\"output\":\"\",\"error\":" + JsonEscape(ex.Message) + "}\n";
                    var bytes = Encoding.UTF8.GetBytes(err);
                    stream.Write(bytes, 0, bytes.Length);
                }
            }
        }

        private static void DrainMainThreadQueue()
        {
            while (Queue.TryDequeue(out var req))
            {
                try
                {
                    req.ResponseJson = ExecuteOnMainThread(req.RawJson);
                }
                catch (Exception ex)
                {
                    req.ResponseJson = "{\"ok\":false,\"output\":\"\",\"error\":" + JsonEscape(ex.Message) + "}";
                }
                finally
                {
                    req.Done.Set();
                }
            }
        }

        private static string ExecuteOnMainThread(string rawJson)
        {
            var dict = MiniJson.Deserialize(rawJson) as Dictionary<string, object>;
            if (dict == null)
            {
                return BuildResponse(false, "", "Некорректный JSON-запрос.");
            }

            var cmd = GetStr(dict, "cmd", "ping").ToLowerInvariant();
            if (cmd == "ping")
            {
                return BuildResponse(true, $"Unity {Application.unityVersion} готов (:{Port}).", "");
            }

            if (cmd == "inspect_scene")
            {
                CommandCount++;
                LastCommand = "inspect_scene";
                return InspectScene();
            }

            if (cmd == "action")
            {
                var action = GetStr(dict, "action", "").ToLowerInvariant();
                CommandCount++;
                LastCommand = action;
                return ExecuteAction(action, dict);
            }

            return BuildResponse(false, "", $"Неизвестная команда Unity Bridge: {cmd}");
        }

        private static string InspectScene()
        {
            var pipeline = DetectRenderPipeline();
            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            var sbObjs = new List<string>();
            var animators = new List<string>();
            var blendShapeSummary = new List<string>();

            foreach (var root in roots)
            {
                sbObjs.Add(root.name);
                foreach (var anim in root.GetComponentsInChildren<Animator>(true))
                {
                    var isHuman = anim.avatar != null && anim.avatar.isHuman;
                    animators.Add($"{anim.gameObject.name}(Human={isHuman})");
                }
                foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (smr.sharedMesh != null && smr.sharedMesh.blendShapeCount > 0)
                    {
                        blendShapeSummary.Add($"{smr.gameObject.name}:{smr.sharedMesh.blendShapeCount}");
                    }
                }
            }

            var packages = new List<string>();
            var manifestFile = Path.Combine(Directory.GetCurrentDirectory(), "Packages", "manifest.json");
            if (File.Exists(manifestFile))
            {
                var parsed = MiniJson.Deserialize(File.ReadAllText(manifestFile)) as Dictionary<string, object>;
                if (parsed != null && parsed.TryGetValue("dependencies", out var depsObj) && depsObj is Dictionary<string, object> deps)
                {
                    foreach (var kv in deps)
                    {
                        packages.Add($"{kv.Key}@{kv.Value}");
                    }
                }
            }

            var dataJson = "{"
                + "\"unityVersion\":" + JsonEscape(Application.unityVersion) + ","
                + "\"renderPipeline\":" + JsonEscape(pipeline) + ","
                + "\"sceneName\":" + JsonEscape(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name) + ","
                + "\"rootObjects\":" + JsonStringArray(sbObjs) + ","
                + "\"animators\":" + JsonStringArray(animators) + ","
                + "\"blendShapeMeshes\":" + JsonStringArray(blendShapeSummary) + ","
                + "\"installedPackages\":" + JsonStringArray(packages)
                + "}";

            var summary = $"Unity {Application.unityVersion} ({pipeline}): объектов={roots.Length}, Animators={animators.Count}, пакетов={packages.Count}";
            return BuildResponse(true, summary, "", dataJson);
        }

        private static string ExecuteAction(string action, Dictionary<string, object> dict)
        {
            if (action == "import_fbx_humanoid")
            {
                var srcFbx = GetStr(dict, "path", "");
                var assetTarget = GetStr(dict, "assetPath", "Assets/Imported/Character.fbx");
                var setupAvatar = !dict.ContainsKey("humanoid") || Convert.ToBoolean(dict["humanoid"]);
                var globalScale = dict.ContainsKey("globalScale") ? Convert.ToSingle(dict["globalScale"]) : 0.01f;

                if (!string.IsNullOrWhiteSpace(srcFbx) && File.Exists(srcFbx))
                {
                    var fullDest = Path.GetFullPath(assetTarget);
                    Directory.CreateDirectory(Path.GetDirectoryName(fullDest) ?? "Assets/Imported");
                    File.Copy(srcFbx, fullDest, true);
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                }

                var importer = AssetImporter.GetAtPath(assetTarget) as ModelImporter;
                if (importer == null)
                {
                    return BuildResponse(false, "", $"ModelImporter не найден по пути {assetTarget}");
                }

                importer.globalScale = globalScale;
                importer.useFileScale = false;
                importer.importBlendShapes = true;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.CalculateMikk;
                if (setupAvatar)
                {
                    importer.animationType = ModelImporterAnimationType.Human;
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                }
                else
                {
                    importer.animationType = ModelImporterAnimationType.Generic;
                }

                importer.SaveAndReimport();
                return BuildResponse(true, $"FBX настроен в Unity ({(setupAvatar ? "Humanoid" : "Generic")}, scale={globalScale}): {assetTarget}", "");
            }

            if (action == "setup_urp_hdrp_material")
            {
                var matPath = GetStr(dict, "materialPath", "Assets/Imported/M_Hub_Asset.mat");
                var albedoPath = GetStr(dict, "albedoPath", "");
                var normalPath = GetStr(dict, "normalPath", "");
                var maskMapPath = GetStr(dict, "maskMapPath", "");

                EnsureTextureImport(albedoPath, isNormal: false, srgb: true);
                EnsureTextureImport(normalPath, isNormal: true, srgb: false);
                EnsureTextureImport(maskMapPath, isNormal: false, srgb: false);

                var pipeline = DetectRenderPipeline();
                Shader shader = Shader.Find(
                    pipeline == "HDRP" ? "HDRP/Lit"
                    : pipeline == "URP" ? "Universal Render Pipeline/Lit"
                    : "Standard");
                if (shader == null) shader = Shader.Find("Standard");

                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(matPath)) ?? "Assets/Imported");
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else
                {
                    Undo.RecordObject(mat, "Universal3DHub Material Setup");
                    mat.shader = shader;
                }

                var albedo = string.IsNullOrEmpty(albedoPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
                var normal = string.IsNullOrEmpty(normalPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                var mask = string.IsNullOrEmpty(maskMapPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(maskMapPath);

                if (albedo != null)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                    if (mat.HasProperty("_BaseColorMap")) mat.SetTexture("_BaseColorMap", albedo);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
                }
                if (normal != null)
                {
                    if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", normal);
                    if (mat.HasProperty("_NormalMap")) mat.SetTexture("_NormalMap", normal);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (mask != null)
                {
                    if (mat.HasProperty("_MaskMap")) mat.SetTexture("_MaskMap", mask);
                    if (mat.HasProperty("_MetallicGlossMap")) mat.SetTexture("_MetallicGlossMap", mask);
                }

                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssets();
                return BuildResponse(true, $"Материал Unity ({pipeline}) создан/обновлен: {matPath}", "");
            }

            if (action == "apply_materials_spec")
            {
                var specPath = GetStr(dict, "specPath", "");
                var materialsFolder = GetStr(dict, "materialsDir", "Assets/Imported/Materials");
                var texturesFolder = GetStr(dict, "texturesDir", "Assets/Imported/Textures");

                if (string.IsNullOrWhiteSpace(specPath) || !File.Exists(specPath))
                {
                    return BuildResponse(false, "", $"Файл materials_spec.json не найден: {specPath}");
                }

                var parsed = MiniJson.Deserialize(File.ReadAllText(specPath)) as Dictionary<string, object>;
                if (parsed == null || !parsed.TryGetValue("materials", out var matsObj) || matsObj is not List<object> matList)
                {
                    return BuildResponse(false, "", "Некорректная структура materials_spec.json");
                }

                var pipeline = DetectRenderPipeline();
                Shader shader = Shader.Find(
                    pipeline == "HDRP" ? "HDRP/Lit"
                    : pipeline == "URP" ? "Universal Render Pipeline/Lit"
                    : "Standard");
                if (shader == null) shader = Shader.Find("Standard");

                Directory.CreateDirectory(Path.GetFullPath(materialsFolder));
                var albedoAsset = FindUnityTextureBySuffix(texturesFolder, "_Albedo");
                var normalAsset = FindUnityTextureBySuffix(texturesFolder, "_Normal");
                var maskAsset = FindUnityTextureBySuffix(texturesFolder, "_MaskMap")
                    ?? FindUnityTextureBySuffix(texturesFolder, "_MetallicSmoothness");

                var updated = 0;
                foreach (var item in matList)
                {
                    if (!(item is Dictionary<string, object> m)) continue;
                    var matName = GetStr(m, "name", "MI_Hub_Mat");
                    var matPath = $"{materialsFolder.TrimEnd('/')}/{matName}.mat";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (mat == null)
                    {
                        mat = new Material(shader);
                        AssetDatabase.CreateAsset(mat, matPath);
                    }
                    else
                    {
                        Undo.RecordObject(mat, "Universal3DHub Materials Spec");
                        mat.shader = shader;
                    }

                    var bc = ReadColor(m, "baseColor", Color.white);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", bc);
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", bc);

                    var metallic = GetFloat(m, "metallic", 0f);
                    var roughness = GetFloat(m, "roughness", 0.5f);
                    var smoothness = Mathf.Clamp01(1f - roughness);
                    if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
                    if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

                    var emStrength = GetFloat(m, "emissionStrength", 0f);
                    if (emStrength > 0.001f)
                    {
                        var ec = ReadColor(m, "emissionColor", Color.black) * emStrength;
                        mat.EnableKeyword("_EMISSION");
                        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", ec);
                    }

                    var alphaMode = GetStr(m, "alphaMode", "OPAQUE").ToUpperInvariant();
                    if (alphaMode == "MASK" && mat.HasProperty("_AlphaClip"))
                    {
                        mat.SetFloat("_AlphaClip", 1f);
                        mat.EnableKeyword("_ALPHATEST_ON");
                    }

                    if (albedoAsset != null)
                    {
                        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedoAsset);
                        if (mat.HasProperty("_BaseColorMap")) mat.SetTexture("_BaseColorMap", albedoAsset);
                        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedoAsset);
                    }
                    if (normalAsset != null)
                    {
                        if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", normalAsset);
                        if (mat.HasProperty("_NormalMap")) mat.SetTexture("_NormalMap", normalAsset);
                        mat.EnableKeyword("_NORMALMAP");
                    }
                    if (maskAsset != null)
                    {
                        if (mat.HasProperty("_MaskMap")) mat.SetTexture("_MaskMap", maskAsset);
                        if (mat.HasProperty("_MetallicGlossMap")) mat.SetTexture("_MetallicGlossMap", maskAsset);
                    }

                    EditorUtility.SetDirty(mat);
                    updated++;
                }

                AssetDatabase.SaveAssets();
                return BuildResponse(true, $"Собрано материалов Unity ({pipeline}) по materials_spec.json: {updated} шт.", "");
            }

            if (action == "set_blendshapes")
            {
                var targetName = GetStr(dict, "target", "");
                var shapeName = GetStr(dict, "shape", "");
                var weight = dict.ContainsKey("weight") ? Convert.ToSingle(dict["weight"]) : 100f;

                var go = string.IsNullOrEmpty(targetName) ? Selection.activeGameObject : GameObject.Find(targetName);
                if (go == null) return BuildResponse(false, "", "Не найден целевой GameObject в сцене Unity.");

                var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
                if (smr == null || smr.sharedMesh == null) return BuildResponse(false, "", "У объекта нет SkinnedMeshRenderer.");

                var idx = smr.sharedMesh.GetBlendShapeIndex(shapeName);
                if (idx < 0) return BuildResponse(false, "", $"BlendShape '{shapeName}' не найден на {go.name}.");

                Undo.RecordObject(smr, "Universal3DHub BlendShape");
                smr.SetBlendShapeWeight(idx, weight);
                return BuildResponse(true, $"BlendShape '{shapeName}' = {weight} на {go.name}", "");
            }

            if (action == "capture_scene_pose_hierarchy")
            {
                return CaptureScenePoseHierarchy(dict);
            }

            if (action == "apply_baked_animation")
            {
                return ApplyBakedAnimation(dict);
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

        private static GameObject ResolveTargetRigRoot(string targetName)
        {
            if (!string.IsNullOrWhiteSpace(targetName))
            {
                var found = GameObject.Find(targetName);
                if (found != null) return found;
            }

            if (Selection.activeGameObject != null)
            {
                var selAnim = Selection.activeGameObject.GetComponentInParent<Animator>() ?? Selection.activeGameObject.GetComponentInChildren<Animator>();
                if (selAnim != null) return selAnim.gameObject;
                return Selection.activeGameObject;
            }

            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var r in roots)
            {
                var anim = r.GetComponentInChildren<Animator>(true);
                if (anim != null) return anim.gameObject;
            }
            return roots.Length > 0 ? roots[0] : null;
        }

        private static List<Transform> CollectOrderedSkeletonBones(GameObject root)
        {
            var set = new HashSet<Transform>();
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.bones == null) continue;
                foreach (var b in smr.bones)
                {
                    if (b != null) set.Add(b);
                }
            }

            if (set.Count == 0)
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t == root.transform) continue;
                    if (t.GetComponent<Camera>() != null || t.GetComponent<Light>() != null) continue;
                    if (t.GetComponent<SkinnedMeshRenderer>() == null && t.GetComponent<MeshRenderer>() == null)
                    {
                        set.Add(t);
                    }
                }
            }

            var ordered = new List<Transform>();
            var visited = new HashSet<Transform>();
            void Visit(Transform tr)
            {
                if (tr == null || visited.Contains(tr)) return;
                if (tr.parent != null && set.Contains(tr.parent))
                {
                    Visit(tr.parent);
                }
                visited.Add(tr);
                ordered.Add(tr);
            }

            foreach (var b in set)
            {
                Visit(b);
            }
            return ordered;
        }

        private static string DetectUnitySkeletonType(GameObject root, List<Transform> bones, string hint)
        {
            if (!string.IsNullOrWhiteSpace(hint)) return hint;
            var anim = root.GetComponentInChildren<Animator>(true);
            if (anim != null && anim.avatar != null && anim.avatar.isHuman) return "UnityHumanoid";
            foreach (var b in bones)
            {
                var low = b.name.ToLowerInvariant();
                if (low == "lthighbend" || low == "lforearmbend") return "Genesis8Female";
                if (low == "l_thigh" || low == "l_forearm") return "Genesis9";
            }
            return "UnityHumanoid";
        }

        private static string CaptureScenePoseHierarchy(Dictionary<string, object> dict)
        {
            var targetHint = GetStr(dict, "target", GetStr(dict, "armatureName", ""));
            var skeletonHint = GetStr(dict, "skeletonHint", "");
            var root = ResolveTargetRigRoot(targetHint);
            if (root == null)
            {
                return BuildResponse(false, "", "Персонаж/Animator для capture_scene_pose_hierarchy в сцене Unity не найден.");
            }

            var orderedBones = CollectOrderedSkeletonBones(root);
            var boneSet = new HashSet<Transform>(orderedBones);
            var skeletonType = DetectUnitySkeletonType(root, orderedBones, skeletonHint);

            var bonesJson = new StringBuilder("[");
            for (var i = 0; i < orderedBones.Count; i++)
            {
                var b = orderedBones[i];
                var parent = (b.parent != null && boneSet.Contains(b.parent)) ? b.parent : null;
                var wPos = b.position;
                var wRot = b.rotation;
                var lPos = b.localPosition;
                var lRot = b.localRotation;
                var calLenCm = parent != null ? Vector3.Distance(wPos, parent.position) * 100f : 0f;

                if (i > 0) bonesJson.Append(',');
                bonesJson.Append('{')
                    .Append("\"name\":").Append(JsonEscape(b.name)).Append(',')
                    .Append("\"parent_name\":").Append(parent != null ? JsonEscape(parent.name) : "null").Append(',')
                    .Append("\"world_position\":").Append(JsonVec3(wPos)).Append(',')
                    .Append("\"world_rotation\":").Append(JsonQuat(wRot)).Append(',')
                    .Append("\"local_position\":").Append(JsonVec3(lPos)).Append(',')
                    .Append("\"local_rotation\":").Append(JsonQuat(lRot)).Append(',')
                    .Append("\"scale\":").Append(JsonVec3(b.localScale)).Append(',')
                    .Append("\"calibrated_length_cm\":").Append(F3(calLenCm))
                    .Append('}');
            }
            bonesJson.Append(']');

            var morphsJson = new StringBuilder("[");
            var morphCount = 0;
            var smrs = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            string bodyMeshName = null;
            int maxVerts = -1;
            foreach (var smr in smrs)
            {
                if (smr.sharedMesh == null) continue;
                var low = smr.gameObject.name.ToLowerInvariant();
                if (!low.Contains("cloth") && !low.Contains("dress") && !low.Contains("shirt") && !low.Contains("jacket") && !low.Contains("hair"))
                {
                    if (smr.sharedMesh.vertexCount > maxVerts)
                    {
                        maxVerts = smr.sharedMesh.vertexCount;
                        bodyMeshName = smr.gameObject.name;
                    }
                }
            }

            foreach (var smr in smrs)
            {
                if (smr.sharedMesh == null) continue;
                var bsCount = smr.sharedMesh.blendShapeCount;
                var isCloth = smr.gameObject.name != bodyMeshName;
                for (var bi = 0; bi < bsCount; bi++)
                {
                    var bsName = smr.sharedMesh.GetBlendShapeName(bi);
                    var bsVal = smr.GetBlendShapeWeight(bi) / 100f;
                    if (morphCount > 0) morphsJson.Append(',');
                    morphsJson.Append('{')
                        .Append("\"mesh_name\":").Append(JsonEscape(smr.gameObject.name)).Append(',')
                        .Append("\"morph_name\":").Append(JsonEscape(bsName)).Append(',')
                        .Append("\"value\":").Append(F4(bsVal)).Append(',')
                        .Append("\"is_clothing_mesh\":").Append(isCloth ? "true" : "false")
                        .Append('}');
                    morphCount++;
                }
            }
            morphsJson.Append(']');

            var propsJson = new StringBuilder("[");
            var propCount = 0;
            var sceneRoots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var sr in sceneRoots)
            {
                foreach (var tr in sr.GetComponentsInChildren<Transform>(true))
                {
                    if (tr == root.transform || boneSet.Contains(tr)) continue;
                    if (tr.GetComponent<Camera>() != null || tr.GetComponent<Light>() != null) continue;
                    if (tr.GetComponent<SkinnedMeshRenderer>() != null) continue;
                    if (tr.GetComponent<MeshRenderer>() == null && tr.parent == null) continue;

                    if (propCount > 0) propsJson.Append(',');
                    propsJson.Append('{')
                        .Append("\"name\":").Append(JsonEscape(tr.name)).Append(',')
                        .Append("\"parent_name\":").Append(tr.parent != null ? JsonEscape(tr.parent.name) : "null").Append(',')
                        .Append("\"world_position\":").Append(JsonVec3(tr.position)).Append(',')
                        .Append("\"world_rotation\":").Append(JsonQuat(tr.rotation)).Append(',')
                        .Append("\"scale\":").Append(JsonVec3(tr.localScale))
                        .Append('}');
                    propCount++;
                }
            }
            propsJson.Append(']');

            var dataJson = "{"
                + "\"active_station\":\"Unity\","
                + "\"skeleton_type\":" + JsonEscape(skeletonType) + ","
                + "\"archetype\":\"humanoid\","
                + "\"armature_name\":" + JsonEscape(root.name) + ","
                + "\"bones\":" + bonesJson + ","
                + "\"keyframe_poses\":[],"
                + "\"prop_nodes\":" + propsJson + ","
                + "\"morph_targets\":" + morphsJson
                + "}";

            var summary = $"Захвачена иерархия позы Unity ({root.name}): костей={orderedBones.Count}, пропсов={propCount}, BlendShapes={morphCount}.";
            return BuildResponse(true, summary, "", dataJson);
        }

        private sealed class BoneCurveSet
        {
            public string RelativePath;
            public AnimationCurve RotX = new AnimationCurve();
            public AnimationCurve RotY = new AnimationCurve();
            public AnimationCurve RotZ = new AnimationCurve();
            public AnimationCurve RotW = new AnimationCurve();
            public AnimationCurve PosX;
            public AnimationCurve PosY;
            public AnimationCurve PosZ;
        }

        private sealed class PropCurveSet
        {
            public string RelativePath;
            public Transform Target;
            public AnimationCurve PosX = new AnimationCurve();
            public AnimationCurve PosY = new AnimationCurve();
            public AnimationCurve PosZ = new AnimationCurve();
            public AnimationCurve RotX = new AnimationCurve();
            public AnimationCurve RotY = new AnimationCurve();
            public AnimationCurve RotZ = new AnimationCurve();
            public AnimationCurve RotW = new AnimationCurve();
        }

        private sealed class BlendShapeTarget
        {
            public SkinnedMeshRenderer Renderer;
            public string RelativePath;
            public string BlendShapeName;
            public int Index;
            public AnimationCurve Curve = new AnimationCurve();
        }

        private static string ApplyBakedAnimation(Dictionary<string, object> dict)
        {
            if (!dict.TryGetValue("frames", out var framesObj) || !(framesObj is List<object> rawFrames) || rawFrames.Count == 0)
            {
                return BuildResponse(false, "", "apply_baked_animation требует непустой массив frames.");
            }

            var targetHint = GetStr(dict, "target", "");
            var root = ResolveTargetRigRoot(targetHint);
            if (root == null)
            {
                return BuildResponse(false, "", "Целевой Animator/GameObject для apply_baked_animation в Unity не найден.");
            }

            var fps = Mathf.Clamp((int)Math.Round(GetFloat(dict, "fps", 30f)), 1, 240);
            var orderedBones = CollectOrderedSkeletonBones(root);

            // Предварительное кэширование Transform костей, пропсов и BlendShapes до цикла по кадрам
            var boneCache = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
            foreach (var b in orderedBones)
            {
                if (!boneCache.ContainsKey(b.name)) boneCache[b.name] = b;
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!boneCache.ContainsKey(t.name)) boneCache[t.name] = t;
            }

            var propCache = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
            foreach (var sr in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var t in sr.GetComponentsInChildren<Transform>(true))
                {
                    if (!propCache.ContainsKey(t.name)) propCache[t.name] = t;
                }
            }

            var blendShapeCache = new Dictionary<string, List<BlendShapeTarget>>(StringComparer.OrdinalIgnoreCase);
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                var relPath = AnimationUtility.CalculateTransformPath(smr.transform, root.transform);
                var bsCount = smr.sharedMesh.blendShapeCount;
                for (var i = 0; i < bsCount; i++)
                {
                    var bsName = smr.sharedMesh.GetBlendShapeName(i);
                    if (!blendShapeCache.TryGetValue(bsName, out var list))
                    {
                        list = new List<BlendShapeTarget>();
                        blendShapeCache[bsName] = list;
                    }
                    list.Add(new BlendShapeTarget
                    {
                        Renderer = smr,
                        RelativePath = relPath,
                        BlendShapeName = bsName,
                        Index = i
                    });
                }
            }

            var sortedFrames = new List<Dictionary<string, object>>();
            foreach (var item in rawFrames)
            {
                if (item is Dictionary<string, object> fDict) sortedFrames.Add(fDict);
            }
            sortedFrames.Sort((a, b) => GetFloat(a, "frame", 0f).CompareTo(GetFloat(b, "frame", 0f)));

            var startFrame = (int)Math.Round(GetFloat(sortedFrames[0], "frame", 0f));
            var endFrame = (int)Math.Round(GetFloat(sortedFrames[sortedFrames.Count - 1], "frame", 0f));

            var boneCurves = new Dictionary<string, BoneCurveSet>(StringComparer.OrdinalIgnoreCase);
            var propCurves = new Dictionary<string, PropCurveSet>(StringComparer.OrdinalIgnoreCase);
            var usedBlendShapes = new HashSet<BlendShapeTarget>();
            var missingBones = new List<string>();
            var missingProps = new List<string>();

            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("AI Bio Animation");

            var appliedBoneKeys = 0;
            var appliedPropKeys = 0;
            var appliedMorphKeys = 0;

            foreach (var fr in sortedFrames)
            {
                var fNum = GetFloat(fr, "frame", 0f);
                var tSec = (fNum - startFrame) / fps;

                if (fr.TryGetValue("bones", out var bonesObj) && bonesObj is Dictionary<string, object> bonesMap)
                {
                    foreach (var kv in bonesMap)
                    {
                        if (!(kv.Value is Dictionary<string, object> bData)) continue;
                        if (!boneCache.TryGetValue(kv.Key, out var bTr))
                        {
                            if (!missingBones.Contains(kv.Key)) missingBones.Add(kv.Key);
                            continue;
                        }

                        var isRoot = bTr.parent == null || bTr.parent == root.transform
                            || kv.Key.Equals("hips", StringComparison.OrdinalIgnoreCase)
                            || kv.Key.Equals("pelvis", StringComparison.OrdinalIgnoreCase)
                            || kv.Key.Equals("hip", StringComparison.OrdinalIgnoreCase);

                        Quaternion lRot = bTr.localRotation;
                        if (TryReadQuat(bData, "local_rotation", out var parsedLr))
                        {
                            lRot = parsedLr;
                        }
                        else if (TryReadQuat(bData, "world_rotation", out var parsedWr))
                        {
                            lRot = bTr.parent != null ? Quaternion.Inverse(bTr.parent.rotation) * parsedWr : parsedWr;
                        }

                        if (!boneCurves.TryGetValue(bTr.name, out var bc))
                        {
                            bc = new BoneCurveSet
                            {
                                RelativePath = AnimationUtility.CalculateTransformPath(bTr, root.transform)
                            };
                            if (isRoot)
                            {
                                bc.PosX = new AnimationCurve();
                                bc.PosY = new AnimationCurve();
                                bc.PosZ = new AnimationCurve();
                            }
                            boneCurves[bTr.name] = bc;
                        }

                        bc.RotX.AddKey(tSec, lRot.x);
                        bc.RotY.AddKey(tSec, lRot.y);
                        bc.RotZ.AddKey(tSec, lRot.z);
                        bc.RotW.AddKey(tSec, lRot.w);

                        Vector3? targetLocalPos = null;
                        if (isRoot && TryReadVec3(bData, "world_position", out var wPos))
                        {
                            targetLocalPos = bTr.parent != null ? bTr.parent.InverseTransformPoint(wPos) : wPos;
                        }
                        else if (isRoot && TryReadVec3(bData, "local_position", out var lPos))
                        {
                            targetLocalPos = lPos;
                        }

                        if (targetLocalPos.HasValue && bc.PosX != null)
                        {
                            bc.PosX.AddKey(tSec, targetLocalPos.Value.x);
                            bc.PosY.AddKey(tSec, targetLocalPos.Value.y);
                            bc.PosZ.AddKey(tSec, targetLocalPos.Value.z);
                        }

                        Undo.RecordObject(bTr, "AI Bio Animation Bone");
                        bTr.localRotation = lRot;
                        if (targetLocalPos.HasValue) bTr.localPosition = targetLocalPos.Value;
                        appliedBoneKeys++;
                    }
                }

                if (fr.TryGetValue("props", out var propsObj) && propsObj is Dictionary<string, object> propsMap)
                {
                    foreach (var kv in propsMap)
                    {
                        if (!(kv.Value is Dictionary<string, object> pData)) continue;
                        if (!propCache.TryGetValue(kv.Key, out var pTr))
                        {
                            if (!missingProps.Contains(kv.Key)) missingProps.Add(kv.Key);
                            continue;
                        }

                        Undo.RecordObject(pTr, "AI Bio Animation Prop");
                        if (TryReadVec3(pData, "world_position", out var pWp)) pTr.position = pWp;
                        if (TryReadQuat(pData, "world_rotation", out var pWr)) pTr.rotation = pWr;

                        if (pTr.IsChildOf(root.transform))
                        {
                            if (!propCurves.TryGetValue(pTr.name, out var pc))
                            {
                                pc = new PropCurveSet
                                {
                                    RelativePath = AnimationUtility.CalculateTransformPath(pTr, root.transform),
                                    Target = pTr
                                };
                                propCurves[pTr.name] = pc;
                            }
                            pc.PosX.AddKey(tSec, pTr.localPosition.x);
                            pc.PosY.AddKey(tSec, pTr.localPosition.y);
                            pc.PosZ.AddKey(tSec, pTr.localPosition.z);
                            pc.RotX.AddKey(tSec, pTr.localRotation.x);
                            pc.RotY.AddKey(tSec, pTr.localRotation.y);
                            pc.RotZ.AddKey(tSec, pTr.localRotation.z);
                            pc.RotW.AddKey(tSec, pTr.localRotation.w);
                        }
                        appliedPropKeys++;
                    }
                }

                if (fr.TryGetValue("morphs", out var morphsObj) && morphsObj is Dictionary<string, object> morphsMap)
                {
                    foreach (var kv in morphsMap)
                    {
                        if (!blendShapeCache.TryGetValue(kv.Key, out var targets)) continue;
                        var raw = Convert.ToSingle(kv.Value, CultureInfo.InvariantCulture);
                        var weight = Mathf.Abs(raw) <= 1.0001f ? raw * 100f : raw;
                        foreach (var tgt in targets)
                        {
                            tgt.Curve.AddKey(tSec, weight);
                            usedBlendShapes.Add(tgt);
                            Undo.RecordObject(tgt.Renderer, "AI Bio Animation BlendShape");
                            tgt.Renderer.SetBlendShapeWeight(tgt.Index, weight);
                            appliedMorphKeys++;
                        }
                    }
                }
            }

            var animDir = "Assets/Imported/Animations";
            Directory.CreateDirectory(Path.GetFullPath(animDir));
            var clipPath = $"{animDir}/{root.name}_BioTransition.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip { frameRate = fps };
                AssetDatabase.CreateAsset(clip, clipPath);
                Undo.RegisterCreatedObjectUndo(clip, "AI Bio Animation Clip");
            }
            else
            {
                Undo.RecordObject(clip, "AI Bio Animation Clip");
                clip.ClearCurves();
                clip.frameRate = fps;
            }

            foreach (var bc in boneCurves.Values)
            {
                clip.SetCurve(bc.RelativePath, typeof(Transform), "localRotation.x", bc.RotX);
                clip.SetCurve(bc.RelativePath, typeof(Transform), "localRotation.y", bc.RotY);
                clip.SetCurve(bc.RelativePath, typeof(Transform), "localRotation.z", bc.RotZ);
                clip.SetCurve(bc.RelativePath, typeof(Transform), "localRotation.w", bc.RotW);
                if (bc.PosX != null)
                {
                    clip.SetCurve(bc.RelativePath, typeof(Transform), "localPosition.x", bc.PosX);
                    clip.SetCurve(bc.RelativePath, typeof(Transform), "localPosition.y", bc.PosY);
                    clip.SetCurve(bc.RelativePath, typeof(Transform), "localPosition.z", bc.PosZ);
                }
            }

            foreach (var pc in propCurves.Values)
            {
                clip.SetCurve(pc.RelativePath, typeof(Transform), "localPosition.x", pc.PosX);
                clip.SetCurve(pc.RelativePath, typeof(Transform), "localPosition.y", pc.PosY);
                clip.SetCurve(pc.RelativePath, typeof(Transform), "localPosition.z", pc.PosZ);
                clip.SetCurve(pc.RelativePath, typeof(Transform), "localRotation.x", pc.RotX);
                clip.SetCurve(pc.RelativePath, typeof(Transform), "localRotation.y", pc.RotY);
                clip.SetCurve(pc.RelativePath, typeof(Transform), "localRotation.z", pc.RotZ);
                clip.SetCurve(pc.RelativePath, typeof(Transform), "localRotation.w", pc.RotW);
            }

            foreach (var tgt in usedBlendShapes)
            {
                clip.SetCurve(tgt.RelativePath, typeof(SkinnedMeshRenderer), "blendShape." + tgt.BlendShapeName, tgt.Curve);
            }

            clip.EnsureQuaternionContinuity();
            EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssets();
            Undo.CollapseUndoOperations(undoGroup);

            var dataJson = "{"
                + "\"armature\":" + JsonEscape(root.name) + ","
                + "\"clipPath\":" + JsonEscape(clipPath) + ","
                + "\"fps\":" + fps.ToString(CultureInfo.InvariantCulture) + ","
                + "\"start_frame\":" + startFrame.ToString(CultureInfo.InvariantCulture) + ","
                + "\"end_frame\":" + endFrame.ToString(CultureInfo.InvariantCulture) + ","
                + "\"frames_count\":" + sortedFrames.Count.ToString(CultureInfo.InvariantCulture) + ","
                + "\"applied_bone_keys\":" + appliedBoneKeys.ToString(CultureInfo.InvariantCulture) + ","
                + "\"applied_prop_keys\":" + appliedPropKeys.ToString(CultureInfo.InvariantCulture) + ","
                + "\"applied_morph_keys\":" + appliedMorphKeys.ToString(CultureInfo.InvariantCulture) + ","
                + "\"missing_bones\":" + JsonStringArray(missingBones) + ","
                + "\"missing_props\":" + JsonStringArray(missingProps)
                + "}";

            var summary = $"Запечена анимация apply_baked_animation в Unity ({fps} FPS, {clipPath}): костей={appliedBoneKeys}, пропсов={appliedPropKeys}, BlendShapes={appliedMorphKeys}.";
            return BuildResponse(true, summary, "", dataJson);
        }

        private static bool TryReadVec3(Dictionary<string, object> parent, string key, out Vector3 vec)
        {
            vec = Vector3.zero;
            if (!parent.TryGetValue(key, out var raw) || !(raw is Dictionary<string, object> d)) return false;
            vec = new Vector3(GetFloat(d, "x", 0f), GetFloat(d, "y", 0f), GetFloat(d, "z", 0f));
            return true;
        }

        private static bool TryReadQuat(Dictionary<string, object> parent, string key, out Quaternion quat)
        {
            quat = Quaternion.identity;
            if (!parent.TryGetValue(key, out var raw) || !(raw is Dictionary<string, object> d)) return false;
            var q = new Quaternion(GetFloat(d, "x", 0f), GetFloat(d, "y", 0f), GetFloat(d, "z", 0f), GetFloat(d, "w", 1f));
            quat = (q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w) > 1e-8f ? Quaternion.Normalize(q) : Quaternion.identity;
            return true;
        }

        private static string F3(float v) => (float.IsNaN(v) || float.IsInfinity(v) ? 0f : v).ToString("0.###", CultureInfo.InvariantCulture);
        private static string F4(float v) => (float.IsNaN(v) || float.IsInfinity(v) ? 0f : v).ToString("0.####", CultureInfo.InvariantCulture);
        private static string F6(float v) => (float.IsNaN(v) || float.IsInfinity(v) ? 0f : v).ToString("0.######", CultureInfo.InvariantCulture);

        private static string JsonVec3(Vector3 v) =>
            "{\"x\":" + F4(v.x) + ",\"y\":" + F4(v.y) + ",\"z\":" + F4(v.z) + "}";

        private static string JsonQuat(Quaternion q)
        {
            var n = (q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w) > 1e-8f ? Quaternion.Normalize(q) : Quaternion.identity;
            return "{\"x\":" + F6(n.x) + ",\"y\":" + F6(n.y) + ",\"z\":" + F6(n.z) + ",\"w\":" + F6(n.w) + "}";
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
                    if (idx >= 0)
                    {
                        var assetPath = norm.Substring(idx + 1);
                        EnsureTextureImport(assetPath, suffix.Contains("Normal", StringComparison.OrdinalIgnoreCase), suffix.Contains("Albedo", StringComparison.OrdinalIgnoreCase));
                        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                    }
                }
            }
            return null;
        }

        private static float GetFloat(Dictionary<string, object> dict, string key, float fallback)
        {
            if (!dict.TryGetValue(key, out var v) || v == null) return fallback;
            return Convert.ToSingle(v);
        }

        private static Color ReadColor(Dictionary<string, object> dict, string key, Color fallback)
        {
            if (!dict.TryGetValue(key, out var v) || !(v is List<object> arr) || arr.Count < 3) return fallback;
            return new Color(
                Convert.ToSingle(arr[0]),
                Convert.ToSingle(arr[1]),
                Convert.ToSingle(arr[2]),
                arr.Count > 3 ? Convert.ToSingle(arr[3]) : 1f);
        }

        private static void EnsureTextureImport(string assetPath, bool isNormal, bool srgb)
        {
            if (string.IsNullOrWhiteSpace(assetPath)) return;
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            ti.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = srgb;
            ti.SaveAndReimport();
        }

        private static string DetectRenderPipeline()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null) return "Built-in";
            var name = rp.GetType().Name;
            if (name.IndexOf("HDRenderPipeline", StringComparison.OrdinalIgnoreCase) >= 0) return "HDRP";
            if (name.IndexOf("UniversalRenderPipeline", StringComparison.OrdinalIgnoreCase) >= 0) return "URP";
            return name;
        }

        private static string GetStr(Dictionary<string, object> dict, string key, string fallback)
        {
            return dict.TryGetValue(key, out var v) && v != null ? v.ToString() : fallback;
        }

        private static string BuildResponse(bool ok, string output, string error, string dataJson = "null")
        {
            return "{"
                + "\"ok\":" + (ok ? "true" : "false") + ","
                + "\"output\":" + JsonEscape(output ?? "") + ","
                + "\"error\":" + JsonEscape(error ?? "") + ","
                + "\"data\":" + (string.IsNullOrEmpty(dataJson) ? "null" : dataJson)
                + "}";
        }

        private static string JsonStringArray(IEnumerable<string> items)
        {
            var sb = new StringBuilder("[");
            var first = true;
            foreach (var item in items)
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append(JsonEscape(item));
            }
            sb.Append(']');
            return sb.ToString();
        }

        private static string JsonEscape(string s)
        {
            return "\"" + (s ?? "")
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n") + "\"";
        }
    }

    public sealed class HubBridgeWindow : EditorWindow
    {
        [MenuItem("Window/Universal 3D Hub/Live Bridge")]
        public static void ShowWindow() => GetWindow<HubBridgeWindow>("3D Hub Bridge");

        private void OnGUI()
        {
            GUILayout.Label("Universal 3D Hub — Unity Live Bridge", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Статус", HubLiveServer.IsRunning ? "ПОДКЛЮЧЕНО (Live)" : "ОСТАНОВЛЕН");
            EditorGUILayout.LabelField("Порт", $"{HubLiveServer.Host}:{HubLiveServer.Port}");
            EditorGUILayout.LabelField("Команд", HubLiveServer.CommandCount.ToString());
            EditorGUILayout.LabelField("Последняя", HubLiveServer.LastCommand);

            GUILayout.Space(8);
            if (GUILayout.Button(HubLiveServer.IsRunning ? "Остановить Bridge" : "Запустить Bridge"))
            {
                if (HubLiveServer.IsRunning) HubLiveServer.Stop();
                else HubLiveServer.Start();
            }
        }
    }

    internal static class MiniJson
    {
        public static object Deserialize(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            int idx = 0;
            return ParseValue(json, ref idx);
        }

        private static object ParseValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length) return null;
            char c = s[i];
            if (c == '{') return ParseObject(s, ref i);
            if (c == '[') return ParseArray(s, ref i);
            if (c == '"') return ParseString(s, ref i);
            if (c == 't' && s.Substring(i).StartsWith("true")) { i += 4; return true; }
            if (c == 'f' && s.Substring(i).StartsWith("false")) { i += 5; return false; }
            if (c == 'n' && s.Substring(i).StartsWith("null")) { i += 4; return null; }
            return ParseNumber(s, ref i);
        }

        private static Dictionary<string, object> ParseObject(string s, ref int i)
        {
            var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            i++; // '{'
            while (i < s.Length)
            {
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == '}') { i++; break; }
                string key = ParseString(s, ref i);
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ':') i++;
                dict[key] = ParseValue(s, ref i);
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ',') i++;
            }
            return dict;
        }

        private static List<object> ParseArray(string s, ref int i)
        {
            var list = new List<object>();
            i++; // '['
            while (i < s.Length)
            {
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; break; }
                list.Add(ParseValue(s, ref i));
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ',') i++;
            }
            return list;
        }

        private static string ParseString(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++; // '"'
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') break;
                if (c == '\\' && i < s.Length)
                {
                    char n = s[i++];
                    if (n == 'n') sb.Append('\n');
                    else if (n == 'r') sb.Append('\r');
                    else if (n == 't') sb.Append('\t');
                    else sb.Append(n);
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private static object ParseNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && "0123456789+-.eE".IndexOf(s[i]) >= 0) i++;
            var sub = s.Substring(start, i - start);
            if (double.TryParse(sub, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d))
                return d;
            return 0.0;
        }

        private static void SkipWs(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }
    }
}
#endif
