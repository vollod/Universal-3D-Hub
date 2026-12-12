using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class LocalAiParsingTests
{
    [Fact]
    public void StripThinkBlocks_RemovesClosedAndUnclosedReasoningBlocks()
    {
        var closedInput = "<think>internal chain of thought\nline 2</think>\nГотовый ответ для Blender.";
        var unclosedInput = "Краткий вывод<think>broken unclosed stream";

        Assert.Equal("Готовый ответ для Blender.", LocalAiService.StripThinkBlocks(closedInput));
        Assert.Equal("Краткий вывод", LocalAiService.StripThinkBlocks(unclosedInput));
    }

    [Fact]
    public void ParseStrictAiJson_HandlesFencedJsonSurroundingProseAndScriptWrapper()
    {
        var raw = """
                  <think>analyzing scene</think>
                  Вот итоговый ответ:
                  ```json
                  {
                    "action": "run_blender_script",
                    "targetTool": "Blender",
                    "scriptCode": "```python\nimport bpy\nprint(bpy.data.objects)\n```",
                    "boneMappingSuggestions": { "CustomHip": "pelvis" },
                    "comment": "Очистка весов завершена"
                  }
                  ```
                  """;

        var parsed = LocalAiService.ParseStrictAiJson(raw);

        Assert.Equal("run_blender_script", parsed.Action);
        Assert.Equal("Blender", parsed.TargetTool);
        Assert.DoesNotContain("```", parsed.ScriptCode);
        Assert.Contains("import bpy", parsed.ScriptCode);
        Assert.Equal("pelvis", parsed.BoneMappingSuggestions["CustomHip"]);
        Assert.Equal("Очистка весов завершена", parsed.Comment);
    }
}
