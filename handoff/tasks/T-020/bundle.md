# Пакет задачи T-020

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "task": "T-020",
  "turn": "agent",
  "base": "HEAD",
  "round": 1,
  "bounces": 0,
  "updated": "2026-12-17T01:50:00-08:00",
  "comment": "T-020 code & bone_mapping.json v3.1.0 implemented; awaiting Windows pwsh tools/verify.ps1 verification."
}
```


## Задача

# T-020 (Шаг 1) — Расширение контракта `bone_mapping.json` (v3.1.0) и C#-моделей (`BoneMappingModels.cs`)

- **Статус:** `[-> В РАБОТЕ]`
- **Этап:** Математический движок анимации, морфинга и физики (`AnimationSolverService`)
- **Оценка:** 1 сеанс

## Цель шага

Расширить контракт маппинга скелетов `bone_mapping.json` до версии `v3.1.0` и C#-модели `BoneMappingModels.cs` / `BoneMappingService.cs`, добавив описания кинематических цепей, узлов вторичной физики и правил pose-driven JCM-морфов для гуманоидов и нестандартных существ с сохранением 100% обратной совместимости.

## Что нужно сделать

1. **`bone_mapping.json` (версия `"3.1.0"`):**
   - В корень (универсальные правила/автопаттерны), в каждый исходный профиль `profiles` (`Genesis1Female..Genesis9`) и в целевые `targetProfiles` (`InzoiBase`, `Ue5Mannequin`, `UnityHumanoid`) добавить секции:
     - `kinematicChains`:
       - `spineChain` (массив костей позвоночника от таза до головы для follow-through);
       - `ikLimbs` (словарь опорных конечностей: `{ "root": "...", "mid": "...", "effector": "..." }` для гуманоидов `left_leg`/`right_leg`, кентавра, арахнида и пустого словаря для наги);
       - `wingChains` и `tailChains` (паттерны поиска `wing_*`, `lWing*`, `rWing*`, `tail_*`, `tentacle_*`, `naga_*`).
     - `secondaryPhysicsNodes`: паттерны костей/морфов (`pectorals`, `breathingBones`, `hairBones`, `clothBones`, `jewelryPendulums`).
     - `poseDrivenJcmRules`: правила связки «угол кости (`minAngle`..`maxAngle`) → корректирующий морф тела/одежды (`0.0..1.0`: `pJCM*`, `JCM*`, `Fix*`, складки)».
2. **`Universal3DHub/Universal3DHub/Models/BoneMappingModels.cs` и `Services/BoneMappingService.cs`:**
   - Добавить C#-классы и свойства десериализации с безопасными пустыми значениями по умолчанию (`= new()`, `= []`).
   - Реализовать вспомогательные методы двустороннего сопоставления имён костей/морфов между каноническим пространством солвера и активным скелетом 5 станций (`DAZ`, `Blender`, `3ds Max`, `UE5`, `Unity`), включая преобразование осей (`Y-Up ↔ Z-Up`) и масштаба (`1 cm ↔ 0.01 m` для Unity).
3. **`Universal3DHub/Universal3DHub.Tests/BoneMappingServiceTests.cs`:**
   - Добавить юнит-тесты загрузки `bone_mapping.json v3.1.0`, наличия `kinematicChains` / `secondaryPhysicsNodes` / `poseDrivenJcmRules`, двустороннего разрешения имён/осей для всех 5 станций и сохранности обратимости `ToModKit ↔ ToDaz`.

## Ограничения

- НЕ менять существующие `directBoneMap`, `weightMergeRules`, `primaryPairs` и коэффициенты масштаба/осей профилей — все старые тесты маппинга и обратимости `G1–G9` обязаны остаться зелёными.
- Выполнять **только Шаг 1 (`T-020`)** — не начинать `AnimationSolverService.cs` или мосты (`T-021`–`T-026`).

## Критерии приёмки

1. `pwsh tools/verify.ps1` на Windows возвращает `STATUS: PASS` (`0` ошибок и предупреждений, старые + новые тесты `BoneMappingServiceTests` проходят).
2. `bone_mapping.json` валиден как JSON (`schemaVersion == "3.1.0"`).



## Исходники


### `Universal3DHub/Universal3DHub/Models/BoneMappingModels.cs` (334 строк)

```csharp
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

    [JsonPropertyName("kinematicChains")]
    public KinematicChainsSpec KinematicChains { get; set; } = new();

    [JsonPropertyName("secondaryPhysicsNodes")]
    public SecondaryPhysicsNodesSpec SecondaryPhysicsNodes { get; set; } = new();

    [JsonPropertyName("poseDrivenJcmRules")]
    public List<PoseDrivenJcmRule> PoseDrivenJcmRules { get; set; } = [];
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

    [JsonPropertyName("kinematicChains")]
    public KinematicChainsSpec KinematicChains { get; set; } = new();

    [JsonPropertyName("secondaryPhysicsNodes")]
    public SecondaryPhysicsNodesSpec SecondaryPhysicsNodes { get; set; } = new();

    [JsonPropertyName("poseDrivenJcmRules")]
    public List<PoseDrivenJcmRule> PoseDrivenJcmRules { get; set; } = [];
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

    [JsonPropertyName("kinematicChains")]
    public KinematicChainsSpec KinematicChains { get; set; } = new();

    [JsonPropertyName("secondaryPhysicsNodes")]
    public SecondaryPhysicsNodesSpec SecondaryPhysicsNodes { get; set; } = new();

    [JsonPropertyName("poseDrivenJcmRules")]
    public List<PoseDrivenJcmRule> PoseDrivenJcmRules { get; set; } = [];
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

public sealed class KinematicChainsSpec
{
    [JsonPropertyName("spineChain")]
    public List<string> SpineChain { get; set; } = [];

    [JsonPropertyName("ikLimbs")]
    public Dictionary<string, IkLimbChainSpec> IkLimbs { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("wingChains")]
    public List<string> WingChains { get; set; } = [];

    [JsonPropertyName("tailChains")]
    public List<string> TailChains { get; set; } = [];

    [JsonPropertyName("archetypeLimbPresets")]
    public Dictionary<string, Dictionary<string, IkLimbChainSpec>> ArchetypeLimbPresets { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class IkLimbChainSpec
{
    [JsonPropertyName("root")]
    public string Root { get; set; } = string.Empty;

    [JsonPropertyName("mid")]
    public string Mid { get; set; } = string.Empty;

    [JsonPropertyName("effector")]
    public string Effector { get; set; } = string.Empty;

    [JsonPropertyName("poleAxisHint")]
    public string PoleAxisHint { get; set; } = "-Y";
}

public sealed class SecondaryPhysicsNodesSpec
{
    [JsonPropertyName("pectorals")]
    public List<string> Pectorals { get; set; } = [];

    [JsonPropertyName("breathingBones")]
    public List<string> BreathingBones { get; set; } = [];

    [JsonPropertyName("breathingMorphs")]
    public List<string> BreathingMorphs { get; set; } = [];

    [JsonPropertyName("hairBones")]
    public List<string> HairBones { get; set; } = [];

    [JsonPropertyName("clothBones")]
    public List<string> ClothBones { get; set; } = [];

    [JsonPropertyName("jewelryPendulums")]
    public List<string> JewelryPendulums { get; set; } = [];
}

public sealed class PoseDrivenJcmRule
{
    [JsonPropertyName("ruleId")]
    public string RuleId { get; set; } = string.Empty;

    [JsonPropertyName("boneCanonical")]
    public string BoneCanonical { get; set; } = string.Empty;

    [JsonPropertyName("boneLocal")]
    public string BoneLocal { get; set; } = string.Empty;

    [JsonPropertyName("axis")]
    public string Axis { get; set; } = "X";

    [JsonPropertyName("minAngleDeg")]
    public double MinAngleDeg { get; set; }

    [JsonPropertyName("maxAngleDeg")]
    public double MaxAngleDeg { get; set; }

    [JsonPropertyName("morphNamesByTarget")]
    public Dictionary<string, List<string>> MorphNamesByTarget { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("includeClothingMeshes")]
    public bool IncludeClothingMeshes { get; set; } = true;

    [JsonPropertyName("clothMorphPatterns")]
    public List<string> ClothMorphPatterns { get; set; } = [];
}

public sealed record StationCoordinateSpaceSpec(
    NodeType Station,
    string UpAxis,
    string ForwardAxis,
    bool IsLeftHanded,
    double ScaleFromCm);
```

### `Universal3DHub/Universal3DHub/Services/BoneMappingService.cs` (875 строк)

```csharp
using System.IO;
using System.Numerics;
using System.Text.Json;
using System.Text.RegularExpressions;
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

    public static (bool IsValid, IReadOnlyList<string> Errors) ValidateExtendedContract(BoneMappingDocument doc)
    {
        ArgumentNullException.ThrowIfNull(doc);
        var errors = new List<string>();

        if (!Version.TryParse(doc.SchemaVersion, out var version) || version < new Version(3, 1, 0))
        {
            errors.Add($"Ожидается schemaVersion >= 3.1.0, получено: '{doc.SchemaVersion}'.");
        }

        ValidateChainSection("root", doc.KinematicChains, doc.SecondaryPhysicsNodes, doc.PoseDrivenJcmRules, errors);

        if (doc.KinematicChains.ArchetypeLimbPresets.Count < 5)
        {
            errors.Add("В root.kinematicChains.archetypeLimbPresets должны присутствовать пресеты (humanoid, quadruped, centaur, arachnid, naga).");
        }

        foreach (SkeletonType gen in Enum.GetValues<SkeletonType>().Where(IsGenesisSkeleton))
        {
            var key = gen.ToString();
            if (!doc.Profiles.TryGetValue(key, out var profile))
            {
                errors.Add($"Отсутствует профиль '{key}'.");
                continue;
            }
            ValidateChainSection($"profiles.{key}", profile.KinematicChains, profile.SecondaryPhysicsNodes, profile.PoseDrivenJcmRules, errors);
        }

        foreach (var targetKey in new[] { "InzoiBase", "Ue5Mannequin", "UnityHumanoid" })
        {
            if (!doc.TargetProfiles.TryGetValue(targetKey, out var tp))
            {
                errors.Add($"Отсутствует targetProfiles['{targetKey}'].");
                continue;
            }
            ValidateChainSection($"targetProfiles.{targetKey}", tp.KinematicChains, tp.SecondaryPhysicsNodes, tp.PoseDrivenJcmRules, errors);
        }

        return (errors.Count == 0, errors);
    }

    private static void ValidateChainSection(
        string scope,
        KinematicChainsSpec chains,
        SecondaryPhysicsNodesSpec physics,
        IReadOnlyList<PoseDrivenJcmRule> jcmRules,
        List<string> errors)
    {
        if (chains.SpineChain.Count < 5)
        {
            errors.Add($"{scope}.kinematicChains.spineChain должен содержать минимум 5 костей.");
        }
        if (!chains.IkLimbs.ContainsKey("left_leg") || !chains.IkLimbs.ContainsKey("right_leg"))
        {
            errors.Add($"{scope}.kinematicChains.ikLimbs должен содержать 'left_leg' и 'right_leg'.");
        }
        if (chains.WingChains.Count == 0)
        {
            errors.Add($"{scope}.kinematicChains.wingChains не должен быть пустым.");
        }
        if (chains.TailChains.Count == 0)
        {
            errors.Add($"{scope}.kinematicChains.tailChains не должен быть пустым.");
        }
        if (physics.Pectorals.Count == 0 || physics.BreathingBones.Count == 0 || physics.HairBones.Count == 0 || physics.ClothBones.Count == 0 || physics.JewelryPendulums.Count == 0)
        {
            errors.Add($"{scope}.secondaryPhysicsNodes содержит незаполненные категории.");
        }
        if (jcmRules.Count == 0)
        {
            errors.Add($"{scope}.poseDrivenJcmRules не должен быть пустым.");
        }
    }

    public static KinematicChainsSpec ResolveKinematicChains(BoneMappingDocument doc, SkeletonType skeleton)
    {
        ArgumentNullException.ThrowIfNull(doc);
        if (IsGenesisSkeleton(skeleton) && doc.Profiles.TryGetValue(skeleton.ToString(), out var profile)
            && profile.KinematicChains.SpineChain.Count > 0)
        {
            return profile.KinematicChains;
        }
        if (skeleton is SkeletonType.InzoiBase or SkeletonType.Ue5Mannequin or SkeletonType.UnityHumanoid
            && doc.TargetProfiles.TryGetValue(skeleton.ToString(), out var tp)
            && tp.KinematicChains.SpineChain.Count > 0)
        {
            return tp.KinematicChains;
        }
        return doc.KinematicChains;
    }

    public static SecondaryPhysicsNodesSpec ResolveSecondaryPhysicsNodes(BoneMappingDocument doc, SkeletonType skeleton)
    {
        ArgumentNullException.ThrowIfNull(doc);
        if (IsGenesisSkeleton(skeleton) && doc.Profiles.TryGetValue(skeleton.ToString(), out var profile)
            && profile.SecondaryPhysicsNodes.BreathingBones.Count > 0)
        {
            return profile.SecondaryPhysicsNodes;
        }
        if (skeleton is SkeletonType.InzoiBase or SkeletonType.Ue5Mannequin or SkeletonType.UnityHumanoid
            && doc.TargetProfiles.TryGetValue(skeleton.ToString(), out var tp)
            && tp.SecondaryPhysicsNodes.BreathingBones.Count > 0)
        {
            return tp.SecondaryPhysicsNodes;
        }
        return doc.SecondaryPhysicsNodes;
    }

    public static IReadOnlyList<PoseDrivenJcmRule> ResolvePoseDrivenJcmRules(BoneMappingDocument doc, SkeletonType skeleton)
    {
        ArgumentNullException.ThrowIfNull(doc);
        if (IsGenesisSkeleton(skeleton) && doc.Profiles.TryGetValue(skeleton.ToString(), out var profile)
            && profile.PoseDrivenJcmRules.Count > 0)
        {
            return profile.PoseDrivenJcmRules;
        }
        if (skeleton is SkeletonType.InzoiBase or SkeletonType.Ue5Mannequin or SkeletonType.UnityHumanoid
            && doc.TargetProfiles.TryGetValue(skeleton.ToString(), out var tp)
            && tp.PoseDrivenJcmRules.Count > 0)
        {
            return tp.PoseDrivenJcmRules;
        }
        return doc.PoseDrivenJcmRules;
    }

    public static bool MatchesChainPattern(string boneName, IEnumerable<string> patterns)
    {
        if (string.IsNullOrWhiteSpace(boneName))
        {
            return false;
        }

        foreach (var raw in patterns)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }
            var regex = "^" + Regex.Escape(raw.Trim()).Replace("\\*", ".*").Replace("\\?", ".") + "$";
            if (Regex.IsMatch(boneName, regex, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                return true;
            }
        }

        return false;
    }

    public static string StripStationBoneSuffix(string boneName)
    {
        if (string.IsNullOrWhiteSpace(boneName))
        {
            return string.Empty;
        }

        return Regex.Replace(boneName.Trim(), @"\.\d{3}$", string.Empty, RegexOptions.CultureInvariant);
    }

