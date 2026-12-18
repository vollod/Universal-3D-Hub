using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;

namespace Universal3DHub.Services.Nodes;

public sealed record ModKitPrepareOptions(
    bool ConvertTextures = true,
    bool RunBlenderHeadlessPass = true,
    bool RequireUcxCollisionForStaticProp = true,
    bool RequireUv1 = true,
    bool FailOnErrors = false,
    IReadOnlyList<string>? KnownSceneObjects = null,
    bool? KnownHasUv1 = null,
    bool? KnownWeightsNormalized = null,
    int? KnownMaxBoneInfluences = null,
    double[]? KnownRootPosition = null,
    double? KnownHeightCm = null,
    double? KnownUpperArmDownDeg = null,
    double? KnownElbowForwardBendDeg = null,
    double? KnownThighOutwardSplayDeg = null,
    double? KnownHeelOffsetCm = null,
    double? KnownMinZCm = null,
    bool GenerateModDescriptor = true,
    string ModVersion = "1.0.0",
    bool RequireZoiHeightAndPoseCheck = false);

public sealed record ModKitQaIssue(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("severity")] string Severity,
    [property: JsonPropertyName("category")] string Category,
    [property: JsonPropertyName("detail")] string Detail);

public sealed record ModKitZoiPostureMetrics(
    [property: JsonPropertyName("heightCm")] double? HeightCm,
    [property: JsonPropertyName("expectedMinHeightCm")] double ExpectedMinHeightCm,
    [property: JsonPropertyName("expectedMaxHeightCm")] double ExpectedMaxHeightCm,
    [property: JsonPropertyName("heightWithinRange")] bool? HeightWithinRange,
    [property: JsonPropertyName("upperArmDownDeg")] double? UpperArmDownDeg,
    [property: JsonPropertyName("elbowForwardBendDeg")] double? ElbowForwardBendDeg,
    [property: JsonPropertyName("thighOutwardSplayDeg")] double? ThighOutwardSplayDeg,
    [property: JsonPropertyName("aPoseWithinTolerance")] bool? APoseWithinTolerance,
    [property: JsonPropertyName("aPoseDeviationsDeg")] IReadOnlyDictionary<string, double> APoseDeviations,
    [property: JsonPropertyName("heelOffsetCm")] double HeelOffsetCm,
    [property: JsonPropertyName("minZCm")] double? MinZCm,
    [property: JsonPropertyName("groundedAtZero")] bool? GroundedAtZero,
    [property: JsonPropertyName("postureVerified")] bool PostureVerified);

public sealed record ModKitCoordinateDescriptor(
    [property: JsonPropertyName("upAxis")] string UpAxis,
    [property: JsonPropertyName("forwardAxis")] string ForwardAxis,
    [property: JsonPropertyName("unitScaleCm")] double UnitScaleCm,
    [property: JsonPropertyName("normalFormat")] string NormalFormat);

public sealed record ModKitTextureMapEntry(
    [property: JsonPropertyName("materialSlot")] string MaterialSlot,
    [property: JsonPropertyName("diffuse")] string? Diffuse,
    [property: JsonPropertyName("normal")] string? Normal,
    [property: JsonPropertyName("orm")] string? Orm,
    [property: JsonPropertyName("mask")] string? Mask);

public sealed record ModKitModDescriptor(
    [property: JsonPropertyName("schemaVersion")] string SchemaVersion,
    [property: JsonPropertyName("modId")] string ModId,
    [property: JsonPropertyName("displayName")] string DisplayName,
    [property: JsonPropertyName("cleanAssetName")] string CleanAssetName,
    [property: JsonPropertyName("assetType")] string AssetType,
    [property: JsonPropertyName("targetSkeleton")] string TargetSkeleton,
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("createdUtc")] string CreatedUtc,
    [property: JsonPropertyName("entryFbx")] string EntryFbx,
    [property: JsonPropertyName("texturesDir")] string TexturesDir,
    [property: JsonPropertyName("qaReportFile")] string QaReportFile,
    [property: JsonPropertyName("coordinateSystem")] ModKitCoordinateDescriptor CoordinateSystem,
    [property: JsonPropertyName("zoiSpec")] ModKitZoiPostureMetrics ZoiSpec,
    [property: JsonPropertyName("materialSlots")] IReadOnlyList<string> MaterialSlots,
    [property: JsonPropertyName("textureMaps")] IReadOnlyList<ModKitTextureMapEntry> TextureMaps,
    [property: JsonPropertyName("ucxCollisionMeshes")] IReadOnlyList<string> UcxCollisionMeshes,
    [property: JsonPropertyName("qaPassed")] bool QaPassed,
    [property: JsonPropertyName("tags")] IReadOnlyList<string> Tags);

public sealed record ModKitUnpackProvenance(
    [property: JsonPropertyName("sourceStation")] string SourceStation,
    [property: JsonPropertyName("targetStation")] string TargetStation,
    [property: JsonPropertyName("normalConvention")] string NormalConvention,
    [property: JsonPropertyName("upAxis")] string UpAxis,
    [property: JsonPropertyName("forwardAxis")] string ForwardAxis,
    [property: JsonPropertyName("unitScaleCm")] double UnitScaleCm,
    [property: JsonPropertyName("inverseScaleToDaz")] double InverseScaleToDaz,
    [property: JsonPropertyName("unpackedAtUtc")] string UnpackedAtUtc);

public sealed record ModKitUnpackResult(
    bool Ok,
    string Summary,
    string Error,
    string SourcePackageDir,
    string SourceFbxPath,
    string WorkingFbxPath,
    string UnpackedTexturesDir,
    string MaterialsSpecPath,
    string? DescriptorPath,
    IReadOnlyList<string> ConvertedTextures,
    ModKitZoiPostureMetrics? ZoiMetrics = null,
    ModKitUnpackProvenance? Provenance = null);

public sealed record ModKitQaChecks(
    [property: JsonPropertyName("skeletonTarget")] string SkeletonTarget,
    [property: JsonPropertyName("hasRootBone")] bool HasRootBone,
    [property: JsonPropertyName("rootAtOrigin")] bool RootAtOrigin,
    [property: JsonPropertyName("maxBoneInfluences")] int MaxBoneInfluences,
    [property: JsonPropertyName("weightsNormalized")] bool WeightsNormalized,
    [property: JsonPropertyName("unmappedBoneCount")] int UnmappedBoneCount,
    [property: JsonPropertyName("hasUv1")] bool HasUv1,
    [property: JsonPropertyName("hasUcxCollision")] bool HasUcxCollision,
    [property: JsonPropertyName("ucxMeshNames")] IReadOnlyList<string> UcxMeshNames,
    [property: JsonPropertyName("hasDiffuseD")] bool HasDiffuseD,
    [property: JsonPropertyName("hasDirectXNormalN")] bool HasDirectXNormalN,
    [property: JsonPropertyName("hasOrm")] bool HasOrm,
    [property: JsonPropertyName("hasMaskM")] bool HasMaskM,
    [property: JsonPropertyName("normalFormat")] string NormalFormat,
    [property: JsonPropertyName("directXNormalsVerified")] bool DirectXNormalsVerified,
    [property: JsonPropertyName("convertedDiffuseCount")] int ConvertedDiffuseCount,
    [property: JsonPropertyName("convertedNormalCount")] int ConvertedNormalCount,
    [property: JsonPropertyName("packedOrmCount")] int PackedOrmCount,
    [property: JsonPropertyName("nonPowerOfTwoTextures")] IReadOnlyList<string> NonPowerOfTwoTextures,
    [property: JsonPropertyName("materialSlotCount")] int MaterialSlotCount,
    [property: JsonPropertyName("invalidMaterialSlots")] IReadOnlyList<string> InvalidMaterialSlots,
    [property: JsonPropertyName("usedBlenderHeadless")] bool UsedBlenderHeadless,
    [property: JsonPropertyName("zoiPosture")] ModKitZoiPostureMetrics? ZoiPosture = null);

