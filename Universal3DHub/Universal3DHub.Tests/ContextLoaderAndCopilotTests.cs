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
    public void ContextLoader_LoadsAll21KnowledgeDocumentsIncluding17Skills()
    {
        var settings = new AppSettings
        {
            WorkspaceRoot = ResolveWorkspaceRootWithDocs()
        };

        var loader = new ContextLoaderService();
        loader.Reload(settings);

        Assert.Equal(21, loader.LoadedDocuments.Count);
        Assert.Equal(17, loader.LoadedDocuments.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase)));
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

        Assert.Equal(21, loader.LoadedDocuments.Count);
        Assert.Equal(17, loader.LoadedDocuments.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase)));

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

    [Fact]
    public async Task FloatingAgentStepStatus_And_LatestAgentOutputText_TrackStationSwitchToolAndClear()
    {
        var docsRoot = ResolveWorkspaceRootWithDocs();
        var mappingPath = ResolveBoneMappingFileForTests();
        var settings = new AppSettings
        {
            WorkspaceRoot = docsRoot,
            BoneMappingFilePath = mappingPath,
            UnloadModelBeforeHeavy3DStep = false,
            AutoYieldTo3DEditor = false
        };

        var processRunner = new ProcessRunnerService();
        using var localAi = new LocalAiService(processRunner);
        var vm = new AiCopilotViewModel(
            () => settings,
            () => null,
            () => null,
            () => new DraftAssetSnapshot("FloatingTest", AssetType.Character, TransferDirection.ToModKit, SkeletonType.Genesis8Female, SkeletonType.InzoiBase, string.Empty, string.Empty),
            localAi,
            processRunner,
            _ => { },
            _ => { });

        Assert.Contains("DAZ", vm.FloatingAgentStepStatus, StringComparison.Ordinal);

        vm.SelectedContext = CopilotContext.Blender;
        Assert.Contains("Blender", vm.FloatingAgentStepStatus, StringComparison.Ordinal);

        Assert.True(vm.HasLatestAgentOutput);

        var modKitRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.ModKit,
            """
            ```agent_tool
            {"action":"solve_bio_transition"}
            ```
            """,
            settings);
        Assert.Contains("[ОШИБКА solve_bio_transition]", modKitRes.Observation, StringComparison.Ordinal);

        Assert.True(vm.ClearChatCommand.CanExecute(null));
        vm.ClearChatCommand.Execute(null);
        Assert.False(vm.HasLatestAgentOutput);
        Assert.Equal(string.Empty, vm.LatestAgentOutputText);
        Assert.Contains("Blender", vm.FloatingAgentStepStatus, StringComparison.Ordinal);
    }
}

