using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace Universal3DHub.Models;

public sealed class AppSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    // Интерфейс и поведение окна
    public AppThemeMode ThemeMode { get; set; } = AppThemeMode.System;
    public bool AutoYieldTo3DEditor { get; set; } = true;
    public double? FloatingCommandLeft { get; set; }
    public double? FloatingCommandTop { get; set; }
    public double FloatingCommandWidth { get; set; } = 420;
    public double FloatingCommandHeight { get; set; } = 310;

    // Рабочие директории
    public string WorkspaceRoot { get; set; } = @"D:\Ai_Box\3D_Hub_Workspace";
    public string ScriptsDirectory { get; set; } = @"D:\Ai_Box\3D_Hub_Workspace\Scripts";
    public string BoneMappingFilePath { get; set; } = Path.Combine(AppContext.BaseDirectory, "bone_mapping.json");

    // Исполняемые файлы 3D-пакетов и личные библиотеки DAZ
    public string BlenderExePath { get; set; } = @"C:\Program Files\Blender Foundation\Blender 4.2\blender.exe";
    public string MaxExePath { get; set; } = @"C:\Program Files\Autodesk\3ds Max 2024\3dsmax.exe";
    public string MaxBatchExePath { get; set; } = @"C:\Program Files\Autodesk\3ds Max 2024\3dsmaxbatch.exe";
    public string DazExePath { get; set; } = @"C:\Program Files\DAZ 3D\DAZStudio4\DAZStudio.exe";
    public string DazCustomLibrary1Dir { get; set; } = string.Empty;
    public string DazCustomLibrary2Dir { get; set; } = string.Empty;
    public string ModKitProjectsDir { get; set; } = @"D:\inZOI_ModKit\Projects";
    public string UnrealProjectsDir { get; set; } = @"D:\UE5_Projects\Imported";
    public string UnityProjectsDir { get; set; } = @"D:\Unity_Projects\MyProject\Assets\Imported";

    // Эталонные FBX-меши и скелет inZOI для автоподгонки одежды и переноса весов (Этап 3)
    public string ZoiFemaleBodyFbxPath { get; set; } = @"D:\inZOI_ModKit\Reference\Zoi_Female_Body.fbx";
    public string ZoiMaleBodyFbxPath { get; set; } = @"D:\inZOI_ModKit\Reference\Zoi_Male_Body.fbx";
    public string ZoiBaseSkeletonFbxPath { get; set; } = @"D:\inZOI_ModKit\Reference\Zoi_Base_Skeleton.fbx";

    // Настройки скелета и скиннинга
    public bool ForceMergeTwistToParent { get; set; } = false;
    public bool PreservePectoralBones { get; set; } = false;
    public bool ExportAnatomicalMeshes { get; set; } = false;
    public bool ExportMorphs { get; set; } = false;
    public bool PreserveCustomProportions { get; set; } = false;
    public int MaxBoneInfluencesPerVertex { get; set; } = 4;
    public int TargetAnimationFps { get; set; } = 30;
    public bool AutoConvertTexturesToUe5Pbr { get; set; } = true;
    public TargetTextureProfile TextureProfile { get; set; } = TargetTextureProfile.Ue5Inzoi;

    // Локальный ИИ (OpenAI-compatible API: LM Studio / Ollama / AgentOrchestrator) и Live Bridge
    public string LocalAiBaseUrl { get; set; } = "http://localhost:1234/v1";
    public string TextModelName { get; set; } = "qwen2.5-coder-14b-instruct";
    public string VlmModelName { get; set; } = "qwen2.5-vl-7b-instruct";
    public string LocalAiApiKey { get; set; } = "lm-studio";
    public bool UnloadModelBeforeHeavy3DStep { get; set; } = true;
    public string CustomUnloadEndpointUrl { get; set; } = string.Empty;
    public bool UseAgentOrchestratorFastForCopilot { get; set; } = true;
    public bool PreferBlenderHeadless { get; set; } = true;
    public string LocalSdBaseUrl { get; set; } = "http://127.0.0.1:7860";
    public string LocalSdBackend { get; set; } = "auto";
    public int LocalSdDefaultSize { get; set; } = 1024;
    public int LocalSdSteps { get; set; } = 20;
    public bool UnloadAiBeforeSdGeneration { get; set; } = true;

    // Генерация 3D по фото/скриншоту (Фаза 3: локальные бэкенды ComfyUI :8188 / GradioPinokio; облачные выключены по умолчанию)
    public const int DefaultI23dTimeoutSeconds = 1800;
    public const int MinI23dTimeoutSeconds = 60;
    public const int MaxI23dTimeoutSecondsLimit = 1800;
    public const int DefaultI23dSeedCount = 3;
    public const int MinI23dSeedCount = 1;
    public const int MaxI23dSeedCountLimit = 8;

    public string I23dBackend { get; set; } = "auto";
    public string I23dComfyUiBaseUrl { get; set; } = "http://127.0.0.1:8188";
    public string I23dComfyUiWorkflowPath { get; set; } = string.Empty;
    public string I23dGradioPinokioBaseUrl { get; set; } = "http://127.0.0.1:7861";
    public string I23dPythonExePath { get; set; } = "python";
    public string I23dWorkerScriptPath { get; set; } = string.Empty;
    public bool I23dLowVramMode { get; set; } = true;
    public bool I23dCpuOffload { get; set; } = true;
    public bool UnloadAiBeforeI23dGeneration { get; set; } = true;
    public bool EnableCloudI23d { get; set; } = false;
    public string CloudI23dBaseUrl { get; set; } = string.Empty;
    public int I23dTimeoutSeconds { get; set; } = DefaultI23dTimeoutSeconds;
    public int I23dDefaultSeedCount { get; set; } = DefaultI23dSeedCount;
    public I23dQualityLevel I23dDefaultQuality { get; set; } = I23dQualityLevel.Draft;
    public ImageTo3dMode I23dDefaultMode { get; set; } = ImageTo3dMode.FullMeshAndPbr;
    public bool I23dDirectImportTo3dsMax { get; set; } = false;

    public const int DefaultMaxCopilotAgentSteps = 14;
    public const int MinCopilotAgentSteps = 5;
    public const int MaxCopilotAgentStepsLimit = 30;

    public int AiTimeoutSeconds { get; set; } = 120;
    public int MaxAiRetries { get; set; } = 2;
    public int MaxCopilotAgentSteps { get; set; } = DefaultMaxCopilotAgentSteps;
    public int BlenderLivePort { get; set; } = 17346;
    public int MaxLivePort { get; set; } = 17347;
    public int UnrealLivePort { get; set; } = 17348;
    public int UnityLivePort { get; set; } = 17349;

    public string InboxDir => Path.Combine(WorkspaceRoot, "Inbox");
    public string StagingDir => Path.Combine(WorkspaceRoot, "Staging");
    public string OutboxDir => Path.Combine(WorkspaceRoot, "Outbox");
    public string BackupsDir => Path.Combine(WorkspaceRoot, "Backups");

    public void EnsureWorkspaceDirectories()
    {
        Directory.CreateDirectory(WorkspaceRoot);
        Directory.CreateDirectory(InboxDir);
        Directory.CreateDirectory(StagingDir);
        Directory.CreateDirectory(OutboxDir);
        Directory.CreateDirectory(BackupsDir);
        Directory.CreateDirectory(ScriptsDirectory);

        SyncBundledScripts();
        SyncBundledDocsIfMissing();
    }

    private void SyncBundledScripts()
    {
        var bundledScriptsDir = Path.Combine(AppContext.BaseDirectory, "Scripts");
        SyncBundledDirectoryWithBackup(
            bundledScriptsDir,
            ScriptsDirectory,
            Path.Combine(BackupsDir, "Scripts"),
            SearchOption.TopDirectoryOnly);
    }

    public static int SyncBundledDirectoryWithBackup(
        string sourceDir,
        string destDir,
        string backupsDir,
        SearchOption searchOption = SearchOption.TopDirectoryOnly)
    {
        if (string.IsNullOrWhiteSpace(sourceDir) || !Directory.Exists(sourceDir))
        {
            return 0;
        }

        Directory.CreateDirectory(destDir);
        var updatedCount = 0;

        foreach (var srcFile in Directory.GetFiles(sourceDir, "*.*", searchOption))
        {
            var relPath = Path.GetRelativePath(sourceDir, srcFile);
            var destFile = Path.Combine(destDir, relPath);
            var destParent = Path.GetDirectoryName(destFile);
            if (!string.IsNullOrWhiteSpace(destParent))
            {
                Directory.CreateDirectory(destParent);
            }

            if (!File.Exists(destFile))
            {
                File.Copy(srcFile, destFile, overwrite: false);
                updatedCount++;
                continue;
            }

            if (FilesHaveIdenticalContent(srcFile, destFile))
            {
                continue;
            }

            Directory.CreateDirectory(backupsDir);
            var baseName = Path.GetFileNameWithoutExtension(destFile);
            var ext = Path.GetExtension(destFile);
            var stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmssfff");
            var backupPath = Path.Combine(backupsDir, $"{baseName}_{stamp}{ext}.bak");
            var suffix = 1;
            while (File.Exists(backupPath))
            {
                backupPath = Path.Combine(backupsDir, $"{baseName}_{stamp}_{suffix++}{ext}.bak");
            }

            File.Copy(destFile, backupPath, overwrite: false);
            File.Copy(srcFile, destFile, overwrite: true);
            updatedCount++;
        }

        return updatedCount;
    }

    private static bool FilesHaveIdenticalContent(string firstPath, string secondPath)
    {
        var firstInfo = new FileInfo(firstPath);
        var secondInfo = new FileInfo(secondPath);
        if (firstInfo.Length != secondInfo.Length)
        {
            return false;
        }

        using var firstStream = File.OpenRead(firstPath);
        using var secondStream = File.OpenRead(secondPath);
        var firstHash = SHA256.HashData(firstStream);
        var secondHash = SHA256.HashData(secondStream);
        return firstHash.AsSpan().SequenceEqual(secondHash);
    }

    private void SyncBundledDocsIfMissing()
    {
        var bundledDocsDir = Path.Combine(AppContext.BaseDirectory, "Docs");
        if (!Directory.Exists(bundledDocsDir)) return;

        var targetDocsDir = Path.Combine(WorkspaceRoot, "Docs");
        Directory.CreateDirectory(targetDocsDir);
        foreach (var srcFile in Directory.GetFiles(bundledDocsDir, "*.*", SearchOption.AllDirectories))
        {
            var relPath = Path.GetRelativePath(bundledDocsDir, srcFile);
            var destFile = Path.Combine(targetDocsDir, relPath);
            var destParent = Path.GetDirectoryName(destFile);
            if (!string.IsNullOrWhiteSpace(destParent))
            {
                Directory.CreateDirectory(destParent);
            }
            if (!File.Exists(destFile))
            {
                File.Copy(srcFile, destFile, overwrite: false);
            }
        }
    }

    public static int NormalizeCopilotAgentSteps(int value)
    {
        return value <= 0
            ? DefaultMaxCopilotAgentSteps
            : Math.Clamp(value, MinCopilotAgentSteps, MaxCopilotAgentStepsLimit);
    }

    public static int NormalizeSdResolution(int size)
    {
        if (size <= 0)
        {
            return 1024;
        }

        var clamped = Math.Clamp(size, 256, 2048);
        return Math.Clamp((int)Math.Round(clamped / 64.0) * 64, 256, 2048);
    }

    public static int NormalizeSdSteps(int steps)
    {
        return steps <= 0
            ? 20
            : Math.Clamp(steps, 1, 80);
    }

    public static int NormalizeI23dTimeoutSeconds(int seconds)
    {
        return seconds <= 0
            ? DefaultI23dTimeoutSeconds
            : Math.Clamp(seconds, MinI23dTimeoutSeconds, MaxI23dTimeoutSecondsLimit);
    }

    public static int NormalizeI23dSeedCount(int count)
    {
        return count <= 0
            ? DefaultI23dSeedCount
            : Math.Clamp(count, MinI23dSeedCount, MaxI23dSeedCountLimit);
    }

    public void NormalizeCopilotSettings()
    {
        MaxCopilotAgentSteps = NormalizeCopilotAgentSteps(MaxCopilotAgentSteps);
        LocalSdDefaultSize = NormalizeSdResolution(LocalSdDefaultSize);
        LocalSdSteps = NormalizeSdSteps(LocalSdSteps);
        I23dTimeoutSeconds = NormalizeI23dTimeoutSeconds(I23dTimeoutSeconds);
        I23dDefaultSeedCount = NormalizeI23dSeedCount(I23dDefaultSeedCount);
    }

    public AppSettings Clone()
    {
        var json = JsonSerializer.Serialize(this, JsonOptions);
        return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
    }

    public static string GetDefaultSettingsFilePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "Universal3DHub", "settings.json");
    }

    public static AppSettings Load(string? filePath = null)
    {
        var target = filePath ?? GetDefaultSettingsFilePath();
        if (!File.Exists(target))
        {
            var defaults = new AppSettings();
            defaults.ResolveBoneMappingDefault();
            defaults.NormalizeCopilotSettings();
            return defaults;
        }

        try
        {
            var json = File.ReadAllText(target);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            loaded.ResolveBoneMappingDefault();
            loaded.NormalizeCopilotSettings();
            return loaded;
        }
        catch
        {
            var fallback = new AppSettings();
            fallback.ResolveBoneMappingDefault();
            fallback.NormalizeCopilotSettings();
            return fallback;
        }
    }

    public void Save(string? filePath = null)
    {
        NormalizeCopilotSettings();

        var target = filePath ?? GetDefaultSettingsFilePath();
        var dir = Path.GetDirectoryName(target);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(this, JsonOptions);
        File.WriteAllText(target, json);
    }

    private void ResolveBoneMappingDefault()
    {
        if (!string.IsNullOrWhiteSpace(BoneMappingFilePath) && File.Exists(BoneMappingFilePath))
        {
            return;
        }

        var localCandidate = Path.Combine(AppContext.BaseDirectory, "bone_mapping.json");
        if (File.Exists(localCandidate))
        {
            BoneMappingFilePath = localCandidate;
            return;
        }

        var workspaceCandidate = Path.Combine(WorkspaceRoot, "bone_mapping.json");
        if (File.Exists(workspaceCandidate))
        {
            BoneMappingFilePath = workspaceCandidate;
        }
    }
}
