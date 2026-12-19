using System.Diagnostics;
using System.IO;
using System.Text;

namespace Universal3DHub.Services;

public sealed record ProcessExecutionResult(
    int ExitCode,
    string StandardOutput,
    string StandardError,
    string CommandLine,
    bool IsSuccess);

public interface IProcessRunner
{
    Task<ProcessExecutionResult> RunAsync(
        string executablePath,
        IReadOnlyList<string> arguments,
        string? workingDirectory,
        IReadOnlyDictionary<string, string>? environmentVariables,
        Action<string>? onOutputLine,
        Action<string>? onErrorLine,
        CancellationToken cancellationToken);

    Process LaunchGuiProcess(
        string executablePath,
        IReadOnlyList<string> arguments,
        string? workingDirectory,
        IReadOnlyDictionary<string, string>? environmentVariables,
        out string commandLine);
}

public sealed class ProcessRunnerService : IProcessRunner
{
    public static string QuoteArgument(string value)
    {
        if (string.IsNullOrEmpty(value)) return "\"\"";
        // Правила разбора командной строки Windows (CommandLineToArgvW):
        // обратные слэши перед кавычкой удваиваются (включая завершающие перед
        // закрывающей кавычкой), сама кавычка экранируется как \".
        var sb = new StringBuilder(value.Length + 3);
        sb.Append('"');
        var backslashes = 0;
        foreach (var ch in value)
        {
            if (ch == '\\')
            {
                backslashes++;
                continue;
            }

            if (ch == '"')
            {
                sb.Append('\\', backslashes * 2 + 1);
                sb.Append('"');
                backslashes = 0;
                continue;
            }

            if (backslashes > 0)
            {
                sb.Append('\\', backslashes);
                backslashes = 0;
            }

            sb.Append(ch);
        }

        if (backslashes > 0)
        {
            sb.Append('\\', backslashes * 2);
        }

        sb.Append('"');
        return sb.ToString();
    }

    public static string FormatCommandLine(string executablePath, IReadOnlyList<string> arguments)
    {
        var sb = new StringBuilder();
        sb.Append(QuoteArgument(executablePath));
        foreach (var arg in arguments)
        {
            sb.Append(' ');
            sb.Append(arg.Contains(' ') || arg.Contains('"') || arg.Contains('\\') ? QuoteArgument(arg) : arg);
        }
        return sb.ToString();
    }

    public async Task<ProcessExecutionResult> RunAsync(
        string executablePath,
        IReadOnlyList<string> arguments,
        string? workingDirectory,
        IReadOnlyDictionary<string, string>? environmentVariables,
        Action<string>? onOutputLine,
        Action<string>? onErrorLine,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(executablePath))
        {
            var missingMsg = $"Исполняемый файл не найден: {QuoteArgument(executablePath)}";
            onErrorLine?.Invoke(missingMsg);
            return new ProcessExecutionResult(-1, string.Empty, missingMsg, FormatCommandLine(executablePath, arguments), false);
        }

        var psi = CreateStartInfo(executablePath, arguments, workingDirectory, environmentVariables, redirectOutput: true);
        var commandLine = FormatCommandLine(executablePath, arguments);
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();

        using var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
        var tcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            lock (stdout) stdout.AppendLine(e.Data);
            onOutputLine?.Invoke(e.Data);
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            lock (stderr) stderr.AppendLine(e.Data);
            onErrorLine?.Invoke(e.Data);
        };

        process.Exited += (_, _) =>
        {
            tcs.TrySetResult(process.ExitCode);
        };

        if (!process.Start())
        {
            var err = $"Не удалось запустить процесс: {commandLine}";
            return new ProcessExecutionResult(-1, string.Empty, err, commandLine, false);
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using var reg = cancellationToken.Register(() =>
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch
            {
                // Ignore race during process exit
            }
            tcs.TrySetCanceled(cancellationToken);
        });

        var exitCode = await tcs.Task.ConfigureAwait(false);
        // Ждём завершения асинхронного чтения stdout/stderr: события Exited недостаточно,
        // иначе последние строки вывода можно потерять.
        process.WaitForExit();
        return new ProcessExecutionResult(
            exitCode,
            stdout.ToString().TrimEnd(),
            stderr.ToString().TrimEnd(),
            commandLine,
            exitCode == 0);
    }

    public Process LaunchGuiProcess(
        string executablePath,
        IReadOnlyList<string> arguments,
        string? workingDirectory,
        IReadOnlyDictionary<string, string>? environmentVariables,
        out string commandLine)
    {
        if (!File.Exists(executablePath))
        {
            throw new FileNotFoundException($"Исполняемый файл не найден: {QuoteArgument(executablePath)}", executablePath);
        }

        commandLine = FormatCommandLine(executablePath, arguments);
        var psi = CreateStartInfo(executablePath, arguments, workingDirectory, environmentVariables, redirectOutput: false);
        var process = Process.Start(psi)
            ?? throw new InvalidOperationException($"Не удалось открыть GUI-процесс: {commandLine}");
        return process;
    }

    private static ProcessStartInfo CreateStartInfo(
        string executablePath,
        IReadOnlyList<string> arguments,
        string? workingDirectory,
        IReadOnlyDictionary<string, string>? environmentVariables,
        bool redirectOutput)
    {
        var psi = new ProcessStartInfo
        {
            FileName = executablePath,
            WorkingDirectory = !string.IsNullOrWhiteSpace(workingDirectory) && Directory.Exists(workingDirectory)
                ? workingDirectory
                : Path.GetDirectoryName(executablePath) ?? Environment.CurrentDirectory,
            UseShellExecute = false,
            CreateNoWindow = redirectOutput,
            RedirectStandardOutput = redirectOutput,
            RedirectStandardError = redirectOutput,
            StandardOutputEncoding = redirectOutput ? Encoding.UTF8 : null,
            StandardErrorEncoding = redirectOutput ? Encoding.UTF8 : null
        };

        foreach (var arg in arguments)
        {
            psi.ArgumentList.Add(arg);
        }

        if (environmentVariables is not null)
        {
            foreach (var (key, value) in environmentVariables)
            {
                psi.Environment[key] = value;
            }
        }

        return psi;
    }
}
