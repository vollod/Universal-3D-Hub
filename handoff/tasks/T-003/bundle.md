# Пакет задачи T-003

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "task": "T-003",
  "turn": "agent",
  "base": "9064fe7",
  "round": 1,
  "bounces": 0,
  "updated": "2026-12-16T03:35:00-08:00",
  "comment": "T-010 verified on Windows (44/44 PASS). T-002 (render_qa_views + capture_qa_views + 2x2 VLM collage + render_qa_check) implemented (awaiting Windows verify.ps1). Next task: T-003 (validate_scene_qa geometric QA validators)."
}
```


## Задача

# T-003 — Геометрические валидаторы результата (`validate_scene_qa`)

- **Статус:** готова к работе (`turn = agent`)
- **База:** `9064fe7` + локальные патчи `T-001`, `T-011`, `T-005`, `T-010`, `T-002`
- **Тип:** фича / детерминированная QA-валидация
- **Оценка:** 2–3 дня

## Симптом или цель

Даже при наличии VLM-рендеров локальному агенту нужны точные числовые проверки геометрии и рига.
Нужно добавить структурированный action `validate_scene_qa` в `Scripts/blender_live_addon.py` (и прокинуть инструмент `validate_scene_qa` в `LiveBridgeService.cs` / `AiCopilotViewModel.cs`):
- проверка `unmappedBones == 0` (костей без соответствия / не свёрнутых суффиксов `.001+`) и отсутствия `NaN`/`Inf` в матрицах и костях;
- проверка пустых слотов материалов (`len(mesh.data.materials) == 0`, `<Empty>` слоты, материал без узлов);
- быстрая `mathutils.bvhtree.BVHTree` проверка пересечений между слоями (`body` vs `clothing`/`underwear` или персонаж vs `furniture`) с отчётом глубины проникновения и зоны (`chest`, `pelvis`, `thigh`, `feet`);
- проверка контакта со стопами / опорной плоскостью (`min_z` vs `Z=0`).

## Ограничения

- Не ломать существующие actions в `blender_live_addon.py`; совместимость Blender 4.2–5.2 (`py_compile` зелёный).
- Быстрое выполнение в рамках 8 ГБ VRAM без тяжёлой трассировки.

## Критерии приёмки

1. `pwsh tools/verify.ps1` полностью зелёный (`STATUS: PASS`).
2. `validate_scene_qa` возвращает структурированный JSON со списком замечаний (`passed`, `issues`, метрики).
3. Юнит-тесты в `Universal3DHub.Tests/` проверяют парсер и контракт отчёта `validate_scene_qa`.



## Исходники


### `Scripts/blender_live_addon.py` (строки 555-715 из 951)

```python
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

    if action == "render_qa_views":
        return _render_qa_views(payload)

    return {"ok": False, "output": "", "error": f"Неизвестное действие Blender: {action}"}


def _compute_qa_bounds(target_name: str | None) -> tuple[Vector, float]:
    objs = []
    if target_name:
        obj = bpy.data.objects.get(str(target_name))
        if obj:
            objs.append(obj)
            for child in bpy.data.objects:
                if child.parent == obj:
                    objs.append(child)

    if not objs:
        objs = [
            o
            for o in bpy.context.scene.objects
            if o.type in ("MESH", "ARMATURE") and o.visible_get()
        ]

    min_v = Vector((1e9, 1e9, 1e9))
    max_v = Vector((-1e9, -1e9, -1e9))
    found = False

    for obj in objs:
        with contextlib.suppress(Exception):
            for corner in obj.bound_box:
                world_pt = obj.matrix_world @ Vector(corner)
                min_v.x = min(min_v.x, world_pt.x)
                min_v.y = min(min_v.y, world_pt.y)
                min_v.z = min(min_v.z, world_pt.z)
                max_v.x = max(max_v.x, world_pt.x)
                max_v.y = max(max_v.y, world_pt.y)
                max_v.z = max(max_v.z, world_pt.z)
                found = True

    if not found:
        return Vector((0.0, 0.0, 0.9)), 1.0

    center = (min_v + max_v) * 0.5
    radius = max((max_v - min_v).length * 0.5, 0.25)
    return center, radius


