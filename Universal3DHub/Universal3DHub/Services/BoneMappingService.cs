using System.IO;
using System.Text.Json;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public sealed class BoneMappingService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public BoneMappingDocument LoadMapping(string mappingFilePath)
    {
        if (string.IsNullOrWhiteSpace(mappingFilePath) || !File.Exists(mappingFilePath))
        {
            throw new FileNotFoundException($"Файл соответствия костей не найден: {mappingFilePath}", mappingFilePath);
        }

        var json = File.ReadAllText(mappingFilePath);
        return JsonSerializer.Deserialize<BoneMappingDocument>(json, JsonOptions)
            ?? throw new InvalidDataException($"Некорректный формат bone_mapping.json: {mappingFilePath}");
    }

    public static (ToModKitMappingSection ToModKit, ToDazMappingSection ToDaz, string ProfileName) ResolveMappingSections(
        BoneMappingDocument doc,
        TransferDirection direction,
        SkeletonType currentSkeleton,
        SkeletonType targetSkeleton)
    {
        var dazSkeleton = direction == TransferDirection.ToDaz ? targetSkeleton : currentSkeleton;
        var key = dazSkeleton.ToString();
        if (dazSkeleton != SkeletonType.None
            && dazSkeleton != SkeletonType.InzoiBase
            && doc.Profiles.TryGetValue(key, out var profile))
        {
            return (profile.ToModKit, profile.ToDaz, key);
        }

        return (doc.ToModKit, doc.ToDaz, string.IsNullOrWhiteSpace(doc.SourceSkeleton) ? "Genesis8Female" : doc.SourceSkeleton);
    }

    public static TargetSkeletonProfile? ResolveTargetProfile(BoneMappingDocument doc, SkeletonType targetSkeleton)
    {
        var key = targetSkeleton.ToString();
        if (doc.TargetProfiles.TryGetValue(key, out var tp))
        {
            return tp;
        }
        return doc.TargetProfiles.TryGetValue("InzoiBase", out var fallback) ? fallback : null;
    }

    public static bool IsGenesisSkeleton(SkeletonType skeleton) => skeleton is
        SkeletonType.Genesis1Female or SkeletonType.Genesis1Male or
        SkeletonType.Genesis2Female or SkeletonType.Genesis2Male or
        SkeletonType.Genesis3Female or SkeletonType.Genesis3Male or
        SkeletonType.Genesis8Female or SkeletonType.Genesis8Male or
        SkeletonType.Genesis9;

    public static bool TryParseGenesisSkeleton(string? raw, out SkeletonType skeleton)
    {
        skeleton = SkeletonType.None;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        if (Enum.TryParse<SkeletonType>(raw.Trim(), ignoreCase: true, out var directParsed)
            && IsGenesisSkeleton(directParsed))
        {
            skeleton = directParsed;
            return true;
        }

        var token = new string(raw
            .Where(ch => ch != '_' && ch != '-' && !char.IsWhiteSpace(ch))
            .Select(char.ToLowerInvariant)
            .ToArray());

        switch (token)
        {
            case "g1":
            case "g1f":
            case "genesis1":
            case "genesis1f":
            case "genesis1female":
                skeleton = SkeletonType.Genesis1Female;
                return true;
            case "g1m":
            case "genesis1m":
            case "genesis1male":
                skeleton = SkeletonType.Genesis1Male;
                return true;
            case "g2":
            case "g2f":
            case "genesis2":
            case "genesis2f":
            case "genesis2female":
                skeleton = SkeletonType.Genesis2Female;
                return true;
            case "g2m":
            case "genesis2m":
            case "genesis2male":
                skeleton = SkeletonType.Genesis2Male;
                return true;
            case "g3":
            case "g3f":
            case "genesis3":
            case "genesis3f":
            case "genesis3female":
                skeleton = SkeletonType.Genesis3Female;
                return true;
            case "g3m":
            case "genesis3m":
            case "genesis3male":
                skeleton = SkeletonType.Genesis3Male;
                return true;
            case "g8":
            case "g8f":
            case "genesis8":
            case "genesis8f":
            case "genesis8female":
                skeleton = SkeletonType.Genesis8Female;
                return true;
            case "g8m":
            case "genesis8m":
            case "genesis8male":
                skeleton = SkeletonType.Genesis8Male;
                return true;
            case "g9":
            case "g9f":
            case "g9m":
            case "genesis9":
            case "genesis9female":
            case "genesis9male":
                skeleton = SkeletonType.Genesis9;
                return true;
            default:
                return false;
        }
    }

    public static CrossGenesisPoseDelta ResolveCrossGenesisPoseDelta(
        BoneMappingDocument doc,
        SkeletonType sourceSkeleton,
        SkeletonType targetSkeleton)
    {
        if (!IsGenesisSkeleton(sourceSkeleton) || !IsGenesisSkeleton(targetSkeleton))
        {
            return new CrossGenesisPoseDelta("Unknown", "Unknown", 0.0, 0.0, 0.0, 1.0);
        }

        if (sourceSkeleton == targetSkeleton)
        {
            var sameProfile = doc.Profiles.TryGetValue(sourceSkeleton.ToString(), out var sp)
                ? sp.ReferencePoseDelta.DazPose
                : "A-Pose";
            var samePose = string.IsNullOrWhiteSpace(sameProfile) ? "A-Pose" : sameProfile;
            return new CrossGenesisPoseDelta(samePose, samePose, 0.0, 0.0, 0.0, 1.0);
        }

        doc.Profiles.TryGetValue(sourceSkeleton.ToString(), out var srcProfile);
        doc.Profiles.TryGetValue(targetSkeleton.ToString(), out var tgtProfile);

        var srcDelta = srcProfile?.ReferencePoseDelta;
        var tgtDelta = tgtProfile?.ReferencePoseDelta;

        var srcPose = !string.IsNullOrWhiteSpace(srcDelta?.DazPose) ? srcDelta.DazPose : "A-Pose";
        var tgtPose = !string.IsNullOrWhiteSpace(tgtDelta?.DazPose) ? tgtDelta.DazPose : "A-Pose";

        var upperArmDeg = srcDelta is not null && tgtDelta is not null
            ? Math.Round(tgtDelta.UpperArmDownFromHorizontalDeg.Daz - srcDelta.UpperArmDownFromHorizontalDeg.Daz, 3)
            : 0.0;
        var elbowDeg = srcDelta is not null && tgtDelta is not null
            ? Math.Round(tgtDelta.ElbowForwardBendDeg.Daz - srcDelta.ElbowForwardBendDeg.Daz, 3)
            : 0.0;
        var thighDeg = srcDelta is not null && tgtDelta is not null
            ? Math.Round(tgtDelta.ThighOutwardSplayDeg.Daz - srcDelta.ThighOutwardSplayDeg.Daz, 3)
            : 0.0;

        var srcScale = srcProfile?.CoordinateSystem.UniformHeightScaleToModKit ?? 1.0;
        var tgtScale = tgtProfile?.CoordinateSystem.UniformHeightScaleToModKit ?? 1.0;
        var scaleRatio = srcScale > 0.1 && tgtScale > 0.1
            ? Math.Round(srcScale / tgtScale, 4)
            : 1.0;

        return new CrossGenesisPoseDelta(srcPose, tgtPose, upperArmDeg, elbowDeg, thighDeg, scaleRatio);
    }

    public Dictionary<string, string> ResolveCrossGenesisBoneMap(
        BoneMappingDocument doc,
        SkeletonType sourceSkeleton,
        SkeletonType targetSkeleton,
        AppSettings settings)
    {
        if (!IsGenesisSkeleton(sourceSkeleton))
        {
            throw new ArgumentException($"Исходный скелет должен быть поколением Genesis (G1–G9), получено: {sourceSkeleton}", nameof(sourceSkeleton));
        }

        if (!IsGenesisSkeleton(targetSkeleton))
        {
            throw new ArgumentException($"Целевой скелет должен быть поколением Genesis (G1–G9), получено: {targetSkeleton}", nameof(targetSkeleton));
        }

        var (srcToModKit, _, _) = ResolveMappingSections(doc, TransferDirection.ToModKit, sourceSkeleton, SkeletonType.InzoiBase);
        var (tgtToModKit, tgtToDaz, _) = ResolveMappingSections(doc, TransferDirection.ToDaz, SkeletonType.InzoiBase, targetSkeleton);

        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (sourceSkeleton == targetSkeleton)
        {
            foreach (var bone in srcToModKit.DirectBoneMap.Keys)
            {
                result[bone] = bone;
            }
            foreach (var bone in srcToModKit.WeightMergeRules.Keys)
            {
                result.TryAdd(bone, bone);
            }
            if (settings.ForceMergeTwistToParent)
            {
                foreach (var (twistBone, parentCanonical) in srcToModKit.OptionalStripTwistToParent)
                {
                    if (tgtToDaz.DirectBoneMap.TryGetValue(parentCanonical, out var targetParent))
                    {
                        result[twistBone] = targetParent;
                    }
                }
            }
            if (!settings.PreservePectoralBones)
            {
                foreach (var (pecBone, rule) in srcToModKit.WeightMergeRules.Where(kv => kv.Value.Category == "pectoral_default_merge"))
                {
                    if (tgtToDaz.DirectBoneMap.TryGetValue(rule.TargetBone, out var chestBone))
                    {
                        result[pecBone] = chestBone;
                    }
                }
            }
            return result;
        }

        // 1. Базовая таблица canonical (InzoiBase) -> TargetGenesis
        var canonicalToTarget = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (canon, targetBone) in tgtToDaz.DirectBoneMap)
        {
            canonicalToTarget[canon] = targetBone;
        }
        foreach (var (canonExtra, rule) in tgtToDaz.WeightMergeRules)
        {
            canonicalToTarget.TryAdd(canonExtra, rule.TargetBone);
        }
        foreach (var (utilityBone, fallbackTarget) in tgtToDaz.UtilityBoneFallback)
        {
            canonicalToTarget.TryAdd(utilityBone, fallbackTarget);
        }
        if (settings.PreservePectoralBones)
        {
            foreach (var (targetPecBone, canonicalPec) in tgtToModKit.OptionalPreservePectoralMap)
            {
                canonicalToTarget[canonicalPec] = targetPecBone;
            }
        }

        // Индекс целевых вторичных DAZ-костей (pelvis, facial, eye, ear, metatarsal) для сохранения 1:1 между поколениями DAZ
        var targetExactBones = new HashSet<string>(StringComparer.Ordinal);
        var targetNormalizedBones = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var tgtBone in tgtToModKit.DirectBoneMap.Keys.Concat(tgtToModKit.WeightMergeRules.Keys))
        {
            targetExactBones.Add(tgtBone);
            targetNormalizedBones.TryAdd(NormalizeSecondaryDazBoneToken(tgtBone), tgtBone);
        }

        // 2. Прямые скелетные кости: SourceGenesis -> InzoiBase -> TargetGenesis
        foreach (var (srcBone, canonical) in srcToModKit.DirectBoneMap)
        {
            if (canonicalToTarget.TryGetValue(canonical, out var targetBone))
            {
                result[srcBone] = targetBone;
            }
        }

        // 3. Вторичные и объединяемые кости DAZ (pelvis, eye, ear, jaw, metatarsals, pectoral)
        foreach (var (srcBone, rule) in srcToModKit.WeightMergeRules)
        {
            if (string.Equals(rule.Category, "pectoral_default_merge", StringComparison.OrdinalIgnoreCase))
            {
                if (settings.PreservePectoralBones
                    && srcToModKit.OptionalPreservePectoralMap.TryGetValue(srcBone, out var canonicalPec)
                    && canonicalToTarget.TryGetValue(canonicalPec, out var targetPecBone))
                {
                    result[srcBone] = targetPecBone;
                }
                else if (canonicalToTarget.TryGetValue(rule.TargetBone, out var mergedChestBone))
                {
                    result[srcBone] = mergedChestBone;
                }
                continue;
            }

            if (targetExactBones.Contains(srcBone))
            {
                result[srcBone] = srcBone;
                continue;
            }

            var normSrc = NormalizeSecondaryDazBoneToken(srcBone);
            if (targetNormalizedBones.TryGetValue(normSrc, out var matchedTargetBone))
            {
                result[srcBone] = matchedTargetBone;
                continue;
            }

            if (canonicalToTarget.TryGetValue(rule.TargetBone, out var canonicalFallback))
            {
                result[srcBone] = canonicalFallback;
            }
        }

        // 4. Учёт опции ForceMergeTwistToParent (сливать twist-кости в целевую родительскую кость TargetGenesis)
        if (settings.ForceMergeTwistToParent)
        {
            foreach (var (srcTwistBone, parentCanonical) in srcToModKit.OptionalStripTwistToParent)
            {
                if (canonicalToTarget.TryGetValue(parentCanonical, out var targetParent))
                {
                    result[srcTwistBone] = targetParent;
                }
            }
        }

        // 5. Учёт опции PreservePectoralBones (если кость задана только в optionalPreservePectoralMap)
        if (settings.PreservePectoralBones)
        {
            foreach (var (srcPecBone, canonicalPec) in srcToModKit.OptionalPreservePectoralMap)
            {
                if (canonicalToTarget.TryGetValue(canonicalPec, out var targetPecBone))
                {
                    result[srcPecBone] = targetPecBone;
                }
            }
        }

        return result;
    }

    private static string NormalizeSecondaryDazBoneToken(string boneName)
    {
        var token = new string(boneName
            .Where(ch => ch != '_' && ch != '-' && !char.IsWhiteSpace(ch))
            .Select(char.ToLowerInvariant)
            .ToArray());
        if (token.EndsWith("metatarsals", StringComparison.Ordinal))
        {
            token = token[..^1];
        }
        return token;
    }

    /// <summary>
    /// Возвращает эффективную таблицу соответствия (sourceBone -> targetBone) с учетом направления,
    /// поколения скелета DAZ (G1/G2/G3/G8/G9), кросс-конвертации Genesis <-> Genesis, целевого профиля движка (InzoiBase / Ue5Mannequin / UnityHumanoid)
    /// и пользовательских опций (Twist 1:1, Pectoral -> spine_05 / 1:1).
    /// </summary>
    public Dictionary<string, string> ResolveEffectiveBoneMap(
        BoneMappingDocument doc,
        TransferDirection direction,
        AppSettings settings,
        SkeletonType currentSkeleton = SkeletonType.Genesis8Female,
        SkeletonType targetSkeleton = SkeletonType.InzoiBase)
    {
        if (IsGenesisSkeleton(currentSkeleton) && IsGenesisSkeleton(targetSkeleton))
        {
            return ResolveCrossGenesisBoneMap(doc, currentSkeleton, targetSkeleton, settings);
        }

        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var (toModKit, toDaz, _) = ResolveMappingSections(doc, direction, currentSkeleton, targetSkeleton);

        if (direction == TransferDirection.ToDaz)
        {
            foreach (var (inzoiBone, dazBone) in toDaz.DirectBoneMap)
            {
                result[inzoiBone] = dazBone;
            }

            foreach (var (inzoiExtra, rule) in toDaz.WeightMergeRules)
            {
                result[inzoiExtra] = rule.TargetBone;
            }

            foreach (var (utilityBone, fallbackDaz) in toDaz.UtilityBoneFallback)
            {
                result.TryAdd(utilityBone, fallbackDaz);
            }

            return result;
        }

        // Базовое преобразование DAZ -> канонический InzoiBase
        foreach (var (dazBone, inzoiBone) in toModKit.DirectBoneMap)
        {
            result[dazBone] = inzoiBone;
        }

        foreach (var (dazExtra, rule) in toModKit.WeightMergeRules)
        {
            result[dazExtra] = rule.TargetBone;
        }

        // Опция 1: Принудительно сливать Twist-кости (upperarm_twist, lowerarm_twist, thigh_twist) в родителя
        if (settings.ForceMergeTwistToParent)
        {
            foreach (var (dazTwistBone, parentInzoiBone) in toModKit.OptionalStripTwistToParent)
            {
                result[dazTwistBone] = parentInzoiBone;
            }
        }

        // Опция 2: По умолчанию lPectoral/rPectoral сливаются в spine_05; если включена опция — 1:1 в clavicle_pec_l/r
        if (settings.PreservePectoralBones)
        {
            foreach (var (dazPecBone, inzoiPecBone) in toModKit.OptionalPreservePectoralMap)
            {
                result[dazPecBone] = inzoiPecBone;
            }
        }

        // Цепочка InzoiBase -> целевой профиль движка (Ue5Mannequin / UnityHumanoid) при необходимости
        var targetProfile = ResolveTargetProfile(doc, targetSkeleton);
        if (targetProfile is not null && targetProfile.CanonicalToTargetMap.Count > 0)
        {
            var keys = result.Keys.ToList();
            foreach (var srcKey in keys)
            {
                var canonical = result[srcKey];
                if (targetProfile.CanonicalToTargetMap.TryGetValue(canonical, out var mappedEngineBone)
                    && !string.IsNullOrWhiteSpace(mappedEngineBone))
                {
                    result[srcKey] = mappedEngineBone;
                }
            }
        }

        return result;
    }
}

public sealed record CrossGenesisPoseDelta(
    string SourcePoseStandard,
    string TargetPoseStandard,
    double UpperArmDownDeg,
    double ElbowForwardDeg,
    double ThighOutwardDeg,
    double ScaleRatio);
