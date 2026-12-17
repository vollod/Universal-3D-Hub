# Пакет задачи T-104

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-104",
  "turn": "agent",
  "base": "0f1f980",
  "round": 4,
  "bounces": 0,
  "updated": "2026-12-17T12:50:00-08:00",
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
      "status": "awaiting_windows_verify",
      "files": [
        "Scripts/UnityLiveBridge.cs"
      ],
      "requirements": "Без добавления команды exec! Реализовать action='capture_qa_views' (скрытая Camera -> RenderTexture -> PNG в +Y up с DestroyImmediate в finally), action='export_fbx' (через reflection UnityEditor.Formats.Fbx.Exporter с понятным статусом при отсутствии пакета, Undo для сцены) и action='validate_unity_asset' (проверка SkinnedMeshRenderer, Humanoid Avatar, Missing Scripts, розовых/InternalErrorShader материалов).",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release, проверка отсутствия exec в Scripts/UnityLiveBridge.cs"
    },
    {
      "id": "T-105",
      "title": "C# Матрица StationCapabilities и fallback через Blender headless",
      "status": "pending",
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
  "comment": "T-103 verified PASS on Windows (250/250 tests). T-104 implemented in Scripts/UnityLiveBridge.cs without exec (capture_qa_views via hidden Camera/RenderTexture with DestroyImmediate in finally, export_fbx via reflection ModelExporter with Undo group & packageMissing JSON, validate_unity_asset for SkinnedMeshRenderer/Humanoid/Missing Scripts/pink shaders) with clean patch handoff/tasks/T-104/diff.patch against 0f1f980; awaiting Windows verify.ps1."
}
```


## Задача

# T-104 — Unity Editor: `capture_qa_views`, `export_fbx` и `validate_unity_asset`

- **Статус:** `awaiting_windows_verify`
- **База:** `0f1f980`
- **Целевой файл:** `Scripts/UnityLiveBridge.cs`
- **Патч относительно `0f1f980`:** `handoff/tasks/T-104/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-104/diff.patch`)

## Цель
Добавить в `Scripts/UnityLiveBridge.cs` **без добавления команды `exec`**:
1. **`action = "capture_qa_views"`** (`CaptureQaViews` + `ComputeUnityQaBounds`):
   - создание скрытой временной `Camera` (`HideFlags.HideAndDontSave`), рендер 4 ракурсов (`front`, `side_r`, `back`, `top_3q`) через `RenderTexture` → `Texture2D.ReadPixels` → `EncodeToPNG()` в `outputDir`;
   - учёт осей Unity (`+Y up`, `+Z forward`, `unitScaleCm = 100.0`);
   - гарантированное восстановление `RenderTexture.active` и удаление временных `GameObject`, `RenderTexture`, `Texture2D` через `UnityEngine.Object.DestroyImmediate` в `finally`.
2. **`action = "export_fbx"`** (`ExportFbxViaReflection` + `FindUnityFbxExporterType`):
   - поиск `UnityEditor.Formats.Fbx.Exporter.ModelExporter` через reflection (`AppDomain.CurrentDomain.GetAssemblies()`);
   - понятный структурированный ответ при отсутствии пакета (`packageMissing: true`, `requiredPackage: "com.unity.formats.fbx"`);
   - вызов `ExportObjects` / `ExportObject` с `Undo.IncrementCurrentGroup()` / `Undo.CollapseUndoOperations(undoGroup)` и восстановлением `Selection.objects` в `finally`.
3. **`action = "validate_unity_asset"`** (`ValidateUnityAsset`):
   - проверка `SkinnedMeshRenderer` (`sharedMesh`, `bones`, `rootBone`), `Animator` / Humanoid `Avatar` (`isValid`, `isHuman`, `ModelImporter.animationType`), `Missing Scripts` (`GameObjectUtility.GetMonoBehavioursWithMissingScriptCount`), а также пустых слотов и розовых/битых шейдеров (`Hidden/InternalErrorShader`, `!shader.isSupported`).

## Критерии приёмки
1. В `Scripts/UnityLiveBridge.cs` полностью отсутствует команда `exec`.
2. `dotnet build Universal3DHub/Universal3DHub.sln -c Release`, `dotnet test Universal3DHub/Universal3DHub.sln -c Release` и `pwsh tools/verify.ps1` завершаются со статусом `STATUS: PASS`.



## Исходники


### `Scripts/UnityLiveBridge.cs` (строки 1-50 из 1192)

```csharp
// Universal 3D Hub — Live Command Bridge for Unity Editor (Stage 5)
//
// Установка в проекте Unity:
//   Скопируйте этот файл в папку Assets/Editor/UnityLiveBridge.cs вашего Unity-проекта.
//   Окно состояния: Window -> Universal 3D Hub -> Live Bridge (порт 127.0.0.1:17349).
//
// Возможности:
//   - Слушает TCP JSON-команды на 127.0.0.1:17349 (без конфликта с UE5 на 17348).
//   - Выполняет все операции Unity API строго в главном потоке через EditorApplication.update.
//   - Поддерживает: ping, inspect_scene, import_fbx_humanoid, setup_urp_hdrp_material, set_blendshapes.

