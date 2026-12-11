using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.Services.Nodes;

namespace Universal3DHub.ViewModels;

public sealed partial class AiCopilotViewModel : ObservableObject
{
    private readonly Func<AppSettings> _getSettings;
    private readonly Func<PipelineManifest?> _getActiveManifest;
    private readonly Func<string?> _getActiveManifestPath;
    private readonly Func<DraftAssetSnapshot> _getDraftAssetInfo;
    private readonly LocalAiService _localAiService;
    private readonly ContextLoaderService _contextLoader;
    private readonly WindowCaptureService _windowCapture;
    private readonly LiveBridgeService _liveBridge;
    private readonly TexturePipelineService _texturePipeline;
    private readonly ModKitAdapter _modKitAdapter;
    private readonly Action<string> _appendMainLog;
    private readonly Action<string> _reportCliError;

    private CopilotContext _selectedContext = CopilotContext.DAZ;
    private CopilotContext _transitionTargetContext = CopilotContext.Blender;
    private string _inputText = string.Empty;
    private bool _isSending;
    private bool _isAgentLoopEnabled = true;
    private string? _latestSceneSnapshotJson;
    private string? _pendingScreenshotBase64;
    private BitmapSource? _pendingScreenshotThumbnail;
    private string _pendingScreenshotTitle = string.Empty;
    private string _docsStatusText = string.Empty;
    private string _bridgeStatusSummary = "Мосты не проверены";
    private bool _blenderOnline;
    private bool _maxOnline;
    private bool _dazWatchOnline;
    private string _lastCopilotError = string.Empty;
    private readonly List<AgentHandoffNote> _sessionHandoffs = [];

    private sealed record AgentToolRequest(string Tool, string Query, string Code, string RawJson);

    public AiCopilotViewModel(
        Func<AppSettings> getSettings,
        Func<PipelineManifest?> getActiveManifest,
        Func<string?> getActiveManifestPath,
        Func<DraftAssetSnapshot> getDraftAssetInfo,
        LocalAiService localAiService,
        IProcessRunner processRunner,
        Action<string> appendMainLog,
        Action<string> reportCliError)
    {
        _getSettings = getSettings;
        _getActiveManifest = getActiveManifest;
        _getActiveManifestPath = getActiveManifestPath;
        _getDraftAssetInfo = getDraftAssetInfo;
        _localAiService = localAiService;
        _contextLoader = new ContextLoaderService();
        _windowCapture = new WindowCaptureService();
        _liveBridge = new LiveBridgeService(processRunner);
        _texturePipeline = new TexturePipelineService();
        _modKitAdapter = new ModKitAdapter();
        _appendMainLog = appendMainLog;
        _reportCliError = reportCliError;

        ReloadDocs();

        SendMessageCommand = new AsyncRelayCommand(SendMessageAsync, () => !IsSending && (!string.IsNullOrWhiteSpace(InputText) || HasPendingScreenshot));
        CaptureScreenshotCommand = new RelayCommand(CaptureActiveWindowScreenshot);
        ClearScreenshotCommand = new RelayCommand(ClearPendingScreenshot, () => HasPendingScreenshot);
        ExecuteCodeBlockCommand = new AsyncRelayCommand(ExecuteCodeBlockAsync);
        CopyCodeBlockCommand = new RelayCommand(CopyCodeBlock);
        CheckBridgesCommand = new AsyncRelayCommand(CheckLiveBridgesAsync);
        InspectActiveSceneCommand = new AsyncRelayCommand(InspectActiveSceneAsync, () => !IsSending);
        SelectStationCommand = new RelayCommand(param =>
        {
            if (param is CopilotContext target && !IsSending)
            {
                SwitchActiveAgentStation(target, recordHandoffIfWorked: true);
            }
        }, _ => !IsSending);
        TransitionToAgentCommand = new AsyncRelayCommand(TransitionToTargetAgentAsync, () => !IsSending && TransitionTargetContext != SelectedContext);
        ReloadDocsCommand = new RelayCommand(ReloadDocs);
        ClearChatCommand = new RelayCommand(() =>
        {
            Messages.Clear();
            _latestSceneSnapshotJson = null;
            _sessionHandoffs.Clear();
        }, () => Messages.Count > 0 && !IsSending);
        UnloadVramCommand = new AsyncRelayCommand(UnloadVramAsync, () => !IsSending);

        Messages.Add(new CopilotChatMessage
        {
            Role = "assistant",
            Context = CopilotContext.DAZ,
            RawText = "Готов к работе! В каждый момент активен 1 профильный Агент-Помощник (DAZ 3D / Blender / 3ds Max / inZOI ModKit), а остальные отключены.\n" +
                      "• Переключайте активную станцию кнопками сверху или используйте «Передать →», чтобы Universal 3D Hub отключил текущего помощника, проверил/перенёс FBX и подключил следующего с эстафетой (Handoff).\n" +
                      "• Скриншот активного окна: F9 (или Ctrl+Shift+F9).",
            Segments =
            [
                new CopilotSegment
                {
                    Text = "Готов к работе! В каждый момент активен 1 профильный Агент-Помощник (DAZ 3D / Blender / 3ds Max / inZOI ModKit), а остальные отключены.\n" +
                           "• Переключайте активную станцию кнопками сверху или используйте «Передать →», чтобы Universal 3D Hub отключил текущего помощника, проверил/перенёс FBX и подключил следующего с эстафетой (Handoff).\n" +
                           "• Скриншот активного окна: F9 (или Ctrl+Shift+F9)."
                }
            ]
        });
    }

    public ObservableCollection<CopilotChatMessage> Messages { get; } = [];

    public IReadOnlyList<CopilotContext> AvailableContexts { get; } = Enum.GetValues<CopilotContext>();

    public IReadOnlyList<CopilotContext> AvailableTransitionTargets { get; } =
    [
        CopilotContext.DAZ,
        CopilotContext.Blender,
        CopilotContext.Max3ds,
        CopilotContext.ModKit
    ];

    public CopilotContext SelectedContext
    {
        get => _selectedContext;
        set
        {
            if (_selectedContext == value) return;
            SwitchActiveAgentStation(value, recordHandoffIfWorked: true);
        }
    }

