using System;
using System.Collections.Generic;
using System.IO;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class HybridCreatureSpecTests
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
    public void HybridCreatureProfilesJson_LoadsAllFourArchetypesAndValidatesContracts()
    {
        var root = ResolveWorkspaceRoot();
        Assert.True(File.Exists(Path.Combine(root, "Docs", "hybrid_creature_profiles.json")));
        var catalog = HybridCreatureSpecService.LoadCatalog(root);

        Assert.Equal("1.0.0", catalog.SchemaVersion);
        Assert.Equal(4, catalog.Profiles.Count);
        Assert.True(catalog.Profiles.ContainsKey("centaur"));
        Assert.True(catalog.Profiles.ContainsKey("fairy_winged"));
        Assert.True(catalog.Profiles.ContainsKey("harpy"));
        Assert.True(catalog.Profiles.ContainsKey("naga_lamia"));

        foreach (var spec in catalog.Profiles.Values)
        {
            Assert.True(HybridCreatureSpecService.ValidateSpec(spec, out var errors), string.Join("; ", errors));
            Assert.True(spec.Seam.PreserveFaceVertices);
            Assert.True(spec.Seam.PreserveShapeKeys);
            Assert.True(spec.FloorAlignment.AlignToFloorZ);
            Assert.Equal(0.0, spec.FloorAlignment.FloorZ);
        }

        var centaur = catalog.Profiles["centaur"];
        Assert.Equal("pelvis", centaur.RigJoin.PrimaryAttachBone);
        Assert.Contains("horse_head", centaur.LowerCut.DiscardBones);
        Assert.Contains("thigh_l", centaur.UpperCut.DiscardBones);

        var fairy = catalog.Profiles["fairy_winged"];
        Assert.Equal("spine_03", fairy.RigJoin.PrimaryAttachBone);
        Assert.Equal(new[] { "wing_l_1", "wing_l_2", "wing_l_3", "wing_l_4" }, fairy.RigJoin.BoneChains["wingLeft"].ToArray());
        Assert.Equal(new[] { "wing_r_1", "wing_r_2", "wing_r_3", "wing_r_4" }, fairy.RigJoin.BoneChains["wingRight"].ToArray());

        var harpy = catalog.Profiles["harpy"];
        Assert.True(harpy.FloorAlignment.AutoAdjustLegHeightToFloor);
        Assert.True(harpy.RigJoin.BoneChains.ContainsKey("talonLegLeft"));
        Assert.True(harpy.RigJoin.BoneChains.ContainsKey("wingLeft"));

        var naga = catalog.Profiles["naga_lamia"];
        Assert.Equal("pelvis", naga.RigJoin.PrimaryAttachBone);
        Assert.Equal(12, naga.RigJoin.BoneChains["serpentTail"].Count);
        Assert.Equal("tail_01", naga.RigJoin.BoneChains["serpentTail"][0]);
        Assert.Equal("tail_12", naga.RigJoin.BoneChains["serpentTail"][^1]);
    }

    [Theory]
    [InlineData("centaur", HybridArchetype.Centaur, "centaur")]
    [InlineData("Кентавр", HybridArchetype.Centaur, "centaur")]
    [InlineData("fairy_winged", HybridArchetype.FairyWinged, "fairy_winged")]
    [InlineData("фея", HybridArchetype.FairyWinged, "fairy_winged")]
    [InlineData("harpy", HybridArchetype.Harpy, "harpy")]
    [InlineData("Гарпия", HybridArchetype.Harpy, "harpy")]
    [InlineData("naga_lamia", HybridArchetype.NagaLamia, "naga_lamia")]
    [InlineData("нага", HybridArchetype.NagaLamia, "naga_lamia")]
    [InlineData("lamia", HybridArchetype.NagaLamia, "naga_lamia")]
    public void TryParseAndResolveSpec_MatchesRussianAndEnglishAliases(string raw, HybridArchetype expectedEnum, string expectedId)
    {
        Assert.True(HybridCreatureSpecService.TryParseArchetype(raw, out var parsed));
        Assert.Equal(expectedEnum, parsed);
        Assert.Equal(expectedId, HybridCreatureSpecService.ToArchetypeId(parsed));

        var catalog = HybridCreatureSpecService.LoadCatalog(ResolveWorkspaceRoot());
        Assert.True(HybridCreatureSpecService.TryResolveSpec(raw, catalog, out var spec));
        Assert.Equal(expectedId, spec.Archetype);
    }

    [Fact]
    public void PipelineRecipeService_CompilesTransformSpeciesHybridAndGuardsFaceAndDaz()
    {
        var json = """
                   {
                     "tool": "run_recipe",
                     "recipe": "transform_species_hybrid",
                     "archetype": "naga_lamia",
                     "upperObject": "Genesis9_Body",
                     "lowerObject": "Snake_Tail_Mesh",
                     "upperPath": "D:/In/Woman.fbx",
                     "lowerPath": "D:/In/Snake.fbx",
                     "floorZ": 0.0
                   }
                   """;

        var plan = PipelineRecipeService.CompileFromJson(json, CopilotContext.Blender);
        Assert.True(plan.IsValid, string.Join("; ", plan.Errors));
        Assert.Equal(PipelineRecipeType.TransformSpeciesHybrid, plan.RecipeType);
        Assert.True(plan.RenderQa);
        Assert.True(plan.ValidateQa);
        Assert.Equal(3, plan.Steps.Count);
        Assert.Equal("import_fbx", plan.Steps[0].Action);
        Assert.Equal("import_fbx", plan.Steps[1].Action);
        Assert.Equal("assemble_hybrid_creature", plan.Steps[2].Action);
        Assert.Equal("naga_lamia", plan.Steps[2].Payload["archetype"]);

        var dazRejected = PipelineRecipeService.CompileFromJson(json, CopilotContext.DAZ);
        Assert.False(dazRejected.IsValid);
        Assert.NotEmpty(dazRejected.Errors);

        var unsafeFaceJson = """
                             {
                               "tool": "run_recipe",
                               "recipe": "transform_species_hybrid",
                               "archetype": "centaur",
                               "preserveShapeKeys": false
                             }
                             """;
        var faceRejected = PipelineRecipeService.CompileFromJson(unsafeFaceJson, CopilotContext.Blender);
        Assert.False(faceRejected.IsValid);
        Assert.NotEmpty(faceRejected.Errors);

        var bridgePayload = LiveBridgeService.BuildAssembleHybridCreaturePayload(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["tool"] = "assemble_hybrid_creature",
            ["station"] = "blender",
            ["archetype"] = "harpy",
            ["upperObject"] = "Woman_Mesh"
        });
        Assert.Equal("assemble_hybrid_creature", bridgePayload["action"]);
        Assert.Equal("harpy", bridgePayload["archetype"]);
        Assert.False(bridgePayload.ContainsKey("tool"));
        Assert.False(bridgePayload.ContainsKey("station"));
    }

    [Fact]
    public void ContextLoader_LoadsHybridCreatureSkillSectionWithoutBreakingDocCounts()
    {
        var root = ResolveWorkspaceRoot();
        var settings = new AppSettings { WorkspaceRoot = root };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        Assert.Equal(21, loader.LoadedDocuments.Count);
        Assert.Equal(17, loader.LoadedDocuments.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase)));

        var prompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Blender,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Преобразуй мужчину в кентавра и женщину в нагу с сохранением Shape Keys");

        Assert.Contains("transform_species_hybrid", prompt, StringComparison.Ordinal);
        Assert.Contains("Docs/hybrid_creature_profiles.json", prompt, StringComparison.Ordinal);
        Assert.Contains("fairy_winged", prompt, StringComparison.Ordinal);
        Assert.Contains("naga_lamia", prompt, StringComparison.Ordinal);
    }
}
