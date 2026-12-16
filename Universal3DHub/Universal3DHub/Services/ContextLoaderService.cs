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

    // Без UnsafeRelaxedJsonEscaping кириллица уходит в промпт как \u0412\u0435..., модель читает хуже,
    // а токенов на русском тексте тратится примерно втрое больше.
    private static readonly JsonSerializerOptions PromptJsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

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
            "skills/modkit_qa_and_textures.md",
            "skills/creative_animation_timeline.md",
            "skills/creative_morphs_shapekeys.md",
            "skills/creative_materials_nodes.md",
            "skills/creative_lighting_hdri.md",
            "skills/creative_audio_lipsync.md",
            "skills/creative_posing_mirror.md",
            "skills/creative_proportions_fantasy.md",
            "skills/ue5_rigging_and_materials.md",
            "skills/unity_humanoid_and_urp.md"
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
        sb.AppendLine($"Ты — единый сквозной 3D-Копилот и профильный напарник [{GetAgentTitle(context)}] внутри системы Universal 3D Hub.");
        sb.AppendLine("Ты не только помогаешь с экспортом/конвертацией, но и полноценно создаешь анимацию, морфинг, позы, материалы/свет/звук и применяешь плагины прямо в активной программе.");
        sb.AppendLine("В каждый момент активен только ты; при переходе в другой редактор память проекта (CreativeContext) сохраняется, а старый мост отключается для экономии 8 ГБ VRAM.");
        sb.AppendLine("Отвечай по-русски, кратко и по делу. Выдавай код строго для ТЕКУЩЕЙ активной станции:");
        sb.AppendLine("- Blender 4.2–5.2: ```python (bpy + undo_push; без use_auto_smooth; Principled 'Specular IOR Level')");
        sb.AppendLine("- 3ds Max 2024+: ```pymxs (import pymxs; rt = pymxs.runtime; with pymxs.undo)");
        sb.AppendLine("- DAZ Studio: ```daz (строгий ES5: var/function без let/const/=>; есть Scene, App, ContentMgr, hubPrint, hubData)");
        sb.AppendLine("- Unreal Engine 5: ```ue5 (import unreal + unreal.ScopedEditorTransaction)");
        sb.AppendLine("- Unity Editor: ```csharp (UnityEditor C# скрипт или Unity action)");
        sb.AppendLine();
        sb.AppendLine($"Станция: {FormatContextDescription(context)}.");
        sb.AppendLine($"Риггинг и текстуры: TargetProfile={settings.TextureProfile}, TwistMerge={settings.ForceMergeTwistToParent}, Pec1to1={settings.PreservePectoralBones}, KeepAnatomical={settings.ExportAnatomicalMeshes}, ExportMorphs={settings.ExportMorphs}, MaxInf={settings.MaxBoneInfluencesPerVertex}.");

        if (isAgentLoopEnabled)
        {
            AppendAgentToolsPrompt(sb, context);
        }

        if (handoffs is { Count: > 0 })
        {
            sb.AppendLine();
            sb.AppendLine("=== ЭСТАФЕТА ОТ ПРЕДЫДУЩИХ СТАНЦИЙ (HANDOFF) ===");
            foreach (var h in handoffs.TakeLast(5))
            {
                sb.AppendLine($"- [{h.Timestamp}] {h.FromAgent} -> {h.ToAgent}: {h.Summary}");
            }
        }

        if (activeManifest?.CreativeContext is not null && !IsCreativeContextEmpty(activeManifest.CreativeContext))
        {
            sb.AppendLine();
            sb.AppendLine("=== ОБЩАЯ ТВОРЧЕСКАЯ ПАМЯТЬ ПРОЕКТА (CREATIVE CONTEXT) ===");
            sb.AppendLine(JsonSerializer.Serialize(activeManifest.CreativeContext, PromptJsonOptions));
        }

        if (!string.IsNullOrWhiteSpace(latestSceneSnapshot))
        {
            sb.AppendLine();
            sb.AppendLine($"=== СНИМОК ТЕКУЩЕЙ СЦЕНЫ / ПЛАГИНОВ / РЕСУРСОВ ({context}) ===");
            sb.AppendLine(latestSceneSnapshot.Length <= 5200
                ? latestSceneSnapshot
                : latestSceneSnapshot[..5200] + "\n...[снимок сокращен]");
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
            }, PromptJsonOptions));
        }

        sb.AppendLine();
        sb.AppendLine("=== РЕЛЕВАНТНЫЕ СКИЛЛЫ И ПРАВИЛА (КОМПАКТНЫЙ КОНТЕКСТ) ===");
        AppendContextScopedDocs(sb, context, isAgentLoopEnabled, latestUserPrompt);

        return sb.ToString();
    }

    private static bool IsCreativeContextEmpty(CreativeContextState cc) =>
        string.IsNullOrWhiteSpace(cc.CurrentGoal)
        && cc.AppliedMorphsAndShapeKeys.Count == 0
        && cc.AnimationAndPoseNotes.Count == 0
        && cc.MaterialAndLightingEdits.Count == 0
        && cc.StationWorkLog.Count == 0
        && cc.DiscoveredPluginsByStation.Count == 0;

    private static void AppendAgentToolsPrompt(StringBuilder sb, CopilotContext context)
    {
        sb.AppendLine();
        switch (context)
        {
            case CopilotContext.DAZ:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА DAZ STUDIO (ВЫЗОВ ИНСТРУМЕНТОВ С UNDO) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены (активные морфы, материалы, кости, плагины, ключи): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Мгновенный поиск морфов/модификаторов НА ЗАГРУЖЕННОЙ ФИГУРЕ (используй ПЕРВЫМ при поиске морфа!): ```agent_tool\n{\"tool\":\"search_morphs\",\"query\":\"ear\"}\n```");
                sb.AppendLine("3) Поиск .duf/.dsa в личных библиотеках DAZ по словам (с опциональными фильтрами `category`, `generation`, `gender`): ```agent_tool\n{\"tool\":\"search_library\",\"query\":\"elf ear\",\"category\":\"morph\",\"generation\":\"G8\"}\n```");
                sb.AppendLine("4) Изменить морфы/масштаб/кости: ```agent_tool\n{\"tool\":\"set_morphs\",\"target\":\"Genesis8Female\",\"morphs\":[{\"name\":\"Scale\",\"value\":0.75}]}\n```");
                sb.AppendLine("5) Загрузить .duf и привязать (Fit To): ```agent_tool\n{\"tool\":\"load_and_fit\",\"path\":\"...\",\"target\":\"Genesis8Female\",\"fitTo\":true}\n```");
                sb.AppendLine("6) Поза и ключевые кадры (30 fps): ```agent_tool\n{\"tool\":\"pose_and_keyframe\",\"target\":\"Genesis8Female\",\"keyframes\":[{\"frame\":0,\"bone\":\"lForearmBend\",\"YRotate\":-45}]}\n```");
                sb.AppendLine("7) Импорт .fbx / .bvh (Mixamo) / .obj: ```agent_tool\n{\"tool\":\"import_3d_file\",\"path\":\"D:/anim.bvh\"}\n```");
                sb.AppendLine("8) Визуальная QA-проверка 4 ракурсов (OpenGL Viewport + VLM): ```agent_tool\n{\"tool\":\"render_qa_check\",\"focus\":\"проверь посадку и позу\"}\n```");
                sb.AppendLine("9) Геометрическая QA-валидация (полы, NaN, материалы, кости): ```agent_tool\n{\"tool\":\"validate_scene_qa\"}\n```");
                sb.AppendLine("10) Произвольный ES5-код (материалы, свет Iray, звук WAV, плагины): ```agent_tool\n{\"tool\":\"exec_daz\",\"code\":\"...\"}\n```");
                sb.AppendLine("11) Передать эстафету (Blender / Max3ds / ModKit / Unreal / Unity): ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                sb.AppendLine("Правила: для поиска морфов/модификаторов на фигуре используй search_morphs (мгновенно), а search_library — только для поиска .duf/.dsa файлов! Для простого поворота фигуры используй pose_and_keyframe или set_morphs за 1 шаг.");
                break;

            case CopilotContext.Blender:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА BLENDER 4.2–5.2 (ВЫЗОВ ИНСТРУМЕНТОВ С UNDO) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены (меши, Shape Keys, аддоны, материалы, экшены, весовые группы): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Творческие и риг-действия Blender (с Undo):");
                sb.AppendLine("   - Изменить/анимировать Shape Keys: ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"set_shape_keys\",\"target\":\"Mesh\",\"shapes\":{\"Smile\":1.0},\"frame\":15}\n```");
                sb.AppendLine("   - Поза и ключ кости: ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"pose_bone_keyframe\",\"keyframes\":[{\"bone\":\"lowerarm_l\",\"frame\":10,\"rotationDeg\":[35,0,0]}]}\n```");
                sb.AppendLine("   - Настроить материал Principled BSDF: ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"assign_pbr_material\",\"material\":\"MI_Eye\",\"emissionColor\":[0.9,0.05,0.02],\"emissionStrength\":2.5}\n```");
                sb.AppendLine("   - Лимит весов + нормализация: ```agent_tool\n{\"tool\":\"blender_action\",\"action\":\"limit_weights_and_normalize\",\"limit\":4}\n```");
                sb.AppendLine("   - Очистка суффиксов .001+ / UV1: action=`cleanup_bone_suffixes` или `ensure_uv1_lightmap`");
                sb.AppendLine("   - Экспорт FBX: action=`export_modkit_fbx`, `export_ue5_fbx` или `export_unity_fbx` с `path`");
                sb.AppendLine("3) Быстрый авто-рендер 4 ракурсов + VLM-проверка (Workbench): ```agent_tool\n{\"tool\":\"render_qa_check\",\"focus\":\"проверь геометрию, одежду и позу\"}\n```");
                sb.AppendLine("4) Геометрический QA-аудит (`unmappedBones`, NaN матриц, материалы, `BVHTree` клиппинг, стопы на полу): ```agent_tool\n{\"tool\":\"validate_scene_qa\"}\n```");
                sb.AppendLine("5) Произвольный bpy-скрипт (аддоны, анимация, модификаторы, HDRI, VSE звук): ```agent_tool\n{\"tool\":\"exec_blender\",\"code\":\"import bpy\\n...\"}\n```");
                sb.AppendLine("6) Запросить передачу эстафеты в Unreal / Unity / ModKit / DAZ / Max3ds: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Unreal\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.Max3ds:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА 3DS MAX (ВЫЗОВ ИНСТРУМЕНТОВ С UNDO) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг, пока задача не решена:");
                sb.AppendLine("1) Снимок сцены 3ds Max (объекты, Skin, Morpher, плагины, материалы, таймлайн): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Готовые действия 3ds Max (с Undo):");
                sb.AppendLine("   - Лимит Skin до 4 костей: ```agent_tool\n{\"tool\":\"max_action\",\"action\":\"set_skin_bone_limit\",\"limit\":4}\n```");
                sb.AppendLine("   - Изменить Morpher каналы: ```agent_tool\n{\"tool\":\"max_action\",\"action\":\"set_morpher_channels\",\"channels\":{\"Smile\":85}}\n```");
                sb.AppendLine("   - ResetXForm + Pivot(0,0,0) / Export FBX: action=`reset_xform_and_pivot` или `export_fbx`");
                sb.AppendLine("3) Произвольный pymxs-скрипт: ```agent_tool\n{\"tool\":\"exec_max\",\"code\":\"import pymxs\\nrt = pymxs.runtime\\n...\"}\n```");
                sb.AppendLine("4) Запросить передачу эстафеты: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Unreal\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.ModKit:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА INZOI MODKIT (QA-ИНСПЕКТОР И УПАКОВКА UE5) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг:");
                sb.AppendLine("1) Полный аудит FBX, костей, слотов и текстур: ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Конвертация текстур в UE5 PBR (_D, DirectX _N, _ORM): ```agent_tool\n{\"tool\":\"convert_textures_ue5\"}\n```");
                sb.AppendLine("3) Финальная сборка и проверка пакета в ModKitProjectsDir: ```agent_tool\n{\"tool\":\"prepare_modkit_package\"}\n```");
                sb.AppendLine("4) Передать эстафету в Blender / DAZ / Unreal / Unity: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.Unreal:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА UNREAL ENGINE 5 (PYTHON LIVE BRIDGE :17348) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг:");
                sb.AppendLine("1) Снимок сцены и Content Browser UE5 (акторы, SkeletalMeshes, морфы, плагины): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Конвертация текстур в стандарт UE5 (_D, DirectX _N, _ORM): ```agent_tool\n{\"tool\":\"convert_textures_ue5\"}\n```");
                sb.AppendLine("3) Действия в открытом редакторе UE5 (с ScopedEditorTransaction Undo):");
                sb.AppendLine("   - Импорт FBX: ```agent_tool\n{\"tool\":\"ue5_action\",\"action\":\"import_fbx\",\"path\":\"D:/out.fbx\",\"destinationPath\":\"/Game/Imported/Characters\",\"skeletal\":true,\"importMorphs\":true}\n```");
                sb.AppendLine("   - Импорт PBR текстур: ```agent_tool\n{\"tool\":\"ue5_action\",\"action\":\"import_textures_ue5\",\"texturesDir\":\"D:/tex\",\"destinationPath\":\"/Game/Imported/Textures\"}\n```");
                sb.AppendLine("   - Создать MaterialInstance: ```agent_tool\n{\"tool\":\"ue5_action\",\"action\":\"create_material_instance\",\"name\":\"MI_Hero\",\"parentMaterial\":\"/Game/M_Base\",\"textures\":{\"BaseColor\":\"/Game/Imported/Textures/T_Hero_D\"}}\n```");
                sb.AppendLine("4) Произвольный unreal Python-код: ```agent_tool\n{\"tool\":\"exec_ue5\",\"code\":\"import unreal\\n...\"}\n```");
                sb.AppendLine("5) Передать эстафету: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                break;

            case CopilotContext.Unity:
                sb.AppendLine("=== АВТО-ЦИКЛ АГЕНТА UNITY (HUMANOID / URP / HDRP BRIDGE :17349) ===");
                sb.AppendLine("Выводи РОВНО ОДИН блок ```agent_tool за шаг:");
                sb.AppendLine("1) Снимок сцены Unity (Render Pipeline URP/HDRP, Animators/Humanoid, BlendShapes, пакеты): ```agent_tool\n{\"tool\":\"inspect_scene\"}\n```");
                sb.AppendLine("2) Конвертация текстур под Unity (_Albedo, OpenGL _Normal БЕЗ инверсии Y, _MaskMap [R=Metal, G=AO, A=Smoothness]): ```agent_tool\n{\"tool\":\"convert_textures_unity\"}\n```");
                sb.AppendLine("3) Действия в открытом редакторе Unity:");
                sb.AppendLine("   - Импорт FBX как Humanoid (scale 0.01): ```agent_tool\n{\"tool\":\"unity_action\",\"action\":\"import_fbx_humanoid\",\"path\":\"D:/out.fbx\",\"assetPath\":\"Assets/Imported/Character.fbx\",\"humanoid\":true,\"globalScale\":0.01}\n```");
                sb.AppendLine("   - Настроить URP/HDRP материал: ```agent_tool\n{\"tool\":\"unity_action\",\"action\":\"setup_urp_hdrp_material\",\"materialPath\":\"Assets/Imported/M_Hero.mat\",\"albedoPath\":\"Assets/Imported/Textures/T_Hero_Albedo.png\"}\n```");
                sb.AppendLine("   - Установить BlendShape: ```agent_tool\n{\"tool\":\"unity_action\",\"action\":\"set_blendshapes\",\"target\":\"Hero\",\"shape\":\"Smile\",\"weight\":85}\n```");
                sb.AppendLine("4) Передать эстафету: ```agent_tool\n{\"tool\":\"request_hub_handoff\",\"to\":\"Blender\",\"reason\":\"...\"}\n```");
                break;

            default:
                sb.AppendLine("=== РЕЖИМ ДИСПЕТЧЕРА UNIVERSAL 3D HUB ===");
                sb.AppendLine("Можешь запросить снимок через ```agent_tool\n{\"tool\":\"inspect_scene\"}\n``` или передачу эстафеты в DAZ / Blender / Max3ds / ModKit / Unreal / Unity.");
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
        var wantsAnim = ContainsAny(promptLower, "аним", "ключ", "кадр", "bvh", "mixamo", "mocap", "таймлайн", "anim", "frame");
        var wantsPose = ContainsAny(promptLower, "поз", "зеркал", "pose", "mirror", "rest");
        var wantsMorph = ContainsAny(promptLower, "морф", "уш", "карлик", "гигант", "рост", "лиц", "эмоц", "клык", "вампир", "shapekey", "shape key", "blendshape", "morph", "ear", "dwarf", "scale", "face");
        var wantsMat = ContainsAny(promptLower, "материал", "шейдер", "текстур", "pbr", "node", "emission", "iray", "rough", "normal", "maskmap", "orm");
        var wantsLight = ContainsAny(promptLower, "свет", "hdri", "ламп", "освещ", "light", "world", "render");
        var wantsAudio = ContainsAny(promptLower, "звук", "аудио", "wav", "голос", "липсинк", "lipsync", "sound", "audio");
        var wantsClothing = ContainsAny(promptLower, "одежд", "волос", "генит", "фит", "надет", "подгон", "cloth", "hair", "genital", "fit", "duf", "transfer", "переслать", "блендер");

        // Творческие скиллы подгружаем точечно по намерению пользователя (экономия токенов под 8 ГБ VRAM)
        if (wantsAnim) AppendDocSection(sb, "skills/creative_animation_timeline.md", 2000);
        if (wantsPose) AppendDocSection(sb, "skills/creative_posing_mirror.md", 2000);
        if (wantsMorph)
        {
            AppendDocSection(sb, "skills/creative_morphs_shapekeys.md", 1900);
            if (ContainsAny(promptLower, "карлик", "гигант", "уш", "клык", "вампир", "рост", "dwarf", "ear"))
                AppendDocSection(sb, "skills/creative_proportions_fantasy.md", 2200);
        }
        if (wantsMat) AppendDocSection(sb, "skills/creative_materials_nodes.md", 1900);
        if (wantsLight) AppendDocSection(sb, "skills/creative_lighting_hdri.md", 1800);
        if (wantsAudio) AppendDocSection(sb, "skills/creative_audio_lipsync.md", 1800);

        if (context == CopilotContext.DAZ)
        {
            var anySpecific = wantsAnim || wantsMorph || wantsClothing || wantsPose || wantsMat || wantsLight || wantsAudio;
            if (!anySpecific || wantsClothing)
                AppendDocSection(sb, "skills/daz_cross_gen_clothing.md", 2000);
            if (!anySpecific || wantsMorph)
                AppendDocSection(sb, "skills/daz_morphs_and_faces.md", 2000);
            if (!anySpecific || wantsAnim)
                AppendDocSection(sb, "skills/daz_animation_and_mocap.md", 2000);

            if (!isAgentLoopEnabled || ContainsAny(promptLower, "скрипт", "код", "dsa", "exec_daz"))
                AppendDocSection(sb, "daz_agent_api_ref.txt", 2400);
            return;
        }

        if (context == CopilotContext.Blender)
        {
            AppendDocSection(sb, "skills/blender_modkit_rigging.md", 2200);
            if (!wantsMat && !wantsAnim && !wantsMorph && !wantsPose)
                AppendDocSection(sb, "skills/modkit_qa_and_textures.md", 1600);
            if (!isAgentLoopEnabled || ContainsAny(promptLower, "скрипт", "код", "bpy", "exec"))
                AppendDocSection(sb, "api_examples_ref.txt", 2400);
            return;
        }

        if (context == CopilotContext.Max3ds)
        {
            AppendDocSection(sb, "skills/max_cloth_and_skin.md", 2200);
            AppendDocSection(sb, "skills/blender_modkit_rigging.md", 1600);
            if (!isAgentLoopEnabled || ContainsAny(promptLower, "скрипт", "код", "pymxs", "cloth", "skin"))
                AppendDocSection(sb, "api_examples_ref.txt", 2200);
            return;
        }

        if (context == CopilotContext.ModKit)
        {
            AppendDocSection(sb, "skills/modkit_qa_and_textures.md", 2200);
            AppendDocSection(sb, "modkit_rules.md", 3400);
            AppendDocSection(sb, "bone_mapping_spec.md", 1600);
            return;
        }

        if (context == CopilotContext.Unreal)
        {
            AppendDocSection(sb, "skills/ue5_rigging_and_materials.md", 2800);
            AppendDocSection(sb, "skills/modkit_qa_and_textures.md", 1600);
            return;
        }

        if (context == CopilotContext.Unity)
        {
            AppendDocSection(sb, "skills/unity_humanoid_and_urp.md", 2800);
            AppendDocSection(sb, "bone_mapping_spec.md", 1400);
            return;
        }

        // General Hub Dispatcher
        AppendDocSection(sb, "skills/blender_modkit_rigging.md", 1600);
        AppendDocSection(sb, "skills/ue5_rigging_and_materials.md", 1500);
        AppendDocSection(sb, "skills/unity_humanoid_and_urp.md", 1500);
        AppendDocSection(sb, "bone_mapping_spec.md", 1600);
    }

    private static string GetAgentTitle(CopilotContext context) => context switch
    {
        CopilotContext.DAZ => "DAZ Studio",
        CopilotContext.Blender => "Blender 4.2–5.2",
        CopilotContext.Max3ds => "Autodesk 3ds Max",
        CopilotContext.ModKit => "inZOI ModKit",
        CopilotContext.Unreal => "Unreal Engine 5",
        CopilotContext.Unity => "Unity URP/HDRP",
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
        CopilotContext.DAZ => "DAZ Studio (Genesis 1/2/3/8/9, Y-Up, см, морфы, позы, таймлайн 30fps, материалы Iray, .dsa)",
        CopilotContext.Blender => "Blender 4.2–5.2 (bpy, Shape Keys, Pose Mode, Principled BSDF, VSE аудио, Z-Up, UV1, UCX_)",
        CopilotContext.Max3ds => "Autodesk 3ds Max 2024+ (pymxs, см, Z-Up, Skin bone_Limit=4, Morpher, Cloth)",
        CopilotContext.ModKit => "inZOI ModKit / UE5 Base (root в 0,0,0, макс. 4 кости, DirectX _N, _ORM, слоты MI_)",
        CopilotContext.Unreal => "Unreal Engine 5 (UE5_Mannequin/MetaHuman, Z-Up см, 4–8 весов, DirectX _N, _ORM, ue5_live_bridge.py :17348)",
        CopilotContext.Unity => "Unity URP/HDRP (UnityHumanoid Mecanim, Y-Up метры scale=0.01, OpenGL _Normal БЕЗ инверсии Y, _MaskMap, UnityLiveBridge.cs :17349)",
        _ => "Единый диспетчер маршрута DAZ <-> Blender 5.2 <-> 3ds Max <-> ModKit / UE5 / Unity"
    };
}
