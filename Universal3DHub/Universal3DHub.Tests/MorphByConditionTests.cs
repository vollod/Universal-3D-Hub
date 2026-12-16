using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class MorphByConditionTests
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
    public void CompileMorphByCondition_ForwardsClampingResetCategoryAndFrameToBothStations()
    {
        var json = """
                   {
                     "tool": "run_recipe",
                     "recipe": "morph_by_condition",
                     "target": "Genesis8Female",
                     "category": "Shapes",
                     "clampToLimits": true,
                     "clampMin": 0.0,
                     "clampMax": 1.0,
                     "resetOthers": true,
                     "matchBySubstring": true,
                     "frame": 18,
                     "morphs": {
                       "Athletic": 1.35,
                       "Elf_Ears": 0.85
                     }
                   }
                   """;

        var blenderPlan = PipelineRecipeService.CompileFromJson(json, CopilotContext.Blender);
        Assert.True(blenderPlan.IsValid);
        Assert.Single(blenderPlan.Steps);
        var blenderPayload = blenderPlan.Steps[0].Payload;
        Assert.Equal("set_shape_keys", blenderPlan.Steps[0].Action);
        Assert.True(Assert.IsType<bool>(blenderPayload["clampToLimits"]));
        Assert.True(Assert.IsType<bool>(blenderPayload["resetOthers"]));
        Assert.True(Assert.IsType<bool>(blenderPayload["matchBySubstring"]));
        Assert.Equal("Shapes", blenderPayload["category"]);
        Assert.Equal(18, blenderPayload["frame"]);
        Assert.Equal(0.0, blenderPayload["clampMin"]);
        Assert.Equal(1.0, blenderPayload["clampMax"]);
        var shapes = Assert.IsType<Dictionary<string, double>>(blenderPayload["shapes"]);
        Assert.Equal(1.0, shapes["Athletic"]);
        Assert.Equal(0.85, shapes["Elf_Ears"]);

        var dazPlan = PipelineRecipeService.CompileFromJson(json, CopilotContext.DAZ);
        Assert.True(dazPlan.IsValid);
        Assert.Single(dazPlan.Steps);
        var dazPayload = dazPlan.Steps[0].Payload;
        Assert.Equal("set_morphs", dazPlan.Steps[0].Action);
        Assert.True(Assert.IsType<bool>(dazPayload["clampToLimits"]));
        Assert.True(Assert.IsType<bool>(dazPayload["resetOthers"]));
        Assert.Equal("Shapes", dazPayload["category"]);
        Assert.Equal(18, dazPayload["frame"]);
    }

    [Fact]
    public void DazLiveExec_SupportsCategorySearchActiveMorphsClampAndKeyframeInEs5()
    {
        var root = ResolveWorkspaceRoot();
        var dazScript = File.ReadAllText(Path.Combine(root, "Scripts", "daz_live_exec.dsa"));

        Assert.Contains("get_active_morphs", dazScript, StringComparison.Ordinal);
        Assert.Contains("matchesCategoryPath", dazScript, StringComparison.Ordinal);
        Assert.Contains("clampToLimits", dazScript, StringComparison.Ordinal);
        Assert.Contains("resetOthers", dazScript, StringComparison.Ordinal);
        Assert.Contains("Scene.getAnimRange", dazScript, StringComparison.Ordinal);
        Assert.Contains("oProp.setValue(nTime, nVal)", dazScript, StringComparison.Ordinal);

        // Строгая проверка ES5: отсутствие let/const/стрелочных функций
        Assert.DoesNotMatch(new Regex(@"\b(let|const)\s+[A-Za-z_$]", RegexOptions.Compiled), dazScript);
        Assert.DoesNotContain("=>", dazScript, StringComparison.Ordinal);
    }

    [Fact]
    public void BlenderScripts_SupportShapeKeySearchClampingResetAndProtectAgainstDecimateRemesh()
    {
        var root = ResolveWorkspaceRoot();
        var addonCode = File.ReadAllText(Path.Combine(root, "Scripts", "blender_live_addon.py"));
        var modelingCode = File.ReadAllText(Path.Combine(root, "Scripts", "blender_ops_modeling.py"));

        Assert.Contains("search_shape_keys", addonCode, StringComparison.Ordinal);
        Assert.Contains("get_active_shape_keys", addonCode, StringComparison.Ordinal);
        Assert.Contains("_resolve_shape_key_block", addonCode, StringComparison.Ordinal);
        Assert.Contains("clampToLimits", addonCode, StringComparison.Ordinal);
        Assert.Contains("resetOthers", addonCode, StringComparison.Ordinal);
        Assert.Contains("slider_min", addonCode, StringComparison.Ordinal);
        Assert.Contains("slider_max", addonCode, StringComparison.Ordinal);
        Assert.Contains("keyframe_insert(data_path=\"value\"", addonCode, StringComparison.Ordinal);

        Assert.Contains("\"REMESH\"", modelingCode, StringComparison.Ordinal);
        Assert.Contains("\"DECIMATE\"", modelingCode, StringComparison.Ordinal);
        Assert.Contains("if has_sk and mod_type in (\"DECIMATE\", \"REMESH\")", modelingCode, StringComparison.Ordinal);
    }

    [Fact]
    public void ContextLoader_IncludesMorphInspectionToolsAndSkillForDazAndBlender()
    {
        var settings = new AppSettings { WorkspaceRoot = ResolveWorkspaceRoot() };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var dazPrompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.DAZ,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Сделай атлетическую фигуру и заостри уши без поломки грудной клетки");

        Assert.Contains("get_active_morphs", dazPrompt, StringComparison.Ordinal);
        Assert.Contains("clampToLimits", dazPrompt, StringComparison.Ordinal);
        Assert.Contains("skills/creative_morphs_shapekeys.md", dazPrompt, StringComparison.Ordinal);

        var blenderPrompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Blender,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Подбери Shape Keys для улыбки и атлетичных пропорций на кадре 15");

        Assert.Contains("search_shape_keys", blenderPrompt, StringComparison.Ordinal);
        Assert.Contains("get_active_shape_keys", blenderPrompt, StringComparison.Ordinal);
        Assert.Contains("skills/creative_morphs_shapekeys.md", blenderPrompt, StringComparison.Ordinal);
    }
}
