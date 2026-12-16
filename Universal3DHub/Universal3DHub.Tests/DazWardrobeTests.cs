using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class DazWardrobeTests
{
    private static string ResolveWorkspaceRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Docs"))
                && Directory.Exists(Path.Combine(dir.FullName, "Scripts"))
                && Directory.Exists(Path.Combine(dir.FullName, "Universal3DHub", "Universal3DHub", "ViewModels")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Корневая папка репозитория с Docs, Scripts и Universal3DHub не найдена для тестов.");
    }

    [Fact]
    public void BuildDazWardrobePayload_NormalizesSubActionAndStripsToolKey()
    {
        var input = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["tool"] = "equip_and_fit",
            ["target"] = "Genesis8Female",
            ["path"] = "D:/DAZLibrary/Shoes/HighHeels.duf",
            ["category"] = "shoes",
            ["replaceSameCategory"] = true,
            ["compensateHeelHeight"] = true,
            ["heelHeightCm"] = 9.5
        };

        var payload = LiveBridgeService.BuildDazWardrobePayload("equip_and_fit", input);

        Assert.False(payload.ContainsKey("tool"));
        Assert.Equal("wardrobe_action", payload["action"]);
        Assert.Equal("equip_and_fit", payload["subAction"]);
        Assert.Equal("Genesis8Female", payload["target"]);
        Assert.Equal("shoes", payload["category"]);
        Assert.True(Assert.IsType<bool>(payload["replaceSameCategory"]));
        Assert.True(Assert.IsType<bool>(payload["compensateHeelHeight"]));
        Assert.Equal(9.5, Assert.IsType<double>(payload["heelHeightCm"]));

        var defaultPayload = LiveBridgeService.BuildDazWardrobePayload(string.Empty);
        Assert.Equal("wardrobe_action", defaultPayload["action"]);
        Assert.Equal("list_attached_items", defaultPayload["subAction"]);
    }

    [Fact]
    public void DazLiveExec_SupportsWardrobeActionsAndHeelFloorCompensationInEs5()
    {
        var root = ResolveWorkspaceRoot();
        var dazScript = File.ReadAllText(Path.Combine(root, "Scripts", "daz_live_exec.dsa"));

        Assert.Contains("wardrobe_action", dazScript, StringComparison.Ordinal);
        Assert.Contains("list_attached_items", dazScript, StringComparison.Ordinal);
        Assert.Contains("remove_or_hide_items", dazScript, StringComparison.Ordinal);
        Assert.Contains("equip_and_fit", dazScript, StringComparison.Ordinal);
        Assert.Contains("classifyWardrobeCategory", dazScript, StringComparison.Ordinal);
        Assert.Contains("matchesWardrobeCategoryFilter", dazScript, StringComparison.Ordinal);
        Assert.Contains("adjustTargetFloorCompensationCm", dazScript, StringComparison.Ordinal);
        Assert.Contains("resolveTargetBoneForAttachment", dazScript, StringComparison.Ordinal);
        Assert.Contains("setFollowTarget", dazScript, StringComparison.Ordinal);
        Assert.Contains("beginUndo()", dazScript, StringComparison.Ordinal);
        Assert.Contains("acceptUndo(\"Universal3DHub wardrobe_action", dazScript, StringComparison.Ordinal);

        // Строгая проверка ES5: отсутствие let/const/стрелочных функций/шаблонных строк
        Assert.DoesNotMatch(new Regex(@"\b(let|const)\s+[A-Za-z_$]", RegexOptions.Compiled), dazScript);
        Assert.DoesNotContain("=>", dazScript, StringComparison.Ordinal);
        Assert.DoesNotContain('`', dazScript);
    }

    [Fact]
    public void ContextLoader_IncludesWardrobeToolsAndSkillOnClothingAndUndressPrompts()
    {
        var settings = new AppSettings { WorkspaceRoot = ResolveWorkspaceRoot() };
        var loader = new ContextLoaderService();
        loader.Reload(settings);

        var prompt = loader.BuildCopilotSystemPrompt(
            CopilotContext.DAZ,
            activeManifest: null,
            settings,
            isAgentLoopEnabled: true,
            latestUserPrompt: "Сними кроссовки, оставь бельё и надень туфли на каблуке и серьги");

        Assert.Contains("wardrobe_action", prompt, StringComparison.Ordinal);
        Assert.Contains("list_attached_items", prompt, StringComparison.Ordinal);
        Assert.Contains("remove_or_hide_items", prompt, StringComparison.Ordinal);
        Assert.Contains("equip_and_fit", prompt, StringComparison.Ordinal);
        Assert.Contains("skills/daz_cross_gen_clothing.md", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void AiCopilotViewModel_WiresWardrobeActionAndSubActionAliases()
    {
        var root = ResolveWorkspaceRoot();
        var vmCode = File.ReadAllText(Path.Combine(root, "Universal3DHub", "Universal3DHub", "ViewModels", "AiCopilotViewModel.cs"));

        Assert.Contains("\"wardrobe_action\"", vmCode, StringComparison.Ordinal);
        Assert.Contains("\"list_attached_items\"", vmCode, StringComparison.Ordinal);
        Assert.Contains("\"remove_or_hide_items\"", vmCode, StringComparison.Ordinal);
        Assert.Contains("\"equip_and_fit\"", vmCode, StringComparison.Ordinal);
        Assert.Contains("BuildDazWardrobePayload", vmCode, StringComparison.Ordinal);
    }
}
