# Пакет задачи T-107

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-107",
  "turn": "agent",
  "base": "409b0d8",
  "round": 7,
  "bounces": 0,
  "updated": "2026-12-17T13:23:00-08:00",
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
      "status": "awaiting_windows_verify",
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
      "status": "pending",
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
      "status": "pending",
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
      "status": "pending",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5. Добавить action='preflight_export' (скрытие ресниц/бровей/геошеллов, SubD=0, заморозка dForce в beginUndo/acceptUndo) и action='detect_generation' (определение Genesis 1–9 и коллизий имён узлов).",
      "acceptance": "ES5-проверка, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-111",
      "title": "DAZ Studio: extract_materials_spec (Iray в JSON)",
      "status": "pending",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5. Добавить action='extract_materials_spec' для экспорта поверхностей Iray (Base Color, Roughness, Metallic, Normal, Cutout Opacity и пути карт) в формат materials_spec.json.",
      "acceptance": "ES5-проверка, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-112",
      "title": "Blender: единый пресетный export_fbx под все 6 станций",
      "status": "pending",
      "files": [
        "Scripts/blender_live_addon.py"
      ],
      "requirements": "Добавить action='export_fbx' с параметром targetEngine/preset (modkit, ue5, unity, daz, max), корректными осями, масштабом, armature_nodetype='NULL' для ModKit и undo_push.",
      "acceptance": "python -m py_compile Scripts/blender_live_addon.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-113",
      "title": "Blender: генераторы коллизий UCX и LOD-уровней",
      "status": "pending",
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
      "status": "pending",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить actions 'apply_materials_spec' и 'extract_materials_spec' для PhysicalMaterial (текстуры _D/_N/_ORM, параметры PBR) с pymxs.undo.",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet test -c Release"
    },
    {
      "id": "T-115",
      "title": "3ds Max: validate_scene_qa и модификаторы оптимизации/пивота",
      "status": "pending",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить action='validate_scene_qa' (лимит весов Skin <= 4, UV1, XForm, нормали) и детерминированные actions 'optimize_mesh_prooptimizer' / 'align_pivot_origin' с pymxs.undo.",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet test -c Release"
    },
    {
      "id": "T-116",
      "title": "UE5: import_animation_fbx и авто-флаги текстур/масок",
      "status": "pending",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='import_animation_fbx' на указанный Skeleton и в import_textures_ue5 / apply_materials_spec проставлять sRGB=False, TC_Masks (_ORM), TC_Normalmap (_N), BLEND_Masked в ScopedEditorTransaction.",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet test -c Release"
    },
    {
      "id": "T-117",
      "title": "UE5: validate_ue5_asset и extract_materials_spec",
      "status": "pending",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='validate_ue5_asset' (PhysicsAsset, Lightmap UV1, пустые слоты материалов, перебор слотов) и action='extract_materials_spec' для MaterialInstance.",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet test -c Release"
    },
    {
      "id": "T-118",
      "title": "Unity: Humanoid bone remapping, import_animation_clip, Prefab и волосы/кожа",
      "status": "pending",
      "files": [
        "Scripts/UnityLiveBridge.cs"
      ],
      "requirements": "Без exec! Расширить import_fbx_humanoid маппингом костей из bone_mapping.json в HumanDescription, добавить 'import_animation_clip', 'create_prefab_from_selection' (коллайдер/LODGroup) и профили Alpha Clip/Double-Sided.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release, проверка отсутствия exec"
    },
    {
      "id": "T-119",
      "title": "C# Сквозной конвертер материалов и PBR-карт между 6 станциями",
      "status": "pending",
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
      "status": "pending",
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
      "status": "pending",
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
  "comment": "T-106 verified PASS on Windows (250/250 tests). T-107 implemented in ViewModels/AiCopilotViewModel.cs and Services/ContextLoaderService.cs (registered export_station_fbx, validate_unity_asset, updated prepare_modkit_package via PrepareModKitPackageAsync, extended 6-station capture_qa_views/validate_scene_qa, and active-station StationCapabilities injection into copilot prompt) with clean patch handoff/tasks/T-107/diff.patch against 409b0d8; awaiting Windows verify.ps1."
}
```


## Задача

# T-107 — C# Интеграция инструментов в `AiCopilotViewModel` и `ContextLoaderService`

- **Статус:** `awaiting_windows_verify`
- **База:** `409b0d8` (`409b0d82e985ff8001e4261090907472348cd495`)
- **Целевые файлы:**
  - `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs`
  - `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs`
- **Патч относительно `409b0d8`:** `handoff/tasks/T-107/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-107/diff.patch`)

## Цель
1. В `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs`:
   - подмешивать в системный промпт `StationCapabilities.ForContext(context)?.FormatPromptSummary()` **только активной станции** (без дампа лишних станций и при `General` ничего лишнего не добавлять);
   - документировать в `AppendAgentToolsPrompt` новые/расширенные `agent_tool` по профилю активной станции: `export_station_fbx`, `capture_qa_views` (с алиасом `render_qa_check`), `validate_unity_asset` (в профиле Unity, без `exec`), обновлённый `prepare_modkit_package` (с `modkit_qa_report.json`) и `validate_scene_qa`.
2. В `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs`:
   - расширить `capture_qa_views` (и алиас `render_qa_check`) на все 6 станций через `LiveBridgeService.CaptureStationQaViewsAsync` (с VLM-коллажем 2x2 и прозрачным Blender headless fallback);
   - унифицировать `validate_scene_qa` через `LiveBridgeService.ValidateStationSceneQaAsync`;
   - зарегистрировать `validate_unity_asset` (маршрутизация в `NodeType.Unity`, без `exec`), `export_station_fbx` / `export_fbx` (через `LiveBridgeService.ExportStationFbxAsync`) и обновить `prepare_modkit_package` на прямой вызов `_modKitAdapter.PrepareModKitPackageAsync(..., liveBridgeService: _liveBridge)` с возвратом QA-отчёта `modkit_qa_report.json`.

## Критерии приёмки
1. `dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64` и `dotnet test Universal3DHub/Universal3DHub.sln -c Release` завершаются без ошибок и предупреждений.
2. `pwsh tools/verify.ps1` возвращает `STATUS: PASS`.



## Исходники


### `Universal3DHub/Universal3DHub/Models/StationCapabilities.cs` (строки 1-187 из 186)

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

### `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs` (строки 1-445 из 449)

```csharp
using System.IO;
using System.Text;
using System.Text.Json;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public sealed record LoadedKnowledgeDoc(string FileName, string FullPath, int CharLength);

/// <summary>
/// Загружает локальную базу знаний из папки Docs/ (включая компактные скиллы Docs/skills/*.md)
/// и формирует экономный системный промпт для активного Агента-Помощника (DAZ / Blender / 3ds Max / inZOI ModKit).
/// </summary>
public sealed class ContextLoaderService
{
    private readonly Dictionary<string, string> _docsCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<LoadedKnowledgeDoc> _loadedMeta = [];

    // Без UnsafeRelaxedJsonEscaping кириллица уходит в промпт как \u0412\u0435..., модель читает хуже,
    // а токенов на русском тексте тратится примерно втрое больше.
    private static readonly JsonSerializerOptions PromptJsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public IReadOnlyList<LoadedKnowledgeDoc> LoadedDocuments => _loadedMeta;

