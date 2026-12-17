# Пакет задачи T-021

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "task": "T-021",
  "turn": "agent",
  "base": "HEAD",
  "round": 1,
  "bounces": 0,
  "updated": "2026-12-17T02:05:00-08:00",
  "comment": "T-020 closed (Windows verify.ps1 220/220 PASS). Implementing T-021 (AnimationSolverModels + AnimationSolverService core & Multi-Limb IK)."
}
```


## Задача

# T-021 (Шаг 2) — Модели солвера (`AnimationSolverModels.cs`) и ядро `AnimationSolverService`

- **Статус:** `[-> В РАБОТЕ]`
- **Этап:** Математический движок анимации, морфинга и физики (`AnimationSolverService`)
- **Оценка:** 1 сеанс

## Цель шага

Создать C#-контракты данных солвера анимации (`AnimationSolverModels.cs`) и потокобезопасное математическое ядро `AnimationSolverService.cs` на базе `System.Numerics` (`Vector3`, `Quaternion`, `Matrix4x4`):
- динамическая калибровка длин костей по реальным мировым координатам после морфинга/масштабирования;
- гладкая интерполяция траекторий (`Quaternion.Slerp`, `Squad` при 3+ ключах и easing-кривые `linear`, `ease_in_out_cubic`, `ease_in_out_back`);
- волновая задержка инерции позвоночника (`spineChain` follow-through);
- аналитический `SolveMultiLimbIK` (Two-Bone Analytical IK по теореме косинусов + Pole Vector) для любого числа опорных конечностей (`0` у змеи/наги, `2` у гуманоида, `4` у четвероногого/кентавра, `6–8` у арахнида) с защитой от проваливания ниже `floor_level`.

## Что нужно сделать

1. **`Universal3DHub/Universal3DHub/Models/AnimationSolverModels.cs` (новый):**
   - `BioTransitionRequest` и вложенные настройки (`SpineFollowThroughSettings`, `IkLimbsSettings`, `ProceduralAnatomySettings`, `TailWaveSettings`, `WingFlapSettings`, `AutoJcmMorphsSettings`, `ProceduralPhysicsSettings`, `RigidSocketSpec` и др.), 100% совместимые с JSON-контрактом `solve_bio_transition` из `PROMT.md` (оба формата `snake_case` и PascalCase десериализации через `[JsonPropertyName]`).
   - `ScenePoseHierarchy` (`ActiveStation`, `SkeletonType`, `Archetype`, `Bones`, `PropNodes`, `MorphTargets`, `ClothingMeshes`), где у каждой кости есть `Name`, `ParentName`, `WorldPositionCm`, `WorldRotation`, `LocalPositionCm`, `LocalRotation`, `Scale`, `RestDirection` / `CalibratedLengthCm`.
   - `BakedAnimationTrack` (`Station`, `Fps`, `StartFrame`, `EndFrame`, `SolveTimeMs`, `Warnings`, `Frames`: список `BakedAnimationFrame` с трансформациями костей, пропсов и значениями морфов, без `NaN`/`Infinity`).
2. **`Universal3DHub/Universal3DHub/Services/AnimationSolverService.cs` (новый):**
   - Конструктор с опциональным `BoneMappingService` + загрузка `BoneMappingDocument`.
   - `SolveTransition(BioTransitionRequest request, ScenePoseHierarchy startHierarchy, ScenePoseHierarchy? targetHierarchy, BoneMappingDocument mappingDoc)`: полный конвейер Шага 2 (нормализация входа -> калибровка длин костей -> сэмплирование ключевых кадров с easing / `Slerp` / `Squad` -> `spineChain` follow-through -> `SolveMultiLimbIK`).
   - Статические и чистые методы для удобного модульного тестирования:
     - `CalibrateBoneLengths(ScenePoseHierarchy hierarchy)`
     - `EvaluateEasing(string? easingName, float t)`
     - `InterpolateRotation(IReadOnlyList<Quaternion> keys, IReadOnlyList<float> normalizedTimes, float t)` (`Slerp` для 2 ключей, кубический `Squad` для 3+ ключей)
     - `ApplySpineFollowThrough(...)`
     - `SolveMultiLimbIK(...)` / `SolveTwoBoneAnalyticalIK(...)`
3. **`Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs` (новый):**
   - Тесты динамической калибровки длин костей после экстремального морфинга (длинные ноги/шея) — проверка сохранения геометрической длины без растяжения/вывиха.
   - Тесты easing-функций (`linear`, `ease_in_out_cubic`, `ease_in_out_back`) и `Slerp`/`Squad`.
   - Тесты `spineChain` follow-through (верхние звенья отстают от `pelvis` на заданную задержку кадров).
   - Тесты `SolveMultiLimbIK` для `0` конечностей (`naga`), `2` конечностей (`humanoid`), `4` конечностей (`quadruped`/`centaur`) и `8` конечностей (`arachnid`) с контролем `floor_level` и `NaN`-free выхода.

## Ограничения

- Выполнять **только Шаг 2 (`T-021`)**: генераторы волн крыльев/хвостов, авто-JCM морфы, пружинная физика, сокеты пропсов и конвертер станций `ConvertTrackForStation` планируются в **Шаге 3 (`T-022`)**, мосты и Copilot — в **Шагах 4–6 (`T-023..T-025`)**.
- Строго использовать `System.Numerics` (`Vector3`, `Quaternion`, `Matrix4x4`), гарантировать отсутствие `NaN`/`Infinity` во всех выходных данных.



## Исходники


### `Universal3DHub/Universal3DHub/Models/AnimationSolverModels.cs` (460 строк)

```csharp
using System.Numerics;
using System.Text.Json.Serialization;

namespace Universal3DHub.Models;

public sealed class SolverVec3
{
    [JsonPropertyName("x")]
    public float X { get; set; }

    [JsonPropertyName("y")]
    public float Y { get; set; }

    [JsonPropertyName("z")]
    public float Z { get; set; }

    public SolverVec3() { }

    public SolverVec3(float x, float y, float z)
    {
        X = Sanitize(x, 0f);
        Y = Sanitize(y, 0f);
        Z = Sanitize(z, 0f);
    }

    public Vector3 ToVector3() => new(Sanitize(X, 0f), Sanitize(Y, 0f), Sanitize(Z, 0f));

    public static SolverVec3 FromVector3(Vector3 v) => new(v.X, v.Y, v.Z);

    public static SolverVec3 Zero => new(0f, 0f, 0f);
    public static SolverVec3 One => new(1f, 1f, 1f);

    internal static float Sanitize(float value, float fallback) =>
        float.IsFinite(value) ? value : fallback;
}

public sealed class SolverQuat
{
    [JsonPropertyName("x")]
    public float X { get; set; }

    [JsonPropertyName("y")]
    public float Y { get; set; }

    [JsonPropertyName("z")]
    public float Z { get; set; }

    [JsonPropertyName("w")]
    public float W { get; set; } = 1f;

    public SolverQuat() { }

    public SolverQuat(float x, float y, float z, float w)
    {
        var q = new Quaternion(
            SolverVec3.Sanitize(x, 0f),
            SolverVec3.Sanitize(y, 0f),
            SolverVec3.Sanitize(z, 0f),
            SolverVec3.Sanitize(w, 1f));
        var lenSq = q.LengthSquared();
        q = lenSq > 1e-8f ? Quaternion.Normalize(q) : Quaternion.Identity;
        X = q.X;
        Y = q.Y;
        Z = q.Z;
        W = q.W;
    }

    public Quaternion ToQuaternion()
    {
        var q = new Quaternion(
            SolverVec3.Sanitize(X, 0f),
            SolverVec3.Sanitize(Y, 0f),
            SolverVec3.Sanitize(Z, 0f),
            SolverVec3.Sanitize(W, 1f));
        return q.LengthSquared() > 1e-8f ? Quaternion.Normalize(q) : Quaternion.Identity;
    }

    public static SolverQuat FromQuaternion(Quaternion q)
    {
        var safe = q.LengthSquared() > 1e-8f ? Quaternion.Normalize(q) : Quaternion.Identity;
        return new SolverQuat(safe.X, safe.Y, safe.Z, safe.W);
    }

    public static SolverQuat Identity => new(0f, 0f, 0f, 1f);
}

public sealed class BioTransitionRequest
{
    [JsonPropertyName("action")]
    public string Action { get; set; } = "solve_bio_transition";

    [JsonPropertyName("archetype")]
    public string Archetype { get; set; } = "humanoid";

    [JsonPropertyName("fps")]
    public int Fps { get; set; } = 30;

    [JsonPropertyName("start_frame")]
    public int StartFrame { get; set; }

    [JsonPropertyName("end_frame")]
    public int EndFrame { get; set; } = 60;

    [JsonPropertyName("easing")]
    public string Easing { get; set; } = "ease_in_out_cubic";

    [JsonPropertyName("calibrate_morphed_bone_lengths")]
    public bool CalibrateMorphedBoneLengths { get; set; } = true;

    [JsonPropertyName("spine_follow_through")]
    public SpineFollowThroughSettings SpineFollowThrough { get; set; } = new();

    [JsonPropertyName("ik_limbs")]
    public IkLimbsSettings IkLimbs { get; set; } = new();

    [JsonPropertyName("procedural_anatomy")]
    public ProceduralAnatomySettings ProceduralAnatomy { get; set; } = new();

    [JsonPropertyName("auto_jcm_morphs")]
    public AutoJcmMorphsSettings AutoJcmMorphs { get; set; } = new();

    [JsonPropertyName("procedural_physics")]
    public ProceduralPhysicsSettings ProceduralPhysics { get; set; } = new();

    [JsonPropertyName("rigid_sockets")]
    public List<RigidSocketSpec> RigidSockets { get; set; } = [];
}

public sealed class SpineFollowThroughSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("delay_frames_per_joint")]
    public double DelayFramesPerJoint { get; set; } = 2.5;
}

public sealed class IkLimbsSettings
{
    [JsonPropertyName("floor_level")]
    public double FloorLevel { get; set; }

    [JsonPropertyName("locked_effectors")]
    public List<string> LockedEffectors { get; set; } = [];

    [JsonPropertyName("custom_limbs")]
    public Dictionary<string, IkLimbChainSpec> CustomLimbs { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("effector_targets")]
    public Dictionary<string, SolverVec3> EffectorTargets { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class ProceduralAnatomySettings
{
    [JsonPropertyName("tail_wave")]
    public TailWaveSettings TailWave { get; set; } = new();

    [JsonPropertyName("wing_flap")]
    public WingFlapSettings WingFlap { get; set; } = new();
}

public sealed class TailWaveSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [JsonPropertyName("frequency_hz")]
    public double FrequencyHz { get; set; } = 1.2;

    [JsonPropertyName("amplitude_deg")]
    public double AmplitudeDeg { get; set; } = 15.0;

    [JsonPropertyName("keep_above_floor")]
    public bool KeepAboveFloor { get; set; } = true;
}

public sealed class WingFlapSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [JsonPropertyName("frequency_hz")]
    public double FrequencyHz { get; set; } = 1.5;