public sealed record ModKitQaReport(
    [property: JsonPropertyName("assetName")] string AssetName,
    [property: JsonPropertyName("cleanAssetName")] string CleanAssetName,
    [property: JsonPropertyName("assetType")] string AssetType,
    [property: JsonPropertyName("generatedUtc")] string GeneratedUtc,
    [property: JsonPropertyName("packageDir")] string PackageDir,
    [property: JsonPropertyName("stagedFbxPath")] string StagedFbxPath,
    [property: JsonPropertyName("texturesDir")] string TexturesDir,
    [property: JsonPropertyName("reportPath")] string ReportPath,
    [property: JsonPropertyName("passed")] bool Passed,
    [property: JsonPropertyName("errorCount")] int ErrorCount,
    [property: JsonPropertyName("warningCount")] int WarningCount,
    [property: JsonPropertyName("checks")] ModKitQaChecks Checks,
    [property: JsonPropertyName("copiedTextures")] IReadOnlyList<string> CopiedTextures,
    [property: JsonPropertyName("issues")] IReadOnlyList<ModKitQaIssue> Issues,
    [property: JsonPropertyName("summary")] string Summary,
    [property: JsonPropertyName("modDescriptorPath")] string? ModDescriptorPath = null);

public sealed record ModKitPackageResult(
    bool Ok,
    string Summary,
    string Error,
    string PackageDir,
    string StagedFbxPath,
    string TexturesDir,
    string ReportPath,
    ModKitQaReport? Report,
    string? ReportJson = null,
    string? ModDescriptorPath = null,
    ModKitModDescriptor? Descriptor = null);

public sealed partial class ModKitAdapter : IBidirectionalNode
{
    public const double ZoiHeightMinCm = 165.0;
    public const double ZoiHeightMaxCm = 175.0;
    public const double ZoiRefUpperArmDownDeg = -49.97;
    public const double ZoiRefElbowBendDeg = 35.92;
    public const double ZoiRefThighSplayDeg = 2.50;
    public const double ZoiUpperArmToleranceDeg = 6.0;
    public const double ZoiElbowToleranceDeg = 8.0;
    public const double ZoiThighToleranceDeg = 4.0;
    public const double InverseScaleToDaz = 1.0593;

    private static readonly JsonSerializerOptions ReportJsonOptions = new()
    {
        WriteIndented = true
    };

    private static readonly HashSet<int> AllowedPotSizes = [512, 1024, 2048, 4096];

    public NodeType NodeType => NodeType.ModKit;

    public async Task<NodeExecutionResult> ExportToWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var projectAssetDir = Path.Combine(context.Settings.ModKitProjectsDir, SanitizeName(context.Manifest.AssetName));

        if (mode == StepExecutionMode.Manual)
        {
            Directory.CreateDirectory(projectAssetDir);
            Process.Start(new ProcessStartInfo("explorer.exe", ProcessRunnerService.QuoteArgument(projectAssetDir))
            {
                UseShellExecute = true
            });

            context.Log($"[ModKit/Manual] Открыта папка ModKit ({projectAssetDir}). Поместите FBX в {context.Manifest.FbxFilePath} и нажмите «Продолжить».");
            return new NodeExecutionResult(
                true,
                RequiresManualPause: true,
                Message: "Ожидание экспорта ассета из inZOI ModKit в буфер.");
        }

        var unpackResult = await UnpackModKitAssetAsync(
            context,
            sourcePackageDirOverride: projectAssetDir,
            convertTexturesToOpenGl: true,
            runBlenderHeadlessPass: false,
            liveBridgeService: null,
            ct: ct).ConfigureAwait(false);

        if (!unpackResult.Ok)
        {
            context.ReportCliError(unpackResult.Error);
            return new NodeExecutionResult(false, false, unpackResult.Error, unpackResult.Error);
        }