def _render_qa_views(payload: dict) -> dict:
    scene = bpy.context.scene
    output_dir = str(payload.get("outputDir") or os.path.join(tempfile.gettempdir(), "Universal3DHub_QA")).strip()
    os.makedirs(output_dir, exist_ok=True)
    prefix = re.sub(r"[^A-Za-z0-9_\-]+", "_", str(payload.get("prefix") or "qa")).strip("_") or "qa"
    target_name = payload.get("target")

    req_views = payload.get("views")
    if not isinstance(req_views, list) or not req_views:
        req_views = ["front", "side_r", "back", "top_3q"]

    res_raw = payload.get("resolution")
    width, height = 512, 512
    if isinstance(res_raw, (list, tuple)) and len(res_raw) >= 2:
        width = max(256, min(1024, int(res_raw[0])))
        height = max(256, min(1024, int(res_raw[1])))

    center, radius = _compute_qa_bounds(target_name)
    dist = max(radius * 2.45, 0.85)

    view_offsets = {
        "front": Vector((0.0, -dist, 0.0)),
        "side_r": Vector((dist, 0.0, 0.0)),
        "back": Vector((0.0, dist, 0.0)),
        "top_3q": Vector((dist * 0.65, -dist * 0.65, dist * 0.55)),
    }

    render = scene.render
    prev_engine = render.engine
    prev_res_x = render.resolution_x
    prev_res_y = render.resolution_y
    prev_res_pct = render.resolution_percentage
    prev_filepath = render.filepath
    prev_format = render.image_settings.file_format
    prev_camera = scene.camera

    cam_data = bpy.data.cameras.new(name="_Hub_QA_CamData")
    cam_data.lens = 42.0
    cam_data.clip_start = 0.01
    cam_data.clip_end = max(100.0, dist * 20.0)
    cam_obj = bpy.data.objects.new(name="_Hub_QA_Cam", object_data=cam_data)
    scene.collection.objects.link(cam_obj)

    rendered_views = []
    image_paths = []
    try:
        # Предпочитаем Workbench (0.2-0.4 сек на кадр, минимальный расход 8 ГБ VRAM)
        with contextlib.suppress(Exception):
            render.engine = "BLENDER_WORKBENCH"
        if render.engine != "BLENDER_WORKBENCH":
            with contextlib.suppress(Exception):
                render.engine = "BLENDER_EEVEE_NEXT"
        if render.engine not in ("BLENDER_WORKBENCH", "BLENDER_EEVEE_NEXT"):
            with contextlib.suppress(Exception):
                render.engine = "BLENDER_EEVEE"

        render.resolution_x = width
        render.resolution_y = height
        render.resolution_percentage = 100
        render.image_settings.file_format = "PNG"
        scene.camera = cam_obj

        for raw_view in req_views:
            view_key = str(raw_view).strip().lower()
            if view_key not in view_offsets:
                continue
            cam_pos = center + view_offsets[view_key]
            cam_obj.location = cam_pos
            direction = (center - cam_pos).normalized()
            cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()

            out_path = os.path.join(output_dir, f"{prefix}_{view_key}.png").replace("\\", "/")
            render.filepath = out_path
            bpy.ops.render.render(write_still=True)

            rendered_views.append({"view": view_key, "path": out_path})
            image_paths.append(out_path)
    finally:
        render.engine = prev_engine
        render.resolution_x = prev_res_x
        render.resolution_y = prev_res_y
        render.resolution_percentage = prev_res_pct
        render.filepath = prev_filepath
        render.image_settings.file_format = prev_format
        scene.camera = prev_camera
        with contextlib.suppress(Exception):
            bpy.data.objects.remove(cam_obj, do_unlink=True)
        with contextlib.suppress(Exception):
            bpy.data.cameras.remove(cam_data)

    _mark_command("render_qa_views")
    return {
        "ok": True,
        "output": f"Снято {len(rendered_views)} QA-ракурсов ({render.engine}) в {output_dir}.",
        "error": "",
        "data": {
            "outputDir": output_dir.replace("\\", "/"),
            "views": rendered_views,
            "imagePaths": image_paths,
        },
    }
