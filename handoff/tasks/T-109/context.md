# Контекст задачи

### `Universal3DHub/Universal3DHub.Tests/StationCapabilitiesAndModKitTests.cs` (строки 1-350 из 483)

```csharp
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.Services.Nodes;
using Universal3DHub.ViewModels;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class StationCapabilitiesAndModKitTests : IDisposable
{
    private readonly string _tempRoot;

    public StationCapabilitiesAndModKitTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"U3DH_ParityTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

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
    public void StationCapabilities_CoversAllSixStationsWithExpectedAxesAndExecRules()
    {
        var all = LiveBridgeService.GetAllStationCapabilities();
        Assert.Equal(6, all.Count);
        Assert.Contains(all, c => c.Station == NodeType.DAZ);
        Assert.Contains(all, c => c.Station == NodeType.Blender);
        Assert.Contains(all, c => c.Station == NodeType.Max3ds);
        Assert.Contains(all, c => c.Station == NodeType.ModKit);
        Assert.Contains(all, c => c.Station == NodeType.Unreal);
        Assert.Contains(all, c => c.Station == NodeType.Unity);

        var unity = LiveBridgeService.GetStationCapabilities(NodeType.Unity);
        Assert.False(unity.SupportsExec);
        Assert.True(unity.SupportsDirectExportFbx);
        Assert.True(unity.SupportsCaptureQaViews);
        Assert.True(unity.SupportsDirectSceneQa);
        Assert.Equal("+Y", unity.UpAxis);
        Assert.Equal(100.0, unity.UnitScaleCm);
        Assert.Equal("OpenGL", unity.NormalConvention);

        var modkit = LiveBridgeService.GetStationCapabilities(NodeType.ModKit);
        Assert.False(modkit.SupportsExec);
        Assert.False(modkit.SupportsDirectExportFbx);
        Assert.False(modkit.SupportsCaptureQaViews);
        Assert.False(modkit.SupportsDirectSceneQa);
        Assert.True(modkit.SupportsBlenderHeadlessFallback);
        Assert.Equal("+Z", modkit.UpAxis);
        Assert.Equal("DirectX", modkit.NormalConvention);
        Assert.Equal("export_modkit_fbx", modkit.BlenderFallbackExportAction);

        var ue5 = LiveBridgeService.GetStationCapabilities(NodeType.Unreal);
        Assert.True(ue5.SupportsExec);
        Assert.True(ue5.SupportsDirectExportFbx);
        Assert.True(ue5.SupportsCaptureQaViews);
        Assert.Equal("+Z", ue5.UpAxis);
        Assert.Equal(1.0, ue5.UnitScaleCm);
        Assert.Equal("DirectX", ue5.NormalConvention);

        var daz = LiveBridgeService.GetStationCapabilities(NodeType.DAZ);
        Assert.True(daz.SupportsExec);
        Assert.Equal("+Y", daz.UpAxis);
        Assert.Equal("OpenGL", daz.NormalConvention);

        Assert.Null(StationCapabilities.ForContext(CopilotContext.General));
        Assert.NotNull(StationCapabilities.ForContext(CopilotContext.Blender));
    }

    [Fact]
    public void ShouldFallbackToBlenderHeadless_RespectsCapabilityMatrixAndOfflineErrors()
    {
        var fakeBlenderExe = Path.Combine(_tempRoot, "blender.exe");
        var fakeBlendScene = Path.Combine(_tempRoot, "scene.blend");
        File.WriteAllText(fakeBlenderExe, string.Empty);
        File.WriteAllText(fakeBlendScene, string.Empty);

        var settings = new AppSettings
        {
            BlenderExePath = fakeBlenderExe
        };
        var headlessCtx = new BlenderHeadlessContext(SceneBlendPath: fakeBlendScene);

        // ModKit не имеет прямых capture_qa_views/export_fbx/validate_scene_qa -> автоматический fallback в Blender headless
        Assert.True(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.ModKit, "capture_qa_views", null, settings, headlessCtx));
        Assert.True(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.ModKit, "export_fbx", null, settings, headlessCtx));
        Assert.True(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.ModKit, "validate_scene_qa", null, settings, headlessCtx));
        Assert.False(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.ModKit, "exec", null, settings, headlessCtx));

        // Unity export_fbx без установленного com.unity.formats.fbx (packageMissing) -> fallback даже без локального .blend
        var packageMissingRes = new LiveExecutionResult(false, string.Empty, "Пакет Unity FBX Exporter не установлен", "{\"packageMissing\":true}");
        Assert.True(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.Unity, "export_fbx", packageMissingRes, settings, null));
        Assert.False(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.Unity, "exec", packageMissingRes, settings, headlessCtx));

        // UE5 офлайн при наличии .blend контекста -> fallback, но при успешном прямом ответе или без контекста -> false
        var offlineUe5Res = new LiveExecutionResult(false, string.Empty, "Нет подключения к порту 17348");
        var okUe5Res = new LiveExecutionResult(true, "OK", string.Empty);
        Assert.True(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.Unreal, "export_fbx", offlineUe5Res, settings, headlessCtx));
        Assert.False(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.Unreal, "export_fbx", offlineUe5Res, settings, null));
        Assert.False(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.Unreal, "export_fbx", okUe5Res, settings, headlessCtx));
    }

    [Fact]
    public void ContextLoader_BuildCopilotSystemPrompt_InjectsOnlyActiveStationCapabilities()
    {
        var docsRoot = ResolveWorkspaceRootWithDocs();
        var settings = new AppSettings { WorkspaceRoot = docsRoot };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var unityPrompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Unity,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true);

        Assert.Contains("ПРОФИЛЬ АКТИВНОЙ СТАНЦИИ (Unity Editor / Unity)", unityPrompt, StringComparison.Ordinal);
        Assert.Contains("upAxis=+Y, forwardAxis=+Z, 1 unit = 100 cm, нормали=OpenGL", unityPrompt, StringComparison.Ordinal);
        Assert.Contains("validate_unity_asset", unityPrompt, StringComparison.Ordinal);
        Assert.Contains("export_station_fbx", unityPrompt, StringComparison.Ordinal);
        Assert.Contains("capture_qa_views", unityPrompt, StringComparison.Ordinal);
        Assert.Contains("ОГРАНИЧЕНИЕ: Прямое выполнение произвольного кода (exec)", unityPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain("ПРОФИЛЬ АКТИВНОЙ СТАНЦИИ (Unreal Engine 5", unityPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain("ПРОФИЛЬ АКТИВНОЙ СТАНЦИИ (DAZ Studio", unityPrompt, StringComparison.Ordinal);

        var generalPrompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.General,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true);

        Assert.DoesNotContain("ПРОФИЛЬ АКТИВНОЙ СТАНЦИИ (", generalPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PrepareModKitPackageAsync_ConvertsDirectXNormals_ValidatesUcx_AndWritesQaReport()
    {
        var jobDir = Path.Combine(_tempRoot, "JobModKitPass");
        var texDir = Path.Combine(jobDir, "Textures");
        var modKitDir = Path.Combine(_tempRoot, "ModKitProjects");
        Directory.CreateDirectory(texDir);

        var fbxPath = Path.Combine(jobDir, "BenchProp.fbx");
        File.WriteAllText(
            fbxPath,
            """
            ; FBX 7.4.0 project file
            Model: 1001, "Model::root", "Null" {
                Properties70: {
                    P: "Lcl Translation", "Lcl Translation", "", "A", 0, 0, 0
                }
            }
            Model: 1002, "Model::BenchProp", "Mesh" {
            }
            Model: 1003, "Model::UCX_BenchProp", "Mesh" {
            }
            LayerElementUV: 0 { Name: "UVChannel_0" }
            LayerElementUV: 1 { Name: "UVChannel_1" }
            """,
            Encoding.UTF8);

        CreateSolidPng(Path.Combine(texDir, "Bench_diffuse.png"), 180, 140, 100, size: 512);
        CreateSolidPng(Path.Combine(texDir, "Bench_normal.png"), 128, 200, 255, size: 512); // OpenGL G=200 -> DirectX G=55
        CreateSolidPng(Path.Combine(texDir, "Bench_ao.png"), 210, 210, 210, size: 512);
        CreateSolidPng(Path.Combine(texDir, "Bench_roughness.png"), 110, 110, 110, size: 512);
        CreateSolidPng(Path.Combine(texDir, "Bench_metallic.png"), 30, 30, 30, size: 512);

        var wsDir = Path.Combine(_tempRoot, "WsPass");
        var settings = new AppSettings
        {
            WorkspaceRoot = wsDir,
            ModKitProjectsDir = modKitDir,
            MaxBoneInfluencesPerVertex = 4,
            AutoConvertTexturesToUe5Pbr = true
        };
        var outboxDir = settings.OutboxDir;

        var manifest = new PipelineManifest
        {
            JobId = "TestJob109",
            AssetName = "BenchProp",
            AssetType = AssetType.StaticProp,
            Direction = TransferDirection.ToModKit,
            CurrentSkeleton = SkeletonType.Ue5Mannequin,
            TargetSkeleton = SkeletonType.InzoiBase,
            FbxFilePath = fbxPath,
            TexturesDir = texDir,
            MaterialSlots = ["MI_Wood_Base"]
        };

        var ctx = new JobContext
        {
            JobDirectory = jobDir,
            ManifestPath = Path.Combine(jobDir, "manifest.json"),
            Manifest = manifest,
            Settings = settings,
            Log = _ => { },
            ReportCliError = _ => { }
        };

        var adapter = new ModKitAdapter();
        var result = await adapter.PrepareModKitPackageAsync(
            ctx,
            new ModKitPrepareOptions(
                ConvertTextures: true,
                RunBlenderHeadlessPass: false,
                RequireUcxCollisionForStaticProp: true,
                RequireUv1: true,
                FailOnErrors: true));

        Assert.True(result.Ok);
        Assert.NotNull(result.Report);
        Assert.True(result.Report!.Passed);
        Assert.Equal(0, result.Report.ErrorCount);
        Assert.True(result.Report.Checks.HasRootBone);
        Assert.True(result.Report.Checks.RootAtOrigin);
        Assert.True(result.Report.Checks.HasUv1);
        Assert.True(result.Report.Checks.HasUcxCollision);
        Assert.Contains("UCX_BenchProp", result.Report.Checks.UcxMeshNames);
        Assert.True(result.Report.Checks.DirectXNormalsVerified);
        Assert.Equal("DirectX", result.Report.Checks.NormalFormat);
        Assert.True(result.Report.Checks.HasDiffuseD);
        Assert.True(result.Report.Checks.HasOrm);
        Assert.Empty(result.Report.Checks.NonPowerOfTwoTextures);

        Assert.True(File.Exists(result.StagedFbxPath));
        Assert.True(File.Exists(result.ReportPath));
        var outboxReport = Path.Combine(outboxDir, "Job_TestJob109", "modkit_qa_report.json");
        Assert.True(File.Exists(outboxReport));

        var stagedNormal = Path.Combine(result.TexturesDir, "T_BenchProp_N.png");
        Assert.True(File.Exists(stagedNormal));
        var (_, ng, _, _) = ReadTopLeftPixel(stagedNormal);
        Assert.Equal(55, ng);
    }

    [Fact]
    public async Task PrepareModKitPackageAsync_FlagsMissingUcxCollisionUv1AndExcessiveWeights()
    {
        var jobDir = Path.Combine(_tempRoot, "JobModKitFail");
        var texDir = Path.Combine(jobDir, "Textures");
        var modKitDir = Path.Combine(_tempRoot, "ModKitProjectsFail");
        Directory.CreateDirectory(texDir);

        var fbxPath = Path.Combine(jobDir, "ChairNoUcx.fbx");
        File.WriteAllText(
            fbxPath,
            """
            ; FBX 7.4.0 project file
            Model: 2001, "Model::ChairNoUcx", "Mesh" {
            }
            LayerElementUV: 0 { Name: "UVChannel_0" }
            """,
            Encoding.UTF8);

        var settings = new AppSettings
        {
            WorkspaceRoot = Path.Combine(_tempRoot, "WsFail"),
            ModKitProjectsDir = modKitDir,
            MaxBoneInfluencesPerVertex = 4
        };

        var ctx = new JobContext
        {
            JobDirectory = jobDir,
            ManifestPath = Path.Combine(jobDir, "manifest.json"),
            Manifest = new PipelineManifest
            {
                JobId = "TestFail109",
                AssetName = "ChairNoUcx",
                AssetType = AssetType.StaticProp,
                Direction = TransferDirection.ToModKit,
                TargetSkeleton = SkeletonType.InzoiBase,
                FbxFilePath = fbxPath,
                TexturesDir = texDir,
                MaterialSlots = ["Invalid Slot Name"]
            },
            Settings = settings,
            Log = _ => { },
            ReportCliError = _ => { }
        };

        var adapter = new ModKitAdapter();
        var result = await adapter.PrepareModKitPackageAsync(
            ctx,
            new ModKitPrepareOptions(
                ConvertTextures: false,
                RunBlenderHeadlessPass: false,
                RequireUcxCollisionForStaticProp: true,
                RequireUv1: true,
                FailOnErrors: true,
                KnownHasUv1: false,
                KnownMaxBoneInfluences: 6,
                KnownWeightsNormalized: false));

        Assert.False(result.Ok);
        Assert.NotNull(result.Report);
        Assert.False(result.Report!.Passed);
        Assert.True(result.Report.ErrorCount >= 4);
        Assert.Contains(result.Report.Issues, i => i.Code == "missing_ucx_collision");
        Assert.Contains(result.Report.Issues, i => i.Code == "missing_uv1_lightmap");
        Assert.Contains(result.Report.Issues, i => i.Code == "bone_influences_exceed_4");
        Assert.Contains(result.Report.Issues, i => i.Code == "invalid_material_slots");
        Assert.True(File.Exists(result.ReportPath));
    }

    [Fact]
    public async Task ExecuteAgentToolJsonAsync_RoutesValidateUnityAssetAndRejectsExportWithoutPath()
    {
        var docsRoot = ResolveWorkspaceRootWithDocs();
        var mappingPath = ResolveBoneMappingFileForTests();
        var receivedActions = new List<string>();

        using var listener = new TcpListener(IPAddress.Loopback, 0);
```