    public string MapBoneCanonicalToStation(
        BoneMappingDocument doc,
        string canonicalBone,
        SkeletonType activeSkeleton,
        AppSettings? settings = null,
        NodeType station = NodeType.Blender)
    {
        ArgumentNullException.ThrowIfNull(doc);
        if (string.IsNullOrWhiteSpace(canonicalBone))
        {
            return string.Empty;
        }

        var clean = StripStationBoneSuffix(canonicalBone);

        if (activeSkeleton is SkeletonType.None or SkeletonType.InzoiBase)
        {
            return clean;
        }

        if (activeSkeleton is SkeletonType.Ue5Mannequin or SkeletonType.UnityHumanoid)
        {
            var tp = ResolveTargetProfile(doc, activeSkeleton);
            if (tp is not null && tp.CanonicalToTargetMap.TryGetValue(clean, out var mappedTarget) && !string.IsNullOrWhiteSpace(mappedTarget))
            {
                return mappedTarget;
            }
            return clean;
        }

        if (IsGenesisSkeleton(activeSkeleton))
        {
            var (_, toDaz, _) = ResolveMappingSections(doc, TransferDirection.ToDaz, SkeletonType.InzoiBase, activeSkeleton);
            var (toModKit, _, _) = ResolveMappingSections(doc, TransferDirection.ToModKit, activeSkeleton, SkeletonType.InzoiBase);
            var effectiveSettings = settings ?? new AppSettings();

            if (effectiveSettings.PreservePectoralBones)
            {
                foreach (var (dazPec, canonPec) in toModKit.OptionalPreservePectoralMap)
                {
                    if (string.Equals(canonPec, clean, StringComparison.Ordinal))
                    {
                        return dazPec;
                    }
                }
            }

            if (toDaz.DirectBoneMap.TryGetValue(clean, out var dazDirect) && !string.IsNullOrWhiteSpace(dazDirect))
            {
                return dazDirect;
            }

            if (toDaz.WeightMergeRules.TryGetValue(clean, out var rule) && !string.IsNullOrWhiteSpace(rule.TargetBone))
            {
                return rule.TargetBone;
            }

            if (toDaz.UtilityBoneFallback.TryGetValue(clean, out var fallback) && !string.IsNullOrWhiteSpace(fallback))
            {
                return fallback;
            }

            // Procedural chains (wings, tails, tentacles, hair/cloth) keep their station bone name
            if (station == NodeType.DAZ && clean.Equals("pelvis", StringComparison.Ordinal))
            {
                return "hip";
            }
        }

        return clean;
    }

    public string MapBoneStationToCanonical(
        BoneMappingDocument doc,
        string stationBone,
        SkeletonType activeSkeleton,
        AppSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(doc);
        if (string.IsNullOrWhiteSpace(stationBone))
        {
            return string.Empty;
        }

        var clean = StripStationBoneSuffix(stationBone);

        if (activeSkeleton is SkeletonType.None or SkeletonType.InzoiBase)
        {
            return clean;
        }

        if (activeSkeleton is SkeletonType.Ue5Mannequin or SkeletonType.UnityHumanoid)
        {
            var tp = ResolveTargetProfile(doc, activeSkeleton);
            if (tp is not null)
            {
                if (tp.CanonicalToTargetMap.ContainsKey(clean) && string.Equals(tp.CanonicalToTargetMap[clean], clean, StringComparison.Ordinal))
                {
                    return clean;
                }

                // Prefer canonical spineChain/ikLimbs order so collapsed bones map deterministically
                var canonicalSpine = doc.KinematicChains.SpineChain;
                var preferredMatches = tp.CanonicalToTargetMap
                    .Where(kv => string.Equals(kv.Value, clean, StringComparison.Ordinal))
                    .Select(kv => kv.Key)
                    .OrderByDescending(k => canonicalSpine.Contains(k, StringComparer.Ordinal))
                    .ThenBy(k => k, StringComparer.Ordinal)
                    .ToList();

                if (preferredMatches.Count > 0)
                {
                    return preferredMatches[0];
                }
            }
            return clean;
        }

        if (IsGenesisSkeleton(activeSkeleton))
        {
            var map = ResolveEffectiveBoneMap(
                doc,
                TransferDirection.ToModKit,
                settings ?? new AppSettings(),
                activeSkeleton,
                SkeletonType.InzoiBase);

            if (map.TryGetValue(clean, out var canonical) && !string.IsNullOrWhiteSpace(canonical))
            {
                return canonical;
            }
        }

        return clean;
    }

    public static IReadOnlyList<string> ResolveMorphCandidatesForRule(
        PoseDrivenJcmRule rule,
        SkeletonType activeSkeleton,
        IEnumerable<string>? sceneMorphNames = null)
    {
        ArgumentNullException.ThrowIfNull(rule);
        var ordered = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddCandidate(string name)
        {
            if (!string.IsNullOrWhiteSpace(name) && seen.Add(name))
            {
                ordered.Add(name);
            }
        }

        var primaryBucket = activeSkeleton switch
        {
            SkeletonType.Genesis9 => "Genesis9",
            SkeletonType.Genesis8Female or SkeletonType.Genesis8Male => "Genesis8",
            SkeletonType.Genesis3Female or SkeletonType.Genesis3Male => "Genesis3",
            _ => "Canonical"
        };

        if (rule.MorphNamesByTarget.TryGetValue(primaryBucket, out var primaryList))
        {
            foreach (var m in primaryList) AddCandidate(m);
        }

        foreach (var bucket in new[] { "Canonical", "Genesis8", "Genesis9", "Genesis3" })
        {
            if (rule.MorphNamesByTarget.TryGetValue(bucket, out var list))
            {
                foreach (var m in list) AddCandidate(m);
            }
        }

        if (rule.IncludeClothingMeshes && sceneMorphNames is not null && rule.ClothMorphPatterns.Count > 0)
        {
            foreach (var sceneMorph in sceneMorphNames)
            {
                if (MatchesChainPattern(sceneMorph, rule.ClothMorphPatterns))
                {
                    AddCandidate(sceneMorph);
                }
            }
        }

        return ordered;
    }

    public static StationCoordinateSpaceSpec GetStationSpace(NodeType station) => station switch
    {
        NodeType.DAZ => new StationCoordinateSpaceSpec(NodeType.DAZ, "+Y", "+Z", IsLeftHanded: false, ScaleFromCm: 1.0),
        NodeType.Unity => new StationCoordinateSpaceSpec(NodeType.Unity, "+Y", "+Z", IsLeftHanded: true, ScaleFromCm: 0.01),
        NodeType.Max3ds => new StationCoordinateSpaceSpec(NodeType.Max3ds, "+Z", "-Y", IsLeftHanded: false, ScaleFromCm: 1.0),
        NodeType.Unreal => new StationCoordinateSpaceSpec(NodeType.Unreal, "+Z", "-Y", IsLeftHanded: false, ScaleFromCm: 1.0),
        NodeType.ModKit => new StationCoordinateSpaceSpec(NodeType.ModKit, "+Z", "-Y", IsLeftHanded: false, ScaleFromCm: 1.0),
        _ => new StationCoordinateSpaceSpec(station, "+Z", "-Y", IsLeftHanded: false, ScaleFromCm: 1.0)
    };

    private static readonly Quaternion CanonicalToYUpRightHanded =
        Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI * 0.5f));

    private static readonly Quaternion YUpRightHandedToCanonical =
        Quaternion.Conjugate(CanonicalToYUpRightHanded);

    public static Vector3 ConvertPositionCanonicalToStation(Vector3 canonicalPosCm, NodeType station)
    {
        var space = GetStationSpace(station);
        var scale = (float)space.ScaleFromCm;

        return station switch
        {
            // Canonical (+X, +Z up, -Y fwd) -> DAZ (+X, +Y up, +Z fwd), both cm
            NodeType.DAZ => new Vector3(canonicalPosCm.X, canonicalPosCm.Z, -canonicalPosCm.Y) * scale,
            // Canonical (+X left, +Z up, -Y fwd) -> Unity Left-Handed (+X right, +Y up, +Z fwd), meters (0.01)
            NodeType.Unity => new Vector3(-canonicalPosCm.X, canonicalPosCm.Z, -canonicalPosCm.Y) * scale,
            // Blender / 3ds Max / UE5 / ModKit share canonical Z-Up, -Y forward, cm solver space
            _ => canonicalPosCm * scale
        };
    }

    public static Vector3 ConvertPositionStationToCanonical(Vector3 stationPos, NodeType station)
    {
        var space = GetStationSpace(station);
        var invScale = space.ScaleFromCm > 0 ? 1.0f / (float)space.ScaleFromCm : 1.0f;
        var scaled = stationPos * invScale;

        return station switch
        {
            NodeType.DAZ => new Vector3(scaled.X, -scaled.Z, scaled.Y),
            NodeType.Unity => new Vector3(-scaled.X, -scaled.Z, scaled.Y),
            _ => scaled
        };
    }

    public static Quaternion ConvertRotationCanonicalToStation(Quaternion canonicalRot, NodeType station)
    {
        var q = Quaternion.Normalize(canonicalRot);
        return station switch
        {
            NodeType.DAZ => Quaternion.Normalize(CanonicalToYUpRightHanded * q * YUpRightHandedToCanonical),
            NodeType.Unity => FlipHandednessX(Quaternion.Normalize(CanonicalToYUpRightHanded * q * YUpRightHandedToCanonical)),
            _ => q
        };
    }

    public static Quaternion ConvertRotationStationToCanonical(Quaternion stationRot, NodeType station)
    {
        var q = Quaternion.Normalize(stationRot);
        return station switch
        {
            NodeType.DAZ => Quaternion.Normalize(YUpRightHandedToCanonical * q * CanonicalToYUpRightHanded),
            NodeType.Unity => Quaternion.Normalize(YUpRightHandedToCanonical * FlipHandednessX(q) * CanonicalToYUpRightHanded),
            _ => q
        };
    }

    private static Quaternion FlipHandednessX(Quaternion q) =>
        Quaternion.Normalize(new Quaternion(q.X, -q.Y, -q.Z, q.W));
}

public sealed record CrossGenesisPoseDelta(
    string SourcePoseStandard,
    string TargetPoseStandard,
    double UpperArmDownDeg,
    double ElbowForwardDeg,
    double ThighOutwardDeg,
    double ScaleRatio);
