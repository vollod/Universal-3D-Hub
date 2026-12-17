# Пакет задачи T-106

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-106",
  "turn": "agent",
  "base": "0f1f980",
  "round": 6,
  "bounces": 0,
  "updated": "2026-12-17T13:07:00-08:00",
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
      "status": "awaiting_windows_verify",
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
  "comment": "T-105 verified PASS on Windows (250/250 tests). T-106 implemented in Services/Nodes/ModKitAdapter.cs (PrepareModKitPackageAsync + ModKitQaReport/modkit_qa_report.json covering InzoiBase root/origin, <=4 weights + Normalize All, UV1, UCX_ collisions, _D/DirectX _N/_ORM conversion & POT check) with clean patch handoff/tasks/T-106/diff.patch against 0f1f980; awaiting Windows verify.ps1."
}
```


## Задача

# T-106 — C# Конвейер `prepare_modkit_package` и `modkit_qa_report.json`

- **Статус:** `awaiting_windows_verify`
- **База:** `0f1f980`
- **Целевой файл:** `Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs`
- **Патч относительно `0f1f980`:** `handoff/tasks/T-106/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-106/diff.patch`)

## Цель
Добавить в `Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs`:
1. **`PrepareModKitPackageAsync`** (`prepare_modkit_package`) по `Docs/modkit_rules.md`:
   - при доступности Blender headless (`LiveBridgeService.IsBlenderHeadlessAvailable`) прогон: `cleanup_bone_suffixes`, `limit_weights_and_normalize` (`<= 4` + `Normalize All`), `ensure_uv1_lightmap` (`UV1`) и `export_modkit_fbx` в `ModKitProjectsDir/<CleanAsset>/<CleanAsset>.fbx`;
   - аудит FBX и контекста сцены: целевой скелет `InzoiBase`, наличие корневой кости `root` и её координат `(0,0,0)`, отсутствие обёртки `Armature`, проверка `UV1`, поиск коллизий `UCX_<MeshName>` (обязательных для `AssetType.StaticProp` при `RequireUcxCollisionForStaticProp`), проверка имён и числа слотов материалов (`<= 5`, латиница без пробелов);
   - автоматическая конвертация и аудит PBR-текстур через `TexturePipelineService.ProcessForModKit` (`_D`, DirectX `_N` с Y-инверсией, `_ORM`, `_M`) и проверка степеней двойки `512..4096`;
   - сохранение структурированного **`modkit_qa_report.json`** в папку пакета ModKit (и дублирование в `Outbox/Job_<JobId>/`).
2. Сохранение обратной совместимости `ImportFromWorkspaceAsync` через вызов `PrepareModKitPackageAsync`.

## Критерии приёмки
1. `dotnet build Universal3DHub/Universal3DHub.sln -c Release` и `dotnet test Universal3DHub/Universal3DHub.sln -c Release` завершаются без ошибок.
2. `pwsh tools/verify.ps1` возвращает `STATUS: PASS`.



## Исходники


### `Docs/modkit_rules.md` (строки 1-65 из 64)

```markdown
# Технические требования и правила импорта inZOI ModKit (Unreal Engine 5)
Этот документ описывает жесткие ограничения движка inZOI ModKit, которым должны соответствовать все выходные FBX-файлы и текстуры после прохождения конвейера конвертации.

---

## 1. Система координат, масштаб и формат FBX
* **Формат файла:** FBX 2018–2020 (Binary).
* **Единицы измерения:** Сантиметры (`1 unit = 1 cm`). Средний рост персонажа Zoi составляет около `165–175` единиц.
* **Оси координат:**
  * Вверх (Up Axis): `+Z`
  * Вперед (Forward Axis): `+X` (персонаж должен смотреть лицом вдоль оси `+X` или `-Y` в зависимости от пресета плагина — сверить с `inzoi_skeleton_spec.json`).
* **Трансформации (Transforms):** Перед экспортом для всех мешей и арматуры должны быть применены `Location (0,0,0)`, `Rotation (0,0,0)` и `Scale (1,1,1)`.

---

## 2. Требования к скелету (Skeletal Mesh — одежда, волосы, персонажи)
* **Иерархия корня (Root Bone):**
  * Главная корневая кость скелета обязана называться **`root`** и находиться строго в координатах `(0, 0, 0)`.
  * **ЗАПРЕЩЕНО:** Наличие промежуточной родительской кости `Armature` над `root` (в Blender экспортировать с `armature_nodetype='NULL'`).
  * **ЗАПРЕЩЕНО:** Наличие концевых пустых костей (Leaf / End bones, в Blender ставить `add_leaf_bones=False`).
* **Совместимость со скелетом Zoi:**
  * Одежда и прически должны быть привязаны к эталонному скелету из `inzoi_skeleton_spec.json`.
  * Все лишние кости DAZ (например, вспомогательные `Twist` или лицевые кости, отсутствующие в скелете Zoi) должны быть удалены, а их веса (Vertex Weights) перенесены на ближайшую родительскую кость.
