# Пакет задачи T-111

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-111",
  "turn": "agent",
  "base": "409b0d8",
  "round": 11,
  "bounces": 0,
  "updated": "2026-12-17T13:45:00-08:00",
  "instructions_for_next_agent": [
    "1. Обязательно начинайте сессию с чтения AGENTS.md и handoff/STATE.json.",
    "2. Выполняйте строго 1–2 атомарных шага за раз (максимум 1–2 файла кода за шаг).",
    "3. Соблюдайте ограничения движков: строго ES5 для Scripts/*.dsa (запрещены let, const, =>, шаблонные строки `...`), явный undo во всех 3D-редакторах и корректные координатные оси станций.",
    "4. После завершения шага обновите handoff/STATE.json (переведите status выполненного шага в 'done', установите следующий task, сохраняйте turn = 'agent' или 'gemini'), прогоните 'dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64' и 'dotnet test Universal3DHub/Universal3DHub.sln -c Release' (и pwsh tools/verify.ps1) и сообщите пользователю о готовности к коммиту/проверке на Windows."
  ],
  "steps": [
    {
      "id": "T-101",
      "title": "DAZ Studio: export_fbx и расширенный inspect_scene",
      "status": "done",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5 (без let, const, =>, `...`). Добавить action='export_fbx' через App.getExportMgr() (DzFbxExporter, FBX Binary, без камер/света, с морфами, учёт осей DAZ +Y up, в beginUndo/acceptUndo/cancelUndo) и расширить inspectCurrentScene (inspect_scene) списком ненулевых морфов (nonZeroMorphs) и проверкой свежести daz_heartbeat.txt (heartbeat).",
      "acceptance": "ES5-проверка (нет let/const/=>/`), dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64, dotnet test Universal3DHub/Universal3DHub.sln -c Release, pwsh tools/verify.ps1"
    },
    {
      "id": "T-102",
      "title": "3ds Max: capture_qa_views (4 ракурса PNG)",
      "status": "done",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить action='capture_qa_views' (захват 4 ракурсов вьюпорта front/side_r/back/top_3q в PNG в outputDir с возвратом путей для VLM, учёт +Z up в 3ds Max, pymxs.undo / восстановление камеры и ракурса в try/finally).",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-103",
      "title": "Unreal Engine 5: export_fbx и capture_qa_views",
      "status": "done",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='export_fbx' (unreal.AssetExportTask + unreal.ExporterFBX без диалогов, в ScopedEditorTransaction, координаты +Z up / см) и action='capture_qa_views' (захват 3–4 ракурсов уровня в PNG через Slate post-tick callback с восстановлением положения камеры).",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-104",
      "title": "Unity Editor: capture_qa_views, export_fbx и validate_unity_asset",
      "status": "done",
      "files": [
        "Scripts/UnityLiveBridge.cs"
      ],
      "requirements": "Без добавления команды exec! Реализовать action='capture_qa_views' (скрытая Camera -> RenderTexture -> PNG в +Y up с DestroyImmediate в finally), action='export_fbx' (через reflection UnityEditor.Formats.Fbx.Exporter с понятным статусом при отсутствии пакета, Undo для сцены) и action='validate_unity_asset' (проверка SkinnedMeshRenderer, Humanoid Avatar, Missing Scripts, розовых/InternalErrorShader материалов).",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release, проверка отсутствия exec в Scripts/UnityLiveBridge.cs"
    },
    {
      "id": "T-105",
      "title": "C# Матрица StationCapabilities и fallback через Blender headless",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub/Models/StationCapabilities.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Создать StationCapabilities для 6 станций (SupportsExec, SupportsDirectExportFbx, SupportsCaptureQaViews, UpAxis, ForwardAxis, UnitScaleCm) и добавить в LiveBridgeService прозрачный fallback через Blender headless (--background), если станция не поддерживает операцию напрямую.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-106",
      "title": "C# Конвейер prepare_modkit_package и modkit_qa_report.json",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs"
      ],
      "requirements": "Добавить PrepareModKitPackageAsync (prepare_modkit_package) по Docs/modkit_rules.md: проверка/подготовка костей InzoiBase, <=4 веса + Normalize All, root в (0,0,0), UV1, UCX_, проверка/конвертация текстур _D/_N DirectX/_ORM с сохранением modkit_qa_report.json.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-107",
      "title": "C# Интеграция инструментов в AiCopilotViewModel и ContextLoaderService",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs",
        "Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs"
      ],
      "requirements": "Зарегистрировать agent_tool: export_station_fbx, validate_unity_asset, prepare_modkit_package, расширенный capture_qa_views; подмешивать StationCapabilities только активной станции в системный промпт Копилота.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-108",
      "title": "Документация AGENTS.md и актуализация скиллов Docs/skills/*",
      "status": "done",
      "files": [
        "AGENTS.md",
        "Docs/skills/ue5_rigging_and_materials.md",
        "Docs/skills/unity_humanoid_and_urp.md",
        "Docs/skills/modkit_qa_and_textures.md"
      ],
      "requirements": "Актуализировать таблицы инструментов/возможностей в AGENTS.md и скиллах UE5/Unity/ModKit (без изменения общего числа документов 20 и скиллов 16).",
      "acceptance": "dotnet test -c Release (включая ContextLoader_LoadsAll20KnowledgeDocumentsIncluding16Skills)"
    },
    {
      "id": "T-109",
      "title": "Юнит-тесты StationCapabilities, ModKit QA и ES5-линтер для DAZ",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub.Tests/StationCapabilitiesAndModKitTests.cs",
        "Universal3DHub/Universal3DHub.Tests/DazScriptEs5LinterTests.cs"
      ],
      "requirements": "Добавить тесты на StationCapabilities и fallback, тесты на prepare_modkit_package (коллизии, DirectX-нормали, отчёт) и автоматический тест-линтер синтаксиса ES5 для Scripts/daz_live_exec.dsa (запрет let, const, =>, шаблонных строк `...`).",
      "acceptance": "pwsh tools/verify.ps1 STATUS: PASS (0 warnings, 0 errors, все тесты зелёные)"
    },
    {
      "id": "T-110",
      "title": "DAZ Studio: preflight перед экспортом и detect_generation",
      "status": "done",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5. Добавить action='preflight_export' (скрытие ресниц/бровей/геошеллов, SubD=0, заморозка dForce в beginUndo/acceptUndo) и action='detect_generation' (определение Genesis 1–9 и коллизий имён узлов).",
      "acceptance": "ES5-проверка, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-111",
      "title": "DAZ Studio: extract_materials_spec (Iray в JSON)",
      "status": "awaiting_windows_verify",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5. Добавить action='extract_materials_spec' для экспорта поверхностей Iray (Base Color, Roughness, Metallic, Normal, Cutout Opacity и пути карт) в формат materials_spec.json.",
      "acceptance": "ES5-проверка, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-112",
      "title": "Blender: единый пресетный export_fbx под все 6 станций",
      "status": "pending",
      "files": [
        "Scripts/blender_live_addon.py"
      ],
      "requirements": "Добавить action='export_fbx' с параметром targetEngine/preset (modkit, ue5, unity, daz, max), корректными осями, масштабом, armature_nodetype='NULL' для ModKit и undo_push.",
      "acceptance": "python -m py_compile Scripts/blender_live_addon.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-113",
      "title": "Blender: генераторы коллизий UCX и LOD-уровней",
      "status": "pending",
      "files": [
        "Scripts/blender_ops_modeling.py",
        "Scripts/blender_live_addon.py"
      ],
      "requirements": "Добавить actions 'generate_collision_ucx' (упрощённые выпуклые UCX_<Mesh> для UE5/ModKit) и 'generate_lods' (LOD0/LOD1/LOD2 с защитой Shape Keys и undo_push, без use_auto_smooth).",
      "acceptance": "python -m py_compile Scripts/blender_ops_modeling.py Scripts/blender_live_addon.py, dotnet test -c Release"
    },
    {
      "id": "T-114",
      "title": "3ds Max: apply_materials_spec и extract_materials_spec",
      "status": "pending",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить actions 'apply_materials_spec' и 'extract_materials_spec' для PhysicalMaterial (текстуры _D/_N/_ORM, параметры PBR) с pymxs.undo.",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet test -c Release"
    },
    {
      "id": "T-115",
      "title": "3ds Max: validate_scene_qa и модификаторы оптимизации/пивота",
      "status": "pending",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить action='validate_scene_qa' (лимит весов Skin <= 4, UV1, XForm, нормали) и детерминированные actions 'optimize_mesh_prooptimizer' / 'align_pivot_origin' с pymxs.undo.",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet test -c Release"
    },
    {
      "id": "T-116",
      "title": "UE5: import_animation_fbx и авто-флаги текстур/масок",
      "status": "pending",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='import_animation_fbx' на указанный Skeleton и в import_textures_ue5 / apply_materials_spec проставлять sRGB=False, TC_Masks (_ORM), TC_Normalmap (_N), BLEND_Masked в ScopedEditorTransaction.",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet test -c Release"
    },
    {
      "id": "T-117",
      "title": "UE5: validate_ue5_asset и extract_materials_spec",
      "status": "pending",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='validate_ue5_asset' (PhysicsAsset, Lightmap UV1, пустые слоты материалов, перебор слотов) и action='extract_materials_spec' для MaterialInstance.",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet test -c Release"
    },
    {
      "id": "T-118",
      "title": "Unity: Humanoid bone remapping, import_animation_clip, Prefab и волосы/кожа",
      "status": "pending",
      "files": [
        "Scripts/UnityLiveBridge.cs"
      ],
      "requirements": "Без exec! Расширить import_fbx_humanoid маппингом костей из bone_mapping.json в HumanDescription, добавить 'import_animation_clip', 'create_prefab_from_selection' (коллайдер/LODGroup) и профили Alpha Clip/Double-Sided.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release, проверка отсутствия exec"
    },
    {
      "id": "T-119",
      "title": "C# Сквозной конвертер материалов и PBR-карт между 6 станциями",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Services/TexturePipelineService.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Добавить конвертацию OpenGL<->DirectX Y-flip, SpecGloss<->MetalRough и упаковку/распаковку _ORM <-> Unity _MaskMap для кросс-станционного переноса materials_spec.json.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-120",
      "title": "C# Метаданные AssetProvenance и чекпоинты сцен save/restore",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Models/PipelineManifest.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Добавить AssetProvenance (оси, масштаб, формат нормалей, запечённые морфы) и методы SaveSceneCheckpointAsync / RestoreSceneCheckpointAsync перед длинными рецептами.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-121",
      "title": "C# Диспетчер VRAM-бюджета и progress/heartbeat долгих команд",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Services/LocalAiService.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Обеспечить гарантированную выгрузку LLM/VLM перед тяжёлым шагом UE5/DAZ Iray при включенном профиле 8-12 ГБ VRAM и отслеживание progress/heartbeat без ложных таймаутов.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-122",
      "title": "inZOI ModKit: сверка A-позы/роста Zoi, дескрипторы и обратный разбор",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs",
        "Scripts/blender_worker.py"
      ],
      "requirements": "Добавить проверку роста Zoi (165-175 см), углов A-позы и смещения каблука, генерацию метаданных мода и обратный перенос из ModKit FBX + текстур в Blender/DAZ.",
      "acceptance": "python -m py_compile Scripts/blender_worker.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-123",
      "title": "Интеграция Фазы 2 в Копилот и регрессионные тесты",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs",
        "Universal3DHub/Universal3DHub.Tests/CrossStationExtendedTests.cs"
      ],
      "requirements": "Зарегистрировать новые agent_tool Фазы 2 в Копилоте и добавить полный набор юнит-тестов для материалов, чекпоинтов, VRAM-диспетчера, UCX/LOD и ModKit.",
      "acceptance": "pwsh tools/verify.ps1 STATUS: PASS (0 warnings, 0 errors, все тесты зелёные)"
    }
  ],
  "comment": "T-110 verified PASS on Windows (264/264 tests, 0 warnings, 0 errors). T-111 implemented in Scripts/daz_live_exec.dsa in strict ES5: added read-only action 'extract_materials_spec' exporting Iray/3Delight surface properties (Base Color, Roughness/Glossiness fallback, Metallic, Specular, IOR, Cutout Opacity, Emission, Subsurface, Coat, alphaMode, texture file paths) into materials_spec.json format with clean patch handoff/tasks/T-111/diff.patch relative to T-110; awaiting Windows verify.ps1."
}
```


## Задача

# T-111 — DAZ Studio: `extract_materials_spec` (Iray → JSON)

- **Статус:** `awaiting_windows_verify`
- **База:** `409b0d8` + `T-110` (`Scripts/daz_live_exec.dsa`)
- **Целевые файлы:**
  - `Scripts/daz_live_exec.dsa`
- **Патч поверх `T-110`:** `handoff/tasks/T-111/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-111/diff.patch`)

## Цель
1. Добавить read-only `action="extract_materials_spec"` (алиас `extract_materials`) в `Scripts/daz_live_exec.dsa` (строго ES5):
   - извлечение параметров поверхностей `DzMaterial` / `DzIrayUberMaterial` (`Base Color`, `Roughness` / fallback `1 - Glossiness`, `Metallic`, `Specular`, `IOR`, `Cutout Opacity`, `Subsurface Weight`, `Coat Weight`, `Emission Color`/`Strength`);
   - извлечение абсолютных путей текстур (`textures`: `diffuse`, `roughness`, `metallic`, `normal`, `bump`, `opacity`, `emission`) и сводного списка `textureFiles`;
   - классификация `alphaMode` (`OPAQUE` / `MASK` / `BLEND`), дедупликация с сохранением различных текстур и опциональная запись `materials_spec.json` на диск (`path`/`outputPath`/`specPath`/`outputDir`).

## Критерии приёмки
1. Строгий синтаксис ES5 (без `let`, `const`, `=>`, шаблонных строк `` `...` `` вне комментариев и строковых литералов).
2. `pwsh tools/verify.ps1` возвращает `STATUS: PASS` (0 warnings, 0 errors, 264/264 теста зелёные).



## Исходники


### `Scripts/daz_live_exec.dsa` (4711 строк)

```javascript
// Universal 3D Hub — Two-Way Live Command Executor & Scene Inspector for DAZ Studio (Этап 4–5)
//
// Как работает:
// - Читает команду из %LOCALAPPDATA%/Universal3DHub/LiveBridge/daz_command.json
// - Поддерживает action:
//     * "exec" (по умолчанию) — выполняет код с beginUndo() / acceptUndo() и доступом к Scene, App, ContentMgr, hubPrint, hubData
//     * "inspect_scene" — возвращает JSON-снимок сцены (узлы, фигуры, кости, активные морфы/свойства, таймлайн/FPS)
//     * "search_morphs" — мгновенно ищет загруженные морфы/модификаторы на фигуре в памяти сцены (с фильтром по категории и activeOnly)
//     * "get_active_morphs" — возвращает список всех активных (ненулевых) морфов и свойств на фигуре
//     * "set_morphs" — устанавливает морфы/свойства с clampToLimits, resetOthers и ключеванием по кадрам (frame)
//     * "search_library" — ищет .duf/.dsa файлы в указанных личных библиотеках DAZ (priorityDirs) или ContentMgr
//     * "load_and_fit" / "wardrobe_action" — инвентаризация слоёв (list_attached_items), снятие/скрытие (remove_or_hide_items), надевание и подгонка .duf с компенсацией высоты каблука (equip_and_fit)
//     * "pose_and_keyframe" / "pose_to_pose_animate" — анимация по кадрам/позам (30 FPS, clearRange, интерполяция TCB/Linear, выравнивание стоп по Y=0 при keepFeetOnFloor)
//     * "inspect_scene_spatial" / "fit_pose_to_surface" — пространственный world_bbox анализ и смысловое позирование в сцене (sit_on_object, lie_on_object, bridge_on_floor, stand_on_surface)
//     * "set_surface_material" / "daz_material_swap" — точечная смена материалов Iray/PBR, цвета, прозрачности, карт текстур (DzImageMgr) и material-пресетов .duf (с beginUndo/acceptUndo)
//     * "capture_qa_views" — быстрый OpenGL capture 4 ракурсов (front, side_r, back, top_3q) без нагрузки на Iray/VRAM
//     * "validate_scene_qa" — быстрая проверка сцены DAZ (границы пола, материалы, NaN, кости)
//     * "detect_generation" — определение поколения фигуры (Genesis 1–9) и коллизий имён/меток узлов в сцене
//     * "preflight_export" — предэкспортная подготовка (скрытие ресниц/бровей/геошеллов, SubD=0, заморозка dForce в beginUndo/acceptUndo)
//     * "extract_materials_spec" — экспорт поверхностей Iray (Base Color, Roughness, Metallic, Normal, Cutout Opacity и пути карт) в формат materials_spec.json
//     * "export_fbx" — экспорт сцены/фигуры в FBX Binary через DzFbxExporter (без камер/света, с морфами, в beginUndo/acceptUndo)
// - Записывает результат (id, ok, output, error, data) в daz_result.json
// - В интерактивном режиме открывает окно "Live Watch" с DzTimer (пульс daz_heartbeat.txt).

