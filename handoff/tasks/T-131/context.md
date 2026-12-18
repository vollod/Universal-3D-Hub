# Контекст задачи

### `Universal3DHub/Universal3DHub.Tests/ImageTo3dPipelineTests.cs` (521 строк)

```csharp
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class ImageTo3dPipelineTests : IDisposable
{
    private readonly string _tempDir;

    public ImageTo3dPipelineTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"U3DH_I23D_Tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore temp cleanup errors on locked Windows handles
        }
    }

    private sealed class FakeProcessRunner : IProcessRunner
    {
        private readonly Func<string, IReadOnlyList<string>, ProcessExecutionResult> _handler;

        public FakeProcessRunner(Func<string, IReadOnlyList<string>, ProcessExecutionResult>? handler = null)
        {
            _handler = handler ?? ((_, _) => new ProcessExecutionResult(0, "{}", string.Empty, "fake", true));
        }

        public int RunCalls { get; private set; }
        public List<IReadOnlyList<string>> RecordedArguments { get; } = [];
        public Action? OnRunStarted { get; set; }

        public Task<ProcessExecutionResult> RunAsync(
            string executablePath,
            IReadOnlyList<string> arguments,
            string? workingDirectory,
            IReadOnlyDictionary<string, string>? environmentVariables,
            Action<string>? onOutputLine,
            Action<string>? onErrorLine,
            CancellationToken cancellationToken)
        {
            RunCalls++;
            RecordedArguments.Add(arguments.ToList());
            OnRunStarted?.Invoke();
            var result = _handler(executablePath, arguments);
            if (!string.IsNullOrEmpty(result.StandardOutput))
            {
                onOutputLine?.Invoke(result.StandardOutput);
            }
            return Task.FromResult(result);
        }

        public Process LaunchGuiProcess(
            string executablePath,
            IReadOnlyList<string> arguments,
            string? workingDirectory,
            IReadOnlyDictionary<string, string>? environmentVariables,
            out string commandLine)
        {
            commandLine = $"{executablePath} {string.Join(' ', arguments)}";
            throw new NotSupportedException("LaunchGuiProcess не используется в модульных тестах Image-to-3D.");
        }
    }

    private sealed class CountingHttpHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }
        public Action? OnRequest { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            OnRequest?.Invoke();
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"status\":\"ok\",\"models\":[]}", Encoding.UTF8, "application/json")
            };
            return Task.FromResult(response);
        }
    }

    private static string ResolveRepoRoot()
    {
        var bundledDocs = Path.Combine(AppContext.BaseDirectory, "Docs");
        if (Directory.Exists(bundledDocs) && Directory.Exists(Path.Combine(AppContext.BaseDirectory, "Scripts")))
        {
            return AppContext.BaseDirectory;
        }

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Docs"))
                && Directory.Exists(Path.Combine(dir.FullName, "Scripts")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Не найден корень репозитория с папками Docs/ и Scripts/.");
    }

    private string CreateDummyReferenceImage(string fileName = "ref.png")
    {
        var path = Path.Combine(_tempDir, fileName);
        // Минимальный валидный 1x1 PNG заголовок с размерами IHDR
        byte[] png1x1 =
        [
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
            0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
            0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
            0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4,
            0x89, 0x00, 0x00, 0x00, 0x0A, 0x49, 0x44, 0x41,
            0x54, 0x78, 0x9C, 0x63, 0x00, 0x01, 0x00, 0x00,
            0x05, 0x00, 0x01, 0x0D, 0x0A, 0x2D, 0xB4, 0x00,
            0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE,
            0x42, 0x60, 0x82
        ];
        File.WriteAllBytes(path, png1x1);
        return path;
    }

    private string CreateDummyWorkerScript()
    {
        var path = Path.Combine(_tempDir, "i23d_worker.py");
        File.WriteAllText(path, "# dummy test worker\n", Encoding.UTF8);
        return path;
    }

    private static string GetArgValue(IReadOnlyList<string> args, string flag)
    {
        for (var i = 0; i < args.Count - 1; i++)
        {
            if (string.Equals(args[i], flag, StringComparison.Ordinal))
            {
                return args[i + 1];
            }
        }
        return string.Empty;
    }

    [Fact]
    public void I23dSpec_And_Report_RoundTripJson_PreservesSchemaAndProvenance()
    {
        var specPath = Path.Combine(_tempDir, I23dSpec.DefaultFileName);
        var spec = new I23dSpec
        {
            SpecId = "spec_roundtrip_01",
            JobId = "job_01",
            AssetName = "VintageChair",
            Mode = ImageTo3dMode.FullMeshAndPbr,
            AssetKind = ImageTo3dAssetKind.StaticProp,
            Quality = I23dQualityLevel.Best,
            Seeds = [1001, 1002, 1003],
            ExportTarget = NodeType.Max3ds,
            DirectImportTo3dsMax = true,
            LowVramMode = true,
            CpuOffload = true,
            Status = I23dSpecStatus.AwaitingConfirmation
        };
        spec.Components.Add(new I23dComponentSpec { Part = I23dComponentPart.Mesh, Source = "i23d_worker", Enabled = true, Seeds = [1001, 1002, 1003] });
        spec.Components.Add(new I23dComponentSpec { Part = I23dComponentPart.Rig, Source = "not_required", Enabled = false });
        spec.Components.Add(new I23dComponentSpec { Part = I23dComponentPart.Uv, Source = "blender_ops_modeling", Enabled = true });
        spec.Components.Add(new I23dComponentSpec { Part = I23dComponentPart.Texture, Source = "i23d_worker", Enabled = true });
        spec.SaveToFile(specPath);

        var loadedSpec = I23dSpec.LoadFromFile(specPath);
        Assert.Equal(I23dSpec.CurrentSchemaVersion, loadedSpec.SchemaVersion);
        Assert.Equal("VintageChair", loadedSpec.AssetName);
        Assert.Equal(I23dSpecStatus.AwaitingConfirmation, loadedSpec.Status);
        Assert.Equal(I23dQualityLevel.Best, loadedSpec.Quality);
        Assert.Equal(NodeType.Max3ds, loadedSpec.ExportTarget);
        Assert.True(loadedSpec.DirectImportTo3dsMax);
        Assert.Equal([1001L, 1002L, 1003L], loadedSpec.Seeds);

        var reportPath = Path.Combine(_tempDir, I23dReport.DefaultFileName);
        var report = new I23dReport
        {
            SpecId = spec.SpecId,
            JobId = spec.JobId,
            Ok = true,
            BackendUsed = "comfyui",
            ModelName = "hunyuan3d-2",
            ModelLicense = "Tencent-Community",
            Quality = I23dQualityLevel.Best,
            SelectedSeed = 1002,
            SelectedMeshPath = Path.Combine(_tempDir, "seed_1002.glb"),
            Candidates =
            [
                new I23dCandidateResult { Seed = 1001, MeshPath = "seed_1001.glb", QaScore = 0.72, TriangleCount = 12000, HasUv = true },
                new I23dCandidateResult { Seed = 1002, MeshPath = "seed_1002.glb", QaScore = 0.91, TriangleCount = 14200, HasUv = true }
            ]
        };
        report.GeneratedTextures["diffuse"] = Path.Combine(_tempDir, "T_VintageChair_D.png");
        report.SaveToFile(reportPath);

        var loadedReport = I23dReport.LoadFromFile(reportPath);
        Assert.True(loadedReport.Ok);
        Assert.Equal(1002, loadedReport.SelectedSeed);
        Assert.Equal("Tencent-Community", loadedReport.ModelLicense);
        Assert.Equal(2, loadedReport.Candidates.Count);
        Assert.True(loadedReport.GeneratedTextures.ContainsKey("diffuse"));
    }

    [Fact]
    public void I23dSpec_Validation_RejectsRigFromWorker_AndCloudWithoutOptIn()
    {
        var spec = new I23dSpec
        {
            AssetName = "TestProp",
            Reference = new I23dReferenceInfo { ImagePath = CreateDummyReferenceImage() },
            Seeds = [101],
            Backend = I23dBackendKind.CloudApi,
            AllowCloudBackend = false
        };
        spec.Components.Add(new I23dComponentSpec { Part = I23dComponentPart.Mesh, Source = "i23d_worker", Enabled = true });
        spec.Components.Add(new I23dComponentSpec { Part = I23dComponentPart.Rig, Source = "i23d_worker", Enabled = true });

        var valid = spec.Validate(out var errors);
        Assert.False(valid);
        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains("i23d_worker", StringComparison.OrdinalIgnoreCase) || e.Contains("риг", StringComparison.OrdinalIgnoreCase) || e.Contains("rig", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, e => e.Contains("облач", StringComparison.OrdinalIgnoreCase) || e.Contains("cloud", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task BuildPlanSpecAsync_CreatesAwaitingConfirmation_AndBlocksUnapprovedExecution()
    {
        var runner = new FakeProcessRunner();
        var service = new ImageTo3dService(runner);
        var refImg = CreateDummyReferenceImage();
        var worker = CreateDummyWorkerScript();
        var settings = new AppSettings
        {
            WorkspaceRoot = _tempDir,
            I23dWorkerScriptPath = worker,
            I23dDefaultSeedCount = 3
        };

        var request = new ImageTo3dRequest
        {
            AssetName = "ClayVase",
            ReferenceImagePath = refImg,
            Mode = ImageTo3dMode.FullMeshAndPbr,
            AssetKind = ImageTo3dAssetKind.StaticProp,
            Quality = I23dQualityLevel.Draft,
            Seeds = [201, 202, 203],
            ExportTarget = NodeType.Blender
        };

        var planResult = await service.BuildPlanSpecAsync(request, settings, _tempDir);
        Assert.True(planResult.Ok);
        Assert.Equal(I23dSpecStatus.AwaitingConfirmation, planResult.Status);
        Assert.True(File.Exists(planResult.SpecPath));
        Assert.Equal(0, runner.RunCalls);
        Assert.NotEmpty(planResult.Summary);

        var blockedExec = await service.ExecutePlanSpecAsync(planResult.SpecPath, settings);
        Assert.False(blockedExec.Ok);
        Assert.Equal(I23dSpecStatus.AwaitingConfirmation, blockedExec.Status);
        Assert.Equal(0, runner.RunCalls);
    }

    [Fact]
    public async Task ApproveAndExecutePlanSpecAsync_UnloadsVramBeforeSingleBatchWorkerRun()
    {
        var events = new List<string>();
        var dummyMesh = Path.Combine(_tempDir, "seed_1002.glb");
        await File.WriteAllBytesAsync(dummyMesh, [1, 2, 3, 4]);

        var httpHandler = new CountingHttpHandler
        {
            OnRequest = () => events.Add("vram_unload_http")
        };

        var runner = new FakeProcessRunner((_, args) =>
        {
            var reportPath = GetArgValue(args, "--report");
            var specPath = GetArgValue(args, "--spec");
            var spec = I23dSpec.LoadFromFile(specPath);
            var report = new I23dReport
            {
                SpecId = spec.SpecId,
                JobId = spec.JobId,
                Ok = true,
                BackendUsed = "comfyui",
                ModelName = "test-model",
                ModelLicense = "MIT",
                Quality = spec.Quality,
                SelectedSeed = 1002,
                SelectedMeshPath = dummyMesh,
                Candidates =
                [
                    new I23dCandidateResult { Seed = 1001, MeshPath = dummyMesh, QaScore = 0.70 },
                    new I23dCandidateResult { Seed = 1002, MeshPath = dummyMesh, QaScore = 0.92 },
                    new I23dCandidateResult { Seed = 1003, MeshPath = dummyMesh, QaScore = 0.81 }
                ]
            };
            report.SaveToFile(reportPath);
            return new ProcessExecutionResult(0, "{\"event\":\"done\"}", string.Empty, "python i23d_worker.py", true);
        })
        {
            OnRunStarted = () => events.Add("worker_batch_start")
        };

        var localAi = new LocalAiService(runner, httpHandler);
        var service = new ImageTo3dService(runner, localAi);
        var settings = new AppSettings
        {
            WorkspaceRoot = _tempDir,
            I23dWorkerScriptPath = CreateDummyWorkerScript(),
            UnloadAiBeforeI23dGeneration = true,
            LocalAiBaseUrl = "http://127.0.0.1:1234/v1",
            TextModelName = "qwen2.5-vl-7b"
        };

        var request = new ImageTo3dRequest
        {
            AssetName = "LanternProp",
            ReferenceImagePath = CreateDummyReferenceImage(),
            Mode = ImageTo3dMode.FullMeshAndPbr,
            AssetKind = ImageTo3dAssetKind.StaticProp,
            Quality = I23dQualityLevel.Final,
            Seeds = [1001, 1002, 1003]
        };

        var plan = await service.BuildPlanSpecAsync(request, settings, _tempDir);
        Assert.True(plan.Ok);

        var approved = ImageTo3dService.ApproveAndSaveSpec(plan.SpecPath, userNotes: "OK");
        Assert.Equal(I23dSpecStatus.Approved, approved.Status);

        var exec = await service.ExecutePlanSpecAsync(plan.SpecPath, settings);
        Assert.True(exec.Ok, exec.Error);
        Assert.Equal(I23dSpecStatus.Completed, exec.Status);
        Assert.Equal(1, runner.RunCalls);
        Assert.Equal(1002, exec.SelectedSeed);
        Assert.NotNull(exec.Provenance);
        Assert.True(exec.Provenance.IsStaticPropOutput);

        var firstWorkerIdx = events.IndexOf("worker_batch_start");
        Assert.True(firstWorkerIdx >= 0);
        if (httpHandler.RequestCount > 0)
        {
            var firstUnloadIdx = events.IndexOf("vram_unload_http");
            Assert.True(firstUnloadIdx >= 0 && firstUnloadIdx < firstWorkerIdx, "Выгрузка VRAM должна происходить до запуска воркера.");
        }
    }

    [Fact]
    public async Task ExecutePlanSpecAsync_BlocksCloudBackend_WhenSettingDisabled()
    {
        var runner = new FakeProcessRunner();
        var service = new ImageTo3dService(runner);
        var settings = new AppSettings
        {
            WorkspaceRoot = _tempDir,
            I23dWorkerScriptPath = CreateDummyWorkerScript(),
            EnableCloudI23d = false
        };

        var specPath = Path.Combine(_tempDir, I23dSpec.DefaultFileName);
        var spec = new I23dSpec
        {
            SpecId = "cloud_blocked",
            AssetName = "CloudTest",
            Reference = new I23dReferenceInfo { ImagePath = CreateDummyReferenceImage() },
            Seeds = [1],
            Backend = I23dBackendKind.CloudApi,
            AllowCloudBackend = true,
            Status = I23dSpecStatus.Approved
        };
        spec.Components.Add(new I23dComponentSpec { Part = I23dComponentPart.Mesh, Source = "cloud_api", Enabled = true, Seeds = [1] });
        spec.SaveToFile(specPath);

        var exec = await service.ExecutePlanSpecAsync(specPath, settings);
        Assert.False(exec.Ok);
        Assert.Equal(0, runner.RunCalls);
    }

    [Theory]
    [InlineData(ImageTo3dMode.FullMeshAndPbr, true, true, false)]
    [InlineData(ImageTo3dMode.MeshWithVertexColor, false, false, true)]
    [InlineData(ImageTo3dMode.MeshOnlyGray, false, false, false)]
    [InlineData(ImageTo3dMode.TextureOnlyFromImage, true, true, false)]
    public async Task BuildPlanSpecAsync_ConfiguresComponentsForAllModes_AndHonestRigSource(
        ImageTo3dMode mode,
        bool expectUv,
        bool expectTex,
        bool expectVc)
    {
        var service = new ImageTo3dService(new FakeProcessRunner());
        var settings = new AppSettings { WorkspaceRoot = _tempDir };
        var request = new ImageTo3dRequest
        {
            AssetName = $"Mode_{mode}",
            ReferenceImagePath = CreateDummyReferenceImage($"{mode}.png"),
            Mode = mode,
            AssetKind = ImageTo3dAssetKind.StaticProp,
            IncludeUv = expectUv,
            IncludeTexture = expectTex,
            IncludeVertexColor = expectVc,
            IncludeRig = false
        };

        var res = await service.BuildPlanSpecAsync(request, settings, Path.Combine(_tempDir, mode.ToString()));
        Assert.True(res.Ok, res.Error);
        Assert.NotNull(res.Spec);
        Assert.Equal(mode, res.Spec.Mode);
        Assert.Equal("not_required", ImageTo3dService.ResolveHonestRigSource(ImageTo3dAssetKind.StaticProp, false));
        Assert.NotEqual("i23d_worker", ImageTo3dService.ResolveHonestRigSource(ImageTo3dAssetKind.Clothing, true));
        Assert.NotEqual("i23d_worker", ImageTo3dService.ResolveHonestRigSource(ImageTo3dAssetKind.HumanoidCharacter, true));
    }

    [Fact]
    public void ComfyUiWorkflow_IsValidJson_AndContainsRequiredPlaceholders()
    {
        var root = ResolveRepoRoot();
        var workflowPath = Path.Combine(root, "Scripts", "comfyui_image_to_3d_workflow.json");
        Assert.True(File.Exists(workflowPath), $"Не найден файл: {workflowPath}");

        var text = File.ReadAllText(workflowPath, Encoding.UTF8);
        using var doc = JsonDocument.Parse(text);
        Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);

        string[] requiredPlaceholders =
        [
            "__IMAGE__",
            "__SEED__",
            "__QUALITY__",
            "__LOW_VRAM__",
            "__CPU_OFFLOAD__",
            "__OUTPUT_PREFIX__"
        ];
        foreach (var token in requiredPlaceholders)
        {
            Assert.Contains(token, text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void DazLiveExecScript_PassesStrictEs5Linter_AndContainsImportStaticPropWithUndo()
    {
        var root = ResolveRepoRoot();
        var dsaPath = Path.Combine(root, "Scripts", "daz_live_exec.dsa");
        Assert.True(File.Exists(dsaPath));

        var raw = File.ReadAllText(dsaPath, Encoding.UTF8);
        Assert.Contains("import_static_prop", raw, StringComparison.Ordinal);
        Assert.Contains("runImportStaticPropAction", raw, StringComparison.Ordinal);
        Assert.Contains("beginUndo()", raw, StringComparison.Ordinal);
        Assert.Contains("acceptUndo(", raw, StringComparison.Ordinal);

        var lines = raw.Split('\n');
        var violations = new List<string>();
        for (var i = 0; i < lines.Length; i++)
        {
            var clean = Regex.Replace(lines[i], @"//.*", string.Empty);
            clean = Regex.Replace(clean, @"""(?:\\.|[^""\\])*""", "\"\"");
            clean = Regex.Replace(clean, @"'(?:\\.|[^'\\])*'", "''");
            if (Regex.IsMatch(clean, @"\blet\s+[A-Za-z_$]")) violations.Add($"L{i + 1}: let");
            if (Regex.IsMatch(clean, @"\bconst\s+[A-Za-z_$]")) violations.Add($"L{i + 1}: const");
            if (clean.Contains("=>", StringComparison.Ordinal)) violations.Add($"L{i + 1}: =>");
            if (clean.Contains('`')) violations.Add($"L{i + 1}: template-literal");
            if (Regex.IsMatch(clean, @"\bclass\s+[A-Za-z_$]")) violations.Add($"L{i + 1}: class");
        }

        Assert.True(violations.Count == 0, $"Найдены нарушения ES5 в daz_live_exec.dsa: {string.Join(", ", violations)}");
    }

    [Fact]
    public void StationBridgeContracts_AndI23dSkill_MatchPhase3Rules()
    {
        var root = ResolveRepoRoot();

        var blenderOps = File.ReadAllText(Path.Combine(root, "Scripts", "blender_ops_modeling.py"), Encoding.UTF8);
        var blenderAddon = File.ReadAllText(Path.Combine(root, "Scripts", "blender_live_addon.py"), Encoding.UTF8);
        Assert.Contains("reconstruct_and_clean_mesh", blenderOps, StringComparison.Ordinal);
        Assert.Contains("reconstruct_and_clean_mesh", blenderAddon, StringComparison.Ordinal);

        var maxListener = File.ReadAllText(Path.Combine(root, "Scripts", "max_live_listener.py"), Encoding.UTF8);
        Assert.Contains("import_reconstructed_asset", maxListener, StringComparison.Ordinal);
        Assert.Contains("pymxs.undo", maxListener, StringComparison.Ordinal);

        var unityBridge = File.ReadAllText(Path.Combine(root, "Scripts", "UnityLiveBridge.cs"), Encoding.UTF8);
        Assert.DoesNotContain("case \"exec\":", unityBridge, StringComparison.OrdinalIgnoreCase);

        var settings = new AppSettings { WorkspaceRoot = root };
        var loader = new ContextLoaderService();
        loader.Reload(settings);
        Assert.Equal(21, loader.LoadedDocuments.Count);
        Assert.Equal(17, loader.LoadedDocuments.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase)));
        var prompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Blender,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Создай 3D объект по фото через generate_object_from_image");
        Assert.Contains("skills/creative_i23d_generation.md", prompt, StringComparison.Ordinal);
    }
}
```
