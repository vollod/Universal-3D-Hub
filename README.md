# Universal 3D Hub — Двусторонний 3D-пайплайн и AI-Копилот для inZOI ModKit (DAZ Studio ↔ Blender ↔ 3ds Max ↔ UE5)

![Universal 3D Hub — главное окно и 3D-Копилот](Docs/screenshot.jpg)

**Universal 3D Hub** — это настольный оркестратор для Windows (C# `.NET 9.0 WPF`, Win64), набор 3D-скриптов (`bpy`, `pymxs`, DAZ Script) и интерактивный локальный 3D-Копилот (VLM + LLM) для автоматизированной и полуавтоматической конвертации персонажей, одежды, волос, пропсов и анимаций между **DAZ Studio (Genesis 1 / 2 / 3 / 8 / 9)**, **Blender**, **Autodesk 3ds Max** и **inZOI ModKit (Unreal Engine 5)**.

> **Статус проекта: Открытое тестирование (Beta)**  
> Репозиторий и пакет на Nexus Mods предназначены для совместного тестирования моддерами inZOI и 3D-художниками. При обнаружении любых сбоев используйте встроенную кнопку **«Скопировать полный отчет об ошибке»** и приложите его в GitHub Issues или комментарии.

**Архитектура и разработка с помощью ИИ**
> Концепция Hub-and-Spoke маршрутизатора, контракт данных (`Docs/modkit_rules.md`), методика снятия эталонных дампов скелетов (`inzoi_skeleton_spec`, `daz_g8_spec`) и поэтапная спецификация разработки подготовлены при участии **Google Gemini**.  
> Архитектура пайплайна, математика пересчета скелетов, WPF-приложение и скрипты-бриджи разработаны в **[Google AI Studio](https://aistudio.google.com/)** с использованием модели **Gemini**.

---

## Основные возможности

### 1. Визуальный конструктор маршрутов (`Auto` и `Manual`)
- Свободная сборка цепочки из 5 узлов: **`DAZ`**, **`Blender`**, **`3ds Max`**, **`LocalAI`** и **`ModKit`** с сохранением состояния задачи в едином контракте `manifest.json`.
- Готовые пресеты в один клик:
  - **`DAZ → Blender → AI → Max → ModKit`** (полный цикл с VLM-инспекцией и ручной симуляцией ткани/проверкой в 3ds Max);
  - **`DAZ → Blender → ModKit`** (ускоренный автоматический перенос);
  - **`ModKit → Blender → AI → DAZ`** (обратный перенос ассетов игры в DAZ Studio).
- Переключаемый режим **`Auto` / `Manual`** на каждом шаге: на ручных шагах (например, в 3ds Max) пайплайн ставится на паузу, открывает сцену с эталонным рентген-манекеном `Zoi_Reference_Mannequin`, а после правки продолжается по кнопке **«Продолжить»** (с автоматическим созданием резервных копий FBX перед каждым шагом в `Backups/`).

### 2. Двусторонний перенос скелетов `DAZ Genesis 1 / 2 / 3 / 8 / 9` ↔ `InzoiBase` (363 кости)
- Полный двусторонний контракт **`bone_mapping.json` (`v2.0.0`)** с профилями для всех поколений (`G1`/`G2` T-Pose `72/80` костей, `G3` T-Pose `172` кости с `lHeel/rHeel`, `G8` A-Pose `170` костей, `G9` Unisex A-Pose `143` кости, автоопределение по костям и очистка `.001+` дубликатов прикрепленных фигур):
  - **88 прямых пар 1:1** для базовых, пальцевых и twist-костей в `G3`/`G8` (`94` пары в `G9`, `58`/`66` в `G1`/`G2`).
  - Автоматический пересчет координатных осей **`Y-Up` (DAZ) ↔ `Z-Up` (Blender / 3ds Max / UE5)** (`±90°` по оси `X`) и поправка масштаба/посадки по эталону Zoi (`0.944` для G8/G3, `0.9481` для G1, `1.0009` для G9 по высоте головы — посадка финализируется по `Zoi_*_Body.fbx`).
  - Автоматическая компенсация дельты исходной **T-позы (`G1/G2/G3`, опускание рук `~ -47°`)** и **A-позы (`G8/G9`)** к углам `InzoiBase`.
  - Настраиваемые правила слияния лишних весов (`weightMergeRules`):
    - **Twist-кости** (`upperarm_twist`, `lowerarm_twist`, `thigh_twist`): перенос **1:1 по умолчанию** + опция принудительного слияния в родителя для простых моделей;
    - **Грудные кости** (`lPectoral` / `rPectoral` / `l_pectoral` / `r_pectoral`): **слияние в `spine_05` по умолчанию** (для предотвращения артефактов на одежде в игре) + опция сохранения 1:1 (`clavicle_pec_l/r`);
    - **77 костей области головы DAZ G8** (`63` мимические + `10` челюсти/зубы/язык + `2` глаза + `2` уха — сливаются в `head`, так как у `InzoiBase` нет дочерних лицевых костей), а при обратном переносе — корректирующие и `17` нескининговых IK/Interaction-костей inZOI автоматически схлопываются/удаляются.
  - Строгий лимит UE5: **`Limit Total = 4`** веса на вершину + **`Normalize All`** и экспорт FBX без лишнего корневого узла `Armature` (`armature_nodetype='NULL'`, `add_leaf_bones=False`).

### 3. Одежда, статика (`UCX_`, `UV1`) и PBR-текстуры UE5
- **Авто-подгонка одежды (Clothing/Hair):** перенос весов и подгонка геометрии по эталонным FBX телам **`Zoi_Female_Body.fbx`** / **`Zoi_Male_Body.fbx`**.
- **Статические пропсы (`StaticProp`):** автоматическая генерация упрощенных коллизий с префиксом **`UCX_<MeshName>`** и второго UV-канала лайтмапы **`UV1`**.
- **Конвейер текстур UE5 (`TexturePipelineService`):**
  - `T_<Asset>_D.png` — Albedo / Diffuse;
  - `T_<Asset>_N.png` — автоматическая инверсия зеленого канала **Y** (конвертация **OpenGL → DirectX** для Unreal Engine 5);
  - `T_<Asset>_ORM.png` — упаковка каналов **R = Ambient Occlusion**, **G = Roughness**, **B = Metallic**;
  - `T_<Asset>_M.png` — маски / opacity.

### 4. 4 профильных Агента-Помощника, Эстафета Hub и контроль VRAM
- **Последовательная модель работы (1 активный агент за раз):** в интерфейсе **3D-Копилота** переключайтесь между станциями **`DAZ 3D`**, **`Blender`**, **`3ds Max`**, **`inZOI ModKit`** (и общим **`Hub`**). В каждый момент активен только выбранный специалист, остальные отключаются — это экономит 8 ГБ VRAM и не смешивает контексты программ.
- **Управляемая эстафета («Эстафета Hub → Передать →»):** при переходе в следующую программу **Universal 3D Hub**:
  1. Отключает текущего помощника и сохраняет краткое резюме (**Handoff**) в `manifest.json` (`handoffHistory`);
  2. Выгружает LLM из видеопамяти (через Ollama `keep_alive=0`, LM Studio `lms unload --all` или custom endpoint);
  3. Экспортирует FBX из живого моста (Blender / 3ds Max), проверяет контракт ModKit (кости, слоты материалов, `_D`/`_N`/`_ORM` текстуры), при переходе в `ModKit` упаковывает ассет, а при переходе в `Blender`/`3ds Max` импортирует FBX в открытый редактор;
  4. Автоматически снимает свежий **`Снимок сцены`** для нового Агента.
- **Модульная база знаний (`Docs/` и `Docs/skills/*.md`):** в системный промпт подгружаются только компактные скиллы под активную программу и запрос (поддержка рассуждающих моделей вроде `qwen3.5-4B/9B-super-coder`, `qwen4-35b-a3b` через **Strata** с автоматической очисткой тегов `<think>...</think>`).
- **Универсальный «Авто-цикл Агента» + «Снимок сцены» для всех 4 программ:**
  - **DAZ 3D:** `inspect_scene`, `search_library`, `set_morphs`, `load_and_fit`, `pose_and_keyframe`, `import_3d_file`, `exec_daz`;
  - **Blender:** `inspect_scene` (меши, арматура, UV, поиск >4 весов), `blender_action` (`limit_weights_and_normalize`, `cleanup_bone_suffixes`, `ensure_uv1_lightmap`, `import_fbx`, `export_modkit_fbx`), `exec_blender`;
  - **Autodesk 3ds Max:** `inspect_scene` (объекты, `Skin.bone_Limit`, материалы), `max_action` (`set_skin_bone_limit`, `reset_xform_and_pivot`, `import_fbx`, `export_fbx`), `exec_max`;
  - **inZOI ModKit:** `inspect_scene` (полный QA-аудит FBX/костей/слотов/текстур), `convert_textures_ue5`, `prepare_modkit_package`;
  - **Межстанционная передача:** `request_hub_handoff` для запуска перехода через Hub.
- **Скриншот активного окна (`F9` внутри программы / глобально `Ctrl+Shift+F9`):** захват окна 3D-редактора или inZOI ModKit через Win32 API и отправка в VLM-модель для визуального анализа сетки, рига или ошибок интерфейса.

### 5. Живой мост команд (**Live Command Bridge**) с безопасным Undo
- Каждый скрипт и каждое структурированное действие агента отправляются напрямую в **уже открытое окно** без перезапуска программ:
  - **Blender 4.2–5.x (`127.0.0.1:17346`):** устанавливаемый аддон `Scripts/blender_live_addon.py` (N-панель вьюпорта → вкладка `3D Hub`) с поддержкой `ping`, `inspect_scene`, `action` и `exec` в главном потоке через `bpy.app.timers` и обязательным **`bpy.ops.ed.undo_push`**.
  - **Autodesk 3ds Max 2024+ (`127.0.0.1:17347`):** слушатель `Scripts/max_live_listener.py` на `PySide` + `pymxs` (`ping`, `inspect_scene`, `action`, `exec`) с контекстом **`with pymxs.undo(True, ...)`**.
  - **DAZ Studio (`Scripts/daz_live_exec.dsa`):** двусторонний режим живого наблюдения (`Watch`) или файловой очереди (`Queue`) в `%LOCALAPPDATA%\Universal3DHub\LiveBridge\` с **`beginUndo()` / `acceptUndo()`**, инспекцией сцены, атомарными инструментами и поиском по `ContentMgr`.
  - В Настройках доступны опциональные флаги **`ExportAnatomicalMeshes`** (проброс анатомических дополнений из DAZ со слиянием их костей в `pelvis` для ModKit) и **`ExportMorphs`** (`doMorphs = true` в DAZ FBX).

### 6. Инструмент диагностики для тестеров и темы оформления
- Переключение тем интерфейса (**`Система`** / **`Светлая`** / **`Темная`**) в верхней панели и Настройках с автоматическим отслеживанием темы Windows и темной рамкой окна (DWM API).
- Вкладка журнала выполнения маршрута + панель **«Ошибки CLI (StandardError)»**.
- Кнопка **«Скопировать полный отчет об ошибке»** одним кликом копирует в буфер обмена: параметры системы, актуальный `manifest.json`, ошибки `StandardError` из скриптов, полный лог шагов C# и последнюю ошибку Копилота / Live Bridge.

---

## Структура репозитория и архитектура проекта

```text
Universal3DHub/
├── README.md                        # Описание проекта для GitHub и Nexus Mods
├── USER_GUIDE.md                    # Подробное пошаговое руководство пользователя
├── bone_mapping.json                # Двусторонний контракт костей Genesis 1/2/3/8/9 <-> InzoiBase (v2.0.0)
├── bone_mapping_spec.md             # Математическая спецификация осей (Y-Up <-> Z-Up) и A-позы
├── Docs/                            # База знаний ИИ-Копилота, скиллы и скриншот
│   ├── modkit_rules.md
│   ├── api_examples_ref.txt
│   ├── bone_mapping_spec.md
│   ├── daz_agent_api_ref.txt
│   ├── skills/                      # 6 компактных модульных скиллов под 4 станции
│   │   ├── daz_cross_gen_clothing.md
│   │   ├── daz_morphs_and_faces.md
│   │   ├── daz_animation_and_mocap.md
│   │   ├── blender_modkit_rigging.md
│   │   ├── max_cloth_and_skin.md
│   │   └── modkit_qa_and_textures.md
│   └── screenshot.jpg
├── Scripts/                         # 7 скриптов-бриджей и Live-слушателей
│   ├── blender_worker.py            # Фоновый воркер Blender (--background)
│   ├── blender_live_addon.py        # Аддон Живого моста Blender 4.2–5.x (:17346, inspect_scene + action + exec)
│   ├── max_worker.py                # Фоновый воркер 3ds Max (3dsmaxbatch.exe)
│   ├── max_manual_open.py           # Интерактивная сцена 3ds Max + X-Ray манекен + HubExportWip()
│   ├── max_live_listener.py         # Слушатель Живого моста 3ds Max (:17347, inspect_scene + action + exec)
│   ├── daz_bridge.dsa               # Экспорт/импорт DAZ Studio (SubD=0, скрытие ресниц/гениталий)
│   └── daz_live_exec.dsa            # Живой исполнитель и Watch-диалог DAZ Studio
├── Universal3DHub/                  # Решение Visual Studio 2026 (.NET 9.0 WPF Win64)
│   ├── Universal3DHub.sln
│   ├── STAGE2_CHECKLIST.md
│   ├── STAGE3_CHECKLIST.md
│   ├── STAGE4_FINAL_CHECKLIST.md
│   └── Universal3DHub/              # Исходный код C# (.csproj, Models, Services, ViewModels, Views)
└── WebVisualizer/                   # Опциональный веб-инспектор маппинга (React + Vite)
```

### Основные модули C# (`Universal3DHub/Universal3DHub/`)

| Файл | Назначение |
| --- | --- |
| `Services/PipelineRouter.cs` | Ядро маршрутизатора (`ToModKit` / `ToDaz` / `Custom`), автосохранение `manifest.json` и резервных копий FBX. |
| `Services/LocalAiService.cs` | OpenAI-совместимый клиент (LLM + VLM), очистка `<think>`-блоков, парсер JSON и выгрузка VRAM (`keep_alive=0`, `lms unload --all`). |
| `Services/TexturePipelineService.cs` | Конвертер PBR-текстур в стандарт UE5 (`_D`, DirectX `_N`, упаковка `_ORM`, `_M`). |
| `Services/ContextLoaderService.cs` | Загрузка базы знаний `Docs/` и `Docs/skills/`, фильтрация контекста и промпты 4 агентов + `handoffHistory`. |
| `Services/WindowCaptureService.cs` | Нативный Win32 GDI/User32 захват скриншота активного окна (`F9` / `Ctrl+Shift+F9`) без внешних зависимостей. |
| `Services/LiveBridgeService.cs` | TCP/Queue клиент и ModKit QA-аудитор для инспекции и команд с Undo в DAZ, Blender, 3ds Max и ModKit. |
| `Services/Nodes/*` | Адаптеры узлов (`DazAdapter`, `BlenderAdapter`, `MaxAdapter`, `LocalAiAdapter`, `ModKitAdapter`). |
| `Views/*` и `ViewModels/*` | Интерфейс WPF (`MainWindow`, `SettingsWindow`, `AiCopilotView` с переключением 1-из-4 агентов и Эстафетой Hub). |

---

## Системные требования

- **ОС:** Windows 10 / Windows 11 (64-bit)
- **Для запуска готовой сборки или компиляции:** [.NET 9.0 Desktop Runtime / SDK (x64)](https://dotnet.microsoft.com/download/dotnet/9.0) и **Visual Studio 2026** (или VS 2022 17.12+ с компонентом `.NET Desktop Development`)
- **3D-пакеты (нужны только те узлы, которые вы используете в маршруте):**
  - **Blender 4.2 – 5.x** (основной конвейер риггинга/весов/коллизий)
  - **Autodesk 3ds Max 2024+** (опционально: симуляция ткани / ручная доводка)
  - **DAZ Studio 4.x** (опционально: источник/приемник Genesis 1 / 2 / 3 / 8 / 9)
  - **inZOI ModKit** (эталонные FBX манекена Zoi и загрузка готовых ассетов в игру)
- **Локальный ИИ (опционально, для узла `LocalAI` и 4 Агентов-Помощников):** **LM Studio**, **Ollama**, **Strata** (`http://127.0.0.1:8080/v1`) или любой OpenAI-compatible сервер (поддерживаются `qwen3.5-4B/9B-super-coder`, `qwen4-35b-a3b`, `qwen2.5-coder`, а также VLM `qwen2.5-vl-7b-instruct`).

---

## Быстрый старт и сборка (Windows x64)

### Вариант 1: Через Visual Studio 2026
1. Скачайте репозиторий (или архив из раздела релизов / Nexus Mods) и распакуйте, например в `D:\Universal3DHub`.
2. Откройте **`Universal3DHub\Universal3DHub.sln`** в **Visual Studio 2026**.
3. Выберите конфигурацию **`Debug`** или **`Release`**, платформу **`Any CPU` / `x64`**, и нажмите **Сборка → Собрать решение (`Ctrl+Shift+B`)**.
4. Убедитесь, что в папке вывода `Universal3DHub\Universal3DHub\bin\Debug\net9.0-windows\win-x64\` автоматически появились `Universal3DHub.exe`, `bone_mapping.json`, `Scripts\` (7 файлов) и `Docs\` (10 файлов базы знаний и скиллов).

### Вариант 2: Из командной строки (`.NET 9 SDK`)
```bat
cd Universal3DHub
dotnet build Universal3DHub.sln -c Release -r win-x64
```
После сборки запустите **`Universal3DHub.exe`**, откройте **«Настройки...»** и укажите пути к установленным у вас 3D-программам и эталонным FBX телам Zoi.

> **Важно:** Подробная инструкция по настройке каждой программы, установке аддона Blender, работе с PBR-текстурами, Живым мостом и примерам типовых маршрутов находится в **[`USER_GUIDE.md`](USER_GUIDE.md)**.

---

## Как помочь с тестированием (GitHub и Nexus Mods)

Если вы тестируете программу на своих ассетах (одежда, волосы, мебель/пропсы, позы/анимации для **inZOI**):
1. Пройдите сценарии из чек-листа [`Universal3DHub/STAGE4_FINAL_CHECKLIST.md`](Universal3DHub/STAGE4_FINAL_CHECKLIST.md) и инструкции в [`USER_GUIDE.md`](USER_GUIDE.md).
2. При любой ошибке CLI, Python/DAZ-скрипта, неправильном переносе весов или проблеме с Live Bridge нажмите в правом нижнем углу программы красную кнопку **«Скопировать полный отчет об ошибке»**.
3. Приложите скопированный отчет (вместе со скриншотом результата в ModKit / Blender, если это визуальный артефакт) в **GitHub Issues** или на страницу мода на **Nexus Mods** — отчет не содержит ваших приватных ключей или лишних системных данных, только `manifest.json`, лог шагов и ошибку `StandardError`.
