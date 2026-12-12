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

    /// <summary>
    /// Возвращает эффективную таблицу соответствия (sourceBone -> targetBone) с учетом направления,
    /// поколения скелета DAZ (G1/G2/G3/G8/G9), целевого профиля движка (InzoiBase / Ue5Mannequin / UnityHumanoid)
    /// и пользовательских опций (Twist 1:1, Pectoral -> spine_05 / 1:1).
    /// </summary>
    public Dictionary<string, string> ResolveEffectiveBoneMap(
        BoneMappingDocument doc,
        TransferDirection direction,
        AppSettings settings,
        SkeletonType currentSkeleton = SkeletonType.Genesis8Female,
        SkeletonType targetSkeleton = SkeletonType.InzoiBase)
    {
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
