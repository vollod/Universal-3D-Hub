# Пакет задачи T-002

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "task": "T-002",
  "turn": "agent",
  "base": "9064fe7",
  "round": 1,
  "bounces": 0,
  "updated": "2026-12-16T03:22:00-08:00",
  "comment": "T-005 verified on Windows (40/40 PASS). T-010 (DazLibraryIndexService + LiveBridge + tests) implemented (awaiting Windows verify.ps1). Next task: T-002 (render_qa_views / capture_qa_views + VLM QA check)."
}
```


## Задача

# T-002 — Авто-рендер 4 ракурсов и VLM-самопроверка агента

- **Статус:** готова к работе (`turn = agent`)
- **База:** `9064fe7` + локальные патчи `T-001`, `T-011`, `T-005`, `T-010`
- **Тип:** фича / визуальная QA-петля
- **Оценка:** 3–5 дней

## Симптом или цель

Сейчас скриншот отправляется агенту вручную по `F9` (`MainWindow.xaml.cs`), поэтому автономный цикл Копилота не видит визуальный результат своих действий в Blender и DAZ Studio.
Нужно добавить:
1. В `Scripts/blender_live_addon.py` — action `render_qa_views` (быстрый Workbench/Eevee-рендер 4 ракурсов `front`, `side_r`, `back`, `top_3q` в папку `Staging/.../qa_*.png`, без перегрузки 8 ГБ VRAM, ~1–2 сек).
2. В `Scripts/daz_live_exec.dsa` — action `capture_qa_views` (быстрый OpenGL/Viewport capture с 2–4 ракурсов) и инструмент Копилота `render_qa_check` в `LiveBridgeService.cs` / `AiCopilotViewModel.cs`, который при наличии VLM-модели прикрепляет снятые изображения к шагу проверки.

## Ограничения

- Не перегружать 8 ГБ VRAM (отказываться от Cycles / тяжёлого Iray raytrace; выгружать VLM/LLM перед тяжёлыми шагами согласно `UnloadModelBeforeHeavy3DStep`).
- DAZ Script остаётся ES5-совместимым без модальных диалогов; `max_*`, `ue5_*`, `Unity*`, `ModKitAdapter` не трогать.
- Код Blender аддона должен корректно компилироваться `py_compile` и работать в Blender 4.2–5.2.

## Критерии приёмки

1. `pwsh tools/verify.ps1` полностью зелёный (`STATUS: PASS`).
2. Action `render_qa_views` в Blender формирует 4 PNG с предсказуемыми путями (`front`, `side_r`, `back`, `top_3q`) и возвращает их JSON-списком.
3. Юнит-тест в `Universal3DHub.Tests/` проверяет парсинг `render_qa_check` и формирование QA-запроса/списка путей ракурсов.



## Исходники


### `Scripts/blender_live_addon.py` (строки 515-610 из 802)

```python
            "error": "",
            "data": {"armature": arm_obj.name, "applied": applied, "missing": missing},
        }

    if action == "assign_pbr_material":
        mat_name = str(payload.get("material", "MI_Hub_Material")).strip()
        mat = bpy.data.materials.get(mat_name) or bpy.data.materials.new(name=mat_name)
        mat.use_nodes = True
        nt = mat.node_tree
        bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf is None:
            nt.nodes.clear()
            out_node = nt.nodes.new("ShaderNodeOutputMaterial")
            bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
            nt.links.new(bsdf.outputs["BSDF"], out_node.inputs["Surface"])

        if "baseColor" in payload and isinstance(payload["baseColor"], (list, tuple)) and len(payload["baseColor"]) >= 3:
            c = [float(x) for x in payload["baseColor"][:3]] + [float(payload["baseColor"][3]) if len(payload["baseColor"]) > 3 else 1.0]
            bsdf.inputs["Base Color"].default_value = c
        if "roughness" in payload and "Roughness" in bsdf.inputs:
            bsdf.inputs["Roughness"].default_value = float(payload["roughness"])
        if "metallic" in payload and "Metallic" in bsdf.inputs:
            bsdf.inputs["Metallic"].default_value = float(payload["metallic"])
        if "emissionColor" in payload and isinstance(payload["emissionColor"], (list, tuple)) and "Emission Color" in bsdf.inputs:
            ec = [float(x) for x in payload["emissionColor"][:3]] + [1.0]
            bsdf.inputs["Emission Color"].default_value = ec
        if "emissionStrength" in payload and "Emission Strength" in bsdf.inputs:
            bsdf.inputs["Emission Strength"].default_value = float(payload["emissionStrength"])
        if "specular" in payload:
            # Blender 4.0–5.x использует 'Specular IOR Level' вместо 'Specular'
            spec_sock = bsdf.inputs.get("Specular IOR Level") or bsdf.inputs.get("Specular")
            if spec_sock:
                spec_sock.default_value = float(payload["specular"])

        target_name = payload.get("target")
        if target_name:
            meshes = _resolve_target_meshes(target_name)
            if meshes:
                if len(meshes[0].data.materials) == 0:
                    meshes[0].data.materials.append(mat)
                else:
                    meshes[0].data.materials[0] = mat

        _mark_command(action)
        return {
            "ok": True,
            "output": f"Материал Principled BSDF обновлен: {mat.name}",
            "error": "",
            "data": {"material": mat.name},
        }

    return {"ok": False, "output": "", "error": f"Неизвестное действие Blender: {action}"}


