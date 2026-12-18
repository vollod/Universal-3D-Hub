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

public sealed class AssetProvenance
{
    [JsonPropertyName("sourceStation")]
    public NodeType SourceStation { get; set; } = NodeType.DAZ;

    [JsonPropertyName("targetStation")]
    public NodeType TargetStation { get; set; } = NodeType.ModKit;

    [JsonPropertyName("sourceAssetPath")]
    public string SourceAssetPath { get; set; } = string.Empty;

    [JsonPropertyName("sourceUpAxis")]
    public string SourceUpAxis { get; set; } = "+Y";

    [JsonPropertyName("sourceForwardAxis")]
    public string SourceForwardAxis { get; set; } = "+Z";

    [JsonPropertyName("targetUpAxis")]
    public string TargetUpAxis { get; set; } = "+Z";

    [JsonPropertyName("targetForwardAxis")]
    public string TargetForwardAxis { get; set; } = "+X";

    [JsonPropertyName("unitScaleCm")]
    public double UnitScaleCm { get; set; } = 1.0;

    [JsonPropertyName("conversionScaleFactor")]
    public double ConversionScaleFactor { get; set; } = 1.0;

    [JsonPropertyName("sourceNormalConvention")]
    public string SourceNormalConvention { get; set; } = "OpenGL";

    [JsonPropertyName("normalFormat")]
    public string NormalFormat { get; set; } = "DirectX";

    [JsonPropertyName("bakedMorphs")]
    public List<string> BakedMorphs { get; set; } = [];

    [JsonPropertyName("activeMorphValues")]
    public Dictionary<string, double> ActiveMorphValues { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("skeletonGeneration")]
    public string SkeletonGeneration { get; set; } = string.Empty;

    [JsonPropertyName("appliedConversions")]
    public List<string> AppliedConversions { get; set; } = [];

    [JsonPropertyName("capturedAtUtc")]
    public string CapturedAtUtc { get; set; } = string.Empty;

