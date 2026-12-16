using System.IO;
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
