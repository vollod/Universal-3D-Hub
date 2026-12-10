using System.IO;
using System.Text;
using System.Text.Json;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public sealed record LoadedKnowledgeDoc(string FileName, string FullPath, int CharLength);

/// <summary>
/// Загружает локальную базу знаний из папки Docs/ (modkit_rules.md, api_examples_ref.txt, bone_mapping_spec.md)
/// и формирует системный промпт ИИ-копилота с учетом выбранного контекста.
/// </summary>
public sealed class ContextLoaderService
{
    private readonly Dictionary<string, string> _docsCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<LoadedKnowledgeDoc> _loadedMeta = [];

    public IReadOnlyList<LoadedKnowledgeDoc> LoadedDocuments => _loadedMeta;

    public string DocsSummaryText => _loadedMeta.Count == 0
        ? "База Docs/ не найдена"
        : $"Docs: {_loadedMeta.Count} ({string.Join(", ", _loadedMeta.Select(d => d.FileName))})";

    public void Reload(AppSettings settings)
    {
        _docsCache.Clear();
        _loadedMeta.Clear();

        var searchDirs = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Docs"),
            Path.Combine(settings.WorkspaceRoot, "Docs"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Docs"))
        };

        var targetFiles = new[]
        {
            "modkit_rules.md",
            "api_examples_ref.txt",
            "bone_mapping_spec.md"
        };

        foreach (var fileName in targetFiles)
        {
            foreach (var dir in searchDirs)
            {
                var candidate = Path.Combine(dir, fileName);
                if (!File.Exists(candidate)) continue;

                var content = File.ReadAllText(candidate, Encoding.UTF8);
                _docsCache[fileName] = content;
                _loadedMeta.Add(new LoadedKnowledgeDoc(fileName, candidate, content.Length));
                break;
            }
        }
    }

    public string BuildCopilotSystemPrompt(
        CopilotContext context,
        PipelineManifest? activeManifest,
        AppSettings settings)
    {
        if (_docsCache.Count == 0)
        {
            Reload(settings);
        }

        var sb = new StringBuilder();
        sb.AppendLine("Ты — встроенный технический 3D-Копилот и инженер по риггингу в программе Universal 3D Hub.");
        sb.AppendLine("Отвечай по-русски, кратко и по делу. Если пользователь просит выполнить действие в 3D-редакторе или поправить геометрию/веса/материалы — выдавай готовый, полностью рабочий блок кода в тройных кавычках:");
        sb.AppendLine("- Для Blender 4.2–5.x: ```python (используя bpy / bmesh / mathutils)");
        sb.AppendLine("- Для 3ds Max 2024+: ```pymxs (или ```python с import pymxs; rt = pymxs.runtime)");
        sb.AppendLine("- Для DAZ Studio: ```daz (ECMAScript / QtScript с объектами Scene, App; для вывода лога можно использовать hubPrint(...))");
        sb.AppendLine();
        sb.AppendLine($"Текущий выбранный контекст: {FormatContextDescription(context)}.");
        sb.AppendLine($"Настройки риггинга: ForceMergeTwistToParent={settings.ForceMergeTwistToParent}, PreservePectoralBones={settings.PreservePectoralBones}, MaxBoneInfluences={settings.MaxBoneInfluencesPerVertex}.");

        if (activeManifest is not null)
        {
            sb.AppendLine();
            sb.AppendLine("=== АКТИВНЫЙ MANIFEST.JSON ===");
            sb.AppendLine(JsonSerializer.Serialize(new
            {
                activeManifest.JobId,
                activeManifest.AssetName,
                activeManifest.AssetType,
                activeManifest.Direction,
                activeManifest.CurrentSkeleton,
                activeManifest.TargetSkeleton,
                activeManifest.FbxFilePath,
                activeManifest.MaterialSlots,
                activeManifest.UnmappedBones
            }, new JsonSerializerOptions { WriteIndented = true }));
        }

        sb.AppendLine();
        sb.AppendLine("=== ЛОКАЛЬНАЯ БАЗА ЗНАНИЙ (DOCS/) ===");

        AppendDocSection(sb, "modkit_rules.md", maxChars: context is CopilotContext.ModKit or CopilotContext.General ? 7500 : 3500);
        AppendDocSection(sb, "bone_mapping_spec.md", maxChars: context is CopilotContext.Blender or CopilotContext.DAZ or CopilotContext.General ? 6500 : 2500);
        AppendDocSection(sb, "api_examples_ref.txt", maxChars: context is CopilotContext.Blender or CopilotContext.Max3ds or CopilotContext.DAZ ? 6500 : 3000);

        return sb.ToString();
    }

    private void AppendDocSection(StringBuilder sb, string docName, int maxChars)
    {
        if (!_docsCache.TryGetValue(docName, out var text) || string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        sb.AppendLine();
        sb.AppendLine($"--- {docName} ---");
        sb.AppendLine(text.Length <= maxChars ? text : text[..maxChars] + "\n...[сокращено]");
    }

    private static string FormatContextDescription(CopilotContext context) => context switch
    {
        CopilotContext.DAZ => "DAZ Studio (Genesis 8 Female/Male, Y-Up, сантиметры, DzFbxExporter/Importer, .dsa)",
        CopilotContext.Blender => "Blender 4.x / 5.x (bpy, Z-Up, armature_nodetype='NULL', Vertex Groups, UV1, UCX_)",
        CopilotContext.Max3ds => "Autodesk 3ds Max 2024+ (pymxs, сантиметры, Z-Up, Skin modifier, Cloth simulation)",
        CopilotContext.ModKit => "inZOI ModKit / Unreal Engine 5 (root в 0,0,0, макс. 4 кости, DirectX _N, _ORM, слоты MI_)",
        _ => "Общий маршрут DAZ <-> Blender <-> 3ds Max <-> inZOI ModKit"
    };
}