```

### `Universal3DHub/Universal3DHub.Tests/BoneMappingServiceTests.cs` (312 строк)

```csharp
using System.IO;
using System.Numerics;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class BoneMappingServiceTests
{
    private static string ResolveBoneMappingPath()
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "bone_mapping.json");
        if (File.Exists(bundled)) return bundled;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "bone_mapping.json");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }

        throw new FileNotFoundException("bone_mapping.json не найден для тестов.");
    }

    [Theory]
    [InlineData(SkeletonType.Genesis1Female)]
    [InlineData(SkeletonType.Genesis1Male)]
    [InlineData(SkeletonType.Genesis2Female)]
    [InlineData(SkeletonType.Genesis2Male)]
    [InlineData(SkeletonType.Genesis3Female)]
    [InlineData(SkeletonType.Genesis3Male)]
    [InlineData(SkeletonType.Genesis8Female)]
    [InlineData(SkeletonType.Genesis8Male)]
    [InlineData(SkeletonType.Genesis9)]
    public void ResolveEffectiveBoneMap_ToModKit_CoversAllGenesisGenerations(SkeletonType sourceSkeleton)
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var settings = new AppSettings();

        var map = service.ResolveEffectiveBoneMap(
            doc,
            TransferDirection.ToModKit,
            settings,
            sourceSkeleton,
            SkeletonType.InzoiBase);

        Assert.NotEmpty(map);
        Assert.Equal("pelvis", map["hip"]);
        Assert.Equal("head", map["head"]);
    }

    [Fact]
    public void ResolveEffectiveBoneMap_Ue5MannequinAndUnityHumanoid_RemapsCanonicalBones()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var settings = new AppSettings();

        var ue5Map = service.ResolveEffectiveBoneMap(
            doc,
            TransferDirection.ToModKit,
            settings,
            SkeletonType.Genesis8Female,
            SkeletonType.Ue5Mannequin);

        var unityMap = service.ResolveEffectiveBoneMap(
            doc,
            TransferDirection.ToModKit,
            settings,
            SkeletonType.Genesis8Female,
            SkeletonType.UnityHumanoid);

        Assert.Equal("pelvis", ue5Map["hip"]);
        Assert.Equal("upperarm_l", ue5Map["lShldrBend"]);
        Assert.Equal("Hips", unityMap["hip"]);
        Assert.Equal("LeftUpperArm", unityMap["lShldrBend"]);
        Assert.Equal("Head", unityMap["head"]);
    }

    [Fact]
    public void ResolveEffectiveBoneMap_RespectsTwistAndPectoralOptions()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());

        var defaultSettings = new AppSettings
        {
            ForceMergeTwistToParent = false,
            PreservePectoralBones = false
        };
        var strictSettings = new AppSettings
        {
            ForceMergeTwistToParent = true,
            PreservePectoralBones = true
        };

        var defaultMap = service.ResolveEffectiveBoneMap(doc, TransferDirection.ToModKit, defaultSettings, SkeletonType.Genesis8Female, SkeletonType.InzoiBase);
        var strictMap = service.ResolveEffectiveBoneMap(doc, TransferDirection.ToModKit, strictSettings, SkeletonType.Genesis8Female, SkeletonType.InzoiBase);

        Assert.Equal("upperarm_twist_02_l", defaultMap["lShldrTwist"]);
        Assert.Equal("upperarm_l", strictMap["lShldrTwist"]);
        Assert.Equal("spine_05", defaultMap["lPectoral"]);
        Assert.Equal("clavicle_pec_l", strictMap["lPectoral"]);
    }

    [Fact]
    public void ResolveEffectiveBoneMap_ToDaz_MapsCanonicalBackToGenesis()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var settings = new AppSettings();

        var map = service.ResolveEffectiveBoneMap(
            doc,
            TransferDirection.ToDaz,
            settings,
            SkeletonType.InzoiBase,
            SkeletonType.Genesis9);

        Assert.NotEmpty(map);
        Assert.Equal("hip", map["pelvis"]);
        Assert.Equal("head", map["head"]);
    }

    [Theory]
    [InlineData(SkeletonType.Genesis1Female)]
    [InlineData(SkeletonType.Genesis1Male)]
    [InlineData(SkeletonType.Genesis2Female)]
    [InlineData(SkeletonType.Genesis2Male)]
    [InlineData(SkeletonType.Genesis3Female)]
    [InlineData(SkeletonType.Genesis3Male)]
    [InlineData(SkeletonType.Genesis8Female)]
    [InlineData(SkeletonType.Genesis8Male)]
    [InlineData(SkeletonType.Genesis9)]
    public void ResolveEffectiveBoneMap_RootHipPelvisPair_IsReversibleAcrossAllProfiles(SkeletonType dazSkeleton)
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var settings = new AppSettings();

        Assert.Equal("hip", doc.PrimaryPairs[0].Daz);
        Assert.Equal("pelvis", doc.PrimaryPairs[0].Inzoi);
        Assert.True(doc.Profiles.TryGetValue(dazSkeleton.ToString(), out var profile));
        Assert.Equal("hip", profile.PrimaryPairs[0].Daz);
        Assert.Equal("pelvis", profile.PrimaryPairs[0].Inzoi);
        Assert.Equal("pelvis", profile.ToModKit.DirectBoneMap["hip"]);
        Assert.Equal("pelvis", profile.ToModKit.WeightMergeRules["pelvis"].TargetBone);
        Assert.Equal("hip", profile.ToDaz.DirectBoneMap["pelvis"]);
        Assert.Equal(profile.ToModKit.DirectBoneMap.Count, profile.ToDaz.DirectBoneMap.Count);

        foreach (var (dazBone, inzoiBone) in profile.ToModKit.DirectBoneMap)
        {
            Assert.True(profile.ToDaz.DirectBoneMap.TryGetValue(inzoiBone, out var reverseDaz));
            Assert.Equal(dazBone, reverseDaz);
        }

        var toModKitMap = service.ResolveEffectiveBoneMap(doc, TransferDirection.ToModKit, settings, dazSkeleton, SkeletonType.InzoiBase);
        var toDazMap = service.ResolveEffectiveBoneMap(doc, TransferDirection.ToDaz, settings, SkeletonType.InzoiBase, dazSkeleton);

        Assert.Equal("pelvis", toModKitMap["hip"]);
        Assert.Equal("pelvis", toModKitMap["pelvis"]);
        Assert.Equal("hip", toDazMap["pelvis"]);
    }

    [Fact]
    public void LoadMapping_V310_PassesExtendedContractValidation()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());

        Assert.Equal("3.1.0", doc.SchemaVersion);

        var (isValid, errors) = BoneMappingService.ValidateExtendedContract(doc);
        Assert.True(isValid, string.Join(" | ", errors));
        Assert.Empty(errors);

        Assert.Equal(2, doc.KinematicChains.ArchetypeLimbPresets["humanoid"].Count);
        Assert.Equal(4, doc.KinematicChains.ArchetypeLimbPresets["quadruped"].Count);
        Assert.Equal(4, doc.KinematicChains.ArchetypeLimbPresets["centaur"].Count);
        Assert.Equal(8, doc.KinematicChains.ArchetypeLimbPresets["arachnid"].Count);
        Assert.Empty(doc.KinematicChains.ArchetypeLimbPresets["naga"]);
    }

    [Theory]
    [InlineData(SkeletonType.Genesis1Female)]
    [InlineData(SkeletonType.Genesis1Male)]
    [InlineData(SkeletonType.Genesis2Female)]
    [InlineData(SkeletonType.Genesis2Male)]
    [InlineData(SkeletonType.Genesis3Female)]
    [InlineData(SkeletonType.Genesis3Male)]
    [InlineData(SkeletonType.Genesis8Female)]
    [InlineData(SkeletonType.Genesis8Male)]
    [InlineData(SkeletonType.Genesis9)]
    [InlineData(SkeletonType.InzoiBase)]
    [InlineData(SkeletonType.Ue5Mannequin)]
    [InlineData(SkeletonType.UnityHumanoid)]
    public void ResolveKinematicChains_PhysicsAndJcm_CoversAllSkeletonProfiles(SkeletonType skeleton)
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());

        var chains = BoneMappingService.ResolveKinematicChains(doc, skeleton);
        var physics = BoneMappingService.ResolveSecondaryPhysicsNodes(doc, skeleton);
        var jcmRules = BoneMappingService.ResolvePoseDrivenJcmRules(doc, skeleton);

        Assert.True(chains.SpineChain.Count >= 6);
        Assert.True(chains.IkLimbs.ContainsKey("left_leg"));
        Assert.True(chains.IkLimbs.ContainsKey("right_leg"));
        Assert.NotEmpty(chains.IkLimbs["left_leg"].Root);
        Assert.NotEmpty(chains.IkLimbs["left_leg"].Mid);
        Assert.NotEmpty(chains.IkLimbs["left_leg"].Effector);
        Assert.NotEmpty(chains.WingChains);
        Assert.NotEmpty(chains.TailChains);

        Assert.NotEmpty(physics.Pectorals);
        Assert.NotEmpty(physics.BreathingBones);
        Assert.NotEmpty(physics.HairBones);
        Assert.NotEmpty(physics.ClothBones);
        Assert.NotEmpty(physics.JewelryPendulums);

        Assert.True(jcmRules.Count >= 9);
        Assert.All(jcmRules, r =>
        {
            Assert.False(string.IsNullOrWhiteSpace(r.RuleId));
            Assert.False(string.IsNullOrWhiteSpace(r.BoneCanonical));
            Assert.False(string.IsNullOrWhiteSpace(r.BoneLocal));
            Assert.NotEmpty(r.MorphNamesByTarget);
        });
    }

    [Fact]
    public void MapBone_CanonicalAndStation_RoundTripsAndMatchesWildcardChains()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var settings = new AppSettings { PreservePectoralBones = true };

        Assert.Equal("lThighBend", service.MapBoneCanonicalToStation(doc, "thigh_l", SkeletonType.Genesis8Female, settings, NodeType.DAZ));
        Assert.Equal("thigh_l", service.MapBoneStationToCanonical(doc, "lThighBend", SkeletonType.Genesis8Female, settings));
        Assert.Equal("thigh_l", service.MapBoneStationToCanonical(doc, "lThighBend.001", SkeletonType.Genesis8Female, settings));

        Assert.Equal("l_thigh", service.MapBoneCanonicalToStation(doc, "thigh_l", SkeletonType.Genesis9, settings, NodeType.Blender));
        Assert.Equal("thigh_l", service.MapBoneStationToCanonical(doc, "l_thigh", SkeletonType.Genesis9, settings));

        Assert.Equal("LeftUpperLeg", service.MapBoneCanonicalToStation(doc, "thigh_l", SkeletonType.UnityHumanoid, settings, NodeType.Unity));
        Assert.Equal("thigh_l", service.MapBoneStationToCanonical(doc, "LeftUpperLeg", SkeletonType.UnityHumanoid, settings));

        Assert.Equal("lPectoral", service.MapBoneCanonicalToStation(doc, "clavicle_pec_l", SkeletonType.Genesis8Female, settings, NodeType.DAZ));
        Assert.Equal("clavicle_pec_l", service.MapBoneStationToCanonical(doc, "lPectoral", SkeletonType.Genesis8Female, settings));

        var g8Chains = BoneMappingService.ResolveKinematicChains(doc, SkeletonType.Genesis8Female);
        Assert.True(BoneMappingService.MatchesChainPattern("lWing_02", g8Chains.WingChains));
        Assert.True(BoneMappingService.MatchesChainPattern("wing_l_03", g8Chains.WingChains));
        Assert.True(BoneMappingService.MatchesChainPattern("tail_04", g8Chains.TailChains));
        Assert.False(BoneMappingService.MatchesChainPattern("head", g8Chains.TailChains));
    }

    [Theory]
    [InlineData(NodeType.DAZ)]
    [InlineData(NodeType.Blender)]
    [InlineData(NodeType.Max3ds)]
    [InlineData(NodeType.Unreal)]
    [InlineData(NodeType.Unity)]
    public void ConvertCoordinateSpaces_RoundTripsPositionsAndRotationsAcrossAllStations(NodeType station)
    {
        var canonicalPos = new Vector3(12.5f, -24.0f, 108.5f);
        var stationPos = BoneMappingService.ConvertPositionCanonicalToStation(canonicalPos, station);
        var backPos = BoneMappingService.ConvertPositionStationToCanonical(stationPos, station);

        Assert.InRange(Vector3.Distance(canonicalPos, backPos), 0.0f, 0.001f);

        if (station == NodeType.DAZ)
        {
            Assert.Equal(new Vector3(12.5f, 108.5f, 24.0f), stationPos);
        }
        else if (station == NodeType.Unity)
        {
            Assert.InRange(MathF.Abs(stationPos.X - (-0.125f)), 0.0f, 0.0001f);
            Assert.InRange(MathF.Abs(stationPos.Y - 1.085f), 0.0f, 0.0001f);
            Assert.InRange(MathF.Abs(stationPos.Z - 0.24f), 0.0f, 0.0001f);
        }

        var canonicalRot = Quaternion.Normalize(Quaternion.CreateFromYawPitchRoll(0.45f, -0.32f, 0.78f));
        var stationRot = BoneMappingService.ConvertRotationCanonicalToStation(canonicalRot, station);
        var backRot = BoneMappingService.ConvertRotationStationToCanonical(stationRot, station);

        Assert.InRange(MathF.Abs(Quaternion.Dot(canonicalRot, backRot)), 0.9999f, 1.0001f);
    }

    [Fact]
    public void ResolveMorphCandidatesForRule_PrioritizesActiveSkeletonAndClothingPatterns()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var rule = BoneMappingService.ResolvePoseDrivenJcmRules(doc, SkeletonType.Genesis8Female)
            .First(r => r.RuleId == "thigh_fwd_l");

        var sceneMorphs = new[] { "CTRLBreathing", "Skirt_ThighFwd_L_Fold", "IrrelevantMorph" };
        var g8Candidates = BoneMappingService.ResolveMorphCandidatesForRule(rule, SkeletonType.Genesis8Female, sceneMorphs);
        var g9Candidates = BoneMappingService.ResolveMorphCandidatesForRule(rule, SkeletonType.Genesis9, sceneMorphs);
        var ue5Candidates = BoneMappingService.ResolveMorphCandidatesForRule(rule, SkeletonType.Ue5Mannequin, sceneMorphs);

        Assert.Equal("pJCMThighFwd_115_L", g8Candidates[0]);
        Assert.Equal("body_bs_ThighFwd_115_L", g9Candidates[0]);
        Assert.Equal("JCM_ThighFwd_L", ue5Candidates[0]);
        Assert.Contains("Skirt_ThighFwd_L_Fold", g8Candidates);
        Assert.DoesNotContain("IrrelevantMorph", g8Candidates);
    }
}
```

### `bone_mapping.json` (строки 1-95 из 32673)

```json
{
  "schemaVersion": "3.1.0",
  "sourceSkeleton": "Genesis8Female",
  "targetSkeleton": "InzoiBase",
  "sourceBoneCount": 170,
  "targetBoneCount": 363,
  "coordinateSystem": {
    "daz": {
      "upAxis": "+Y",
      "forwardAxis": "+Z",
      "leftAxis": "+X",
      "units": "cm",
      "armatureName": "Genesis8Female",
      "rootBone": "hip",
      "hipHeightCm": 105.1781,
      "pelvisHeightCm": 107.0423,
      "headHeightCm": 162.5502
    },
    "inzoi": {
      "upAxis": "+Z",
      "forwardAxis": "-Y",
      "leftAxis": "+X",
      "units": "cm",
      "armatureName": "root",
      "rootBone": "root",
      "pelvisHeightCm": 93.9788,
      "headHeightCm": 153.4474
    },
    "toModKitAxisRotationDeg": {
      "x": 90.0,
      "y": 0.0,
      "z": 0.0
    },
    "toDazAxisRotationDeg": {
      "x": -90.0,
      "y": 0.0,
      "z": 0.0
    },
    "uniformHeightScaleToModKit": 0.944,
    "uniformHeightScaleToDaz": 1.0593,
    "pelvisHeightScaleToModKit": 0.8935,
    "pelvisHeightScaleToDaz": 1.1192
  },
  "referencePoseDelta": {
    "dazPose": "A-Pose",
    "inzoiPose": "A-Pose",
    "upperArmDownFromHorizontalDeg": {
      "daz": -48.07,
      "inzoi": -49.97,
      "deltaToModKit": -1.9
    },
    "elbowForwardBendDeg": {
      "daz": 16.14,
      "inzoi": 35.92,
      "deltaToModKit": 19.78
    },
    "thighOutwardSplayDeg": {
      "daz": 7.94,
      "inzoi": 2.5,
      "deltaToModKit": -5.45
    }
  },
  "animationRootMapping": {
    "dazRootMotionBone": "hip",
    "inzoiRootBone": "root",
    "inzoiPelvisBone": "pelvis",
    "note": "In animation retargeting, DAZ hip global translation/rotation maps to InzoiBase pelvis (while InzoiBase root stays at 0,0,0 unless root motion is baked)."
  },
  "primaryPairs": [
    {
      "daz": "hip",
      "inzoi": "pelvis",
      "category": "torso",
      "notes": "Root hip maps 1:1 with InzoiBase pelvis; child DAZ pelvis weights merge into pelvis"
    },
    {
      "daz": "abdomenLower",
      "inzoi": "spine_01",
      "category": "torso",
      "notes": "Lower abdomen"
    },
    {
      "daz": "abdomenUpper",
      "inzoi": "spine_03",
      "category": "torso",
      "notes": "Upper abdomen"
    },
    {
      "daz": "chestLower",
      "inzoi": "spine_04",
      "category": "torso",
      "notes": "Lower chest"
    },
    {
      "daz": "chestUpper",
```

### `bone_mapping.json` (строки 30320-32673 из 32673)

```json
          "cloth_*"
        ],
        "jewelryPendulums": [
          "earring_*",
          "Earring_*",
          "pendant_*",
          "necklace_*",
          "chain_*",
          "charm_*",
          "tassel_*"
        ]
      },
      "poseDrivenJcmRules": [
        {
          "ruleId": "thigh_fwd_l",
          "boneCanonical": "thigh_l",
          "boneLocal": "l_thigh",
          "axis": "X",
          "minAngleDeg": 15.0,
          "maxAngleDeg": 115.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMThighFwd_115_L",
              "pJCMThighFwd_57_L"
            ],
            "Genesis9": [
              "body_bs_ThighFwd_115_L",
              "pJCMThighFwd_115_L"
            ],
            "Genesis3": [
              "pJCMThighFwd_115_L",
              "pJCMThighFwd_57_L"
            ],
            "Canonical": [
              "JCM_ThighFwd_L",
              "Fix_HipBend_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ThighFwd*L*",
            "*HipFold*L*",
            "Fix_*Thigh*L*"
          ]
        },
        {
          "ruleId": "thigh_fwd_r",
          "boneCanonical": "thigh_r",
          "boneLocal": "r_thigh",
          "axis": "X",
          "minAngleDeg": 15.0,
          "maxAngleDeg": 115.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMThighFwd_115_R",
              "pJCMThighFwd_57_R"
            ],
            "Genesis9": [
              "body_bs_ThighFwd_115_R",
              "pJCMThighFwd_115_R"
            ],
            "Genesis3": [
              "pJCMThighFwd_115_R",
              "pJCMThighFwd_57_R"
            ],
            "Canonical": [
              "JCM_ThighFwd_R",
              "Fix_HipBend_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ThighFwd*R*",
            "*HipFold*R*",
            "Fix_*Thigh*R*"
          ]
        },
        {
          "ruleId": "knee_bend_l",
          "boneCanonical": "calf_l",
          "boneLocal": "l_shin",
          "axis": "X",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 155.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShinBend_155_L",
              "pJCMShinBend_90_L"
            ],
            "Genesis9": [
              "body_bs_ShinBend_155_L",
              "pJCMShinBend_155_L"
            ],
            "Genesis3": [
              "pJCMShinBend_155_L",
              "pJCMShinBend_90_L"
            ],
            "Canonical": [
              "JCM_KneeBend_L",
              "Fix_KneeBend_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShinBend*L*",
            "*KneeFold*L*",
            "Fix_*Knee*L*"
          ]
        },
        {
          "ruleId": "knee_bend_r",
          "boneCanonical": "calf_r",
          "boneLocal": "r_shin",
          "axis": "X",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 155.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShinBend_155_R",
              "pJCMShinBend_90_R"
            ],
            "Genesis9": [
              "body_bs_ShinBend_155_R",
              "pJCMShinBend_155_R"
            ],
            "Genesis3": [
              "pJCMShinBend_155_R",
              "pJCMShinBend_90_R"
            ],
            "Canonical": [
              "JCM_KneeBend_R",
              "Fix_KneeBend_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShinBend*R*",
            "*KneeFold*R*",
            "Fix_*Knee*R*"
          ]
        },
        {
          "ruleId": "shoulder_down_l",
          "boneCanonical": "upperarm_l",
          "boneLocal": "l_upperarm",
          "axis": "Z",
          "minAngleDeg": 10.0,
          "maxAngleDeg": 55.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShldrDown_40_L",
              "pJCMShldrFront_L"
            ],
            "Genesis9": [
              "body_bs_UpperArmDown_L",
              "pJCMShldrDown_40_L"
            ],
            "Genesis3": [
              "pJCMShldrDown_40_L"
            ],
            "Canonical": [
              "JCM_ShoulderDown_L",
              "Fix_ArmpitFold_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShldrDown*L*",
            "*Armpit*L*",
            "Fix_*Sleeve*L*"
          ]
        },
        {
          "ruleId": "shoulder_down_r",
          "boneCanonical": "upperarm_r",
          "boneLocal": "r_upperarm",
          "axis": "Z",
          "minAngleDeg": 10.0,
          "maxAngleDeg": 55.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShldrDown_40_R",
              "pJCMShldrFront_R"
            ],
            "Genesis9": [
              "body_bs_UpperArmDown_R",
              "pJCMShldrDown_40_R"
            ],
            "Genesis3": [
              "pJCMShldrDown_40_R"
            ],
            "Canonical": [
              "JCM_ShoulderDown_R",
              "Fix_ArmpitFold_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShldrDown*R*",
            "*Armpit*R*",
            "Fix_*Sleeve*R*"
          ]
        },
        {
          "ruleId": "elbow_bend_l",
          "boneCanonical": "lowerarm_l",
          "boneLocal": "l_forearm",
          "axis": "Y",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 135.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMForeArmFwd_135_L",
              "pJCMForeArmFwd_75_L"
            ],
            "Genesis9": [
              "body_bs_ForearmBend_135_L",
              "pJCMForeArmFwd_135_L"
            ],
            "Genesis3": [
              "pJCMForeArmFwd_135_L"
            ],
            "Canonical": [
              "JCM_ElbowBend_L",
              "Fix_ElbowFold_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ForeArmFwd*L*",
            "*ElbowFold*L*",
            "Fix_*Elbow*L*"
          ]
        },
        {
          "ruleId": "elbow_bend_r",
          "boneCanonical": "lowerarm_r",
          "boneLocal": "r_forearm",
          "axis": "Y",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 135.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMForeArmFwd_135_R",
              "pJCMForeArmFwd_75_R"
            ],
            "Genesis9": [
              "body_bs_ForearmBend_135_R",
              "pJCMForeArmFwd_135_R"
            ],
            "Genesis3": [
              "pJCMForeArmFwd_135_R"
            ],
            "Canonical": [
              "JCM_ElbowBend_R",
              "Fix_ElbowFold_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ForeArmFwd*R*",
            "*ElbowFold*R*",
            "Fix_*Elbow*R*"
          ]
        },
        {
          "ruleId": "abdomen_fwd",
          "boneCanonical": "spine_01",
          "boneLocal": "spine1",
          "axis": "X",
          "minAngleDeg": 10.0,
          "maxAngleDeg": 45.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMAbdomenFwd_35",
              "pJCMAbdomenLowerFwd_Navel"
            ],
            "Genesis9": [
              "body_bs_Spine1Fwd_35",
              "pJCMAbdomenFwd_35"
            ],
            "Genesis3": [
              "pJCMAbdomenFwd_35"
            ],
            "Canonical": [
              "JCM_AbdomenFwd",
              "Fix_WaistCrease"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*AbdomenFwd*",
            "*WaistFold*",
            "*WaistCrease*",
            "Fix_*Torso*"
          ]
        }
      ]
    }
  },
  "targetProfiles": {
    "InzoiBase": {
      "targetKey": "InzoiBase",
      "displayName": "inZOI ModKit (Zoi Base UE5)",
      "engine": "inZOI ModKit",
      "upAxis": "Z",
      "forwardAxis": "-Y",
      "unitScaleMeters": 0.01,
      "poseStandard": "A-Pose",
      "rootBone": "root",
      "maxBoneInfluencesPerVertex": 4,
      "textureStandard": "UE5_ORM_DirectX",
      "ikHelperBones": [],
      "canonicalToTargetMap": {
        "pelvis": "pelvis",
        "spine_01": "spine_01",
        "spine_03": "spine_03",
        "spine_04": "spine_04",
        "spine_05": "spine_05",
        "clavicle_pec_l": "clavicle_pec_l",
        "clavicle_pec_r": "clavicle_pec_r",
        "neck_01": "neck_01",
        "neck_02": "neck_02",
        "head": "head",
        "clavicle_l": "clavicle_l",
        "upperarm_l": "upperarm_l",
        "upperarm_twist_02_l": "upperarm_twist_02_l",
        "lowerarm_l": "lowerarm_l",
        "lowerarm_twist_01_l": "lowerarm_twist_01_l",
        "hand_l": "hand_l",
        "clavicle_r": "clavicle_r",
        "upperarm_r": "upperarm_r",
        "upperarm_twist_02_r": "upperarm_twist_02_r",
        "lowerarm_r": "lowerarm_r",
        "lowerarm_twist_01_r": "lowerarm_twist_01_r",
        "hand_r": "hand_r",
        "thigh_l": "thigh_l",
        "thigh_twist_02_l": "thigh_twist_02_l",
        "calf_l": "calf_l",
        "foot_l": "foot_l",
        "ball_l": "ball_l",
        "thigh_r": "thigh_r",
        "thigh_twist_02_r": "thigh_twist_02_r",
        "calf_r": "calf_r",
        "foot_r": "foot_r",
        "ball_r": "ball_r",
        "index_metacarpal_l": "index_metacarpal_l",
        "index_01_l": "index_01_l",
        "index_02_l": "index_02_l",
        "index_03_l": "index_03_l",
        "middle_metacarpal_l": "middle_metacarpal_l",
        "middle_01_l": "middle_01_l",
        "middle_02_l": "middle_02_l",
        "middle_03_l": "middle_03_l",
        "ring_metacarpal_l": "ring_metacarpal_l",
        "ring_01_l": "ring_01_l",
        "ring_02_l": "ring_02_l",
        "ring_03_l": "ring_03_l",
        "pinky_metacarpal_l": "pinky_metacarpal_l",
        "pinky_01_l": "pinky_01_l",
        "pinky_02_l": "pinky_02_l",
        "pinky_03_l": "pinky_03_l",
        "thumb_01_l": "thumb_01_l",
        "thumb_02_l": "thumb_02_l",
        "thumb_03_l": "thumb_03_l",
        "bigtoe_01_l": "bigtoe_01_l",
        "bigtoe_02_l": "bigtoe_02_l",
        "indextoe_01_l": "indextoe_01_l",
        "indextoe_02_l": "indextoe_02_l",
        "middletoe_01_l": "middletoe_01_l",
        "middletoe_02_l": "middletoe_02_l",
        "ringtoe_01_l": "ringtoe_01_l",
        "ringtoe_02_l": "ringtoe_02_l",
        "littletoe_01_l": "littletoe_01_l",
        "littletoe_02_l": "littletoe_02_l",
        "index_metacarpal_r": "index_metacarpal_r",
        "index_01_r": "index_01_r",
        "index_02_r": "index_02_r",
        "index_03_r": "index_03_r",
        "middle_metacarpal_r": "middle_metacarpal_r",
        "middle_01_r": "middle_01_r",
        "middle_02_r": "middle_02_r",
        "middle_03_r": "middle_03_r",
        "ring_metacarpal_r": "ring_metacarpal_r",
        "ring_01_r": "ring_01_r",
        "ring_02_r": "ring_02_r",
        "ring_03_r": "ring_03_r",
        "pinky_metacarpal_r": "pinky_metacarpal_r",
        "pinky_01_r": "pinky_01_r",
        "pinky_02_r": "pinky_02_r",
        "pinky_03_r": "pinky_03_r",
        "thumb_01_r": "thumb_01_r",
        "thumb_02_r": "thumb_02_r",
        "thumb_03_r": "thumb_03_r",
        "bigtoe_01_r": "bigtoe_01_r",
        "bigtoe_02_r": "bigtoe_02_r",
        "indextoe_01_r": "indextoe_01_r",
        "indextoe_02_r": "indextoe_02_r",
        "middletoe_01_r": "middletoe_01_r",
        "middletoe_02_r": "middletoe_02_r",
        "ringtoe_01_r": "ringtoe_01_r",
        "ringtoe_02_r": "ringtoe_02_r",
        "littletoe_01_r": "littletoe_01_r",
        "littletoe_02_r": "littletoe_02_r"
      },
      "kinematicChains": {
        "spineChain": [
          "pelvis",
          "spine_01",
          "spine_03",
          "spine_04",
          "spine_05",
          "neck_01",
          "neck_02",
          "head"
        ],
        "ikLimbs": {
          "left_leg": {
            "root": "thigh_l",
            "mid": "calf_l",
            "effector": "foot_l",
            "poleAxisHint": "-Y"
          },
          "right_leg": {
            "root": "thigh_r",
            "mid": "calf_r",
            "effector": "foot_r",
            "poleAxisHint": "-Y"
          }
        },
        "wingChains": [
          "wing_l_*",
          "wing_r_*",
          "wing_*",
          "Wing_L_*",
          "Wing_R_*"
        ],
        "tailChains": [
          "tail_*",
          "Tail_*",
          "tailSeg*",
          "tentacle_*",
          "Tentacle_*",
          "naga_*",
          "Naga_*"
        ],
        "archetypeLimbPresets": {
          "humanoid": {
            "left_leg": {
              "root": "thigh_l",
              "mid": "calf_l",
              "effector": "foot_l",
              "poleAxisHint": "-Y"
            },
            "right_leg": {
              "root": "thigh_r",
              "mid": "calf_r",
              "effector": "foot_r",
              "poleAxisHint": "-Y"
            }
          },
          "quadruped": {
            "front_left": {
              "root": "upperarm_l",
              "mid": "lowerarm_l",
              "effector": "hand_l",
              "poleAxisHint": "+Y"
            },
            "front_right": {
              "root": "upperarm_r",
              "mid": "lowerarm_r",
              "effector": "hand_r",
              "poleAxisHint": "+Y"
            },
            "back_left": {
              "root": "thigh_l",
              "mid": "calf_l",
              "effector": "foot_l",
              "poleAxisHint": "-Y"
            },
            "back_right": {
              "root": "thigh_r",
              "mid": "calf_r",
              "effector": "foot_r",
              "poleAxisHint": "-Y"
            }
          },
          "centaur": {
            "front_left": {
              "root": "front_thigh_l",
              "mid": "front_calf_l",
              "effector": "front_foot_l",
              "poleAxisHint": "-Y"
            },
            "front_right": {
              "root": "front_thigh_r",
              "mid": "front_calf_r",
              "effector": "front_foot_r",
              "poleAxisHint": "-Y"
            },
            "back_left": {
              "root": "thigh_l",
              "mid": "calf_l",
              "effector": "foot_l",
              "poleAxisHint": "-Y"
            },
            "back_right": {
              "root": "thigh_r",
              "mid": "calf_r",
              "effector": "foot_r",
              "poleAxisHint": "-Y"
            }
          },
          "arachnid": {
            "leg_1": {
              "root": "leg1_coxa_l",
              "mid": "leg1_femur_l",
              "effector": "leg1_tarsus_l",
              "poleAxisHint": "+Z"
            },
            "leg_2": {
              "root": "leg2_coxa_l",
              "mid": "leg2_femur_l",
              "effector": "leg2_tarsus_l",
              "poleAxisHint": "+Z"
            },
            "leg_3": {
              "root": "leg3_coxa_l",
              "mid": "leg3_femur_l",
              "effector": "leg3_tarsus_l",
              "poleAxisHint": "+Z"
            },
            "leg_4": {
              "root": "leg4_coxa_l",
              "mid": "leg4_femur_l",
              "effector": "leg4_tarsus_l",
              "poleAxisHint": "+Z"
            },
            "leg_5": {
              "root": "leg1_coxa_r",
              "mid": "leg1_femur_r",
              "effector": "leg1_tarsus_r",
              "poleAxisHint": "+Z"
            },
            "leg_6": {
              "root": "leg2_coxa_r",
              "mid": "leg2_femur_r",
              "effector": "leg2_tarsus_r",
              "poleAxisHint": "+Z"
            },
            "leg_7": {
              "root": "leg3_coxa_r",
              "mid": "leg3_femur_r",
              "effector": "leg3_tarsus_r",
              "poleAxisHint": "+Z"
            },
            "leg_8": {
              "root": "leg4_coxa_r",
              "mid": "leg4_femur_r",
              "effector": "leg4_tarsus_r",
              "poleAxisHint": "+Z"
            }
          },
          "naga": {}
        }
      },
      "secondaryPhysicsNodes": {
        "pectorals": [
          "clavicle_pec_l",
          "clavicle_pec_r"
        ],
        "breathingBones": [
          "spine_04",
          "spine_05"
        ],
        "breathingMorphs": [
          "CTRLBreathing",
          "PBMChestExpand",
          "Breathing_Chest",
          "Breast_Volume"
        ],
        "hairBones": [
          "hair_*",
          "Hair_*",
          "ponytail_*",
          "bangs_*",
          "strand_*",
          "lHair*",
          "rHair*"
        ],
        "clothBones": [
          "skirt_*",
          "Skirt_*",
          "cape_*",
          "Cape_*",
          "coat_*",
          "sleeve_*",
          "ribbon_*",
          "cloth_*"
        ],
        "jewelryPendulums": [
          "earring_*",
          "Earring_*",
          "pendant_*",
          "necklace_*",
          "chain_*",
          "charm_*",
          "tassel_*"
        ]
      },
      "poseDrivenJcmRules": [
        {
          "ruleId": "thigh_fwd_l",
          "boneCanonical": "thigh_l",
          "boneLocal": "thigh_l",
          "axis": "X",
          "minAngleDeg": 15.0,
          "maxAngleDeg": 115.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMThighFwd_115_L",
              "pJCMThighFwd_57_L"
            ],
            "Genesis9": [
              "body_bs_ThighFwd_115_L",
              "pJCMThighFwd_115_L"
            ],
            "Genesis3": [
              "pJCMThighFwd_115_L",
              "pJCMThighFwd_57_L"
            ],
            "Canonical": [
              "JCM_ThighFwd_L",
              "Fix_HipBend_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ThighFwd*L*",
            "*HipFold*L*",
            "Fix_*Thigh*L*"
          ]
        },
        {
          "ruleId": "thigh_fwd_r",
          "boneCanonical": "thigh_r",
          "boneLocal": "thigh_r",
          "axis": "X",
          "minAngleDeg": 15.0,
          "maxAngleDeg": 115.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMThighFwd_115_R",
              "pJCMThighFwd_57_R"
            ],
            "Genesis9": [
              "body_bs_ThighFwd_115_R",
              "pJCMThighFwd_115_R"
            ],
            "Genesis3": [
              "pJCMThighFwd_115_R",
              "pJCMThighFwd_57_R"
            ],
            "Canonical": [
              "JCM_ThighFwd_R",
              "Fix_HipBend_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ThighFwd*R*",
            "*HipFold*R*",
            "Fix_*Thigh*R*"
          ]
        },
        {
          "ruleId": "knee_bend_l",
          "boneCanonical": "calf_l",
          "boneLocal": "calf_l",
          "axis": "X",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 155.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShinBend_155_L",
              "pJCMShinBend_90_L"
            ],
            "Genesis9": [
              "body_bs_ShinBend_155_L",
              "pJCMShinBend_155_L"
            ],
            "Genesis3": [
              "pJCMShinBend_155_L",
              "pJCMShinBend_90_L"
            ],
            "Canonical": [
              "JCM_KneeBend_L",
              "Fix_KneeBend_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShinBend*L*",
            "*KneeFold*L*",
            "Fix_*Knee*L*"
          ]
        },
        {
          "ruleId": "knee_bend_r",
          "boneCanonical": "calf_r",
          "boneLocal": "calf_r",
          "axis": "X",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 155.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShinBend_155_R",
              "pJCMShinBend_90_R"
            ],
            "Genesis9": [
              "body_bs_ShinBend_155_R",
              "pJCMShinBend_155_R"
            ],
            "Genesis3": [
              "pJCMShinBend_155_R",
              "pJCMShinBend_90_R"
            ],
            "Canonical": [
              "JCM_KneeBend_R",
              "Fix_KneeBend_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShinBend*R*",
            "*KneeFold*R*",
            "Fix_*Knee*R*"
          ]
        },
        {
          "ruleId": "shoulder_down_l",
          "boneCanonical": "upperarm_l",
          "boneLocal": "upperarm_l",
          "axis": "Z",
          "minAngleDeg": 10.0,
          "maxAngleDeg": 55.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShldrDown_40_L",
              "pJCMShldrFront_L"
            ],
            "Genesis9": [
              "body_bs_UpperArmDown_L",
              "pJCMShldrDown_40_L"
            ],
            "Genesis3": [
              "pJCMShldrDown_40_L"
            ],
            "Canonical": [
              "JCM_ShoulderDown_L",
              "Fix_ArmpitFold_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShldrDown*L*",
            "*Armpit*L*",
            "Fix_*Sleeve*L*"
          ]
        },
        {
          "ruleId": "shoulder_down_r",
          "boneCanonical": "upperarm_r",
          "boneLocal": "upperarm_r",
          "axis": "Z",
          "minAngleDeg": 10.0,
          "maxAngleDeg": 55.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShldrDown_40_R",
              "pJCMShldrFront_R"
            ],
            "Genesis9": [
              "body_bs_UpperArmDown_R",
              "pJCMShldrDown_40_R"
            ],
            "Genesis3": [
              "pJCMShldrDown_40_R"
            ],
            "Canonical": [
              "JCM_ShoulderDown_R",
              "Fix_ArmpitFold_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShldrDown*R*",
            "*Armpit*R*",
            "Fix_*Sleeve*R*"
          ]
        },
        {
          "ruleId": "elbow_bend_l",
          "boneCanonical": "lowerarm_l",
          "boneLocal": "lowerarm_l",
          "axis": "Y",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 135.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMForeArmFwd_135_L",
              "pJCMForeArmFwd_75_L"
            ],
            "Genesis9": [
              "body_bs_ForearmBend_135_L",
              "pJCMForeArmFwd_135_L"
            ],
            "Genesis3": [
              "pJCMForeArmFwd_135_L"
            ],
            "Canonical": [
              "JCM_ElbowBend_L",
              "Fix_ElbowFold_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ForeArmFwd*L*",
            "*ElbowFold*L*",
            "Fix_*Elbow*L*"
          ]
        },
        {
          "ruleId": "elbow_bend_r",
          "boneCanonical": "lowerarm_r",
          "boneLocal": "lowerarm_r",
          "axis": "Y",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 135.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMForeArmFwd_135_R",
              "pJCMForeArmFwd_75_R"
            ],
            "Genesis9": [
              "body_bs_ForearmBend_135_R",
              "pJCMForeArmFwd_135_R"
            ],
            "Genesis3": [
              "pJCMForeArmFwd_135_R"
            ],
            "Canonical": [
              "JCM_ElbowBend_R",
              "Fix_ElbowFold_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ForeArmFwd*R*",
            "*ElbowFold*R*",
            "Fix_*Elbow*R*"
          ]
        },
        {
          "ruleId": "abdomen_fwd",
          "boneCanonical": "spine_01",
          "boneLocal": "spine_01",
          "axis": "X",
          "minAngleDeg": 10.0,
          "maxAngleDeg": 45.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMAbdomenFwd_35",
              "pJCMAbdomenLowerFwd_Navel"
            ],
            "Genesis9": [
              "body_bs_Spine1Fwd_35",
              "pJCMAbdomenFwd_35"
            ],
            "Genesis3": [
              "pJCMAbdomenFwd_35"
            ],
            "Canonical": [
              "JCM_AbdomenFwd",
              "Fix_WaistCrease"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*AbdomenFwd*",
            "*WaistFold*",
            "*WaistCrease*",
            "Fix_*Torso*"
          ]
        }
      ]
    },
    "Ue5Mannequin": {
      "targetKey": "Ue5Mannequin",
      "displayName": "Unreal Engine 5 (Manny / Quinn / MetaHuman)",
      "engine": "Unreal Engine 5",
      "upAxis": "Z",
      "forwardAxis": "-Y",
      "unitScaleMeters": 0.01,
      "poseStandard": "A-Pose",
      "rootBone": "root",
      "maxBoneInfluencesPerVertex": 8,
      "textureStandard": "UE5_ORM_DirectX",
      "ikHelperBones": [
        "ik_foot_root",
        "ik_foot_l",
        "ik_foot_r",
        "ik_hand_root",
        "ik_hand_gun",
        "ik_hand_l",
        "ik_hand_r"
      ],
      "canonicalToTargetMap": {
        "pelvis": "pelvis",
        "spine_01": "spine_01",
        "spine_03": "spine_03",
        "spine_04": "spine_04",
        "spine_05": "spine_05",
        "clavicle_pec_l": "spine_05",
        "clavicle_pec_r": "spine_05",
        "neck_01": "neck_01",
        "neck_02": "neck_02",
        "head": "head",
        "clavicle_l": "clavicle_l",
        "upperarm_l": "upperarm_l",
        "upperarm_twist_02_l": "upperarm_twist_02_l",
        "lowerarm_l": "lowerarm_l",
        "lowerarm_twist_01_l": "lowerarm_twist_01_l",
        "hand_l": "hand_l",
        "clavicle_r": "clavicle_r",
        "upperarm_r": "upperarm_r",
        "upperarm_twist_02_r": "upperarm_twist_02_r",
        "lowerarm_r": "lowerarm_r",
        "lowerarm_twist_01_r": "lowerarm_twist_01_r",
        "hand_r": "hand_r",
        "thigh_l": "thigh_l",
        "thigh_twist_02_l": "thigh_twist_02_l",
        "calf_l": "calf_l",
        "foot_l": "foot_l",
        "ball_l": "ball_l",
        "thigh_r": "thigh_r",
        "thigh_twist_02_r": "thigh_twist_02_r",
        "calf_r": "calf_r",
        "foot_r": "foot_r",
        "ball_r": "ball_r",
        "index_metacarpal_l": "index_metacarpal_l",
        "index_01_l": "index_01_l",
        "index_02_l": "index_02_l",
        "index_03_l": "index_03_l",
        "middle_metacarpal_l": "middle_metacarpal_l",
        "middle_01_l": "middle_01_l",
        "middle_02_l": "middle_02_l",
        "middle_03_l": "middle_03_l",
        "ring_metacarpal_l": "ring_metacarpal_l",
        "ring_01_l": "ring_01_l",
        "ring_02_l": "ring_02_l",
        "ring_03_l": "ring_03_l",
        "pinky_metacarpal_l": "pinky_metacarpal_l",
        "pinky_01_l": "pinky_01_l",
        "pinky_02_l": "pinky_02_l",
        "pinky_03_l": "pinky_03_l",
        "thumb_01_l": "thumb_01_l",
        "thumb_02_l": "thumb_02_l",
        "thumb_03_l": "thumb_03_l",
        "bigtoe_01_l": "bigtoe_01_l",
        "bigtoe_02_l": "bigtoe_02_l",
        "indextoe_01_l": "indextoe_01_l",
        "indextoe_02_l": "indextoe_02_l",
        "middletoe_01_l": "middletoe_01_l",
        "middletoe_02_l": "middletoe_02_l",
        "ringtoe_01_l": "ringtoe_01_l",
        "ringtoe_02_l": "ringtoe_02_l",
        "littletoe_01_l": "littletoe_01_l",
        "littletoe_02_l": "littletoe_02_l",
        "index_metacarpal_r": "index_metacarpal_r",
        "index_01_r": "index_01_r",
        "index_02_r": "index_02_r",
        "index_03_r": "index_03_r",
        "middle_metacarpal_r": "middle_metacarpal_r",
        "middle_01_r": "middle_01_r",
        "middle_02_r": "middle_02_r",
        "middle_03_r": "middle_03_r",
        "ring_metacarpal_r": "ring_metacarpal_r",
        "ring_01_r": "ring_01_r",
        "ring_02_r": "ring_02_r",
        "ring_03_r": "ring_03_r",
        "pinky_metacarpal_r": "pinky_metacarpal_r",
        "pinky_01_r": "pinky_01_r",
        "pinky_02_r": "pinky_02_r",
        "pinky_03_r": "pinky_03_r",
        "thumb_01_r": "thumb_01_r",
        "thumb_02_r": "thumb_02_r",
        "thumb_03_r": "thumb_03_r",
        "bigtoe_01_r": "bigtoe_01_r",
        "bigtoe_02_r": "bigtoe_02_r",
        "indextoe_01_r": "indextoe_01_r",
        "indextoe_02_r": "indextoe_02_r",
        "middletoe_01_r": "middletoe_01_r",
        "middletoe_02_r": "middletoe_02_r",
        "ringtoe_01_r": "ringtoe_01_r",
        "ringtoe_02_r": "ringtoe_02_r",
        "littletoe_01_r": "littletoe_01_r",
        "littletoe_02_r": "littletoe_02_r"
      },
      "kinematicChains": {
        "spineChain": [
          "pelvis",
          "spine_01",
          "spine_03",
          "spine_04",
          "spine_05",
          "neck_01",
          "neck_02",
          "head"
        ],
        "ikLimbs": {
          "left_leg": {
            "root": "thigh_l",
            "mid": "calf_l",
            "effector": "foot_l",
            "poleAxisHint": "-Y"
          },
          "right_leg": {
            "root": "thigh_r",
            "mid": "calf_r",
            "effector": "foot_r",
            "poleAxisHint": "-Y"
          }
        },
        "wingChains": [
          "wing_l_*",
          "wing_r_*",
          "wing_*",
          "Wing_L_*",
          "Wing_R_*"
        ],
        "tailChains": [
          "tail_*",
          "Tail_*",
          "tailSeg*",
          "tentacle_*",
          "Tentacle_*",
          "naga_*",
          "Naga_*"
        ],
        "archetypeLimbPresets": {}
      },
      "secondaryPhysicsNodes": {
        "pectorals": [
          "spine_05"
        ],
        "breathingBones": [
          "spine_04",
          "spine_05"
        ],
        "breathingMorphs": [
          "CTRLBreathing",
          "PBMChestExpand",
          "Breathing_Chest",
          "Breast_Volume"
        ],
        "hairBones": [
          "hair_*",
          "Hair_*",
          "ponytail_*",
          "bangs_*",
          "strand_*",
          "lHair*",
          "rHair*"
        ],
        "clothBones": [
          "skirt_*",
          "Skirt_*",
          "cape_*",
          "Cape_*",
          "coat_*",
          "sleeve_*",
          "ribbon_*",
          "cloth_*"
        ],
        "jewelryPendulums": [
          "earring_*",
          "Earring_*",
          "pendant_*",
          "necklace_*",
          "chain_*",
          "charm_*",
          "tassel_*"
        ]
      },
      "poseDrivenJcmRules": [
        {
          "ruleId": "thigh_fwd_l",
          "boneCanonical": "thigh_l",
          "boneLocal": "thigh_l",
          "axis": "X",
          "minAngleDeg": 15.0,
          "maxAngleDeg": 115.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMThighFwd_115_L",
              "pJCMThighFwd_57_L"
            ],
            "Genesis9": [
              "body_bs_ThighFwd_115_L",
              "pJCMThighFwd_115_L"
            ],
            "Genesis3": [
              "pJCMThighFwd_115_L",
              "pJCMThighFwd_57_L"
            ],
            "Canonical": [
              "JCM_ThighFwd_L",
              "Fix_HipBend_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ThighFwd*L*",
            "*HipFold*L*",
            "Fix_*Thigh*L*"
          ]
        },
        {
          "ruleId": "thigh_fwd_r",
          "boneCanonical": "thigh_r",
          "boneLocal": "thigh_r",
          "axis": "X",
          "minAngleDeg": 15.0,
          "maxAngleDeg": 115.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMThighFwd_115_R",
              "pJCMThighFwd_57_R"
            ],
            "Genesis9": [
              "body_bs_ThighFwd_115_R",
              "pJCMThighFwd_115_R"
            ],
            "Genesis3": [
              "pJCMThighFwd_115_R",
              "pJCMThighFwd_57_R"
            ],
            "Canonical": [
              "JCM_ThighFwd_R",
              "Fix_HipBend_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ThighFwd*R*",
            "*HipFold*R*",
            "Fix_*Thigh*R*"
          ]
        },
        {
          "ruleId": "knee_bend_l",
          "boneCanonical": "calf_l",
          "boneLocal": "calf_l",
          "axis": "X",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 155.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShinBend_155_L",
              "pJCMShinBend_90_L"
            ],
            "Genesis9": [
              "body_bs_ShinBend_155_L",
              "pJCMShinBend_155_L"
            ],
            "Genesis3": [
              "pJCMShinBend_155_L",
              "pJCMShinBend_90_L"
            ],
            "Canonical": [
              "JCM_KneeBend_L",
              "Fix_KneeBend_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShinBend*L*",
            "*KneeFold*L*",
            "Fix_*Knee*L*"
          ]
        },
        {
          "ruleId": "knee_bend_r",
          "boneCanonical": "calf_r",
          "boneLocal": "calf_r",
          "axis": "X",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 155.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShinBend_155_R",
              "pJCMShinBend_90_R"
            ],
            "Genesis9": [
              "body_bs_ShinBend_155_R",
              "pJCMShinBend_155_R"
            ],
            "Genesis3": [
              "pJCMShinBend_155_R",
              "pJCMShinBend_90_R"
            ],
            "Canonical": [
              "JCM_KneeBend_R",
              "Fix_KneeBend_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShinBend*R*",
            "*KneeFold*R*",
            "Fix_*Knee*R*"
          ]
        },
        {
          "ruleId": "shoulder_down_l",
          "boneCanonical": "upperarm_l",
          "boneLocal": "upperarm_l",
          "axis": "Z",
          "minAngleDeg": 10.0,
          "maxAngleDeg": 55.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShldrDown_40_L",
              "pJCMShldrFront_L"
            ],
            "Genesis9": [
              "body_bs_UpperArmDown_L",
              "pJCMShldrDown_40_L"
            ],
            "Genesis3": [
              "pJCMShldrDown_40_L"
            ],
            "Canonical": [
              "JCM_ShoulderDown_L",
              "Fix_ArmpitFold_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShldrDown*L*",
            "*Armpit*L*",
            "Fix_*Sleeve*L*"
          ]
        },
        {
          "ruleId": "shoulder_down_r",
          "boneCanonical": "upperarm_r",
          "boneLocal": "upperarm_r",
          "axis": "Z",
          "minAngleDeg": 10.0,
          "maxAngleDeg": 55.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShldrDown_40_R",
              "pJCMShldrFront_R"
            ],
            "Genesis9": [
              "body_bs_UpperArmDown_R",
              "pJCMShldrDown_40_R"
            ],
            "Genesis3": [
              "pJCMShldrDown_40_R"
            ],
            "Canonical": [
              "JCM_ShoulderDown_R",
              "Fix_ArmpitFold_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShldrDown*R*",
            "*Armpit*R*",
            "Fix_*Sleeve*R*"
          ]
        },
        {
          "ruleId": "elbow_bend_l",
          "boneCanonical": "lowerarm_l",
          "boneLocal": "lowerarm_l",
          "axis": "Y",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 135.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMForeArmFwd_135_L",
              "pJCMForeArmFwd_75_L"
            ],
            "Genesis9": [
              "body_bs_ForearmBend_135_L",
              "pJCMForeArmFwd_135_L"
            ],
            "Genesis3": [
              "pJCMForeArmFwd_135_L"
            ],
            "Canonical": [
              "JCM_ElbowBend_L",
              "Fix_ElbowFold_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ForeArmFwd*L*",
            "*ElbowFold*L*",
            "Fix_*Elbow*L*"
          ]
        },
        {
          "ruleId": "elbow_bend_r",
          "boneCanonical": "lowerarm_r",
          "boneLocal": "lowerarm_r",
          "axis": "Y",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 135.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMForeArmFwd_135_R",
              "pJCMForeArmFwd_75_R"
            ],
            "Genesis9": [
              "body_bs_ForearmBend_135_R",
              "pJCMForeArmFwd_135_R"
            ],
            "Genesis3": [
              "pJCMForeArmFwd_135_R"
            ],
            "Canonical": [
              "JCM_ElbowBend_R",
              "Fix_ElbowFold_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ForeArmFwd*R*",
            "*ElbowFold*R*",
            "Fix_*Elbow*R*"
          ]
        },
        {
          "ruleId": "abdomen_fwd",
          "boneCanonical": "spine_01",
          "boneLocal": "spine_01",
          "axis": "X",
          "minAngleDeg": 10.0,
          "maxAngleDeg": 45.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMAbdomenFwd_35",
              "pJCMAbdomenLowerFwd_Navel"
            ],
            "Genesis9": [
              "body_bs_Spine1Fwd_35",
              "pJCMAbdomenFwd_35"
            ],
            "Genesis3": [
              "pJCMAbdomenFwd_35"
            ],
            "Canonical": [
              "JCM_AbdomenFwd",
              "Fix_WaistCrease"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*AbdomenFwd*",
            "*WaistFold*",
            "*WaistCrease*",
            "Fix_*Torso*"
          ]
        }
      ]
    },
    "UnityHumanoid": {
      "targetKey": "UnityHumanoid",
      "displayName": "Unity (Mecanim Humanoid, Y-Up, Meters)",
      "engine": "Unity URP / HDRP",
      "upAxis": "Y",
      "forwardAxis": "Z",
      "unitScaleMeters": 1.0,
      "fbxGlobalScaleFromCm": 0.01,
      "poseStandard": "T-Pose / A-Pose",
      "rootBone": "Hips",
      "maxBoneInfluencesPerVertex": 4,
      "textureStandard": "Unity_MaskMap_OpenGL",
      "ikHelperBones": [],
      "canonicalToTargetMap": {
        "pelvis": "Hips",
        "spine_01": "Spine",
        "spine_03": "Chest",
        "spine_04": "UpperChest",
        "spine_05": "UpperChest",
        "clavicle_pec_l": "UpperChest",
        "clavicle_pec_r": "UpperChest",
        "neck_01": "Neck",
        "neck_02": "Neck",
        "head": "Head",
        "clavicle_l": "LeftShoulder",
        "upperarm_l": "LeftUpperArm",
        "upperarm_twist_02_l": "LeftUpperArm",
        "lowerarm_l": "LeftLowerArm",
        "lowerarm_twist_01_l": "LeftLowerArm",
        "hand_l": "LeftHand",
        "clavicle_r": "RightShoulder",
        "upperarm_r": "RightUpperArm",
        "upperarm_twist_02_r": "RightUpperArm",
        "lowerarm_r": "RightLowerArm",
        "lowerarm_twist_01_r": "RightLowerArm",
        "hand_r": "RightHand",
        "thigh_l": "LeftUpperLeg",
        "thigh_twist_02_l": "LeftUpperLeg",
        "calf_l": "LeftLowerLeg",
        "foot_l": "LeftFoot",
        "ball_l": "LeftToes",
        "thigh_r": "RightUpperLeg",
        "thigh_twist_02_r": "RightUpperLeg",
        "calf_r": "RightLowerLeg",
        "foot_r": "RightFoot",
        "ball_r": "RightToes",
        "thumb_01_l": "LeftThumbProximal",
        "thumb_02_l": "LeftThumbIntermediate",
        "thumb_03_l": "LeftThumbDistal",
        "thumb_01_r": "RightThumbProximal",
        "thumb_02_r": "RightThumbIntermediate",
        "thumb_03_r": "RightThumbDistal",
        "index_metacarpal_l": "LeftHand",
        "index_01_l": "LeftIndexProximal",
        "index_02_l": "LeftIndexIntermediate",
        "index_03_l": "LeftIndexDistal",
        "index_metacarpal_r": "RightHand",
        "index_01_r": "RightIndexProximal",
        "index_02_r": "RightIndexIntermediate",
        "index_03_r": "RightIndexDistal",
        "middle_metacarpal_l": "LeftHand",
        "middle_01_l": "LeftMiddleProximal",
        "middle_02_l": "LeftMiddleIntermediate",
        "middle_03_l": "LeftMiddleDistal",
        "middle_metacarpal_r": "RightHand",
        "middle_01_r": "RightMiddleProximal",
        "middle_02_r": "RightMiddleIntermediate",
        "middle_03_r": "RightMiddleDistal",
        "ring_metacarpal_l": "LeftHand",
        "ring_01_l": "LeftRingProximal",
        "ring_02_l": "LeftRingIntermediate",
        "ring_03_l": "LeftRingDistal",
        "ring_metacarpal_r": "RightHand",
        "ring_01_r": "RightRingProximal",
        "ring_02_r": "RightRingIntermediate",
        "ring_03_r": "RightRingDistal",
        "pinky_metacarpal_l": "LeftHand",
        "pinky_01_l": "LeftLittleProximal",
        "pinky_02_l": "LeftLittleIntermediate",
        "pinky_03_l": "LeftLittleDistal",
        "pinky_metacarpal_r": "RightHand",
        "pinky_01_r": "RightLittleProximal",
        "pinky_02_r": "RightLittleIntermediate",
        "pinky_03_r": "RightLittleDistal",
        "bigtoe_01_l": "LeftToes",
        "bigtoe_02_l": "LeftToes",
        "indextoe_01_l": "LeftToes",
        "indextoe_02_l": "LeftToes",
        "middletoe_01_l": "LeftToes",
        "middletoe_02_l": "LeftToes",
        "ringtoe_01_l": "LeftToes",
        "ringtoe_02_l": "LeftToes",
        "littletoe_01_l": "LeftToes",
        "littletoe_02_l": "LeftToes",
        "bigtoe_01_r": "RightToes",
        "bigtoe_02_r": "RightToes",
        "indextoe_01_r": "RightToes",
        "indextoe_02_r": "RightToes",
        "middletoe_01_r": "RightToes",
        "middletoe_02_r": "RightToes",
        "ringtoe_01_r": "RightToes",
        "ringtoe_02_r": "RightToes",
        "littletoe_01_r": "RightToes",
        "littletoe_02_r": "RightToes"
      },
      "kinematicChains": {
        "spineChain": [
          "Hips",
          "Spine",
          "Chest",
          "UpperChest",
          "Neck",
          "Head"
        ],
        "ikLimbs": {
          "left_leg": {
            "root": "LeftUpperLeg",
            "mid": "LeftLowerLeg",
            "effector": "LeftFoot",
            "poleAxisHint": "+Z"
          },
          "right_leg": {
            "root": "RightUpperLeg",
            "mid": "RightLowerLeg",
            "effector": "RightFoot",
            "poleAxisHint": "+Z"
          }
        },
        "wingChains": [
          "wing_l_*",
          "wing_r_*",
          "wing_*",
          "Wing_L_*",
          "Wing_R_*"
        ],
        "tailChains": [
          "tail_*",
          "Tail_*",
          "tailSeg*",
          "tentacle_*",
          "Tentacle_*",
          "naga_*",
          "Naga_*"
        ],
        "archetypeLimbPresets": {}
      },
      "secondaryPhysicsNodes": {
        "pectorals": [
          "UpperChest"
        ],
        "breathingBones": [
          "UpperChest"
        ],
        "breathingMorphs": [
          "CTRLBreathing",
          "PBMChestExpand",
          "Breathing_Chest",
          "Breast_Volume"
        ],
        "hairBones": [
          "hair_*",
          "Hair_*",
          "ponytail_*",
          "bangs_*",
          "strand_*",
          "lHair*",
          "rHair*"
        ],
        "clothBones": [
          "skirt_*",
          "Skirt_*",
          "cape_*",
          "Cape_*",
          "coat_*",
          "sleeve_*",
          "ribbon_*",
          "cloth_*"
        ],
        "jewelryPendulums": [
          "earring_*",
          "Earring_*",
          "pendant_*",
          "necklace_*",
          "chain_*",
          "charm_*",
          "tassel_*"
        ]
      },
      "poseDrivenJcmRules": [
        {
          "ruleId": "thigh_fwd_l",
          "boneCanonical": "thigh_l",
          "boneLocal": "LeftUpperLeg",
          "axis": "X",
          "minAngleDeg": 15.0,
          "maxAngleDeg": 115.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMThighFwd_115_L",
              "pJCMThighFwd_57_L"
            ],
            "Genesis9": [
              "body_bs_ThighFwd_115_L",
              "pJCMThighFwd_115_L"
            ],
            "Genesis3": [
              "pJCMThighFwd_115_L",
              "pJCMThighFwd_57_L"
            ],
            "Canonical": [
              "JCM_ThighFwd_L",
              "Fix_HipBend_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ThighFwd*L*",
            "*HipFold*L*",
            "Fix_*Thigh*L*"
          ]
        },
        {
          "ruleId": "thigh_fwd_r",
          "boneCanonical": "thigh_r",
          "boneLocal": "RightUpperLeg",
          "axis": "X",
          "minAngleDeg": 15.0,
          "maxAngleDeg": 115.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMThighFwd_115_R",
              "pJCMThighFwd_57_R"
            ],
            "Genesis9": [
              "body_bs_ThighFwd_115_R",
              "pJCMThighFwd_115_R"
            ],
            "Genesis3": [
              "pJCMThighFwd_115_R",
              "pJCMThighFwd_57_R"
            ],
            "Canonical": [
              "JCM_ThighFwd_R",
              "Fix_HipBend_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ThighFwd*R*",
            "*HipFold*R*",
            "Fix_*Thigh*R*"
          ]
        },
        {
          "ruleId": "knee_bend_l",
          "boneCanonical": "calf_l",
          "boneLocal": "LeftLowerLeg",
          "axis": "X",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 155.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShinBend_155_L",
              "pJCMShinBend_90_L"
            ],
            "Genesis9": [
              "body_bs_ShinBend_155_L",
              "pJCMShinBend_155_L"
            ],
            "Genesis3": [
              "pJCMShinBend_155_L",
              "pJCMShinBend_90_L"
            ],
            "Canonical": [
              "JCM_KneeBend_L",
              "Fix_KneeBend_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShinBend*L*",
            "*KneeFold*L*",
            "Fix_*Knee*L*"
          ]
        },
        {
          "ruleId": "knee_bend_r",
          "boneCanonical": "calf_r",
          "boneLocal": "RightLowerLeg",
          "axis": "X",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 155.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShinBend_155_R",
              "pJCMShinBend_90_R"
            ],
            "Genesis9": [
              "body_bs_ShinBend_155_R",
              "pJCMShinBend_155_R"
            ],
            "Genesis3": [
              "pJCMShinBend_155_R",
              "pJCMShinBend_90_R"
            ],
            "Canonical": [
              "JCM_KneeBend_R",
              "Fix_KneeBend_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShinBend*R*",
            "*KneeFold*R*",
            "Fix_*Knee*R*"
          ]
        },
        {
          "ruleId": "shoulder_down_l",
          "boneCanonical": "upperarm_l",
          "boneLocal": "LeftUpperArm",
          "axis": "Z",
          "minAngleDeg": 10.0,
          "maxAngleDeg": 55.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShldrDown_40_L",
              "pJCMShldrFront_L"
            ],
            "Genesis9": [
              "body_bs_UpperArmDown_L",
              "pJCMShldrDown_40_L"
            ],
            "Genesis3": [
              "pJCMShldrDown_40_L"
            ],
            "Canonical": [
              "JCM_ShoulderDown_L",
              "Fix_ArmpitFold_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShldrDown*L*",
            "*Armpit*L*",
            "Fix_*Sleeve*L*"
          ]
        },
        {
          "ruleId": "shoulder_down_r",
          "boneCanonical": "upperarm_r",
          "boneLocal": "RightUpperArm",
          "axis": "Z",
          "minAngleDeg": 10.0,
          "maxAngleDeg": 55.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMShldrDown_40_R",
              "pJCMShldrFront_R"
            ],
            "Genesis9": [
              "body_bs_UpperArmDown_R",
              "pJCMShldrDown_40_R"
            ],
            "Genesis3": [
              "pJCMShldrDown_40_R"
            ],
            "Canonical": [
              "JCM_ShoulderDown_R",
              "Fix_ArmpitFold_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ShldrDown*R*",
            "*Armpit*R*",
            "Fix_*Sleeve*R*"
          ]
        },
        {
          "ruleId": "elbow_bend_l",
          "boneCanonical": "lowerarm_l",
          "boneLocal": "LeftLowerArm",
          "axis": "Y",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 135.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMForeArmFwd_135_L",
              "pJCMForeArmFwd_75_L"
            ],
            "Genesis9": [
              "body_bs_ForearmBend_135_L",
              "pJCMForeArmFwd_135_L"
            ],
            "Genesis3": [
              "pJCMForeArmFwd_135_L"
            ],
            "Canonical": [
              "JCM_ElbowBend_L",
              "Fix_ElbowFold_L"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ForeArmFwd*L*",
            "*ElbowFold*L*",
            "Fix_*Elbow*L*"
          ]
        },
        {
          "ruleId": "elbow_bend_r",
          "boneCanonical": "lowerarm_r",
          "boneLocal": "RightLowerArm",
          "axis": "Y",
          "minAngleDeg": 20.0,
          "maxAngleDeg": 135.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMForeArmFwd_135_R",
              "pJCMForeArmFwd_75_R"
            ],
            "Genesis9": [
              "body_bs_ForearmBend_135_R",
              "pJCMForeArmFwd_135_R"
            ],
            "Genesis3": [
              "pJCMForeArmFwd_135_R"
            ],
            "Canonical": [
              "JCM_ElbowBend_R",
              "Fix_ElbowFold_R"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*ForeArmFwd*R*",
            "*ElbowFold*R*",
            "Fix_*Elbow*R*"
          ]
        },
        {
          "ruleId": "abdomen_fwd",
          "boneCanonical": "spine_01",
          "boneLocal": "Spine",
          "axis": "X",
          "minAngleDeg": 10.0,
          "maxAngleDeg": 45.0,
          "morphNamesByTarget": {
            "Genesis8": [
              "pJCMAbdomenFwd_35",
              "pJCMAbdomenLowerFwd_Navel"
            ],
            "Genesis9": [
              "body_bs_Spine1Fwd_35",
              "pJCMAbdomenFwd_35"
            ],
            "Genesis3": [
              "pJCMAbdomenFwd_35"
            ],
            "Canonical": [
              "JCM_AbdomenFwd",
              "Fix_WaistCrease"
            ]
          },
          "includeClothingMeshes": true,
          "clothMorphPatterns": [
            "*AbdomenFwd*",
            "*WaistFold*",
            "*WaistCrease*",
            "Fix_*Torso*"
          ]
        }
      ]
    }
  },
  "kinematicChains": {
    "spineChain": [
      "pelvis",
      "spine_01",
      "spine_03",
      "spine_04",
      "spine_05",
      "neck_01",
      "neck_02",
      "head"
    ],
    "ikLimbs": {
      "left_leg": {
        "root": "thigh_l",
        "mid": "calf_l",
        "effector": "foot_l",
        "poleAxisHint": "-Y"
      },
      "right_leg": {
        "root": "thigh_r",
        "mid": "calf_r",
        "effector": "foot_r",
        "poleAxisHint": "-Y"
      }
    },
    "wingChains": [
      "wing_*",
      "wing_l_*",
      "wing_r_*",
      "lWing*",
      "rWing*",
      "l_wing*",
      "r_wing*",
      "Wing_L_*",
      "Wing_R_*"
    ],
    "tailChains": [
      "tail_*",
      "Tail_*",
      "tailSeg*",
      "tentacle_*",
      "Tentacle_*",
      "naga_*",
      "Naga_*"
    ],
    "archetypeLimbPresets": {
      "humanoid": {
        "left_leg": {
          "root": "thigh_l",
          "mid": "calf_l",
          "effector": "foot_l",
          "poleAxisHint": "-Y"
        },
        "right_leg": {
          "root": "thigh_r",
          "mid": "calf_r",
          "effector": "foot_r",
          "poleAxisHint": "-Y"
        }
      },
      "quadruped": {
        "front_left": {
          "root": "upperarm_l",
          "mid": "lowerarm_l",
          "effector": "hand_l",
          "poleAxisHint": "+Y"
        },
        "front_right": {
          "root": "upperarm_r",
          "mid": "lowerarm_r",
          "effector": "hand_r",
          "poleAxisHint": "+Y"
        },
        "back_left": {
          "root": "thigh_l",
          "mid": "calf_l",
          "effector": "foot_l",
          "poleAxisHint": "-Y"
        },
        "back_right": {
          "root": "thigh_r",
          "mid": "calf_r",
          "effector": "foot_r",
          "poleAxisHint": "-Y"
        }
      },
      "centaur": {
        "front_left": {
          "root": "front_thigh_l",
          "mid": "front_calf_l",
          "effector": "front_foot_l",
          "poleAxisHint": "-Y"
        },
        "front_right": {
          "root": "front_thigh_r",
          "mid": "front_calf_r",
          "effector": "front_foot_r",
          "poleAxisHint": "-Y"
        },
        "back_left": {
          "root": "thigh_l",
          "mid": "calf_l",
          "effector": "foot_l",
          "poleAxisHint": "-Y"
        },
        "back_right": {
          "root": "thigh_r",
          "mid": "calf_r",
          "effector": "foot_r",
          "poleAxisHint": "-Y"
        }
      },
      "arachnid": {
        "leg_1": {
          "root": "leg1_coxa_l",
          "mid": "leg1_femur_l",
          "effector": "leg1_tarsus_l",
          "poleAxisHint": "+Z"
        },
        "leg_2": {
          "root": "leg2_coxa_l",
          "mid": "leg2_femur_l",
          "effector": "leg2_tarsus_l",
          "poleAxisHint": "+Z"
        },
        "leg_3": {
          "root": "leg3_coxa_l",
          "mid": "leg3_femur_l",
          "effector": "leg3_tarsus_l",
          "poleAxisHint": "+Z"
        },
        "leg_4": {
          "root": "leg4_coxa_l",
          "mid": "leg4_femur_l",
          "effector": "leg4_tarsus_l",
          "poleAxisHint": "+Z"
        },
        "leg_5": {
          "root": "leg1_coxa_r",
          "mid": "leg1_femur_r",
          "effector": "leg1_tarsus_r",
          "poleAxisHint": "+Z"
        },
        "leg_6": {
          "root": "leg2_coxa_r",
          "mid": "leg2_femur_r",
          "effector": "leg2_tarsus_r",
          "poleAxisHint": "+Z"
        },
        "leg_7": {
          "root": "leg3_coxa_r",
          "mid": "leg3_femur_r",
          "effector": "leg3_tarsus_r",
          "poleAxisHint": "+Z"
        },
        "leg_8": {
          "root": "leg4_coxa_r",
          "mid": "leg4_femur_r",
          "effector": "leg4_tarsus_r",
          "poleAxisHint": "+Z"
        }
      },
      "naga": {}
    }
  },
  "secondaryPhysicsNodes": {
    "pectorals": [
      "clavicle_pec_l",
      "clavicle_pec_r"
    ],
    "breathingBones": [
      "spine_04",
      "spine_05"
    ],
    "breathingMorphs": [
      "CTRLBreathing",
      "PBMChestExpand",
      "Breathing_Chest",
      "Breast_Volume"
    ],
    "hairBones": [
      "hair_*",
      "Hair_*",
      "ponytail_*",
      "bangs_*",
      "strand_*",
      "lHair*",
      "rHair*"
    ],
    "clothBones": [
      "skirt_*",
      "Skirt_*",
      "cape_*",
      "Cape_*",
      "coat_*",
      "sleeve_*",
      "ribbon_*",
      "cloth_*"
    ],
    "jewelryPendulums": [
      "earring_*",
      "Earring_*",
      "pendant_*",
      "necklace_*",
      "chain_*",
      "charm_*",
      "tassel_*"
    ]
  },
  "poseDrivenJcmRules": [
    {
      "ruleId": "thigh_fwd_l",
      "boneCanonical": "thigh_l",
      "boneLocal": "thigh_l",
      "axis": "X",
      "minAngleDeg": 15.0,
      "maxAngleDeg": 115.0,
      "morphNamesByTarget": {
        "Genesis8": [
          "pJCMThighFwd_115_L",
          "pJCMThighFwd_57_L"
        ],
        "Genesis9": [
          "body_bs_ThighFwd_115_L",
          "pJCMThighFwd_115_L"
        ],
        "Genesis3": [
          "pJCMThighFwd_115_L",
          "pJCMThighFwd_57_L"
        ],
        "Canonical": [
          "JCM_ThighFwd_L",
          "Fix_HipBend_L"
        ]
      },
      "includeClothingMeshes": true,
      "clothMorphPatterns": [
        "*ThighFwd*L*",
        "*HipFold*L*",
        "Fix_*Thigh*L*"
      ]
    },
    {
      "ruleId": "thigh_fwd_r",
      "boneCanonical": "thigh_r",
      "boneLocal": "thigh_r",
      "axis": "X",
      "minAngleDeg": 15.0,
      "maxAngleDeg": 115.0,
      "morphNamesByTarget": {
        "Genesis8": [
          "pJCMThighFwd_115_R",
          "pJCMThighFwd_57_R"
        ],
        "Genesis9": [
          "body_bs_ThighFwd_115_R",
          "pJCMThighFwd_115_R"
        ],
        "Genesis3": [
          "pJCMThighFwd_115_R",
          "pJCMThighFwd_57_R"
        ],
        "Canonical": [
          "JCM_ThighFwd_R",
          "Fix_HipBend_R"
        ]
      },
      "includeClothingMeshes": true,
      "clothMorphPatterns": [
        "*ThighFwd*R*",
        "*HipFold*R*",
        "Fix_*Thigh*R*"
      ]
    },
    {
      "ruleId": "knee_bend_l",
      "boneCanonical": "calf_l",
      "boneLocal": "calf_l",
      "axis": "X",
      "minAngleDeg": 20.0,
      "maxAngleDeg": 155.0,
      "morphNamesByTarget": {
        "Genesis8": [
          "pJCMShinBend_155_L",
          "pJCMShinBend_90_L"
        ],
        "Genesis9": [
          "body_bs_ShinBend_155_L",
          "pJCMShinBend_155_L"
        ],
        "Genesis3": [
          "pJCMShinBend_155_L",
          "pJCMShinBend_90_L"
        ],
        "Canonical": [
          "JCM_KneeBend_L",
          "Fix_KneeBend_L"
        ]
      },
      "includeClothingMeshes": true,
      "clothMorphPatterns": [
        "*ShinBend*L*",
        "*KneeFold*L*",
        "Fix_*Knee*L*"
      ]
    },
    {
      "ruleId": "knee_bend_r",
      "boneCanonical": "calf_r",
      "boneLocal": "calf_r",
      "axis": "X",
      "minAngleDeg": 20.0,
      "maxAngleDeg": 155.0,
      "morphNamesByTarget": {
        "Genesis8": [
          "pJCMShinBend_155_R",
          "pJCMShinBend_90_R"
        ],
        "Genesis9": [
          "body_bs_ShinBend_155_R",
          "pJCMShinBend_155_R"
        ],
        "Genesis3": [
          "pJCMShinBend_155_R",
          "pJCMShinBend_90_R"
        ],
        "Canonical": [
          "JCM_KneeBend_R",
          "Fix_KneeBend_R"
        ]
      },
      "includeClothingMeshes": true,
      "clothMorphPatterns": [
        "*ShinBend*R*",
        "*KneeFold*R*",
        "Fix_*Knee*R*"
      ]
    },
    {
      "ruleId": "shoulder_down_l",
      "boneCanonical": "upperarm_l",
      "boneLocal": "upperarm_l",
      "axis": "Z",
      "minAngleDeg": 10.0,
      "maxAngleDeg": 55.0,
      "morphNamesByTarget": {
        "Genesis8": [
          "pJCMShldrDown_40_L",
          "pJCMShldrFront_L"
        ],
        "Genesis9": [
          "body_bs_UpperArmDown_L",
          "pJCMShldrDown_40_L"
        ],
        "Genesis3": [
          "pJCMShldrDown_40_L"
        ],
        "Canonical": [
          "JCM_ShoulderDown_L",
          "Fix_ArmpitFold_L"
        ]
      },
      "includeClothingMeshes": true,
      "clothMorphPatterns": [
        "*ShldrDown*L*",
        "*Armpit*L*",
        "Fix_*Sleeve*L*"
      ]
    },
    {
      "ruleId": "shoulder_down_r",
      "boneCanonical": "upperarm_r",
      "boneLocal": "upperarm_r",
      "axis": "Z",
      "minAngleDeg": 10.0,
      "maxAngleDeg": 55.0,
      "morphNamesByTarget": {
        "Genesis8": [
          "pJCMShldrDown_40_R",
          "pJCMShldrFront_R"
        ],
        "Genesis9": [
          "body_bs_UpperArmDown_R",
          "pJCMShldrDown_40_R"
        ],
        "Genesis3": [
          "pJCMShldrDown_40_R"
        ],
        "Canonical": [
          "JCM_ShoulderDown_R",
          "Fix_ArmpitFold_R"
        ]
      },
      "includeClothingMeshes": true,
      "clothMorphPatterns": [
        "*ShldrDown*R*",
        "*Armpit*R*",
        "Fix_*Sleeve*R*"
      ]
    },
    {
      "ruleId": "elbow_bend_l",
      "boneCanonical": "lowerarm_l",
      "boneLocal": "lowerarm_l",
      "axis": "Y",
      "minAngleDeg": 20.0,
      "maxAngleDeg": 135.0,
      "morphNamesByTarget": {
        "Genesis8": [
          "pJCMForeArmFwd_135_L",
          "pJCMForeArmFwd_75_L"
        ],
        "Genesis9": [
          "body_bs_ForearmBend_135_L",
          "pJCMForeArmFwd_135_L"
        ],
        "Genesis3": [
          "pJCMForeArmFwd_135_L"
        ],
        "Canonical": [
          "JCM_ElbowBend_L",
          "Fix_ElbowFold_L"
        ]
      },
      "includeClothingMeshes": true,
      "clothMorphPatterns": [
        "*ForeArmFwd*L*",
        "*ElbowFold*L*",
        "Fix_*Elbow*L*"
      ]
    },
    {
      "ruleId": "elbow_bend_r",
      "boneCanonical": "lowerarm_r",
      "boneLocal": "lowerarm_r",
      "axis": "Y",
      "minAngleDeg": 20.0,
      "maxAngleDeg": 135.0,
      "morphNamesByTarget": {
        "Genesis8": [
          "pJCMForeArmFwd_135_R",
          "pJCMForeArmFwd_75_R"
        ],
        "Genesis9": [
          "body_bs_ForearmBend_135_R",
          "pJCMForeArmFwd_135_R"
        ],
        "Genesis3": [
          "pJCMForeArmFwd_135_R"
        ],
        "Canonical": [
          "JCM_ElbowBend_R",
          "Fix_ElbowFold_R"
        ]
      },
      "includeClothingMeshes": true,
      "clothMorphPatterns": [
        "*ForeArmFwd*R*",
        "*ElbowFold*R*",
        "Fix_*Elbow*R*"
      ]
    },
    {
      "ruleId": "abdomen_fwd",
      "boneCanonical": "spine_01",
      "boneLocal": "spine_01",
      "axis": "X",
      "minAngleDeg": 10.0,
      "maxAngleDeg": 45.0,
      "morphNamesByTarget": {
        "Genesis8": [
          "pJCMAbdomenFwd_35",
          "pJCMAbdomenLowerFwd_Navel"
        ],
        "Genesis9": [
          "body_bs_Spine1Fwd_35",
          "pJCMAbdomenFwd_35"
        ],
        "Genesis3": [
          "pJCMAbdomenFwd_35"
        ],
        "Canonical": [
          "JCM_AbdomenFwd",
          "Fix_WaistCrease"
        ]
      },
      "includeClothingMeshes": true,
      "clothMorphPatterns": [
        "*AbdomenFwd*",
        "*WaistFold*",
        "*WaistCrease*",
        "Fix_*Torso*"
      ]
    }
  ]
}
```

### `PROMT.md` (134 строк)

```markdown
# PROMT.md — План этапа: Математический движок анимации, морфинга и физики (`AnimationSolverService`)

