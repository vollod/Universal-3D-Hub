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
