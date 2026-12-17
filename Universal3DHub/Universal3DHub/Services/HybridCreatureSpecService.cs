using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public static class HybridCreatureSpecService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static string ToArchetypeId(HybridArchetype archetype) => archetype switch
    {
        HybridArchetype.Centaur => "centaur",
        HybridArchetype.FairyWinged => "fairy_winged",
        HybridArchetype.Harpy => "harpy",
        HybridArchetype.NagaLamia => "naga_lamia",
        _ => "centaur"
    };

    public static bool TryParseArchetype(string? raw, out HybridArchetype archetype)
    {
        archetype = default;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var token = NormalizeToken(raw);
        switch (token)
        {
            case "centaur":
            case "кентавр":
            case "horsehybrid":
                archetype = HybridArchetype.Centaur;
                return true;

            case "fairywinged":
            case "fairy":
            case "winged":
            case "фея":
            case "крылья":
            case "эльфкрылья":
                archetype = HybridArchetype.FairyWinged;
                return true;

            case "harpy":
            case "гарпия":
            case "birdhybrid":
            case "сирин":
                archetype = HybridArchetype.Harpy;
                return true;

            case "nagalamia":
            case "naga":
            case "lamia":
            case "нага":
            case "ламия":
            case "змея":
            case "snakehybrid":
                archetype = HybridArchetype.NagaLamia;
                return true;

            default:
                return false;
        }
    }

    public static HybridCreatureCatalog LoadCatalog(string? explicitPathOrRoot = null)
    {
        var candidatePath = ResolveCatalogPath(explicitPathOrRoot);
        if (!string.IsNullOrWhiteSpace(candidatePath) && File.Exists(candidatePath))
        {
            var json = File.ReadAllText(candidatePath);
            var parsed = JsonSerializer.Deserialize<HybridCreatureCatalog>(json, JsonOptions);
            if (parsed is not null && parsed.Profiles.Count > 0)
            {
                return parsed;
            }
        }

        return CreateBuiltInFallbackCatalog();
    }

    public static bool TryResolveSpec(
        string? rawArchetypeOrAlias,
        HybridCreatureCatalog? catalog,
        out HybridCreatureSpec spec)
    {
        spec = new HybridCreatureSpec();
        if (string.IsNullOrWhiteSpace(rawArchetypeOrAlias))
        {
            return false;
        }

        catalog ??= LoadCatalog();

        if (TryParseArchetype(rawArchetypeOrAlias, out var archetype))
        {
            var id = ToArchetypeId(archetype);
            if (catalog.Profiles.TryGetValue(id, out var foundById))
            {
                spec = foundById;
                return true;
            }
        }

        var queryToken = NormalizeToken(rawArchetypeOrAlias);
        foreach (var profile in catalog.Profiles.Values)
        {
            if (NormalizeToken(profile.Archetype) == queryToken
                || profile.Aliases.Any(a => NormalizeToken(a) == queryToken))
            {
                spec = profile;
                return true;
            }
        }

        return false;
    }

    public static bool ValidateSpec(HybridCreatureSpec? spec, out IReadOnlyList<string> errors)
    {
        var err = new List<string>();
        if (spec is null)
        {
            err.Add("Спецификация гибрида отсутствует.");
            errors = err;
            return false;
        }

        if (string.IsNullOrWhiteSpace(spec.Archetype))
        {
            err.Add("В HybridCreatureSpec не задано поле archetype.");
        }

        if (spec.UpperCut.KeepBones.Count == 0)
        {
            err.Add($"Профиль '{spec.Archetype}' должен содержать keepBones для верхней модели.");
        }

        if (spec.LowerCut.KeepBones.Count == 0)
        {
            err.Add($"Профиль '{spec.Archetype}' должен содержать keepBones для нижней/присоединяемой части.");
        }

        if (string.IsNullOrWhiteSpace(spec.Seam.Method))
        {
            err.Add($"Профиль '{spec.Archetype}' должен задавать метод стыковки seam.method.");
        }

        if (!spec.Seam.PreserveFaceVertices || !spec.Seam.PreserveShapeKeys)
        {
            err.Add($"Профиль '{spec.Archetype}' обязан сохранять лицо и Shape Keys (preserveFaceVertices/preserveShapeKeys = true).");
        }

        if (string.IsNullOrWhiteSpace(spec.RigJoin.PrimaryAttachBone))
        {
            err.Add($"Профиль '{spec.Archetype}' должен задавать primaryAttachBone.");
        }

        if (spec.RigJoin.LimitWeights is < 1 or > 8)
        {
            err.Add($"Профиль '{spec.Archetype}' имеет недопустимый limitWeights={spec.RigJoin.LimitWeights} (ожидается 1..8).");
        }

        if (spec.Seam.SmoothBandWidthMeters <= 0 || spec.Seam.SmoothBandWidthMeters > 0.5)
        {
            err.Add($"Профиль '{spec.Archetype}' имеет некорректную ширину полосы сглаживания шва smoothBandWidthMeters={spec.Seam.SmoothBandWidthMeters}.");
        }

        errors = err;
        return err.Count == 0;
    }

    public static Dictionary<string, object?> BuildAssembleHybridPayload(
        HybridCreatureSpec spec,
        IReadOnlyDictionary<string, object?>? overrides = null)
    {
        var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["action"] = "assemble_hybrid_creature",
            ["archetype"] = spec.Archetype,
            ["humanGenderHint"] = spec.HumanGenderHint,
            ["upperCut"] = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["sourceRole"] = spec.UpperCut.SourceRole,
                ["keepBones"] = spec.UpperCut.KeepBones.ToArray(),
                ["discardBones"] = spec.UpperCut.DiscardBones.ToArray(),
                ["cutPlane"] = spec.UpperCut.CutPlane,
                ["defaultCutZRatio"] = spec.UpperCut.DefaultCutZRatio,
                ["keepAboveCut"] = spec.UpperCut.KeepAboveCut
            },
            ["lowerCut"] = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["sourceRole"] = spec.LowerCut.SourceRole,
                ["keepBones"] = spec.LowerCut.KeepBones.ToArray(),
                ["discardBones"] = spec.LowerCut.DiscardBones.ToArray(),
                ["cutPlane"] = spec.LowerCut.CutPlane,
                ["defaultCutZRatio"] = spec.LowerCut.DefaultCutZRatio,
                ["keepAboveCut"] = spec.LowerCut.KeepAboveCut
            },
            ["seam"] = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["upperRingZone"] = spec.Seam.UpperRingZone,
                ["lowerRingZone"] = spec.Seam.LowerRingZone,
                ["method"] = spec.Seam.Method,
                ["smoothIterations"] = spec.Seam.SmoothIterations,
                ["smoothBandWidthMeters"] = spec.Seam.SmoothBandWidthMeters,
                ["autoScaleToMatchRing"] = spec.Seam.AutoScaleToMatchRing,
                ["preserveFaceVertices"] = spec.Seam.PreserveFaceVertices,
                ["preserveShapeKeys"] = spec.Seam.PreserveShapeKeys
            },
            ["rigJoin"] = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["primaryAttachBone"] = spec.RigJoin.PrimaryAttachBone,
                ["dazAttachBone"] = spec.RigJoin.DazAttachBone,
                ["secondaryAttachBone"] = spec.RigJoin.SecondaryAttachBone,
                ["transferWeightsAtSeam"] = spec.RigJoin.TransferWeightsAtSeam,
                ["weightTransferRadiusMeters"] = spec.RigJoin.WeightTransferRadiusMeters,
                ["limitWeights"] = spec.RigJoin.LimitWeights,
                ["boneChains"] = spec.RigJoin.BoneChains.ToDictionary(
                    kv => kv.Key,
                    kv => (object)kv.Value.ToArray(),
                    StringComparer.OrdinalIgnoreCase)
            },
            ["floorAlignment"] = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["alignToFloorZ"] = spec.FloorAlignment.AlignToFloorZ,
                ["floorZ"] = spec.FloorAlignment.FloorZ,
                ["autoAdjustLegHeightToFloor"] = spec.FloorAlignment.AutoAdjustLegHeightToFloor
            }
        };

        if (overrides is not null)
        {
            foreach (var (key, val) in overrides)
            {
                if (string.IsNullOrWhiteSpace(key)
                    || string.Equals(key, "tool", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(key, "station", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(key, "recipe", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(key, "archetype", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                payload[key] = val;
            }
        }

        payload["archetype"] = spec.Archetype;
        payload["action"] = "assemble_hybrid_creature";
        return payload;
    }

    private static string? ResolveCatalogPath(string? explicitPathOrRoot)
    {
        if (!string.IsNullOrWhiteSpace(explicitPathOrRoot))
        {
            if (File.Exists(explicitPathOrRoot))
            {
                return explicitPathOrRoot;
            }

            var inDocs = Path.Combine(explicitPathOrRoot, "Docs", "hybrid_creature_profiles.json");
            if (File.Exists(inDocs))
            {
                return inDocs;
            }

            var directInDir = Path.Combine(explicitPathOrRoot, "hybrid_creature_profiles.json");
            if (File.Exists(directInDir))
            {
                return directInDir;
            }
        }

        var bundled = Path.Combine(AppContext.BaseDirectory, "Docs", "hybrid_creature_profiles.json");
        if (File.Exists(bundled))
        {
            return bundled;
        }

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "Docs", "hybrid_creature_profiles.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }

        return null;
    }

    private static string NormalizeToken(string raw)
    {
        return new string(raw
            .Where(ch => ch != '_' && ch != '-' && !char.IsWhiteSpace(ch))
            .Select(char.ToLowerInvariant)
            .ToArray());
    }

    private static HybridCreatureCatalog CreateBuiltInFallbackCatalog()
    {
        return new HybridCreatureCatalog
        {
            SchemaVersion = "1.0.0",
            Description = "Встроенный словарь профилей гибридных существ (T-019a)",
            Profiles = new Dictionary<string, HybridCreatureSpec>(StringComparer.OrdinalIgnoreCase)
            {
                ["centaur"] = new()
                {
                    Archetype = "centaur",
                    DisplayName = "Кентавр (торс человека + корпус лошади)",
                    Aliases = ["centaur", "кентавр"],
                    HumanGenderHint = "male",
                    UpperCut = new() { SourceRole = "human_upper", KeepBones = ["head", "spine_01", "spine_03", "abdomenLower"], DiscardBones = ["thigh_l", "thigh_r", "calf_l", "calf_r", "foot_l", "foot_r"], CutPlane = "waist_below_spine_01", DefaultCutZRatio = 0.54, KeepAboveCut = true },
                    LowerCut = new() { SourceRole = "equine_body", KeepBones = ["horse_pelvis", "horse_spine_01", "horse_chest"], DiscardBones = ["horse_neck", "horse_head"], CutPlane = "withers_front_chest", DefaultCutZRatio = 0.72, KeepAboveCut = false },
                    Seam = new() { UpperRingZone = "waist_ring_spine_01", LowerRingZone = "withers_ring_horse_chest", Method = "bridge_edge_loops", SmoothIterations = 6, SmoothBandWidthMeters = 0.06, AutoScaleToMatchRing = true, PreserveFaceVertices = true, PreserveShapeKeys = true },
                    RigJoin = new() { PrimaryAttachBone = "pelvis", DazAttachBone = "abdomenLower", SecondaryAttachBone = "horse_chest", TransferWeightsAtSeam = true, WeightTransferRadiusMeters = 0.08, LimitWeights = 4, BoneChains = new(StringComparer.OrdinalIgnoreCase) { ["equineSpine"] = ["horse_pelvis", "horse_spine_01", "horse_spine_02", "horse_chest"], ["equineLegs"] = ["horse_leg_fl_1", "horse_leg_fr_1", "horse_leg_bl_1", "horse_leg_br_1"], ["tail"] = ["tail_01", "tail_02", "tail_03", "tail_04"] } },
                    FloorAlignment = new() { AlignToFloorZ = true, FloorZ = 0.0, AutoAdjustLegHeightToFloor = false },
                    QaChecks = ["no_open_seam_holes", "preserve_human_face_shapekeys", "floor_z_contact"]
                },
                ["fairy_winged"] = new()
                {
                    Archetype = "fairy_winged",
                    DisplayName = "Крылатая фея (человек + пара крыльев на спине)",
                    Aliases = ["fairy_winged", "fairy", "фея"],
                    HumanGenderHint = "female",
                    UpperCut = new() { SourceRole = "human_full", KeepBones = ["pelvis", "spine_03", "head"], DiscardBones = [], CutPlane = "none_full_body", DefaultCutZRatio = 0.0, KeepAboveCut = true },
                    LowerCut = new() { SourceRole = "wings_pair", KeepBones = ["wing_l_1", "wing_l_2", "wing_l_3", "wing_l_4", "wing_r_1", "wing_r_2", "wing_r_3", "wing_r_4"], DiscardBones = [], CutPlane = "wing_root_scapula", DefaultCutZRatio = 0.0, KeepAboveCut = true },
                    Seam = new() { UpperRingZone = "upper_back_spine_03_scapula", LowerRingZone = "wing_root_sockets_lr", Method = "attach_and_blend", SmoothIterations = 3, SmoothBandWidthMeters = 0.035, AutoScaleToMatchRing = false, PreserveFaceVertices = true, PreserveShapeKeys = true },
                    RigJoin = new() { PrimaryAttachBone = "spine_03", DazAttachBone = "chestUpper", SecondaryAttachBone = "spine_04", TransferWeightsAtSeam = true, WeightTransferRadiusMeters = 0.045, LimitWeights = 4, BoneChains = new(StringComparer.OrdinalIgnoreCase) { ["wingLeft"] = ["wing_l_1", "wing_l_2", "wing_l_3", "wing_l_4"], ["wingRight"] = ["wing_r_1", "wing_r_2", "wing_r_3", "wing_r_4"] } },
                    FloorAlignment = new() { AlignToFloorZ = true, FloorZ = 0.0, AutoAdjustLegHeightToFloor = false },
                    QaChecks = ["wings_parented_to_spine_03", "preserve_human_face_shapekeys"]
                },
                ["harpy"] = new()
                {
                    Archetype = "harpy",
                    DisplayName = "Гарпия (верх/лицо женщины + крылья и птичьи ноги/когти)",
                    Aliases = ["harpy", "гарпия"],
                    HumanGenderHint = "female",
                    UpperCut = new() { SourceRole = "human_torso_and_face", KeepBones = ["head", "spine_03", "pelvis"], DiscardBones = ["thigh_l", "thigh_r", "calf_l", "calf_r", "foot_l", "foot_r", "upperarm_l", "upperarm_r"], CutPlane = "pelvis_hip_thigh_socket", DefaultCutZRatio = 0.46, KeepAboveCut = true },
                    LowerCut = new() { SourceRole = "avian_wings_and_talons", KeepBones = ["wing_l_1", "wing_l_2", "wing_l_3", "wing_l_4", "wing_r_1", "wing_r_2", "wing_r_3", "wing_r_4", "bird_thigh_l", "bird_shin_l", "bird_tarsus_l", "bird_talon_l_1", "bird_thigh_r", "bird_shin_r", "bird_tarsus_r", "bird_talon_r_1"], DiscardBones = ["bird_head", "bird_beak"], CutPlane = "thigh_knee_socket_and_shoulder", DefaultCutZRatio = 0.50, KeepAboveCut = false },
                    Seam = new() { UpperRingZone = "pelvis_thigh_sockets_and_clavicles", LowerRingZone = "avian_thigh_and_wing_roots", Method = "bridge_edge_loops", SmoothIterations = 5, SmoothBandWidthMeters = 0.045, AutoScaleToMatchRing = true, PreserveFaceVertices = true, PreserveShapeKeys = true },
                    RigJoin = new() { PrimaryAttachBone = "pelvis", DazAttachBone = "pelvis", SecondaryAttachBone = "spine_03", TransferWeightsAtSeam = true, WeightTransferRadiusMeters = 0.06, LimitWeights = 4, BoneChains = new(StringComparer.OrdinalIgnoreCase) { ["wingLeft"] = ["wing_l_1", "wing_l_2", "wing_l_3", "wing_l_4"], ["wingRight"] = ["wing_r_1", "wing_r_2", "wing_r_3", "wing_r_4"], ["talonLegLeft"] = ["bird_thigh_l", "bird_shin_l", "bird_tarsus_l", "bird_talon_l_1"], ["talonLegRight"] = ["bird_thigh_r", "bird_shin_r", "bird_tarsus_r", "bird_talon_r_1"] } },
                    FloorAlignment = new() { AlignToFloorZ = true, FloorZ = 0.0, AutoAdjustLegHeightToFloor = true },
                    QaChecks = ["talons_contact_floor_z0", "wings_parented_to_spine_03", "preserve_human_face_shapekeys"]
                },
                ["naga_lamia"] = new()
                {
                    Archetype = "naga_lamia",
                    DisplayName = "Нага / Ламия (верх женщины + змеиный хвост)",
                    Aliases = ["naga_lamia", "naga", "lamia", "нага", "ламия"],
                    HumanGenderHint = "female",
                    UpperCut = new() { SourceRole = "human_torso_and_hips", KeepBones = ["head", "spine_01", "spine_03", "pelvis"], DiscardBones = ["thigh_l", "thigh_r", "calf_l", "calf_r", "foot_l", "foot_r"], CutPlane = "pelvis_hip_cut", DefaultCutZRatio = 0.48, KeepAboveCut = true },
                    LowerCut = new() { SourceRole = "serpent_tail_body", KeepBones = ["tail_01", "tail_02", "tail_03", "tail_04", "tail_05", "tail_06", "tail_07", "tail_08", "tail_09", "tail_10", "tail_11", "tail_12"], DiscardBones = ["snake_head", "snake_jaw"], CutPlane = "serpent_anterior_collar", DefaultCutZRatio = 0.85, KeepAboveCut = false },
                    Seam = new() { UpperRingZone = "pelvis_waist_ring", LowerRingZone = "serpent_anterior_collar_ring", Method = "bridge_edge_loops", SmoothIterations = 6, SmoothBandWidthMeters = 0.055, AutoScaleToMatchRing = true, PreserveFaceVertices = true, PreserveShapeKeys = true },
                    RigJoin = new() { PrimaryAttachBone = "pelvis", DazAttachBone = "pelvis", SecondaryAttachBone = "spine_01", TransferWeightsAtSeam = true, WeightTransferRadiusMeters = 0.075, LimitWeights = 4, BoneChains = new(StringComparer.OrdinalIgnoreCase) { ["serpentTail"] = ["tail_01", "tail_02", "tail_03", "tail_04", "tail_05", "tail_06", "tail_07", "tail_08", "tail_09", "tail_10", "tail_11", "tail_12"] } },
                    FloorAlignment = new() { AlignToFloorZ = true, FloorZ = 0.0, AutoAdjustLegHeightToFloor = true },
                    QaChecks = ["tail_chain_12_bones_parented_to_pelvis", "preserve_human_face_shapekeys", "floor_z_contact"]
                }
            }
        };
    }
}
