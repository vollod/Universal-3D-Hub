# Контекст задачи

### `Universal3DHub/Universal3DHub/Models/StationCapabilities.cs` (строки 1-200 из 186)

```csharp
using System.Globalization;
using System.Text;

namespace Universal3DHub.Models;

/// <summary>
/// Матрица возможностей и координатных осей 6 поддерживаемых 3D-станций.
/// Используется LiveBridgeService для маршрутизации и прозрачного fallback в Blender headless (--background),
/// а также ContextLoaderService для точного описания ограничений активной станции.
/// </summary>
public sealed record StationCapabilities(
    NodeType Station,
    string DisplayName,
    bool SupportsExec,
    bool SupportsDirectExportFbx,
    bool SupportsCaptureQaViews,
    bool SupportsDirectSceneQa,
    bool SupportsBlenderHeadlessFallback,
    string UpAxis,
    string ForwardAxis,
    double UnitScaleCm,
    string NormalConvention,
    string TransportMode,
    string BlenderFallbackExportAction)
{
    public static StationCapabilities Daz { get; } = new(
        Station: NodeType.DAZ,
        DisplayName: "DAZ Studio",
        SupportsExec: true,
        SupportsDirectExportFbx: true,
        SupportsCaptureQaViews: true,
        SupportsDirectSceneQa: true,
        SupportsBlenderHeadlessFallback: true,
        UpAxis: "+Y",
        ForwardAxis: "+Z",
        UnitScaleCm: 1.0,
        NormalConvention: "OpenGL",
        TransportMode: "FileQueue / Live Watch (daz_live_exec.dsa)",
        BlenderFallbackExportAction: "export_daz_fbx");

    public static StationCapabilities Blender { get; } = new(
        Station: NodeType.Blender,
        DisplayName: "Blender",
        SupportsExec: true,
        SupportsDirectExportFbx: true,
        SupportsCaptureQaViews: true,
        SupportsDirectSceneQa: true,
        SupportsBlenderHeadlessFallback: true,
        UpAxis: "+Z",
        ForwardAxis: "-Y",
        UnitScaleCm: 100.0,
        NormalConvention: "OpenGL",
        TransportMode: "Headless (--background) + TCP :17346",
        BlenderFallbackExportAction: "export_ue5_fbx");

    public static StationCapabilities Max3ds { get; } = new(
        Station: NodeType.Max3ds,
        DisplayName: "3ds Max",
        SupportsExec: true,
        SupportsDirectExportFbx: true,
        SupportsCaptureQaViews: true,
        SupportsDirectSceneQa: false,
        SupportsBlenderHeadlessFallback: true,
        UpAxis: "+Z",
        ForwardAxis: "-Y",
        UnitScaleCm: 1.0,
        NormalConvention: "DirectX",
        TransportMode: "TCP :17347 (max_live_listener.py)",
        BlenderFallbackExportAction: "export_modkit_fbx");

    public static StationCapabilities ModKit { get; } = new(
        Station: NodeType.ModKit,
        DisplayName: "inZOI ModKit",
        SupportsExec: false,
        SupportsDirectExportFbx: false,
        SupportsCaptureQaViews: false,
        SupportsDirectSceneQa: false,
        SupportsBlenderHeadlessFallback: true,
        UpAxis: "+Z",
        ForwardAxis: "+X",
        UnitScaleCm: 1.0,
        NormalConvention: "DirectX",
        TransportMode: "Staging / Disk Audit + Blender Headless Fallback",
        BlenderFallbackExportAction: "export_modkit_fbx");

    public static StationCapabilities Unreal { get; } = new(
        Station: NodeType.Unreal,
        DisplayName: "Unreal Engine 5",
        SupportsExec: true,
        SupportsDirectExportFbx: true,
        SupportsCaptureQaViews: true,
        SupportsDirectSceneQa: false,
        SupportsBlenderHeadlessFallback: true,
        UpAxis: "+Z",
        ForwardAxis: "+X",
        UnitScaleCm: 1.0,
        NormalConvention: "DirectX",
        TransportMode: "TCP :17348 (ue5_live_bridge.py)",
        BlenderFallbackExportAction: "export_ue5_fbx");

    public static StationCapabilities Unity { get; } = new(
        Station: NodeType.Unity,
        DisplayName: "Unity Editor",
        SupportsExec: false,
        SupportsDirectExportFbx: true,
        SupportsCaptureQaViews: true,
        SupportsDirectSceneQa: true,
        SupportsBlenderHeadlessFallback: true,
        UpAxis: "+Y",
        ForwardAxis: "+Z",
        UnitScaleCm: 100.0,
        NormalConvention: "OpenGL",
        TransportMode: "TCP :17349 (UnityLiveBridge.cs, без exec)",
        BlenderFallbackExportAction: "export_unity_fbx");

    private static readonly StationCapabilities LocalAiPlaceholder = new(
        Station: NodeType.LocalAI,
        DisplayName: "Local AI",
        SupportsExec: false,
        SupportsDirectExportFbx: false,
        SupportsCaptureQaViews: false,
        SupportsDirectSceneQa: false,
        SupportsBlenderHeadlessFallback: false,
        UpAxis: "+Z",
        ForwardAxis: "-Y",
        UnitScaleCm: 100.0,
        NormalConvention: "OpenGL",
        TransportMode: "OpenAI-compatible HTTP",
        BlenderFallbackExportAction: "export_ue5_fbx");

    public static IReadOnlyList<StationCapabilities> All { get; } =
    [
        Daz,
        Blender,
        Max3ds,
        ModKit,
        Unreal,
        Unity
    ];

    public static StationCapabilities ForStation(NodeType station)
    {
        return station switch
        {
            NodeType.DAZ => Daz,
            NodeType.Blender => Blender,
            NodeType.Max3ds => Max3ds,
            NodeType.ModKit => ModKit,
            NodeType.Unreal => Unreal,
            NodeType.Unity => Unity,
            NodeType.LocalAI => LocalAiPlaceholder,
            _ => throw new ArgumentOutOfRangeException(nameof(station), station, "Неизвестная станция 3D Hub.")
        };
    }

    public static StationCapabilities? ForContext(CopilotContext context)
    {
        return context switch
        {
            CopilotContext.DAZ => Daz,
            CopilotContext.Blender => Blender,
            CopilotContext.Max3ds => Max3ds,
            CopilotContext.ModKit => ModKit,
            CopilotContext.Unreal => Unreal,
            CopilotContext.Unity => Unity,
            _ => null
        };
    }

    public string FormatPromptSummary()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"ПРОФИЛЬ АКТИВНОЙ СТАНЦИИ ({DisplayName} / {Station}):");
        sb.AppendLine(
            $"- Оси и масштаб: upAxis={UpAxis}, forwardAxis={ForwardAxis}, 1 unit = {UnitScaleCm.ToString("0.##", CultureInfo.InvariantCulture)} cm, нормали={NormalConvention}.");
        sb.AppendLine($"- Транспорт: {TransportMode}.");
        sb.AppendLine(
            $"- Прямые возможности: exec={(SupportsExec ? "ДА" : "НЕТ")}, export_fbx={(SupportsDirectExportFbx ? "ДА" : "НЕТ -> Blender headless")}, capture_qa_views={(SupportsCaptureQaViews ? "ДА" : "НЕТ -> Blender headless")}, scene_qa={(SupportsDirectSceneQa ? "ДА" : "НЕТ -> Blender headless")}.");
        if (!SupportsExec)
        {
            sb.AppendLine(
                "- ОГРАНИЧЕНИЕ: Прямое выполнение произвольного кода (exec) для этой станции запрещено/недоступно; используй структурированные action-инструменты или автоматический Blender headless fallback.");
        }
        return sb.ToString().TrimEnd();
    }
}
```

