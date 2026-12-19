using System.Globalization;
using System.IO;
using Universal3DHub.Models;
using Universal3DHub.Services.Nodes;

namespace Universal3DHub.Services;

public sealed class PipelineRouter
{
    private readonly AppSettings _settings;
    private readonly BackupService _backupService;
    private readonly BoneMappingService _boneMappingService;
    private readonly LocalAiService _localAiService;
    private readonly Dictionary<NodeType, IBidirectionalNode> _adapters;
    private readonly LocalAiAdapter _localAiAdapter;

    private TaskCompletionSource<bool>? _manualPauseTcs;
    private readonly object _pauseLock = new();

    public PipelineRouter(
        AppSettings settings,
        BackupService backupService,
        BoneMappingService boneMappingService,
        LocalAiService localAiService,
        DazAdapter dazAdapter,
        BlenderAdapter blenderAdapter,
        MaxAdapter maxAdapter,
        ModKitAdapter modKitAdapter,
        UnrealAdapter unrealAdapter,
        UnityAdapter unityAdapter,
        LocalAiAdapter localAiAdapter)
    {
        _settings = settings;
        _backupService = backupService;
        _boneMappingService = boneMappingService;
        _localAiService = localAiService;
        _localAiAdapter = localAiAdapter;

        _adapters = new Dictionary<NodeType, IBidirectionalNode>
        {
            [NodeType.DAZ] = dazAdapter,
            [NodeType.Blender] = blenderAdapter,
            [NodeType.Max3ds] = maxAdapter,
            [NodeType.ModKit] = modKitAdapter,
            [NodeType.Unreal] = unrealAdapter,
            [NodeType.Unity] = unityAdapter
        };
    }

    public bool IsWaitingForManualResume
    {
        get
        {
            lock (_pauseLock)
            {
                return _manualPauseTcs is { Task.IsCompleted: false };
            }
        }
    }

    public event Action<bool>? WaitingStateChanged;

    public void ResumeManualStep()
    {
        lock (_pauseLock)
        {
            _manualPauseTcs?.TrySetResult(true);
            _manualPauseTcs = null;
        }
        WaitingStateChanged?.Invoke(false);
    }

