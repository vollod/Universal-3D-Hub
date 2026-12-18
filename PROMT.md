# PROMT.md — План этапа: Выравнивание 6 станций (`T-101`–`T-123`) и Двухфазная реконструкция по фото (`T-124`–`T-131`)

> **Статус этапа:** Активная Фаза 3 (`T-124` в завершении тестирования; этапы `T-001`–`T-026` архивированы в `CHANGELOG.md`).
> **Стартовая инструкция для агента:**
> 1. Начинайте сессию с чтения `AGENTS.md` и `handoff/STATE.json`.
> 2. Берите **строго 1–2 шага за раз** (максимум 1–2 файла кода за шаг).
> 3. После шага обновляйте `handoff/STATE.json`, запускайте `dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64` и `dotnet test Universal3DHub/Universal3DHub.sln -c Release` (или `pwsh tools/verify.ps1`) и сообщайте пользователю о готовности к коммиту/проверке на Windows.

---

## 1. Цель этапа

Довести взаимодействие ИИ-Копилота со всеми **6 станциями** (`DAZ Studio`, `Blender`, `3ds Max`, `Unreal Engine 5`, `Unity Editor`, `inZOI ModKit`) до полного паритета, автономности и генерации 3D-ассетов по изображению:
- **Фаза 1 (`T-101`–`T-109`) — Базовое выравнивание мостов и QA:** `export_fbx`, `capture_qa_views`, `validate_unity_asset`, `StationCapabilities` + Blender headless fallback, `prepare_modkit_package` + `modkit_qa_report.json`, интеграция в Копилот/скиллы и ES5-линтер.
- **Фаза 2 (`T-110`–`T-123`) — Сквозной обмен материалами, геометрией, анимацией и безопасностью сцен:** `extract_materials_spec` ↔ `apply_materials_spec`, конвертация PBR-карт (`OpenGL↔DirectX`, `_ORM↔_MaskMap`), preflight DAZ и генератор `UCX_`/LOD в Blender, паритет 3ds Max, импорт анимаций и валидатор в UE5, Humanoid bone remapping и Prefab-сборка в Unity, чекпоинты сцен, `AssetProvenance`, диспетчер VRAM/прогресса и полный цикл ModKit.
- **Фаза 3 (`T-124`–`T-131`) — Двухфазная реконструкция моделей, мешей, цвета, PBR-текстур, рига и ткани по фото/скриншоту:** `i23d_spec.json` (`awaiting_confirmation` → подтверждение/правка пользователем в чате → пакетное исполнение по расписанию VRAM), `Scripts/i23d_worker.py` + `Services/ImageTo3dService.cs` (локальные бэкенды ComfyUI `:8188` / GradioPinokio как основной путь с `low_vram` / `cpu_offload` под 8 ГБ VRAM + 32 ГБ RAM, режим качества `best` с серией `seed` и таймаутом до 30 мин), очистка/запекание цвета/риг в Blender, прямой или транзитный импорт в 3ds Max и DAZ Studio, новый скилл `creative_i23d_generation.md` и тесты.

---

## 2. Критические технические ограничения

