using System.Globalization;
using System.IO;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public sealed class BackupService
{
    public string? CreateFbxBackup(JobContext context, string reasonTag)
    {
        var sourceFbx = context.Manifest.FbxFilePath;
        if (string.IsNullOrWhiteSpace(sourceFbx) || !File.Exists(sourceFbx))
        {
            context.Log($"[Backup] Пропущено: текущий FBX отсутствует ({sourceFbx}).");
            return null;
        }

        var jobBackupDir = Path.Combine(context.Settings.BackupsDir, $"Job_{context.Manifest.JobId}");
        Directory.CreateDirectory(jobBackupDir);

        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        var safeTag = SanitizeFileName(reasonTag);
        var ext = Path.GetExtension(sourceFbx);
        var baseName = Path.GetFileNameWithoutExtension(sourceFbx);
        var backupPath = Path.Combine(jobBackupDir, $"{baseName}_{safeTag}_{timestamp}{ext}");

        File.Copy(sourceFbx, backupPath, overwrite: true);
        context.Log($"[Backup] Создана резервная копия: {backupPath}");
        return backupPath;
    }

    private static string SanitizeFileName(string raw)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = raw.Select(c => invalid.Contains(c) ? '_' : c).ToArray();
        return new string(chars);
    }
}
