using System;
using System.Collections.Generic;
using System.IO;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class CrossGenesisConversionTests
{
    private static string ResolveWorkspaceRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Docs"))
                && Directory.Exists(Path.Combine(dir.FullName, "Scripts"))
                && Directory.Exists(Path.Combine(dir.FullName, "Universal3DHub", "Universal3DHub", "ViewModels")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Корневая папка репозитория с Docs, Scripts и Universal3DHub не найдена для тестов.");
    }

    private static string ResolveBoneMappingPath()
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "bone_mapping.json");
        if (File.Exists(bundled)) return bundled;

        var root = ResolveWorkspaceRoot();
        var candidate = Path.Combine(root, "bone_mapping.json");
        if (File.Exists(candidate)) return candidate;

        throw new FileNotFoundException("bone_mapping.json не найден для тестов.");
    }

    [Theory]
    [InlineData("G1", SkeletonType.Genesis1Female)]
    [InlineData("g1m", SkeletonType.Genesis1Male)]
    [InlineData("Genesis 2 Female", SkeletonType.Genesis2Female)]
    [InlineData("G3", SkeletonType.Genesis3Female)]
    [InlineData("G8F", SkeletonType.Genesis8Female)]
    [InlineData("g8m", SkeletonType.Genesis8Male)]
    [InlineData("Genesis 9", SkeletonType.Genesis9)]
    public void TryParseGenesisSkeleton_RecognizesAliasesAcrossAllGenerations(string raw, SkeletonType expected)
    {
        Assert.True(BoneMappingService.TryParseGenesisSkeleton(raw, out var parsed));
        Assert.Equal(expected, parsed);
        Assert.True(BoneMappingService.IsGenesisSkeleton(parsed));
    }

    [Fact]
    public void ResolveCrossGenesisBoneMap_CoversG3G8_G8G9_G2G8_AndFlags()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());

        var defaultSettings = new AppSettings
        {
            ForceMergeTwistToParent = false,
            PreservePectoralBones = false
        };
        var preservePectoralSettings = new AppSettings
        {
            ForceMergeTwistToParent = true,
            PreservePectoralBones = true
        };

        // G3 <-> G8 (включая слияние отсутствующей в G8 пяточной кости lHeel -> lFoot)
        var g3ToG8 = service.ResolveEffectiveBoneMap(
            doc, TransferDirection.ToModKit, defaultSettings, SkeletonType.Genesis3Female, SkeletonType.Genesis8Female);
        Assert.Equal("hip", g3ToG8["hip"]);
        Assert.Equal("pelvis", g3ToG8["pelvis"]);
        Assert.Equal("lShldrBend", g3ToG8["lShldrBend"]);
        Assert.Equal("lFoot", g3ToG8["lHeel"]);

        // G8 <-> G9 (прямой и обратный переход через канонический InzoiBase мост)
        var g8ToG9 = service.ResolveCrossGenesisBoneMap(
            doc, SkeletonType.Genesis8Female, SkeletonType.Genesis9, preservePectoralSettings);
        Assert.Equal("hip", g8ToG9["hip"]);
        Assert.Equal("l_upperarm", g8ToG9["lShldrBend"]);
        Assert.Equal("l_forearm", g8ToG9["lForearmBend"]);
        Assert.Equal("l_thigh", g8ToG9["lThighBend"]);
        Assert.Equal("l_foot", g8ToG9["lFoot"]);
        Assert.Equal("spine1", g8ToG9["abdomenLower"]);
        Assert.Equal("l_pectoral", g8ToG9["lPectoral"]);
        Assert.Equal("l_upperarm", g8ToG9["lShldrTwist"]);

        var g9ToG8 = service.ResolveCrossGenesisBoneMap(
            doc, SkeletonType.Genesis9, SkeletonType.Genesis8Female, preservePectoralSettings);
        Assert.Equal("lShldrBend", g9ToG8["l_upperarm"]);
        Assert.Equal("lForearmBend", g9ToG8["l_forearm"]);
        Assert.Equal("lThighBend", g9ToG8["l_thigh"]);
        Assert.Equal("lFoot", g9ToG8["l_foot"]);
        Assert.Equal("abdomenLower", g9ToG8["spine1"]);
        Assert.Equal("lPectoral", g9ToG8["l_pectoral"]);

        // G2 <-> G8 & G1 <-> G9
        var g2ToG8 = service.ResolveCrossGenesisBoneMap(
            doc, SkeletonType.Genesis2Female, SkeletonType.Genesis8Female, defaultSettings);
        Assert.Equal("lShldrBend", g2ToG8["lShldr"]);
        Assert.Equal("lForearmBend", g2ToG8["lForeArm"]);
        Assert.Equal("lThighBend", g2ToG8["lThigh"]);
        Assert.Equal("abdomenLower", g2ToG8["abdomen"]);

        var g1ToG9 = service.ResolveCrossGenesisBoneMap(
            doc, SkeletonType.Genesis1Female, SkeletonType.Genesis9, defaultSettings);
        Assert.Equal("l_upperarm", g1ToG9["lShldr"]);
        Assert.Equal("spine1", g1ToG9["abdomen"]);
    }

    [Fact]
    public void ResolveCrossGenesisPoseDelta_ComputesTPoseToAPoseAndSameGenZeroDelta()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());

        var g3ToG8 = BoneMappingService.ResolveCrossGenesisPoseDelta(doc, SkeletonType.Genesis3Female, SkeletonType.Genesis8Female);
        Assert.Equal("T-Pose", g3ToG8.SourcePoseStandard);
        Assert.Equal("A-Pose", g3ToG8.TargetPoseStandard);
        Assert.InRange(g3ToG8.UpperArmDownDeg, -45.5, -44.0);

        var g8ToG3 = BoneMappingService.ResolveCrossGenesisPoseDelta(doc, SkeletonType.Genesis8Female, SkeletonType.Genesis3Female);
        Assert.Equal("A-Pose", g8ToG3.SourcePoseStandard);
        Assert.Equal("T-Pose", g8ToG3.TargetPoseStandard);
        Assert.InRange(g8ToG3.UpperArmDownDeg, 44.0, 45.5);

        var g8ToG9 = BoneMappingService.ResolveCrossGenesisPoseDelta(doc, SkeletonType.Genesis8Female, SkeletonType.Genesis9);
        Assert.Equal("A-Pose", g8ToG9.SourcePoseStandard);
        Assert.Equal("A-Pose", g8ToG9.TargetPoseStandard);
        Assert.InRange(Math.Abs(g8ToG9.UpperArmDownDeg), 0.1, 2.0);

        var sameGen = BoneMappingService.ResolveCrossGenesisPoseDelta(doc, SkeletonType.Genesis8Female, SkeletonType.Genesis8Female);
        Assert.Equal(0.0, sameGen.UpperArmDownDeg);
        Assert.Equal(0.0, sameGen.ElbowForwardDeg);
        Assert.Equal(0.0, sameGen.ThighOutwardDeg);
        Assert.Equal(1.0, sameGen.ScaleRatio);
    }

    [Fact]
    public void CompileConvertModel_BuildsCrossGenesisRecipeStepsAndInjectsBoneMapping()
    {
        var json = """
                   {
                     "tool": "run_recipe",
                     "recipe": "convert_model",
                     "target": "Genesis8Female",
                     "sourceGeneration": "G8F",
                     "targetGeneration": "G9",
                     "sourcePath": "D:/In/G8_Hero.fbx",
                     "exportPath": "D:/Out/G9_Hero.fbx",
                     "convertPose": true,
                     "remapBones": true,
                     "fitClothing": true,
                     "limitWeights": 6
                   }
                   """;

        var plan = PipelineRecipeService.CompileFromJson(json, CopilotContext.Blender);
        Assert.True(plan.IsValid);
        Assert.Equal(2, plan.Steps.Count);
        Assert.Equal("import_fbx", plan.Steps[0].Action);
        Assert.Equal("convert_genesis", plan.Steps[1].Action);
        Assert.Equal("Genesis8Female", plan.Steps[1].Payload["sourceGeneration"]);
        Assert.Equal("Genesis9", plan.Steps[1].Payload["targetGeneration"]);
        Assert.Equal("D:/Out/G9_Hero.fbx", plan.Steps[1].Payload["exportPath"]);
        Assert.Equal(6, plan.Steps[1].Payload["limitWeights"]);

        var dazRejected = PipelineRecipeService.CompileFromJson(json, CopilotContext.DAZ);
        Assert.False(dazRejected.IsValid);
        Assert.NotEmpty(dazRejected.Errors);

        var payload = LiveBridgeService.BuildConvertGenesisPayload(
            new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["tool"] = "convert_genesis",
                ["station"] = "blender",
                ["sourceGeneration"] = "G3",
                ["targetGeneration"] = "G8F"
            },
            boneMappingPath: "C:/Hub/bone_mapping.json");

        Assert.Equal("convert_genesis", payload["action"]);
        Assert.False(payload.ContainsKey("tool"));
        Assert.False(payload.ContainsKey("station"));
        Assert.Equal("C:/Hub/bone_mapping.json", payload["boneMappingPath"]);
    }

    [Fact]
    public void BlenderScriptsAndCopilotDocs_WireConvertGenesisAndShapeKeySafePoseApply()
    {
        var root = ResolveWorkspaceRoot();
        var addonCode = File.ReadAllText(Path.Combine(root, "Scripts", "blender_live_addon.py"));
        var workerCode = File.ReadAllText(Path.Combine(root, "Scripts", "blender_worker.py"));
        var vmCode = File.ReadAllText(Path.Combine(root, "Universal3DHub", "Universal3DHub", "ViewModels", "AiCopilotViewModel.cs"));

        Assert.Contains("def _convert_genesis", addonCode, StringComparison.Ordinal);
        Assert.Contains("def _bake_pose_and_apply_rest_preserve_shape_keys", addonCode, StringComparison.Ordinal);
        Assert.Contains("\"export_daz_fbx\"", addonCode, StringComparison.Ordinal);
        Assert.Contains("bpy.ops.pose.armature_apply", addonCode, StringComparison.Ordinal);

        Assert.Contains("def get_cross_genesis_bone_map", workerCode, StringComparison.Ordinal);
        Assert.Contains("def compute_cross_genesis_pose_delta", workerCode, StringComparison.Ordinal);
        Assert.Contains("def _bake_armature_pose_onto_meshes", workerCode, StringComparison.Ordinal);

        Assert.Contains("\"convert_genesis\"", vmCode, StringComparison.Ordinal);
        Assert.Contains("BuildConvertGenesisPayload", vmCode, StringComparison.Ordinal);

        var settings = new AppSettings { WorkspaceRoot = root };
        var loader = new ContextLoaderService();
        loader.Reload(settings);
        var blenderPrompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Blender,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Конвертируй модель и одежду из Genesis 8 в Genesis 9 с сохранением Shape Keys");

        Assert.Contains("convert_genesis", blenderPrompt, StringComparison.Ordinal);
        Assert.Contains("export_daz_fbx", blenderPrompt, StringComparison.Ordinal);
        Assert.Contains("T-Pose", blenderPrompt, StringComparison.Ordinal);
    }
}
