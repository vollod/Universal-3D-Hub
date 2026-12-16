using System;
using System.Collections.Generic;
using System.IO;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class BlenderLayeredClothingTests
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

    [Fact]
    public void BuildBlenderFitLayersPayload_AndRigidAttach_NormalizeActionAndStripToolKey()
    {
        var layersInput = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["tool"] = "fit_clothing_layers",
            ["bodyTarget"] = "ZoiFemale_Body",
            ["shrinkwrapOffset"] = 0.004,
            ["validateQa"] = true
        };

        var layersPayload = LiveBridgeService.BuildBlenderFitLayersPayload(layersInput);
        Assert.False(layersPayload.ContainsKey("tool"));
        Assert.Equal("fit_clothing_layers", layersPayload["action"]);
        Assert.Equal("ZoiFemale_Body", layersPayload["bodyTarget"]);

        var subRigid = LiveBridgeService.BuildBlenderFitLayersPayload(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["tool"] = "fit_clothing_layers",
            ["subAction"] = "rigid_bone_attach",
            ["object"] = "Glasses_Mesh",
            ["bone"] = "head"
        });
        Assert.Equal("rigid_bone_attach", subRigid["action"]);

        var rigidPayload = LiveBridgeService.BuildBlenderRigidBoneAttachPayload(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["tool"] = "rigid_bone_attach",
            ["object"] = "Earring_L",
            ["bone"] = "head",
            ["attachMode"] = "bone_parent"
        });
        Assert.False(rigidPayload.ContainsKey("tool"));
        Assert.Equal("rigid_bone_attach", rigidPayload["action"]);
        Assert.Equal("Earring_L", rigidPayload["object"]);
        Assert.Equal("head", rigidPayload["bone"]);
    }

    [Fact]
    public void CompileFitClothing_WithLayeredStackAndRigidJewelry_EmitsFitClothingLayersPlan()
    {
        var json = """
                   {
                     "tool": "run_recipe",
                     "recipe": "fit_clothing",
                     "station": "blender",
                     "bodyTarget": "ZoiFemale_Body",
                     "params": {
                       "path": "D:/Staging/LayeredOutfit.fbx",
                       "limitWeights": 4,
                       "layers": [
                         { "name": "Silk_Dress", "layer": "clothing", "offset": 0.005 },
                         { "name": "Lace_Bra", "layer": "underwear", "offset": 0.002 },
                         { "name": "Gold_Earrings", "layer": "jewelry", "mode": "rigid", "bone": "head", "attachMode": "bone_parent" }
                       ]
                     }
                   }
                   """;

        var plan = PipelineRecipeService.CompileFromJson(json, CopilotContext.Blender);

        Assert.True(plan.IsValid);
        Assert.True(plan.ValidateQa);
        Assert.Equal(PipelineRecipeType.FitClothing, plan.RecipeType);
        Assert.Equal(NodeType.Blender, plan.TargetStation);
        Assert.Equal(2, plan.Steps.Count);

        Assert.Equal("import_fbx", plan.Steps[0].Action);
        Assert.Equal("fit_clothing_layers", plan.Steps[1].Action);

        var layerPayload = plan.Steps[1].Payload;
        Assert.Equal("ZoiFemale_Body", layerPayload["bodyTarget"]);
        Assert.Equal(4, layerPayload["limitWeights"]);
        var layers = Assert.IsType<List<Dictionary<string, object?>>>(layerPayload["layers"]);
        Assert.Equal(3, layers.Count);
        Assert.Equal("underwear", layers[1]["layer"]);
        Assert.Equal(0.002, layers[1]["offset"]);
        Assert.Equal("rigid", layers[2]["mode"]);
        Assert.Equal("head", layers[2]["bone"]);
    }

    [Theory]
    [InlineData("""{"tool":"fit_clothing","station":"blender","target":"Body","layers":"Bra_Mesh"}""")]
    [InlineData("""{"tool":"fit_clothing","station":"blender","target":"Body","layers":[]}""")]
    [InlineData("""{"tool":"fit_clothing","station":"blender","target":"Body","layers":[""]}""")]
    [InlineData("""{"tool":"fit_clothing","station":"blender","target":"Body","layers":[{"layer":"underwear"}]}""")]
    [InlineData("""{"tool":"fit_clothing","station":"blender","target":"Body","layers":[{"name":"Dress","offset":-0.05}]}""")]
    [InlineData("""{"tool":"fit_clothing","station":"blender","target":"Body","layers":[{"name":"Glasses","mode":"morph"}]}""")]
    public void CompileFitClothing_RejectsInvalidLayersOptions(string invalidJson)
    {
        var plan = PipelineRecipeService.CompileFromJson(invalidJson, CopilotContext.Blender);

        Assert.False(plan.IsValid);
        Assert.NotEmpty(plan.Errors);
    }

    [Fact]
    public void BlenderLiveAddon_ContainsLayeredPriorityRigidAttachAndQaClippingChecks()
    {
        var root = ResolveWorkspaceRoot();
        var addonPath = Path.Combine(root, "Scripts", "blender_live_addon.py");
        var code = File.ReadAllText(addonPath);

        Assert.Contains("def _fit_clothing_layers", code, StringComparison.Ordinal);
        Assert.Contains("def _rigid_bone_attach", code, StringComparison.Ordinal);
        Assert.Contains("def _rigid_bone_attach_single", code, StringComparison.Ordinal);
        Assert.Contains("_WARDROBE_LAYER_PRIORITY", code, StringComparison.Ordinal);
        Assert.Contains("_DEFAULT_LAYER_OFFSET_M", code, StringComparison.Ordinal);
        Assert.Contains("_apply_or_bake_modifier_safe", code, StringComparison.Ordinal);
        Assert.Contains("\"OUTSIDE\"", code, StringComparison.Ordinal);
        Assert.Contains("_validate_scene_qa", code, StringComparison.Ordinal);
        Assert.Contains("parent_type = \"BONE\"", code, StringComparison.Ordinal);
    }

    [Fact]
    public void ContextLoader_And_AiCopilotViewModel_WireFitClothingLayersAndRigidBoneAttach()
    {
        var root = ResolveWorkspaceRoot();
        var settings = new AppSettings { WorkspaceRoot = root };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var prompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Blender,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Надень бельё под платье, сверху куртку и прикрепи серьги и очки без искажений");

        Assert.Contains("fit_clothing_layers", prompt, StringComparison.Ordinal);
        Assert.Contains("rigid_bone_attach", prompt, StringComparison.Ordinal);
        Assert.Contains("skills/daz_cross_gen_clothing.md", prompt, StringComparison.Ordinal);

        var vmCode = File.ReadAllText(Path.Combine(root, "Universal3DHub", "Universal3DHub", "ViewModels", "AiCopilotViewModel.cs"));
        Assert.Contains("\"fit_clothing_layers\"", vmCode, StringComparison.Ordinal);
        Assert.Contains("\"rigid_bone_attach\"", vmCode, StringComparison.Ordinal);
        Assert.Contains("BuildBlenderFitLayersPayload", vmCode, StringComparison.Ordinal);
        Assert.Contains("BuildBlenderRigidBoneAttachPayload", vmCode, StringComparison.Ordinal);
    }
}