1. **DAZ Studio (`Scripts/daz_live_exec.dsa`) — строго ES5:** запрещены `let`, `const`, `=>`, шаблонные строки, деструктуризация и default-параметры функций; модификации сцены — строго в `beginUndo()` / `acceptUndo("...")` (или `cancelUndo()` при ошибке); оси DAZ `+Y up`, единицы см; сгенерированный объект — статический пропс (`pivot` в `(0,0,0)`).
2. **Blender (`Scripts/blender_live_addon.py`, `blender_ops_modeling.py`):** Blender 4.2–5.2 (`bpy`), `+Z up`, `bpy.ops.ed.undo_push(...)`, без `use_auto_smooth`, headless fallback `--background`; цех доводки (ремеш, булевы, скульпт, запекание цвета/UV, авто-риг и перенос весов).
3. **3ds Max (`Scripts/max_live_listener.py`):** Python 3 + `pymxs`, `+Z up`, единицы см, восстановление камеры/вьюпорта в `try/finally` и `pymxs.undo` при правке сцены; прямой импорт без диалогов (`rt.name("noPrompt")`).
4. **Unreal Engine 5 (`Scripts/ue5_live_bridge.py`):** `+Z up`, масштаб см, все изменения через `unreal.ScopedEditorTransaction(...)`, скриншоты через Slate post-tick; только конечная точка после обработки в Blender/Max.
5. **Unity Editor (`Scripts/UnityLiveBridge.cs`):** **НЕ добавлять команду `exec`**; `+Y up` (левосторонняя система координат), временные `Camera`/`RenderTexture`/`Texture2D` удалять через `Object.DestroyImmediate` в `finally`; `export_fbx` — только через reflection `UnityEditor.Formats.Fbx.Exporter`; правки сцены — через `Undo`; только конечная точка (сгенерированный пропс — `StaticProp`, не `Humanoid`).
6. **inZOI ModKit (`Services/Nodes/ModKitAdapter.cs`):** строго по `Docs/modkit_rules.md` (`InzoiBase`, `<=4` веса на вершину + Normalize All, `root` в `(0,0,0)`, `UV1`, `UCX_`, текстуры `_D`, `_N` DirectX Y-invert, `_ORM`); только конечная точка.
7. **Генерация по фото (`Services/ImageTo3dService.cs`, `Scripts/i23d_worker.py`):** строго двухфазная (`i23d_spec.json` с `status = awaiting_confirmation` → подтверждение/правка → пакетное исполнение всех `seeds` за один запуск воркера после однократной выгрузки LLM/VLM из VRAM через `UnloadModelAsync`); локальные бэкенды — основной путь, облачные включаются только пользователем.

---

## 3. Декомпозиция по шагам (`T-101`–`T-131`)

Актуальный статус и детали требований каждого шага ведутся в `handoff/STATE.json` и `handoff/ROADMAP.md`:

### Фаза 1 — Базовое выравнивание 6 станций (`T-101`–`T-109`)
- `T-101`: `Scripts/daz_live_exec.dsa` (`export_fbx` + ненулевые морфы/heartbeat в `inspect_scene`).
- `T-102`: `Scripts/max_live_listener.py` (`capture_qa_views`).
- `T-103`: `Scripts/ue5_live_bridge.py` (`export_fbx` + `capture_qa_views`).
- `T-104`: `Scripts/UnityLiveBridge.cs` (`capture_qa_views` + `export_fbx` via reflection + `validate_unity_asset`).
- `T-105`: `Models/StationCapabilities.cs` + `Services/LiveBridgeService.cs` (матрица возможностей и Blender headless fallback).
- `T-106`: `Services/Nodes/ModKitAdapter.cs` (`prepare_modkit_package` + `modkit_qa_report.json`).
- `T-107`: `ViewModels/AiCopilotViewModel.cs` + `Services/ContextLoaderService.cs` (новые `agent_tool` и фильтр `StationCapabilities` в промпте).
- `T-108`: `AGENTS.md` + `Docs/skills/{ue5_rigging_and_materials,unity_humanoid_and_urp,modkit_qa_and_textures}.md` (сохранить 20 документов / 16 скиллов).
- `T-109`: `Universal3DHub.Tests/{StationCapabilitiesAndModKitTests,DazScriptEs5LinterTests}.cs` (тесты + ES5-линтер).

