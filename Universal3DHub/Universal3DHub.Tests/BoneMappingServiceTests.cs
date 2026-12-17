using System.IO;
using System.Numerics;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class BoneMappingServiceTests
{
    private static string ResolveBoneMappingPath()
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "bone_mapping.json");
        if (File.Exists(bundled)) return bundled;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "bone_mapping.json");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }

        throw new FileNotFoundException("bone_mapping.json не найден для тестов.");
    }

    [Theory]
    [InlineData(SkeletonType.Genesis1Female)]
    [InlineData(SkeletonType.Genesis1Male)]
    [InlineData(SkeletonType.Genesis2Female)]
    [InlineData(SkeletonType.Genesis2Male)]
    [InlineData(SkeletonType.Genesis3Female)]
    [InlineData(SkeletonType.Genesis3Male)]
    [InlineData(SkeletonType.Genesis8Female)]
    [InlineData(SkeletonType.Genesis8Male)]
    [InlineData(SkeletonType.Genesis9)]
    public void ResolveEffectiveBoneMap_ToModKit_CoversAllGenesisGenerations(SkeletonType sourceSkeleton)
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var settings = new AppSettings();

        var map = service.ResolveEffectiveBoneMap(
            doc,
            TransferDirection.ToModKit,
            settings,
            sourceSkeleton,
            SkeletonType.InzoiBase);

        Assert.NotEmpty(map);
        Assert.Equal("pelvis", map["hip"]);
        Assert.Equal("head", map["head"]);
    }

    [Fact]
    public void ResolveEffectiveBoneMap_Ue5MannequinAndUnityHumanoid_RemapsCanonicalBones()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var settings = new AppSettings();

        var ue5Map = service.ResolveEffectiveBoneMap(
            doc,
            TransferDirection.ToModKit,
            settings,
            SkeletonType.Genesis8Female,
            SkeletonType.Ue5Mannequin);

        var unityMap = service.ResolveEffectiveBoneMap(
            doc,
            TransferDirection.ToModKit,
            settings,
            SkeletonType.Genesis8Female,
            SkeletonType.UnityHumanoid);

        Assert.Equal("pelvis", ue5Map["hip"]);
        Assert.Equal("upperarm_l", ue5Map["lShldrBend"]);
        Assert.Equal("Hips", unityMap["hip"]);
        Assert.Equal("LeftUpperArm", unityMap["lShldrBend"]);
        Assert.Equal("Head", unityMap["head"]);
    }

    [Fact]
    public void ResolveEffectiveBoneMap_RespectsTwistAndPectoralOptions()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());

        var defaultSettings = new AppSettings
        {
            ForceMergeTwistToParent = false,
            PreservePectoralBones = false
        };
        var strictSettings = new AppSettings
        {
            ForceMergeTwistToParent = true,
            PreservePectoralBones = true
        };

        var defaultMap = service.ResolveEffectiveBoneMap(doc, TransferDirection.ToModKit, defaultSettings, SkeletonType.Genesis8Female, SkeletonType.InzoiBase);
        var strictMap = service.ResolveEffectiveBoneMap(doc, TransferDirection.ToModKit, strictSettings, SkeletonType.Genesis8Female, SkeletonType.InzoiBase);

        Assert.Equal("upperarm_twist_02_l", defaultMap["lShldrTwist"]);
        Assert.Equal("upperarm_l", strictMap["lShldrTwist"]);
        Assert.Equal("spine_05", defaultMap["lPectoral"]);
        Assert.Equal("clavicle_pec_l", strictMap["lPectoral"]);
    }

    [Fact]
    public void ResolveEffectiveBoneMap_ToDaz_MapsCanonicalBackToGenesis()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var settings = new AppSettings();

        var map = service.ResolveEffectiveBoneMap(
            doc,
            TransferDirection.ToDaz,
            settings,
            SkeletonType.InzoiBase,
            SkeletonType.Genesis9);

        Assert.NotEmpty(map);
        Assert.Equal("hip", map["pelvis"]);
        Assert.Equal("head", map["head"]);
    }

    [Theory]
    [InlineData(SkeletonType.Genesis1Female)]
    [InlineData(SkeletonType.Genesis1Male)]
    [InlineData(SkeletonType.Genesis2Female)]
    [InlineData(SkeletonType.Genesis2Male)]
    [InlineData(SkeletonType.Genesis3Female)]
    [InlineData(SkeletonType.Genesis3Male)]
    [InlineData(SkeletonType.Genesis8Female)]
    [InlineData(SkeletonType.Genesis8Male)]
    [InlineData(SkeletonType.Genesis9)]
    public void ResolveEffectiveBoneMap_RootHipPelvisPair_IsReversibleAcrossAllProfiles(SkeletonType dazSkeleton)
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var settings = new AppSettings();

        Assert.Equal("hip", doc.PrimaryPairs[0].Daz);
        Assert.Equal("pelvis", doc.PrimaryPairs[0].Inzoi);
        Assert.True(doc.Profiles.TryGetValue(dazSkeleton.ToString(), out var profile));
        Assert.Equal("hip", profile.PrimaryPairs[0].Daz);
        Assert.Equal("pelvis", profile.PrimaryPairs[0].Inzoi);
        Assert.Equal("pelvis", profile.ToModKit.DirectBoneMap["hip"]);
        Assert.Equal("pelvis", profile.ToModKit.WeightMergeRules["pelvis"].TargetBone);
        Assert.Equal("hip", profile.ToDaz.DirectBoneMap["pelvis"]);
        Assert.Equal(profile.ToModKit.DirectBoneMap.Count, profile.ToDaz.DirectBoneMap.Count);

        foreach (var (dazBone, inzoiBone) in profile.ToModKit.DirectBoneMap)
        {
            Assert.True(profile.ToDaz.DirectBoneMap.TryGetValue(inzoiBone, out var reverseDaz));
            Assert.Equal(dazBone, reverseDaz);
        }

        var toModKitMap = service.ResolveEffectiveBoneMap(doc, TransferDirection.ToModKit, settings, dazSkeleton, SkeletonType.InzoiBase);
        var toDazMap = service.ResolveEffectiveBoneMap(doc, TransferDirection.ToDaz, settings, SkeletonType.InzoiBase, dazSkeleton);

        Assert.Equal("pelvis", toModKitMap["hip"]);
        Assert.Equal("pelvis", toModKitMap["pelvis"]);
        Assert.Equal("hip", toDazMap["pelvis"]);
    }

    [Fact]
    public void LoadMapping_V310_PassesExtendedContractValidation()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());

        Assert.Equal("3.1.0", doc.SchemaVersion);

        var (isValid, errors) = BoneMappingService.ValidateExtendedContract(doc);
        Assert.True(isValid, string.Join(" | ", errors));
        Assert.Empty(errors);

        Assert.Equal(2, doc.KinematicChains.ArchetypeLimbPresets["humanoid"].Count);
        Assert.Equal(4, doc.KinematicChains.ArchetypeLimbPresets["quadruped"].Count);
        Assert.Equal(4, doc.KinematicChains.ArchetypeLimbPresets["centaur"].Count);
        Assert.Equal(8, doc.KinematicChains.ArchetypeLimbPresets["arachnid"].Count);
        Assert.Empty(doc.KinematicChains.ArchetypeLimbPresets["naga"]);
    }

    [Theory]
    [InlineData(SkeletonType.Genesis1Female)]
    [InlineData(SkeletonType.Genesis1Male)]
    [InlineData(SkeletonType.Genesis2Female)]
    [InlineData(SkeletonType.Genesis2Male)]
    [InlineData(SkeletonType.Genesis3Female)]
    [InlineData(SkeletonType.Genesis3Male)]
    [InlineData(SkeletonType.Genesis8Female)]
    [InlineData(SkeletonType.Genesis8Male)]
    [InlineData(SkeletonType.Genesis9)]
    [InlineData(SkeletonType.InzoiBase)]
    [InlineData(SkeletonType.Ue5Mannequin)]
    [InlineData(SkeletonType.UnityHumanoid)]
    public void ResolveKinematicChains_PhysicsAndJcm_CoversAllSkeletonProfiles(SkeletonType skeleton)
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());

        var chains = BoneMappingService.ResolveKinematicChains(doc, skeleton);
        var physics = BoneMappingService.ResolveSecondaryPhysicsNodes(doc, skeleton);
        var jcmRules = BoneMappingService.ResolvePoseDrivenJcmRules(doc, skeleton);

        Assert.True(chains.SpineChain.Count >= 6);
        Assert.True(chains.IkLimbs.ContainsKey("left_leg"));
        Assert.True(chains.IkLimbs.ContainsKey("right_leg"));
        Assert.NotEmpty(chains.IkLimbs["left_leg"].Root);
        Assert.NotEmpty(chains.IkLimbs["left_leg"].Mid);
        Assert.NotEmpty(chains.IkLimbs["left_leg"].Effector);
        Assert.NotEmpty(chains.WingChains);
        Assert.NotEmpty(chains.TailChains);

        Assert.NotEmpty(physics.Pectorals);
        Assert.NotEmpty(physics.BreathingBones);
        Assert.NotEmpty(physics.HairBones);
        Assert.NotEmpty(physics.ClothBones);
        Assert.NotEmpty(physics.JewelryPendulums);

        Assert.True(jcmRules.Count >= 9);
        Assert.All(jcmRules, r =>
        {
            Assert.False(string.IsNullOrWhiteSpace(r.RuleId));
            Assert.False(string.IsNullOrWhiteSpace(r.BoneCanonical));
            Assert.False(string.IsNullOrWhiteSpace(r.BoneLocal));
            Assert.NotEmpty(r.MorphNamesByTarget);
        });
    }

    [Fact]
    public void MapBone_CanonicalAndStation_RoundTripsAndMatchesWildcardChains()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var settings = new AppSettings { PreservePectoralBones = true };

        Assert.Equal("lThighBend", service.MapBoneCanonicalToStation(doc, "thigh_l", SkeletonType.Genesis8Female, settings, NodeType.DAZ));
        Assert.Equal("thigh_l", service.MapBoneStationToCanonical(doc, "lThighBend", SkeletonType.Genesis8Female, settings));
        Assert.Equal("thigh_l", service.MapBoneStationToCanonical(doc, "lThighBend.001", SkeletonType.Genesis8Female, settings));

        Assert.Equal("l_thigh", service.MapBoneCanonicalToStation(doc, "thigh_l", SkeletonType.Genesis9, settings, NodeType.Blender));
        Assert.Equal("thigh_l", service.MapBoneStationToCanonical(doc, "l_thigh", SkeletonType.Genesis9, settings));

        Assert.Equal("LeftUpperLeg", service.MapBoneCanonicalToStation(doc, "thigh_l", SkeletonType.UnityHumanoid, settings, NodeType.Unity));
        Assert.Equal("thigh_l", service.MapBoneStationToCanonical(doc, "LeftUpperLeg", SkeletonType.UnityHumanoid, settings));

        Assert.Equal("lPectoral", service.MapBoneCanonicalToStation(doc, "clavicle_pec_l", SkeletonType.Genesis8Female, settings, NodeType.DAZ));
        Assert.Equal("clavicle_pec_l", service.MapBoneStationToCanonical(doc, "lPectoral", SkeletonType.Genesis8Female, settings));

        var g8Chains = BoneMappingService.ResolveKinematicChains(doc, SkeletonType.Genesis8Female);
        Assert.True(BoneMappingService.MatchesChainPattern("lWing_02", g8Chains.WingChains));
        Assert.True(BoneMappingService.MatchesChainPattern("wing_l_03", g8Chains.WingChains));
        Assert.True(BoneMappingService.MatchesChainPattern("tail_04", g8Chains.TailChains));
        Assert.False(BoneMappingService.MatchesChainPattern("head", g8Chains.TailChains));
    }

    [Theory]
    [InlineData(NodeType.DAZ)]
    [InlineData(NodeType.Blender)]
    [InlineData(NodeType.Max3ds)]
    [InlineData(NodeType.Unreal)]
    [InlineData(NodeType.Unity)]
    public void ConvertCoordinateSpaces_RoundTripsPositionsAndRotationsAcrossAllStations(NodeType station)
    {
        var canonicalPos = new Vector3(12.5f, -24.0f, 108.5f);
        var stationPos = BoneMappingService.ConvertPositionCanonicalToStation(canonicalPos, station);
        var backPos = BoneMappingService.ConvertPositionStationToCanonical(stationPos, station);

        Assert.InRange(Vector3.Distance(canonicalPos, backPos), 0.0f, 0.001f);

        if (station == NodeType.DAZ)
        {
            Assert.Equal(new Vector3(12.5f, 108.5f, 24.0f), stationPos);
        }
        else if (station == NodeType.Unity)
        {
            Assert.InRange(MathF.Abs(stationPos.X - (-0.125f)), 0.0f, 0.0001f);
            Assert.InRange(MathF.Abs(stationPos.Y - 1.085f), 0.0f, 0.0001f);
            Assert.InRange(MathF.Abs(stationPos.Z - 0.24f), 0.0f, 0.0001f);
        }

        var canonicalRot = Quaternion.Normalize(Quaternion.CreateFromYawPitchRoll(0.45f, -0.32f, 0.78f));
        var stationRot = BoneMappingService.ConvertRotationCanonicalToStation(canonicalRot, station);
        var backRot = BoneMappingService.ConvertRotationStationToCanonical(stationRot, station);

        Assert.InRange(MathF.Abs(Quaternion.Dot(canonicalRot, backRot)), 0.9999f, 1.0001f);
    }

    [Fact]
    public void ResolveMorphCandidatesForRule_PrioritizesActiveSkeletonAndClothingPatterns()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var rule = BoneMappingService.ResolvePoseDrivenJcmRules(doc, SkeletonType.Genesis8Female)
            .First(r => r.RuleId == "thigh_fwd_l");

        var sceneMorphs = new[] { "CTRLBreathing", "Skirt_ThighFwd_L_Fold", "IrrelevantMorph" };
        var g8Candidates = BoneMappingService.ResolveMorphCandidatesForRule(rule, SkeletonType.Genesis8Female, sceneMorphs);
        var g9Candidates = BoneMappingService.ResolveMorphCandidatesForRule(rule, SkeletonType.Genesis9, sceneMorphs);
        var ue5Candidates = BoneMappingService.ResolveMorphCandidatesForRule(rule, SkeletonType.Ue5Mannequin, sceneMorphs);

        Assert.Equal("pJCMThighFwd_115_L", g8Candidates[0]);
        Assert.Equal("body_bs_ThighFwd_115_L", g9Candidates[0]);
        Assert.Equal("JCM_ThighFwd_L", ue5Candidates[0]);
        Assert.Contains("Skirt_ThighFwd_L_Fold", g8Candidates);
        Assert.DoesNotContain("IrrelevantMorph", g8Candidates);
    }
}
