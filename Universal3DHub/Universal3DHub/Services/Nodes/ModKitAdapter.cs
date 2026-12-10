using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using Universal3DHub.Models;

namespace Universal3DHub.Services.Nodes;

public sealed partial class ModKitAdapter : IBidirectionalNode
{
    public NodeType NodeType => NodeType.ModKit;

    public Task<NodeExecutionResult> ExportToWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            var projectAssetDir = Path.Combine(context.Settings.ModKitProjectsDir, SanitizeName(context.Manifest.AssetName));

            if (mode == StepExecutionMode.Manual)
            {
                Directory.CreateDirectory(projectAssetDir);
                Process.Start(new ProcessStartInfo("explorer.exe", ProcessRunnerService.QuoteArgument(projectAssetDir))
                {
                    UseShellExecute = true
                });

                context.Log($"[ModKit/Manual] Открыта папка ModKit ({projectAssetDir}). Поместите FBX в {context.Manifest.FbxFilePath} и нажмите «Продолжить».");
                return new NodeExecutionResult(
                    true,
                    RequiresManualPause: true,
                    Message: "Ожидание экспорта ассета из inZOI ModKit в буфер.");
            }

            if (!Directory.Exists(projectAssetDir))
            {
                var err = $"Папка проекта inZOI ModKit не найдена: {projectAssetDir}";
                context.ReportCliError(err);
                return new NodeExecutionResult(false, false, err, err);
            }

            var fbxCandidate = Directory.GetFiles(projectAssetDir, "*.fbx", SearchOption.AllDirectories).FirstOrDefault();
            if (fbxCandidate is null)
            {
                var err = $"В папке ModKit не найден исходный FBX для обратного переноса: {projectAssetDir}";
                context.ReportCliError(err);
                return new NodeExecutionResult(false, false, err, err);
            }

            var targetDir = Path.GetDirectoryName(context.Manifest.FbxFilePath);
            if (!string.IsNullOrWhiteSpace(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            File.Copy(fbxCandidate, context.Manifest.FbxFilePath, overwrite: true);
            context.Log($"[ModKit/Auto] FBX из ModKit скопирован в буфер: {context.Manifest.FbxFilePath}");
            return new NodeExecutionResult(true, false, "Ассет выгружен из ModKit.");
        }, ct);
    }

    public Task<NodeExecutionResult> ImportFromWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            var fbxPath = context.Manifest.FbxFilePath;
            if (string.IsNullOrWhiteSpace(fbxPath) || !File.Exists(fbxPath))
            {
                var err = $"Итоговый FBX не найден для передачи в ModKit: {fbxPath}";
                context.ReportCliError(err);
                return new NodeExecutionResult(false, false, err, err);
            }

            if (context.Settings.AutoConvertTexturesToUe5Pbr && context.Manifest.Direction != TransferDirection.ToDaz)
            {
                try
                {
                    var texturePipeline = new TexturePipelineService();
                    var texSummary = texturePipeline.ProcessForModKit(context);
                    context.Log($"[TexturePipeline] Итог: D={texSummary.ConvertedDiffuseCount}, N={texSummary.ConvertedNormalCount}, ORM={texSummary.PackedOrmCount}, M={texSummary.ConvertedMaskCount}.");
                }
                catch (Exception ex)
                {
                    context.Log($"[TexturePipeline] Предупреждение конвертации текстур: {ex.Message}");
                }
            }

            var validationWarnings = ValidateModKitContract(context);
            foreach (var warning in validationWarnings)
            {
                context.Log($"[ModKit Validate] {warning}");
            }

            var assetFolder = SanitizeName(context.Manifest.AssetName);
            var targetProjectDir = Path.Combine(context.Settings.ModKitProjectsDir, assetFolder);
            var targetTexturesDir = Path.Combine(targetProjectDir, "Textures");
            Directory.CreateDirectory(targetProjectDir);
            Directory.CreateDirectory(targetTexturesDir);

            var destFbx = Path.Combine(targetProjectDir, $"{assetFolder}.fbx");
            File.Copy(fbxPath, destFbx, overwrite: true);

            var copiedTextures = 0;
            if (!string.IsNullOrWhiteSpace(context.Manifest.TexturesDir) && Directory.Exists(context.Manifest.TexturesDir))
            {
                foreach (var texFile in Directory.GetFiles(context.Manifest.TexturesDir, "*.*", SearchOption.TopDirectoryOnly))
                {
                    var ext = Path.GetExtension(texFile).ToLowerInvariant();
                    if (ext is not (".png" or ".tga")) continue;
                    var destTex = Path.Combine(targetTexturesDir, Path.GetFileName(texFile));
                    File.Copy(texFile, destTex, overwrite: true);
                    copiedTextures++;
                }
            }

            var outboxDir = Path.Combine(context.Settings.OutboxDir, $"Job_{context.Manifest.JobId}");
            Directory.CreateDirectory(outboxDir);
            File.Copy(fbxPath, Path.Combine(outboxDir, $"{assetFolder}.fbx"), overwrite: true);

            context.Log($"[ModKit] Ассет подготовлен в {destFbx} (текстур: {copiedTextures}) и продублирован в Outbox.");

            if (mode == StepExecutionMode.Manual)
            {
                Process.Start(new ProcessStartInfo("explorer.exe", ProcessRunnerService.QuoteArgument(targetProjectDir))
                {
                    UseShellExecute = true
                });

                return new NodeExecutionResult(
                    true,
                    RequiresManualPause: true,
                    Message: $"Файлы размещены в {targetProjectDir}. Импортируйте в inZOI ModKit и нажмите «Продолжить».");
            }

            return new NodeExecutionResult(true, false, $"Успешно подготовлено для inZOI ModKit: {destFbx}");
        }, ct);
    }

    private static List<string> ValidateModKitContract(JobContext context)
    {
        var warnings = new List<string>();
        var manifest = context.Manifest;

        if (manifest.UnmappedBones.Count > 0)
        {
            warnings.Add($"ВНИМАНИЕ: Обнаружены немаппированные кости ({string.Join(", ", manifest.UnmappedBones)}).");
        }

        foreach (var slot in manifest.MaterialSlots)
        {
            if (!ValidMaterialSlotRegex().IsMatch(slot))
            {
                warnings.Add($"Слот материала '{slot}' содержит пробелы или недопустимые символы (ModKit требует латиницу без пробелов).");
            }
        }

        if (!string.IsNullOrWhiteSpace(manifest.TexturesDir) && Directory.Exists(manifest.TexturesDir))
        {
            var textures = Directory.GetFiles(manifest.TexturesDir);
            var hasOrm = textures.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_ORM", StringComparison.OrdinalIgnoreCase));
            var hasDiffuse = textures.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_D", StringComparison.OrdinalIgnoreCase));
            var hasNormal = textures.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_N", StringComparison.OrdinalIgnoreCase));

            if (!hasDiffuse) warnings.Add("Не найдена текстура BaseColor с суффиксом _D.");
            if (!hasNormal) warnings.Add("Не найдена карта нормалей DirectX с суффиксом _N.");
            if (!hasOrm) warnings.Add("Не найдена упакованная карта _ORM (R=AO, G=Roughness, B=Metallic).");
        }

        return warnings;
    }

    private static string SanitizeName(string raw)
    {
        var cleaned = Regex.Replace(raw.Trim(), @"[^A-Za-z0-9_\-]+", "_");
        return string.IsNullOrWhiteSpace(cleaned) ? "ModKit_Asset" : cleaned;
    }

    [GeneratedRegex(@"^[A-Za-z0-9_]+$")]
    private static partial Regex ValidMaterialSlotRegex();
}
