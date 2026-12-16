# Пакет задачи T-004

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "task": "T-004",
  "turn": "agent",
  "base": "9064fe7",
  "round": 1,
  "bounces": 0,
  "updated": "2026-12-16T03:40:00-08:00",
  "comment": "T-002 verified on Windows (48/48 PASS). T-003 (validate_scene_qa in Blender/DAZ + SceneQaReport + tests) implemented (awaiting Windows verify.ps1). Next task: T-004 (structured JSON recipes for deterministic Copilot operations)."
}
```


## Задача

# T-004 — Детерминированные JSON-рецепты пайплайна

- **Статус:** готова к работе (`turn = agent`)
- **База:** `9064fe7` + локальные патчи `T-001`, `T-011`, `T-005`, `T-010`, `T-002`, `T-003`
- **Тип:** фича / детерминированность LLM-шагов
- **Оценка:** 4–6 дней

## Симптом или цель

Сейчас локальная модель часто генерирует длинный произвольный `bpy`/`daz` код с риском синтаксических ошибок или неполного отката.
Нужно ввести типовые JSON-рецепты (`pose_to_pose`, `fit_clothing`, `morph_by_condition`, `material_swap`, `convert_model`): единая схема шага с параметрами и валидацией, которая компилируется в детерминированные вызовы существующих structured actions Blender/DAZ вместо свободного кода, с проверкой через `validate_scene_qa` и при необходимости `render_qa_check`.

## Ограничения

- Не трогать замороженные мосты `max_*`, `ue5_*`, `Unity*`, `ModKitAdapter`.
- Полная обратная совместимость с существующими `blender_action` / `set_morphs` / `load_and_fit` / `pose_and_keyframe`.

## Критерии приёмки

1. `pwsh tools/verify.ps1` полностью зелёный (`STATUS: PASS`).
2. Парсер и валидатор JSON-рецептов покрыты юнит-тестами в `Universal3DHub.Tests/`.
3. Рецепты транслируются в детерминированные вызовы Live Bridge для Blender и DAZ.



## Исходники


### `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs` (строки 200-460 из 806)

```csharp
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutSeconds = 60)
    {
        return SendDazBridgePayloadAsync(actionPayload, settings, timeoutSeconds, ct);
    }

    public Task<LiveExecutionResult> InspectBlenderSceneAsync(AppSettings settings, CancellationToken ct, int maxObjects = 60)
    {
        return SendTcpCommandAsync(settings.BlenderLivePort, new { cmd = "inspect_scene", maxObjects }, ct, timeoutMs: 20000);
    }

    public Task<LiveExecutionResult> ExecuteBlenderStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000)
    {
        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return SendTcpCommandAsync(settings.BlenderLivePort, payload, ct, timeoutMs);
    }

    public static readonly string[] DefaultQaViews = ["front", "side_r", "back", "top_3q"];

    public static IReadOnlyList<QaCapturedView> BuildExpectedQaViewPaths(
        string outputDir,
        string prefix = "qa",
        IReadOnlyList<string>? views = null)
    {
        var cleanDir = outputDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var cleanPrefix = string.IsNullOrWhiteSpace(prefix) ? "qa" : prefix.Trim();
        var viewList = (views is { Count: > 0 } ? views : DefaultQaViews);

        return viewList
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v =>
            {
                var key = v.Trim().ToLowerInvariant();
                var path = Path.Combine(cleanDir, $"{cleanPrefix}_{key}.png").Replace('\\', '/');
                return new QaCapturedView(key, path);
            })
            .ToArray();
    }

    public static IReadOnlyList<QaCapturedView> ParseQaCaptureViews(string? dataJson)
    {
        if (string.IsNullOrWhiteSpace(dataJson))
        {
            return [];
        }

        try
        {
            using var doc = JsonDocument.Parse(dataJson);
            var root = doc.RootElement;
            var results = new List<QaCapturedView>();

            if (root.TryGetProperty("views", out var viewsProp) && viewsProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in viewsProp.EnumerateArray())
                {
                    var view = item.TryGetProperty("view", out var vProp) ? vProp.GetString() ?? string.Empty : string.Empty;
                    var path = item.TryGetProperty("path", out var pProp) ? pProp.GetString() ?? string.Empty : string.Empty;
                    if (!string.IsNullOrWhiteSpace(path))
                    {
                        results.Add(new QaCapturedView(string.IsNullOrWhiteSpace(view) ? "view" : view, path));
                    }
                }
            }

            if (results.Count == 0 && root.TryGetProperty("imagePaths", out var imgsProp) && imgsProp.ValueKind == JsonValueKind.Array)
            {
                var idx = 0;
                foreach (var item in imgsProp.EnumerateArray())
                {
                    var path = item.GetString() ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(path))
                    {
                        var label = idx < DefaultQaViews.Length ? DefaultQaViews[idx] : $"view_{idx + 1}";
                        results.Add(new QaCapturedView(label, path));
                    }
                    idx++;
                }
            }

            return results;
        }
        catch
        {
            return [];
        }
    }

    public Task<LiveExecutionResult> CaptureBlenderQaViewsAsync(
        AppSettings settings,
        string outputDir,
        string? target = null,
        IReadOnlyList<string>? views = null,
        string prefix = "qa",
        CancellationToken ct = default)
    {
        var payload = new Dictionary<string, object?>
        {
            ["action"] = "render_qa_views",
            ["outputDir"] = outputDir,
            ["prefix"] = prefix,
            ["views"] = views is { Count: > 0 } ? views : DefaultQaViews,
            ["resolution"] = new[] { 512, 512 }
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 45000);
    }

    public Task<LiveExecutionResult> CaptureDazQaViewsAsync(
        AppSettings settings,
        string outputDir,
        string? target = null,
        IReadOnlyList<string>? views = null,
        string prefix = "qa",
        CancellationToken ct = default)
    {
        var payload = new Dictionary<string, object?>
        {
            ["action"] = "capture_qa_views",
            ["outputDir"] = outputDir,
            ["prefix"] = prefix,
            ["views"] = views is { Count: > 0 } ? views : DefaultQaViews
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }
        return ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 45);
    }

    public Task<LiveExecutionResult> ValidateBlenderSceneQaAsync(
        AppSettings settings,
        string? target = null,
        double floorZ = 0.0,
        CancellationToken ct = default)
    {
        var payload = new Dictionary<string, object?>
        {
            ["action"] = "validate_scene_qa",
            ["floorZ"] = floorZ
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 45000);
    }

    public Task<LiveExecutionResult> ValidateDazSceneQaAsync(
        AppSettings settings,
        string? target = null,
        double floorZ = 0.0,
        CancellationToken ct = default)
    {
        var payload = new Dictionary<string, object?>
        {
            ["action"] = "validate_scene_qa",
            ["floorZ"] = floorZ
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }
        return ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 30);
    }

    public static SceneQaReport? ParseSceneQaReport(string? dataJson)
    {
        if (string.IsNullOrWhiteSpace(dataJson))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(dataJson);
            var root = doc.RootElement;

            var passed = root.TryGetProperty("passed", out var pProp) && pProp.ValueKind == JsonValueKind.True;
            var issueCount = root.TryGetProperty("issueCount", out var icProp) && icProp.TryGetInt32(out var ic) ? ic : 0;
            var unmappedBones = root.TryGetProperty("unmappedBones", out var ubProp) && ubProp.TryGetInt32(out var ub) ? ub : 0;
            var nanMatrices = root.TryGetProperty("nanMatricesCount", out var nmProp) && nmProp.TryGetInt32(out var nm) ? nm : 0;
            var emptyMats = root.TryGetProperty("emptyMaterialSlotsCount", out var emProp) && emProp.TryGetInt32(out var em) ? em : 0;
            var clippingPairs = root.TryGetProperty("clippingPairCount", out var cpProp) && cpProp.TryGetInt32(out var cp) ? cp : 0;
            double? minZ = root.TryGetProperty("minZ", out var mzProp) && mzProp.ValueKind == JsonValueKind.Number ? mzProp.GetDouble() : null;
            double? floorDelta = root.TryGetProperty("floorDelta", out var fdProp) && fdProp.ValueKind == JsonValueKind.Number ? fdProp.GetDouble() : null;

            var issues = new List<SceneQaIssue>();
            if (root.TryGetProperty("issues", out var issuesProp) && issuesProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in issuesProp.EnumerateArray())
                {
                    var code = item.TryGetProperty("code", out var cProp) ? cProp.GetString() ?? string.Empty : string.Empty;
                    var severity = item.TryGetProperty("severity", out var sProp) ? sProp.GetString() ?? "warning" : "warning";
                    var objName = item.TryGetProperty("object", out var oProp) ? oProp.GetString() ?? string.Empty : string.Empty;
                    var zone = item.TryGetProperty("zone", out var zProp) ? zProp.GetString() ?? string.Empty : string.Empty;
                    var detail = item.TryGetProperty("detail", out var dProp) ? dProp.GetString() ?? string.Empty : string.Empty;
                    issues.Add(new SceneQaIssue(code, severity, objName, zone, detail));
                }
            }

            if (issueCount == 0 && issues.Count > 0)
            {
                issueCount = issues.Count;
            }

            return new SceneQaReport(
                passed && issueCount == 0,
                issueCount,
                unmappedBones,
                nanMatrices,
                emptyMats,
                clippingPairs,
                minZ,
                floorDelta,
                issues);
        }
        catch
        {
            return null;
        }
    }

    public static string FormatSceneQaSummary(SceneQaReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Статус QA: {(report.Passed ? "PASS" : "FAIL")} | Замечаний: {report.IssueCount}");
        sb.AppendLine($"Метрики: unmappedBones={report.UnmappedBones}, nanMatrices={report.NanMatricesCount}, emptyMaterials={report.EmptyMaterialSlotsCount}, clippingPairs={report.ClippingPairCount}");
        if (report.FloorDelta.HasValue)
        {
            sb.AppendLine($"Контакт с полом (minZ={report.MinZ?.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) ?? "-"}): delta={report.FloorDelta.Value.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)} м");
        }
        foreach (var issue in report.Issues.Take(15))
        {
            sb.AppendLine($"- [{issue.Severity.ToUpperInvariant()}] ({issue.Code} / {issue.Zone}) {issue.ObjectName}: {issue.Detail}");
        }
        return sb.ToString().TrimEnd();
    }

    public Task<LiveExecutionResult> InspectMaxSceneAsync(AppSettings settings, CancellationToken ct, int maxObjects = 60)
    {
        return SendTcpCommandAsync(settings.MaxLivePort, new { cmd = "inspect_scene", maxObjects }, ct, timeoutMs: 20000);
    }

    public Task<LiveExecutionResult> ExecuteMaxStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000)
