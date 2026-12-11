using System.IO;
using System.Text;
using System.Text.Json;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public sealed record LoadedKnowledgeDoc(string FileName, string FullPath, int CharLength);

/// <summary>
/// Загружает локальную базу знаний из папки Docs/ (включая компактные скиллы Docs/skills/*.md)
/// и формирует экономный системный промпт для активного Агента-Помощника (DAZ / Blender / 3ds Max / inZOI ModKit).
/// </summary>
public sealed class ContextLoaderService
{
    private readonly Dictionary<string, string> _docsCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<LoadedKnowledgeDoc> _loadedMeta = [];

    public IReadOnlyList<LoadedKnowledgeDoc> LoadedDocuments => _loadedMeta;

    public string DocsSummaryText => _loadedMeta.Count == 0
        ? "База Docs/ не найдена"
        : $"Docs: {_loadedMeta.Count} ({_loadedMeta.Count(d => d.FileName.StartsWith("skills/", StringComparison.OrdinalIgnoreCase))} скиллов)";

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
            "bone_mapping_spec.md",
            "daz_agent_api_ref.txt",
            "skills/daz_cross_gen_clothing.md",
            "skills/daz_morphs_and_faces.md",
            "skills/daz_animation_and_mocap.md",
            "skills/blender_modkit_rigging.md",
            "skills/max_cloth_and_skin.md",
            "skills/modkit_qa_and_textures.md"
        };

        foreach (var relPath in targetFiles)
        {
            foreach (var dir in searchDirs)
            {
                var candidate = Path.Combine(dir, relPath.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(candidate)) continue;

                var content = File.ReadAllText(candidate, Encoding.UTF8);
                _docsCache[relPath] = content;
                _loadedMeta.Add(new LoadedKnowledgeDoc(relPath, candidate, content.Length));
                break;
            }
        }
    }

    public string BuildCopilotSystemPrompt(
        CopilotContext context,
        PipelineManifest? activeManifest,
        AppSettings settings,
        bool isAgentLoopEnabled = false,
        string? latestSceneSnapshot = null,
        string? latestUserPrompt = null,
        IReadOnlyList<AgentHandoffNote>? handoffs = null)
    {
        if (_docsCache.Count == 0)
        {
            Reload(settings);
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Ты — профильный Агент-Помощник [{GetAgentTitle(context)}] внутри системы Universal 3D Hub.");
        sb.AppendLine("В каждый момент активен только ты; остальные помощники отключены, а импортом/экспортом между программами управляет Universal 3D Hub.");
        sb.AppendLine("Отвечай по-русски, кратко и по делу. Если нужен скрипт — выдавай готовый блок кода:");
        sb.AppendLine("- Blender 4.2–5.x: ```python (bpy + undo_push)");
        sb.AppendLine("- 3ds Max 2024+: ```pymxs (import pymxs; rt = pymxs.runtime; with pymxs.undo)");
        sb.AppendLine("- DAZ Studio: ```daz (строгий ES5: var/function без let/const/=>; есть Scene, App, ContentMgr, hubPrint, hubData)");
        sb.AppendLine();
        sb.AppendLine($"Станция: {FormatContextDescription(context)}.");
        sb.AppendLine($"Риггинг: TwistMerge={settings.ForceMergeTwistToParent}, Pec1to1={settings.PreservePectoralBones}, KeepAnatomical={settings.ExportAnatomicalMeshes}, ExportMorphs={settings.ExportMorphs}, MaxInf={settings.MaxBoneInfluencesPerVertex}.");

        if (isAgentLoopEnabled)
        {
            AppendAgentToolsPrompt(sb, context);
        }

        if (handoffs is { Count: > 0 })
        {
            sb.AppendLine();
            sb.AppendLine("=== ЭСТАФЕТА ОТ ПРЕДЫДУЩИХ АГЕНТОВ (HANDOFF) ===");
            foreach (var h in handoffs.TakeLast(4))
            {
                sb.AppendLine($"- [{h.Timestamp}] {h.FromAgent} -> {h.ToAgent}: {h.Summary}");
            }
        }

        if (!string.IsNullOrWhiteSpace(latestSceneSnapshot))
        {
            sb.AppendLine();
            sb.AppendLine($"=== СНИМОК ТЕКУЩЕЙ СЦЕНЫ / ПРОЕКТА ({context}) ===");
            sb.AppendLine(latestSceneSnapshot.Length <= 4800
                ? latestSceneSnapshot
                : latestSceneSnapshot[..4800] + "\n...[снимок сокращен]");
        }

        if (activeManifest is not null)
        {
            sb.AppendLine();
            sb.AppendLine("=== MANIFEST.JSON ===");
            sb.AppendLine(JsonSerializer.Serialize(new
            {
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
        sb.AppendLine("=== РЕЛЕВАНТНЫЕ СКИЛЛЫ И ПРАВИЛА (КОМПАКТНЫЙ КОНТЕКСТ) ===");
        AppendContextScopedDocs(sb, context, isAgentLoopEnabled, latestUserPrompt);

        return sb.ToString();
    }

    private static void AppendAgentToolsPrompt(StringBuilder sb, CopilotContext context)
    {
        sb.AppendLine();
        switch (context)
        {
            case CopilotContext.DAZ:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА DAZ STUDIO (ВЫЗОВ ИНСТРУМЕНТОВ С UNDO) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены: ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Поиск .duf/.dsa в Content Library: ```agent_tool\n{\"tool\":\"search_library\",\"query\":\"elf ear\"}\n```");
                sb.AppendLine("3) Изменить морфы/масштаб/кости: ```agent_tool\n{\"tool\":\"set_morphs\",\"target\":\"Genesis8Female\",\"morphs\":[{\"name\":\"Scale\",\"value\":0.75}]}\n```");
                sb.AppendLine("4) Загрузить .duf и привязать (Fit To): ```agent_tool\n{\"tool\":\"load_and_fit\",\"path\":\"...\",\"target\":\"Genesis8Female\",\"fitTo\":true}\n```");
                sb.AppendLine("5) Поза и ключевые кадры (30 fps): ```agent_tool\n{\"tool\":\"pose_and_keyframe\",\"target\":\"Genesis8Female\",\"keyframes\":[{\"frame\":0,\"bone\":\"lForearmBend\",\"YRotate\":-45}]}\n```");
                sb.AppendLine("6) Импорт .fbx / .bvh (Mixamo) / .obj: ```agent_tool\n{\"tool\":\"import_3d_file\",\"path\":\"D:/anim.bvh\"}\n```");
                sb.AppendLine("7) Произвольный ES5-код: ```agent_tool\n{\"tool\":\"exec_daz\",\"code\":\"...\"}\n```");
                sb.AppendLine("8) Предложить передачу эстафеты в другую программу: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                sb.AppendLine("Правила: не угадывай пути и имена морфов (вызови inspect_scene / search_library). Когда готово — ответь без agent_tool.");
                break;

            case CopilotContext.Blender:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА BLENDER (ВЫЗОВ ИНСТРУМЕНТОВ С UNDO) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены Blender (меши, кости, UV, группы, >4 весов): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Готовые действия Blender (с Undo):");
                sb.AppendLine("   - Лимит весов до 4 + нормализация: ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"limit_weights_and_normalize\",\"limit\":4}\n```");
                sb.AppendLine("   - Очистка суффиксов костей .001+: ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"cleanup_bone_suffixes\"}\n```");
                sb.AppendLine("   - Добавить UV1 (Lightmap): ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"ensure_uv1_lightmap\"}\n```");
                sb.AppendLine("   - Импорт / экспорт ModKit FBX: ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"export_modkit_fbx\",\"path\":\"D:/out.fbx\"}\n```");
                sb.AppendLine("3) Произвольный bpy-скрипт (с Undo): ```agent_tool\n{\"tool\":\"exec_blender\",\"code\":\"import bpy\\n...\"}\n```");
                sb.AppendLine("4) Запросить передачу эстафеты в Max / ModKit / DAZ через Hub: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"ModKit\",\"reason\":\"...\"}\n```");
                sb.AppendLine("Сначала проверяй сцену через inspect_scene. Когда задача решена — ответь кратко без agent_tool.");
                break;

            case CopilotContext.Max3ds:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА 3DS MAX (ВЫЗОВ ИНСТРУМЕНТОВ С UNDO) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены 3ds Max (объекты, Skin bone_Limit, материалы): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Готовые действия 3ds Max (с Undo):");
                sb.AppendLine("   - Лимит Skin до 4 костей: ```agent_tool\n{\"tool\":\"max_action\",\"action\":\"set_skin_bone_limit\",\"limit\":4}\n```");
                sb.AppendLine("   - ResetXForm + Pivot (0,0,0): ```agent_tool\n{\"tool\":\"max_action\",\"action\":\"reset_xform_and_pivot\"}\n```");
                sb.AppendLine("   - Импорт / экспорт FBX (cm, Z-Up): ```agent_tool\n{\"tool\":\"max_action\",\"action\":\"export_fbx\",\"path\":\"D:/out.fbx\"}\n```");
                sb.AppendLine("3) Произвольный pymxs-скрипт: ```agent_tool\n{\"tool\":\"exec_max\",\"code\":\"import pymxs\\nrt = pymxs.runtime\\n...\"}\n```");
                sb.AppendLine("4) Запросить передачу эстафеты через Hub: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"ModKit\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.ModKit:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА INZOI MODKIT (QA-ИНСПЕКТОР И УПАКОВКА UE5) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг:");
                sb.AppendLine("1) Полный аудит FBX, костей, слотов и текстур: ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Конвертация текстур в UE5 PBR (_D, DirectX _N, _ORM): ```agent_tool\n{\"tool\":\"convert_textures_ue5\"}\n```");
                sb.AppendLine("3) Финальная сборка и проверка пакета в ModKitProjectsDir: ```agent_tool\n{\"tool\":\"prepare_modkit_package\"}\n```");
                sb.AppendLine("4) Если нужна правка сетки/весов/UV1 в 3D-редакторе — передать эстафету: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                break;

            default:
                sb.AppendLine("=== РЕЖИМ ДИСПЕТЧЕРА UNIVERSAL 3D HUB ===");
                sb.AppendLine("Можешь запросить чтение текущего состояния через ```agent_tool\n{\"tool\":\"inspect_scene\"}\n``` или передачу эстафеты в DAZ / Blender / Max3ds / ModKit.");
                break;
        }
    }

    private void AppendContextScopedDocs(
        StringBuilder sb,
        CopilotContext context,
        bool isAgentLoopEnabled,
        string? latestUserPrompt)
    {
        var promptLower = (latestUserPrompt ?? string.Empty).ToLowerInvariant();
        var wantsAnim = ContainsAny(promptLower, "аним", "ключ", "кадр", "bvh", "mixamo", "mocap", "поз", "pose", "anim", "frame");
        var wantsMorph = ContainsAny(promptLower, "морф", "уш", "карлик", "рост", "лиц", "эмоц", "глаз", "morph", "ear", "dwarf", "scale", "face");
        var wantsClothing = ContainsAny(promptLower, "одежд", "волос", "генит", "фит", "надет", "подгон", "cloth", "hair", "genital", "fit", "duf", "transfer", "переслать", "блендер");

        if (context == CopilotContext.DAZ)
        {
            var anySpecific = wantsAnim || wantsMorph || wantsClothing;
            if (!anySpecific || wantsClothing)
                AppendDocSection(sb, "skills/daz_cross_gen_clothing.md", 2200);
            if (!anySpecific || wantsMorph)
                AppendDocSection(sb, "skills/daz_morphs_and_faces.md", 2200);
            if (!anySpecific || wantsAnim)
                AppendDocSection(sb, "skills/daz_animation_and_mocap.md", 2400);

            if (!isAgentLoopEnabled || ContainsAny(promptLower, "скрипт", "код", "dsa", "exec_daz"))
            {
                AppendDocSection(sb, "daz_agent_api_ref.txt", 2500);
            }
            return;
        }

        if (context == CopilotContext.Blender)
        {
            AppendDocSection(sb, "skills/blender_modkit_rigging.md", 2400);
            AppendDocSection(sb, "skills/modkit_qa_and_textures.md", 1800);
            if (!isAgentLoopEnabled || ContainsAny(promptLower, "скрипт", "код", "bpy", "exec"))
            {
                AppendDocSection(sb, "api_examples_ref.txt", 2600);
            }
            return;
        }

        if (context == CopilotContext.Max3ds)
        {
            AppendDocSection(sb, "skills/max_cloth_and_skin.md", 2400);
            AppendDocSection(sb, "skills/blender_modkit_rigging.md", 1800);
            if (!isAgentLoopEnabled || ContainsAny(promptLower, "скрипт", "код", "pymxs", "cloth", "skin"))
            {
                AppendDocSection(sb, "api_examples_ref.txt", 2400);
            }
            return;
        }

        if (context == CopilotContext.ModKit)
        {
            AppendDocSection(sb, "skills/modkit_qa_and_textures.md", 2400);
            AppendDocSection(sb, "modkit_rules.md", 3800);
            AppendDocSection(sb, "bone_mapping_spec.md", 1800);
            return;
        }

        // General Hub Dispatcher
        AppendDocSection(sb, "skills/blender_modkit_rigging.md", 1800);
        AppendDocSection(sb, "skills/modkit_qa_and_textures.md", 1800);
        AppendDocSection(sb, "skills/daz_cross_gen_clothing.md", 1600);
        if (wantsAnim) AppendDocSection(sb, "skills/daz_animation_and_mocap.md", 1600);
        if (wantsMorph) AppendDocSection(sb, "skills/daz_morphs_and_faces.md", 1600);
        AppendDocSection(sb, "bone_mapping_spec.md", 1800);
    }

    private static string GetAgentTitle(CopilotContext context) => context switch
    {
        CopilotContext.DAZ => "DAZ Studio",
        CopilotContext.Blender => "Blender",
        CopilotContext.Max3ds => "Autodesk 3ds Max",
        CopilotContext.ModKit => "inZOI ModKit",
        _ => "Диспетчер Universal 3D Hub"
    };

    private static bool ContainsAny(string text, params string[] needles)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        foreach (var needle in needles)
        {
            if (text.Contains(needle, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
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
        CopilotContext.DAZ => "DAZ Studio (Genesis 1/2/3/8/9, Y-Up, сантиметры, ContentMgr, морфы, анимация, .dsa)",
        CopilotContext.Blender => "Blender 4.x / 5.x (bpy, Z-Up, armature_nodetype='NULL', Vertex Groups <= 4, UV1, UCX_)",
        CopilotContext.Max3ds => "Autodesk 3ds Max 2024+ (pymxs, сантиметры, Z-Up, Skin bone_Limit=4, Cloth)",
        CopilotContext.ModKit => "inZOI ModKit / Unreal Engine 5 (root в 0,0,0, макс. 4 кости, DirectX _N, _ORM, слоты MI_)",
        _ => "Диспетчер маршрута DAZ <-> Blender <-> 3ds Max <-> inZOI ModKit"
    };
}
