using System.IO;
using System.Windows;
using Microsoft.Win32;
using Universal3DHub.Models;
using Universal3DHub.Services;

namespace Universal3DHub.ViewModels;

public sealed class SettingsViewModel : ObservableObject, IDisposable
{
    private readonly LocalAiService _localAiService;
    private string _aiTestResult = "Проверка не выполнялась.";
    private string _bridgeInstallResult = string.Empty;

    public SettingsViewModel(AppSettings currentSettings)
    {
        EditableSettings = currentSettings.Clone();
        _localAiService = new LocalAiService(new ProcessRunnerService());

        BrowseFolderCommand = new RelayCommand(param =>
        {
            if (param is string key) BrowseFolder(key);
        });
        BrowseFileCommand = new RelayCommand(param =>
        {
            if (param is string key) BrowseFile(key);
        });
        ApplyAiPresetCommand = new RelayCommand(param =>
        {
            if (param is string presetKey) ApplyAiPreset(presetKey);
        });
        TestAiConnectionCommand = new AsyncRelayCommand(TestAiConnectionAsync);
        InstallBlenderAddonCommand = new RelayCommand(InstallBlenderAddon);
        InstallUnityBridgeCommand = new RelayCommand(InstallUnityBridge);
        InstallUe5BridgeCommand = new RelayCommand(InstallUe5Bridge);
    }

    public AppSettings EditableSettings { get; }
    public IReadOnlyList<ThemeOption> AvailableThemes => ThemeService.AvailableOptions;
    public IReadOnlyList<TargetTextureProfile> AvailableTextureProfiles { get; } = Enum.GetValues<TargetTextureProfile>();

    public string AiTestResult
    {
        get => _aiTestResult;
        private set => SetProperty(ref _aiTestResult, value);
    }

    public string BridgeInstallResult
    {
        get => _bridgeInstallResult;
        private set => SetProperty(ref _bridgeInstallResult, value);
    }

    public RelayCommand BrowseFolderCommand { get; }
    public RelayCommand BrowseFileCommand { get; }
    public RelayCommand ApplyAiPresetCommand { get; }
    public AsyncRelayCommand TestAiConnectionCommand { get; }
    public RelayCommand InstallBlenderAddonCommand { get; }
    public RelayCommand InstallUnityBridgeCommand { get; }
    public RelayCommand InstallUe5BridgeCommand { get; }

    private void ApplyAiPreset(string presetKey)
    {
        string label;
        switch (presetKey.Trim().ToLowerInvariant())
        {
            case "agentorchestrator":
                EditableSettings.LocalAiBaseUrl = "http://127.0.0.1:5055/v1";
                EditableSettings.TextModelName = "agent-orchestrator-auto";
                EditableSettings.VlmModelName = "agent-orchestrator-vision";
                EditableSettings.LocalAiApiKey = string.Empty;
                EditableSettings.CustomUnloadEndpointUrl = "http://127.0.0.1:5055/v1/unload";
                EditableSettings.UnloadModelBeforeHeavy3DStep = true;
                EditableSettings.UseAgentOrchestratorFastForCopilot = true;
                EditableSettings.AiTimeoutSeconds = 450;
                label = "Agent Orchestrator (:5055, auto + vision + /v1/unload; если включена авторизация сервера, укажите AO_LOCAL_API_KEY в поле API Key)";
                break;

            case "strata":
                EditableSettings.LocalAiBaseUrl = "http://127.0.0.1:8080/v1";
                EditableSettings.TextModelName = "qwen4-35b-a3b";
                EditableSettings.VlmModelName = "qwen2.5-vl-7b-instruct";
                EditableSettings.LocalAiApiKey = string.Empty;
                EditableSettings.CustomUnloadEndpointUrl = string.Empty;
                EditableSettings.UnloadModelBeforeHeavy3DStep = true;
                EditableSettings.AiTimeoutSeconds = 300;
                label = "Strata (:8080, qwen4-35b-a3b)";
                break;

            case "ollama":
                EditableSettings.LocalAiBaseUrl = "http://localhost:11434/v1";
                EditableSettings.TextModelName = "qwen2.5-coder:14b";
                EditableSettings.VlmModelName = "qwen2.5vl:7b";
                EditableSettings.LocalAiApiKey = "ollama";
                EditableSettings.CustomUnloadEndpointUrl = string.Empty;
                EditableSettings.UnloadModelBeforeHeavy3DStep = true;
                EditableSettings.AiTimeoutSeconds = 180;
                label = "Ollama (:11434)";
                break;

            case "openai":
                EditableSettings.LocalAiBaseUrl = "https://api.openai.com/v1";
                EditableSettings.TextModelName = "gpt-4o-mini";
                EditableSettings.VlmModelName = "gpt-4o-mini";
                if (EditableSettings.LocalAiApiKey is "lm-studio" or "ollama")
                {
                    EditableSettings.LocalAiApiKey = string.Empty;
                }
                EditableSettings.CustomUnloadEndpointUrl = string.Empty;
                EditableSettings.UnloadModelBeforeHeavy3DStep = false;
                EditableSettings.AiTimeoutSeconds = 120;
                label = "OpenAI API (укажите ваш API Key)";
                break;

            default:
                EditableSettings.LocalAiBaseUrl = "http://localhost:1234/v1";
                EditableSettings.TextModelName = "qwen3.5-9B-super-coder.Q4_0.gguf";
                EditableSettings.VlmModelName = "qwen2.5-vl-7b-instruct";
                EditableSettings.LocalAiApiKey = "lm-studio";
                EditableSettings.CustomUnloadEndpointUrl = string.Empty;
                EditableSettings.UnloadModelBeforeHeavy3DStep = true;
                EditableSettings.AiTimeoutSeconds = 180;
                label = "LM Studio (:1234)";
                break;
        }

        OnPropertyChanged(nameof(EditableSettings));
        AiTestResult = $"Применён пресет: {label}.";
    }

