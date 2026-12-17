# Пакет задачи T-108

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-108",
  "turn": "agent",
  "base": "409b0d8",
  "round": 8,
  "bounces": 0,
  "updated": "2026-12-17T13:30:00-08:00",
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
      "status": "awaiting_windows_verify",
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
  "comment": "T-107 verified PASS on Windows (250/250 tests). T-108 implemented in AGENTS.md and Docs/skills/{ue5_rigging_and_materials,unity_humanoid_and_urp,modkit_qa_and_textures}.md (6-station StationCapabilities matrix, export_station_fbx, capture_qa_views, validate_unity_asset without exec, prepare_modkit_package with modkit_qa_report.json, preserving 20 docs / 16 skills) with clean patch handoff/tasks/T-108/diff.patch against 409b0d8; awaiting Windows verify.ps1."
}
```


## Задача

# T-108 — Документация `AGENTS.md` и актуализация скиллов `Docs/skills/*`

- **Статус:** `awaiting_windows_verify`
- **База:** `409b0d8` (`409b0d82e985ff8001e4261090907472348cd495`)
- **Целевые файлы:**
  - `AGENTS.md`
  - `Docs/skills/ue5_rigging_and_materials.md`
  - `Docs/skills/unity_humanoid_and_urp.md`
  - `Docs/skills/modkit_qa_and_textures.md`
- **Патч относительно `409b0d8`:** `handoff/tasks/T-108/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-108/diff.patch`)

## Цель
1. В `AGENTS.md` добавить актуальную таблицу «Матрица возможностей 6 станций (`StationCapabilities`)», список сквозных `agent_tool`, правила по ES5 для DAZ (`Scripts/*.dsa`), запрет `exec` в `Scripts/UnityLiveBridge.cs` и явный `undo`.
2. В `Docs/skills/ue5_rigging_and_materials.md`, `Docs/skills/unity_humanoid_and_urp.md`, `Docs/skills/modkit_qa_and_textures.md` отразить новые инструменты (`export_station_fbx`, `capture_qa_views`, `validate_unity_asset` без `exec`, `prepare_modkit_package` с `modkit_qa_report.json` и Blender headless fallback), сохранив общее количество документов (20) и скиллов (16) и контракты `solve_bio_transition`.

## Критерии приёмки
1. `dotnet test Universal3DHub/Universal3DHub.sln -c Release` проходит (включая `ContextLoader_LoadsAll20KnowledgeDocumentsIncluding16Skills` и `BuildCopilotSystemPrompt_AndSixSkills_IncludeSolveBioTransitionContract`).
2. `pwsh tools/verify.ps1` возвращает `STATUS: PASS`.



## Исходники


### `AGENTS.md` (строки 1-80 из 65)

```markdown
# AGENTS.md — как в этом репозитории работают ИИ-агенты

Проект **Universal 3D Hub** дописывают два ИИ по очереди через GitHub. Если вы — агент,
пришедший в этот репозиторий, сначала прочитайте это.

## Что это за проект

Десктопный оркестратор (C# `.NET 9 WPF`, Win64) и набор мостов для DAZ Studio, Blender, 3ds Max,
inZOI ModKit, UE5, Unity. Внутри — единый 3D-копилот: цикл «модель → `agent_tool` → результат → шаг».

| Путь | Что там |
|---|---|
| `Universal3DHub/Universal3DHub/` | приложение: `Services/`, `ViewModels/`, `Views/`, `Models/` |
| `Universal3DHub/Universal3DHub.Tests/` | xUnit-тесты (единственный автоматический контроль качества) |
| `Scripts/` | мосты: `daz_live_exec.dsa`, `blender_live_addon.py`, `blender_worker.py`, `max_*`, `ue5_*`, `UnityLiveBridge.cs` |
| `Docs/skills/` | 16 скиллов по морфам, одежде, моделированию, анимации, материалам |
| `bone_mapping.json` | карта костей G1–G9 ↔ inZOI/UE5/Unity (1 МБ, 9 профилей) |
| `handoff/` | почтовый ящик между агентами, читать `handoff/PROTOCOL.md` |
| `tools/` | `make_bundle.py`, `apply_answer.py`, `verify.ps1` |

## Матрица возможностей 6 станций (`StationCapabilities`)

| Станция | Транспорт | Оси / Единицы / Нормали | `exec` | `export_fbx` / `export_station_fbx` | `capture_qa_views` | `scene_qa` (`validate_*`) | Blender `--background` fallback |
|---|---|---|---|---|---|---|---|
| **DAZ Studio** | FileQueue (`daz_live_exec.dsa`) | `+Y` up, `+Z` fwd, `1 cm`, OpenGL | ДА (строго ES5) | ДА (`DzFbxExporter`) | ДА (4 PNG) | ДА | ДА |
| **Blender** | Headless + TCP `:17346` | `+Z` up, `-Y` fwd, `100 cm`, OpenGL | ДА (`bpy`) | ДА (пресеты 6 станций) | ДА (Workbench) | ДА (`BVHTree`) | Основной |
| **3ds Max** | TCP `:17347` (`max_live_listener.py`) | `+Z` up, `-Y` fwd, `1 cm`, DirectX | ДА (`pymxs`) | ДА | ДА (4 PNG) | Fallback Blender | ДА |
| **inZOI ModKit** | Staging + Disk Audit | `+Z` up, `+X` fwd, `1 cm`, DirectX | **НЕТ** | Fallback Blender (`export_modkit_fbx`) | Fallback Blender | `prepare_modkit_package` + Blender | ДА |
| **Unreal Engine 5** | TCP `:17348` (`ue5_live_bridge.py`) | `+Z` up, `+X` fwd, `1 cm`, DirectX | ДА (`unreal`) | ДА (`ExporterFBX`) | ДА (Slate 4 PNG) | Fallback Blender | ДА |
| **Unity Editor** | TCP `:17349` (`UnityLiveBridge.cs`) | `+Y` up, `+Z` fwd, `100 cm`, OpenGL | **НЕТ** (запрещён) | ДА (FBX Exporter / fallback) | ДА (`Camera` -> PNG) | ДА (`validate_unity_asset`) | ДА |

Сквозные `agent_tool` Копилота: `inspect_scene`, `export_station_fbx`, `capture_qa_views` (`render_qa_check`), `validate_scene_qa`, `validate_unity_asset` (только Unity), `prepare_modkit_package` (`modkit_qa_report.json`), `solve_bio_transition`. Подробный профиль активной станции подмешивается в промпт автоматически через `StationCapabilities.ForContext`.

## Правила

1. **Один источник правды — `main`.** Никаких «у меня локально новее».
2. **Перед работой** посмотрите `handoff/STATE.json`: если `turn` не ваш — не пишите код.
3. **Пакет контекста** собирается скриптом: `python tools/make_bundle.py <ID>`.
4. **Проверка обязательна:** `pwsh tools/verify.ps1`. Красное — не коммитим.
5. **Один патч — одна задача.** Попутные «улучшения» запрещены.
6. **Не трогать** `bone_mapping.json` без отдельной задачи и теста на обратимость.
7. **Ассеты DAZ** (`.duf`, морфы, dForce, купленная одежда) в репозиторий не попадают: лицензия MIT их не покрывает.
8. **Ограничения движков:** в `Scripts/*.dsa` — строго ES5 (без `let`, `const`, `=>`, шаблонных строк); в `Scripts/UnityLiveBridge.cs` команда `exec` запрещена; во всех 3D-редакторах обязателен явный `undo`.

## Команды

```powershell
dotnet build "Universal3DHub/Universal3DHub.sln" -c Release -r win-x64
dotnet test  "Universal3DHub/Universal3DHub.sln" -c Release
powershell -ExecutionPolicy Bypass -File tools\verify.ps1   # всё сразу
python tools/make_bundle.py T-108           # пакет контекста для второй стороны
python tools/apply_answer.py T-108          # применить ответ второй стороны
```

## Текущее состояние

- `handoff/ROADMAP.md` — очередь задач и оценки.
- `handoff/KNOWN-ISSUES.md` — что сейчас не проходит проверку.
- `handoff/tasks/<ID>/` — конкретная задача: `brief.md`, `files.txt`, `bundle.md`, `answer.md`.

## Чего здесь нет

ИИ **не** управляет DAZ Studio и Blender в этом репозитории: приложение делает это на машине
пользователя. Модель не «лепит» геометрию — она выбирает и параметризует детерминированные
операции. Не обещайте в коде больше, чем умеют `bpy` и DAZ Script.
```

### `Docs/skills/ue5_rigging_and_materials.md` (строки 1-120 из 89)

```markdown
# Скилл: Целевой движок Unreal Engine 5 (Риггинг, Материалы и Python Bridge)

## 1. Стандарты скелета и геометрии UE5
* **Оси и масштаб:** правая система координат, **`Z-Up`**, вперед **`+X` / `-Y`**, масштаб **`1 unit = 1 cm`**.
* **Иерархия скелета (`Ue5Mannequin` / `MetaHuman` / `InzoiBase`):**
  * Корневая кость строго **`root`** в `(0, 0, 0)`. Без родительского узла `Armature` (`armature_nodetype='NULL'`) и без концевых костей (`add_leaf_bones=False`).
  * Лимит весов на вершину: максимум **4 кости** (или до **8** для высокодетализированных персонажей UE5, если не включена совместимость с inZOI), обязательно `Normalize All`.
* **Коллизии и UV для Static Mesh:**
  * Префиксы коллизий: `UCX_<Name>` (выпуклая оболочка), `UBX_<Name>` (бокс), `USP_<Name>` (сфера), `UCP_<Name>` (капсула).
  * Второй UV-канал **`UV1`** без перекрытий для запекания света (Lightmap).

## 2. Стандарты PBR-текстур UE5
* `T_<Asset>_D.png` — Base Color / Albedo (`sRGB = True`).
* `T_<Asset>_N.png` — Normal Map в формате **DirectX** (`sRGB = False`, **обязательна инверсия зеленого канала Y** при переносе из DAZ/Blender).
* `T_<Asset>_ORM.png` — упакованная карта (`sRGB = False`): **R = AO**, **G = Roughness**, **B = Metallic**.
* `T_<Asset>_M.png` — Opacity / Mask (`sRGB = False`).

## 3. Автоматизация внутри открытого редактора UE5 (Python Editor Script Plugin, порт 17348)
* **Импорт FBX через `unreal.AssetImportTask`:**
  ```python
  import unreal

  task = unreal.AssetImportTask()
  task.filename = "D:/Workspace/Outbox/Hero_Character.fbx"
  task.destination_path = "/Game/Imported/Characters"
  task.destination_name = "SK_Hero_Character"
  task.replace_existing = True
  task.automated = True
  task.save = True

  options = unreal.FbxImportUI()
  options.import_mesh = True
  options.import_as_skeletal = True
  options.import_materials = False # Материалы собираем чисто через Material Instance
  options.import_textures = False
  options.skeletal_mesh_import_data.import_morph_targets = True
  options.skeletal_mesh_import_data.normal_import_method = unreal.FBXNormalImportMethod.FBXNIM_IMPORT_NORMALS_AND_TANGENTS
  task.options = options

  unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks([task])
  ```
* **Создание `MaterialInstanceConstant` и назначение текстур:**
  ```python
  asset_tools = unreal.AssetToolsHelpers.get_asset_tools()
  mi_factory = unreal.MaterialInstanceConstantFactoryNew()
  mi = asset_tools.create_asset("MI_Hero_Cloth", "/Game/Imported/Materials", unreal.MaterialInstanceConstant, mi_factory)
  base_mat = unreal.EditorAssetLibrary.load_asset("/Game/MasterMaterials/M_Standard_PBR")
  unreal.MaterialEditingLibrary.set_material_instance_parent(mi, base_mat)
  tex_d = unreal.EditorAssetLibrary.load_asset("/Game/Imported/Textures/T_Hero_D")
  unreal.MaterialEditingLibrary.set_material_instance_texture_parameter_value(mi, "BaseColor", tex_d)
  ```

## 4. Процедурная анимация и MorphTarget-кривые в UE5 (`solve_bio_transition`)
Для запекания плавной анимации (`AnimSequence` 30 FPS, `Z-Up` см), удержания конечностей на полу, авто-JCM `MorphTarget` кривых, физики одежды/волос и жёстких сокетов пропсов в открытом UE5 внутри `ScopedEditorTransaction` используй декларативный JSON-контракт `solve_bio_transition`:
```agent_tool
{
  "action": "solve_bio_transition",
  "archetype": "humanoid",
  "fps": 30,
  "start_frame": 0,
  "end_frame": 60,
  "easing": "ease_in_out_back",
  "calibrate_morphed_bone_lengths": true,
  "spine_follow_through": { "enabled": true, "delay_frames_per_joint": 2.5 },
  "ik_limbs": { "floor_level": 0.0, "locked_effectors": ["left_leg", "right_leg"] },
  "procedural_anatomy": {
    "tail_wave": { "enabled": false, "frequency_hz": 1.2, "amplitude_deg": 15.0, "keep_above_floor": true },
    "wing_flap": { "enabled": false, "frequency_hz": 1.5, "amplitude_deg": 35.0, "feather_phase_delay": 0.12 }
  },
  "auto_jcm_morphs": { "enabled": true, "include_clothing_meshes": true, "strength_multiplier": 1.0 },
  "procedural_physics": {
    "breathing": { "enabled": true, "rate_hz": 0.25, "amplitude": 0.8 },
    "pectorals": { "enabled": true, "stiffness": 140.0, "damping": 9.0 },
    "hair": { "enabled": true, "stiffness": 95.0, "damping": 6.5, "chain_delay": 0.08 },
    "clothing": { "enabled": true, "stiffness": 110.0, "damping": 7.5, "chain_delay": 0.1, "min_inward_angle_deg": -5.0 },
    "jewelry_pendulums": { "enabled": true, "gravity": 9.81, "damping": 0.92 }
  },
  "rigid_sockets": [
    { "prop_node": "Weapon_Right", "attach_bone": "hand_r", "maintain_initial_offset": true }
  ]
}
```

## 5. Сквозной экспорт FBX и QA-рендер в UE5 (`export_station_fbx`, `capture_qa_views`)
* `Scripts/ue5_live_bridge.py` (`:17348`, все изменения в `unreal.ScopedEditorTransaction`) поддерживает прямые действия:
  * **`export_fbx`** (в Копилоте — `{"tool":"export_station_fbx","path":"D:/Out/UE5_Asset.fbx","target":"/Game/..."}`): бездиалоговый экспорт через `unreal.AssetExportTask` + `unreal.ExporterFBX` в координатах `+Z up` (см).
  * **`capture_qa_views`** (в Копилоте — `{"tool":"capture_qa_views","focus":"проверь материалы и позу"}`): съёмка 4 ракурсов уровня (`front`, `side_r`, `back`, `top_3q`) в PNG через Slate post-tick callback с восстановлением положения камеры.
* Если редактор UE5 офлайн (и доступен `.blend`/FBX контекст) или вызван `validate_scene_qa`, `LiveBridgeService` прозрачно выполняет fallback через Blender headless (`--background`).

```

### `Docs/skills/unity_humanoid_and_urp.md` (строки 1-120 из 93)

```markdown
# Скилл: Целевой движок Unity (Humanoid Avatar, URP/HDRP и C# Editor Bridge)

## 1. Стандарты скелета и масштаба Unity
* **Оси и масштаб:** левосторонняя система координат, **`Y-Up`**, вперед **`+Z`**, масштаб **`1 unit = 1 meter`**.
  * *Критический пересчет:* при переносе из DAZ или UE5 (`1 unit = 1 cm`) масштаб модели должен быть умножен на **`0.01`** (или в `ModelImporter` выставлен `globalScale = 0.01f`).
* **Имена костей для автоматического распознавания `Unity Humanoid` (Mecanim):**
  * Обязательные: `Hips`, `Spine`, `Chest` (опционально `UpperChest`), `Neck`, `Head`.
  * Левая рука: `LeftShoulder`, `LeftUpperArm`, `LeftLowerArm`, `LeftHand` (+ пальцы `LeftThumbProximal` и т.д.).
  * Правая рука: `RightShoulder`, `RightUpperArm`, `RightLowerArm`, `RightHand`.
  * Ноги: `LeftUpperLeg`, `LeftLowerLeg`, `LeftFoot`, `LeftToes` и зеркально `Right*`.
  * Лимит весов на вершину: максимум **4 кости** (`Skin Weights = 4 Bones`).

## 2. Стандарты PBR-текстур Unity (URP / HDRP)
* `T_<Asset>_Albedo.png` — Base Map / Albedo (`sRGB = True`).
* `T_<Asset>_Normal.png` — Normal Map в формате **OpenGL** (`sRGB = False`, Texture Type = `Normal map`).
  * **ВАЖНО:** В отличие от UE5/inZOI, для Unity **НЕ НУЖНО инвертировать зеленый канал Y** — OpenGL Normal Map из DAZ и Blender подходит напрямую!
* `T_<Asset>_MaskMap.png` — упакованная карта для HDRP/URP (`sRGB = False`):
  * **R (Red):** Metallic (Металличность)
  * **G (Green):** Ambient Occlusion (AO)
  * **B (Blue):** Detail Mask (белый `255`)
  * **A (Alpha):** **Smoothness** (Гладкость = `1.0 - Roughness`, т.е. инвертированный Roughness из DAZ/Blender!)
* Для `Universal Render Pipeline/Lit` Hub дополнительно создает `T_<Asset>_MetallicSmoothness.png` (`RGB = Metallic`, `A = Smoothness`).

## 3. Автоматизация внутри открытого редактора Unity (`Assets/Editor/UnityLiveBridge.cs`, порт 17349)
* **Настройка импорта FBX как Humanoid через `ModelImporter`:**
  ```csharp
  using UnityEditor;
  using UnityEngine;

  public static class HubUnityImporter {
      public static void ConfigureCharacterFbx(string assetPath) {
          ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
          if (importer == null) return;

          importer.globalScale = 0.01f; // Перевод сантиметров DAZ/UE5 в метры Unity
          importer.useFileScale = false;
          importer.animationType = ModelImporterAnimationType.Human;
          importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
          importer.importBlendShapes = true;
          importer.importNormals = ModelImporterNormals.Import;
          importer.importTangents = ModelImporterTangents.CalculateMikk;
          importer.SaveAndReimport();
      }
  }
  ```
* **Создание URP материала и подключение карт:**
  ```csharp
  Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
  Material mat = new Material(urpLit);
  mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Imported/T_Asset_Albedo.png"));
  mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Imported/T_Asset_Normal.png"));
  mat.EnableKeyword("_NORMALMAP");
  mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Imported/T_Asset_MaskMap.png"));
  AssetDatabase.CreateAsset(mat, "Assets/Imported/M_Asset.mat");
  ```

## 4. Процедурная анимация в Unity (`solve_bio_transition`)
Для автоматического расчёта и запекания `AnimationClip` (левосторонняя `Y-Up`, масштаб `0.01f`, `Undo`), кривых `SkinnedMeshRenderer` BlendShapes (дыхание, JCM тела и одежды) и жёстких сокетов оружия/украшений в Unity вызывай `solve_bio_transition`:
```agent_tool
{
  "action": "solve_bio_transition",
  "archetype": "humanoid",
  "fps": 30,
  "start_frame": 0,
  "end_frame": 60,
  "easing": "ease_in_out_back",
  "calibrate_morphed_bone_lengths": true,
  "spine_follow_through": { "enabled": true, "delay_frames_per_joint": 2.5 },
  "ik_limbs": { "floor_level": 0.0, "locked_effectors": ["left_leg", "right_leg"] },
  "procedural_anatomy": {
    "tail_wave": { "enabled": false, "frequency_hz": 1.2, "amplitude_deg": 15.0, "keep_above_floor": true },
    "wing_flap": { "enabled": false, "frequency_hz": 1.5, "amplitude_deg": 35.0, "feather_phase_delay": 0.12 }
  },
  "auto_jcm_morphs": { "enabled": true, "include_clothing_meshes": true, "strength_multiplier": 1.0 },
  "procedural_physics": {
    "breathing": { "enabled": true, "rate_hz": 0.25, "amplitude": 0.8 },
    "pectorals": { "enabled": true, "stiffness": 140.0, "damping": 9.0 },
    "hair": { "enabled": true, "stiffness": 95.0, "damping": 6.5, "chain_delay": 0.08 },
    "clothing": { "enabled": true, "stiffness": 110.0, "damping": 7.5, "chain_delay": 0.1, "min_inward_angle_deg": -5.0 },
    "jewelry_pendulums": { "enabled": true, "gravity": 9.81, "damping": 0.92 }
  },
  "rigid_sockets": [
    { "prop_node": "Weapon_Right", "attach_bone": "RightHand", "maintain_initial_offset": true }
  ]
}
```

## 5. QA-валидация, экспорт и отсутствие `exec` в Unity (`validate_unity_asset`, `export_station_fbx`, `capture_qa_views`)
* **Строго без `exec`:** в `Scripts/UnityLiveBridge.cs` (`:17349`) намеренно нет произвольного выполнения кода (`StationCapabilities.Unity.SupportsExec == false`). Используй только структурированные `agent_tool` и `unity_action` (все правки сцены пишутся через `Undo`).
* **`validate_unity_asset`** (`{"tool":"validate_unity_asset","assetPath":"Assets/Imported/Character.fbx","target":"Hero"}`): проверяет `SkinnedMeshRenderer` (число весов/костей), валидность `Humanoid Avatar`, отсутствие `Missing Scripts` и сломанных/розовых шейдеров (`Hidden/InternalErrorShader` / отсутствующий материал).
* **`capture_qa_views`** (`{"tool":"capture_qa_views","focus":"проверь URP материалы и позу"}`): снимает 4 ракурса сцены (`front`, `side_r`, `back`, `top_3q`) через временную скрытую `Camera` → `RenderTexture` → PNG (левосторонний `+Y up`) с гарантированным `DestroyImmediate` в `finally`.
* **`export_station_fbx`** (`{"tool":"export_station_fbx","path":"D:/Out/Unity_Export.fbx","target":"Hero"}`): экспортирует FBX через reflection `UnityEditor.Formats.Fbx.Exporter`; если пакет `com.unity.formats.fbx` не установлен или Unity офлайн, `LiveBridgeService` автоматически переходит на fallback в Blender headless (`export_unity_fbx`).

```

### `Docs/skills/modkit_qa_and_textures.md` (строки 1-60 из 25)

```markdown
# Скилл: Аудит inZOI ModKit (UE5) и PBR-текстуры

## 1. Чек-лист перед импортом в inZOI ModKit
* **Геометрия и трансформации:** `1 unit = 1 cm`, `Z-Up`, Scale `(1,1,1)`, группы сглаживания (Smoothing Groups), вывернутые наружу нормали.
* **Скелет и веса:** корень `root` в `(0,0,0)`, без прослойки `Armature`, без Leaf Bones, максимум **4 влияния на вершину**, `UnmappedBones` пустой.
* **Статика (`StaticProp`):** обязателен второй UV-канал `UV1` без перекрытий в `[0..1]`, коллизии `UCX_<MeshName>`.
* **Бюджеты:** декор `500–3k tris`, мебель `2k–15k tris`, одежда/волосы `8k–25k tris` (DAZ > 50k прогонять через Decimate).

## 2. Материалы и текстуры PBR (UE5)
* Слоты материалов: только латиница без пробелов (например `MI_Jacket_Fabric`, `MI_Metal`), оптимально 1–5 слотов.
* Имена файлов текстур (PNG/TGA, разрешение 512 / 1024 / 2048 / 4096):
  * `T_<Asset>_D.png` — BaseColor / Diffuse (sRGB ON)
  * `T_<Asset>_N.png` — Normal Map **DirectX** (инверсия G-канала при переносе из OpenGL/DAZ/Blender)
  * `T_<Asset>_ORM.png` — `R=AO`, `G=Roughness`, `B=Metallic` (sRGB OFF)
  * `T_<Asset>_M.png` — Opacity / Mask для кружев и волос

## 3. Действия агента ModKit (`prepare_modkit_package`, `modkit_qa_report.json` и fallback)
* Сначала вызывай `inspect_scene` (аудит `manifest.json`, FBX, `UnmappedBones`, `MaterialSlots`, текстур и папки ModKit).
* Если не хватает `_D`/`_N`/`_ORM` — вызывай `convert_textures_ue5`.
* Для финальной сборки вызывай `prepare_modkit_package` (`PrepareModKitPackageAsync` в `ModKitAdapter.cs`):
  * при доступности Blender headless прогоняет `cleanup_bone_suffixes`, `limit_weights_and_normalize` (`<= 4` + `Normalize All`), `ensure_uv1_lightmap` (`UV1`) и `export_modkit_fbx`;
  * проверяет целевой скелет `InzoiBase`, наличие корневой кости `root` в `(0, 0, 0)` без прослойки `Armature`, `UV1`, коллизии `UCX_<MeshName>` (для `StaticProp`), латиницу без пробелов и `<= 5` слотов материалов;
  * конвертирует/проверяет текстуры `_D`, DirectX `_N` (Y-инверсия), `_ORM`, `_M` (POT `512..4096`) и сохраняет **`modkit_qa_report.json`** в папку пакета ModKit (и в `Outbox/Job_<JobId>/`).
* Для `inZOI ModKit` команды `exec` нет; вызовы `capture_qa_views`, `export_station_fbx` и `validate_scene_qa` выполняются прозрачно через Blender headless fallback. При критических ошибках костей/UV/весов предложи пользователю эстафету возврата в Blender или 3ds Max через `request_hub_handoff`.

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