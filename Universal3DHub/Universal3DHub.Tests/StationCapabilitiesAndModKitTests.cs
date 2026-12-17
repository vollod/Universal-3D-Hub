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
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        using var serverCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var serverTask = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync(serverCts.Token);
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
            var line = await reader.ReadLineAsync(serverCts.Token);
            if (!string.IsNullOrWhiteSpace(line))
            {
                using var doc = JsonDocument.Parse(line);
                if (doc.RootElement.TryGetProperty("action", out var aProp))
                {
                    receivedActions.Add(aProp.GetString() ?? string.Empty);
                }
            }

            var resp = JsonSerializer.Serialize(new
            {
                ok = true,
                output = "Unity QA passed (Avatar valid, 0 missing scripts, 0 error shaders).",
                error = "",
                data = new { passed = true, missingScripts = 0, errorShaders = 0 }
            });
            var bytes = Encoding.UTF8.GetBytes(resp + "\n");
            await stream.WriteAsync(bytes, serverCts.Token);
            await stream.FlushAsync(serverCts.Token);
        }, serverCts.Token);

        try
        {
            var settings = new AppSettings
            {
                WorkspaceRoot = docsRoot,
                BoneMappingFilePath = mappingPath,
                UnityLivePort = port,
                UnloadModelBeforeHeavy3DStep = false,
                AutoYieldTo3DEditor = false
            };

            var runner = new ProcessRunnerService();
            using var localAi = new LocalAiService(runner);
            var vm = new AiCopilotViewModel(
                () => settings,
                () => null,
                () => null,
                () => new DraftAssetSnapshot("HeroUnity", AssetType.Character, TransferDirection.Custom, SkeletonType.Genesis8Female, SkeletonType.UnityHumanoid, string.Empty, string.Empty),
                localAi,
                runner,
                _ => { },
                _ => { });

            var unityValidate = await vm.ExecuteAgentToolJsonAsync(
                CopilotContext.Unity,
                """
                ```agent_tool
                {"tool":"validate_unity_asset","assetPath":"Assets/Imported/Hero.fbx","target":"Hero"}
                ```
                """,
                settings);

            Assert.False(unityValidate.StopLoop);
            Assert.Contains("[РЕЗУЛЬТАТ validate_unity_asset OK]", unityValidate.Observation, StringComparison.Ordinal);

            var exportMissingPath = await vm.ExecuteAgentToolJsonAsync(
                CopilotContext.Unreal,
                """
                ```agent_tool
                {"tool":"export_station_fbx"}
                ```
                """,
                settings);

            Assert.False(exportMissingPath.StopLoop);
            Assert.Contains("[ОШИБКА export_station_fbx]", exportMissingPath.Observation, StringComparison.Ordinal);

            await serverTask;
            Assert.Single(receivedActions);
            Assert.Equal("validate_unity_asset", receivedActions[0]);
        }
        finally
        {
            serverCts.Cancel();
            listener.Stop();
        }
    }

    private static void CreateSolidPng(string path, byte r, byte g, byte b, int size = 512, byte a = 255)
    {
        var stride = size * 4;
        var pixels = new byte[size * stride];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = b;
            pixels[i + 1] = g;
            pixels[i + 2] = r;
            pixels[i + 3] = a;
        }

        var bmp = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        encoder.Save(fs);
    }

    private static (byte R, byte G, byte B, byte A) ReadTopLeftPixel(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = new FormatConvertedBitmap(decoder.Frames[0], PixelFormats.Bgra32, null, 0);
        var buf = new byte[4];
        frame.CopyPixels(new System.Windows.Int32Rect(0, 0, 1, 1), buf, 4, 0);
        return (buf[2], buf[1], buf[0], buf[3]);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempRoot))
            {
                Directory.Delete(_tempRoot, recursive: true);
            }
        }
        catch
        {
            // Игнорируем ошибку очистки временной папки
        }
    }
}
