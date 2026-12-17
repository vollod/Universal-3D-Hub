# Пакет задачи T-026

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "task": "T-026",
  "turn": "agent",
  "base": "HEAD",
  "round": 3,
  "bounces": 0,
  "updated": "2026-12-17T03:39:00-08:00",
  "comment": "Stage AnimationSolverService (T-020..T-026) COMPLETE and signed off on Windows via verify.ps1: STATUS PASS, 0 errors, 0 warnings, 249/249 tests green, py_compile and JSON checks green."
}
```


## Задача

# T-026 (Шаг 7) — Полный регрессионный набор xUnit-тестов в `Universal3DHub.Tests` и финальная приёмка этапа

- **Статус:** `[x] PASS (249/249)`
- **Этап:** Математический движок анимации, морфинга и физики (`AnimationSolverService`)
- **Оценка:** 1 сеанс (завершено)

## Цель шага

Закрыть этап `AnimationSolverService` полным регрессионным покрытием в `Universal3DHub.Tests`, проверить отсутствие заглушек/`double.NaN`, перепроверить контракты всех 5 станций и зафиксировать финальный `STATUS: PASS` (`0` ошибок, `0` предупреждений) по `pwsh tools/verify.ps1`.

## Что нужно сделать

1. **`Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs`:**
   - Расширить регрессионное покрытие:
     - Калибровка длин костей после морфинга + Multi-Limb IK (`0`, `2`, `4`, `8` конечностей с `Pole Vector` и `floor_level`).
     - Процедурная анатомия (`tail_wave` без проваливания под `floor_level` для хвоста/наги, `wing_flap` с фазовой задержкой перьев).
     - Жёсткий сокет пропса (`SolveRigidSockets`) при одновременном вращении и смещении родительской кости руки.
     - Триггер `poseDrivenJcmRules` для тела и одежды (`include_clothing_meshes: true/false`).
     - Пружинная физика (`breathing`, `pectorals`, `hair`, `clothing` с `min_inward_angle_deg`, `jewelry_pendulums`) и проверка отсутствия `NaN`/`Infinity` в итоговых треках.
     - Конвертация координат/осей/масштаба (`ConvertTrackForStation`) под все 5 станций (`DAZ`, `Blender`, `Max3ds`, `Unreal`, `Unity`).
2. **`Universal3DHub/Universal3DHub.Tests/LiveBridgeAnimationContractTests.cs`:**
   - Дополнить проверку контрактов всех 5 мостов (`daz_live_exec.dsa`, `blender_live_addon.py`, `max_live_listener.py`, `ue5_live_bridge.py`, `UnityLiveBridge.cs`) и round-trip пайплайна с `BoneMappingService` (`v3.1.0`).
3. **Финальная фиксация этапа:**
   - После прохождения `pwsh tools/verify.ps1` на Windows (`0` ошибок, `0` предупреждений) закрыть `[x] Шаг 7 (T-026)` в `PROMT.md`, `handoff/ROADMAP.md`, `handoff/KNOWN-ISSUES.md` и `handoff/STATE.json`.



## Исходники


### `Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs` (1094 строк)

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

```

### `Universal3DHub/Universal3DHub.Tests/LiveBridgeAnimationContractTests.cs` (598 строк)