    [JsonPropertyName("amplitude_deg")]
    public double AmplitudeDeg { get; set; } = 35.0;

    [JsonPropertyName("feather_phase_delay")]
    public double FeatherPhaseDelay { get; set; } = 0.12;
}

public sealed class AutoJcmMorphsSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("include_clothing_meshes")]
    public bool IncludeClothingMeshes { get; set; } = true;

    [JsonPropertyName("strength_multiplier")]
    public double StrengthMultiplier { get; set; } = 1.0;
}

public sealed class ProceduralPhysicsSettings
{
    [JsonPropertyName("breathing")]
    public BreathingPhysicsSettings Breathing { get; set; } = new();

    [JsonPropertyName("pectorals")]
    public SpringDamperSettings Pectorals { get; set; } = new() { Enabled = true, Stiffness = 140.0, Damping = 9.0 };

    [JsonPropertyName("hair")]
    public ChainSpringDamperSettings Hair { get; set; } = new() { Enabled = true, Stiffness = 95.0, Damping = 6.5, ChainDelay = 0.08 };

    [JsonPropertyName("clothing")]
    public ClothingPhysicsSettings Clothing { get; set; } = new() { Enabled = true, Stiffness = 110.0, Damping = 7.5, ChainDelay = 0.1, MinInwardAngleDeg = -5.0 };

    [JsonPropertyName("jewelry_pendulums")]
    public PendulumPhysicsSettings JewelryPendulums { get; set; } = new();
}

public sealed class BreathingPhysicsSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("rate_hz")]
    public double RateHz { get; set; } = 0.25;

    [JsonPropertyName("amplitude")]
    public double Amplitude { get; set; } = 0.8;
}

public class SpringDamperSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [JsonPropertyName("stiffness")]
    public double Stiffness { get; set; } = 110.0;

    [JsonPropertyName("damping")]
    public double Damping { get; set; } = 7.5;
}

public class ChainSpringDamperSettings : SpringDamperSettings
{
    [JsonPropertyName("chain_delay")]
    public double ChainDelay { get; set; } = 0.08;
}

public sealed class ClothingPhysicsSettings : ChainSpringDamperSettings
{
    [JsonPropertyName("min_inward_angle_deg")]
    public double MinInwardAngleDeg { get; set; } = -5.0;
}

public sealed class PendulumPhysicsSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("gravity")]
    public double Gravity { get; set; } = 9.81;

    [JsonPropertyName("damping")]
    public double Damping { get; set; } = 0.92;
}

public sealed class RigidSocketSpec
{
    [JsonPropertyName("prop_node")]
    public string PropNode { get; set; } = string.Empty;

    [JsonPropertyName("attach_bone")]
    public string AttachBone { get; set; } = string.Empty;

    [JsonPropertyName("maintain_initial_offset")]
    public bool MaintainInitialOffset { get; set; } = true;
}

public sealed class ScenePoseHierarchy
{
    [JsonPropertyName("active_station")]
    public NodeType ActiveStation { get; set; } = NodeType.Blender;

    [JsonPropertyName("skeleton_type")]
    public SkeletonType SkeletonType { get; set; } = SkeletonType.Genesis8Female;

    [JsonPropertyName("archetype")]
    public string Archetype { get; set; } = "humanoid";

    [JsonPropertyName("armature_name")]
    public string ArmatureName { get; set; } = string.Empty;

    [JsonPropertyName("bones")]
    public List<SceneBoneNode> Bones { get; set; } = [];

    [JsonPropertyName("keyframe_poses")]
    public List<SceneKeyframePose> KeyframePoses { get; set; } = [];

    [JsonPropertyName("prop_nodes")]
    public List<ScenePropNode> PropNodes { get; set; } = [];

    [JsonPropertyName("morph_targets")]
    public List<SceneMorphTarget> MorphTargets { get; set; } = [];
}

public sealed class SceneBoneNode
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("parent_name")]
    public string? ParentName { get; set; }

    [JsonPropertyName("world_position")]
    public SolverVec3 WorldPosition { get; set; } = SolverVec3.Zero;

    [JsonPropertyName("world_rotation")]
    public SolverQuat WorldRotation { get; set; } = SolverQuat.Identity;

    [JsonPropertyName("local_position")]
    public SolverVec3 LocalPosition { get; set; } = SolverVec3.Zero;

    [JsonPropertyName("local_rotation")]
    public SolverQuat LocalRotation { get; set; } = SolverQuat.Identity;

    [JsonPropertyName("scale")]
    public SolverVec3 Scale { get; set; } = SolverVec3.One;

    [JsonPropertyName("calibrated_length_cm")]
    public float CalibratedLengthCm { get; set; }
}

public sealed class SceneKeyframePose
{
    [JsonPropertyName("frame")]
    public int Frame { get; set; }

    [JsonPropertyName("bones")]
    public Dictionary<string, SceneBoneTransform> Bones { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class SceneBoneTransform
{
    [JsonPropertyName("local_position")]
    public SolverVec3? LocalPosition { get; set; }

    [JsonPropertyName("local_rotation")]
    public SolverQuat LocalRotation { get; set; } = SolverQuat.Identity;

    [JsonPropertyName("world_position")]
    public SolverVec3? WorldPosition { get; set; }

    [JsonPropertyName("world_rotation")]
    public SolverQuat? WorldRotation { get; set; }
}

public sealed class ScenePropNode
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("parent_name")]
    public string? ParentName { get; set; }

    [JsonPropertyName("world_position")]
    public SolverVec3 WorldPosition { get; set; } = SolverVec3.Zero;

    [JsonPropertyName("world_rotation")]
    public SolverQuat WorldRotation { get; set; } = SolverQuat.Identity;

    [JsonPropertyName("scale")]
    public SolverVec3 Scale { get; set; } = SolverVec3.One;
}

public sealed class SceneMorphTarget
{
    [JsonPropertyName("mesh_name")]
    public string MeshName { get; set; } = string.Empty;

    [JsonPropertyName("morph_name")]
    public string MorphName { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public float Value { get; set; }

    [JsonPropertyName("is_clothing_mesh")]
    public bool IsClothingMesh { get; set; }
}

public sealed class BakedAnimationTrack
{
    [JsonPropertyName("station")]
    public NodeType Station { get; set; } = NodeType.Blender;

    [JsonPropertyName("skeleton_type")]
    public SkeletonType SkeletonType { get; set; } = SkeletonType.Genesis8Female;

    [JsonPropertyName("fps")]
    public int Fps { get; set; } = 30;

    [JsonPropertyName("start_frame")]
    public int StartFrame { get; set; }

    [JsonPropertyName("end_frame")]
    public int EndFrame { get; set; } = 60;

    [JsonPropertyName("unit_scale_from_cm")]
    public double UnitScaleFromCm { get; set; } = 1.0;

    [JsonPropertyName("rotation_format")]
    public string RotationFormat { get; set; } = "Quaternion";

    [JsonPropertyName("solve_time_ms")]
    public double SolveTimeMs { get; set; }

    [JsonPropertyName("calibrated_bone_lengths_cm")]
    public Dictionary<string, float> CalibratedBoneLengthsCm { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("warnings")]
    public List<string> Warnings { get; set; } = [];

    [JsonPropertyName("frames")]
    public List<BakedAnimationFrame> Frames { get; set; } = [];
}

public sealed class BakedAnimationFrame
{
    [JsonPropertyName("frame")]
    public int Frame { get; set; }

    [JsonPropertyName("bones")]
    public Dictionary<string, BakedBoneTransform> Bones { get; set; } = new(StringComparer.Ordinal);

    [JsonPropertyName("props")]
    public Dictionary<string, BakedBoneTransform> Props { get; set; } = new(StringComparer.Ordinal);

    [JsonPropertyName("morphs")]
    public Dictionary<string, float> Morphs { get; set; } = new(StringComparer.Ordinal);
}

public sealed class BakedBoneTransform
{
    [JsonPropertyName("local_position")]
    public SolverVec3 LocalPosition { get; set; } = SolverVec3.Zero;

    [JsonPropertyName("local_rotation")]
    public SolverQuat LocalRotation { get; set; } = SolverQuat.Identity;

    [JsonPropertyName("rotation_euler_deg")]
    public SolverVec3 RotationEulerDeg { get; set; } = SolverVec3.Zero;

    [JsonPropertyName("world_position")]
    public SolverVec3 WorldPosition { get; set; } = SolverVec3.Zero;

    [JsonPropertyName("world_rotation")]
    public SolverQuat WorldRotation { get; set; } = SolverQuat.Identity;
}
```

### `Universal3DHub/Universal3DHub/Services/AnimationSolverService.cs` (1156 строк)

```csharp
using System.Diagnostics;
using System.Numerics;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

/// <summary>
/// Thread-safe, pure-C# System.Numerics mathematical animation, bone-calibration,
/// spline-interpolation, and multi-limb analytical IK solver covering DAZ, Blender, 3ds Max, UE5, and Unity.
/// </summary>
public sealed class AnimationSolverService
{
    private readonly BoneMappingService _mappingService;

    public AnimationSolverService() : this(new BoneMappingService())
    {
    }

    public AnimationSolverService(BoneMappingService mappingService)
    {
        _mappingService = mappingService ?? throw new ArgumentNullException(nameof(mappingService));
    }

    public BakedAnimationTrack SolveTransition(
        BioTransitionRequest request,
        ScenePoseHierarchy startHierarchy,
        ScenePoseHierarchy? targetHierarchy,
        BoneMappingDocument mappingDoc)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(startHierarchy);
        ArgumentNullException.ThrowIfNull(mappingDoc);

        var sw = Stopwatch.StartNew();

        var fps = Math.Clamp(request.Fps <= 0 ? 30 : request.Fps, 1, 240);
        var startFrame = request.StartFrame;
        var endFrame = request.EndFrame < startFrame ? startFrame : request.EndFrame;
        var totalSpanFrames = Math.Max(1, endFrame - startFrame);

        var warnings = new List<string>();
        var station = startHierarchy.ActiveStation;
        var skeleton = startHierarchy.SkeletonType;

        // 1. Normalize start hierarchy & keyframe poses into canonical Z-Up cm solver space
        var canonicalNodes = NormalizeBonesToCanonical(startHierarchy.Bones, station);
        var orderedNames = BuildTopologicalOrder(canonicalNodes);

