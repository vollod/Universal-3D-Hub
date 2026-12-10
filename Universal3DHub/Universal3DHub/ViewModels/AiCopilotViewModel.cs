using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;
using Universal3DHub.Services;

namespace Universal3DHub.ViewModels;

public sealed partial class AiCopilotViewModel : ObservableObject
{
    private readonly Func<AppSettings> _getSettings;
    private readonly Func<PipelineManifest?> _getActiveManifest;
    private readonly LocalAiService _localAiService;
    private readonly ContextLoaderService _contextLoader;
    private readonly WindowCaptureService _windowCapture;
    private readonly LiveBridgeService _liveBridge;
    private readonly Action<string> _appendMainLog;
    private readonly Action<string> _reportCliError;

    private CopilotContext _selectedContext = CopilotContext.General;
    private string _inputText = string.Empty;
    private bool _isSending;
    private string? _pendingScreenshotBase64;
    private BitmapSource? _pendingScreenshotThumbnail;
    private string _pendingScreenshotTitle = string.Empty;
    private string _docsStatusText = string.Empty;
    private string _bridgeStatusSummary = "Мосты не проверены";
    private bool _blenderOnline;
    private bool _maxOnline;
    private bool _dazWatchOnline;
    private string _lastCopilotError = string.Empty;

    public AiCopilotViewModel(
        Func<AppSettings> getSettings,
        Func<PipelineManifest?> getActiveManifest,
        LocalAiService localAiService,
        IProcessRunner processRunner,
        Action<string> appendMainLog,
        Action<string> reportCliError)
    {
        _getSettings = getSettings;
        _getActiveManifest = getActiveManifest;
        _localAiService = localAiService;
        _contextLoader = new ContextLoaderService();
        _windowCapture = new WindowCaptureService();
        _liveBridge = new LiveBridgeService(processRunner);
        _appendMainLog = appendMainLog;
        _reportCliError = reportCliError;

        ReloadDocs();

        SendMessageCommand = new AsyncRelayCommand(SendMessageAsync, () => !IsSending && (!string.IsNullOrWhiteSpace(InputText) || HasPendingScreenshot));
        CaptureScreenshotCommand = new RelayCommand(CaptureActiveWindowScreenshot);
        ClearScreenshotCommand = new RelayCommand(ClearPendingScreenshot, () => HasPendingScreenshot);
        ExecuteCodeBlockCommand = new AsyncRelayCommand(ExecuteCodeBlockAsync);
        CopyCodeBlockCommand = new RelayCommand(CopyCodeBlock);
        CheckBridgesCommand = new AsyncRelayCommand(CheckLiveBridgesAsync);
        ReloadDocsCommand = new RelayCommand(ReloadDocs);
        ClearChatCommand = new RelayCommand(() => Messages.Clear(), () => Messages.Count > 0 && !IsSending);
        UnloadVramCommand = new AsyncRelayCommand(UnloadVramAsync, () => !IsSending);

        Messages.Add(new CopilotChatMessage
        {
            Role = "assistant",
            Context = CopilotContext.General,
            RawText = "Готов к работе! Выберите контекст (DAZ / Blender / 3ds Max / inZOI ModKit), приложите скриншот активного окна (кнопка или F9 / Ctrl+Shift+F9) или попросите сгенерировать скрипт — под каждым блоком кода появится кнопка «Выполнить в 3D-редакторе» с автоматическим шагом Undo.",
            Segments =
            [
                new CopilotSegment
                {
                    Text = "Готов к работе! Выберите контекст (DAZ / Blender / 3ds Max / inZOI ModKit), приложите скриншот активного окна (кнопка или F9 / Ctrl+Shift+F9) или попросите сгенерировать скрипт — под каждым блоком кода появится кнопка «Выполнить в 3D-редакторе» с автоматическим шагом Undo."
                }
            ]
        });
    }

    public ObservableCollection<CopilotChatMessage> Messages { get; } = [];

    public IReadOnlyList<CopilotContext> AvailableContexts { get; } = Enum.GetValues<CopilotContext>();

    public CopilotContext SelectedContext
    {
        get => _selectedContext;
        set => SetProperty(ref _selectedContext, value);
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
    public RelayCommand ReloadDocsCommand { get; }
    public RelayCommand ClearChatCommand { get; }
    public AsyncRelayCommand UnloadVramCommand { get; }

    public void ReloadDocs()
    {
        _contextLoader.Reload(_getSettings());
        DocsStatusText = _contextLoader.DocsSummaryText;
        _appendMainLog($"[Copilot] База знаний обновлена: {DocsStatusText}");
    }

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

        var userMsg = new CopilotChatMessage
        {
            Role = "user",
            Context = SelectedContext,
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
            var systemPrompt = _contextLoader.BuildCopilotSystemPrompt(
                SelectedContext,
                _getActiveManifest(),
                settings);

            var reply = await _localAiService.SendCopilotChatAsync(
                Messages.ToList(),
                systemPrompt,
                settings,
                CancellationToken.None);

            var segments = ParseMessageSegments(reply, SelectedContext);
            Messages.Add(new CopilotChatMessage
            {
                Role = "assistant",
                Context = SelectedContext,
                RawText = reply,
                Segments = segments
            });
            LastCopilotError = string.Empty;
        }
        catch (Exception ex)
        {
            var errMsg = $"Ошибка LocalAI в чате копилота: {ex.Message}";
            LastCopilotError = ex.ToString();
            _reportCliError(errMsg);
            _appendMainLog($"[Copilot ERR] {errMsg}");

            Messages.Add(new CopilotChatMessage
            {
                Role = "assistant",
                Context = SelectedContext,
                RawText = errMsg,
                Segments = [new CopilotSegment { Text = errMsg }]
            });
        }
        finally
        {
            IsSending = false;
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
            code.Contains("Scene.getPrimarySelection", StringComparison.OrdinalIgnoreCase))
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

    [GeneratedRegex(@"```([A-Za-z0-9_+-]*)\s*\r?\n([\s\S]*?)```", RegexOptions.Multiline)]
    private static partial Regex CodeFenceRegex();
}
