# Пакет задачи T-101

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-101",
  "turn": "agent",
  "base": "0f1f980",
  "round": 1,
  "bounces": 0,
  "updated": "2026-12-17T11:49:00-08:00",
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
      "status": "awaiting_windows_verify",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5 (без let, const, =>, `...`). Добавить action='export_fbx' через App.getExportMgr() (DzFbxExporter, FBX Binary, без камер/света, с морфами, учёт осей DAZ +Y up, в beginUndo/acceptUndo/cancelUndo) и расширить inspectCurrentScene (inspect_scene) списком ненулевых морфов (nonZeroMorphs) и проверкой свежести daz_heartbeat.txt (heartbeat).",
      "acceptance": "ES5-проверка (нет let/const/=>/`), dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64, dotnet test Universal3DHub/Universal3DHub.sln -c Release, pwsh tools/verify.ps1"
    },
    {
      "id": "T-102",
      "title": "3ds Max: capture_qa_views (4 ракурса PNG)",
      "status": "pending",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить action='capture_qa_views' (захват 4 ракурсов вьюпорта front/side_r/back/top_3q в PNG в outputDir с возвратом путей для VLM, учёт +Z up в 3ds Max, pymxs.undo / восстановление камеры и ракурса в try/finally).",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-103",
      "title": "Unreal Engine 5: export_fbx и capture_qa_views",
      "status": "pending",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='export_fbx' (unreal.AssetExportTask + unreal.ExporterFBX без диалогов, в ScopedEditorTransaction, координаты +Z up / см) и action='capture_qa_views' (захват 3–4 ракурсов уровня в PNG через Slate post-tick callback с восстановлением положения камеры).",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-104",
      "title": "Unity Editor: capture_qa_views, export_fbx и validate_unity_asset",
      "status": "pending",
      "files": [
        "Scripts/UnityLiveBridge.cs"
      ],
      "requirements": "Без добавления команды exec! Реализовать action='capture_qa_views' (скрытая Camera -> RenderTexture -> PNG в +Y up с DestroyImmediate в finally), action='export_fbx' (через reflection UnityEditor.Formats.Fbx.Exporter с понятным статусом при отсутствии пакета, Undo для сцены) и action='validate_unity_asset' (проверка SkinnedMeshRenderer, Humanoid Avatar, Missing Scripts, розовых/InternalErrorShader материалов).",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release, проверка отсутствия exec в Scripts/UnityLiveBridge.cs"
    },
    {
      "id": "T-105",
      "title": "C# Матрица StationCapabilities и fallback через Blender headless",
      "status": "pending",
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
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs"
      ],
      "requirements": "Добавить PrepareModKitPackageAsync (prepare_modkit_package) по Docs/modkit_rules.md: проверка/подготовка костей InzoiBase, <=4 веса + Normalize All, root в (0,0,0), UV1, UCX_, проверка/конвертация текстур _D/_N DirectX/_ORM с сохранением modkit_qa_report.json.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-107",
      "title": "C# Интеграция инструментов в AiCopilotViewModel и ContextLoaderService",
      "status": "pending",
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
      "status": "pending",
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
      "status": "pending",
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
      "status": "pending",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5. Добавить action='preflight_export' (скрытие ресниц/бровей/геошеллов, SubD=0, заморозка dForce в beginUndo/acceptUndo) и action='detect_generation' (определение Genesis 1–9 и коллизий имён узлов).",
      "acceptance": "ES5-проверка, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-111",
      "title": "DAZ Studio: extract_materials_spec (Iray в JSON)",
      "status": "pending",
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
  "comment": "T-101 implemented in Scripts/daz_live_exec.dsa (strict ES5, ES5_ISSUES=0) + clean patch against 0f1f980 in handoff/tasks/T-101/diff.patch. Awaiting Windows dotnet build -c Release -r win-x64, dotnet test -c Release, and pwsh tools/verify.ps1 before advancing to T-102."
}
```


## Задача

# T-101 — DAZ Studio: `export_fbx` и расширенный `inspect_scene`

- **Статус:** `implemented (awaiting Windows verify.ps1)`
- **База:** `0f1f980`
- **Целевой файл:** `Scripts/daz_live_exec.dsa`
- **Патч относительно `0f1f980`:** `handoff/tasks/T-101/diff.patch` (`git apply handoff/tasks/T-101/diff.patch`)

## Цель
Добавить в `Scripts/daz_live_exec.dsa`:
1. **`action = "export_fbx"`** через `App.getExportMgr().findExporterByClassName("DzFbxExporter")` (по аналогии с `Scripts/daz_bridge.dsa:257-360`):
   - экспорт в **FBX Binary** (`FBX 2014 -- Binary`), без камер и света, с поддержкой морфов (`doMorphs`), с управляемыми флагами выделенных узлов / `target` (с сохранением/восстановлением выделения в `finally`) и учётом осей (`+Y up`, `+Z forward`, `1.0` см);
   - выполнение строго внутри `beginUndo()` / `acceptUndo("Universal3DHub export_fbx")` (и `cancelUndo()` в `catch`).
   - вернуть `{ ok: true, output: "...", data: { exportedPath, nodeCount, selectedOnly, includeMorphs, includeAnimation, fbxFormat, coordinateSystem } }`.
2. **Расширенный `inspect_scene` (`inspectCurrentScene`):**
   - добавить сводный список **ненулевых морфов/свойств** по сцене (`collectSceneNonZeroMorphs` -> `nonZeroMorphsCount`, `nonZeroMorphs`);
   - добавить проверку файла `daz_heartbeat.txt` в папке моста (`readHeartbeatStatus` -> `heartbeat: { path, exists, lastBeatMs, ageMs, alive }`) и `coordinateSystem`.

## Ограничения
- **Строго ES5!** Никаких `let`, `const`, стрелочных функций `=>`, шаблонных строк `` `...` ``, деструктуризации или default-параметров.
- Не менять формат существующих `actions` (`set_morphs`, `capture_qa_views`, `daz_material_swap`, `apply_baked_animation`, `wardrobe_action`).
- Не включать в патч никакие бинарные/контентные ассеты DAZ (`.duf`, морфы, текстуры).

## Критерии приёмки
1. В `Scripts/daz_live_exec.dsa` реализованы `export_fbx` и поля `nonZeroMorphs` + `heartbeat` в `inspectCurrentScene`.
2. Синтаксическая проверка не находит ни одного `let`, `const`, `=>` или `` ` `` вне комментариев/строк (`ES5_ISSUES: 0`).
3. `dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64` и `dotnet test Universal3DHub/Universal3DHub.sln -c Release` (или `pwsh tools/verify.ps1`) завершаются со статусом `PASS` (`0` ошибок, `0` предупреждений).



