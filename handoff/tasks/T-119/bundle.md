# Пакет задачи T-119

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-119",
  "turn": "agent",
  "base": "a1c29a5",
  "round": 19,
  "bounces": 0,
  "updated": "2026-12-18T04:06:00-08:00",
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
      "status": "awaiting_windows_verify",
      "files": [
        "Scripts/UnityLiveBridge.cs"
      ],
      "requirements": "Без exec! Расширить import_fbx_humanoid маппингом костей из bone_mapping.json в HumanDescription, добавить 'import_animation_clip', 'create_prefab_from_selection' (коллайдер/LODGroup) и профили Alpha Clip/Double-Sided.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release, проверка отсутствия exec"
    },
    {
      "id": "T-119",
      "title": "C# Сквозной конвертер материалов и PBR-карт между 6 станциями",
      "status": "awaiting_windows_verify",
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
  "comment": "T-119 implemented in TexturePipelineService.cs and LiveBridgeService.cs: added OpenGL<->DirectX normal Y-flip, _ORM<->Unity _MaskMap (+ URP _MetallicSmoothness) pack/unpack, SpecGloss<->MetalRough PBR map & scalar conversion (glTF 2.0), ConvertMaterialsSpecForStation, ExtractStationMaterialsSpecAsync, ApplyMaterialsSpecToStationAsync, and TransferMaterialsBetweenStationsAsync across all 6 stations; patch handoff/tasks/T-119/diff.patch awaiting Windows verify.ps1."
}
```


## Задача

# T-119 — C# Сквозной конвертер материалов и PBR-карт между 6 станциями

- **Цель:** Добавить сквозную конвертацию материалов (`materials_spec.json`) и PBR-текстур между всеми 6 станциями (**DAZ Studio ↔ Blender ↔ 3ds Max ↔ Unreal Engine 5 ↔ inZOI ModKit ↔ Unity**).

## Что реализовано

1. **`Universal3DHub/Universal3DHub/Services/TexturePipelineService.cs`:**
   - Добавлены перечисления `NormalMapConvention` (`Auto`, `OpenGL`, `DirectX`) и `PbrWorkflow` (`Auto`, `MetalRough`, `SpecGloss`), а также модели `PackedChannelPaths` и `MaterialSpecConversionResult`.
   - **`ConvertNormalMapFormat` / `EnsureNormalMapForStation` / `DetectNormalMapConvention` / `ResolveStationNormalConvention`:** автоматическое определение конвенции исходной нормали (по имени файла, метаданным `normalFormat` или `StationCapabilities.ForStation(station).NormalConvention`) и инверсия зелёного канала Y (`255 - G`) только при переходе между `OpenGL` (`DAZ`, `Blender`, `Unity`) и `DirectX` (`Max3ds`, `ModKit`, `Unreal`).
   - **`ConvertOrmToUnityMaskMap` & `ConvertUnityMaskMapToOrm` & `UnpackOrmChannels` & `UnpackUnityMaskMapChannels`:** двунаправленное перепаковывание каналов `_ORM` (`R=AO, G=Roughness, B=Metallic, A=255`) ↔ Unity `_MaskMap` (`R=Metallic, G=AO, B=255, A=Smoothness`) + URP `_MetallicSmoothness`, а также покомпонентная распаковка `*_AO.png`, `*_Roughness.png`, `*_Metallic.png`, `*_Smoothness.png` для Blender / DAZ.
   - **`ConvertSpecGlossToMetalRoughMaps` & `ConvertMetalRoughToSpecGlossMaps`:** попиксельное sRGB ↔ Linear преобразование по формуле glTF 2.0 (`dielectric F0 = 0.04`, `Roughness = 1 - Glossiness`).
   - **`ConvertMaterialsSpecForStation`:** сквозная трансформация `materials_spec.json` и всех привязанных карт (скалярные параметры, SpecGloss ↔ MetalRough, Normal Y-flip, `_ORM` ↔ `_MaskMap`, обновление `coordinateSystem`, `normalFormat`, `workflow`, `targetStation`).

2. **`Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`:**
   - Добавлены методы `ConvertMaterialsSpecForStation`, `ExtractStationMaterialsSpecAsync`, `ApplyMaterialsSpecToStationAsync` и `TransferMaterialsBetweenStationsAsync`.
   - В `ExecuteStationStructuredActionAsync` добавлена маршрутизация структурированных действий `convert_materials_spec`, `extract_materials_spec` и `apply_materials_spec` для всех 6 станций с автоматическим пре-конвертером карт и Blender headless fallback.



## Исходники


### `Universal3DHub/Universal3DHub/Services/TexturePipelineService.cs` (1719 строк)

```csharp
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public enum NormalMapConvention
{
    Auto = 0,
    OpenGL = 1,
    DirectX = 2
}

public enum PbrWorkflow
{
    Auto = 0,
    MetalRough = 1,
    SpecGloss = 2
}

public sealed record PackedChannelPaths(
    string? AoPath,
    string? RoughnessPath,
    string? MetallicPath,
    string? SmoothnessPath = null);

public sealed record MaterialSpecConversionResult(
    int MaterialCount,
    int NormalMapsConvertedCount,
    int OrmMaskMapConvertedCount,
    int WorkflowConvertedCount,
    NormalMapConvention SourceNormalConvention,
    NormalMapConvention TargetNormalConvention,
    PbrWorkflow SourceWorkflow,
    PbrWorkflow TargetWorkflow,
    string OutputSpecPath,
    string OutputDir,
    IReadOnlyList<string> GeneratedFiles);

public sealed record TextureConversionSummary(
    int ConvertedDiffuseCount,
    int ConvertedNormalCount,
    int PackedOrmCount,
    int ConvertedMaskCount,
    IReadOnlyList<string> OutputFiles);