### `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs` (строки 120-170 из 1668)

```csharp
        return new LiveBridgeStatus(bOk, bMsg, mOk, mMsg, dOk, dMsg, uOk, uMsg, unOk, unMsg);
    }

    public Task<LiveExecutionResult> ExecuteInLiveEditorAsync(
        NodeType targetTool,
        string scriptCode,
        AppSettings settings,
        CancellationToken ct)
    {
        return ExecuteInLiveEditorAsync(targetTool, scriptCode, settings, ct, blenderHeadlessContext: null);
    }

    public async Task<LiveExecutionResult> ExecuteInLiveEditorAsync(
        NodeType targetTool,
        string scriptCode,
        AppSettings settings,
        CancellationToken ct,
        BlenderHeadlessContext? blenderHeadlessContext)
    {
        var caps = StationCapabilities.ForStation(targetTool);
        if (!caps.SupportsExec)
        {
            return new LiveExecutionResult(
                false,
                string.Empty,
                $"Прямое выполнение скриптов (exec) не поддерживается для {caps.DisplayName} ({targetTool}) — используйте структурированные action или Blender headless fallback.");
        }

        return targetTool switch
        {
            NodeType.Blender => await ExecuteBlenderCommandAsync(new { cmd = "exec", code = scriptCode }, settings, blenderHeadlessContext, ct, timeoutMs: 120000).ConfigureAwait(false),
            NodeType.Max3ds => await SendTcpCommandAsync(settings.MaxLivePort, new { cmd = "exec", code = scriptCode }, ct).ConfigureAwait(false),
            NodeType.Unreal => await SendTcpCommandAsync(settings.UnrealLivePort, new { cmd = "exec", code = scriptCode }, ct).ConfigureAwait(false),
            NodeType.DAZ => await SendDazBridgePayloadAsync(
                new { action = "exec", code = scriptCode },
                settings,
                timeoutSeconds: 60,
                ct).ConfigureAwait(false),
            _ => new LiveExecutionResult(false, string.Empty, $"Прямое выполнение скриптов через живой мост не поддерживается для {targetTool}.")
        };
    }

    public Task<LiveExecutionResult> InspectDazSceneAsync(AppSettings settings, CancellationToken ct, int maxPropsPerNode = 60)
    {
        return SendDazBridgePayloadAsync(
            new { action = "inspect_scene", maxPropsPerNode },
            settings,
            timeoutSeconds: 25,
            ct);
    }

```

