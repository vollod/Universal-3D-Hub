# Пакет задачи T-118

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-118",
  "turn": "agent",
  "base": "a1c29a5",
  "round": 18,
  "bounces": 0,
  "updated": "2026-12-18T03:57:30-08:00",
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
  "comment": "T-118 implemented in Scripts/UnityLiveBridge.cs (strictly without exec): extended import_fbx_humanoid with bone_mapping.json -> HumanDescription remapping, added import_animation_clip (Source Avatar + loopTime/rootMotion clips), create_prefab_from_selection (auto Capsule/Box Collider + _LOD0..N LODGroup), and ApplyMaterialProfileAndRenderState (Alpha Clip _AlphaClip/_Cutoff, Double-Sided _Cull=0/_DoubleSidedEnable, Skin SSS + setup_material_profile); patch handoff/tasks/T-118/diff.patch awaiting Windows verify.ps1."
}
```


## Задача

# T-118 — Unity: Humanoid bone remapping, `import_animation_clip`, Prefab и волосы/кожа

- **Цель:** Расширить `Scripts/UnityLiveBridge.cs` полноценным маппингом костей в `HumanDescription` из `bone_mapping.json`, импортом анимационных клипов (`import_animation_clip`), сборкой Prefab с коллайдером и `LODGroup` (`create_prefab_from_selection`), а также профилями материалов **Alpha Clip / Double-Sided / Skin** (`setup_urp_hdrp_material`, `apply_materials_spec`, `setup_material_profile`).
- **Ограничения безопасности:** Строго **без `exec`** (`cmd == "exec"` / `action == "exec"` / `case "exec"` запрещены).

## Что реализовано

1. **`import_fbx_humanoid` → `ImportFbxHumanoid` + `bone_mapping.json` → `HumanDescription`:**
   - Автоматический поиск `bone_mapping.json` (или явный `boneMappingPath`), парсинг `targetProfiles.UnityHumanoid.canonicalToTargetMap` и всех профилей DAZ G1–G9 (`profiles.*.primaryPairs`), плюс встроенная fallback-таблица и `boneMap`-переопределения.
   - Штрафы `ComputeBonePenalty` гарантируют приоритет основных анатомических костей над twist/corrective/metacarpal/secondary узлами; сборка `HumanBone[]` по `HumanTrait.BoneName` + повторный `SaveAndReimport()`.
2. **`import_animation_clip` (алиас `import_animation_fbx`):**
   - Импорт FBX с анимацией (`globalScale = 0.01f`, `Humanoid` / `Generic`), привязка `sourceAvatar` по `avatarPath` или активному `Animator` сцены, настройка `loopTime` и флагов Root Motion (`lockRootRotation`, `lockRootHeightY`, `lockRootPositionXZ`), отчёт по всем `AnimationClip`.
3. **`create_prefab_from_selection` (алиас `create_prefab`):**
   - Построение `CapsuleCollider` (для персонажей с `Animator`/`SkinnedMeshRenderer`) или `BoxCollider` по точным локальным границам мешей, добавление `LODGroup` (с авто-группировкой `_LOD0.._LODN` рендереров), сохранение префаба через `PrefabUtility.SaveAsPrefabAssetAndConnect` под `Undo`.
4. **Профили материалов `Alpha Clip / Double-Sided / Skin`:**
   - `ApplyMaterialProfileAndRenderState` выставляет `_AlphaClip` / `_ALPHATEST_ON` / `_Cutoff` (`alphaCutoff`), двусторонний рендер (`_Cull = 0`, `_DoubleSidedEnable`, `_DOUBLESIDED_ON`, `doubleSidedGI`) и параметры кожи (`_SubsurfaceMask`, `_TransmissionMask`, ограничение `_Smoothness`), поддерживает `setup_material_profile`, `setup_urp_hdrp_material` и пер-слотовую загрузку текстур в `apply_materials_spec`.



## Исходники


### `Scripts/UnityLiveBridge.cs` (2707 строк)

```csharp
// Universal 3D Hub — Live Bridge for Unity Editor (Stage 5)
//
// Установка в проекте Unity:
//   Скопируйте этот файл в папку Assets/Editor/UnityLiveBridge.cs вашего Unity-проекта.
//   Окно состояния: Window -> Universal 3D Hub -> Live Bridge (порт 127.0.0.1:17349).
//
// Возможности:
//   - Слушает TCP JSON-команды на 127.0.0.1:17349 (без конфликта с UE5 на 17348).
//   - Выполняет все операции Unity API строго в главном потоке через EditorApplication.update.
//   - Поддерживает: ping, inspect_scene, import_fbx_humanoid (bone_mapping.json -> HumanDescription),
//     import_animation_clip, create_prefab_from_selection (Collider + LODGroup),
//     setup_urp_hdrp_material / apply_materials_spec / setup_material_profile (Alpha Clip / Double-Sided / Skin),
//     set_blendshapes, capture_scene_pose_hierarchy, apply_baked_animation,
//     capture_qa_views, export_fbx, validate_unity_asset.

