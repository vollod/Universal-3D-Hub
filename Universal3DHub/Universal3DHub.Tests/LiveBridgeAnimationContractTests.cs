using System.IO;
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
}