    public JobContext InitializeJob(
        string assetName,
        AssetType assetType,
        TransferDirection direction,
        SkeletonType currentSkeleton,
        SkeletonType targetSkeleton,
        string sourceFbxPath,
        string texturesDir,
        string aiPrompt,
        IReadOnlyList<PipelineStep> steps,
        Action<string> log,
        Action<string> reportCliError)
    {
        _settings.EnsureWorkspaceDirectories();

        var jobId = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        var jobDir = Path.Combine(_settings.WorkspaceRoot, $"Job_{jobId}");
        var jobTexDir = Path.Combine(jobDir, "Textures");
        Directory.CreateDirectory(jobDir);
        Directory.CreateDirectory(jobTexDir);

        var currentFbxPath = Path.Combine(jobDir, "current.fbx");
        if (!string.IsNullOrWhiteSpace(sourceFbxPath) && File.Exists(sourceFbxPath))
        {
            File.Copy(sourceFbxPath, currentFbxPath, overwrite: true);
            log($"[Router] Исходный FBX скопирован в рабочий буфер: {currentFbxPath}");
        }

        if (!string.IsNullOrWhiteSpace(texturesDir) && Directory.Exists(texturesDir))
        {
            foreach (var file in Directory.GetFiles(texturesDir, "*.*", SearchOption.TopDirectoryOnly))
            {
                File.Copy(file, Path.Combine(jobTexDir, Path.GetFileName(file)), overwrite: true);
            }
            log($"[Router] Текстуры скопированы в: {jobTexDir}");
        }

        // Проверяем наличие и корректность bone_mapping.json для выбранного направления и поколения скелета
        if (File.Exists(_settings.BoneMappingFilePath))
        {
            var doc = _boneMappingService.LoadMapping(_settings.BoneMappingFilePath);
            var (_, _, profileName) = BoneMappingService.ResolveMappingSections(doc, direction, currentSkeleton, targetSkeleton);
            var effectiveMap = _boneMappingService.ResolveEffectiveBoneMap(doc, direction, _settings, currentSkeleton, targetSkeleton);
            log($"[BoneMapping] Загружен профиль '{profileName}' ({effectiveMap.Count} правил, {direction}, Twist1:1={!_settings.ForceMergeTwistToParent}, Pectoral1:1={_settings.PreservePectoralBones}).");
        }
        else
        {
            log($"[BoneMapping] Предупреждение: bone_mapping.json не найден по пути {_settings.BoneMappingFilePath}");
        }

        var indexedSteps = steps.Select((s, idx) =>
        {
            s.StepIndex = idx;
            s.Status = StepStatus.Pending;
            s.Note = string.Empty;
            return s;
        }).ToList();

        var manifest = new PipelineManifest
        {
            JobId = jobId,
            AssetName = string.IsNullOrWhiteSpace(assetName) ? $"Asset_{jobId}" : assetName.Trim(),
            AssetType = assetType,
            Direction = direction,
            CurrentSkeleton = currentSkeleton,
            TargetSkeleton = targetSkeleton,
            FbxFilePath = currentFbxPath,
            TexturesDir = jobTexDir,
            PipelineSteps = indexedSteps,
            AiDirectives = new AiDirectives { UserPrompt = aiPrompt.Trim() },
            BoneMappingPath = _settings.BoneMappingFilePath,
            ReferenceMeshes = new ReferenceMeshPaths
            {
                ZoiFemaleBodyFbxPath = _settings.ZoiFemaleBodyFbxPath,
                ZoiMaleBodyFbxPath = _settings.ZoiMaleBodyFbxPath,
                ZoiBaseSkeletonFbxPath = _settings.ZoiBaseSkeletonFbxPath
            },
            RiggingOptions = new RiggingOptionsContract
            {
                ForceMergeTwistToParent = _settings.ForceMergeTwistToParent,
                PreservePectoralBones = _settings.PreservePectoralBones,
                ExportAnatomicalMeshes = _settings.ExportAnatomicalMeshes,
                ExportMorphs = _settings.ExportMorphs,
                PreserveCustomProportions = _settings.PreserveCustomProportions,
                MaxBoneInfluencesPerVertex = _settings.MaxBoneInfluencesPerVertex,
                TargetAnimationFps = _settings.TargetAnimationFps,
                TextureProfile = _settings.TextureProfile
            },
            CreativeContext = new CreativeContextState
            {
                CurrentGoal = string.IsNullOrWhiteSpace(aiPrompt) ? $"Подготовка ассета {assetName} ({assetType}) для {targetSkeleton}" : aiPrompt.Trim(),
                TargetEngineProfile = targetSkeleton.ToString()
            }
        };

        var manifestPath = Path.Combine(jobDir, "manifest.json");
        manifest.SaveToFile(manifestPath);
        WriteActiveManifestMarker(manifestPath);
        log($"[Router] Создан контракт задачи: {manifestPath}");

        return new JobContext
        {
            JobDirectory = jobDir,
            ManifestPath = manifestPath,
            Manifest = manifest,
            Settings = _settings,
            Log = log,
            ReportCliError = reportCliError
        };
    }