    public CopilotContext TransitionTargetContext
    {
        get => _transitionTargetContext;
        set
        {
            if (SetProperty(ref _transitionTargetContext, value))
            {
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsDazActive => SelectedContext == CopilotContext.DAZ;
    public bool IsBlenderActive => SelectedContext == CopilotContext.Blender;
    public bool IsMaxActive => SelectedContext == CopilotContext.Max3ds;
    public bool IsModKitActive => SelectedContext == CopilotContext.ModKit;
    public bool IsGeneralActive => SelectedContext == CopilotContext.General;

    public string ActiveAgentStatusText
    {
        get
        {
            var stations = new[] { CopilotContext.DAZ, CopilotContext.Blender, CopilotContext.Max3ds, CopilotContext.ModKit };
            var activeLabel = GetShortStationName(SelectedContext);
            var idle = stations.Where(s => s != SelectedContext).Select(GetShortStationName);
            return $"Активен: Агент {activeLabel} | Отключены: {string.Join(", ", idle)}";
        }
    }

    public bool IsAgentLoopEnabled
    {
        get => _isAgentLoopEnabled;
        set => SetProperty(ref _isAgentLoopEnabled, value);
    }

    public string InputText
    {
        get => _inputText;
        set
        {
            if (SetProperty(ref _inputText, value))
            {
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsSending
    {
        get => _isSending;
        private set
        {
            if (SetProperty(ref _isSending, value))
            {
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool HasPendingScreenshot => !string.IsNullOrWhiteSpace(_pendingScreenshotBase64);

    public BitmapSource? PendingScreenshotThumbnail
    {
        get => _pendingScreenshotThumbnail;
        private set => SetProperty(ref _pendingScreenshotThumbnail, value);
    }

    public string PendingScreenshotTitle
    {
        get => _pendingScreenshotTitle;
        private set => SetProperty(ref _pendingScreenshotTitle, value);
    }

    public string DocsStatusText
    {
        get => _docsStatusText;
        private set => SetProperty(ref _docsStatusText, value);
    }

    public string BridgeStatusSummary
    {
        get => _bridgeStatusSummary;
        private set => SetProperty(ref _bridgeStatusSummary, value);
    }

    public bool BlenderOnline
    {
        get => _blenderOnline;
        private set => SetProperty(ref _blenderOnline, value);
    }

    public bool MaxOnline
    {
        get => _maxOnline;
        private set => SetProperty(ref _maxOnline, value);
    }

    public bool DazWatchOnline
    {
        get => _dazWatchOnline;
        private set => SetProperty(ref _dazWatchOnline, value);
    }

    public string LastCopilotError
    {
        get => _lastCopilotError;
        private set => SetProperty(ref _lastCopilotError, value);
    }

    public AsyncRelayCommand SendMessageCommand { get; }
    public RelayCommand CaptureScreenshotCommand { get; }
    public RelayCommand ClearScreenshotCommand { get; }
    public AsyncRelayCommand ExecuteCodeBlockCommand { get; }
    public RelayCommand CopyCodeBlockCommand { get; }
    public AsyncRelayCommand CheckBridgesCommand { get; }
    public AsyncRelayCommand InspectActiveSceneCommand { get; }
    public RelayCommand SelectStationCommand { get; }
    public AsyncRelayCommand TransitionToAgentCommand { get; }
    public RelayCommand ReloadDocsCommand { get; }
    public RelayCommand ClearChatCommand { get; }
    public AsyncRelayCommand UnloadVramCommand { get; }

    public void ReloadDocs()
    {
        _contextLoader.Reload(_getSettings());
        DocsStatusText = _contextLoader.DocsSummaryText;
        _appendMainLog($"[Copilot] База знаний обновлена: {DocsStatusText}");
    }

    public void AppendExternalNote(string text, CopilotContext context = CopilotContext.General)
    {
        AddSystemNote(text, context);
    }

    private void SwitchActiveAgentStation(CopilotContext nextStation, bool recordHandoffIfWorked, string? explicitHandoffSummary = null)
    {
        var previous = _selectedContext;
        if (previous == nextStation)
        {
            return;
        }

        if (recordHandoffIfWorked)
        {
            var lastAssist = Messages.LastOrDefault(m => !m.IsUser && m.Context == previous)?.RawText;
            var summary = !string.IsNullOrWhiteSpace(explicitHandoffSummary)
                ? explicitHandoffSummary
                : (!string.IsNullOrWhiteSpace(lastAssist)
                    ? TruncateOneLine(lastAssist, 260)
                    : $"Сеанс Агента {GetShortStationName(previous)} завершён пользователем.");

            RecordHandoffNote(previous, nextStation, summary);
        }

        _selectedContext = nextStation;
        _latestSceneSnapshotJson = null;

        var manifest = _getActiveManifest();
        if (manifest is not null)
        {
            manifest.ActiveAgent = nextStation.ToString();
            PersistManifestSafe(manifest);
        }

        OnPropertyChanged(nameof(SelectedContext));
        OnPropertyChanged(nameof(IsDazActive));
        OnPropertyChanged(nameof(IsBlenderActive));
        OnPropertyChanged(nameof(IsMaxActive));
        OnPropertyChanged(nameof(IsModKitActive));
        OnPropertyChanged(nameof(IsGeneralActive));
        OnPropertyChanged(nameof(ActiveAgentStatusText));

        TransitionTargetContext = SuggestNextStation(nextStation);
        RelayCommand.RaiseCanExecuteChanged();
        _appendMainLog($"[Hub] Отключён Агент {GetShortStationName(previous)} -> Активирован Агент {GetShortStationName(nextStation)}.");
    }

    private void RecordHandoffNote(CopilotContext from, CopilotContext to, string summary)
    {
        var note = new AgentHandoffNote
        {
            FromAgent = GetShortStationName(from),
            ToAgent = GetShortStationName(to),
            Summary = summary,
            Timestamp = DateTime.Now.ToString("HH:mm:ss")
        };

        _sessionHandoffs.Add(note);
        if (_sessionHandoffs.Count > 12)
        {
            _sessionHandoffs.RemoveAt(0);
        }

        var manifest = _getActiveManifest();
        if (manifest is not null)
        {
            manifest.HandoffHistory.Add(note);
            PersistManifestSafe(manifest);
        }
    }

    private void PersistManifestSafe(PipelineManifest manifest)
    {
        var path = _getActiveManifestPath();
        if (string.IsNullOrWhiteSpace(path)) return;
        try
        {
            manifest.SaveToFile(path);
        }
        catch
        {
            // Игнорируем временную блокировку файла
        }
    }

    private static CopilotContext SuggestNextStation(CopilotContext current) => current switch
    {
        CopilotContext.DAZ => CopilotContext.Blender,
        CopilotContext.Blender => CopilotContext.ModKit,
        CopilotContext.Max3ds => CopilotContext.ModKit,
        CopilotContext.ModKit => CopilotContext.Blender,
        _ => CopilotContext.DAZ
    };

    private static string GetShortStationName(CopilotContext ctx) => ctx switch
    {
        CopilotContext.DAZ => "DAZ 3D",
        CopilotContext.Blender => "Blender",
        CopilotContext.Max3ds => "3ds Max",
        CopilotContext.ModKit => "inZOI ModKit",
        _ => "Hub"
    };

    public void CaptureActiveWindowScreenshot()
    {
        try
        {
            var cap = _windowCapture.CaptureActiveOrContextWindow(SelectedContext);
            _pendingScreenshotBase64 = cap.Base64Png;
            PendingScreenshotThumbnail = cap.Thumbnail;
            PendingScreenshotTitle = $"{cap.WindowTitle} ({cap.Width}x{cap.Height})";
            OnPropertyChanged(nameof(HasPendingScreenshot));
            RelayCommand.RaiseCanExecuteChanged();
            _appendMainLog($"[Copilot] Захвачен скриншот окна: {PendingScreenshotTitle}");
        }
        catch (Exception ex)
        {
            LastCopilotError = $"Ошибка захвата скриншота: {ex.Message}";
            _reportCliError(LastCopilotError);
            _appendMainLog($"[Copilot ERR] {LastCopilotError}");
        }
    }

    private void ClearPendingScreenshot()
    {
        _pendingScreenshotBase64 = null;
        PendingScreenshotThumbnail = null;
        PendingScreenshotTitle = string.Empty;
        OnPropertyChanged(nameof(HasPendingScreenshot));
        RelayCommand.RaiseCanExecuteChanged();
    }

    private async Task InspectActiveSceneAsync()
    {
        IsSending = true;
        try
        {
            var res = await InspectStationInternalAsync(SelectedContext, _getSettings(), CancellationToken.None);
            if (!res.Ok)
            {
                LastCopilotError = $"[Inspector/{SelectedContext}] {res.Error}";
                _reportCliError(LastCopilotError);
                AddSystemNote($"Не удалось прочитать сцену {GetShortStationName(SelectedContext)}: {res.Error}", SelectedContext);
                return;
            }

            _latestSceneSnapshotJson = res.DataJson;
            var summary = string.IsNullOrWhiteSpace(res.DataJson)
                ? res.Output
                : $"{res.Output}\nСнимок загружен в контекст Агента {GetShortStationName(SelectedContext)}.";

            AddSystemNote(summary, SelectedContext);
            _appendMainLog($"[Inspector/{SelectedContext}] {res.Output}");
        }
        catch (Exception ex)
        {
            LastCopilotError = ex.ToString();
            _reportCliError(LastCopilotError);
            AddSystemNote($"Ошибка инспектора {GetShortStationName(SelectedContext)}: {ex.Message}", SelectedContext);
        }
        finally
        {
            IsSending = false;
        }
    }

    private async Task<LiveExecutionResult> InspectStationInternalAsync(
        CopilotContext station,
        AppSettings settings,
        CancellationToken ct)
    {
        switch (station)
        {
            case CopilotContext.DAZ:
                return await _liveBridge.InspectDazSceneAsync(settings, ct);
            case CopilotContext.Blender:
                return await _liveBridge.InspectBlenderSceneAsync(settings, ct);
            case CopilotContext.Max3ds:
                return await _liveBridge.InspectMaxSceneAsync(settings, ct);
            case CopilotContext.ModKit:
            {
                var draft = _getDraftAssetInfo();
                return await _liveBridge.InspectModKitWorkspaceAsync(
                    settings,
                    _getActiveManifest(),
                    draft.SourceFbxPath,
                    draft.TexturesDir,
                    draft.AssetName,
                    ct);
            }
            default:
            {
                var status = await _liveBridge.CheckStatusesAsync(settings, ct);
                var draft = _getDraftAssetInfo();
                var qa = await _liveBridge.InspectModKitWorkspaceAsync(
                    settings,
                    _getActiveManifest(),
                    draft.SourceFbxPath,
                    draft.TexturesDir,
                    draft.AssetName,
                    ct);
                var summary = $"Мосты: Blender={(status.BlenderOnline ? "ON" : "OFF")}, Max={(status.MaxOnline ? "ON" : "OFF")}, DAZ={(status.DazWatchOnline ? "Watch" : "Queue")}.\n{qa.Output}";
                return new LiveExecutionResult(true, summary, string.Empty, qa.DataJson);
            }
        }
    }

    private async Task TransitionToTargetAgentAsync()
    {
        var target = TransitionTargetContext;
        if (target == SelectedContext)
        {
            return;
        }

        IsSending = true;
        try
        {
            var msg = await ExecuteHubTransitionInternalAsync(
                SelectedContext,
                target,
                reason: "Запрос пользователя на переход между программами",
                CancellationToken.None);
            AddSystemNote(msg, target);
        }
        catch (Exception ex)
        {
            LastCopilotError = ex.ToString();
            _reportCliError(LastCopilotError);
            AddSystemNote($"Ошибка перехода через Hub: {ex.Message}", SelectedContext);
        }
        finally
        {
            IsSending = false;
        }
    }

    private async Task<string> ExecuteHubTransitionInternalAsync(
        CopilotContext from,
        CopilotContext to,
        string reason,
        CancellationToken ct)
    {
        var settings = _getSettings();
        settings.EnsureWorkspaceDirectories();
        var ctx = BuildEffectiveJobContext(settings);
        var logLines = new List<string>
        {
            $"[Hub Диспетчер] Переход: {GetShortStationName(from)} -> {GetShortStationName(to)} ({reason})"
        };

        // 1. Выгружаем модель из VRAM перед операциями экспорта/импорта при включенной опции
        await _localAiService.UnloadVramModelAsync(settings, _appendMainLog, ct);

        // 2. Экспорт из исходящего живого моста (если это Blender или 3ds Max и мост онлайн)
        var workingFbx = ctx.Manifest.FbxFilePath;
        if (from == CopilotContext.Blender)
        {
            var ping = await _liveBridge.CheckStatusesAsync(settings, ct);
            if (ping.BlenderOnline)
            {
                var expRes = await _liveBridge.ExecuteBlenderStructuredActionAsync(
                    new Dictionary<string, object?> { ["action"] = "export_modkit_fbx", ["path"] = workingFbx },
                    settings,
                    ct);
                logLines.Add(expRes.Ok
                    ? $"[Hub/Export Blender] {expRes.Output}"
                    : $"[Hub/Export Blender WARN] {expRes.Error}");
            }
        }
        else if (from == CopilotContext.Max3ds)
        {
            var ping = await _liveBridge.CheckStatusesAsync(settings, ct);
            if (ping.MaxOnline)
            {
                var expRes = await _liveBridge.ExecuteMaxStructuredActionAsync(
                    new Dictionary<string, object?> { ["action"] = "export_fbx", ["path"] = workingFbx },
                    settings,
                    ct);
                logLines.Add(expRes.Ok
                    ? $"[Hub/Export 3dsMax] {expRes.Output}"
                    : $"[Hub/Export 3dsMax WARN] {expRes.Error}");
            }
        }

        // 3. Проверка FBX и контракта ModKit
        var qa = await _liveBridge.InspectModKitWorkspaceAsync(
            settings,
            ctx.Manifest,
            workingFbx,
            ctx.Manifest.TexturesDir,
            ctx.Manifest.AssetName,
            ct);
        logLines.Add($"[Hub Validate] {qa.Output}");

        // 4. Если целевая станция — ModKit, сразу конвертируем текстуры и собираем пакет
        if (to == CopilotContext.ModKit && File.Exists(workingFbx))
        {
            var mkRes = await _modKitAdapter.ImportFromWorkspaceAsync(ctx, StepExecutionMode.Auto, ct);
            logLines.Add(mkRes.Success
                ? $"[Hub -> ModKit] {mkRes.Message}"
                : $"[Hub -> ModKit ERR] {mkRes.Message}");
        }
        else if (to == CopilotContext.Blender && File.Exists(workingFbx))
        {
            var ping = await _liveBridge.CheckStatusesAsync(settings, ct);
            if (ping.BlenderOnline)
            {
                var impRes = await _liveBridge.ExecuteBlenderStructuredActionAsync(
                    new Dictionary<string, object?> { ["action"] = "import_fbx", ["path"] = workingFbx },
                    settings,
                    ct);
                logLines.Add(impRes.Ok
                    ? $"[Hub -> Blender Import] {impRes.Output}"
                    : $"[Hub -> Blender Import WARN] {impRes.Error}");
            }
            else
            {
                logLines.Add($"[Hub -> Blender] Мост Blender офлайн — откройте Blender с аддоном или запустите шаг Blender в маршруте. FBX готов: {workingFbx}");
            }
        }
        else if (to == CopilotContext.Max3ds && File.Exists(workingFbx))
        {
            var ping = await _liveBridge.CheckStatusesAsync(settings, ct);
            if (ping.MaxOnline)
            {
                var impRes = await _liveBridge.ExecuteMaxStructuredActionAsync(
                    new Dictionary<string, object?> { ["action"] = "import_fbx", ["path"] = workingFbx },
                    settings,
                    ct);
                logLines.Add(impRes.Ok
                    ? $"[Hub -> 3ds Max Import] {impRes.Output}"
                    : $"[Hub -> 3ds Max Import WARN] {impRes.Error}");
            }
            else
            {
                logLines.Add($"[Hub -> 3ds Max] Мост Max офлайн — запустите Scripts/max_live_listener.py. FBX готов: {workingFbx}");
            }
        }
        else if (!File.Exists(workingFbx))
        {
            logLines.Add($"[Hub INFO] Рабочий FBX пока отсутствует ({workingFbx}) — переключаем только активного помощника.");
        }

        // 5. Отключаем старого агента, записываем эстафету и подключаем нового агента
        var handoffSummary = $"{reason}. {qa.Output}";
        SwitchActiveAgentStation(to, recordHandoffIfWorked: true, explicitHandoffSummary: handoffSummary);

        // 6. Снимаем свежий снимок новой станции (если она живая или ModKit)
        var inspectNew = await InspectStationInternalAsync(to, settings, ct);
        if (inspectNew.Ok)
        {
            _latestSceneSnapshotJson = inspectNew.DataJson;
            logLines.Add($"[Hub -> Агент {GetShortStationName(to)}] Снимок загружен: {inspectNew.Output}");
        }

        var fullReport = string.Join(Environment.NewLine, logLines);
        _appendMainLog(fullReport);
        return fullReport;
    }

    private JobContext BuildEffectiveJobContext(AppSettings settings)
    {
        var active = _getActiveManifest();
        var activePath = _getActiveManifestPath();
        if (active is not null && !string.IsNullOrWhiteSpace(activePath))
        {
            return new JobContext
            {
                JobDirectory = Path.GetDirectoryName(activePath) ?? settings.StagingDir,
                ManifestPath = activePath,
                Manifest = active,
                Settings = settings,
                Log = _appendMainLog,
                ReportCliError = _reportCliError
            };
        }

        var draft = _getDraftAssetInfo();
        var safeAsset = Regex.Replace(string.IsNullOrWhiteSpace(draft.AssetName) ? "ModKit_Asset" : draft.AssetName.Trim(), @"[^A-Za-z0-9_\-]+", "_");
        var stagingDir = Path.Combine(settings.StagingDir, $"Interactive_{safeAsset}");
        var stagingTexDir = Path.Combine(stagingDir, "Textures");
        Directory.CreateDirectory(stagingDir);
        Directory.CreateDirectory(stagingTexDir);

        var stagingFbx = Path.Combine(stagingDir, "current.fbx");
        if (!string.IsNullOrWhiteSpace(draft.SourceFbxPath) && File.Exists(draft.SourceFbxPath))
        {
            if (!File.Exists(stagingFbx) || File.GetLastWriteTimeUtc(draft.SourceFbxPath) > File.GetLastWriteTimeUtc(stagingFbx))
            {
                File.Copy(draft.SourceFbxPath, stagingFbx, overwrite: true);
            }
        }

        if (!string.IsNullOrWhiteSpace(draft.TexturesDir) && Directory.Exists(draft.TexturesDir))
        {
            foreach (var file in Directory.GetFiles(draft.TexturesDir, "*.*", SearchOption.TopDirectoryOnly))
            {
                var dest = Path.Combine(stagingTexDir, Path.GetFileName(file));
                if (!File.Exists(dest))
                {
                    File.Copy(file, dest, overwrite: false);
                }
            }
        }

        var manifest = new PipelineManifest
        {
            JobId = $"Live_{safeAsset}",
            AssetName = safeAsset,
            AssetType = draft.AssetType,
            Direction = draft.Direction,
            CurrentSkeleton = draft.CurrentSkeleton,
            TargetSkeleton = draft.TargetSkeleton,
            FbxFilePath = File.Exists(stagingFbx) ? stagingFbx : draft.SourceFbxPath,
            TexturesDir = Directory.Exists(draft.TexturesDir) ? draft.TexturesDir : stagingTexDir,
            ActiveAgent = SelectedContext.ToString(),
            HandoffHistory = [.. _sessionHandoffs]
        };

        return new JobContext
        {
            JobDirectory = stagingDir,
            ManifestPath = Path.Combine(stagingDir, "manifest.json"),
            Manifest = manifest,
            Settings = settings,
            Log = _appendMainLog,
            ReportCliError = _reportCliError
        };
    }

    private async Task SendMessageAsync()
    {
        var prompt = InputText.Trim();
        if (string.IsNullOrWhiteSpace(prompt) && !HasPendingScreenshot)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(prompt))
        {
            prompt = "Проанализируй приложенный скриншот и подскажи следующие шаги.";
        }

        var activeStation = SelectedContext;
        var userMsg = new CopilotChatMessage
        {
            Role = "user",
            Context = activeStation,
            RawText = prompt,
            ScreenshotBase64 = _pendingScreenshotBase64,
            ScreenshotThumbnail = PendingScreenshotThumbnail,
            CapturedWindowTitle = PendingScreenshotTitle,
            Segments = [new CopilotSegment { Text = prompt }]
        };

        Messages.Add(userMsg);
        InputText = string.Empty;
        ClearPendingScreenshot();
        IsSending = true;

        try
        {
            var settings = _getSettings();
            if (!IsAgentLoopEnabled)
            {
                var systemPrompt = _contextLoader.BuildCopilotSystemPrompt(
                    activeStation,
                    _getActiveManifest(),
                    settings,
                    isAgentLoopEnabled: false,
                    latestSceneSnapshot: _latestSceneSnapshotJson,
                    latestUserPrompt: prompt,
                    handoffs: GetCombinedHandoffs());

                var rawReply = await _localAiService.SendCopilotChatAsync(
                    Messages.ToList(),
                    systemPrompt,
                    settings,
                    CancellationToken.None);

                var reply = LocalAiService.StripThinkBlocks(rawReply);
                var segments = ParseMessageSegments(reply, activeStation);
                Messages.Add(new CopilotChatMessage
                {
                    Role = "assistant",
                    Context = activeStation,
                    RawText = reply,
                    Segments = segments
                });
                LastCopilotError = string.Empty;
                return;
            }

            await RunAgentLoopAsync(activeStation, settings);
        }
        catch (Exception ex)
        {
            var errMsg = $"Ошибка LocalAI в чате копилота: {ex.Message}";
            LastCopilotError = ex.ToString();
            _reportCliError(errMsg);
            _appendMainLog($"[Copilot ERR] {errMsg}");
            AddSystemNote(errMsg, SelectedContext);
        }
        finally
        {
            IsSending = false;
        }
    }

    private IReadOnlyList<AgentHandoffNote> GetCombinedHandoffs()
    {
        var manifest = _getActiveManifest();
        return manifest is { HandoffHistory.Count: > 0 } ? manifest.HandoffHistory : _sessionHandoffs;
    }

    private async Task RunAgentLoopAsync(CopilotContext station, AppSettings settings)
    {
        const int maxIterations = 5;
        var conversation = Messages.ToList();
        var originalUserPrompt = conversation.LastOrDefault(m => m.IsUser)?.RawText ?? string.Empty;

        for (var step = 1; step <= maxIterations; step++)
        {
            var systemPrompt = _contextLoader.BuildCopilotSystemPrompt(
                station,
                _getActiveManifest(),
                settings,
                isAgentLoopEnabled: true,
                latestSceneSnapshot: _latestSceneSnapshotJson,
                latestUserPrompt: originalUserPrompt,
                handoffs: GetCombinedHandoffs());

            var rawReply = await _localAiService.SendCopilotChatAsync(
                conversation,
                systemPrompt,
                settings,
                CancellationToken.None);

            var reply = LocalAiService.StripThinkBlocks(rawReply);
            var toolReq = TryParseAgentToolRequest(reply);
            var segments = ParseMessageSegments(reply, station);

            if (toolReq is not null && !string.IsNullOrWhiteSpace(toolReq.Code) && !segments.Any(s => s.IsCode))
            {
                var (lang, targetNode) = toolReq.Tool.Trim().ToLowerInvariant() switch
                {
                    "exec_blender" => ("python", NodeType.Blender),
                    "exec_max" => ("pymxs", NodeType.Max3ds),
                    _ => ("daz", NodeType.DAZ)
                };
                segments.Add(new CopilotSegment
                {
                    CodeBlock = new CopilotCodeBlock
                    {
                        Language = lang,
                        TargetTool = targetNode,
                        Code = toolReq.Code
                    }
                });
            }

            var assistantMsg = new CopilotChatMessage
            {
                Role = "assistant",
                Context = station,
                RawText = reply,
                Segments = segments
            };
            Messages.Add(assistantMsg);
            conversation.Add(assistantMsg);
            LastCopilotError = string.Empty;

            if (toolReq is not null)
            {
                var (observation, shouldStopLoop) = await ExecuteAgentToolAsync(station, toolReq, step, maxIterations, settings, assistantMsg);
                if (shouldStopLoop)
                {
                    break;
                }

                conversation.Add(new CopilotChatMessage
                {
                    Role = "user",
                    Context = station,
                    RawText = observation,
                    Segments = [new CopilotSegment { Text = observation }]
                });
                continue;
            }

            // Если модель в авто-цикле сразу выдала блок кода (DAZ / Blender / 3ds Max), выполняем его с Undo
            var expectedToolNode = station switch
            {
                CopilotContext.DAZ => NodeType.DAZ,
                CopilotContext.Blender => NodeType.Blender,
                CopilotContext.Max3ds => NodeType.Max3ds,
                _ => (NodeType?)null
            };

            var autoBlock = expectedToolNode is null
                ? null
                : segments.Select(s => s.CodeBlock).FirstOrDefault(b => b is not null && b.TargetTool == expectedToolNode.Value);

            if (autoBlock is null)
            {
                break;
            }

            await ExecuteCodeBlockAsync(autoBlock);
            if (autoBlock.ExecutionSucceeded)
            {
                break;
            }

            var fixPrompt = $"[Агент {GetShortStationName(station)} Шаг {step}/{maxIterations}] Скрипт завершился с ошибкой:\n{autoBlock.ExecutionOutput}\nИсправь код и попробуй снова.";
            conversation.Add(new CopilotChatMessage
            {
                Role = "user",
                Context = station,
                RawText = fixPrompt,
                Segments = [new CopilotSegment { Text = fixPrompt }]
            });
        }
    }

    private async Task<(string Observation, bool StopLoop)> ExecuteAgentToolAsync(
        CopilotContext station,
        AgentToolRequest req,
        int step,
        int maxSteps,
        AppSettings settings,
        CopilotChatMessage assistantMsg)
    {
        var toolLower = req.Tool.Trim().ToLowerInvariant();
        var stationLabel = GetShortStationName(station);

        if (toolLower == "inspect_scene")
        {
            _appendMainLog($"[Агент {stationLabel} {step}/{maxSteps}] Инспекция сцены / проекта...");
            var res = await InspectStationInternalAsync(station, settings, CancellationToken.None);
            if (res.Ok)
            {
                _latestSceneSnapshotJson = res.DataJson;
                AddSystemNote($"[Агент {stationLabel} {step}/{maxSteps}] {res.Output}", station);
                return ($"[РЕЗУЛЬТАТ inspect_scene]:\n{TruncateForContext(res.DataJson ?? res.Output, 6500)}", false);
            }

            AddSystemNote($"[Агент {stationLabel} {step}/{maxSteps}] Ошибка инспекции: {res.Error}", station);
            return ($"[ОШИБКА inspect_scene]: {res.Error}", false);
        }

        if (toolLower == "request_hub_handoff")
        {
            using var doc = JsonDocument.Parse(req.RawJson);
            var toRaw = doc.RootElement.TryGetProperty("to", out var toProp) ? toProp.GetString() ?? string.Empty : string.Empty;
            var reason = doc.RootElement.TryGetProperty("reason", out var rProp) ? rProp.GetString() ?? "Запрос агента" : "Запрос агента";
            if (!TryParseTargetContext(toRaw, out var targetContext))
            {
                return ($"[ОШИБКА request_hub_handoff]: Неизвестная целевая станция '{toRaw}'. Доступны: DAZ, Blender, Max3ds, ModKit.", false);
            }

            var report = await ExecuteHubTransitionInternalAsync(station, targetContext, reason, CancellationToken.None);
            AddSystemNote(report, targetContext);
            return (report, true);
        }

        // --- DAZ Tools ---
        if (toolLower == "search_library")
        {
            _appendMainLog($"[DAZ Agent {step}/{maxSteps}] Поиск в библиотеке DAZ: '{req.Query}'...");
            var res = await _liveBridge.SearchDazLibraryAsync(req.Query, settings, CancellationToken.None);
            if (res.Ok)
            {
                AddSystemNote($"[DAZ Agent {step}/{maxSteps}] Поиск '{req.Query}': {res.Output}", CopilotContext.DAZ);
                return ($"[РЕЗУЛЬТАТ search_library('{req.Query}')]:\n{TruncateForContext(res.DataJson ?? res.Output, 5500)}", false);
            }

            AddSystemNote($"[DAZ Agent {step}/{maxSteps}] Ошибка поиска '{req.Query}': {res.Error}", CopilotContext.DAZ);
            return ($"[ОШИБКА search_library]: {res.Error}", false);
        }

        if (toolLower is "set_morphs" or "load_and_fit" or "pose_and_keyframe" or "import_3d_file")
        {
            _appendMainLog($"[DAZ Agent {step}/{maxSteps}] Вызов инструмента {toolLower} (с Undo)...");
            var payload = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            payload.Remove("tool");
            payload["action"] = toolLower;

            var res = await _liveBridge.ExecuteDazStructuredActionAsync(payload, settings, CancellationToken.None);
            if (res.Ok)
            {
                AddSystemNote($"[DAZ Agent {step}/{maxSteps}] {toolLower}: {res.Output}", CopilotContext.DAZ);
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3000)}";
                return ($"[РЕЗУЛЬТАТ {toolLower} OK]: {res.Output}{dataNote}", false);
            }

            LastCopilotError = $"[DAZ Agent/{toolLower}] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[DAZ Agent {step}/{maxSteps}] Ошибка {toolLower}: {res.Error}", CopilotContext.DAZ);
            return ($"[ОШИБКА {toolLower}]: {res.Error}\nЛог: {res.Output}", false);
        }

        // --- Blender & 3ds Max Structured Actions ---
        if (toolLower == "blender_action")
        {
            var payload = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            payload.Remove("tool");
            _appendMainLog($"[Blender Agent {step}/{maxSteps}] Выполнение action={payload.GetValueOrDefault("action")}...");
            var res = await _liveBridge.ExecuteBlenderStructuredActionAsync(payload, settings, CancellationToken.None);
            if (res.Ok)
            {
                AddSystemNote($"[Blender Agent {step}/{maxSteps}] {res.Output}", CopilotContext.Blender);
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3000)}";
                return ($"[РЕЗУЛЬТАТ blender_action OK]: {res.Output}{dataNote}", false);
            }

            LastCopilotError = $"[Blender Agent] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[Blender Agent {step}/{maxSteps}] Ошибка: {res.Error}", CopilotContext.Blender);
            return ($"[ОШИБКА blender_action]: {res.Error}", false);
        }

        if (toolLower == "max_action")
        {
            var payload = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            payload.Remove("tool");
            _appendMainLog($"[Max Agent {step}/{maxSteps}] Выполнение action={payload.GetValueOrDefault("action")}...");
            var res = await _liveBridge.ExecuteMaxStructuredActionAsync(payload, settings, CancellationToken.None);
            if (res.Ok)
            {
                AddSystemNote($"[Max Agent {step}/{maxSteps}] {res.Output}", CopilotContext.Max3ds);
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3000)}";
                return ($"[РЕЗУЛЬТАТ max_action OK]: {res.Output}{dataNote}", false);
            }

            LastCopilotError = $"[Max Agent] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[Max Agent {step}/{maxSteps}] Ошибка: {res.Error}", CopilotContext.Max3ds);
            return ($"[ОШИБКА max_action]: {res.Error}", false);
        }

