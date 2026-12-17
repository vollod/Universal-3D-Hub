using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.ViewModels;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class GenerativeTextureServiceTests : IDisposable
{
    private readonly string _tempRoot;

    public GenerativeTextureServiceTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"U3DH_GenTexTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

    [Theory]
    [InlineData(0, 1024)]
    [InlineData(-128, 1024)]
    [InlineData(128, 256)]
    [InlineData(512, 512)]
    [InlineData(1000, 1024)]
    [InlineData(1024, 1024)]
    [InlineData(4096, 2048)]
    public void NormalizeSdResolution_ClampsAndAlignsTo64(int input, int expected)
    {
        Assert.Equal(expected, AppSettings.NormalizeSdResolution(input));
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-5, 20)]
    [InlineData(1, 1)]
    [InlineData(25, 25)]
    [InlineData(150, 80)]
    public void NormalizeSdSteps_ClampsToValidRange(int input, int expected)
    {
        Assert.Equal(expected, AppSettings.NormalizeSdSteps(input));
    }

    [Theory]
    [InlineData("auto", "http://127.0.0.1:7860", "a1111")]
    [InlineData("auto", "http://127.0.0.1:8188", "comfyui")]
    [InlineData("comfyui", "http://127.0.0.1:7860", "comfyui")]
    [InlineData("flux", "http://127.0.0.1:7860", "comfyui")]
    [InlineData("a1111", "http://127.0.0.1:8188", "a1111")]
    public void ResolveBackendKind_DetectsA1111AndComfyUi(string setting, string url, string expected)
    {
        Assert.Equal(expected, GenerativeTextureService.ResolveBackendKind(setting, url));
    }

    [Fact]
    public void AppSettings_SaveAndLoad_PreservesLocalSdSettings()
    {
        var settingsPath = Path.Combine(_tempRoot, "sd_settings.json");
        var settings = new AppSettings
        {
            LocalSdBaseUrl = "http://127.0.0.1:8188",
            LocalSdBackend = "comfyui",
            LocalSdDefaultSize = 1000,
            LocalSdSteps = 99,
            UnloadAiBeforeSdGeneration = false
        };

        settings.Save(settingsPath);
        var loaded = AppSettings.Load(settingsPath);

        Assert.Equal("http://127.0.0.1:8188", loaded.LocalSdBaseUrl);
        Assert.Equal("comfyui", loaded.LocalSdBackend);
        Assert.Equal(1024, loaded.LocalSdDefaultSize);
        Assert.Equal(80, loaded.LocalSdSteps);
        Assert.False(loaded.UnloadAiBeforeSdGeneration);
    }

    [Fact]
    public void ValidatePbrTextureSet_ValidatesValidSet_AndRejectsBrokenNormalOrMismatchedSize()
    {
        var texDir = Path.Combine(_tempRoot, "Validation");
        Directory.CreateDirectory(texDir);

        var diffusePath = Path.Combine(texDir, "Brick_diffuse.png");
        CreateTexturedPng(diffusePath, 512, 512);

        var pbrSet = GenerativeTextureService.SynthesizeCompanionPbrMaps(diffusePath, texDir, "Brick", "wood");
        var validReport = GenerativeTextureService.ValidatePbrTextureSet(
        [
            (PbrMapKind.Diffuse, diffusePath),
            (PbrMapKind.Normal, pbrSet.NormalPath),
            (PbrMapKind.Roughness, pbrSet.RoughnessPath),
            (PbrMapKind.Metallic, pbrSet.MetallicPath),
            (PbrMapKind.Ao, pbrSet.AoPath)
        ]);

        Assert.True(validReport.Passed, validReport.Summary);
        Assert.Equal(5, validReport.Maps.Count);
        var normalMap = validReport.Maps.Single(m => m.Kind == PbrMapKind.Normal);
        Assert.NotNull(normalMap.MeanNormalZ);
        Assert.True(normalMap.MeanNormalZ >= 120.0);

        // Битая карта нормалей с малым синим каналом Z (B = 40)
        var brokenNormalPath = Path.Combine(texDir, "Brick_broken_normal.png");
        CreateSolidPng(brokenNormalPath, 512, 512, r: 128, g: 128, b: 40);
        var brokenNormalCheck = GenerativeTextureService.ValidatePbrMap(brokenNormalPath, PbrMapKind.Normal);
        Assert.False(brokenNormalCheck.Passed);
        Assert.Contains(brokenNormalCheck.Issues, i => i.Code == "invalid_normal_z_channel" && i.IsError);

        // Несовпадение размеров карт в наборе
        var mismatchedRoughPath = Path.Combine(texDir, "Brick_small_roughness.png");
        CreateSolidPng(mismatchedRoughPath, 256, 256, r: 150, g: 150, b: 150);
        var mismatchReport = GenerativeTextureService.ValidatePbrTextureSet(
        [
            (PbrMapKind.Diffuse, diffusePath),
            (PbrMapKind.Roughness, mismatchedRoughPath)
        ]);
        Assert.False(mismatchReport.Passed);
        Assert.Contains(mismatchReport.Issues, i => i.Code == "dimension_mismatch" && i.IsError);
    }

    [Fact]
    public async Task GenerateAndValidateAsync_A1111Mock_SavesPbrMapsAndConvertsToUe5()
    {
        var outDir = Path.Combine(_tempRoot, "A1111Out");
        Directory.CreateDirectory(outDir);
        var pngBytes = CreateTexturedPngBytes(512, 512);

        string? capturedPayload = null;
        var handler = new StubHttpMessageHandler((req, _) =>
        {
            if (req.Method == HttpMethod.Post && req.RequestUri?.AbsolutePath == "/sdapi/v1/txt2img")
            {
                capturedPayload = req.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
                var respJson = JsonSerializer.Serialize(new { images = new[] { Convert.ToBase64String(pngBytes) } });
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(respJson, Encoding.UTF8, "application/json")
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        });

        using var httpClient = new HttpClient(handler);
        var service = new GenerativeTextureService(httpClient);
        var settings = new AppSettings
        {
            LocalSdBaseUrl = "http://127.0.0.1:7860",
            LocalSdBackend = "a1111",
            LocalSdDefaultSize = 512,
            LocalSdSteps = 18
        };

        var result = await service.GenerateAndValidateAsync(new GenerativeTextureRequest
        {
            Prompt = "worn brown leather fabric",
            AssetName = "LeatherCoat",
            OutputDir = outDir,
            Width = 512,
            Height = 512,
            Steps = 18,
            SeamlessTiling = true,
            GeneratePbrMaps = true,
            MaterialHint = "leather"
        }, settings);

        Assert.True(result.Ok, result.Error);
        Assert.Equal("a1111", result.BackendUsed);
        Assert.NotNull(capturedPayload);
        Assert.Contains("\"tiling\":true", capturedPayload, StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(result.DiffusePath));
        Assert.True(File.Exists(result.NormalPath));
        Assert.True(File.Exists(result.RoughnessPath));
        Assert.True(File.Exists(result.MetallicPath));
        Assert.True(File.Exists(result.AoPath));
        Assert.NotNull(result.ValidationReport);
        Assert.True(result.ValidationReport!.Passed, result.ValidationReport.Summary);

        // Проверяем интеграцию с TexturePipelineService для UE5 / inZOI
        var jobCtx = new JobContext
        {
            JobDirectory = outDir,
            ManifestPath = Path.Combine(outDir, "manifest.json"),
            Manifest = new PipelineManifest
            {
                AssetName = "LeatherCoat",
                TexturesDir = outDir
            },
            Settings = settings,
            Log = _ => { },
            ReportCliError = _ => { }
        };

        var ue5Summary = new TexturePipelineService().ProcessForTarget(jobCtx, TargetTextureProfile.Ue5Inzoi);
        Assert.Equal(1, ue5Summary.ConvertedDiffuseCount);
        Assert.Equal(1, ue5Summary.ConvertedNormalCount);
        Assert.Equal(1, ue5Summary.PackedOrmCount);
        Assert.True(File.Exists(Path.Combine(outDir, "T_LeatherCoat_D.png")));
        Assert.True(File.Exists(Path.Combine(outDir, "T_LeatherCoat_N.png")));
        Assert.True(File.Exists(Path.Combine(outDir, "T_LeatherCoat_ORM.png")));
    }

    [Fact]
    public async Task GenerateAndValidateAsync_ComfyUiMock_SubmitsPollsHistoryAndDownloadsImage()
    {
        var outDir = Path.Combine(_tempRoot, "ComfyOut");
        Directory.CreateDirectory(outDir);
        var pngBytes = CreateTexturedPngBytes(512, 512);

        var handler = new StubHttpMessageHandler((req, _) =>
        {
            var path = req.RequestUri?.AbsolutePath ?? string.Empty;
            if (req.Method == HttpMethod.Post && path == "/prompt")
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""{"prompt_id":"comfy_job_42"}""", Encoding.UTF8, "application/json")
                });
            }

            if (req.Method == HttpMethod.Get && path == "/history/comfy_job_42")
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """{"comfy_job_42":{"outputs":{"7":{"images":[{"filename":"flux_silk_0001.png","subfolder":"","type":"output"}]}}}}""",
                        Encoding.UTF8,
                        "application/json")
                });
            }

            if (req.Method == HttpMethod.Get && path == "/view")
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent(pngBytes)
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        });

        using var httpClient = new HttpClient(handler);
        var service = new GenerativeTextureService(httpClient);
        var settings = new AppSettings
        {
            LocalSdBaseUrl = "http://127.0.0.1:8188",
            LocalSdBackend = "auto",
            LocalSdDefaultSize = 512,
            LocalSdSteps = 20
        };

        var result = await service.GenerateAndValidateAsync(new GenerativeTextureRequest
        {
            Prompt = "royal crimson silk damask",
            AssetName = "SilkDress",
            OutputDir = outDir,
            Width = 512,
            Height = 512,
            MaterialHint = "silk"
        }, settings);

        Assert.True(result.Ok, result.Error);
        Assert.Equal("comfyui", result.BackendUsed);
        Assert.True(File.Exists(result.DiffusePath));
        Assert.True(File.Exists(result.NormalPath));
        Assert.True(result.ValidationReport?.Passed);
    }

    [Fact]
    public async Task Copilot_ExecuteGeneratePbrTextureToolAsync_UnloadsVramGeneratesAndConverts()
    {
        var stagingDir = Path.Combine(_tempRoot, "Staging");
        Directory.CreateDirectory(stagingDir);
        var pngBytes = CreateTexturedPngBytes(512, 512);
        var events = new List<string>();

        var runner = new RecordingProcessRunner(cmdLine =>
        {
            events.Add($"proc:{cmdLine}");
        });

        var sdHandler = new StubHttpMessageHandler((req, _) =>
        {
            events.Add($"http:{req.RequestUri?.AbsolutePath}");
            if (req.Method == HttpMethod.Post && req.RequestUri?.AbsolutePath == "/sdapi/v1/txt2img")
            {
                var respJson = JsonSerializer.Serialize(new { images = new[] { Convert.ToBase64String(pngBytes) } });
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(respJson, Encoding.UTF8, "application/json")
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        });

        using var sdHttpClient = new HttpClient(sdHandler);
        var genService = new GenerativeTextureService(sdHttpClient);
        var localAi = new LocalAiService(runner);

        var settings = new AppSettings
        {
            WorkspaceRoot = _tempRoot,
            LocalAiBaseUrl = "http://127.0.0.1:9", // Без живого Ollama HTTP -> сразу проверит lms unload --all
            TextModelName = string.Empty,
            VlmModelName = string.Empty,
            UnloadAiBeforeSdGeneration = true,
            LocalSdBaseUrl = "http://127.0.0.1:7860",
            LocalSdBackend = "a1111",
            LocalSdDefaultSize = 512,
            LocalSdSteps = 16
        };

        var vm = new AiCopilotViewModel(
            () => settings,
            () => null,
            () => null,
            () => new DraftAssetSnapshot("GoldArmor", AssetType.Clothing, TransferDirection.ToModKit, SkeletonType.Genesis8Female, SkeletonType.InzoiBase, string.Empty, stagingDir),
            localAi,
            runner,
            _ => { },
            _ => { },
            generativeTextureService: genService);

        var toolJson = """
                       {
                         "tool": "generate_pbr_texture",
                         "prompt": "brushed medieval gold metal plate",
                         "assetName": "GoldArmor",
                         "materialHint": "gold",
                         "width": 512,
                         "height": 512,
                         "convertForTarget": true,
                         "targetProfile": "ue5"
                       }
                       """;

        var (observation, handoff) = await vm.ExecuteGeneratePbrTextureToolAsync(toolJson, CopilotContext.Unreal, settings);

        Assert.False(handoff);
        Assert.Contains("[РЕЗУЛЬТАТ generate_pbr_texture OK (a1111)]", observation, StringComparison.Ordinal);
        Assert.Contains("Конвертация Ue5Inzoi:", observation, StringComparison.Ordinal);

        // Проверяем порядок: сначала выгрузка VRAM, потом генерация в SD
        var unloadIdx = events.FindIndex(e => e.Contains("lms unload", StringComparison.OrdinalIgnoreCase));
        var sdIdx = events.FindIndex(e => e.Contains("/sdapi/v1/txt2img", StringComparison.OrdinalIgnoreCase));
        Assert.True(unloadIdx >= 0, "Ожидался вызов выгрузки VRAM перед SD-генерацией.");
        Assert.True(sdIdx > unloadIdx, "SD-генерация должна запускаться после выгрузки VRAM.");

        Assert.True(File.Exists(Path.Combine(stagingDir, "GoldArmor_diffuse.png")));
        Assert.True(File.Exists(Path.Combine(stagingDir, "T_GoldArmor_ORM.png")));
    }

    [Fact]
    public void ContextLoader_InjectsGeneratePbrTextureAndMaterialSkillPrompt()
    {
        var settings = new AppSettings { WorkspaceRoot = ResolveWorkspaceRoot() };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var prompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Blender,
            activeManifest: null,
            settings: settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Сгенерируй бесшовную текстуру кожи через SD и примени на куртку");

        Assert.Contains("generate_pbr_texture", prompt, StringComparison.Ordinal);
        Assert.Contains("skills/creative_materials_nodes.md", prompt, StringComparison.Ordinal);
    }

    private static string ResolveWorkspaceRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Docs"))
                && Directory.Exists(Path.Combine(dir.FullName, "Universal3DHub", "Universal3DHub", "Services")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Корневая папка репозитория с Docs не найдена.");
    }

    private static byte[] CreateTexturedPngBytes(int width, int height)
    {
        var stride = width * 4;
        var pixels = new byte[height * stride];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var off = y * stride + x * 4;
                var pattern = (byte)((Math.Sin(x * 0.15) * 40) + (Math.Cos(y * 0.15) * 40) + 128);
                pixels[off] = (byte)Math.Clamp(pattern - 20, 15, 240); // B
                pixels[off + 1] = pattern;                              // G
                pixels[off + 2] = (byte)Math.Clamp(pattern + 25, 20, 250); // R
                pixels[off + 3] = 255;                                  // A
            }
        }

        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }

    private static void CreateTexturedPng(string path, int width, int height)
    {
        File.WriteAllBytes(path, CreateTexturedPngBytes(width, height));
    }

    private static void CreateSolidPng(string path, int width, int height, byte r, byte g, byte b)
    {
        var stride = width * 4;
        var pixels = new byte[height * stride];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = b;
            pixels[i + 1] = g;
            pixels[i + 2] = r;
            pixels[i + 3] = 255;
        }

        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        encoder.Save(fs);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => handler(request, cancellationToken);
    }

    private sealed class RecordingProcessRunner(Action<string> onRun) : IProcessRunner
    {
        public Task<ProcessExecutionResult> RunAsync(
            string executablePath,
            IReadOnlyList<string> arguments,
            string? workingDirectory,
            IReadOnlyDictionary<string, string>? environmentVariables,
            Action<string>? onOutputLine,
            Action<string>? onErrorLine,
            CancellationToken cancellationToken)
        {
            var cmd = $"{executablePath} {string.Join(' ', arguments)}";
            onRun(cmd);
            return Task.FromResult(new ProcessExecutionResult(0, "ok", string.Empty, cmd, true));
        }

        public Process LaunchGuiProcess(
            string executablePath,
            IReadOnlyList<string> arguments,
            string? workingDirectory,
            IReadOnlyDictionary<string, string>? environmentVariables,
            out string commandLine)
        {
            commandLine = $"{executablePath} {string.Join(' ', arguments)}";
            throw new NotSupportedException("GUI process launch is not used in tests.");
        }
    }
}
