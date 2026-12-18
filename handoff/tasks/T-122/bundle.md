# Пакет задачи T-122

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-122",
  "turn": "agent",
  "base": "9c086c4",
  "round": 22,
  "bounces": 0,
  "updated": "2026-12-18T06:05:00-08:00",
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
      "status": "awaiting_windows_verify",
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
  "comment": "T-121 verified PASS (264/264). T-122 implemented in ModKitAdapter.cs and Scripts/blender_worker.py (Zoi height 165-175cm & A-pose/heel validation, mod_descriptor.json generation, and reverse ModKit FBX/PBR unpack to Blender/DAZ); awaiting Windows verification before T-123."
}
```


## Задача

# T-122 — inZOI ModKit: сверка A-позы/роста Zoi, дескрипторы и обратный разбор

- **Цель:** Добавить детерминированную сверку роста Zoi (`165–175` см), углов эталонной A-позы и смещения каблука (`heelOffsetCm`), генерацию метаданных мода (`mod_descriptor.json`), а также полный обратный разбор пакетов inZOI ModKit (`.fbx` + PBR-текстуры `_D` / DirectX `_N` / `_ORM` / `_M`) обратно в Blender / DAZ Studio.

## Что реализовано

1. **`Scripts/blender_worker.py`:**
   - Добавлена функция `measure_zoi_posture_and_heel` (замер роста `totalHeightCm` в пределах `165–175` см, углов A-позы `upperArmDownDeg` ≈ `-49.97°`, `elbowForwardBendDeg` ≈ `+35.92°`, `thighOutwardSplayDeg` ≈ `+2.50°` с допусками, нижней точки `minZCm` и `heelOffsetCm` с записью `zoi_posture_metrics.json`).
   - Добавлена функция `apply_heel_offset_grounding`: выравнивание мешей по полу `Z=0` и компенсация каблука `heelOffsetCm` (при сохранении `root=(0,0,0)` для скелета).
   - Добавлена функция `build_mod_descriptor_payload` для формирования `mod_descriptor.json` рядом с `manifest.json`.
   - Реализованы `strip_ucx_collision_meshes` и операция `operation == "unpack_modkit"` + исправление порядка осей для `ToDaz` (`Z-Up` для коррекции позы, обратного масштаба `uniformHeightScaleToDaz` ≈ `1.0593` и ре-таргетинга `InzoiBase -> Genesis`, и только затем разворот `Z-Up -> Y-Up` перед `export_fbx_for_daz`).

2. **`Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs`:**
   - Расширены модели `ModKitPrepareOptions`, `ModKitQaChecks`, `ModKitQaReport`, `ModKitPackageResult` (обратно-совместимо со значениями по умолчанию) и добавлены `ModKitZoiPostureMetrics`, `ModKitModDescriptor`, `ModKitUnpackProvenance`, `ModKitUnpackResult`.
   - В `PrepareModKitPackageAsync` добавлена сверка роста Zoi (`165–175` см, защита от метрового масштаба `< 5` см), углов A-позы, смещения каблука `heelOffsetCm` и приземления по `MinZ`, а также генерация `mod_descriptor.json` (с копированием в `Outbox/Job_<JobId>/`).
   - Реализован `UnpackModKitAssetAsync` (и интеграция в `ExportToWorkspaceAsync` в `Auto`-режиме): копирование FBX, чтение `mod_descriptor.json`, опциональный Blender `unpack_modkit`, обратная распаковка текстур (`_D` -> Diffuse, DirectX `_N` -> OpenGL Normal с Y-инверсией зелёного канала, `_ORM` -> `_AO` / `_Roughness` / `_Metallic`, `_M` -> Opacity), формирование OpenGL `materials_spec.json` и сохранение `modkit_unpack_provenance.json`.



## Исходники


### `Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs` (1483 строк)

```csharp
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;

namespace Universal3DHub.Services.Nodes;

public sealed record ModKitPrepareOptions(
    bool ConvertTextures = true,
    bool RunBlenderHeadlessPass = true,
    bool RequireUcxCollisionForStaticProp = true,
    bool RequireUv1 = true,
    bool FailOnErrors = false,
    IReadOnlyList<string>? KnownSceneObjects = null,
    bool? KnownHasUv1 = null,
    bool? KnownWeightsNormalized = null,
    int? KnownMaxBoneInfluences = null,
    double[]? KnownRootPosition = null,
    double? KnownHeightCm = null,
    double? KnownUpperArmDownDeg = null,
    double? KnownElbowForwardBendDeg = null,
    double? KnownThighOutwardSplayDeg = null,
    double? KnownHeelOffsetCm = null,
    double? KnownMinZCm = null,
    bool GenerateModDescriptor = true,
    string ModVersion = "1.0.0",
    bool RequireZoiHeightAndPoseCheck = false);

public sealed record ModKitQaIssue(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("severity")] string Severity,
    [property: JsonPropertyName("category")] string Category,
    [property: JsonPropertyName("detail")] string Detail);

public sealed record ModKitZoiPostureMetrics(
    [property: JsonPropertyName("heightCm")] double? HeightCm,
    [property: JsonPropertyName("expectedMinHeightCm")] double ExpectedMinHeightCm,
    [property: JsonPropertyName("expectedMaxHeightCm")] double ExpectedMaxHeightCm,
    [property: JsonPropertyName("heightWithinRange")] bool? HeightWithinRange,
    [property: JsonPropertyName("upperArmDownDeg")] double? UpperArmDownDeg,
    [property: JsonPropertyName("elbowForwardBendDeg")] double? ElbowForwardBendDeg,
    [property: JsonPropertyName("thighOutwardSplayDeg")] double? ThighOutwardSplayDeg,
    [property: JsonPropertyName("aPoseWithinTolerance")] bool? APoseWithinTolerance,
    [property: JsonPropertyName("aPoseDeviationsDeg")] IReadOnlyDictionary<string, double> APoseDeviations,
    [property: JsonPropertyName("heelOffsetCm")] double HeelOffsetCm,
    [property: JsonPropertyName("minZCm")] double? MinZCm,
    [property: JsonPropertyName("groundedAtZero")] bool? GroundedAtZero,
    [property: JsonPropertyName("postureVerified")] bool PostureVerified);

public sealed record ModKitCoordinateDescriptor(
    [property: JsonPropertyName("upAxis")] string UpAxis,
    [property: JsonPropertyName("forwardAxis")] string ForwardAxis,
    [property: JsonPropertyName("unitScaleCm")] double UnitScaleCm,
    [property: JsonPropertyName("normalFormat")] string NormalFormat);

public sealed record ModKitTextureMapEntry(
    [property: JsonPropertyName("materialSlot")] string MaterialSlot,
    [property: JsonPropertyName("diffuse")] string? Diffuse,
    [property: JsonPropertyName("normal")] string? Normal,
    [property: JsonPropertyName("orm")] string? Orm,
    [property: JsonPropertyName("mask")] string? Mask);

public sealed record ModKitModDescriptor(
    [property: JsonPropertyName("schemaVersion")] string SchemaVersion,
    [property: JsonPropertyName("modId")] string ModId,
    [property: JsonPropertyName("displayName")] string DisplayName,
    [property: JsonPropertyName("cleanAssetName")] string CleanAssetName,
    [property: JsonPropertyName("assetType")] string AssetType,
    [property: JsonPropertyName("targetSkeleton")] string TargetSkeleton,
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("createdUtc")] string CreatedUtc,
    [property: JsonPropertyName("entryFbx")] string EntryFbx,
    [property: JsonPropertyName("texturesDir")] string TexturesDir,
    [property: JsonPropertyName("qaReportFile")] string QaReportFile,
    [property: JsonPropertyName("coordinateSystem")] ModKitCoordinateDescriptor CoordinateSystem,
    [property: JsonPropertyName("zoiSpec")] ModKitZoiPostureMetrics ZoiSpec,
    [property: JsonPropertyName("materialSlots")] IReadOnlyList<string> MaterialSlots,
    [property: JsonPropertyName("textureMaps")] IReadOnlyList<ModKitTextureMapEntry> TextureMaps,
    [property: JsonPropertyName("ucxCollisionMeshes")] IReadOnlyList<string> UcxCollisionMeshes,
    [property: JsonPropertyName("qaPassed")] bool QaPassed,
    [property: JsonPropertyName("tags")] IReadOnlyList<string> Tags);

public sealed record ModKitUnpackProvenance(
    [property: JsonPropertyName("sourceStation")] string SourceStation,
    [property: JsonPropertyName("targetStation")] string TargetStation,
    [property: JsonPropertyName("normalConvention")] string NormalConvention,
    [property: JsonPropertyName("upAxis")] string UpAxis,
    [property: JsonPropertyName("forwardAxis")] string ForwardAxis,
    [property: JsonPropertyName("unitScaleCm")] double UnitScaleCm,
    [property: JsonPropertyName("inverseScaleToDaz")] double InverseScaleToDaz,
    [property: JsonPropertyName("unpackedAtUtc")] string UnpackedAtUtc);

public sealed record ModKitUnpackResult(
    bool Ok,
    string Summary,
    string Error,
    string SourcePackageDir,
    string SourceFbxPath,
    string WorkingFbxPath,
    string UnpackedTexturesDir,
    string MaterialsSpecPath,
    string? DescriptorPath,
    IReadOnlyList<string> ConvertedTextures,
    ModKitZoiPostureMetrics? ZoiMetrics = null,
    ModKitUnpackProvenance? Provenance = null);

public sealed record ModKitQaChecks(
    [property: JsonPropertyName("skeletonTarget")] string SkeletonTarget,
    [property: JsonPropertyName("hasRootBone")] bool HasRootBone,
    [property: JsonPropertyName("rootAtOrigin")] bool RootAtOrigin,
    [property: JsonPropertyName("maxBoneInfluences")] int MaxBoneInfluences,
    [property: JsonPropertyName("weightsNormalized")] bool WeightsNormalized,
    [property: JsonPropertyName("unmappedBoneCount")] int UnmappedBoneCount,
    [property: JsonPropertyName("hasUv1")] bool HasUv1,
    [property: JsonPropertyName("hasUcxCollision")] bool HasUcxCollision,
    [property: JsonPropertyName("ucxMeshNames")] IReadOnlyList<string> UcxMeshNames,
    [property: JsonPropertyName("hasDiffuseD")] bool HasDiffuseD,
    [property: JsonPropertyName("hasDirectXNormalN")] bool HasDirectXNormalN,
    [property: JsonPropertyName("hasOrm")] bool HasOrm,
    [property: JsonPropertyName("hasMaskM")] bool HasMaskM,
    [property: JsonPropertyName("normalFormat")] string NormalFormat,
    [property: JsonPropertyName("directXNormalsVerified")] bool DirectXNormalsVerified,
    [property: JsonPropertyName("convertedDiffuseCount")] int ConvertedDiffuseCount,
    [property: JsonPropertyName("convertedNormalCount")] int ConvertedNormalCount,
    [property: JsonPropertyName("packedOrmCount")] int PackedOrmCount,
    [property: JsonPropertyName("nonPowerOfTwoTextures")] IReadOnlyList<string> NonPowerOfTwoTextures,
    [property: JsonPropertyName("materialSlotCount")] int MaterialSlotCount,
    [property: JsonPropertyName("invalidMaterialSlots")] IReadOnlyList<string> InvalidMaterialSlots,
    [property: JsonPropertyName("usedBlenderHeadless")] bool UsedBlenderHeadless,
    [property: JsonPropertyName("zoiPosture")] ModKitZoiPostureMetrics? ZoiPosture = null);

public sealed record ModKitQaReport(
    [property: JsonPropertyName("assetName")] string AssetName,
    [property: JsonPropertyName("cleanAssetName")] string CleanAssetName,
    [property: JsonPropertyName("assetType")] string AssetType,
    [property: JsonPropertyName("generatedUtc")] string GeneratedUtc,
    [property: JsonPropertyName("packageDir")] string PackageDir,
    [property: JsonPropertyName("stagedFbxPath")] string StagedFbxPath,
    [property: JsonPropertyName("texturesDir")] string TexturesDir,
    [property: JsonPropertyName("reportPath")] string ReportPath,
    [property: JsonPropertyName("passed")] bool Passed,
    [property: JsonPropertyName("errorCount")] int ErrorCount,
    [property: JsonPropertyName("warningCount")] int WarningCount,
    [property: JsonPropertyName("checks")] ModKitQaChecks Checks,
    [property: JsonPropertyName("copiedTextures")] IReadOnlyList<string> CopiedTextures,
    [property: JsonPropertyName("issues")] IReadOnlyList<ModKitQaIssue> Issues,
    [property: JsonPropertyName("summary")] string Summary,
    [property: JsonPropertyName("modDescriptorPath")] string? ModDescriptorPath = null);

public sealed record ModKitPackageResult(
    bool Ok,
    string Summary,
    string Error,
    string PackageDir,
    string StagedFbxPath,
    string TexturesDir,
    string ReportPath,
    ModKitQaReport? Report,
    string? ReportJson = null,
    string? ModDescriptorPath = null,
    ModKitModDescriptor? Descriptor = null);

public sealed partial class ModKitAdapter : IBidirectionalNode
{
    public const double ZoiHeightMinCm = 165.0;
    public const double ZoiHeightMaxCm = 175.0;
    public const double ZoiRefUpperArmDownDeg = -49.97;
    public const double ZoiRefElbowBendDeg = 35.92;
    public const double ZoiRefThighSplayDeg = 2.50;
    public const double ZoiUpperArmToleranceDeg = 6.0;
    public const double ZoiElbowToleranceDeg = 8.0;
    public const double ZoiThighToleranceDeg = 4.0;
    public const double InverseScaleToDaz = 1.0593;

    private static readonly JsonSerializerOptions ReportJsonOptions = new()
    {
        WriteIndented = true
    };

    private static readonly HashSet<int> AllowedPotSizes = [512, 1024, 2048, 4096];

    public NodeType NodeType => NodeType.ModKit;

    public async Task<NodeExecutionResult> ExportToWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var projectAssetDir = Path.Combine(context.Settings.ModKitProjectsDir, SanitizeName(context.Manifest.AssetName));

        if (mode == StepExecutionMode.Manual)
        {
            Directory.CreateDirectory(projectAssetDir);
            Process.Start(new ProcessStartInfo("explorer.exe", ProcessRunnerService.QuoteArgument(projectAssetDir))
            {
                UseShellExecute = true
            });

            context.Log($"[ModKit/Manual] Открыта папка ModKit ({projectAssetDir}). Поместите FBX в {context.Manifest.FbxFilePath} и нажмите «Продолжить».");
            return new NodeExecutionResult(
                true,
                RequiresManualPause: true,
                Message: "Ожидание экспорта ассета из inZOI ModKit в буфер.");
        }

        var unpackResult = await UnpackModKitAssetAsync(
            context,
            sourcePackageDirOverride: projectAssetDir,
            convertTexturesToOpenGl: true,
            runBlenderHeadlessPass: false,
            liveBridgeService: null,
            ct: ct).ConfigureAwait(false);

        if (!unpackResult.Ok)
        {
            context.ReportCliError(unpackResult.Error);
            return new NodeExecutionResult(false, false, unpackResult.Error, unpackResult.Error);
        }