* **Лимит влияний на вершину (Bone Influences):**
  * Максимум **4 кости** на одну вершину меша (стандарт игрового скиннинга UE5; лишние слабые веса нужно обрезать и нормализовать `Normalize All`).

---

## 3. Требования к геометрии, UV и коллизиям
* **Сглаживание и нормали:**
  * Обязательно наличие групп сглаживания (Smoothing Groups) и тангентов (`Tangents / Binormals`), иначе ModKit выдаст предупреждение *No smoothing group information was found*.
  * Все нормали граней должны быть вывернуты наружу (Recalculate Outside).
* **UV-развертка (UV Channels):**
  * **UV0 (Map 0):** Основная текстурная развертка (допускается выход за пределы 0–1 для тайловых текстур ткани).
  * **UV1 (Map 1 — обязательно для Static Mesh):** Развертка для карт освещения (Lightmap UV) без перекрытий (non-overlapping) строго в пределах квадрата `[0..1]`.
* **Коллизии для статичных объектов (Мебель, пропсы):**
  * Если объект должен иметь физическую коллизию в игре, рядом с основным мешем (`MeshName`) в том же FBX создается упрощенный замкнутый выпуклый меш с префиксом **`UCX_MeshName`** (или `UCX_MeshName_01`, `UCX_MeshName_02` для составных форм).
* **Рекомендуемые бюджеты полигонов (треугольников):**
  * Мелкий декор / аксессуары: `500 – 3 000 tris`
  * Мебель / пропсы: `2 000 – 15 000 tris`
  * Одежда / обувь / прически: `8 000 – 25 000 tris` (тяжелые модели DAZ > 50 000 tris необходимо прогонять через `Decimate` перед экспортом).

---

## 4. Правила именования и упаковки текстур (PBR Pipeline)
inZOI ModKit использует стандартный PBR-пайплайн Unreal Engine 5 (Metallic/Roughness).

* **Формат файлов:** `.png` (8-bit или 16-bit для карт нормалей) или `.tga`. Разрешение строго кратно степени двойки: `512x512`, `1024x1024`, `2048x2048` (максимум `4096x4096` для крупных объектов).
* **Стандартные префиксы и суффиксы имен:**
  * `T_<AssetName>_D.png` — Base Color / Albedo / Diffuse (sRGB = ON).
  * `T_<AssetName>_N.png` — Normal Map в формате **DirectX** (sRGB = OFF). *Примечание: DAZ и Blender часто используют OpenGL Normal Map — при конвертации необходимо инвертировать зеленый канал (Green Channel / Y)!*
  * `T_<AssetName>_ORM.png` — Упакованная карта каналов (sRGB = OFF):
    * **R (Red):** Ambient Occlusion (AO)
    * **G (Green):** Roughness (Шероховатость)
    * **B (Blue):** Metallic (Металличность)
  * `T_<AssetName>_M.png` или `_O.png` — Mask / Opacity (прозрачность для кружев, волос, стекла).
* **Слоты материалов:** Имена слотов материалов в FBX должны быть чистыми, на латинице, без пробелов и спецсимволов (например, `MI_Jacket_Fabric`, `MI_Jacket_Metal`), количество слотов — не более 3–5 на один ассет (лишние дубликаты объединять).

---

## 5. Требования к анимациям и позам (Animation FBX)
* **Частота кадров (FPS):** `30 fps` (стандарт для игровых анимаций; при переносе из DAZ 60 fps выполняется ресемплинг).
* **Структура файла:** Анимационный FBX должен содержать **только скелет (`root` и дочерние кости)** с запеченными ключами на каждом кадре (Baked Keys), без мешей одежды или тела.
* **Исходная поза (Bind Pose / Reference Pose):** Первый кадр или базовая поза скелета должна точно совпадать с A-позой / T-позой эталонного скелета `inzoi_skeleton_spec.json`, иначе при ретаргетинге в ModKit возникнет смещение суставов.
```

### `Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs` (строки 1-715 из 713)

```csharp
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;

namespace Universal3DHub.Services.Nodes;

public sealed record ModKitPrepareOptions(
    bool ConvertTextures = true,
    bool RunBlenderHeadlessPass = true,
    bool RequireUcxCollisionForStaticProp = true,
    bool RequireUv1 = true,
    bool FailOnErrors = false,
    IReadOnlyList<string>? KnownSceneObjects = null,
    bool? KnownHasUv1 = null,
    bool? KnownWeightsNormalized = null,
    int? KnownMaxBoneInfluences = null,
    double[]? KnownRootPosition = null);

public sealed record ModKitQaIssue(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("severity")] string Severity,
    [property: JsonPropertyName("category")] string Category,
    [property: JsonPropertyName("detail")] string Detail);