        var restParentMap = canonicalNodes.ToDictionary(k => k.Key, kv => kv.Value.ParentName, StringComparer.OrdinalIgnoreCase);
        var calibratedLengths = request.CalibrateMorphedBoneLengths
            ? CalibrateBoneLengths(canonicalNodes)
            : ExtractPreCalibratedLengths(canonicalNodes);

        var restLocalOffsets = ComputeRestLocalOffsetsCm(canonicalNodes, orderedNames);

        // 2. Build rotation/position timelines per bone (from KeyframePoses + optional targetHierarchy)
        var timelines = BuildBoneTimelines(
            canonicalNodes,
            startHierarchy,
            targetHierarchy,
            startFrame,
            endFrame,
            station);

        // 3. Resolve kinematic chains & IK limb definitions in scene bone names
        var canonicalSpineChain = ResolveSceneSpineChain(
            mappingDoc,
            skeleton,
            canonicalNodes.Keys,
            orderedNames);

        var activeIkLimbs = ResolveSceneIkLimbs(
            request,
            startHierarchy,
            mappingDoc,
            skeleton,
            canonicalNodes);

        var floorLevelCm = (float)request.IkLimbs.FloorLevel;
        var lockedEffectorTargets = ResolveLockedEffectorTargets(
            request,
            activeIkLimbs,
            canonicalNodes,
            station,
            floorLevelCm);

        // 4. Sample frames cleanly without mutating shared instance state
        var track = new BakedAnimationTrack
        {
            Station = station,
            SkeletonType = skeleton,
            Fps = fps,
            StartFrame = startFrame,
            EndFrame = endFrame,
            UnitScaleFromCm = BoneMappingService.GetStationSpace(station).ScaleFromCm,
            RotationFormat = station is NodeType.Unity or NodeType.Blender ? "Quaternion" : "EulerXYZ",
            CalibratedBoneLengthsCm = new Dictionary<string, float>(calibratedLengths, StringComparer.OrdinalIgnoreCase)
        };

        var spineIndexByBone = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < canonicalSpineChain.Count; i++)
        {
            spineIndexByBone[canonicalSpineChain[i]] = i;
        }

        for (var frame = startFrame; frame <= endFrame; frame++)
        {
            var rawT = startFrame == endFrame ? 1f : (float)(frame - startFrame) / totalSpanFrames;

            var frameLocalPos = new Dictionary<string, Vector3>(canonicalNodes.Count, StringComparer.OrdinalIgnoreCase);
            var frameLocalRot = new Dictionary<string, Quaternion>(canonicalNodes.Count, StringComparer.OrdinalIgnoreCase);

            foreach (var boneName in orderedNames)
            {
                var boneRest = canonicalNodes[boneName];
                var effectiveT = rawT;

                if (request.SpineFollowThrough.Enabled
                    && spineIndexByBone.TryGetValue(boneName, out var spineIndex)
                    && spineIndex > 0)
                {
                    effectiveT = ComputeSpineDelayedNormalizedTime(
                        frame,
                        startFrame,
                        endFrame,
                        spineIndex,
                        (float)request.SpineFollowThrough.DelayFramesPerJoint);
                }

                var easedT = EvaluateEasing(request.Easing, effectiveT);

                if (timelines.TryGetValue(boneName, out var timeline))
                {
                    frameLocalRot[boneName] = InterpolateRotation(timeline.Rotations, timeline.NormalizedTimes, easedT);
                    frameLocalPos[boneName] = InterpolatePosition(timeline.LocalPositions, timeline.NormalizedTimes, easedT);
                }
                else
                {
                    frameLocalRot[boneName] = boneRest.LocalRotation;
                    frameLocalPos[boneName] = boneRest.LocalPositionCm;
                }
            }

            // Reconstruct World Transforms cleanly top-down
            RecomputeWorldTransforms(
                orderedNames,
                restParentMap,
                restLocalOffsets,
                frameLocalPos,
                frameLocalRot,
                out var frameWorldPos,
                out var frameWorldRot);

            // Solve Multi-Limb Analytical IK (0, 2, 4, 6-8 limbs)
            if (activeIkLimbs.Count > 0)
            {
                SolveMultiLimbIKInPlace(
                    activeIkLimbs,
                    lockedEffectorTargets,
                    calibratedLengths,
                    restParentMap,
                    orderedNames,
                    restLocalOffsets,
                    frameLocalPos,
                    frameLocalRot,
                    frameWorldPos,
                    frameWorldRot,
                    floorLevelCm);
            }

            var bakedFrame = new BakedAnimationFrame { Frame = frame };
            foreach (var boneName in orderedNames)
            {
                var canonLocalPos = frameLocalPos[boneName];
                var canonLocalRot = SafeNormalize(frameLocalRot[boneName]);
                var canonWorldPos = frameWorldPos[boneName];
                var canonWorldRot = SafeNormalize(frameWorldRot[boneName]);

                var outLocalPos = BoneMappingService.ConvertPositionCanonicalToStation(canonLocalPos, station);
                var outLocalRot = BoneMappingService.ConvertRotationCanonicalToStation(canonLocalRot, station);
                var outWorldPos = BoneMappingService.ConvertPositionCanonicalToStation(canonWorldPos, station);
                var outWorldRot = BoneMappingService.ConvertRotationCanonicalToStation(canonWorldRot, station);

                bakedFrame.Bones[boneName] = new BakedBoneTransform
                {
                    LocalPosition = SolverVec3.FromVector3(outLocalPos),
                    LocalRotation = SolverQuat.FromQuaternion(outLocalRot),
                    RotationEulerDeg = SolverVec3.FromVector3(QuaternionToEulerDeg(outLocalRot)),
                    WorldPosition = SolverVec3.FromVector3(outWorldPos),
                    WorldRotation = SolverQuat.FromQuaternion(outWorldRot)
                };
            }

            track.Frames.Add(bakedFrame);
        }

