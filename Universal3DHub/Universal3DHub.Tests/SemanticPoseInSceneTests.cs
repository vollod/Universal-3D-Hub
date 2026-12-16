using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class SemanticPoseInSceneTests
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
    public void BuildSpatialAndSemanticPosePayloads_NormalizeActionAndStripMetaKeys()
    {
        var spatialInput = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["tool"] = "spatial_inspect",
            ["station"] = "blender",
            ["query"] = "Chair",
            ["target"] = "ZoiArmature"
        };

        var spatialPayload = LiveBridgeService.BuildInspectSceneSpatialPayload(spatialInput);
        Assert.Equal("inspect_scene_spatial", spatialPayload["action"]);
        Assert.False(spatialPayload.ContainsKey("tool"));
        Assert.False(spatialPayload.ContainsKey("station"));
        Assert.Equal("Chair", spatialPayload["query"]);

        var poseInput = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["tool"] = "semantic_pose_in_scene",
            ["station"] = "daz",
            ["target"] = "Genesis8Female",
            ["mode"] = "sit_on_object",
            ["targetObject"] = "Armchair_01",
            ["floorZ"] = 0.0
        };

        var posePayload = LiveBridgeService.BuildFitPoseToSurfacePayload(poseInput);
        Assert.Equal("fit_pose_to_surface", posePayload["action"]);
        Assert.False(posePayload.ContainsKey("tool"));
        Assert.False(posePayload.ContainsKey("station"));
        Assert.Equal("sit_on_object", posePayload["mode"]);
        Assert.Equal("Armchair_01", posePayload["targetObject"]);
    }

    [Fact]
    public void BlenderLiveAddon_ContainsSpatialBboxContactZonesAndAllSemanticModes()
    {
        var root = ResolveWorkspaceRoot();
        var addonPath = Path.Combine(root, "Scripts", "blender_live_addon.py");
        var code = File.ReadAllText(addonPath);

        Assert.Contains("def _inspect_scene_spatial", code, StringComparison.Ordinal);
        Assert.Contains("def _compute_object_world_bbox", code, StringComparison.Ordinal);
        Assert.Contains("seatTopZ", code, StringComparison.Ordinal);
        Assert.Contains("def _collect_body_contact_zones", code, StringComparison.Ordinal);
        Assert.Contains("def _fit_pose_to_surface", code, StringComparison.Ordinal);
        Assert.Contains("\"sit_on_object\"", code, StringComparison.Ordinal);
        Assert.Contains("\"lie_on_object\"", code, StringComparison.Ordinal);
        Assert.Contains("\"bridge_on_floor\"", code, StringComparison.Ordinal);
        Assert.Contains("\"stand_on_surface\"", code, StringComparison.Ordinal);
        Assert.Contains("BVHTree.FromObject", code, StringComparison.Ordinal);
    }

    [Fact]
    public void DazLiveExec_SupportsSpatialInspectionAndFitPoseToSurfaceInStrictEs5()
    {
        var root = ResolveWorkspaceRoot();
        var dsaPath = Path.Combine(root, "Scripts", "daz_live_exec.dsa");
        var code = File.ReadAllText(dsaPath);

        Assert.Contains("inspect_scene_spatial", code, StringComparison.Ordinal);
        Assert.Contains("runInspectSceneSpatialAction", code, StringComparison.Ordinal);
        Assert.Contains("computeNodeWorldBBoxCm", code, StringComparison.Ordinal);
        Assert.Contains("seatTopYCm", code, StringComparison.Ordinal);
        Assert.Contains("collectDazBodyContactZones", code, StringComparison.Ordinal);
        Assert.Contains("fit_pose_to_surface", code, StringComparison.Ordinal);
        Assert.Contains("runFitPoseToSurfaceAction", code, StringComparison.Ordinal);
        Assert.Contains("sit_on_object", code, StringComparison.Ordinal);
        Assert.Contains("lie_on_object", code, StringComparison.Ordinal);
        Assert.Contains("bridge_on_floor", code, StringComparison.Ordinal);
        Assert.Contains("stand_on_surface", code, StringComparison.Ordinal);

        Assert.DoesNotMatch(new Regex(@"\b(let|const)\s+[A-Za-z_$]", RegexOptions.Compiled), code);
        Assert.DoesNotContain("=>", code, StringComparison.Ordinal);
        Assert.DoesNotContain('`', code);
    }

    [Fact]
    public void ContextLoaderAndCopilotViewModel_WireSemanticPoseInSceneForBlenderAndDaz()
    {
        var root = ResolveWorkspaceRoot();
        var settings = new AppSettings { WorkspaceRoot = root };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var blenderPrompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Blender,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Посади персонажа на стул и затем поставь на мостик на полу");

        Assert.Contains("inspect_scene_spatial", blenderPrompt, StringComparison.Ordinal);
        Assert.Contains("fit_pose_to_surface", blenderPrompt, StringComparison.Ordinal);
        Assert.Contains("sit_on_object", blenderPrompt, StringComparison.Ordinal);
        Assert.Contains("bridge_on_floor", blenderPrompt, StringComparison.Ordinal);
        Assert.Contains("contactZones", blenderPrompt, StringComparison.Ordinal);

        var dazPrompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.DAZ,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Уложи девушку на диван без проваливания");

        Assert.Contains("inspect_scene_spatial", dazPrompt, StringComparison.Ordinal);
        Assert.Contains("fit_pose_to_surface", dazPrompt, StringComparison.Ordinal);
        Assert.Contains("seatTopYCm", dazPrompt, StringComparison.Ordinal);

        var vmCode = File.ReadAllText(Path.Combine(root, "Universal3DHub", "Universal3DHub", "ViewModels", "AiCopilotViewModel.cs"));
        Assert.Contains("\"inspect_scene_spatial\"", vmCode, StringComparison.Ordinal);
        Assert.Contains("\"fit_pose_to_surface\"", vmCode, StringComparison.Ordinal);
        Assert.Contains("InspectBlenderSceneSpatialAsync", vmCode, StringComparison.Ordinal);
        Assert.Contains("InspectDazSceneSpatialAsync", vmCode, StringComparison.Ordinal);
        Assert.Contains("ExecuteBlenderFitPoseToSurfaceAsync", vmCode, StringComparison.Ordinal);
        Assert.Contains("ExecuteDazFitPoseToSurfaceAsync", vmCode, StringComparison.Ordinal);
    }
}