    private async Task TestAiConnectionAsync()
    {
        AiTestResult = "Проверка соединения...";
        var (ok, message) = await _localAiService.TestConnectionAsync(EditableSettings, CancellationToken.None);
        AiTestResult = ok ? $"OK: {message}" : $"ОШИБКА: {message}";
    }

    private void BrowseFolder(string key)
    {
        var dialog = new OpenFolderDialog { Title = "Выберите папку" };
        if (dialog.ShowDialog() != true) return;

        switch (key)
        {
            case nameof(AppSettings.WorkspaceRoot):
                EditableSettings.WorkspaceRoot = dialog.FolderName;
                break;
            case nameof(AppSettings.ScriptsDirectory):
                EditableSettings.ScriptsDirectory = dialog.FolderName;
                break;
            case nameof(AppSettings.DazCustomLibrary1Dir):
                EditableSettings.DazCustomLibrary1Dir = dialog.FolderName;
                break;
            case nameof(AppSettings.DazCustomLibrary2Dir):
                EditableSettings.DazCustomLibrary2Dir = dialog.FolderName;
                break;
            case nameof(AppSettings.ModKitProjectsDir):
                EditableSettings.ModKitProjectsDir = dialog.FolderName;
                break;
            case nameof(AppSettings.UnrealProjectsDir):
                EditableSettings.UnrealProjectsDir = dialog.FolderName;
                break;
            case nameof(AppSettings.UnityProjectsDir):
                EditableSettings.UnityProjectsDir = dialog.FolderName;
                break;
        }
        OnPropertyChanged(nameof(EditableSettings));
    }

    private void BrowseFile(string key)
    {
        var isExe = key.EndsWith("ExePath", StringComparison.Ordinal);
        var isJson = key == nameof(AppSettings.BoneMappingFilePath);
        var filter = isExe
            ? "Executable (*.exe)|*.exe|All files (*.*)|*.*"
            : isJson
                ? "JSON files (*.json)|*.json|All files (*.*)|*.*"
                : "FBX files (*.fbx)|*.fbx|All files (*.*)|*.*";

        var dialog = new OpenFileDialog { Filter = filter };
        if (dialog.ShowDialog() != true) return;

        switch (key)
        {
            case nameof(AppSettings.BlenderExePath):
                EditableSettings.BlenderExePath = dialog.FileName;
                break;
            case nameof(AppSettings.MaxExePath):
                EditableSettings.MaxExePath = dialog.FileName;
                break;
            case nameof(AppSettings.MaxBatchExePath):
                EditableSettings.MaxBatchExePath = dialog.FileName;
                break;
            case nameof(AppSettings.DazExePath):
                EditableSettings.DazExePath = dialog.FileName;
                break;
            case nameof(AppSettings.BoneMappingFilePath):
                EditableSettings.BoneMappingFilePath = dialog.FileName;
                break;
            case nameof(AppSettings.ZoiFemaleBodyFbxPath):
                EditableSettings.ZoiFemaleBodyFbxPath = dialog.FileName;
                break;
            case nameof(AppSettings.ZoiMaleBodyFbxPath):
                EditableSettings.ZoiMaleBodyFbxPath = dialog.FileName;
                break;
            case nameof(AppSettings.ZoiBaseSkeletonFbxPath):
                EditableSettings.ZoiBaseSkeletonFbxPath = dialog.FileName;
                break;
        }
        OnPropertyChanged(nameof(EditableSettings));
    }