#if UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Universal3DHub.UnityBridge
{
    [InitializeOnLoad]
    public static class HubLiveServer
    {
        public const string Host = "127.0.0.1";
        public const int Port = 17349;

        private sealed class PendingRequest
        {
            public string RawJson;
            public ManualResetEventSlim Done = new ManualResetEventSlim(false);
            public string ResponseJson;
        }

        private static TcpListener _listener;
        private static Thread _listenerThread;
        private static volatile bool _running;
        private static readonly ConcurrentQueue<PendingRequest> Queue = new ConcurrentQueue<PendingRequest>();

        public static bool IsRunning => _running;
        public static int CommandCount { get; private set; }
        public static string LastCommand { get; private set; } = "Ожидание команд...";

        static HubLiveServer()
```

### `Scripts/UnityLiveBridge.cs` (строки 455-990 из 1192)

```csharp
                if (idx < 0) return BuildResponse(false, "", $"BlendShape '{shapeName}' не найден на {go.name}.");

                Undo.RecordObject(smr, "Universal3DHub BlendShape");
                smr.SetBlendShapeWeight(idx, weight);
                return BuildResponse(true, $"BlendShape '{shapeName}' = {weight} на {go.name}", "");
            }

            if (action == "capture_qa_views")
            {
                return CaptureQaViews(dict);
            }

            if (action == "export_fbx")
            {
                return ExportFbxViaReflection(dict);
            }

            if (action == "validate_unity_asset")
            {
                return ValidateUnityAsset(dict);
            }

            return BuildResponse(false, "", $"Неизвестное действие Unity: {action}");
        }

        private static string CaptureQaViews(Dictionary<string, object> dict)
        {
            var outputDir = GetStr(dict, "outputDir", "");
            if (string.IsNullOrWhiteSpace(outputDir))
            {
                outputDir = Path.Combine(Path.GetTempPath(), "Universal3DHub_QA");
            }
            Directory.CreateDirectory(outputDir);

            var rawPrefix = GetStr(dict, "prefix", "qa");
            var prefixSb = new StringBuilder();
            foreach (var ch in rawPrefix)
            {
                prefixSb.Append(char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' ? ch : '_');
            }
            var prefix = prefixSb.ToString().Trim('_');
            if (string.IsNullOrEmpty(prefix)) prefix = "qa";

            var reqViews = new List<string>();
            if (dict.TryGetValue("views", out var vObj) && vObj is List<object> vList && vList.Count > 0)
            {
                foreach (var item in vList)
                {
                    if (item != null) reqViews.Add(item.ToString().Trim().ToLowerInvariant());
                }
            }
            if (reqViews.Count == 0)
            {
                reqViews.AddRange(new[] { "front", "side_r", "back", "top_3q" });
            }

            int width = 512;
            int height = 512;
            if (dict.TryGetValue("resolution", out var rObj) && rObj is List<object> rList && rList.Count >= 2)
            {
                width = Mathf.Clamp(Convert.ToInt32(rList[0]), 256, 1024);
                height = Mathf.Clamp(Convert.ToInt32(rList[1]), 256, 1024);
            }

            var targetName = GetStr(dict, "target", "");
            ComputeUnityQaBounds(targetName, out var center, out var radius);
            var dist = Mathf.Max(radius * 2.45f, 1.1f);

            // Unity: +Y up, +Z forward, +X right (метры, unitScaleCm = 100.0)
            var viewOffsets = new Dictionary<string, Vector3>(StringComparer.OrdinalIgnoreCase)
            {
                ["front"] = new Vector3(0f, 0f, dist),
                ["side_r"] = new Vector3(dist, 0f, 0f),
                ["back"] = new Vector3(0f, 0f, -dist),
                ["top_3q"] = new Vector3(dist * 0.65f, dist * 0.55f, dist * 0.65f),
            };

            var prevActiveRt = RenderTexture.active;
            GameObject camGo = null;
            RenderTexture rt = null;
            Texture2D tex = null;

            var renderedViews = new List<string>();
            var imagePaths = new List<string>();

            try
            {
                camGo = new GameObject("_Hub_QA_Cam")
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                var cam = camGo.AddComponent<Camera>();
                cam.enabled = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.18f, 0.2f, 0.24f, 1f);
                cam.fieldOfView = 45f;
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = Mathf.Max(100f, dist * 20f);

                rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                rt.Create();
                tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

                foreach (var viewKey in reqViews)
                {
                    if (!viewOffsets.TryGetValue(viewKey, out var offset)) continue;

                    camGo.transform.position = center + offset;
                    camGo.transform.LookAt(center, Vector3.up);

                    cam.targetTexture = rt;
                    RenderTexture.active = rt;
                    cam.Render();

                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();

                    var outPath = Path.Combine(outputDir, $"{prefix}_{viewKey}.png").Replace('\\', '/');
                    File.WriteAllBytes(outPath, tex.EncodeToPNG());
                    renderedViews.Add("{\"view\":" + JsonEscape(viewKey) + ",\"path\":" + JsonEscape(outPath) + "}");
                    imagePaths.Add(outPath);
                }
            }
            finally
            {
                RenderTexture.active = prevActiveRt;
                if (camGo != null)
                {
                    var camComp = camGo.GetComponent<Camera>();
                    if (camComp != null) camComp.targetTexture = null;
                    UnityEngine.Object.DestroyImmediate(camGo);
                }
                if (rt != null)
                {
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }
                if (tex != null)
                {
                    UnityEngine.Object.DestroyImmediate(tex);
                }
            }

            var dataJson = "{"
                + "\"outputDir\":" + JsonEscape(outputDir.Replace('\\', '/')) + ","
                + "\"views\":[" + string.Join(",", renderedViews) + "],"
                + "\"imagePaths\":" + JsonStringArray(imagePaths) + ","
                + "\"resolution\":[" + width + "," + height + "],"
                + "\"coordinateSystem\":{\"upAxis\":\"+Y\",\"forwardAxis\":\"+Z\",\"unitScaleCm\":100.0}"
                + "}";

            return BuildResponse(true, $"Снято {imagePaths.Count} QA-ракурсов Unity в {outputDir}.", "", dataJson);
        }

        private static void ComputeUnityQaBounds(string targetName, out Vector3 center, out float radius)
        {
            var targets = new List<GameObject>();
            if (!string.IsNullOrWhiteSpace(targetName))
            {
                var found = GameObject.Find(targetName);
                if (found != null) targets.Add(found);
            }
            if (targets.Count == 0 && Selection.activeGameObject != null)
            {
                targets.Add(Selection.activeGameObject);
            }
            if (targets.Count == 0)
            {
                targets.AddRange(UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects());
            }

            var hasBounds = false;
            var combined = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var root in targets)
            {
                if (root == null) continue;
                foreach (var r in root.GetComponentsInChildren<Renderer>(false))
                {
                    if (r == null || !r.enabled) continue;
                    var b = r.bounds;
                    if (b.size.sqrMagnitude <= 1e-8f) continue;
                    if (!hasBounds)
                    {
                        combined = b;
                        hasBounds = true;
                    }
                    else
                    {
                        combined.Encapsulate(b);
                    }
                }
            }

            if (hasBounds)
            {
                center = combined.center;
                radius = Mathf.Max(0.25f, combined.extents.magnitude);
                return;
            }

            center = new Vector3(0f, 0.9f, 0f);
            radius = 0.95f;
        }

        private static Type FindUnityFbxExporterType()
        {
            const string fullTypeName = "UnityEditor.Formats.Fbx.Exporter.ModelExporter";
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullTypeName, throwOnError: false);
                if (t != null) return t;
            }
            return null;
        }

        private static string ExportFbxViaReflection(Dictionary<string, object> dict)
        {
            var rawPath = GetStr(dict, "path", "");
            if (string.IsNullOrWhiteSpace(rawPath))
            {
                rawPath = GetStr(dict, "exportPath", "");
            }
            if (string.IsNullOrWhiteSpace(rawPath))
            {
                return BuildResponse(false, "", "Для export_fbx требуется параметр path.");
            }

            var exporterType = FindUnityFbxExporterType();
            if (exporterType == null)
            {
                const string missingData = "{\"packageMissing\":true,\"requiredPackage\":\"com.unity.formats.fbx\"}";
                return BuildResponse(
                    false,
                    "",
                    "Пакет Unity FBX Exporter (com.unity.formats.fbx / UnityEditor.Formats.Fbx.Exporter) не установлен в проекте Unity. Установите его через Package Manager или используйте Blender headless fallback.",
                    missingData);
            }

            var outPath = Path.GetFullPath(rawPath).Replace('\\', '/');
            var parentDir = Path.GetDirectoryName(outPath);
            if (!string.IsNullOrWhiteSpace(parentDir))
            {
                Directory.CreateDirectory(parentDir);
            }

            var targetName = GetStr(dict, "target", "");
            var assetPath = GetStr(dict, "assetPath", "");
            var exportTargets = new List<UnityEngine.Object>();

            if (!string.IsNullOrWhiteSpace(assetPath))
            {
                var mainAsset = AssetDatabase.LoadMainAssetAtPath(assetPath);
                if (mainAsset != null) exportTargets.Add(mainAsset);
            }
            if (exportTargets.Count == 0 && !string.IsNullOrWhiteSpace(targetName))
            {
                var go = GameObject.Find(targetName);
                if (go != null) exportTargets.Add(go);
            }
            if (exportTargets.Count == 0 && Selection.activeGameObject != null)
            {
                exportTargets.Add(Selection.activeGameObject);
            }
            if (exportTargets.Count == 0 && Selection.activeObject != null)
            {
                exportTargets.Add(Selection.activeObject);
            }
            if (exportTargets.Count == 0)
            {
                foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    if (root != null && root.GetComponent<Camera>() == null && root.GetComponent<Light>() == null)
                    {
                        exportTargets.Add(root);
                    }
                }
            }

            if (exportTargets.Count == 0)
            {
                return BuildResponse(false, "", "Не найден объект/ассет сцены Unity для export_fbx.");
            }

            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Universal3DHub Export FBX");
            var prevSelection = Selection.objects;

            try
            {
                object exportedRes = null;
                var exportObjectsMethod = exporterType.GetMethod(
                    "ExportObjects",
                    BindingFlags.Public | BindingFlags.Static,
                    null,
                    new[] { typeof(string), typeof(UnityEngine.Object[]) },
                    null);
                var exportObjectMethod = exporterType.GetMethod(
                    "ExportObject",
                    BindingFlags.Public | BindingFlags.Static,
                    null,
                    new[] { typeof(string), typeof(UnityEngine.Object) },
                    null);

                if (exportObjectsMethod != null && (exportTargets.Count > 1 || exportObjectMethod == null))
                {
                    exportedRes = exportObjectsMethod.Invoke(null, new object[] { outPath, exportTargets.ToArray() });
                }
                else if (exportObjectMethod != null)
                {
                    exportedRes = exportObjectMethod.Invoke(null, new object[] { outPath, exportTargets[0] });
                }
                else
                {
                    return BuildResponse(false, "", "В UnityEditor.Formats.Fbx.Exporter.ModelExporter не найдены методы ExportObject/ExportObjects.");
                }

                if (exportedRes == null && !File.Exists(outPath))
                {
                    return BuildResponse(false, "", $"ModelExporter не создал FBX-файл: {outPath}");
                }

                var dataJson = "{"
                    + "\"exportedPath\":" + JsonEscape(outPath) + ","
                    + "\"exportedCount\":" + exportTargets.Count + ","
                    + "\"primaryObject\":" + JsonEscape(exportTargets[0].name) + ","
                    + "\"fbxFormat\":\"Unity FbxExporter\","
                    + "\"coordinateSystem\":{\"upAxis\":\"+Y\",\"forwardAxis\":\"+Z\",\"unitScaleCm\":100.0}"
                    + "}";

                return BuildResponse(true, $"FBX экспортирован из Unity ({exportTargets[0].name}) -> {outPath}", "", dataJson);
            }
            catch (TargetInvocationException tie)
            {
                var msg = tie.InnerException != null ? tie.InnerException.Message : tie.Message;
                return BuildResponse(false, "", $"Ошибка Unity ModelExporter: {msg}");
            }
            finally
            {
                Selection.objects = prevSelection;
                Undo.CollapseUndoOperations(undoGroup);
            }
        }

        private static string ValidateUnityAsset(Dictionary<string, object> dict)
        {
            var targetName = GetStr(dict, "target", "");
            var assetPath = GetStr(dict, "assetPath", "");
            var requireHumanoid = !dict.ContainsKey("requireHumanoid") || Convert.ToBoolean(dict["requireHumanoid"]);

            var roots = new List<GameObject>();
            if (!string.IsNullOrWhiteSpace(assetPath))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (prefab != null) roots.Add(prefab);
            }
            if (roots.Count == 0 && !string.IsNullOrWhiteSpace(targetName))
            {
                var go = GameObject.Find(targetName);
                if (go != null) roots.Add(go);
            }
            if (roots.Count == 0 && Selection.activeGameObject != null)
            {
                roots.Add(Selection.activeGameObject);
            }
            if (roots.Count == 0)
            {
                roots.AddRange(UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects());
            }

            if (roots.Count == 0)
            {
                return BuildResponse(false, "", "Нет объектов для проверки validate_unity_asset.");
            }

            var issuesJson = new List<string>();
            int skinnedCount = 0;
            int brokenSkinnedCount = 0;
            int animatorCount = 0;
            bool hasValidHumanoidAvatar = false;
            int missingScriptsCount = 0;
            int pinkOrErrorMaterialCount = 0;
            int emptyMaterialSlotsCount = 0;

            void AddIssue(string code, string severity, string objName, string detail)
            {
                issuesJson.Add("{"
                    + "\"code\":" + JsonEscape(code) + ","
                    + "\"severity\":" + JsonEscape(severity) + ","
                    + "\"object\":" + JsonEscape(objName) + ","
                    + "\"detail\":" + JsonEscape(detail)
                    + "}");
            }

            if (!string.IsNullOrWhiteSpace(assetPath))
            {
                var mi = AssetImporter.GetAtPath(assetPath) as ModelImporter;
                if (mi != null && requireHumanoid && mi.animationType != ModelImporterAnimationType.Human)
                {
                    AddIssue("importer_not_humanoid", "warning", assetPath, $"ModelImporter.animationType={mi.animationType} (ожидался Humanoid).");
                }
            }

            foreach (var root in roots)
            {
                if (root == null) continue;

                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                {
                    int miss = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
                    if (miss > 0)
                    {
                        missingScriptsCount += miss;
                        AddIssue("missing_scripts", "error", tr.gameObject.name, $"Найдено Missing Scripts: {miss}");
                    }
                }

                foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    skinnedCount++;
                    if (smr.sharedMesh == null)
                    {
                        brokenSkinnedCount++;
                        AddIssue("missing_shared_mesh", "error", smr.gameObject.name, "SkinnedMeshRenderer.sharedMesh == null.");
                        continue;
                    }
                    if (smr.sharedMesh.bindposes != null && smr.sharedMesh.bindposes.Length > 0 && (smr.bones == null || smr.bones.Length == 0))
                    {
                        brokenSkinnedCount++;
                        AddIssue("missing_skin_bones", "error", smr.gameObject.name, "У SkinnedMeshRenderer отсутствует массив bones при наличии bindposes.");
                    }
                    if (smr.rootBone == null)
                    {
                        AddIssue("missing_root_bone", "warning", smr.gameObject.name, "У SkinnedMeshRenderer не назначена rootBone.");
                    }
                }

                foreach (var anim in root.GetComponentsInChildren<Animator>(true))
                {
                    animatorCount++;
                    if (anim.avatar == null)
                    {
                        AddIssue("missing_avatar", requireHumanoid ? "error" : "warning", anim.gameObject.name, "У Animator отсутствует Avatar.");
                        continue;
                    }
                    if (!anim.avatar.isValid)
                    {
                        AddIssue("invalid_avatar", "error", anim.gameObject.name, $"Avatar '{anim.avatar.name}' помечен невалидным.");
                        continue;
                    }
                    if (anim.avatar.isHuman)
                    {
                        hasValidHumanoidAvatar = true;
                    }
                    else if (requireHumanoid)
                    {
                        AddIssue("avatar_not_humanoid", "error", anim.gameObject.name, $"Avatar '{anim.avatar.name}' не является Humanoid.");
                    }
                }

                foreach (var ren in root.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = ren.sharedMaterials;
                    if (mats == null || mats.Length == 0)
                    {
                        emptyMaterialSlotsCount++;
                        AddIssue("no_materials", "warning", ren.gameObject.name, "У Renderer нет ни одного материала.");
                        continue;
                    }

                    for (int mIdx = 0; mIdx < mats.Length; mIdx++)
                    {
                        var mat = mats[mIdx];
                        if (mat == null)
                        {
                            emptyMaterialSlotsCount++;
                            AddIssue("empty_material_slot", "error", ren.gameObject.name, $"Пустой слот материала #{mIdx}.");
                            continue;
                        }
                        var shader = mat.shader;
                        var shaderName = shader != null ? shader.name : "";
                        bool isPink = shader == null
                            || shaderName == "Hidden/InternalErrorShader"
                            || shaderName.IndexOf("InternalErrorShader", StringComparison.OrdinalIgnoreCase) >= 0
                            || !shader.isSupported;
                        if (isPink)
                        {
                            pinkOrErrorMaterialCount++;
                            AddIssue("pink_or_error_shader", "error", $"{ren.gameObject.name}:{mat.name}", $"Розовый/битый шейдер: '{shaderName}'.");
                        }
                    }
                }
            }

            bool humanoidMissingOnRig = requireHumanoid && (skinnedCount > 0 || animatorCount > 0) && !hasValidHumanoidAvatar;
            if (humanoidMissingOnRig && animatorCount == 0)
            {
                AddIssue("missing_animator", "error", roots[0].name, "На персонаже с SkinnedMeshRenderer не найден Animator с Humanoid Avatar.");
            }

            bool passed = missingScriptsCount == 0
                && brokenSkinnedCount == 0
                && pinkOrErrorMaterialCount == 0
                && emptyMaterialSlotsCount == 0
                && !humanoidMissingOnRig;

            var dataJson = "{"
                + "\"passed\":" + (passed ? "true" : "false") + ","
                + "\"issueCount\":" + issuesJson.Count + ","
                + "\"skinnedMeshCount\":" + skinnedCount + ","
                + "\"brokenSkinnedMeshCount\":" + brokenSkinnedCount + ","
                + "\"animatorCount\":" + animatorCount + ","
                + "\"hasValidHumanoidAvatar\":" + (hasValidHumanoidAvatar ? "true" : "false") + ","
                + "\"missingScriptsCount\":" + missingScriptsCount + ","
                + "\"pinkOrErrorMaterialCount\":" + pinkOrErrorMaterialCount + ","
                + "\"emptyMaterialSlotsCount\":" + emptyMaterialSlotsCount + ","
                + "\"issues\":[" + string.Join(",", issuesJson) + "],"
                + "\"coordinateSystem\":{\"upAxis\":\"+Y\",\"forwardAxis\":\"+Z\",\"unitScaleCm\":100.0}"
                + "}";

            var summary = passed
                ? $"QA-проверка Unity пройдена (SkinnedMesh={skinnedCount}, Humanoid={hasValidHumanoidAvatar}, MissingScripts=0, PinkMats=0)."
                : $"QA-проверка Unity выявила проблемы ({issuesJson.Count}): MissingScripts={missingScriptsCount}, PinkMats={pinkOrErrorMaterialCount}, BrokenSMR={brokenSkinnedCount}, Humanoid={hasValidHumanoidAvatar}.";

            return BuildResponse(true, summary, "", dataJson);
        }

        private static Texture2D FindUnityTextureBySuffix(string folder, string suffix)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) return null;
            foreach (var file in Directory.GetFiles(folder, "*.png", SearchOption.TopDirectoryOnly))
            {
                if (Path.GetFileNameWithoutExtension(file).EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    var norm = file.Replace('\\', '/');
                    var idx = norm.IndexOf("/Assets/", StringComparison.OrdinalIgnoreCase);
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