        sw.Stop();
        track.SolveTimeMs = Math.Round(sw.Elapsed.TotalMilliseconds, 3);
        track.Warnings = warnings;
        return track;
    }

    public static Dictionary<string, float> CalibrateBoneLengths(ScenePoseHierarchy hierarchy)
    {
        ArgumentNullException.ThrowIfNull(hierarchy);
        var nodes = NormalizeBonesToCanonical(hierarchy.Bones, hierarchy.ActiveStation);
        return CalibrateBoneLengths(nodes);
    }

    private static Dictionary<string, float> CalibrateBoneLengths(IReadOnlyDictionary<string, CanonicalBoneState> nodes)
    {
        var lengths = new Dictionary<string, float>(nodes.Count, StringComparer.OrdinalIgnoreCase);
        var childrenByParent = new Dictionary<string, List<CanonicalBoneState>>(StringComparer.OrdinalIgnoreCase);

        foreach (var node in nodes.Values)
        {
            if (!string.IsNullOrWhiteSpace(node.ParentName) && nodes.ContainsKey(node.ParentName))
            {
                if (!childrenByParent.TryGetValue(node.ParentName, out var list))
                {
                    list = [];
                    childrenByParent[node.ParentName] = list;
                }
                list.Add(node);
            }
        }

        foreach (var node in nodes.Values)
        {
            if (childrenByParent.TryGetValue(node.Name, out var children) && children.Count > 0)
            {
                // Average or primary child bone distance in world canonical cm coordinates
                var primaryChild = children[0];
                var dist = Vector3.Distance(node.WorldPositionCm, primaryChild.WorldPositionCm);
                lengths[node.Name] = dist > 1e-4f
                    ? dist
                    : (node.PreCalibratedLengthCm > 1e-4f ? node.PreCalibratedLengthCm : 10f);
            }
            else if (node.PreCalibratedLengthCm > 1e-4f)
            {
                lengths[node.Name] = node.PreCalibratedLengthCm;
            }
            else if (!string.IsNullOrWhiteSpace(node.ParentName) && nodes.TryGetValue(node.ParentName, out var parent))
            {
                var leafFallback = Vector3.Distance(parent.WorldPositionCm, node.WorldPositionCm) * 0.5f;
                lengths[node.Name] = leafFallback > 1e-4f ? leafFallback : 5f;
            }
            else
            {
                lengths[node.Name] = 10f;
            }
        }

        return lengths;
    }

    public static float EvaluateEasing(string? easingName, float t)
    {
        var x = Math.Clamp(float.IsFinite(t) ? t : 0f, 0f, 1f);
        if (x <= 0f) return 0f;
        if (x >= 1f) return 1f;

        var key = (easingName ?? "ease_in_out_cubic").Trim().ToLowerInvariant();
        return key switch
        {
            "linear" => x,
            "ease_in_cubic" => x * x * x,
            "ease_out_cubic" => 1f - MathF.Pow(1f - x, 3f),
            "ease_in_out_back" => EvaluateEaseInOutBack(x),
            _ => x < 0.5f ? 4f * x * x * x : 1f - MathF.Pow(-2f * x + 2f, 3f) * 0.5f
        };
    }

    private static float EvaluateEaseInOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c2 = c1 * 1.525f;

        return x < 0.5f
            ? (MathF.Pow(2f * x, 2f) * ((c2 + 1f) * 2f * x - c2)) * 0.5f
            : (MathF.Pow(2f * x - 2f, 2f) * ((c2 + 1f) * (x * 2f - 2f) + c2) + 2f) * 0.5f;
    }

    public static float ComputeSpineDelayedNormalizedTime(
        int currentFrame,
        int startFrame,
        int endFrame,
        int spineJointIndex,
        float delayFramesPerJoint)
    {
        var span = endFrame - startFrame;
        if (span <= 0 || spineJointIndex <= 0 || delayFramesPerJoint <= 0f)
        {
            return span <= 0 ? 1f : Math.Clamp((float)(currentFrame - startFrame) / span, 0f, 1f);
        }

        // Cap total lag to 75% of clip length so upper chest & head still finish landing at endFrame
        var rawLag = spineJointIndex * delayFramesPerJoint;
        var lag = MathF.Min(rawLag, span * 0.75f);
        var activeWindow = MathF.Max(1f, span - lag);
        var elapsedAfterLag = (currentFrame - startFrame) - lag;

        return Math.Clamp(elapsedAfterLag / activeWindow, 0f, 1f);
    }

    public static Quaternion InterpolateRotation(
        IReadOnlyList<Quaternion> keys,
        IReadOnlyList<float> normalizedTimes,
        float t)
    {
        if (keys.Count == 0)
        {
            return Quaternion.Identity;
        }
        if (keys.Count == 1)
        {
            return SafeNormalize(keys[0]);
        }

        var clampedT = Math.Clamp(float.IsFinite(t) ? t : 0f, 0f, 1f);
        var n = keys.Count;

        // Locate segment [i, i+1]
        var seg = 0;
        for (var k = 0; k < n - 1; k++)
        {
            var tNext = k + 1 < normalizedTimes.Count ? normalizedTimes[k + 1] : (float)(k + 1) / (n - 1);
            if (clampedT <= tNext || k == n - 2)
            {
                seg = k;
                break;
            }
        }

        var t0 = seg < normalizedTimes.Count ? normalizedTimes[seg] : (float)seg / (n - 1);
        var t1 = seg + 1 < normalizedTimes.Count ? normalizedTimes[seg + 1] : (float)(seg + 1) / (n - 1);
        var segLen = t1 - t0;
        var localT = segLen > 1e-6f ? Math.Clamp((clampedT - t0) / segLen, 0f, 1f) : 0f;

        var q0 = SafeNormalize(keys[seg]);
        var q1 = EnsureSameHemisphere(q0, SafeNormalize(keys[seg + 1]));

        if (n == 2)
        {
            return SafeNormalize(Quaternion.Slerp(q0, q1, localT));
        }

        // 3+ keyframes: Shoemake Cubic Quaternion Spline (Squad)
        var qPrev = seg > 0 ? EnsureSameHemisphere(q0, SafeNormalize(keys[seg - 1])) : q0;
        var qNext = seg + 2 < n ? EnsureSameHemisphere(q1, SafeNormalize(keys[seg + 2])) : q1;

        var s0 = ComputeSquadTangent(qPrev, q0, q1);
        var s1 = ComputeSquadTangent(q0, q1, qNext);

        var a = SafeNormalize(Quaternion.Slerp(q0, q1, localT));
        var b = SafeNormalize(Quaternion.Slerp(s0, EnsureSameHemisphere(s0, s1), localT));
        return SafeNormalize(Quaternion.Slerp(a, EnsureSameHemisphere(a, b), 2f * localT * (1f - localT)));
    }

    public static Vector3 InterpolatePosition(
        IReadOnlyList<Vector3> keys,
        IReadOnlyList<float> normalizedTimes,
        float t)
    {
        if (keys.Count == 0) return Vector3.Zero;
        if (keys.Count == 1) return keys[0];

        var clampedT = Math.Clamp(float.IsFinite(t) ? t : 0f, 0f, 1f);
        var n = keys.Count;
        var seg = 0;
        for (var k = 0; k < n - 1; k++)
        {
            var tNext = k + 1 < normalizedTimes.Count ? normalizedTimes[k + 1] : (float)(k + 1) / (n - 1);
            if (clampedT <= tNext || k == n - 2)
            {
                seg = k;
                break;
            }
        }

        var t0 = seg < normalizedTimes.Count ? normalizedTimes[seg] : (float)seg / (n - 1);
        var t1 = seg + 1 < normalizedTimes.Count ? normalizedTimes[seg + 1] : (float)(seg + 1) / (n - 1);
        var segLen = t1 - t0;
        var localT = segLen > 1e-6f ? Math.Clamp((clampedT - t0) / segLen, 0f, 1f) : 0f;

        if (n == 2)
        {
            return Vector3.Lerp(keys[seg], keys[seg + 1], localT);
        }

        // Catmull-Rom smooth position curve for 3+ keyframes
        var pPrev = seg > 0 ? keys[seg - 1] : keys[seg];
        var p0 = keys[seg];
        var p1 = keys[seg + 1];
        var pNext = seg + 2 < n ? keys[seg + 2] : keys[seg + 1];

        var t2 = localT * localT;
        var t3 = t2 * localT;

        return 0.5f * (
            (2f * p0) +
            (-pPrev + p1) * localT +
            (2f * pPrev - 5f * p0 + 4f * p1 - pNext) * t2 +
            (-pPrev + 3f * p0 - 3f * p1 + pNext) * t3);
    }

    /// <summary>
    /// Analytical Law-of-Cosines Two-Bone IK solver with Pole Vector orientation and stretch clamping.
    /// Zero allocation, finite-safe across all degenerate distances.
    /// </summary>
    public static TwoBoneIkResult SolveTwoBoneAnalyticalIK(
        Vector3 rootWorldPos,
        Vector3 currentMidWorldPos,
        Vector3 currentEffectorWorldPos,
        Vector3 targetEffectorWorldPos,
        float upperLengthCm,
        float lowerLengthCm,
        Vector3 poleHintDirection)
    {
        var l1 = MathF.Max(0.01f, float.IsFinite(upperLengthCm) ? upperLengthCm : Vector3.Distance(rootWorldPos, currentMidWorldPos));
        var l2 = MathF.Max(0.01f, float.IsFinite(lowerLengthCm) ? lowerLengthCm : Vector3.Distance(currentMidWorldPos, currentEffectorWorldPos));

        var toTarget = targetEffectorWorldPos - rootWorldPos;
        var rawDist = toTarget.Length();
        var dir = rawDist > 1e-5f ? toTarget / rawDist : new Vector3(0f, 0f, -1f);

        var minReach = MathF.Abs(l1 - l2) + 0.01f;
        var maxReach = (l1 + l2) - 0.01f;
        var clampedDist = maxReach > minReach ? Math.Clamp(rawDist, minReach, maxReach) : l1;

        var cosAngle = Math.Clamp((l1 * l1 + clampedDist * clampedDist - l2 * l2) / (2f * l1 * clampedDist), -1f, 1f);
        var angle = MathF.Acos(cosAngle);

        var pole = poleHintDirection.LengthSquared() > 1e-6f
            ? Vector3.Normalize(poleHintDirection)
            : new Vector3(0f, -1f, 0f);

        // Project pole orthogonal to limb axis
        var bendDir = pole - dir * Vector3.Dot(pole, dir);
        if (bendDir.LengthSquared() < 1e-6f)
        {
            var fallback = MathF.Abs(dir.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX;
            bendDir = Vector3.Cross(dir, fallback);
        }
        bendDir = Vector3.Normalize(bendDir);

        var solvedMidWorld = rootWorldPos + l1 * (MathF.Cos(angle) * dir + MathF.Sin(angle) * bendDir);
        var solvedEffectorWorld = rootWorldPos + clampedDist * dir;

        var origUpperDir = NormalizeOrDefault(currentMidWorldPos - rootWorldPos, -Vector3.UnitZ);
        var newUpperDir = NormalizeOrDefault(solvedMidWorld - rootWorldPos, origUpperDir);
        var upperDeltaWorld = RotationBetweenVectors(origUpperDir, newUpperDir);

        var origLowerDir = NormalizeOrDefault(currentEffectorWorldPos - currentMidWorldPos, -Vector3.UnitZ);
        var rotatedLowerDir = NormalizeOrDefault(Vector3.Transform(origLowerDir, upperDeltaWorld), origLowerDir);
        var newLowerDir = NormalizeOrDefault(solvedEffectorWorld - solvedMidWorld, rotatedLowerDir);
        var lowerDeltaWorld = RotationBetweenVectors(rotatedLowerDir, newLowerDir);

        return new TwoBoneIkResult(
            solvedMidWorld,
            solvedEffectorWorld,
            SafeNormalize(upperDeltaWorld),
            SafeNormalize(lowerDeltaWorld),
            l1,
            l2);
    }

    public static IReadOnlyDictionary<string, TwoBoneIkResult> SolveMultiLimbIK(
        IReadOnlyDictionary<string, IkLimbChainSpec> limbChains,
        IReadOnlyDictionary<string, Vector3> effectorTargetsWorldCm,
        ScenePoseHierarchy hierarchy,
        IReadOnlyDictionary<string, float> calibratedLengthsCm,
        float floorLevelCm = 0f)
    {
        ArgumentNullException.ThrowIfNull(limbChains);
        ArgumentNullException.ThrowIfNull(effectorTargetsWorldCm);
        ArgumentNullException.ThrowIfNull(hierarchy);
        ArgumentNullException.ThrowIfNull(calibratedLengthsCm);

        var results = new Dictionary<string, TwoBoneIkResult>(StringComparer.OrdinalIgnoreCase);
        if (limbChains.Count == 0)
        {
            return results;
        }

        var canonicalNodes = NormalizeBonesToCanonical(hierarchy.Bones, hierarchy.ActiveStation);
        foreach (var (limbName, spec) in limbChains)
        {
            if (!canonicalNodes.TryGetValue(spec.Root, out var rootNode)
                || !canonicalNodes.TryGetValue(spec.Mid, out var midNode)
                || !canonicalNodes.TryGetValue(spec.Effector, out var effNode))
            {
                continue;
            }

            var targetPos = effectorTargetsWorldCm.TryGetValue(limbName, out var explicitTarget)
                ? explicitTarget
                : effNode.WorldPositionCm;

            if (targetPos.Z < floorLevelCm)
            {
                targetPos.Z = floorLevelCm;
            }

            var l1 = calibratedLengthsCm.TryGetValue(spec.Root, out var cal1)
                ? cal1
                : Vector3.Distance(rootNode.WorldPositionCm, midNode.WorldPositionCm);
            var l2 = calibratedLengthsCm.TryGetValue(spec.Mid, out var cal2)
                ? cal2
                : Vector3.Distance(midNode.WorldPositionCm, effNode.WorldPositionCm);

            var poleDir = ParsePoleHintVector(spec.PoleAxisHint);
            results[limbName] = SolveTwoBoneAnalyticalIK(
                rootNode.WorldPositionCm,
                midNode.WorldPositionCm,
                effNode.WorldPositionCm,
                targetPos,
                l1,
                l2,
                poleDir);
        }

        return results;
    }

    private void SolveMultiLimbIKInPlace(
        IReadOnlyDictionary<string, IkLimbChainSpec> activeLimbs,
        IReadOnlyDictionary<string, Vector3> lockedTargets,
        IReadOnlyDictionary<string, float> calibratedLengths,
        IReadOnlyDictionary<string, string?> parentMap,
        IReadOnlyList<string> orderedNames,
        IReadOnlyDictionary<string, Vector3> restLocalOffsets,
        Dictionary<string, Vector3> frameLocalPos,
        Dictionary<string, Quaternion> frameLocalRot,
        Dictionary<string, Vector3> frameWorldPos,
        Dictionary<string, Quaternion> frameWorldRot,
        float floorLevelCm)
    {
        var anyModified = false;

        foreach (var (limbKey, limbSpec) in activeLimbs)
        {
            if (!frameWorldPos.ContainsKey(limbSpec.Root)
                || !frameWorldPos.ContainsKey(limbSpec.Mid)
                || !frameWorldPos.ContainsKey(limbSpec.Effector))
            {
                continue;
            }

            var rootPos = frameWorldPos[limbSpec.Root];
            var midPos = frameWorldPos[limbSpec.Mid];
            var effPos = frameWorldPos[limbSpec.Effector];

            var hasLockedTarget = lockedTargets.TryGetValue(limbKey, out var targetPos);
            if (!hasLockedTarget)
            {
                if (effPos.Z >= floorLevelCm)
                {
                    continue;
                }
                targetPos = new Vector3(effPos.X, effPos.Y, floorLevelCm);
            }
            else if (targetPos.Z < floorLevelCm)
            {
                targetPos.Z = floorLevelCm;
            }

            var l1 = calibratedLengths.TryGetValue(limbSpec.Root, out var c1) ? c1 : Vector3.Distance(rootPos, midPos);
            var l2 = calibratedLengths.TryGetValue(limbSpec.Mid, out var c2) ? c2 : Vector3.Distance(midPos, effPos);

            var rootParentWorldRot = GetParentWorldRotation(limbSpec.Root, parentMap, frameWorldRot);
            var poleLocalDir = ParsePoleHintVector(limbSpec.PoleAxisHint);
            var poleWorldDir = NormalizeOrDefault(Vector3.Transform(poleLocalDir, frameWorldRot[limbSpec.Root]), poleLocalDir);

            var ik = SolveTwoBoneAnalyticalIK(rootPos, midPos, effPos, targetPos, l1, l2, poleWorldDir);

            // Apply world deltas back into local parent-relative bone rotations cleanly
            var newRootWorldRot = SafeNormalize(ik.UpperWorldRotationDelta * frameWorldRot[limbSpec.Root]);
            frameLocalRot[limbSpec.Root] = SafeNormalize(Quaternion.Inverse(rootParentWorldRot) * newRootWorldRot);

            var midOldWorldRotAfterUpper = SafeNormalize(ik.UpperWorldRotationDelta * frameWorldRot[limbSpec.Mid]);
            var newMidWorldRot = SafeNormalize(ik.LowerWorldRotationDelta * midOldWorldRotAfterUpper);
            frameLocalRot[limbSpec.Mid] = SafeNormalize(Quaternion.Inverse(newRootWorldRot) * newMidWorldRot);

            anyModified = true;
        }

        if (anyModified)
        {
            RecomputeWorldTransforms(
                orderedNames,
                parentMap,
                restLocalOffsets,
                frameLocalPos,
                frameLocalRot,
                out var updatedPos,
                out var updatedRot);

            foreach (var name in orderedNames)
            {
                frameWorldPos[name] = updatedPos[name];
                frameWorldRot[name] = updatedRot[name];
            }
        }
    }

    private static Quaternion GetParentWorldRotation(
        string boneName,
        IReadOnlyDictionary<string, string?> parentMap,
        IReadOnlyDictionary<string, Quaternion> frameWorldRot)
    {
        if (parentMap.TryGetValue(boneName, out var parentName)
            && !string.IsNullOrWhiteSpace(parentName)
            && frameWorldRot.TryGetValue(parentName, out var pRot))
        {
            return pRot;
        }
        return Quaternion.Identity;
    }

    private static Dictionary<string, CanonicalBoneState> NormalizeBonesToCanonical(
        IEnumerable<SceneBoneNode> bones,
        NodeType station)
    {
        var result = new Dictionary<string, CanonicalBoneState>(StringComparer.OrdinalIgnoreCase);
        foreach (var b in bones)
        {
            if (string.IsNullOrWhiteSpace(b.Name))
            {
                continue;
            }

            var worldPos = BoneMappingService.ConvertPositionStationToCanonical(b.WorldPosition.ToVector3(), station);
            var worldRot = BoneMappingService.ConvertRotationStationToCanonical(b.WorldRotation.ToQuaternion(), station);
            var localPos = BoneMappingService.ConvertPositionStationToCanonical(b.LocalPosition.ToVector3(), station);
            var localRot = BoneMappingService.ConvertRotationStationToCanonical(b.LocalRotation.ToQuaternion(), station);
            var scale = b.Scale.ToVector3();
            var unitScale = (float)BoneMappingService.GetStationSpace(station).ScaleFromCm;
            var preLenCm = unitScale > 1e-6f ? b.CalibratedLengthCm / unitScale : b.CalibratedLengthCm;

            result[b.Name] = new CanonicalBoneState(
                b.Name,
                b.ParentName,
                worldPos,
                worldRot,
                localPos,
                localRot,
                scale,
                float.IsFinite(preLenCm) ? preLenCm : 0f);
        }
        return result;
    }

    private static Dictionary<string, float> ExtractPreCalibratedLengths(IReadOnlyDictionary<string, CanonicalBoneState> nodes)
    {
        var result = new Dictionary<string, float>(nodes.Count, StringComparer.OrdinalIgnoreCase);
        var fallback = CalibrateBoneLengths(nodes);
        foreach (var (name, node) in nodes)
        {
            result[name] = node.PreCalibratedLengthCm > 1e-4f
                ? node.PreCalibratedLengthCm
                : fallback[name];
        }
        return result;
    }

    private static List<string> BuildTopologicalOrder(IReadOnlyDictionary<string, CanonicalBoneState> nodes)
    {
        var ordered = new List<string>(nodes.Count);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Visit(string name)
        {
            if (!visited.Add(name))
            {
                return;
            }
            if (nodes.TryGetValue(name, out var node)
                && !string.IsNullOrWhiteSpace(node.ParentName)
                && nodes.ContainsKey(node.ParentName))
            {
                Visit(node.ParentName);
            }
            ordered.Add(name);
        }

        foreach (var name in nodes.Keys)
        {
            Visit(name);
        }

        return ordered;
    }

    private static Dictionary<string, Vector3> ComputeRestLocalOffsetsCm(
        IReadOnlyDictionary<string, CanonicalBoneState> nodes,
        IReadOnlyList<string> orderedNames)
    {
        var offsets = new Dictionary<string, Vector3>(nodes.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var name in orderedNames)
        {
            var node = nodes[name];
            if (!string.IsNullOrWhiteSpace(node.ParentName) && nodes.TryGetValue(node.ParentName, out var parent))
            {
                var worldDelta = node.WorldPositionCm - parent.WorldPositionCm;
                if (worldDelta.LengthSquared() > 1e-7f)
                {
                    offsets[name] = Vector3.Transform(worldDelta, Quaternion.Inverse(parent.WorldRotation));
                }
                else
                {
                    offsets[name] = node.LocalPositionCm;
                }
            }
            else
            {
                offsets[name] = node.WorldPositionCm;
            }
        }
        return offsets;
    }

    private static void RecomputeWorldTransforms(
        IReadOnlyList<string> orderedNames,
        IReadOnlyDictionary<string, string?> parentMap,
        IReadOnlyDictionary<string, Vector3> restLocalOffsets,
        IReadOnlyDictionary<string, Vector3> frameLocalPos,
        IReadOnlyDictionary<string, Quaternion> frameLocalRot,
        out Dictionary<string, Vector3> worldPos,
        out Dictionary<string, Quaternion> worldRot)
    {
        worldPos = new Dictionary<string, Vector3>(orderedNames.Count, StringComparer.OrdinalIgnoreCase);
        worldRot = new Dictionary<string, Quaternion>(orderedNames.Count, StringComparer.OrdinalIgnoreCase);

        foreach (var name in orderedNames)
        {
            var localRot = SafeNormalize(frameLocalRot[name]);
            var localPos = frameLocalPos[name];

            if (parentMap.TryGetValue(name, out var parentName)
                && !string.IsNullOrWhiteSpace(parentName)
                && worldPos.TryGetValue(parentName, out var pWorldPos)
                && worldRot.TryGetValue(parentName, out var pWorldRot))
            {
                var offset = restLocalOffsets.TryGetValue(name, out var off) && off.LengthSquared() > 1e-7f
                    ? off
                    : localPos;

                worldPos[name] = pWorldPos + Vector3.Transform(offset, pWorldRot);
                worldRot[name] = SafeNormalize(pWorldRot * localRot);
            }
            else
            {
                worldPos[name] = localPos != Vector3.Zero ? localPos : restLocalOffsets.GetValueOrDefault(name);
                worldRot[name] = localRot;
            }
        }
    }

    private static Dictionary<string, BoneTimeline> BuildBoneTimelines(
        IReadOnlyDictionary<string, CanonicalBoneState> startNodes,
        ScenePoseHierarchy startHierarchy,
        ScenePoseHierarchy? targetHierarchy,
        int startFrame,
        int endFrame,
        NodeType station)
    {
        var timelines = new Dictionary<string, BoneTimeline>(startNodes.Count, StringComparer.OrdinalIgnoreCase);
        var span = Math.Max(1, endFrame - startFrame);

        if (startHierarchy.KeyframePoses.Count >= 2)
        {
            var sortedKeys = startHierarchy.KeyframePoses.OrderBy(k => k.Frame).ToList();
            var keyMin = sortedKeys[0].Frame;
            var keyMax = sortedKeys[^1].Frame;
            var keySpan = Math.Max(1, keyMax - keyMin);

            foreach (var (name, node) in startNodes)
            {
                var rots = new List<Quaternion>(sortedKeys.Count);
                var poss = new List<Vector3>(sortedKeys.Count);
                var times = new List<float>(sortedKeys.Count);

                foreach (var kf in sortedKeys)
                {
                    times.Add(Math.Clamp((float)(kf.Frame - keyMin) / keySpan, 0f, 1f));
                    if (kf.Bones.TryGetValue(name, out var xf))
                    {
                        var lRot = BoneMappingService.ConvertRotationStationToCanonical(xf.LocalRotation.ToQuaternion(), station);
                        Vector3 lPos;
                        if (xf.LocalPosition is not null)
                        {
                            lPos = BoneMappingService.ConvertPositionStationToCanonical(xf.LocalPosition.ToVector3(), station);
                        }
                        else if (xf.WorldPosition is not null && string.IsNullOrWhiteSpace(node.ParentName))
                        {
                            lPos = BoneMappingService.ConvertPositionStationToCanonical(xf.WorldPosition.ToVector3(), station);
                        }
                        else
                        {
                            lPos = string.IsNullOrWhiteSpace(node.ParentName) && node.LocalPositionCm == Vector3.Zero
                                ? node.WorldPositionCm
                                : node.LocalPositionCm;
                        }
                        rots.Add(lRot);
                        poss.Add(lPos);
                    }
                    else
                    {
                        rots.Add(node.LocalRotation);
                        poss.Add(string.IsNullOrWhiteSpace(node.ParentName) && node.LocalPositionCm == Vector3.Zero
                            ? node.WorldPositionCm
                            : node.LocalPositionCm);
                    }
                }

                timelines[name] = new BoneTimeline(rots, poss, times);
            }
            return timelines;
        }

        var targetNodes = targetHierarchy is not null
            ? NormalizeBonesToCanonical(targetHierarchy.Bones, targetHierarchy.ActiveStation)
            : null;

        foreach (var (name, sNode) in startNodes)
        {
            var startPos = string.IsNullOrWhiteSpace(sNode.ParentName) && sNode.LocalPositionCm == Vector3.Zero
                ? sNode.WorldPositionCm
                : sNode.LocalPositionCm;

            var eNode = targetNodes is not null && targetNodes.TryGetValue(name, out var foundTarget)
                ? foundTarget
                : sNode;

            var endPos = string.IsNullOrWhiteSpace(sNode.ParentName)
                ? (eNode.LocalPositionCm == Vector3.Zero ? eNode.WorldPositionCm : eNode.LocalPositionCm)
                : startPos;

            // Single-pose explicit keyframe at keyframePoses[0] acts as end target when provided
            if (targetNodes is null && startHierarchy.KeyframePoses.Count == 1
                && startHierarchy.KeyframePoses[0].Bones.TryGetValue(name, out var kfEnd))
            {
                var kfRot = BoneMappingService.ConvertRotationStationToCanonical(kfEnd.LocalRotation.ToQuaternion(), station);
                Vector3 kfPos;
                if (kfEnd.LocalPosition is not null)
                {
                    kfPos = BoneMappingService.ConvertPositionStationToCanonical(kfEnd.LocalPosition.ToVector3(), station);
                }
                else if (kfEnd.WorldPosition is not null && string.IsNullOrWhiteSpace(sNode.ParentName))
                {
                    kfPos = BoneMappingService.ConvertPositionStationToCanonical(kfEnd.WorldPosition.ToVector3(), station);
                }
                else
                {
                    kfPos = startPos;
                }

                timelines[name] = new BoneTimeline(
                    [sNode.LocalRotation, kfRot],
                    [startPos, kfPos],
                    [0f, 1f]);
                continue;
            }

            timelines[name] = new BoneTimeline(
                [sNode.LocalRotation, eNode.LocalRotation],
                [startPos, endPos],
                [0f, 1f]);
        }

        _ = span;
        return timelines;
    }

    private List<string> ResolveSceneSpineChain(
        BoneMappingDocument doc,
        SkeletonType skeleton,
        IEnumerable<string> sceneBoneNames,
        IReadOnlyList<string> orderedNames)
    {
        var sceneSet = new HashSet<string>(sceneBoneNames, StringComparer.OrdinalIgnoreCase);
        var spec = BoneMappingService.ResolveKinematicChains(doc, skeleton);
        var result = new List<string>();

        foreach (var specBone in spec.SpineChain)
        {
            if (sceneSet.Contains(specBone))
            {
                result.Add(specBone);
                continue;
            }
            var mapped = _mappingService.MapBoneCanonicalToStation(doc, specBone, skeleton);
            if (!string.IsNullOrWhiteSpace(mapped) && sceneSet.Contains(mapped))
            {
                result.Add(mapped);
            }
        }

        if (result.Count > 0)
        {
            return result;
        }

        // Heuristic fallback for custom creatures: pick bones containing spine/abdomen/chest/neck/head in hierarchy order
        foreach (var bone in orderedNames)
        {
            if (bone.Contains("pelvis", StringComparison.OrdinalIgnoreCase)
                || bone.Contains("hip", StringComparison.OrdinalIgnoreCase)
                || bone.Contains("spine", StringComparison.OrdinalIgnoreCase)
                || bone.Contains("abdomen", StringComparison.OrdinalIgnoreCase)
                || bone.Contains("chest", StringComparison.OrdinalIgnoreCase)
                || bone.Contains("neck", StringComparison.OrdinalIgnoreCase)
                || bone.Equals("head", StringComparison.OrdinalIgnoreCase))
            {
                result.Add(bone);
            }
        }

        return result;
    }

    private static Dictionary<string, IkLimbChainSpec> ResolveSceneIkLimbs(
        BioTransitionRequest request,
        ScenePoseHierarchy hierarchy,
        BoneMappingDocument doc,
        SkeletonType skeleton,
        IReadOnlyDictionary<string, CanonicalBoneState> sceneNodes)
    {
        var resolved = new Dictionary<string, IkLimbChainSpec>(StringComparer.OrdinalIgnoreCase);
        var archetype = (!string.IsNullOrWhiteSpace(request.Archetype) ? request.Archetype : hierarchy.Archetype)
            .Trim()
            .ToLowerInvariant();

        // Serpent / Naga archetype strictly has 0 IK limbs unless custom_limbs explicitly injected
        if (archetype is "naga" or "serpent" or "snake" or "lamia" && request.IkLimbs.CustomLimbs.Count == 0)
        {
            return resolved;
        }

        if (request.IkLimbs.CustomLimbs.Count > 0)
        {
            foreach (var (k, v) in request.IkLimbs.CustomLimbs)
            {
                if (sceneNodes.ContainsKey(v.Root) && sceneNodes.ContainsKey(v.Mid) && sceneNodes.ContainsKey(v.Effector))
                {
                    resolved[k] = v;
                }
            }
            return resolved;
        }

        var presetKey = archetype switch
        {
            "quadruped" => "quadruped",
            "centaur" => "centaur",
            "arachnid" or "spider" => "arachnid",
            _ => "humanoid"
        };

        var rootChains = doc.KinematicChains;
        if (rootChains.ArchetypeLimbPresets.TryGetValue(presetKey, out var archetypeDict))
        {
            foreach (var (limbKey, spec) in archetypeDict)
            {
                if (sceneNodes.ContainsKey(spec.Root) && sceneNodes.ContainsKey(spec.Mid) && sceneNodes.ContainsKey(spec.Effector))
                {
                    resolved[limbKey] = spec;
                }
            }
        }

        if (resolved.Count == 0)
        {
            var skelChains = BoneMappingService.ResolveKinematicChains(doc, skeleton);
            foreach (var (limbKey, spec) in skelChains.IkLimbs)
            {
                if (sceneNodes.ContainsKey(spec.Root) && sceneNodes.ContainsKey(spec.Mid) && sceneNodes.ContainsKey(spec.Effector))
                {
                    resolved[limbKey] = spec;
                }
            }
        }

        return resolved;
    }

    private static Dictionary<string, Vector3> ResolveLockedEffectorTargets(
        BioTransitionRequest request,
        IReadOnlyDictionary<string, IkLimbChainSpec> activeLimbs,
        IReadOnlyDictionary<string, CanonicalBoneState> startNodes,
        NodeType station,
        float floorLevelCm)
    {
        var targets = new Dictionary<string, Vector3>(StringComparer.OrdinalIgnoreCase);

        foreach (var (limbKey, targetVec) in request.IkLimbs.EffectorTargets)
        {
            if (activeLimbs.ContainsKey(limbKey))
            {
                var pos = BoneMappingService.ConvertPositionStationToCanonical(targetVec.ToVector3(), station);
                pos.Z = MathF.Max(pos.Z, floorLevelCm);
                targets[limbKey] = pos;
            }
        }

        foreach (var lockedName in request.IkLimbs.LockedEffectors)
        {
            if (!targets.ContainsKey(lockedName)
                && activeLimbs.TryGetValue(lockedName, out var limbSpec)
                && startNodes.TryGetValue(limbSpec.Effector, out var effNode))
            {
                var lockedPos = effNode.WorldPositionCm;
                lockedPos.Z = MathF.Max(lockedPos.Z, floorLevelCm);
                targets[lockedName] = lockedPos;
            }
        }

        return targets;
    }

    private static Vector3 ParsePoleHintVector(string? hint) => (hint ?? "-Y").Trim().ToUpperInvariant() switch
    {
        "+X" => Vector3.UnitX,
        "-X" => -Vector3.UnitX,
        "+Y" => Vector3.UnitY,
        "-Y" => -Vector3.UnitY,
        "+Z" => Vector3.UnitZ,
        "-Z" => -Vector3.UnitZ,
        _ => -Vector3.UnitY
    };

    private static Quaternion ComputeSquadTangent(Quaternion qPrev, Quaternion qCurr, Quaternion qNext)
    {
        var invCurr = Quaternion.Conjugate(qCurr);
        var logPrev = QuatLog(SafeNormalize(invCurr * qPrev));
        var logNext = QuatLog(SafeNormalize(invCurr * qNext));
        var sum = new Quaternion(
            -0.25f * (logPrev.X + logNext.X),
            -0.25f * (logPrev.Y + logNext.Y),
            -0.25f * (logPrev.Z + logNext.Z),
            0f);
        return SafeNormalize(qCurr * QuatExp(sum));
    }

    private static Quaternion QuatLog(Quaternion q)
    {
        var vLen = MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z);
        if (vLen < 1e-6f)
        {
            return new Quaternion(q.X, q.Y, q.Z, 0f);
        }
        var halfAngle = MathF.Atan2(vLen, Math.Clamp(q.W, -1f, 1f));
        var scale = halfAngle / vLen;
        return new Quaternion(q.X * scale, q.Y * scale, q.Z * scale, 0f);
    }

    private static Quaternion QuatExp(Quaternion q)
    {
        var vLen = MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z);
        var sinc = vLen < 1e-6f ? 1f : MathF.Sin(vLen) / vLen;
        return SafeNormalize(new Quaternion(q.X * sinc, q.Y * sinc, q.Z * sinc, MathF.Cos(vLen)));
    }

    private static Quaternion EnsureSameHemisphere(Quaternion reference, Quaternion target) =>
        Quaternion.Dot(reference, target) < 0f
            ? new Quaternion(-target.X, -target.Y, -target.Z, -target.W)
            : target;

    private static Quaternion SafeNormalize(Quaternion q)
    {
        var lenSq = q.LengthSquared();
        if (!float.IsFinite(lenSq) || lenSq <= 1e-8f)
        {
            return Quaternion.Identity;
        }
        return Quaternion.Normalize(q);
    }

    private static Vector3 NormalizeOrDefault(Vector3 v, Vector3 fallback)
    {
        var lenSq = v.LengthSquared();
        return float.IsFinite(lenSq) && lenSq > 1e-8f ? Vector3.Normalize(v) : fallback;
    }

    private static Quaternion RotationBetweenVectors(Vector3 from, Vector3 to)
    {
        var u = NormalizeOrDefault(from, Vector3.UnitZ);
        var v = NormalizeOrDefault(to, u);
        var dot = Math.Clamp(Vector3.Dot(u, v), -1f, 1f);

        if (dot > 0.99999f)
        {
            return Quaternion.Identity;
        }

        if (dot < -0.99999f)
        {
            var ortho = Vector3.Cross(MathF.Abs(u.X) < 0.8f ? Vector3.UnitX : Vector3.UnitY, u);
            return SafeNormalize(Quaternion.CreateFromAxisAngle(NormalizeOrDefault(ortho, Vector3.UnitZ), MathF.PI));
        }

        var cross = Vector3.Cross(u, v);
        return SafeNormalize(new Quaternion(cross.X, cross.Y, cross.Z, 1f + dot));
    }

    public static Vector3 QuaternionToEulerDeg(Quaternion q)
    {
        var n = SafeNormalize(q);
        const float radToDeg = 180f / MathF.PI;

        // Roll (X)
        var sinrCosp = 2f * (n.W * n.X + n.Y * n.Z);
        var cosrCosp = 1f - 2f * (n.X * n.X + n.Y * n.Y);
        var rollX = MathF.Atan2(sinrCosp, cosrCosp) * radToDeg;

        // Pitch (Y)
        var sinp = 2f * (n.W * n.Y - n.Z * n.X);
        var pitchY = MathF.Abs(sinp) >= 1f
            ? MathF.CopySign(90f, sinp)
            : MathF.Asin(sinp) * radToDeg;

        // Yaw (Z)
        var sinyCosp = 2f * (n.W * n.Z + n.X * n.Y);
        var cosyCosp = 1f - 2f * (n.Y * n.Y + n.Z * n.Z);
        var yawZ = MathF.Atan2(sinyCosp, cosyCosp) * radToDeg;

        return new Vector3(
            float.IsFinite(rollX) ? rollX : 0f,
            float.IsFinite(pitchY) ? pitchY : 0f,
            float.IsFinite(yawZ) ? yawZ : 0f);
    }

    private sealed record CanonicalBoneState(
        string Name,
        string? ParentName,
        Vector3 WorldPositionCm,
        Quaternion WorldRotation,
        Vector3 LocalPositionCm,
        Quaternion LocalRotation,
        Vector3 Scale,
        float PreCalibratedLengthCm);

    private sealed record BoneTimeline(
        List<Quaternion> Rotations,
        List<Vector3> LocalPositions,
        List<float> NormalizedTimes);
}

