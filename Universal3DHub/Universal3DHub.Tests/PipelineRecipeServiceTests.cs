using System.Collections.Generic;
using System.IO;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.ViewModels;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class PipelineRecipeServiceTests
{
    [Fact]
    public void CompilePoseToPose_CompilesStartAndEndPoseDeterministicallyForBlenderAndDaz()
    {
        var json = """
                   {
                     "tool": "run_recipe",
                     "recipe": "pose_to_pose",
                     "target": "Genesis8Female",
                     "startPose": {
                       "frame": 0,
                       "bones": [
                         { "bone": "lowerarm_l", "rotationDeg": [0, 0, 0] }
                       ]
                     },
                     "endPose": {
                       "frame": 30,
                       "bones": [
                         { "bone": "lowerarm_l", "rotationDeg": [35, -15, 0] }
                       ]
                     }
                   }
                   """;

        var blenderPlan = PipelineRecipeService.CompileFromJson(json, CopilotContext.Blender);
        Assert.True(blenderPlan.IsValid);
        Assert.Equal(PipelineRecipeType.PoseToPose, blenderPlan.RecipeType);
        Assert.Equal(NodeType.Blender, blenderPlan.TargetStation);
        Assert.True(blenderPlan.ValidateQa);
        Assert.Single(blenderPlan.Steps);
        Assert.Equal("pose_bone_keyframe", blenderPlan.Steps[0].Action);
        var blenderKfs = Assert.IsType<List<Dictionary<string, object?>>>(blenderPlan.Steps[0].Payload["keyframes"]);
        Assert.Equal(2, blenderKfs.Count);
        Assert.Equal(30, blenderKfs[1]["frame"]);
        var rot = Assert.IsType<double[]>(blenderKfs[1]["rotationDeg"]);
        Assert.Equal(new[] { 35.0, -15.0, 0.0 }, rot);

        var dazPlan = PipelineRecipeService.CompileFromJson(json, CopilotContext.DAZ);
        Assert.True(dazPlan.IsValid);
        Assert.Equal(NodeType.DAZ, dazPlan.TargetStation);
        Assert.Single(dazPlan.Steps);
        Assert.Equal("pose_and_keyframe", dazPlan.Steps[0].Action);
        var dazKfs = Assert.IsType<List<Dictionary<string, object?>>>(dazPlan.Steps[0].Payload["keyframes"]);
        Assert.Equal(2, dazKfs.Count);
        Assert.Equal(35.0, dazKfs[1]["XRotate"]);
        Assert.Equal(-15.0, dazKfs[1]["YRotate"]);
        Assert.Equal(0.0, dazKfs[1]["ZRotate"]);
    }

    [Fact]
    public void CompileFitClothing_CompilesOrderedBlenderChainAndDazLoadAndFit()
    {
        var dazJson = """
                      {
                        "tool": "fit_clothing",
                        "target": "Genesis8Female",
                        "path": "D:/DAZ/Library/People/Genesis 8 Female/Clothing/Coat.duf",
                        "fitTo": true,
                        "renderQa": true
                      }
                      """;

        var dazPlan = PipelineRecipeService.CompileFromJson(dazJson, CopilotContext.DAZ);
        Assert.True(dazPlan.IsValid);
        Assert.Equal(PipelineRecipeType.FitClothing, dazPlan.RecipeType);
        Assert.True(dazPlan.RenderQa);
        Assert.Single(dazPlan.Steps);
        Assert.Equal("load_and_fit", dazPlan.Steps[0].Action);
        Assert.Equal("Genesis8Female", dazPlan.Steps[0].Payload["target"]);
        Assert.True(Assert.IsType<bool>(dazPlan.Steps[0].Payload["fitTo"]));

        var blenderJson = """
                          {
                            "tool": "run_recipe",
                            "recipe": "fit_clothing",
                            "station": "blender",
                            "target": "Body_Mesh",
                            "params": {
                              "path": "D:/Staging/Jacket.fbx",
                              "itemName": "Jacket_Mesh",
                              "limitWeights": 4,
                              "cleanupBoneSuffixes": true
                            }
                          }
                          """;

        var blenderPlan = PipelineRecipeService.CompileFromJson(blenderJson, CopilotContext.DAZ);
        Assert.True(blenderPlan.IsValid);
        Assert.Equal(NodeType.Blender, blenderPlan.TargetStation);
        Assert.Equal(3, blenderPlan.Steps.Count);
        Assert.Equal("import_fbx", blenderPlan.Steps[0].Action);
        Assert.Equal("cleanup_bone_suffixes", blenderPlan.Steps[1].Action);
        Assert.Equal("Jacket_Mesh", blenderPlan.Steps[1].Payload["target"]);
        Assert.Equal("limit_weights_and_normalize", blenderPlan.Steps[2].Action);
        Assert.Equal(4, blenderPlan.Steps[2].Payload["limit"]);
    }

    [Fact]
    public void CompileMorphByCondition_ClampsAndMapsToShapeKeysOrDazMorphs()
    {
        var json = """
                   {
                     "tool": "run_recipe",
                     "recipe": "morph_by_condition",
                     "target": "Genesis8Female",
                     "clampMin": 0.0,
                     "clampMax": 1.0,
                     "frame": 12,
                     "morphs": {
                       "Elf_Ears": 1.4,
                       "Smile": -0.2
                     }
                   }
                   """;

        var blenderPlan = PipelineRecipeService.CompileFromJson(json, CopilotContext.Blender);
        Assert.True(blenderPlan.IsValid);
        Assert.Equal(2, blenderPlan.Warnings.Count);
        Assert.Single(blenderPlan.Steps);
        Assert.Equal("set_shape_keys", blenderPlan.Steps[0].Action);
        Assert.Equal(12, blenderPlan.Steps[0].Payload["frame"]);
        var shapes = Assert.IsType<Dictionary<string, double>>(blenderPlan.Steps[0].Payload["shapes"]);
        Assert.Equal(1.0, shapes["Elf_Ears"]);
        Assert.Equal(0.0, shapes["Smile"]);

        var dazPlan = PipelineRecipeService.CompileFromJson(json, CopilotContext.DAZ);
        Assert.True(dazPlan.IsValid);
        Assert.Single(dazPlan.Steps);
        Assert.Equal("set_morphs", dazPlan.Steps[0].Action);
        var dazMorphs = Assert.IsType<List<Dictionary<string, object?>>>(dazPlan.Steps[0].Payload["morphs"]);
        Assert.Equal(2, dazMorphs.Count);
        Assert.Equal("Elf_Ears", dazMorphs[0]["name"]);
        Assert.Equal(1.0, dazMorphs[0]["value"]);
    }

    [Fact]
    public void CompileMaterialSwap_ParsesHexColorAndRejectsUnsupportedStation()
    {
        var json = """
                   {
                     "tool": "run_recipe",
                     "recipe": "material_swap",
                     "target": "Dress_Mesh",
                     "material": "MI_Silk_Blue",
                     "baseColor": "#336699",
                     "roughness": 0.25,
                     "metallic": 0.05,
                     "emissionStrength": 0.0
                   }
                   """;

        var blenderPlan = PipelineRecipeService.CompileFromJson(json, CopilotContext.Blender);
        Assert.True(blenderPlan.IsValid);
        Assert.Single(blenderPlan.Steps);
        Assert.Equal("assign_pbr_material", blenderPlan.Steps[0].Action);
        var rgba = Assert.IsType<double[]>(blenderPlan.Steps[0].Payload["baseColor"]);
        Assert.Equal(4, rgba.Length);
        Assert.InRange(rgba[0], 0.19, 0.21);
        Assert.InRange(rgba[1], 0.39, 0.41);
        Assert.InRange(rgba[2], 0.59, 0.61);
        Assert.Equal(1.0, rgba[3]);

        var dazPlan = PipelineRecipeService.CompileFromJson(json, CopilotContext.DAZ);
        Assert.True(dazPlan.IsValid);
        Assert.Single(dazPlan.Steps);
        Assert.Equal("set_surface_material", dazPlan.Steps[0].Action);

        var maxRejected = PipelineRecipeService.CompileFromJson(json, CopilotContext.Max3ds);
        Assert.False(maxRejected.IsValid);
        Assert.Contains(maxRejected.Errors, e => e.Contains("Blender", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CompileConvertModel_BuildsOrderedExportPipelineForModKitAndUnity()
    {
        var modkitJson = """
                         {
                           "tool": "convert_model",
                           "targetEngine": "modkit",
                           "target": "Hero_Dress",
                           "sourcePath": "D:/Staging/raw.fbx",
                           "exportPath": "D:/Outbox/Hero_Dress.fbx",
                           "limitWeights": 4
                         }
                         """;

        var modkitPlan = PipelineRecipeService.CompileFromJson(modkitJson, CopilotContext.Blender);
        Assert.True(modkitPlan.IsValid);
        Assert.Equal(5, modkitPlan.Steps.Count);
        Assert.Equal("import_fbx", modkitPlan.Steps[0].Action);
        Assert.Equal("cleanup_bone_suffixes", modkitPlan.Steps[1].Action);
        Assert.Equal("limit_weights_and_normalize", modkitPlan.Steps[2].Action);
        Assert.Equal("ensure_uv1_lightmap", modkitPlan.Steps[3].Action);
        Assert.Equal("export_modkit_fbx", modkitPlan.Steps[4].Action);
        Assert.Equal("D:/Outbox/Hero_Dress.fbx", modkitPlan.Steps[4].Payload["path"]);

        var unityJson = """
                        {
                          "tool": "run_recipe",
                          "recipe": "convert_model",
                          "targetEngine": "unity",
                          "exportPath": "D:/Outbox/UnityHero.fbx"
                        }
                        """;
        var unityPlan = PipelineRecipeService.CompileFromJson(unityJson, CopilotContext.Blender);
        Assert.True(unityPlan.IsValid);
        Assert.Equal("export_unity_fbx", unityPlan.Steps[^1].Action);
    }

    [Theory]
    [InlineData("{invalid json", CopilotContext.Blender)]
    [InlineData("""{"tool":"run_recipe","recipe":"unknown_recipe"}""", CopilotContext.Blender)]
    [InlineData("""{"tool":"run_recipe","recipe":"pose_to_pose","keyframes":[]}""", CopilotContext.Blender)]
    [InlineData("""{"tool":"run_recipe","recipe":"fit_clothing","target":""}""", CopilotContext.DAZ)]
    [InlineData("""{"tool":"run_recipe","recipe":"material_swap","material":"M","roughness":1.8}""", CopilotContext.Blender)]
    [InlineData("""{"tool":"run_recipe","recipe":"material_swap","material":"M","baseColor":"#XYZ"}""", CopilotContext.Blender)]
    [InlineData("""{"tool":"run_recipe","recipe":"convert_model","targetEngine":"modkit","exportPath":"D:/a.fbx","limitWeights":12}""", CopilotContext.Blender)]
    [InlineData("""{"tool":"run_recipe","recipe":"pose_to_pose","keyframes":[{"bone":"hip","rotationDeg":[0,0,0]}]}""", CopilotContext.Max3ds)]
    public void CompileFromJson_RejectsInvalidRecipesDeterministically(string json, CopilotContext context)
    {
        var plan = PipelineRecipeService.CompileFromJson(json, context);
        Assert.False(plan.IsValid);
        Assert.NotEmpty(plan.Errors);
        Assert.Empty(plan.Steps);
    }

    [Fact]
    public void ContextLoader_IncludesRecipeInstructionsWhilePreservingStructuredTools()
    {
        var docsDir = ResolveWorkspaceRootWithDocs();
        var loader = new ContextLoaderService();
        var settings = new AppSettings { WorkspaceRoot = docsDir };
        loader.Reload(settings);
        var manifest = new PipelineManifest { AssetName = "TestDress" };

        var blenderPrompt = loader.BuildCopilotSystemPrompt(CopilotContext.Blender, manifest, settings, isAgentLoopEnabled: true);
        Assert.Contains("run_recipe", blenderPrompt);
        Assert.Contains("blender_action", blenderPrompt);

        var dazPrompt = loader.BuildCopilotSystemPrompt(CopilotContext.DAZ, manifest, settings, isAgentLoopEnabled: true);
        Assert.Contains("run_recipe", dazPrompt);
        Assert.Contains("set_morphs", dazPrompt);
        Assert.Contains("load_and_fit", dazPrompt);
        Assert.Contains("pose_and_keyframe", dazPrompt);
    }

    private static string ResolveWorkspaceRootWithDocs()
    {
        var bundledDocs = Path.Combine(AppContext.BaseDirectory, "Docs");
        if (Directory.Exists(bundledDocs)) return AppContext.BaseDirectory;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Docs"))) return dir.FullName;
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Папка Docs не найдена для тестов.");
    }
}