    public string DocsSummaryText => _loadedMeta.Count == 0
        ? "База Docs/ не найдена"
        : $"Docs: {_loadedMeta.Count} ({_loadedMeta.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase))} скиллов)";

    public void Reload(AppSettings settings)
    {
        _docsCache.Clear();
        _loadedMeta.Clear();

        var searchDirs = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Docs"),
            Path.Combine(settings.WorkspaceRoot, "Docs"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Docs"))
        };

        var targetFiles = new[]
        {
            "modkit_rules.md",
            "api_examples_ref.txt",
            "bone_mapping_spec.md",
            "daz_agent_api_ref.txt",
            "skills/daz_cross_gen_clothing.md",
            "skills/daz_morphs_and_faces.md",
            "skills/daz_animation_and_mocap.md",
            "skills/blender_modkit_rigging.md",
            "skills/max_cloth_and_skin.md",
            "skills/modkit_qa_and_textures.md",
            "skills/creative_animation_timeline.md",
            "skills/creative_morphs_shapekeys.md",
            "skills/creative_materials_nodes.md",
            "skills/creative_lighting_hdri.md",
            "skills/creative_audio_lipsync.md",
            "skills/creative_posing_mirror.md",
            "skills/creative_proportions_fantasy.md",
            "skills/creative_modeling_blender.md",
            "skills/ue5_rigging_and_materials.md",
            "skills/unity_humanoid_and_urp.md"
        };

        foreach (var relPath in targetFiles)
        {
            foreach (var dir in searchDirs)
            {
                var candidate = Path.Combine(dir, relPath.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(candidate)) continue;

                var content = File.ReadAllText(candidate, Encoding.UTF8);
                _docsCache[relPath] = content;
                _loadedMeta.Add(new LoadedKnowledgeDoc(relPath, candidate, content.Length));
                break;
            }
        }
    }