```

### `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs` (строки 1195-1435 из 2116)

```csharp
            var toRaw = doc.RootElement.TryGetProperty("to", out var toProp) ? toProp.GetString() ?? string.Empty : string.Empty;
            var reason = doc.RootElement.TryGetProperty("reason", out var rProp) ? rProp.GetString() ?? "Запрос агента" : "Запрос агента";
            if (!TryParseTargetContext(toRaw, out var targetContext))
            {
                return ($"[ОШИБКА request_hub_handoff]: Неизвестная целевая станция '{toRaw}'. Доступны: DAZ, Blender, Max3ds, ModKit, Unreal, Unity.", false);
            }

            var report = await ExecuteHubTransitionInternalAsync(station, targetContext, reason, CancellationToken.None);
            AddSystemNote(report, targetContext);
            return (report, true);
        }

        if (toolLower == "render_qa_check")
        {
            if (station is not CopilotContext.Blender and not CopilotContext.DAZ)
            {
                return ($"[ОШИБКА render_qa_check]: Инструмент 4-ракурсного авто-рендера поддерживается для Blender и DAZ Studio (текущая станция: {station}).", false);
            }

            string? target = null;
            string? focus = null;
            IReadOnlyList<string>? views = null;
            try
            {
                using var doc = JsonDocument.Parse(req.RawJson);
                var root = doc.RootElement;
                if (root.TryGetProperty("target", out var tProp)) target = tProp.GetString();
                if (root.TryGetProperty("focus", out var fProp)) focus = fProp.GetString();
                if (root.TryGetProperty("views", out var vProp) && vProp.ValueKind == JsonValueKind.Array)
                {
                    views = vProp.EnumerateArray()
                        .Select(e => e.GetString())
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .Cast<string>()
                        .ToArray();
                }
            }
            catch
            {
                // Необязательные параметры QA-проверки
            }

            var qaDir = ResolveQaViewsOutputDir(settings, _getActiveManifest());
            Directory.CreateDirectory(qaDir);
            _appendMainLog($"[{stationLabel} Agent {step}/{maxSteps}] Авто-рендер QA ракурсов в {qaDir}...");

            var res = station == CopilotContext.Blender
                ? await _liveBridge.CaptureBlenderQaViewsAsync(settings, qaDir, target, views, ct: CancellationToken.None)
                : await _liveBridge.CaptureDazQaViewsAsync(settings, qaDir, target, views, ct: CancellationToken.None);

            if (!res.Ok)
            {
                LastCopilotError = $"[{stationLabel} Agent/render_qa_check] {res.Error}";
                _reportCliError(LastCopilotError);
                AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] Ошибка QA-рендера: {res.Error}", station);
                return ($"[ОШИБКА render_qa_check]: {res.Error}", false);
            }

            var capturedViews = LiveBridgeService.ParseQaCaptureViews(res.DataJson);
            if (capturedViews.Count == 0)
            {
                capturedViews = LiveBridgeService.BuildExpectedQaViewPaths(qaDir, views: views)
                    .Where(v => File.Exists(v.Path))
                    .ToArray();
            }

            var hasVlm = !string.IsNullOrWhiteSpace(settings.VlmModelName);
            WindowCaptureResult? collage = null;
            if (hasVlm && capturedViews.Count > 0)
            {
                try
                {
                    var collagePath = Path.Combine(qaDir, "qa_collage.png");
                    collage = _windowCapture.ComposeQaCollageFromFiles(capturedViews, collagePath);
                }
                catch (Exception ex)
                {
                    _appendMainLog($"[{stationLabel} QA WARN] Не удалось склеить коллаж: {ex.Message}");
                }
            }

            _pendingAgentQaCapture = collage;
            var attachedText = collage is not null ? " + коллаж прикреплён для VLM" : string.Empty;
            AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] {res.Output}{attachedText}", station);
            var prompt = BuildQaVlmObservationPrompt(station, target, focus, capturedViews, collage is not null);
            return (prompt, false);
        }

        if (toolLower == "validate_scene_qa")
        {
            if (station is not CopilotContext.Blender and not CopilotContext.DAZ)
            {
                return ($"[ОШИБКА validate_scene_qa]: Геометрическая QA-валидация поддерживается для Blender и DAZ Studio (текущая станция: {station}).", false);
            }

            string? target = null;
            var floorZ = 0.0;
            try
            {
                using var doc = JsonDocument.Parse(req.RawJson);
                var root = doc.RootElement;
                if (root.TryGetProperty("target", out var tProp)) target = tProp.GetString();
                if (root.TryGetProperty("floorZ", out var fProp) && fProp.TryGetDouble(out var parsedFloor)) floorZ = parsedFloor;
            }
            catch
            {
                // Необязательные параметры validate_scene_qa
            }

            _appendMainLog($"[{stationLabel} Agent {step}/{maxSteps}] Запуск геометрических QA-валидаторов...");
            var res = station == CopilotContext.Blender
                ? await _liveBridge.ValidateBlenderSceneQaAsync(settings, target, floorZ, CancellationToken.None)
                : await _liveBridge.ValidateDazSceneQaAsync(settings, target, floorZ, CancellationToken.None);

            if (!res.Ok)
            {
                LastCopilotError = $"[{stationLabel} Agent/validate_scene_qa] {res.Error}";
                _reportCliError(LastCopilotError);
                AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] Ошибка QA-валидации: {res.Error}", station);
                return ($"[ОШИБКА validate_scene_qa]: {res.Error}", false);
            }

            var report = LiveBridgeService.ParseSceneQaReport(res.DataJson);
            var formatted = report is not null
                ? LiveBridgeService.FormatSceneQaSummary(report)
                : res.Output;

            AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] {res.Output}", station);
            return ($"[РЕЗУЛЬТАТ validate_scene_qa ({stationLabel})]:\n{TruncateForContext(formatted, 5500)}", false);
        }

        // --- DAZ Tools ---
        if (toolLower == "search_morphs")
        {
            var target = string.Empty;
            try
            {
                using var doc = JsonDocument.Parse(req.RawJson);
                if (doc.RootElement.TryGetProperty("target", out var tProp))
                {
                    target = tProp.GetString() ?? string.Empty;
                }
            }
            catch
            {
                // Необязательный параметр target
            }

            _appendMainLog($"[DAZ Agent {step}/{maxSteps}] Быстрый поиск морфов в памяти сцены: '{req.Query}'...");
            var res = await _liveBridge.SearchDazMorphsAsync(req.Query, target, settings, CancellationToken.None);
            if (res.Ok)
            {
                AddSystemNote($"[DAZ Agent {step}/{maxSteps}] Поиск морфов '{req.Query}': {res.Output}", CopilotContext.DAZ);
                return ($"[РЕЗУЛЬТАТ search_morphs('{req.Query}')]:\n{TruncateForContext(res.DataJson ?? res.Output, 6500)}", false);
            }

            AddSystemNote($"[DAZ Agent {step}/{maxSteps}] Ошибка search_morphs '{req.Query}': {res.Error}", CopilotContext.DAZ);
            return ($"[ОШИБКА search_morphs]: {res.Error}", false);
        }

        if (toolLower == "search_library")
        {
            string? category = null;
            string? generation = null;
            string? gender = null;
            var limit = 25;
            var forceRefresh = false;

            try
            {
                using var doc = JsonDocument.Parse(req.RawJson);
                var root = doc.RootElement;
                if (root.TryGetProperty("category", out var cProp)) category = cProp.GetString();
                if (root.TryGetProperty("generation", out var gProp)) generation = gProp.GetString();
                if (root.TryGetProperty("gender", out var genProp)) gender = genProp.GetString();
                if (root.TryGetProperty("limit", out var lProp) && lProp.TryGetInt32(out var parsedLimit) && parsedLimit > 0)
                {
                    limit = parsedLimit;
                }
                if (root.TryGetProperty("refresh", out var rProp) && rProp.ValueKind is JsonValueKind.True or JsonValueKind.False)
                {
                    forceRefresh = rProp.GetBoolean();
                }
            }
            catch
            {
                // Необязательные параметры фильтрации
            }

            _appendMainLog($"[DAZ Agent {step}/{maxSteps}] Поиск в библиотеке DAZ: '{req.Query}'...");
            var res = await _liveBridge.SearchDazLibraryAsync(
                req.Query,
                settings,
                CancellationToken.None,
                limit,
                category,
                generation,
                gender,
                forceRefresh);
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
                RecordCreativeToolSuccess(station, toolLower, res.Output);
                AddSystemNote($"[DAZ Agent {step}/{maxSteps}] {toolLower}: {res.Output}", CopilotContext.DAZ);
                YieldFocusIfEnabled();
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
            var actName = payload.GetValueOrDefault("action")?.ToString() ?? "blender_action";
            _appendMainLog($"[Blender Agent {step}/{maxSteps}] Выполнение action={actName}...");
            var res = await _liveBridge.ExecuteBlenderStructuredActionAsync(payload, settings, CancellationToken.None);
            if (res.Ok)
```

### `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs` (строки 175-225 из 403)

```csharp
    {
        sb.AppendLine();
        switch (context)
        {
            case CopilotContext.DAZ:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА DAZ STUDIO (ВЫЗОВ ИНСТРУМЕНТОВ С UNDO) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены (активные морфы, материалы, кости, плагины, ключи): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Мгновенный поиск морфов/модификаторов НА ЗАГРУЖЕННОЙ ФИГУРЕ (используй ПЕРВЫМ при поиске морфа!): ```agent_tool\n{\"tool\":\"search_morphs\",\"query\":\"ear\"}\n```");
                sb.AppendLine("3) Поиск .duf/.dsa в личных библиотеках DAZ по словам (с опциональными фильтрами `category`, `generation`, `gender`): ```agent_tool\n{\"tool\":\"search_library\",\"query\":\"elf ear\",\"category\":\"morph\",\"generation\":\"G8\"}\n```");
                sb.AppendLine("4) Изменить морфы/масштаб/кости: ```agent_tool\n{\"tool\":\"set_morphs\",\"target\":\"Genesis8Female\",\"morphs\":[{\"name\":\"Scale\",\"value\":0.75}]}\n```");
                sb.AppendLine("5) Загрузить .duf и привязать (Fit To): ```agent_tool\n{\"tool\":\"load_and_fit\",\"path\":\"...\",\"target\":\"Genesis8Female\",\"fitTo\":true}\n```");
                sb.AppendLine("6) Поза и ключевые кадры (30 fps): ```agent_tool\n{\"tool\":\"pose_and_keyframe\",\"target\":\"Genesis8Female\",\"keyframes\":[{\"frame\":0,\"bone\":\"lForearmBend\",\"YRotate\":-45}]}\n```");
                sb.AppendLine("7) Импорт .fbx / .bvh (Mixamo) / .obj: ```agent_tool\n{\"tool\":\"import_3d_file\",\"path\":\"D:/anim.bvh\"}\n```");
                sb.AppendLine("8) Визуальная QA-проверка 4 ракурсов (OpenGL Viewport + VLM): ```agent_tool\n{\"tool\":\"render_qa_check\",\"focus\":\"проверь посадку и позу\"}\n```");
                sb.AppendLine("9) Геометрическая QA-валидация (полы, NaN, материалы, кости): ```agent_tool\n{\"tool\":\"validate_scene_qa\"}\n```");
                sb.AppendLine("10) Произвольный ES5-код (материалы, свет Iray, звук WAV, плагины): ```agent_tool\n{\"tool\":\"exec_daz\",\"code\":\"...\"}\n```");
                sb.AppendLine("11) Передать эстафету (Blender / Max3ds / ModKit / Unreal / Unity): ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                sb.AppendLine("Правила: для поиска морфов/модификаторов на фигуре используй search_morphs (мгновенно), а search_library — только для поиска .duf/.dsa файлов! Для простого поворота фигуры используй pose_and_keyframe или set_morphs за 1 шаг.");
                break;

            case CopilotContext.Blender:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА BLENDER 4.2–5.2 (ВЫЗОВ ИНСТРУМЕНТОВ С UNDO) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены (меши, Shape Keys, аддоны, материалы, экшены, весовые группы): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Творческие и риг-действия Blender (с Undo):");
                sb.AppendLine("   - Изменить/анимировать Shape Keys: ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"set_shape_keys\",\"target\":\"Mesh\",\"shapes\":{\"Smile\":1.0},\"frame\":15}\n```");
                sb.AppendLine("   - Поза и ключ кости: ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"pose_bone_keyframe\",\"keyframes\":[{\"bone\":\"lowerarm_l\",\"frame\":10,\"rotationDeg\":[35,0,0]}]}\n```");
                sb.AppendLine("   - Настроить материал Principled BSDF: ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"assign_pbr_material\",\"material\":\"MI_Eye\",\"emissionColor\":[0.9,0.05,0.02],\"emissionStrength\":2.5}\n```");
                sb.AppendLine("   - Лимит весов + нормализация: ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"limit_weights_and_normalize\",\"limit\":4}\n```");
                sb.AppendLine("   - Очистка суффиксов .001+ / UV1: action=`cleanup_bone_suffixes` или `ensure_uv1_lightmap`");
                sb.AppendLine("   - Экспорт FBX: action=`export_modkit_fbx`, `export_ue5_fbx` или `export_unity_fbx` с `path`");
                sb.AppendLine("3) Быстрый авто-рендер 4 ракурсов + VLM-проверка (Workbench): ```agent_tool\n{\"tool\":\"render_qa_check\",\"focus\":\"проверь геометрию, одежду и позу\"}\n```");
                sb.AppendLine("4) Геометрический QA-аудит (`unmappedBones`, NaN матриц, материалы, `BVHTree` клиппинг, стопы на полу): ```agent_tool\n{\"tool\":\"validate_scene_qa\"}\n```");
                sb.AppendLine("5) Произвольный bpy-скрипт (аддоны, анимация, модификаторы, HDRI, VSE звук): ```agent_tool\n{\"tool\":\"exec_blender\",\"code\":\"import bpy\\n...\"}\n```");
                sb.AppendLine("6) Запросить передачу эстафеты в Unreal / Unity / ModKit / DAZ / Max3ds: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Unreal\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.Max3ds:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА 3DS MAX (ВЫЗОВ ИНСТРУМЕНТОВ С UNDO) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены 3ds Max (объекты, Skin, Morpher, плагины, материалы, таймлайн): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Готовые действия 3ds Max (с Undo):");
                sb.AppendLine("   - Лимит Skin до 4 костей: ```agent_tool\n{\"tool\":\"max_action\",\"action\":\"set_skin_bone_limit\",\"limit\":4}\n```");
                sb.AppendLine("   - Изменить Morpher каналы: ```agent_tool\n{\"tool\":\"max_action\",\"action\":\"set_morpher_channels\",\"channels\":{\"Smile\":85}}\n```");
                sb.AppendLine("   - ResetXForm + Pivot(0,0,0) / Export FBX: action=`reset_xform_and_pivot` или `export_fbx`");
                sb.AppendLine("3) Произвольный pymxs-скрипт: ```agent_tool\n{\"tool\":\"exec_max\",\"code\":\"import pymxs\\nrt = pymxs.runtime\\n...\"}\n```");
                sb.AppendLine("4) Запросить передачу эстафеты: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Unreal\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.ModKit:
```

### `Universal3DHub/Universal3DHub.Tests/QaRenderAndCaptureTests.cs` (226 строк)

```csharp
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.ViewModels;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class QaRenderAndCaptureTests
{
    [Fact]
    public void BuildExpectedQaViewPaths_ProducesPredictableFourAnglePngPaths()
    {
        var paths = LiveBridgeService.BuildExpectedQaViewPaths(@"D:\Hub\Staging\ElfDress\qa_views");

        Assert.Equal(4, paths.Count);
        Assert.Equal("front", paths[0].View);
        Assert.EndsWith("/qa_front.png", paths[0].Path, StringComparison.Ordinal);
        Assert.Equal("side_r", paths[1].View);
        Assert.EndsWith("/qa_side_r.png", paths[1].Path, StringComparison.Ordinal);
        Assert.Equal("back", paths[2].View);
        Assert.EndsWith("/qa_back.png", paths[2].Path, StringComparison.Ordinal);
        Assert.Equal("top_3q", paths[3].View);
        Assert.EndsWith("/qa_top_3q.png", paths[3].Path, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseQaCaptureViews_ParsesBothViewsArrayAndImagePathsFallback()
    {
        var jsonWithViews = """
                            {
                              "outputDir": "D:/Hub/Staging/Test/qa_views",
                              "views": [
                                { "view": "front", "path": "D:/Hub/Staging/Test/qa_views/qa_front.png" },
                                { "view": "back", "path": "D:/Hub/Staging/Test/qa_views/qa_back.png" }
                              ]
                            }
                            """;

        var parsed = LiveBridgeService.ParseQaCaptureViews(jsonWithViews);
        Assert.Equal(2, parsed.Count);
        Assert.Equal("front", parsed[0].View);
        Assert.Equal("D:/Hub/Staging/Test/qa_views/qa_back.png", parsed[1].Path);

        var jsonImagePathsOnly = """
                                 {
                                   "imagePaths": [
                                     "C:/tmp/qa_front.png",
                                     "C:/tmp/qa_side_r.png"
                                   ]
                                 }
                                 """;

        var fallbackParsed = LiveBridgeService.ParseQaCaptureViews(jsonImagePathsOnly);
        Assert.Equal(2, fallbackParsed.Count);
        Assert.Equal("front", fallbackParsed[0].View);
        Assert.Equal("side_r", fallbackParsed[1].View);
    }

    [Fact]
    public void ResolveQaViewsOutputDir_And_BuildQaVlmObservationPrompt_WorkAsExpected()
    {
        var settings = new AppSettings { WorkspaceRoot = Path.Combine(Path.GetTempPath(), "U3DH_QaWs") };
        var manifest = new PipelineManifest { AssetName = "Elven Gown v2!" };

        var dir = AiCopilotViewModel.ResolveQaViewsOutputDir(settings, manifest);
        Assert.Contains("Elven_Gown_v2", dir, StringComparison.Ordinal);
        Assert.EndsWith("qa_views", dir, StringComparison.Ordinal);

        var views = LiveBridgeService.BuildExpectedQaViewPaths(dir);
        var withVlm = AiCopilotViewModel.BuildQaVlmObservationPrompt(
            CopilotContext.Blender,
            "Genesis8Female",
            "клиппинг юбки",
            views,
            hasCollageAttached: true);

        Assert.Contains("снято ракурсов = 4", withVlm, StringComparison.Ordinal);
        Assert.Contains("клиппинг юбки", withVlm, StringComparison.Ordinal);
        Assert.Contains("Коллаж 2x2", withVlm, StringComparison.Ordinal);
        Assert.Contains("qa_top_3q.png", withVlm, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeQaCollageFromFiles_CreatesValidPngCollageFromFourViews()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"U3DH_QaCollage_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var expected = LiveBridgeService.BuildExpectedQaViewPaths(tempDir);
            foreach (var v in expected)
            {
                WriteSolidTestPng(v.Path, 16, 16, Colors.CornflowerBlue);
            }

            var collagePath = Path.Combine(tempDir, "qa_collage.png");
            var captureService = new WindowCaptureService();
            var result = captureService.ComposeQaCollageFromFiles(expected, collagePath, canvasSize: 512);

            Assert.NotNull(result);
            Assert.Equal(512, result!.Width);
            Assert.Equal(512, result.Height);
            Assert.True(File.Exists(collagePath));

            var decoded = Convert.FromBase64String(result.Base64Png);
            Assert.True(decoded.Length > 100);
            // PNG magic bytes: 89 50 4E 47
            Assert.Equal(0x89, decoded[0]);
            Assert.Equal(0x50, decoded[1]);
            Assert.Equal(0x4E, decoded[2]);
            Assert.Equal(0x47, decoded[3]);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void ParseSceneQaReport_ParsesFailingMetricsAndIssuesAccurately()
    {
        var json = """
                   {
                     "passed": false,
                     "issueCount": 3,
                     "unmappedBones": 1,
                     "nanMatricesCount": 0,
                     "emptyMaterialSlotsCount": 1,
                     "clippingPairCount": 1,
                     "minZ": -0.045,
                     "floorDelta": -0.045,
                     "issues": [
                       {
                         "code": "unmapped_bone",
                         "severity": "error",
                         "object": "Dress_Mesh",
                         "zone": "thigh_l.001",
                         "detail": "Группа вершин 'thigh_l.001' не найдена."
                       },
                       {
                         "code": "empty_material_slot",
                         "severity": "error",
                         "object": "Dress_Mesh",
                         "zone": "slot_0",
                         "detail": "Пустой слот материала [0]."
                       },
                       {
                         "code": "mesh_clipping",
                         "severity": "warning",
                         "object": "Body <-> Dress_Mesh",
                         "zone": "chest",
                         "detail": "Пересечение BVHTree (12 граней, зона: chest)."
                       }
                     ]
                   }
                   """;

        var report = LiveBridgeService.ParseSceneQaReport(json);
        Assert.NotNull(report);
        Assert.False(report!.Passed);
        Assert.Equal(3, report.IssueCount);
        Assert.Equal(1, report.UnmappedBones);
        Assert.Equal(1, report.EmptyMaterialSlotsCount);
        Assert.Equal(1, report.ClippingPairCount);
        Assert.Equal(-0.045, report.FloorDelta);
        Assert.Equal(3, report.Issues.Count);
        Assert.Equal("chest", report.Issues[2].Zone);

        var summary = LiveBridgeService.FormatSceneQaSummary(report);
        Assert.Contains("Статус QA: FAIL", summary, StringComparison.Ordinal);
        Assert.Contains("unmappedBones=1", summary, StringComparison.Ordinal);
        Assert.Contains("delta=-0.045 м", summary, StringComparison.Ordinal);
        Assert.Contains("chest", summary, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseSceneQaReport_ParsesPassingCleanSceneReport()
    {
        var json = """
                   {
                     "passed": true,
                     "issueCount": 0,
                     "unmappedBones": 0,
                     "nanMatricesCount": 0,
                     "emptyMaterialSlotsCount": 0,
                     "clippingPairCount": 0,
                     "minZ": 0.0,
                     "floorDelta": 0.0,
                     "issues": []
                   }
                   """;

        var report = LiveBridgeService.ParseSceneQaReport(json);
        Assert.NotNull(report);
        Assert.True(report!.Passed);
        Assert.Equal(0, report.IssueCount);
        Assert.Equal(0, report.UnmappedBones);
        Assert.Empty(report.Issues);

        var summary = LiveBridgeService.FormatSceneQaSummary(report);
        Assert.Contains("Статус QA: PASS", summary, StringComparison.Ordinal);
    }

    private static void WriteSolidTestPng(string path, int width, int height, Color color)
    {
        var pixels = new byte[width * height * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = color.B;
            pixels[i + 1] = color.G;
            pixels[i + 2] = color.R;
            pixels[i + 3] = 255;
        }

        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        bmp.Freeze();

        using var fs = File.Create(path);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        encoder.Save(fs);
    }
}
```



## Контракт ответа (обязателен)

## 5. Формат ответа Gemini

Ровно четыре блока, в таком порядке. Без преамбул и извинений.

````markdown
## ПЛАН
1–5 пунктов: что и зачем.

## ПАТЧ
```diff
--- a/путь/файл.cs
+++ b/путь/файл.cs
@@ ...
```
Новый файл целиком — блоком ```file path=путь/файл.cs

## ПРОВЕРКА
Команды и критерии, по которым видно, что готово.

## РИСКИ
Что может сломаться и куда смотреть глазами.
````

Правила:
- **Один патч — одна задача.** Не «заодно поправил ещё пять файлов».
- **Не выдумывать API.** Ссылаться только на то, что есть в `context.md`.
- **Unified diff обязателен**; при сомнении — полный файл в блоке `file`.
- Если данных не хватает — блок `## ПЛАН` с одним пунктом «нужен файл X» и пустой `## ПАТЧ`.