### `Universal3DHub/Universal3DHub.Tests/DazScriptEs5LinterTests.cs` (строки 1-160 из 189)

```csharp
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace Universal3DHub.Tests;

public sealed partial class DazScriptEs5LinterTests
{
    public sealed record Es5Violation(int LineNumber, string Token, string LineText);

    private static string ResolveRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Scripts", "daz_live_exec.dsa")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Папка Scripts не найдена в дереве репозитория.");
    }

    public static IReadOnlyList<Es5Violation> FindEs5Violations(string scriptSource)
    {
        if (string.IsNullOrEmpty(scriptSource))
        {
            return [];
        }

        // Удаляем // и /* */ комментарии и строковые литералы ("...", '...'), сохраняя номера строк.
        var stripped = new StringBuilder(scriptSource.Length);
        var i = 0;
        var n = scriptSource.Length;
        while (i < n)
        {
            var c = scriptSource[i];
            var next = i + 1 < n ? scriptSource[i + 1] : '\0';

            if (c == '/' && next == '/')
            {
                while (i < n && scriptSource[i] != '\n')
                {
                    i++;
                }
                continue;
            }

            if (c == '/' && next == '*')
            {
                i += 2;
                while (i < n)
                {
                    if (scriptSource[i] == '\n')
                    {
                        stripped.Append('\n');
                    }
                    else if (scriptSource[i] == '*' && i + 1 < n && scriptSource[i + 1] == '/')
                    {
                        i += 2;
                        break;
                    }
                    i++;
                }
                continue;
            }

            if (c is '"' or '\'')
            {
                var quote = c;
                stripped.Append(' ');
                i++;
                while (i < n)
                {
                    if (scriptSource[i] == '\\')
                    {
                        i += 2;
                        continue;
                    }
                    if (scriptSource[i] == '\n')
                    {
                        stripped.Append('\n');
                        i++;
                        break;
                    }
                    if (scriptSource[i] == quote)
                    {
                        i++;
                        break;
                    }
                    i++;
                }
                continue;
            }

            stripped.Append(c);
            i++;
        }

        var violations = new List<Es5Violation>();
        var lines = stripped.ToString().Split('\n');
        for (var idx = 0; idx < lines.Length; idx++)
        {
            var line = lines[idx];
            var mLetConst = LetConstRegex().Match(line);
            if (mLetConst.Success)
            {
                violations.Add(new Es5Violation(idx + 1, mLetConst.Value, line.Trim()));
            }
            if (line.Contains("=>", StringComparison.Ordinal))
            {
                violations.Add(new Es5Violation(idx + 1, "=>", line.Trim()));
            }
            if (line.Contains('`', StringComparison.Ordinal))
            {
                violations.Add(new Es5Violation(idx + 1, "`", line.Trim()));
            }
        }

        return violations;
    }

    [Fact]
    public void DazLiveExecScript_HasZeroEs5Violations_AndIncludesT101Actions()
    {
        var repoRoot = ResolveRepoRoot();
        var dazScripts = Directory.GetFiles(Path.Combine(repoRoot, "Scripts"), "*.dsa", SearchOption.TopDirectoryOnly);
        Assert.NotEmpty(dazScripts);

        foreach (var scriptPath in dazScripts)
        {
            var source = File.ReadAllText(scriptPath, Encoding.UTF8);
            var violations = FindEs5Violations(source);
            Assert.True(
                violations.Count == 0,
                $"Найдены запрещённые ES6+ конструкции в {Path.GetFileName(scriptPath)}: " +
                string.Join("; ", violations.Select(v => $"строка {v.LineNumber} ({v.Token}): {v.LineText}")));
        }

        var mainDazScript = File.ReadAllText(Path.Combine(repoRoot, "Scripts", "daz_live_exec.dsa"), Encoding.UTF8);
        Assert.Contains("\"export_fbx\"", mainDazScript, StringComparison.Ordinal);
        Assert.Contains("nonZeroMorphs", mainDazScript, StringComparison.Ordinal);
        Assert.Contains("daz_heartbeat.txt", mainDazScript, StringComparison.Ordinal);
        Assert.Contains("beginUndo", mainDazScript, StringComparison.Ordinal);
    }

    [Fact]
    public void UnityLiveBridge_DoesNotExposeArbitraryExecCommand()
    {
        var repoRoot = ResolveRepoRoot();
        var unityBridgePath = Path.Combine(repoRoot, "Scripts", "UnityLiveBridge.cs");
        Assert.True(File.Exists(unityBridgePath));

        var source = File.ReadAllText(unityBridgePath, Encoding.UTF8);
        Assert.DoesNotContain("cmd == \"exec\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("action == \"exec\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("case \"exec\"", source, StringComparison.Ordinal);
```
