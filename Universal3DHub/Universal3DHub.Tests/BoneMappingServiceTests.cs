using System.IO;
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
}
