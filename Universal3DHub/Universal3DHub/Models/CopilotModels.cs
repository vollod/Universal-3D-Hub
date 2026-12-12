using System.Text.Json.Serialization;
using System.Windows.Media.Imaging;
using Universal3DHub.ViewModels;

namespace Universal3DHub.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CopilotContext
{
    General,
    DAZ,
    Blender,
    Max3ds,
    ModKit,
    Unreal,
    Unity
}

public sealed class CopilotCodeBlock : ObservableObject
{
    private bool _isExecuting;
    private string _executionOutput = string.Empty;
    private bool _executionSucceeded;

    public required string Language { get; init; }
    public required NodeType TargetTool { get; init; }
    public required string Code { get; init; }

    public string TargetLabel => TargetTool switch
    {
        NodeType.Blender => "Blender 4.x–5.x (bpy + Undo)",
        NodeType.Max3ds => "3ds Max (pymxs + Undo)",
        NodeType.DAZ => "DAZ Studio (.dsa + Undo)",
        NodeType.Unreal => "Unreal Engine 5 (Python + Undo)",
        NodeType.Unity => "Unity Editor (C# / Bridge)",
        _ => TargetTool.ToString()
    };

    public bool IsExecuting
    {
        get => _isExecuting;
        set => SetProperty(ref _isExecuting, value);
    }

    public string ExecutionOutput
    {
        get => _executionOutput;
        set
        {
            if (SetProperty(ref _executionOutput, value))
            {
                OnPropertyChanged(nameof(HasExecutionOutput));
            }
        }
    }

    public bool HasExecutionOutput => !string.IsNullOrWhiteSpace(_executionOutput);

    public bool ExecutionSucceeded
    {
        get => _executionSucceeded;
        set => SetProperty(ref _executionSucceeded, value);
    }
}

public sealed class CopilotSegment
{
    public bool IsCode => CodeBlock is not null;
    public string Text { get; init; } = string.Empty;
    public CopilotCodeBlock? CodeBlock { get; init; }
}

public sealed class CopilotChatMessage : ObservableObject
{
    private string _rawText = string.Empty;
    private List<CopilotSegment> _segments = [];

    public required string Role { get; init; } // "user" | "assistant"

    public required string RawText
    {
        get => _rawText;
        set => SetProperty(ref _rawText, value);
    }

    public required CopilotContext Context { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.Now;
    public string? ScreenshotBase64 { get; init; }
    public BitmapSource? ScreenshotThumbnail { get; init; }
    public string? CapturedWindowTitle { get; init; }

    public List<CopilotSegment> Segments
    {
        get => _segments;
        set => SetProperty(ref _segments, value);
    }

    public bool IsUser => Role.Equals("user", StringComparison.OrdinalIgnoreCase);
    public bool HasScreenshot => !string.IsNullOrWhiteSpace(ScreenshotBase64);
    public string TimeLabel => Timestamp.ToString("HH:mm:ss");
}

public sealed record PersistedCopilotMessage(
    string Role,
    string RawText,
    CopilotContext Context,
    DateTime Timestamp);

public sealed record LiveBridgeStatus(
    bool BlenderOnline,
    string BlenderDetail,
    bool MaxOnline,
    string MaxDetail,
    bool DazWatchOnline,
    string DazDetail,
    bool UnrealOnline = false,
    string UnrealDetail = "Offline (:17348)",
    bool UnityOnline = false,
    string UnityDetail = "Offline (:17349)");

public sealed record DraftAssetSnapshot(
    string AssetName,
    AssetType AssetType,
    TransferDirection Direction,
    SkeletonType CurrentSkeleton,
    SkeletonType TargetSkeleton,
    string SourceFbxPath,
    string TexturesDir);

public sealed class PreviewMediaItem
{
    public required string Title { get; init; }
    public required string Category { get; init; }
    public required string FilePath { get; init; }
    public required string ResolutionLabel { get; init; }
    public BitmapSource? Image { get; init; }
}

public sealed class BatchQueueItem : ObservableObject
{
    private string _status = "В очереди";
    private string _note = string.Empty;

    public required string AssetName { get; init; }
    public required string SourceFbxPath { get; init; }
    public required string TexturesDir { get; init; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string Note
    {
        get => _note;
        set => SetProperty(ref _note, value);
    }
}
