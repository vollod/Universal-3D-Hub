using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

/// <summary>
/// Двухфазный оркестратор генерации 3D-ассетов по фото/скриншоту (Фаза 3, T-125):
/// 1) <see cref="BuildPlanSpecAsync"/> — сборка и сохранение <c>i23d_spec.json</c> (status = awaiting_confirmation)
///    с честным указанием исполнителя каждой части (i23d_worker / blender_rigging / fit_clothing_layers / generative_texture_service).
/// 2) <see cref="ExecutePlanSpecAsync"/> — однократная выгрузка LLM из VRAM, пакетный запуск
///    <c>Scripts/i23d_worker.py</c> по всем seeds, достройка PBR-карт и запись provenance.
/// </summary>
public sealed class ImageTo3dService
{
    private readonly IProcessRunner _processRunner;
    private readonly LocalAiService? _localAiService;

    public ImageTo3dService(IProcessRunner processRunner, LocalAiService? localAiService = null)
    {
        ArgumentNullException.ThrowIfNull(processRunner);
        _processRunner = processRunner;
        _localAiService = localAiService;
    }

    public Task<ImageTo3dResult> BuildPlanSpecAsync(
        ImageTo3dRequest request,
        AppSettings settings,
        string? jobDir = null,
        Action<string>? log = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(settings);
        ct.ThrowIfCancellationRequested();

        var sink = log ?? (_ => { });
        var effectiveAssetName = SanitizeAssetName(request.AssetName);
        var jobId = $"Job_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{effectiveAssetName}";
        var specId = $"i23d_{DateTime.UtcNow:yyyyMMdd_HHmmssfff}";

        var targetDir = !string.IsNullOrWhiteSpace(request.OutputDir)
            ? request.OutputDir.Trim()
            : !string.IsNullOrWhiteSpace(jobDir)
                ? Path.Combine(jobDir.Trim(), "ImageTo3D")
                : Path.Combine(settings.StagingDir, jobId, "ImageTo3D");

        Directory.CreateDirectory(targetDir);

        var refPath = request.ReferenceImagePath?.Trim() ?? string.Empty;
        var (refWidth, refHeight) = TryReadImageDimensions(refPath);
        var refSha = ComputeSha256(refPath);

        var seedList = ResolveSeedBatch(request, settings);
        var effectiveQuality = request.Quality;
        var effectiveBackend = request.BackendOverride ?? ParseBackendKind(settings.I23dBackend);
        var effectiveTimeout = AppSettings.NormalizeI23dTimeoutSeconds(
            request.TimeoutSeconds > 0 ? request.TimeoutSeconds : settings.I23dTimeoutSeconds);

        var analysisWarnings = new List<string>();
        if (string.IsNullOrWhiteSpace(refPath) || !File.Exists(refPath))
        {
            analysisWarnings.Add($"Файл референса не найден на диске: {refPath}");
        }
        if (request.AssetKind is ImageTo3dAssetKind.HumanoidCharacter or ImageTo3dAssetKind.QuadrupedAnimal)
        {
            analysisWarnings.Add("Генератор выдаёт статический меш без рига; кости и веса навешиваются отдельным шагом в Blender.");
        }
        if (request.ExportTarget == NodeType.DAZ)
        {
            analysisWarnings.Add("В DAZ Studio результат импортируется как статический пропс (+Y up, см, пивот в (0,0,0)), не как Genesis-фигура.");
        }
        if (request.ExportTarget is NodeType.Unity or NodeType.Unreal or NodeType.ModKit)
        {
            analysisWarnings.Add($"Станция {request.ExportTarget} — конечная точка: правки меша/UV выполняются в Blender/Max перед экспортом.");
        }

        var spec = new I23dSpec
        {
            SchemaVersion = I23dSpec.CurrentSchemaVersion,
            SpecId = specId,
            JobId = jobId,
            AssetName = effectiveAssetName,
            Task = string.IsNullOrWhiteSpace(request.Task)
                ? $"Реконструкция 3D-ассета '{effectiveAssetName}' по изображению."
                : request.Task.Trim(),
            Mode = request.Mode,
            AssetKind = request.AssetKind,
            Reference = new I23dReferenceInfo
            {
                ImagePath = refPath,
                SourceKind = string.IsNullOrWhiteSpace(request.ReferenceSourceKind) ? "file" : request.ReferenceSourceKind.Trim(),
                Width = refWidth,
                Height = refHeight,
                Sha256 = refSha,
                CapturedAtUtc = DateTime.UtcNow.ToString("O")
            },
            Analysis = new I23dAnalysisInfo
            {
                Summary = $"Подготовлен план генерации ({request.Mode}) для типа {request.AssetKind} с пакетом из {seedList.Count} seed.",
                DetectedAssetKind = request.AssetKind,
                HasMultipleViews = false,
                HasCleanBackground = false,
                EstimatedPolyBudget = request.AssetKind == ImageTo3dAssetKind.StaticProp ? 12000 : 25000,
                RecommendedMode = request.Mode,
                Warnings = analysisWarnings
            },
            Components = BuildComponentList(request, seedList, effectiveQuality),
            Seeds = seedList,
            Quality = effectiveQuality,
            Qa = new I23dQaSettings
            {
                CaptureViews = true,
                ViewCount = 4,
                MinUvNonOverlapPercent = 95.0,
                MaxRefinementIterations = 3,
                RequireWatertightCheck = request.AssetKind == ImageTo3dAssetKind.StaticProp,
                CompareSeedPreviews = seedList.Count > 1 || effectiveQuality == I23dQualityLevel.Best
            },
            ExportTarget = request.DirectImportTo3dsMax ? NodeType.Max3ds : request.ExportTarget,
            DirectImportTo3dsMax = request.DirectImportTo3dsMax,
            Backend = effectiveBackend,
            LowVramMode = request.LowVramMode && settings.I23dLowVramMode,
            CpuOffload = request.CpuOffload && settings.I23dCpuOffload,
            AllowCloudBackend = settings.EnableCloudI23d,
            TimeoutSeconds = effectiveTimeout,
            Status = I23dSpecStatus.AwaitingConfirmation,
            CreatedAtUtc = DateTime.UtcNow.ToString("O"),
            UpdatedAtUtc = DateTime.UtcNow.ToString("O"),
            UserNotes = request.UserNotes?.Trim() ?? string.Empty
        };

        if (!spec.Validate(out var validationErrors))
        {
            var errMsg = string.Join(" ", validationErrors);
            sink($"[i23d] Ошибка валидации спеки: {errMsg}");
            return Task.FromResult(new ImageTo3dResult
            {
                Ok = false,
                Error = errMsg,
                Status = I23dSpecStatus.Failed,
                Spec = spec,
                Warnings = validationErrors
            });
        }

        var specPath = Path.Combine(targetDir, I23dSpec.DefaultFileName);
        spec.SaveToFile(specPath);

        var summary = spec.BuildHumanReadableSummary();
        sink($"[i23d] Спека сохранена (ожидает подтверждения): {specPath}");

        return Task.FromResult(new ImageTo3dResult
        {
            Ok = true,
            SpecPath = specPath,
            Status = spec.Status,
            Spec = spec,
            OutputFiles = [specPath],
            Summary = summary,
            Warnings = analysisWarnings
        });
    }