> **Статус этапа:** Старт (предыдущий этап полностью завершён: `200/200` тестов `STATUS: PASS`, история архивирована).
> **Стартовая инструкция для следующего агента:**
> *«Прочитай контекст (`PROMT.md`, `AGENTS.md`, `handoff/STATE.json`, `handoff/ROADMAP.md` и `handoff/tasks/T-020/brief.md`), выполни **только Шаг 1 (`T-020`)**, проверь сборку и тесты (`pwsh tools/verify.ps1` на Windows или синтаксис/JSON в облаке) и остановись для передачи на тест пользователю и коммита на GitHub.»*

---

## 1. Общая цель нового этапа

Реализовать в **Universal 3D Hub** единый высокопроизводительный математический движок анимации, морфинга и процедурной физики на стороне C# (**`AnimationSolverService`**) на базе `System.Numerics` (`Vector3`, `Quaternion`, `Matrix4x4`), охватывающий **все 5 живых станций**:
- **DAZ Studio 4.x** (`Scripts/daz_live_exec.dsa`, строго ES5)
- **Blender 4.2–5.2** (`Scripts/blender_live_addon.py`, порт `:17346`, Slotted Actions)
- **Autodesk 3ds Max 2024+** (`Scripts/max_live_listener.py`, порт `:17347`)
- **Unreal Engine 5** (`Scripts/ue5_live_bridge.py`, порт `:17348`)
- **Unity Editor** (`Scripts/UnityLiveBridge.cs`, порт `:17349`)

