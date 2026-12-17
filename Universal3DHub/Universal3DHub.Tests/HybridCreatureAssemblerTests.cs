using System;
using System.Collections.Generic;
using System.IO;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class HybridCreatureAssemblerTests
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
    public void BlenderOpsHybrid_ImplementsAllFourArchetypesAndProtectsFaceAndShapeKeys()
    {
        var root = ResolveWorkspaceRoot();
        var hybridPath = Path.Combine(root, "Scripts", "blender_ops_hybrid.py");
        Assert.True(File.Exists(hybridPath), "Ожидался файл Scripts/blender_ops_hybrid.py");

        var code = File.ReadAllText(hybridPath);
        Assert.Contains("def assemble_hybrid_creature(", code, StringComparison.Ordinal);
        Assert.Contains("\"centaur\"", code, StringComparison.Ordinal);
        Assert.Contains("\"fairy_winged\"", code, StringComparison.Ordinal);
        Assert.Contains("\"harpy\"", code, StringComparison.Ordinal);
        Assert.Contains("\"naga_lamia\"", code, StringComparison.Ordinal);

        Assert.Contains("_collect_face_protected_vertex_indices", code, StringComparison.Ordinal);
        Assert.Contains("_cut_mesh_preserving_shapekeys", code, StringComparison.Ordinal);
        Assert.Contains("_bridge_and_smooth_joined_seam", code, StringComparison.Ordinal);
        Assert.Contains("bridge_edge_loops", code, StringComparison.Ordinal);
        Assert.Contains("_join_hybrid_armatures", code, StringComparison.Ordinal);
        Assert.Contains("_blend_seam_weights_and_limit", code, StringComparison.Ordinal);
        Assert.Contains("_align_hybrid_to_floor", code, StringComparison.Ordinal);
        Assert.Contains("shape_keys", code, StringComparison.Ordinal);

        Assert.DoesNotContain("mesh.use_auto_smooth", code, StringComparison.Ordinal);
        Assert.DoesNotContain(".use_auto_smooth =", code, StringComparison.Ordinal);
    }

    [Fact]
    public void BlenderLiveAddon_ImportsAndDispatchesAssembleHybridCreature()
    {
        var root = ResolveWorkspaceRoot();
        var addonPath = Path.Combine(root, "Scripts", "blender_live_addon.py");
        var code = File.ReadAllText(addonPath);

        Assert.Contains("blender_ops_hybrid", code, StringComparison.Ordinal);
        Assert.Contains("assemble_hybrid_creature", code, StringComparison.Ordinal);
        Assert.Contains("transform_species_hybrid", code, StringComparison.Ordinal);
        Assert.Contains("qa_fn=_validate_scene_qa", code, StringComparison.Ordinal);
        Assert.Contains("render_fn=_render_qa_views", code, StringComparison.Ordinal);
    }

    [Fact]
    public void EnsureWorkspaceDirectories_SyncsBlenderOpsHybridScript()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"U3DH_HybridSync_{Guid.NewGuid():N}");
        try
        {
            var settings = new AppSettings { WorkspaceRoot = tempRoot };
            settings.EnsureWorkspaceDirectories();

            var syncedHybrid = Path.Combine(settings.ScriptsDirectory, "blender_ops_hybrid.py");
            var syncedAddon = Path.Combine(settings.ScriptsDirectory, "blender_live_addon.py");
            Assert.True(File.Exists(syncedHybrid), "blender_ops_hybrid.py должен синхронизироваться в ScriptsDirectory");
            Assert.True(File.Exists(syncedAddon), "blender_live_addon.py должен синхронизироваться в ScriptsDirectory");
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Theory]
    [InlineData("centaur", "centaur", "pelvis", "bridge_edge_loops")]
    [InlineData("фея", "fairy_winged", "spine_03", "attach_and_blend")]
    [InlineData("гарпия", "harpy", "pelvis", "bridge_edge_loops")]
    [InlineData("нага", "naga_lamia", "pelvis", "bridge_edge_loops")]
    public void LiveBridgeBuildAssembleHybridCreaturePayload_ResolvesProfileDefaults(
        string rawAlias,
        string expectedArchetype,
        string expectedPrimaryBone,
        string expectedSeamMethod)
    {
        var payload = LiveBridgeService.BuildAssembleHybridCreaturePayload(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["tool"] = "assemble_hybrid_creature",
            ["station"] = "blender",
            ["archetype"] = rawAlias,
            ["upperObject"] = "Genesis9_Body",
            ["lowerObject"] = "Hybrid_Part",
        });

        Assert.Equal("assemble_hybrid_creature", payload["action"]);
        Assert.Equal(expectedArchetype, payload["archetype"]);
        Assert.Equal("Genesis9_Body", payload["upperObject"]);
        Assert.Equal("Hybrid_Part", payload["lowerObject"]);
        Assert.False(payload.ContainsKey("tool"));
        Assert.False(payload.ContainsKey("station"));

        var rigJoin = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(payload["rigJoin"]);
        Assert.Equal(expectedPrimaryBone, rigJoin["primaryAttachBone"]);

        var seam = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(payload["seam"]);
        Assert.Equal(expectedSeamMethod, seam["method"]);
        Assert.Equal(true, seam["preserveFaceVertices"]);
        Assert.Equal(true, seam["preserveShapeKeys"]);
    }

    [Fact]
    public void ContextLoaderAndCopilot_SupportDirectAssembleHybridCreatureTool()
    {
        var root = ResolveWorkspaceRoot();
        var settings = new AppSettings { WorkspaceRoot = root };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var prompt = loader.BuildCopilotSystemPrompt(CopilotContext.Blender, null, settings, isAgentLoopEnabled: true);
        Assert.Contains("assemble_hybrid_creature", prompt, StringComparison.Ordinal);

        var copilotVmCode = File.ReadAllText(Path.Combine(root, "Universal3DHub", "Universal3DHub", "ViewModels", "AiCopilotViewModel.cs"));
        Assert.Contains("\"assemble_hybrid_creature\"", copilotVmCode, StringComparison.Ordinal);
        Assert.Contains("ExecuteBlenderAssembleHybridCreatureAsync", copilotVmCode, StringComparison.Ordinal);
    }
}
