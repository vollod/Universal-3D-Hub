using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using Microsoft.Win32;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.Services.Nodes;

namespace Universal3DHub.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private AppSettings _settings;
    private readonly IProcessRunner _processRunner;
    private readonly BackupService _backupService;
    private readonly BoneMappingService _boneMappingService;
    private readonly LocalAiService _localAiService;

    private CancellationTokenSource? _cts;
    private PipelineRouter? _activeRouter;
    private JobContext? _lastJobContext;

    private string _assetName = "SciFi_Jacket_01";
    private AssetType _selectedAssetType = AssetType.Clothing;
    private TransferDirection _selectedDirection = TransferDirection.ToModKit;
    private SkeletonType _currentSkeleton = SkeletonType.Genesis8Female;
    private SkeletonType _targetSkeleton = SkeletonType.InzoiBase;
    private string _sourceFbxPath = string.Empty;
    private string _texturesDir = string.Empty;
    private string _aiUserPrompt = "Проверь скиннинг и пересечения в области плеч и локтей, ограничь веса до 4 костей на вершину.";

    private PipelineStep? _selectedStep;
    private bool _isRunning;
    private bool _isWaitingForUser;
    private string _statusMessage = "Готов к сборке маршрута.";
    private string _logText = string.Empty;
    private string _lastCliErrorLog = string.Empty;

    private readonly StringBuilder _logBuilder = new();
    private readonly object _logLock = new();

    public MainViewModel(AppSettings settings)
    {
        _settings = settings;
        _processRunner = new ProcessRunnerService();
        _backupService = new BackupService();
        _boneMappingService = new BoneMappingService();
        _localAiService = new LocalAiService(_processRunner);

        ApplyPresetToModKitFull();

        RunPipelineCommand = new AsyncRelayCommand(RunPipelineAsync, () => !IsRunning && PipelineSteps.Count > 0);
        ResumeManualCommand = new RelayCommand(ResumeManualStep, () => IsWaitingForUser);
        CancelPipelineCommand = new RelayCommand(CancelPipeline, () => IsRunning);
        OpenJobFolderCommand = new RelayCommand(OpenLastJobFolder, () => _lastJobContext is not null && Directory.Exists(_lastJobContext.JobDirectory));
        CopyErrorLogCommand = new RelayCommand(CopyCliErrorLog, () => !string.IsNullOrWhiteSpace(LastCliErrorLog));
        CopyFullErrorReportCommand = new RelayCommand(
            CopyFullErrorReport,
            () => !string.IsNullOrWhiteSpace(LastCliErrorLog) || !string.IsNullOrWhiteSpace(LogText) || _lastJobContext is not null);
        ClearLogsCommand = new RelayCommand(ClearLogs);

        Copilot = new AiCopilotViewModel(
            () => _settings,
            () => _lastJobContext?.Manifest,
            _localAiService,
            _processRunner,
            AppendLog,
            ReportCliError);

        AddStepCommand = new RelayCommand(param =>
        {
            if (param is NodeType nodeType) AddStep(nodeType);
        });
        RemoveStepCommand = new RelayCommand(RemoveSelectedStep, () => SelectedStep is not null && !IsRunning);
        MoveStepUpCommand = new RelayCommand(MoveSelectedStepUp, () => SelectedStep is not null && PipelineSteps.IndexOf(SelectedStep) > 0 && !IsRunning);
        MoveStepDownCommand = new RelayCommand(MoveSelectedStepDown, () => SelectedStep is not null && PipelineSteps.IndexOf(SelectedStep) < PipelineSteps.Count - 1 && !IsRunning);
        ToggleStepModeCommand = new RelayCommand(param =>
        {
            if (param is PipelineStep step && !IsRunning)
            {
                step.Mode = step.Mode == StepExecutionMode.Auto ? StepExecutionMode.Manual : StepExecutionMode.Auto;
            }
        });

        PresetToModKitFullCommand = new RelayCommand(ApplyPresetToModKitFull, () => !IsRunning);
        PresetToModKitFastCommand = new RelayCommand(ApplyPresetToModKitFast, () => !IsRunning);
        PresetToDazCommand = new RelayCommand(ApplyPresetToDaz, () => !IsRunning);

        BrowseSourceFbxCommand = new RelayCommand(BrowseSourceFbx, () => !IsRunning);
        BrowseTexturesDirCommand = new RelayCommand(BrowseTexturesDir, () => !IsRunning);
    }

    public AppSettings Settings => _settings;
    public AiCopilotViewModel Copilot { get; }

    public IReadOnlyList<ThemeOption> AvailableThemes => ThemeService.AvailableOptions;

    public AppThemeMode SelectedThemeMode
    {
        get => _settings.ThemeMode;
        set
        {
            if (_settings.ThemeMode == value) return;
            _settings.ThemeMode = value;
            _settings.Save();
            ThemeService.ApplyTheme(value);
            OnPropertyChanged();
        }
    }

    public ObservableCollection<PipelineStep> PipelineSteps { get; } = [];

    public IReadOnlyList<AssetType> AssetTypes { get; } = Enum.GetValues<AssetType>();
    public IReadOnlyList<TransferDirection> Directions { get; } = Enum.GetValues<TransferDirection>();
    public IReadOnlyList<SkeletonType> SkeletonTypes { get; } = Enum.GetValues<SkeletonType>();
    public IReadOnlyList<StepExecutionMode> ExecutionModes { get; } = Enum.GetValues<StepExecutionMode>();

    public string AssetName
    {
        get => _assetName;
        set => SetProperty(ref _assetName, value);
    }

    public AssetType SelectedAssetType
    {
        get => _selectedAssetType;
        set => SetProperty(ref _selectedAssetType, value);
    }

    public TransferDirection SelectedDirection
    {
        get => _selectedDirection;
        set
        {
            if (!SetProperty(ref _selectedDirection, value)) return;
            if (value == TransferDirection.ToModKit)
            {
                CurrentSkeleton = SkeletonType.Genesis8Female;
                TargetSkeleton = SkeletonType.InzoiBase;
            }
            else if (value == TransferDirection.ToDaz)
            {
                CurrentSkeleton = SkeletonType.InzoiBase;
                TargetSkeleton = SkeletonType.Genesis8Female;
            }
        }
    }

    public SkeletonType CurrentSkeleton
    {
        get => _currentSkeleton;
        set => SetProperty(ref _currentSkeleton, value);
    }

    public SkeletonType TargetSkeleton
    {
        get => _targetSkeleton;
        set => SetProperty(ref _targetSkeleton, value);
    }

    public string SourceFbxPath
    {
        get => _sourceFbxPath;
        set => SetProperty(ref _sourceFbxPath, value);
    }

    public string TexturesDir
    {
        get => _texturesDir;
        set => SetProperty(ref _texturesDir, value);
    }

    public string AiUserPrompt
    {
        get => _aiUserPrompt;
        set => SetProperty(ref _aiUserPrompt, value);
    }

    public PipelineStep? SelectedStep
    {
        get => _selectedStep;
        set => SetProperty(ref _selectedStep, value);
    }

    public bool IsRunning
    {
        get => _isRunning;
        private set => SetProperty(ref _isRunning, value);
    }

    public bool IsWaitingForUser
    {
        get => _isWaitingForUser;
        private set => SetProperty(ref _isWaitingForUser, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string LogText
    {
        get => _logText;
        private set => SetProperty(ref _logText, value);
    }

    public string LastCliErrorLog
    {
        get => _lastCliErrorLog;
        private set => SetProperty(ref _lastCliErrorLog, value);
    }

    public string RiggingSummary =>
        $"Twist 1:1: {(_settings.ForceMergeTwistToParent ? "Слияние в родителя" : "Вкл (по умолч.)")} | " +
        $"Pectoral: {(_settings.PreservePectoralBones ? "1:1 (clavicle_pec)" : "Слияние -> spine_05 (по умолч.)")} | " +
        $"VRAM Unload: {(_settings.UnloadModelBeforeHeavy3DStep ? "Вкл" : "Выкл")}";

    public AsyncRelayCommand RunPipelineCommand { get; }
    public RelayCommand ResumeManualCommand { get; }
    public RelayCommand CancelPipelineCommand { get; }
    public RelayCommand OpenJobFolderCommand { get; }
    public RelayCommand CopyErrorLogCommand { get; }
    public RelayCommand CopyFullErrorReportCommand { get; }
    public RelayCommand ClearLogsCommand { get; }

    public RelayCommand AddStepCommand { get; }
    public RelayCommand RemoveStepCommand { get; }
    public RelayCommand MoveStepUpCommand { get; }
    public RelayCommand MoveStepDownCommand { get; }
    public RelayCommand ToggleStepModeCommand { get; }

    public RelayCommand PresetToModKitFullCommand { get; }
    public RelayCommand PresetToModKitFastCommand { get; }
    public RelayCommand PresetToDazCommand { get; }

    public RelayCommand BrowseSourceFbxCommand { get; }
    public RelayCommand BrowseTexturesDirCommand { get; }

    public void UpdateSettings(AppSettings updated)
    {
        _settings = updated;
        _settings.Save();
        _settings.EnsureWorkspaceDirectories();
        ThemeService.ApplyTheme(_settings.ThemeMode);
        Copilot.ReloadDocs();
        OnPropertyChanged(nameof(Settings));
        OnPropertyChanged(nameof(SelectedThemeMode));
        OnPropertyChanged(nameof(RiggingSummary));
        AppendLog("[Settings] Конфигурация сохранена.");
    }

    private void AddStep(NodeType node)
    {
        if (IsRunning) return;
        var step = new PipelineStep
        {
            StepIndex = PipelineSteps.Count,
            Node = node,
            Mode = node == NodeType.Max3ds ? StepExecutionMode.Manual : StepExecutionMode.Auto,
            Status = StepStatus.Pending
        };
        PipelineSteps.Add(step);
        SelectedStep = step;
        ReindexSteps();
    }

    private void RemoveSelectedStep()
    {
        if (SelectedStep is null || IsRunning) return;
        PipelineSteps.Remove(SelectedStep);
        SelectedStep = PipelineSteps.FirstOrDefault();
        ReindexSteps();
    }

    private void MoveSelectedStepUp()
    {
        if (SelectedStep is null || IsRunning) return;
        var idx = PipelineSteps.IndexOf(SelectedStep);
        if (idx <= 0) return;
        PipelineSteps.Move(idx, idx - 1);
        ReindexSteps();
    }

    private void MoveSelectedStepDown()
    {
        if (SelectedStep is null || IsRunning) return;
        var idx = PipelineSteps.IndexOf(SelectedStep);
        if (idx < 0 || idx >= PipelineSteps.Count - 1) return;
        PipelineSteps.Move(idx, idx + 1);
        ReindexSteps();
    }

    private void ReindexSteps()
    {
        for (var i = 0; i < PipelineSteps.Count; i++)
        {
            PipelineSteps[i].StepIndex = i;
        }
    }

    private void ApplyPresetToModKitFull()
    {
        SelectedDirection = TransferDirection.ToModKit;
        PipelineSteps.Clear();
        PipelineSteps.Add(new PipelineStep { StepIndex = 0, Node = NodeType.DAZ, Mode = StepExecutionMode.Auto });
        PipelineSteps.Add(new PipelineStep { StepIndex = 1, Node = NodeType.Blender, Mode = StepExecutionMode.Auto });
        PipelineSteps.Add(new PipelineStep { StepIndex = 2, Node = NodeType.LocalAI, Mode = StepExecutionMode.Auto });
        PipelineSteps.Add(new PipelineStep { StepIndex = 3, Node = NodeType.Max3ds, Mode = StepExecutionMode.Manual });
        PipelineSteps.Add(new PipelineStep { StepIndex = 4, Node = NodeType.ModKit, Mode = StepExecutionMode.Auto });
    }

    private void ApplyPresetToModKitFast()
    {
        SelectedDirection = TransferDirection.ToModKit;
        PipelineSteps.Clear();
        PipelineSteps.Add(new PipelineStep { StepIndex = 0, Node = NodeType.DAZ, Mode = StepExecutionMode.Auto });
        PipelineSteps.Add(new PipelineStep { StepIndex = 1, Node = NodeType.Blender, Mode = StepExecutionMode.Auto });
        PipelineSteps.Add(new PipelineStep { StepIndex = 2, Node = NodeType.ModKit, Mode = StepExecutionMode.Auto });
    }

    private void ApplyPresetToDaz()
    {
        SelectedDirection = TransferDirection.ToDaz;
        PipelineSteps.Clear();
        PipelineSteps.Add(new PipelineStep { StepIndex = 0, Node = NodeType.ModKit, Mode = StepExecutionMode.Auto });
        PipelineSteps.Add(new PipelineStep { StepIndex = 1, Node = NodeType.Blender, Mode = StepExecutionMode.Auto });
        PipelineSteps.Add(new PipelineStep { StepIndex = 2, Node = NodeType.LocalAI, Mode = StepExecutionMode.Auto });
        PipelineSteps.Add(new PipelineStep { StepIndex = 3, Node = NodeType.DAZ, Mode = StepExecutionMode.Manual });
    }

    private async Task RunPipelineAsync()
    {
        if (IsRunning || PipelineSteps.Count == 0) return;

        IsRunning = true;
        IsWaitingForUser = false;
        LastCliErrorLog = string.Empty;
        StatusMessage = "Выполнение маршрута...";
        _cts = new CancellationTokenSource();
        RelayCommand.RaiseCanExecuteChanged();

        var dazAdapter = new DazAdapter(_processRunner);
        var blenderAdapter = new BlenderAdapter(_processRunner);
        var maxAdapter = new MaxAdapter(_processRunner);
        var modKitAdapter = new ModKitAdapter();
        var localAiAdapter = new LocalAiAdapter(_localAiService, blenderAdapter, maxAdapter);

        _activeRouter = new PipelineRouter(
            _settings,
            _backupService,
            _boneMappingService,
            _localAiService,
            dazAdapter,
            blenderAdapter,
            maxAdapter,
            modKitAdapter,
            localAiAdapter);

        _activeRouter.WaitingStateChanged += waiting =>
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                IsWaitingForUser = waiting;
                StatusMessage = waiting
                    ? "ПАУЗА: Выполните ручную правку и нажмите «Продолжить»."
                    : "Выполнение маршрута...";
                RelayCommand.RaiseCanExecuteChanged();
            });
        };

        try
        {
            var context = _activeRouter.InitializeJob(
                AssetName,
                SelectedAssetType,
                SelectedDirection,
                CurrentSkeleton,
                TargetSkeleton,
                SourceFbxPath,
                TexturesDir,
                AiUserPrompt,
                PipelineSteps,
                AppendLog,
                ReportCliError);

            _lastJobContext = context;
            RelayCommand.RaiseCanExecuteChanged();
            var ok = await _activeRouter.ExecutePipelineAsync(context, _cts.Token);
            StatusMessage = ok
                ? $"Готово! Результат: {context.Manifest.FbxFilePath}"
                : "Маршрут остановлен из-за ошибки (см. лог CLI).";
        }
        catch (OperationCanceledException)
        {
            AppendLog("[Router] Выполнение маршрута отменено пользователем.");
            StatusMessage = "Маршрут отменен.";
        }
        catch (Exception ex)
        {
            AppendLog($"[FATAL] {ex.Message}");
            ReportCliError(ex.ToString());
            StatusMessage = $"Критическая ошибка: {ex.Message}";
        }
        finally
        {
            IsRunning = false;
            IsWaitingForUser = false;
            _cts?.Dispose();
            _cts = null;
            RelayCommand.RaiseCanExecuteChanged();
        }
    }

    private void ResumeManualStep()
    {
        _activeRouter?.ResumeManualStep();
    }

    private void CancelPipeline()
    {
        _cts?.Cancel();
    }

    private void OpenLastJobFolder()
    {
        if (_lastJobContext is null || !Directory.Exists(_lastJobContext.JobDirectory)) return;
        Process.Start(new ProcessStartInfo("explorer.exe", ProcessRunnerService.QuoteArgument(_lastJobContext.JobDirectory))
        {
            UseShellExecute = true
        });
    }

    private void CopyCliErrorLog()
    {
        if (string.IsNullOrWhiteSpace(LastCliErrorLog)) return;
        Clipboard.SetText(LastCliErrorLog);
        StatusMessage = "Лог ошибки CLI скопирован в буфер обмена.";
    }

    private void CopyFullErrorReport()
    {
        var sb = new StringBuilder();
        sb.AppendLine("================ UNIVERSAL 3D HUB — FULL ERROR REPORT ================");
        sb.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"OS: {Environment.OSVersion} | .NET: {Environment.Version}");
        sb.AppendLine($"Rigging: {RiggingSummary}");
        sb.AppendLine($"ScriptsDir: {_settings.ScriptsDirectory}");
        sb.AppendLine();

        sb.AppendLine("--- 1. ПОСЛЕДНИЙ MANIFEST.JSON ---");
        if (_lastJobContext is not null && File.Exists(_lastJobContext.ManifestPath))
        {
            sb.AppendLine($"Path: {_lastJobContext.ManifestPath}");
            sb.AppendLine(File.ReadAllText(_lastJobContext.ManifestPath));
        }
        else
        {
            sb.AppendLine($"(Задача еще не запускалась. Текущие параметры: AssetName={AssetName}, Type={SelectedAssetType}, Direction={SelectedDirection}, {CurrentSkeleton} -> {TargetSkeleton}, Steps={string.Join(" -> ", PipelineSteps.Select(s => $"{s.Node}[{s.Mode}]"))})");
        }
        sb.AppendLine();

        sb.AppendLine("--- 2. ОШИБКИ CLI (StandardError) И ДИАГНОСТИКА ---");
        sb.AppendLine(string.IsNullOrWhiteSpace(LastCliErrorLog) ? "(Ошибок CLI не зафиксировано)" : LastCliErrorLog);
        sb.AppendLine();

        sb.AppendLine("--- 3. ЖУРНАЛ ВЫПОЛНЕНИЯ ШАГОВ (C#) ---");
        lock (_logLock)
        {
            var logContent = _logBuilder.ToString().Trim();
            sb.AppendLine(string.IsNullOrWhiteSpace(logContent) ? "(Журнал пуст)" : logContent);
        }

        if (!string.IsNullOrWhiteSpace(Copilot.LastCopilotError))
        {
            sb.AppendLine();
            sb.AppendLine("--- 4. ПОСЛЕДНЯЯ ОШИБКА КОПИЛОТА / LIVE BRIDGE ---");
            sb.AppendLine(Copilot.LastCopilotError);
        }

        Clipboard.SetText(sb.ToString());
        StatusMessage = "Полный отчет об ошибке (manifest.json + C# лог + CLI StandardError) скопирован в буфер обмена.";
    }

    private void ClearLogs()
    {
        lock (_logLock)
        {
            _logBuilder.Clear();
        }
        LogText = string.Empty;
        LastCliErrorLog = string.Empty;
    }

    private void AppendLog(string line)
    {
        var stamped = $"[{DateTime.Now:HH:mm:ss}] {line}";
        lock (_logLock)
        {
            _logBuilder.AppendLine(stamped);
        }

        Application.Current.Dispatcher.InvokeAsync(() =>
        {
            lock (_logLock)
            {
                LogText = _logBuilder.ToString();
            }
        });
    }

    private void ReportCliError(string errorText)
    {
        Application.Current.Dispatcher.InvokeAsync(() =>
        {
            LastCliErrorLog = string.IsNullOrWhiteSpace(LastCliErrorLog)
                ? errorText
                : $"{LastCliErrorLog}\n---\n{errorText}";
            RelayCommand.RaiseCanExecuteChanged();
        });
    }

    private void BrowseSourceFbx()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите исходный FBX-файл",
            Filter = "FBX files (*.fbx)|*.fbx|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog() == true)
        {
            SourceFbxPath = dialog.FileName;
        }
    }

    private void BrowseTexturesDir()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Выберите папку с текстурами ассета"
        };
        if (dialog.ShowDialog() == true)
        {
            TexturesDir = dialog.FolderName;
        }
    }
}
