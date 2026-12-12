using System.IO;
using System.Text.Json;
using Universal3DHub.Models;

namespace Universal3DHub.Services.Nodes;

public sealed class UnityAdapter(
    TexturePipelineService texturePipelineService,
    LiveBridgeService liveBridgeService) : IBidirectionalNode
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public NodeType NodeType => NodeType.Unity;

    public async Task<NodeExecutionResult> ExportToWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        context.Log("[Unity] Режим обратного экспорта (Unity -> Workspace FBX)...");
        return await StageAndSyncToUnityAsync(context, mode, isExportDirection: true, ct).ConfigureAwait(false);
    }

    public Task<NodeExecutionResult> ImportFromWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        return StageAndSyncToUnityAsync(context, mode, isExportDirection: false, ct);
    }

    private async Task<NodeExecutionResult> StageAndSyncToUnityAsync(
        JobContext context,
        StepExecutionMode mode,
        bool isExportDirection,
        CancellationToken ct)
    {
        if (!File.Exists(context.Manifest.FbxFilePath))
        {
            if (mode == StepExecutionMode.Manual || isExportDirection)
            {
                return new NodeExecutionResult(
                    Success: true,
                    RequiresManualPause: true,
                    Message: $"Поместите экспортированный из Unity FBX в {context.Manifest.FbxFilePath} и нажмите «Продолжить».");
            }

            var err = $"Не найден FBX для импорта в Unity: {context.Manifest.FbxFilePath}";
            context.ReportCliError(err);
            return new NodeExecutionResult(false, false, err, err);
        }

        // Выбираем Unity HDRP или URP (если стоял UE5/inZOI, автоматически переключаем на UnityUrp)
        var texProfile = context.Settings.TextureProfile == TargetTextureProfile.UnityHdrp
            ? TargetTextureProfile.UnityHdrp
            : TargetTextureProfile.UnityUrp;

        if (context.Settings.AutoConvertTexturesToUe5Pbr)
        {
            var texSummary = texturePipelineService.ProcessForTarget(context, texProfile);
            context.Log($"[Unity/Textures ({texProfile})] _Albedo: {texSummary.ConvertedDiffuseCount}, OpenGL _Normal: {texSummary.ConvertedNormalCount}, _MaskMap: {texSummary.PackedOrmCount}");
        }

        var safeAsset = SanitizeFileToken(context.Manifest.AssetName);
        var unityAssetDir = Path.Combine(context.Settings.UnityProjectsDir, safeAsset);
        var unityTexDir = Path.Combine(unityAssetDir, "Textures");
        Directory.CreateDirectory(unityAssetDir);
        Directory.CreateDirectory(unityTexDir);

        var targetFbx = Path.Combine(unityAssetDir, $"{safeAsset}.fbx");
        File.Copy(context.Manifest.FbxFilePath, targetFbx, overwrite: true);

        if (Directory.Exists(context.Manifest.TexturesDir))
        {
            foreach (var texFile in Directory.GetFiles(context.Manifest.TexturesDir, "*.*", SearchOption.TopDirectoryOnly))
            {
                File.Copy(texFile, Path.Combine(unityTexDir, Path.GetFileName(texFile)), overwrite: true);
            }
        }

        var stagedSpecPath = string.Empty;
        if (!string.IsNullOrWhiteSpace(context.Manifest.MaterialSpecsPath) && File.Exists(context.Manifest.MaterialSpecsPath))
        {
            stagedSpecPath = Path.Combine(unityAssetDir, "materials_spec.json");
            File.Copy(context.Manifest.MaterialSpecsPath, stagedSpecPath, overwrite: true);
        }

        // Пытаемся автоматически установить UnityLiveBridge.cs в Assets/Editor проекта Unity, если путь лежит внутри Assets/
        var unityProjectAssetPath = TryComputeUnityRelativeAssetPath(targetFbx);
        TryInstallUnityEditorBridgeScript(unityAssetDir, context.Settings.ScriptsDirectory, context.Log);

        var packageManifestPath = Path.Combine(unityAssetDir, $"{safeAsset}_unity_manifest.json");
        var packageInfo = new
        {
            context.Manifest.AssetName,
            AssetType = context.Manifest.AssetType.ToString(),
            TargetSkeleton = context.Manifest.TargetSkeleton.ToString(),
            RenderPipeline = texProfile.ToString(),
            FbxFile = targetFbx,
            UnityRelativeAssetPath = unityProjectAssetPath,
            TexturesDir = unityTexDir,
            MaterialSlots = context.Manifest.MaterialSlots,
            MaterialSpecsFile = stagedSpecPath,
            CoordinateSystem = "Y-Up, Left-Handed, 1 unit = 1 meter (scale 0.01 from cm)",
            RigRecommendation = context.Manifest.AssetType == AssetType.StaticProp ? "None" : "Humanoid (Mecanim)"
        };
        await File.WriteAllTextAsync(packageManifestPath, JsonSerializer.Serialize(packageInfo, JsonOptions), ct).ConfigureAwait(false);
        context.Log($"[Unity] Пакет подготовлен в: {unityAssetDir}");

        // Если Unity Editor Live Bridge (127.0.0.1:17349) запущен — настраиваем FBX как Humanoid прямо в редакторе
        var statuses = await liveBridgeService.CheckStatusesAsync(context.Settings, ct).ConfigureAwait(false);
        if (statuses.UnityOnline && !isExportDirection && !string.IsNullOrWhiteSpace(unityProjectAssetPath))
        {
            context.Log("[Unity/LiveBridge] Обнаружен открытый Unity Editor — настройка ModelImporter...");
            var importRes = await liveBridgeService.ExecuteUnityStructuredActionAsync(
                new Dictionary<string, object?>
                {
                    ["action"] = "import_fbx_humanoid",
                    ["path"] = targetFbx,
                    ["assetPath"] = unityProjectAssetPath,
                    ["humanoid"] = context.Manifest.AssetType != AssetType.StaticProp,
                    ["globalScale"] = 0.01
                },
                context.Settings,
                ct).ConfigureAwait(false);

            if (importRes.Ok)
            {
                context.Log($"[Unity/LiveBridge] {importRes.Output}");
            }

            if (!string.IsNullOrWhiteSpace(stagedSpecPath) && File.Exists(stagedSpecPath))
            {
                var relDir = Path.GetDirectoryName(unityProjectAssetPath)?.Replace('\\', '/') ?? "Assets/Imported";
                var matRes = await liveBridgeService.ExecuteUnityStructuredActionAsync(
                    new Dictionary<string, object?>
                    {
                        ["action"] = "apply_materials_spec",
                        ["specPath"] = stagedSpecPath,
                        ["materialsDir"] = $"{relDir}/Materials",
                        ["texturesDir"] = unityTexDir
                    },
                    context.Settings,
                    ct).ConfigureAwait(false);
                if (matRes.Ok)
                {
                    context.Log($"[Unity/LiveBridge] {matRes.Output}");
                }
            }
        }

        if (mode == StepExecutionMode.Manual)
        {
            return new NodeExecutionResult(
                Success: true,
                RequiresManualPause: true,
                Message: $"Ассет Unity подготовлен в {unityAssetDir}. Проверьте Humanoid Rig / URP материал в Unity Editor и нажмите «Продолжить».");
        }

        return new NodeExecutionResult(true, false, $"Пакет Unity ({texProfile}) подготовлен: {unityAssetDir}");
    }

    private static string? TryComputeUnityRelativeAssetPath(string fullPath)
    {
        var normalized = fullPath.Replace('\\', '/');
        var idx = normalized.IndexOf("/Assets/", StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return null;
        return normalized[(idx + 1)..]; // "Assets/..."
    }

    private static void TryInstallUnityEditorBridgeScript(string unityAssetDir, string scriptsDir, Action<string> log)
    {
        try
        {
            var srcBridge = Path.Combine(scriptsDir, "UnityLiveBridge.cs");
            if (!File.Exists(srcBridge)) return;

            var dir = new DirectoryInfo(unityAssetDir);
            while (dir is not null)
            {
                if (dir.Name.Equals("Assets", StringComparison.OrdinalIgnoreCase))
                {
                    var editorDir = Path.Combine(dir.FullName, "Editor");
                    Directory.CreateDirectory(editorDir);
                    var dest = Path.Combine(editorDir, "UnityLiveBridge.cs");
                    if (!File.Exists(dest))
                    {
                        File.Copy(srcBridge, dest, overwrite: false);
                        log($"[Unity] Установлен скрипт моста: {dest}");
                    }
                    break;
                }
                dir = dir.Parent;
            }
        }
        catch
        {
            // Игнорируем, если нет доступа к родительской Assets/Editor
        }
    }

    private static string SanitizeFileToken(string raw)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(raw.Trim().Select(ch => invalid.Contains(ch) || ch == ' ' ? '_' : ch).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "Unity_Asset" : cleaned;
    }
}