### `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs` (строки 935-1465 из 1668)

```csharp

        var payload = new Dictionary<string, object?>
        {
            ["action"] = "export_fbx",
            ["path"] = exportPath,
            ["selectedOnly"] = selectedOnly,
            ["bakeAnim"] = bakeAnim
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }

        LiveExecutionResult directResult = station switch
        {
            NodeType.DAZ => await ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 90).ConfigureAwait(false),
            NodeType.Max3ds => await ExecuteMaxStructuredActionAsync(payload, settings, ct, timeoutMs: 90000).ConfigureAwait(false),
            NodeType.Unreal => await ExecuteUnrealStructuredActionAsync(payload, settings, ct, timeoutMs: 120000).ConfigureAwait(false),
            NodeType.Unity => await ExecuteUnityStructuredActionAsync(payload, settings, ct, timeoutMs: 90000).ConfigureAwait(false),
            _ => new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает export_fbx.")
        };

        if (!directResult.Ok
            && fallbackToBlenderIfUnavailable
            && ShouldFallbackToBlenderHeadless(station, "export_fbx", directResult, settings, headlessContext))
        {
            return await ExecuteExportFbxViaBlenderFallbackAsync(
                station,
                caps.BlenderFallbackExportAction,
                settings,
                exportPath,
                selectedOnly,
                bakeAnim,
                ct,
                headlessContext,
                directResult.Error).ConfigureAwait(false);
        }

        return directResult;
    }

    public async Task<LiveExecutionResult> ValidateStationSceneQaAsync(
        NodeType station,
        AppSettings settings,
        string? target = null,
        string? assetPath = null,
        double floorZ = 0.0,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null,
        bool fallbackToBlenderIfUnavailable = true)
    {
        var caps = StationCapabilities.ForStation(station);
        if (!caps.SupportsDirectSceneQa)
        {
            if (!caps.SupportsBlenderHeadlessFallback)
            {
                return new LiveExecutionResult(
                    false,
                    string.Empty,
                    $"Станция {caps.DisplayName} не поддерживает validate_scene_qa.");
            }

            return await ExecuteValidateQaViaBlenderFallbackAsync(
                station,
                settings,
                target,
                floorZ,
                ct,
                headlessContext).ConfigureAwait(false);
        }

        LiveExecutionResult directResult;
        if (station == NodeType.Blender)
        {
            directResult = await ValidateBlenderSceneQaAsync(settings, target, floorZ, ct, headlessContext).ConfigureAwait(false);
        }
        else if (station == NodeType.DAZ)
        {
            directResult = await ValidateDazSceneQaAsync(settings, target, floorZ, ct).ConfigureAwait(false);
        }
        else if (station == NodeType.Unity)
        {
            var unityPayload = new Dictionary<string, object?>
            {
                ["action"] = "validate_unity_asset"
            };
            if (!string.IsNullOrWhiteSpace(target)) unityPayload["target"] = target;
            if (!string.IsNullOrWhiteSpace(assetPath)) unityPayload["assetPath"] = assetPath;
            directResult = await ExecuteUnityStructuredActionAsync(unityPayload, settings, ct, timeoutMs: 60000).ConfigureAwait(false);
        }
        else
        {
            directResult = new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает прямую QA-валидацию.");
        }

        if (!directResult.Ok
            && fallbackToBlenderIfUnavailable
            && station != NodeType.Blender
            && ShouldFallbackToBlenderHeadless(station, "validate_scene_qa", directResult, settings, headlessContext))
        {
            return await ExecuteValidateQaViaBlenderFallbackAsync(
                station,
                settings,
                target,
                floorZ,
                ct,
                headlessContext,
                directResult.Error).ConfigureAwait(false);
        }

        return directResult;
    }

    public async Task<LiveExecutionResult> ExecuteStationStructuredActionAsync(
        NodeType station,
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null,
        bool fallbackToBlenderIfUnavailable = true)
    {
        ArgumentNullException.ThrowIfNull(actionPayload);

        var actionName = actionPayload.TryGetValue("action", out var rawAction) && rawAction is not null
            ? rawAction.ToString()?.Trim() ?? string.Empty
            : string.Empty;
        var actionLower = actionName.ToLowerInvariant();

        if (actionLower is "capture_qa_views" or "render_qa_views")
        {
            var outDir = actionPayload.TryGetValue("outputDir", out var od) && od is not null ? od.ToString() ?? string.Empty : string.Empty;
            var target = actionPayload.TryGetValue("target", out var tg) ? tg?.ToString() : null;
            var prefix = actionPayload.TryGetValue("prefix", out var px) && px is not null ? px.ToString() ?? "qa" : "qa";
            return await CaptureStationQaViewsAsync(station, settings, outDir, target, null, prefix, ct, headlessContext, fallbackToBlenderIfUnavailable).ConfigureAwait(false);
        }

        if (actionLower == "export_fbx")
        {
            var exportPath = actionPayload.TryGetValue("path", out var pVal) && pVal is not null
                ? pVal.ToString() ?? string.Empty
                : (actionPayload.TryGetValue("exportPath", out var epVal) && epVal is not null ? epVal.ToString() ?? string.Empty : string.Empty);
            var target = actionPayload.TryGetValue("target", out var tg) ? tg?.ToString() : null;
            var selectedOnly = actionPayload.TryGetValue("selectedOnly", out var so) && so is not null && Convert.ToBoolean(so);
            var bakeAnim = !actionPayload.TryGetValue("bakeAnim", out var ba) || ba is null || Convert.ToBoolean(ba);
            return await ExportStationFbxAsync(station, settings, exportPath, target, selectedOnly, bakeAnim, ct, headlessContext, fallbackToBlenderIfUnavailable).ConfigureAwait(false);
        }

        if (actionLower is "validate_scene_qa" or "validate_unity_asset")
        {
            var target = actionPayload.TryGetValue("target", out var tg) ? tg?.ToString() : null;
            var assetPath = actionPayload.TryGetValue("assetPath", out var ap) ? ap?.ToString() : null;
            var floorZ = actionPayload.TryGetValue("floorZ", out var fz) && fz is not null ? Convert.ToDouble(fz) : 0.0;
            return await ValidateStationSceneQaAsync(station, settings, target, assetPath, floorZ, ct, headlessContext, fallbackToBlenderIfUnavailable).ConfigureAwait(false);
        }

        var caps = StationCapabilities.ForStation(station);
        if (station == NodeType.ModKit)
        {
            if (!caps.SupportsBlenderHeadlessFallback)
            {
                return new LiveExecutionResult(false, string.Empty, $"Станция {caps.DisplayName} не поддерживает действие '{actionName}'.");
            }

            var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
            {
                ["cmd"] = "action"
            };
            var fallbackRes = await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs).ConfigureAwait(false);
            return FormatBlenderFallbackResult(station, fallbackRes);
        }

        LiveExecutionResult directResult = station switch
        {
            NodeType.Blender => await ExecuteBlenderStructuredActionAsync(actionPayload, settings, ct, timeoutMs, headlessContext).ConfigureAwait(false),
            NodeType.DAZ => await ExecuteDazStructuredActionAsync(actionPayload, settings, ct, Math.Max(15, timeoutMs / 1000)).ConfigureAwait(false),
            NodeType.Max3ds => await ExecuteMaxStructuredActionAsync(actionPayload, settings, ct, timeoutMs).ConfigureAwait(false),
            NodeType.Unreal => await ExecuteUnrealStructuredActionAsync(actionPayload, settings, ct, timeoutMs).ConfigureAwait(false),
            NodeType.Unity => await ExecuteUnityStructuredActionAsync(actionPayload, settings, ct, timeoutMs).ConfigureAwait(false),
            _ => new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает структурированное действие '{actionName}'.")
        };

        if (!directResult.Ok
            && fallbackToBlenderIfUnavailable
            && station != NodeType.Blender
            && ShouldFallbackToBlenderHeadless(station, actionName, directResult, settings, headlessContext))
        {
            var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
            {
                ["cmd"] = "action"
            };
            var fallbackRes = await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs).ConfigureAwait(false);
            return FormatBlenderFallbackResult(station, fallbackRes, directResult.Error);
        }

        return directResult;
    }

    private static bool HasUsableHeadlessContext(BlenderHeadlessContext? headlessContext)
    {
        if (headlessContext is null)
        {
            return false;
        }

        return (!string.IsNullOrWhiteSpace(headlessContext.SceneBlendPath) && File.Exists(headlessContext.SceneBlendPath))
            || (!string.IsNullOrWhiteSpace(headlessContext.SeedFbxPath) && File.Exists(headlessContext.SeedFbxPath));
    }

    private async Task<LiveExecutionResult> ExecuteQaRenderViaBlenderFallbackAsync(
        NodeType sourceStation,
        AppSettings settings,
        string outputDir,
        string? target,
        IReadOnlyList<string>? views,
        string prefix,
        CancellationToken ct,
        BlenderHeadlessContext? headlessContext,
        string? directError = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["cmd"] = "action",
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

        var res = await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs: 60000).ConfigureAwait(false);
        return FormatBlenderFallbackResult(sourceStation, res, directError);
    }

    private async Task<LiveExecutionResult> ExecuteExportFbxViaBlenderFallbackAsync(
        NodeType sourceStation,
        string blenderExportAction,
        AppSettings settings,
        string exportPath,
        bool selectedOnly,
        bool bakeAnim,
        CancellationToken ct,
        BlenderHeadlessContext? headlessContext,
        string? directError = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["cmd"] = "action",
            ["action"] = string.IsNullOrWhiteSpace(blenderExportAction) ? "export_ue5_fbx" : blenderExportAction,
            ["path"] = exportPath,
            ["selectedOnly"] = selectedOnly,
            ["bakeAnim"] = bakeAnim
        };

        var res = await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs: 120000).ConfigureAwait(false);
        return FormatBlenderFallbackResult(sourceStation, res, directError);
    }

    private async Task<LiveExecutionResult> ExecuteValidateQaViaBlenderFallbackAsync(
        NodeType sourceStation,
        AppSettings settings,
        string? target,
        double floorZ,
        CancellationToken ct,
        BlenderHeadlessContext? headlessContext,
        string? directError = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["cmd"] = "action",
            ["action"] = "validate_scene_qa",
            ["floorZ"] = floorZ
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }

        var res = await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs: 45000).ConfigureAwait(false);
        return FormatBlenderFallbackResult(sourceStation, res, directError);
    }

    private static LiveExecutionResult FormatBlenderFallbackResult(
        NodeType sourceStation,
        LiveExecutionResult fallbackResult,
        string? directError = null)
    {
        if (!fallbackResult.Ok)
        {
            var err = string.IsNullOrWhiteSpace(directError)
                ? fallbackResult.Error
                : $"{directError} | Blender headless fallback: {fallbackResult.Error}";
            return fallbackResult with { Error = err };
        }

        var output = string.IsNullOrWhiteSpace(fallbackResult.Output)
            ? $"[Blender headless fallback для {sourceStation}] Выполнено."
            : $"[Blender headless fallback для {sourceStation}] {fallbackResult.Output}";
        return fallbackResult with { Output = output };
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
    {
        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return SendTcpCommandAsync(settings.MaxLivePort, payload, ct, timeoutMs);
    }

    public Task<LiveExecutionResult> InspectUnrealSceneAsync(AppSettings settings, CancellationToken ct, int maxObjects = 60)
    {
        return SendTcpCommandAsync(settings.UnrealLivePort, new { cmd = "inspect_scene", maxObjects }, ct, timeoutMs: 20000);
    }

    public Task<LiveExecutionResult> ExecuteUnrealStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000)
    {
        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return SendTcpCommandAsync(settings.UnrealLivePort, payload, ct, timeoutMs);
    }

    public Task<LiveExecutionResult> InspectUnitySceneAsync(AppSettings settings, CancellationToken ct, int maxObjects = 60)
    {
        return SendTcpCommandAsync(settings.UnityLivePort, new { cmd = "inspect_scene", maxObjects }, ct, timeoutMs: 20000);
    }

    public Task<LiveExecutionResult> ExecuteUnityStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000)
    {
        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return SendTcpCommandAsync(settings.UnityLivePort, payload, ct, timeoutMs);
    }

    public Task<LiveExecutionResult> InspectModKitWorkspaceAsync(
        AppSettings settings,
        PipelineManifest? manifest,
        string? fallbackFbxPath,
        string? fallbackTexturesDir,
        string? fallbackAssetName,
        CancellationToken ct)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            var assetName = !string.IsNullOrWhiteSpace(manifest?.AssetName)
                ? manifest.AssetName
                : (string.IsNullOrWhiteSpace(fallbackAssetName) ? "ModKit_Asset" : fallbackAssetName.Trim());
            var cleanAsset = SanitizeToken(assetName);
            var fbxPath = !string.IsNullOrWhiteSpace(manifest?.FbxFilePath) ? manifest.FbxFilePath : (fallbackFbxPath ?? string.Empty);
            var texDir = !string.IsNullOrWhiteSpace(manifest?.TexturesDir) ? manifest.TexturesDir : (fallbackTexturesDir ?? string.Empty);
            var modKitProjectDir = Path.Combine(settings.ModKitProjectsDir, cleanAsset);
            var stagedFbxPath = Path.Combine(modKitProjectDir, $"{cleanAsset}.fbx");

            var fbxExists = !string.IsNullOrWhiteSpace(fbxPath) && File.Exists(fbxPath);
            var fbxSizeKb = fbxExists ? Math.Round(new FileInfo(fbxPath).Length / 1024.0, 1) : 0.0;

            var texExists = !string.IsNullOrWhiteSpace(texDir) && Directory.Exists(texDir);
            var textureFiles = texExists
                ? Directory.GetFiles(texDir, "*.*", SearchOption.TopDirectoryOnly)
                    .Select(Path.GetFileName)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Cast<string>()
                    .Take(40)
                    .ToList()
                : [];

            var hasDiffuseD = textureFiles.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_D", StringComparison.OrdinalIgnoreCase));
            var hasNormalN = textureFiles.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_N", StringComparison.OrdinalIgnoreCase));
            var hasOrm = textureFiles.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_ORM", StringComparison.OrdinalIgnoreCase));
            var hasMaskM = textureFiles.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_M", StringComparison.OrdinalIgnoreCase));

            var materialSlots = manifest?.MaterialSlots ?? [];
            var invalidSlots = materialSlots.Where(s => !ValidSlotRegex().IsMatch(s)).ToList();
            var unmappedBones = manifest?.UnmappedBones ?? [];

            var issues = new List<string>();
            if (!fbxExists)
                issues.Add($"Рабочий FBX не найден ({(string.IsNullOrWhiteSpace(fbxPath) ? "путь не задан" : fbxPath)}).");
            if (unmappedBones.Count > 0)
                issues.Add($"Немаппированные кости ({unmappedBones.Count}): {string.Join(", ", unmappedBones.Take(15))}");
            if (invalidSlots.Count > 0)
                issues.Add($"Некорректные слоты материалов (пробелы/не-латиница): {string.Join(", ", invalidSlots)}");
            if (!texExists || textureFiles.Count == 0)
            {
                issues.Add("Папка текстур пуста или не указана.");
            }
            else
            {
                if (!hasDiffuseD) issues.Add("Отсутствует BaseColor с суффиксом _D.");
                if (!hasNormalN) issues.Add("Отсутствует DirectX Normal Map с суффиксом _N.");
                if (!hasOrm) issues.Add("Отсутствует упакованная карта _ORM (AO/Roughness/Metallic).");
            }

            var reportObj = new
            {
                assetName,
                assetType = manifest?.AssetType.ToString() ?? "Unknown",
                direction = manifest?.Direction.ToString() ?? "ToModKit",
                fbxPath,
                fbxExists,
                fbxSizeKb,
                texturesDir = texDir,
                texturesDirExists = texExists,
                textureFiles,
                ue5Pbr = new { hasDiffuseD, hasNormalN, hasOrm, hasMaskM },
                materialSlots,
                invalidMaterialSlots = invalidSlots,
                unmappedBones,
                modKitProjectDir,
                modKitProjectDirExists = Directory.Exists(modKitProjectDir),
                stagedFbxPath,
                stagedFbxExists = File.Exists(stagedFbxPath),
                issues
            };

            var summary = issues.Count == 0
                ? $"inZOI ModKit QA [{cleanAsset}]: FBX={(fbxExists ? $"{fbxSizeKb} KB" : "нет")}, текстур={textureFiles.Count} (_D={hasDiffuseD}, _N={hasNormalN}, _ORM={hasOrm}), замечаний нет."
                : $"inZOI ModKit QA [{cleanAsset}]: найдено замечаний ({issues.Count}): {string.Join(" | ", issues.Take(3))}";

            return new LiveExecutionResult(true, summary, string.Empty, JsonSerializer.Serialize(reportObj, JsonOptions));
        }, ct);
    }

    public async Task<LiveExecutionResult> InspectUnityWorkspaceOrLiveAsync(
        AppSettings settings,
        PipelineManifest? manifest,
        string? fallbackFbxPath,
        string? fallbackTexturesDir,
        string? fallbackAssetName,
        CancellationToken ct)
    {
```
