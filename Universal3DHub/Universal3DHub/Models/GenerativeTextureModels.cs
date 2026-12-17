using System;
using System.Collections.Generic;

namespace Universal3DHub.Models;

public enum PbrMapKind
{
    Diffuse,
    Normal,
    Roughness,
    Metallic,
    Ao,
    Mask
}

public sealed record PbrValidationIssue(
    string MapType,
    string Code,
    string Detail,
    bool IsError);

public sealed record PbrMapValidationResult(
    string FilePath,
    PbrMapKind Kind,
    int Width,
    int Height,
    bool IsPowerOfTwo,
    bool HasFlatColor,
    double MeanLuma,
    double MinLuma,
    double MaxLuma,
    double? MeanNormalZ,
    bool Passed,
    IReadOnlyList<PbrValidationIssue> Issues);

public sealed record PbrSetValidationReport(
    bool Passed,
    IReadOnlyList<PbrMapValidationResult> Maps,
    IReadOnlyList<PbrValidationIssue> Issues,
    string Summary);

public sealed class GenerativeTextureRequest
{
    public string Prompt { get; set; } = string.Empty;
    public string NegativePrompt { get; set; } = "blurry, watermark, text, logo, seams, border, vignette, shadow";
    public string AssetName { get; set; } = "Generated_Material";
    public string OutputDir { get; set; } = string.Empty;
    public int Width { get; set; } = 1024;
    public int Height { get; set; } = 1024;
    public int Steps { get; set; } = 20;
    public double CfgScale { get; set; } = 6.5;
    public long Seed { get; set; } = -1;
    public bool SeamlessTiling { get; set; } = true;
    public bool GeneratePbrMaps { get; set; } = true;
    public string MaterialHint { get; set; } = "fabric";
    public string? BackendOverride { get; set; }
    public string? SdBaseUrlOverride { get; set; }
    public string? CheckpointOrWorkflow { get; set; }
}

public sealed class GenerativeTextureResult
{
    public bool Ok { get; init; }
    public string Error { get; init; } = string.Empty;
    public string BackendUsed { get; init; } = string.Empty;
    public string? DiffusePath { get; init; }
    public string? NormalPath { get; init; }
    public string? RoughnessPath { get; init; }
    public string? MetallicPath { get; init; }
    public string? AoPath { get; init; }
    public PbrSetValidationReport? ValidationReport { get; init; }
    public IReadOnlyList<string> OutputFiles { get; init; } = [];
}
