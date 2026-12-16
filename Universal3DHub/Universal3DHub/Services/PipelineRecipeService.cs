using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public static class PipelineRecipeService
{
    public static bool IsRecipeToolName(string? toolName)
    {
        if (string.IsNullOrWhiteSpace(toolName))
        {
            return false;
        }

        var norm = NormalizeToken(toolName);
        return norm == "runrecipe" || TryParseRecipeType(toolName, out _);
    }

    public static bool TryParseRecipeType(string? raw, out PipelineRecipeType recipeType)
    {
        recipeType = default;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        switch (NormalizeToken(raw))
        {
            case "posetopose":
                recipeType = PipelineRecipeType.PoseToPose;
                return true;
            case "fitclothing":
                recipeType = PipelineRecipeType.FitClothing;
                return true;
            case "morphbycondition":
                recipeType = PipelineRecipeType.MorphByCondition;
                return true;
            case "materialswap":
                recipeType = PipelineRecipeType.MaterialSwap;
                return true;
            case "convertmodel":
                recipeType = PipelineRecipeType.ConvertModel;
                return true;
            case "transformspecieshybrid":
            case "assemblehybridcreature":
            case "hybridcreature":
                recipeType = PipelineRecipeType.TransformSpeciesHybrid;
                return true;
            default:
                return false;
        }
    }

    public static string ToRecipeId(PipelineRecipeType recipeType) => recipeType switch
    {
        PipelineRecipeType.PoseToPose => "pose_to_pose",
        PipelineRecipeType.FitClothing => "fit_clothing",
        PipelineRecipeType.MorphByCondition => "morph_by_condition",
        PipelineRecipeType.MaterialSwap => "material_swap",
        PipelineRecipeType.ConvertModel => "convert_model",
        PipelineRecipeType.TransformSpeciesHybrid => "transform_species_hybrid",
        _ => recipeType.ToString()
    };

    public static CompiledRecipePlan CompileFromJson(string rawJson, CopilotContext activeContext)
    {
        var errors = new List<string>();
        var warnings = new List<string>();
        var fallbackStation = activeContext == CopilotContext.DAZ ? NodeType.DAZ : NodeType.Blender;

        if (string.IsNullOrWhiteSpace(rawJson))
        {
            errors.Add("Пустой JSON-рецепт.");
            return InvalidPlan(null, fallbackStation, errors, warnings);
        }

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(rawJson);
        }
        catch (JsonException ex)
        {
            errors.Add($"Некорректный JSON рецепта: {ex.Message}");
            return InvalidPlan(null, fallbackStation, errors, warnings);
        }

        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                errors.Add("Корень JSON-рецепта должен быть объектом.");
                return InvalidPlan(null, fallbackStation, errors, warnings);
            }

            var root = doc.RootElement;
            var hasParamsObj = root.TryGetProperty("params", out var paramsElement) && paramsElement.ValueKind == JsonValueKind.Object;

            var toolName = GetString(root, hasParamsObj ? paramsElement : default, "tool");
            var recipeName = GetString(root, hasParamsObj ? paramsElement : default, "recipe");
            if (string.IsNullOrWhiteSpace(recipeName) && !string.IsNullOrWhiteSpace(toolName) && !string.Equals(NormalizeToken(toolName), "runrecipe", StringComparison.Ordinal))
            {
                recipeName = toolName;
            }

            if (!TryParseRecipeType(recipeName, out var recipeType))
            {
                errors.Add($"Неизвестный или отсутствующий тип рецепта '{recipeName}'. Допустимые: pose_to_pose, fit_clothing, morph_by_condition, material_swap, convert_model.");
                return InvalidPlan(null, fallbackStation, errors, warnings);
            }

            var stationRaw = GetString(root, hasParamsObj ? paramsElement : default, "station");
            if (!TryResolveTargetStation(stationRaw, activeContext, out var targetStation, out var stationError))
            {
                errors.Add(stationError);
                return InvalidPlan(recipeType, fallbackStation, errors, warnings);
            }

            var target = GetString(root, hasParamsObj ? paramsElement : default, "target");
            var validateQa = GetBool(root, hasParamsObj ? paramsElement : default, "validateQa", defaultValue: true);
            var renderQa = GetBool(root, hasParamsObj ? paramsElement : default, "renderQa", defaultValue: recipeType == PipelineRecipeType.TransformSpeciesHybrid);
            var renderQaOnFail = GetBool(root, hasParamsObj ? paramsElement : default, "renderQaOnFail", defaultValue: true);
            var qaFocus = GetString(root, hasParamsObj ? paramsElement : default, "focus")
                ?? GetString(root, hasParamsObj ? paramsElement : default, "qaFocus");
            var floorZ = GetDouble(root, hasParamsObj ? paramsElement : default, "floorZ") ?? 0.0;
            if (!double.IsFinite(floorZ))
            {
                errors.Add("Параметр floorZ должен быть конечным числом.");
                return InvalidPlan(recipeType, targetStation, errors, warnings);
            }

            var steps = new List<CompiledRecipeStep>();
            switch (recipeType)
            {
                case PipelineRecipeType.PoseToPose:
                    CompilePoseToPose(root, hasParamsObj ? paramsElement : default, targetStation, target, floorZ, steps, errors, warnings);
                    break;
                case PipelineRecipeType.FitClothing:
                    CompileFitClothing(root, hasParamsObj ? paramsElement : default, targetStation, target, steps, errors, warnings);
                    break;
                case PipelineRecipeType.MorphByCondition:
                    CompileMorphByCondition(root, hasParamsObj ? paramsElement : default, targetStation, target, steps, errors, warnings);
                    break;
                case PipelineRecipeType.MaterialSwap:
                    CompileMaterialSwap(root, hasParamsObj ? paramsElement : default, targetStation, target, steps, errors);
                    break;
                case PipelineRecipeType.ConvertModel:
                    CompileConvertModel(root, hasParamsObj ? paramsElement : default, targetStation, target, steps, errors);
                    break;
                case PipelineRecipeType.TransformSpeciesHybrid:
                    CompileTransformSpeciesHybrid(root, hasParamsObj ? paramsElement : default, targetStation, target, floorZ, steps, errors);
                    break;
            }

            if (errors.Count == 0 && steps.Count == 0)
            {
                errors.Add($"Рецепт '{ToRecipeId(recipeType)}' не сгенерировал ни одного шага.");
            }

            return new CompiledRecipePlan(
                IsValid: errors.Count == 0,
                RecipeType: recipeType,
                TargetStation: targetStation,
                Target: string.IsNullOrWhiteSpace(target) ? null : target.Trim(),
                ValidateQa: validateQa,
                RenderQa: renderQa,
                RenderQaOnFail: renderQaOnFail,
                QaFocus: string.IsNullOrWhiteSpace(qaFocus) ? null : qaFocus.Trim(),
                FloorZ: floorZ,
                Steps: steps,
                Errors: errors,
                Warnings: warnings);
        }
    }

    private static void CompilePoseToPose(
        JsonElement root,
        JsonElement paramsObj,
        NodeType station,
        string? target,
        double floorZ,
        List<CompiledRecipeStep> steps,
        List<string> errors,
        List<string> warnings)
    {
        var compiledKeyframes = new List<Dictionary<string, object?>>();
        var collectedHandContacts = new List<Dictionary<string, object?>>();
        var collectedPoseFootContacts = new List<Dictionary<string, object?>>();

        var hasPoses = TryGetProperty(root, paramsObj, "poses", out var posesEl);
        var hasFrames = TryGetProperty(root, paramsObj, "frames", out var framesEl);
        var hasKeyframes = TryGetProperty(root, paramsObj, "keyframes", out var kfEl);

        if (hasPoses)
        {
            if (posesEl.ValueKind != JsonValueKind.Array)
            {
                errors.Add("Поле poses в pose_to_pose должно быть массивом объектов поз.");
            }
            else
            {
                ExpandPoseSequence(posesEl, "poses", station, compiledKeyframes, collectedHandContacts, collectedPoseFootContacts, errors);
            }
        }
        else if (hasFrames)
        {
            if (framesEl.ValueKind != JsonValueKind.Array)
            {
                errors.Add("Поле frames в pose_to_pose должно быть массивом кадров/поз.");
            }
            else
            {
                ExpandPoseSequence(framesEl, "frames", station, compiledKeyframes, collectedHandContacts, collectedPoseFootContacts, errors);
            }
        }
        else if (hasKeyframes && kfEl.ValueKind == JsonValueKind.Array)
        {
            var i = 0;
            foreach (var item in kfEl.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    errors.Add($"keyframes[{i}] должен быть JSON-объектом.");
                    i++;
                    continue;
                }

                AddCompiledKeyframe(item, $"keyframes[{i}]", defaultFrame: 0, station, compiledKeyframes, errors);
                i++;
            }
        }
        else
        {
            ExpandPoseBlock(root, paramsObj, "startPose", defaultFrame: 0, station, compiledKeyframes, collectedHandContacts, collectedPoseFootContacts, errors);
            ExpandPoseBlock(root, paramsObj, "endPose", defaultFrame: 30, station, compiledKeyframes, collectedHandContacts, collectedPoseFootContacts, errors);
        }

        if (compiledKeyframes.Count == 0 && errors.Count == 0)
        {
            errors.Add("Рецепт pose_to_pose требует непустой массив poses, frames, keyframes или объекты startPose / endPose.");
        }

        int? fps = null;
        var hasFps = TryGetProperty(root, paramsObj, "fps", out var fpsEl);
        if (hasFps)
        {
            if (fpsEl.ValueKind != JsonValueKind.Number || !fpsEl.TryGetInt32(out var parsedFps) || parsedFps is < 1 or > 240)
            {
                errors.Add("Параметр fps в pose_to_pose должен быть целым числом в диапазоне 1..240.");
            }
            else
            {
                fps = parsedFps;
            }
        }

        string? interpolation = null;
        var hasInterpolation = TryGetProperty(root, paramsObj, "interpolation", out var interpEl);
        if (hasInterpolation)
        {
            if (interpEl.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(interpEl.GetString()))
            {
                errors.Add("Параметр interpolation в pose_to_pose должен быть строкой (BEZIER, LINEAR, CONSTANT, TCB).");
            }
            else
            {
                interpolation = NormalizePoseInterpolation(interpEl.GetString()!, errors);
            }
        }

        string? handleType = null;
        var hasHandleType = TryGetProperty(root, paramsObj, "handleType", out var handleEl);
        if (hasHandleType)
        {
            if (handleEl.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(handleEl.GetString()))
            {
                errors.Add("Параметр handleType в pose_to_pose должен быть строкой (AUTO_CLAMPED, AUTO, ALIGNED, FREE, VECTOR).");
            }
            else
            {
                handleType = NormalizePoseHandleType(handleEl.GetString()!, errors);
            }
        }

        var hasClearRange = TryGetProperty(root, paramsObj, "clearRange", out var crEl)
            || TryGetProperty(root, paramsObj, "resetRange", out crEl);
        var clearRange = false;
        if (hasClearRange)
        {
            if (crEl.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                clearRange = crEl.GetBoolean();
            }
            else
            {
                errors.Add("Параметр clearRange / resetRange в pose_to_pose должен быть boolean.");
            }
        }

        var hasKeepFeetOnFloor = TryGetProperty(root, paramsObj, "keepFeetOnFloor", out var kffEl);
        var keepFeetOnFloor = false;
        if (hasKeepFeetOnFloor)
        {
            if (kffEl.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                keepFeetOnFloor = kffEl.GetBoolean();
            }
            else
            {
                errors.Add("Параметр keepFeetOnFloor в pose_to_pose должен быть boolean.");
            }
        }

        var hasHandContacts = TryParseHandContacts(root, paramsObj, collectedHandContacts, errors);
        var ikPayload = TryBuildPoseFootIkPayload(root, paramsObj, target, floorZ, compiledKeyframes, errors);

        if (collectedPoseFootContacts.Count > 0)
        {
            ikPayload ??= new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["action"] = "apply_foot_ik_contacts",
                ["feet"] = "both",
                ["pinMode"] = "hybrid",
                ["floorZ"] = floorZ,
                ["adjustPelvisZ"] = true,
                ["lockRotation"] = true,
                ["bakeToKeyframes"] = true,
                ["frames"] = compiledKeyframes
                    .Select(kf => kf.TryGetValue("frame", out var fv) && fv is int fi ? fi : 0)
                    .Distinct()
                    .OrderBy(f => f)
                    .ToArray()
            };

            if (ikPayload.TryGetValue("contacts", out var existingContactsObj) && existingContactsObj is List<Dictionary<string, object?>> existingContacts)
            {
                existingContacts.AddRange(collectedPoseFootContacts);
            }
            else
            {
                ikPayload["contacts"] = collectedPoseFootContacts;
            }
        }

        if (errors.Count > 0)
        {
            return;
        }

        var useAnimateAction = hasPoses
            || hasFrames
            || hasFps
            || hasInterpolation
            || hasHandleType
            || hasClearRange
            || hasKeepFeetOnFloor
            || hasHandContacts
            || collectedHandContacts.Count > 0
            || collectedPoseFootContacts.Count > 0;

        var primaryAction = useAnimateAction
            ? "pose_to_pose_animate"
            : (station == NodeType.Blender ? "pose_bone_keyframe" : "pose_and_keyframe");

        var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["action"] = primaryAction,
            ["keyframes"] = compiledKeyframes
        };

        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target.Trim();
        }

        if (useAnimateAction)
        {
            payload["fps"] = fps ?? 30;
            if (!string.IsNullOrWhiteSpace(interpolation))
            {
                payload["interpolation"] = interpolation;
            }
            else if (station == NodeType.Blender)
            {
                payload["interpolation"] = "BEZIER";
            }

            if (station == NodeType.Blender)
            {
                payload["handleType"] = handleType ?? "AUTO_CLAMPED";
            }

            if (hasClearRange)
            {
                payload["clearRange"] = clearRange;
            }

            if (hasKeepFeetOnFloor)
            {
                payload["keepFeetOnFloor"] = keepFeetOnFloor;
                payload["floorZ"] = floorZ;
            }

            if (collectedHandContacts.Count > 0)
            {
                if (station == NodeType.Blender)
                {
                    payload["handContacts"] = collectedHandContacts;
                }
                else
                {
                    warnings.Add("IK-пиннинг рук (handContacts) поддерживается на станции Blender (pose_to_pose_animate); для DAZ сгенерированы ключевые кадры.");
                }
            }

            if (ikPayload is not null)
            {
                if (station == NodeType.Blender)
                {
                    payload["pinMode"] = ikPayload.GetValueOrDefault("pinMode");
                    payload["floorZ"] = ikPayload.GetValueOrDefault("floorZ") ?? floorZ;
                    payload["adjustPelvisZ"] = ikPayload.GetValueOrDefault("adjustPelvisZ");
                    payload["lockRotation"] = ikPayload.GetValueOrDefault("lockRotation");
                    payload["bakeToKeyframes"] = ikPayload.GetValueOrDefault("bakeToKeyframes");
                    if (ikPayload.TryGetValue("feet", out var feetVal) && feetVal is not null)
                    {
                        payload["pinFeet"] = feetVal;
                    }
                    if (ikPayload.TryGetValue("soleOffsetZ", out var soVal) && soVal is not null)
                    {
                        payload["soleOffsetZ"] = soVal;
                    }
                    if (ikPayload.TryGetValue("denseSampleStep", out var dsVal) && dsVal is not null)
                    {
                        payload["denseSampleStep"] = dsVal;
                    }
                    if (ikPayload.TryGetValue("contacts", out var fcVal) && fcVal is not null)
                    {
                        payload["footContacts"] = fcVal;
                    }
                }
                else
                {
                    warnings.Add("IK/контакты стоп в pose_to_pose поддерживаются на станции Blender (apply_foot_ik_contacts); для DAZ сгенерированы только ключевые кадры.");
                }
            }

            steps.Add(new CompiledRecipeStep(station, primaryAction, payload));
            return;
        }

        steps.Add(new CompiledRecipeStep(station, primaryAction, payload));

        if (ikPayload is not null)
        {
            if (station == NodeType.Blender)
            {
                steps.Add(new CompiledRecipeStep(
                    NodeType.Blender,
                    "apply_foot_ik_contacts",
                    ikPayload));
            }
            else
            {
                warnings.Add("IK/контакты стоп в pose_to_pose поддерживаются на станции Blender (apply_foot_ik_contacts); для DAZ сгенерированы только ключевые кадры.");
            }
        }
    }

    private static string? NormalizePoseInterpolation(string raw, List<string> errors)
    {
        switch (NormalizeToken(raw))
        {
            case "bezier":
                return "BEZIER";
            case "linear":
                return "LINEAR";
            case "constant":
            case "stepped":
                return "CONSTANT";
            case "tcb":
                return "TCB";
            default:
                errors.Add($"Недопустимый параметр interpolation='{raw}'. Доступны: BEZIER, LINEAR, CONSTANT, TCB.");
                return null;
        }
    }

    private static string? NormalizePoseHandleType(string raw, List<string> errors)
    {
        switch (NormalizeToken(raw))
        {
            case "autoclamped":
                return "AUTO_CLAMPED";
            case "auto":
                return "AUTO";
            case "aligned":
                return "ALIGNED";
            case "free":
                return "FREE";
            case "vector":
                return "VECTOR";
            default:
                errors.Add($"Недопустимый параметр handleType='{raw}'. Доступны: AUTO_CLAMPED, AUTO, ALIGNED, FREE, VECTOR.");
                return null;
        }
    }

    private static bool TryParseHandContacts(
        JsonElement root,
        JsonElement paramsObj,
        List<Dictionary<string, object?>> output,
        List<string> errors)
    {
        var hasHandContacts = TryGetProperty(root, paramsObj, "handContacts", out var hcEl);
        var hasPinHands = TryGetProperty(root, paramsObj, "pinHands", out var phEl);
        if (!hasHandContacts && !hasPinHands)
        {
            return false;
        }

        if (hasHandContacts)
        {
            if (hcEl.ValueKind == JsonValueKind.False)
            {
                return false;
            }
            if (hcEl.ValueKind == JsonValueKind.True)
            {
                output.Add(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["hand"] = "both" });
            }
            else if (hcEl.ValueKind == JsonValueKind.String)
            {
                var side = NormalizeHandSelection(hcEl.GetString(), "handContacts", errors);
                if (side is not null && side != "none")
                {
                    output.Add(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["hand"] = side });
                }
            }
            else if (hcEl.ValueKind == JsonValueKind.Array)
            {
                ParseHandContactList(hcEl, "handContacts", output, errors);
            }
            else
            {
                errors.Add("Поле handContacts должно быть массивом контактов рук, строкой (both/left/right/none) или boolean.");
            }
        }

        if (hasPinHands)
        {
            if (phEl.ValueKind == JsonValueKind.True)
            {
                if (output.Count == 0)
                {
                    output.Add(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["hand"] = "both" });
                }
            }
            else if (phEl.ValueKind == JsonValueKind.String)
            {
                var side = NormalizeHandSelection(phEl.GetString(), "pinHands", errors);
                if (side is not null && side != "none" && output.Count == 0)
                {
                    output.Add(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["hand"] = side });
                }
            }
            else if (phEl.ValueKind != JsonValueKind.False)
            {
                errors.Add("Поле pinHands должно быть boolean или строкой (both/left/right/none).");
            }
        }

        return true;
    }

    private static void ParseHandContactList(
        JsonElement arrEl,
        string label,
        List<Dictionary<string, object?>> output,
        List<string> errors)
    {
        var idx = 0;
        foreach (var item in arrEl.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                errors.Add($"{label}[{idx}] должен быть JSON-объектом.");
                idx++;
                continue;
            }

            var handRaw = item.TryGetProperty("hand", out var hProp) && hProp.ValueKind == JsonValueKind.String
                ? hProp.GetString()
                : "both";
            var handNorm = NormalizeHandSelection(handRaw, $"{label}[{idx}].hand", errors);
            if (handNorm is null || handNorm == "none")
            {
                idx++;
                continue;
            }

            var entry = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["hand"] = handNorm
            };

            if (item.TryGetProperty("frame", out var frProp))
            {
                if (frProp.ValueKind != JsonValueKind.Number || !frProp.TryGetInt32(out var frVal) || frVal < 0)
                {
                    errors.Add($"{label}[{idx}].frame должен быть целым числом >= 0.");
                    idx++;
                    continue;
                }
                entry["frame"] = frVal;
            }

            if (item.TryGetProperty("startFrame", out var sfProp))
            {
                if (sfProp.ValueKind != JsonValueKind.Number || !sfProp.TryGetInt32(out var sfVal) || sfVal < 0)
                {
                    errors.Add($"{label}[{idx}].startFrame должен быть целым числом >= 0.");
                    idx++;
                    continue;
                }
                entry["startFrame"] = sfVal;
            }

            if (item.TryGetProperty("endFrame", out var efProp))
            {
                if (efProp.ValueKind != JsonValueKind.Number || !efProp.TryGetInt32(out var efVal) || efVal < 0)
                {
                    errors.Add($"{label}[{idx}].endFrame должен быть целым числом >= 0.");
                    idx++;
                    continue;
                }
                entry["endFrame"] = efVal;
            }

            if (item.TryGetProperty("targetObject", out var toProp) && toProp.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(toProp.GetString()))
            {
                entry["targetObject"] = toProp.GetString()!.Trim();
            }

            if (item.TryGetProperty("anchorWorld", out var awProp))
            {
                if (!TryParseVector3(awProp, $"{label}[{idx}].anchorWorld", out var awVec, out var vecErr))
                {
                    errors.Add(vecErr);
                    idx++;
                    continue;
                }
                entry["anchorWorld"] = awVec;
            }

            if (item.TryGetProperty("lockRotation", out var lrProp) && lrProp.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                entry["lockRotation"] = lrProp.GetBoolean();
            }

            output.Add(entry);
            idx++;
        }
    }

    private static string? NormalizeHandSelection(string? raw, string label, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "both";
        }

        switch (NormalizeToken(raw))
        {
            case "both":
            case "all":
                return "both";
            case "left":
            case "l":
                return "left";
            case "right":
            case "r":
                return "right";
            case "none":
            case "off":
                return "none";
            default:
                errors.Add($"Недопустимое значение {label}='{raw}'. Доступны: both, left, right, none.");
                return null;
        }
    }

    private static Dictionary<string, object?>? TryBuildPoseFootIkPayload(
        JsonElement root,
        JsonElement paramsObj,
        string? target,
        double floorZ,
        IReadOnlyList<Dictionary<string, object?>> compiledKeyframes,
        List<string> errors)
    {
        var hasIkObj = TryGetProperty(root, paramsObj, "ik", out var ikEl);
        var hasFootContacts = TryGetProperty(root, paramsObj, "footContacts", out var fcEl);
        var hasPinFeet = TryGetProperty(root, paramsObj, "pinFeet", out var pfEl);
        var hasGroundFeet = TryGetProperty(root, paramsObj, "groundFeet", out var gfEl);
        var hasPinMode = TryGetProperty(root, paramsObj, "pinMode", out var pmEl);
        var hasSoleOffset = TryGetProperty(root, paramsObj, "soleOffsetZ", out var soEl);

        if (!hasIkObj && !hasFootContacts && !hasPinFeet && !hasGroundFeet && !hasPinMode && !hasSoleOffset)
        {
            return null;
        }

        JsonElement ikObj = default;
        if (hasIkObj)
        {
            if (ikEl.ValueKind == JsonValueKind.False)
            {
                return null;
            }
            if (ikEl.ValueKind == JsonValueKind.Object)
            {
                ikObj = ikEl;
            }
            else if (ikEl.ValueKind != JsonValueKind.True)
            {
                errors.Add("Поле ik в pose_to_pose должно быть boolean или объектом параметров IK.");
                return null;
            }
        }

        string? feetMode = null;
        string? inferredPinMode = null;
        var parsedContacts = new List<Dictionary<string, object?>>();

        if (hasFootContacts)
        {
            if (fcEl.ValueKind == JsonValueKind.False)
            {
                feetMode = "none";
            }
            else if (fcEl.ValueKind == JsonValueKind.True)
            {
                feetMode = "both";
            }
            else if (fcEl.ValueKind == JsonValueKind.String)
            {
                feetMode = NormalizeFootSelection(fcEl.GetString(), "footContacts", errors);
            }
            else if (fcEl.ValueKind == JsonValueKind.Array)
            {
                feetMode = "both";
                ParseContactList(fcEl, "footContacts", parsedContacts, errors);
            }
            else
            {
                errors.Add("Поле footContacts должно быть boolean, строкой (both/left/right/none) или массивом контактов.");
            }
        }

        if (hasPinFeet)
        {
            if (pfEl.ValueKind == JsonValueKind.False)
            {
                feetMode ??= "none";
            }
            else if (pfEl.ValueKind == JsonValueKind.True)
            {
                feetMode ??= "both";
                inferredPinMode ??= "lock_world";
            }
            else if (pfEl.ValueKind == JsonValueKind.String)
            {
                feetMode ??= NormalizeFootSelection(pfEl.GetString(), "pinFeet", errors);
                inferredPinMode ??= "lock_world";
            }
            else
            {
                errors.Add("Поле pinFeet должно быть boolean или строкой (both/left/right/none).");
            }
        }

        if (hasGroundFeet)
        {
            if (gfEl.ValueKind == JsonValueKind.True)
            {
                feetMode ??= "both";
                inferredPinMode ??= "snap_floor";
            }
            else if (gfEl.ValueKind == JsonValueKind.False)
            {
                feetMode ??= "none";
            }
            else
            {
                errors.Add("Поле groundFeet должно быть boolean.");
            }
        }

        if (ikObj.ValueKind == JsonValueKind.Object)
        {
            if (ikObj.TryGetProperty("feet", out var ikFeetProp))
            {
                feetMode = ikFeetProp.ValueKind switch
                {
                    JsonValueKind.True => "both",
                    JsonValueKind.False => "none",
                    JsonValueKind.String => NormalizeFootSelection(ikFeetProp.GetString(), "ik.feet", errors),
                    _ => feetMode
                };
            }

            if (ikObj.TryGetProperty("contacts", out var ikContactsProp))
            {
                if (ikContactsProp.ValueKind != JsonValueKind.Array)
                {
                    errors.Add("Поле ik.contacts должно быть массивом.");
                }
                else
                {
                    ParseContactList(ikContactsProp, "ik.contacts", parsedContacts, errors);
                }
            }
        }

        feetMode ??= "both";
        if (string.Equals(feetMode, "none", StringComparison.Ordinal))
        {
            return null;
        }

        string? explicitPinMode = null;
        if (hasPinMode)
        {
            explicitPinMode = pmEl.ValueKind == JsonValueKind.String ? pmEl.GetString() : null;
        }
        else if (ikObj.ValueKind == JsonValueKind.Object && TryGetPropertyIgnoreCase(ikObj, "pinMode", out var ikPmEl))
        {
            explicitPinMode = ikPmEl.ValueKind == JsonValueKind.String ? ikPmEl.GetString() : null;
        }

        var pinMode = NormalizePinMode(explicitPinMode ?? inferredPinMode ?? "hybrid", errors);

        double? soleOffsetZ = null;
        if (hasSoleOffset)
        {
            if (!TryParseBoundedNumber(soEl, "soleOffsetZ", 0.0, 100.0, out var val, out var err))
            {
                errors.Add(err);
            }
            else
            {
                soleOffsetZ = val;
            }
        }
        else if (ikObj.ValueKind == JsonValueKind.Object && TryGetPropertyIgnoreCase(ikObj, "soleOffsetZ", out var ikSoEl))
        {
            if (!TryParseBoundedNumber(ikSoEl, "ik.soleOffsetZ", 0.0, 100.0, out var val, out var err))
            {
                errors.Add(err);
            }
            else
            {
                soleOffsetZ = val;
            }
        }

        var adjustPelvisZ = GetBool(root, paramsObj, "adjustPelvisZ", defaultValue: true);
        var lockRotation = GetBool(root, paramsObj, "lockRotation", defaultValue: true);
        var bakeToKeyframes = GetBool(root, paramsObj, "bakeToKeyframes",
            defaultValue: GetBool(root, paramsObj, "bakeIk", defaultValue: true));
        int? denseSampleStep = GetInt(root, paramsObj, "denseSampleStep")
            ?? GetInt(root, paramsObj, "ikSampleStep");

        if (ikObj.ValueKind == JsonValueKind.Object)
        {
            if (TryGetPropertyIgnoreCase(ikObj, "adjustPelvisZ", out var apEl) && apEl.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                adjustPelvisZ = apEl.GetBoolean();
            }
            if (TryGetPropertyIgnoreCase(ikObj, "lockRotation", out var lrEl) && lrEl.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                lockRotation = lrEl.GetBoolean();
            }
            if (TryGetPropertyIgnoreCase(ikObj, "bakeToKeyframes", out var bkEl) && bkEl.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                bakeToKeyframes = bkEl.GetBoolean();
            }
            if (!denseSampleStep.HasValue && TryGetPropertyIgnoreCase(ikObj, "denseSampleStep", out var dsEl) && dsEl.ValueKind == JsonValueKind.Number && dsEl.TryGetInt32(out var dsVal))
            {
                denseSampleStep = dsVal;
            }
        }

        if (denseSampleStep.HasValue && denseSampleStep.Value < 1)
        {
            errors.Add("Параметр denseSampleStep / ikSampleStep должен быть >= 1.");
        }

        var frameList = compiledKeyframes
            .Select(kf => kf.TryGetValue("frame", out var fv) && fv is int fi ? fi : 0)
            .Distinct()
            .OrderBy(f => f)
            .ToArray();

        if (errors.Count > 0)
        {
            return null;
        }

        var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["action"] = "apply_foot_ik_contacts",
            ["feet"] = feetMode,
            ["pinMode"] = pinMode,
            ["floorZ"] = floorZ,
            ["adjustPelvisZ"] = adjustPelvisZ,
            ["lockRotation"] = lockRotation,
            ["bakeToKeyframes"] = bakeToKeyframes,
            ["frames"] = frameList
        };

        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target.Trim();
        }
        if (soleOffsetZ.HasValue)
        {
            payload["soleOffsetZ"] = soleOffsetZ.Value;
        }
        if (denseSampleStep.HasValue)
        {
            payload["denseSampleStep"] = denseSampleStep.Value;
        }
        if (parsedContacts.Count > 0)
        {
            payload["contacts"] = parsedContacts;
        }

        return payload;
    }

    private static void ParseContactList(
        JsonElement arrEl,
        string label,
        List<Dictionary<string, object?>> output,
        List<string> errors)
    {
        var idx = 0;
        foreach (var item in arrEl.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                errors.Add($"{label}[{idx}] должен быть JSON-объектом.");
                idx++;
                continue;
            }

            var footRaw = item.TryGetProperty("foot", out var fProp) && fProp.ValueKind == JsonValueKind.String
                ? fProp.GetString()
                : "both";
            var footNorm = NormalizeFootSelection(footRaw, $"{label}[{idx}].foot", errors);
            if (footNorm is null || string.Equals(footNorm, "none", StringComparison.Ordinal))
            {
                idx++;
                continue;
            }

            var entry = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["foot"] = footNorm
            };

            if (item.TryGetProperty("frame", out var frProp))
            {
                if (frProp.ValueKind != JsonValueKind.Number || !frProp.TryGetInt32(out var frVal) || frVal < 0)
                {
                    errors.Add($"{label}[{idx}].frame должен быть целым числом >= 0.");
                    idx++;
                    continue;
                }
                entry["frame"] = frVal;
            }

            if (item.TryGetProperty("startFrame", out var sfProp))
            {
                if (sfProp.ValueKind != JsonValueKind.Number || !sfProp.TryGetInt32(out var sfVal) || sfVal < 0)
                {
                    errors.Add($"{label}[{idx}].startFrame должен быть целым числом >= 0.");
                    idx++;
                    continue;
                }
                entry["startFrame"] = sfVal;
            }

            if (item.TryGetProperty("endFrame", out var efProp))
            {
                if (efProp.ValueKind != JsonValueKind.Number || !efProp.TryGetInt32(out var efVal) || efVal < 0)
                {
                    errors.Add($"{label}[{idx}].endFrame должен быть целым числом >= 0.");
                    idx++;
                    continue;
                }
                entry["endFrame"] = efVal;
            }

            if (item.TryGetProperty("floorZ", out var fzProp))
            {
                if (fzProp.ValueKind != JsonValueKind.Number || !fzProp.TryGetDouble(out var fzVal) || !double.IsFinite(fzVal))
                {
                    errors.Add($"{label}[{idx}].floorZ должен быть конечным числом.");
                    idx++;
                    continue;
                }
                entry["floorZ"] = fzVal;
            }

            if (item.TryGetProperty("anchorWorld", out var awProp))
            {
                if (!TryParseVector3(awProp, $"{label}[{idx}].anchorWorld", out var awVec, out var vecErr))
                {
                    errors.Add(vecErr);
                    idx++;
                    continue;
                }
                entry["anchorWorld"] = awVec;
            }

            if (item.TryGetProperty("pinXY", out var pxyProp) && pxyProp.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                entry["pinXY"] = pxyProp.GetBoolean();
            }

            if (item.TryGetProperty("lockRotation", out var lrProp) && lrProp.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                entry["lockRotation"] = lrProp.GetBoolean();
            }

            output.Add(entry);
            idx++;
        }
    }

    private static string? NormalizeFootSelection(string? raw, string label, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "both";
        }

        switch (NormalizeToken(raw))
        {
            case "both":
            case "all":
                return "both";
            case "left":
            case "l":
                return "left";
            case "right":
            case "r":
                return "right";
            case "none":
            case "off":
                return "none";
            default:
                errors.Add($"Недопустимое значение {label}='{raw}'. Доступны: both, left, right, none.");
                return null;
        }
    }

    private static string NormalizePinMode(string raw, List<string> errors)
    {
        switch (NormalizeToken(raw))
        {
            case "lockworld":
                return "lock_world";
            case "snapfloor":
                return "snap_floor";
            case "hybrid":
                return "hybrid";
            default:
                errors.Add($"Недопустимый pinMode='{raw}'. Доступны: lock_world, snap_floor, hybrid.");
                return "hybrid";
        }
    }

    private static void ExpandPoseSequence(
        JsonElement seqArr,
        string label,
        NodeType station,
        List<Dictionary<string, object?>> compiledKeyframes,
        List<Dictionary<string, object?>> collectedHandContacts,
        List<Dictionary<string, object?>> collectedFootContacts,
        List<string> errors)
    {
        var pIdx = 0;
        foreach (var item in seqArr.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                errors.Add($"{label}[{pIdx}] должен быть JSON-объектом.");
                pIdx++;
                continue;
            }

            ExpandPoseObject(item, $"{label}[{pIdx}]", defaultFrame: pIdx * 15, station, compiledKeyframes, collectedHandContacts, collectedFootContacts, errors);
            pIdx++;
        }
    }

    private static void ExpandPoseBlock(
        JsonElement root,
        JsonElement paramsObj,
        string blockName,
        int defaultFrame,
        NodeType station,
        List<Dictionary<string, object?>> compiledKeyframes,
        List<Dictionary<string, object?>> collectedHandContacts,
        List<Dictionary<string, object?>> collectedFootContacts,
        List<string> errors)
    {
        if (!TryGetProperty(root, paramsObj, blockName, out var block))
        {
            return;
        }

        if (block.ValueKind != JsonValueKind.Object)
        {
            errors.Add($"Поле {blockName} должно быть объектом.");
            return;
        }

        ExpandPoseObject(block, blockName, defaultFrame, station, compiledKeyframes, collectedHandContacts, collectedFootContacts, errors);
    }

    private static void ExpandPoseObject(
        JsonElement block,
        string blockName,
        int defaultFrame,
        NodeType station,
        List<Dictionary<string, object?>> compiledKeyframes,
        List<Dictionary<string, object?>> collectedHandContacts,
        List<Dictionary<string, object?>> collectedFootContacts,
        List<string> errors)
    {
        var frame = defaultFrame;
        if (block.TryGetProperty("frame", out var fProp))
        {
            if (fProp.ValueKind != JsonValueKind.Number || !fProp.TryGetInt32(out frame) || frame < 0)
            {
                errors.Add($"{blockName}.frame должен быть целым числом >= 0.");
                return;
            }
        }

        if (block.TryGetProperty("rootLocation", out var rootLocProp))
        {
            if (!TryParseVector3(rootLocProp, $"{blockName}.rootLocation", out var rootLoc, out var vecErr))
            {
                errors.Add(vecErr);
                return;
            }

            var rootKf = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["frame"] = frame
            };
            if (station == NodeType.Blender)
            {
                rootKf["bone"] = "root";
                rootKf["location"] = rootLoc;
            }
            else
            {
                rootKf["XTranslate"] = rootLoc[0];
                rootKf["YTranslate"] = rootLoc[1];
                rootKf["ZTranslate"] = rootLoc[2];
            }
            compiledKeyframes.Add(rootKf);
        }

        if (block.TryGetProperty("pelvisLocation", out var pelvisLocProp))
        {
            if (!TryParseVector3(pelvisLocProp, $"{blockName}.pelvisLocation", out var pelvisLoc, out var vecErr))
            {
                errors.Add(vecErr);
                return;
            }

            var pelvisKf = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["frame"] = frame,
                ["bone"] = station == NodeType.Blender ? "pelvis" : "hip"
            };
            if (station == NodeType.Blender)
            {
                pelvisKf["location"] = pelvisLoc;
            }
            else
            {
                pelvisKf["XTranslate"] = pelvisLoc[0];
                pelvisKf["YTranslate"] = pelvisLoc[1];
                pelvisKf["ZTranslate"] = pelvisLoc[2];
            }
            compiledKeyframes.Add(pelvisKf);
        }

        if (block.TryGetProperty("ikConstraints", out var ikcProp) && ikcProp.ValueKind == JsonValueKind.Object)
        {
            if (ikcProp.TryGetProperty("hands", out var handsProp) && handsProp.ValueKind == JsonValueKind.Array)
            {
                ParseHandContactList(handsProp, $"{blockName}.ikConstraints.hands", collectedHandContacts, errors);
            }
            if (ikcProp.TryGetProperty("feet", out var feetProp) && feetProp.ValueKind == JsonValueKind.Array)
            {
                ParseContactList(feetProp, $"{blockName}.ikConstraints.feet", collectedFootContacts, errors);
            }
        }

        if (block.TryGetProperty("bones", out var bonesProp))
        {
            if (bonesProp.ValueKind == JsonValueKind.Array)
            {
                var idx = 0;
                foreach (var boneEntry in bonesProp.EnumerateArray())
                {
                    if (boneEntry.ValueKind != JsonValueKind.Object)
                    {
                        errors.Add($"{blockName}.bones[{idx}] должен быть объектом.");
                        idx++;
                        continue;
                    }

                    AddCompiledKeyframe(boneEntry, $"{blockName}.bones[{idx}]", frame, station, compiledKeyframes, errors);
                    idx++;
                }
            }
            else if (bonesProp.ValueKind == JsonValueKind.Object)
            {
                foreach (var boneProp in bonesProp.EnumerateObject())
                {
                    var boneName = boneProp.Name.Trim();
                    if (string.IsNullOrWhiteSpace(boneName))
                    {
                        continue;
                    }

                    if (boneProp.Value.ValueKind == JsonValueKind.Array)
                    {
                        if (!TryParseVector3(boneProp.Value, $"{blockName}.bones.{boneName}", out var rotVec, out var vecErr))
                        {
                            errors.Add(vecErr);
                            continue;
                        }

                        var kf = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["bone"] = boneName,
                            ["frame"] = frame
                        };
                        if (station == NodeType.Blender)
                        {
                            kf["rotationDeg"] = rotVec;
                        }
                        else
                        {
                            kf["XRotate"] = rotVec[0];
                            kf["YRotate"] = rotVec[1];
                            kf["ZRotate"] = rotVec[2];
                        }
                        compiledKeyframes.Add(kf);
                    }
                    else if (boneProp.Value.ValueKind == JsonValueKind.Object)
                    {
                        AddCompiledKeyframeWithBoneName(boneProp.Value, boneName, $"{blockName}.bones.{boneName}", frame, station, compiledKeyframes, errors);
                    }
                    else
                    {
                        errors.Add($"{blockName}.bones.{boneName} должен быть массивом [rx,ry,rz] или объектом параметров.");
                    }
                }
            }
            else
            {
                errors.Add($"{blockName}.bones должен быть массивом или словарём костей.");
            }
        }
        else if (block.TryGetProperty("bone", out _))
        {
            AddCompiledKeyframe(block, blockName, frame, station, compiledKeyframes, errors);
        }
        else if (!block.TryGetProperty("rootLocation", out _) && !block.TryGetProperty("pelvisLocation", out _))
        {
            errors.Add($"{blockName}.bones должен быть массивом или объектом.");
        }
    }

    private static void AddCompiledKeyframeWithBoneName(
        JsonElement item,
        string boneName,
        string pathLabel,
        int defaultFrame,
        NodeType station,
        List<Dictionary<string, object?>> compiledKeyframes,
        List<string> errors)
    {
        var frame = defaultFrame;
        if (item.TryGetProperty("frame", out var frameProp))
        {
            if (frameProp.ValueKind != JsonValueKind.Number || !frameProp.TryGetInt32(out frame) || frame < 0)
            {
                errors.Add($"{pathLabel}.frame должен быть целым числом >= 0.");
                return;
            }
        }

        var kf = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["bone"] = boneName,
            ["frame"] = frame
        };

        var hasTransform = PopulateKeyframeTransforms(item, pathLabel, station, kf, errors);
        if (!hasTransform && errors.Count == 0)
        {
            errors.Add($"{pathLabel} для кости '{boneName}' не содержит параметров трансформации (rotationDeg / location / scale / XRotate...).");
            return;
        }

        if (hasTransform)
        {
            compiledKeyframes.Add(kf);
        }
    }

    private static void AddCompiledKeyframe(
        JsonElement item,
        string pathLabel,
        int defaultFrame,
        NodeType station,
        List<Dictionary<string, object?>> compiledKeyframes,
        List<string> errors)
    {
        var bone = item.TryGetProperty("bone", out var boneProp) && boneProp.ValueKind == JsonValueKind.String
            ? boneProp.GetString()?.Trim()
            : null;
        if (string.IsNullOrWhiteSpace(bone))
        {
            errors.Add($"{pathLabel}.bone обязателен и не может быть пустым.");
            return;
        }

        var frame = defaultFrame;
        if (item.TryGetProperty("frame", out var frameProp))
        {
            if (frameProp.ValueKind != JsonValueKind.Number || !frameProp.TryGetInt32(out frame) || frame < 0)
            {
                errors.Add($"{pathLabel}.frame должен быть целым числом >= 0.");
                return;
            }
        }

        var kf = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["bone"] = bone,
            ["frame"] = frame
        };

        var hasTransform = PopulateKeyframeTransforms(item, pathLabel, station, kf, errors);
        if (!hasTransform && errors.Count == 0)
        {
            errors.Add($"{pathLabel} для кости '{bone}' не содержит параметров трансформации (rotationDeg / location / scale / XRotate...).");
            return;
        }

        if (hasTransform)
        {
            compiledKeyframes.Add(kf);
        }
    }

    private static bool PopulateKeyframeTransforms(
        JsonElement item,
        string pathLabel,
        NodeType station,
        Dictionary<string, object?> kf,
        List<string> errors)
    {
        var hasTransform = false;

        if (item.TryGetProperty("rotationDeg", out var rotProp))
        {
            if (!TryParseVector3(rotProp, $"{pathLabel}.rotationDeg", out var rotVec, out var vecErr))
            {
                errors.Add(vecErr);
                return false;
            }

            hasTransform = true;
            if (station == NodeType.Blender)
            {
                kf["rotationDeg"] = rotVec;
            }
            else
            {
                kf["XRotate"] = rotVec[0];
                kf["YRotate"] = rotVec[1];
                kf["ZRotate"] = rotVec[2];
            }
        }

        if (item.TryGetProperty("location", out var locProp))
        {
            if (!TryParseVector3(locProp, $"{pathLabel}.location", out var locVec, out var vecErr))
            {
                errors.Add(vecErr);
                return false;
            }

            hasTransform = true;
            if (station == NodeType.Blender)
            {
                kf["location"] = locVec;
            }
            else
            {
                kf["XTranslate"] = locVec[0];
                kf["YTranslate"] = locVec[1];
                kf["ZTranslate"] = locVec[2];
            }
        }

        if (item.TryGetProperty("scale", out var scaleProp))
        {
            if (!TryParseVector3(scaleProp, $"{pathLabel}.scale", out var scaleVec, out var vecErr))
            {
                errors.Add(vecErr);
                return false;
            }

            hasTransform = true;
            if (station == NodeType.Blender)
            {
                kf["scale"] = scaleVec;
            }
            else
            {
                kf["XScale"] = scaleVec[0];
                kf["YScale"] = scaleVec[1];
                kf["ZScale"] = scaleVec[2];
            }
        }

        if (station == NodeType.DAZ)
        {
            foreach (var dazAxis in new[] { "XRotate", "YRotate", "ZRotate", "XTranslate", "YTranslate", "ZTranslate", "XScale", "YScale", "ZScale", "Scale" })
            {
                if (item.TryGetProperty(dazAxis, out var axisProp))
                {
                    if (axisProp.ValueKind != JsonValueKind.Number || !axisProp.TryGetDouble(out var dVal) || !double.IsFinite(dVal))
                    {
                        errors.Add($"{pathLabel}.{dazAxis} должен быть конечным числом.");
                        return false;
                    }

                    kf[dazAxis] = dVal;
                    hasTransform = true;
                }
            }

            if (item.TryGetProperty("properties", out var propsObj) && propsObj.ValueKind == JsonValueKind.Object)
            {
                var dazProps = new Dictionary<string, double>(StringComparer.Ordinal);
                foreach (var prop in propsObj.EnumerateObject())
                {
                    if (prop.Value.ValueKind != JsonValueKind.Number || !prop.Value.TryGetDouble(out var pVal) || !double.IsFinite(pVal))
                    {
                        errors.Add($"{pathLabel}.properties.{prop.Name} должен быть конечным числом.");
                        return false;
                    }

                    dazProps[prop.Name] = pVal;
                    hasTransform = true;
                }

                if (dazProps.Count > 0)
                {
                    kf["properties"] = dazProps;
                }
            }
        }

        return hasTransform;
    }

    private static void CompileFitClothing(
        JsonElement root,
        JsonElement paramsObj,
        NodeType station,
        string? target,
        List<CompiledRecipeStep> steps,
        List<string> errors,
        List<string> warnings)
    {
        var bodyTarget = GetString(root, paramsObj, "bodyTarget")
            ?? GetString(root, paramsObj, "bodyMesh");
        var resolvedTarget = !string.IsNullOrWhiteSpace(target) ? target.Trim() : bodyTarget?.Trim();

        if (string.IsNullOrWhiteSpace(resolvedTarget))
        {
            errors.Add("Рецепт fit_clothing требует непустой параметр target (или bodyTarget — имя персонажа/тела).");
            return;
        }

        var path = GetString(root, paramsObj, "path") ?? GetString(root, paramsObj, "itemPath");
        var itemName = GetString(root, paramsObj, "itemName")
            ?? GetString(root, paramsObj, "clothing")
            ?? GetString(root, paramsObj, "clothMesh");
        var fitTo = GetBool(root, paramsObj, "fitTo", defaultValue: true);
        var cleanupBoneSuffixes = GetBool(root, paramsObj, "cleanupBoneSuffixes", defaultValue: true);
        var limitWeights = GetInt(root, paramsObj, "limitWeights") ?? 4;

        if (limitWeights is < 1 or > 8)
        {
            errors.Add("Параметр limitWeights в fit_clothing должен быть в диапазоне 1..8.");
            return;
        }

        var crossGenRequested = IsCrossGenFitRequested(root, paramsObj);
        var itemsList = new List<string>();
        if (TryGetProperty(root, paramsObj, "items", out var itemsEl))
        {
            if (itemsEl.ValueKind != JsonValueKind.Array)
            {
                errors.Add("Параметр items в fit_clothing должен быть массивом строк (имена мешей одежды).");
                return;
            }

            foreach (var it in itemsEl.EnumerateArray())
            {
                var name = it.ValueKind == JsonValueKind.String ? it.GetString()?.Trim() : null;
                if (string.IsNullOrWhiteSpace(name))
                {
                    errors.Add("Каждый элемент items в fit_clothing должен быть непустой строкой.");
                    return;
                }

                itemsList.Add(name);
            }
        }

        var wrapMode = "OUTSIDE_SURFACE";
        var wrapModeRaw = GetString(root, paramsObj, "wrapMode");
        if (!string.IsNullOrWhiteSpace(wrapModeRaw))
        {
            var normalizedWrap = NormalizeWrapMode(wrapModeRaw);
            if (normalizedWrap is null)
            {
                errors.Add($"Недопустимый wrapMode='{wrapModeRaw}' в fit_clothing. Допустимые: OUTSIDE_SURFACE, ON_SURFACE, ABOVE_SURFACE.");
                return;
            }

            wrapMode = normalizedWrap;
        }

        double? shrinkwrapOffset = null;
        if (TryGetProperty(root, paramsObj, "shrinkwrapOffset", out var offsetEl))
        {
            if (!TryParseBoundedNumber(offsetEl, "fit_clothing.shrinkwrapOffset", 0.0, 5.0, out var parsedOffset, out var offsetErr))
            {
                errors.Add(offsetErr);
                return;
            }

            shrinkwrapOffset = parsedOffset;
        }

        var smoothFactor = 0.5;
        if (TryGetProperty(root, paramsObj, "smoothFactor", out var factorEl))
        {
            if (!TryParseBoundedNumber(factorEl, "fit_clothing.smoothFactor", 0.0, 1.0, out var parsedFactor, out var factorErr))
            {
                errors.Add(factorErr);
                return;
            }

            smoothFactor = parsedFactor;
        }

        var smoothIterations = 5;
        if (TryGetProperty(root, paramsObj, "smoothIterations", out var iterEl))
        {
            if (!TryParseBoundedNumber(iterEl, "fit_clothing.smoothIterations", 1, 30, out var parsedIter, out var iterErr) ||
                Math.Abs(parsedIter - Math.Round(parsedIter)) > 1e-6)
            {
                errors.Add(string.IsNullOrEmpty(iterErr) ? "fit_clothing.smoothIterations должен быть целым числом 1..30." : iterErr);
                return;
            }

            smoothIterations = (int)Math.Round(parsedIter);
        }

        var shrinkwrap = GetBool(root, paramsObj, "shrinkwrap", defaultValue: true);
        var transferWeights = GetBool(root, paramsObj, "transferWeights", defaultValue: true);
        var clearExistingWeights = GetBool(root, paramsObj, "clearExistingWeights", defaultValue: true);
        var correctiveSmooth = GetBool(root, paramsObj, "correctiveSmooth", defaultValue: true);
        var keepCorrectiveSmoothModifier = GetBool(root, paramsObj, "keepCorrectiveSmoothModifier", defaultValue: true);
        var sourceGeneration = GetString(root, paramsObj, "sourceGeneration");
        var targetGeneration = GetString(root, paramsObj, "targetGeneration");

        var layeredRequested = TryParseFitClothingLayers(root, paramsObj, out var layersList, errors);
        if (errors.Count > 0)
        {
            return;
        }

        if (station == NodeType.DAZ)
        {
            if (layeredRequested)
            {
                warnings.Add(
                    "Послойная подгонка одежды и жёсткое крепление украшений (`fit_clothing_layers` / `rigid_bone_attach`) выполняются в Blender headless. " +
                    "Для DAZ используется только базовый `load_and_fit` (или `wardrobe_action`); для послойного стека укажите `station: \"blender\"` или передайте эстафету в Blender.");
            }
            else if (crossGenRequested)
            {
                warnings.Add(
                    "Кросс-поколенческая посадка одежды (Shrinkwrap + перенос весов + Corrective Smooth) выполняется в Blender headless (`fit_clothing_cross_gen`). " +
                    "Для DAZ используется только базовый `load_and_fit`; для полной подгонки укажите `station: \"blender\"` или передайте эстафету в Blender.");
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                errors.Add("Для DAZ в рецепте fit_clothing обязателен параметр path (путь к .duf файлу одежды/обуви).");
                return;
            }

            steps.Add(new CompiledRecipeStep(
                NodeType.DAZ,
                "load_and_fit",
                new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["action"] = "load_and_fit",
                    ["path"] = path.Trim(),
                    ["target"] = resolvedTarget,
                    ["fitTo"] = fitTo
                }));
            return;
        }

        if (!crossGenRequested && !layeredRequested && string.IsNullOrWhiteSpace(path) && string.IsNullOrWhiteSpace(itemName) && itemsList.Count == 0)
        {
            errors.Add("Для Blender в рецепте fit_clothing укажите path (FBX), itemName или layers (стек слоёв).");
            return;
        }

        if (!string.IsNullOrWhiteSpace(path))
        {
            steps.Add(new CompiledRecipeStep(
                NodeType.Blender,
                "import_fbx",
                new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["action"] = "import_fbx",
                    ["path"] = path.Trim(),
                    ["useAnim"] = false
                }));
        }

        var bodyName = !string.IsNullOrWhiteSpace(bodyTarget) ? bodyTarget.Trim() : resolvedTarget;

        if (layeredRequested)
        {
            var layersPayload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["action"] = "fit_clothing_layers",
                ["target"] = bodyName,
                ["bodyTarget"] = bodyName,
                ["shrinkwrap"] = shrinkwrap,
                ["wrapMode"] = wrapMode,
                ["transferWeights"] = transferWeights,
                ["clearExistingWeights"] = clearExistingWeights,
                ["limitWeights"] = limitWeights,
                ["correctiveSmooth"] = correctiveSmooth,
                ["smoothFactor"] = smoothFactor,
                ["smoothIterations"] = smoothIterations,
                ["keepCorrectiveSmoothModifier"] = keepCorrectiveSmoothModifier,
                ["validateQa"] = false
            };

            if (layersList.Count > 0)
            {
                layersPayload["layers"] = layersList;
            }
            else if (itemsList.Count > 0)
            {
                layersPayload["items"] = itemsList;
            }
            else if (!string.IsNullOrWhiteSpace(itemName))
            {
                layersPayload["itemName"] = itemName.Trim();
            }

            if (shrinkwrapOffset.HasValue)
            {
                layersPayload["shrinkwrapOffset"] = shrinkwrapOffset.Value;
            }

            steps.Add(new CompiledRecipeStep(
                NodeType.Blender,
                "fit_clothing_layers",
                layersPayload));
            return;
        }

        if (crossGenRequested)
        {
            var crossGenPayload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["action"] = "fit_clothing_cross_gen",
                ["target"] = bodyName,
                ["bodyTarget"] = bodyName,
                ["shrinkwrap"] = shrinkwrap,
                ["wrapMode"] = wrapMode,
                ["transferWeights"] = transferWeights,
                ["clearExistingWeights"] = clearExistingWeights,
                ["limitWeights"] = limitWeights,
                ["correctiveSmooth"] = correctiveSmooth,
                ["smoothFactor"] = smoothFactor,
                ["smoothIterations"] = smoothIterations,
                ["keepCorrectiveSmoothModifier"] = keepCorrectiveSmoothModifier
            };

            if (!string.IsNullOrWhiteSpace(itemName))
            {
                crossGenPayload["itemName"] = itemName.Trim();
            }

            if (itemsList.Count > 0)
            {
                crossGenPayload["items"] = itemsList;
            }

            if (!string.IsNullOrWhiteSpace(sourceGeneration))
            {
                crossGenPayload["sourceGeneration"] = sourceGeneration.Trim();
            }

            if (!string.IsNullOrWhiteSpace(targetGeneration))
            {
                crossGenPayload["targetGeneration"] = targetGeneration.Trim();
            }

            if (shrinkwrapOffset.HasValue)
            {
                crossGenPayload["shrinkwrapOffset"] = shrinkwrapOffset.Value;
            }

            steps.Add(new CompiledRecipeStep(
                NodeType.Blender,
                "fit_clothing_cross_gen",
                crossGenPayload));
        }

        var meshTarget = !string.IsNullOrWhiteSpace(itemName)
            ? itemName.Trim()
            : itemsList.Count == 1
                ? itemsList[0]
                : resolvedTarget;

        if (cleanupBoneSuffixes)
        {
            steps.Add(new CompiledRecipeStep(
                NodeType.Blender,
                "cleanup_bone_suffixes",
                new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["action"] = "cleanup_bone_suffixes",
                    ["target"] = meshTarget
                }));
        }

        steps.Add(new CompiledRecipeStep(
            NodeType.Blender,
            "limit_weights_and_normalize",
            new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["action"] = "limit_weights_and_normalize",
                ["limit"] = limitWeights,
                ["target"] = meshTarget
            }));
    }

    private static bool TryParseFitClothingLayers(
        JsonElement root,
        JsonElement paramsObj,
        out List<Dictionary<string, object?>> parsedLayers,
        List<string> errors)
    {
        parsedLayers = [];
        var hasLayersProp = TryGetProperty(root, paramsObj, "layers", out var layersEl);
        var explicitLayeredFlag = GetBool(root, paramsObj, "layered", defaultValue: false)
            || GetBool(root, paramsObj, "fitLayers", defaultValue: false)
            || GetBool(root, paramsObj, "autoDiscoverLayers", defaultValue: false);

        if (!hasLayersProp)
        {
            return explicitLayeredFlag;
        }

        if (layersEl.ValueKind != JsonValueKind.Array)
        {
            errors.Add("Параметр layers в fit_clothing должен быть массивом строк или объектов описания слоёв.");
            return false;
        }

        var idx = 0;
        foreach (var item in layersEl.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                var name = item.GetString()?.Trim();
                if (string.IsNullOrWhiteSpace(name))
                {
                    errors.Add($"layers[{idx}] должен быть непустой строкой (имя меша).");
                    return false;
                }

                parsedLayers.Add(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["name"] = name
                });
                idx++;
                continue;
            }

            if (item.ValueKind != JsonValueKind.Object)
            {
                errors.Add($"layers[{idx}] должен быть строкой или JSON-объектом.");
                return false;
            }

            var nameVal = GetStringFromObj(item, "name")
                ?? GetStringFromObj(item, "itemName")
                ?? GetStringFromObj(item, "object")
                ?? GetStringFromObj(item, "mesh");
            if (string.IsNullOrWhiteSpace(nameVal))
            {
                errors.Add($"layers[{idx}] должен содержать непустое поле name (или itemName/object).");
                return false;
            }

            var layerDict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["name"] = nameVal.Trim()
            };

            var layerCategory = GetStringFromObj(item, "layer") ?? GetStringFromObj(item, "category");
            if (!string.IsNullOrWhiteSpace(layerCategory))
            {
                layerDict["layer"] = layerCategory.Trim();
            }

            if (item.TryGetProperty("offset", out var offEl) || item.TryGetProperty("shrinkwrapOffset", out offEl))
            {
                if (!TryParseBoundedNumber(offEl, $"fit_clothing.layers[{idx}].offset", 0.0, 5.0, out var parsedOff, out var offErr))
                {
                    errors.Add(offErr);
                    return false;
                }

                layerDict["offset"] = parsedOff;
            }

            var modeVal = GetStringFromObj(item, "mode");
            if (!string.IsNullOrWhiteSpace(modeVal))
            {
                var normMode = NormalizeToken(modeVal);
                if (normMode is not ("auto" or "shrinkwrap" or "rigid" or "rigidboneattach"))
                {
                    errors.Add($"Недопустимый mode='{modeVal}' в layers[{idx}]. Допустимы: auto, shrinkwrap, rigid.");
                    return false;
                }

                layerDict["mode"] = normMode == "rigidboneattach" ? "rigid" : normMode;
            }

            var boneVal = GetStringFromObj(item, "bone") ?? GetStringFromObj(item, "attachToBone");
            if (!string.IsNullOrWhiteSpace(boneVal))
            {
                layerDict["bone"] = boneVal.Trim();
            }

            var attachMode = GetStringFromObj(item, "attachMode");
            if (!string.IsNullOrWhiteSpace(attachMode))
            {
                layerDict["attachMode"] = attachMode.Trim();
            }

            var wrapRaw = GetStringFromObj(item, "wrapMode");
            if (!string.IsNullOrWhiteSpace(wrapRaw))
            {
                var normWrap = NormalizeWrapMode(wrapRaw);
                if (normWrap is null)
                {
                    errors.Add($"Недопустимый wrapMode='{wrapRaw}' в layers[{idx}]. Допустимы: OUTSIDE_SURFACE, ON_SURFACE, ABOVE_SURFACE.");
                    return false;
                }

                layerDict["wrapMode"] = normWrap;
            }

            var weightSource = GetStringFromObj(item, "weightSource");
            if (!string.IsNullOrWhiteSpace(weightSource))
            {
                layerDict["weightSource"] = weightSource.Trim();
            }

            if (item.TryGetProperty("priority", out var prioEl) && prioEl.TryGetInt32(out var prio))
            {
                layerDict["priority"] = prio;
            }

            if (item.TryGetProperty("transferWeights", out var twEl) && twEl.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                layerDict["transferWeights"] = twEl.GetBoolean();
            }

            if (item.TryGetProperty("correctiveSmooth", out var csEl) && csEl.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                layerDict["correctiveSmooth"] = csEl.GetBoolean();
            }

            parsedLayers.Add(layerDict);
            idx++;
        }

        if (parsedLayers.Count == 0 && !explicitLayeredFlag)
        {
            errors.Add("Массив layers в fit_clothing не должен быть пустым.");
            return false;
        }

        return true;
    }

    private static string? GetStringFromObj(JsonElement obj, string propName)
    {
        if (obj.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var p in obj.EnumerateObject())
        {
            if (string.Equals(p.Name, propName, StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.String)
            {
                return p.Value.GetString();
            }
        }

        return null;
    }

    private static bool IsCrossGenFitRequested(JsonElement root, JsonElement paramsObj)
    {
        if (TryGetProperty(root, paramsObj, "crossGen", out var cgEl))
        {
            if (cgEl.ValueKind == JsonValueKind.True)
            {
                return true;
            }

            if (cgEl.ValueKind == JsonValueKind.False)
            {
                return false;
            }
        }

        if (TryGetProperty(root, paramsObj, "fitCrossGen", out var fcgEl))
        {
            if (fcgEl.ValueKind == JsonValueKind.True)
            {
                return true;
            }

            if (fcgEl.ValueKind == JsonValueKind.False)
            {
                return false;
            }
        }

        ReadOnlySpan<string> crossGenKeys =
        [
            "bodyTarget",
            "bodyMesh",
            "sourceGeneration",
            "targetGeneration",
            "shrinkwrap",
            "shrinkwrapOffset",
            "wrapMode",
            "transferWeights",
            "clearExistingWeights",
            "correctiveSmooth",
            "smoothFactor",
            "smoothIterations",
            "keepCorrectiveSmoothModifier",
            "items"
        ];

        foreach (var key in crossGenKeys)
        {
            if (TryGetProperty(root, paramsObj, key, out _))
            {
                return true;
            }
        }

        return false;
    }

    private static string? NormalizeWrapMode(string raw)
    {
        return NormalizeToken(raw) switch
        {
            "outsidesurface" or "outside" => "OUTSIDE_SURFACE",
            "onsurface" or "on" => "ON_SURFACE",
            "abovesurface" or "above" => "ABOVE_SURFACE",
            _ => null
        };
    }

    private static void CompileMorphByCondition(
        JsonElement root,
        JsonElement paramsObj,
        NodeType station,
        string? target,
        List<CompiledRecipeStep> steps,
        List<string> errors,
        List<string> warnings)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            errors.Add("Рецепт morph_by_condition требует непустой параметр target.");
            return;
        }

        var clampMin = GetDouble(root, paramsObj, "clampMin");
        var clampMax = GetDouble(root, paramsObj, "clampMax");
        if (clampMin.HasValue && !double.IsFinite(clampMin.Value))
        {
            errors.Add("clampMin должен быть конечным числом.");
            return;
        }

        if (clampMax.HasValue && !double.IsFinite(clampMax.Value))
        {
            errors.Add("clampMax должен быть конечным числом.");
            return;
        }

        if (clampMin.HasValue && clampMax.HasValue && clampMin.Value > clampMax.Value)
        {
            errors.Add($"clampMin ({clampMin.Value}) не может быть больше clampMax ({clampMax.Value}).");
            return;
        }

        var frame = GetInt(root, paramsObj, "frame");
        if (frame.HasValue && frame.Value < 0)
        {
            errors.Add("Параметр frame в morph_by_condition должен быть >= 0.");
            return;
        }

        var parsedMorphs = new List<(string Name, double Value, string? Bone)>();
        if (TryGetProperty(root, paramsObj, "morphs", out var morphsProp)
            || TryGetProperty(root, paramsObj, "shapes", out morphsProp)
            || TryGetProperty(root, paramsObj, "shapeKeys", out morphsProp))
        {
            if (morphsProp.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in morphsProp.EnumerateObject())
                {
                    if (string.IsNullOrWhiteSpace(prop.Name))
                    {
                        errors.Add("Имя морфа не может быть пустым.");
                        continue;
                    }

                    if (prop.Value.ValueKind != JsonValueKind.Number || !prop.Value.TryGetDouble(out var val) || !double.IsFinite(val))
                    {
                        errors.Add($"Значение морфа '{prop.Name}' должно быть конечным числом.");
                        continue;
                    }

                    parsedMorphs.Add((prop.Name.Trim(), val, null));
                }
            }
            else if (morphsProp.ValueKind == JsonValueKind.Array)
            {
                var idx = 0;
                foreach (var item in morphsProp.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object)
                    {
                        errors.Add($"morphs[{idx}] должен быть объектом {{ name, value }}.");
                        idx++;
                        continue;
                    }

                    var name = item.TryGetProperty("name", out var nProp) && nProp.ValueKind == JsonValueKind.String
                        ? nProp.GetString()?.Trim()
                        : null;
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        errors.Add($"morphs[{idx}].name обязателен.");
                        idx++;
                        continue;
                    }

                    if (!item.TryGetProperty("value", out var vProp) || vProp.ValueKind != JsonValueKind.Number || !vProp.TryGetDouble(out var val) || !double.IsFinite(val))
                    {
                        errors.Add($"morphs[{idx}].value для '{name}' должен быть конечным числом.");
                        idx++;
                        continue;
                    }

                    var bone = item.TryGetProperty("bone", out var bProp) && bProp.ValueKind == JsonValueKind.String
                        ? bProp.GetString()?.Trim()
                        : null;
                    parsedMorphs.Add((name, val, string.IsNullOrWhiteSpace(bone) ? null : bone));
                    idx++;
                }
            }
            else
            {
                errors.Add("Поле morphs/shapes должно быть объектом или массивом.");
                return;
            }
        }

        if (parsedMorphs.Count == 0 && errors.Count == 0)
        {
            errors.Add("Рецепт morph_by_condition должен содержать хотя бы один морф в morphs/shapes.");
        }

        if (errors.Count > 0)
        {
            return;
        }

        var normalizedMorphs = new List<(string Name, double Value, string? Bone)>(parsedMorphs.Count);
        foreach (var (name, rawVal, bone) in parsedMorphs)
        {
            var val = rawVal;
            if (clampMin.HasValue && val < clampMin.Value)
            {
                warnings.Add($"Морф '{name}' ограничен снизу: {val.ToString(CultureInfo.InvariantCulture)} -> {clampMin.Value.ToString(CultureInfo.InvariantCulture)}.");
                val = clampMin.Value;
            }
            else if (clampMax.HasValue && val > clampMax.Value)
            {
                warnings.Add($"Морф '{name}' ограничен сверху: {val.ToString(CultureInfo.InvariantCulture)} -> {clampMax.Value.ToString(CultureInfo.InvariantCulture)}.");
                val = clampMax.Value;
            }
            else if (!clampMin.HasValue && !clampMax.HasValue && Math.Abs(val) > 100.0)
            {
                errors.Add($"Значение морфа '{name}' ({val.ToString(CultureInfo.InvariantCulture)}) выходит за безопасный предел [-100..100].");
                continue;
            }

            normalizedMorphs.Add((name, val, bone));
        }

        if (errors.Count > 0)
        {
            return;
        }

        var clampToLimits = GetBool(root, paramsObj, "clampToLimits", defaultValue: true);
        var resetOthers = GetBool(root, paramsObj, "resetOthers",
            defaultValue: GetBool(root, paramsObj, "reset_others", defaultValue: false));
        var matchBySubstring = GetBool(root, paramsObj, "matchBySubstring", defaultValue: true);
        var category = GetString(root, paramsObj, "category");

        if (station == NodeType.Blender)
        {
            var shapesDict = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var (name, val, _) in normalizedMorphs)
            {
                shapesDict[name] = val;
            }

            var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["action"] = "set_shape_keys",
                ["target"] = target.Trim(),
                ["shapes"] = shapesDict,
                ["clampToLimits"] = clampToLimits,
                ["matchBySubstring"] = matchBySubstring,
                ["resetOthers"] = resetOthers
            };
            if (frame.HasValue)
            {
                payload["frame"] = frame.Value;
            }
            if (clampMin.HasValue)
            {
                payload["clampMin"] = clampMin.Value;
            }
            if (clampMax.HasValue)
            {
                payload["clampMax"] = clampMax.Value;
            }
            if (!string.IsNullOrWhiteSpace(category))
            {
                payload["category"] = category.Trim();
            }

            steps.Add(new CompiledRecipeStep(NodeType.Blender, "set_shape_keys", payload));
            return;
        }

        var dazItems = normalizedMorphs.Select(m =>
        {
            var entry = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["name"] = m.Name,
                ["value"] = m.Value
            };
            if (!string.IsNullOrWhiteSpace(m.Bone))
            {
                entry["bone"] = m.Bone;
            }

            return entry;
        }).ToList();

        var dazPayload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["action"] = "set_morphs",
            ["target"] = target.Trim(),
            ["morphs"] = dazItems,
            ["clampToLimits"] = clampToLimits,
            ["resetOthers"] = resetOthers
        };
        if (frame.HasValue)
        {
            dazPayload["frame"] = frame.Value;
        }
        if (clampMin.HasValue)
        {
            dazPayload["clampMin"] = clampMin.Value;
        }
        if (clampMax.HasValue)
        {
            dazPayload["clampMax"] = clampMax.Value;
        }
        if (!string.IsNullOrWhiteSpace(category))
        {
            dazPayload["category"] = category.Trim();
        }

        steps.Add(new CompiledRecipeStep(
            NodeType.DAZ,
            "set_morphs",
            dazPayload));
    }

    private static readonly HashSet<string> ValidMaterialPresets = new(StringComparer.OrdinalIgnoreCase)
    {
        "skin", "silk", "denim", "gold", "silver", "chrome", "wood", "fabric", "glass", "leather"
    };

    private static void CompileMaterialSwap(
        JsonElement root,
        JsonElement paramsObj,
        NodeType station,
        string? target,
        List<CompiledRecipeStep> steps,
        List<string> errors)
    {
        if (station != NodeType.Blender && station != NodeType.DAZ)
        {
            errors.Add("Детерминированный рецепт material_swap поддерживается только для станций Blender (material_texture_swap) и DAZ (set_surface_material).");
            return;
        }

        var isDaz = station == NodeType.DAZ;
        var subAction = GetString(root, paramsObj, "subAction") ?? GetString(root, paramsObj, "operation");
        var isListSurfaces = isDaz
            && !string.IsNullOrWhiteSpace(subAction)
            && subAction.Trim().ToLowerInvariant() is "list_surfaces" or "list" or "inspect";

        var material = GetString(root, paramsObj, "material");
        var slot = GetString(root, paramsObj, "slot");
        var slotPattern = GetString(root, paramsObj, "slotPattern") ?? GetString(root, paramsObj, "pattern");
        var targetCategory = GetString(root, paramsObj, "targetCategory") ?? GetString(root, paramsObj, "category");
        var slotIndex = GetInt(root, paramsObj, "slotIndex");

        if (!isListSurfaces
            && string.IsNullOrWhiteSpace(material)
            && string.IsNullOrWhiteSpace(slot)
            && string.IsNullOrWhiteSpace(slotPattern)
            && string.IsNullOrWhiteSpace(targetCategory)
            && string.IsNullOrWhiteSpace(target)
            && !slotIndex.HasValue)
        {
            errors.Add("Рецепт material_swap требует параметр material (или slotPattern / targetCategory / target).");
            return;
        }

        if (slotIndex is < 0)
        {
            errors.Add("Параметр slotIndex в material_swap не может быть отрицательным.");
            return;
        }

        var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(subAction))
        {
            payload["subAction"] = subAction.Trim();
        }
        if (!string.IsNullOrWhiteSpace(material))
        {
            payload["material"] = material.Trim();
        }
        if (!string.IsNullOrWhiteSpace(slot))
        {
            payload["slot"] = slot.Trim();
        }
        if (!string.IsNullOrWhiteSpace(slotPattern))
        {
            payload["slotPattern"] = slotPattern.Trim();
        }
        if (!string.IsNullOrWhiteSpace(targetCategory))
        {
            payload["targetCategory"] = targetCategory.Trim();
        }
        if (slotIndex.HasValue)
        {
            payload["slotIndex"] = slotIndex.Value;
        }
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target.Trim();
        }

        var hasAnyProperty = isListSurfaces;
        var hasExtendedSwapOption =
            !string.IsNullOrWhiteSpace(slot)
            || !string.IsNullOrWhiteSpace(slotPattern)
            || !string.IsNullOrWhiteSpace(targetCategory)
            || slotIndex.HasValue
            || string.IsNullOrWhiteSpace(material);

        var presetPath = GetString(root, paramsObj, "presetPath")
            ?? GetString(root, paramsObj, "materialPresetPath")
            ?? GetString(root, paramsObj, "dufPath");
        if (!string.IsNullOrWhiteSpace(presetPath))
        {
            payload["presetPath"] = presetPath.Trim();
            hasAnyProperty = true;
            hasExtendedSwapOption = true;
        }

        var preset = GetString(root, paramsObj, "preset");
        if (!string.IsNullOrWhiteSpace(preset))
        {
            var normalizedPreset = preset.Trim().ToLowerInvariant();
            if (!ValidMaterialPresets.Contains(normalizedPreset))
            {
                errors.Add($"Неизвестный пресет материала '{preset}' в material_swap. Допустимые: {string.Join(", ", ValidMaterialPresets.OrderBy(p => p))}.");
                return;
            }

            payload["preset"] = normalizedPreset;
            hasAnyProperty = true;
            hasExtendedSwapOption = true;
        }

        if (TryGetProperty(root, paramsObj, "baseColor", out var colorProp) || TryGetProperty(root, paramsObj, "color", out colorProp))
        {
            if (!TryParseRgbaColor(colorProp, "baseColor", out var rgba, out var colorErr))
            {
                errors.Add(colorErr);
                return;
            }

            payload["baseColor"] = rgba;
            hasAnyProperty = true;
        }

        if (TryGetProperty(root, paramsObj, "roughness", out var roughProp))
        {
            if (!TryParseBoundedNumber(roughProp, "roughness", 0.0, 1.0, out var rough, out var numErr))
            {
                errors.Add(numErr);
                return;
            }

            payload["roughness"] = rough;
            hasAnyProperty = true;
        }

        if (TryGetProperty(root, paramsObj, "metallic", out var metProp))
        {
            if (!TryParseBoundedNumber(metProp, "metallic", 0.0, 1.0, out var met, out var numErr))
            {
                errors.Add(numErr);
                return;
            }

            payload["metallic"] = met;
            hasAnyProperty = true;
        }

        if (TryGetProperty(root, paramsObj, "specular", out var specProp))
        {
            if (!TryParseBoundedNumber(specProp, "specular", 0.0, 1.0, out var spec, out var numErr))
            {
                errors.Add(numErr);
                return;
            }

            payload["specular"] = spec;
            hasAnyProperty = true;
        }

        if (TryGetProperty(root, paramsObj, "ior", out var iorProp))
        {
            if (!TryParseBoundedNumber(iorProp, "ior", 1.0, 3.5, out var iorVal, out var numErr))
            {
                errors.Add(numErr);
                return;
            }

            payload["ior"] = iorVal;
            hasAnyProperty = true;
            hasExtendedSwapOption = true;
        }

        if (TryGetProperty(root, paramsObj, "cutoutOpacity", out var alphaProp)
            || TryGetProperty(root, paramsObj, "alpha", out alphaProp)
            || TryGetProperty(root, paramsObj, "opacity", out alphaProp))
        {
            if (!TryParseBoundedNumber(alphaProp, "cutoutOpacity", 0.0, 1.0, out var alphaVal, out var numErr))
            {
                errors.Add(numErr);
                return;
            }

            payload[isDaz ? "cutoutOpacity" : "alpha"] = alphaVal;
            hasAnyProperty = true;
            hasExtendedSwapOption = true;
        }

        if (TryGetProperty(root, paramsObj, "subsurfaceWeight", out var ssProp) || TryGetProperty(root, paramsObj, "subsurface", out ssProp))
        {
            if (!TryParseBoundedNumber(ssProp, "subsurfaceWeight", 0.0, 1.0, out var ssVal, out var numErr))
            {
                errors.Add(numErr);
                return;
            }

            payload["subsurfaceWeight"] = ssVal;
            hasAnyProperty = true;
            hasExtendedSwapOption = true;
        }

        if (TryGetProperty(root, paramsObj, "coatWeight", out var coatProp))
        {
            if (!TryParseBoundedNumber(coatProp, "coatWeight", 0.0, 1.0, out var coatVal, out var numErr))
            {
                errors.Add(numErr);
                return;
            }

            payload["coatWeight"] = coatVal;
            hasAnyProperty = true;
            hasExtendedSwapOption = true;
        }

        if (TryGetProperty(root, paramsObj, "transmissionWeight", out var trProp))
        {
            if (!TryParseBoundedNumber(trProp, "transmissionWeight", 0.0, 1.0, out var trVal, out var numErr))
            {
                errors.Add(numErr);
                return;
            }

            payload["transmissionWeight"] = trVal;
            hasAnyProperty = true;
            hasExtendedSwapOption = true;
        }

        if (TryGetProperty(root, paramsObj, "normalStrength", out var nsProp))
        {
            if (!TryParseBoundedNumber(nsProp, "normalStrength", 0.0, 10.0, out var nsVal, out var numErr))
            {
                errors.Add(numErr);
                return;
            }

            payload["normalStrength"] = nsVal;
            hasExtendedSwapOption = true;
        }

        if (TryGetProperty(root, paramsObj, "emissionColor", out var emColorProp))
        {
            if (!TryParseRgbaColor(emColorProp, "emissionColor", out var emRgba, out var colorErr))
            {
                errors.Add(colorErr);
                return;
            }

            payload["emissionColor"] = new[] { emRgba[0], emRgba[1], emRgba[2] };
            hasAnyProperty = true;
        }

        if (TryGetProperty(root, paramsObj, "emissionStrength", out var emStrProp))
        {
            if (!TryParseBoundedNumber(emStrProp, "emissionStrength", 0.0, 1000.0, out var emStrength, out var numErr))
            {
                errors.Add(numErr);
                return;
            }

            payload["emissionStrength"] = emStrength;
            hasAnyProperty = true;
        }

        var textureFields = new[]
        {
            ("diffusePath", GetString(root, paramsObj, "diffusePath") ?? GetString(root, paramsObj, "baseColorPath") ?? GetString(root, paramsObj, "albedoPath")),
            ("roughnessPath", GetString(root, paramsObj, "roughnessPath")),
            ("metallicPath", GetString(root, paramsObj, "metallicPath")),
            ("normalPath", GetString(root, paramsObj, "normalPath")),
            ("bumpPath", GetString(root, paramsObj, "bumpPath")),
            ("opacityPath", GetString(root, paramsObj, "opacityPath") ?? GetString(root, paramsObj, "alphaPath")),
            ("aoPath", GetString(root, paramsObj, "aoPath")),
            ("emissionPath", GetString(root, paramsObj, "emissionPath"))
        };

        foreach (var (texKey, texVal) in textureFields)
        {
            if (!string.IsNullOrWhiteSpace(texVal))
            {
                payload[texKey] = texVal.Trim();
                hasAnyProperty = true;
                hasExtendedSwapOption = true;
            }
        }

        if (TryGetProperty(root, paramsObj, "tintTexture", out var tintEl) && tintEl.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            payload["tintTexture"] = tintEl.GetBoolean();
            hasExtendedSwapOption = true;
        }

        var jobDir = GetString(root, paramsObj, "jobDir") ?? GetString(root, paramsObj, "taskDir");
        if (!string.IsNullOrWhiteSpace(jobDir))
        {
            payload["jobDir"] = jobDir.Trim();
            hasExtendedSwapOption = true;
        }

        var specPath = GetString(root, paramsObj, "materialsSpecPath");
        if (!string.IsNullOrWhiteSpace(specPath))
        {
            payload["materialsSpecPath"] = specPath.Trim();
            hasExtendedSwapOption = true;
        }

        if (!hasAnyProperty)
        {
            errors.Add("Рецепт material_swap должен задавать хотя бы одно свойство (baseColor, preset, presetPath, roughness, metallic, cutoutOpacity, ior, specular, emissionColor, emissionStrength или карту текстур *_Path).");
            return;
        }

        var stepAction = isDaz
            ? "set_surface_material"
            : (hasExtendedSwapOption ? "material_texture_swap" : "assign_pbr_material");
        payload["action"] = stepAction;
        steps.Add(new CompiledRecipeStep(station, stepAction, payload));
    }

    private static void CompileConvertModel(
        JsonElement root,
        JsonElement paramsObj,
        NodeType station,
        string? target,
        List<CompiledRecipeStep> steps,
        List<string> errors)
    {
        var sourcePath = GetString(root, paramsObj, "sourcePath");
        var exportPath = GetString(root, paramsObj, "exportPath") ?? GetString(root, paramsObj, "path");
        var sourceGenRaw = GetString(root, paramsObj, "sourceGeneration") ?? GetString(root, paramsObj, "sourceSkeleton");
        var targetGenRaw = GetString(root, paramsObj, "targetGeneration") ?? GetString(root, paramsObj, "targetSkeleton");
        var engineRaw = GetString(root, paramsObj, "targetEngine");
        var isGenesisTargetFromEngine = !string.IsNullOrWhiteSpace(engineRaw)
            && (BoneMappingService.TryParseGenesisSkeleton(engineRaw, out _)
                || NormalizeToken(engineRaw) is "daz" or "dazstudio" or "genesis");

        var isCrossGenesis = !string.IsNullOrWhiteSpace(targetGenRaw)
            || !string.IsNullOrWhiteSpace(sourceGenRaw)
            || isGenesisTargetFromEngine;

        if (isCrossGenesis)
        {
            if (station == NodeType.DAZ)
            {
                errors.Add("Межпоколенческая конвертация Genesis <-> Genesis (T/A-Pose, Apply Pose as Rest Pose и ремаппинг костей) выполняется в Blender. Укажите \"station\": \"blender\" или передайте сцену через request_hub_handoff -> Blender.");
                return;
            }

            var rawTargetGen = !string.IsNullOrWhiteSpace(targetGenRaw)
                ? targetGenRaw
                : (BoneMappingService.TryParseGenesisSkeleton(engineRaw, out _) ? engineRaw : null);
            if (!BoneMappingService.TryParseGenesisSkeleton(rawTargetGen, out var targetGenesisSkeleton))
            {
                errors.Add($"Для конвертации Genesis <-> Genesis в convert_model укажите корректный targetGeneration (G1..G9, Genesis8Female, Genesis9; получено: '{rawTargetGen ?? engineRaw}').");
                return;
            }

            SkeletonType? sourceGenesisSkeleton = null;
            if (!string.IsNullOrWhiteSpace(sourceGenRaw))
            {
                if (!BoneMappingService.TryParseGenesisSkeleton(sourceGenRaw, out var parsedSrc))
                {
                    errors.Add($"Некорректный sourceGeneration '{sourceGenRaw}' в convert_model. Доступны поколения G1..G9 (например: G3, G8F, Genesis9).");
                    return;
                }
                sourceGenesisSkeleton = parsedSrc;
            }

            var genLimitWeights = GetInt(root, paramsObj, "limitWeights") ?? 8;
            if (genLimitWeights is < 1 or > 16)
            {
                errors.Add("Параметр limitWeights для Genesis-конвертации должен быть в диапазоне 1..16.");
                return;
            }

            var genBakeAnim = GetBool(root, paramsObj, "bakeAnim", defaultValue: true);
            if (!string.IsNullOrWhiteSpace(sourcePath))
            {
                steps.Add(new CompiledRecipeStep(
                    NodeType.Blender,
                    "import_fbx",
                    new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["action"] = "import_fbx",
                        ["path"] = sourcePath.Trim(),
                        ["useAnim"] = genBakeAnim
                    }));
            }

            var convertPayload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["action"] = "convert_genesis",
                ["targetGeneration"] = targetGenesisSkeleton.ToString(),
                ["convertPose"] = GetBool(root, paramsObj, "convertPose", defaultValue: true),
                ["remapBones"] = GetBool(root, paramsObj, "remapBones", defaultValue: true),
                ["fitClothing"] = GetBool(root, paramsObj, "fitClothing", defaultValue: false),
                ["shrinkwrap"] = GetBool(root, paramsObj, "shrinkwrap", defaultValue: true),
                ["transferWeights"] = GetBool(root, paramsObj, "transferWeights", defaultValue: true),
                ["correctiveSmooth"] = GetBool(root, paramsObj, "correctiveSmooth", defaultValue: true),
                ["cleanupBoneSuffixes"] = GetBool(root, paramsObj, "cleanupBoneSuffixes", defaultValue: true),
                ["forceMergeTwistToParent"] = GetBool(root, paramsObj, "forceMergeTwistToParent", defaultValue: false),
                ["preservePectoralBones"] = GetBool(root, paramsObj, "preservePectoralBones", defaultValue: true),
                ["limitWeights"] = genLimitWeights,
                ["selectedOnly"] = GetBool(root, paramsObj, "selectedOnly", defaultValue: false),
                ["bakeAnim"] = genBakeAnim,
                ["runQa"] = GetBool(root, paramsObj, "runQa", defaultValue: true)
            };

            if (!string.IsNullOrWhiteSpace(target))
            {
                convertPayload["target"] = target.Trim();
            }
            if (sourceGenesisSkeleton.HasValue)
            {
                convertPayload["sourceGeneration"] = sourceGenesisSkeleton.Value.ToString();
            }
            if (!string.IsNullOrWhiteSpace(exportPath))
            {
                convertPayload["exportPath"] = exportPath.Trim();
            }
            var bodyTarget = GetString(root, paramsObj, "bodyTarget");
            if (!string.IsNullOrWhiteSpace(bodyTarget))
            {
                convertPayload["bodyTarget"] = bodyTarget.Trim();
            }
            var shrinkwrapOffset = GetDouble(root, paramsObj, "shrinkwrapOffset");
            if (shrinkwrapOffset.HasValue)
            {
                convertPayload["shrinkwrapOffset"] = shrinkwrapOffset.Value;
            }
            if (TryGetProperty(root, paramsObj, "meshes", out var meshesProp) && meshesProp.ValueKind == JsonValueKind.Array)
            {
                var meshList = new List<string>();
                foreach (var item in meshesProp.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                    {
                        meshList.Add(item.GetString()!.Trim());
                    }
                }
                if (meshList.Count > 0)
                {
                    convertPayload["meshes"] = meshList;
                }
            }
            if (TryGetProperty(root, paramsObj, "clothingItems", out var clothingProp) && clothingProp.ValueKind == JsonValueKind.Array)
            {
                var clothingList = new List<string>();
                foreach (var item in clothingProp.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                    {
                        clothingList.Add(item.GetString()!.Trim());
                    }
                }
                if (clothingList.Count > 0)
                {
                    convertPayload["clothingItems"] = clothingList;
                }
            }

            steps.Add(new CompiledRecipeStep(NodeType.Blender, "convert_genesis", convertPayload));
            return;
        }

        if (station == NodeType.DAZ)
        {
            var dazImportPath = !string.IsNullOrWhiteSpace(sourcePath) ? sourcePath : exportPath;
            if (string.IsNullOrWhiteSpace(dazImportPath))
            {
                errors.Add("Для DAZ в рецепте convert_model требуется параметр sourcePath или path (импортируемый .fbx/.bvh/.obj).");
                return;
            }

            steps.Add(new CompiledRecipeStep(
                NodeType.DAZ,
                "import_3d_file",
                new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["action"] = "import_3d_file",
                    ["path"] = dazImportPath.Trim()
                }));
            return;
        }

        engineRaw ??= "modkit";
        var engineNorm = NormalizeToken(engineRaw);
        var exportAction = engineNorm switch
        {
            "modkit" or "inzoi" => "export_modkit_fbx",
            "ue5" or "unreal" or "unrealengine5" => "export_ue5_fbx",
            "unity" => "export_unity_fbx",
            _ => null
        };

        if (exportAction is null)
        {
            errors.Add($"Неподдерживаемый targetEngine '{engineRaw}' в convert_model. Доступны: modkit, inzoi, ue5, unity (или укажите targetGeneration для Genesis G1–G9).");
            return;
        }

        if (string.IsNullOrWhiteSpace(exportPath))
        {
            errors.Add("Для Blender в рецепте convert_model обязателен параметр exportPath (или path) для экспорта FBX.");
            return;
        }

        var limitWeights = GetInt(root, paramsObj, "limitWeights") ?? 4;
        if (limitWeights is < 1 or > 8)
        {
            errors.Add("Параметр limitWeights в convert_model должен быть в диапазоне 1..8.");
            return;
        }

        var cleanupBoneSuffixes = GetBool(root, paramsObj, "cleanupBoneSuffixes", defaultValue: true);
        var ensureUv1 = GetBool(root, paramsObj, "ensureUv1", defaultValue: exportAction != "export_unity_fbx");
        var selectedOnly = GetBool(root, paramsObj, "selectedOnly", defaultValue: false);
        var bakeAnim = GetBool(root, paramsObj, "bakeAnim", defaultValue: true);

        if (!string.IsNullOrWhiteSpace(sourcePath))
        {
            steps.Add(new CompiledRecipeStep(
                NodeType.Blender,
                "import_fbx",
                new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["action"] = "import_fbx",
                    ["path"] = sourcePath.Trim(),
                    ["useAnim"] = bakeAnim
                }));
        }

        if (cleanupBoneSuffixes)
        {
            var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["action"] = "cleanup_bone_suffixes"
            };
            if (!string.IsNullOrWhiteSpace(target)) payload["target"] = target.Trim();
            steps.Add(new CompiledRecipeStep(NodeType.Blender, "cleanup_bone_suffixes", payload));
        }

        var limitPayload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["action"] = "limit_weights_and_normalize",
            ["limit"] = limitWeights
        };
        if (!string.IsNullOrWhiteSpace(target)) limitPayload["target"] = target.Trim();
        steps.Add(new CompiledRecipeStep(NodeType.Blender, "limit_weights_and_normalize", limitPayload));

        if (ensureUv1)
        {
            var uvPayload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["action"] = "ensure_uv1_lightmap"
            };
            if (!string.IsNullOrWhiteSpace(target)) uvPayload["target"] = target.Trim();
            steps.Add(new CompiledRecipeStep(NodeType.Blender, "ensure_uv1_lightmap", uvPayload));
        }

        steps.Add(new CompiledRecipeStep(
            NodeType.Blender,
            exportAction,
            new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["action"] = exportAction,
                ["path"] = exportPath.Trim(),
                ["selectedOnly"] = selectedOnly,
                ["bakeAnim"] = bakeAnim
            }));
    }

    private static void CompileTransformSpeciesHybrid(
        JsonElement root,
        JsonElement paramsObj,
        NodeType station,
        string? target,
        double floorZ,
        List<CompiledRecipeStep> steps,
        List<string> errors)
    {
        if (station == NodeType.DAZ)
        {
            errors.Add("Сборка гибридных существ transform_species_hybrid (обрезка, стыковка мешей и join арматур) выполняется в Blender. Укажите \"station\": \"blender\" или передайте сцену через request_hub_handoff -> Blender.");
            return;
        }

        var rawArchetype = GetString(root, paramsObj, "archetype")
            ?? GetString(root, paramsObj, "species")
            ?? GetString(root, paramsObj, "hybridType")
            ?? GetString(root, paramsObj, "targetSpecies");

        var catalog = HybridCreatureSpecService.LoadCatalog();
        if (!HybridCreatureSpecService.TryResolveSpec(rawArchetype, catalog, out var spec))
        {
            errors.Add($"Неизвестный или отсутствующий архетип гибрида '{rawArchetype}' в transform_species_hybrid. Доступны: centaur, fairy_winged, harpy, naga_lamia.");
            return;
        }

        if (!HybridCreatureSpecService.ValidateSpec(spec, out var specErrors))
        {
            foreach (var err in specErrors)
            {
                errors.Add(err);
            }
            return;
        }

        var upperPath = GetString(root, paramsObj, "upperPath") ?? GetString(root, paramsObj, "sourcePath");
        var lowerPath = GetString(root, paramsObj, "lowerPath") ?? GetString(root, paramsObj, "attachmentPath");

        if (!string.IsNullOrWhiteSpace(upperPath))
        {
            steps.Add(new CompiledRecipeStep(
                NodeType.Blender,
                "import_fbx",
                new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["action"] = "import_fbx",
                    ["path"] = upperPath.Trim()
                }));
        }

        if (!string.IsNullOrWhiteSpace(lowerPath))
        {
            steps.Add(new CompiledRecipeStep(
                NodeType.Blender,
                "import_fbx",
                new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["action"] = "import_fbx",
                    ["path"] = lowerPath.Trim()
                }));
        }

        var overrides = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(target))
        {
            overrides["target"] = target.Trim();
        }
        var upperObject = GetString(root, paramsObj, "upperObject");
        if (!string.IsNullOrWhiteSpace(upperObject))
        {
            overrides["upperObject"] = upperObject.Trim();
        }
        var lowerObject = GetString(root, paramsObj, "lowerObject");
        if (!string.IsNullOrWhiteSpace(lowerObject))
        {
            overrides["lowerObject"] = lowerObject.Trim();
        }

        if (TryGetProperty(root, paramsObj, "cutZ", out var cutZEl) && cutZEl.ValueKind == JsonValueKind.Number && cutZEl.TryGetDouble(out var cutZVal))
        {
            overrides["cutZ"] = cutZVal;
        }
        var seamMethod = GetString(root, paramsObj, "seamMethod");
        if (!string.IsNullOrWhiteSpace(seamMethod))
        {
            overrides["seamMethod"] = seamMethod.Trim();
        }

        if (TryGetProperty(root, paramsObj, "preserveShapeKeys", out var skEl) && skEl.ValueKind == JsonValueKind.False)
        {
            errors.Add("В transform_species_hybrid запрещено отключать сохранение Shape Keys лица (preserveShapeKeys должен быть true).");
            return;
        }
        if (TryGetProperty(root, paramsObj, "preserveFaceVertices", out var fvEl) && fvEl.ValueKind == JsonValueKind.False)
        {
            errors.Add("В transform_species_hybrid запрещено искажать вершины лица (preserveFaceVertices должен быть true).");
            return;
        }

        overrides["floorZ"] = floorZ;
        var exportPath = GetString(root, paramsObj, "exportPath") ?? GetString(root, paramsObj, "path");
        if (!string.IsNullOrWhiteSpace(exportPath))
        {
            overrides["exportPath"] = exportPath.Trim();
        }

        var payload = HybridCreatureSpecService.BuildAssembleHybridPayload(spec, overrides);
        steps.Add(new CompiledRecipeStep(NodeType.Blender, "assemble_hybrid_creature", payload));
    }

    private static bool TryResolveTargetStation(
        string? stationRaw,
        CopilotContext activeContext,
        out NodeType targetStation,
        out string error)
    {
        error = string.Empty;
        if (!string.IsNullOrWhiteSpace(stationRaw))
        {
            switch (NormalizeToken(stationRaw))
            {
                case "blender":
                    targetStation = NodeType.Blender;
                    return true;
                case "daz":
                case "dazstudio":
                    targetStation = NodeType.DAZ;
                    return true;
                default:
                    targetStation = NodeType.Blender;
                    error = $"Рецепты run_recipe поддерживают только станции Blender и DAZ (получено: '{stationRaw}').";
                    return false;
            }
        }

        if (activeContext == CopilotContext.Blender)
        {
            targetStation = NodeType.Blender;
            return true;
        }

        if (activeContext == CopilotContext.DAZ)
        {
            targetStation = NodeType.DAZ;
            return true;
        }

        targetStation = NodeType.Blender;
        error = $"Рецепты run_recipe поддерживают только станции Blender и DAZ (текущая станция: {activeContext}). Укажите station: \"blender\" или \"daz\".";
        return false;
    }

    private static bool TryParseVector3(JsonElement element, string label, out double[] vector, out string error)
    {
        vector = [];
        error = string.Empty;
        if (element.ValueKind != JsonValueKind.Array || element.GetArrayLength() != 3)
        {
            error = $"{label} должен быть массивом из 3 чисел [x, y, z].";
            return false;
        }

        var list = new double[3];
        var i = 0;
        foreach (var item in element.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Number || !item.TryGetDouble(out var v) || !double.IsFinite(v))
            {
                error = $"{label}[{i}] должен быть конечным числом.";
                return false;
            }

            list[i++] = v;
        }

        vector = list;
        return true;
    }

    private static bool TryParseRgbaColor(JsonElement element, string label, out double[] rgba, out string error)
    {
        rgba = [];
        error = string.Empty;

        if (element.ValueKind == JsonValueKind.String)
        {
            var raw = (element.GetString() ?? string.Empty).Trim();
            if (!raw.StartsWith('#'))
            {
                error = $"{label} строка должна быть hex-цветом (#RGB, #RRGGBB или #RRGGBBAA).";
                return false;
            }

            var hex = raw[1..];
            if (hex.Length == 3)
            {
                hex = string.Concat(hex[0], hex[0], hex[1], hex[1], hex[2], hex[2], "FF");
            }
            else if (hex.Length == 6)
            {
                hex += "FF";
            }
            else if (hex.Length != 8)
            {
                error = $"{label} hex-цвет '{raw}' должен иметь длину 3, 6 или 8 символов.";
                return false;
            }

            if (!uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var packed))
            {
                error = $"{label} содержит недопустимые hex-символы: '{raw}'.";
                return false;
            }

            var r = ((packed >> 24) & 0xFF) / 255.0;
            var g = ((packed >> 16) & 0xFF) / 255.0;
            var b = ((packed >> 8) & 0xFF) / 255.0;
            var a = (packed & 0xFF) / 255.0;
            rgba = [Math.Round(r, 4), Math.Round(g, 4), Math.Round(b, 4), Math.Round(a, 4)];
            return true;
        }

        if (element.ValueKind == JsonValueKind.Array)
        {
            var len = element.GetArrayLength();
            if (len is not (3 or 4))
            {
                error = $"{label} должен содержать 3 (RGB) или 4 (RGBA) числа в диапазоне 0..1.";
                return false;
            }

            var result = new double[4];
            result[3] = 1.0;
            var i = 0;
            foreach (var item in element.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Number || !item.TryGetDouble(out var ch) || !double.IsFinite(ch) || ch < 0.0 || ch > 1.0)
                {
                    error = $"{label}[{i}] должен быть числом в диапазоне 0..1.";
                    return false;
                }

                result[i++] = ch;
            }

            rgba = result;
            return true;
        }

        error = $"{label} должен быть массивом [r,g,b(,a)] или hex-строкой #RRGGBB.";
        return false;
    }

    private static bool TryParseBoundedNumber(
        JsonElement element,
        string label,
        double min,
        double max,
        out double value,
        out string error)
    {
        value = 0;
        error = string.Empty;
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetDouble(out var parsed) || !double.IsFinite(parsed))
        {
            error = $"{label} должен быть конечным числом.";
            return false;
        }

        if (parsed < min || parsed > max)
        {
            error = $"{label} ({parsed.ToString(CultureInfo.InvariantCulture)}) должен быть в диапазоне {min.ToString(CultureInfo.InvariantCulture)}..{max.ToString(CultureInfo.InvariantCulture)}.";
            return false;
        }

        value = parsed;
        return true;
    }

    private static bool TryGetProperty(JsonElement root, JsonElement paramsObj, string name, out JsonElement value)
    {
        if (paramsObj.ValueKind == JsonValueKind.Object && TryGetPropertyIgnoreCase(paramsObj, name, out value))
        {
            return true;
        }

        if (root.ValueKind == JsonValueKind.Object && TryGetPropertyIgnoreCase(root, name, out value))
        {
            return true;
        }

        value = default;
        return false;
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement obj, string name, out JsonElement value)
    {
        if (obj.TryGetProperty(name, out value))
        {
            return true;
        }

        foreach (var prop in obj.EnumerateObject())
        {
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = prop.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string? GetString(JsonElement root, JsonElement paramsObj, string name)
    {
        return TryGetProperty(root, paramsObj, name, out var el) && el.ValueKind == JsonValueKind.String
            ? el.GetString()
            : null;
    }

    private static bool GetBool(JsonElement root, JsonElement paramsObj, string name, bool defaultValue)
    {
        if (!TryGetProperty(root, paramsObj, name, out var el))
        {
            return defaultValue;
        }

        return el.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => defaultValue
        };
    }

    private static int? GetInt(JsonElement root, JsonElement paramsObj, string name)
    {
        return TryGetProperty(root, paramsObj, name, out var el) && el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out var val)
            ? val
            : null;
    }

    private static double? GetDouble(JsonElement root, JsonElement paramsObj, string name)
    {
        return TryGetProperty(root, paramsObj, name, out var el) && el.ValueKind == JsonValueKind.Number && el.TryGetDouble(out var val)
            ? val
            : null;
    }

    private static string NormalizeToken(string raw)
    {
        return new string(raw
            .Where(ch => ch != '_' && ch != '-' && !char.IsWhiteSpace(ch))
            .Select(char.ToLowerInvariant)
            .ToArray());
    }

    private static CompiledRecipePlan InvalidPlan(
        PipelineRecipeType? recipeType,
        NodeType station,
        IReadOnlyList<string> errors,
        IReadOnlyList<string> warnings)
    {
        return new CompiledRecipePlan(
            IsValid: false,
            RecipeType: recipeType,
            TargetStation: station,
            Target: null,
            ValidateQa: true,
            RenderQa: false,
            RenderQaOnFail: true,
            QaFocus: null,
            FloorZ: 0.0,
            Steps: [],
            Errors: errors,
            Warnings: warnings);
    }
}