    public string BuildCopilotSystemPrompt(
        CopilotContext context,
        PipelineManifest? activeManifest,
        AppSettings settings,
        bool isAgentLoopEnabled = false,
        string? latestSceneSnapshot = null,
        string? latestUserPrompt = null,
        IReadOnlyList<AgentHandoffNote>? handoffs = null)
    {
        if (_docsCache.Count == 0)
        {
            Reload(settings);
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Ты — единый сквозной 3D-Копилот и профильный напарник [{GetAgentTitle(context)}] внутри системы Universal 3D Hub.");
        sb.AppendLine("Ты не только помогаешь с экспортом/конвертацией, но и полноценно создаешь анимацию, морфинг, позы, материалы/свет/звук и применяешь плагины прямо в активной программе.");
        sb.AppendLine("В каждый момент активен только ты; при переходе в другой редактор память проекта (CreativeContext) сохраняется, а старый мост отключается для экономии 8 ГБ VRAM.");
        sb.AppendLine("Отвечай по-русски, кратко и по делу. Выдавай код строго для ТЕКУЩЕЙ активной станции:");
        sb.AppendLine("- Blender 4.2–5.2: ```python (bpy + undo_push; без use_auto_smooth; Principled 'Specular IOR Level')");
        sb.AppendLine("- 3ds Max 2024+: ```pymxs (import pymxs; rt = pymxs.runtime; with pymxs.undo)");
        sb.AppendLine("- DAZ Studio: ```daz (строгий ES5: var/function без let/const/=>; есть Scene, App, ContentMgr, hubPrint, hubData)");
        sb.AppendLine("- Unreal Engine 5: ```ue5 (import unreal + unreal.ScopedEditorTransaction)");
        sb.AppendLine("- Unity Editor: ```csharp (UnityEditor C# скрипт или Unity action)");
        sb.AppendLine();
        sb.AppendLine($"Станция: {FormatContextDescription(context)}.");
        sb.AppendLine($"Режим Blender: {(settings.PreferBlenderHeadless ? "Headless (--background) основной исполнитель с авто-сохранением сцены; DAZ — поиск ассетов, морфы и экспорт FBX" : "Live TCP (:17346) с headless fallback")}.");
        sb.AppendLine($"Риггинг и текстуры: TargetProfile={settings.TextureProfile}, TwistMerge={settings.ForceMergeTwistToParent}, Pec1to1={settings.PreservePectoralBones}, KeepAnatomical={settings.ExportAnatomicalMeshes}, ExportMorphs={settings.ExportMorphs}, MaxInf={settings.MaxBoneInfluencesPerVertex}.");

        var activeStationCapabilities = StationCapabilities.ForContext(context);
        if (activeStationCapabilities is not null)
        {
            sb.AppendLine();
            sb.AppendLine(activeStationCapabilities.FormatPromptSummary());
        }

        if (isAgentLoopEnabled)
        {
            AppendAgentToolsPrompt(sb, context, settings.PreferBlenderHeadless);
        }

        if (handoffs is { Count: > 0 })
        {
            sb.AppendLine();
            sb.AppendLine("=== ЭСТАФЕТА ОТ ПРЕДЫДУЩИХ СТАНЦИЙ (HANDOFF) ===");
            foreach (var h in handoffs.TakeLast(5))
            {
                sb.AppendLine($"- [{h.Timestamp}] {h.FromAgent} -> {h.ToAgent}: {h.Summary}");
            }
        }

        if (activeManifest?.CreativeContext is not null && !IsCreativeContextEmpty(activeManifest.CreativeContext))
        {
            sb.AppendLine();
            sb.AppendLine("=== ОБЩАЯ ТВОРЧЕСКАЯ ПАМЯТЬ ПРОЕКТА (CREATIVE CONTEXT) ===");
            sb.AppendLine(JsonSerializer.Serialize(activeManifest.CreativeContext, PromptJsonOptions));
        }

        if (!string.IsNullOrWhiteSpace(latestSceneSnapshot))
        {
            sb.AppendLine();
            sb.AppendLine($"=== СНИМОК ТЕКУЩЕЙ СЦЕНЫ / ПЛАГИНОВ / РЕСУРСОВ ({context}) ===");
            sb.AppendLine(latestSceneSnapshot.Length <= 5200
                ? latestSceneSnapshot
                : latestSceneSnapshot[..5200] + "\n...[снимок сокращен]");
        }

        if (activeManifest is not null)
        {
            sb.AppendLine();
            sb.AppendLine("=== MANIFEST.JSON ===");
            sb.AppendLine(JsonSerializer.Serialize(new
            {
                activeManifest.AssetName,
                activeManifest.AssetType,
                activeManifest.Direction,
                activeManifest.CurrentSkeleton,
                activeManifest.TargetSkeleton,
                activeManifest.FbxFilePath,
                activeManifest.MaterialSlots,
                activeManifest.UnmappedBones
            }, PromptJsonOptions));
        }

        sb.AppendLine();
        sb.AppendLine("=== РЕЛЕВАНТНЫЕ СКИЛЛЫ И ПРАВИЛА (КОМПАКТНЫЙ КОНТЕКСТ) ===");
        AppendContextScopedDocs(sb, context, isAgentLoopEnabled, latestUserPrompt);

        return sb.ToString();
    }

    private static bool IsCreativeContextEmpty(CreativeContextState cc) =>
        string.IsNullOrWhiteSpace(cc.CurrentGoal)
        && cc.AppliedMorphsAndShapeKeys.Count == 0
        && cc.AnimationAndPoseNotes.Count == 0
        && cc.MaterialAndLightingEdits.Count == 0
        && cc.StationWorkLog.Count == 0
        && cc.DiscoveredPluginsByStation.Count == 0;

    private static void AppendAgentToolsPrompt(StringBuilder sb, CopilotContext context, bool preferBlenderHeadless = true)
    {
        sb.AppendLine();
        switch (context)
        {
            case CopilotContext.DAZ:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА DAZ STUDIO (АССЕТЫ, МОРФЫ И ЭКСПОРТ) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены (активные морфы, материалы, кости, плагины, ключи): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Мгновенный поиск морфов/модификаторов НА ЗАГРУЖЕННОЙ ФИГУРЕ (поддерживает `category`: `Shapes`/`Pose Controls`/`Expressions` и `activeOnly`): ```agent_tool\n{\"tool\":\"search_morphs\",\"query\":\"ear\",\"category\":\"Shapes\"}\n``` | активные сейчас: ```agent_tool\n{\"tool\":\"get_active_morphs\"}\n```");
                sb.AppendLine("3) Поиск .duf/.dsa в личных библиотеках DAZ по словам (с опциональными фильтрами `category`, `generation`, `gender`): ```agent_tool\n{\"tool\":\"search_library\",\"query\":\"elf ear\",\"category\":\"morph\",\"generation\":\"G8\"}\n```");
                sb.AppendLine("4) Изменить морфы/масштаб/кости (с `clampToLimits: true`, `resetOthers` и ключеванием `frame`): ```agent_tool\n{\"tool\":\"set_morphs\",\"target\":\"Genesis8Female\",\"clampToLimits\":true,\"frame\":15,\"morphs\":[{\"name\":\"Scale\",\"value\":0.75}]}\n```");
                sb.AppendLine("5) Загрузить .duf и привязать (Fit To): ```agent_tool\n{\"tool\":\"load_and_fit\",\"path\":\"...\",\"target\":\"Genesis8Female\",\"fitTo\":true}\n```");
                sb.AppendLine("   - Управление гардеробом/слоями (`wardrobe_action` — `list_attached_items`, `remove_or_hide_items`, `equip_and_fit` с `attachToBone`/`replaceSameCategory`/`heelHeightCm`):");
                sb.AppendLine("     * Инвентаризация: ```agent_tool\n{\"tool\":\"wardrobe_action\",\"subAction\":\"list_attached_items\",\"target\":\"Genesis8Female\"}\n```");
                sb.AppendLine("     * Снять/скрыть слой (`underwear`/`clothing`/`shoes`/`accessories`/`jewelry`/`all_clothing`): ```agent_tool\n{\"tool\":\"wardrobe_action\",\"subAction\":\"remove_or_hide_items\",\"category\":\"shoes\",\"remove\":false}\n```");
                sb.AppendLine("     * Надеть с подгонкой и компенсацией высоты каблука: ```agent_tool\n{\"tool\":\"wardrobe_action\",\"subAction\":\"equip_and_fit\",\"path\":\"...\",\"target\":\"Genesis8Female\",\"replaceSameCategory\":true,\"compensateHeelHeight\":true}\n```");
                sb.AppendLine("6) Поза и полная покадровая анимация (30 fps, `poses`/`frames`, `clearRange`, `interpolation`=`TCB`/`Linear`/`Constant`, `keepFeetOnFloor` для `Y=0`): ```agent_tool\n{\"tool\":\"pose_to_pose_animate\",\"target\":\"Genesis8Female\",\"fps\":30,\"interpolation\":\"TCB\",\"clearRange\":true,\"keepFeetOnFloor\":true,\"poses\":[{\"frame\":0,\"bones\":{\"lForearmBend\":[0,-15,0]}},{\"frame\":30,\"bones\":{\"lForearmBend\":[0,-55,0]}}]}\n``` (или простой `pose_and_keyframe`)");
                sb.AppendLine("   - Смысловое позирование в сцене (ступ/диван/кровать/мостик без угадывания координат): сначала ```agent_tool\n{\"tool\":\"inspect_scene_spatial\"}\n``` (`world_bbox`, `seatTopYCm`, `contactZones`), затем ```agent_tool\n{\"tool\":\"fit_pose_to_surface\",\"mode\":\"sit_on_object\",\"targetObject\":\"Chair\"}\n``` (`sit_on_object` / `lie_on_object` / `bridge_on_floor` / `stand_on_surface`)");
                sb.AppendLine("   - **Биомеханический C#-солвер (`solve_bio_transition`)** — для плавной анимации с калибровкой длин морфированных костей, удержанием стоп/рук (`ik_limbs`), волной позвоночника, авто-JCM, физикой груди/волос/одежды/украшений и жёсткими сокетами пропсов в руках выводи декларативный JSON (Hub сам посчитает кадры и запечёт их в DAZ с `Undo`): ```agent_tool\n{\"action\":\"solve_bio_transition\",\"archetype\":\"humanoid\",\"fps\":30,\"start_frame\":0,\"end_frame\":60,\"easing\":\"ease_in_out_back\",\"ik_limbs\":{\"floor_level\":0.0,\"locked_effectors\":[\"left_leg\",\"right_leg\"]},\"auto_jcm_morphs\":{\"enabled\":true,\"include_clothing_meshes\":true},\"procedural_physics\":{\"breathing\":{\"enabled\":true},\"clothing\":{\"enabled\":true,\"min_inward_angle_deg\":-5.0}},\"rigid_sockets\":[{\"prop_node\":\"Weapon_Right\",\"attach_bone\":\"rHand\",\"maintain_initial_offset\":true}]}\n```");
                sb.AppendLine("7) Смена материалов Iray/PBR, цвета, прозрачности, карт текстур и пресетов `.duf` (`set_surface_material`, с Undo): фильтр `target`/`targetCategory`/`slotPattern`, параметры `preset`/`baseColor`/`roughness`/`metallic`/`cutoutOpacity`, карты `diffusePath`/`roughnessPath`/`normalPath`/`opacityPath`, `.duf` `presetPath` или `subAction:\"list_surfaces\"`: ```agent_tool\n{\"tool\":\"set_surface_material\",\"targetCategory\":\"clothing\",\"slotPattern\":\"*dress*\",\"preset\":\"silk\",\"baseColor\":\"#8B1E3F\",\"cutoutOpacity\":0.95}\n```");
                sb.AppendLine("   - Локальная генерация бесшовных PBR-текстур через SD / Flux + валидация + опциональное применение на поверхности (`generate_pbr_texture`): ```agent_tool\n{\"tool\":\"generate_pbr_texture\",\"prompt\":\"seamless dark velvet gold embroidery fabric\",\"assetName\":\"Velvet_Dress\",\"materialHint\":\"silk\",\"width\":1024,\"height\":1024,\"seamless\":true,\"applyToTarget\":true,\"targetCategory\":\"clothing\"}\n```");
                sb.AppendLine("8) Импорт .fbx / .bvh (Mixamo) / .obj: ```agent_tool\n{\"tool\":\"import_3d_file\",\"path\":\"D:/anim.bvh\"}\n```");
                sb.AppendLine("   - Сквозной экспорт FBX (`export_station_fbx`, напрямую или через Blender headless fallback): ```agent_tool\n{\"tool\":\"export_station_fbx\",\"path\":\"D:/Out/DAZ_Export.fbx\",\"selectedOnly\":false,\"bakeAnim\":true}\n```");
                sb.AppendLine("9) Визуальная QA-проверка 4 ракурсов + VLM (`capture_qa_views` / `render_qa_check`): ```agent_tool\n{\"tool\":\"capture_qa_views\",\"focus\":\"проверь посадку и позу\"}\n``` (или `render_qa_check`)");
                sb.AppendLine("10) Геометрическая QA-валидация (полы, NaN, материалы, кости): ```agent_tool\n{\"tool\":\"validate_scene_qa\"}\n```");
                sb.AppendLine("11) Детерминированный JSON-рецепт (`pose_to_pose`, `fit_clothing`, `morph_by_condition`, `material_swap`, `convert_model` с авто-QA — предпочитай его произвольному коду!): ```agent_tool\n{\"tool\":\"run_recipe\",\"recipe\":\"pose_to_pose\",\"target\":\"Genesis8Female\",\"fps\":30,\"interpolation\":\"TCB\",\"clearRange\":true,\"keepFeetOnFloor\":true,\"poses\":[{\"frame\":0,\"bones\":{\"lForearmBend\":[0,-25,0]}},{\"frame\":30,\"bones\":{\"lForearmBend\":[0,-55,0]}}]}\n```");
                sb.AppendLine("12) Произвольный ES5-код (только короткие бездиалоговые операции сцены/света/плагинов — БЕЗ dForce UI-диалогов!): ```agent_tool\n{\"tool\":\"exec_daz\",\"code\":\"...\"}\n```");
                sb.AppendLine("13) Передать эстафету (Blender headless / Max3ds / ModKit / Unreal / Unity): ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                sb.AppendLine("Правила: DAZ Script UI-зависим (dForce и тяжёлые модальные диалоги зависают). Используй DAZ для поиска ассетов (`search_library`/`search_morphs`), загрузки `.duf`, базовых морфов, `solve_bio_transition`, точечной настройки поверхностей (`set_surface_material`) и экспорта FBX; тяжёлую геометрию, посадку/симуляцию одежды, веса и QA передавай в Blender headless через `request_hub_handoff` -> `Blender`. Для типовых операций предпочитай `solve_bio_transition`, `run_recipe` или структурированные инструменты.");
                break;

            case CopilotContext.Blender:
                var blenderModeNote = preferBlenderHeadless
                    ? "HEADLESS --background (основной исполнитель с .blend сценой)"
                    : "LIVE TCP :17346 + HEADLESS FALLBACK";
                sb.AppendLine($"=== АВТО-ЦИКЛ АГЕНТА BLENDER 4.2–5.2 ({blenderModeNote}) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены (меши, Shape Keys, аддоны, материалы, экшены, весовые группы): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Детерминированный JSON-рецепт (`pose_to_pose` с `poses` / `fps: 30` / `interpolation: \"BEZIER\"` / `handleType: \"AUTO_CLAMPED\"` / `clearRange` / `keepFeetOnFloor` / `footContacts` / `handContacts`, `fit_clothing` с `crossGen`, `morph_by_condition`, `material_swap`, `convert_model`, `transform_species_hybrid` с авто `validate_scene_qa` — предпочитай его длинному `exec_blender`!): ```agent_tool\n{\"tool\":\"run_recipe\",\"recipe\":\"pose_to_pose\",\"target\":\"root\",\"fps\":30,\"interpolation\":\"BEZIER\",\"handleType\":\"AUTO_CLAMPED\",\"clearRange\":true,\"keepFeetOnFloor\":true,\"footContacts\":\"both\",\"pinMode\":\"hybrid\",\"poses\":[{\"frame\":0,\"bones\":{\"spine_01\":[0,0,0]}},{\"frame\":15,\"bones\":{\"spine_01\":[8,0,0]}},{\"frame\":30,\"bones\":{\"spine_01\":[15,0,0]}}]}\n```");
                sb.AppendLine("3) Творческие и риг-действия Blender:");
                sb.AppendLine("   - Поиск/аудит Shape Keys (`search_shape_keys` / `get_active_shape_keys`, поддерживаются `category`=`expressions`/`shapes`/`pose_controls` и `get_active_morphs`): ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"search_shape_keys\",\"query\":\"smile\",\"category\":\"expressions\"}\n```");
                sb.AppendLine("   - Изменить/анимировать Shape Keys (подстроки/синонимы, `clampToLimits: true`, `resetOthers`, `frame`): ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"set_shape_keys\",\"target\":\"Mesh\",\"clampToLimits\":true,\"shapes\":{\"Smile\":1.0},\"frame\":15}\n```");
                sb.AppendLine("   - Полная анимация от позы к позе с Slotted Actions (Blender 4.4–5.2), `AUTO_CLAMPED`, пиннингом рук `handContacts` и стоп `keepFeetOnFloor`/`footContacts`: ```agent_tool\n{\"tool\":\"pose_to_pose_animate\",\"target\":\"Armature\",\"fps\":30,\"interpolation\":\"BEZIER\",\"handleType\":\"AUTO_CLAMPED\",\"clearRange\":true,\"keepFeetOnFloor\":true,\"poses\":[{\"frame\":0,\"bones\":{\"spine_01\":[0,0,0]}},{\"frame\":30,\"bones\":{\"spine_01\":[15,0,0]}}]}\n``` (или точечные ключи `pose_bone_keyframe`)");
                sb.AppendLine("   - **Биомеханический C#-солвер (`solve_bio_transition`)**: для Multi-Limb IK (`0/2/4/6–8` конечностей), волны хвоста/наги (`tail_wave`), махов крыльев (`wing_flap`), дыхания/физики груди/волос/одежды/украшений, авто-JCM (тело + одежда) и сокетов пропсов выводи декларативный JSON — Hub сам запечёт ключи в Slotted Action Blender: ```agent_tool\n{\"action\":\"solve_bio_transition\",\"archetype\":\"humanoid\",\"fps\":30,\"start_frame\":0,\"end_frame\":60,\"easing\":\"ease_in_out_back\",\"calibrate_morphed_bone_lengths\":true,\"ik_limbs\":{\"floor_level\":0.0,\"locked_effectors\":[\"left_leg\",\"right_leg\"]},\"auto_jcm_morphs\":{\"enabled\":true,\"include_clothing_meshes\":true},\"procedural_physics\":{\"breathing\":{\"enabled\":true},\"clothing\":{\"enabled\":true,\"min_inward_angle_deg\":-5.0}},\"rigid_sockets\":[{\"prop_node\":\"Weapon_Right\",\"attach_bone\":\"hand_r\",\"maintain_initial_offset\":true}]}\n```");
                sb.AppendLine("   - IK и фиксация стоп на полу (против скольжения при смене позы/анимации): ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"apply_foot_ik_contacts\",\"feet\":\"both\",\"pinMode\":\"hybrid\",\"floorZ\":0.0,\"bakeToKeyframes\":true}\n```");
                sb.AppendLine("   - Смысловое позирование в сцене (стул, диван, кровать, мостик без проваливания и левитации): сначала запроси `world_bbox` (`seatTopZ`) и `contactZones` через ```agent_tool\n{\"tool\":\"inspect_scene_spatial\"}\n```, затем примени ```agent_tool\n{\"tool\":\"fit_pose_to_surface\",\"mode\":\"sit_on_object\",\"targetObject\":\"Chair\"}\n``` (`mode`: `sit_on_object` / `lie_on_object` / `bridge_on_floor` / `stand_on_surface` с `BVHTree` анти-клиппингом и авто-`validate_scene_qa`)");
                sb.AppendLine("   - Кросс-поколенческая посадка одежды (Shrinkwrap + перенос весов + Corrective Smooth, G8↔G9 без Auto-Fit): ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"fit_clothing_cross_gen\",\"bodyTarget\":\"Genesis9_Body\",\"itemName\":\"G8_Jacket\",\"shrinkwrap\":true,\"transferWeights\":true,\"correctiveSmooth\":true}\n``` (или через `run_recipe` `fit_clothing` с `\"crossGen\": true`)");
                sb.AppendLine("   - Прямая конвертация поколений Genesis ↔ Genesis (`G1–G9`: T/A-Pose с защитой Shape Keys + ремаппинг костей через `bone_mapping.json` + опциональный FBX экспорт для DAZ): ```agent_tool\n{\"tool\":\"convert_genesis\",\"target\":\"Genesis8Female\",\"sourceGeneration\":\"G8F\",\"targetGeneration\":\"G9\",\"convertPose\":true,\"remapBones\":true,\"exportPath\":\"D:/Out/Converted_G9.fbx\"}\n``` (или `run_recipe` `convert_model` с `\"targetGeneration\": \"G9\"`)");
                sb.AppendLine("   - Сборка гибридных существ (`assemble_hybrid_creature`: `centaur`, `fairy_winged`, `harpy`, `naga_lamia` — обрезка без порчи лица и Shape Keys, `bridge_edge_loops`, `join_armatures`, перенос весов на шве, `Z=0` и авто-QA): ```agent_tool\n{\"tool\":\"assemble_hybrid_creature\",\"archetype\":\"centaur\",\"upperObject\":\"Human_Body\",\"lowerObject\":\"Horse_Body\",\"floorZ\":0.0}\n``` (или `run_recipe` `transform_species_hybrid`)");
                sb.AppendLine("   - Послойная подгонка стека `body → underwear → clothing → armor → shoes → jewelry` (`fit_clothing_layers` с Shrinkwrap `0.002–0.006` м + Data Transfer весов + Corrective Smooth + авто-QA клиппинга; украшения и очки автоматически крепятся жёстко без Shrinkwrap): ```agent_tool\n{\"tool\":\"fit_clothing_layers\",\"bodyTarget\":\"ZoiFemale_Body\",\"layers\":[{\"name\":\"Bra_Mesh\",\"layer\":\"underwear\",\"offset\":0.002},{\"name\":\"Dress_Mesh\",\"layer\":\"clothing\",\"offset\":0.005},{\"name\":\"Earrings_Mesh\",\"layer\":\"jewelry\",\"bone\":\"head\"}]}\n```");
                sb.AppendLine("   - Жёсткое крепление украшения/аксессуара/очков/серёг к кости БЕЗ деформации Shrinkwrap (`rigid_bone_attach`): ```agent_tool\n{\"tool\":\"rigid_bone_attach\",\"object\":\"Glasses_Mesh\",\"bone\":\"head\",\"attachMode\":\"bone_parent\"}\n```");
                sb.AppendLine("   - Параметрическое моделирование ИИ (`create_primitive_part`, `edit_mesh_bmesh`, `add_or_apply_modifier` с защитой Shape Keys): ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"create_primitive_part\",\"primitive\":\"torus\",\"name\":\"Waist_Belt\",\"location\":[0,0,0.95],\"dimensions\":[0.34,0.24,0.06],\"parent\":\"root\",\"bone\":\"spine_01\"}\n``` | правка `edit_mesh_bmesh` (`operation`: `translate`/`scale`/`extrude`/`smooth`/`bisect`/`inset`/`bevel`) | стек `add_or_apply_modifier` (`type`: `SUBSURF`/`SOLIDIFY`/`MIRROR`/`BEVEL`/`SHRINKWRAP`/`BOOLEAN`/`DISPLACE`/`LATTICE`/`DATA_TRANSFER`, `mode`: `add`/`apply`)");
                sb.AppendLine("   - Смена цвета, материала и PBR-текстур (`material_texture_swap` / `assign_pbr_material`: фильтр `target`/`targetCategory`/`slotPattern` например `*skin*`/`*leather*`/`*sofa*`, `preset`=`skin`/`silk`/`denim`/`gold`/`silver`/`wood`/`fabric`/`glass`, `#RRGGBB`, карты `diffusePath`/`roughnessPath`/`metallicPath`/`normalPath` с авто-Non-Color и обновлением `materials_spec.json`): ```agent_tool\n{\"tool\":\"material_texture_swap\",\"targetCategory\":\"clothing\",\"slotPattern\":\"*dress*\",\"preset\":\"silk\",\"baseColor\":\"#8B1E3F\"}\n```");
                sb.AppendLine("   - Локальная генерация PBR-текстур (A1111/ComfyUI Flux) + синтез Normal/Roughness/Metallic/AO + проверка качества + применение в Blender (`generate_pbr_texture`): ```agent_tool\n{\"tool\":\"generate_pbr_texture\",\"prompt\":\"seamless worn brown leather texture\",\"assetName\":\"Jacket_Leather\",\"materialHint\":\"leather\",\"width\":1024,\"height\":1024,\"seamless\":true,\"applyToTarget\":true,\"targetCategory\":\"clothing\",\"slotPattern\":\"*leather*\"}\n```");
                sb.AppendLine("   - Лимит весов + нормализация: ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"limit_weights_and_normalize\",\"limit\":4}\n```");
                sb.AppendLine("   - Очистка суффиксов .001+ / UV1: action=`cleanup_bone_suffixes` или `ensure_uv1_lightmap`");
                sb.AppendLine("   - Экспорт FBX: ```agent_tool\n{\"tool\":\"export_station_fbx\",\"path\":\"D:/Out/Asset.fbx\",\"selectedOnly\":false,\"bakeAnim\":true}\n``` (или `blender_action` с `export_modkit_fbx`/`export_ue5_fbx`/`export_unity_fbx`/`export_daz_fbx`)");
                sb.AppendLine("4) Быстрый авто-рендер 4 ракурсов + VLM-проверка (`capture_qa_views` / `render_qa_check`, Workbench): ```agent_tool\n{\"tool\":\"capture_qa_views\",\"focus\":\"проверь геометрию, одежду и позу\"}\n``` (алиас: `render_qa_check`)");
                sb.AppendLine("5) Геометрический QA-аудит (`unmappedBones`, NaN матриц, материалы, `BVHTree` клиппинг, стопы на полу): ```agent_tool\n{\"tool\":\"validate_scene_qa\"}\n```");
                sb.AppendLine("6) Произвольный bpy-скрипт (аддоны, анимация, модификаторы, HDRI, VSE звук): ```agent_tool\n{\"tool\":\"exec_blender\",\"code\":\"import bpy\\n...\"}\n```");
                sb.AppendLine("7) Запросить передачу эстафеты в Unreal / Unity / ModKit / DAZ / Max3ds: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Unreal\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.Max3ds:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА 3DS MAX (ВЫЗОВ ИНСТРУМЕНТОВ С UNDO) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены 3ds Max (объекты, Skin, Morpher, плагины, материалы, таймлайн): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Готовые действия 3ds Max (с Undo):");
                sb.AppendLine("   - Лимит Skin до 4 костей: ```agent_tool\n{\"tool\":\"max_action\",\"action\":\"set_skin_bone_limit\",\"limit\":4}\n```");
                sb.AppendLine("   - Изменить Morpher каналы: ```agent_tool\n{\"tool\":\"max_action\",\"action\":\"set_morpher_channels\",\"channels\":{\"Smile\":85}}\n```");
                sb.AppendLine("   - ResetXForm + Pivot(0,0,0) / сквозной экспорт FBX: ```agent_tool\n{\"tool\":\"export_station_fbx\",\"path\":\"D:/Out/Max_Asset.fbx\",\"selectedOnly\":false,\"bakeAnim\":true}\n``` (или `max_action` с `reset_xform_and_pivot`)");
                sb.AppendLine("   - **Биомеханический C#-солвер (`solve_bio_transition`)**: для процедурной анимации, Multi-Limb IK, физики и Morpher-ключей выводи JSON `solve_bio_transition` — Hub сам выполнит расчёт и запечёт ключи в 3ds Max внутри `pymxs.undo`/`animate`: ```agent_tool\n{\"action\":\"solve_bio_transition\",\"archetype\":\"humanoid\",\"fps\":30,\"start_frame\":0,\"end_frame\":60,\"easing\":\"ease_in_out_back\",\"ik_limbs\":{\"floor_level\":0.0,\"locked_effectors\":[\"left_leg\",\"right_leg\"]},\"auto_jcm_morphs\":{\"enabled\":true,\"include_clothing_meshes\":true},\"procedural_physics\":{\"breathing\":{\"enabled\":true},\"clothing\":{\"enabled\":true,\"min_inward_angle_deg\":-5.0}}}\n```");
                sb.AppendLine("3) Визуальная и геометрическая QA-проверка (4 ракурса PNG в 3ds Max + VLM; `validate_scene_qa` через Blender headless fallback): ```agent_tool\n{\"tool\":\"capture_qa_views\",\"focus\":\"проверь скин, оси +Z up и посадку\"}\n``` | ```agent_tool\n{\"tool\":\"validate_scene_qa\"}\n```");
                sb.AppendLine("4) Произвольный pymxs-скрипт: ```agent_tool\n{\"tool\":\"exec_max\",\"code\":\"import pymxs\\nrt = pymxs.runtime\\n...\"}\n```");
                sb.AppendLine("5) Запросить передачу эстафеты: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Unreal\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.ModKit:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА INZOI MODKIT (QA-ИНСПЕКТОР И УПАКОВКА UE5) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг:");
                sb.AppendLine("1) Полный аудит FBX, костей, слотов и текстур: ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Конвертация текстур в UE5 PBR (_D, DirectX _N, _ORM): ```agent_tool\n{\"tool\":\"convert_textures_ue5\"}\n```");
                sb.AppendLine("3) Финальная сборка, Blender headless-подготовка и запись `modkit_qa_report.json` в ModKitProjectsDir: ```agent_tool\n{\"tool\":\"prepare_modkit_package\",\"convertTextures\":true,\"runBlenderHeadlessPass\":true,\"requireUcxCollisionForStaticProp\":true,\"requireUv1\":true}\n```");
                sb.AppendLine("4) Визуальный QA / экспорт FBX / геом-аудит через Blender headless fallback: ```agent_tool\n{\"tool\":\"capture_qa_views\",\"focus\":\"проверь скин InzoiBase, коллизии UCX_ и материалы\"}\n``` | ```agent_tool\n{\"tool\":\"export_station_fbx\",\"path\":\"D:/Out/ModKit_Ready.fbx\"}\n``` | ```agent_tool\n{\"tool\":\"validate_scene_qa\"}\n```");
                sb.AppendLine("5) Передать эстафету в Blender / DAZ / Unreal / Unity: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.Unreal:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА UNREAL ENGINE 5 (PYTHON LIVE BRIDGE :17348) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг:");
                sb.AppendLine("1) Снимок сцены и Content Browser UE5 (акторы, SkeletalMeshes, морфы, плагины): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Конвертация текстур в стандарт UE5 (_D, DirectX _N, _ORM): ```agent_tool\n{\"tool\":\"convert_textures_ue5\"}\n``` (или генерация PBR с нуля: `{\"tool\":\"generate_pbr_texture\",\"prompt\":\"...\",\"convertForTarget\":true,\"targetProfile\":\"ue5\"}`)");
                sb.AppendLine("3) Действия в открытом редакторе UE5 (с ScopedEditorTransaction Undo):");
                sb.AppendLine("   - Импорт FBX: ```agent_tool\n{\"tool\":\"ue5_action\",\"action\":\"import_fbx\",\"path\":\"D:/out.fbx\",\"destinationPath\":\"/Game/Imported/Characters\",\"skeletal\":true,\"importMorphs\":true}\n```");
                sb.AppendLine("   - Импорт PBR текстур: ```agent_tool\n{\"tool\":\"ue5_action\",\"action\":\"import_textures_ue5\",\"texturesDir\":\"D:/tex\",\"destinationPath\":\"/Game/Imported/Textures\"}\n```");
                sb.AppendLine("   - Создать MaterialInstance: ```agent_tool\n{\"tool\":\"ue5_action\",\"action\":\"create_material_instance\",\"name\":\"MI_Hero\",\"parentMaterial\":\"/Game/M_Base\",\"textures\":{\"BaseColor\":\"/Game/Imported/Textures/T_Hero_D\"}}\n```");
                sb.AppendLine("   - Сквозной экспорт FBX из UE5 и QA-рендер 4 ракурсов уровня (+Z up, fallback в Blender при офлайне): ```agent_tool\n{\"tool\":\"export_station_fbx\",\"path\":\"D:/Out/UE5_Export.fbx\",\"target\":\"/Game/Imported/Characters/Hero\"}\n``` | ```agent_tool\n{\"tool\":\"capture_qa_views\",\"focus\":\"проверь SkeletalMesh и материалы UE5\"}\n```");
                sb.AppendLine("   - **Биомеханический C#-солвер (`solve_bio_transition`)**: запекает плавный `AnimSequence`, кривые `MorphTarget` и пропсы в UE5 внутри `ScopedEditorTransaction`: ```agent_tool\n{\"action\":\"solve_bio_transition\",\"archetype\":\"humanoid\",\"fps\":30,\"start_frame\":0,\"end_frame\":60,\"easing\":\"ease_in_out_back\",\"ik_limbs\":{\"floor_level\":0.0,\"locked_effectors\":[\"left_leg\",\"right_leg\"]},\"auto_jcm_morphs\":{\"enabled\":true,\"include_clothing_meshes\":true},\"procedural_physics\":{\"breathing\":{\"enabled\":true},\"clothing\":{\"enabled\":true}}}\n```");
                sb.AppendLine("4) Произвольный unreal Python-код: ```agent_tool\n{\"tool\":\"exec_ue5\",\"code\":\"import unreal\\n...\"}\n```");
                sb.AppendLine("5) Передать эстафету: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.Unity:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА UNITY (HUMANOID / URP / HDRP BRIDGE :17349) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг (ВНИМАНИЕ: в Unity нет команды exec — используй только структурированные инструменты и action):");
                sb.AppendLine("1) Снимок сцены Unity (Render Pipeline URP/HDRP, Animators/Humanoid, BlendShapes, пакеты): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Конвертация текстур под Unity (_Albedo, OpenGL _Normal БЕЗ инверсии Y, _MaskMap [R=Metal, G=AO, A=Smoothness]): ```agent_tool\n{\"tool\":\"convert_textures_unity\"}\n``` (или генерация PBR с нуля: `{\"tool\":\"generate_pbr_texture\",\"prompt\":\"...\",\"convertForTarget\":true,\"targetProfile\":\"unity_urp\"}`)");
                sb.AppendLine("3) Действия и QA в открытом редакторе Unity:");
                sb.AppendLine("   - Импорт FBX как Humanoid (scale 0.01): ```agent_tool\n{\"tool\":\"unity_action\",\"action\":\"import_fbx_humanoid\",\"path\":\"D:/out.fbx\",\"assetPath\":\"Assets/Imported/Character.fbx\",\"humanoid\":true,\"globalScale\":0.01}\n```");
                sb.AppendLine("   - Настроить URP/HDRP материал: ```agent_tool\n{\"tool\":\"unity_action\",\"action\":\"setup_urp_hdrp_material\",\"materialPath\":\"Assets/Imported/M_Hero.mat\",\"albedoPath\":\"Assets/Imported/Textures/T_Hero_Albedo.png\"}\n```");
                sb.AppendLine("   - Установить BlendShape: ```agent_tool\n{\"tool\":\"unity_action\",\"action\":\"set_blendshapes\",\"target\":\"Hero\",\"shape\":\"Smile\",\"weight\":85}\n```");
                sb.AppendLine("   - QA-валидация Unity ассета (SkinnedMeshRenderer, Humanoid Avatar, Missing Scripts, розовые шейдеры): ```agent_tool\n{\"tool\":\"validate_unity_asset\",\"assetPath\":\"Assets/Imported/Character.fbx\",\"target\":\"Hero\"}\n```");
                sb.AppendLine("   - Сквозной экспорт FBX (+ авто-fallback в Blender, если не установлен FBX Exporter) и QA-рендер 4 ракурсов: ```agent_tool\n{\"tool\":\"export_station_fbx\",\"path\":\"D:/Out/Unity_Export.fbx\",\"target\":\"Hero\"}\n``` | ```agent_tool\n{\"tool\":\"capture_qa_views\",\"focus\":\"проверь URP/HDRP материалы и Humanoid позу\"}\n```");
                sb.AppendLine("   - **Биомеханический C#-солвер (`solve_bio_transition`)**: расчёт в C# и запекание `AnimationClip` (Y-Up, scale `0.01`) + BlendShapes в Unity с `Undo`: ```agent_tool\n{\"action\":\"solve_bio_transition\",\"archetype\":\"humanoid\",\"fps\":30,\"start_frame\":0,\"end_frame\":60,\"easing\":\"ease_in_out_back\",\"ik_limbs\":{\"floor_level\":0.0,\"locked_effectors\":[\"left_leg\",\"right_leg\"]},\"auto_jcm_morphs\":{\"enabled\":true,\"include_clothing_meshes\":true},\"procedural_physics\":{\"breathing\":{\"enabled\":true},\"clothing\":{\"enabled\":true}}}\n```");
                sb.AppendLine("4) Передать эстафету: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                break;

            default:
                sb.AppendLine("=== РЕЖИМ ДИСПЕТЧЕРА UNIVERSAL 3D HUB ===");
                sb.AppendLine("Можешь запросить снимок через ```agent_tool\n{\"tool\":\"inspect_scene\"}\n``` или передачу эстафеты в DAZ / Blender / Max3ds / ModKit / Unreal / Unity.");
                break;
        }
    }

    private void AppendContextScopedDocs(
        StringBuilder sb,
        CopilotContext context,
        bool isAgentLoopEnabled,
        string? latestUserPrompt)
    {
        var promptLower = (latestUserPrompt ?? string.Empty).ToLowerInvariant();
        var wantsAnim = ContainsAny(promptLower, "аним", "ключ", "кадр", "bvh", "mixamo", "mocap", "таймлайн", "брейкдаун", "плавн", "fps", "anim", "frame", "pose_to_pose", "pose_to_pose_animate", "keepfeetonfloor", "handcontacts", "slotted", "bezier", "auto_clamped", "clearrange", "tcb", "solve_bio_transition", "solve_bio", "bio_transition", "tail_wave", "wing_flap", "rigid_sockets", "auto_jcm", "breathing", "pectorals", "jewelry_pendulums", "дыхан", "физик", "маятник", "крыл", "хвост", "нага", "сокет", "jcm", "ik");
        var wantsPose = ContainsAny(promptLower, "поз", "зеркал", "pose", "mirror", "rest", "pose_to_pose", "handcontacts", "footcontacts", "стул", "диван", "кресл", "кроват", "мостик", "посад", "сяд", "сид", "ляг", "леж", "поверхност", "опор", "sit", "chair", "sofa", "couch", "bed", "lie", "bridge", "semantic_pose", "inspect_scene_spatial", "fit_pose_to_surface");
        var wantsMorph = ContainsAny(promptLower, "морф", "уш", "карлик", "гигант", "рост", "лиц", "эмоц", "клык", "вампир", "фигур", "пропорц", "атлет", "худе", "толст", "возраст", "мышеч", "shapekey", "shape key", "blendshape", "morph", "morph_by_condition", "ear", "dwarf", "scale", "face");
        var wantsMat = ContainsAny(promptLower, "материал", "шейдер", "текстур", "поверхност", "прозрач", "pbr", "node", "emission", "iray", "rough", "normal", "maskmap", "orm", "цвет", "перекрас", "золот", "серебр", "шелк", "шёлк", "джинс", "стекл", "дерев", "color", "tint", "silk", "leather", "gold", "silver", "denim", "wood", "glass", "surface", "cutout", "opacity", "material_texture_swap", "material_swap", "set_surface_material", "daz_material_swap", "generate_pbr_texture", "sd", "flux", "comfy", "a1111", "сгенерируй", "тайл");
        var wantsLight = ContainsAny(promptLower, "свет", "hdri", "ламп", "освещ", "light", "world", "render");
        var wantsAudio = ContainsAny(promptLower, "звук", "аудио", "wav", "голос", "липсинк", "lipsync", "sound", "audio");
        var wantsClothing = ContainsAny(promptLower, "одежд", "волос", "генит", "фит", "надет", "одет", "одень", "раздет", "разден", "снят", "сним", "гардероб", "бель", "туфл", "сапог", "ботин", "обув", "каблук", "украшен", "кольц", "серьг", "очк", "подгон", "cloth", "hair", "genital", "fit", "duf", "transfer", "переслать", "блендер", "wardrobe", "undress", "dress", "underwear", "lingerie", "shoes", "heels", "jewelry", "accessories", "genesis", "convert_genesis", "поколен", "конверт", "t-pose", "a-pose");
        var wantsModeling = ContainsAny(promptLower, "модел", "пропс", "примитив", "экструд", "выдав", "ремень", "пояс", "кольц", "рог", "крыл", "мебел", "стул", "диван", "аксессуар", "украшен", "bmesh", "subsurf", "solidify", "bevel", "boolean", "mirror", "lattice", "primitive", "modeling", "sculpt", "prop");

        // Творческие скиллы подгружаем точечно по намерению пользователя (экономия токенов под 8 ГБ VRAM)
        if (wantsAnim) AppendDocSection(sb, "skills/creative_animation_timeline.md", 5600);
        if (wantsPose) AppendDocSection(sb, "skills/creative_posing_mirror.md", 3400);
        if (wantsMorph || ContainsAny(promptLower, "кентавр", "фея", "гарпия", "нага", "ламия", "гибрид", "крыль", "хвост", "centaur", "fairy", "harpy", "naga", "lamia", "hybrid", "transform_species_hybrid", "assemble_hybrid_creature"))
        {
            if (wantsMorph) AppendDocSection(sb, "skills/creative_morphs_shapekeys.md", 1900);
            if (ContainsAny(promptLower, "карлик", "гигант", "уш", "клык", "вампир", "рост", "dwarf", "ear", "кентавр", "фея", "гарпия", "нага", "ламия", "гибрид", "крыль", "хвост", "centaur", "fairy", "harpy", "naga", "lamia", "hybrid", "transform_species_hybrid", "assemble_hybrid_creature"))
                AppendDocSection(sb, "skills/creative_proportions_fantasy.md", 7400);
        }
        if (wantsMat) AppendDocSection(sb, "skills/creative_materials_nodes.md", 2800);
        if (wantsLight) AppendDocSection(sb, "skills/creative_lighting_hdri.md", 1800);
        if (wantsAudio) AppendDocSection(sb, "skills/creative_audio_lipsync.md", 1800);
        if (wantsModeling) AppendDocSection(sb, "skills/creative_modeling_blender.md", 2100);

        if (context == CopilotContext.DAZ)
        {
            var anySpecific = wantsAnim || wantsMorph || wantsClothing || wantsPose || wantsMat || wantsLight || wantsAudio;
            if (!anySpecific || wantsClothing)
                AppendDocSection(sb, "skills/daz_cross_gen_clothing.md", 7400);
            if (!anySpecific || wantsMorph)
                AppendDocSection(sb, "skills/daz_morphs_and_faces.md", 2000);
            if (!anySpecific || wantsAnim)
                AppendDocSection(sb, "skills/daz_animation_and_mocap.md", 4800);

            if (!isAgentLoopEnabled || ContainsAny(promptLower, "скрипт", "код", "dsa", "exec_daz"))
                AppendDocSection(sb, "daz_agent_api_ref.txt", 2400);
            return;
        }

        if (context == CopilotContext.Blender)
        {
            AppendDocSection(sb, "skills/blender_modkit_rigging.md", 2200);
            if (wantsClothing)
                AppendDocSection(sb, "skills/daz_cross_gen_clothing.md", 7400);
            if (!wantsMat && !wantsAnim && !wantsMorph && !wantsPose && !wantsModeling)
                AppendDocSection(sb, "skills/modkit_qa_and_textures.md", 1600);
            if (!isAgentLoopEnabled || ContainsAny(promptLower, "скрипт", "код", "bpy", "exec"))
                AppendDocSection(sb, "api_examples_ref.txt", 2400);
            return;
        }

        if (context == CopilotContext.Max3ds)
        {
            AppendDocSection(sb, "skills/max_cloth_and_skin.md", 2200);
            AppendDocSection(sb, "skills/blender_modkit_rigging.md", 1600);
            if (!isAgentLoopEnabled || ContainsAny(promptLower, "скрипт", "код", "pymxs", "cloth", "skin"))
                AppendDocSection(sb, "api_examples_ref.txt", 2200);
            return;
        }

        if (context == CopilotContext.ModKit)
        {
            AppendDocSection(sb, "skills/modkit_qa_and_textures.md", 2200);
            AppendDocSection(sb, "modkit_rules.md", 3400);
            AppendDocSection(sb, "bone_mapping_spec.md", 1600);
            return;
        }

        if (context == CopilotContext.Unreal)
        {
            AppendDocSection(sb, "skills/ue5_rigging_and_materials.md", 5200);
            AppendDocSection(sb, "skills/modkit_qa_and_textures.md", 1600);
            return;
        }

        if (context == CopilotContext.Unity)
        {
            AppendDocSection(sb, "skills/unity_humanoid_and_urp.md", 5600);
            AppendDocSection(sb, "bone_mapping_spec.md", 1400);
            return;
        }

        // General Hub Dispatcher
        AppendDocSection(sb, "skills/blender_modkit_rigging.md", 1600);
        AppendDocSection(sb, "skills/ue5_rigging_and_materials.md", 1500);
        AppendDocSection(sb, "skills/unity_humanoid_and_urp.md", 1500);
        AppendDocSection(sb, "bone_mapping_spec.md", 1600);
    }

    private static string GetAgentTitle(CopilotContext context) => context switch
    {
        CopilotContext.DAZ => "DAZ Studio",
        CopilotContext.Blender => "Blender 4.2–5.2",
        CopilotContext.Max3ds => "Autodesk 3ds Max",
        CopilotContext.ModKit => "inZOI ModKit",
        CopilotContext.Unreal => "Unreal Engine 5",
        CopilotContext.Unity => "Unity URP/HDRP",
        _ => "Диспетчер Universal 3D Hub"
    };

    private static bool ContainsAny(string text, params string[] needles)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        foreach (var needle in needles)
        {
            if (text.Contains(needle, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private void AppendDocSection(StringBuilder sb, string docName, int maxChars)
    {
        if (!_docsCache.TryGetValue(docName, out var text) || string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        sb.AppendLine();
        sb.AppendLine($"--- {docName} ---");
        sb.AppendLine(text.Length <= maxChars ? text : text[..maxChars] + "\n...[сокращено]");
    }

    private static string FormatContextDescription(CopilotContext context) => context switch
    {
        CopilotContext.DAZ => "DAZ Studio (Genesis 1/2/3/8/9, Y-Up, см, морфы, позы, таймлайн 30fps, материалы Iray, .dsa)",
        CopilotContext.Blender => "Blender 4.2–5.2 (bpy, Shape Keys, Pose Mode, Principled BSDF, VSE аудио, Z-Up, UV1, UCX_)",
        CopilotContext.Max3ds => "Autodesk 3ds Max 2024+ (pymxs, см, Z-Up, Skin bone_Limit=4, Morpher, Cloth)",
        CopilotContext.ModKit => "inZOI ModKit / UE5 Base (root в 0,0,0, макс. 4 кости, DirectX _N, _ORM, слоты MI_)",
        CopilotContext.Unreal => "Unreal Engine 5 (UE5_Mannequin/MetaHuman, Z-Up см, 4–8 весов, DirectX _N, _ORM, ue5_live_bridge.py :17348)",
```

### `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs` (строки 1255-1505 из 3776)

```csharp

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
```

### `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs` (строки 2310-2395 из 3776)

```csharp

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