def _execute_in_main_thread(payload: dict) -> dict:
    cmd = str(payload.get("cmd", "ping")).strip().lower()
    if cmd == "ping":
        active_name = bpy.context.active_object.name if bpy.context.active_object else "None"
        return {
            "ok": True,
            "app": "Blender",
            "version": bpy.app.version_string,
            "activeObject": active_name,
            "objectCount": len(bpy.data.objects),
            "output": f"Blender {bpy.app.version_string} готов (активный объект: {active_name}).",
            "error": "",
        }

    if cmd == "inspect_scene":
        return _inspect_scene(payload)

    if cmd == "action":
        return _run_structured_action(payload)

    if cmd != "exec":
        return {"ok": False, "output": "", "error": f"Неизвестная команда: {cmd}"}

    code = str(payload.get("code", ""))
    if not code.strip():
        return {"ok": False, "output": "", "error": "Пустой код скрипта."}

    try:
        bpy.ops.ed.undo_push(message="Universal3DHub AI Command")
    except Exception:
        pass

    stdout_buf = io.StringIO()
    stderr_buf = io.StringIO()
    exec_globals = {
        "__builtins__": __builtins__,
        "bpy": bpy,
        "bmesh": bmesh,
        "Vector": Vector,
        "Matrix": Matrix,
        "Euler": Euler,
        "C": bpy.context,
```

### `Scripts/daz_live_exec.dsa` (строки 770-865 из 916)

```javascript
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
                oCapturedData = searchNodeMorphs(String(oPayload.target || ""), String(oPayload.query || ""), oPayload.limit || 40);
                oRes.data = oCapturedData;
                oRes.output = "Найдено морфов/свойств в сцене: " + oCapturedData.matchCount + ".";
            } catch (errMorphSearch) {
                oRes.ok = false;
                oRes.error = String(errMorphSearch);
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

        if (sAction === "set_morphs" || sAction === "load_and_fit" || sAction === "pose_and_keyframe" || sAction === "import_3d_file") {
            beginUndo();
            try {
                if (sAction === "set_morphs") {
                    oCapturedData = runSetMorphsAction(oPayload, hubPrint);
                } else if (sAction === "load_and_fit") {
                    oCapturedData = runLoadAndFitAction(oPayload, hubPrint);
                } else if (sAction === "pose_and_keyframe") {
                    oCapturedData = runPoseAndKeyframeAction(oPayload, hubPrint);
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
```

### `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs` (строки 115-190 из 563)

```csharp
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

    public Task<LiveExecutionResult> SearchDazMorphsAsync(string query, string target, AppSettings settings, CancellationToken ct, int limit = 40)
    {
        return SendDazBridgePayloadAsync(
            new { action = "search_morphs", query, target, limit },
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

    public Task<LiveExecutionResult> InspectBlenderSceneAsync(AppSettings settings, CancellationToken ct, int maxObjects = 60)
```

### `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs` (строки 1220-1370 из 1944)

```csharp
                AddSystemNote($"[DAZ Agent {step}/{maxSteps}] Поиск морфов '{req.Query}': {res.Output}", CopilotContext.DAZ);
                return ($"[РЕЗУЛЬТАТ search_morphs('{req.Query}')]:\n{TruncateForContext(res.DataJson ?? res.Output, 6500)}", false);
            }

            AddSystemNote($"[DAZ Agent {step}/{maxSteps}] Ошибка search_morphs '{req.Query}': {res.Error}", CopilotContext.DAZ);
            return ($"[ОШИБКА search_morphs]: {res.Error}", false);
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

        // --- Blender & 3ds Max Structured Actions ---
        if (toolLower == "blender_action")
        {
            var payload = JsonSerializer.Deserialize<Dictionary<string, object?>>(req.RawJson) ?? [];
            payload.Remove("tool");
            var actName = payload.GetValueOrDefault("action")?.ToString() ?? "blender_action";
            _appendMainLog($"[Blender Agent {step}/{maxSteps}] Выполнение action={actName}...");
            var res = await _liveBridge.ExecuteBlenderStructuredActionAsync(payload, settings, CancellationToken.None);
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
```

### `Universal3DHub/Universal3DHub.Tests/ContextLoaderAndCopilotTests.cs` (210 строк)

```csharp
using System.IO;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.ViewModels;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class ContextLoaderAndCopilotTests
{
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

    [Fact]
    public void ContextLoader_LoadsAll19KnowledgeDocumentsIncluding15Skills()
    {
        var settings = new AppSettings
        {
            WorkspaceRoot = ResolveWorkspaceRootWithDocs()
        };

        var loader = new ContextLoaderService();
        loader.Reload(settings);

        Assert.Equal(19, loader.LoadedDocuments.Count);
        Assert.Equal(15, loader.LoadedDocuments.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void BuildCopilotSystemPrompt_InjectsCreativeContextAndStationSkills()
    {
        var settings = new AppSettings
        {
            WorkspaceRoot = ResolveWorkspaceRootWithDocs()
        };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var manifest = new PipelineManifest
        {
            AssetName = "VampireDwarfArmor",
            AssetType = AssetType.Clothing,
            CreativeContext = new CreativeContextState
            {
                CurrentGoal = "Сделать карлика с эльфийскими ушами",
                AppliedMorphsAndShapeKeys = ["Elf_Ears: 1.0", "Dwarf_Short: 0.7"]
            }
        };

        var prompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.Unity,
            manifest,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Создай URP материал и сделай эльфийские уши",
            handoffs: [new AgentHandoffNote { FromAgent = "Blender", ToAgent = "Unity", Summary = "Экспортирован FBX" }]);

        Assert.Contains("Unity URP/HDRP", prompt);
        Assert.Contains("Сделать карлика с эльфийскими ушами", prompt);
        Assert.Contains("Blender -> Unity", prompt);
        Assert.Contains("skills/unity_humanoid_and_urp.md", prompt);
        Assert.Contains("skills/creative_proportions_fantasy.md", prompt);
    }

    [Fact]
    public void ParseMessageSegments_InfersEditorTargetsAndSkipsAgentToolFence()
    {
        var markdown = """
                       Сначала выполним шаг агента:
                       ```agent_tool
                       {"tool":"inspect_scene"}
                       ```
                       Вот готовый скрипт Blender:
                       ```python
                       import bpy
                       bpy.ops.object.select_all(action='SELECT')
                       ```
                       И скрипт для Unity:
                       ```csharp
                       using UnityEditor;
                       public class TestImport {}
                       ```
                       """;

        var segments = AiCopilotViewModel.ParseMessageSegments(markdown, CopilotContext.General);

        var codeBlocks = segments.Where(s => s.IsCode).Select(s => s.CodeBlock!).ToList();
        Assert.Equal(2, codeBlocks.Count);
        Assert.Equal(NodeType.Blender, codeBlocks[0].TargetTool);
        Assert.Equal(NodeType.Unity, codeBlocks[1].TargetTool);
        Assert.DoesNotContain(segments, s => (s.Text ?? string.Empty).Contains("inspect_scene", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(-5, 14)]
    [InlineData(0, 14)]
    [InlineData(1, 5)]
    [InlineData(5, 5)]
    [InlineData(14, 14)]
    [InlineData(22, 22)]
    [InlineData(30, 30)]
    [InlineData(99, 30)]
    public void NormalizeCopilotAgentSteps_ClampsOutOfRangeValues(int rawSteps, int expectedSteps)
    {
        Assert.Equal(expectedSteps, AppSettings.NormalizeCopilotAgentSteps(rawSteps));
    }

    [Fact]
    public void AppSettings_SaveAndLoad_ClampsMaxCopilotAgentStepsAndUsesDefaultWhenMissing()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"U3DH_SettingsTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var settingsPath = Path.Combine(tempDir, "settings.json");

            var defaults = new AppSettings();
            Assert.Equal(AppSettings.DefaultMaxCopilotAgentSteps, defaults.MaxCopilotAgentSteps);

            defaults.MaxCopilotAgentSteps = 99;
            defaults.Save(settingsPath);

            var reloaded = AppSettings.Load(settingsPath);
            Assert.Equal(AppSettings.MaxCopilotAgentStepsLimit, reloaded.MaxCopilotAgentSteps);

            File.WriteAllText(settingsPath, """{"MaxCopilotAgentSteps": 2}""");
            var tooLow = AppSettings.Load(settingsPath);
            Assert.Equal(AppSettings.MinCopilotAgentSteps, tooLow.MaxCopilotAgentSteps);

            File.WriteAllText(settingsPath, """{"LocalAiBaseUrl": "http://localhost:1234/v1"}""");
            var missingField = AppSettings.Load(settingsPath);
            Assert.Equal(AppSettings.DefaultMaxCopilotAgentSteps, missingField.MaxCopilotAgentSteps);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void BuildAgentToolSignature_IgnoresWhitespaceAndPropertyOrder()
    {
        var sigA = AiCopilotViewModel.BuildAgentToolSignature(
            "set_morphs",
            """{ "tool": "set_morphs", "target": "Genesis8Female", "morphs": { "WaistWidth": 0.4, "EarPointed": 1.0 } }""");

        var sigB = AiCopilotViewModel.BuildAgentToolSignature(
            "SET_MORPHS",
            """{"morphs":{"EarPointed":1.0,"WaistWidth":0.4},"target":"Genesis8Female","tool":"SET_MORPHS"}""");

        var sigDifferent = AiCopilotViewModel.BuildAgentToolSignature(
            "set_morphs",
            """{"tool":"set_morphs","target":"Genesis8Female","morphs":{"EarPointed":0.5,"WaistWidth":0.4}}""");

        Assert.Equal(sigA, sigB);
        Assert.NotEqual(sigA, sigDifferent);
    }

    [Fact]
    public void EvaluateConsecutiveToolCall_DetectsRepeatAndBreaksOnThirdConsecutiveCall()
    {
        var first = AiCopilotViewModel.EvaluateConsecutiveToolCall(
            "inspect_scene",
            """{"tool":"inspect_scene"}""",
            previousSignature: null,
            previousRepeatCount: 0);
        Assert.False(first.IsDuplicateLoop);
        Assert.False(first.ShouldBreakLoop);
        Assert.Equal(1, first.RepeatCount);

        var second = AiCopilotViewModel.EvaluateConsecutiveToolCall(
            "inspect_scene",
            "{ \n \"tool\" : \"INSPECT_SCENE\" \n}",
            first.Signature,
            first.RepeatCount);
        Assert.True(second.IsDuplicateLoop);
        Assert.False(second.ShouldBreakLoop);
        Assert.Equal(2, second.RepeatCount);

        var third = AiCopilotViewModel.EvaluateConsecutiveToolCall(
            "inspect_scene",
            """{"tool":"inspect_scene"}""",
            second.Signature,
            second.RepeatCount);
        Assert.True(third.IsDuplicateLoop);
        Assert.True(third.ShouldBreakLoop);
        Assert.Equal(3, third.RepeatCount);

        var changed = AiCopilotViewModel.EvaluateConsecutiveToolCall(
            "search_morphs",
            """{"tool":"search_morphs","query":"ears"}""",
            third.Signature,
            third.RepeatCount);
        Assert.False(changed.IsDuplicateLoop);
        Assert.False(changed.ShouldBreakLoop);
        Assert.Equal(1, changed.RepeatCount);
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