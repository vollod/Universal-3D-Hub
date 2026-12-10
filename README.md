# Universal 3D Hub — Двусторонний 3D-пайплайн и AI-Копилот для inZOI ModKit (DAZ Studio ↔ Blender ↔ 3ds Max ↔ UE5)

![Universal 3D Hub — главное окно и 3D-Копилот](Docs/screenshot.jpg)

**Universal 3D Hub** — это настольный оркестратор для Windows (C# `.NET 9.0 WPF`, Win64), набор 3D-скриптов (`bpy`, `pymxs`, DAZ Script) и интерактивный локальный 3D-Копилот (VLM + LLM) для автоматизированной и полуавтоматической конвертации персонажей, одежды, волос, пропсов и анимаций между **DAZ Studio (Genesis 8)**, **Blender**, **Autodesk 3ds Max** и **inZOI ModKit (Unreal Engine 5)**.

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

### 2. Двусторонний перенос скелета `Genesis8Female` (170 костей) ↔ `InzoiBase` (363 кости)
- Полный двусторонний контракт **`bone_mapping.json` (`v1.1.0`)**:
  - **82 прямые пары 1:1** для базовых, пальцевых и основных мимических костей.
  - Автоматический пересчет координатных осей **`Y-Up` (DAZ) ↔ `Z-Up` (Blender / 3ds Max / UE5)** (`±90°` по оси `X`) и коэффициента роста (`0.944` в ModKit / `1.0593` в DAZ).
  - Компенсация дельты исходной **A-позы**: локти (`+19.78°`), плечи (`-1.9°`), бедра (`-5.45°`).
  - Настраиваемые правила слияния лишних весов (`weightMergeRules`):
    - **Twist-кости** (`upperarm_twist`, `lowerarm_twist`, `thigh_twist`): перенос **1:1 по умолчанию** + опция принудительного слияния в родителя для простых моделей;
    - **Грудные кости** (`lPectoral` / `rPectoral`): **слияние в `spine_05` по умолчанию** (для предотвращения артефактов на одежде в игре) + опция сохранения 1:1 (`clavicle_pec_l/r`);
    - **77 лицевых костей DAZ** и дополнительные IK/Interaction-кости inZOI автоматически схлопываются/фильтруются в зависимости от направления (`ToModKit` / `ToDaz`).
  - Строгий лимит UE5: **`Limit Total = 4`** веса на вершину + **`Normalize All`** и экспорт FBX без лишнего корневого узла `Armature` (`armature_nodetype='NULL'`, `add_leaf_bones=False`).

### 3. Одежда, статика (`UCX_`, `UV1`) и PBR-текстуры UE5
- **Авто-подгонка одежды (Clothing/Hair):** перенос весов и подгонка геометрии по эталонным FBX телам **`Zoi_Female_Body.fbx`** / **`Zoi_Male_Body.fbx`**.
- **Статические пропсы (`StaticProp`):** автоматическая генерация упрощенных коллизий с префиксом **`UCX_<MeshName>`** и второго UV-канала лайтмапы **`UV1`**.
- **Конвейер текстур UE5 (`TexturePipelineService`):**
  - `T_<Asset>_D.png` — Albedo / Diffuse;
  - `T_<Asset>_N.png` — автоматическая инверсия зеленого канала **Y** (конвертация **OpenGL → DirectX** для Unreal Engine 5);
  - `T_<Asset>_ORM.png` — упаковка каналов **R = Ambient Occlusion**, **G = Roughness**, **B = Metallic**;
  - `T_<Asset>_M.png` — маски / opacity.

### 4. Локальный 3D-Копилот, VLM-инспектор и контроль VRAM
- Встроенный чат с локальной LLM / VLM (OpenAI-compatible API: **LM Studio**, **Ollama**, **llama.cpp**) с переключателем контекста: **`General` / `DAZ` / `Blender` / `Max3ds` / `ModKit`**.
- Подгрузка локальной базы знаний из папки **`Docs/`** (`modkit_rules.md`, `api_examples_ref.txt`, `bone_mapping_spec.md`) и активного `manifest.json` прямо в системный промпт Копилота.
- **Скриншот активного окна (`F9` внутри программы / глобально `Ctrl+Shift+F9`):** захват окна 3D-редактора или inZOI ModKit через Win32 API и отправка в VLM-модель для визуального анализа сетки, рига или ошибок интерфейса.
- **Автоматическая выгрузка VRAM:** перед запуском тяжелых шагов Blender / 3ds Max / ModKit программа освобождает видеопамять через Ollama API (`keep_alive=0`), LM Studio CLI (`lms unload --all`) или пользовательский endpoint.

### 5. Живой мост команд (**Live Command Bridge**) с безопасным Undo
- Под каждым блоком кода в ответе 3D-Копилота появляется кнопка **«Выполнить в 3D-редакторе»**, отправляющая команду напрямую в **уже открытое окно** без перезапуска программы:
  - **Blender 4.2–5.x (`127.0.0.1:17346`):** полноценный устанавливаемый аддон `Scripts/blender_live_addon.py` (N-панель вьюпорта → вкладка `3D Hub`), исполнение через `bpy.app.timers` с обязательным **`bpy.ops.ed.undo_push`**.
  - **Autodesk 3ds Max 2024+ (`127.0.0.1:17347`):** слушатель `Scripts/max_live_listener.py` на `PySide` + `pymxs` с контекстом **`with pymxs.undo(True, ...)`**.
  - **DAZ Studio (`Scripts/daz_live_exec.dsa`):** режим живого наблюдения (`Watch`) или файловой очереди (`Queue`) в `%LOCALAPPDATA%\Universal3DHub\LiveBridge\` с **`beginUndo()` / `acceptUndo()`**.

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
├── bone_mapping.json                # Двусторонний контракт костей Genesis8Female <-> InzoiBase (v1.1.0)
├── bone_mapping_spec.md             # Математическая спецификация осей (Y-Up <-> Z-Up) и A-позы
├── Docs/                            # База знаний ИИ-Копилота и скриншот интерфейса
│   ├── modkit_rules.md
│   ├── api_examples_ref.txt
│   ├── bone_mapping_spec.md
│   └── screenshot.jpg
├── Scripts/                         # 7 скриптов-бриджей и Live-слушателей
│   ├── blender_worker.py            # Фоновый воркер Blender (--background)
│   ├── blender_live_addon.py        # Устанавливаемый аддон Живого моста Blender 4.2–5.x (:17346)
│   ├── max_worker.py                # Фоновый воркер 3ds Max (3dsmaxbatch.exe)
│   ├── max_manual_open.py           # Интерактивная сцена 3ds Max + X-Ray манекен + HubExportWip()
│   ├── max_live_listener.py         # Фоновый слушатель Живого моста 3ds Max (:17347)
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
| `Services/LocalAiService.cs` | OpenAI-совместимый клиент (LLM + VLM), парсер JSON-ответов и выгрузка VRAM (`keep_alive=0`, `lms unload --all`). |
| `Services/TexturePipelineService.cs` | Конвертер PBR-текстур в стандарт UE5 (`_D`, DirectX `_N`, упаковка `_ORM`, `_M`). |
| `Services/ContextLoaderService.cs` | Загрузка базы знаний `Docs/` и контекста задачи для 3D-Копилота. |
| `Services/WindowCaptureService.cs` | Нативный Win32 GDI/User32 захват скриншота активного окна (`F9` / `Ctrl+Shift+F9`) без внешних зависимостей. |
| `Services/LiveBridgeService.cs` | TCP/Queue клиент для отправки скриптов с Undo в открытые окна Blender, 3ds Max и DAZ Studio. |
| `Services/Nodes/*` | Адаптеры узлов (`DazAdapter`, `BlenderAdapter`, `MaxAdapter`, `LocalAiAdapter`, `ModKitAdapter`). |
| `Views/*` и `ViewModels/*` | Интерфейс WPF (`MainWindow`, `SettingsWindow`, `AiCopilotView`). |

---

## Системные требования

- **ОС:** Windows 10 / Windows 11 (64-bit)
- **Для запуска готовой сборки или компиляции:** [.NET 9.0 Desktop Runtime / SDK (x64)](https://dotnet.microsoft.com/download/dotnet/9.0) и **Visual Studio 2026** (или VS 2022 17.12+ с компонентом `.NET Desktop Development`)
- **3D-пакеты (нужны только те узлы, которые вы используете в маршруте):**
  - **Blender 4.2 – 5.x** (основной конвейер риггинга/весов/коллизий)
  - **Autodesk 3ds Max 2024+** (опционально: симуляция ткани / ручная доводка)
  - **DAZ Studio 4.x** (опционально: источник/приемник Genesis 8)
  - **inZOI ModKit** (эталонные FBX манекена Zoi и загрузка готовых ассетов в игру)
- **Локальный ИИ (опционально, для узла `LocalAI` и 3D-Копилота):** **LM Studio** или **Ollama** (рекомендуется кодовая модель типа `qwen2.5-coder-14b-instruct` и VLM типа `qwen2.5-vl-7b-instruct`).

---

## Быстрый старт и сборка (Windows x64)

### Вариант 1: Через Visual Studio 2026
1. Скачайте репозиторий (или архив из раздела релизов / Nexus Mods) и распакуйте, например в `D:\Universal3DHub`.
2. Откройте **`Universal3DHub\Universal3DHub.sln`** в **Visual Studio 2026**.
3. Выберите конфигурацию **`Debug`** или **`Release`**, платформу **`Any CPU` / `x64`**, и нажмите **Сборка → Собрать решение (`Ctrl+Shift+B`)**.
4. Убедитесь, что в папке вывода `Universal3DHub\Universal3DHub\bin\Debug\net9.0-windows\win-x64\` автоматически появились `Universal3DHub.exe`, `bone_mapping.json`, `Scripts\` (7 файлов) и `Docs\` (3 файла).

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
