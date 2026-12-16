using System.Text.Json.Serialization;

namespace Universal3DHub.Models;

public sealed class BoneMappingDocument
{
    [JsonPropertyName("schemaVersion")]
    public string SchemaVersion { get; set; } = string.Empty;

    [JsonPropertyName("sourceSkeleton")]
    public string SourceSkeleton { get; set; } = string.Empty;

    [JsonPropertyName("targetSkeleton")]
    public string TargetSkeleton { get; set; } = string.Empty;

    [JsonPropertyName("sourceBoneCount")]
    public int SourceBoneCount { get; set; }

    [JsonPropertyName("targetBoneCount")]
    public int TargetBoneCount { get; set; }

    [JsonPropertyName("primaryPairs")]
    public List<PrimaryBonePair> PrimaryPairs { get; set; } = [];

    [JsonPropertyName("toModKit")]
    public ToModKitMappingSection ToModKit { get; set; } = new();

    [JsonPropertyName("toDaz")]
    public ToDazMappingSection ToDaz { get; set; } = new();

    [JsonPropertyName("profiles")]
    public Dictionary<string, BoneMappingProfile> Profiles { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("targetProfiles")]
    public Dictionary<string, TargetSkeletonProfile> TargetProfiles { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class TargetSkeletonProfile
{
    [JsonPropertyName("targetKey")]
    public string TargetKey { get; set; } = string.Empty;

    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("engine")]
    public string Engine { get; set; } = string.Empty;

    [JsonPropertyName("upAxis")]
    public string UpAxis { get; set; } = "Z";

    [JsonPropertyName("forwardAxis")]
    public string ForwardAxis { get; set; } = "-Y";

    [JsonPropertyName("unitScaleMeters")]
    public double UnitScaleMeters { get; set; } = 0.01;

    [JsonPropertyName("fbxGlobalScaleFromCm")]
    public double FbxGlobalScaleFromCm { get; set; } = 1.0;

    [JsonPropertyName("poseStandard")]
    public string PoseStandard { get; set; } = "A-Pose";

    [JsonPropertyName("rootBone")]
    public string RootBone { get; set; } = "root";

    [JsonPropertyName("maxBoneInfluencesPerVertex")]
    public int MaxBoneInfluencesPerVertex { get; set; } = 4;

    [JsonPropertyName("textureStandard")]
    public string TextureStandard { get; set; } = "UE5_ORM_DirectX";

    [JsonPropertyName("ikHelperBones")]
    public List<string> IkHelperBones { get; set; } = [];

    [JsonPropertyName("canonicalToTargetMap")]
    public Dictionary<string, string> CanonicalToTargetMap { get; set; } = new(StringComparer.Ordinal);
}

public sealed class BoneMappingProfile
{
    [JsonPropertyName("skeletonKey")]
    public string SkeletonKey { get; set; } = string.Empty;

    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("sourceSkeleton")]
    public string SourceSkeleton { get; set; } = string.Empty;

    [JsonPropertyName("targetSkeleton")]
    public string TargetSkeleton { get; set; } = string.Empty;

    [JsonPropertyName("sourceBoneCount")]
    public int SourceBoneCount { get; set; }

    [JsonPropertyName("targetBoneCount")]
    public int TargetBoneCount { get; set; }

    [JsonPropertyName("coordinateSystem")]
    public ProfileCoordinateSystemInfo CoordinateSystem { get; set; } = new();

    [JsonPropertyName("referencePoseDelta")]
    public ReferencePoseDeltaInfo ReferencePoseDelta { get; set; } = new();

    [JsonPropertyName("primaryPairs")]
    public List<PrimaryBonePair> PrimaryPairs { get; set; } = [];

    [JsonPropertyName("toModKit")]
    public ToModKitMappingSection ToModKit { get; set; } = new();

    [JsonPropertyName("toDaz")]
    public ToDazMappingSection ToDaz { get; set; } = new();
}

public sealed class ProfileCoordinateSystemInfo
{
    [JsonPropertyName("uniformHeightScaleToModKit")]
    public double UniformHeightScaleToModKit { get; set; } = 1.0;

    [JsonPropertyName("pelvisHeightScaleToModKit")]
    public double PelvisHeightScaleToModKit { get; set; } = 1.0;
}

public sealed class ReferencePoseDeltaInfo
{
    [JsonPropertyName("dazPose")]
    public string DazPose { get; set; } = string.Empty;

    [JsonPropertyName("inzoiPose")]
    public string InzoiPose { get; set; } = string.Empty;

    [JsonPropertyName("upperArmDownFromHorizontalDeg")]
    public PoseAngleDeltaInfo UpperArmDownFromHorizontalDeg { get; set; } = new();

    [JsonPropertyName("elbowForwardBendDeg")]
    public PoseAngleDeltaInfo ElbowForwardBendDeg { get; set; } = new();

    [JsonPropertyName("thighOutwardSplayDeg")]
    public PoseAngleDeltaInfo ThighOutwardSplayDeg { get; set; } = new();
}

public sealed class PoseAngleDeltaInfo
{
    [JsonPropertyName("daz")]
    public double Daz { get; set; }

    [JsonPropertyName("inzoi")]
    public double Inzoi { get; set; }

    [JsonPropertyName("deltaToModKit")]
    public double DeltaToModKit { get; set; }
}

public sealed class PrimaryBonePair
{
    [JsonPropertyName("daz")]
    public string Daz { get; set; } = string.Empty;

    [JsonPropertyName("inzoi")]
    public string Inzoi { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; set; } = string.Empty;

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;
}

public sealed class BoneWeightMergeRule
{
    [JsonPropertyName("targetBone")]
    public string TargetBone { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; set; } = string.Empty;

    [JsonPropertyName("reason")]
    public string Reason { get; set; } = string.Empty;
}

public sealed class ToModKitMappingSection
{
    [JsonPropertyName("directBoneMap")]
    public Dictionary<string, string> DirectBoneMap { get; set; } = new();

    [JsonPropertyName("weightMergeRules")]
    public Dictionary<string, BoneWeightMergeRule> WeightMergeRules { get; set; } = new();

    [JsonPropertyName("optionalStripTwistToParent")]
    public Dictionary<string, string> OptionalStripTwistToParent { get; set; } = new();

    [JsonPropertyName("optionalPreservePectoralMap")]
    public Dictionary<string, string> OptionalPreservePectoralMap { get; set; } = new();

    [JsonPropertyName("preserveZeroWeightBonesInHierarchy")]
    public List<string> PreserveZeroWeightBonesInHierarchy { get; set; } = [];

    [JsonPropertyName("maxBoneInfluencesPerVertex")]
    public int MaxBoneInfluencesPerVertex { get; set; } = 4;
}

public sealed class ToDazMappingSection
{
    [JsonPropertyName("directBoneMap")]
    public Dictionary<string, string> DirectBoneMap { get; set; } = new();

    [JsonPropertyName("weightMergeRules")]
    public Dictionary<string, BoneWeightMergeRule> WeightMergeRules { get; set; } = new();

    [JsonPropertyName("nonDeformingUtilityBones")]
    public List<string> NonDeformingUtilityBones { get; set; } = [];

    [JsonPropertyName("utilityBoneFallback")]
    public Dictionary<string, string> UtilityBoneFallback { get; set; } = new();
}