### Фаза 2 — Полный паритет материалов, анимаций, чекпоинтов и QA (`T-110`–`T-123`)
- `T-110`: `Scripts/daz_live_exec.dsa` — preflight-подготовка к экспорту (скрытие ресниц/бровей/геошеллов, `SubD=0`, dForce) и `detect_generation`.
- `T-111`: `Scripts/daz_live_exec.dsa` — извлечение спецификации материалов Iray `extract_materials_spec`.
- `T-112`: `Scripts/blender_live_addon.py` — единый пресетный `export_fbx` под все 6 станций (`modkit`, `ue5`, `unity`, `daz`, `max`).
- `T-113`: `Scripts/blender_ops_modeling.py`, `Scripts/blender_live_addon.py` — генераторы `generate_collision_ucx` (`UCX_*`) и `generate_lods`.
- `T-114`: `Scripts/max_live_listener.py` — `apply_materials_spec` и `extract_materials_spec` для `PhysicalMaterial`.
- `T-115`: `Scripts/max_live_listener.py` — `validate_scene_qa` и детерминированные actions (`ProOptimizer`, `Edit_Poly`, pivot `(0,0,0)`).
- `T-116`: `Scripts/ue5_live_bridge.py` — `import_animation_fbx` и авто-флаги текстур/масок (`TC_Masks`, `TC_Normalmap`, `BLEND_Masked`).
- `T-117`: `Scripts/ue5_live_bridge.py` — `validate_ue5_asset` (`PhysicsAsset`, пустые слоты, `UV1`) и `extract_materials_spec`.
- `T-118`: `Scripts/UnityLiveBridge.cs` — Humanoid bone remapping по `bone_mapping.json`, `import_animation_clip`, Prefab-сборка и профили волос/кожи.
- `T-119`: `Services/TexturePipelineService.cs`, `Services/LiveBridgeService.cs` — сквозной конвертер материалов/карт (`OpenGL↔DirectX`, `SpecGloss↔MetalRough`, `_ORM↔_MaskMap`).
- `T-120`: `Models/PipelineManifest.cs`, `Services/LiveBridgeService.cs` — `AssetProvenance` и чекпоинты сцен `save_checkpoint` / `restore_checkpoint`.
- `T-121`: `Services/LocalAiService.cs`, `Services/LiveBridgeService.cs` — диспетчер VRAM-бюджета и heartbeat-прогресс долгих операций.
- `T-122`: `Services/Nodes/ModKitAdapter.cs`, `Scripts/blender_worker.py` — сверка эталонной A-позы/роста/каблуков Zoi, дескрипторы мода и обратный разбор.
- `T-123`: `ViewModels/AiCopilotViewModel.cs`, `Universal3DHub.Tests/CrossStationExtendedTests.cs` — интеграция Фазы 2 в Копилот и регрессионные тесты.

