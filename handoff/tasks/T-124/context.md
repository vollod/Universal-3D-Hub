# Контекст задачи

### `Universal3DHub/Universal3DHub/Models/ImageTo3dModels.cs` (629 строк)

```csharp
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Universal3DHub.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ImageTo3dMode
{
    FullMeshAndPbr,
    MeshWithVertexColor,
    MeshOnlyGray,
    TextureOnlyFromImage
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ImageTo3dAssetKind
{
    StaticProp,
    HumanoidCharacter,
    QuadrupedAnimal,
    Clothing,
    ClothSimMesh
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum I23dQualityLevel
{
    [JsonStringEnumMemberName("draft")]
    Draft,
    [JsonStringEnumMemberName("final")]
    Final,
    [JsonStringEnumMemberName("best")]
    Best
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum I23dComponentPart
{
    [JsonStringEnumMemberName("mesh")]
    Mesh,
    [JsonStringEnumMemberName("rig")]
    Rig,
    [JsonStringEnumMemberName("uv")]
    Uv,
    [JsonStringEnumMemberName("texture")]
    Texture,
    [JsonStringEnumMemberName("colors")]
    Colors
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum I23dSpecStatus
{
    [JsonStringEnumMemberName("awaiting_confirmation")]
    AwaitingConfirmation,
    [JsonStringEnumMemberName("approved")]
    Approved,
    [JsonStringEnumMemberName("running")]
    Running,
    [JsonStringEnumMemberName("completed")]
    Completed,
    [JsonStringEnumMemberName("failed")]
    Failed,
    [JsonStringEnumMemberName("cancelled")]
    Cancelled
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum I23dBackendKind
{
    [JsonStringEnumMemberName("auto")]
    Auto,
    [JsonStringEnumMemberName("comfyui")]
    ComfyUi,
    [JsonStringEnumMemberName("gradio_pinokio")]
    GradioPinokio,
    [JsonStringEnumMemberName("cloud_api")]
    CloudApi
}

public sealed class I23dReferenceInfo
{
    [JsonPropertyName("imagePath")]
    public string ImagePath { get; set; } = string.Empty;

    [JsonPropertyName("sourceKind")]
    public string SourceKind { get; set; } = "file";

    [JsonPropertyName("width")]
    public int Width { get; set; }

    [JsonPropertyName("height")]
    public int Height { get; set; }

    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = string.Empty;

    [JsonPropertyName("capturedAtUtc")]
    public string CapturedAtUtc { get; set; } = string.Empty;

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;
}

public sealed class I23dAnalysisInfo
{
    [JsonPropertyName("summary")]
    public string Summary { get; set; } = string.Empty;

    [JsonPropertyName("detectedAssetKind")]
    public ImageTo3dAssetKind DetectedAssetKind { get; set; } = ImageTo3dAssetKind.StaticProp;

    [JsonPropertyName("hasMultipleViews")]
    public bool HasMultipleViews { get; set; }

    [JsonPropertyName("hasCleanBackground")]
    public bool HasCleanBackground { get; set; }

    [JsonPropertyName("estimatedPolyBudget")]
    public int EstimatedPolyBudget { get; set; } = 15000;

    [JsonPropertyName("recommendedMode")]
    public ImageTo3dMode RecommendedMode { get; set; } = ImageTo3dMode.FullMeshAndPbr;

    [JsonPropertyName("warnings")]
    public List<string> Warnings { get; set; } = [];
}

public sealed class I23dComponentSpec
{
    [JsonPropertyName("part")]
    public I23dComponentPart Part { get; set; }

    [JsonPropertyName("source")]
    public string Source { get; set; } = "i23d_worker";

    [JsonPropertyName("seeds")]
    public List<long> Seeds { get; set; } = [];

    [JsonPropertyName("quality")]
    public I23dQualityLevel Quality { get; set; } = I23dQualityLevel.Draft;

    [JsonPropertyName("maps")]
    public List<string> Maps { get; set; } = [];

    [JsonPropertyName("check")]
    public string Check { get; set; } = string.Empty;

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("parameters")]
    public Dictionary<string, string> Parameters { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class I23dQaSettings
{
    [JsonPropertyName("captureViews")]
    public bool CaptureViews { get; set; } = true;

    [JsonPropertyName("viewCount")]
    public int ViewCount { get; set; } = 4;

    [JsonPropertyName("minUvNonOverlapPercent")]
    public double MinUvNonOverlapPercent { get; set; } = 95.0;

    [JsonPropertyName("maxRefinementIterations")]
    public int MaxRefinementIterations { get; set; } = 3;

    [JsonPropertyName("requireWatertightCheck")]
    public bool RequireWatertightCheck { get; set; } = true;

    [JsonPropertyName("compareSeedPreviews")]
    public bool CompareSeedPreviews { get; set; } = true;
}

public sealed class ImageTo3dProvenance
{
    [JsonPropertyName("backendModel")]
    public string BackendModel { get; set; } = string.Empty;

    [JsonPropertyName("backendKind")]
    public string BackendKind { get; set; } = string.Empty;

    [JsonPropertyName("license")]
    public string License { get; set; } = string.Empty;

    [JsonPropertyName("seed")]
    public long Seed { get; set; }

    [JsonPropertyName("referenceImagePath")]
    public string ReferenceImagePath { get; set; } = string.Empty;

    [JsonPropertyName("referenceSha256")]
    public string ReferenceSha256 { get; set; } = string.Empty;

    [JsonPropertyName("generatedAtUtc")]
    public string GeneratedAtUtc { get; set; } = string.Empty;

    [JsonPropertyName("quality")]
    public I23dQualityLevel Quality { get; set; } = I23dQualityLevel.Draft;

    [JsonPropertyName("mode")]
    public ImageTo3dMode Mode { get; set; } = ImageTo3dMode.FullMeshAndPbr;

    [JsonPropertyName("assetKind")]
    public ImageTo3dAssetKind AssetKind { get; set; } = ImageTo3dAssetKind.StaticProp;

    [JsonPropertyName("exportTarget")]
    public NodeType ExportTarget { get; set; } = NodeType.Blender;

    [JsonPropertyName("isStaticPropOutput")]
    public bool IsStaticPropOutput { get; set; } = true;

    [JsonPropertyName("rigSource")]
    public string RigSource { get; set; } = "not_required";

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;
}

public sealed class I23dSpec
{
    public const string DefaultFileName = "i23d_spec.json";
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    [JsonPropertyName("specId")]
    public string SpecId { get; set; } = string.Empty;

    [JsonPropertyName("jobId")]
    public string JobId { get; set; } = string.Empty;

    [JsonPropertyName("assetName")]
    public string AssetName { get; set; } = "Generated_Object";

    [JsonPropertyName("task")]
    public string Task { get; set; } = string.Empty;

    [JsonPropertyName("mode")]
    public ImageTo3dMode Mode { get; set; } = ImageTo3dMode.FullMeshAndPbr;

    [JsonPropertyName("assetKind")]
    public ImageTo3dAssetKind AssetKind { get; set; } = ImageTo3dAssetKind.StaticProp;

    [JsonPropertyName("reference")]
    public I23dReferenceInfo Reference { get; set; } = new();

    [JsonPropertyName("analysis")]
    public I23dAnalysisInfo Analysis { get; set; } = new();

    [JsonPropertyName("components")]
    public List<I23dComponentSpec> Components { get; set; } = [];

    [JsonPropertyName("seeds")]
    public List<long> Seeds { get; set; } = [];

    [JsonPropertyName("quality")]
    public I23dQualityLevel Quality { get; set; } = I23dQualityLevel.Draft;

    [JsonPropertyName("qa")]
    public I23dQaSettings Qa { get; set; } = new();

    [JsonPropertyName("exportTarget")]
    public NodeType ExportTarget { get; set; } = NodeType.Blender;

    [JsonPropertyName("directImportTo3dsMax")]
    public bool DirectImportTo3dsMax { get; set; }

    [JsonPropertyName("backend")]
    public I23dBackendKind Backend { get; set; } = I23dBackendKind.Auto;

    [JsonPropertyName("lowVramMode")]
    public bool LowVramMode { get; set; } = true;

    [JsonPropertyName("cpuOffload")]
    public bool CpuOffload { get; set; } = true;

    [JsonPropertyName("allowCloudBackend")]
    public bool AllowCloudBackend { get; set; }

    [JsonPropertyName("timeoutSeconds")]
    public int TimeoutSeconds { get; set; } = AppSettings.DefaultI23dTimeoutSeconds;

    [JsonPropertyName("status")]
    public I23dSpecStatus Status { get; set; } = I23dSpecStatus.AwaitingConfirmation;

    [JsonPropertyName("createdAtUtc")]
    public string CreatedAtUtc { get; set; } = string.Empty;

    [JsonPropertyName("updatedAtUtc")]
    public string UpdatedAtUtc { get; set; } = string.Empty;

    [JsonPropertyName("userNotes")]
    public string UserNotes { get; set; } = string.Empty;

    public I23dComponentSpec? GetComponent(I23dComponentPart part)
    {
        return Components.FirstOrDefault(c => c.Part == part);
    }

    public bool SetComponentEnabled(I23dComponentPart part, bool enabled)
    {
        var comp = GetComponent(part);
        if (comp is null)
        {
            return false;
        }

        comp.Enabled = enabled;
        UpdatedAtUtc = DateTime.UtcNow.ToString("O");
        return true;
    }

    public void MarkApproved(string? userNotes = null)
    {
        Status = I23dSpecStatus.Approved;
        if (!string.IsNullOrWhiteSpace(userNotes))
        {
            UserNotes = userNotes.Trim();
        }
        UpdatedAtUtc = DateTime.UtcNow.ToString("O");
    }

    public bool Validate(out List<string> errors)
    {
        errors = [];

        if (string.IsNullOrWhiteSpace(Task))
        {
            errors.Add("Поле 'task' не должно быть пустым.");
        }

        if (string.IsNullOrWhiteSpace(AssetName))
        {
            errors.Add("Поле 'assetName' не должно быть пустым.");
        }

        if (string.IsNullOrWhiteSpace(Reference.ImagePath))
        {
            errors.Add("Не указан путь к референсному изображению (reference.imagePath).");
        }

        if (Components.Count == 0)
        {
            errors.Add("Список компонентов 'components' пуст.");
        }

        if (TimeoutSeconds < AppSettings.MinI23dTimeoutSeconds || TimeoutSeconds > AppSettings.MaxI23dTimeoutSecondsLimit)
        {
            errors.Add($"timeoutSeconds должен быть в диапазоне {AppSettings.MinI23dTimeoutSeconds}–{AppSettings.MaxI23dTimeoutSecondsLimit} сек.");
        }

        if (Backend == I23dBackendKind.CloudApi && !AllowCloudBackend)
        {
            errors.Add("Облачный бэкенд запрещён без явного разрешения пользователя (allowCloudBackend = true).");
        }

        var meshComp = GetComponent(I23dComponentPart.Mesh);
        if (meshComp is { Enabled: true })
        {
            var effectiveSeeds = meshComp.Seeds.Count > 0 ? meshComp.Seeds : Seeds;
            if (effectiveSeeds.Count == 0)
            {
                errors.Add("Для генерации меша необходимо указать хотя бы один seed.");
            }
        }

        var rigComp = GetComponent(I23dComponentPart.Rig);
        if (rigComp is { Enabled: true }
            && string.Equals(rigComp.Source?.Trim(), "i23d_worker", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add("Воркер image-to-3D не генерирует риг напрямую: для 'rig' укажите честный источник (blender_rigging, fit_clothing_layers или not_required).");
        }

        if (ExportTarget == NodeType.ModKit || ExportTarget == NodeType.Unreal || ExportTarget == NodeType.Unity)
        {
            var hasEnabledMesh = meshComp is { Enabled: true };
            var hasEnabledTex = GetComponent(I23dComponentPart.Texture) is { Enabled: true };
            if (!hasEnabledMesh && !hasEnabledTex)
            {
                errors.Add("В спеке должен быть включён хотя бы один компонент (mesh или texture).");
            }
        }

        return errors.Count == 0;
    }

    public string BuildHumanReadableSummary()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"План генерации по фото: {AssetName} ({SpecId})");
        sb.AppendLine($"Статус: {FormatStatusRu(Status)} | Режим: {Mode} | Тип: {AssetKind}");
        sb.AppendLine($"Качество: {Quality} | Целевая станция: {ExportTarget}{(DirectImportTo3dsMax ? " (прямой импорт в 3ds Max)" : string.Empty)}");
        sb.AppendLine($"Референс: {Reference.ImagePath}");
        sb.AppendLine($"Seeds ({Seeds.Count}): {(Seeds.Count > 0 ? string.Join(", ", Seeds) : "не заданы")}");
        sb.AppendLine($"Бэкенд: {Backend} | low_vram={LowVramMode} | cpu_offload={CpuOffload} | таймаут={TimeoutSeconds} с");
        sb.AppendLine("Компоненты:");
        foreach (var comp in Components)
        {
            var state = comp.Enabled ? "[ВКЛ]" : "[ВЫКЛ]";
            var mapsText = comp.Maps.Count > 0 ? $", карты: {string.Join("/", comp.Maps)}" : string.Empty;
            var checkText = !string.IsNullOrWhiteSpace(comp.Check) ? $", проверка: {comp.Check}" : string.Empty;
            sb.AppendLine($"  - {state} {comp.Part}: источник={comp.Source}, качество={comp.Quality}{mapsText}{checkText}");
        }

        if (Analysis.Warnings.Count > 0)
        {
            sb.AppendLine("Предупреждения:");
            foreach (var warning in Analysis.Warnings)
            {
                sb.AppendLine($"  - {warning}");
            }
        }

        return sb.ToString().TrimEnd();
    }

    private static string FormatStatusRu(I23dSpecStatus status) => status switch
    {
        I23dSpecStatus.AwaitingConfirmation => "ожидает подтверждения",
        I23dSpecStatus.Approved => "подтверждён",
        I23dSpecStatus.Running => "выполняется",
        I23dSpecStatus.Completed => "завершён",
        I23dSpecStatus.Failed => "ошибка",
        I23dSpecStatus.Cancelled => "отменён",
        _ => status.ToString()
    };

    public void SaveToFile(string specPath)
    {
        var dir = Path.GetDirectoryName(specPath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        UpdatedAtUtc = DateTime.UtcNow.ToString("O");
        if (string.IsNullOrWhiteSpace(CreatedAtUtc))
        {
            CreatedAtUtc = UpdatedAtUtc;
        }

        var json = JsonSerializer.Serialize(this, JsonOptions);
        File.WriteAllText(specPath, json, Encoding.UTF8);
    }

    public static I23dSpec LoadFromFile(string specPath)
    {
        var json = File.ReadAllText(specPath, Encoding.UTF8);
        return JsonSerializer.Deserialize<I23dSpec>(json, JsonOptions)
            ?? throw new InvalidDataException($"Не удалось десериализовать i23d_spec.json: {specPath}");
    }
}

public sealed class I23dCandidateResult
{
    [JsonPropertyName("seed")]
    public long Seed { get; set; }

    [JsonPropertyName("meshPath")]
    public string MeshPath { get; set; } = string.Empty;

    [JsonPropertyName("previewImages")]
    public List<string> PreviewImages { get; set; } = [];

    [JsonPropertyName("triangleCount")]
    public int TriangleCount { get; set; }

    [JsonPropertyName("vertexCount")]
    public int VertexCount { get; set; }

    [JsonPropertyName("hasVertexColors")]
    public bool HasVertexColors { get; set; }

    [JsonPropertyName("hasUv")]
    public bool HasUv { get; set; }

    [JsonPropertyName("qaScore")]
    public double QaScore { get; set; }

    [JsonPropertyName("elapsedSeconds")]
    public double ElapsedSeconds { get; set; }

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;
}

public sealed class I23dReport
{
    public const string DefaultFileName = "i23d_report.json";
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    [JsonPropertyName("specId")]
    public string SpecId { get; set; } = string.Empty;

    [JsonPropertyName("jobId")]
    public string JobId { get; set; } = string.Empty;

    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("error")]
    public string Error { get; set; } = string.Empty;

    [JsonPropertyName("backendUsed")]
    public string BackendUsed { get; set; } = string.Empty;

    [JsonPropertyName("modelName")]
    public string ModelName { get; set; } = string.Empty;

    [JsonPropertyName("modelLicense")]
    public string ModelLicense { get; set; } = string.Empty;

    [JsonPropertyName("quality")]
    public I23dQualityLevel Quality { get; set; } = I23dQualityLevel.Draft;

    [JsonPropertyName("selectedSeed")]
    public long? SelectedSeed { get; set; }

    [JsonPropertyName("selectedMeshPath")]
    public string SelectedMeshPath { get; set; } = string.Empty;

    [JsonPropertyName("candidates")]
    public List<I23dCandidateResult> Candidates { get; set; } = [];

    [JsonPropertyName("generatedTextures")]
    public Dictionary<string, string> GeneratedTextures { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("warnings")]
    public List<string> Warnings { get; set; } = [];

    [JsonPropertyName("totalElapsedSeconds")]
    public double TotalElapsedSeconds { get; set; }

    [JsonPropertyName("completedAtUtc")]
    public string CompletedAtUtc { get; set; } = string.Empty;

    [JsonPropertyName("provenance")]
    public ImageTo3dProvenance? Provenance { get; set; }

    public void SaveToFile(string reportPath)
    {
        var dir = Path.GetDirectoryName(reportPath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        if (string.IsNullOrWhiteSpace(CompletedAtUtc))
        {
            CompletedAtUtc = DateTime.UtcNow.ToString("O");
        }

        var json = JsonSerializer.Serialize(this, JsonOptions);
        File.WriteAllText(reportPath, json, Encoding.UTF8);
    }

    public static I23dReport LoadFromFile(string reportPath)
    {
        var json = File.ReadAllText(reportPath, Encoding.UTF8);
        return JsonSerializer.Deserialize<I23dReport>(json, JsonOptions)
            ?? throw new InvalidDataException($"Не удалось десериализовать i23d_report.json: {reportPath}");
    }
}

public sealed class ImageTo3dRequest
{
    public string Task { get; set; } = string.Empty;
    public string AssetName { get; set; } = "Generated_Object";
    public string ReferenceImagePath { get; set; } = string.Empty;
    public string ReferenceSourceKind { get; set; } = "file";
    public string OutputDir { get; set; } = string.Empty;
    public ImageTo3dMode Mode { get; set; } = ImageTo3dMode.FullMeshAndPbr;
    public ImageTo3dAssetKind AssetKind { get; set; } = ImageTo3dAssetKind.StaticProp;
    public I23dQualityLevel Quality { get; set; } = I23dQualityLevel.Draft;
    public List<long> Seeds { get; set; } = [];
    public NodeType ExportTarget { get; set; } = NodeType.Blender;
    public bool DirectImportTo3dsMax { get; set; }
    public bool IncludeRig { get; set; }
    public bool IncludeUv { get; set; } = true;
    public bool IncludeTexture { get; set; } = true;
    public bool IncludeVertexColor { get; set; }
    public I23dBackendKind? BackendOverride { get; set; }
    public bool LowVramMode { get; set; } = true;
    public bool CpuOffload { get; set; } = true;
    public int TimeoutSeconds { get; set; } = AppSettings.DefaultI23dTimeoutSeconds;
    public string UserNotes { get; set; } = string.Empty;
}

public sealed class ImageTo3dResult
{
    public bool Ok { get; init; }
    public string Error { get; init; } = string.Empty;
    public string SpecPath { get; init; } = string.Empty;
    public string ReportPath { get; init; } = string.Empty;
    public I23dSpecStatus Status { get; init; } = I23dSpecStatus.AwaitingConfirmation;
    public I23dSpec? Spec { get; init; }
    public I23dReport? Report { get; init; }
    public string SelectedMeshPath { get; init; } = string.Empty;
    public long? SelectedSeed { get; init; }
    public string BackendUsed { get; init; } = string.Empty;
    public IReadOnlyList<string> OutputFiles { get; init; } = [];
    public ImageTo3dProvenance? Provenance { get; init; }
    public string Summary { get; init; } = string.Empty;
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
```

### `Universal3DHub/Universal3DHub/Models/AppSettings.cs` (351 строк)

```csharp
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
```
