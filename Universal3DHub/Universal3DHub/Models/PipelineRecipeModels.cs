using System;
using System.Collections.Generic;

namespace Universal3DHub.Models;

public enum PipelineRecipeType
{
    PoseToPose,
    FitClothing,
    MorphByCondition,
    MaterialSwap,
    ConvertModel,
    TransformSpeciesHybrid
}

public sealed record CompiledRecipeStep(
    NodeType TargetStation,
    string Action,
    Dictionary<string, object?> Payload);

public sealed record CompiledRecipePlan(
    bool IsValid,
    PipelineRecipeType? RecipeType,
    NodeType TargetStation,
    string? Target,
    bool ValidateQa,
    bool RenderQa,
    bool RenderQaOnFail,
    string? QaFocus,
    double FloorZ,
    IReadOnlyList<CompiledRecipeStep> Steps,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings);