public sealed record ModKitQaChecks(
    [property: JsonPropertyName("skeletonTarget")] string SkeletonTarget,
    [property: JsonPropertyName("hasRootBone")] bool HasRootBone,
    [property: JsonPropertyName("rootAtOrigin")] bool RootAtOrigin,
    [property: JsonPropertyName("maxBoneInfluences")] int MaxBoneInfluences,
    [property: JsonPropertyName("weightsNormalized")] bool WeightsNormalized,
    [property: JsonPropertyName("unmappedBoneCount")] int UnmappedBoneCount,
    [property: JsonPropertyName("hasUv1")] bool HasUv1,
    [property: JsonPropertyName("hasUcxCollision")] bool HasUcxCollision,
    [property: JsonPropertyName("ucxMeshNames")] IReadOnlyList<string> UcxMeshNames,
    [property: JsonPropertyName("hasDiffuseD")] bool HasDiffuseD,
    [property: JsonPropertyName("hasDirectXNormalN")] bool HasDirectXNormalN,
    [property: JsonPropertyName("hasOrm")] bool HasOrm,
    [property: JsonPropertyName("hasMaskM")] bool HasMaskM,
    [property: JsonPropertyName("normalFormat")] string NormalFormat,
    [property: JsonPropertyName("directXNormalsVerified")] bool DirectXNormalsVerified,
    [property: JsonPropertyName("convertedDiffuseCount")] int ConvertedDiffuseCount,
    [property: JsonPropertyName("convertedNormalCount")] int ConvertedNormalCount,
    [property: JsonPropertyName("packedOrmCount")] int PackedOrmCount,
    [property: JsonPropertyName("nonPowerOfTwoTextures")] IReadOnlyList<string> NonPowerOfTwoTextures,
    [property: JsonPropertyName("materialSlotCount")] int MaterialSlotCount,
    [property: JsonPropertyName("invalidMaterialSlots")] IReadOnlyList<string> InvalidMaterialSlots,
    [property: JsonPropertyName("usedBlenderHeadless")] bool UsedBlenderHeadless);

public sealed record ModKitQaReport(
    [property: JsonPropertyName("assetName")] string AssetName,
    [property: JsonPropertyName("cleanAssetName")] string CleanAssetName,
    [property: JsonPropertyName("assetType")] string AssetType,
    [property: JsonPropertyName("generatedUtc")] string GeneratedUtc,
    [property: JsonPropertyName("packageDir")] string PackageDir,
    [property: JsonPropertyName("stagedFbxPath")] string StagedFbxPath,
    [property: JsonPropertyName("texturesDir")] string TexturesDir,
    [property: JsonPropertyName("reportPath")] string ReportPath,
    [property: JsonPropertyName("passed")] bool Passed,
    [property: JsonPropertyName("errorCount")] int ErrorCount,
    [property: JsonPropertyName("warningCount")] int WarningCount,
    [property: JsonPropertyName("checks")] ModKitQaChecks Checks,
    [property: JsonPropertyName("copiedTextures")] IReadOnlyList<string> CopiedTextures,
    [property: JsonPropertyName("issues")] IReadOnlyList<ModKitQaIssue> Issues,
    [property: JsonPropertyName("summary")] string Summary);

public sealed record ModKitPackageResult(
    bool Ok,
    string Summary,
    string Error,
    string PackageDir,
    string StagedFbxPath,
    string TexturesDir,
    string ReportPath,
    ModKitQaReport? Report,
    string? ReportJson = null);

public sealed partial class ModKitAdapter : IBidirectionalNode
{
    private static readonly JsonSerializerOptions ReportJsonOptions = new()
    {
        WriteIndented = true
    };

    private static readonly HashSet<int> AllowedPotSizes = [512, 1024, 2048, 4096];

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

    public async Task<NodeExecutionResult> ImportFromWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        var packageResult = await PrepareModKitPackageAsync(
            context,
            new ModKitPrepareOptions(
                ConvertTextures: context.Settings.AutoConvertTexturesToUe5Pbr && context.Manifest.Direction != TransferDirection.ToDaz,
                RunBlenderHeadlessPass: false,
                RequireUcxCollisionForStaticProp: true,
                RequireUv1: true,
                FailOnErrors: false),
            liveBridgeService: null,
            ct: ct).ConfigureAwait(false);

        if (!packageResult.Ok)
        {
            context.ReportCliError(packageResult.Error);
            return new NodeExecutionResult(false, false, packageResult.Error, packageResult.Error);
        }

        if (mode == StepExecutionMode.Manual)
        {
            Process.Start(new ProcessStartInfo("explorer.exe", ProcessRunnerService.QuoteArgument(packageResult.PackageDir))
            {
                UseShellExecute = true
            });

            return new NodeExecutionResult(
                true,
                RequiresManualPause: true,
                Message: $"Файлы размещены в {packageResult.PackageDir}. Импортируйте в inZOI ModKit и нажмите «Продолжить».");
        }