        // --- ModKit Tools ---
        if (toolLower == "convert_textures_ue5")
        {
            _appendMainLog($"[ModKit Agent {step}/{maxSteps}] Конвертация текстур в UE5 PBR...");
            var ctx = BuildEffectiveJobContext(settings);
            var summary = _texturePipeline.ProcessForModKit(ctx);
            var note = $"UE5 PBR готово: _D={summary.ConvertedDiffuseCount}, _N={summary.ConvertedNormalCount}, _ORM={summary.PackedOrmCount}, _M={summary.ConvertedMaskCount}.";
            AddSystemNote($"[ModKit Agent {step}/{maxSteps}] {note}", CopilotContext.ModKit);
            return ($"[РЕЗУЛЬТАТ convert_textures_ue5]: {note}", false);
        }

        if (toolLower == "prepare_modkit_package")
        {
            _appendMainLog($"[ModKit Agent {step}/{maxSteps}] Сборка и валидация пакета ModKit...");
            var ctx = BuildEffectiveJobContext(settings);
            var mkRes = await _modKitAdapter.ImportFromWorkspaceAsync(ctx, StepExecutionMode.Auto, CancellationToken.None);
            AddSystemNote($"[ModKit Agent {step}/{maxSteps}] {mkRes.Message}", CopilotContext.ModKit);
            return (mkRes.Success
                ? $"[РЕЗУЛЬТАТ prepare_modkit_package OK]: {mkRes.Message}"
                : $"[ОШИБКА prepare_modkit_package]: {mkRes.Message}", false);
        }

