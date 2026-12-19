# Universal 3D Hub — Мульти-движковая 3D-платформа и Единый 3D-Копилот (DAZ ↔ Blender 4.2–5.2 ↔ 3ds Max ↔ inZOI ModKit / UE5 / Unity)

![Universal 3D Hub — главное окно и 3D-Копилот](Docs/screenshot.jpg)

**Universal 3D Hub** — это настольный оркестратор для Windows (C# `.NET 9.0 WPF`, Win64), набор 3D-скриптов (`bpy`, `pymxs`, DAZ Script, UE5 Python, Unity C# Editor) и единый сквозной **3D-Копилот (VLM + LLM)** для автоматизированной и творческой работы с персонажами, одеждой, волосами, пропсами, позами, мимикой и анимациями между **DAZ Studio (Genesis 1 / 2 / 3 / 8 / 9)**, **Blender 4.2–5.2**, **Autodesk 3ds Max 2024+**, **inZOI ModKit**, **Unreal Engine 5** и **Unity (URP / HDRP)**.

> **Статус проекта: Открытое тестирование (Этап 5)**  
> Репозиторий и пакет предназначены для моддеров inZOI, 3D-художников и инди-разработчиков на UE5 / Unity. При любых сбоях используйте кнопку **«Скопировать полный отчет об ошибке»** и приложите текст в GitHub Issues или комментарии на Nexus Mods.

**Архитектура и разработка с помощью ИИ**
> Концепция Hub-and-Spoke маршрутизатора, контракт данных (`Docs/modkit_rules.md`), методика снятия эталонных дампов скелетов (`inzoi_skeleton_spec`, `daz_g8_spec`) и поэтапная спецификация разработки подготовлены при участии **Google Gemini**.  
> Архитектура пайплайна, математика пересчета скелетов, WPF-приложение и скрипты-бриджи разработаны в **[Google AI Studio](https://aistudio.google.com/)** с использованием модели **Gemini**.

---

## Основные возможности (Этап 5)

### 1. Визуальный конструктор маршрутов (`Auto` и `Manual`)
- Свободная сборка цепочки из **7 узлов**: **`DAZ`**, **`Blender`**, **`Max3ds`**, **`LocalAI`**, **`ModKit`**, **`Unreal`** и **`Unity`** с сохранением состояния и творческой памяти в `manifest.json`.
- **5 готовых пресетов в один клик:**
  - **`DAZ → Blender → AI → Max → ModKit`** — полный цикл с VLM-инспекцией и ручной симуляцией ткани/проверкой в 3ds Max;
  - **`DAZ → Blender → ModKit`** — ускоренный автоматический перенос в inZOI ModKit;
  - **`DAZ → Blender → UE5`** — подготовка `SK_`/`SM_`/`A_` FBX, DirectX PBR текстур и авто-импорт в Unreal Engine 5;
  - **`DAZ → Blender → Unity`** — пересчёт в `Y-Up` метры (`0.01`), `UnityHumanoid` и URP/HDRP текстур + настройка `ModelImporter`;
  - **`ModKit → Blender → AI → DAZ`** — обратный перенос ассетов игры на любое поколение DAZ Genesis 1–9.
- Режим **`Auto` / `Manual`** на каждом узле с автоматическими резервными копиями FBX в `Backups/` перед ручными и ИИ-шагами.

### 2. Мульти-движковый маппинг скелетов (`bone_mapping.json` v3.0.0)
- **9 исходных профилей DAZ:** `Genesis 1` (`F/M`, T-Pose, 72 кости), `Genesis 2` (`F/M`, T-Pose, 80 костей), `Genesis 3` (`F/M`, T-Pose, 172 кости), `Genesis 8` (`F/M`, A-Pose, 170 костей), `Genesis 9` (`Unisex`, A-Pose, 143 кости). Автоопределение по костям сцены и склейка `.001+` дубликатов.
- **3 целевых профиля движков (`targetProfiles`):**
  - **`InzoiBase` (`inZOI ModKit`):** `Z-Up`, `-Y` вперёд, `1 unit = 1 cm`, корень `root`, A-Pose, лимит **4 кости** на вершину + `Normalize All`, поправка роста по эталону `Zoi_*_Body.fbx` (отключается опцией **`PreserveCustomProportions`** для карликов, детей и гигантов).
  - **`Ue5Mannequin` (`Unreal Engine 5`):** `Z-Up`, `-Y` вперёд, `1 unit = 1 cm`, корень `root`, лимит 4–8 костей, поддержка IK-helper костей (`ik_foot_*`, `ik_hand_*`) и `Ue5Mannequin` маппинга.
  - **`UnityHumanoid` (`Unity URP / HDRP`):** левосторонняя **`Y-Up`**, `+Z` вперёд, **`1 unit = 1 m`** (автоматический `global_scale = 0.01` при экспорте из Blender и `ModelImporter.globalScale = 0.01f` в Unity), имена костей стандарта **Mecanim Humanoid** (`Hips`, `Spine`, `Chest`, `UpperChest`, `Neck`, `Head`, `LeftUpperArm` и т.д.).
- **Гибкие правила слияния весов:**
  - **Twist-кости:** 1:1 по умолчанию или слияние в родителя;
  - **Грудные кости (`lPectoral/rPectoral`):** слияние в `spine_05` по умолчанию (для одежды) или сохранение 1:1 (`clavicle_pec_l/r`);
  - **Лицо и анатомия:** 77 лицевых костей DAZ G8 при риге без мимики сливаются в `head` (при этом флаг `ExportMorphs = true` сохраняет все морфы как BlendShapes/Shape Keys); флаг `ExportAnatomicalMeshes` пробрасывает анатомические дополнения со слиянием лишних костей в `pelvis`.

### 3. Одежда, статика (`UCX_`, `UV1`), Автоперенос материалов (`materials_spec.json`) и PBR
- **Авто-подгонка одежды (`Clothing`/`Hair`):** перенос весов и подгонка посадки по `Zoi_Female_Body.fbx` / `Zoi_Male_Body.fbx` (с уважением `PreserveCustomProportions`).
- **Статические пропсы (`StaticProp`):** авто-генерация коллизий **`UCX_<MeshName>`** и второго UV-канала лайтмапы **`UV1`**.
- **Автоперенос параметров материалов (`materials_spec.json`):** `blender_worker.py` извлекает значения `Principled BSDF` (`baseColor`, `metallic`, `roughness`, `specular`, `emissionColor`, `emissionStrength`, `alphaMode`), сохраняет `materials_spec.json` в папку задачи и автоматически создаёт/настраивает `MaterialInstanceConstant` в UE5 или URP/HDRP `.mat` в Unity при активном Live Bridge.
- **Конвейер текстур (`TexturePipelineService`) для 3 стандартов (`TargetTextureProfile`):**
  - **`Ue5Inzoi` (UE5 & inZOI ModKit):** `_D` (Albedo), `_N` (**авто-инверсия канала Y** OpenGL → DirectX), `_ORM` (`R=AO, G=Roughness, B=Metallic`), `_M` (Opacity/Mask).
  - **`UnityHdrp` (Unity HDRP):** `_Albedo`, OpenGL `_Normal` (**без инверсии Y**), `_MaskMap` (`R=Metallic, G=AO, B=255, A=Smoothness = 255 - Roughness`).
  - **`UnityUrp` (Unity URP):** `_Albedo`, OpenGL `_Normal` (**без инверсии Y**), `_MetallicSmoothness` (`RGB=Metallic, A=Smoothness`).
- **Вкладка «Превью и текстуры» и «Пакетная очередь»:** встроенный галерейный просмотр `preview_*.png` и PBR-текстур с размерами и QA-статусом, а также пакетная обработка очереди FBX-файлов/папок.

### 4. Единый сквозной 3D-Копилот (`Stateful Copilot`), Творческая память и Эстафета на 6 станций
- **Единый напарник (1 активная станция за раз под 8 ГБ VRAM):** переключение между **`DAZ 3D`**, **`Blender`**, **`3ds Max`**, **`inZOI ModKit`**, **`Unreal UE5`**, **`Unity`** и диспетчером **`Hub`**. При переходе Hub отключает предыдущую станцию, выгружает VRAM (если включено), экспортирует/проверяет/импортирует ассет и передаёт эстафету следующему агенту.
- **Общая творческая память проекта (`CreativeContext` в `manifest.json`):** сквозной контекст хранит текущую цель, целевой движок, применённые морфы/Shape Keys, правки анимации и поз, изменения материалов/света, список обнаруженных плагинов/аддонов на каждой станции и историю переходов (`HandoffHistory`). При смене станции чужие блоки кода автоматически скрываются из промпта, чтобы модель не путала синтаксис (`bpy` / `pymxs` / `.dsa` / `unreal` / `UnityEditor`).
- **Интерактивное творчество в сцене (не только экспорт):**
  - инспекция **установленных плагинов/аддонов**, морфов/Shape Keys, материалов и ключевых кадров/Actions;
  - создание и правка **анимаций на таймлайне (30 FPS)**, **поз и зеркалирования**, **Shape Keys / Morpher / BlendShapes**, **материалов (Principled BSDF / `Specular IOR Level` в Blender 4.2–5.2 / URP-HDRP / UE5 MaterialInstance)**, **света/HDRI**, **WAV-звука**, а также работа с **нестандартными пропорциями (карлик/гигант, уши, клыки)**;
  - поддержка **Blender 4.2–5.2** (без устаревшего `use_auto_smooth`, корректные **Slotted Actions** для Blender 4.4–5.x).
- **Модульная база знаний (`Docs/`: 21 документ, 17 скиллов):** компактные скиллы подгружаются точечно по активной станции и ключевым словам в запросе пользователя (анимация, позы, морфы, моделирование, материалы + локальная генерация SD/Flux, свет, звук, пропорции и гибриды, UE5, Unity).
- **Расширенные инструменты Копилота (завершенный этап `T-001`–`T-019b` + `T-009`):** быстрый индекс библиотек DAZ (`DazLibraryIndexService`), 4-ракурсный QA-рендер для VLM (`render_qa_check`), геометрический аудит (`validate_scene_qa`), Blender `--background` headless режим, JSON-рецепты (`run_recipe`), 2-костный IK стоп, послойная подгонка одежды/гардероба, смена материалов в Blender/DAZ, смысловое позирование по `world_bbox`, кросс-конвертация Genesis `G1–G9`, сборка гибридных существ (`centaur`, `fairy_winged`, `harpy`, `naga_lamia`) и локальная генерация/валидация PBR-текстур SD/Flux (`generate_pbr_texture`).
- **Живой стриминг SSE, кнопка «Стоп» и автосохранение чата:** ответы Копилота выводятся в реальном времени по мере генерации токенов, прерываются кнопкой **«Стоп»**, а история диалога автоматически сохраняется в `%LOCALAPPDATA%\Universal3DHub\copilot_history.json` и папке активной задачи.
- **Быстрый интерактивный режим для Agent Orchestrator:** при подключении к `:5055/v1` включённая опция **`UseAgentOrchestratorFastForCopilot`** автоматически использует `agent-orchestrator-fast` в живом чате (ускоренные ответы без ожидания 3 ролей), оставляя `agent-orchestrator-auto` для автономного узла `LocalAI` в маршруте.

### 5. Шесть Живых мостов (`Live Command Bridge`) с 1-клик установкой и безопасным Undo
- **Быстрая установка прямо из «Настроек» (вкладка 1):** кнопки **`Установить аддон в Blender`** (во все найденные версии `%APPDATA%\Blender Foundation\Blender\*`), **`Установить UnityLiveBridge.cs`** (в `<UnityProject>\Assets\Editor\`) и **`Скопировать мост UE5 (.py)`** (в папку проектов UE5 + путь в буфер обмена для *Startup Scripts*).

| Станция | Адрес / Механизм | Скрипт-мост | Ключевые возможности |
| --- | --- | --- | --- |
| **Blender 4.2–5.x** | TCP `127.0.0.1:17346` | `Scripts/blender_live_addon.py` (v1.5.0) | `bpy.app.timers` + `undo_push`; инспекция аддонов/Shape Keys/материалов/Slotted Actions; экспорт под ModKit, UE5 и Unity (`0.01`). |
| **Autodesk 3ds Max 2024+** | TCP `127.0.0.1:17347` | `Scripts/max_live_listener.py` | `PySide` + `pymxs.undo`; инспекция `Skin`, `Morpher`, плагинов, рендера и материалов; `set_morpher_channels`. |
| **Unreal Engine 5** | TCP `127.0.0.1:17348` | `Scripts/ue5_live_bridge.py` | Slate post-tick + `ScopedEditorTransaction`; импорт FBX/текстур, автонастройка `MaterialInstanceConstant` по `materials_spec.json` (`apply_materials_spec`). |
| **Unity Editor** | TCP `127.0.0.1:17349` | `Scripts/UnityLiveBridge.cs` | `InitializeOnLoad` + `EditorApplication.update` + `Undo`; `Humanoid ModelImporter (0.01)`, авто-создание URP/HDRP `.mat` по `materials_spec.json`, BlendShapes. |
| **DAZ Studio 4.x** | Watch / Queue (`%LOCALAPPDATA%`) | `Scripts/daz_live_exec.dsa` | `beginUndo()/acceptUndo()`; мгновенный поиск морфов сцены (`search_morphs`), поиск по 2 личным библиотекам DAZ, плагины `App.getPluginMgr()`, позы и ключи. |
| **inZOI ModKit** | Workspace QA | `LiveBridgeService.InspectModKitWorkspaceAsync` | Аудит FBX, `UnmappedBones`, слотов материалов `MI_*` и карт UE5 (`_D`, `_N`, `_ORM`, `_M`). |

### 6. Удобство работы рядом с 3D-редактором, Диагностика, Автотесты (`xUnit`) и Веб-инспектор
- **Работа без перекрытия 3D-редактора (`Не перекрывать 3D` + `Мини-чат` + `Окошко команд`):** переключатель в верхней панели (включён по умолчанию) уводит Hub на задний план (`HWND_BOTTOM`) после живых команд и запускает команды DAZ отвязанно, чтобы Hub не всплывал поверх DAZ/Blender; **`Мини-чат`** оставляет компактный чат, а кнопка **`Окошко команд`** открывает отдельное перетаскиваемое плавающее окно поверх любой 3D-программы (только ввод команд, `Ctrl+Enter`, `Стоп` и `Скриншот F9`). В Копилоте увеличено поле ввода команд, а панель ошибок уменьшена и оснащена `GridSplitter`.
- **2 личные библиотеки DAZ и мгновенный поиск морфов:** в Настройках задаются 2 приоритетных каталога контента DAZ (без долгого сканирования всех стандартных папок и внутренних `.dsf`), а инструмент **`search_morphs`** за секунды находит нужный модификатор прямо в памяти сцены.
- **Скриншот активного окна (`F9` / глобально `Ctrl+Shift+F9`)** отправляется в VLM-модель для анализа сетки, рига или ошибок.
- **Темы оформления:** `Система` / `Светлая` / `Темная` с поддержкой тёмной рамки окна Windows (DWM API).
- **Диагностика (`Doctor`)** проверяет пути, все 13 файлов в `Scripts/`, `bone_mapping.json` v3.1.0 (9 исходных + 3 целевых профиля), базу `Docs/` (21 документ / 17 скиллов + `hybrid_creature_profiles.json` и скриншот), подключение ИИ и все 6 живых мостов.
- **Двухфазная генерация 3D по фото/скриншоту (`Image→3D`, Фаза 3 `T-124`–`T-131`):** прямо в Копилоте над полем ввода есть компактная панель (`Фото...` / перетаскивание файла, `Из F9`, режим, качество, `Seed`, `В 3ds Max`, кнопка **`План`**). Сначала создаётся понятный план `i23d_spec.json` (`awaiting_confirmation`) **без запуска нейросети**, и только после нажатия **«Подтвердить и запустить»** локальный воркер (ComfyUI `:8188` / GradioPinokio `:7861`, облако выключено по умолчанию) генерирует серию вариантов за один прогон с однократной выгрузкой LLM из VRAM. Результат — статический пропс с автоочисткой в Blender (`reconstruct_and_clean_mesh`), прямым импортом в 3ds Max (`import_reconstructed_asset`) или импортом пропса в DAZ Studio (`import_static_prop`).
- **Автотесты и CI (`.github/workflows/ci.yml`):** проект **`Universal3DHub.Tests`** (xUnit, **288/288 зелёных тестов**) проверяет маппинг костей `G1–G9` × `InzoiBase`/`Ue5Mannequin`/`UnityHumanoid`, парсер JSON и `<think>`-блоков, загрузку всех 21 документа `Docs/` (17 скиллов), PBR-конвейер и SD/Flux, рецепты, одежду, материалы, гибридов, QA-валидацию и весь двухфазный конвейер **`Image→3D`** (`ImageTo3dPipelineTests`, включая ES5-линтер DAZ и контракты станций).
- **Веб-инспектор (`WebVisualizer`):** интерактивная 2D-проекция скелетов и таблица маппинга с переключателем исходного профиля (`G1–G9`) и **целевого движка (`InzoiBase` / `Ue5Mannequin` / `UnityHumanoid`)**, а также экспортом чистого репозитория для GitHub в `.zip`.

---

## Структура репозитория

```text
Universal3DHub/
├── README.md                        # Описание проекта для GitHub и Nexus Mods
├── USER_GUIDE.md                    # Подробное пошаговое руководство по всем действиям
├── bone_mapping.json                # Мульти-движковый контракт v3.1.0 (G1–G9 <-> InzoiBase / UE5 / Unity)
├── bone_mapping_spec.md             # Математическая спецификация осей (Y-Up <-> Z-Up) и A-позы
├── Docs/                            # База знаний (21 документ + 17 скиллов + JSON-профили + скриншот)
│   ├── modkit_rules.md
│   ├── api_examples_ref.txt
│   ├── bone_mapping_spec.md
│   ├── daz_agent_api_ref.txt
│   ├── hybrid_creature_profiles.json
│   ├── screenshot.jpg
│   └── skills/
│       ├── daz_cross_gen_clothing.md
│       ├── daz_morphs_and_faces.md
│       ├── daz_animation_and_mocap.md
│       ├── blender_modkit_rigging.md
│       ├── max_cloth_and_skin.md
│       ├── modkit_qa_and_textures.md
│       ├── ue5_rigging_and_materials.md
│       ├── unity_humanoid_and_urp.md
│       ├── creative_animation_timeline.md
│       ├── creative_morphs_shapekeys.md
│       ├── creative_materials_nodes.md
│       ├── creative_lighting_hdri.md
│       ├── creative_audio_lipsync.md
│       ├── creative_posing_mirror.md
│       ├── creative_proportions_fantasy.md
│       ├── creative_modeling_blender.md
│       └── creative_i23d_generation.md
├── Scripts/                         # 13 скриптов-воркеров, мостов и workflow
│   ├── blender_worker.py            # Фоновый воркер Blender (--background)
│   ├── blender_live_addon.py        # Живой мост Blender 4.2–5.2 (:17346)
│   ├── blender_ops_modeling.py      # Моделирование, очистка и reconstruct_and_clean_mesh
│   ├── blender_ops_hybrid.py        # Операции сборки гибридных существ
│   ├── i23d_worker.py               # Пакетный CLI-воркер Image-to-3D (ComfyUI / Gradio)
│   ├── comfyui_image_to_3d_workflow.json # Шаблон workflow для ComfyUI (:8188)
│   ├── max_worker.py                # Фоновый воркер 3ds Max (3dsmaxbatch.exe)
│   ├── max_manual_open.py           # Интерактивная сцена 3ds Max + X-Ray манекен
│   ├── max_live_listener.py         # Живой мост 3ds Max (:17347, import_reconstructed_asset)
│   ├── ue5_live_bridge.py           # Живой мост Unreal Engine 5 (:17348)
│   ├── UnityLiveBridge.cs           # Живой мост Unity Editor (:17349, без exec)
│   ├── daz_bridge.dsa               # Экспорт/импорт DAZ Studio
│   └── daz_live_exec.dsa            # Живой исполнитель DAZ (ES5, import_static_prop)
├── .github/workflows/ci.yml         # CI (Windows .NET build/test + Python/Web проверки)
├── .github/workflows/verify.yml     # CI-запуск tools/verify.ps1 (сборка, тесты, скрипты)
├── Universal3DHub/                  # Решение Visual Studio (.NET 9.0 WPF Win64)
│   ├── Universal3DHub/
│   │   ├── Models/                  # AppSettings, ImageTo3dModels, PipelineManifest (+CreativeContext), BoneMappingModels, CopilotModels
│   │   ├── Services/                # PipelineRouter, TexturePipelineService, ImageTo3dService, LiveBridgeService, ContextLoaderService, LocalAiService
│   │   ├── Services/Nodes/          # DazAdapter, BlenderAdapter, MaxAdapter, ModKitAdapter, UnrealAdapter, UnityAdapter, LocalAiAdapter
│   │   ├── ViewModels/              # MainViewModel, AiCopilotViewModel, SettingsViewModel
│   │   └── Views/                   # MainWindow.xaml, AiCopilotView.xaml, SettingsWindow.xaml
│   └── Universal3DHub.Tests/        # Юнит-тесты xUnit (маппинг G1–G9, LocalAI JSON, ContextLoader, PBR-текстуры)
├── src/                             # Веб-инспектор маппинга (React + TypeScript + Vite)
├── public/                          # Статические ассеты веб-инспектора
├── index.html, package.json, package-lock.json, vite.config.ts, tsconfig.json  # Конфигурация веб-инспектора в корне
├── handoff/                         # Состояние проекта и задачи агентов (STATE.json, tasks/)
├── tools/                           # Локальные/CI-проверки (verify.ps1, make_bundle.py, apply_answer.py)
└── logs/                            # Локальные логи сборки (logs/build.txt не коммитится)
```

---

## Системные требования и сборка (Windows x64)

- **ОС:** Windows 10 / Windows 11 (64-bit)
- **Сборка и запуск:** [.NET 9.0 Desktop Runtime / SDK (x64)](https://dotnet.microsoft.com/download/dotnet/9.0) и Visual Studio 2022/2026 (`.NET Desktop Development`)
- **3D-пакеты и движки (нужны только те, с которыми вы работаете):**
  - **Blender 4.2 – 5.2** (основной конвейер риггинга/весов/коллизий)
  - **DAZ Studio 4.x** (опционально: источник/приёмник Genesis 1–9)
  - **Autodesk 3ds Max 2024+** (опционально: симуляция ткани / доводка)
  - **inZOI ModKit** / **Unreal Engine 5** (с включённым *Python Editor Script Plugin* для Живого моста) / **Unity 2022+ / Unity 6** (URP или HDRP)
- **Локальный или облачный ИИ (опционально):** встроенные пресеты в 1 клик для **Agent Orchestrator** (`http://127.0.0.1:5055/v1` + `AO_LOCAL_API_KEY` при включённой авторизации), **LM Studio** (`:1234`), **Ollama** (`:11434`), **Strata** (`:8080`) и **OpenAI API**.

```bat
cd Universal3DHub
dotnet build Universal3DHub.sln -c Release -r win-x64
dotnet test Universal3DHub.sln -c Release
```

При сборке рядом с `Universal3DHub.exe` автоматически копируются `bone_mapping.json`, `Scripts\` (13 файлов) и `Docs\` (21 документ / 17 скиллов + `hybrid_creature_profiles.json` и скриншот). Для проверки веб-инспектора (из корня репозитория: `npm ci`, `npm run lint`, `npm run build`) и синтаксиса скриптов (`python -m compileall -q Scripts`, `python -m pyflakes Scripts`) настроен `.github/workflows/ci.yml`.

> **Подробная пошаговая инструкция** по настройке каждого редактора, 1-клик установке мостов, работе с «Превью и текстурами», «Пакетной очередью», `materials_spec.json`, тестами `Universal3DHub.Tests`, инструментами Копилота и двухфазным созданием 3D-объектов по фото/скриншоту (**Image→3D**) приведена в **[`USER_GUIDE.md`](USER_GUIDE.md)**.

---

## Лицензии стороннего ПО и ответственность

- Код **Universal 3D Hub** распространяется под лицензией MIT, однако лицензия репозитория **не распространяется** на стороннее ПО, драйверы, модели, плагины и контент.
- **Ассеты DAZ Studio** (`.duf`, морфы, симуляции dForce, купленная одежда и персонажи) в репозиторий не включаются и подчиняются лицензиям DAZ 3D / авторов контента.
- **Студенческие / некоммерческие лицензии** (например, образовательные лицензии Autodesk 3ds Max) **не допускаются** для создания коммерческих ассетов.
- **Сгенерированные 3D-объекты по фото/скриншотам** являются статическими пропсами (без рига, морфов и весов Genesis); брендированные или защищённые авторским правом объекты, восстановленные по чужим фотографиям, **не предназначены для распространения**.
- Перед использованием локальных или облачных image-to-3D бэкендов (ComfyUI, Gradio/Pinokio и др.) проверяйте лицензию выбранной модели. **Пользователь самостоятельно несёт полную ответственность** за соблюдение EULA стороннего ПО и авторских прав на исходные изображения.
