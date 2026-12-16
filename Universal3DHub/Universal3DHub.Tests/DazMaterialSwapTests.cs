using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class DazMaterialSwapTests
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
    public void BuildDazMaterialSwapPayload_NormalizesActionAndPreservesDazOptions()
    {
        var input = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["tool"] = "daz_material_swap",
            ["target"] = "Genesis8Female",
            ["targetCategory"] = "clothing",
            ["slotPattern"] = "*lace*",
            ["baseColor"] = "#2B1820",
            ["cutoutOpacity"] = 0.65,
            ["presetPath"] = "D:/DAZLibrary/Materials/BlackLace.duf"
        };

        var payload = LiveBridgeService.BuildDazMaterialSwapPayload(input);

        Assert.False(payload.ContainsKey("tool"));
        Assert.Equal("set_surface_material", payload["action"]);
        Assert.Equal("Genesis8Female", payload["target"]);
        Assert.Equal("clothing", payload["targetCategory"]);
        Assert.Equal("*lace*", payload["slotPattern"]);
        Assert.Equal("#2B1820", payload["baseColor"]);
        Assert.Equal(0.65, Assert.IsType<double>(payload["cutoutOpacity"]));
        Assert.Equal("D:/DAZLibrary/Materials/BlackLace.duf", payload["presetPath"]);
    }

    [Fact]
    public void CompileMaterialSwap_ForDazStation_EmitsSetSurfaceMaterialWithOpacityMapsAndPresetPath()
    {
        var json = """
                   {
                     "tool": "run_recipe",
                     "recipe": "material_swap",
                     "station": "daz",
                     "target": "Evening_Dress",
                     "params": {
                       "targetCategory": "clothing",
                       "slotPattern": "*lace*",
                       "preset": "silk",
                       "presetPath": "D:/DAZLibrary/Materials/SilkOverlay.duf",
                       "baseColor": "#8B1E3F",
                       "roughness": 0.25,
                       "metallic": 0.0,
                       "cutoutOpacity": 0.7,
                       "diffusePath": "D:/Tex/silk_albedo.png",
                       "normalPath": "D:/Tex/silk_normal.png",
                       "opacityPath": "D:/Tex/lace_alpha.png"
                     }
                   }
                   """;

        var plan = PipelineRecipeService.CompileFromJson(json, CopilotContext.DAZ);

        Assert.True(plan.IsValid);
        Assert.Equal(PipelineRecipeType.MaterialSwap, plan.RecipeType);
        Assert.Equal(NodeType.DAZ, plan.TargetStation);
        Assert.Single(plan.Steps);

        var step = plan.Steps[0];
        Assert.Equal(NodeType.DAZ, step.TargetStation);
        Assert.Equal("set_surface_material", step.Action);
        Assert.Equal("Evening_Dress", step.Payload["target"]);
        Assert.Equal("clothing", step.Payload["targetCategory"]);
        Assert.Equal("*lace*", step.Payload["slotPattern"]);
        Assert.Equal("silk", step.Payload["preset"]);
        Assert.Equal("D:/DAZLibrary/Materials/SilkOverlay.duf", step.Payload["presetPath"]);
        Assert.Equal(0.25, step.Payload["roughness"]);
        Assert.Equal(0.7, step.Payload["cutoutOpacity"]);
        Assert.Equal("D:/Tex/silk_albedo.png", step.Payload["diffusePath"]);
        Assert.Equal("D:/Tex/silk_normal.png", step.Payload["normalPath"]);
        Assert.Equal("D:/Tex/lace_alpha.png", step.Payload["opacityPath"]);
    }

    [Fact]
    public void CompileMaterialSwap_ForDazListSurfaces_AllowsInspectionWithoutPropertyChanges()
    {
        var json = """
                   {
                     "tool": "run_recipe",
                     "recipe": "material_swap",
                     "station": "daz",
                     "target": "Genesis8Female",
                     "params": {
                       "subAction": "list_surfaces"
                     }
                   }
                   """;

        var plan = PipelineRecipeService.CompileFromJson(json, CopilotContext.DAZ);

        Assert.True(plan.IsValid);
        Assert.Equal(NodeType.DAZ, plan.TargetStation);
        Assert.Single(plan.Steps);
        Assert.Equal("set_surface_material", plan.Steps[0].Action);
        Assert.Equal("list_surfaces", plan.Steps[0].Payload["subAction"]);
    }

    [Fact]
    public void DazLiveExec_SupportsSetSurfaceMaterialInStrictEs5WithUndoAndImageMgr()
    {
        var root = ResolveWorkspaceRoot();
        var dazScript = File.ReadAllText(Path.Combine(root, "Scripts", "daz_live_exec.dsa"));

        Assert.Contains("set_surface_material", dazScript, StringComparison.Ordinal);
        Assert.Contains("runSetSurfaceMaterialAction", dazScript, StringComparison.Ordinal);
        Assert.Contains("applyMaterialPresetDuf", dazScript, StringComparison.Ordinal);
        Assert.Contains("setMaterialTextureProp", dazScript, StringComparison.Ordinal);
        Assert.Contains("getImageMgr", dazScript, StringComparison.Ordinal);
        Assert.Contains("Cutout Opacity", dazScript, StringComparison.Ordinal);
        Assert.Contains("acceptUndo(\"Universal3DHub set_surface_material\")", dazScript, StringComparison.Ordinal);

        Assert.DoesNotMatch(new Regex(@"\b(let|const)\s+[A-Za-z_$]", RegexOptions.Compiled), dazScript);
        Assert.DoesNotContain("=>", dazScript, StringComparison.Ordinal);
        Assert.DoesNotContain('`', dazScript);
    }

    [Fact]
    public void ContextLoader_And_AiCopilotViewModel_WireDazSetSurfaceMaterialAndSkill()
    {
        var root = ResolveWorkspaceRoot();
        var settings = new AppSettings { WorkspaceRoot = root };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var prompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.DAZ,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Смени цвет поверхности платья Iray и уменьши Cutout Opacity кружева");

        Assert.Contains("set_surface_material", prompt, StringComparison.Ordinal);
        Assert.Contains("skills/creative_materials_nodes.md", prompt, StringComparison.Ordinal);

        var vmCode = File.ReadAllText(Path.Combine(root, "Universal3DHub", "Universal3DHub", "ViewModels", "AiCopilotViewModel.cs"));
        Assert.Contains("\"set_surface_material\"", vmCode, StringComparison.Ordinal);
        Assert.Contains("BuildDazMaterialSwapPayload", vmCode, StringComparison.Ordinal);
    }
}
