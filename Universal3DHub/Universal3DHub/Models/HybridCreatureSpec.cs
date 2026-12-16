using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Universal3DHub.Models;

public enum HybridArchetype
{
    Centaur,
    FairyWinged,
    Harpy,
    NagaLamia
}

public sealed class HybridCreatureCatalog
{
    [JsonPropertyName("schemaVersion")]
    public string SchemaVersion { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("profiles")]
    public Dictionary<string, HybridCreatureSpec> Profiles { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class HybridCreatureSpec
{
    [JsonPropertyName("archetype")]
    public string Archetype { get; set; } = string.Empty;

    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("aliases")]
    public List<string> Aliases { get; set; } = [];

    [JsonPropertyName("humanGenderHint")]
    public string HumanGenderHint { get; set; } = "female";

    [JsonPropertyName("upperCut")]
    public HybridCutZoneConfig UpperCut { get; set; } = new();

    [JsonPropertyName("lowerCut")]
    public HybridCutZoneConfig LowerCut { get; set; } = new();

    [JsonPropertyName("seam")]
    public HybridSeamConfig Seam { get; set; } = new();

    [JsonPropertyName("rigJoin")]
    public HybridRigJoinConfig RigJoin { get; set; } = new();

    [JsonPropertyName("floorAlignment")]
    public HybridFloorAlignmentConfig FloorAlignment { get; set; } = new();

    [JsonPropertyName("qaChecks")]
    public List<string> QaChecks { get; set; } = [];
}

public sealed class HybridCutZoneConfig
{
    [JsonPropertyName("sourceRole")]
    public string SourceRole { get; set; } = string.Empty;

    [JsonPropertyName("keepBones")]
    public List<string> KeepBones { get; set; } = [];

    [JsonPropertyName("discardBones")]
    public List<string> DiscardBones { get; set; } = [];

    [JsonPropertyName("cutPlane")]
    public string CutPlane { get; set; } = string.Empty;

    [JsonPropertyName("defaultCutZRatio")]
    public double DefaultCutZRatio { get; set; }

    [JsonPropertyName("keepAboveCut")]
    public bool KeepAboveCut { get; set; } = true;
}

public sealed class HybridSeamConfig
{
    [JsonPropertyName("upperRingZone")]
    public string UpperRingZone { get; set; } = string.Empty;

    [JsonPropertyName("lowerRingZone")]
    public string LowerRingZone { get; set; } = string.Empty;

    [JsonPropertyName("method")]
    public string Method { get; set; } = "bridge_edge_loops";

    [JsonPropertyName("smoothIterations")]
    public int SmoothIterations { get; set; } = 4;

    [JsonPropertyName("smoothBandWidthMeters")]
    public double SmoothBandWidthMeters { get; set; } = 0.05;

    [JsonPropertyName("autoScaleToMatchRing")]
    public bool AutoScaleToMatchRing { get; set; } = true;

    [JsonPropertyName("preserveFaceVertices")]
    public bool PreserveFaceVertices { get; set; } = true;

    [JsonPropertyName("preserveShapeKeys")]
    public bool PreserveShapeKeys { get; set; } = true;
}

public sealed class HybridRigJoinConfig
{
    [JsonPropertyName("primaryAttachBone")]
    public string PrimaryAttachBone { get; set; } = "pelvis";

    [JsonPropertyName("dazAttachBone")]
    public string DazAttachBone { get; set; } = "pelvis";

    [JsonPropertyName("secondaryAttachBone")]
    public string SecondaryAttachBone { get; set; } = string.Empty;

    [JsonPropertyName("transferWeightsAtSeam")]
    public bool TransferWeightsAtSeam { get; set; } = true;

    [JsonPropertyName("weightTransferRadiusMeters")]
    public double WeightTransferRadiusMeters { get; set; } = 0.06;

    [JsonPropertyName("limitWeights")]
    public int LimitWeights { get; set; } = 4;

    [JsonPropertyName("boneChains")]
    public Dictionary<string, List<string>> BoneChains { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class HybridFloorAlignmentConfig
{
    [JsonPropertyName("alignToFloorZ")]
    public bool AlignToFloorZ { get; set; } = true;

    [JsonPropertyName("floorZ")]
    public double FloorZ { get; set; } = 0.0;

    [JsonPropertyName("autoAdjustLegHeightToFloor")]
    public bool AutoAdjustLegHeightToFloor { get; set; }
}
