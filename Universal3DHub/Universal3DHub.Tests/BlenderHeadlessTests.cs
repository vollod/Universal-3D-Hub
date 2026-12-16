using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.ViewModels;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class BlenderHeadlessTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"U3DH_Headless_{Guid.NewGuid():N}");

    public BlenderHeadlessTests()
    {
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private sealed class FakeBlenderProcessRunner : IProcessRunner
    {
        public int RunCalls { get; private set; }
        public string? LastExecutablePath { get; private set; }
        public IReadOnlyList<string> LastArguments { get; private set; } = [];
        public string? CapturedCommandJson { get; private set; }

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
            LastExecutablePath = executablePath;
            LastArguments = [.. arguments];

            var cmdPath = ReadFlagValue(arguments, "--hub-command");
            var resPath = ReadFlagValue(arguments, "--hub-result");
            if (!string.IsNullOrWhiteSpace(cmdPath) && File.Exists(cmdPath))
            {
                CapturedCommandJson = File.ReadAllText(cmdPath);
            }

            if (!string.IsNullOrWhiteSpace(resPath))
            {
                var responseJson = JsonSerializer.Serialize(new
                {
                    id = "headless",
                    ok = true,
                    output = "Blender headless ok",
                    error = string.Empty,
                    data = new
                    {
                        headless = true,
                        objectCount = 2
                    }
                });
                File.WriteAllText(resPath, responseJson);
            }

            return Task.FromResult(new ProcessExecutionResult(
                ExitCode: 0,
                StandardOutput: "Blender headless ok",
                StandardError: string.Empty,
                CommandLine: executablePath,
                IsSuccess: true));
        }

        public Process LaunchGuiProcess(
            string executablePath,
            IReadOnlyList<string> arguments,
            string? workingDirectory,
            IReadOnlyDictionary<string, string>? environmentVariables,
            out string commandLine)
        {
            commandLine = executablePath;
            throw new NotSupportedException("LaunchGuiProcess is not expected in Blender headless tests.");
        }

        private static string? ReadFlagValue(IReadOnlyList<string> args, string flag)
        {
            for (var i = 0; i < args.Count - 1; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.Ordinal))
                {
                    return args[i + 1];
                }
            }
            return null;
        }
    }

    private (AppSettings Settings, string BlenderExe, string AddonScript) CreateTempBlenderEnvironment(bool preferHeadless = true)
    {
        var workspaceDir = Path.Combine(_tempRoot, "Workspace");
        var scriptsDir = Path.Combine(workspaceDir, "Scripts");
        Directory.CreateDirectory(scriptsDir);

        var blenderExe = Path.Combine(_tempRoot, "blender.exe");
        var addonScript = Path.Combine(scriptsDir, "blender_live_addon.py");
        File.WriteAllText(blenderExe, string.Empty);
        File.WriteAllText(addonScript, "# dummy addon for headless unit test");

        var settings = new AppSettings
        {
            WorkspaceRoot = workspaceDir,
            ScriptsDirectory = scriptsDir,
            BlenderExePath = blenderExe,
            PreferBlenderHeadless = preferHeadless,
            BlenderLivePort = GetUnusedLocalPort(),
            MaxLivePort = GetUnusedLocalPort(),
            UnrealLivePort = GetUnusedLocalPort(),
            UnityLivePort = GetUnusedLocalPort()
        };

        return (settings, blenderExe, addonScript);
    }

    private static int GetUnusedLocalPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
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

    [Fact]
    public void BuildBlenderHeadlessArguments_IncludesBackgroundPythonAndOptionalSceneAndSeedFbx()
    {
        var args = LiveBridgeService.BuildBlenderHeadlessArguments(
            @"D:\Hub\Scripts\blender_live_addon.py",
            @"D:\Temp\cmd.json",
            @"D:\Temp\res.json",
            @"D:\Hub\Staging\Elf\headless_scene.blend",
            @"D:\Hub\Staging\Elf\current.fbx");

        Assert.Equal(
            [
                "--background",
                "--python",
                @"D:\Hub\Scripts\blender_live_addon.py",
                "--",
                "--hub-command",
                @"D:\Temp\cmd.json",
                "--hub-result",
                @"D:\Temp\res.json",
                "--hub-scene",
                @"D:\Hub\Staging\Elf\headless_scene.blend",
                "--hub-seed-fbx",
                @"D:\Hub\Staging\Elf\current.fbx"
            ],
            args);
    }

    [Fact]
    public void IsBlenderHeadlessAvailable_ValidatesExecutableAndAddonScriptPresence()
    {
        var (settings, _, addonScript) = CreateTempBlenderEnvironment();
        Assert.True(LiveBridgeService.IsBlenderHeadlessAvailable(settings));

        File.Delete(addonScript);
        Assert.False(LiveBridgeService.IsBlenderHeadlessAvailable(settings));
    }

    [Fact]
    public async Task ExecuteBlenderStructuredActionAsync_UsesHeadlessCliWhenPreferBlenderHeadlessIsTrue()
    {
        var (settings, blenderExe, addonScript) = CreateTempBlenderEnvironment(preferHeadless: true);
        var scenePath = Path.Combine(settings.StagingDir, "Elf", "headless_scene.blend");
        var seedFbx = Path.Combine(_tempRoot, "seed.fbx");
        File.WriteAllText(seedFbx, "FBX");

        var runner = new FakeBlenderProcessRunner();
        var service = new LiveBridgeService(runner);

        var result = await service.ExecuteBlenderStructuredActionAsync(
            new Dictionary<string, object?> { ["action"] = "limit_weights_and_normalize", ["limit"] = 4 },
            settings,
            CancellationToken.None,
            headlessContext: new BlenderHeadlessContext(scenePath, seedFbx));

        Assert.True(result.Ok);
        Assert.Equal("Blender headless ok", result.Output);
        Assert.Equal(1, runner.RunCalls);
        Assert.Equal(blenderExe, runner.LastExecutablePath);
        Assert.Contains("--background", runner.LastArguments);
        Assert.Contains(addonScript, runner.LastArguments);
        Assert.Contains("--hub-scene", runner.LastArguments);
        Assert.Contains(scenePath, runner.LastArguments);
        Assert.Contains("--hub-seed-fbx", runner.LastArguments);
        Assert.Contains(seedFbx, runner.LastArguments);
        Assert.NotNull(runner.CapturedCommandJson);
        Assert.Contains("limit_weights_and_normalize", runner.CapturedCommandJson, StringComparison.Ordinal);
        Assert.NotNull(result.DataJson);
        Assert.Contains("\"headless\": true", result.DataJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteBlenderStructuredActionAsync_FallsBackToHeadlessWhenTcpOffline()
    {
        var (settings, _, _) = CreateTempBlenderEnvironment(preferHeadless: false);
        var runner = new FakeBlenderProcessRunner();
        var service = new LiveBridgeService(runner);

        var result = await service.InspectBlenderSceneAsync(settings, CancellationToken.None);

        Assert.True(result.Ok);
        Assert.Equal(1, runner.RunCalls);
        Assert.Contains("--background", runner.LastArguments);
        Assert.NotNull(runner.CapturedCommandJson);
        Assert.Contains("inspect_scene", runner.CapturedCommandJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CheckStatusesAsync_ReportsBlenderOnlineWithHeadlessDetailWhenHeadlessReady()
    {
        var (settings, _, _) = CreateTempBlenderEnvironment(preferHeadless: true);
        var service = new LiveBridgeService(new FakeBlenderProcessRunner());

        var status = await service.CheckStatusesAsync(settings, CancellationToken.None);

        Assert.True(status.BlenderOnline);
        Assert.Contains("Headless (--background)", status.BlenderDetail, StringComparison.Ordinal);
    }

    [Fact]
    public void ResolveHeadlessSceneBlendPath_UsesStagingPerAssetAndFallsBackWithoutManifest()
    {
        var settings = new AppSettings { WorkspaceRoot = Path.Combine(_tempRoot, "Ws") };
        var manifest = new PipelineManifest { AssetName = "Elven Gown v2!" };

        var withManifest = AiCopilotViewModel.ResolveHeadlessSceneBlendPath(settings, manifest);
        Assert.Contains("Elven_Gown_v2", withManifest, StringComparison.Ordinal);
        Assert.EndsWith("headless_scene.blend", withManifest, StringComparison.Ordinal);

        var withoutManifest = AiCopilotViewModel.ResolveHeadlessSceneBlendPath(settings, manifest: null);
        Assert.EndsWith("default_scene.blend", withoutManifest, StringComparison.Ordinal);
    }

    [Fact]
    public void AppSettings_PreferBlenderHeadless_DefaultsTrueAndRoundTrips()
    {
        var settingsPath = Path.Combine(_tempRoot, "settings.json");

        var defaults = new AppSettings();
        Assert.True(defaults.PreferBlenderHeadless);

        defaults.PreferBlenderHeadless = false;
        defaults.Save(settingsPath);
        Assert.False(AppSettings.Load(settingsPath).PreferBlenderHeadless);

        File.WriteAllText(settingsPath, """{"BlenderLivePort": 17346}""");
        Assert.True(AppSettings.Load(settingsPath).PreferBlenderHeadless);
    }

    [Fact]
    public void ContextLoader_InjectsBlenderHeadlessPrimaryAndDazAssetExportRoleSplit()
    {
        var settings = new AppSettings
        {
            WorkspaceRoot = ResolveWorkspaceRootWithDocs(),
            PreferBlenderHeadless = true
        };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var dazPrompt = loader.BuildCopilotSystemPrompt(CopilotContext.DAZ, null, settings, isAgentLoopEnabled: true);
        Assert.Contains("АССЕТЫ, МОРФЫ И ЭКСПОРТ", dazPrompt, StringComparison.Ordinal);
        Assert.Contains("request_hub_handoff", dazPrompt, StringComparison.Ordinal);

        var blenderPrompt = loader.BuildCopilotSystemPrompt(CopilotContext.Blender, null, settings, isAgentLoopEnabled: true);
        Assert.Contains("HEADLESS --background", blenderPrompt, StringComparison.Ordinal);
    }
}
