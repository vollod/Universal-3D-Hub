using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace Universal3DHub.Tests;

public sealed partial class DazScriptEs5LinterTests
{
    public sealed record Es5Violation(int LineNumber, string Token, string LineText);

    private static string ResolveRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Scripts", "daz_live_exec.dsa")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Папка Scripts не найдена в дереве репозитория.");
    }

    public static IReadOnlyList<Es5Violation> FindEs5Violations(string scriptSource)
    {
        if (string.IsNullOrEmpty(scriptSource))
        {
            return [];
        }

        // Удаляем // и /* */ комментарии и строковые литералы ("...", '...'), сохраняя номера строк.
        var stripped = new StringBuilder(scriptSource.Length);
        var i = 0;
        var n = scriptSource.Length;
        while (i < n)
        {
            var c = scriptSource[i];
            var next = i + 1 < n ? scriptSource[i + 1] : '\0';

            if (c == '/' && next == '/')
            {
                while (i < n && scriptSource[i] != '\n')
                {
                    i++;
                }
                continue;
            }

            if (c == '/' && next == '*')
            {
                i += 2;
                while (i < n)
                {
                    if (scriptSource[i] == '\n')
                    {
                        stripped.Append('\n');
                    }
                    else if (scriptSource[i] == '*' && i + 1 < n && scriptSource[i + 1] == '/')
                    {
                        i += 2;
                        break;
                    }
                    i++;
                }
                continue;
            }

            if (c is '"' or '\'')
            {
                var quote = c;
                stripped.Append(' ');
                i++;
                while (i < n)
                {
                    if (scriptSource[i] == '\\')
                    {
                        i += 2;
                        continue;
                    }
                    if (scriptSource[i] == '\n')
                    {
                        stripped.Append('\n');
                        i++;
                        break;
                    }
                    if (scriptSource[i] == quote)
                    {
                        i++;
                        break;
                    }
                    i++;
                }
                continue;
            }

            stripped.Append(c);
            i++;
        }

        var violations = new List<Es5Violation>();
        var lines = stripped.ToString().Split('\n');
        for (var idx = 0; idx < lines.Length; idx++)
        {
            var line = lines[idx];
            var mLetConst = LetConstRegex().Match(line);
            if (mLetConst.Success)
            {
                violations.Add(new Es5Violation(idx + 1, mLetConst.Value, line.Trim()));
            }
            if (line.Contains("=>", StringComparison.Ordinal))
            {
                violations.Add(new Es5Violation(idx + 1, "=>", line.Trim()));
            }
            if (line.Contains('`', StringComparison.Ordinal))
            {
                violations.Add(new Es5Violation(idx + 1, "`", line.Trim()));
            }
        }

        return violations;
    }

    [Fact]
    public void DazLiveExecScript_HasZeroEs5Violations_AndIncludesT101Actions()
    {
        var repoRoot = ResolveRepoRoot();
        var dazScripts = Directory.GetFiles(Path.Combine(repoRoot, "Scripts"), "*.dsa", SearchOption.TopDirectoryOnly);
        Assert.NotEmpty(dazScripts);

        foreach (var scriptPath in dazScripts)
        {
            var source = File.ReadAllText(scriptPath, Encoding.UTF8);
            var violations = FindEs5Violations(source);
            Assert.True(
                violations.Count == 0,
                $"Найдены запрещённые ES6+ конструкции в {Path.GetFileName(scriptPath)}: " +
                string.Join("; ", violations.Select(v => $"строка {v.LineNumber} ({v.Token}): {v.LineText}")));
        }

        var mainDazScript = File.ReadAllText(Path.Combine(repoRoot, "Scripts", "daz_live_exec.dsa"), Encoding.UTF8);
        Assert.Contains("\"export_fbx\"", mainDazScript, StringComparison.Ordinal);
        Assert.Contains("nonZeroMorphs", mainDazScript, StringComparison.Ordinal);
        Assert.Contains("daz_heartbeat.txt", mainDazScript, StringComparison.Ordinal);
        Assert.Contains("beginUndo", mainDazScript, StringComparison.Ordinal);
    }

    [Fact]
    public void UnityLiveBridge_DoesNotExposeArbitraryExecCommand()
    {
        var repoRoot = ResolveRepoRoot();
        var unityBridgePath = Path.Combine(repoRoot, "Scripts", "UnityLiveBridge.cs");
        Assert.True(File.Exists(unityBridgePath));

        var source = File.ReadAllText(unityBridgePath, Encoding.UTF8);
        Assert.DoesNotContain("cmd == \"exec\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("action == \"exec\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("case \"exec\"", source, StringComparison.Ordinal);

        Assert.Contains("capture_qa_views", source, StringComparison.Ordinal);
        Assert.Contains("export_fbx", source, StringComparison.Ordinal);
        Assert.Contains("validate_unity_asset", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("var x = 1; function fn(a) { return a + x; } // let const => `tpl`", false)]
    [InlineData("var s = \"let const => `template`\";", false)]
    [InlineData("let x = 10;", true)]
    [InlineData("const MAX = 4;", true)]
    [InlineData("var mapped = items.map(x => x * 2);", true)]
    [InlineData("var msg = `hello ${name}`;", true)]
    public void Es5Linter_DetectsForbiddenConstructs_AndAllowsValidEs5(string snippet, bool expectViolation)
    {
        var violations = FindEs5Violations(snippet);
        if (expectViolation)
        {
            Assert.NotEmpty(violations);
        }
        else
        {
            Assert.Empty(violations);
        }
    }

    [GeneratedRegex(@"\b(let|const)\b")]
    private static partial Regex LetConstRegex();
}