```

### `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs` (строки 200-330 из 679)

```csharp
    {
        var payload = new Dictionary<string, object?>(actionPayload, StringComparer.OrdinalIgnoreCase)
        {
            ["cmd"] = "action"
        };
        return SendTcpCommandAsync(settings.BlenderLivePort, payload, ct, timeoutMs);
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
        CancellationToken ct = default)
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
        return ExecuteBlenderStructuredActionAsync(payload, settings, ct, timeoutMs: 45000);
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

    public Task<LiveExecutionResult> InspectMaxSceneAsync(AppSettings settings, CancellationToken ct, int maxObjects = 60)
    {
        return SendTcpCommandAsync(settings.MaxLivePort, new { cmd = "inspect_scene", maxObjects }, ct, timeoutMs: 20000);
    }

    public Task<LiveExecutionResult> ExecuteMaxStructuredActionAsync(
        Dictionary<string, object?> actionPayload,
```

### `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs` (строки 1190-1280 из 2073)

```csharp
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

        if (toolLower == "render_qa_check")
        {
            if (station is not CopilotContext.Blender and not CopilotContext.DAZ)
            {
                return ($"[ОШИБКА render_qa_check]: Инструмент 4-ракурсного авто-рендера поддерживается для Blender и DAZ Studio (текущая станция: {station}).", false);
            }

            string? target = null;
            string? focus = null;
            IReadOnlyList<string>? views = null;
            try
            {
                using var doc = JsonDocument.Parse(req.RawJson);
                var root = doc.RootElement;
                if (root.TryGetProperty("target", out var tProp)) target = tProp.GetString();
                if (root.TryGetProperty("focus", out var fProp)) focus = fProp.GetString();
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

            var qaDir = ResolveQaViewsOutputDir(settings, _getActiveManifest());
            Directory.CreateDirectory(qaDir);
            _appendMainLog($"[{stationLabel} Agent {step}/{maxSteps}] Авто-рендер QA ракурсов в {qaDir}...");

            var res = station == CopilotContext.Blender
                ? await _liveBridge.CaptureBlenderQaViewsAsync(settings, qaDir, target, views, ct: CancellationToken.None)
                : await _liveBridge.CaptureDazQaViewsAsync(settings, qaDir, target, views, ct: CancellationToken.None);

            if (!res.Ok)
            {
                LastCopilotError = $"[{stationLabel} Agent/render_qa_check] {res.Error}";
                _reportCliError(LastCopilotError);
                AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] Ошибка QA-рендера: {res.Error}", station);
                return ($"[ОШИБКА render_qa_check]: {res.Error}", false);
            }

            var capturedViews = LiveBridgeService.ParseQaCaptureViews(res.DataJson);
            if (capturedViews.Count == 0)
            {
                capturedViews = LiveBridgeService.BuildExpectedQaViewPaths(qaDir, views: views)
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
                    _appendMainLog($"[{stationLabel} QA WARN] Не удалось склеить коллаж: {ex.Message}");
                }
            }

            _pendingAgentQaCapture = collage;
            var attachedText = collage is not null ? " + коллаж прикреплён для VLM" : string.Empty;
            AddSystemNote($"[{stationLabel} Agent {step}/{maxSteps}] {res.Output}{attachedText}", station);
            var prompt = BuildQaVlmObservationPrompt(station, target, focus, capturedViews, collage is not null);
            return (prompt, false);
```

### `Universal3DHub/Universal3DHub.Tests/QaRenderAndCaptureTests.cs` (141 строк)

```csharp
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.ViewModels;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class QaRenderAndCaptureTests
{
    [Fact]
    public void BuildExpectedQaViewPaths_ProducesPredictableFourAnglePngPaths()
    {
        var paths = LiveBridgeService.BuildExpectedQaViewPaths(@"D:\Hub\Staging\ElfDress\qa_views");

        Assert.Equal(4, paths.Count);
        Assert.Equal("front", paths[0].View);
        Assert.EndsWith("/qa_front.png", paths[0].Path, StringComparison.Ordinal);
        Assert.Equal("side_r", paths[1].View);
        Assert.EndsWith("/qa_side_r.png", paths[1].Path, StringComparison.Ordinal);
        Assert.Equal("back", paths[2].View);
        Assert.EndsWith("/qa_back.png", paths[2].Path, StringComparison.Ordinal);
        Assert.Equal("top_3q", paths[3].View);
        Assert.EndsWith("/qa_top_3q.png", paths[3].Path, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseQaCaptureViews_ParsesBothViewsArrayAndImagePathsFallback()
    {
        var jsonWithViews = """
                            {
                              "outputDir": "D:/Hub/Staging/Test/qa_views",
                              "views": [
                                { "view": "front", "path": "D:/Hub/Staging/Test/qa_views/qa_front.png" },
                                { "view": "back", "path": "D:/Hub/Staging/Test/qa_views/qa_back.png" }
                              ]
                            }
                            """;

        var parsed = LiveBridgeService.ParseQaCaptureViews(jsonWithViews);
        Assert.Equal(2, parsed.Count);
        Assert.Equal("front", parsed[0].View);
        Assert.Equal("D:/Hub/Staging/Test/qa_views/qa_back.png", parsed[1].Path);

        var jsonImagePathsOnly = """
                                 {
                                   "imagePaths": [
                                     "C:/tmp/qa_front.png",
                                     "C:/tmp/qa_side_r.png"
                                   ]
                                 }
                                 """;

        var fallbackParsed = LiveBridgeService.ParseQaCaptureViews(jsonImagePathsOnly);
        Assert.Equal(2, fallbackParsed.Count);
        Assert.Equal("front", fallbackParsed[0].View);
        Assert.Equal("side_r", fallbackParsed[1].View);
    }

    [Fact]
    public void ResolveQaViewsOutputDir_And_BuildQaVlmObservationPrompt_WorkAsExpected()
    {
        var settings = new AppSettings { WorkspaceRoot = Path.Combine(Path.GetTempPath(), "U3DH_QaWs") };
        var manifest = new PipelineManifest { AssetName = "Elven Gown v2!" };

        var dir = AiCopilotViewModel.ResolveQaViewsOutputDir(settings, manifest);
        Assert.Contains("Elven_Gown_v2", dir, StringComparison.Ordinal);
        Assert.EndsWith("qa_views", dir, StringComparison.Ordinal);

        var views = LiveBridgeService.BuildExpectedQaViewPaths(dir);
        var withVlm = AiCopilotViewModel.BuildQaVlmObservationPrompt(
            CopilotContext.Blender,
            "Genesis8Female",
            "клиппинг юбки",
            views,
            hasCollageAttached: true);

        Assert.Contains("снято ракурсов = 4", withVlm, StringComparison.Ordinal);
        Assert.Contains("клиппинг юбки", withVlm, StringComparison.Ordinal);
        Assert.Contains("Коллаж 2x2", withVlm, StringComparison.Ordinal);
        Assert.Contains("qa_top_3q.png", withVlm, StringComparison.Ordinal);
    }

    [Fact]
    public void ComposeQaCollageFromFiles_CreatesValidPngCollageFromFourViews()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"U3DH_QaCollage_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var expected = LiveBridgeService.BuildExpectedQaViewPaths(tempDir);
            foreach (var v in expected)
            {
                WriteSolidTestPng(v.Path, 16, 16, Colors.CornflowerBlue);
            }

            var collagePath = Path.Combine(tempDir, "qa_collage.png");
            var captureService = new WindowCaptureService();
            var result = captureService.ComposeQaCollageFromFiles(expected, collagePath, canvasSize: 512);

            Assert.NotNull(result);
            Assert.Equal(512, result!.Width);
            Assert.Equal(512, result.Height);
            Assert.True(File.Exists(collagePath));

            var decoded = Convert.FromBase64String(result.Base64Png);
            Assert.True(decoded.Length > 100);
            // PNG magic bytes: 89 50 4E 47
            Assert.Equal(0x89, decoded[0]);
            Assert.Equal(0x50, decoded[1]);
            Assert.Equal(0x4E, decoded[2]);
            Assert.Equal(0x47, decoded[3]);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    private static void WriteSolidTestPng(string path, int width, int height, Color color)
    {
        var pixels = new byte[width * height * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = color.B;
            pixels[i + 1] = color.G;
            pixels[i + 2] = color.R;
            pixels[i + 3] = 255;
        }

        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        bmp.Freeze();

        using var fs = File.Create(path);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        encoder.Save(fs);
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