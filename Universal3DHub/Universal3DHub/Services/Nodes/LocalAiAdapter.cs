using System.IO;
using Universal3DHub.Models;

namespace Universal3DHub.Services.Nodes;

public sealed class LocalAiAdapter(
    LocalAiService aiService,
    BlenderAdapter blenderAdapter,
    MaxAdapter maxAdapter)
{
    public async Task<NodeExecutionResult> ExecuteAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        var maxRetries = Math.Max(0, context.Settings.MaxAiRetries);
        LocalAiResponse? aiResponse = null;
        Exception? lastError = null;

        for (var attempt = 0; attempt <= maxRetries; attempt++)
        {
            try
            {
                aiResponse = await aiService.EvaluateAndGenerateScriptAsync(context, ct).ConfigureAwait(false);
                lastError = null;
                break;
            }
            catch (Exception ex) when (attempt < maxRetries && !ct.IsCancellationRequested)
            {
                lastError = ex;
                context.Log($"[LocalAI] Попытка {attempt + 1} не удалась ({ex.Message}). Повтор...");
            }
            catch (Exception ex)
            {
                lastError = ex;
                break;
            }
        }

        if (aiResponse is null)
        {
            var err = $"LocalAI не смог вернуть валидный JSON-ответ: {lastError?.Message}";
            context.ReportCliError(err);
            return new NodeExecutionResult(false, false, err, err);
        }

        context.Manifest.AiDirectives.LastAiAction = aiResponse.Action;
        context.Manifest.AiDirectives.LastAiComment = aiResponse.Comment;
        context.Manifest.SaveToFile(context.ManifestPath);

        context.Log($"[LocalAI] Решение: {aiResponse.Action} ({aiResponse.TargetTool}) — {aiResponse.Comment}");

        if (aiResponse.BoneMappingSuggestions.Count > 0)
        {
            context.Log($"[LocalAI] Предложения по костям: {string.Join(", ", aiResponse.BoneMappingSuggestions.Select(kv => $"{kv.Key}->{kv.Value}"))}");
        }

        var action = aiResponse.Action.Trim().ToLowerInvariant();
        if (action == "approve")
        {
            return new NodeExecutionResult(true, false, $"LocalAI одобрил шаг: {aiResponse.Comment}");
        }

        if (action == "pause_for_manual_edit" || mode == StepExecutionMode.Manual)
        {
            return new NodeExecutionResult(
                true,
                RequiresManualPause: true,
                Message: $"LocalAI запросил ручную правку: {aiResponse.Comment}");
        }

        if (string.IsNullOrWhiteSpace(aiResponse.ScriptCode))
        {
            return new NodeExecutionResult(true, false, "LocalAI не вернул скрипт — шаг завершен.");
        }

        var aiScriptFile = Path.Combine(
            context.JobDirectory,
            $"ai_{aiResponse.TargetTool.ToLowerInvariant()}_{DateTime.Now:HHmmss}.py");
        await File.WriteAllTextAsync(aiScriptFile, aiResponse.ScriptCode, ct).ConfigureAwait(false);

        if (action == "run_max_script" || aiResponse.TargetTool.Equals("3dsMax", StringComparison.OrdinalIgnoreCase))
        {
            return await maxAdapter.RunCustomPythonScriptAsync(context, aiScriptFile, ct).ConfigureAwait(false);
        }

        return await blenderAdapter.RunCustomPythonScriptAsync(context, aiScriptFile, ct).ConfigureAwait(false);
    }
}