    public static I23dSpec ApproveAndSaveSpec(
        string specPath,
        string? userNotes = null,
        IReadOnlyDictionary<I23dComponentPart, bool>? componentOverrides = null,
        IReadOnlyList<long>? seedsOverride = null)
    {
        var spec = I23dSpec.LoadFromFile(specPath);
        if (componentOverrides is not null)
        {
            foreach (var kv in componentOverrides)
            {
                spec.SetComponentEnabled(kv.Key, kv.Value);
            }
        }
        if (seedsOverride is { Count: > 0 })
        {
            spec.Seeds = [.. seedsOverride];
            var meshComp = spec.GetComponent(I23dComponentPart.Mesh);
            if (meshComp is not null)
            {
                meshComp.Seeds = [.. seedsOverride];
            }
        }
        spec.MarkApproved(userNotes);
        spec.SaveToFile(specPath);
        return spec;
    }

    public async Task<ImageTo3dResult> ExecutePlanSpecAsync(
        string specPath,
        AppSettings settings,
        PipelineManifest? manifest = null,
        Action<string>? log = null,
        bool dryRun = false,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(specPath);
        ArgumentNullException.ThrowIfNull(settings);

        var sink = log ?? (_ => { });
        if (!File.Exists(specPath))
        {
            return new ImageTo3dResult
            {
                Ok = false,
                Error = $"Файл спеки i23d_spec.json не найден: {specPath}",
                SpecPath = specPath,
                Status = I23dSpecStatus.Failed
            };
        }

        I23dSpec spec;
        try
        {
            spec = I23dSpec.LoadFromFile(specPath);
        }
        catch (Exception ex)
        {
            return new ImageTo3dResult
            {
                Ok = false,
                Error = $"Ошибка чтения i23d_spec.json: {ex.Message}",
                SpecPath = specPath,
                Status = I23dSpecStatus.Failed
            };
        }

        if (!dryRun && spec.Status != I23dSpecStatus.Approved)
        {
            return new ImageTo3dResult
            {
                Ok = false,
                Error = $"Генерация заблокирована: статус спеки '{spec.Status}'. Сначала подтвердите план (status = approved).",
                SpecPath = specPath,
                Status = spec.Status,
                Spec = spec,
                Summary = spec.BuildHumanReadableSummary()
            };
        }

        if (spec.Backend == I23dBackendKind.CloudApi && (!spec.AllowCloudBackend || !settings.EnableCloudI23d))
        {
            return new ImageTo3dResult
            {
                Ok = false,
                Error = "Облачный бэкенд image-to-3D отключён в настройках (EnableCloudI23d = false).",
                SpecPath = specPath,
                Status = I23dSpecStatus.Failed,
                Spec = spec
            };
        }

        if (!spec.Validate(out var validationErrors))
        {
            return new ImageTo3dResult
            {
                Ok = false,
                Error = string.Join(" ", validationErrors),
                SpecPath = specPath,
                Status = I23dSpecStatus.Failed,
                Spec = spec,
                Warnings = validationErrors
            };
        }

        var outputDir = Path.GetDirectoryName(Path.GetFullPath(specPath)) ?? settings.StagingDir;
        var reportPath = Path.Combine(outputDir, I23dReport.DefaultFileName);
        var workerScript = ResolveWorkerScriptPath(settings);
        if (string.IsNullOrWhiteSpace(workerScript) || !File.Exists(workerScript))
        {
            return new ImageTo3dResult
            {
                Ok = false,
                Error = $"Скрипт воркера i23d_worker.py не найден (проверьте ScriptsDirectory / I23dWorkerScriptPath).",
                SpecPath = specPath,
                ReportPath = reportPath,
                Status = I23dSpecStatus.Failed,
                Spec = spec
            };
        }

        var pythonExe = ResolvePythonExecutable(settings.I23dPythonExePath);
        var effectiveTimeout = AppSettings.NormalizeI23dTimeoutSeconds(
            Math.Min(spec.TimeoutSeconds > 0 ? spec.TimeoutSeconds : AppSettings.DefaultI23dTimeoutSeconds,
                settings.I23dTimeoutSeconds > 0 ? settings.I23dTimeoutSeconds : AppSettings.DefaultI23dTimeoutSeconds));

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(effectiveTimeout));