Локальная LLM (4B–9B параметров на 8 ГБ VRAM) формирует только компактную декларативную JSON-команду **`solve_bio_transition`**. Вся тригонометрия, калибровка длин морфированных костей, Multi-Limb IK (`0 / 2 / 4 / 6–8` конечностей), волны хвостов/наг, махи крыльев, авто-JCM морфы тела и одежды, пружинная физика (`breathing`, `pectorals`, `hair`, `clothing`, маятник украшений `jewelry_pendulums`) и жёсткие сокеты пропсов в руках считаются за миллисекунды в C# в каноническом пространстве, а затем конвертируются в оси, масштаб и имена костей/морфов активной станции.

---

## 2. Эталонный JSON-контракт `solve_bio_transition`

```json
{
  "action": "solve_bio_transition",
  "archetype": "humanoid",
  "fps": 30,
  "start_frame": 0,
  "end_frame": 60,
  "easing": "ease_in_out_back",
  "calibrate_morphed_bone_lengths": true,
  "spine_follow_through": {
    "enabled": true,
    "delay_frames_per_joint": 2.5
  },
  "ik_limbs": {
    "floor_level": 0.0,
    "locked_effectors": ["left_leg", "right_leg"]
  },
  "procedural_anatomy": {
    "tail_wave": {
      "enabled": false,
      "frequency_hz": 1.2,
      "amplitude_deg": 15.0,
      "keep_above_floor": true
    },
    "wing_flap": {
      "enabled": false,
      "frequency_hz": 1.5,
      "amplitude_deg": 35.0,
      "feather_phase_delay": 0.12
    }
  },
  "auto_jcm_morphs": {
    "enabled": true,
    "include_clothing_meshes": true,
    "strength_multiplier": 1.0
  },
  "procedural_physics": {
    "breathing": { "enabled": true, "rate_hz": 0.25, "amplitude": 0.8 },
    "pectorals": { "enabled": true, "stiffness": 140.0, "damping": 9.0 },
    "hair": { "enabled": true, "stiffness": 95.0, "damping": 6.5, "chain_delay": 0.08 },
    "clothing": { "enabled": true, "stiffness": 110.0, "damping": 7.5, "chain_delay": 0.1, "min_inward_angle_deg": -5.0 },
    "jewelry_pendulums": { "enabled": true, "gravity": 9.81, "damping": 0.92 }
  },
  "rigid_sockets": [
    { "prop_node": "Weapon_Right", "attach_bone": "rHand", "maintain_initial_offset": true }
  ]
}
```

