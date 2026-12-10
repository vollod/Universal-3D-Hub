using System.IO;
using Universal3DHub.Models;

namespace Universal3DHub.Services.Nodes;

public sealed class BlenderAdapter(IProcessRunner processRunner) : IBidirectionalNode
{
    public NodeType NodeType => NodeType.Blender;

    public Task<NodeExecutionResult> ExportToWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        return RunBlenderWorkerAsync(context, mode, operation: "export", ct);
    }

    public Task<NodeExecutionResult> ImportFromWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        return RunBlenderWorkerAsync(context, mode, operation: "import_and_process", ct);
    }

    public async Task<NodeExecutionResult> RunCustomPythonScriptAsync(
        JobContext context,
        string pythonScriptPath,
        CancellationToken ct)
    {
        var blenderExe = context.Settings.BlenderExePath;
        var env = new Dictionary<string, string>
        {
            ["HUB_MANIFEST_PATH"] = context.ManifestPath
        };

        var args = new List<string>
        {
            "--background",
            "--python",
            pythonScriptPath,
            "--",
            context.ManifestPath
        };

        context.Log($"[Blender/AI Script] Запуск: {pythonScriptPath}");
        var result = await processRunner.RunAsync(
            blenderExe,
            args,
            context.JobDirectory,
            env,
            line => context.Log($"[Blender] {line}"),
            line => context.Log($"[Blender ERR] {line}"),
            ct).ConfigureAwait(false);

        if (!result.IsSuccess)
        {
            var err = $"Команда: {result.CommandLine}\nExitCode: {result.ExitCode}\n{result.StandardError}";
            context.ReportCliError(err);
            return new NodeExecutionResult(false, false, "Ошибка выполнения AI-скрипта в Blender.", err);
        }

        return new NodeExecutionResult(true, false, "AI-скрипт Blender выполнен успешно.");
    }

    private async Task<NodeExecutionResult> RunBlenderWorkerAsync(
        JobContext context,
        StepExecutionMode mode,
        string operation,
        CancellationToken ct)
    {
        var blenderExe = context.Settings.BlenderExePath;
        var scriptPath = Path.Combine(context.Settings.ScriptsDirectory, "blender_worker.py");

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
            var guiArgs = File.Exists(scriptPath)
                ? new List<string> { "--python", scriptPath, "--", context.ManifestPath }
                : new List<string>();

            processRunner.LaunchGuiProcess(blenderExe, guiArgs, context.JobDirectory, env, out var cmd);
            context.Log($"[Blender/Manual] Открыто окно Blender: {cmd}");
            return new NodeExecutionResult(
                Success: true,
                RequiresManualPause: true,
                Message: "Ожидание ручной правки в Blender. Сохраните FBX и нажмите «Продолжить».");
        }

        if (!File.Exists(scriptPath))
        {
            var err = $"Скрипт-бридж Blender не найден: {scriptPath}. Проверьте папку {context.Settings.ScriptsDirectory} или переключите шаг в Manual.";
            context.ReportCliError(err);
            return new NodeExecutionResult(false, false, err, err);
        }

        var args = new List<string>
        {
            "--background",
            "--python",
            scriptPath,
            "--",
            context.ManifestPath
        };

        context.Log($"[Blender/Auto] Запуск CLI ({operation})...");
        var result = await processRunner.RunAsync(
            blenderExe,
            args,
            context.JobDirectory,
            env,
            line => context.Log($"[Blender] {line}"),
            line => context.Log($"[Blender ERR] {line}"),
            ct).ConfigureAwait(false);

        if (!result.IsSuccess)
        {
            var fullErr = $"Команда: {result.CommandLine}\nExitCode: {result.ExitCode}\n{result.StandardError}";
            context.ReportCliError(fullErr);
            return new NodeExecutionResult(false, false, "Ошибка выполнения Blender CLI.", fullErr);
        }

        return new NodeExecutionResult(true, false, $"Blender ({operation}) завершен успешно.");
    }
}