    public async Task<bool> ExecutePipelineAsync(JobContext context, CancellationToken ct)
    {
        var steps = context.Manifest.PipelineSteps;
        if (steps.Count == 0)
        {
            context.Log("[Router] Ошибка: маршрут пуст. Добавьте хотя бы один узел.");
            return false;
        }

        context.Log($"[Router] Старт двустороннего маршрута ({context.Manifest.Direction}): {string.Join(" -> ", steps.Select(s => $"{s.Node}[{s.Mode}]"))}");

        for (var i = 0; i < steps.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var step = steps[i];
            step.Status = StepStatus.Running;
            context.Manifest.SaveToFile(context.ManifestPath);

            // Перед шагами LocalAI или Manual создаем обязательный бэкап текущего FBX
            if (step.Node == NodeType.LocalAI || step.Mode == StepExecutionMode.Manual)
            {
                _backupService.CreateFbxBackup(context, $"before_step_{step.StepIndex}_{step.Node}");
            }

            // Перед тяжелым 3D-процессом выгружаем LLM из VRAM при включенной опции
            if (step.Node is NodeType.Blender or NodeType.Max3ds or NodeType.ModKit or NodeType.Unreal or NodeType.Unity)
            {
                await _localAiService.UnloadVramModelAsync(context.Settings, context.Log, ct).ConfigureAwait(false);
            }

            NodeExecutionResult result;
            if (step.Node == NodeType.LocalAI)
            {
                result = await _localAiAdapter.ExecuteAsync(context, step.Mode, ct).ConfigureAwait(false);
            }
            else
            {
                var adapter = _adapters[step.Node];
                var isSourceExport = i == 0 && (step.Node == NodeType.DAZ || step.Node == NodeType.ModKit || !File.Exists(context.Manifest.FbxFilePath));
                result = isSourceExport
                    ? await adapter.ExportToWorkspaceAsync(context, step.Mode, ct).ConfigureAwait(false)
                    : await adapter.ImportFromWorkspaceAsync(context, step.Mode, ct).ConfigureAwait(false);
            }

            if (!result.Success)
            {
                step.Status = StepStatus.Failed;
                step.Note = result.Message;
                context.Manifest.SaveToFile(context.ManifestPath);
                context.Log($"[Router] Шаг #{step.StepIndex} ({step.Node}) завершился с ошибкой: {result.Message}");
                return false;
            }

            if (result.RequiresManualPause)
            {
                step.Status = StepStatus.WaitingForUser;
                step.Note = result.Message;
                context.Manifest.SaveToFile(context.ManifestPath);
                context.Log($"[Router] ПАУЗА (WaitingForUser): {result.Message}");

                await WaitForManualResumeAsync(ct).ConfigureAwait(false);
                context.Log($"[Router] Продолжение маршрута после ручной правки на шаге #{step.StepIndex} ({step.Node}).");
            }

            // Подтягиваем обновленные воркерами поля (PreviewRenders, MaterialSlots, UnmappedBones) с диска
            SyncExternalManifestUpdates(context);

            step.Status = StepStatus.Completed;
            step.Note = result.Message;
            context.Manifest.SaveToFile(context.ManifestPath);
            context.Log($"[Router] Шаг #{step.StepIndex} ({step.Node}) выполнен.");
        }

        context.Log($"[Router] Маршрут завершен успешно! Итоговый FBX: {context.Manifest.FbxFilePath}");
        return true;
    }

    private static void SyncExternalManifestUpdates(JobContext context)
    {
        if (!File.Exists(context.ManifestPath)) return;
        try
        {
            var onDisk = PipelineManifest.LoadFromFile(context.ManifestPath);
            context.Manifest.PreviewRenders = onDisk.PreviewRenders;
            context.Manifest.MaterialSlots = onDisk.MaterialSlots;
            context.Manifest.MaterialSpecsPath = onDisk.MaterialSpecsPath;
            context.Manifest.UnmappedBones = onDisk.UnmappedBones;
        }
        catch (Exception ex)
        {
            context.Log($"[Router] Предупреждение чтения обновлений manifest.json: {ex.Message}");
        }
    }

    private static void WriteActiveManifestMarker(string manifestPath)
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var dir = Path.Combine(appData, "Universal3DHub");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "active_manifest.txt"), manifestPath);
    }

    private async Task WaitForManualResumeAsync(CancellationToken ct)
    {
        TaskCompletionSource<bool> tcs;
        lock (_pauseLock)
        {
            _manualPauseTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            tcs = _manualPauseTcs;
        }

        WaitingStateChanged?.Invoke(true);

        using var reg = ct.Register(() =>
        {
            lock (_pauseLock)
            {
                _manualPauseTcs?.TrySetCanceled(ct);
                _manualPauseTcs = null;
            }
            WaitingStateChanged?.Invoke(false);
        });

        await tcs.Task.ConfigureAwait(false);
    }
}
