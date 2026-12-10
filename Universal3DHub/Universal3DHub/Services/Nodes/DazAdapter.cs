using System.IO;
using Universal3DHub.Models;

namespace Universal3DHub.Services.Nodes;

public sealed class DazAdapter(IProcessRunner processRunner) : IBidirectionalNode
{
    public NodeType NodeType => NodeType.DAZ;

    public Task<NodeExecutionResult> ExportToWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        return RunDazWorkerAsync(context, mode, operation: "export", ct);
    }

    public Task<NodeExecutionResult> ImportFromWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        return RunDazWorkerAsync(context, mode, operation: "import", ct);
    }

    private async Task<NodeExecutionResult> RunDazWorkerAsync(
        JobContext context,
        StepExecutionMode mode,
        string operation,
        CancellationToken ct)
    {
        var dazExe = context.Settings.DazExePath;
        var bridgeScript = Path.Combine(context.Settings.ScriptsDirectory, "daz_bridge.dsa");
        var legacyScript = Path.Combine(context.Settings.ScriptsDirectory, "daz_worker.dsa");
        var scriptPath = File.Exists(bridgeScript) || !File.Exists(legacyScript) ? bridgeScript : legacyScript;

        var env = new Dictionary<string, string>
        {
            ["HUB_MANIFEST_PATH"] = context.ManifestPath,
            ["HUB_OPERATION"] = operation,
            ["HUB_MODE"] = mode.ToString(),
            ["HUB_DIRECTION"] = context.Manifest.Direction.ToString(),
            ["HUB_ASSET_TYPE"] = context.Manifest.AssetType.ToString()
        };

        if (mode == StepExecutionMode.Manual)
        {
            if (File.Exists(scriptPath))
            {
                processRunner.LaunchGuiProcess(dazExe, [scriptPath], context.JobDirectory, env, out var cmd);
                context.Log($"[DAZ/Manual] Запущен GUI со скриптом daz_bridge.dsa: {cmd}");
            }
            else
            {
                processRunner.LaunchGuiProcess(dazExe, [], context.JobDirectory, env, out var cmd);
                context.Log($"[DAZ/Manual] Открыт DAZ Studio ({cmd}). Сохраните FBX в {context.Manifest.FbxFilePath} и нажмите «Продолжить».");
            }

            return new NodeExecutionResult(
                Success: true,
                RequiresManualPause: true,
                Message: $"Ожидание ручной работы в DAZ Studio ({operation}).");
        }

        if (!File.Exists(scriptPath))
        {
            var err = $"Скрипт-бридж DAZ не найден: {scriptPath}. Проверьте наличие daz_bridge.dsa в {context.Settings.ScriptsDirectory} или переключите шаг в Manual.";
            context.ReportCliError(err);
            return new NodeExecutionResult(false, false, err, err);
        }

        context.Log($"[DAZ/Auto] Запуск экспорта/импорта ({operation}) через {Path.GetFileName(scriptPath)}...");
        var result = await processRunner.RunAsync(
            dazExe,
            [scriptPath, context.ManifestPath],
            context.JobDirectory,
            env,
            line => context.Log($"[DAZ] {line}"),
            line => context.Log($"[DAZ ERR] {line}"),
            ct).ConfigureAwait(false);

        if (!result.IsSuccess)
        {
            var fullErr = $"Команда: {result.CommandLine}\nExitCode: {result.ExitCode}\n{result.StandardError}";
            context.ReportCliError(fullErr);
            return new NodeExecutionResult(false, false, "Ошибка выполнения DAZ Studio CLI.", fullErr);
        }

        return new NodeExecutionResult(true, false, $"DAZ ({operation}) завершен успешно.");
    }
}