        // Однократная выгрузка LLM/VLM из VRAM перед пакетным запуском воркера (правило VRAM-дисциплины).
        if (!dryRun && settings.UnloadAiBeforeI23dGeneration && _localAiService is not null)
        {
            sink("[i23d] Однократная выгрузка LLM/VLM из VRAM перед пакетным запуском i23d_worker.py...");
            await _localAiService.UnloadVramWithReportAsync(
                settings,
                VramWorkloadKind.Heavy3DStep,
                sink,
                timeoutCts.Token,
                force: false,
                stepDetail: "i23d_worker_batch").ConfigureAwait(false);
        }

        spec.Status = I23dSpecStatus.Running;
        spec.SaveToFile(specPath);

        var args = new List<string>
        {
            workerScript,
            "--spec", specPath,
            "--report", reportPath,
            "--comfy-url", settings.I23dComfyUiBaseUrl,
            "--gradio-url", settings.I23dGradioPinokioBaseUrl,
            "--timeout", effectiveTimeout.ToString(CultureInfo.InvariantCulture)
        };

        var workflowPath = ResolveWorkflowPath(settings, workerScript);
        if (!string.IsNullOrWhiteSpace(workflowPath) && File.Exists(workflowPath))
        {
            args.Add("--workflow");
            args.Add(workflowPath);
        }
        if (dryRun)
        {
            args.Add("--dry-run");
        }

