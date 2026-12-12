using System.IO;
using System.Text.Json;
using Universal3DHub.Models;

namespace Universal3DHub.Services.Nodes;

public sealed class UnrealAdapter(
    TexturePipelineService texturePipelineService,
    LiveBridgeService liveBridgeService) : IBidirectionalNode
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public NodeType NodeType => NodeType.Unreal;

    public async Task<NodeExecutionResult> ExportToWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        context.Log("[UnrealEngine5] Режим обратного экспорта (UE5 -> Workspace FBX)...");
        return await StageAndSyncToUnrealAsync(context, mode, isExportDirection: true, ct).ConfigureAwait(false);
    }

    public Task<NodeExecutionResult> ImportFromWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        return StageAndSyncToUnrealAsync(context, mode, isExportDirection: false, ct);
    }

    private async Task<NodeExecutionResult> StageAndSyncToUnrealAsync(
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
                    Message: $"Поместите экспортированный из UE5 FBX в {context.Manifest.FbxFilePath} и нажмите «Продолжить».");
            }

            var err = $"Не найден FBX для импорта в Unreal Engine 5: {context.Manifest.FbxFilePath}";
            context.ReportCliError(err);
            return new NodeExecutionResult(false, false, err, err);
        }

        if (context.Settings.AutoConvertTexturesToUe5Pbr)
        {
            var texSummary = texturePipelineService.ProcessForTarget(context, TargetTextureProfile.Ue5Inzoi);
            context.Log($"[UnrealEngine5/Textures] _D: {texSummary.ConvertedDiffuseCount}, DirectX _N: {texSummary.ConvertedNormalCount}, _ORM: {texSummary.PackedOrmCount}, _M: {texSummary.ConvertedMaskCount}");
        }

        var safeAsset = SanitizeFileToken(context.Manifest.AssetName);
        var ueStagingDir = Path.Combine(context.Settings.UnrealProjectsDir, safeAsset);
        var ueTexDir = Path.Combine(ueStagingDir, "Textures");
        Directory.CreateDirectory(ueStagingDir);
        Directory.CreateDirectory(ueTexDir);

        var prefix = context.Manifest.AssetType switch
        {
            AssetType.StaticProp => "SM_",
            AssetType.Animation => "A_",
            _ => "SK_"
        };
        var targetFbx = Path.Combine(ueStagingDir, $"{prefix}{safeAsset}.fbx");
        File.Copy(context.Manifest.FbxFilePath, targetFbx, overwrite: true);

        if (Directory.Exists(context.Manifest.TexturesDir))
        {
            foreach (var texFile in Directory.GetFiles(context.Manifest.TexturesDir, "*.*", SearchOption.TopDirectoryOnly))
            {
                File.Copy(texFile, Path.Combine(ueTexDir, Path.GetFileName(texFile)), overwrite: true);
            }
        }

        var stagedSpecPath = string.Empty;
        if (!string.IsNullOrWhiteSpace(context.Manifest.MaterialSpecsPath) && File.Exists(context.Manifest.MaterialSpecsPath))
        {
            stagedSpecPath = Path.Combine(ueStagingDir, "materials_spec.json");
            File.Copy(context.Manifest.MaterialSpecsPath, stagedSpecPath, overwrite: true);
        }

        var packageManifestPath = Path.Combine(ueStagingDir, $"{safeAsset}_ue5_manifest.json");
        var packageInfo = new
        {
            context.Manifest.AssetName,
            AssetType = context.Manifest.AssetType.ToString(),
            TargetSkeleton = context.Manifest.TargetSkeleton.ToString(),
            FbxFile = targetFbx,
            TexturesDir = ueTexDir,
            MaterialSlots = context.Manifest.MaterialSlots,
            MaterialSpecsFile = stagedSpecPath,
            CoordinateSystem = "Z-Up, Forward -Y, 1 unit = 1 cm",
            ImportSettings = new
            {
                ImportMorphTargets = context.Settings.ExportMorphs,
                ImportNormals = "Import Normals and Tangents",
                MaxBoneInfluences = context.Settings.MaxBoneInfluencesPerVertex
            }
        };
        await File.WriteAllTextAsync(packageManifestPath, JsonSerializer.Serialize(packageInfo, JsonOptions), ct).ConfigureAwait(false);
        context.Log($"[UnrealEngine5] Пакет подготовлен в: {ueStagingDir}");

        // Если запущен UE5 Live Bridge (127.0.0.1:17348), автоматически импортируем FBX и текстуры прямо в открытый редактор
        var statuses = await liveBridgeService.CheckStatusesAsync(context.Settings, ct).ConfigureAwait(false);
        if (statuses.UnrealOnline && !isExportDirection)
        {
            context.Log("[UnrealEngine5/LiveBridge] Обнаружен открытый редактор UE5 — запуск авто-импорта...");
            var importRes = await liveBridgeService.ExecuteUnrealStructuredActionAsync(
                new Dictionary<string, object?>
                {
                    ["action"] = "import_fbx",
                    ["path"] = targetFbx,
                    ["destinationPath"] = $"/Game/Imported/{safeAsset}",
                    ["destinationName"] = $"{prefix}{safeAsset}",
                    ["skeletal"] = context.Manifest.AssetType != AssetType.StaticProp,
                    ["importMorphs"] = context.Settings.ExportMorphs,
                    ["importAnim"] = context.Manifest.AssetType == AssetType.Animation
                },
                context.Settings,
                ct).ConfigureAwait(false);

            if (importRes.Ok)
            {
                context.Log($"[UnrealEngine5/LiveBridge] {importRes.Output}");
            }

            if (Directory.GetFiles(ueTexDir, "*.png").Length > 0)
            {
                var texRes = await liveBridgeService.ExecuteUnrealStructuredActionAsync(
                    new Dictionary<string, object?>
                    {
                        ["action"] = "import_textures_ue5",
                        ["texturesDir"] = ueTexDir,
                        ["destinationPath"] = $"/Game/Imported/{safeAsset}/Textures"
                    },
                    context.Settings,
                    ct).ConfigureAwait(false);
                if (texRes.Ok)
                {
                    context.Log($"[UnrealEngine5/LiveBridge] {texRes.Output}");
                }
            }

            if (!string.IsNullOrWhiteSpace(stagedSpecPath) && File.Exists(stagedSpecPath))
            {
                var matRes = await liveBridgeService.ExecuteUnrealStructuredActionAsync(
                    new Dictionary<string, object?>
                    {
                        ["action"] = "apply_materials_spec",
                        ["specPath"] = stagedSpecPath,
                        ["destinationPath"] = $"/Game/Imported/{safeAsset}/Materials",
                        ["texturesDestination"] = $"/Game/Imported/{safeAsset}/Textures"
                    },
                    context.Settings,
                    ct).ConfigureAwait(false);
                if (matRes.Ok)
                {
                    context.Log($"[UnrealEngine5/LiveBridge] {matRes.Output}");
                }
            }
        }

        if (mode == StepExecutionMode.Manual)
        {
            return new NodeExecutionResult(
                Success: true,
                RequiresManualPause: true,
                Message: $"Ассет UE5 подготовлен в {ueStagingDir}. Проверьте в Unreal Editor (или запустите ue5_live_bridge.py) и нажмите «Продолжить».");
        }

        return new NodeExecutionResult(true, false, $"Пакет Unreal Engine 5 подготовлен: {ueStagingDir}");
    }

    private static string SanitizeFileToken(string raw)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(raw.Trim().Select(ch => invalid.Contains(ch) || ch == ' ' ? '_' : ch).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "UE5_Asset" : cleaned;
    }
}
