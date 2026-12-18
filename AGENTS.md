# AGENTS.md — как в этом репозитории работают ИИ-агенты

Проект **Universal 3D Hub** дописывают два ИИ по очереди через GitHub. Если вы — агент,
пришедший в этот репозиторий, сначала прочитайте это.

## Что это за проект

Десктопный оркестратор (C# `.NET 9 WPF`, Win64) и набор мостов для DAZ Studio, Blender, 3ds Max,
inZOI ModKit, UE5, Unity. Внутри — единый 3D-копилот: цикл «модель → `agent_tool` → результат → шаг».

| Путь | Что там |
|---|---|
| `Universal3DHub/Universal3DHub/` | приложение: `Services/` (включая `ImageTo3dService.cs`), `ViewModels/`, `Views/`, `Models/` |
| `Universal3DHub/Universal3DHub.Tests/` | xUnit-тесты (единственный автоматический контроль качества) |
| `Scripts/` | мосты и воркеры: `daz_live_exec.dsa`, `blender_live_addon.py`, `blender_worker.py`, `i23d_worker.py`, `comfyui_image_to_3d_workflow.json`, `max_*`, `ue5_*`, `UnityLiveBridge.cs` |
| `Docs/skills/` | 17 скиллов по морфам, одежде, моделированию, анимации, материалам и image-to-3D (сверено по `ContextLoaderAndCopilotTests`) |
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

Сквозные `agent_tool` Копилота: `inspect_scene`, `export_station_fbx`, `capture_qa_views` (`render_qa_check`), `validate_scene_qa`, `validate_unity_asset` (только Unity), `prepare_modkit_package` (`modkit_qa_report.json`), `solve_bio_transition` (инструмент image-to-3D добавляется в Фазе 3). Подробный профиль активной станции подмешивается в промпт автоматически через `StationCapabilities.ForContext`.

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

## Чего здесь нет и правила генерации

ИИ **не** управляет DAZ Studio и Blender в этом репозитории: приложение делает это на
машине пользователя. Не обещайте в коде больше, чем умеют `bpy`, `pymxs` и DAZ Script.

Правила геометрии и генерации (для всех агентов):

1. **Сырые вершины запрещены.** Модель не выдаёт списки координат: геометрия создаётся
   либо детерминированными операциями (`blender_ops_*`, рецепты `PipelineRecipeService`),
   либо процедурным `bpy`-скриптом со всеми размерами как константами вверху файла,
   либо через локальный image-to-3D бэкенд (планируется в Фазе 3, `T-124`–`T-131`;
   локальные бэкенды — основной путь, облачные включаются только пользователем).
2. **Выбор инструмента:** параметрическая форма (мебель, посуда, техника) — процедурный
   `bpy` или операции; форма с фото/скрина — image-to-3D генерация (батч 3–4 `seed`,
   выбор лучшего по QA-рендеру). Для органики генератор даёт черновую базу, детальная
   проработка — скульптурные операции Blender и существующие скиллы морфов/одежды.
3. **Спека перед генерацией:** перед запуском image-to-3D собирается `i23d_spec.json`,
   пользователю показывается план простым языком (что генерируется, чем, в каком порядке)
   и ожидается подтверждение (`status = awaiting_confirmation`). Кости/риг спека не обещает
   от воркера — их источник указывается честно (скиллы риггинга, `fit_clothing_layers` или «не требуется»).
4. **Направление потока:** Blender / 3ds Max / DAZ — источники и цех доводки;
   Unity / UE5 / ModKit — только конечные точки после обработки. Не редактируйте
   контент «на месте» в движках: правка — в Blender/Max, затем реэкспорт.
5. **Результат генератора — статический пропс** (GLB/FBX): без рига, морфов и
   Genesis-веса; кости, одежда и ткань навешиваются отдельным шагом в Blender/Max/DAZ при выборе
   в спеке. В DAZ это пропс, не фигура. Provenance обязателен: модель, `seed`,
   путь к референсу, качество (`draft`/`final`/`best`).
6. **VRAM-дисциплина:** генерация всегда пакетом (все `seed` за один запуск воркера),
   без пинг-понга «генерация → вопрос к LLM → генерация». Перед запуском воркера
   LLM-станция выгружается через диспетчер VRAM.
7. **Лицензии и ответственность:** проверяйте лицензию выбранного бэкенда в реестре;
   студенческие лицензии 3ds Max не годятся для коммерческих ассетов; сгенерированные
   по чужим фото брендированные объекты — не для распространения; пользователь самостоятельно
   несёт полную ответственность за соблюдение EULA стороннего ПО.
8. **Ассеты DAZ** (`.duf`, морфы, dForce, купленная одежда) в репозиторий не попадают:
   лицензия MIT их не покрывает (правило №7 из общего списка сохраняется).