        sink($"[i23d] Запуск пакетного воркера: {pythonExe} ({spec.Seeds.Count} seeds, low_vram={spec.LowVramMode}, cpu_offload={spec.CpuOffload}, timeout={effectiveTimeout}s)");

        var procRes = await _processRunner.RunAsync(
            pythonExe,
            args,
            outputDir,
            environmentVariables: null,
            onOutputLine: line => ForwardWorkerProgress(line, sink),
            onErrorLine: line => { if (!string.IsNullOrWhiteSpace(line)) sink($"[i23d:stderr] {line}"); },
            timeoutCts.Token).ConfigureAwait(false);

        I23dReport? report = null;
        if (File.Exists(reportPath))
        {
            try
            {
                report = I23dReport.LoadFromFile(reportPath);
            }
            catch (Exception ex)
            {
                sink($"[i23d] Не удалось прочитать i23d_report.json: {ex.Message}");
            }
        }

        var warnings = new List<string>();
        if (report is not null)
        {
            warnings.AddRange(report.Warnings);
        }

        var outputFiles = new List<string> { specPath };
        if (File.Exists(reportPath))
        {
            outputFiles.Add(reportPath);
        }

        var ok = procRes.IsSuccess && report is { Ok: true };
        if (!ok)
        {
            spec.Status = I23dSpecStatus.Failed;
            spec.SaveToFile(specPath);

            var errorMessage = !string.IsNullOrWhiteSpace(report?.Error)
                ? report.Error
                : !string.IsNullOrWhiteSpace(procRes.StandardError)
                    ? procRes.StandardError.Trim()
                    : $"i23d_worker.py завершился с кодом {procRes.ExitCode}.";

            return new ImageTo3dResult
            {
                Ok = false,
                Error = errorMessage,
                SpecPath = specPath,
                ReportPath = reportPath,
                Status = I23dSpecStatus.Failed,
                Spec = spec,
                Report = report,
                OutputFiles = outputFiles,
                Warnings = warnings
            };
        }

        // Если включён компонент текстур и есть Diffuse без карт-компаньонов, достраиваем PBR-набор.
        var texComp = spec.GetComponent(I23dComponentPart.Texture);
        if (!dryRun
            && texComp is { Enabled: true }
            && report is not null
            && report.GeneratedTextures.TryGetValue("D", out var diffusePath)
            && File.Exists(diffusePath)
            && !report.GeneratedTextures.ContainsKey("N"))
        {
            try
            {
                var pbrDir = Path.Combine(outputDir, "textures");
                Directory.CreateDirectory(pbrDir);
                var (nPath, rPath, mPath, aoPath) = GenerativeTextureService.SynthesizeCompanionPbrMaps(
                    diffusePath,
                    pbrDir,
                    $"T_{spec.AssetName}");
                report.GeneratedTextures["N"] = nPath;
                report.GeneratedTextures["R"] = rPath;
                report.GeneratedTextures["M"] = mPath;
                report.GeneratedTextures["AO"] = aoPath;

                var validation = GenerativeTextureService.ValidatePbrTextureSet(
                [
                    (PbrMapKind.Diffuse, diffusePath),
                    (PbrMapKind.Normal, nPath),
                    (PbrMapKind.Roughness, rPath),
                    (PbrMapKind.Metallic, mPath),
                    (PbrMapKind.Ao, aoPath)
                ]);
                if (!validation.Passed)
                {
                    warnings.Add($"PBR-валидация: {validation.Summary}");
                }
                outputFiles.AddRange([diffusePath, nPath, rPath, mPath, aoPath]);
            }
            catch (Exception ex)
            {
                warnings.Add($"Не удалось синтезировать companion PBR-карты: {ex.Message}");
            }
        }

