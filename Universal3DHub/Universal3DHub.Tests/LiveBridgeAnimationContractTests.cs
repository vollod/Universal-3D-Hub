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