---

## 3. Архитектурные требования и ограничения

1. **Полный рабочий код без заглушек (`// TODO`):** каждый шаг должен оставлять решение 100% компилируемым и с проходящими тестами.
2. **Стек и стиль:** `.NET 9.0` WPF, `CommunityToolkit.Mvvm`, математика солвера строго на `System.Numerics` (`Vector3`, `Quaternion`, `Matrix4x4`), без `double.NaN` в сериализуемых моделях.
3. **Обратная совместимость `bone_mapping.json`:** существующий маппинг 9 профилей `Genesis 1–9 ↔ InzoiBase / Ue5Mannequin / UnityHumanoid`, обратимость `ToModKit ↔ ToDaz` и все существующие `200` тестов `Universal3DHub.Tests` не должны ломаться.
4. **Специфика 5 мостов (при реализации в Шагах 4–5):**
   - **DAZ (`daz_live_exec.dsa`):** строго **ES5** (`var`, `function`, без `let`/`const`/`=>`/шаблонных строк), кэширование `DzNode`/`DzProperty` до цикла по кадрам, обязательный `beginUndo()` / `acceptUndo()`.
   - **Blender 4.2–5.2 (`blender_live_addon.py`):** выполнение в главном потоке через `bpy.app.timers`, `bpy.ops.ed.undo_push()`, поддержка **Slotted Actions** Blender 4.4–5.x, без `mesh.use_auto_smooth`.
   - **3ds Max (`max_live_listener.py`):** внутри `with pymxs.undo(True, "AI Bio Animation"):` и `with pymxs.animate(True):`, работа с костями, пропсами и каналами `Morpher`.
   - **UE5 (`ue5_live_bridge.py`):** в Slate post-tick внутри `unreal.ScopedEditorTransaction`, запись ключей и `MorphTarget` кривых.
   - **Unity (`UnityLiveBridge.cs`):** в `EditorApplication.update` с `Undo`, `AnimationClip.SetCurve`, левосторонней `Y-Up` и масштабом `0.01f`, плюс `SkinnedMeshRenderer` BlendShapes.
