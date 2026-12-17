# Пакет задачи T-105

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-105",
  "turn": "agent",
  "base": "0f1f980",
  "round": 5,
  "bounces": 0,
  "updated": "2026-12-17T12:55:00-08:00",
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
      "status": "awaiting_windows_verify",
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
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs"
      ],
      "requirements": "Добавить PrepareModKitPackageAsync (prepare_modkit_package) по Docs/modkit_rules.md: проверка/подготовка костей InzoiBase, <=4 веса + Normalize All, root в (0,0,0), UV1, UCX_, проверка/конвертация текстур _D/_N DirectX/_ORM с сохранением modkit_qa_report.json.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-107",
      "title": "C# Интеграция инструментов в AiCopilotViewModel и ContextLoaderService",
      "status": "pending",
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
  "comment": "T-104 verified PASS on Windows (250/250 tests, no exec). T-105 implemented in Models/StationCapabilities.cs and Services/LiveBridgeService.cs (6-station capability/axis matrix + CaptureStationQaViewsAsync/ExportStationFbxAsync/ValidateStationSceneQaAsync/ExecuteStationStructuredActionAsync with transparent Blender headless --background fallback) with clean patch handoff/tasks/T-105/diff.patch against 0f1f980; awaiting Windows verify.ps1."
}
```


## Задача

# T-105 — C# Матрица `StationCapabilities` и fallback через Blender headless

- **Статус:** `awaiting_windows_verify`
- **База:** `0f1f980`
- **Целевые файлы:**
  - `Universal3DHub/Universal3DHub/Models/StationCapabilities.cs`
  - `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`
- **Патч относительно `0f1f980`:** `handoff/tasks/T-105/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-105/diff.patch`)

## Цель
1. Создать модель `StationCapabilities` для всех 6 станций (`DAZ`, `Blender`, `Max3ds`, `ModKit`, `Unreal`, `Unity`):
   - флаги `SupportsExec`, `SupportsDirectExportFbx`, `SupportsCaptureQaViews`, `SupportsDirectSceneQa`, `SupportsBlenderHeadlessFallback`;
   - координатные оси и масштаб (`UpAxis`, `ForwardAxis`, `UnitScaleCm`, `NormalConvention`, `TransportMode`, `BlenderFallbackExportAction`);
   - методы `ForStation(NodeType)`, `ForContext(CopilotContext)`, `All` и `FormatPromptSummary()`.
2. Добавить в `LiveBridgeService.cs`:
   - проверку `SupportsExec` в `ExecuteInLiveEditorAsync` (запрет `exec` для `Unity`/`ModKit`);
   - унифицированные маршрутизаторы `CaptureStationQaViewsAsync`, `ExportStationFbxAsync`, `ValidateStationSceneQaAsync`, `ExecuteStationStructuredActionAsync`;
   - правило `ShouldFallbackToBlenderHeadless` и прозрачный fallback через Blender headless (`--background`, `ExecuteBlenderHeadlessAsync`), если станция не поддерживает операцию напрямую (`ModKit`, `ValidateStationSceneQaAsync` для `Max3ds`/`Unreal`), если в Unity отсутствует `com.unity.formats.fbx` (`packageMissing`), либо если живой мост недоступен при наличии `BlenderHeadlessContext` (`SceneBlendPath` / `SeedFbxPath`).

## Критерии приёмки
1. `dotnet build Universal3DHub/Universal3DHub.sln -c Release` и `dotnet test Universal3DHub/Universal3DHub.sln -c Release` завершаются без ошибок.
2. `pwsh tools/verify.ps1` возвращает `STATUS: PASS`.



## Исходники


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