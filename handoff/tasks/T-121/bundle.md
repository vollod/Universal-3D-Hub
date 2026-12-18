# Пакет задачи T-121

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-121",
  "turn": "agent",
  "base": "9c086c4",
  "round": 21,
  "bounces": 0,
  "updated": "2026-12-18T06:00:00-08:00",
  "instructions_for_next_agent": [
    "1. Обязательно начинайте сессию с чтения AGENTS.md и handoff/STATE.json.",
    "2. Выполняйте строго 1–2 атомарных шага за раз (максимум 1–2 файла кода за шаг).",
    "3. Соблюдайте ограничения движков: строго ES5 для Scripts/*.dsa (запрещены let, const, =>, шаблонные строки `...`), явный undo во всех 3D-редакторах и корректные координатные оси станций.",
    "4. После завершения шага обновите handoff/STATE.json (переведите status выполненного шага в 'done', установите следующий task, сохраняйте turn = 'agent' или 'gemini'), прогоните 'dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64' и 'dotnet test Universal3DHub/Universal3DHub.sln -c Release' (и pwsh tools/verify.ps1) и сообщите пользователю о готовности к коммиту/проверке на Windows."
  ],
  "steps": [
    {
      "id": "T-101",
      "title": "DAZ Studio: export_fbx и расширенный inspect_scene",
      "status": "done",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5 (без let, const, =>, `...`). Добавить action='export_fbx' через App.getExportMgr() (DzFbxExporter, FBX Binary, без камер/света, с морфами, учёт осей DAZ +Y up, в beginUndo/acceptUndo/cancelUndo) и расширить inspectCurrentScene (inspect_scene) списком ненулевых морфов (nonZeroMorphs) и проверкой свежести daz_heartbeat.txt (heartbeat).",
      "acceptance": "ES5-проверка (нет let/const/=>/`), dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64, dotnet test Universal3DHub/Universal3DHub.sln -c Release, pwsh tools/verify.ps1"
    },
    {
      "id": "T-102",
      "title": "3ds Max: capture_qa_views (4 ракурса PNG)",
      "status": "done",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить action='capture_qa_views' (захват 4 ракурсов вьюпорта front/side_r/back/top_3q в PNG в outputDir с возвратом путей для VLM, учёт +Z up в 3ds Max, pymxs.undo / восстановление камеры и ракурса в try/finally).",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-103",
      "title": "Unreal Engine 5: export_fbx и capture_qa_views",
      "status": "done",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='export_fbx' (unreal.AssetExportTask + unreal.ExporterFBX без диалогов, в ScopedEditorTransaction, координаты +Z up / см) и action='capture_qa_views' (захват 3–4 ракурсов уровня в PNG через Slate post-tick callback с восстановлением положения камеры).",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-104",
      "title": "Unity Editor: capture_qa_views, export_fbx и validate_unity_asset",
      "status": "done",
      "files": [
        "Scripts/UnityLiveBridge.cs"
      ],
      "requirements": "Без добавления команды exec! Реализовать action='capture_qa_views' (скрытая Camera -> RenderTexture -> PNG в +Y up с DestroyImmediate в finally), action='export_fbx' (через reflection UnityEditor.Formats.Fbx.Exporter с понятным статусом при отсутствии пакета, Undo для сцены) и action='validate_unity_asset' (проверка SkinnedMeshRenderer, Humanoid Avatar, Missing Scripts, розовых/InternalErrorShader материалов).",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release, проверка отсутствия exec в Scripts/UnityLiveBridge.cs"
    },
    {
      "id": "T-105",
      "title": "C# Матрица StationCapabilities и fallback через Blender headless",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub/Models/StationCapabilities.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Создать StationCapabilities для 6 станций (SupportsExec, SupportsDirectExportFbx, SupportsCaptureQaViews, UpAxis, ForwardAxis, UnitScaleCm) и добавить в LiveBridgeService прозрачный fallback через Blender headless (--background), если станция не поддерживает операцию напрямую.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-106",
      "title": "C# Конвейер prepare_modkit_package и modkit_qa_report.json",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs"
      ],
      "requirements": "Добавить PrepareModKitPackageAsync (prepare_modkit_package) по Docs/modkit_rules.md: проверка/подготовка костей InzoiBase, <=4 веса + Normalize All, root в (0,0,0), UV1, UCX_, проверка/конвертация текстур _D/_N DirectX/_ORM с сохранением modkit_qa_report.json.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-107",
      "title": "C# Интеграция инструментов в AiCopilotViewModel и ContextLoaderService",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs",
        "Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs"
      ],
      "requirements": "Зарегистрировать agent_tool: export_station_fbx, validate_unity_asset, prepare_modkit_package, расширенный capture_qa_views; подмешивать StationCapabilities только активной станции в системный промпт Копилота.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-108",
      "title": "Документация AGENTS.md и актуализация скиллов Docs/skills/*",
      "status": "done",
      "files": [
        "AGENTS.md",
        "Docs/skills/ue5_rigging_and_materials.md",
        "Docs/skills/unity_humanoid_and_urp.md",
        "Docs/skills/modkit_qa_and_textures.md"
      ],
      "requirements": "Актуализировать таблицы инструментов/возможностей в AGENTS.md и скиллах UE5/Unity/ModKit (без изменения общего числа документов 20 и скиллов 16).",
      "acceptance": "dotnet test -c Release (включая ContextLoader_LoadsAll20KnowledgeDocumentsIncluding16Skills)"
    },
    {
      "id": "T-109",
      "title": "Юнит-тесты StationCapabilities, ModKit QA и ES5-линтер для DAZ",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub.Tests/StationCapabilitiesAndModKitTests.cs",
        "Universal3DHub/Universal3DHub.Tests/DazScriptEs5LinterTests.cs"
      ],
      "requirements": "Добавить тесты на StationCapabilities и fallback, тесты на prepare_modkit_package (коллизии, DirectX-нормали, отчёт) и автоматический тест-линтер синтаксиса ES5 для Scripts/daz_live_exec.dsa (запрет let, const, =>, шаблонных строк `...`).",
      "acceptance": "pwsh tools/verify.ps1 STATUS: PASS (0 warnings, 0 errors, все тесты зелёные)"
    },
    {
      "id": "T-110",
      "title": "DAZ Studio: preflight перед экспортом и detect_generation",
      "status": "done",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5. Добавить action='preflight_export' (скрытие ресниц/бровей/геошеллов, SubD=0, заморозка dForce в beginUndo/acceptUndo) и action='detect_generation' (определение Genesis 1–9 и коллизий имён узлов).",
      "acceptance": "ES5-проверка, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-111",
      "title": "DAZ Studio: extract_materials_spec (Iray в JSON)",
      "status": "done",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5. Добавить action='extract_materials_spec' для экспорта поверхностей Iray (Base Color, Roughness, Metallic, Normal, Cutout Opacity и пути карт) в формат materials_spec.json.",
      "acceptance": "ES5-проверка, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-112",
      "title": "Blender: единый пресетный export_fbx под все 6 станций",
      "status": "done",
      "files": [
        "Scripts/blender_live_addon.py"
      ],
      "requirements": "Добавить action='export_fbx' с параметром targetEngine/preset (modkit, ue5, unity, daz, max), корректными осями, масштабом, armature_nodetype='NULL' для ModKit и undo_push.",
      "acceptance": "python -m py_compile Scripts/blender_live_addon.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-113",
      "title": "Blender: генераторы коллизий UCX и LOD-уровней",
      "status": "done",
      "files": [
        "Scripts/blender_ops_modeling.py",
        "Scripts/blender_live_addon.py"
      ],
      "requirements": "Добавить actions 'generate_collision_ucx' (упрощённые выпуклые UCX_<Mesh> для UE5/ModKit) и 'generate_lods' (LOD0/LOD1/LOD2 с защитой Shape Keys и undo_push, без use_auto_smooth).",
      "acceptance": "python -m py_compile Scripts/blender_ops_modeling.py Scripts/blender_live_addon.py, dotnet test -c Release"
    },
    {
      "id": "T-114",
      "title": "3ds Max: apply_materials_spec и extract_materials_spec",
      "status": "done",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить actions 'apply_materials_spec' и 'extract_materials_spec' для PhysicalMaterial (текстуры _D/_N/_ORM, параметры PBR) с pymxs.undo.",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet test -c Release"
    },
    {
      "id": "T-115",
      "title": "3ds Max: validate_scene_qa и модификаторы оптимизации/пивота",
      "status": "done",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить action='validate_scene_qa' (лимит весов Skin <= 4, UV1, XForm, нормали) и детерминированные actions 'optimize_mesh_prooptimizer' / 'align_pivot_origin' с pymxs.undo.",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet test -c Release"
    },
    {
      "id": "T-116",
      "title": "UE5: import_animation_fbx и авто-флаги текстур/масок",
      "status": "done",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='import_animation_fbx' на указанный Skeleton и в import_textures_ue5 / apply_materials_spec проставлять sRGB=False, TC_Masks (_ORM), TC_Normalmap (_N), BLEND_Masked в ScopedEditorTransaction.",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet test -c Release"
    },
    {
      "id": "T-117",
      "title": "UE5: validate_ue5_asset и extract_materials_spec",
      "status": "done",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='validate_ue5_asset' (PhysicsAsset, Lightmap UV1, пустые слоты материалов, перебор слотов) и action='extract_materials_spec' для MaterialInstance.",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet test -c Release"
    },
    {
      "id": "T-118",
      "title": "Unity: Humanoid bone remapping, import_animation_clip, Prefab и волосы/кожа",
      "status": "done",
      "files": [
        "Scripts/UnityLiveBridge.cs"
      ],
      "requirements": "Без exec! Расширить import_fbx_humanoid маппингом костей из bone_mapping.json в HumanDescription, добавить 'import_animation_clip', 'create_prefab_from_selection' (коллайдер/LODGroup) и профили Alpha Clip/Double-Sided.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release, проверка отсутствия exec"
    },
    {
      "id": "T-119",
      "title": "C# Сквозной конвертер материалов и PBR-карт между 6 станциями",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub/Services/TexturePipelineService.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Добавить конвертацию OpenGL<->DirectX Y-flip, SpecGloss<->MetalRough и упаковку/распаковку _ORM <-> Unity _MaskMap для кросс-станционного переноса materials_spec.json.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-120",
      "title": "C# Метаданные AssetProvenance и чекпоинты сцен save/restore",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub/Models/PipelineManifest.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Добавить AssetProvenance (оси, масштаб, формат нормалей, запечённые морфы) и методы SaveSceneCheckpointAsync / RestoreSceneCheckpointAsync перед длинными рецептами.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-121",
      "title": "C# Диспетчер VRAM-бюджета и progress/heartbeat долгих команд",
      "status": "awaiting_windows_verify",
      "files": [
        "Universal3DHub/Universal3DHub/Services/LocalAiService.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Обеспечить гарантированную выгрузку LLM/VLM перед тяжёлым шагом UE5/DAZ Iray при включенном профиле 8-12 ГБ VRAM и отслеживание progress/heartbeat без ложных таймаутов.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-122",
      "title": "inZOI ModKit: сверка A-позы/роста Zoi, дескрипторы и обратный разбор",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs",
        "Scripts/blender_worker.py"
      ],
      "requirements": "Добавить проверку роста Zoi (165-175 см), углов A-позы и смещения каблука, генерацию метаданных мода и обратный перенос из ModKit FBX + текстур в Blender/DAZ.",
      "acceptance": "python -m py_compile Scripts/blender_worker.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-123",
      "title": "Интеграция Фазы 2 в Копилот и регрессионные тесты",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs",
        "Universal3DHub/Universal3DHub.Tests/CrossStationExtendedTests.cs"
      ],
      "requirements": "Зарегистрировать новые agent_tool Фазы 2 в Копилоте и добавить полный набор юнит-тестов для материалов, чекпоинтов, VRAM-диспетчера, UCX/LOD и ModKit.",
      "acceptance": "pwsh tools/verify.ps1 STATUS: PASS (0 warnings, 0 errors, все тесты зелёные)"
    }
  ],
  "comment": "T-120 verified PASS (264/264). T-121 implemented in LocalAiService.cs and LiveBridgeService.cs (VRAM budget dispatcher + multi-backend verified unload + TCP/DAZ/Blender headless heartbeat & progress tracking); awaiting Windows verification before T-122."
}
```


## Задача

# T-121 — C# Диспетчер VRAM-бюджета и progress/heartbeat долгих команд

- **Цель:** Обеспечить гарантированную выгрузку LLM/VLM перед тяжёлыми шагами Unreal Engine 5 / DAZ Studio Iray при включённом профиле 8–12 ГБ VRAM и отслеживание `progress`/`heartbeat` долгих команд без ложных таймаутов во всех мостах (**TCP**, **DAZ FileQueue**, **Blender headless**).

## Что реализовано

1. **`Universal3DHub/Universal3DHub/Services/LocalAiService.cs`:**
   - Добавлены типы диспетчера VRAM-бюджета: `VramWorkloadKind`, `VramUnloadResult`, `VramBudgetSnapshot` и событие `VramUnloadCompleted`.
   - Реализована классификация тяжёлых операций `ClassifyHeavyWorkload`, `IsHeavyUe5OrDazIrayStep`, `RequiresPreStepVramUnload` и `IsConstrainedVramProfile` (профиль 8–12 ГБ VRAM на базе `UnloadModelBeforeHeavy3DStep` / `UnloadAiBeforeSdGeneration`).
   - В `EvaluateAndGenerateScriptAsync`, `SendCopilotChatAsync` и `StreamCopilotChatAsync` добавлен учёт активности модели (`MarkModelInferenceActivity`), сбрасывающий флаг выгруженной VRAM сразу после инференса LLM/VLM.
   - Добавлены `PrepareVramForHeavyStepAsync` и `UnloadVramWithReportAsync` (с потокобезопасным `SemaphoreSlim` и дедупликацией только при подтверждённом пустом состоянии без нового инференса):
     - повторная попытка и разбор ответа для `CustomUnloadEndpointUrl` (AgentOrchestrator `/v1/unload`);
     - опрос активных моделей Ollama `GET /api/ps` → `keep_alive = 0` → повторная проверка `/api/ps` для подтверждения освобождения VRAM;
     - проверка загруженных моделей LM Studio `/api/v0/models` и выгрузка через `lms unload --all` с повтором при транзиентном сбое.

2. **`Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`:**
   - Добавлены рекорды `StationCommandProgress` и `CommandHeartbeatPolicy`, событие `CommandProgressChanged`, `AttachVramBudgetDispatcher(LocalAiService)` и перегрузка `ExecuteStationCommandWithProgressAsync` с `IProgress<StationCommandProgress>` и переопределением политики heartbeat.
   - Перед тяжёлыми шагами UE5 и DAZ Iray / экспорта (`EnsurePreStepVramBudgetAsync`) автоматически выполняется гарантированная выгрузка VRAM через диспетчер `LocalAiService` при включённом профиле 8–12 ГБ VRAM.
   - В `SendTcpCommandAsync` добавлен потоковый разбор промежуточных JSON-фреймов (`TryParseStreamProgressFrame`: `type: "progress"|"heartbeat"|"status"`, `heartbeat: true`, `status: "running"`) с продлением окна бездействия без ложных таймаутов и верхним предохранительным лимитом `MaxWallClock`.
   - В `SendDazBridgePayloadAsync` добавлен мониторинг `daz_progress.json` и `daz_heartbeat.txt` (как `LastWriteTimeUtc`, так и содержимого) для продления ожидания при живом рендере Iray/экспорте, а также `DazBridgeDirectoryOverride` для изолированного тестирования.
   - В `ExecuteBlenderHeadlessAsync` добавлен сброс таймера бездействия и ретрансляция прогресса по строкам вывода Blender (`[PROGRESS]`, `Fra:`, `Sample `, `[HUB]`, JSON progress).



## Исходники


### `Universal3DHub/Universal3DHub/Services/LocalAiService.cs` (1149 строк)

```csharp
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
```

### `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs` (4374 строк)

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

public sealed record SceneCheckpointResult(
    bool Ok,
    SceneCheckpointRecord? Checkpoint,
    string Output,
    string Error,
    string? DataJson = null);

public sealed record AssetProvenanceValidationResult(
    bool IsCompatible,
    IReadOnlyList<string> Warnings,
    string Summary);

public sealed record StationCommandProgress(
    NodeType Station,
    string Operation,
    string Phase,
    double? ProgressPercent,
    string Message,
    bool IsHeartbeat,
    DateTimeOffset TimestampUtc);

public sealed record CommandHeartbeatPolicy(
    int InactivityTimeoutSeconds,
    int MaxWallClockSeconds,
    int PollIntervalMs = 200,
    int? InactivityTimeoutMs = null,
    int? MaxWallClockMs = null)
{
    public TimeSpan EffectiveInactivityTimeout =>
        TimeSpan.FromMilliseconds(Math.Max(50, InactivityTimeoutMs ?? Math.Max(1, InactivityTimeoutSeconds) * 1000L));

    public TimeSpan EffectiveMaxWallClock =>
        TimeSpan.FromMilliseconds(Math.Max(
            Math.Max(50, MaxWallClockMs ?? Math.Max(1, MaxWallClockSeconds) * 1000L),
            (long)EffectiveInactivityTimeout.TotalMilliseconds));
}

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
    private readonly TexturePipelineService _texturePipeline = new();
    private readonly AsyncLocal<IProgress<StationCommandProgress>?> _scopedProgress = new();
    private readonly AsyncLocal<CommandHeartbeatPolicy?> _scopedHeartbeatPolicy = new();
    private LocalAiService? _vramDispatcher;
    private LocalAiService? _ownedVramDispatcher;

    public string? DazBridgeDirectoryOverride { get; set; }
    public bool AutoEnsureVramBeforeHeavySteps { get; set; } = true;

    public event Action<StationCommandProgress>? CommandProgressChanged;

    public LiveBridgeService(IProcessRunner processRunner)
        : this(processRunner, new DazLibraryIndexService(), null, null)
    {
    }

    public LiveBridgeService(IProcessRunner processRunner, LocalAiService vramDispatcher)
        : this(processRunner, new DazLibraryIndexService(), null, vramDispatcher)
    {
    }

    public LiveBridgeService(
        IProcessRunner processRunner,
        DazLibraryIndexService dazLibraryIndex,
        string? customDazIndexPath = null)
        : this(processRunner, dazLibraryIndex, customDazIndexPath, null)
    {
    }

    public LiveBridgeService(
        IProcessRunner processRunner,
        DazLibraryIndexService dazLibraryIndex,
        string? customDazIndexPath,
        LocalAiService? vramDispatcher)
    {
        _processRunner = processRunner;
        _dazLibraryIndex = dazLibraryIndex;
        _customDazIndexPath = customDazIndexPath;
        _vramDispatcher = vramDispatcher;
    }

    public void AttachVramBudgetDispatcher(LocalAiService vramDispatcher)
    {
        ArgumentNullException.ThrowIfNull(vramDispatcher);
        _vramDispatcher = vramDispatcher;
    }

    public static CommandHeartbeatPolicy ResolveHeartbeatPolicy(
        NodeType station,
        string? operationName,
        int baseTimeoutSeconds)
    {
        var inactivitySec = Math.Max(15, baseTimeoutSeconds);
        var token = (operationName ?? string.Empty).Trim().ToLowerInvariant();
        var isHeavy = LocalAiService.ClassifyHeavyWorkload(station, token) != VramWorkloadKind.Standard
            || token.Contains("checkpoint", StringComparison.Ordinal)
            || token.Contains("apply_baked", StringComparison.Ordinal);

        var maxWallClockSec = isHeavy
            ? Math.Max(inactivitySec * 6, 900)
            : Math.Max(inactivitySec * 3, 180);

        return new CommandHeartbeatPolicy(inactivitySec, maxWallClockSec, PollIntervalMs: 200);
    }

    public async Task<LiveExecutionResult> ExecuteStationCommandWithProgressAsync(
        NodeType station,
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        IProgress<StationCommandProgress>? progress = null,
        CommandHeartbeatPolicy? heartbeatPolicyOverride = null,
        CancellationToken ct = default,
        int timeoutMs = 120000,
        BlenderHeadlessContext? headlessContext = null,
        bool fallbackToBlenderIfUnavailable = true)
    {
        var prevProgress = _scopedProgress.Value;
        var prevPolicy = _scopedHeartbeatPolicy.Value;
        _scopedProgress.Value = progress;
        _scopedHeartbeatPolicy.Value = heartbeatPolicyOverride;
        try
        {
            return await ExecuteStationStructuredActionAsync(
                station,
                actionPayload,
                settings,
                ct,
                timeoutMs,
                headlessContext,
                fallbackToBlenderIfUnavailable).ConfigureAwait(false);
        }
        finally
        {
            _scopedProgress.Value = prevProgress;
            _scopedHeartbeatPolicy.Value = prevPolicy;
        }
    }

    private void NotifyCommandProgress(StationCommandProgress progress)
    {
        try
        {
            _scopedProgress.Value?.Report(progress);
            CommandProgressChanged?.Invoke(progress);
        }
        catch
        {
            // Не позволяем сбою UI-подписчика прервать 3D-операцию
        }
    }

    private async Task EnsurePreStepVramBudgetAsync(
        NodeType station,
        string? actionOrCode,
        AppSettings settings,
        CancellationToken ct)
    {
        if (!LocalAiService.RequiresPreStepVramUnload(settings, station, actionOrCode))
        {
            return;
        }

        var dispatcher = _vramDispatcher;
        if (dispatcher is null)
        {
            if (!AutoEnsureVramBeforeHeavySteps || !LocalAiService.IsHeavyUe5OrDazIrayStep(station, actionOrCode))
            {
                return;
            }

            dispatcher = _ownedVramDispatcher ??= new LocalAiService(_processRunner);
        }

        var opName = string.IsNullOrWhiteSpace(actionOrCode) ? "heavy_step" : actionOrCode.Trim();
        NotifyCommandProgress(new StationCommandProgress(
            station,
            opName,
            "vram_unload",
            0,
            $"Подготовка VRAM (профиль 8-12 ГБ) перед {station}...",
            IsHeartbeat: false,
            DateTimeOffset.UtcNow));

        var unloadResult = await dispatcher.PrepareVramForHeavyStepAsync(
            settings,
            station,
            actionOrCode,
            msg => NotifyCommandProgress(new StationCommandProgress(
                station,
                opName,
                "vram_unload",
                null,
                msg,
                IsHeartbeat: false,
                DateTimeOffset.UtcNow)),
            ct).ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(unloadResult.Message))
        {
            NotifyCommandProgress(new StationCommandProgress(
                station,
                opName,
                "vram_ready",
                5,
                unloadResult.Message,
                IsHeartbeat: false,
                DateTimeOffset.UtcNow));
        }
    }

    public static bool TryParseStreamProgressFrame(
        string rawLine,
        NodeType station,
        string operation,
        out StationCommandProgress? progress)
    {
        progress = null;
        if (string.IsNullOrWhiteSpace(rawLine))
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(rawLine);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            var root = doc.RootElement;
            var typeToken = root.TryGetProperty("type", out var tProp) && tProp.ValueKind == JsonValueKind.String
                ? tProp.GetString()?.Trim().ToLowerInvariant()
                : null;
            var statusToken = root.TryGetProperty("status", out var sProp) && sProp.ValueKind == JsonValueKind.String
                ? sProp.GetString()?.Trim().ToLowerInvariant()
                : null;
            var hasExplicitOk = root.TryGetProperty("ok", out _);
            var isFinalFlag = root.TryGetProperty("isFinal", out var fProp) && fProp.ValueKind == JsonValueKind.True;
            if (isFinalFlag)
            {
                return false;
            }

            var isHeartbeatProp = root.TryGetProperty("heartbeat", out var hbProp) && hbProp.ValueKind == JsonValueKind.True;
            var isProgressType = typeToken is "progress" or "heartbeat" or "status";
            var isRunningStatus = statusToken is "running" or "in_progress" or "progress" or "heartbeat" or "working";

            if (!isProgressType && !(isHeartbeatProp && !hasExplicitOk) && !(isRunningStatus && !hasExplicitOk))
            {
                return false;
            }

            double? percent = null;
            foreach (var pKey in new[] { "progress", "percent", "progressPercent" })
            {
                if (root.TryGetProperty(pKey, out var valProp) && valProp.TryGetDouble(out var dVal))
                {
                    percent = Math.Clamp(dVal, 0.0, 100.0);
                    break;
                }
            }

            var phase = root.TryGetProperty("phase", out var phProp) && phProp.ValueKind == JsonValueKind.String
                ? phProp.GetString() ?? (isHeartbeatProp ? "heartbeat" : "running")
                : (root.TryGetProperty("step", out var stProp) && stProp.ValueKind == JsonValueKind.String
                    ? stProp.GetString() ?? "running"
                    : (typeToken == "heartbeat" || isHeartbeatProp ? "heartbeat" : "running"));

            var message = string.Empty;
            foreach (var mKey in new[] { "message", "output", "detail", "statusText" })
            {
                if (root.TryGetProperty(mKey, out var mProp) && mProp.ValueKind == JsonValueKind.String)
                {
                    message = mProp.GetString() ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(message))
                    {
                        break;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                message = percent.HasValue
                    ? $"{station}/{operation}: {phase} ({percent.Value:F0}%)"
                    : $"{station}/{operation}: {phase}";
            }

            var isHb = isHeartbeatProp || typeToken == "heartbeat" || statusToken == "heartbeat";
            progress = new StationCommandProgress(
                station,
                operation,
                phase,
                percent,
                message,
                isHb,
                DateTimeOffset.UtcNow);
            return true;
        }
        catch
        {
            return false;
        }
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
        var caps = StationCapabilities.ForStation(targetTool);
        if (!caps.SupportsExec)
        {
            return new LiveExecutionResult(
                false,
                string.Empty,
                $"Прямое выполнение скриптов (exec) не поддерживается для {caps.DisplayName} ({targetTool}) — используйте структурированные action или Blender headless fallback.");
        }

        await EnsurePreStepVramBudgetAsync(targetTool, scriptCode, settings, ct).ConfigureAwait(false);

        return targetTool switch
        {
            NodeType.Blender => await ExecuteBlenderCommandAsync(new { cmd = "exec", code = scriptCode }, settings, blenderHeadlessContext, ct, timeoutMs: 120000).ConfigureAwait(false),
            NodeType.Max3ds => await SendTcpCommandAsync(NodeType.Max3ds, settings.MaxLivePort, new { cmd = "exec", code = scriptCode }, ct, operationName: "exec").ConfigureAwait(false),
            NodeType.Unreal => await SendTcpCommandAsync(NodeType.Unreal, settings.UnrealLivePort, new { cmd = "exec", code = scriptCode }, ct, timeoutMs: 120000, operationName: "exec").ConfigureAwait(false),
            NodeType.DAZ => await SendDazBridgePayloadAsync(
                new { action = "exec", code = scriptCode },
                settings,
                timeoutSeconds: 90,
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
        var opName = ExtractOperationToken(payload);
        if (_vramDispatcher is not null)
        {
            await EnsurePreStepVramBudgetAsync(NodeType.Blender, opName, settings, ct).ConfigureAwait(false);
        }

        var headlessReady = IsBlenderHeadlessAvailable(settings);
        if (settings.PreferBlenderHeadless && headlessReady)
        {
            return await ExecuteBlenderHeadlessAsync(payload, settings, headlessContext, ct, timeoutMs).ConfigureAwait(false);
        }

        var tcpResult = await SendTcpCommandAsync(NodeType.Blender, settings.BlenderLivePort, payload, ct, timeoutMs, opName).ConfigureAwait(false);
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

        var opName = ExtractOperationToken(payload);
        var policy = _scopedHeartbeatPolicy.Value ?? ResolveHeartbeatPolicy(NodeType.Blender, opName, Math.Max(15, timeoutMs / 1000));
        var inactivitySpan = _scopedHeartbeatPolicy.Value is not null
            ? policy.EffectiveInactivityTimeout
            : TimeSpan.FromMilliseconds(Math.Max(15000, timeoutMs));
        var maxWallSpan = _scopedHeartbeatPolicy.Value is not null
            ? policy.EffectiveMaxWallClock
            : TimeSpan.FromMilliseconds(Math.Max((long)inactivitySpan.TotalMilliseconds * 5, 900_000));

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

            using var inactivityCts = new CancellationTokenSource(inactivitySpan);
            using var maxWallCts = new CancellationTokenSource(maxWallSpan);
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, inactivityCts.Token, maxWallCts.Token);

            void HandleHeadlessLine(string line)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    return;
                }

                try
                {
                    inactivityCts.CancelAfter(inactivitySpan);
                }
                catch (ObjectDisposedException)
                {
                }

                if (TryParseStreamProgressFrame(line, NodeType.Blender, opName, out var jsonProgress) && jsonProgress is not null)
                {
                    NotifyCommandProgress(jsonProgress);
                }
                else if (line.Contains("[PROGRESS]", StringComparison.OrdinalIgnoreCase)
                         || line.Contains("Fra:", StringComparison.OrdinalIgnoreCase)
                         || line.Contains("Sample ", StringComparison.OrdinalIgnoreCase)
                         || line.Contains("[HUB]", StringComparison.OrdinalIgnoreCase))
                {
                    NotifyCommandProgress(new StationCommandProgress(
                        NodeType.Blender,
                        opName,
                        "headless_activity",
                        null,
                        line.Trim(),
                        IsHeartbeat: true,
                        DateTimeOffset.UtcNow));
                }
            }

            ProcessExecutionResult procResult;
            try
            {
                procResult = await _processRunner.RunAsync(
                    settings.BlenderExePath,
                    args,
                    workingDir,
                    environmentVariables: null,
                    onOutputLine: HandleHeadlessLine,
                    onErrorLine: null,
                    linkedCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                var reason = maxWallCts.IsCancellationRequested
                    ? $"Таймаут общего лимита Blender headless ({(int)maxWallSpan.TotalSeconds} с) для '{opName}'."
                    : $"Таймаут бездействия Blender headless ({(int)inactivitySpan.TotalSeconds} с без вывода прогресса) для '{opName}'.";
                return new LiveExecutionResult(false, string.Empty, reason);
            }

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

    public static StationCapabilities GetStationCapabilities(NodeType station)
        => StationCapabilities.ForStation(station);

    public static IReadOnlyList<StationCapabilities> GetAllStationCapabilities()
        => StationCapabilities.All;

    public static bool ShouldFallbackToBlenderHeadless(
        NodeType station,
        string operationKind,
        LiveExecutionResult? directResult,
        AppSettings settings,
        BlenderHeadlessContext? headlessContext)
    {
        var caps = StationCapabilities.ForStation(station);
        if (!caps.SupportsBlenderHeadlessFallback || !IsBlenderHeadlessAvailable(settings))
        {
            return false;
        }

        var op = (operationKind ?? string.Empty).Trim().ToLowerInvariant();
        var directlySupported = op switch
        {
            "capture_qa_views" or "render_qa_views" => caps.SupportsCaptureQaViews,
            "export_fbx" => caps.SupportsDirectExportFbx,
            "validate_scene_qa" or "validate_unity_asset" => caps.SupportsDirectSceneQa,
            "exec" => caps.SupportsExec,
            _ => station != NodeType.ModKit && station != NodeType.LocalAI
        };

        if (!directlySupported && op != "exec")
        {
            return true;
        }

        if (directResult is null || directResult.Ok)
        {
            return false;
        }

        if (op == "export_fbx"
            && station == NodeType.Unity
            && !string.IsNullOrWhiteSpace(directResult.DataJson)
            && directResult.DataJson.Contains("packageMissing", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!HasUsableHeadlessContext(headlessContext))
        {
            return false;
        }

        return directResult.Error.Contains("Нет подключения к порту", StringComparison.OrdinalIgnoreCase)
            || directResult.Error.Contains("не активен", StringComparison.OrdinalIgnoreCase)
            || directResult.Error.Contains("Таймаут", StringComparison.OrdinalIgnoreCase)
            || directResult.Error.Contains("Offline", StringComparison.OrdinalIgnoreCase)
            || directResult.Error.Contains("не найден", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<LiveExecutionResult> CaptureStationQaViewsAsync(
        NodeType station,
        AppSettings settings,
        string outputDir,
        string? target = null,
        IReadOnlyList<string>? views = null,
        string prefix = "qa",
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null,
        bool fallbackToBlenderIfUnavailable = true)
    {
        var caps = StationCapabilities.ForStation(station);
        if (!caps.SupportsCaptureQaViews)
        {
            if (!caps.SupportsBlenderHeadlessFallback)
            {
                return new LiveExecutionResult(
                    false,
                    string.Empty,
                    $"Станция {caps.DisplayName} не поддерживает capture_qa_views и Blender headless fallback.");
            }

            return await ExecuteQaRenderViaBlenderFallbackAsync(
                station,
                settings,
                outputDir,
                target,
                views,
                prefix,
                ct,
                headlessContext).ConfigureAwait(false);
        }

        var payload = new Dictionary<string, object?>
        {
            ["action"] = "capture_qa_views",
            ["outputDir"] = outputDir,
            ["prefix"] = prefix,
            ["views"] = views is { Count: > 0 } ? views : DefaultQaViews,
            ["resolution"] = new[] { 512, 512 }
        };
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }

        LiveExecutionResult directResult = station switch
        {
            NodeType.Blender => await CaptureBlenderQaViewsAsync(settings, outputDir, target, views, prefix, ct, headlessContext).ConfigureAwait(false),
            NodeType.DAZ => await CaptureDazQaViewsAsync(settings, outputDir, target, views, prefix, ct).ConfigureAwait(false),
            NodeType.Max3ds => await ExecuteMaxStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false),
            NodeType.Unreal => await ExecuteUnrealStructuredActionAsync(payload, settings, ct, timeoutMs: 90000).ConfigureAwait(false),
            NodeType.Unity => await ExecuteUnityStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false),
            _ => new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает capture_qa_views.")
        };

        if (!directResult.Ok
            && fallbackToBlenderIfUnavailable
            && station != NodeType.Blender
            && ShouldFallbackToBlenderHeadless(station, "capture_qa_views", directResult, settings, headlessContext))
        {
            return await ExecuteQaRenderViaBlenderFallbackAsync(
                station,
                settings,
                outputDir,
                target,
                views,
                prefix,
                ct,
                headlessContext,
                directResult.Error).ConfigureAwait(false);
        }

        return directResult;
    }

    public async Task<LiveExecutionResult> ExportStationFbxAsync(
        NodeType station,
        AppSettings settings,
        string exportPath,
        string? target = null,
        bool selectedOnly = false,
        bool bakeAnim = true,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null,
        bool fallbackToBlenderIfUnavailable = true)
    {
        if (string.IsNullOrWhiteSpace(exportPath))
        {
            return new LiveExecutionResult(false, string.Empty, "Для export_fbx требуется непустой путь экспорта.");
        }

        var caps = StationCapabilities.ForStation(station);
        if (!caps.SupportsDirectExportFbx)
        {
            if (!caps.SupportsBlenderHeadlessFallback)
            {
                return new LiveExecutionResult(
                    false,
                    string.Empty,
                    $"Станция {caps.DisplayName} не поддерживает экспорт FBX.");
            }

            return await ExecuteExportFbxViaBlenderFallbackAsync(
                station,
                caps.BlenderFallbackExportAction,
                settings,
                exportPath,
                selectedOnly,
                bakeAnim,
                ct,
                headlessContext).ConfigureAwait(false);
        }

        if (station == NodeType.Blender)
        {
            var blenderPayload = new Dictionary<string, object?>
            {
                ["action"] = caps.BlenderFallbackExportAction,
                ["path"] = exportPath,
                ["selectedOnly"] = selectedOnly,
                ["bakeAnim"] = bakeAnim
            };
            if (!string.IsNullOrWhiteSpace(target))
            {
                blenderPayload["target"] = target;
            }
            return await ExecuteBlenderStructuredActionAsync(blenderPayload, settings, ct, timeoutMs: 120000, headlessContext).ConfigureAwait(false);
        }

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

        if (actionLower == "convert_materials_spec")
        {
            var specPath = GetOptionalString(actionPayload, "specPath", "path", "materialsSpecPath") ?? string.Empty;
            var outDir = GetOptionalString(actionPayload, "outputDir");
            var outSpec = GetOptionalString(actionPayload, "outputSpecPath");
            var dstStationStr = GetOptionalString(actionPayload, "targetStation", "targetEngine");
            var dstStation = !string.IsNullOrWhiteSpace(dstStationStr) ? ParseStationToken(dstStationStr, station) : station;
            var srcStationStr = GetOptionalString(actionPayload, "sourceStation");
            NodeType? srcStation = !string.IsNullOrWhiteSpace(srcStationStr) ? ParseStationToken(srcStationStr, NodeType.DAZ) : null;
            var wfStr = GetOptionalString(actionPayload, "targetWorkflow", "workflow");
            PbrWorkflow? targetWf = ParseWorkflowToken(wfStr);
            try
            {
                var conv = ConvertMaterialsSpecForStation(specPath, dstStation, outDir, outSpec, srcStation, targetWf);
                var dataJson = JsonSerializer.Serialize(conv, JsonOptions);
                return new LiveExecutionResult(
                    true,
                    $"Конвертировано материалов для {dstStation}: {conv.MaterialCount} шт. (Normal Y-flip={conv.NormalMapsConvertedCount}, ORM/MaskMap={conv.OrmMaskMapConvertedCount}, Workflow={conv.WorkflowConvertedCount}).",
                    string.Empty,
                    dataJson);
            }
            catch (Exception ex)
            {
                return new LiveExecutionResult(false, string.Empty, $"Ошибка конвертации materials_spec.json: {ex.Message}");
            }
        }

        if (actionLower is "extract_materials_spec" or "extract_materials")
        {
            var outPath = GetOptionalString(actionPayload, "path", "outputPath", "specPath");
            if (string.IsNullOrWhiteSpace(outPath))
            {
                var outDir = GetOptionalString(actionPayload, "outputDir");
                if (!string.IsNullOrWhiteSpace(outDir))
                {
                    outPath = Path.Combine(outDir, "materials_spec.json");
                }
            }
            var target = GetOptionalString(actionPayload, "target");
            var slotPattern = GetOptionalString(actionPayload, "slotPattern", "filter");
            return await ExtractStationMaterialsSpecAsync(station, settings, outPath, target, slotPattern, ct, headlessContext, fallbackToBlenderIfUnavailable).ConfigureAwait(false);
        }

        if (actionLower == "apply_materials_spec")
        {
            var specPath = GetOptionalString(actionPayload, "specPath", "path", "materialsSpecPath") ?? string.Empty;
            var texDir = GetOptionalString(actionPayload, "texturesDir", "texturesDestination");
            var matDir = GetOptionalString(actionPayload, "materialsDir", "destinationPath");
            var srcStationStr = GetOptionalString(actionPayload, "sourceStation");
            NodeType? srcStation = !string.IsNullOrWhiteSpace(srcStationStr) ? ParseStationToken(srcStationStr, NodeType.DAZ) : null;
            var wfStr = GetOptionalString(actionPayload, "targetWorkflow", "workflow");
            PbrWorkflow? targetWf = ParseWorkflowToken(wfStr);
            var autoConvert = !actionPayload.TryGetValue("autoConvert", out var acVal) || acVal is null || Convert.ToBoolean(acVal);
            return await ApplyMaterialsSpecToStationAsync(
                station,
                settings,
                specPath,
                texDir,
                matDir,
                srcStation,
                targetWf,
                autoConvert,
                ct,
                headlessContext,
                fallbackToBlenderIfUnavailable).ConfigureAwait(false);
        }

        if (actionLower is "save_checkpoint" or "save_scene_checkpoint")
        {
            var checkpointDir = GetOptionalString(actionPayload, "checkpointDir", "outputDir", "path")
                ?? GetDefaultCheckpointDirectory(settings, null);
            var label = GetOptionalString(actionPayload, "label", "name");
            var target = GetOptionalString(actionPayload, "target");
            var includeFbx = !actionPayload.TryGetValue("includeFbxSnapshot", out var ifVal) || ifVal is null || Convert.ToBoolean(ifVal);
            var includePose = !actionPayload.TryGetValue("includePoseHierarchy", out var ipVal) || ipVal is null || Convert.ToBoolean(ipVal);
            var includeMats = !actionPayload.TryGetValue("includeMaterialsSpec", out var imVal) || imVal is null || Convert.ToBoolean(imVal);
            var allowOffline = !actionPayload.TryGetValue("allowOfflineSnapshotFallback", out var aoVal) || aoVal is null || Convert.ToBoolean(aoVal);

            var cpRes = await SaveSceneCheckpointAsync(
                station,
                settings,
                checkpointDir,
                label,
                manifest: null,
                target: target,
                ct: ct,
                headlessContext: headlessContext,
                includeFbxSnapshot: includeFbx,
                includePoseHierarchy: includePose,
                includeMaterialsSpec: includeMats,
                allowOfflineSnapshotFallback: allowOffline).ConfigureAwait(false);
            return new LiveExecutionResult(cpRes.Ok, cpRes.Output, cpRes.Error, cpRes.DataJson);
        }

        if (actionLower is "restore_checkpoint" or "restore_scene_checkpoint")
        {
            var checkpointPath = GetOptionalString(actionPayload, "checkpointPath", "checkpointDir", "checkpointId", "path");
            if (string.IsNullOrWhiteSpace(checkpointPath))
            {
                return new LiveExecutionResult(false, string.Empty, "Для restore_checkpoint требуется checkpointPath или checkpointId.");
            }

            if (!Path.IsPathRooted(checkpointPath) && !Directory.Exists(checkpointPath) && !File.Exists(checkpointPath))
            {
                var baseDir = GetOptionalString(actionPayload, "baseDir") ?? GetDefaultCheckpointDirectory(settings, null);
                checkpointPath = Path.Combine(baseDir, checkpointPath);
            }

            var restoreRes = await RestoreSceneCheckpointAsync(checkpointPath, settings, manifest: null, ct, headlessContext).ConfigureAwait(false);
            return new LiveExecutionResult(restoreRes.Ok, restoreRes.Output, restoreRes.Error, restoreRes.DataJson);
        }

        if (actionLower is "list_checkpoints" or "list_scene_checkpoints")
        {
            var checkpointDir = GetOptionalString(actionPayload, "checkpointDir", "outputDir", "path")
                ?? GetDefaultCheckpointDirectory(settings, null);
            var list = ListSceneCheckpoints(checkpointDir);
            var dataJson = JsonSerializer.Serialize(new { checkpointDir, count = list.Count, checkpoints = list }, JsonOptions);
            return new LiveExecutionResult(true, $"Найдено чекпоинтов сцены: {list.Count} ({checkpointDir}).", string.Empty, dataJson);
        }

        if (actionLower == "record_provenance")
        {
            var srcStationStr = GetOptionalString(actionPayload, "sourceStation");
            var dstStationStr = GetOptionalString(actionPayload, "targetStation", "targetEngine");
            var srcStation = !string.IsNullOrWhiteSpace(srcStationStr) ? ParseStationToken(srcStationStr, NodeType.DAZ) : station;
            var dstStation = !string.IsNullOrWhiteSpace(dstStationStr) ? ParseStationToken(dstStationStr, station) : station;
            var srcPath = GetOptionalString(actionPayload, "sourceAssetPath", "assetPath", "path");
            var skelGen = GetOptionalString(actionPayload, "skeletonGeneration", "skeleton");
            var provenance = AssetProvenance.CreateForTransfer(srcStation, dstStation, srcPath, null, null, skelGen);
            var validation = ValidateAssetProvenance(provenance, dstStation);
            var dataJson = JsonSerializer.Serialize(new { provenance, validation }, JsonOptions);
            return new LiveExecutionResult(true, validation.Summary, string.Empty, dataJson);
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
        return SendTcpCommandAsync(NodeType.Max3ds, settings.MaxLivePort, new { cmd = "inspect_scene", maxObjects }, ct, timeoutMs: 20000, operationName: "inspect_scene");
    }

    public async Task<LiveExecutionResult> ExecuteMaxStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000)
    {
        var actionName = GetOptionalString(actionPayload, "action") ?? "action";
        if (_vramDispatcher is not null)
        {
            await EnsurePreStepVramBudgetAsync(NodeType.Max3ds, actionName, settings, ct).ConfigureAwait(false);
        }

        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return await SendTcpCommandAsync(NodeType.Max3ds, settings.MaxLivePort, payload, ct, timeoutMs, actionName).ConfigureAwait(false);
    }

    public Task<LiveExecutionResult> InspectUnrealSceneAsync(AppSettings settings, CancellationToken ct, int maxObjects = 60)
    {
        return SendTcpCommandAsync(NodeType.Unreal, settings.UnrealLivePort, new { cmd = "inspect_scene", maxObjects }, ct, timeoutMs: 20000, operationName: "inspect_scene");
    }

    public async Task<LiveExecutionResult> ExecuteUnrealStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000)
    {
        var actionName = GetOptionalString(actionPayload, "action") ?? "action";
        await EnsurePreStepVramBudgetAsync(NodeType.Unreal, actionName, settings, ct).ConfigureAwait(false);

        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return await SendTcpCommandAsync(NodeType.Unreal, settings.UnrealLivePort, payload, ct, timeoutMs, actionName).ConfigureAwait(false);
    }

    public Task<LiveExecutionResult> InspectUnitySceneAsync(AppSettings settings, CancellationToken ct, int maxObjects = 60)
    {
        return SendTcpCommandAsync(NodeType.Unity, settings.UnityLivePort, new { cmd = "inspect_scene", maxObjects }, ct, timeoutMs: 20000, operationName: "inspect_scene");
    }

    public async Task<LiveExecutionResult> ExecuteUnityStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
        AppSettings settings,
        CancellationToken ct,
        int timeoutMs = 120000)
    {
        var actionName = GetOptionalString(actionPayload, "action") ?? "action";
        if (_vramDispatcher is not null)
        {
            await EnsurePreStepVramBudgetAsync(NodeType.Unity, actionName, settings, ct).ConfigureAwait(false);
        }

        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return await SendTcpCommandAsync(NodeType.Unity, settings.UnityLivePort, payload, ct, timeoutMs, actionName).ConfigureAwait(false);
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
            "genesis1female" or "genesis1" or "genesis" or "g1" or "g1f" => SkeletonType.Genesis1Female,
            "genesis1male" or "g1m" => SkeletonType.Genesis1Male,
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

    private async Task<(bool Ok, string Detail)> PingTcpBridgeAsync(int port, CancellationToken ct)
    {
        var res = await SendTcpCommandAsync(NodeType.LocalAI, port, new { cmd = "ping" }, ct, timeoutMs: 1200, operationName: "ping").ConfigureAwait(false);
        return res.Ok
            ? (true, string.IsNullOrWhiteSpace(res.Output) ? $"Online (:{port})" : res.Output)
            : (false, $"Offline (:{port})");
    }

    private Task<LiveExecutionResult> SendTcpCommandAsync(
        int port,
        object payload,
        CancellationToken ct,
        int timeoutMs = 60000)
        => SendTcpCommandAsync(NodeType.LocalAI, port, payload, ct, timeoutMs, ExtractOperationToken(payload));

    private async Task<LiveExecutionResult> SendTcpCommandAsync(
        NodeType station,
        int port,
        object payload,
        CancellationToken ct,
        int timeoutMs = 60000,
        string? operationName = null)
    {
        var opName = string.IsNullOrWhiteSpace(operationName) ? ExtractOperationToken(payload) : operationName.Trim();
        var policyOverride = _scopedHeartbeatPolicy.Value;
        var inactivitySpan = policyOverride is not null
            ? policyOverride.EffectiveInactivityTimeout
            : TimeSpan.FromMilliseconds(Math.Max(500, timeoutMs));
        var maxWallSpan = policyOverride is not null
            ? policyOverride.EffectiveMaxWallClock
            : (timeoutMs >= 5000
                ? TimeSpan.FromMilliseconds(Math.Max((long)timeoutMs * 6, 900_000))
                : TimeSpan.FromMilliseconds(Math.Max(500, timeoutMs)));

        try
        {
            using var client = new TcpClient();
            using (var connectCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                connectCts.CancelAfter(inactivitySpan);
                await client.ConnectAsync("127.0.0.1", port, connectCts.Token).ConfigureAwait(false);
            }

            await using var stream = client.GetStream();
            var requestLine = JsonSerializer.Serialize(payload) + "\n";
            var reqBytes = Encoding.UTF8.GetBytes(requestLine);

            using (var writeCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                writeCts.CancelAfter(inactivitySpan);
                await stream.WriteAsync(reqBytes, writeCts.Token).ConfigureAwait(false);
                await stream.FlushAsync(writeCts.Token).ConfigureAwait(false);
            }

            if (station != NodeType.LocalAI)
            {
                NotifyCommandProgress(new StationCommandProgress(
                    station,
                    opName,
                    "dispatched",
                    10,
                    $"{station}/{opName}: команда отправлена на :{port}, ожидание ответа/heartbeat...",
                    IsHeartbeat: false,
                    DateTimeOffset.UtcNow));
            }

            using var reader = new StreamReader(stream, Encoding.UTF8);
            var startUtc = DateTime.UtcNow;
            var lastActivityUtc = startUtc;
            var maxDeadlineUtc = startUtc + maxWallSpan;

            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var nowUtc = DateTime.UtcNow;
                var inactivityDeadlineUtc = lastActivityUtc + inactivitySpan;
                var effectiveDeadlineUtc = inactivityDeadlineUtc < maxDeadlineUtc ? inactivityDeadlineUtc : maxDeadlineUtc;
                var remaining = effectiveDeadlineUtc - nowUtc;
                if (remaining <= TimeSpan.Zero)
                {
                    var timeoutReason = nowUtc >= maxDeadlineUtc
                        ? $"Таймаут общего лимита ожидания от порта 127.0.0.1:{port} ({(int)maxWallSpan.TotalSeconds} с) для '{opName}'."
                        : $"Таймаут ожидания heartbeat/ответа от порта 127.0.0.1:{port} ({(int)inactivitySpan.TotalMilliseconds} мс без активности).";
                    return new LiveExecutionResult(false, string.Empty, timeoutReason);
                }

                using var readCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                readCts.CancelAfter(remaining);

                string? responseLine;
                try
                {
                    responseLine = await reader.ReadLineAsync(readCts.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    var nowCancel = DateTime.UtcNow;
                    var timeoutReason = nowCancel >= maxDeadlineUtc
                        ? $"Таймаут общего лимита ожидания от порта 127.0.0.1:{port} ({(int)maxWallSpan.TotalSeconds} с) для '{opName}'."
                        : $"Таймаут ожидания heartbeat/ответа от порта 127.0.0.1:{port} ({(int)inactivitySpan.TotalMilliseconds} мс без активности).";
                    return new LiveExecutionResult(false, string.Empty, timeoutReason);
                }

                if (responseLine is null)
                {
                    return new LiveExecutionResult(false, string.Empty, $"Пустой ответ от порта {port}.");
                }

                if (string.IsNullOrWhiteSpace(responseLine))
                {
                    lastActivityUtc = DateTime.UtcNow;
                    continue;
                }

                if (TryParseStreamProgressFrame(responseLine, station, opName, out var progressFrame) && progressFrame is not null)
                {
                    lastActivityUtc = DateTime.UtcNow;
                    NotifyCommandProgress(progressFrame);
                    continue;
                }

                var parsed = JsonSerializer.Deserialize<BridgeWireResponse>(responseLine, JsonOptions);
                if (parsed is null)
                {
                    return new LiveExecutionResult(false, string.Empty, "Некорректный JSON от Live Bridge.");
                }

                var dataJson = parsed.Data.HasValue && parsed.Data.Value.ValueKind != JsonValueKind.Null
                    ? JsonSerializer.Serialize(parsed.Data.Value, JsonOptions)
                    : null;

                if (station != NodeType.LocalAI)
                {
                    NotifyCommandProgress(new StationCommandProgress(
                        station,
                        opName,
                        parsed.Ok ? "completed" : "failed",
                        parsed.Ok ? 100 : null,
                        parsed.Ok ? (string.IsNullOrWhiteSpace(parsed.Output) ? "Выполнено" : parsed.Output) : parsed.Error,
                        IsHeartbeat: false,
                        DateTimeOffset.UtcNow));
                }

                return new LiveExecutionResult(parsed.Ok, parsed.Output, parsed.Error, dataJson);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new LiveExecutionResult(
                false,
                string.Empty,
                $"Нет подключения к порту 127.0.0.1:{port} ({ex.Message}). Убедитесь, что Live-аддон/слушатель запущен в редакторе.");
        }
    }

    private string GetEffectiveDazBridgeDir()
    {
        if (!string.IsNullOrWhiteSpace(DazBridgeDirectoryOverride))
        {
            Directory.CreateDirectory(DazBridgeDirectoryOverride);
            return DazBridgeDirectoryOverride;
        }

        return GetDazBridgeDir();
    }

    private static string GetDazBridgeDir()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var dir = Path.Combine(appData, "Universal3DHub", "LiveBridge");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private (bool Ok, string Detail) CheckDazWatchStatus()
    {
        var hbPath = Path.Combine(GetEffectiveDazBridgeDir(), "daz_heartbeat.txt");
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
        var rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(JsonSerializer.Serialize(commandPayload)) ?? [];
        var actionName = GetOptionalString(rawDict, "action") ?? "exec";
        var codeSnippet = GetOptionalString(rawDict, "code");
        var vramCheckToken = string.Equals(actionName, "exec", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(codeSnippet)
            ? codeSnippet
            : actionName;

        await EnsurePreStepVramBudgetAsync(NodeType.DAZ, vramCheckToken, settings, ct).ConfigureAwait(false);

        var bridgeDir = GetEffectiveDazBridgeDir();
        var cmdPath = Path.Combine(bridgeDir, "daz_command.json");
        var resPath = Path.Combine(bridgeDir, "daz_result.json");
        var progressPath = Path.Combine(bridgeDir, "daz_progress.json");
        var hbPath = Path.Combine(bridgeDir, "daz_heartbeat.txt");
        var cmdId = Guid.NewGuid().ToString("N");

        if (File.Exists(resPath))
        {
            File.Delete(resPath);
        }

        if (File.Exists(progressPath))
        {
            try
            {
                File.Delete(progressPath);
            }
            catch (IOException)
            {
            }
        }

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

        var policy = _scopedHeartbeatPolicy.Value ?? ResolveHeartbeatPolicy(NodeType.DAZ, vramCheckToken, timeoutSeconds);
        var inactivitySpan = policy.EffectiveInactivityTimeout;
        var maxWallSpan = policy.EffectiveMaxWallClock;
        var pollDelayMs = Math.Clamp(policy.PollIntervalMs, 20, 1000);

        var dispatchUtc = DateTime.UtcNow;
        var lastActivityUtc = dispatchUtc;
        var maxDeadlineUtc = dispatchUtc + maxWallSpan;

        var lastSeenHbWriteUtc = File.Exists(hbPath) ? File.GetLastWriteTimeUtc(hbPath) : DateTime.MinValue;
        var lastSeenHbText = ReadSmallFileTrimmed(hbPath);
        var lastSeenProgressWriteUtc = DateTime.MinValue;
        var lastSeenProgressRaw = string.Empty;
        var lastHbNotificationUtc = DateTime.MinValue;

        NotifyCommandProgress(new StationCommandProgress(
            NodeType.DAZ,
            actionName,
            "dispatched",
            10,
            $"DAZ Studio ({actionName}): ожидание выполнения и heartbeat...",
            IsHeartbeat: false,
            DateTimeOffset.UtcNow));

        while (true)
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

                        NotifyCommandProgress(new StationCommandProgress(
                            NodeType.DAZ,
                            actionName,
                            parsed.Ok ? "completed" : "failed",
                            parsed.Ok ? 100 : null,
                            parsed.Ok ? (string.IsNullOrWhiteSpace(parsed.Output) ? "Выполнено" : parsed.Output) : parsed.Error,
                            IsHeartbeat: false,
                            DateTimeOffset.UtcNow));

                        return new LiveExecutionResult(parsed.Ok, parsed.Output, parsed.Error, dataJson);
                    }
                }
                catch (IOException)
                {
                    // Файл еще дописывается DAZ Studio — подождем следующую итерацию
                }
            }

            var nowUtc = DateTime.UtcNow;

            if (File.Exists(progressPath))
            {
                var progWriteUtc = File.GetLastWriteTimeUtc(progressPath);
                var progRaw = ReadSmallFileTrimmed(progressPath);
                if (!string.IsNullOrWhiteSpace(progRaw)
                    && (progWriteUtc > lastSeenProgressWriteUtc || !string.Equals(progRaw, lastSeenProgressRaw, StringComparison.Ordinal)))
                {
                    lastSeenProgressWriteUtc = progWriteUtc;
                    lastSeenProgressRaw = progRaw;

                    if (TryParseDazProgressPayload(progRaw, cmdId, actionName, out var dazProgress) && dazProgress is not null)
                    {
                        lastActivityUtc = nowUtc;
                        NotifyCommandProgress(dazProgress);
                    }
                }
            }

            if (File.Exists(hbPath))
            {
                var hbWriteUtc = File.GetLastWriteTimeUtc(hbPath);
                var hbText = ReadSmallFileTrimmed(hbPath);
                var hbChanged = hbWriteUtc > lastSeenHbWriteUtc
                    || (!string.IsNullOrWhiteSpace(hbText) && !string.Equals(hbText, lastSeenHbText, StringComparison.Ordinal));

                if (hbChanged)
                {
                    lastSeenHbWriteUtc = hbWriteUtc;
                    lastSeenHbText = hbText;
                    lastActivityUtc = nowUtc;

                    if ((nowUtc - lastHbNotificationUtc).TotalSeconds >= 2.0)
                    {
                        lastHbNotificationUtc = nowUtc;
                        NotifyCommandProgress(new StationCommandProgress(
                            NodeType.DAZ,
                            actionName,
                            "heartbeat",
                            null,
                            $"DAZ Studio ({actionName}): получен свежий heartbeat, выполнение продолжается...",
                            IsHeartbeat: true,
                            DateTimeOffset.UtcNow));
                    }
                }
            }

            var inactivityDeadlineUtc = lastActivityUtc + inactivitySpan;
            var effectiveDeadlineUtc = inactivityDeadlineUtc < maxDeadlineUtc ? inactivityDeadlineUtc : maxDeadlineUtc;
            if (nowUtc >= effectiveDeadlineUtc)
            {
                var reason = nowUtc >= maxDeadlineUtc
                    ? $"Таймаут общего лимита ожидания ответа от DAZ Studio ({(int)maxWallSpan.TotalSeconds} с) для '{actionName}'."
                    : $"Таймаут ожидания ответа/heartbeat от DAZ Studio ({(int)inactivitySpan.TotalSeconds} с без активности). Запустите Scripts/daz_live_exec.dsa в открытом окне DAZ.";
                return new LiveExecutionResult(false, string.Empty, reason);
            }

            await Task.Delay(pollDelayMs, ct).ConfigureAwait(false);
        }
    }

    private static string ReadSmallFileTrimmed(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path).Trim() : string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static bool TryParseDazProgressPayload(
        string rawJson,
        string cmdId,
        string actionName,
        out StationCommandProgress? progress)
    {
        progress = null;
        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            var root = doc.RootElement;
            if (root.TryGetProperty("id", out var idProp) && idProp.ValueKind == JsonValueKind.String)
            {
                var msgId = idProp.GetString();
                if (!string.IsNullOrWhiteSpace(msgId) && !string.Equals(msgId, cmdId, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            double? percent = null;
            foreach (var key in new[] { "progress", "percent", "progressPercent" })
            {
                if (root.TryGetProperty(key, out var pProp) && pProp.TryGetDouble(out var dVal))
                {
                    percent = Math.Clamp(dVal, 0.0, 100.0);
                    break;
                }
            }

            var phase = root.TryGetProperty("phase", out var phProp) && phProp.ValueKind == JsonValueKind.String
                ? phProp.GetString() ?? "running"
                : "running";

            var message = root.TryGetProperty("message", out var mProp) && mProp.ValueKind == JsonValueKind.String
                ? mProp.GetString() ?? string.Empty
                : $"DAZ Studio ({actionName}): {phase}";

            var isHb = root.TryGetProperty("heartbeat", out var hbProp) && hbProp.ValueKind == JsonValueKind.True;
            progress = new StationCommandProgress(
                NodeType.DAZ,
                actionName,
                phase,
                percent,
                message,
                isHb,
                DateTimeOffset.UtcNow);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string ExtractOperationToken(object payload)
    {
        if (payload is IDictionary<string, object?> dict)
        {
            return GetOptionalString(new Dictionary<string, object?>(dict, StringComparer.OrdinalIgnoreCase), "action", "cmd") ?? "command";
        }

        try
        {
            var json = JsonSerializer.Serialize(payload);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (doc.RootElement.TryGetProperty("action", out var aProp) && aProp.ValueKind == JsonValueKind.String)
                {
                    return aProp.GetString() ?? "command";
                }
                if (doc.RootElement.TryGetProperty("cmd", out var cProp) && cProp.ValueKind == JsonValueKind.String)
                {
                    return cProp.GetString() ?? "command";
                }
            }
        }
        catch
        {
        }

        return "command";
    }

    public MaterialSpecConversionResult ConvertMaterialsSpecForStation(
        string sourceSpecPath,
        NodeType targetStation,
        string? outputDir = null,
        string? outputSpecPath = null,
        NodeType? sourceStationOverride = null,
        PbrWorkflow? targetWorkflowOverride = null)
        => _texturePipeline.ConvertMaterialsSpecForStation(
            sourceSpecPath,
            targetStation,
            outputDir,
            outputSpecPath,
            sourceStationOverride,
            targetWorkflowOverride);

    public async Task<LiveExecutionResult> ExtractStationMaterialsSpecAsync(
        NodeType station,
        AppSettings settings,
        string? outputSpecPath = null,
        string? target = null,
        string? slotPattern = null,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null,
        bool fallbackToBlenderIfUnavailable = true)
    {
        var payload = new Dictionary<string, object?>
        {
            ["action"] = "extract_materials_spec"
        };
        if (!string.IsNullOrWhiteSpace(outputSpecPath))
        {
            payload["path"] = outputSpecPath;
            payload["specPath"] = outputSpecPath;
        }
        if (!string.IsNullOrWhiteSpace(target))
        {
            payload["target"] = target;
        }
        if (!string.IsNullOrWhiteSpace(slotPattern))
        {
            payload["slotPattern"] = slotPattern;
        }

        LiveExecutionResult directResult;
        if (station == NodeType.DAZ)
        {
            directResult = await ExecuteDazStructuredActionAsync(payload, settings, ct, timeoutSeconds: 45).ConfigureAwait(false);
        }
        else if (station == NodeType.Max3ds)
        {
            directResult = await ExecuteMaxStructuredActionAsync(payload, settings, ct, timeoutMs: 60000).ConfigureAwait(false);
        }
        else if (station == NodeType.Unreal)
        {
            directResult = await ExecuteUnrealStructuredActionAsync(payload, settings, ct, timeoutMs: 90000).ConfigureAwait(false);
        }
        else if (station == NodeType.Blender)
        {
            var pyCode = BuildBlenderExtractMaterialsSpecScript(target, slotPattern, outputSpecPath);
            directResult = await ExecuteBlenderCommandAsync(new { cmd = "exec", code = pyCode }, settings, headlessContext, ct, timeoutMs: 60000).ConfigureAwait(false);
        }
        else if (station == NodeType.ModKit)
        {
            var caps = StationCapabilities.ForStation(station);
            if (!caps.SupportsBlenderHeadlessFallback || !IsBlenderHeadlessAvailable(settings))
            {
                return new LiveExecutionResult(false, string.Empty, "inZOI ModKit не поддерживает прямое извлечение материалов без Blender headless.");
            }
            var pyCode = BuildBlenderExtractMaterialsSpecScript(target, slotPattern, outputSpecPath);
            var fallback = await ExecuteBlenderHeadlessAsync(new { cmd = "exec", code = pyCode }, settings, headlessContext, ct, timeoutMs: 60000).ConfigureAwait(false);
            directResult = FormatBlenderFallbackResult(station, fallback);
        }
        else
        {
            directResult = new LiveExecutionResult(false, string.Empty, $"Станция {station} не поддерживает прямое извлечение materials_spec.");
        }

        if (!directResult.Ok
            && fallbackToBlenderIfUnavailable
            && station is not NodeType.Blender and not NodeType.ModKit
            && ShouldFallbackToBlenderHeadless(station, "extract_materials_spec", directResult, settings, headlessContext))
        {
            var pyCode = BuildBlenderExtractMaterialsSpecScript(target, slotPattern, outputSpecPath);
            var fallback = await ExecuteBlenderHeadlessAsync(new { cmd = "exec", code = pyCode }, settings, headlessContext, ct, timeoutMs: 60000).ConfigureAwait(false);
            directResult = FormatBlenderFallbackResult(station, fallback, directResult.Error);
        }

        if (directResult.Ok)
        {
            if (string.IsNullOrWhiteSpace(directResult.DataJson)
                && !string.IsNullOrWhiteSpace(outputSpecPath)
                && File.Exists(outputSpecPath))
            {
                var specJson = await File.ReadAllTextAsync(outputSpecPath, Encoding.UTF8, ct).ConfigureAwait(false);
                directResult = directResult with { DataJson = specJson };
            }
            else if (string.IsNullOrWhiteSpace(directResult.DataJson)
                && !string.IsNullOrWhiteSpace(directResult.Output))
            {
                var lines = directResult.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                for (var i = lines.Length - 1; i >= 0; i--)
                {
                    if (lines[i].StartsWith('{') && lines[i].EndsWith('}'))
                    {
                        directResult = directResult with { DataJson = lines[i] };
                        break;
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(outputSpecPath)
                && !File.Exists(outputSpecPath)
                && !string.IsNullOrWhiteSpace(directResult.DataJson))
            {
                var dir = Path.GetDirectoryName(Path.GetFullPath(outputSpecPath));
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                await File.WriteAllTextAsync(outputSpecPath, directResult.DataJson, Encoding.UTF8, ct).ConfigureAwait(false);
            }
        }

        return directResult;
    }

    public async Task<LiveExecutionResult> ApplyMaterialsSpecToStationAsync(
        NodeType targetStation,
        AppSettings settings,
        string specPath,
        string? texturesDir = null,
        string? materialsDir = null,
        NodeType? sourceStationOverride = null,
        PbrWorkflow? targetWorkflowOverride = null,
        bool autoConvertMaps = true,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null,
        bool fallbackToBlenderIfUnavailable = true)
    {
        if (string.IsNullOrWhiteSpace(specPath) || !File.Exists(specPath))
        {
            return new LiveExecutionResult(false, string.Empty, $"Файл materials_spec.json не найден: {specPath}");
        }

        var effectiveSpecPath = specPath;
        var effectiveTexturesDir = texturesDir;
        MaterialSpecConversionResult? conversion = null;

        if (autoConvertMaps)
        {
            var specDir = Path.GetDirectoryName(Path.GetFullPath(specPath)) ?? Path.GetTempPath();
            var stagingDir = Path.Combine(specDir, $"Converted_{targetStation}");
            var stagingSpecPath = Path.Combine(stagingDir, "materials_spec.json");
            conversion = ConvertMaterialsSpecForStation(
                specPath,
                targetStation,
                outputDir: stagingDir,
                outputSpecPath: stagingSpecPath,
                sourceStationOverride: sourceStationOverride,
                targetWorkflowOverride: targetWorkflowOverride);
            effectiveSpecPath = conversion.OutputSpecPath;
            if (string.IsNullOrWhiteSpace(effectiveTexturesDir))
            {
                effectiveTexturesDir = conversion.OutputDir;
            }
        }

        if (targetStation == NodeType.ModKit)
        {
            var modSummary = conversion is not null
                ? $"Подготовлены материалы и текстуры DirectX + ORM для inZOI ModKit: {conversion.MaterialCount} шт. ({conversion.OutputDir})."
                : $"Подготовлена спецификация материалов для inZOI ModKit: {effectiveSpecPath}.";
            return new LiveExecutionResult(
                true,
                modSummary,
                string.Empty,
                conversion is not null ? JsonSerializer.Serialize(conversion, JsonOptions) : null);
        }

        LiveExecutionResult result;
        if (targetStation == NodeType.Unreal)
        {
            var payload = new Dictionary<string, object?>
            {
                ["action"] = "apply_materials_spec",
                ["specPath"] = effectiveSpecPath,
                ["destinationPath"] = string.IsNullOrWhiteSpace(materialsDir) ? "/Game/Imported/Materials" : materialsDir,
                ["texturesDestination"] = string.IsNullOrWhiteSpace(texturesDir) ? "/Game/Imported/Textures" : texturesDir,
                ["autoFlags"] = true,
                ["flipNormalGreen"] = false
            };
            result = await ExecuteUnrealStructuredActionAsync(payload, settings, ct, timeoutMs: 120000).ConfigureAwait(false);
        }
        else if (targetStation == NodeType.Unity)
        {
            var payload = new Dictionary<string, object?>
            {
                ["action"] = "apply_materials_spec",
                ["specPath"] = effectiveSpecPath,
                ["materialsDir"] = string.IsNullOrWhiteSpace(materialsDir) ? "Assets/Imported/Materials" : materialsDir,
                ["texturesDir"] = string.IsNullOrWhiteSpace(effectiveTexturesDir) ? "Assets/Imported/Textures" : effectiveTexturesDir
            };
            result = await ExecuteUnityStructuredActionAsync(payload, settings, ct, timeoutMs: 120000).ConfigureAwait(false);
        }
        else if (targetStation == NodeType.Max3ds)
        {
            var payload = new Dictionary<string, object?>
            {
                ["action"] = "apply_materials_spec",
                ["specPath"] = effectiveSpecPath,
                ["texturesDir"] = effectiveTexturesDir ?? string.Empty,
                ["normalFormat"] = "DirectX",
                ["invertNormalY"] = false
            };
            result = await ExecuteMaxStructuredActionAsync(payload, settings, ct, timeoutMs: 120000).ConfigureAwait(false);
        }
        else if (targetStation == NodeType.Blender)
        {
            result = await ApplyMaterialsSpecToBlenderAsync(settings, effectiveSpecPath, ct, headlessContext).ConfigureAwait(false);
        }
        else if (targetStation == NodeType.DAZ)
        {
            result = await ApplyMaterialsSpecToDazAsync(settings, effectiveSpecPath, ct).ConfigureAwait(false);
        }
        else
        {
            result = new LiveExecutionResult(false, string.Empty, $"Станция {targetStation} не поддерживает apply_materials_spec.");
        }

        if (!result.Ok
            && fallbackToBlenderIfUnavailable
            && targetStation != NodeType.Blender
            && ShouldFallbackToBlenderHeadless(targetStation, "apply_materials_spec", result, settings, headlessContext))
        {
            var fallback = await ApplyMaterialsSpecToBlenderAsync(settings, effectiveSpecPath, ct, headlessContext).ConfigureAwait(false);
            result = FormatBlenderFallbackResult(targetStation, fallback, result.Error);
        }

        return result;
    }

    public async Task<LiveExecutionResult> TransferMaterialsBetweenStationsAsync(
        NodeType sourceStation,
        NodeType targetStation,
        AppSettings settings,
        string workDir,
        string? target = null,
        PbrWorkflow? targetWorkflowOverride = null,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workDir);
        Directory.CreateDirectory(workDir);

        var sourceSpecPath = Path.Combine(workDir, $"materials_spec_{sourceStation}.json");
        var extractRes = await ExtractStationMaterialsSpecAsync(
            sourceStation,
            settings,
            sourceSpecPath,
            target,
            slotPattern: null,
            ct,
            headlessContext,
            fallbackToBlenderIfUnavailable: true).ConfigureAwait(false);

        if (!extractRes.Ok)
        {
            return extractRes;
        }

        if (!File.Exists(sourceSpecPath))
        {
            return new LiveExecutionResult(
                false,
                extractRes.Output,
                $"Станция {sourceStation} завершила extract_materials_spec, но файл {sourceSpecPath} не создан.");
        }

        return await ApplyMaterialsSpecToStationAsync(
            targetStation,
            settings,
            sourceSpecPath,
            texturesDir: null,
            materialsDir: null,
            sourceStationOverride: sourceStation,
            targetWorkflowOverride: targetWorkflowOverride,
            autoConvertMaps: true,
            ct: ct,
            headlessContext: headlessContext,
            fallbackToBlenderIfUnavailable: true).ConfigureAwait(false);
    }

    private async Task<LiveExecutionResult> ApplyMaterialsSpecToBlenderAsync(
        AppSettings settings,
        string specPath,
        CancellationToken ct,
        BlenderHeadlessContext? headlessContext)
    {
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(specPath, ct).ConfigureAwait(false));
        if (!doc.RootElement.TryGetProperty("materials", out var matsEl) || matsEl.ValueKind != JsonValueKind.Array || matsEl.GetArrayLength() == 0)
        {
            return new LiveExecutionResult(true, "Список материалов для Blender пуст.", string.Empty);
        }

        var applied = 0;
        var errors = new List<string>();
        foreach (var mat in matsEl.EnumerateArray())
        {
            var matName = mat.TryGetProperty("name", out var nEl) ? nEl.GetString() ?? string.Empty : string.Empty;
            var payload = new Dictionary<string, object?>
            {
                ["materialsSpecPath"] = specPath
            };
            if (!string.IsNullOrWhiteSpace(matName))
            {
                payload["material"] = matName;
                payload["slotPattern"] = matName;
            }
            if (mat.TryGetProperty("baseColor", out var bcEl) && bcEl.ValueKind == JsonValueKind.Array)
            {
                payload["baseColor"] = JsonSerializer.Deserialize<double[]>(bcEl.GetRawText());
            }
            if (mat.TryGetProperty("roughness", out var rEl) && rEl.TryGetDouble(out var rVal))
            {
                payload["roughness"] = rVal;
            }
            if (mat.TryGetProperty("metallic", out var mEl) && mEl.TryGetDouble(out var mVal))
            {
                payload["metallic"] = mVal;
            }
            if (mat.TryGetProperty("textures", out var texEl) && texEl.ValueKind == JsonValueKind.Object)
            {
                CopyTextureIfPresent(texEl, "diffuse", payload, "diffusePath");
                CopyTextureIfPresent(texEl, "normal", payload, "normalPath");
                CopyTextureIfPresent(texEl, "roughness", payload, "roughnessPath");
                CopyTextureIfPresent(texEl, "metallic", payload, "metallicPath");
                CopyTextureIfPresent(texEl, "ao", payload, "aoPath");
                CopyTextureIfPresent(texEl, "emission", payload, "emissionPath");
            }

            var stepRes = await ExecuteBlenderMaterialSwapAsync(settings, payload, jobDir: Path.GetDirectoryName(specPath), ct, timeoutMs: 60000, headlessContext).ConfigureAwait(false);
            if (stepRes.Ok)
            {
                applied++;
            }
            else if (!string.IsNullOrWhiteSpace(stepRes.Error))
            {
                errors.Add($"{matName}: {stepRes.Error}");
            }
        }

        return applied > 0 || errors.Count == 0
            ? new LiveExecutionResult(true, $"Применено материалов в Blender по materials_spec.json: {applied} шт.", string.Join(" | ", errors))
            : new LiveExecutionResult(false, string.Empty, string.Join(" | ", errors));
    }

    private async Task<LiveExecutionResult> ApplyMaterialsSpecToDazAsync(
        AppSettings settings,
        string specPath,
        CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(specPath, ct).ConfigureAwait(false));
        if (!doc.RootElement.TryGetProperty("materials", out var matsEl) || matsEl.ValueKind != JsonValueKind.Array || matsEl.GetArrayLength() == 0)
        {
            return new LiveExecutionResult(true, "Список материалов для DAZ Studio пуст.", string.Empty);
        }

        var applied = 0;
        var errors = new List<string>();
        foreach (var mat in matsEl.EnumerateArray())
        {
            var matName = mat.TryGetProperty("name", out var nEl) ? nEl.GetString() ?? string.Empty : string.Empty;
            var payload = new Dictionary<string, object?>
            {
                ["materialsSpecPath"] = specPath
            };
            if (!string.IsNullOrWhiteSpace(matName))
            {
                payload["surface"] = matName;
                payload["slotPattern"] = matName;
            }
            if (mat.TryGetProperty("roughness", out var rEl) && rEl.TryGetDouble(out var rVal))
            {
                payload["roughness"] = rVal;
            }
            if (mat.TryGetProperty("metallic", out var mEl) && mEl.TryGetDouble(out var mVal))
            {
                payload["metallic"] = mVal;
            }
            if (mat.TryGetProperty("textures", out var texEl) && texEl.ValueKind == JsonValueKind.Object)
            {
                CopyTextureIfPresent(texEl, "diffuse", payload, "diffusePath");
                CopyTextureIfPresent(texEl, "normal", payload, "normalPath");
                CopyTextureIfPresent(texEl, "roughness", payload, "roughnessPath");
                CopyTextureIfPresent(texEl, "metallic", payload, "metallicPath");
            }

            var stepRes = await ExecuteDazMaterialSwapAsync(settings, payload, ct, timeoutSeconds: 45).ConfigureAwait(false);
            if (stepRes.Ok)
            {
                applied++;
            }
            else if (!string.IsNullOrWhiteSpace(stepRes.Error))
            {
                errors.Add($"{matName}: {stepRes.Error}");
            }
        }

        return applied > 0 || errors.Count == 0
            ? new LiveExecutionResult(true, $"Применено материалов в DAZ Studio по materials_spec.json: {applied} шт.", string.Join(" | ", errors))
            : new LiveExecutionResult(false, string.Empty, string.Join(" | ", errors));
    }

    private static void CopyTextureIfPresent(
        JsonElement texEl,
        string sourceKey,
        Dictionary<string, object?> payload,
        string targetKey)
    {
        if (texEl.TryGetProperty(sourceKey, out var pathEl) && pathEl.ValueKind == JsonValueKind.String)
        {
            var path = pathEl.GetString();
            if (!string.IsNullOrWhiteSpace(path))
            {
                payload[targetKey] = path;
            }
        }
    }

    private static string BuildBlenderExtractMaterialsSpecScript(string? target, string? slotPattern, string? outputSpecPath)
    {
        var targetLit = JsonSerializer.Serialize(target ?? string.Empty);
        var patternLit = JsonSerializer.Serialize(slotPattern ?? string.Empty);
        var outLit = JsonSerializer.Serialize(outputSpecPath ?? string.Empty);

        return $@"import json, os, fnmatch, bpy
target_q = {targetLit}.strip().lower()
pattern_q = {patternLit}.strip().lower()
out_path = {outLit}.strip()
specs = []
unique_tex = []
def _reg(p):
    clean = str(p or '').strip().replace('\\', '/')
    if clean and clean not in unique_tex:
        unique_tex.append(clean)
    return clean
def _linked_img(inp):
    if inp and inp.is_linked:
        src = inp.links[0].from_node
        if src.type == 'TEX_IMAGE' and getattr(src, 'image', None):
            return _reg(bpy.path.abspath(src.image.filepath or src.image.filepath_raw))
        if src.type == 'NORMAL_MAP':
            c_in = src.inputs.get('Color')
            if c_in and c_in.is_linked and c_in.links[0].from_node.type == 'TEX_IMAGE':
                img = c_in.links[0].from_node.image
                if img:
                    return _reg(bpy.path.abspath(img.filepath or img.filepath_raw))
    return ''
for obj in bpy.data.objects:
    if obj.type != 'MESH':
        continue
    if target_q and target_q not in obj.name.lower():
        continue
    for idx, slot in enumerate(obj.material_slots):
        mat = slot.material
        if mat is None:
            continue
        if pattern_q and not fnmatch.fnmatch(mat.name.lower(), pattern_q):
            continue
        bsdf = None
        if mat.use_nodes and mat.node_tree:
            for n in mat.node_tree.nodes:
                if n.type == 'BSDF_PRINCIPLED':
                    bsdf = n
                    break
        bc = list(bsdf.inputs['Base Color'].default_value) if bsdf and 'Base Color' in bsdf.inputs else [0.8, 0.8, 0.8, 1.0]
        r_val = float(bsdf.inputs['Roughness'].default_value) if bsdf and 'Roughness' in bsdf.inputs else 0.5
        m_val = float(bsdf.inputs['Metallic'].default_value) if bsdf and 'Metallic' in bsdf.inputs else 0.0
        tex = {{
            'diffuse': _linked_img(bsdf.inputs.get('Base Color')) if bsdf else '',
            'roughness': _linked_img(bsdf.inputs.get('Roughness')) if bsdf else '',
            'metallic': _linked_img(bsdf.inputs.get('Metallic')) if bsdf else '',
            'normal': _linked_img(bsdf.inputs.get('Normal')) if bsdf else '',
            'emission': _linked_img(bsdf.inputs.get('Emission Color') or bsdf.inputs.get('Emission')) if bsdf else '',
        }}
        specs.append({{
            'name': mat.name,
            'nodeName': obj.name,
            'slotIndex': idx,
            'baseColor': [round(float(v), 4) for v in bc[:4]],
            'roughness': round(r_val, 4),
            'metallic': round(m_val, 4),
            'alpha': round(float(bsdf.inputs['Alpha'].default_value) if bsdf and 'Alpha' in bsdf.inputs else 1.0, 4),
            'textures': tex,
        }})
result_obj = {{
    'schema': 1,
    'sourceStation': 'blender',
    'normalFormat': 'OpenGL',
    'workflow': 'MetalRough',
    'materialsCount': len(specs),
    'textureFiles': unique_tex,
    'materials': specs,
}}
if out_path:
    os.makedirs(os.path.dirname(os.path.abspath(out_path)), exist_ok=True)
    with open(out_path, 'w', encoding='utf-8') as fh:
        json.dump(result_obj, fh, ensure_ascii=False, indent=2)
print(json.dumps(result_obj, ensure_ascii=False))
";
    }

    public static AssetProvenance RecordAssetProvenance(
        PipelineManifest manifest,
        NodeType sourceStation,
        NodeType targetStation,
        string? sourceAssetPath = null,
        IEnumerable<string>? bakedMorphs = null,
        IDictionary<string, double>? activeMorphValues = null,
        string? skeletonGeneration = null)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        return manifest.RecordProvenance(
            sourceStation,
            targetStation,
            sourceAssetPath,
            bakedMorphs,
            activeMorphValues,
            skeletonGeneration);
    }

    public static AssetProvenanceValidationResult ValidateAssetProvenance(
        AssetProvenance provenance,
        NodeType targetStation)
    {
        ArgumentNullException.ThrowIfNull(provenance);
        var targetCaps = StationCapabilities.ForStation(targetStation);
        var warnings = new List<string>();

        if (!string.Equals(provenance.NormalFormat, targetCaps.NormalConvention, StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add($"Формат нормалей '{provenance.NormalFormat}' не совпадает с целевой станцией {targetStation} ({targetCaps.NormalConvention}).");
        }

        if (!string.Equals(provenance.TargetUpAxis, targetCaps.UpAxis, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(provenance.TargetForwardAxis, targetCaps.ForwardAxis, StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add($"Оси в метаданных provenance ({provenance.TargetUpAxis}/{provenance.TargetForwardAxis}) отличаются от {targetStation} ({targetCaps.UpAxis}/{targetCaps.ForwardAxis}).");
        }

        if (provenance.UnitScaleCm <= 0.0 || Math.Abs(provenance.UnitScaleCm - targetCaps.UnitScaleCm) > 0.001)
        {
            warnings.Add($"Единицы масштаба ({provenance.UnitScaleCm} см) отличаются от целевой станции {targetStation} ({targetCaps.UnitScaleCm} см).");
        }

        var compatible = warnings.Count == 0;
        var summary = compatible
            ? $"Provenance совместим с {targetStation}: {targetCaps.UpAxis}/{targetCaps.ForwardAxis}, 1 unit = {targetCaps.UnitScaleCm} cm, Normal={targetCaps.NormalConvention}, запечено морфов={provenance.BakedMorphs.Count}."
            : $"Предупреждения совместимости Provenance для {targetStation}: {string.Join(" ", warnings)}";

        return new AssetProvenanceValidationResult(compatible, warnings, summary);
    }

    public async Task<SceneCheckpointResult> SaveSceneCheckpointAsync(
        NodeType station,
        AppSettings settings,
        string checkpointDir,
        string? label = null,
        PipelineManifest? manifest = null,
        string? target = null,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null,
        bool includeFbxSnapshot = true,
        bool includePoseHierarchy = true,
        bool includeMaterialsSpec = true,
        bool allowOfflineSnapshotFallback = true)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var rootDir = string.IsNullOrWhiteSpace(checkpointDir)
            ? GetDefaultCheckpointDirectory(settings, manifest)
            : Path.GetFullPath(checkpointDir);
        Directory.CreateDirectory(rootDir);

        var safeLabel = string.IsNullOrWhiteSpace(label) ? $"{station}_checkpoint" : label.Trim();
        var checkpointId = $"cp_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N")[..8]}";
        var cpFolder = Path.Combine(rootDir, checkpointId);
        Directory.CreateDirectory(cpFolder);

        var record = new SceneCheckpointRecord
        {
            CheckpointId = checkpointId,
            Label = safeLabel,
            Station = station,
            CreatedAtUtc = DateTime.UtcNow.ToString("O")
        };

        var notes = new List<string>();
        var primaryOk = false;
        var primaryError = string.Empty;

        var fbxPath = Path.Combine(cpFolder, "scene_snapshot.fbx");
        var posePath = Path.Combine(cpFolder, "pose_hierarchy.json");
        var matSpecPath = Path.Combine(cpFolder, "materials_spec.json");
        var manifestBackupPath = Path.Combine(cpFolder, "manifest_backup.json");
        var checkpointJsonPath = Path.Combine(cpFolder, "checkpoint.json");

        if (station == NodeType.Blender)
        {
            var blendBackupPath = Path.Combine(cpFolder, "scene_backup.blend");
            var pyCode = BuildBlenderSaveCheckpointScript(blendBackupPath);
            var blendRes = await ExecuteBlenderCommandAsync(
                new { cmd = "exec", code = pyCode },
                settings,
                headlessContext,
                ct,
                timeoutMs: 60000).ConfigureAwait(false);

            if (blendRes.Ok && File.Exists(blendBackupPath))
            {
                primaryOk = true;
                record.Strategy = "BlenderSaveMainfileCopy";
                record.SceneBackupPath = blendBackupPath;
                notes.Add($"Сохранен .blend снимок: {blendBackupPath}");
            }
            else
            {
                primaryError = blendRes.Error;
                if (includeFbxSnapshot)
                {
                    var fbxRes = await ExportStationFbxAsync(
                        NodeType.Blender,
                        settings,
                        fbxPath,
                        target,
                        selectedOnly: false,
                        bakeAnim: true,
                        ct,
                        headlessContext,
                        fallbackToBlenderIfUnavailable: false).ConfigureAwait(false);
                    if (fbxRes.Ok && File.Exists(fbxPath))
                    {
                        primaryOk = true;
                        record.Strategy = "BlenderFbxSnapshot";
                        record.SnapshotPath = fbxPath;
                        notes.Add($"Сохранен FBX снимок: {fbxPath}");
                    }
                    else if (!string.IsNullOrWhiteSpace(fbxRes.Error))
                    {
                        primaryError = string.IsNullOrWhiteSpace(primaryError) ? fbxRes.Error : $"{primaryError} | {fbxRes.Error}";
                    }
                }
            }
        }
        else if (station == NodeType.DAZ)
        {
            var dufBackupPath = Path.Combine(cpFolder, "scene_backup.duf");
            var dsaCode = BuildDazSaveCheckpointScript(dufBackupPath);
            var dufRes = await SendDazBridgePayloadAsync(
                new { action = "exec", code = dsaCode },
                settings,
                timeoutSeconds: 60,
                ct).ConfigureAwait(false);

            if (dufRes.Ok && File.Exists(dufBackupPath))
            {
                primaryOk = true;
                record.Strategy = "DazSaveDuf";
                record.SceneBackupPath = dufBackupPath;
                notes.Add($"Сохранен .duf снимок: {dufBackupPath}");
            }
            else
            {
                primaryError = dufRes.Error;
                if (includeFbxSnapshot)
                {
                    var fbxRes = await ExportStationFbxAsync(
                        NodeType.DAZ,
                        settings,
                        fbxPath,
                        target,
                        selectedOnly: false,
                        bakeAnim: true,
                        ct,
                        headlessContext,
                        fallbackToBlenderIfUnavailable: false).ConfigureAwait(false);
                    if (fbxRes.Ok && File.Exists(fbxPath))
                    {
                        primaryOk = true;
                        record.Strategy = "DazFbxSnapshot";
                        record.SnapshotPath = fbxPath;
                        notes.Add($"Сохранен DAZ FBX снимок: {fbxPath}");
                    }
                    else if (!string.IsNullOrWhiteSpace(fbxRes.Error))
                    {
                        primaryError = string.IsNullOrWhiteSpace(primaryError) ? fbxRes.Error : $"{primaryError} | {fbxRes.Error}";
                    }
                }
            }
        }
        else if (station == NodeType.Max3ds)
        {
            var maxBackupPath = Path.Combine(cpFolder, "scene_backup.max");
            var maxPyCode = BuildMaxSaveCheckpointScript(maxBackupPath);
            var maxRes = await SendTcpCommandAsync(
                settings.MaxLivePort,
                new { cmd = "exec", code = maxPyCode },
                ct,
                timeoutMs: 60000).ConfigureAwait(false);

            if (maxRes.Ok && File.Exists(maxBackupPath))
            {
                primaryOk = true;
                record.Strategy = "MaxSaveLoadFile";
                record.SceneBackupPath = maxBackupPath;
                notes.Add($"Сохранен .max снимок: {maxBackupPath}");
            }
            else
            {
                primaryError = maxRes.Error;
                if (includeFbxSnapshot)
                {
                    var fbxRes = await ExportStationFbxAsync(
                        NodeType.Max3ds,
                        settings,
                        fbxPath,
                        target,
                        selectedOnly: false,
                        bakeAnim: true,
                        ct,
                        headlessContext,
                        fallbackToBlenderIfUnavailable: false).ConfigureAwait(false);
                    if (fbxRes.Ok && File.Exists(fbxPath))
                    {
                        primaryOk = true;
                        record.Strategy = "MaxFbxSnapshot";
                        record.SnapshotPath = fbxPath;
                        notes.Add($"Сохранен 3ds Max FBX снимок: {fbxPath}");
                    }
                    else if (!string.IsNullOrWhiteSpace(fbxRes.Error))
                    {
                        primaryError = string.IsNullOrWhiteSpace(primaryError) ? fbxRes.Error : $"{primaryError} | {fbxRes.Error}";
                    }
                }
            }
        }
        else if (station == NodeType.Unreal)
        {
            var ueStatePath = Path.Combine(cpFolder, "ue5_level_state.json");
            var uePyCode = BuildUnrealSaveCheckpointScript(ueStatePath);
            var ueRes = await SendTcpCommandAsync(
                settings.UnrealLivePort,
                new { cmd = "exec", code = uePyCode },
                ct,
                timeoutMs: 60000).ConfigureAwait(false);

            if (ueRes.Ok && File.Exists(ueStatePath))
            {
                primaryOk = true;
                record.Strategy = "Ue5LevelAndFbxSnapshot";
                record.SceneBackupPath = ueStatePath;
                notes.Add($"Сохранено состояние уровня UE5: {ueStatePath}");
            }
            else
            {
                primaryError = ueRes.Error;
            }

            if (includeFbxSnapshot)
            {
                var fbxRes = await ExportStationFbxAsync(
                    NodeType.Unreal,
                    settings,
                    fbxPath,
                    target,
                    selectedOnly: false,
                    bakeAnim: true,
                    ct,
                    headlessContext,
                    fallbackToBlenderIfUnavailable: false).ConfigureAwait(false);
                if (fbxRes.Ok && File.Exists(fbxPath))
                {
                    primaryOk = true;
                    if (string.IsNullOrWhiteSpace(record.Strategy))
                    {
                        record.Strategy = "Ue5FbxSnapshot";
                    }
                    record.SnapshotPath = fbxPath;
                    notes.Add($"Сохранен UE5 FBX снимок: {fbxPath}");
                }
                else if (!primaryOk && !string.IsNullOrWhiteSpace(fbxRes.Error))
                {
                    primaryError = string.IsNullOrWhiteSpace(primaryError) ? fbxRes.Error : $"{primaryError} | {fbxRes.Error}";
                }
            }
        }
        else if (station == NodeType.Unity)
        {
            // Unity строго без exec: только структурированный экспорт FBX + JSON-снимки позы и материалов
            if (includeFbxSnapshot)
            {
                var fbxRes = await ExportStationFbxAsync(
                    NodeType.Unity,
                    settings,
                    fbxPath,
                    target,
                    selectedOnly: false,
                    bakeAnim: true,
                    ct,
                    headlessContext,
                    fallbackToBlenderIfUnavailable: false).ConfigureAwait(false);
                if (fbxRes.Ok && File.Exists(fbxPath))
                {
                    primaryOk = true;
                    record.Strategy = "UnityFbxAndPoseSnapshot";
                    record.SnapshotPath = fbxPath;
                    notes.Add($"Сохранен Unity FBX снимок (без exec): {fbxPath}");
                }
                else
                {
                    primaryError = fbxRes.Error;
                }
            }
        }
        else if (station == NodeType.ModKit)
        {
            var copiedCount = CopyLocalSnapshotArtifacts(cpFolder, manifest, headlessContext, record, notes);
            if (copiedCount > 0 || manifest is not null)
            {
                primaryOk = true;
                record.Strategy = "ModKitDiskSnapshot";
            }
            else
            {
                primaryError = "Для чекпоинта ModKit отсутствуют локальные артефакты (manifest или FBX/.blend).";
            }
        }

        if (includePoseHierarchy && station != NodeType.ModKit && station != NodeType.LocalAI)
        {
            var poseRes = await CaptureScenePoseHierarchyAsync(
                station,
                settings,
                manifest?.CurrentSkeleton ?? SkeletonType.Genesis8Female,
                target,
                ct,
                headlessContext).ConfigureAwait(false);
            if (poseRes.Ok && !string.IsNullOrWhiteSpace(poseRes.DataJson))
            {
                await File.WriteAllTextAsync(posePath, poseRes.DataJson, Encoding.UTF8, ct).ConfigureAwait(false);
                record.PoseHierarchyJsonPath = posePath;
                notes.Add("Сохранена иерархия позы/костей (pose_hierarchy.json).");
                if (!primaryOk && station == NodeType.Unity)
                {
                    primaryOk = true;
                    record.Strategy = "UnityFbxAndPoseSnapshot";
                }
            }
        }

        if (includeMaterialsSpec && station != NodeType.ModKit && station != NodeType.LocalAI)
        {
            var matRes = await ExtractStationMaterialsSpecAsync(
                station,
                settings,
                matSpecPath,
                target,
                slotPattern: null,
                ct,
                headlessContext,
                fallbackToBlenderIfUnavailable: false).ConfigureAwait(false);
            if (matRes.Ok && File.Exists(matSpecPath))
            {
                record.MaterialsSpecPath = matSpecPath;
                notes.Add("Сохранена спецификация материалов (materials_spec.json).");
            }
        }

        if (!primaryOk && allowOfflineSnapshotFallback && station != NodeType.ModKit)
        {
            var copiedCount = CopyLocalSnapshotArtifacts(cpFolder, manifest, headlessContext, record, notes);
            if (copiedCount > 0 || manifest is not null)
            {
                primaryOk = true;
                record.Strategy = "OfflineManifestAndFileSnapshot";
                if (!string.IsNullOrWhiteSpace(primaryError))
                {
                    notes.Add($"Живой мост {station} оффлайн ({primaryError}); выполнен локальный снимок артефактов.");
                }
            }
        }

        if (!primaryOk)
        {
            var failMsg = string.IsNullOrWhiteSpace(primaryError)
                ? $"Станция {station} недоступна и не переданы локальные файлы/manifest для чекпоинта."
                : $"Не удалось создать чекпоинт сцены {station}: {primaryError}";
            return new SceneCheckpointResult(false, null, string.Empty, failMsg);
        }

        if (manifest is not null)
        {
            if (manifest.Provenance.CapturedAtUtc.Length == 0)
            {
                manifest.RecordProvenance(station, station, manifest.FbxFilePath);
            }
            record.ManifestSnapshotPath = manifestBackupPath;
            manifest.SceneCheckpoints.Add(record);
            record.Notes = string.Join(" ", notes);
            manifest.SaveToFile(manifestBackupPath);
        }
        else
        {
            record.Notes = string.Join(" ", notes);
        }

        var cpJson = JsonSerializer.Serialize(record, JsonOptions);
        await File.WriteAllTextAsync(checkpointJsonPath, cpJson, Encoding.UTF8, ct).ConfigureAwait(false);

        var outputSummary = $"Чекпоинт {record.CheckpointId} ({record.Station} / {record.Strategy}) сохранён в {cpFolder}.";
        return new SceneCheckpointResult(true, record, outputSummary, string.Empty, cpJson);
    }

    public async Task<SceneCheckpointResult> RestoreSceneCheckpointAsync(
        string checkpointPathOrDir,
        AppSettings settings,
        PipelineManifest? manifest = null,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        if (string.IsNullOrWhiteSpace(checkpointPathOrDir))
        {
            return new SceneCheckpointResult(false, null, string.Empty, "Не указан путь к чекпоинту сцены.");
        }

        var jsonPath = Directory.Exists(checkpointPathOrDir)
            ? Path.Combine(checkpointPathOrDir, "checkpoint.json")
            : checkpointPathOrDir;

        if (!File.Exists(jsonPath))
        {
            return new SceneCheckpointResult(false, null, string.Empty, $"Файл чекпоинта checkpoint.json не найден: {jsonPath}");
        }

        SceneCheckpointRecord? record;
        try
        {
            var rawJson = await File.ReadAllTextAsync(jsonPath, Encoding.UTF8, ct).ConfigureAwait(false);
            record = JsonSerializer.Deserialize<SceneCheckpointRecord>(rawJson, JsonOptions);
        }
        catch (Exception ex)
        {
            return new SceneCheckpointResult(false, null, string.Empty, $"Ошибка чтения чекпоинта {jsonPath}: {ex.Message}");
        }

        if (record is null)
        {
            return new SceneCheckpointResult(false, null, string.Empty, $"Пустой файл чекпоинта: {jsonPath}");
        }

        return await RestoreSceneCheckpointAsync(record, settings, manifest, ct, headlessContext).ConfigureAwait(false);
    }

    public async Task<SceneCheckpointResult> RestoreSceneCheckpointAsync(
        SceneCheckpointRecord checkpoint,
        AppSettings settings,
        PipelineManifest? manifest = null,
        CancellationToken ct = default,
        BlenderHeadlessContext? headlessContext = null)
    {
        ArgumentNullException.ThrowIfNull(checkpoint);
        ArgumentNullException.ThrowIfNull(settings);

        var restoredSteps = new List<string>();
        var station = checkpoint.Station;

        if (station == NodeType.Blender
            && !string.IsNullOrWhiteSpace(checkpoint.SceneBackupPath)
            && File.Exists(checkpoint.SceneBackupPath)
            && string.Equals(Path.GetExtension(checkpoint.SceneBackupPath), ".blend", StringComparison.OrdinalIgnoreCase))
        {
            var pyCode = BuildBlenderRestoreCheckpointScript(checkpoint.SceneBackupPath);
            var openRes = await ExecuteBlenderCommandAsync(
                new { cmd = "exec", code = pyCode },
                settings,
                headlessContext,
                ct,
                timeoutMs: 60000).ConfigureAwait(false);
            if (!openRes.Ok)
            {
                return new SceneCheckpointResult(false, checkpoint, openRes.Output, $"Ошибка восстановления .blend чекпоинта: {openRes.Error}");
            }
            restoredSteps.Add($"Открыт .blend: {checkpoint.SceneBackupPath}");
        }
        else if (station == NodeType.DAZ
            && !string.IsNullOrWhiteSpace(checkpoint.SceneBackupPath)
            && File.Exists(checkpoint.SceneBackupPath)
            && string.Equals(Path.GetExtension(checkpoint.SceneBackupPath), ".duf", StringComparison.OrdinalIgnoreCase))
        {
            var dsaCode = BuildDazRestoreCheckpointScript(checkpoint.SceneBackupPath);
            var dazRes = await SendDazBridgePayloadAsync(
                new { action = "exec", code = dsaCode },
                settings,
                timeoutSeconds: 60,
                ct).ConfigureAwait(false);
            if (!dazRes.Ok)
            {
                return new SceneCheckpointResult(false, checkpoint, dazRes.Output, $"Ошибка восстановления .duf чекпоинта DAZ: {dazRes.Error}");
            }
            restoredSteps.Add($"Загружена .duf сцена DAZ: {checkpoint.SceneBackupPath}");
        }
        else if (station == NodeType.Max3ds
            && !string.IsNullOrWhiteSpace(checkpoint.SceneBackupPath)
            && File.Exists(checkpoint.SceneBackupPath)
            && string.Equals(Path.GetExtension(checkpoint.SceneBackupPath), ".max", StringComparison.OrdinalIgnoreCase))
        {
            var maxPy = BuildMaxRestoreCheckpointScript(checkpoint.SceneBackupPath);
            var maxRes = await SendTcpCommandAsync(
                settings.MaxLivePort,
                new { cmd = "exec", code = maxPy },
                ct,
                timeoutMs: 60000).ConfigureAwait(false);
            if (!maxRes.Ok)
            {
                return new SceneCheckpointResult(false, checkpoint, maxRes.Output, $"Ошибка восстановления .max чекпоинта 3ds Max: {maxRes.Error}");
            }
            restoredSteps.Add($"Загружена .max сцена: {checkpoint.SceneBackupPath}");
        }
        else if (station == NodeType.Unreal
            && !string.IsNullOrWhiteSpace(checkpoint.SceneBackupPath)
            && File.Exists(checkpoint.SceneBackupPath)
            && string.Equals(Path.GetExtension(checkpoint.SceneBackupPath), ".json", StringComparison.OrdinalIgnoreCase))
        {
            var ueStateRaw = await File.ReadAllTextAsync(checkpoint.SceneBackupPath, Encoding.UTF8, ct).ConfigureAwait(false);
            using var ueDoc = JsonDocument.Parse(ueStateRaw);
            var levelPath = ueDoc.RootElement.TryGetProperty("levelPackage", out var lpEl) ? lpEl.GetString() : null;
            if (!string.IsNullOrWhiteSpace(levelPath))
            {
                var uePy = BuildUnrealRestoreCheckpointScript(levelPath);
                var ueRes = await SendTcpCommandAsync(
                    settings.UnrealLivePort,
                    new { cmd = "exec", code = uePy },
                    ct,
                    timeoutMs: 60000).ConfigureAwait(false);
                if (!ueRes.Ok)
                {
                    return new SceneCheckpointResult(false, checkpoint, ueRes.Output, $"Ошибка восстановления уровня UE5: {ueRes.Error}");
                }
                restoredSteps.Add($"Восстановлен уровень UE5: {levelPath}");
            }
        }
        else if (station == NodeType.Unity
            && !string.IsNullOrWhiteSpace(checkpoint.SnapshotPath)
            && File.Exists(checkpoint.SnapshotPath))
        {
            // Unity строго без exec: структурированный импорт FBX
            var importPayload = new Dictionary<string, object?>
            {
                ["action"] = "import_fbx_humanoid",
                ["fbxPath"] = checkpoint.SnapshotPath
            };
            var unityRes = await ExecuteUnityStructuredActionAsync(importPayload, settings, ct, timeoutMs: 90000).ConfigureAwait(false);
            if (!unityRes.Ok)
            {
                return new SceneCheckpointResult(false, checkpoint, unityRes.Output, $"Ошибка восстановления Unity FBX снимка: {unityRes.Error}");
            }
            restoredSteps.Add($"Импортирован FBX снимок Unity (без exec): {checkpoint.SnapshotPath}");
        }

        if (!string.IsNullOrWhiteSpace(checkpoint.MaterialsSpecPath)
            && File.Exists(checkpoint.MaterialsSpecPath)
            && station != NodeType.ModKit
            && checkpoint.Strategy is not "OfflineManifestAndFileSnapshot" and not "ModKitDiskSnapshot")
        {
            var matRes = await ApplyMaterialsSpecToStationAsync(
                station,
                settings,
                checkpoint.MaterialsSpecPath,
                texturesDir: null,
                materialsDir: null,
                sourceStationOverride: station,
                targetWorkflowOverride: null,
                autoConvertMaps: false,
                ct: ct,
                headlessContext: headlessContext,
                fallbackToBlenderIfUnavailable: false).ConfigureAwait(false);
            if (matRes.Ok)
            {
                restoredSteps.Add("Применены материалы из materials_spec.json.");
            }
        }

        if (manifest is not null && !string.IsNullOrWhiteSpace(checkpoint.ManifestSnapshotPath) && File.Exists(checkpoint.ManifestSnapshotPath))
        {
            var restoredManifest = PipelineManifest.LoadFromFile(checkpoint.ManifestSnapshotPath);
            manifest.FbxFilePath = restoredManifest.FbxFilePath;
            manifest.TexturesDir = restoredManifest.TexturesDir;
            manifest.MaterialSlots = restoredManifest.MaterialSlots;
            manifest.MaterialSpecsPath = restoredManifest.MaterialSpecsPath;
            manifest.CreativeContext = restoredManifest.CreativeContext;
            manifest.Provenance = restoredManifest.Provenance;
            if (!string.IsNullOrWhiteSpace(checkpoint.SnapshotPath) && File.Exists(checkpoint.SnapshotPath))
            {
                var targetFbx = string.IsNullOrWhiteSpace(manifest.FbxFilePath)
                    ? checkpoint.SnapshotPath
                    : manifest.FbxFilePath;
                if (!string.Equals(Path.GetFullPath(checkpoint.SnapshotPath), Path.GetFullPath(targetFbx), StringComparison.OrdinalIgnoreCase))
                {
                    var fbxDir = Path.GetDirectoryName(targetFbx);
                    if (!string.IsNullOrWhiteSpace(fbxDir))
                    {
                        Directory.CreateDirectory(fbxDir);
                    }
                    File.Copy(checkpoint.SnapshotPath, targetFbx, overwrite: true);
                }
            }
            restoredSteps.Add("Восстановлен state manifest.json из backup.");
        }
        else if (restoredSteps.Count == 0
            && !string.IsNullOrWhiteSpace(checkpoint.SnapshotPath)
            && File.Exists(checkpoint.SnapshotPath))
        {
            restoredSteps.Add($"Подтверждён локальный FBX снимок: {checkpoint.SnapshotPath}");
        }

        if (restoredSteps.Count == 0)
        {
            return new SceneCheckpointResult(
                false,
                checkpoint,
                string.Empty,
                $"Чекпоинт {checkpoint.CheckpointId} не содержит существующих файлов для восстановления ({checkpoint.Strategy}).");
        }

        var dataJson = JsonSerializer.Serialize(new { checkpoint, restoredSteps }, JsonOptions);
        return new SceneCheckpointResult(
            true,
            checkpoint,
            $"Восстановлен чекпоинт {checkpoint.CheckpointId} ({station}): {string.Join(" ", restoredSteps)}",
            string.Empty,
            dataJson);
    }

    public static IReadOnlyList<SceneCheckpointRecord> ListSceneCheckpoints(string checkpointDir)
    {
        if (string.IsNullOrWhiteSpace(checkpointDir) || !Directory.Exists(checkpointDir))
        {
            return [];
        }

        var results = new List<SceneCheckpointRecord>();
        foreach (var file in Directory.EnumerateFiles(checkpointDir, "checkpoint.json", SearchOption.AllDirectories))
        {
            try
            {
                var raw = File.ReadAllText(file, Encoding.UTF8);
                var rec = JsonSerializer.Deserialize<SceneCheckpointRecord>(raw, JsonOptions);
                if (rec is not null && !string.IsNullOrWhiteSpace(rec.CheckpointId))
                {
                    results.Add(rec);
                }
            }
            catch
            {
                // Пропускаем поврежденные файлы чекпоинтов
            }
        }

        return results
            .OrderByDescending(r => r.CreatedAtUtc, StringComparer.Ordinal)
            .ToArray();
    }

    private static int CopyLocalSnapshotArtifacts(
        string cpFolder,
        PipelineManifest? manifest,
        BlenderHeadlessContext? headlessContext,
        SceneCheckpointRecord record,
        List<string> notes)
    {
        var copied = 0;

        var fbxCandidate = !string.IsNullOrWhiteSpace(manifest?.FbxFilePath) && File.Exists(manifest.FbxFilePath)
            ? manifest.FbxFilePath
            : (!string.IsNullOrWhiteSpace(headlessContext?.SeedFbxPath) && File.Exists(headlessContext.SeedFbxPath)
                ? headlessContext.SeedFbxPath
                : null);

        if (!string.IsNullOrWhiteSpace(fbxCandidate))
        {
            var destFbx = Path.Combine(cpFolder, "scene_snapshot.fbx");
            File.Copy(fbxCandidate, destFbx, overwrite: true);
            record.SnapshotPath = destFbx;
            copied++;
            notes.Add($"Скопирован локальный FBX снимок: {destFbx}");
        }

        if (!string.IsNullOrWhiteSpace(headlessContext?.SceneBlendPath) && File.Exists(headlessContext.SceneBlendPath))
        {
            var destBlend = Path.Combine(cpFolder, "scene_backup.blend");
            File.Copy(headlessContext.SceneBlendPath, destBlend, overwrite: true);
            record.SceneBackupPath = destBlend;
            copied++;
            notes.Add($"Скопирован локальный .blend снимок: {destBlend}");
        }

        if (!string.IsNullOrWhiteSpace(manifest?.MaterialSpecsPath) && File.Exists(manifest.MaterialSpecsPath))
        {
            var destSpec = Path.Combine(cpFolder, "materials_spec.json");
            File.Copy(manifest.MaterialSpecsPath, destSpec, overwrite: true);
            record.MaterialsSpecPath = destSpec;
            copied++;
            notes.Add($"Скопирован materials_spec.json: {destSpec}");
        }

        return copied;
    }

    private static string GetDefaultCheckpointDirectory(AppSettings settings, PipelineManifest? manifest)
    {
        if (!string.IsNullOrWhiteSpace(manifest?.FbxFilePath))
        {
            var parent = Path.GetDirectoryName(manifest.FbxFilePath);
            if (!string.IsNullOrWhiteSpace(parent))
            {
                return Path.Combine(parent, "checkpoints");
            }
        }

        if (!string.IsNullOrWhiteSpace(settings.WorkspaceRoot))
        {
            return Path.Combine(settings.WorkspaceRoot, "Checkpoints");
        }

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Universal3DHub",
            "Checkpoints");
    }

    private static string BuildBlenderSaveCheckpointScript(string blendPath)
    {
        var pathLit = JsonSerializer.Serialize(Path.GetFullPath(blendPath));
        return $@"import os, bpy
dst = {pathLit}
os.makedirs(os.path.dirname(dst), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=dst, copy=True)
print('SAVED_BLEND:' + dst)
";
    }

    private static string BuildBlenderRestoreCheckpointScript(string blendPath)
    {
        var pathLit = JsonSerializer.Serialize(Path.GetFullPath(blendPath));
        return $@"import os, bpy
src = {pathLit}
if not os.path.exists(src):
    raise FileNotFoundError(src)
bpy.ops.wm.open_mainfile(filepath=src)
print('RESTORED_BLEND:' + src)
";
    }

    private static string BuildDazSaveCheckpointScript(string dufPath)
    {
        var pathLit = JsonSerializer.Serialize(Path.GetFullPath(dufPath).Replace('\\', '/'));
        return $@"var sPath = {pathLit};
var oIo = App.getAssetIOMgr();
var oFilter = oIo ? oIo.findFilter('DzSceneAssetFilter') : null;
if (!oFilter) {{ throw new Error('DzSceneAssetFilter not found'); }}
var oOpts = new DzFileIOSettings();
oOpts.setBoolValue('CompressOutput', false);
var oErr = oIo.doSaveWithOptions(oFilter, oOpts, false, sPath);
if (oErr && oErr.valueOf && oErr.valueOf() !== 0) {{ throw new Error('DAZ save error: ' + String(oErr)); }}
print('SAVED_DUF:' + sPath);
";
    }

    private static string BuildDazRestoreCheckpointScript(string dufPath)
    {
        var pathLit = JsonSerializer.Serialize(Path.GetFullPath(dufPath).Replace('\\', '/'));
        return $@"var sPath = {pathLit};
var oContentMgr = App.getContentMgr();
var bOk = oContentMgr.openFile(sPath, false);
if (!bOk) {{ throw new Error('Не удалось открыть DUF чекпоинт: ' + sPath); }}
print('RESTORED_DUF:' + sPath);
";
    }

    private static string BuildMaxSaveCheckpointScript(string maxPath)
    {
        var pathLit = JsonSerializer.Serialize(Path.GetFullPath(maxPath));
        return $@"import os, pymxs
dst = {pathLit}
os.makedirs(os.path.dirname(dst), exist_ok=True)
ok = pymxs.runtime.saveMaxFile(dst, clearNeedSaveFlag=False, useNewFile=False)
if not ok:
    raise RuntimeError('saveMaxFile returned False for ' + dst)
print('SAVED_MAX:' + dst)
";
    }

    private static string BuildMaxRestoreCheckpointScript(string maxPath)
    {
        var pathLit = JsonSerializer.Serialize(Path.GetFullPath(maxPath));
        return $@"import os, pymxs
src = {pathLit}
if not os.path.exists(src):
    raise FileNotFoundError(src)
with pymxs.undo(True, 'Universal3DHub Restore Checkpoint'):
    ok = pymxs.runtime.loadMaxFile(src, quiet=True)
    if not ok:
        raise RuntimeError('loadMaxFile returned False for ' + src)
print('RESTORED_MAX:' + src)
";
    }

    private static string BuildUnrealSaveCheckpointScript(string stateJsonPath)
    {
        var pathLit = JsonSerializer.Serialize(Path.GetFullPath(stateJsonPath));
        return $@"import json, os, unreal
dst = {pathLit}
os.makedirs(os.path.dirname(dst), exist_ok=True)
unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
sub = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
world = sub.get_editor_world() if sub else None
pkg = world.get_outermost().get_name() if world else ''
with open(dst, 'w', encoding='utf-8') as fh:
    json.dump({{'levelPackage': pkg}}, fh, ensure_ascii=False, indent=2)
print('SAVED_UE5:' + pkg)
";
    }

    private static string BuildUnrealRestoreCheckpointScript(string levelPackage)
    {
        var pkgLit = JsonSerializer.Serialize(levelPackage);
        return $@"import unreal
pkg = {pkgLit}
sub = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if sub and pkg:
    sub.load_level(pkg)
print('RESTORED_UE5:' + pkg)
";
    }

    private static string? GetOptionalString(IReadOnlyDictionary<string, object?> dict, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (dict.TryGetValue(key, out var val) && val is not null)
            {
                var str = val.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(str))
                {
                    return str;
                }
            }
        }
        return null;
    }

    private static PbrWorkflow? ParseWorkflowToken(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }
        if (raw.Contains("spec", StringComparison.OrdinalIgnoreCase) || raw.Contains("gloss", StringComparison.OrdinalIgnoreCase))
        {
            return PbrWorkflow.SpecGloss;
        }
        if (raw.Contains("metal", StringComparison.OrdinalIgnoreCase) || raw.Contains("rough", StringComparison.OrdinalIgnoreCase))
        {
            return PbrWorkflow.MetalRough;
        }
        return null;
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