### Фаза 3 — Двухфазная реконструкция моделей, мешей, цвета, PBR и рига по фото (`T-124`–`T-131`)
- `T-124`: `Models/ImageTo3dModels.cs`, `Models/AppSettings.cs` — контракты `ImageTo3dMode` (`FullMeshAndPbr`, `MeshWithVertexColor`, `MeshOnlyGray`, `TextureOnlyFromImage`), `ImageTo3dAssetKind` (`StaticProp`, `HumanoidCharacter`, `QuadrupedAnimal`, `Clothing`, `ClothSimMesh`), схема двухфазной план-спеки `i23d_spec.json` (`I23dSpec` / `GenerationPlanSpec`: `Task`, `Reference`, `Analysis`, список `Components` с полями `Part` [`mesh`/`rig`/`uv`/`texture`/`colors`], `Source`, `Seeds`, `Quality` [`draft`/`final`/`best`], `Maps`, `Check`, `Enabled`, `Qa`, `ExportTarget`, `Status` [`AwaitingConfirmation`/`Approved`/`Completed`]), `I23dReport`, `ImageTo3dRequest` / `ImageTo3dResult`, `AssetProvenance` (модель бэкенда, `seed`, путь к референсу, дата, качество), таймаут до `1800` сек и настройки локальных бэкендов ComfyUI (`:8188`) / GradioPinokio (`EnableCloudI23d = false` по умолчанию) в `AppSettings`.
- `T-125`: `Scripts/i23d_worker.py`, `Services/ImageTo3dService.cs`, `Scripts/comfyui_image_to_3d_workflow.json` — CLI-воркер `i23d_worker.py --spec i23d_spec.json` (пакетный прогон всех `seeds` за один запуск в режиме `low_vram` / `cpu_offload` + рендер превью каждого `seed` в режиме `best` и запись `i23d_report.json`) и двухфазный оркестратор `ImageTo3dService.cs`: (1) `BuildPlanSpecAsync` — сборка и сохранение `i23d_spec.json` в `Staging/Job_*/ImageTo3D/` с честным указанием исполнителя каждой части (`i23d_worker` для `mesh`/`uv`, Blender-риггинг/одежда для `rig`, `GenerativeTextureService` для `texture`/`colors`); (2) `ExecutePlanSpecAsync` — исполнение подтверждённой спеки по расписанию VRAM (выгрузка LLM через `LocalAiService.UnloadModelAsync` -> запуск `i23d_worker.py` -> достройка PBR-карт и запись `AssetProvenance`). Коммитьте вместе с упоминанием `i23d_worker.py` и `ImageTo3dService.cs` в `AGENTS.md`.
- `T-126`: `Scripts/blender_ops_modeling.py`, `Scripts/blender_live_addon.py` — action `reconstruct_and_clean_mesh` (максимум 3 итерации доводки: `remesh`, булевы, скульпт): импорт кандидатов `.glb`/`.obj`, пивот `(0,0,0)`, ретопология/Decimate, исполнение активных компонентов спеки (`uv` — авто-UV0/UV1 `non-overlap >= 95%`; `colors` — запекание цвета в `T_<Asset>_D.png` или `Vertex Color`; `rig` — авто-привязка скелета по `bone_mapping.json` / `archetypeLimbPresets`, подгонка одежды через `fit_clothing_layers` или `CLOTH`) и сравнение 4 QA-ракурсов (`render_qa_views`) для выбора лучшего `seed`.
- `T-127`: `Scripts/max_live_listener.py` — action `import_reconstructed_asset` (внутри `pymxs.undo`): прямой импорт `.fbx` или `.obj` (`rt.name("noPrompt")`), `ResetXForm`, пивот `(0,0,0)`, опциональный `ProOptimizer` (`KeepTextures = true`), настройка `PhysicalMaterial` под активные компоненты спеки (`colors`/`texture`/`Vertex Color`) и модификаторов (`Skin Wrap` / `rt.Cloth()` по правилам `Docs/skills/max_cloth_and_skin.md`).
- `T-128`: `Services/LiveBridgeService.cs`, `Scripts/daz_live_exec.dsa`, `README.md` — сквозной метод `GenerateObjectFromImageAsync` (соблюдение направления потока: Blender/Max/DAZ как цех доводки, Unity/UE5/ModKit как конечные точки; поддержка прямого импорта в **3ds Max** без Blender или через фоновый Blender `--background`; для **DAZ Studio** — конвертация в `+Y up` см, импорт статического пропса через `import_3d_file`, пивот `(0,0,0)` и назначение текстуры цвета на слоты Iray `Base Color` в ES5 с `beginUndo`/`acceptUndo`); добавление в `README.md` правил лицензирования стороннего ПО (включая студенческие версии 3ds Max и запрет на распространение брендированных ассетов по чужим фото).
- `T-129`: `ViewModels/AiCopilotViewModel.cs`, `Views/AiCopilotView.xaml`, `Views/AiCopilotView.xaml.cs` — двухфазный сценарий инструмента `generate_object_from_image` (сначала вывод описания референса и человекочитаемой сводки `i23d_spec.json` на русском языке в чат при `status = awaiting_confirmation` и ожидание подтверждения/правок пользователя, затем запуск исполнения) + компактная панель «Генерация по фото» над полем ввода (выбор файла / последний скриншот F9, выбор режима/качества `draft`/`best`, типа ассета, числа `seed`, галочка прямого импорта в 3ds Max).
- `T-130`: `Docs/skills/creative_i23d_generation.md`, `Services/ContextLoaderService.cs`, `AGENTS.md`, `README.md` — добавление нового скилла генерации объектов по фото (`creative_i23d_generation.md`), обновление счётчика базы знаний (`Docs/`: `21` документ, `17` скиллов) в `AGENTS.md`, `README.md` и тесте `ContextLoaderAndCopilotTests.cs`.
- `T-131`: `Universal3DHub.Tests/ImageTo3dPipelineTests.cs` — xUnit-тесты схемы `i23d_spec.json` и `i23d_report.json`, правки и подтверждения спеки, всех режимов `ImageTo3dMode` / `ImageTo3dAssetKind` / `best`, однократной выгрузки VRAM, валидности `Scripts/comfyui_image_to_3d_workflow.json`, ES5-линтера для `daz_live_exec.dsa` и прогон `pwsh tools/verify.ps1`.
