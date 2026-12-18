using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public enum VramWorkloadKind
{
    Standard,
    Heavy3DStep,
    Ue5SceneStep,
    DazIrayRender,
    BlenderBakeOrRender,
    StableDiffusionGeneration,
    ImageTo3D
}

public sealed record VramUnloadResult(
    bool Ok,
    bool Executed,
    bool VerifiedEmpty,
    string BackendUsed,
    string Message,
    IReadOnlyList<string> UnloadedModels,
    DateTimeOffset TimestampUtc);

public sealed record VramBudgetSnapshot(
    bool Constrained8To12GbProfileEnabled,
    bool IsUnloadedState,
    DateTimeOffset? LastUnloadUtc,
    DateTimeOffset? LastInferenceUtc,
    string LastBackendUsed,
    string LastWorkload);

public sealed partial class LocalAiService : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private static readonly TimeSpan UnloadDeduplicationWindow = TimeSpan.FromSeconds(8);

    private readonly HttpClient _httpClient;
    private readonly IProcessRunner _processRunner;
    private readonly SemaphoreSlim _vramGate = new(1, 1);
    private readonly object _vramStateLock = new();
    private DateTimeOffset? _lastUnloadUtc;
    private DateTimeOffset? _lastInferenceUtc;
    private bool _isVramUnloaded;
    private string _lastUnloadBackend = string.Empty;
    private string _lastWorkloadLabel = "None";

    public event Action<VramUnloadResult>? VramUnloadCompleted;

    public LocalAiService(IProcessRunner processRunner)
        : this(processRunner, httpMessageHandler: null)
    {
    }

    public LocalAiService(IProcessRunner processRunner, HttpMessageHandler? httpMessageHandler)
    {
        _processRunner = processRunner;
        _httpClient = httpMessageHandler is null
            ? new HttpClient { Timeout = Timeout.InfiniteTimeSpan }
            : new HttpClient(httpMessageHandler, disposeHandler: true) { Timeout = Timeout.InfiniteTimeSpan };
    }

    public async Task<(bool Ok, string Message)> TestConnectionAsync(AppSettings settings, CancellationToken ct)
    {
        try
        {
            var baseUrl = NormalizeBaseUrl(settings.LocalAiBaseUrl);
            using var req = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}/models");
            AttachAuthHeader(req, settings.LocalAiApiKey);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(10));

            using var res = await _httpClient.SendAsync(req, cts.Token).ConfigureAwait(false);
            var body = await res.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);

            if (!res.IsSuccessStatusCode)
            {
                return (false, $"HTTP {(int)res.StatusCode}: {body}");
            }

            var modelIds = ExtractModelIds(body);
            var modelsNote = modelIds.Count > 0
                ? $" Модели: {string.Join(", ", modelIds.Take(4))}{(modelIds.Count > 4 ? $" (+{modelIds.Count - 4})" : "")}"
                : string.Empty;
            return (true, $"Подключение успешно ({baseUrl}/models).{modelsNote}");
        }
        catch (Exception ex)
        {
            return (false, $"Ошибка подключения к {settings.LocalAiBaseUrl}: {ex.Message}");
        }
    }

    public async Task<LocalAiResponse> EvaluateAndGenerateScriptAsync(
        JobContext context,
        CancellationToken ct)
    {
        var settings = context.Settings;
        var baseUrl = NormalizeBaseUrl(settings.LocalAiBaseUrl);
        var hasImages = context.Manifest.PreviewRenders.Any(File.Exists);
        var model = hasImages ? settings.VlmModelName : settings.TextModelName;

        var systemPrompt = BuildSystemPrompt();
        var userPromptText = BuildUserContextPrompt(context);

        object userContent;
        if (hasImages)
        {
            var parts = new List<OpenAiContentPart>
            {
                new() { Type = "text", Text = userPromptText }
            };

            foreach (var imgPath in context.Manifest.PreviewRenders.Where(File.Exists).Take(3))
            {
                var bytes = await File.ReadAllBytesAsync(imgPath, ct).ConfigureAwait(false);
                var ext = Path.GetExtension(imgPath).TrimStart('.').ToLowerInvariant();
                var mime = ext is "jpg" or "jpeg" ? "image/jpeg" : "image/png";
                var base64 = Convert.ToBase64String(bytes);
                parts.Add(new OpenAiContentPart
                {
                    Type = "image_url",
                    ImageUrl = new OpenAiImageUrl { Url = $"data:{mime};base64,{base64}" }
                });
            }

            userContent = parts;
        }
        else
        {
            userContent = userPromptText;
        }

        var payload = new OpenAiChatRequest
        {
            Model = model,
            Temperature = 0.1,
            Messages =
            [
                new OpenAiMessage { Role = "system", Content = systemPrompt },
                new OpenAiMessage { Role = "user", Content = userContent }
            ]
        };

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(Math.Max(15, settings.AiTimeoutSeconds)));

        var endpoint = $"{baseUrl}/chat/completions";
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json")
        };
        AttachAuthHeader(request, settings.LocalAiApiKey);

        context.Log($"[LocalAI] Отправка запроса в {endpoint} (модель: {model}, VLM изображений: {(hasImages ? context.Manifest.PreviewRenders.Count(File.Exists) : 0)})");
        MarkModelInferenceActivity();

        using var response = await _httpClient.SendAsync(request, cts.Token).ConfigureAwait(false);
        var rawBody = await response.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"LocalAI вернул ошибку HTTP {(int)response.StatusCode}: {rawBody}");
        }

        var completion = JsonSerializer.Deserialize<OpenAiChatCompletionResponse>(rawBody, JsonOptions);
        var assistantContent = completion?.Choices.FirstOrDefault()?.Message?.Content
            ?? throw new InvalidDataException("LocalAI вернул пустой ответ (choices[0].message.content is null).");

        return ParseStrictAiJson(assistantContent);
    }

    public async Task<string> SendCopilotChatAsync(
        IReadOnlyList<CopilotChatMessage> history,
        string systemPrompt,
        AppSettings settings,
        CancellationToken ct,
        CopilotContext? activeContext = null,
        string? modelOverride = null)
    {
        var baseUrl = NormalizeBaseUrl(settings.LocalAiBaseUrl);
        var hasAnyImage = history.Any(m => m.HasScreenshot);
        var model = !string.IsNullOrWhiteSpace(modelOverride) && !hasAnyImage
            ? modelOverride
            : (hasAnyImage ? settings.VlmModelName : settings.TextModelName);

        var messages = new List<OpenAiMessage>
        {
            new() { Role = "system", Content = systemPrompt }
        };

        foreach (var msg in history.TakeLast(10))
        {
            if (msg.IsUser && msg.HasScreenshot)
            {
                var parts = new List<OpenAiContentPart>
                {
                    new() { Type = "text", Text = msg.RawText },
                    new()
                    {
                        Type = "image_url",
                        ImageUrl = new OpenAiImageUrl { Url = $"data:image/png;base64,{msg.ScreenshotBase64}" }
                    }
                };
                messages.Add(new OpenAiMessage { Role = "user", Content = parts });
            }
            else
            {
                var cleanText = msg.IsUser ? msg.RawText : StripThinkBlocks(msg.RawText);
                if (!msg.IsUser && activeContext.HasValue && msg.Context != activeContext.Value && msg.Context != CopilotContext.General)
                {
                    cleanText = SanitizeForeignEditorCodeBlocks(cleanText, msg.Context);
                }
                messages.Add(new OpenAiMessage { Role = msg.Role, Content = cleanText });
            }
        }

        var payload = new OpenAiChatRequest
        {
            Model = model,
            Temperature = 0.2,
            Messages = messages
        };

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(Math.Max(20, settings.AiTimeoutSeconds)));

        var endpoint = $"{baseUrl}/chat/completions";
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json")
        };
        AttachAuthHeader(request, settings.LocalAiApiKey);
        MarkModelInferenceActivity();

        using var response = await _httpClient.SendAsync(request, cts.Token).ConfigureAwait(false);
        var rawBody = await response.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            var hint = response.StatusCode == System.Net.HttpStatusCode.Unauthorized
                ? " (Проверьте API-ключ: для AgentOrchestrator введите AO_LOCAL_API_KEY в Настройки -> API-ключ)"
                : string.Empty;
            throw new HttpRequestException($"LocalAI вернул ошибку HTTP {(int)response.StatusCode}{hint}: {rawBody}");
        }

        var completion = JsonSerializer.Deserialize<OpenAiChatCompletionResponse>(rawBody, JsonOptions);
        return completion?.Choices.FirstOrDefault()?.Message?.Content
            ?? throw new InvalidDataException("LocalAI вернул пустой ответ в чате копилота.");
    }

    public async Task<string> StreamCopilotChatAsync(
        IReadOnlyList<CopilotChatMessage> history,
        string systemPrompt,
        AppSettings settings,
        Action<string> onAccumulatedText,
        CancellationToken ct,
        CopilotContext? activeContext = null,
        string? modelOverride = null)
    {
        var baseUrl = NormalizeBaseUrl(settings.LocalAiBaseUrl);
        var hasAnyImage = history.Any(m => m.HasScreenshot);
        var model = !string.IsNullOrWhiteSpace(modelOverride) && !hasAnyImage
            ? modelOverride
            : (hasAnyImage ? settings.VlmModelName : settings.TextModelName);

        var messages = BuildCopilotOpenAiMessages(history, systemPrompt, activeContext);
        var payload = new OpenAiChatRequest
        {
            Model = model,
            Temperature = 0.2,
            Stream = true,
            Messages = messages
        };

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(Math.Max(20, settings.AiTimeoutSeconds)));

        var endpoint = $"{baseUrl}/chat/completions";
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json")
        };
        AttachAuthHeader(request, settings.LocalAiApiKey);
        MarkModelInferenceActivity();

        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            var errBody = await response.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);
            var hint = response.StatusCode == System.Net.HttpStatusCode.Unauthorized
                ? " (Проверьте API-ключ: для AgentOrchestrator введите AO_LOCAL_API_KEY в Настройки -> API-ключ)"
                : string.Empty;
            throw new HttpRequestException($"LocalAI вернул ошибку HTTP {(int)response.StatusCode}{hint}: {errBody}");
        }

        var mediaType = response.Content.Headers.ContentType?.MediaType ?? string.Empty;
        if (mediaType.Contains("application/json", StringComparison.OrdinalIgnoreCase))
        {
            var rawBody = await response.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);
            var completion = JsonSerializer.Deserialize<OpenAiChatCompletionResponse>(rawBody, JsonOptions);
            var full = completion?.Choices.FirstOrDefault()?.Message?.Content ?? string.Empty;
            if (!string.IsNullOrEmpty(full))
            {
                onAccumulatedText(full);
            }
            return full;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cts.Token).ConfigureAwait(false);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var accumulated = new StringBuilder();
        var nonSseLines = new StringBuilder();

        while (true)
        {
            cts.Token.ThrowIfCancellationRequested();
            var line = await reader.ReadLineAsync(cts.Token).ConfigureAwait(false);
            if (line is null) break;

            if (!line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    nonSseLines.AppendLine(line);
                }
                continue;
            }

            var dataPayload = line[5..].Trim();
            if (dataPayload == "[DONE]") break;
            if (string.IsNullOrWhiteSpace(dataPayload)) continue;

            try
            {
                var chunk = JsonSerializer.Deserialize<OpenAiChatCompletionResponse>(dataPayload, JsonOptions);
                var choice = chunk?.Choices.FirstOrDefault();
                var deltaText = choice?.Delta?.Content ?? choice?.Message?.Content;
                if (!string.IsNullOrEmpty(deltaText))
                {
                    accumulated.Append(deltaText);
                    onAccumulatedText(accumulated.ToString());
                }
            }
            catch
            {
                // Пропускаем служебные SSE heartbeat/keepalive фрагменты
            }
        }

        if (accumulated.Length == 0 && nonSseLines.Length > 0)
        {
            var fallbackRaw = nonSseLines.ToString();
            var completion = JsonSerializer.Deserialize<OpenAiChatCompletionResponse>(fallbackRaw, JsonOptions);
            var full = completion?.Choices.FirstOrDefault()?.Message?.Content ?? string.Empty;
            if (!string.IsNullOrEmpty(full))
            {
                onAccumulatedText(full);
            }
            return full;
        }

        return accumulated.ToString();
    }

    private static List<OpenAiMessage> BuildCopilotOpenAiMessages(
        IReadOnlyList<CopilotChatMessage> history,
        string systemPrompt,
        CopilotContext? activeContext)
    {
        var messages = new List<OpenAiMessage>
        {
            new() { Role = "system", Content = systemPrompt }
        };

        foreach (var msg in history.TakeLast(10))
        {
            if (msg.IsUser && msg.HasScreenshot)
            {
                var parts = new List<OpenAiContentPart>
                {
                    new() { Type = "text", Text = msg.RawText },
                    new()
                    {
                        Type = "image_url",
                        ImageUrl = new OpenAiImageUrl { Url = $"data:image/png;base64,{msg.ScreenshotBase64}" }
                    }
                };
                messages.Add(new OpenAiMessage { Role = "user", Content = parts });
            }
            else
            {
                var cleanText = msg.IsUser ? msg.RawText : StripThinkBlocks(msg.RawText);
                if (!msg.IsUser && activeContext.HasValue && msg.Context != activeContext.Value && msg.Context != CopilotContext.General)
                {
                    cleanText = SanitizeForeignEditorCodeBlocks(cleanText, msg.Context);
                }
                messages.Add(new OpenAiMessage { Role = msg.Role, Content = cleanText });
            }
        }

        return messages;
    }

    private static string SanitizeForeignEditorCodeBlocks(string text, CopilotContext fromContext)
    {
        return CodeFenceRegex().Replace(text, $"[скрипт для {fromContext} выполнен и скрыт при переходе на другую станцию]");
    }

    public void MarkModelInferenceActivity()
    {
        lock (_vramStateLock)
        {
            _isVramUnloaded = false;
            _lastInferenceUtc = DateTimeOffset.UtcNow;
        }
    }

    public VramBudgetSnapshot GetVramBudgetSnapshot(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        lock (_vramStateLock)
        {
            return new VramBudgetSnapshot(
                IsConstrainedVramProfile(settings),
                _isVramUnloaded,
                _lastUnloadUtc,
                _lastInferenceUtc,
                _lastUnloadBackend,
                _lastWorkloadLabel);
        }
    }

    public static bool IsConstrainedVramProfile(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.UnloadModelBeforeHeavy3DStep;
    }

    public static VramWorkloadKind ClassifyHeavyWorkload(NodeType station, string? actionOrCode = null)
    {
        var token = (actionOrCode ?? string.Empty).Trim().ToLowerInvariant();
        if (station == NodeType.LocalAI)
        {
            return VramWorkloadKind.Standard;
        }

        if (token is "ping" or "inspect_scene" or "search_morphs" or "get_active_morphs"
            or "search_library" or "detect_generation" or "list_checkpoints" or "list_scene_checkpoints")
        {
            return VramWorkloadKind.Standard;
        }

        if (station == NodeType.Unreal)
        {
            if (string.IsNullOrWhiteSpace(token)
                || token.Contains("import_fbx", StringComparison.Ordinal)
                || token.Contains("import_animation", StringComparison.Ordinal)
                || token.Contains("export_fbx", StringComparison.Ordinal)
                || token.Contains("apply_materials_spec", StringComparison.Ordinal)
                || token.Contains("capture_qa_views", StringComparison.Ordinal)
                || token.Contains("validate_ue5_asset", StringComparison.Ordinal)
                || token.Contains("save_checkpoint", StringComparison.Ordinal)
                || token.Contains("restore_checkpoint", StringComparison.Ordinal)
                || token.Contains("exec", StringComparison.Ordinal)
                || token.Contains("unreal.", StringComparison.Ordinal))
            {
                return VramWorkloadKind.Ue5SceneStep;
            }

            return VramWorkloadKind.Standard;
        }

        if (station == NodeType.DAZ)
        {
            if (token.Contains("iray", StringComparison.Ordinal)
                || token.Contains("dzrendermgr", StringComparison.Ordinal)
                || token.Contains("render", StringComparison.Ordinal)
                || token.Contains("export_fbx", StringComparison.Ordinal)
                || token.Contains("preflight_export", StringComparison.Ordinal)
                || token.Contains("apply_materials_spec", StringComparison.Ordinal)
                || token.Contains("capture_qa_views", StringComparison.Ordinal)
                || token.Contains("save_checkpoint", StringComparison.Ordinal)
                || token.Contains("restore_checkpoint", StringComparison.Ordinal))
            {
                return VramWorkloadKind.DazIrayRender;
            }

            return string.IsNullOrWhiteSpace(token) || token == "exec"
                ? VramWorkloadKind.Heavy3DStep
                : VramWorkloadKind.Standard;
        }

        if (station is NodeType.Blender or NodeType.Max3ds or NodeType.Unity or NodeType.ModKit)
        {
            if (token.Contains("export", StringComparison.Ordinal)
                || token.Contains("render", StringComparison.Ordinal)
                || token.Contains("capture_qa_views", StringComparison.Ordinal)
                || token.Contains("bake", StringComparison.Ordinal)
                || token.Contains("generate_lods", StringComparison.Ordinal)
                || token.Contains("generate_collision", StringComparison.Ordinal)
                || token.Contains("apply_materials", StringComparison.Ordinal)
                || token.Contains("pose_to_pose", StringComparison.Ordinal)
                || token.Contains("fit_pose", StringComparison.Ordinal)
                || token.Contains("optimize_mesh", StringComparison.Ordinal)
                || token == "exec")
            {
                return VramWorkloadKind.BlenderBakeOrRender;
            }
        }

        return VramWorkloadKind.Standard;
    }

    public static bool IsHeavyUe5OrDazIrayStep(NodeType station, string? actionOrCode = null)
    {
        var kind = ClassifyHeavyWorkload(station, actionOrCode);
        return kind is VramWorkloadKind.Ue5SceneStep or VramWorkloadKind.DazIrayRender;
    }

    public static bool RequiresPreStepVramUnload(
        AppSettings settings,
        NodeType station,
        string? actionOrCode = null,
        VramWorkloadKind? workloadOverride = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var kind = workloadOverride ?? ClassifyHeavyWorkload(station, actionOrCode);

        return kind switch
        {
            VramWorkloadKind.Standard => false,
            VramWorkloadKind.StableDiffusionGeneration => settings.UnloadAiBeforeSdGeneration,
            _ => settings.UnloadModelBeforeHeavy3DStep
        };
    }

    public async Task UnloadVramModelAsync(AppSettings settings, Action<string> log, CancellationToken ct, bool force = false)
    {
        _ = await UnloadVramWithReportAsync(
            settings,
            VramWorkloadKind.Heavy3DStep,
            log,
            ct,
            force,
            stepDetail: null).ConfigureAwait(false);
    }

    public Task<VramUnloadResult> PrepareVramForHeavyStepAsync(
        AppSettings settings,
        NodeType station,
        string? actionOrCode = null,
        Action<string>? log = null,
        CancellationToken ct = default,
        bool force = false)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var workload = ClassifyHeavyWorkload(station, actionOrCode);
        if (!force && !RequiresPreStepVramUnload(settings, station, actionOrCode, workload))
        {
            var reason = settings.UnloadModelBeforeHeavy3DStep
                ? $"[VRAM] Шаг {station} ({actionOrCode ?? "standard"}) не требует принудительной выгрузки LLM/VLM."
                : "[VRAM] Выгрузка LLM/VLM перед 3D-шагом отключена в настройках.";
            log?.Invoke(reason);
            return Task.FromResult(new VramUnloadResult(
                Ok: true,
                Executed: false,
                VerifiedEmpty: false,
                BackendUsed: "Skipped",
                Message: reason,
                UnloadedModels: [],
                TimestampUtc: DateTimeOffset.UtcNow));
        }

        var detail = string.IsNullOrWhiteSpace(actionOrCode)
            ? station.ToString()
            : $"{station}:{actionOrCode.Trim()}";
        return UnloadVramWithReportAsync(settings, workload, log, ct, force, detail);
    }

    public async Task<VramUnloadResult> UnloadVramWithReportAsync(
        AppSettings settings,
        VramWorkloadKind workload = VramWorkloadKind.Heavy3DStep,
        Action<string>? log = null,
        CancellationToken ct = default,
        bool force = false,
        string? stepDetail = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var sink = log ?? (_ => { });

        var enabledForWorkload = workload == VramWorkloadKind.StableDiffusionGeneration
            ? settings.UnloadAiBeforeSdGeneration
            : settings.UnloadModelBeforeHeavy3DStep;

        if (!force && !enabledForWorkload)
        {
            return new VramUnloadResult(
                Ok: true,
                Executed: false,
                VerifiedEmpty: false,
                BackendUsed: "Disabled",
                Message: "Автовыгрузка VRAM отключена в настройках.",
                UnloadedModels: [],
                TimestampUtc: DateTimeOffset.UtcNow);
        }

        await _vramGate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var now = DateTimeOffset.UtcNow;
            lock (_vramStateLock)
            {
                var inferenceHappenedAfterUnload = _lastInferenceUtc.HasValue
                    && (!_lastUnloadUtc.HasValue || _lastInferenceUtc.Value > _lastUnloadUtc.Value);

                if (!force
                    && _isVramUnloaded
                    && !inferenceHappenedAfterUnload
                    && _lastUnloadUtc.HasValue
                    && (now - _lastUnloadUtc.Value) < UnloadDeduplicationWindow)
                {
                    var cachedMsg = $"[VRAM] Видеопамять уже освобождена ({_lastUnloadBackend}, шаг: {stepDetail ?? workload.ToString()}).";
                    sink(cachedMsg);
                    return new VramUnloadResult(
                        Ok: true,
                        Executed: false,
                        VerifiedEmpty: true,
                        BackendUsed: _lastUnloadBackend,
                        Message: cachedMsg,
                        UnloadedModels: [],
                        TimestampUtc: now);
                }
            }

            if (!string.IsNullOrWhiteSpace(stepDetail))
            {
                sink($"[VRAM] Профиль 8-12 ГБ VRAM: гарантированная выгрузка LLM/VLM перед тяжёлым шагом ({stepDetail})...");
            }

            var result = await ExecuteVramUnloadPipelineAsync(settings, workload, sink, ct).ConfigureAwait(false);

            lock (_vramStateLock)
            {
                _lastUnloadUtc = result.TimestampUtc;
                _lastUnloadBackend = result.BackendUsed;
                _lastWorkloadLabel = string.IsNullOrWhiteSpace(stepDetail) ? workload.ToString() : stepDetail;
                if (result.Ok)
                {
                    _isVramUnloaded = true;
                }
            }

            VramUnloadCompleted?.Invoke(result);
            return result;
        }
        finally
        {
            _vramGate.Release();
        }
    }

    private async Task<VramUnloadResult> ExecuteVramUnloadPipelineAsync(
        AppSettings settings,
        VramWorkloadKind workload,
        Action<string> log,
        CancellationToken ct)
    {
        var unloadedModels = new List<string>();
        var now = DateTimeOffset.UtcNow;

        try
        {
            // 1. Пользовательский endpoint выгрузки (например Agent Orchestrator /v1/unload) с повтором при сбое
            if (!string.IsNullOrWhiteSpace(settings.CustomUnloadEndpointUrl))
            {
                var customUrl = settings.CustomUnloadEndpointUrl.Trim();
                Exception? lastEx = null;
                for (var attempt = 1; attempt <= 2; attempt++)
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        using var customReq = new HttpRequestMessage(HttpMethod.Post, customUrl);
                        AttachAuthHeader(customReq, settings.LocalAiApiKey);
                        using var customCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                        customCts.CancelAfter(TimeSpan.FromSeconds(15));
                        using var customRes = await _httpClient.SendAsync(customReq, customCts.Token).ConfigureAwait(false);
                        var customBody = await customRes.Content.ReadAsStringAsync(customCts.Token).ConfigureAwait(false);

                        if (customRes.IsSuccessStatusCode)
                        {
                            CollectCustomUnloadedModels(customBody, unloadedModels);
                            var msg = $"[VRAM] Запрос выгрузки ({customUrl}): HTTP {(int)customRes.StatusCode}";
                            log(msg);
                            return new VramUnloadResult(true, true, true, "CustomEndpoint", msg, unloadedModels, DateTimeOffset.UtcNow);
                        }

                        var errMsg = $"[VRAM] Endpoint выгрузки {customUrl} вернул HTTP {(int)customRes.StatusCode}";
                        if (attempt == 1)
                        {
                            await Task.Delay(150, ct).ConfigureAwait(false);
                            continue;
                        }

                        log(errMsg);
                        return new VramUnloadResult(false, true, false, "CustomEndpoint", errMsg, unloadedModels, DateTimeOffset.UtcNow);
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        lastEx = ex;
                        if (attempt == 1)
                        {
                            await Task.Delay(150, ct).ConfigureAwait(false);
                        }
                    }
                }

                var failMsg = $"[VRAM] Ошибка выгрузки через {customUrl}: {lastEx?.Message}";
                log(failMsg);
                return new VramUnloadResult(false, true, false, "CustomEndpoint", failMsg, unloadedModels, DateTimeOffset.UtcNow);
            }

            if (Uri.TryCreate(NormalizeBaseUrl(settings.LocalAiBaseUrl), UriKind.Absolute, out var uri))
            {
                if (uri.Host.EndsWith(".openai.com", StringComparison.OrdinalIgnoreCase)
                    || uri.Host.Equals("api.anthropic.com", StringComparison.OrdinalIgnoreCase))
                {
                    const string cloudMsg = "[VRAM] Облачный API не занимает локальную VRAM — выгрузка не требуется.";
                    log(cloudMsg);
                    return new VramUnloadResult(true, false, true, "CloudAPI", cloudMsg, [], DateTimeOffset.UtcNow);
                }

                var rootUrl = $"{uri.Scheme}://{uri.Authority}";

                // 2. Попытка проверки /api/ps и выгрузки для Ollama (POST /api/generate с keep_alive = 0)
                var (ollamaReachable, runningOllamaModels) = await ProbeOllamaRunningModelsAsync(rootUrl, ct).ConfigureAwait(false);
                var ollamaTargets = runningOllamaModels
                    .Concat([settings.TextModelName, settings.VlmModelName])
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var anyOllamaSuccess = false;
                foreach (var modelName in ollamaTargets)
                {
                    try
                    {
                        var ollamaBody = JsonSerializer.Serialize(new { model = modelName, keep_alive = 0 });
                        using var ollamaReq = new HttpRequestMessage(HttpMethod.Post, $"{rootUrl}/api/generate")
                        {
                            Content = new StringContent(ollamaBody, Encoding.UTF8, "application/json")
                        };
                        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                        cts.CancelAfter(TimeSpan.FromSeconds(5));
                        using var ollamaRes = await _httpClient.SendAsync(ollamaReq, cts.Token).ConfigureAwait(false);
                        if (ollamaRes.IsSuccessStatusCode)
                        {
                            anyOllamaSuccess = true;
                            if (!unloadedModels.Contains(modelName, StringComparer.OrdinalIgnoreCase))
                            {
                                unloadedModels.Add(modelName);
                            }
                            log($"[VRAM] Модель {modelName} выгружена через Ollama API (keep_alive=0).");
                        }
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch
                    {
                        // Не Ollama или сервер недоступен — переходим к следующему кандидату / LM Studio CLI
                    }
                }

                if (ollamaReachable || anyOllamaSuccess)
                {
                    await Task.Delay(120, ct).ConfigureAwait(false);
                    var (postReachable, remainingOllama) = await ProbeOllamaRunningModelsAsync(rootUrl, ct).ConfigureAwait(false);
                    if (postReachable && remainingOllama.Count == 0)
                    {
                        var msg = $"[VRAM] Ollama VRAM подтверждено пуста ({unloadedModels.Count} выгружено перед {workload}).";
                        log(msg);
                        return new VramUnloadResult(true, true, true, "Ollama", msg, unloadedModels, DateTimeOffset.UtcNow);
                    }

                    if (anyOllamaSuccess)
                    {
                        var msg = $"[VRAM] Команда keep_alive=0 для Ollama выполнена (осталось активных: {remainingOllama.Count}).";
                        log(msg);
                        return new VramUnloadResult(remainingOllama.Count == 0, true, remainingOllama.Count == 0, "Ollama", msg, unloadedModels, DateTimeOffset.UtcNow);
                    }
                }

                // 2b. Проверяем LM Studio REST API (/api/v0/models), чтобы знать, какие модели реально загружены
                var lmStudioLoaded = await ProbeLmStudioLoadedModelsAsync(rootUrl, settings.LocalAiApiKey, ct).ConfigureAwait(false);
                foreach (var loadedModel in lmStudioLoaded)
                {
                    if (!unloadedModels.Contains(loadedModel, StringComparer.OrdinalIgnoreCase))
                    {
                        unloadedModels.Add(loadedModel);
                    }
                }
            }

            // 3. Best-effort гарантированная выгрузка для LM Studio CLI (`lms unload --all`)
            var cmdExe = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            ProcessExecutionResult? lmsResult = null;
            for (var attempt = 1; attempt <= 2; attempt++)
            {
                ct.ThrowIfCancellationRequested();
                using var lmsCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                lmsCts.CancelAfter(TimeSpan.FromSeconds(10));

                lmsResult = await _processRunner.RunAsync(
                    cmdExe,
                    ["/c", "lms", "unload", "--all"],
                    Environment.CurrentDirectory,
                    null,
                    line => log($"[VRAM/lms] {line}"),
                    null,
                    lmsCts.Token).ConfigureAwait(false);

                if (lmsResult.IsSuccess)
                {
                    break;
                }

                var combinedErr = $"{lmsResult.StandardError} {lmsResult.StandardOutput}";
                if (attempt == 1
                    && !combinedErr.Contains("not recognized", StringComparison.OrdinalIgnoreCase)
                    && !combinedErr.Contains("не является внутренней", StringComparison.OrdinalIgnoreCase))
                {
                    await Task.Delay(200, ct).ConfigureAwait(false);
                    continue;
                }

                break;
            }

            if (lmsResult is not null && lmsResult.IsSuccess)
            {
                const string okMsg = "[VRAM] Модели LM Studio успешно выгружены из видеопамяти (lms unload --all).";
                log(okMsg);
                return new VramUnloadResult(true, true, true, "LmStudioCli", okMsg, unloadedModels, DateTimeOffset.UtcNow);
            }

            const string warnMsg = "[VRAM] Предупреждение: автоматическая выгрузка не подтверждена (lms CLI недоступен или модели уже выгружены).";
            log(warnMsg);
            return new VramUnloadResult(false, true, false, "LmStudioCli", warnMsg, unloadedModels, DateTimeOffset.UtcNow);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            var msg = $"[VRAM] Предупреждение при освобождении видеопамяти: {ex.Message}";
            log(msg);
            return new VramUnloadResult(false, true, false, "Error", msg, unloadedModels, now);
        }
    }

    private async Task<(bool Reachable, List<string> RunningModels)> ProbeOllamaRunningModelsAsync(string rootUrl, CancellationToken ct)
    {
        var running = new List<string>();
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"{rootUrl}/api/ps");
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(2));
            using var res = await _httpClient.SendAsync(req, cts.Token).ConfigureAwait(false);
            if (!res.IsSuccessStatusCode)
            {
                return (false, running);
            }

            var body = await res.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("models", out var modelsProp) || modelsProp.ValueKind != JsonValueKind.Array)
            {
                return (false, running);
            }

            foreach (var item in modelsProp.EnumerateArray())
            {
                string? name = null;
                if (item.TryGetProperty("name", out var nProp) && nProp.ValueKind == JsonValueKind.String)
                {
                    name = nProp.GetString();
                }
                else if (item.TryGetProperty("model", out var mProp) && mProp.ValueKind == JsonValueKind.String)
                {
                    name = mProp.GetString();
                }

                if (!string.IsNullOrWhiteSpace(name))
                {
                    running.Add(name);
                }
            }

            return (true, running);
        }
        catch
        {
            return (false, running);
        }
    }

    private async Task<List<string>> ProbeLmStudioLoadedModelsAsync(string rootUrl, string apiKey, CancellationToken ct)
    {
        var loaded = new List<string>();
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"{rootUrl}/api/v0/models");
            AttachAuthHeader(req, apiKey);
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(2));
            using var res = await _httpClient.SendAsync(req, cts.Token).ConfigureAwait(false);
            if (!res.IsSuccessStatusCode)
            {
                return loaded;
            }

            var body = await res.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var dataProp) && dataProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in dataProp.EnumerateArray())
                {
                    var state = item.TryGetProperty("state", out var stProp) && stProp.ValueKind == JsonValueKind.String
                        ? stProp.GetString()
                        : null;
                    if (!string.Equals(state, "loaded", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var id = item.TryGetProperty("id", out var idProp) && idProp.ValueKind == JsonValueKind.String
                        ? idProp.GetString()
                        : null;
                    if (!string.IsNullOrWhiteSpace(id))
                    {
                        loaded.Add(id);
                    }
                }
            }
        }
        catch
        {
            // LM Studio v0 REST endpoint опционален
        }

        return loaded;
    }

    private static void CollectCustomUnloadedModels(string jsonBody, List<string> target)
    {
        if (string.IsNullOrWhiteSpace(jsonBody))
        {
            return;
        }

        try
        {
            using var doc = JsonDocument.Parse(jsonBody);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            foreach (var key in new[] { "unloaded", "models", "unloadedModels" })
            {
                if (doc.RootElement.TryGetProperty(key, out var arr) && arr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in arr.EnumerateArray())
                    {
                        var val = item.ValueKind == JsonValueKind.String ? item.GetString() : null;
                        if (!string.IsNullOrWhiteSpace(val) && !target.Contains(val, StringComparer.OrdinalIgnoreCase))
                        {
                            target.Add(val);
                        }
                    }
                }
            }
        }
        catch
        {
            // Игнорируем не-JSON тело ответа
        }
    }

    public static string StripThinkBlocks(string rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText))
        {
            return string.Empty;
        }

        var withoutClosed = ThinkBlockRegex().Replace(rawText, string.Empty).Trim();
        var unclosedStart = withoutClosed.IndexOf("<think>", StringComparison.OrdinalIgnoreCase);
        if (unclosedStart >= 0)
        {
            withoutClosed = withoutClosed[..unclosedStart].Trim();
        }

        return string.IsNullOrWhiteSpace(withoutClosed) ? rawText.Trim() : withoutClosed;
    }

    public static LocalAiResponse ParseStrictAiJson(string rawAssistantText)
    {
        var cleaned = StripThinkBlocks(rawAssistantText);
        if (cleaned.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewLine = cleaned.IndexOf('\n');
            if (firstNewLine >= 0)
            {
                cleaned = cleaned[(firstNewLine + 1)..];
            }
            var lastFence = cleaned.LastIndexOf("```", StringComparison.Ordinal);
            if (lastFence >= 0)
            {
                cleaned = cleaned[..lastFence];
            }
            cleaned = cleaned.Trim();
        }

        // Вырезаем JSON-объект, если модель добавила поясняющий текст вокруг
        var startBrace = cleaned.IndexOf('{');
        var endBrace = cleaned.LastIndexOf('}');
        if (startBrace >= 0 && endBrace > startBrace)
        {
            cleaned = cleaned[startBrace..(endBrace + 1)];
        }

        var parsed = JsonSerializer.Deserialize<LocalAiResponse>(cleaned, JsonOptions)
            ?? throw new InvalidDataException("Не удалось разобрать JSON-ответ от LocalAI.");

        if (string.IsNullOrWhiteSpace(parsed.Action))
        {
            parsed.Action = "approve";
        }

        // Убираем случайные markdown-обертки внутри scriptCode
        if (!string.IsNullOrWhiteSpace(parsed.ScriptCode) && parsed.ScriptCode.TrimStart().StartsWith("```", StringComparison.Ordinal))
        {
            var lines = parsed.ScriptCode.Replace("\r\n", "\n").Split('\n').ToList();
            if (lines.Count > 0 && lines[0].TrimStart().StartsWith("```", StringComparison.Ordinal)) lines.RemoveAt(0);
            if (lines.Count > 0 && lines[^1].Trim().StartsWith("```", StringComparison.Ordinal)) lines.RemoveAt(lines.Count - 1);
            parsed.ScriptCode = string.Join(Environment.NewLine, lines).Trim();
        }

        return parsed;
    }

    private static string BuildSystemPrompt()
    {
        return """
               You are an expert Technical 3D Artist & Rigging Engineer for DAZ Studio (Genesis 1/2/3/8/9, Y-Up), Blender 4.x/5.x (bpy, Z-Up), 3ds Max 2024 (pymxs, Z-Up), and inZOI ModKit (Unreal Engine 5, Z-Up, root at 0,0,0, max 4 bone influences per vertex).
               Analyze the provided manifest.json, skeleton/material context, user prompt, and optional viewport preview renders.
               Respond ONLY with a single valid JSON object matching this exact schema (no markdown fences):
               {
                 "action": "approve | run_blender_script | run_max_script | pause_for_manual_edit",
                 "targetTool": "Blender | 3dsMax",
                 "scriptCode": "pure python code for bpy or pymxs without markdown wrappers; empty string if action is approve or pause_for_manual_edit",
                 "boneMappingSuggestions": { "sourceBone": "targetBone" },
                 "comment": "short explanation in Russian for the WPF log"
               }
               """;
    }

    private static string BuildUserContextPrompt(JobContext context)
    {
        var manifestJson = JsonSerializer.Serialize(context.Manifest, JsonOptions);
        return $"""
                Пользовательская директива: {context.Manifest.AiDirectives.UserPrompt}

                Текущий manifest.json:
                {manifestJson}
                """;
    }

    private static List<string> ExtractModelIds(string jsonBody)
    {
        var ids = new List<string>();
        try
        {
            using var doc = JsonDocument.Parse(jsonBody);
            if (doc.RootElement.TryGetProperty("data", out var dataProp) && dataProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in dataProp.EnumerateArray())
                {
                    if (item.TryGetProperty("id", out var idProp) && idProp.ValueKind == JsonValueKind.String)
                    {
                        var val = idProp.GetString();
                        if (!string.IsNullOrWhiteSpace(val))
                        {
                            ids.Add(val);
                        }
                    }
                }
            }
        }
        catch
        {
            // Игнорируем нестандартный ответ /models
        }
        return ids;
    }

    private static string NormalizeBaseUrl(string raw) => raw.Trim().TrimEnd('/');

    private static void AttachAuthHeader(HttpRequestMessage request, string apiKey)
    {
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }
    }

    public void Dispose()
    {
        _httpClient.Dispose();
        _vramGate.Dispose();
    }

    [GeneratedRegex(@"<think>[\s\S]*?</think>", RegexOptions.IgnoreCase)]
    private static partial Regex ThinkBlockRegex();

    [GeneratedRegex(@"```[\s\S]*?```", RegexOptions.Compiled)]
    private static partial Regex CodeFenceRegex();
}
