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

    [JsonPropertyName("primaryPairs")]
    public List<PrimaryBonePair> PrimaryPairs { get; set; } = [];

    [JsonPropertyName("toModKit")]
    public ToModKitMappingSection ToModKit { get; set; } = new();

    [JsonPropertyName("toDaz")]
    public ToDazMappingSection ToDaz { get; set; } = new();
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
