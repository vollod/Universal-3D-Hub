using System;
using System.Collections.Generic;
using System.IO;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class CrossGenClothingTests
{
    private static string ResolveWorkspaceRoot()
    {
        var bundledDocs = Path.Combine(AppContext.BaseDirectory, "Docs");
        if (Directory.Exists(bundledDocs) && Directory.Exists(Path.Combine(AppContext.BaseDirectory, "Scripts")))
        {
            return AppContext.BaseDirectory;
        }

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Docs"))
                && Directory.Exists(Path.Combine(dir.FullName, "Scripts")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Корневая папка с Docs и Scripts не найдена для тестов.");
    }

    [Fact]
    public void CompileFitClothing_WithCrossGenAndPath_EmitsImportCrossGenCleanupAndLimitChain()
    {
        var json = """
                   {
                     "tool": "run_recipe",
                     "recipe": "fit_clothing",
                     "station": "blender",
                     "target": "Genesis9_Body",
                     "params": {
                       "path": "D:/Staging/G8_Coat.fbx",
                       "itemName": "G8_Coat_Mesh",
                       "crossGen": true,
                       "sourceGeneration": "G8",
                       "targetGeneration": "G9",
                       "wrapMode": "outside_surface",
                       "shrinkwrapOffset": 0.006,
                       "transferWeights": true,
                       "correctiveSmooth": true,
                       "smoothFactor": 0.65,
                       "smoothIterations": 8,
                       "limitWeights": 4,
                       "cleanupBoneSuffixes": true
                     }
                   }
                   """;

        var plan = PipelineRecipeService.CompileFromJson(json, CopilotContext.Blender);

        Assert.True(plan.IsValid);
        Assert.Equal(PipelineRecipeType.FitClothing, plan.RecipeType);
        Assert.Equal(NodeType.Blender, plan.TargetStation);
        Assert.Equal(4, plan.Steps.Count);

        Assert.Equal("import_fbx", plan.Steps[0].Action);
        Assert.Equal("fit_clothing_cross_gen", plan.Steps[1].Action);
        Assert.Equal("cleanup_bone_suffixes", plan.Steps[2].Action);
        Assert.Equal("limit_weights_and_normalize", plan.Steps[3].Action);

        var cg = plan.Steps[1].Payload;
        Assert.Equal("Genesis9_Body", cg["bodyTarget"]);
        Assert.Equal("G8_Coat_Mesh", cg["itemName"]);
        Assert.Equal("G8", cg["sourceGeneration"]);
        Assert.Equal("G9", cg["targetGeneration"]);
        Assert.Equal("OUTSIDE_SURFACE", cg["wrapMode"]);
        Assert.Equal(0.006, cg["shrinkwrapOffset"]);
        Assert.Equal(true, cg["shrinkwrap"]);
        Assert.Equal(true, cg["transferWeights"]);
        Assert.Equal(true, cg["correctiveSmooth"]);
        Assert.Equal(0.65, cg["smoothFactor"]);
        Assert.Equal(8, cg["smoothIterations"]);
        Assert.Equal(4, cg["limitWeights"]);

        Assert.Equal("G8_Coat_Mesh", plan.Steps[2].Payload["target"]);
        Assert.Equal("G8_Coat_Mesh", plan.Steps[3].Payload["target"]);
    }

    [Fact]
    public void CompileFitClothing_SceneOnlyCrossGenWithItemsArray_DoesNotRequireImportPath()
    {
        var json = """
                   {
                     "tool": "fit_clothing",
                     "station": "blender",
                     "bodyTarget": "ZoiFemale_Body",
                     "items": ["G8_Top", "G8_Skirt"],
                     "transferWeights": true,
                     "wrapMode": "above_surface",
                     "keepCorrectiveSmoothModifier": false,
                     "cleanupBoneSuffixes": false
                   }
                   """;

        var plan = PipelineRecipeService.CompileFromJson(json, CopilotContext.Blender);

        Assert.True(plan.IsValid);
        Assert.Equal(2, plan.Steps.Count);
        Assert.Equal("fit_clothing_cross_gen", plan.Steps[0].Action);
        Assert.Equal("limit_weights_and_normalize", plan.Steps[1].Action);

        var cg = plan.Steps[0].Payload;
        Assert.Equal("ZoiFemale_Body", cg["bodyTarget"]);
        Assert.Equal("ABOVE_SURFACE", cg["wrapMode"]);
        Assert.Equal(false, cg["keepCorrectiveSmoothModifier"]);
        var items = Assert.IsType<List<string>>(cg["items"]);
        Assert.Equal(new[] { "G8_Top", "G8_Skirt" }, items);
    }

    [Fact]
    public void CompileFitClothing_WithoutCrossGenOptions_PreservesLegacyThreeStepChain()
    {
        var json = """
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

        var plan = PipelineRecipeService.CompileFromJson(json, CopilotContext.Blender);

        Assert.True(plan.IsValid);
        Assert.Equal(3, plan.Steps.Count);
        Assert.Equal("import_fbx", plan.Steps[0].Action);
        Assert.Equal("cleanup_bone_suffixes", plan.Steps[1].Action);
        Assert.Equal("limit_weights_and_normalize", plan.Steps[2].Action);
    }

    [Fact]
    public void CompileFitClothing_OnDazStationWithCrossGen_EmitsWarningAndKeepsLoadAndFit()
    {
        var json = """
                   {
                     "tool": "fit_clothing",
                     "target": "Genesis9",
                     "path": "D:/DAZ/Library/People/Genesis 8 Female/Clothing/Dress.duf",
                     "crossGen": true,
                     "sourceGeneration": "G8",
                     "targetGeneration": "G9"
                   }
                   """;

        var plan = PipelineRecipeService.CompileFromJson(json, CopilotContext.DAZ);

        Assert.True(plan.IsValid);
        Assert.Equal(NodeType.DAZ, plan.TargetStation);
        Assert.Single(plan.Steps);
        Assert.Equal("load_and_fit", plan.Steps[0].Action);
        Assert.Contains(plan.Warnings, w => w.Contains("fit_clothing_cross_gen", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("""{"tool":"fit_clothing","station":"blender","target":"Body","itemName":"Jacket","wrapMode":"invalid_wrap"}""")]
    [InlineData("""{"tool":"fit_clothing","station":"blender","target":"Body","itemName":"Jacket","shrinkwrapOffset":-0.01}""")]
    [InlineData("""{"tool":"fit_clothing","station":"blender","target":"Body","itemName":"Jacket","shrinkwrapOffset":12.0}""")]
    [InlineData("""{"tool":"fit_clothing","station":"blender","target":"Body","itemName":"Jacket","smoothFactor":1.5}""")]
    [InlineData("""{"tool":"fit_clothing","station":"blender","target":"Body","itemName":"Jacket","smoothIterations":0}""")]
    [InlineData("""{"tool":"fit_clothing","station":"blender","target":"Body","items":[""],"crossGen":true}""")]
    public void CompileFitClothing_RejectsInvalidCrossGenOptions(string invalidJson)
    {
        var plan = PipelineRecipeService.CompileFromJson(invalidJson, CopilotContext.Blender);

        Assert.False(plan.IsValid);
        Assert.NotEmpty(plan.Errors);
    }

    [Fact]
    public void ContextLoader_DocumentsCrossGenClothingInBlenderCopilotPrompt()
    {
        var settings = new AppSettings { WorkspaceRoot = ResolveWorkspaceRoot() };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var prompt = loader.BuildCopilotSystemPrompt(CopilotContext.Blender, null, settings, isAgentLoopEnabled: true);

        Assert.Contains("fit_clothing_cross_gen", prompt, StringComparison.Ordinal);
        Assert.Contains("crossGen", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void BlenderLiveAddon_ContainsCrossGenClothingModifiersAndBvhMetrics()
    {
        var root = ResolveWorkspaceRoot();
        var addonPath = Path.Combine(root, "Scripts", "blender_live_addon.py");
        var code = File.ReadAllText(addonPath);

        Assert.Contains("fit_clothing_cross_gen", code, StringComparison.Ordinal);
        Assert.Contains("def _fit_clothing_cross_gen", code, StringComparison.Ordinal);
        Assert.Contains("SHRINKWRAP", code, StringComparison.Ordinal);
        Assert.Contains("DATA_TRANSFER", code, StringComparison.Ordinal);
        Assert.Contains("CORRECTIVE_SMOOTH", code, StringComparison.Ordinal);
        Assert.Contains("BVHTree", code, StringComparison.Ordinal);
        Assert.Contains("_transfer_weights_kdtree_fallback", code, StringComparison.Ordinal);
    }
}
