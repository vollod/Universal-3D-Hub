# Контекст задачи

### `Universal3DHub/Universal3DHub/Models/AppSettings.cs` (строки 27-42 из 283)

```csharp
    // Исполняемые файлы 3D-пакетов и личные библиотеки DAZ
    public string BlenderExePath { get; set; } = @"C:\Program Files\Blender Foundation\Blender 4.2\blender.exe";
    public string MaxExePath { get; set; } = @"C:\Program Files\Autodesk\3ds Max 2024\3dsmax.exe";
    public string MaxBatchExePath { get; set; } = @"C:\Program Files\Autodesk\3ds Max 2024\3dsmaxbatch.exe";
    public string DazExePath { get; set; } = @"C:\Program Files\DAZ 3D\DAZStudio4\DAZStudio.exe";
    public string DazCustomLibrary1Dir { get; set; } = string.Empty;
    public string DazCustomLibrary2Dir { get; set; } = string.Empty;
    public string ModKitProjectsDir { get; set; } = @"D:\inZOI_ModKit\Projects";
    public string UnrealProjectsDir { get; set; } = @"D:\UE5_Projects\Imported";
    public string UnityProjectsDir { get; set; } = @"D:\Unity_Projects\MyProject\Assets\Imported";

    // Эталонные FBX-меши и скелет inZOI для автоподгонки одежды и переноса весов (Этап 3)
    public string ZoiFemaleBodyFbxPath { get; set; } = @"D:\inZOI_ModKit\Reference\Zoi_Female_Body.fbx";
    public string ZoiMaleBodyFbxPath { get; set; } = @"D:\inZOI_ModKit\Reference\Zoi_Male_Body.fbx";
    public string ZoiBaseSkeletonFbxPath { get; set; } = @"D:\inZOI_ModKit\Reference\Zoi_Base_Skeleton.fbx";

```

### `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs` (строки 80-125 из 499)

```csharp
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

    public Task<LiveExecutionResult> SearchDazLibraryAsync(string query, AppSettings settings, CancellationToken ct, int limit = 25)
    {
        var priorityDirs = new[] { settings.DazCustomLibrary1Dir, settings.DazCustomLibrary2Dir }
            .Where(d => !string.IsNullOrWhiteSpace(d) && Directory.Exists(d))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return SendDazBridgePayloadAsync(
            new { action = "search_library", query, limit, priorityDirs },
            settings,
            timeoutSeconds: 30,
            ct);
    }

    public Task<LiveExecutionResult> SearchDazMorphsAsync(string query, string target, AppSettings settings, CancellationToken ct, int limit = 40)
    {
        return SendDazBridgePayloadAsync(
            new { action = "search_morphs", query, target, limit },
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

```

### `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs` (строки 1195-1220 из 1909)

```csharp
            AddSystemNote(report, targetContext);
            return (report, true);
        }

        // --- DAZ Tools ---
        if (toolLower == "search_morphs")
        {
            var target = string.Empty;
            try
            {
                using var doc = JsonDocument.Parse(req.RawJson);
                if (doc.RootElement.TryGetProperty("target", out var tProp))
                {
                    target = tProp.GetString() ?? string.Empty;
                }
            }
            catch
            {
                // Необязательный параметр target
            }

            _appendMainLog($"[DAZ Agent {step}/{maxSteps}] Быстрый поиск морфов в памяти сцены: '{req.Query}'...");
            var res = await _liveBridge.SearchDazMorphsAsync(req.Query, target, settings, CancellationToken.None);
            if (res.Ok)
            {
                AddSystemNote($"[DAZ Agent {step}/{maxSteps}] Поиск морфов '{req.Query}': {res.Output}", CopilotContext.DAZ);
```

### `Scripts/daz_live_exec.dsa` (строки 340-440 из 916)