5. **Один шаг за сеанс:** выполняй строго 1 шаг из чек-листа, не перескакивая вперёд и не трогая чужие шаги.

---

## 4. Чек-лист шагов (`T-020` .. `T-026`)

- **[-> В РАБОТЕ] Шаг 1 (`T-020`) — Контракт `bone_mapping.json` (`v3.1.0`) и C#-модели кинематики/JCM/физики**
  - *Файлы:* `bone_mapping.json`, `Universal3DHub/Universal3DHub/Models/BoneMappingModels.cs`, `Universal3DHub/Universal3DHub/Services/BoneMappingService.cs`, `Universal3DHub/Universal3DHub.Tests/BoneMappingServiceTests.cs`.
  - *Содержание:* Поднять `schemaVersion` до `"3.1.0"`; добавить контрактные секции `kinematicChains` (`spineChain`, `ikLimbs`, `wingChains`, `tailChains`), `secondaryPhysicsNodes` (`pectorals`, `breathingBones`, `hairBones`, `clothBones`, `jewelryPendulums`) и `poseDrivenJcmRules` в корень, профили `Genesis 1–9`, `targetProfiles` (`InzoiBase`, `Ue5Mannequin`, `UnityHumanoid`) и универсальные авто-паттерны; реализовать двустороннее разрешение имён костей/морфов и осей/масштаба (`Y-Up ↔ Z-Up`, `1 cm ↔ 0.01 m`) между каноническим пространством и любой из 5 станций.
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — `0` ошибок/предупреждений, валидный `bone_mapping.json`, все старые тесты обратимости + новые тесты секций `v3.1.0` зелёные.

