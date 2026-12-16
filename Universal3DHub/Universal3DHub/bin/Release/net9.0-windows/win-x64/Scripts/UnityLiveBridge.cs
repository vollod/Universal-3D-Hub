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

            return BuildResponse(false, "", $"Неизвестное действие Unity: {action}");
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