```javascript
    }

    function searchContentLibrary(sQuery, nLimit, aPriorityDirs, sBridgeDir) {
        var oContentMgr = App.getContentMgr();
        if (!oContentMgr && !(aPriorityDirs && aPriorityDirs.length > 0)) {
            return { query: sQuery, error: "ContentMgr недоступен", matches: [] };
        }

        var aTokens = String(sQuery || "").toLowerCase().replace(/[,;|]+/g, " ").split(/\s+/);
        var aCleanTokens = [];
        for (var t = 0; t < aTokens.length; t++) {
            if (aTokens[t]) aCleanTokens.push(aTokens[t]);
        }

        // Собираем корни поиска: если пользователь задал личные библиотеки в Настройках — ищем ТОЛЬКО в них!
        var aSearchRoots = [];
        if (aPriorityDirs instanceof Array) {
            for (var p = 0; p < aPriorityDirs.length; p++) {
                var sCustom = String(aPriorityDirs[p] || "").trim().replace(/\\/g, "/");
                if (sCustom && (new DzDir(sCustom)).exists()) {
                    aSearchRoots.push(sCustom);
                }
            }
        }

        var bUsedPriorityOnly = aSearchRoots.length > 0;
        if (!bUsedPriorityOnly && oContentMgr) {
            var nDirs = oContentMgr.getNumContentDirectories();
            for (var d = 0; d < nDirs; d++) {
                var sMapped = String(oContentMgr.getContentDirectoryPath(d) || "").replace(/\\/g, "/");
                if (sMapped) aSearchRoots.push(sMapped);
            }
        }

        var aMatches = [];
        var nMaxMatches = nLimit || 25;
        var nScanned = 0;
        var nMaxScan = 4000;
        var nStartMs = Date.now();
        var nBudgetMs = 6000;
        var bTimedOut = false;

        for (var r = 0; r < aSearchRoots.length && aMatches.length < nMaxMatches && nScanned < nMaxScan; r++) {
            var sRoot = aSearchRoots[r];
            var aQueue = [""];
            while (aQueue.length > 0 && aMatches.length < nMaxMatches && nScanned < nMaxScan) {
                if ((Date.now() - nStartMs) > nBudgetMs) {
                    bTimedOut = true;
                    break;
                }
                var sRelDir = aQueue.shift();
                var sAbsDir = sRelDir ? (sRoot + "/" + sRelDir) : sRoot;
                var oDir = new DzDir(sAbsDir);
                if (!oDir.exists()) continue;

                var aFiles = oDir.entryList(["*.duf", "*.dsa", "*.dhdm"], DzDir.Files);
                for (var f = 0; f < aFiles.length && aMatches.length < nMaxMatches; f++) {
                    nScanned++;
                    if (sBridgeDir && (nScanned % 250 === 0)) {
                        writeHeartbeat(sBridgeDir);
                    }
                    var sRelFile = sRelDir ? (sRelDir + "/" + aFiles[f]) : aFiles[f];
                    var sLower = sRelFile.toLowerCase();

                    var bHit = (aCleanTokens.length === 0);
                    if (!bHit) {
                        bHit = true;
                        for (var k = 0; k < aCleanTokens.length; k++) {
                            if (sLower.indexOf(aCleanTokens[k]) === -1) {
                                bHit = false;
                                break;
                            }
                        }
                    }

                    if (bHit) {
                        aMatches.push({
                            fileName: aFiles[f],
                            relativePath: sRelFile,
                            fullPath: sRoot + "/" + sRelFile,
                            libraryRoot: sRoot
                        });
                    }
                }

                var aSubDirs = oDir.entryList(DzDir.Dirs | DzDir.NoDotAndDotDot);
                for (var sd = 0; sd < aSubDirs.length; sd++) {
                    var sSubName = aSubDirs[sd];
                    var sSubLower = sSubName.toLowerCase();
                    if (sSubLower === "data" || sSubLower === "runtime" || sSubLower === ".git" || sSubLower === "cloud" || sSubLower === "thumbnails") {
                        continue;
                    }
                    aQueue.push(sRelDir ? (sRelDir + "/" + sSubName) : sSubName);
                }
            }
            if (bTimedOut) break;
        }

        if (sBridgeDir) writeHeartbeat(sBridgeDir);
        return {
            query: sQuery,
```

### `Universal3DHub/Universal3DHub.Tests/ContextLoaderAndCopilotTests.cs` (210 строк)

```csharp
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
    public void ContextLoader_LoadsAll19KnowledgeDocumentsIncluding15Skills()
    {
        var settings = new AppSettings
        {
            WorkspaceRoot = ResolveWorkspaceRootWithDocs()
        };

        var loader = new ContextLoaderService();
        loader.Reload(settings);

        Assert.Equal(19, loader.LoadedDocuments.Count);
        Assert.Equal(15, loader.LoadedDocuments.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase)));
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
```
