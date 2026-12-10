using System.IO;
using Universal3DHub.Models;

namespace Universal3DHub.Services.Nodes;

public sealed class MaxAdapter(IProcessRunner processRunner) : IBidirectionalNode
{
    public NodeType NodeType => NodeType.Max3ds;

    public Task<NodeExecutionResult> ExportToWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        return RunMaxWorkerAsync(context, mode, operation: "export", ct);
    }

    public Task<NodeExecutionResult> ImportFromWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        return RunMaxWorkerAsync(context, mode, operation: "import_and_process", ct);
    }

    public async Task<NodeExecutionResult> RunCustomPythonScriptAsync(
        JobContext context,
        string pythonScriptPath,
        CancellationToken ct)
    {
        var maxBatchExe = context.Settings.MaxBatchExePath;
        var env = new Dictionary<string, string>
        {
            ["HUB_MANIFEST_PATH"] = context.ManifestPath
        };

        context.Log($"[3dsMax/AI Script] Запуск через 3dsmaxbatch: {pythonScriptPath}");
        var result = await processRunner.RunAsync(
            maxBatchExe,
            [pythonScriptPath],
            context.JobDirectory,
            env,
            line => context.Log($"[3dsMax] {line}"),
            line => context.Log($"[3dsMax ERR] {line}"),
            ct).ConfigureAwait(false);

        if (!result.IsSuccess)
        {
            var err = $"Команда: {result.CommandLine}\nExitCode: {result.ExitCode}\n{result.StandardError}";
            context.ReportCliError(err);
            return new NodeExecutionResult(false, false, "Ошибка выполнения AI-скрипта в 3ds Max.", err);
        }

        return new NodeExecutionResult(true, false, "AI-скрипт 3ds Max выполнен успешно.");
    }

    private async Task<NodeExecutionResult> RunMaxWorkerAsync(
        JobContext context,
        StepExecutionMode mode,
        string operation,
        CancellationToken ct)
    {
        var batchScriptPath = Path.Combine(context.Settings.ScriptsDirectory, "max_worker.py");
        var manualScriptPath = Path.Combine(context.Settings.ScriptsDirectory, "max_manual_open.py");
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
            var maxExe = context.Settings.MaxExePath;
            var resolvedManual = File.Exists(manualScriptPath) ? manualScriptPath : batchScriptPath;
            var guiArgs = File.Exists(resolvedManual)
                ? new List<string> { "-U", "PythonHost", resolvedManual }
                : new List<string>();

            processRunner.LaunchGuiProcess(maxExe, guiArgs, context.JobDirectory, env, out var cmd);
            context.Log($"[3dsMax/Manual] Открыто окно 3ds Max ({Path.GetFileName(resolvedManual)}): {cmd}");
            return new NodeExecutionResult(
                Success: true,
                RequiresManualPause: true,
                Message: "Ожидание ручной работы (симуляция/риг) в 3ds Max. Экспортируйте FBX (или HubExportWip()) и нажмите «Продолжить».");
        }

        if (!File.Exists(batchScriptPath))
        {
            var err = $"Скрипт-бридж 3ds Max не найден: {batchScriptPath}. Проверьте папку {context.Settings.ScriptsDirectory} или переключите шаг в Manual.";
            context.ReportCliError(err);
            return new NodeExecutionResult(false, false, err, err);
        }

        var maxBatchExe = context.Settings.MaxBatchExePath;
        context.Log($"[3dsMax/Auto] Запуск 3dsmaxbatch.exe ({operation})...");
        var result = await processRunner.RunAsync(
            maxBatchExe,
            [batchScriptPath],
            context.JobDirectory,
            env,
            line => context.Log($"[3dsMax] {line}"),
            line => context.Log($"[3dsMax ERR] {line}"),
            ct).ConfigureAwait(false);

        if (!result.IsSuccess)
        {
            var fullErr = $"Команда: {result.CommandLine}\nExitCode: {result.ExitCode}\n{result.StandardError}";
            context.ReportCliError(fullErr);
            return new NodeExecutionResult(false, false, "Ошибка выполнения 3ds Max Batch CLI.", fullErr);
        }

        return new NodeExecutionResult(true, false, $"3ds Max ({operation}) завершен успешно.");
    }
}