        context.Log($"[ModKit/Auto] {unpackResult.Summary}");
        return new NodeExecutionResult(true, false, unpackResult.Summary);
    }

    public async Task<NodeExecutionResult> ImportFromWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        var packageResult = await PrepareModKitPackageAsync(
            context,
            new ModKitPrepareOptions(
                ConvertTextures: context.Settings.AutoConvertTexturesToUe5Pbr && context.Manifest.Direction != TransferDirection.ToDaz,
                RunBlenderHeadlessPass: false,
                RequireUcxCollisionForStaticProp: true,
                RequireUv1: true,
                FailOnErrors: false),
            liveBridgeService: null,
            ct: ct).ConfigureAwait(false);

        if (!packageResult.Ok)
        {
            context.ReportCliError(packageResult.Error);
            return new NodeExecutionResult(false, false, packageResult.Error, packageResult.Error);
        }

        if (mode == StepExecutionMode.Manual)
        {
            Process.Start(new ProcessStartInfo("explorer.exe", ProcessRunnerService.QuoteArgument(packageResult.PackageDir))
            {
                UseShellExecute = true
            });

            return new NodeExecutionResult(
                true,
                RequiresManualPause: true,
                Message: $"Файлы размещены в {packageResult.PackageDir}. Импортируйте в inZOI ModKit и нажмите «Продолжить».");
        }

        return new NodeExecutionResult(true, false, $"Успешно подготовлено для inZOI ModKit: {packageResult.StagedFbxPath} (QA: {Path.GetFileName(packageResult.ReportPath)})");
    }

    /// <summary>
    /// Полный конвейер подготовки и QA-аудита пакета под inZOI ModKit (prepare_modkit_package):
    /// проверка/подготовка костей InzoiBase, ограничение весов <= 4 + Normalize All,
    /// проверка root в (0,0,0), роста Zoi (165-175 см), углов A-позы и смещения каблука,
    /// UV1 (Lightmap), UCX_ коллизий для StaticProp, конвертация и аудит PBR-текстур (_D, DirectX _N, _ORM, _M)
    /// и запись modkit_qa_report.json + mod_descriptor.json.
    /// </summary>
    public async Task<ModKitPackageResult> PrepareModKitPackageAsync(
        JobContext context,
        ModKitPrepareOptions? options = null,
        LiveBridgeService? liveBridgeService = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ct.ThrowIfCancellationRequested();
        options ??= new ModKitPrepareOptions();

        var fbxPath = context.Manifest.FbxFilePath;
        if (string.IsNullOrWhiteSpace(fbxPath) || !File.Exists(fbxPath))
        {
            var err = $"Итоговый FBX не найден для подготовки пакета ModKit: {fbxPath}";
            return new ModKitPackageResult(false, string.Empty, err, string.Empty, string.Empty, string.Empty, string.Empty, null);
        }

        var assetFolder = SanitizeName(context.Manifest.AssetName);
        var targetProjectDir = Path.Combine(context.Settings.ModKitProjectsDir, assetFolder);
        var targetTexturesDir = Path.Combine(targetProjectDir, "Textures");
        Directory.CreateDirectory(targetProjectDir);
        Directory.CreateDirectory(targetTexturesDir);

        var destFbx = Path.Combine(targetProjectDir, $"{assetFolder}.fbx");
        var reportPath = Path.Combine(targetProjectDir, "modkit_qa_report.json");
        var descriptorPath = Path.Combine(targetProjectDir, "mod_descriptor.json");

        var issues = new List<ModKitQaIssue>();
        void AddIssue(string code, string severity, string category, string detail)
        {
            issues.Add(new ModKitQaIssue(code, severity, category, detail));
            context.Log($"[ModKit QA/{severity.ToUpperInvariant()}] ({code}) {detail}");
        }

        // 1. Опциональный Blender headless проход: очистка суффиксов костей, <= 4 веса + Normalize All, UV1, экспорт ModKit FBX
        var usedBlenderHeadless = false;
        var weightsNormalized = options.KnownWeightsNormalized ?? true;
        var maxBoneLimit = Math.Clamp(
            options.KnownMaxBoneInfluences ?? context.Settings.MaxBoneInfluencesPerVertex,
            1,
            32);

        if (options.RunBlenderHeadlessPass
            && liveBridgeService is not null
            && LiveBridgeService.IsBlenderHeadlessAvailable(context.Settings))
        {
            var headlessCtx = new BlenderHeadlessContext(SeedFbxPath: fbxPath);

            var cleanSuffixRes = await liveBridgeService.ExecuteBlenderStructuredActionAsync(
                new Dictionary<string, object?> { ["action"] = "cleanup_bone_suffixes" },
                context.Settings,
                ct,
                timeoutMs: 45000,
                headlessContext: headlessCtx).ConfigureAwait(false);
            if (cleanSuffixRes.Ok)
            {
                usedBlenderHeadless = true;
                context.Log($"[ModKit/Blender] {cleanSuffixRes.Output}");
            }

            var targetLimit = Math.Clamp(context.Settings.MaxBoneInfluencesPerVertex, 1, 4);
            var weightRes = await liveBridgeService.ExecuteBlenderStructuredActionAsync(
                new Dictionary<string, object?>
                {
                    ["action"] = "limit_weights_and_normalize",
                    ["limit"] = targetLimit
                },
                context.Settings,
                ct,
                timeoutMs: 60000,
                headlessContext: headlessCtx).ConfigureAwait(false);
            if (weightRes.Ok)
            {
                usedBlenderHeadless = true;
                weightsNormalized = true;
                maxBoneLimit = targetLimit;
                context.Log($"[ModKit/Blender] {weightRes.Output}");
            }
            else
            {
                AddIssue("blender_weight_normalize_failed", "warning", "skinning", weightRes.Error);
            }

            if (options.RequireUv1 || context.Manifest.AssetType == AssetType.StaticProp)
            {
                var uv1Res = await liveBridgeService.ExecuteBlenderStructuredActionAsync(
                    new Dictionary<string, object?> { ["action"] = "ensure_uv1_lightmap" },
                    context.Settings,
                    ct,
                    timeoutMs: 60000,
                    headlessContext: headlessCtx).ConfigureAwait(false);
                if (uv1Res.Ok)
                {
                    usedBlenderHeadless = true;
                    context.Log($"[ModKit/Blender] {uv1Res.Output}");
                }
            }

            var exportRes = await liveBridgeService.ExecuteBlenderStructuredActionAsync(
                new Dictionary<string, object?>
                {
                    ["action"] = "export_modkit_fbx",
                    ["path"] = destFbx,
                    ["bakeAnim"] = context.Manifest.AssetType == AssetType.Animation
                },
                context.Settings,
                ct,
                timeoutMs: 120000,
                headlessContext: headlessCtx).ConfigureAwait(false);
            if (exportRes.Ok && File.Exists(destFbx))
            {
                usedBlenderHeadless = true;
                context.Log($"[ModKit/Blender] Экспортирован чистый ModKit FBX: {destFbx}");
            }
            else
            {
                File.Copy(fbxPath, destFbx, overwrite: true);
            }
        }
        else
        {
            File.Copy(fbxPath, destFbx, overwrite: true);
        }

        // 2. Конвертация и аудит текстур (_D, DirectX _N, _ORM, _M)
        var convertedDiffuseCount = 0;
        var convertedNormalCount = 0;
        var packedOrmCount = 0;

        if (options.ConvertTextures && context.Manifest.Direction != TransferDirection.ToDaz)
        {
            try
            {
                var texturePipeline = new TexturePipelineService();
                var texSummary = texturePipeline.ProcessForModKit(context);
                convertedDiffuseCount = texSummary.ConvertedDiffuseCount;
                convertedNormalCount = texSummary.ConvertedNormalCount;
                packedOrmCount = texSummary.PackedOrmCount;
                context.Log($"[TexturePipeline] Итог: D={texSummary.ConvertedDiffuseCount}, N={texSummary.ConvertedNormalCount}, ORM={texSummary.PackedOrmCount}, M={texSummary.ConvertedMaskCount}.");
            }
            catch (Exception ex)
            {
                AddIssue("texture_pipeline_error", "warning", "textures", $"Ошибка конвертации текстур: {ex.Message}");
            }
        }

        var copiedTextures = new List<string>();
        if (!string.IsNullOrWhiteSpace(context.Manifest.TexturesDir) && Directory.Exists(context.Manifest.TexturesDir))
        {
            foreach (var texFile in Directory.GetFiles(context.Manifest.TexturesDir, "*.*", SearchOption.TopDirectoryOnly))
            {
                var ext = Path.GetExtension(texFile).ToLowerInvariant();
                if (ext is not (".png" or ".tga")) continue;
                var fileName = Path.GetFileName(texFile);
                var destTex = Path.Combine(targetTexturesDir, fileName);
                File.Copy(texFile, destTex, overwrite: true);
                copiedTextures.Add(fileName);
            }
        }

        var stagedTexturePaths = Directory.GetFiles(targetTexturesDir, "*.*", SearchOption.TopDirectoryOnly)
            .Where(f => Path.GetExtension(f).Equals(".png", StringComparison.OrdinalIgnoreCase)
                || Path.GetExtension(f).Equals(".tga", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var hasDiffuseD = stagedTexturePaths.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_D", StringComparison.OrdinalIgnoreCase));
        var hasNormalN = stagedTexturePaths.Any(t =>
        {
            var stem = Path.GetFileNameWithoutExtension(t);
            return stem.EndsWith("_N", StringComparison.OrdinalIgnoreCase)
                || stem.EndsWith("_N_DX", StringComparison.OrdinalIgnoreCase);
        });
        var hasOrm = stagedTexturePaths.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_ORM", StringComparison.OrdinalIgnoreCase));
        var hasMaskM = stagedTexturePaths.Any(t =>
        {
            var stem = Path.GetFileNameWithoutExtension(t);
            return stem.EndsWith("_M", StringComparison.OrdinalIgnoreCase)
                || stem.EndsWith("_O", StringComparison.OrdinalIgnoreCase);
        });

        var hasUnconvertedOpenGlNormal = stagedTexturePaths.Any(t =>
        {
            var stem = Path.GetFileNameWithoutExtension(t).ToLowerInvariant();
            var looksLikeNormal = stem.Contains("normal") || stem.EndsWith("_nrm") || stem.EndsWith("_norm");
            var alreadyDirectX = stem.EndsWith("_n") || stem.Contains("directx") || stem.EndsWith("_dx") || stem.Contains("_n_dx");
            return looksLikeNormal && !alreadyDirectX;
        });

        var directXNormalsVerified = hasNormalN && (convertedNormalCount > 0 || !hasUnconvertedOpenGlNormal);
        var normalFormat = directXNormalsVerified ? "DirectX" : (hasUnconvertedOpenGlNormal ? "OpenGL (не инвертирован Y)" : "Missing");

        var nonPotTextures = new List<string>();
        foreach (var texPath in stagedTexturePaths)
        {
            if (TryReadTextureDimensions(texPath, out var w, out var h))
            {
                if (!AllowedPotSizes.Contains(w) || !AllowedPotSizes.Contains(h))
                {
                    nonPotTextures.Add($"{Path.GetFileName(texPath)}({w}x{h})");
                }
            }
        }

        if (stagedTexturePaths.Count == 0)
        {
            AddIssue("missing_textures", "warning", "textures", "Папка текстур пуста или не содержит .png/.tga файлов.");
        }
        else
        {
            if (!hasDiffuseD)
                AddIssue("missing_diffuse_d", "warning", "textures", "Отсутствует BaseColor карта с суффиксом _D.");
            if (!hasNormalN)
                AddIssue(
                    hasUnconvertedOpenGlNormal ? "normal_not_directx" : "missing_directx_normal_n",
                    hasUnconvertedOpenGlNormal ? "error" : "warning",
                    "textures",
                    hasUnconvertedOpenGlNormal
                        ? "Обнаружена карта нормалей без конвертации в DirectX _N (требуется Y-invert зелёного канала)."
                        : "Отсутствует DirectX Normal Map с суффиксом _N.");
            if (!hasOrm)
                AddIssue("missing_orm", "warning", "textures", "Отсутствует упакованная карта _ORM (R=AO, G=Roughness, B=Metallic).");
            if (nonPotTextures.Count > 0)
                AddIssue("non_pot_textures", "warning", "textures", $"Текстуры не соответствуют степени двойки 512..4096: {string.Join(", ", nonPotTextures)}");
        }

        // 3. Проверка скелета InzoiBase, root в (0,0,0), <=4 веса, UV1 и коллизий UCX_
        var fbxInspection = InspectFbxContent(destFbx);
        var sceneObjects = new HashSet<string>(fbxInspection.ObjectAndBoneTokens, StringComparer.OrdinalIgnoreCase);
        if (options.KnownSceneObjects is not null)
        {
            foreach (var obj in options.KnownSceneObjects.Where(s => !string.IsNullOrWhiteSpace(s)))
            {
                sceneObjects.Add(obj.Trim());
            }
        }

        var isSkeletal = context.Manifest.AssetType is AssetType.Character or AssetType.Clothing or AssetType.Hair or AssetType.Animation;
        if (isSkeletal && context.Manifest.TargetSkeleton != SkeletonType.InzoiBase)
        {
            AddIssue("invalid_target_skeleton", "warning", "skeleton", $"Для inZOI ModKit ожидается TargetSkeleton=InzoiBase (текущее значение: {context.Manifest.TargetSkeleton}).");
        }

        if (maxBoneLimit > 4)
        {
            AddIssue("bone_influences_exceed_4", "error", "skinning", $"Превышен лимит весов вершин UE5/ModKit: {maxBoneLimit} > 4 (необходимо <= 4 + Normalize All).");
        }
        if (!weightsNormalized)
        {
            AddIssue("weights_not_normalized", "warning", "skinning", "Веса вершин не подтверждены как нормализованные (Normalize All).");
        }

        if (context.Manifest.UnmappedBones.Count > 0)
        {
            AddIssue("unmapped_bones", "error", "skeleton", $"Немаппированные кости ({context.Manifest.UnmappedBones.Count}): {string.Join(", ", context.Manifest.UnmappedBones.Take(15))}");
        }

        var hasRootBone = fbxInspection.HasRootBone || sceneObjects.Contains("root");
        if (isSkeletal && !hasRootBone && fbxInspection.LooksInspectable)
        {
            AddIssue("missing_root_bone", "error", "skeleton", "В скелете FBX не найдена корневая кость 'root' для InzoiBase.");
        }

        if (fbxInspection.HasArmatureWrapper)
        {
            AddIssue("armature_wrapper_detected", "warning", "skeleton", "Обнаружен узел 'Armature' — при экспорте из Blender должен использоваться armature_nodetype='NULL'.");
        }

        var rootAtOrigin = EvaluateRootAtOrigin(options.KnownRootPosition, fbxInspection.RootTranslation);
        if (!rootAtOrigin)
        {
            AddIssue("root_not_at_origin", "error", "skeleton", "Корневая кость/объект 'root' не находится в координатах (0, 0, 0).");
        }

        var hasUv1 = options.KnownHasUv1 ?? (fbxInspection.HasUv1 || usedBlenderHeadless);
        if (options.RequireUv1 && context.Manifest.AssetType == AssetType.StaticProp && !hasUv1)
        {
            AddIssue("missing_uv1_lightmap", "error", "geometry", "Для StaticProp в inZOI ModKit/UE5 обязателен канал UV1 (Lightmap UV).");
        }

        var ucxMeshes = sceneObjects
            .Where(name => name.StartsWith("UCX_", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToList();
        var hasUcxCollision = ucxMeshes.Count > 0;
        if (options.RequireUcxCollisionForStaticProp
            && context.Manifest.AssetType == AssetType.StaticProp
            && !hasUcxCollision)
        {
            AddIssue("missing_ucx_collision", "error", "collision", "Для StaticProp отсутствует меш коллизии с префиксом UCX_<MeshName>.");
        }
        foreach (var ucx in ucxMeshes)
        {
            if (!ValidUcxRegex().IsMatch(ucx))
            {
                AddIssue("invalid_ucx_name", "warning", "collision", $"Некорректное имя меша коллизии '{ucx}' (ожидается латиница/цифры/_ в формате UCX_<MeshName>).");
            }
        }

        // 3b. Сверка роста Zoi (165-175 см), углов A-позы и смещения каблука (heelOffsetCm)
        var workerMetrics = TryLoadZoiPostureMetrics(context.JobDirectory, Path.GetDirectoryName(fbxPath), targetProjectDir);
        var zoiPosture = EvaluateZoiPostureAndHeel(context.Manifest.AssetType, options, workerMetrics, AddIssue);

        // 4. Слоты материалов
        var materialSlots = context.Manifest.MaterialSlots ?? [];
        var invalidSlots = materialSlots.Where(s => !ValidMaterialSlotRegex().IsMatch(s)).ToList();
        if (invalidSlots.Count > 0)
        {
            AddIssue("invalid_material_slots", "error", "materials", $"Некорректные слоты материалов (пробелы/не-латиница): {string.Join(", ", invalidSlots)}");
        }
        if (materialSlots.Count > 5)
        {
            AddIssue("too_many_material_slots", "warning", "materials", $"Рекомендуется не более 5 слотов материалов на ассет (сейчас {materialSlots.Count}).");
        }

        var errorCount = issues.Count(i => i.Severity.Equals("error", StringComparison.OrdinalIgnoreCase));
        var warningCount = issues.Count(i => i.Severity.Equals("warning", StringComparison.OrdinalIgnoreCase));
        var passed = errorCount == 0;

        var checks = new ModKitQaChecks(
            SkeletonTarget: context.Manifest.TargetSkeleton.ToString(),
            HasRootBone: hasRootBone,
            RootAtOrigin: rootAtOrigin,
            MaxBoneInfluences: maxBoneLimit,
            WeightsNormalized: weightsNormalized,
            UnmappedBoneCount: context.Manifest.UnmappedBones.Count,
            HasUv1: hasUv1,
            HasUcxCollision: hasUcxCollision,
            UcxMeshNames: ucxMeshes,
            HasDiffuseD: hasDiffuseD,
            HasDirectXNormalN: hasNormalN,
            HasOrm: hasOrm,
            HasMaskM: hasMaskM,
            NormalFormat: normalFormat,
            DirectXNormalsVerified: directXNormalsVerified,
            ConvertedDiffuseCount: convertedDiffuseCount,
            ConvertedNormalCount: convertedNormalCount,
            PackedOrmCount: packedOrmCount,
            NonPowerOfTwoTextures: nonPotTextures,
            MaterialSlotCount: materialSlots.Count,
            InvalidMaterialSlots: invalidSlots,
            UsedBlenderHeadless: usedBlenderHeadless,
            ZoiPosture: zoiPosture);

        var summary = passed
            ? $"inZOI ModKit пакет готов [{assetFolder}]: FBX={Path.GetFileName(destFbx)}, DirectX _N={hasNormalN}, _ORM={hasOrm}, UCX={ucxMeshes.Count}, ошибок=0 (предупреждений={warningCount})."
            : $"inZOI ModKit QA [{assetFolder}]: найдено ошибок={errorCount}, предупреждений={warningCount}.";

        ModKitModDescriptor? descriptor = null;
        string? writtenDescriptorPath = null;
        if (options.GenerateModDescriptor)
        {
            descriptor = BuildModDescriptor(
                context,
                assetFolder,
                destFbx,
                stagedTexturePaths,
                materialSlots,
                ucxMeshes,
                zoiPosture,
                passed,
                options.ModVersion);
            var descriptorJson = JsonSerializer.Serialize(descriptor, ReportJsonOptions);
            await File.WriteAllTextAsync(descriptorPath, descriptorJson, Encoding.UTF8, ct).ConfigureAwait(false);
            writtenDescriptorPath = descriptorPath;
            context.Log($"[ModKit] Дескриптор мода сохранён: {descriptorPath}");
        }

        var report = new ModKitQaReport(
            AssetName: context.Manifest.AssetName,
            CleanAssetName: assetFolder,
            AssetType: context.Manifest.AssetType.ToString(),
            GeneratedUtc: DateTime.UtcNow.ToString("O"),
            PackageDir: targetProjectDir,
            StagedFbxPath: destFbx,
            TexturesDir: targetTexturesDir,
            ReportPath: reportPath,
            Passed: passed,
            ErrorCount: errorCount,
            WarningCount: warningCount,
            Checks: checks,
            CopiedTextures: copiedTextures,
            Issues: issues,
            Summary: summary,
            ModDescriptorPath: writtenDescriptorPath);

        var reportJson = JsonSerializer.Serialize(report, ReportJsonOptions);
        await File.WriteAllTextAsync(reportPath, reportJson, Encoding.UTF8, ct).ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(context.Manifest.JobId))
        {
            var outboxDir = Path.Combine(context.Settings.OutboxDir, $"Job_{context.Manifest.JobId}");
            Directory.CreateDirectory(outboxDir);
            File.Copy(destFbx, Path.Combine(outboxDir, $"{assetFolder}.fbx"), overwrite: true);
            await File.WriteAllTextAsync(Path.Combine(outboxDir, "modkit_qa_report.json"), reportJson, Encoding.UTF8, ct).ConfigureAwait(false);
            if (writtenDescriptorPath is not null && File.Exists(writtenDescriptorPath))
            {
                File.Copy(writtenDescriptorPath, Path.Combine(outboxDir, "mod_descriptor.json"), overwrite: true);
            }
        }

        context.Log($"[ModKit] Пакет подготовлен в {targetProjectDir} | QA-отчёт сохранён: {reportPath}");

        var ok = !options.FailOnErrors || passed;
        var errorMsg = ok ? string.Empty : summary;
        return new ModKitPackageResult(
            ok,
            summary,
            errorMsg,
            targetProjectDir,
            destFbx,
            targetTexturesDir,
            reportPath,
            report,
            reportJson,
            writtenDescriptorPath,
            descriptor);
    }

    /// <summary>
    /// Обратный разбор (unpack) пакета inZOI ModKit (.fbx + mod_descriptor.json + Textures _D/_N/_ORM/_M)
    /// обратно в формат Blender/DAZ: копирует FBX, инвертирует DirectX _N -> OpenGL Normal (Y-flip),
    /// распаковывает _ORM в отдельные карты _AO / _Roughness / _Metallic, сохраняет materials_spec.json (OpenGL)
    /// и при наличии Blender headless прогоняет очистку UCX_ / ре-таргетинг InzoiBase -> DAZ.
    /// </summary>
    public async Task<ModKitUnpackResult> UnpackModKitAssetAsync(
        JobContext context,
        string? sourcePackageDirOverride = null,
        bool convertTexturesToOpenGl = true,
        bool runBlenderHeadlessPass = false,
        LiveBridgeService? liveBridgeService = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ct.ThrowIfCancellationRequested();

        var packageDir = !string.IsNullOrWhiteSpace(sourcePackageDirOverride)
            ? sourcePackageDirOverride
            : Path.Combine(context.Settings.ModKitProjectsDir, SanitizeName(context.Manifest.AssetName));

        if (!Directory.Exists(packageDir))
        {
            var err = $"Папка проекта inZOI ModKit не найдена: {packageDir}";
            return new ModKitUnpackResult(false, string.Empty, err, packageDir, string.Empty, string.Empty, string.Empty, string.Empty, null, []);
        }

        var fbxCandidate = Directory.GetFiles(packageDir, "*.fbx", SearchOption.AllDirectories)
            .OrderBy(p => p.Length)
            .FirstOrDefault();
        if (fbxCandidate is null)
        {
            var err = $"В папке ModKit не найден исходный FBX для обратного переноса: {packageDir}";
            return new ModKitUnpackResult(false, string.Empty, err, packageDir, string.Empty, string.Empty, string.Empty, string.Empty, null, []);
        }

        var workingFbx = string.IsNullOrWhiteSpace(context.Manifest.FbxFilePath)
            ? Path.Combine(context.JobDirectory, $"{SanitizeName(context.Manifest.AssetName)}_unpacked.fbx")
            : context.Manifest.FbxFilePath;

        var fbxTargetDir = Path.GetDirectoryName(workingFbx);
        if (!string.IsNullOrWhiteSpace(fbxTargetDir))
        {
            Directory.CreateDirectory(fbxTargetDir);
        }

        File.Copy(fbxCandidate, workingFbx, overwrite: true);
        context.Manifest.FbxFilePath = workingFbx;

        // Читаем mod_descriptor.json при наличии
        string? descriptorPath = Path.Combine(packageDir, "mod_descriptor.json");
        ModKitModDescriptor? loadedDescriptor = null;
        if (File.Exists(descriptorPath))
        {
            try
            {
                var descJson = await File.ReadAllTextAsync(descriptorPath, ct).ConfigureAwait(false);
                loadedDescriptor = JsonSerializer.Deserialize<ModKitModDescriptor>(descJson, ReportJsonOptions);
                if (loadedDescriptor is not null)
                {
                    if (loadedDescriptor.MaterialSlots.Count > 0 && context.Manifest.MaterialSlots.Count == 0)
                    {
                        context.Manifest.MaterialSlots = [.. loadedDescriptor.MaterialSlots];
                    }
                    if (Enum.TryParse<AssetType>(loadedDescriptor.AssetType, ignoreCase: true, out var parsedType))
                    {
                        context.Manifest.AssetType = parsedType;
                    }
                }
            }
            catch (Exception ex)
            {
                context.Log($"[ModKit/Unpack] Предупреждение чтения mod_descriptor.json: {ex.Message}");
            }
        }
        else
        {
            descriptorPath = null;
        }

        // Опциональный обратный проход в Blender headless (удаление UCX_, InzoiBase -> DAZ/Blender)
        if (runBlenderHeadlessPass
            && liveBridgeService is not null
            && LiveBridgeService.IsBlenderHeadlessAvailable(context.Settings))
        {
            var headlessCtx = new BlenderHeadlessContext(SeedFbxPath: workingFbx);
            var targetProfile = context.Manifest.Direction == TransferDirection.ToDaz
                ? context.Manifest.TargetSkeleton.ToString()
                : "Blender";
            var unpackBridgeRes = await liveBridgeService.ExecuteBlenderStructuredActionAsync(
                new Dictionary<string, object?>
                {
                    ["action"] = "unpack_modkit",
                    ["targetSkeleton"] = targetProfile
                },
                context.Settings,
                ct,
                timeoutMs: 120000,
                headlessContext: headlessCtx).ConfigureAwait(false);
            if (!unpackBridgeRes.Ok)
            {
                context.Log($"[ModKit/Unpack] Blender headless предупреждение: {unpackBridgeRes.Error}");
            }
        }

        // Сбор и обратная распаковка PBR-текстур: _D -> Diffuse, DirectX _N -> OpenGL Normal (Y-invert), _ORM -> AO/Roughness/Metallic, _M -> Opacity
        var unpackedTexDir = !string.IsNullOrWhiteSpace(context.Manifest.TexturesDir)
            ? context.Manifest.TexturesDir
            : Path.Combine(context.JobDirectory, "UnpackedTextures");
        Directory.CreateDirectory(unpackedTexDir);
        context.Manifest.TexturesDir = unpackedTexDir;

        var sourceTexDirs = new List<string>();
        var pkgTex = Path.Combine(packageDir, "Textures");
        if (Directory.Exists(pkgTex)) sourceTexDirs.Add(pkgTex);
        var fbxStem = Path.GetFileNameWithoutExtension(fbxCandidate);
        var fbxDir = Path.GetDirectoryName(fbxCandidate);
        if (!string.IsNullOrWhiteSpace(fbxDir))
        {
            var fbmDir = Path.Combine(fbxDir, $"{fbxStem}.fbm");
            if (Directory.Exists(fbmDir)) sourceTexDirs.Add(fbmDir);
        }
        if (sourceTexDirs.Count == 0) sourceTexDirs.Add(packageDir);

        var sourceTextures = sourceTexDirs
            .SelectMany(d => Directory.GetFiles(d, "*.*", SearchOption.TopDirectoryOnly))
            .Where(f =>
            {
                var ext = Path.GetExtension(f).ToLowerInvariant();
                return ext is ".png" or ".tga" or ".jpg" or ".jpeg";
            })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var convertedTextures = new List<string>();
        var specMaterials = new List<Dictionary<string, object?>>();
        var groupedByTag = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var srcTex in sourceTextures)
        {
            ct.ThrowIfCancellationRequested();
            var stem = Path.GetFileNameWithoutExtension(srcTex);
            var ext = Path.GetExtension(srcTex);
            var (baseKey, role) = ClassifyModKitPackedTexture(stem);

            if (!groupedByTag.TryGetValue(baseKey, out var slotMap))
            {
                slotMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                groupedByTag[baseKey] = slotMap;
            }

            if (!convertTexturesToOpenGl || ext.Equals(".tga", StringComparison.OrdinalIgnoreCase))
            {
                var dstRaw = Path.Combine(unpackedTexDir, Path.GetFileName(srcTex));
                File.Copy(srcTex, dstRaw, overwrite: true);
                convertedTextures.Add(dstRaw);
                slotMap[role] = dstRaw;
                continue;
            }

            switch (role)
            {
                case "diffuse":
                {
                    var dst = Path.Combine(unpackedTexDir, $"{baseKey}_Diffuse.png");
                    File.Copy(srcTex, dst, overwrite: true);
                    convertedTextures.Add(dst);
                    slotMap["baseColor"] = dst;
                    break;
                }
                case "normal_dx":
                {
                    var dst = Path.Combine(unpackedTexDir, $"{baseKey}_Normal_OpenGL.png");
                    ConvertDirectXNormalToOpenGlPng(srcTex, dst);
                    convertedTextures.Add(dst);
                    slotMap["normal"] = dst;
                    break;
                }
                case "orm":
                {
                    var aoPath = Path.Combine(unpackedTexDir, $"{baseKey}_AO.png");
                    var roughPath = Path.Combine(unpackedTexDir, $"{baseKey}_Roughness.png");
                    var metalPath = Path.Combine(unpackedTexDir, $"{baseKey}_Metallic.png");
                    UnpackOrmChannelsToPng(srcTex, aoPath, roughPath, metalPath);
                    convertedTextures.Add(aoPath);
                    convertedTextures.Add(roughPath);
                    convertedTextures.Add(metalPath);
                    slotMap["ao"] = aoPath;
                    slotMap["roughness"] = roughPath;
                    slotMap["metallic"] = metalPath;
                    break;
                }
                case "mask":
                {
                    var dst = Path.Combine(unpackedTexDir, $"{baseKey}_Opacity.png");
                    File.Copy(srcTex, dst, overwrite: true);
                    convertedTextures.Add(dst);
                    slotMap["opacity"] = dst;
                    break;
                }
                default:
                {
                    var dst = Path.Combine(unpackedTexDir, Path.GetFileName(srcTex));
                    File.Copy(srcTex, dst, overwrite: true);
                    convertedTextures.Add(dst);
                    slotMap["extra"] = dst;
                    break;
                }
            }
        }

        // Формируем OpenGL materials_spec.json для автоматического импорта в Blender/DAZ
        var slotNames = context.Manifest.MaterialSlots.Count > 0
            ? context.Manifest.MaterialSlots
            : groupedByTag.Keys.ToList();
        if (slotNames.Count == 0 && groupedByTag.Count > 0)
        {
            slotNames = [.. groupedByTag.Keys];
        }

        var tagEntries = groupedByTag.Values.ToList();
        for (var i = 0; i < slotNames.Count; i++)
        {
            var slotName = slotNames[i];
            var maps = i < tagEntries.Count
                ? tagEntries[i]
                : (tagEntries.Count > 0 ? tagEntries[0] : new Dictionary<string, string>());

            specMaterials.Add(new Dictionary<string, object?>
            {
                ["name"] = slotName,
                ["normalFormat"] = "OpenGL",
                ["workflow"] = "MetalRough",
                ["baseColorTexture"] = maps.GetValueOrDefault("baseColor"),
                ["normalTexture"] = maps.GetValueOrDefault("normal"),
                ["roughnessTexture"] = maps.GetValueOrDefault("roughness"),
                ["metallicTexture"] = maps.GetValueOrDefault("metallic"),
                ["aoTexture"] = maps.GetValueOrDefault("ao"),
                ["opacityTexture"] = maps.GetValueOrDefault("opacity"),
                ["alphaMode"] = maps.ContainsKey("opacity") ? "MASK" : "OPAQUE"
            });
        }

        var targetStationLabel = context.Manifest.Direction == TransferDirection.ToDaz ? "DAZ" : "Blender";
        var specPath = Path.Combine(context.JobDirectory, "materials_spec.json");
        var specPayload = new Dictionary<string, object?>
        {
            ["schemaVersion"] = "1.0",
            ["sourceStation"] = "ModKit",
            ["targetStation"] = targetStationLabel,
            ["normalFormat"] = "OpenGL",
            ["workflow"] = "MetalRough",
            ["materials"] = specMaterials
        };
        await File.WriteAllTextAsync(specPath, JsonSerializer.Serialize(specPayload, ReportJsonOptions), Encoding.UTF8, ct).ConfigureAwait(false);
        context.Manifest.MaterialSpecsPath = specPath;

        var zoiMetrics = loadedDescriptor?.ZoiSpec;
        if (zoiMetrics is null)
        {
            var localMetrics = TryLoadZoiPostureMetrics(context.JobDirectory, packageDir, Path.GetDirectoryName(workingFbx));
            if (localMetrics is not null)
            {
                zoiMetrics = EvaluateZoiPostureAndHeel(context.Manifest.AssetType, new ModKitPrepareOptions(), localMetrics, null);
            }
        }

        var provenance = new ModKitUnpackProvenance(
            SourceStation: "ModKit",
            TargetStation: targetStationLabel,
            NormalConvention: "OpenGL",
            UpAxis: context.Manifest.Direction == TransferDirection.ToDaz ? "+Y" : "+Z",
            ForwardAxis: context.Manifest.Direction == TransferDirection.ToDaz ? "+Z" : "-Y",
            UnitScaleCm: 1.0,
            InverseScaleToDaz: context.Manifest.Direction == TransferDirection.ToDaz ? InverseScaleToDaz : 1.0,
            UnpackedAtUtc: DateTime.UtcNow.ToString("O"));

        var provPath = Path.Combine(context.JobDirectory, "modkit_unpack_provenance.json");
        await File.WriteAllTextAsync(provPath, JsonSerializer.Serialize(provenance, ReportJsonOptions), Encoding.UTF8, ct).ConfigureAwait(false);

        context.Manifest.CreativeContext?.StationWorkLog.Add(
            $"[ModKit Unpack -> {targetStationLabel}] FBX={Path.GetFileName(workingFbx)}, текстур={convertedTextures.Count}, materials_spec=OpenGL");

        var summary = $"Обратный разбор ModKit -> {targetStationLabel}: FBX={Path.GetFileName(workingFbx)}, сконвертировано текстур={convertedTextures.Count}, materials_spec={Path.GetFileName(specPath)}.";
        return new ModKitUnpackResult(
            Ok: true,
            Summary: summary,
            Error: string.Empty,
            SourcePackageDir: packageDir,
            SourceFbxPath: fbxCandidate,
            WorkingFbxPath: workingFbx,
            UnpackedTexturesDir: unpackedTexDir,
            MaterialsSpecPath: specPath,
            DescriptorPath: descriptorPath,
            ConvertedTextures: convertedTextures,
            ZoiMetrics: zoiMetrics,
            Provenance: provenance);
    }

    private static ModKitZoiPostureMetrics EvaluateZoiPostureAndHeel(
        AssetType assetType,
        ModKitPrepareOptions options,
        ZoiWorkerPostureMetrics? workerMetrics,
        Action<string, string, string, string>? addIssue)
    {
        var heightCm = options.KnownHeightCm ?? workerMetrics?.TotalHeightCm;
        var upperArmDeg = options.KnownUpperArmDownDeg ?? workerMetrics?.UpperArmDownDeg;
        var elbowDeg = options.KnownElbowForwardBendDeg ?? workerMetrics?.ElbowForwardBendDeg;
        var thighDeg = options.KnownThighOutwardSplayDeg ?? workerMetrics?.ThighOutwardSplayDeg;
        var heelOffsetCm = options.KnownHeelOffsetCm ?? workerMetrics?.HeelOffsetCm ?? 0.0;
        var minZCm = options.KnownMinZCm ?? workerMetrics?.MinZCm;

        bool? heightWithinRange = heightCm.HasValue
            ? heightCm.Value >= ZoiHeightMinCm && heightCm.Value <= ZoiHeightMaxCm
            : null;

        var isHumanSkeletal = assetType is AssetType.Character or AssetType.Clothing or AssetType.Hair;
        if (heightCm.HasValue && isHumanSkeletal)
        {
            if (heightCm.Value is > 0.05 and < 5.0)
            {
                addIssue?.Invoke(
                    "zoi_meter_scale_detected",
                    "error",
                    "scale",
                    $"Обнаружен метровый масштаб ({heightCm.Value:F2} ед.) вместо сантиметров inZOI ModKit (ожидается 165-175 см).");
            }
            else if (heightWithinRange == false)
            {
                var sev = options.RequireZoiHeightAndPoseCheck && assetType == AssetType.Character ? "error" : "warning";
                addIssue?.Invoke(
                    "zoi_height_out_of_range",
                    sev,
                    "proportion",
                    $"Рост модели {heightCm.Value:F1} см выходит за референсный коридор inZOI Zoi ({ZoiHeightMinCm:F0}-{ZoiHeightMaxCm:F0} см).");
            }
        }

        var deviations = new Dictionary<string, double>(StringComparer.Ordinal);
        bool? aPoseOk = null;
        if (upperArmDeg.HasValue || elbowDeg.HasValue || thighDeg.HasValue)
        {
            var within = true;
            if (upperArmDeg.HasValue)
            {
                var devArm = Math.Round(upperArmDeg.Value - ZoiRefUpperArmDownDeg, 2);
                deviations["upperArmDownDeg"] = devArm;
                if (Math.Abs(devArm) > ZoiUpperArmToleranceDeg) within = false;
            }
            if (elbowDeg.HasValue)
            {
                var devElbow = Math.Round(elbowDeg.Value - ZoiRefElbowBendDeg, 2);
                deviations["elbowForwardBendDeg"] = devElbow;
                if (Math.Abs(devElbow) > ZoiElbowToleranceDeg) within = false;
            }
            if (thighDeg.HasValue)
            {
                var devThigh = Math.Round(thighDeg.Value - ZoiRefThighSplayDeg, 2);
                deviations["thighOutwardSplayDeg"] = devThigh;
                if (Math.Abs(devThigh) > ZoiThighToleranceDeg) within = false;
            }
            aPoseOk = within;

            if (!within && isHumanSkeletal)
            {
                var sev = options.RequireZoiHeightAndPoseCheck ? "error" : "warning";
                var devParts = deviations.Select(kv => $"{kv.Key}={kv.Value:+0.00;-0.00;0.00}°");
                addIssue?.Invoke(
                    "zoi_apose_mismatch",
                    sev,
                    "pose",
                    $"Углы A-позы отклоняются от эталона InzoiBase (плечо {ZoiRefUpperArmDownDeg:F2}°, локоть +{ZoiRefElbowBendDeg:F2}°, бедро +{ZoiRefThighSplayDeg:F2}°): {string.Join(", ", devParts)}.");
            }
        }

        if (heelOffsetCm < 0 || heelOffsetCm > 25.0)
        {
            addIssue?.Invoke(
                "invalid_heel_offset",
                "warning",
                "rigging",
                $"Подозрительное смещение каблука heelOffsetCm={heelOffsetCm:F2} см (ожидается диапазон 0..25 см).");
        }

        bool? groundedAtZero = minZCm.HasValue
            ? (Math.Abs(minZCm.Value - heelOffsetCm) <= 1.0 || Math.Abs(minZCm.Value) <= 1.0)
            : null;
        if (groundedAtZero == false)
        {
            addIssue?.Invoke(
                "ungrounded_floor_or_heel",
                "warning",
                "rigging",
                $"Нижняя точка меша MinZ={minZCm!.Value:F2} см не согласована с полом/каблуком (heelOffsetCm={heelOffsetCm:F2} см).");
        }

        var postureVerified = (heightWithinRange ?? true) && (aPoseOk ?? true) && (groundedAtZero ?? true);
        return new ModKitZoiPostureMetrics(
            HeightCm: heightCm.HasValue ? Math.Round(heightCm.Value, 2) : null,
            ExpectedMinHeightCm: ZoiHeightMinCm,
            ExpectedMaxHeightCm: ZoiHeightMaxCm,
            HeightWithinRange: heightWithinRange,
            UpperArmDownDeg: upperArmDeg.HasValue ? Math.Round(upperArmDeg.Value, 2) : null,
            ElbowForwardBendDeg: elbowDeg.HasValue ? Math.Round(elbowDeg.Value, 2) : null,
            ThighOutwardSplayDeg: thighDeg.HasValue ? Math.Round(thighDeg.Value, 2) : null,
            APoseWithinTolerance: aPoseOk,
            APoseDeviations: deviations,
            HeelOffsetCm: Math.Round(heelOffsetCm, 2),
            MinZCm: minZCm.HasValue ? Math.Round(minZCm.Value, 2) : null,
            GroundedAtZero: groundedAtZero,
            PostureVerified: postureVerified);
    }

    private static ModKitModDescriptor BuildModDescriptor(
        JobContext context,
        string assetFolder,
        string destFbx,
        List<string> stagedTexturePaths,
        IReadOnlyList<string> materialSlots,
        IReadOnlyList<string> ucxMeshes,
        ModKitZoiPostureMetrics zoiPosture,
        bool passed,
        string modVersion)
    {
        var texGroups = new Dictionary<string, (string? D, string? N, string? Orm, string? M)>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in stagedTexturePaths)
        {
            var stem = Path.GetFileNameWithoutExtension(path);
            var fileName = Path.GetFileName(path);
            var (baseKey, role) = ClassifyModKitPackedTexture(stem);
            texGroups.TryGetValue(baseKey, out var cur);
            cur = role switch
            {
                "diffuse" => (fileName, cur.N, cur.Orm, cur.M),
                "normal_dx" => (cur.D, fileName, cur.Orm, cur.M),
                "orm" => (cur.D, cur.N, fileName, cur.M),
                "mask" => (cur.D, cur.N, cur.Orm, fileName),
                _ => cur
            };
            texGroups[baseKey] = cur;
        }

        var mapEntries = new List<ModKitTextureMapEntry>();
        var texList = texGroups.ToList();
        if (materialSlots.Count > 0)
        {
            for (var i = 0; i < materialSlots.Count; i++)
            {
                var entry = i < texList.Count ? texList[i].Value : (texList.Count > 0 ? texList[0].Value : default);
                mapEntries.Add(new ModKitTextureMapEntry(materialSlots[i], entry.D, entry.N, entry.Orm, entry.M));
            }
        }
        else
        {
            foreach (var kv in texList)
            {
                mapEntries.Add(new ModKitTextureMapEntry(kv.Key, kv.Value.D, kv.Value.N, kv.Value.Orm, kv.Value.M));
            }
        }

        var tags = new List<string>
        {
            context.Manifest.AssetType.ToString(),
            context.Manifest.TargetSkeleton.ToString(),
            "UE5",
            "inZOI"
        };
        if (zoiPosture.HeelOffsetCm > 0.1)
        {
            tags.Add("HeelOffset");
        }

        return new ModKitModDescriptor(
            SchemaVersion: "1.0",
            ModId: $"hub_{assetFolder.ToLowerInvariant()}",
            DisplayName: context.Manifest.AssetName,
            CleanAssetName: assetFolder,
            AssetType: context.Manifest.AssetType.ToString(),
            TargetSkeleton: context.Manifest.TargetSkeleton.ToString(),
            Version: string.IsNullOrWhiteSpace(modVersion) ? "1.0.0" : modVersion,
            CreatedUtc: DateTime.UtcNow.ToString("O"),
            EntryFbx: Path.GetFileName(destFbx),
            TexturesDir: "Textures",
            QaReportFile: "modkit_qa_report.json",
            CoordinateSystem: new ModKitCoordinateDescriptor("+Z", "+X", 1.0, "DirectX"),
            ZoiSpec: zoiPosture,
            MaterialSlots: materialSlots,
            TextureMaps: mapEntries,
            UcxCollisionMeshes: ucxMeshes,
            QaPassed: passed,
            Tags: tags);
    }

    private sealed class ZoiWorkerPostureMetrics
    {
        [JsonPropertyName("totalHeightCm")]
        public double? TotalHeightCm { get; set; }

        [JsonPropertyName("upperArmDownDeg")]
        public double? UpperArmDownDeg { get; set; }

        [JsonPropertyName("elbowForwardBendDeg")]
        public double? ElbowForwardBendDeg { get; set; }

        [JsonPropertyName("thighOutwardSplayDeg")]
        public double? ThighOutwardSplayDeg { get; set; }

        [JsonPropertyName("minZCm")]
        public double? MinZCm { get; set; }

        [JsonPropertyName("heelOffsetCm")]
        public double? HeelOffsetCm { get; set; }
    }

    private static ZoiWorkerPostureMetrics? TryLoadZoiPostureMetrics(params string?[] candidateDirs)
    {
        foreach (var dir in candidateDirs)
        {
            if (string.IsNullOrWhiteSpace(dir)) continue;
            var candidate = Path.Combine(dir, "zoi_posture_metrics.json");
            if (!File.Exists(candidate)) continue;
            try
            {
                var json = File.ReadAllText(candidate, Encoding.UTF8);
                var parsed = JsonSerializer.Deserialize<ZoiWorkerPostureMetrics>(json, ReportJsonOptions);
                if (parsed is not null)
                {
                    return parsed;
                }
            }
            catch
            {
                // Игнорируем поврежденный кэш метрик
            }
        }

        return null;
    }

    private static (string BaseKey, string Role) ClassifyModKitPackedTexture(string stem)
    {
        if (stem.EndsWith("_ORM", StringComparison.OrdinalIgnoreCase))
            return (CleanBaseKey(stem[..^4]), "orm");
        if (stem.EndsWith("_N_DX", StringComparison.OrdinalIgnoreCase))
            return (CleanBaseKey(stem[..^5]), "normal_dx");
        if (stem.EndsWith("_N", StringComparison.OrdinalIgnoreCase))
            return (CleanBaseKey(stem[..^2]), "normal_dx");
        if (stem.EndsWith("_D", StringComparison.OrdinalIgnoreCase))
            return (CleanBaseKey(stem[..^2]), "diffuse");
        if (stem.EndsWith("_M", StringComparison.OrdinalIgnoreCase) || stem.EndsWith("_O", StringComparison.OrdinalIgnoreCase))
            return (CleanBaseKey(stem[..^2]), "mask");

        return (CleanBaseKey(stem), "other");
    }

    private static string CleanBaseKey(string raw)
    {
        var cleaned = raw.StartsWith("T_", StringComparison.OrdinalIgnoreCase) ? raw[2..] : raw;
        return string.IsNullOrWhiteSpace(cleaned) ? "Material" : cleaned;
    }

    private static void ConvertDirectXNormalToOpenGlPng(string srcPath, string dstPath)
    {
        var bmp = LoadAsBgra32(srcPath);
        var w = bmp.PixelWidth;
        var h = bmp.PixelHeight;
        var stride = w * 4;
        var pixels = new byte[h * stride];
        bmp.CopyPixels(pixels, stride, 0);

        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i + 1] = (byte)(255 - pixels[i + 1]);
        }

        var outBmp = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        outBmp.Freeze();
        SaveBitmapPng(dstPath, outBmp);
    }

    private static void UnpackOrmChannelsToPng(string ormPath, string aoPath, string roughPath, string metalPath)
    {
        var bmp = LoadAsBgra32(ormPath);
        var w = bmp.PixelWidth;
        var h = bmp.PixelHeight;
        var stride = w * 4;
        var src = new byte[h * stride];
        bmp.CopyPixels(src, stride, 0);

        var aoPixels = new byte[h * stride];
        var roughPixels = new byte[h * stride];
        var metalPixels = new byte[h * stride];

        for (var i = 0; i < src.Length; i += 4)
        {
            // Bgra32: [0]=B (Metallic), [1]=G (Roughness), [2]=R (AO)
            var m = src[i];
            var r = src[i + 1];
            var a = src[i + 2];

            aoPixels[i] = aoPixels[i + 1] = aoPixels[i + 2] = a;
            aoPixels[i + 3] = 255;

            roughPixels[i] = roughPixels[i + 1] = roughPixels[i + 2] = r;
            roughPixels[i + 3] = 255;

            metalPixels[i] = metalPixels[i + 1] = metalPixels[i + 2] = m;
            metalPixels[i + 3] = 255;
        }

        SaveGrayscaleChannel(aoPath, w, h, stride, aoPixels);
        SaveGrayscaleChannel(roughPath, w, h, stride, roughPixels);
        SaveGrayscaleChannel(metalPath, w, h, stride, metalPixels);
    }

    private static void SaveGrayscaleChannel(string path, int w, int h, int stride, byte[] bgraPixels)
    {
        var bmp = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, bgraPixels, stride);
        bmp.Freeze();
        SaveBitmapPng(path, bmp);
    }

    private static BitmapSource LoadAsBgra32(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        if (frame.Format != PixelFormats.Bgra32)
        {
            var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
            converted.Freeze();
            return converted;
        }
        frame.Freeze();
        return frame;
    }

    private static void SaveBitmapPng(string path, BitmapSource bitmap)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        encoder.Save(fs);
    }

    private sealed record FbxInspectionResult(
        bool LooksInspectable,
        bool HasRootBone,
        bool HasArmatureWrapper,
        bool HasUv1,
        double[]? RootTranslation,
        HashSet<string> ObjectAndBoneTokens);

    private static FbxInspectionResult InspectFbxContent(string fbxPath)
    {
        if (string.IsNullOrWhiteSpace(fbxPath) || !File.Exists(fbxPath))
        {
            return new FbxInspectionResult(false, false, false, false, null, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        }

        var bytes = File.ReadAllBytes(fbxPath);
        if (bytes.Length == 0)
        {
            return new FbxInspectionResult(false, false, false, false, null, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        }

        // Извлекаем ASCII-строки (работает как для ASCII FBX, так и для имён узлов в Kaydara FBX Binary)
        var asciiSb = new StringBuilder(bytes.Length);
        foreach (var b in bytes)
        {
            asciiSb.Append(b is >= 32 and <= 126 or (byte)'\n' or (byte)'\r' or (byte)'\t' ? (char)b : '\n');
        }
        var text = asciiSb.ToString();

        var tokens = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match m in IdentifierTokenRegex().Matches(text))
        {
            tokens.Add(m.Value);
        }

        var hasRoot = tokens.Contains("root") || Regex.IsMatch(text, @"\bModel::root\b");
        var hasArmature = tokens.Contains("Armature") || Regex.IsMatch(text, @"\bModel::Armature\b");

        var uvLayerMatches = Regex.Matches(text, @"LayerElementUV", RegexOptions.IgnoreCase).Count;
        var hasUv1 = uvLayerMatches >= 2
            || tokens.Contains("UV1")
            || tokens.Contains("UVChannel_1")
            || text.Contains("UVMap.001", StringComparison.OrdinalIgnoreCase);

        double[]? rootTrans = null;
        var transMatch = Regex.Match(
            text,
            @"Model::root[\s\S]{0,600}?""Lcl Translation""\s*,\s*""Lcl Translation""\s*,\s*""""\s*,\s*""A[^""]*""\s*,\s*([-+\d\.eE]+)\s*,\s*([-+\d\.eE]+)\s*,\s*([-+\d\.eE]+)");
        if (transMatch.Success
            && double.TryParse(transMatch.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var rx)
            && double.TryParse(transMatch.Groups[2].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ry)
            && double.TryParse(transMatch.Groups[3].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var rz))
        {
            rootTrans = [rx, ry, rz];
        }

        var looksInspectable = tokens.Count >= 2;
        return new FbxInspectionResult(looksInspectable, hasRoot, hasArmature, hasUv1, rootTrans, tokens);
    }

    private static bool EvaluateRootAtOrigin(double[]? knownRootPos, double[]? fbxRootPos)
    {
        var pos = knownRootPos ?? fbxRootPos;
        if (pos is null || pos.Length < 3)
        {
            return true;
        }

        const double tolerance = 0.005;
        return Math.Abs(pos[0]) <= tolerance
            && Math.Abs(pos[1]) <= tolerance
            && Math.Abs(pos[2]) <= tolerance;
    }

    private static bool TryReadTextureDimensions(string path, out int width, out int height)
    {
        width = 0;
        height = 0;
        try
        {
            var ext = Path.GetExtension(path);
            if (ext.Equals(".png", StringComparison.OrdinalIgnoreCase))
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                var header = new byte[24];
                if (fs.Length >= 24)
                {
                    fs.ReadExactly(header);
                    if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
                    {
                        width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
                        height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
                        return width > 0 && height > 0;
                    }
                }

                fs.Position = 0;
                var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                width = decoder.Frames[0].PixelWidth;
                height = decoder.Frames[0].PixelHeight;
                return width > 0 && height > 0;
            }

            if (ext.Equals(".tga", StringComparison.OrdinalIgnoreCase))
            {
                var header = new byte[18];
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (fs.Length >= 18)
                {
                    fs.ReadExactly(header);
                    width = BitConverter.ToUInt16(header, 12);
                    height = BitConverter.ToUInt16(header, 14);
                    return width > 0 && height > 0;
                }
            }
        }
        catch
        {
            // Игнорируем ошибку чтения заголовка текстуры
        }

        return false;
    }

    private static string SanitizeName(string raw)
    {
        var cleaned = Regex.Replace(raw.Trim(), @"[^A-Za-z0-9_\-]+", "_");
        return string.IsNullOrWhiteSpace(cleaned) ? "ModKit_Asset" : cleaned;
    }

    [GeneratedRegex(@"^[A-Za-z0-9_]+$")]
    private static partial Regex ValidMaterialSlotRegex();

    [GeneratedRegex(@"^UCX_[A-Za-z0-9_]+$")]
    private static partial Regex ValidUcxRegex();

    [GeneratedRegex(@"[A-Za-z0-9_\.]{3,}")]
    private static partial Regex IdentifierTokenRegex();
}
