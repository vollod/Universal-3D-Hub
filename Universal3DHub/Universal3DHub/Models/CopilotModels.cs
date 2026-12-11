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
    ModKit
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
        NodeType.Blender => "Blender (bpy + Undo)",
        NodeType.Max3ds => "3ds Max (pymxs + Undo)",
        NodeType.DAZ => "DAZ Studio (.dsa + Undo)",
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

public sealed class CopilotChatMessage
{
    public required string Role { get; init; } // "user" | "assistant"
    public required string RawText { get; init; }
    public required CopilotContext Context { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.Now;
    public string? ScreenshotBase64 { get; init; }
    public BitmapSource? ScreenshotThumbnail { get; init; }
    public string? CapturedWindowTitle { get; init; }
    public List<CopilotSegment> Segments { get; init; } = [];

    public bool IsUser => Role.Equals("user", StringComparison.OrdinalIgnoreCase);
    public bool HasScreenshot => !string.IsNullOrWhiteSpace(ScreenshotBase64);
    public string TimeLabel => Timestamp.ToString("HH:mm:ss");
}

public sealed record LiveBridgeStatus(
    bool BlenderOnline,
    string BlenderDetail,
    bool MaxOnline,
    string MaxDetail,
    bool DazWatchOnline,
    string DazDetail);

public sealed record DraftAssetSnapshot(
    string AssetName,
    AssetType AssetType,
    TransferDirection Direction,
    SkeletonType CurrentSkeleton,
    SkeletonType TargetSkeleton,
    string SourceFbxPath,
    string TexturesDir);
