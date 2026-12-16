using System;
using System.Collections.Generic;
using System.IO;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class BlenderMaterialSwapTests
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
    public void BuildBlenderMaterialSwapPayload_NormalizesActionStripsToolAndInjectsJobDir()
    {
        var input = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["tool"] = "swap_material",
            ["targetCategory"] = "clothing",
            ["slotPattern"] = "*silk*",
            ["preset"] = "silk",
            ["baseColor"] = "#C93B62"
        };

        var payload = LiveBridgeService.BuildBlenderMaterialSwapPayload(input, "D:/Jobs/DressJob");
        Assert.False(payload.ContainsKey("tool"));
        Assert.Equal("material_texture_swap", payload["action"]);
        Assert.Equal("clothing", payload["targetCategory"]);
        Assert.Equal("*silk*", payload["slotPattern"]);
        Assert.Equal("silk", payload["preset"]);
        Assert.Equal("D:/Jobs/DressJob", payload["jobDir"]);

        var explicitSpecInput = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["tool"] = "material_texture_swap",
            ["material"] = "Chair_Velvet",
            ["materialsSpecPath"] = "D:/Custom/materials_spec.json"
        };

        var explicitPayload = LiveBridgeService.BuildBlenderMaterialSwapPayload(explicitSpecInput, "D:/Jobs/IgnoredJob");
        Assert.False(explicitPayload.ContainsKey("jobDir"));
        Assert.Equal("D:/Custom/materials_spec.json", explicitPayload["materialsSpecPath"]);
    }

    [Fact]
    public void CompileMaterialSwap_WithPresetsWildcardAndTextures_EmitsMaterialTextureSwapPlan()
    {
        var json = """
                   {
                     "tool": "run_recipe",
                     "recipe": "material_swap",
                     "station": "blender",
                     "target": "Chair_*",
                     "params": {
                       "targetCategory": "furniture",
                       "slotPattern": "*leather*",
                       "preset": "leather",
                       "baseColor": "#5A3320",
                       "ior": 1.48,
                       "normalStrength": 1.25,
                       "diffusePath": "D:/Tex/leather_albedo.png",
                       "roughnessPath": "D:/Tex/leather_rough.png",
                       "normalPath": "D:/Tex/leather_normal.png",
                       "aoPath": "D:/Tex/leather_ao.png",
                       "tintTexture": true
                     }
                   }
                   """;

        var plan = PipelineRecipeService.CompileFromJson(json, CopilotContext.Blender);

        Assert.True(plan.IsValid);
        Assert.Equal(PipelineRecipeType.MaterialSwap, plan.RecipeType);
        Assert.Equal(NodeType.Blender, plan.TargetStation);
        Assert.Single(plan.Steps);

        var step = plan.Steps[0];
        Assert.Equal("material_texture_swap", step.Action);
        Assert.Equal("Chair_*", step.Payload["target"]);
        Assert.Equal("furniture", step.Payload["targetCategory"]);
        Assert.Equal("*leather*", step.Payload["slotPattern"]);
        Assert.Equal("leather", step.Payload["preset"]);
        Assert.Equal(1.48, step.Payload["ior"]);
        Assert.Equal(1.25, step.Payload["normalStrength"]);
        Assert.Equal("D:/Tex/leather_albedo.png", step.Payload["diffusePath"]);
        Assert.Equal("D:/Tex/leather_rough.png", step.Payload["roughnessPath"]);
        Assert.Equal("D:/Tex/leather_normal.png", step.Payload["normalPath"]);
        Assert.Equal("D:/Tex/leather_ao.png", step.Payload["aoPath"]);
        Assert.Equal(true, step.Payload["tintTexture"]);

        var color = Assert.IsType<double[]>(step.Payload["baseColor"]);
        Assert.Equal(4, color.Length);
    }

    [Theory]
    [InlineData("""{"tool":"material_swap","station":"blender","target":"Dress","preset":"obsidian"}""")]
    [InlineData("""{"tool":"material_swap","station":"blender","target":"Dress","ior":0.5}""")]
    [InlineData("""{"tool":"material_swap","station":"blender","target":"Dress","alpha":1.5}""")]
    [InlineData("""{"tool":"material_swap","station":"blender","target":"Dress","normalStrength":-0.2}""")]
    [InlineData("""{"tool":"material_swap","station":"blender","slotIndex":-1,"baseColor":"#FFFFFF"}""")]
    public void CompileMaterialSwap_RejectsInvalidPresetIorAlphaAndNormalStrength(string invalidJson)
    {
        var plan = PipelineRecipeService.CompileFromJson(invalidJson, CopilotContext.Blender);

        Assert.False(plan.IsValid);
        Assert.NotEmpty(plan.Errors);
    }

    [Fact]
    public void BlenderLiveAddon_ContainsMaterialTextureSwapPresetsNonColorAndSpecSync()
    {
        var root = ResolveWorkspaceRoot();
        var addonPath = Path.Combine(root, "Scripts", "blender_live_addon.py");
        var code = File.ReadAllText(addonPath);

        Assert.Contains("def _material_texture_swap", code, StringComparison.Ordinal);
        Assert.Contains("_MATERIAL_PRESETS", code, StringComparison.Ordinal);
        Assert.Contains("def _bind_pbr_texture_slot", code, StringComparison.Ordinal);
        Assert.Contains("Non-Color", code, StringComparison.Ordinal);
        Assert.Contains("def _matches_wildcard_or_substring", code, StringComparison.Ordinal);
        Assert.Contains("def _auto_update_materials_spec_json", code, StringComparison.Ordinal);
        Assert.Contains("Specular IOR Level", code, StringComparison.Ordinal);
        Assert.Contains("\"material_texture_swap\"", code, StringComparison.Ordinal);
        Assert.Contains("return _material_texture_swap(payload)", code, StringComparison.Ordinal);
    }

    [Fact]
    public void ContextLoader_And_AiCopilotViewModel_WireMaterialTextureSwapAndSkills()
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
            latestUserPrompt: "Перекрась шёлковое платье в бордовый, добавь золотой блеск украшению и смени текстуру кожи дивана");

        Assert.Contains("material_texture_swap", prompt, StringComparison.Ordinal);
        Assert.Contains("skills/creative_materials_nodes.md", prompt, StringComparison.Ordinal);

        var vmCode = File.ReadAllText(Path.Combine(root, "Universal3DHub", "Universal3DHub", "ViewModels", "AiCopilotViewModel.cs"));
        Assert.Contains("\"material_texture_swap\"", vmCode, StringComparison.Ordinal);
        Assert.Contains("BuildBlenderMaterialSwapPayload", vmCode, StringComparison.Ordinal);
    }
}
