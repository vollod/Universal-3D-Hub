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