/// <summary>
/// Конвейер конвертации PBR-текстур в стандарт inZOI ModKit / Unreal Engine 5:
/// - T_&lt;Name&gt;_D.png (BaseColor / Albedo)
/// - T_&lt;Name&gt;_N.png (Normal Map DirectX с инверсией зеленого канала Y из OpenGL)
/// - T_&lt;Name&gt;_ORM.png (R=AO, G=Roughness, B=Metallic)
/// - T_&lt;Name&gt;_M.png (Opacity / Alpha Mask)
/// </summary>
public sealed partial class TexturePipelineService
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff", ".tga"
    };

    private static readonly int[] AllowedPotSizes = [512, 1024, 2048, 4096];

    public TextureConversionSummary ProcessForModKit(JobContext context)
        => ProcessForTarget(context, TargetTextureProfile.Ue5Inzoi);

    public TextureConversionSummary ProcessForTarget(JobContext context, TargetTextureProfile profile)
    {
        var assetPrefix = SanitizeToken(context.Manifest.AssetName);
        if (string.IsNullOrWhiteSpace(assetPrefix))
        {
            assetPrefix = "Asset";
        }

        var outputDir = string.IsNullOrWhiteSpace(context.Manifest.TexturesDir)
            ? Path.Combine(context.JobDirectory, "Textures")
            : context.Manifest.TexturesDir;
        Directory.CreateDirectory(outputDir);

        var sourceFiles = CollectSourceTextureFiles(context, outputDir);
        if (sourceFiles.Count == 0)
        {
            context.Log("[TexturePipeline] Исходные текстуры не найдены — конвертация PBR пропущена.");
            return new TextureConversionSummary(0, 0, 0, 0, []);
        }

        var grouped = GroupTexturesByMaterialSet(sourceFiles, assetPrefix);
        var generated = new List<string>();
        var diffuseCount = 0;
        var normalCount = 0;
        var ormCount = 0;
        var maskCount = 0;

        foreach (var (setName, files) in grouped)
        {
            var baseTag = grouped.Count == 1
                ? $"T_{assetPrefix}"
                : $"T_{assetPrefix}_{SanitizeToken(setName)}";

            var diffuseSrc = FindFirstByRole(files, TextureRole.Diffuse);
            var normalSrc = FindFirstByRole(files, TextureRole.Normal);
            var aoSrc = FindFirstByRole(files, TextureRole.Ao);
            var roughSrc = FindFirstByRole(files, TextureRole.Roughness);
            var glossSrc = FindFirstByRole(files, TextureRole.Glossiness);
            var metalSrc = FindFirstByRole(files, TextureRole.Metallic);
            var maskSrc = FindFirstByRole(files, TextureRole.Mask);

            if (profile == TargetTextureProfile.Ue5Inzoi)
            {
                if (diffuseSrc is not null)
                {
                    var outDiffuse = Path.Combine(outputDir, $"{baseTag}_D.png");
                    var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(diffuseSrc));
                    SavePng(outDiffuse, bmp);
                    generated.Add(outDiffuse);
                    diffuseCount++;
                    context.Log($"[TexturePipeline/UE5] BaseColor -> {Path.GetFileName(outDiffuse)} ({bmp.PixelWidth}x{bmp.PixelHeight})");
                }

                if (normalSrc is not null)
                {
                    var outNormal = Path.Combine(outputDir, $"{baseTag}_N.png");
                    var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(normalSrc));
                    var alreadyDx = IsAlreadyDirectXNormal(normalSrc);
                    if (!alreadyDx)
                    {
                        bmp = InvertGreenChannel(bmp);
                    }
                    SavePng(outNormal, bmp);
                    generated.Add(outNormal);
                    normalCount++;
                    context.Log($"[TexturePipeline/UE5] Normal ({(alreadyDx ? "DirectX" : "OpenGL -> DirectX Y-Invert")}) -> {Path.GetFileName(outNormal)} ({bmp.PixelWidth}x{bmp.PixelHeight})");
                }

                if (aoSrc is not null || roughSrc is not null || glossSrc is not null || metalSrc is not null)
                {
                    var outOrm = Path.Combine(outputDir, $"{baseTag}_ORM.png");
                    var packed = PackOrmTexture(aoSrc, roughSrc, glossSrc, metalSrc);
                    SavePng(outOrm, packed);
                    generated.Add(outOrm);
                    ormCount++;
                    context.Log($"[TexturePipeline/UE5] Packed ORM (R=AO, G=Rough, B=Metal) -> {Path.GetFileName(outOrm)} ({packed.PixelWidth}x{packed.PixelHeight})");
                }

                if (maskSrc is not null)
                {
                    var outMask = Path.Combine(outputDir, $"{baseTag}_M.png");
                    var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(maskSrc));
                    SavePng(outMask, bmp);
                    generated.Add(outMask);
                    maskCount++;
                    context.Log($"[TexturePipeline/UE5] Mask/Opacity -> {Path.GetFileName(outMask)}");
                }
            }
            else
            {
                // Unity HDRP / URP: OpenGL Normal (БЕЗ инверсии Y из DAZ/Blender), MaskMap (R=Metallic, G=AO, B=Detail, A=Smoothness)
                if (diffuseSrc is not null)
                {
                    var outAlbedo = Path.Combine(outputDir, $"{baseTag}_Albedo.png");
                    var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(diffuseSrc));
                    SavePng(outAlbedo, bmp);
                    generated.Add(outAlbedo);
                    diffuseCount++;
                    context.Log($"[TexturePipeline/Unity] Albedo -> {Path.GetFileName(outAlbedo)} ({bmp.PixelWidth}x{bmp.PixelHeight})");
                }

                if (normalSrc is not null)
                {
                    var outNormal = Path.Combine(outputDir, $"{baseTag}_Normal.png");
                    var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(normalSrc));
                    var isDxSource = IsAlreadyDirectXNormal(normalSrc);
                    if (isDxSource)
                    {
                        bmp = InvertGreenChannel(bmp); // Приводим DirectX обратно в OpenGL для Unity
                    }
                    SavePng(outNormal, bmp);
                    generated.Add(outNormal);
                    normalCount++;
                    context.Log($"[TexturePipeline/Unity] Normal ({(isDxSource ? "DirectX -> OpenGL Y-Invert" : "OpenGL без инверсии Y")}) -> {Path.GetFileName(outNormal)}");
                }

                if (aoSrc is not null || roughSrc is not null || glossSrc is not null || metalSrc is not null)
                {
                    var outMaskMap = Path.Combine(outputDir, $"{baseTag}_MaskMap.png");
                    var maskBmp = PackUnityMaskMap(aoSrc, roughSrc, glossSrc, metalSrc);
                    SavePng(outMaskMap, maskBmp);
                    generated.Add(outMaskMap);
                    ormCount++;
                    context.Log($"[TexturePipeline/Unity] MaskMap (R=Metal, G=AO, B=Detail, A=Smoothness) -> {Path.GetFileName(outMaskMap)}");

                    if (profile == TargetTextureProfile.UnityUrp)
                    {
                        var outUrpMetal = Path.Combine(outputDir, $"{baseTag}_MetallicSmoothness.png");
                        var urpBmp = PackUnityUrpMetallicSmoothness(roughSrc, glossSrc, metalSrc);
                        SavePng(outUrpMetal, urpBmp);
                        generated.Add(outUrpMetal);
                        context.Log($"[TexturePipeline/Unity URP] MetallicSmoothness (_MetallicGlossMap: RGB=Metal, A=Smoothness) -> {Path.GetFileName(outUrpMetal)}");
                    }
                }

                if (maskSrc is not null)
                {
                    var outOpacity = Path.Combine(outputDir, $"{baseTag}_Alpha.png");
                    var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(maskSrc));
                    SavePng(outOpacity, bmp);
                    generated.Add(outOpacity);
                    maskCount++;
                }
            }
        }

        return new TextureConversionSummary(diffuseCount, normalCount, ormCount, maskCount, generated);
    }

    private static List<string> CollectSourceTextureFiles(JobContext context, string outputDir)
    {
        var candidates = new List<string>();
        var dirsToScan = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (Directory.Exists(outputDir))
        {
            dirsToScan.Add(outputDir);
        }

        // Проверяем .fbm папку рядом с FBX (DAZ Studio и Blender path_mode='COPY' складывают текстуры туда)
        if (!string.IsNullOrWhiteSpace(context.Manifest.FbxFilePath))
        {
            var fbxDir = Path.GetDirectoryName(context.Manifest.FbxFilePath);
            var fbxStem = Path.GetFileNameWithoutExtension(context.Manifest.FbxFilePath);
            if (!string.IsNullOrWhiteSpace(fbxDir))
            {
                var fbmCandidate = Path.Combine(fbxDir, $"{fbxStem}.fbm");
                if (Directory.Exists(fbmCandidate))
                {
                    dirsToScan.Add(fbmCandidate);
                }
            }
        }

        foreach (var dir in dirsToScan)
        {
            foreach (var file in Directory.GetFiles(dir, "*.*", SearchOption.TopDirectoryOnly))
            {
                var ext = Path.GetExtension(file);
                if (!SupportedExtensions.Contains(ext)) continue;

                // Пропускаем уже сконвертированные выходные файлы T_*_D/N/ORM/M.png
                var stem = Path.GetFileNameWithoutExtension(file);
                if (AlreadyConvertedRegex().IsMatch(stem)) continue;

                candidates.Add(file);
            }
        }

        return candidates;
    }

    private enum TextureRole
    {
        Unknown,
        Diffuse,
        Normal,
        Ao,
        Roughness,
        Glossiness,
        Metallic,
        Mask
    }

    private static TextureRole ClassifyRole(string filePath)
    {
        var stem = Path.GetFileNameWithoutExtension(filePath).ToLowerInvariant();

        if (stem.EndsWith("_orm") || stem.Contains("occlusionroughnessmetallic")) return TextureRole.Unknown;
        if (MatchesSuffixOrToken(stem, ["_n", "_nrm", "_norm", "_normal", "normalmap", "_bump", "bump", "_dx"])) return TextureRole.Normal;
        if (MatchesSuffixOrToken(stem, ["_ao", "_occlusion", "ambientocclusion", "_occ"])) return TextureRole.Ao;
        if (MatchesSuffixOrToken(stem, ["_gloss", "_glossiness", "gloss"])) return TextureRole.Glossiness;
        if (MatchesSuffixOrToken(stem, ["_r", "_rough", "_roughness", "roughness"])) return TextureRole.Roughness;
        if (MatchesSuffixOrToken(stem, ["_m", "_metal", "_metallic", "_metalness", "metallic"])) return TextureRole.Metallic;
        if (MatchesSuffixOrToken(stem, ["_o", "_opacity", "_alpha", "_mask", "_cutout", "transparency"])) return TextureRole.Mask;
        if (MatchesSuffixOrToken(stem, ["_d", "_diff", "_diffuse", "_albedo", "_basecolor", "_base_color", "_color", "_col", "albedo", "diffuse"])) return TextureRole.Diffuse;

        return TextureRole.Unknown;
    }

    private static bool MatchesSuffixOrToken(string stem, string[] markers)
    {
        foreach (var marker in markers)
        {
            if (stem.EndsWith(marker, StringComparison.Ordinal)) return true;
            if (stem.Contains($"{marker}_", StringComparison.Ordinal)) return true;
            if (!marker.StartsWith('_') && stem.Contains(marker, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    private static Dictionary<string, List<string>> GroupTexturesByMaterialSet(List<string> files, string defaultSet)
    {
        var groups = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            var role = ClassifyRole(file);
            if (role == TextureRole.Unknown) continue;

            var stem = Path.GetFileNameWithoutExtension(file);
            var setKey = StripRoleToken(stem);
            if (string.IsNullOrWhiteSpace(setKey))
            {
                setKey = defaultSet;
            }

            if (!groups.TryGetValue(setKey, out var list))
            {
                list = [];
                groups[setKey] = list;
            }
            list.Add(file);
        }

        if (groups.Count == 0 && files.Count > 0)
        {
            groups[defaultSet] = files;
        }

        return groups;
    }

    private static string StripRoleToken(string stem)
    {
        var cleaned = Regex.Replace(
            stem,
            @"(_(base_?color|diffuse|albedo|color|normal|nrm|norm|bump|roughness|rough|glossiness|gloss|metallic|metalness|metal|ambient_?occlusion|occlusion|opacity|alpha|mask|cutout|dx|ao|col|diff|d|n|r|m|o))$",
            "",
            RegexOptions.IgnoreCase);
        return SanitizeToken(cleaned);
    }

    private static string? FindFirstByRole(List<string> files, TextureRole targetRole)
    {
        return files.FirstOrDefault(f => ClassifyRole(f) == targetRole);
    }

    private static bool IsAlreadyDirectXNormal(string path)
    {
        var stem = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
        return stem.Contains("directx") || stem.EndsWith("_dx") || stem.Contains("_n_dx");
    }

    private static BitmapSource LoadAsBgra32(string path)
    {
        var ext = Path.GetExtension(path);
        BitmapSource raw = ext.Equals(".tga", StringComparison.OrdinalIgnoreCase)
            ? DecodeTga(path)
            : DecodeStandardBitmap(path);

        if (raw.Format != PixelFormats.Bgra32)
        {
            raw = new FormatConvertedBitmap(raw, PixelFormats.Bgra32, null, 0);
        }
        raw.Freeze();
        return raw;
    }

    private static BitmapSource DecodeStandardBitmap(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        frame.Freeze();
        return frame;
    }

    private static BitmapSource DecodeTga(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length < 18)
        {
            throw new InvalidDataException($"Некорректный заголовок TGA: {path}");
        }

        var idLength = bytes[0];
        var imageType = bytes[2];
        var width = BitConverter.ToUInt16(bytes, 12);
        var height = BitConverter.ToUInt16(bytes, 14);
        var bpp = bytes[16];
        var descriptor = bytes[17];
        var topToBottom = (descriptor & 0x20) != 0;

        if (width == 0 || height == 0 || (bpp != 8 && bpp != 24 && bpp != 32))
        {
            throw new NotSupportedException($"Неподдерживаемый формат TGA ({bpp} bpp, type {imageType}): {path}");
        }

        var bytesPerPixel = bpp / 8;
        var offset = 18 + idLength;
        var totalPixels = width * height;
        var bgra = new byte[totalPixels * 4];

        void WritePixel(int pixelIdx, int srcOffset)
        {
            var row = pixelIdx / width;
            var col = pixelIdx % width;
            var targetRow = topToBottom ? row : (height - 1 - row);
            var dst = (targetRow * width + col) * 4;

            if (bytesPerPixel == 1)
            {
                var g = bytes[srcOffset];
                bgra[dst] = g;
                bgra[dst + 1] = g;
                bgra[dst + 2] = g;
                bgra[dst + 3] = 255;
            }
            else if (bytesPerPixel == 3)
            {
                bgra[dst] = bytes[srcOffset];
                bgra[dst + 1] = bytes[srcOffset + 1];
                bgra[dst + 2] = bytes[srcOffset + 2];
                bgra[dst + 3] = 255;
            }
            else
            {
                bgra[dst] = bytes[srcOffset];
                bgra[dst + 1] = bytes[srcOffset + 1];
                bgra[dst + 2] = bytes[srcOffset + 2];
                bgra[dst + 3] = bytes[srcOffset + 3];
            }
        }

        if (imageType is 2 or 3)
        {
            for (var p = 0; p < totalPixels; p++)
            {
                WritePixel(p, offset + p * bytesPerPixel);
            }
        }
        else if (imageType is 10 or 11)
        {
            var p = 0;
            while (p < totalPixels && offset < bytes.Length)
            {
                var header = bytes[offset++];
                var count = (header & 0x7F) + 1;
                if ((header & 0x80) != 0)
                {
                    for (var k = 0; k < count && p < totalPixels; k++)
                    {
                        WritePixel(p++, offset);
                    }
                    offset += bytesPerPixel;
                }
                else
                {
                    for (var k = 0; k < count && p < totalPixels; k++)
                    {
                        WritePixel(p++, offset);
                        offset += bytesPerPixel;
                    }
                }
            }
        }
        else
        {
            throw new NotSupportedException($"Неподдерживаемый тип сжатия TGA ({imageType}): {path}");
        }

        var wb = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, bgra, width * 4);
        wb.Freeze();
        return wb;
    }

    private static BitmapSource ResizeToNearestPowerOfTwo(BitmapSource source, int? forcedWidth = null, int? forcedHeight = null)
    {
        var targetW = forcedWidth ?? NearestAllowedPot(source.PixelWidth);
        var targetH = forcedHeight ?? NearestAllowedPot(source.PixelHeight);

        if (source.PixelWidth == targetW && source.PixelHeight == targetH)
        {
            return source;
        }

        var scaleX = (double)targetW / source.PixelWidth;
        var scaleY = (double)targetH / source.PixelHeight;
        var scaled = new TransformedBitmap(source, new ScaleTransform(scaleX, scaleY));
        var bgra = new FormatConvertedBitmap(scaled, PixelFormats.Bgra32, null, 0);
        bgra.Freeze();
        return bgra;
    }

    private static int NearestAllowedPot(int dim)
    {
        var best = AllowedPotSizes[0];
        var bestDist = Math.Abs(dim - best);
        foreach (var candidate in AllowedPotSizes)
        {
            var dist = Math.Abs(dim - candidate);
            if (dist < bestDist)
            {
                best = candidate;
                bestDist = dist;
            }
        }
        return best;
    }

    private static BitmapSource InvertGreenChannel(BitmapSource source)
    {
        var width = source.PixelWidth;
        var height = source.PixelHeight;
        var stride = width * 4;
        var pixels = new byte[height * stride];
        source.CopyPixels(pixels, stride, 0);

        for (var i = 0; i < pixels.Length; i += 4)
        {
            // Bgra32: index+1 is Green (Y) channel
            pixels[i + 1] = (byte)(255 - pixels[i + 1]);
        }

        var result = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        result.Freeze();
        return result;
    }

    private static BitmapSource PackOrmTexture(string? aoPath, string? roughPath, string? glossPath, string? metalPath)
    {
        var firstValid = aoPath ?? roughPath ?? glossPath ?? metalPath
            ?? throw new InvalidOperationException("Нет ни одного канала для упаковки ORM.");
        var refBmp = LoadAsBgra32(firstValid);
        var width = NearestAllowedPot(refBmp.PixelWidth);
        var height = NearestAllowedPot(refBmp.PixelHeight);
        var stride = width * 4;

        byte[]? ExtractLuma(string? filePath)
        {
            if (filePath is null) return null;
            var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(filePath), width, height);
            var buf = new byte[height * stride];
            bmp.CopyPixels(buf, stride, 0);
            var luma = new byte[width * height];
            for (var p = 0; p < luma.Length; p++)
            {
                var off = p * 4;
                // Взвешенная яркость (подходит и для grayscale, и для RGB)
                luma[p] = (byte)((buf[off + 2] * 77 + buf[off + 1] * 150 + buf[off] * 29) >> 8);
            }
            return luma;
        }

        var aoLuma = ExtractLuma(aoPath);
        var roughLuma = ExtractLuma(roughPath);
        var glossLuma = roughLuma is null ? ExtractLuma(glossPath) : null;
        var metalLuma = ExtractLuma(metalPath);

        var packed = new byte[height * stride];
        var pixelCount = width * height;
        for (var p = 0; p < pixelCount; p++)
        {
            var rAo = aoLuma is not null ? aoLuma[p] : (byte)255;
            var gRough = roughLuma is not null
                ? roughLuma[p]
                : glossLuma is not null
                    ? (byte)(255 - glossLuma[p])
                    : (byte)180;
            var bMetal = metalLuma is not null ? metalLuma[p] : (byte)0;

            var off = p * 4;
            // Bgra32: B, G, R, A
            packed[off] = bMetal;
            packed[off + 1] = gRough;
            packed[off + 2] = rAo;
            packed[off + 3] = 255;
        }

        var result = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, packed, stride);
        result.Freeze();
        return result;
    }

    /// <summary>
    /// Упаковывает карту Unity HDRP/URP MaskMap: R=Metallic, G=AO, B=DetailMask (255), A=Smoothness (255 - Roughness).
    /// </summary>
    private static BitmapSource PackUnityMaskMap(string? aoPath, string? roughPath, string? glossPath, string? metalPath)
    {
        var firstValid = metalPath ?? aoPath ?? roughPath ?? glossPath
            ?? throw new InvalidOperationException("Нет ни одного канала для упаковки Unity MaskMap.");
        var refBmp = LoadAsBgra32(firstValid);
        var width = NearestAllowedPot(refBmp.PixelWidth);
        var height = NearestAllowedPot(refBmp.PixelHeight);
        var stride = width * 4;

        byte[]? ExtractLuma(string? filePath)
        {
            if (filePath is null) return null;
            var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(filePath), width, height);
            var buf = new byte[height * stride];
            bmp.CopyPixels(buf, stride, 0);
            var luma = new byte[width * height];
            for (var p = 0; p < luma.Length; p++)
            {
                var off = p * 4;
                luma[p] = (byte)((buf[off + 2] * 77 + buf[off + 1] * 150 + buf[off] * 29) >> 8);
            }
            return luma;
        }

        var aoLuma = ExtractLuma(aoPath);
        var roughLuma = ExtractLuma(roughPath);
        var glossLuma = roughLuma is null ? ExtractLuma(glossPath) : null;
        var metalLuma = ExtractLuma(metalPath);

        var packed = new byte[height * stride];
        var pixelCount = width * height;
        for (var p = 0; p < pixelCount; p++)
        {
            var rMetal = metalLuma is not null ? metalLuma[p] : (byte)0;
            var gAo = aoLuma is not null ? aoLuma[p] : (byte)255;
            byte bDetail = 255;
            var aSmooth = glossLuma is not null
                ? glossLuma[p]
                : roughLuma is not null
                    ? (byte)(255 - roughLuma[p])
                    : (byte)75;

            var off = p * 4;
            // Bgra32: B, G, R, A
            packed[off] = bDetail;
            packed[off + 1] = gAo;
            packed[off + 2] = rMetal;
            packed[off + 3] = aSmooth;
        }

        var result = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, packed, stride);
        result.Freeze();
        return result;
    }

    private static BitmapSource PackUnityUrpMetallicSmoothness(string? roughPath, string? glossPath, string? metalPath)
    {
        var firstValid = metalPath ?? roughPath ?? glossPath
            ?? throw new InvalidOperationException("Нет каналов для Unity URP MetallicSmoothness.");
        var refBmp = LoadAsBgra32(firstValid);
        var width = NearestAllowedPot(refBmp.PixelWidth);
        var height = NearestAllowedPot(refBmp.PixelHeight);
        var stride = width * 4;

        byte[]? ExtractLuma(string? filePath)
        {
            if (filePath is null) return null;
            var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(filePath), width, height);
            var buf = new byte[height * stride];
            bmp.CopyPixels(buf, stride, 0);
            var luma = new byte[width * height];
            for (var p = 0; p < luma.Length; p++)
            {
                var off = p * 4;
                luma[p] = (byte)((buf[off + 2] * 77 + buf[off + 1] * 150 + buf[off] * 29) >> 8);
            }
            return luma;
        }

        var roughLuma = ExtractLuma(roughPath);
        var glossLuma = roughLuma is null ? ExtractLuma(glossPath) : null;
        var metalLuma = ExtractLuma(metalPath);

        var packed = new byte[height * stride];
        var pixelCount = width * height;
        for (var p = 0; p < pixelCount; p++)
        {
            var metal = metalLuma is not null ? metalLuma[p] : (byte)0;
            var smooth = glossLuma is not null
                ? glossLuma[p]
                : roughLuma is not null
                    ? (byte)(255 - roughLuma[p])
                    : (byte)75;

            var off = p * 4;
            packed[off] = metal;
            packed[off + 1] = metal;
            packed[off + 2] = metal;
            packed[off + 3] = smooth;
        }

        var result = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, packed, stride);
        result.Freeze();
        return result;
    }

    public static NormalMapConvention ResolveStationNormalConvention(NodeType station)
    {
        var conv = StationCapabilities.ForStation(station).NormalConvention;
        return conv.Equals("DirectX", StringComparison.OrdinalIgnoreCase)
            ? NormalMapConvention.DirectX
            : NormalMapConvention.OpenGL;
    }

    public static PbrWorkflow ResolveStationPbrWorkflow(NodeType station)
        => station switch
        {
            NodeType.Blender or NodeType.Unreal or NodeType.ModKit or NodeType.Unity => PbrWorkflow.MetalRough,
            _ => PbrWorkflow.MetalRough
        };

    public static NormalMapConvention DetectNormalMapConvention(string? pathOrToken, NodeType? stationHint = null)
    {
        if (!string.IsNullOrWhiteSpace(pathOrToken))
        {
            var token = Path.GetFileNameWithoutExtension(pathOrToken).Trim().ToLowerInvariant();
            if (token.Length == 0)
            {
                token = pathOrToken.Trim().ToLowerInvariant();
            }

            if (token.Contains("directx", StringComparison.Ordinal)
                || token.EndsWith("_dx", StringComparison.Ordinal)
                || token.Contains("_n_dx", StringComparison.Ordinal)
                || token.Equals("dx", StringComparison.Ordinal))
            {
                return NormalMapConvention.DirectX;
            }

            if (token.Contains("opengl", StringComparison.Ordinal)
                || token.EndsWith("_gl", StringComparison.Ordinal)
                || token.Contains("_n_gl", StringComparison.Ordinal)
                || token.Equals("gl", StringComparison.Ordinal))
            {
                return NormalMapConvention.OpenGL;
            }
        }

        return stationHint.HasValue
            ? ResolveStationNormalConvention(stationHint.Value)
            : NormalMapConvention.OpenGL;
    }

    /// <summary>
    /// Конвертирует Normal Map между OpenGL (+Y) и DirectX (-Y) с инверсией зеленого канала.
    /// Возвращает true, если канал Y был инвертирован.
    /// </summary>
    public bool ConvertNormalMapFormat(
        string sourcePath,
        string outputPath,
        NormalMapConvention targetConvention,
        NormalMapConvention sourceHint = NormalMapConvention.Auto)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);

        var srcConv = sourceHint == NormalMapConvention.Auto
            ? DetectNormalMapConvention(sourcePath)
            : sourceHint;
        var dstConv = targetConvention == NormalMapConvention.Auto
            ? NormalMapConvention.OpenGL
            : targetConvention;

        var bmp = LoadAsBgra32(sourcePath);
        var flipped = srcConv != dstConv;
        if (flipped)
        {
            bmp = InvertGreenChannel(bmp);
        }

        SavePng(outputPath, bmp);
        return flipped;
    }

    public bool EnsureNormalMapForStation(
        string sourcePath,
        string outputPath,
        NodeType targetStation,
        NodeType? sourceStation = null)
    {
        var sourceHint = sourceStation.HasValue
            ? ResolveStationNormalConvention(sourceStation.Value)
            : DetectNormalMapConvention(sourcePath);
        var targetConvention = ResolveStationNormalConvention(targetStation);
        return ConvertNormalMapFormat(sourcePath, outputPath, targetConvention, sourceHint);
    }

    /// <summary>
    /// Конвертирует UE5/ModKit/Max _ORM (R=AO, G=Roughness, B=Metallic)
    /// в Unity _MaskMap (R=Metallic, G=AO, B=255, A=Smoothness) и опционально URP _MetallicSmoothness.
    /// </summary>
    public void ConvertOrmToUnityMaskMap(
        string ormPath,
        string outputMaskMapPath,
        string? outputUrpMetallicSmoothnessPath = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ormPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputMaskMapPath);

        var bmp = LoadAsBgra32(ormPath);
        var width = bmp.PixelWidth;
        var height = bmp.PixelHeight;
        var stride = width * 4;
        var srcPixels = new byte[height * stride];
        bmp.CopyPixels(srcPixels, stride, 0);

        var maskPixels = new byte[height * stride];
        var urpPixels = !string.IsNullOrWhiteSpace(outputUrpMetallicSmoothnessPath)
            ? new byte[height * stride]
            : null;

        for (var off = 0; off < srcPixels.Length; off += 4)
        {
            // Bgra32: [0]=B (Metallic), [1]=G (Roughness), [2]=R (AO)
            var bMetal = srcPixels[off];
            var gRough = srcPixels[off + 1];
            var rAo = srcPixels[off + 2];
            var smoothness = (byte)(255 - gRough);

            // Unity MaskMap (Bgra32): B=255 (Detail), G=AO, R=Metallic, A=Smoothness
            maskPixels[off] = 255;
            maskPixels[off + 1] = rAo;
            maskPixels[off + 2] = bMetal;
            maskPixels[off + 3] = smoothness;

            if (urpPixels is not null)
            {
                urpPixels[off] = bMetal;
                urpPixels[off + 1] = bMetal;
                urpPixels[off + 2] = bMetal;
                urpPixels[off + 3] = smoothness;
            }
        }

        var maskBmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, maskPixels, stride);
        maskBmp.Freeze();
        SavePng(outputMaskMapPath, maskBmp);

        if (urpPixels is not null && !string.IsNullOrWhiteSpace(outputUrpMetallicSmoothnessPath))
        {
            var urpBmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, urpPixels, stride);
            urpBmp.Freeze();
            SavePng(outputUrpMetallicSmoothnessPath, urpBmp);
        }
    }

    /// <summary>
    /// Конвертирует Unity _MaskMap (R=Metallic, G=AO, A=Smoothness)
    /// в UE5/ModKit/Max _ORM (R=AO, G=Roughness, B=Metallic, A=255).
    /// </summary>
    public void ConvertUnityMaskMapToOrm(string maskMapPath, string outputOrmPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(maskMapPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputOrmPath);

        var bmp = LoadAsBgra32(maskMapPath);
        var width = bmp.PixelWidth;
        var height = bmp.PixelHeight;
        var stride = width * 4;
        var srcPixels = new byte[height * stride];
        bmp.CopyPixels(srcPixels, stride, 0);

        var ormPixels = new byte[height * stride];
        for (var off = 0; off < srcPixels.Length; off += 4)
        {
            // Unity MaskMap (Bgra32): [1]=G (AO), [2]=R (Metallic), [3]=A (Smoothness)
            var gAo = srcPixels[off + 1];
            var rMetal = srcPixels[off + 2];
            var aSmooth = srcPixels[off + 3];
            var rough = (byte)(255 - aSmooth);

            // ORM (Bgra32): [0]=B (Metallic), [1]=G (Roughness), [2]=R (AO), [3]=255
            ormPixels[off] = rMetal;
            ormPixels[off + 1] = rough;
            ormPixels[off + 2] = gAo;
            ormPixels[off + 3] = 255;
        }

        var ormBmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, ormPixels, stride);
        ormBmp.Freeze();
        SavePng(outputOrmPath, ormBmp);
    }

    public PackedChannelPaths UnpackOrmChannels(string ormPath, string outputDir, string assetPrefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ormPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDir);
        Directory.CreateDirectory(outputDir);

        var cleanPrefix = string.IsNullOrWhiteSpace(assetPrefix) ? "Asset" : SanitizeToken(assetPrefix);
        var bmp = LoadAsBgra32(ormPath);
        var width = bmp.PixelWidth;
        var height = bmp.PixelHeight;
        var stride = width * 4;
        var srcPixels = new byte[height * stride];
        bmp.CopyPixels(srcPixels, stride, 0);

        var aoBuf = new byte[height * stride];
        var roughBuf = new byte[height * stride];
        var metalBuf = new byte[height * stride];

        for (var off = 0; off < srcPixels.Length; off += 4)
        {
            var m = srcPixels[off];
            var r = srcPixels[off + 1];
            var a = srcPixels[off + 2];
            WriteGrayPixel(aoBuf, off, a);
            WriteGrayPixel(roughBuf, off, r);
            WriteGrayPixel(metalBuf, off, m);
        }

        var aoOut = Path.Combine(outputDir, $"{cleanPrefix}_AO.png");
        var roughOut = Path.Combine(outputDir, $"{cleanPrefix}_Roughness.png");
        var metalOut = Path.Combine(outputDir, $"{cleanPrefix}_Metallic.png");
        SaveGrayscalePng(aoOut, width, height, stride, aoBuf);
        SaveGrayscalePng(roughOut, width, height, stride, roughBuf);
        SaveGrayscalePng(metalOut, width, height, stride, metalBuf);
        return new PackedChannelPaths(aoOut, roughOut, metalOut);
    }

    public PackedChannelPaths UnpackUnityMaskMapChannels(string maskMapPath, string outputDir, string assetPrefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(maskMapPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDir);
        Directory.CreateDirectory(outputDir);

        var cleanPrefix = string.IsNullOrWhiteSpace(assetPrefix) ? "Asset" : SanitizeToken(assetPrefix);
        var bmp = LoadAsBgra32(maskMapPath);
        var width = bmp.PixelWidth;
        var height = bmp.PixelHeight;
        var stride = width * 4;
        var srcPixels = new byte[height * stride];
        bmp.CopyPixels(srcPixels, stride, 0);

        var metalBuf = new byte[height * stride];
        var aoBuf = new byte[height * stride];
        var smoothBuf = new byte[height * stride];
        var roughBuf = new byte[height * stride];

        for (var off = 0; off < srcPixels.Length; off += 4)
        {
            var ao = srcPixels[off + 1];
            var metal = srcPixels[off + 2];
            var smooth = srcPixels[off + 3];
            var rough = (byte)(255 - smooth);
            WriteGrayPixel(metalBuf, off, metal);
            WriteGrayPixel(aoBuf, off, ao);
            WriteGrayPixel(smoothBuf, off, smooth);
            WriteGrayPixel(roughBuf, off, rough);
        }

        var aoOut = Path.Combine(outputDir, $"{cleanPrefix}_AO.png");
        var roughOut = Path.Combine(outputDir, $"{cleanPrefix}_Roughness.png");
        var metalOut = Path.Combine(outputDir, $"{cleanPrefix}_Metallic.png");
        var smoothOut = Path.Combine(outputDir, $"{cleanPrefix}_Smoothness.png");
        SaveGrayscalePng(aoOut, width, height, stride, aoBuf);
        SaveGrayscalePng(roughOut, width, height, stride, roughBuf);
        SaveGrayscalePng(metalOut, width, height, stride, metalBuf);
        SaveGrayscalePng(smoothOut, width, height, stride, smoothBuf);
        return new PackedChannelPaths(aoOut, roughOut, metalOut, smoothOut);
    }

    /// <summary>
    /// Преобразует набор карт Specular/Glossiness (Diffuse, Specular, Glossiness)
    /// в Metallic/Roughness (BaseColor, Roughness, Metallic) по формуле glTF 2.0.
    /// </summary>
    public (string BaseColorPath, string RoughnessPath, string MetallicPath) ConvertSpecGlossToMetalRoughMaps(
        string? diffusePath,
        string? specularPath,
        string? glossPath,
        string outputDir,
        string assetPrefix,
        int fallbackWidth = 8,
        int fallbackHeight = 8)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDir);
        Directory.CreateDirectory(outputDir);
        var cleanPrefix = string.IsNullOrWhiteSpace(assetPrefix) ? "Asset" : SanitizeToken(assetPrefix);

        var firstPath = new[] { diffusePath, specularPath, glossPath }.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p) && File.Exists(p));
        int width = Math.Max(1, fallbackWidth);
        int height = Math.Max(1, fallbackHeight);
        if (firstPath is not null)
        {
            var refBmp = LoadAsBgra32(firstPath);
            width = refBmp.PixelWidth;
            height = refBmp.PixelHeight;
        }

        var stride = width * 4;
        var pixelCount = width * height;
        var diffBytes = LoadPixelsOrSolid(diffusePath, width, height, 204, 204, 204, 255);
        var specBytes = LoadPixelsOrSolid(specularPath, width, height, 59, 59, 59, 255);
        var glossBytes = LoadPixelsOrSolid(glossPath, width, height, 128, 128, 128, 255);

        var baseColorBuf = new byte[height * stride];
        var roughBuf = new byte[height * stride];
        var metalBuf = new byte[height * stride];

        const double dielectricF0 = 0.04;
        const double epsilon = 1e-6;

        for (var p = 0; p < pixelCount; p++)
        {
            var off = p * 4;
            var diffR = SrgbByteToLinear(diffBytes[off + 2]);
            var diffG = SrgbByteToLinear(diffBytes[off + 1]);
            var diffB = SrgbByteToLinear(diffBytes[off]);
            var diffA = diffBytes[off + 3];

            var specR = SrgbByteToLinear(specBytes[off + 2]);
            var specG = SrgbByteToLinear(specBytes[off + 1]);
            var specB = SrgbByteToLinear(specBytes[off]);

            var glossByte = (byte)((glossBytes[off + 2] * 77 + glossBytes[off + 1] * 150 + glossBytes[off] * 29) >> 8);
            var roughByte = (byte)(255 - glossByte);

            var maxSpec = Math.Max(specR, Math.Max(specG, specB));
            var oneMinusSpec = 1.0 - maxSpec;

            var diffBright = PerceivedBrightness(diffR, diffG, diffB);
            var specBright = PerceivedBrightness(specR, specG, specB);
            var metallic = SolveMetallic(diffBright, specBright, oneMinusSpec, dielectricF0);
            var metalByte = (byte)Math.Clamp((int)Math.Round(metallic * 255.0), 0, 255);

            var baseDiffScale = oneMinusSpec / (1.0 - dielectricF0) / Math.Max(1.0 - metallic, epsilon);
            var baseDiffR = diffR * baseDiffScale;
            var baseDiffG = diffG * baseDiffScale;
            var baseDiffB = diffB * baseDiffScale;

            var metalBlendInv = dielectricF0 * (1.0 - metallic);
            var metalDiv = Math.Max(metallic, epsilon);
            var baseSpecR = (specR - metalBlendInv) / metalDiv;
            var baseSpecG = (specG - metalBlendInv) / metalDiv;
            var baseSpecB = (specB - metalBlendInv) / metalDiv;

            var t = metallic * metallic;
            var baseR = Math.Clamp(baseDiffR * (1.0 - t) + baseSpecR * t, 0.0, 1.0);
            var baseG = Math.Clamp(baseDiffG * (1.0 - t) + baseSpecG * t, 0.0, 1.0);
            var baseB = Math.Clamp(baseDiffB * (1.0 - t) + baseSpecB * t, 0.0, 1.0);

            baseColorBuf[off] = LinearToSrgbByte(baseB);
            baseColorBuf[off + 1] = LinearToSrgbByte(baseG);
            baseColorBuf[off + 2] = LinearToSrgbByte(baseR);
            baseColorBuf[off + 3] = diffA;

            WriteGrayPixel(roughBuf, off, roughByte);
            WriteGrayPixel(metalBuf, off, metalByte);
        }

        var baseOut = Path.Combine(outputDir, $"{cleanPrefix}_BaseColor.png");
        var roughOut = Path.Combine(outputDir, $"{cleanPrefix}_Roughness.png");
        var metalOut = Path.Combine(outputDir, $"{cleanPrefix}_Metallic.png");
        SavePng(baseOut, CreateFrozenBitmap(width, height, stride, baseColorBuf));
        SaveGrayscalePng(roughOut, width, height, stride, roughBuf);
        SaveGrayscalePng(metalOut, width, height, stride, metalBuf);
        return (baseOut, roughOut, metalOut);
    }

    /// <summary>
    /// Преобразует набор карт Metallic/Roughness (BaseColor, Metallic, Roughness)
    /// в Specular/Glossiness (Diffuse, Specular, Glossiness) по формуле glTF 2.0.
    /// </summary>
    public (string DiffusePath, string SpecularPath, string GlossinessPath) ConvertMetalRoughToSpecGlossMaps(
        string? baseColorPath,
        string? metallicPath,
        string? roughnessPath,
        string outputDir,
        string assetPrefix,
        int fallbackWidth = 8,
        int fallbackHeight = 8)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDir);
        Directory.CreateDirectory(outputDir);
        var cleanPrefix = string.IsNullOrWhiteSpace(assetPrefix) ? "Asset" : SanitizeToken(assetPrefix);

        var firstPath = new[] { baseColorPath, metallicPath, roughnessPath }.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p) && File.Exists(p));
        int width = Math.Max(1, fallbackWidth);
        int height = Math.Max(1, fallbackHeight);
        if (firstPath is not null)
        {
            var refBmp = LoadAsBgra32(firstPath);
            width = refBmp.PixelWidth;
            height = refBmp.PixelHeight;
        }

        var stride = width * 4;
        var pixelCount = width * height;
        var baseBytes = LoadPixelsOrSolid(baseColorPath, width, height, 204, 204, 204, 255);
        var metalBytes = LoadPixelsOrSolid(metallicPath, width, height, 0, 0, 0, 255);
        var roughBytes = LoadPixelsOrSolid(roughnessPath, width, height, 128, 128, 128, 255);

        var diffBuf = new byte[height * stride];
        var specBuf = new byte[height * stride];
        var glossBuf = new byte[height * stride];

        const double dielectricF0 = 0.04;
        const double epsilon = 1e-6;

        for (var p = 0; p < pixelCount; p++)
        {
            var off = p * 4;
            var baseR = SrgbByteToLinear(baseBytes[off + 2]);
            var baseG = SrgbByteToLinear(baseBytes[off + 1]);
            var baseB = SrgbByteToLinear(baseBytes[off]);
            var baseA = baseBytes[off + 3];

            var metalByte = (byte)((metalBytes[off + 2] * 77 + metalBytes[off + 1] * 150 + metalBytes[off] * 29) >> 8);
            var roughByte = (byte)((roughBytes[off + 2] * 77 + roughBytes[off + 1] * 150 + roughBytes[off] * 29) >> 8);
            var metallic = metalByte / 255.0;
            var glossByte = (byte)(255 - roughByte);

            var specR = Math.Clamp(dielectricF0 * (1.0 - metallic) + baseR * metallic, 0.0, 1.0);
            var specG = Math.Clamp(dielectricF0 * (1.0 - metallic) + baseG * metallic, 0.0, 1.0);
            var specB = Math.Clamp(dielectricF0 * (1.0 - metallic) + baseB * metallic, 0.0, 1.0);
            var maxSpec = Math.Max(specR, Math.Max(specG, specB));
            var oneMinusSpec = Math.Max(1.0 - maxSpec, epsilon);

            var diffScale = (1.0 - dielectricF0) * (1.0 - metallic) / oneMinusSpec;
            var diffR = Math.Clamp(baseR * diffScale, 0.0, 1.0);
            var diffG = Math.Clamp(baseG * diffScale, 0.0, 1.0);
            var diffB = Math.Clamp(baseB * diffScale, 0.0, 1.0);

            diffBuf[off] = LinearToSrgbByte(diffB);
            diffBuf[off + 1] = LinearToSrgbByte(diffG);
            diffBuf[off + 2] = LinearToSrgbByte(diffR);
            diffBuf[off + 3] = baseA;

            specBuf[off] = LinearToSrgbByte(specB);
            specBuf[off + 1] = LinearToSrgbByte(specG);
            specBuf[off + 2] = LinearToSrgbByte(specR);
            specBuf[off + 3] = 255;

            WriteGrayPixel(glossBuf, off, glossByte);
        }

        var diffOut = Path.Combine(outputDir, $"{cleanPrefix}_Diffuse.png");
        var specOut = Path.Combine(outputDir, $"{cleanPrefix}_Specular.png");
        var glossOut = Path.Combine(outputDir, $"{cleanPrefix}_Glossiness.png");
        SavePng(diffOut, CreateFrozenBitmap(width, height, stride, diffBuf));
        SavePng(specOut, CreateFrozenBitmap(width, height, stride, specBuf));
        SaveGrayscalePng(glossOut, width, height, stride, glossBuf);
        return (diffOut, specOut, glossOut);
    }

    /// <summary>
    /// Сквозной конвертер materials_spec.json и связанных PBR-карт между любыми из 6 станций:
    /// - OpenGL <-> DirectX Y-flip нормалей по таблице StationCapabilities
    /// - SpecGloss <-> MetalRough конвертация карт и скаляров
    /// - Упаковка / распаковка _ORM (UE5/ModKit/Max) <-> Unity _MaskMap (+ _MetallicSmoothness)
    /// </summary>
    public MaterialSpecConversionResult ConvertMaterialsSpecForStation(
        string sourceSpecPath,
        NodeType targetStation,
        string? outputDir = null,
        string? outputSpecPath = null,
        NodeType? sourceStationOverride = null,
        PbrWorkflow? targetWorkflowOverride = null,
        bool convertTextureFiles = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceSpecPath);
        if (!File.Exists(sourceSpecPath))
        {
            throw new FileNotFoundException($"Файл materials_spec.json не найден: {sourceSpecPath}", sourceSpecPath);
        }

        var rawJson = File.ReadAllText(sourceSpecPath);
        var rootObj = JsonNode.Parse(rawJson)?.AsObject()
            ?? throw new InvalidDataException($"Некорректный JSON в {sourceSpecPath}");

        var specDir = Path.GetDirectoryName(Path.GetFullPath(sourceSpecPath)) ?? Environment.CurrentDirectory;
        var resolvedOutSpecPath = !string.IsNullOrWhiteSpace(outputSpecPath)
            ? Path.GetFullPath(outputSpecPath)
            : Path.Combine(
                !string.IsNullOrWhiteSpace(outputDir) ? Path.GetFullPath(outputDir) : Path.Combine(specDir, $"Materials_{targetStation}"),
                "materials_spec.json");
        var resolvedOutDir = !string.IsNullOrWhiteSpace(outputDir)
            ? Path.GetFullPath(outputDir)
            : Path.GetDirectoryName(resolvedOutSpecPath) ?? specDir;
        Directory.CreateDirectory(resolvedOutDir);

        var sourceStationStr = TryGetNodeString(rootObj["sourceStation"]);
        var sourceStation = sourceStationOverride ?? ParseStationToken(sourceStationStr, NodeType.DAZ);
        var normalFmtStr = TryGetNodeString(rootObj["normalFormat"]);
        var sourceNormalConv = !string.IsNullOrWhiteSpace(normalFmtStr)
            ? DetectNormalMapConvention(normalFmtStr, sourceStation)
            : ResolveStationNormalConvention(sourceStation);
        var targetNormalConv = ResolveStationNormalConvention(targetStation);

        var materialsArr = rootObj["materials"] as JsonArray ?? [];
        var sourceWorkflow = DetectSpecWorkflow(rootObj, materialsArr);
        var targetWorkflow = targetWorkflowOverride is null or PbrWorkflow.Auto
            ? ResolveStationPbrWorkflow(targetStation)
            : targetWorkflowOverride.Value;

        var generatedFiles = new List<string>();
        var uniqueTextureOut = new List<string>();
        var normalCount = 0;
        var ormMaskCount = 0;
        var workflowCount = 0;

        void RegisterOutTex(string path)
        {
            var norm = path.Replace('\\', '/');
            if (!generatedFiles.Contains(norm, StringComparer.OrdinalIgnoreCase))
            {
                generatedFiles.Add(norm);
            }
            if (!uniqueTextureOut.Contains(norm, StringComparer.OrdinalIgnoreCase))
            {
                uniqueTextureOut.Add(norm);
            }
        }

        for (var idx = 0; idx < materialsArr.Count; idx++)
        {
            if (materialsArr[idx] is not JsonObject matObj)
            {
                continue;
            }

            var rawMatName = TryGetNodeString(matObj["name"]);
            var matPrefix = SanitizeToken(string.IsNullOrWhiteSpace(rawMatName) ? $"Material_{idx}" : rawMatName);
            var texturesObj = matObj["textures"] as JsonObject ?? new JsonObject();
            matObj["textures"] = texturesObj;

            // 1. Скалярное преобразование SpecGloss <-> MetalRough
            var scalarConverted = ConvertMaterialScalars(matObj, sourceWorkflow, targetWorkflow);
            if (scalarConverted)
            {
                workflowCount++;
            }

            // Поиск исходных путей текстур
            var diffuseFile = ResolveExistingTexturePath(texturesObj, ["diffuse", "baseColor", "albedo"], specDir);
            var specularFile = ResolveExistingTexturePath(texturesObj, ["specular", "specularColor"], specDir);
            var glossFile = ResolveExistingTexturePath(texturesObj, ["glossiness", "gloss"], specDir);
            var metallicFile = ResolveExistingTexturePath(texturesObj, ["metallic", "metalness"], specDir);
            var roughnessFile = ResolveExistingTexturePath(texturesObj, ["roughness", "rough"], specDir);
            var aoFile = ResolveExistingTexturePath(texturesObj, ["ao", "ambientOcclusion", "occlusion"], specDir);
            var normalFile = ResolveExistingTexturePath(texturesObj, ["normal", "normalMap", "bump"], specDir);
            var ormFile = ResolveExistingTexturePath(texturesObj, ["orm", "arm"], specDir);
            var maskMapFile = ResolveExistingTexturePath(texturesObj, ["maskMap", "unityMaskMap", "metallicSmoothness"], specDir);
            var opacityFile = ResolveExistingTexturePath(texturesObj, ["opacity", "opacityMask", "alpha", "mask", "cutout"], specDir);

            if (convertTextureFiles)
            {
                // 2. SpecGloss <-> MetalRough для карт
                if (sourceWorkflow != targetWorkflow ||
                    (targetWorkflow == PbrWorkflow.MetalRough && (specularFile is not null || glossFile is not null) && roughnessFile is null && metallicFile is null))
                {
                    if (targetWorkflow == PbrWorkflow.MetalRough && (diffuseFile is not null || specularFile is not null || glossFile is not null))
                    {
                        var (baseOut, roughOut, metalOut) = ConvertSpecGlossToMetalRoughMaps(
                            diffuseFile, specularFile, glossFile, resolvedOutDir, matPrefix);
                        diffuseFile = baseOut;
                        roughnessFile = roughOut;
                        metallicFile = metalOut;
                        texturesObj["diffuse"] = baseOut.Replace('\\', '/');
                        texturesObj["baseColor"] = baseOut.Replace('\\', '/');
                        texturesObj["roughness"] = roughOut.Replace('\\', '/');
                        texturesObj["metallic"] = metalOut.Replace('\\', '/');
                        RegisterOutTex(baseOut);
                        RegisterOutTex(roughOut);
                        RegisterOutTex(metalOut);
                        if (!scalarConverted)
                        {
                            workflowCount++;
                        }
                    }
                    else if (targetWorkflow == PbrWorkflow.SpecGloss && (diffuseFile is not null || metallicFile is not null || roughnessFile is not null))
                    {
                        var (diffOut, specOut, glossOut) = ConvertMetalRoughToSpecGlossMaps(
                            diffuseFile, metallicFile, roughnessFile, resolvedOutDir, matPrefix);
                        diffuseFile = diffOut;
                        specularFile = specOut;
                        glossFile = glossOut;
                        texturesObj["diffuse"] = diffOut.Replace('\\', '/');
                        texturesObj["specular"] = specOut.Replace('\\', '/');
                        texturesObj["glossiness"] = glossOut.Replace('\\', '/');
                        RegisterOutTex(diffOut);
                        RegisterOutTex(specOut);
                        RegisterOutTex(glossOut);
                        if (!scalarConverted)
                        {
                            workflowCount++;
                        }
                    }
                }

                // 3. Normal Map OpenGL <-> DirectX Y-flip
                if (normalFile is not null)
                {
                    var normOutName = targetStation == NodeType.Unity
                        ? $"T_{matPrefix}_Normal.png"
                        : $"T_{matPrefix}_N.png";
                    var normOut = Path.Combine(resolvedOutDir, normOutName);
                    var perMapSrcConv = DetectNormalMapConvention(normalFile, sourceStation);
                    if (!string.IsNullOrWhiteSpace(normalFmtStr) && perMapSrcConv == ResolveStationNormalConvention(sourceStation))
                    {
                        perMapSrcConv = sourceNormalConv;
                    }

                    if (ConvertNormalMapFormat(normalFile, normOut, targetNormalConv, perMapSrcConv))
                    {
                        normalCount++;
                    }
                    texturesObj["normal"] = normOut.Replace('\\', '/');
                    RegisterOutTex(normOut);
                }

                // 4. Упаковка / распаковка _ORM <-> Unity _MaskMap
                if (targetStation == NodeType.Unity)
                {
                    if (ormFile is not null && maskMapFile is null)
                    {
                        var maskOut = Path.Combine(resolvedOutDir, $"T_{matPrefix}_MaskMap.png");
                        var urpOut = Path.Combine(resolvedOutDir, $"T_{matPrefix}_MetallicSmoothness.png");
                        ConvertOrmToUnityMaskMap(ormFile, maskOut, urpOut);
                        texturesObj["maskMap"] = maskOut.Replace('\\', '/');
                        texturesObj["metallicSmoothness"] = urpOut.Replace('\\', '/');
                        texturesObj["orm"] = maskOut.Replace('\\', '/');
                        RegisterOutTex(maskOut);
                        RegisterOutTex(urpOut);
                        ormMaskCount++;
                    }
                    else if (maskMapFile is null && (aoFile is not null || roughnessFile is not null || glossFile is not null || metallicFile is not null))
                    {
                        var maskOut = Path.Combine(resolvedOutDir, $"T_{matPrefix}_MaskMap.png");
                        var urpOut = Path.Combine(resolvedOutDir, $"T_{matPrefix}_MetallicSmoothness.png");
                        SavePng(maskOut, PackUnityMaskMap(aoFile, roughnessFile, glossFile, metallicFile));
                        SavePng(urpOut, PackUnityUrpMetallicSmoothness(roughnessFile, glossFile, metallicFile));
                        texturesObj["maskMap"] = maskOut.Replace('\\', '/');
                        texturesObj["metallicSmoothness"] = urpOut.Replace('\\', '/');
                        texturesObj["orm"] = maskOut.Replace('\\', '/');
                        RegisterOutTex(maskOut);
                        RegisterOutTex(urpOut);
                        ormMaskCount++;
                    }
                }
                else if (targetStation is NodeType.Unreal or NodeType.ModKit or NodeType.Max3ds)
                {
                    if (maskMapFile is not null && ormFile is null)
                    {
                        var ormOut = Path.Combine(resolvedOutDir, $"T_{matPrefix}_ORM.png");
                        ConvertUnityMaskMapToOrm(maskMapFile, ormOut);
                        var unpacked = UnpackOrmChannels(ormOut, resolvedOutDir, $"T_{matPrefix}");
                        texturesObj["orm"] = ormOut.Replace('\\', '/');
                        RegisterOutTex(ormOut);
                        if (!string.IsNullOrWhiteSpace(unpacked.AoPath))
                        {
                            texturesObj["ao"] = unpacked.AoPath.Replace('\\', '/');
                            RegisterOutTex(unpacked.AoPath);
                        }
                        if (!string.IsNullOrWhiteSpace(unpacked.RoughnessPath))
                        {
                            texturesObj["roughness"] = unpacked.RoughnessPath.Replace('\\', '/');
                            RegisterOutTex(unpacked.RoughnessPath);
                        }
                        if (!string.IsNullOrWhiteSpace(unpacked.MetallicPath))
                        {
                            texturesObj["metallic"] = unpacked.MetallicPath.Replace('\\', '/');
                            RegisterOutTex(unpacked.MetallicPath);
                        }
                        ormMaskCount++;
                    }
                    else if (ormFile is null && (aoFile is not null || roughnessFile is not null || glossFile is not null || metallicFile is not null))
                    {
                        var ormOut = Path.Combine(resolvedOutDir, $"T_{matPrefix}_ORM.png");
                        SavePng(ormOut, PackOrmTexture(aoFile, roughnessFile, glossFile, metallicFile));
                        texturesObj["orm"] = ormOut.Replace('\\', '/');
                        RegisterOutTex(ormOut);
                        ormMaskCount++;
                    }
                }
                else if ((targetStation is NodeType.Blender or NodeType.DAZ) && (ormFile is not null || maskMapFile is not null) && roughnessFile is null && metallicFile is null)
                {
                    var unpacked = ormFile is not null
                        ? UnpackOrmChannels(ormFile, resolvedOutDir, $"T_{matPrefix}")
                        : UnpackUnityMaskMapChannels(maskMapFile!, resolvedOutDir, $"T_{matPrefix}");
                    if (!string.IsNullOrWhiteSpace(unpacked.AoPath))
                    {
                        texturesObj["ao"] = unpacked.AoPath.Replace('\\', '/');
                        RegisterOutTex(unpacked.AoPath);
                    }
                    if (!string.IsNullOrWhiteSpace(unpacked.RoughnessPath))
                    {
                        texturesObj["roughness"] = unpacked.RoughnessPath.Replace('\\', '/');
                        RegisterOutTex(unpacked.RoughnessPath);
                    }
                    if (!string.IsNullOrWhiteSpace(unpacked.MetallicPath))
                    {
                        texturesObj["metallic"] = unpacked.MetallicPath.Replace('\\', '/');
                        RegisterOutTex(unpacked.MetallicPath);
                    }
                    ormMaskCount++;
                }

                // Регистрируем существующие diffuse/opacity для итогового отчёта
                if (diffuseFile is not null) RegisterOutTex(diffuseFile);
                if (opacityFile is not null) RegisterOutTex(opacityFile);
            }
        }

        var targetCaps = StationCapabilities.ForStation(targetStation);
        rootObj["convertedFromStation"] = sourceStation.ToString();
        rootObj["sourceStation"] = targetStation.ToString().ToLowerInvariant();
        rootObj["targetStation"] = targetStation.ToString();
        rootObj["normalFormat"] = targetNormalConv.ToString();
        rootObj["workflow"] = targetWorkflow.ToString();
        rootObj["coordinateSystem"] = new JsonObject
        {
            ["upAxis"] = targetCaps.UpAxis,
            ["forwardAxis"] = targetCaps.ForwardAxis,
            ["unitScaleCm"] = targetCaps.UnitScaleCm
        };
        rootObj["materialsCount"] = materialsArr.Count;
        var texFilesNode = new JsonArray();
        foreach (var path in uniqueTextureOut)
        {
            texFilesNode.Add(path);
        }
        rootObj["textureFiles"] = texFilesNode;
        rootObj["textureFilesCount"] = uniqueTextureOut.Count;
        rootObj["specPath"] = resolvedOutSpecPath.Replace('\\', '/');

        var specDirOut = Path.GetDirectoryName(resolvedOutSpecPath);
        if (!string.IsNullOrWhiteSpace(specDirOut))
        {
            Directory.CreateDirectory(specDirOut);
        }
        File.WriteAllText(resolvedOutSpecPath, rootObj.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

        return new MaterialSpecConversionResult(
            MaterialCount: materialsArr.Count,
            NormalMapsConvertedCount: normalCount,
            OrmMaskMapConvertedCount: ormMaskCount,
            WorkflowConvertedCount: workflowCount,
            SourceNormalConvention: sourceNormalConv,
            TargetNormalConvention: targetNormalConv,
            SourceWorkflow: sourceWorkflow,
            TargetWorkflow: targetWorkflow,
            OutputSpecPath: resolvedOutSpecPath,
            OutputDir: resolvedOutDir,
            GeneratedFiles: generatedFiles);
    }

    private static string? TryGetNodeString(JsonNode? node)
        => node is JsonValue val && val.TryGetValue<string>(out var str) ? str : null;

    private static PbrWorkflow DetectSpecWorkflow(JsonObject rootObj, JsonArray materialsArr)
    {
        var wfStr = TryGetNodeString(rootObj["workflow"]);
        if (!string.IsNullOrWhiteSpace(wfStr))
        {
            if (wfStr.Contains("spec", StringComparison.OrdinalIgnoreCase) || wfStr.Contains("gloss", StringComparison.OrdinalIgnoreCase))
            {
                return PbrWorkflow.SpecGloss;
            }
            if (wfStr.Contains("metal", StringComparison.OrdinalIgnoreCase) || wfStr.Contains("rough", StringComparison.OrdinalIgnoreCase))
            {
                return PbrWorkflow.MetalRough;
            }
        }

        foreach (var node in materialsArr)
        {
            if (node is not JsonObject mat) continue;
            var hasSpecGloss = mat.ContainsKey("glossiness") || mat.ContainsKey("specularColor");
            var hasMetalRough = mat.ContainsKey("roughness") || mat.ContainsKey("metallic");
            if (hasSpecGloss && !hasMetalRough)
            {
                return PbrWorkflow.SpecGloss;
            }
            if (mat["textures"] is JsonObject tex
                && (tex.ContainsKey("glossiness") || tex.ContainsKey("specularColor"))
                && !tex.ContainsKey("roughness")
                && !tex.ContainsKey("metallic"))
            {
                return PbrWorkflow.SpecGloss;
            }
        }

        return PbrWorkflow.MetalRough;
    }

    private static bool ConvertMaterialScalars(JsonObject matObj, PbrWorkflow sourceWorkflow, PbrWorkflow targetWorkflow)
    {
        var changed = false;

        if (matObj.TryGetPropertyValue("roughness", out var rNode) && rNode is JsonValue && !matObj.ContainsKey("glossiness"))
        {
            var rVal = Math.Clamp(ReadJsonDouble(rNode, 0.5), 0.0, 1.0);
            matObj["glossiness"] = Math.Round(1.0 - rVal, 4);
        }
        else if (matObj.TryGetPropertyValue("glossiness", out var gNode) && gNode is JsonValue && !matObj.ContainsKey("roughness"))
        {
            var gVal = Math.Clamp(ReadJsonDouble(gNode, 0.5), 0.0, 1.0);
            matObj["roughness"] = Math.Round(1.0 - gVal, 4);
            changed = true;
        }

        if (targetWorkflow == PbrWorkflow.MetalRough && sourceWorkflow == PbrWorkflow.SpecGloss)
        {
            var baseCol = ReadJsonColor4(matObj["baseColor"] ?? matObj["diffuse"], [0.8, 0.8, 0.8, 1.0]);
            var specCol = ReadJsonColor4(matObj["specularColor"] ?? matObj["specular"], [0.23, 0.23, 0.23, 1.0]);
            var maxSpec = Math.Max(specCol[0], Math.Max(specCol[1], specCol[2]));
            var metallic = SolveMetallic(
                PerceivedBrightness(baseCol[0], baseCol[1], baseCol[2]),
                PerceivedBrightness(specCol[0], specCol[1], specCol[2]),
                1.0 - maxSpec,
                0.04);
            matObj["metallic"] = Math.Round(metallic, 4);
            changed = true;
        }
        else if (targetWorkflow == PbrWorkflow.SpecGloss && sourceWorkflow == PbrWorkflow.MetalRough)
        {
            var baseCol = ReadJsonColor4(matObj["baseColor"], [0.8, 0.8, 0.8, 1.0]);
            var metallic = Math.Clamp(ReadJsonDouble(matObj["metallic"], 0.0), 0.0, 1.0);
            var rough = Math.Clamp(ReadJsonDouble(matObj["roughness"], 0.5), 0.0, 1.0);
            matObj["glossiness"] = Math.Round(1.0 - rough, 4);
            matObj["specularColor"] = new JsonArray(
                Math.Round(0.04 * (1.0 - metallic) + baseCol[0] * metallic, 4),
                Math.Round(0.04 * (1.0 - metallic) + baseCol[1] * metallic, 4),
                Math.Round(0.04 * (1.0 - metallic) + baseCol[2] * metallic, 4),
                1.0);
            changed = true;
        }

        return changed;
    }

    private static double ReadJsonDouble(JsonNode? node, double fallback)
    {
        if (node is null) return fallback;
        try
        {
            return node.GetValue<double>();
        }
        catch
        {
            return double.TryParse(node.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : fallback;
        }
    }

    private static double[] ReadJsonColor4(JsonNode? node, double[] fallback)
    {
        if (node is JsonArray arr && arr.Count >= 3)
        {
            return
            [
                Math.Clamp(ReadJsonDouble(arr[0], fallback[0]), 0.0, 1.0),
                Math.Clamp(ReadJsonDouble(arr[1], fallback[1]), 0.0, 1.0),
                Math.Clamp(ReadJsonDouble(arr[2], fallback[2]), 0.0, 1.0),
                arr.Count > 3 ? Math.Clamp(ReadJsonDouble(arr[3], 1.0), 0.0, 1.0) : 1.0
            ];
        }
        if (node is JsonValue)
        {
            var v = Math.Clamp(ReadJsonDouble(node, fallback[0]), 0.0, 1.0);
            return [v, v, v, 1.0];
        }
        return fallback;
    }

    private static string? ResolveExistingTexturePath(JsonObject texturesObj, string[] candidateKeys, string baseDir)
    {
        foreach (var key in candidateKeys)
        {
            foreach (var kv in texturesObj)
            {
                if (!kv.Key.Equals(key, StringComparison.OrdinalIgnoreCase) || kv.Value is null)
                {
                    continue;
                }

                var rawPath = TryGetNodeString(kv.Value)?.Trim();
                if (string.IsNullOrWhiteSpace(rawPath) || rawPath.StartsWith("/Game/", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (File.Exists(rawPath))
                {
                    return rawPath;
                }

                var relCandidate = Path.Combine(baseDir, rawPath);
                if (File.Exists(relCandidate))
                {
                    return relCandidate;
                }

                var texSubCandidate = Path.Combine(baseDir, "Textures", Path.GetFileName(rawPath));
                if (File.Exists(texSubCandidate))
                {
                    return texSubCandidate;
                }
            }
        }
        return null;
    }

    private static NodeType ParseStationToken(string? raw, NodeType fallback)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return fallback;
        }
        if (Enum.TryParse<NodeType>(raw, ignoreCase: true, out var parsed))
        {
            return parsed;
        }
        return raw.Trim().ToLowerInvariant() switch
        {
            "daz" or "daz studio" => NodeType.DAZ,
            "blender" => NodeType.Blender,
            "max" or "3ds max" or "max3ds" => NodeType.Max3ds,
            "modkit" or "inzoi" or "inzoi modkit" => NodeType.ModKit,
            "ue5" or "unreal" or "unreal engine" => NodeType.Unreal,
            "unity" or "unity editor" => NodeType.Unity,
            _ => fallback
        };
    }

    private static byte[] LoadPixelsOrSolid(string? path, int width, int height, byte r, byte g, byte b, byte a)
    {
        var stride = width * 4;
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            var bmp = ResizeToNearestPowerOfTwo(LoadAsBgra32(path), width, height);
            var buf = new byte[height * stride];
            bmp.CopyPixels(buf, stride, 0);
            return buf;
        }

        var solid = new byte[height * stride];
        for (var off = 0; off < solid.Length; off += 4)
        {
            solid[off] = b;
            solid[off + 1] = g;
            solid[off + 2] = r;
            solid[off + 3] = a;
        }
        return solid;
    }

    private static void WriteGrayPixel(byte[] bgra, int off, byte value)
    {
        bgra[off] = value;
        bgra[off + 1] = value;
        bgra[off + 2] = value;
        bgra[off + 3] = 255;
    }

    private static void SaveGrayscalePng(string path, int width, int height, int stride, byte[] bgraPixels)
        => SavePng(path, CreateFrozenBitmap(width, height, stride, bgraPixels));

    private static BitmapSource CreateFrozenBitmap(int width, int height, int stride, byte[] bgraPixels)
    {
        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, bgraPixels, stride);
        bmp.Freeze();
        return bmp;
    }

    private static double SrgbByteToLinear(byte channel)
    {
        var c = channel / 255.0;
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    private static byte LinearToSrgbByte(double linear)
    {
        var c = Math.Clamp(linear, 0.0, 1.0);
        var srgb = c <= 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 1.0 / 2.4) - 0.055;
        return (byte)Math.Clamp((int)Math.Round(srgb * 255.0), 0, 255);
    }

    private static double PerceivedBrightness(double r, double g, double b)
        => Math.Sqrt(Math.Max(0.0, 0.299 * r * r + 0.587 * g * g + 0.114 * b * b));

    private static double SolveMetallic(double diffuseBrightness, double specularBrightness, double oneMinusSpecularStrength, double dielectricF0)
    {
        if (specularBrightness < dielectricF0)
        {
            return 0.0;
        }

        var a = dielectricF0;
        var b = (diffuseBrightness * oneMinusSpecularStrength / (1.0 - dielectricF0) + specularBrightness) - 2.0 * dielectricF0;
        var c = dielectricF0 - specularBrightness;
        var discriminant = Math.Max(b * b - 4.0 * a * c, 0.0);
        return Math.Clamp((-b + Math.Sqrt(discriminant)) / (2.0 * a), 0.0, 1.0);
    }

    private static void SavePng(string path, BitmapSource bitmap)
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

    private static string SanitizeToken(string raw)
    {
        var cleaned = Regex.Replace(raw.Trim(), @"[^A-Za-z0-9_]+", "_").Trim('_');
        return cleaned;
    }

    [GeneratedRegex(@"^T_.+_(D|N|ORM|M|Albedo|Normal|MaskMap|MetallicSmoothness|Alpha)$", RegexOptions.IgnoreCase)]
    private static partial Regex AlreadyConvertedRegex();
}
```

### `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs` (2782 строк)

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
    private readonly TexturePipelineService _texturePipeline = new();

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