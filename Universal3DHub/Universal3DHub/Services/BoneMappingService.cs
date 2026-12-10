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

    /// <summary>
    /// Возвращает эффективную таблицу соответствия (sourceBone -> targetBone) с учетом направления
    /// и пользовательских опций (Twist 1:1 / принудительное слияние, Pectoral -> spine_05 / 1:1).
    /// </summary>
    public Dictionary<string, string> ResolveEffectiveBoneMap(
        BoneMappingDocument doc,
        TransferDirection direction,
        AppSettings settings)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);

        if (direction == TransferDirection.ToDaz)
        {
            foreach (var (inzoiBone, dazBone) in doc.ToDaz.DirectBoneMap)
            {
                result[inzoiBone] = dazBone;
            }

            foreach (var (inzoiExtra, rule) in doc.ToDaz.WeightMergeRules)
            {
                result[inzoiExtra] = rule.TargetBone;
            }

            foreach (var (utilityBone, fallbackDaz) in doc.ToDaz.UtilityBoneFallback)
            {
                result.TryAdd(utilityBone, fallbackDaz);
            }

            return result;
        }

        // ToModKit (по умолчанию также для Custom при направлении на InzoiBase)
        foreach (var (dazBone, inzoiBone) in doc.ToModKit.DirectBoneMap)
        {
            result[dazBone] = inzoiBone;
        }

        foreach (var (dazExtra, rule) in doc.ToModKit.WeightMergeRules)
        {
            result[dazExtra] = rule.TargetBone;
        }

        // Опция 1: Принудительно сливать Twist-кости (upperarm_twist, lowerarm_twist, thigh_twist) в родителя
        if (settings.ForceMergeTwistToParent)
        {
            foreach (var (dazTwistBone, parentInzoiBone) in doc.ToModKit.OptionalStripTwistToParent)
            {
                result[dazTwistBone] = parentInzoiBone;
            }
        }

        // Опция 2: По умолчанию lPectoral/rPectoral сливаются в spine_05; если включена опция — 1:1 в clavicle_pec_l/r
        if (settings.PreservePectoralBones)
        {
            foreach (var (dazPecBone, inzoiPecBone) in doc.ToModKit.OptionalPreservePectoralMap)
            {
                result[dazPecBone] = inzoiPecBone;
            }
        }

        return result;
    }
}