- **[ ] Шаг 2 (`T-021`) — Модели солвера и ядро `AnimationSolverService` (калибровка длин, интерполяция, Multi-Limb IK)**
  - *Файлы:* `Universal3DHub/Universal3DHub/Models/AnimationSolverModels.cs` (новый), `Universal3DHub/Universal3DHub/Services/AnimationSolverService.cs` (новый), `Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs` (базовые тесты Шага 2).
  - *Содержание:* Создать декларативные контракты (`BioTransitionRequest`, `ScenePoseHierarchy`, `BakedAnimationTrack`); реализовать потокобезопасное ядро на `System.Numerics`: динамическую калибровку длин костей по мировым координатам после морфинга, `Quaternion.Slerp` / `Squad` + кривые (`linear`, `ease_in_out_cubic`, `ease_in_out_back`), волновую задержку `spineChain` (2–4 кадра на 30 FPS) и аналитический `SolveMultiLimbIK` для `0 / 2 / 4 / 6–8` конечностей с `Pole Vector` и `floor_level`.
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — компиляция без предупреждений, юнит-тесты калибровки костей после морфинга и Multi-Limb IK (2 и 4 конечности) зелёные.

- **[ ] Шаг 3 (`T-022`) — Процедурная анатомия (хвост/нага, крылья), авто-JCM, пружинная физика, сокеты и конвертер станций**
  - *Файлы:* `Universal3DHub/Universal3DHub/Services/AnimationSolverService.cs`, `Universal3DHub/Universal3DHub/Models/AnimationSolverModels.cs`, `Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs`.
  - *Содержание:* Дополнить солвер: `SolveProceduralAnatomy` (бегущая синусоида хвоста/наги/щупалец с защитой от проваливания под `floor_level`; маховая биомеханика крыльев с задержкой перьев), `SolvePoseDrivenMorphs` (`SmoothStep` по `poseDrivenJcmRules` для тела и одежды), `ApplyProceduralPhysics` (`breathing`, полунеявный Эйлер Spring-Damper + `chain_delay` + `min_inward_angle_deg`, маятниковая физика украшений), `SolveRigidSockets` ($M_{local} = M_{parent}^{-1} \cdot M_{prop}$) и `ConvertTrackForStation` под все 5 станций (Эйлер/Кватернионы, оси, масштаб `0.01` для Unity).
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — тесты волны наги, махов крыльев, жёсткого сокета, JCM, физики и конвертации осей для 5 станций зелёные.

- **[ ] Шаг 4 (`T-023`) — Унификация в `LiveBridgeService.cs` + приёмники DAZ (`daz_live_exec.dsa`) и Blender (`blender_live_addon.py`)**
  - *Файлы:* `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`, `Scripts/daz_live_exec.dsa`, `Scripts/blender_live_addon.py`, `Universal3DHub/Universal3DHub.Tests/`.
  - *Содержание:* Добавить в `LiveBridgeService.cs` единые методы `CaptureScenePoseHierarchyAsync` и `ApplyBakedAnimationAsync`; реализовать оба обработчика в `daz_live_exec.dsa` (строго ES5, захват фигуры/одежды/пропсов, словарь кэша `DzNode`/`DzProperty` до цикла, `beginUndo()/acceptUndo()`) и `blender_live_addon.py` (`bpy.app.timers`, `undo_push`, Slotted Actions Blender 4.4–5.x, `shape_keys.key_blocks` тела и одежды).
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — сборка, тесты и `py_compile Scripts/blender_live_addon.py` зелёные; проверка отсутствия ES6-конструкций в `daz_live_exec.dsa`.

- **[ ] Шаг 5 (`T-024`) — Приёмники для 3ds Max (`max_live_listener.py`), UE5 (`ue5_live_bridge.py`) и Unity (`UnityLiveBridge.cs`)**
  - *Файлы:* `Scripts/max_live_listener.py`, `Scripts/ue5_live_bridge.py`, `Scripts/UnityLiveBridge.cs`, `Universal3DHub/Universal3DHub.Tests/`.
  - *Содержание:* Реализовать команды захвата иерархии (`capture_scene_pose_hierarchy`) и пакетного запекания ключей костей/пропсов/морфов (`apply_baked_animation`) в `max_live_listener.py` (`with pymxs.undo` / `with pymxs.animate`, `Morpher`), `ue5_live_bridge.py` (Slate post-tick + `ScopedEditorTransaction`, `LevelSequence`/`AnimSequence`/`MorphTarget`) и `UnityLiveBridge.cs` (`EditorApplication.update`, `Undo`, `AnimationClip.SetCurve`, `Y-Up`/`0.01f`, `SkinnedMeshRenderer` BlendShapes).
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — сборка C# (включая проверку синтаксиса скриптов), `py_compile max_live_listener.py` и `ue5_live_bridge.py`, все тесты зелёные.

- **[ ] Шаг 6 (`T-025`) — Интеграция `solve_bio_transition` в `AiCopilotViewModel.cs`, `ContextLoaderService.cs` и 6 скиллов `Docs/skills/`**
  - *Файлы:* `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs`, `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs`, `Docs/skills/creative_animation_timeline.md`, `Docs/skills/daz_animation_and_mocap.md`, `Docs/skills/daz_cross_gen_clothing.md`, `Docs/skills/creative_proportions_fantasy.md`, `Docs/skills/ue5_rigging_and_materials.md`, `Docs/skills/unity_humanoid_and_urp.md`.
  - *Содержание:* Перехватывать JSON-интент `solve_bio_transition` в `AiCopilotViewModel.cs` на любой из 5 активных станций (выгрузка VRAM при необходимости → `CaptureScenePoseHierarchyAsync` → `AnimationSolverService` → `ApplyBakedAnimationAsync` → сводка в чат по кадрам/костям/сокетам/морфам и времени расчёта); добавить описание `solve_bio_transition` в `ContextLoaderService.cs` (без изменения числа файлов `Docs/`, сохраняя `20` документов / `16` скиллов) и эталонный JSON-контракт во все 6 указанных скиллов.
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — прохождение `ContextLoaderAndCopilotTests` (`20` документов / `16` скиллов) и интеграционного теста перехвата `solve_bio_transition`.

- **[ ] Шаг 7 (`T-026`) — Полный регрессионный набор xUnit-тестов в `Universal3DHub.Tests` и финальная приёмка этапа**
  - *Файлы:* `Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs`, `Universal3DHub/Universal3DHub.Tests/LiveBridgeAnimationContractTests.cs` (при необходимости), `handoff/ROADMAP.md`, `handoff/KNOWN-ISSUES.md`, `handoff/STATE.json`.
  - *Содержание:* Довести покрытие тестами до полного по всем требованиям: калибровка длин костей после морфинга и Multi-Limb IK (0, 2, 4, 8 конечностей), волна хвоста/наги и мах крыльев, жёсткий сокет пропса в руке при вращении кисти, триггер JCM-морфов, пружинная физика одежды и маятник украшений, конвертация координат между всеми 5 движками, проверка контрактов всех 5 мостов.
  - *Проверка на Windows:* Полный прогон `pwsh tools/verify.ps1` с `STATUS: PASS`, `0` ошибок и предупреждений.

---

## 5. Правило завершения каждого шага

После выполнения очередного шага агент обязан:
1. Запустить проверку (`pwsh tools/verify.ps1` на Windows или `py_compile`/JSON/пакет в облаке) и зафиксировать итог в `logs/build.txt` и `handoff/KNOWN-ISSUES.md`.
2. Отметить выполненный шаг `[x]` в `PROMT.md` и `handoff/ROADMAP.md`, а следующий перевести в `[-> В РАБОТЕ]`.
3. Обновить `handoff/STATE.json` (`task`, `turn` строго `"agent"` или `"gemini"`, `comment`), подготовить папку `handoff/tasks/<NEXT_ID>/` (`brief.md`, `files.txt`, `python tools/make_bundle.py <NEXT_ID>`) и остановиться для проверки пользователем.
```



## Контракт ответа (обязателен)

## 5. Формат ответа Gemini

Ровно четыре блока, в таком порядке. Без преамбул и извинений.

````markdown
## ПЛАН
1–5 пунктов: что и зачем.

## ПАТЧ
```diff
--- a/путь/файл.cs
+++ b/путь/файл.cs
@@ ...
```
Новый файл целиком — блоком ```file path=путь/файл.cs

## ПРОВЕРКА
Команды и критерии, по которым видно, что готово.

## РИСКИ
Что может сломаться и куда смотреть глазами.
````

Правила:
- **Один патч — одна задача.** Не «заодно поправил ещё пять файлов».
- **Не выдумывать API.** Ссылаться только на то, что есть в `context.md`.
- **Unified diff обязателен**; при сомнении — полный файл в блоке `file`.
- Если данных не хватает — блок `## ПЛАН` с одним пунктом «нужен файл X» и пустой `## ПАТЧ`.