(function () {

    var TICKS_PER_SECOND = 4800;

    function getBridgeDir() {
        var sLocalApp = (typeof System !== "undefined" && typeof System.getenv === "function")
            ? (System.getenv("LOCALAPPDATA") || "")
            : "";
        if (!sLocalApp) {
            return "";
        }
        var sDir = sLocalApp + "/Universal3DHub/LiveBridge";
        var oDir = new DzDir(sDir);
        if (!oDir.exists()) {
            oDir.mkpath(sDir);
        }
        return sDir;
    }

    function readJsonFile(sPath) {
        var oFile = new DzFile(sPath);
        if (!oFile.open(DzFile.ReadOnly)) return null;
        var sText = oFile.read();
        oFile.close();
        try {
            return JSON.parse(sText);
        } catch (e) {
            return null;
        }
    }

    function writeJsonFile(sPath, oData) {
        var oFile = new DzFile(sPath);
        if (!oFile.open(DzFile.WriteOnly)) return false;
        oFile.write(JSON.stringify(oData, null, 2));
        oFile.close();
        return true;
    }

    function writeHeartbeat(sBridgeDir) {
        var oFile = new DzFile(sBridgeDir + "/daz_heartbeat.txt");
        if (oFile.open(DzFile.WriteOnly)) {
            oFile.write(String(Date.now()));
            oFile.close();
        }
    }

    function readHeartbeatStatus(sBridgeDir) {
        var sDir = sBridgeDir ? String(sBridgeDir) : getBridgeDir();
        if (!sDir) {
            return {
                path: "",
                exists: false,
                lastBeatMs: null,
                ageMs: null,
                alive: false
            };
        }

        var sHbPath = sDir + "/daz_heartbeat.txt";
        var oInfo = new DzFileInfo(sHbPath);
        if (!oInfo.exists()) {
            return {
                path: sHbPath,
                exists: false,
                lastBeatMs: null,
                ageMs: null,
                alive: false
            };
        }

        var oFile = new DzFile(sHbPath);
        var sRaw = "";
        if (oFile.open(DzFile.ReadOnly)) {
            sRaw = String(oFile.read() || "");
            oFile.close();
        }

        var sTrim = sRaw.replace(/^\s+|\s+$/g, "");
        var nLastBeat = sTrim ? parseInt(sTrim, 10) : NaN;
        if (isNaN(nLastBeat)) {
            nLastBeat = null;
        }
        var nAgeMs = (nLastBeat !== null) ? (Date.now() - nLastBeat) : null;
        var bAlive = (nAgeMs !== null && nAgeMs >= 0 && nAgeMs <= 45000);

        return {
            path: sHbPath,
            exists: true,
            lastBeatMs: nLastBeat,
            ageMs: nAgeMs,
            alive: bAlive
        };
    }

    function collectNodeProperties(oNode, nMaxProps) {
        var aProps = [];
        if (!oNode) return aProps;

        var oObj = oNode.getObject();
        var oSeen = {};

        function pushProp(oProp, sSource) {
            if (!oProp || aProps.length >= nMaxProps) return;
            var sName = String(oProp.getName() || "");
            if (!sName || oSeen[sName]) return;
            oSeen[sName] = true;

            var bIsNumeric = (typeof oProp.getValue === "function");
            var vVal = bIsNumeric ? oProp.getValue() : null;
            if (typeof vVal !== "number" && typeof vVal !== "boolean") return;

            var nMin = (typeof oProp.getMin === "function") ? oProp.getMin() : null;
            var nMax = (typeof oProp.getMax === "function") ? oProp.getMax() : null;
            var sPath = (typeof oProp.getPath === "function") ? String(oProp.getPath() || "") : "";
            var sLabel = String(oProp.getLabel() || sName);

            // Приоритизируем ненулевые морфы/трансформации или ключевые свойства
            var bNonDefault = (typeof vVal === "number" && Math.abs(vVal) > 1e-4 && sName !== "Scale");
            aProps.push({
                name: sName,
                label: sLabel,
                path: sPath,
                source: sSource,
                value: vVal,
                min: nMin,
                max: nMax,
                active: bNonDefault
            });
        }

        // 1. Модификаторы / морфы объекта
        if (oObj && typeof oObj.getNumModifiers === "function") {
            var nMods = oObj.getNumModifiers();
            for (var m = 0; m < nMods; m++) {
                var oMod = oObj.getModifier(m);
                if (!oMod) continue;
                var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
                if (oChan) {
                    pushProp(oChan, "morph");
                }
            }
        }

        // 2. Свойства самого узла (Scale, Translate, Rotate и т.д.)
        if (typeof oNode.getNumProperties === "function") {
            var nNodeProps = oNode.getNumProperties();
            for (var p = 0; p < nNodeProps; p++) {
                pushProp(oNode.getProperty(p), "node");
            }
        }

        // Сортируем: сначала активные (ненулевые), затем остальные
        aProps.sort(function (a, b) {
            if (a.active === b.active) return 0;
            return a.active ? -1 : 1;
        });

        if (aProps.length > nMaxProps) {
            aProps = aProps.slice(0, nMaxProps);
        }
        return aProps;
    }

    function collectNodeMaterials(oNode) {
        var aMats = [];
        if (!oNode) return aMats;
        var oObj = oNode.getObject();
        if (!oObj || typeof oObj.getCurrentShape !== "function") return aMats;
        var oShape = oObj.getCurrentShape();
        if (!oShape || typeof oShape.getNumMaterials !== "function") return aMats;
        var nMats = Math.min(oShape.getNumMaterials(), 40);
        for (var i = 0; i < nMats; i++) {
            var oMat = oShape.getMaterial(i);
            if (!oMat) continue;
            var sName = String(oMat.getLabel() || oMat.getName() || "");
            var oDiffMap = (typeof oMat.getColorMap === "function") ? oMat.getColorMap() : null;
            aMats.push({
                name: sName,
                className: String(oMat.className ? oMat.className() : ""),
                diffuseMap: oDiffMap ? String(oDiffMap.getFilename() || "") : ""
            });
        }
        return aMats;
    }

    function collectActivePlugins() {
        var aPlugins = [];
        if (typeof App.getPluginMgr !== "function") return aPlugins;
        var oPluginMgr = App.getPluginMgr();
        if (!oPluginMgr) return aPlugins;
        var nCount = Math.min(oPluginMgr.getNumPlugins(), 80);
        for (var i = 0; i < nCount; i++) {
            var oPlugin = oPluginMgr.getPlugin(i);
            if (!oPlugin) continue;
            var bLoaded = (typeof oPlugin.isLoaded === "function") ? oPlugin.isLoaded() : true;
            if (bLoaded) {
                aPlugins.push(String(oPlugin.getName() || ""));
            }
        }
        return aPlugins;
    }

    function collectSceneNonZeroMorphs(nMaxEntries) {
        var nCap = (nMaxEntries && nMaxEntries > 0) ? nMaxEntries : 150;
        var aMorphs = [];
        var oSeen = {};
        var nTotal = Scene.getNumNodes();

        for (var i = 0; i < nTotal && aMorphs.length < nCap; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode || oNode.inherits("DzBone")) continue;
            var oObj = oNode.getObject();
            if (!oObj || typeof oObj.getNumModifiers !== "function") continue;

            var sNodeName = String(oNode.getName() || "");
            var sNodeLabel = String(oNode.getLabel() || sNodeName);
            var nMods = oObj.getNumModifiers();

            for (var m = 0; m < nMods && aMorphs.length < nCap; m++) {
                var oMod = oObj.getModifier(m);
                if (!oMod) continue;
                var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
                if (!oChan || typeof oChan.getValue !== "function") continue;

                var vVal = oChan.getValue();
                if (typeof vVal !== "number" || Math.abs(vVal) <= 1e-4) continue;

                var sMorphName = String(oChan.getName() || oMod.getName() || "");
                if (!sMorphName) continue;
                var sKey = sNodeName + "::" + sMorphName;
                if (oSeen[sKey]) continue;
                oSeen[sKey] = true;

                aMorphs.push({
                    node: sNodeLabel,
                    nodeName: sNodeName,
                    name: sMorphName,
                    label: String(oChan.getLabel() || sMorphName),
                    path: (typeof oChan.getPath === "function") ? String(oChan.getPath() || "") : "",
                    value: Math.round(vVal * 10000) / 10000,
                    min: (typeof oChan.getMin === "function") ? oChan.getMin() : null,
                    max: (typeof oChan.getMax === "function") ? oChan.getMax() : null
                });
            }
        }

        return aMorphs;
    }

    function inspectCurrentScene(nMaxPropsPerNode, sBridgeDir) {
        var oPrimary = Scene.getPrimarySelection();
        var nStepTicks = (typeof Scene.getTimeStep === "function") ? Scene.getTimeStep() : 160;
        var nFps = nStepTicks > 0 ? Math.round((TICKS_PER_SECOND / nStepTicks) * 100) / 100 : 30;
        var oRange = (typeof Scene.getAnimRange === "function") ? Scene.getAnimRange() : null;
        var nCurTime = (typeof Scene.getTime === "function") ? Scene.getTime() : 0;

        var aNodes = [];
        var nTotal = Scene.getNumNodes();
        var nCap = Math.min(nTotal, 120);

        for (var i = 0; i < nTotal; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode) continue;

            var bSelected = oNode.isSelected();
            var bIsFigure = oNode.inherits("DzFigure") || oNode.inherits("DzSkeleton");
            var bIsBone = oNode.inherits("DzBone");

            // Не перегружаем JSON всеми 170 костями в общем списке — кости выводим отдельно для выбранной фигуры
            if (bIsBone && !bSelected) {
                continue;
            }
            if (aNodes.length >= nCap && !bSelected && !bIsFigure) {
                continue;
            }

            var oParent = oNode.getNodeParent();
            var oFollow = (bIsFigure && typeof oNode.getFollowTarget === "function") ? oNode.getFollowTarget() : null;
            var oPos = oNode.getWSPos();

            var oEntry = {
                name: String(oNode.getName() || ""),
                label: String(oNode.getLabel() || ""),
                className: String(oNode.className ? oNode.className() : ""),
                selected: bSelected,
                visible: oNode.isVisible(),
                isFigure: bIsFigure,
                parent: oParent ? String(oParent.getLabel() || oParent.getName()) : "",
                followTarget: oFollow ? String(oFollow.getLabel() || oFollow.getName()) : "",
                worldPosCm: oPos ? [Math.round(oPos.x * 100) / 100, Math.round(oPos.y * 100) / 100, Math.round(oPos.z * 100) / 100] : [0, 0, 0]
            };

            if (bSelected || oNode === oPrimary || bIsFigure) {
                oEntry.properties = collectNodeProperties(oNode, nMaxPropsPerNode || 60);
                oEntry.materials = collectNodeMaterials(oNode);
            }

            if (bIsFigure && (bSelected || oNode === oPrimary) && typeof oNode.getAllBones === "function") {
                var aBones = oNode.getAllBones();
                var aBoneNames = [];
                var nAnimatedKeys = 0;
                for (var b = 0; b < aBones.length && b < 220; b++) {
                    if (aBones[b]) {
                        aBoneNames.push(String(aBones[b].getName()));
                        if (typeof aBones[b].getXRotControl === "function") {
                            var oXR = aBones[b].getXRotControl();
                            if (oXR && typeof oXR.getNumKeys === "function") {
                                nAnimatedKeys += oXR.getNumKeys();
                            }
                        }
                    }
                }
                oEntry.bones = aBoneNames;
                oEntry.totalBoneKeyframesSampled = nAnimatedKeys;
            }

            aNodes.push(oEntry);
        }

        var aPlugins = collectActivePlugins();
        var aNonZeroMorphs = collectSceneNonZeroMorphs(150);
        var oHeartbeat = readHeartbeatStatus(sBridgeDir);

        return {
            fps: nFps,
            currentFrame: nStepTicks > 0 ? Math.round(nCurTime / nStepTicks) : 0,
            animStartFrame: (oRange && nStepTicks > 0) ? Math.round(oRange.start / nStepTicks) : 0,
            animEndFrame: (oRange && nStepTicks > 0) ? Math.round(oRange.end / nStepTicks) : 30,
            totalNodesInScene: nTotal,
            primarySelection: oPrimary ? String(oPrimary.getLabel() || oPrimary.getName()) : "",
            loadedPluginsCount: aPlugins.length,
            loadedPlugins: aPlugins,
            nonZeroMorphsCount: aNonZeroMorphs.length,
            nonZeroMorphs: aNonZeroMorphs,
            heartbeat: oHeartbeat,
            coordinateSystem: { upAxis: "+Y", forwardAxis: "+Z", unitScaleCm: 1.0 },
            nodes: aNodes
        };
    }

    function tokenizeFilterText(sText) {
        var aRaw = String(sText || "").toLowerCase().replace(/[,;|]+/g, " ").split(/\s+/);
        var aOut = [];
        for (var i = 0; i < aRaw.length; i++) {
            if (aRaw[i]) aOut.push(aRaw[i]);
        }
        return aOut;
    }

    function matchesCategoryPath(sPath, sName, sLabel, aCatTokens) {
        if (!aCatTokens || aCatTokens.length === 0) return true;
        var sCatHay = (sPath + " " + sName + " " + sLabel).toLowerCase();
        var sPathOnly = sPath.toLowerCase();
        var sTargetHay = sPathOnly ? sPathOnly : sCatHay;
        for (var i = 0; i < aCatTokens.length; i++) {
            if (sTargetHay.indexOf(aCatTokens[i]) === -1 && sCatHay.indexOf(aCatTokens[i]) === -1) {
                return false;
            }
        }
        return true;
    }

    function searchNodeMorphs(sTarget, sQuery, nLimit, sCategory, bActiveOnly) {
        var oTarget = findTargetNode(sTarget || "");
        var aCleanTokens = tokenizeFilterText(sQuery || "");
        var aCategoryTokens = tokenizeFilterText(sCategory || "");
        var bOnlyActive = (bActiveOnly === true);

        var nMax = nLimit || 40;
        var aFound = [];
        var oSeen = {};
        var aCandidateNodes = [];

        if (oTarget) {
            aCandidateNodes.push(oTarget);
        }
        var nTotal = Scene.getNumNodes();
        for (var i = 0; i < nTotal; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode || oNode === oTarget) continue;
            if (oNode.inherits("DzFigure") || oNode.inherits("DzSkeleton") || oNode.isSelected()) {
                aCandidateNodes.push(oNode);
            }
        }

        function checkProp(oNode, oProp, sSource) {
            if (!oProp || aFound.length >= nMax) return;
            var sName = String(oProp.getName() || "");
            var sLabel = String(oProp.getLabel() || sName);
            var sPath = (typeof oProp.getPath === "function") ? String(oProp.getPath() || "") : "";
            var sNodeName = String(oNode.getLabel() || oNode.getName() || "");
            var sKey = sNodeName + "::" + sName;
            if (!sName || oSeen[sKey]) return;

            var vVal = (typeof oProp.getValue === "function") ? oProp.getValue() : null;
            var bIsNonDefault = (typeof vVal === "number" && (sName === "Scale" ? Math.abs(vVal - 1.0) > 1e-4 : Math.abs(vVal) > 1e-4));
            if (bOnlyActive && !bIsNonDefault) return;

            if (!matchesCategoryPath(sPath, sName, sLabel, aCategoryTokens)) return;

            var sHay = (sName + " " + sLabel + " " + sPath).toLowerCase();
            var bHit = (aCleanTokens.length === 0);
            if (!bHit) {
                bHit = true;
                for (var k = 0; k < aCleanTokens.length; k++) {
                    if (sHay.indexOf(aCleanTokens[k]) === -1) {
                        bHit = false;
                        break;
                    }
                }
            }
            if (!bHit) return;

            oSeen[sKey] = true;
            aFound.push({
                node: sNodeName,
                name: sName,
                label: sLabel,
                path: sPath,
                source: sSource,
                value: vVal,
                active: bIsNonDefault,
                min: (typeof oProp.getMin === "function") ? oProp.getMin() : null,
                max: (typeof oProp.getMax === "function") ? oProp.getMax() : null
            });
        }

        for (var n = 0; n < aCandidateNodes.length && aFound.length < nMax; n++) {
            var oCand = aCandidateNodes[n];
            var oObj = oCand.getObject();
            if (oObj && typeof oObj.getNumModifiers === "function") {
                var nMods = oObj.getNumModifiers();
                for (var m = 0; m < nMods && aFound.length < nMax; m++) {
                    var oMod = oObj.getModifier(m);
                    if (!oMod) continue;
                    var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
                    if (oChan) checkProp(oCand, oChan, "morph");
                }
            }
            if (typeof oCand.getNumProperties === "function") {
                var nProps = oCand.getNumProperties();
                for (var p = 0; p < nProps && aFound.length < nMax; p++) {
                    checkProp(oCand, oCand.getProperty(p), "node");
                }
            }
        }

        return {
            query: sQuery,
            category: sCategory || "",
            activeOnly: bOnlyActive,
            target: oTarget ? String(oTarget.getLabel() || oTarget.getName()) : "",
            matchCount: aFound.length,
            matches: aFound
        };
    }

    function searchContentLibrary(sQuery, nLimit, aPriorityDirs, sBridgeDir) {
        var oContentMgr = App.getContentMgr();
        if (!oContentMgr && !(aPriorityDirs && aPriorityDirs.length > 0)) {
            return { query: sQuery, error: "ContentMgr недоступен", matches: [] };
        }

        var aTokens = String(sQuery || "").toLowerCase().replace(/[,;|]+/g, " ").split(/\s+/);
        var aCleanTokens = [];
        for (var t = 0; t < aTokens.length; t++) {
            if (aTokens[t]) aCleanTokens.push(aTokens[t]);
        }

        // Собираем корни поиска: если пользователь задал личные библиотеки в Настройках — ищем ТОЛЬКО в них!
        var aSearchRoots = [];
        if (aPriorityDirs instanceof Array) {
            for (var p = 0; p < aPriorityDirs.length; p++) {
                var sCustom = String(aPriorityDirs[p] || "").trim().replace(/\\/g, "/");
                if (sCustom && (new DzDir(sCustom)).exists()) {
                    aSearchRoots.push(sCustom);
                }
            }
        }

        var bUsedPriorityOnly = aSearchRoots.length > 0;
        if (!bUsedPriorityOnly && oContentMgr) {
            var nDirs = oContentMgr.getNumContentDirectories();
            for (var d = 0; d < nDirs; d++) {
                var sMapped = String(oContentMgr.getContentDirectoryPath(d) || "").replace(/\\/g, "/");
                if (sMapped) aSearchRoots.push(sMapped);
            }
        }

        var aMatches = [];
        var nMaxMatches = nLimit || 25;
        var nScanned = 0;
        var nMaxScan = 4000;
        var nStartMs = Date.now();
        var nBudgetMs = 6000;
        var bTimedOut = false;

        for (var r = 0; r < aSearchRoots.length && aMatches.length < nMaxMatches && nScanned < nMaxScan; r++) {
            var sRoot = aSearchRoots[r];
            var aQueue = [""];
            while (aQueue.length > 0 && aMatches.length < nMaxMatches && nScanned < nMaxScan) {
                if ((Date.now() - nStartMs) > nBudgetMs) {
                    bTimedOut = true;
                    break;
                }
                var sRelDir = aQueue.shift();
                var sAbsDir = sRelDir ? (sRoot + "/" + sRelDir) : sRoot;
                var oDir = new DzDir(sAbsDir);
                if (!oDir.exists()) continue;

                var aFiles = oDir.entryList(["*.duf", "*.dsa", "*.dhdm"], DzDir.Files);
                for (var f = 0; f < aFiles.length && aMatches.length < nMaxMatches; f++) {
                    nScanned++;
                    if (sBridgeDir && (nScanned % 250 === 0)) {
                        writeHeartbeat(sBridgeDir);
                    }
                    var sRelFile = sRelDir ? (sRelDir + "/" + aFiles[f]) : aFiles[f];
                    var sLower = sRelFile.toLowerCase();

                    var bHit = (aCleanTokens.length === 0);
                    if (!bHit) {
                        bHit = true;
                        for (var k = 0; k < aCleanTokens.length; k++) {
                            if (sLower.indexOf(aCleanTokens[k]) === -1) {
                                bHit = false;
                                break;
                            }
                        }
                    }

                    if (bHit) {
                        aMatches.push({
                            fileName: aFiles[f],
                            relativePath: sRelFile,
                            fullPath: sRoot + "/" + sRelFile,
                            libraryRoot: sRoot
                        });
                    }
                }

                var aSubDirs = oDir.entryList(DzDir.Dirs | DzDir.NoDotAndDotDot);
                for (var sd = 0; sd < aSubDirs.length; sd++) {
                    var sSubName = aSubDirs[sd];
                    var sSubLower = sSubName.toLowerCase();
                    if (sSubLower === "data" || sSubLower === "runtime" || sSubLower === ".git" || sSubLower === "cloud" || sSubLower === "thumbnails") {
                        continue;
                    }
                    aQueue.push(sRelDir ? (sRelDir + "/" + sSubName) : sSubName);
                }
            }
            if (bTimedOut) break;
        }

        if (sBridgeDir) writeHeartbeat(sBridgeDir);
        return {
            query: sQuery,
            priorityLibrariesUsed: bUsedPriorityOnly,
            searchedRoots: aSearchRoots,
            scannedFiles: nScanned,
            timedOutAt6sCap: bTimedOut,
            matchCount: aMatches.length,
            matches: aMatches
        };
    }

    function normalizeKey(sText) {
        return String(sText || "").toLowerCase().replace(/[\s_]+/g, "");
    }

    function findTargetNode(sQuery) {
        var sQ = String(sQuery || "").trim().toLowerCase();
        var nTotal = Scene.getNumNodes();
        if (sQ) {
            var oPartial = null;
            for (var i = 0; i < nTotal; i++) {
                var oNode = Scene.getNode(i);
                if (!oNode) continue;
                var sName = String(oNode.getName() || "").toLowerCase();
                var sLabel = String(oNode.getLabel() || "").toLowerCase();
                if (sName === sQ || sLabel === sQ) {
                    return oNode;
                }
                if (!oPartial && (sName.indexOf(sQ) !== -1 || sLabel.indexOf(sQ) !== -1)) {
                    oPartial = oNode;
                }
            }
            if (oPartial) return oPartial;
        }

        var oPrimary = Scene.getPrimarySelection();
        if (oPrimary) return oPrimary;

        for (var j = 0; j < nTotal; j++) {
            var oCand = Scene.getNode(j);
            if (!oCand) continue;
            var bSkel = oCand.inherits("DzFigure") || oCand.inherits("DzSkeleton");
            if (bSkel && !oCand.getNodeParent()) {
                return oCand;
            }
        }
        return null;
    }

    function findPropertyOnNode(oNode, sPropQuery) {
        if (!oNode) return null;
        var sRaw = String(sPropQuery || "").trim().toLowerCase();
        var sNorm = normalizeKey(sPropQuery);
        var oObj = oNode.getObject();
        var oPartialMatch = null;

        if (oObj && typeof oObj.getNumModifiers === "function") {
            var nMods = oObj.getNumModifiers();
            for (var m = 0; m < nMods; m++) {
                var oMod = oObj.getModifier(m);
                if (!oMod) continue;
                var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
                if (!oChan) continue;
                var sN = String(oChan.getName() || "").toLowerCase();
                var sL = String(oChan.getLabel() || "").toLowerCase();
                if (sN === sRaw || sL === sRaw || normalizeKey(sN) === sNorm || normalizeKey(sL) === sNorm) {
                    return oChan;
                }
                if (!oPartialMatch && (sN.indexOf(sRaw) !== -1 || sL.indexOf(sRaw) !== -1)) {
                    oPartialMatch = oChan;
                }
            }
        }

        if (typeof oNode.getNumProperties === "function") {
            var nProps = oNode.getNumProperties();
            for (var p = 0; p < nProps; p++) {
                var oProp = oNode.getProperty(p);
                if (!oProp) continue;
                var sPN = String(oProp.getName() || "").toLowerCase();
                var sPL = String(oProp.getLabel() || "").toLowerCase();
                if (sPN === sRaw || sPL === sRaw || normalizeKey(sPN) === sNorm || normalizeKey(sPL) === sNorm) {
                    return oProp;
                }
                if (!oPartialMatch && (sPN.indexOf(sRaw) !== -1 || sPL.indexOf(sRaw) !== -1)) {
                    oPartialMatch = oProp;
                }
            }
        }
        return oPartialMatch;
    }

    function runSetMorphsAction(oPayload, hubPrint) {
        var oTarget = findTargetNode(oPayload.target || "");
        if (!oTarget) {
            throw new Error("Не найдена целевая фигура или узел в сцене DAZ.");
        }

        var aItems = [];
        if (oPayload.morphs instanceof Array) {
            aItems = oPayload.morphs;
        } else if (oPayload.morphs && typeof oPayload.morphs === "object") {
            for (var sKey in oPayload.morphs) {
                if (oPayload.morphs.hasOwnProperty(sKey)) {
                    aItems.push({ name: sKey, value: oPayload.morphs[sKey] });
                }
            }
        } else if (oPayload.name !== undefined && oPayload.value !== undefined) {
            aItems.push({ name: oPayload.name, value: oPayload.value, bone: oPayload.bone || "" });
        }

        if (aItems.length === 0) {
            throw new Error("Не переданы морфы или свойства (поле morphs пустое).");
        }

        var bDefaultClamp = (oPayload.clampToLimits !== false);
        var bResetOthers = (oPayload.resetOthers === true || oPayload.reset_others === true);
        var nStep = (typeof Scene.getTimeStep === "function") ? Scene.getTimeStep() : 160;
        if (nStep <= 0) nStep = 160;

        var nGlobalFrame = (oPayload.frame !== undefined && oPayload.frame !== null && isFinite(Number(oPayload.frame)))
            ? Number(oPayload.frame)
            : null;
        var nMaxFrame = (nGlobalFrame !== null && nGlobalFrame > 0) ? nGlobalFrame : 0;
        for (var kf = 0; kf < aItems.length; kf++) {
            var oKfItem = aItems[kf];
            if (oKfItem && oKfItem.frame !== undefined && oKfItem.frame !== null && isFinite(Number(oKfItem.frame))) {
                var nItemF = Number(oKfItem.frame);
                if (nItemF > nMaxFrame) nMaxFrame = nItemF;
            }
        }

        if (nMaxFrame > 0 && typeof Scene.getAnimRange === "function" && typeof Scene.setAnimRange === "function") {
            var oRange = Scene.getAnimRange();
            var nNeedEnd = Math.round(nMaxFrame * nStep);
            if (oRange && oRange.end < nNeedEnd) {
                Scene.setAnimRange(new DzTimeRange(oRange.start, nNeedEnd));
                hubPrint("Диапазон анимации расширен до кадра " + nMaxFrame);
            }
        }

        var aApplied = [];
        var aClamped = [];
        var aReset = [];
        var aMissing = [];
        var oAppliedPropNames = {};

        for (var i = 0; i < aItems.length; i++) {
            var oItem = aItems[i];
            if (!oItem || !oItem.name) continue;
            var oNode = oTarget;
            if (oItem.bone && typeof oTarget.findBone === "function") {
                var oBone = oTarget.findBone(String(oItem.bone));
                if (oBone) oNode = oBone;
            }
            var oProp = findPropertyOnNode(oNode, String(oItem.name));
            if (!oProp || typeof oProp.setValue !== "function") {
                aMissing.push(String(oItem.name));
                continue;
            }

            var nVal = Number(oItem.value);
            if (!isFinite(nVal)) {
                aMissing.push(String(oItem.name));
                continue;
            }

            var bItemClamp = (oItem.clampToLimits !== undefined) ? (oItem.clampToLimits !== false) : bDefaultClamp;
            if (bItemClamp) {
                var nOrig = nVal;
                var nPropMin = (typeof oProp.getMin === "function") ? oProp.getMin() : null;
                var nPropMax = (typeof oProp.getMax === "function") ? oProp.getMax() : null;
                if (nPropMin !== null && nPropMax !== null && isFinite(nPropMin) && isFinite(nPropMax) && nPropMax > nPropMin) {
                    if (nVal < nPropMin) nVal = nPropMin;
                    if (nVal > nPropMax) nVal = nPropMax;
                }
                if (oPayload.clampMin !== undefined && oPayload.clampMin !== null && isFinite(Number(oPayload.clampMin))) {
                    var nCMin = Number(oPayload.clampMin);
                    if (nVal < nCMin) nVal = nCMin;
                }
                if (oPayload.clampMax !== undefined && oPayload.clampMax !== null && isFinite(Number(oPayload.clampMax))) {
                    var nCMax = Number(oPayload.clampMax);
                    if (nVal > nCMax) nVal = nCMax;
                }
                if (Math.abs(nVal - nOrig) > 1e-6) {
                    aClamped.push(String(oProp.getName()) + ": " + nOrig + " -> " + nVal);
                }
            }

            var nItemFrame = (oItem.frame !== undefined && oItem.frame !== null && isFinite(Number(oItem.frame)))
                ? Number(oItem.frame)
                : nGlobalFrame;
            if (nItemFrame !== null) {
                var nTime = Math.round(nItemFrame * nStep);
                oProp.setValue(nTime, nVal);
            } else {
                oProp.setValue(nVal);
            }

            var sPropKey = String(oNode.getName() || "") + "::" + String(oProp.getName() || "");
            oAppliedPropNames[sPropKey] = true;

            var sDone = String(oNode.getLabel() || oNode.getName()) + "." + String(oProp.getLabel() || oProp.getName()) + " = " + nVal + (nItemFrame !== null ? (" @f" + nItemFrame) : "");
            aApplied.push(sDone);
            hubPrint("Применено: " + sDone);
        }

        if (bResetOthers) {
            var oTargetObj = oTarget.getObject();
            if (oTargetObj && typeof oTargetObj.getNumModifiers === "function") {
                var nMods = oTargetObj.getNumModifiers();
                for (var m = 0; m < nMods; m++) {
                    var oMod = oTargetObj.getModifier(m);
                    if (!oMod || !oMod.inherits("DzMorph")) continue;
                    var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
                    if (!oChan || typeof oChan.getValue !== "function" || typeof oChan.setValue !== "function") continue;
                    var sChanKey = String(oTarget.getName() || "") + "::" + String(oChan.getName() || "");
                    if (oAppliedPropNames[sChanKey]) continue;
                    var vCur = oChan.getValue();
                    if (typeof vCur === "number" && Math.abs(vCur) > 1e-4) {
                        if (nGlobalFrame !== null) {
                            oChan.setValue(Math.round(nGlobalFrame * nStep), 0.0);
                        } else {
                            oChan.setValue(0.0);
                        }
                        aReset.push(String(oChan.getName()));
                    }
                }
            }
        }

        return {
            target: String(oTarget.getLabel() || oTarget.getName()),
            applied: aApplied,
            clamped: aClamped,
            reset: aReset,
            notFound: aMissing
        };
    }

    function runLoadAndFitAction(oPayload, hubPrint) {
        var sPath = String(oPayload.path || "").trim();
        if (!sPath || !(new DzFileInfo(sPath)).exists()) {
            throw new Error("Файл не найден: " + sPath);
        }
        var oContentMgr = App.getContentMgr();
        if (!oContentMgr) {
            throw new Error("ContentMgr недоступен.");
        }

        var oTarget = findTargetNode(oPayload.target || "");
        if (oTarget) {
            Scene.selectAllNodes(false);
            oTarget.select(true);
        }

        var nBefore = Scene.getNumNodes();
        var bOk = oContentMgr.openFile(sPath, true);
        if (!bOk) {
            throw new Error("ContentMgr.openFile вернул false для " + sPath);
        }

        var bFit = (oPayload.fitTo !== false);
        var nAfter = Scene.getNumNodes();
        var aLoaded = [];
        var aFitted = [];

        for (var i = nBefore; i < nAfter; i++) {
            var oNew = Scene.getNode(i);
            if (!oNew) continue;
            var sNewLabel = String(oNew.getLabel() || oNew.getName());
            aLoaded.push(sNewLabel);
            if (bFit && oTarget && oNew !== oTarget && oNew.inherits("DzFigure") && typeof oNew.setFollowTarget === "function") {
                oNew.setFollowTarget(oTarget);
                aFitted.push(sNewLabel + " -> " + String(oTarget.getLabel() || oTarget.getName()));
                hubPrint("Fit To: " + sNewLabel + " -> " + String(oTarget.getLabel() || oTarget.getName()));
            }
        }

        hubPrint("Загружено объектов: " + aLoaded.length);
        return {
            path: sPath,
            target: oTarget ? String(oTarget.getLabel() || oTarget.getName()) : "",
            loadedNodes: aLoaded,
            fittedFigures: aFitted
        };
    }

    function clearControlKeysInRange(oCtrl, nStartTicks, nEndTicks) {
        if (!oCtrl || typeof oCtrl.getNumKeys !== "function" || typeof oCtrl.getKeyTime !== "function") {
            return 0;
        }
        var nRemoved = 0;
        var nTotalKeys = oCtrl.getNumKeys();
        for (var k = nTotalKeys - 1; k >= 0; k--) {
            var nT = oCtrl.getKeyTime(k);
            if (nT >= nStartTicks - 1 && nT <= nEndTicks + 1) {
                if (typeof oCtrl.deleteKeys === "function") {
                    oCtrl.deleteKeys(k, k);
                    nRemoved++;
                } else if (typeof oCtrl.removeKey === "function") {
                    oCtrl.removeKey(k);
                    nRemoved++;
                }
            }
        }
        return nRemoved;
    }

    function applyDazControlInterpolation(oCtrl, nTime, sInterp) {
        if (!oCtrl || !sInterp) return false;
        if (typeof oCtrl.getKeyIndex !== "function" || typeof oCtrl.setKeyInterpolation !== "function") {
            return false;
        }
        var nIdx = oCtrl.getKeyIndex(nTime);
        if (nIdx < 0) return false;

        var sMode = String(sInterp).toLowerCase();
        var vInterp = null;
        if (typeof DzFloatProperty !== "undefined") {
            if (sMode === "linear" && DzFloatProperty.LINEAR_INTERP !== undefined) vInterp = DzFloatProperty.LINEAR_INTERP;
            else if (sMode === "constant" && DzFloatProperty.CONSTANT_INTERP !== undefined) vInterp = DzFloatProperty.CONSTANT_INTERP;
            else if (DzFloatProperty.TCB_INTERP !== undefined) vInterp = DzFloatProperty.TCB_INTERP;
        }
        if (vInterp === null) {
            vInterp = (sMode === "linear") ? 1 : ((sMode === "constant") ? 2 : 0);
        }
        oCtrl.setKeyInterpolation(nIdx, vInterp);
        return true;
    }

    function applyDazBoneAxisValue(oNode, sAxisProp, nTime, nVal, sInterp, aAppliedList) {
        var oCtrl = findPropertyOnNode(oNode, sAxisProp);
        if (!oCtrl || typeof oCtrl.setValue !== "function") return false;
        oCtrl.setValue(nTime, nVal);
        if (sInterp) {
            applyDazControlInterpolation(oCtrl, nTime, sInterp);
        }
        aAppliedList.push(oCtrl);
        return true;
    }

    function runPoseAndKeyframeAction(oPayload, hubPrint) {
        var oTarget = findTargetNode(oPayload.target || "");
        if (!oTarget) {
            throw new Error("Не найден целевой персонаж или узел для позирования/анимации.");
        }

        var nFps = (oPayload.fps !== undefined && isFinite(Number(oPayload.fps)) && Number(oPayload.fps) > 0)
            ? Number(oPayload.fps)
            : 30;
        if (oPayload.fps !== undefined && typeof Scene.setTimeStep === "function") {
            Scene.setTimeStep(Math.round(TICKS_PER_SECOND / nFps));
        }

        var nStep = (typeof Scene.getTimeStep === "function") ? Scene.getTimeStep() : Math.round(TICKS_PER_SECOND / nFps);
        if (nStep <= 0) nStep = 160;

        var sInterp = String(oPayload.interpolation || "").trim();
        var bClearRange = (oPayload.clearRange === true || oPayload.resetRange === true);
        var bKeepFeetOnFloor = (oPayload.keepFeetOnFloor === true);
        var nFloorYCm = (typeof oPayload.floorZ === "number" && isFinite(oPayload.floorZ))
            ? (oPayload.floorZ * 100.0)
            : ((typeof oPayload.floorYCm === "number" && isFinite(oPayload.floorYCm)) ? oPayload.floorYCm : 0.0);

        // Собираем список записей (поддержка keyframes[], frames[], poses[], startPose/endPose или плоского объекта)
        var aKeys = [];
        var aRawSeq = null;
        if (oPayload.poses instanceof Array && oPayload.poses.length > 0) {
            aRawSeq = oPayload.poses;
        } else if (oPayload.frames instanceof Array && oPayload.frames.length > 0) {
            aRawSeq = oPayload.frames;
        } else if ((oPayload.startPose && typeof oPayload.startPose === "object") || (oPayload.endPose && typeof oPayload.endPose === "object")) {
            aRawSeq = [];
            if (oPayload.startPose && typeof oPayload.startPose === "object") {
                var oStartClone = { frame: oPayload.startPose.frame !== undefined ? oPayload.startPose.frame : 0 };
                for (var sSk in oPayload.startPose) {
                    if (oPayload.startPose.hasOwnProperty(sSk) && sSk !== "frame") oStartClone[sSk] = oPayload.startPose[sSk];
                }
                aRawSeq.push(oStartClone);
            }
            if (oPayload.endPose && typeof oPayload.endPose === "object") {
                var oEndClone = { frame: oPayload.endPose.frame !== undefined ? oPayload.endPose.frame : 30 };
                for (var sEk in oPayload.endPose) {
                    if (oPayload.endPose.hasOwnProperty(sEk) && sEk !== "frame") oEndClone[sEk] = oPayload.endPose[sEk];
                }
                aRawSeq.push(oEndClone);
            }
        }

        if (aRawSeq !== null) {
            for (var p = 0; p < aRawSeq.length; p++) {
                var oPoseItem = aRawSeq[p];
                if (!oPoseItem || typeof oPoseItem !== "object") continue;
                var nPoseFrame = Number(oPoseItem.frame !== undefined ? oPoseItem.frame : (p * 15));

                if (oPoseItem.rootLocation instanceof Array && oPoseItem.rootLocation.length === 3) {
                    aKeys.push({
                        frame: nPoseFrame,
                        properties: {
                            XTranslate: Number(oPoseItem.rootLocation[0]),
                            YTranslate: Number(oPoseItem.rootLocation[1]),
                            ZTranslate: Number(oPoseItem.rootLocation[2])
                        }
                    });
                }

                if (oPoseItem.bones instanceof Array) {
                    for (var bi = 0; bi < oPoseItem.bones.length; bi++) {
                        var oBoneArrItem = oPoseItem.bones[bi];
                        if (!oBoneArrItem || typeof oBoneArrItem !== "object" || !oBoneArrItem.bone) continue;
                        var oArrCopy = { frame: oBoneArrItem.frame !== undefined ? oBoneArrItem.frame : nPoseFrame, bone: oBoneArrItem.bone };
                        if (oBoneArrItem.rotationDeg instanceof Array && oBoneArrItem.rotationDeg.length === 3) {
                            oArrCopy.XRotate = Number(oBoneArrItem.rotationDeg[0]);
                            oArrCopy.YRotate = Number(oBoneArrItem.rotationDeg[1]);
                            oArrCopy.ZRotate = Number(oBoneArrItem.rotationDeg[2]);
                        }
                        for (var sBak in oBoneArrItem) {
                            if (oBoneArrItem.hasOwnProperty(sBak) && sBak !== "rotationDeg" && sBak !== "frame" && sBak !== "bone") {
                                oArrCopy[sBak] = oBoneArrItem[sBak];
                            }
                        }
                        aKeys.push(oArrCopy);
                    }
                } else if (oPoseItem.bones && typeof oPoseItem.bones === "object") {
                    for (var sBoneKey in oPoseItem.bones) {
                        if (!oPoseItem.bones.hasOwnProperty(sBoneKey)) continue;
                        var vBoneSpec = oPoseItem.bones[sBoneKey];
                        if (vBoneSpec instanceof Array && vBoneSpec.length === 3) {
                            aKeys.push({
                                frame: nPoseFrame,
                                bone: sBoneKey,
                                XRotate: Number(vBoneSpec[0]),
                                YRotate: Number(vBoneSpec[1]),
                                ZRotate: Number(vBoneSpec[2])
                            });
                        } else if (vBoneSpec && typeof vBoneSpec === "object") {
                            var oCopy = { frame: nPoseFrame, bone: sBoneKey };
                            if (vBoneSpec.rotationDeg instanceof Array && vBoneSpec.rotationDeg.length === 3) {
                                oCopy.XRotate = Number(vBoneSpec.rotationDeg[0]);
                                oCopy.YRotate = Number(vBoneSpec.rotationDeg[1]);
                                oCopy.ZRotate = Number(vBoneSpec.rotationDeg[2]);
                            }
                            for (var sBk in vBoneSpec) {
                                if (vBoneSpec.hasOwnProperty(sBk) && sBk !== "rotationDeg") {
                                    oCopy[sBk] = vBoneSpec[sBk];
                                }
                            }
                            aKeys.push(oCopy);
                        }
                    }
                } else {
                    aKeys.push(oPoseItem);
                }
            }
        } else if (oPayload.keyframes instanceof Array) {
            aKeys = oPayload.keyframes;
        } else {
            aKeys = [oPayload];
        }

        var nMinFrame = null;
        var nMaxFrame = 0;
        var oDistinctFramesMap = {};
        var aDistinctFrames = [];

        for (var k = 0; k < aKeys.length; k++) {
            var nF = Number(aKeys[k].frame || 0);
            if (!isFinite(nF)) nF = 0;
            if (nMinFrame === null || nF < nMinFrame) nMinFrame = nF;
            if (nF > nMaxFrame) nMaxFrame = nF;
            if (!oDistinctFramesMap[nF]) {
                oDistinctFramesMap[nF] = true;
                aDistinctFrames.push(nF);
            }
        }
        if (nMinFrame === null) nMinFrame = 0;
        aDistinctFrames.sort(function (a, b) { return a - b; });

        if (nMaxFrame > 0 && typeof Scene.getAnimRange === "function" && typeof Scene.setAnimRange === "function") {
            var oRange = Scene.getAnimRange();
            var nNeedEnd = Math.round(nMaxFrame * nStep);
            if (oRange && oRange.end < nNeedEnd) {
                Scene.setAnimRange(new DzTimeRange(oRange.start, nNeedEnd));
                hubPrint("Диапазон анимации расширен до кадра " + nMaxFrame);
            }
        }

        if (bClearRange) {
            var nStartTicks = Math.round(nMinFrame * nStep);
            var nEndTicks = Math.round(nMaxFrame * nStep);
            var nRemoved = 0;
            var aClearedNodes = {};
            for (var c = 0; c < aKeys.length; c++) {
                var oClearTarget = oTarget;
                if (aKeys[c] && aKeys[c].bone) {
                    var oCb = (typeof oTarget.findBone === "function") ? oTarget.findBone(String(aKeys[c].bone)) : null;
                    if (oCb) oClearTarget = oCb;
                }
                var sCk = String(oClearTarget.getName() || "");
                if (aClearedNodes[sCk]) continue;
                aClearedNodes[sCk] = true;
                var aRotNames = ["XRotate", "YRotate", "ZRotate", "XTranslate", "YTranslate", "ZTranslate"];
                for (var rn = 0; rn < aRotNames.length; rn++) {
                    var oClearCtrl = findPropertyOnNode(oClearTarget, aRotNames[rn]);
                    if (oClearCtrl) nRemoved += clearControlKeysInRange(oClearCtrl, nStartTicks, nEndTicks);
                }
            }
            if (nRemoved > 0 && hubPrint) {
                hubPrint("Очищено старых ключей в диапазоне " + nMinFrame + ".." + nMaxFrame + ": " + nRemoved);
            }
        }

        var aSkipKeys = { target: true, frame: true, bone: true, action: true, id: true, tool: true, properties: true, label: true, fps: true, interpolation: true, clearRange: true, resetRange: true, keepFeetOnFloor: true, floorZ: true, floorYCm: true };
        var nAppliedCount = 0;
        var aErrors = [];
        var aTouchedControls = [];

        for (var i = 0; i < aKeys.length; i++) {
            var oEntry = aKeys[i];
            if (!oEntry) continue;
            var nFrame = Number(oEntry.frame || 0);
            var nTime = Math.round(nFrame * nStep);

            var oNode = oTarget;
            if (oEntry.bone) {
                if (typeof oTarget.findBone === "function") {
                    var oFoundBone = oTarget.findBone(String(oEntry.bone));
                    oNode = oFoundBone || findTargetNode(String(oEntry.bone));
                } else {
                    oNode = findTargetNode(String(oEntry.bone));
                }
                if (!oNode) {
                    aErrors.push("Кость не найдена: " + oEntry.bone);
                    continue;
                }
            }

            if (oEntry.rotationDeg instanceof Array && oEntry.rotationDeg.length === 3) {
                var aAxes = ["XRotate", "YRotate", "ZRotate"];
                for (var ax = 0; ax < 3; ax++) {
                    if (applyDazBoneAxisValue(oNode, aAxes[ax], nTime, Number(oEntry.rotationDeg[ax]), sInterp, aTouchedControls)) {
                        nAppliedCount++;
                    }
                }
            }

            var oPropsMap = (oEntry.properties && typeof oEntry.properties === "object") ? oEntry.properties : oEntry;
            for (var sProp in oPropsMap) {
                if (!oPropsMap.hasOwnProperty(sProp) || aSkipKeys[sProp] || sProp === "rotationDeg") continue;
                var vRaw = oPropsMap[sProp];
                if (typeof vRaw !== "number") continue;

                var oCtrl = findPropertyOnNode(oNode, sProp);
                if (!oCtrl || typeof oCtrl.setValue !== "function") {
                    aErrors.push(String(oNode.getName()) + "." + sProp);
                    continue;
                }
                oCtrl.setValue(nTime, Number(vRaw));
                if (sInterp) {
                    applyDazControlInterpolation(oCtrl, nTime, sInterp);
                }
                aTouchedControls.push(oCtrl);
                nAppliedCount++;
            }
        }

        var aFloorAdjustments = [];
        if (bKeepFeetOnFloor) {
            var aCheckNodes = [oTarget];
            var aShoes = collectAttachedWardrobeItems(oTarget, "shoes");
            for (var sh = 0; sh < aShoes.length; sh++) {
                if (aShoes[sh].visible) aCheckNodes.push(aShoes[sh].nodeRef);
            }
            var oYCtrl = (typeof oTarget.getYPosControl === "function") ? oTarget.getYPosControl() : findPropertyOnNode(oTarget, "YTranslate");
            var nPrevTime = (typeof Scene.getTime === "function") ? Scene.getTime() : 0;
            for (var df = 0; df < aDistinctFrames.length; df++) {
                var nFr = aDistinctFrames[df];
                var nFrTime = Math.round(nFr * nStep);
                if (typeof Scene.setTime === "function") {
                    Scene.setTime(nFrTime);
                }
                if (typeof processEvents === "function") {
                    processEvents();
                }
                var nMinY = measureMinWorldYCm(aCheckNodes);
                if (nMinY !== null && Math.abs(nMinY - nFloorYCm) > 0.1 && oYCtrl && typeof oYCtrl.getValue === "function" && typeof oYCtrl.setValue === "function") {
                    var nDelta = nFloorYCm - nMinY;
                    var nCurY = oYCtrl.getValue(nFrTime);
                    oYCtrl.setValue(nFrTime, nCurY + nDelta);
                    if (sInterp) {
                        applyDazControlInterpolation(oYCtrl, nFrTime, sInterp);
                    }
                    aFloorAdjustments.push({ frame: nFr, deltaCm: Math.round(nDelta * 100) / 100 });
                }
            }
            if (typeof Scene.setTime === "function") {
                Scene.setTime(nPrevTime);
            }
        }

        hubPrint("Установлено значений/ключей: " + nAppliedCount + " (" + nFps + " FPS" + (sInterp ? (", interp=" + sInterp) : "") + ")" + (aErrors.length ? " (пропущено: " + aErrors.length + ")" : ""));
        return {
            fps: nFps,
            frames: aDistinctFrames,
            interpolation: sInterp || "TCB",
            keepFeetOnFloor: bKeepFeetOnFloor,
            floorAdjustments: aFloorAdjustments,
            appliedCount: nAppliedCount,
            missing: aErrors
        };
    }

    function safeSolverFloat(v, nFallback) {
        var n = Number(v);
        return isFinite(n) ? n : nFallback;
    }

    function dazVecToSolverObj(oVec) {
        if (!oVec) return { x: 0, y: 0, z: 0 };
        return {
            x: safeSolverFloat(oVec.x, 0),
            y: safeSolverFloat(oVec.y, 0),
            z: safeSolverFloat(oVec.z, 0)
        };
    }

    function dazQuatToSolverObj(oQuat) {
        if (!oQuat) return { x: 0, y: 0, z: 0, w: 1 };
        var x = safeSolverFloat(oQuat.x, 0);
        var y = safeSolverFloat(oQuat.y, 0);
        var z = safeSolverFloat(oQuat.z, 0);
        var w = safeSolverFloat(oQuat.w, 1);
        var len = Math.sqrt(x * x + y * y + z * z + w * w);
        if (len < 1e-8) return { x: 0, y: 0, z: 0, w: 1 };
        return { x: x / len, y: y / len, z: z / len, w: w / len };
    }

    function findMainCharacterFigureDaz(sTargetHint) {
        var oHintNode = sTargetHint ? findTargetNode(sTargetHint) : null;
        if (oHintNode && (oHintNode.inherits("DzFigure") || oHintNode.inherits("DzSkeleton"))) {
            return oHintNode;
        }
        var oPrimary = Scene.getPrimarySelection();
        if (oPrimary) {
            var oWalk = oPrimary;
            while (oWalk) {
                if (oWalk.inherits("DzFigure") || oWalk.inherits("DzSkeleton")) {
                    var oFollowPrimary = (typeof oWalk.getFollowTarget === "function") ? oWalk.getFollowTarget() : null;
                    if (!oFollowPrimary) return oWalk;
                    return oFollowPrimary;
                }
                oWalk = (typeof oWalk.getNodeParent === "function") ? oWalk.getNodeParent() : null;
            }
        }
        var nTotal = Scene.getNumNodes();
        var oFirstFig = null;
        for (var i = 0; i < nTotal; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode) continue;
            if (oNode.inherits("DzFigure") || oNode.inherits("DzSkeleton")) {
                if (!oFirstFig) oFirstFig = oNode;
                var oFollow = (typeof oNode.getFollowTarget === "function") ? oNode.getFollowTarget() : null;
                if (!oFollow) return oNode;
            }
        }
        return oFirstFig || oHintNode;
    }

    function detectDazSkeletonTypeString(oFigure, sHint) {
        var sHintStr = String(sHint || "").trim();
        var sHay = (oFigure ? (String(oFigure.getName() || "") + " " + String(oFigure.getLabel() || "")) : "").toLowerCase();
        var bIsMale = (sHay.indexOf("male") !== -1 && sHay.indexOf("female") === -1)
            || sHay.indexOf("michael") !== -1
            || sHay.indexOf("lucas") !== -1
            || sHay.indexOf("gianni") !== -1
            || sHay.indexOf("leo") !== -1;

        if (sHay.indexOf("genesis 9") !== -1 || sHay.indexOf("genesis9") !== -1 || sHay.indexOf("g9") !== -1) {
            return "Genesis9";
        }
        if (sHay.indexOf("genesis 8") !== -1 || sHay.indexOf("genesis8") !== -1 || sHay.indexOf("g8") !== -1) {
            return bIsMale ? "Genesis8Male" : "Genesis8Female";
        }
        if (sHay.indexOf("genesis 3") !== -1 || sHay.indexOf("genesis3") !== -1 || sHay.indexOf("g3") !== -1) {
            return bIsMale ? "Genesis3Male" : "Genesis3Female";
        }
        if (sHay.indexOf("genesis 2") !== -1 || sHay.indexOf("genesis2") !== -1 || sHay.indexOf("g2") !== -1) {
            return bIsMale ? "Genesis2Male" : "Genesis2Female";
        }
        if (sHay.indexOf("genesis") !== -1) {
            if (oFigure && typeof oFigure.findBone === "function") {
                if (oFigure.findBone("l_upperarm")) return "Genesis9";
                if (oFigure.findBone("lShldrBend")) return bIsMale ? "Genesis8Male" : "Genesis8Female";
            }
            return "Genesis1";
        }
        if (oFigure && typeof oFigure.findBone === "function") {
            if (oFigure.findBone("l_upperarm")) return "Genesis9";
            if (oFigure.findBone("lShldrBend")) return "Genesis8Female";
            if (oFigure.findBone("lShldr")) return "Genesis1";
        }
        return sHintStr || "Genesis8Female";
    }

    function collectMorphTargetsFromDazNode(oNode, bIsClothingMesh, aOut, nMaxCount) {
        if (!oNode || aOut.length >= nMaxCount) return;
        var oObj = (typeof oNode.getObject === "function") ? oNode.getObject() : null;
        if (!oObj || typeof oObj.getNumModifiers !== "function") return;
        var sMeshName = String(oNode.getName() || oNode.getLabel() || "");
        var nMods = oObj.getNumModifiers();
        var oSeen = {};
        for (var m = 0; m < nMods && aOut.length < nMaxCount; m++) {
            var oMod = oObj.getModifier(m);
            if (!oMod) continue;
            var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
            if (!oChan || typeof oChan.getValue !== "function") continue;
            var sMorphName = String(oChan.getName() || "");
            if (!sMorphName || oSeen[sMorphName]) continue;
            var vVal = oChan.getValue();
            if (typeof vVal !== "number") continue;
            var sLower = sMorphName.toLowerCase();
            var bRelevant = (Math.abs(vVal) > 1e-4)
                || (sLower.indexOf("jcm") !== -1)
                || (sLower.indexOf("ctrl") !== -1)
                || (sLower.indexOf("breath") !== -1)
                || (sLower.indexOf("fold") !== -1)
                || (sLower.indexOf("creas") !== -1)
                || bIsClothingMesh;
            if (!bRelevant) continue;
            oSeen[sMorphName] = true;
            aOut.push({
                mesh_name: sMeshName,
                morph_name: sMorphName,
                value: safeSolverFloat(vVal, 0),
                is_clothing_mesh: bIsClothingMesh
            });
        }
    }

    function runCaptureScenePoseHierarchyAction(oPayload, hubPrint) {
        var sTargetHint = String(oPayload.target || oPayload.armatureName || "").trim();
        var oFigure = findMainCharacterFigureDaz(sTargetHint);
        if (!oFigure) {
            throw new Error("Активная фигура (DzFigure) для capture_scene_pose_hierarchy не найдена.");
        }

        var nStep = (typeof Scene.getTimeStep === "function") ? Scene.getTimeStep() : 160;
        if (nStep <= 0) nStep = 160;

        var sSkeletonType = detectDazSkeletonTypeString(oFigure, oPayload.skeletonHint);
        var aBonesOut = [];
        var oBonePosByName = {};
        var aRawBones = (typeof oFigure.getAllBones === "function") ? oFigure.getAllBones() : [];

        for (var i = 0; i < aRawBones.length; i++) {
            var oBone = aRawBones[i];
            if (!oBone) continue;
            var sBoneName = String(oBone.getName() || "");
            if (!sBoneName) continue;
            var oParent = (typeof oBone.getNodeParent === "function") ? oBone.getNodeParent() : null;
            var sParentName = (oParent && oParent !== oFigure) ? String(oParent.getName() || "") : null;
            var oWPos = (typeof oBone.getWSPos === "function") ? oBone.getWSPos() : null;
            var oWRot = (typeof oBone.getWSRot === "function") ? oBone.getWSRot() : null;
            var oLPos = (typeof oBone.getLocalPos === "function") ? oBone.getLocalPos() : null;
            var oLRot = (typeof oBone.getLocalRot === "function") ? oBone.getLocalRot() : null;
            var oScaleCtrl = (typeof oBone.getScaleControl === "function") ? oBone.getScaleControl() : null;
            var nUniformScale = (oScaleCtrl && typeof oScaleCtrl.getValue === "function") ? safeSolverFloat(oScaleCtrl.getValue(), 1) : 1;

            var oWPosObj = dazVecToSolverObj(oWPos);
            oBonePosByName[sBoneName] = oWPosObj;

            var nCalLenCm = 0;
            if (sParentName && oBonePosByName[sParentName]) {
                var oP = oBonePosByName[sParentName];
                var dx = oWPosObj.x - oP.x;
                var dy = oWPosObj.y - oP.y;
                var dz = oWPosObj.z - oP.z;
                nCalLenCm = Math.sqrt(dx * dx + dy * dy + dz * dz);
            }

            aBonesOut.push({
                name: sBoneName,
                parent_name: sParentName,
                world_position: oWPosObj,
                world_rotation: dazQuatToSolverObj(oWRot),
                local_position: dazVecToSolverObj(oLPos),
                local_rotation: dazQuatToSolverObj(oLRot),
                scale: { x: nUniformScale, y: nUniformScale, z: nUniformScale },
                calibrated_length_cm: Math.round(nCalLenCm * 1000) / 1000
            });
        }

        // Повторно уточним calibrated_length_cm для костей, чей родитель шёл позже
        for (var bi = 0; bi < aBonesOut.length; bi++) {
            var oEntry = aBonesOut[bi];
            if (oEntry.calibrated_length_cm === 0 && oEntry.parent_name && oBonePosByName[oEntry.parent_name]) {
                var oParentPos = oBonePosByName[oEntry.parent_name];
                var ddx = oEntry.world_position.x - oParentPos.x;
                var ddy = oEntry.world_position.y - oParentPos.y;
                var ddz = oEntry.world_position.z - oParentPos.z;
                oEntry.calibrated_length_cm = Math.round(Math.sqrt(ddx * ddx + ddy * ddy + ddz * ddz) * 1000) / 1000;
            }
        }

        // Собираем ключевые кадры с костей, если на таймлайне уже есть позы
        var oKeyFrameTicks = {};
        for (var kb = 0; kb < aRawBones.length; kb++) {
            var oKBone = aRawBones[kb];
            if (!oKBone || typeof oKBone.getXRotControl !== "function") continue;
            var aCtrls = [oKBone.getXRotControl(), oKBone.getYRotControl(), oKBone.getZRotControl()];
            for (var ci = 0; ci < aCtrls.length; ci++) {
                var oCtrl = aCtrls[ci];
                if (!oCtrl || typeof oCtrl.getNumKeys !== "function") continue;
                var nKeys = Math.min(oCtrl.getNumKeys(), 64);
                for (var kk = 0; kk < nKeys; kk++) {
                    var nKT = oCtrl.getKeyTime(kk);
                    var nFrameIdx = Math.round(nKT / nStep);
                    oKeyFrameTicks[nFrameIdx] = nKT;
                }
            }
        }

        var aFrameNums = [];
        for (var sFn in oKeyFrameTicks) {
            if (oKeyFrameTicks.hasOwnProperty(sFn)) aFrameNums.push(Number(sFn));
        }
        aFrameNums.sort(function (a, b) { return a - b; });
        if (aFrameNums.length > 24) aFrameNums = aFrameNums.slice(0, 24);

        var aKeyframePoses = [];
        for (var fi = 0; fi < aFrameNums.length; fi++) {
            var nFr = aFrameNums[fi];
            var nTick = oKeyFrameTicks[nFr];
            var oPoseBones = {};
            for (var pb = 0; pb < aRawBones.length; pb++) {
                var oPBone = aRawBones[pb];
                if (!oPBone) continue;
                var sPName = String(oPBone.getName() || "");
                if (!sPName) continue;
                var oLRotT = (typeof oPBone.getLocalRot === "function") ? oPBone.getLocalRot(nTick) : null;
                var oLPosT = (typeof oPBone.getLocalPos === "function") ? oPBone.getLocalPos(nTick) : null;
                oPoseBones[sPName] = {
                    local_position: dazVecToSolverObj(oLPosT),
                    local_rotation: dazQuatToSolverObj(oLRotT)
                };
            }
            aKeyframePoses.push({ frame: nFr, bones: oPoseBones });
        }

        // Собираем пропсы и одежду/морфы тела и одежды
        var aPropNodes = [];
        var aMorphTargets = [];
        collectMorphTargetsFromDazNode(oFigure, false, aMorphTargets, 450);

        var aAllNodes = Scene.getNodeList();
        for (var ni = 0; ni < aAllNodes.length; ni++) {
            var oNode = aAllNodes[ni];
            if (!oNode || oNode === oFigure) continue;
            if (oNode.inherits("DzBone") || oNode.inherits("DzCamera") || oNode.inherits("DzLight")) continue;

            var bIsFig = oNode.inherits("DzFigure") || oNode.inherits("DzSkeleton");
            var oFollowTgt = (bIsFig && typeof oNode.getFollowTarget === "function") ? oNode.getFollowTarget() : null;
            if (oFollowTgt === oFigure) {
                collectMorphTargetsFromDazNode(oNode, true, aMorphTargets, 600);
                continue;
            }

            if (!oNode.isVisible()) continue;
            var oPropParent = (typeof oNode.getNodeParent === "function") ? oNode.getNodeParent() : null;
            var oPropWPos = (typeof oNode.getWSPos === "function") ? oNode.getWSPos() : null;
            var oPropWRot = (typeof oNode.getWSRot === "function") ? oNode.getWSRot() : null;
            aPropNodes.push({
                name: String(oNode.getName() || ""),
                parent_name: oPropParent ? String(oPropParent.getName() || "") : null,
                world_position: dazVecToSolverObj(oPropWPos),
                world_rotation: dazQuatToSolverObj(oPropWRot),
                scale: { x: 1, y: 1, z: 1 }
            });
        }

        if (hubPrint) {
            hubPrint("DAZ capture_scene_pose_hierarchy: костей=" + aBonesOut.length + ", пропсов=" + aPropNodes.length + ", морфов=" + aMorphTargets.length);
        }

        return {
            active_station: "DAZ",
            skeleton_type: sSkeletonType,
            archetype: "humanoid",
            armature_name: String(oFigure.getName() || oFigure.getLabel() || "Genesis"),
            bones: aBonesOut,
            keyframe_poses: aKeyframePoses,
            prop_nodes: aPropNodes,
            morph_targets: aMorphTargets
        };
    }

    function runApplyBakedAnimationAction(oPayload, hubPrint) {
        var oFigure = findMainCharacterFigureDaz(String(oPayload.target || "").trim());
        if (!oFigure) {
            throw new Error("Активная фигура (DzFigure) для apply_baked_animation не найдена.");
        }

        var aFrames = oPayload.frames;
        if (!(aFrames instanceof Array) || aFrames.length === 0) {
            throw new Error("apply_baked_animation требует непустой массив frames.");
        }

        var nFps = (oPayload.fps !== undefined && isFinite(Number(oPayload.fps)) && Number(oPayload.fps) > 0)
            ? Number(oPayload.fps)
            : 30;
        if (typeof Scene.setTimeStep === "function") {
            Scene.setTimeStep(Math.round(TICKS_PER_SECOND / nFps));
        }
        var nStep = (typeof Scene.getTimeStep === "function") ? Scene.getTimeStep() : Math.round(TICKS_PER_SECOND / nFps);
        if (nStep <= 0) nStep = 160;

        var nMinFrame = Number(oPayload.start_frame !== undefined ? oPayload.start_frame : aFrames[0].frame || 0);
        var nMaxFrame = Number(oPayload.end_frame !== undefined ? oPayload.end_frame : aFrames[aFrames.length - 1].frame || 0);
        for (var fi = 0; fi < aFrames.length; fi++) {
            var nCurF = Number(aFrames[fi].frame || 0);
            if (nCurF < nMinFrame) nMinFrame = nCurF;
            if (nCurF > nMaxFrame) nMaxFrame = nCurF;
        }
        if (nMaxFrame > 0 && typeof Scene.getAnimRange === "function" && typeof Scene.setAnimRange === "function") {
            var oRange = Scene.getAnimRange();
            var nNeedEnd = Math.round(nMaxFrame * nStep);
            if (oRange && oRange.end < nNeedEnd) {
                Scene.setAnimRange(new DzTimeRange(oRange.start, nNeedEnd));
            }
        }

        // Предварительное кэширование словарей DzNode и DzProperty ДО цикла по кадрам (требование производительности)
        var oBoneNodeCache = {};
        var oBoneNodeLower = {};
        var oBoneCtrlCache = {};
        if (typeof oFigure.getAllBones === "function") {
            var aFigBones = oFigure.getAllBones();
            for (var bIdx = 0; bIdx < aFigBones.length; bIdx++) {
                var oB = aFigBones[bIdx];
                if (!oB) continue;
                var sBN = String(oB.getName() || "");
                if (!sBN) continue;
                oBoneNodeCache[sBN] = oB;
                oBoneNodeLower[sBN.toLowerCase()] = oB;
            }
        }

        var oPropNodeCache = {};
        var oPropNodeLower = {};
        var oMorphCtrlCache = {};
        var oMorphCtrlLower = {};

        function registerModifiersForCache(oNode) {
            if (!oNode) return;
            var oObj = (typeof oNode.getObject === "function") ? oNode.getObject() : null;
            if (!oObj || typeof oObj.getNumModifiers !== "function") return;
            var nMods = oObj.getNumModifiers();
            for (var m = 0; m < nMods; m++) {
                var oMod = oObj.getModifier(m);
                if (!oMod) continue;
                var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
                if (!oChan || typeof oChan.setValue !== "function") continue;
                var sMN = String(oChan.getName() || "");
                if (!sMN) continue;
                if (!oMorphCtrlCache[sMN]) oMorphCtrlCache[sMN] = [];
                oMorphCtrlCache[sMN].push(oChan);
                var sMNL = sMN.toLowerCase();
                if (!oMorphCtrlLower[sMNL]) oMorphCtrlLower[sMNL] = oMorphCtrlCache[sMN];
            }
        }

        registerModifiersForCache(oFigure);
        var aSceneNodes = Scene.getNodeList();
        for (var sn = 0; sn < aSceneNodes.length; sn++) {
            var oSN = aSceneNodes[sn];
            if (!oSN || oSN === oFigure) continue;
            if (oSN.inherits("DzBone") || oSN.inherits("DzCamera") || oSN.inherits("DzLight")) continue;
            var bFig = oSN.inherits("DzFigure") || oSN.inherits("DzSkeleton");
            if (bFig && typeof oSN.getFollowTarget === "function" && oSN.getFollowTarget() === oFigure) {
                registerModifiersForCache(oSN);
            }
            var sSName = String(oSN.getName() || "");
            if (sSName) {
                oPropNodeCache[sSName] = oSN;
                oPropNodeLower[sSName.toLowerCase()] = oSN;
            }
        }

        function getOrCacheBoneControls(sBoneName) {
            if (oBoneCtrlCache.hasOwnProperty(sBoneName)) return oBoneCtrlCache[sBoneName];
            var oBN = oBoneNodeCache[sBoneName] || oBoneNodeLower[sBoneName.toLowerCase()] || null;
            if (!oBN && typeof oFigure.findBone === "function") {
                oBN = oFigure.findBone(sBoneName);
            }
            if (!oBN) {
                oBoneCtrlCache[sBoneName] = null;
                return null;
            }
            var oParentB = (typeof oBN.getNodeParent === "function") ? oBN.getNodeParent() : null;
            var oBundle = {
                node: oBN,
                isRoot: (!oParentB || oParentB === oFigure || sBoneName === "hip" || sBoneName === "pelvis"),
                xRot: (typeof oBN.getXRotControl === "function") ? oBN.getXRotControl() : findPropertyOnNode(oBN, "XRotate"),
                yRot: (typeof oBN.getYRotControl === "function") ? oBN.getYRotControl() : findPropertyOnNode(oBN, "YRotate"),
                zRot: (typeof oBN.getZRotControl === "function") ? oBN.getZRotControl() : findPropertyOnNode(oBN, "ZRotate"),
                xTrans: (typeof oBN.getXPosControl === "function") ? oBN.getXPosControl() : findPropertyOnNode(oBN, "XTranslate"),
                yTrans: (typeof oBN.getYPosControl === "function") ? oBN.getYPosControl() : findPropertyOnNode(oBN, "YTranslate"),
                zTrans: (typeof oBN.getZPosControl === "function") ? oBN.getZPosControl() : findPropertyOnNode(oBN, "ZTranslate")
            };
            oBoneCtrlCache[sBoneName] = oBundle;
            return oBundle;
        }

        var bClearRange = (oPayload.clear_range !== false);
        var nStartTicks = Math.round(nMinFrame * nStep);
        var nEndTicks = Math.round(nMaxFrame * nStep);
        var oClearedCtrls = {};
        if (bClearRange) {
            for (var bKey in oBoneNodeCache) {
                if (!oBoneNodeCache.hasOwnProperty(bKey)) continue;
                var oBundleClr = getOrCacheBoneControls(bKey);
                if (!oBundleClr) continue;
                var aBC = [oBundleClr.xRot, oBundleClr.yRot, oBundleClr.zRot, oBundleClr.xTrans, oBundleClr.yTrans, oBundleClr.zTrans];
                for (var bci = 0; bci < aBC.length; bci++) {
                    if (aBC[bci]) clearControlKeysInRange(aBC[bci], nStartTicks, nEndTicks);
                }
            }
        }

        var nBoneKeys = 0;
        var nPropKeys = 0;
        var nMorphKeys = 0;
        var oMissingBones = {};
        var oMissingProps = {};

        for (var f = 0; f < aFrames.length; f++) {
            var oFr = aFrames[f];
            if (!oFr || typeof oFr !== "object") continue;
            var nTime = Math.round(Number(oFr.frame || 0) * nStep);

            if (oFr.bones && typeof oFr.bones === "object") {
                for (var sBName in oFr.bones) {
                    if (!oFr.bones.hasOwnProperty(sBName)) continue;
                    var oBData = oFr.bones[sBName];
                    if (!oBData) continue;
                    var oBCache = getOrCacheBoneControls(sBName);
                    if (!oBCache) {
                        oMissingBones[sBName] = true;
                        continue;
                    }

                    var bAppliedRot = false;
                    if (oBData.local_rotation && typeof oBCache.node.setLocalRot === "function" && typeof DzQuat !== "undefined") {
                        try {
                            var oLR = oBData.local_rotation;
                            var oQuat = new DzQuat(safeSolverFloat(oLR.x, 0), safeSolverFloat(oLR.y, 0), safeSolverFloat(oLR.z, 0), safeSolverFloat(oLR.w, 1), true);
                            oBCache.node.setLocalRot(nTime, oQuat);
                            bAppliedRot = true;
                            nBoneKeys++;
                        } catch (errQuat) {
                            bAppliedRot = false;
                        }
                    }
                    if (!bAppliedRot && oBData.rotation_euler_deg) {
                        var oDeg = oBData.rotation_euler_deg;
                        if (oBCache.xRot && typeof oBCache.xRot.setValue === "function") oBCache.xRot.setValue(nTime, safeSolverFloat(oDeg.x, 0));
                        if (oBCache.yRot && typeof oBCache.yRot.setValue === "function") oBCache.yRot.setValue(nTime, safeSolverFloat(oDeg.y, 0));
                        if (oBCache.zRot && typeof oBCache.zRot.setValue === "function") oBCache.zRot.setValue(nTime, safeSolverFloat(oDeg.z, 0));
                        nBoneKeys++;
                    }

                    if (oBCache.isRoot && oBData.local_position) {
                        var oLP = oBData.local_position;
                        if (oBCache.xTrans && typeof oBCache.xTrans.setValue === "function") oBCache.xTrans.setValue(nTime, safeSolverFloat(oLP.x, 0));
                        if (oBCache.yTrans && typeof oBCache.yTrans.setValue === "function") oBCache.yTrans.setValue(nTime, safeSolverFloat(oLP.y, 0));
                        if (oBCache.zTrans && typeof oBCache.zTrans.setValue === "function") oBCache.zTrans.setValue(nTime, safeSolverFloat(oLP.z, 0));
                    }
                }
            }

            if (oFr.props && typeof oFr.props === "object") {
                for (var sPName in oFr.props) {
                    if (!oFr.props.hasOwnProperty(sPName)) continue;
                    var oPData = oFr.props[sPName];
                    if (!oPData) continue;
                    var oPNode = oPropNodeCache[sPName] || oPropNodeLower[sPName.toLowerCase()] || null;
                    if (!oPNode) {
                        oMissingProps[sPName] = true;
                        continue;
                    }
                    if (oPData.world_position && typeof oPNode.setWSPos === "function" && typeof DzVec3 !== "undefined") {
                        var oWP = oPData.world_position;
                        oPNode.setWSPos(nTime, new DzVec3(safeSolverFloat(oWP.x, 0), safeSolverFloat(oWP.y, 0), safeSolverFloat(oWP.z, 0)));
                    }
                    if (oPData.world_rotation && typeof oPNode.setWSRot === "function" && typeof DzQuat !== "undefined") {
                        var oWR = oPData.world_rotation;
                        oPNode.setWSRot(nTime, new DzQuat(safeSolverFloat(oWR.x, 0), safeSolverFloat(oWR.y, 0), safeSolverFloat(oWR.z, 0), safeSolverFloat(oWR.w, 1), true));
                    }
                    nPropKeys++;
                }
            }

            if (oFr.morphs && typeof oFr.morphs === "object") {
                for (var sMName in oFr.morphs) {
                    if (!oFr.morphs.hasOwnProperty(sMName)) continue;
                    var nMVal = safeSolverFloat(oFr.morphs[sMName], 0);
                    var aChans = oMorphCtrlCache[sMName] || oMorphCtrlLower[sMName.toLowerCase()] || null;
                    if (!aChans) continue;
                    for (var mc = 0; mc < aChans.length; mc++) {
                        if (bClearRange && !oClearedCtrls[sMName + "::" + mc]) {
                            clearControlKeysInRange(aChans[mc], nStartTicks, nEndTicks);
                            oClearedCtrls[sMName + "::" + mc] = true;
                        }
                        aChans[mc].setValue(nTime, nMVal);
                        nMorphKeys++;
                    }
                }
            }
        }

        var aMissingBonesOut = [];
        for (var mb in oMissingBones) {
            if (oMissingBones.hasOwnProperty(mb)) aMissingBonesOut.push(mb);
        }
        var aMissingPropsOut = [];
        for (var mp in oMissingProps) {
            if (oMissingProps.hasOwnProperty(mp)) aMissingPropsOut.push(mp);
        }

        if (hubPrint) {
            hubPrint("DAZ apply_baked_animation (" + nFps + " FPS, кадры " + nMinFrame + ".." + nMaxFrame + "): ключей костей=" + nBoneKeys + ", пропсов=" + nPropKeys + ", морфов=" + nMorphKeys);
        }

        return {
            armature: String(oFigure.getName() || oFigure.getLabel() || "Genesis"),
            fps: nFps,
            start_frame: nMinFrame,
            end_frame: nMaxFrame,
            frames_count: aFrames.length,
            applied_bone_keys: nBoneKeys,
            applied_prop_keys: nPropKeys,
            applied_morph_keys: nMorphKeys,
            missing_bones: aMissingBonesOut,
            missing_props: aMissingPropsOut
        };
    }

    function computeNodeWorldBBoxCm(oNode) {
        if (!oNode || typeof oNode.getWSBoundingBox !== "function") {
            return null;
        }
        var oBox = oNode.getWSBoundingBox();
        if (!oBox || (typeof oBox.isValid === "function" && !oBox.isValid())) {
            var oPos = (typeof oNode.getWSPos === "function") ? oNode.getWSPos() : null;
            var px = oPos ? Math.round(oPos.x * 100) / 100 : 0;
            var py = oPos ? Math.round(oPos.y * 100) / 100 : 0;
            var pz = oPos ? Math.round(oPos.z * 100) / 100 : 0;
            return {
                min: [px, py, pz],
                max: [px, py, pz],
                center: [px, py, pz],
                dimensions: [0, 0, 0],
                bottomYCm: py,
                topYCm: py,
                seatTopYCm: py,
                seatCenter: [px, py, pz]
            };
        }

        var minX = Math.round(Number(oBox.minX) * 100) / 100;
        var minY = Math.round(Number(oBox.minY) * 100) / 100;
        var minZ = Math.round(Number(oBox.minZ) * 100) / 100;
        var maxX = Math.round(Number(oBox.maxX) * 100) / 100;
        var maxY = Math.round(Number(oBox.maxY) * 100) / 100;
        var maxZ = Math.round(Number(oBox.maxZ) * 100) / 100;

        var dx = Math.round((maxX - minX) * 100) / 100;
        var dy = Math.round((maxY - minY) * 100) / 100;
        var dz = Math.round((maxZ - minZ) * 100) / 100;
        var cx = Math.round(((minX + maxX) * 0.5) * 100) / 100;
        var cy = Math.round(((minY + maxY) * 0.5) * 100) / 100;
        var cz = Math.round(((minZ + maxZ) * 0.5) * 100) / 100;
        var seatTopYCm = dy > 65 ? Math.round((minY + dy * 0.48) * 100) / 100 : maxY;

        return {
            min: [minX, minY, minZ],
            max: [maxX, maxY, maxZ],
            center: [cx, cy, cz],
            dimensions: [dx, dy, dz],
            bottomYCm: minY,
            topYCm: maxY,
            seatTopYCm: seatTopYCm,
            seatCenter: [cx, seatTopYCm, cz]
        };
    }

    function classifyDazSpatialRole(oNode) {
        if (!oNode) return "prop";
        var sCombined = (String(oNode.getName() || "") + " " + String(oNode.getLabel() || "")).toLowerCase();
        var aFloorKw = ["floor", "ground", "terrain", "stage", "plane", "пол"];
        for (var i = 0; i < aFloorKw.length; i++) {
            if (sCombined.indexOf(aFloorKw[i]) !== -1) return "floor";
        }
        var aFurnKw = ["chair", "sofa", "couch", "bed", "table", "desk", "bench", "stool", "throne", "armchair", "ottoman", "lounger", "mattress", "furniture", "стул", "диван", "кресл", "кроват", "скам"];
        for (var j = 0; j < aFurnKw.length; j++) {
            if (sCombined.indexOf(aFurnKw[j]) !== -1) return "furniture";
        }
        if (typeof oNode.inherits === "function" && oNode.inherits("DzFigure")) {
            return "character";
        }
        return "prop";
    }

    function findDazBoneByCandidates(oFigure, aCandidates) {
        if (!oFigure || typeof oFigure.findBone !== "function") return null;
        for (var i = 0; i < aCandidates.length; i++) {
            var oBone = oFigure.findBone(aCandidates[i]);
            if (oBone) return oBone;
        }
        return null;
    }

    function collectDazBodyContactZones(oFigure) {
        if (!oFigure) return {};
        function readZone(aCandidates) {
            var oBone = findDazBoneByCandidates(oFigure, aCandidates);
            if (!oBone || typeof oBone.getWSPos !== "function") return null;
            var oPos = oBone.getWSPos();
            return [Math.round(oPos.x * 100) / 100, Math.round(oPos.y * 100) / 100, Math.round(oPos.z * 100) / 100];
        }

        var oZones = {
            pelvis: readZone(["pelvis", "hip"]),
            leftHeel: readZone(["lFoot", "l_foot", "LeftFoot"]),
            rightHeel: readZone(["rFoot", "r_foot", "RightFoot"]),
            scapulae: readZone(["chestUpper", "chest", "chestLower", "spine3", "Spine2"]),
            leftPalm: readZone(["lHand", "l_hand", "LeftHand"]),
            rightPalm: readZone(["rHand", "r_hand", "RightHand"]),
            head: readZone(["head", "Head"])
        };

        var oClean = {};
        for (var sK in oZones) {
            if (oZones.hasOwnProperty(sK) && oZones[sK] !== null) {
                oClean[sK] = oZones[sK];
            }
        }
        return oClean;
    }

    function runInspectSceneSpatialAction(oPayload) {
        var sTargetArg = String(oPayload.target || "").trim();
        var sQuery = String(oPayload.query || oPayload.targetObject || "").trim().toLowerCase();
        var oTarget = sTargetArg ? findTargetNode(sTargetArg) : null;
        if (!oTarget) {
            var aAllNodes = Scene.getNodeList();
            for (var f = 0; f < aAllNodes.length; f++) {
                if (typeof aAllNodes[f].inherits === "function" && aAllNodes[f].inherits("DzFigure")) {
                    oTarget = aAllNodes[f];
                    break;
                }
            }
        }

        var aNodes = Scene.getNodeList();
        var aObjects = [];
        var aFurniture = [];
        for (var i = 0; i < aNodes.length; i++) {
            var oNode = aNodes[i];
            if (!oNode || !oNode.isVisible()) continue;
            if (typeof oNode.inherits === "function" && oNode.inherits("DzBone")) continue;
            var sName = String(oNode.getName() || "");
            var sLabel = String(oNode.getLabel() || sName);
            if (sQuery && sName.toLowerCase().indexOf(sQuery) === -1 && sLabel.toLowerCase().indexOf(sQuery) === -1 && oNode !== oTarget) {
                continue;
            }
            var oBbox = computeNodeWorldBBoxCm(oNode);
            if (!oBbox) continue;
            var sRole = classifyDazSpatialRole(oNode);
            var bIsFurn = (sRole === "furniture");
            var oEntry = {
                name: sName,
                label: sLabel,
                type: (typeof oNode.className === "function") ? String(oNode.className()) : "DzNode",
                role: sRole,
                isFurniture: bIsFurn,
                world_bbox: oBbox
            };
            aObjects.push(oEntry);
            if (bIsFurn) {
                aFurniture.push(oEntry);
            }
        }

        var oContactZones = oTarget ? collectDazBodyContactZones(oTarget) : {};
        return {
            figure: oTarget ? String(oTarget.getLabel() || oTarget.getName()) : null,
            objectCount: aObjects.length,
            furnitureCount: aFurniture.length,
            objects: aObjects,
            furniture: aFurniture,
            contactZones: oContactZones
        };
    }

    function setDazBoneRotDeg(oFigure, aCandidates, nRx, nRy, nRz, nTime) {
        var oBone = findDazBoneByCandidates(oFigure, aCandidates);
        if (!oBone) return false;
        var aValues = [nRx, nRy, nRz];
        var aCtrls = ["XRotate", "YRotate", "ZRotate"];
        for (var i = 0; i < 3; i++) {
            var oCtrl = findPropertyOnNode(oBone, aCtrls[i]);
            if (oCtrl && typeof oCtrl.setValue === "function") {
                oCtrl.setValue(nTime, aValues[i]);
            }
        }
        return true;
    }

    function setDazNodePropVal(oNode, sPropName, nValue, nTime) {
        var oCtrl = findPropertyOnNode(oNode, sPropName);
        if (oCtrl && typeof oCtrl.setValue === "function") {
            oCtrl.setValue(nTime, nValue);
            return true;
        }
        return false;
    }

    function runFitPoseToSurfaceAction(oPayload, hubPrint) {
        var sRawMode = String(oPayload.mode || oPayload.poseMode || "sit_on_object").trim().toLowerCase();
        var oModeMap = {
            sit: "sit_on_object",
            sit_on_object: "sit_on_object",
            chair: "sit_on_object",
            sofa: "sit_on_object",
            lie: "lie_on_object",
            lie_on_object: "lie_on_object",
            sleep: "lie_on_object",
            bed: "lie_on_object",
            bridge: "bridge_on_floor",
            bridge_on_floor: "bridge_on_floor",
            backbend: "bridge_on_floor",
            arch: "bridge_on_floor",
            stand: "stand_on_surface",
            stand_on_surface: "stand_on_surface",
            floor: "stand_on_surface"
        };
        var sMode = oModeMap[sRawMode];
        if (!sMode) {
            throw new Error("Неподдерживаемый режим fit_pose_to_surface mode='" + sRawMode + "'. Доступны: sit_on_object, lie_on_object, bridge_on_floor, stand_on_surface.");
        }

        var oTarget = findTargetNode(oPayload.target || "");
        if (!oTarget) {
            throw new Error("Не найдена целевая фигура для fit_pose_to_surface.");
        }

        var sSurfArg = String(oPayload.targetObject || oPayload.surfaceObject || oPayload.furniture || "").trim();
        var oSurfNode = null;
        var aAll = Scene.getNodeList();
        if (sSurfArg) {
            oSurfNode = findTargetNode(sSurfArg);
            if (!oSurfNode) {
                var sSurfLow = sSurfArg.toLowerCase();
                for (var si = 0; si < aAll.length; si++) {
                    var sN = String(aAll[si].getName() || "").toLowerCase();
                    var sL = String(aAll[si].getLabel() || "").toLowerCase();
                    if ((sN.indexOf(sSurfLow) !== -1 || sL.indexOf(sSurfLow) !== -1) && aAll[si] !== oTarget) {
                        oSurfNode = aAll[si];
                        break;
                    }
                }
            }
        }
        if (!oSurfNode && (sMode === "sit_on_object" || sMode === "lie_on_object")) {
            for (var fi = 0; fi < aAll.length; fi++) {
                if (aAll[fi] !== oTarget && aAll[fi].isVisible() && classifyDazSpatialRole(aAll[fi]) === "furniture") {
                    oSurfNode = aAll[fi];
                    break;
                }
            }
            if (!oSurfNode) {
                throw new Error("Не найден целевой объект мебели (targetObject='" + (sSurfArg || "не указан") + "') для режима '" + sMode + "'. Сначала вызовите inspect_scene_spatial.");
            }
        }

        var nStep = (typeof Scene.getTimeStep === "function") ? Scene.getTimeStep() : 160;
        var nTime = (oPayload.frame !== undefined && isFinite(Number(oPayload.frame)))
            ? Math.round(Number(oPayload.frame) * nStep)
            : ((typeof Scene.getTime === "function") ? Scene.getTime() : 0);

        var nFloorYCm = (typeof oPayload.floorZ === "number" && isFinite(oPayload.floorZ))
            ? (oPayload.floorZ * 100.0)
            : ((typeof oPayload.floorYCm === "number" && isFinite(oPayload.floorYCm)) ? oPayload.floorYCm : 0.0);
        var nSeatOffsetCm = (typeof oPayload.seatOffsetCm === "number" && isFinite(oPayload.seatOffsetCm))
            ? oPayload.seatOffsetCm
            : ((typeof oPayload.seatOffsetZ === "number" && isFinite(oPayload.seatOffsetZ)) ? (oPayload.seatOffsetZ * 100.0) : 1.5);

        // Сброс ключевых костей перед расчётом семантической позы
        var aResetBones = [
            "hip", "pelvis", "abdomenLower", "abdomenUpper", "abdomen", "abdomen2", "chestLower", "chestUpper", "chest", "neckLower", "neck",
            "lThighBend", "lThigh", "l_thigh", "rThighBend", "rThigh", "r_thigh",
            "lShin", "l_shin", "rShin", "r_shin", "lFoot", "l_foot", "rFoot", "r_foot",
            "lShldrBend", "lShldr", "l_upperarm", "rShldrBend", "rShldr", "r_upperarm",
            "lForearmBend", "lForeArm", "l_forearm", "rForearmBend", "rForeArm", "r_forearm"
        ];
        for (var rb = 0; rb < aResetBones.length; rb++) {
            setDazBoneRotDeg(oTarget, [aResetBones[rb]], 0, 0, 0, nTime);
        }

        var oSurfBox = oSurfNode ? computeNodeWorldBBoxCm(oSurfNode) : null;
        if (sMode === "sit_on_object") {
            setDazBoneRotDeg(oTarget, ["lThighBend", "lThigh", "l_thigh"], -86, 0, 4, nTime);
            setDazBoneRotDeg(oTarget, ["rThighBend", "rThigh", "r_thigh"], -86, 0, -4, nTime);
            setDazBoneRotDeg(oTarget, ["lShin", "l_shin"], 86, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["rShin", "r_shin"], 86, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["lFoot", "l_foot"], -4, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["rFoot", "r_foot"], -4, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["lShldrBend", "lShldr", "l_upperarm"], 12, 0, -55, nTime);
            setDazBoneRotDeg(oTarget, ["rShldrBend", "rShldr", "r_upperarm"], 12, 0, 55, nTime);
            setDazBoneRotDeg(oTarget, ["lForearmBend", "lForeArm", "l_forearm"], -20, -25, 0, nTime);
            setDazBoneRotDeg(oTarget, ["rForearmBend", "rForeArm", "r_forearm"], -20, 25, 0, nTime);

            if (oSurfBox) {
                setDazNodePropVal(oTarget, "XTranslate", oSurfBox.seatCenter[0], nTime);
                setDazNodePropVal(oTarget, "ZTranslate", oSurfBox.seatCenter[2], nTime);
                if (typeof processEvents === "function") processEvents();
                var oHipZone = collectDazBodyContactZones(oTarget).pelvis;
                var nCurHipY = oHipZone ? oHipZone[1] : (oSurfBox.seatTopYCm + 9.0);
                var nTargetHipY = oSurfBox.seatTopYCm + 9.0 + nSeatOffsetCm;
                var oYCtrl = findPropertyOnNode(oTarget, "YTranslate");
                if (oYCtrl && typeof oYCtrl.getValue === "function") {
                    oYCtrl.setValue(nTime, oYCtrl.getValue(nTime) + (nTargetHipY - nCurHipY));
                }
            }
        } else if (sMode === "lie_on_object") {
            setDazNodePropVal(oTarget, "XRotate", -90.0, nTime);
            setDazBoneRotDeg(oTarget, ["lShldrBend", "lShldr", "l_upperarm"], 0, 0, -68, nTime);
            setDazBoneRotDeg(oTarget, ["rShldrBend", "rShldr", "r_upperarm"], 0, 0, 68, nTime);
            if (oSurfBox) {
                setDazNodePropVal(oTarget, "XTranslate", oSurfBox.center[0], nTime);
                setDazNodePropVal(oTarget, "ZTranslate", oSurfBox.center[2], nTime);
                if (typeof processEvents === "function") processEvents();
                var nLieTop = (oSurfBox.seatTopYCm > oSurfBox.bottomYCm + 5.0) ? oSurfBox.seatTopYCm : oSurfBox.topYCm;
                var nCharMinLie = measureMinWorldYCm([oTarget]);
                if (nCharMinLie !== null) {
                    var oYCtrlLie = findPropertyOnNode(oTarget, "YTranslate");
                    if (oYCtrlLie && typeof oYCtrlLie.getValue === "function") {
                        oYCtrlLie.setValue(nTime, oYCtrlLie.getValue(nTime) + ((nLieTop + nSeatOffsetCm) - nCharMinLie));
                    }
                }
            }
        } else if (sMode === "bridge_on_floor") {
            setDazBoneRotDeg(oTarget, ["hip", "pelvis"], 35, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["abdomenLower", "abdomen"], 25, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["abdomenUpper", "abdomen2"], 25, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["chestLower", "chest"], 28, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["lThighBend", "lThigh", "l_thigh"], -28, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["rThighBend", "rThigh", "r_thigh"], -28, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["lShin", "l_shin"], 78, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["rShin", "r_shin"], 78, 0, 0, nTime);
            setDazBoneRotDeg(oTarget, ["lShldrBend", "lShldr", "l_upperarm"], -155, 0, -10, nTime);
            setDazBoneRotDeg(oTarget, ["rShldrBend", "rShldr", "r_upperarm"], -155, 0, 10, nTime);
            if (typeof processEvents === "function") processEvents();
            var nMinBridge = measureMinWorldYCm([oTarget]);
            if (nMinBridge !== null) {
                var oYCtrlBr = findPropertyOnNode(oTarget, "YTranslate");
                if (oYCtrlBr && typeof oYCtrlBr.getValue === "function") {
                    oYCtrlBr.setValue(nTime, oYCtrlBr.getValue(nTime) + (nFloorYCm - nMinBridge));
                }
            }
        } else if (sMode === "stand_on_surface") {
            if (oSurfBox) {
                setDazNodePropVal(oTarget, "XTranslate", oSurfBox.center[0], nTime);
                setDazNodePropVal(oTarget, "ZTranslate", oSurfBox.center[2], nTime);
            }
            if (typeof processEvents === "function") processEvents();
            var nTargetStandY = oSurfBox ? oSurfBox.topYCm : nFloorYCm;
            var nMinStand = measureMinWorldYCm([oTarget]);
            if (nMinStand !== null) {
                var oYCtrlSt = findPropertyOnNode(oTarget, "YTranslate");
                if (oYCtrlSt && typeof oYCtrlSt.getValue === "function") {
                    oYCtrlSt.setValue(nTime, oYCtrlSt.getValue(nTime) + (nTargetStandY - nMinStand));
                }
            }
        }

        if (typeof processEvents === "function") {
            processEvents();
        }
        var aShoes = collectAttachedWardrobeItems(oTarget, "shoes");
        var aFloorNodes = [oTarget];
        for (var sh = 0; sh < aShoes.length; sh++) {
            if (aShoes[sh].visible) aFloorNodes.push(aShoes[sh].nodeRef);
        }
        if (sMode !== "lie_on_object") {
            var nAfterMinY = measureMinWorldYCm(aFloorNodes);
            var nFloorCheck = (sMode === "stand_on_surface" && oSurfBox) ? oSurfBox.topYCm : nFloorYCm;
            if (nAfterMinY !== null && nAfterMinY < nFloorCheck - 0.1) {
                var oYFix = findPropertyOnNode(oTarget, "YTranslate");
                if (oYFix && typeof oYFix.getValue === "function") {
                    oYFix.setValue(nTime, oYFix.getValue(nTime) + (nFloorCheck - nAfterMinY));
                    if (typeof processEvents === "function") processEvents();
                }
            }
        }

        var oQaReport = (oPayload.validateQa !== false) ? runValidateSceneQaAction({ target: oPayload.target, floorZ: oPayload.floorZ || 0 }) : null;
        var sSurfTitle = oSurfNode ? String(oSurfNode.getLabel() || oSurfNode.getName()) : null;
        if (hubPrint) {
            hubPrint("Смысловая поза DAZ '" + sMode + "' применена" + (sSurfTitle ? (" к '" + sSurfTitle + "'") : (" на пол Y=" + nFloorYCm + " см")) + ".");
        }

        return {
            figure: String(oTarget.getLabel() || oTarget.getName()),
            mode: sMode,
            targetObject: sSurfTitle,
            surfaceBbox: oSurfBox,
            floorYCm: nFloorYCm,
            contactZones: collectDazBodyContactZones(oTarget),
            qaReport: oQaReport
        };
    }

    function runImport3dFileAction(oPayload, hubPrint) {
        var sPath = String(oPayload.path || "").trim();
        if (!sPath || !(new DzFileInfo(sPath)).exists()) {
            throw new Error("Файл импорта не найден: " + sPath);
        }

        var oImportMgr = App.getImportMgr();
        if (!oImportMgr) {
            throw new Error("ImportMgr недоступен.");
        }

        var oImporter = (typeof oImportMgr.findImporter === "function") ? oImportMgr.findImporter(sPath) : null;
        if (!oImporter && sPath.toLowerCase().indexOf(".fbx") !== -1) {
            oImporter = oImportMgr.findImporterByClassName("DzFbxImporter");
        }
        if (!oImporter) {
            throw new Error("Не найден подходящий импортер для файла: " + sPath);
        }

        var oSettings = new DzFileIOSettings();
        if (oPayload.silent !== false) {
            oSettings.setIntValue("RunSilent", 1);
        }
        if (sPath.toLowerCase().indexOf(".fbx") !== -1) {
            oSettings.setBoolValue("doTake", true);
        }

        var nStatus = oImporter.readFile(sPath, oSettings);
        oImporter.deleteLater();
        if (nStatus !== 0) {
            throw new Error("Импортер вернул код ошибки " + nStatus + " для " + sPath);
        }

        hubPrint("Успешно импортирован файл: " + sPath);
        return { path: sPath, status: nStatus };
    }

    function selectNodeHierarchyEs5(oRootNode) {
        if (!oRootNode) return;
        oRootNode.select(true);
        if (typeof oRootNode.getNodeChildren === "function") {
            var aChildren = oRootNode.getNodeChildren(true);
            for (var i = 0; i < aChildren.length; i++) {
                if (aChildren[i]) {
                    aChildren[i].select(true);
                }
            }
        }
    }

    function runExportFbxAction(oPayload, hubPrint) {
        var sRawPath = String(oPayload.path || oPayload.exportPath || "").trim();
        if (!sRawPath) {
            throw new Error("Для export_fbx требуется параметр path (или exportPath).");
        }
        var sOutPath = sRawPath.replace(/\\/g, "/");
        var oOutInfo = new DzFileInfo(sOutPath);
        var sParentDir = String(oOutInfo.path() || "").replace(/\\/g, "/");
        if (sParentDir) {
            var oParentDir = new DzDir(sParentDir);
            if (!oParentDir.exists()) {
                oParentDir.mkpath(sParentDir);
            }
        }

        var oExportMgr = App.getExportMgr();
        if (!oExportMgr) {
            throw new Error("ExportMgr недоступен в DAZ Studio.");
        }
        var oExporter = oExportMgr.findExporterByClassName("DzFbxExporter");
        if (!oExporter) {
            throw new Error("Экспортёр DzFbxExporter не найден (проверьте плагин FBX в DAZ Studio).");
        }

        var bIncludeAnimation = (oPayload.includeAnimation === true || oPayload.doAnims === true);
        var bExportMorphs = (oPayload.exportMorphs !== false && oPayload.doMorphs !== false);
        var bSelectedOnly = (oPayload.selectedOnly === true || oPayload.doSelected === true);
        var bIncludeChildren = (oPayload.includeChildren !== false);
        var bEmbedTextures = (oPayload.embedTextures === true || oPayload.doEmbed === true);
        var bCollectTextures = (oPayload.collectTextures !== false && oPayload.doCollectTextures !== false);
        var bMergeClothing = (oPayload.mergeClothing === true || oPayload.doMergeClothing === true);
        var bDoSubD = (oPayload.doSubD === true);

        var sTargetQuery = String(oPayload.target || "").trim();
        var aSavedSelection = [];
        var bSelectionChanged = false;
        if (sTargetQuery) {
            var oTargetNode = findTargetNode(sTargetQuery);
            if (!oTargetNode) {
                oExporter.deleteLater();
                throw new Error("Не найден целевой узел для export_fbx: " + sTargetQuery);
            }
            var nTotalSelScan = Scene.getNumNodes();
            for (var sIdx = 0; sIdx < nTotalSelScan; sIdx++) {
                var oN = Scene.getNode(sIdx);
                if (oN && oN.isSelected()) {
                    aSavedSelection.push(oN);
                }
            }
            Scene.selectAllNodes(false);
            if (bIncludeChildren) {
                selectNodeHierarchyEs5(oTargetNode);
            } else {
                oTargetNode.select(true);
            }
            bSelectedOnly = true;
            bSelectionChanged = true;
        }

        var nStatus = -1;
        try {
            var oSettings = new DzFileIOSettings();
            oSettings.setBoolValue("doSelected", bSelectedOnly);
            oSettings.setBoolValue("doVisible", true);
            oSettings.setBoolValue("doFigures", true);
            oSettings.setBoolValue("doProps", true);
            oSettings.setBoolValue("doLights", false);
            oSettings.setBoolValue("doCameras", false);
            oSettings.setBoolValue("doAnims", bIncludeAnimation);
            oSettings.setBoolValue("doMorphs", bExportMorphs);
            oSettings.setBoolValue("doEmbed", bEmbedTextures);
            oSettings.setBoolValue("doCollectTextures", bCollectTextures);
            oSettings.setBoolValue("doMergeClothing", bMergeClothing);
            oSettings.setBoolValue("doSubD", bDoSubD);
            oSettings.setStringValue("Preset", "FBX 2014 -- Binary");
            oSettings.setIntValue("RunSilent", 1);

            nStatus = oExporter.writeFile(sOutPath, oSettings);
        } finally {
            oExporter.deleteLater();
            if (bSelectionChanged) {
                Scene.selectAllNodes(false);
                for (var rIdx = 0; rIdx < aSavedSelection.length; rIdx++) {
                    if (aSavedSelection[rIdx]) {
                        aSavedSelection[rIdx].select(true);
                    }
                }
            }
        }

        if (nStatus !== 0) {
            throw new Error("DzFbxExporter завершился с кодом ошибки " + nStatus + " для " + sOutPath);
        }

        hubPrint("FBX (Binary) экспортирован из DAZ Studio: " + sOutPath + " (морфы=" + bExportMorphs + ", камеры=false, свет=false).");
        return {
            exportedPath: sOutPath,
            nodeCount: Scene.getNumNodes(),
            selectedOnly: bSelectedOnly,
            includeMorphs: bExportMorphs,
            includeAnimation: bIncludeAnimation,
            fbxFormat: "FBX 2014 -- Binary",
            coordinateSystem: { upAxis: "+Y", forwardAxis: "+Z", unitScaleCm: 1.0 }
        };
    }

    function collectNodeBoneLookupEs5(oNode) {
        var oMap = {};
        var nCount = 0;
        var aSample = [];
        if (oNode && typeof oNode.getAllBones === "function") {
            var aBones = oNode.getAllBones();
            if (aBones) {
                nCount = aBones.length;
                for (var i = 0; i < aBones.length; i++) {
                    var oBone = aBones[i];
                    if (!oBone) continue;
                    var sBName = String(oBone.getName() || "");
                    if (sBName) {
                        oMap[sBName.toLowerCase()] = true;
                        if (aSample.length < 16) {
                            aSample.push(sBName);
                        }
                    }
                }
            }
        }
        return {
            count: nCount,
            map: oMap,
            sample: aSample
        };
    }

    function collectNodeGenerationModifierHintsEs5(oNode) {
        var oHints = {
            hasFacs: false,
            isG9: false,
            isG81: false,
            isG8: false,
            isG3: false,
            isG2: false,
            isG1: false
        };
        if (!oNode || typeof oNode.getObject !== "function") return oHints;
        var oObj = oNode.getObject();
        if (!oObj || typeof oObj.getNumModifiers !== "function") return oHints;

        var nMods = Math.min(oObj.getNumModifiers(), 400);
        for (var i = 0; i < nMods; i++) {
            var oMod = oObj.getModifier(i);
            if (!oMod) continue;
            var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
            var sMName = String(oMod.getName() || "").toLowerCase();
            var sCName = oChan ? String(oChan.getName() || "").toLowerCase() : "";
            var sCPath = (oChan && typeof oChan.getPath === "function") ? String(oChan.getPath() || "").toLowerCase() : "";
            var sHay = sMName + " " + sCName + " " + sCPath;

            if (sHay.indexOf("facs_") !== -1 || sHay.indexOf("/facs") !== -1 || sHay.indexOf("facs ") !== -1) {
                oHints.hasFacs = true;
            }
            if (sHay.indexOf("genesis 9") !== -1 || sHay.indexOf("genesis9") !== -1) {
                oHints.isG9 = true;
            } else if (sHay.indexOf("genesis 8.1") !== -1 || sHay.indexOf("genesis8_1") !== -1 || sHay.indexOf("genesis 8_1") !== -1) {
                oHints.isG81 = true;
            } else if (sHay.indexOf("genesis 8") !== -1 || sHay.indexOf("genesis8") !== -1) {
                oHints.isG8 = true;
            } else if (sHay.indexOf("genesis 3") !== -1 || sHay.indexOf("genesis3") !== -1) {
                oHints.isG3 = true;
            } else if (sHay.indexOf("genesis 2") !== -1 || sHay.indexOf("genesis2") !== -1) {
                oHints.isG2 = true;
            } else if (sHay.indexOf("genesis") !== -1) {
                oHints.isG1 = true;
            }
        }
        return oHints;
    }

    function detectGenderHintEs5(sMeta) {
        if (/(female|woman|girl|g2f|g3f|g8f|g8\.?1f|8_1f|victoria)/.test(sMeta)) {
            return "female";
        }
        if (/(\bmale\b|_male|man\b|boy\b|g2m|g3m|g8m|g8\.?1m|8_1m|michael)/.test(sMeta)) {
            return "male";
        }
        return "unknown";
    }

    function detectGenerationForFigureEs5(oNode) {
        var sName = String(oNode.getName() || "");
        var sLabel = String(oNode.getLabel() || sName);
        var sClass = String(oNode.className ? oNode.className() : "");
        var sAssetUri = (typeof oNode.getAssetUri === "function") ? String(oNode.getAssetUri() || "") : "";
        var sElementId = (typeof oNode.getElementID === "function") ? String(oNode.getElementID() || "") : "";
        var oFollow = (typeof oNode.getFollowTarget === "function") ? oNode.getFollowTarget() : null;

        var oBoneInfo = collectNodeBoneLookupEs5(oNode);
        var oBoneMap = oBoneInfo.map;
        var oHints = collectNodeGenerationModifierHintsEs5(oNode);
        var sMeta = (sName + " " + sLabel + " " + sAssetUri + " " + sElementId).toLowerCase();
        var sGender = detectGenderHintEs5(sMeta);

        var bHasLThighSnake = !!oBoneMap["l_thigh"];
        var bHasRThighSnake = !!oBoneMap["r_thigh"];
        var bHasLUpperArmSnake = !!oBoneMap["l_upperarm"];
        var bHasSpine4Snake = !!(oBoneMap["spine1"] && oBoneMap["spine4"]);

        var bHasBendRig = !!(oBoneMap["lthighbend"] && oBoneMap["lshldrbend"]);
        var bHasLegacyRig = !!(oBoneMap["lthigh"] && oBoneMap["lshldr"] && !bHasBendRig);
        var bHasG81FaceBones = !!(oBoneMap["luppereyelidinner"] || oBoneMap["lbrowinner"] || oBoneMap["lnostril"] || oBoneMap["l_uppereyelidinner"]);
        var bHasMetatarsals = !!oBoneMap["lmetatarsals"];
        var bHasPectoral = !!oBoneMap["lpectoral"];
        var bHasAbdomen2 = !!oBoneMap["abdomen2"];

        var sGeneration = "Unknown";
        var sFamily = "Unknown";
        var sConfidence = "low";
        var aMarkers = [];

        if (bHasLThighSnake || bHasRThighSnake || bHasLUpperArmSnake || (bHasSpine4Snake && !bHasLegacyRig && !bHasBendRig) || /(genesis[\s_\-]*9|\bg9\b)/.test(sMeta) || oHints.isG9) {
            sGeneration = (sGender === "male") ? "G9M" : ((sGender === "female") ? "G9F" : "G9");
            sFamily = "Genesis 9";
            sConfidence = (bHasLThighSnake || bHasLUpperArmSnake) ? "high" : "medium";
            if (bHasLThighSnake) aMarkers.push("bone:l_thigh");
            if (bHasLUpperArmSnake) aMarkers.push("bone:l_upperarm");
            if (oHints.isG9) aMarkers.push("mod:Genesis9");
        } else if (/(genesis[\s_\-]*8[_\s\.\-]*1|\bg8\.?1[fm]?\b|victoria[\s_]*8\.?1|michael[\s_]*8\.?1)/.test(sMeta) || oHints.isG81 || (bHasBendRig && (oHints.hasFacs || bHasG81FaceBones))) {
            sGeneration = (sGender === "male") ? "G8.1M" : ((sGender === "female") ? "G8.1F" : "G8.1");
            sFamily = "Genesis 8.1";
            sConfidence = (bHasBendRig && (oHints.hasFacs || bHasG81FaceBones || oHints.isG81)) ? "high" : "medium";
            if (bHasBendRig) aMarkers.push("bone:lThighBend+lShldrBend");
            if (oHints.hasFacs) aMarkers.push("mod:FACS");
            if (bHasG81FaceBones) aMarkers.push("bone:G8.1Face");
        } else if (/(genesis[\s_\-]*8|\bg8[fm]?\b|victoria[\s_]*8|michael[\s_]*8)/.test(sMeta) || oHints.isG8) {
            sGeneration = (sGender === "male") ? "G8M" : ((sGender === "female") ? "G8F" : "G8");
            sFamily = "Genesis 8";
            sConfidence = bHasBendRig ? "high" : "medium";
            if (bHasBendRig) aMarkers.push("bone:lThighBend+lShldrBend");
            if (oHints.isG8) aMarkers.push("mod:Genesis8");
        } else if (/(genesis[\s_\-]*3|\bg3[fm]?\b|victoria[\s_]*7|michael[\s_]*7)/.test(sMeta) || oHints.isG3) {
            sGeneration = (sGender === "male") ? "G3M" : ((sGender === "female") ? "G3F" : "G3");
            sFamily = "Genesis 3";
            sConfidence = bHasBendRig ? "high" : "medium";
            if (bHasBendRig) aMarkers.push("bone:lThighBend+lShldrBend");
            if (oHints.isG3) aMarkers.push("mod:Genesis3");
        } else if (bHasBendRig) {
            sGeneration = (sGender === "male") ? "G8M" : ((sGender === "female") ? "G8F" : "G8");
            sFamily = "Genesis 8 (or 3)";
            sConfidence = "medium";
            aMarkers.push("bone:lThighBend+lShldrBend");
            aMarkers.push("fallback:g3_g8_rig");
        } else if (/(genesis[\s_\-]*2|\bg2[fm]?\b|victoria[\s_]*6|michael[\s_]*6)/.test(sMeta) || oHints.isG2 || (bHasLegacyRig && (bHasMetatarsals || bHasPectoral))) {
            sGeneration = (sGender === "male") ? "G2M" : ((sGender === "female") ? "G2F" : "G2");
            sFamily = "Genesis 2";
            sConfidence = bHasLegacyRig ? "high" : "medium";
            if (bHasLegacyRig) aMarkers.push("bone:lThigh+lShldr");
            if (bHasMetatarsals) aMarkers.push("bone:lMetatarsals");
            if (oHints.isG2) aMarkers.push("mod:Genesis2");
        } else if (bHasLegacyRig || /(genesis[\s_\-]*1|\bg1\b|victoria[\s_]*5|michael[\s_]*5|\bgenesis\b)/.test(sMeta) || oHints.isG1 || bHasAbdomen2) {
            sGeneration = "G1";
            sFamily = "Genesis 1";
            sConfidence = bHasLegacyRig ? "high" : "medium";
            if (bHasLegacyRig) aMarkers.push("bone:lThigh+lShldr");
            if (bHasAbdomen2) aMarkers.push("bone:abdomen2");
        }

        return {
            name: sName,
            label: sLabel,
            className: sClass,
            isCharacterFigure: !oFollow,
            followTarget: oFollow ? String(oFollow.getLabel() || oFollow.getName()) : "",
            generation: sGeneration,
            family: sFamily,
            gender: sGender,
            confidence: sConfidence,
            boneCount: oBoneInfo.count,
            assetUri: sAssetUri,
            markers: aMarkers
        };
    }

    function collectSceneNodeCollisionsEs5(bIncludeBones) {
        var oByName = {};
        var oByNameLower = {};
        var oByLabel = {};
        var oBonesByName = {};

        var nTotal = Scene.getNumNodes();
        for (var i = 0; i < nTotal; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode) continue;

            var bIsBone = oNode.inherits("DzBone");
            var sName = String(oNode.getName() || "");
            var sLabel = String(oNode.getLabel() || "");
            var sClass = String(oNode.className ? oNode.className() : "");
            var oParent = oNode.getNodeParent();
            var oEntry = {
                index: i,
                name: sName,
                label: sLabel,
                className: sClass,
                parent: oParent ? String(oParent.getName() || "") : "",
                isBone: bIsBone
            };

            if (bIsBone) {
                if (sName) {
                    if (!oBonesByName[sName]) oBonesByName[sName] = [];
                    oBonesByName[sName].push(oEntry);
                }
                if (!bIncludeBones) {
                    continue;
                }
            }

            if (sName) {
                if (!oByName[sName]) oByName[sName] = [];
                oByName[sName].push(oEntry);

                var sLow = sName.toLowerCase();
                if (!oByNameLower[sLow]) oByNameLower[sLow] = [];
                oByNameLower[sLow].push(oEntry);
            }
            if (sLabel) {
                if (!oByLabel[sLabel]) oByLabel[sLabel] = [];
                oByLabel[sLabel].push(oEntry);
            }
        }

        function extractDuplicates(oBuckets, nCap) {
            var aOut = [];
            for (var sKey in oBuckets) {
                if (!oBuckets.hasOwnProperty(sKey)) continue;
                var aList = oBuckets[sKey];
                if (aList && aList.length > 1) {
                    aOut.push({
                        key: sKey,
                        count: aList.length,
                        nodes: aList.slice(0, 10)
                    });
                    if (aOut.length >= nCap) break;
                }
            }
            return aOut;
        }

        var aNameCols = extractDuplicates(oByName, 40);
        var aCiNameCols = extractDuplicates(oByNameLower, 40);
        var aLabelCols = extractDuplicates(oByLabel, 40);
        var aBoneCols = extractDuplicates(oBonesByName, 20);

        return {
            hasCollisions: (aNameCols.length > 0 || aCiNameCols.length > 0 || aLabelCols.length > 0),
            nameCollisionCount: aNameCols.length,
            caseInsensitiveNameCollisionCount: aCiNameCols.length,
            labelCollisionCount: aLabelCols.length,
            boneNameCollisionCount: aBoneCols.length,
            nameCollisions: aNameCols,
            caseInsensitiveNameCollisions: aCiNameCols,
            labelCollisions: aLabelCols,
            boneNameCollisionsSample: aBoneCols
        };
    }

    function runDetectGenerationAction(oPayload) {
        var sTargetQuery = String((oPayload && oPayload.target) || "").trim();
        var aFigures = [];
        var oCollisions = collectSceneNodeCollisionsEs5(oPayload && oPayload.includeBones === true);

        if (sTargetQuery) {
            var oTarget = findTargetNode(sTargetQuery);
            if (!oTarget) {
                throw new Error("Не найден целевой узел для detect_generation: " + sTargetQuery);
            }
            aFigures.push(detectGenerationForFigureEs5(oTarget));
        } else {
            var nTotal = Scene.getNumNodes();
            for (var i = 0; i < nTotal; i++) {
                var oNode = Scene.getNode(i);
                if (!oNode) continue;
                if (oNode.inherits("DzFigure") || oNode.inherits("DzSkeleton")) {
                    aFigures.push(detectGenerationForFigureEs5(oNode));
                }
            }
        }

        var oPrimary = null;
        for (var f = 0; f < aFigures.length; f++) {
            if (aFigures[f].isCharacterFigure) {
                oPrimary = aFigures[f];
                break;
            }
        }
        if (!oPrimary && aFigures.length > 0) {
            oPrimary = aFigures[0];
        }

        return {
            target: sTargetQuery,
            primaryGeneration: oPrimary ? oPrimary.generation : "Unknown",
            primaryFamily: oPrimary ? oPrimary.family : "Unknown",
            primaryFigure: oPrimary ? oPrimary.label : "",
            figuresCount: aFigures.length,
            figures: aFigures,
            collisions: oCollisions
        };
    }

    function isNodeScopedToTargetEs5(oNode, oTarget) {
        if (!oTarget) return true;
        if (oNode === oTarget) return true;
        if (isNodeDescendantOf(oNode, oTarget)) return true;
        var oFollow = (typeof oNode.getFollowTarget === "function") ? oNode.getFollowTarget() : null;
        return (oFollow === oTarget);
    }

    function classifyPreflightHideReasonEs5(oNode, bHideEyelashes, bHideEyebrows, bHideGeoshells) {
        if (!oNode) return "";
        var sClass = String(oNode.className ? oNode.className() : "");
        var sName = String(oNode.getName() || "");
        var sLabel = String(oNode.getLabel() || "");
        var sHay = sName + " " + sLabel;
        var sLow = sHay.toLowerCase();

        var bIsGeoshell = oNode.inherits("DzGeometryShellNode")
            || sClass === "DzGeometryShellNode"
            || sLow.indexOf("geometry shell") !== -1
            || hasAnyWordToken(sHay, ["geoshell", "geometryshell"]);
        if (bHideGeoshells && bIsGeoshell) {
            return "geoshell";
        }

        var bIsRootCharacter = (oNode.inherits("DzFigure") || oNode.inherits("DzSkeleton"))
            && (typeof oNode.getFollowTarget !== "function" || !oNode.getFollowTarget());
        if (bIsRootCharacter) {
            return "";
        }

        if (bHideEyelashes && hasAnyWordToken(sHay, ["eyelash", "eyelashes", "lash", "lashes", "tear", "tears", "eyemoisture", "moisture", "caruncle"])) {
            return "eyelashes_or_tear";
        }
        if (bHideEyebrows && hasAnyWordToken(sHay, ["eyebrow", "eyebrows", "brow", "brows"])) {
            return "eyebrows";
        }
        return "";
    }

    function hideNodeForPreflightEs5(oNode, sReason, aHiddenOut) {
        var bWasVisible = (typeof oNode.isVisible === "function") ? oNode.isVisible() : true;
        var bChanged = false;

        if (bWasVisible && typeof oNode.setVisible === "function") {
            oNode.setVisible(false);
            bChanged = true;
        }

        if (typeof oNode.getNumProperties === "function") {
            var nProps = oNode.getNumProperties();
            for (var p = 0; p < nProps; p++) {
                var oProp = oNode.getProperty(p);
                if (!oProp || typeof oProp.setValue !== "function") continue;
                var sNorm = normalizeKey(oProp.getLabel() || oProp.getName());
                if (sNorm === "visible" || sNorm === "visibleinrender" || sNorm === "visibleinviewport") {
                    var vCur = (typeof oProp.getBoolValue === "function") ? oProp.getBoolValue() : ((typeof oProp.getValue === "function") ? oProp.getValue() : null);
                    if (vCur !== false && vCur !== 0) {
                        oProp.setValue(false);
                        bChanged = true;
                    }
                }
            }
        }

        aHiddenOut.push({
            name: String(oNode.getName() || ""),
            label: String(oNode.getLabel() || ""),
            className: String(oNode.className ? oNode.className() : ""),
            reason: sReason,
            wasVisible: bWasVisible,
            changed: bChanged
        });
    }

    function tryResetSingleSubDPropEs5(oNode, oProp, aSubdOut) {
        if (!oProp || typeof oProp.setValue !== "function") return;
        var sPName = String(oProp.getName() || "");
        var sPLabel = String(oProp.getLabel() || sPName);
        var sNormName = normalizeKey(sPName);
        var sNormLabel = normalizeKey(sPLabel);

        var bIsResolution = (sNormName === "lodlevel" || sNormName === "meshresolution" || sNormLabel === "meshresolution");
        var bIsSubdLevel = (sNormName === "subdivisionlevel" || sNormName === "subdlevel" || sNormName === "viewsubdlevel" || sNormName === "rendersubdlevel"
            || sNormLabel === "subdivisionlevel" || sNormLabel === "subdlevel" || sNormLabel === "viewsubdlevel" || sNormLabel === "rendersubdlevel"
            || sNormLabel === "renderdivisionlevel");

        if (!bIsResolution && !bIsSubdLevel) return;

        var vOld = (typeof oProp.getValue === "function") ? oProp.getValue() : null;
        if (bIsResolution && typeof oProp.getNumItems === "function" && typeof oProp.getItemString === "function") {
            var nItems = oProp.getNumItems();
            var nBaseIdx = 0;
            for (var k = 0; k < nItems; k++) {
                var sItem = String(oProp.getItemString(k) || "").toLowerCase();
                if (sItem.indexOf("base") !== -1) {
                    nBaseIdx = k;
                    break;
                }
            }
            if (vOld !== nBaseIdx) {
                oProp.setValue(nBaseIdx);
                aSubdOut.push({
                    node: String(oNode.getLabel() || oNode.getName()),
                    property: sPLabel || sPName,
                    oldValue: vOld,
                    newValue: nBaseIdx
                });
            }
            return;
        }

        if (typeof vOld === "number" && vOld !== 0) {
            oProp.setValue(0);
            aSubdOut.push({
                node: String(oNode.getLabel() || oNode.getName()),
                property: sPLabel || sPName,
                oldValue: vOld,
                newValue: 0
            });
        }
    }

    function resetNodeSubDToZeroEs5(oNode, aSubdOut) {
        if (!oNode) return;
        if (typeof oNode.getNumProperties === "function") {
            var nProps = oNode.getNumProperties();
            for (var p = 0; p < nProps; p++) {
                tryResetSingleSubDPropEs5(oNode, oNode.getProperty(p), aSubdOut);
            }
        }

        var oObj = (typeof oNode.getObject === "function") ? oNode.getObject() : null;
        if (oObj && typeof oObj.getNumModifiers === "function") {
            var nMods = oObj.getNumModifiers();
            for (var m = 0; m < nMods; m++) {
                var oMod = oObj.getModifier(m);
                if (!oMod) continue;
                var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
                if (oChan) {
                    tryResetSingleSubDPropEs5(oNode, oChan, aSubdOut);
                }
                if (typeof oMod.getNumProperties === "function") {
                    var nMProps = oMod.getNumProperties();
                    for (var mp = 0; mp < nMProps; mp++) {
                        tryResetSingleSubDPropEs5(oNode, oMod.getProperty(mp), aSubdOut);
                    }
                }
            }
        }
    }

    function tryApplyDForceFreezePropEs5(oNode, sModName, oProp, bIsDForceContext, aDForceOut) {
        if (!oProp || typeof oProp.setValue !== "function") return;
        var sPName = String(oProp.getName() || "");
        var sPLabel = String(oProp.getLabel() || sPName);
        var sNormName = normalizeKey(sPName);
        var sNormLabel = normalizeKey(sPLabel);
        var sPath = (typeof oProp.getPath === "function") ? String(oProp.getPath() || "").toLowerCase() : "";
        var bInSimContext = bIsDForceContext || (sPath.indexOf("sim") !== -1 || sPath.indexOf("dforce") !== -1);

        var bFreezeProp = (sNormName === "freezesimulation" || sNormLabel === "freezesimulation"
            || (bInSimContext && (sNormName === "freeze" || sNormLabel === "freeze")));
        var bDisableSimProp = (sNormName === "visibleinsimulation" || sNormLabel === "visibleinsimulation"
            || sNormName === "enablesimulation" || sNormLabel === "enablesimulation"
            || (bInSimContext && (sNormName === "simulate" || sNormLabel === "simulate")));

        if (!bFreezeProp && !bDisableSimProp) return;

        var bTargetVal = bFreezeProp ? true : false;
        var vOld = (typeof oProp.getBoolValue === "function") ? oProp.getBoolValue() : ((typeof oProp.getValue === "function") ? oProp.getValue() : null);
        if (vOld === bTargetVal || (bTargetVal === true && vOld === 1) || (bTargetVal === false && vOld === 0)) {
            return;
        }

        oProp.setValue(bTargetVal);
        aDForceOut.push({
            node: String(oNode.getLabel() || oNode.getName()),
            modifier: sModName || "",
            property: sPLabel || sPName,
            oldValue: vOld,
            newValue: bTargetVal
        });
    }

    function freezeNodeDForceEs5(oNode, aDForceOut) {
        if (!oNode) return;
        if (typeof oNode.getNumProperties === "function") {
            var nProps = oNode.getNumProperties();
            for (var p = 0; p < nProps; p++) {
                tryApplyDForceFreezePropEs5(oNode, "", oNode.getProperty(p), false, aDForceOut);
            }
        }

        var oObj = (typeof oNode.getObject === "function") ? oNode.getObject() : null;
        if (oObj && typeof oObj.getNumModifiers === "function") {
            var nMods = oObj.getNumModifiers();
            for (var m = 0; m < nMods; m++) {
                var oMod = oObj.getModifier(m);
                if (!oMod) continue;
                var sModClass = String(oMod.className ? oMod.className() : "");
                var sModName = String(oMod.getLabel ? (oMod.getLabel() || oMod.getName() || "") : (oMod.getName() || ""));
                var sModHay = (sModClass + " " + sModName).toLowerCase();
                var bDForceMod = (sModHay.indexOf("dforce") !== -1 || sModHay.indexOf("dynamicsurface") !== -1 || sModHay.indexOf("simulation") !== -1);

                var oChan = (typeof oMod.getValueChannel === "function") ? oMod.getValueChannel() : null;
                if (oChan) {
                    tryApplyDForceFreezePropEs5(oNode, sModName, oChan, bDForceMod, aDForceOut);
                }
                if (typeof oMod.getNumProperties === "function") {
                    var nMProps = oMod.getNumProperties();
                    for (var mp = 0; mp < nMProps; mp++) {
                        tryApplyDForceFreezePropEs5(oNode, sModName, oMod.getProperty(mp), bDForceMod, aDForceOut);
                    }
                }
            }
        }

        var oShape = (oObj && typeof oObj.getCurrentShape === "function") ? oObj.getCurrentShape() : null;
        if (oShape && typeof oShape.getNumMaterials === "function") {
            var nMats = oShape.getNumMaterials();
            for (var mt = 0; mt < nMats; mt++) {
                var oMat = oShape.getMaterial(mt);
                if (!oMat) continue;
                var oSimProp = findMaterialProperty(oMat, ["Freeze Simulation", "Visible in Simulation", "Dynamics Strength"]);
                if (oSimProp) {
                    var sMatLbl = String(oMat.getLabel() || oMat.getName() || "");
                    var sSimNorm = normalizeKey(oSimProp.getLabel() || oSimProp.getName());
                    if (sSimNorm === "freezesimulation" || sSimNorm === "visibleinsimulation") {
                        tryApplyDForceFreezePropEs5(oNode, "Material:" + sMatLbl, oSimProp, true, aDForceOut);
                    }
                }
            }
        }
    }

    function runPreflightExportAction(oPayload, hubPrint) {
        var sTargetQuery = String((oPayload && oPayload.target) || "").trim();
        var oTarget = null;
        if (sTargetQuery) {
            oTarget = findTargetNode(sTargetQuery);
            if (!oTarget) {
                throw new Error("Не найден целевой узел для preflight_export: " + sTargetQuery);
            }
        }

        var bHideEyelashes = !(oPayload && (oPayload.hideEyelashes === false || oPayload.hideLashes === false));
        var bHideEyebrows = !(oPayload && (oPayload.hideEyebrows === false || oPayload.hideBrows === false));
        var bHideGeoshells = !(oPayload && (oPayload.hideGeoshells === false || oPayload.hideShells === false));
        var bSetSubDZero = !(oPayload && (oPayload.setSubDZero === false || oPayload.subdZero === false));
        var bFreezeDForce = !(oPayload && (oPayload.freezeDForce === false || oPayload.freezeSimulation === false));
        var bRunDetect = !(oPayload && oPayload.detectGeneration === false);

        var aHiddenNodes = [];
        var aSubdResetNodes = [];
        var aDForceFrozen = [];
        var nScopedCount = 0;

        var nTotal = Scene.getNumNodes();
        for (var i = 0; i < nTotal; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode) continue;
            if (oNode.inherits("DzBone") || oNode.inherits("DzCamera") || oNode.inherits("DzLight")) continue;
            if (oTarget && !isNodeScopedToTargetEs5(oNode, oTarget)) continue;

            nScopedCount++;

            var sHideReason = classifyPreflightHideReasonEs5(oNode, bHideEyelashes, bHideEyebrows, bHideGeoshells);
            if (sHideReason) {
                hideNodeForPreflightEs5(oNode, sHideReason, aHiddenNodes);
            }

            if (bSetSubDZero) {
                resetNodeSubDToZeroEs5(oNode, aSubdResetNodes);
            }

            if (bFreezeDForce) {
                freezeNodeDForceEs5(oNode, aDForceFrozen);
            }
        }

        var oGenerationInfo = bRunDetect ? runDetectGenerationAction(oPayload || {}) : null;

        if (hubPrint) {
            hubPrint("Preflight DAZ завершён: скрыто=" + aHiddenNodes.length
                + ", SubD=0 (" + aSubdResetNodes.length + ")"
                + ", dForce заморожен (" + aDForceFrozen.length + ")"
                + (oGenerationInfo ? (", поколение=" + oGenerationInfo.primaryGeneration) : "")
                + ".");
        }

        return {
            target: sTargetQuery,
            scopedNodesCount: nScopedCount,
            options: {
                hideEyelashes: bHideEyelashes,
                hideEyebrows: bHideEyebrows,
                hideGeoshells: bHideGeoshells,
                setSubDZero: bSetSubDZero,
                freezeDForce: bFreezeDForce
            },
            hiddenCount: aHiddenNodes.length,
            hiddenNodes: aHiddenNodes,
            subdResetCount: aSubdResetNodes.length,
            subdResetNodes: aSubdResetNodes,
            dforceFrozenCount: aDForceFrozen.length,
            dforceFrozenItems: aDForceFrozen,
            generation: oGenerationInfo
        };
    }

    function runCaptureQaViewsAction(oPayload) {
        var oVpMgr = (typeof MainWindow !== "undefined" && MainWindow) ? MainWindow.getViewportMgr() : null;
        var oActiveVp = oVpMgr ? oVpMgr.getActiveViewport() : null;
        var o3dVp = oActiveVp ? oActiveVp.get3DViewport() : null;
        if (!o3dVp) {
            throw new Error("Активный 3D Viewport DAZ Studio недоступен.");
        }

        var sOutDir = String(oPayload.outputDir || "").replace(/\\/g, "/");
        if (!sOutDir) {
            var sTmp = (typeof App.getTempPath === "function") ? String(App.getTempPath()) : getBridgeDir();
            sOutDir = (sTmp + "/Universal3DHub_QA").replace(/\\/g, "/");
        }
        (new DzDir(sOutDir)).mkpath(sOutDir);

        var sPrefix = String(oPayload.prefix || "qa").replace(/[^A-Za-z0-9_\-]+/g, "_") || "qa";
        var aViews = (oPayload.views instanceof Array && oPayload.views.length > 0)
            ? oPayload.views
            : ["front", "side_r", "back", "top_3q"];

        var oTarget = findTargetNode(String(oPayload.target || ""));
        var oCenter = new DzVec3(0, 90, 0);
        var nRadius = 95;
        if (oTarget && typeof oTarget.getWSBoundingBox === "function") {
            var oBox = oTarget.getWSBoundingBox();
            if (oBox && oBox.isValid && oBox.isValid()) {
                oCenter = new DzVec3(
                    (oBox.minX + oBox.maxX) * 0.5,
                    (oBox.minY + oBox.maxY) * 0.5,
                    (oBox.minZ + oBox.maxZ) * 0.5
                );
                var dx = oBox.maxX - oBox.minX;
                var dy = oBox.maxY - oBox.minY;
                var dz = oBox.maxZ - oBox.minZ;
                nRadius = Math.max(25, Math.sqrt(dx * dx + dy * dy + dz * dz) * 0.5);
            }
        }

        var nDist = Math.max(nRadius * 2.4, 120);
        var oOffsets = {
            front: new DzVec3(0, 0, nDist),
            side_r: new DzVec3(nDist, 0, 0),
            back: new DzVec3(0, 0, -nDist),
            top_3q: new DzVec3(nDist * 0.65, nDist * 0.55, nDist * 0.65)
        };

        var oPrevCam = (typeof o3dVp.getCamera === "function") ? o3dVp.getCamera() : null;
        var oTempCam = new DzBasicCamera(DzBasicCamera.GENERAL_CAMERA);
        oTempCam.setName("Hub_QA_Cam");
        if (typeof oTempCam.setFocalLength === "function") {
            oTempCam.setFocalLength(45);
        }
        Scene.addNode(oTempCam);

        var aRendered = [];
        var aImagePaths = [];
        try {
            o3dVp.setCamera(oTempCam);
            for (var i = 0; i < aViews.length; i++) {
                var sKey = String(aViews[i] || "").toLowerCase();
                var oOff = oOffsets[sKey];
                if (!oOff) continue;

                oTempCam.setLocalPos(new DzVec3(
                    oCenter.x + oOff.x,
                    oCenter.y + oOff.y,
                    oCenter.z + oOff.z
                ));
                if (typeof oTempCam.aimAt === "function") {
                    oTempCam.aimAt(oCenter);
                }
                if (typeof processEvents === "function") {
                    processEvents();
                }

                var sFilePath = sOutDir + "/" + sPrefix + "_" + sKey + ".png";
                var oImg = o3dVp.captureImage();
                if (!oImg || !oImg.save(sFilePath)) {
                    throw new Error("Не удалось сохранить QA-скриншот DAZ: " + sFilePath);
                }
                aRendered.push({ view: sKey, path: sFilePath });
                aImagePaths.push(sFilePath);
            }
        } finally {
            if (oPrevCam) {
                o3dVp.setCamera(oPrevCam);
            }
            Scene.removeNode(oTempCam);
            if (typeof processEvents === "function") {
                processEvents();
            }
        }

        return {
            outputDir: sOutDir,
            views: aRendered,
            imagePaths: aImagePaths
        };
    }

    function runValidateSceneQaAction(oPayload) {
        var nFloorY = (typeof oPayload.floorZ === "number") ? oPayload.floorZ : 0;
        var oIssues = [];
        var nNanCount = 0;
        var nEmptyMats = 0;
        var nUnmappedBones = 0;
        var nMinY = null;

        var nTotal = Scene.getNumNodes();
        for (var i = 0; i < nTotal; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode) continue;

            var sName = String(oNode.getName() || "Node_" + i);
            if (typeof oNode.getWSPos === "function") {
                var oPos = oNode.getWSPos();
                if (!isFinite(oPos.x) || !isFinite(oPos.y) || !isFinite(oPos.z)) {
                    nNanCount++;
                    oIssues.push({
                        code: "nan_matrix",
                        severity: "error",
                        object: sName,
                        zone: "transform",
                        detail: "Узел '" + sName + "' содержит NaN/Inf координаты."
                    });
                }
            }

            if (oNode.inherits("DzFigure") && typeof oNode.getWSBoundingBox === "function") {
                var oBox = oNode.getWSBoundingBox();
                if (oBox && oBox.isValid && oBox.isValid() && isFinite(oBox.minY)) {
                    if (nMinY === null || oBox.minY < nMinY) {
                        nMinY = oBox.minY;
                    }
                }
            }

            var oObj = oNode.getObject ? oNode.getObject() : null;
            var oShape = (oObj && typeof oObj.getCurrentShape === "function") ? oObj.getCurrentShape() : null;
            if (oShape && typeof oShape.getNumMaterials === "function") {
                var nMats = oShape.getNumMaterials();
                if (nMats === 0) {
                    nEmptyMats++;
                    oIssues.push({
                        code: "no_materials",
                        severity: "warning",
                        object: sName,
                        zone: "materials",
                        detail: "У узла '" + sName + "' отсутствуют материалы."
                    });
                }
            }
        }

        var nFloorDelta = (nMinY !== null) ? ((nMinY - nFloorY) / 100.0) : null;
        if (nFloorDelta !== null) {
            if (nFloorDelta > 0.03) {
                oIssues.push({
                    code: "floating_above_floor",
                    severity: "warning",
                    object: "Scene",
                    zone: "feet",
                    detail: "Фигура парит над полом (зазор " + nFloorDelta.toFixed(3) + " м)."
                });
            } else if (nFloorDelta < -0.02) {
                oIssues.push({
                    code: "sunk_below_floor",
                    severity: "warning",
                    object: "Scene",
                    zone: "feet",
                    detail: "Фигура проваливается ниже пола (глубина " + Math.abs(nFloorDelta).toFixed(3) + " м)."
                });
            }
        }

        return {
            passed: oIssues.length === 0,
            issueCount: oIssues.length,
            unmappedBones: nUnmappedBones,
            nanMatricesCount: nNanCount,
            emptyMaterialSlotsCount: nEmptyMats,
            clippingPairCount: 0,
            minZ: (nMinY !== null) ? Number((nMinY / 100.0).toFixed(4)) : null,
            floorDelta: (nFloorDelta !== null) ? Number(nFloorDelta.toFixed(4)) : null,
            issues: oIssues.slice(0, 60)
        };
    }

    function hasAnyWordToken(sHaystack, aNeedles) {
        var sPadded = " " + String(sHaystack || "").toLowerCase().replace(/[^a-z0-9]+/g, " ") + " ";
        for (var i = 0; i < aNeedles.length; i++) {
            if (sPadded.indexOf(" " + aNeedles[i] + " ") !== -1) {
                return true;
            }
        }
        return false;
    }

    function classifyWardrobeCategory(sName, sLabel, sExtraHint, bIsFigure) {
        var sHay = String(sName || "") + " " + String(sLabel || "") + " " + String(sExtraHint || "");
        if (hasAnyWordToken(sHay, ["genital", "genitals", "anatomical", "gens", "penis", "vagina", "futa"])) {
            return "anatomy";
        }
        if (hasAnyWordToken(sHay, ["hair", "ponytail", "bangs", "beard", "brow", "eyebrow", "eyelash", "lashes", "wig"])) {
            return "hair";
        }
        if (hasAnyWordToken(sHay, ["underwear", "lingerie", "bra", "panties", "panty", "brief", "briefs", "boxer", "boxers", "thong", "bikini", "corset", "bustier", "stocking", "stockings", "garter"])) {
            return "underwear";
        }
        if (hasAnyWordToken(sHay, ["shoe", "shoes", "boot", "boots", "heel", "heels", "sandal", "sandals", "sneaker", "sneakers", "pump", "pumps", "stiletto", "stilettos", "slipper", "slippers", "footwear", "highheel", "highheels"])) {
            return "shoes";
        }
        if (hasAnyWordToken(sHay, ["jewelry", "jewellery", "ring", "earring", "earrings", "necklace", "bracelet", "choker", "pendant", "tiara", "crown", "anklet", "piercing", "amulet"])) {
            return "jewelry";
        }
        if (hasAnyWordToken(sHay, ["accessory", "accessories", "glasses", "sunglass", "sunglasses", "belt", "bag", "backpack", "purse", "hat", "cap", "helmet", "glove", "gloves", "watch", "scarf", "cape", "wing", "wings", "tail", "sword", "weapon", "shield", "staff", "headwear"])) {
            return "accessories";
        }
        return bIsFigure ? "clothing" : "prop";
    }

    function normalizeWardrobeCategory(sRaw) {
        var sCat = String(sRaw || "").trim().toLowerCase();
        if (sCat === "lingerie" || sCat === "bra" || sCat === "panties") return "underwear";
        if (sCat === "footwear" || sCat === "boots" || sCat === "heels" || sCat === "shoe") return "shoes";
        if (sCat === "jewellery" || sCat === "rings" || sCat === "earrings") return "jewelry";
        if (sCat === "accessory" || sCat === "props") return "accessories";
        if (sCat === "outfit" || sCat === "garment" || sCat === "clothes") return "clothing";
        return sCat;
    }

    function matchesWardrobeCategoryFilter(sItemCat, sFilterCat) {
        var sNormFilter = normalizeWardrobeCategory(sFilterCat);
        if (!sNormFilter || sNormFilter === "all") return true;
        if (sNormFilter === "all_clothing") {
            return sItemCat === "clothing"
                || sItemCat === "underwear"
                || sItemCat === "shoes"
                || sItemCat === "accessories"
                || sItemCat === "jewelry";
        }
        return sItemCat === sNormFilter;
    }

    function isNodeDescendantOf(oNode, oAncestor) {
        if (!oNode || !oAncestor) return false;
        var oCur = oNode.getNodeParent();
        var nHop = 0;
        while (oCur && nHop < 16) {
            if (oCur === oAncestor) return true;
            oCur = oCur.getNodeParent();
            nHop++;
        }
        return false;
    }

    function findParentBoneNameOnTarget(oNode, oTarget) {
        if (!oNode || !oTarget) return "";
        var oCur = oNode.getNodeParent();
        var nHop = 0;
        while (oCur && oCur !== oTarget && nHop < 16) {
            if (oCur.inherits("DzBone")) {
                return String(oCur.getName() || oCur.getLabel() || "");
            }
            oCur = oCur.getNodeParent();
            nHop++;
        }
        return "";
    }

    function resolveTargetBoneForAttachment(oTarget, sBoneQuery) {
        if (!oTarget || !sBoneQuery || typeof oTarget.findBone !== "function") return null;
        var sClean = String(sBoneQuery || "").trim();
        if (!sClean) return null;

        var oDirect = oTarget.findBone(sClean);
        if (oDirect) return oDirect;

        var oAliases = {
            "head": ["head", "Head"],
            "neck": ["neckLower", "neckUpper", "neck"],
            "neck_01": ["neckLower", "neck"],
            "chest": ["chestUpper", "chestLower", "chest"],
            "spine_03": ["chestLower", "chestUpper", "chest"],
            "pelvis": ["pelvis", "hip"],
            "hand_l": ["lHand", "leftHand"],
            "hand_r": ["rHand", "rightHand"],
            "foot_l": ["lFoot", "leftFoot"],
            "foot_r": ["rFoot", "rightFoot"]
        };
        var aCands = oAliases[sClean.toLowerCase()];
        if (aCands) {
            for (var i = 0; i < aCands.length; i++) {
                var oAlt = oTarget.findBone(aCands[i]);
                if (oAlt) return oAlt;
            }
        }

        if (typeof oTarget.getAllBones === "function") {
            var aBones = oTarget.getAllBones();
            var sLower = sClean.toLowerCase();
            for (var b = 0; b < aBones.length; b++) {
                var oB = aBones[b];
                if (!oB) continue;
                var sBN = String(oB.getName() || "").toLowerCase();
                var sBL = String(oB.getLabel() || "").toLowerCase();
                if (sBN === sLower || sBL === sLower) return oB;
            }
        }
        return null;
    }

    function collectAttachedWardrobeItems(oTarget, sCategoryFilter) {
        var aItems = [];
        if (!oTarget) return aItems;

        var nTotal = Scene.getNumNodes();
        for (var i = 0; i < nTotal; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode || oNode === oTarget) continue;
            if (oNode.inherits("DzBone") || oNode.inherits("DzCamera") || oNode.inherits("DzLight")) continue;

            var bIsFigure = oNode.inherits("DzFigure") || oNode.inherits("DzSkeleton");
            var oFollow = (bIsFigure && typeof oNode.getFollowTarget === "function") ? oNode.getFollowTarget() : null;
            var bFollowsTarget = (oFollow === oTarget);
            var bParentedToTarget = isNodeDescendantOf(oNode, oTarget);
            if (!bFollowsTarget && !bParentedToTarget) continue;

            var sName = String(oNode.getName() || "");
            var sLabel = String(oNode.getLabel() || sName);
            var sCategory = classifyWardrobeCategory(sName, sLabel, "", bIsFigure);
            if (sCategoryFilter && !matchesWardrobeCategoryFilter(sCategory, sCategoryFilter)) {
                continue;
            }

            var oParent = oNode.getNodeParent();
            var oPos = (typeof oNode.getWSPos === "function") ? oNode.getWSPos() : null;
            var nBoxMinY = null;
            if (typeof oNode.getWSBoundingBox === "function") {
                var oBox = oNode.getWSBoundingBox();
                if (oBox && oBox.isValid && oBox.isValid() && isFinite(oBox.minY)) {
                    nBoxMinY = Math.round(oBox.minY * 100) / 100;
                }
            }

            aItems.push({
                nodeRef: oNode,
                name: sName,
                label: sLabel,
                className: String(oNode.className ? oNode.className() : ""),
                category: sCategory,
                visible: oNode.isVisible(),
                isFigure: bIsFigure,
                followTarget: oFollow ? String(oFollow.getLabel() || oFollow.getName()) : "",
                parentBone: findParentBoneNameOnTarget(oNode, oTarget),
                parentNode: oParent ? String(oParent.getLabel() || oParent.getName()) : "",
                worldBoxMinYCm: nBoxMinY,
                worldPosCm: oPos ? [Math.round(oPos.x * 100) / 100, Math.round(oPos.y * 100) / 100, Math.round(oPos.z * 100) / 100] : [0, 0, 0]
            });
        }
        return aItems;
    }

    function measureMinWorldYCm(aNodes) {
        var nMinY = null;
        for (var i = 0; i < aNodes.length; i++) {
            var oNode = aNodes[i];
            if (!oNode || !oNode.isVisible() || typeof oNode.getWSBoundingBox !== "function") continue;
            var oBox = oNode.getWSBoundingBox();
            if (oBox && oBox.isValid && oBox.isValid() && isFinite(oBox.minY)) {
                if (nMinY === null || oBox.minY < nMinY) {
                    nMinY = oBox.minY;
                }
            }
        }
        return nMinY;
    }

    function adjustTargetFloorCompensationCm(oTarget, aCheckNodes, nFloorYCm, vExplicitHeelCm, hubPrint) {
        if (!oTarget) return { applied: false, deltaCm: 0, minYBeforeCm: null, minYAfterCm: null };

        if (typeof processEvents === "function") {
            processEvents();
        }

        var nMinBefore = measureMinWorldYCm(aCheckNodes);
        var nDelta = 0;

        if (vExplicitHeelCm !== undefined && vExplicitHeelCm !== null && isFinite(Number(vExplicitHeelCm))) {
            var nExplicit = Number(vExplicitHeelCm);
            if (nMinBefore !== null && Math.abs(nMinBefore - nFloorYCm) > 0.1) {
                nDelta = nFloorYCm - nMinBefore;
            } else {
                nDelta = nExplicit;
            }
        } else if (nMinBefore !== null && Math.abs(nMinBefore - nFloorYCm) > 0.1) {
            nDelta = nFloorYCm - nMinBefore;
        }

        if (Math.abs(nDelta) <= 0.05) {
            return {
                applied: false,
                deltaCm: 0,
                minYBeforeCm: nMinBefore !== null ? Math.round(nMinBefore * 100) / 100 : null,
                minYAfterCm: nMinBefore !== null ? Math.round(nMinBefore * 100) / 100 : null
            };
        }

        var oYCtrl = (typeof oTarget.getYPosControl === "function") ? oTarget.getYPosControl() : findPropertyOnNode(oTarget, "YTranslate");
        if (oYCtrl && typeof oYCtrl.getValue === "function" && typeof oYCtrl.setValue === "function") {
            oYCtrl.setValue(oYCtrl.getValue() + nDelta);
        } else if (typeof oTarget.getLocalPos === "function" && typeof oTarget.setLocalPos === "function") {
            var oPos = oTarget.getLocalPos();
            oTarget.setLocalPos(new DzVec3(oPos.x, oPos.y + nDelta, oPos.z));
        } else {
            return { applied: false, deltaCm: 0, minYBeforeCm: nMinBefore, minYAfterCm: nMinBefore };
        }

        if (typeof processEvents === "function") {
            processEvents();
        }
        var nMinAfter = measureMinWorldYCm(aCheckNodes);
        if (hubPrint) {
            hubPrint("Компенсация высоты каблука/пола: dY=" + (Math.round(nDelta * 100) / 100) + " см");
        }

        return {
            applied: true,
            deltaCm: Math.round(nDelta * 100) / 100,
            minYBeforeCm: nMinBefore !== null ? Math.round(nMinBefore * 100) / 100 : null,
            minYAfterCm: nMinAfter !== null ? Math.round(nMinAfter * 100) / 100 : null
        };
    }

    function formatWardrobeItemsPublic(aItems) {
        var aOut = [];
        for (var i = 0; i < aItems.length; i++) {
            var oIt = aItems[i];
            aOut.push({
                name: oIt.name,
                label: oIt.label,
                className: oIt.className,
                category: oIt.category,
                visible: oIt.visible,
                isFigure: oIt.isFigure,
                followTarget: oIt.followTarget,
                parentBone: oIt.parentBone,
                parentNode: oIt.parentNode,
                worldBoxMinYCm: oIt.worldBoxMinYCm,
                worldPosCm: oIt.worldPosCm
            });
        }
        return aOut;
    }

    function runWardrobeAction(oPayload, hubPrint) {
        var oTarget = findTargetNode(oPayload.target || "");
        if (!oTarget) {
            throw new Error("Не найдена целевая фигура в сцене DAZ.");
        }

        var sSub = String(oPayload.subAction || oPayload.operation || oPayload.mode || "list_attached_items").toLowerCase();
        var sTargetLabel = String(oTarget.getLabel() || oTarget.getName());
        var nFloorYCm = (typeof oPayload.floorZ === "number" && isFinite(oPayload.floorZ))
            ? (oPayload.floorZ * 100.0)
            : ((typeof oPayload.floorYCm === "number" && isFinite(oPayload.floorYCm)) ? oPayload.floorYCm : 0.0);

        if (sSub === "list_attached_items" || sSub === "list" || sSub === "inventory") {
            var aAll = collectAttachedWardrobeItems(oTarget, String(oPayload.category || ""));
            var oCounts = {};
            for (var c = 0; c < aAll.length; c++) {
                var sCat = aAll[c].category;
                oCounts[sCat] = (oCounts[sCat] || 0) + 1;
            }
            return {
                subAction: "list_attached_items",
                target: sTargetLabel,
                count: aAll.length,
                byCategory: oCounts,
                items: formatWardrobeItemsPublic(aAll)
            };
        }

        if (sSub === "remove_or_hide_items" || sSub === "remove" || sSub === "hide" || sSub === "show" || sSub === "undress") {
            var bRemove = (sSub === "remove") || (oPayload.remove === true);
            var bVisible = (sSub === "show") || (oPayload.visible === true);
            var aAttached = collectAttachedWardrobeItems(oTarget, "");

            var aQueries = [];
            if (oPayload.items instanceof Array) {
                for (var iq = 0; iq < oPayload.items.length; iq++) {
                    if (oPayload.items[iq]) aQueries.push(String(oPayload.items[iq]));
                }
            } else if (oPayload.item) {
                aQueries.push(String(oPayload.item));
            } else if (oPayload.name) {
                aQueries.push(String(oPayload.name));
            }

            var aExclude = [];
            if (oPayload.exclude instanceof Array) {
                for (var ex = 0; ex < oPayload.exclude.length; ex++) {
                    if (oPayload.exclude[ex]) aExclude.push(String(oPayload.exclude[ex]).toLowerCase());
                }
            }

            var sCatFilter = String(oPayload.category || "");
            if (!sCatFilter && aQueries.length === 0 && sSub === "undress") {
                sCatFilter = "all_clothing";
            }
            if (!sCatFilter && aQueries.length === 0) {
                throw new Error("Укажите items/name или category для remove_or_hide_items.");
            }

            var aMatched = [];
            var oMatchedKeys = {};
            var aNotFound = [];
            var bTouchedShoes = false;

            function isExcludedItem(oEntry) {
                var sN = oEntry.name.toLowerCase();
                var sL = oEntry.label.toLowerCase();
                for (var eIdx = 0; eIdx < aExclude.length; eIdx++) {
                    if (sN === aExclude[eIdx] || sL === aExclude[eIdx] || sN.indexOf(aExclude[eIdx]) !== -1 || sL.indexOf(aExclude[eIdx]) !== -1) {
                        return true;
                    }
                }
                return false;
            }

            for (var q = 0; q < aQueries.length; q++) {
                var sQ = aQueries[q].trim().toLowerCase();
                var bQueryHit = false;
                for (var a = 0; a < aAttached.length; a++) {
                    var oCand = aAttached[a];
                    if (isExcludedItem(oCand)) continue;
                    var sCN = oCand.name.toLowerCase();
                    var sCL = oCand.label.toLowerCase();
                    if (sCN === sQ || sCL === sQ || sCN.indexOf(sQ) !== -1 || sCL.indexOf(sQ) !== -1) {
                        if (!oMatchedKeys[oCand.name + "::" + oCand.label]) {
                            oMatchedKeys[oCand.name + "::" + oCand.label] = true;
                            aMatched.push(oCand);
                            bQueryHit = true;
                        }
                    }
                }
                if (!bQueryHit) aNotFound.push(aQueries[q]);
            }

            if (sCatFilter) {
                for (var k = 0; k < aAttached.length; k++) {
                    var oCatItem = aAttached[k];
                    if (isExcludedItem(oCatItem)) continue;
                    if (!matchesWardrobeCategoryFilter(oCatItem.category, sCatFilter)) continue;
                    if (!oMatchedKeys[oCatItem.name + "::" + oCatItem.label]) {
                        oMatchedKeys[oCatItem.name + "::" + oCatItem.label] = true;
                        aMatched.push(oCatItem);
                    }
                }
            }

            var aAffectedNames = [];
            for (var m = 0; m < aMatched.length; m++) {
                var oTargetItem = aMatched[m];
                if (oTargetItem.category === "shoes") {
                    bTouchedShoes = true;
                }
                if (bRemove) {
                    Scene.removeNode(oTargetItem.nodeRef);
                    aAffectedNames.push(oTargetItem.label + " [removed:" + oTargetItem.category + "]");
                    hubPrint("Снято (удалено): " + oTargetItem.label);
                } else {
                    oTargetItem.nodeRef.setVisible(bVisible);
                    aAffectedNames.push(oTargetItem.label + " [visible=" + bVisible + ":" + oTargetItem.category + "]");
                    hubPrint((bVisible ? "Показано: " : "Скрыто: ") + oTargetItem.label);
                }
            }

            var oFloorResult = null;
            if (bTouchedShoes && !bVisible && oPayload.resetFloorOnShoeRemove !== false) {
                var aRemainingShoesAndBody = [oTarget];
                var aRemaining = collectAttachedWardrobeItems(oTarget, "shoes");
                for (var rs = 0; rs < aRemaining.length; rs++) {
                    if (aRemaining[rs].visible) aRemainingShoesAndBody.push(aRemaining[rs].nodeRef);
                }
                oFloorResult = adjustTargetFloorCompensationCm(oTarget, aRemainingShoesAndBody, nFloorYCm, null, hubPrint);
            }

            return {
                subAction: "remove_or_hide_items",
                operation: bRemove ? "remove" : (bVisible ? "show" : "hide"),
                target: sTargetLabel,
                category: sCatFilter,
                affectedCount: aAffectedNames.length,
                affected: aAffectedNames,
                notFound: aNotFound,
                floorAdjustment: oFloorResult
            };
        }

        if (sSub === "equip_and_fit" || sSub === "equip" || sSub === "wear" || sSub === "fit") {
            var sPath = String(oPayload.path || "").trim();
            if (!sPath || !(new DzFileInfo(sPath)).exists()) {
                throw new Error("Файл ассета гардероба не найден: " + sPath);
            }
            var oContentMgr = App.getContentMgr();
            if (!oContentMgr) {
                throw new Error("ContentMgr недоступен.");
            }

            var sInferredCat = normalizeWardrobeCategory(oPayload.category || classifyWardrobeCategory(sPath, "", sPath, true));
            var aReplaced = [];
            if (oPayload.replaceSameCategory === true && sInferredCat && sInferredCat !== "prop") {
                var aOldItems = collectAttachedWardrobeItems(oTarget, sInferredCat);
                var bRemoveReplaced = (oPayload.removeReplaced === true);
                for (var r = 0; r < aOldItems.length; r++) {
                    if (bRemoveReplaced) {
                        Scene.removeNode(aOldItems[r].nodeRef);
                        aReplaced.push(aOldItems[r].label + " [removed]");
                    } else if (aOldItems[r].visible) {
                        aOldItems[r].nodeRef.setVisible(false);
                        aReplaced.push(aOldItems[r].label + " [hidden]");
                    }
                }
            }

            Scene.selectAllNodes(false);
            oTarget.select(true);

            var nBefore = Scene.getNumNodes();
            var bOpened = oContentMgr.openFile(sPath, true);
            if (!bOpened) {
                throw new Error("ContentMgr.openFile вернул false для " + sPath);
            }

            var bFit = (oPayload.fitTo !== false);
            var sAttachBone = String(oPayload.attachToBone || oPayload.bone || "").trim();
            var nAfter = Scene.getNumNodes();
            var aLoadedNames = [];
            var aFittedNames = [];
            var aParentedProps = [];
            var aNewNodes = [];
            var sFinalCategory = sInferredCat;

            for (var n = nBefore; n < nAfter; n++) {
                var oNew = Scene.getNode(n);
                if (!oNew || oNew === oTarget || oNew.inherits("DzBone")) continue;
                var oNewParent = oNew.getNodeParent();
                if (oNewParent && oNewParent !== oTarget && isNodeDescendantOf(oNew, oTarget) && oNewParent !== oTarget) {
                    // Дочерний узел внутри только что загруженного предмета оставляем в его собственной иерархии
                    continue;
                }

                aNewNodes.push(oNew);
                var bNewFig = oNew.inherits("DzFigure") || oNew.inherits("DzSkeleton");
                var sNewName = String(oNew.getName() || "");
                var sNewLabel = String(oNew.getLabel() || sNewName);
                var sNodeCat = classifyWardrobeCategory(sNewName, sNewLabel, sPath, bNewFig);
                if (!oPayload.category && sNodeCat !== "clothing" && sNodeCat !== "prop") {
                    sFinalCategory = sNodeCat;
                }

                aLoadedNames.push(sNewLabel + " (" + sNodeCat + ")");
                if (bFit && bNewFig && typeof oNew.setFollowTarget === "function") {
                    oNew.setFollowTarget(oTarget);
                    aFittedNames.push(sNewLabel + " -> " + sTargetLabel);
                    hubPrint("Fit To: " + sNewLabel + " -> " + sTargetLabel);
                } else if (sAttachBone && !bNewFig) {
                    var oBone = resolveTargetBoneForAttachment(oTarget, sAttachBone);
                    if (oBone && typeof oBone.addNodeChild === "function") {
                        oBone.addNodeChild(oNew, true);
                        aParentedProps.push(sNewLabel + " @ " + String(oBone.getName()));
                        hubPrint("Прикреплено к кости: " + sNewLabel + " -> " + String(oBone.getName()));
                    }
                } else if (!bNewFig && oNew.getNodeParent() !== oTarget && !isNodeDescendantOf(oNew, oTarget)) {
                    if (typeof oTarget.addNodeChild === "function") {
                        oTarget.addNodeChild(oNew, true);
                        aParentedProps.push(sNewLabel + " @ " + sTargetLabel);
                    }
                }
            }

            var vExplicitHeel = (oPayload.heelHeightCm !== undefined)
                ? oPayload.heelHeightCm
                : ((oPayload.heelHeightM !== undefined && isFinite(Number(oPayload.heelHeightM))) ? (Number(oPayload.heelHeightM) * 100.0) : null);

            var bShouldCompensateFloor = (oPayload.compensateHeelHeight !== false)
                && (sFinalCategory === "shoes" || vExplicitHeel !== null);
            var oFloorComp = null;
            if (bShouldCompensateFloor) {
                var aCheck = [oTarget];
                for (var cn = 0; cn < aNewNodes.length; cn++) {
                    aCheck.push(aNewNodes[cn]);
                }
                oFloorComp = adjustTargetFloorCompensationCm(oTarget, aCheck, nFloorYCm, vExplicitHeel, hubPrint);
            }

            hubPrint("Надето предметов (" + sFinalCategory + "): " + aLoadedNames.length);
            return {
                subAction: "equip_and_fit",
                path: sPath,
                target: sTargetLabel,
                category: sFinalCategory,
                replacedItems: aReplaced,
                loadedNodes: aLoadedNames,
                fittedFigures: aFittedNames,
                parentedProps: aParentedProps,
                floorCompensation: oFloorComp
            };
        }

        throw new Error("Неизвестная подкоманда wardrobe_action: " + sSub + ". Доступны: list_attached_items, remove_or_hide_items, equip_and_fit.");
    }

    var DAZ_MATERIAL_PRESETS = {
        "skin": { roughness: 0.48, metallic: 0.0, ior: 1.4, subsurfaceWeight: 0.25, coatWeight: 0.05 },
        "silk": { roughness: 0.22, metallic: 0.0, ior: 1.55, coatWeight: 0.1 },
        "denim": { roughness: 0.82, metallic: 0.0, ior: 1.45, defaultColor: "#29406B" },
        "fabric": { roughness: 0.85, metallic: 0.0, ior: 1.45 },
        "leather": { roughness: 0.38, metallic: 0.0, ior: 1.5, coatWeight: 0.12, defaultColor: "#382114" },
        "gold": { roughness: 0.18, metallic: 1.0, ior: 1.5, defaultColor: "#E6B84C" },
        "silver": { roughness: 0.16, metallic: 1.0, ior: 1.5, defaultColor: "#DADDE2" },
        "chrome": { roughness: 0.06, metallic: 1.0, ior: 1.5, defaultColor: "#EBEFF5" },
        "wood": { roughness: 0.62, metallic: 0.0, ior: 1.5, defaultColor: "#704224" },
        "glass": { roughness: 0.04, metallic: 0.0, ior: 1.52, alpha: 0.15, defaultColor: "#EDF7FA" }
    };

    function matchesWildcardOrSubstringDaz(sValue, sPattern) {
        var sPat = String(sPattern || "").trim().toLowerCase();
        if (!sPat) return true;
        var sVal = String(sValue || "").toLowerCase();
        if (sPat.indexOf("*") === -1 && sPat.indexOf("?") === -1) {
            return sVal.indexOf(sPat) !== -1;
        }
        var sEscaped = sPat.replace(/[.+^${}()|[\]\\]/g, "\\$&").replace(/\*/g, ".*").replace(/\?/g, ".");
        var oRx = new RegExp("^" + sEscaped + "$", "i");
        return oRx.test(sVal);
    }

    function parseColorRgba255(vColor) {
        if (vColor === undefined || vColor === null) return null;
        if (typeof vColor === "string") {
            var sHex = String(vColor).trim();
            if (sHex.indexOf("#") === 0) sHex = sHex.slice(1);
            if (sHex.length === 6 || sHex.length === 8) {
                var nR = parseInt(sHex.slice(0, 2), 16);
                var nG = parseInt(sHex.slice(2, 4), 16);
                var nB = parseInt(sHex.slice(4, 6), 16);
                var nA = (sHex.length === 8) ? (parseInt(sHex.slice(6, 8), 16) / 255.0) : 1.0;
                if (isFinite(nR) && isFinite(nG) && isFinite(nB)) {
                    return { r255: nR, g255: nG, b255: nB, a01: isFinite(nA) ? nA : 1.0 };
                }
            }
            return null;
        }
        if (vColor instanceof Array && vColor.length >= 3) {
            var r = Number(vColor[0]);
            var g = Number(vColor[1]);
            var b = Number(vColor[2]);
            var a = (vColor.length >= 4) ? Number(vColor[3]) : 1.0;
            if (!isFinite(r) || !isFinite(g) || !isFinite(b)) return null;
            var bByteScale = (r > 1.0 || g > 1.0 || b > 1.0);
            var rOut = bByteScale ? Math.round(r) : Math.round(Math.max(0, Math.min(1, r)) * 255);
            var gOut = bByteScale ? Math.round(g) : Math.round(Math.max(0, Math.min(1, g)) * 255);
            var bOut = bByteScale ? Math.round(b) : Math.round(Math.max(0, Math.min(1, b)) * 255);
            var aOut = isFinite(a) ? ((a > 1.0) ? Math.max(0, Math.min(1, a / 255.0)) : Math.max(0, Math.min(1, a))) : 1.0;
            return { r255: rOut, g255: gOut, b255: bOut, a01: aOut };
        }
        return null;
    }

    function classifyNodeMaterialCategory(oNode) {
        if (!oNode) return "prop";
        var bIsFig = oNode.inherits("DzFigure") || oNode.inherits("DzSkeleton");
        var sName = String(oNode.getName() || "");
        var sLabel = String(oNode.getLabel() || "");
        var sHay = sName + " " + sLabel;

        if (hasAnyWordToken(sHay, ["chair", "sofa", "couch", "table", "bed", "desk", "bench", "stool", "cabinet", "shelf", "furniture", "armchair", "lamp", "rug", "pillow"])) {
            return "furniture";
        }
        if (bIsFig && typeof oNode.getFollowTarget === "function" && !oNode.getFollowTarget()) {
            if (hasAnyWordToken(sHay, ["genesis", "g1", "g2", "g3", "g8", "g9", "victoria", "michael", "figure", "body", "character"])) {
                return "body";
            }
        }
        return classifyWardrobeCategory(sName, sLabel, "", bIsFig);
    }

    function collectSurfaceTargets(oPayload) {
        var sTarget = String(oPayload.target || "").trim();
        var sCatFilter = normalizeWardrobeCategory(oPayload.targetCategory || oPayload.category || "");
        var sMatFilter = String(oPayload.material || oPayload.slot || "").trim();
        var sSlotPattern = String(oPayload.slotPattern || oPayload.pattern || "").trim();
        var vSlotIdx = (oPayload.slotIndex !== undefined && oPayload.slotIndex !== null && isFinite(Number(oPayload.slotIndex)))
            ? Number(oPayload.slotIndex)
            : null;

        var aCandidateNodes = [];
        var oSeenNodes = {};
        var nTotal = Scene.getNumNodes();

        for (var i = 0; i < nTotal; i++) {
            var oNode = Scene.getNode(i);
            if (!oNode) continue;
            if (oNode.inherits("DzBone") || oNode.inherits("DzCamera") || oNode.inherits("DzLight")) continue;
            var oObj = (typeof oNode.getObject === "function") ? oNode.getObject() : null;
            var oShape = (oObj && typeof oObj.getCurrentShape === "function") ? oObj.getCurrentShape() : null;
            if (!oShape || typeof oShape.getNumMaterials !== "function" || oShape.getNumMaterials() <= 0) continue;

            var sName = String(oNode.getName() || "");
            var sLabel = String(oNode.getLabel() || "");
            if (sTarget) {
                var bMatchTarget = matchesWildcardOrSubstringDaz(sName, sTarget) || matchesWildcardOrSubstringDaz(sLabel, sTarget);
                if (!bMatchTarget) continue;
            } else if (!sCatFilter) {
                var oPrimary = Scene.getPrimarySelection();
                if (oPrimary && oNode !== oPrimary && !isNodeDescendantOf(oNode, oPrimary)) {
                    var oFollow = (typeof oNode.getFollowTarget === "function") ? oNode.getFollowTarget() : null;
                    if (oFollow !== oPrimary) continue;
                }
            }

            if (sCatFilter && sCatFilter !== "all") {
                var sNodeCat = classifyNodeMaterialCategory(oNode);
                if (!matchesWardrobeCategoryFilter(sNodeCat, sCatFilter)) continue;
            }

            var sUniqueKey = sName + "::" + i;
            if (!oSeenNodes[sUniqueKey]) {
                oSeenNodes[sUniqueKey] = true;
                aCandidateNodes.push({ node: oNode, shape: oShape, category: classifyNodeMaterialCategory(oNode) });
            }
        }

        if (aCandidateNodes.length === 0 && !sTarget && !sCatFilter) {
            var oFallback = findTargetNode("");
            if (oFallback) {
                var oFObj = oFallback.getObject ? oFallback.getObject() : null;
                var oFShape = (oFObj && typeof oFObj.getCurrentShape === "function") ? oFObj.getCurrentShape() : null;
                if (oFShape && typeof oFShape.getNumMaterials === "function" && oFShape.getNumMaterials() > 0) {
                    aCandidateNodes.push({ node: oFallback, shape: oFShape, category: classifyNodeMaterialCategory(oFallback) });
                }
            }
        }

        var aMatches = [];
        for (var n = 0; n < aCandidateNodes.length; n++) {
            var oItem = aCandidateNodes[n];
            var nMats = oItem.shape.getNumMaterials();
            for (var m = 0; m < nMats; m++) {
                if (vSlotIdx !== null && m !== vSlotIdx) continue;
                var oMat = oItem.shape.getMaterial(m);
                if (!oMat) continue;
                var sMatName = String(oMat.getName() || "");
                var sMatLabel = String(oMat.getLabel() || sMatName);

                if (sMatFilter) {
                    var bExact = (sMatName.toLowerCase() === sMatFilter.toLowerCase() || sMatLabel.toLowerCase() === sMatFilter.toLowerCase());
                    var bWild = matchesWildcardOrSubstringDaz(sMatName, sMatFilter) || matchesWildcardOrSubstringDaz(sMatLabel, sMatFilter);
                    if (!bExact && !bWild) continue;
                }
                if (sSlotPattern) {
                    var bPat = matchesWildcardOrSubstringDaz(sMatName, sSlotPattern) || matchesWildcardOrSubstringDaz(sMatLabel, sSlotPattern);
                    if (!bPat) continue;
                }

                aMatches.push({
                    node: oItem.node,
                    shape: oItem.shape,
                    nodeCategory: oItem.category,
                    slotIndex: m,
                    material: oMat,
                    name: sMatName,
                    label: sMatLabel
                });
            }
        }

        return aMatches;
    }

    function findMaterialProperty(oMat, aCandidateNames) {
        if (!oMat || !(aCandidateNames instanceof Array)) return null;
        for (var i = 0; i < aCandidateNames.length; i++) {
            var sCand = String(aCandidateNames[i]);
            if (typeof oMat.findPropertyByLabel === "function") {
                var oByLbl = oMat.findPropertyByLabel(sCand);
                if (oByLbl) return oByLbl;
            }
            if (typeof oMat.findProperty === "function") {
                var oByName = oMat.findProperty(sCand);
                if (oByName) return oByName;
            }
        }

        if (typeof oMat.getNumProperties === "function") {
            var nProps = oMat.getNumProperties();
            for (var c = 0; c < aCandidateNames.length; c++) {
                var sTargetLower = String(aCandidateNames[c]).toLowerCase();
                var sTargetNorm = normalizeKey(sTargetLower);
                for (var p = 0; p < nProps; p++) {
                    var oProp = oMat.getProperty(p);
                    if (!oProp) continue;
                    var sPN = String(oProp.getName() || "").toLowerCase();
                    var sPL = String(oProp.getLabel() || "").toLowerCase();
                    if (sPN === sTargetLower || sPL === sTargetLower || normalizeKey(sPN) === sTargetNorm || normalizeKey(sPL) === sTargetNorm) {
                        return oProp;
                    }
                }
            }
        }
        return null;
    }

    function setMaterialColorProp(oMat, aNames, oRgba) {
        if (!oMat || !oRgba) return false;
        var oProp = findMaterialProperty(oMat, aNames);
        var oColor = new Color(oRgba.r255, oRgba.g255, oRgba.b255);
        if (oProp) {
            if (typeof oProp.setColorValue === "function") {
                oProp.setColorValue(oColor);
                return true;
            }
            if (typeof oProp.setValue === "function") {
                oProp.setValue(oColor);
                return true;
            }
        }
        if (typeof oMat.setDiffuseColor === "function") {
            oMat.setDiffuseColor(oColor);
            return true;
        }
        return false;
    }

    function setMaterialScalarProp(oMat, aNames, nValue) {
        if (!oMat || !isFinite(Number(nValue))) return false;
        var oProp = findMaterialProperty(oMat, aNames);
        if (!oProp || typeof oProp.setValue !== "function") return false;
        oProp.setValue(Number(nValue));
        return true;
    }

    function setMaterialTextureProp(oMat, aNames, sImagePath, bIsColorMap) {
        var sCleanPath = String(sImagePath || "").trim().replace(/\\/g, "/");
        if (!sCleanPath || !(new DzFileInfo(sCleanPath)).exists()) {
            return { ok: false, reason: "Файл текстуры не найден: " + sCleanPath };
        }
        var oImgMgr = (typeof App.getImageMgr === "function") ? App.getImageMgr() : null;
        if (!oImgMgr || typeof oImgMgr.getImage !== "function") {
            return { ok: false, reason: "DzImageMgr недоступен." };
        }
        var oImg = oImgMgr.getImage(sCleanPath);
        if (!oImg) {
            return { ok: false, reason: "DzImageMgr не смог загрузить текстуру: " + sCleanPath };
        }

        var oProp = findMaterialProperty(oMat, aNames);
        if (oProp) {
            if (typeof oProp.setValue === "function" && oProp.inherits && oProp.inherits("DzImageProperty")) {
                oProp.setValue(oImg);
                return { ok: true, path: sCleanPath, property: String(oProp.getLabel() || oProp.getName()) };
            }
            if (typeof oProp.setMap === "function") {
                oProp.setMap(oImg);
                return { ok: true, path: sCleanPath, property: String(oProp.getLabel() || oProp.getName()) };
            }
            if (typeof oProp.setMapValue === "function") {
                oProp.setMapValue(oImg);
                return { ok: true, path: sCleanPath, property: String(oProp.getLabel() || oProp.getName()) };
            }
        }

        if (bIsColorMap && typeof oMat.setColorMap === "function") {
            oMat.setColorMap(oImg);
            return { ok: true, path: sCleanPath, property: "ColorMap" };
        }

        return { ok: false, reason: "Свойство карты текстур не найдено на материале '" + String(oMat.getLabel() || oMat.getName()) + "'." };
    }

    function applyMaterialPresetDuf(aSurfaceMatches, sPresetPath, hubPrint) {
        var sClean = String(sPresetPath || "").trim().replace(/\\/g, "/");
        if (!sClean || !(new DzFileInfo(sClean)).exists()) {
            throw new Error("Файл material-пресета (.duf) не найден: " + sClean);
        }
        var oContentMgr = App.getContentMgr();
        if (!oContentMgr) {
            throw new Error("ContentMgr недоступен.");
        }

        var aNodesToSelect = [];
        var oSeenNode = {};
        for (var i = 0; i < aSurfaceMatches.length; i++) {
            var oEntry = aSurfaceMatches[i];
            var sKey = String(oEntry.node.getName() || "") + "::" + String(oEntry.node.getLabel() || "");
            if (!oSeenNode[sKey]) {
                oSeenNode[sKey] = true;
                aNodesToSelect.push(oEntry.node);
            }
        }

        Scene.selectAllNodes(false);
        for (var n = 0; n < aNodesToSelect.length; n++) {
            aNodesToSelect[n].select(true);
        }

        var nSelectedSurfaces = 0;
        var aShapeHandled = [];
        for (var s = 0; s < aSurfaceMatches.length; s++) {
            var oShape = aSurfaceMatches[s].shape;
            var bSeenShape = false;
            for (var h = 0; h < aShapeHandled.length; h++) {
                if (aShapeHandled[h] === oShape) {
                    bSeenShape = true;
                    break;
                }
            }
            if (!bSeenShape) {
                aShapeHandled.push(oShape);
                if (typeof oShape.selectAllMaterials === "function") {
                    oShape.selectAllMaterials(false);
                }
            }
            if (typeof aSurfaceMatches[s].material.select === "function") {
                aSurfaceMatches[s].material.select(true);
                nSelectedSurfaces++;
            }
        }

        var bOpened = oContentMgr.openFile(sClean, true);
        if (!bOpened) {
            throw new Error("ContentMgr.openFile вернул false для material-пресета: " + sClean);
        }

        if (hubPrint) {
            hubPrint("Применён .duf material-пресет '" + sClean + "' к узлам: " + aNodesToSelect.length + ", поверхностям: " + nSelectedSurfaces);
        }
        return {
            presetDufPath: sClean,
            selectedNodesCount: aNodesToSelect.length,
            selectedSurfacesCount: nSelectedSurfaces
        };
    }

    function runSetSurfaceMaterialAction(oPayload, hubPrint) {
        var sSub = String(oPayload.subAction || oPayload.operation || "").trim().toLowerCase();
        var aMatches = collectSurfaceTargets(oPayload);
        if (aMatches.length === 0) {
            throw new Error("Не найдены подходящие поверхности (DzMaterial) по заданным фильтрам (target/targetCategory/material/slotPattern).");
        }

        if (sSub === "list_surfaces" || sSub === "list" || sSub === "inspect") {
            var aList = [];
            for (var l = 0; l < aMatches.length; l++) {
                var oM = aMatches[l];
                var oDiffMap = (typeof oM.material.getColorMap === "function") ? oM.material.getColorMap() : null;
                aList.push({
                    node: String(oM.node.getLabel() || oM.node.getName()),
                    category: oM.nodeCategory,
                    slotIndex: oM.slotIndex,
                    name: oM.name,
                    label: oM.label,
                    className: String(oM.material.className ? oM.material.className() : ""),
                    diffuseMap: oDiffMap ? String(oDiffMap.getFilename() || "") : ""
                });
            }
            return {
                subAction: "list_surfaces",
                count: aList.length,
                surfaces: aList
            };
        }

        var sPresetDufPath = String(oPayload.presetPath || oPayload.materialPresetPath || oPayload.dufPath || "").trim();
        var oDufResult = null;
        if (sPresetDufPath) {
            oDufResult = applyMaterialPresetDuf(aMatches, sPresetDufPath, hubPrint);
            // После загрузки .duf пересчитываем ссылки на поверхности, если нужно донастроить цвет/прозрачность сверху
            aMatches = collectSurfaceTargets(oPayload);
        }

        var sPresetName = String(oPayload.preset || "").trim().toLowerCase();
        var oPresetCfg = null;
        if (sPresetName) {
            oPresetCfg = DAZ_MATERIAL_PRESETS[sPresetName];
            if (!oPresetCfg) {
                throw new Error("Неизвестный пресет материала '" + sPresetName + "' в DAZ set_surface_material.");
            }
        }

        var vColorRaw = (oPayload.baseColor !== undefined) ? oPayload.baseColor : ((oPayload.color !== undefined) ? oPayload.color : (oPresetCfg && oPresetCfg.defaultColor ? oPresetCfg.defaultColor : undefined));
        var oColorRgba = parseColorRgba255(vColorRaw);
        var oEmColorRgba = parseColorRgba255(oPayload.emissionColor);

        var vRough = (oPayload.roughness !== undefined) ? Number(oPayload.roughness) : (oPresetCfg && oPresetCfg.roughness !== undefined ? oPresetCfg.roughness : null);
        var vMetal = (oPayload.metallic !== undefined) ? Number(oPayload.metallic) : (oPresetCfg && oPresetCfg.metallic !== undefined ? oPresetCfg.metallic : null);
        var vIor = (oPayload.ior !== undefined) ? Number(oPayload.ior) : (oPresetCfg && oPresetCfg.ior !== undefined ? oPresetCfg.ior : null);
        var vAlpha = (oPayload.cutoutOpacity !== undefined)
            ? Number(oPayload.cutoutOpacity)
            : ((oPayload.alpha !== undefined)
                ? Number(oPayload.alpha)
                : ((oPayload.opacity !== undefined)
                    ? Number(oPayload.opacity)
                    : (oPresetCfg && oPresetCfg.alpha !== undefined ? oPresetCfg.alpha : null)));
        var vSubsurface = (oPayload.subsurfaceWeight !== undefined) ? Number(oPayload.subsurfaceWeight) : (oPresetCfg && oPresetCfg.subsurfaceWeight !== undefined ? oPresetCfg.subsurfaceWeight : null);
        var vCoat = (oPayload.coatWeight !== undefined) ? Number(oPayload.coatWeight) : (oPresetCfg && oPresetCfg.coatWeight !== undefined ? oPresetCfg.coatWeight : null);
        var vEmStrength = (oPayload.emissionStrength !== undefined) ? Number(oPayload.emissionStrength) : null;

        var sDiffusePath = oPayload.diffusePath || oPayload.baseColorPath || oPayload.albedoPath || "";
        var sRoughPath = oPayload.roughnessPath || "";
        var sMetalPath = oPayload.metallicPath || "";
        var sNormalPath = oPayload.normalPath || "";
        var sBumpPath = oPayload.bumpPath || "";
        var sOpacityPath = oPayload.opacityPath || oPayload.alphaPath || "";
        var sEmissionPath = oPayload.emissionPath || "";

        var aUpdated = [];
        var aMissingTextures = [];

        for (var i = 0; i < aMatches.length; i++) {
            var oEntry = aMatches[i];
            var oMat = oEntry.material;
            var aAppliedFields = [];

            if (oColorRgba && setMaterialColorProp(oMat, ["Base Color", "Diffuse Color", "Diffuse"], oColorRgba)) {
                aAppliedFields.push("color");
            }
            if (vRough !== null && isFinite(vRough) && setMaterialScalarProp(oMat, ["Glossy Roughness", "Roughness", "Specular Roughness", "Glossiness"], vRough)) {
                aAppliedFields.push("roughness=" + vRough);
            }
            if (vMetal !== null && isFinite(vMetal) && setMaterialScalarProp(oMat, ["Metallic Weight", "Metallicity", "Metallic Flakes Weight"], vMetal)) {
                aAppliedFields.push("metallic=" + vMetal);
            }
            if (vIor !== null && isFinite(vIor) && setMaterialScalarProp(oMat, ["Refraction Index", "IOR", "Index of Refraction"], vIor)) {
                aAppliedFields.push("ior=" + vIor);
            }
            if (vAlpha !== null && isFinite(vAlpha) && setMaterialScalarProp(oMat, ["Cutout Opacity", "Opacity Strength", "Opacity"], vAlpha)) {
                aAppliedFields.push("cutoutOpacity=" + vAlpha);
            }
            if (vSubsurface !== null && isFinite(vSubsurface) && setMaterialScalarProp(oMat, ["Translucency Weight", "Subsurface Weight", "SSS Amount"], vSubsurface)) {
                aAppliedFields.push("subsurface=" + vSubsurface);
            }
            if (vCoat !== null && isFinite(vCoat) && setMaterialScalarProp(oMat, ["Top Coat Weight", "Coat Weight"], vCoat)) {
                aAppliedFields.push("coat=" + vCoat);
            }
            if (oEmColorRgba && setMaterialColorProp(oMat, ["Emission Color"], oEmColorRgba)) {
                aAppliedFields.push("emissionColor");
            }
            if (vEmStrength !== null && isFinite(vEmStrength) && setMaterialScalarProp(oMat, ["Luminance", "Emission Temperature", "Emission Strength"], vEmStrength)) {
                aAppliedFields.push("emissionStrength=" + vEmStrength);
            }

            var aTexOps = [
                { key: "diffusePath", path: sDiffusePath, names: ["Base Color", "Diffuse Color", "Diffuse"], isColor: true },
                { key: "roughnessPath", path: sRoughPath, names: ["Glossy Roughness", "Roughness"], isColor: false },
                { key: "metallicPath", path: sMetalPath, names: ["Metallic Weight", "Metallicity"], isColor: false },
                { key: "normalPath", path: sNormalPath, names: ["Normal Map", "Normal"], isColor: false },
                { key: "bumpPath", path: sBumpPath, names: ["Bump Strength", "Bump"], isColor: false },
                { key: "opacityPath", path: sOpacityPath, names: ["Cutout Opacity", "Opacity Strength"], isColor: false },
                { key: "emissionPath", path: sEmissionPath, names: ["Emission Color"], isColor: true }
            ];

            for (var t = 0; t < aTexOps.length; t++) {
                var oTexOp = aTexOps[t];
                if (!oTexOp.path) continue;
                var oTexRes = setMaterialTextureProp(oMat, oTexOp.names, oTexOp.path, oTexOp.isColor);
                if (oTexRes.ok) {
                    aAppliedFields.push(oTexOp.key);
                } else {
                    aMissingTextures.push(oEntry.label + " (" + oTexOp.key + "): " + oTexRes.reason);
                }
            }

            aUpdated.push({
                node: String(oEntry.node.getLabel() || oEntry.node.getName()),
                surface: oEntry.label,
                slotIndex: oEntry.slotIndex,
                applied: aAppliedFields
            });
        }

        if (hubPrint) {
            hubPrint("Обновлено поверхностей DAZ: " + aUpdated.length + (sPresetName ? (" (пресет: " + sPresetName + ")") : ""));
        }

        return {
            matchedSurfacesCount: aMatches.length,
            updatedSurfaces: aUpdated,
            presetApplied: sPresetName,
            dufPreset: oDufResult,
            missingTextures: aMissingTextures
        };
    }

    function roundSpecFloatEs5(nVal) {
        if (!isFinite(Number(nVal))) return 0;
        return Math.round(Number(nVal) * 10000) / 10000;
    }

    function clampSpec01Es5(nVal) {
        var n = Number(nVal);
        if (!isFinite(n)) return 0;
        if (n < 0) return 0;
        if (n > 1) return 1;
        return roundSpecFloatEs5(n);
    }

    function readMaterialColor01Es5(oMat, aCandidateNames, aDefaultRgba, bFallbackDiffuse) {
        var oProp = findMaterialProperty(oMat, aCandidateNames);
        var oCol = null;
        if (oProp) {
            if (typeof oProp.getColorValue === "function") {
                oCol = oProp.getColorValue();
            } else if (typeof oProp.getValue === "function") {
                oCol = oProp.getValue();
            }
        }
        if (!oCol && bFallbackDiffuse && oMat && typeof oMat.getDiffuseColor === "function") {
            oCol = oMat.getDiffuseColor();
        }
        if (oCol && typeof oCol === "object") {
            var nR = null;
            var nG = null;
            var nB = null;
            if (typeof oCol.red === "number") {
                nR = oCol.red / 255.0;
                nG = oCol.green / 255.0;
                nB = oCol.blue / 255.0;
            } else if (typeof oCol.r === "number") {
                nR = (oCol.r > 1.0) ? (oCol.r / 255.0) : oCol.r;
                nG = (oCol.g > 1.0) ? (oCol.g / 255.0) : oCol.g;
                nB = (oCol.b > 1.0) ? (oCol.b / 255.0) : oCol.b;
            }
            if (nR !== null && nG !== null && nB !== null) {
                return [clampSpec01Es5(nR), clampSpec01Es5(nG), clampSpec01Es5(nB), 1.0];
            }
        }
        return [
            roundSpecFloatEs5(aDefaultRgba[0]),
            roundSpecFloatEs5(aDefaultRgba[1]),
            roundSpecFloatEs5(aDefaultRgba[2]),
            roundSpecFloatEs5(aDefaultRgba.length > 3 ? aDefaultRgba[3] : 1.0)
        ];
    }

    function readMaterialScalarInfoEs5(oMat, aCandidateNames, nDefault) {
        var oProp = findMaterialProperty(oMat, aCandidateNames);
        if (oProp) {
            var vRaw = null;
            if (typeof oProp.getDoubleValue === "function") {
                vRaw = oProp.getDoubleValue();
            } else if (typeof oProp.getValue === "function") {
                vRaw = oProp.getValue();
            }
            if (typeof vRaw === "number" && isFinite(vRaw)) {
                return { found: true, value: roundSpecFloatEs5(vRaw) };
            }
        }
        return { found: false, value: roundSpecFloatEs5(nDefault) };
    }

    function readMaterialTexturePathEs5(oMat, aCandidateNames, bFallbackColorMap) {
        var oProp = findMaterialProperty(oMat, aCandidateNames);
        var oMap = null;
        if (oProp) {
            if (typeof oProp.getMapValue === "function") {
                oMap = oProp.getMapValue();
            } else if (typeof oProp.getValue === "function" && oProp.inherits && oProp.inherits("DzImageProperty")) {
                oMap = oProp.getValue();
            }
        }
        if (!oMap && bFallbackColorMap && oMat && typeof oMat.getColorMap === "function") {
            oMap = oMat.getColorMap();
        }
        if (oMap && typeof oMap.getFilename === "function") {
            return String(oMap.getFilename() || "").trim().replace(/\\/g, "/");
        }
        return "";
    }

    function sanitizeSpecNameEs5(sRaw) {
        var sClean = String(sRaw || "").replace(/[^A-Za-z0-9_\-\.]+/g, "_");
        return sClean || "Material";
    }

    function classifyMaterialAlphaModeEs5(sMatName, nCutoutOpacity, sOpacityMapPath) {
        var sLow = String(sMatName || "").toLowerCase();
        if (hasAnyWordToken(sLow, ["glass", "cornea", "tear", "tears", "moisture", "eyemoisture", "eyewet", "water"])) {
            return "BLEND";
        }
        if (sOpacityMapPath || nCutoutOpacity < 0.99 || hasAnyWordToken(sLow, ["hair", "lash", "eyelash", "eyelashes", "brow", "eyebrow", "eyebrows", "lace", "transparent"])) {
            return "MASK";
        }
        return "OPAQUE";
    }

    function runExtractMaterialsSpecAction(oPayload, hubPrint) {
        var oQueryPayload = {};
        if (oPayload && typeof oPayload === "object") {
            for (var sKey in oPayload) {
                if (oPayload.hasOwnProperty(sKey)) {
                    oQueryPayload[sKey] = oPayload[sKey];
                }
            }
        }
        if (oQueryPayload.scope === "scene" || oQueryPayload.allNodes === true) {
            if (!oQueryPayload.targetCategory && !oQueryPayload.category) {
                oQueryPayload.targetCategory = "all";
            }
        }

        var aMatches = collectSurfaceTargets(oQueryPayload);
        if (aMatches.length === 0 && !oQueryPayload.target && !oQueryPayload.targetCategory && !oQueryPayload.category) {
            oQueryPayload.targetCategory = "all";
            aMatches = collectSurfaceTargets(oQueryPayload);
        }

        var bIncludeDuplicates = (oQueryPayload.includeDuplicates === true);
        var bStrictDeduplicate = (oQueryPayload.strictDeduplicate === true);
        var aSpecs = [];
        var oSeenByName = {};
        var oSeenTextures = {};
        var aUniqueTextures = [];

        function registerTexPath(sPath) {
            if (sPath && !oSeenTextures[sPath]) {
                oSeenTextures[sPath] = true;
                aUniqueTextures.push(sPath);
            }
        }

        for (var i = 0; i < aMatches.length; i++) {
            var oEntry = aMatches[i];
            var oMat = oEntry.material;
            var sNodeName = String(oEntry.node.getName() || "");
            var sNodeLabel = String(oEntry.node.getLabel() || sNodeName);
            var sMatName = oEntry.name || oEntry.label || ("Slot_" + oEntry.slotIndex);
            var sMatClass = String(oMat.className ? oMat.className() : "");

            var aBaseColor = readMaterialColor01Es5(oMat, ["Base Color", "Diffuse Color", "Diffuse"], [0.8, 0.8, 0.8, 1.0], true);
            var oRoughInfo = readMaterialScalarInfoEs5(oMat, ["Glossy Roughness", "Roughness", "Specular Roughness"], 0.5);
            var nRoughness = oRoughInfo.value;
            if (!oRoughInfo.found) {
                var oGlossInfo = readMaterialScalarInfoEs5(oMat, ["Glossiness"], -1);
                if (oGlossInfo.found && oGlossInfo.value >= 0) {
                    nRoughness = clampSpec01Es5(1.0 - oGlossInfo.value);
                }
            } else {
                nRoughness = clampSpec01Es5(nRoughness);
            }

            var oMetalInfo = readMaterialScalarInfoEs5(oMat, ["Metallic Weight", "Metallicity", "Metallic Flakes Weight"], 0.0);
            var nMetallic = clampSpec01Es5(oMetalInfo.value);

            var oSpecInfo = readMaterialScalarInfoEs5(oMat, ["Glossy Layered Weight", "Specular Strength", "Reflectivity"], 0.5);
            var nSpecular = clampSpec01Es5(oSpecInfo.value);

            var oIorInfo = readMaterialScalarInfoEs5(oMat, ["Refraction Index", "IOR", "Index of Refraction"], 1.45);
            var nIor = roundSpecFloatEs5(oIorInfo.value);

            var oOpacityInfo = readMaterialScalarInfoEs5(oMat, ["Cutout Opacity", "Opacity Strength", "Opacity"], 1.0);
            var nCutoutOpacity = clampSpec01Es5(oOpacityInfo.value);
            aBaseColor[3] = nCutoutOpacity;

            var oSssInfo = readMaterialScalarInfoEs5(oMat, ["Translucency Weight", "Subsurface Weight", "SSS Amount"], 0.0);
            var nSubsurface = clampSpec01Es5(oSssInfo.value);

            var oCoatInfo = readMaterialScalarInfoEs5(oMat, ["Top Coat Weight", "Coat Weight"], 0.0);
            var nCoat = clampSpec01Es5(oCoatInfo.value);

            var aEmColor = readMaterialColor01Es5(oMat, ["Emission Color"], [0.0, 0.0, 0.0, 1.0], false);
            var oEmLumInfo = readMaterialScalarInfoEs5(oMat, ["Emission Strength", "Luminance"], 0.0);
            var nEmStrength = roundSpecFloatEs5(oEmLumInfo.value);
            if (aEmColor[0] <= 0.001 && aEmColor[1] <= 0.001 && aEmColor[2] <= 0.001) {
                nEmStrength = 0.0;
            } else if (nEmStrength < 0) {
                nEmStrength = 0.0;
            }

            var sDiffuseMap = readMaterialTexturePathEs5(oMat, ["Base Color", "Diffuse Color", "Diffuse"], true);
            var sRoughMap = readMaterialTexturePathEs5(oMat, ["Glossy Roughness", "Roughness", "Specular Roughness"], false);
            var sMetalMap = readMaterialTexturePathEs5(oMat, ["Metallic Weight", "Metallicity"], false);
            var sNormalMap = readMaterialTexturePathEs5(oMat, ["Normal Map", "Normal"], false);
            var sBumpMap = readMaterialTexturePathEs5(oMat, ["Bump Strength", "Bump"], false);
            var sOpacityMap = readMaterialTexturePathEs5(oMat, ["Cutout Opacity", "Opacity Strength", "Opacity"], false);
            var sEmissionMap = readMaterialTexturePathEs5(oMat, ["Emission Color"], false);

            registerTexPath(sDiffuseMap);
            registerTexPath(sRoughMap);
            registerTexPath(sMetalMap);
            registerTexPath(sNormalMap);
            registerTexPath(sBumpMap);
            registerTexPath(sOpacityMap);
            registerTexPath(sEmissionMap);

            var sAlphaMode = classifyMaterialAlphaModeEs5(sMatName + " " + oEntry.label, nCutoutOpacity, sOpacityMap);
            var sSig = sDiffuseMap + "|" + sNormalMap + "|" + sRoughMap + "|" + sOpacityMap + "|" + aBaseColor.join(",") + "|" + nRoughness + "|" + nMetallic;
            var sOutName = sMatName;

            if (!bIncludeDuplicates) {
                var oPrev = oSeenByName[sMatName];
                if (oPrev) {
                    if (oPrev.sig === sSig || bStrictDeduplicate) {
                        continue;
                    }
                    sOutName = sanitizeSpecNameEs5(sNodeName) + "_" + sMatName;
                    if (oSeenByName[sOutName]) {
                        continue;
                    }
                }
                oSeenByName[sOutName] = { sig: sSig };
            }

            aSpecs.push({
                name: sOutName,
                label: oEntry.label,
                node: sNodeLabel,
                nodeName: sNodeName,
                nodeCategory: oEntry.nodeCategory,
                slotIndex: oEntry.slotIndex,
                className: sMatClass,
                baseColor: aBaseColor,
                metallic: nMetallic,
                roughness: nRoughness,
                specular: nSpecular,
                ior: nIor,
                emissionColor: aEmColor,
                emissionStrength: nEmStrength,
                subsurfaceWeight: nSubsurface,
                coatWeight: nCoat,
                alpha: nCutoutOpacity,
                cutoutOpacity: nCutoutOpacity,
                alphaMode: sAlphaMode,
                textures: {
                    diffuse: sDiffuseMap,
                    roughness: sRoughMap,
                    metallic: sMetalMap,
                    normal: sNormalMap,
                    bump: sBumpMap,
                    opacity: sOpacityMap,
                    emission: sEmissionMap
                }
            });
        }

        var oResult = {
            schema: 1,
            sourceStation: "daz_studio",
            normalFormat: "OpenGL",
            coordinateSystem: { upAxis: "+Y", forwardAxis: "+Z", unitScaleCm: 1.0 },
            matchedSurfacesCount: aMatches.length,
            materialsCount: aSpecs.length,
            textureFilesCount: aUniqueTextures.length,
            textureFiles: aUniqueTextures,
            specPath: "",
            materials: aSpecs
        };

        var sRawOutPath = String((oPayload && (oPayload.path || oPayload.outputPath || oPayload.specPath)) || "").trim().replace(/\\/g, "/");
        if (!sRawOutPath && oPayload && oPayload.outputDir) {
            var sOutDir = String(oPayload.outputDir).trim().replace(/\\/g, "/").replace(/\/+$/, "");
            if (sOutDir) {
                sRawOutPath = sOutDir + "/materials_spec.json";
            }
        }
        if (sRawOutPath) {
            var oOutInfo = new DzFileInfo(sRawOutPath);
            var sParentDir = String(oOutInfo.path() || "").replace(/\\/g, "/");
            if (sParentDir) {
                var oParentDir = new DzDir(sParentDir);
                if (!oParentDir.exists()) {
                    oParentDir.mkpath(sParentDir);
                }
            }
            if (!writeJsonFile(sRawOutPath, oResult)) {
                throw new Error("Не удалось записать materials_spec.json в " + sRawOutPath);
            }
            oResult.specPath = sRawOutPath;
        }

        if (hubPrint) {
            hubPrint("Извлечена Iray-спецификация материалов DAZ: " + aSpecs.length + " слотов, текстур=" + aUniqueTextures.length + (oResult.specPath ? (" (" + oResult.specPath + ")") : "") + ".");
        }
        return oResult;
    }

    function executePendingCommand(sBridgeDir) {
        var sCmdPath = sBridgeDir + "/daz_command.json";
        var oInfo = new DzFileInfo(sCmdPath);
        if (!oInfo.exists()) {
            return false;
        }

        var oPayload = readJsonFile(sCmdPath);
        var oDel = new DzFile(sCmdPath);
        oDel.remove();

        if (!oPayload) {
            return false;
        }

        var sAction = String(oPayload.action || "exec").toLowerCase();
        var aLogs = [];
        var oCapturedData = null;
        var oRes = {
            id: oPayload.id || "",
            ok: true,
            output: "",
            error: "",
            data: null
        };

        var hubPrint = function (msg) {
            aLogs.push(String(msg));
            print("[DAZ Live] " + String(msg));
        };

        var hubData = function (dataObj) {
            oCapturedData = dataObj;
        };

        if (sAction === "inspect_scene") {
            try {
                oCapturedData = inspectCurrentScene(oPayload.maxPropsPerNode || 60, sBridgeDir);
                oRes.data = oCapturedData;
                oRes.output = "Снимок сцены DAZ собран (узлов: " + oCapturedData.totalNodesInScene + ", активных морфов: " + oCapturedData.nonZeroMorphsCount + ").";
            } catch (errInspect) {
                oRes.ok = false;
                oRes.error = String(errInspect);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "search_morphs") {
            try {
                oCapturedData = searchNodeMorphs(
                    String(oPayload.target || ""),
                    String(oPayload.query || ""),
                    oPayload.limit || 40,
                    String(oPayload.category || ""),
                    oPayload.activeOnly === true);
                oRes.data = oCapturedData;
                oRes.output = "Найдено морфов/свойств в сцене: " + oCapturedData.matchCount + ".";
            } catch (errMorphSearch) {
                oRes.ok = false;
                oRes.error = String(errMorphSearch);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "get_active_morphs") {
            try {
                oCapturedData = searchNodeMorphs(
                    String(oPayload.target || ""),
                    String(oPayload.query || ""),
                    oPayload.limit || 80,
                    String(oPayload.category || ""),
                    true);
                oRes.data = oCapturedData;
                oRes.output = "Активных морфов/свойств в сцене: " + oCapturedData.matchCount + ".";
            } catch (errActiveMorphs) {
                oRes.ok = false;
                oRes.error = String(errActiveMorphs);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "search_library") {
            try {
                oCapturedData = searchContentLibrary(String(oPayload.query || ""), oPayload.limit || 25, oPayload.priorityDirs || [], sBridgeDir);
                oRes.data = oCapturedData;
                oRes.output = "Найдено файлов в библиотеке DAZ: " + oCapturedData.matchCount + " (проверено: " + oCapturedData.scannedFiles + ").";
            } catch (errSearch) {
                oRes.ok = false;
                oRes.error = String(errSearch);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "capture_qa_views") {
            try {
                oCapturedData = runCaptureQaViewsAction(oPayload);
                oRes.data = oCapturedData;
                oRes.output = "Снято QA-ракурсов DAZ Viewport: " + oCapturedData.views.length + " в " + oCapturedData.outputDir + ".";
            } catch (errQa) {
                oRes.ok = false;
                oRes.error = String(errQa);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "inspect_scene_spatial" || sAction === "spatial_inspect" || sAction === "inspect_spatial") {
            try {
                oCapturedData = runInspectSceneSpatialAction(oPayload);
                oRes.data = oCapturedData;
                oRes.output = "Пространственный анализ сцены DAZ: объектов=" + oCapturedData.objectCount + ", мебели=" + oCapturedData.furnitureCount + ".";
            } catch (errSpatial) {
                oRes.ok = false;
                oRes.error = String(errSpatial);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "validate_scene_qa") {
            try {
                oCapturedData = runValidateSceneQaAction(oPayload);
                oRes.data = oCapturedData;
                oRes.output = oCapturedData.passed
                    ? "QA-проверка DAZ пройдена без замечаний."
                    : ("QA-проверка DAZ нашла " + oCapturedData.issueCount + " замечаний.");
            } catch (errVal) {
                oRes.ok = false;
                oRes.error = String(errVal);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "detect_generation") {
            try {
                oCapturedData = runDetectGenerationAction(oPayload);
                oRes.data = oCapturedData;
                oRes.output = "Поколение DAZ: " + oCapturedData.primaryGeneration
                    + " (фигур: " + oCapturedData.figuresCount
                    + ", коллизий имён: " + oCapturedData.collisions.nameCollisionCount + ").";
            } catch (errDetectGen) {
                oRes.ok = false;
                oRes.error = String(errDetectGen);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "extract_materials_spec" || sAction === "extract_materials") {
            try {
                oCapturedData = runExtractMaterialsSpecAction(oPayload, hubPrint);
                oRes.data = oCapturedData;
                oRes.output = aLogs.join("\n") || ("Извлечено материалов DAZ (Iray): " + oCapturedData.materialsCount + ".");
            } catch (errExtractMats) {
                oRes.ok = false;
                oRes.error = String(errExtractMats);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "wardrobe_action" || sAction === "daz_wardrobe") {
            var sWardrobeSub = String(oPayload.subAction || oPayload.operation || oPayload.mode || "list_attached_items").toLowerCase();
            if (sWardrobeSub === "list_attached_items" || sWardrobeSub === "list" || sWardrobeSub === "inventory") {
                try {
                    oCapturedData = runWardrobeAction(oPayload, hubPrint);
                    oRes.data = oCapturedData;
                    oRes.output = "Надето на '" + oCapturedData.target + "': " + oCapturedData.count + " предметов.";
                } catch (errWardrobeRead) {
                    oRes.ok = false;
                    oRes.error = String(errWardrobeRead);
                }
                writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
                return true;
            }

            beginUndo();
            try {
                oCapturedData = runWardrobeAction(oPayload, hubPrint);
                acceptUndo("Universal3DHub wardrobe_action (" + sWardrobeSub + ")");
                oRes.data = oCapturedData;
                oRes.output = aLogs.join("\n") || ("Выполнено действие гардероба: " + sWardrobeSub);
            } catch (errWardrobeMut) {
                cancelUndo();
                oRes.ok = false;
                oRes.output = aLogs.join("\n");
                oRes.error = String(errWardrobeMut);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "set_surface_material" || sAction === "daz_material_swap" || sAction === "material_texture_swap") {
            var sMatSub = String(oPayload.subAction || oPayload.operation || "").trim().toLowerCase();
            if (sMatSub === "list_surfaces" || sMatSub === "list" || sMatSub === "inspect") {
                try {
                    oCapturedData = runSetSurfaceMaterialAction(oPayload, hubPrint);
                    oRes.data = oCapturedData;
                    oRes.output = "Найдено поверхностей DAZ: " + oCapturedData.count + ".";
                } catch (errMatList) {
                    oRes.ok = false;
                    oRes.error = String(errMatList);
                }
                writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
                return true;
            }

            beginUndo();
            try {
                oCapturedData = runSetSurfaceMaterialAction(oPayload, hubPrint);
                acceptUndo("Universal3DHub set_surface_material");
                oRes.data = oCapturedData;
                oRes.output = aLogs.join("\n") || ("Обновлено поверхностей DAZ: " + oCapturedData.matchedSurfacesCount);
            } catch (errMatMut) {
                cancelUndo();
                oRes.ok = false;
                oRes.output = aLogs.join("\n");
                oRes.error = String(errMatMut);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "capture_scene_pose_hierarchy") {
            try {
                oCapturedData = runCaptureScenePoseHierarchyAction(oPayload, hubPrint);
                oRes.data = oCapturedData;
                oRes.output = aLogs.join("\n") || ("Захвачена иерархия позы DAZ: костей=" + oCapturedData.bones.length + ", пропсов=" + oCapturedData.prop_nodes.length + ", морфов=" + oCapturedData.morph_targets.length + ".");
            } catch (errCapPose) {
                oRes.ok = false;
                oRes.error = String(errCapPose);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (sAction === "set_morphs" || sAction === "load_and_fit" || sAction === "pose_and_keyframe" || sAction === "pose_to_pose_animate" || sAction === "animate_pose_to_pose" || sAction === "apply_baked_animation" || sAction === "fit_pose_to_surface" || sAction === "semantic_pose_in_scene" || sAction === "semantic_pose" || sAction === "import_3d_file" || sAction === "export_fbx" || sAction === "preflight_export") {
            beginUndo();
            try {
                if (sAction === "set_morphs") {
                    oCapturedData = runSetMorphsAction(oPayload, hubPrint);
                } else if (sAction === "load_and_fit") {
                    oCapturedData = runLoadAndFitAction(oPayload, hubPrint);
                } else if (sAction === "apply_baked_animation") {
                    oCapturedData = runApplyBakedAnimationAction(oPayload, hubPrint);
                } else if (sAction === "pose_and_keyframe" || sAction === "pose_to_pose_animate" || sAction === "animate_pose_to_pose") {
                    oCapturedData = runPoseAndKeyframeAction(oPayload, hubPrint);
                } else if (sAction === "fit_pose_to_surface" || sAction === "semantic_pose_in_scene" || sAction === "semantic_pose") {
                    oCapturedData = runFitPoseToSurfaceAction(oPayload, hubPrint);
                } else if (sAction === "preflight_export") {
                    oCapturedData = runPreflightExportAction(oPayload, hubPrint);
                } else if (sAction === "export_fbx") {
                    oCapturedData = runExportFbxAction(oPayload, hubPrint);
                } else {
                    oCapturedData = runImport3dFileAction(oPayload, hubPrint);
                }
                acceptUndo("Universal3DHub " + sAction);
                oRes.data = oCapturedData;
                oRes.output = aLogs.join("\n") || ("Выполнено действие: " + sAction);
            } catch (errAtomic) {
                cancelUndo();
                oRes.ok = false;
                oRes.output = aLogs.join("\n");
                oRes.error = String(errAtomic);
            }
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        if (!oPayload.code) {
            oRes.ok = false;
            oRes.error = "Пустой код команды (action=" + sAction + ").";
            writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
            return true;
        }

        // Обязательный шаг Undo перед выполнением AI-скрипта
        beginUndo();
        try {
            var oContentMgr = App.getContentMgr();
            var fn = new Function("hubPrint", "hubData", "Scene", "App", "ContentMgr", String(oPayload.code));
            fn(hubPrint, hubData, Scene, App, oContentMgr);
            acceptUndo("Universal3DHub AI Command");
            oRes.data = oCapturedData;
            oRes.output = aLogs.join("\n");
            if (!oRes.output) {
                oRes.output = "Скрипт DAZ выполнен успешно (Undo сохранен).";
            }
        } catch (err) {
            cancelUndo();
            oRes.ok = false;
            oRes.output = aLogs.join("\n");
            oRes.error = String(err);
        }

        writeJsonFile(sBridgeDir + "/daz_result.json", oRes);
        return true;
    }

    function runInteractiveWatchDialog(sBridgeDir) {
        var oDlg = new DzBasicDialog();
        oDlg.caption = "Universal 3D Hub — DAZ Live Bridge (Two-Way)";

        var oLabel = new DzLabel(oDlg);
        oLabel.text = "Двусторонний Live Watch активен.\nПоддержка: AI-скрипты (Undo), инспектор сцены и поиск по библиотеке ContentMgr.\nНе закрывайте окно, пока работаете с DAZ Agent / Копилотом.";
        oDlg.addWidget(oLabel);

        var oStatus = new DzLabel(oDlg);
        oStatus.text = "Выполнено команд: 0";
        oDlg.addWidget(oStatus);

        var nCount = 0;
        var oTimer = new DzTimer();
        oTimer.interval = 400;
        oTimer.timeout.connect(function () {
            writeHeartbeat(sBridgeDir);
            if (executePendingCommand(sBridgeDir)) {
                nCount++;
                oStatus.text = "Выполнено команд: " + nCount + " (последняя в " + (new Date()).toLocaleTimeString() + ")";
            }
        });

        writeHeartbeat(sBridgeDir);
        oTimer.start();
        oDlg.exec();
        oTimer.stop();
    }

    function main() {
        var sBridgeDir = getBridgeDir();
        if (!sBridgeDir) {
            print("ERROR: LOCALAPPDATA not available for daz_live_exec.dsa.");
            return;
        }

        if (executePendingCommand(sBridgeDir)) {
            return;
        }

        runInteractiveWatchDialog(sBridgeDir);
    }

    main();
})();
```



## Контракт ответа (обязателен)

## 5. Формат ответа Gemini

Ровно четыре блока, в таком порядке. Без преамбул и извинений.

````markdown
## ПЛАН
1–5 пунктов: что и зачем.

## ПАТЧ
```diff
--- a/путь/файл.cs
+++ b/путь/файл.cs
@@ ...
```
Новый файл целиком — блоком ```file path=путь/файл.cs

## ПРОВЕРКА
Команды и критерии, по которым видно, что готово.

## РИСКИ
Что может сломаться и куда смотреть глазами.
````

Правила:
- **Один патч — одна задача.** Не «заодно поправил ещё пять файлов».
- **Не выдумывать API.** Ссылаться только на то, что есть в `context.md`.
- **Unified diff обязателен**; при сомнении — полный файл в блоке `file`.
- Если данных не хватает — блок `## ПЛАН` с одним пунктом «нужен файл X» и пустой `## ПАТЧ`.