        context.Log($"[ModKit/Auto] {unpackResult.Summary}");
        return new NodeExecutionResult(true, false, unpackResult.Summary);
    }

    public async Task<NodeExecutionResult> ImportFromWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        var packageResult = await PrepareModKitPackageAsync(
            context,
            new ModKitPrepareOptions(
                ConvertTextures: context.Settings.AutoConvertTexturesToUe5Pbr && context.Manifest.Direction != TransferDirection.ToDaz,
                RunBlenderHeadlessPass: false,
                RequireUcxCollisionForStaticProp: true,
                RequireUv1: true,
                FailOnErrors: false),
            liveBridgeService: null,
            ct: ct).ConfigureAwait(false);

        if (!packageResult.Ok)
        {
            context.ReportCliError(packageResult.Error);
            return new NodeExecutionResult(false, false, packageResult.Error, packageResult.Error);
        }

        if (mode == StepExecutionMode.Manual)
        {
            Process.Start(new ProcessStartInfo("explorer.exe", ProcessRunnerService.QuoteArgument(packageResult.PackageDir))
            {
                UseShellExecute = true
            });

            return new NodeExecutionResult(
                true,
                RequiresManualPause: true,
                Message: $"Файлы размещены в {packageResult.PackageDir}. Импортируйте в inZOI ModKit и нажмите «Продолжить».");
        }

        return new NodeExecutionResult(true, false, $"Успешно подготовлено для inZOI ModKit: {packageResult.StagedFbxPath} (QA: {Path.GetFileName(packageResult.ReportPath)})");
    }

    /// <summary>
    /// Полный конвейер подготовки и QA-аудита пакета под inZOI ModKit (prepare_modkit_package):
    /// проверка/подготовка костей InzoiBase, ограничение весов <= 4 + Normalize All,
    /// проверка root в (0,0,0), роста Zoi (165-175 см), углов A-позы и смещения каблука,
    /// UV1 (Lightmap), UCX_ коллизий для StaticProp, конвертация и аудит PBR-текстур (_D, DirectX _N, _ORM, _M)
    /// и запись modkit_qa_report.json + mod_descriptor.json.
    /// </summary>
    public async Task<ModKitPackageResult> PrepareModKitPackageAsync(
        JobContext context,
        ModKitPrepareOptions? options = null,
        LiveBridgeService? liveBridgeService = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ct.ThrowIfCancellationRequested();
        options ??= new ModKitPrepareOptions();

        var fbxPath = context.Manifest.FbxFilePath;
        if (string.IsNullOrWhiteSpace(fbxPath) || !File.Exists(fbxPath))
        {
            var err = $"Итоговый FBX не найден для подготовки пакета ModKit: {fbxPath}";
            return new ModKitPackageResult(false, string.Empty, err, string.Empty, string.Empty, string.Empty, string.Empty, null);
        }

        var assetFolder = SanitizeName(context.Manifest.AssetName);
        var targetProjectDir = Path.Combine(context.Settings.ModKitProjectsDir, assetFolder);
        var targetTexturesDir = Path.Combine(targetProjectDir, "Textures");
        Directory.CreateDirectory(targetProjectDir);
        Directory.CreateDirectory(targetTexturesDir);

        var destFbx = Path.Combine(targetProjectDir, $"{assetFolder}.fbx");
        var reportPath = Path.Combine(targetProjectDir, "modkit_qa_report.json");
        var descriptorPath = Path.Combine(targetProjectDir, "mod_descriptor.json");

        var issues = new List<ModKitQaIssue>();
        void AddIssue(string code, string severity, string category, string detail)
        {
            issues.Add(new ModKitQaIssue(code, severity, category, detail));
            context.Log($"[ModKit QA/{severity.ToUpperInvariant()}] ({code}) {detail}");
        }

        // 1. Опциональный Blender headless проход: очистка суффиксов костей, <= 4 веса + Normalize All, UV1, экспорт ModKit FBX
        var usedBlenderHeadless = false;
        var weightsNormalized = options.KnownWeightsNormalized ?? true;
        var maxBoneLimit = Math.Clamp(
            options.KnownMaxBoneInfluences ?? context.Settings.MaxBoneInfluencesPerVertex,
            1,
            32);

        if (options.RunBlenderHeadlessPass
            && liveBridgeService is not null
            && LiveBridgeService.IsBlenderHeadlessAvailable(context.Settings))
        {
            var headlessCtx = new BlenderHeadlessContext(SeedFbxPath: fbxPath);

            var cleanSuffixRes = await liveBridgeService.ExecuteBlenderStructuredActionAsync(
                new Dictionary<string, object?> { ["action"] = "cleanup_bone_suffixes" },
                context.Settings,
                ct,
                timeoutMs: 45000,
                headlessContext: headlessCtx).ConfigureAwait(false);
            if (cleanSuffixRes.Ok)
            {
                usedBlenderHeadless = true;
                context.Log($"[ModKit/Blender] {cleanSuffixRes.Output}");
            }

            var targetLimit = Math.Clamp(context.Settings.MaxBoneInfluencesPerVertex, 1, 4);
            var weightRes = await liveBridgeService.ExecuteBlenderStructuredActionAsync(
                new Dictionary<string, object?>
                {
                    ["action"] = "limit_weights_and_normalize",
                    ["limit"] = targetLimit
                },
                context.Settings,
                ct,
                timeoutMs: 60000,
                headlessContext: headlessCtx).ConfigureAwait(false);
            if (weightRes.Ok)
            {
                usedBlenderHeadless = true;
                weightsNormalized = true;
                maxBoneLimit = targetLimit;
                context.Log($"[ModKit/Blender] {weightRes.Output}");
            }
            else
            {
                AddIssue("blender_weight_normalize_failed", "warning", "skinning", weightRes.Error);
            }

            if (options.RequireUv1 || context.Manifest.AssetType == AssetType.StaticProp)
            {
                var uv1Res = await liveBridgeService.ExecuteBlenderStructuredActionAsync(
                    new Dictionary<string, object?> { ["action"] = "ensure_uv1_lightmap" },
                    context.Settings,
                    ct,
                    timeoutMs: 60000,
                    headlessContext: headlessCtx).ConfigureAwait(false);
                if (uv1Res.Ok)
                {
                    usedBlenderHeadless = true;
                    context.Log($"[ModKit/Blender] {uv1Res.Output}");
                }
            }

            var exportRes = await liveBridgeService.ExecuteBlenderStructuredActionAsync(
                new Dictionary<string, object?>
                {
                    ["action"] = "export_modkit_fbx",
                    ["path"] = destFbx,
                    ["bakeAnim"] = context.Manifest.AssetType == AssetType.Animation
                },
                context.Settings,
                ct,
                timeoutMs: 120000,
                headlessContext: headlessCtx).ConfigureAwait(false);
            if (exportRes.Ok && File.Exists(destFbx))
            {
                usedBlenderHeadless = true;
                context.Log($"[ModKit/Blender] Экспортирован чистый ModKit FBX: {destFbx}");
            }
            else
            {
                File.Copy(fbxPath, destFbx, overwrite: true);
            }
        }
        else
        {
            File.Copy(fbxPath, destFbx, overwrite: true);
        }

        // 2. Конвертация и аудит текстур (_D, DirectX _N, _ORM, _M)
        var convertedDiffuseCount = 0;
        var convertedNormalCount = 0;
        var packedOrmCount = 0;

        if (options.ConvertTextures && context.Manifest.Direction != TransferDirection.ToDaz)
        {
            try
            {
                var texturePipeline = new TexturePipelineService();
                var texSummary = texturePipeline.ProcessForModKit(context);
                convertedDiffuseCount = texSummary.ConvertedDiffuseCount;
                convertedNormalCount = texSummary.ConvertedNormalCount;
                packedOrmCount = texSummary.PackedOrmCount;
                context.Log($"[TexturePipeline] Итог: D={texSummary.ConvertedDiffuseCount}, N={texSummary.ConvertedNormalCount}, ORM={texSummary.PackedOrmCount}, M={texSummary.ConvertedMaskCount}.");
            }
            catch (Exception ex)
            {
                AddIssue("texture_pipeline_error", "warning", "textures", $"Ошибка конвертации текстур: {ex.Message}");
            }
        }

        var copiedTextures = new List<string>();
        if (!string.IsNullOrWhiteSpace(context.Manifest.TexturesDir) && Directory.Exists(context.Manifest.TexturesDir))
        {
            foreach (var texFile in Directory.GetFiles(context.Manifest.TexturesDir, "*.*", SearchOption.TopDirectoryOnly))
            {
                var ext = Path.GetExtension(texFile).ToLowerInvariant();
                if (ext is not (".png" or ".tga")) continue;
                var fileName = Path.GetFileName(texFile);
                var destTex = Path.Combine(targetTexturesDir, fileName);
                File.Copy(texFile, destTex, overwrite: true);
                copiedTextures.Add(fileName);
            }
        }

        var stagedTexturePaths = Directory.GetFiles(targetTexturesDir, "*.*", SearchOption.TopDirectoryOnly)
            .Where(f => Path.GetExtension(f).Equals(".png", StringComparison.OrdinalIgnoreCase)
                || Path.GetExtension(f).Equals(".tga", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var hasDiffuseD = stagedTexturePaths.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_D", StringComparison.OrdinalIgnoreCase));
        var hasNormalN = stagedTexturePaths.Any(t =>
        {
            var stem = Path.GetFileNameWithoutExtension(t);
            return stem.EndsWith("_N", StringComparison.OrdinalIgnoreCase)
                || stem.EndsWith("_N_DX", StringComparison.OrdinalIgnoreCase);
        });
        var hasOrm = stagedTexturePaths.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_ORM", StringComparison.OrdinalIgnoreCase));
        var hasMaskM = stagedTexturePaths.Any(t =>
        {
            var stem = Path.GetFileNameWithoutExtension(t);
            return stem.EndsWith("_M", StringComparison.OrdinalIgnoreCase)
                || stem.EndsWith("_O", StringComparison.OrdinalIgnoreCase);
        });

        var hasUnconvertedOpenGlNormal = stagedTexturePaths.Any(t =>
        {
            var stem = Path.GetFileNameWithoutExtension(t).ToLowerInvariant();
            var looksLikeNormal = stem.Contains("normal") || stem.EndsWith("_nrm") || stem.EndsWith("_norm");
            var alreadyDirectX = stem.EndsWith("_n") || stem.Contains("directx") || stem.EndsWith("_dx") || stem.Contains("_n_dx");
            return looksLikeNormal && !alreadyDirectX;
        });

        var directXNormalsVerified = hasNormalN && (convertedNormalCount > 0 || !hasUnconvertedOpenGlNormal);
        var normalFormat = directXNormalsVerified ? "DirectX" : (hasUnconvertedOpenGlNormal ? "OpenGL (не инвертирован Y)" : "Missing");

        var nonPotTextures = new List<string>();
        foreach (var texPath in stagedTexturePaths)
        {
            if (TryReadTextureDimensions(texPath, out var w, out var h))
            {
                if (!AllowedPotSizes.Contains(w) || !AllowedPotSizes.Contains(h))
                {
                    nonPotTextures.Add($"{Path.GetFileName(texPath)}({w}x{h})");
                }
            }
        }

        if (stagedTexturePaths.Count == 0)
        {
            AddIssue("missing_textures", "warning", "textures", "Папка текстур пуста или не содержит .png/.tga файлов.");
        }
        else
        {
            if (!hasDiffuseD)
                AddIssue("missing_diffuse_d", "warning", "textures", "Отсутствует BaseColor карта с суффиксом _D.");
            if (!hasNormalN)
                AddIssue(
                    hasUnconvertedOpenGlNormal ? "normal_not_directx" : "missing_directx_normal_n",
                    hasUnconvertedOpenGlNormal ? "error" : "warning",
                    "textures",
                    hasUnconvertedOpenGlNormal
                        ? "Обнаружена карта нормалей без конвертации в DirectX _N (требуется Y-invert зелёного канала)."
                        : "Отсутствует DirectX Normal Map с суффиксом _N.");
            if (!hasOrm)
                AddIssue("missing_orm", "warning", "textures", "Отсутствует упакованная карта _ORM (R=AO, G=Roughness, B=Metallic).");
            if (nonPotTextures.Count > 0)
                AddIssue("non_pot_textures", "warning", "textures", $"Текстуры не соответствуют степени двойки 512..4096: {string.Join(", ", nonPotTextures)}");
        }

        // 3. Проверка скелета InzoiBase, root в (0,0,0), <=4 веса, UV1 и коллизий UCX_
        var fbxInspection = InspectFbxContent(destFbx);
        var sceneObjects = new HashSet<string>(fbxInspection.ObjectAndBoneTokens, StringComparer.OrdinalIgnoreCase);
        if (options.KnownSceneObjects is not null)
        {
            foreach (var obj in options.KnownSceneObjects.Where(s => !string.IsNullOrWhiteSpace(s)))
            {
                sceneObjects.Add(obj.Trim());
            }
        }

        var isSkeletal = context.Manifest.AssetType is AssetType.Character or AssetType.Clothing or AssetType.Hair or AssetType.Animation;
        if (isSkeletal && context.Manifest.TargetSkeleton != SkeletonType.InzoiBase)
        {
            AddIssue("invalid_target_skeleton", "warning", "skeleton", $"Для inZOI ModKit ожидается TargetSkeleton=InzoiBase (текущее значение: {context.Manifest.TargetSkeleton}).");
        }

        if (maxBoneLimit > 4)
        {
            AddIssue("bone_influences_exceed_4", "error", "skinning", $"Превышен лимит весов вершин UE5/ModKit: {maxBoneLimit} > 4 (необходимо <= 4 + Normalize All).");
        }
        if (!weightsNormalized)
        {
            AddIssue("weights_not_normalized", "warning", "skinning", "Веса вершин не подтверждены как нормализованные (Normalize All).");
        }

        if (context.Manifest.UnmappedBones.Count > 0)
        {
            AddIssue("unmapped_bones", "error", "skeleton", $"Немаппированные кости ({context.Manifest.UnmappedBones.Count}): {string.Join(", ", context.Manifest.UnmappedBones.Take(15))}");
        }

        var hasRootBone = fbxInspection.HasRootBone || sceneObjects.Contains("root");
        if (isSkeletal && !hasRootBone && fbxInspection.LooksInspectable)
        {
            AddIssue("missing_root_bone", "error", "skeleton", "В скелете FBX не найдена корневая кость 'root' для InzoiBase.");
        }

        if (fbxInspection.HasArmatureWrapper)
        {
            AddIssue("armature_wrapper_detected", "warning", "skeleton", "Обнаружен узел 'Armature' — при экспорте из Blender должен использоваться armature_nodetype='NULL'.");
        }

        var rootAtOrigin = EvaluateRootAtOrigin(options.KnownRootPosition, fbxInspection.RootTranslation);
        if (!rootAtOrigin)
        {
            AddIssue("root_not_at_origin", "error", "skeleton", "Корневая кость/объект 'root' не находится в координатах (0, 0, 0).");
        }

        var hasUv1 = options.KnownHasUv1 ?? (fbxInspection.HasUv1 || usedBlenderHeadless);
        if (options.RequireUv1 && context.Manifest.AssetType == AssetType.StaticProp && !hasUv1)
        {
            AddIssue("missing_uv1_lightmap", "error", "geometry", "Для StaticProp в inZOI ModKit/UE5 обязателен канал UV1 (Lightmap UV).");
        }

        var ucxMeshes = sceneObjects
            .Where(name => name.StartsWith("UCX_", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToList();
        var hasUcxCollision = ucxMeshes.Count > 0;
        if (options.RequireUcxCollisionForStaticProp
            && context.Manifest.AssetType == AssetType.StaticProp
            && !hasUcxCollision)
        {
            AddIssue("missing_ucx_collision", "error", "collision", "Для StaticProp отсутствует меш коллизии с префиксом UCX_<MeshName>.");
        }
        foreach (var ucx in ucxMeshes)
        {
            if (!ValidUcxRegex().IsMatch(ucx))
            {
                AddIssue("invalid_ucx_name", "warning", "collision", $"Некорректное имя меша коллизии '{ucx}' (ожидается латиница/цифры/_ в формате UCX_<MeshName>).");
            }
        }

        // 3b. Сверка роста Zoi (165-175 см), углов A-позы и смещения каблука (heelOffsetCm)
        var workerMetrics = TryLoadZoiPostureMetrics(context.JobDirectory, Path.GetDirectoryName(fbxPath), targetProjectDir);
        var zoiPosture = EvaluateZoiPostureAndHeel(context.Manifest.AssetType, options, workerMetrics, AddIssue);

        // 4. Слоты материалов
        var materialSlots = context.Manifest.MaterialSlots ?? [];
        var invalidSlots = materialSlots.Where(s => !ValidMaterialSlotRegex().IsMatch(s)).ToList();
        if (invalidSlots.Count > 0)
        {
            AddIssue("invalid_material_slots", "error", "materials", $"Некорректные слоты материалов (пробелы/не-латиница): {string.Join(", ", invalidSlots)}");
        }
        if (materialSlots.Count > 5)
        {
            AddIssue("too_many_material_slots", "warning", "materials", $"Рекомендуется не более 5 слотов материалов на ассет (сейчас {materialSlots.Count}).");
        }

        var errorCount = issues.Count(i => i.Severity.Equals("error", StringComparison.OrdinalIgnoreCase));
        var warningCount = issues.Count(i => i.Severity.Equals("warning", StringComparison.OrdinalIgnoreCase));
        var passed = errorCount == 0;

        var checks = new ModKitQaChecks(
            SkeletonTarget: context.Manifest.TargetSkeleton.ToString(),
            HasRootBone: hasRootBone,
            RootAtOrigin: rootAtOrigin,
            MaxBoneInfluences: maxBoneLimit,
            WeightsNormalized: weightsNormalized,
            UnmappedBoneCount: context.Manifest.UnmappedBones.Count,
            HasUv1: hasUv1,
            HasUcxCollision: hasUcxCollision,
            UcxMeshNames: ucxMeshes,
            HasDiffuseD: hasDiffuseD,
            HasDirectXNormalN: hasNormalN,
            HasOrm: hasOrm,
            HasMaskM: hasMaskM,
            NormalFormat: normalFormat,
            DirectXNormalsVerified: directXNormalsVerified,
            ConvertedDiffuseCount: convertedDiffuseCount,
            ConvertedNormalCount: convertedNormalCount,
            PackedOrmCount: packedOrmCount,
            NonPowerOfTwoTextures: nonPotTextures,
            MaterialSlotCount: materialSlots.Count,
            InvalidMaterialSlots: invalidSlots,
            UsedBlenderHeadless: usedBlenderHeadless,
            ZoiPosture: zoiPosture);

        var summary = passed
            ? $"inZOI ModKit пакет готов [{assetFolder}]: FBX={Path.GetFileName(destFbx)}, DirectX _N={hasNormalN}, _ORM={hasOrm}, UCX={ucxMeshes.Count}, ошибок=0 (предупреждений={warningCount})."
            : $"inZOI ModKit QA [{assetFolder}]: найдено ошибок={errorCount}, предупреждений={warningCount}.";

        ModKitModDescriptor? descriptor = null;
        string? writtenDescriptorPath = null;
        if (options.GenerateModDescriptor)
        {
            descriptor = BuildModDescriptor(
                context,
                assetFolder,
                destFbx,
                stagedTexturePaths,
                materialSlots,
                ucxMeshes,
                zoiPosture,
                passed,
                options.ModVersion);
            var descriptorJson = JsonSerializer.Serialize(descriptor, ReportJsonOptions);
            await File.WriteAllTextAsync(descriptorPath, descriptorJson, Encoding.UTF8, ct).ConfigureAwait(false);
            writtenDescriptorPath = descriptorPath;
            context.Log($"[ModKit] Дескриптор мода сохранён: {descriptorPath}");
        }

        var report = new ModKitQaReport(
            AssetName: context.Manifest.AssetName,
            CleanAssetName: assetFolder,
            AssetType: context.Manifest.AssetType.ToString(),
            GeneratedUtc: DateTime.UtcNow.ToString("O"),
            PackageDir: targetProjectDir,
            StagedFbxPath: destFbx,
            TexturesDir: targetTexturesDir,
            ReportPath: reportPath,
            Passed: passed,
            ErrorCount: errorCount,
            WarningCount: warningCount,
            Checks: checks,
            CopiedTextures: copiedTextures,
            Issues: issues,
            Summary: summary,
            ModDescriptorPath: writtenDescriptorPath);

        var reportJson = JsonSerializer.Serialize(report, ReportJsonOptions);
        await File.WriteAllTextAsync(reportPath, reportJson, Encoding.UTF8, ct).ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(context.Manifest.JobId))
        {
            var outboxDir = Path.Combine(context.Settings.OutboxDir, $"Job_{context.Manifest.JobId}");
            Directory.CreateDirectory(outboxDir);
            File.Copy(destFbx, Path.Combine(outboxDir, $"{assetFolder}.fbx"), overwrite: true);
            await File.WriteAllTextAsync(Path.Combine(outboxDir, "modkit_qa_report.json"), reportJson, Encoding.UTF8, ct).ConfigureAwait(false);
            if (writtenDescriptorPath is not null && File.Exists(writtenDescriptorPath))
            {
                File.Copy(writtenDescriptorPath, Path.Combine(outboxDir, "mod_descriptor.json"), overwrite: true);
            }
        }

        context.Log($"[ModKit] Пакет подготовлен в {targetProjectDir} | QA-отчёт сохранён: {reportPath}");

        var ok = !options.FailOnErrors || passed;
        var errorMsg = ok ? string.Empty : summary;
        return new ModKitPackageResult(
            ok,
            summary,
            errorMsg,
            targetProjectDir,
            destFbx,
            targetTexturesDir,
            reportPath,
            report,
            reportJson,
            writtenDescriptorPath,
            descriptor);
    }

    /// <summary>
    /// Обратный разбор (unpack) пакета inZOI ModKit (.fbx + mod_descriptor.json + Textures _D/_N/_ORM/_M)
    /// обратно в формат Blender/DAZ: копирует FBX, инвертирует DirectX _N -> OpenGL Normal (Y-flip),
    /// распаковывает _ORM в отдельные карты _AO / _Roughness / _Metallic, сохраняет materials_spec.json (OpenGL)
    /// и при наличии Blender headless прогоняет очистку UCX_ / ре-таргетинг InzoiBase -> DAZ.
    /// </summary>
    public async Task<ModKitUnpackResult> UnpackModKitAssetAsync(
        JobContext context,
        string? sourcePackageDirOverride = null,
        bool convertTexturesToOpenGl = true,
        bool runBlenderHeadlessPass = false,
        LiveBridgeService? liveBridgeService = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ct.ThrowIfCancellationRequested();

        var packageDir = !string.IsNullOrWhiteSpace(sourcePackageDirOverride)
            ? sourcePackageDirOverride
            : Path.Combine(context.Settings.ModKitProjectsDir, SanitizeName(context.Manifest.AssetName));

        if (!Directory.Exists(packageDir))
        {
            var err = $"Папка проекта inZOI ModKit не найдена: {packageDir}";
            return new ModKitUnpackResult(false, string.Empty, err, packageDir, string.Empty, string.Empty, string.Empty, string.Empty, null, []);
        }

        var fbxCandidate = Directory.GetFiles(packageDir, "*.fbx", SearchOption.AllDirectories)
            .OrderBy(p => p.Length)
            .FirstOrDefault();
        if (fbxCandidate is null)
        {
            var err = $"В папке ModKit не найден исходный FBX для обратного переноса: {packageDir}";
            return new ModKitUnpackResult(false, string.Empty, err, packageDir, string.Empty, string.Empty, string.Empty, string.Empty, null, []);
        }

        var workingFbx = string.IsNullOrWhiteSpace(context.Manifest.FbxFilePath)
            ? Path.Combine(context.JobDirectory, $"{SanitizeName(context.Manifest.AssetName)}_unpacked.fbx")
            : context.Manifest.FbxFilePath;

        var fbxTargetDir = Path.GetDirectoryName(workingFbx);
        if (!string.IsNullOrWhiteSpace(fbxTargetDir))
        {
            Directory.CreateDirectory(fbxTargetDir);
        }

        File.Copy(fbxCandidate, workingFbx, overwrite: true);
        context.Manifest.FbxFilePath = workingFbx;

        // Читаем mod_descriptor.json при наличии
        string? descriptorPath = Path.Combine(packageDir, "mod_descriptor.json");
        ModKitModDescriptor? loadedDescriptor = null;
        if (File.Exists(descriptorPath))
        {
            try
            {
                var descJson = await File.ReadAllTextAsync(descriptorPath, ct).ConfigureAwait(false);
                loadedDescriptor = JsonSerializer.Deserialize<ModKitModDescriptor>(descJson, ReportJsonOptions);
                if (loadedDescriptor is not null)
                {
                    if (loadedDescriptor.MaterialSlots.Count > 0 && context.Manifest.MaterialSlots.Count == 0)
                    {
                        context.Manifest.MaterialSlots = [.. loadedDescriptor.MaterialSlots];
                    }
                    if (Enum.TryParse<AssetType>(loadedDescriptor.AssetType, ignoreCase: true, out var parsedType))
                    {
                        context.Manifest.AssetType = parsedType;
                    }
                }
            }
            catch (Exception ex)
            {
                context.Log($"[ModKit/Unpack] Предупреждение чтения mod_descriptor.json: {ex.Message}");
            }
        }
        else
        {
            descriptorPath = null;
        }

        // Опциональный обратный проход в Blender headless (удаление UCX_, InzoiBase -> DAZ/Blender)
        if (runBlenderHeadlessPass
            && liveBridgeService is not null
            && LiveBridgeService.IsBlenderHeadlessAvailable(context.Settings))
        {
            var headlessCtx = new BlenderHeadlessContext(SeedFbxPath: workingFbx);
            var targetProfile = context.Manifest.Direction == TransferDirection.ToDaz
                ? context.Manifest.TargetSkeleton.ToString()
                : "Blender";
            var unpackBridgeRes = await liveBridgeService.ExecuteBlenderStructuredActionAsync(
                new Dictionary<string, object?>
                {
                    ["action"] = "unpack_modkit",
                    ["targetSkeleton"] = targetProfile
                },
                context.Settings,
                ct,
                timeoutMs: 120000,
                headlessContext: headlessCtx).ConfigureAwait(false);
            if (!unpackBridgeRes.Ok)
            {
                context.Log($"[ModKit/Unpack] Blender headless предупреждение: {unpackBridgeRes.Error}");
            }
        }

        // Сбор и обратная распаковка PBR-текстур: _D -> Diffuse, DirectX _N -> OpenGL Normal (Y-invert), _ORM -> AO/Roughness/Metallic, _M -> Opacity
        var unpackedTexDir = !string.IsNullOrWhiteSpace(context.Manifest.TexturesDir)
            ? context.Manifest.TexturesDir
            : Path.Combine(context.JobDirectory, "UnpackedTextures");
        Directory.CreateDirectory(unpackedTexDir);
        context.Manifest.TexturesDir = unpackedTexDir;

        var sourceTexDirs = new List<string>();
        var pkgTex = Path.Combine(packageDir, "Textures");
        if (Directory.Exists(pkgTex)) sourceTexDirs.Add(pkgTex);
        var fbxStem = Path.GetFileNameWithoutExtension(fbxCandidate);
        var fbxDir = Path.GetDirectoryName(fbxCandidate);
        if (!string.IsNullOrWhiteSpace(fbxDir))
        {
            var fbmDir = Path.Combine(fbxDir, $"{fbxStem}.fbm");
            if (Directory.Exists(fbmDir)) sourceTexDirs.Add(fbmDir);
        }
        if (sourceTexDirs.Count == 0) sourceTexDirs.Add(packageDir);

        var sourceTextures = sourceTexDirs
            .SelectMany(d => Directory.GetFiles(d, "*.*", SearchOption.TopDirectoryOnly))
            .Where(f =>
            {
                var ext = Path.GetExtension(f).ToLowerInvariant();
                return ext is ".png" or ".tga" or ".jpg" or ".jpeg";
            })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var convertedTextures = new List<string>();
        var specMaterials = new List<Dictionary<string, object?>>();
        var groupedByTag = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var srcTex in sourceTextures)
        {
            ct.ThrowIfCancellationRequested();
            var stem = Path.GetFileNameWithoutExtension(srcTex);
            var ext = Path.GetExtension(srcTex);
            var (baseKey, role) = ClassifyModKitPackedTexture(stem);

            if (!groupedByTag.TryGetValue(baseKey, out var slotMap))
            {
                slotMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                groupedByTag[baseKey] = slotMap;
            }

            if (!convertTexturesToOpenGl || ext.Equals(".tga", StringComparison.OrdinalIgnoreCase))
            {
                var dstRaw = Path.Combine(unpackedTexDir, Path.GetFileName(srcTex));
                File.Copy(srcTex, dstRaw, overwrite: true);
                convertedTextures.Add(dstRaw);
                slotMap[role] = dstRaw;
                continue;
            }

            switch (role)
            {
                case "diffuse":
                {
                    var dst = Path.Combine(unpackedTexDir, $"{baseKey}_Diffuse.png");
                    File.Copy(srcTex, dst, overwrite: true);
                    convertedTextures.Add(dst);
                    slotMap["baseColor"] = dst;
                    break;
                }
                case "normal_dx":
                {
                    var dst = Path.Combine(unpackedTexDir, $"{baseKey}_Normal_OpenGL.png");
                    ConvertDirectXNormalToOpenGlPng(srcTex, dst);
                    convertedTextures.Add(dst);
                    slotMap["normal"] = dst;
                    break;
                }
                case "orm":
                {
                    var aoPath = Path.Combine(unpackedTexDir, $"{baseKey}_AO.png");
                    var roughPath = Path.Combine(unpackedTexDir, $"{baseKey}_Roughness.png");
                    var metalPath = Path.Combine(unpackedTexDir, $"{baseKey}_Metallic.png");
                    UnpackOrmChannelsToPng(srcTex, aoPath, roughPath, metalPath);
                    convertedTextures.Add(aoPath);
                    convertedTextures.Add(roughPath);
                    convertedTextures.Add(metalPath);
                    slotMap["ao"] = aoPath;
                    slotMap["roughness"] = roughPath;
                    slotMap["metallic"] = metalPath;
                    break;
                }
                case "mask":
                {
                    var dst = Path.Combine(unpackedTexDir, $"{baseKey}_Opacity.png");
                    File.Copy(srcTex, dst, overwrite: true);
                    convertedTextures.Add(dst);
                    slotMap["opacity"] = dst;
                    break;
                }
                default:
                {
                    var dst = Path.Combine(unpackedTexDir, Path.GetFileName(srcTex));
                    File.Copy(srcTex, dst, overwrite: true);
                    convertedTextures.Add(dst);
                    slotMap["extra"] = dst;
                    break;
                }
            }
        }

        // Формируем OpenGL materials_spec.json для автоматического импорта в Blender/DAZ
        var slotNames = context.Manifest.MaterialSlots.Count > 0
            ? context.Manifest.MaterialSlots
            : groupedByTag.Keys.ToList();
        if (slotNames.Count == 0 && groupedByTag.Count > 0)
        {
            slotNames = [.. groupedByTag.Keys];
        }

        var tagEntries = groupedByTag.Values.ToList();
        for (var i = 0; i < slotNames.Count; i++)
        {
            var slotName = slotNames[i];
            var maps = i < tagEntries.Count
                ? tagEntries[i]
                : (tagEntries.Count > 0 ? tagEntries[0] : new Dictionary<string, string>());

            specMaterials.Add(new Dictionary<string, object?>
            {
                ["name"] = slotName,
                ["normalFormat"] = "OpenGL",
                ["workflow"] = "MetalRough",
                ["baseColorTexture"] = maps.GetValueOrDefault("baseColor"),
                ["normalTexture"] = maps.GetValueOrDefault("normal"),
                ["roughnessTexture"] = maps.GetValueOrDefault("roughness"),
                ["metallicTexture"] = maps.GetValueOrDefault("metallic"),
                ["aoTexture"] = maps.GetValueOrDefault("ao"),
                ["opacityTexture"] = maps.GetValueOrDefault("opacity"),
                ["alphaMode"] = maps.ContainsKey("opacity") ? "MASK" : "OPAQUE"
            });
        }

        var targetStationLabel = context.Manifest.Direction == TransferDirection.ToDaz ? "DAZ" : "Blender";
        var specPath = Path.Combine(context.JobDirectory, "materials_spec.json");
        var specPayload = new Dictionary<string, object?>
        {
            ["schemaVersion"] = "1.0",
            ["sourceStation"] = "ModKit",
            ["targetStation"] = targetStationLabel,
            ["normalFormat"] = "OpenGL",
            ["workflow"] = "MetalRough",
            ["materials"] = specMaterials
        };
        await File.WriteAllTextAsync(specPath, JsonSerializer.Serialize(specPayload, ReportJsonOptions), Encoding.UTF8, ct).ConfigureAwait(false);
        context.Manifest.MaterialSpecsPath = specPath;

        var zoiMetrics = loadedDescriptor?.ZoiSpec;
        if (zoiMetrics is null)
        {
            var localMetrics = TryLoadZoiPostureMetrics(context.JobDirectory, packageDir, Path.GetDirectoryName(workingFbx));
            if (localMetrics is not null)
            {
                zoiMetrics = EvaluateZoiPostureAndHeel(context.Manifest.AssetType, new ModKitPrepareOptions(), localMetrics, null);
            }
        }

        var provenance = new ModKitUnpackProvenance(
            SourceStation: "ModKit",
            TargetStation: targetStationLabel,
            NormalConvention: "OpenGL",
            UpAxis: context.Manifest.Direction == TransferDirection.ToDaz ? "+Y" : "+Z",
            ForwardAxis: context.Manifest.Direction == TransferDirection.ToDaz ? "+Z" : "-Y",
            UnitScaleCm: 1.0,
            InverseScaleToDaz: context.Manifest.Direction == TransferDirection.ToDaz ? InverseScaleToDaz : 1.0,
            UnpackedAtUtc: DateTime.UtcNow.ToString("O"));

        var provPath = Path.Combine(context.JobDirectory, "modkit_unpack_provenance.json");
        await File.WriteAllTextAsync(provPath, JsonSerializer.Serialize(provenance, ReportJsonOptions), Encoding.UTF8, ct).ConfigureAwait(false);

        context.Manifest.CreativeContext?.StationWorkLog.Add(
            $"[ModKit Unpack -> {targetStationLabel}] FBX={Path.GetFileName(workingFbx)}, текстур={convertedTextures.Count}, materials_spec=OpenGL");

        var summary = $"Обратный разбор ModKit -> {targetStationLabel}: FBX={Path.GetFileName(workingFbx)}, сконвертировано текстур={convertedTextures.Count}, materials_spec={Path.GetFileName(specPath)}.";
        return new ModKitUnpackResult(
            Ok: true,
            Summary: summary,
            Error: string.Empty,
            SourcePackageDir: packageDir,
            SourceFbxPath: fbxCandidate,
            WorkingFbxPath: workingFbx,
            UnpackedTexturesDir: unpackedTexDir,
            MaterialsSpecPath: specPath,
            DescriptorPath: descriptorPath,
            ConvertedTextures: convertedTextures,
            ZoiMetrics: zoiMetrics,
            Provenance: provenance);
    }

    private static ModKitZoiPostureMetrics EvaluateZoiPostureAndHeel(
        AssetType assetType,
        ModKitPrepareOptions options,
        ZoiWorkerPostureMetrics? workerMetrics,
        Action<string, string, string, string>? addIssue)
    {
        var heightCm = options.KnownHeightCm ?? workerMetrics?.TotalHeightCm;
        var upperArmDeg = options.KnownUpperArmDownDeg ?? workerMetrics?.UpperArmDownDeg;
        var elbowDeg = options.KnownElbowForwardBendDeg ?? workerMetrics?.ElbowForwardBendDeg;
        var thighDeg = options.KnownThighOutwardSplayDeg ?? workerMetrics?.ThighOutwardSplayDeg;
        var heelOffsetCm = options.KnownHeelOffsetCm ?? workerMetrics?.HeelOffsetCm ?? 0.0;
        var minZCm = options.KnownMinZCm ?? workerMetrics?.MinZCm;

        bool? heightWithinRange = heightCm.HasValue
            ? heightCm.Value >= ZoiHeightMinCm && heightCm.Value <= ZoiHeightMaxCm
            : null;

        var isHumanSkeletal = assetType is AssetType.Character or AssetType.Clothing or AssetType.Hair;
        if (heightCm.HasValue && isHumanSkeletal)
        {
            if (heightCm.Value is > 0.05 and < 5.0)
            {
                addIssue?.Invoke(
                    "zoi_meter_scale_detected",
                    "error",
                    "scale",
                    $"Обнаружен метровый масштаб ({heightCm.Value:F2} ед.) вместо сантиметров inZOI ModKit (ожидается 165-175 см).");
            }
            else if (heightWithinRange == false)
            {
                var sev = options.RequireZoiHeightAndPoseCheck && assetType == AssetType.Character ? "error" : "warning";
                addIssue?.Invoke(
                    "zoi_height_out_of_range",
                    sev,
                    "proportion",
                    $"Рост модели {heightCm.Value:F1} см выходит за референсный коридор inZOI Zoi ({ZoiHeightMinCm:F0}-{ZoiHeightMaxCm:F0} см).");
            }
        }

        var deviations = new Dictionary<string, double>(StringComparer.Ordinal);
        bool? aPoseOk = null;
        if (upperArmDeg.HasValue || elbowDeg.HasValue || thighDeg.HasValue)
        {
            var within = true;
            if (upperArmDeg.HasValue)
            {
                var devArm = Math.Round(upperArmDeg.Value - ZoiRefUpperArmDownDeg, 2);
                deviations["upperArmDownDeg"] = devArm;
                if (Math.Abs(devArm) > ZoiUpperArmToleranceDeg) within = false;
            }
            if (elbowDeg.HasValue)
            {
                var devElbow = Math.Round(elbowDeg.Value - ZoiRefElbowBendDeg, 2);
                deviations["elbowForwardBendDeg"] = devElbow;
                if (Math.Abs(devElbow) > ZoiElbowToleranceDeg) within = false;
            }
            if (thighDeg.HasValue)
            {
                var devThigh = Math.Round(thighDeg.Value - ZoiRefThighSplayDeg, 2);
                deviations["thighOutwardSplayDeg"] = devThigh;
                if (Math.Abs(devThigh) > ZoiThighToleranceDeg) within = false;
            }
            aPoseOk = within;

            if (!within && isHumanSkeletal)
            {
                var sev = options.RequireZoiHeightAndPoseCheck ? "error" : "warning";
                var devParts = deviations.Select(kv => $"{kv.Key}={kv.Value:+0.00;-0.00;0.00}°");
                addIssue?.Invoke(
                    "zoi_apose_mismatch",
                    sev,
                    "pose",
                    $"Углы A-позы отклоняются от эталона InzoiBase (плечо {ZoiRefUpperArmDownDeg:F2}°, локоть +{ZoiRefElbowBendDeg:F2}°, бедро +{ZoiRefThighSplayDeg:F2}°): {string.Join(", ", devParts)}.");
            }
        }

        if (heelOffsetCm < 0 || heelOffsetCm > 25.0)
        {
            addIssue?.Invoke(
                "invalid_heel_offset",
                "warning",
                "rigging",
                $"Подозрительное смещение каблука heelOffsetCm={heelOffsetCm:F2} см (ожидается диапазон 0..25 см).");
        }

        bool? groundedAtZero = minZCm.HasValue
            ? (Math.Abs(minZCm.Value - heelOffsetCm) <= 1.0 || Math.Abs(minZCm.Value) <= 1.0)
            : null;
        if (groundedAtZero == false)
        {
            addIssue?.Invoke(
                "ungrounded_floor_or_heel",
                "warning",
                "rigging",
                $"Нижняя точка меша MinZ={minZCm!.Value:F2} см не согласована с полом/каблуком (heelOffsetCm={heelOffsetCm:F2} см).");
        }

        var postureVerified = (heightWithinRange ?? true) && (aPoseOk ?? true) && (groundedAtZero ?? true);
        return new ModKitZoiPostureMetrics(
            HeightCm: heightCm.HasValue ? Math.Round(heightCm.Value, 2) : null,
            ExpectedMinHeightCm: ZoiHeightMinCm,
            ExpectedMaxHeightCm: ZoiHeightMaxCm,
            HeightWithinRange: heightWithinRange,
            UpperArmDownDeg: upperArmDeg.HasValue ? Math.Round(upperArmDeg.Value, 2) : null,
            ElbowForwardBendDeg: elbowDeg.HasValue ? Math.Round(elbowDeg.Value, 2) : null,
            ThighOutwardSplayDeg: thighDeg.HasValue ? Math.Round(thighDeg.Value, 2) : null,
            APoseWithinTolerance: aPoseOk,
            APoseDeviations: deviations,
            HeelOffsetCm: Math.Round(heelOffsetCm, 2),
            MinZCm: minZCm.HasValue ? Math.Round(minZCm.Value, 2) : null,
            GroundedAtZero: groundedAtZero,
            PostureVerified: postureVerified);
    }

    private static ModKitModDescriptor BuildModDescriptor(
        JobContext context,
        string assetFolder,
        string destFbx,
        List<string> stagedTexturePaths,
        IReadOnlyList<string> materialSlots,
        IReadOnlyList<string> ucxMeshes,
        ModKitZoiPostureMetrics zoiPosture,
        bool passed,
        string modVersion)
    {
        var texGroups = new Dictionary<string, (string? D, string? N, string? Orm, string? M)>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in stagedTexturePaths)
        {
            var stem = Path.GetFileNameWithoutExtension(path);
            var fileName = Path.GetFileName(path);
            var (baseKey, role) = ClassifyModKitPackedTexture(stem);
            texGroups.TryGetValue(baseKey, out var cur);
            cur = role switch
            {
                "diffuse" => (fileName, cur.N, cur.Orm, cur.M),
                "normal_dx" => (cur.D, fileName, cur.Orm, cur.M),
                "orm" => (cur.D, cur.N, fileName, cur.M),
                "mask" => (cur.D, cur.N, cur.Orm, fileName),
                _ => cur
            };
            texGroups[baseKey] = cur;
        }

        var mapEntries = new List<ModKitTextureMapEntry>();
        var texList = texGroups.ToList();
        if (materialSlots.Count > 0)
        {
            for (var i = 0; i < materialSlots.Count; i++)
            {
                var entry = i < texList.Count ? texList[i].Value : (texList.Count > 0 ? texList[0].Value : default);
                mapEntries.Add(new ModKitTextureMapEntry(materialSlots[i], entry.D, entry.N, entry.Orm, entry.M));
            }
        }
        else
        {
            foreach (var kv in texList)
            {
                mapEntries.Add(new ModKitTextureMapEntry(kv.Key, kv.Value.D, kv.Value.N, kv.Value.Orm, kv.Value.M));
            }
        }

        var tags = new List<string>
        {
            context.Manifest.AssetType.ToString(),
            context.Manifest.TargetSkeleton.ToString(),
            "UE5",
            "inZOI"
        };
        if (zoiPosture.HeelOffsetCm > 0.1)
        {
            tags.Add("HeelOffset");
        }

        return new ModKitModDescriptor(
            SchemaVersion: "1.0",
            ModId: $"hub_{assetFolder.ToLowerInvariant()}",
            DisplayName: context.Manifest.AssetName,
            CleanAssetName: assetFolder,
            AssetType: context.Manifest.AssetType.ToString(),
            TargetSkeleton: context.Manifest.TargetSkeleton.ToString(),
            Version: string.IsNullOrWhiteSpace(modVersion) ? "1.0.0" : modVersion,
            CreatedUtc: DateTime.UtcNow.ToString("O"),
            EntryFbx: Path.GetFileName(destFbx),
            TexturesDir: "Textures",
            QaReportFile: "modkit_qa_report.json",
            CoordinateSystem: new ModKitCoordinateDescriptor("+Z", "+X", 1.0, "DirectX"),
            ZoiSpec: zoiPosture,
            MaterialSlots: materialSlots,
            TextureMaps: mapEntries,
            UcxCollisionMeshes: ucxMeshes,
            QaPassed: passed,
            Tags: tags);
    }

    private sealed class ZoiWorkerPostureMetrics
    {
        [JsonPropertyName("totalHeightCm")]
        public double? TotalHeightCm { get; set; }

        [JsonPropertyName("upperArmDownDeg")]
        public double? UpperArmDownDeg { get; set; }

        [JsonPropertyName("elbowForwardBendDeg")]
        public double? ElbowForwardBendDeg { get; set; }

        [JsonPropertyName("thighOutwardSplayDeg")]
        public double? ThighOutwardSplayDeg { get; set; }

        [JsonPropertyName("minZCm")]
        public double? MinZCm { get; set; }

        [JsonPropertyName("heelOffsetCm")]
        public double? HeelOffsetCm { get; set; }
    }

    private static ZoiWorkerPostureMetrics? TryLoadZoiPostureMetrics(params string?[] candidateDirs)
    {
        foreach (var dir in candidateDirs)
        {
            if (string.IsNullOrWhiteSpace(dir)) continue;
            var candidate = Path.Combine(dir, "zoi_posture_metrics.json");
            if (!File.Exists(candidate)) continue;
            try
            {
                var json = File.ReadAllText(candidate, Encoding.UTF8);
                var parsed = JsonSerializer.Deserialize<ZoiWorkerPostureMetrics>(json, ReportJsonOptions);
                if (parsed is not null)
                {
                    return parsed;
                }
            }
            catch
            {
                // Игнорируем поврежденный кэш метрик
            }
        }

        return null;
    }

    private static (string BaseKey, string Role) ClassifyModKitPackedTexture(string stem)
    {
        if (stem.EndsWith("_ORM", StringComparison.OrdinalIgnoreCase))
            return (CleanBaseKey(stem[..^4]), "orm");
        if (stem.EndsWith("_N_DX", StringComparison.OrdinalIgnoreCase))
            return (CleanBaseKey(stem[..^5]), "normal_dx");
        if (stem.EndsWith("_N", StringComparison.OrdinalIgnoreCase))
            return (CleanBaseKey(stem[..^2]), "normal_dx");
        if (stem.EndsWith("_D", StringComparison.OrdinalIgnoreCase))
            return (CleanBaseKey(stem[..^2]), "diffuse");
        if (stem.EndsWith("_M", StringComparison.OrdinalIgnoreCase) || stem.EndsWith("_O", StringComparison.OrdinalIgnoreCase))
            return (CleanBaseKey(stem[..^2]), "mask");

        return (CleanBaseKey(stem), "other");
    }

    private static string CleanBaseKey(string raw)
    {
        var cleaned = raw.StartsWith("T_", StringComparison.OrdinalIgnoreCase) ? raw[2..] : raw;
        return string.IsNullOrWhiteSpace(cleaned) ? "Material" : cleaned;
    }

    private static void ConvertDirectXNormalToOpenGlPng(string srcPath, string dstPath)
    {
        var bmp = LoadAsBgra32(srcPath);
        var w = bmp.PixelWidth;
        var h = bmp.PixelHeight;
        var stride = w * 4;
        var pixels = new byte[h * stride];
        bmp.CopyPixels(pixels, stride, 0);

        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i + 1] = (byte)(255 - pixels[i + 1]);
        }

        var outBmp = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        outBmp.Freeze();
        SaveBitmapPng(dstPath, outBmp);
    }

    private static void UnpackOrmChannelsToPng(string ormPath, string aoPath, string roughPath, string metalPath)
    {
        var bmp = LoadAsBgra32(ormPath);
        var w = bmp.PixelWidth;
        var h = bmp.PixelHeight;
        var stride = w * 4;
        var src = new byte[h * stride];
        bmp.CopyPixels(src, stride, 0);

        var aoPixels = new byte[h * stride];
        var roughPixels = new byte[h * stride];
        var metalPixels = new byte[h * stride];

        for (var i = 0; i < src.Length; i += 4)
        {
            // Bgra32: [0]=B (Metallic), [1]=G (Roughness), [2]=R (AO)
            var m = src[i];
            var r = src[i + 1];
            var a = src[i + 2];

            aoPixels[i] = aoPixels[i + 1] = aoPixels[i + 2] = a;
            aoPixels[i + 3] = 255;

            roughPixels[i] = roughPixels[i + 1] = roughPixels[i + 2] = r;
            roughPixels[i + 3] = 255;

            metalPixels[i] = metalPixels[i + 1] = metalPixels[i + 2] = m;
            metalPixels[i + 3] = 255;
        }

        SaveGrayscaleChannel(aoPath, w, h, stride, aoPixels);
        SaveGrayscaleChannel(roughPath, w, h, stride, roughPixels);
        SaveGrayscaleChannel(metalPath, w, h, stride, metalPixels);
    }

    private static void SaveGrayscaleChannel(string path, int w, int h, int stride, byte[] bgraPixels)
    {
        var bmp = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, bgraPixels, stride);
        bmp.Freeze();
        SaveBitmapPng(path, bmp);
    }

    private static BitmapSource LoadAsBgra32(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        if (frame.Format != PixelFormats.Bgra32)
        {
            var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
            converted.Freeze();
            return converted;
        }
        frame.Freeze();
        return frame;
    }

    private static void SaveBitmapPng(string path, BitmapSource bitmap)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        encoder.Save(fs);
    }

    private sealed record FbxInspectionResult(
        bool LooksInspectable,
        bool HasRootBone,
        bool HasArmatureWrapper,
        bool HasUv1,
        double[]? RootTranslation,
        HashSet<string> ObjectAndBoneTokens);

    private static FbxInspectionResult InspectFbxContent(string fbxPath)
    {
        if (string.IsNullOrWhiteSpace(fbxPath) || !File.Exists(fbxPath))
        {
            return new FbxInspectionResult(false, false, false, false, null, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        }

        var bytes = File.ReadAllBytes(fbxPath);
        if (bytes.Length == 0)
        {
            return new FbxInspectionResult(false, false, false, false, null, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        }

        // Извлекаем ASCII-строки (работает как для ASCII FBX, так и для имён узлов в Kaydara FBX Binary)
        var asciiSb = new StringBuilder(bytes.Length);
        foreach (var b in bytes)
        {
            asciiSb.Append(b is >= 32 and <= 126 or (byte)'\n' or (byte)'\r' or (byte)'\t' ? (char)b : '\n');
        }
        var text = asciiSb.ToString();

        var tokens = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match m in IdentifierTokenRegex().Matches(text))
        {
            tokens.Add(m.Value);
        }

        var hasRoot = tokens.Contains("root") || Regex.IsMatch(text, @"\bModel::root\b");
        var hasArmature = tokens.Contains("Armature") || Regex.IsMatch(text, @"\bModel::Armature\b");

        var uvLayerMatches = Regex.Matches(text, @"LayerElementUV", RegexOptions.IgnoreCase).Count;
        var hasUv1 = uvLayerMatches >= 2
            || tokens.Contains("UV1")
            || tokens.Contains("UVChannel_1")
            || text.Contains("UVMap.001", StringComparison.OrdinalIgnoreCase);

        double[]? rootTrans = null;
        var transMatch = Regex.Match(
            text,
            @"Model::root[\s\S]{0,600}?""Lcl Translation""\s*,\s*""Lcl Translation""\s*,\s*""""\s*,\s*""A[^""]*""\s*,\s*([-+\d\.eE]+)\s*,\s*([-+\d\.eE]+)\s*,\s*([-+\d\.eE]+)");
        if (transMatch.Success
            && double.TryParse(transMatch.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var rx)
            && double.TryParse(transMatch.Groups[2].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ry)
            && double.TryParse(transMatch.Groups[3].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var rz))
        {
            rootTrans = [rx, ry, rz];
        }

        var looksInspectable = tokens.Count >= 2;
        return new FbxInspectionResult(looksInspectable, hasRoot, hasArmature, hasUv1, rootTrans, tokens);
    }

    private static bool EvaluateRootAtOrigin(double[]? knownRootPos, double[]? fbxRootPos)
    {
        var pos = knownRootPos ?? fbxRootPos;
        if (pos is null || pos.Length < 3)
        {
            return true;
        }

        const double tolerance = 0.005;
        return Math.Abs(pos[0]) <= tolerance
            && Math.Abs(pos[1]) <= tolerance
            && Math.Abs(pos[2]) <= tolerance;
    }

    private static bool TryReadTextureDimensions(string path, out int width, out int height)
    {
        width = 0;
        height = 0;
        try
        {
            var ext = Path.GetExtension(path);
            if (ext.Equals(".png", StringComparison.OrdinalIgnoreCase))
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                var header = new byte[24];
                if (fs.Length >= 24)
                {
                    fs.ReadExactly(header);
                    if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
                    {
                        width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
                        height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
                        return width > 0 && height > 0;
                    }
                }

                fs.Position = 0;
                var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                width = decoder.Frames[0].PixelWidth;
                height = decoder.Frames[0].PixelHeight;
                return width > 0 && height > 0;
            }

            if (ext.Equals(".tga", StringComparison.OrdinalIgnoreCase))
            {
                var header = new byte[18];
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (fs.Length >= 18)
                {
                    fs.ReadExactly(header);
                    width = BitConverter.ToUInt16(header, 12);
                    height = BitConverter.ToUInt16(header, 14);
                    return width > 0 && height > 0;
                }
            }
        }
        catch
        {
            // Игнорируем ошибку чтения заголовка текстуры
        }

        return false;
    }

    private static string SanitizeName(string raw)
    {
        var cleaned = Regex.Replace(raw.Trim(), @"[^A-Za-z0-9_\-]+", "_");
        return string.IsNullOrWhiteSpace(cleaned) ? "ModKit_Asset" : cleaned;
    }

    [GeneratedRegex(@"^[A-Za-z0-9_]+$")]
    private static partial Regex ValidMaterialSlotRegex();

    [GeneratedRegex(@"^UCX_[A-Za-z0-9_]+$")]
    private static partial Regex ValidUcxRegex();

    [GeneratedRegex(@"[A-Za-z0-9_\.]{3,}")]
    private static partial Regex IdentifierTokenRegex();
}
```

### `Scripts/blender_worker.py` (1957 строк)

```python
"""
Universal 3D Hub — Blender 4.x Background & Manual Worker (Этап 3)
Совместимо с Blender 4.2+ (bpy) и контрактом manifest.json / bone_mapping.json (v1.1.0).

Запуск из C# (BlenderAdapter):
  blender.exe --background --python "Scripts/blender_worker.py" -- "<path_to_manifest.json>"
"""

import json
import math
import os
import re
import shutil
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector


# ---------------------------------------------------------------------------
# Утилиты чтения аргументов, manifest.json и bone_mapping.json
# ---------------------------------------------------------------------------

def get_manifest_path() -> Path:
    if "--" in sys.argv:
        extra_args = sys.argv[sys.argv.index("--") + 1 :]
        if extra_args and extra_args[0].strip():
            return Path(extra_args[0].strip())

    env_path = os.environ.get("HUB_MANIFEST_PATH", "").strip()
    if env_path:
        return Path(env_path)

    local_app_data = os.environ.get("LOCALAPPDATA", "")
    if local_app_data:
        marker = Path(local_app_data) / "Universal3DHub" / "active_manifest.txt"
        if marker.exists():
            text = marker.read_text(encoding="utf-8").strip()
            if text:
                return Path(text)

    raise RuntimeError("Не передан путь к manifest.json (ни через '--', ни через HUB_MANIFEST_PATH).")


def load_json(path: Path) -> dict:
    with path.open("r", encoding="utf-8") as fh:
        return json.load(fh)


def save_json(path: Path, payload: dict) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", encoding="utf-8") as fh:
        json.dump(payload, fh, indent=2, ensure_ascii=False)


def log(msg: str) -> None:
    print(f"[blender_worker] {msg}", flush=True)


# ---------------------------------------------------------------------------
# Управление сценой и импорт/экспорт FBX (строго по api_examples_ref.txt)
# ---------------------------------------------------------------------------

def clear_scene() -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    # Настраиваем единицы сцены: метрические с 1 unit = 1 cm (совместимо с DAZ / UE5 / ModKit)
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 0.01


def import_fbx_blender(fbx_path: Path, use_anim: bool = True) -> list[bpy.types.Object]:
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(
        filepath=str(fbx_path),
        use_anim=use_anim,
        ignore_leaf_bones=False,
        automatic_bone_orientation=False,  # ВАЖНО: сохраняет точные оси костей DAZ/UE5
        use_prepost_rot=True,
    )
    after = set(bpy.data.objects)
    imported = [obj for obj in after - before]
    log(f"Импортировано объектов из {fbx_path.name}: {len(imported)}")
    return imported


def export_fbx_for_ue5(
    fbx_path: Path,
    export_anim: bool = False,
    bake_anim: bool = False,
    use_selection: bool = False,
) -> None:
    fbx_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=use_selection,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_NONE",
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="FACE",       # Сглаживание для UE5 (без предупреждений Smoothing Groups)
        use_tspace=True,               # Экспорт тангентов
        add_leaf_bones=False,          # ВАЖНО: не добавлять концевые мусорные кости
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        armature_nodetype="NULL",      # Предотвращает создание лишней root-обертки Armature в UE5
        bake_anim=bake_anim,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        path_mode="COPY",
        embed_textures=False,
    )
    log(f"Экспортирован FBX для UE5/ModKit: {fbx_path}")


def export_fbx_for_unity(
    fbx_path: Path,
    export_anim: bool = False,
    bake_anim: bool = False,
    use_selection: bool = False,
    use_mesh_modifiers: bool = False,
) -> None:
    fbx_path.parent.mkdir(parents=True, exist_ok=True)
    unit_scale = float(bpy.context.scene.unit_settings.scale_length)
    scale_val = 0.01 if abs(unit_scale - 0.01) < 1e-4 else 1.0
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=use_selection,
        global_scale=scale_val,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="FACE",
        use_tspace=True,
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        armature_nodetype="NULL",
        use_mesh_modifiers=use_mesh_modifiers,
        bake_anim=bake_anim,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        path_mode="COPY",
        embed_textures=False,
    )
    log(f"Экспортирован FBX для Unity (Y-Up, global_scale={scale_val}): {fbx_path}")


def export_fbx_for_daz(
    fbx_path: Path,
    export_anim: bool = False,
    use_selection: bool = False,
) -> None:
    fbx_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=use_selection,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_NONE",
        axis_forward="Z",
        axis_up="Y",
        mesh_smooth_type="FACE",
        use_tspace=True,
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        armature_nodetype="NULL",
        bake_anim=export_anim,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        path_mode="COPY",
        embed_textures=False,
    )
    log(f"Экспортирован FBX для DAZ Studio (Y-Up): {fbx_path}")


# ---------------------------------------------------------------------------
# Вспомогательные функции работы с объектами и трансформациями
# ---------------------------------------------------------------------------

def get_armatures(objects=None) -> list[bpy.types.Object]:
    pool = objects if objects is not None else bpy.data.objects
    return [obj for obj in pool if obj.type == "ARMATURE"]


def get_meshes(objects=None) -> list[bpy.types.Object]:
    pool = objects if objects is not None else bpy.data.objects
    return [obj for obj in pool if obj.type == "MESH"]


def deselect_all() -> None:
    for obj in bpy.context.selected_objects:
        obj.select_set(False)


def activate_object(obj: bpy.types.Object) -> None:
    deselect_all()
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def apply_object_transforms(obj: bpy.types.Object, location=True, rotation=True, scale=True) -> None:
    activate_object(obj)
    bpy.ops.object.transform_apply(location=location, rotation=rotation, scale=scale)


def apply_all_mesh_modifiers_except_armature(mesh_obj: bpy.types.Object) -> None:
    activate_object(mesh_obj)
    for mod in list(mesh_obj.modifiers):
        if mod.type == "ARMATURE":
            continue
        try:
            bpy.ops.object.modifier_apply(modifier=mod.name)
        except Exception as exc:
            log(f"Предупреждение: не удалось применить модификатор '{mod.name}' на {mesh_obj.name}: {exc}")


def ensure_centimeter_scale(objects: list[bpy.types.Object]) -> None:
    """
    Если FBX импортировался в метрах (высота около 1.5–1.9 единиц вместо 150–190),
    масштабирует сцену в сантиметры (x100) и применяет Scale=1.
    """
    meshes = get_meshes(objects)
    armatures = get_armatures(objects)
    targets = armatures if armatures else meshes
    if not targets:
        return

    max_dim = 0.0
    for obj in meshes + armatures:
        bbox = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
        if not bbox:
            continue
        z_span = max(v.z for v in bbox) - min(v.z for v in bbox)
        y_span = max(v.y for v in bbox) - min(v.y for v in bbox)
        max_dim = max(max_dim, z_span, y_span)

    if 0.05 < max_dim < 5.0:
        log(f"Обнаружен масштаб в метрах (габарит {max_dim:.3f}). Применяем x100 -> сантиметры.")
        for obj in objects:
            if obj.parent is None:
                obj.scale = obj.scale * 100.0
                obj.location = obj.location * 100.0
        bpy.context.view_layer.update()

    # Применяем масштаб у корневых объектов и мешей
    for arm in armatures:
        apply_object_transforms(arm, location=False, rotation=False, scale=True)
    for mesh in meshes:
        apply_object_transforms(mesh, location=False, rotation=False, scale=True)


# ---------------------------------------------------------------------------
# Пересчет осей (Y-Up <-> Z-Up) и коррекция A-позы по bone_mapping.json
# ---------------------------------------------------------------------------

def detect_is_y_up(armature_obj: bpy.types.Object | None, meshes: list[bpy.types.Object]) -> bool:
    """
    Определяет по координатам костей головы/таза (или габаритам меша),
    ориентирован ли импортированный скелет в Y-Up вместо Z-Up.
    """
    if armature_obj is not None:
        head_bone = None
        pelvis_bone = None
        for b in armature_obj.data.bones:
            lname = b.name.lower()
            if lname == "head":
                head_bone = b
            elif lname in ("pelvis", "hip"):
                pelvis_bone = b
        if head_bone is not None:
            head_world = armature_obj.matrix_world @ head_bone.head_local
            pelvis_world = (
                armature_obj.matrix_world @ pelvis_bone.head_local
                if pelvis_bone is not None
                else Vector((0.0, 0.0, 0.0))
            )
            delta = head_world - pelvis_world
            return abs(delta.y) > abs(delta.z)

    if meshes:
        mesh = meshes[0]
        bbox = [mesh.matrix_world @ Vector(c) for c in mesh.bound_box]
        y_span = max(v.y for v in bbox) - min(v.y for v in bbox)
        z_span = max(v.z for v in bbox) - min(v.z for v in bbox)
        return y_span > z_span * 1.15

    return False


def align_coordinate_axes(
    direction: str,
    armature_obj: bpy.types.Object | None,
    meshes: list[bpy.types.Object],
    mapping_doc: dict,
) -> None:
    """
    Выполняет поворот +90° (ToModKit) или -90° (ToDaz) по оси X при необходимости,
    исключая двойной поворот после use_prepost_rot=True.
    """
    coord = mapping_doc.get("coordinateSystem", {})
    rot_cfg = coord.get("toModKitAxisRotationDeg" if direction != "ToDaz" else "toDazAxisRotationDeg", {})
    is_y_up = detect_is_y_up(armature_obj, meshes)

    roots = [o for o in bpy.data.objects if o.parent is None]
    if direction == "ToDaz":
        if not is_y_up:
            rx_deg = float(rot_cfg.get("x", -90.0))
            log(f"Конвертация осей ToDaz: Z-Up -> Y-Up (Rx {rx_deg:+.1f}°).")
            for obj in roots:
                obj.rotation_euler.rotate_axis("X", math.radians(rx_deg))
                apply_object_transforms(obj, location=False, rotation=True, scale=False)
        else:
            log("Сцена уже ориентирована в Y-Up (ToDaz); дополнительный поворот X пропущен.")
        return

    # ToModKit / Custom -> Z-Up
    if is_y_up:
        rx_deg = float(rot_cfg.get("x", 90.0))
        log(f"Конвертация осей ToModKit: Y-Up -> Z-Up (Rx {rx_deg:+.1f}°).")
        for obj in roots:
            obj.rotation_euler.rotate_axis("X", math.radians(rx_deg))
            apply_object_transforms(obj, location=False, rotation=True, scale=False)
    else:
        log("Сцена уже ориентирована в Z-Up (после FBX pre/post rotation); двойной поворот X не требуется.")

    # Применяем обнуление трансформ для всех объектов перед модификациями
    for obj in roots:
        apply_object_transforms(obj, location=True, rotation=True, scale=True)


def strip_blender_suffix(name: str) -> str:
    """Убирает суффиксы Blender вроде '.001', '.002' (и вложенные дубли) от прикрепленных фигур DAZ."""
    return re.sub(r"(?:\.\d{3,})+$", "", name)


def detect_daz_profile_from_armature(
    armature_obj: bpy.types.Object | None,
    hint_skeleton: str,
) -> str | None:
    """Определяет поколение DAZ по фактическим костям скелета на случай, если в UI забыли переключить пресет."""
    if armature_obj is None:
        return None
    names = {strip_blender_suffix(b.name) for b in armature_obj.data.bones}
    is_male = "male" in hint_skeleton.lower() and "female" not in hint_skeleton.lower()
    if not is_male:
        arm_lower = armature_obj.name.lower()
        if "male" in arm_lower and "female" not in arm_lower:
            is_male = True
    gender = "Male" if is_male else "Female"

    if "l_thigh" in names or "spine1" in names or "l_upperarm" in names:
        return "Genesis9"
    if "lHeel" in names or "rHeel" in names:
        return f"Genesis3{gender}"
    if "lShldrBend" in names or "abdomenLower" in names:
        return f"Genesis8{gender}"
    if "abdomen2" in names and "lShldr" in names:
        if "lSmallToe1" in names or "rSmallToe1" in names:
            return f"Genesis2{gender}"
        return f"Genesis1{gender}"
    return None


_GENESIS_KEYS = {
    "genesis1female": "Genesis1Female",
    "g1": "Genesis1Female",
    "g1f": "Genesis1Female",
    "genesis1": "Genesis1Female",
    "genesis1male": "Genesis1Male",
    "g1m": "Genesis1Male",
    "genesis2female": "Genesis2Female",
    "g2": "Genesis2Female",
    "g2f": "Genesis2Female",
    "genesis2": "Genesis2Female",
    "genesis2male": "Genesis2Male",
    "g2m": "Genesis2Male",
    "genesis3female": "Genesis3Female",
    "g3": "Genesis3Female",
    "g3f": "Genesis3Female",
    "genesis3": "Genesis3Female",
    "genesis3male": "Genesis3Male",
    "g3m": "Genesis3Male",
    "genesis8female": "Genesis8Female",
    "g8": "Genesis8Female",
    "g8f": "Genesis8Female",
    "genesis8": "Genesis8Female",
    "genesis8male": "Genesis8Male",
    "g8m": "Genesis8Male",
    "genesis9": "Genesis9",
    "g9": "Genesis9",
    "g9f": "Genesis9",
    "g9m": "Genesis9",
    "genesis9female": "Genesis9",
    "genesis9male": "Genesis9",
}


def normalize_genesis_profile_key(raw: str | None) -> str | None:
    if not raw:
        return None
    token = re.sub(r"[\s_\-]+", "", str(raw).strip().lower())
    return _GENESIS_KEYS.get(token)


def is_genesis_skeleton_key(raw: str | None) -> bool:
    return normalize_genesis_profile_key(raw) is not None


def _normalize_secondary_daz_token(bone_name: str) -> str:
    tok = re.sub(r"[\s_\-]+", "", bone_name.strip().lower())
    if tok.endswith("metatarsals"):
        tok = tok[:-1]
    return tok


def compute_cross_genesis_pose_delta(source_profile: dict, target_profile: dict) -> dict:
    src_delta = source_profile.get("referencePoseDelta", {})
    tgt_delta = target_profile.get("referencePoseDelta", {})
    src_coord = source_profile.get("coordinateSystem", {})
    tgt_coord = target_profile.get("coordinateSystem", {})

    upper_arm_deg = round(
        float(tgt_delta.get("upperArmDownFromHorizontalDeg", {}).get("daz", 0.0))
        - float(src_delta.get("upperArmDownFromHorizontalDeg", {}).get("daz", 0.0)),
        4,
    )
    elbow_deg = round(
        float(tgt_delta.get("elbowForwardBendDeg", {}).get("daz", 0.0))
        - float(src_delta.get("elbowForwardBendDeg", {}).get("daz", 0.0)),
        4,
    )
    thigh_deg = round(
        float(tgt_delta.get("thighOutwardSplayDeg", {}).get("daz", 0.0))
        - float(src_delta.get("thighOutwardSplayDeg", {}).get("daz", 0.0)),
        4,
    )

    src_scale = float(src_coord.get("uniformHeightScaleToModKit", 1.0))
    tgt_scale = float(tgt_coord.get("uniformHeightScaleToModKit", 1.0))
    scale_ratio = round(src_scale / tgt_scale, 4) if (src_scale > 0.1 and tgt_scale > 0.1) else 1.0

    return {
        "sourcePose": str(src_delta.get("dazPose", "Pose")),
        "targetPose": str(tgt_delta.get("dazPose", "Pose")),
        "upperArmDownFromHorizontalDeg": upper_arm_deg,
        "elbowForwardBendDeg": elbow_deg,
        "thighOutwardSplayDeg": thigh_deg,
        "scaleRatio": scale_ratio,
    }


def get_cross_genesis_bone_map(
    source_profile: dict,
    target_profile: dict,
    rigging_opts: dict,
    same_profile: bool = False,
) -> dict[str, str]:
    force_strip_twist = bool(rigging_opts.get("forceMergeTwistToParent", False))
    preserve_pectoral = bool(rigging_opts.get("preservePectoralBones", True))

    src_mod = source_profile.get("toModKit", {})
    tgt_mod = target_profile.get("toModKit", {})
    tgt_daz = target_profile.get("toDaz", {})

    if same_profile:
        eff = {b: b for b in src_mod.get("directBoneMap", {}).keys()}
        for b in src_mod.get("weightMergeRules", {}).keys():
            eff.setdefault(b, b)
        if force_strip_twist:
            for tb, parent_canon in src_mod.get("optionalStripTwistToParent", {}).items():
                if parent_canon in tgt_daz.get("directBoneMap", {}):
                    eff[tb] = tgt_daz["directBoneMap"][parent_canon]
        if not preserve_pectoral:
            for pb, rule in src_mod.get("weightMergeRules", {}).items():
                if rule.get("category") == "pectoral_default_merge":
                    chest = tgt_daz.get("directBoneMap", {}).get(rule.get("targetBone", ""))
                    if chest:
                        eff[pb] = chest
        return eff

    canon_to_target: dict[str, str] = dict(tgt_daz.get("directBoneMap", {}))
    for c_extra, rule in tgt_daz.get("weightMergeRules", {}).items():
        canon_to_target.setdefault(c_extra, rule["targetBone"])
    for u_bone, fb in tgt_daz.get("utilityBoneFallback", {}).items():
        canon_to_target.setdefault(u_bone, fb)
    if preserve_pectoral:
        for tgt_pec, canon_pec in tgt_mod.get("optionalPreservePectoralMap", {}).items():
            canon_to_target[canon_pec] = tgt_pec

    target_exact = set(tgt_mod.get("directBoneMap", {}).keys()) | set(tgt_mod.get("weightMergeRules", {}).keys())
    target_norm: dict[str, str] = {}
    for tb in target_exact:
        target_norm.setdefault(_normalize_secondary_daz_token(tb), tb)

    eff: dict[str, str] = {}
    for sb, canon in src_mod.get("directBoneMap", {}).items():
        if canon in canon_to_target:
            eff[sb] = canon_to_target[canon]

    for sb, rule in src_mod.get("weightMergeRules", {}).items():
        if rule.get("category") == "pectoral_default_merge":
            if preserve_pectoral:
                canon_pec = src_mod.get("optionalPreservePectoralMap", {}).get(sb)
                if canon_pec and canon_pec in canon_to_target:
                    eff[sb] = canon_to_target[canon_pec]
                    continue
            merged = canon_to_target.get(rule.get("targetBone", ""))
            if merged:
                eff[sb] = merged
            continue

        if sb in target_exact:
            eff[sb] = sb
            continue

        norm_sb = _normalize_secondary_daz_token(sb)
        if norm_sb in target_norm:
            eff[sb] = target_norm[norm_sb]
            continue

        fb = canon_to_target.get(rule.get("targetBone", ""))
        if fb:
            eff[sb] = fb

    if force_strip_twist:
        for tb, parent_canon in src_mod.get("optionalStripTwistToParent", {}).items():
            if parent_canon in canon_to_target:
                eff[tb] = canon_to_target[parent_canon]

    if preserve_pectoral:
        for pb, canon_pec in src_mod.get("optionalPreservePectoralMap", {}).items():
            if canon_pec in canon_to_target:
                eff[pb] = canon_to_target[canon_pec]

    return eff


def resolve_active_mapping_profile(
    mapping_doc: dict,
    manifest: dict,
    direction: str,
    armature_obj: bpy.types.Object | None,
) -> tuple[dict, str]:
    profiles = mapping_doc.get("profiles", {})
    if not isinstance(profiles, dict) or not profiles:
        return mapping_doc, str(mapping_doc.get("sourceSkeleton", "Genesis8Female"))

    cur_raw = str(manifest.get("currentSkeleton", ""))
    tgt_raw = str(manifest.get("targetSkeleton", ""))
    is_cross_gen = is_genesis_skeleton_key(cur_raw) and is_genesis_skeleton_key(tgt_raw)

    hint_key = normalize_genesis_profile_key(tgt_raw if (direction == "ToDaz" and not is_cross_gen) else cur_raw) or (tgt_raw if direction == "ToDaz" else cur_raw)
    if direction != "ToDaz" or is_cross_gen:
        detected = detect_daz_profile_from_armature(armature_obj, hint_key)
        if detected and detected in profiles:
            if hint_key != detected:
                log(f"Автоопределение скелета DAZ по костям: '{detected}' (в manifest указан '{hint_key}').")
            return profiles[detected], detected

    if hint_key in profiles:
        return profiles[hint_key], hint_key

    return mapping_doc, str(mapping_doc.get("sourceSkeleton", "Genesis8Female"))


def get_effective_bone_map(
    mapping_profile: dict,
    direction: str,
    rigging_opts: dict,
    mapping_doc: dict | None = None,
    target_skeleton: str = "InzoiBase",
) -> dict[str, str]:
    target_gen_key = normalize_genesis_profile_key(target_skeleton)
    if target_gen_key and mapping_doc and target_gen_key in mapping_doc.get("profiles", {}) and "toModKit" in mapping_profile:
        source_gen_key = normalize_genesis_profile_key(mapping_profile.get("skeletonKey") or mapping_profile.get("sourceSkeleton"))
        target_profile = mapping_doc["profiles"][target_gen_key]
        return get_cross_genesis_bone_map(
            mapping_profile,
            target_profile,
            rigging_opts,
            same_profile=(source_gen_key == target_gen_key),
        )

    force_strip_twist = bool(rigging_opts.get("forceMergeTwistToParent", False))
    preserve_pectoral = bool(rigging_opts.get("preservePectoralBones", False))

    if direction == "ToDaz":
        sec = mapping_profile.get("toDaz", {})
        eff = dict(sec.get("directBoneMap", {}))
        for src, rule in sec.get("weightMergeRules", {}).items():
            eff[src] = rule["targetBone"]
        for util_bone, fallback in sec.get("utilityBoneFallback", {}).items():
            eff.setdefault(util_bone, fallback)
        return eff

    sec = mapping_profile.get("toModKit", {})
    eff = dict(sec.get("directBoneMap", {}))
    for src, rule in sec.get("weightMergeRules", {}).items():
        eff[src] = rule["targetBone"]

    if force_strip_twist:
        for twist_bone, parent_bone in sec.get("optionalStripTwistToParent", {}).items():
            eff[twist_bone] = parent_bone

    if preserve_pectoral:
        for pec_bone, target_pec in sec.get("optionalPreservePectoralMap", {}).items():
            eff[pec_bone] = target_pec

    # Цепочка на целевой профиль движка (InzoiBase -> Ue5Mannequin / UnityHumanoid)
    if mapping_doc and target_skeleton:
        tp = mapping_doc.get("targetProfiles", {}).get(target_skeleton)
        if isinstance(tp, dict):
            c2t = tp.get("canonicalToTargetMap", {})
            if isinstance(c2t, dict) and c2t:
                for src_k in list(eff.keys()):
                    canon = eff[src_k]
                    if canon in c2t and c2t[canon]:
                        eff[src_k] = c2t[canon]

    return eff


def resolve_mapped_target(
    name: str,
    effective_map: dict[str, str],
    valid_targets: set[str] | None = None,
) -> str | None:
    if name in effective_map:
        return effective_map[name]
    base = strip_blender_suffix(name)
    if base != name:
        if base in effective_map:
            return effective_map[base]
        if valid_targets is not None and base in valid_targets:
            return base
    return None


def append_anatomical_bone_fallbacks(
    effective_map: dict[str, str],
    armature_obj: bpy.types.Object | None,
    meshes: list[bpy.types.Object],
    direction: str,
) -> int:
    """
    При экспорте анатомических дополнений из DAZ (exportAnatomicalMeshes=True)
    дополнительные кости без маппинга (genitalia/shaft/labia/pelvic_att и т.д.)
    сливаются в pelvis для совместимости с ToModKit.
    """
    if direction == "ToDaz":
        return 0

    anatomical_keywords = (
        "genital", "penis", "shaft", "scrot", "testic", "glans",
        "vagina", "labia", "clit", "anus", "rectum", "pelvic_att", "phallus"
    )
    candidate_names: set[str] = set()
    if armature_obj is not None:
        candidate_names.update(b.name for b in armature_obj.data.bones)
    for m in meshes:
        candidate_names.update(vg.name for vg in m.vertex_groups)

    added = 0
    for name in candidate_names:
        if resolve_mapped_target(name, effective_map) is not None or name == "root":
            continue
        lname = name.lower()
        if any(kw in lname for kw in anatomical_keywords):
            effective_map[name] = "pelvis"
            added += 1

    if added > 0:
        log(f"Анатомический режим: {added} доп. костей сопоставлены -> pelvis для совместимости с ModKit.")
    return added


def _rotate_pose_bone_world_axis(
    armature_obj: bpy.types.Object,
    pose_bone: bpy.types.PoseBone,
    world_axis: Vector,
    angle_deg: float,
) -> None:
    if abs(angle_deg) < 1e-4 or world_axis.length < 1e-6:
        return
    pose_bone.rotation_mode = "XYZ"
    world_rot = Matrix.Rotation(math.radians(angle_deg), 3, world_axis.normalized())
    bone_rot_world = (armature_obj.matrix_world @ pose_bone.matrix).to_3x3().normalized()
    local_rot = (bone_rot_world.inverted() @ world_rot @ bone_rot_world).to_euler("XYZ")
    pose_bone.rotation_euler = Euler(
        (
            pose_bone.rotation_euler.x + local_rot.x,
            pose_bone.rotation_euler.y + local_rot.y,
            pose_bone.rotation_euler.z + local_rot.z,
        ),
        "XYZ",
    )


def _bake_armature_pose_onto_meshes(
    armature_obj: bpy.types.Object,
    meshes: list[bpy.types.Object],
) -> int:
    """
    Запекает текущую позу арматуры в меши с сохранением Shape Keys:
    для мешей с Shape Keys вычисляет дельту через depsgraph и сдвигает Basis + дельты всех ключевых форм.
    """
    baked = 0
    for mesh in meshes:
        arm_mods = [m for m in mesh.modifiers if m.type == "ARMATURE" and m.object == armature_obj]
        if not arm_mods:
            continue
        has_shape_keys = bool(mesh.data.shape_keys and len(mesh.data.shape_keys.key_blocks) > 0)
        if not has_shape_keys:
            activate_object(mesh)
            mod_name = arm_mods[0].name
            try:
                bpy.ops.object.modifier_apply(modifier=mod_name)
                new_mod = mesh.modifiers.new(name="Armature", type="ARMATURE")
                new_mod.object = armature_obj
                baked += 1
            except Exception as exc:
                log(f"Предупреждение при запекании позы на меше {mesh.name}: {exc}")
            continue

        saved_vis = [(m, m.show_viewport) for m in mesh.modifiers]
        try:
            for m, _ in saved_vis:
                m.show_viewport = (m.type == "ARMATURE" and m.object == armature_obj)
            bpy.context.view_layer.update()
            depsgraph = bpy.context.evaluated_depsgraph_get()
            eval_obj = mesh.evaluated_get(depsgraph)
            eval_mesh = eval_obj.to_mesh()
            try:
                key_blocks = mesh.data.shape_keys.key_blocks
                basis = key_blocks[0]
                if len(eval_mesh.vertices) == len(basis.data):
                    deltas = [eval_mesh.vertices[idx].co - basis.data[idx].co for idx in range(len(basis.data))]
                    for idx, delta in enumerate(deltas):
                        basis.data[idx].co = basis.data[idx].co + delta
                    for kb in key_blocks[1:]:
                        if len(kb.data) == len(deltas):
                            for idx, delta in enumerate(deltas):
                                kb.data[idx].co = kb.data[idx].co + delta
                    baked += 1
            finally:
                eval_obj.to_mesh_clear()
        except Exception as exc:
            log(f"Предупреждение при Shape-Key-safe запекании позы на {mesh.name}: {exc}")
        finally:
            for m, vis in saved_vis:
                m.show_viewport = vis

    activate_object(armature_obj)
    bpy.ops.object.mode_set(mode="POSE")
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    return baked


def apply_a_pose_correction(
    armature_obj: bpy.types.Object,
    meshes: list[bpy.types.Object],
    mapping_profile: dict,
    direction: str,
    asset_type: str,
    target_profile: dict | None = None,
) -> None:
    """
    Применяет дельту позы (T-Pose/A-Pose) из выбранного профиля mapping_profile['referencePoseDelta']
    (или прямую дельту SourceGenesis -> TargetGenesis, если передан target_profile).
    """
    if asset_type in ("StaticProp", "Animation"):
        return

    if target_profile is not None:
        cross = compute_cross_genesis_pose_delta(mapping_profile, target_profile)
        upper_arm_deg = cross["upperArmDownFromHorizontalDeg"]
        elbow_deg = cross["elbowForwardBendDeg"]
        thigh_deg = cross["thighOutwardSplayDeg"]
        pose_label = f"{cross['sourcePose']} -> {cross['targetPose']}"
    else:
        pose_delta = mapping_profile.get("referencePoseDelta", {})
        sign = -1.0 if direction == "ToDaz" else 1.0
        upper_arm_deg = float(pose_delta.get("upperArmDownFromHorizontalDeg", {}).get("deltaToModKit", -1.90)) * sign
        elbow_deg = float(pose_delta.get("elbowForwardBendDeg", {}).get("deltaToModKit", 19.78)) * sign
        thigh_deg = float(pose_delta.get("thighOutwardSplayDeg", {}).get("deltaToModKit", -5.45)) * sign
        pose_label = str(pose_delta.get("dazPose", "Pose"))

    if abs(upper_arm_deg) < 0.05 and abs(elbow_deg) < 0.05 and abs(thigh_deg) < 0.05:
        log(f"Коррекция позы ({pose_label}): углы совпадают, шаг пропущен.")
        return

    upper_left_names = ("lShldrBend", "lShldr", "l_upperarm", "upperarm_l")
    upper_right_names = ("rShldrBend", "rShldr", "r_upperarm", "upperarm_r")
    fore_left_names = ("lForearmBend", "lForeArm", "l_forearm", "lowerarm_l")
    fore_right_names = ("rForearmBend", "rForeArm", "r_forearm", "lowerarm_r")
    thigh_left_names = ("lThighBend", "lThigh", "l_thigh", "thigh_l")
    thigh_right_names = ("rThighBend", "rThigh", "r_thigh", "thigh_r")

    activate_object(armature_obj)
    bpy.ops.object.mode_set(mode="POSE")

    def find_first_bone(names: tuple[str, ...]) -> bpy.types.PoseBone | None:
        for n in names:
            pb = armature_obj.pose.bones.get(n)
            if pb is not None:
                return pb
        return None

    applied_count = 0

    pb_ul = find_first_bone(upper_left_names)
    pb_ur = find_first_bone(upper_right_names)
    pb_tl = find_first_bone(thigh_left_names)
    pb_tr = find_first_bone(thigh_right_names)

    if pb_ul is not None:
        _rotate_pose_bone_world_axis(armature_obj, pb_ul, Vector((0.0, 1.0, 0.0)), -upper_arm_deg)
        applied_count += 1
    if pb_ur is not None:
        _rotate_pose_bone_world_axis(armature_obj, pb_ur, Vector((0.0, 1.0, 0.0)), upper_arm_deg)
        applied_count += 1
    if pb_tl is not None:
        _rotate_pose_bone_world_axis(armature_obj, pb_tl, Vector((0.0, 1.0, 0.0)), -thigh_deg)
        applied_count += 1
    if pb_tr is not None:
        _rotate_pose_bone_world_axis(armature_obj, pb_tr, Vector((0.0, 1.0, 0.0)), thigh_deg)
        applied_count += 1

    bpy.context.view_layer.update()

    pb_fl = find_first_bone(fore_left_names)
    pb_fr = find_first_bone(fore_right_names)
    forward_dir = Vector((0.0, -1.0, 0.0))

    if pb_fl is not None:
        if pb_ul is not None:
            arm_dir_l = ((armature_obj.matrix_world @ pb_fl.head) - (armature_obj.matrix_world @ pb_ul.head)).normalized()
            hinge_l = arm_dir_l.cross(forward_dir)
            if hinge_l.length < 1e-4:
                hinge_l = Vector((0.0, 0.0, -1.0))
        else:
            hinge_l = Vector((0.0, 0.0, -1.0))
        _rotate_pose_bone_world_axis(armature_obj, pb_fl, hinge_l, elbow_deg)
        applied_count += 1

    if pb_fr is not None:
        if pb_ur is not None:
            arm_dir_r = ((armature_obj.matrix_world @ pb_fr.head) - (armature_obj.matrix_world @ pb_ur.head)).normalized()
            hinge_r = arm_dir_r.cross(forward_dir)
            if hinge_r.length < 1e-4:
                hinge_r = Vector((0.0, 0.0, 1.0))
        else:
            hinge_r = Vector((0.0, 0.0, 1.0))
        _rotate_pose_bone_world_axis(armature_obj, pb_fr, hinge_r, elbow_deg)
        applied_count += 1

    bpy.ops.object.mode_set(mode="OBJECT")

    if applied_count == 0:
        log("A-поза: целевые кости плеч/локтей/бедер не обнаружены, шаг пропущен.")
        return

    log(f"Коррекция позы ({pose_label}): {applied_count} суставов (плечо {upper_arm_deg:+.2f}°, локоть {elbow_deg:+.2f}°, бедро {thigh_deg:+.2f}°).")
    _bake_armature_pose_onto_meshes(armature_obj, meshes)


# ---------------------------------------------------------------------------
# Перенос/слияние весов (Vertex Groups) и перестройка иерархии скелета
# ---------------------------------------------------------------------------

def merge_vertex_groups_on_mesh(
    mesh_obj: bpy.types.Object,
    effective_map: dict[str, str],
    utility_bones: set[str],
    max_influences: int,
) -> list[str]:
    """
    Сливает веса лишних групп (включая дубликаты .001+ прикрепленных фигур DAZ) в целевые кости,
    удаляет utility-кости, фиксирует немаппированные группы и применяет Limit Total + Normalize All.
    """
    vgroups = mesh_obj.vertex_groups
    if not vgroups:
        return []

    valid_targets = set(effective_map.values())
    existing_names = {vg.name for vg in vgroups}
    sources_to_process = list(existing_names)

    for src_name in sources_to_process:
        base_name = strip_blender_suffix(src_name)
        if (src_name in utility_bones or base_name in utility_bones) and resolve_mapped_target(src_name, effective_map, valid_targets) is None:
            vg = vgroups.get(src_name)
            if vg is not None:
                vgroups.remove(vg)
            continue

        target_name = resolve_mapped_target(src_name, effective_map, valid_targets)
        if not target_name or target_name == src_name:
            continue

        src_vg = vgroups.get(src_name)
        if src_vg is None:
            continue

        # Переименование 1:1, если целевая группа еще не существует
        tgt_vg = vgroups.get(target_name)
        if tgt_vg is None:
            src_vg.name = target_name
            continue

        # Аддитивное слияние весов из src_vg в tgt_vg
        src_idx = src_vg.index
        for vert in mesh_obj.data.vertices:
            src_weight = 0.0
            for g in vert.groups:
                if g.group == src_idx:
                    src_weight = g.weight
                    break
            if src_weight <= 0.0:
                continue

            prev_tgt = 0.0
            for g in vert.groups:
                if g.group == tgt_vg.index:
                    prev_tgt = g.weight
                    break
            merged_weight = min(1.0, prev_tgt + src_weight)
            tgt_vg.add([vert.index], merged_weight, "REPLACE")

        vgroups.remove(src_vg)

    # Проверяем оставшиеся немаппированные группы
    unmapped = [vg.name for vg in vgroups if vg.name not in valid_targets]

    # Ограничение влияний на вершину до max_influences (UE5 = 4) + Normalize All
    activate_object(mesh_obj)
    if len(vgroups) > 0:
        bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=max(1, max_influences))
        bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)

    return unmapped


def remap_armature_bones(
    armature_obj: bpy.types.Object,
    effective_map: dict[str, str],
    direction: str,
    mapping_profile: dict,
    utility_bones: set[str],
    target_daz_arm_name: str | None = None,
) -> list[str]:
    """
    Переименовывает основные кости скелета согласно effective_map, удаляет лишние
    twist/corrective/utility кости и дубли (.001+ прикрепленных фигур DAZ) с переподключением детей,
    для ToModKit гарантирует корень 'root', а для ToDaz / GenesisToGenesis сохраняет корень DAZ 'hip'.
    """
    unmapped_bones: list[str] = []
    valid_targets = set(effective_map.values())
    is_daz_target = direction in ("ToDaz", "GenesisToGenesis")

    # 1. Имя объекта арматуры
    if is_daz_target:
        daz_arm_name = target_daz_arm_name or mapping_profile.get("coordinateSystem", {}).get("daz", {}).get("armatureName", "Genesis8Female")
        armature_obj.name = daz_arm_name
        armature_obj.data.name = daz_arm_name
    else:
        armature_obj.name = "root"
        armature_obj.data.name = "root"

    activate_object(armature_obj)
    bpy.ops.object.mode_set(mode="EDIT")
    edit_bones = armature_obj.data.edit_bones

    # Для ToModKit: создаем/проверяем корневую кость 'root' в (0, 0, 0)
    if not is_daz_target:
        root_eb = edit_bones.get("root")
        if root_eb is None:
            root_eb = edit_bones.new("root")
            root_eb.head = Vector((0.0, 0.0, 0.0))
            root_eb.tail = Vector((0.0, 0.0, 10.0))
            root_eb.use_deform = False
        else:
            root_eb.head = Vector((0.0, 0.0, 0.0))
            if (root_eb.tail - root_eb.head).length < 1e-4:
                root_eb.tail = Vector((0.0, 0.0, 10.0))

    # Находим уникальные прямые переименования (где target еще не занят другой костью)
    direct_map = (
        effective_map
        if direction == "GenesisToGenesis"
        else (
            mapping_profile.get("toDaz", {}).get("directBoneMap", {})
            if direction == "ToDaz"
            else mapping_profile.get("toModKit", {}).get("directBoneMap", {})
        )
    )

    # Сначала переименовываем прямые пары 1:1
    for src_name, dst_name in direct_map.items():
        if src_name == dst_name:
            continue
        if effective_map.get(src_name) != dst_name:
            continue
        eb = edit_bones.get(src_name)
        if eb is not None and edit_bones.get(dst_name) is None:
            eb.name = dst_name

    # Удаляем лишние/слитые кости и суффиксные дубликаты (.001+), переводя детей на целевую кость
    bones_snapshot = [eb.name for eb in edit_bones]
    for b_name in bones_snapshot:
        if not is_daz_target and b_name == "root":
            continue
        eb = edit_bones.get(b_name)
        if eb is None:
            continue

        base_name = strip_blender_suffix(b_name)
        is_suffix_dup = (base_name != b_name)

        if b_name in valid_targets and not is_suffix_dup:
            continue

        if b_name in utility_bones or base_name in utility_bones:
            parent_eb = eb.parent
            for child in list(eb.children):
                child.parent = parent_eb
            edit_bones.remove(eb)
            continue

        target_name = resolve_mapped_target(b_name, effective_map, valid_targets)
        if target_name and target_name != b_name:
            target_eb = edit_bones.get(target_name)
            if target_eb is None:
                eb.name = target_name
            else:
                for child in list(eb.children):
                    if child != target_eb:
                        child.parent = target_eb
                edit_bones.remove(eb)
        else:
            unmapped_bones.append(b_name)

    # Привязываем верхние корневые кости к 'root' (для ToModKit) или освобождаем hip (для ToDaz / GenesisToGenesis)
    if not is_daz_target:
        root_eb = edit_bones.get("root")
        pelvis_eb = edit_bones.get("pelvis") or edit_bones.get("hip")
        if root_eb is not None:
            for eb in list(edit_bones):
                if eb.name != "root" and eb.parent is None:
                    eb.parent = root_eb
            if pelvis_eb is not None and pelvis_eb.parent != root_eb:
                pelvis_eb.parent = root_eb
    else:
        root_eb = edit_bones.get("root")
        if root_eb is not None:
            for child in list(root_eb.children):
                child.parent = None
            edit_bones.remove(root_eb)
        hip_eb = edit_bones.get("hip") or edit_bones.get("pelvis")
        if hip_eb is not None and hip_eb.parent is not None:
            hip_eb.parent = None

    bpy.ops.object.mode_set(mode="OBJECT")
    return sorted(set(unmapped_bones))


# ---------------------------------------------------------------------------
# Авто-посадка одежды и перенос весов с референсного меша Zoi (ZoiFemale / ZoiMale)
# ---------------------------------------------------------------------------

def pick_zoi_reference_body(manifest: dict) -> Path | None:
    ref_cfg = manifest.get("referenceMeshes", {})
    cur_skel = str(manifest.get("currentSkeleton", ""))
    prompt = str(manifest.get("aiDirectives", {}).get("userPrompt", "")).lower()

    is_male = "male" in cur_skel.lower() and "female" not in cur_skel.lower()
    if "male" in prompt and "female" not in prompt:
        is_male = True

    candidate_str = ref_cfg.get("zoiMaleBodyFbxPath" if is_male else "zoiFemaleBodyFbxPath", "")
    if candidate_str and Path(candidate_str).exists():
        return Path(candidate_str)

    # Fallback на женское тело, если мужское не найдено
    fallback_str = ref_cfg.get("zoiFemaleBodyFbxPath", "")
    if fallback_str and Path(fallback_str).exists():
        return Path(fallback_str)

    return None


def autofit_clothing_to_zoi_reference(
    clothing_meshes: list[bpy.types.Object],
    target_armature: bpy.types.Object | None,
    ref_body_fbx: Path,
    mapping_profile: dict,
    max_influences: int,
    preserve_custom_proportions: bool = False,
) -> None:
    """
    Импортирует эталонный меш тела Zoi, подгоняет масштаб/посадку одежды по высоте,
    при необходимости переносит чистые веса (Data Transfer) и удаляет временный эталон.
    """
    log(f"Авто-посадка одежды по эталону Zoi: {ref_body_fbx}")
    ref_imported = import_fbx_blender(ref_body_fbx, use_anim=False)
    ref_meshes = get_meshes(ref_imported)
    ref_armatures = get_armatures(ref_imported)

    if not ref_meshes:
        log("Предупреждение: в эталонном FBX Zoi не найдено мешей. Очистка временных объектов.")
        for obj in ref_imported:
            bpy.data.objects.remove(obj, do_unlink=True)
        return

    ensure_centimeter_scale(ref_imported)
    ref_body = max(ref_meshes, key=lambda m: len(m.data.vertices))

    coord_cfg = mapping_profile.get("coordinateSystem", {})
    scale_factor = float(coord_cfg.get("uniformHeightScaleToModKit", 0.944))
    pelvis_scale = float(coord_cfg.get("pelvisHeightScaleToModKit", 0.8935))
    if preserve_custom_proportions:
        log("PreserveCustomProportions=True: нормализация роста (0.944) пропущена для сохранения авторских пропорций.")
    elif abs(scale_factor - 1.0) > 5e-3 and clothing_meshes:
        log(
            f"Применен базовый масштаб меша {scale_factor:.4f} (по высоте головы; "
            f"для таза/root motion ориентир ~{pelvis_scale:.4f}, сверьте посадку с {ref_body_fbx.name})."
        )
        if target_armature is not None:
            target_armature.scale = target_armature.scale * scale_factor
            apply_object_transforms(target_armature, location=False, rotation=False, scale=True)
        for m in clothing_meshes:
            if m.parent != target_armature:
                m.scale = m.scale * scale_factor
            apply_object_transforms(m, location=False, rotation=False, scale=True)

    # Если у целевой одежды отсутствуют веса (например, статичный меш одежды без рига) — переносим Data Transfer
    for cloth in clothing_meshes:
        if len(cloth.vertex_groups) == 0 and len(ref_body.vertex_groups) > 0:
            log(f"Перенос весов (DATA_TRANSFER) с эталона Zoi на одежду {cloth.name}...")
            activate_object(cloth)
            dt_mod = cloth.modifiers.new(name="ZoiWeightTransfer", type="DATA_TRANSFER")
            dt_mod.object = ref_body
            dt_mod.use_vert_data = True
            dt_mod.data_types_verts = {"VGROUP_WEIGHTS"}
            dt_mod.vert_mapping = "POLYINTERP_NEAREST"
            bpy.ops.object.datalayout_transfer(modifier=dt_mod.name)
            bpy.ops.object.modifier_apply(modifier=dt_mod.name)

            bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=max(1, max_influences))
            bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)

    # Если у эталона есть скелет Zoi, перепривязываем недостающие кости/модификатор к эталонному скелету при отсутствии target_armature
    if target_armature is None and ref_armatures:
        kept_armature = ref_armatures[0]
        kept_armature.name = "root"
        kept_armature.data.name = "root"
        for cloth in clothing_meshes:
            cloth.parent = kept_armature
            if not any(m.type == "ARMATURE" for m in cloth.modifiers):
                arm_mod = cloth.modifiers.new(name="Armature", type="ARMATURE")
                arm_mod.object = kept_armature
        ref_imported = [obj for obj in ref_imported if obj != kept_armature]

    # Удаляем временные объекты эталонного тела
    for obj in ref_imported:
        if obj.name in bpy.data.objects:
            bpy.data.objects.remove(obj, do_unlink=True)


# ---------------------------------------------------------------------------
# Статичные объекты (StaticProp): нормали, UV1 Lightmap, коллизия UCX_ и Decimate
# ---------------------------------------------------------------------------

def process_static_prop_geometry(meshes: list[bpy.types.Object], user_prompt: str) -> None:
    prompt_lower = user_prompt.lower()
    want_decimate = any(k in prompt_lower for k in ("decimate", "уменьши полигон", "лоупол", "lowpoly", "оптимиз"))
    decimate_ratio = 0.7 if "30%" in prompt_lower else 0.5

    for mesh_obj in list(meshes):
        if mesh_obj.name.startswith("UCX_"):
            continue

        activate_object(mesh_obj)

        # 1. Выворачивание нормалей наружу (Recalculate Outside)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.normals_make_consistent(inside=False)
        bpy.ops.object.mode_set(mode="OBJECT")

        # 2. Опциональный Decimate при превышении бюджета или по запросу пользователя
        poly_count = len(mesh_obj.data.polygons)
        if (want_decimate or poly_count > 50000) and poly_count > 1500:
            ratio = decimate_ratio if want_decimate else min(0.5, 25000.0 / poly_count)
            dec = mesh_obj.modifiers.new(name="HubDecimate", type="DECIMATE")
            dec.ratio = max(0.15, min(0.95, ratio))
            bpy.ops.object.modifier_apply(modifier=dec.name)
            log(f"Decimate на {mesh_obj.name}: {poly_count} -> {len(mesh_obj.data.polygons)} полигонов.")

        # 3. Проверка и генерация UV1 (Lightmap UV в пределах [0..1] без перекрытий)
        uv_layers = mesh_obj.data.uv_layers
        if len(uv_layers) == 0:
            uv_layers.new(name="UVMap")
        if len(uv_layers) < 2:
            uv1 = uv_layers.new(name="UV1_Lightmap")
            uv_layers.active = uv1
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.select_all(action="SELECT")
            try:
                bpy.ops.uv.lightmap_pack(PREF_CONTEXT="ALL_FACES", PREF_PACK_IN_ONE=True, PREF_BOX_DIV=12, PREF_MARGIN_DIV=0.1)
            except Exception:
                bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02)
            bpy.ops.object.mode_set(mode="OBJECT")
            uv_layers.active_index = 0
            log(f"Сгенерирована карта UV1_Lightmap для {mesh_obj.name}.")

        # 4. Генерация упрощенной выпуклой коллизии UCX_<MeshName>
        ucx_name = f"UCX_{mesh_obj.name}"
        if bpy.data.objects.get(ucx_name) is None:
            bm = bmesh.new()
            bm.from_mesh(mesh_obj.data)
            res = bmesh.ops.convex_hull(bm, input=bm.verts)
            # Удаляем внутреннюю геометрию, не вошедшую в выпуклую оболочку
            geom_hull = set(res.get("geom", []))
            for v in list(bm.verts):
                if v not in geom_hull:
                    bm.verts.remove(v)
            ucx_mesh = bpy.data.meshes.new(ucx_name)
            bm.to_mesh(ucx_mesh)
            bm.free()

            ucx_obj = bpy.data.objects.new(ucx_name, ucx_mesh)
            ucx_obj.matrix_world = mesh_obj.matrix_world.copy()
            bpy.context.collection.objects.link(ucx_obj)
            ucx_obj.data.materials.clear()
            log(f"Создан меш коллизии UE5: {ucx_name} ({len(ucx_mesh.polygons)} граней).")


# ---------------------------------------------------------------------------
# Сверка роста Zoi (165-175 см), углов A-позы, смещения каблука и дескриптор мода
# ---------------------------------------------------------------------------

ZOI_HEIGHT_MIN_CM = 165.0
ZOI_HEIGHT_MAX_CM = 175.0
ZOI_REF_UPPER_ARM_DOWN_DEG = -49.97
ZOI_REF_ELBOW_BEND_DEG = 35.92
ZOI_REF_THIGH_SPLAY_DEG = 2.50
ZOI_TOL_UPPER_ARM_DEG = 6.0
ZOI_TOL_ELBOW_DEG = 8.0
ZOI_TOL_THIGH_DEG = 4.0


def strip_ucx_collision_meshes(meshes: list[bpy.types.Object]) -> list[str]:
    removed: list[str] = []
    for obj in list(meshes):
        if obj.name.startswith("UCX_"):
            removed.append(obj.name)
            bpy.data.objects.remove(obj, do_unlink=True)
    if removed:
        log(f"Обратный разбор: удалены служебные меши коллизий UCX ({len(removed)} шт.).")
    return removed


def _vec_angle_deg(v1: Vector, v2: Vector) -> float | None:
    if v1.length < 1e-5 or v2.length < 1e-5:
        return None
    dot_val = max(-1.0, min(1.0, v1.normalized().dot(v2.normalized())))
    return math.degrees(math.acos(dot_val))


def _find_armature_bone_world(armature_obj: bpy.types.Object, names: tuple[str, ...]) -> Vector | None:
    for n in names:
        bone = armature_obj.data.bones.get(n)
        if bone is not None:
            return armature_obj.matrix_world @ bone.head_local
    return None


def measure_zoi_posture_and_heel(
    armature_obj: bpy.types.Object | None,
    meshes: list[bpy.types.Object],
    heel_offset_cm: float = 0.0,
) -> dict:
    """
    Измеряет габаритный рост (см), углы A-позы (плечи/локти/бёдра) в Z-Up и нижнюю точку MinZ (см)
    для сверки с эталоном inZOI Zoi (165-175 см, плечи -49.97°, локти +35.92°, бёдра +2.50°).
    """
    visible_meshes = [m for m in meshes if not m.name.startswith("UCX_")]
    min_z = None
    max_z = None
    for m in visible_meshes:
        bbox = [m.matrix_world @ Vector(c) for c in m.bound_box]
        if not bbox:
            continue
        cur_min = min(v.z for v in bbox)
        cur_max = max(v.z for v in bbox)
        min_z = cur_min if min_z is None else min(min_z, cur_min)
        max_z = cur_max if max_z is None else max(max_z, cur_max)

    if min_z is None or max_z is None:
        if armature_obj is not None and armature_obj.data.bones:
            pts = [armature_obj.matrix_world @ b.head_local for b in armature_obj.data.bones]
            pts.extend([armature_obj.matrix_world @ b.tail_local for b in armature_obj.data.bones])
            min_z = min(p.z for p in pts)
            max_z = max(p.z for p in pts)
        else:
            min_z = 0.0
            max_z = 0.0

    total_height_cm = round(max(0.0, max_z - min_z), 3)
    min_z_cm = round(min_z, 3)

    pelvis_head_cm = None
    skel_head_cm = None
    upper_arm_deg = None
    elbow_deg = None
    thigh_splay_deg = None

    if armature_obj is not None:
        pelvis_pt = _find_armature_bone_world(armature_obj, ("pelvis", "hip"))
        head_pt = _find_armature_bone_world(armature_obj, ("head",))
        if pelvis_pt is not None:
            pelvis_head_cm = round(pelvis_pt.z, 3)
        if head_pt is not None:
            skel_head_cm = round(head_pt.z, 3)

        # Плечи и локти
        ul = _find_armature_bone_world(armature_obj, ("upperarm_l", "l_upperarm", "lShldrBend", "lShldr"))
        fl = _find_armature_bone_world(armature_obj, ("lowerarm_l", "l_forearm", "lForearmBend", "lForeArm"))
        hl = _find_armature_bone_world(armature_obj, ("hand_l", "l_hand", "lHand"))
        ur = _find_armature_bone_world(armature_obj, ("upperarm_r", "r_upperarm", "rShldrBend", "rShldr"))
        fr = _find_armature_bone_world(armature_obj, ("lowerarm_r", "r_forearm", "rForearmBend", "rForeArm"))
        hr = _find_armature_bone_world(armature_obj, ("hand_r", "r_hand", "rHand"))

        arm_angles: list[float] = []
        elbow_angles: list[float] = []
        for u_pt, f_pt, h_pt in ((ul, fl, hl), (ur, fr, hr)):
            if u_pt is not None and f_pt is not None:
                v_arm = f_pt - u_pt
                horiz_len = math.hypot(v_arm.x, v_arm.y)
                if horiz_len > 1e-4 or abs(v_arm.z) > 1e-4:
                    arm_angles.append(math.degrees(math.atan2(v_arm.z, max(horiz_len, 1e-5))))
                if h_pt is not None:
                    v_fore = h_pt - f_pt
                    bend = _vec_angle_deg(v_arm, v_fore)
                    if bend is not None:
                        elbow_angles.append(bend)

        if arm_angles:
            upper_arm_deg = round(sum(arm_angles) / len(arm_angles), 2)
        if elbow_angles:
            elbow_deg = round(sum(elbow_angles) / len(elbow_angles), 2)

        # Бёдра (отвод наружу от вертикали -Z)
        tl = _find_armature_bone_world(armature_obj, ("thigh_l", "l_thigh", "lThighBend", "lThigh"))
        cl = _find_armature_bone_world(armature_obj, ("calf_l", "l_shin", "lShin"))
        tr = _find_armature_bone_world(armature_obj, ("thigh_r", "r_thigh", "rThighBend", "rThigh"))
        cr = _find_armature_bone_world(armature_obj, ("calf_r", "r_shin", "rShin"))

        splay_angles: list[float] = []
        for t_pt, c_pt in ((tl, cl), (tr, cr)):
            if t_pt is not None and c_pt is not None:
                v_leg = c_pt - t_pt
                if abs(v_leg.z) > 1e-4:
                    splay_angles.append(math.degrees(math.atan2(abs(v_leg.x), abs(v_leg.z))))
        if splay_angles:
            thigh_splay_deg = round(sum(splay_angles) / len(splay_angles), 2)

    deviations: dict[str, float] = {}
    pose_ok = True
    if upper_arm_deg is not None:
        dev_arm = round(upper_arm_deg - ZOI_REF_UPPER_ARM_DOWN_DEG, 2)
        deviations["upperArmDownDeg"] = dev_arm
        if abs(dev_arm) > ZOI_TOL_UPPER_ARM_DEG:
            pose_ok = False
    if elbow_deg is not None:
        dev_elbow = round(elbow_deg - ZOI_REF_ELBOW_BEND_DEG, 2)
        deviations["elbowForwardBendDeg"] = dev_elbow
        if abs(dev_elbow) > ZOI_TOL_ELBOW_DEG:
            pose_ok = False
    if thigh_splay_deg is not None:
        dev_thigh = round(thigh_splay_deg - ZOI_REF_THIGH_SPLAY_DEG, 2)
        deviations["thighOutwardSplayDeg"] = dev_thigh
        if abs(dev_thigh) > ZOI_TOL_THIGH_DEG:
            pose_ok = False

    height_ok = (ZOI_HEIGHT_MIN_CM <= total_height_cm <= ZOI_HEIGHT_MAX_CM) if total_height_cm > 1.0 else False
    grounded_at_zero = abs(min_z_cm - heel_offset_cm) <= 1.0 or abs(min_z_cm) <= 1.0

    return {
        "totalHeightCm": total_height_cm,
        "expectedHeightMinCm": ZOI_HEIGHT_MIN_CM,
        "expectedHeightMaxCm": ZOI_HEIGHT_MAX_CM,
        "heightWithinZoiRange": height_ok,
        "skeletonHeadHeightCm": skel_head_cm,
        "pelvisHeightCm": pelvis_head_cm,
        "upperArmDownDeg": upper_arm_deg,
        "elbowForwardBendDeg": elbow_deg,
        "thighOutwardSplayDeg": thigh_splay_deg,
        "aPoseDeviationsDeg": deviations,
        "aPoseMatchesZoi": pose_ok,
        "minZCm": min_z_cm,
        "heelOffsetCm": round(float(heel_offset_cm), 3),
        "groundedAtZero": grounded_at_zero,
    }


def apply_heel_offset_grounding(
    armature_obj: bpy.types.Object | None,
    meshes: list[bpy.types.Object],
    heel_offset_cm: float,
    auto_ground: bool = False,
) -> float:
    """
    Применяет выравнивание по полу/каблуку (heelOffsetCm) с сохранением корневой кости root в (0,0,0):
    - при auto_ground выравнивает нижнюю границу мешей к Z=0 (или Z=heel_offset_cm для обуви без рига);
    - при heel_offset_cm != 0 у скелетного персонажа поднимает таз/меши без смещения 'root'.
    """
    visible_meshes = [m for m in meshes if not m.name.startswith("UCX_")]
    if not visible_meshes:
        return 0.0

    cur_min_z = min(
        min((m.matrix_world @ Vector(c)).z for c in m.bound_box)
        for m in visible_meshes
    )

    shift_z = 0.0
    if auto_ground:
        target_floor = float(heel_offset_cm) if armature_obj is None else 0.0
        shift_z = target_floor - cur_min_z
    elif abs(heel_offset_cm) > 1e-4 and armature_obj is not None:
        shift_z = float(heel_offset_cm)

    if abs(shift_z) <= 1e-4:
        return 0.0

    if armature_obj is None:
        for m in visible_meshes:
            m.location.z += shift_z
            apply_object_transforms(m, location=True, rotation=False, scale=False)
        log(f"Grounding / HeelOffset (Static/Mesh): сдвиг Z={shift_z:+.2f} см (MinZ {cur_min_z:.2f} -> {cur_min_z + shift_z:.2f}).")
        return round(shift_z, 3)

    # Для скелета оставляем root в (0,0,0), смещая меши и тазовую цепочку (pelvis/hip) в Edit Mode
    activate_object(armature_obj)
    bpy.ops.object.mode_set(mode="EDIT")
    root_eb = armature_obj.data.edit_bones.get("root")
    for eb in armature_obj.data.edit_bones:
        if eb.name == "root":
            eb.head = Vector((0.0, 0.0, 0.0))
            if (eb.tail - eb.head).length < 1e-4:
                eb.tail = Vector((0.0, 0.0, 10.0))
            continue
        eb.head.z += shift_z
        eb.tail.z += shift_z
    bpy.ops.object.mode_set(mode="OBJECT")

    for m in visible_meshes:
        m.location.z += shift_z
        apply_object_transforms(m, location=True, rotation=False, scale=False)

    log(f"HeelOffset / Grounding (Skeleton): сдвиг +{shift_z:.2f} см при фиксированном root=(0,0,0).")
    return round(shift_z, 3)


def build_mod_descriptor_payload(
    manifest: dict,
    posture_metrics: dict,
    material_slots: list[str],
    meshes: list[bpy.types.Object],
    fbx_path: Path,
) -> dict:
    clean_name = re.sub(r"[^A-Za-z0-9_\-]+", "_", str(manifest.get("assetName", "ModKit_Asset")).strip()) or "ModKit_Asset"
    ucx_names = sorted({m.name for m in meshes if m.name.startswith("UCX_")})
    return {
        "schemaVersion": "1.0",
        "modId": f"hub_{clean_name.lower()}",
        "displayName": str(manifest.get("assetName", clean_name)),
        "cleanAssetName": clean_name,
        "assetType": str(manifest.get("assetType", "Clothing")),
        "targetSkeleton": str(manifest.get("targetSkeleton", "InzoiBase")),
        "entryFbx": fbx_path.name,
        "texturesDir": "Textures",
        "coordinateSystem": {
            "upAxis": "+Z",
            "forwardAxis": "+X",
            "unitScaleCm": 1.0,
            "normalFormat": "DirectX",
        },
        "zoiSpec": posture_metrics,
        "materialSlots": material_slots,
        "ucxCollisionMeshes": ucx_names,
    }


# ---------------------------------------------------------------------------
# Нормализация слотов материалов (ModKit требует латиницу без пробелов)
# ---------------------------------------------------------------------------

def sanitize_material_slots(meshes: list[bpy.types.Object]) -> list[str]:
    collected_slots: list[str] = []
    for mesh_obj in meshes:
        if mesh_obj.name.startswith("UCX_"):
            continue
        for slot in mesh_obj.material_slots:
            mat = slot.material
            if mat is None:
                continue
            clean = re.sub(r"[^A-Za-z0-9_]+", "_", mat.name.strip()).strip("_")
            if not clean:
                clean = "Material_Main"
            if not clean.startswith("MI_"):
                clean = f"MI_{clean}"
            if mat.name != clean:
                mat.name = clean
            if clean not in collected_slots:
                collected_slots.append(clean)
    return collected_slots


def extract_and_save_material_specs(job_dir: Path, meshes: list[bpy.types.Object]) -> str:
    """
    Собирает параметры Principled BSDF для каждого слота материалов и сохраняет materials_spec.json,
    чтобы Unreal Engine 5 и Unity могли автоматически собрать PBR-материалы без ручной настройки.
    """
    specs: list[dict] = []
    seen: set[str] = set()

    def _safe_float(node, name: str, default: float) -> float:
        sock = node.inputs.get(name) if node else None
        if sock is None:
            return default
        try:
            return round(float(sock.default_value), 4)
        except Exception:
            return default

    def _safe_rgba(node, name: str, default: list[float]) -> list[float]:
        sock = node.inputs.get(name) if node else None
        if sock is None:
            return default
        try:
            val = list(sock.default_value)
            return [round(float(x), 4) for x in val[:4]]
        except Exception:
            return default

    for mesh_obj in meshes:
        if mesh_obj.name.startswith("UCX_"):
            continue
        for slot in mesh_obj.material_slots:
            mat = slot.material
            if mat is None or mat.name in seen:
                continue
            seen.add(mat.name)

            bsdf = None
            if getattr(mat, "use_nodes", False) and mat.node_tree:
                for n in mat.node_tree.nodes:
                    if n.type == "BSDF_PRINCIPLED":
                        bsdf = n
                        break

            alpha_val = _safe_float(bsdf, "Alpha", 1.0)
            alpha_linked = bool(bsdf and bsdf.inputs.get("Alpha") and bsdf.inputs["Alpha"].is_linked)
            lower_name = mat.name.lower()
            alpha_mode = "OPAQUE"
            if alpha_linked or alpha_val < 0.99 or any(k in lower_name for k in ("hair", "lash", "brow", "glass", "cornea", "lace", "transparent")):
                alpha_mode = "BLEND" if any(k in lower_name for k in ("glass", "cornea", "water")) else "MASK"

            em_strength = _safe_float(bsdf, "Emission Strength", 0.0)
            if em_strength == 0.0 and bsdf and bsdf.inputs.get("Emission") is not None:
                # Blender 3.x compatibility fallback
                em_rgba = _safe_rgba(bsdf, "Emission", [0.0, 0.0, 0.0, 1.0])
                if any(c > 0.01 for c in em_rgba[:3]):
                    em_strength = 1.0
            else:
                em_rgba = _safe_rgba(bsdf, "Emission Color", [0.0, 0.0, 0.0, 1.0])

            specs.append({
                "name": mat.name,
                "baseColor": _safe_rgba(bsdf, "Base Color", [0.8, 0.8, 0.8, 1.0]),
                "metallic": _safe_float(bsdf, "Metallic", 0.0),
                "roughness": _safe_float(bsdf, "Roughness", 0.5),
                "specular": _safe_float(bsdf, "Specular IOR Level", _safe_float(bsdf, "Specular", 0.5)),
                "emissionColor": em_rgba,
                "emissionStrength": em_strength,
                "alpha": alpha_val,
                "alphaMode": alpha_mode,
            })

    if not specs:
        return ""

    spec_path = job_dir / "materials_spec.json"
    save_json(spec_path, {"materials": specs})
    log(f"Сохранена спецификация материалов ({len(specs)} шт.): {spec_path.name}")
    return str(spec_path)


# ---------------------------------------------------------------------------
# Рендер 2–3 превью-скриншотов для VLM-инспектора (LocalAiService)
# ---------------------------------------------------------------------------

def render_vlm_previews(job_dir: Path, meshes: list[bpy.types.Object]) -> list[str]:
    if not meshes:
        return []

    previews_dir = job_dir / "Previews"
    previews_dir.mkdir(parents=True, exist_ok=True)

    # Скрываем UCX_-коллизии при рендере превью
    hidden_ucx = []
    visible_meshes = []
    for m in meshes:
        if m.name.startswith("UCX_"):
            hidden_ucx.append((m, m.hide_render))
            m.hide_render = True
        else:
            visible_meshes.append(m)

    if not visible_meshes:
        visible_meshes = meshes

    # Вычисляем общий bounding box сцены
    all_pts = []
    for m in visible_meshes:
        all_pts.extend([m.matrix_world @ Vector(c) for c in m.bound_box])

    min_v = Vector((min(p.x for p in all_pts), min(p.y for p in all_pts), min(p.z for p in all_pts)))
    max_v = Vector((max(p.x for p in all_pts), max(p.y for p in all_pts), max(p.z for p in all_pts)))
    center = (min_v + max_v) * 0.5
    radius = max((max_v - min_v).length * 0.5, 25.0)
    dist = radius * 2.15

    scene = bpy.context.scene
    # Выбираем доступный рендерер (Workbench идеален и стабилен в --background без проблем с VRAM)
    if "BLENDER_WORKBENCH" in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items.keys():
        scene.render.engine = "BLENDER_WORKBENCH"
    else:
        scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items.keys() else "BLENDER_EEVEE"

    scene.render.resolution_x = 896
    scene.render.resolution_y = 896
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"

    # Настройка базового освещения и камеры
    cam_data = bpy.data.cameras.new("HubVlmCamera")
    cam_data.clip_start = 0.5
    cam_data.clip_end = max(5000.0, dist * 10.0)
    cam_obj = bpy.data.objects.new("HubVlmCamera", cam_data)
    bpy.context.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    light_data = bpy.data.lights.new("HubVlmKeyLight", type="SUN")
    light_data.energy = 2.5
    light_obj = bpy.data.objects.new("HubVlmKeyLight", light_data)
    light_obj.rotation_euler = Euler((math.radians(55.0), 0.0, math.radians(-35.0)), "XYZ")
    bpy.context.collection.objects.link(light_obj)

    view_angles = [
        ("preview_front.png", Vector((0.0, -dist, radius * 0.15))),
        ("preview_34.png", Vector((dist * 0.65, -dist * 0.75, radius * 0.35))),
        ("preview_back.png", Vector((0.0, dist, radius * 0.15))),
    ]

    rendered_paths: list[str] = []
    for filename, offset in view_angles:
        cam_pos = center + offset
        cam_obj.location = cam_pos
        direction_vec = (center - cam_pos).normalized()
        cam_obj.rotation_euler = direction_vec.to_track_quat("-Z", "Y").to_euler()

        out_path = previews_dir / filename
        scene.render.filepath = str(out_path)
        try:
            bpy.ops.render.render(write_still=True)
            if out_path.exists():
                rendered_paths.append(str(out_path))
        except Exception as exc:
            log(f"Предупреждение при рендере превью {filename}: {exc}")

    # Удаляем служебную камеру и свет, возвращаем видимость UCX
    bpy.data.objects.remove(cam_obj, do_unlink=True)
    bpy.data.objects.remove(light_obj, do_unlink=True)
    for m, prev in hidden_ucx:
        m.hide_render = prev

    log(f"Создано VLM-превью: {len(rendered_paths)} шт.")
    return rendered_paths


# ---------------------------------------------------------------------------
# Основной конвейер обработки manifest.json
# ---------------------------------------------------------------------------

def main() -> int:
    manifest_path = get_manifest_path()
    manifest = load_json(manifest_path)

    job_dir = manifest_path.parent
    operation = os.environ.get("HUB_OPERATION", "import_and_process").strip()
    mode = os.environ.get("HUB_MODE", "Auto").strip()
    direction = str(manifest.get("direction", "ToModKit"))
    asset_type = str(manifest.get("assetType", "Clothing"))
    rigging_opts = manifest.get("riggingOptions", {})
    max_influences = int(rigging_opts.get("maxBoneInfluencesPerVertex", 4))
    target_fps = int(rigging_opts.get("targetAnimationFps", 30))

    bone_mapping_path = Path(manifest.get("boneMappingPath", ""))
    if not bone_mapping_path.exists():
        bone_mapping_path = Path(__file__).resolve().parent.parent / "bone_mapping.json"
    if not bone_mapping_path.exists():
        raise FileNotFoundError(f"Файл bone_mapping.json не найден: {bone_mapping_path}")

    mapping_doc = load_json(bone_mapping_path)

    fbx_path = Path(manifest["fbxFilePath"])
    if not fbx_path.exists():
        if operation == "export" and mode == "Manual":
            log(f"Режим Manual Export: исходный FBX еще не создан ({fbx_path}). Открыта пустая сцена.")
            return 0
        raise FileNotFoundError(f"Рабочий FBX не найден: {fbx_path}")

    clear_scene()
    imported = import_fbx_blender(fbx_path, use_anim=(asset_type == "Animation"))
    ensure_centimeter_scale(imported)

    armatures = get_armatures()
    meshes = get_meshes()
    primary_armature = armatures[0] if armatures else None

    mapping_profile, profile_key = resolve_active_mapping_profile(mapping_doc, manifest, direction, primary_armature)
    log(f"Активный профиль маппинга: {profile_key} ({direction}).")

    # В GUI Manual-режиме загружаем сцену и выходим, не закрывая окно Blender
    if mode == "Manual" and not bpy.app.background:
        if asset_type in ("Clothing", "Hair") and direction != "ToDaz":
            ref_body = pick_zoi_reference_body(manifest)
            if ref_body is not None:
                ref_objs = import_fbx_blender(ref_body, use_anim=False)
                for obj in ref_objs:
                    obj.display_type = "WIRE"
                    obj.hide_select = True
        log(f"Manual режим: сцена загружена. После правки экспортируйте FBX в {fbx_path}.")
        return 0

    target_skeleton = str(manifest.get("targetSkeleton", "InzoiBase"))
    target_gen_key = normalize_genesis_profile_key(target_skeleton)
    is_cross_gen = is_genesis_skeleton_key(profile_key) and target_gen_key is not None and target_gen_key in mapping_doc.get("profiles", {})
    export_morphs = bool(rigging_opts.get("exportMorphs", False))
    preserve_custom_proportions = bool(rigging_opts.get("preserveCustomProportions", False))
    heel_offset_cm = float(rigging_opts.get("heelOffsetCm", manifest.get("heelOffsetCm", 0.0)) or 0.0)
    auto_ground = bool(rigging_opts.get("autoGroundFloor", False))
    is_unpack_op = (operation == "unpack_modkit")

    # Применяем отложенные модификаторы перед обработкой геометрии и весов (кроме случаев сохранения Shape Keys)
    if not export_morphs:
        for m in meshes:
            apply_all_mesh_modifiers_except_armature(m)

    # При обратном разборе из ModKit (unpack_modkit или ToDaz с UCX) убираем коллизии UCX_*
    if (is_unpack_op or direction == "ToDaz") and not bool(rigging_opts.get("keepUcxCollisions", False)):
        strip_ucx_collision_meshes(meshes)
        meshes = get_meshes()

    # 1. Выравниваем сцену в Z-Up для всех промежуточных операций (поза, рост, каблук, перенос весов)
    # Финальный разворот Z-Up -> Y-Up (ToDaz) выполняется строго перед экспортом DAZ FBX.
    align_coordinate_axes("ToModKit", primary_armature, meshes, mapping_profile)

    # 2. Обработка StaticProp vs Skeletal (Clothing / Hair / Character / Animation / Genesis <-> Genesis)
    if asset_type == "StaticProp":
        if not is_unpack_op and direction != "ToDaz":
            process_static_prop_geometry(meshes, str(manifest.get("aiDirectives", {}).get("userPrompt", "")))
        manifest["unmappedBones"] = []
    elif is_cross_gen:
        target_gen_profile = mapping_doc["profiles"][target_gen_key]
        if primary_armature is not None:
            apply_a_pose_correction(
                primary_armature,
                meshes,
                mapping_profile,
                "GenesisToGenesis",
                asset_type,
                target_profile=target_gen_profile,
            )

        effective_map = get_cross_genesis_bone_map(
            mapping_profile,
            target_gen_profile,
            rigging_opts,
            same_profile=(profile_key == target_gen_key),
        )
        utility_bones = set(mapping_profile.get("toDaz", {}).get("nonDeformingUtilityBones", []))

        unmapped_all: set[str] = set()
        for m in meshes:
            unmapped_mesh = merge_vertex_groups_on_mesh(m, effective_map, utility_bones, max(max_influences, 8))
            unmapped_all.update(unmapped_mesh)

        if primary_armature is not None:
            unmapped_arm = remap_armature_bones(
                primary_armature,
                effective_map,
                "GenesisToGenesis",
                target_gen_profile,
                utility_bones,
                target_daz_arm_name=target_gen_key,
            )
            unmapped_all.update(unmapped_arm)

        manifest["unmappedBones"] = sorted(unmapped_all)
    else:
        # Коррекция дельты T/A-позы из выбранного профиля (G1/G2/G3/G8/G9 <-> InzoiBase/UE5)
        if primary_armature is not None and not export_morphs:
            apply_a_pose_correction(primary_armature, meshes, mapping_profile, direction, asset_type)

        # Обратное масштабирование роста InzoiBase -> DAZ при обратном переносе (ToDaz)
        if direction == "ToDaz" and not preserve_custom_proportions:
            coord_cfg = mapping_profile.get("coordinateSystem", {})
            daz_scale = float(coord_cfg.get("uniformHeightScaleToDaz", 1.0593))
            if abs(daz_scale - 1.0) > 5e-3:
                log(f"Обратное масштабирование роста InzoiBase -> DAZ: {daz_scale:.4f}.")
                if primary_armature is not None:
                    primary_armature.scale = primary_armature.scale * daz_scale
                    apply_object_transforms(primary_armature, location=False, rotation=False, scale=True)
                for m in meshes:
                    if m.parent != primary_armature:
                        m.scale = m.scale * daz_scale
                    apply_object_transforms(m, location=False, rotation=False, scale=True)

        # Авто-посадка одежды по референсу Zoi (ToModKit и только для целевого скелета InzoiBase)
        if direction != "ToDaz" and target_skeleton == "InzoiBase" and asset_type in ("Clothing", "Hair"):
            ref_body = pick_zoi_reference_body(manifest)
            if ref_body is not None:
                autofit_clothing_to_zoi_reference(
                    meshes,
                    primary_armature,
                    ref_body,
                    mapping_profile,
                    max_influences,
                    preserve_custom_proportions=preserve_custom_proportions,
                )
                armatures = get_armatures()
                primary_armature = armatures[0] if armatures else None

        # Слияние весов и перестройка скелета по bone_mapping.json v3.0.0
        effective_map = get_effective_bone_map(mapping_profile, direction, rigging_opts, mapping_doc, target_skeleton)
        if bool(rigging_opts.get("exportAnatomicalMeshes", False)):
            append_anatomical_bone_fallbacks(effective_map, primary_armature, meshes, direction)
        utility_bones = (
            set(mapping_profile.get("toDaz", {}).get("nonDeformingUtilityBones", []))
            if direction == "ToDaz"
            else set()
        )

        unmapped_all: set[str] = set()
        for m in meshes:
            unmapped_mesh = merge_vertex_groups_on_mesh(m, effective_map, utility_bones, max_influences)
            unmapped_all.update(unmapped_mesh)

        if primary_armature is not None:
            if target_skeleton == "UnityHumanoid" and direction != "ToDaz":
                # Для Unity корневая кость Humanoid — Hips (без обертки root)
                unmapped_arm = remap_armature_bones(primary_armature, effective_map, "ToDaz", mapping_profile, utility_bones)
                primary_armature.name = str(manifest.get("assetName", "UnityCharacter") or "UnityCharacter")
            else:
                unmapped_arm = remap_armature_bones(primary_armature, effective_map, direction, mapping_profile, utility_bones)
            unmapped_all.update(unmapped_arm)

        manifest["unmappedBones"] = sorted(unmapped_all)

    # 2b. Смещение каблука (heelOffsetCm) / заземление пола и замер Zoi роста + углов A-позы (строго в Z-Up)
    ground_shift_cm = 0.0
    if abs(heel_offset_cm) > 1e-4 or auto_ground:
        ground_shift_cm = apply_heel_offset_grounding(primary_armature, meshes, heel_offset_cm, auto_ground=auto_ground)

    zoi_posture_metrics = measure_zoi_posture_and_heel(primary_armature, meshes, heel_offset_cm=heel_offset_cm)
    zoi_posture_metrics["groundShiftAppliedCm"] = ground_shift_cm
    manifest["zoiPostureMetrics"] = zoi_posture_metrics
    save_json(job_dir / "zoi_posture_metrics.json", zoi_posture_metrics)
    log(
        f"Zoi QA (Z-Up): height={zoi_posture_metrics['totalHeightCm']}cm "
        f"(ok={zoi_posture_metrics['heightWithinZoiRange']}), "
        f"aPoseOk={zoi_posture_metrics['aPoseMatchesZoi']}, "
        f"minZ={zoi_posture_metrics['minZCm']}cm, heel={heel_offset_cm}cm."
    )

    # 3. Анимация: ресемплинг FPS (30 fps) и удаление мешей для целевого Animation FBX
    if asset_type == "Animation":
        bpy.context.scene.render.fps = target_fps
        if direction != "ToDaz" and not is_cross_gen:
            for m in list(get_meshes()):
                bpy.data.objects.remove(m, do_unlink=True)
            meshes = []

    # 4. Санитизация слотов материалов и экспорт спецификации Principled BSDF (materials_spec.json)
    if direction == "ToDaz" or is_unpack_op:
        # При обратном переносе в Blender/DAZ не навязываем префикс MI_
        manifest["materialSlots"] = [
            s.material.name
            for m in meshes if not m.name.startswith("UCX_")
            for s in m.material_slots if s.material is not None
        ]
    else:
        manifest["materialSlots"] = sanitize_material_slots(meshes)
    manifest["materialSpecsPath"] = extract_and_save_material_specs(job_dir, meshes)

    # Сохраняем дескриптор мода для ModKit (при ToModKit)
    if direction != "ToDaz" and not is_cross_gen and target_skeleton == "InzoiBase":
        descriptor_payload = build_mod_descriptor_payload(manifest, zoi_posture_metrics, manifest["materialSlots"], meshes, fbx_path)
        descriptor_path = job_dir / "mod_descriptor.json"
        save_json(descriptor_path, descriptor_payload)
        manifest["modDescriptorPath"] = str(descriptor_path)

    # 5. Рендер 2–3 превью-скриншотов для VLM-инспектора (LocalAiService)
    if meshes:
        manifest["previewRenders"] = render_vlm_previews(job_dir, meshes)

    # 6. Финальный разворот осей (для ToDaz -> Y-Up) и экспорт FBX обратно в current.fbx
    is_anim = asset_type == "Animation"
    if direction == "ToDaz" or is_cross_gen:
        target_daz_prof = mapping_doc.get("profiles", {}).get(target_gen_key, mapping_profile) if target_gen_key else mapping_profile
        align_coordinate_axes("ToDaz", primary_armature, meshes, target_daz_prof)
        export_fbx_for_daz(fbx_path, export_anim=is_anim, use_selection=False)
    elif target_skeleton == "UnityHumanoid":
        export_fbx_for_unity(fbx_path, export_anim=is_anim, bake_anim=is_anim, use_selection=False, use_mesh_modifiers=False)
    else:
        export_fbx_for_ue5(fbx_path, export_anim=is_anim, bake_anim=is_anim, use_selection=False)

    # Сохраняем обновленный manifest.json
    save_json(manifest_path, manifest)
    log("Обработка в Blender завершена успешно.")
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except Exception as exc:
        print(f"[blender_worker FATAL] {exc}", file=sys.stderr, flush=True)
        sys.exit(1)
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