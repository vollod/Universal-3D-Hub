using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.ViewModels;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class PoseToPoseAnimationTests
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
    public void BuildPoseAnimatePayloads_StripToolAndSetPoseToPoseAnimateAction()
    {
        var input = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["tool"] = "pose_to_pose_animate",
            ["target"] = "ZoiArmature",
            ["fps"] = 30,
            ["interpolation"] = "BEZIER",
            ["handleType"] = "AUTO_CLAMPED",
            ["clearRange"] = true,
            ["keepFeetOnFloor"] = true
        };

        var blenderPayload = LiveBridgeService.BuildBlenderPoseAnimatePayload(input);
        Assert.Equal("pose_to_pose_animate", blenderPayload["action"]);
        Assert.False(blenderPayload.ContainsKey("tool"));
        Assert.Equal("ZoiArmature", blenderPayload["target"]);
        Assert.Equal(30, blenderPayload["fps"]);

        var dazPayload = LiveBridgeService.BuildDazPoseAnimatePayload(input);
        Assert.Equal("pose_to_pose_animate", dazPayload["action"]);
        Assert.False(dazPayload.ContainsKey("tool"));
        Assert.Equal(true, dazPayload["keepFeetOnFloor"]);
    }

    [Fact]
    public void CompilePoseToPose_WithPosesBreakdownsHandAndFloorPin_EmitsAnimateActionForBlenderAndDaz()
    {
        var json = """
                   {
                     "tool": "run_recipe",
                     "recipe": "pose_to_pose",
                     "target": "HeroArmature",
                     "fps": 30,
                     "interpolation": "BEZIER",
                     "handleType": "AUTO_CLAMPED",
                     "clearRange": true,
                     "keepFeetOnFloor": true,
                     "floorZ": 0.0,
                     "handContacts": [
                       { "hand": "left", "startFrame": 10, "endFrame": 30, "targetObject": "Prop_Sword", "lockRotation": true }
                     ],
                     "poses": [
                       {
                         "frame": 0,
                         "label": "idle",
                         "rootLocation": [0.0, 0.0, 0.0],
                         "bones": {
                           "spine_01": [0.0, 0.0, 0.0],
                           "upperarm_l": [0.0, -10.0, 0.0]
                         }
                       },
                       {
                         "frame": 15,
                         "label": "breakdown",
                         "bones": [
                           { "bone": "spine_01", "rotationDeg": [12.0, 0.0, 0.0] }
                         ]
                       },
                       {
                         "frame": 30,
                         "label": "action_end",
                         "rootLocation": [0.0, -0.35, 0.0],
                         "bones": {
                           "spine_01": [20.0, 0.0, 0.0]
                         }
                       }
                     ]
                   }
                   """;

        var blenderPlan = PipelineRecipeService.CompileFromJson(json, CopilotContext.Blender);
        Assert.True(blenderPlan.IsValid);
        Assert.Single(blenderPlan.Steps);
        var bStep = blenderPlan.Steps[0];
        Assert.Equal("pose_to_pose_animate", bStep.Action);
        Assert.Equal(30, bStep.Payload["fps"]);
        Assert.Equal("BEZIER", bStep.Payload["interpolation"]);
        Assert.Equal("AUTO_CLAMPED", bStep.Payload["handleType"]);
        Assert.Equal(true, bStep.Payload["clearRange"]);
        Assert.Equal(true, bStep.Payload["keepFeetOnFloor"]);

        var handContacts = Assert.IsType<List<Dictionary<string, object?>>>(bStep.Payload["handContacts"]);
        Assert.Single(handContacts);
        Assert.Equal("left", handContacts[0]["hand"]);
        Assert.Equal("Prop_Sword", handContacts[0]["targetObject"]);

        var bKfs = Assert.IsType<List<Dictionary<string, object?>>>(bStep.Payload["keyframes"]);
        Assert.True(bKfs.Count >= 6);

        var dazPlan = PipelineRecipeService.CompileFromJson(json, CopilotContext.DAZ);
        Assert.True(dazPlan.IsValid);
        Assert.Single(dazPlan.Steps);
        Assert.Equal("pose_to_pose_animate", dazPlan.Steps[0].Action);
        Assert.Equal(true, dazPlan.Steps[0].Payload["keepFeetOnFloor"]);
        Assert.Contains(dazPlan.Warnings, w => w.Contains("handContacts", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("""{"tool":"run_recipe","recipe":"pose_to_pose","fps":0,"poses":[{"frame":0,"bones":{"pelvis":[0,0,0]}}]}""")]
    [InlineData("""{"tool":"run_recipe","recipe":"pose_to_pose","fps":500,"poses":[{"frame":0,"bones":{"pelvis":[0,0,0]}}]}""")]
    [InlineData("""{"tool":"run_recipe","recipe":"pose_to_pose","interpolation":"spline_magic","poses":[{"frame":0,"bones":{"pelvis":[0,0,0]}}]}""")]
    [InlineData("""{"tool":"run_recipe","recipe":"pose_to_pose","handleType":"RUBBER","poses":[{"frame":0,"bones":{"pelvis":[0,0,0]}}]}""")]
    [InlineData("""{"tool":"run_recipe","recipe":"pose_to_pose","handContacts":[{"hand":"middle_hand"}],"poses":[{"frame":0,"bones":{"pelvis":[0,0,0]}}]}""")]
    public void CompilePoseToPose_RejectsInvalidAnimateParameters(string invalidJson)
    {
        var plan = PipelineRecipeService.CompileFromJson(invalidJson, CopilotContext.Blender);

        Assert.False(plan.IsValid);
        Assert.NotEmpty(plan.Errors);
    }

    [Fact]
    public void BlenderLiveAddon_SupportsSlottedActionsAutoClampedAndHandIkPins()
    {
        var root = ResolveWorkspaceRoot();
        var addonPath = Path.Combine(root, "Scripts", "blender_live_addon.py");
        var code = File.ReadAllText(addonPath);

        Assert.Contains("def _pose_to_pose_animate", code, StringComparison.Ordinal);
        Assert.Contains("def _iter_action_fcurves", code, StringComparison.Ordinal);
        Assert.Contains("channelbags", code, StringComparison.Ordinal);
        Assert.Contains("channelbag", code, StringComparison.Ordinal);
        Assert.Contains("AUTO_CLAMPED", code, StringComparison.Ordinal);
        Assert.Contains("def _apply_hand_ik_pins", code, StringComparison.Ordinal);
        Assert.Contains("keepFeetOnFloor", code, StringComparison.Ordinal);
    }

    [Fact]
    public void DazLiveExec_SupportsPoseToPoseAnimateFloorPinAndStrictEs5()
    {
        var root = ResolveWorkspaceRoot();
        var dsaPath = Path.Combine(root, "Scripts", "daz_live_exec.dsa");
        var code = File.ReadAllText(dsaPath);

        Assert.Contains("pose_to_pose_animate", code, StringComparison.Ordinal);
        Assert.Contains("clearControlKeysInRange", code, StringComparison.Ordinal);
        Assert.Contains("applyDazControlInterpolation", code, StringComparison.Ordinal);
        Assert.Contains("keepFeetOnFloor", code, StringComparison.Ordinal);

        Assert.DoesNotMatch(new Regex(@"\b(let|const)\s+[A-Za-z_$]"), code);
        Assert.DoesNotContain("=>", code, StringComparison.Ordinal);
        Assert.DoesNotContain("`", code, StringComparison.Ordinal);
    }

    [Fact]
    public void ContextLoaderAndCopilotViewModel_WirePoseToPoseAnimateForBlenderAndDaz()
    {
        var root = ResolveWorkspaceRoot();
        var settings = new AppSettings { WorkspaceRoot = root };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var blenderPrompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Blender,
            null,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Создай плавную анимацию pose_to_pose_animate на 30 fps с keepFeetOnFloor");
        Assert.Contains("pose_to_pose_animate", blenderPrompt, StringComparison.Ordinal);
        Assert.Contains("AUTO_CLAMPED", blenderPrompt, StringComparison.Ordinal);
        Assert.Contains("channelbag(slot)", blenderPrompt, StringComparison.Ordinal);

        var dazPrompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.DAZ,
            null,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Анимируй позы TCB с удержанием стоп на полу");
        Assert.Contains("pose_to_pose_animate", dazPrompt, StringComparison.Ordinal);
        Assert.Contains("keepFeetOnFloor", dazPrompt, StringComparison.Ordinal);

        var vmPath = Path.Combine(root, "Universal3DHub", "Universal3DHub", "ViewModels", "AiCopilotViewModel.cs");
        var vmCode = File.ReadAllText(vmPath);
        Assert.Contains("\"pose_to_pose_animate\"", vmCode, StringComparison.Ordinal);
        Assert.Contains("BuildBlenderPoseAnimatePayload", vmCode, StringComparison.Ordinal);
        Assert.Contains("BuildDazPoseAnimatePayload", vmCode, StringComparison.Ordinal);
    }
}
