# Пакет задачи T-023

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "task": "T-023",
  "turn": "agent",
  "base": "HEAD",
  "round": 1,
  "bounces": 0,
  "updated": "2026-12-17T02:20:00-08:00",
  "comment": "T-022 closed (Windows verify.ps1 231/231 PASS, xUnit2012 warnings fixed). Implementing T-023 (LiveBridgeService unified animation capture/bake + DAZ ES5 & Blender Slotted Actions handlers)."
}
```


## Задача

# T-023 (Шаг 4) — Унификация в `LiveBridgeService.cs` + приёмники DAZ (`daz_live_exec.dsa`) и Blender (`blender_live_addon.py`)

- **Статус:** `[-> В РАБОТЕ]`
- **Этап:** Математический движок анимации, морфинга и физики (`AnimationSolverService`)
- **Оценка:** 1 сеанс

## Цель шага

Реализовать единый транспортный контракт захвата иерархии сцены и пакетного запекания анимации в `LiveBridgeService.cs` для всех 5 станций и добавить полные приёмники на стороне **DAZ Studio (`daz_live_exec.dsa`)** и **Blender 4.2–5.2 (`blender_live_addon.py`)**.

## Что нужно сделать

1. **`Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`:**
   - Добавить `ScenePoseHierarchyCaptureResult`, `BuildCaptureScenePoseHierarchyPayload`, `BuildApplyBakedAnimationPayload`, `ParseScenePoseHierarchy`.
   - Реализовать единые методы `CaptureScenePoseHierarchyAsync` и `ApplyBakedAnimationAsync`, маршрутизирующие вызовы на все 5 станций (`DAZ`, `Blender`, `Max3ds`, `Unreal`, `Unity`).
2. **`Scripts/daz_live_exec.dsa` (строго ES5):**
   - Добавить обработчик `capture_scene_pose_hierarchy`: сбор костей активной фигуры (world/local позиции в см и кватернионы), существующих ключевых поз, прикреплённых пропсов (`prop_nodes`) и морфов тела + привязанной одежды (`is_clothing_mesh`).
   - Добавить обработчик `apply_baked_animation` внутри `beginUndo()` / `acceptUndo()`: предварительно до цикла по кадрам кэшировать словари `DzNode`, контролы вращения/перемещения и контролы морфов (тела и одежды), запекать позы костей, пропсы и морфы с очисткой диапазона при `clear_range`.
3. **`Scripts/blender_live_addon.py`:**
   - Добавить `_capture_scene_pose_hierarchy` (регистрация в `_run_structured_action` и `read_only_actions`): сбор арматуры (позиции в см, кватернионы), ключевых кадров, пропсов и `shape_keys.key_blocks` на мешах тела и одежды.
   - Добавить `_apply_baked_animation` (регистрация в `_run_structured_action` с `bpy.ops.ed.undo_push`): поддержка **Slotted Actions** Blender 4.4–5.x, запекание кватернионных/корневых поз костей (см -> метры сцены), пропсов и `shape_keys.key_blocks`.
4. **Контрактные тесты (`Universal3DHub/Universal3DHub.Tests/LiveBridgeAnimationContractTests.cs`):**
   - Проверить сериализацию/парсинг `CaptureScenePoseHierarchy` и `ApplyBakedAnimation` across all 5 stations + round-trip в `AnimationSolverService`.
   - Статический аудит `Scripts/daz_live_exec.dsa` (отсутствие ES6 `let`/`const`/`=>`/шаблонных строк, наличие `beginUndo`/`acceptUndo`) и `Scripts/blender_live_addon.py`.



## Исходники


### `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs` (1666 строк)

```csharp
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public sealed record LiveExecutionResult(bool Ok, string Output, string Error, string? DataJson = null);

public sealed record BlenderHeadlessContext(string? SceneBlendPath = null, string? SeedFbxPath = null);

public sealed record SceneQaIssue(
    string Code,
    string Severity,
    string ObjectName,
    string Zone,
    string Detail);

public sealed record SceneQaReport(
    bool Passed,
    int IssueCount,
    int UnmappedBones,
    int NanMatricesCount,
    int EmptyMaterialSlotsCount,
    int ClippingPairCount,
    double? MinZ,
    double? FloorDelta,
    IReadOnlyList<SceneQaIssue> Issues);

public sealed record ScenePoseHierarchyCaptureResult(
    bool Ok,
    ScenePoseHierarchy? Hierarchy,
    string Output,
    string Error,
    string? DataJson = null);

/// <summary>
/// Живой мост команд (Live Command Bridge) для всех 6 станций:
/// - Blender 4.x/5.x (TCP 127.0.0.1:17346 -> Scripts/blender_live_addon.py)
/// - 3ds Max 2024+ (TCP 127.0.0.1:17347 -> Scripts/max_live_listener.py)
/// - Unreal Engine 5 (TCP 127.0.0.1:17348 -> Scripts/ue5_live_bridge.py)
/// - Unity Editor (TCP 127.0.0.1:17349 -> Scripts/UnityLiveBridge.cs)
/// - DAZ Studio (двусторонняя очередь %LOCALAPPDATA%\Universal3DHub\LiveBridge -> Scripts/daz_live_exec.dsa)
/// - inZOI ModKit (аудит FBX / текстур UE5 / слотов / папки ModKitProjectsDir)
/// </summary>
public sealed partial class LiveBridgeService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private static readonly JsonSerializerOptions SolverJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IProcessRunner _processRunner;
    private readonly DazLibraryIndexService _dazLibraryIndex;
    private readonly string? _customDazIndexPath;

    public LiveBridgeService(IProcessRunner processRunner)
        : this(processRunner, new DazLibraryIndexService(), null)
    {
    }

    public LiveBridgeService(
        IProcessRunner processRunner,
        DazLibraryIndexService dazLibraryIndex,
        string? customDazIndexPath = null)
    {
        _processRunner = processRunner;
        _dazLibraryIndex = dazLibraryIndex;
        _customDazIndexPath = customDazIndexPath;
    }

    private sealed class BridgeWireResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("ok")]
        public bool Ok { get; set; }

        [JsonPropertyName("output")]
        public string Output { get; set; } = string.Empty;

        [JsonPropertyName("error")]
        public string Error { get; set; } = string.Empty;

        [JsonPropertyName("data")]
        public JsonElement? Data { get; set; }
    }

    public async Task<LiveBridgeStatus> CheckStatusesAsync(AppSettings settings, CancellationToken ct)
    {
        var blenderTask = PingTcpBridgeAsync(settings.BlenderLivePort, ct);
        var maxTask = PingTcpBridgeAsync(settings.MaxLivePort, ct);
        var ue5Task = PingTcpBridgeAsync(settings.UnrealLivePort, ct);
        var unityTask = PingTcpBridgeAsync(settings.UnityLivePort, ct);
        await Task.WhenAll(blenderTask, maxTask, ue5Task, unityTask).ConfigureAwait(false);

        var (bOk, bMsg) = blenderTask.Result;
        var (mOk, mMsg) = maxTask.Result;
        var (uOk, uMsg) = ue5Task.Result;
        var (unOk, unMsg) = unityTask.Result;
        var (dOk, dMsg) = CheckDazWatchStatus();

        if (IsBlenderHeadlessAvailable(settings))
        {
            if (bOk)
            {
                bMsg = settings.PreferBlenderHeadless
                    ? "Headless (--background) + Live (:17346)"
                    : "Live (:17346) + Headless";
            }
            else if (settings.PreferBlenderHeadless)
            {
                bOk = true;
                bMsg = "Headless (--background) готов";
            }
            else
            {
                bMsg = "Live OFF (Headless fallback готов)";
            }
        }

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
            _ => new LiveExecutionResult(false, string.Empty, $"Прямое выполнение скриптов через живой мост не поддерживается для {targetTool} (используйте готовые action или вставьте C#-код в Unity Editor).")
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

    public async Task<LiveExecutionResult> SearchDazLibraryAsync(
        string query,
        AppSettings settings,
        CancellationToken ct,
        int limit = 25,
        string? category = null,
        string? generation = null,
        string? gender = null,
        bool forceRefreshIndex = false)
    {
        var priorityDirs = DazLibraryIndexService.ResolveLibraryRoots(settings);
        if (priorityDirs.Count > 0)
        {
            var indexResult = await _dazLibraryIndex.SearchAsync(
                priorityDirs,
                query,
                new DazLibrarySearchFilter(category, generation, gender, limit),
                _customDazIndexPath,
                forceRefreshIndex,
                ct).ConfigureAwait(false);

            if (!indexResult.IndexWasEmpty)
            {
                var payload = new
                {
                    source = "daz_library_index",
                    query,
                    category = DazLibraryIndexService.NormalizeCategoryFilter(category) ?? string.Empty,
                    generation = DazLibraryIndexService.NormalizeGenerationFilter(generation) ?? string.Empty,
                    gender = DazLibraryIndexService.NormalizeGenderFilter(gender) ?? string.Empty,
                    indexedCount = indexResult.IndexedEntryCount,
                    elapsedMs = indexResult.ElapsedMilliseconds,
                    matchCount = indexResult.Matches.Count,
                    matches = indexResult.Matches.Select(m => new
                    {
                        fileName = m.Entry.FileName,
                        relativePath = m.Entry.RelativePath,
                        fullPath = m.Entry.FullPath,
                        libraryRoot = m.Entry.LibraryRoot,
                        category = m.Entry.Category,
                        generation = m.Entry.Generation,
                        gender = m.Entry.Gender,
                        score = m.Score
                    })
                };

                var dataJson = JsonSerializer.Serialize(payload, JsonOptions);
                var summary = $"Индекс DAZ ({indexResult.IndexedEntryCount} файлов, {indexResult.ElapsedMilliseconds} мс): найдено {indexResult.Matches.Count}.";
                return new LiveExecutionResult(true, summary, string.Empty, dataJson);
            }
        }

        return await SendDazBridgePayloadAsync(
            new { action = "search_library", query, limit, priorityDirs },
            settings,
            timeoutSeconds: 30,
            ct).ConfigureAwait(false);
    }

    public Task<LiveExecutionResult> SearchDazMorphsAsync(
        string query,
        string target,
        AppSettings settings,
        CancellationToken ct,
        int limit = 40,
        string? category = null,
        bool activeOnly = false)
    {
        return SendDazBridgePayloadAsync(
            new { action = "search_morphs", query, target, limit, category = category ?? string.Empty, activeOnly },
            settings,
            timeoutSeconds: 20,
            ct);
    }

    public Task<LiveExecutionResult> GetDazActiveMorphsAsync(
        string target,
        AppSettings settings,
        CancellationToken ct,
        int limit = 80,
        string? category = null,
        string? query = null)
    {
        return SendDazBridgePayloadAsync(
            new { action = "get_active_morphs", target, query = query ?? string.Empty, limit, category = category ?? string.Empty, activeOnly = true },
            settings,
            timeoutSeconds: 20,
            ct);
    }

    public Task<LiveExecutionResult> ExecuteDazStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutSeconds = 60)
    {
        return SendDazBridgePayloadAsync(actionPayload, settings, timeoutSeconds, ct);
    }

    public static Dictionary<string, object?> BuildDazWardrobePayload(
        string subAction,
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "wardrobe_action";
        if (!string.IsNullOrWhiteSpace(subAction))
        {
            payload["subAction"] = subAction.Trim();
        }
        else if (!payload.ContainsKey("subAction") && !payload.ContainsKey("operation") && !payload.ContainsKey("mode"))
        {
            payload["subAction"] = "list_attached_items";
        }

        return payload;
    }

    public Task<LiveExecutionResult> ExecuteDazWardrobeActionAsync(
        string subAction,
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 60)
    {
        var payload = BuildDazWardrobePayload(subAction, parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public static Dictionary<string, object?> BuildDazMaterialSwapPayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "set_surface_material";
        return payload;
    }

    public Task<LiveExecutionResult> ExecuteDazMaterialSwapAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 60)
    {
        var payload = BuildDazMaterialSwapPayload(parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public static Dictionary<string, object?> BuildDazPoseAnimatePayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "pose_to_pose_animate";
        return payload;
    }

    public Task<LiveExecutionResult> ExecuteDazPoseAnimateAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 60)
    {
        var payload = BuildDazPoseAnimatePayload(parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public static Dictionary<string, object?> BuildBlenderFitLayersPayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        var subAction = payload.GetValueOrDefault("subAction")?.ToString()?.Trim();
        if (string.Equals(subAction, "rigid_bone_attach", StringComparison.OrdinalIgnoreCase)
            || string.Equals(subAction, "attach_rigid_to_bone", StringComparison.OrdinalIgnoreCase))
        {
            payload["action"] = "rigid_bone_attach";
        }
        else
        {
            payload["action"] = "fit_clothing_layers";
        }

        return payload;
    }

    public static Dictionary<string, object?> BuildBlenderRigidBoneAttachPayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "rigid_bone_attach";
        return payload;
    }

    public Task<LiveExecutionResult> ExecuteBlenderFitLayersAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildBlenderFitLayersPayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public Task<LiveExecutionResult> ExecuteBlenderRigidBoneAttachAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 60000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildBlenderRigidBoneAttachPayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildConvertGenesisPayload(
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? boneMappingPath = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload.Remove("station");
        payload["action"] = "convert_genesis";

        if (!string.IsNullOrWhiteSpace(boneMappingPath)
            && !payload.ContainsKey("boneMappingPath"))
        {
            payload["boneMappingPath"] = boneMappingPath.Trim();
        }

        return payload;
    }

    public Task<LiveExecutionResult> ExecuteBlenderConvertGenesisAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildConvertGenesisPayload(parameters, settings.BoneMappingFilePath);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildAssembleHybridCreaturePayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var raw = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        var archetypeQuery = raw.GetValueOrDefault("archetype")?.ToString()
            ?? raw.GetValueOrDefault("species")?.ToString()
            ?? raw.GetValueOrDefault("hybridType")?.ToString();

        if (!string.IsNullOrWhiteSpace(archetypeQuery)
            && HybridCreatureSpecService.TryResolveSpec(archetypeQuery, null, out var spec))
        {
            return HybridCreatureSpecService.BuildAssembleHybridPayload(spec, raw);
        }

        raw.Remove("tool");
        raw.Remove("station");
        raw["action"] = "assemble_hybrid_creature";
        return raw;
    }

    public Task<LiveExecutionResult> ExecuteBlenderAssembleHybridCreatureAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildAssembleHybridCreaturePayload(parameters);
        if (!string.IsNullOrWhiteSpace(settings.WorkspaceRoot) && !payload.ContainsKey("profilesPath"))
        {
            var profilesPath = Path.Combine(settings.WorkspaceRoot, "Docs", "hybrid_creature_profiles.json");
            if (File.Exists(profilesPath))
            {
                payload["profilesPath"] = profilesPath;
            }
        }

        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildBlenderMaterialSwapPayload(
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? jobDir = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "material_texture_swap";

        if (!string.IsNullOrWhiteSpace(jobDir)
            && !payload.ContainsKey("jobDir")
            && !payload.ContainsKey("taskDir")
            && !payload.ContainsKey("materialsSpecPath"))
        {
            payload["jobDir"] = jobDir.Trim();
        }

        return payload;
    }

    public Task<LiveExecutionResult> ExecuteBlenderMaterialSwapAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? jobDir = null,
        CancellationToken ct = default,
        int timeoutMs = 60000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildBlenderMaterialSwapPayload(parameters, jobDir);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildBlenderPoseAnimatePayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload["action"] = "pose_to_pose_animate";
        return payload;
    }

    public Task<LiveExecutionResult> ExecuteBlenderPoseAnimateAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildBlenderPoseAnimatePayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public static Dictionary<string, object?> BuildInspectSceneSpatialPayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload.Remove("station");
        payload["action"] = "inspect_scene_spatial";
        return payload;
    }

    public static Dictionary<string, object?> BuildFitPoseToSurfacePayload(
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        var payload = parameters is null
            ? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);

        payload.Remove("tool");
        payload.Remove("station");
        payload["action"] = "fit_pose_to_surface";
        return payload;
    }

    public Task<LiveExecutionResult> InspectBlenderSceneSpatialAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 30000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildInspectSceneSpatialPayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public Task<LiveExecutionResult> InspectDazSceneSpatialAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 30)
    {
        var payload = BuildInspectSceneSpatialPayload(parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public Task<LiveExecutionResult> ExecuteBlenderFitPoseToSurfaceAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutMs = 90000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildFitPoseToSurfacePayload(parameters);
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs, headlessContext);
    }

    public Task<LiveExecutionResult> ExecuteDazFitPoseToSurfaceAsync(
        AppSettings settings,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken ct = default,
        int timeoutSeconds = 60)
    {
        var payload = BuildFitPoseToSurfacePayload(parameters);
        return SendDazBridgePayloadAsync(payload, settings, timeoutSeconds, ct);
    }

    public Task<LiveExecutionResult> InspectBlenderSceneAsync(
        AppSettings settings,
        CancellationToken ct,
        int maxObjects = 60,
        BlenderHeadlessContext? headlessContext = null)
    {
        return ExecuteBlenderCommandAsync(
            new { cmd = "inspect_scene", maxObjects },
            settings,
            headlessContext,
            ct,
            timeoutMs: 30000);
    }

    public Task<LiveExecutionResult> ExecuteBlenderStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return ExecuteBlenderCommandAsync(payload, settings, headlessContext, ct, timeoutMs);
    }

    public static bool IsBlenderHeadlessAvailable(AppSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.BlenderExePath) || string.IsNullOrWhiteSpace(settings.ScriptsDirectory))
        {
            return false;
        }

        var addonScript = Path.Combine(settings.ScriptsDirectory, "blender_live_addon.py");
        return File.Exists(settings.BlenderExePath) && File.Exists(addonScript);
    }

    public static IReadOnlyList<string> BuildBlenderHeadlessArguments(
        string addonScriptPath,
        string commandJsonPath,
        string resultJsonPath,
        string? sceneBlendPath = null,
        string? seedFbxPath = null)
    {
        var args = new List<string>
        {
            "--background",
            "--python",
            addonScriptPath,
            "--",
            "--hub-command",
            commandJsonPath,
            "--hub-result",
            resultJsonPath
        };

        if (!string.IsNullOrWhiteSpace(sceneBlendPath))
        {
            args.Add("--hub-scene");
            args.Add(sceneBlendPath);
        }

        if (!string.IsNullOrWhiteSpace(seedFbxPath))
        {
            args.Add("--hub-seed-fbx");
            args.Add(seedFbxPath);
        }

        return args;
    }

    private async Task<LiveExecutionResult> ExecuteBlenderCommandAsync(
        object payload,
        AppSettings settings,
        BlenderHeadlessContext? headlessContext,
        CancellationToken ct,
        int timeoutMs)
    {
        var headlessReady = IsBlenderHeadlessAvailable(settings);
        if (settings.PreferBlenderHeadless && headlessReady)
        {
            return await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs).ConfigureAwait(false);
        }

        var tcpResult = await SendTcpCommandAsync(settings.BlenderLivePort, payload, ct, timeoutMs).ConfigureAwait(false);
        if (tcpResult.Ok || !headlessReady)
        {
            return tcpResult;
        }

        if (tcpResult.Error.Contains("Нет подключения к порту", StringComparison.Ordinal))
        {
            return await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs).ConfigureAwait(false);
        }

        return tcpResult;
    }

    public async Task<LiveExecutionResult> ExecuteBlenderHeadlessAsync(
        object payload,
        AppSettings settings,
        BlenderHeadlessContext? headlessContext = null,
        CancellationToken ct = default,
        int timeoutMs = 120000)
    {
        var addonScript = Path.Combine(settings.ScriptsDirectory, "blender_live_addon.py");
        if (!File.Exists(settings.BlenderExePath))
        {
            return new LiveExecutionResult(false, string.Empty, $"Blender не найден по пути: {settings.BlenderExePath}");
        }

        if (!File.Exists(addonScript))
        {
            return new LiveExecutionResult(false, string.Empty, $"Скрипт Blender не найден: {addonScript}");
        }

        var tempDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Universal3DHub",
            "Headless",
            $"Cmd_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        var cmdPath = Path.Combine(tempDir, "command.json");
        var resPath = Path.Combine(tempDir, "result.json");
        try
        {
            var payloadJson = JsonSerializer.Serialize(payload, JsonOptions);
            await File.WriteAllTextAsync(cmdPath, payloadJson, Encoding.UTF8, ct).ConfigureAwait(false);

            var seedFbx = !string.IsNullOrWhiteSpace(headlessContext?.SeedFbxPath) && File.Exists(headlessContext.SeedFbxPath)
                ? headlessContext.SeedFbxPath
                : null;
            var args = BuildBlenderHeadlessArguments(
                addonScript,
                cmdPath,
                resPath,
                headlessContext?.SceneBlendPath,
                seedFbx);

            var workingDir = !string.IsNullOrWhiteSpace(settings.WorkspaceRoot) && Directory.Exists(settings.WorkspaceRoot)
                ? settings.WorkspaceRoot
                : Path.GetDirectoryName(addonScript);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(Math.Max(15000, timeoutMs));

            var procResult = await _processRunner.RunAsync(
                settings.BlenderExePath,
                args,
                workingDir,
                environmentVariables: null,
                onOutputLine: null,
                onErrorLine: null,
                timeoutCts.Token).ConfigureAwait(false);

            if (File.Exists(resPath))
            {
                var raw = await File.ReadAllTextAsync(resPath, Encoding.UTF8, ct).ConfigureAwait(false);
                var parsed = JsonSerializer.Deserialize<BridgeWireResponse>(raw, JsonOptions);
                if (parsed is not null)
                {
                    var dataJson = parsed.Data.HasValue && parsed.Data.Value.ValueKind != JsonValueKind.Null
                        ? JsonSerializer.Serialize(parsed.Data.Value, JsonOptions)
                        : null;
                    return new LiveExecutionResult(parsed.Ok, parsed.Output, parsed.Error, dataJson);
                }
            }

            if (!procResult.IsSuccess)
            {
                var detail = string.IsNullOrWhiteSpace(procResult.StandardError)
                    ? procResult.StandardOutput
                    : procResult.StandardError;
                return new LiveExecutionResult(
                    false,
                    procResult.StandardOutput,
                    $"Blender headless завершился с кодом {procResult.ExitCode}: {detail}");
            }

            return new LiveExecutionResult(false, procResult.StandardOutput, "Blender headless не записал файл результата.");
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
            catch
            {
                // Игнорируем ошибку очистки временной папки
            }
        }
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
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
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
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 60000, headlessContext);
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
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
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
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 45000, headlessContext);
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

    public static Dictionary<string, object?> BuildCaptureScenePoseHierarchyPayload(
        string? targetArmature = null,
        SkeletonType skeletonHint = SkeletonType.None)
    {
        var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["action"] = "capture_scene_pose_hierarchy"
        };

        if (!string.IsNullOrWhiteSpace(targetArmature))
        {
            var trimmed = targetArmature.Trim();
            payload["target"] = trimmed;
            payload["armatureName"] = trimmed;
        }

        if (skeletonHint != SkeletonType.None)
        {
            payload["skeletonHint"] = skeletonHint.ToString();
        }

        return payload;
    }

    public static Dictionary<string, object?> BuildApplyBakedAnimationPayload(
        BakedAnimationTrack track,
        string? targetName = null,
        bool clearRange = true)
    {
        ArgumentNullException.ThrowIfNull(track);

        var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["action"] = "apply_baked_animation",
            ["station"] = track.Station.ToString(),
            ["skeleton_type"] = track.SkeletonType.ToString(),
            ["fps"] = track.Fps,
            ["start_frame"] = track.StartFrame,
            ["end_frame"] = track.EndFrame,
            ["unit_scale_from_cm"] = track.UnitScaleFromCm,
            ["rotation_format"] = string.IsNullOrWhiteSpace(track.RotationFormat) ? "Quaternion" : track.RotationFormat,
            ["clear_range"] = clearRange,
            ["frames"] = track.Frames
        };

        if (!string.IsNullOrWhiteSpace(targetName))
        {
            payload["target"] = targetName.Trim();
        }

        return payload;
    }

    public static ScenePoseHierarchy? ParseScenePoseHierarchy(
        string? dataJson,
        NodeType defaultStation = NodeType.Blender,
        SkeletonType defaultSkeleton = SkeletonType.Genesis8Female)
    {
        if (string.IsNullOrWhiteSpace(dataJson))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(dataJson);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("hierarchy", out var nested) && nested.ValueKind == JsonValueKind.Object)
            {
                root = nested;
            }
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var rawObjectJson = root.GetRawText();
            ScenePoseHierarchy? parsed = null;
            try
            {
                parsed = JsonSerializer.Deserialize<ScenePoseHierarchy>(rawObjectJson, SolverJsonOptions);
            }
            catch
            {
                // Повтор ниже с нормализацией строковых перечислений
            }

            if (parsed is null)
            {
                var nodeDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(rawObjectJson, SolverJsonOptions)
                    ?? new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);

                var activeStation = defaultStation;
                if (TryGetStringCaseInsensitive(nodeDict, "active_station", out var stStr)
                    || TryGetStringCaseInsensitive(nodeDict, "station", out stStr))
                {
                    activeStation = ParseStationToken(stStr, defaultStation);
                }

                var skelType = defaultSkeleton;
                if (TryGetStringCaseInsensitive(nodeDict, "skeleton_type", out var skStr)
                    || TryGetStringCaseInsensitive(nodeDict, "skeletonType", out skStr))
                {
                    skelType = ParseSkeletonToken(skStr, defaultSkeleton);
                }

                parsed = new ScenePoseHierarchy
                {
                    ActiveStation = activeStation,
                    SkeletonType = skelType,
                    Archetype = TryGetStringCaseInsensitive(nodeDict, "archetype", out var archStr) && !string.IsNullOrWhiteSpace(archStr)
                        ? archStr
                        : "humanoid",
                    ArmatureName = (TryGetStringCaseInsensitive(nodeDict, "armature_name", out var armStr) || TryGetStringCaseInsensitive(nodeDict, "armatureName", out armStr))
                        ? armStr
                        : string.Empty,
                    Bones = DeserializeCollectionMember<SceneBoneNode>(nodeDict, "bones"),
                    KeyframePoses = DeserializeCollectionMember<SceneKeyframePose>(nodeDict, "keyframe_poses", "keyframePoses"),
                    PropNodes = DeserializeCollectionMember<ScenePropNode>(nodeDict, "prop_nodes", "propNodes"),
                    MorphTargets = DeserializeCollectionMember<SceneMorphTarget>(nodeDict, "morph_targets", "morphTargets")
                };
            }
            else
            {
                if (!root.TryGetProperty("active_station", out _) && !root.TryGetProperty("ActiveStation", out _))
                {
                    parsed.ActiveStation = defaultStation;
                }
                if (parsed.SkeletonType == SkeletonType.None && defaultSkeleton != SkeletonType.None)
                {
                    parsed.SkeletonType = defaultSkeleton;
                }
                if (string.IsNullOrWhiteSpace(parsed.Archetype))
                {
                    parsed.Archetype = "humanoid";
                }
            }

            return parsed;
        }
        catch
        {
            return null;
        }
    }

    public async Task<ScenePoseHierarchyCaptureResult> CaptureScenePoseHierarchyAsync(
        NodeType station,
        AppSettings settings,
        SkeletonType skeletonHint = SkeletonType.Genesis8Female,
        string? targetArmature = null,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        var payload = BuildCaptureScenePoseHierarchyPayload(targetArmature, skeletonHint);
        LiveExecutionResult exec = station switch
        {
            NodeType.DAZ => await ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 45).ConfigureAwait(false),
            NodeType.Blender => await ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 60000, headlessContext).ConfigureAwait(false),
            NodeType.Max3ds => await ExecuteMaxStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false),
            NodeType.Unreal => await ExecuteUnrealStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false),
            NodeType.Unity => await ExecuteUnityStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false),
            _ => new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает capture_scene_pose_hierarchy.")
        };

        if (!exec.Ok)
        {
            return new ScenePoseHierarchyCaptureResult(false, null, exec.Output, exec.Error, exec.DataJson);
        }

        var fallbackSkeleton = skeletonHint == SkeletonType.None ? SkeletonType.Genesis8Female : skeletonHint;
        var hierarchy = ParseScenePoseHierarchy(exec.DataJson, station, fallbackSkeleton);
        if (hierarchy is null)
        {
            return new ScenePoseHierarchyCaptureResult(
                false,
                null,
                exec.Output,
                $"Станция {station} вернула пустую или некорректную иерархию позы.",
                exec.DataJson);
        }

        return new ScenePoseHierarchyCaptureResult(true, hierarchy, exec.Output, exec.Error, exec.DataJson);
    }

    public Task<LiveExecutionResult> ApplyBakedAnimationAsync(
        NodeType station,
        BakedAnimationTrack track,
        AppSettings settings,
        string? targetName = null,
        bool clearRange = true,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        ArgumentNullException.ThrowIfNull(track);

        var payload = BuildApplyBakedAnimationPayload(track, targetName, clearRange);
        return station switch
        {
            NodeType.DAZ => ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 120),
            NodeType.Blender => ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 120000, headlessContext),
            NodeType.Max3ds => ExecuteMaxStructuredActionAsync(payload, settings, ct, timeoutMs: 120000),
            NodeType.Unreal => ExecuteUnrealStructuredActionAsync(payload, settings, ct, timeoutMs: 120000),
            NodeType.Unity => ExecuteUnityStructuredActionAsync(payload, settings, ct, timeoutMs: 120000),
            _ => Task.FromResult(new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает apply_baked_animation."))
        };
    }

    private static bool TryGetStringCaseInsensitive(
        IReadOnlyDictionary<string, JsonElement> dict,
        string key,
        out string value)
    {
        if (dict.TryGetValue(key, out var elem) && elem.ValueKind == JsonValueKind.String)
        {
            value = elem.GetString() ?? string.Empty;
            return true;
        }
        value = string.Empty;
        return false;
    }

    private static List<T> DeserializeCollectionMember<T>(
        IReadOnlyDictionary<string, JsonElement> dict,
        params string[] candidateKeys)
    {
        foreach (var key in candidateKeys)
        {
            if (dict.TryGetValue(key, out var elem) && elem.ValueKind == JsonValueKind.Array)
            {
                return JsonSerializer.Deserialize<List<T>>(elem.GetRawText(), SolverJsonOptions) ?? [];
            }
        }
        return [];
    }

    private static NodeType ParseStationToken(string raw, NodeType fallback)
    {
        if (Enum.TryParse<NodeType>(raw, ignoreCase: true, out var parsed))
        {
            return parsed;
        }
        return raw.Trim().ToLowerInvariant() switch
        {
            "daz" or "daz studio" => NodeType.DAZ,
            "blender" => NodeType.Blender,
            "max" or "3ds max" or "max3ds" => NodeType.Max3ds,
            "ue5" or "unreal" or "unreal engine" => NodeType.Unreal,
            "unity" => NodeType.Unity,
            _ => fallback
        };
    }

    private static SkeletonType ParseSkeletonToken(string raw, SkeletonType fallback)
    {
        if (Enum.TryParse<SkeletonType>(raw, ignoreCase: true, out var parsed))
        {
            return parsed;
        }
        var compact = raw.Replace(" ", string.Empty, StringComparison.Ordinal).ToLowerInvariant();
        return compact switch
        {
            "genesis8female" or "genesis8" or "g8f" => SkeletonType.Genesis8Female,
            "genesis8male" or "g8m" => SkeletonType.Genesis8Male,
            "genesis9" or "g9" => SkeletonType.Genesis9,
            "genesis3female" or "genesis3" or "g3f" => SkeletonType.Genesis3Female,
            "genesis3male" or "g3m" => SkeletonType.Genesis3Male,
            "genesis2female" or "g2f" => SkeletonType.Genesis2Female,
            "genesis2male" or "g2m" => SkeletonType.Genesis2Male,
            "genesis1" or "genesis" or "g1" => SkeletonType.Genesis1,
            "ue5mannequin" or "ue5" => SkeletonType.Ue5Mannequin,
            "unityhumanoid" or "unity" => SkeletonType.UnityHumanoid,
            "inzoibase" or "inzoi" => SkeletonType.InzoiBase,
            _ => fallback
        };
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
        var live = await InspectUnitySceneAsync(settings, ct).ConfigureAwait(false);
        var assetName = !string.IsNullOrWhiteSpace(manifest?.AssetName)
            ? manifest.AssetName
            : (string.IsNullOrWhiteSpace(fallbackAssetName) ? "Unity_Asset" : fallbackAssetName.Trim());
        var texDir = !string.IsNullOrWhiteSpace(manifest?.TexturesDir) ? manifest.TexturesDir : (fallbackTexturesDir ?? string.Empty);
        var texFiles = !string.IsNullOrWhiteSpace(texDir) && Directory.Exists(texDir)
            ? Directory.GetFiles(texDir, "*.png", SearchOption.TopDirectoryOnly).Select(Path.GetFileName).Where(n => n is not null).Cast<string>().Take(30).ToList()
            : [];

        var hasAlbedo = texFiles.Any(t => t.Contains("_Albedo", StringComparison.OrdinalIgnoreCase));
        var hasNormal = texFiles.Any(t => t.Contains("_Normal", StringComparison.OrdinalIgnoreCase));
        var hasMaskMap = texFiles.Any(t => t.Contains("_MaskMap", StringComparison.OrdinalIgnoreCase));

        var diskReport = new
        {
            assetName,
            unityProjectsDir = settings.UnityProjectsDir,
            liveConnected = live.Ok,
            liveData = live.Ok && !string.IsNullOrWhiteSpace(live.DataJson) ? JsonDocument.Parse(live.DataJson).RootElement : default,
            unityTextures = new { hasAlbedo, hasNormal, hasMaskMap, files = texFiles }
        };

        var summary = live.Ok
            ? $"{live.Output} | Unity текстуры: _Albedo={hasAlbedo}, OpenGL _Normal={hasNormal}, _MaskMap={hasMaskMap}"
            : $"Unity Live Bridge офлайн (:{settings.UnityLivePort}). Ассет [{assetName}] к выгрузке в {settings.UnityProjectsDir} (_Albedo={hasAlbedo}, _Normal={hasNormal}, _MaskMap={hasMaskMap}).";
        return new LiveExecutionResult(true, summary, string.Empty, JsonSerializer.Serialize(diskReport, JsonOptions));
    }

    private static async Task<(bool Ok, string Detail)> PingTcpBridgeAsync(int port, CancellationToken ct)
    {
        var res = await SendTcpCommandAsync(port, new { cmd = "ping" }, ct, timeoutMs: 1200).ConfigureAwait(false);
        return res.Ok
            ? (true, string.IsNullOrWhiteSpace(res.Output) ? $"Online (:{port})" : res.Output)
            : (false, $"Offline (:{port})");
    }

    private static async Task<LiveExecutionResult> SendTcpCommandAsync(
        int port,
        object payload,
        CancellationToken ct,
        int timeoutMs = 60000)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(timeoutMs);

            using var client = new TcpClient();
            await client.ConnectAsync("127.0.0.1", port, cts.Token).ConfigureAwait(false);

            await using var stream = client.GetStream();
            var requestLine = JsonSerializer.Serialize(payload) + "\n";
            var reqBytes = Encoding.UTF8.GetBytes(requestLine);
            await stream.WriteAsync(reqBytes, cts.Token).ConfigureAwait(false);
            await stream.FlushAsync(cts.Token).ConfigureAwait(false);

            using var reader = new StreamReader(stream, Encoding.UTF8);
            var responseLine = await reader.ReadLineAsync(cts.Token).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(responseLine))
            {
                return new LiveExecutionResult(false, string.Empty, $"Пустой ответ от порта {port}.");
            }

            var parsed = JsonSerializer.Deserialize<BridgeWireResponse>(responseLine, JsonOptions);
            if (parsed is null)
            {
                return new LiveExecutionResult(false, string.Empty, "Некорректный JSON от Live Bridge.");
            }

            var dataJson = parsed.Data.HasValue && parsed.Data.Value.ValueKind != JsonValueKind.Null
                ? JsonSerializer.Serialize(parsed.Data.Value, JsonOptions)
                : null;
            return new LiveExecutionResult(parsed.Ok, parsed.Output, parsed.Error, dataJson);
        }
        catch (Exception ex)
        {
            return new LiveExecutionResult(
                false,
                string.Empty,
                $"Нет подключения к порту 127.0.0.1:{port} ({ex.Message}). Убедитесь, что Live-аддон/слушатель запущен в редакторе.");
        }
    }

    private static string GetDazBridgeDir()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var dir = Path.Combine(appData, "Universal3DHub", "LiveBridge");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static (bool Ok, string Detail) CheckDazWatchStatus()
    {
        var hbPath = Path.Combine(GetDazBridgeDir(), "daz_heartbeat.txt");
        if (!File.Exists(hbPath))
        {
            return (false, "Queue / CLI (daz_live_exec.dsa)");
        }

        var age = DateTime.UtcNow - File.GetLastWriteTimeUtc(hbPath);
        return age.TotalSeconds < 30.0
            ? (true, "Live Watch активен")
            : (false, "Queue / CLI (daz_live_exec.dsa)");
    }

    private async Task<LiveExecutionResult> SendDazBridgePayloadAsync(
        object commandPayload,
        AppSettings settings,
        int timeoutSeconds,
        CancellationToken ct)
    {
        var bridgeDir = GetDazBridgeDir();
        var cmdPath = Path.Combine(bridgeDir, "daz_command.json");
        var resPath = Path.Combine(bridgeDir, "daz_result.json");
        var cmdId = Guid.NewGuid().ToString("N");

        if (File.Exists(resPath))
        {
            File.Delete(resPath);
        }

        var rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(JsonSerializer.Serialize(commandPayload)) ?? [];
        rawDict["id"] = cmdId;
        var payloadJson = JsonSerializer.Serialize(rawDict, JsonOptions);
        await File.WriteAllTextAsync(cmdPath, payloadJson, ct).ConfigureAwait(false);

        var (watchActive, _) = CheckDazWatchStatus();
        if (!watchActive)
        {
            var dazScript = Path.Combine(settings.ScriptsDirectory, "daz_live_exec.dsa");
            if (File.Exists(settings.DazExePath) && File.Exists(dazScript))
            {
                // Запускаем отвязанно (/min) через скрытый cmd, чтобы при закрытии временного лаунчера Windows не возвращала фокус окну Hub поверх DAZ
                try
                {
                    using var launcher = new System.Diagnostics.Process
                    {
                        StartInfo = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "cmd.exe",
                            Arguments = $"/c start \"\" /min \"{settings.DazExePath}\" \"{dazScript}\"",
                            WorkingDirectory = settings.WorkspaceRoot,
                            CreateNoWindow = true,
                            UseShellExecute = false
                        }
                    };
                    launcher.Start();
                }
                catch
                {
                    _ = _processRunner.LaunchGuiProcess(settings.DazExePath, [dazScript], settings.WorkspaceRoot, null, out _);
                }
            }
            else
            {
                return new LiveExecutionResult(
                    false,
                    string.Empty,
                    $"Команда записана в {cmdPath}, но DAZ Live Watch не активен. Запустите Scripts/daz_live_exec.dsa внутри DAZ Studio.");
            }
        }

        var deadline = DateTime.UtcNow.AddSeconds(Math.Max(15, timeoutSeconds));
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            if (File.Exists(resPath))
            {
                try
                {
                    var raw = await File.ReadAllTextAsync(resPath, ct).ConfigureAwait(false);
                    var parsed = JsonSerializer.Deserialize<BridgeWireResponse>(raw, JsonOptions);
                    if (parsed is not null && (string.IsNullOrEmpty(parsed.Id) || parsed.Id == cmdId))
                    {
                        var dataJson = parsed.Data.HasValue && parsed.Data.Value.ValueKind != JsonValueKind.Null
                            ? JsonSerializer.Serialize(parsed.Data.Value, JsonOptions)
                            : null;
                        return new LiveExecutionResult(parsed.Ok, parsed.Output, parsed.Error, dataJson);
                    }
                }
                catch (IOException)
                {
                    // Файл еще дописывается DAZ Studio — подождем следующую итерацию
                }
            }
            await Task.Delay(200, ct).ConfigureAwait(false);
        }

        return new LiveExecutionResult(
            false,
            string.Empty,
            $"Таймаут ожидания ответа от DAZ Studio ({timeoutSeconds} с). Запустите Scripts/daz_live_exec.dsa в открытом окне DAZ.");
    }

    private static string SanitizeToken(string raw)
    {
        var cleaned = Regex.Replace(raw.Trim(), @"[^A-Za-z0-9_\-]+", "_");
        return string.IsNullOrWhiteSpace(cleaned) ? "ModKit_Asset" : cleaned;
    }

    [GeneratedRegex(@"^[A-Za-z0-9_]+$")]
    private static partial Regex ValidSlotRegex();
}
```

### `Universal3DHub/Universal3DHub/Models/AnimationSolverModels.cs` (460 строк)

```csharp
using System.Numerics;
using System.Text.Json.Serialization;

namespace Universal3DHub.Models;

public sealed class SolverVec3
{
    [JsonPropertyName("x")]
    public float X { get; set; }

    [JsonPropertyName("y")]
    public float Y { get; set; }

    [JsonPropertyName("z")]
    public float Z { get; set; }

    public SolverVec3() { }

    public SolverVec3(float x, float y, float z)
    {
        X = Sanitize(x, 0f);
        Y = Sanitize(y, 0f);
        Z = Sanitize(z, 0f);
    }

    public Vector3 ToVector3() => new(Sanitize(X, 0f), Sanitize(Y, 0f), Sanitize(Z, 0f));

    public static SolverVec3 FromVector3(Vector3 v) => new(v.X, v.Y, v.Z);

    public static SolverVec3 Zero => new(0f, 0f, 0f);
    public static SolverVec3 One => new(1f, 1f, 1f);

    internal static float Sanitize(float value, float fallback) =>
        float.IsFinite(value) ? value : fallback;
}

public sealed class SolverQuat
{
    [JsonPropertyName("x")]
    public float X { get; set; }

    [JsonPropertyName("y")]
    public float Y { get; set; }

    [JsonPropertyName("z")]
    public float Z { get; set; }

    [JsonPropertyName("w")]
    public float W { get; set; } = 1f;

    public SolverQuat() { }

    public SolverQuat(float x, float y, float z, float w)
    {
        var q = new Quaternion(
            SolverVec3.Sanitize(x, 0f),
            SolverVec3.Sanitize(y, 0f),
            SolverVec3.Sanitize(z, 0f),
            SolverVec3.Sanitize(w, 1f));
        var lenSq = q.LengthSquared();
        q = lenSq > 1e-8f ? Quaternion.Normalize(q) : Quaternion.Identity;
        X = q.X;
        Y = q.Y;
        Z = q.Z;
        W = q.W;
    }

    public Quaternion ToQuaternion()
    {
        var q = new Quaternion(
            SolverVec3.Sanitize(X, 0f),
            SolverVec3.Sanitize(Y, 0f),
            SolverVec3.Sanitize(Z, 0f),
            SolverVec3.Sanitize(W, 1f));
        return q.LengthSquared() > 1e-8f ? Quaternion.Normalize(q) : Quaternion.Identity;
    }

    public static SolverQuat FromQuaternion(Quaternion q)
    {
        var safe = q.LengthSquared() > 1e-8f ? Quaternion.Normalize(q) : Quaternion.Identity;
        return new SolverQuat(safe.X, safe.Y, safe.Z, safe.W);
    }

    public static SolverQuat Identity => new(0f, 0f, 0f, 1f);
}

public sealed class BioTransitionRequest
{
    [JsonPropertyName("action")]
    public string Action { get; set; } = "solve_bio_transition";

    [JsonPropertyName("archetype")]
    public string Archetype { get; set; } = "humanoid";

    [JsonPropertyName("fps")]
    public int Fps { get; set; } = 30;

    [JsonPropertyName("start_frame")]
    public int StartFrame { get; set; }

    [JsonPropertyName("end_frame")]
    public int EndFrame { get; set; } = 60;

    [JsonPropertyName("easing")]
    public string Easing { get; set; } = "ease_in_out_cubic";

    [JsonPropertyName("calibrate_morphed_bone_lengths")]
    public bool CalibrateMorphedBoneLengths { get; set; } = true;

    [JsonPropertyName("spine_follow_through")]
    public SpineFollowThroughSettings SpineFollowThrough { get; set; } = new();

    [JsonPropertyName("ik_limbs")]
    public IkLimbsSettings IkLimbs { get; set; } = new();

    [JsonPropertyName("procedural_anatomy")]
    public ProceduralAnatomySettings ProceduralAnatomy { get; set; } = new();

    [JsonPropertyName("auto_jcm_morphs")]
    public AutoJcmMorphsSettings AutoJcmMorphs { get; set; } = new();

    [JsonPropertyName("procedural_physics")]
    public ProceduralPhysicsSettings ProceduralPhysics { get; set; } = new();

    [JsonPropertyName("rigid_sockets")]
    public List<RigidSocketSpec> RigidSockets { get; set; } = [];
}

public sealed class SpineFollowThroughSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("delay_frames_per_joint")]
    public double DelayFramesPerJoint { get; set; } = 2.5;
}

public sealed class IkLimbsSettings
{
    [JsonPropertyName("floor_level")]
    public double FloorLevel { get; set; }

    [JsonPropertyName("locked_effectors")]
    public List<string> LockedEffectors { get; set; } = [];

    [JsonPropertyName("custom_limbs")]
    public Dictionary<string, IkLimbChainSpec> CustomLimbs { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("effector_targets")]
    public Dictionary<string, SolverVec3> EffectorTargets { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class ProceduralAnatomySettings
{
    [JsonPropertyName("tail_wave")]
    public TailWaveSettings TailWave { get; set; } = new();

    [JsonPropertyName("wing_flap")]
    public WingFlapSettings WingFlap { get; set; } = new();
}

public sealed class TailWaveSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [JsonPropertyName("frequency_hz")]
    public double FrequencyHz { get; set; } = 1.2;

    [JsonPropertyName("amplitude_deg")]
    public double AmplitudeDeg { get; set; } = 15.0;

    [JsonPropertyName("keep_above_floor")]
    public bool KeepAboveFloor { get; set; } = true;
}

public sealed class WingFlapSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [JsonPropertyName("frequency_hz")]
    public double FrequencyHz { get; set; } = 1.5;

    [JsonPropertyName("amplitude_deg")]
    public double AmplitudeDeg { get; set; } = 35.0;

    [JsonPropertyName("feather_phase_delay")]
    public double FeatherPhaseDelay { get; set; } = 0.12;
}

public sealed class AutoJcmMorphsSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("include_clothing_meshes")]
    public bool IncludeClothingMeshes { get; set; } = true;

    [JsonPropertyName("strength_multiplier")]
    public double StrengthMultiplier { get; set; } = 1.0;
}

public sealed class ProceduralPhysicsSettings
{
    [JsonPropertyName("breathing")]
    public BreathingPhysicsSettings Breathing { get; set; } = new();

    [JsonPropertyName("pectorals")]
    public SpringDamperSettings Pectorals { get; set; } = new() { Enabled = true, Stiffness = 140.0, Damping = 9.0 };

    [JsonPropertyName("hair")]
    public ChainSpringDamperSettings Hair { get; set; } = new() { Enabled = true, Stiffness = 95.0, Damping = 6.5, ChainDelay = 0.08 };

    [JsonPropertyName("clothing")]
    public ClothingPhysicsSettings Clothing { get; set; } = new() { Enabled = true, Stiffness = 110.0, Damping = 7.5, ChainDelay = 0.1, MinInwardAngleDeg = -5.0 };

    [JsonPropertyName("jewelry_pendulums")]
    public PendulumPhysicsSettings JewelryPendulums { get; set; } = new();
}

public sealed class BreathingPhysicsSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("rate_hz")]
    public double RateHz { get; set; } = 0.25;

    [JsonPropertyName("amplitude")]
    public double Amplitude { get; set; } = 0.8;
}

public class SpringDamperSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [JsonPropertyName("stiffness")]
    public double Stiffness { get; set; } = 110.0;

    [JsonPropertyName("damping")]
    public double Damping { get; set; } = 7.5;
}

public class ChainSpringDamperSettings : SpringDamperSettings
{
    [JsonPropertyName("chain_delay")]
    public double ChainDelay { get; set; } = 0.08;
}

public sealed class ClothingPhysicsSettings : ChainSpringDamperSettings
{
    [JsonPropertyName("min_inward_angle_deg")]
    public double MinInwardAngleDeg { get; set; } = -5.0;
}

public sealed class PendulumPhysicsSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("gravity")]
    public double Gravity { get; set; } = 9.81;

    [JsonPropertyName("damping")]
    public double Damping { get; set; } = 0.92;
}

public sealed class RigidSocketSpec
{
    [JsonPropertyName("prop_node")]
    public string PropNode { get; set; } = string.Empty;

    [JsonPropertyName("attach_bone")]
    public string AttachBone { get; set; } = string.Empty;

    [JsonPropertyName("maintain_initial_offset")]
    public bool MaintainInitialOffset { get; set; } = true;
}

public sealed class ScenePoseHierarchy
{
    [JsonPropertyName("active_station")]
    public NodeType ActiveStation { get; set; } = NodeType.Blender;

    [JsonPropertyName("skeleton_type")]
    public SkeletonType SkeletonType { get; set; } = SkeletonType.Genesis8Female;

    [JsonPropertyName("archetype")]
    public string Archetype { get; set; } = "humanoid";

    [JsonPropertyName("armature_name")]
    public string ArmatureName { get; set; } = string.Empty;

    [JsonPropertyName("bones")]
    public List<SceneBoneNode> Bones { get; set; } = [];

    [JsonPropertyName("keyframe_poses")]
    public List<SceneKeyframePose> KeyframePoses { get; set; } = [];

    [JsonPropertyName("prop_nodes")]
    public List<ScenePropNode> PropNodes { get; set; } = [];

    [JsonPropertyName("morph_targets")]
    public List<SceneMorphTarget> MorphTargets { get; set; } = [];
}

public sealed class SceneBoneNode
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("parent_name")]
    public string? ParentName { get; set; }

    [JsonPropertyName("world_position")]
    public SolverVec3 WorldPosition { get; set; } = SolverVec3.Zero;

    [JsonPropertyName("world_rotation")]
    public SolverQuat WorldRotation { get; set; } = SolverQuat.Identity;

    [JsonPropertyName("local_position")]
    public SolverVec3 LocalPosition { get; set; } = SolverVec3.Zero;

    [JsonPropertyName("local_rotation")]
    public SolverQuat LocalRotation { get; set; } = SolverQuat.Identity;

    [JsonPropertyName("scale")]
    public SolverVec3 Scale { get; set; } = SolverVec3.One;

    [JsonPropertyName("calibrated_length_cm")]
    public float CalibratedLengthCm { get; set; }
}

public sealed class SceneKeyframePose
{
    [JsonPropertyName("frame")]
    public int Frame { get; set; }

    [JsonPropertyName("bones")]
    public Dictionary<string, SceneBoneTransform> Bones { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class SceneBoneTransform
{
    [JsonPropertyName("local_position")]
    public SolverVec3? LocalPosition { get; set; }

    [JsonPropertyName("local_rotation")]
    public SolverQuat LocalRotation { get; set; } = SolverQuat.Identity;

    [JsonPropertyName("world_position")]
    public SolverVec3? WorldPosition { get; set; }

    [JsonPropertyName("world_rotation")]
    public SolverQuat? WorldRotation { get; set; }
}

public sealed class ScenePropNode
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("parent_name")]
    public string? ParentName { get; set; }

    [JsonPropertyName("world_position")]
    public SolverVec3 WorldPosition { get; set; } = SolverVec3.Zero;

    [JsonPropertyName("world_rotation")]
    public SolverQuat WorldRotation { get; set; } = SolverQuat.Identity;

    [JsonPropertyName("scale")]
    public SolverVec3 Scale { get; set; } = SolverVec3.One;
}

public sealed class SceneMorphTarget
{
    [JsonPropertyName("mesh_name")]
    public string MeshName { get; set; } = string.Empty;

    [JsonPropertyName("morph_name")]
    public string MorphName { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public float Value { get; set; }

    [JsonPropertyName("is_clothing_mesh")]
    public bool IsClothingMesh { get; set; }
}

public sealed class BakedAnimationTrack
{
    [JsonPropertyName("station")]
    public NodeType Station { get; set; } = NodeType.Blender;

    [JsonPropertyName("skeleton_type")]
    public SkeletonType SkeletonType { get; set; } = SkeletonType.Genesis8Female;

    [JsonPropertyName("fps")]
    public int Fps { get; set; } = 30;

    [JsonPropertyName("start_frame")]
    public int StartFrame { get; set; }

    [JsonPropertyName("end_frame")]
    public int EndFrame { get; set; } = 60;

    [JsonPropertyName("unit_scale_from_cm")]
    public double UnitScaleFromCm { get; set; } = 1.0;

    [JsonPropertyName("rotation_format")]
    public string RotationFormat { get; set; } = "Quaternion";

    [JsonPropertyName("solve_time_ms")]
    public double SolveTimeMs { get; set; }

    [JsonPropertyName("calibrated_bone_lengths_cm")]
    public Dictionary<string, float> CalibratedBoneLengthsCm { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("warnings")]
    public List<string> Warnings { get; set; } = [];

    [JsonPropertyName("frames")]
    public List<BakedAnimationFrame> Frames { get; set; } = [];
}

public sealed class BakedAnimationFrame
{
    [JsonPropertyName("frame")]
    public int Frame { get; set; }

    [JsonPropertyName("bones")]
    public Dictionary<string, BakedBoneTransform> Bones { get; set; } = new(StringComparer.Ordinal);

    [JsonPropertyName("props")]
    public Dictionary<string, BakedBoneTransform> Props { get; set; } = new(StringComparer.Ordinal);

    [JsonPropertyName("morphs")]
    public Dictionary<string, float> Morphs { get; set; } = new(StringComparer.Ordinal);
}

public sealed class BakedBoneTransform
{
    [JsonPropertyName("local_position")]
    public SolverVec3 LocalPosition { get; set; } = SolverVec3.Zero;

    [JsonPropertyName("local_rotation")]
    public SolverQuat LocalRotation { get; set; } = SolverQuat.Identity;

    [JsonPropertyName("rotation_euler_deg")]
    public SolverVec3 RotationEulerDeg { get; set; } = SolverVec3.Zero;

    [JsonPropertyName("world_position")]
    public SolverVec3 WorldPosition { get; set; } = SolverVec3.Zero;

    [JsonPropertyName("world_rotation")]
    public SolverQuat WorldRotation { get; set; } = SolverQuat.Identity;
}
```

### `Universal3DHub/Universal3DHub/Services/AnimationSolverService.cs` (2102 строк)

```csharp
using System.Diagnostics;
using System.Numerics;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

/// <summary>
/// Thread-safe, pure-C# System.Numerics mathematical animation, bone-calibration,
/// spline-interpolation, and multi-limb analytical IK solver covering DAZ, Blender, 3ds Max, UE5, and Unity.
/// </summary>
public sealed class AnimationSolverService
{
    private readonly BoneMappingService _mappingService;

    public AnimationSolverService() : this(new BoneMappingService())
    {
    }

    public AnimationSolverService(BoneMappingService mappingService)
    {
        _mappingService = mappingService ?? throw new ArgumentNullException(nameof(mappingService));
    }

    public BakedAnimationTrack SolveTransition(
        BioTransitionRequest request,
        ScenePoseHierarchy startHierarchy,
        ScenePoseHierarchy? targetHierarchy,
        BoneMappingDocument mappingDoc)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(startHierarchy);
        ArgumentNullException.ThrowIfNull(mappingDoc);

        var sw = Stopwatch.StartNew();

        var fps = Math.Clamp(request.Fps <= 0 ? 30 : request.Fps, 1, 240);
        var startFrame = request.StartFrame;
        var endFrame = request.EndFrame < startFrame ? startFrame : request.EndFrame;
        var totalSpanFrames = Math.Max(1, endFrame - startFrame);

        var warnings = new List<string>();
        var station = startHierarchy.ActiveStation;
        var skeleton = startHierarchy.SkeletonType;

        // 1. Normalize start hierarchy & keyframe poses into canonical Z-Up cm solver space
        var canonicalNodes = NormalizeBonesToCanonical(startHierarchy.Bones, station);
        var orderedNames = BuildTopologicalOrder(canonicalNodes);

        var restParentMap = canonicalNodes.ToDictionary(k => k.Key, kv => kv.Value.ParentName, StringComparer.OrdinalIgnoreCase);
        var calibratedLengths = request.CalibrateMorphedBoneLengths
            ? CalibrateBoneLengths(canonicalNodes)
            : ExtractPreCalibratedLengths(canonicalNodes);

        var restLocalOffsets = ComputeRestLocalOffsetsCm(canonicalNodes, orderedNames);

        // 2. Build rotation/position timelines per bone (from KeyframePoses + optional targetHierarchy)
        var timelines = BuildBoneTimelines(
            canonicalNodes,
            startHierarchy,
            targetHierarchy,
            startFrame,
            endFrame,
            station);

        // 3. Resolve kinematic chains & IK limb definitions in scene bone names
        var canonicalSpineChain = ResolveSceneSpineChain(
            mappingDoc,
            skeleton,
            canonicalNodes.Keys,
            orderedNames);

        var activeIkLimbs = ResolveSceneIkLimbs(
            request,
            startHierarchy,
            mappingDoc,
            skeleton,
            canonicalNodes);

        var floorLevelCm = (float)request.IkLimbs.FloorLevel;
        var lockedEffectorTargets = ResolveLockedEffectorTargets(
            request,
            activeIkLimbs,
            canonicalNodes,
            station,
            floorLevelCm);

        // 4. Sample frames cleanly without mutating shared instance state
        var track = new BakedAnimationTrack
        {
            Station = station,
            SkeletonType = skeleton,
            Fps = fps,
            StartFrame = startFrame,
            EndFrame = endFrame,
            UnitScaleFromCm = BoneMappingService.GetStationSpace(station).ScaleFromCm,
            RotationFormat = station is NodeType.Unity or NodeType.Blender ? "Quaternion" : "EulerXYZ",
            CalibratedBoneLengthsCm = new Dictionary<string, float>(calibratedLengths, StringComparer.OrdinalIgnoreCase)
        };

        var spineIndexByBone = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < canonicalSpineChain.Count; i++)
        {
            spineIndexByBone[canonicalSpineChain[i]] = i;
        }

        // Precompute procedural node groups & rigid socket rest offsets (M_local = M_prop0 * Inverse(M_parent0))
        var anatomyChains = ResolveProceduralAnatomyNodes(mappingDoc, skeleton, canonicalNodes, restParentMap);
        var physicsNodes = ResolvePhysicsNodeGroups(mappingDoc, skeleton, canonicalNodes, restParentMap);
        var physicsSim = new ProceduralPhysicsState();
        var socketRestLocalMatrices = ComputeRigidSocketRestMatrices(
            request.RigidSockets,
            startHierarchy,
            canonicalNodes,
            mappingDoc,
            skeleton);

        var sceneMorphNames = startHierarchy.MorphTargets
            .Where(m => request.AutoJcmMorphs.IncludeClothingMeshes || !m.IsClothingMesh)
            .Select(m => m.MorphName)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var jcmRules = BoneMappingService.ResolvePoseDrivenJcmRules(mappingDoc, skeleton);
        var prevDriverWorldPos = Vector3.Zero;
        var prevDriverWorldVel = Vector3.Zero;
        var hasPrevDriver = false;
        var dtSec = 1f / fps;

        for (var frame = startFrame; frame <= endFrame; frame++)
        {
            var rawT = startFrame == endFrame ? 1f : (float)(frame - startFrame) / totalSpanFrames;
            var elapsedSec = (float)(frame - startFrame) / fps;

            var frameLocalPos = new Dictionary<string, Vector3>(canonicalNodes.Count, StringComparer.OrdinalIgnoreCase);
            var frameLocalRot = new Dictionary<string, Quaternion>(canonicalNodes.Count, StringComparer.OrdinalIgnoreCase);

            foreach (var boneName in orderedNames)
            {
                var boneRest = canonicalNodes[boneName];
                var effectiveT = rawT;

                if (request.SpineFollowThrough.Enabled
                    && spineIndexByBone.TryGetValue(boneName, out var spineIndex)
                    && spineIndex > 0)
                {
                    effectiveT = ComputeSpineDelayedNormalizedTime(
                        frame,
                        startFrame,
                        endFrame,
                        spineIndex,
                        (float)request.SpineFollowThrough.DelayFramesPerJoint);
                }

                var easedT = EvaluateEasing(request.Easing, effectiveT);

                if (timelines.TryGetValue(boneName, out var timeline))
                {
                    frameLocalRot[boneName] = InterpolateRotation(timeline.Rotations, timeline.NormalizedTimes, easedT);
                    frameLocalPos[boneName] = InterpolatePosition(timeline.LocalPositions, timeline.NormalizedTimes, easedT);
                }
                else
                {
                    frameLocalRot[boneName] = boneRest.LocalRotation;
                    frameLocalPos[boneName] = boneRest.LocalPositionCm;
                }
            }

            // Reconstruct World Transforms cleanly top-down
            RecomputeWorldTransforms(
                orderedNames,
                restParentMap,
                restLocalOffsets,
                frameLocalPos,
                frameLocalRot,
                out var frameWorldPos,
                out var frameWorldRot);

            // Solve Multi-Limb Analytical IK (0, 2, 4, 6-8 limbs)
            if (activeIkLimbs.Count > 0)
            {
                SolveMultiLimbIKInPlace(
                    activeIkLimbs,
                    lockedEffectorTargets,
                    calibratedLengths,
                    restParentMap,
                    orderedNames,
                    restLocalOffsets,
                    frameLocalPos,
                    frameLocalRot,
                    frameWorldPos,
                    frameWorldRot,
                    floorLevelCm);
            }

            // Pass 5 (T-022): Procedural Anatomy (tail_wave / naga floor guard + wing_flap)
            if (request.ProceduralAnatomy.TailWave.Enabled || request.ProceduralAnatomy.WingFlap.Enabled)
            {
                SolveProceduralAnatomyInPlace(
                    request.ProceduralAnatomy,
                    anatomyChains,
                    elapsedSec,
                    floorLevelCm,
                    orderedNames,
                    restParentMap,
                    restLocalOffsets,
                    frameLocalPos,
                    frameLocalRot,
                    frameWorldPos,
                    frameWorldRot);
            }

            // Pass 6 (T-022): Procedural Physics (breathing, pectorals, hair, clothing + min_inward_angle_deg, jewelry)
            var frameMorphs = new Dictionary<string, float>(StringComparer.Ordinal);
            var driverPos = ResolveDriverWorldPos(canonicalSpineChain, frameWorldPos, orderedNames);
            var driverAccel = ComputeDriverAcceleration(driverPos, dtSec, ref prevDriverWorldPos, ref prevDriverWorldVel, ref hasPrevDriver);

            ApplyProceduralPhysicsInPlace(
                request.ProceduralPhysics,
                physicsNodes,
                physicsSim,
                elapsedSec,
                dtSec,
                driverAccel,
                orderedNames,
                restParentMap,
                restLocalOffsets,
                frameLocalPos,
                frameLocalRot,
                frameWorldPos,
                frameWorldRot,
                frameMorphs);

            // Pass 7 (T-022): Pose-Driven JCM Morphs (body + clothing meshes)
            if (request.AutoJcmMorphs.Enabled)
            {
                SolvePoseDrivenMorphsIntoFrame(
                    request.AutoJcmMorphs,
                    jcmRules,
                    skeleton,
                    frameLocalRot,
                    sceneMorphNames,
                    startHierarchy.MorphTargets,
                    frameMorphs);
            }

            // Pass 8 (T-022): Rigid Prop Sockets
            var framePropsCanonical = SolveRigidSocketsForFrame(
                request.RigidSockets,
                socketRestLocalMatrices,
                frameWorldPos,
                frameWorldRot,
                mappingDoc,
                skeleton,
                orderedNames);

            var bakedFrame = new BakedAnimationFrame { Frame = frame };
            foreach (var boneName in orderedNames)
            {
                var canonLocalPos = frameLocalPos[boneName];
                var canonLocalRot = SafeNormalize(frameLocalRot[boneName]);
                var canonWorldPos = frameWorldPos[boneName];
                var canonWorldRot = SafeNormalize(frameWorldRot[boneName]);

                var outLocalPos = BoneMappingService.ConvertPositionCanonicalToStation(canonLocalPos, station);
                var outLocalRot = BoneMappingService.ConvertRotationCanonicalToStation(canonLocalRot, station);
                var outWorldPos = BoneMappingService.ConvertPositionCanonicalToStation(canonWorldPos, station);
                var outWorldRot = BoneMappingService.ConvertRotationCanonicalToStation(canonWorldRot, station);

                bakedFrame.Bones[boneName] = new BakedBoneTransform
                {
                    LocalPosition = SolverVec3.FromVector3(outLocalPos),
                    LocalRotation = SolverQuat.FromQuaternion(outLocalRot),
                    RotationEulerDeg = SolverVec3.FromVector3(QuaternionToEulerDeg(outLocalRot)),
                    WorldPosition = SolverVec3.FromVector3(outWorldPos),
                    WorldRotation = SolverQuat.FromQuaternion(outWorldRot)
                };
            }

            foreach (var (propName, propWorld) in framePropsCanonical)
            {
                var outPropLocalPos = BoneMappingService.ConvertPositionCanonicalToStation(propWorld.LocalPosition, station);
                var outPropLocalRot = BoneMappingService.ConvertRotationCanonicalToStation(propWorld.LocalRotation, station);
                var outPropWorldPos = BoneMappingService.ConvertPositionCanonicalToStation(propWorld.WorldPosition, station);
                var outPropWorldRot = BoneMappingService.ConvertRotationCanonicalToStation(propWorld.WorldRotation, station);

                bakedFrame.Props[propName] = new BakedBoneTransform
                {
                    LocalPosition = SolverVec3.FromVector3(outPropLocalPos),
                    LocalRotation = SolverQuat.FromQuaternion(outPropLocalRot),
                    RotationEulerDeg = SolverVec3.FromVector3(QuaternionToEulerDeg(outPropWorldRot)),
                    WorldPosition = SolverVec3.FromVector3(outPropWorldPos),
                    WorldRotation = SolverQuat.FromQuaternion(outPropWorldRot)
                };
            }

            foreach (var (morphName, morphValue) in frameMorphs)
            {
                bakedFrame.Morphs[morphName] = float.IsFinite(morphValue) ? morphValue : 0f;
            }

            track.Frames.Add(bakedFrame);
        }

        sw.Stop();
        track.SolveTimeMs = Math.Round(sw.Elapsed.TotalMilliseconds, 3);
        track.Warnings = warnings;
        return track;
    }

    public static Dictionary<string, float> CalibrateBoneLengths(ScenePoseHierarchy hierarchy)
    {
        ArgumentNullException.ThrowIfNull(hierarchy);
        var nodes = NormalizeBonesToCanonical(hierarchy.Bones, hierarchy.ActiveStation);
        return CalibrateBoneLengths(nodes);
    }

    private static Dictionary<string, float> CalibrateBoneLengths(IReadOnlyDictionary<string, CanonicalBoneState> nodes)
    {
        var lengths = new Dictionary<string, float>(nodes.Count, StringComparer.OrdinalIgnoreCase);
        var childrenByParent = new Dictionary<string, List<CanonicalBoneState>>(StringComparer.OrdinalIgnoreCase);

        foreach (var node in nodes.Values)
        {
            if (!string.IsNullOrWhiteSpace(node.ParentName) && nodes.ContainsKey(node.ParentName))
            {
                if (!childrenByParent.TryGetValue(node.ParentName, out var list))
                {
                    list = [];
                    childrenByParent[node.ParentName] = list;
                }
                list.Add(node);
            }
        }

        foreach (var node in nodes.Values)
        {
            if (childrenByParent.TryGetValue(node.Name, out var children) && children.Count > 0)
            {
                // Average or primary child bone distance in world canonical cm coordinates
                var primaryChild = children[0];
                var dist = Vector3.Distance(node.WorldPositionCm, primaryChild.WorldPositionCm);
                lengths[node.Name] = dist > 1e-4f
                    ? dist
                    : (node.PreCalibratedLengthCm > 1e-4f ? node.PreCalibratedLengthCm : 10f);
            }
            else if (node.PreCalibratedLengthCm > 1e-4f)
            {
                lengths[node.Name] = node.PreCalibratedLengthCm;
            }
            else if (!string.IsNullOrWhiteSpace(node.ParentName) && nodes.TryGetValue(node.ParentName, out var parent))
            {
                var leafFallback = Vector3.Distance(parent.WorldPositionCm, node.WorldPositionCm) * 0.5f;
                lengths[node.Name] = leafFallback > 1e-4f ? leafFallback : 5f;
            }
            else
            {
                lengths[node.Name] = 10f;
            }
        }

        return lengths;
    }

    public static float EvaluateEasing(string? easingName, float t)
    {
        var x = Math.Clamp(float.IsFinite(t) ? t : 0f, 0f, 1f);
        if (x <= 0f) return 0f;
        if (x >= 1f) return 1f;

        var key = (easingName ?? "ease_in_out_cubic").Trim().ToLowerInvariant();
        return key switch
        {
            "linear" => x,
            "ease_in_cubic" => x * x * x,
            "ease_out_cubic" => 1f - MathF.Pow(1f - x, 3f),
            "ease_in_out_back" => EvaluateEaseInOutBack(x),
            _ => x < 0.5f ? 4f * x * x * x : 1f - MathF.Pow(-2f * x + 2f, 3f) * 0.5f
        };
    }

    private static float EvaluateEaseInOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c2 = c1 * 1.525f;

        return x < 0.5f
            ? (MathF.Pow(2f * x, 2f) * ((c2 + 1f) * 2f * x - c2)) * 0.5f
            : (MathF.Pow(2f * x - 2f, 2f) * ((c2 + 1f) * (x * 2f - 2f) + c2) + 2f) * 0.5f;
    }

    public static float ComputeSpineDelayedNormalizedTime(
        int currentFrame,
        int startFrame,
        int endFrame,
        int spineJointIndex,
        float delayFramesPerJoint)
    {
        var span = endFrame - startFrame;
        if (span <= 0 || spineJointIndex <= 0 || delayFramesPerJoint <= 0f)
        {
            return span <= 0 ? 1f : Math.Clamp((float)(currentFrame - startFrame) / span, 0f, 1f);
        }

        // Cap total lag to 75% of clip length so upper chest & head still finish landing at endFrame
        var rawLag = spineJointIndex * delayFramesPerJoint;
        var lag = MathF.Min(rawLag, span * 0.75f);
        var activeWindow = MathF.Max(1f, span - lag);
        var elapsedAfterLag = (currentFrame - startFrame) - lag;

        return Math.Clamp(elapsedAfterLag / activeWindow, 0f, 1f);
    }

    public static Quaternion InterpolateRotation(
        IReadOnlyList<Quaternion> keys,
        IReadOnlyList<float> normalizedTimes,
        float t)
    {
        if (keys.Count == 0)
        {
            return Quaternion.Identity;
        }
        if (keys.Count == 1)
        {
            return SafeNormalize(keys[0]);
        }

        var clampedT = Math.Clamp(float.IsFinite(t) ? t : 0f, 0f, 1f);
        var n = keys.Count;

        // Locate segment [i, i+1]
        var seg = 0;
        for (var k = 0; k < n - 1; k++)
        {
            var tNext = k + 1 < normalizedTimes.Count ? normalizedTimes[k + 1] : (float)(k + 1) / (n - 1);
            if (clampedT <= tNext || k == n - 2)
            {
                seg = k;
                break;
            }
        }

        var t0 = seg < normalizedTimes.Count ? normalizedTimes[seg] : (float)seg / (n - 1);
        var t1 = seg + 1 < normalizedTimes.Count ? normalizedTimes[seg + 1] : (float)(seg + 1) / (n - 1);
        var segLen = t1 - t0;
        var localT = segLen > 1e-6f ? Math.Clamp((clampedT - t0) / segLen, 0f, 1f) : 0f;

        var q0 = SafeNormalize(keys[seg]);
        var q1 = EnsureSameHemisphere(q0, SafeNormalize(keys[seg + 1]));

        if (n == 2)
        {
            return SafeNormalize(Quaternion.Slerp(q0, q1, localT));
        }

        // 3+ keyframes: Shoemake Cubic Quaternion Spline (Squad)
        var qPrev = seg > 0 ? EnsureSameHemisphere(q0, SafeNormalize(keys[seg - 1])) : q0;
        var qNext = seg + 2 < n ? EnsureSameHemisphere(q1, SafeNormalize(keys[seg + 2])) : q1;

        var s0 = ComputeSquadTangent(qPrev, q0, q1);
        var s1 = ComputeSquadTangent(q0, q1, qNext);

        var a = SafeNormalize(Quaternion.Slerp(q0, q1, localT));
        var b = SafeNormalize(Quaternion.Slerp(s0, EnsureSameHemisphere(s0, s1), localT));
        return SafeNormalize(Quaternion.Slerp(a, EnsureSameHemisphere(a, b), 2f * localT * (1f - localT)));
    }

    public static Vector3 InterpolatePosition(
        IReadOnlyList<Vector3> keys,
        IReadOnlyList<float> normalizedTimes,
        float t)
    {
        if (keys.Count == 0) return Vector3.Zero;
        if (keys.Count == 1) return keys[0];

        var clampedT = Math.Clamp(float.IsFinite(t) ? t : 0f, 0f, 1f);
        var n = keys.Count;
        var seg = 0;
        for (var k = 0; k < n - 1; k++)
        {
            var tNext = k + 1 < normalizedTimes.Count ? normalizedTimes[k + 1] : (float)(k + 1) / (n - 1);
            if (clampedT <= tNext || k == n - 2)
            {
                seg = k;
                break;
            }
        }

        var t0 = seg < normalizedTimes.Count ? normalizedTimes[seg] : (float)seg / (n - 1);
        var t1 = seg + 1 < normalizedTimes.Count ? normalizedTimes[seg + 1] : (float)(seg + 1) / (n - 1);
        var segLen = t1 - t0;
        var localT = segLen > 1e-6f ? Math.Clamp((clampedT - t0) / segLen, 0f, 1f) : 0f;

        if (n == 2)
        {
            return Vector3.Lerp(keys[seg], keys[seg + 1], localT);
        }

        // Catmull-Rom smooth position curve for 3+ keyframes
        var pPrev = seg > 0 ? keys[seg - 1] : keys[seg];
        var p0 = keys[seg];
        var p1 = keys[seg + 1];
        var pNext = seg + 2 < n ? keys[seg + 2] : keys[seg + 1];

        var t2 = localT * localT;
        var t3 = t2 * localT;

        return 0.5f * (
            (2f * p0) +
            (-pPrev + p1) * localT +
            (2f * pPrev - 5f * p0 + 4f * p1 - pNext) * t2 +
            (-pPrev + 3f * p0 - 3f * p1 + pNext) * t3);
    }

    /// <summary>
    /// Analytical Law-of-Cosines Two-Bone IK solver with Pole Vector orientation and stretch clamping.
    /// Zero allocation, finite-safe across all degenerate distances.
    /// </summary>
    public static TwoBoneIkResult SolveTwoBoneAnalyticalIK(
        Vector3 rootWorldPos,
        Vector3 currentMidWorldPos,
        Vector3 currentEffectorWorldPos,
        Vector3 targetEffectorWorldPos,
        float upperLengthCm,
        float lowerLengthCm,
        Vector3 poleHintDirection)
    {
        var l1 = MathF.Max(0.01f, float.IsFinite(upperLengthCm) ? upperLengthCm : Vector3.Distance(rootWorldPos, currentMidWorldPos));
        var l2 = MathF.Max(0.01f, float.IsFinite(lowerLengthCm) ? lowerLengthCm : Vector3.Distance(currentMidWorldPos, currentEffectorWorldPos));

        var toTarget = targetEffectorWorldPos - rootWorldPos;
        var rawDist = toTarget.Length();
        var dir = rawDist > 1e-5f ? toTarget / rawDist : new Vector3(0f, 0f, -1f);

        var minReach = MathF.Abs(l1 - l2) + 0.01f;
        var maxReach = (l1 + l2) - 0.01f;
        var clampedDist = maxReach > minReach ? Math.Clamp(rawDist, minReach, maxReach) : l1;

        var cosAngle = Math.Clamp((l1 * l1 + clampedDist * clampedDist - l2 * l2) / (2f * l1 * clampedDist), -1f, 1f);
        var angle = MathF.Acos(cosAngle);

        var pole = poleHintDirection.LengthSquared() > 1e-6f
            ? Vector3.Normalize(poleHintDirection)
            : new Vector3(0f, -1f, 0f);

        // Project pole orthogonal to limb axis
        var bendDir = pole - dir * Vector3.Dot(pole, dir);
        if (bendDir.LengthSquared() < 1e-6f)
        {
            var fallback = MathF.Abs(dir.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX;
            bendDir = Vector3.Cross(dir, fallback);
        }
        bendDir = Vector3.Normalize(bendDir);

        var solvedMidWorld = rootWorldPos + l1 * (MathF.Cos(angle) * dir + MathF.Sin(angle) * bendDir);
        var solvedEffectorWorld = rootWorldPos + clampedDist * dir;

        var origUpperDir = NormalizeOrDefault(currentMidWorldPos - rootWorldPos, -Vector3.UnitZ);
        var newUpperDir = NormalizeOrDefault(solvedMidWorld - rootWorldPos, origUpperDir);
        var upperDeltaWorld = RotationBetweenVectors(origUpperDir, newUpperDir);

        var origLowerDir = NormalizeOrDefault(currentEffectorWorldPos - currentMidWorldPos, -Vector3.UnitZ);
        var rotatedLowerDir = NormalizeOrDefault(Vector3.Transform(origLowerDir, upperDeltaWorld), origLowerDir);
        var newLowerDir = NormalizeOrDefault(solvedEffectorWorld - solvedMidWorld, rotatedLowerDir);
        var lowerDeltaWorld = RotationBetweenVectors(rotatedLowerDir, newLowerDir);

        return new TwoBoneIkResult(
            solvedMidWorld,
            solvedEffectorWorld,
            SafeNormalize(upperDeltaWorld),
            SafeNormalize(lowerDeltaWorld),
            l1,
            l2);
    }

    public static IReadOnlyDictionary<string, TwoBoneIkResult> SolveMultiLimbIK(
        IReadOnlyDictionary<string, IkLimbChainSpec> limbChains,
        IReadOnlyDictionary<string, Vector3> effectorTargetsWorldCm,
        ScenePoseHierarchy hierarchy,
        IReadOnlyDictionary<string, float> calibratedLengthsCm,
        float floorLevelCm = 0f)
    {
        ArgumentNullException.ThrowIfNull(limbChains);
        ArgumentNullException.ThrowIfNull(effectorTargetsWorldCm);
        ArgumentNullException.ThrowIfNull(hierarchy);
        ArgumentNullException.ThrowIfNull(calibratedLengthsCm);

        var results = new Dictionary<string, TwoBoneIkResult>(StringComparer.OrdinalIgnoreCase);
        if (limbChains.Count == 0)
        {
            return results;
        }

        var canonicalNodes = NormalizeBonesToCanonical(hierarchy.Bones, hierarchy.ActiveStation);
        foreach (var (limbName, spec) in limbChains)
        {
            if (!canonicalNodes.TryGetValue(spec.Root, out var rootNode)
                || !canonicalNodes.TryGetValue(spec.Mid, out var midNode)
                || !canonicalNodes.TryGetValue(spec.Effector, out var effNode))
            {
                continue;
            }

            var targetPos = effectorTargetsWorldCm.TryGetValue(limbName, out var explicitTarget)
                ? explicitTarget
                : effNode.WorldPositionCm;

            if (targetPos.Z < floorLevelCm)
            {
                targetPos.Z = floorLevelCm;
            }

            var l1 = calibratedLengthsCm.TryGetValue(spec.Root, out var cal1)
                ? cal1
                : Vector3.Distance(rootNode.WorldPositionCm, midNode.WorldPositionCm);
            var l2 = calibratedLengthsCm.TryGetValue(spec.Mid, out var cal2)
                ? cal2
                : Vector3.Distance(midNode.WorldPositionCm, effNode.WorldPositionCm);

            var poleDir = ParsePoleHintVector(spec.PoleAxisHint);
            results[limbName] = SolveTwoBoneAnalyticalIK(
                rootNode.WorldPositionCm,
                midNode.WorldPositionCm,
                effNode.WorldPositionCm,
                targetPos,
                l1,
                l2,
                poleDir);
        }

        return results;
    }

    private void SolveMultiLimbIKInPlace(
        IReadOnlyDictionary<string, IkLimbChainSpec> activeLimbs,
        IReadOnlyDictionary<string, Vector3> lockedTargets,
        IReadOnlyDictionary<string, float> calibratedLengths,
        IReadOnlyDictionary<string, string?> parentMap,
        IReadOnlyList<string> orderedNames,
        IReadOnlyDictionary<string, Vector3> restLocalOffsets,
        Dictionary<string, Vector3> frameLocalPos,
        Dictionary<string, Quaternion> frameLocalRot,
        Dictionary<string, Vector3> frameWorldPos,
        Dictionary<string, Quaternion> frameWorldRot,
        float floorLevelCm)
    {
        var anyModified = false;

        foreach (var (limbKey, limbSpec) in activeLimbs)
        {
            if (!frameWorldPos.ContainsKey(limbSpec.Root)
                || !frameWorldPos.ContainsKey(limbSpec.Mid)
                || !frameWorldPos.ContainsKey(limbSpec.Effector))
            {
                continue;
            }

            var rootPos = frameWorldPos[limbSpec.Root];
            var midPos = frameWorldPos[limbSpec.Mid];
            var effPos = frameWorldPos[limbSpec.Effector];

            var hasLockedTarget = lockedTargets.TryGetValue(limbKey, out var targetPos);
            if (!hasLockedTarget)
            {
                if (effPos.Z >= floorLevelCm)
                {
                    continue;
                }
                targetPos = new Vector3(effPos.X, effPos.Y, floorLevelCm);
            }
            else if (targetPos.Z < floorLevelCm)
            {
                targetPos.Z = floorLevelCm;
            }

            var l1 = calibratedLengths.TryGetValue(limbSpec.Root, out var c1) ? c1 : Vector3.Distance(rootPos, midPos);
            var l2 = calibratedLengths.TryGetValue(limbSpec.Mid, out var c2) ? c2 : Vector3.Distance(midPos, effPos);

            var rootParentWorldRot = GetParentWorldRotation(limbSpec.Root, parentMap, frameWorldRot);
            var poleLocalDir = ParsePoleHintVector(limbSpec.PoleAxisHint);
            var poleWorldDir = NormalizeOrDefault(Vector3.Transform(poleLocalDir, frameWorldRot[limbSpec.Root]), poleLocalDir);

            var ik = SolveTwoBoneAnalyticalIK(rootPos, midPos, effPos, targetPos, l1, l2, poleWorldDir);

            // Apply world deltas back into local parent-relative bone rotations cleanly
            var newRootWorldRot = SafeNormalize(ik.UpperWorldRotationDelta * frameWorldRot[limbSpec.Root]);
            frameLocalRot[limbSpec.Root] = SafeNormalize(Quaternion.Inverse(rootParentWorldRot) * newRootWorldRot);

            var midOldWorldRotAfterUpper = SafeNormalize(ik.UpperWorldRotationDelta * frameWorldRot[limbSpec.Mid]);
            var newMidWorldRot = SafeNormalize(ik.LowerWorldRotationDelta * midOldWorldRotAfterUpper);
            frameLocalRot[limbSpec.Mid] = SafeNormalize(Quaternion.Inverse(newRootWorldRot) * newMidWorldRot);

            anyModified = true;
        }

        if (anyModified)
        {
            RecomputeWorldTransforms(
                orderedNames,
                parentMap,
                restLocalOffsets,
                frameLocalPos,
                frameLocalRot,
                out var updatedPos,
                out var updatedRot);

            foreach (var name in orderedNames)
            {
                frameWorldPos[name] = updatedPos[name];
                frameWorldRot[name] = updatedRot[name];
            }
        }
    }

    private static Quaternion GetParentWorldRotation(
        string boneName,
        IReadOnlyDictionary<string, string?> parentMap,
        IReadOnlyDictionary<string, Quaternion> frameWorldRot)
    {
        if (parentMap.TryGetValue(boneName, out var parentName)
            && !string.IsNullOrWhiteSpace(parentName)
            && frameWorldRot.TryGetValue(parentName, out var pRot))
        {
            return pRot;
        }
        return Quaternion.Identity;
    }

    private static Dictionary<string, CanonicalBoneState> NormalizeBonesToCanonical(
        IEnumerable<SceneBoneNode> bones,
        NodeType station)
    {
        var result = new Dictionary<string, CanonicalBoneState>(StringComparer.OrdinalIgnoreCase);
        foreach (var b in bones)
        {
            if (string.IsNullOrWhiteSpace(b.Name))
            {
                continue;
            }

            var worldPos = BoneMappingService.ConvertPositionStationToCanonical(b.WorldPosition.ToVector3(), station);
            var worldRot = BoneMappingService.ConvertRotationStationToCanonical(b.WorldRotation.ToQuaternion(), station);
            var localPos = BoneMappingService.ConvertPositionStationToCanonical(b.LocalPosition.ToVector3(), station);
            var localRot = BoneMappingService.ConvertRotationStationToCanonical(b.LocalRotation.ToQuaternion(), station);
            var scale = b.Scale.ToVector3();
            var unitScale = (float)BoneMappingService.GetStationSpace(station).ScaleFromCm;
            var preLenCm = unitScale > 1e-6f ? b.CalibratedLengthCm / unitScale : b.CalibratedLengthCm;

            result[b.Name] = new CanonicalBoneState(
                b.Name,
                b.ParentName,
                worldPos,
                worldRot,
                localPos,
                localRot,
                scale,
                float.IsFinite(preLenCm) ? preLenCm : 0f);
        }
        return result;
    }

    private static Dictionary<string, float> ExtractPreCalibratedLengths(IReadOnlyDictionary<string, CanonicalBoneState> nodes)
    {
        var result = new Dictionary<string, float>(nodes.Count, StringComparer.OrdinalIgnoreCase);
        var fallback = CalibrateBoneLengths(nodes);
        foreach (var (name, node) in nodes)
        {
            result[name] = node.PreCalibratedLengthCm > 1e-4f
                ? node.PreCalibratedLengthCm
                : fallback[name];
        }
        return result;
    }

    private static List<string> BuildTopologicalOrder(IReadOnlyDictionary<string, CanonicalBoneState> nodes)
    {
        var ordered = new List<string>(nodes.Count);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Visit(string name)
        {
            if (!visited.Add(name))
            {
                return;
            }
            if (nodes.TryGetValue(name, out var node)
                && !string.IsNullOrWhiteSpace(node.ParentName)
                && nodes.ContainsKey(node.ParentName))
            {
                Visit(node.ParentName);
            }
            ordered.Add(name);
        }

        foreach (var name in nodes.Keys)
        {
            Visit(name);
        }

        return ordered;
    }

    private static Dictionary<string, Vector3> ComputeRestLocalOffsetsCm(
        IReadOnlyDictionary<string, CanonicalBoneState> nodes,
        IReadOnlyList<string> orderedNames)
    {
        var offsets = new Dictionary<string, Vector3>(nodes.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var name in orderedNames)
        {
            var node = nodes[name];
            if (!string.IsNullOrWhiteSpace(node.ParentName) && nodes.TryGetValue(node.ParentName, out var parent))
            {
                var worldDelta = node.WorldPositionCm - parent.WorldPositionCm;
                if (worldDelta.LengthSquared() > 1e-7f)
                {
                    offsets[name] = Vector3.Transform(worldDelta, Quaternion.Inverse(parent.WorldRotation));
                }
                else
                {
                    offsets[name] = node.LocalPositionCm;
                }
            }
            else
            {
                offsets[name] = node.WorldPositionCm;
            }
        }
        return offsets;
    }

    private static void RecomputeWorldTransforms(
        IReadOnlyList<string> orderedNames,
        IReadOnlyDictionary<string, string?> parentMap,
        IReadOnlyDictionary<string, Vector3> restLocalOffsets,
        IReadOnlyDictionary<string, Vector3> frameLocalPos,
        IReadOnlyDictionary<string, Quaternion> frameLocalRot,
        out Dictionary<string, Vector3> worldPos,
        out Dictionary<string, Quaternion> worldRot)
    {
        worldPos = new Dictionary<string, Vector3>(orderedNames.Count, StringComparer.OrdinalIgnoreCase);
        worldRot = new Dictionary<string, Quaternion>(orderedNames.Count, StringComparer.OrdinalIgnoreCase);

        foreach (var name in orderedNames)
        {
            var localRot = SafeNormalize(frameLocalRot[name]);
            var localPos = frameLocalPos[name];

            if (parentMap.TryGetValue(name, out var parentName)
                && !string.IsNullOrWhiteSpace(parentName)
                && worldPos.TryGetValue(parentName, out var pWorldPos)
                && worldRot.TryGetValue(parentName, out var pWorldRot))
            {
                var offset = restLocalOffsets.TryGetValue(name, out var off) && off.LengthSquared() > 1e-7f
                    ? off
                    : localPos;

                worldPos[name] = pWorldPos + Vector3.Transform(offset, pWorldRot);
                worldRot[name] = SafeNormalize(pWorldRot * localRot);
            }
            else
            {
                worldPos[name] = localPos != Vector3.Zero ? localPos : restLocalOffsets.GetValueOrDefault(name);
                worldRot[name] = localRot;
            }
        }
    }

    private static Dictionary<string, BoneTimeline> BuildBoneTimelines(
        IReadOnlyDictionary<string, CanonicalBoneState> startNodes,
        ScenePoseHierarchy startHierarchy,
        ScenePoseHierarchy? targetHierarchy,
        int startFrame,
        int endFrame,
        NodeType station)
    {
        var timelines = new Dictionary<string, BoneTimeline>(startNodes.Count, StringComparer.OrdinalIgnoreCase);
        var span = Math.Max(1, endFrame - startFrame);

        if (startHierarchy.KeyframePoses.Count >= 2)
        {
            var sortedKeys = startHierarchy.KeyframePoses.OrderBy(k => k.Frame).ToList();
            var keyMin = sortedKeys[0].Frame;
            var keyMax = sortedKeys[^1].Frame;
            var keySpan = Math.Max(1, keyMax - keyMin);

            foreach (var (name, node) in startNodes)
            {
                var rots = new List<Quaternion>(sortedKeys.Count);
                var poss = new List<Vector3>(sortedKeys.Count);
                var times = new List<float>(sortedKeys.Count);

                foreach (var kf in sortedKeys)
                {
                    times.Add(Math.Clamp((float)(kf.Frame - keyMin) / keySpan, 0f, 1f));
                    if (kf.Bones.TryGetValue(name, out var xf))
                    {
                        var lRot = BoneMappingService.ConvertRotationStationToCanonical(xf.LocalRotation.ToQuaternion(), station);
                        Vector3 lPos;
                        if (xf.LocalPosition is not null)
                        {
                            lPos = BoneMappingService.ConvertPositionStationToCanonical(xf.LocalPosition.ToVector3(), station);
                        }
                        else if (xf.WorldPosition is not null && string.IsNullOrWhiteSpace(node.ParentName))
                        {
                            lPos = BoneMappingService.ConvertPositionStationToCanonical(xf.WorldPosition.ToVector3(), station);
                        }
                        else
                        {
                            lPos = string.IsNullOrWhiteSpace(node.ParentName) && node.LocalPositionCm == Vector3.Zero
                                ? node.WorldPositionCm
                                : node.LocalPositionCm;
                        }
                        rots.Add(lRot);
                        poss.Add(lPos);
                    }
                    else
                    {
                        rots.Add(node.LocalRotation);
                        poss.Add(string.IsNullOrWhiteSpace(node.ParentName) && node.LocalPositionCm == Vector3.Zero
                            ? node.WorldPositionCm
                            : node.LocalPositionCm);
                    }
                }

                timelines[name] = new BoneTimeline(rots, poss, times);
            }
            return timelines;
        }

        var targetNodes = targetHierarchy is not null
            ? NormalizeBonesToCanonical(targetHierarchy.Bones, targetHierarchy.ActiveStation)
            : null;

        foreach (var (name, sNode) in startNodes)
        {
            var startPos = string.IsNullOrWhiteSpace(sNode.ParentName) && sNode.LocalPositionCm == Vector3.Zero
                ? sNode.WorldPositionCm
                : sNode.LocalPositionCm;

            var eNode = targetNodes is not null && targetNodes.TryGetValue(name, out var foundTarget)
                ? foundTarget
                : sNode;

            var endPos = string.IsNullOrWhiteSpace(sNode.ParentName)
                ? (eNode.LocalPositionCm == Vector3.Zero ? eNode.WorldPositionCm : eNode.LocalPositionCm)
                : startPos;

            // Single-pose explicit keyframe at keyframePoses[0] acts as end target when provided
            if (targetNodes is null && startHierarchy.KeyframePoses.Count == 1
                && startHierarchy.KeyframePoses[0].Bones.TryGetValue(name, out var kfEnd))
            {
                var kfRot = BoneMappingService.ConvertRotationStationToCanonical(kfEnd.LocalRotation.ToQuaternion(), station);
                Vector3 kfPos;
                if (kfEnd.LocalPosition is not null)
                {
                    kfPos = BoneMappingService.ConvertPositionStationToCanonical(kfEnd.LocalPosition.ToVector3(), station);
                }
                else if (kfEnd.WorldPosition is not null && string.IsNullOrWhiteSpace(sNode.ParentName))
                {
                    kfPos = BoneMappingService.ConvertPositionStationToCanonical(kfEnd.WorldPosition.ToVector3(), station);
                }
                else
                {
                    kfPos = startPos;
                }

                timelines[name] = new BoneTimeline(
                    [sNode.LocalRotation, kfRot],
                    [startPos, kfPos],
                    [0f, 1f]);
                continue;
            }

            timelines[name] = new BoneTimeline(
                [sNode.LocalRotation, eNode.LocalRotation],
                [startPos, endPos],
                [0f, 1f]);
        }

        _ = span;
        return timelines;
    }

    private List<string> ResolveSceneSpineChain(
        BoneMappingDocument doc,
        SkeletonType skeleton,
        IEnumerable<string> sceneBoneNames,
        IReadOnlyList<string> orderedNames)
    {
        var sceneSet = new HashSet<string>(sceneBoneNames, StringComparer.OrdinalIgnoreCase);
        var spec = BoneMappingService.ResolveKinematicChains(doc, skeleton);
        var result = new List<string>();

        foreach (var specBone in spec.SpineChain)
        {
            if (sceneSet.Contains(specBone))
            {
                result.Add(specBone);
                continue;
            }
            var mapped = _mappingService.MapBoneCanonicalToStation(doc, specBone, skeleton);
            if (!string.IsNullOrWhiteSpace(mapped) && sceneSet.Contains(mapped))
            {
                result.Add(mapped);
            }
        }

        if (result.Count > 0)
        {
            return result;
        }

        // Heuristic fallback for custom creatures: pick bones containing spine/abdomen/chest/neck/head in hierarchy order
        foreach (var bone in orderedNames)
        {
            if (bone.Contains("pelvis", StringComparison.OrdinalIgnoreCase)
                || bone.Contains("hip", StringComparison.OrdinalIgnoreCase)
                || bone.Contains("spine", StringComparison.OrdinalIgnoreCase)
                || bone.Contains("abdomen", StringComparison.OrdinalIgnoreCase)
                || bone.Contains("chest", StringComparison.OrdinalIgnoreCase)
                || bone.Contains("neck", StringComparison.OrdinalIgnoreCase)
                || bone.Equals("head", StringComparison.OrdinalIgnoreCase))
            {
                result.Add(bone);
            }
        }

        return result;
    }

    private static Dictionary<string, IkLimbChainSpec> ResolveSceneIkLimbs(
        BioTransitionRequest request,
        ScenePoseHierarchy hierarchy,
        BoneMappingDocument doc,
        SkeletonType skeleton,
        IReadOnlyDictionary<string, CanonicalBoneState> sceneNodes)
    {
        var resolved = new Dictionary<string, IkLimbChainSpec>(StringComparer.OrdinalIgnoreCase);
        var archetype = (!string.IsNullOrWhiteSpace(request.Archetype) ? request.Archetype : hierarchy.Archetype)
            .Trim()
            .ToLowerInvariant();

        // Serpent / Naga archetype strictly has 0 IK limbs unless custom_limbs explicitly injected
        if (archetype is "naga" or "serpent" or "snake" or "lamia" && request.IkLimbs.CustomLimbs.Count == 0)
        {
            return resolved;
        }

        if (request.IkLimbs.CustomLimbs.Count > 0)
        {
            foreach (var (k, v) in request.IkLimbs.CustomLimbs)
            {
                if (sceneNodes.ContainsKey(v.Root) && sceneNodes.ContainsKey(v.Mid) && sceneNodes.ContainsKey(v.Effector))
                {
                    resolved[k] = v;
                }
            }
            return resolved;
        }

        var presetKey = archetype switch
        {
            "quadruped" => "quadruped",
            "centaur" => "centaur",
            "arachnid" or "spider" => "arachnid",
            _ => "humanoid"
        };

        var rootChains = doc.KinematicChains;
        if (rootChains.ArchetypeLimbPresets.TryGetValue(presetKey, out var archetypeDict))
        {
            foreach (var (limbKey, spec) in archetypeDict)
            {
                if (sceneNodes.ContainsKey(spec.Root) && sceneNodes.ContainsKey(spec.Mid) && sceneNodes.ContainsKey(spec.Effector))
                {
                    resolved[limbKey] = spec;
                }
            }
        }

        if (resolved.Count == 0)
        {
            var skelChains = BoneMappingService.ResolveKinematicChains(doc, skeleton);
            foreach (var (limbKey, spec) in skelChains.IkLimbs)
            {
                if (sceneNodes.ContainsKey(spec.Root) && sceneNodes.ContainsKey(spec.Mid) && sceneNodes.ContainsKey(spec.Effector))
                {
                    resolved[limbKey] = spec;
                }
            }
        }

        return resolved;
    }

    private static Dictionary<string, Vector3> ResolveLockedEffectorTargets(
        BioTransitionRequest request,
        IReadOnlyDictionary<string, IkLimbChainSpec> activeLimbs,
        IReadOnlyDictionary<string, CanonicalBoneState> startNodes,
        NodeType station,
        float floorLevelCm)
    {
        var targets = new Dictionary<string, Vector3>(StringComparer.OrdinalIgnoreCase);

        foreach (var (limbKey, targetVec) in request.IkLimbs.EffectorTargets)
        {
            if (activeLimbs.ContainsKey(limbKey))
            {
                var pos = BoneMappingService.ConvertPositionStationToCanonical(targetVec.ToVector3(), station);
                pos.Z = MathF.Max(pos.Z, floorLevelCm);
                targets[limbKey] = pos;
            }
        }

        foreach (var lockedName in request.IkLimbs.LockedEffectors)
        {
            if (!targets.ContainsKey(lockedName)
                && activeLimbs.TryGetValue(lockedName, out var limbSpec)
                && startNodes.TryGetValue(limbSpec.Effector, out var effNode))
            {
                var lockedPos = effNode.WorldPositionCm;
                lockedPos.Z = MathF.Max(lockedPos.Z, floorLevelCm);
                targets[lockedName] = lockedPos;
            }
        }

        return targets;
    }

    private static Vector3 ParsePoleHintVector(string? hint) => (hint ?? "-Y").Trim().ToUpperInvariant() switch
    {
        "+X" => Vector3.UnitX,
        "-X" => -Vector3.UnitX,
        "+Y" => Vector3.UnitY,
        "-Y" => -Vector3.UnitY,
        "+Z" => Vector3.UnitZ,
        "-Z" => -Vector3.UnitZ,
        _ => -Vector3.UnitY
    };

    private static Quaternion ComputeSquadTangent(Quaternion qPrev, Quaternion qCurr, Quaternion qNext)
    {
        var invCurr = Quaternion.Conjugate(qCurr);
        var logPrev = QuatLog(SafeNormalize(invCurr * qPrev));
        var logNext = QuatLog(SafeNormalize(invCurr * qNext));
        var sum = new Quaternion(
            -0.25f * (logPrev.X + logNext.X),
            -0.25f * (logPrev.Y + logNext.Y),
            -0.25f * (logPrev.Z + logNext.Z),
            0f);
        return SafeNormalize(qCurr * QuatExp(sum));
    }

    private static Quaternion QuatLog(Quaternion q)
    {
        var vLen = MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z);
        if (vLen < 1e-6f)
        {
            return new Quaternion(q.X, q.Y, q.Z, 0f);
        }
        var halfAngle = MathF.Atan2(vLen, Math.Clamp(q.W, -1f, 1f));
        var scale = halfAngle / vLen;
        return new Quaternion(q.X * scale, q.Y * scale, q.Z * scale, 0f);
    }

    private static Quaternion QuatExp(Quaternion q)
    {
        var vLen = MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z);
        var sinc = vLen < 1e-6f ? 1f : MathF.Sin(vLen) / vLen;
        return SafeNormalize(new Quaternion(q.X * sinc, q.Y * sinc, q.Z * sinc, MathF.Cos(vLen)));
    }

    private static Quaternion EnsureSameHemisphere(Quaternion reference, Quaternion target) =>
        Quaternion.Dot(reference, target) < 0f
            ? new Quaternion(-target.X, -target.Y, -target.Z, -target.W)
            : target;

    private static Quaternion SafeNormalize(Quaternion q)
    {
        var lenSq = q.LengthSquared();
        if (!float.IsFinite(lenSq) || lenSq <= 1e-8f)
        {
            return Quaternion.Identity;
        }
        return Quaternion.Normalize(q);
    }

    private static Vector3 NormalizeOrDefault(Vector3 v, Vector3 fallback)
    {
        var lenSq = v.LengthSquared();
        return float.IsFinite(lenSq) && lenSq > 1e-8f ? Vector3.Normalize(v) : fallback;
    }

    private static Quaternion RotationBetweenVectors(Vector3 from, Vector3 to)
    {
        var u = NormalizeOrDefault(from, Vector3.UnitZ);
        var v = NormalizeOrDefault(to, u);
        var dot = Math.Clamp(Vector3.Dot(u, v), -1f, 1f);

        if (dot > 0.99999f)
        {
            return Quaternion.Identity;
        }

        if (dot < -0.99999f)
        {
            var ortho = Vector3.Cross(MathF.Abs(u.X) < 0.8f ? Vector3.UnitX : Vector3.UnitY, u);
            return SafeNormalize(Quaternion.CreateFromAxisAngle(NormalizeOrDefault(ortho, Vector3.UnitZ), MathF.PI));
        }

        var cross = Vector3.Cross(u, v);
        return SafeNormalize(new Quaternion(cross.X, cross.Y, cross.Z, 1f + dot));
    }

    public static Vector3 QuaternionToEulerDeg(Quaternion q)
    {
        var n = SafeNormalize(q);
        const float radToDeg = 180f / MathF.PI;

        // Roll (X)
        var sinrCosp = 2f * (n.W * n.X + n.Y * n.Z);
        var cosrCosp = 1f - 2f * (n.X * n.X + n.Y * n.Y);
        var rollX = MathF.Atan2(sinrCosp, cosrCosp) * radToDeg;

        // Pitch (Y)
        var sinp = 2f * (n.W * n.Y - n.Z * n.X);
        var pitchY = MathF.Abs(sinp) >= 1f
            ? MathF.CopySign(90f, sinp)
            : MathF.Asin(sinp) * radToDeg;

        // Yaw (Z)
        var sinyCosp = 2f * (n.W * n.Z + n.X * n.Y);
        var cosyCosp = 1f - 2f * (n.Y * n.Y + n.Z * n.Z);
        var yawZ = MathF.Atan2(sinyCosp, cosyCosp) * radToDeg;

        return new Vector3(
            float.IsFinite(rollX) ? rollX : 0f,
            float.IsFinite(pitchY) ? pitchY : 0f,
            float.IsFinite(yawZ) ? yawZ : 0f);
    }

    public static float EvaluateSmoothStepJcm(double angleDeg, double minAngleDeg, double maxAngleDeg)
    {
        if (!double.IsFinite(angleDeg) || !double.IsFinite(minAngleDeg) || !double.IsFinite(maxAngleDeg))
        {
            return 0f;
        }

        var span = maxAngleDeg - minAngleDeg;
        if (Math.Abs(span) < 1e-5)
        {
            return angleDeg >= maxAngleDeg ? 1f : 0f;
        }

        var t = (float)Math.Clamp((angleDeg - minAngleDeg) / span, 0.0, 1.0);
        return t * t * (3f - 2f * t);
    }

    public static IReadOnlyDictionary<string, float> SolvePoseDrivenMorphs(
        IReadOnlyList<PoseDrivenJcmRule> rules,
        SkeletonType skeleton,
        IReadOnlyDictionary<string, Quaternion> localBoneRotations,
        AutoJcmMorphsSettings settings,
        IReadOnlyList<SceneMorphTarget>? sceneMorphTargets = null)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(localBoneRotations);
        ArgumentNullException.ThrowIfNull(settings);

        var output = new Dictionary<string, float>(StringComparer.Ordinal);
        if (!settings.Enabled)
        {
            return output;
        }

        var sceneNames = sceneMorphTargets?
            .Where(m => settings.IncludeClothingMeshes || !m.IsClothingMesh)
            .Select(m => m.MorphName)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        SolvePoseDrivenMorphsIntoFrame(
            settings,
            rules,
            skeleton,
            localBoneRotations,
            sceneNames,
            sceneMorphTargets,
            output);

        return output;
    }

    public static Matrix4x4 ComputeRigidSocketLocalOffset(
        Matrix4x4 parentWorldMatrix,
        Matrix4x4 propWorldMatrix,
        bool maintainInitialOffset = true)
    {
        if (!maintainInitialOffset)
        {
            return Matrix4x4.Identity;
        }

        return Matrix4x4.Invert(parentWorldMatrix, out var invParent)
            ? propWorldMatrix * invParent
            : Matrix4x4.Identity;
    }

    public static Matrix4x4 SolveRigidSocketWorldMatrix(Matrix4x4 parentWorldMatrix, Matrix4x4 socketLocalOffset) =>
        socketLocalOffset * parentWorldMatrix;

    public BakedAnimationTrack ConvertTrackForStation(
        BakedAnimationTrack sourceTrack,
        NodeType targetStation,
        BoneMappingDocument mappingDoc,
        SkeletonType? targetSkeleton = null,
        AppSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(sourceTrack);
        ArgumentNullException.ThrowIfNull(mappingDoc);

        var dstSkeleton = targetSkeleton ?? sourceTrack.SkeletonType;
        var srcSpace = BoneMappingService.GetStationSpace(sourceTrack.Station);
        var dstSpace = BoneMappingService.GetStationSpace(targetStation);
        var lengthScaleRatio = srcSpace.ScaleFromCm > 0 ? (float)(dstSpace.ScaleFromCm / srcSpace.ScaleFromCm) : 1f;

        var converted = new BakedAnimationTrack
        {
            Station = targetStation,
            SkeletonType = dstSkeleton,
            Fps = sourceTrack.Fps,
            StartFrame = sourceTrack.StartFrame,
            EndFrame = sourceTrack.EndFrame,
            UnitScaleFromCm = dstSpace.ScaleFromCm,
            RotationFormat = targetStation switch
            {
                NodeType.DAZ => "EulerZXY",
                NodeType.Max3ds or NodeType.Unreal => "EulerXYZ",
                _ => "Quaternion"
            },
            SolveTimeMs = sourceTrack.SolveTimeMs,
            Warnings = [.. sourceTrack.Warnings]
        };

        foreach (var (boneName, lengthCm) in sourceTrack.CalibratedBoneLengthsCm)
        {
            var outBoneName = MapTrackBoneName(boneName, sourceTrack.SkeletonType, dstSkeleton, mappingDoc, settings, targetStation);
            converted.CalibratedBoneLengthsCm[outBoneName] = lengthCm * lengthScaleRatio;
        }

        foreach (var srcFrame in sourceTrack.Frames)
        {
            var dstFrame = new BakedAnimationFrame
            {
                Frame = srcFrame.Frame,
                Morphs = new Dictionary<string, float>(srcFrame.Morphs, StringComparer.Ordinal)
            };

            foreach (var (boneName, xf) in srcFrame.Bones)
            {
                var outBoneName = MapTrackBoneName(boneName, sourceTrack.SkeletonType, dstSkeleton, mappingDoc, settings, targetStation);
                dstFrame.Bones[outBoneName] = ConvertTransformBetweenStations(xf, sourceTrack.Station, targetStation);
            }

            foreach (var (propName, propXf) in srcFrame.Props)
            {
                dstFrame.Props[propName] = ConvertTransformBetweenStations(propXf, sourceTrack.Station, targetStation);
            }

            converted.Frames.Add(dstFrame);
        }

        return converted;
    }

    private string MapTrackBoneName(
        string sourceBoneName,
        SkeletonType sourceSkeleton,
        SkeletonType targetSkeleton,
        BoneMappingDocument doc,
        AppSettings? settings,
        NodeType targetStation)
    {
        if (sourceSkeleton == targetSkeleton)
        {
            return sourceBoneName;
        }

        var canonical = _mappingService.MapBoneStationToCanonical(doc, sourceBoneName, sourceSkeleton, settings);
        return _mappingService.MapBoneCanonicalToStation(doc, canonical, targetSkeleton, settings, targetStation);
    }

    private static BakedBoneTransform ConvertTransformBetweenStations(
        BakedBoneTransform src,
        NodeType sourceStation,
        NodeType targetStation)
    {
        if (sourceStation == targetStation)
        {
            return new BakedBoneTransform
            {
                LocalPosition = new SolverVec3(src.LocalPosition.X, src.LocalPosition.Y, src.LocalPosition.Z),
                LocalRotation = new SolverQuat(src.LocalRotation.X, src.LocalRotation.Y, src.LocalRotation.Z, src.LocalRotation.W),
                RotationEulerDeg = new SolverVec3(src.RotationEulerDeg.X, src.RotationEulerDeg.Y, src.RotationEulerDeg.Z),
                WorldPosition = new SolverVec3(src.WorldPosition.X, src.WorldPosition.Y, src.WorldPosition.Z),
                WorldRotation = new SolverQuat(src.WorldRotation.X, src.WorldRotation.Y, src.WorldRotation.Z, src.WorldRotation.W)
            };
        }

        var canLocalPos = BoneMappingService.ConvertPositionStationToCanonical(src.LocalPosition.ToVector3(), sourceStation);
        var canLocalRot = BoneMappingService.ConvertRotationStationToCanonical(src.LocalRotation.ToQuaternion(), sourceStation);
        var canWorldPos = BoneMappingService.ConvertPositionStationToCanonical(src.WorldPosition.ToVector3(), sourceStation);
        var canWorldRot = BoneMappingService.ConvertRotationStationToCanonical(src.WorldRotation.ToQuaternion(), sourceStation);

        var dstLocalPos = BoneMappingService.ConvertPositionCanonicalToStation(canLocalPos, targetStation);
        var dstLocalRot = BoneMappingService.ConvertRotationCanonicalToStation(canLocalRot, targetStation);
        var dstWorldPos = BoneMappingService.ConvertPositionCanonicalToStation(canWorldPos, targetStation);
        var dstWorldRot = BoneMappingService.ConvertRotationCanonicalToStation(canWorldRot, targetStation);

        return new BakedBoneTransform
        {
            LocalPosition = SolverVec3.FromVector3(dstLocalPos),
            LocalRotation = SolverQuat.FromQuaternion(dstLocalRot),
            RotationEulerDeg = SolverVec3.FromVector3(QuaternionToEulerDeg(dstLocalRot)),
            WorldPosition = SolverVec3.FromVector3(dstWorldPos),
            WorldRotation = SolverQuat.FromQuaternion(dstWorldRot)
        };
    }

    private static void SolvePoseDrivenMorphsIntoFrame(
        AutoJcmMorphsSettings settings,
        IReadOnlyList<PoseDrivenJcmRule> rules,
        SkeletonType skeleton,
        IReadOnlyDictionary<string, Quaternion> frameLocalRot,
        IReadOnlyList<string>? sceneMorphNames,
        IReadOnlyList<SceneMorphTarget>? sceneMorphTargets,
        Dictionary<string, float> frameMorphs)
    {
        var multiplier = (float)Math.Clamp(settings.StrengthMultiplier, 0.0, 2.0);
        var existingMorphSet = sceneMorphTargets is { Count: > 0 }
            ? sceneMorphTargets.Select(m => m.MorphName).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : null;

        foreach (var rule in rules)
        {
            if (!TryGetBoneLocalRotationForRule(rule, frameLocalRot, out var localRot))
            {
                continue;
            }

            var euler = QuaternionToEulerDeg(localRot);
            var rawAngle = rule.Axis.Trim().ToUpperInvariant() switch
            {
                "Y" => euler.Y,
                "Z" => euler.Z,
                _ => euler.X
            };

            // Measure angular magnitude if rule expects positive bend range and rig bends negative along same axis
            var effectiveAngle = rule.MinAngleDeg >= 0 && rule.MaxAngleDeg > 0
                ? MathF.Abs(rawAngle)
                : rawAngle;

            var weight = EvaluateSmoothStepJcm(effectiveAngle, rule.MinAngleDeg, rule.MaxAngleDeg) * multiplier;
            if (weight <= 1e-4f)
            {
                continue;
            }

            var candidates = BoneMappingService.ResolveMorphCandidatesForRule(rule, skeleton, sceneMorphNames);
            if (candidates.Count == 0)
            {
                continue;
            }

            if (existingMorphSet is not null)
            {
                var matchedAnyInScene = false;
                foreach (var candidate in candidates)
                {
                    if (existingMorphSet.Contains(candidate))
                    {
                        var cur = frameMorphs.TryGetValue(candidate, out var prev) ? prev : 0f;
                        frameMorphs[candidate] = MathF.Max(cur, Math.Clamp(weight, 0f, 1.5f));
                        matchedAnyInScene = true;
                    }
                }
                if (matchedAnyInScene)
                {
                    continue;
                }
            }

            // Default primary body JCM target when scene morph list is implicit
            var primaryMorph = candidates[0];
            var existing = frameMorphs.TryGetValue(primaryMorph, out var prevPrimary) ? prevPrimary : 0f;
            frameMorphs[primaryMorph] = MathF.Max(existing, Math.Clamp(weight, 0f, 1.5f));
        }
    }

    private static bool TryGetBoneLocalRotationForRule(
        PoseDrivenJcmRule rule,
        IReadOnlyDictionary<string, Quaternion> frameLocalRot,
        out Quaternion localRot)
    {
        if (!string.IsNullOrWhiteSpace(rule.BoneLocal) && frameLocalRot.TryGetValue(rule.BoneLocal, out localRot))
        {
            return true;
        }
        if (!string.IsNullOrWhiteSpace(rule.BoneCanonical) && frameLocalRot.TryGetValue(rule.BoneCanonical, out localRot))
        {
            return true;
        }
        localRot = Quaternion.Identity;
        return false;
    }

    private static ProceduralAnatomyGroups ResolveProceduralAnatomyNodes(
        BoneMappingDocument doc,
        SkeletonType skeleton,
        IReadOnlyDictionary<string, CanonicalBoneState> sceneNodes,
        IReadOnlyDictionary<string, string?> parentMap)
    {
        var chains = BoneMappingService.ResolveKinematicChains(doc, skeleton);
        var tailBones = OrderChainNodes(
            sceneNodes.Keys.Where(b => BoneMappingService.MatchesChainPattern(b, chains.TailChains)),
            parentMap);
        var wingBones = OrderChainNodes(
            sceneNodes.Keys.Where(b => BoneMappingService.MatchesChainPattern(b, chains.WingChains)),
            parentMap);

        return new ProceduralAnatomyGroups(tailBones, wingBones);
    }

    private static List<ChainMember> OrderChainNodes(
        IEnumerable<string> matchedBones,
        IReadOnlyDictionary<string, string?> parentMap)
    {
        var set = new HashSet<string>(matchedBones, StringComparer.OrdinalIgnoreCase);
        var depthMemo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        int ComputeChainDepth(string name)
        {
            if (depthMemo.TryGetValue(name, out var cached)) return cached;
            var d = 0;
            if (parentMap.TryGetValue(name, out var p) && !string.IsNullOrWhiteSpace(p) && set.Contains(p))
            {
                d = 1 + ComputeChainDepth(p);
            }
            depthMemo[name] = d;
            return d;
        }

        return set
            .Select(name => new ChainMember(name, ComputeChainDepth(name)))
            .OrderBy(m => m.ChainDepth)
            .ThenBy(m => m.BoneName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static void SolveProceduralAnatomyInPlace(
        ProceduralAnatomySettings settings,
        ProceduralAnatomyGroups groups,
        float elapsedSec,
        float floorLevelCm,
        IReadOnlyList<string> orderedNames,
        IReadOnlyDictionary<string, string?> parentMap,
        IReadOnlyDictionary<string, Vector3> restLocalOffsets,
        Dictionary<string, Vector3> frameLocalPos,
        Dictionary<string, Quaternion> frameLocalRot,
        Dictionary<string, Vector3> frameWorldPos,
        Dictionary<string, Quaternion> frameWorldRot)
    {
        var modified = false;

        if (settings.TailWave.Enabled && groups.TailChain.Count > 0)
        {
            var freq = (float)Math.Clamp(settings.TailWave.FrequencyHz, 0.05, 10.0);
            var ampRad = (float)(Math.Clamp(settings.TailWave.AmplitudeDeg, 0.0, 90.0) * (Math.PI / 180.0));
            const float phaseStepRad = 0.52f;

            foreach (var member in groups.TailChain)
            {
                var phase = 2f * MathF.PI * freq * elapsedSec - member.ChainDepth * phaseStepRad;
                var yawRad = ampRad * MathF.Sin(phase);
                var waveRot = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yawRad);
                frameLocalRot[member.BoneName] = SafeNormalize(frameLocalRot[member.BoneName] * waveRot);
                modified = true;
            }
        }

        if (settings.WingFlap.Enabled && groups.WingChain.Count > 0)
        {
            var freq = (float)Math.Clamp(settings.WingFlap.FrequencyHz, 0.05, 10.0);
            var ampRad = (float)(Math.Clamp(settings.WingFlap.AmplitudeDeg, 0.0, 90.0) * (Math.PI / 180.0));
            var featherDelayRad = (float)(settings.WingFlap.FeatherPhaseDelay * 2.0 * Math.PI);

            foreach (var member in groups.WingChain)
            {
                var isRight = member.BoneName.Contains("_r", StringComparison.OrdinalIgnoreCase)
                    || member.BoneName.StartsWith("rWing", StringComparison.OrdinalIgnoreCase)
                    || member.BoneName.Contains("Wing_R", StringComparison.OrdinalIgnoreCase);
                var sideSign = isRight ? -1f : 1f;

                var phase = 2f * MathF.PI * freq * elapsedSec - member.ChainDepth * featherDelayRad;
                var flapRoll = sideSign * ampRad * MathF.Sin(phase);
                var sweepPitch = sideSign * ampRad * 0.22f * MathF.Cos(phase);

                var wingRot = Quaternion.CreateFromAxisAngle(Vector3.UnitY, flapRoll)
                    * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, sweepPitch);
                frameLocalRot[member.BoneName] = SafeNormalize(frameLocalRot[member.BoneName] * wingRot);
                modified = true;
            }
        }

        if (!modified)
        {
            return;
        }

        RecomputeWorldTransforms(
            orderedNames,
            parentMap,
            restLocalOffsets,
            frameLocalPos,
            frameLocalRot,
            out var updatedPos,
            out var updatedRot);

        foreach (var name in orderedNames)
        {
            frameWorldPos[name] = updatedPos[name];
            frameWorldRot[name] = updatedRot[name];
        }

        // Floor collision protection for tails/nagas
        if (settings.TailWave.Enabled && settings.TailWave.KeepAboveFloor && groups.TailChain.Count > 0)
        {
            var anyFloorClamped = false;
            foreach (var member in groups.TailChain)
            {
                if (!frameWorldPos.TryGetValue(member.BoneName, out var pos) || pos.Z >= floorLevelCm)
                {
                    continue;
                }

                if (parentMap.TryGetValue(member.BoneName, out var pName)
                    && !string.IsNullOrWhiteSpace(pName)
                    && frameWorldPos.TryGetValue(pName, out var parentPos))
                {
                    var deficit = floorLevelCm - pos.Z;
                    var segLen = MathF.Max(1f, Vector3.Distance(parentPos, pos));
                    var liftAngle = MathF.Asin(Math.Clamp(deficit / segLen, 0f, 1f)) + 0.02f;
                    var currentDir = NormalizeOrDefault(pos - parentPos, Vector3.UnitY);
                    var liftedDir = NormalizeOrDefault(new Vector3(currentDir.X, currentDir.Y, MathF.Max(0.05f, MathF.Sin(liftAngle))), Vector3.UnitZ);
                    var liftDelta = RotationBetweenVectors(currentDir, liftedDir);

                    var newParentWorld = SafeNormalize(liftDelta * frameWorldRot[pName]);
                    var grandParentWorld = GetParentWorldRotation(pName, parentMap, frameWorldRot);
                    frameLocalRot[pName] = SafeNormalize(Quaternion.Inverse(grandParentWorld) * newParentWorld);
                    anyFloorClamped = true;

                    RecomputeWorldTransforms(
                        orderedNames,
                        parentMap,
                        restLocalOffsets,
                        frameLocalPos,
                        frameLocalRot,
                        out updatedPos,
                        out updatedRot);
                    foreach (var name in orderedNames)
                    {
                        frameWorldPos[name] = updatedPos[name];
                        frameWorldRot[name] = updatedRot[name];
                    }
                }
            }

            if (anyFloorClamped)
            {
                foreach (var member in groups.TailChain)
                {
                    if (frameWorldPos.TryGetValue(member.BoneName, out var wp) && wp.Z < floorLevelCm)
                    {
                        wp.Z = floorLevelCm;
                        frameWorldPos[member.BoneName] = wp;
                    }
                }
            }
        }
    }

    private PhysicsNodeGroups ResolvePhysicsNodeGroups(
        BoneMappingDocument doc,
        SkeletonType skeleton,
        IReadOnlyDictionary<string, CanonicalBoneState> sceneNodes,
        IReadOnlyDictionary<string, string?> parentMap)
    {
        var spec = BoneMappingService.ResolveSecondaryPhysicsNodes(doc, skeleton);

        List<string> MapBones(IEnumerable<string> candidates)
        {
            var found = new List<string>();
            foreach (var c in candidates)
            {
                if (sceneNodes.ContainsKey(c)) found.Add(c);
                else
                {
                    var mapped = _mappingService.MapBoneCanonicalToStation(doc, c, skeleton);
                    if (!string.IsNullOrWhiteSpace(mapped) && sceneNodes.ContainsKey(mapped)) found.Add(mapped);
                }
            }
            return found.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        var pectorals = MapBones(spec.Pectorals);
        var breathingBones = MapBones(spec.BreathingBones);
        var hair = OrderChainNodes(sceneNodes.Keys.Where(b => BoneMappingService.MatchesChainPattern(b, spec.HairBones)), parentMap);
        var cloth = OrderChainNodes(sceneNodes.Keys.Where(b => BoneMappingService.MatchesChainPattern(b, spec.ClothBones)), parentMap);
        var jewelry = OrderChainNodes(sceneNodes.Keys.Where(b => BoneMappingService.MatchesChainPattern(b, spec.JewelryPendulums)), parentMap);

        return new PhysicsNodeGroups(pectorals, breathingBones, spec.BreathingMorphs, hair, cloth, jewelry);
    }

    private static Vector3 ResolveDriverWorldPos(
        IReadOnlyList<string> spineChain,
        IReadOnlyDictionary<string, Vector3> frameWorldPos,
        IReadOnlyList<string> orderedNames)
    {
        if (spineChain.Count > 0)
        {
            var chestKey = spineChain[^1];
            if (frameWorldPos.TryGetValue(chestKey, out var chestPos)) return chestPos;
            if (frameWorldPos.TryGetValue(spineChain[0], out var rootPos)) return rootPos;
        }
        return orderedNames.Count > 0 && frameWorldPos.TryGetValue(orderedNames[0], out var firstPos)
            ? firstPos
            : Vector3.Zero;
    }

    private static Vector3 ComputeDriverAcceleration(
        Vector3 currentPos,
        float dt,
        ref Vector3 prevPos,
        ref Vector3 prevVel,
        ref bool hasPrev)
    {
        if (!hasPrev || dt <= 1e-5f)
        {
            prevPos = currentPos;
            prevVel = Vector3.Zero;
            hasPrev = true;
            return Vector3.Zero;
        }

        var vel = (currentPos - prevPos) / dt;
        var acc = (vel - prevVel) / dt;
        prevPos = currentPos;
        prevVel = vel;

        // Clamp extreme teleport spikes cleanly
        const float maxAcc = 5000f;
        if (acc.LengthSquared() > maxAcc * maxAcc)
        {
            acc = Vector3.Normalize(acc) * maxAcc;
        }
        return acc;
    }

    private static void ApplyProceduralPhysicsInPlace(
        ProceduralPhysicsSettings settings,
        PhysicsNodeGroups groups,
        ProceduralPhysicsState sim,
        float elapsedSec,
        float dt,
        Vector3 driverAccelCmS2,
        IReadOnlyList<string> orderedNames,
        IReadOnlyDictionary<string, string?> parentMap,
        IReadOnlyDictionary<string, Vector3> restLocalOffsets,
        Dictionary<string, Vector3> frameLocalPos,
        Dictionary<string, Quaternion> frameLocalRot,
        Dictionary<string, Vector3> frameWorldPos,
        Dictionary<string, Quaternion> frameWorldRot,
        Dictionary<string, float> frameMorphs)
    {
        var modified = false;

        // 1. Breathing (sinusoidal chest expansion + morph)
        if (settings.Breathing.Enabled)
        {
            var breathWave = MathF.Sin(2f * MathF.PI * (float)Math.Clamp(settings.Breathing.RateHz, 0.02, 5.0) * elapsedSec);
            var amp = (float)Math.Clamp(settings.Breathing.Amplitude, 0.0, 2.0);
            var breathPitchRad = amp * (2.2f * (MathF.PI / 180f)) * breathWave;

            foreach (var bBone in groups.BreathingBones)
            {
                var q = Quaternion.CreateFromAxisAngle(Vector3.UnitX, breathPitchRad);
                frameLocalRot[bBone] = SafeNormalize(frameLocalRot[bBone] * q);
                modified = true;
            }

            var morphVal = Math.Clamp(0.5f * (breathWave + 1f) * amp, 0f, 1.5f);
            foreach (var bMorph in groups.BreathingMorphs)
            {
                frameMorphs[bMorph] = morphVal;
            }
        }

        // Convert cm/s^2 acceleration to impulse pitch/roll scalar
        var inertiaX = -driverAccelCmS2.Z * 0.0045f;
        var inertiaSide = -driverAccelCmS2.Y * 0.0045f;

        // 2. Pectorals (Semi-implicit Euler Spring-Damper)
        if (settings.Pectorals.Enabled && groups.Pectorals.Count > 0)
        {
            var k = (float)Math.Clamp(settings.Pectorals.Stiffness, 1.0, 1000.0);
            var c = (float)Math.Clamp(settings.Pectorals.Damping, 0.1, 100.0);
            foreach (var pec in groups.Pectorals)
            {
                var angle = StepSpringDamper(sim.BoneStates, pec, inertiaX, k, c, dt, -0.45f, 0.45f);
                frameLocalRot[pec] = SafeNormalize(frameLocalRot[pec] * Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle));
                modified = true;
            }
        }

        // 3. Hair chains (Spring-Damper + Chain Delay)
        if (settings.Hair.Enabled && groups.HairChains.Count > 0)
        {
            var k = (float)Math.Clamp(settings.Hair.Stiffness, 1.0, 1000.0);
            var c = (float)Math.Clamp(settings.Hair.Damping, 0.1, 100.0);
            var delay = (float)Math.Clamp(settings.Hair.ChainDelay, 0.0, 1.0);
            foreach (var node in groups.HairChains)
            {
                var delayedForce = inertiaX * MathF.Exp(-node.ChainDepth * delay * 2f)
                    + inertiaSide * MathF.Cos(elapsedSec * 4f - node.ChainDepth * delay * 6f) * 0.35f;
                var angle = StepSpringDamper(sim.BoneStates, node.BoneName, delayedForce, k, c, dt, -0.65f, 0.65f);
                frameLocalRot[node.BoneName] = SafeNormalize(frameLocalRot[node.BoneName] * Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle));
                modified = true;
            }
        }

        // 4. Clothing chains (Spring-Damper + Chain Delay + min_inward_angle_deg)
        if (settings.Clothing.Enabled && groups.ClothChains.Count > 0)
        {
            var k = (float)Math.Clamp(settings.Clothing.Stiffness, 1.0, 1000.0);
            var c = (float)Math.Clamp(settings.Clothing.Damping, 0.1, 100.0);
            var delay = (float)Math.Clamp(settings.Clothing.ChainDelay, 0.0, 1.0);
            var minInwardRad = (float)(settings.Clothing.MinInwardAngleDeg * (Math.PI / 180.0));

            foreach (var node in groups.ClothChains)
            {
                var delayedForce = inertiaX * MathF.Exp(-node.ChainDepth * delay * 2f);
                var angle = StepSpringDamper(sim.BoneStates, node.BoneName, delayedForce, k, c, dt, minInwardRad, 0.78f);
                frameLocalRot[node.BoneName] = SafeNormalize(frameLocalRot[node.BoneName] * Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle));
                modified = true;
            }
        }

        // 5. Jewelry pendulums (gravity + damping)
        if (settings.JewelryPendulums.Enabled && groups.JewelryChains.Count > 0)
        {
            var gravity = (float)Math.Clamp(settings.JewelryPendulums.Gravity, 0.1, 50.0);
            var damping = (float)Math.Clamp(settings.JewelryPendulums.Damping, 0.05, 0.999);
            const float effectiveLengthM = 0.08f;
            var kPendulum = gravity / effectiveLengthM;
            var cPendulum = (1f - damping) * 20f;

            foreach (var node in groups.JewelryChains)
            {
                var angle = StepSpringDamper(sim.BoneStates, node.BoneName, inertiaSide + inertiaX * 0.5f, kPendulum, cPendulum, dt, -0.75f, 0.75f);
                frameLocalRot[node.BoneName] = SafeNormalize(frameLocalRot[node.BoneName] * Quaternion.CreateFromAxisAngle(Vector3.UnitY, angle));
                modified = true;
            }
        }

        if (modified)
        {
            RecomputeWorldTransforms(
                orderedNames,
                parentMap,
                restLocalOffsets,
                frameLocalPos,
                frameLocalRot,
                out var updatedPos,
                out var updatedRot);
            foreach (var name in orderedNames)
            {
                frameWorldPos[name] = updatedPos[name];
                frameWorldRot[name] = updatedRot[name];
            }
        }
    }

    private static float StepSpringDamper(
        Dictionary<string, SpringBoneState> states,
        string boneName,
        float externalAcc,
        float stiffness,
        float damping,
        float dt,
        float minAngleRad,
        float maxAngleRad)
    {
        if (!states.TryGetValue(boneName, out var state))
        {
            state = new SpringBoneState();
            states[boneName] = state;
        }

        // Sub-step twice for high-stiffness unconditional numerical stability
        var subDt = MathF.Min(dt, 1f / 30f) * 0.5f;
        for (var step = 0; step < 2; step++)
        {
            var force = -stiffness * state.AngleRad - damping * state.AngularVel + externalAcc;
            state.AngularVel += force * subDt;
            state.AngleRad += state.AngularVel * subDt;

            if (state.AngleRad < minAngleRad)
            {
                state.AngleRad = minAngleRad;
                if (state.AngularVel < 0f) state.AngularVel = 0f;
            }
            else if (state.AngleRad > maxAngleRad)
            {
                state.AngleRad = maxAngleRad;
                if (state.AngularVel > 0f) state.AngularVel = 0f;
            }
        }

        return float.IsFinite(state.AngleRad) ? state.AngleRad : 0f;
    }

    private Dictionary<string, RigidSocketBinding> ComputeRigidSocketRestMatrices(
        IReadOnlyList<RigidSocketSpec> sockets,
        ScenePoseHierarchy startHierarchy,
        IReadOnlyDictionary<string, CanonicalBoneState> startNodes,
        BoneMappingDocument mappingDoc,
        SkeletonType skeleton)
    {
        var bindings = new Dictionary<string, RigidSocketBinding>(StringComparer.OrdinalIgnoreCase);
        if (sockets.Count == 0 || startHierarchy.PropNodes.Count == 0)
        {
            return bindings;
        }

        var propsByName = startHierarchy.PropNodes.ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
        var station = startHierarchy.ActiveStation;

        foreach (var socket in sockets)
        {
            if (string.IsNullOrWhiteSpace(socket.PropNode) || string.IsNullOrWhiteSpace(socket.AttachBone))
            {
                continue;
            }
            if (!propsByName.TryGetValue(socket.PropNode, out var propNode))
            {
                continue;
            }

            var resolvedBone = ResolveAttachBoneName(socket.AttachBone, startNodes.Keys, mappingDoc, skeleton);
            if (resolvedBone is null || !startNodes.TryGetValue(resolvedBone, out var parentBone))
            {
                continue;
            }

            var parentMatrix0 = CreateRigidMatrix(parentBone.WorldPositionCm, parentBone.WorldRotation);
            var propWorldPos0 = BoneMappingService.ConvertPositionStationToCanonical(propNode.WorldPosition.ToVector3(), station);
            var propWorldRot0 = BoneMappingService.ConvertRotationStationToCanonical(propNode.WorldRotation.ToQuaternion(), station);
            var propMatrix0 = CreateRigidMatrix(propWorldPos0, propWorldRot0);

            var localOffsetMatrix = ComputeRigidSocketLocalOffset(parentMatrix0, propMatrix0, socket.MaintainInitialOffset);
            bindings[socket.PropNode] = new RigidSocketBinding(socket.PropNode, resolvedBone, localOffsetMatrix);
        }

        return bindings;
    }

    private string? ResolveAttachBoneName(
        string requestedAttachBone,
        IEnumerable<string> sceneBoneNames,
        BoneMappingDocument mappingDoc,
        SkeletonType skeleton)
    {
        var set = new HashSet<string>(sceneBoneNames, StringComparer.OrdinalIgnoreCase);
        if (set.Contains(requestedAttachBone))
        {
            return set.First(b => b.Equals(requestedAttachBone, StringComparison.OrdinalIgnoreCase));
        }

        var canonical = _mappingService.MapBoneStationToCanonical(mappingDoc, requestedAttachBone, skeleton);
        var stationTarget = _mappingService.MapBoneCanonicalToStation(mappingDoc, canonical, skeleton);
        if (!string.IsNullOrWhiteSpace(stationTarget) && set.Contains(stationTarget))
        {
            return set.First(b => b.Equals(stationTarget, StringComparison.OrdinalIgnoreCase));
        }

        return set.Contains(canonical) ? canonical : null;
    }

    private static Dictionary<string, CanonicalPropPose> SolveRigidSocketsForFrame(
        IReadOnlyList<RigidSocketSpec> sockets,
        IReadOnlyDictionary<string, RigidSocketBinding> bindings,
        IReadOnlyDictionary<string, Vector3> frameWorldPos,
        IReadOnlyDictionary<string, Quaternion> frameWorldRot,
        BoneMappingDocument mappingDoc,
        SkeletonType skeleton,
        IReadOnlyList<string> orderedNames)
    {
        var solvedProps = new Dictionary<string, CanonicalPropPose>(StringComparer.Ordinal);
        foreach (var socket in sockets)
        {
            if (!bindings.TryGetValue(socket.PropNode, out var binding))
            {
                continue;
            }
            if (!frameWorldPos.TryGetValue(binding.AttachBoneName, out var parentPos)
                || !frameWorldRot.TryGetValue(binding.AttachBoneName, out var parentRot))
            {
                continue;
            }

            var parentMatrix = CreateRigidMatrix(parentPos, parentRot);
            var propWorldMatrix = SolveRigidSocketWorldMatrix(parentMatrix, binding.LocalOffsetMatrix);
            Matrix4x4.Decompose(propWorldMatrix, out _, out var propWorldRot, out var propWorldPos);
            Matrix4x4.Decompose(binding.LocalOffsetMatrix, out _, out var propLocalRot, out var propLocalPos);

            solvedProps[binding.PropName] = new CanonicalPropPose(
                propLocalPos,
                SafeNormalize(propLocalRot),
                propWorldPos,
                SafeNormalize(propWorldRot));
        }

        _ = mappingDoc;
        _ = skeleton;
        _ = orderedNames;
        return solvedProps;
    }

    private static Matrix4x4 CreateRigidMatrix(Vector3 worldPosCm, Quaternion worldRot) =>
        Matrix4x4.CreateFromQuaternion(SafeNormalize(worldRot)) * Matrix4x4.CreateTranslation(worldPosCm);

    private sealed record CanonicalBoneState(
        string Name,
        string? ParentName,
        Vector3 WorldPositionCm,
        Quaternion WorldRotation,
        Vector3 LocalPositionCm,
        Quaternion LocalRotation,
        Vector3 Scale,
        float PreCalibratedLengthCm);

    private sealed record BoneTimeline(
        List<Quaternion> Rotations,
        List<Vector3> LocalPositions,
        List<float> NormalizedTimes);

    private sealed record ChainMember(string BoneName, int ChainDepth);

    private sealed record ProceduralAnatomyGroups(
        List<ChainMember> TailChain,
        List<ChainMember> WingChain);

    private sealed record PhysicsNodeGroups(
        List<string> Pectorals,
        List<string> BreathingBones,
        List<string> BreathingMorphs,
        List<ChainMember> HairChains,
        List<ChainMember> ClothChains,
        List<ChainMember> JewelryChains);

    private sealed class SpringBoneState
    {
        public float AngleRad;
        public float AngularVel;
    }

    private sealed class ProceduralPhysicsState
    {
        public readonly Dictionary<string, SpringBoneState> BoneStates = new(StringComparer.OrdinalIgnoreCase);
    }

    private sealed record RigidSocketBinding(
        string PropName,
        string AttachBoneName,
        Matrix4x4 LocalOffsetMatrix);

    private sealed record CanonicalPropPose(
        Vector3 LocalPosition,
        Quaternion LocalRotation,
        Vector3 WorldPosition,
        Quaternion WorldRotation);
}

public sealed record TwoBoneIkResult(
    Vector3 SolvedMidWorldPos,
    Vector3 SolvedEffectorWorldPos,
    Quaternion UpperWorldRotationDelta,
    Quaternion LowerWorldRotationDelta,
    float CalibratedUpperLengthCm,
    float CalibratedLowerLengthCm);
```

### `Scripts/daz_live_exec.dsa` (3549 строк)

```javascript
// Universal 3D Hub — Two-Way Live Command Executor & Scene Inspector for DAZ Studio (Этап 4–5)
//
// Как работает:
// - Читает команду из %LOCALAPPDATA%/Universal3DHub/LiveBridge/daz_command.json
// - Поддерживает action:
//     * "exec" (по умолчанию) — выполняет код с beginUndo() / acceptUndo() и доступом к Scene, App, ContentMgr, hubPrint, hubData
//     * "inspect_scene" — возвращает JSON-снимок сцены (узлы, фигуры, кости, активные морфы/свойства, таймлайн/FPS)
//     * "search_morphs" — мгновенно ищет загруженные морфы/модификаторы на фигуре в памяти сцены (с фильтром по категории и activeOnly)
//     * "get_active_morphs" — возвращает список всех активных (ненулевых) морфов и свойств на фигуре
//     * "set_morphs" — устанавливает морфы/свойства с clampToLimits, resetOthers и ключеванием по кадрам (frame)
//     * "search_library" — ищет .duf/.dsa файлы в указанных личных библиотеках DAZ (priorityDirs) или ContentMgr
//     * "load_and_fit" / "wardrobe_action" — инвентаризация слоёв (list_attached_items), снятие/скрытие (remove_or_hide_items), надевание и подгонка .duf с компенсацией высоты каблука (equip_and_fit)
//     * "pose_and_keyframe" / "pose_to_pose_animate" — анимация по кадрам/позам (30 FPS, clearRange, интерполяция TCB/Linear, выравнивание стоп по Y=0 при keepFeetOnFloor)
//     * "inspect_scene_spatial" / "fit_pose_to_surface" — пространственный world_bbox анализ и смысловое позирование в сцене (sit_on_object, lie_on_object, bridge_on_floor, stand_on_surface)
//     * "set_surface_material" / "daz_material_swap" — точечная смена материалов Iray/PBR, цвета, прозрачности, карт текстур (DzImageMgr) и material-пресетов .duf (с beginUndo/acceptUndo)
//     * "capture_qa_views" — быстрый OpenGL capture 4 ракурсов (front, side_r, back, top_3q) без нагрузки на Iray/VRAM
//     * "validate_scene_qa" — быстрая проверка сцены DAZ (границы пола, материалы, NaN, кости)
// - Записывает результат (id, ok, output, error, data) в daz_result.json
// - В интерактивном режиме открывает окно "Live Watch" с DzTimer (пульс daz_heartbeat.txt).

(function () {

    var TICKS_PER_SECOND = 4800;

    function getBridgeDir() {
        var sLocalApp = (typeof System !== "undefined" && typeof System.getenv === "function")
            ? (System.getenv("LOCALAPPDATA") || "")
            : "";
        if (!sLocalApp) {
            return "";
        }
        var sDir = sLocalApp + "/Universal3DHub/LiveBridge";
        var oDir = new DzDir(sDir);
        if (!oDir.exists()) {
            oDir.mkpath(sDir);
        }
        return sDir;
    }

    function readJsonFile(sPath) {
        var oFile = new DzFile(sPath);
        if (!oFile.open(DzFile.ReadOnly)) return null;
        var sText = oFile.read();
        oFile.close();
        try {
            return JSON.parse(sText);
        } catch (e) {
            return null;
        }
    }

    function writeJsonFile(sPath, oData) {
        var oFile = new DzFile(sPath);
        if (!oFile.open(DzFile.WriteOnly)) return false;
        oFile.write(JSON.stringify(oData, null, 2));
        oFile.close();
        return true;
    }

    function writeHeartbeat(sBridgeDir) {
        var oFile = new DzFile(sBridgeDir + "/daz_heartbeat.txt");
        if (oFile.open(DzFile.WriteOnly)) {
            oFile.write(String(Date.now()));
            oFile.close();
        }
    }

    function collectNodeProperties(oNode, nMaxProps) {
        var aProps = [];
        if (!oNode) return aProps;

        var oObj = oNode.getObject();
        var oSeen = {};

        function pushProp(oProp, sSource) {
            if (!oProp || aProps.length >= nMaxProps) return;
            var sName = String(oProp.getName() || "");
            if (!sName || oSeen[sName]) return;
            oSeen[sName] = true;

            var bIsNumeric = (typeof oProp.getValue === "function");
            var vVal = bIsNumeric ? oProp.getValue() : null;
            if (typeof vVal !== "number" && typeof vVal !== "boolean") return;

            var nMin = (typeof oProp.getMin === "function") ? oProp.getMin() : null;
            var nMax = (typeof oProp.getMax === "function") ? oProp.getMax() : null;
            var sPath = (typeof oProp.getPath === "function") ? String(oProp.getPath() || "") : "";
            var sLabel = String(oProp.getLabel() || sName);

            // Приоритизируем ненулевые морфы/трансформации или ключевые свойства
            var bNonDefault = (typeof vVal === "number" && Math.abs(vVal) > 1e-4 && sName !== "Scale");
            aProps.push({
                name: sName,
                label: sLabel,
                path: sPath,
                source: sSource,
                value: vVal,
                min: nMin,
                max: nMax,
                active: bNonDefault
            });
        }

        // 1. Модификаторы / морфы объекта
        if (oObj && typeof oObj.getNumModifiers === "function") {
            var nMods = oObj.getNumModifiers();
            for (var m = 0; m < nMods; m++) {
                var oMod = oObj.getModifier(m);
                if (!oMod) continue;
                var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
                if (oChan) {
                    pushProp(oChan, "morph");
                }
            }
        }

        // 2. Свойства самого узла (Scale, Translate, Rotate и т.д.)
        if (typeof oNode.getNumProperties === "function") {
            var nNodeProps = oNode.getNumProperties();
            for (var p = 0; p < nNodeProps; p++) {
                pushProp(oNode.getProperty(p), "node");
            }
        }

        // Сортируем: сначала активные (ненулевые), затем остальные
        aProps.sort(function (a, b) {
            if (a.active === b.active) return 0;
            return a.active ? -1 : 1;
        });

        if (aProps.length > nMaxProps) {
            aProps = aProps.slice(0, nMaxProps);
        }
        return aProps;
    }

    function collectNodeMaterials(oNode) {
        var aMats = [];
        if (!oNode) return aMats;
        var oObj = oNode.getObject();
        if (!oObj || typeof oObj.getCurrentShape !== "function") return aMats;
        var oShape = oObj.getCurrentShape();
        if (!oShape || typeof oShape.getNumMaterials !== "function") return aMats;
        var nMats = Math.min(oShape.getNumMaterials(), 40);
        for (var i = 0; i < nMats; i++) {
            var oMat = oShape.getMaterial(i);
            if (!oMat) continue;
            var sName = String(oMat.getLabel() || oMat.getName() || "");
            var oDiffMap = (typeof oMat.getColorMap === "function") ? oMat.getColorMap() : null;
            aMats.push({
                name: sName,
                className: String(oMat.className ? oMat.className() : ""),
                diffuseMap: oDiffMap ? String(oDiffMap.getFilename() || "") : ""
            });
        }
        return aMats;
    }

    function collectActivePlugins() {
        var aPlugins = [];
        if (typeof App.getPluginMgr !== "function") return aPlugins;
        var oPluginMgr = App.getPluginMgr();
        if (!oPluginMgr) return aPlugins;
        var nCount = Math.min(oPluginMgr.getNumPlugins(), 80);
        for (var i = 0; i < nCount; i++) {
            var oPlugin = oPluginMgr.getPlugin(i);
            if (!oPlugin) continue;
            var bLoaded = (typeof oPlugin.isLoaded === "function") ? oPlugin.isLoaded() : true;
            if (bLoaded) {
                aPlugins.push(String(oPlugin.getName() || ""));
            }
        }
        return aPlugins;
    }

    function inspectCurrentScene(nMaxPropsPerNode) {
        var oPrimary = Scene.getPrimarySelection();
        var nStepTicks = (typeof Scene.getTimeStep === "function") ? Scene.getTimeStep() : 160;
        var nFps = nStepTicks > 0 ? Math.round((TICKS_PER_SECOND / nStepTicks) * 100) / 100 : 30;
        var oRange = (typeof Scene.getAnimRange === "function") ? Scene.getAnimRange() : null;
        var nCurTime = (typeof Scene.getTime === "function") ? Scene.getTime() : 0;

        var aNodes = [];
        var nTotal = Scene.getNumNodes();
        var nCap = Math.min(nTotal, 120);

        for (var i = 0; i < nTotal; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode) continue;

            var bSelected = oNode.isSelected();
            var bIsFigure = oNode.inherits("DzFigure") || oNode.inherits("DzSkeleton");
            var bIsBone = oNode.inherits("DzBone");

            // Не перегружаем JSON всеми 170 костями в общем списке — кости выводим отдельно для выбранной фигуры
            if (bIsBone && !bSelected) {
                continue;
            }
            if (aNodes.length >= nCap && !bSelected && !bIsFigure) {
                continue;
            }

            var oParent = oNode.getNodeParent();
            var oFollow = (bIsFigure && typeof oNode.getFollowTarget === "function") ? oNode.getFollowTarget() : null;
            var oPos = oNode.getWSPos();

            var oEntry = {
                name: String(oNode.getName() || ""),
                label: String(oNode.getLabel() || ""),
                className: String(oNode.className ? oNode.className() : ""),
                selected: bSelected,
                visible: oNode.isVisible(),
                isFigure: bIsFigure,
                parent: oParent ? String(oParent.getLabel() || oParent.getName()) : "",
                followTarget: oFollow ? String(oFollow.getLabel() || oFollow.getName()) : "",
                worldPosCm: oPos ? [Math.round(oPos.x * 100) / 100, Math.round(oPos.y * 100) / 100, Math.round(oPos.z * 100) / 100] : [0, 0, 0]
            };

            if (bSelected || oNode === oPrimary || bIsFigure) {
                oEntry.properties = collectNodeProperties(oNode, nMaxPropsPerNode || 60);
                oEntry.materials = collectNodeMaterials(oNode);
            }

            if (bIsFigure && (bSelected || oNode === oPrimary) && typeof oNode.getAllBones === "function") {
                var aBones = oNode.getAllBones();
                var aBoneNames = [];
                var nAnimatedKeys = 0;
                for (var b = 0; b < aBones.length && b < 220; b++) {
                    if (aBones[b]) {
                        aBoneNames.push(String(aBones[b].getName()));
                        if (typeof aBones[b].getXRotControl === "function") {
                            var oXR = aBones[b].getXRotControl();
                            if (oXR && typeof oXR.getNumKeys === "function") {
                                nAnimatedKeys += oXR.getNumKeys();
                            }
                        }
                    }
                }
                oEntry.bones = aBoneNames;
                oEntry.totalBoneKeyframesSampled = nAnimatedKeys;
            }

            aNodes.push(oEntry);
        }

        var aPlugins = collectActivePlugins();

        return {
            fps: nFps,
            currentFrame: nStepTicks > 0 ? Math.round(nCurTime / nStepTicks) : 0,
            animStartFrame: (oRange && nStepTicks > 0) ? Math.round(oRange.start / nStepTicks) : 0,
            animEndFrame: (oRange && nStepTicks > 0) ? Math.round(oRange.end / nStepTicks) : 30,
            totalNodesInScene: nTotal,
            primarySelection: oPrimary ? String(oPrimary.getLabel() || oPrimary.getName()) : "",
            loadedPluginsCount: aPlugins.length,
            loadedPlugins: aPlugins,
            nodes: aNodes
        };
    }

    function tokenizeFilterText(sText) {
        var aRaw = String(sText || "").toLowerCase().replace(/[,;|]+/g, " ").split(/\s+/);
        var aOut = [];
        for (var i = 0; i < aRaw.length; i++) {
            if (aRaw[i]) aOut.push(aRaw[i]);
        }
        return aOut;
    }

    function matchesCategoryPath(sPath, sName, sLabel, aCatTokens) {
        if (!aCatTokens || aCatTokens.length === 0) return true;
        var sCatHay = (sPath + " " + sName + " " + sLabel).toLowerCase();
        var sPathOnly = sPath.toLowerCase();
        var sTargetHay = sPathOnly ? sPathOnly : sCatHay;
        for (var i = 0; i < aCatTokens.length; i++) {
            if (sTargetHay.indexOf(aCatTokens[i]) === -1 && sCatHay.indexOf(aCatTokens[i]) === -1) {
                return false;
            }
        }
        return true;
    }

    function searchNodeMorphs(sTarget, sQuery, nLimit, sCategory, bActiveOnly) {
        var oTarget = findTargetNode(sTarget || "");
        var aCleanTokens = tokenizeFilterText(sQuery || "");
        var aCategoryTokens = tokenizeFilterText(sCategory || "");
        var bOnlyActive = (bActiveOnly === true);

        var nMax = nLimit || 40;
        var aFound = [];
        var oSeen = {};
        var aCandidateNodes = [];

        if (oTarget) {
            aCandidateNodes.push(oTarget);
        }
        var nTotal = Scene.getNumNodes();
        for (var i = 0; i < nTotal; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode || oNode === oTarget) continue;
            if (oNode.inherits("DzFigure") || oNode.inherits("DzSkeleton") || oNode.isSelected()) {
                aCandidateNodes.push(oNode);
            }
        }

        function checkProp(oNode, oProp, sSource) {
            if (!oProp || aFound.length >= nMax) return;
            var sName = String(oProp.getName() || "");
            var sLabel = String(oProp.getLabel() || sName);
            var sPath = (typeof oProp.getPath === "function") ? String(oProp.getPath() || "") : "";
            var sNodeName = String(oNode.getLabel() || oNode.getName() || "");
            var sKey = sNodeName + "::" + sName;
            if (!sName || oSeen[sKey]) return;

            var vVal = (typeof oProp.getValue === "function") ? oProp.getValue() : null;
            var bIsNonDefault = (typeof vVal === "number" && (sName === "Scale" ? Math.abs(vVal - 1.0) > 1e-4 : Math.abs(vVal) > 1e-4));
            if (bOnlyActive && !bIsNonDefault) return;

            if (!matchesCategoryPath(sPath, sName, sLabel, aCategoryTokens)) return;

            var sHay = (sName + " " + sLabel + " " + sPath).toLowerCase();
            var bHit = (aCleanTokens.length === 0);
            if (!bHit) {
                bHit = true;
                for (var k = 0; k < aCleanTokens.length; k++) {
                    if (sHay.indexOf(aCleanTokens[k]) === -1) {
                        bHit = false;
                        break;
                    }
                }
            }
            if (!bHit) return;

            oSeen[sKey] = true;
            aFound.push({
                node: sNodeName,
                name: sName,
                label: sLabel,
                path: sPath,
                source: sSource,
                value: vVal,
                active: bIsNonDefault,
                min: (typeof oProp.getMin === "function") ? oProp.getMin() : null,
                max: (typeof oProp.getMax === "function") ? oProp.getMax() : null
            });
        }

        for (var n = 0; n < aCandidateNodes.length && aFound.length < nMax; n++) {
            var oCand = aCandidateNodes[n];
            var oObj = oCand.getObject();
            if (oObj && typeof oObj.getNumModifiers === "function") {
                var nMods = oObj.getNumModifiers();
                for (var m = 0; m < nMods && aFound.length < nMax; m++) {
                    var oMod = oObj.getModifier(m);
                    if (!oMod) continue;
                    var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
                    if (oChan) checkProp(oCand, oChan, "morph");
                }
            }
            if (typeof oCand.getNumProperties === "function") {
                var nProps = oCand.getNumProperties();
                for (var p = 0; p < nProps && aFound.length < nMax; p++) {
                    checkProp(oCand, oCand.getProperty(p), "node");
                }
            }
        }

        return {
            query: sQuery,
            category: sCategory || "",
            activeOnly: bOnlyActive,
            target: oTarget ? String(oTarget.getLabel() || oTarget.getName()) : "",
            matchCount: aFound.length,
            matches: aFound
        };
    }

    function searchContentLibrary(sQuery, nLimit, aPriorityDirs, sBridgeDir) {
        var oContentMgr = App.getContentMgr();
        if (!oContentMgr && !(aPriorityDirs && aPriorityDirs.length > 0)) {
            return { query: sQuery, error: "ContentMgr недоступен", matches: [] };
        }

        var aTokens = String(sQuery || "").toLowerCase().replace(/[,;|]+/g, " ").split(/\s+/);
        var aCleanTokens = [];
        for (var t = 0; t < aTokens.length; t++) {
            if (aTokens[t]) aCleanTokens.push(aTokens[t]);
        }

        // Собираем корни поиска: если пользователь задал личные библиотеки в Настройках — ищем ТОЛЬКО в них!
        var aSearchRoots = [];
        if (aPriorityDirs instanceof Array) {
            for (var p = 0; p < aPriorityDirs.length; p++) {
                var sCustom = String(aPriorityDirs[p] || "").trim().replace(/\\/g, "/");
                if (sCustom && (new DzDir(sCustom)).exists()) {
                    aSearchRoots.push(sCustom);
                }
            }
        }

        var bUsedPriorityOnly = aSearchRoots.length > 0;
        if (!bUsedPriorityOnly && oContentMgr) {
            var nDirs = oContentMgr.getNumContentDirectories();
            for (var d = 0; d < nDirs; d++) {
                var sMapped = String(oContentMgr.getContentDirectoryPath(d) || "").replace(/\\/g, "/");
                if (sMapped) aSearchRoots.push(sMapped);
            }
        }

        var aMatches = [];
        var nMaxMatches = nLimit || 25;
        var nScanned = 0;
        var nMaxScan = 4000;
        var nStartMs = Date.now();
        var nBudgetMs = 6000;
        var bTimedOut = false;

        for (var r = 0; r < aSearchRoots.length && aMatches.length < nMaxMatches && nScanned < nMaxScan; r++) {
            var sRoot = aSearchRoots[r];
            var aQueue = [""];
            while (aQueue.length > 0 && aMatches.length < nMaxMatches && nScanned < nMaxScan) {
                if ((Date.now() - nStartMs) > nBudgetMs) {
                    bTimedOut = true;
                    break;
                }
                var sRelDir = aQueue.shift();
                var sAbsDir = sRelDir ? (sRoot + "/" + sRelDir) : sRoot;
                var oDir = new DzDir(sAbsDir);
                if (!oDir.exists()) continue;

                var aFiles = oDir.entryList(["*.duf", "*.dsa", "*.dhdm"], DzDir.Files);
                for (var f = 0; f < aFiles.length && aMatches.length < nMaxMatches; f++) {
                    nScanned++;
                    if (sBridgeDir && (nScanned % 250 === 0)) {
                        writeHeartbeat(sBridgeDir);
                    }
                    var sRelFile = sRelDir ? (sRelDir + "/" + aFiles[f]) : aFiles[f];
                    var sLower = sRelFile.toLowerCase();

                    var bHit = (aCleanTokens.length === 0);
                    if (!bHit) {
                        bHit = true;
                        for (var k = 0; k < aCleanTokens.length; k++) {
                            if (sLower.indexOf(aCleanTokens[k]) === -1) {
                                bHit = false;
                                break;
                            }
                        }
                    }

                    if (bHit) {
                        aMatches.push({
                            fileName: aFiles[f],
                            relativePath: sRelFile,
                            fullPath: sRoot + "/" + sRelFile,
                            libraryRoot: sRoot
                        });
                    }
                }

                var aSubDirs = oDir.entryList(DzDir.Dirs | DzDir.NoDotAndDotDot);
                for (var sd = 0; sd < aSubDirs.length; sd++) {
                    var sSubName = aSubDirs[sd];
                    var sSubLower = sSubName.toLowerCase();
                    if (sSubLower === "data" || sSubLower === "runtime" || sSubLower === ".git" || sSubLower === "cloud" || sSubLower === "thumbnails") {
                        continue;
                    }
                    aQueue.push(sRelDir ? (sRelDir + "/" + sSubName) : sSubName);
                }
            }
            if (bTimedOut) break;
        }

        if (sBridgeDir) writeHeartbeat(sBridgeDir);
        return {
            query: sQuery,
            priorityLibrariesUsed: bUsedPriorityOnly,
            searchedRoots: aSearchRoots,
            scannedFiles: nScanned,
            timedOutAt6sCap: bTimedOut,
            matchCount: aMatches.length,
            matches: aMatches
        };
    }

    function normalizeKey(sText) {
        return String(sText || "").toLowerCase().replace(/[\s_]+/g, "");
    }

    function findTargetNode(sQuery) {
        var sQ = String(sQuery || "").trim().toLowerCase();
        var nTotal = Scene.getNumNodes();
        if (sQ) {
            var oPartial = null;
            for (var i = 0; i < nTotal; i++) {
                var oNode = Scene.getNode(i);
                if (!oNode) continue;
                var sName = String(oNode.getName() || "").toLowerCase();
                var sLabel = String(oNode.getLabel() || "").toLowerCase();
                if (sName === sQ || sLabel === sQ) {
                    return oNode;
                }
                if (!oPartial && (sName.indexOf(sQ) !== -1 || sLabel.indexOf(sQ) !== -1)) {
                    oPartial = oNode;
                }
            }
            if (oPartial) return oPartial;
        }

        var oPrimary = Scene.getPrimarySelection();
        if (oPrimary) return oPrimary;

        for (var j = 0; j < nTotal; j++) {
            var oCand = Scene.getNode(j);
            if (!oCand) continue;
            var bSkel = oCand.inherits("DzFigure") || oCand.inherits("DzSkeleton");
            if (bSkel && !oCand.getNodeParent()) {
                return oCand;
            }
        }
        return null;
    }

    function findPropertyOnNode(oNode, sPropQuery) {
        if (!oNode) return null;
        var sRaw = String(sPropQuery || "").trim().toLowerCase();
        var sNorm = normalizeKey(sPropQuery);
        var oObj = oNode.getObject();
        var oPartialMatch = null;

        if (oObj && typeof oObj.getNumModifiers === "function") {
            var nMods = oObj.getNumModifiers();
            for (var m = 0; m < nMods; m++) {
                var oMod = oObj.getModifier(m);
                if (!oMod) continue;
                var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
                if (!oChan) continue;
                var sN = String(oChan.getName() || "").toLowerCase();
                var sL = String(oChan.getLabel() || "").toLowerCase();
                if (sN === sRaw || sL === sRaw || normalizeKey(sN) === sNorm || normalizeKey(sL) === sNorm) {
                    return oChan;
                }
                if (!oPartialMatch && (sN.indexOf(sRaw) !== -1 || sL.indexOf(sRaw) !== -1)) {
                    oPartialMatch = oChan;
                }
            }
        }

        if (typeof oNode.getNumProperties === "function") {
            var nProps = oNode.getNumProperties();
            for (var p = 0; p < nProps; p++) {
                var oProp = oNode.getProperty(p);
                if (!oProp) continue;
                var sPN = String(oProp.getName() || "").toLowerCase();
                var sPL = String(oProp.getLabel() || "").toLowerCase();
                if (sPN === sRaw || sPL === sRaw || normalizeKey(sPN) === sNorm || normalizeKey(sPL) === sNorm) {
                    return oProp;
                }
                if (!oPartialMatch && (sPN.indexOf(sRaw) !== -1 || sPL.indexOf(sRaw) !== -1)) {
                    oPartialMatch = oProp;
                }
            }
        }
        return oPartialMatch;
    }

    function runSetMorphsAction(oPayload, hubPrint) {
        var oTarget = findTargetNode(oPayload.target || "");
        if (!oTarget) {
            throw new Error("Не найдена целевая фигура или узел в сцене DAZ.");
        }

        var aItems = [];
        if (oPayload.morphs instanceof Array) {
            aItems = oPayload.morphs;
        } else if (oPayload.morphs && typeof oPayload.morphs === "object") {
            for (var sKey in oPayload.morphs) {
                if (oPayload.morphs.hasOwnProperty(sKey)) {
                    aItems.push({ name: sKey, value: oPayload.morphs[sKey] });
                }
            }
        } else if (oPayload.name !== undefined && oPayload.value !== undefined) {
            aItems.push({ name: oPayload.name, value: oPayload.value, bone: oPayload.bone || "" });
        }

        if (aItems.length === 0) {
            throw new Error("Не переданы морфы или свойства (поле morphs пустое).");
        }

        var bDefaultClamp = (oPayload.clampToLimits !== false);
        var bResetOthers = (oPayload.resetOthers === true || oPayload.reset_others === true);
        var nStep = (typeof Scene.getTimeStep === "function") ? Scene.getTimeStep() : 160;
        if (nStep <= 0) nStep = 160;

        var nGlobalFrame = (oPayload.frame !== undefined && oPayload.frame !== null && isFinite(Number(oPayload.frame)))
            ? Number(oPayload.frame)
            : null;
        var nMaxFrame = (nGlobalFrame !== null && nGlobalFrame > 0) ? nGlobalFrame : 0;
        for (var kf = 0; kf < aItems.length; kf++) {
            var oKfItem = aItems[kf];
            if (oKfItem && oKfItem.frame !== undefined && oKfItem.frame !== null && isFinite(Number(oKfItem.frame))) {
                var nItemF = Number(oKfItem.frame);
                if (nItemF > nMaxFrame) nMaxFrame = nItemF;
            }
        }

        if (nMaxFrame > 0 && typeof Scene.getAnimRange === "function" && typeof Scene.setAnimRange === "function") {
            var oRange = Scene.getAnimRange();
            var nNeedEnd = Math.round(nMaxFrame * nStep);
            if (oRange && oRange.end < nNeedEnd) {
                Scene.setAnimRange(new DzTimeRange(oRange.start, nNeedEnd));
                hubPrint("Диапазон анимации расширен до кадра " + nMaxFrame);
            }
        }

        var aApplied = [];
        var aClamped = [];
        var aReset = [];
        var aMissing = [];
        var oAppliedPropNames = {};

        for (var i = 0; i < aItems.length; i++) {
            var oItem = aItems[i];
            if (!oItem || !oItem.name) continue;
            var oNode = oTarget;
            if (oItem.bone && typeof oTarget.findBone === "function") {
                var oBone = oTarget.findBone(String(oItem.bone));
                if (oBone) oNode = oBone;
            }
            var oProp = findPropertyOnNode(oNode, String(oItem.name));
            if (!oProp || typeof oProp.setValue !== "function") {
                aMissing.push(String(oItem.name));
                continue;
            }

            var nVal = Number(oItem.value);
            if (!isFinite(nVal)) {
                aMissing.push(String(oItem.name));
                continue;
            }

            var bItemClamp = (oItem.clampToLimits !== undefined) ? (oItem.clampToLimits !== false) : bDefaultClamp;
            if (bItemClamp) {
                var nOrig = nVal;
                var nPropMin = (typeof oProp.getMin === "function") ? oProp.getMin() : null;
                var nPropMax = (typeof oProp.getMax === "function") ? oProp.getMax() : null;
                if (nPropMin !== null && nPropMax !== null && isFinite(nPropMin) && isFinite(nPropMax) && nPropMax > nPropMin) {
                    if (nVal < nPropMin) nVal = nPropMin;
                    if (nVal > nPropMax) nVal = nPropMax;
                }
                if (oPayload.clampMin !== undefined && oPayload.clampMin !== null && isFinite(Number(oPayload.clampMin))) {
                    var nCMin = Number(oPayload.clampMin);
                    if (nVal < nCMin) nVal = nCMin;
                }
                if (oPayload.clampMax !== undefined && oPayload.clampMax !== null && isFinite(Number(oPayload.clampMax))) {
                    var nCMax = Number(oPayload.clampMax);
                    if (nVal > nCMax) nVal = nCMax;
                }
                if (Math.abs(nVal - nOrig) > 1e-6) {
                    aClamped.push(String(oProp.getName()) + ": " + nOrig + " -> " + nVal);
                }
            }

            var nItemFrame = (oItem.frame !== undefined && oItem.frame !== null && isFinite(Number(oItem.frame)))
                ? Number(oItem.frame)
                : nGlobalFrame;
            if (nItemFrame !== null) {
                var nTime = Math.round(nItemFrame * nStep);
                oProp.setValue(nTime, nVal);
            } else {
                oProp.setValue(nVal);
            }

            var sPropKey = String(oNode.getName() || "") + "::" + String(oProp.getName() || "");
            oAppliedPropNames[sPropKey] = true;

            var sDone = String(oNode.getLabel() || oNode.getName()) + "." + String(oProp.getLabel() || oProp.getName()) + " = " + nVal + (nItemFrame !== null ? (" @f" + nItemFrame) : "");
            aApplied.push(sDone);
            hubPrint("Применено: " + sDone);
        }

        if (bResetOthers) {
            var oTargetObj = oTarget.getObject();
            if (oTargetObj && typeof oTargetObj.getNumModifiers === "function") {
                var nMods = oTargetObj.getNumModifiers();
                for (var m = 0; m < nMods; m++) {
                    var oMod = oTargetObj.getModifier(m);
                    if (!oMod || !oMod.inherits("DzMorph")) continue;
                    var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
                    if (!oChan || typeof oChan.getValue !== "function" || typeof oChan.setValue !== "function") continue;
                    var sChanKey = String(oTarget.getName() || "") + "::" + String(oChan.getName() || "");
                    if (oAppliedPropNames[sChanKey]) continue;
                    var vCur = oChan.getValue();
                    if (typeof vCur === "number" && Math.abs(vCur) > 1e-4) {
                        if (nGlobalFrame !== null) {
                            oChan.setValue(Math.round(nGlobalFrame * nStep), 0.0);
                        } else {
                            oChan.setValue(0.0);
                        }
                        aReset.push(String(oChan.getName()));
                    }
                }
            }
        }

        return {
            target: String(oTarget.getLabel() || oTarget.getName()),
            applied: aApplied,
            clamped: aClamped,
            reset: aReset,
            notFound: aMissing
        };
    }

    function runLoadAndFitAction(oPayload, hubPrint) {
        var sPath = String(oPayload.path || "").trim();
        if (!sPath || !(new DzFileInfo(sPath)).exists()) {
            throw new Error("Файл не найден: " + sPath);
        }
        var oContentMgr = App.getContentMgr();
        if (!oContentMgr) {
            throw new Error("ContentMgr недоступен.");
        }

        var oTarget = findTargetNode(oPayload.target || "");
        if (oTarget) {
            Scene.selectAllNodes(false);
            oTarget.select(true);
        }

        var nBefore = Scene.getNumNodes();
        var bOk = oContentMgr.openFile(sPath, true);
        if (!bOk) {
            throw new Error("ContentMgr.openFile вернул false для " + sPath);
        }

        var bFit = (oPayload.fitTo !== false);
        var nAfter = Scene.getNumNodes();
        var aLoaded = [];
        var aFitted = [];

        for (var i = nBefore; i < nAfter; i++) {
            var oNew = Scene.getNode(i);
            if (!oNew) continue;
            var sNewLabel = String(oNew.getLabel() || oNew.getName());
            aLoaded.push(sNewLabel);
            if (bFit && oTarget && oNew !== oTarget && oNew.inherits("DzFigure") && typeof oNew.setFollowTarget === "function") {
                oNew.setFollowTarget(oTarget);
                aFitted.push(sNewLabel + " -> " + String(oTarget.getLabel() || oTarget.getName()));
                hubPrint("Fit To: " + sNewLabel + " -> " + String(oTarget.getLabel() || oTarget.getName()));
            }
        }

        hubPrint("Загружено объектов: " + aLoaded.length);
        return {
            path: sPath,
            target: oTarget ? String(oTarget.getLabel() || oTarget.getName()) : "",
            loadedNodes: aLoaded,
            fittedFigures: aFitted
        };
    }

    function clearControlKeysInRange(oCtrl, nStartTicks, nEndTicks) {
        if (!oCtrl || typeof oCtrl.getNumKeys !== "function" || typeof oCtrl.getKeyTime !== "function") {
            return 0;
        }
        var nRemoved = 0;
        var nTotalKeys = oCtrl.getNumKeys();
        for (var k = nTotalKeys - 1; k >= 0; k--) {
            var nT = oCtrl.getKeyTime(k);
            if (nT >= nStartTicks - 1 && nT <= nEndTicks + 1) {
                if (typeof oCtrl.deleteKeys === "function") {
                    oCtrl.deleteKeys(k, k);
                    nRemoved++;
                } else if (typeof oCtrl.removeKey === "function") {
                    oCtrl.removeKey(k);
                    nRemoved++;
                }
            }
        }
        return nRemoved;
    }

    function applyDazControlInterpolation(oCtrl, nTime, sInterp) {
        if (!oCtrl || !sInterp) return false;
        if (typeof oCtrl.getKeyIndex !== "function" || typeof oCtrl.setKeyInterpolation !== "function") {
            return false;
        }
        var nIdx = oCtrl.getKeyIndex(nTime);
        if (nIdx < 0) return false;

        var sMode = String(sInterp).toLowerCase();
        var vInterp = null;
        if (typeof DzFloatProperty !== "undefined") {
            if (sMode === "linear" && DzFloatProperty.LINEAR_INTERP !== undefined) vInterp = DzFloatProperty.LINEAR_INTERP;
            else if (sMode === "constant" && DzFloatProperty.CONSTANT_INTERP !== undefined) vInterp = DzFloatProperty.CONSTANT_INTERP;
            else if (DzFloatProperty.TCB_INTERP !== undefined) vInterp = DzFloatProperty.TCB_INTERP;
        }
        if (vInterp === null) {
            vInterp = (sMode === "linear") ? 1 : ((sMode === "constant") ? 2 : 0);
        }
        oCtrl.setKeyInterpolation(nIdx, vInterp);
        return true;
    }

    function applyDazBoneAxisValue(oNode, sAxisProp, nTime, nVal, sInterp, aAppliedList) {
        var oCtrl = findPropertyOnNode(oNode, sAxisProp);
        if (!oCtrl || typeof oCtrl.setValue !== "function") return false;
        oCtrl.setValue(nTime, nVal);
        if (sInterp) {
            applyDazControlInterpolation(oCtrl, nTime, sInterp);
        }
        aAppliedList.push(oCtrl);
        return true;
    }

    function runPoseAndKeyframeAction(oPayload, hubPrint) {
        var oTarget = findTargetNode(oPayload.target || "");
        if (!oTarget) {
            throw new Error("Не найден целевой персонаж или узел для позирования/анимации.");
        }

        var nFps = (oPayload.fps !== undefined && isFinite(Number(oPayload.fps)) && Number(oPayload.fps) > 0)
            ? Number(oPayload.fps)
            : 30;
        if (oPayload.fps !== undefined && typeof Scene.setTimeStep === "function") {
            Scene.setTimeStep(Math.round(TICKS_PER_SECOND / nFps));
        }

        var nStep = (typeof Scene.getTimeStep === "function") ? Scene.getTimeStep() : Math.round(TICKS_PER_SECOND / nFps);
        if (nStep <= 0) nStep = 160;

        var sInterp = String(oPayload.interpolation || "").trim();
        var bClearRange = (oPayload.clearRange === true || oPayload.resetRange === true);
        var bKeepFeetOnFloor = (oPayload.keepFeetOnFloor === true);
        var nFloorYCm = (typeof oPayload.floorZ === "number" && isFinite(oPayload.floorZ))
            ? (oPayload.floorZ * 100.0)
            : ((typeof oPayload.floorYCm === "number" && isFinite(oPayload.floorYCm)) ? oPayload.floorYCm : 0.0);

        // Собираем список записей (поддержка keyframes[], frames[], poses[], startPose/endPose или плоского объекта)
        var aKeys = [];
        var aRawSeq = null;
        if (oPayload.poses instanceof Array && oPayload.poses.length > 0) {
            aRawSeq = oPayload.poses;
        } else if (oPayload.frames instanceof Array && oPayload.frames.length > 0) {
            aRawSeq = oPayload.frames;
        } else if ((oPayload.startPose && typeof oPayload.startPose === "object") || (oPayload.endPose && typeof oPayload.endPose === "object")) {
            aRawSeq = [];
            if (oPayload.startPose && typeof oPayload.startPose === "object") {
                var oStartClone = { frame: oPayload.startPose.frame !== undefined ? oPayload.startPose.frame : 0 };
                for (var sSk in oPayload.startPose) {
                    if (oPayload.startPose.hasOwnProperty(sSk) && sSk !== "frame") oStartClone[sSk] = oPayload.startPose[sSk];
                }
                aRawSeq.push(oStartClone);
            }
            if (oPayload.endPose && typeof oPayload.endPose === "object") {
                var oEndClone = { frame: oPayload.endPose.frame !== undefined ? oPayload.endPose.frame : 30 };
                for (var sEk in oPayload.endPose) {
                    if (oPayload.endPose.hasOwnProperty(sEk) && sEk !== "frame") oEndClone[sEk] = oPayload.endPose[sEk];
                }
                aRawSeq.push(oEndClone);
            }
        }

        if (aRawSeq !== null) {
            for (var p = 0; p < aRawSeq.length; p++) {
                var oPoseItem = aRawSeq[p];
                if (!oPoseItem || typeof oPoseItem !== "object") continue;
                var nPoseFrame = Number(oPoseItem.frame !== undefined ? oPoseItem.frame : (p * 15));

                if (oPoseItem.rootLocation instanceof Array && oPoseItem.rootLocation.length === 3) {
                    aKeys.push({
                        frame: nPoseFrame,
                        properties: {
                            XTranslate: Number(oPoseItem.rootLocation[0]),
                            YTranslate: Number(oPoseItem.rootLocation[1]),
                            ZTranslate: Number(oPoseItem.rootLocation[2])
                        }
                    });
                }

                if (oPoseItem.bones instanceof Array) {
                    for (var bi = 0; bi < oPoseItem.bones.length; bi++) {
                        var oBoneArrItem = oPoseItem.bones[bi];
                        if (!oBoneArrItem || typeof oBoneArrItem !== "object" || !oBoneArrItem.bone) continue;
                        var oArrCopy = { frame: oBoneArrItem.frame !== undefined ? oBoneArrItem.frame : nPoseFrame, bone: oBoneArrItem.bone };
                        if (oBoneArrItem.rotationDeg instanceof Array && oBoneArrItem.rotationDeg.length === 3) {
                            oArrCopy.XRotate = Number(oBoneArrItem.rotationDeg[0]);
                            oArrCopy.YRotate = Number(oBoneArrItem.rotationDeg[1]);
                            oArrCopy.ZRotate = Number(oBoneArrItem.rotationDeg[2]);
                        }
                        for (var sBak in oBoneArrItem) {
                            if (oBoneArrItem.hasOwnProperty(sBak) && sBak !== "rotationDeg" && sBak !== "frame" && sBak !== "bone") {
                                oArrCopy[sBak] = oBoneArrItem[sBak];
                            }
                        }
                        aKeys.push(oArrCopy);
                    }
                } else if (oPoseItem.bones && typeof oPoseItem.bones === "object") {
                    for (var sBoneKey in oPoseItem.bones) {
                        if (!oPoseItem.bones.hasOwnProperty(sBoneKey)) continue;
                        var vBoneSpec = oPoseItem.bones[sBoneKey];
                        if (vBoneSpec instanceof Array && vBoneSpec.length === 3) {
                            aKeys.push({
                                frame: nPoseFrame,
                                bone: sBoneKey,
                                XRotate: Number(vBoneSpec[0]),
                                YRotate: Number(vBoneSpec[1]),
                                ZRotate: Number(vBoneSpec[2])
                            });
                        } else if (vBoneSpec && typeof vBoneSpec === "object") {
                            var oCopy = { frame: nPoseFrame, bone: sBoneKey };
                            if (vBoneSpec.rotationDeg instanceof Array && vBoneSpec.rotationDeg.length === 3) {
                                oCopy.XRotate = Number(vBoneSpec.rotationDeg[0]);
                                oCopy.YRotate = Number(vBoneSpec.rotationDeg[1]);
                                oCopy.ZRotate = Number(vBoneSpec.rotationDeg[2]);
                            }
                            for (var sBk in vBoneSpec) {
                                if (vBoneSpec.hasOwnProperty(sBk) && sBk !== "rotationDeg") {
                                    oCopy[sBk] = vBoneSpec[sBk];
                                }
                            }
                            aKeys.push(oCopy);
                        }
                    }
                } else {
                    aKeys.push(oPoseItem);
                }
            }
        } else if (oPayload.keyframes instanceof Array) {
            aKeys = oPayload.keyframes;
        } else {
            aKeys = [oPayload];
        }

        var nMinFrame = null;
        var nMaxFrame = 0;
        var oDistinctFramesMap = {};
        var aDistinctFrames = [];

        for (var k = 0; k < aKeys.length; k++) {
            var nF = Number(aKeys[k].frame || 0);
            if (!isFinite(nF)) nF = 0;
            if (nMinFrame === null || nF < nMinFrame) nMinFrame = nF;
            if (nF > nMaxFrame) nMaxFrame = nF;
            if (!oDistinctFramesMap[nF]) {
                oDistinctFramesMap[nF] = true;
                aDistinctFrames.push(nF);
            }
        }
        if (nMinFrame === null) nMinFrame = 0;
        aDistinctFrames.sort(function (a, b) { return a - b; });

        if (nMaxFrame > 0 && typeof Scene.getAnimRange === "function" && typeof Scene.setAnimRange === "function") {
            var oRange = Scene.getAnimRange();
            var nNeedEnd = Math.round(nMaxFrame * nStep);
            if (oRange && oRange.end < nNeedEnd) {
                Scene.setAnimRange(new DzTimeRange(oRange.start, nNeedEnd));
                hubPrint("Диапазон анимации расширен до кадра " + nMaxFrame);
            }
        }

        if (bClearRange) {
            var nStartTicks = Math.round(nMinFrame * nStep);
            var nEndTicks = Math.round(nMaxFrame * nStep);
            var nRemoved = 0;
            var aClearedNodes = {};
            for (var c = 0; c < aKeys.length; c++) {
                var oClearTarget = oTarget;
                if (aKeys[c] && aKeys[c].bone) {
                    var oCb = (typeof oTarget.findBone === "function") ? oTarget.findBone(String(aKeys[c].bone)) : null;
                    if (oCb) oClearTarget = oCb;
                }
                var sCk = String(oClearTarget.getName() || "");
                if (aClearedNodes[sCk]) continue;
                aClearedNodes[sCk] = true;
                var aRotNames = ["XRotate", "YRotate", "ZRotate", "XTranslate", "YTranslate", "ZTranslate"];
                for (var rn = 0; rn < aRotNames.length; rn++) {
                    var oClearCtrl = findPropertyOnNode(oClearTarget, aRotNames[rn]);
                    if (oClearCtrl) nRemoved += clearControlKeysInRange(oClearCtrl, nStartTicks, nEndTicks);
                }
            }
            if (nRemoved > 0 && hubPrint) {
                hubPrint("Очищено старых ключей в диапазоне " + nMinFrame + ".." + nMaxFrame + ": " + nRemoved);
            }
        }

        var aSkipKeys = { target: true, frame: true, bone: true, action: true, id: true, tool: true, properties: true, label: true, fps: true, interpolation: true, clearRange: true, resetRange: true, keepFeetOnFloor: true, floorZ: true, floorYCm: true };
        var nAppliedCount = 0;
        var aErrors = [];
        var aTouchedControls = [];

        for (var i = 0; i < aKeys.length; i++) {
            var oEntry = aKeys[i];
            if (!oEntry) continue;
            var nFrame = Number(oEntry.frame || 0);
            var nTime = Math.round(nFrame * nStep);

            var oNode = oTarget;
            if (oEntry.bone) {
                if (typeof oTarget.findBone === "function") {
                    var oFoundBone = oTarget.findBone(String(oEntry.bone));
                    oNode = oFoundBone || findTargetNode(String(oEntry.bone));
                } else {
                    oNode = findTargetNode(String(oEntry.bone));
                }
                if (!oNode) {
                    aErrors.push("Кость не найдена: " + oEntry.bone);
                    continue;
                }
            }

            if (oEntry.rotationDeg instanceof Array && oEntry.rotationDeg.length === 3) {
                var aAxes = ["XRotate", "YRotate", "ZRotate"];
                for (var ax = 0; ax < 3; ax++) {
                    if (applyDazBoneAxisValue(oNode, aAxes[ax], nTime, Number(oEntry.rotationDeg[ax]), sInterp, aTouchedControls)) {
                        nAppliedCount++;
                    }
                }
            }

            var oPropsMap = (oEntry.properties && typeof oEntry.properties === "object") ? oEntry.properties : oEntry;
            for (var sProp in oPropsMap) {
                if (!oPropsMap.hasOwnProperty(sProp) || aSkipKeys[sProp] || sProp === "rotationDeg") continue;
                var vRaw = oPropsMap[sProp];
                if (typeof vRaw !== "number") continue;

                var oCtrl = findPropertyOnNode(oNode, sProp);
                if (!oCtrl || typeof oCtrl.setValue !== "function") {
                    aErrors.push(String(oNode.getName()) + "." + sProp);
                    continue;
                }
                oCtrl.setValue(nTime, Number(vRaw));
                if (sInterp) {
                    applyDazControlInterpolation(oCtrl, nTime, sInterp);
                }
                aTouchedControls.push(oCtrl);
                nAppliedCount++;
            }
        }

        var aFloorAdjustments = [];
        if (bKeepFeetOnFloor) {
            var aCheckNodes = [oTarget];
            var aShoes = collectAttachedWardrobeItems(oTarget, "shoes");
            for (var sh = 0; sh < aShoes.length; sh++) {
                if (aShoes[sh].visible) aCheckNodes.push(aShoes[sh].nodeRef);
            }
            var oYCtrl = (typeof oTarget.getYPosControl === "function") ? oTarget.getYPosControl() : findPropertyOnNode(oTarget, "YTranslate");
            var nPrevTime = (typeof Scene.getTime === "function") ? Scene.getTime() : 0;
            for (var df = 0; df < aDistinctFrames.length; df++) {
                var nFr = aDistinctFrames[df];
                var nFrTime = Math.round(nFr * nStep);
                if (typeof Scene.setTime === "function") {
                    Scene.setTime(nFrTime);
                }
                if (typeof processEvents === "function") {
                    processEvents();
                }
                var nMinY = measureMinWorldYCm(aCheckNodes);
                if (nMinY !== null && Math.abs(nMinY - nFloorYCm) > 0.1 && oYCtrl && typeof oYCtrl.getValue === "function" && typeof oYCtrl.setValue === "function") {
                    var nDelta = nFloorYCm - nMinY;
                    var nCurY = oYCtrl.getValue(nFrTime);
                    oYCtrl.setValue(nFrTime, nCurY + nDelta);
                    if (sInterp) {
                        applyDazControlInterpolation(oYCtrl, nFrTime, sInterp);
                    }
                    aFloorAdjustments.push({ frame: nFr, deltaCm: Math.round(nDelta * 100) / 100 });
                }
            }
            if (typeof Scene.setTime === "function") {
                Scene.setTime(nPrevTime);
            }
        }

        hubPrint("Установлено значений/ключей: " + nAppliedCount + " (" + nFps + " FPS" + (sInterp ? (", interp=" + sInterp) : "") + ")" + (aErrors.length ? " (пропущено: " + aErrors.length + ")" : ""));
        return {
            fps: nFps,
            frames: aDistinctFrames,
            interpolation: sInterp || "TCB",
            keepFeetOnFloor: bKeepFeetOnFloor,
            floorAdjustments: aFloorAdjustments,
            appliedCount: nAppliedCount,
            missing: aErrors
        };
    }

    function safeSolverFloat(v, nFallback) {
        var n = Number(v);
        return isFinite(n) ? n : nFallback;
    }

    function dazVecToSolverObj(oVec) {
        if (!oVec) return { x: 0, y: 0, z: 0 };
        return {
            x: safeSolverFloat(oVec.x, 0),
            y: safeSolverFloat(oVec.y, 0),
            z: safeSolverFloat(oVec.z, 0)
        };
    }

    function dazQuatToSolverObj(oQuat) {
        if (!oQuat) return { x: 0, y: 0, z: 0, w: 1 };
        var x = safeSolverFloat(oQuat.x, 0);
        var y = safeSolverFloat(oQuat.y, 0);
        var z = safeSolverFloat(oQuat.z, 0);
        var w = safeSolverFloat(oQuat.w, 1);
        var len = Math.sqrt(x * x + y * y + z * z + w * w);
        if (len < 1e-8) return { x: 0, y: 0, z: 0, w: 1 };
        return { x: x / len, y: y / len, z: z / len, w: w / len };
    }

    function findMainCharacterFigureDaz(sTargetHint) {
        var oHintNode = sTargetHint ? findTargetNode(sTargetHint) : null;
        if (oHintNode && (oHintNode.inherits("DzFigure") || oHintNode.inherits("DzSkeleton"))) {
            return oHintNode;
        }
        var oPrimary = Scene.getPrimarySelection();
        if (oPrimary) {
            var oWalk = oPrimary;
            while (oWalk) {
                if (oWalk.inherits("DzFigure") || oWalk.inherits("DzSkeleton")) {
                    var oFollowPrimary = (typeof oWalk.getFollowTarget === "function") ? oWalk.getFollowTarget() : null;
                    if (!oFollowPrimary) return oWalk;
                    return oFollowPrimary;
                }
                oWalk = (typeof oWalk.getNodeParent === "function") ? oWalk.getNodeParent() : null;
            }
        }
        var nTotal = Scene.getNumNodes();
        var oFirstFig = null;
        for (var i = 0; i < nTotal; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode) continue;
            if (oNode.inherits("DzFigure") || oNode.inherits("DzSkeleton")) {
                if (!oFirstFig) oFirstFig = oNode;
                var oFollow = (typeof oNode.getFollowTarget === "function") ? oNode.getFollowTarget() : null;
                if (!oFollow) return oNode;
            }
        }
        return oFirstFig || oHintNode;
    }

    function detectDazSkeletonTypeString(oFigure, sHint) {
        var sHintStr = String(sHint || "").trim();
        var sHay = (oFigure ? (String(oFigure.getName() || "") + " " + String(oFigure.getLabel() || "")) : "").toLowerCase();
        var bIsMale = (sHay.indexOf("male") !== -1 && sHay.indexOf("female") === -1)
            || sHay.indexOf("michael") !== -1
            || sHay.indexOf("lucas") !== -1
            || sHay.indexOf("gianni") !== -1
            || sHay.indexOf("leo") !== -1;

        if (sHay.indexOf("genesis 9") !== -1 || sHay.indexOf("genesis9") !== -1 || sHay.indexOf("g9") !== -1) {
            return "Genesis9";
        }
        if (sHay.indexOf("genesis 8") !== -1 || sHay.indexOf("genesis8") !== -1 || sHay.indexOf("g8") !== -1) {
            return bIsMale ? "Genesis8Male" : "Genesis8Female";
        }
        if (sHay.indexOf("genesis 3") !== -1 || sHay.indexOf("genesis3") !== -1 || sHay.indexOf("g3") !== -1) {
            return bIsMale ? "Genesis3Male" : "Genesis3Female";
        }
        if (sHay.indexOf("genesis 2") !== -1 || sHay.indexOf("genesis2") !== -1 || sHay.indexOf("g2") !== -1) {
            return bIsMale ? "Genesis2Male" : "Genesis2Female";
        }
        if (sHay.indexOf("genesis") !== -1) {
            if (oFigure && typeof oFigure.findBone === "function") {
                if (oFigure.findBone("l_upperarm")) return "Genesis9";
                if (oFigure.findBone("lShldrBend")) return bIsMale ? "Genesis8Male" : "Genesis8Female";
            }
            return "Genesis1";
        }
        if (oFigure && typeof oFigure.findBone === "function") {
            if (oFigure.findBone("l_upperarm")) return "Genesis9";
            if (oFigure.findBone("lShldrBend")) return "Genesis8Female";
            if (oFigure.findBone("lShldr")) return "Genesis1";
        }
        return sHintStr || "Genesis8Female";
    }

    function collectMorphTargetsFromDazNode(oNode, bIsClothingMesh, aOut, nMaxCount) {
        if (!oNode || aOut.length >= nMaxCount) return;
        var oObj = (typeof oNode.getObject === "function") ? oNode.getObject() : null;
        if (!oObj || typeof oObj.getNumModifiers !== "function") return;
        var sMeshName = String(oNode.getName() || oNode.getLabel() || "");
        var nMods = oObj.getNumModifiers();
        var oSeen = {};
        for (var m = 0; m < nMods && aOut.length < nMaxCount; m++) {
            var oMod = oObj.getModifier(m);
            if (!oMod) continue;
            var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
            if (!oChan || typeof oChan.getValue !== "function") continue;
            var sMorphName = String(oChan.getName() || "");
            if (!sMorphName || oSeen[sMorphName]) continue;
            var vVal = oChan.getValue();
            if (typeof vVal !== "number") continue;
            var sLower = sMorphName.toLowerCase();
            var bRelevant = (Math.abs(vVal) > 1e-4)
                || (sLower.indexOf("jcm") !== -1)
                || (sLower.indexOf("ctrl") !== -1)
                || (sLower.indexOf("breath") !== -1)
                || (sLower.indexOf("fold") !== -1)
                || (sLower.indexOf("creas") !== -1)
                || bIsClothingMesh;
            if (!bRelevant) continue;
            oSeen[sMorphName] = true;
            aOut.push({
                mesh_name: sMeshName,
                morph_name: sMorphName,
                value: safeSolverFloat(vVal, 0),
                is_clothing_mesh: bIsClothingMesh
            });
        }
    }

    function runCaptureScenePoseHierarchyAction(oPayload, hubPrint) {
        var sTargetHint = String(oPayload.target || oPayload.armatureName || "").trim();
        var oFigure = findMainCharacterFigureDaz(sTargetHint);
        if (!oFigure) {
            throw new Error("Активная фигура (DzFigure) для capture_scene_pose_hierarchy не найдена.");
        }

        var nStep = (typeof Scene.getTimeStep === "function") ? Scene.getTimeStep() : 160;
        if (nStep <= 0) nStep = 160;

        var sSkeletonType = detectDazSkeletonTypeString(oFigure, oPayload.skeletonHint);
        var aBonesOut = [];
        var oBonePosByName = {};
        var aRawBones = (typeof oFigure.getAllBones === "function") ? oFigure.getAllBones() : [];

        for (var i = 0; i < aRawBones.length; i++) {
            var oBone = aRawBones[i];
            if (!oBone) continue;
            var sBoneName = String(oBone.getName() || "");
            if (!sBoneName) continue;
            var oParent = (typeof oBone.getNodeParent === "function") ? oBone.getNodeParent() : null;
            var sParentName = (oParent && oParent !== oFigure) ? String(oParent.getName() || "") : null;
            var oWPos = (typeof oBone.getWSPos === "function") ? oBone.getWSPos() : null;
            var oWRot = (typeof oBone.getWSRot === "function") ? oBone.getWSRot() : null;
            var oLPos = (typeof oBone.getLocalPos === "function") ? oBone.getLocalPos() : null;
            var oLRot = (typeof oBone.getLocalRot === "function") ? oBone.getLocalRot() : null;
            var oScaleCtrl = (typeof oBone.getScaleControl === "function") ? oBone.getScaleControl() : null;
            var nUniformScale = (oScaleCtrl && typeof oScaleCtrl.getValue === "function") ? safeSolverFloat(oScaleCtrl.getValue(), 1) : 1;

            var oWPosObj = dazVecToSolverObj(oWPos);
            oBonePosByName[sBoneName] = oWPosObj;

            var nCalLenCm = 0;
            if (sParentName && oBonePosByName[sParentName]) {
                var oP = oBonePosByName[sParentName];
                var dx = oWPosObj.x - oP.x;
                var dy = oWPosObj.y - oP.y;
                var dz = oWPosObj.z - oP.z;
                nCalLenCm = Math.sqrt(dx * dx + dy * dy + dz * dz);
            }

            aBonesOut.push({
                name: sBoneName,
                parent_name: sParentName,
                world_position: oWPosObj,
                world_rotation: dazQuatToSolverObj(oWRot),
                local_position: dazVecToSolverObj(oLPos),
                local_rotation: dazQuatToSolverObj(oLRot),
                scale: { x: nUniformScale, y: nUniformScale, z: nUniformScale },
                calibrated_length_cm: Math.round(nCalLenCm * 1000) / 1000
            });
        }

        // Повторно уточним calibrated_length_cm для костей, чей родитель шёл позже
        for (var bi = 0; bi < aBonesOut.length; bi++) {
            var oEntry = aBonesOut[bi];
            if (oEntry.calibrated_length_cm === 0 && oEntry.parent_name && oBonePosByName[oEntry.parent_name]) {
                var oParentPos = oBonePosByName[oEntry.parent_name];
                var ddx = oEntry.world_position.x - oParentPos.x;
                var ddy = oEntry.world_position.y - oParentPos.y;
                var ddz = oEntry.world_position.z - oParentPos.z;
                oEntry.calibrated_length_cm = Math.round(Math.sqrt(ddx * ddx + ddy * ddy + ddz * ddz) * 1000) / 1000;
            }
        }

        // Собираем ключевые кадры с костей, если на таймлайне уже есть позы
        var oKeyFrameTicks = {};
        for (var kb = 0; kb < aRawBones.length; kb++) {
            var oKBone = aRawBones[kb];
            if (!oKBone || typeof oKBone.getXRotControl !== "function") continue;
            var aCtrls = [oKBone.getXRotControl(), oKBone.getYRotControl(), oKBone.getZRotControl()];
            for (var ci = 0; ci < aCtrls.length; ci++) {
                var oCtrl = aCtrls[ci];
                if (!oCtrl || typeof oCtrl.getNumKeys !== "function") continue;
                var nKeys = Math.min(oCtrl.getNumKeys(), 64);
                for (var kk = 0; kk < nKeys; kk++) {
                    var nKT = oCtrl.getKeyTime(kk);
                    var nFrameIdx = Math.round(nKT / nStep);
                    oKeyFrameTicks[nFrameIdx] = nKT;
                }
            }
        }

        var aFrameNums = [];
        for (var sFn in oKeyFrameTicks) {
            if (oKeyFrameTicks.hasOwnProperty(sFn)) aFrameNums.push(Number(sFn));
        }
        aFrameNums.sort(function (a, b) { return a - b; });
        if (aFrameNums.length > 24) aFrameNums = aFrameNums.slice(0, 24);

        var aKeyframePoses = [];
        for (var fi = 0; fi < aFrameNums.length; fi++) {
            var nFr = aFrameNums[fi];
            var nTick = oKeyFrameTicks[nFr];
            var oPoseBones = {};
            for (var pb = 0; pb < aRawBones.length; pb++) {
                var oPBone = aRawBones[pb];
                if (!oPBone) continue;
                var sPName = String(oPBone.getName() || "");
                if (!sPName) continue;
                var oLRotT = (typeof oPBone.getLocalRot === "function") ? oPBone.getLocalRot(nTick) : null;
                var oLPosT = (typeof oPBone.getLocalPos === "function") ? oPBone.getLocalPos(nTick) : null;
                oPoseBones[sPName] = {
                    local_position: dazVecToSolverObj(oLPosT),
                    local_rotation: dazQuatToSolverObj(oLRotT)
                };
            }
            aKeyframePoses.push({ frame: nFr, bones: oPoseBones });
        }

        // Собираем пропсы и одежду/морфы тела и одежды
        var aPropNodes = [];
        var aMorphTargets = [];
        collectMorphTargetsFromDazNode(oFigure, false, aMorphTargets, 450);

        var aAllNodes = Scene.getNodeList();
        for (var ni = 0; ni < aAllNodes.length; ni++) {
            var oNode = aAllNodes[ni];
            if (!oNode || oNode === oFigure) continue;
            if (oNode.inherits("DzBone") || oNode.inherits("DzCamera") || oNode.inherits("DzLight")) continue;

            var bIsFig = oNode.inherits("DzFigure") || oNode.inherits("DzSkeleton");
            var oFollowTgt = (bIsFig && typeof oNode.getFollowTarget === "function") ? oNode.getFollowTarget() : null;
            if (oFollowTgt === oFigure) {
                collectMorphTargetsFromDazNode(oNode, true, aMorphTargets, 600);
                continue;
            }

            if (!oNode.isVisible()) continue;
            var oPropParent = (typeof oNode.getNodeParent === "function") ? oNode.getNodeParent() : null;
            var oPropWPos = (typeof oNode.getWSPos === "function") ? oNode.getWSPos() : null;
            var oPropWRot = (typeof oNode.getWSRot === "function") ? oNode.getWSRot() : null;
            aPropNodes.push({
                name: String(oNode.getName() || ""),
                parent_name: oPropParent ? String(oPropParent.getName() || "") : null,
                world_position: dazVecToSolverObj(oPropWPos),
                world_rotation: dazQuatToSolverObj(oPropWRot),
                scale: { x: 1, y: 1, z: 1 }
            });
        }

        if (hubPrint) {
            hubPrint("DAZ capture_scene_pose_hierarchy: костей=" + aBonesOut.length + ", пропсов=" + aPropNodes.length + ", морфов=" + aMorphTargets.length);
        }

        return {
            active_station: "DAZ",
            skeleton_type: sSkeletonType,
            archetype: "humanoid",
            armature_name: String(oFigure.getName() || oFigure.getLabel() || "Genesis"),
            bones: aBonesOut,
            keyframe_poses: aKeyframePoses,
            prop_nodes: aPropNodes,
            morph_targets: aMorphTargets
        };
    }

    function runApplyBakedAnimationAction(oPayload, hubPrint) {
        var oFigure = findMainCharacterFigureDaz(String(oPayload.target || "").trim());
        if (!oFigure) {
            throw new Error("Активная фигура (DzFigure) для apply_baked_animation не найдена.");
        }

        var aFrames = oPayload.frames;
        if (!(aFrames instanceof Array) || aFrames.length === 0) {
            throw new Error("apply_baked_animation требует непустой массив frames.");
        }

        var nFps = (oPayload.fps !== undefined && isFinite(Number(oPayload.fps)) && Number(oPayload.fps) > 0)
            ? Number(oPayload.fps)
            : 30;
        if (typeof Scene.setTimeStep === "function") {
            Scene.setTimeStep(Math.round(TICKS_PER_SECOND / nFps));
        }
        var nStep = (typeof Scene.getTimeStep === "function") ? Scene.getTimeStep() : Math.round(TICKS_PER_SECOND / nFps);
        if (nStep <= 0) nStep = 160;

        var nMinFrame = Number(oPayload.start_frame !== undefined ? oPayload.start_frame : aFrames[0].frame || 0);
        var nMaxFrame = Number(oPayload.end_frame !== undefined ? oPayload.end_frame : aFrames[aFrames.length - 1].frame || 0);
        for (var fi = 0; fi < aFrames.length; fi++) {
            var nCurF = Number(aFrames[fi].frame || 0);
            if (nCurF < nMinFrame) nMinFrame = nCurF;
            if (nCurF > nMaxFrame) nMaxFrame = nCurF;
        }
        if (nMaxFrame > 0 && typeof Scene.getAnimRange === "function" && typeof Scene.setAnimRange === "function") {
            var oRange = Scene.getAnimRange();
            var nNeedEnd = Math.round(nMaxFrame * nStep);
            if (oRange && oRange.end < nNeedEnd) {
                Scene.setAnimRange(new DzTimeRange(oRange.start, nNeedEnd));
            }
        }

        // Предварительное кэширование словарей DzNode и DzProperty ДО цикла по кадрам (требование производительности)
        var oBoneNodeCache = {};
        var oBoneNodeLower = {};
        var oBoneCtrlCache = {};
        if (typeof oFigure.getAllBones === "function") {
            var aFigBones = oFigure.getAllBones();
            for (var bIdx = 0; bIdx < aFigBones.length; bIdx++) {
                var oB = aFigBones[bIdx];
                if (!oB) continue;
                var sBN = String(oB.getName() || "");
                if (!sBN) continue;
                oBoneNodeCache[sBN] = oB;
                oBoneNodeLower[sBN.toLowerCase()] = oB;
            }
        }

        var oPropNodeCache = {};
        var oPropNodeLower = {};
        var oMorphCtrlCache = {};
        var oMorphCtrlLower = {};

        function registerModifiersForCache(oNode) {
            if (!oNode) return;
            var oObj = (typeof oNode.getObject === "function") ? oNode.getObject() : null;
            if (!oObj || typeof oObj.getNumModifiers !== "function") return;
            var nMods = oObj.getNumModifiers();
            for (var m = 0; m < nMods; m++) {
                var oMod = oObj.getModifier(m);
                if (!oMod) continue;
                var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
                if (!oChan || typeof oChan.setValue !== "function") continue;
                var sMN = String(oChan.getName() || "");
                if (!sMN) continue;
                if (!oMorphCtrlCache[sMN]) oMorphCtrlCache[sMN] = [];
                oMorphCtrlCache[sMN].push(oChan);
                var sMNL = sMN.toLowerCase();
                if (!oMorphCtrlLower[sMNL]) oMorphCtrlLower[sMNL] = oMorphCtrlCache[sMN];
            }
        }

        registerModifiersForCache(oFigure);
        var aSceneNodes = Scene.getNodeList();
        for (var sn = 0; sn < aSceneNodes.length; sn++) {
            var oSN = aSceneNodes[sn];
            if (!oSN || oSN === oFigure) continue;
            if (oSN.inherits("DzBone") || oSN.inherits("DzCamera") || oSN.inherits("DzLight")) continue;
            var bFig = oSN.inherits("DzFigure") || oSN.inherits("DzSkeleton");
            if (bFig && typeof oSN.getFollowTarget === "function" && oSN.getFollowTarget() === oFigure) {
                registerModifiersForCache(oSN);
            }
            var sSName = String(oSN.getName() || "");
            if (sSName) {
                oPropNodeCache[sSName] = oSN;
                oPropNodeLower[sSName.toLowerCase()] = oSN;
            }
        }

        function getOrCacheBoneControls(sBoneName) {
            if (oBoneCtrlCache.hasOwnProperty(sBoneName)) return oBoneCtrlCache[sBoneName];
            var oBN = oBoneNodeCache[sBoneName] || oBoneNodeLower[sBoneName.toLowerCase()] || null;
            if (!oBN && typeof oFigure.findBone === "function") {
                oBN = oFigure.findBone(sBoneName);
            }
            if (!oBN) {
                oBoneCtrlCache[sBoneName] = null;
                return null;
            }
            var oParentB = (typeof oBN.getNodeParent === "function") ? oBN.getNodeParent() : null;
            var oBundle = {
                node: oBN,
                isRoot: (!oParentB || oParentB === oFigure || sBoneName === "hip" || sBoneName === "pelvis"),
                xRot: (typeof oBN.getXRotControl === "function") ? oBN.getXRotControl() : findPropertyOnNode(oBN, "XRotate"),
                yRot: (typeof oBN.getYRotControl === "function") ? oBN.getYRotControl() : findPropertyOnNode(oBN, "YRotate"),
                zRot: (typeof oBN.getZRotControl === "function") ? oBN.getZRotControl() : findPropertyOnNode(oBN, "ZRotate"),
                xTrans: (typeof oBN.getXPosControl === "function") ? oBN.getXPosControl() : findPropertyOnNode(oBN, "XTranslate"),
                yTrans: (typeof oBN.getYPosControl === "function") ? oBN.getYPosControl() : findPropertyOnNode(oBN, "YTranslate"),
                zTrans: (typeof oBN.getZPosControl === "function") ? oBN.getZPosControl() : findPropertyOnNode(oBN, "ZTranslate")
            };
            oBoneCtrlCache[sBoneName] = oBundle;
            return oBundle;
        }

        var bClearRange = (oPayload.clear_range !== false);
        var nStartTicks = Math.round(nMinFrame * nStep);
        var nEndTicks = Math.round(nMaxFrame * nStep);
        var oClearedCtrls = {};
        if (bClearRange) {
            for (var bKey in oBoneNodeCache) {
                if (!oBoneNodeCache.hasOwnProperty(bKey)) continue;
                var oBundleClr = getOrCacheBoneControls(bKey);
                if (!oBundleClr) continue;
                var aBC = [oBundleClr.xRot, oBundleClr.yRot, oBundleClr.zRot, oBundleClr.xTrans, oBundleClr.yTrans, oBundleClr.zTrans];
                for (var bci = 0; bci < aBC.length; bci++) {
                    if (aBC[bci]) clearControlKeysInRange(aBC[bci], nStartTicks, nEndTicks);
                }
            }
        }

        var nBoneKeys = 0;
        var nPropKeys = 0;
        var nMorphKeys = 0;
        var oMissingBones = {};
        var oMissingProps = {};

        for (var f = 0; f < aFrames.length; f++) {
            var oFr = aFrames[f];
            if (!oFr || typeof oFr !== "object") continue;
            var nTime = Math.round(Number(oFr.frame || 0) * nStep);

            if (oFr.bones && typeof oFr.bones === "object") {
                for (var sBName in oFr.bones) {
                    if (!oFr.bones.hasOwnProperty(sBName)) continue;
                    var oBData = oFr.bones[sBName];
                    if (!oBData) continue;
                    var oBCache = getOrCacheBoneControls(sBName);
                    if (!oBCache) {
                        oMissingBones[sBName] = true;
                        continue;
                    }

                    var bAppliedRot = false;
                    if (oBData.local_rotation && typeof oBCache.node.setLocalRot === "function" && typeof DzQuat !== "undefined") {
                        try {
                            var oLR = oBData.local_rotation;
                            var oQuat = new DzQuat(safeSolverFloat(oLR.x, 0), safeSolverFloat(oLR.y, 0), safeSolverFloat(oLR.z, 0), safeSolverFloat(oLR.w, 1), true);
                            oBCache.node.setLocalRot(nTime, oQuat);
                            bAppliedRot = true;
                            nBoneKeys++;
                        } catch (errQuat) {
                            bAppliedRot = false;
                        }
                    }
                    if (!bAppliedRot && oBData.rotation_euler_deg) {
                        var oDeg = oBData.rotation_euler_deg;
                        if (oBCache.xRot && typeof oBCache.xRot.setValue === "function") oBCache.xRot.setValue(nTime, safeSolverFloat(oDeg.x, 0));
                        if (oBCache.yRot && typeof oBCache.yRot.setValue === "function") oBCache.yRot.setValue(nTime, safeSolverFloat(oDeg.y, 0));
                        if (oBCache.zRot && typeof oBCache.zRot.setValue === "function") oBCache.zRot.setValue(nTime, safeSolverFloat(oDeg.z, 0));
                        nBoneKeys++;
                    }

                    if (oBCache.isRoot && oBData.local_position) {
                        var oLP = oBData.local_position;
                        if (oBCache.xTrans && typeof oBCache.xTrans.setValue === "function") oBCache.xTrans.setValue(nTime, safeSolverFloat(oLP.x, 0));
                        if (oBCache.yTrans && typeof oBCache.yTrans.setValue === "function") oBCache.yTrans.setValue(nTime, safeSolverFloat(oLP.y, 0));
                        if (oBCache.zTrans && typeof oBCache.zTrans.setValue === "function") oBCache.zTrans.setValue(nTime, safeSolverFloat(oLP.z, 0));
                    }
                }
            }

            if (oFr.props && typeof oFr.props === "object") {
                for (var sPName in oFr.props) {
                    if (!oFr.props.hasOwnProperty(sPName)) continue;
                    var oPData = oFr.props[sPName];
                    if (!oPData) continue;
                    var oPNode = oPropNodeCache[sPName] || oPropNodeLower[sPName.toLowerCase()] || null;
                    if (!oPNode) {
                        oMissingProps[sPName] = true;
                        continue;
                    }
                    if (oPData.world_position && typeof oPNode.setWSPos === "function" && typeof DzVec3 !== "undefined") {
                        var oWP = oPData.world_position;
                        oPNode.setWSPos(nTime, new DzVec3(safeSolverFloat(oWP.x, 0), safeSolverFloat(oWP.y, 0), safeSolverFloat(oWP.z, 0)));
                    }
                    if (oPData.world_rotation && typeof oPNode.setWSRot === "function" && typeof DzQuat !== "undefined") {
                        var oWR = oPData.world_rotation;
                        oPNode.setWSRot(nTime, new DzQuat(safeSolverFloat(oWR.x, 0), safeSolverFloat(oWR.y, 0), safeSolverFloat(oWR.z, 0), safeSolverFloat(oWR.w, 1), true));
                    }
                    nPropKeys++;
                }
            }

            if (oFr.morphs && typeof oFr.morphs === "object") {
                for (var sMName in oFr.morphs) {
                    if (!oFr.morphs.hasOwnProperty(sMName)) continue;
                    var nMVal = safeSolverFloat(oFr.morphs[sMName], 0);
                    var aChans = oMorphCtrlCache[sMName] || oMorphCtrlLower[sMName.toLowerCase()] || null;
                    if (!aChans) continue;
                    for (var mc = 0; mc < aChans.length; mc++) {
                        if (bClearRange && !oClearedCtrls[sMName + "::" + mc]) {
                            clearControlKeysInRange(aChans[mc], nStartTicks, nEndTicks);
                            oClearedCtrls[sMName + "::" + mc] = true;
                        }
                        aChans[mc].setValue(nTime, nMVal);
                        nMorphKeys++;
                    }
                }
            }
        }

        var aMissingBonesOut = [];
        for (var mb in oMissingBones) {
            if (oMissingBones.hasOwnProperty(mb)) aMissingBonesOut.push(mb);
        }
        var aMissingPropsOut = [];
        for (var mp in oMissingProps) {
            if (oMissingProps.hasOwnProperty(mp)) aMissingPropsOut.push(mp);
        }

        if (hubPrint) {
            hubPrint("DAZ apply_baked_animation (" + nFps + " FPS, кадры " + nMinFrame + ".." + nMaxFrame + "): ключей костей=" + nBoneKeys + ", пропсов=" + nPropKeys + ", морфов=" + nMorphKeys);
        }

        return {
            armature: String(oFigure.getName() || oFigure.getLabel() || "Genesis"),
            fps: nFps,
            start_frame: nMinFrame,
            end_frame: nMaxFrame,
            frames_count: aFrames.length,
            applied_bone_keys: nBoneKeys,
            applied_prop_keys: nPropKeys,
            applied_morph_keys: nMorphKeys,
            missing_bones: aMissingBonesOut,
            missing_props: aMissingPropsOut
        };
    }

    function computeNodeWorldBBoxCm(oNode) {
        if (!oNode || typeof oNode.getWSBoundingBox !== "function") {
            return null;
        }
        var oBox = oNode.getWSBoundingBox();
        if (!oBox || (typeof oBox.isValid === "function" && !oBox.isValid())) {
            var oPos = (typeof oNode.getWSPos === "function") ? oNode.getWSPos() : null;
            var px = oPos ? Math.round(oPos.x * 100) / 100 : 0;
            var py = oPos ? Math.round(oPos.y * 100) / 100 : 0;
            var pz = oPos ? Math.round(oPos.z * 100) / 100 : 0;
            return {
                min: [px, py, pz],
                max: [px, py, pz],
                center: [px, py, pz],
                dimensions: [0, 0, 0],
                bottomYCm: py,
                topYCm: py,
                seatTopYCm: py,
                seatCenter: [px, py, pz]
            };
        }

        var minX = Math.round(Number(oBox.minX) * 100) / 100;
        var minY = Math.round(Number(oBox.minY) * 100) / 100;
        var minZ = Math.round(Number(oBox.minZ) * 100) / 100;
        var maxX = Math.round(Number(oBox.maxX) * 100) / 100;
        var maxY = Math.round(Number(oBox.maxY) * 100) / 100;
        var maxZ = Math.round(Number(oBox.maxZ) * 100) / 100;

        var dx = Math.round((maxX - minX) * 100) / 100;
        var dy = Math.round((maxY - minY) * 100) / 100;
        var dz = Math.round((maxZ - minZ) * 100) / 100;
        var cx = Math.round(((minX + maxX) * 0.5) * 100) / 100;
        var cy = Math.round(((minY + maxY) * 0.5) * 100) / 100;
        var cz = Math.round(((minZ + maxZ) * 0.5) * 100) / 100;
        var seatTopYCm = dy > 65 ? Math.round((minY + dy * 0.48) * 100) / 100 : maxY;

        return {
            min: [minX, minY, minZ],
            max: [maxX, maxY, maxZ],
            center: [cx, cy, cz],
            dimensions: [dx, dy, dz],
            bottomYCm: minY,
            topYCm: maxY,
            seatTopYCm: seatTopYCm,
            seatCenter: [cx, seatTopYCm, cz]
        };
    }

    function classifyDazSpatialRole(oNode) {
        if (!oNode) return "prop";
        var sCombined = (String(oNode.getName() || "") + " " + String(oNode.getLabel() || "")).toLowerCase();
        var aFloorKw = ["floor", "ground", "terrain", "stage", "plane", "пол"];
        for (var i = 0; i < aFloorKw.length; i++) {
            if (sCombined.indexOf(aFloorKw[i]) !== -1) return "floor";
        }
        var aFurnKw = ["chair", "sofa", "couch", "bed", "table", "desk", "bench", "stool", "throne", "armchair", "ottoman", "lounger", "mattress", "furniture", "стул", "диван", "кресл", "кроват", "скам"];
        for (var j = 0; j < aFurnKw.length; j++) {
            if (sCombined.indexOf(aFurnKw[j]) !== -1) return "furniture";
        }
        if (typeof oNode.inherits === "function" && oNode.inherits("DzFigure")) {
            return "character";
        }
        return "prop";
    }

    function findDazBoneByCandidates(oFigure, aCandidates) {
        if (!oFigure || typeof oFigure.findBone !== "function") return null;
        for (var i = 0; i < aCandidates.length; i++) {
            var oBone = oFigure.findBone(aCandidates[i]);
            if (oBone) return oBone;
        }
        return null;
    }

    function collectDazBodyContactZones(oFigure) {
        if (!oFigure) return {};
        function readZone(aCandidates) {
            var oBone = findDazBoneByCandidates(oFigure, aCandidates);
            if (!oBone || typeof oBone.getWSPos !== "function") return null;
            var oPos = oBone.getWSPos();
            return [Math.round(oPos.x * 100) / 100, Math.round(oPos.y * 100) / 100, Math.round(oPos.z * 100) / 100];
        }

        var oZones = {
            pelvis: readZone(["pelvis", "hip"]),
            leftHeel: readZone(["lFoot", "l_foot", "LeftFoot"]),
            rightHeel: readZone(["rFoot", "r_foot", "RightFoot"]),
            scapulae: readZone(["chestUpper", "chest", "chestLower", "spine3", "Spine2"]),
            leftPalm: readZone(["lHand", "l_hand", "LeftHand"]),
            rightPalm: readZone(["rHand", "r_hand", "RightHand"]),
            head: readZone(["head", "Head"])
        };

        var oClean = {};
        for (var sK in oZones) {
            if (oZones.hasOwnProperty(sK) && oZones[sK] !== null) {
                oClean[sK] = oZones[sK];
            }
        }
        return oClean;
    }

    function runInspectSceneSpatialAction(oPayload) {
        var sTargetArg = String(oPayload.target || "").trim();
        var sQuery = String(oPayload.query || oPayload.targetObject || "").trim().toLowerCase();
        var oTarget = sTargetArg ? findTargetNode(sTargetArg) : null;
        if (!oTarget) {
            var aAllNodes = Scene.getNodeList();
            for (var f = 0; f < aAllNodes.length; f++) {
                if (typeof aAllNodes[f].inherits === "function" && aAllNodes[f].inherits("DzFigure")) {
                    oTarget = aAllNodes[f];
                    break;
                }
            }
        }

        var aNodes = Scene.getNodeList();
        var aObjects = [];
        var aFurniture = [];
        for (var i = 0; i < aNodes.length; i++) {
            var oNode = aNodes[i];
            if (!oNode || !oNode.isVisible()) continue;
            if (typeof oNode.inherits === "function" && oNode.inherits("DzBone")) continue;
            var sName = String(oNode.getName() || "");
            var sLabel = String(oNode.getLabel() || sName);
            if (sQuery && sName.toLowerCase().indexOf(sQuery) === -1 && sLabel.toLowerCase().indexOf(sQuery) === -1 && oNode !== oTarget) {
                continue;
            }
            var oBbox = computeNodeWorldBBoxCm(oNode);
            if (!oBbox) continue;
            var sRole = classifyDazSpatialRole(oNode);
            var bIsFurn = (sRole === "furniture");
            var oEntry = {
                name: sName,
                label: sLabel,
                type: (typeof oNode.className === "function") ? String(oNode.className()) : "DzNode",
                role: sRole,
                isFurniture: bIsFurn,
                world_bbox: oBbox
            };
            aObjects.push(oEntry);
            if (bIsFurn) {
                aFurniture.push(oEntry);
            }
        }

        var oContactZones = oTarget ? collectDazBodyContactZones(oTarget) : {};
        return {
            figure: oTarget ? String(oTarget.getLabel() || oTarget.getName()) : null,
            objectCount: aObjects.length,
            furnitureCount: aFurniture.length,
            objects: aObjects,
            furniture: aFurniture,
            contactZones: oContactZones
        };
    }

    function setDazBoneRotDeg(oFigure, aCandidates, nRx, nRy, nRz, nTime) {
        var oBone = findDazBoneByCandidates(oFigure, aCandidates);
        if (!oBone) return false;
        var aValues = [nRx, nRy, nRz];
        var aCtrls = ["XRotate", "YRotate", "ZRotate"];
        for (var i = 0; i < 3; i++) {
            var oCtrl = findPropertyOnNode(oBone, aCtrls[i]);
            if (oCtrl && typeof oCtrl.setValue === "function") {
                oCtrl.setValue(nTime, aValues[i]);
            }
        }
        return true;
    }

    function setDazNodePropVal(oNode, sPropName, nValue, nTime) {
        var oCtrl = findPropertyOnNode(oNode, sPropName);
        if (oCtrl && typeof oCtrl.setValue === "function") {
            oCtrl.setValue(nTime, nValue);
            return true;
        }
        return false;
    }

    function runFitPoseToSurfaceAction(oPayload, hubPrint) {
        var sRawMode = String(oPayload.mode || oPayload.poseMode || "sit_on_object").trim().toLowerCase();
        var oModeMap = {
            sit: "sit_on_object",
            sit_on_object: "sit_on_object",
            chair: "sit_on_object",
            sofa: "sit_on_object",
            lie: "lie_on_object",
            lie_on_object: "lie_on_object",
            sleep: "lie_on_object",
            bed: "lie_on_object",
            bridge: "bridge_on_floor",
            bridge_on_floor: "bridge_on_floor",
            backbend: "bridge_on_floor",
            arch: "bridge_on_floor",
            stand: "stand_on_surface",
            stand_on_surface: "stand_on_surface",
            floor: "stand_on_surface"
        };
        var sMode = oModeMap[sRawMode];
        if (!sMode) {
            throw new Error("Неподдерживаемый режим fit_pose_to_surface mode='" + sRawMode + "'. Доступны: sit_on_object, lie_on_object, bridge_on_floor, stand_on_surface.");
        }

        var oTarget = findTargetNode(oPayload.target || "");
        if (!oTarget) {
            throw new Error("Не найдена целевая фигура для fit_pose_to_surface.");
        }

        var sSurfArg = String(oPayload.targetObject || oPayload.surfaceObject || oPayload.furniture || "").trim();
        var oSurfNode = null;
        var aAll = Scene.getNodeList();
        if (sSurfArg) {
            oSurfNode = findTargetNode(sSurfArg);
            if (!oSurfNode) {
                var sSurfLow = sSurfArg.toLowerCase();
                for (var si = 0; si < aAll.length; si++) {
                    var sN = String(aAll[si].getName() || "").toLowerCase();
                    var sL = String(aAll[si].getLabel() || "").toLowerCase();
                    if ((sN.indexOf(sSurfLow) !== -1 || sL.indexOf(sSurfLow) !== -1) && aAll[si] !== oTarget) {
                        oSurfNode = aAll[si];
                        break;
                    }
                }
            }
        }
        if (!oSurfNode && (sMode === "sit_on_object" || sMode === "lie_on_object")) {
            for (var fi = 0; fi < aAll.length; fi++) {
                if (aAll[fi] !== oTarget && aAll[fi].isVisible() && classifyDazSpatialRole(aAll[fi]) === "furniture") {
                    oSurfNode = aAll[fi];
                    break;
                }
            }
            if (!oSurfNode) {
                throw new Error("Не найден целевой объект мебели (targetObject='" + (sSurfArg || "не указан") + "') для режима '" + sMode + "'. Сначала вызовите inspect_scene_spatial.");
            }
        }

        var nStep = (typeof Scene.getTimeStep === "function") ? Scene.getTimeStep() : 160;
        var nTime = (oPayload.frame !== undefined && isFinite(Number(oPayload.frame)))
            ? Math.round(Number(oPayload.frame) * nStep)
            : ((typeof Scene.getTime === "function") ? Scene.getTime() : 0);

        var nFloorYCm = (typeof oPayload.floorZ === "number" && isFinite(oPayload.floorZ))
            ? (oPayload.floorZ * 100.0)
            : ((typeof oPayload.floorYCm === "number" && isFinite(oPayload.floorYCm)) ? oPayload.floorYCm : 0.0);
        var nSeatOffsetCm = (typeof oPayload.seatOffsetCm === "number" && isFinite(oPayload.seatOffsetCm))
            ? oPayload.seatOffsetCm
            : ((typeof oPayload.seatOffsetZ === "number" && isFinite(oPayload.seatOffsetZ)) ? (oPayload.seatOffsetZ * 100.0) : 1.5);

        // Сброс ключевых костей перед расчётом семантической позы
        var aResetBones = [
            "hip", "pelvis", "abdomenLower", "abdomenUpper", "abdomen", "abdomen2", "chestLower", "chestUpper", "chest", "neckLower", "neck",
            "lThighBend", "lThigh", "l_thigh", "rThighBend", "rThigh", "r_thigh",
            "lShin", "l_shin", "rShin", "r_shin", "lFoot", "l_foot", "rFoot", "r_foot",
            "lShldrBend", "lShldr", "l_upperarm", "rShldrBend", "rShldr", "r_upperarm",
            "lForearmBend", "lForeArm", "l_forearm", "rForearmBend", "rForeArm", "r_forearm"
        ];
        for (var rb = 0; rb < aResetBones.length; rb++) {
            setDazBoneRotDeg(oTarget, [aResetBones[rb]], 0, 0, 0, nTime);
        }

        var oSurfBox = oSurfNode ? computeNodeWorldBBoxCm(oSurfNode) : null;
        if (sMode === "sit_on_object") {
            setDazBoneRotDeg(oTarget, ["lThighBend", "lThigh", "l_thigh"], -86, 0, 4, nTime);
            setDazBoneRotDeg(oTarget, ["rThighBend", "rThigh", "r_thigh"], -86, 0, -4, nTime);
            setDazBoneRotDeg(oTarget, ["lShin", "l_shin"], 86, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["rShin", "r_shin"], 86, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["lFoot", "l_foot"], -4, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["rFoot", "r_foot"], -4, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["lShldrBend", "lShldr", "l_upperarm"], 12, 0, -55, nTime);
            setDazBoneRotDeg(oTarget, ["rShldrBend", "rShldr", "r_upperarm"], 12, 0, 55, nTime);
            setDazBoneRotDeg(oTarget, ["lForearmBend", "lForeArm", "l_forearm"], -20, -25, 0, nTime);
            setDazBoneRotDeg(oTarget, ["rForearmBend", "rForeArm", "r_forearm"], -20, 25, 0, nTime);

            if (oSurfBox) {
                setDazNodePropVal(oTarget, "XTranslate", oSurfBox.seatCenter[0], nTime);
                setDazNodePropVal(oTarget, "ZTranslate", oSurfBox.seatCenter[2], nTime);
                if (typeof processEvents === "function") processEvents();
                var oHipZone = collectDazBodyContactZones(oTarget).pelvis;
                var nCurHipY = oHipZone ? oHipZone[1] : (oSurfBox.seatTopYCm + 9.0);
                var nTargetHipY = oSurfBox.seatTopYCm + 9.0 + nSeatOffsetCm;
                var oYCtrl = findPropertyOnNode(oTarget, "YTranslate");
                if (oYCtrl && typeof oYCtrl.getValue === "function") {
                    oYCtrl.setValue(nTime, oYCtrl.getValue(nTime) + (nTargetHipY - nCurHipY));
                }
            }
        } else if (sMode === "lie_on_object") {
            setDazNodePropVal(oTarget, "XRotate", -90.0, nTime);
            setDazBoneRotDeg(oTarget, ["lShldrBend", "lShldr", "l_upperarm"], 0, 0, -68, nTime);
            setDazBoneRotDeg(oTarget, ["rShldrBend", "rShldr", "r_upperarm"], 0, 0, 68, nTime);
            if (oSurfBox) {
                setDazNodePropVal(oTarget, "XTranslate", oSurfBox.center[0], nTime);
                setDazNodePropVal(oTarget, "ZTranslate", oSurfBox.center[2], nTime);
                if (typeof processEvents === "function") processEvents();
                var nLieTop = (oSurfBox.seatTopYCm > oSurfBox.bottomYCm + 5.0) ? oSurfBox.seatTopYCm : oSurfBox.topYCm;
                var nCharMinLie = measureMinWorldYCm([oTarget]);
                if (nCharMinLie !== null) {
                    var oYCtrlLie = findPropertyOnNode(oTarget, "YTranslate");
                    if (oYCtrlLie && typeof oYCtrlLie.getValue === "function") {
                        oYCtrlLie.setValue(nTime, oYCtrlLie.getValue(nTime) + ((nLieTop + nSeatOffsetCm) - nCharMinLie));
                    }
                }
            }
        } else if (sMode === "bridge_on_floor") {
            setDazBoneRotDeg(oTarget, ["hip", "pelvis"], 35, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["abdomenLower", "abdomen"], 25, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["abdomenUpper", "abdomen2"], 25, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["chestLower", "chest"], 28, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["lThighBend", "lThigh", "l_thigh"], -28, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["rThighBend", "rThigh", "r_thigh"], -28, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["lShin", "l_shin"], 78, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["rShin", "r_shin"], 78, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["lShldrBend", "lShldr", "l_upperarm"], -155, 0, -10, nTime);
            setDazBoneRotDeg(oTarget, ["rShldrBend", "rShldr", "r_upperarm"], -155, 0, 10, nTime);
            if (typeof processEvents === "function") processEvents();
            var nMinBridge = measureMinWorldYCm([oTarget]);
            if (nMinBridge !== null) {
                var oYCtrlBr = findPropertyOnNode(oTarget, "YTranslate");
                if (oYCtrlBr && typeof oYCtrlBr.getValue === "function") {
                    oYCtrlBr.setValue(nTime, oYCtrlBr.getValue(nTime) + (nFloorYCm - nMinBridge));
                }
            }
        } else if (sMode === "stand_on_surface") {
            if (oSurfBox) {
                setDazNodePropVal(oTarget, "XTranslate", oSurfBox.center[0], nTime);
                setDazNodePropVal(oTarget, "ZTranslate", oSurfBox.center[2], nTime);
            }
            if (typeof processEvents === "function") processEvents();
            var nTargetStandY = oSurfBox ? oSurfBox.topYCm : nFloorYCm;
            var nMinStand = measureMinWorldYCm([oTarget]);
            if (nMinStand !== null) {
                var oYCtrlSt = findPropertyOnNode(oTarget, "YTranslate");
                if (oYCtrlSt && typeof oYCtrlSt.getValue === "function") {
                    oYCtrlSt.setValue(nTime, oYCtrlSt.getValue(nTime) + (nTargetStandY - nMinStand));
                }
            }
        }

        if (typeof processEvents === "function") {
            processEvents();
        }
        var aShoes = collectAttachedWardrobeItems(oTarget, "shoes");
        var aFloorNodes = [oTarget];
        for (var sh = 0; sh < aShoes.length; sh++) {
            if (aShoes[sh].visible) aFloorNodes.push(aShoes[sh].nodeRef);
        }
        if (sMode !== "lie_on_object") {
            var nAfterMinY = measureMinWorldYCm(aFloorNodes);
            var nFloorCheck = (sMode === "stand_on_surface" && oSurfBox) ? oSurfBox.topYCm : nFloorYCm;
            if (nAfterMinY !== null && nAfterMinY < nFloorCheck - 0.1) {
                var oYFix = findPropertyOnNode(oTarget, "YTranslate");
                if (oYFix && typeof oYFix.getValue === "function") {
                    oYFix.setValue(nTime, oYFix.getValue(nTime) + (nFloorCheck - nAfterMinY));
                    if (typeof processEvents === "function") processEvents();
                }
            }
        }

        var oQaReport = (oPayload.validateQa !== false) ? runValidateSceneQaAction({ target: oPayload.target, floorZ: oPayload.floorZ || 0 }) : null;
        var sSurfTitle = oSurfNode ? String(oSurfNode.getLabel() || oSurfNode.getName()) : null;
        if (hubPrint) {
            hubPrint("Смысловая поза DAZ '" + sMode + "' применена" + (sSurfTitle ? (" к '" + sSurfTitle + "'") : (" на пол Y=" + nFloorYCm + " см")) + ".");
        }

        return {
            figure: String(oTarget.getLabel() || oTarget.getName()),
            mode: sMode,
            targetObject: sSurfTitle,
            surfaceBbox: oSurfBox,
            floorYCm: nFloorYCm,
            contactZones: collectDazBodyContactZones(oTarget),
            qaReport: oQaReport
        };
    }

    function runImport3dFileAction(oPayload, hubPrint) {
        var sPath = String(oPayload.path || "").trim();
        if (!sPath || !(new DzFileInfo(sPath)).exists()) {
            throw new Error("Файл импорта не найден: " + sPath);
        }

        var oImportMgr = App.getImportMgr();
        if (!oImportMgr) {
            throw new Error("ImportMgr недоступен.");
        }

        var oImporter = (typeof oImportMgr.findImporter === "function") ? oImportMgr.findImporter(sPath) : null;
        if (!oImporter && sPath.toLowerCase().indexOf(".fbx") !== -1) {
            oImporter = oImportMgr.findImporterByClassName("DzFbxImporter");
        }
        if (!oImporter) {
            throw new Error("Не найден подходящий импортер для файла: " + sPath);
        }

        var oSettings = new DzFileIOSettings();
        if (oPayload.silent !== false) {
            oSettings.setIntValue("RunSilent", 1);
        }
        if (sPath.toLowerCase().indexOf(".fbx") !== -1) {
            oSettings.setBoolValue("doTake", true);
        }

        var nStatus = oImporter.readFile(sPath, oSettings);
        oImporter.deleteLater();
        if (nStatus !== 0) {
            throw new Error("Импортер вернул код ошибки " + nStatus + " для " + sPath);
        }

        hubPrint("Успешно импортирован файл: " + sPath);
        return { path: sPath, status: nStatus };
    }

    function runCaptureQaViewsAction(oPayload) {
        var oVpMgr = (typeof MainWindow !== "undefined" && MainWindow) ? MainWindow.getViewportMgr() : null;
        var oActiveVp = oVpMgr ? oVpMgr.getActiveViewport() : null;
        var o3dVp = oActiveVp ? oActiveVp.get3DViewport() : null;
        if (!o3dVp) {
            throw new Error("Активный 3D Viewport DAZ Studio недоступен.");
        }

        var sOutDir = String(oPayload.outputDir || "").replace(/\\/g, "/");
        if (!sOutDir) {
            var sTmp = (typeof App.getTempPath === "function") ? String(App.getTempPath()) : getBridgeDir();
            sOutDir = (sTmp + "/Universal3DHub_QA").replace(/\\/g, "/");
        }
        (new DzDir(sOutDir)).mkpath(sOutDir);

        var sPrefix = String(oPayload.prefix || "qa").replace(/[^A-Za-z0-9_\-]+/g, "_") || "qa";
        var aViews = (oPayload.views instanceof Array && oPayload.views.length > 0)
            ? oPayload.views
            : ["front", "side_r", "back", "top_3q"];

        var oTarget = findTargetNode(String(oPayload.target || ""));
        var oCenter = new DzVec3(0, 90, 0);
        var nRadius = 95;
        if (oTarget && typeof oTarget.getWSBoundingBox === "function") {
            var oBox = oTarget.getWSBoundingBox();
            if (oBox && oBox.isValid && oBox.isValid()) {
                oCenter = new DzVec3(
                    (oBox.minX + oBox.maxX) * 0.5,
                    (oBox.minY + oBox.maxY) * 0.5,
                    (oBox.minZ + oBox.maxZ) * 0.5
                );
                var dx = oBox.maxX - oBox.minX;
                var dy = oBox.maxY - oBox.minY;
                var dz = oBox.maxZ - oBox.minZ;
                nRadius = Math.max(25, Math.sqrt(dx * dx + dy * dy + dz * dz) * 0.5);
            }
        }

        var nDist = Math.max(nRadius * 2.4, 120);
        var oOffsets = {
            front: new DzVec3(0, 0, nDist),
            side_r: new DzVec3(nDist, 0, 0),
            back: new DzVec3(0, 0, -nDist),
            top_3q: new DzVec3(nDist * 0.65, nDist * 0.55, nDist * 0.65)
        };

        var oPrevCam = (typeof o3dVp.getCamera === "function") ? o3dVp.getCamera() : null;
        var oTempCam = new DzBasicCamera(DzBasicCamera.GENERAL_CAMERA);
        oTempCam.setName("Hub_QA_Cam");
        if (typeof oTempCam.setFocalLength === "function") {
            oTempCam.setFocalLength(45);
        }
        Scene.addNode(oTempCam);

        var aRendered = [];
        var aImagePaths = [];
        try {
            o3dVp.setCamera(oTempCam);
            for (var i = 0; i < aViews.length; i++) {
                var sKey = String(aViews[i] || "").toLowerCase();
                var oOff = oOffsets[sKey];
                if (!oOff) continue;

                oTempCam.setLocalPos(new DzVec3(
                    oCenter.x + oOff.x,
                    oCenter.y + oOff.y,
                    oCenter.z + oOff.z
                ));
                if (typeof oTempCam.aimAt === "function") {
                    oTempCam.aimAt(oCenter);
                }
                if (typeof processEvents === "function") {
                    processEvents();
                }

                var sFilePath = sOutDir + "/" + sPrefix + "_" + sKey + ".png";
                var oImg = o3dVp.captureImage();
                if (!oImg || !oImg.save(sFilePath)) {
                    throw new Error("Не удалось сохранить QA-скриншот DAZ: " + sFilePath);
                }
                aRendered.push({ view: sKey, path: sFilePath });
                aImagePaths.push(sFilePath);
            }
        } finally {
            if (oPrevCam) {
                o3dVp.setCamera(oPrevCam);
            }
            Scene.removeNode(oTempCam);
            if (typeof processEvents === "function") {
                processEvents();
            }
        }

        return {
            outputDir: sOutDir,
            views: aRendered,
            imagePaths: aImagePaths
        };
    }

    function runValidateSceneQaAction(oPayload) {
        var nFloorY = (typeof oPayload.floorZ === "number") ? oPayload.floorZ : 0;
        var oIssues = [];
        var nNanCount = 0;
        var nEmptyMats = 0;
        var nUnmappedBones = 0;
        var nMinY = null;

        var nTotal = Scene.getNumNodes();
        for (var i = 0; i < nTotal; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode) continue;

            var sName = String(oNode.getName() || "Node_" + i);
            if (typeof oNode.getWSPos === "function") {
                var oPos = oNode.getWSPos();
                if (!isFinite(oPos.x) || !isFinite(oPos.y) || !isFinite(oPos.z)) {
                    nNanCount++;
                    oIssues.push({
                        code: "nan_matrix",
                        severity: "error",
                        object: sName,
                        zone: "transform",
                        detail: "Узел '" + sName + "' содержит NaN/Inf координаты."
                    });
                }
            }

            if (oNode.inherits("DzFigure") && typeof oNode.getWSBoundingBox === "function") {
                var oBox = oNode.getWSBoundingBox();
                if (oBox && oBox.isValid && oBox.isValid() && isFinite(oBox.minY)) {
                    if (nMinY === null || oBox.minY < nMinY) {
                        nMinY = oBox.minY;
                    }
                }
            }

            var oObj = oNode.getObject ? oNode.getObject() : null;
            var oShape = (oObj && typeof oObj.getCurrentShape === "function") ? oObj.getCurrentShape() : null;
            if (oShape && typeof oShape.getNumMaterials === "function") {
                var nMats = oShape.getNumMaterials();
                if (nMats === 0) {
                    nEmptyMats++;
                    oIssues.push({
                        code: "no_materials",
                        severity: "warning",
                        object: sName,
                        zone: "materials",
                        detail: "У узла '" + sName + "' отсутствуют материалы."
                    });
                }
            }
        }

        var nFloorDelta = (nMinY !== null) ? ((nMinY - nFloorY) / 100.0) : null;
        if (nFloorDelta !== null) {
            if (nFloorDelta > 0.03) {
                oIssues.push({
                    code: "floating_above_floor",
                    severity: "warning",
                    object: "Scene",
                    zone: "feet",
                    detail: "Фигура парит над полом (зазор " + nFloorDelta.toFixed(3) + " м)."
                });
            } else if (nFloorDelta < -0.02) {
                oIssues.push({
                    code: "sunk_below_floor",
                    severity: "warning",
                    object: "Scene",
                    zone: "feet",
                    detail: "Фигура проваливается ниже пола (глубина " + Math.abs(nFloorDelta).toFixed(3) + " м)."
                });
            }
        }

        return {
            passed: oIssues.length === 0,
            issueCount: oIssues.length,
            unmappedBones: nUnmappedBones,
            nanMatricesCount: nNanCount,
            emptyMaterialSlotsCount: nEmptyMats,
            clippingPairCount: 0,
            minZ: (nMinY !== null) ? Number((nMinY / 100.0).toFixed(4)) : null,
            floorDelta: (nFloorDelta !== null) ? Number(nFloorDelta.toFixed(4)) : null,
            issues: oIssues.slice(0, 60)
        };
    }

    function hasAnyWordToken(sHaystack, aNeedles) {
        var sPadded = " " + String(sHaystack || "").toLowerCase().replace(/[^a-z0-9]+/g, " ") + " ";
        for (var i = 0; i < aNeedles.length; i++) {
            if (sPadded.indexOf(" " + aNeedles[i] + " ") !== -1) {
                return true;
            }
        }
        return false;
    }

    function classifyWardrobeCategory(sName, sLabel, sExtraHint, bIsFigure) {
        var sHay = String(sName || "") + " " + String(sLabel || "") + " " + String(sExtraHint || "");
        if (hasAnyWordToken(sHay, ["genital", "genitals", "anatomical", "gens", "penis", "vagina", "futa"])) {
            return "anatomy";
        }
        if (hasAnyWordToken(sHay, ["hair", "ponytail", "bangs", "beard", "brow", "eyebrow", "eyelash", "lashes", "wig"])) {
            return "hair";
        }
        if (hasAnyWordToken(sHay, ["underwear", "lingerie", "bra", "panties", "panty", "brief", "briefs", "boxer", "boxers", "thong", "bikini", "corset", "bustier", "stocking", "stockings", "garter"])) {
            return "underwear";
        }
        if (hasAnyWordToken(sHay, ["shoe", "shoes", "boot", "boots", "heel", "heels", "sandal", "sandals", "sneaker", "sneakers", "pump", "pumps", "stiletto", "stilettos", "slipper", "slippers", "footwear", "highheel", "highheels"])) {
            return "shoes";
        }
        if (hasAnyWordToken(sHay, ["jewelry", "jewellery", "ring", "earring", "earrings", "necklace", "bracelet", "choker", "pendant", "tiara", "crown", "anklet", "piercing", "amulet"])) {
            return "jewelry";
        }
        if (hasAnyWordToken(sHay, ["accessory", "accessories", "glasses", "sunglass", "sunglasses", "belt", "bag", "backpack", "purse", "hat", "cap", "helmet", "glove", "gloves", "watch", "scarf", "cape", "wing", "wings", "tail", "sword", "weapon", "shield", "staff", "headwear"])) {
            return "accessories";
        }
        return bIsFigure ? "clothing" : "prop";
    }

    function normalizeWardrobeCategory(sRaw) {
        var sCat = String(sRaw || "").trim().toLowerCase();
        if (sCat === "lingerie" || sCat === "bra" || sCat === "panties") return "underwear";
        if (sCat === "footwear" || sCat === "boots" || sCat === "heels" || sCat === "shoe") return "shoes";
        if (sCat === "jewellery" || sCat === "rings" || sCat === "earrings") return "jewelry";
        if (sCat === "accessory" || sCat === "props") return "accessories";
        if (sCat === "outfit" || sCat === "garment" || sCat === "clothes") return "clothing";
        return sCat;
    }

    function matchesWardrobeCategoryFilter(sItemCat, sFilterCat) {
        var sNormFilter = normalizeWardrobeCategory(sFilterCat);
        if (!sNormFilter || sNormFilter === "all") return true;
        if (sNormFilter === "all_clothing") {
            return sItemCat === "clothing"
                || sItemCat === "underwear"
                || sItemCat === "shoes"
                || sItemCat === "accessories"
                || sItemCat === "jewelry";
        }
        return sItemCat === sNormFilter;
    }

    function isNodeDescendantOf(oNode, oAncestor) {
        if (!oNode || !oAncestor) return false;
        var oCur = oNode.getNodeParent();
        var nHop = 0;
        while (oCur && nHop < 16) {
            if (oCur === oAncestor) return true;
            oCur = oCur.getNodeParent();
            nHop++;
        }
        return false;
    }

    function findParentBoneNameOnTarget(oNode, oTarget) {
        if (!oNode || !oTarget) return "";
        var oCur = oNode.getNodeParent();
        var nHop = 0;
        while (oCur && oCur !== oTarget && nHop < 16) {
            if (oCur.inherits("DzBone")) {
                return String(oCur.getName() || oCur.getLabel() || "");
            }
            oCur = oCur.getNodeParent();
            nHop++;
        }
        return "";
    }

    function resolveTargetBoneForAttachment(oTarget, sBoneQuery) {
        if (!oTarget || !sBoneQuery || typeof oTarget.findBone !== "function") return null;
        var sClean = String(sBoneQuery || "").trim();
        if (!sClean) return null;

        var oDirect = oTarget.findBone(sClean);
        if (oDirect) return oDirect;

        var oAliases = {
            "head": ["head", "Head"],
            "neck": ["neckLower", "neckUpper", "neck"],
            "neck_01": ["neckLower", "neck"],
            "chest": ["chestUpper", "chestLower", "chest"],
            "spine_03": ["chestLower", "chestUpper", "chest"],
            "pelvis": ["pelvis", "hip"],
            "hand_l": ["lHand", "leftHand"],
            "hand_r": ["rHand", "rightHand"],
            "foot_l": ["lFoot", "leftFoot"],
            "foot_r": ["rFoot", "rightFoot"]
        };
        var aCands = oAliases[sClean.toLowerCase()];
        if (aCands) {
            for (var i = 0; i < aCands.length; i++) {
                var oAlt = oTarget.findBone(aCands[i]);
                if (oAlt) return oAlt;
            }
        }

        if (typeof oTarget.getAllBones === "function") {
            var aBones = oTarget.getAllBones();
            var sLower = sClean.toLowerCase();
            for (var b = 0; b < aBones.length; b++) {
                var oB = aBones[b];
                if (!oB) continue;
                var sBN = String(oB.getName() || "").toLowerCase();
                var sBL = String(oB.getLabel() || "").toLowerCase();
                if (sBN === sLower || sBL === sLower) return oB;
            }
        }
        return null;
    }

    function collectAttachedWardrobeItems(oTarget, sCategoryFilter) {
        var aItems = [];
        if (!oTarget) return aItems;

        var nTotal = Scene.getNumNodes();
        for (var i = 0; i < nTotal; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode || oNode === oTarget) continue;
            if (oNode.inherits("DzBone") || oNode.inherits("DzCamera") || oNode.inherits("DzLight")) continue;

            var bIsFigure = oNode.inherits("DzFigure") || oNode.inherits("DzSkeleton");
            var oFollow = (bIsFigure && typeof oNode.getFollowTarget === "function") ? oNode.getFollowTarget() : null;
            var bFollowsTarget = (oFollow === oTarget);
            var bParentedToTarget = isNodeDescendantOf(oNode, oTarget);
            if (!bFollowsTarget && !bParentedToTarget) continue;

            var sName = String(oNode.getName() || "");
            var sLabel = String(oNode.getLabel() || sName);
            var sCategory = classifyWardrobeCategory(sName, sLabel, "", bIsFigure);
            if (sCategoryFilter && !matchesWardrobeCategoryFilter(sCategory, sCategoryFilter)) {
                continue;
            }

            var oParent = oNode.getNodeParent();
            var oPos = (typeof oNode.getWSPos === "function") ? oNode.getWSPos() : null;
            var nBoxMinY = null;
            if (typeof oNode.getWSBoundingBox === "function") {
                var oBox = oNode.getWSBoundingBox();
                if (oBox && oBox.isValid && oBox.isValid() && isFinite(oBox.minY)) {
                    nBoxMinY = Math.round(oBox.minY * 100) / 100;
                }
            }

            aItems.push({
                nodeRef: oNode,
                name: sName,
                label: sLabel,
                className: String(oNode.className ? oNode.className() : ""),
                category: sCategory,
                visible: oNode.isVisible(),
                isFigure: bIsFigure,
                followTarget: oFollow ? String(oFollow.getLabel() || oFollow.getName()) : "",
                parentBone: findParentBoneNameOnTarget(oNode, oTarget),
                parentNode: oParent ? String(oParent.getLabel() || oParent.getName()) : "",
                worldBoxMinYCm: nBoxMinY,
                worldPosCm: oPos ? [Math.round(oPos.x * 100) / 100, Math.round(oPos.y * 100) / 100, Math.round(oPos.z * 100) / 100] : [0, 0, 0]
            });
        }
        return aItems;
    }

    function measureMinWorldYCm(aNodes) {
        var nMinY = null;
        for (var i = 0; i < aNodes.length; i++) {
            var oNode = aNodes[i];
            if (!oNode || !oNode.isVisible() || typeof oNode.getWSBoundingBox !== "function") continue;
            var oBox = oNode.getWSBoundingBox();
            if (oBox && oBox.isValid && oBox.isValid() && isFinite(oBox.minY)) {
                if (nMinY === null || oBox.minY < nMinY) {
                    nMinY = oBox.minY;
                }
            }
        }
        return nMinY;
    }

    function adjustTargetFloorCompensationCm(oTarget, aCheckNodes, nFloorYCm, vExplicitHeelCm, hubPrint) {
        if (!oTarget) return { applied: false, deltaCm: 0, minYBeforeCm: null, minYAfterCm: null };

        if (typeof processEvents === "function") {
            processEvents();
        }

        var nMinBefore = measureMinWorldYCm(aCheckNodes);
        var nDelta = 0;

        if (vExplicitHeelCm !== undefined && vExplicitHeelCm !== null && isFinite(Number(vExplicitHeelCm))) {
            var nExplicit = Number(vExplicitHeelCm);
            if (nMinBefore !== null && Math.abs(nMinBefore - nFloorYCm) > 0.1) {
                nDelta = nFloorYCm - nMinBefore;
            } else {
                nDelta = nExplicit;
            }
        } else if (nMinBefore !== null && Math.abs(nMinBefore - nFloorYCm) > 0.1) {
            nDelta = nFloorYCm - nMinBefore;
        }

        if (Math.abs(nDelta) <= 0.05) {
            return {
                applied: false,
                deltaCm: 0,
                minYBeforeCm: nMinBefore !== null ? Math.round(nMinBefore * 100) / 100 : null,
                minYAfterCm: nMinBefore !== null ? Math.round(nMinBefore * 100) / 100 : null
            };
        }

        var oYCtrl = (typeof oTarget.getYPosControl === "function") ? oTarget.getYPosControl() : findPropertyOnNode(oTarget, "YTranslate");
        if (oYCtrl && typeof oYCtrl.getValue === "function" && typeof oYCtrl.setValue === "function") {
            oYCtrl.setValue(oYCtrl.getValue() + nDelta);
        } else if (typeof oTarget.getLocalPos === "function" && typeof oTarget.setLocalPos === "function") {
            var oPos = oTarget.getLocalPos();
            oTarget.setLocalPos(new DzVec3(oPos.x, oPos.y + nDelta, oPos.z));
        } else {
            return { applied: false, deltaCm: 0, minYBeforeCm: nMinBefore, minYAfterCm: nMinBefore };
        }

        if (typeof processEvents === "function") {
            processEvents();
        }
        var nMinAfter = measureMinWorldYCm(aCheckNodes);
        if (hubPrint) {
            hubPrint("Компенсация высоты каблука/пола: dY=" + (Math.round(nDelta * 100) / 100) + " см");
        }

        return {
            applied: true,
            deltaCm: Math.round(nDelta * 100) / 100,
            minYBeforeCm: nMinBefore !== null ? Math.round(nMinBefore * 100) / 100 : null,
            minYAfterCm: nMinAfter !== null ? Math.round(nMinAfter * 100) / 100 : null
        };
    }

    function formatWardrobeItemsPublic(aItems) {
        var aOut = [];
        for (var i = 0; i < aItems.length; i++) {
            var oIt = aItems[i];
            aOut.push({
                name: oIt.name,
                label: oIt.label,
                className: oIt.className,
                category: oIt.category,
                visible: oIt.visible,
                isFigure: oIt.isFigure,
                followTarget: oIt.followTarget,
                parentBone: oIt.parentBone,
                parentNode: oIt.parentNode,
                worldBoxMinYCm: oIt.worldBoxMinYCm,
                worldPosCm: oIt.worldPosCm
            });
        }
        return aOut;
    }

    function runWardrobeAction(oPayload, hubPrint) {
        var oTarget = findTargetNode(oPayload.target || "");
        if (!oTarget) {
            throw new Error("Не найдена целевая фигура в сцене DAZ.");
        }

        var sSub = String(oPayload.subAction || oPayload.operation || oPayload.mode || "list_attached_items").toLowerCase();
        var sTargetLabel = String(oTarget.getLabel() || oTarget.getName());
        var nFloorYCm = (typeof oPayload.floorZ === "number" && isFinite(oPayload.floorZ))
            ? (oPayload.floorZ * 100.0)
            : ((typeof oPayload.floorYCm === "number" && isFinite(oPayload.floorYCm)) ? oPayload.floorYCm : 0.0);

        if (sSub === "list_attached_items" || sSub === "list" || sSub === "inventory") {
            var aAll = collectAttachedWardrobeItems(oTarget, String(oPayload.category || ""));
            var oCounts = {};
            for (var c = 0; c < aAll.length; c++) {
                var sCat = aAll[c].category;
                oCounts[sCat] = (oCounts[sCat] || 0) + 1;
            }
            return {
                subAction: "list_attached_items",
                target: sTargetLabel,
                count: aAll.length,
                byCategory: oCounts,
                items: formatWardrobeItemsPublic(aAll)
            };
        }

        if (sSub === "remove_or_hide_items" || sSub === "remove" || sSub === "hide" || sSub === "show" || sSub === "undress") {
            var bRemove = (sSub === "remove") || (oPayload.remove === true);
            var bVisible = (sSub === "show") || (oPayload.visible === true);
            var aAttached = collectAttachedWardrobeItems(oTarget, "");

            var aQueries = [];
            if (oPayload.items instanceof Array) {
                for (var iq = 0; iq < oPayload.items.length; iq++) {
                    if (oPayload.items[iq]) aQueries.push(String(oPayload.items[iq]));
                }
            } else if (oPayload.item) {
                aQueries.push(String(oPayload.item));
            } else if (oPayload.name) {
                aQueries.push(String(oPayload.name));
            }

            var aExclude = [];
            if (oPayload.exclude instanceof Array) {
                for (var ex = 0; ex < oPayload.exclude.length; ex++) {
                    if (oPayload.exclude[ex]) aExclude.push(String(oPayload.exclude[ex]).toLowerCase());
                }
            }

            var sCatFilter = String(oPayload.category || "");
            if (!sCatFilter && aQueries.length === 0 && sSub === "undress") {
                sCatFilter = "all_clothing";
            }
            if (!sCatFilter && aQueries.length === 0) {
                throw new Error("Укажите items/name или category для remove_or_hide_items.");
            }

            var aMatched = [];
            var oMatchedKeys = {};
            var aNotFound = [];
            var bTouchedShoes = false;

            function isExcludedItem(oEntry) {
                var sN = oEntry.name.toLowerCase();
                var sL = oEntry.label.toLowerCase();
                for (var eIdx = 0; eIdx < aExclude.length; eIdx++) {
                    if (sN === aExclude[eIdx] || sL === aExclude[eIdx] || sN.indexOf(aExclude[eIdx]) !== -1 || sL.indexOf(aExclude[eIdx]) !== -1) {
                        return true;
                    }
                }
                return false;
            }

            for (var q = 0; q < aQueries.length; q++) {
                var sQ = aQueries[q].trim().toLowerCase();
                var bQueryHit = false;
                for (var a = 0; a < aAttached.length; a++) {
                    var oCand = aAttached[a];
                    if (isExcludedItem(oCand)) continue;
                    var sCN = oCand.name.toLowerCase();
                    var sCL = oCand.label.toLowerCase();
                    if (sCN === sQ || sCL === sQ || sCN.indexOf(sQ) !== -1 || sCL.indexOf(sQ) !== -1) {
                        if (!oMatchedKeys[oCand.name + "::" + oCand.label]) {
                            oMatchedKeys[oCand.name + "::" + oCand.label] = true;
                            aMatched.push(oCand);
                            bQueryHit = true;
                        }
                    }
                }
                if (!bQueryHit) aNotFound.push(aQueries[q]);
            }

            if (sCatFilter) {
                for (var k = 0; k < aAttached.length; k++) {
                    var oCatItem = aAttached[k];
                    if (isExcludedItem(oCatItem)) continue;
                    if (!matchesWardrobeCategoryFilter(oCatItem.category, sCatFilter)) continue;
                    if (!oMatchedKeys[oCatItem.name + "::" + oCatItem.label]) {
                        oMatchedKeys[oCatItem.name + "::" + oCatItem.label] = true;
                        aMatched.push(oCatItem);
                    }
                }
            }

            var aAffectedNames = [];
            for (var m = 0; m < aMatched.length; m++) {
                var oTargetItem = aMatched[m];
                if (oTargetItem.category === "shoes") {
                    bTouchedShoes = true;
                }
                if (bRemove) {
                    Scene.removeNode(oTargetItem.nodeRef);
                    aAffectedNames.push(oTargetItem.label + " [removed:" + oTargetItem.category + "]");
                    hubPrint("Снято (удалено): " + oTargetItem.label);
                } else {
                    oTargetItem.nodeRef.setVisible(bVisible);
                    aAffectedNames.push(oTargetItem.label + " [visible=" + bVisible + ":" + oTargetItem.category + "]");
                    hubPrint((bVisible ? "Показано: " : "Скрыто: ") + oTargetItem.label);
                }
            }

            var oFloorResult = null;
            if (bTouchedShoes && !bVisible && oPayload.resetFloorOnShoeRemove !== false) {
                var aRemainingShoesAndBody = [oTarget];
                var aRemaining = collectAttachedWardrobeItems(oTarget, "shoes");
                for (var rs = 0; rs < aRemaining.length; rs++) {
                    if (aRemaining[rs].visible) aRemainingShoesAndBody.push(aRemaining[rs].nodeRef);
                }
                oFloorResult = adjustTargetFloorCompensationCm(oTarget, aRemainingShoesAndBody, nFloorYCm, null, hubPrint);
            }

            return {
                subAction: "remove_or_hide_items",
                operation: bRemove ? "remove" : (bVisible ? "show" : "hide"),
                target: sTargetLabel,
                category: sCatFilter,
                affectedCount: aAffectedNames.length,
                affected: aAffectedNames,
                notFound: aNotFound,
                floorAdjustment: oFloorResult
            };
        }

        if (sSub === "equip_and_fit" || sSub === "equip" || sSub === "wear" || sSub === "fit") {
            var sPath = String(oPayload.path || "").trim();
            if (!sPath || !(new DzFileInfo(sPath)).exists()) {
                throw new Error("Файл ассета гардероба не найден: " + sPath);
            }
            var oContentMgr = App.getContentMgr();
            if (!oContentMgr) {
                throw new Error("ContentMgr недоступен.");
            }

            var sInferredCat = normalizeWardrobeCategory(oPayload.category || classifyWardrobeCategory(sPath, "", sPath, true));
            var aReplaced = [];
            if (oPayload.replaceSameCategory === true && sInferredCat && sInferredCat !== "prop") {
                var aOldItems = collectAttachedWardrobeItems(oTarget, sInferredCat);
                var bRemoveReplaced = (oPayload.removeReplaced === true);
                for (var r = 0; r < aOldItems.length; r++) {
                    if (bRemoveReplaced) {
                        Scene.removeNode(aOldItems[r].nodeRef);
                        aReplaced.push(aOldItems[r].label + " [removed]");
                    } else if (aOldItems[r].visible) {
                        aOldItems[r].nodeRef.setVisible(false);
                        aReplaced.push(aOldItems[r].label + " [hidden]");
                    }
                }
            }

            Scene.selectAllNodes(false);
            oTarget.select(true);

            var nBefore = Scene.getNumNodes();
            var bOpened = oContentMgr.openFile(sPath, true);
            if (!bOpened) {
                throw new Error("ContentMgr.openFile вернул false для " + sPath);
            }

            var bFit = (oPayload.fitTo !== false);
            var sAttachBone = String(oPayload.attachToBone || oPayload.bone || "").trim();
            var nAfter = Scene.getNumNodes();
            var aLoadedNames = [];
            var aFittedNames = [];
            var aParentedProps = [];
            var aNewNodes = [];
            var sFinalCategory = sInferredCat;

            for (var n = nBefore; n < nAfter; n++) {
                var oNew = Scene.getNode(n);
                if (!oNew || oNew === oTarget || oNew.inherits("DzBone")) continue;
                var oNewParent = oNew.getNodeParent();
                if (oNewParent && oNewParent !== oTarget && isNodeDescendantOf(oNew, oTarget) && oNewParent !== oTarget) {
                    // Дочерний узел внутри только что загруженного предмета оставляем в его собственной иерархии
                    continue;
                }

                aNewNodes.push(oNew);
                var bNewFig = oNew.inherits("DzFigure") || oNew.inherits("DzSkeleton");
                var sNewName = String(oNew.getName() || "");
                var sNewLabel = String(oNew.getLabel() || sNewName);
                var sNodeCat = classifyWardrobeCategory(sNewName, sNewLabel, sPath, bNewFig);
                if (!oPayload.category && sNodeCat !== "clothing" && sNodeCat !== "prop") {
                    sFinalCategory = sNodeCat;
                }

                aLoadedNames.push(sNewLabel + " (" + sNodeCat + ")");
                if (bFit && bNewFig && typeof oNew.setFollowTarget === "function") {
                    oNew.setFollowTarget(oTarget);
                    aFittedNames.push(sNewLabel + " -> " + sTargetLabel);
                    hubPrint("Fit To: " + sNewLabel + " -> " + sTargetLabel);
                } else if (sAttachBone && !bNewFig) {
                    var oBone = resolveTargetBoneForAttachment(oTarget, sAttachBone);
                    if (oBone && typeof oBone.addNodeChild === "function") {
                        oBone.addNodeChild(oNew, true);
                        aParentedProps.push(sNewLabel + " @ " + String(oBone.getName()));
                        hubPrint("Прикреплено к кости: " + sNewLabel + " -> " + String(oBone.getName()));
                    }
                } else if (!bNewFig && oNew.getNodeParent() !== oTarget && !isNodeDescendantOf(oNew, oTarget)) {
                    if (typeof oTarget.addNodeChild === "function") {
                        oTarget.addNodeChild(oNew, true);
                        aParentedProps.push(sNewLabel + " @ " + sTargetLabel);
                    }
                }
            }

            var vExplicitHeel = (oPayload.heelHeightCm !== undefined)
                ? oPayload.heelHeightCm
                : ((oPayload.heelHeightM !== undefined && isFinite(Number(oPayload.heelHeightM))) ? (Number(oPayload.heelHeightM) * 100.0) : null);

            var bShouldCompensateFloor = (oPayload.compensateHeelHeight !== false)
                && (sFinalCategory === "shoes" || vExplicitHeel !== null);
            var oFloorComp = null;
            if (bShouldCompensateFloor) {
                var aCheck = [oTarget];
                for (var cn = 0; cn < aNewNodes.length; cn++) {
                    aCheck.push(aNewNodes[cn]);
                }
                oFloorComp = adjustTargetFloorCompensationCm(oTarget, aCheck, nFloorYCm, vExplicitHeel, hubPrint);
            }

            hubPrint("Надето предметов (" + sFinalCategory + "): " + aLoadedNames.length);
            return {
                subAction: "equip_and_fit",
                path: sPath,
                target: sTargetLabel,
                category: sFinalCategory,
                replacedItems: aReplaced,
                loadedNodes: aLoadedNames,
                fittedFigures: aFittedNames,
                parentedProps: aParentedProps,
                floorCompensation: oFloorComp
            };
        }

        throw new Error("Неизвестная подкоманда wardrobe_action: " + sSub + ". Доступны: list_attached_items, remove_or_hide_items, equip_and_fit.");
    }

    var DAZ_MATERIAL_PRESETS = {
        "skin": { roughness: 0.48, metallic: 0.0, ior: 1.4, subsurfaceWeight: 0.25, coatWeight: 0.05 },
        "silk": { roughness: 0.22, metallic: 0.0, ior: 1.55, coatWeight: 0.1 },
        "denim": { roughness: 0.82, metallic: 0.0, ior: 1.45, defaultColor: "#29406B" },
        "fabric": { roughness: 0.85, metallic: 0.0, ior: 1.45 },
        "leather": { roughness: 0.38, metallic: 0.0, ior: 1.5, coatWeight: 0.12, defaultColor: "#382114" },
        "gold": { roughness: 0.18, metallic: 1.0, ior: 1.5, defaultColor: "#E6B84C" },
        "silver": { roughness: 0.16, metallic: 1.0, ior: 1.5, defaultColor: "#DADDE2" },
        "chrome": { roughness: 0.06, metallic: 1.0, ior: 1.5, defaultColor: "#EBEFF5" },
        "wood": { roughness: 0.62, metallic: 0.0, ior: 1.5, defaultColor: "#704224" },
        "glass": { roughness: 0.04, metallic: 0.0, ior: 1.52, alpha: 0.15, defaultColor: "#EDF7FA" }
    };

    function matchesWildcardOrSubstringDaz(sValue, sPattern) {
        var sPat = String(sPattern || "").trim().toLowerCase();
        if (!sPat) return true;
        var sVal = String(sValue || "").toLowerCase();
        if (sPat.indexOf("*") === -1 && sPat.indexOf("?") === -1) {
            return sVal.indexOf(sPat) !== -1;
        }
        var sEscaped = sPat.replace(/[.+^${}()|[\]\\]/g, "\\$&").replace(/\*/g, ".*").replace(/\?/g, ".");
        var oRx = new RegExp("^" + sEscaped + "$", "i");
        return oRx.test(sVal);
    }

    function parseColorRgba255(vColor) {
        if (vColor === undefined || vColor === null) return null;
        if (typeof vColor === "string") {
            var sHex = String(vColor).trim();
            if (sHex.indexOf("#") === 0) sHex = sHex.slice(1);
            if (sHex.length === 6 || sHex.length === 8) {
                var nR = parseInt(sHex.slice(0, 2), 16);
                var nG = parseInt(sHex.slice(2, 4), 16);
                var nB = parseInt(sHex.slice(4, 6), 16);
                var nA = (sHex.length === 8) ? (parseInt(sHex.slice(6, 8), 16) / 255.0) : 1.0;
                if (isFinite(nR) && isFinite(nG) && isFinite(nB)) {
                    return { r255: nR, g255: nG, b255: nB, a01: isFinite(nA) ? nA : 1.0 };
                }
            }
            return null;
        }
        if (vColor instanceof Array && vColor.length >= 3) {
            var r = Number(vColor[0]);
            var g = Number(vColor[1]);
            var b = Number(vColor[2]);
            var a = (vColor.length >= 4) ? Number(vColor[3]) : 1.0;
            if (!isFinite(r) || !isFinite(g) || !isFinite(b)) return null;
            var bByteScale = (r > 1.0 || g > 1.0 || b > 1.0);
            var rOut = bByteScale ? Math.round(r) : Math.round(Math.max(0, Math.min(1, r)) * 255);
            var gOut = bByteScale ? Math.round(g) : Math.round(Math.max(0, Math.min(1, g)) * 255);
            var bOut = bByteScale ? Math.round(b) : Math.round(Math.max(0, Math.min(1, b)) * 255);
            var aOut = isFinite(a) ? ((a > 1.0) ? Math.max(0, Math.min(1, a / 255.0)) : Math.max(0, Math.min(1, a))) : 1.0;
            return { r255: rOut, g255: gOut, b255: bOut, a01: aOut };
        }
        return null;
    }

    function classifyNodeMaterialCategory(oNode) {
        if (!oNode) return "prop";
        var bIsFig = oNode.inherits("DzFigure") || oNode.inherits("DzSkeleton");
        var sName = String(oNode.getName() || "");
        var sLabel = String(oNode.getLabel() || "");
        var sHay = sName + " " + sLabel;

        if (hasAnyWordToken(sHay, ["chair", "sofa", "couch", "table", "bed", "desk", "bench", "stool", "cabinet", "shelf", "furniture", "armchair", "lamp", "rug", "pillow"])) {
            return "furniture";
        }
        if (bIsFig && typeof oNode.getFollowTarget === "function" && !oNode.getFollowTarget()) {
            if (hasAnyWordToken(sHay, ["genesis", "g1", "g2", "g3", "g8", "g9", "victoria", "michael", "figure", "body", "character"])) {
                return "body";
            }
        }
        return classifyWardrobeCategory(sName, sLabel, "", bIsFig);
    }

    function collectSurfaceTargets(oPayload) {
        var sTarget = String(oPayload.target || "").trim();
        var sCatFilter = normalizeWardrobeCategory(oPayload.targetCategory || oPayload.category || "");
        var sMatFilter = String(oPayload.material || oPayload.slot || "").trim();
        var sSlotPattern = String(oPayload.slotPattern || oPayload.pattern || "").trim();
        var vSlotIdx = (oPayload.slotIndex !== undefined && oPayload.slotIndex !== null && isFinite(Number(oPayload.slotIndex)))
            ? Number(oPayload.slotIndex)
            : null;

        var aCandidateNodes = [];
        var oSeenNodes = {};
        var nTotal = Scene.getNumNodes();

        for (var i = 0; i < nTotal; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode) continue;
            if (oNode.inherits("DzBone") || oNode.inherits("DzCamera") || oNode.inherits("DzLight")) continue;
            var oObj = (typeof oNode.getObject === "function") ? oNode.getObject() : null;
            var oShape = (oObj && typeof oObj.getCurrentShape === "function") ? oObj.getCurrentShape() : null;
            if (!oShape || typeof oShape.getNumMaterials !== "function" || oShape.getNumMaterials() <= 0) continue;

            var sName = String(oNode.getName() || "");
            var sLabel = String(oNode.getLabel() || "");
            if (sTarget) {
                var bMatchTarget = matchesWildcardOrSubstringDaz(sName, sTarget) || matchesWildcardOrSubstringDaz(sLabel, sTarget);
                if (!bMatchTarget) continue;
            } else if (!sCatFilter) {
                var oPrimary = Scene.getPrimarySelection();
                if (oPrimary && oNode !== oPrimary && !isNodeDescendantOf(oNode, oPrimary)) {
                    var oFollow = (typeof oNode.getFollowTarget === "function") ? oNode.getFollowTarget() : null;
                    if (oFollow !== oPrimary) continue;
                }
            }

            if (sCatFilter && sCatFilter !== "all") {
                var sNodeCat = classifyNodeMaterialCategory(oNode);
                if (!matchesWardrobeCategoryFilter(sNodeCat, sCatFilter)) continue;
            }

            var sUniqueKey = sName + "::" + i;
            if (!oSeenNodes[sUniqueKey]) {
                oSeenNodes[sUniqueKey] = true;
                aCandidateNodes.push({ node: oNode, shape: oShape, category: classifyNodeMaterialCategory(oNode) });
            }
        }

        if (aCandidateNodes.length === 0 && !sTarget && !sCatFilter) {
            var oFallback = findTargetNode("");
            if (oFallback) {
                var oFObj = oFallback.getObject ? oFallback.getObject() : null;
                var oFShape = (oFObj && typeof oFObj.getCurrentShape === "function") ? oFObj.getCurrentShape() : null;
                if (oFShape && typeof oFShape.getNumMaterials === "function" && oFShape.getNumMaterials() > 0) {
                    aCandidateNodes.push({ node: oFallback, shape: oFShape, category: classifyNodeMaterialCategory(oFallback) });
                }
            }
        }

        var aMatches = [];
        for (var n = 0; n < aCandidateNodes.length; n++) {
            var oItem = aCandidateNodes[n];
            var nMats = oItem.shape.getNumMaterials();
            for (var m = 0; m < nMats; m++) {
                if (vSlotIdx !== null && m !== vSlotIdx) continue;
                var oMat = oItem.shape.getMaterial(m);
                if (!oMat) continue;
                var sMatName = String(oMat.getName() || "");
                var sMatLabel = String(oMat.getLabel() || sMatName);

                if (sMatFilter) {
                    var bExact = (sMatName.toLowerCase() === sMatFilter.toLowerCase() || sMatLabel.toLowerCase() === sMatFilter.toLowerCase());
                    var bWild = matchesWildcardOrSubstringDaz(sMatName, sMatFilter) || matchesWildcardOrSubstringDaz(sMatLabel, sMatFilter);
                    if (!bExact && !bWild) continue;
                }
                if (sSlotPattern) {
                    var bPat = matchesWildcardOrSubstringDaz(sMatName, sSlotPattern) || matchesWildcardOrSubstringDaz(sMatLabel, sSlotPattern);
                    if (!bPat) continue;
                }

                aMatches.push({
                    node: oItem.node,
                    shape: oItem.shape,
                    nodeCategory: oItem.category,
                    slotIndex: m,
                    material: oMat,
                    name: sMatName,
                    label: sMatLabel
                });
            }
        }

        return aMatches;
    }

    function findMaterialProperty(oMat, aCandidateNames) {
        if (!oMat || !(aCandidateNames instanceof Array)) return null;
        for (var i = 0; i < aCandidateNames.length; i++) {
            var sCand = String(aCandidateNames[i]);
            if (typeof oMat.findPropertyByLabel === "function") {
                var oByLbl = oMat.findPropertyByLabel(sCand);
                if (oByLbl) return oByLbl;
            }
            if (typeof oMat.findProperty === "function") {
                var oByName = oMat.findProperty(sCand);
                if (oByName) return oByName;
            }
        }

        if (typeof oMat.getNumProperties === "function") {
            var nProps = oMat.getNumProperties();
            for (var c = 0; c < aCandidateNames.length; c++) {
                var sTargetLower = String(aCandidateNames[c]).toLowerCase();
                var sTargetNorm = normalizeKey(sTargetLower);
                for (var p = 0; p < nProps; p++) {
                    var oProp = oMat.getProperty(p);
                    if (!oProp) continue;
                    var sPN = String(oProp.getName() || "").toLowerCase();
                    var sPL = String(oProp.getLabel() || "").toLowerCase();
                    if (sPN === sTargetLower || sPL === sTargetLower || normalizeKey(sPN) === sTargetNorm || normalizeKey(sPL) === sTargetNorm) {
                        return oProp;
                    }
                }
            }
        }
        return null;
    }

    function setMaterialColorProp(oMat, aNames, oRgba) {
        if (!oMat || !oRgba) return false;
        var oProp = findMaterialProperty(oMat, aNames);
        var oColor = new Color(oRgba.r255, oRgba.g255, oRgba.b255);
        if (oProp) {
            if (typeof oProp.setColorValue === "function") {
                oProp.setColorValue(oColor);
                return true;
            }
            if (typeof oProp.setValue === "function") {
                oProp.setValue(oColor);
                return true;
            }
        }
        if (typeof oMat.setDiffuseColor === "function") {
            oMat.setDiffuseColor(oColor);
            return true;
        }
        return false;
    }

    function setMaterialScalarProp(oMat, aNames, nValue) {
        if (!oMat || !isFinite(Number(nValue))) return false;
        var oProp = findMaterialProperty(oMat, aNames);
        if (!oProp || typeof oProp.setValue !== "function") return false;
        oProp.setValue(Number(nValue));
        return true;
    }

    function setMaterialTextureProp(oMat, aNames, sImagePath, bIsColorMap) {
        var sCleanPath = String(sImagePath || "").trim().replace(/\\/g, "/");
        if (!sCleanPath || !(new DzFileInfo(sCleanPath)).exists()) {
            return { ok: false, reason: "Файл текстуры не найден: " + sCleanPath };
        }
        var oImgMgr = (typeof App.getImageMgr === "function") ? App.getImageMgr() : null;
        if (!oImgMgr || typeof oImgMgr.getImage !== "function") {
            return { ok: false, reason: "DzImageMgr недоступен." };
        }
        var oImg = oImgMgr.getImage(sCleanPath);
        if (!oImg) {
            return { ok: false, reason: "DzImageMgr не смог загрузить текстуру: " + sCleanPath };
        }

        var oProp = findMaterialProperty(oMat, aNames);
        if (oProp) {
            if (typeof oProp.setValue === "function" && oProp.inherits && oProp.inherits("DzImageProperty")) {
                oProp.setValue(oImg);
                return { ok: true, path: sCleanPath, property: String(oProp.getLabel() || oProp.getName()) };
            }
            if (typeof oProp.setMap === "function") {
                oProp.setMap(oImg);
                return { ok: true, path: sCleanPath, property: String(oProp.getLabel() || oProp.getName()) };
            }
            if (typeof oProp.setMapValue === "function") {
                oProp.setMapValue(oImg);
                return { ok: true, path: sCleanPath, property: String(oProp.getLabel() || oProp.getName()) };
            }
        }

        if (bIsColorMap && typeof oMat.setColorMap === "function") {
            oMat.setColorMap(oImg);
            return { ok: true, path: sCleanPath, property: "ColorMap" };
        }

        return { ok: false, reason: "Свойство карты текстур не найдено на материале '" + String(oMat.getLabel() || oMat.getName()) + "'." };
    }

    function applyMaterialPresetDuf(aSurfaceMatches, sPresetPath, hubPrint) {
        var sClean = String(sPresetPath || "").trim().replace(/\\/g, "/");
        if (!sClean || !(new DzFileInfo(sClean)).exists()) {
            throw new Error("Файл material-пресета (.duf) не найден: " + sClean);
        }
        var oContentMgr = App.getContentMgr();
        if (!oContentMgr) {
            throw new Error("ContentMgr недоступен.");
        }

        var aNodesToSelect = [];
        var oSeenNode = {};
        for (var i = 0; i < aSurfaceMatches.length; i++) {
            var oEntry = aSurfaceMatches[i];
            var sKey = String(oEntry.node.getName() || "") + "::" + String(oEntry.node.getLabel() || "");
            if (!oSeenNode[sKey]) {
                oSeenNode[sKey] = true;
                aNodesToSelect.push(oEntry.node);
            }
        }

        Scene.selectAllNodes(false);
        for (var n = 0; n < aNodesToSelect.length; n++) {
            aNodesToSelect[n].select(true);
        }

        var nSelectedSurfaces = 0;
        var aShapeHandled = [];
        for (var s = 0; s < aSurfaceMatches.length; s++) {
            var oShape = aSurfaceMatches[s].shape;
            var bSeenShape = false;
            for (var h = 0; h < aShapeHandled.length; h++) {
                if (aShapeHandled[h] === oShape) {
                    bSeenShape = true;
                    break;
                }
            }
            if (!bSeenShape) {
                aShapeHandled.push(oShape);
                if (typeof oShape.selectAllMaterials === "function") {
                    oShape.selectAllMaterials(false);
                }
            }
            if (typeof aSurfaceMatches[s].material.select === "function") {
                aSurfaceMatches[s].material.select(true);
                nSelectedSurfaces++;
            }
        }

        var bOpened = oContentMgr.openFile(sClean, true);
        if (!bOpened) {
            throw new Error("ContentMgr.openFile вернул false для material-пресета: " + sClean);
        }

        if (hubPrint) {
            hubPrint("Применён .duf material-пресет '" + sClean + "' к узлам: " + aNodesToSelect.length + ", поверхностям: " + nSelectedSurfaces);
        }
        return {
            presetDufPath: sClean,
            selectedNodesCount: aNodesToSelect.length,
            selectedSurfacesCount: nSelectedSurfaces
        };
    }

    function runSetSurfaceMaterialAction(oPayload, hubPrint) {
        var sSub = String(oPayload.subAction || oPayload.operation || "").trim().toLowerCase();
        var aMatches = collectSurfaceTargets(oPayload);
        if (aMatches.length === 0) {
            throw new Error("Не найдены подходящие поверхности (DzMaterial) по заданным фильтрам (target/targetCategory/material/slotPattern).");
        }

        if (sSub === "list_surfaces" || sSub === "list" || sSub === "inspect") {
            var aList = [];
            for (var l = 0; l < aMatches.length; l++) {
                var oM = aMatches[l];
                var oDiffMap = (typeof oM.material.getColorMap === "function") ? oM.material.getColorMap() : null;
                aList.push({
                    node: String(oM.node.getLabel() || oM.node.getName()),
                    category: oM.nodeCategory,
                    slotIndex: oM.slotIndex,
                    name: oM.name,
                    label: oM.label,
                    className: String(oM.material.className ? oM.material.className() : ""),
                    diffuseMap: oDiffMap ? String(oDiffMap.getFilename() || "") : ""
                });
            }
            return {
                subAction: "list_surfaces",
                count: aList.length,
                surfaces: aList
            };
        }

        var sPresetDufPath = String(oPayload.presetPath || oPayload.materialPresetPath || oPayload.dufPath || "").trim();
        var oDufResult = null;
        if (sPresetDufPath) {
            oDufResult = applyMaterialPresetDuf(aMatches, sPresetDufPath, hubPrint);
            // После загрузки .duf пересчитываем ссылки на поверхности, если нужно донастроить цвет/прозрачность сверху
            aMatches = collectSurfaceTargets(oPayload);
        }

        var sPresetName = String(oPayload.preset || "").trim().toLowerCase();
        var oPresetCfg = null;
        if (sPresetName) {
            oPresetCfg = DAZ_MATERIAL_PRESETS[sPresetName];
            if (!oPresetCfg) {
                throw new Error("Неизвестный пресет материала '" + sPresetName + "' в DAZ set_surface_material.");
            }
        }

        var vColorRaw = (oPayload.baseColor !== undefined) ? oPayload.baseColor : ((oPayload.color !== undefined) ? oPayload.color : (oPresetCfg && oPresetCfg.defaultColor ? oPresetCfg.defaultColor : undefined));
        var oColorRgba = parseColorRgba255(vColorRaw);
        var oEmColorRgba = parseColorRgba255(oPayload.emissionColor);

        var vRough = (oPayload.roughness !== undefined) ? Number(oPayload.roughness) : (oPresetCfg && oPresetCfg.roughness !== undefined ? oPresetCfg.roughness : null);
        var vMetal = (oPayload.metallic !== undefined) ? Number(oPayload.metallic) : (oPresetCfg && oPresetCfg.metallic !== undefined ? oPresetCfg.metallic : null);
        var vIor = (oPayload.ior !== undefined) ? Number(oPayload.ior) : (oPresetCfg && oPresetCfg.ior !== undefined ? oPresetCfg.ior : null);
        var vAlpha = (oPayload.cutoutOpacity !== undefined)
            ? Number(oPayload.cutoutOpacity)
            : ((oPayload.alpha !== undefined)
                ? Number(oPayload.alpha)
                : ((oPayload.opacity !== undefined)
                    ? Number(oPayload.opacity)
                    : (oPresetCfg && oPresetCfg.alpha !== undefined ? oPresetCfg.alpha : null)));
        var vSubsurface = (oPayload.subsurfaceWeight !== undefined) ? Number(oPayload.subsurfaceWeight) : (oPresetCfg && oPresetCfg.subsurfaceWeight !== undefined ? oPresetCfg.subsurfaceWeight : null);
        var vCoat = (oPayload.coatWeight !== undefined) ? Number(oPayload.coatWeight) : (oPresetCfg && oPresetCfg.coatWeight !== undefined ? oPresetCfg.coatWeight : null);
        var vEmStrength = (oPayload.emissionStrength !== undefined) ? Number(oPayload.emissionStrength) : null;

        var sDiffusePath = oPayload.diffusePath || oPayload.baseColorPath || oPayload.albedoPath || "";
        var sRoughPath = oPayload.roughnessPath || "";
        var sMetalPath = oPayload.metallicPath || "";
        var sNormalPath = oPayload.normalPath || "";
        var sBumpPath = oPayload.bumpPath || "";
        var sOpacityPath = oPayload.opacityPath || oPayload.alphaPath || "";
        var sEmissionPath = oPayload.emissionPath || "";

        var aUpdated = [];
        var aMissingTextures = [];

        for (var i = 0; i < aMatches.length; i++) {
            var oEntry = aMatches[i];
            var oMat = oEntry.material;
            var aAppliedFields = [];

            if (oColorRgba && setMaterialColorProp(oMat, ["Base Color", "Diffuse Color", "Diffuse"], oColorRgba)) {
                aAppliedFields.push("color");
            }
            if (vRough !== null && isFinite(vRough) && setMaterialScalarProp(oMat, ["Glossy Roughness", "Roughness", "Specular Roughness", "Glossiness"], vRough)) {
                aAppliedFields.push("roughness=" + vRough);
            }
            if (vMetal !== null && isFinite(vMetal) && setMaterialScalarProp(oMat, ["Metallic Weight", "Metallicity", "Metallic Flakes Weight"], vMetal)) {
                aAppliedFields.push("metallic=" + vMetal);
            }
            if (vIor !== null && isFinite(vIor) && setMaterialScalarProp(oMat, ["Refraction Index", "IOR", "Index of Refraction"], vIor)) {
                aAppliedFields.push("ior=" + vIor);
            }
            if (vAlpha !== null && isFinite(vAlpha) && setMaterialScalarProp(oMat, ["Cutout Opacity", "Opacity Strength", "Opacity"], vAlpha)) {
                aAppliedFields.push("cutoutOpacity=" + vAlpha);
            }
            if (vSubsurface !== null && isFinite(vSubsurface) && setMaterialScalarProp(oMat, ["Translucency Weight", "Subsurface Weight", "SSS Amount"], vSubsurface)) {
                aAppliedFields.push("subsurface=" + vSubsurface);
            }
            if (vCoat !== null && isFinite(vCoat) && setMaterialScalarProp(oMat, ["Top Coat Weight", "Coat Weight"], vCoat)) {
                aAppliedFields.push("coat=" + vCoat);
            }
            if (oEmColorRgba && setMaterialColorProp(oMat, ["Emission Color"], oEmColorRgba)) {
                aAppliedFields.push("emissionColor");
            }
            if (vEmStrength !== null && isFinite(vEmStrength) && setMaterialScalarProp(oMat, ["Luminance", "Emission Temperature", "Emission Strength"], vEmStrength)) {
                aAppliedFields.push("emissionStrength=" + vEmStrength);
            }

            var aTexOps = [
                { key: "diffusePath", path: sDiffusePath, names: ["Base Color", "Diffuse Color", "Diffuse"], isColor: true },
                { key: "roughnessPath", path: sRoughPath, names: ["Glossy Roughness", "Roughness"], isColor: false },
                { key: "metallicPath", path: sMetalPath, names: ["Metallic Weight", "Metallicity"], isColor: false },
                { key: "normalPath", path: sNormalPath, names: ["Normal Map", "Normal"], isColor: false },
                { key: "bumpPath", path: sBumpPath, names: ["Bump Strength", "Bump"], isColor: false },
                { key: "opacityPath", path: sOpacityPath, names: ["Cutout Opacity", "Opacity Strength"], isColor: false },
                { key: "emissionPath", path: sEmissionPath, names: ["Emission Color"], isColor: true }
            ];

            for (var t = 0; t < aTexOps.length; t++) {
                var oTexOp = aTexOps[t];
                if (!oTexOp.path) continue;
                var oTexRes = setMaterialTextureProp(oMat, oTexOp.names, oTexOp.path, oTexOp.isColor);
                if (oTexRes.ok) {
                    aAppliedFields.push(oTexOp.key);
                } else {
                    aMissingTextures.push(oEntry.label + " (" + oTexOp.key + "): " + oTexRes.reason);
                }
            }

            aUpdated.push({
                node: String(oEntry.node.getLabel() || oEntry.node.getName()),
                surface: oEntry.label,
                slotIndex: oEntry.slotIndex,
                applied: aAppliedFields
            });
        }

        if (hubPrint) {
            hubPrint("Обновлено поверхностей DAZ: " + aUpdated.length + (sPresetName ? (" (пресет: " + sPresetName + ")") : ""));
        }

        return {
            matchedSurfacesCount: aMatches.length,
            updatedSurfaces: aUpdated,
            presetApplied: sPresetName,
            dufPreset: oDufResult,
            missingTextures: aMissingTextures
        };
    }

    function executePendingCommand(sBridgeDir) {
        var sCmdPath = sBridgeDir + "/daz_command.json";
        var oInfo = new DzFileInfo(sCmdPath);
        if (!oInfo.exists()) {
            return false;
        }

        var oPayload = readJsonFile(sCmdPath);
        var oDel = new DzFile(sCmdPath);
        oDel.remove();

        if (!oPayload) {
            return false;
        }

        var sAction = String(oPayload.action || "exec").toLowerCase();
        var aLogs = [];
        var oCapturedData = null;
        var oRes = {
            id: oPayload.id || "",
            ok: true,
            output: "",
            error: "",
            data: null
        };

        var hubPrint = function (msg) {
            aLogs.push(String(msg));
            print("[DAZ Live] " + String(msg));
        };

        var hubData = function (dataObj) {
            oCapturedData = dataObj;
        };

        if (sAction === "inspect_scene") {
            try {
                oCapturedData = inspectCurrentScene(oPayload.maxPropsPerNode || 60);
                oRes.data = oCapturedData;
                oRes.output = "Снимок сцены DAZ собран (узлов: " + oCapturedData.totalNodesInScene + ").";
            } catch (errInspect) {
                oRes.ok = false;
                oRes.error = String(errInspect);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "search_morphs") {
            try {
                oCapturedData = searchNodeMorphs(
                    String(oPayload.target || ""),
                    String(oPayload.query || ""),
                    oPayload.limit || 40,
                    String(oPayload.category || ""),
                    oPayload.activeOnly === true);
                oRes.data = oCapturedData;
                oRes.output = "Найдено морфов/свойств в сцене: " + oCapturedData.matchCount + ".";
            } catch (errMorphSearch) {
                oRes.ok = false;
                oRes.error = String(errMorphSearch);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "get_active_morphs") {
            try {
                oCapturedData = searchNodeMorphs(
                    String(oPayload.target || ""),
                    String(oPayload.query || ""),
                    oPayload.limit || 80,
                    String(oPayload.category || ""),
                    true);
                oRes.data = oCapturedData;
                oRes.output = "Активных морфов/свойств в сцене: " + oCapturedData.matchCount + ".";
            } catch (errActiveMorphs) {
                oRes.ok = false;
                oRes.error = String(errActiveMorphs);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "search_library") {
            try {
                oCapturedData = searchContentLibrary(String(oPayload.query || ""), oPayload.limit || 25, oPayload.priorityDirs || [], sBridgeDir);
                oRes.data = oCapturedData;
                oRes.output = "Найдено файлов в библиотеке DAZ: " + oCapturedData.matchCount + " (проверено: " + oCapturedData.scannedFiles + ").";
            } catch (errSearch) {
                oRes.ok = false;
                oRes.error = String(errSearch);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "capture_qa_views") {
            try {
                oCapturedData = runCaptureQaViewsAction(oPayload);
                oRes.data = oCapturedData;
                oRes.output = "Снято QA-ракурсов DAZ Viewport: " + oCapturedData.views.length + " в " + oCapturedData.outputDir + ".";
            } catch (errQa) {
                oRes.ok = false;
                oRes.error = String(errQa);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "inspect_scene_spatial" || sAction === "spatial_inspect" || sAction === "inspect_spatial") {
            try {
                oCapturedData = runInspectSceneSpatialAction(oPayload);
                oRes.data = oCapturedData;
                oRes.output = "Пространственный анализ сцены DAZ: объектов=" + oCapturedData.objectCount + ", мебели=" + oCapturedData.furnitureCount + ".";
            } catch (errSpatial) {
                oRes.ok = false;
                oRes.error = String(errSpatial);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "validate_scene_qa") {
            try {
                oCapturedData = runValidateSceneQaAction(oPayload);
                oRes.data = oCapturedData;
                oRes.output = oCapturedData.passed
                    ? "QA-проверка DAZ пройдена без замечаний."
                    : ("QA-проверка DAZ нашла " + oCapturedData.issueCount + " замечаний.");
            } catch (errVal) {
                oRes.ok = false;
                oRes.error = String(errVal);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "wardrobe_action" || sAction === "daz_wardrobe") {
            var sWardrobeSub = String(oPayload.subAction || oPayload.operation || oPayload.mode || "list_attached_items").toLowerCase();
            if (sWardrobeSub === "list_attached_items" || sWardrobeSub === "list" || sWardrobeSub === "inventory") {
                try {
                    oCapturedData = runWardrobeAction(oPayload, hubPrint);
                    oRes.data = oCapturedData;
                    oRes.output = "Надето на '" + oCapturedData.target + "': " + oCapturedData.count + " предметов.";
                } catch (errWardrobeRead) {
                    oRes.ok = false;
                    oRes.error = String(errWardrobeRead);
                }
                writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
                return true;
            }

            beginUndo();
            try {
                oCapturedData = runWardrobeAction(oPayload, hubPrint);
                acceptUndo("Universal3DHub wardrobe_action (" + sWardrobeSub + ")");
                oRes.data = oCapturedData;
                oRes.output = aLogs.join("\n") || ("Выполнено действие гардероба: " + sWardrobeSub);
            } catch (errWardrobeMut) {
                cancelUndo();
                oRes.ok = false;
                oRes.output = aLogs.join("\n");
                oRes.error = String(errWardrobeMut);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "set_surface_material" || sAction === "daz_material_swap" || sAction === "material_texture_swap") {
            var sMatSub = String(oPayload.subAction || oPayload.operation || "").trim().toLowerCase();
            if (sMatSub === "list_surfaces" || sMatSub === "list" || sMatSub === "inspect") {
                try {
                    oCapturedData = runSetSurfaceMaterialAction(oPayload, hubPrint);
                    oRes.data = oCapturedData;
                    oRes.output = "Найдено поверхностей DAZ: " + oCapturedData.count + ".";
                } catch (errMatList) {
                    oRes.ok = false;
                    oRes.error = String(errMatList);
                }
                writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
                return true;
            }

            beginUndo();
            try {
                oCapturedData = runSetSurfaceMaterialAction(oPayload, hubPrint);
                acceptUndo("Universal3DHub set_surface_material");
                oRes.data = oCapturedData;
                oRes.output = aLogs.join("\n") || ("Обновлено поверхностей DAZ: " + oCapturedData.matchedSurfacesCount);
            } catch (errMatMut) {
                cancelUndo();
                oRes.ok = false;
                oRes.output = aLogs.join("\n");
                oRes.error = String(errMatMut);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "capture_scene_pose_hierarchy") {
            try {
                oCapturedData = runCaptureScenePoseHierarchyAction(oPayload, hubPrint);
                oRes.data = oCapturedData;
                oRes.output = aLogs.join("\n") || ("Захвачена иерархия позы DAZ: костей=" + oCapturedData.bones.length + ", пропсов=" + oCapturedData.prop_nodes.length + ", морфов=" + oCapturedData.morph_targets.length + ".");
            } catch (errCapPose) {
                oRes.ok = false;
                oRes.error = String(errCapPose);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "set_morphs" || sAction === "load_and_fit" || sAction === "pose_and_keyframe" || sAction === "pose_to_pose_animate" || sAction === "animate_pose_to_pose" || sAction === "apply_baked_animation" || sAction === "fit_pose_to_surface" || sAction === "semantic_pose_in_scene" || sAction === "semantic_pose" || sAction === "import_3d_file") {
            beginUndo();
            try {
                if (sAction === "set_morphs") {
                    oCapturedData = runSetMorphsAction(oPayload, hubPrint);
                } else if (sAction === "load_and_fit") {
                    oCapturedData = runLoadAndFitAction(oPayload, hubPrint);
                } else if (sAction === "apply_baked_animation") {
                    oCapturedData = runApplyBakedAnimationAction(oPayload, hubPrint);
                } else if (sAction === "pose_and_keyframe" || sAction === "pose_to_pose_animate" || sAction === "animate_pose_to_pose") {
                    oCapturedData = runPoseAndKeyframeAction(oPayload, hubPrint);
                } else if (sAction === "fit_pose_to_surface" || sAction === "semantic_pose_in_scene" || sAction === "semantic_pose") {
                    oCapturedData = runFitPoseToSurfaceAction(oPayload, hubPrint);
                } else {
                    oCapturedData = runImport3dFileAction(oPayload, hubPrint);
                }
                acceptUndo("Universal3DHub " + sAction);
                oRes.data = oCapturedData;
                oRes.output = aLogs.join("\n") || ("Выполнено действие: " + sAction);
            } catch (errAtomic) {
                cancelUndo();
                oRes.ok = false;
                oRes.output = aLogs.join("\n");
                oRes.error = String(errAtomic);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (!oPayload.code) {
            oRes.ok = false;
            oRes.error = "Пустой код команды (action=" + sAction + ").";
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        // Обязательный шаг Undo перед выполнением AI-скрипта
        beginUndo();
        try {
            var oContentMgr = App.getContentMgr();
            var fn = new Function("hubPrint", "hubData", "Scene", "App", "ContentMgr", String(oPayload.code));
            fn(hubPrint, hubData, Scene, App, oContentMgr);
            acceptUndo("Universal3DHub AI Command");
            oRes.data = oCapturedData;
            oRes.output = aLogs.join("\n");
            if (!oRes.output) {
                oRes.output = "Скрипт DAZ выполнен успешно (Undo сохранен).";
            }
        } catch (err) {
            cancelUndo();
            oRes.ok = false;
            oRes.output = aLogs.join("\n");
            oRes.error = String(err);
        }

        writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
        return true;
    }

    function runInteractiveWatchDialog(sBridgeDir) {
        var oDlg = new DzBasicDialog();
        oDlg.caption = "Universal 3D Hub — DAZ Live Bridge (Two-Way)";

        var oLabel = new DzLabel(oDlg);
        oLabel.text = "Двусторонний Live Watch активен.\nПоддержка: AI-скрипты (Undo), инспектор сцены и поиск по библиотеке ContentMgr.\nНе закрывайте окно, пока работаете с DAZ Agent / Копилотом.";
        oDlg.addWidget(oLabel);

        var oStatus = new DzLabel(oDlg);
        oStatus.text = "Выполнено команд: 0";
        oDlg.addWidget(oStatus);

        var nCount = 0;
        var oTimer = new DzTimer();
        oTimer.interval = 400;
        oTimer.timeout.connect(function () {
            writeHeartbeat(sBridgeDir);
            if (executePendingCommand(sBridgeDir)) {
                nCount++;
                oStatus.text = "Выполнено команд: " + nCount + " (последняя в " + (new Date()).toLocaleTimeString() + ")";
            }
        });

        writeHeartbeat(sBridgeDir);
        oTimer.start();
        oDlg.exec();
        oTimer.stop();
    }

    function main() {
        var sBridgeDir = getBridgeDir();
        if (!sBridgeDir) {
            print("ERROR: LOCALAPPDATA not available for daz_live_exec.dsa.");
            return;
        }

        if (executePendingCommand(sBridgeDir)) {
            return;
        }

        runInteractiveWatchDialog(sBridgeDir);
    }

    main();
})();
```

### `Universal3DHub/Universal3DHub.Tests/LiveBridgeAnimationContractTests.cs` (255 строк)

```csharp
using System.IO;
using System.Numerics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class LiveBridgeAnimationContractTests
{
    private static string ResolveRepoFile(params string[] relativeParts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(new[] { dir.FullName }.Concat(relativeParts).ToArray());
            if (File.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }
        throw new FileNotFoundException($"Не найден файл репозитория: {Path.Combine(relativeParts)}");
    }

    [Fact]
    public void BuildCaptureAndApplyPayloads_ContainExpectedContractFields()
    {
        var capturePayload = LiveBridgeService.BuildCaptureScenePoseHierarchyPayload("Genesis8Female_Rig", SkeletonType.Genesis8Female);
        Assert.Equal("capture_scene_pose_hierarchy", capturePayload["action"]);
        Assert.Equal("Genesis8Female_Rig", capturePayload["target"]);
        Assert.Equal("Genesis8Female_Rig", capturePayload["armatureName"]);
        Assert.Equal("Genesis8Female", capturePayload["skeletonHint"]);

        var track = new BakedAnimationTrack
        {
            Station = NodeType.Blender,
            SkeletonType = SkeletonType.Genesis8Female,
            Fps = 30,
            StartFrame = 0,
            EndFrame = 30,
            UnitScaleFromCm = 1.0,
            RotationFormat = "Quaternion",
            Frames =
            [
                new BakedAnimationFrame
                {
                    Frame = 0,
                    Bones =
                    {
                        ["pelvis"] = new BakedBoneTransform
                        {
                            WorldPosition = new SolverVec3(0f, 0f, 95f),
                            WorldRotation = SolverQuat.Identity
                        }
                    },
                    Props =
                    {
                        ["Sword_Prop"] = new BakedBoneTransform
                        {
                            WorldPosition = new SolverVec3(25f, -10f, 110f),
                            WorldRotation = SolverQuat.Identity
                        }
                    },
                    Morphs =
                    {
                        ["CTRLBreathing"] = 0.45f
                    }
                }
            ]
        };

        var applyPayload = LiveBridgeService.BuildApplyBakedAnimationPayload(track, "Genesis8Female_Rig", clearRange: true);
        Assert.Equal("apply_baked_animation", applyPayload["action"]);
        Assert.Equal("Blender", applyPayload["station"]);
        Assert.Equal("Genesis8Female", applyPayload["skeleton_type"]);
        Assert.Equal(30, applyPayload["fps"]);
        Assert.Equal(0, applyPayload["start_frame"]);
        Assert.Equal(30, applyPayload["end_frame"]);
        Assert.Equal(true, applyPayload["clear_range"]);
        Assert.Equal("Genesis8Female_Rig", applyPayload["target"]);

        var serialized = JsonSerializer.Serialize(applyPayload);
        Assert.Contains("\"world_position\"", serialized, StringComparison.Ordinal);
        Assert.Contains("\"Sword_Prop\"", serialized, StringComparison.Ordinal);
        Assert.Contains("\"CTRLBreathing\"", serialized, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseScenePoseHierarchy_ParsesDazAndBlenderJsonAndFeedsAnimationSolver()
    {
        const string dazJson = """
        {
          "active_station": "DAZ",
          "skeleton_type": "Genesis8Female",
          "archetype": "humanoid",
          "armature_name": "Genesis 8 Female",
          "bones": [
            {
              "name": "hip",
              "parent_name": null,
              "world_position": { "x": 0.0, "y": 95.0, "z": 0.0 },
              "world_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "local_position": { "x": 0.0, "y": 95.0, "z": 0.0 },
              "local_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "scale": { "x": 1.0, "y": 1.0, "z": 1.0 },
              "calibrated_length_cm": 0.0
            },
            {
              "name": "abdomenLower",
              "parent_name": "hip",
              "world_position": { "x": 0.0, "y": 107.0, "z": 0.0 },
              "world_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "local_position": { "x": 0.0, "y": 12.0, "z": 0.0 },
              "local_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "scale": { "x": 1.0, "y": 1.0, "z": 1.0 },
              "calibrated_length_cm": 12.0
            },
            {
              "name": "lForearmBend",
              "parent_name": "abdomenLower",
              "world_position": { "x": 35.0, "y": 135.0, "z": 0.0 },
              "world_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "local_position": { "x": 35.0, "y": 28.0, "z": 0.0 },
              "local_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "scale": { "x": 1.0, "y": 1.0, "z": 1.0 },
              "calibrated_length_cm": 26.5
            }
          ],
          "keyframe_poses": [
            {
              "frame": 0,
              "bones": {
                "lForearmBend": {
                  "local_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 }
                }
              }
            },
            {
              "frame": 20,
              "bones": {
                "lForearmBend": {
                  "local_rotation": { "x": 0.0, "y": 0.642788, "z": 0.0, "w": 0.766044 }
                }
              }
            }
          ],
          "prop_nodes": [
            {
              "name": "Cup_Right",
              "parent_name": "hip",
              "world_position": { "x": 38.0, "y": 133.0, "z": 5.0 },
              "world_rotation": { "x": 0.0, "y": 0.0, "z": 0.0, "w": 1.0 },
              "scale": { "x": 1.0, "y": 1.0, "z": 1.0 }
            }
          ],
          "morph_targets": [
            {
              "mesh_name": "Jacket",
              "morph_name": "JCM_Jacket_Elbow_Crease",
              "value": 0.0,
              "is_clothing_mesh": true
            }
          ]
        }
        """;

        var parsed = LiveBridgeService.ParseScenePoseHierarchy(dazJson, NodeType.DAZ, SkeletonType.Genesis8Female);
        Assert.NotNull(parsed);
        Assert.Equal(NodeType.DAZ, parsed.ActiveStation);
        Assert.Equal(SkeletonType.Genesis8Female, parsed.SkeletonType);
        Assert.Equal(3, parsed.Bones.Count);
        Assert.Equal(2, parsed.KeyframePoses.Count);
        Assert.Single(parsed.PropNodes);
        Assert.Single(parsed.MorphTargets);
        Assert.True(parsed.MorphTargets[0].IsClothingMesh);

        var mappingService = new BoneMappingService();
        var doc = mappingService.LoadMapping(ResolveRepoFile("bone_mapping.json"));
        var solver = new AnimationSolverService(mappingService);
        var request = new BioTransitionRequest
        {
            Fps = 30,
            StartFrame = 0,
            EndFrame = 20,
            IkLimbs = new IkLimbsSettings { LockedEffectors = [] },
            RigidSockets =
            [
                new RigidSocketSpec { PropNode = "Cup_Right", AttachBone = "abdomenLower", MaintainInitialOffset = true }
            ]
        };

        var track = solver.SolveTransition(request, parsed, null, doc);
        Assert.Equal(NodeType.DAZ, track.Station);
        Assert.Equal(21, track.Frames.Count);
        Assert.Contains(track.Frames, f => f.Props.ContainsKey("Cup_Right"));
    }

    [Fact]
    public async Task CaptureAndApply_RejectUnsupportedStationCleanlyWithoutThrowing()
    {
        var bridge = new LiveBridgeService(new ProcessRunnerService());
        var settings = new AppSettings();

        var capture = await bridge.CaptureScenePoseHierarchyAsync(NodeType.ModKit, settings);
        Assert.False(capture.Ok);
        Assert.Null(capture.Hierarchy);
        Assert.Contains("capture_scene_pose_hierarchy", capture.Error, StringComparison.Ordinal);

        var track = new BakedAnimationTrack { Station = NodeType.ModKit };
        var apply = await bridge.ApplyBakedAnimationAsync(NodeType.ModKit, track, settings);
        Assert.False(apply.Ok);
        Assert.Contains("apply_baked_animation", apply.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void DazLiveExecScript_ImplementsCaptureAndBakeContractsInStrictEs5()
    {
        var dazPath = ResolveRepoFile("Scripts", "daz_live_exec.dsa");
        var source = File.ReadAllText(dazPath);

        Assert.Contains("capture_scene_pose_hierarchy", source, StringComparison.Ordinal);
        Assert.Contains("apply_baked_animation", source, StringComparison.Ordinal);
        Assert.Contains("runCaptureScenePoseHierarchyAction", source, StringComparison.Ordinal);
        Assert.Contains("runApplyBakedAnimationAction", source, StringComparison.Ordinal);
        Assert.Contains("oBoneNodeCache", source, StringComparison.Ordinal);
        Assert.Contains("oMorphCtrlCache", source, StringComparison.Ordinal);
        Assert.Contains("beginUndo();", source, StringComparison.Ordinal);
        Assert.Contains("acceptUndo(", source, StringComparison.Ordinal);

        // Strip strings & comments to assert zero ES6 tokens (let/const/=>/template backticks)
        var stripped = Regex.Replace(source, @"//.*?$|/\*[\s\S]*?\*/|""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])*'", " ", RegexOptions.Multiline);
        Assert.DoesNotContain("`", stripped, StringComparison.Ordinal);
        Assert.DoesNotContain("=>", stripped, StringComparison.Ordinal);
        Assert.False(Regex.IsMatch(stripped, @"\b(let|const)\b"), "daz_live_exec.dsa должен оставаться строго ES5 без let/const.");
    }

    [Fact]
    public void BlenderLiveAddonScript_ImplementsCaptureAndBakeContractsWithSlottedActionsAndUndo()
    {
        var blenderPath = ResolveRepoFile("Scripts", "blender_live_addon.py");
        var source = File.ReadAllText(blenderPath);

        Assert.Contains("capture_scene_pose_hierarchy", source, StringComparison.Ordinal);
        Assert.Contains("apply_baked_animation", source, StringComparison.Ordinal);
        Assert.Contains("def _capture_scene_pose_hierarchy(", source, StringComparison.Ordinal);
        Assert.Contains("def _apply_baked_animation(", source, StringComparison.Ordinal);
        Assert.Contains("def _ensure_slotted_action(", source, StringComparison.Ordinal);
        Assert.Contains("bpy.ops.ed.undo_push(", source, StringComparison.Ordinal);
        Assert.Contains("key_blocks", source, StringComparison.Ordinal);
        Assert.DoesNotContain("use_auto_smooth", source, StringComparison.Ordinal);
    }
}
```

### `PROMT.md` (134 строк)

```markdown
# PROMT.md — План этапа: Математический движок анимации, морфинга и физики (`AnimationSolverService`)

> **Статус этапа:** Старт (предыдущий этап полностью завершён: `200/200` тестов `STATUS: PASS`, история архивирована).
> **Стартовая инструкция для следующего агента:**
> *«Прочитай контекст (`PROMT.md`, `AGENTS.md`, `handoff/STATE.json`, `handoff/ROADMAP.md` и `handoff/tasks/T-020/brief.md`), выполни **только Шаг 1 (`T-020`)**, проверь сборку и тесты (`pwsh tools/verify.ps1` на Windows или синтаксис/JSON в облаке) и остановись для передачи на тест пользователю и коммита на GitHub.»*

---

## 1. Общая цель нового этапа

Реализовать в **Universal 3D Hub** единый высокопроизводительный математический движок анимации, морфинга и процедурной физики на стороне C# (**`AnimationSolverService`**) на базе `System.Numerics` (`Vector3`, `Quaternion`, `Matrix4x4`), охватывающий **все 5 живых станций**:
- **DAZ Studio 4.x** (`Scripts/daz_live_exec.dsa`, строго ES5)
- **Blender 4.2–5.2** (`Scripts/blender_live_addon.py`, порт `:17346`, Slotted Actions)
- **Autodesk 3ds Max 2024+** (`Scripts/max_live_listener.py`, порт `:17347`)
- **Unreal Engine 5** (`Scripts/ue5_live_bridge.py`, порт `:17348`)
- **Unity Editor** (`Scripts/UnityLiveBridge.cs`, порт `:17349`)

Локальная LLM (4B–9B параметров на 8 ГБ VRAM) формирует только компактную декларативную JSON-команду **`solve_bio_transition`**. Вся тригонометрия, калибровка длин морфированных костей, Multi-Limb IK (`0 / 2 / 4 / 6–8` конечностей), волны хвостов/наг, махи крыльев, авто-JCM морфы тела и одежды, пружинная физика (`breathing`, `pectorals`, `hair`, `clothing`, маятник украшений `jewelry_pendulums`) и жёсткие сокеты пропсов в руках считаются за миллисекунды в C# в каноническом пространстве, а затем конвертируются в оси, масштаб и имена костей/морфов активной станции.

---

## 2. Эталонный JSON-контракт `solve_bio_transition`

```json
{
  "action": "solve_bio_transition",
  "archetype": "humanoid",
  "fps": 30,
  "start_frame": 0,
  "end_frame": 60,
  "easing": "ease_in_out_back",
  "calibrate_morphed_bone_lengths": true,
  "spine_follow_through": {
    "enabled": true,
    "delay_frames_per_joint": 2.5
  },
  "ik_limbs": {
    "floor_level": 0.0,
    "locked_effectors": ["left_leg", "right_leg"]
  },
  "procedural_anatomy": {
    "tail_wave": {
      "enabled": false,
      "frequency_hz": 1.2,
      "amplitude_deg": 15.0,
      "keep_above_floor": true
    },
    "wing_flap": {
      "enabled": false,
      "frequency_hz": 1.5,
      "amplitude_deg": 35.0,
      "feather_phase_delay": 0.12
    }
  },
  "auto_jcm_morphs": {
    "enabled": true,
    "include_clothing_meshes": true,
    "strength_multiplier": 1.0
  },
  "procedural_physics": {
    "breathing": { "enabled": true, "rate_hz": 0.25, "amplitude": 0.8 },
    "pectorals": { "enabled": true, "stiffness": 140.0, "damping": 9.0 },
    "hair": { "enabled": true, "stiffness": 95.0, "damping": 6.5, "chain_delay": 0.08 },
    "clothing": { "enabled": true, "stiffness": 110.0, "damping": 7.5, "chain_delay": 0.1, "min_inward_angle_deg": -5.0 },
    "jewelry_pendulums": { "enabled": true, "gravity": 9.81, "damping": 0.92 }
  },
  "rigid_sockets": [
    { "prop_node": "Weapon_Right", "attach_bone": "rHand", "maintain_initial_offset": true }
  ]
}
```

---

## 3. Архитектурные требования и ограничения

1. **Полный рабочий код без заглушек (`// TODO`):** каждый шаг должен оставлять решение 100% компилируемым и с проходящими тестами.
2. **Стек и стиль:** `.NET 9.0` WPF, `CommunityToolkit.Mvvm`, математика солвера строго на `System.Numerics` (`Vector3`, `Quaternion`, `Matrix4x4`), без `double.NaN` в сериализуемых моделях.
3. **Обратная совместимость `bone_mapping.json`:** существующий маппинг 9 профилей `Genesis 1–9 ↔ InzoiBase / Ue5Mannequin / UnityHumanoid`, обратимость `ToModKit ↔ ToDaz` и все существующие `200` тестов `Universal3DHub.Tests` не должны ломаться.
4. **Специфика 5 мостов (при реализации в Шагах 4–5):**
   - **DAZ (`daz_live_exec.dsa`):** строго **ES5** (`var`, `function`, без `let`/`const`/`=>`/шаблонных строк), кэширование `DzNode`/`DzProperty` до цикла по кадрам, обязательный `beginUndo()` / `acceptUndo()`.
   - **Blender 4.2–5.2 (`blender_live_addon.py`):** выполнение в главном потоке через `bpy.app.timers`, `bpy.ops.ed.undo_push()`, поддержка **Slotted Actions** Blender 4.4–5.x, без `mesh.use_auto_smooth`.
   - **3ds Max (`max_live_listener.py`):** внутри `with pymxs.undo(True, "AI Bio Animation"):` и `with pymxs.animate(True):`, работа с костями, пропсами и каналами `Morpher`.
   - **UE5 (`ue5_live_bridge.py`):** в Slate post-tick внутри `unreal.ScopedEditorTransaction`, запись ключей и `MorphTarget` кривых.
   - **Unity (`UnityLiveBridge.cs`):** в `EditorApplication.update` с `Undo`, `AnimationClip.SetCurve`, левосторонней `Y-Up` и масштабом `0.01f`, плюс `SkinnedMeshRenderer` BlendShapes.
5. **Один шаг за сеанс:** выполняй строго 1 шаг из чек-листа, не перескакивая вперёд и не трогая чужие шаги.

---

## 4. Чек-лист шагов (`T-020` .. `T-026`)

- **[x] Шаг 1 (`T-020`) — Контракт `bone_mapping.json` (`v3.1.0`) и C#-модели кинематики/JCM/физики**
  - *Файлы:* `bone_mapping.json`, `Universal3DHub/Universal3DHub/Models/BoneMappingModels.cs`, `Universal3DHub/Universal3DHub/Services/BoneMappingService.cs`, `Universal3DHub/Universal3DHub.Tests/BoneMappingServiceTests.cs`.
  - *Содержание:* Поднять `schemaVersion` до `"3.1.0"`; добавить контрактные секции `kinematicChains` (`spineChain`, `ikLimbs`, `wingChains`, `tailChains`), `secondaryPhysicsNodes` (`pectorals`, `breathingBones`, `hairBones`, `clothBones`, `jewelryPendulums`) и `poseDrivenJcmRules` в корень, профили `Genesis 1–9`, `targetProfiles` (`InzoiBase`, `Ue5Mannequin`, `UnityHumanoid`) и универсальные авто-паттерны; реализовать двустороннее разрешение имён костей/морфов и осей/масштаба (`Y-Up ↔ Z-Up`, `1 cm ↔ 0.01 m`) между каноническим пространством и любой из 5 станций.
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — `STATUS: PASS` (`0` ошибок/предупреждений, `220/220` тестов зелёные).

- **[x] Шаг 2 (`T-021`) — Модели солвера и ядро `AnimationSolverService` (калибровка длин, интерполяция, Multi-Limb IK)**
  - *Файлы:* `Universal3DHub/Universal3DHub/Models/AnimationSolverModels.cs`, `Universal3DHub/Universal3DHub/Services/AnimationSolverService.cs`, `Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs`.
  - *Содержание:* Создать декларативные контракты (`BioTransitionRequest`, `ScenePoseHierarchy`, `BakedAnimationTrack`); реализовать потокобезопасное ядро на `System.Numerics`: динамическую калибровку длин костей по мировым координатам после морфинга, `Quaternion.Slerp` / `Squad` + кривые (`linear`, `ease_in_out_cubic`, `ease_in_out_back`), волновую задержку `spineChain` (2–4 кадра на 30 FPS) и аналитический `SolveMultiLimbIK` для `0 / 2 / 4 / 6–8` конечностей с `Pole Vector` и `floor_level`.
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — `STATUS: PASS` (`0` ошибок/предупреждений, `225/225` тестов зелёные).

- **[x] Шаг 3 (`T-022`) — Процедурная анатомия (хвост/нага, крылья), авто-JCM, пружинная физика, сокеты и конвертер станций**
  - *Файлы:* `Universal3DHub/Universal3DHub/Services/AnimationSolverService.cs`, `Universal3DHub/Universal3DHub/Models/AnimationSolverModels.cs`, `Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs`.
  - *Содержание:* Дополнить солвер: `SolveProceduralAnatomy` (бегущая синусоида хвоста/наги/щупалец с защитой от проваливания под `floor_level`; маховая биомеханика крыльев с задержкой перьев), `SolvePoseDrivenMorphs` (`SmoothStep` по `poseDrivenJcmRules` для тела и одежды), `ApplyProceduralPhysics` (`breathing`, полунеявный Эйлер Spring-Damper + `chain_delay` + `min_inward_angle_deg`, маятниковая физика украшений), `SolveRigidSockets` ($M_{local} = M_{parent}^{-1} \cdot M_{prop}$) и `ConvertTrackForStation` под все 5 станций (Эйлер/Кватернионы, оси, масштаб `0.01` для Unity).
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — `STATUS: PASS` (`0` ошибок, `231/231` тестов зелёные; три предупреждения `xUnit2012` устранены заменой на `Assert.Contains`).

- **[-> В РАБОТЕ] Шаг 4 (`T-023`) — Унификация в `LiveBridgeService.cs` + приёмники DAZ (`daz_live_exec.dsa`) и Blender (`blender_live_addon.py`)**
  - *Файлы:* `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`, `Scripts/daz_live_exec.dsa`, `Scripts/blender_live_addon.py`, `Universal3DHub/Universal3DHub.Tests/`.
  - *Содержание:* Добавить в `LiveBridgeService.cs` единые методы `CaptureScenePoseHierarchyAsync` и `ApplyBakedAnimationAsync`; реализовать оба обработчика в `daz_live_exec.dsa` (строго ES5, захват фигуры/одежды/пропсов, словарь кэша `DzNode`/`DzProperty` до цикла, `beginUndo()/acceptUndo()`) и `blender_live_addon.py` (`bpy.app.timers`, `undo_push`, Slotted Actions Blender 4.4–5.x, `shape_keys.key_blocks` тела и одежды).
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — сборка, тесты и `py_compile Scripts/blender_live_addon.py` зелёные; проверка отсутствия ES6-конструкций в `daz_live_exec.dsa`.

- **[ ] Шаг 5 (`T-024`) — Приёмники для 3ds Max (`max_live_listener.py`), UE5 (`ue5_live_bridge.py`) и Unity (`UnityLiveBridge.cs`)**
  - *Файлы:* `Scripts/max_live_listener.py`, `Scripts/ue5_live_bridge.py`, `Scripts/UnityLiveBridge.cs`, `Universal3DHub/Universal3DHub.Tests/`.
  - *Содержание:* Реализовать команды захвата иерархии (`capture_scene_pose_hierarchy`) и пакетного запекания ключей костей/пропсов/морфов (`apply_baked_animation`) в `max_live_listener.py` (`with pymxs.undo` / `with pymxs.animate`, `Morpher`), `ue5_live_bridge.py` (Slate post-tick + `ScopedEditorTransaction`, `LevelSequence`/`AnimSequence`/`MorphTarget`) и `UnityLiveBridge.cs` (`EditorApplication.update`, `Undo`, `AnimationClip.SetCurve`, `Y-Up`/`0.01f`, `SkinnedMeshRenderer` BlendShapes).
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — сборка C# (включая проверку синтаксиса скриптов), `py_compile max_live_listener.py` и `ue5_live_bridge.py`, все тесты зелёные.

- **[ ] Шаг 6 (`T-025`) — Интеграция `solve_bio_transition` в `AiCopilotViewModel.cs`, `ContextLoaderService.cs` и 6 скиллов `Docs/skills/`**
  - *Файлы:* `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs`, `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs`, `Docs/skills/creative_animation_timeline.md`, `Docs/skills/daz_animation_and_mocap.md`, `Docs/skills/daz_cross_gen_clothing.md`, `Docs/skills/creative_proportions_fantasy.md`, `Docs/skills/ue5_rigging_and_materials.md`, `Docs/skills/unity_humanoid_and_urp.md`.
  - *Содержание:* Перехватывать JSON-интент `solve_bio_transition` в `AiCopilotViewModel.cs` на любой из 5 активных станций (выгрузка VRAM при необходимости → `CaptureScenePoseHierarchyAsync` → `AnimationSolverService` → `ApplyBakedAnimationAsync` → сводка в чат по кадрам/костям/сокетам/морфам и времени расчёта); добавить описание `solve_bio_transition` в `ContextLoaderService.cs` (без изменения числа файлов `Docs/`, сохраняя `20` документов / `16` скиллов) и эталонный JSON-контракт во все 6 указанных скиллов.
  - *Проверка на Windows:* `pwsh tools/verify.ps1` — прохождение `ContextLoaderAndCopilotTests` (`20` документов / `16` скиллов) и интеграционного теста перехвата `solve_bio_transition`.

- **[ ] Шаг 7 (`T-026`) — Полный регрессионный набор xUnit-тестов в `Universal3DHub.Tests` и финальная приёмка этапа**
  - *Файлы:* `Universal3DHub/Universal3DHub.Tests/AnimationSolverServiceTests.cs`, `Universal3DHub/Universal3DHub.Tests/LiveBridgeAnimationContractTests.cs` (при необходимости), `handoff/ROADMAP.md`, `handoff/KNOWN-ISSUES.md`, `handoff/STATE.json`.
  - *Содержание:* Довести покрытие тестами до полного по всем требованиям: калибровка длин костей после морфинга и Multi-Limb IK (0, 2, 4, 8 конечностей), волна хвоста/наги и мах крыльев, жёсткий сокет пропса в руке при вращении кисти, триггер JCM-морфов, пружинная физика одежды и маятник украшений, конвертация координат между всеми 5 движками, проверка контрактов всех 5 мостов.
  - *Проверка на Windows:* Полный прогон `pwsh tools/verify.ps1` с `STATUS: PASS`, `0` ошибок и предупреждений.

---

## 5. Правило завершения каждого шага

После выполнения очередного шага агент обязан:
1. Запустить проверку (`pwsh tools/verify.ps1` на Windows или `py_compile`/JSON/пакет в облаке) и зафиксировать итог в `logs/build.txt` и `handoff/KNOWN-ISSUES.md`.
2. Отметить выполненный шаг `[x]` в `PROMT.md` и `handoff/ROADMAP.md`, а следующий перевести в `[-> В РАБОТЕ]`.
3. Обновить `handoff/STATE.json` (`task`, `turn` строго `"agent"` или `"gemini"`, `comment`), подготовить папку `handoff/tasks/<NEXT_ID>/` (`brief.md`, `files.txt`, `python tools/make_bundle.py <NEXT_ID>`) и остановиться для проверки пользователем.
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