## Исходники


### `Scripts/daz_live_exec.dsa` (строки 1-360 из 2064)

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
//     * "capture_qa_views" — быстрый OpenGL capture 4 ракурсов (front, side_r, back, top_3q) без нагрузки на Iray/VRAM
//     * "validate_scene_qa" — быстрая проверка сцены DAZ (границы пола, материалы, NaN, кости)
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
```

### `Scripts/daz_live_exec.dsa` (строки 970-1100 из 2064)

```javascript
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

    function runCaptureQaViewsAction(oPayload) {
        var oVpMgr = (typeof MainWindow !== "undefined" && MainWindow) ? MainWindow.getViewportMgr() : null;
        var oActiveVp = oVpMgr ? oVpMgr.getActiveViewport() : null;
        var o3dVp = oActiveVp ? oActiveVp.get3DViewport() : null;
        if (!o3dVp) {
            throw new Error("Активный 3D Viewport DAZ Studio недоступен.");
        }

```

### `Scripts/daz_live_exec.dsa` (строки 1840-2000 из 2064)

```javascript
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

        if (sAction === "set_morphs" || sAction === "load_and_fit" || sAction === "pose_and_keyframe" || sAction === "import_3d_file" || sAction === "export_fbx") {
            beginUndo();
            try {
                if (sAction === "set_morphs") {
                    oCapturedData = runSetMorphsAction(oPayload, hubPrint);
                } else if (sAction === "load_and_fit") {
                    oCapturedData = runLoadAndFitAction(oPayload, hubPrint);
                } else if (sAction === "pose_and_keyframe") {
                    oCapturedData = runPoseAndKeyframeAction(oPayload, hubPrint);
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
```

### `Scripts/daz_bridge.dsa` (строки 240-375 из 367)

```javascript

        var aFiles = oFbmFolder.entryList(["*.png", "*.jpg", "*.jpeg", "*.tga", "*.tif", "*.tiff"], DzDir.Files);
        for (var i = 0; i < aFiles.length; i++) {
            var sSrc = sFbmDir + "/" + aFiles[i];
            var sDst = sTexturesDir + "/" + aFiles[i];
            var oSrcFile = new DzFile(sSrc);
            if (oSrcFile.exists()) {
                oSrcFile.copy(sDst);
            }
        }
        print("[daz_bridge] Собраны текстуры из .fbm (" + aFiles.length + " шт.) -> " + sTexturesDir);
    }

    // -------------------------------------------------------------------------
    // Экспорт и импорт FBX (строго по api_examples_ref.txt)
    // -------------------------------------------------------------------------
    function exportToFbx(sOutputPath, bIncludeAnimation, bExportMorphs) {
        var oExportMgr = App.getExportMgr();
        var oExporter = oExportMgr.findExporterByClassName("DzFbxExporter");
        if (!oExporter) {
            print("ERROR: DzFbxExporter not found");
            return false;
        }

        var oSettings = new DzFileIOSettings();
        oSettings.setBoolValue("doSelected", true);           // Только выделенное
        oSettings.setBoolValue("doVisible", true);            // Только видимое
        oSettings.setBoolValue("doFigures", true);            // Скелет и меш фигуры
        oSettings.setBoolValue("doProps", true);              // Пропсы и одежда
        oSettings.setBoolValue("doLights", false);
        oSettings.setBoolValue("doCameras", false);
        oSettings.setBoolValue("doAnims", bIncludeAnimation); // Анимация (true/false)
        oSettings.setBoolValue("doMorphs", Boolean(bExportMorphs)); // Shape Keys по флагу из Настроек
        oSettings.setBoolValue("doEmbed", false);             // Не вшивать текстуры в FBX
        oSettings.setBoolValue("doCollectTextures", true);    // Собрать текстуры в папку .fbm
        oSettings.setBoolValue("doMergeClothing", false);     // Не сливать одежду с телом
        oSettings.setBoolValue("doSubD", false);              // Базовая сетка (без SubD)
        oSettings.setStringValue("Preset", "FBX 2014 -- Binary");
        oSettings.setIntValue("RunSilent", 1);                // Silent mode без диалогов

        var nStatus = oExporter.writeFile(sOutputPath, oSettings);
        oExporter.deleteLater();
        return (nStatus === 0);
    }

    function importFromFbx(sInputPath) {
        var oImportMgr = App.getImportMgr();
        var oImporter = oImportMgr.findImporterByClassName("DzFbxImporter");
        if (!oImporter) {
            print("ERROR: DzFbxImporter not found");
            return false;
        }

        var oSettings = new DzFileIOSettings();
        oSettings.setIntValue("RunSilent", 1);
        oSettings.setBoolValue("doTake", true);

        var nStatus = oImporter.readFile(sInputPath, oSettings);
        oImporter.deleteLater();
        return (nStatus === 0);
    }

    // -------------------------------------------------------------------------
    // Точка входа
    // -------------------------------------------------------------------------
    function main() {
        var sManifestPath = resolveManifestPath();
        if (!sManifestPath) {
            print("ERROR: manifest.json path not found (HUB_MANIFEST_PATH or active_manifest.txt).");
            return;
        }

        var oManifest = readJsonFile(sManifestPath);
        if (!oManifest) {
            return;
        }

        var sOp = (typeof System !== "undefined" && typeof System.getenv === "function")
            ? (System.getenv("HUB_OPERATION") || "")
            : "";
        if (!sOp) {
            sOp = (oManifest.direction === "ToDaz") ? "import" : "export";
        }

        var sFbxPath = String(oManifest.fbxFilePath || "");
        if (!sFbxPath) {
            print("ERROR: manifest.fbxFilePath is empty.");
            return;
        }

        if (sOp === "import") {
            print("[daz_bridge] Импорт FBX обратно в DAZ Studio: " + sFbxPath);
            var bImpOk = importFromFbx(sFbxPath);
            if (!bImpOk) {
                print("ERROR: DzFbxImporter failed for " + sFbxPath);
                return;
            }
            print("[daz_bridge] Импорт завершен успешно.");
            return;
        }

        // Режим export
        var bIncludeAnim = (oManifest.assetType === "Animation");
        var oRigOpts = oManifest.riggingOptions || {};
        var bExportAnatomical = Boolean(oRigOpts.exportAnatomicalMeshes);
        var bExportMorphs = Boolean(oRigOpts.exportMorphs);
        var aBackups = prepareSceneForCleanExport(String(oManifest.assetType || "Clothing"), bExportAnatomical);
        var bExpOk = false;
        try {
            print("[daz_bridge] Экспорт выделенного объекта в FBX: " + sFbxPath +
                  " (Anatomical=" + bExportAnatomical + ", Morphs=" + bExportMorphs + ")");
            bExpOk = exportToFbx(sFbxPath, bIncludeAnim, bExportMorphs);
        } finally {
            restoreSceneState(aBackups);
        }

        if (!bExpOk) {
            print("ERROR: DzFbxExporter failed for " + sFbxPath);
            return;
        }

        copyCollectedFbmTextures(sFbxPath, String(oManifest.texturesDir || ""));
        writeJsonFile(sManifestPath, oManifest);
        print("[daz_bridge] Экспорт в Hub завершен успешно.");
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