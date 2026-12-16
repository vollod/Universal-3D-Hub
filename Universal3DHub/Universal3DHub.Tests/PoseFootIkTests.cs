using System.Collections.Generic;
using System.IO;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class PoseFootIkTests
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
    public void CompilePoseToPose_WithPinFeet_EmitsApplyFootIkContactsAfterPoseKeys()
    {
        var json = """
                   {
                     "tool": "run_recipe",
                     "recipe": "pose_to_pose",
                     "target": "root",
                     "pinFeet": true,
                     "floorZ": 0.05,
                     "startPose": {
                       "frame": 0,
                       "bones": [
                         { "bone": "pelvis", "rotationDeg": [0, 0, 0] }
                       ]
                     },
                     "endPose": {
                       "frame": 30,
                       "bones": [
                         { "bone": "pelvis", "rotationDeg": [12, 0, 0] }
                       ]
                     }
                   }
                   """;

        var plan = PipelineRecipeService.CompileFromJson(json, CopilotContext.Blender);

        Assert.True(plan.IsValid);
        Assert.Equal(2, plan.Steps.Count);
        Assert.Equal("pose_bone_keyframe", plan.Steps[0].Action);
        Assert.Equal("apply_foot_ik_contacts", plan.Steps[1].Action);

        var ikPayload = plan.Steps[1].Payload;
        Assert.Equal("root", ikPayload["target"]);
        Assert.Equal("both", ikPayload["feet"]);
        Assert.Equal("lock_world", ikPayload["pinMode"]);
        Assert.Equal(0.05, ikPayload["floorZ"]);
        Assert.Equal(true, ikPayload["bakeToKeyframes"]);
        Assert.Equal(true, ikPayload["adjustPelvisZ"]);
        Assert.Equal(new[] { 0, 30 }, Assert.IsType<int[]>(ikPayload["frames"]));
    }

    [Fact]
    public void CompilePoseToPose_WithContactWindowsAndDenseSampleStep_PreservesContactSpecs()
    {
        var json = """
                   {
                     "tool": "pose_to_pose",
                     "target": "ZoiArmature",
                     "pinMode": "hybrid",
                     "soleOffsetZ": 0.085,
                     "denseSampleStep": 2,
                     "bakeToKeyframes": false,
                     "footContacts": [
                       { "foot": "left", "startFrame": 0, "endFrame": 15, "anchorWorld": [0.15, 0.0, 0.0], "pinXY": true, "lockRotation": true },
                       { "foot": "right", "startFrame": 15, "endFrame": 30, "floorZ": 0.02, "pinXY": true }
                     ],
                     "keyframes": [
                       { "bone": "pelvis", "frame": 0, "location": [0.0, 0.0, 0.0] },
                       { "bone": "pelvis", "frame": 15, "location": [0.0, -0.2, -0.05] },
                       { "bone": "pelvis", "frame": 30, "location": [0.0, -0.4, 0.0] }
                     ]
                   }
                   """;

        var plan = PipelineRecipeService.CompileFromJson(json, CopilotContext.Blender);

        Assert.True(plan.IsValid);
        Assert.Equal(2, plan.Steps.Count);
        Assert.Equal("apply_foot_ik_contacts", plan.Steps[1].Action);

        var ikPayload = plan.Steps[1].Payload;
        Assert.Equal("hybrid", ikPayload["pinMode"]);
        Assert.Equal(0.085, ikPayload["soleOffsetZ"]);
        Assert.Equal(2, ikPayload["denseSampleStep"]);
        Assert.Equal(false, ikPayload["bakeToKeyframes"]);
        Assert.Equal(new[] { 0, 15, 30 }, Assert.IsType<int[]>(ikPayload["frames"]));

        var contacts = Assert.IsType<List<Dictionary<string, object?>>>(ikPayload["contacts"]);
        Assert.Equal(2, contacts.Count);
        Assert.Equal("left", contacts[0]["foot"]);
        Assert.Equal(0, contacts[0]["startFrame"]);
        Assert.Equal(15, contacts[0]["endFrame"]);
        Assert.Equal(new[] { 0.15, 0.0, 0.0 }, Assert.IsType<double[]>(contacts[0]["anchorWorld"]));
        Assert.Equal("right", contacts[1]["foot"]);
        Assert.Equal(0.02, contacts[1]["floorZ"]);
    }

    [Fact]
    public void CompilePoseToPose_WhenIkDisabledOrNone_EmitsOnlyPoseKeyframeStep()
    {
        var disabledJson = """
                           {
                             "tool": "run_recipe",
                             "recipe": "pose_to_pose",
                             "footContacts": "none",
                             "keyframes": [
                               { "bone": "lowerarm_l", "frame": 0, "rotationDeg": [0, 0, 0] }
                             ]
                           }
                           """;

        var plan = PipelineRecipeService.CompileFromJson(disabledJson, CopilotContext.Blender);
        Assert.True(plan.IsValid);
        Assert.Single(plan.Steps);
        Assert.Equal("pose_bone_keyframe", plan.Steps[0].Action);
    }

    [Fact]
    public void CompilePoseToPose_OnDazStationWithFootContacts_EmitsWarningAndSkipsBlenderIkStep()
    {
        var json = """
                   {
                     "tool": "run_recipe",
                     "recipe": "pose_to_pose",
                     "target": "Genesis8Female",
                     "footContacts": "both",
                     "keyframes": [
                       { "bone": "lForearmBend", "frame": 0, "YRotate": -20 },
                       { "bone": "lForearmBend", "frame": 30, "YRotate": -50 }
                     ]
                   }
                   """;

        var plan = PipelineRecipeService.CompileFromJson(json, CopilotContext.DAZ);
        Assert.True(plan.IsValid);
        Assert.Equal(NodeType.DAZ, plan.TargetStation);
        Assert.Single(plan.Steps);
        Assert.Equal("pose_and_keyframe", plan.Steps[0].Action);
        Assert.Contains(plan.Warnings, w => w.Contains("apply_foot_ik_contacts", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("""{"tool":"run_recipe","recipe":"pose_to_pose","pinMode":"glide_forever","keyframes":[{"bone":"pelvis","frame":0,"rotationDeg":[0,0,0]}]}""")]
    [InlineData("""{"tool":"run_recipe","recipe":"pose_to_pose","footContacts":"middle_foot","keyframes":[{"bone":"pelvis","frame":0,"rotationDeg":[0,0,0]}]}""")]
    [InlineData("""{"tool":"run_recipe","recipe":"pose_to_pose","soleOffsetZ":-0.2,"keyframes":[{"bone":"pelvis","frame":0,"rotationDeg":[0,0,0]}]}""")]
    [InlineData("""{"tool":"run_recipe","recipe":"pose_to_pose","denseSampleStep":0,"pinFeet":true,"keyframes":[{"bone":"pelvis","frame":0,"rotationDeg":[0,0,0]}]}""")]
    [InlineData("""{"tool":"run_recipe","recipe":"pose_to_pose","footContacts":[{"foot":"left","anchorWorld":[1,2]}],"keyframes":[{"bone":"pelvis","frame":0,"rotationDeg":[0,0,0]}]}""")]
    public void CompilePoseToPose_RejectsInvalidFootIkOptions(string invalidJson)
    {
        var plan = PipelineRecipeService.CompileFromJson(invalidJson, CopilotContext.Blender);

        Assert.False(plan.IsValid);
        Assert.NotEmpty(plan.Errors);
    }

    [Fact]
    public void ContextLoader_DocumentsFootIkContactsInBlenderCopilotPrompt()
    {
        var settings = new AppSettings { WorkspaceRoot = ResolveWorkspaceRoot() };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var prompt = loader.BuildCopilotSystemPrompt(CopilotContext.Blender, null, settings, isAgentLoopEnabled: true);

        Assert.Contains("apply_foot_ik_contacts", prompt, StringComparison.Ordinal);
        Assert.Contains("footContacts", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void BlenderLiveAddon_ContainsApplyFootIkContactsAndMultiSkeletonChains()
    {
        var root = ResolveWorkspaceRoot();
        var addonPath = Path.Combine(root, "Scripts", "blender_live_addon.py");
        var code = File.ReadAllText(addonPath);

        Assert.Contains("apply_foot_ik_contacts", code, StringComparison.Ordinal);
        Assert.Contains("def _apply_foot_ik_contacts", code, StringComparison.Ordinal);
        Assert.Contains("thigh_l", code, StringComparison.Ordinal);
        Assert.Contains("lThighBend", code, StringComparison.Ordinal);
        Assert.Contains("LeftUpperLeg", code, StringComparison.Ordinal);
    }
}