    public static AssetProvenance CreateForTransfer(
        NodeType sourceStation,
        NodeType targetStation,
        string? sourceAssetPath = null,
        IEnumerable<string>? bakedMorphs = null,
        IDictionary<string, double>? activeMorphValues = null,
        string? skeletonGeneration = null)
    {
        var srcCaps = StationCapabilities.ForStation(sourceStation);
        var dstCaps = StationCapabilities.ForStation(targetStation);
        var scaleFactor = dstCaps.UnitScaleCm > 0.0
            ? Math.Round(srcCaps.UnitScaleCm / dstCaps.UnitScaleCm, 6)
            : 1.0;

        var conversions = new List<string>();
        if (!string.Equals(srcCaps.UpAxis, dstCaps.UpAxis, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(srcCaps.ForwardAxis, dstCaps.ForwardAxis, StringComparison.OrdinalIgnoreCase))
        {
            conversions.Add($"Axis:{srcCaps.UpAxis}/{srcCaps.ForwardAxis}->{dstCaps.UpAxis}/{dstCaps.ForwardAxis}");
        }
        if (Math.Abs(srcCaps.UnitScaleCm - dstCaps.UnitScaleCm) > 0.0001)
        {
            conversions.Add($"Scale:x{scaleFactor}");
        }
        if (!string.Equals(srcCaps.NormalConvention, dstCaps.NormalConvention, StringComparison.OrdinalIgnoreCase))
        {
            conversions.Add($"NormalYFlip:{srcCaps.NormalConvention}->{dstCaps.NormalConvention}");
        }

        var provenance = new AssetProvenance
        {
            SourceStation = sourceStation,
            TargetStation = targetStation,
            SourceAssetPath = sourceAssetPath ?? string.Empty,
            SourceUpAxis = srcCaps.UpAxis,
            SourceForwardAxis = srcCaps.ForwardAxis,
            TargetUpAxis = dstCaps.UpAxis,
            TargetForwardAxis = dstCaps.ForwardAxis,
            UnitScaleCm = dstCaps.UnitScaleCm,
            ConversionScaleFactor = scaleFactor,
            SourceNormalConvention = srcCaps.NormalConvention,
            NormalFormat = dstCaps.NormalConvention,
            SkeletonGeneration = skeletonGeneration ?? string.Empty,
            AppliedConversions = conversions,
            CapturedAtUtc = DateTime.UtcNow.ToString("O")
        };

        if (bakedMorphs is not null)
        {
            foreach (var morph in bakedMorphs.Where(m => !string.IsNullOrWhiteSpace(m)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                provenance.BakedMorphs.Add(morph.Trim());
            }
        }

        if (activeMorphValues is not null)
        {
            foreach (var kv in activeMorphValues)
            {
                if (!string.IsNullOrWhiteSpace(kv.Key))
                {
                    provenance.ActiveMorphValues[kv.Key] = kv.Value;
                    if (!provenance.BakedMorphs.Contains(kv.Key, StringComparer.OrdinalIgnoreCase)
                        && Math.Abs(kv.Value) > 0.0001)
                    {
                        provenance.BakedMorphs.Add(kv.Key);
                    }
                }
            }
        }

        return provenance;
    }
}

public sealed class SceneCheckpointRecord
{
    [JsonPropertyName("checkpointId")]
    public string CheckpointId { get; set; } = string.Empty;

    [JsonPropertyName("label")]
    public string Label { get; set; } = string.Empty;

    [JsonPropertyName("station")]
    public NodeType Station { get; set; }

    [JsonPropertyName("strategy")]
    public string Strategy { get; set; } = string.Empty;

    [JsonPropertyName("snapshotPath")]
    public string SnapshotPath { get; set; } = string.Empty;

    [JsonPropertyName("sceneBackupPath")]
    public string SceneBackupPath { get; set; } = string.Empty;

    [JsonPropertyName("poseHierarchyJsonPath")]
    public string PoseHierarchyJsonPath { get; set; } = string.Empty;

    [JsonPropertyName("materialsSpecPath")]
    public string MaterialsSpecPath { get; set; } = string.Empty;

    [JsonPropertyName("manifestSnapshotPath")]
    public string ManifestSnapshotPath { get; set; } = string.Empty;

    [JsonPropertyName("createdAtUtc")]
    public string CreatedAtUtc { get; set; } = string.Empty;

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;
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

    [JsonPropertyName("provenance")]
    public AssetProvenance Provenance { get; set; } = new();

    [JsonPropertyName("sceneCheckpoints")]
    public List<SceneCheckpointRecord> SceneCheckpoints { get; set; } = [];

    public AssetProvenance RecordProvenance(
        NodeType sourceStation,
        NodeType targetStation,
        string? sourceAssetPath = null,
        IEnumerable<string>? bakedMorphs = null,
        IDictionary<string, double>? activeMorphValues = null,
        string? skeletonGeneration = null)
    {
        var mergedMorphs = new HashSet<string>(Provenance.BakedMorphs, StringComparer.OrdinalIgnoreCase);
        if (bakedMorphs is not null)
        {
            foreach (var m in bakedMorphs)
            {
                if (!string.IsNullOrWhiteSpace(m))
                {
                    mergedMorphs.Add(m.Trim());
                }
            }
        }
        foreach (var m in CreativeContext.AppliedMorphsAndShapeKeys)
        {
            if (!string.IsNullOrWhiteSpace(m))
            {
                mergedMorphs.Add(m.Trim());
            }
        }

        var mergedValues = new Dictionary<string, double>(Provenance.ActiveMorphValues, StringComparer.OrdinalIgnoreCase);
        if (activeMorphValues is not null)
        {
            foreach (var kv in activeMorphValues)
            {
                if (!string.IsNullOrWhiteSpace(kv.Key))
                {
                    mergedValues[kv.Key] = kv.Value;
                }
            }
        }

        var effectiveGen = string.IsNullOrWhiteSpace(skeletonGeneration)
            ? (string.IsNullOrWhiteSpace(Provenance.SkeletonGeneration) ? CurrentSkeleton.ToString() : Provenance.SkeletonGeneration)
            : skeletonGeneration.Trim();

        Provenance = AssetProvenance.CreateForTransfer(
            sourceStation,
            targetStation,
            string.IsNullOrWhiteSpace(sourceAssetPath) ? FbxFilePath : sourceAssetPath,
            mergedMorphs,
            mergedValues,
            effectiveGen);
        return Provenance;
    }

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