public sealed record TwoBoneIkResult(
    Vector3 SolvedMidWorldPos,
    Vector3 SolvedEffectorWorldPos,
    Quaternion UpperWorldRotationDelta,
    Quaternion LowerWorldRotationDelta,
    float CalibratedUpperLengthCm,
    float CalibratedLowerLengthCm);
```

### `Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs` (382 строк)

```csharp
using System.IO;
using System.Numerics;
using System.Text.Json;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class AnimationSolverServiceTests
{
    private static BoneMappingDocument LoadMappingDoc()
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "bone_mapping.json");
        if (File.Exists(bundled))
        {
            return new BoneMappingService().LoadMapping(bundled);
        }

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "bone_mapping.json");
            if (File.Exists(candidate))
            {
                return new BoneMappingService().LoadMapping(candidate);
            }
            dir = dir.Parent;
        }

        throw new FileNotFoundException("bone_mapping.json не найден для тестов AnimationSolverServiceTests.");
    }

    private static SceneBoneNode MakeBone(
        string name,
        string? parentName,
        Vector3 worldPosCm,
        Quaternion? localRot = null,
        Quaternion? worldRot = null) =>
        new()
        {
            Name = name,
            ParentName = parentName,
            WorldPosition = SolverVec3.FromVector3(worldPosCm),
            WorldRotation = SolverQuat.FromQuaternion(worldRot ?? Quaternion.Identity),
            LocalRotation = SolverQuat.FromQuaternion(localRot ?? Quaternion.Identity),
            Scale = SolverVec3.One
        };

    private static ScenePoseHierarchy BuildMorphedHumanoidHierarchy(
        float thighLengthCm = 45f,
        float shinLengthCm = 40f,
        NodeType station = NodeType.Blender)
    {
        var pelvisZ = thighLengthCm + shinLengthCm;
        var kneeZ = shinLengthCm;
        var spineMidZ = pelvisZ + 35f;

        var rawBones = new List<SceneBoneNode>
        {
            MakeBone("pelvis", null, new Vector3(0f, 0f, pelvisZ)),
            MakeBone("spine_01", "pelvis", new Vector3(0f, 0f, pelvisZ + 12f)),
            MakeBone("spine_03", "spine_01", new Vector3(0f, 0f, pelvisZ + 24f)),
            MakeBone("spine_05", "spine_03", new Vector3(0f, 0f, spineMidZ)),
            MakeBone("neck_01", "spine_05", new Vector3(0f, 0f, spineMidZ + 14f)),
            MakeBone("head", "neck_01", new Vector3(0f, 0f, spineMidZ + 26f)),
            MakeBone("thigh_l", "pelvis", new Vector3(10f, 0f, pelvisZ)),
            MakeBone("calf_l", "thigh_l", new Vector3(10f, 0f, kneeZ)),
            MakeBone("foot_l", "calf_l", new Vector3(10f, 0f, 0f)),
            MakeBone("thigh_r", "pelvis", new Vector3(-10f, 0f, pelvisZ)),
            MakeBone("calf_r", "thigh_r", new Vector3(-10f, 0f, kneeZ)),
            MakeBone("foot_r", "calf_r", new Vector3(-10f, 0f, 0f))
        };

        // Convert canonical sample data into requested station input coordinates
        if (station != NodeType.Blender)
        {
            foreach (var b in rawBones)
            {
                var stPos = BoneMappingService.ConvertPositionCanonicalToStation(b.WorldPosition.ToVector3(), station);
                b.WorldPosition = SolverVec3.FromVector3(stPos);
            }
        }

        return new ScenePoseHierarchy
        {
            ActiveStation = station,
            SkeletonType = SkeletonType.InzoiBase,
            Archetype = "humanoid",
            Bones = rawBones
        };
    }

    [Fact]
    public void CalibrateBoneLengths_ExtremeMorphing_MeasuresTrueDistancesAndPreservesLengthsUnderSquat()
    {
        // Extreme morphed proportions: 75 cm thigh, 65 cm shin
        const float morphedThigh = 75f;
        const float morphedShin = 65f;
        var hierarchy = BuildMorphedHumanoidHierarchy(morphedThigh, morphedShin);

        // Squat: drop pelvis by 25 cm in keyframePoses while locking feet at floor Z=0
        hierarchy.KeyframePoses.Add(new SceneKeyframePose
        {
            Frame = 20,
            Bones = new Dictionary<string, SceneBoneTransform>(StringComparer.OrdinalIgnoreCase)
            {
                ["pelvis"] = new SceneBoneTransform
                {
                    LocalPosition = SolverVec3.FromVector3(new Vector3(0f, 0f, (morphedThigh + morphedShin) - 25f)),
                    LocalRotation = SolverQuat.Identity
                }
            }
        });

        var doc = LoadMappingDoc();
        var solver = new AnimationSolverService();
        var request = new BioTransitionRequest
        {
            Archetype = "humanoid",
            StartFrame = 0,
            EndFrame = 20,
            CalibrateMorphedBoneLengths = true,
            SpineFollowThrough = new SpineFollowThroughSettings { Enabled = false },
            IkLimbs = new IkLimbsSettings
            {
                FloorLevel = 0.0,
                LockedEffectors = ["left_leg", "right_leg"]
            }
        };

        var track = solver.SolveTransition(request, hierarchy, null, doc);

        Assert.InRange(track.CalibratedBoneLengthsCm["thigh_l"], 74.99f, 75.01f);
        Assert.InRange(track.CalibratedBoneLengthsCm["calf_l"], 64.99f, 65.01f);
        Assert.Equal(21, track.Frames.Count);

        foreach (var frame in track.Frames)
        {
            var thighPos = frame.Bones["thigh_l"].WorldPosition.ToVector3();
            var kneePos = frame.Bones["calf_l"].WorldPosition.ToVector3();
            var footPos = frame.Bones["foot_l"].WorldPosition.ToVector3();

            // Segment lengths never stretch or collapse during squat
            Assert.InRange(Vector3.Distance(thighPos, kneePos), morphedThigh - 0.05f, morphedThigh + 0.05f);
            Assert.InRange(Vector3.Distance(kneePos, footPos), morphedShin - 0.05f, morphedShin + 0.05f);

            // Locked foot stays planted at initial spot on floor Z=0
            Assert.InRange(footPos.Z, -0.05f, 0.05f);
            Assert.InRange(MathF.Abs(footPos.X - 10f), 0f, 0.05f);
        }
    }

    [Fact]
    public void EvaluateEasing_And_QuaternionInterpolation_SlerpAndSquad_StayFiniteAndExact()
    {
        Assert.Equal(0f, AnimationSolverService.EvaluateEasing("linear", 0f));
        Assert.Equal(1f, AnimationSolverService.EvaluateEasing("linear", 1f));
        Assert.Equal(0.5f, AnimationSolverService.EvaluateEasing("ease_in_out_cubic", 0.5f), 4);
        Assert.Equal(0f, AnimationSolverService.EvaluateEasing("ease_in_out_back", 0f));
        Assert.Equal(1f, AnimationSolverService.EvaluateEasing("ease_in_out_back", 1f));

        // ease_in_out_back exhibits subtle anticipation/overshoot outside [0,1] near 0.2 / 0.8
        Assert.True(AnimationSolverService.EvaluateEasing("ease_in_out_back", 0.1f) < 0f);
        Assert.True(AnimationSolverService.EvaluateEasing("ease_in_out_back", 0.9f) > 1f);

        // Opposite hemisphere (-q) Slerp still takes shortest arc without flipping
        var qStart = Quaternion.Identity;
        var qEndNegated = -Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI * 0.5f);
        var midSlerp = AnimationSolverService.InterpolateRotation([qStart, qEndNegated], [0f, 1f], 0.5f);
        var expectedMid = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI * 0.25f);
        Assert.InRange(MathF.Abs(Quaternion.Dot(midSlerp, expectedMid)), 0.9999f, 1.0001f);

        // 4-key Squad cubic spline
        var keys = new[]
        {
            Quaternion.Identity,
            Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.4f),
            Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.0f),
            Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.4f)
        };
        var times = new[] { 0f, 0.333f, 0.666f, 1f };

        for (var i = 0; i <= 20; i++)
        {
            var q = AnimationSolverService.InterpolateRotation(keys, times, i / 20f);
            Assert.True(float.IsFinite(q.X) && float.IsFinite(q.Y) && float.IsFinite(q.Z) && float.IsFinite(q.W));
            Assert.InRange(q.Length(), 0.999f, 1.001f);
        }
    }

    [Fact]
    public void SolveTransition_SpineFollowThrough_AppliesMonotonicWaveLagAndConvergesAtEnd()
    {
        var hierarchy = BuildMorphedHumanoidHierarchy();
        var targetYaw = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.5f);

        // Rotate all spine bones by the same target yaw so differences purely measure wave lag
        var endPose = new SceneKeyframePose
        {
            Frame = 60,
            Bones = new Dictionary<string, SceneBoneTransform>(StringComparer.OrdinalIgnoreCase)
            {
                ["pelvis"] = new() { LocalRotation = SolverQuat.FromQuaternion(targetYaw) },
                ["spine_01"] = new() { LocalRotation = SolverQuat.FromQuaternion(targetYaw) },
                ["spine_03"] = new() { LocalRotation = SolverQuat.FromQuaternion(targetYaw) },
                ["spine_05"] = new() { LocalRotation = SolverQuat.FromQuaternion(targetYaw) },
                ["head"] = new() { LocalRotation = SolverQuat.FromQuaternion(targetYaw) }
            }
        };
        hierarchy.KeyframePoses.Add(endPose);

        var doc = LoadMappingDoc();
        var solver = new AnimationSolverService();
        var request = new BioTransitionRequest
        {
            Archetype = "humanoid",
            Fps = 30,
            StartFrame = 0,
            EndFrame = 60,
            Easing = "linear",
            SpineFollowThrough = new SpineFollowThroughSettings
            {
                Enabled = true,
                DelayFramesPerJoint = 3.0
            },
            IkLimbs = new IkLimbsSettings { LockedEffectors = [] }
        };

        var track = solver.SolveTransition(request, hierarchy, null, doc);

        // At intermediate frame 15: pelvis > spine_01 > spine_03 > spine_05 > head in local yaw progress
        var f15 = track.Frames[15];
        var pelvisYaw = f15.Bones["pelvis"].RotationEulerDeg.Z;
        var spine1Yaw = f15.Bones["spine_01"].RotationEulerDeg.Z;
        var spine3Yaw = f15.Bones["spine_03"].RotationEulerDeg.Z;
        var chestYaw = f15.Bones["spine_05"].RotationEulerDeg.Z;
        var headYaw = f15.Bones["head"].RotationEulerDeg.Z;

        Assert.True(pelvisYaw > spine1Yaw);
        Assert.True(spine1Yaw > spine3Yaw);
        Assert.True(spine3Yaw > chestYaw);
        Assert.True(chestYaw >= headYaw);

        // At final frame 60, every spine joint arrives at its target rotation
        var fEnd = track.Frames[^1];
        Assert.InRange(MathF.Abs(fEnd.Bones["head"].RotationEulerDeg.Z - fEnd.Bones["pelvis"].RotationEulerDeg.Z), 0f, 0.1f);
    }

    [Fact]
    public void SolveMultiLimbIK_HandlesZeroFourAndEightLimbsAndFloorLevel()
    {
        var doc = LoadMappingDoc();

        // 1. 0 limbs (Naga / serpent)
        var nagaHierarchy = BuildMorphedHumanoidHierarchy();
        nagaHierarchy.Archetype = "naga";
        var emptyIk = AnimationSolverService.SolveMultiLimbIK(
            doc.KinematicChains.ArchetypeLimbPresets["naga"],
            new Dictionary<string, Vector3>(),
            nagaHierarchy,
            AnimationSolverService.CalibrateBoneLengths(nagaHierarchy));
        Assert.Empty(emptyIk);

        // 2. 4 limbs (Quadruped)
        var quadLimbs = doc.KinematicChains.ArchetypeLimbPresets["quadruped"];
        var quadHierarchy = new ScenePoseHierarchy
        {
            ActiveStation = NodeType.Blender,
            Archetype = "quadruped",
            Bones =
            [
                MakeBone("pelvis", null, new Vector3(0f, 0f, 70f)),
                MakeBone("upperarm_l", "pelvis", new Vector3(15f, -30f, 70f)),
                MakeBone("lowerarm_l", "upperarm_l", new Vector3(15f, -30f, 35f)),
                MakeBone("hand_l", "lowerarm_l", new Vector3(15f, -30f, 0f)),
                MakeBone("upperarm_r", "pelvis", new Vector3(-15f, -30f, 70f)),
                MakeBone("lowerarm_r", "upperarm_r", new Vector3(-15f, -30f, 35f)),
                MakeBone("hand_r", "lowerarm_r", new Vector3(-15f, -30f, 0f)),
                MakeBone("thigh_l", "pelvis", new Vector3(15f, 30f, 70f)),
                MakeBone("calf_l", "thigh_l", new Vector3(15f, 30f, 35f)),
                MakeBone("foot_l", "calf_l", new Vector3(15f, 30f, 0f)),
                MakeBone("thigh_r", "pelvis", new Vector3(-15f, 30f, 70f)),
                MakeBone("calf_r", "thigh_r", new Vector3(-15f, 30f, 35f)),
                MakeBone("foot_r", "calf_r", new Vector3(-15f, 30f, 0f))
            ]
        };

        var quadTargets = new Dictionary<string, Vector3>
        {
            ["front_left"] = new Vector3(15f, -30f, 10f),
            ["front_right"] = new Vector3(-15f, -30f, -5f), // below floor 0 -> must clamp to Z=0
            ["back_left"] = new Vector3(15f, 35f, 8f),
            ["back_right"] = new Vector3(-15f, 35f, 4f)
        };
        var quadLengths = AnimationSolverService.CalibrateBoneLengths(quadHierarchy);
        var quadIk = AnimationSolverService.SolveMultiLimbIK(quadLimbs, quadTargets, quadHierarchy, quadLengths, floorLevelCm: 0f);

        Assert.Equal(4, quadIk.Count);
        Assert.InRange(Vector3.Distance(quadIk["front_left"].SolvedEffectorWorldPos, new Vector3(15f, -30f, 10f)), 0f, 0.05f);
        Assert.True(quadIk["front_right"].SolvedEffectorWorldPos.Z >= -0.001f);

        // 3. 8 limbs (Arachnid)
        var spiderLimbs = doc.KinematicChains.ArchetypeLimbPresets["arachnid"];
        var spiderBones = new List<SceneBoneNode> { MakeBone("pelvis", null, new Vector3(0f, 0f, 30f)) };
        var spiderTargets = new Dictionary<string, Vector3>();
        foreach (var (limbName, spec) in spiderLimbs)
        {
            var sideX = spec.Root.EndsWith("_l") ? 18f : -18f;
            var offsetY = limbName switch
            {
                "leg_1" or "leg_5" => -20f,
                "leg_2" or "leg_6" => -7f,
                "leg_3" or "leg_7" => 7f,
                _ => 20f
            };
            spiderBones.Add(MakeBone(spec.Root, "pelvis", new Vector3(sideX, offsetY, 30f)));
            spiderBones.Add(MakeBone(spec.Mid, spec.Root, new Vector3(sideX * 2f, offsetY, 35f)));
            spiderBones.Add(MakeBone(spec.Effector, spec.Mid, new Vector3(sideX * 2.5f, offsetY, 0f)));
            spiderTargets[limbName] = new Vector3(sideX * 2.4f, offsetY, 2f);
        }

        var spiderHierarchy = new ScenePoseHierarchy { ActiveStation = NodeType.Blender, Archetype = "arachnid", Bones = spiderBones };
        var spiderLengths = AnimationSolverService.CalibrateBoneLengths(spiderHierarchy);
        var spiderIk = AnimationSolverService.SolveMultiLimbIK(spiderLimbs, spiderTargets, spiderHierarchy, spiderLengths, floorLevelCm: 0f);

        Assert.Equal(8, spiderIk.Count);
        Assert.All(spiderIk.Values, res =>
        {
            Assert.True(float.IsFinite(res.SolvedMidWorldPos.X) && float.IsFinite(res.SolvedEffectorWorldPos.Z));
            Assert.True(res.SolvedEffectorWorldPos.Z >= -0.001f);
        });
    }

    [Fact]
    public void SolveTransition_ThreadSafety_ParallelAcrossStations_IsDeterministicAndNanFree()
    {
        var doc = LoadMappingDoc();
        var solver = new AnimationSolverService();
        var stations = new[] { NodeType.DAZ, NodeType.Blender, NodeType.Max3ds, NodeType.Unreal, NodeType.Unity };

        // Ensure JSON request deserialization matching PROMT.md contract works cleanly
        var json = """
        {
          "action": "solve_bio_transition",
          "archetype": "humanoid",
          "fps": 30,
          "start_frame": 0,
          "end_frame": 10,
          "easing": "ease_in_out_back",
          "calibrate_morphed_bone_lengths": true,
          "spine_follow_through": { "enabled": true, "delay_frames_per_joint": 2.0 },
          "ik_limbs": { "floor_level": 0.0, "locked_effectors": ["left_leg", "right_leg"] }
        }
        """;
        var request = JsonSerializer.Deserialize<BioTransitionRequest>(json)!;

        var results = new BakedAnimationTrack[stations.Length];
        Parallel.For(0, stations.Length, i =>
        {
            var hierarchy = BuildMorphedHumanoidHierarchy(station: stations[i]);
            results[i] = solver.SolveTransition(request, hierarchy, null, doc);
        });

        for (var i = 0; i < stations.Length; i++)
        {
            var track = results[i];
            Assert.Equal(stations[i], track.Station);
            Assert.Equal(11, track.Frames.Count);
            foreach (var f in track.Frames)
            {
                foreach (var boneXf in f.Bones.Values)
                {
                    Assert.True(float.IsFinite(boneXf.WorldPosition.X)
                        && float.IsFinite(boneXf.WorldPosition.Y)
                        && float.IsFinite(boneXf.WorldPosition.Z));
                    Assert.True(float.IsFinite(boneXf.LocalRotation.W));
                }
            }
        }
    }
}
```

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

- **[x] Шаг 1 (`T-020`) — Контракт `bone_mapping.json` (`v3.1.0`) и C#-модели кинематики/JCM/физики**
  - *Файлы:* `bone_mapping.json`, `Universal3DHub/Universal3DHub/Models/BoneMappingModels.cs`, `Universal3DHub/Universal3DHub/Services/BoneMappingService.cs`, `Universal3DHub/Universal3DHub.Tests/BoneMappingServiceTests.cs`.
  - *Содержание:* Поднять `schemaVersion` до `"3.1.0"`; добавить контрактные секции `kinematicChains` (`spineChain`, `ikLimbs`, `wingChains`, `tailChains`), `secondaryPhysicsNodes` (`pectorals`, `breathingBones`, `hairBones`, `clothBones`, `jewelryPendulums`) и `poseDrivenJcmRules` в корень, профили `Genesis 1–9`, `targetProfiles` (`InzoiBase`, `Ue5Mannequin`, `UnityHumanoid`) и универсальные авто-паттерны; реализовать двустороннее разрешение имён костей/морфов и осей/масштаба (`Y-Up ↔ Z-Up`, `1 cm ↔ 0.01 m`) между каноническим пространством и любой из 5 станций.
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — `STATUS: PASS` (`0` ошибок/предупреждений, `220/220` тестов зелёные).

- **[-> В РАБОТЕ] Шаг 2 (`T-021`) — Модели солвера и ядро `AnimationSolverService` (калибровка длин, интерполяция, Multi-Limb IK)**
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