using System;
using System.IO;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class BlenderModelingOpsTests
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
    public void BlenderOpsModeling_ContainsAllParametricActionsAndShapeKeySafety()
    {
        var root = ResolveWorkspaceRoot();
        var opsPath = Path.Combine(root, "Scripts", "blender_ops_modeling.py");
        Assert.True(File.Exists(opsPath), "Ожидался файл Scripts/blender_ops_modeling.py");

        var code = File.ReadAllText(opsPath);

        Assert.Contains("def create_primitive_part(", code, StringComparison.Ordinal);
        Assert.Contains("def edit_mesh_bmesh(", code, StringComparison.Ordinal);
        Assert.Contains("def add_or_apply_modifier(", code, StringComparison.Ordinal);

        Assert.Contains("bezier_curve", code, StringComparison.Ordinal);
        Assert.Contains("SUBSURF", code, StringComparison.Ordinal);
        Assert.Contains("SOLIDIFY", code, StringComparison.Ordinal);
        Assert.Contains("MIRROR", code, StringComparison.Ordinal);
        Assert.Contains("BEVEL", code, StringComparison.Ordinal);
        Assert.Contains("SHRINKWRAP", code, StringComparison.Ordinal);
        Assert.Contains("BOOLEAN", code, StringComparison.Ordinal);
        Assert.Contains("DISPLACE", code, StringComparison.Ordinal);
        Assert.Contains("LATTICE", code, StringComparison.Ordinal);
        Assert.Contains("DATA_TRANSFER", code, StringComparison.Ordinal);

        Assert.Contains("shape_keys", code, StringComparison.Ordinal);
        Assert.Contains("_bake_deform_modifier_into_basis_shapekey", code, StringComparison.Ordinal);
        Assert.DoesNotContain("mesh.use_auto_smooth", code, StringComparison.Ordinal);
        Assert.DoesNotContain(".use_auto_smooth =", code, StringComparison.Ordinal);
    }

    [Fact]
    public void BlenderLiveAddon_DispatchesParametricModelingActions()
    {
        var root = ResolveWorkspaceRoot();
        var addonPath = Path.Combine(root, "Scripts", "blender_live_addon.py");
        var code = File.ReadAllText(addonPath);

        Assert.Contains("blender_ops_modeling", code, StringComparison.Ordinal);
        Assert.Contains("create_primitive_part", code, StringComparison.Ordinal);
        Assert.Contains("edit_mesh_bmesh", code, StringComparison.Ordinal);
        Assert.Contains("add_or_apply_modifier", code, StringComparison.Ordinal);
    }

    [Fact]
    public void ContextLoader_DocumentsParametricModelingActionsInBlenderPrompt()
    {
        var settings = new AppSettings { WorkspaceRoot = ResolveWorkspaceRoot() };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var prompt = loader.BuildCopilotSystemPrompt(CopilotContext.Blender, null, settings, isAgentLoopEnabled: true);

        Assert.Contains("create_primitive_part", prompt, StringComparison.Ordinal);
        Assert.Contains("edit_mesh_bmesh", prompt, StringComparison.Ordinal);
        Assert.Contains("add_or_apply_modifier", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void EnsureWorkspaceDirectories_SyncsBlenderOpsModelingScript()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"U3DH_ModelingSync_{Guid.NewGuid():N}");
        try
        {
            var settings = new AppSettings { WorkspaceRoot = tempRoot };
            settings.EnsureWorkspaceDirectories();

            var syncedOps = Path.Combine(settings.ScriptsDirectory, "blender_ops_modeling.py");
            var syncedAddon = Path.Combine(settings.ScriptsDirectory, "blender_live_addon.py");
            Assert.True(File.Exists(syncedOps), "blender_ops_modeling.py должен синхронизироваться в ScriptsDirectory");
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

    [Fact]
    public void ContextLoader_LoadsCreativeModelingBlenderSkillOnModelingPrompt()
    {
        var settings = new AppSettings { WorkspaceRoot = ResolveWorkspaceRoot() };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        Assert.Contains(loader.LoadedDocuments, d => string.Equals(d.FileName, "skills/creative_modeling_blender.md", StringComparison.OrdinalIgnoreCase));

        var prompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Blender,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Смоделируй ремень и рога через примитивы, bmesh и проверь render_qa_views");

        Assert.Contains("skills/creative_modeling_blender.md", prompt, StringComparison.Ordinal);
        Assert.Contains("render_qa_check", prompt, StringComparison.Ordinal);
        Assert.Contains("validate_scene_qa", prompt, StringComparison.Ordinal);
    }
}
