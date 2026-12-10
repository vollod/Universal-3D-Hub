using Universal3DHub.Models;

namespace Universal3DHub.Services.Nodes;

public sealed record NodeExecutionResult(
    bool Success,
    bool RequiresManualPause = false,
    string Message = "",
    string? CliErrorLog = null);

public interface IBidirectionalNode
{
    NodeType NodeType { get; }

    Task<NodeExecutionResult> ExportToWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct);

    Task<NodeExecutionResult> ImportFromWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct);
}