        return new NodeExecutionResult(true, false, $"Успешно подготовлено для inZOI ModKit: {packageResult.StagedFbxPath} (QA: {Path.GetFileName(packageResult.ReportPath)})");
    }

    /// <summary>
    /// Полный конвейер подготовки и QA-аудита пакета под inZOI ModKit (prepare_modkit_package):
    /// проверка/подготовка костей InzoiBase, ограничение весов <= 4 + Normalize All,
    /// проверка root в (0,0,0), UV1 (Lightmap), UCX_ коллизий для StaticProp,
    /// конвертация и аудит PBR-текстур (_D, DirectX _N, _ORM, _M) и запись modkit_qa_report.json.
    /// </summary>
    public async Task<ModKitPackageResult> PrepareModKitPackageAsync(
        JobContext context,
        ModKitPrepareOptions? options = null,
        LiveBridgeService? liveBridgeService = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ct.ThrowIfCancellationRequested();
        options ??= new ModKitPrepareOptions();

        var fbxPath = context.Manifest.FbxFilePath;
        if (string.IsNullOrWhiteSpace(fbxPath) || !File.Exists(fbxPath))
        {
            var err = $"Итоговый FBX не найден для подготовки пакета ModKit: {fbxPath}";
            return new ModKitPackageResult(false, string.Empty, err, string.Empty, string.Empty, string.Empty, string.Empty, null);
        }

        var assetFolder = SanitizeName(context.Manifest.AssetName);
        var targetProjectDir = Path.Combine(context.Settings.ModKitProjectsDir, assetFolder);
        var targetTexturesDir = Path.Combine(targetProjectDir, "Textures");
        Directory.CreateDirectory(targetProjectDir);
        Directory.CreateDirectory(targetTexturesDir);

        var destFbx = Path.Combine(targetProjectDir, $"{assetFolder}.fbx");
        var reportPath = Path.Combine(targetProjectDir, "modkit_qa_report.json");

        var issues = new List<ModKitQaIssue>();
        void AddIssue(string code, string severity, string category, string detail)
        {
            issues.Add(new ModKitQaIssue(code, severity, category, detail));
            context.Log($"[ModKit QA/{severity.ToUpperInvariant()}] ({code}) {detail}");
        }

        // 1. Опциональный Blender headless проход: очистка суффиксов костей, <= 4 веса + Normalize All, UV1, экспорт ModKit FBX
        var usedBlenderHeadless = false;
        var weightsNormalized = options.KnownWeightsNormalized ?? true;
        var maxBoneLimit = Math.Clamp(
            options.KnownMaxBoneInfluences ?? context.Settings.MaxBoneInfluencesPerVertex,
            1,
            32);

        if (options.RunBlenderHeadlessPass
            && liveBridgeService is not null
            && LiveBridgeService.IsBlenderHeadlessAvailable(context.Settings))
        {
            var headlessCtx = new BlenderHeadlessContext(SeedFbxPath: fbxPath);

            var cleanSuffixRes = await liveBridgeService.ExecuteBlenderStructuredActionAsync(
                new Dictionary<string, object?> { ["action"] = "cleanup_bone_suffixes" },
                context.Settings,
                ct,
                timeoutMs: 45000,
                headlessContext: headlessCtx).ConfigureAwait(false);
            if (cleanSuffixRes.Ok)
            {
                usedBlenderHeadless = true;
                context.Log($"[ModKit/Blender] {cleanSuffixRes.Output}");
            }

            var targetLimit = Math.Clamp(context.Settings.MaxBoneInfluencesPerVertex, 1, 4);
            var weightRes = await liveBridgeService.ExecuteBlenderStructuredActionAsync(
                new Dictionary<string, object?>
                {
                    ["action"] = "limit_weights_and_normalize",
                    ["limit"] = targetLimit
                },
                context.Settings,
                ct,
                timeoutMs: 60000,
                headlessContext: headlessCtx).ConfigureAwait(false);
            if (weightRes.Ok)
            {
                usedBlenderHeadless = true;
                weightsNormalized = true;
                maxBoneLimit = targetLimit;
                context.Log($"[ModKit/Blender] {weightRes.Output}");
            }
            else
            {
                AddIssue("blender_weight_normalize_failed", "warning", "skinning", weightRes.Error);
            }

            if (options.RequireUv1 || context.Manifest.AssetType == AssetType.StaticProp)
            {
                var uv1Res = await liveBridgeService.ExecuteBlenderStructuredActionAsync(
                    new Dictionary<string, object?> { ["action"] = "ensure_uv1_lightmap" },
                    context.Settings,
                    ct,
                    timeoutMs: 60000,
                    headlessContext: headlessCtx).ConfigureAwait(false);
                if (uv1Res.Ok)
                {
                    usedBlenderHeadless = true;
                    context.Log($"[ModKit/Blender] {uv1Res.Output}");
                }
            }

            var exportRes = await liveBridgeService.ExecuteBlenderStructuredActionAsync(
                new Dictionary<string, object?>
                {
                    ["action"] = "export_modkit_fbx",
                    ["path"] = destFbx,
                    ["bakeAnim"] = context.Manifest.AssetType == AssetType.Animation
                },
                context.Settings,
                ct,
                timeoutMs: 120000,
                headlessContext: headlessCtx).ConfigureAwait(false);
            if (exportRes.Ok && File.Exists(destFbx))
            {
                usedBlenderHeadless = true;
                context.Log($"[ModKit/Blender] Экспортирован чистый ModKit FBX: {destFbx}");
            }
            else
            {
                File.Copy(fbxPath, destFbx, overwrite: true);
            }
        }
        else
        {
            File.Copy(fbxPath, destFbx, overwrite: true);
        }

        // 2. Конвертация и аудит текстур (_D, DirectX _N, _ORM, _M)
        var convertedDiffuseCount = 0;
        var convertedNormalCount = 0;
        var packedOrmCount = 0;

        if (options.ConvertTextures && context.Manifest.Direction != TransferDirection.ToDaz)
        {
            try
            {
                var texturePipeline = new TexturePipelineService();
                var texSummary = texturePipeline.ProcessForModKit(context);
                convertedDiffuseCount = texSummary.ConvertedDiffuseCount;
                convertedNormalCount = texSummary.ConvertedNormalCount;
                packedOrmCount = texSummary.PackedOrmCount;
                context.Log($"[TexturePipeline] Итог: D={texSummary.ConvertedDiffuseCount}, N={texSummary.ConvertedNormalCount}, ORM={texSummary.PackedOrmCount}, M={texSummary.ConvertedMaskCount}.");
            }
            catch (Exception ex)
            {
                AddIssue("texture_pipeline_error", "warning", "textures", $"Ошибка конвертации текстур: {ex.Message}");
            }
        }

        var copiedTextures = new List<string>();
        if (!string.IsNullOrWhiteSpace(context.Manifest.TexturesDir) && Directory.Exists(context.Manifest.TexturesDir))
        {
            foreach (var texFile in Directory.GetFiles(context.Manifest.TexturesDir, "*.*", SearchOption.TopDirectoryOnly))
            {
                var ext = Path.GetExtension(texFile).ToLowerInvariant();
                if (ext is not (".png" or ".tga")) continue;
                var fileName = Path.GetFileName(texFile);
                var destTex = Path.Combine(targetTexturesDir, fileName);
                File.Copy(texFile, destTex, overwrite: true);
                copiedTextures.Add(fileName);
            }
        }

        var stagedTexturePaths = Directory.GetFiles(targetTexturesDir, "*.*", SearchOption.TopDirectoryOnly)
            .Where(f => Path.GetExtension(f).Equals(".png", StringComparison.OrdinalIgnoreCase)
                || Path.GetExtension(f).Equals(".tga", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var hasDiffuseD = stagedTexturePaths.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_D", StringComparison.OrdinalIgnoreCase));
        var hasNormalN = stagedTexturePaths.Any(t =>
        {
            var stem = Path.GetFileNameWithoutExtension(t);
            return stem.EndsWith("_N", StringComparison.OrdinalIgnoreCase)
                || stem.EndsWith("_N_DX", StringComparison.OrdinalIgnoreCase);
        });
        var hasOrm = stagedTexturePaths.Any(t => Path.GetFileNameWithoutExtension(t).EndsWith("_ORM", StringComparison.OrdinalIgnoreCase));
        var hasMaskM = stagedTexturePaths.Any(t =>
        {
            var stem = Path.GetFileNameWithoutExtension(t);
            return stem.EndsWith("_M", StringComparison.OrdinalIgnoreCase)
                || stem.EndsWith("_O", StringComparison.OrdinalIgnoreCase);
        });

        var hasUnconvertedOpenGlNormal = stagedTexturePaths.Any(t =>
        {
            var stem = Path.GetFileNameWithoutExtension(t).ToLowerInvariant();
            var looksLikeNormal = stem.Contains("normal") || stem.EndsWith("_nrm") || stem.EndsWith("_norm");
            var alreadyDirectX = stem.EndsWith("_n") || stem.Contains("directx") || stem.EndsWith("_dx") || stem.Contains("_n_dx");
            return looksLikeNormal && !alreadyDirectX;
        });

        var directXNormalsVerified = hasNormalN && (convertedNormalCount > 0 || !hasUnconvertedOpenGlNormal);
        var normalFormat = directXNormalsVerified ? "DirectX" : (hasUnconvertedOpenGlNormal ? "OpenGL (не инвертирован Y)" : "Missing");

        var nonPotTextures = new List<string>();
        foreach (var texPath in stagedTexturePaths)
        {
            if (TryReadTextureDimensions(texPath, out var w, out var h))
            {
                if (!AllowedPotSizes.Contains(w) || !AllowedPotSizes.Contains(h))
                {
                    nonPotTextures.Add($"{Path.GetFileName(texPath)}({w}x{h})");
                }
            }
        }

        if (stagedTexturePaths.Count == 0)
        {
            AddIssue("missing_textures", "warning", "textures", "Папка текстур пуста или не содержит .png/.tga файлов.");
        }
        else
        {
            if (!hasDiffuseD)
                AddIssue("missing_diffuse_d", "warning", "textures", "Отсутствует BaseColor карта с суффиксом _D.");
            if (!hasNormalN)
                AddIssue(
                    hasUnconvertedOpenGlNormal ? "normal_not_directx" : "missing_directx_normal_n",
                    hasUnconvertedOpenGlNormal ? "error" : "warning",
                    "textures",
                    hasUnconvertedOpenGlNormal
                        ? "Обнаружена карта нормалей без конвертации в DirectX _N (требуется Y-invert зелёного канала)."
                        : "Отсутствует DirectX Normal Map с суффиксом _N.");
            if (!hasOrm)
                AddIssue("missing_orm", "warning", "textures", "Отсутствует упакованная карта _ORM (R=AO, G=Roughness, B=Metallic).");
            if (nonPotTextures.Count > 0)
                AddIssue("non_pot_textures", "warning", "textures", $"Текстуры не соответствуют степени двойки 512..4096: {string.Join(", ", nonPotTextures)}");
        }

        // 3. Проверка скелета InzoiBase, root в (0,0,0), <=4 веса, UV1 и коллизий UCX_
        var fbxInspection = InspectFbxContent(destFbx);
        var sceneObjects = new HashSet<string>(fbxInspection.ObjectAndBoneTokens, StringComparer.OrdinalIgnoreCase);
        if (options.KnownSceneObjects is not null)
        {
            foreach (var obj in options.KnownSceneObjects.Where(s => !string.IsNullOrWhiteSpace(s)))
            {
                sceneObjects.Add(obj.Trim());
            }
        }

        var isSkeletal = context.Manifest.AssetType is AssetType.Character or AssetType.Clothing or AssetType.Hair or AssetType.Animation;
        if (isSkeletal && context.Manifest.TargetSkeleton != SkeletonType.InzoiBase)
        {
            AddIssue("invalid_target_skeleton", "warning", "skeleton", $"Для inZOI ModKit ожидается TargetSkeleton=InzoiBase (текущее значение: {context.Manifest.TargetSkeleton}).");
        }

        if (maxBoneLimit > 4)
        {
            AddIssue("bone_influences_exceed_4", "error", "skinning", $"Превышен лимит весов вершин UE5/ModKit: {maxBoneLimit} > 4 (необходимо <= 4 + Normalize All).");
        }
        if (!weightsNormalized)
        {
            AddIssue("weights_not_normalized", "warning", "skinning", "Веса вершин не подтверждены как нормализованные (Normalize All).");
        }

        if (context.Manifest.UnmappedBones.Count > 0)
        {
            AddIssue("unmapped_bones", "error", "skeleton", $"Немаппированные кости ({context.Manifest.UnmappedBones.Count}): {string.Join(", ", context.Manifest.UnmappedBones.Take(15))}");
        }

        var hasRootBone = fbxInspection.HasRootBone || sceneObjects.Contains("root");
        if (isSkeletal && !hasRootBone && fbxInspection.LooksInspectable)
        {
            AddIssue("missing_root_bone", "error", "skeleton", "В скелете FBX не найдена корневая кость 'root' для InzoiBase.");
        }

        if (fbxInspection.HasArmatureWrapper)
        {
            AddIssue("armature_wrapper_detected", "warning", "skeleton", "Обнаружен узел 'Armature' — при экспорте из Blender должен использоваться armature_nodetype='NULL'.");
        }

        var rootAtOrigin = EvaluateRootAtOrigin(options.KnownRootPosition, fbxInspection.RootTranslation);
        if (!rootAtOrigin)
        {
            AddIssue("root_not_at_origin", "error", "skeleton", "Корневая кость/объект 'root' не находится в координатах (0, 0, 0).");
        }

        var hasUv1 = options.KnownHasUv1 ?? (fbxInspection.HasUv1 || usedBlenderHeadless);
        if (options.RequireUv1 && context.Manifest.AssetType == AssetType.StaticProp && !hasUv1)
        {
            AddIssue("missing_uv1_lightmap", "error", "geometry", "Для StaticProp в inZOI ModKit/UE5 обязателен канал UV1 (Lightmap UV).");
        }

        var ucxMeshes = sceneObjects
            .Where(name => name.StartsWith("UCX_", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToList();
        var hasUcxCollision = ucxMeshes.Count > 0;
        if (options.RequireUcxCollisionForStaticProp
            && context.Manifest.AssetType == AssetType.StaticProp
            && !hasUcxCollision)
        {
            AddIssue("missing_ucx_collision", "error", "collision", "Для StaticProp отсутствует меш коллизии с префиксом UCX_<MeshName>.");
        }
        foreach (var ucx in ucxMeshes)
        {
            if (!ValidUcxRegex().IsMatch(ucx))
            {
                AddIssue("invalid_ucx_name", "warning", "collision", $"Некорректное имя меша коллизии '{ucx}' (ожидается латиница/цифры/_ в формате UCX_<MeshName>).");
            }
        }

        // 4. Слоты материалов
        var materialSlots = context.Manifest.MaterialSlots ?? [];
        var invalidSlots = materialSlots.Where(s => !ValidMaterialSlotRegex().IsMatch(s)).ToList();
        if (invalidSlots.Count > 0)
        {
            AddIssue("invalid_material_slots", "error", "materials", $"Некорректные слоты материалов (пробелы/не-латиница): {string.Join(", ", invalidSlots)}");
        }
        if (materialSlots.Count > 5)
        {
            AddIssue("too_many_material_slots", "warning", "materials", $"Рекомендуется не более 5 слотов материалов на ассет (сейчас {materialSlots.Count}).");
        }

        var errorCount = issues.Count(i => i.Severity.Equals("error", StringComparison.OrdinalIgnoreCase));
        var warningCount = issues.Count(i => i.Severity.Equals("warning", StringComparison.OrdinalIgnoreCase));
        var passed = errorCount == 0;

        var checks = new ModKitQaChecks(
            SkeletonTarget: context.Manifest.TargetSkeleton.ToString(),
            HasRootBone: hasRootBone,
            RootAtOrigin: rootAtOrigin,
            MaxBoneInfluences: maxBoneLimit,
            WeightsNormalized: weightsNormalized,
            UnmappedBoneCount: context.Manifest.UnmappedBones.Count,
            HasUv1: hasUv1,
            HasUcxCollision: hasUcxCollision,
            UcxMeshNames: ucxMeshes,
            HasDiffuseD: hasDiffuseD,
            HasDirectXNormalN: hasNormalN,
            HasOrm: hasOrm,
            HasMaskM: hasMaskM,
            NormalFormat: normalFormat,
            DirectXNormalsVerified: directXNormalsVerified,
            ConvertedDiffuseCount: convertedDiffuseCount,
            ConvertedNormalCount: convertedNormalCount,
            PackedOrmCount: packedOrmCount,
            NonPowerOfTwoTextures: nonPotTextures,
            MaterialSlotCount: materialSlots.Count,
            InvalidMaterialSlots: invalidSlots,
            UsedBlenderHeadless: usedBlenderHeadless);

        var summary = passed
            ? $"inZOI ModKit пакет готов [{assetFolder}]: FBX={Path.GetFileName(destFbx)}, DirectX _N={hasNormalN}, _ORM={hasOrm}, UCX={ucxMeshes.Count}, ошибок=0 (предупреждений={warningCount})."
            : $"inZOI ModKit QA [{assetFolder}]: найдено ошибок={errorCount}, предупреждений={warningCount}.";

        var report = new ModKitQaReport(
            AssetName: context.Manifest.AssetName,
            CleanAssetName: assetFolder,
            AssetType: context.Manifest.AssetType.ToString(),
            GeneratedUtc: DateTime.UtcNow.ToString("O"),
            PackageDir: targetProjectDir,
            StagedFbxPath: destFbx,
            TexturesDir: targetTexturesDir,
            ReportPath: reportPath,
            Passed: passed,
            ErrorCount: errorCount,
            WarningCount: warningCount,
            Checks: checks,
            CopiedTextures: copiedTextures,
            Issues: issues,
            Summary: summary);

        var reportJson = JsonSerializer.Serialize(report, ReportJsonOptions);
        await File.WriteAllTextAsync(reportPath, reportJson, Encoding.UTF8, ct).ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(context.Manifest.JobId))
        {
            var outboxDir = Path.Combine(context.Settings.OutboxDir, $"Job_{context.Manifest.JobId}");
            Directory.CreateDirectory(outboxDir);
            File.Copy(destFbx, Path.Combine(outboxDir, $"{assetFolder}.fbx"), overwrite: true);
            await File.WriteAllTextAsync(Path.Combine(outboxDir, "modkit_qa_report.json"), reportJson, Encoding.UTF8, ct).ConfigureAwait(false);
        }

        context.Log($"[ModKit] Пакет подготовлен в {targetProjectDir} | QA-отчёт сохранён: {reportPath}");

        var ok = !options.FailOnErrors || passed;
        var errorMsg = ok ? string.Empty : summary;
        return new ModKitPackageResult(
            ok,
            summary,
            errorMsg,
            targetProjectDir,
            destFbx,
            targetTexturesDir,
            reportPath,
            report,
            reportJson);
    }

    private sealed record FbxInspectionResult(
        bool LooksInspectable,
        bool HasRootBone,
        bool HasArmatureWrapper,
        bool HasUv1,
        double[]? RootTranslation,
        HashSet<string> ObjectAndBoneTokens);

    private static FbxInspectionResult InspectFbxContent(string fbxPath)
    {
        if (string.IsNullOrWhiteSpace(fbxPath) || !File.Exists(fbxPath))
        {
            return new FbxInspectionResult(false, false, false, false, null, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        }

        var bytes = File.ReadAllBytes(fbxPath);
        if (bytes.Length == 0)
        {
            return new FbxInspectionResult(false, false, false, false, null, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        }

        // Извлекаем ASCII-строки (работает как для ASCII FBX, так и для имён узлов в Kaydara FBX Binary)
        var asciiSb = new StringBuilder(bytes.Length);
        foreach (var b in bytes)
        {
            asciiSb.Append(b is >= 32 and <= 126 or (byte)'\n' or (byte)'\r' or (byte)'\t' ? (char)b : '\n');
        }
        var text = asciiSb.ToString();

        var tokens = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match m in IdentifierTokenRegex().Matches(text))
        {
            tokens.Add(m.Value);
        }

        var hasRoot = tokens.Contains("root") || Regex.IsMatch(text, @"\bModel::root\b");
        var hasArmature = tokens.Contains("Armature") || Regex.IsMatch(text, @"\bModel::Armature\b");

        var uvLayerMatches = Regex.Matches(text, @"LayerElementUV", RegexOptions.IgnoreCase).Count;
        var hasUv1 = uvLayerMatches >= 2
            || tokens.Contains("UV1")
            || tokens.Contains("UVChannel_1")
            || text.Contains("UVMap.001", StringComparison.OrdinalIgnoreCase);

        double[]? rootTrans = null;
        var transMatch = Regex.Match(
            text,
            @"Model::root[\s\S]{0,600}?""Lcl Translation""\s*,\s*""Lcl Translation""\s*,\s*""""\s*,\s*""A[^""]*""\s*,\s*([-+\d\.eE]+)\s*,\s*([-+\d\.eE]+)\s*,\s*([-+\d\.eE]+)");
        if (transMatch.Success
            && double.TryParse(transMatch.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var rx)
            && double.TryParse(transMatch.Groups[2].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ry)
            && double.TryParse(transMatch.Groups[3].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var rz))
        {
            rootTrans = [rx, ry, rz];
        }

        var looksInspectable = tokens.Count >= 2;
        return new FbxInspectionResult(looksInspectable, hasRoot, hasArmature, hasUv1, rootTrans, tokens);
    }

    private static bool EvaluateRootAtOrigin(double[]? knownRootPos, double[]? fbxRootPos)
    {
        var pos = knownRootPos ?? fbxRootPos;
        if (pos is null || pos.Length < 3)
        {
            return true;
        }

        const double tolerance = 0.005;
        return Math.Abs(pos[0]) <= tolerance
            && Math.Abs(pos[1]) <= tolerance
            && Math.Abs(pos[2]) <= tolerance;
    }

    private static bool TryReadTextureDimensions(string path, out int width, out int height)
    {
        width = 0;
        height = 0;
        try
        {
            var ext = Path.GetExtension(path);
            if (ext.Equals(".png", StringComparison.OrdinalIgnoreCase))
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                var header = new byte[24];
                if (fs.Length >= 24)
                {
                    fs.ReadExactly(header);
                    if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
                    {
                        width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
                        height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
                        return width > 0 && height > 0;
                    }
                }

                fs.Position = 0;
                var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                width = decoder.Frames[0].PixelWidth;
                height = decoder.Frames[0].PixelHeight;
                return width > 0 && height > 0;
            }

            if (ext.Equals(".tga", StringComparison.OrdinalIgnoreCase))
            {
                var header = new byte[18];
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (fs.Length >= 18)
                {
                    fs.ReadExactly(header);
                    width = BitConverter.ToUInt16(header, 12);
                    height = BitConverter.ToUInt16(header, 14);
                    return width > 0 && height > 0;
                }
            }
        }
        catch
        {
            // Игнорируем ошибку чтения заголовка текстуры
        }

        return false;
    }

    private static string SanitizeName(string raw)
    {
        var cleaned = Regex.Replace(raw.Trim(), @"[^A-Za-z0-9_\-]+", "_");
        return string.IsNullOrWhiteSpace(cleaned) ? "ModKit_Asset" : cleaned;
    }

    [GeneratedRegex(@"^[A-Za-z0-9_]+$")]
    private static partial Regex ValidMaterialSlotRegex();

    [GeneratedRegex(@"^UCX_[A-Za-z0-9_]+$")]
    private static partial Regex ValidUcxRegex();

    [GeneratedRegex(@"[A-Za-z0-9_\.]{3,}")]
    private static partial Regex IdentifierTokenRegex();
}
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