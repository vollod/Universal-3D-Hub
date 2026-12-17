# Пакет задачи T-109

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-109",
  "turn": "agent",
  "base": "409b0d8",
  "round": 9,
  "bounces": 0,
  "updated": "2026-12-17T13:34:00-08:00",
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
      "status": "awaiting_windows_verify",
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
  "comment": "T-108 verified PASS on Windows (250/250 tests). T-109 implemented in Universal3DHub.Tests/{StationCapabilitiesAndModKitTests,DazScriptEs5LinterTests}.cs (StationCapabilities & Blender headless fallback, ContextLoader station filter, PrepareModKitPackageAsync DirectX normals/UCX/weights/report, Unity validate_unity_asset routing, and strict ES5 linter for Scripts/*.dsa + no-exec guard on UnityLiveBridge.cs) with clean patch handoff/tasks/T-109/diff.patch against 409b0d8; awaiting Windows verify.ps1."
}
```


## Задача

# T-109 — Юнит-тесты `StationCapabilities`, ModKit QA и ES5-линтер для DAZ

- **Статус:** `awaiting_windows_verify`
- **База:** `409b0d8` (`409b0d82e985ff8001e4261090907472348cd495`)
- **Целевые файлы:**
  - `Universal3DHub/Universal3DHub.Tests/StationCapabilitiesAndModKitTests.cs`
  - `Universal3DHub/Universal3DHub.Tests/DazScriptEs5LinterTests.cs`
- **Патч относительно `409b0d8`:** `handoff/tasks/T-109/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-109/diff.patch`)

## Цель
1. `StationCapabilitiesAndModKitTests.cs`:
   - проверить матрицу `StationCapabilities` для всех 6 станций (оси, масштаб, конвенция нормалей, запрет `exec` в Unity/ModKit);
   - проверить `ShouldFallbackToBlenderHeadless` и фильтр `StationCapabilities` только для активной станции в `ContextLoaderService`;
   - проверить `ModKitAdapter.PrepareModKitPackageAsync` (DirectX Y-инверсия `_N`, `_ORM`, POT, коллизии `UCX_`, `UV1`, лимит весов `<= 4` и запись `modkit_qa_report.json`);
   - проверить маршрутизацию `validate_unity_asset` и валидацию параметров `export_station_fbx` в `AiCopilotViewModel`.
2. `DazScriptEs5LinterTests.cs`:
   - автоматический тест-линтер строгого ES5 для `Scripts/*.dsa` (запрет `let`, `const`, `=>`, шаблонных строк `` `...` `` вне комментариев и строковых литералов) + проверка отсутствия команды `exec` в `Scripts/UnityLiveBridge.cs`.

## Критерии приёмки
1. `pwsh tools/verify.ps1` возвращает `STATUS: PASS` (0 warnings, 0 errors, все тесты зелёные).



## Исходники


### `Universal3DHub/Universal3DHub.Tests/StationCapabilitiesAndModKitTests.cs` (строки 1-350 из 483)

```csharp
using System.IO;
using System.Net;
using System.Net.Sockets;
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

public sealed class StationCapabilitiesAndModKitTests : IDisposable
{
    private readonly string _tempRoot;

    public StationCapabilitiesAndModKitTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"U3DH_ParityTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

    private static string ResolveWorkspaceRootWithDocs()
    {
        var bundledDocs = Path.Combine(AppContext.BaseDirectory, "Docs");
        if (Directory.Exists(bundledDocs)) return AppContext.BaseDirectory;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Docs"))) return dir.FullName;
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Папка Docs не найдена для тестов.");
    }

    private static string ResolveBoneMappingFileForTests()
    {
        var docsRoot = ResolveWorkspaceRootWithDocs();
        var candidate = Path.Combine(docsRoot, "bone_mapping.json");
        if (File.Exists(candidate)) return candidate;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var repoCandidate = Path.Combine(dir.FullName, "bone_mapping.json");
            if (File.Exists(repoCandidate)) return repoCandidate;
            dir = dir.Parent;
        }

        throw new FileNotFoundException("Файл bone_mapping.json не найден для тестов.");
    }

    [Fact]
    public void StationCapabilities_CoversAllSixStationsWithExpectedAxesAndExecRules()
    {
        var all = LiveBridgeService.GetAllStationCapabilities();
        Assert.Equal(6, all.Count);
        Assert.Contains(all, c => c.Station == NodeType.DAZ);
        Assert.Contains(all, c => c.Station == NodeType.Blender);
        Assert.Contains(all, c => c.Station == NodeType.Max3ds);
        Assert.Contains(all, c => c.Station == NodeType.ModKit);
        Assert.Contains(all, c => c.Station == NodeType.Unreal);
        Assert.Contains(all, c => c.Station == NodeType.Unity);

        var unity = LiveBridgeService.GetStationCapabilities(NodeType.Unity);
        Assert.False(unity.SupportsExec);
        Assert.True(unity.SupportsDirectExportFbx);
        Assert.True(unity.SupportsCaptureQaViews);
        Assert.True(unity.SupportsDirectSceneQa);
        Assert.Equal("+Y", unity.UpAxis);
        Assert.Equal(100.0, unity.UnitScaleCm);
        Assert.Equal("OpenGL", unity.NormalConvention);

        var modkit = LiveBridgeService.GetStationCapabilities(NodeType.ModKit);
        Assert.False(modkit.SupportsExec);
        Assert.False(modkit.SupportsDirectExportFbx);
        Assert.False(modkit.SupportsCaptureQaViews);
        Assert.False(modkit.SupportsDirectSceneQa);
        Assert.True(modkit.SupportsBlenderHeadlessFallback);
        Assert.Equal("+Z", modkit.UpAxis);
        Assert.Equal("DirectX", modkit.NormalConvention);
        Assert.Equal("export_modkit_fbx", modkit.BlenderFallbackExportAction);

        var ue5 = LiveBridgeService.GetStationCapabilities(NodeType.Unreal);
        Assert.True(ue5.SupportsExec);
        Assert.True(ue5.SupportsDirectExportFbx);
        Assert.True(ue5.SupportsCaptureQaViews);
        Assert.Equal("+Z", ue5.UpAxis);
        Assert.Equal(1.0, ue5.UnitScaleCm);
        Assert.Equal("DirectX", ue5.NormalConvention);

        var daz = LiveBridgeService.GetStationCapabilities(NodeType.DAZ);
        Assert.True(daz.SupportsExec);
        Assert.Equal("+Y", daz.UpAxis);
        Assert.Equal("OpenGL", daz.NormalConvention);

        Assert.Null(StationCapabilities.ForContext(CopilotContext.General));
        Assert.NotNull(StationCapabilities.ForContext(CopilotContext.Blender));
    }

    [Fact]
    public void ShouldFallbackToBlenderHeadless_RespectsCapabilityMatrixAndOfflineErrors()
    {
        var fakeBlenderExe = Path.Combine(_tempRoot, "blender.exe");
        var fakeBlendScene = Path.Combine(_tempRoot, "scene.blend");
        File.WriteAllText(fakeBlenderExe, string.Empty);
        File.WriteAllText(fakeBlendScene, string.Empty);

        var settings = new AppSettings
        {
            BlenderExePath = fakeBlenderExe
        };
        var headlessCtx = new BlenderHeadlessContext(SceneBlendPath: fakeBlendScene);

        // ModKit не имеет прямых capture_qa_views/export_fbx/validate_scene_qa -> автоматический fallback в Blender headless
        Assert.True(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.ModKit, "capture_qa_views", null, settings, headlessCtx));
        Assert.True(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.ModKit, "export_fbx", null, settings, headlessCtx));
        Assert.True(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.ModKit, "validate_scene_qa", null, settings, headlessCtx));
        Assert.False(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.ModKit, "exec", null, settings, headlessCtx));

        // Unity export_fbx без установленного com.unity.formats.fbx (packageMissing) -> fallback даже без локального .blend
        var packageMissingRes = new LiveExecutionResult(false, string.Empty, "Пакет Unity FBX Exporter не установлен", "{\"packageMissing\":true}");
        Assert.True(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.Unity, "export_fbx", packageMissingRes, settings, null));
        Assert.False(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.Unity, "exec", packageMissingRes, settings, headlessCtx));

        // UE5 офлайн при наличии .blend контекста -> fallback, но при успешном прямом ответе или без контекста -> false
        var offlineUe5Res = new LiveExecutionResult(false, string.Empty, "Нет подключения к порту 17348");
        var okUe5Res = new LiveExecutionResult(true, "OK", string.Empty);
        Assert.True(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.Unreal, "export_fbx", offlineUe5Res, settings, headlessCtx));
        Assert.False(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.Unreal, "export_fbx", offlineUe5Res, settings, null));
        Assert.False(LiveBridgeService.ShouldFallbackToBlenderHeadless(NodeType.Unreal, "export_fbx", okUe5Res, settings, headlessCtx));
    }

    [Fact]
    public void ContextLoader_BuildCopilotSystemPrompt_InjectsOnlyActiveStationCapabilities()
    {
        var docsRoot = ResolveWorkspaceRootWithDocs();
        var settings = new AppSettings { WorkspaceRoot = docsRoot };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var unityPrompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Unity,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true);

        Assert.Contains("ПРОФИЛЬ АКТИВНОЙ СТАНЦИИ (Unity Editor / Unity)", unityPrompt, StringComparison.Ordinal);
        Assert.Contains("upAxis=+Y, forwardAxis=+Z, 1 unit = 100 cm, нормали=OpenGL", unityPrompt, StringComparison.Ordinal);
        Assert.Contains("validate_unity_asset", unityPrompt, StringComparison.Ordinal);
        Assert.Contains("export_station_fbx", unityPrompt, StringComparison.Ordinal);
        Assert.Contains("capture_qa_views", unityPrompt, StringComparison.Ordinal);
        Assert.Contains("ОГРАНИЧЕНИЕ: Прямое выполнение произвольного кода (exec)", unityPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain("ПРОФИЛЬ АКТИВНОЙ СТАНЦИИ (Unreal Engine 5", unityPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain("ПРОФИЛЬ АКТИВНОЙ СТАНЦИИ (DAZ Studio", unityPrompt, StringComparison.Ordinal);

        var generalPrompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.General,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true);

        Assert.DoesNotContain("ПРОФИЛЬ АКТИВНОЙ СТАНЦИИ (", generalPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PrepareModKitPackageAsync_ConvertsDirectXNormals_ValidatesUcx_AndWritesQaReport()
    {
        var jobDir = Path.Combine(_tempRoot, "JobModKitPass");
        var texDir = Path.Combine(jobDir, "Textures");
        var modKitDir = Path.Combine(_tempRoot, "ModKitProjects");
        Directory.CreateDirectory(texDir);

        var fbxPath = Path.Combine(jobDir, "BenchProp.fbx");
        File.WriteAllText(
            fbxPath,
            """
            ; FBX 7.4.0 project file
            Model: 1001, "Model::root", "Null" {
                Properties70: {
                    P: "Lcl Translation", "Lcl Translation", "", "A", 0, 0, 0
                }
            }
            Model: 1002, "Model::BenchProp", "Mesh" {
            }
            Model: 1003, "Model::UCX_BenchProp", "Mesh" {
            }
            LayerElementUV: 0 { Name: "UVChannel_0" }
            LayerElementUV: 1 { Name: "UVChannel_1" }
            """,
            Encoding.UTF8);

        CreateSolidPng(Path.Combine(texDir, "Bench_diffuse.png"), 180, 140, 100, size: 512);
        CreateSolidPng(Path.Combine(texDir, "Bench_normal.png"), 128, 200, 255, size: 512); // OpenGL G=200 -> DirectX G=55
        CreateSolidPng(Path.Combine(texDir, "Bench_ao.png"), 210, 210, 210, size: 512);
        CreateSolidPng(Path.Combine(texDir, "Bench_roughness.png"), 110, 110, 110, size: 512);
        CreateSolidPng(Path.Combine(texDir, "Bench_metallic.png"), 30, 30, 30, size: 512);

        var wsDir = Path.Combine(_tempRoot, "WsPass");
        var settings = new AppSettings
        {
            WorkspaceRoot = wsDir,
            ModKitProjectsDir = modKitDir,
            MaxBoneInfluencesPerVertex = 4,
            AutoConvertTexturesToUe5Pbr = true
        };
        var outboxDir = settings.OutboxDir;

        var manifest = new PipelineManifest
        {
            JobId = "TestJob109",
            AssetName = "BenchProp",
            AssetType = AssetType.StaticProp,
            Direction = TransferDirection.ToModKit,
            CurrentSkeleton = SkeletonType.Ue5Mannequin,
            TargetSkeleton = SkeletonType.InzoiBase,
            FbxFilePath = fbxPath,
            TexturesDir = texDir,
            MaterialSlots = ["MI_Wood_Base"]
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
        var result = await adapter.PrepareModKitPackageAsync(
            ctx,
            new ModKitPrepareOptions(
                ConvertTextures: true,
                RunBlenderHeadlessPass: false,
                RequireUcxCollisionForStaticProp: true,
                RequireUv1: true,
                FailOnErrors: true));

        Assert.True(result.Ok);
        Assert.NotNull(result.Report);
        Assert.True(result.Report!.Passed);
        Assert.Equal(0, result.Report.ErrorCount);
        Assert.True(result.Report.Checks.HasRootBone);
        Assert.True(result.Report.Checks.RootAtOrigin);
        Assert.True(result.Report.Checks.HasUv1);
        Assert.True(result.Report.Checks.HasUcxCollision);
        Assert.Contains("UCX_BenchProp", result.Report.Checks.UcxMeshNames);
        Assert.True(result.Report.Checks.DirectXNormalsVerified);
        Assert.Equal("DirectX", result.Report.Checks.NormalFormat);
        Assert.True(result.Report.Checks.HasDiffuseD);
        Assert.True(result.Report.Checks.HasOrm);
        Assert.Empty(result.Report.Checks.NonPowerOfTwoTextures);

        Assert.True(File.Exists(result.StagedFbxPath));
        Assert.True(File.Exists(result.ReportPath));
        var outboxReport = Path.Combine(outboxDir, "Job_TestJob109", "modkit_qa_report.json");
        Assert.True(File.Exists(outboxReport));

        var stagedNormal = Path.Combine(result.TexturesDir, "T_BenchProp_N.png");
        Assert.True(File.Exists(stagedNormal));
        var (_, ng, _, _) = ReadTopLeftPixel(stagedNormal);
        Assert.Equal(55, ng);
    }

    [Fact]
    public async Task PrepareModKitPackageAsync_FlagsMissingUcxCollisionUv1AndExcessiveWeights()
    {
        var jobDir = Path.Combine(_tempRoot, "JobModKitFail");
        var texDir = Path.Combine(jobDir, "Textures");
        var modKitDir = Path.Combine(_tempRoot, "ModKitProjectsFail");
        Directory.CreateDirectory(texDir);

        var fbxPath = Path.Combine(jobDir, "ChairNoUcx.fbx");
        File.WriteAllText(
            fbxPath,
            """
            ; FBX 7.4.0 project file
            Model: 2001, "Model::ChairNoUcx", "Mesh" {
            }
            LayerElementUV: 0 { Name: "UVChannel_0" }
            """,
            Encoding.UTF8);

        var settings = new AppSettings
        {
            WorkspaceRoot = Path.Combine(_tempRoot, "WsFail"),
            ModKitProjectsDir = modKitDir,
            MaxBoneInfluencesPerVertex = 4
        };

        var ctx = new JobContext
        {
            JobDirectory = jobDir,
            ManifestPath = Path.Combine(jobDir, "manifest.json"),
            Manifest = new PipelineManifest
            {
                JobId = "TestFail109",
                AssetName = "ChairNoUcx",
                AssetType = AssetType.StaticProp,
                Direction = TransferDirection.ToModKit,
                TargetSkeleton = SkeletonType.InzoiBase,
                FbxFilePath = fbxPath,
                TexturesDir = texDir,
                MaterialSlots = ["Invalid Slot Name"]
            },
            Settings = settings,
            Log = _ => { },
            ReportCliError = _ => { }
        };

        var adapter = new ModKitAdapter();
        var result = await adapter.PrepareModKitPackageAsync(
            ctx,
            new ModKitPrepareOptions(
                ConvertTextures: false,
                RunBlenderHeadlessPass: false,
                RequireUcxCollisionForStaticProp: true,
                RequireUv1: true,
                FailOnErrors: true,
                KnownHasUv1: false,
                KnownMaxBoneInfluences: 6,
                KnownWeightsNormalized: false));

        Assert.False(result.Ok);
        Assert.NotNull(result.Report);
        Assert.False(result.Report!.Passed);
        Assert.True(result.Report.ErrorCount >= 4);
        Assert.Contains(result.Report.Issues, i => i.Code == "missing_ucx_collision");
        Assert.Contains(result.Report.Issues, i => i.Code == "missing_uv1_lightmap");
        Assert.Contains(result.Report.Issues, i => i.Code == "bone_influences_exceed_4");
        Assert.Contains(result.Report.Issues, i => i.Code == "invalid_material_slots");
        Assert.True(File.Exists(result.ReportPath));
    }

    [Fact]
    public async Task ExecuteAgentToolJsonAsync_RoutesValidateUnityAssetAndRejectsExportWithoutPath()
    {
        var docsRoot = ResolveWorkspaceRootWithDocs();
        var mappingPath = ResolveBoneMappingFileForTests();
        var receivedActions = new List<string>();

        using var listener = new TcpListener(IPAddress.Loopback, 0);
```

### `Universal3DHub/Universal3DHub.Tests/DazScriptEs5LinterTests.cs` (строки 1-160 из 189)

```csharp
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace Universal3DHub.Tests;

public sealed partial class DazScriptEs5LinterTests
{
    public sealed record Es5Violation(int LineNumber, string Token, string LineText);

    private static string ResolveRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Scripts", "daz_live_exec.dsa")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Папка Scripts не найдена в дереве репозитория.");
    }

    public static IReadOnlyList<Es5Violation> FindEs5Violations(string scriptSource)
    {
        if (string.IsNullOrEmpty(scriptSource))
        {
            return [];
        }

        // Удаляем // и /* */ комментарии и строковые литералы ("...", '...'), сохраняя номера строк.
        var stripped = new StringBuilder(scriptSource.Length);
        var i = 0;
        var n = scriptSource.Length;
        while (i < n)
        {
            var c = scriptSource[i];
            var next = i + 1 < n ? scriptSource[i + 1] : '\0';

            if (c == '/' && next == '/')
            {
                while (i < n && scriptSource[i] != '\n')
                {
                    i++;
                }
                continue;
            }

            if (c == '/' && next == '*')
            {
                i += 2;
                while (i < n)
                {
                    if (scriptSource[i] == '\n')
                    {
                        stripped.Append('\n');
                    }
                    else if (scriptSource[i] == '*' && i + 1 < n && scriptSource[i + 1] == '/')
                    {
                        i += 2;
                        break;
                    }
                    i++;
                }
                continue;
            }

            if (c is '"' or '\'')
            {
                var quote = c;
                stripped.Append(' ');
                i++;
                while (i < n)
                {
                    if (scriptSource[i] == '\\')
                    {
                        i += 2;
                        continue;
                    }
                    if (scriptSource[i] == '\n')
                    {
                        stripped.Append('\n');
                        i++;
                        break;
                    }
                    if (scriptSource[i] == quote)
                    {
                        i++;
                        break;
                    }
                    i++;
                }
                continue;
            }

            stripped.Append(c);
            i++;
        }

        var violations = new List<Es5Violation>();
        var lines = stripped.ToString().Split('\n');
        for (var idx = 0; idx < lines.Length; idx++)
        {
            var line = lines[idx];
            var mLetConst = LetConstRegex().Match(line);
            if (mLetConst.Success)
            {
                violations.Add(new Es5Violation(idx + 1, mLetConst.Value, line.Trim()));
            }
            if (line.Contains("=>", StringComparison.Ordinal))
            {
                violations.Add(new Es5Violation(idx + 1, "=>", line.Trim()));
            }
            if (line.Contains('`', StringComparison.Ordinal))
            {
                violations.Add(new Es5Violation(idx + 1, "`", line.Trim()));
            }
        }

        return violations;
    }

    [Fact]
    public void DazLiveExecScript_HasZeroEs5Violations_AndIncludesT101Actions()
    {
        var repoRoot = ResolveRepoRoot();
        var dazScripts = Directory.GetFiles(Path.Combine(repoRoot, "Scripts"), "*.dsa", SearchOption.TopDirectoryOnly);
        Assert.NotEmpty(dazScripts);

        foreach (var scriptPath in dazScripts)
        {
            var source = File.ReadAllText(scriptPath, Encoding.UTF8);
            var violations = FindEs5Violations(source);
            Assert.True(
                violations.Count == 0,
                $"Найдены запрещённые ES6+ конструкции в {Path.GetFileName(scriptPath)}: " +
                string.Join("; ", violations.Select(v => $"строка {v.LineNumber} ({v.Token}): {v.LineText}")));
        }

        var mainDazScript = File.ReadAllText(Path.Combine(repoRoot, "Scripts", "daz_live_exec.dsa"), Encoding.UTF8);
        Assert.Contains("\"export_fbx\"", mainDazScript, StringComparison.Ordinal);
        Assert.Contains("nonZeroMorphs", mainDazScript, StringComparison.Ordinal);
        Assert.Contains("daz_heartbeat.txt", mainDazScript, StringComparison.Ordinal);
        Assert.Contains("beginUndo", mainDazScript, StringComparison.Ordinal);
    }

    [Fact]
    public void UnityLiveBridge_DoesNotExposeArbitraryExecCommand()
    {
        var repoRoot = ResolveRepoRoot();
        var unityBridgePath = Path.Combine(repoRoot, "Scripts", "UnityLiveBridge.cs");
        Assert.True(File.Exists(unityBridgePath));

        var source = File.ReadAllText(unityBridgePath, Encoding.UTF8);
        Assert.DoesNotContain("cmd == \"exec\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("action == \"exec\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("case \"exec\"", source, StringComparison.Ordinal);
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