        if (report is not null)
        {
            report.Provenance ??= new ImageTo3dProvenance
            {
                BackendModel = report.ModelName,
                BackendKind = report.BackendUsed,
                License = report.ModelLicense,
                Seed = report.SelectedSeed ?? spec.Seeds.FirstOrDefault(),
                ReferenceImagePath = spec.Reference.ImagePath,
                ReferenceSha256 = spec.Reference.Sha256,
                GeneratedAtUtc = DateTime.UtcNow.ToString("O"),
                Quality = spec.Quality,
                Mode = spec.Mode,
                AssetKind = spec.AssetKind,
                ExportTarget = spec.ExportTarget,
                IsStaticPropOutput = true,
                RigSource = ResolveHonestRigSource(spec.AssetKind, spec.GetComponent(I23dComponentPart.Rig)?.Enabled == true)
            };
            report.Warnings = warnings;
            report.SaveToFile(reportPath);

            if (!string.IsNullOrWhiteSpace(report.SelectedMeshPath))
            {
                outputFiles.Add(report.SelectedMeshPath);
            }
        }

        if (manifest is not null && report is not null)
        {
            manifest.FbxFilePath = report.SelectedMeshPath;
            manifest.CreativeContext.StationWorkLog.Add(
                $"[i23d] Сгенерирован '{spec.AssetName}' (backend={report.BackendUsed}, seed={report.SelectedSeed}, quality={spec.Quality}).");
            manifest.RecordProvenance(
                sourceStation: NodeType.Blender,
                targetStation: spec.ExportTarget,
                sourceAssetPath: spec.Reference.ImagePath,
                skeletonGeneration: "StaticProp");
        }

        spec.Status = I23dSpecStatus.Completed;
        spec.SaveToFile(specPath);

