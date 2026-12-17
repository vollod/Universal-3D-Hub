using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public sealed partial class LocalAiService : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly HttpClient _httpClient;
    private readonly IProcessRunner _processRunner;

    public LocalAiService(IProcessRunner processRunner)
    {
        _processRunner = processRunner;
        _httpClient = new HttpClient
        {
            Timeout = Timeout.InfiniteTimeSpan
        };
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

    public async Task UnloadVramModelAsync(AppSettings settings, Action<string> log, CancellationToken ct, bool force = false)
    {
        if (!force && !settings.UnloadModelBeforeHeavy3DStep)
        {
            return;
        }

        try
        {
            // 1. Пользовательский endpoint выгрузки, если задан (например Agent Orchestrator /v1/unload)
            if (!string.IsNullOrWhiteSpace(settings.CustomUnloadEndpointUrl))
            {
                using var customReq = new HttpRequestMessage(HttpMethod.Post, settings.CustomUnloadEndpointUrl.Trim());
                AttachAuthHeader(customReq, settings.LocalAiApiKey);
                using var customCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                customCts.CancelAfter(TimeSpan.FromSeconds(15));
                using var customRes = await _httpClient.SendAsync(customReq, customCts.Token).ConfigureAwait(false);
                log($"[VRAM] Запрос выгрузки ({settings.CustomUnloadEndpointUrl}): HTTP {(int)customRes.StatusCode}");
                return;
            }

            var uri = new Uri(NormalizeBaseUrl(settings.LocalAiBaseUrl));
            var rootUrl = $"{uri.Scheme}://{uri.Authority}";

            // 2. Попытка выгрузки для Ollama (POST /api/generate с keep_alive = 0)
            foreach (var modelName in new[] { settings.TextModelName, settings.VlmModelName }.Distinct())
            {
                if (string.IsNullOrWhiteSpace(modelName)) continue;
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
                        log($"[VRAM] Модель {modelName} выгружена через Ollama API (keep_alive=0).");
                    }
                }
                catch
                {
                    // Не Ollama или модель не загружена — переходим к LM Studio CLI fallback
                }
            }

            // 3. Best-effort выгрузка для LM Studio CLI (`lms unload --all`)
            var cmdExe = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            using var lmsCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            lmsCts.CancelAfter(TimeSpan.FromSeconds(10));

            var lmsResult = await _processRunner.RunAsync(
                cmdExe,
                ["/c", "lms", "unload", "--all"],
                Environment.CurrentDirectory,
                null,
                line => log($"[VRAM/lms] {line}"),
                null,
                lmsCts.Token).ConfigureAwait(false);

            if (lmsResult.IsSuccess)
            {
                log("[VRAM] Модели LM Studio успешно выгружены из видеопамяти (lms unload --all).");
            }
            else
            {
                log("[VRAM] Предупреждение: автоматическая выгрузка не подтверждена (lms CLI недоступен или модели уже выгружены).");
            }
        }
        catch (Exception ex)
        {
            log($"[VRAM] Предупреждение при освобождении видеопамяти: {ex.Message}");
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
    }

    [GeneratedRegex(@"<think>[\s\S]*?</think>", RegexOptions.IgnoreCase)]
    private static partial Regex ThinkBlockRegex();

    [GeneratedRegex(@"```[\s\S]*?```", RegexOptions.Compiled)]
    private static partial Regex CodeFenceRegex();
}
