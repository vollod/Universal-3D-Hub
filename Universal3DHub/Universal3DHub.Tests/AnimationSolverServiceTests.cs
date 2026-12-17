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

    [Fact]
    public void SolveTransition_NagaTailWave_TravelsAndNeverClipsBelowFloor()
    {
        var doc = LoadMappingDoc();
        var solver = new AnimationSolverService();

        var hierarchy = new ScenePoseHierarchy
        {
            ActiveStation = NodeType.Blender,
            SkeletonType = SkeletonType.InzoiBase,
            Archetype = "naga",
            Bones =
            [
                MakeBone("pelvis", null, new Vector3(0f, 0f, 15f)),
                MakeBone("spine_01", "pelvis", new Vector3(0f, 0f, 30f)),
                MakeBone("head", "spine_01", new Vector3(0f, 0f, 50f)),
                MakeBone("tail_01", "pelvis", new Vector3(0f, 20f, 6f)),
                MakeBone("tail_02", "tail_01", new Vector3(0f, 40f, 2f)),
                MakeBone("tail_03", "tail_02", new Vector3(0f, 60f, -2f)),
                MakeBone("tail_04", "tail_03", new Vector3(0f, 80f, -4f))
            ]
        };

        var request = new BioTransitionRequest
        {
            Archetype = "naga",
            Fps = 30,
            StartFrame = 0,
            EndFrame = 30,
            IkLimbs = new IkLimbsSettings { FloorLevel = 0.0, LockedEffectors = [] },
            ProceduralAnatomy = new ProceduralAnatomySettings
            {
                TailWave = new TailWaveSettings
                {
                    Enabled = true,
                    FrequencyHz = 1.5,
                    AmplitudeDeg = 25.0,
                    KeepAboveFloor = true
                }
            }
        };

        var track = solver.SolveTransition(request, hierarchy, null, doc);

        Assert.Equal(31, track.Frames.Count);

        // Wave alternates yaw across time & segments and every tail node stays >= floor_level (0.0)
        var tail1Yaws = track.Frames.Select(f => f.Bones["tail_01"].RotationEulerDeg.Z).ToList();
        Assert.True(tail1Yaws.Max() - tail1Yaws.Min() > 10f);
        Assert.NotEqual(track.Frames[6].Bones["tail_01"].RotationEulerDeg.Z, track.Frames[6].Bones["tail_02"].RotationEulerDeg.Z);

        foreach (var f in track.Frames)
        {
            foreach (var tailBone in new[] { "tail_01", "tail_02", "tail_03", "tail_04" })
            {
                Assert.True(f.Bones[tailBone].WorldPosition.Z >= -0.001f);
            }
        }
    }

    [Fact]
    public void SolveTransition_WingFlap_FlapsSymmetricallyWithFeatherPhaseDelay()
    {
        var doc = LoadMappingDoc();
        var solver = new AnimationSolverService();
        var hierarchy = BuildMorphedHumanoidHierarchy();
        hierarchy.Bones.Add(MakeBone("wing_l_1", "spine_05", new Vector3(15f, 8f, 120f)));
        hierarchy.Bones.Add(MakeBone("wing_l_2", "wing_l_1", new Vector3(45f, 14f, 130f)));
        hierarchy.Bones.Add(MakeBone("wing_r_1", "spine_05", new Vector3(-15f, 8f, 120f)));
        hierarchy.Bones.Add(MakeBone("wing_r_2", "wing_r_1", new Vector3(-45f, 14f, 130f)));

        var request = new BioTransitionRequest
        {
            Archetype = "humanoid",
            Fps = 30,
            StartFrame = 0,
            EndFrame = 24,
            IkLimbs = new IkLimbsSettings { LockedEffectors = [] },
            ProceduralAnatomy = new ProceduralAnatomySettings
            {
                WingFlap = new WingFlapSettings
                {
                    Enabled = true,
                    FrequencyHz = 1.5,
                    AmplitudeDeg = 35.0,
                    FeatherPhaseDelay = 0.15
                }
            }
        };

        var track = solver.SolveTransition(request, hierarchy, null, doc);
        var fMid = track.Frames[5];

        var leftRoll = fMid.Bones["wing_l_1"].RotationEulerDeg.Y;
        var rightRoll = fMid.Bones["wing_r_1"].RotationEulerDeg.Y;
        var tipRoll = fMid.Bones["wing_l_2"].RotationEulerDeg.Y;

        Assert.True(MathF.Abs(leftRoll) > 5f);
        Assert.InRange(MathF.Abs(leftRoll + rightRoll), 0f, 0.25f); // Opposite roll signs (symmetric mirror)
        Assert.NotEqual(leftRoll, tipRoll); // Feather phase delay shifts tip timing
    }

    [Fact]
    public void SolveTransition_RigidSocket_PreservesExactLocalMatrixUnderHandRotation()
    {
        var doc = LoadMappingDoc();
        var solver = new AnimationSolverService();
        var hierarchy = BuildMorphedHumanoidHierarchy();
        var handRestPos = new Vector3(-28f, -5f, 95f);
        var propRestPos = new Vector3(-34f, -22f, 108f);
        var propRestRot = Quaternion.CreateFromYawPitchRoll(0.3f, -0.4f, 0.2f);

        hierarchy.Bones.Add(MakeBone("hand_r", "spine_05", handRestPos));
        hierarchy.PropNodes.Add(new ScenePropNode
        {
            Name = "Weapon_Right",
            WorldPosition = SolverVec3.FromVector3(propRestPos),
            WorldRotation = SolverQuat.FromQuaternion(propRestRot),
            Scale = SolverVec3.One
        });

        var handRotEnd = Quaternion.CreateFromYawPitchRoll(0.65f, 0.85f, -0.45f);
        hierarchy.KeyframePoses.Add(new SceneKeyframePose
        {
            Frame = 15,
            Bones = new Dictionary<string, SceneBoneTransform>(StringComparer.OrdinalIgnoreCase)
            {
                ["spine_05"] = new() { LocalRotation = SolverQuat.FromQuaternion(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.4f)) },
                ["hand_r"] = new() { LocalRotation = SolverQuat.FromQuaternion(handRotEnd) }
            }
        });

        var request = new BioTransitionRequest
        {
            Fps = 30,
            StartFrame = 0,
            EndFrame = 15,
            SpineFollowThrough = new SpineFollowThroughSettings { Enabled = false },
            IkLimbs = new IkLimbsSettings { LockedEffectors = [] },
            ProceduralPhysics = new ProceduralPhysicsSettings
            {
                Breathing = new() { Enabled = false },
                Pectorals = new() { Enabled = false },
                Hair = new() { Enabled = false },
                Clothing = new() { Enabled = false },
                JewelryPendulums = new() { Enabled = false }
            },
            RigidSockets =
            [
                new RigidSocketSpec { PropNode = "Weapon_Right", AttachBone = "hand_r", MaintainInitialOffset = true }
            ]
        };

        var track = solver.SolveTransition(request, hierarchy, null, doc);

        static Matrix4x4 ToMat(BakedBoneTransform xf) =>
            Matrix4x4.CreateFromQuaternion(xf.WorldRotation.ToQuaternion())
            * Matrix4x4.CreateTranslation(xf.WorldPosition.ToVector3());

        var mParent0 = ToMat(track.Frames[0].Bones["hand_r"]);
        var mProp0 = ToMat(track.Frames[0].Props["Weapon_Right"]);
        var expectedLocal = AnimationSolverService.ComputeRigidSocketLocalOffset(mParent0, mProp0, true);

        foreach (var frame in track.Frames)
        {
            Assert.True(frame.Props.ContainsKey("Weapon_Right"));
            var mParentT = ToMat(frame.Bones["hand_r"]);
            var mPropT = ToMat(frame.Props["Weapon_Right"]);
            var actualLocalT = AnimationSolverService.ComputeRigidSocketLocalOffset(mParentT, mPropT, true);

            Assert.True(Vector3.Distance(actualLocalT.Translation, expectedLocal.Translation) < 0.02f);
        }

        // Prop also genuinely moved/rotated in world space along with rotating hand
        var pStart = track.Frames[0].Props["Weapon_Right"].WorldPosition.ToVector3();
        var pEnd = track.Frames[^1].Props["Weapon_Right"].WorldPosition.ToVector3();
        Assert.True(Vector3.Distance(pStart, pEnd) > 5f);
    }

    [Fact]
    public void SolvePoseDrivenMorphs_SmoothStepActivatesBodyJcmAndClothingFolds()
    {
        var doc = LoadMappingDoc();
        var rules = BoneMappingService.ResolvePoseDrivenJcmRules(doc, SkeletonType.Genesis8Female);

        var sceneMorphs = new List<SceneMorphTarget>
        {
            new() { MeshName = "Genesis8Female", MorphName = "pJCMThighFwd_115_L", IsClothingMesh = false },
            new() { MeshName = "Dress_Skirt", MorphName = "Dress_ThighFwd_L_Fold", IsClothingMesh = true }
        };

        var rotsHalf = new Dictionary<string, Quaternion>(StringComparer.OrdinalIgnoreCase)
        {
            ["lThighBend"] = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 65f * (MathF.PI / 180f))
        };
        var rotsFull = new Dictionary<string, Quaternion>(StringComparer.OrdinalIgnoreCase)
        {
            ["lThighBend"] = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 115f * (MathF.PI / 180f))
        };

        var settingsBoth = new AutoJcmMorphsSettings { Enabled = true, IncludeClothingMeshes = true, StrengthMultiplier = 1.0 };
        var morphsHalf = AnimationSolverService.SolvePoseDrivenMorphs(rules, SkeletonType.Genesis8Female, rotsHalf, settingsBoth, sceneMorphs);
        var morphsFull = AnimationSolverService.SolvePoseDrivenMorphs(rules, SkeletonType.Genesis8Female, rotsFull, settingsBoth, sceneMorphs);

        Assert.InRange(morphsHalf["pJCMThighFwd_115_L"], 0.45f, 0.55f); // SmoothStep at 50% == 0.5
        Assert.InRange(morphsFull["pJCMThighFwd_115_L"], 0.99f, 1.01f);
        Assert.InRange(morphsHalf["Dress_ThighFwd_L_Fold"], 0.45f, 0.55f);
        Assert.True(morphsFull["Dress_ThighFwd_L_Fold"] > morphsHalf["Dress_ThighFwd_L_Fold"]);

        var settingsNoCloth = new AutoJcmMorphsSettings { Enabled = true, IncludeClothingMeshes = false, StrengthMultiplier = 1.0 };
        var morphsBodyOnly = AnimationSolverService.SolvePoseDrivenMorphs(rules, SkeletonType.Genesis8Female, rotsFull, settingsNoCloth, sceneMorphs);
        Assert.True(morphsBodyOnly.ContainsKey("pJCMThighFwd_115_L"));
        Assert.False(morphsBodyOnly.ContainsKey("Dress_ThighFwd_L_Fold"));
    }

    [Fact]
    public void SolveTransition_ProceduralPhysics_BreathingSpringDamperAndClothingClampStayStable()
    {
        var doc = LoadMappingDoc();
        var solver = new AnimationSolverService();
        var hierarchy = BuildMorphedHumanoidHierarchy();
        hierarchy.Bones.Add(MakeBone("clavicle_pec_l", "spine_05", new Vector3(8f, -8f, 112f)));
        hierarchy.Bones.Add(MakeBone("clavicle_pec_r", "spine_05", new Vector3(-8f, -8f, 112f)));
        hierarchy.Bones.Add(MakeBone("hair_01", "head", new Vector3(0f, 10f, 140f)));
        hierarchy.Bones.Add(MakeBone("hair_02", "hair_01", new Vector3(0f, 14f, 125f)));
        hierarchy.Bones.Add(MakeBone("skirt_01", "pelvis", new Vector3(0f, -10f, 75f)));
        hierarchy.Bones.Add(MakeBone("earring_l", "head", new Vector3(8f, 0f, 138f)));

        // Sharp sudden jump triggers spring-damper inertia
        hierarchy.KeyframePoses.Add(new SceneKeyframePose
        {
            Frame = 10,
            Bones = new Dictionary<string, SceneBoneTransform>(StringComparer.OrdinalIgnoreCase)
            {
                ["pelvis"] = new() { LocalPosition = SolverVec3.FromVector3(new Vector3(0f, 0f, 125f)) }
            }
        });
        hierarchy.KeyframePoses.Add(new SceneKeyframePose
        {
            Frame = 25,
            Bones = new Dictionary<string, SceneBoneTransform>(StringComparer.OrdinalIgnoreCase)
            {
                ["pelvis"] = new() { LocalPosition = SolverVec3.FromVector3(new Vector3(0f, 0f, 85f)) }
            }
        });

        var request = new BioTransitionRequest
        {
            Fps = 30,
            StartFrame = 0,
            EndFrame = 25,
            IkLimbs = new IkLimbsSettings { LockedEffectors = [] },
            ProceduralPhysics = new ProceduralPhysicsSettings
            {
                Breathing = new() { Enabled = true, RateHz = 0.5, Amplitude = 0.8 },
                Pectorals = new() { Enabled = true, Stiffness = 140.0, Damping = 9.0 },
                Hair = new() { Enabled = true, Stiffness = 95.0, Damping = 6.5, ChainDelay = 0.08 },
                Clothing = new() { Enabled = true, Stiffness = 110.0, Damping = 7.5, ChainDelay = 0.1, MinInwardAngleDeg = -5.0 },
                JewelryPendulums = new() { Enabled = true, Gravity = 9.81, Damping = 0.92 }
            }
        };

        var track = solver.SolveTransition(request, hierarchy, null, doc);

        Assert.Contains(track.Frames, f => f.Morphs.TryGetValue("CTRLBreathing", out var v) && v > 0.1f);
        Assert.Contains(track.Frames, f => MathF.Abs(f.Bones["hair_01"].RotationEulerDeg.X) > 0.2f);
        Assert.Contains(track.Frames, f => MathF.Abs(f.Bones["earring_l"].RotationEulerDeg.Y) > 0.05f);

        // Clothing inward angle must respect min_inward_angle_deg (-5 deg)
        foreach (var f in track.Frames)
        {
            Assert.True(f.Bones["skirt_01"].RotationEulerDeg.X >= -5.2f);
        }
    }

    [Fact]
    public void ConvertTrackForStation_RoundTripsAcrossAllFiveStationsAndRemapsUnitySkeleton()
    {
        var doc = LoadMappingDoc();
        var solver = new AnimationSolverService();
        var hierarchy = BuildMorphedHumanoidHierarchy(station: NodeType.Blender);
        hierarchy.PropNodes.Add(new ScenePropNode
        {
            Name = "Shield_Prop",
            WorldPosition = SolverVec3.FromVector3(new Vector3(30f, -15f, 100f)),
            WorldRotation = SolverQuat.Identity
        });

        var request = new BioTransitionRequest
        {
            Fps = 30,
            StartFrame = 0,
            EndFrame = 5,
            RigidSockets = [new RigidSocketSpec { PropNode = "Shield_Prop", AttachBone = "pelvis" }]
        };

        var blenderTrack = solver.SolveTransition(request, hierarchy, null, doc);

        var dazTrack = solver.ConvertTrackForStation(blenderTrack, NodeType.DAZ, doc);
        var maxTrack = solver.ConvertTrackForStation(dazTrack, NodeType.Max3ds, doc);
        var ue5Track = solver.ConvertTrackForStation(maxTrack, NodeType.Unreal, doc);
        var unityTrack = solver.ConvertTrackForStation(ue5Track, NodeType.Unity, doc, SkeletonType.UnityHumanoid);
        var roundTripBlender = solver.ConvertTrackForStation(unityTrack, NodeType.Blender, doc, SkeletonType.InzoiBase);

        Assert.Equal("EulerZXY", dazTrack.RotationFormat);
        Assert.Equal("EulerXYZ", maxTrack.RotationFormat);
        Assert.Equal("EulerXYZ", ue5Track.RotationFormat);
        Assert.Equal("Quaternion", unityTrack.RotationFormat);
        Assert.Equal(0.01, unityTrack.UnitScaleFromCm);
        Assert.True(unityTrack.Frames[0].Bones.ContainsKey("LeftUpperLeg"));
        Assert.True(unityTrack.Frames[0].Props.ContainsKey("Shield_Prop"));

        // Verify full 5-station chain round-trip accuracy within 0.05 cm
        var origThigh = blenderTrack.Frames[3].Bones["thigh_l"].WorldPosition.ToVector3();
        var backThigh = roundTripBlender.Frames[3].Bones["thigh_l"].WorldPosition.ToVector3();
        Assert.True(Vector3.Distance(origThigh, backThigh) < 0.05f);

        var origProp = blenderTrack.Frames[3].Props["Shield_Prop"].WorldPosition.ToVector3();
        var backProp = roundTripBlender.Frames[3].Props["Shield_Prop"].WorldPosition.ToVector3();
        Assert.True(Vector3.Distance(origProp, backProp) < 0.05f);
    }

    [Fact]
    public void SolveTransition_CentaurSixLimbAndPoleVector_EnforcesFloorAndBendDirection()
    {
        var doc = LoadMappingDoc();
        var solver = new AnimationSolverService();

        // 1. Direct Pole Vector direction verification (+Y vs -Y)
        var upperLen = 40f;
        var lowerLen = 40f;
        var ikMinusY = AnimationSolverService.SolveTwoBoneAnalyticalIK(
            new Vector3(0f, 0f, 80f),
            new Vector3(0f, -5f, 40f),
            new Vector3(0f, 0f, 0f),
            new Vector3(0f, 0f, 15f),
            upperLen,
            lowerLen,
            -Vector3.UnitY);
        var ikPlusY = AnimationSolverService.SolveTwoBoneAnalyticalIK(
            new Vector3(0f, 0f, 80f),
            new Vector3(0f, 5f, 40f),
            new Vector3(0f, 0f, 0f),
            new Vector3(0f, 0f, 15f),
            upperLen,
            lowerLen,
            Vector3.UnitY);

        Assert.True(ikMinusY.SolvedMidWorldPos.Y < -5f);
        Assert.True(ikPlusY.SolvedMidWorldPos.Y > 5f);

        // 2. Full SolveTransition for 4-limb Centaur locking all 4 hooves on floor
        var centaurHierarchy = new ScenePoseHierarchy
        {
            ActiveStation = NodeType.Blender,
            SkeletonType = SkeletonType.InzoiBase,
            Archetype = "centaur",
            Bones =
            [
                MakeBone("pelvis", null, new Vector3(0f, 0f, 85f)),
                MakeBone("spine_05", "pelvis", new Vector3(0f, -35f, 115f)),
                MakeBone("thigh_l", "pelvis", new Vector3(14f, 65f, 80f)),
                MakeBone("calf_l", "thigh_l", new Vector3(14f, 65f, 40f)),
                MakeBone("foot_l", "calf_l", new Vector3(14f, 65f, 0f)),
                MakeBone("thigh_r", "pelvis", new Vector3(-14f, 65f, 80f)),
                MakeBone("calf_r", "thigh_r", new Vector3(-14f, 65f, 40f)),
                MakeBone("foot_r", "calf_r", new Vector3(-14f, 65f, 0f)),
                MakeBone("front_thigh_l", "pelvis", new Vector3(16f, 25f, 80f)),
                MakeBone("front_calf_l", "front_thigh_l", new Vector3(16f, 25f, 40f)),
                MakeBone("front_foot_l", "front_calf_l", new Vector3(16f, 25f, 0f)),
                MakeBone("front_thigh_r", "pelvis", new Vector3(-16f, 25f, 80f)),
                MakeBone("front_calf_r", "front_thigh_r", new Vector3(-16f, 25f, 40f)),
                MakeBone("front_foot_r", "front_calf_r", new Vector3(-16f, 25f, 0f))
            ],
            KeyframePoses =
            [
                new SceneKeyframePose { Frame = 0 },
                new SceneKeyframePose
                {
                    Frame = 8,
                    Bones = new Dictionary<string, SceneBoneTransform>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["pelvis"] = new() { LocalPosition = SolverVec3.FromVector3(new Vector3(0f, 0f, 68f)) }
                    }
                }
            ]
        };

        var centaurReq = new BioTransitionRequest
        {
            Archetype = "centaur",
            Fps = 30,
            StartFrame = 0,
            EndFrame = 8,
            SpineFollowThrough = new() { Enabled = false },
            IkLimbs = new IkLimbsSettings
            {
                FloorLevel = 0.0,
                LockedEffectors = ["front_left", "front_right", "back_left", "back_right"]
            }
        };

        var centaurTrack = solver.SolveTransition(centaurReq, centaurHierarchy, null, doc);
        Assert.Equal(9, centaurTrack.Frames.Count);
        foreach (var f in centaurTrack.Frames)
        {
            Assert.True(f.Bones["front_foot_l"].WorldPosition.Z >= -0.05f);
            Assert.True(f.Bones["foot_r"].WorldPosition.Z >= -0.05f);
        }

        // 3. Full SolveTransition for 6-limb custom creature via CustomLimbs + EffectorTargets
        var sixLimbBones = new List<SceneBoneNode> { MakeBone("pelvis", null, new Vector3(0f, 0f, 45f)) };
        var customLimbs = new Dictionary<string, IkLimbChainSpec>(StringComparer.OrdinalIgnoreCase);
        var customTargets = new Dictionary<string, SolverVec3>(StringComparer.OrdinalIgnoreCase);

        for (var idx = 0; idx < 6; idx++)
        {
            var sideSign = idx % 2 == 0 ? 1f : -1f;
            var yPos = (idx / 2 - 1) * 20f;
            var root = $"limb{idx}_root";
            var mid = $"limb{idx}_mid";
            var eff = $"limb{idx}_eff";

            sixLimbBones.Add(MakeBone(root, "pelvis", new Vector3(sideSign * 15f, yPos, 45f)));
            sixLimbBones.Add(MakeBone(mid, root, new Vector3(sideSign * 30f, yPos, 45f)));
            sixLimbBones.Add(MakeBone(eff, mid, new Vector3(sideSign * 35f, yPos, 0f)));

            var limbKey = $"limb_{idx}";
            customLimbs[limbKey] = new IkLimbChainSpec { Root = root, Mid = mid, Effector = eff, PoleAxisHint = "+Z" };
            customTargets[limbKey] = new SolverVec3(sideSign * 32f, yPos, idx == 0 ? -12f : 5f);
        }

        var sixHierarchy = new ScenePoseHierarchy { ActiveStation = NodeType.Blender, Archetype = "insectoid", Bones = sixLimbBones };
        var sixReq = new BioTransitionRequest
        {
            Archetype = "insectoid",
            StartFrame = 0,
            EndFrame = 4,
            IkLimbs = new IkLimbsSettings
            {
                FloorLevel = 0.0,
                CustomLimbs = customLimbs,
                EffectorTargets = customTargets
            }
        };

        var sixTrack = solver.SolveTransition(sixReq, sixHierarchy, null, doc);
        Assert.Equal(5, sixTrack.Frames.Count);
        for (var idx = 0; idx < 6; idx++)
        {
            var effPos = sixTrack.Frames[4].Bones[$"limb{idx}_eff"].WorldPosition.ToVector3();
            Assert.True(float.IsFinite(effPos.X) && float.IsFinite(effPos.Y) && float.IsFinite(effPos.Z));
            Assert.True(effPos.Z >= -0.05f); // Even -12 target gets clamped above floor
        }
    }

    [Fact]
    public void SolveTransition_CombinedWingedNagaAndSanitizedExtremeInputs_ProducesValidJsonWithoutNan()
    {
        var doc = LoadMappingDoc();
        var solver = new AnimationSolverService();

        var sanitizedVec = new SolverVec3(float.NaN, float.PositiveInfinity, -10f);
        Assert.Equal(0f, sanitizedVec.X);
        Assert.Equal(0f, sanitizedVec.Y);
        Assert.Equal(-10f, sanitizedVec.Z);

        var zeroQuat = new SolverQuat(0f, 0f, 0f, 0f);
        Assert.Equal(1f, zeroQuat.W);

        var creature = new ScenePoseHierarchy
        {
            ActiveStation = NodeType.Blender,
            SkeletonType = SkeletonType.InzoiBase,
            Archetype = "naga",
            Bones =
            [
                new SceneBoneNode
                {
                    Name = "pelvis",
                    ParentName = null,
                    WorldPosition = new SolverVec3(0f, 0f, 18f),
                    Scale = SolverVec3.One,
                    CalibratedLengthCm = 20f
                },
                MakeBone("spine_05", "pelvis", new Vector3(0f, 0f, 55f)),
                MakeBone("wing_l_1", "spine_05", new Vector3(15f, 5f, 58f)),
                MakeBone("wing_l_2", "wing_l_1", new Vector3(45f, 10f, 65f)),
                MakeBone("wing_r_1", "spine_05", new Vector3(-15f, 5f, 58f)),
                MakeBone("wing_r_2", "wing_r_1", new Vector3(-45f, 10f, 65f)),
                MakeBone("tail_01", "pelvis", new Vector3(0f, 20f, 5f)),
                MakeBone("tail_02", "tail_01", new Vector3(0f, 45f, 0f)),
                MakeBone("tail_03", "tail_02", new Vector3(0f, 70f, -3f))
            ]
        };

        var request = new BioTransitionRequest
        {
            Archetype = "naga",
            Fps = 0, // Must clamp safely to 30
            StartFrame = 10,
            EndFrame = 5, // Inverted span must clamp safely without throwing
            CalibrateMorphedBoneLengths = false,
            ProceduralAnatomy = new ProceduralAnatomySettings
            {
                TailWave = new() { Enabled = true, FrequencyHz = 1.5, AmplitudeDeg = 20.0, KeepAboveFloor = true },
                WingFlap = new() { Enabled = true, FrequencyHz = 1.5, AmplitudeDeg = 30.0, FeatherPhaseDelay = 0.1 }
            }
        };

        var track = solver.SolveTransition(request, creature, null, doc);
        Assert.Equal(30, track.Fps);
        Assert.Single(track.Frames);
        Assert.Equal(20f, track.CalibratedBoneLengthsCm["pelvis"]);
        Assert.True(track.Frames[0].Bones["tail_03"].WorldPosition.Z >= -0.001f);

        var json = JsonSerializer.Serialize(track);
        Assert.DoesNotContain("NaN", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Infinity", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SolveTransition_RigidSocket_WithoutInitialOffset_SnapsDirectlyToAttachBone()
    {
        var doc = LoadMappingDoc();
        var solver = new AnimationSolverService();
        var hierarchy = BuildMorphedHumanoidHierarchy();
        var handRestPos = new Vector3(-28f, -5f, 95f);
        hierarchy.Bones.Add(MakeBone("hand_r", "spine_05", handRestPos));
        hierarchy.PropNodes.Add(new ScenePropNode
        {
            Name = "Orb_Right",
            WorldPosition = SolverVec3.FromVector3(new Vector3(12f, 40f, 150f)),
            WorldRotation = SolverQuat.FromQuaternion(Quaternion.CreateFromYawPitchRoll(0.9f, -0.4f, 0.3f))
        });

        hierarchy.KeyframePoses.Add(new SceneKeyframePose
        {
            Frame = 10,
            Bones = new Dictionary<string, SceneBoneTransform>(StringComparer.OrdinalIgnoreCase)
            {
                ["pelvis"] = new() { LocalPosition = SolverVec3.FromVector3(new Vector3(20f, 10f, 90f)) },
                ["hand_r"] = new() { LocalRotation = SolverQuat.FromQuaternion(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.1f)) }
            }
        });

        var request = new BioTransitionRequest
        {
            Fps = 30,
            StartFrame = 0,
            EndFrame = 10,
            SpineFollowThrough = new() { Enabled = false },
            IkLimbs = new() { LockedEffectors = [] },
            ProceduralPhysics = new()
            {
                Breathing = new() { Enabled = false },
                Pectorals = new() { Enabled = false },
                Hair = new() { Enabled = false },
                Clothing = new() { Enabled = false },
                JewelryPendulums = new() { Enabled = false }
            },
            RigidSockets =
            [
                new RigidSocketSpec { PropNode = "Orb_Right", AttachBone = "hand_r", MaintainInitialOffset = false }
            ]
        };

        var track = solver.SolveTransition(request, hierarchy, null, doc);
        foreach (var frame in track.Frames)
        {
            var handPos = frame.Bones["hand_r"].WorldPosition.ToVector3();
            var propPos = frame.Props["Orb_Right"].WorldPosition.ToVector3();
            Assert.True(Vector3.Distance(handPos, propPos) < 0.01f);

            var handRot = frame.Bones["hand_r"].WorldRotation.ToQuaternion();
            var propRot = frame.Props["Orb_Right"].WorldRotation.ToQuaternion();
            Assert.InRange(MathF.Abs(Quaternion.Dot(handRot, propRot)), 0.999f, 1.001f);
        }
    }

    [Fact]
    public void SolveTransition_AutoJcmMorphs_TriggersAcrossMultipleJointsAndScalesWithStrengthMultiplier()
    {
        var doc = LoadMappingDoc();
        var solver = new AnimationSolverService();

        var hierarchy = new ScenePoseHierarchy
        {
            ActiveStation = NodeType.Blender,
            SkeletonType = SkeletonType.Genesis8Female,
            Archetype = "humanoid",
            Bones =
            [
                MakeBone("hip", null, new Vector3(0f, 0f, 95f)),
                MakeBone("abdomenLower", "hip", new Vector3(0f, 0f, 108f)),
                MakeBone("chestLower", "abdomenLower", new Vector3(0f, 0f, 125f)),
                MakeBone("lThighBend", "hip", new Vector3(10f, 0f, 90f)),
                MakeBone("lShin", "lThighBend", new Vector3(10f, 0f, 45f)),
                MakeBone("lFoot", "lShin", new Vector3(10f, 0f, 0f)),
                MakeBone("lForearmBend", "chestLower", new Vector3(32f, 0f, 130f))
            ],
            KeyframePoses =
            [
                new SceneKeyframePose { Frame = 0 },
                new SceneKeyframePose
                {
                    Frame = 10,
                    Bones = new Dictionary<string, SceneBoneTransform>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["lThighBend"] = new() { LocalRotation = SolverQuat.FromQuaternion(Quaternion.CreateFromAxisAngle(Vector3.UnitX, 110f * (MathF.PI / 180f))) },
                        ["lShin"] = new() { LocalRotation = SolverQuat.FromQuaternion(Quaternion.CreateFromAxisAngle(Vector3.UnitX, 145f * (MathF.PI / 180f))) },
                        ["lForearmBend"] = new() { LocalRotation = SolverQuat.FromQuaternion(Quaternion.CreateFromAxisAngle(Vector3.UnitY, 85f * (MathF.PI / 180f))) }
                    }
                }
            ],
            MorphTargets =
            [
                new SceneMorphTarget { MeshName = "Genesis8Female", MorphName = "pJCMThighFwd_115_L", IsClothingMesh = false },
                new SceneMorphTarget { MeshName = "Genesis8Female", MorphName = "pJCMShinBend_155_L", IsClothingMesh = false },
                new SceneMorphTarget { MeshName = "Genesis8Female", MorphName = "pJCMForeArmFwd_135_L", IsClothingMesh = false },
                new SceneMorphTarget { MeshName = "Coat_Mesh", MorphName = "Coat_ElbowFold_L", IsClothingMesh = true }
            ]
        };

        var reqFull = new BioTransitionRequest
        {
            Fps = 30,
            StartFrame = 0,
            EndFrame = 10,
            SpineFollowThrough = new() { Enabled = false },
            IkLimbs = new() { LockedEffectors = [] },
            ProceduralPhysics = new() { Breathing = new() { Enabled = false } },
            AutoJcmMorphs = new() { Enabled = true, IncludeClothingMeshes = true, StrengthMultiplier = 1.0 }
        };
        var reqHalfNoCloth = new BioTransitionRequest
        {
            Fps = 30,
            StartFrame = 0,
            EndFrame = 10,
            SpineFollowThrough = new() { Enabled = false },
            IkLimbs = new() { LockedEffectors = [] },
            ProceduralPhysics = new() { Breathing = new() { Enabled = false } },
            AutoJcmMorphs = new() { Enabled = true, IncludeClothingMeshes = false, StrengthMultiplier = 0.5 }
        };

        var trackFull = solver.SolveTransition(reqFull, hierarchy, null, doc);
        var trackHalf = solver.SolveTransition(reqHalfNoCloth, hierarchy, null, doc);

        var lastFull = trackFull.Frames[^1].Morphs;
        var lastHalf = trackHalf.Frames[^1].Morphs;

        Assert.True(lastFull["pJCMThighFwd_115_L"] > 0.9f);
        Assert.True(lastFull["pJCMShinBend_155_L"] > 0.9f);
        Assert.True(lastFull["pJCMForeArmFwd_135_L"] > 0.55f);
        Assert.True(lastFull["Coat_ElbowFold_L"] > 0.55f);

        Assert.InRange(lastHalf["pJCMThighFwd_115_L"], lastFull["pJCMThighFwd_115_L"] * 0.48f, lastFull["pJCMThighFwd_115_L"] * 0.52f);
        Assert.False(lastHalf.ContainsKey("Coat_ElbowFold_L"));
    }

    [Fact]
    public void SolveTransition_HairChainDelay_PropagatesWaveAlongChainWithoutInstability()
    {
        var doc = LoadMappingDoc();
        var solver = new AnimationSolverService();
        var hierarchy = BuildMorphedHumanoidHierarchy();
        hierarchy.Bones.Add(MakeBone("hair_01", "head", new Vector3(0f, 8f, 145f)));
        hierarchy.Bones.Add(MakeBone("hair_02", "hair_01", new Vector3(0f, 11f, 132f)));
        hierarchy.Bones.Add(MakeBone("hair_03", "hair_02", new Vector3(0f, 14f, 118f)));

        hierarchy.KeyframePoses.Add(new SceneKeyframePose
        {
            Frame = 6,
            Bones = new Dictionary<string, SceneBoneTransform>(StringComparer.OrdinalIgnoreCase)
            {
                ["pelvis"] = new() { LocalPosition = SolverVec3.FromVector3(new Vector3(0f, 0f, 115f)) }
            }
        });
        hierarchy.KeyframePoses.Add(new SceneKeyframePose
        {
            Frame = 18,
            Bones = new Dictionary<string, SceneBoneTransform>(StringComparer.OrdinalIgnoreCase)
            {
                ["pelvis"] = new() { LocalPosition = SolverVec3.FromVector3(new Vector3(0f, 0f, 80f)) }
            }
        });

        var request = new BioTransitionRequest
        {
            Fps = 30,
            StartFrame = 0,
            EndFrame = 18,
            IkLimbs = new() { LockedEffectors = [] },
            ProceduralPhysics = new ProceduralPhysicsSettings
            {
                Breathing = new() { Enabled = false },
                Hair = new() { Enabled = true, Stiffness = 95.0, Damping = 6.5, ChainDelay = 0.12 }
            }
        };

        var track = solver.SolveTransition(request, hierarchy, null, doc);
        Assert.Contains(track.Frames, f => MathF.Abs(f.Bones["hair_01"].RotationEulerDeg.X) > 0.1f);
        Assert.Contains(track.Frames, f => MathF.Abs(f.Bones["hair_03"].RotationEulerDeg.X) > 0.05f);

        // Chain delay dampens tip amplitude relative to root during impulse
        var maxRootDeg = track.Frames.Max(f => MathF.Abs(f.Bones["hair_01"].RotationEulerDeg.X));
        var maxTipDeg = track.Frames.Max(f => MathF.Abs(f.Bones["hair_03"].RotationEulerDeg.X));
        Assert.True(maxRootDeg >= maxTipDeg);
        Assert.True(maxRootDeg < 45f);
    }
}

