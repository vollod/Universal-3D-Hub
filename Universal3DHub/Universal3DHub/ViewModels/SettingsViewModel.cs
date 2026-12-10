using Microsoft.Win32;
using Universal3DHub.Models;
using Universal3DHub.Services;

namespace Universal3DHub.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    private readonly LocalAiService _localAiService;
    private string _aiTestResult = "Проверка не выполнялась.";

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
        TestAiConnectionCommand = new AsyncRelayCommand(TestAiConnectionAsync);
    }

    public AppSettings EditableSettings { get; }
    public IReadOnlyList<ThemeOption> AvailableThemes => ThemeService.AvailableOptions;

    public string AiTestResult
    {
        get => _aiTestResult;
        private set => SetProperty(ref _aiTestResult, value);
    }

    public RelayCommand BrowseFolderCommand { get; }
    public RelayCommand BrowseFileCommand { get; }
    public AsyncRelayCommand TestAiConnectionCommand { get; }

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
            case nameof(AppSettings.ModKitProjectsDir):
                EditableSettings.ModKitProjectsDir = dialog.FolderName;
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
}