        // --- Arbitrary Script Execution (with Undo) ---
        if (toolLower is "exec_daz" or "exec_blender" or "exec_max")
        {
            var targetNode = toolLower switch
            {
                "exec_blender" => NodeType.Blender,
                "exec_max" => NodeType.Max3ds,
                _ => NodeType.DAZ
            };

            _appendMainLog($"[{targetNode} Agent {step}/{maxSteps}] Выполнение кода с Undo...");
            var codeBlock = assistantMsg.Segments.Select(s => s.CodeBlock).FirstOrDefault(b => b is not null);
            var res = await _liveBridge.ExecuteInLiveEditorAsync(targetNode, req.Code, settings, CancellationToken.None);

            if (codeBlock is not null)
            {
                codeBlock.ExecutionSucceeded = res.Ok;
                codeBlock.ExecutionOutput = res.Ok
                    ? (string.IsNullOrWhiteSpace(res.Output) ? "Выполнено успешно (Undo сохранен)." : res.Output)
                    : $"Ошибка: {res.Error}";
            }

            if (res.Ok)
            {
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3000)}";
                return ($"[РЕЗУЛЬТАТ {toolLower} OK]: {res.Output}{dataNote}", false);
            }

            LastCopilotError = $"[{targetNode} Agent] {res.Error}";
            _reportCliError(LastCopilotError);
            return ($"[ОШИБКА {toolLower}]: {res.Error}\nЛог: {res.Output}", false);
        }

        return ($"[ОШИБКА]: Неизвестный инструмент '{req.Tool}'.", false);
    }

    private static bool TryParseTargetContext(string raw, out CopilotContext target)
    {
        var token = raw.Trim().ToLowerInvariant();
        switch (token)
        {
            case "daz":
            case "daz 3d":
            case "daz3d":
                target = CopilotContext.DAZ;
                return true;
            case "blender":
                target = CopilotContext.Blender;
                return true;
            case "max":
            case "max3ds":
            case "3dsmax":
            case "3ds max":
            case "3dmax":
                target = CopilotContext.Max3ds;
                return true;
            case "modkit":
            case "inzoi":
            case "inzoi_mod":
            case "inzoi modkit":
                target = CopilotContext.ModKit;
                return true;
            default:
                target = CopilotContext.General;
                return false;
        }
    }

    private void AddSystemNote(string text, CopilotContext context)
    {
        Messages.Add(new CopilotChatMessage
        {
            Role = "assistant",
            Context = context,
            RawText = text,
            Segments = [new CopilotSegment { Text = text }]
        });
    }

    private static string TruncateForContext(string value, int maxChars)
    {
        return value.Length <= maxChars ? value : value[..maxChars] + "\n...[сокращено]";
    }

    private static string TruncateOneLine(string value, int maxChars)
    {
        var single = Regex.Replace(value.ReplaceLineEndings(" "), @"\s+", " ").Trim();
        return single.Length <= maxChars ? single : single[..maxChars] + "...";
    }

    private static AgentToolRequest? TryParseAgentToolRequest(string markdown)
    {
        var match = AgentToolFenceRegex().Match(markdown);
        if (!match.Success)
        {
            return null;
        }

        var jsonText = match.Groups[1].Value.Trim();
        try
        {
            using var doc = JsonDocument.Parse(jsonText);
            var root = doc.RootElement;
            var tool = root.TryGetProperty("tool", out var tProp) ? tProp.GetString() ?? string.Empty : string.Empty;
            var query = root.TryGetProperty("query", out var qProp) ? qProp.GetString() ?? string.Empty : string.Empty;
            var code = root.TryGetProperty("code", out var cProp) ? cProp.GetString() ?? string.Empty : string.Empty;
            return string.IsNullOrWhiteSpace(tool) ? null : new AgentToolRequest(tool, query, code, jsonText);
        }
        catch
        {
            return null;
        }
    }

    private async Task ExecuteCodeBlockAsync(object? param)
    {
        if (param is not CopilotCodeBlock block || block.IsExecuting)
        {
            return;
        }

        block.IsExecuting = true;
        block.ExecutionOutput = "Отправка команды в Live Bridge (создание Undo)...";

        try
        {
            var res = await _liveBridge.ExecuteInLiveEditorAsync(
                block.TargetTool,
                block.Code,
                _getSettings(),
                CancellationToken.None);

            block.ExecutionSucceeded = res.Ok;
            if (res.Ok)
            {
                block.ExecutionOutput = string.IsNullOrWhiteSpace(res.Output)
                    ? "Выполнено успешно (шаг Undo создан)."
                    : res.Output;
                _appendMainLog($"[LiveBridge/{block.TargetTool}] Скрипт выполнен успешно.");
            }
            else
            {
                block.ExecutionOutput = $"Ошибка: {res.Error}";
                LastCopilotError = $"[LiveBridge/{block.TargetTool}] {res.Error}";
                _reportCliError(LastCopilotError);
                _appendMainLog($"[LiveBridge ERR] {res.Error}");
            }
        }
        catch (Exception ex)
        {
            block.ExecutionSucceeded = false;
            block.ExecutionOutput = $"Исключение: {ex.Message}";
            LastCopilotError = ex.ToString();
            _reportCliError(LastCopilotError);
        }
        finally
        {
            block.IsExecuting = false;
        }
    }

    private void CopyCodeBlock(object? param)
    {
        if (param is not CopilotCodeBlock block || string.IsNullOrEmpty(block.Code))
        {
            return;
        }
        Clipboard.SetText(block.Code);
        _appendMainLog($"[Copilot] Код ({block.Language}) скопирован в буфер обмена.");
    }

    private async Task CheckLiveBridgesAsync()
    {
        var status = await _liveBridge.CheckStatusesAsync(_getSettings(), CancellationToken.None);
        BlenderOnline = status.BlenderOnline;
        MaxOnline = status.MaxOnline;
        DazWatchOnline = status.DazWatchOnline;

        BridgeStatusSummary =
            $"Blender: {(status.BlenderOnline ? "ON" : "OFF")} | " +
            $"Max: {(status.MaxOnline ? "ON" : "OFF")} | " +
            $"DAZ: {(status.DazWatchOnline ? "Watch" : "Queue")}";
        _appendMainLog($"[LiveBridge] {BridgeStatusSummary}");
    }

    private async Task UnloadVramAsync()
    {
        await _localAiService.UnloadVramModelAsync(_getSettings(), _appendMainLog, CancellationToken.None);
    }

    public static List<CopilotSegment> ParseMessageSegments(string markdown, CopilotContext context)
    {
        var segments = new List<CopilotSegment>();
        if (string.IsNullOrEmpty(markdown))
        {
            return segments;
        }

        var matches = CodeFenceRegex().Matches(markdown);
        var cursor = 0;

        foreach (Match match in matches)
        {
            if (match.Index > cursor)
            {
                var plainBefore = markdown[cursor..match.Index].Trim();
                if (!string.IsNullOrWhiteSpace(plainBefore))
                {
                    segments.Add(new CopilotSegment { Text = plainBefore });
                }
            }

            var langRaw = match.Groups[1].Value.Trim();
            var codeBody = match.Groups[2].Value.Trim();
            if (!string.IsNullOrWhiteSpace(codeBody))
            {
                if (langRaw.Equals("agent_tool", StringComparison.OrdinalIgnoreCase))
                {
                    cursor = match.Index + match.Length;
                    continue;
                }

                var tool = InferTargetTool(langRaw, codeBody, context);
                segments.Add(new CopilotSegment
                {
                    CodeBlock = new CopilotCodeBlock
                    {
                        Language = string.IsNullOrWhiteSpace(langRaw) ? "code" : langRaw,
                        TargetTool = tool,
                        Code = codeBody
                    }
                });
            }

            cursor = match.Index + match.Length;
        }

        if (cursor < markdown.Length)
        {
            var tail = markdown[cursor..].Trim();
            if (!string.IsNullOrWhiteSpace(tail))
            {
                segments.Add(new CopilotSegment { Text = tail });
            }
        }

        if (segments.Count == 0)
        {
            segments.Add(new CopilotSegment { Text = markdown });
        }

        return segments;
    }

    private static NodeType InferTargetTool(string lang, string code, CopilotContext context)
    {
        var l = lang.ToLowerInvariant();
        if (l is "daz" or "dsa" or "js" or "javascript")
        {
            return NodeType.DAZ;
        }
        if (l is "pymxs" or "max" or "maxscript")
        {
            return NodeType.Max3ds;
        }
        if (code.Contains("import pymxs", StringComparison.OrdinalIgnoreCase) ||
            code.Contains("pymxs.runtime", StringComparison.OrdinalIgnoreCase))
        {
            return NodeType.Max3ds;
        }
        if (code.Contains("import bpy", StringComparison.OrdinalIgnoreCase) ||
            code.Contains("bpy.", StringComparison.OrdinalIgnoreCase))
        {
            return NodeType.Blender;
        }
        if (code.Contains("DzFbx", StringComparison.OrdinalIgnoreCase) ||
            code.Contains("Scene.getPrimarySelection", StringComparison.OrdinalIgnoreCase) ||
            code.Contains("ContentMgr", StringComparison.OrdinalIgnoreCase))
        {
            return NodeType.DAZ;
        }

        return context switch
        {
            CopilotContext.Max3ds => NodeType.Max3ds,
            CopilotContext.DAZ => NodeType.DAZ,
            _ => NodeType.Blender
        };
    }

    [GeneratedRegex(@"```agent_tool\s*\r?\n([\s\S]*?)```", RegexOptions.Multiline)]
    private static partial Regex AgentToolFenceRegex();

    [GeneratedRegex(@"```([A-Za-z0-9_+-]*)\s*\r?\n([\s\S]*?)```", RegexOptions.Multiline)]
    private static partial Regex CodeFenceRegex();
}
