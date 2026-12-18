# Пакет задачи T-123

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-123",
  "turn": "agent",
  "base": "9c086c4",
  "round": 23,
  "bounces": 0,
  "updated": "2026-12-18T06:14:00-08:00",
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
      "status": "done",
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
      "status": "done",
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
      "status": "awaiting_windows_verify",
      "files": [
        "Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs",
        "Universal3DHub/Universal3DHub.Tests/CrossStationExtendedTests.cs"
      ],
      "requirements": "Зарегистрировать новые agent_tool Фазы 2 в Копилоте и добавить полный набор юнит-тестов для материалов, чекпоинтов, VRAM-диспетчера, UCX/LOD и ModKit.",
      "acceptance": "pwsh tools/verify.ps1 STATUS: PASS (0 warnings, 0 errors, все тесты зелёные)"
    }
  ],
  "comment": "T-122 verified PASS (264/264). T-123 implemented in AiCopilotViewModel.cs and CrossStationExtendedTests.cs (Phase 2 agent_tool registration, VRAM dispatcher wiring, Zoi posture & unpack tools, and full Phase 2 regression suite); awaiting final Windows verification (verify.ps1)."
}
```


## Задача

# T-123 — Интеграция Фазы 2 в Копилот и регрессионные тесты

- **Цель:** Зарегистрировать в `AiCopilotViewModel` все новые кросс-станционные инструменты Фазы 2 (`T-110`–`T-122`), подключить `LocalAiService` в качестве VRAM-диспетчера `LiveBridgeService` и добавить полный набор регрессионных xUnit-тестов в `Universal3DHub/Universal3DHub.Tests/CrossStationExtendedTests.cs`.

## Что реализовано

1. **`Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs`:**
   - В конструкторе вызван `_liveBridge.AttachVramBudgetDispatcher(_localAiService)` для автоматического контроля VRAM (профиль 8–12 ГБ) при выполнении тяжёлых 3D-операций через живые мосты.
   - Обновлён инструмент `prepare_modkit_package`: добавлено чтение опциональных полей Zoi-метрик и дескриптора из JSON (`knownHeightCm`/`heightCm`, `knownUpperArmDownDeg`/`upperArmDownDeg`, `knownElbowForwardBendDeg`/`elbowForwardBendDeg`, `knownThighOutwardSplayDeg`/`thighOutwardSplayDeg`, `knownHeelOffsetCm`/`heelOffsetCm`, `knownMinZCm`/`minZCm`, `generateModDescriptor`, `modVersion`/`version`, `requireZoiHeightAndPoseCheck`) и вывод пути `mod_descriptor.json`.
   - Зарегистрированы новые `agent_tool`:
     - `unpack_modkit_package` / `unpack_modkit` — обратный разбор пакета inZOI ModKit (`ModKitAdapter.UnpackModKitAssetAsync`);
     - `extract_materials_spec`, `apply_materials_spec`, `convert_materials_spec`, `transfer_materials` / `transfer_materials_between_stations` — сквозной кросс-станционный пайплайн материалов (`materials_spec.json`, `OpenGL <-> DirectX`, `_ORM <-> _MaskMap`, `SpecGloss <-> MetalRough`);
     - `save_checkpoint` / `save_scene_checkpoint`, `restore_checkpoint` / `restore_scene_checkpoint`, `list_checkpoints` / `list_scene_checkpoints` — чекпоинты сцен и откат изменений;
     - `record_provenance`, `validate_provenance` — запись и валидация `AssetProvenance` в `manifest.json`;
     - `prepare_vram` / `prepare_vram_for_heavy_step`, `unload_vram` — явное управление выгрузкой LLM/VLM через `LocalAiService`.

2. **`Universal3DHub/Universal3DHub.Tests/CrossStationExtendedTests.cs`:**
   - Регрессионные тесты Фазы 2 (`TexturePipelineService` normal Y-flip / `_ORM` <-> `_MaskMap` / `ConvertMaterialsSpecForStation`, `AssetProvenance`, `SaveSceneCheckpointAsync` / `ListSceneCheckpoints` / `RestoreSceneCheckpointAsync`, `LocalAiService` VRAM dispatcher + дедупликация, `CommandHeartbeatPolicy` + `TryParseStreamProgressFrame`, `ModKitAdapter` Zoi 165–175 см / A-pose / `heelOffsetCm` / `mod_descriptor.json` / `UnpackModKitAssetAsync`, e2e-роутинг `AiCopilotViewModel` для инструментов Фазы 2 и контрактная проверка скриптов всех 6 станций, включая запрет `exec` в `UnityLiveBridge.cs`).



## Исходники


### `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs` (4281 строк)

```csharp
using System.Collections.ObjectModel;
using System.Globalization;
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
    private readonly GenerativeTextureService _generativeTexture;
    private readonly BoneMappingService _boneMappingService;
    private readonly AnimationSolverService _animationSolver;
    private readonly ModKitAdapter _modKitAdapter;
    private readonly UnrealAdapter _unrealAdapter;
    private readonly UnityAdapter _unityAdapter;
    private readonly Action<string> _appendMainLog;
    private readonly Action<string> _reportCliError;
    private readonly Action? _yieldFocusTo3D;

    private static readonly JsonSerializerOptions BioSolverJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private CopilotContext _selectedContext = CopilotContext.DAZ;
    private CopilotContext _transitionTargetContext = CopilotContext.Blender;
    private string _inputText = string.Empty;
    private bool _isSending;
    private bool _isAgentLoopEnabled = true;
    private string? _latestSceneSnapshotJson;
    private string? _pendingScreenshotBase64;
    private BitmapSource? _pendingScreenshotThumbnail;
    private string _pendingScreenshotTitle = string.Empty;
    private WindowCaptureResult? _pendingAgentQaCapture;
    private string _docsStatusText = string.Empty;
    private string _bridgeStatusSummary = "Мосты не проверены";
    private bool _blenderOnline;
    private bool _maxOnline;
    private bool _dazWatchOnline;
    private bool _unrealOnline;
    private bool _unityOnline;
    private string _lastCopilotError = string.Empty;
    private string _floatingAgentStepStatus = "Готов • DAZ";
    private string _latestAgentOutputText = string.Empty;
    private readonly List<AgentHandoffNote> _sessionHandoffs = [];
    private CancellationTokenSource? _chatCts;

    private sealed record AgentToolRequest(string Tool, string Query, string Code, string RawJson);

    public AiCopilotViewModel(
        Func<AppSettings> getSettings,
        Func<PipelineManifest?> getActiveManifest,
        Func<string?> getActiveManifestPath,
        Func<DraftAssetSnapshot> getDraftAssetInfo,
        LocalAiService localAiService,
        IProcessRunner processRunner,
        Action<string> appendMainLog,
        Action<string> reportCliError,
        Action? yieldFocusTo3D = null,
        GenerativeTextureService? generativeTextureService = null)
    {
        _getSettings = getSettings;
        _getActiveManifest = getActiveManifest;
        _getActiveManifestPath = getActiveManifestPath;
        _getDraftAssetInfo = getDraftAssetInfo;
        _localAiService = localAiService;
        _contextLoader = new ContextLoaderService();
        _windowCapture = new WindowCaptureService();
        _liveBridge = new LiveBridgeService(processRunner);
        _liveBridge.AttachVramBudgetDispatcher(_localAiService);
        _texturePipeline = new TexturePipelineService();
        _generativeTexture = generativeTextureService ?? new GenerativeTextureService();
        _boneMappingService = new BoneMappingService();
        _animationSolver = new AnimationSolverService(_boneMappingService);
        _modKitAdapter = new ModKitAdapter();
        _unrealAdapter = new UnrealAdapter(_texturePipeline, _liveBridge);
        _unityAdapter = new UnityAdapter(_texturePipeline, _liveBridge);
        _appendMainLog = appendMainLog;
        _reportCliError = reportCliError;
        _yieldFocusTo3D = yieldFocusTo3D;

        ReloadDocs();

        SendMessageCommand = new AsyncRelayCommand(SendMessageAsync, () => !IsSending && (!string.IsNullOrWhiteSpace(InputText) || HasPendingScreenshot));
        StopGenerationCommand = new RelayCommand(() => _chatCts?.Cancel(), () => IsSending);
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
            LatestAgentOutputText = string.Empty;
            FloatingAgentStepStatus = $"Готов • {ActiveStationShortName}";
            SaveCopilotHistorySafe();
        }, () => Messages.Count > 0 && !IsSending);
        UnloadVramCommand = new AsyncRelayCommand(UnloadVramAsync, () => !IsSending);

        LoadCopilotHistorySafe();
        if (Messages.Count == 0)
        {
            Messages.Add(new CopilotChatMessage
            {
                Role = "assistant",
                Context = CopilotContext.DAZ,
                RawText = "Готов к работе! В каждый момент активен 1 профильный Агент-Помощник (DAZ 3D / Blender 4.2–5.2 / 3ds Max / ModKit / Unreal UE5 / Unity) с общей памятью проекта (CreativeContext).\n" +
                          "• Переключайте станцию сверху или используйте «Передать →», чтобы Universal 3D Hub отключил предыдущую станцию (экономия 8 ГБ VRAM), перенёс FBX/текстуры и передал эстафету.\n" +
                          "• Скриншот активного окна: F9 (или Ctrl+Shift+F9).",
                Segments =
                [
                    new CopilotSegment
                    {
                        Text = "Готов к работе! В каждый момент активен 1 профильный Агент-Помощник (DAZ 3D / Blender 4.2–5.2 / 3ds Max / ModKit / Unreal UE5 / Unity) с общей памятью проекта (CreativeContext).\n" +
                               "• Переключайте станцию сверху или используйте «Передать →», чтобы Universal 3D Hub отключил предыдущую станцию (экономия 8 ГБ VRAM), перенёс FBX/текстуры и передал эстафету.\n" +
                               "• Скриншот активного окна: F9 (или Ctrl+Shift+F9)."
                    }
                ]
            });
        }

        _latestAgentOutputText = Messages.LastOrDefault(m => !m.IsUser)?.RawText ?? string.Empty;
        _floatingAgentStepStatus = $"Готов • {ActiveStationShortName}";
    }

    public ObservableCollection<CopilotChatMessage> Messages { get; } = [];

    public IReadOnlyList<CopilotContext> AvailableContexts { get; } = Enum.GetValues<CopilotContext>();

    public IReadOnlyList<CopilotContext> AvailableTransitionTargets { get; } =
    [
        CopilotContext.DAZ,
        CopilotContext.Blender,
        CopilotContext.Max3ds,
        CopilotContext.ModKit,
        CopilotContext.Unreal,
        CopilotContext.Unity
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
    public bool IsUnrealActive => SelectedContext == CopilotContext.Unreal;
    public bool IsUnityActive => SelectedContext == CopilotContext.Unity;
    public bool IsGeneralActive => SelectedContext == CopilotContext.General;

    public string ActiveStationShortName => GetShortStationName(SelectedContext);

    public string ActiveAgentStatusText
    {
        get
        {
            var stations = new[]
            {
                CopilotContext.DAZ,
                CopilotContext.Blender,
                CopilotContext.Max3ds,
                CopilotContext.ModKit,
                CopilotContext.Unreal,
                CopilotContext.Unity
            };
            var activeLabel = GetShortStationName(SelectedContext);
            var idle = stations.Where(s => s != SelectedContext).Select(GetShortStationName);
            return $"Активен: {activeLabel} | Отключены: {string.Join(", ", idle)}";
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

    public string FloatingAgentStepStatus
    {
        get => _floatingAgentStepStatus;
        private set => SetProperty(ref _floatingAgentStepStatus, value);
    }

    public string LatestAgentOutputText
    {
        get => _latestAgentOutputText;
        private set
        {
            if (SetProperty(ref _latestAgentOutputText, value))
            {
                OnPropertyChanged(nameof(HasLatestAgentOutput));
            }
        }
    }

    public bool HasLatestAgentOutput => !string.IsNullOrWhiteSpace(_latestAgentOutputText);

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

    public bool UnrealOnline
    {
        get => _unrealOnline;
        private set => SetProperty(ref _unrealOnline, value);
    }

    public bool UnityOnline
    {
        get => _unityOnline;
        private set => SetProperty(ref _unityOnline, value);
    }

    public string LastCopilotError
    {
        get => _lastCopilotError;
        private set => SetProperty(ref _lastCopilotError, value);
    }

    public AsyncRelayCommand SendMessageCommand { get; }
    public RelayCommand StopGenerationCommand { get; }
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
        OnPropertyChanged(nameof(IsUnrealActive));
        OnPropertyChanged(nameof(IsUnityActive));
        OnPropertyChanged(nameof(IsGeneralActive));
        OnPropertyChanged(nameof(ActiveStationShortName));
        OnPropertyChanged(nameof(ActiveAgentStatusText));

        TransitionTargetContext = SuggestNextStation(nextStation);
        if (!IsSending)
        {
            FloatingAgentStepStatus = $"Готов • {ActiveStationShortName}";
        }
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
            manifest.CreativeContext ??= new CreativeContextState();
            manifest.CreativeContext.StationWorkLog.Add($"[{note.Timestamp}] {note.FromAgent}: {TruncateOneLine(summary, 180)}");
            if (manifest.CreativeContext.StationWorkLog.Count > 20)
            {
                manifest.CreativeContext.StationWorkLog.RemoveAt(0);
            }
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
        CopilotContext.Blender => CopilotContext.Unreal,
        CopilotContext.Max3ds => CopilotContext.Unreal,
        CopilotContext.Unreal => CopilotContext.ModKit,
        CopilotContext.Unity => CopilotContext.Blender,
        CopilotContext.ModKit => CopilotContext.Blender,
        _ => CopilotContext.DAZ
    };

    private static string GetShortStationName(CopilotContext ctx) => ctx switch
    {
        CopilotContext.DAZ => "DAZ 3D",
        CopilotContext.Blender => "Blender",
        CopilotContext.Max3ds => "3ds Max",
        CopilotContext.ModKit => "inZOI ModKit",
        CopilotContext.Unreal => "Unreal UE5",
        CopilotContext.Unity => "Unity",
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
                return await _liveBridge.InspectBlenderSceneAsync(
                    settings,
                    ct,
                    headlessContext: BuildBlenderHeadlessContext(settings));
            case CopilotContext.Max3ds:
                return await _liveBridge.InspectMaxSceneAsync(settings, ct);
            case CopilotContext.Unreal:
                return await _liveBridge.InspectUnrealSceneAsync(settings, ct);
            case CopilotContext.Unity:
            {
                var draft = _getDraftAssetInfo();
                return await _liveBridge.InspectUnityWorkspaceOrLiveAsync(
                    settings,
                    _getActiveManifest(),
                    draft.SourceFbxPath,
                    draft.TexturesDir,
                    draft.AssetName,
                    ct);
            }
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
                var summary = $"Мосты: Blender={(status.BlenderOnline ? "ON" : "OFF")}, Max={(status.MaxOnline ? "ON" : "OFF")}, UE5={(status.UnrealOnline ? "ON" : "OFF")}, Unity={(status.UnityOnline ? "ON" : "OFF")}, DAZ={(status.DazWatchOnline ? "Watch" : "Queue")}.\n{qa.Output}";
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
                var exportAction = to switch
                {
                    CopilotContext.Unity => "export_unity_fbx",
                    CopilotContext.Unreal => "export_ue5_fbx",
                    _ => "export_modkit_fbx"
                };
                var expRes = await _liveBridge.ExecuteBlenderStructuredActionAsync(
                    new Dictionary<string, object?> { ["action"] = exportAction, ["path"] = workingFbx },
                    settings,
                    ct,
                    headlessContext: BuildBlenderHeadlessContext(settings));
                logLines.Add(expRes.Ok
                    ? $"[Hub/Export Blender ({exportAction})] {expRes.Output}"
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

        // 3. Проверка FBX и контракта
        var qa = await _liveBridge.InspectModKitWorkspaceAsync(
            settings,
            ctx.Manifest,
            workingFbx,
            ctx.Manifest.TexturesDir,
            ctx.Manifest.AssetName,
            ct);
        logLines.Add($"[Hub Validate] {qa.Output}");

        // 4. Перенос в целевую станцию (ModKit / Unreal / Unity / Blender / 3ds Max)
        if (to == CopilotContext.ModKit && File.Exists(workingFbx))
        {
            var mkRes = await _modKitAdapter.ImportFromWorkspaceAsync(ctx, StepExecutionMode.Auto, ct);
            logLines.Add(mkRes.Success
                ? $"[Hub -> ModKit] {mkRes.Message}"
                : $"[Hub -> ModKit ERR] {mkRes.Message}");
        }
        else if (to == CopilotContext.Unreal && File.Exists(workingFbx))
        {
            var ueRes = await _unrealAdapter.ImportFromWorkspaceAsync(ctx, StepExecutionMode.Auto, ct);
            logLines.Add(ueRes.Success
                ? $"[Hub -> Unreal UE5] {ueRes.Message}"
                : $"[Hub -> Unreal UE5 ERR] {ueRes.Message}");
        }
        else if (to == CopilotContext.Unity && File.Exists(workingFbx))
        {
            var unityRes = await _unityAdapter.ImportFromWorkspaceAsync(ctx, StepExecutionMode.Auto, ct);
            logLines.Add(unityRes.Success
                ? $"[Hub -> Unity] {unityRes.Message}"
                : $"[Hub -> Unity ERR] {unityRes.Message}");
        }
        else if (to == CopilotContext.Blender && File.Exists(workingFbx))
        {
            var ping = await _liveBridge.CheckStatusesAsync(settings, ct);
            if (ping.BlenderOnline)
            {
                var impRes = await _liveBridge.ExecuteBlenderStructuredActionAsync(
                    new Dictionary<string, object?> { ["action"] = "import_fbx", ["path"] = workingFbx },
                    settings,
                    ct,
                    headlessContext: BuildBlenderHeadlessContext(settings));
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

        if (ctx.Manifest.CreativeContext is not null && to is CopilotContext.ModKit or CopilotContext.Unreal or CopilotContext.Unity)
        {
            ctx.Manifest.CreativeContext.TargetEngineProfile = to switch
            {
                CopilotContext.Unreal => "Ue5Mannequin",
                CopilotContext.Unity => "UnityHumanoid",
                _ => "InzoiBase"
            };
            PersistManifestSafe(ctx.Manifest);
        }

        // 5. Отключаем старого агента, записываем эстафету и подключаем нового агента
        var handoffSummary = $"{reason}. {qa.Output}";
        SwitchActiveAgentStation(to, recordHandoffIfWorked: true, explicitHandoffSummary: handoffSummary);

        // 6. Снимаем свежий снимок новой станции (если она живая или ModKit/Unity)
        var inspectNew = await InspectStationInternalAsync(to, settings, ct);
        if (inspectNew.Ok)
        {
            _latestSceneSnapshotJson = inspectNew.DataJson;
            if (!string.IsNullOrWhiteSpace(inspectNew.DataJson))
            {
                UpdateCreativeContextFromObservation(to, inspectNew.DataJson);
            }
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
        SaveCopilotHistorySafe();
        IsSending = true;
        _chatCts = new CancellationTokenSource();

        try
        {
            var settings = _getSettings();
            var stationShort = GetShortStationName(activeStation);
            FloatingAgentStepStatus = $"Запрос • {stationShort}";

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

                var streamMsg = new CopilotChatMessage
                {
                    Role = "assistant",
                    Context = activeStation,
                    RawText = "Генерация ответа...",
                    Segments = [new CopilotSegment { Text = "Генерация ответа..." }]
                };
                Messages.Add(streamMsg);
                FloatingAgentStepStatus = $"Генерация • {stationShort}";

                var lastUiUpdate = DateTime.UtcNow;
                var rawReply = await _localAiService.StreamCopilotChatAsync(
                    Messages.Take(Messages.Count - 1).ToList(),
                    systemPrompt,
                    settings,
                    accumulated =>
                    {
                        var now = DateTime.UtcNow;
                        if ((now - lastUiUpdate).TotalMilliseconds < 75) return;
                        lastUiUpdate = now;
                        var preview = LocalAiService.StripThinkBlocks(accumulated);
                        if (string.IsNullOrWhiteSpace(preview)) preview = "Модель размышляет...";
                        RunOnUiThread(() =>
                        {
                            streamMsg.RawText = preview;
                            streamMsg.Segments = [new CopilotSegment { Text = preview }];
                            LatestAgentOutputText = preview;
                        });
                    },
                    _chatCts.Token,
                    activeContext: activeStation,
                    modelOverride: ResolveCopilotModelOverride(settings));

                var reply = LocalAiService.StripThinkBlocks(rawReply);
                streamMsg.RawText = reply;
                streamMsg.Segments = ParseMessageSegments(reply, activeStation);
                LatestAgentOutputText = reply;
                FloatingAgentStepStatus = $"Готово • {stationShort}";
                LastCopilotError = string.Empty;
                SaveCopilotHistorySafe();
                return;
            }

            await RunAgentLoopAsync(activeStation, settings, _chatCts.Token);
            SaveCopilotHistorySafe();
        }
        catch (OperationCanceledException)
        {
            _appendMainLog("[Copilot] Генерация остановлена пользователем.");
            FloatingAgentStepStatus = $"Остановлено • {GetShortStationName(SelectedContext)}";
            AddSystemNote("Генерация ответа остановлена пользователем.", SelectedContext);
            SaveCopilotHistorySafe();
        }
        catch (Exception ex)
        {
            var errMsg = $"Ошибка LocalAI в чате копилота: {ex.Message}";
            LastCopilotError = ex.ToString();
            _reportCliError(errMsg);
            _appendMainLog($"[Copilot ERR] {errMsg}");
            FloatingAgentStepStatus = $"Ошибка • {GetShortStationName(SelectedContext)}";
            AddSystemNote(errMsg, SelectedContext);
        }
        finally
        {
            _chatCts?.Dispose();
            _chatCts = null;
            IsSending = false;
        }
    }

    private static string? ResolveCopilotModelOverride(AppSettings settings) =>
        settings.UseAgentOrchestratorFastForCopilot &&
        settings.LocalAiBaseUrl.Contains(":5055", StringComparison.OrdinalIgnoreCase)
            ? "agent-orchestrator-fast"
            : null;

    private IReadOnlyList<AgentHandoffNote> GetCombinedHandoffs()
    {
        var manifest = _getActiveManifest();
        return manifest is { HandoffHistory.Count: > 0 } ? manifest.HandoffHistory : _sessionHandoffs;
    }

    private async Task RunAgentLoopAsync(CopilotContext station, AppSettings settings, CancellationToken ct)
    {
        var maxIterations = AppSettings.NormalizeCopilotAgentSteps(settings.MaxCopilotAgentSteps);
        var conversation = Messages.ToList();
        var originalUserPrompt = conversation.LastOrDefault(m => m.IsUser)?.RawText ?? string.Empty;
        var modelOverride = ResolveCopilotModelOverride(settings);
        string? lastToolSignature = null;
        var consecutiveToolCount = 0;

        var stationLabel = GetShortStationName(station);
        var lastCompletedStep = 0;

        for (var step = 1; step <= maxIterations; step++)
        {
            ct.ThrowIfCancellationRequested();
            lastCompletedStep = step;
            FloatingAgentStepStatus = $"Шаг {step}/{maxIterations} • {stationLabel} (анализ...)";

            var systemPrompt = _contextLoader.BuildCopilotSystemPrompt(
                station,
                _getActiveManifest(),
                settings,
                isAgentLoopEnabled: true,
                latestSceneSnapshot: _latestSceneSnapshotJson,
                latestUserPrompt: originalUserPrompt,
                handoffs: GetCombinedHandoffs());

            var assistantMsg = new CopilotChatMessage
            {
                Role = "assistant",
                Context = station,
                RawText = $"[Шаг {step}/{maxIterations}] Анализ и подготовка...",
                Segments = [new CopilotSegment { Text = $"[Шаг {step}/{maxIterations}] Анализ и подготовка..." }]
            };
            Messages.Add(assistantMsg);
            if (string.IsNullOrWhiteSpace(LatestAgentOutputText))
            {
                LatestAgentOutputText = assistantMsg.RawText;
            }

            var lastUiUpdate = DateTime.UtcNow;
            var rawReply = await _localAiService.StreamCopilotChatAsync(
                conversation,
                systemPrompt,
                settings,
                accumulated =>
                {
                    var now = DateTime.UtcNow;
                    if ((now - lastUiUpdate).TotalMilliseconds < 75) return;
                    lastUiUpdate = now;
                    var stripped = LocalAiService.StripThinkBlocks(accumulated);
                    var hasContent = !string.IsNullOrWhiteSpace(stripped);
                    var preview = hasContent ? stripped : $"[Шаг {step}/{maxIterations}] Модель размышляет...";
                    RunOnUiThread(() =>
                    {
                        assistantMsg.RawText = preview;
                        assistantMsg.Segments = [new CopilotSegment { Text = preview }];
                        FloatingAgentStepStatus = hasContent
                            ? $"Шаг {step}/{maxIterations} • {stationLabel} (ответ ИИ...)"
                            : $"Шаг {step}/{maxIterations} • {stationLabel} (размышляет...)";
                        if (hasContent)
                        {
                            LatestAgentOutputText = stripped;
                        }
                    });
                },
                ct,
                activeContext: station,
                modelOverride: modelOverride);

            var reply = LocalAiService.StripThinkBlocks(rawReply);
            var toolReq = TryParseAgentToolRequest(reply);
            var segments = ParseMessageSegments(reply, station);

            if (toolReq is not null && !string.IsNullOrWhiteSpace(toolReq.Code) && !segments.Any(s => s.IsCode))
            {
                var (lang, targetNode) = toolReq.Tool.Trim().ToLowerInvariant() switch
                {
                    "exec_blender" => ("python", NodeType.Blender),
                    "exec_max" => ("pymxs", NodeType.Max3ds),
                    "exec_ue5" => ("ue5", NodeType.Unreal),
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

            assistantMsg.RawText = reply;
            assistantMsg.Segments = segments;
            conversation.Add(assistantMsg);
            LastCopilotError = string.Empty;
            if (!string.IsNullOrWhiteSpace(reply))
            {
                LatestAgentOutputText = reply;
            }

            if (toolReq is not null)
            {
                var loopCheck = EvaluateConsecutiveToolCall(toolReq.Tool, toolReq.RawJson, lastToolSignature, consecutiveToolCount);
                lastToolSignature = loopCheck.Signature;
                consecutiveToolCount = loopCheck.RepeatCount;

                if (loopCheck.IsDuplicateLoop)
                {
                    if (loopCheck.ShouldBreakLoop)
                    {
                        FloatingAgentStepStatus = $"Остановлено • {stationLabel} ({step}/{maxIterations})";
                        AddSystemNote($"[Агент {stationLabel} {step}/{maxIterations}] Цикл остановлен: повторный вызов '{toolReq.Tool}' с теми же параметрами.", station);
                        return;
                    }

                    AddSystemNote($"[Агент {stationLabel} {step}/{maxIterations}] Предотвращён повтор вызова '{toolReq.Tool}'.", station);
                    var loopHint = $"[СТОП-ПЕТЛЯ Шаг {step}/{maxIterations}] Инструмент '{toolReq.Tool}' с теми же параметрами вызван повторно подряд и пропущен. Используй уже полученный результат: вызови другой инструмент/параметры или сформируй финальный ответ пользователю.";
                    conversation.Add(new CopilotChatMessage
                    {
                        Role = "user",
                        Context = station,
                        RawText = loopHint,
                        Segments = [new CopilotSegment { Text = loopHint }]
                    });
                    continue;
                }

                _pendingAgentQaCapture = null;
                var msgCountBeforeTool = Messages.Count;
                var (observation, shouldStopLoop) = await ExecuteAgentToolAsync(station, toolReq, step, maxIterations, settings, assistantMsg);
                if (Messages.Count == msgCountBeforeTool && !string.IsNullOrWhiteSpace(observation))
                {
                    LatestAgentOutputText = TruncateForContext(observation, 1800);
                }

                if (shouldStopLoop)
                {
                    _pendingAgentQaCapture = null;
                    break;
                }

                var qaCapture = _pendingAgentQaCapture;
                _pendingAgentQaCapture = null;
                conversation.Add(new CopilotChatMessage
                {
                    Role = "user",
                    Context = station,
                    RawText = observation,
                    ScreenshotBase64 = qaCapture?.Base64Png,
                    ScreenshotThumbnail = qaCapture?.Thumbnail,
                    CapturedWindowTitle = qaCapture?.WindowTitle,
                    Segments = [new CopilotSegment { Text = observation }]
                });
                continue;
            }

            lastToolSignature = null;
            consecutiveToolCount = 0;

            // Если модель в авто-цикле сразу выдала блок кода (DAZ / Blender / 3ds Max / UE5), выполняем его с Undo
            var expectedToolNode = station switch
            {
                CopilotContext.DAZ => NodeType.DAZ,
                CopilotContext.Blender => NodeType.Blender,
                CopilotContext.Max3ds => NodeType.Max3ds,
                CopilotContext.Unreal => NodeType.Unreal,
                _ => (NodeType?)null
            };

            var autoBlock = expectedToolNode is null
                ? null
                : segments.Select(s => s.CodeBlock).FirstOrDefault(b => b is not null && b.TargetTool == expectedToolNode.Value);

            if (autoBlock is null)
            {
                break;
            }

            FloatingAgentStepStatus = $"Шаг {step}/{maxIterations} • {stationLabel} → выполнение кода";
            await ExecuteCodeBlockAsync(autoBlock);
            if (!string.IsNullOrWhiteSpace(autoBlock.ExecutionOutput))
            {
                LatestAgentOutputText = autoBlock.ExecutionOutput;
            }
            if (autoBlock.ExecutionSucceeded)
            {
                break;
            }

            var fixPrompt = $"[Агент {stationLabel} Шаг {step}/{maxIterations}] Скрипт завершился с ошибкой:\n{autoBlock.ExecutionOutput}\nИсправь код и попробуй снова.";
            conversation.Add(new CopilotChatMessage
            {
                Role = "user",
                Context = station,
                RawText = fixPrompt,
                Segments = [new CopilotSegment { Text = fixPrompt }]
            });
        }

        FloatingAgentStepStatus = lastCompletedStep > 0
            ? $"Готово • {GetShortStationName(SelectedContext)} (шаг {lastCompletedStep}/{maxIterations})"
            : $"Готово • {GetShortStationName(SelectedContext)}";
    }

    private static string GetDefaultCopilotHistoryPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "Universal3DHub", "copilot_history.json");
    }

    private void LoadCopilotHistorySafe()
    {
        try
        {
            var path = GetDefaultCopilotHistoryPath();
            if (!File.Exists(path)) return;
            var json = File.ReadAllText(path);
            var saved = JsonSerializer.Deserialize<List<PersistedCopilotMessage>>(json);
            if (saved is null || saved.Count == 0) return;

            foreach (var item in saved.TakeLast(30))
            {
                var segments = item.Role.Equals("user", StringComparison.OrdinalIgnoreCase)
                    ? [new CopilotSegment { Text = item.RawText }]
                    : ParseMessageSegments(item.RawText, item.Context);

                Messages.Add(new CopilotChatMessage
                {
                    Role = item.Role,
                    RawText = item.RawText,
                    Context = item.Context,
                    Timestamp = item.Timestamp,
                    Segments = segments
                });
            }
        }
        catch
        {
            // Игнорируем поврежденный кэш истории
        }
    }

    private void SaveCopilotHistorySafe()
    {
        try
        {
            var snapshot = Messages
                .TakeLast(40)
                .Select(m => new PersistedCopilotMessage(m.Role, m.RawText, m.Context, m.Timestamp))
                .ToList();
            var json = JsonSerializer.Serialize(snapshot, new JsonSerializerOptions { WriteIndented = true });

            var defaultPath = GetDefaultCopilotHistoryPath();
            var dir = Path.GetDirectoryName(defaultPath);
            if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(defaultPath, json);

            var manifestPath = _getActiveManifestPath();
            var jobDir = string.IsNullOrWhiteSpace(manifestPath) ? null : Path.GetDirectoryName(manifestPath);
            if (!string.IsNullOrWhiteSpace(jobDir) && Directory.Exists(jobDir))
            {
                File.WriteAllText(Path.Combine(jobDir, "copilot_history.json"), json);
            }
        }
        catch
        {
            // Не прерываем чат из-за ошибки записи кэша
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
        FloatingAgentStepStatus = $"Шаг {step}/{maxSteps} • {stationLabel} → {toolLower}";

        if (toolLower == "inspect_scene")
        {
            _appendMainLog($"[Агент {stationLabel} {step}/{maxSteps}] Инспекция сцены / проекта...");
            var res = await InspectStationInternalAsync(station, settings, CancellationToken.None);
            if (res.Ok)
            {
                _latestSceneSnapshotJson = res.DataJson;
                if (!string.IsNullOrWhiteSpace(res.DataJson))
                {
                    UpdateCreativeContextFromObservation(station, res.DataJson);
                }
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
                return ($"[ОШИБКА request_hub_handoff]: Неизвестная целевая станция '{toRaw}'. Доступны: DAZ, Blender, Max3ds, ModKit, Unreal, Unity.", false);
            }

            var report = await ExecuteHubTransitionInternalAsync(station, targetContext, reason, CancellationToken.None);
            AddSystemNote(report, targetContext);
            return (report, true);
        }

        if (toolLower is "capture_qa_views" or "render_qa_check")
        {
            var effectiveStation = station;
            string? target = null;
            string? focus = null;
            string? outputDirOverride = null;
            var prefix = "qa";
            var fallbackToBlender = true;
            IReadOnlyList<string>? views = null;
            try
            {
                using var doc = JsonDocument.Parse(req.RawJson);
                var root = doc.RootElement;
                if (root.TryGetProperty("station", out var sProp) && sProp.ValueKind == JsonValueKind.String)
                {
                    var sRaw = sProp.GetString();
                    if (!string.IsNullOrWhiteSpace(sRaw) && TryParseTargetContext(sRaw, out var parsedStation))
                    {
                        effectiveStation = parsedStation;
                    }
                }
                if (root.TryGetProperty("target", out var tProp) && tProp.ValueKind == JsonValueKind.String) target = tProp.GetString();
                if (root.TryGetProperty("focus", out var fProp) && fProp.ValueKind == JsonValueKind.String) focus = fProp.GetString();
                if (root.TryGetProperty("outputDir", out var oProp) && oProp.ValueKind == JsonValueKind.String) outputDirOverride = oProp.GetString();
                if (root.TryGetProperty("prefix", out var pProp) && pProp.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(pProp.GetString()))
                {
                    prefix = pProp.GetString()!.Trim();
                }
                if (root.TryGetProperty("fallbackToBlender", out var fbProp) && fbProp.ValueKind is JsonValueKind.True or JsonValueKind.False)
                {
                    fallbackToBlender = fbProp.GetBoolean();
                }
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

            var targetNode = MapContextToNodeType(effectiveStation);
            if (targetNode is null)
            {
                return ($"[ОШИБКА {toolLower}]: Укажите конкретную станцию (DAZ, Blender, Max3ds, ModKit, Unreal, Unity).", false);
            }

            var effectiveLabel = GetShortStationName(effectiveStation);
            var qaDir = string.IsNullOrWhiteSpace(outputDirOverride)
                ? ResolveQaViewsOutputDir(settings, _getActiveManifest())
                : outputDirOverride.Trim();
            Directory.CreateDirectory(qaDir);
            _appendMainLog($"[{effectiveLabel} Agent {step}/{maxSteps}] Авто-рендер QA ракурсов ({toolLower}) в {qaDir}...");

            var res = await _liveBridge.CaptureStationQaViewsAsync(
                targetNode.Value,
                settings,
                qaDir,
                target,
                views,
                prefix,
                CancellationToken.None,
                headlessContext: BuildBlenderHeadlessContext(settings),
                fallbackToBlenderIfUnavailable: fallbackToBlender);

            if (!res.Ok)
            {
                LastCopilotError = $"[{effectiveLabel} Agent/{toolLower}] {res.Error}";
                _reportCliError(LastCopilotError);
                AddSystemNote($"[{effectiveLabel} Agent {step}/{maxSteps}] Ошибка QA-рендера: {res.Error}", effectiveStation);
                return ($"[ОШИБКА {toolLower}]: {res.Error}", false);
            }

            var capturedViews = LiveBridgeService.ParseQaCaptureViews(res.DataJson);
            if (capturedViews.Count == 0)
            {
                capturedViews = LiveBridgeService.BuildExpectedQaViewPaths(qaDir, prefix: prefix, views: views)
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
                    _appendMainLog($"[{effectiveLabel} QA WARN] Не удалось склеить коллаж: {ex.Message}");
                }
            }

            _pendingAgentQaCapture = collage;
            var attachedText = collage is not null ? " + коллаж прикреплён для VLM" : string.Empty;
            AddSystemNote($"[{effectiveLabel} Agent {step}/{maxSteps}] {res.Output}{attachedText}", effectiveStation);
            var prompt = BuildQaVlmObservationPrompt(effectiveStation, target, focus, capturedViews, collage is not null);
            return (prompt, false);
        }

        if (toolLower == "validate_scene_qa")
        {
            var effectiveStation = station;
            string? target = null;
            string? assetPath = null;
            var floorZ = 0.0;
            var fallbackToBlender = true;
            try
            {
                using var doc = JsonDocument.Parse(req.RawJson);
                var root = doc.RootElement;
                if (root.TryGetProperty("station", out var sProp) && sProp.ValueKind == JsonValueKind.String)
                {
                    var sRaw = sProp.GetString();
                    if (!string.IsNullOrWhiteSpace(sRaw) && TryParseTargetContext(sRaw, out var parsedStation))
                    {
                        effectiveStation = parsedStation;
                    }
                }
                if (root.TryGetProperty("target", out var tProp) && tProp.ValueKind == JsonValueKind.String) target = tProp.GetString();
                if (root.TryGetProperty("assetPath", out var aProp) && aProp.ValueKind == JsonValueKind.String) assetPath = aProp.GetString();
                if (root.TryGetProperty("floorZ", out var fProp) && fProp.TryGetDouble(out var parsedFloor)) floorZ = parsedFloor;
                if (root.TryGetProperty("fallbackToBlender", out var fbProp) && fbProp.ValueKind is JsonValueKind.True or JsonValueKind.False)
                {
                    fallbackToBlender = fbProp.GetBoolean();
                }
            }
            catch
            {
                // Необязательные параметры validate_scene_qa
            }

            var targetNode = MapContextToNodeType(effectiveStation);
            if (targetNode is null)
            {
                return ($"[ОШИБКА validate_scene_qa]: Укажите конкретную станцию (DAZ, Blender, Max3ds, ModKit, Unreal, Unity).", false);
            }

            var effectiveLabel = GetShortStationName(effectiveStation);
            _appendMainLog($"[{effectiveLabel} Agent {step}/{maxSteps}] Запуск геометрических QA-валидаторов...");
            var res = await _liveBridge.ValidateStationSceneQaAsync(
                targetNode.Value,
                settings,
                target,
                assetPath,
                floorZ,
                CancellationToken.None,
                headlessContext: BuildBlenderHeadlessContext(settings),
                fallbackToBlenderIfUnavailable: fallbackToBlender);

            if (!res.Ok)
            {
                LastCopilotError = $"[{effectiveLabel} Agent/validate_scene_qa] {res.Error}";
                _reportCliError(LastCopilotError);
                AddSystemNote($"[{effectiveLabel} Agent {step}/{maxSteps}] Ошибка QA-валидации: {res.Error}", effectiveStation);
                return ($"[ОШИБКА validate_scene_qa]: {res.Error}", false);
            }

            var report = LiveBridgeService.ParseSceneQaReport(res.DataJson);
            var formatted = report is not null
                ? LiveBridgeService.FormatSceneQaSummary(report)
                : (string.IsNullOrWhiteSpace(res.DataJson) ? res.Output : $"{res.Output}\nData:\n{TruncateForContext(res.DataJson, 3500)}");

            AddSystemNote($"[{effectiveLabel} Agent {step}/{maxSteps}] {res.Output}", effectiveStation);
            return ($"[РЕЗУЛЬТАТ validate_scene_qa ({effectiveLabel})]:\n{TruncateForContext(formatted, 5500)}", false);
        }

        if (toolLower == "validate_unity_asset")
        {
            Dictionary<string, object?> rawDict;
            try
            {
                rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            }
            catch
            {
                rawDict = [];
            }

            var target = TryReadJsonString(rawDict, "target");
            var assetPath = TryReadJsonString(rawDict, "assetPath") ?? TryReadJsonString(rawDict, "path");
            var stationOverride = TryReadJsonString(rawDict, "station");
            var fallbackToBlender = TryReadJsonBool(rawDict, "fallbackToBlender") ?? true;

            if (station != CopilotContext.Unity
                && station != CopilotContext.General
                && string.IsNullOrWhiteSpace(stationOverride)
                && string.IsNullOrWhiteSpace(assetPath))
            {
                return ($"[ОШИБКА validate_unity_asset]: Инструмент предназначен для станции Unity (текущая станция: {station}; переключитесь на Unity или передайте assetPath / station=\"Unity\").", false);
            }

            _appendMainLog($"[Unity Agent {step}/{maxSteps}] Валидация Unity ассета ({assetPath ?? target ?? "выделение/сцена"})...");
            var res = await _liveBridge.ValidateStationSceneQaAsync(
                NodeType.Unity,
                settings,
                target,
                assetPath,
                floorZ: 0.0,
                CancellationToken.None,
                headlessContext: BuildBlenderHeadlessContext(settings),
                fallbackToBlenderIfUnavailable: fallbackToBlender);

            if (res.Ok)
            {
                RecordCreativeToolSuccess(CopilotContext.Unity, "validate_unity_asset", res.Output);
                AddSystemNote($"[Unity Agent {step}/{maxSteps}] {res.Output}", CopilotContext.Unity);
                YieldFocusIfEnabled();
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3500)}";
                return ($"[РЕЗУЛЬТАТ validate_unity_asset OK]: {res.Output}{dataNote}", false);
            }

            LastCopilotError = $"[Unity Agent/validate_unity_asset] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[Unity Agent {step}/{maxSteps}] Ошибка валидации Unity: {res.Error}", CopilotContext.Unity);
            return ($"[ОШИБКА validate_unity_asset]: {res.Error}", false);
        }

        if (toolLower is "export_station_fbx" or "export_fbx")
        {
            Dictionary<string, object?> rawDict;
            try
            {
                rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            }
            catch
            {
                rawDict = [];
            }

            var effectiveStation = station;
            var stationOverride = TryReadJsonString(rawDict, "station");
            if (!string.IsNullOrWhiteSpace(stationOverride) && TryParseTargetContext(stationOverride, out var parsedStation))
            {
                effectiveStation = parsedStation;
            }

            var targetNode = MapContextToNodeType(effectiveStation);
            if (targetNode is null)
            {
                return ($"[ОШИБКА {toolLower}]: Выберите конкретную станцию (DAZ, Blender, Max3ds, ModKit, Unreal, Unity) или передайте параметр station.", false);
            }

            var exportPath = TryReadJsonString(rawDict, "path")
                ?? TryReadJsonString(rawDict, "exportPath")
                ?? TryReadJsonString(rawDict, "outputPath")
                ?? _getActiveManifest()?.FbxFilePath;

            if (string.IsNullOrWhiteSpace(exportPath))
            {
                return ($"[ОШИБКА {toolLower}]: Для экспорта FBX требуется непустой параметр path (или активный Manifest с FbxFilePath).", false);
            }

            var target = TryReadJsonString(rawDict, "target") ?? TryReadJsonString(rawDict, "assetPath");
            var selectedOnly = TryReadJsonBool(rawDict, "selectedOnly") ?? false;
            var bakeAnim = TryReadJsonBool(rawDict, "bakeAnim") ?? true;
            var fallbackToBlender = TryReadJsonBool(rawDict, "fallbackToBlender") ?? true;

            var effectiveLabel = GetShortStationName(effectiveStation);
            _appendMainLog($"[{effectiveLabel} Agent {step}/{maxSteps}] Сквозной экспорт FBX в {exportPath}...");

            var res = await _liveBridge.ExportStationFbxAsync(
                targetNode.Value,
                settings,
                exportPath,
                target,
                selectedOnly,
                bakeAnim,
                CancellationToken.None,
                headlessContext: BuildBlenderHeadlessContext(settings),
                fallbackToBlenderIfUnavailable: fallbackToBlender);

            if (res.Ok)
            {
                RecordCreativeToolSuccess(effectiveStation, "export_station_fbx", res.Output);
                AddSystemNote($"[{effectiveLabel} Agent {step}/{maxSteps}] {res.Output}", effectiveStation);
                YieldFocusIfEnabled();
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3000)}";
                return ($"[РЕЗУЛЬТАТ export_station_fbx ({effectiveLabel}) OK]: {res.Output}{dataNote}", false);
            }

            LastCopilotError = $"[{effectiveLabel} Agent/export_station_fbx] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[{effectiveLabel} Agent {step}/{maxSteps}] Ошибка экспорта FBX: {res.Error}", effectiveStation);
            return ($"[ОШИБКА export_station_fbx]: {res.Error}", false);
        }

        if (PipelineRecipeService.IsRecipeToolName(toolLower))
        {
            var plan = PipelineRecipeService.CompileFromJson(req.RawJson, station);
            if (!plan.IsValid)
            {
                var errMsg = string.Join("; ", plan.Errors);
                AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] Ошибка валидации рецепта: {errMsg}", station);
                return ($"[ОШИБКА run_recipe]: {errMsg}", false);
            }

            var recipeId = plan.RecipeType.HasValue ? PipelineRecipeService.ToRecipeId(plan.RecipeType.Value) : "recipe";
            var recipeStationContext = plan.TargetStation == NodeType.DAZ ? CopilotContext.DAZ : CopilotContext.Blender;
            var recipeStationLabel = GetShortStationName(recipeStationContext);
            var stepLogs = new List<string>();
            if (plan.Warnings.Count > 0)
            {
                stepLogs.Add("Предупреждения: " + string.Join(" ", plan.Warnings));
            }

            var blenderHeadlessCtx = plan.TargetStation == NodeType.Blender
                ? BuildBlenderHeadlessContext(settings)
                : null;
            var activeJobDir = !string.IsNullOrWhiteSpace(blenderHeadlessCtx?.SceneBlendPath)
                ? Path.GetDirectoryName(blenderHeadlessCtx.SceneBlendPath)
                : null;

            _appendMainLog($"[{recipeStationLabel} Agent {step}/{maxSteps}] Запуск JSON-рецепта '{recipeId}' ({plan.Steps.Count} шаг.)...");
            for (var i = 0; i < plan.Steps.Count; i++)
            {
                var recipeStep = plan.Steps[i];
                var stepPayload = recipeStep.Payload;
                if (recipeStep.TargetStation == NodeType.Blender
                    && recipeStep.Action is "material_texture_swap" or "assign_pbr_material"
                    && !string.IsNullOrWhiteSpace(activeJobDir)
                    && !stepPayload.ContainsKey("jobDir")
                    && !stepPayload.ContainsKey("taskDir")
                    && !stepPayload.ContainsKey("materialsSpecPath"))
                {
                    stepPayload = new Dictionary<string, object?>(stepPayload, StringComparer.OrdinalIgnoreCase)
                    {
                        ["jobDir"] = activeJobDir
                    };
                }
                else if (recipeStep.TargetStation == NodeType.Blender
                    && recipeStep.Action == "convert_genesis"
                    && !string.IsNullOrWhiteSpace(settings.BoneMappingFilePath)
                    && !stepPayload.ContainsKey("boneMappingPath"))
                {
                    stepPayload = new Dictionary<string, object?>(stepPayload, StringComparer.OrdinalIgnoreCase)
                    {
                        ["boneMappingPath"] = settings.BoneMappingFilePath.Trim()
                    };
                }

                var stepRes = recipeStep.TargetStation == NodeType.Blender
                    ? await _liveBridge.ExecuteBlenderStructuredActionAsync(
                        stepPayload,
                        settings,
                        CancellationToken.None,
                        headlessContext: blenderHeadlessCtx)
                    : await _liveBridge.ExecuteDazStructuredActionAsync(stepPayload, settings, CancellationToken.None);

                if (!stepRes.Ok)
                {
                    LastCopilotError = $"[{recipeStationLabel} Agent/run_recipe:{recipeId}/{recipeStep.Action}] {stepRes.Error}";
                    _reportCliError(LastCopilotError);
                    AddSystemNote($"[{recipeStationLabel} Agent {step}/{maxSteps}] Ошибка рецепта {recipeId} на шаге {i + 1}/{plan.Steps.Count} ({recipeStep.Action}): {stepRes.Error}", recipeStationContext);
                    var partialLog = stepLogs.Count > 0 ? $"\nВыполненные шаги:\n{string.Join('\n', stepLogs)}" : string.Empty;
                    return ($"[ОШИБКА run_recipe ({recipeId}) на шаге {i + 1}/{plan.Steps.Count} ({recipeStep.Action})]: {stepRes.Error}{partialLog}", false);
                }

                RecordCreativeToolSuccess(recipeStationContext, $"{recipeId}:{recipeStep.Action}", stepRes.Output);
                stepLogs.Add($"Шаг {i + 1}/{plan.Steps.Count} ({recipeStep.Action}): {stepRes.Output}");
            }

            SceneQaReport? qaReport = null;
            if (plan.ValidateQa)
            {
                var qaRes = plan.TargetStation == NodeType.Blender
                    ? await _liveBridge.ValidateBlenderSceneQaAsync(
                        settings,
                        plan.Target,
                        plan.FloorZ,
                        CancellationToken.None,
                        headlessContext: BuildBlenderHeadlessContext(settings))
                    : await _liveBridge.ValidateDazSceneQaAsync(settings, plan.Target, plan.FloorZ, CancellationToken.None);

                if (!qaRes.Ok)
                {
                    stepLogs.Add($"QA-валидация: ошибка — {qaRes.Error}");
                }
                else
                {
                    qaReport = LiveBridgeService.ParseSceneQaReport(qaRes.DataJson);
                    stepLogs.Add(qaReport is not null
                        ? LiveBridgeService.FormatSceneQaSummary(qaReport)
                        : $"QA-валидация: {qaRes.Output}");
                }
            }

            var shouldRenderQa = plan.RenderQa || (plan.RenderQaOnFail && qaReport is { Passed: false });
            if (shouldRenderQa)
            {
                var qaDir = ResolveQaViewsOutputDir(settings, _getActiveManifest());
                Directory.CreateDirectory(qaDir);
                var renderRes = plan.TargetStation == NodeType.Blender
                    ? await _liveBridge.CaptureBlenderQaViewsAsync(
                        settings,
                        qaDir,
                        plan.Target,
                        ct: CancellationToken.None,
                        headlessContext: BuildBlenderHeadlessContext(settings))
                    : await _liveBridge.CaptureDazQaViewsAsync(settings, qaDir, plan.Target, ct: CancellationToken.None);

                if (renderRes.Ok)
                {
                    var capturedViews = LiveBridgeService.ParseQaCaptureViews(renderRes.DataJson);
                    if (capturedViews.Count == 0)
                    {
                        capturedViews = LiveBridgeService.BuildExpectedQaViewPaths(qaDir)
                            .Where(v => File.Exists(v.Path))
                            .ToArray();
                    }

                    WindowCaptureResult? collage = null;
                    if (!string.IsNullOrWhiteSpace(settings.VlmModelName) && capturedViews.Count > 0)
                    {
                        try
                        {
                            var collagePath = Path.Combine(qaDir, "qa_collage.png");
                            collage = _windowCapture.ComposeQaCollageFromFiles(capturedViews, collagePath);
                        }
                        catch (Exception ex)
                        {
                            _appendMainLog($"[{recipeStationLabel} QA WARN] Не удалось склеить коллаж: {ex.Message}");
                        }
                    }

                    _pendingAgentQaCapture = collage;
                    stepLogs.Add(BuildQaVlmObservationPrompt(
                        recipeStationContext,
                        plan.Target,
                        plan.QaFocus ?? $"проверка рецепта {recipeId}",
                        capturedViews,
                        collage is not null));
                }
                else
                {
                    stepLogs.Add($"[render_qa_check WARN]: {renderRes.Error}");
                }
            }

            YieldFocusIfEnabled();
            AddSystemNote($"[{recipeStationLabel} Agent {step}/{maxSteps}] Рецепт '{recipeId}' выполнен ({plan.Steps.Count} шаг.).", recipeStationContext);
            return ($"[РЕЗУЛЬТАТ run_recipe '{recipeId}' ({recipeStationLabel}) OK]:\n{TruncateForContext(string.Join('\n', stepLogs), 6500)}", false);
        }

        // --- DAZ & Blender Morph/ShapeKey Inspection Tools ---
        if (toolLower is "search_morphs" or "get_active_morphs")
        {
            var target = string.Empty;
            string? category = null;
            var activeOnly = toolLower == "get_active_morphs";
            var limit = activeOnly ? 80 : 40;
            try
            {
                using var doc = JsonDocument.Parse(req.RawJson);
                var root = doc.RootElement;
                if (root.TryGetProperty("target", out var tProp))
                {
                    target = tProp.GetString() ?? string.Empty;
                }
                if (root.TryGetProperty("category", out var cProp))
                {
                    category = cProp.GetString();
                }
                if (root.TryGetProperty("activeOnly", out var aProp) && aProp.ValueKind is JsonValueKind.True or JsonValueKind.False)
                {
                    activeOnly = aProp.GetBoolean();
                }
                if (root.TryGetProperty("limit", out var lProp) && lProp.TryGetInt32(out var parsedLim) && parsedLim > 0)
                {
                    limit = parsedLim;
                }
            }
            catch
            {
                // Необязательные параметры search_morphs / get_active_morphs
            }

            if (station == CopilotContext.Blender)
            {
                var blenderAction = activeOnly ? "get_active_shape_keys" : "search_shape_keys";
                _appendMainLog($"[Blender Agent {step}/{maxSteps}] Поиск Shape Keys ({blenderAction})...");
                var bPayload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["action"] = blenderAction,
                    ["query"] = req.Query,
                    ["target"] = target,
                    ["category"] = category ?? string.Empty,
                    ["activeOnly"] = activeOnly,
                    ["limit"] = limit
                };
                var bRes = await _liveBridge.ExecuteBlenderStructuredActionAsync(
                    bPayload,
                    settings,
                    CancellationToken.None,
                    headlessContext: BuildBlenderHeadlessContext(settings));
                if (bRes.Ok)
                {
                    AddSystemNote($"[Blender Agent {step}/{maxSteps}] {bRes.Output}", CopilotContext.Blender);
                    return ($"[РЕЗУЛЬТАТ {toolLower} (Blender)]:\n{TruncateForContext(bRes.DataJson ?? bRes.Output, 6500)}", false);
                }

                AddSystemNote($"[Blender Agent {step}/{maxSteps}] Ошибка {toolLower}: {bRes.Error}", CopilotContext.Blender);
                return ($"[ОШИБКА {toolLower}]: {bRes.Error}", false);
            }

            _appendMainLog($"[DAZ Agent {step}/{maxSteps}] Быстрый поиск морфов в памяти сцены: '{req.Query}'...");
            var res = toolLower == "get_active_morphs"
                ? await _liveBridge.GetDazActiveMorphsAsync(target, settings, CancellationToken.None, limit, category, req.Query)
                : await _liveBridge.SearchDazMorphsAsync(req.Query, target, settings, CancellationToken.None, limit, category, activeOnly);
            if (res.Ok)
            {
                AddSystemNote($"[DAZ Agent {step}/{maxSteps}] {toolLower} '{req.Query}': {res.Output}", CopilotContext.DAZ);
                return ($"[РЕЗУЛЬТАТ {toolLower}('{req.Query}')]:\n{TruncateForContext(res.DataJson ?? res.Output, 6500)}", false);
            }

            AddSystemNote($"[DAZ Agent {step}/{maxSteps}] Ошибка {toolLower} '{req.Query}': {res.Error}", CopilotContext.DAZ);
            return ($"[ОШИБКА {toolLower}]: {res.Error}", false);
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

        if (toolLower is "solve_bio_transition" or "solve_bio")
        {
            return await ExecuteSolveBioTransitionToolAsync(req.RawJson, station, settings, step, maxSteps);
        }

        if (toolLower is "pose_to_pose_animate" or "animate_pose_to_pose" or "pose_to_pose_animation")
        {
            var rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            var requestedStation = rawDict.GetValueOrDefault("station")?.ToString()?.Trim();
            var targetIsDaz = string.Equals(requestedStation, "daz", StringComparison.OrdinalIgnoreCase)
                || string.Equals(requestedStation, "dazstudio", StringComparison.OrdinalIgnoreCase)
                || (string.IsNullOrWhiteSpace(requestedStation) && station == CopilotContext.DAZ);
            var targetIsBlender = string.Equals(requestedStation, "blender", StringComparison.OrdinalIgnoreCase)
                || (string.IsNullOrWhiteSpace(requestedStation) && station == CopilotContext.Blender);

            if (!targetIsDaz && !targetIsBlender)
            {
                return ($"[ОШИБКА {toolLower}]: Анимация pose_to_pose_animate поддерживается в Blender и DAZ Studio (текущая станция: {station}). Укажите `station: \"blender\"` / `\"daz\"` или передайте эстафету через `request_hub_handoff`.", false);
            }

            if (targetIsDaz)
            {
                var dazPayload = LiveBridgeService.BuildDazPoseAnimatePayload(rawDict);
                _appendMainLog($"[DAZ Agent {step}/{maxSteps}] Анимация pose_to_pose_animate (30 FPS + Undo)...");
                var res = await _liveBridge.ExecuteDazStructuredActionAsync(dazPayload, settings, CancellationToken.None);
                if (res.Ok)
                {
                    RecordCreativeToolSuccess(CopilotContext.DAZ, "pose_to_pose_animate", res.Output);
                    AddSystemNote($"[DAZ Agent {step}/{maxSteps}] {res.Output}", CopilotContext.DAZ);
                    YieldFocusIfEnabled();
                    var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3500)}";
                    return ($"[РЕЗУЛЬТАТ pose_to_pose_animate OK]: {res.Output}{dataNote}", false);
                }

                LastCopilotError = $"[DAZ Agent/pose_to_pose_animate] {res.Error}";
                _reportCliError(LastCopilotError);
                AddSystemNote($"[DAZ Agent {step}/{maxSteps}] Ошибка pose_to_pose_animate: {res.Error}", CopilotContext.DAZ);
                return ($"[ОШИБКА pose_to_pose_animate]: {res.Error}\nЛог: {res.Output}", false);
            }

            var blenderPayload = LiveBridgeService.BuildBlenderPoseAnimatePayload(rawDict);
            _appendMainLog($"[Blender Agent {step}/{maxSteps}] Анимация pose_to_pose_animate (Slotted Actions / IK)...");
            var bRes = await _liveBridge.ExecuteBlenderStructuredActionAsync(
                blenderPayload,
                settings,
                CancellationToken.None,
                headlessContext: BuildBlenderHeadlessContext(settings));
            if (bRes.Ok)
            {
                RecordCreativeToolSuccess(CopilotContext.Blender, "pose_to_pose_animate", bRes.Output);
                AddSystemNote($"[Blender Agent {step}/{maxSteps}] {bRes.Output}", CopilotContext.Blender);
                YieldFocusIfEnabled();
                var dataNote = string.IsNullOrWhiteSpace(bRes.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(bRes.DataJson, 3500)}";
                return ($"[РЕЗУЛЬТАТ pose_to_pose_animate OK]: {bRes.Output}{dataNote}", false);
            }

            LastCopilotError = $"[Blender Agent/pose_to_pose_animate] {bRes.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[Blender Agent {step}/{maxSteps}] Ошибка pose_to_pose_animate: {bRes.Error}", CopilotContext.Blender);
            return ($"[ОШИБКА pose_to_pose_animate]: {bRes.Error}", false);
        }

        if (toolLower is "inspect_scene_spatial" or "spatial_inspect" or "inspect_spatial")
        {
            var rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            var requestedStation = rawDict.GetValueOrDefault("station")?.ToString()?.Trim();
            var targetIsDaz = string.Equals(requestedStation, "daz", StringComparison.OrdinalIgnoreCase)
                || string.Equals(requestedStation, "dazstudio", StringComparison.OrdinalIgnoreCase)
                || (string.IsNullOrWhiteSpace(requestedStation) && station == CopilotContext.DAZ);
            var targetIsBlender = string.Equals(requestedStation, "blender", StringComparison.OrdinalIgnoreCase)
                || (string.IsNullOrWhiteSpace(requestedStation) && station == CopilotContext.Blender);

            if (!targetIsDaz && !targetIsBlender)
            {
                return ($"[ОШИБКА {toolLower}]: Пространственный анализ `inspect_scene_spatial` поддерживается в Blender и DAZ Studio (текущая станция: {station}).", false);
            }

            if (targetIsDaz)
            {
                _appendMainLog($"[DAZ Agent {step}/{maxSteps}] Пространственный анализ сцены (world_bbox)...");
                var res = await _liveBridge.InspectDazSceneSpatialAsync(settings, rawDict, CancellationToken.None);
                if (res.Ok)
                {
                    AddSystemNote($"[DAZ Agent {step}/{maxSteps}] {res.Output}", CopilotContext.DAZ);
                    return ($"[РЕЗУЛЬТАТ inspect_scene_spatial (DAZ)]:\n{TruncateForContext(res.DataJson ?? res.Output, 5500)}", false);
                }

                AddSystemNote($"[DAZ Agent {step}/{maxSteps}] Ошибка inspect_scene_spatial: {res.Error}", CopilotContext.DAZ);
                return ($"[ОШИБКА inspect_scene_spatial]: {res.Error}", false);
            }

            _appendMainLog($"[Blender Agent {step}/{maxSteps}] Пространственный анализ сцены (world_bbox)...");
            var bRes = await _liveBridge.InspectBlenderSceneSpatialAsync(
                settings,
                rawDict,
                CancellationToken.None,
                headlessContext: BuildBlenderHeadlessContext(settings));
            if (bRes.Ok)
            {
                AddSystemNote($"[Blender Agent {step}/{maxSteps}] {bRes.Output}", CopilotContext.Blender);
                return ($"[РЕЗУЛЬТАТ inspect_scene_spatial (Blender)]:\n{TruncateForContext(bRes.DataJson ?? bRes.Output, 5500)}", false);
            }

            AddSystemNote($"[Blender Agent {step}/{maxSteps}] Ошибка inspect_scene_spatial: {bRes.Error}", CopilotContext.Blender);
            return ($"[ОШИБКА inspect_scene_spatial]: {bRes.Error}", false);
        }

        if (toolLower is "fit_pose_to_surface" or "semantic_pose_in_scene" or "semantic_pose")
        {
            var rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            var requestedStation = rawDict.GetValueOrDefault("station")?.ToString()?.Trim();
            var targetIsDaz = string.Equals(requestedStation, "daz", StringComparison.OrdinalIgnoreCase)
                || string.Equals(requestedStation, "dazstudio", StringComparison.OrdinalIgnoreCase)
                || (string.IsNullOrWhiteSpace(requestedStation) && station == CopilotContext.DAZ);
            var targetIsBlender = string.Equals(requestedStation, "blender", StringComparison.OrdinalIgnoreCase)
                || (string.IsNullOrWhiteSpace(requestedStation) && station == CopilotContext.Blender);

            if (!targetIsDaz && !targetIsBlender)
            {
                return ($"[ОШИБКА {toolLower}]: Смысловое позирование `fit_pose_to_surface` поддерживается в Blender и DAZ Studio (текущая станция: {station}).", false);
            }

            var targetStationCtx = targetIsDaz ? CopilotContext.DAZ : CopilotContext.Blender;
            var labelPrefix = targetIsDaz ? "DAZ Agent" : "Blender Agent";
            _appendMainLog($"[{labelPrefix} {step}/{maxSteps}] Смысловое позирование fit_pose_to_surface...");

            var res = targetIsDaz
                ? await _liveBridge.ExecuteDazFitPoseToSurfaceAsync(settings, rawDict, CancellationToken.None)
                : await _liveBridge.ExecuteBlenderFitPoseToSurfaceAsync(
                    settings,
                    rawDict,
                    CancellationToken.None,
                    headlessContext: BuildBlenderHeadlessContext(settings));

            if (res.Ok)
            {
                RecordCreativeToolSuccess(targetStationCtx, "fit_pose_to_surface", res.Output);
                AddSystemNote($"[{labelPrefix} {step}/{maxSteps}] {res.Output}", targetStationCtx);
                YieldFocusIfEnabled();

                var qaNote = string.Empty;
                if (!string.IsNullOrWhiteSpace(res.DataJson))
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(res.DataJson);
                        if (doc.RootElement.TryGetProperty("qaReport", out var qaProp) && qaProp.ValueKind == JsonValueKind.Object)
                        {
                            var qaReport = LiveBridgeService.ParseSceneQaReport(qaProp.GetRawText());
                            if (qaReport is not null)
                            {
                                qaNote = $"\nQA:\n{LiveBridgeService.FormatSceneQaSummary(qaReport)}";
                            }
                        }
                    }
                    catch
                    {
                        // Необязательный разбор вложенного qaReport
                    }
                }

                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3500)}";
                return ($"[РЕЗУЛЬТАТ fit_pose_to_surface OK]: {res.Output}{qaNote}{dataNote}", false);
            }

            LastCopilotError = $"[{labelPrefix}/fit_pose_to_surface] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[{labelPrefix} {step}/{maxSteps}] Ошибка fit_pose_to_surface: {res.Error}", targetStationCtx);
            return ($"[ОШИБКА fit_pose_to_surface]: {res.Error}", false);
        }

        if (toolLower is "wardrobe_action" or "daz_wardrobe" or "list_attached_items" or "remove_or_hide_items" or "equip_and_fit")
        {
            if (station == CopilotContext.Blender)
            {
                return ($"[ОШИБКА {toolLower}]: Инструмент '{toolLower}' управляет слоями гардероба в DAZ Studio. Для кросс-поколенческой посадки в Blender используйте `fit_clothing_cross_gen` или передайте эстафету через `request_hub_handoff` -> `DAZ`.", false);
            }

            var rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            var explicitSub = toolLower is "list_attached_items" or "remove_or_hide_items" or "equip_and_fit"
                ? toolLower
                : (rawDict.GetValueOrDefault("subAction")?.ToString()
                    ?? rawDict.GetValueOrDefault("operation")?.ToString()
                    ?? rawDict.GetValueOrDefault("mode")?.ToString()
                    ?? "list_attached_items");

            var payload = LiveBridgeService.BuildDazWardrobePayload(explicitSub, rawDict);
            var isReadOnly = string.Equals(explicitSub, "list_attached_items", StringComparison.OrdinalIgnoreCase)
                || string.Equals(explicitSub, "list", StringComparison.OrdinalIgnoreCase)
                || string.Equals(explicitSub, "inventory", StringComparison.OrdinalIgnoreCase);

            _appendMainLog($"[DAZ Agent {step}/{maxSteps}] Гардероб ({explicitSub})...");
            var res = await _liveBridge.ExecuteDazStructuredActionAsync(payload, settings, CancellationToken.None);
            if (res.Ok)
            {
                if (!isReadOnly)
                {
                    RecordCreativeToolSuccess(CopilotContext.DAZ, $"wardrobe:{explicitSub}", res.Output);
                    YieldFocusIfEnabled();
                }

                AddSystemNote($"[DAZ Agent {step}/{maxSteps}] wardrobe:{explicitSub}: {res.Output}", CopilotContext.DAZ);
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 4500)}";
                return ($"[РЕЗУЛЬТАТ wardrobe_action ({explicitSub}) OK]: {res.Output}{dataNote}", false);
            }

            LastCopilotError = $"[DAZ Agent/wardrobe:{explicitSub}] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[DAZ Agent {step}/{maxSteps}] Ошибка wardrobe:{explicitSub}: {res.Error}", CopilotContext.DAZ);
            return ($"[ОШИБКА wardrobe_action ({explicitSub})]: {res.Error}\nЛог: {res.Output}", false);
        }

        if (toolLower is "fit_clothing_layers" or "fit_layers" or "layered_fit_clothing" or "rigid_bone_attach" or "attach_rigid_to_bone" or "bone_attach_rigid")
        {
            if (station == CopilotContext.DAZ)
            {
                return ($"[ОШИБКА {toolLower}]: Послойная подгонка Shrinkwrap и жёсткое крепление украшений '{toolLower}' выполняются в Blender. В DAZ используйте `wardrobe_action` или передайте эстафету через `request_hub_handoff` -> `Blender`.", false);
            }

            var rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            var isRigid = toolLower is "rigid_bone_attach" or "attach_rigid_to_bone" or "bone_attach_rigid";
            var payload = isRigid
                ? LiveBridgeService.BuildBlenderRigidBoneAttachPayload(rawDict)
                : LiveBridgeService.BuildBlenderFitLayersPayload(rawDict);
            var actName = payload.GetValueOrDefault("action")?.ToString() ?? toolLower;

            _appendMainLog($"[Blender Agent {step}/{maxSteps}] Выполнение {actName}...");
            var res = await _liveBridge.ExecuteBlenderStructuredActionAsync(
                payload,
                settings,
                CancellationToken.None,
                headlessContext: BuildBlenderHeadlessContext(settings));

            if (res.Ok)
            {
                RecordCreativeToolSuccess(CopilotContext.Blender, actName, res.Output);
                AddSystemNote($"[Blender Agent {step}/{maxSteps}] {res.Output}", CopilotContext.Blender);
                YieldFocusIfEnabled();

                var qaNote = string.Empty;
                if (!isRigid && !string.IsNullOrWhiteSpace(res.DataJson))
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(res.DataJson);
                        if (doc.RootElement.TryGetProperty("qaReport", out var qaProp) && qaProp.ValueKind == JsonValueKind.Object)
                        {
                            var qaReport = LiveBridgeService.ParseSceneQaReport(qaProp.GetRawText());
                            if (qaReport is not null)
                            {
                                qaNote = $"\nQA:\n{LiveBridgeService.FormatSceneQaSummary(qaReport)}";
                            }
                        }
                    }
                    catch
                    {
                        // Необязательный разбор вложенного qaReport
                    }
                }

                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3500)}";
                return ($"[РЕЗУЛЬТАТ {actName} OK]: {res.Output}{qaNote}{dataNote}", false);
            }

            LastCopilotError = $"[Blender Agent/{actName}] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[Blender Agent {step}/{maxSteps}] Ошибка {actName}: {res.Error}", CopilotContext.Blender);
            return ($"[ОШИБКА {actName}]: {res.Error}", false);
        }

        if (toolLower is "convert_genesis" or "genesis_convert" or "convert_daz_generation")
        {
            var rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            var requestedStation = rawDict.GetValueOrDefault("station")?.ToString()?.Trim();
            var explicitBlender = string.Equals(requestedStation, "blender", StringComparison.OrdinalIgnoreCase);

            if (station == CopilotContext.DAZ && !explicitBlender)
            {
                return ($"[ОШИБКА {toolLower}]: Конвертация поколений DAZ Genesis <-> Genesis (T/A-Pose, Apply Pose as Rest Pose и ремаппинг костей) выполняется в Blender. Укажите `\"station\": \"blender\"` или передайте эстафету через `request_hub_handoff` -> `Blender`.", false);
            }

            if (station != CopilotContext.Blender && !explicitBlender)
            {
                return ($"[ОШИБКА {toolLower}]: Инструмент `{toolLower}` выполняется в Blender (текущая станция: {station}). Укажите `\"station\": \"blender\"` или передайте эстафету в Blender.", false);
            }

            var payload = LiveBridgeService.BuildConvertGenesisPayload(rawDict, settings.BoneMappingFilePath);
            _appendMainLog($"[Blender Agent {step}/{maxSteps}] Конвертация Genesis <-> Genesis (convert_genesis)...");
            var res = await _liveBridge.ExecuteBlenderStructuredActionAsync(
                payload,
                settings,
                CancellationToken.None,
                timeoutMs: 120000,
                headlessContext: BuildBlenderHeadlessContext(settings));

            if (res.Ok)
            {
                RecordCreativeToolSuccess(CopilotContext.Blender, "convert_genesis", res.Output);
                AddSystemNote($"[Blender Agent {step}/{maxSteps}] {res.Output}", CopilotContext.Blender);
                YieldFocusIfEnabled();

                var qaNote = string.Empty;
                if (!string.IsNullOrWhiteSpace(res.DataJson))
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(res.DataJson);
                        if (doc.RootElement.TryGetProperty("qaReport", out var qaProp) && qaProp.ValueKind == JsonValueKind.Object)
                        {
                            var qaReport = LiveBridgeService.ParseSceneQaReport(qaProp.GetRawText());
                            if (qaReport is not null)
                            {
                                qaNote = $"\nQA:\n{LiveBridgeService.FormatSceneQaSummary(qaReport)}";
                            }
                        }
                    }
                    catch
                    {
                        // Необязательный разбор вложенного qaReport
                    }
                }

                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3500)}";
                return ($"[РЕЗУЛЬТАТ convert_genesis OK]: {res.Output}{qaNote}{dataNote}", false);
            }

            LastCopilotError = $"[Blender Agent/convert_genesis] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[Blender Agent {step}/{maxSteps}] Ошибка convert_genesis: {res.Error}", CopilotContext.Blender);
            return ($"[ОШИБКА convert_genesis]: {res.Error}", false);
        }

        if (toolLower is "assemble_hybrid_creature" or "assemble_hybrid")
        {
            var rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            var requestedStation = rawDict.GetValueOrDefault("station")?.ToString()?.Trim();
            var explicitBlender = string.Equals(requestedStation, "blender", StringComparison.OrdinalIgnoreCase);

            if (station == CopilotContext.DAZ && !explicitBlender)
            {
                return ($"[ОШИБКА {toolLower}]: Сборка гибридных существ (обрезка, стыковка мешей и join арматур) выполняется в Blender. Укажите `\"station\": \"blender\"` или передайте эстафету через `request_hub_handoff` -> `Blender`.", false);
            }

            if (station != CopilotContext.Blender && !explicitBlender)
            {
                return ($"[ОШИБКА {toolLower}]: Инструмент `{toolLower}` выполняется в Blender (текущая станция: {station}). Укажите `\"station\": \"blender\"` или передайте эстафету в Blender.", false);
            }

            _appendMainLog($"[Blender Agent {step}/{maxSteps}] Сборка гибридного существа ({toolLower})...");
            var res = await _liveBridge.ExecuteBlenderAssembleHybridCreatureAsync(
                settings,
                rawDict,
                CancellationToken.None,
                timeoutMs: 120000,
                headlessContext: BuildBlenderHeadlessContext(settings));

            if (res.Ok)
            {
                RecordCreativeToolSuccess(CopilotContext.Blender, "assemble_hybrid_creature", res.Output);
                AddSystemNote($"[Blender Agent {step}/{maxSteps}] {res.Output}", CopilotContext.Blender);
                YieldFocusIfEnabled();

                var qaNote = string.Empty;
                if (!string.IsNullOrWhiteSpace(res.DataJson))
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(res.DataJson);
                        if (doc.RootElement.TryGetProperty("qaReport", out var qaProp) && qaProp.ValueKind == JsonValueKind.Object)
                        {
                            var qaReport = LiveBridgeService.ParseSceneQaReport(qaProp.GetRawText());
                            if (qaReport is not null)
                            {
                                qaNote = $"\nQA:\n{LiveBridgeService.FormatSceneQaSummary(qaReport)}";
                            }
                        }
                    }
                    catch
                    {
                        // Необязательный разбор вложенного qaReport
                    }
                }

                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3500)}";
                return ($"[РЕЗУЛЬТАТ assemble_hybrid_creature OK]: {res.Output}{qaNote}{dataNote}", false);
            }

            LastCopilotError = $"[Blender Agent/assemble_hybrid_creature] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[Blender Agent {step}/{maxSteps}] Ошибка assemble_hybrid_creature: {res.Error}", CopilotContext.Blender);
            return ($"[ОШИБКА assemble_hybrid_creature]: {res.Error}", false);
        }

        if (toolLower is "set_surface_material" or "daz_material_swap" or "list_surfaces"
            || (station == CopilotContext.DAZ && toolLower is "material_texture_swap" or "swap_material" or "set_material_pbr"))
        {
            if (station == CopilotContext.Blender)
            {
                return ($"[ОШИБКА {toolLower}]: Инструмент '{toolLower}' управляет Iray/PBR-поверхностями в DAZ Studio. Для Blender используйте `material_texture_swap` или передайте эстафету через `request_hub_handoff` -> `DAZ`.", false);
            }

            var rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            if (toolLower == "list_surfaces" && !rawDict.ContainsKey("subAction"))
            {
                rawDict["subAction"] = "list_surfaces";
            }

            var payload = LiveBridgeService.BuildDazMaterialSwapPayload(rawDict);
            var isReadOnly = string.Equals(payload.GetValueOrDefault("subAction")?.ToString(), "list_surfaces", StringComparison.OrdinalIgnoreCase);

            _appendMainLog($"[DAZ Agent {step}/{maxSteps}] Выполнение set_surface_material...");
            var res = await _liveBridge.ExecuteDazStructuredActionAsync(payload, settings, CancellationToken.None);
            if (res.Ok)
            {
                if (!isReadOnly)
                {
                    RecordCreativeToolSuccess(CopilotContext.DAZ, "set_surface_material", res.Output);
                    YieldFocusIfEnabled();
                }

                AddSystemNote($"[DAZ Agent {step}/{maxSteps}] {res.Output}", CopilotContext.DAZ);
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3500)}";
                return ($"[РЕЗУЛЬТАТ set_surface_material OK]: {res.Output}{dataNote}", false);
            }

            LastCopilotError = $"[DAZ Agent/set_surface_material] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[DAZ Agent {step}/{maxSteps}] Ошибка set_surface_material: {res.Error}", CopilotContext.DAZ);
            return ($"[ОШИБКА set_surface_material]: {res.Error}\nЛог: {res.Output}", false);
        }

        if (toolLower is "material_texture_swap" or "swap_material" or "set_material_pbr")
        {
            var rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            var headlessCtx = BuildBlenderHeadlessContext(settings);
            var jobDir = !string.IsNullOrWhiteSpace(headlessCtx.SceneBlendPath)
                ? Path.GetDirectoryName(headlessCtx.SceneBlendPath)
                : null;
            var payload = LiveBridgeService.BuildBlenderMaterialSwapPayload(rawDict, jobDir);

            _appendMainLog($"[Blender Agent {step}/{maxSteps}] Выполнение material_texture_swap...");
            var res = await _liveBridge.ExecuteBlenderStructuredActionAsync(
                payload,
                settings,
                CancellationToken.None,
                headlessContext: headlessCtx);

            if (res.Ok)
            {
                RecordCreativeToolSuccess(CopilotContext.Blender, "material_texture_swap", res.Output);
                AddSystemNote($"[Blender Agent {step}/{maxSteps}] {res.Output}", CopilotContext.Blender);
                YieldFocusIfEnabled();
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3500)}";
                return ($"[РЕЗУЛЬТАТ material_texture_swap OK]: {res.Output}{dataNote}", false);
            }

            LastCopilotError = $"[Blender Agent/material_texture_swap] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[Blender Agent {step}/{maxSteps}] Ошибка material_texture_swap: {res.Error}", CopilotContext.Blender);
            return ($"[ОШИБКА material_texture_swap]: {res.Error}", false);
        }

        // --- Blender & 3ds Max Structured Actions ---
        if (toolLower == "blender_action")
        {
            var payload = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            payload.Remove("tool");
            var actName = payload.GetValueOrDefault("action")?.ToString() ?? "blender_action";
            _appendMainLog($"[Blender Agent {step}/{maxSteps}] Выполнение action={actName}...");
            var res = await _liveBridge.ExecuteBlenderStructuredActionAsync(
                payload,
                settings,
                CancellationToken.None,
                headlessContext: BuildBlenderHeadlessContext(settings));
            if (res.Ok)
            {
                RecordCreativeToolSuccess(station, actName, res.Output);
                AddSystemNote($"[Blender Agent {step}/{maxSteps}] {res.Output}", CopilotContext.Blender);
                YieldFocusIfEnabled();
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
            var actName = payload.GetValueOrDefault("action")?.ToString() ?? "max_action";
            _appendMainLog($"[Max Agent {step}/{maxSteps}] Выполнение action={actName}...");
            var res = await _liveBridge.ExecuteMaxStructuredActionAsync(payload, settings, CancellationToken.None);
            if (res.Ok)
            {
                RecordCreativeToolSuccess(station, actName, res.Output);
                AddSystemNote($"[Max Agent {step}/{maxSteps}] {res.Output}", CopilotContext.Max3ds);
                YieldFocusIfEnabled();
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3000)}";
                return ($"[РЕЗУЛЬТАТ max_action OK]: {res.Output}{dataNote}", false);
            }

            LastCopilotError = $"[Max Agent] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[Max Agent {step}/{maxSteps}] Ошибка: {res.Error}", CopilotContext.Max3ds);
            return ($"[ОШИБКА max_action]: {res.Error}", false);
        }

        // --- Unreal Engine 5 & Unity Structured Actions ---
        if (toolLower == "ue5_action")
        {
            var payload = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            payload.Remove("tool");
            var actName = payload.GetValueOrDefault("action")?.ToString() ?? "ue5_action";
            _appendMainLog($"[UE5 Agent {step}/{maxSteps}] Выполнение action={actName}...");
            var res = await _liveBridge.ExecuteUnrealStructuredActionAsync(payload, settings, CancellationToken.None);
            if (res.Ok)
            {
                RecordCreativeToolSuccess(station, actName, res.Output);
                AddSystemNote($"[UE5 Agent {step}/{maxSteps}] {res.Output}", CopilotContext.Unreal);
                YieldFocusIfEnabled();
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3000)}";
                return ($"[РЕЗУЛЬТАТ ue5_action OK]: {res.Output}{dataNote}", false);
            }

            LastCopilotError = $"[UE5 Agent] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[UE5 Agent {step}/{maxSteps}] Ошибка: {res.Error}", CopilotContext.Unreal);
            return ($"[ОШИБКА ue5_action]: {res.Error}", false);
        }

        if (toolLower == "unity_action")
        {
            var payload = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            payload.Remove("tool");
            var actName = payload.GetValueOrDefault("action")?.ToString() ?? "unity_action";
            _appendMainLog($"[Unity Agent {step}/{maxSteps}] Выполнение action={actName}...");
            var res = await _liveBridge.ExecuteUnityStructuredActionAsync(payload, settings, CancellationToken.None);
            if (res.Ok)
            {
                RecordCreativeToolSuccess(station, actName, res.Output);
                AddSystemNote($"[Unity Agent {step}/{maxSteps}] {res.Output}", CopilotContext.Unity);
                YieldFocusIfEnabled();
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3000)}";
                return ($"[РЕЗУЛЬТАТ unity_action OK]: {res.Output}{dataNote}", false);
            }

            LastCopilotError = $"[Unity Agent] {res.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[Unity Agent {step}/{maxSteps}] Ошибка: {res.Error}", CopilotContext.Unity);
            return ($"[ОШИБКА unity_action]: {res.Error}", false);
        }

        // --- Engine Texture & Generative PBR Tools ---
        if (toolLower is "generate_pbr_texture" or "generate_texture" or "sd_generate_texture")
        {
            return await ExecuteGeneratePbrTextureToolAsync(req.RawJson, station, settings, step, maxSteps);
        }

        if (toolLower == "convert_textures_ue5")
        {
            _appendMainLog($"[{stationLabel} Agent {step}/{maxSteps}] Конвертация текстур в UE5 PBR...");
            var ctx = BuildEffectiveJobContext(settings);
            var summary = _texturePipeline.ProcessForTarget(ctx, TargetTextureProfile.Ue5Inzoi);
            var note = $"UE5 PBR готово: _D={summary.ConvertedDiffuseCount}, DirectX _N={summary.ConvertedNormalCount}, _ORM={summary.PackedOrmCount}, _M={summary.ConvertedMaskCount}.";
            RecordCreativeToolSuccess(station, toolLower, note);
            AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] {note}", station);
            return ($"[РЕЗУЛЬТАТ convert_textures_ue5]: {note}", false);
        }

        if (toolLower == "convert_textures_unity")
        {
            var unityProfile = settings.TextureProfile == TargetTextureProfile.UnityHdrp
                ? TargetTextureProfile.UnityHdrp
                : TargetTextureProfile.UnityUrp;
            _appendMainLog($"[Unity Agent {step}/{maxSteps}] Конвертация текстур под {unityProfile}...");
            var ctx = BuildEffectiveJobContext(settings);
            var summary = _texturePipeline.ProcessForTarget(ctx, unityProfile);
            var note = $"Unity ({unityProfile}) готово: _Albedo={summary.ConvertedDiffuseCount}, OpenGL _Normal={summary.ConvertedNormalCount}, _MaskMap={summary.PackedOrmCount}.";
            RecordCreativeToolSuccess(station, toolLower, note);
            AddSystemNote($"[Unity Agent {step}/{maxSteps}] {note}", CopilotContext.Unity);
            return ($"[РЕЗУЛЬТАТ convert_textures_unity]: {note}", false);
        }

        if (toolLower == "prepare_modkit_package")
        {
            var rawDict = ParseJsonObjectSafe(req.RawJson);

            _appendMainLog($"[ModKit Agent {step}/{maxSteps}] Сборка и QA-валидация пакета inZOI ModKit (prepare_modkit_package)...");
            var ctx = BuildEffectiveJobContext(settings);
            var options = new ModKitPrepareOptions(
                ConvertTextures: TryReadJsonBool(rawDict, "convertTextures")
                    ?? (settings.AutoConvertTexturesToUe5Pbr && ctx.Manifest.Direction != TransferDirection.ToDaz),
                RunBlenderHeadlessPass: TryReadJsonBool(rawDict, "runBlenderHeadlessPass") ?? true,
                RequireUcxCollisionForStaticProp: TryReadJsonBool(rawDict, "requireUcxCollisionForStaticProp")
                    ?? TryReadJsonBool(rawDict, "requireUcx")
                    ?? true,
                RequireUv1: TryReadJsonBool(rawDict, "requireUv1") ?? true,
                FailOnErrors: TryReadJsonBool(rawDict, "failOnErrors") ?? false,
                KnownHasUv1: TryReadJsonBool(rawDict, "knownHasUv1"),
                KnownWeightsNormalized: TryReadJsonBool(rawDict, "knownWeightsNormalized"),
                KnownMaxBoneInfluences: TryReadJsonInt(rawDict, "knownMaxBoneInfluences"),
                KnownHeightCm: TryReadJsonDouble(rawDict, "knownHeightCm") ?? TryReadJsonDouble(rawDict, "heightCm"),
                KnownUpperArmDownDeg: TryReadJsonDouble(rawDict, "knownUpperArmDownDeg") ?? TryReadJsonDouble(rawDict, "upperArmDownDeg"),
                KnownElbowForwardBendDeg: TryReadJsonDouble(rawDict, "knownElbowForwardBendDeg") ?? TryReadJsonDouble(rawDict, "elbowForwardBendDeg"),
                KnownThighOutwardSplayDeg: TryReadJsonDouble(rawDict, "knownThighOutwardSplayDeg") ?? TryReadJsonDouble(rawDict, "thighOutwardSplayDeg"),
                KnownHeelOffsetCm: TryReadJsonDouble(rawDict, "knownHeelOffsetCm") ?? TryReadJsonDouble(rawDict, "heelOffsetCm"),
                KnownMinZCm: TryReadJsonDouble(rawDict, "knownMinZCm") ?? TryReadJsonDouble(rawDict, "minZCm"),
                GenerateModDescriptor: TryReadJsonBool(rawDict, "generateModDescriptor") ?? true,
                ModVersion: TryReadJsonString(rawDict, "modVersion") ?? TryReadJsonString(rawDict, "version") ?? "1.0.0",
                RequireZoiHeightAndPoseCheck: TryReadJsonBool(rawDict, "requireZoiHeightAndPoseCheck") ?? false);

            var mkRes = await _modKitAdapter.PrepareModKitPackageAsync(
                ctx,
                options,
                liveBridgeService: _liveBridge,
                ct: CancellationToken.None);

            var descriptorLine = string.IsNullOrWhiteSpace(mkRes.ModDescriptorPath)
                ? string.Empty
                : $"\nDescriptor: {mkRes.ModDescriptorPath}";
            var reportNote = string.IsNullOrWhiteSpace(mkRes.ReportJson)
                ? string.Empty
                : $"\nQA-отчёт ({mkRes.ReportPath}):\n{TruncateForContext(mkRes.ReportJson, 3500)}";

            if (mkRes.Ok)
            {
                RecordCreativeToolSuccess(CopilotContext.ModKit, "prepare_modkit_package", mkRes.Summary);
                AddSystemNote($"[ModKit Agent {step}/{maxSteps}] {mkRes.Summary} (QA: {mkRes.ReportPath})", CopilotContext.ModKit);
                return ($"[РЕЗУЛЬТАТ prepare_modkit_package OK]: {mkRes.Summary}\nПакет: {mkRes.PackageDir}\nFBX: {mkRes.StagedFbxPath}{descriptorLine}{reportNote}", false);
            }

            LastCopilotError = $"[ModKit Agent/prepare_modkit_package] {mkRes.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[ModKit Agent {step}/{maxSteps}] Ошибка подготовки ModKit: {mkRes.Error}", CopilotContext.ModKit);
            return ($"[ОШИБКА prepare_modkit_package]: {mkRes.Error}{reportNote}", false);
        }

        if (toolLower is "unpack_modkit_package" or "unpack_modkit")
        {
            var rawDict = ParseJsonObjectSafe(req.RawJson);
            var packageDirOverride = TryReadJsonString(rawDict, "packageDir")
                ?? TryReadJsonString(rawDict, "sourcePackageDir")
                ?? TryReadJsonString(rawDict, "path");
            var convertToOpenGl = TryReadJsonBool(rawDict, "convertTexturesToOpenGl")
                ?? TryReadJsonBool(rawDict, "convertTextures")
                ?? true;
            var runBlenderPass = TryReadJsonBool(rawDict, "runBlenderHeadlessPass") ?? false;

            _appendMainLog($"[ModKit Agent {step}/{maxSteps}] Обратный разбор пакета inZOI ModKit ({toolLower})...");
            var ctx = BuildEffectiveJobContext(settings);
            var unpackRes = await _modKitAdapter.UnpackModKitAssetAsync(
                ctx,
                sourcePackageDirOverride: packageDirOverride,
                convertTexturesToOpenGl: convertToOpenGl,
                runBlenderHeadlessPass: runBlenderPass,
                liveBridgeService: _liveBridge,
                ct: CancellationToken.None);

            if (unpackRes.Ok)
            {
                if (_getActiveManifest() is { } activeManifest && ReferenceEquals(activeManifest, ctx.Manifest))
                {
                    PersistManifestSafe(activeManifest);
                }
                RecordCreativeToolSuccess(CopilotContext.ModKit, "unpack_modkit_package", unpackRes.Summary);
                AddSystemNote($"[ModKit Agent {step}/{maxSteps}] {unpackRes.Summary}", CopilotContext.ModKit);
                return ($"[РЕЗУЛЬТАТ unpack_modkit_package OK]: {unpackRes.Summary}\nWorkingFBX: {unpackRes.WorkingFbxPath}\nTextures: {unpackRes.UnpackedTexturesDir}\nMaterialsSpec: {unpackRes.MaterialsSpecPath}\nConverted: {unpackRes.ConvertedTextures.Count}", false);
            }

            LastCopilotError = $"[ModKit Agent/{toolLower}] {unpackRes.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[ModKit Agent {step}/{maxSteps}] Ошибка unpack ModKit: {unpackRes.Error}", CopilotContext.ModKit);
            return ($"[ОШИБКА {toolLower}]: {unpackRes.Error}", false);
        }

        // --- Cross-Station Materials Spec Tools (Phase 2) ---
        if (toolLower == "extract_materials_spec")
        {
            var rawDict = ParseJsonObjectSafe(req.RawJson);
            var effectiveStation = ResolveEffectiveStation(rawDict, station);
            var targetNode = MapContextToNodeType(effectiveStation);
            if (targetNode is null)
            {
                return ($"[ОШИБКА {toolLower}]: Укажите конкретную станцию (DAZ, Blender, Max3ds, ModKit, Unreal, Unity).", false);
            }

            var ctx = BuildEffectiveJobContext(settings);
            var outputSpecPath = TryReadJsonString(rawDict, "outputSpecPath")
                ?? TryReadJsonString(rawDict, "specPath")
                ?? TryReadJsonString(rawDict, "path")
                ?? Path.Combine(ctx.JobDirectory, $"materials_spec_{targetNode.Value}.json");
            var target = TryReadJsonString(rawDict, "target");
            var slotPattern = TryReadJsonString(rawDict, "slotPattern");
            var fallbackToBlender = TryReadJsonBool(rawDict, "fallbackToBlender") ?? true;

            var effectiveLabel = GetShortStationName(effectiveStation);
            _appendMainLog($"[{effectiveLabel} Agent {step}/{maxSteps}] Извлечение materials_spec.json...");
            var res = await _liveBridge.ExtractStationMaterialsSpecAsync(
                targetNode.Value,
                settings,
                outputSpecPath,
                target,
                slotPattern,
                CancellationToken.None,
                headlessContext: BuildBlenderHeadlessContext(settings),
                fallbackToBlenderIfUnavailable: fallbackToBlender);

            if (res.Ok)
            {
                if (File.Exists(outputSpecPath))
                {
                    ctx.Manifest.MaterialSpecsPath = outputSpecPath;
                    if (_getActiveManifest() is { } activeManifest && ReferenceEquals(activeManifest, ctx.Manifest))
                    {
                        PersistManifestSafe(activeManifest);
                    }
                }
                RecordCreativeToolSuccess(effectiveStation, "extract_materials_spec", res.Output);
                AddSystemNote($"[{effectiveLabel} Agent {step}/{maxSteps}] {res.Output}", effectiveStation);
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nSpec:\n{TruncateForContext(res.DataJson, 3500)}";
                return ($"[РЕЗУЛЬТАТ extract_materials_spec OK]: {res.Output}\nФайл: {outputSpecPath}{dataNote}", false);
            }

            LastCopilotError = $"[{effectiveLabel} Agent/extract_materials_spec] {res.Error}";
            _reportCliError(LastCopilotError);
            return ($"[ОШИБКА extract_materials_spec]: {res.Error}", false);
        }

        if (toolLower == "apply_materials_spec")
        {
            var rawDict = ParseJsonObjectSafe(req.RawJson);
            var effectiveStation = ResolveEffectiveStation(rawDict, station, "targetStation", "to", "station");
            var targetNode = MapContextToNodeType(effectiveStation);
            if (targetNode is null)
            {
                return ($"[ОШИБКА {toolLower}]: Укажите конкретную целевую станцию (DAZ, Blender, Max3ds, ModKit, Unreal, Unity).", false);
            }

            var specPath = TryReadJsonString(rawDict, "specPath")
                ?? TryReadJsonString(rawDict, "path")
                ?? _getActiveManifest()?.MaterialSpecsPath;
            if (string.IsNullOrWhiteSpace(specPath))
            {
                return ($"[ОШИБКА {toolLower}]: Не указан путь specPath к materials_spec.json.", false);
            }

            var texturesDir = TryReadJsonString(rawDict, "texturesDir");
            var materialsDir = TryReadJsonString(rawDict, "materialsDir");
            var sourceNode = TryParseNodeTypeToken(TryReadJsonString(rawDict, "sourceStation") ?? TryReadJsonString(rawDict, "from"));
            var workflowOverride = ParsePbrWorkflowToken(TryReadJsonString(rawDict, "workflow") ?? TryReadJsonString(rawDict, "targetWorkflow"));
            var autoConvertMaps = TryReadJsonBool(rawDict, "autoConvertMaps") ?? true;
            var fallbackToBlender = TryReadJsonBool(rawDict, "fallbackToBlender") ?? true;

            var effectiveLabel = GetShortStationName(effectiveStation);
            _appendMainLog($"[{effectiveLabel} Agent {step}/{maxSteps}] Применение materials_spec.json...");
            var res = await _liveBridge.ApplyMaterialsSpecToStationAsync(
                targetNode.Value,
                settings,
                specPath,
                texturesDir,
                materialsDir,
                sourceNode,
                workflowOverride,
                autoConvertMaps,
                CancellationToken.None,
                headlessContext: BuildBlenderHeadlessContext(settings),
                fallbackToBlenderIfUnavailable: fallbackToBlender);

            if (res.Ok)
            {
                RecordCreativeToolSuccess(effectiveStation, "apply_materials_spec", res.Output);
                AddSystemNote($"[{effectiveLabel} Agent {step}/{maxSteps}] {res.Output}", effectiveStation);
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3000)}";
                return ($"[РЕЗУЛЬТАТ apply_materials_spec OK]: {res.Output}{dataNote}", false);
            }

            LastCopilotError = $"[{effectiveLabel} Agent/apply_materials_spec] {res.Error}";
            _reportCliError(LastCopilotError);
            return ($"[ОШИБКА apply_materials_spec]: {res.Error}", false);
        }

        if (toolLower == "convert_materials_spec")
        {
            var rawDict = ParseJsonObjectSafe(req.RawJson);
            var targetStation = ResolveEffectiveStation(rawDict, station, "targetStation", "to", "station");
            var targetNode = MapContextToNodeType(targetStation);
            if (targetNode is null)
            {
                return ($"[ОШИБКА {toolLower}]: Укажите целевую станцию (DAZ, Blender, Max3ds, ModKit, Unreal, Unity).", false);
            }

            var specPath = TryReadJsonString(rawDict, "specPath")
                ?? TryReadJsonString(rawDict, "sourceSpecPath")
                ?? TryReadJsonString(rawDict, "path")
                ?? _getActiveManifest()?.MaterialSpecsPath;
            if (string.IsNullOrWhiteSpace(specPath))
            {
                return ($"[ОШИБКА {toolLower}]: Не указан путь specPath к materials_spec.json.", false);
            }

            var outputDir = TryReadJsonString(rawDict, "outputDir");
            var outputSpecPath = TryReadJsonString(rawDict, "outputSpecPath");
            var sourceNode = TryParseNodeTypeToken(TryReadJsonString(rawDict, "sourceStation") ?? TryReadJsonString(rawDict, "from"));
            var workflowOverride = ParsePbrWorkflowToken(TryReadJsonString(rawDict, "workflow") ?? TryReadJsonString(rawDict, "targetWorkflow"));

            try
            {
                var conv = _liveBridge.ConvertMaterialsSpecForStation(
                    specPath,
                    targetNode.Value,
                    outputDir,
                    outputSpecPath,
                    sourceNode,
                    workflowOverride);
                var note = $"Материалы конвертированы для {targetNode.Value}: {conv.MaterialCount} шт., NormalFlip={conv.NormalMapsConvertedCount}, ORM/MaskMap={conv.OrmMaskMapConvertedCount}, WorkflowConv={conv.WorkflowConvertedCount}.";
                RecordCreativeToolSuccess(targetStation, "convert_materials_spec", note);
                AddSystemNote($"[{GetShortStationName(targetStation)} Agent {step}/{maxSteps}] {note}", targetStation);
                return ($"[РЕЗУЛЬТАТ convert_materials_spec OK]: {note}\nOutputSpec: {conv.OutputSpecPath}\nOutputDir: {conv.OutputDir}", false);
            }
            catch (Exception ex)
            {
                LastCopilotError = $"[{GetShortStationName(targetStation)} Agent/convert_materials_spec] {ex.Message}";
                _reportCliError(LastCopilotError);
                return ($"[ОШИБКА convert_materials_spec]: {ex.Message}", false);
            }
        }

        if (toolLower is "transfer_materials" or "transfer_materials_between_stations")
        {
            var rawDict = ParseJsonObjectSafe(req.RawJson);
            var sourceStation = ResolveEffectiveStation(rawDict, station, "from", "sourceStation");
            var targetStation = ResolveEffectiveStation(rawDict, station, "to", "targetStation", "station");
            var sourceNode = MapContextToNodeType(sourceStation);
            var targetNode = MapContextToNodeType(targetStation);
            if (sourceNode is null || targetNode is null)
            {
                return ($"[ОШИБКА {toolLower}]: Укажите исходную (from) и целевую (to) станции.", false);
            }

            var ctx = BuildEffectiveJobContext(settings);
            var workDir = TryReadJsonString(rawDict, "workDir")
                ?? TryReadJsonString(rawDict, "outputDir")
                ?? Path.Combine(ctx.JobDirectory, $"Materials_{sourceNode.Value}_To_{targetNode.Value}");
            var target = TryReadJsonString(rawDict, "target");
            var workflowOverride = ParsePbrWorkflowToken(TryReadJsonString(rawDict, "workflow") ?? TryReadJsonString(rawDict, "targetWorkflow"));

            _appendMainLog($"[Hub Agent {step}/{maxSteps}] Сквозной перенос материалов {sourceNode.Value} -> {targetNode.Value}...");
            var res = await _liveBridge.TransferMaterialsBetweenStationsAsync(
                sourceNode.Value,
                targetNode.Value,
                settings,
                workDir,
                target,
                workflowOverride,
                CancellationToken.None,
                headlessContext: BuildBlenderHeadlessContext(settings));

            if (res.Ok)
            {
                RecordCreativeToolSuccess(targetStation, "transfer_materials", res.Output);
                AddSystemNote($"[{GetShortStationName(targetStation)} Agent {step}/{maxSteps}] {res.Output}", targetStation);
                return ($"[РЕЗУЛЬТАТ transfer_materials OK ({sourceNode.Value} -> {targetNode.Value})]: {res.Output}", false);
            }

            LastCopilotError = $"[Hub Agent/{toolLower}] {res.Error}";
            _reportCliError(LastCopilotError);
            return ($"[ОШИБКА {toolLower}]: {res.Error}", false);
        }

        // --- Scene Checkpoints & Provenance Tools (Phase 2) ---
        if (toolLower is "save_checkpoint" or "save_scene_checkpoint")
        {
            var rawDict = ParseJsonObjectSafe(req.RawJson);
            var effectiveStation = ResolveEffectiveStation(rawDict, station);
            var targetNode = MapContextToNodeType(effectiveStation);
            if (targetNode is null)
            {
                return ($"[ОШИБКА {toolLower}]: Укажите конкретную станцию для сохранения чекпоинта.", false);
            }

            var activeManifest = _getActiveManifest();
            var ctx = BuildEffectiveJobContext(settings);
            var checkpointDir = TryReadJsonString(rawDict, "checkpointDir")
                ?? TryReadJsonString(rawDict, "dir")
                ?? TryReadJsonString(rawDict, "path")
                ?? Path.Combine(ctx.JobDirectory, "checkpoints");
            var label = TryReadJsonString(rawDict, "label") ?? TryReadJsonString(rawDict, "name");
            var target = TryReadJsonString(rawDict, "target");
            var includeFbx = TryReadJsonBool(rawDict, "includeFbxSnapshot") ?? true;
            var includePose = TryReadJsonBool(rawDict, "includePoseHierarchy") ?? true;
            var includeMats = TryReadJsonBool(rawDict, "includeMaterialsSpec") ?? true;
            var allowOffline = TryReadJsonBool(rawDict, "allowOfflineSnapshotFallback") ?? true;

            var effectiveLabel = GetShortStationName(effectiveStation);
            _appendMainLog($"[{effectiveLabel} Agent {step}/{maxSteps}] Сохранение чекпоинта сцены в {checkpointDir}...");
            var cpRes = await _liveBridge.SaveSceneCheckpointAsync(
                targetNode.Value,
                settings,
                checkpointDir,
                label,
                activeManifest ?? ctx.Manifest,
                target,
                CancellationToken.None,
                headlessContext: BuildBlenderHeadlessContext(settings),
                includeFbxSnapshot: includeFbx,
                includePoseHierarchy: includePose,
                includeMaterialsSpec: includeMats,
                allowOfflineSnapshotFallback: allowOffline);

            if (cpRes.Ok && cpRes.Checkpoint is not null)
            {
                if (activeManifest is not null)
                {
                    PersistManifestSafe(activeManifest);
                }
                RecordCreativeToolSuccess(effectiveStation, "save_checkpoint", cpRes.Output);
                AddSystemNote($"[{effectiveLabel} Agent {step}/{maxSteps}] {cpRes.Output}", effectiveStation);
                return ($"[РЕЗУЛЬТАТ save_checkpoint OK]: {cpRes.Output}\nCheckpointId: {cpRes.Checkpoint.CheckpointId}\nStrategy: {cpRes.Checkpoint.Strategy}", false);
            }

            LastCopilotError = $"[{effectiveLabel} Agent/{toolLower}] {cpRes.Error}";
            _reportCliError(LastCopilotError);
            return ($"[ОШИБКА {toolLower}]: {cpRes.Error}", false);
        }

        if (toolLower is "restore_checkpoint" or "restore_scene_checkpoint")
        {
            var rawDict = ParseJsonObjectSafe(req.RawJson);
            var checkpointPath = TryReadJsonString(rawDict, "checkpointPath")
                ?? TryReadJsonString(rawDict, "path")
                ?? TryReadJsonString(rawDict, "dir");
            var checkpointId = TryReadJsonString(rawDict, "checkpointId");
            if (string.IsNullOrWhiteSpace(checkpointPath))
            {
                var ctx = BuildEffectiveJobContext(settings);
                checkpointPath = TryReadJsonString(rawDict, "checkpointDir") ?? Path.Combine(ctx.JobDirectory, "checkpoints");
            }
            if (!string.IsNullOrWhiteSpace(checkpointId)
                && Directory.Exists(checkpointPath)
                && !File.Exists(Path.Combine(checkpointPath, "checkpoint.json")))
            {
                checkpointPath = Path.Combine(checkpointPath, checkpointId);
            }

            _appendMainLog($"[{stationLabel} Agent {step}/{maxSteps}] Восстановление чекпоинта сцены ({checkpointPath})...");
            var restoreRes = await _liveBridge.RestoreSceneCheckpointAsync(
                checkpointPath,
                settings,
                _getActiveManifest(),
                CancellationToken.None,
                headlessContext: BuildBlenderHeadlessContext(settings));

            if (restoreRes.Ok && restoreRes.Checkpoint is not null)
            {
                if (_getActiveManifest() is { } activeManifest)
                {
                    PersistManifestSafe(activeManifest);
                }
                RecordCreativeToolSuccess(station, "restore_checkpoint", restoreRes.Output);
                AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] {restoreRes.Output}", station);
                return ($"[РЕЗУЛЬТАТ restore_checkpoint OK]: {restoreRes.Output}", false);
            }

            LastCopilotError = $"[{stationLabel} Agent/{toolLower}] {restoreRes.Error}";
            _reportCliError(LastCopilotError);
            return ($"[ОШИБКА {toolLower}]: {restoreRes.Error}", false);
        }

        if (toolLower is "list_checkpoints" or "list_scene_checkpoints")
        {
            var rawDict = ParseJsonObjectSafe(req.RawJson);
            var ctx = BuildEffectiveJobContext(settings);
            var checkpointDir = TryReadJsonString(rawDict, "checkpointDir")
                ?? TryReadJsonString(rawDict, "dir")
                ?? TryReadJsonString(rawDict, "path")
                ?? Path.Combine(ctx.JobDirectory, "checkpoints");

            var items = LiveBridgeService.ListSceneCheckpoints(checkpointDir);
            if (items.Count == 0)
            {
                return ($"[РЕЗУЛЬТАТ list_checkpoints]: В папке {checkpointDir} чекпоинты не найдены (0 шт.).", false);
            }

            var lines = items.Take(20).Select(c => $"- {c.CheckpointId} [{c.Station}/{c.Strategy}] label='{c.Label}' ({c.CreatedAtUtc})");
            return ($"[РЕЗУЛЬТАТ list_checkpoints]: Найдено {items.Count} чекпоинт(ов) в {checkpointDir}:\n{string.Join('\n', lines)}", false);
        }

        if (toolLower is "record_provenance" or "validate_provenance")
        {
            var rawDict = ParseJsonObjectSafe(req.RawJson);
            var activeManifest = _getActiveManifest();
            var manifest = activeManifest ?? BuildEffectiveJobContext(settings).Manifest;
            var sourceNode = TryParseNodeTypeToken(TryReadJsonString(rawDict, "sourceStation") ?? TryReadJsonString(rawDict, "from"))
                ?? manifest.Provenance.SourceStation;
            var targetNode = MapContextToNodeType(ResolveEffectiveStation(rawDict, station, "targetStation", "to", "station"))
                ?? NodeType.Blender;

            if (toolLower == "record_provenance")
            {
                var sourcePath = TryReadJsonString(rawDict, "sourceAssetPath")
                    ?? TryReadJsonString(rawDict, "assetPath")
                    ?? TryReadJsonString(rawDict, "path")
                    ?? manifest.FbxFilePath;
                var skeletonGen = TryReadJsonString(rawDict, "skeletonGeneration") ?? TryReadJsonString(rawDict, "skeleton");
                var morphs = TryReadJsonStringList(rawDict, "bakedMorphs");

                var prov = LiveBridgeService.RecordAssetProvenance(
                    manifest,
                    sourceNode,
                    targetNode,
                    sourcePath,
                    morphs,
                    activeMorphValues: null,
                    skeletonGeneration: skeletonGen);

                if (activeManifest is not null)
                {
                    PersistManifestSafe(activeManifest);
                }

                var valRes = LiveBridgeService.ValidateAssetProvenance(prov, targetNode);
                var note = $"Provenance зафиксирован: {prov.SourceStation}->{prov.TargetStation}, Normal={prov.NormalFormat}, Axes={prov.TargetUpAxis}/{prov.TargetForwardAxis}, Morphs={prov.BakedMorphs.Count}. {valRes.Summary}";
                RecordCreativeToolSuccess(station, "record_provenance", note);
                return ($"[РЕЗУЛЬТАТ record_provenance OK]: {note}", false);
            }
            else
            {
                var valRes = LiveBridgeService.ValidateAssetProvenance(manifest.Provenance, targetNode);
                var status = valRes.IsCompatible ? "COMPATIBLE" : "WARNINGS";
                return ($"[РЕЗУЛЬТАТ validate_provenance ({status})]: {valRes.Summary}", false);
            }
        }

        // --- VRAM Budget Control Tools (Phase 2) ---
        if (toolLower is "prepare_vram" or "prepare_vram_for_heavy_step" or "unload_vram")
        {
            var rawDict = ParseJsonObjectSafe(req.RawJson);
            var effectiveStation = ResolveEffectiveStation(rawDict, station);
            var targetNode = MapContextToNodeType(effectiveStation) ?? NodeType.Blender;
            var actionHint = TryReadJsonString(rawDict, "action") ?? TryReadJsonString(rawDict, "workload");
            var force = TryReadJsonBool(rawDict, "force") ?? (toolLower == "unload_vram");

            var vramRes = toolLower == "unload_vram"
                ? await _localAiService.UnloadVramWithReportAsync(
                    settings,
                    VramWorkloadKind.Heavy3DStep,
                    _appendMainLog,
                    CancellationToken.None,
                    force: force,
                    stepDetail: actionHint ?? $"{targetNode}:manual")
                : await _localAiService.PrepareVramForHeavyStepAsync(
                    settings,
                    targetNode,
                    actionHint,
                    _appendMainLog,
                    CancellationToken.None,
                    force: force);

            AddSystemNote($"[VRAM Agent {step}/{maxSteps}] {vramRes.Message}", effectiveStation);
            var tag = vramRes.Ok ? "OK" : "WARN";
            return ($"[РЕЗУЛЬТАТ {toolLower} {tag}]: Backend={vramRes.BackendUsed}, Executed={vramRes.Executed}, VerifiedEmpty={vramRes.VerifiedEmpty}. {vramRes.Message}", false);
        }

        if (toolLower == "prepare_ue5_package")
        {
            _appendMainLog($"[UE5 Agent {step}/{maxSteps}] Подготовка пакета Unreal Engine 5...");
            var ctx = BuildEffectiveJobContext(settings);
            var ueRes = await _unrealAdapter.ImportFromWorkspaceAsync(ctx, StepExecutionMode.Auto, CancellationToken.None);
            AddSystemNote($"[UE5 Agent {step}/{maxSteps}] {ueRes.Message}", CopilotContext.Unreal);
            return (ueRes.Success
                ? $"[РЕЗУЛЬТАТ prepare_ue5_package OK]: {ueRes.Message}"
                : $"[ОШИБКА prepare_ue5_package]: {ueRes.Message}", false);
        }

        if (toolLower == "prepare_unity_package")
        {
            _appendMainLog($"[Unity Agent {step}/{maxSteps}] Подготовка пакета Unity URP/HDRP...");
            var ctx = BuildEffectiveJobContext(settings);
            var unRes = await _unityAdapter.ImportFromWorkspaceAsync(ctx, StepExecutionMode.Auto, CancellationToken.None);
            AddSystemNote($"[Unity Agent {step}/{maxSteps}] {unRes.Message}", CopilotContext.Unity);
            return (unRes.Success
                ? $"[РЕЗУЛЬТАТ prepare_unity_package OK]: {unRes.Message}"
                : $"[ОШИБКА prepare_unity_package]: {unRes.Message}", false);
        }

        // --- Arbitrary Script Execution (with Undo) ---
        if (toolLower is "exec_daz" or "exec_blender" or "exec_max" or "exec_ue5")
        {
            var targetNode = toolLower switch
            {
                "exec_blender" => NodeType.Blender,
                "exec_max" => NodeType.Max3ds,
                "exec_ue5" => NodeType.Unreal,
                _ => NodeType.DAZ
            };

            _appendMainLog($"[{targetNode} Agent {step}/{maxSteps}] Выполнение кода с Undo...");
            var codeBlock = assistantMsg.Segments.Select(s => s.CodeBlock).FirstOrDefault(b => b is not null);
            var res = await _liveBridge.ExecuteInLiveEditorAsync(
                targetNode,
                req.Code,
                settings,
                CancellationToken.None,
                targetNode == NodeType.Blender ? BuildBlenderHeadlessContext(settings) : null);

            if (codeBlock is not null)
            {
                codeBlock.ExecutionSucceeded = res.Ok;
                codeBlock.ExecutionOutput = res.Ok
                    ? (string.IsNullOrWhiteSpace(res.Output) ? "Выполнено успешно (Undo сохранен)." : res.Output)
                    : $"Ошибка: {res.Error}";
            }

            if (res.Ok)
            {
                RecordCreativeToolSuccess(station, toolLower, res.Output);
                YieldFocusIfEnabled();
                var dataNote = string.IsNullOrWhiteSpace(res.DataJson) ? string.Empty : $"\nData:\n{TruncateForContext(res.DataJson, 3000)}";
                return ($"[РЕЗУЛЬТАТ {toolLower} OK]: {res.Output}{dataNote}", false);
            }

            LastCopilotError = $"[{targetNode} Agent] {res.Error}";
            _reportCliError(LastCopilotError);
            return ($"[ОШИБКА {toolLower}]: {res.Error}\nЛог: {res.Output}", false);
        }

        return ($"[ОШИБКА]: Неизвестный инструмент '{req.Tool}'.", false);
    }

    private void UpdateCreativeContextFromObservation(CopilotContext station, string dataJson)
    {
        var manifest = _getActiveManifest();
        if (manifest is null || string.IsNullOrWhiteSpace(dataJson)) return;

        try
        {
            manifest.CreativeContext ??= new CreativeContextState();
            using var doc = JsonDocument.Parse(dataJson);
            var root = doc.RootElement;

            var pluginNames = new List<string>();
            foreach (var propName in new[] { "enabledAddons", "activePlugins", "plugins", "pluginPaths", "packages" })
            {
                if (root.TryGetProperty(propName, out var arr) && arr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in arr.EnumerateArray().Take(25))
                    {
                        var val = item.ValueKind == JsonValueKind.String
                            ? item.GetString()
                            : (item.TryGetProperty("name", out var nProp) ? nProp.GetString() : null);
                        if (!string.IsNullOrWhiteSpace(val)) pluginNames.Add(val);
                    }
                }
            }

            if (pluginNames.Count > 0)
            {
                manifest.CreativeContext.DiscoveredPluginsByStation[station.ToString()] = pluginNames.Distinct().Take(25).ToList();
                PersistManifestSafe(manifest);
            }
        }
        catch
        {
            // Не прерываем пайплайн при нестандартной структуре снимка
        }
    }

    private void RecordCreativeToolSuccess(CopilotContext station, string toolName, string summary)
    {
        var manifest = _getActiveManifest();
        if (manifest is null) return;

        manifest.CreativeContext ??= new CreativeContextState();
        var cc = manifest.CreativeContext;
        var entry = $"[{GetShortStationName(station)}/{toolName}] {TruncateOneLine(summary, 160)}";

        var t = toolName.ToLowerInvariant();
        if (t.Contains("morph") || t.Contains("shape") || t.Contains("blend"))
        {
            cc.AppliedMorphsAndShapeKeys.Add(entry);
            if (cc.AppliedMorphsAndShapeKeys.Count > 15) cc.AppliedMorphsAndShapeKeys.RemoveAt(0);
        }
        else if (t.Contains("pose") || t.Contains("anim") || t.Contains("keyframe") || t.Contains("bio_transition"))
        {
            cc.AnimationAndPoseNotes.Add(entry);
            if (cc.AnimationAndPoseNotes.Count > 15) cc.AnimationAndPoseNotes.RemoveAt(0);
        }
        else if (t.Contains("material") || t.Contains("texture") || t.Contains("pbr"))
        {
            cc.MaterialAndLightingEdits.Add(entry);
            if (cc.MaterialAndLightingEdits.Count > 15) cc.MaterialAndLightingEdits.RemoveAt(0);
        }
        else
        {
            cc.StationWorkLog.Add(entry);
            if (cc.StationWorkLog.Count > 20) cc.StationWorkLog.RemoveAt(0);
        }

        PersistManifestSafe(manifest);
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
            case "unreal":
            case "ue5":
            case "unreal engine":
            case "unreal engine 5":
                target = CopilotContext.Unreal;
                return true;
            case "unity":
            case "unity3d":
            case "urp":
            case "hdrp":
                target = CopilotContext.Unity;
                return true;
            default:
                target = CopilotContext.General;
                return false;
        }
    }

    private static NodeType? MapContextToNodeType(CopilotContext station) => station switch
    {
        CopilotContext.DAZ => NodeType.DAZ,
        CopilotContext.Blender => NodeType.Blender,
        CopilotContext.Max3ds => NodeType.Max3ds,
        CopilotContext.ModKit => NodeType.ModKit,
        CopilotContext.Unreal => NodeType.Unreal,
        CopilotContext.Unity => NodeType.Unity,
        _ => null
    };

    private static void RunOnUiThread(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            action();
            return;
        }

        dispatcher.InvokeAsync(action);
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
        LatestAgentOutputText = text;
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

    public static string ResolveQaViewsOutputDir(AppSettings settings, PipelineManifest? manifest)
    {
        var assetSlug = string.IsNullOrWhiteSpace(manifest?.AssetName)
            ? "Live_QA"
            : Regex.Replace(manifest.AssetName.Trim(), @"[^A-Za-z0-9_\-]+", "_").Trim('_');
        if (string.IsNullOrWhiteSpace(assetSlug))
        {
            assetSlug = "Live_QA";
        }
        return Path.Combine(settings.StagingDir, assetSlug, "qa_views");
    }

    public static string ResolveHeadlessSceneBlendPath(AppSettings settings, PipelineManifest? manifest)
    {
        var stagingRoot = string.IsNullOrWhiteSpace(settings.StagingDir)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Universal3DHub", "Staging")
            : settings.StagingDir;

        var assetSlug = string.IsNullOrWhiteSpace(manifest?.AssetName)
            ? string.Empty
            : Regex.Replace(manifest.AssetName.Trim(), @"[^A-Za-z0-9_\-]+", "_").Trim('_');

        if (string.IsNullOrWhiteSpace(assetSlug))
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Universal3DHub",
                "Headless",
                "default_scene.blend");
        }

        return Path.Combine(stagingRoot, assetSlug, "headless_scene.blend");
    }

    private BlenderHeadlessContext BuildBlenderHeadlessContext(AppSettings settings)
    {
        var manifest = _getActiveManifest();
        var scenePath = ResolveHeadlessSceneBlendPath(settings, manifest);
        var seedFbx = !string.IsNullOrWhiteSpace(manifest?.FbxFilePath) && File.Exists(manifest.FbxFilePath)
            ? manifest.FbxFilePath
            : null;

        if (seedFbx is null)
        {
            var draft = _getDraftAssetInfo();
            if (!string.IsNullOrWhiteSpace(draft.SourceFbxPath) && File.Exists(draft.SourceFbxPath))
            {
                seedFbx = draft.SourceFbxPath;
            }
        }

        return new BlenderHeadlessContext(scenePath, seedFbx);
    }

    public static string BuildQaVlmObservationPrompt(
        CopilotContext station,
        string? target,
        string? focus,
        IReadOnlyList<QaCapturedView> capturedViews,
        bool hasCollageAttached)
    {
        var lines = new List<string>
        {
            $"[РЕЗУЛЬТАТ render_qa_check ({GetShortStationName(station)})]: снято ракурсов = {capturedViews.Count}."
        };

        if (!string.IsNullOrWhiteSpace(target))
        {
            lines.Add($"Цель: {target}");
        }
        if (!string.IsNullOrWhiteSpace(focus))
        {
            lines.Add($"Критерий проверки: {focus}");
        }

        foreach (var v in capturedViews)
        {
            lines.Add($"- {v.View}: {v.Path}");
        }

        lines.Add(hasCollageAttached
            ? "Коллаж 2x2 (FRONT / SIDE_R / BACK / TOP_3Q) прикреплён к этому сообщению для VLM-анализа. Проверь геометрию, отсутствие просвечивания/клиппинга, позу и контакт с полом: если есть дефекты — вызови исправляющий agent_tool, если всё чисто — дай финальный вердикт пользователю."
            : "VLM-коллаж не прикреплён (проверь VlmModelName в настройках или открой PNG по путям выше). Сформулируй вывод или следующий шаг.");

        return string.Join('\n', lines);
    }

    public async Task<(string Observation, bool HandoffTriggered)> ExecuteGeneratePbrTextureToolAsync(
        string rawJson,
        CopilotContext station,
        AppSettings settings,
        int step = 1,
        int maxSteps = 1)
    {
        var stationLabel = GetShortStationName(station);
        var effectiveCtx = BuildEffectiveJobContext(settings);
        var defaultTexDir = !string.IsNullOrWhiteSpace(effectiveCtx.Manifest.TexturesDir)
            ? effectiveCtx.Manifest.TexturesDir
            : Path.Combine(effectiveCtx.JobDirectory, "Textures");

        var (request, rawDict) = ParseGenerativeTextureRequest(
            rawJson,
            defaultTexDir,
            effectiveCtx.Manifest.AssetName,
            settings);

        if (string.IsNullOrWhiteSpace(request.Prompt))
        {
            return ("[ОШИБКА generate_pbr_texture]: Не указан параметр 'prompt' с описанием материала/текстуры.", false);
        }

        if (settings.UnloadAiBeforeSdGeneration)
        {
            _appendMainLog($"[{stationLabel} Agent {step}/{maxSteps}] Освобождение VRAM от LLM/VLM перед запуском локального SD/Flux...");
            await _localAiService.UnloadVramModelAsync(settings, _appendMainLog, CancellationToken.None, force: true);
        }

        _appendMainLog($"[{stationLabel} Agent {step}/{maxSteps}] Локальная генерация PBR-текстур ({request.Width}x{request.Height}, hint={request.MaterialHint})...");
        var genResult = await _generativeTexture.GenerateAndValidateAsync(request, settings, _appendMainLog, CancellationToken.None);
        if (!genResult.Ok)
        {
            LastCopilotError = $"[{stationLabel} Agent/generate_pbr_texture] {genResult.Error}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] Ошибка generate_pbr_texture: {genResult.Error}", station);
            return ($"[ОШИБКА generate_pbr_texture]: {genResult.Error}", false);
        }

        var lines = new List<string>
        {
            $"[РЕЗУЛЬТАТ generate_pbr_texture OK ({genResult.BackendUsed})]: Ассет='{request.AssetName}', Diffuse={genResult.DiffusePath}"
        };
        if (!string.IsNullOrWhiteSpace(genResult.NormalPath)) lines.Add($"- Normal (OpenGL): {genResult.NormalPath}");
        if (!string.IsNullOrWhiteSpace(genResult.RoughnessPath)) lines.Add($"- Roughness: {genResult.RoughnessPath}");
        if (!string.IsNullOrWhiteSpace(genResult.MetallicPath)) lines.Add($"- Metallic: {genResult.MetallicPath}");
        if (!string.IsNullOrWhiteSpace(genResult.AoPath)) lines.Add($"- AO: {genResult.AoPath}");
        if (genResult.ValidationReport is not null)
        {
            lines.Add($"- Валидация: {genResult.ValidationReport.Summary}");
        }

        // Опциональная упаковка под целевой движок (UE5 / inZOI / Unity)
        var convertForTarget = TryReadJsonBool(rawDict, "convertForTarget");
        var explicitProfile = TryReadJsonString(rawDict, "targetProfile");
        if (convertForTarget == true || !string.IsNullOrWhiteSpace(explicitProfile))
        {
            var targetProfile = ParseTargetTextureProfile(explicitProfile, settings.TextureProfile);
            var texContext = new JobContext
            {
                JobDirectory = request.OutputDir,
                ManifestPath = effectiveCtx.ManifestPath,
                Manifest = new PipelineManifest
                {
                    JobId = effectiveCtx.Manifest.JobId,
                    AssetName = request.AssetName,
                    AssetType = effectiveCtx.Manifest.AssetType,
                    Direction = effectiveCtx.Manifest.Direction,
                    TexturesDir = request.OutputDir
                },
                Settings = settings,
                Log = _appendMainLog,
                ReportCliError = _reportCliError
            };

            var converted = _texturePipeline.ProcessForTarget(texContext, targetProfile);
            lines.Add($"- Конвертация {targetProfile}: Diffuse={converted.ConvertedDiffuseCount}, Normal={converted.ConvertedNormalCount}, Packed={converted.PackedOrmCount}, Mask={converted.ConvertedMaskCount}.");
        }

        // Опциональное авто-применение сгенерированных карт к сцене Blender или DAZ Studio
        var applyFlag = TryReadJsonBool(rawDict, "applyToTarget");
        var hasTargetFilter = !string.IsNullOrWhiteSpace(TryReadJsonString(rawDict, "target"))
            || !string.IsNullOrWhiteSpace(TryReadJsonString(rawDict, "targetCategory"))
            || !string.IsNullOrWhiteSpace(TryReadJsonString(rawDict, "slotPattern"))
            || !string.IsNullOrWhiteSpace(TryReadJsonString(rawDict, "material"))
            || !string.IsNullOrWhiteSpace(TryReadJsonString(rawDict, "slot"));

        var shouldApply = (applyFlag == true || (applyFlag is null && hasTargetFilter))
            && (station == CopilotContext.Blender || station == CopilotContext.DAZ);

        if (shouldApply && !string.IsNullOrWhiteSpace(genResult.DiffusePath))
        {
            var swapDict = new Dictionary<string, object?>(rawDict, StringComparer.OrdinalIgnoreCase)
            {
                ["diffusePath"] = genResult.DiffusePath
            };
            if (!string.IsNullOrWhiteSpace(genResult.NormalPath)) swapDict["normalPath"] = genResult.NormalPath;
            if (!string.IsNullOrWhiteSpace(genResult.RoughnessPath)) swapDict["roughnessPath"] = genResult.RoughnessPath;
            if (!string.IsNullOrWhiteSpace(genResult.MetallicPath)) swapDict["metallicPath"] = genResult.MetallicPath;
            if (!string.IsNullOrWhiteSpace(genResult.AoPath)) swapDict["aoPath"] = genResult.AoPath;

            if (station == CopilotContext.Blender)
            {
                var headlessCtx = BuildBlenderHeadlessContext(settings);
                var jobDir = !string.IsNullOrWhiteSpace(headlessCtx.SceneBlendPath)
                    ? Path.GetDirectoryName(headlessCtx.SceneBlendPath)
                    : null;
                var payload = LiveBridgeService.BuildBlenderMaterialSwapPayload(swapDict, jobDir);
                var applyRes = await _liveBridge.ExecuteBlenderStructuredActionAsync(
                    payload,
                    settings,
                    CancellationToken.None,
                    headlessContext: headlessCtx);

                lines.Add(applyRes.Ok
                    ? $"- Blender material_texture_swap OK: {applyRes.Output}"
                    : $"- Blender material_texture_swap ошибка: {applyRes.Error}");
            }
            else if (station == CopilotContext.DAZ)
            {
                var payload = LiveBridgeService.BuildDazMaterialSwapPayload(swapDict);
                var applyRes = await _liveBridge.ExecuteDazStructuredActionAsync(payload, settings, CancellationToken.None);

                lines.Add(applyRes.Ok
                    ? $"- DAZ set_surface_material OK: {applyRes.Output}"
                    : $"- DAZ set_surface_material ошибка: {applyRes.Error}");
            }
        }

        var fullMessage = string.Join('\n', lines);
        RecordCreativeToolSuccess(station, "generate_pbr_texture", fullMessage);
        AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] PBR-текстуры сгенерированы ({request.AssetName}, {genResult.OutputFiles.Count} файлов).", station);
        return (fullMessage, false);
    }

    public async Task<(string Observation, bool StopLoop)> ExecuteAgentToolJsonAsync(
        CopilotContext station,
        string markdownOrJson,
        AppSettings? settingsOverride = null,
        int step = 1,
        int maxSteps = 1)
    {
        var req = TryParseAgentToolRequest(markdownOrJson)
            ?? ParseAgentToolJson(markdownOrJson.Trim());
        if (req is null)
        {
            return ("[ОШИБКА]: Не удалось распознать JSON-интент agent_tool.", false);
        }

        var settings = settingsOverride ?? _getSettings();
        var dummyAssistant = new CopilotChatMessage
        {
            Role = "assistant",
            Context = station,
            RawText = markdownOrJson,
            Segments = ParseMessageSegments(markdownOrJson, station)
        };

        return await ExecuteAgentToolAsync(station, req, step, maxSteps, settings, dummyAssistant);
    }

    public async Task<(string Observation, bool StopLoop)> ExecuteSolveBioTransitionToolAsync(
        string rawJson,
        CopilotContext station,
        AppSettings settings,
        int step = 1,
        int maxSteps = 1)
    {
        BioTransitionRequest? request;
        Dictionary<string, object?> rawDict;
        try
        {
            rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(rawJson) ?? [];
            request = JsonSerializer.Deserialize<BioTransitionRequest>(rawJson, BioSolverJsonOptions);
        }
        catch (Exception ex)
        {
            return ($"[ОШИБКА solve_bio_transition]: Некорректный JSON-контракт: {ex.Message}", false);
        }

        if (request is null)
        {
            return ("[ОШИБКА solve_bio_transition]: Пустой JSON-запрос solve_bio_transition.", false);
        }

        var effectiveStation = station;
        var stationOverrideRaw = TryReadJsonString(rawDict, "station");
        if (!string.IsNullOrWhiteSpace(stationOverrideRaw)
            && TryParseTargetContext(stationOverrideRaw, out var parsedStation))
        {
            effectiveStation = parsedStation;
        }

        NodeType? targetNode = effectiveStation switch
        {
            CopilotContext.DAZ => NodeType.DAZ,
            CopilotContext.Blender => NodeType.Blender,
            CopilotContext.Max3ds => NodeType.Max3ds,
            CopilotContext.Unreal => NodeType.Unreal,
            CopilotContext.Unity => NodeType.Unity,
            _ => null
        };

        var stationLabel = GetShortStationName(effectiveStation);
        if (targetNode is null)
        {
            return ($"[ОШИБКА solve_bio_transition]: Солвер поддерживается только на 5 активных станциях (DAZ, Blender, 3ds Max, Unreal UE5, Unity). Текущая станция: {stationLabel}. Выберите станцию или передайте эстафету через `request_hub_handoff`.", false);
        }

        var mappingPath = ResolveBoneMappingPath(settings, TryReadJsonString(rawDict, "bone_mapping_path") ?? TryReadJsonString(rawDict, "boneMappingPath"));
        if (string.IsNullOrWhiteSpace(mappingPath) || !File.Exists(mappingPath))
        {
            return ("[ОШИБКА solve_bio_transition]: Файл соответствия костей `bone_mapping.json` не найден.", false);
        }

        var targetArmature = TryReadJsonString(rawDict, "target")
            ?? TryReadJsonString(rawDict, "armature")
            ?? TryReadJsonString(rawDict, "armature_name")
            ?? TryReadJsonString(rawDict, "armatureName");
        var clearRange = TryReadJsonBool(rawDict, "clear_range")
            ?? TryReadJsonBool(rawDict, "clearRange")
            ?? true;
        var skeletonHint = ResolveSolveBioSkeletonHint(rawDict, effectiveStation, _getActiveManifest());

        if (settings.UnloadModelBeforeHeavy3DStep)
        {
            _appendMainLog($"[{stationLabel} Agent {step}/{maxSteps}] Проверка выгрузки VRAM перед solve_bio_transition...");
            await _localAiService.UnloadVramModelAsync(settings, _appendMainLog, CancellationToken.None);
        }

        var headlessCtx = targetNode.Value == NodeType.Blender
            ? BuildBlenderHeadlessContext(settings)
            : null;

        _appendMainLog($"[{stationLabel} Agent {step}/{maxSteps}] Захват иерархии позы (capture_scene_pose_hierarchy)...");
        var captureRes = await _liveBridge.CaptureScenePoseHierarchyAsync(
            targetNode.Value,
            settings,
            skeletonHint,
            targetArmature,
            CancellationToken.None,
            headlessCtx);

        if (!captureRes.Ok || captureRes.Hierarchy is null)
        {
            var errDetail = string.IsNullOrWhiteSpace(captureRes.Error) ? "Станция не вернула иерархию сцены." : captureRes.Error;
            LastCopilotError = $"[{stationLabel} Agent/solve_bio_transition/capture] {errDetail}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] Ошибка захвата сцены для solve_bio_transition: {errDetail}", effectiveStation);
            return ($"[ОШИБКА solve_bio_transition / capture_scene_pose_hierarchy]: {errDetail}", false);
        }

        BakedAnimationTrack bakedTrack;
        try
        {
            var mappingDoc = _boneMappingService.LoadMapping(mappingPath);
            if (!string.IsNullOrWhiteSpace(request.Archetype)
                && (string.IsNullOrWhiteSpace(captureRes.Hierarchy.Archetype)
                    || string.Equals(captureRes.Hierarchy.Archetype, "humanoid", StringComparison.OrdinalIgnoreCase)))
            {
                captureRes.Hierarchy.Archetype = request.Archetype;
            }

            bakedTrack = _animationSolver.SolveTransition(request, captureRes.Hierarchy, targetHierarchy: null, mappingDoc);
            if (bakedTrack.Station != targetNode.Value)
            {
                bakedTrack = _animationSolver.ConvertTrackForStation(bakedTrack, targetNode.Value, mappingDoc, bakedTrack.SkeletonType);
            }
        }
        catch (Exception ex)
        {
            LastCopilotError = $"[{stationLabel} Agent/solve_bio_transition/solve] {ex.Message}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] Ошибка расчёта solve_bio_transition: {ex.Message}", effectiveStation);
            return ($"[ОШИБКА solve_bio_transition / solver]: {ex.Message}", false);
        }

        var resolvedTargetName = !string.IsNullOrWhiteSpace(targetArmature)
            ? targetArmature
            : captureRes.Hierarchy.ArmatureName;

        _appendMainLog($"[{stationLabel} Agent {step}/{maxSteps}] Запекание {bakedTrack.Frames.Count} кадров ({bakedTrack.SolveTimeMs.ToString("F2", CultureInfo.InvariantCulture)} мс) в сцену...");
        var applyRes = await _liveBridge.ApplyBakedAnimationAsync(
            targetNode.Value,
            bakedTrack,
            settings,
            resolvedTargetName,
            clearRange,
            CancellationToken.None,
            headlessCtx);

        if (!applyRes.Ok)
        {
            var applyErr = string.IsNullOrWhiteSpace(applyRes.Error) ? "Станция отклонила apply_baked_animation." : applyRes.Error;
            LastCopilotError = $"[{stationLabel} Agent/solve_bio_transition/apply] {applyErr}";
            _reportCliError(LastCopilotError);
            AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] Ошибка запекания solve_bio_transition: {applyErr}", effectiveStation);
            return ($"[ОШИБКА solve_bio_transition / apply_baked_animation]: {applyErr}", false);
        }

        var frameCount = bakedTrack.Frames.Count;
        var boneCount = bakedTrack.Frames.SelectMany(f => f.Bones.Keys).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var socketCount = bakedTrack.Frames.SelectMany(f => f.Props.Keys).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var morphCount = bakedTrack.Frames.SelectMany(f => f.Morphs.Keys).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var calibratedCount = bakedTrack.CalibratedBoneLengthsCm.Count;
        var solveMsText = bakedTrack.SolveTimeMs.ToString("F2", CultureInfo.InvariantCulture);

        var summaryLine =
            $"Станция={stationLabel} ({bakedTrack.SkeletonType}, scale={bakedTrack.UnitScaleFromCm.ToString("0.###", CultureInfo.InvariantCulture)}, {bakedTrack.RotationFormat}) | " +
            $"Кадров={frameCount} ({bakedTrack.StartFrame}..{bakedTrack.EndFrame} @ {bakedTrack.Fps} FPS) | " +
            $"Костей={boneCount} (откалибровано={calibratedCount}) | " +
            $"Сокетов={socketCount} | Морфов/JCM={morphCount} | Расчёт={solveMsText} мс";

        RecordCreativeToolSuccess(effectiveStation, "solve_bio_transition", summaryLine);
        AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] solve_bio_transition OK: {summaryLine}", effectiveStation);
        YieldFocusIfEnabled();

        var warnLine = bakedTrack.Warnings.Count > 0
            ? $"\nПредупреждения солвера: {string.Join("; ", bakedTrack.Warnings)}"
            : string.Empty;
        var bridgeLine = string.IsNullOrWhiteSpace(applyRes.Output)
            ? string.Empty
            : $"\nОтвет моста: {applyRes.Output}";

        return ($"[РЕЗУЛЬТАТ solve_bio_transition OK]: {summaryLine}{warnLine}{bridgeLine}", false);
    }

    private static string? ResolveBoneMappingPath(AppSettings settings, string? explicitPath = null)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath) && File.Exists(explicitPath))
        {
            return explicitPath;
        }
        if (!string.IsNullOrWhiteSpace(settings.BoneMappingFilePath) && File.Exists(settings.BoneMappingFilePath))
        {
            return settings.BoneMappingFilePath;
        }

        var workspaceCandidate = Path.Combine(settings.WorkspaceRoot, "bone_mapping.json");
        if (File.Exists(workspaceCandidate))
        {
            return workspaceCandidate;
        }

        var baseCandidate = Path.Combine(AppContext.BaseDirectory, "bone_mapping.json");
        if (File.Exists(baseCandidate))
        {
            return baseCandidate;
        }

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "bone_mapping.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }

        return null;
    }

    private static SkeletonType ResolveSolveBioSkeletonHint(
        IReadOnlyDictionary<string, object?> rawDict,
        CopilotContext station,
        PipelineManifest? manifest)
    {
        var rawSkel = TryReadJsonString(rawDict, "skeleton")
            ?? TryReadJsonString(rawDict, "skeleton_type")
            ?? TryReadJsonString(rawDict, "skeletonType");
        if (!string.IsNullOrWhiteSpace(rawSkel))
        {
            if (Enum.TryParse<SkeletonType>(rawSkel.Trim(), ignoreCase: true, out var parsedEnum)
                && parsedEnum != SkeletonType.None)
            {
                return parsedEnum;
            }
            if (BoneMappingService.TryParseGenesisSkeleton(rawSkel, out var parsedGenesis))
            {
                return parsedGenesis;
            }
            var low = rawSkel.Trim().ToLowerInvariant();
            if (low.Contains("ue5") || low.Contains("unreal") || low.Contains("mannequin")) return SkeletonType.Ue5Mannequin;
            if (low.Contains("unity") || low.Contains("humanoid")) return SkeletonType.UnityHumanoid;
            if (low.Contains("inzoi")) return SkeletonType.InzoiBase;
        }

        if (station == CopilotContext.Unreal) return SkeletonType.Ue5Mannequin;
        if (station == CopilotContext.Unity) return SkeletonType.UnityHumanoid;

        if (manifest is not null)
        {
            if (manifest.CurrentSkeleton != SkeletonType.None) return manifest.CurrentSkeleton;
            if (manifest.TargetSkeleton != SkeletonType.None) return manifest.TargetSkeleton;
        }

        return SkeletonType.Genesis8Female;
    }

    public static (GenerativeTextureRequest Request, Dictionary<string, object?> RawFields) ParseGenerativeTextureRequest(
        string rawJson,
        string defaultOutputDir,
        string? defaultAssetName,
        AppSettings settings)
    {
        Dictionary<string, object?> rawDict;
        try
        {
            rawDict = JsonSerializer.Deserialize<Dictionary<string, object?>>(rawJson) ?? [];
        }
        catch
        {
            rawDict = [];
        }

        var sizeOverride = TryReadJsonInt(rawDict, "size");
        var rawWidth = TryReadJsonInt(rawDict, "width") ?? sizeOverride ?? settings.LocalSdDefaultSize;
        var rawHeight = TryReadJsonInt(rawDict, "height") ?? sizeOverride ?? settings.LocalSdDefaultSize;

        var req = new GenerativeTextureRequest
        {
            Prompt = TryReadJsonString(rawDict, "prompt")
                ?? TryReadJsonString(rawDict, "query")
                ?? string.Empty,
            NegativePrompt = TryReadJsonString(rawDict, "negativePrompt")
                ?? TryReadJsonString(rawDict, "negative_prompt")
                ?? "blurry, watermark, text, logo, seams, border, vignette, shadow",
            AssetName = TryReadJsonString(rawDict, "assetName")
                ?? (string.IsNullOrWhiteSpace(defaultAssetName) ? "Generated_Material" : defaultAssetName),
            OutputDir = TryReadJsonString(rawDict, "outputDir")
                ?? defaultOutputDir,
            Width = AppSettings.NormalizeSdResolution(rawWidth),
            Height = AppSettings.NormalizeSdResolution(rawHeight),
            Steps = AppSettings.NormalizeSdSteps(TryReadJsonInt(rawDict, "steps") ?? settings.LocalSdSteps),
            CfgScale = TryReadJsonDouble(rawDict, "cfgScale") ?? 6.5,
            Seed = TryReadJsonLong(rawDict, "seed") ?? -1,
            SeamlessTiling = TryReadJsonBool(rawDict, "seamless") ?? TryReadJsonBool(rawDict, "seamlessTiling") ?? true,
            GeneratePbrMaps = TryReadJsonBool(rawDict, "generatePbrMaps") ?? true,
            MaterialHint = TryReadJsonString(rawDict, "materialHint")
                ?? TryReadJsonString(rawDict, "preset")
                ?? "fabric",
            BackendOverride = TryReadJsonString(rawDict, "backend"),
            SdBaseUrlOverride = TryReadJsonString(rawDict, "sdUrl") ?? TryReadJsonString(rawDict, "baseUrl"),
            CheckpointOrWorkflow = TryReadJsonString(rawDict, "checkpoint") ?? TryReadJsonString(rawDict, "checkpointOrWorkflow")
        };

        return (req, rawDict);
    }

    private static Dictionary<string, object?> ParseJsonObjectSafe(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson)) return [];
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, object?>>(rawJson) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private static CopilotContext ResolveEffectiveStation(
        IReadOnlyDictionary<string, object?> dict,
        CopilotContext fallbackStation,
        params string[] keys)
    {
        var searchKeys = keys.Length > 0 ? keys : ["station", "targetStation"];
        foreach (var key in searchKeys)
        {
            var raw = TryReadJsonString(dict, key);
            if (!string.IsNullOrWhiteSpace(raw) && TryParseTargetContext(raw, out var parsed))
            {
                return parsed;
            }
        }
        return fallbackStation;
    }

    private static NodeType? TryParseNodeTypeToken(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (TryParseTargetContext(raw, out var ctx))
        {
            return MapContextToNodeType(ctx);
        }
        return Enum.TryParse<NodeType>(raw.Trim(), ignoreCase: true, out var parsed) && parsed != NodeType.LocalAI
            ? parsed
            : null;
    }

    private static PbrWorkflow? ParsePbrWorkflowToken(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var norm = raw.Trim().ToLowerInvariant();
        if (norm.Contains("spec") || norm.Contains("gloss")) return PbrWorkflow.SpecGloss;
        if (norm.Contains("metal") || norm.Contains("rough")) return PbrWorkflow.MetalRough;
        return null;
    }

    private static List<string>? TryReadJsonStringList(IReadOnlyDictionary<string, object?> dict, string key)
    {
        if (!TryGetJsonValueCaseInsensitive(dict, key, out var raw) || raw is null) return null;
        if (raw is JsonElement el)
        {
            if (el.ValueKind == JsonValueKind.Array)
            {
                return el.EnumerateArray()
                    .Select(item => item.ValueKind == JsonValueKind.String ? item.GetString() : item.ToString())
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Cast<string>()
                    .ToList();
            }
            if (el.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(el.GetString()))
            {
                return el.GetString()!
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList();
            }
        }
        return null;
    }

    private static TargetTextureProfile ParseTargetTextureProfile(string? raw, TargetTextureProfile fallback)
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        var norm = raw.Trim().ToLowerInvariant();
        if (norm is "ue5" or "inzoi" or "ue5_inzoi" or "ue5inzoi" or "modkit") return TargetTextureProfile.Ue5Inzoi;
        if (norm is "hdrp" or "unity_hdrp" or "unityhdrp") return TargetTextureProfile.UnityHdrp;
        if (norm is "urp" or "unity" or "unity_urp" or "unityurp") return TargetTextureProfile.UnityUrp;
        return fallback;
    }

    private static string? TryReadJsonString(IReadOnlyDictionary<string, object?> dict, string key)
    {
        if (!TryGetJsonValueCaseInsensitive(dict, key, out var raw) || raw is null) return null;
        if (raw is JsonElement el)
        {
            return el.ValueKind switch
            {
                JsonValueKind.String => el.GetString(),
                JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => el.ToString(),
                _ => null
            };
        }
        return raw.ToString();
    }

    private static bool? TryReadJsonBool(IReadOnlyDictionary<string, object?> dict, string key)
    {
        if (!TryGetJsonValueCaseInsensitive(dict, key, out var raw) || raw is null) return null;
        if (raw is bool b) return b;
        if (raw is JsonElement el)
        {
            if (el.ValueKind == JsonValueKind.True) return true;
            if (el.ValueKind == JsonValueKind.False) return false;
            if (el.ValueKind == JsonValueKind.String && bool.TryParse(el.GetString(), out var parsed)) return parsed;
            return null;
        }
        return bool.TryParse(raw.ToString(), out var sParsed) ? sParsed : null;
    }

    private static int? TryReadJsonInt(IReadOnlyDictionary<string, object?> dict, string key)
    {
        if (!TryGetJsonValueCaseInsensitive(dict, key, out var raw) || raw is null) return null;
        if (raw is int i) return i;
        if (raw is long l) return (int)l;
        if (raw is JsonElement el)
        {
            if (el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out var parsed)) return parsed;
            if (el.ValueKind == JsonValueKind.String && int.TryParse(el.GetString(), out var strParsed)) return strParsed;
            return null;
        }
        return int.TryParse(raw.ToString(), out var p) ? p : null;
    }

    private static long? TryReadJsonLong(IReadOnlyDictionary<string, object?> dict, string key)
    {
        if (!TryGetJsonValueCaseInsensitive(dict, key, out var raw) || raw is null) return null;
        if (raw is long l) return l;
        if (raw is int i) return i;
        if (raw is JsonElement el)
        {
            if (el.ValueKind == JsonValueKind.Number && el.TryGetInt64(out var parsed)) return parsed;
            if (el.ValueKind == JsonValueKind.String && long.TryParse(el.GetString(), out var strParsed)) return strParsed;
            return null;
        }
        return long.TryParse(raw.ToString(), out var p) ? p : null;
    }

    private static double? TryReadJsonDouble(IReadOnlyDictionary<string, object?> dict, string key)
    {
        if (!TryGetJsonValueCaseInsensitive(dict, key, out var raw) || raw is null) return null;
        if (raw is double d) return d;
        if (raw is JsonElement el)
        {
            if (el.ValueKind == JsonValueKind.Number && el.TryGetDouble(out var parsed)) return parsed;
            if (el.ValueKind == JsonValueKind.String && double.TryParse(el.GetString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var strParsed)) return strParsed;
            return null;
        }
        return double.TryParse(raw.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var p) ? p : null;
    }

    private static bool TryGetJsonValueCaseInsensitive(IReadOnlyDictionary<string, object?> dict, string key, out object? value)
    {
        if (dict.TryGetValue(key, out value)) return true;
        foreach (var kv in dict)
        {
            if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                value = kv.Value;
                return true;
            }
        }
        value = null;
        return false;
    }

    public static string BuildAgentToolSignature(string tool, string rawJson)
    {
        var normalizedTool = (tool ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return normalizedTool;
        }

        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream))
            {
                WriteCanonicalJsonElement(writer, doc.RootElement, isRootObject: true);
            }

            return $"{normalizedTool}|{System.Text.Encoding.UTF8.GetString(stream.ToArray())}";
        }
        catch
        {
            var normalizedRaw = Regex.Replace(rawJson.Trim(), @"\s+", " ");
            return $"{normalizedTool}|{normalizedRaw}";
        }
    }

    public static (string Signature, int RepeatCount, bool IsDuplicateLoop, bool ShouldBreakLoop) EvaluateConsecutiveToolCall(
        string tool,
        string rawJson,
        string? previousSignature,
        int previousRepeatCount)
    {
        var signature = BuildAgentToolSignature(tool, rawJson);
        if (!string.IsNullOrEmpty(signature) && string.Equals(signature, previousSignature, StringComparison.Ordinal))
        {
            var nextCount = previousRepeatCount + 1;
            return (signature, nextCount, IsDuplicateLoop: true, ShouldBreakLoop: nextCount >= 3);
        }

        return (signature, RepeatCount: 1, IsDuplicateLoop: false, ShouldBreakLoop: false);
    }

    private static void WriteCanonicalJsonElement(Utf8JsonWriter writer, JsonElement element, bool isRootObject = false)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var prop in element.EnumerateObject().OrderBy(p => p.Name, StringComparer.Ordinal))
                {
                    if (isRootObject && string.Equals(prop.Name, "tool", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    writer.WritePropertyName(prop.Name);
                    WriteCanonicalJsonElement(writer, prop.Value);
                }
                writer.WriteEndObject();
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in element.EnumerateArray())
                {
                    WriteCanonicalJsonElement(writer, item);
                }
                writer.WriteEndArray();
                break;

            case JsonValueKind.String:
                writer.WriteStringValue((element.GetString() ?? string.Empty).Trim());
                break;

            default:
                element.WriteTo(writer);
                break;
        }
    }

    private static AgentToolRequest? TryParseAgentToolRequest(string markdown)
    {
        var match = AgentToolFenceRegex().Match(markdown);
        if (match.Success)
        {
            return ParseAgentToolJson(match.Groups[1].Value.Trim());
        }

        foreach (Match codeMatch in CodeFenceRegex().Matches(markdown))
        {
            var lang = codeMatch.Groups[1].Value.Trim();
            if (!string.IsNullOrWhiteSpace(lang)
                && !lang.Equals("json", StringComparison.OrdinalIgnoreCase)
                && !lang.Equals("json5", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var candidate = ParseAgentToolJson(codeMatch.Groups[2].Value.Trim());
            if (candidate is not null
                && string.Equals(candidate.Tool, "solve_bio_transition", StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        return null;
    }

    private static AgentToolRequest? ParseAgentToolJson(string jsonText)
    {
        if (string.IsNullOrWhiteSpace(jsonText))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(jsonText);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var tool = root.TryGetProperty("tool", out var tProp) && tProp.ValueKind == JsonValueKind.String
                ? tProp.GetString() ?? string.Empty
                : string.Empty;

            if (string.IsNullOrWhiteSpace(tool) && root.TryGetProperty("action", out var aProp) && aProp.ValueKind == JsonValueKind.String)
            {
                var action = aProp.GetString()?.Trim() ?? string.Empty;
                if (string.Equals(action, "solve_bio_transition", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(action, "solve_bio", StringComparison.OrdinalIgnoreCase))
                {
                    tool = "solve_bio_transition";
                }
            }

            var query = root.TryGetProperty("query", out var qProp) && qProp.ValueKind == JsonValueKind.String
                ? qProp.GetString() ?? string.Empty
                : string.Empty;
            var code = root.TryGetProperty("code", out var cProp) && cProp.ValueKind == JsonValueKind.String
                ? cProp.GetString() ?? string.Empty
                : string.Empty;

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
            var settings = _getSettings();
            var res = await _liveBridge.ExecuteInLiveEditorAsync(
                block.TargetTool,
                block.Code,
                settings,
                CancellationToken.None,
                block.TargetTool == NodeType.Blender ? BuildBlenderHeadlessContext(settings) : null);

            block.ExecutionSucceeded = res.Ok;
            if (res.Ok)
            {
                block.ExecutionOutput = string.IsNullOrWhiteSpace(res.Output)
                    ? "Выполнено успешно (шаг Undo создан)."
                    : res.Output;
                _appendMainLog($"[LiveBridge/{block.TargetTool}] Скрипт выполнен успешно.");
                YieldFocusIfEnabled();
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

    private void YieldFocusIfEnabled()
    {
        if (_getSettings().AutoYieldTo3DEditor)
        {
            _yieldFocusTo3D?.Invoke();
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
        UnrealOnline = status.UnrealOnline;
        UnityOnline = status.UnityOnline;

        var blenderBadge = !status.BlenderOnline
            ? "OFF"
            : status.BlenderDetail.Contains("Headless", StringComparison.OrdinalIgnoreCase)
                ? (status.BlenderDetail.Contains(":17346", StringComparison.OrdinalIgnoreCase) ? "Headless+Live" : "Headless")
                : "ON";

        BridgeStatusSummary =
            $"Blender: {blenderBadge} | " +
            $"Max: {(status.MaxOnline ? "ON" : "OFF")} | " +
            $"UE5: {(status.UnrealOnline ? "ON" : "OFF")} | " +
            $"Unity: {(status.UnityOnline ? "ON" : "OFF")} | " +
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
        if (l is "ue5" or "unreal")
        {
            return NodeType.Unreal;
        }
        if (l is "cs" or "csharp" or "unity")
        {
            return NodeType.Unity;
        }
        if (code.Contains("import unreal", StringComparison.OrdinalIgnoreCase) ||
            code.Contains("unreal.ScopedEditorTransaction", StringComparison.OrdinalIgnoreCase))
        {
            return NodeType.Unreal;
        }
        if (code.Contains("using UnityEditor", StringComparison.OrdinalIgnoreCase) ||
            code.Contains("using UnityEngine", StringComparison.OrdinalIgnoreCase))
        {
            return NodeType.Unity;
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
            CopilotContext.Unreal => NodeType.Unreal,
            CopilotContext.Unity => NodeType.Unity,
            _ => NodeType.Blender
        };
    }

    [GeneratedRegex(@"```agent_tool\s*\r?\n([\s\S]*?)```", RegexOptions.Multiline)]
    private static partial Regex AgentToolFenceRegex();

    [GeneratedRegex(@"```([A-Za-z0-9_+-]*)\s*\r?\n([\s\S]*?)```", RegexOptions.Multiline)]
    private static partial Regex CodeFenceRegex();
}
```

### `Universal3DHub/Universal3DHub.Tests/CrossStationExtendedTests.cs` (955 строк)

```csharp
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.Services.Nodes;
using Universal3DHub.ViewModels;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class CrossStationExtendedTests : IDisposable
{
    private readonly string _tempRoot;

    public CrossStationExtendedTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"U3DH_Phase2Tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempRoot))
            {
                Directory.Delete(_tempRoot, recursive: true);
            }
        }
        catch
        {
            // Игнорируем очистку временных файлов
        }
    }

    private static string ResolveRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Docs"))
                && Directory.Exists(Path.Combine(dir.FullName, "Scripts")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        var fallback = new DirectoryInfo(AppContext.BaseDirectory);
        while (fallback is not null)
        {
            if (Directory.Exists(Path.Combine(fallback.FullName, "Docs")))
            {
                return fallback.FullName;
            }
            fallback = fallback.Parent;
        }

        throw new DirectoryNotFoundException("Корневая папка репозитория с Docs/Scripts не найдена.");
    }

    private static string ResolveBoneMappingPath()
    {
        var root = ResolveRepoRoot();
        var path = Path.Combine(root, "bone_mapping.json");
        if (File.Exists(path)) return path;
        throw new FileNotFoundException("Файл bone_mapping.json не найден.", path);
    }

    private static void CreateSolidPng(string path, int width, int height, byte r, byte g, byte b, byte a = 255)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);

        var stride = width * 4;
        var pixels = new byte[height * stride];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = b;
            pixels[i + 1] = g;
            pixels[i + 2] = r;
            pixels[i + 3] = a;
        }

        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        bmp.Freeze();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        encoder.Save(fs);
    }

    private static (byte B, byte G, byte R, byte A) ReadFirstPixelBgra(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        var source = frame.Format == PixelFormats.Bgra32
            ? frame
            : (BitmapSource)new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        var pixels = new byte[4];
        source.CopyPixels(new System.Windows.Int32Rect(0, 0, 1, 1), pixels, 4, 0);
        return (pixels[0], pixels[1], pixels[2], pixels[3]);
    }

    private static string WriteSampleAsciiFbx(string path, bool includeRootBone = true, bool includeUv1 = true)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);

        var sb = new StringBuilder();
        sb.AppendLine("; FBX 7.4.0 project file");
        sb.AppendLine("Objects:  {");
        if (includeRootBone)
        {
            sb.AppendLine("    Model: 1001, \"Model::root\", \"LimbNode\" {");
            sb.AppendLine("        Properties70:  {");
            sb.AppendLine("            P: \"Lcl Translation\", \"Lcl Translation\", \"\", \"A\",0,0,0");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
        }
        sb.AppendLine("    Model: 1002, \"Model::DressMesh\", \"Mesh\" {");
        sb.AppendLine("    }");
        sb.AppendLine("    Geometry: 2001, \"Geometry::DressGeo\", \"Mesh\" {");
        sb.AppendLine("        LayerElementUV: 0 { Name: \"UVChannel_0\" }");
        if (includeUv1)
        {
            sb.AppendLine("        LayerElementUV: 1 { Name: \"UV1\" }");
        }
        sb.AppendLine("    }");
        sb.AppendLine("}");
        File.WriteAllText(path, sb.ToString(), Encoding.ASCII);
        return path;
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public int CallCount { get; private set; }
        public Uri? LastRequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            LastRequestUri = request.RequestUri;
            return Task.FromResult(responder(request));
        }
    }

    // -------------------------------------------------------------------------
    // 1. Cross-Station Texture & Materials Bridge (T-119)
    // -------------------------------------------------------------------------

    [Fact]
    public void TexturePipeline_ConvertNormalMapFormat_FlipsGreenChannelBetweenOpenGlAndDirectX()
    {
        var texSvc = new TexturePipelineService();
        var openGlPath = Path.Combine(_tempRoot, "sample_normal_gl.png");
        var directXPath = Path.Combine(_tempRoot, "sample_normal_dx.png");
        var roundTripGlPath = Path.Combine(_tempRoot, "sample_normal_gl_rt.png");

        CreateSolidPng(openGlPath, 8, 8, r: 128, g: 30, b: 255);

        var flippedToDx = texSvc.ConvertNormalMapFormat(
            openGlPath,
            directXPath,
            NormalMapConvention.DirectX,
            NormalMapConvention.OpenGL);
        Assert.True(flippedToDx);
        var dxPixel = ReadFirstPixelBgra(directXPath);
        Assert.Equal(225, dxPixel.G);
        Assert.Equal(128, dxPixel.R);

        var flippedToGl = texSvc.ConvertNormalMapFormat(
            directXPath,
            roundTripGlPath,
            NormalMapConvention.OpenGL,
            NormalMapConvention.DirectX);
        Assert.True(flippedToGl);
        var rtPixel = ReadFirstPixelBgra(roundTripGlPath);
        Assert.Equal(30, rtPixel.G);
    }

    [Fact]
    public void TexturePipeline_OrmAndUnityMaskMap_PackUnpackAndRoundTrip_PreservesExactChannels()
    {
        var texSvc = new TexturePipelineService();
        var workDir = Path.Combine(_tempRoot, "orm_mask_rt");
        Directory.CreateDirectory(workDir);

        var ormPath = Path.Combine(workDir, "T_Jacket_ORM.png");
        // ORM: R=AO (200), G=Roughness (60), B=Metallic (220)
        CreateSolidPng(ormPath, 8, 8, r: 200, g: 60, b: 220);

        var maskMapPath = Path.Combine(workDir, "T_Jacket_MaskMap.png");
        var urpMetalSmoothPath = Path.Combine(workDir, "T_Jacket_MetallicSmoothness.png");
        texSvc.ConvertOrmToUnityMaskMap(ormPath, maskMapPath, urpMetalSmoothPath);

        // Unity MaskMap: R=Metallic (220), G=AO (200), B=255, A=Smoothness (255 - 60 = 195)
        var maskPx = ReadFirstPixelBgra(maskMapPath);
        Assert.Equal(220, maskPx.R);
        Assert.Equal(200, maskPx.G);
        Assert.Equal(255, maskPx.B);
        Assert.Equal(195, maskPx.A);

        var urpPx = ReadFirstPixelBgra(urpMetalSmoothPath);
        Assert.Equal(220, urpPx.R);
        Assert.Equal(195, urpPx.A);

        var unpackedOrm = texSvc.UnpackOrmChannels(ormPath, Path.Combine(workDir, "unpacked_orm"), "Jacket");
        Assert.True(File.Exists(unpackedOrm.AoPath!));
        Assert.True(File.Exists(unpackedOrm.RoughnessPath!));
        Assert.True(File.Exists(unpackedOrm.MetallicPath!));
        Assert.Equal(200, ReadFirstPixelBgra(unpackedOrm.AoPath!).R);
        Assert.Equal(60, ReadFirstPixelBgra(unpackedOrm.RoughnessPath!).R);
        Assert.Equal(220, ReadFirstPixelBgra(unpackedOrm.MetallicPath!).R);

        var unpackedMask = texSvc.UnpackUnityMaskMapChannels(maskMapPath, Path.Combine(workDir, "unpacked_mask"), "Jacket");
        Assert.Equal(195, ReadFirstPixelBgra(unpackedMask.SmoothnessPath!).R);
        Assert.Equal(60, ReadFirstPixelBgra(unpackedMask.RoughnessPath!).R);

        var roundTripOrmPath = Path.Combine(workDir, "T_Jacket_ORM_rt.png");
        texSvc.ConvertUnityMaskMapToOrm(maskMapPath, roundTripOrmPath);
        var rtOrmPx = ReadFirstPixelBgra(roundTripOrmPath);
        Assert.Equal(200, rtOrmPx.R);
        Assert.Equal(60, rtOrmPx.G);
        Assert.Equal(220, rtOrmPx.B);
    }

    [Fact]
    public void TexturePipeline_ConvertMaterialsSpecForStation_TranslatesDazSpecGlossToUe5AndUnity()
    {
        var texSvc = new TexturePipelineService();
        var srcDir = Path.Combine(_tempRoot, "mat_bridge_src");
        Directory.CreateDirectory(srcDir);

        var diffPath = Path.Combine(srcDir, "armor_diff.png");
        var specPath = Path.Combine(srcDir, "armor_spec.png");
        var glossPath = Path.Combine(srcDir, "armor_gloss.png");
        var normalGlPath = Path.Combine(srcDir, "armor_normal_gl.png");
        CreateSolidPng(diffPath, 8, 8, r: 180, g: 150, b: 120);
        CreateSolidPng(specPath, 8, 8, r: 210, g: 180, b: 90);
        CreateSolidPng(glossPath, 8, 8, r: 200, g: 200, b: 200);
        CreateSolidPng(normalGlPath, 8, 8, r: 128, g: 40, b: 255);

        var dazSpecPath = Path.Combine(srcDir, "materials_spec.json");
        var dazSpec = new
        {
            schema = 1,
            sourceStation = "daz",
            normalFormat = "OpenGL",
            workflow = "SpecGloss",
            materials = new[]
            {
                new
                {
                    name = "Armor_Plate",
                    baseColor = new[] { 0.7, 0.58, 0.45, 1.0 },
                    specularColor = new[] { 0.85, 0.72, 0.35, 1.0 },
                    glossiness = 0.78,
                    textures = new
                    {
                        diffuse = diffPath,
                        specularColor = specPath,
                        glossiness = glossPath,
                        normal = normalGlPath
                    }
                }
            }
        };
        File.WriteAllText(dazSpecPath, JsonSerializer.Serialize(dazSpec));

        var ue5OutDir = Path.Combine(_tempRoot, "mat_bridge_ue5");
        var ue5Conv = texSvc.ConvertMaterialsSpecForStation(dazSpecPath, NodeType.Unreal, outputDir: ue5OutDir);
        Assert.Equal(1, ue5Conv.MaterialCount);
        Assert.Equal(NormalMapConvention.OpenGL, ue5Conv.SourceNormalConvention);
        Assert.Equal(NormalMapConvention.DirectX, ue5Conv.TargetNormalConvention);
        Assert.Equal(PbrWorkflow.SpecGloss, ue5Conv.SourceWorkflow);
        Assert.Equal(PbrWorkflow.MetalRough, ue5Conv.TargetWorkflow);
        Assert.Equal(1, ue5Conv.NormalMapsConvertedCount);
        Assert.True(File.Exists(ue5Conv.OutputSpecPath));

        var ue5NormPx = ReadFirstPixelBgra(Path.Combine(ue5OutDir, "T_Armor_Plate_N.png"));
        Assert.Equal(215, ue5NormPx.G);
        Assert.True(File.Exists(Path.Combine(ue5OutDir, "T_Armor_Plate_ORM.png")));

        var unityOutDir = Path.Combine(_tempRoot, "mat_bridge_unity");
        var unityConv = texSvc.ConvertMaterialsSpecForStation(ue5Conv.OutputSpecPath, NodeType.Unity, outputDir: unityOutDir);
        Assert.Equal(NormalMapConvention.OpenGL, unityConv.TargetNormalConvention);
        Assert.Equal(1, unityConv.NormalMapsConvertedCount);
        Assert.Equal(1, unityConv.OrmMaskMapConvertedCount);
        Assert.True(File.Exists(Path.Combine(unityOutDir, "T_Armor_Plate_MaskMap.png")));
        var unityNormPx = ReadFirstPixelBgra(Path.Combine(unityOutDir, "T_Armor_Plate_Normal.png"));
        Assert.Equal(40, unityNormPx.G);
    }

    // -------------------------------------------------------------------------
    // 2. Provenance & Scene Checkpoints (T-120)
    // -------------------------------------------------------------------------

    [Fact]
    public void Provenance_RecordsConversionsMorphsAndValidatesStationContract()
    {
        var manifest = new PipelineManifest
        {
            JobId = "Prov_01",
            AssetName = "ElfTunic",
            CurrentSkeleton = SkeletonType.Genesis8Female,
            TargetSkeleton = SkeletonType.Ue5Mannequin,
            FbxFilePath = Path.Combine(_tempRoot, "elf_tunic.fbx")
        };

        var prov = LiveBridgeService.RecordAssetProvenance(
            manifest,
            NodeType.DAZ,
            NodeType.Unreal,
            manifest.FbxFilePath,
            bakedMorphs: ["EarPointed", "WaistWidth"],
            activeMorphValues: new Dictionary<string, double> { ["WaistWidth"] = 0.35, ["UnusedMorph"] = 0.0 },
            skeletonGeneration: "Genesis8Female");

        Assert.Equal(NodeType.DAZ, prov.SourceStation);
        Assert.Equal(NodeType.Unreal, prov.TargetStation);
        Assert.Equal("DirectX", prov.NormalFormat);
        Assert.Equal("+Z", prov.TargetUpAxis);
        Assert.Equal("+X", prov.TargetForwardAxis);
        Assert.Contains("EarPointed", prov.BakedMorphs);
        Assert.Contains("WaistWidth", prov.BakedMorphs);
        Assert.Contains("NormalYFlip:OpenGL->DirectX", prov.AppliedConversions);

        var ue5Validation = LiveBridgeService.ValidateAssetProvenance(prov, NodeType.Unreal);
        Assert.True(ue5Validation.IsCompatible);
        Assert.Empty(ue5Validation.Warnings);

        var blenderValidation = LiveBridgeService.ValidateAssetProvenance(prov, NodeType.Blender);
        Assert.False(blenderValidation.IsCompatible);
        Assert.NotEmpty(blenderValidation.Warnings);
    }

    [Fact]
    public async Task SceneCheckpoint_OfflineFallbackSaveListAndRestore_RestoresFbxAndManifest()
    {
        var jobDir = Path.Combine(_tempRoot, "cp_job");
        var cpRoot = Path.Combine(jobDir, "checkpoints");
        Directory.CreateDirectory(jobDir);

        var fbxPath = WriteSampleAsciiFbx(Path.Combine(jobDir, "hero.fbx"));
        var originalBytes = await File.ReadAllBytesAsync(fbxPath);
        var matSpecPath = Path.Combine(jobDir, "materials_spec.json");
        await File.WriteAllTextAsync(matSpecPath, """{"schema":1,"materials":[{"name":"Cloth"}]}""");

        var manifest = new PipelineManifest
        {
            JobId = "CpJob",
            AssetName = "HeroOutfit",
            FbxFilePath = fbxPath,
            MaterialSpecsPath = matSpecPath,
            CreativeContext = new CreativeContextState { CurrentGoal = "Original Goal" }
        };

        var settings = new AppSettings
        {
            StagingDir = jobDir,
            WorkspaceRoot = ResolveRepoRoot(),
            BlenderExePath = string.Empty,
            BlenderLivePort = 59997,
            MaxLivePort = 59996,
            UnrealLivePort = 59995,
            UnityLivePort = 59994,
            UnloadModelBeforeHeavy3DStep = false
        };

        var bridge = new LiveBridgeService(new ProcessRunnerService());
        var saveRes = await bridge.SaveSceneCheckpointAsync(
            NodeType.ModKit,
            settings,
            cpRoot,
            label: "before_edit",
            manifest: manifest,
            allowOfflineSnapshotFallback: true);

        Assert.True(saveRes.Ok, saveRes.Error);
        Assert.NotNull(saveRes.Checkpoint);
        Assert.Equal("ModKitDiskSnapshot", saveRes.Checkpoint!.Strategy);
        Assert.True(File.Exists(saveRes.Checkpoint.SnapshotPath));

        var list = LiveBridgeService.ListSceneCheckpoints(cpRoot);
        Assert.Single(list);
        Assert.Equal(saveRes.Checkpoint.CheckpointId, list[0].CheckpointId);

        // Mutate working FBX and manifest to simulate destructive step
        await File.WriteAllTextAsync(fbxPath, "; CORRUPTED");
        manifest.CreativeContext.CurrentGoal = "Mutated Goal";

        var cpFolder = Path.GetDirectoryName(saveRes.Checkpoint.SnapshotPath)!;
        var restoreRes = await bridge.RestoreSceneCheckpointAsync(cpFolder, settings, manifest);
        Assert.True(restoreRes.Ok, restoreRes.Error);
        Assert.Equal(originalBytes, await File.ReadAllBytesAsync(fbxPath));
        Assert.Equal("Original Goal", manifest.CreativeContext.CurrentGoal);
    }

    // -------------------------------------------------------------------------
    // 3. VRAM Budget Dispatcher & Command Heartbeat (T-121)
    // -------------------------------------------------------------------------

    [Fact]
    public async Task LocalAiService_VramBudgetDispatcher_ClassifiesWorkloadsUnloadsAndDeduplicates()
    {
        var runner = new ProcessRunnerService();
        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"unloaded":["qwen2.5-14b-instruct"]}""", Encoding.UTF8, "application/json")
        });
        using var localAi = new LocalAiService(runner, handler);

        Assert.True(LocalAiService.IsHeavyUe5OrDazIrayStep(NodeType.Unreal, "import_fbx"));
        Assert.True(LocalAiService.IsHeavyUe5OrDazIrayStep(NodeType.DAZ, "iray_render"));
        Assert.False(LocalAiService.IsHeavyUe5OrDazIrayStep(NodeType.Blender, "inspect_scene"));

        var settings = new AppSettings
        {
            UnloadModelBeforeHeavy3DStep = true,
            CustomUnloadEndpointUrl = "http://127.0.0.1:49999/v1/unload"
        };

        // Light step skips HTTP unload
        var lightRes = await localAi.PrepareVramForHeavyStepAsync(settings, NodeType.Blender, "inspect_scene");
        Assert.True(lightRes.Ok);
        Assert.False(lightRes.Executed);
        Assert.Equal("Skipped", lightRes.BackendUsed);
        Assert.Equal(0, handler.CallCount);

        // Heavy UE5 step triggers custom unload endpoint
        var heavyRes = await localAi.PrepareVramForHeavyStepAsync(settings, NodeType.Unreal, "import_fbx");
        Assert.True(heavyRes.Ok);
        Assert.True(heavyRes.Executed);
        Assert.True(heavyRes.VerifiedEmpty);
        Assert.Equal("CustomEndpoint", heavyRes.BackendUsed);
        Assert.Contains("qwen2.5-14b-instruct", heavyRes.UnloadedModels);
        Assert.Equal(1, handler.CallCount);
        Assert.Contains("/v1/unload", handler.LastRequestUri!.ToString());

        var snap = localAi.GetVramBudgetSnapshot(settings);
        Assert.True(snap.Constrained8To12GbProfileEnabled);
        Assert.True(snap.IsUnloadedState);

        // Immediate second heavy step hits deduplication window
        var cachedRes = await localAi.PrepareVramForHeavyStepAsync(settings, NodeType.Unreal, "apply_materials_spec");
        Assert.True(cachedRes.Ok);
        Assert.False(cachedRes.Executed);
        Assert.True(cachedRes.VerifiedEmpty);
        Assert.Equal(1, handler.CallCount);

        // Recording inference resets VRAM dirty state so next heavy step unloads again
        localAi.MarkModelInferenceActivity();
        var afterInferenceRes = await localAi.PrepareVramForHeavyStepAsync(settings, NodeType.DAZ, "iray_render");
        Assert.True(afterInferenceRes.Ok);
        Assert.True(afterInferenceRes.Executed);
        Assert.Equal(2, handler.CallCount);
    }

    [Fact]
    public void HeartbeatPolicy_And_StreamProgressFrame_ParseCorrectly()
    {
        var heavyPolicy = LiveBridgeService.ResolveHeartbeatPolicy(NodeType.Unreal, "import_fbx", 30);
        Assert.Equal(TimeSpan.FromSeconds(30), heavyPolicy.EffectiveInactivityTimeout);
        Assert.True(heavyPolicy.EffectiveMaxWallClock >= TimeSpan.FromSeconds(900));

        var ok = LiveBridgeService.TryParseStreamProgressFrame(
            """{"type":"heartbeat","phase":"cooking_textures","percent":62.5,"message":"Cooking LODs"}""",
            NodeType.Unreal,
            "import_fbx",
            out var progress);

        Assert.True(ok);
        Assert.NotNull(progress);
        Assert.True(progress!.IsHeartbeat);
        Assert.Equal(NodeType.Unreal, progress.Station);
        Assert.Equal("cooking_textures", progress.Phase);
        Assert.Equal(62.5, progress.ProgressPercent);
        Assert.Equal("Cooking LODs", progress.Message);
    }

    // -------------------------------------------------------------------------
    // 4. ModKit Zoi Posture, mod_descriptor.json & Reverse Unpack (T-122)
    // -------------------------------------------------------------------------

    [Fact]
    public async Task ModKitAdapter_PrepareModKitPackage_ValidatesZoiPostureAndWritesDescriptor()
    {
        var jobDir = Path.Combine(_tempRoot, "modkit_zoi_ok");
        var texDir = Path.Combine(jobDir, "Textures");
        var modOutDir = Path.Combine(_tempRoot, "modkit_out_ok");
        Directory.CreateDirectory(texDir);

        var fbxPath = WriteSampleAsciiFbx(Path.Combine(jobDir, "ZoiOutfit.fbx"));
        CreateSolidPng(Path.Combine(texDir, "Zoi_BaseColor.png"), 16, 16, 200, 120, 100);
        CreateSolidPng(Path.Combine(texDir, "Zoi_Normal_GL.png"), 16, 16, 128, 30, 255);

        var manifest = new PipelineManifest
        {
            JobId = "ZoiJobOk",
            AssetName = "ZoiEveningGown",
            AssetType = AssetType.Clothing,
            Direction = TransferDirection.ToModKit,
            TargetSkeleton = SkeletonType.InzoiBase,
            FbxFilePath = fbxPath,
            TexturesDir = texDir,
            MaterialSlots = ["MI_Gown_Main"]
        };

        var settings = new AppSettings
        {
            StagingDir = jobDir,
            ModKitProjectsDir = modOutDir,
            WorkspaceRoot = ResolveRepoRoot(),
            BlenderExePath = string.Empty,
            UnloadModelBeforeHeavy3DStep = false
        };

        var ctx = new JobContext
        {
            JobDirectory = jobDir,
            ManifestPath = Path.Combine(jobDir, "manifest.json"),
            Manifest = manifest,
            Settings = settings,
            Log = _ => { },
            ReportCliError = _ => { }
        };

        var adapter = new ModKitAdapter();
        var res = await adapter.PrepareModKitPackageAsync(
            ctx,
            new ModKitPrepareOptions(
                ConvertTextures: true,
                RunBlenderHeadlessPass: false,
                RequireUcxCollisionForStaticProp: false,
                RequireUv1: true,
                KnownHasUv1: true,
                KnownWeightsNormalized: true,
                KnownMaxBoneInfluences: 4,
                KnownHeightCm: 168.5,
                KnownUpperArmDownDeg: ModKitAdapter.ZoiRefUpperArmDownDeg,
                KnownElbowForwardBendDeg: ModKitAdapter.ZoiRefElbowBendDeg,
                KnownThighOutwardSplayDeg: ModKitAdapter.ZoiRefThighSplayDeg,
                KnownHeelOffsetCm: 4.0,
                KnownMinZCm: 4.0,
                GenerateModDescriptor: true,
                ModVersion: "2.1.0",
                RequireZoiHeightAndPoseCheck: true));

        Assert.True(res.Ok, res.Error);
        Assert.NotNull(res.Report);
        Assert.True(res.Report!.Passed);
        Assert.NotNull(res.Report.Checks.ZoiPosture);
        Assert.True(res.Report.Checks.ZoiPosture!.PostureVerified);
        Assert.Equal(4.0, res.Report.Checks.ZoiPosture.HeelOffsetCm);

        Assert.False(string.IsNullOrWhiteSpace(res.ModDescriptorPath));
        Assert.True(File.Exists(res.ModDescriptorPath!));
        Assert.NotNull(res.Descriptor);
        Assert.Equal("2.1.0", res.Descriptor!.Version);
        Assert.Equal("DirectX", res.Descriptor.CoordinateSystem.NormalFormat);
        Assert.Contains("HeelOffset", res.Descriptor.Tags);
    }

    [Fact]
    public async Task ModKitAdapter_PrepareModKitPackage_FlagsMeterScaleAndOutOfRangeZoiHeight()
    {
        var jobDir = Path.Combine(_tempRoot, "modkit_zoi_fail");
        Directory.CreateDirectory(jobDir);
        var fbxPath = WriteSampleAsciiFbx(Path.Combine(jobDir, "BadScale.fbx"));

        var manifest = new PipelineManifest
        {
            JobId = "ZoiJobBad",
            AssetName = "BadScaleAvatar",
            AssetType = AssetType.Character,
            Direction = TransferDirection.ToModKit,
            TargetSkeleton = SkeletonType.InzoiBase,
            FbxFilePath = fbxPath
        };
        var settings = new AppSettings
        {
            StagingDir = jobDir,
            ModKitProjectsDir = Path.Combine(_tempRoot, "modkit_out_bad"),
            WorkspaceRoot = ResolveRepoRoot(),
            BlenderExePath = string.Empty
        };
        var ctx = new JobContext
        {
            JobDirectory = jobDir,
            ManifestPath = Path.Combine(jobDir, "manifest.json"),
            Manifest = manifest,
            Settings = settings,
            Log = _ => { },
            ReportCliError = _ => { }
        };

        var adapter = new ModKitAdapter();
        var meterRes = await adapter.PrepareModKitPackageAsync(
            ctx,
            new ModKitPrepareOptions(
                ConvertTextures: false,
                RunBlenderHeadlessPass: false,
                FailOnErrors: false,
                KnownHeightCm: 1.69,
                RequireZoiHeightAndPoseCheck: true));

        Assert.NotNull(meterRes.Report);
        Assert.Contains(meterRes.Report!.Issues, i => i.Code == "zoi_meter_scale_detected" && i.Severity == "error");

        var tallRes = await adapter.PrepareModKitPackageAsync(
            ctx,
            new ModKitPrepareOptions(
                ConvertTextures: false,
                RunBlenderHeadlessPass: false,
                FailOnErrors: false,
                KnownHeightCm: 210.0,
                KnownUpperArmDownDeg: -10.0,
                RequireZoiHeightAndPoseCheck: true));

        Assert.NotNull(tallRes.Report);
        Assert.Contains(tallRes.Report!.Issues, i => i.Code == "zoi_height_out_of_range" && i.Severity == "error");
        Assert.Contains(tallRes.Report.Issues, i => i.Code == "zoi_apose_mismatch" && i.Severity == "error");
    }

    [Fact]
    public async Task ModKitAdapter_UnpackModKitAssetAsync_ConvertsDxNormalsUnpacksOrmAndWritesProvenance()
    {
        var pkgDir = Path.Combine(_tempRoot, "packaged_mod", "CasualHoodie");
        var pkgTexDir = Path.Combine(pkgDir, "Textures");
        Directory.CreateDirectory(pkgTexDir);

        WriteSampleAsciiFbx(Path.Combine(pkgDir, "CasualHoodie.fbx"));
        CreateSolidPng(Path.Combine(pkgTexDir, "T_Hoodie_D.png"), 8, 8, r: 140, g: 160, b: 190);
        CreateSolidPng(Path.Combine(pkgTexDir, "T_Hoodie_N.png"), 8, 8, r: 128, g: 20, b: 255);
        CreateSolidPng(Path.Combine(pkgTexDir, "T_Hoodie_ORM.png"), 8, 8, r: 180, g: 90, b: 240);

        var descriptorJson = """
            {
              "schemaVersion": "1.0",
              "modId": "hub_casualhoodie",
              "displayName": "CasualHoodie",
              "cleanAssetName": "CasualHoodie",
              "assetType": "Clothing",
              "targetSkeleton": "InzoiBase",
              "version": "1.0.0",
              "createdUtc": "2026-01-01T00:00:00Z",
              "entryFbx": "CasualHoodie.fbx",
              "texturesDir": "Textures",
              "qaReportFile": "modkit_qa_report.json",
              "coordinateSystem": { "upAxis": "+Z", "forwardAxis": "+X", "unitScaleCm": 1.0, "normalFormat": "DirectX" },
              "zoiSpec": {
                "heightCm": 170.0,
                "expectedMinHeightCm": 165.0,
                "expectedMaxHeightCm": 175.0,
                "heightWithinRange": true,
                "upperArmDownDeg": -49.97,
                "elbowForwardBendDeg": 35.92,
                "thighOutwardSplayDeg": 2.5,
                "aPoseWithinTolerance": true,
                "aPoseDeviationsDeg": {},
                "heelOffsetCm": 0.0,
                "minZCm": 0.0,
                "groundedAtZero": true,
                "postureVerified": true
              },
              "materialSlots": ["MI_Hoodie"],
              "textureMaps": [],
              "ucxCollisionMeshes": [],
              "qaPassed": true,
              "tags": ["Clothing"]
            }
            """;
        await File.WriteAllTextAsync(Path.Combine(pkgDir, "mod_descriptor.json"), descriptorJson);

        var jobDir = Path.Combine(_tempRoot, "unpack_job");
        Directory.CreateDirectory(jobDir);
        var manifest = new PipelineManifest
        {
            JobId = "UnpackJob",
            AssetName = "CasualHoodie",
            Direction = TransferDirection.ToDaz,
            TargetSkeleton = SkeletonType.Genesis8Female
        };
        var settings = new AppSettings
        {
            StagingDir = jobDir,
            ModKitProjectsDir = Path.Combine(_tempRoot, "packaged_mod"),
            WorkspaceRoot = ResolveRepoRoot(),
            BlenderExePath = string.Empty
        };
        var ctx = new JobContext
        {
            JobDirectory = jobDir,
            ManifestPath = Path.Combine(jobDir, "manifest.json"),
            Manifest = manifest,
            Settings = settings,
            Log = _ => { },
            ReportCliError = _ => { }
        };

        var adapter = new ModKitAdapter();
        var unpackRes = await adapter.UnpackModKitAssetAsync(
            ctx,
            sourcePackageDirOverride: pkgDir,
            convertTexturesToOpenGl: true,
            runBlenderHeadlessPass: false);

        Assert.True(unpackRes.Ok, unpackRes.Error);
        Assert.True(File.Exists(unpackRes.WorkingFbxPath));
        Assert.True(File.Exists(unpackRes.MaterialsSpecPath));
        Assert.True(File.Exists(Path.Combine(jobDir, "modkit_unpack_provenance.json")));

        var normOpenGl = Path.Combine(unpackRes.UnpackedTexturesDir, "Hoodie_Normal_OpenGL.png");
        Assert.True(File.Exists(normOpenGl));
        Assert.Equal(235, ReadFirstPixelBgra(normOpenGl).G);

        Assert.Equal(180, ReadFirstPixelBgra(Path.Combine(unpackRes.UnpackedTexturesDir, "Hoodie_AO.png")).R);
        Assert.Equal(90, ReadFirstPixelBgra(Path.Combine(unpackRes.UnpackedTexturesDir, "Hoodie_Roughness.png")).R);
        Assert.Equal(240, ReadFirstPixelBgra(Path.Combine(unpackRes.UnpackedTexturesDir, "Hoodie_Metallic.png")).R);

        var specContent = await File.ReadAllTextAsync(unpackRes.MaterialsSpecPath);
        Assert.Contains("OpenGL", specContent);
        Assert.Contains("MI_Hoodie", specContent);
    }

    // -------------------------------------------------------------------------
    // 5. AiCopilot Phase 2 Tool Routing & Script Parity (T-123)
    // -------------------------------------------------------------------------

    [Fact]
    public async Task AiCopilot_ExecutesPhase2Tools_ProvenanceCheckpointsMaterialsVramAndModKit()
    {
        var repoRoot = ResolveRepoRoot();
        var boneMappingPath = ResolveBoneMappingPath();
        var jobDir = Path.Combine(_tempRoot, "copilot_phase2_job");
        var texDir = Path.Combine(jobDir, "Textures");
        var cpDir = Path.Combine(jobDir, "checkpoints");
        var modOutDir = Path.Combine(_tempRoot, "copilot_modkit_out");
        Directory.CreateDirectory(texDir);

        var fbxPath = WriteSampleAsciiFbx(Path.Combine(jobDir, "Phase2Asset.fbx"));
        var diffPath = Path.Combine(texDir, "Dress_BaseColor.png");
        var normPath = Path.Combine(texDir, "Dress_Normal_GL.png");
        CreateSolidPng(diffPath, 8, 8, 210, 100, 90);
        CreateSolidPng(normPath, 8, 8, 128, 35, 255);

        var dazSpecPath = Path.Combine(jobDir, "materials_spec.json");
        await File.WriteAllTextAsync(dazSpecPath, JsonSerializer.Serialize(new
        {
            schema = 1,
            sourceStation = "daz",
            normalFormat = "OpenGL",
            workflow = "MetalRough",
            materials = new[]
            {
                new
                {
                    name = "Dress_Fabric",
                    roughness = 0.65,
                    metallic = 0.0,
                    textures = new { diffuse = diffPath, normal = normPath }
                }
            }
        }));

        var manifestPath = Path.Combine(jobDir, "manifest.json");
        var manifest = new PipelineManifest
        {
            JobId = "CopilotP2",
            AssetName = "Phase2Dress",
            AssetType = AssetType.Clothing,
            Direction = TransferDirection.ToModKit,
            CurrentSkeleton = SkeletonType.Genesis8Female,
            TargetSkeleton = SkeletonType.InzoiBase,
            FbxFilePath = fbxPath,
            TexturesDir = texDir,
            MaterialSpecsPath = dazSpecPath,
            MaterialSlots = ["MI_Dress"]
        };
        manifest.SaveToFile(manifestPath);

        var settings = new AppSettings
        {
            WorkspaceRoot = repoRoot,
            BoneMappingFilePath = boneMappingPath,
            StagingDir = jobDir,
            ModKitProjectsDir = modOutDir,
            BlenderExePath = string.Empty,
            BlenderLivePort = 59991,
            MaxLivePort = 59992,
            UnrealLivePort = 59993,
            UnityLivePort = 59994,
            UnloadModelBeforeHeavy3DStep = true,
            AutoYieldTo3DEditor = false,
            CustomUnloadEndpointUrl = "http://127.0.0.1:49998/v1/unload"
        };

        var runner = new ProcessRunnerService();
        using var vramHandler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"unloaded":["qwen2.5-14b"]}""", Encoding.UTF8, "application/json")
        });
        using var localAi = new LocalAiService(runner, vramHandler);

        var vm = new AiCopilotViewModel(
            () => settings,
            () => manifest,
            () => manifestPath,
            () => new DraftAssetSnapshot("Phase2Dress", AssetType.Clothing, TransferDirection.ToModKit, SkeletonType.Genesis8Female, SkeletonType.InzoiBase, fbxPath, texDir),
            localAi,
            runner,
            _ => { },
            _ => { });

        // 1. record_provenance & validate_provenance
        var provRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.Unreal,
            """
            ```agent_tool
            {"tool":"record_provenance","from":"DAZ","to":"Unreal","bakedMorphs":["Elf_Ears"]}
            ```
            """,
            settings);
        Assert.Contains("[РЕЗУЛЬТАТ record_provenance OK]", provRes.Observation);
        Assert.Equal(NodeType.Unreal, manifest.Provenance.TargetStation);

        var valProvRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.Unreal,
            """{"tool":"validate_provenance","targetStation":"Unreal"}""",
            settings);
        Assert.Contains("COMPATIBLE", valProvRes.Observation);

        // 2. convert_materials_spec (DAZ -> ModKit)
        var matOutDir = Path.Combine(jobDir, "mat_conv_modkit");
        var matConvRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.ModKit,
            JsonSerializer.Serialize(new
            {
                tool = "convert_materials_spec",
                targetStation = "ModKit",
                specPath = dazSpecPath,
                outputDir = matOutDir
            }),
            settings);
        Assert.Contains("[РЕЗУЛЬТАТ convert_materials_spec OK]", matConvRes.Observation);
        Assert.True(File.Exists(Path.Combine(matOutDir, "T_Dress_Fabric_N.png")));
        Assert.Equal(220, ReadFirstPixelBgra(Path.Combine(matOutDir, "T_Dress_Fabric_N.png")).G);

        // 3. save_checkpoint, list_checkpoints, restore_checkpoint
        var cpSaveRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.ModKit,
            JsonSerializer.Serialize(new
            {
                tool = "save_checkpoint",
                station = "ModKit",
                checkpointDir = cpDir,
                label = "copilot_snap"
            }),
            settings);
        Assert.Contains("[РЕЗУЛЬТАТ save_checkpoint OK]", cpSaveRes.Observation);

        var cpListRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.ModKit,
            JsonSerializer.Serialize(new { tool = "list_checkpoints", checkpointDir = cpDir }),
            settings);
        Assert.Contains("copilot_snap", cpListRes.Observation);

        var originalFbxBytes = await File.ReadAllBytesAsync(fbxPath);
        await File.WriteAllTextAsync(fbxPath, "; OVERWRITTEN");
        var savedCp = LiveBridgeService.ListSceneCheckpoints(cpDir)[0];
        var cpRestoreRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.ModKit,
            JsonSerializer.Serialize(new
            {
                tool = "restore_checkpoint",
                checkpointDir = cpDir,
                checkpointId = savedCp.CheckpointId
            }),
            settings);
        Assert.Contains("[РЕЗУЛЬТАТ restore_checkpoint OK]", cpRestoreRes.Observation);
        Assert.Equal(originalFbxBytes, await File.ReadAllBytesAsync(fbxPath));

        // 4. prepare_vram
        var vramRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.Unreal,
            """{"tool":"prepare_vram","station":"Unreal","action":"import_fbx"}""",
            settings);
        Assert.Contains("[РЕЗУЛЬТАТ prepare_vram OK]", vramRes.Observation);
        Assert.Equal(1, vramHandler.CallCount);

        // 5. prepare_modkit_package (with Zoi options) & unpack_modkit_package
        var prepModRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.ModKit,
            """{"tool":"prepare_modkit_package","runBlenderHeadlessPass":false,"knownHeightCm":169.0,"knownHasUv1":true,"knownWeightsNormalized":true,"knownMaxBoneInfluences":4,"modVersion":"1.2.3","requireUcx":false}""",
            settings);
        Assert.Contains("[РЕЗУЛЬТАТ prepare_modkit_package OK]", prepModRes.Observation);
        Assert.Contains("mod_descriptor.json", prepModRes.Observation);

        var unpackModRes = await vm.ExecuteAgentToolJsonAsync(
            CopilotContext.ModKit,
            JsonSerializer.Serialize(new
            {
                tool = "unpack_modkit_package",
                packageDir = Path.Combine(modOutDir, "Phase2Dress"),
                convertTexturesToOpenGl = true,
                runBlenderHeadlessPass = false
            }),
            settings);
        Assert.Contains("[РЕЗУЛЬТАТ unpack_modkit_package OK]", unpackModRes.Observation);
        Assert.True(File.Exists(manifest.MaterialSpecsPath));
    }

    [Fact]
    public void AllStationScripts_ContainPhase2Contracts_AndUnityStrictlyForbidsExec()
    {
        var scriptsDir = Path.Combine(ResolveRepoRoot(), "Scripts");
        Assert.True(Directory.Exists(scriptsDir));

        var dazText = File.ReadAllText(Path.Combine(scriptsDir, "daz_live_exec.dsa"));
        Assert.Contains("extract_materials_spec", dazText);
        Assert.Contains("capture_scene_pose_hierarchy", dazText);
        Assert.Contains("daz_heartbeat.txt", dazText);

        var blenderText = File.ReadAllText(Path.Combine(scriptsDir, "blender_live_addon.py"));
        Assert.Contains("capture_scene_pose_hierarchy", blenderText);
        Assert.Contains("apply_baked_animation", blenderText);

        var maxText = File.ReadAllText(Path.Combine(scriptsDir, "max_live_listener.py"));
        Assert.Contains("extract_materials_spec", maxText);
        Assert.Contains("apply_materials_spec", maxText);
        Assert.Contains("capture_scene_pose_hierarchy", maxText);

        var ue5Text = File.ReadAllText(Path.Combine(scriptsDir, "ue5_live_bridge.py"));
        Assert.Contains("extract_materials_spec", ue5Text);
        Assert.Contains("apply_materials_spec", ue5Text);
        Assert.Contains("capture_scene_pose_hierarchy", ue5Text);

        var unityText = File.ReadAllText(Path.Combine(scriptsDir, "UnityLiveBridge.cs"));
        Assert.Contains("apply_materials_spec", unityText);
        Assert.Contains("capture_scene_pose_hierarchy", unityText);
        Assert.DoesNotContain("\"exec\"", unityText, StringComparison.OrdinalIgnoreCase);
        Assert.False(LiveBridgeService.GetStationCapabilities(NodeType.Unity).SupportsExec);

        var workerText = File.ReadAllText(Path.Combine(scriptsDir, "blender_worker.py"));
        Assert.Contains("measure_zoi_posture_and_heel", workerText);
        Assert.Contains("unpack_modkit", workerText);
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