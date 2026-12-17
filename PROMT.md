# PROMT.md — План этапа: Выравнивание возможностей всех 6 станций (`T-101`–`T-123`)

> **Статус этапа:** Старт (`T-101` — первый активный шаг; предыдущие этапы `T-001`–`T-026` архивированы в `CHANGELOG.md`, `249/249` тестов PASS).
> **Стартовая инструкция для агента:**
> 1. Начинайте сессию с чтения `AGENTS.md` и `handoff/STATE.json`.
> 2. Берите **строго 1–2 шага за раз** (максимум 1–2 файла кода за шаг).
> 3. После шага обновляйте `handoff/STATE.json`, запускайте `dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64` и `dotnet test Universal3DHub/Universal3DHub.sln -c Release` (или `pwsh tools/verify.ps1`) и сообщайте пользователю о готовности к коммиту/проверке на Windows.

---

## 1. Цель этапа

Довести взаимодействие ИИ-Копилота со всеми **6 станциями** (`DAZ Studio`, `Blender`, `3ds Max`, `Unreal Engine 5`, `Unity Editor`, `inZOI ModKit`) до полного паритета и автономности:
- **Фаза 1 (`T-101`–`T-109`) — Базовое выравнивание мостов и QA:** `export_fbx`, `capture_qa_views`, `validate_unity_asset`, `StationCapabilities` + Blender headless fallback, `prepare_modkit_package` + `modkit_qa_report.json`, интеграция в Копилот/скиллы и ES5-линтер.
- **Фаза 2 (`T-110`–`T-123`) — Сквозной обмен материалами, геометрией, анимацией и безопасностью сцен:** `extract_materials_spec` ↔ `apply_materials_spec`, конвертация PBR-карт (`OpenGL↔DirectX`, `_ORM↔_MaskMap`), preflight DAZ и генератор `UCX_`/LOD в Blender, паритет 3ds Max (материалы/`validate_scene_qa`/оптимизатор), импорт анимаций и валидатор в UE5, Humanoid bone remapping и Prefab-сборка в Unity, чекпоинты сцен, `AssetProvenance`, диспетчер VRAM/прогресса и полный цикл ModKit.

---

## 2. Критические технические ограничения

1. **DAZ Studio (`Scripts/daz_live_exec.dsa`) — строго ES5:** запрещены `let`, `const`, `=>`, шаблонные строки `` `...` ``, деструктуризация и default-параметры функций; модификации сцены — строго в `beginUndo()` / `acceptUndo("...")` (или `cancelUndo()` при ошибке); оси DAZ `+Y up`, единицы см.
2. **Blender (`Scripts/blender_live_addon.py`, `blender_ops_modeling.py`):** Blender 4.2–5.2 (`bpy`), `+Z up`, `bpy.ops.ed.undo_push(...)`, без `use_auto_smooth`, headless fallback `--background`.
3. **3ds Max (`Scripts/max_live_listener.py`):** Python 3 + `pymxs`, `+Z up`, единицы см, восстановление камеры/вьюпорта в `try/finally` и `pymxs.undo` при правке сцены.
4. **Unreal Engine 5 (`Scripts/ue5_live_bridge.py`):** `+Z up`, масштаб см, все изменения через `unreal.ScopedEditorTransaction(...)`, скриншоты через Slate post-tick.
5. **Unity Editor (`Scripts/UnityLiveBridge.cs`):** **НЕ добавлять команду `exec`**; `+Y up` (левосторонняя система координат), временные `Camera`/`RenderTexture`/`Texture2D` удалять через `Object.DestroyImmediate` в `finally`; `export_fbx` — только через reflection `UnityEditor.Formats.Fbx.Exporter`; правки сцены — через `Undo`.
6. **inZOI ModKit (`Services/Nodes/ModKitAdapter.cs`):** строго по `Docs/modkit_rules.md` (`InzoiBase`, `<=4` веса на вершину + Normalize All, `root` в `(0,0,0)`, `UV1`, `UCX_`, текстуры `_D`, `_N` DirectX Y-invert, `_ORM`).

---

## 3. Декомпозиция по шагам (`T-101`–`T-123`)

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
