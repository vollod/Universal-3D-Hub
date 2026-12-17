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