```csharp
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class LiveBridgeAnimationContractTests
{
    private static string ResolveRepoFile(params string[] relativeParts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(new[] { dir.FullName }.Concat(relativeParts).ToArray());
            if (File.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }
        throw new FileNotFoundException($"Не найден файл репозитория: {Path.Combine(relativeParts)}");
    }

    [Fact]
    public void BuildCaptureAndApplyPayloads_ContainExpectedContractFields()
    {
        var capturePayload = LiveBridgeService.BuildCaptureScenePoseHierarchyPayload("Genesis8Female_Rig", SkeletonType.Genesis8Female);
        Assert.Equal("capture_scene_pose_hierarchy", capturePayload["action"]);
        Assert.Equal("Genesis8Female_Rig", capturePayload["target"]);
        Assert.Equal("Genesis8Female_Rig", capturePayload["armatureName"]);
        Assert.Equal("Genesis8Female", capturePayload["skeletonHint"]);

        var track = new BakedAnimationTrack
        {
            Station = NodeType.Blender,
            SkeletonType = SkeletonType.Genesis8Female,
            Fps = 30,
            StartFrame = 0,
            EndFrame = 30,
            UnitScaleFromCm = 1.0,
            RotationFormat = "Quaternion",
            Frames =
            [
                new BakedAnimationFrame
                {
                    Frame = 0,
                    Bones =
                    {
                        ["pelvis"] = new BakedBoneTransform
                        {
                            WorldPosition = new SolverVec3(0f, 0f, 95f),
                            WorldRotation = SolverQuat.Identity
                        }
                    },
                    Props =
                    {
                        ["Sword_Prop"] = new BakedBoneTransform
                        {
                            WorldPosition = new SolverVec3(25f, -10f, 110f),
                            WorldRotation = SolverQuat.Identity
                        }
                    },
                    Morphs =
                    {
                        ["CTRLBreathing"] = 0.45f
                    }
                }
            ]
        };

        var applyPayload = LiveBridgeService.BuildApplyBakedAnimationPayload(track, "Genesis8Female_Rig", clearRange: true);
        Assert.Equal("apply_baked_animation", applyPayload["action"]);
        Assert.Equal("Blender", applyPayload["station"]);
        Assert.Equal("Genesis8Female", applyPayload["skeleton_type"]);
        Assert.Equal(30, applyPayload["fps"]);
        Assert.Equal(0, applyPayload["start_frame"]);
        Assert.Equal(30, applyPayload["end_frame"]);
        Assert.Equal(true, applyPayload["clear_range"]);
        Assert.Equal("Genesis8Female_Rig", applyPayload["target"]);

        var serialized = JsonSerializer.Serialize(applyPayload);
        Assert.Contains("\"world_position\"", serialized, StringComparison.Ordinal);
        Assert.Contains("\"Sword_Prop\"", serialized, StringComparison.Ordinal);
        Assert.Contains("\"CTRLBreathing\"", serialized, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseScenePoseHierarchy_ParsesDazAndBlenderJsonAndFeedsAnimationSolver()
    {
        const string dazJson = """
        {
          "active_station": "DAZ",
          "skeleton_type": "Genesis8Female",
          "archetype": "humanoid",
          "armature_name": "Genesis 8 Female",
          "bones": [
            {
              "name": "hip",
              "parent_name": null,
              "world_position": { "x": 0.0, "y": 95.0, "z": 0.0 },
              "world_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "local_position": { "x": 0.0, "y": 95.0, "z": 0.0 },
              "local_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "scale": { "x": 1.0, "y": 1.0, "z": 1.0 },
              "calibrated_length_cm": 0.0
            },
            {
              "name": "abdomenLower",
              "parent_name": "hip",
              "world_position": { "x": 0.0, "y": 107.0, "z": 0.0 },
              "world_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "local_position": { "x": 0.0, "y": 12.0, "z": 0.0 },
              "local_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "scale": { "x": 1.0, "y": 1.0, "z": 1.0 },
              "calibrated_length_cm": 12.0
            },
            {
              "name": "lForearmBend",
              "parent_name": "abdomenLower",
              "world_position": { "x": 35.0, "y": 135.0, "z": 0.0 },
              "world_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "local_position": { "x": 35.0, "y": 28.0, "z": 0.0 },
              "local_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "scale": { "x": 1.0, "y": 1.0, "z": 1.0 },
              "calibrated_length_cm": 26.5
            }
          ],
          "keyframe_poses": [
            {
              "frame": 0,
              "bones": {
                "lForearmBend": {
                  "local_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 }
                }
              }
            },
            {
              "frame": 20,
              "bones": {
                "lForearmBend": {
                  "local_rotation": { "x": 0.0, "y": 0.642788, "z": 0.0, "w": 0.766044 }
                }
              }
            }
          ],
          "prop_nodes": [
            {
              "name": "Cup_Right",
              "parent_name": "hip",
              "world_position": { "x": 38.0, "y": 133.0, "z": 5.0 },
              "world_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "scale": { "x": 1.0, "y": 1.0, "z": 1.0 }
            }
          ],
          "morph_targets": [
            {
              "mesh_name": "Jacket",
              "morph_name": "JCM_Jacket_Elbow_Crease",
              "value": 0.0,
              "is_clothing_mesh": true
            }
          ]
        }
        """;

        var parsed = LiveBridgeService.ParseScenePoseHierarchy(dazJson, NodeType.DAZ, SkeletonType.Genesis8Female);
        Assert.NotNull(parsed);
        Assert.Equal(NodeType.DAZ, parsed.ActiveStation);
        Assert.Equal(SkeletonType.Genesis8Female, parsed.SkeletonType);
        Assert.Equal(3, parsed.Bones.Count);
        Assert.Equal(2, parsed.KeyframePoses.Count);
        Assert.Single(parsed.PropNodes);
        Assert.Single(parsed.MorphTargets);
        Assert.True(parsed.MorphTargets[0].IsClothingMesh);

        var mappingService = new BoneMappingService();
        var doc = mappingService.LoadMapping(ResolveRepoFile("bone_mapping.json"));
        var solver = new AnimationSolverService(mappingService);
        var request = new BioTransitionRequest
        {
            Fps = 30,
            StartFrame = 0,
            EndFrame = 20,
            IkLimbs = new IkLimbsSettings { LockedEffectors = [] },
            RigidSockets =
            [
                new RigidSocketSpec { PropNode = "Cup_Right", AttachBone = "abdomenLower", MaintainInitialOffset = true }
            ]
        };

        var track = solver.SolveTransition(request, parsed, null, doc);
        Assert.Equal(NodeType.DAZ, track.Station);
        Assert.Equal(21, track.Frames.Count);
        Assert.Contains(track.Frames, f => f.Props.ContainsKey("Cup_Right"));
    }

    [Fact]
    public async Task CaptureAndApply_RejectUnsupportedStationCleanlyWithoutThrowing()
    {
        var bridge = new LiveBridgeService(new ProcessRunnerService());
        var settings = new AppSettings();

        var capture = await bridge.CaptureScenePoseHierarchyAsync(NodeType.ModKit, settings);
        Assert.False(capture.Ok);
        Assert.Null(capture.Hierarchy);
        Assert.Contains("capture_scene_pose_hierarchy", capture.Error, StringComparison.Ordinal);

        var track = new BakedAnimationTrack { Station = NodeType.ModKit };
        var apply = await bridge.ApplyBakedAnimationAsync(NodeType.ModKit, track, settings);
        Assert.False(apply.Ok);
        Assert.Contains("apply_baked_animation", apply.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void DazLiveExecScript_ImplementsCaptureAndBakeContractsInStrictEs5()
    {
        var dazPath = ResolveRepoFile("Scripts", "daz_live_exec.dsa");
        var source = File.ReadAllText(dazPath);

        Assert.Contains("capture_scene_pose_hierarchy", source, StringComparison.Ordinal);
        Assert.Contains("apply_baked_animation", source, StringComparison.Ordinal);
        Assert.Contains("runCaptureScenePoseHierarchyAction", source, StringComparison.Ordinal);
        Assert.Contains("runApplyBakedAnimationAction", source, StringComparison.Ordinal);
        Assert.Contains("oBoneNodeCache", source, StringComparison.Ordinal);
        Assert.Contains("oMorphCtrlCache", source, StringComparison.Ordinal);
        Assert.Contains("beginUndo();", source, StringComparison.Ordinal);
        Assert.Contains("acceptUndo(", source, StringComparison.Ordinal);

        // Strip strings & comments to assert zero ES6 tokens (let/const/=>/template backticks)
        var stripped = Regex.Replace(source, @"//.*?$|/\*[\s\S]*?\*/|""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])*'", " ", RegexOptions.Multiline);
        Assert.DoesNotContain("`", stripped, StringComparison.Ordinal);
        Assert.DoesNotContain("=>", stripped, StringComparison.Ordinal);
        Assert.False(Regex.IsMatch(stripped, @"\b(let|const)\b"), "daz_live_exec.dsa должен оставаться строго ES5 без let/const.");
    }

    [Fact]
    public void BlenderLiveAddonScript_ImplementsCaptureAndBakeContractsWithSlottedActionsAndUndo()
    {
        var blenderPath = ResolveRepoFile("Scripts", "blender_live_addon.py");
        var source = File.ReadAllText(blenderPath);

        Assert.Contains("capture_scene_pose_hierarchy", source, StringComparison.Ordinal);
        Assert.Contains("apply_baked_animation", source, StringComparison.Ordinal);
        Assert.Contains("def _capture_scene_pose_hierarchy(", source, StringComparison.Ordinal);
        Assert.Contains("def _apply_baked_animation(", source, StringComparison.Ordinal);
        Assert.Contains("def _ensure_slotted_action(", source, StringComparison.Ordinal);
        Assert.Contains("bpy.ops.ed.undo_push(", source, StringComparison.Ordinal);
        Assert.Contains("key_blocks", source, StringComparison.Ordinal);
        Assert.DoesNotContain("use_auto_smooth", source, StringComparison.Ordinal);
    }

    [Fact]
    public void MaxLiveListenerScript_ImplementsCaptureAndBakeContractsWithUndoAndMorpher()
    {
        var maxPath = ResolveRepoFile("Scripts", "max_live_listener.py");
        var source = File.ReadAllText(maxPath);

        Assert.Contains("capture_scene_pose_hierarchy", source, StringComparison.Ordinal);
        Assert.Contains("apply_baked_animation", source, StringComparison.Ordinal);
        Assert.Contains("def _capture_scene_pose_hierarchy(", source, StringComparison.Ordinal);
        Assert.Contains("def _apply_baked_animation(", source, StringComparison.Ordinal);
        Assert.Contains("pymxs.undo(", source, StringComparison.Ordinal);
        Assert.Contains("pymxs.animate(", source, StringComparison.Ordinal);
        Assert.Contains("WM3_MC_SetValue", source, StringComparison.Ordinal);
        Assert.StartsWith("r\"\"\"", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Ue5LiveBridgeScript_ImplementsCaptureAndBakeContractsWithTransactionAndMorphTargets()
    {
        var ue5Path = ResolveRepoFile("Scripts", "ue5_live_bridge.py");
        var source = File.ReadAllText(ue5Path);

        Assert.Contains("capture_scene_pose_hierarchy", source, StringComparison.Ordinal);
        Assert.Contains("apply_baked_animation", source, StringComparison.Ordinal);
        Assert.Contains("def _capture_scene_pose_hierarchy(", source, StringComparison.Ordinal);
        Assert.Contains("def _apply_baked_animation(", source, StringComparison.Ordinal);
        Assert.Contains("ScopedEditorTransaction", source, StringComparison.Ordinal);
        Assert.Contains("register_slate_post_tick_callback", source, StringComparison.Ordinal);
        Assert.Contains("set_morph_target", source, StringComparison.Ordinal);
    }

    [Fact]
    public void UnityLiveBridgeScript_ImplementsCaptureAndBakeContractsWithClipCurvesAndBlendShapes()
    {
        var unityPath = ResolveRepoFile("Scripts", "UnityLiveBridge.cs");
        var source = File.ReadAllText(unityPath);

        Assert.Contains("capture_scene_pose_hierarchy", source, StringComparison.Ordinal);
        Assert.Contains("apply_baked_animation", source, StringComparison.Ordinal);
        Assert.Contains("CaptureScenePoseHierarchy(", source, StringComparison.Ordinal);
        Assert.Contains("ApplyBakedAnimation(", source, StringComparison.Ordinal);
        Assert.Contains("EditorApplication.update", source, StringComparison.Ordinal);
        Assert.Contains("Undo.RecordObject", source, StringComparison.Ordinal);
        Assert.Contains("clip.SetCurve(", source, StringComparison.Ordinal);
        Assert.Contains("SetBlendShapeWeight(", source, StringComparison.Ordinal);
        Assert.Contains("InvariantCulture", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseScenePoseHierarchy_ParsesMaxUe5AndUnityJsonAndConvertsScaleCorrectly()
    {
        const string unityJson = """
        {
          "active_station": "Unity",
          "skeleton_type": "UnityHumanoid",
          "archetype": "humanoid",
          "armature_name": "HeroCharacter",
          "bones": [
            {
              "name": "Hips",
              "parent_name": null,
              "world_position": { "x": 0.0, "y": 0.95, "z": 0.0 },
              "world_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "local_position": { "x": 0.0, "y": 0.95, "z": 0.0 },
              "local_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "scale": { "x": 1.0, "y": 1.0, "z": 1.0 },
              "calibrated_length_cm": 0.0
            },
            {
              "name": "Spine",
              "parent_name": "Hips",
              "world_position": { "x": 0.0, "y": 1.12, "z": 0.0 },
              "world_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "local_position": { "x": 0.0, "y": 0.17, "z": 0.0 },
              "local_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "scale": { "x": 1.0, "y": 1.0, "z": 1.0 },
              "calibrated_length_cm": 17.0
            }
          ],
          "prop_nodes": [
            {
              "name": "Shield_Prop",
              "parent_name": "Hips",
              "world_position": { "x": -0.25, "y": 1.10, "z": 0.05 },
              "world_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "scale": { "x": 1.0, "y": 1.0, "z": 1.0 }
            }
          ],
          "morph_targets": [
            {
              "mesh_name": "BodyMesh",
              "morph_name": "CTRLBreathing",
              "value": 0.25,
              "is_clothing_mesh": false
            }
          ]
        }
        """;

        var parsedUnity = LiveBridgeService.ParseScenePoseHierarchy(unityJson, NodeType.Unity, SkeletonType.UnityHumanoid);
        Assert.NotNull(parsedUnity);
        Assert.Equal(NodeType.Unity, parsedUnity.ActiveStation);
        Assert.Equal(SkeletonType.UnityHumanoid, parsedUnity.SkeletonType);
        Assert.Equal(2, parsedUnity.Bones.Count);
        Assert.Single(parsedUnity.PropNodes);

        var mappingService = new BoneMappingService();
        var doc = mappingService.LoadMapping(ResolveRepoFile("bone_mapping.json"));
        var solver = new AnimationSolverService(mappingService);
        var track = solver.SolveTransition(
            new BioTransitionRequest { Fps = 30, StartFrame = 0, EndFrame = 10 },
            parsedUnity,
            null,
            doc);

        Assert.Equal(NodeType.Unity, track.Station);
        Assert.Equal(0.01, track.UnitScaleFromCm, 4);
        Assert.Equal(11, track.Frames.Count);

        var ue5Track = solver.ConvertTrackForStation(track, NodeType.Unreal, doc, SkeletonType.Ue5Mannequin);
        Assert.Equal(NodeType.Unreal, ue5Track.Station);
        Assert.Equal(1.0, ue5Track.UnitScaleFromCm, 4);

        var maxTrack = solver.ConvertTrackForStation(track, NodeType.Max3ds, doc, SkeletonType.Genesis8Female);
        Assert.Equal(NodeType.Max3ds, maxTrack.Station);
        Assert.Equal(1.0, maxTrack.UnitScaleFromCm, 4);
    }

    [Fact]
    public async Task CaptureAndApply_LoopbackTcpRoundTrip_WorksForMaxAndUe5Stations()
    {
        var mappingService = new BoneMappingService();
        var doc = mappingService.LoadMapping(ResolveRepoFile("bone_mapping.json"));
        var solver = new AnimationSolverService(mappingService);

        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var receivedActions = new List<string>();
        var appliedPayloads = new List<string>();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var serverTask = Task.Run(async () =>
        {
            for (var i = 0; i < 4 && !cts.IsCancellationRequested; i++)
            {
                using var client = await listener.AcceptTcpClientAsync(cts.Token);
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
                var line = await reader.ReadLineAsync(cts.Token);
                if (string.IsNullOrWhiteSpace(line)) continue;

                using var parsed = JsonDocument.Parse(line);
                var action = parsed.RootElement.TryGetProperty("action", out var aEl) ? aEl.GetString() ?? string.Empty : string.Empty;
                receivedActions.Add(action);

                string resp;
                if (action == "capture_scene_pose_hierarchy")
                {
                    var isUe5 = i >= 2;
                    resp = JsonSerializer.Serialize(new
                    {
                        ok = true,
                        output = isUe5 ? "Captured UE5 ControlRig" : "Captured 3ds Max Rig",
                        error = "",
                        data = new
                        {
                            active_station = isUe5 ? "Unreal" : "Max3ds",
                            skeleton_type = isUe5 ? "Ue5Mannequin" : "Genesis8Female",
                            archetype = "humanoid",
                            armature_name = isUe5 ? "SK_Mannequin" : "Bip001",
                            bones = new[]
                            {
                                new
                                {
                                    name = isUe5 ? "pelvis" : "hip",
                                    parent_name = (string?)null,
                                    world_position = new { x = 0.0, y = 0.0, z = 95.0 },
                                    world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                    local_position = new { x = 0.0, y = 0.0, z = 95.0 },
                                    local_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                    scale = new { x = 1.0, y = 1.0, z = 1.0 },
                                    calibrated_length_cm = 0.0
                                },
                                new
                                {
                                    name = isUe5 ? "hand_r" : "rHand",
                                    parent_name = isUe5 ? (string?)"pelvis" : (string?)"hip",
                                    world_position = new { x = -35.0, y = 0.0, z = 125.0 },
                                    world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                    local_position = new { x = -35.0, y = 0.0, z = 30.0 },
                                    local_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                    scale = new { x = 1.0, y = 1.0, z = 1.0 },
                                    calibrated_length_cm = 25.0
                                }
                            },
                            prop_nodes = new[]
                            {
                                new
                                {
                                    name = "Staff_Right",
                                    parent_name = isUe5 ? "pelvis" : "hip",
                                    world_position = new { x = -38.0, y = -6.0, z = 125.0 },
                                    world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                    scale = new { x = 1.0, y = 1.0, z = 1.0 }
                                }
                            }
                        }
                    });
                }
                else
                {
                    appliedPayloads.Add(line);
                    resp = JsonSerializer.Serialize(new { ok = true, output = $"Applied {action}", error = "" });
                }

                var bytes = Encoding.UTF8.GetBytes(resp + "\n");
                await stream.WriteAsync(bytes, cts.Token);
                await stream.FlushAsync(cts.Token);
            }
        }, cts.Token);

        try
        {
            var settings = new AppSettings
            {
                MaxLivePort = port,
                UnrealLivePort = port
            };
            var bridge = new LiveBridgeService(new ProcessRunnerService());

            // 1. 3ds Max round-trip
            var maxCapture = await bridge.CaptureScenePoseHierarchyAsync(NodeType.Max3ds, settings, SkeletonType.Genesis8Female, "Bip001", cts.Token);
            Assert.True(maxCapture.Ok, maxCapture.Error);
            Assert.NotNull(maxCapture.Hierarchy);
            var maxTrack = solver.SolveTransition(
                new BioTransitionRequest
                {
                    StartFrame = 0,
                    EndFrame = 4,
                    RigidSockets = [new RigidSocketSpec { PropNode = "Staff_Right", AttachBone = "rHand" }]
                },
                maxCapture.Hierarchy,
                null,
                doc);
            var maxApply = await bridge.ApplyBakedAnimationAsync(NodeType.Max3ds, maxTrack, settings, "Bip001", true, cts.Token);
            Assert.True(maxApply.Ok, maxApply.Error);

            // 2. UE5 round-trip
            var ue5Capture = await bridge.CaptureScenePoseHierarchyAsync(NodeType.Unreal, settings, SkeletonType.Ue5Mannequin, "SK_Mannequin", cts.Token);
            Assert.True(ue5Capture.Ok, ue5Capture.Error);
            Assert.NotNull(ue5Capture.Hierarchy);
            var ue5Track = solver.SolveTransition(
                new BioTransitionRequest
                {
                    StartFrame = 0,
                    EndFrame = 4,
                    RigidSockets = [new RigidSocketSpec { PropNode = "Staff_Right", AttachBone = "hand_r" }]
                },
                ue5Capture.Hierarchy,
                null,
                doc);
            var ue5Apply = await bridge.ApplyBakedAnimationAsync(NodeType.Unreal, ue5Track, settings, "SK_Mannequin", true, cts.Token);
            Assert.True(ue5Apply.Ok, ue5Apply.Error);

            await serverTask;
            Assert.Equal(["capture_scene_pose_hierarchy", "apply_baked_animation", "capture_scene_pose_hierarchy", "apply_baked_animation"], receivedActions);
            Assert.Equal(2, appliedPayloads.Count);
            Assert.Contains("\"Staff_Right\"", appliedPayloads[0], StringComparison.Ordinal);
            Assert.Contains("\"Staff_Right\"", appliedPayloads[1], StringComparison.Ordinal);
        }
        finally
        {
            cts.Cancel();
            listener.Stop();
        }
    }

    [Fact]
    public void BuildApplyBakedAnimationPayload_PreservesConvertedStationFormatsForAllFiveEngines()
    {
        var mappingService = new BoneMappingService();
        var doc = mappingService.LoadMapping(ResolveRepoFile("bone_mapping.json"));
        var solver = new AnimationSolverService(mappingService);

        var baseHierarchy = new ScenePoseHierarchy
        {
            ActiveStation = NodeType.Blender,
            SkeletonType = SkeletonType.InzoiBase,
            Archetype = "humanoid",
            Bones =
            [
                new SceneBoneNode { Name = "pelvis", ParentName = null, WorldPosition = new SolverVec3(0f, 0f, 95f) },
                new SceneBoneNode { Name = "thigh_l", ParentName = "pelvis", WorldPosition = new SolverVec3(10f, 0f, 90f) },
                new SceneBoneNode { Name = "calf_l", ParentName = "thigh_l", WorldPosition = new SolverVec3(10f, 0f, 45f) },
                new SceneBoneNode { Name = "foot_l", ParentName = "calf_l", WorldPosition = new SolverVec3(10f, 0f, 0f) }
            ],
            PropNodes =
            [
                new ScenePropNode { Name = "Potion_Belt", ParentName = "pelvis", WorldPosition = new SolverVec3(16f, -6f, 95f) }
            ]
        };

        var canonicalTrack = solver.SolveTransition(
            new BioTransitionRequest
            {
                Fps = 30,
                StartFrame = 0,
                EndFrame = 3,
                RigidSockets = [new RigidSocketSpec { PropNode = "Potion_Belt", AttachBone = "pelvis" }]
            },
            baseHierarchy,
            null,
            doc);

        var targets = new (NodeType Station, SkeletonType Skeleton, string ExpectedFormat, double ExpectedScale, string ExpectedRootBone)[]
        {
            (NodeType.DAZ, SkeletonType.Genesis8Female, "EulerZXY", 1.0, "hip"),
            (NodeType.Blender, SkeletonType.InzoiBase, "Quaternion", 1.0, "pelvis"),
            (NodeType.Max3ds, SkeletonType.Genesis8Female, "EulerXYZ", 1.0, "hip"),
            (NodeType.Unreal, SkeletonType.Ue5Mannequin, "EulerXYZ", 1.0, "pelvis"),
            (NodeType.Unity, SkeletonType.UnityHumanoid, "Quaternion", 0.01, "Hips")
        };

        foreach (var (station, skeleton, expectedFormat, expectedScale, expectedRoot) in targets)
        {
            var converted = solver.ConvertTrackForStation(canonicalTrack, station, doc, skeleton);
            var payload = LiveBridgeService.BuildApplyBakedAnimationPayload(converted, "TestCharacter", clearRange: true);
            var json = JsonSerializer.Serialize(payload);

            Assert.Equal(station.ToString(), payload["station"]);
            Assert.Equal(expectedFormat, payload["rotation_format"]);
            Assert.Equal(expectedScale, Convert.ToDouble(payload["unit_scale_from_cm"]), 4);
            Assert.Contains($"\"{expectedRoot}\"", json, StringComparison.Ordinal);
            Assert.Contains("\"Potion_Belt\"", json, StringComparison.Ordinal);
            Assert.DoesNotContain("NaN", json, StringComparison.OrdinalIgnoreCase);
        }
    }
}

```

### `Universal3DHub/Universal3DHub.Tests/ContextLoaderAndCopilotTests.cs` (540 строк)

```csharp
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.ViewModels;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class ContextLoaderAndCopilotTests
{
    private static string ResolveWorkspaceRootWithDocs()
    {
        var bundledDocs = Path.Combine(AppContext.BaseDirectory, "Docs");
        if (Directory.Exists(bundledDocs)) return AppContext.BaseDirectory;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Docs"))) return dir.FullName;
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Папка Docs не найдена для тестов.");
    }

    private static string ResolveBoneMappingFileForTests()
    {
        var docsRoot = ResolveWorkspaceRootWithDocs();
        var candidate = Path.Combine(docsRoot, "bone_mapping.json");
        if (File.Exists(candidate)) return candidate;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var repoCandidate = Path.Combine(dir.FullName, "bone_mapping.json");
            if (File.Exists(repoCandidate)) return repoCandidate;
            dir = dir.Parent;
        }

        throw new FileNotFoundException("Файл bone_mapping.json не найден для тестов.");
    }

    [Fact]
    public void ContextLoader_LoadsAll20KnowledgeDocumentsIncluding16Skills()
    {
        var settings = new AppSettings
        {
            WorkspaceRoot = ResolveWorkspaceRootWithDocs()
        };

        var loader = new ContextLoaderService();
        loader.Reload(settings);

        Assert.Equal(20, loader.LoadedDocuments.Count);
        Assert.Equal(16, loader.LoadedDocuments.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void BuildCopilotSystemPrompt_InjectsCreativeContextAndStationSkills()
    {
        var settings = new AppSettings
        {
            WorkspaceRoot = ResolveWorkspaceRootWithDocs()
        };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var manifest = new PipelineManifest
        {
            AssetName = "VampireDwarfArmor",
            AssetType = AssetType.Clothing,
            CreativeContext = new CreativeContextState
            {
                CurrentGoal = "Сделать карлика с эльфийскими ушами",
                AppliedMorphsAndShapeKeys = ["Elf_Ears: 1.0", "Dwarf_Short: 0.7"]
            }
        };

        var prompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Unity,
            manifest,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Создай URP материал и сделай эльфийские уши",
            handoffs: [new AgentHandoffNote { FromAgent = "Blender", ToAgent = "Unity", Summary = "Экспортирован FBX" }]);

        Assert.Contains("Unity URP/HDRP", prompt);
        Assert.Contains("Сделать карлика с эльфийскими ушами", prompt);
        Assert.Contains("Blender -> Unity", prompt);
        Assert.Contains("skills/unity_humanoid_and_urp.md", prompt);
        Assert.Contains("skills/creative_proportions_fantasy.md", prompt);
    }

    [Fact]
    public void BuildCopilotSystemPrompt_AndSixSkills_IncludeSolveBioTransitionContract()
    {
        var docsRoot = ResolveWorkspaceRootWithDocs();
        var settings = new AppSettings
        {
            WorkspaceRoot = docsRoot
        };

        var loader = new ContextLoaderService();
        loader.Reload(settings);

        Assert.Equal(20, loader.LoadedDocuments.Count);
        Assert.Equal(16, loader.LoadedDocuments.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase)));

        var activeStations = new[]
        {
            CopilotContext.DAZ,
            CopilotContext.Blender,
            CopilotContext.Max3ds,
            CopilotContext.Unreal,
            CopilotContext.Unity
        };

        foreach (var station in activeStations)
        {
            var prompt = loader.BuildCopilotSystemPrompt(
                station,
                activeManifest: null,
                settings,
                isAgentLoopEnabled: true,
                latestUserPrompt: "Настрой дыхание, авто-JCM, физику одежды и жёсткий сокет оружия через solve_bio_transition");

            Assert.Contains("solve_bio_transition", prompt, StringComparison.Ordinal);
            Assert.Contains("skills/creative_animation_timeline.md", prompt, StringComparison.Ordinal);
        }

        var requiredSkills = new[]
        {
            "creative_animation_timeline.md",
            "daz_animation_and_mocap.md",
            "daz_cross_gen_clothing.md",
            "creative_proportions_fantasy.md",
            "ue5_rigging_and_materials.md",
            "unity_humanoid_and_urp.md"
        };

        foreach (var skillFile in requiredSkills)
        {
            var path = Path.Combine(docsRoot, "Docs", "skills", skillFile);
            var content = File.ReadAllText(path, Encoding.UTF8);
            Assert.Contains("solve_bio_transition", content, StringComparison.Ordinal);
            Assert.Contains("procedural_physics", content, StringComparison.Ordinal);
            Assert.Contains("auto_jcm_morphs", content, StringComparison.Ordinal);
            Assert.Contains("rigid_sockets", content, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task ExecuteAgentToolJsonAsync_InterceptsSolveBioTransitionAcrossStations()
    {
        var docsRoot = ResolveWorkspaceRootWithDocs();
        var mappingPath = ResolveBoneMappingFileForTests();
        var logs = new List<string>();
        var cliErrors = new List<string>();

        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var receivedActions = new List<string>();
        var appliedPayloads = new List<string>();

        using var serverCts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var serverTask = Task.Run(async () =>
        {
            for (var i = 0; i < 4 && !serverCts.IsCancellationRequested; i++)
            {
                using var client = await listener.AcceptTcpClientAsync(serverCts.Token);
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
                var line = await reader.ReadLineAsync(serverCts.Token);
                if (string.IsNullOrWhiteSpace(line)) continue;

                using var doc = JsonDocument.Parse(line);
                var action = doc.RootElement.TryGetProperty("action", out var aProp) ? aProp.GetString() ?? string.Empty : string.Empty;
                receivedActions.Add(action);

                string responseJson;
                if (action == "capture_scene_pose_hierarchy")
                {
                    var isUnity = i >= 2;
                    if (isUnity)
                    {
                        responseJson = JsonSerializer.Serialize(new
                        {
                            ok = true,
                            output = "Captured Unity scene",
                            error = "",
                            data = new
                            {
                                active_station = "Unity",
                                skeleton_type = "UnityHumanoid",
                                archetype = "humanoid",
                                armature_name = "HeroUnityRig",
                                bones = new[]
                                {
                                    new
                                    {
                                        name = "Hips",
                                        parent_name = (string?)null,
                                        world_position = new { x = 0.0, y = 0.95, z = 0.0 },
                                        world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        local_position = new { x = 0.0, y = 0.95, z = 0.0 },
                                        local_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        scale = new { x = 1.0, y = 1.0, z = 1.0 },
                                        calibrated_length_cm = 0.0
                                    },
                                    new
                                    {
                                        name = "RightHand",
                                        parent_name = (string?)"Hips",
                                        world_position = new { x = 0.35, y = 1.25, z = 0.0 },
                                        world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        local_position = new { x = 0.35, y = 0.30, z = 0.0 },
                                        local_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        scale = new { x = 1.0, y = 1.0, z = 1.0 },
                                        calibrated_length_cm = 25.0
                                    }
                                },
                                prop_nodes = new[]
                                {
                                    new
                                    {
                                        name = "Weapon_Right",
                                        parent_name = "Hips",
                                        world_position = new { x = 0.38, y = 1.25, z = 0.10 },
                                        world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        scale = new { x = 1.0, y = 1.0, z = 1.0 }
                                    }
                                }
                            }
                        });
                    }
                    else
                    {
                        responseJson = JsonSerializer.Serialize(new
                        {
                            ok = true,
                            output = "Captured Blender scene",
                            error = "",
                            data = new
                            {
                                active_station = "Blender",
                                skeleton_type = "Genesis8Female",
                                archetype = "humanoid",
                                armature_name = "Genesis8Rig",
                                bones = new[]
                                {
                                    new
                                    {
                                        name = "pelvis",
                                        parent_name = (string?)null,
                                        world_position = new { x = 0.0, y = 0.0, z = 95.0 },
                                        world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        local_position = new { x = 0.0, y = 0.0, z = 95.0 },
                                        local_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        scale = new { x = 1.0, y = 1.0, z = 1.0 },
                                        calibrated_length_cm = 0.0
                                    },
                                    new
                                    {
                                        name = "hand_r",
                                        parent_name = (string?)"pelvis",
                                        world_position = new { x = 35.0, y = 0.0, z = 125.0 },
                                        world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        local_position = new { x = 35.0, y = 0.0, z = 30.0 },
                                        local_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        scale = new { x = 1.0, y = 1.0, z = 1.0 },
                                        calibrated_length_cm = 25.0
                                    }
                                },
                                prop_nodes = new[]
                                {
                                    new
                                    {
                                        name = "Weapon_Right",
                                        parent_name = "pelvis",
                                        world_position = new { x = 38.0, y = -8.0, z = 125.0 },
                                        world_rotation = new { x = 0.0, y = 0.0, z = 0.0, w = 1.0 },
                                        scale = new { x = 1.0, y = 1.0, z = 1.0 }
                                    }
                                }
                            }
                        });
                    }
                }
                else
                {
                    appliedPayloads.Add(line);
                    responseJson = JsonSerializer.Serialize(new
                    {
                        ok = true,
                        output = $"Applied {action}",
                        error = ""
                    });
                }

                var respBytes = Encoding.UTF8.GetBytes(responseJson + "\n");
                await stream.WriteAsync(respBytes, serverCts.Token);
                await stream.FlushAsync(serverCts.Token);
            }
        }, serverCts.Token);

        try
        {
            var settings = new AppSettings
            {
                WorkspaceRoot = docsRoot,
                BoneMappingFilePath = mappingPath,
                PreferBlenderHeadless = false,
                BlenderExePath = string.Empty,
                BlenderLivePort = port,
                UnityLivePort = port,
                UnloadModelBeforeHeavy3DStep = false,
                AutoYieldTo3DEditor = false
            };

            var processRunner = new ProcessRunnerService();
            using var localAi = new LocalAiService(processRunner);
            var vm = new AiCopilotViewModel(
                () => settings,
                () => null,
                () => null,
                () => new DraftAssetSnapshot("HeroAsset", AssetType.Character, TransferDirection.ToModKit, SkeletonType.Genesis8Female, SkeletonType.InzoiBase, string.Empty, string.Empty),
                localAi,
                processRunner,
                msg => logs.Add(msg),
                err => cliErrors.Add(err));

            const string agentToolReply = """
            ```agent_tool
            {
              "action": "solve_bio_transition",
              "archetype": "humanoid",
              "fps": 30,
              "start_frame": 0,
              "end_frame": 12,
              "easing": "ease_in_out_back",
              "calibrate_morphed_bone_lengths": true,
              "ik_limbs": { "floor_level": 0.0, "locked_effectors": [] },
              "auto_jcm_morphs": { "enabled": true, "include_clothing_meshes": true },
              "procedural_physics": { "breathing": { "enabled": true } },
              "rigid_sockets": [
                { "prop_node": "Weapon_Right", "attach_bone": "hand_r", "maintain_initial_offset": true }
              ]
            }
            ```
            """;

            var blenderResult = await vm.ExecuteAgentToolJsonAsync(CopilotContext.Blender, agentToolReply, settings);
            Assert.False(blenderResult.StopLoop);
            Assert.Contains("[РЕЗУЛЬТАТ solve_bio_transition OK]", blenderResult.Observation, StringComparison.Ordinal);
            Assert.Contains("Кадров=13", blenderResult.Observation, StringComparison.Ordinal);
            Assert.Contains("Сокетов=1", blenderResult.Observation, StringComparison.Ordinal);

            const string unityJsonFallback = """
            ```json
            {
              "action": "solve_bio_transition",
              "archetype": "humanoid",
              "fps": 30,
              "start_frame": 0,
              "end_frame": 8,
              "ik_limbs": { "floor_level": 0.0, "locked_effectors": [] },
              "rigid_sockets": [
                { "prop_node": "Weapon_Right", "attach_bone": "RightHand", "maintain_initial_offset": true }
              ]
            }
            ```
            """;

            var unityResult = await vm.ExecuteAgentToolJsonAsync(CopilotContext.Unity, unityJsonFallback, settings);
            Assert.False(unityResult.StopLoop);
            Assert.Contains("[РЕЗУЛЬТАТ solve_bio_transition OK]", unityResult.Observation, StringComparison.Ordinal);
            Assert.Contains("Unity", unityResult.Observation, StringComparison.Ordinal);
            Assert.Contains("Кадров=9", unityResult.Observation, StringComparison.Ordinal);

            var modKitResult = await vm.ExecuteAgentToolJsonAsync(CopilotContext.ModKit, agentToolReply, settings);
            Assert.Contains("[ОШИБКА solve_bio_transition]", modKitResult.Observation, StringComparison.Ordinal);

            await serverTask;
            Assert.Equal(4, receivedActions.Count);
            Assert.Equal("capture_scene_pose_hierarchy", receivedActions[0]);
            Assert.Equal("apply_baked_animation", receivedActions[1]);
            Assert.Equal("capture_scene_pose_hierarchy", receivedActions[2]);
            Assert.Equal("apply_baked_animation", receivedActions[3]);
            Assert.Equal(2, appliedPayloads.Count);
            Assert.Contains("\"Weapon_Right\"", appliedPayloads[0], StringComparison.Ordinal);
            Assert.Contains("\"Weapon_Right\"", appliedPayloads[1], StringComparison.Ordinal);
            Assert.Empty(cliErrors);
        }
        finally
        {
            serverCts.Cancel();
            listener.Stop();
        }
    }

    [Fact]
    public void ParseMessageSegments_InfersEditorTargetsAndSkipsAgentToolFence()
    {
        var markdown = """
                       Сначала выполним шаг агента:
                       ```agent_tool
                       {"tool":"inspect_scene"}
                       ```
                       Вот готовый скрипт Blender:
                       ```python
                       import bpy
                       bpy.ops.object.select_all(action='SELECT')
                       ```
                       И скрипт для Unity:
                       ```csharp
                       using UnityEditor;
                       public class TestImport {}
                       ```
                       """;

        var segments = AiCopilotViewModel.ParseMessageSegments(markdown, CopilotContext.General);

        var codeBlocks = segments.Where(s => s.IsCode).Select(s => s.CodeBlock!).ToList();
        Assert.Equal(2, codeBlocks.Count);
        Assert.Equal(NodeType.Blender, codeBlocks[0].TargetTool);
        Assert.Equal(NodeType.Unity, codeBlocks[1].TargetTool);
        Assert.DoesNotContain(segments, s => (s.Text ?? string.Empty).Contains("inspect_scene", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(-5, 14)]
    [InlineData(0, 14)]
    [InlineData(1, 5)]
    [InlineData(5, 5)]
    [InlineData(14, 14)]
    [InlineData(22, 22)]
    [InlineData(30, 30)]
    [InlineData(99, 30)]
    public void NormalizeCopilotAgentSteps_ClampsOutOfRangeValues(int rawSteps, int expectedSteps)
    {
        Assert.Equal(expectedSteps, AppSettings.NormalizeCopilotAgentSteps(rawSteps));
    }

    [Fact]
    public void AppSettings_SaveAndLoad_ClampsMaxCopilotAgentStepsAndUsesDefaultWhenMissing()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"U3DH_SettingsTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var settingsPath = Path.Combine(tempDir, "settings.json");

            var defaults = new AppSettings();
            Assert.Equal(AppSettings.DefaultMaxCopilotAgentSteps, defaults.MaxCopilotAgentSteps);

            defaults.MaxCopilotAgentSteps = 99;
            defaults.Save(settingsPath);

            var reloaded = AppSettings.Load(settingsPath);
            Assert.Equal(AppSettings.MaxCopilotAgentStepsLimit, reloaded.MaxCopilotAgentSteps);

            File.WriteAllText(settingsPath, """{"MaxCopilotAgentSteps": 2}""");
            var tooLow = AppSettings.Load(settingsPath);
            Assert.Equal(AppSettings.MinCopilotAgentSteps, tooLow.MaxCopilotAgentSteps);

            File.WriteAllText(settingsPath, """{"LocalAiBaseUrl": "http://localhost:1234/v1"}""");
            var missingField = AppSettings.Load(settingsPath);
            Assert.Equal(AppSettings.DefaultMaxCopilotAgentSteps, missingField.MaxCopilotAgentSteps);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void BuildAgentToolSignature_IgnoresWhitespaceAndPropertyOrder()
    {
        var sigA = AiCopilotViewModel.BuildAgentToolSignature(
            "set_morphs",
            """{ "tool": "set_morphs", "target": "Genesis8Female", "morphs": { "WaistWidth": 0.4, "EarPointed": 1.0 } }""");

        var sigB = AiCopilotViewModel.BuildAgentToolSignature(
            "SET_MORPHS",
            """{"morphs":{"EarPointed":1.0,"WaistWidth":0.4},"target":"Genesis8Female","tool":"SET_MORPHS"}""");

        var sigDifferent = AiCopilotViewModel.BuildAgentToolSignature(
            "set_morphs",
            """{"tool":"set_morphs","target":"Genesis8Female","morphs":{"EarPointed":0.5,"WaistWidth":0.4}}""");

        Assert.Equal(sigA, sigB);
        Assert.NotEqual(sigA, sigDifferent);
    }

    [Fact]
    public void EvaluateConsecutiveToolCall_DetectsRepeatAndBreaksOnThirdConsecutiveCall()
    {
        var first = AiCopilotViewModel.EvaluateConsecutiveToolCall(
            "inspect_scene",
            """{"tool":"inspect_scene"}""",
            previousSignature: null,
            previousRepeatCount: 0);
        Assert.False(first.IsDuplicateLoop);
        Assert.False(first.ShouldBreakLoop);
        Assert.Equal(1, first.RepeatCount);

        var second = AiCopilotViewModel.EvaluateConsecutiveToolCall(
            "inspect_scene",
            "{ \n \"tool\" : \"INSPECT_SCENE\" \n}",
            first.Signature,
            first.RepeatCount);
        Assert.True(second.IsDuplicateLoop);
        Assert.False(second.ShouldBreakLoop);
        Assert.Equal(2, second.RepeatCount);

        var third = AiCopilotViewModel.EvaluateConsecutiveToolCall(
            "inspect_scene",
            """{"tool":"inspect_scene"}""",
            second.Signature,
            second.RepeatCount);
        Assert.True(third.IsDuplicateLoop);
        Assert.True(third.ShouldBreakLoop);
        Assert.Equal(3, third.RepeatCount);

        var changed = AiCopilotViewModel.EvaluateConsecutiveToolCall(
            "search_morphs",
            """{"tool":"search_morphs","query":"ears"}""",
            third.Signature,
            third.RepeatCount);
        Assert.False(changed.IsDuplicateLoop);
        Assert.False(changed.ShouldBreakLoop);
        Assert.Equal(1, changed.RepeatCount);
    }
}
```

### `Universal3DHub/Universal3DHub/Services/AnimationSolverService.cs` (2102 строк)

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

        // Precompute procedural node groups & rigid socket rest offsets (M_local = M_prop0 * Inverse(M_parent0))
        var anatomyChains = ResolveProceduralAnatomyNodes(mappingDoc, skeleton, canonicalNodes, restParentMap);
        var physicsNodes = ResolvePhysicsNodeGroups(mappingDoc, skeleton, canonicalNodes, restParentMap);
        var physicsSim = new ProceduralPhysicsState();
        var socketRestLocalMatrices = ComputeRigidSocketRestMatrices(
            request.RigidSockets,
            startHierarchy,
            canonicalNodes,
            mappingDoc,
            skeleton);

        var sceneMorphNames = startHierarchy.MorphTargets
            .Where(m => request.AutoJcmMorphs.IncludeClothingMeshes || !m.IsClothingMesh)
            .Select(m => m.MorphName)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var jcmRules = BoneMappingService.ResolvePoseDrivenJcmRules(mappingDoc, skeleton);
        var prevDriverWorldPos = Vector3.Zero;
        var prevDriverWorldVel = Vector3.Zero;
        var hasPrevDriver = false;
        var dtSec = 1f / fps;

        for (var frame = startFrame; frame <= endFrame; frame++)
        {
            var rawT = startFrame == endFrame ? 1f : (float)(frame - startFrame) / totalSpanFrames;
            var elapsedSec = (float)(frame - startFrame) / fps;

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

            // Pass 5 (T-022): Procedural Anatomy (tail_wave / naga floor guard + wing_flap)
            if (request.ProceduralAnatomy.TailWave.Enabled || request.ProceduralAnatomy.WingFlap.Enabled)
            {
                SolveProceduralAnatomyInPlace(
                    request.ProceduralAnatomy,
                    anatomyChains,
                    elapsedSec,
                    floorLevelCm,
                    orderedNames,
                    restParentMap,
                    restLocalOffsets,
                    frameLocalPos,
                    frameLocalRot,
                    frameWorldPos,
                    frameWorldRot);
            }

            // Pass 6 (T-022): Procedural Physics (breathing, pectorals, hair, clothing + min_inward_angle_deg, jewelry)
            var frameMorphs = new Dictionary<string, float>(StringComparer.Ordinal);
            var driverPos = ResolveDriverWorldPos(canonicalSpineChain, frameWorldPos, orderedNames);
            var driverAccel = ComputeDriverAcceleration(driverPos, dtSec, ref prevDriverWorldPos, ref prevDriverWorldVel, ref hasPrevDriver);

            ApplyProceduralPhysicsInPlace(
                request.ProceduralPhysics,
                physicsNodes,
                physicsSim,
                elapsedSec,
                dtSec,
                driverAccel,
                orderedNames,
                restParentMap,
                restLocalOffsets,
                frameLocalPos,
                frameLocalRot,
                frameWorldPos,
                frameWorldRot,
                frameMorphs);

            // Pass 7 (T-022): Pose-Driven JCM Morphs (body + clothing meshes)
            if (request.AutoJcmMorphs.Enabled)
            {
                SolvePoseDrivenMorphsIntoFrame(
                    request.AutoJcmMorphs,
                    jcmRules,
                    skeleton,
                    frameLocalRot,
                    sceneMorphNames,
                    startHierarchy.MorphTargets,
                    frameMorphs);
            }

            // Pass 8 (T-022): Rigid Prop Sockets
            var framePropsCanonical = SolveRigidSocketsForFrame(
                request.RigidSockets,
                socketRestLocalMatrices,
                frameWorldPos,
                frameWorldRot,
                mappingDoc,
                skeleton,
                orderedNames);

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

            foreach (var (propName, propWorld) in framePropsCanonical)
            {
                var outPropLocalPos = BoneMappingService.ConvertPositionCanonicalToStation(propWorld.LocalPosition, station);
                var outPropLocalRot = BoneMappingService.ConvertRotationCanonicalToStation(propWorld.LocalRotation, station);
                var outPropWorldPos = BoneMappingService.ConvertPositionCanonicalToStation(propWorld.WorldPosition, station);
                var outPropWorldRot = BoneMappingService.ConvertRotationCanonicalToStation(propWorld.WorldRotation, station);

                bakedFrame.Props[propName] = new BakedBoneTransform
                {
                    LocalPosition = SolverVec3.FromVector3(outPropLocalPos),
                    LocalRotation = SolverQuat.FromQuaternion(outPropLocalRot),
                    RotationEulerDeg = SolverVec3.FromVector3(QuaternionToEulerDeg(outPropWorldRot)),
                    WorldPosition = SolverVec3.FromVector3(outPropWorldPos),
                    WorldRotation = SolverQuat.FromQuaternion(outPropWorldRot)
                };
            }

            foreach (var (morphName, morphValue) in frameMorphs)
            {
                bakedFrame.Morphs[morphName] = float.IsFinite(morphValue) ? morphValue : 0f;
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

    public static float EvaluateSmoothStepJcm(double angleDeg, double minAngleDeg, double maxAngleDeg)
    {
        if (!double.IsFinite(angleDeg) || !double.IsFinite(minAngleDeg) || !double.IsFinite(maxAngleDeg))
        {
            return 0f;
        }

        var span = maxAngleDeg - minAngleDeg;
        if (Math.Abs(span) < 1e-5)
        {
            return angleDeg >= maxAngleDeg ? 1f : 0f;
        }

        var t = (float)Math.Clamp((angleDeg - minAngleDeg) / span, 0.0, 1.0);
        return t * t * (3f - 2f * t);
    }

    public static IReadOnlyDictionary<string, float> SolvePoseDrivenMorphs(
        IReadOnlyList<PoseDrivenJcmRule> rules,
        SkeletonType skeleton,
        IReadOnlyDictionary<string, Quaternion> localBoneRotations,
        AutoJcmMorphsSettings settings,
        IReadOnlyList<SceneMorphTarget>? sceneMorphTargets = null)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(localBoneRotations);
        ArgumentNullException.ThrowIfNull(settings);

        var output = new Dictionary<string, float>(StringComparer.Ordinal);
        if (!settings.Enabled)
        {
            return output;
        }

        var sceneNames = sceneMorphTargets?
            .Where(m => settings.IncludeClothingMeshes || !m.IsClothingMesh)
            .Select(m => m.MorphName)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        SolvePoseDrivenMorphsIntoFrame(
            settings,
            rules,
            skeleton,
            localBoneRotations,
            sceneNames,
            sceneMorphTargets,
            output);

        return output;
    }

    public static Matrix4x4 ComputeRigidSocketLocalOffset(
        Matrix4x4 parentWorldMatrix,
        Matrix4x4 propWorldMatrix,
        bool maintainInitialOffset = true)
    {
        if (!maintainInitialOffset)
        {
            return Matrix4x4.Identity;
        }

        return Matrix4x4.Invert(parentWorldMatrix, out var invParent)
            ? propWorldMatrix * invParent
            : Matrix4x4.Identity;
    }

    public static Matrix4x4 SolveRigidSocketWorldMatrix(Matrix4x4 parentWorldMatrix, Matrix4x4 socketLocalOffset) =>
        socketLocalOffset * parentWorldMatrix;

    public BakedAnimationTrack ConvertTrackForStation(
        BakedAnimationTrack sourceTrack,
        NodeType targetStation,
        BoneMappingDocument mappingDoc,
        SkeletonType? targetSkeleton = null,
        AppSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(sourceTrack);
        ArgumentNullException.ThrowIfNull(mappingDoc);

        var dstSkeleton = targetSkeleton ?? sourceTrack.SkeletonType;
        var srcSpace = BoneMappingService.GetStationSpace(sourceTrack.Station);
        var dstSpace = BoneMappingService.GetStationSpace(targetStation);
        var lengthScaleRatio = srcSpace.ScaleFromCm > 0 ? (float)(dstSpace.ScaleFromCm / srcSpace.ScaleFromCm) : 1f;

        var converted = new BakedAnimationTrack
        {
            Station = targetStation,
            SkeletonType = dstSkeleton,
            Fps = sourceTrack.Fps,
            StartFrame = sourceTrack.StartFrame,
            EndFrame = sourceTrack.EndFrame,
            UnitScaleFromCm = dstSpace.ScaleFromCm,
            RotationFormat = targetStation switch
            {
                NodeType.DAZ => "EulerZXY",
                NodeType.Max3ds or NodeType.Unreal => "EulerXYZ",
                _ => "Quaternion"
            },
            SolveTimeMs = sourceTrack.SolveTimeMs,
            Warnings = [.. sourceTrack.Warnings]
        };

        foreach (var (boneName, lengthCm) in sourceTrack.CalibratedBoneLengthsCm)
        {
            var outBoneName = MapTrackBoneName(boneName, sourceTrack.SkeletonType, dstSkeleton, mappingDoc, settings, targetStation);
            converted.CalibratedBoneLengthsCm[outBoneName] = lengthCm * lengthScaleRatio;
        }

        foreach (var srcFrame in sourceTrack.Frames)
        {
            var dstFrame = new BakedAnimationFrame
            {
                Frame = srcFrame.Frame,
                Morphs = new Dictionary<string, float>(srcFrame.Morphs, StringComparer.Ordinal)
            };

            foreach (var (boneName, xf) in srcFrame.Bones)
            {
                var outBoneName = MapTrackBoneName(boneName, sourceTrack.SkeletonType, dstSkeleton, mappingDoc, settings, targetStation);
                dstFrame.Bones[outBoneName] = ConvertTransformBetweenStations(xf, sourceTrack.Station, targetStation);
            }

            foreach (var (propName, propXf) in srcFrame.Props)
            {
                dstFrame.Props[propName] = ConvertTransformBetweenStations(propXf, sourceTrack.Station, targetStation);
            }

            converted.Frames.Add(dstFrame);
        }

        return converted;
    }

    private string MapTrackBoneName(
        string sourceBoneName,
        SkeletonType sourceSkeleton,
        SkeletonType targetSkeleton,
        BoneMappingDocument doc,
        AppSettings? settings,
        NodeType targetStation)
    {
        if (sourceSkeleton == targetSkeleton)
        {
            return sourceBoneName;
        }

        var canonical = _mappingService.MapBoneStationToCanonical(doc, sourceBoneName, sourceSkeleton, settings);
        return _mappingService.MapBoneCanonicalToStation(doc, canonical, targetSkeleton, settings, targetStation);
    }

    private static BakedBoneTransform ConvertTransformBetweenStations(
        BakedBoneTransform src,
        NodeType sourceStation,
        NodeType targetStation)
    {
        if (sourceStation == targetStation)
        {
            return new BakedBoneTransform
            {
                LocalPosition = new SolverVec3(src.LocalPosition.X, src.LocalPosition.Y, src.LocalPosition.Z),
                LocalRotation = new SolverQuat(src.LocalRotation.X, src.LocalRotation.Y, src.LocalRotation.Z, src.LocalRotation.W),
                RotationEulerDeg = new SolverVec3(src.RotationEulerDeg.X, src.RotationEulerDeg.Y, src.RotationEulerDeg.Z),
                WorldPosition = new SolverVec3(src.WorldPosition.X, src.WorldPosition.Y, src.WorldPosition.Z),
                WorldRotation = new SolverQuat(src.WorldRotation.X, src.WorldRotation.Y, src.WorldRotation.Z, src.WorldRotation.W)
            };
        }

        var canLocalPos = BoneMappingService.ConvertPositionStationToCanonical(src.LocalPosition.ToVector3(), sourceStation);
        var canLocalRot = BoneMappingService.ConvertRotationStationToCanonical(src.LocalRotation.ToQuaternion(), sourceStation);
        var canWorldPos = BoneMappingService.ConvertPositionStationToCanonical(src.WorldPosition.ToVector3(), sourceStation);
        var canWorldRot = BoneMappingService.ConvertRotationStationToCanonical(src.WorldRotation.ToQuaternion(), sourceStation);

        var dstLocalPos = BoneMappingService.ConvertPositionCanonicalToStation(canLocalPos, targetStation);
        var dstLocalRot = BoneMappingService.ConvertRotationCanonicalToStation(canLocalRot, targetStation);
        var dstWorldPos = BoneMappingService.ConvertPositionCanonicalToStation(canWorldPos, targetStation);
        var dstWorldRot = BoneMappingService.ConvertRotationCanonicalToStation(canWorldRot, targetStation);

        return new BakedBoneTransform
        {
            LocalPosition = SolverVec3.FromVector3(dstLocalPos),
            LocalRotation = SolverQuat.FromQuaternion(dstLocalRot),
            RotationEulerDeg = SolverVec3.FromVector3(QuaternionToEulerDeg(dstLocalRot)),
            WorldPosition = SolverVec3.FromVector3(dstWorldPos),
            WorldRotation = SolverQuat.FromQuaternion(dstWorldRot)
        };
    }

    private static void SolvePoseDrivenMorphsIntoFrame(
        AutoJcmMorphsSettings settings,
        IReadOnlyList<PoseDrivenJcmRule> rules,
        SkeletonType skeleton,
        IReadOnlyDictionary<string, Quaternion> frameLocalRot,
        IReadOnlyList<string>? sceneMorphNames,
        IReadOnlyList<SceneMorphTarget>? sceneMorphTargets,
        Dictionary<string, float> frameMorphs)
    {
        var multiplier = (float)Math.Clamp(settings.StrengthMultiplier, 0.0, 2.0);
        var existingMorphSet = sceneMorphTargets is { Count: > 0 }
            ? sceneMorphTargets.Select(m => m.MorphName).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : null;

        foreach (var rule in rules)
        {
            if (!TryGetBoneLocalRotationForRule(rule, frameLocalRot, out var localRot))
            {
                continue;
            }

            var euler = QuaternionToEulerDeg(localRot);
            var rawAngle = rule.Axis.Trim().ToUpperInvariant() switch
            {
                "Y" => euler.Y,
                "Z" => euler.Z,
                _ => euler.X
            };

            // Measure angular magnitude if rule expects positive bend range and rig bends negative along same axis
            var effectiveAngle = rule.MinAngleDeg >= 0 && rule.MaxAngleDeg > 0
                ? MathF.Abs(rawAngle)
                : rawAngle;

            var weight = EvaluateSmoothStepJcm(effectiveAngle, rule.MinAngleDeg, rule.MaxAngleDeg) * multiplier;
            if (weight <= 1e-4f)
            {
                continue;
            }

            var candidates = BoneMappingService.ResolveMorphCandidatesForRule(rule, skeleton, sceneMorphNames);
            if (candidates.Count == 0)
            {
                continue;
            }

            if (existingMorphSet is not null)
            {
                var matchedAnyInScene = false;
                foreach (var candidate in candidates)
                {
                    if (existingMorphSet.Contains(candidate))
                    {
                        var cur = frameMorphs.TryGetValue(candidate, out var prev) ? prev : 0f;
                        frameMorphs[candidate] = MathF.Max(cur, Math.Clamp(weight, 0f, 1.5f));
                        matchedAnyInScene = true;
                    }
                }
                if (matchedAnyInScene)
                {
                    continue;
                }
            }

            // Default primary body JCM target when scene morph list is implicit
            var primaryMorph = candidates[0];
            var existing = frameMorphs.TryGetValue(primaryMorph, out var prevPrimary) ? prevPrimary : 0f;
            frameMorphs[primaryMorph] = MathF.Max(existing, Math.Clamp(weight, 0f, 1.5f));
        }
    }

    private static bool TryGetBoneLocalRotationForRule(
        PoseDrivenJcmRule rule,
        IReadOnlyDictionary<string, Quaternion> frameLocalRot,
        out Quaternion localRot)
    {
        if (!string.IsNullOrWhiteSpace(rule.BoneLocal) && frameLocalRot.TryGetValue(rule.BoneLocal, out localRot))
        {
            return true;
        }
        if (!string.IsNullOrWhiteSpace(rule.BoneCanonical) && frameLocalRot.TryGetValue(rule.BoneCanonical, out localRot))
        {
            return true;
        }
        localRot = Quaternion.Identity;
        return false;
    }

    private static ProceduralAnatomyGroups ResolveProceduralAnatomyNodes(
        BoneMappingDocument doc,
        SkeletonType skeleton,
        IReadOnlyDictionary<string, CanonicalBoneState> sceneNodes,
        IReadOnlyDictionary<string, string?> parentMap)
    {
        var chains = BoneMappingService.ResolveKinematicChains(doc, skeleton);
        var tailBones = OrderChainNodes(
            sceneNodes.Keys.Where(b => BoneMappingService.MatchesChainPattern(b, chains.TailChains)),
            parentMap);
        var wingBones = OrderChainNodes(
            sceneNodes.Keys.Where(b => BoneMappingService.MatchesChainPattern(b, chains.WingChains)),
            parentMap);

        return new ProceduralAnatomyGroups(tailBones, wingBones);
    }

    private static List<ChainMember> OrderChainNodes(
        IEnumerable<string> matchedBones,
        IReadOnlyDictionary<string, string?> parentMap)
    {
        var set = new HashSet<string>(matchedBones, StringComparer.OrdinalIgnoreCase);
        var depthMemo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        int ComputeChainDepth(string name)
        {
            if (depthMemo.TryGetValue(name, out var cached)) return cached;
            var d = 0;
            if (parentMap.TryGetValue(name, out var p) && !string.IsNullOrWhiteSpace(p) && set.Contains(p))
            {
                d = 1 + ComputeChainDepth(p);
            }
            depthMemo[name] = d;
            return d;
        }

        return set
            .Select(name => new ChainMember(name, ComputeChainDepth(name)))
            .OrderBy(m => m.ChainDepth)
            .ThenBy(m => m.BoneName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static void SolveProceduralAnatomyInPlace(
        ProceduralAnatomySettings settings,
        ProceduralAnatomyGroups groups,
        float elapsedSec,
        float floorLevelCm,
        IReadOnlyList<string> orderedNames,
        IReadOnlyDictionary<string, string?> parentMap,
        IReadOnlyDictionary<string, Vector3> restLocalOffsets,
        Dictionary<string, Vector3> frameLocalPos,
        Dictionary<string, Quaternion> frameLocalRot,
        Dictionary<string, Vector3> frameWorldPos,
        Dictionary<string, Quaternion> frameWorldRot)
    {
        var modified = false;

        if (settings.TailWave.Enabled && groups.TailChain.Count > 0)
        {
            var freq = (float)Math.Clamp(settings.TailWave.FrequencyHz, 0.05, 10.0);
            var ampRad = (float)(Math.Clamp(settings.TailWave.AmplitudeDeg, 0.0, 90.0) * (Math.PI / 180.0));
            const float phaseStepRad = 0.52f;

            foreach (var member in groups.TailChain)
            {
                var phase = 2f * MathF.PI * freq * elapsedSec - member.ChainDepth * phaseStepRad;
                var yawRad = ampRad * MathF.Sin(phase);
                var waveRot = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yawRad);
                frameLocalRot[member.BoneName] = SafeNormalize(frameLocalRot[member.BoneName] * waveRot);
                modified = true;
            }
        }

        if (settings.WingFlap.Enabled && groups.WingChain.Count > 0)
        {
            var freq = (float)Math.Clamp(settings.WingFlap.FrequencyHz, 0.05, 10.0);
            var ampRad = (float)(Math.Clamp(settings.WingFlap.AmplitudeDeg, 0.0, 90.0) * (Math.PI / 180.0));
            var featherDelayRad = (float)(settings.WingFlap.FeatherPhaseDelay * 2.0 * Math.PI);

            foreach (var member in groups.WingChain)
            {
                var isRight = member.BoneName.Contains("_r", StringComparison.OrdinalIgnoreCase)
                    || member.BoneName.StartsWith("rWing", StringComparison.OrdinalIgnoreCase)
                    || member.BoneName.Contains("Wing_R", StringComparison.OrdinalIgnoreCase);
                var sideSign = isRight ? -1f : 1f;

                var phase = 2f * MathF.PI * freq * elapsedSec - member.ChainDepth * featherDelayRad;
                var flapRoll = sideSign * ampRad * MathF.Sin(phase);
                var sweepPitch = sideSign * ampRad * 0.22f * MathF.Cos(phase);

                var wingRot = Quaternion.CreateFromAxisAngle(Vector3.UnitY, flapRoll)
                    * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, sweepPitch);
                frameLocalRot[member.BoneName] = SafeNormalize(frameLocalRot[member.BoneName] * wingRot);
                modified = true;
            }
        }

        if (!modified)
        {
            return;
        }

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

        // Floor collision protection for tails/nagas
        if (settings.TailWave.Enabled && settings.TailWave.KeepAboveFloor && groups.TailChain.Count > 0)
        {
            var anyFloorClamped = false;
            foreach (var member in groups.TailChain)
            {
                if (!frameWorldPos.TryGetValue(member.BoneName, out var pos) || pos.Z >= floorLevelCm)
                {
                    continue;
                }

                if (parentMap.TryGetValue(member.BoneName, out var pName)
                    && !string.IsNullOrWhiteSpace(pName)
                    && frameWorldPos.TryGetValue(pName, out var parentPos))
                {
                    var deficit = floorLevelCm - pos.Z;
                    var segLen = MathF.Max(1f, Vector3.Distance(parentPos, pos));
                    var liftAngle = MathF.Asin(Math.Clamp(deficit / segLen, 0f, 1f)) + 0.02f;
                    var currentDir = NormalizeOrDefault(pos - parentPos, Vector3.UnitY);
                    var liftedDir = NormalizeOrDefault(new Vector3(currentDir.X, currentDir.Y, MathF.Max(0.05f, MathF.Sin(liftAngle))), Vector3.UnitZ);
                    var liftDelta = RotationBetweenVectors(currentDir, liftedDir);

                    var newParentWorld = SafeNormalize(liftDelta * frameWorldRot[pName]);
                    var grandParentWorld = GetParentWorldRotation(pName, parentMap, frameWorldRot);
                    frameLocalRot[pName] = SafeNormalize(Quaternion.Inverse(grandParentWorld) * newParentWorld);
                    anyFloorClamped = true;

                    RecomputeWorldTransforms(
                        orderedNames,
                        parentMap,
                        restLocalOffsets,
                        frameLocalPos,
                        frameLocalRot,
                        out updatedPos,
                        out updatedRot);
                    foreach (var name in orderedNames)
                    {
                        frameWorldPos[name] = updatedPos[name];
                        frameWorldRot[name] = updatedRot[name];
                    }
                }
            }

            if (anyFloorClamped)
            {
                foreach (var member in groups.TailChain)
                {
                    if (frameWorldPos.TryGetValue(member.BoneName, out var wp) && wp.Z < floorLevelCm)
                    {
                        wp.Z = floorLevelCm;
                        frameWorldPos[member.BoneName] = wp;
                    }
                }
            }
        }
    }

    private PhysicsNodeGroups ResolvePhysicsNodeGroups(
        BoneMappingDocument doc,
        SkeletonType skeleton,
        IReadOnlyDictionary<string, CanonicalBoneState> sceneNodes,
        IReadOnlyDictionary<string, string?> parentMap)
    {
        var spec = BoneMappingService.ResolveSecondaryPhysicsNodes(doc, skeleton);

        List<string> MapBones(IEnumerable<string> candidates)
        {
            var found = new List<string>();
            foreach (var c in candidates)
            {
                if (sceneNodes.ContainsKey(c)) found.Add(c);
                else
                {
                    var mapped = _mappingService.MapBoneCanonicalToStation(doc, c, skeleton);
                    if (!string.IsNullOrWhiteSpace(mapped) && sceneNodes.ContainsKey(mapped)) found.Add(mapped);
                }
            }
            return found.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        var pectorals = MapBones(spec.Pectorals);
        var breathingBones = MapBones(spec.BreathingBones);
        var hair = OrderChainNodes(sceneNodes.Keys.Where(b => BoneMappingService.MatchesChainPattern(b, spec.HairBones)), parentMap);
        var cloth = OrderChainNodes(sceneNodes.Keys.Where(b => BoneMappingService.MatchesChainPattern(b, spec.ClothBones)), parentMap);
        var jewelry = OrderChainNodes(sceneNodes.Keys.Where(b => BoneMappingService.MatchesChainPattern(b, spec.JewelryPendulums)), parentMap);

        return new PhysicsNodeGroups(pectorals, breathingBones, spec.BreathingMorphs, hair, cloth, jewelry);
    }

    private static Vector3 ResolveDriverWorldPos(
        IReadOnlyList<string> spineChain,
        IReadOnlyDictionary<string, Vector3> frameWorldPos,
        IReadOnlyList<string> orderedNames)
    {
        if (spineChain.Count > 0)
        {
            var chestKey = spineChain[^1];
            if (frameWorldPos.TryGetValue(chestKey, out var chestPos)) return chestPos;
            if (frameWorldPos.TryGetValue(spineChain[0], out var rootPos)) return rootPos;
        }
        return orderedNames.Count > 0 && frameWorldPos.TryGetValue(orderedNames[0], out var firstPos)
            ? firstPos
            : Vector3.Zero;
    }

    private static Vector3 ComputeDriverAcceleration(
        Vector3 currentPos,
        float dt,
        ref Vector3 prevPos,
        ref Vector3 prevVel,
        ref bool hasPrev)
    {
        if (!hasPrev || dt <= 1e-5f)
        {
            prevPos = currentPos;
            prevVel = Vector3.Zero;
            hasPrev = true;
            return Vector3.Zero;
        }

        var vel = (currentPos - prevPos) / dt;
        var acc = (vel - prevVel) / dt;
        prevPos = currentPos;
        prevVel = vel;

        // Clamp extreme teleport spikes cleanly
        const float maxAcc = 5000f;
        if (acc.LengthSquared() > maxAcc * maxAcc)
        {
            acc = Vector3.Normalize(acc) * maxAcc;
        }
        return acc;
    }

    private static void ApplyProceduralPhysicsInPlace(
        ProceduralPhysicsSettings settings,
        PhysicsNodeGroups groups,
        ProceduralPhysicsState sim,
        float elapsedSec,
        float dt,
        Vector3 driverAccelCmS2,
        IReadOnlyList<string> orderedNames,
        IReadOnlyDictionary<string, string?> parentMap,
        IReadOnlyDictionary<string, Vector3> restLocalOffsets,
        Dictionary<string, Vector3> frameLocalPos,
        Dictionary<string, Quaternion> frameLocalRot,
        Dictionary<string, Vector3> frameWorldPos,
        Dictionary<string, Quaternion> frameWorldRot,
        Dictionary<string, float> frameMorphs)
    {
        var modified = false;

        // 1. Breathing (sinusoidal chest expansion + morph)
        if (settings.Breathing.Enabled)
        {
            var breathWave = MathF.Sin(2f * MathF.PI * (float)Math.Clamp(settings.Breathing.RateHz, 0.02, 5.0) * elapsedSec);
            var amp = (float)Math.Clamp(settings.Breathing.Amplitude, 0.0, 2.0);
            var breathPitchRad = amp * (2.2f * (MathF.PI / 180f)) * breathWave;

            foreach (var bBone in groups.BreathingBones)
            {
                var q = Quaternion.CreateFromAxisAngle(Vector3.UnitX, breathPitchRad);
                frameLocalRot[bBone] = SafeNormalize(frameLocalRot[bBone] * q);
                modified = true;
            }

            var morphVal = Math.Clamp(0.5f * (breathWave + 1f) * amp, 0f, 1.5f);
            foreach (var bMorph in groups.BreathingMorphs)
            {
                frameMorphs[bMorph] = morphVal;
            }
        }

        // Convert cm/s^2 acceleration to impulse pitch/roll scalar
        var inertiaX = -driverAccelCmS2.Z * 0.0045f;
        var inertiaSide = -driverAccelCmS2.Y * 0.0045f;

        // 2. Pectorals (Semi-implicit Euler Spring-Damper)
        if (settings.Pectorals.Enabled && groups.Pectorals.Count > 0)
        {
            var k = (float)Math.Clamp(settings.Pectorals.Stiffness, 1.0, 1000.0);
            var c = (float)Math.Clamp(settings.Pectorals.Damping, 0.1, 100.0);
            foreach (var pec in groups.Pectorals)
            {
                var angle = StepSpringDamper(sim.BoneStates, pec, inertiaX, k, c, dt, -0.45f, 0.45f);
                frameLocalRot[pec] = SafeNormalize(frameLocalRot[pec] * Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle));
                modified = true;
            }
        }

        // 3. Hair chains (Spring-Damper + Chain Delay)
        if (settings.Hair.Enabled && groups.HairChains.Count > 0)
        {
            var k = (float)Math.Clamp(settings.Hair.Stiffness, 1.0, 1000.0);
            var c = (float)Math.Clamp(settings.Hair.Damping, 0.1, 100.0);
            var delay = (float)Math.Clamp(settings.Hair.ChainDelay, 0.0, 1.0);
            foreach (var node in groups.HairChains)
            {
                var delayedForce = inertiaX * MathF.Exp(-node.ChainDepth * delay * 2f)
                    + inertiaSide * MathF.Cos(elapsedSec * 4f - node.ChainDepth * delay * 6f) * 0.35f;
                var angle = StepSpringDamper(sim.BoneStates, node.BoneName, delayedForce, k, c, dt, -0.65f, 0.65f);
                frameLocalRot[node.BoneName] = SafeNormalize(frameLocalRot[node.BoneName] * Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle));
                modified = true;
            }
        }

        // 4. Clothing chains (Spring-Damper + Chain Delay + min_inward_angle_deg)
        if (settings.Clothing.Enabled && groups.ClothChains.Count > 0)
        {
            var k = (float)Math.Clamp(settings.Clothing.Stiffness, 1.0, 1000.0);
            var c = (float)Math.Clamp(settings.Clothing.Damping, 0.1, 100.0);
            var delay = (float)Math.Clamp(settings.Clothing.ChainDelay, 0.0, 1.0);
            var minInwardRad = (float)(settings.Clothing.MinInwardAngleDeg * (Math.PI / 180.0));

            foreach (var node in groups.ClothChains)
            {
                var delayedForce = inertiaX * MathF.Exp(-node.ChainDepth * delay * 2f);
                var angle = StepSpringDamper(sim.BoneStates, node.BoneName, delayedForce, k, c, dt, minInwardRad, 0.78f);
                frameLocalRot[node.BoneName] = SafeNormalize(frameLocalRot[node.BoneName] * Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle));
                modified = true;
            }
        }

        // 5. Jewelry pendulums (gravity + damping)
        if (settings.JewelryPendulums.Enabled && groups.JewelryChains.Count > 0)
        {
            var gravity = (float)Math.Clamp(settings.JewelryPendulums.Gravity, 0.1, 50.0);
            var damping = (float)Math.Clamp(settings.JewelryPendulums.Damping, 0.05, 0.999);
            const float effectiveLengthM = 0.08f;
            var kPendulum = gravity / effectiveLengthM;
            var cPendulum = (1f - damping) * 20f;

            foreach (var node in groups.JewelryChains)
            {
                var angle = StepSpringDamper(sim.BoneStates, node.BoneName, inertiaSide + inertiaX * 0.5f, kPendulum, cPendulum, dt, -0.75f, 0.75f);
                frameLocalRot[node.BoneName] = SafeNormalize(frameLocalRot[node.BoneName] * Quaternion.CreateFromAxisAngle(Vector3.UnitY, angle));
                modified = true;
            }
        }

        if (modified)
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

    private static float StepSpringDamper(
        Dictionary<string, SpringBoneState> states,
        string boneName,
        float externalAcc,
        float stiffness,
        float damping,
        float dt,
        float minAngleRad,
        float maxAngleRad)
    {
        if (!states.TryGetValue(boneName, out var state))
        {
            state = new SpringBoneState();
            states[boneName] = state;
        }

        // Sub-step twice for high-stiffness unconditional numerical stability
        var subDt = MathF.Min(dt, 1f / 30f) * 0.5f;
        for (var step = 0; step < 2; step++)
        {
            var force = -stiffness * state.AngleRad - damping * state.AngularVel + externalAcc;
            state.AngularVel += force * subDt;
            state.AngleRad += state.AngularVel * subDt;

            if (state.AngleRad < minAngleRad)
            {
                state.AngleRad = minAngleRad;
                if (state.AngularVel < 0f) state.AngularVel = 0f;
            }
            else if (state.AngleRad > maxAngleRad)
            {
                state.AngleRad = maxAngleRad;
                if (state.AngularVel > 0f) state.AngularVel = 0f;
            }
        }

        return float.IsFinite(state.AngleRad) ? state.AngleRad : 0f;
    }

    private Dictionary<string, RigidSocketBinding> ComputeRigidSocketRestMatrices(
        IReadOnlyList<RigidSocketSpec> sockets,
        ScenePoseHierarchy startHierarchy,
        IReadOnlyDictionary<string, CanonicalBoneState> startNodes,
        BoneMappingDocument mappingDoc,
        SkeletonType skeleton)
    {
        var bindings = new Dictionary<string, RigidSocketBinding>(StringComparer.OrdinalIgnoreCase);
        if (sockets.Count == 0 || startHierarchy.PropNodes.Count == 0)
        {
            return bindings;
        }

        var propsByName = startHierarchy.PropNodes.ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
        var station = startHierarchy.ActiveStation;

        foreach (var socket in sockets)
        {
            if (string.IsNullOrWhiteSpace(socket.PropNode) || string.IsNullOrWhiteSpace(socket.AttachBone))
            {
                continue;
            }
            if (!propsByName.TryGetValue(socket.PropNode, out var propNode))
            {
                continue;
            }

            var resolvedBone = ResolveAttachBoneName(socket.AttachBone, startNodes.Keys, mappingDoc, skeleton);
            if (resolvedBone is null || !startNodes.TryGetValue(resolvedBone, out var parentBone))
            {
                continue;
            }

            var parentMatrix0 = CreateRigidMatrix(parentBone.WorldPositionCm, parentBone.WorldRotation);
            var propWorldPos0 = BoneMappingService.ConvertPositionStationToCanonical(propNode.WorldPosition.ToVector3(), station);
            var propWorldRot0 = BoneMappingService.ConvertRotationStationToCanonical(propNode.WorldRotation.ToQuaternion(), station);
            var propMatrix0 = CreateRigidMatrix(propWorldPos0, propWorldRot0);

            var localOffsetMatrix = ComputeRigidSocketLocalOffset(parentMatrix0, propMatrix0, socket.MaintainInitialOffset);
            bindings[socket.PropNode] = new RigidSocketBinding(socket.PropNode, resolvedBone, localOffsetMatrix);
        }

        return bindings;
    }

    private string? ResolveAttachBoneName(
        string requestedAttachBone,
        IEnumerable<string> sceneBoneNames,
        BoneMappingDocument mappingDoc,
        SkeletonType skeleton)
    {
        var set = new HashSet<string>(sceneBoneNames, StringComparer.OrdinalIgnoreCase);
        if (set.Contains(requestedAttachBone))
        {
            return set.First(b => b.Equals(requestedAttachBone, StringComparison.OrdinalIgnoreCase));
        }

        var canonical = _mappingService.MapBoneStationToCanonical(mappingDoc, requestedAttachBone, skeleton);
        var stationTarget = _mappingService.MapBoneCanonicalToStation(mappingDoc, canonical, skeleton);
        if (!string.IsNullOrWhiteSpace(stationTarget) && set.Contains(stationTarget))
        {
            return set.First(b => b.Equals(stationTarget, StringComparison.OrdinalIgnoreCase));
        }

        return set.Contains(canonical) ? canonical : null;
    }

    private static Dictionary<string, CanonicalPropPose> SolveRigidSocketsForFrame(
        IReadOnlyList<RigidSocketSpec> sockets,
        IReadOnlyDictionary<string, RigidSocketBinding> bindings,
        IReadOnlyDictionary<string, Vector3> frameWorldPos,
        IReadOnlyDictionary<string, Quaternion> frameWorldRot,
        BoneMappingDocument mappingDoc,
        SkeletonType skeleton,
        IReadOnlyList<string> orderedNames)
    {
        var solvedProps = new Dictionary<string, CanonicalPropPose>(StringComparer.Ordinal);
        foreach (var socket in sockets)
        {
            if (!bindings.TryGetValue(socket.PropNode, out var binding))
            {
                continue;
            }
            if (!frameWorldPos.TryGetValue(binding.AttachBoneName, out var parentPos)
                || !frameWorldRot.TryGetValue(binding.AttachBoneName, out var parentRot))
            {
                continue;
            }

            var parentMatrix = CreateRigidMatrix(parentPos, parentRot);
            var propWorldMatrix = SolveRigidSocketWorldMatrix(parentMatrix, binding.LocalOffsetMatrix);
            Matrix4x4.Decompose(propWorldMatrix, out _, out var propWorldRot, out var propWorldPos);
            Matrix4x4.Decompose(binding.LocalOffsetMatrix, out _, out var propLocalRot, out var propLocalPos);

            solvedProps[binding.PropName] = new CanonicalPropPose(
                propLocalPos,
                SafeNormalize(propLocalRot),
                propWorldPos,
                SafeNormalize(propWorldRot));
        }

        _ = mappingDoc;
        _ = skeleton;
        _ = orderedNames;
        return solvedProps;
    }

    private static Matrix4x4 CreateRigidMatrix(Vector3 worldPosCm, Quaternion worldRot) =>
        Matrix4x4.CreateFromQuaternion(SafeNormalize(worldRot)) * Matrix4x4.CreateTranslation(worldPosCm);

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

    private sealed record ChainMember(string BoneName, int ChainDepth);

    private sealed record ProceduralAnatomyGroups(
        List<ChainMember> TailChain,
        List<ChainMember> WingChain);

    private sealed record PhysicsNodeGroups(
        List<string> Pectorals,
        List<string> BreathingBones,
        List<string> BreathingMorphs,
        List<ChainMember> HairChains,
        List<ChainMember> ClothChains,
        List<ChainMember> JewelryChains);

    private sealed class SpringBoneState
    {
        public float AngleRad;
        public float AngularVel;
    }

    private sealed class ProceduralPhysicsState
    {
        public readonly Dictionary<string, SpringBoneState> BoneStates = new(StringComparer.OrdinalIgnoreCase);
    }

    private sealed record RigidSocketBinding(
        string PropName,
        string AttachBoneName,
        Matrix4x4 LocalOffsetMatrix);

    private sealed record CanonicalPropPose(
        Vector3 LocalPosition,
        Quaternion LocalRotation,
        Vector3 WorldPosition,
        Quaternion WorldRotation);
}

public sealed record TwoBoneIkResult(
    Vector3 SolvedMidWorldPos,
    Vector3 SolvedEffectorWorldPos,
    Quaternion UpperWorldRotationDelta,
    Quaternion LowerWorldRotationDelta,
    float CalibratedUpperLengthCm,
    float CalibratedLowerLengthCm);
```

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

### `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs` (1667 строк)

```csharp
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public sealed record LiveExecutionResult(bool Ok, string Output, string Error, string? DataJson = null);

public sealed record BlenderHeadlessContext(string? SceneBlendPath = null, string? SeedFbxPath = null);

public sealed record SceneQaIssue(
    string Code,
    string Severity,
    string ObjectName,
    string Zone,
    string Detail);

public sealed record SceneQaReport(
    bool Passed,
    int IssueCount,
    int UnmappedBones,
    int NanMatricesCount,
    int EmptyMaterialSlotsCount,
    int ClippingPairCount,
    double? MinZ,
    double? FloorDelta,
    IReadOnlyList<SceneQaIssue> Issues);

public sealed record ScenePoseHierarchyCaptureResult(
    bool Ok,
    ScenePoseHierarchy? Hierarchy,
    string Output,
    string Error,
    string? DataJson = null);

/// <summary>
/// Живой мост команд (Live Command Bridge) для всех 6 станций:
/// - Blender 4.x/5.x (TCP 127.0.0.1:17346 -> Scripts/blender_live_addon.py)
/// - 3ds Max 2024+ (TCP 127.0.0.1:17347 -> Scripts/max_live_listener.py)
/// - Unreal Engine 5 (TCP 127.0.0.1:17348 -> Scripts/ue5_live_bridge.py)
/// - Unity Editor (TCP 127.0.0.1:17349 -> Scripts/UnityLiveBridge.cs)
/// - DAZ Studio (двусторонняя очередь %LOCALAPPDATA%\Universal3DHub\LiveBridge -> Scripts/daz_live_exec.dsa)
/// - inZOI ModKit (аудит FBX / текстур UE5 / слотов / папки ModKitProjectsDir)
/// </summary>
public sealed partial class LiveBridgeService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private static readonly JsonSerializerOptions SolverJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IProcessRunner _processRunner;
    private readonly DazLibraryIndexService _dazLibraryIndex;
    private readonly string? _customDazIndexPath;

    public LiveBridgeService(IProcessRunner processRunner)
        : this(processRunner, new DazLibraryIndexService(), null)
    {
    }

    public LiveBridgeService(
        IProcessRunner processRunner,
        DazLibraryIndexService dazLibraryIndex,
        string? customDazIndexPath = null)
    {
        _processRunner = processRunner;
        _dazLibraryIndex = dazLibraryIndex;
        _customDazIndexPath = customDazIndexPath;
    }

    private sealed class BridgeWireResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("ok")]
        public bool Ok { get; set; }

        [JsonPropertyName("output")]
        public string Output { get; set; } = string.Empty;

        [JsonPropertyName("error")]
        public string Error { get; set; } = string.Empty;

        [JsonPropertyName("data")]
        public JsonElement? Data { get; set; }
    }

    public async Task<LiveBridgeStatus> CheckStatusesAsync(AppSettings settings, CancellationToken ct)
    {
        var blenderTask = PingTcpBridgeAsync(settings.BlenderLivePort, ct);
        var maxTask = PingTcpBridgeAsync(settings.MaxLivePort, ct);
        var ue5Task = PingTcpBridgeAsync(settings.UnrealLivePort, ct);
        var unityTask = PingTcpBridgeAsync(settings.UnityLivePort, ct);
        await Task.WhenAll(blenderTask, maxTask, ue5Task, unityTask).ConfigureAwait(false);

        var (bOk, bMsg) = blenderTask.Result;
        var (mOk, mMsg) = maxTask.Result;
        var (uOk, uMsg) = ue5Task.Result;
        var (unOk, unMsg) = unityTask.Result;
        var (dOk, dMsg) = CheckDazWatchStatus();

        if (IsBlenderHeadlessAvailable(settings))
        {
            if (bOk)
            {
                bMsg = settings.PreferBlenderHeadless
                    ? "Headless (--background) + Live (:17346)"
                    : "Live (:17346) + Headless";
            }
            else if (settings.PreferBlenderHeadless)
            {
                bOk = true;
                bMsg = "Headless (--background) готов";
            }
            else
            {
                bMsg = "Live OFF (Headless fallback готов)";
            }
        }

        return new LiveBridgeStatus(bOk, bMsg, mOk, mMsg, dOk, dMsg, uOk, uMsg, unOk, unMsg);
    }

    public Task<LiveExecutionResult> ExecuteInLiveEditorAsync(
        NodeType targetTool,
        string scriptCode,
        AppSettings settings,
        CancellationToken ct)
    {
        return ExecuteInLiveEditorAsync(targetTool, scriptCode, settings, ct, blenderHeadlessContext: null);
    }

    public async Task<LiveExecutionResult> ExecuteInLiveEditorAsync(
        NodeType targetTool,
        string scriptCode,
        AppSettings settings,
        CancellationToken ct,
        BlenderHeadlessContext? blenderHeadlessContext)
    {
        return targetTool switch
        {
            NodeType.Blender => await ExecuteBlenderCommandAsync(new { cmd = "exec", code = scriptCode }, settings, blenderHeadlessContext, ct, timeoutMs: 120000).ConfigureAwait(false),
            NodeType.Max3ds => await SendTcpCommandAsync(settings.MaxLivePort, new { cmd = "exec", code = scriptCode }, ct).ConfigureAwait(false),
            NodeType.Unreal => await SendTcpCommandAsync(settings.UnrealLivePort, new { cmd = "exec", code = scriptCode }, ct).ConfigureAwait(false),
            NodeType.DAZ => await SendDazBridgePayloadAsync(
                new { action = "exec", code = scriptCode },
                settings,
                timeoutSeconds: 60,
                ct).ConfigureAwait(false),
            _ => new LiveExecutionResult(false, string.Empty, $"Прямое выполнение скриптов через живой мост не поддерживается для {targetTool} (используйте готовые action или вставьте C#-код в Unity Editor).")
        };
    }

    public Task<LiveExecutionResult> InspectDazSceneAsync(AppSettings settings, CancellationToken ct, int maxPropsPerNode = 60)
    {
        return SendDazBridgePayloadAsync(
            new { action = "inspect_scene", maxPropsPerNode },
            settings,
            timeoutSeconds: 25,
            ct);
    }

    public async Task<LiveExecutionResult> SearchDazLibraryAsync(
        string query,
        AppSettings settings,
        CancellationToken ct,
        int limit = 25,
        string? category = null,
        string? generation = null,
        string? gender = null,
        bool forceRefreshIndex = false)
    {
        var priorityDirs = DazLibraryIndexService.ResolveLibraryRoots(settings);
        if (priorityDirs.Count > 0)
        {
            var indexResult = await _dazLibraryIndex.SearchAsync(
                priorityDirs,
                query,
                new DazLibrarySearchFilter(category, generation, gender, limit),
                _customDazIndexPath,
                forceRefreshIndex,
                ct).ConfigureAwait(false);

            if (!indexResult.IndexWasEmpty)
            {
                var payload = new
                {
                    source = "daz_library_index",
                    query,
                    category = DazLibraryIndexService.NormalizeCategoryFilter(category) ?? string.Empty,
                    generation = DazLibraryIndexService.NormalizeGenerationFilter(generation) ?? string.Empty,
                    gender = DazLibraryIndexService.NormalizeGenderFilter(gender) ?? string.Empty,
                    indexedCount = indexResult.IndexedEntryCount,
                    elapsedMs = indexResult.ElapsedMilliseconds,
                    matchCount = indexResult.Matches.Count,
                    matches = indexResult.Matches.Select(m => new
                    {
                        fileName = m.Entry.FileName,
                        relativePath = m.Entry.RelativePath,
                        fullPath = m.Entry.FullPath,
                        libraryRoot = m.Entry.LibraryRoot,
                        category = m.Entry.Category,
                        generation = m.Entry.Generation,
                        gender = m.Entry.Gender,
                        score = m.Score
                    })
                };

                var dataJson = JsonSerializer.Serialize(payload, JsonOptions);
                var summary = $"Индекс DAZ ({indexResult.IndexedEntryCount} файлов, {indexResult.ElapsedMilliseconds} мс): найдено {indexResult.Matches.Count}.";
                return new LiveExecutionResult(true, summary, string.Empty, dataJson);
            }
        }

        return await SendDazBridgePayloadAsync(
            new { action = "search_library", query, limit, priorityDirs },
            settings,
            timeoutSeconds: 30,
            ct).ConfigureAwait(false);
    }

    public Task<LiveExecutionResult> SearchDazMorphsAsync(
        string query,
        string target,
        AppSettings settings,
        CancellationToken ct,
        int limit = 40,
        string? category = null,
        bool activeOnly = false)
    {
        return SendDazBridgePayloadAsync(
            new { action = "search_morphs", query, target, limit, category = category ?? string.Empty, activeOnly },
            settings,
            timeoutSeconds: 20,
            ct);
    }

    public Task<LiveExecutionResult> GetDazActiveMorphsAsync(
        string target,
        AppSettings settings,
        CancellationToken ct,
        int limit = 80,
        string? category = null,
        string? query = null)
    {
        return SendDazBridgePayloadAsync(
            new { action = "get_active_morphs", target, query = query ?? string.Empty, limit, category = category ?? string.Empty, activeOnly = true },
            settings,
            timeoutSeconds: 20,
            ct);
    }

    public Task<LiveExecutionResult> ExecuteDazStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutSeconds = 60)
    {
        return SendDazBridgePayloadAsync(actionPayload, settings, timeoutSeconds, ct);
    }

    public static Dictionary<string, object?> BuildDazWardrobePayload(
        string subAction,
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "wardrobe_action";
        if (!string.IsNullOrWhiteSpace(subAction))
        {
            payload["subAction"] = subAction.Trim();
        }
        else if (!payload.ContainsKey("subAction") && !payload.ContainsKey("operation") && !payload.ContainsKey("mode"))
        {
            payload["subAction"] = "list_attached_items";
        }

        return payload;
    }

    public Task<LiveExecutionResult> ExecuteDazWardrobeActionAsync(
        string subAction,
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 60)
    {
        var payload = BuildDazWardrobePayload(subAction, parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public static Dictionary<string, object?> BuildDazMaterialSwapPayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "set_surface_material";
        return payload;
    }

    public Task<LiveExecutionResult> ExecuteDazMaterialSwapAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 60)
    {
        var payload = BuildDazMaterialSwapPayload(parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public static Dictionary<string, object?> BuildDazPoseAnimatePayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "pose_to_pose_animate";
        return payload;
    }

    public Task<LiveExecutionResult> ExecuteDazPoseAnimateAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 60)
    {
        var payload = BuildDazPoseAnimatePayload(parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public static Dictionary<string, object?> BuildBlenderFitLayersPayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        var subAction = payload.GetValueOrDefault("subAction")?.ToString()?.Trim();
        if (string.Equals(subAction, "rigid_bone_attach", StringComparison.OrdinalIgnoreCase)
            || string.Equals(subAction, "attach_rigid_to_bone", StringComparison.OrdinalIgnoreCase))
        {
            payload["action"] = "rigid_bone_attach";
        }
        else
        {
            payload["action"] = "fit_clothing_layers";
        }

        return payload;
    }

    public static Dictionary<string, object?> BuildBlenderRigidBoneAttachPayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "rigid_bone_attach";
        return payload;
    }

    public Task<LiveExecutionResult> ExecuteBlenderFitLayersAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildBlenderFitLayersPayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public Task<LiveExecutionResult> ExecuteBlenderRigidBoneAttachAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 60000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildBlenderRigidBoneAttachPayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildConvertGenesisPayload(
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? boneMappingPath = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload.Remove("station");
        payload["action"] = "convert_genesis";

        if (!string.IsNullOrWhiteSpace(boneMappingPath)
            && !payload.ContainsKey("boneMappingPath"))
        {
            payload["boneMappingPath"] = boneMappingPath.Trim();
        }

        return payload;
    }

    public Task<LiveExecutionResult> ExecuteBlenderConvertGenesisAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildConvertGenesisPayload(parameters, settings.BoneMappingFilePath);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildAssembleHybridCreaturePayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var raw = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        var archetypeQuery = raw.GetValueOrDefault("archetype")?.ToString()
            ?? raw.GetValueOrDefault("species")?.ToString()
            ?? raw.GetValueOrDefault("hybridType")?.ToString();

        if (!string.IsNullOrWhiteSpace(archetypeQuery)
            && HybridCreatureSpecService.TryResolveSpec(archetypeQuery, null, out var spec))
        {
            return HybridCreatureSpecService.BuildAssembleHybridPayload(spec, raw);
        }

        raw.Remove("tool");
        raw.Remove("station");
        raw["action"] = "assemble_hybrid_creature";
        return raw;
    }

    public Task<LiveExecutionResult> ExecuteBlenderAssembleHybridCreatureAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildAssembleHybridCreaturePayload(parameters);
        if (!string.IsNullOrWhiteSpace(settings.WorkspaceRoot) && !payload.ContainsKey("profilesPath"))
        {
            var profilesPath = Path.Combine(settings.WorkspaceRoot, "Docs", "hybrid_creature_profiles.json");
            if (File.Exists(profilesPath))
            {
                payload["profilesPath"] = profilesPath;
            }
        }

        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildBlenderMaterialSwapPayload(
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? jobDir = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "material_texture_swap";

        if (!string.IsNullOrWhiteSpace(jobDir)
            && !payload.ContainsKey("jobDir")
            && !payload.ContainsKey("taskDir")
            && !payload.ContainsKey("materialsSpecPath"))
        {
            payload["jobDir"] = jobDir.Trim();
        }

        return payload;
    }

    public Task<LiveExecutionResult> ExecuteBlenderMaterialSwapAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? jobDir = null,
        CancellationToken ct = default,
        int timeoutMs = 60000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildBlenderMaterialSwapPayload(parameters, jobDir);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildBlenderPoseAnimatePayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "pose_to_pose_animate";
        return payload;
    }

    public Task<LiveExecutionResult> ExecuteBlenderPoseAnimateAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildBlenderPoseAnimatePayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildInspectSceneSpatialPayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload.Remove("station");
        payload["action"] = "inspect_scene_spatial";
        return payload;
    }

    public static Dictionary<string, object?> BuildFitPoseToSurfacePayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload.Remove("station");
        payload["action"] = "fit_pose_to_surface";
        return payload;
    }

    public Task<LiveExecutionResult> InspectBlenderSceneSpatialAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 30000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildInspectSceneSpatialPayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public Task<LiveExecutionResult> InspectDazSceneSpatialAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 30)
    {
        var payload = BuildInspectSceneSpatialPayload(parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public Task<LiveExecutionResult> ExecuteBlenderFitPoseToSurfaceAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 90000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildFitPoseToSurfacePayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public Task<LiveExecutionResult> ExecuteDazFitPoseToSurfaceAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 60)
    {
        var payload = BuildFitPoseToSurfacePayload(parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public Task<LiveExecutionResult> InspectBlenderSceneAsync(
        AppSettings settings,
        CancellationToken ct,
        int maxObjects = 60,
        BlenderHeadlessContext? headlessContext = null)
    {
        return ExecuteBlenderCommandAsync(
            new { cmd = "inspect_scene", maxObjects },
            settings,
            headlessContext,
            ct,
            timeoutMs: 30000);
    }

    public Task<LiveExecutionResult> ExecuteBlenderStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return ExecuteBlenderCommandAsync(payload, settings, headlessContext, ct, timeoutMs);
    }

    public static bool IsBlenderHeadlessAvailable(AppSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.BlenderExePath) || string.IsNullOrWhiteSpace(settings.ScriptsDirectory))
        {
            return false;
        }

        var addonScript = Path.Combine(settings.ScriptsDirectory, "blender_live_addon.py");
        return File.Exists(settings.BlenderExePath) && File.Exists(addonScript);
    }

    public static IReadOnlyList<string> BuildBlenderHeadlessArguments(
        string addonScriptPath,
        string commandJsonPath,
        string resultJsonPath,
        string? sceneBlendPath = null,
        string? seedFbxPath = null)
    {
        var args = new List<string>
        {
            "--background",
            "--python",
            addonScriptPath,
            "--",
            "--hub-command",
            commandJsonPath,
            "--hub-result",
            resultJsonPath
        };

        if (!string.IsNullOrWhiteSpace(sceneBlendPath))
        {
            args.Add("--hub-scene");
            args.Add(sceneBlendPath);
        }

        if (!string.IsNullOrWhiteSpace(seedFbxPath))
        {
            args.Add("--hub-seed-fbx");
            args.Add(seedFbxPath);
        }

        return args;
    }

    private async Task<LiveExecutionResult> ExecuteBlenderCommandAsync(
        object payload,
        AppSettings settings,
        BlenderHeadlessContext? headlessContext,
        CancellationToken ct,
        int timeoutMs)
    {
        var headlessReady = IsBlenderHeadlessAvailable(settings);
        if (settings.PreferBlenderHeadless && headlessReady)
        {
            return await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs).ConfigureAwait(false);
        }

        var tcpResult = await SendTcpCommandAsync(settings.BlenderLivePort, payload, ct, timeoutMs).ConfigureAwait(false);
        if (tcpResult.Ok || !headlessReady)
        {
            return tcpResult;
        }

        if (tcpResult.Error.Contains("Нет подключения к порту", StringComparison.Ordinal))
        {
            return await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs).ConfigureAwait(false);
        }

        return tcpResult;
    }

    public async Task<LiveExecutionResult> ExecuteBlenderHeadlessAsync(
        object payload,
        AppSettings settings,
        BlenderHeadlessContext? headlessContext = null,
        CancellationToken ct = default,
        int timeoutMs = 120000)
    {
        var addonScript = Path.Combine(settings.ScriptsDirectory, "blender_live_addon.py");
        if (!File.Exists(settings.BlenderExePath))
        {
            return new LiveExecutionResult(false, string.Empty, $"Blender не найден по пути: {settings.BlenderExePath}");
        }

        if (!File.Exists(addonScript))
        {
            return new LiveExecutionResult(false, string.Empty, $"Скрипт Blender не найден: {addonScript}");
        }

        var tempDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Universal3DHub",
            "Headless",
            $"Cmd_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        var cmdPath = Path.Combine(tempDir, "command.json");
        var resPath = Path.Combine(tempDir, "result.json");
        try
        {
            var payloadJson = JsonSerializer.Serialize(payload, JsonOptions);
            await File.WriteAllTextAsync(cmdPath, payloadJson, Encoding.UTF8, ct).ConfigureAwait(false);

            var seedFbx = !string.IsNullOrWhiteSpace(headlessContext?.SeedFbxPath) && File.Exists(headlessContext.SeedFbxPath)
                ? headlessContext.SeedFbxPath
                : null;
            var args = BuildBlenderHeadlessArguments(
                addonScript,
                cmdPath,
                resPath,
                headlessContext?.SceneBlendPath,
                seedFbx);

            var workingDir = !string.IsNullOrWhiteSpace(settings.WorkspaceRoot) && Directory.Exists(settings.WorkspaceRoot)
                ? settings.WorkspaceRoot
                : Path.GetDirectoryName(addonScript);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(Math.Max(15000, timeoutMs));

            var procResult = await _processRunner.RunAsync(
                settings.BlenderExePath,
                args,
                workingDir,
                environmentVariables: null,
                onOutputLine: null,
                onErrorLine: null,
                timeoutCts.Token).ConfigureAwait(false);

            if (File.Exists(resPath))
            {
                var raw = await File.ReadAllTextAsync(resPath, Encoding.UTF8, ct).ConfigureAwait(false);
                var parsed = JsonSerializer.Deserialize<BridgeWireResponse>(raw, JsonOptions);
                if (parsed is not null)
                {
                    var dataJson = parsed.Data.HasValue && parsed.Data.Value.ValueKind != JsonValueKind.Null
                        ? JsonSerializer.Serialize(parsed.Data.Value, JsonOptions)
                        : null;
                    return new LiveExecutionResult(parsed.Ok, parsed.Output, parsed.Error, dataJson);
                }
            }

            if (!procResult.IsSuccess)
            {
                var detail = string.IsNullOrWhiteSpace(procResult.StandardError)
                    ? procResult.StandardOutput
                    : procResult.StandardError;
                return new LiveExecutionResult(
                    false,
                    procResult.StandardOutput,
                    $"Blender headless завершился с кодом {procResult.ExitCode}: {detail}");
            }

            return new LiveExecutionResult(false, procResult.StandardOutput, "Blender headless не записал файл результата.");
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
            catch
            {
                // Игнорируем ошибку очистки временной папки
            }
        }
    }

    public static readonly string[] DefaultQaViews = ["front", "side_r", "back", "top_3q"];

    public static IReadOnlyList<QaCapturedView> BuildExpectedQaViewPaths(
        string outputDir,
        string prefix = "qa",
        IReadOnlyList<string>? views = null)
    {
        var cleanDir = outputDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var cleanPrefix = string.IsNullOrWhiteSpace(prefix) ? "qa" : prefix.Trim();
        var viewList = (views is { Count: > 0 } ? views : DefaultQaViews);

        return viewList
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v =>
            {
                var key = v.Trim().ToLowerInvariant();
                var path = Path.Combine(cleanDir, $"{cleanPrefix}_{key}.png").Replace('\\', '/');
                return new QaCapturedView(key, path);
            })
            .ToArray();
    }

    public static IReadOnlyList<QaCapturedView> ParseQaCaptureViews(string? dataJson)
    {
        if (string.IsNullOrWhiteSpace(dataJson))
        {
            return [];
        }

        try
        {
            using var doc = JsonDocument.Parse(dataJson);
            var root = doc.RootElement;
            var results = new List<QaCapturedView>();

            if (root.TryGetProperty("views", out var viewsProp) && viewsProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in viewsProp.EnumerateArray())
                {
                    var view = item.TryGetProperty("view", out var vProp) ? vProp.GetString() ?? string.Empty : string.Empty;
                    var path = item.TryGetProperty("path", out var pProp) ? pProp.GetString() ?? string.Empty : string.Empty;
                    if (!string.IsNullOrWhiteSpace(path))
                    {
                        results.Add(new QaCapturedView(string.IsNullOrWhiteSpace(view) ? "view" : view, path));
                    }
                }
            }

            if (results.Count == 0 && root.TryGetProperty("imagePaths", out var imgsProp) && imgsProp.ValueKind == JsonValueKind.Array)
            {
                var idx = 0;
                foreach (var item in imgsProp.EnumerateArray())
                {
                    var path = item.GetString() ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(path))
                    {
                        var label = idx < DefaultQaViews.Length ? DefaultQaViews[idx] : $"view_{idx + 1}";
                        results.Add(new QaCapturedView(label, path));
                    }
                    idx++;
                }
            }

            return results;
        }
        catch
        {
            return [];
        }
    }

    public Task<LiveExecutionResult> CaptureBlenderQaViewsAsync(
        AppSettings settings,
        string outputDir,
        string? target = null,
        IReadOnlyList<string>? views = null,
        string prefix = "qa",
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["action"] = "render_qa_views",
            ["outputDir"] = outputDir,
            ["prefix"] = prefix,
            ["views"] = views is { Count: > 0 } ? views : DefaultQaViews,
            ["resolution"] = new[] { 512, 512 }
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 60000, headlessContext);
    }

    public Task<LiveExecutionResult> CaptureDazQaViewsAsync(
        AppSettings settings,
        string outputDir,
        string? target = null,
        IReadOnlyList<string>? views = null,
        string prefix = "qa",
        CancellationToken ct = default)
    {
        var payload = new Dictionary<string, object?>
        {
            ["action"] = "capture_qa_views",
            ["outputDir"] = outputDir,
            ["prefix"] = prefix,
            ["views"] = views is { Count: > 0 } ? views : DefaultQaViews
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }
        return ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 45);
    }

    public Task<LiveExecutionResult> ValidateBlenderSceneQaAsync(
        AppSettings settings,
        string? target = null,
        double floorZ = 0.0,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["action"] = "validate_scene_qa",
            ["floorZ"] = floorZ
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 45000, headlessContext);
    }

    public Task<LiveExecutionResult> ValidateDazSceneQaAsync(
        AppSettings settings,
        string? target = null,
        double floorZ = 0.0,
        CancellationToken ct = default)
    {
        var payload = new Dictionary<string, object?>
        {
            ["action"] = "validate_scene_qa",
            ["floorZ"] = floorZ
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }
        return ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 30);
    }

    public static SceneQaReport? ParseSceneQaReport(string? dataJson)
    {
        if (string.IsNullOrWhiteSpace(dataJson))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(dataJson);
            var root = doc.RootElement;

            var passed = root.TryGetProperty("passed", out var pProp) && pProp.ValueKind == JsonValueKind.True;
            var issueCount = root.TryGetProperty("issueCount", out var icProp) && icProp.TryGetInt32(out var ic) ? ic : 0;
            var unmappedBones = root.TryGetProperty("unmappedBones", out var ubProp) && ubProp.TryGetInt32(out var ub) ? ub : 0;
            var nanMatrices = root.TryGetProperty("nanMatricesCount", out var nmProp) && nmProp.TryGetInt32(out var nm) ? nm : 0;
            var emptyMats = root.TryGetProperty("emptyMaterialSlotsCount", out var emProp) && emProp.TryGetInt32(out var em) ? em : 0;
            var clippingPairs = root.TryGetProperty("clippingPairCount", out var cpProp) && cpProp.TryGetInt32(out var cp) ? cp : 0;
            double? minZ = root.TryGetProperty("minZ", out var mzProp) && mzProp.ValueKind == JsonValueKind.Number ? mzProp.GetDouble() : null;
            double? floorDelta = root.TryGetProperty("floorDelta", out var fdProp) && fdProp.ValueKind == JsonValueKind.Number ? fdProp.GetDouble() : null;

            var issues = new List<SceneQaIssue>();
            if (root.TryGetProperty("issues", out var issuesProp) && issuesProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in issuesProp.EnumerateArray())
                {
                    var code = item.TryGetProperty("code", out var cProp) ? cProp.GetString() ?? string.Empty : string.Empty;
                    var severity = item.TryGetProperty("severity", out var sProp) ? sProp.GetString() ?? "warning" : "warning";
                    var objName = item.TryGetProperty("object", out var oProp) ? oProp.GetString() ?? string.Empty : string.Empty;
                    var zone = item.TryGetProperty("zone", out var zProp) ? zProp.GetString() ?? string.Empty : string.Empty;
                    var detail = item.TryGetProperty("detail", out var dProp) ? dProp.GetString() ?? string.Empty : string.Empty;
                    issues.Add(new SceneQaIssue(code, severity, objName, zone, detail));
                }
            }

            if (issueCount == 0 && issues.Count > 0)
            {
                issueCount = issues.Count;
            }

            return new SceneQaReport(
                passed && issueCount == 0,
                issueCount,
                unmappedBones,
                nanMatrices,
                emptyMats,
                clippingPairs,
                minZ,
                floorDelta,
                issues);
        }
        catch
        {
            return null;
        }
    }

    public static string FormatSceneQaSummary(SceneQaReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Статус QA: {(report.Passed ? "PASS" : "FAIL")} | Замечаний: {report.IssueCount}");
        sb.AppendLine($"Метрики: unmappedBones={report.UnmappedBones}, nanMatrices={report.NanMatricesCount}, emptyMaterials={report.EmptyMaterialSlotsCount}, clippingPairs={report.ClippingPairCount}");
        if (report.FloorDelta.HasValue)
        {
            sb.AppendLine($"Контакт с полом (minZ={report.MinZ?.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) ?? "-"}): delta={report.FloorDelta.Value.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)} м");
        }
        foreach (var issue in report.Issues.Take(15))
        {
            sb.AppendLine($"- [{issue.Severity.ToUpperInvariant()}] ({issue.Code} / {issue.Zone}) {issue.ObjectName}: {issue.Detail}");
        }
        return sb.ToString().TrimEnd();
    }

    public Task<LiveExecutionResult> InspectMaxSceneAsync(AppSettings settings, CancellationToken ct, int maxObjects = 60)
    {
        return SendTcpCommandAsync(settings.MaxLivePort, new { cmd = "inspect_scene", maxObjects }, ct, timeoutMs: 20000);
    }

    public Task<LiveExecutionResult> ExecuteMaxStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000)
    {
        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return SendTcpCommandAsync(settings.MaxLivePort, payload, ct, timeoutMs);
    }

    public Task<LiveExecutionResult> InspectUnrealSceneAsync(AppSettings settings, CancellationToken ct, int maxObjects = 60)
    {
        return SendTcpCommandAsync(settings.UnrealLivePort, new { cmd = "inspect_scene", maxObjects }, ct, timeoutMs: 20000);
    }

    public Task<LiveExecutionResult> ExecuteUnrealStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000)
    {
        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return SendTcpCommandAsync(settings.UnrealLivePort, payload, ct, timeoutMs);
    }

    public Task<LiveExecutionResult> InspectUnitySceneAsync(AppSettings settings, CancellationToken ct, int maxObjects = 60)
    {
        return SendTcpCommandAsync(settings.UnityLivePort, new { cmd = "inspect_scene", maxObjects }, ct, timeoutMs: 20000);
    }

    public Task<LiveExecutionResult> ExecuteUnityStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000)
    {
        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return SendTcpCommandAsync(settings.UnityLivePort, payload, ct, timeoutMs);
    }

    public static Dictionary<string, object?> BuildCaptureScenePoseHierarchyPayload(
        string? targetArmature = null,
        SkeletonType skeletonHint = SkeletonType.None)
    {
        var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["action"] = "capture_scene_pose_hierarchy"
        };

        if (!string.IsNullOrWhiteSpace(targetArmature))
        {
            var trimmed = targetArmature.Trim();
            payload["target"] = trimmed;
            payload["armatureName"] = trimmed;
        }

        if (skeletonHint != SkeletonType.None)
        {
            payload["skeletonHint"] = skeletonHint.ToString();
        }

        return payload;
    }

    public static Dictionary<string, object?> BuildApplyBakedAnimationPayload(
        BakedAnimationTrack track,
        string? targetName = null,
        bool clearRange = true)
    {
        ArgumentNullException.ThrowIfNull(track);

        var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["action"] = "apply_baked_animation",
            ["station"] = track.Station.ToString(),
            ["skeleton_type"] = track.SkeletonType.ToString(),
            ["fps"] = track.Fps,
            ["start_frame"] = track.StartFrame,
            ["end_frame"] = track.EndFrame,
            ["unit_scale_from_cm"] = track.UnitScaleFromCm,
            ["rotation_format"] = string.IsNullOrWhiteSpace(track.RotationFormat) ? "Quaternion" : track.RotationFormat,
            ["clear_range"] = clearRange,
            ["frames"] = track.Frames
        };

        if (!string.IsNullOrWhiteSpace(targetName))
        {
            payload["target"] = targetName.Trim();
        }

        return payload;
    }

    public static ScenePoseHierarchy? ParseScenePoseHierarchy(
        string? dataJson,
        NodeType defaultStation = NodeType.Blender,
        SkeletonType defaultSkeleton = SkeletonType.Genesis8Female)
    {
        if (string.IsNullOrWhiteSpace(dataJson))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(dataJson);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("hierarchy", out var nested) && nested.ValueKind == JsonValueKind.Object)
            {
                root = nested;
            }
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var rawObjectJson = root.GetRawText();
            ScenePoseHierarchy? parsed = null;
            try
            {
                parsed = JsonSerializer.Deserialize<ScenePoseHierarchy>(rawObjectJson, SolverJsonOptions);
            }
            catch
            {
                // Повтор ниже с нормализацией строковых перечислений
            }

            if (parsed is null)
            {
                var nodeDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(rawObjectJson, SolverJsonOptions)
                    ?? new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);

                var activeStation = defaultStation;
                if (TryGetStringCaseInsensitive(nodeDict, "active_station", out var stStr)
                    || TryGetStringCaseInsensitive(nodeDict, "station", out stStr))
                {
                    activeStation = ParseStationToken(stStr, defaultStation);
                }

                var skelType = defaultSkeleton;
                if (TryGetStringCaseInsensitive(nodeDict, "skeleton_type", out var skStr)
                    || TryGetStringCaseInsensitive(nodeDict, "skeletonType", out skStr))
                {
                    skelType = ParseSkeletonToken(skStr, defaultSkeleton);
                }

                parsed = new ScenePoseHierarchy
                {
                    ActiveStation = activeStation,
                    SkeletonType = skelType,
                    Archetype = TryGetStringCaseInsensitive(nodeDict, "archetype", out var archStr) && !string.IsNullOrWhiteSpace(archStr)
                        ? archStr
                        : "humanoid",
                    ArmatureName = (TryGetStringCaseInsensitive(nodeDict, "armature_name", out var armStr) || TryGetStringCaseInsensitive(nodeDict, "armatureName", out armStr))
                        ? armStr
                        : string.Empty,
                    Bones = DeserializeCollectionMember<SceneBoneNode>(nodeDict, "bones"),
                    KeyframePoses = DeserializeCollectionMember<SceneKeyframePose>(nodeDict, "keyframe_poses", "keyframePoses"),
                    PropNodes = DeserializeCollectionMember<ScenePropNode>(nodeDict, "prop_nodes", "propNodes"),
                    MorphTargets = DeserializeCollectionMember<SceneMorphTarget>(nodeDict, "morph_targets", "morphTargets")
                };
            }
            else
            {
                if (!root.TryGetProperty("active_station", out _) && !root.TryGetProperty("ActiveStation", out _))
                {
                    parsed.ActiveStation = defaultStation;
                }
                if (parsed.SkeletonType == SkeletonType.None && defaultSkeleton != SkeletonType.None)
                {
                    parsed.SkeletonType = defaultSkeleton;
                }
                if (string.IsNullOrWhiteSpace(parsed.Archetype))
                {
                    parsed.Archetype = "humanoid";
                }
            }

            return parsed;
        }
        catch
        {
            return null;
        }
    }

    public async Task<ScenePoseHierarchyCaptureResult> CaptureScenePoseHierarchyAsync(
        NodeType station,
        AppSettings settings,
        SkeletonType skeletonHint = SkeletonType.Genesis8Female,
        string? targetArmature = null,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildCaptureScenePoseHierarchyPayload(targetArmature, skeletonHint);
        LiveExecutionResult exec = station switch
        {
            NodeType.DAZ => await ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 45).ConfigureAwait(false),
            NodeType.Blender => await ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 60000, headlessContext).ConfigureAwait(false),
            NodeType.Max3ds => await ExecuteMaxStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false),
            NodeType.Unreal => await ExecuteUnrealStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false),
            NodeType.Unity => await ExecuteUnityStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false),
            _ => new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает capture_scene_pose_hierarchy.")
        };

        if (!exec.Ok)
        {
            return new ScenePoseHierarchyCaptureResult(false, null, exec.Output, exec.Error, exec.DataJson);
        }

        var fallbackSkeleton = skeletonHint == SkeletonType.None ? SkeletonType.Genesis8Female : skeletonHint;
        var hierarchy = ParseScenePoseHierarchy(exec.DataJson, station, fallbackSkeleton);
        if (hierarchy is null)
        {
            return new ScenePoseHierarchyCaptureResult(
                false,
                null,
                exec.Output,
                $"Станция {station} вернула пустую или некорректную иерархию позы.",
                exec.DataJson);
        }

        return new ScenePoseHierarchyCaptureResult(true, hierarchy, exec.Output, exec.Error, exec.DataJson);
    }

    public Task<LiveExecutionResult> ApplyBakedAnimationAsync(
        NodeType station,
        BakedAnimationTrack track,
        AppSettings settings,
        string? targetName = null,
        bool clearRange = true,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        ArgumentNullException.ThrowIfNull(track);

        var payload = BuildApplyBakedAnimationPayload(track, targetName, clearRange);
        return station switch
        {
            NodeType.DAZ => ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 120),
            NodeType.Blender => ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 120000, headlessContext),
            NodeType.Max3ds => ExecuteMaxStructuredActionAsync(payload, settings, ct, timeoutMs: 120000),
            NodeType.Unreal => ExecuteUnrealStructuredActionAsync(payload, settings, ct, timeoutMs: 120000),
            NodeType.Unity => ExecuteUnityStructuredActionAsync(payload, settings, ct, timeoutMs: 120000),
            _ => Task.FromResult(new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает apply_baked_animation."))
        };
    }

    private static bool TryGetStringCaseInsensitive(
        IReadOnlyDictionary<string, JsonElement> dict,
        string key,
        out string value)
    {
        if (dict.TryGetValue(key, out var elem) && elem.ValueKind == JsonValueKind.String)
        {
            value = elem.GetString() ?? string.Empty;
            return true;
        }
        value = string.Empty;
        return false;
    }

    private static List<T> DeserializeCollectionMember<T>(
        IReadOnlyDictionary<string, JsonElement> dict,
        params string[] candidateKeys)
    {
        foreach (var key in candidateKeys)
        {
            if (dict.TryGetValue(key, out var elem) && elem.ValueKind == JsonValueKind.Array)
            {
                return JsonSerializer.Deserialize<List<T>>(elem.GetRawText(), SolverJsonOptions) ?? [];
            }
        }
        return [];
    }

    private static NodeType ParseStationToken(string raw, NodeType fallback)
    {
        if (Enum.TryParse<NodeType>(raw, ignoreCase: true, out var parsed))
        {
            return parsed;
        }
        return raw.Trim().ToLowerInvariant() switch
        {
            "daz" or "daz studio" => NodeType.DAZ,
            "blender" => NodeType.Blender,
            "max" or "3ds max" or "max3ds" => NodeType.Max3ds,
            "ue5" or "unreal" or "unreal engine" => NodeType.Unreal,
            "unity" => NodeType.Unity,
            _ => fallback
        };
    }

    private static SkeletonType ParseSkeletonToken(string raw, SkeletonType fallback)
    {
        if (Enum.TryParse<SkeletonType>(raw, ignoreCase: true, out var parsed))
        {
            return parsed;
        }
        var compact = raw.Replace(" ", string.Empty, StringComparison.Ordinal).ToLowerInvariant();
        return compact switch
        {
            "genesis8female" or "genesis8" or "g8f" => SkeletonType.Genesis8Female,
            "genesis8male" or "g8m" => SkeletonType.Genesis8Male,
            "genesis9" or "g9" => SkeletonType.Genesis9,
            "genesis3female" or "genesis3" or "g3f" => SkeletonType.Genesis3Female,
            "genesis3male" or "g3m" => SkeletonType.Genesis3Male,
            "genesis2female" or "g2f" => SkeletonType.Genesis2Female,
            "genesis2male" or "g2m" => SkeletonType.Genesis2Male,
            "genesis1female" or "genesis1" or "genesis" or "g1" or "g1f" => SkeletonType.Genesis1Female,
            "genesis1male" or "g1m" => SkeletonType.Genesis1Male,
            "ue5mannequin" or "ue5" => SkeletonType.Ue5Mannequin,
            "unityhumanoid" or "unity" => SkeletonType.UnityHumanoid,
            "inzoibase" or "inzoi" => SkeletonType.InzoiBase,
            _ => fallback
        };
    }

    public Task<LiveExecutionResult> InspectModKitWorkspaceAsync(
        AppSettings settings,
        PipelineManifest? manifest,
        string? fallbackFbxPath,
        string? fallbackTexturesDir,
        string? fallbackAssetName,
        CancellationToken ct)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            var assetName = !string.IsNullOrWhiteSpace(manifest?.AssetName)
                ? manifest.AssetName
                : (string.IsNullOrWhiteSpace(fallbackAssetName) ? "ModKit_Asset" : fallbackAssetName.Trim());
            var cleanAsset = SanitizeToken(assetName);
            var fbxPath = !string.IsNullOrWhiteSpace(manifest?.FbxFilePath) ? manifest.FbxFilePath : (fallbackFbxPath ?? string.Empty);
            var texDir = !string.IsNullOrWhiteSpace(manifest?.TexturesDir) ? manifest.TexturesDir : (fallbackTexturesDir ?? string.Empty);
            var modKitProjectDir = Path.Combine(settings.ModKitProjectsDir, cleanAsset);
            var stagedFbxPath = Path.Combine(modKitProjectDir, $"{cleanAsset}.fbx");

            var fbxExists = !string.IsNullOrWhiteSpace(fbxPath) && File.Exists(fbxPath);
            var fbxSizeKb = fbxExists ? Math.Round(new FileInfo(fbxPath).Length / 1024.0, 1) : 0.0;

            var texExists = !string.IsNullOrWhiteSpace(texDir) && Directory.Exists(texDir);
            var textureFiles = texExists
                ? Directory.GetFiles(texDir, "*.*", SearchOption.TopDirectoryOnly)
                    .Select(Path.GetFileName)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Cast<string>()
                    .Take(40)
                    .ToList()
                : [];

            var hasDiffuseD = textureFiles.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_D", StringComparison.OrdinalIgnoreCase));
            var hasNormalN = textureFiles.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_N", StringComparison.OrdinalIgnoreCase));
            var hasOrm = textureFiles.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_ORM", StringComparison.OrdinalIgnoreCase));
            var hasMaskM = textureFiles.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_M", StringComparison.OrdinalIgnoreCase));

            var materialSlots = manifest?.MaterialSlots ?? [];
            var invalidSlots = materialSlots.Where(s => !ValidSlotRegex().IsMatch(s)).ToList();
            var unmappedBones = manifest?.UnmappedBones ?? [];

            var issues = new List<string>();
            if (!fbxExists)
                issues.Add($"Рабочий FBX не найден ({(string.IsNullOrWhiteSpace(fbxPath) ? "путь не задан" : fbxPath)}).");
            if (unmappedBones.Count > 0)
                issues.Add($"Немаппированные кости ({unmappedBones.Count}): {string.Join(", ", unmappedBones.Take(15))}");
            if (invalidSlots.Count > 0)
                issues.Add($"Некорректные слоты материалов (пробелы/не-латиница): {string.Join(", ", invalidSlots)}");
            if (!texExists || textureFiles.Count == 0)
            {
                issues.Add("Папка текстур пуста или не указана.");
            }
            else
            {
                if (!hasDiffuseD) issues.Add("Отсутствует BaseColor с суффиксом _D.");
                if (!hasNormalN) issues.Add("Отсутствует DirectX Normal Map с суффиксом _N.");
                if (!hasOrm) issues.Add("Отсутствует упакованная карта _ORM (AO/Roughness/Metallic).");
            }

            var reportObj = new
            {
                assetName,
                assetType = manifest?.AssetType.ToString() ?? "Unknown",
                direction = manifest?.Direction.ToString() ?? "ToModKit",
                fbxPath,
                fbxExists,
                fbxSizeKb,
                texturesDir = texDir,
                texturesDirExists = texExists,
                textureFiles,
                ue5Pbr = new { hasDiffuseD, hasNormalN, hasOrm, hasMaskM },
                materialSlots,
                invalidMaterialSlots = invalidSlots,
                unmappedBones,
                modKitProjectDir,
                modKitProjectDirExists = Directory.Exists(modKitProjectDir),
                stagedFbxPath,
                stagedFbxExists = File.Exists(stagedFbxPath),
                issues
            };

            var summary = issues.Count == 0
                ? $"inZOI ModKit QA [{cleanAsset}]: FBX={(fbxExists ? $"{fbxSizeKb} KB" : "нет")}, текстур={textureFiles.Count} (_D={hasDiffuseD}, _N={hasNormalN}, _ORM={hasOrm}), замечаний нет."
                : $"inZOI ModKit QA [{cleanAsset}]: найдено замечаний ({issues.Count}): {string.Join(" | ", issues.Take(3))}";

            return new LiveExecutionResult(true, summary, string.Empty, JsonSerializer.Serialize(reportObj, JsonOptions));
        }, ct);
    }

    public async Task<LiveExecutionResult> InspectUnityWorkspaceOrLiveAsync(
        AppSettings settings,
        PipelineManifest? manifest,
        string? fallbackFbxPath,
        string? fallbackTexturesDir,
        string? fallbackAssetName,
        CancellationToken ct)
    {
        var live = await InspectUnitySceneAsync(settings, ct).ConfigureAwait(false);
        var assetName = !string.IsNullOrWhiteSpace(manifest?.AssetName)
            ? manifest.AssetName
            : (string.IsNullOrWhiteSpace(fallbackAssetName) ? "Unity_Asset" : fallbackAssetName.Trim());
        var texDir = !string.IsNullOrWhiteSpace(manifest?.TexturesDir) ? manifest.TexturesDir : (fallbackTexturesDir ?? string.Empty);
        var texFiles = !string.IsNullOrWhiteSpace(texDir) && Directory.Exists(texDir)
            ? Directory.GetFiles(texDir, "*.png", SearchOption.TopDirectoryOnly).Select(Path.GetFileName).Where(n => n is not null).Cast<string>().Take(30).ToList()
            : [];

        var hasAlbedo = texFiles.Any(t => t.Contains("_Albedo", StringComparison.OrdinalIgnoreCase));
        var hasNormal = texFiles.Any(t => t.Contains("_Normal", StringComparison.OrdinalIgnoreCase));
        var hasMaskMap = texFiles.Any(t => t.Contains("_MaskMap", StringComparison.OrdinalIgnoreCase));

        var diskReport = new
        {
            assetName,
            unityProjectsDir = settings.UnityProjectsDir,
            liveConnected = live.Ok,
            liveData = live.Ok && !string.IsNullOrWhiteSpace(live.DataJson) ? JsonDocument.Parse(live.DataJson).RootElement : default,
            unityTextures = new { hasAlbedo, hasNormal, hasMaskMap, files = texFiles }
        };

        var summary = live.Ok
            ? $"{live.Output} | Unity текстуры: _Albedo={hasAlbedo}, OpenGL _Normal={hasNormal}, _MaskMap={hasMaskMap}"
            : $"Unity Live Bridge офлайн (:{settings.UnityLivePort}). Ассет [{assetName}] к выгрузке в {settings.UnityProjectsDir} (_Albedo={hasAlbedo}, _Normal={hasNormal}, _MaskMap={hasMaskMap}).";
        return new LiveExecutionResult(true, summary, string.Empty, JsonSerializer.Serialize(diskReport, JsonOptions));
    }

    private static async Task<(bool Ok, string Detail)> PingTcpBridgeAsync(int port, CancellationToken ct)
    {
        var res = await SendTcpCommandAsync(port, new { cmd = "ping" }, ct, timeoutMs: 1200).ConfigureAwait(false);
        return res.Ok
            ? (true, string.IsNullOrWhiteSpace(res.Output) ? $"Online (:{port})" : res.Output)
            : (false, $"Offline (:{port})");
    }

    private static async Task<LiveExecutionResult> SendTcpCommandAsync(
        int port,
        object payload,
        CancellationToken ct,
        int timeoutMs = 60000)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(timeoutMs);

            using var client = new TcpClient();
            await client.ConnectAsync("127.0.0.1", port, cts.Token).ConfigureAwait(false);

            await using var stream = client.GetStream();
            var requestLine = JsonSerializer.Serialize(payload) + "\n";
            var reqBytes = Encoding.UTF8.GetBytes(requestLine);
            await stream.WriteAsync(reqBytes, cts.Token).ConfigureAwait(false);
            await stream.FlushAsync(cts.Token).ConfigureAwait(false);

            using var reader = new StreamReader(stream, Encoding.UTF8);
            var responseLine = await reader.ReadLineAsync(cts.Token).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(responseLine))
            {
                return new LiveExecutionResult(false, string.Empty, $"Пустой ответ от порта {port}.");
            }

            var parsed = JsonSerializer.Deserialize<BridgeWireResponse>(responseLine, JsonOptions);
            if (parsed is null)
            {
                return new LiveExecutionResult(false, string.Empty, "Некорректный JSON от Live Bridge.");
            }

            var dataJson = parsed.Data.HasValue && parsed.Data.Value.ValueKind != JsonValueKind.Null
                ? JsonSerializer.Serialize(parsed.Data.Value, JsonOptions)
                : null;
            return new LiveExecutionResult(parsed.Ok, parsed.Output, parsed.Error, dataJson);
        }
        catch (Exception ex)
        {
            return new LiveExecutionResult(
                false,
                string.Empty,
                $"Нет подключения к порту 127.0.0.1:{port} ({ex.Message}). Убедитесь, что Live-аддон/слушатель запущен в редакторе.");
        }
    }

    private static string GetDazBridgeDir()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var dir = Path.Combine(appData, "Universal3DHub", "LiveBridge");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static (bool Ok, string Detail) CheckDazWatchStatus()
    {
        var hbPath = Path.Combine(GetDazBridgeDir(), "daz_heartbeat.txt");
        if (!File.Exists(hbPath))
        {
            return (false, "Queue / CLI (daz_live_exec.dsa)");
        }

        var age = DateTime.UtcNow - File.GetLastWriteTimeUtc(hbPath);
        return age.TotalSeconds < 30.0
            ? (true, "Live Watch активен")
            : (false, "Queue / CLI (daz_live_exec.dsa)");
    }

    private async Task<LiveExecutionResult> SendDazBridgePayloadAsync(
        object commandPayload,
        AppSettings settings,
        int timeoutSeconds,
        CancellationToken ct)
    {
        var bridgeDir = GetDazBridgeDir();
        var cmdPath = Path.Combine(bridgeDir, "daz_command.json");
        var resPath = Path.Combine(bridgeDir, "daz_result.json");
        var cmdId = Guid.NewGuid().ToString("N");

        if (File.Exists(resPath))
        {
            File.Delete(resPath);
        }

        var rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(JsonSerializer.Serialize(commandPayload)) ?? [];
        rawDict["id"] = cmdId;
        var payloadJson = JsonSerializer.Serialize(rawDict, JsonOptions);
        await File.WriteAllTextAsync(cmdPath, payloadJson, ct).ConfigureAwait(false);

        var (watchActive, _) = CheckDazWatchStatus();
        if (!watchActive)
        {
            var dazScript = Path.Combine(settings.ScriptsDirectory, "daz_live_exec.dsa");
            if (File.Exists(settings.DazExePath) && File.Exists(dazScript))
            {
                // Запускаем отвязанно (/min) через скрытый cmd, чтобы при закрытии временного лаунчера Windows не возвращала фокус окну Hub поверх DAZ
                try
                {
                    using var launcher = new System.Diagnostics.Process
                    {
                        StartInfo = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "cmd.exe",
                            Arguments = $"/c start \"\" /min \"{settings.DazExePath}\" \"{dazScript}\"",
                            WorkingDirectory = settings.WorkspaceRoot,
                            CreateNoWindow = true,
                            UseShellExecute = false
                        }
                    };
                    launcher.Start();
                }
                catch
                {
                    _ = _processRunner.LaunchGuiProcess(settings.DazExePath, [dazScript], settings.WorkspaceRoot, null, out _);
                }
            }
            else
            {
                return new LiveExecutionResult(
                    false,
                    string.Empty,
                    $"Команда записана в {cmdPath}, но DAZ Live Watch не активен. Запустите Scripts/daz_live_exec.dsa внутри DAZ Studio.");
            }
        }

        var deadline = DateTime.UtcNow.AddSeconds(Math.Max(15, timeoutSeconds));
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            if (File.Exists(resPath))
            {
                try
                {
                    var raw = await File.ReadAllTextAsync(resPath, ct).ConfigureAwait(false);
                    var parsed = JsonSerializer.Deserialize<BridgeWireResponse>(raw, JsonOptions);
                    if (parsed is not null && (string.IsNullOrEmpty(parsed.Id) || parsed.Id == cmdId))
                    {
                        var dataJson = parsed.Data.HasValue && parsed.Data.Value.ValueKind != JsonValueKind.Null
                            ? JsonSerializer.Serialize(parsed.Data.Value, JsonOptions)
                            : null;
                        return new LiveExecutionResult(parsed.Ok, parsed.Output, parsed.Error, dataJson);
                    }
                }
                catch (IOException)
                {
                    // Файл еще дописывается DAZ Studio — подождем следующую итерацию
                }
            }
            await Task.Delay(200, ct).ConfigureAwait(false);
        }

        return new LiveExecutionResult(
            false,
            string.Empty,
            $"Таймаут ожидания ответа от DAZ Studio ({timeoutSeconds} с). Запустите Scripts/daz_live_exec.dsa в открытом окне DAZ.");
    }

    private static string SanitizeToken(string raw)
    {
        var cleaned = Regex.Replace(raw.Trim(), @"[^A-Za-z0-9_\-]+", "_");
        return string.IsNullOrWhiteSpace(cleaned) ? "ModKit_Asset" : cleaned;
    }

    [GeneratedRegex(@"^[A-Za-z0-9_]+$")]
    private static partial Regex ValidSlotRegex();
}
```

### `PROMT.md` (134 строк)

```markdown
# PROMT.md — План этапа: Математический движок анимации, морфинга и физики (`AnimationSolverService`)

> **Статус этапа:** Завершён (`T-020`–`T-026`: `249/249` тестов `STATUS: PASS`, `0` ошибок, `0` предупреждений).
> **Стартовая инструкция для следующего агента:**
> *«Этап `AnimationSolverService` (`T-020`–`T-026`) полностью завершён и принят (`249/249` тестов `STATUS: PASS` по `verify.ps1`). Ожидается постановка задач следующего этапа от пользователя.»*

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

- **[x] Шаг 2 (`T-021`) — Модели солвера и ядро `AnimationSolverService` (калибровка длин, интерполяция, Multi-Limb IK)**
  - *Файлы:* `Universal3DHub/Universal3DHub/Models/AnimationSolverModels.cs`, `Universal3DHub/Universal3DHub/Services/AnimationSolverService.cs`, `Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs`.
  - *Содержание:* Создать декларативные контракты (`BioTransitionRequest`, `ScenePoseHierarchy`, `BakedAnimationTrack`); реализовать потокобезопасное ядро на `System.Numerics`: динамическую калибровку длин костей по мировым координатам после морфинга, `Quaternion.Slerp` / `Squad` + кривые (`linear`, `ease_in_out_cubic`, `ease_in_out_back`), волновую задержку `spineChain` (2–4 кадра на 30 FPS) и аналитический `SolveMultiLimbIK` для `0 / 2 / 4 / 6–8` конечностей с `Pole Vector` и `floor_level`.
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — `STATUS: PASS` (`0` ошибок/предупреждений, `225/225` тестов зелёные).

- **[x] Шаг 3 (`T-022`) — Процедурная анатомия (хвост/нага, крылья), авто-JCM, пружинная физика, сокеты и конвертер станций**
  - *Файлы:* `Universal3DHub/Universal3DHub/Services/AnimationSolverService.cs`, `Universal3DHub/Universal3DHub/Models/AnimationSolverModels.cs`, `Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs`.
  - *Содержание:* Дополнить солвер: `SolveProceduralAnatomy` (бегущая синусоида хвоста/наги/щупалец с защитой от проваливания под `floor_level`; маховая биомеханика крыльев с задержкой перьев), `SolvePoseDrivenMorphs` (`SmoothStep` по `poseDrivenJcmRules` для тела и одежды), `ApplyProceduralPhysics` (`breathing`, полунеявный Эйлер Spring-Damper + `chain_delay` + `min_inward_angle_deg`, маятниковая физика украшений), `SolveRigidSockets` ($M_{local} = M_{parent}^{-1} \cdot M_{prop}$) и `ConvertTrackForStation` под все 5 станций (Эйлер/Кватернионы, оси, масштаб `0.01` для Unity).
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — `STATUS: PASS` (`0` ошибок, `231/231` тестов зелёные; три предупреждения `xUnit2012` устранены заменой на `Assert.Contains`).

- **[x] Шаг 4 (`T-023`) — Унификация в `LiveBridgeService.cs` + приёмники DAZ (`daz_live_exec.dsa`) и Blender (`blender_live_addon.py`)**
  - *Файлы:* `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`, `Scripts/daz_live_exec.dsa`, `Scripts/blender_live_addon.py`, `Universal3DHub/Universal3DHub.Tests/`.
  - *Содержание:* Добавить в `LiveBridgeService.cs` единые методы `CaptureScenePoseHierarchyAsync` и `ApplyBakedAnimationAsync`; реализовать оба обработчика в `daz_live_exec.dsa` (строго ES5, захват фигуры/одежды/пропсов, словарь кэша `DzNode`/`DzProperty` до цикла, `beginUndo()/acceptUndo()`) и `blender_live_addon.py` (`bpy.app.timers`, `undo_push`, Slotted Actions Blender 4.4–5.x, `shape_keys.key_blocks` тела и одежды).
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — `STATUS: PASS` (`0` ошибок/предупреждений, `236/236` тестов зелёные).

- **[x] Шаг 5 (`T-024`) — Приёмники для 3ds Max (`max_live_listener.py`), UE5 (`ue5_live_bridge.py`) и Unity (`UnityLiveBridge.cs`)**
  - *Файлы:* `Scripts/max_live_listener.py`, `Scripts/ue5_live_bridge.py`, `Scripts/UnityLiveBridge.cs`, `Universal3DHub/Universal3DHub.Tests/`.
  - *Содержание:* Реализовать команды захвата иерархии (`capture_scene_pose_hierarchy`) и пакетного запекания ключей костей/пропсов/морфов (`apply_baked_animation`) в `max_live_listener.py` (`with pymxs.undo` / `with pymxs.animate`, `Morpher`), `ue5_live_bridge.py` (Slate post-tick + `ScopedEditorTransaction`, `AnimSequence`/`MorphTarget`) и `UnityLiveBridge.cs` (`EditorApplication.update`, `Undo`, `AnimationClip.SetCurve`, `Y-Up`/`0.01f`, `SkinnedMeshRenderer` BlendShapes).
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — `STATUS: PASS` (`0` ошибок/предупреждений включая `SyntaxWarning`, `240/240` тестов зелёные).

- **[x] Шаг 6 (`T-025`) — Интеграция `solve_bio_transition` в `AiCopilotViewModel.cs`, `ContextLoaderService.cs` и 6 скиллов `Docs/skills/`**
  - *Файлы:* `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs`, `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs`, `Docs/skills/creative_animation_timeline.md`, `Docs/skills/daz_animation_and_mocap.md`, `Docs/skills/daz_cross_gen_clothing.md`, `Docs/skills/creative_proportions_fantasy.md`, `Docs/skills/ue5_rigging_and_materials.md`, `Docs/skills/unity_humanoid_and_urp.md`, `Universal3DHub/Universal3DHub.Tests/ContextLoaderAndCopilotTests.cs`.
  - *Содержание:* Перехватывать JSON-интент `solve_bio_transition` в `AiCopilotViewModel.cs` на любой из 5 активных станций (выгрузка VRAM при необходимости → `CaptureScenePoseHierarchyAsync` → `AnimationSolverService` → `ApplyBakedAnimationAsync` → сводка в чат по кадрам/костям/сокетам/морфам и времени расчёта); добавить описание `solve_bio_transition` в `ContextLoaderService.cs` (без изменения числа файлов `Docs/`, сохраняя `20` документов / `16` скиллов) и эталонный JSON-контракт во все 6 указанных скиллов.
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — `STATUS: PASS` (`0` ошибок, `242/242` тестов зелёные; 2 предупреждения `CS8619` в `ContextLoaderAndCopilotTests.cs` устранены).

- **[x] Шаг 7 (`T-026`) — Полный регрессионный набор xUnit-тестов в `Universal3DHub.Tests` и финальная приёмка этапа**
  - *Файлы:* `Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs`, `Universal3DHub/Universal3DHub.Tests/LiveBridgeAnimationContractTests.cs`, `handoff/ROADMAP.md`, `handoff/KNOWN-ISSUES.md`, `handoff/STATE.json`.
  - *Содержание:* Довести покрытие тестами до полного по всем требованиям: калибровка длин костей после морфинга и Multi-Limb IK (0, 2, 4, 6/8 конечностей), волна хвоста/наги и мах крыльев, жёсткий сокет пропса в руке при вращении кисти (со смещением и без), триггер JCM-морфов, пружинная физика одежды и маятник украшений, конвертация координат между всеми 5 движками, TCP-loopback и проверка контрактов всех 5 мостов.
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — `STATUS: PASS` (`0` ошибок, `0` предупреждений, `249/249` тестов зелёные).

---

## 5. Правило завершения каждого шага

После выполнения очередного шага агент обязан:
1. Запустить проверку (`pwsh tools/verify.ps1` на Windows или `py_compile`/JSON/пакет в облаке) и зафиксировать итог в `logs/build.txt` и `handoff/KNOWN-ISSUES.md`.
2. Отметить выполненный шаг `[x]` в `PROMT.md` и `handoff/ROADMAP.md`, а следующий перевести в `[-> В РАБОТЕ]`.
3. Обновить `handoff/STATE.json` (`task`, `turn` строго `"agent"` или `"gemini"`, `comment`), подготовить папку `handoff/tasks/<NEXT_ID>/` (`brief.md`, `files.txt`, `python tools/make_bundle.py <NEXT_ID>`) и остановиться для проверки пользователем.
```

### `handoff/ROADMAP.md` (30 строк)

```markdown
# Очередь задач — Этап `AnimationSolverService`

Порядок — приоритет. Задача берётся в работу только когда `handoff/STATE.json` свободен (`turn` = `"agent"` или `"gemini"`).
Детальный архитектурный контракт и эталонный JSON `solve_bio_transition` описаны в корневом **`PROMT.md`**.

## В работе

- *(Этап `AnimationSolverService` (`T-020`..`T-026`) полностью завершён — открытых задач в очереди нет.)*

## Выполнено на этапе

- **T-020 (Шаг 1)** `[x]` — Расширение `bone_mapping.json` (`v3.1.0`), `BoneMappingModels.cs`, `BoneMappingService.cs`, `BoneMappingServiceTests.cs` (`STATUS: PASS`, `220/220` тестов).
- **T-021 (Шаг 2)** `[x]` — Модели солвера `AnimationSolverModels.cs`, ядро `AnimationSolverService.cs` (калибровка длин, `Slerp`/`Squad` + easing, волна `spineChain`, Multi-Limb Analytical IK для `0/2/4/8` конечностей) и `AnimationSolverServiceTests.cs` (`STATUS: PASS`, `225/225` тестов).
- **T-022 (Шаг 3)** `[x]` — Генераторы анатомии (`tail_wave`, `wing_flap`), авто-триггер `poseDrivenJcmRules`, физика (`breathing`, Spring-Damper + Chain Delay, `jewelry_pendulums`), жёсткие сокеты пропсов (`SolveRigidSockets`) и `ConvertTrackForStation` под 5 станций (`STATUS: PASS`, `231/231` тестов).
- **T-023 (Шаг 4)** `[x]` — Единые методы `CaptureScenePoseHierarchyAsync` и `ApplyBakedAnimationAsync` в `LiveBridgeService.cs` + приёмники DAZ (`daz_live_exec.dsa`, строго ES5, `beginUndo/acceptUndo`) и Blender (`blender_live_addon.py`, Slotted Actions) (`STATUS: PASS`, `236/236` тестов).
- **T-024 (Шаг 5)** `[x]` — Приёмники `capture_scene_pose_hierarchy` и `apply_baked_animation` в 3ds Max (`max_live_listener.py`), UE5 (`ue5_live_bridge.py`) и Unity (`UnityLiveBridge.cs`) + контрактные тесты (`STATUS: PASS`, `240/240` тестов).
- **T-025 (Шаг 6)** `[x]` — Перехват `solve_bio_transition` в `AiCopilotViewModel.cs`, обновление `ContextLoaderService.cs` (`20` документов / `16` скиллов), эталонный JSON-контракт в 6 скиллах `Docs/skills/` и интеграционные тесты (`STATUS: PASS`, `242/242` тестов; 2 предупреждения `CS8619` устранены).
- **T-026 (Шаг 7)** `[x]` — Полный регрессионный набор xUnit-тестов солвера, физики, сокетов, TCP-мостов и кросс-движковой конвертации + финальная приёмка этапа по `pwsh tools/verify.ps1` (`STATUS: PASS`, `0` ошибок, `0` предупреждений, `249/249` тестов).

## Следующие шаги очереди (по порядку)

| ID | Шаг | Зачем | Основные файлы |
|---|---|---|---|
| — | Завершено | Все шаги этапа `T-020`..`T-026` выполнены и приняты (`249/249 PASS`) | `PROMT.md`, `handoff/` |

## Правила ведения

- Один шаг (`T-02X`) — один патч — одна проверка `pwsh tools/verify.ps1`.
- Значение `turn` в `handoff/STATE.json` всегда строго `"agent"` или `"gemini"`.
- Предыдущий этап (`T-001`–`T-019b` + `T-009`, `200/200` PASS) полностью завершён и архивирован.
```

### `handoff/KNOWN-ISSUES.md` (8 строк)

```markdown
# Известные проблемы

Список того, что **сейчас не проходит проверку**. Каждая строка — либо открытая задача, либо осознанное исключение с причиной.
CI (`verify.ps1`) гоняет полный набор тестов; при чистом старте нового этапа открытых сбоев нет.

| ID | Что | Статус | Задача |
|---|---|---|---|
| — | Нет открытых сбоев по итогам этапа `AnimationSolverService` (`T-020`–`T-026`): `verify.ps1` `STATUS: PASS`, `0` ошибок, `0` предупреждений, `249/249` тестов зелёные | Чисто (`T-026`) | T-026 |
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