#if UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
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
        {
            Start();
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Stop;
        }

        public static void Start()
        {
            if (_running) return;
            try
            {
                _running = true;
                _listener = new TcpListener(IPAddress.Parse(Host), Port);
                _listener.Start();

                _listenerThread = new Thread(AcceptLoop) { IsBackground = true };
                _listenerThread.Start();

                EditorApplication.update -= DrainMainThreadQueue;
                EditorApplication.update += DrainMainThreadQueue;
                Debug.Log($"[Universal3DHub] Unity Live Bridge запущен на {Host}:{Port}");
            }
            catch (Exception ex)
            {
                _running = false;
                Debug.LogWarning($"[Universal3DHub] Не удалось запустить Unity Live Bridge на :{Port}: {ex.Message}");
            }
        }

        public static void Stop()
        {
            _running = false;
            EditorApplication.update -= DrainMainThreadQueue;
            try { _listener?.Stop(); } catch { /* ignore */ }
            _listener = null;
        }

        private static void AcceptLoop()
        {
            while (_running && _listener != null)
            {
                try
                {
                    var client = _listener.AcceptTcpClient();
                    var t = new Thread(() => HandleClient(client)) { IsBackground = true };
                    t.Start();
                }
                catch
                {
                    if (!_running) break;
                    Thread.Sleep(50);
                }
            }
        }

        private static void HandleClient(TcpClient client)
        {
            using (client)
            using (var stream = client.GetStream())
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                try
                {
                    var line = reader.ReadLine();
                    if (string.IsNullOrWhiteSpace(line)) return;

                    var req = new PendingRequest { RawJson = line };
                    Queue.Enqueue(req);

                    if (!req.Done.Wait(120000))
                    {
                        req.ResponseJson = "{\"ok\":false,\"output\":\"\",\"error\":\"Таймаут выполнения в главном потоке Unity.\"}";
                    }

                    var outBytes = Encoding.UTF8.GetBytes((req.ResponseJson ?? "{\"ok\":false,\"error\":\"Empty\"}") + "\n");
                    stream.Write(outBytes, 0, outBytes.Length);
                    stream.Flush();
                }
                catch (Exception ex)
                {
                    var err = "{\"ok\":false,\"output\":\"\",\"error\":" + JsonEscape(ex.Message) + "}\n";
                    var bytes = Encoding.UTF8.GetBytes(err);
                    stream.Write(bytes, 0, bytes.Length);
                }
            }
        }

        private static void DrainMainThreadQueue()
        {
            while (Queue.TryDequeue(out var req))
            {
                try
                {
                    req.ResponseJson = ExecuteOnMainThread(req.RawJson);
                }
                catch (Exception ex)
                {
                    req.ResponseJson = "{\"ok\":false,\"output\":\"\",\"error\":" + JsonEscape(ex.Message) + "}";
                }
                finally
                {
                    req.Done.Set();
                }
            }
        }

        private static string ExecuteOnMainThread(string rawJson)
        {
            var dict = MiniJson.Deserialize(rawJson) as Dictionary<string, object>;
            if (dict == null)
            {
                return BuildResponse(false, "", "Некорректный JSON-запрос.");
            }

            var cmd = GetStr(dict, "cmd", "ping").ToLowerInvariant();
            if (cmd == "ping")
            {
                return BuildResponse(true, $"Unity {Application.unityVersion} готов (:{Port}).", "");
            }

            if (cmd == "inspect_scene")
            {
                CommandCount++;
                LastCommand = "inspect_scene";
                return InspectScene();
            }

            if (cmd == "action")
            {
                var action = GetStr(dict, "action", "").ToLowerInvariant();
                CommandCount++;
                LastCommand = action;
                return ExecuteAction(action, dict);
            }

            return BuildResponse(false, "", $"Неизвестная команда Unity Bridge: {cmd}");
        }

        private static string InspectScene()
        {
            var pipeline = DetectRenderPipeline();
            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            var sbObjs = new List<string>();
            var animators = new List<string>();
            var blendShapeSummary = new List<string>();

            foreach (var root in roots)
            {
                sbObjs.Add(root.name);
                foreach (var anim in root.GetComponentsInChildren<Animator>(true))
                {
                    var isHuman = anim.avatar != null && anim.avatar.isHuman;
                    animators.Add($"{anim.gameObject.name}(Human={isHuman})");
                }
                foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (smr.sharedMesh != null && smr.sharedMesh.blendShapeCount > 0)
                    {
                        blendShapeSummary.Add($"{smr.gameObject.name}:{smr.sharedMesh.blendShapeCount}");
                    }
                }
            }

            var packages = new List<string>();
            var manifestFile = Path.Combine(Directory.GetCurrentDirectory(), "Packages", "manifest.json");
            if (File.Exists(manifestFile))
            {
                var parsed = MiniJson.Deserialize(File.ReadAllText(manifestFile)) as Dictionary<string, object>;
                if (parsed != null && parsed.TryGetValue("dependencies", out var depsObj) && depsObj is Dictionary<string, object> deps)
                {
                    foreach (var kv in deps)
                    {
                        packages.Add($"{kv.Key}@{kv.Value}");
                    }
                }
            }

            var dataJson = "{"
                + "\"unityVersion\":" + JsonEscape(Application.unityVersion) + ","
                + "\"renderPipeline\":" + JsonEscape(pipeline) + ","
                + "\"sceneName\":" + JsonEscape(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name) + ","
                + "\"rootObjects\":" + JsonStringArray(sbObjs) + ","
                + "\"animators\":" + JsonStringArray(animators) + ","
                + "\"blendShapeMeshes\":" + JsonStringArray(blendShapeSummary) + ","
                + "\"installedPackages\":" + JsonStringArray(packages)
                + "}";

            var summary = $"Unity {Application.unityVersion} ({pipeline}): объектов={roots.Length}, Animators={animators.Count}, пакетов={packages.Count}";
            return BuildResponse(true, summary, "", dataJson);
        }

        private static string ExecuteAction(string action, Dictionary<string, object> dict)
        {
            if (action == "import_fbx_humanoid")
            {
                return ImportFbxHumanoid(dict);
            }

            if (action == "import_animation_clip" || action == "import_animation_fbx")
            {
                return ImportAnimationClip(dict);
            }

            if (action == "create_prefab_from_selection" || action == "create_prefab")
            {
                return CreatePrefabFromSelection(dict);
            }

            if (action == "setup_material_profile" || action == "apply_material_profile")
            {
                return SetupMaterialProfileAction(dict);
            }

            if (action == "setup_urp_hdrp_material")
            {
                var matPath = GetStr(dict, "materialPath", "Assets/Imported/M_Hub_Asset.mat");
                var albedoPath = GetStr(dict, "albedoPath", "");
                var normalPath = GetStr(dict, "normalPath", "");
                var maskMapPath = GetStr(dict, "maskMapPath", "");

                EnsureTextureImport(albedoPath, isNormal: false, srgb: true);
                EnsureTextureImport(normalPath, isNormal: true, srgb: false);
                EnsureTextureImport(maskMapPath, isNormal: false, srgb: false);

                var pipeline = DetectRenderPipeline();
                Shader shader = FindBestMaterialShader(pipeline);

                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(matPath)) ?? "Assets/Imported");
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else
                {
                    Undo.RecordObject(mat, "Universal3DHub Material Setup");
                    mat.shader = shader;
                }

                var albedo = string.IsNullOrEmpty(albedoPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
                var normal = string.IsNullOrEmpty(normalPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                var mask = string.IsNullOrEmpty(maskMapPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(maskMapPath);

                BindUnityMaterialTextures(mat, albedo, normal, mask, null);

                var profile = GetStr(dict, "materialProfile", GetStr(dict, "profile", ""));
                var alphaMode = GetStr(dict, "alphaMode", "");
                var alphaClip = GetBool(dict, "alphaClip", false);
                var alphaCutoff = Mathf.Clamp01(GetFloat(dict, "alphaCutoff", GetFloat(dict, "opacityMaskClipValue", 0.35f)));
                var doubleSided = GetBool(dict, "doubleSided", false) || GetBool(dict, "twoSided", false);
                var subsurface = GetFloat(dict, "subsurfaceWeight", 0f);

                if (string.IsNullOrEmpty(alphaMode))
                {
                    alphaMode = alphaClip ? "MASK" : "OPAQUE";
                }

                var appliedProfile = ApplyMaterialProfileAndRenderState(
                    mat,
                    pipeline,
                    profile,
                    alphaMode,
                    alphaCutoff,
                    doubleSided,
                    subsurface,
                    dict.ContainsKey("roughness") ? GetFloat(dict, "roughness", 0.5f) : (float?)null);

                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssets();
                return BuildResponse(true, $"Материал Unity ({pipeline}, profile={appliedProfile}) создан/обновлен: {matPath}", "");
            }

            if (action == "apply_materials_spec")
            {
                var specPath = GetStr(dict, "specPath", "");
                var materialsFolder = GetStr(dict, "materialsDir", "Assets/Imported/Materials");
                var texturesFolder = GetStr(dict, "texturesDir", "Assets/Imported/Textures");

                if (string.IsNullOrWhiteSpace(specPath) || !File.Exists(specPath))
                {
                    return BuildResponse(false, "", $"Файл materials_spec.json не найден: {specPath}");
                }

                var parsed = MiniJson.Deserialize(File.ReadAllText(specPath)) as Dictionary<string, object>;
                if (parsed == null || !parsed.TryGetValue("materials", out var matsObj) || matsObj is not List<object> matList)
                {
                    return BuildResponse(false, "", "Некорректная структура materials_spec.json");
                }

                var pipeline = DetectRenderPipeline();
                Shader shader = FindBestMaterialShader(pipeline);

                Directory.CreateDirectory(Path.GetFullPath(materialsFolder));
                var fallbackAlbedo = FindUnityTextureBySuffix(texturesFolder, "_Albedo");
                var fallbackNormal = FindUnityTextureBySuffix(texturesFolder, "_Normal");
                var fallbackMask = FindUnityTextureBySuffix(texturesFolder, "_MaskMap")
                    ?? FindUnityTextureBySuffix(texturesFolder, "_MetallicSmoothness");

                var updated = 0;
                var hairOrClipCount = 0;
                var skinCount = 0;
                foreach (var item in matList)
                {
                    if (!(item is Dictionary<string, object> m)) continue;
                    var matName = GetStr(m, "name", "MI_Hub_Mat");
                    var matPath = $"{materialsFolder.TrimEnd('/')}/{matName}.mat";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (mat == null)
                    {
                        mat = new Material(shader);
                        AssetDatabase.CreateAsset(mat, matPath);
                    }
                    else
                    {
                        Undo.RecordObject(mat, "Universal3DHub Materials Spec");
                        mat.shader = shader;
                    }

                    var bc = ReadColor(m, "baseColor", Color.white);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", bc);
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", bc);

                    var metallic = GetFloat(m, "metallic", 0f);
                    var roughness = GetFloat(m, "roughness", 0.5f);
                    var smoothness = Mathf.Clamp01(1f - roughness);
                    if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
                    if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

                    var emStrength = GetFloat(m, "emissionStrength", 0f);
                    if (emStrength > 0.001f)
                    {
                        var ec = ReadColor(m, "emissionColor", Color.black) * emStrength;
                        mat.EnableKeyword("_EMISSION");
                        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", ec);
                    }

                    var albedoAsset = ResolveSpecTexture(m, "diffuse", "albedo", texturesFolder, fallbackAlbedo, isNormal: false, srgb: true);
                    var normalAsset = ResolveSpecTexture(m, "normal", "bump", texturesFolder, fallbackNormal, isNormal: true, srgb: false);
                    var maskAsset = ResolveSpecTexture(m, "orm", "mask", texturesFolder, fallbackMask, isNormal: false, srgb: false);
                    var emissiveAsset = ResolveSpecTexture(m, "emission", "emissive", texturesFolder, null, isNormal: false, srgb: true);

                    BindUnityMaterialTextures(mat, albedoAsset, normalAsset, maskAsset, emissiveAsset);

                    var matProfile = GetStr(m, "materialProfile", GetStr(m, "profile", ""));
                    var alphaMode = GetStr(m, "alphaMode", "OPAQUE").ToUpperInvariant();
                    var clipCutoff = Mathf.Clamp01(GetFloat(m, "opacityMaskClipValue", GetFloat(m, "alphaCutoff", 0.35f)));
                    var twoSided = GetBool(m, "twoSided", false) || GetBool(m, "doubleSided", false);
                    var subsurface = GetFloat(m, "subsurfaceWeight", 0f);

                    var appliedProfile = ApplyMaterialProfileAndRenderState(
                        mat,
                        pipeline,
                        matProfile,
                        alphaMode,
                        clipCutoff,
                        twoSided,
                        subsurface,
                        roughness);

                    if (appliedProfile == "hair" || alphaMode == "MASK") hairOrClipCount++;
                    if (appliedProfile == "skin") skinCount++;

                    EditorUtility.SetDirty(mat);
                    updated++;
                }

                AssetDatabase.SaveAssets();
                return BuildResponse(true, $"Собрано материалов Unity ({pipeline}) по materials_spec.json: {updated} шт. (AlphaClip/Hair={hairOrClipCount}, Skin={skinCount}).", "");
            }

            if (action == "set_blendshapes")
            {
                var targetName = GetStr(dict, "target", "");
                var shapeName = GetStr(dict, "shape", "");
                var weight = dict.ContainsKey("weight") ? Convert.ToSingle(dict["weight"]) : 100f;

                var go = string.IsNullOrEmpty(targetName) ? Selection.activeGameObject : GameObject.Find(targetName);
                if (go == null) return BuildResponse(false, "", "Не найден целевой GameObject в сцене Unity.");

                var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
                if (smr == null || smr.sharedMesh == null) return BuildResponse(false, "", "У объекта нет SkinnedMeshRenderer.");

                var idx = smr.sharedMesh.GetBlendShapeIndex(shapeName);
                if (idx < 0) return BuildResponse(false, "", $"BlendShape '{shapeName}' не найден на {go.name}.");

                Undo.RecordObject(smr, "Universal3DHub BlendShape");
                smr.SetBlendShapeWeight(idx, weight);
                return BuildResponse(true, $"BlendShape '{shapeName}' = {weight} на {go.name}", "");
            }

            if (action == "capture_scene_pose_hierarchy")
            {
                return CaptureScenePoseHierarchy(dict);
            }

            if (action == "apply_baked_animation")
            {
                return ApplyBakedAnimation(dict);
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

        private static string ImportFbxHumanoid(Dictionary<string, object> dict)
        {
            var srcFbx = GetStr(dict, "path", "");
            var assetTarget = GetStr(dict, "assetPath", "Assets/Imported/Character.fbx");
            var setupAvatar = !dict.ContainsKey("humanoid") || Convert.ToBoolean(dict["humanoid"]);
            var globalScale = dict.ContainsKey("globalScale") ? Convert.ToSingle(dict["globalScale"], CultureInfo.InvariantCulture) : 0.01f;
            var skeletonHint = GetStr(dict, "skeletonType", GetStr(dict, "profile", "auto"));
            var mappingPath = GetStr(dict, "boneMappingPath", "");
            var remapBones = !dict.ContainsKey("remapBones") || Convert.ToBoolean(dict["remapBones"]);

            if (!string.IsNullOrWhiteSpace(srcFbx) && File.Exists(srcFbx))
            {
                var fullDest = Path.GetFullPath(assetTarget);
                Directory.CreateDirectory(Path.GetDirectoryName(fullDest) ?? "Assets/Imported");
                File.Copy(srcFbx, fullDest, true);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = AssetImporter.GetAtPath(assetTarget) as ModelImporter;
            if (importer == null)
            {
                return BuildResponse(false, "", $"ModelImporter не найден по пути {assetTarget}");
            }

            importer.globalScale = globalScale;
            importer.useFileScale = false;
            importer.importBlendShapes = true;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;

            if (setupAvatar)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            }
            else
            {
                importer.animationType = ModelImporterAnimationType.Generic;
            }

            importer.SaveAndReimport();

            var mappedCount = 0;
            var mappingSource = "none";
            var mappedPairsJson = new List<string>();
            var avatarValid = false;
            var isHuman = false;

            if (setupAvatar && remapBones)
            {
                Dictionary<string, object> explicitMap = null;
                if (dict.TryGetValue("boneMap", out var bmObj) && bmObj is Dictionary<string, object> bmDict)
                {
                    explicitMap = bmDict;
                }

                var resolvedMappingFile = ResolveBoneMappingJsonPath(mappingPath);
                var candidateRules = BuildSourceToHumanRules(resolvedMappingFile, skeletonHint, explicitMap, out mappingSource);

                var importedGo = AssetDatabase.LoadAssetAtPath<GameObject>(assetTarget);
                if (importedGo != null)
                {
                    var transforms = importedGo.GetComponentsInChildren<Transform>(true);
                    var bestMatchByHuman = new Dictionary<string, (string TransformName, int Score)>(StringComparer.OrdinalIgnoreCase);

                    foreach (var tr in transforms)
                    {
                        if (tr == null || tr == importedGo.transform) continue;
                        var normalized = NormalizeBoneLookupKey(tr.name);
                        if (string.IsNullOrEmpty(normalized)) continue;

                        if (candidateRules.TryGetValue(normalized, out var rule))
                        {
                            var score = rule.Priority + ComputeBonePenalty(tr.name);
                            if (!bestMatchByHuman.TryGetValue(rule.HumanBone, out var existing) || score < existing.Score)
                            {
                                bestMatchByHuman[rule.HumanBone] = (tr.name, score);
                            }
                        }
                    }

                    if (bestMatchByHuman.Count >= 6)
                    {
                        var humanDesc = importer.humanDescription;
                        if (humanDesc.skeleton == null || humanDesc.skeleton.Length == 0)
                        {
                            var skelBones = new List<SkeletonBone>();
                            foreach (var tr in transforms)
                            {
                                if (tr == null) continue;
                                skelBones.Add(new SkeletonBone
                                {
                                    name = tr.name,
                                    position = tr.localPosition,
                                    rotation = tr.localRotation,
                                    scale = tr.localScale
                                });
                            }
                            humanDesc.skeleton = skelBones.ToArray();
                        }

                        var validHumanTraits = new HashSet<string>(HumanTrait.BoneName, StringComparer.OrdinalIgnoreCase);
                        var assignedBones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        var humanList = new List<HumanBone>();

                        foreach (var kv in bestMatchByHuman)
                        {
                            if (!validHumanTraits.Contains(kv.Key)) continue;
                            if (!assignedBones.Add(kv.Value.TransformName)) continue;

                            humanList.Add(new HumanBone
                            {
                                humanName = kv.Key,
                                boneName = kv.Value.TransformName,
                                limit = new HumanLimit { useDefaultValues = true }
                            });
                            mappedPairsJson.Add(JsonEscape(kv.Key) + ":" + JsonEscape(kv.Value.TransformName));
                        }

                        if (humanList.Count > 0)
                        {
                            humanDesc.human = humanList.ToArray();
                            humanDesc.upperArmTwist = 0.5f;
                            humanDesc.lowerArmTwist = 0.5f;
                            humanDesc.upperLegTwist = 0.5f;
                            humanDesc.lowerLegTwist = 0.5f;
                            humanDesc.armStretch = 0.05f;
                            humanDesc.legStretch = 0.05f;
                            humanDesc.feetSpacing = 0f;
                            humanDesc.hasTranslationDoF = false;
                            importer.humanDescription = humanDesc;
                            importer.SaveAndReimport();
                            mappedCount = humanList.Count;
                        }
                    }
                }

                foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(assetTarget))
                {
                    if (sub is Avatar av)
                    {
                        avatarValid = av.isValid;
                        isHuman = av.isHuman;
                        break;
                    }
                }
            }

            var dataJson = "{"
                + "\"assetPath\":" + JsonEscape(assetTarget) + ","
                + "\"humanoid\":" + (setupAvatar ? "true" : "false") + ","
                + "\"globalScale\":" + F4(globalScale) + ","
                + "\"boneMappingSource\":" + JsonEscape(mappingSource) + ","
                + "\"mappedBoneCount\":" + mappedCount.ToString(CultureInfo.InvariantCulture) + ","
                + "\"avatarValid\":" + (avatarValid ? "true" : "false") + ","
                + "\"isHuman\":" + (isHuman ? "true" : "false") + ","
                + "\"mappedBones\":{" + string.Join(",", mappedPairsJson) + "},"
                + "\"coordinateSystem\":{\"upAxis\":\"+Y\",\"forwardAxis\":\"+Z\",\"unitScaleCm\":100.0}"
                + "}";

            var msg = setupAvatar
                ? $"FBX настроен в Unity Humanoid (scale={F4(globalScale)}, mappedBones={mappedCount}, source={mappingSource}, avatarValid={avatarValid}): {assetTarget}"
                : $"FBX настроен в Unity Generic (scale={F4(globalScale)}): {assetTarget}";
            return BuildResponse(true, msg, "", dataJson);
        }

        private static string ImportAnimationClip(Dictionary<string, object> dict)
        {
            var srcFbx = GetStr(dict, "path", "");
            var assetTarget = GetStr(dict, "assetPath", "Assets/Imported/Animations/AnimClip.fbx");
            var humanoid = !dict.ContainsKey("humanoid") || Convert.ToBoolean(dict["humanoid"]);
            var globalScale = dict.ContainsKey("globalScale") ? Convert.ToSingle(dict["globalScale"], CultureInfo.InvariantCulture) : 0.01f;
            var loopTime = GetBool(dict, "loopTime", false);
            var clipName = GetStr(dict, "clipName", "");
            var lockRootRotation = GetBool(dict, "lockRootRotation", false);
            var lockRootHeightY = GetBool(dict, "lockRootHeightY", false);
            var lockRootPositionXZ = GetBool(dict, "lockRootPositionXZ", false);
            var targetName = GetStr(dict, "target", "");
            var avatarAssetPath = GetStr(dict, "avatarPath", GetStr(dict, "sourceAvatarAssetPath", ""));

            if (!string.IsNullOrWhiteSpace(srcFbx) && File.Exists(srcFbx))
            {
                var fullDest = Path.GetFullPath(assetTarget);
                Directory.CreateDirectory(Path.GetDirectoryName(fullDest) ?? "Assets/Imported/Animations");
                File.Copy(srcFbx, fullDest, true);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = AssetImporter.GetAtPath(assetTarget) as ModelImporter;
            if (importer == null)
            {
                return BuildResponse(false, "", $"ModelImporter не найден для анимации по пути {assetTarget}");
            }

            Avatar sourceAvatar = null;
            if (!string.IsNullOrWhiteSpace(avatarAssetPath))
            {
                sourceAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(avatarAssetPath);
                if (sourceAvatar == null)
                {
                    foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(avatarAssetPath))
                    {
                        if (sub is Avatar av) { sourceAvatar = av; break; }
                    }
                }
            }
            if (sourceAvatar == null)
            {
                var rigRoot = ResolveTargetRigRoot(targetName);
                if (rigRoot != null)
                {
                    var anim = rigRoot.GetComponentInChildren<Animator>(true);
                    if (anim != null && anim.avatar != null) sourceAvatar = anim.avatar;
                }
            }

            importer.globalScale = globalScale;
            importer.useFileScale = false;
            importer.importAnimation = true;
            importer.importBlendShapes = true;

            if (humanoid)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                if (sourceAvatar != null && sourceAvatar.isHuman)
                {
                    importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    importer.sourceAvatar = sourceAvatar;
                }
                else
                {
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                }
            }
            else
            {
                importer.animationType = ModelImporterAnimationType.Generic;
            }

            importer.SaveAndReimport();

            var defaultClips = importer.defaultClipAnimations;
            if (defaultClips != null && defaultClips.Length > 0)
            {
                var updatedClips = new ModelImporterClipAnimation[defaultClips.Length];
                for (int i = 0; i < defaultClips.Length; i++)
                {
                    var c = defaultClips[i];
                    if (i == 0 && !string.IsNullOrWhiteSpace(clipName))
                    {
                        c.name = clipName;
                    }
                    c.loopTime = loopTime;
                    c.lockRootRotation = lockRootRotation;
                    c.lockRootHeightY = lockRootHeightY;
                    c.lockRootPositionXZ = lockRootPositionXZ;
                    updatedClips[i] = c;
                }
                importer.clipAnimations = updatedClips;
                importer.SaveAndReimport();
            }

            var clipsJson = new List<string>();
            var clipNames = new List<string>();
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(assetTarget))
            {
                if (sub is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                {
                    clipNames.Add(clip.name);
                    clipsJson.Add("{"
                        + "\"name\":" + JsonEscape(clip.name) + ","
                        + "\"length\":" + F3(clip.length) + ","
                        + "\"frameRate\":" + F3(clip.frameRate) + ","
                        + "\"isHumanMotion\":" + (clip.isHumanMotion ? "true" : "false") + ","
                        + "\"looping\":" + (clip.isLooping ? "true" : "false")
                        + "}");
                }
            }

            var dataJson = "{"
                + "\"assetPath\":" + JsonEscape(assetTarget) + ","
                + "\"animationType\":" + JsonEscape(importer.animationType.ToString()) + ","
                + "\"sourceAvatar\":" + JsonEscape(sourceAvatar != null ? sourceAvatar.name : "CreateFromThisModel") + ","
                + "\"clipCount\":" + clipNames.Count.ToString(CultureInfo.InvariantCulture) + ","
                + "\"clips\":[" + string.Join(",", clipsJson) + "],"
                + "\"coordinateSystem\":{\"upAxis\":\"+Y\",\"forwardAxis\":\"+Z\",\"unitScaleCm\":100.0}"
                + "}";

            return BuildResponse(
                true,
                $"Анимация Unity импортирована ({importer.animationType}, clips={clipNames.Count}, avatar={(sourceAvatar != null ? sourceAvatar.name : "auto")}): {assetTarget}",
                "",
                dataJson);
        }

        private static string CreatePrefabFromSelection(Dictionary<string, object> dict)
        {
            var targetName = GetStr(dict, "target", "");
            var go = ResolveTargetRigRoot(targetName);
            if (go == null)
            {
                return BuildResponse(false, "", "Не найден GameObject (или Selection.activeGameObject) для create_prefab_from_selection.");
            }

            var safeName = SanitizeAssetName(go.name);
            var prefabPath = GetStr(dict, "prefabPath", GetStr(dict, "assetPath", $"Assets/Imported/Prefabs/{safeName}.prefab"));
            if (!prefabPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                prefabPath += ".prefab";
            }

            var addCollider = !dict.ContainsKey("addCollider") || Convert.ToBoolean(dict["addCollider"]);
            var colliderType = GetStr(dict, "colliderType", "auto").ToLowerInvariant();
            var isTrigger = GetBool(dict, "isTrigger", false);
            var addLodGroup = !dict.ContainsKey("addLodGroup") || Convert.ToBoolean(dict["addLodGroup"]);
            var cullRatio = Mathf.Clamp(GetFloat(dict, "cullRatio", 0.02f), 0.001f, 0.5f);

            var dir = Path.GetDirectoryName(Path.GetFullPath(prefabPath));
            if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);

            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Universal3DHub Create Prefab");

            var colliderAdded = false;
            var resolvedColliderType = "none";
            var lodGroupAdded = false;
            var lodCount = 0;
            var renderers = go.GetComponentsInChildren<Renderer>(true);

            try
            {
                Bounds localBounds = ComputeLocalBounds(go, renderers);

                if (addCollider && go.GetComponent<Collider>() == null)
                {
                    var hasCharacter = go.GetComponentInChildren<Animator>(true) != null
                        || go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null;
                    if (colliderType == "auto")
                    {
                        resolvedColliderType = hasCharacter ? "capsule" : "box";
                    }
                    else
                    {
                        resolvedColliderType = colliderType;
                    }

                    if (resolvedColliderType == "box")
                    {
                        var bc = Undo.AddComponent<BoxCollider>(go);
                        bc.center = localBounds.center;
                        bc.size = new Vector3(
                            Mathf.Max(0.05f, localBounds.size.x),
                            Mathf.Max(0.05f, localBounds.size.y),
                            Mathf.Max(0.05f, localBounds.size.z));
                        bc.isTrigger = isTrigger;
                        colliderAdded = true;
                    }
                    else
                    {
                        var cc = Undo.AddComponent<CapsuleCollider>(go);
                        cc.direction = 1; // Y-up
                        cc.center = localBounds.center;
                        cc.height = Mathf.Max(0.3f, localBounds.size.y);
                        cc.radius = Mathf.Clamp(Mathf.Max(localBounds.extents.x, localBounds.extents.z), 0.1f, cc.height * 0.5f);
                        cc.isTrigger = isTrigger;
                        resolvedColliderType = "capsule";
                        colliderAdded = true;
                    }
                }
                else if (go.GetComponent<Collider>() != null)
                {
                    resolvedColliderType = go.GetComponent<Collider>().GetType().Name;
                }

                if (addLodGroup)
                {
                    var lodGroup = go.GetComponent<LODGroup>();
                    if (lodGroup == null)
                    {
                        lodGroup = Undo.AddComponent<LODGroup>(go);
                        lodGroupAdded = true;
                    }
                    else
                    {
                        Undo.RecordObject(lodGroup, "Update LODGroup");
                    }

                    var lodBuckets = new SortedDictionary<int, List<Renderer>>();
                    var fallbackRenderers = new List<Renderer>();
                    foreach (var r in renderers)
                    {
                        if (r == null) continue;
                        var lodIdx = ExtractLodIndexFromName(r.gameObject.name);
                        if (lodIdx >= 0)
                        {
                            if (!lodBuckets.TryGetValue(lodIdx, out var list))
                            {
                                list = new List<Renderer>();
                                lodBuckets[lodIdx] = list;
                            }
                            list.Add(r);
                        }
                        else
                        {
                            fallbackRenderers.Add(r);
                        }
                    }

                    var lods = new List<LOD>();
                    if (lodBuckets.Count > 0)
                    {
                        int total = lodBuckets.Count;
                        int step = 0;
                        foreach (var kv in lodBuckets)
                        {
                            float threshold = (step == total - 1)
                                ? cullRatio
                                : Mathf.Max(cullRatio + 0.05f, 0.55f - step * 0.22f);
                            lods.Add(new LOD(threshold, kv.Value.ToArray()));
                            step++;
                        }
                    }
                    else if (fallbackRenderers.Count > 0)
                    {
                        lods.Add(new LOD(cullRatio, fallbackRenderers.ToArray()));
                    }

                    if (lods.Count > 0)
                    {
                        lodGroup.SetLODs(lods.ToArray());
                        lodGroup.RecalculateBounds();
                        lodCount = lods.Count;
                    }
                }

                bool saved;
                var prefabAsset = PrefabUtility.SaveAsPrefabAssetAndConnect(go, prefabPath, InteractionMode.AutomatedAction, out saved);
                if (!saved || prefabAsset == null)
                {
                    return BuildResponse(false, "", $"Не удалось сохранить Prefab по пути {prefabPath}");
                }

                AssetDatabase.SaveAssets();

                var dataJson = "{"
                    + "\"prefabPath\":" + JsonEscape(prefabPath) + ","
                    + "\"target\":" + JsonEscape(go.name) + ","
                    + "\"colliderAdded\":" + (colliderAdded ? "true" : "false") + ","
                    + "\"colliderType\":" + JsonEscape(resolvedColliderType) + ","
                    + "\"lodGroupAdded\":" + (lodGroupAdded ? "true" : "false") + ","
                    + "\"lodCount\":" + lodCount.ToString(CultureInfo.InvariantCulture) + ","
                    + "\"rendererCount\":" + renderers.Length.ToString(CultureInfo.InvariantCulture) + ","
                    + "\"coordinateSystem\":{\"upAxis\":\"+Y\",\"forwardAxis\":\"+Z\",\"unitScaleCm\":100.0}"
                    + "}";

                return BuildResponse(
                    true,
                    $"Prefab создан: {prefabPath} (Collider={resolvedColliderType}, LODs={lodCount}, Renderers={renderers.Length}).",
                    "",
                    dataJson);
            }
            finally
            {
                Undo.CollapseUndoOperations(undoGroup);
            }
        }

        private static string SetupMaterialProfileAction(Dictionary<string, object> dict)
        {
            var matPath = GetStr(dict, "materialPath", GetStr(dict, "assetPath", ""));
            var targetName = GetStr(dict, "target", "");
            var profile = GetStr(dict, "materialProfile", GetStr(dict, "profile", "hair"));
            var alphaMode = GetStr(dict, "alphaMode", "");
            var alphaCutoff = Mathf.Clamp01(GetFloat(dict, "alphaCutoff", GetFloat(dict, "opacityMaskClipValue", 0.35f)));
            var doubleSided = !dict.ContainsKey("doubleSided")
                ? (dict.ContainsKey("twoSided") ? GetBool(dict, "twoSided", true) : profile.Equals("hair", StringComparison.OrdinalIgnoreCase))
                : GetBool(dict, "doubleSided", false);
            var subsurface = GetFloat(dict, "subsurfaceWeight", profile.Equals("skin", StringComparison.OrdinalIgnoreCase) ? 0.65f : 0f);
            var pipeline = DetectRenderPipeline();

            var materials = new List<Material>();
            if (!string.IsNullOrWhiteSpace(matPath))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat != null) materials.Add(mat);
            }
            else
            {
                var go = ResolveTargetRigRoot(targetName);
                if (go != null)
                {
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r.sharedMaterials == null) continue;
                        foreach (var m in r.sharedMaterials)
                        {
                            if (m != null && !materials.Contains(m)) materials.Add(m);
                        }
                    }
                }
            }

            if (materials.Count == 0)
            {
                return BuildResponse(false, "", "Не найдены материалы для применения профиля Alpha Clip / Double-Sided / Skin.");
            }

            foreach (var mat in materials)
            {
                Undo.RecordObject(mat, "Universal3DHub Material Profile");
                ApplyMaterialProfileAndRenderState(mat, pipeline, profile, alphaMode, alphaCutoff, doubleSided, subsurface, null);
                EditorUtility.SetDirty(mat);
            }

            AssetDatabase.SaveAssets();
            return BuildResponse(true, $"Профиль '{profile}' (doubleSided={doubleSided}, cutoff={F3(alphaCutoff)}) применён к {materials.Count} материалам Unity.", "");
        }

        private static Shader FindBestMaterialShader(string pipeline)
        {
            Shader shader = Shader.Find(
                pipeline == "HDRP" ? "HDRP/Lit"
                : pipeline == "URP" ? "Universal Render Pipeline/Lit"
                : "Standard");
            return shader != null ? shader : Shader.Find("Standard");
        }

        private static void BindUnityMaterialTextures(Material mat, Texture2D albedo, Texture2D normal, Texture2D mask, Texture2D emission)
        {
            if (albedo != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                if (mat.HasProperty("_BaseColorMap")) mat.SetTexture("_BaseColorMap", albedo);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            }
            if (normal != null)
            {
                if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", normal);
                if (mat.HasProperty("_NormalMap")) mat.SetTexture("_NormalMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mask != null)
            {
                if (mat.HasProperty("_MaskMap")) mat.SetTexture("_MaskMap", mask);
                if (mat.HasProperty("_MetallicGlossMap")) mat.SetTexture("_MetallicGlossMap", mask);
            }
            if (emission != null)
            {
                if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", emission);
                if (mat.HasProperty("_EmissiveColorMap")) mat.SetTexture("_EmissiveColorMap", emission);
                mat.EnableKeyword("_EMISSION");
            }
        }

        private static Texture2D ResolveSpecTexture(
            Dictionary<string, object> matDict,
            string primarySlot,
            string altSlot,
            string texturesFolder,
            Texture2D fallback,
            bool isNormal,
            bool srgb)
        {
            if (matDict.TryGetValue("textures", out var texObj) && texObj is Dictionary<string, object> texMap)
            {
                var cand = GetStr(texMap, primarySlot, "");
                if (string.IsNullOrWhiteSpace(cand) && !string.IsNullOrWhiteSpace(altSlot))
                {
                    cand = GetStr(texMap, altSlot, "");
                }

                if (!string.IsNullOrWhiteSpace(cand))
                {
                    var norm = cand.Replace('\\', '/');
                    var assetIdx = norm.IndexOf("Assets/", StringComparison.OrdinalIgnoreCase);
                    if (assetIdx >= 0)
                    {
                        var assetPath = norm.Substring(assetIdx);
                        EnsureTextureImport(assetPath, isNormal, srgb);
                        var loaded = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                        if (loaded != null) return loaded;
                    }

                    var fileName = Path.GetFileName(norm);
                    if (!string.IsNullOrWhiteSpace(texturesFolder) && !string.IsNullOrWhiteSpace(fileName))
                    {
                        var localAssetPath = $"{texturesFolder.TrimEnd('/')}/{fileName}";
                        EnsureTextureImport(localAssetPath, isNormal, srgb);
                        var loadedLocal = AssetDatabase.LoadAssetAtPath<Texture2D>(localAssetPath);
                        if (loadedLocal != null) return loadedLocal;
                    }
                }
            }
            return fallback;
        }

        private static string ApplyMaterialProfileAndRenderState(
            Material mat,
            string pipeline,
            string explicitProfile,
            string alphaMode,
            float alphaCutoff,
            bool doubleSided,
            float subsurfaceWeight,
            float? roughnessOverride)
        {
            var profile = (explicitProfile ?? "").Trim().ToLowerInvariant();
            var mNameLow = (mat.name ?? "").ToLowerInvariant();
            if (string.IsNullOrEmpty(profile))
            {
                if (mNameLow.Contains("hair") || mNameLow.Contains("lash") || mNameLow.Contains("brow")
                    || mNameLow.Contains("fur") || mNameLow.Contains("feather") || mNameLow.Contains("foliage")
                    || mNameLow.Contains("leaf") || mNameLow.Contains("veil") || mNameLow.Contains("lace"))
                {
                    profile = "hair";
                }
                else if (mNameLow.Contains("skin") || mNameLow.Contains("face") || mNameLow.Contains("torso")
                    || mNameLow.Contains("head") || mNameLow.Contains("body"))
                {
                    profile = "skin";
                }
                else
                {
                    profile = "default";
                }
            }

            var modeUpper = (alphaMode ?? "").Trim().ToUpperInvariant();
            var useAlphaClip = modeUpper == "MASK"
                || profile == "hair"
                || profile == "eyelash"
                || profile == "foliage"
                || profile == "alpha_clip";
            var useAlphaBlend = !useAlphaClip && (modeUpper == "BLEND" || modeUpper == "TRANSLUCENT");
            var useDoubleSided = doubleSided
                || profile == "hair"
                || profile == "eyelash"
                || profile == "foliage"
                || profile == "cloth";

            if (useAlphaClip)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
                if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
                if (mat.HasProperty("_AlphaCutoffEnable")) mat.SetFloat("_AlphaCutoffEnable", 1f);
                if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", alphaCutoff);
                if (mat.HasProperty("_AlphaCutoff")) mat.SetFloat("_AlphaCutoff", alphaCutoff);
                if (pipeline == "Built-in" && mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 1f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.AlphaTest;
            }
            else if (useAlphaBlend)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_SurfaceType")) mat.SetFloat("_SurfaceType", 1f);
                if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
                if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
                if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = -1;
            }

            if (useDoubleSided)
            {
                if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
                if (mat.HasProperty("_CullMode")) mat.SetFloat("_CullMode", 0f);
                if (mat.HasProperty("_DoubleSidedEnable")) mat.SetFloat("_DoubleSidedEnable", 1f);
                mat.EnableKeyword("_DOUBLESIDED_ON");
                mat.doubleSidedGI = true;
            }
            else
            {
                if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)CullMode.Back);
                if (mat.HasProperty("_DoubleSidedEnable")) mat.SetFloat("_DoubleSidedEnable", 0f);
                mat.DisableKeyword("_DOUBLESIDED_ON");
            }

            if (profile == "skin" || subsurfaceWeight > 0.01f)
            {
                var sss = subsurfaceWeight > 0.01f ? Mathf.Clamp01(subsurfaceWeight) : 0.65f;
                if (mat.HasProperty("_SubsurfaceMask")) mat.SetFloat("_SubsurfaceMask", sss);
                if (mat.HasProperty("_TransmissionMask")) mat.SetFloat("_TransmissionMask", sss * 0.5f);
                if (pipeline == "HDRP" && mat.HasProperty("_MaterialID")) mat.SetFloat("_MaterialID", 0f);
                if (!roughnessOverride.HasValue && mat.HasProperty("_Smoothness"))
                {
                    mat.SetFloat("_Smoothness", Mathf.Min(mat.GetFloat("_Smoothness"), 0.42f));
                }
            }

            return profile;
        }

        private static string ResolveBoneMappingJsonPath(string explicitPath)
        {
            if (!string.IsNullOrWhiteSpace(explicitPath) && File.Exists(explicitPath))
            {
                return explicitPath;
            }

            var candidates = new List<string>
            {
                Path.Combine(Directory.GetCurrentDirectory(), "bone_mapping.json"),
                Path.Combine(Application.dataPath, "bone_mapping.json"),
                Path.Combine(Application.dataPath, "Editor", "bone_mapping.json"),
            };

            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            for (int depth = 0; depth < 6 && dir != null; depth++)
            {
                candidates.Add(Path.Combine(dir.FullName, "bone_mapping.json"));
                dir = dir.Parent;
            }

            foreach (var c in candidates)
            {
                if (!string.IsNullOrWhiteSpace(c) && File.Exists(c))
                {
                    return c;
                }
            }
            return null;
        }

        private static Dictionary<string, (string HumanBone, int Priority)> BuildSourceToHumanRules(
            string mappingJsonPath,
            string skeletonHint,
            Dictionary<string, object> explicitOverrides,
            out string sourceLabel)
        {
            var rules = new Dictionary<string, (string HumanBone, int Priority)>(StringComparer.OrdinalIgnoreCase);

            void AddRule(string rawBone, string humanBone, int priority)
            {
                var key = NormalizeBoneLookupKey(rawBone);
                if (string.IsNullOrEmpty(key) || string.IsNullOrWhiteSpace(humanBone)) return;
                if (!rules.TryGetValue(key, out var existing) || priority < existing.Priority)
                {
                    rules[key] = (humanBone, priority);
                }
            }

            if (explicitOverrides != null)
            {
                foreach (var kv in explicitOverrides)
                {
                    if (kv.Value == null) continue;
                    var k = kv.Key.Trim();
                    var v = kv.Value.ToString().Trim();
                    if (Array.Exists(HumanTrait.BoneName, h => h.Equals(k, StringComparison.OrdinalIgnoreCase)))
                    {
                        AddRule(v, k, 0);
                    }
                    else
                    {
                        AddRule(k, v, 0);
                    }
                }
            }

            foreach (var hBone in HumanTrait.BoneName)
            {
                AddRule(hBone, hBone, 5);
            }

            var loadedFromJson = false;
            if (!string.IsNullOrWhiteSpace(mappingJsonPath) && File.Exists(mappingJsonPath))
            {
                try
                {
                    var parsed = MiniJson.Deserialize(File.ReadAllText(mappingJsonPath, Encoding.UTF8)) as Dictionary<string, object>;
                    if (parsed != null)
                    {
                        var canonicalToUnity = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        if (parsed.TryGetValue("targetProfiles", out var tpObj) && tpObj is Dictionary<string, object> tpMap
                            && tpMap.TryGetValue("UnityHumanoid", out var uhObj) && uhObj is Dictionary<string, object> uhMap
                            && uhMap.TryGetValue("canonicalToTargetMap", out var c2tObj) && c2tObj is Dictionary<string, object> c2tMap)
                        {
                            foreach (var kv in c2tMap)
                            {
                                if (kv.Value == null) continue;
                                var unityBone = kv.Value.ToString().Trim();
                                canonicalToUnity[kv.Key] = unityBone;
                                AddRule(kv.Key, unityBone, 10);
                                loadedFromJson = true;
                            }
                        }

                        if (parsed.TryGetValue("profiles", out var profObj) && profObj is Dictionary<string, object> profilesMap)
                        {
                            foreach (var profKv in profilesMap)
                            {
                                if (!(profKv.Value is Dictionary<string, object> pDict)) continue;
                                if (!pDict.TryGetValue("primaryPairs", out var pairsObj) || !(pairsObj is List<object> pairsList)) continue;

                                bool isHintMatch = !string.IsNullOrWhiteSpace(skeletonHint)
                                    && !skeletonHint.Equals("auto", StringComparison.OrdinalIgnoreCase)
                                    && profKv.Key.IndexOf(skeletonHint, StringComparison.OrdinalIgnoreCase) >= 0;
                                int basePriority = isHintMatch ? 12 : 16;

                                foreach (var item in pairsList)
                                {
                                    if (!(item is Dictionary<string, object> pair)) continue;
                                    var dazBone = GetStr(pair, "daz", "");
                                    var inzoiBone = GetStr(pair, "inzoi", "");
                                    if (string.IsNullOrEmpty(dazBone) || string.IsNullOrEmpty(inzoiBone)) continue;
                                    if (canonicalToUnity.TryGetValue(inzoiBone, out var unityBone))
                                    {
                                        AddRule(dazBone, unityBone, basePriority);
                                    }
                                }
                            }
                        }
                    }
                }
                catch
                {
                    // Если JSON повреждён, переходим на встроенную таблицу fallback
                }
            }

            // Базовые fallback-алиасы DAZ G1–G9 / UE5 / InzoiBase / Blender
            var fallbackPairs = new (string src, string human)[]
            {
                ("hip", "Hips"), ("pelvis", "Hips"),
                ("abdomenLower", "Spine"), ("abdomen", "Spine"), ("spine1", "Spine"), ("spine_01", "Spine"),
                ("abdomenUpper", "Chest"), ("abdomen2", "Chest"), ("spine2", "Chest"), ("spine_02", "Chest"), ("spine_03", "Chest"),
                ("chestLower", "UpperChest"), ("chest", "UpperChest"), ("chestUpper", "UpperChest"), ("spine3", "UpperChest"), ("spine4", "UpperChest"), ("spine_04", "UpperChest"),
                ("neckLower", "Neck"), ("neck", "Neck"), ("neck1", "Neck"), ("neck_01", "Neck"),
                ("head", "Head"),
                ("lCollar", "LeftShoulder"), ("l_shoulder", "LeftShoulder"), ("clavicle_l", "LeftShoulder"),
                ("lShldrBend", "LeftUpperArm"), ("lShldr", "LeftUpperArm"), ("l_upperarm", "LeftUpperArm"), ("upperarm_l", "LeftUpperArm"),
                ("lForearmBend", "LeftLowerArm"), ("lForeArm", "LeftLowerArm"), ("l_forearm", "LeftLowerArm"), ("lowerarm_l", "LeftLowerArm"),
                ("lHand", "LeftHand"), ("l_hand", "LeftHand"), ("hand_l", "LeftHand"),
                ("rCollar", "RightShoulder"), ("r_shoulder", "RightShoulder"), ("clavicle_r", "RightShoulder"),
                ("rShldrBend", "RightUpperArm"), ("rShldr", "RightUpperArm"), ("r_upperarm", "RightUpperArm"), ("upperarm_r", "RightUpperArm"),
                ("rForearmBend", "RightLowerArm"), ("rForeArm", "RightLowerArm"), ("r_forearm", "RightLowerArm"), ("lowerarm_r", "RightLowerArm"),
                ("rHand", "RightHand"), ("r_hand", "RightHand"), ("hand_r", "RightHand"),
                ("lThighBend", "LeftUpperLeg"), ("lThigh", "LeftUpperLeg"), ("l_thigh", "LeftUpperLeg"), ("thigh_l", "LeftUpperLeg"),
                ("lShin", "LeftLowerLeg"), ("l_shin", "LeftLowerLeg"), ("calf_l", "LeftLowerLeg"),
                ("lFoot", "LeftFoot"), ("l_foot", "LeftFoot"), ("foot_l", "LeftFoot"),
                ("lToe", "LeftToes"), ("l_toes", "LeftToes"), ("ball_l", "LeftToes"),
                ("rThighBend", "RightUpperLeg"), ("rThigh", "RightUpperLeg"), ("r_thigh", "RightUpperLeg"), ("thigh_r", "RightUpperLeg"),
                ("rShin", "RightLowerLeg"), ("r_shin", "RightLowerLeg"), ("calf_r", "RightLowerLeg"),
                ("rFoot", "RightFoot"), ("r_foot", "RightFoot"), ("foot_r", "RightFoot"),
                ("rToe", "RightToes"), ("r_toes", "RightToes"), ("ball_r", "RightToes")
            };

            foreach (var pair in fallbackPairs)
            {
                AddRule(pair.src, pair.human, 25);
            }

            sourceLabel = loadedFromJson ? "bone_mapping.json" : "builtin_fallback";
            return rules;
        }

        private static string NormalizeBoneLookupKey(string boneName)
        {
            if (string.IsNullOrWhiteSpace(boneName)) return "";
            var s = boneName.Trim();
            var pipeIdx = s.LastIndexOf('|');
            if (pipeIdx >= 0 && pipeIdx + 1 < s.Length) s = s.Substring(pipeIdx + 1);
            var colonIdx = s.LastIndexOf(':');
            if (colonIdx >= 0 && colonIdx + 1 < s.Length) s = s.Substring(colonIdx + 1);
            return s;
        }

        private static int ComputeBonePenalty(string boneName)
        {
            var low = boneName.ToLowerInvariant();
            int penalty = 0;
            if (low.Contains("twist") || low.Contains("corrective")) penalty += 100;
            if (low.Contains("metacarpal") || low.Contains("pec")) penalty += 80;
            if (low.Contains("toe_0") || low.Contains("bigtoe") || low.Contains("indextoe")
                || low.Contains("middletoe") || low.Contains("ringtoe") || low.Contains("littletoe")) penalty += 60;
            if (low.Contains("neck_02") || low.Contains("spine_05")) penalty += 40;
            return penalty;
        }

        private static Bounds ComputeLocalBounds(GameObject root, Renderer[] renderers)
        {
            bool hasBounds = false;
            var combined = new Bounds(Vector3.zero, Vector3.zero);
            if (renderers != null)
            {
                foreach (var r in renderers)
                {
                    if (r == null) continue;
                    var b = r.bounds;
                    if (b.size.sqrMagnitude <= 1e-8f) continue;

                    var min = b.min;
                    var max = b.max;
                    var corners = new[]
                    {
                        new Vector3(min.x, min.y, min.z),
                        new Vector3(min.x, min.y, max.z),
                        new Vector3(min.x, max.y, min.z),
                        new Vector3(min.x, max.y, max.z),
                        new Vector3(max.x, min.y, min.z),
                        new Vector3(max.x, min.y, max.z),
                        new Vector3(max.x, max.y, min.z),
                        new Vector3(max.x, max.y, max.z),
                    };

                    foreach (var wc in corners)
                    {
                        var lc = root.transform.InverseTransformPoint(wc);
                        if (!hasBounds)
                        {
                            combined = new Bounds(lc, Vector3.zero);
                            hasBounds = true;
                        }
                        else
                        {
                            combined.Encapsulate(lc);
                        }
                    }
                }
            }

            if (hasBounds) return combined;
            return new Bounds(new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 1.8f, 0.4f));
        }

        private static int ExtractLodIndexFromName(string objName)
        {
            if (string.IsNullOrWhiteSpace(objName)) return -1;
            var idx = objName.LastIndexOf("_LOD", StringComparison.OrdinalIgnoreCase);
            if (idx < 0 || idx + 4 >= objName.Length) return -1;
            if (int.TryParse(objName.Substring(idx + 4), NumberStyles.Integer, CultureInfo.InvariantCulture, out int lodNum) && lodNum >= 0 && lodNum <= 7)
            {
                return lodNum;
            }
            return -1;
        }

        private static string SanitizeAssetName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "HubAsset";
            var sb = new StringBuilder();
            foreach (var ch in raw)
            {
                sb.Append(char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' ? ch : '_');
            }
            var res = sb.ToString().Trim('_');
            return string.IsNullOrEmpty(res) ? "HubAsset" : res;
        }

        private static bool GetBool(Dictionary<string, object> dict, string key, bool fallback)
        {
            if (!dict.TryGetValue(key, out var v) || v == null) return fallback;
            return Convert.ToBoolean(v, CultureInfo.InvariantCulture);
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

        private static GameObject ResolveTargetRigRoot(string targetName)
        {
            if (!string.IsNullOrWhiteSpace(targetName))
            {
                var found = GameObject.Find(targetName);
                if (found != null) return found;
            }

            if (Selection.activeGameObject != null)
            {
                var selAnim = Selection.activeGameObject.GetComponentInParent<Animator>() ?? Selection.activeGameObject.GetComponentInChildren<Animator>();
                if (selAnim != null) return selAnim.gameObject;
                return Selection.activeGameObject;
            }

            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var r in roots)
            {
                var anim = r.GetComponentInChildren<Animator>(true);
                if (anim != null) return anim.gameObject;
            }
            return roots.Length > 0 ? roots[0] : null;
        }

        private static List<Transform> CollectOrderedSkeletonBones(GameObject root)
        {
            var set = new HashSet<Transform>();
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.bones == null) continue;
                foreach (var b in smr.bones)
                {
                    if (b != null) set.Add(b);
                }
            }

            if (set.Count == 0)
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t == root.transform) continue;
                    if (t.GetComponent<Camera>() != null || t.GetComponent<Light>() != null) continue;
                    if (t.GetComponent<SkinnedMeshRenderer>() == null && t.GetComponent<MeshRenderer>() == null)
                    {
                        set.Add(t);
                    }
                }
            }

            var ordered = new List<Transform>();
            var visited = new HashSet<Transform>();
            void Visit(Transform tr)
            {
                if (tr == null || visited.Contains(tr)) return;
                if (tr.parent != null && set.Contains(tr.parent))
                {
                    Visit(tr.parent);
                }
                visited.Add(tr);
                ordered.Add(tr);
            }

            foreach (var b in set)
            {
                Visit(b);
            }
            return ordered;
        }

        private static string DetectUnitySkeletonType(GameObject root, List<Transform> bones, string hint)
        {
            if (!string.IsNullOrWhiteSpace(hint)) return hint;
            var anim = root.GetComponentInChildren<Animator>(true);
            if (anim != null && anim.avatar != null && anim.avatar.isHuman) return "UnityHumanoid";
            foreach (var b in bones)
            {
                var low = b.name.ToLowerInvariant();
                if (low == "lthighbend" || low == "lforearmbend") return "Genesis8Female";
                if (low == "l_thigh" || low == "l_forearm") return "Genesis9";
            }
            return "UnityHumanoid";
        }

        private static string CaptureScenePoseHierarchy(Dictionary<string, object> dict)
        {
            var targetHint = GetStr(dict, "target", GetStr(dict, "armatureName", ""));
            var skeletonHint = GetStr(dict, "skeletonHint", "");
            var root = ResolveTargetRigRoot(targetHint);
            if (root == null)
            {
                return BuildResponse(false, "", "Персонаж/Animator для capture_scene_pose_hierarchy в сцене Unity не найден.");
            }

            var orderedBones = CollectOrderedSkeletonBones(root);
            var boneSet = new HashSet<Transform>(orderedBones);
            var skeletonType = DetectUnitySkeletonType(root, orderedBones, skeletonHint);

            var bonesJson = new StringBuilder("[");
            for (var i = 0; i < orderedBones.Count; i++)
            {
                var b = orderedBones[i];
                var parent = (b.parent != null && boneSet.Contains(b.parent)) ? b.parent : null;
                var wPos = b.position;
                var wRot = b.rotation;
                var lPos = b.localPosition;
                var lRot = b.localRotation;
                var calLenCm = parent != null ? Vector3.Distance(wPos, parent.position) * 100f : 0f;

                if (i > 0) bonesJson.Append(',');
                bonesJson.Append('{')
                    .Append("\"name\":").Append(JsonEscape(b.name)).Append(',')
                    .Append("\"parent_name\":").Append(parent != null ? JsonEscape(parent.name) : "null").Append(',')
                    .Append("\"world_position\":").Append(JsonVec3(wPos)).Append(',')
                    .Append("\"world_rotation\":").Append(JsonQuat(wRot)).Append(',')
                    .Append("\"local_position\":").Append(JsonVec3(lPos)).Append(',')
                    .Append("\"local_rotation\":").Append(JsonQuat(lRot)).Append(',')
                    .Append("\"scale\":").Append(JsonVec3(b.localScale)).Append(',')
                    .Append("\"calibrated_length_cm\":").Append(F3(calLenCm))
                    .Append('}');
            }
            bonesJson.Append(']');

            var morphsJson = new StringBuilder("[");
            var morphCount = 0;
            var smrs = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            string bodyMeshName = null;
            int maxVerts = -1;
            foreach (var smr in smrs)
            {
                if (smr.sharedMesh == null) continue;
                var low = smr.gameObject.name.ToLowerInvariant();
                if (!low.Contains("cloth") && !low.Contains("dress") && !low.Contains("shirt") && !low.Contains("jacket") && !low.Contains("hair"))
                {
                    if (smr.sharedMesh.vertexCount > maxVerts)
                    {
                        maxVerts = smr.sharedMesh.vertexCount;
                        bodyMeshName = smr.gameObject.name;
                    }
                }
            }

            foreach (var smr in smrs)
            {
                if (smr.sharedMesh == null) continue;
                var bsCount = smr.sharedMesh.blendShapeCount;
                var isCloth = smr.gameObject.name != bodyMeshName;
                for (var bi = 0; bi < bsCount; bi++)
                {
                    var bsName = smr.sharedMesh.GetBlendShapeName(bi);
                    var bsVal = smr.GetBlendShapeWeight(bi) / 100f;
                    if (morphCount > 0) morphsJson.Append(',');
                    morphsJson.Append('{')
                        .Append("\"mesh_name\":").Append(JsonEscape(smr.gameObject.name)).Append(',')
                        .Append("\"morph_name\":").Append(JsonEscape(bsName)).Append(',')
                        .Append("\"value\":").Append(F4(bsVal)).Append(',')
                        .Append("\"is_clothing_mesh\":").Append(isCloth ? "true" : "false")
                        .Append('}');
                    morphCount++;
                }
            }
            morphsJson.Append(']');

            var propsJson = new StringBuilder("[");
            var propCount = 0;
            var sceneRoots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var sr in sceneRoots)
            {
                foreach (var tr in sr.GetComponentsInChildren<Transform>(true))
                {
                    if (tr == root.transform || boneSet.Contains(tr)) continue;
                    if (tr.GetComponent<Camera>() != null || tr.GetComponent<Light>() != null) continue;
                    if (tr.GetComponent<SkinnedMeshRenderer>() != null) continue;
                    if (tr.GetComponent<MeshRenderer>() == null && tr.parent == null) continue;

                    if (propCount > 0) propsJson.Append(',');
                    propsJson.Append('{')
                        .Append("\"name\":").Append(JsonEscape(tr.name)).Append(',')
                        .Append("\"parent_name\":").Append(tr.parent != null ? JsonEscape(tr.parent.name) : "null").Append(',')
                        .Append("\"world_position\":").Append(JsonVec3(tr.position)).Append(',')
                        .Append("\"world_rotation\":").Append(JsonQuat(tr.rotation)).Append(',')
                        .Append("\"scale\":").Append(JsonVec3(tr.localScale))
                        .Append('}');
                    propCount++;
                }
            }
            propsJson.Append(']');

            var dataJson = "{"
                + "\"active_station\":\"Unity\","
                + "\"skeleton_type\":" + JsonEscape(skeletonType) + ","
                + "\"archetype\":\"humanoid\","
                + "\"armature_name\":" + JsonEscape(root.name) + ","
                + "\"bones\":" + bonesJson + ","
                + "\"keyframe_poses\":[],"
                + "\"prop_nodes\":" + propsJson + ","
                + "\"morph_targets\":" + morphsJson
                + "}";

            var summary = $"Захвачена иерархия позы Unity ({root.name}): костей={orderedBones.Count}, пропсов={propCount}, BlendShapes={morphCount}.";
            return BuildResponse(true, summary, "", dataJson);
        }

        private sealed class BoneCurveSet
        {
            public string RelativePath;
            public AnimationCurve RotX = new AnimationCurve();
            public AnimationCurve RotY = new AnimationCurve();
            public AnimationCurve RotZ = new AnimationCurve();
            public AnimationCurve RotW = new AnimationCurve();
            public AnimationCurve PosX;
            public AnimationCurve PosY;
            public AnimationCurve PosZ;
        }

        private sealed class PropCurveSet
        {
            public string RelativePath;
            public Transform Target;
            public AnimationCurve PosX = new AnimationCurve();
            public AnimationCurve PosY = new AnimationCurve();
            public AnimationCurve PosZ = new AnimationCurve();
            public AnimationCurve RotX = new AnimationCurve();
            public AnimationCurve RotY = new AnimationCurve();
            public AnimationCurve RotZ = new AnimationCurve();
            public AnimationCurve RotW = new AnimationCurve();
        }

        private sealed class BlendShapeTarget
        {
            public SkinnedMeshRenderer Renderer;
            public string RelativePath;
            public string BlendShapeName;
            public int Index;
            public AnimationCurve Curve = new AnimationCurve();
        }

        private static string ApplyBakedAnimation(Dictionary<string, object> dict)
        {
            if (!dict.TryGetValue("frames", out var framesObj) || !(framesObj is List<object> rawFrames) || rawFrames.Count == 0)
            {
                return BuildResponse(false, "", "apply_baked_animation требует непустой массив frames.");
            }

            var targetHint = GetStr(dict, "target", "");
            var root = ResolveTargetRigRoot(targetHint);
            if (root == null)
            {
                return BuildResponse(false, "", "Целевой Animator/GameObject для apply_baked_animation в Unity не найден.");
            }

            var fps = Mathf.Clamp((int)Math.Round(GetFloat(dict, "fps", 30f)), 1, 240);
            var orderedBones = CollectOrderedSkeletonBones(root);

            // Предварительное кэширование Transform костей, пропсов и BlendShapes до цикла по кадрам
            var boneCache = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
            foreach (var b in orderedBones)
            {
                if (!boneCache.ContainsKey(b.name)) boneCache[b.name] = b;
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!boneCache.ContainsKey(t.name)) boneCache[t.name] = t;
            }

            var propCache = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
            foreach (var sr in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var t in sr.GetComponentsInChildren<Transform>(true))
                {
                    if (!propCache.ContainsKey(t.name)) propCache[t.name] = t;
                }
            }

            var blendShapeCache = new Dictionary<string, List<BlendShapeTarget>>(StringComparer.OrdinalIgnoreCase);
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                var relPath = AnimationUtility.CalculateTransformPath(smr.transform, root.transform);
                var bsCount = smr.sharedMesh.blendShapeCount;
                for (var i = 0; i < bsCount; i++)
                {
                    var bsName = smr.sharedMesh.GetBlendShapeName(i);
                    if (!blendShapeCache.TryGetValue(bsName, out var list))
                    {
                        list = new List<BlendShapeTarget>();
                        blendShapeCache[bsName] = list;
                    }
                    list.Add(new BlendShapeTarget
                    {
                        Renderer = smr,
                        RelativePath = relPath,
                        BlendShapeName = bsName,
                        Index = i
                    });
                }
            }

            var sortedFrames = new List<Dictionary<string, object>>();
            foreach (var item in rawFrames)
            {
                if (item is Dictionary<string, object> fDict) sortedFrames.Add(fDict);
            }
            sortedFrames.Sort((a, b) => GetFloat(a, "frame", 0f).CompareTo(GetFloat(b, "frame", 0f)));

            var startFrame = (int)Math.Round(GetFloat(sortedFrames[0], "frame", 0f));
            var endFrame = (int)Math.Round(GetFloat(sortedFrames[sortedFrames.Count - 1], "frame", 0f));

            var boneCurves = new Dictionary<string, BoneCurveSet>(StringComparer.OrdinalIgnoreCase);
            var propCurves = new Dictionary<string, PropCurveSet>(StringComparer.OrdinalIgnoreCase);
            var usedBlendShapes = new HashSet<BlendShapeTarget>();
            var missingBones = new List<string>();
            var missingProps = new List<string>();

            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("AI Bio Animation");

            var appliedBoneKeys = 0;
            var appliedPropKeys = 0;
            var appliedMorphKeys = 0;

            foreach (var fr in sortedFrames)
            {
                var fNum = GetFloat(fr, "frame", 0f);
                var tSec = (fNum - startFrame) / fps;

                if (fr.TryGetValue("bones", out var bonesObj) && bonesObj is Dictionary<string, object> bonesMap)
                {
                    foreach (var kv in bonesMap)
                    {
                        if (!(kv.Value is Dictionary<string, object> bData)) continue;
                        if (!boneCache.TryGetValue(kv.Key, out var bTr))
                        {
                            if (!missingBones.Contains(kv.Key)) missingBones.Add(kv.Key);
                            continue;
                        }

                        var isRoot = bTr.parent == null || bTr.parent == root.transform
                            || kv.Key.Equals("hips", StringComparison.OrdinalIgnoreCase)
                            || kv.Key.Equals("pelvis", StringComparison.OrdinalIgnoreCase)
                            || kv.Key.Equals("hip", StringComparison.OrdinalIgnoreCase);

                        Quaternion lRot = bTr.localRotation;
                        if (TryReadQuat(bData, "local_rotation", out var parsedLr))
                        {
                            lRot = parsedLr;
                        }
                        else if (TryReadQuat(bData, "world_rotation", out var parsedWr))
                        {
                            lRot = bTr.parent != null ? Quaternion.Inverse(bTr.parent.rotation) * parsedWr : parsedWr;
                        }

                        if (!boneCurves.TryGetValue(bTr.name, out var bc))
                        {
                            bc = new BoneCurveSet
                            {
                                RelativePath = AnimationUtility.CalculateTransformPath(bTr, root.transform)
                            };
                            if (isRoot)
                            {
                                bc.PosX = new AnimationCurve();
                                bc.PosY = new AnimationCurve();
                                bc.PosZ = new AnimationCurve();
                            }
                            boneCurves[bTr.name] = bc;
                        }

                        bc.RotX.AddKey(tSec, lRot.x);
                        bc.RotY.AddKey(tSec, lRot.y);
                        bc.RotZ.AddKey(tSec, lRot.z);
                        bc.RotW.AddKey(tSec, lRot.w);

                        Vector3? targetLocalPos = null;
                        if (isRoot && TryReadVec3(bData, "world_position", out var wPos))
                        {
                            targetLocalPos = bTr.parent != null ? bTr.parent.InverseTransformPoint(wPos) : wPos;
                        }
                        else if (isRoot && TryReadVec3(bData, "local_position", out var lPos))
                        {
                            targetLocalPos = lPos;
                        }

                        if (targetLocalPos.HasValue && bc.PosX != null)
                        {
                            bc.PosX.AddKey(tSec, targetLocalPos.Value.x);
                            bc.PosY.AddKey(tSec, targetLocalPos.Value.y);
                            bc.PosZ.AddKey(tSec, targetLocalPos.Value.z);
                        }

                        Undo.RecordObject(bTr, "AI Bio Animation Bone");
                        bTr.localRotation = lRot;
                        if (targetLocalPos.HasValue) bTr.localPosition = targetLocalPos.Value;
                        appliedBoneKeys++;
                    }
                }

                if (fr.TryGetValue("props", out var propsObj) && propsObj is Dictionary<string, object> propsMap)
                {
                    foreach (var kv in propsMap)
                    {
                        if (!(kv.Value is Dictionary<string, object> pData)) continue;
                        if (!propCache.TryGetValue(kv.Key, out var pTr))
                        {
                            if (!missingProps.Contains(kv.Key)) missingProps.Add(kv.Key);
                            continue;
                        }

                        Undo.RecordObject(pTr, "AI Bio Animation Prop");
                        if (TryReadVec3(pData, "world_position", out var pWp)) pTr.position = pWp;
                        if (TryReadQuat(pData, "world_rotation", out var pWr)) pTr.rotation = pWr;

                        if (pTr.IsChildOf(root.transform))
                        {
                            if (!propCurves.TryGetValue(pTr.name, out var pc))
                            {
                                pc = new PropCurveSet
                                {
                                    RelativePath = AnimationUtility.CalculateTransformPath(pTr, root.transform),
                                    Target = pTr
                                };
                                propCurves[pTr.name] = pc;
                            }
                            pc.PosX.AddKey(tSec, pTr.localPosition.x);
                            pc.PosY.AddKey(tSec, pTr.localPosition.y);
                            pc.PosZ.AddKey(tSec, pTr.localPosition.z);
                            pc.RotX.AddKey(tSec, pTr.localRotation.x);
                            pc.RotY.AddKey(tSec, pTr.localRotation.y);
                            pc.RotZ.AddKey(tSec, pTr.localRotation.z);
                            pc.RotW.AddKey(tSec, pTr.localRotation.w);
                        }
                        appliedPropKeys++;
                    }
                }

                if (fr.TryGetValue("morphs", out var morphsObj) && morphsObj is Dictionary<string, object> morphsMap)
                {
                    foreach (var kv in morphsMap)
                    {
                        if (!blendShapeCache.TryGetValue(kv.Key, out var targets)) continue;
                        var raw = Convert.ToSingle(kv.Value, CultureInfo.InvariantCulture);
                        var weight = Mathf.Abs(raw) <= 1.0001f ? raw * 100f : raw;
                        foreach (var tgt in targets)
                        {
                            tgt.Curve.AddKey(tSec, weight);
                            usedBlendShapes.Add(tgt);
                            Undo.RecordObject(tgt.Renderer, "AI Bio Animation BlendShape");
                            tgt.Renderer.SetBlendShapeWeight(tgt.Index, weight);
                            appliedMorphKeys++;
                        }
                    }
                }
            }

            var animDir = "Assets/Imported/Animations";
            Directory.CreateDirectory(Path.GetFullPath(animDir));
            var clipPath = $"{animDir}/{root.name}_BioTransition.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip { frameRate = fps };
                AssetDatabase.CreateAsset(clip, clipPath);
                Undo.RegisterCreatedObjectUndo(clip, "AI Bio Animation Clip");
            }
            else
            {
                Undo.RecordObject(clip, "AI Bio Animation Clip");
                clip.ClearCurves();
                clip.frameRate = fps;
            }

            foreach (var bc in boneCurves.Values)
            {
                clip.SetCurve(bc.RelativePath, typeof(Transform), "localRotation.x", bc.RotX);
                clip.SetCurve(bc.RelativePath, typeof(Transform), "localRotation.y", bc.RotY);
                clip.SetCurve(bc.RelativePath, typeof(Transform), "localRotation.z", bc.RotZ);
                clip.SetCurve(bc.RelativePath, typeof(Transform), "localRotation.w", bc.RotW);
                if (bc.PosX != null)
                {
                    clip.SetCurve(bc.RelativePath, typeof(Transform), "localPosition.x", bc.PosX);
                    clip.SetCurve(bc.RelativePath, typeof(Transform), "localPosition.y", bc.PosY);
                    clip.SetCurve(bc.RelativePath, typeof(Transform), "localPosition.z", bc.PosZ);
                }
            }

            foreach (var pc in propCurves.Values)
            {
                clip.SetCurve(pc.RelativePath, typeof(Transform), "localPosition.x", pc.PosX);
                clip.SetCurve(pc.RelativePath, typeof(Transform), "localPosition.y", pc.PosY);
                clip.SetCurve(pc.RelativePath, typeof(Transform), "localPosition.z", pc.PosZ);
                clip.SetCurve(pc.RelativePath, typeof(Transform), "localRotation.x", pc.RotX);
                clip.SetCurve(pc.RelativePath, typeof(Transform), "localRotation.y", pc.RotY);
                clip.SetCurve(pc.RelativePath, typeof(Transform), "localRotation.z", pc.RotZ);
                clip.SetCurve(pc.RelativePath, typeof(Transform), "localRotation.w", pc.RotW);
            }

            foreach (var tgt in usedBlendShapes)
            {
                clip.SetCurve(tgt.RelativePath, typeof(SkinnedMeshRenderer), "blendShape." + tgt.BlendShapeName, tgt.Curve);
            }

            clip.EnsureQuaternionContinuity();
            EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssets();
            Undo.CollapseUndoOperations(undoGroup);

            var dataJson = "{"
                + "\"armature\":" + JsonEscape(root.name) + ","
                + "\"clipPath\":" + JsonEscape(clipPath) + ","
                + "\"fps\":" + fps.ToString(CultureInfo.InvariantCulture) + ","
                + "\"start_frame\":" + startFrame.ToString(CultureInfo.InvariantCulture) + ","
                + "\"end_frame\":" + endFrame.ToString(CultureInfo.InvariantCulture) + ","
                + "\"frames_count\":" + sortedFrames.Count.ToString(CultureInfo.InvariantCulture) + ","
                + "\"applied_bone_keys\":" + appliedBoneKeys.ToString(CultureInfo.InvariantCulture) + ","
                + "\"applied_prop_keys\":" + appliedPropKeys.ToString(CultureInfo.InvariantCulture) + ","
                + "\"applied_morph_keys\":" + appliedMorphKeys.ToString(CultureInfo.InvariantCulture) + ","
                + "\"missing_bones\":" + JsonStringArray(missingBones) + ","
                + "\"missing_props\":" + JsonStringArray(missingProps)
                + "}";

            var summary = $"Запечена анимация apply_baked_animation в Unity ({fps} FPS, {clipPath}): костей={appliedBoneKeys}, пропсов={appliedPropKeys}, BlendShapes={appliedMorphKeys}.";
            return BuildResponse(true, summary, "", dataJson);
        }

        private static bool TryReadVec3(Dictionary<string, object> parent, string key, out Vector3 vec)
        {
            vec = Vector3.zero;
            if (!parent.TryGetValue(key, out var raw) || !(raw is Dictionary<string, object> d)) return false;
            vec = new Vector3(GetFloat(d, "x", 0f), GetFloat(d, "y", 0f), GetFloat(d, "z", 0f));
            return true;
        }

        private static bool TryReadQuat(Dictionary<string, object> parent, string key, out Quaternion quat)
        {
            quat = Quaternion.identity;
            if (!parent.TryGetValue(key, out var raw) || !(raw is Dictionary<string, object> d)) return false;
            var q = new Quaternion(GetFloat(d, "x", 0f), GetFloat(d, "y", 0f), GetFloat(d, "z", 0f), GetFloat(d, "w", 1f));
            quat = (q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w) > 1e-8f ? Quaternion.Normalize(q) : Quaternion.identity;
            return true;
        }

        private static string F3(float v) => (float.IsNaN(v) || float.IsInfinity(v) ? 0f : v).ToString("0.###", CultureInfo.InvariantCulture);
        private static string F4(float v) => (float.IsNaN(v) || float.IsInfinity(v) ? 0f : v).ToString("0.####", CultureInfo.InvariantCulture);
        private static string F6(float v) => (float.IsNaN(v) || float.IsInfinity(v) ? 0f : v).ToString("0.######", CultureInfo.InvariantCulture);

        private static string JsonVec3(Vector3 v) =>
            "{\"x\":" + F4(v.x) + ",\"y\":" + F4(v.y) + ",\"z\":" + F4(v.z) + "}";

        private static string JsonQuat(Quaternion q)
        {
            var n = (q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w) > 1e-8f ? Quaternion.Normalize(q) : Quaternion.identity;
            return "{\"x\":" + F6(n.x) + ",\"y\":" + F6(n.y) + ",\"z\":" + F6(n.z) + ",\"w\":" + F6(n.w) + "}";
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
                    if (idx >= 0)
                    {
                        var assetPath = norm.Substring(idx + 1);
                        EnsureTextureImport(assetPath, suffix.Contains("Normal", StringComparison.OrdinalIgnoreCase), suffix.Contains("Albedo", StringComparison.OrdinalIgnoreCase));
                        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                    }
                }
            }
            return null;
        }

        private static float GetFloat(Dictionary<string, object> dict, string key, float fallback)
        {
            if (!dict.TryGetValue(key, out var v) || v == null) return fallback;
            return Convert.ToSingle(v, CultureInfo.InvariantCulture);
        }

        private static Color ReadColor(Dictionary<string, object> dict, string key, Color fallback)
        {
            if (!dict.TryGetValue(key, out var v) || !(v is List<object> arr) || arr.Count < 3) return fallback;
            return new Color(
                Convert.ToSingle(arr[0], CultureInfo.InvariantCulture),
                Convert.ToSingle(arr[1], CultureInfo.InvariantCulture),
                Convert.ToSingle(arr[2], CultureInfo.InvariantCulture),
                arr.Count > 3 ? Convert.ToSingle(arr[3], CultureInfo.InvariantCulture) : 1f);
        }

        private static void EnsureTextureImport(string assetPath, bool isNormal, bool srgb)
        {
            if (string.IsNullOrWhiteSpace(assetPath)) return;
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            ti.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = srgb;
            ti.SaveAndReimport();
        }

        private static string DetectRenderPipeline()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null) return "Built-in";
            var name = rp.GetType().Name;
            if (name.IndexOf("HDRenderPipeline", StringComparison.OrdinalIgnoreCase) >= 0) return "HDRP";
            if (name.IndexOf("UniversalRenderPipeline", StringComparison.OrdinalIgnoreCase) >= 0) return "URP";
            return name;
        }

        private static string GetStr(Dictionary<string, object> dict, string key, string fallback)
        {
            return dict.TryGetValue(key, out var v) && v != null ? v.ToString() : fallback;
        }

        private static string BuildResponse(bool ok, string output, string error, string dataJson = "null")
        {
            return "{"
                + "\"ok\":" + (ok ? "true" : "false") + ","
                + "\"output\":" + JsonEscape(output ?? "") + ","
                + "\"error\":" + JsonEscape(error ?? "") + ","
                + "\"data\":" + (string.IsNullOrEmpty(dataJson) ? "null" : dataJson)
                + "}";
        }

        private static string JsonStringArray(IEnumerable<string> items)
        {
            var sb = new StringBuilder("[");
            var first = true;
            foreach (var item in items)
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append(JsonEscape(item));
            }
            sb.Append(']');
            return sb.ToString();
        }

        private static string JsonEscape(string s)
        {
            return "\"" + (s ?? "")
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n") + "\"";
        }
    }

    public sealed class HubBridgeWindow : EditorWindow
    {
        [MenuItem("Window/Universal 3D Hub/Live Bridge")]
        public static void ShowWindow() => GetWindow<HubBridgeWindow>("3D Hub Bridge");

        private void OnGUI()
        {
            GUILayout.Label("Universal 3D Hub — Unity Live Bridge", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Статус", HubLiveServer.IsRunning ? "ПОДКЛЮЧЕНО (Live)" : "ОСТАНОВЛЕН");
            EditorGUILayout.LabelField("Порт", $"{HubLiveServer.Host}:{HubLiveServer.Port}");
            EditorGUILayout.LabelField("Команд", HubLiveServer.CommandCount.ToString());
            EditorGUILayout.LabelField("Последняя", HubLiveServer.LastCommand);

            GUILayout.Space(8);
            if (GUILayout.Button(HubLiveServer.IsRunning ? "Остановить Bridge" : "Запустить Bridge"))
            {
                if (HubLiveServer.IsRunning) HubLiveServer.Stop();
                else HubLiveServer.Start();
            }
        }
    }

    internal static class MiniJson
    {
        public static object Deserialize(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            int idx = 0;
            return ParseValue(json, ref idx);
        }

        private static object ParseValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length) return null;
            char c = s[i];
            if (c == '{') return ParseObject(s, ref i);
            if (c == '[') return ParseArray(s, ref i);
            if (c == '"') return ParseString(s, ref i);
            if (c == 't' && s.Substring(i).StartsWith("true")) { i += 4; return true; }
            if (c == 'f' && s.Substring(i).StartsWith("false")) { i += 5; return false; }
            if (c == 'n' && s.Substring(i).StartsWith("null")) { i += 4; return null; }
            return ParseNumber(s, ref i);
        }

        private static Dictionary<string, object> ParseObject(string s, ref int i)
        {
            var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            i++; // '{'
            while (i < s.Length)
            {
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == '}') { i++; break; }
                string key = ParseString(s, ref i);
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ':') i++;
                dict[key] = ParseValue(s, ref i);
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ',') i++;
            }
            return dict;
        }

        private static List<object> ParseArray(string s, ref int i)
        {
            var list = new List<object>();
            i++; // '['
            while (i < s.Length)
            {
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; break; }
                list.Add(ParseValue(s, ref i));
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ',') i++;
            }
            return list;
        }

        private static string ParseString(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++; // '"'
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') break;
                if (c == '\\' && i < s.Length)
                {
                    char n = s[i++];
                    if (n == 'n') sb.Append('\n');
                    else if (n == 'r') sb.Append('\r');
                    else if (n == 't') sb.Append('\t');
                    else sb.Append(n);
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private static object ParseNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && "0123456789+-.eE".IndexOf(s[i]) >= 0) i++;
            var sub = s.Substring(start, i - start);
            if (double.TryParse(sub, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d))
                return d;
            return 0.0;
        }

        private static void SkipWs(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }
    }
}
#endif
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