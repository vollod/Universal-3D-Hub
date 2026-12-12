using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Universal3DHub.Models;

public sealed class PipelineStep : INotifyPropertyChanged
{
    private int _stepIndex;
    private NodeType _node;
    private StepExecutionMode _mode = StepExecutionMode.Auto;
    private StepStatus _status = StepStatus.Pending;
    private string _note = string.Empty;

    [JsonPropertyName("stepIndex")]
    public int StepIndex
    {
        get => _stepIndex;
        set => SetField(ref _stepIndex, value);
    }

    [JsonPropertyName("node")]
    public NodeType Node
    {
        get => _node;
        set => SetField(ref _node, value);
    }

    [JsonPropertyName("mode")]
    public StepExecutionMode Mode
    {
        get => _mode;
        set => SetField(ref _mode, value);
    }

    [JsonPropertyName("status")]
    public StepStatus Status
    {
        get => _status;
        set => SetField(ref _status, value);
    }

    [JsonIgnore]
    public string Note
    {
        get => _note;
        set => SetField(ref _note, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public sealed class AiDirectives
{
    [JsonPropertyName("userPrompt")]
    public string UserPrompt { get; set; } = string.Empty;

    [JsonPropertyName("lastAiAction")]
    public string LastAiAction { get; set; } = string.Empty;

    [JsonPropertyName("lastAiComment")]
    public string LastAiComment { get; set; } = string.Empty;
}

public sealed class ReferenceMeshPaths
{
    [JsonPropertyName("zoiFemaleBodyFbxPath")]
    public string ZoiFemaleBodyFbxPath { get; set; } = string.Empty;

    [JsonPropertyName("zoiMaleBodyFbxPath")]
    public string ZoiMaleBodyFbxPath { get; set; } = string.Empty;

    [JsonPropertyName("zoiBaseSkeletonFbxPath")]
    public string ZoiBaseSkeletonFbxPath { get; set; } = string.Empty;
}

public sealed class RiggingOptionsContract
{
    [JsonPropertyName("forceMergeTwistToParent")]
    public bool ForceMergeTwistToParent { get; set; }

    [JsonPropertyName("preservePectoralBones")]
    public bool PreservePectoralBones { get; set; }

    [JsonPropertyName("exportAnatomicalMeshes")]
    public bool ExportAnatomicalMeshes { get; set; }

    [JsonPropertyName("exportMorphs")]
    public bool ExportMorphs { get; set; }

    [JsonPropertyName("preserveCustomProportions")]
    public bool PreserveCustomProportions { get; set; }

    [JsonPropertyName("maxBoneInfluencesPerVertex")]
    public int MaxBoneInfluencesPerVertex { get; set; } = 4;

    [JsonPropertyName("targetAnimationFps")]
    public int TargetAnimationFps { get; set; } = 30;

    [JsonPropertyName("textureProfile")]
    public TargetTextureProfile TextureProfile { get; set; } = TargetTextureProfile.Ue5Inzoi;
}

public sealed class AgentHandoffNote
{
    [JsonPropertyName("fromAgent")]
    public string FromAgent { get; set; } = string.Empty;

    [JsonPropertyName("toAgent")]
    public string ToAgent { get; set; } = string.Empty;

    [JsonPropertyName("summary")]
    public string Summary { get; set; } = string.Empty;

    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; } = string.Empty;
}

public sealed class CreativeContextState
{
    [JsonPropertyName("currentGoal")]
    public string CurrentGoal { get; set; } = string.Empty;

    [JsonPropertyName("targetEngineProfile")]
    public string TargetEngineProfile { get; set; } = "InzoiBase";

    [JsonPropertyName("appliedMorphsAndShapeKeys")]
    public List<string> AppliedMorphsAndShapeKeys { get; set; } = [];

    [JsonPropertyName("animationAndPoseNotes")]
    public List<string> AnimationAndPoseNotes { get; set; } = [];

    [JsonPropertyName("materialAndLightingEdits")]
    public List<string> MaterialAndLightingEdits { get; set; } = [];

    [JsonPropertyName("discoveredPluginsByStation")]
    public Dictionary<string, List<string>> DiscoveredPluginsByStation { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("stationWorkLog")]
    public List<string> StationWorkLog { get; set; } = [];

    [JsonPropertyName("remainingTasks")]
    public List<string> RemainingTasks { get; set; } = [];
}

public sealed class PipelineManifest
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    [JsonPropertyName("jobId")]
    public string JobId { get; set; } = string.Empty;

    [JsonPropertyName("assetName")]
    public string AssetName { get; set; } = string.Empty;

    [JsonPropertyName("assetType")]
    public AssetType AssetType { get; set; } = AssetType.Clothing;

    [JsonPropertyName("direction")]
    public TransferDirection Direction { get; set; } = TransferDirection.ToModKit;

    [JsonPropertyName("currentSkeleton")]
    public SkeletonType CurrentSkeleton { get; set; } = SkeletonType.Genesis8Female;

    [JsonPropertyName("targetSkeleton")]
    public SkeletonType TargetSkeleton { get; set; } = SkeletonType.InzoiBase;

    [JsonPropertyName("fbxFilePath")]
    public string FbxFilePath { get; set; } = string.Empty;

    [JsonPropertyName("texturesDir")]
    public string TexturesDir { get; set; } = string.Empty;

    [JsonPropertyName("previewRenders")]
    public List<string> PreviewRenders { get; set; } = [];

    [JsonPropertyName("pipelineSteps")]
    public List<PipelineStep> PipelineSteps { get; set; } = [];

    [JsonPropertyName("aiDirectives")]
    public AiDirectives AiDirectives { get; set; } = new();

    [JsonPropertyName("materialSlots")]
    public List<string> MaterialSlots { get; set; } = [];

    [JsonPropertyName("materialSpecsPath")]
    public string MaterialSpecsPath { get; set; } = string.Empty;

    [JsonPropertyName("unmappedBones")]
    public List<string> UnmappedBones { get; set; } = [];

    [JsonPropertyName("boneMappingPath")]
    public string BoneMappingPath { get; set; } = string.Empty;

    [JsonPropertyName("referenceMeshes")]
    public ReferenceMeshPaths ReferenceMeshes { get; set; } = new();

    [JsonPropertyName("riggingOptions")]
    public RiggingOptionsContract RiggingOptions { get; set; } = new();

    [JsonPropertyName("activeAgent")]
    public string ActiveAgent { get; set; } = "DAZ";

    [JsonPropertyName("handoffHistory")]
    public List<AgentHandoffNote> HandoffHistory { get; set; } = [];

    [JsonPropertyName("creativeContext")]
    public CreativeContextState CreativeContext { get; set; } = new();

    public void SaveToFile(string manifestPath)
    {
        var dir = Path.GetDirectoryName(manifestPath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(this, JsonOptions);
        File.WriteAllText(manifestPath, json);
    }

    public static PipelineManifest LoadFromFile(string manifestPath)
    {
        var json = File.ReadAllText(manifestPath);
        return JsonSerializer.Deserialize<PipelineManifest>(json, JsonOptions)
            ?? throw new InvalidDataException($"Не удалось десериализовать manifest.json: {manifestPath}");
    }
}

public sealed class JobContext
{
    public required string JobDirectory { get; init; }
    public required string ManifestPath { get; init; }
    public required PipelineManifest Manifest { get; init; }
    public required AppSettings Settings { get; init; }
    public required Action<string> Log { get; init; }
    public required Action<string> ReportCliError { get; init; }
}