    private string? ResolveScriptFile(string fileName)
    {
        var candidates = new[]
        {
            Path.Combine(EditableSettings.ScriptsDirectory, fileName),
            Path.Combine(AppContext.BaseDirectory, "Scripts", fileName)
        };
        return candidates.FirstOrDefault(File.Exists);
    }

    private void InstallBlenderAddon()
    {
        var src = ResolveScriptFile("blender_live_addon.py");
        if (src is null)
        {
            BridgeInstallResult = "Ошибка: Scripts/blender_live_addon.py не найден.";
            return;
        }

        try
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var blenderRoot = Path.Combine(appData, "Blender Foundation", "Blender");
            var versionDirs = Directory.Exists(blenderRoot)
                ? Directory.GetDirectories(blenderRoot).ToList()
                : [];

            if (versionDirs.Count == 0)
            {
                var fallbackDir = Path.Combine(blenderRoot, "4.2");
                Directory.CreateDirectory(fallbackDir);
                versionDirs.Add(fallbackDir);
            }

            var installed = new List<string>();
            foreach (var verDir in versionDirs)
            {
                var addonsDir = Path.Combine(verDir, "scripts", "addons");
                Directory.CreateDirectory(addonsDir);
                var dest = Path.Combine(addonsDir, "blender_live_addon.py");
                File.Copy(src, dest, overwrite: true);
                installed.Add(Path.GetFileName(verDir));
            }

            BridgeInstallResult = $"OK: аддон установлен для Blender ({string.Join(", ", installed)}). Включите «Universal 3D Hub: Live Command Bridge» в Preferences -> Add-ons.";
        }
        catch (Exception ex)
        {
            BridgeInstallResult = $"Ошибка установки аддона Blender: {ex.Message}";
        }
    }

    private void InstallUnityBridge()
    {
        var src = ResolveScriptFile("UnityLiveBridge.cs");
        if (src is null)
        {
            BridgeInstallResult = "Ошибка: Scripts/UnityLiveBridge.cs не найден.";
            return;
        }

        try
        {
            var startDir = EditableSettings.UnityProjectsDir;
            var dir = new DirectoryInfo(startDir);
            DirectoryInfo? assetsDir = null;
            while (dir is not null)
            {
                if (dir.Name.Equals("Assets", StringComparison.OrdinalIgnoreCase))
                {
                    assetsDir = dir;
                    break;
                }
                dir = dir.Parent;
            }

            var targetAssetsPath = assetsDir?.FullName ?? Path.Combine(startDir, "Assets");
            var editorDir = Path.Combine(targetAssetsPath, "Editor");
            Directory.CreateDirectory(editorDir);
            var dest = Path.Combine(editorDir, "UnityLiveBridge.cs");
            File.Copy(src, dest, overwrite: true);
            BridgeInstallResult = $"OK: UnityLiveBridge.cs скопирован в {dest}";
        }
        catch (Exception ex)
        {
            BridgeInstallResult = $"Ошибка установки UnityLiveBridge.cs: {ex.Message}";
        }
    }

    private void InstallUe5Bridge()
    {
        var src = ResolveScriptFile("ue5_live_bridge.py");
        if (src is null)
        {
            BridgeInstallResult = "Ошибка: Scripts/ue5_live_bridge.py не найден.";
            return;
        }

        try
        {
            Directory.CreateDirectory(EditableSettings.UnrealProjectsDir);
            var dest = Path.Combine(EditableSettings.UnrealProjectsDir, "ue5_live_bridge.py");
            File.Copy(src, dest, overwrite: true);
            Clipboard.SetText(dest);
            BridgeInstallResult = $"OK: ue5_live_bridge.py скопирован в {dest} (путь скопирован в буфер обмена для UE5 Startup Scripts).";
        }
        catch (Exception ex)
        {
            BridgeInstallResult = $"Ошибка копирования ue5_live_bridge.py: {ex.Message}";
        }
    }

    /// <summary>Освобождает LocalAiService (HttpClient, SemaphoreSlim), созданный для диалога настроек.</summary>
    public void Dispose() => _localAiService.Dispose();
}