        return new ImageTo3dResult
        {
            Ok = true,
            SpecPath = specPath,
            ReportPath = reportPath,
            Status = I23dSpecStatus.Completed,
            Spec = spec,
            Report = report,
            SelectedMeshPath = report?.SelectedMeshPath ?? string.Empty,
            SelectedSeed = report?.SelectedSeed,
            BackendUsed = report?.BackendUsed ?? string.Empty,
            OutputFiles = outputFiles.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            Provenance = report?.Provenance,
            Summary = $"Готово: {spec.AssetName}, backend={report?.BackendUsed}, seed={report?.SelectedSeed}.",
            Warnings = warnings
        };
    }

    public static string ResolveHonestRigSource(ImageTo3dAssetKind assetKind, bool includeRig)
    {
        if (assetKind == ImageTo3dAssetKind.Clothing)
        {
            return "fit_clothing_layers";
        }
        if (assetKind == ImageTo3dAssetKind.ClothSimMesh)
        {
            return "blender_cloth_sim";
        }
        if (assetKind is ImageTo3dAssetKind.HumanoidCharacter or ImageTo3dAssetKind.QuadrupedAnimal)
        {
            return includeRig ? "blender_rigging" : "not_required";
        }
        return includeRig ? "blender_rigging" : "not_required";
    }

    private static List<I23dComponentSpec> BuildComponentList(
        ImageTo3dRequest request,
        List<long> seeds,
        I23dQualityLevel quality)
    {
        var wantsMesh = request.Mode != ImageTo3dMode.TextureOnlyFromImage;
        var wantsPbr = request.Mode == ImageTo3dMode.FullMeshAndPbr
            || request.Mode == ImageTo3dMode.TextureOnlyFromImage
            || request.IncludeTexture;
        var wantsVertexColors = request.Mode == ImageTo3dMode.MeshWithVertexColor || request.IncludeVertexColor;
        var wantsRig = request.IncludeRig
            || request.AssetKind is ImageTo3dAssetKind.HumanoidCharacter or ImageTo3dAssetKind.QuadrupedAnimal or ImageTo3dAssetKind.Clothing;

        var rigSource = ResolveHonestRigSource(request.AssetKind, wantsRig);

        return
        [
            new I23dComponentSpec
            {
                Part = I23dComponentPart.Mesh,
                Source = "i23d_worker",
                Seeds = [.. seeds],
                Quality = quality,
                Check = "watertight_or_qa_views",
                Enabled = wantsMesh,
                Description = "Базовая 3D-геометрия (статический пропс без рига и морфов)."
            },
            new I23dComponentSpec
            {
                Part = I23dComponentPart.Uv,
                Source = "i23d_worker",
                Seeds = [],
                Quality = quality,
                Check = "non_overlap >= 95%",
                Enabled = wantsMesh && request.IncludeUv,
                Description = "Автоматическая UV0/UV1-развёртка (доводка в Blender)."
            },
            new I23dComponentSpec
            {
                Part = I23dComponentPart.Colors,
                Source = wantsVertexColors ? "i23d_worker" : "generative_texture_service",
                Seeds = [],
                Quality = quality,
                Maps = wantsVertexColors ? ["VertexColor"] : ["D"],
                Check = "color_coverage",
                Enabled = wantsVertexColors || wantsPbr,
                Description = wantsVertexColors ? "Цвет вершин (Vertex Color)." : "Базовый цвет для запекания в текстуру _D."
            },
            new I23dComponentSpec
            {
                Part = I23dComponentPart.Texture,
                Source = "generative_texture_service",
                Seeds = [],
                Quality = quality,
                Maps = ["D", "N", "ORM"],
                Check = "pbr_validation",
                Enabled = wantsPbr,
                Description = "PBR-набор текстур (_D, _N, _ORM) через GenerativeTextureService."
            },
            new I23dComponentSpec
            {
                Part = I23dComponentPart.Rig,
                Source = rigSource,
                Seeds = [],
                Quality = quality,
                Check = "max_weights <= 4",
                Enabled = wantsRig && !string.Equals(rigSource, "not_required", StringComparison.OrdinalIgnoreCase),
                Description = rigSource switch
                {
                    "fit_clothing_layers" => "Подгонка одежды и перенос весов через fit_clothing_layers в Blender.",
                    "blender_cloth_sim" => "Настройка ткани/CLOTH в Blender.",
                    "blender_rigging" => "Отдельный шаг авто-риггинга по bone_mapping.json в Blender (не воркер).",
                    _ => "Риг не требуется (статический пропс)."
                }
            }
        ];
    }

    private static List<long> ResolveSeedBatch(ImageTo3dRequest request, AppSettings settings)
    {
        if (request.Seeds.Count > 0)
        {
            return [.. request.Seeds.Distinct()];
        }

        var count = AppSettings.NormalizeI23dSeedCount(settings.I23dDefaultSeedCount);
        if (request.Quality == I23dQualityLevel.Best && count < 3)
        {
            count = 3;
        }

        var seeds = new List<long>(count);
        for (var i = 0; i < count; i++)
        {
            seeds.Add(101 + (i * 101));
        }
        return seeds;
    }

    private static I23dBackendKind ParseBackendKind(string? value)
    {
        return (value ?? "auto").Trim().ToLowerInvariant() switch
        {
            "comfyui" or "comfy" => I23dBackendKind.ComfyUi,
            "gradio" or "gradio_pinokio" or "pinokio" => I23dBackendKind.GradioPinokio,
            "cloud" or "cloud_api" => I23dBackendKind.CloudApi,
            _ => I23dBackendKind.Auto
        };
    }

    private static string ResolveWorkerScriptPath(AppSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.I23dWorkerScriptPath) && File.Exists(settings.I23dWorkerScriptPath))
        {
            return settings.I23dWorkerScriptPath;
        }

        var inWorkspaceScripts = Path.Combine(settings.ScriptsDirectory, "i23d_worker.py");
        if (File.Exists(inWorkspaceScripts))
        {
            return inWorkspaceScripts;
        }

        var bundled = Path.Combine(AppContext.BaseDirectory, "Scripts", "i23d_worker.py");
        return File.Exists(bundled) ? bundled : inWorkspaceScripts;
    }

    private static string ResolveWorkflowPath(AppSettings settings, string workerScriptPath)
    {
        if (!string.IsNullOrWhiteSpace(settings.I23dComfyUiWorkflowPath) && File.Exists(settings.I23dComfyUiWorkflowPath))
        {
            return settings.I23dComfyUiWorkflowPath;
        }

        var sibling = Path.Combine(
            Path.GetDirectoryName(workerScriptPath) ?? settings.ScriptsDirectory,
            "comfyui_image_to_3d_workflow.json");
        if (File.Exists(sibling))
        {
            return sibling;
        }

        return Path.Combine(AppContext.BaseDirectory, "Scripts", "comfyui_image_to_3d_workflow.json");
    }

    private static string ResolvePythonExecutable(string? configured)
    {
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured))
        {
            return configured;
        }

        var candidateName = string.IsNullOrWhiteSpace(configured) ? "python" : configured.Trim();
        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        var sep = OperatingSystem.IsWindows() ? ';' : ':';
        var exts = OperatingSystem.IsWindows() && !candidateName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? new[] { ".exe", string.Empty }
            : new[] { string.Empty };

        foreach (var dir in pathEnv.Split(sep, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            foreach (var ext in exts)
            {
                try
                {
                    var full = Path.Combine(dir, candidateName + ext);
                    if (File.Exists(full))
                    {
                        return full;
                    }
                }
                catch
                {
                    // Пропускаем некорректные записи PATH.
                }
            }
        }

        return candidateName;
    }

    private static void ForwardWorkerProgress(string line, Action<string> sink)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return;
        }

        try
        {
            using var doc = JsonDocument.Parse(line);
            if (doc.RootElement.ValueKind == JsonValueKind.Object
                && doc.RootElement.TryGetProperty("message", out var msgProp))
            {
                var pct = doc.RootElement.TryGetProperty("progress", out var pctProp) && pctProp.TryGetDouble(out var p)
                    ? $"{p:0}%"
                    : string.Empty;
                sink($"[i23d {pct}] {msgProp.GetString()}");
                return;
            }
        }
        catch
        {
            // Обычная текстовая строка лога.
        }

        sink($"[i23d] {line}");
    }

    private static string SanitizeAssetName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Generated_Object";
        }

        var sb = new StringBuilder(name.Length);
        foreach (var ch in name.Trim())
        {
            sb.Append(char.IsLetterOrDigit(ch) || ch is '_' or '-' ? ch : '_');
        }
        var cleaned = sb.ToString().Trim('_');
        return string.IsNullOrWhiteSpace(cleaned) ? "Generated_Object" : cleaned;
    }

    private static string ComputeSha256(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return string.Empty;
        }

        try
        {
            using var stream = File.OpenRead(filePath);
            var hash = SHA256.HashData(stream);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
        catch
        {
            return string.Empty;
        }
    }

    private static (int Width, int Height) TryReadImageDimensions(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return (0, 0);
        }

        try
        {
            using var fs = File.OpenRead(filePath);
            if (fs.Length < 24)
            {
                return (0, 0);
            }

            Span<byte> header = stackalloc byte[24];
            if (fs.Read(header) < 24)
            {
                return (0, 0);
            }

            // PNG signature + IHDR chunk
            if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                && header[12] == (byte)'I' && header[13] == (byte)'H' && header[14] == (byte)'D' && header[15] == (byte)'R')
            {
                var w = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
                var h = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
                return (w, h);
            }
        }
        catch
        {
            // Игнорируем неподдерживаемый формат заголовка.
        }

        return (0, 0);
    }
}
