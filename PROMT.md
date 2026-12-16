# PROMT.md — Мастер-промт и пошаговый план доработки Universal 3D Hub (DAZ Studio + Blender)

> **Назначение документа:** единая инструкция для последовательной разработки проекта несколькими ИИ-агентами по очереди через репозиторий <https://github.com/vollod/Universal-3D-Hub> с учётом жёстких дневных лимитов токенов/сообщений.
> **Область доработки:** ТОЛЬКО **DAZ Studio** и **Blender** (+ общее ядро Копилота, `LiveBridgeService`, `ContextLoaderService`, `AppSettings`, `Docs/skills/`, `Universal3DHub.Tests`).
> **Исключено из доработки:** `3ds Max` (`max_*`), `inZOI ModKit` (`ModKitAdapter`), `Unreal Engine 5` (`ue5_*`, `UnrealAdapter`), `Unity` (`UnityLiveBridge.cs`, `UnityAdapter`) — **не трогать** и не ломать их интерфейсы.

---

## 1. Инструкция для ИИ-агента (читать в начале каждой сессии)

Вы подключаетесь к проекту **Universal 3D Hub** (C# `.NET 9.0 WPF`, Win64 + `Python bpy` для Blender 4.2–5.2 + `DAZ Script ES5` для DAZ Studio 4.x). Владелец проекта передаёт работу между разными ИИ-моделями через GitHub: одна сессия делает **1 небольшой атомарный шаг**, фиксирует состояние в файлах контроля, после чего владелец загружает изменения на GitHub, и следующий агент продолжает с места остановки.

### Обязательный порядок работы в каждом шаге
1. **Прочитайте состояние проекта** перед любыми правками:
   - `AGENTS.md` и `handoff/PROTOCOL.md` — правила обмена и санкции;
   - `handoff/STATE.json` — текущий замок очереди (`task`, `turn`, `base`, `round`, `bounces`);
   - `handoff/ROADMAP.md` и `handoff/KNOWN-ISSUES.md` — актуальная очередь и открытые сбои;
   - `logs/build.txt` (если создан локально после последнего прогона `verify.ps1`);
   - последний `handoff/tasks/<ID>/brief.md` и `diff.patch` (если шаг в работе).
2. **Проверьте очередь хода (`handoff/STATE.json`):**
   - если `turn = "gemini"` — готовьте патч строго по формату из `handoff/PROTOCOL.md` §5 (`## ПЛАН`, `## ПАТЧ`, `## ПРОВЕРКА`, `## РИСКИ`) опираясь только на `handoff/tasks/<ID>/bundle.md` (или открытые исходники репозитория);
   - если вы работаете как агент с доступом к файлам (`turn = "agent"` или владелец явно поручил вам следующий шаг после пуша) — примените/внесите изменения для **одной** задачи (или одного подшага), соберите и проверьте проект.
3. **Готовьте минимальный контекст передачи (для защиты от лимитов):**
   - `handoff/tasks/<ID>/brief.md` — **10–20 строк**: цель, критерии приёмки, ограничения (чего нельзя делать);
   - `handoff/tasks/<ID>/files.txt` — только реально затрагиваемые файлы и диапазоны строк;
   - `python tools/make_bundle.py <ID>` — автоматически собирает `context.md` (исходники + контракты `PipelineManifest`, `CopilotModels`, `bone_mapping_spec.md` + интерфейсы мостов) и `bundle.md`;
   - `diff.patch` (`python tools/make_bundle.py <ID> --diff <BASE_SHA>`) — последний сделанный шаг;
   - `logs/build.txt` — фактический вывод `pwsh tools/verify.ps1` (`PASS` / `FAIL`).
4. **Завершение шага (до исчерпания дневного лимита!):**
   - прогоните проверку (`pwsh tools/verify.ps1` или минимум `py_compile` + JSON/XML валидацию, если `.NET SDK` недоступен в облачной среде, явно отметив это в отчёте);
   - обновите `handoff/STATE.json`, `handoff/ROADMAP.md`, `handoff/KNOWN-ISSUES.md` и папку `handoff/tasks/<ID>/` для следующего агента.

---

## 2. Главные правила и запреты (КРИТИЧНО)

### Правило №1 — Не выдумывать API (главная защита от галлюцинаций)
- Ссылайтесь **только** на существующие классы, методы и строки формата `file:line`, которые вы реально прочитали в `context.md` или в файлах репозитория.
- Для **Blender 4.2–5.2 (`bpy`)**:
  - запрещён удалённый `mesh.use_auto_smooth`;
  - для анимаций в Blender 4.4–5.x учитывать **Slotted Actions** (см. `Scripts/blender_live_addon.py:465-518` и `Docs/skills/creative_animation_timeline.md`);
  - учитывать переключение `OBJECT` / `POSE` / `EDIT` mode и обязательный `bpy.ops.ed.undo_push(...)`.
- Для **DAZ Studio 4.x (`DAZ Script`)**:
  - **строго ES5**: никаких `let`, `const`, стрелочных функций `=>`, шаблонных строк `` `...` ``, деструктуризации и default-параметров;
  - перед изменением сцены вызывать `beginUndo()`, по завершении `acceptUndo("...")` (или `cancelUndo()` при ошибке);
  - учитывать, что DAZ Script зависим от UI (`dForce` и часть диалогов не всегда работают в чистом headless-режиме — тяжёлую геометрию, булевы операции, сшивку швов и подгонку слоёв переносить в **Blender**).
- Для **локальной ИИ-модели (8 ГБ VRAM)**:
  - не пытаться заставлять LLM генерировать сырой OBJ/FBX текст или облако вершин вручную;
  - локальная модель должна вызывать **детерминированные JSON-инструменты / рецепты** (`agent_tool`) и оценивать результат через VLM по рендерам.

### Что можно менять, а что КАТЕГОРИЧЕСКИ НЕЛЬЗЯ
| Разрешено менять (в рамках текущей задачи `brief.md`) | Категорически ЗАПРЕЩЕНО |
|---|---|
| `Scripts/blender_live_addon.py`, `Scripts/blender_worker.py` | Менять `bone_mapping.json` (1 МБ, 9 профилей) без отдельной задачи и теста на обратимость |
| `Scripts/daz_live_exec.dsa`, `Scripts/daz_bridge.dsa` | Класть в репозиторий или промпты ассеты DAZ (`.duf`, морфы, dForce-пресеты, платную одежду) — лицензия MIT не покрывает |
| `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`, `ContextLoaderService.cs`, `LocalAiService.cs` | Ломать и рефакторить `max_*`, `ue5_*`, `UnityLiveBridge.cs`, `MaxAdapter`, `ModKitAdapter`, `UnrealAdapter`, `UnityAdapter` |
| `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs`, `Models/AppSettings.cs`, `Models/PipelineManifest.cs`, `Models/CopilotModels.cs` | Ставить `Topmost="True"` на `MainWindow` или ломать `AutoYieldTo3DEditor` (`HWND_BOTTOM`) и `FloatingCommandWindow` |
| `Docs/skills/*.md`, `Docs/daz_agent_api_ref.txt`, `Docs/api_examples_ref.txt` | Использовать `double.NaN` в `AppSettings` (ломает `System.Text.Json`, только `double?`) |
| `Universal3DHub/Universal3DHub.Tests/*.cs` | Вставлять ключи, токены (`AO_LOCAL_API_KEY`) и пути с личными данными в промпты/логи |
| `handoff/**`, `tools/**`, `PROMT.md` | Менять несколько несвязанных подсистем в одном патче («попутные улучшения») |

---

## 3. Точка отсчёта: что УЖЕ сделано в проекте (актуальная база)

Следующий агент обязан опираться на уже готовые модули (не переписывать их заново):

1. **Ядро WPF и UX для работы рядом с DAZ/Blender:**
   - `MainWindow.xaml` / `MainWindow.xaml.cs`: переключатель **«Не перекрывать 3D»** (`AutoYieldTo3DEditor` — уводит главное окно в `HWND_BOTTOM`), режим **«Мини-чат»** (`IsCompactMode`), уменьшенная панель CLI-ошибок (`Height="95"`) с `GridSplitter`, увеличенные поля команд (`Height="120"`, `Ctrl+Enter`).
   - `Views/FloatingCommandWindow.xaml` / `.xaml.cs`: независимое перетаскиваемое окно команд (`Topmost="True"`, только ввод, `Отправить`, `Стоп`, `Скриншот F9`, кнопка возврата `Hub`, сохранение позиции через `double? FloatingCommandLeft/Top`).
   - `Models/AppSettings.cs`: пути **2 личных библиотек DAZ** (`DazCustomLibrary1Dir`, `DazCustomLibrary2Dir`), порты мостов, профиль VRAM 8 ГБ (`UnloadModelBeforeHeavy3DStep`).
   - `Services/WindowCaptureService.cs`: захват активного окна 3D-редактора (в т.ч. по `F9` / `Ctrl+Shift+F9`, исключая окна самого `Universal3DHub`).
2. **Агентный цикл Копилота и база знаний:**
   - `ViewModels/AiCopilotViewModel.cs`: стриминг SSE, кнопка `Стоп`, автосохранение истории в `copilot_history.json`, цикл `RunAgentLoopAsync` (`L918`, пока захардкожен `maxIterations = 5`!).
   - `Services/ContextLoaderService.cs`: подгрузка `Docs/` (19 файлов, 15 скиллов в `Docs/skills/`), сериализация `CreativeContext` с `UnsafeRelaxedJsonEscaping` (`L19-24`), эстафета между станциями (`HandoffHistory`).
   - `Models/PipelineManifest.cs`: контракт `CreativeContextState` (`CurrentGoal`, `AppliedMorphsAndShapeKeys`, `AnimationAndPoseNotes`, `MaterialAndLightingEdits`, `RemainingTasks`).
3. **Уже реализованный Live Bridge DAZ Studio (`Scripts/daz_live_exec.dsa` + `Services/LiveBridgeService.cs`):**
   - Двусторонняя очередь `%LOCALAPPDATA%\Universal3DHub\LiveBridge` + отвязанный запуск CLI (`cmd /c start "" /min`, окно heartbeat 30с).
   - Готовые actions в `daz_live_exec.dsa`:
     - `inspect_scene` (`L168`) — узлы, до 60 свойств/морфов, материалы, кости и ключи выделенной фигуры, `App.getPluginMgr()`;
     - `search_morphs` (`L253`) — быстрый поиск морфов прямо в памяти сцены;
     - `search_library` (`L342`) — поиск `.duf/.dsa/.dhdm` с приоритетом `DazCustomLibrary1Dir`/`2` (лимит 4000 файлов / 6с);
     - `set_morphs` (`L531`) — пакетное изменение свойств/морфов с `beginUndo()/acceptUndo()`;
     - `load_and_fit` (`L583`) — загрузка `.duf` и `setFollowTarget`;
     - `pose_and_keyframe` (`L631`) — вращение/перемещение костей + ключи на 30 FPS;
     - `import_3d_file` (`L706`) — импорт FBX/OBJ/BVH;
     - `exec` (`L743+`) — произвольный ES5-код с Undo.
4. **Уже реализованный Live Bridge и воркер Blender (`Scripts/blender_live_addon.py` + `Scripts/blender_worker.py`):**
   - TCP `127.0.0.1:17346` (`blender_live_addon.py` v1.5.0, 802 строки) + `undo_push`.
   - Готовые actions в `blender_live_addon.py`: `inspect_scene` (`L114`), `limit_weights_and_normalize` (`L240`), `cleanup_bone_suffixes` (`L271`), `ensure_uv1_lightmap` (`L307`), `import_fbx` (`L338`), `export_unity_fbx` (`L383`), `list_addons` (`L413`), `set_shape_keys` (`L423`), `pose_bone_keyframe` (`L465`), `assign_pbr_material` (`L519`), `exec`.
   - В `blender_worker.py` (1351 строка): ремаппинг скелетов `Genesis 1–9` (`bone_mapping.json v3.0.0`), выравнивание осей `Y-Up ↔ Z-Up` (`L302`), коррекция A/T-позы (`L517`), `autofit_clothing_to_zoi_reference` (`L853`), `extract_and_save_material_specs` (`L1025`), `render_vlm_previews` (`L1109`).
5. **Инфраструктура тестирования и передачи задач:**
   - `Universal3DHub/Universal3DHub.Tests/` (xUnit: `BoneMappingServiceTests`, `ContextLoaderAndCopilotTests`, `LocalAiParsingTests`, `TexturePipelineServiceTests`).
   - `tools/verify.ps1`, `tools/make_bundle.py`, `tools/apply_answer.py`, `.github/workflows/verify.yml`, `handoff/`.
   - **Открытая проблема `KI-1` (`T-001`):** тест `BoneMappingServiceTests.ResolveEffectiveBoneMap_ToDaz_MapsCanonicalBackToGenesis` падает из-за расхождения `hip` vs `pelvis` (очередь сейчас на `T-001`, `turn = gemini`).

---

## 4. Целевые возможности, которые нужно реализовать (только DAZ + Blender)

1. **Автономное моделирование локальной ИИ-моделью в Blender:** создание и модификация геометрии (одежды, обуви, аксессуаров, украшений, предметов/мебели, недостающих частей тела и крыльев/хвостов) через параметрические операции `bmesh`, примитивы, модификаторы (`Subsurf`, `Solidify`, `Mirror`, `Boolean`, `Shrinkwrap`, `Displace`, `Bevel`) и деформацию по вершинным группам с самопроверкой по рендерам.
2. **Полная анимация от позы A до позы Б (`pose_to_pose`):** переходы на 30 FPS с брейкдаунами, плавными кривыми, фиксацией опорных точек (стопы/руки без скольжения и проваливания под пол).
3. **Морфинг по заданным условиям (`morph_by_condition`):** умный подбор и комбинация морфов/Shape Keys под словесное или числовое условие (пропорции, мимика, возраст, анатомия, кривые на таймлайне) с защитой от разрушения морфов и выходов за допустимые пределы.
4. **Одевать и раздевать модели с подгонкой (`dress_undress_and_fit`):** работа с одеждой, нижним бельём, обувью (включая каблук и высоту стопы), аксессуарами и украшениями — инвентаризация слоёв на персонаже, снятие/скрытие, загрузка из личных библиотек DAZ и многослойная подгонка без просвечивания кожи.
5. **Смена текстуры, материала и цвета (`material_texture_swap`):** изменение цвета (Tint/HSV/Hex), параметров PBR/Iray (матовость, металл, стекло, кожа, ткань, свечение) и подмена файлов текстур на выбранных объектах/слотах: тело, одежда, бельё, обувь, аксессуары, украшения, предметы, мебель.
6. **Конвертация модели одного поколения Genesis в другой (`convert_genesis`):** перенос персонажей, морфов/Shape Keys, весов и одежды между `Genesis 1 / 2 / 3 / 8 / 9` в связке DAZ ↔ Blender.
7. **Преобразование модели одного вида в гибридную/фэнтези-форму (`transform_species_hybrid`):** сборка и риггинг существ по описанию — **мужчина → кентавр** (торс человека + тело лошади с 4 ногами), **женщина → фея с крыльями**, **гарпия** (лицо/торс женщины + птичьи крылья и лапы/когти), **нага/ламия** (верх женщины + нижняя часть змеи), включая стыковку мешей, сглаживание шва, перенос весов и объединение скелета.
8. **Смысловое позирование относительно объектов сцены (`semantic_pose_in_scene`):** команды уровня *«посади модель на стул»*, *«сделай мостик»*, *«ляг на диван»* — с реальным расчётом габаритов (bounding box) мебели и пола, контактом таза/спины/стоп/ладоней, без левитации и проваливания сквозь геометрию.

---

## 5. Пошаговая дорожная карта доработок (маленькие шаги)

> **Принцип нарезки:** каждый шаг = **1 изолированный патч** (желательно 1–3 файла), помещается в одну короткую сессию ИИ и проверяется автотестом / `tools/verify.ps1`. **Не перепрыгивать через зависимости, если не пройдены базовые шаги!**
> **Связь с `handoff/ROADMAP.md` (`T-001`–`T-019`):** инфраструктурные задачи `T-004` (декларативные JSON-рецепты) и `T-006` (Blender `--background` для тяжёлых операций) из `handoff/ROADMAP.md` являются базой перед массовыми вызовами Фазы C (`T-012`–`T-019`); `T-007` расширяется в `T-016`, `T-008` — в `T-018`, а `T-009` (локальная генерация PBR-текстур SD/Flux) выполняется в последнюю очередь после `T-015`.

### Фаза A — Зелёный базовый контур и фундамент агента

#### Шаг `T-001` — Закрыть `KI-1` (`hip` vs `pelvis` в `bone_mapping.json`) *(уже в работе, `turn=gemini`)*
- **Цель:** привести `ToDaz` к единому каноническому имени корневой кости и сделать `dotnet test` 100% зелёным.
- **Файлы:** `handoff/tasks/T-001/brief.md`, `bone_mapping.json`, `Scripts/blender_worker.py:810`, `Universal3DHub.Tests/BoneMappingServiceTests.cs`.
- **Приёмка:** `pwsh tools/verify.ps1` полностью зелёный (19/19 тестов), обратимость `toModKit ↔ toDaz` не нарушена.

#### Шаг `T-011` — Надёжное обновление комплектных скриптов (`SyncBundledScripts`)
- **Проблема сейчас:** `AppSettings.SyncBundledScriptsIfMissing()` (`AppSettings.cs:82-95`) копирует скрипты только если файла нет, поэтому обновления `daz_live_exec.dsa` и `blender_live_addon.py` из GitHub не попадают в рабочую папку пользователя.
- **Файлы:** `Universal3DHub/Universal3DHub/Models/AppSettings.cs`, `Universal3DHub.Tests/`.
- **Сделать:** сравнивать SHA256/размер комплектного скрипта (DAZ/Blender) и обновлять с созданием резервной копии `.bak` в `Backups/`, если пользовательский файл отличается; добавить юнит-тест.
- **Приёмка:** новый тест проверяет обновление устаревшего скрипта и сохранение `.bak`; `verify.ps1` зелёный.

#### Шаг `T-005` — Конфигурируемый лимит шагов агента и защита от зацикливания
- **Проблема сейчас:** в `AiCopilotViewModel.cs:920` стоит жёсткое `const int maxIterations = 5` — для сценариев «найти одежду + одеть + подогнать + поправить цвет + проверить рендер» 5 итераций недостаточно.
- **Файлы:** `Models/AppSettings.cs`, `ViewModels/AiCopilotViewModel.cs`, `Views/SettingsWindow.xaml`, `Universal3DHub.Tests/`.
- **Сделать:** вынести `MaxCopilotAgentSteps` в `AppSettings` (по умолчанию `14`, диапазон `5..30`) + детектор повтора одинакового вызова `agent_tool` дважды подряд с одинаковыми аргументами (чтобы агент не крутился вхолостую и не сжигал лимит).
- **Приёмка:** настройка сохраняется в JSON, цикл уважает лимит, дублирующий вызов прерывается информативной подсказкой агенту; `verify.ps1` зелёный.

---

### Фаза B — «Глаза», индекс библиотеки DAZ и геометрические датчики (QA)

#### Шаг `T-010` — Быстрый индекс личных библиотек DAZ (`daz_library_index.json`)
- **Проблема сейчас:** `searchContentLibrary` (`Scripts/daz_live_exec.dsa:342`) обходит диск подстрокой (запрос `ear` находит `footwear.duf`, лимит 4000 файлов отсекает часть библиотеки).
- **Файлы:** `Services/DazLibraryIndexService.cs` (новый), `Services/LiveBridgeService.cs`, `ViewModels/AiCopilotViewModel.cs`, `Universal3DHub.Tests/`.
- **Сделать:** индексировать на стороне C# (асинхронно, в кэш `%LOCALAPPDATA%\Universal3DHub\daz_library_index.json`) только папки `DazCustomLibrary1Dir` и `DazCustomLibrary2Dir` (или явные каталоги), извлекая токены пути, категорию (`clothing`, `underwear`, `shoes`, `hair`, `accessories`, `jewelry`, `pose`, `morph`, `prop`, `furniture`, `creature`), поколение (`G1..G9`) и пол; поиск по словам (не подстрокам!) с ранжированием. Инструмент `search_library` сначала бьёт в индекс (< 20 мс), и лишь при пустом индексе — в `daz_live_exec.dsa`.
- **Приёмка:** тест поиска проверяет, что `ear` не возвращает `footwear.duf` и корректно фильтрует по `category` / `generation`.

#### Шаг `T-002` — Авто-рендер 4 ракурсов и VLM-самопроверка агента
- **Проблема сейчас:** скриншоты снимаются вручную через `F9`; автономный агент слеп.
- **Файлы:** `Scripts/blender_live_addon.py`, `Scripts/daz_live_exec.dsa`, `Services/LiveBridgeService.cs`, `ViewModels/AiCopilotViewModel.cs`, `Universal3DHub.Tests/`.
- **Сделать:**
  - `T-002a`: добавить в `blender_live_addon.py` action `render_qa_views` (быстрый Workbench/Eevee-рендер 4 ракурсов `front`, `side_r`, `back`, `top_3q` в папку `Staging/.../qa_*.png`, без перегрузки 8 ГБ VRAM, ~1–2 сек).
  - `T-002b`: добавить `capture_qa_views` в `daz_live_exec.dsa` (быстрый OpenGL/Viewport capture с 2–4 ракурсов активной камеры) и инструмент Копилота `render_qa_check`, который при включённой VLM-модели прикрепляет коллаж/ракурсы к следующему шагу оценки.
- **Приёмка:** при вызове `render_qa_views` формируются PNG с предсказуемыми путями; `verify.ps1` зелёный.

#### Шаг `T-003` — Геометрические валидаторы результата (`validate_scene_qa`)
- **Цель:** дать ИИ точные числа вместо догадок.
- **Файлы:** `Scripts/blender_live_addon.py`, `Scripts/daz_live_exec.dsa`, `Services/LiveBridgeService.cs`, `ViewModels/AiCopilotViewModel.cs`, `Universal3DHub.Tests/`.
- **Сделать:** action `validate_scene_qa` в Blender:
  - проверка `unmappedBones == 0` и `NaN`/`Inf` в матрицах и костях;
  - проверка пустых слотов материалов (`len(mesh.data.materials) == 0` или материал без узлов);
  - быстрый `mathutils.bvhtree.BVHTree` чек пересечений между слоями (`body` vs `clothing`/`underwear`, или персонаж vs `furniture`) с отчётом глубины проникновения и проблемной зоны (`chest`, `pelvis`, `thigh`, `feet`);
  - проверка касания опорной плоскости (`min_z` стоп vs `Z=0` или поверхность опоры).
- **Приёмка:** `validate_scene_qa` возвращает структурированный JSON со списком замечаний; юнит-тест парсера/контракта проходит.

---

### Фаза C — Новые детерминированные инструменты DAZ + Blender (по 1 задаче за шаг)

#### Шаг `T-012` — Параметрическое моделирование локальной ИИ-моделью в Blender
> Разбить на 2 подшага, чтобы не раздувать `blender_live_addon.py`:
- **`T-012a` (Геометрия и модификаторы — `blender_modeling`):**
  - В `blender_live_addon.py` (вынести хелперы в отдельный модуль `Scripts/blender_ops_modeling.py` или чистые функции внутри аддона с проверкой импорта!) добавить структурированные actions:
    - `create_primitive_part` (куб, цилиндр, сфера, тор, плоскость, кривая Безье с `bevel_depth` — для ремней, колец, рогов, крыльев, мебели/пропсов, в заданной позиции/размере и привязкой к кости или объекту);
    - `edit_mesh_bmesh` (масштаб/смещение/экструзия/сглаживание/пропорциональная деформация выбранного региона по `bbox` или `vertex_group`, `bisect` с удалением половины);
    - `add_or_apply_modifier` (`SUBSURF`, `SOLIDIFY`, `MIRROR`, `BEVEL`, `SHRINKWRAP`, `BOOLEAN`, `DISPLACE`, `LATTICE`, `DATA_TRANSFER` — строго с проверкой наличия Shape Keys перед деструктивным apply!).
- **`T-012b` (Скилл и цикл моделирования `Docs/skills/creative_modeling_blender.md`):**
  - Описать для локальной модели алгоритм «черновик → модификаторы → `render_qa_views` → `validate_scene_qa` → правка формы» + подключить в `ContextLoaderService.cs`.
- **Приёмка:** `py_compile`, проверка вызова actions, unit-тест подгрузки скилла в `ContextLoaderAndCopilotTests`.

#### Шаг `T-013` — Морфинг по заданным условиям (`morph_by_condition`)
- **Цель:** чтобы ИИ уверенно менял тело/лицо/пропорции в DAZ и Blender по словесному условию (например: «сделай атлетическую фигуру, заостри уши, но не ломай грудную клетку под броней»).
- **Файлы:** `Scripts/daz_live_exec.dsa`, `Scripts/blender_live_addon.py`, `Services/ContextLoaderService.cs`, `Docs/skills/creative_morphs_shapekeys.md`, `Universal3DHub.Tests/`.
- **Сделать:**
  - В `daz_live_exec.dsa`: расширить `searchNodeMorphs` (`L253`) фильтрацией по пути категории (`Shapes/`, `Pose Controls/`, `Expressions/`) и вернуть список текущих ненулевых морфов (`get_active_morphs`); в `set_morphs` добавить опцию `clampToLimits: true` и ключевание морфов по кадрам `frame`.
  - В `blender_live_addon.py`: в `set_shape_keys` добавить поддержку поиска по подстрокам/синонимам, клэмпинг `slider_min..slider_max`, режим `reset_others` и ключевание `keyframe_insert("value", frame=...)`.
- **Приёмка:** DAZ ES5-синтаксис корректен, `py_compile` ок, тесты на промпт и JSON-контракт зелёные.

#### Шаг `T-014` — Одевать, раздевать и подгонять одежду, бельё, обувь, аксессуары, украшения
> Разбить на 2 подшага:
- **`T-014a` (DAZ слои и управление гардеробом — `daz_wardrobe`):**
  - В `Scripts/daz_live_exec.dsa`: добавить action `wardrobe_action`:
    - `list_attached_items` — вернуть всё надетое на фигуру (одежда, бельё, обувь, волосы, аксессуары, украшения, дочерние пропсы на костях) с классификацией по имени/типу;
    - `remove_or_hide_items` — снять (`Scene.removeNode`) или скрыть (`setVisible(false)`) по точному имени или категории (`underwear`, `clothing`, `shoes`, `accessories`, `jewelry`, `all_clothing`);
    - `equip_and_fit` — загрузить найденный через `T-010` ассет (`.duf`), выполнить `setFollowTarget`, автоподгонку к текущему поколению и компенсацию высоты пола при надевании обуви на каблуке.
- **`T-014b` (Blender послойная подгонка — `fit_clothing_layers`):**
  - В `Scripts/blender_live_addon.py` / `blender_worker.py`:
    - настройка слоёв с приоритетом `body → underwear → clothing → armor/accessories → jewelry/shoes`;
    - применение `Shrinkwrap` (`OUTSIDE` с настраиваемым `offset`, например `0.002–0.006` м для белья/верхней одежды), `Data Transfer` весов от тела/предыдущего слоя и `Corrective Smooth`;
    - жесткое крепление (`rigid_bone_attach`) для украшений/аксессуаров/очков/серёг к целевой кости (`head`, `neck_01`, `hand_l/r`) вместо искажения `Shrinkwrap`-ом!
    - запуск `validate_scene_qa` для проверки, что кожа не просвечивает сквозь одежду.
- **Приёмка:** оба подшага работают с `Undo`, не разрушают Shape Keys, проходят `verify.ps1`.

#### Шаг `T-015` — Смена текстуры, материала и цвета (персонаж, одежда, обувь, украшения, мебель)
> Разбить на 2 подшага:
- **`T-015a` (Blender `material_texture_swap`):**
  - Расширить `assign_pbr_material` (`Scripts/blender_live_addon.py:519`) до полноценного `material_texture_swap`:
    - фильтрация цели по объекту (`body`, `clothing`, `shoes`, `jewelry`, `furniture`), имени слота или шаблону (`*skin*`, `*leather*`, `*sofa*`);
    - смена базового цвета (`#RRGGBB` или RGBA), `Metallic`, `Roughness`, `IOR`, `Emission`, пресетов материалов (`skin`, `silk`, `denim`, `gold`, `silver`, `wood`, `fabric`, `glass`);
    - загрузка/подмена карт текстур (`diffusePath`, `roughnessPath`, `metallicPath`, `normalPath`, авто-переключение `Non-Color` для Normal/Roughness/Metallic) без поломки UV и прочих слотов;
    - автообновление `materials_spec.json`, если есть активная папка задачи.
- **`T-015b` (DAZ `set_surface_material`):**
  - В `Scripts/daz_live_exec.dsa`: добавить action `set_surface_material`:
    - точечный или массовый подбор поверхностей (`DzMaterial`) выбранной фигуры/одежды/обуви/украшения/мебели;
    - изменение цвета (`Diffuse Color` / `Base Color`), `Glossy Roughness` / `Metallicity`, `Cutout Opacity` (прозрачность/кружево/стекло), смена файла текстуры (`DzImageMgr`) или применение локального material-пресета `.duf` через `getContentMgr().openFile(...)` с предварительным выделением нужного узла и поверхностей!
- **Приёмка:** меняет только указанные слоты, сохраняет `Undo`, проходит `verify.ps1`.

#### Шаг `T-016` — Полная анимация `pose_to_pose` + IK и опора стоп/рук (`T-007`)
- **Цель:** плавная анимация перехода от позы A к позе B без «плывущих» стоп и рывков.
- **Файлы:** `Scripts/blender_live_addon.py`, `Scripts/daz_live_exec.dsa`, `Docs/skills/creative_animation_timeline.md`, `Universal3DHub.Tests/`.
- **Сделать:**
  - В Blender (`pose_to_pose_animate`): приём списка ключевых поз `{ frame, label?, bones: { name: [rx, ry, rz] }, rootLocation?, ikConstraints? }`, установка 30 FPS, вставка ключей (учёт **Slotted Actions** в Blender 4.4–5.2), настройка интерполяции (`BEZIER`/`AUTO_CLAMPED`), опциональный IK-пиннинг стоп/кистей и коррекция высоты таза по контакту стопы с полом/опорой на каждом ключевом кадре.
  - В DAZ (`pose_and_keyframe`, `daz_live_exec.dsa:631`): поддержка последовательности поз `frames: [...]` с очисткой/сбросом диапазона, интерполяцией TCB/Linear и выравниванием фигуры по `Y=0` (если включён `keepFeetOnFloor`).
- **Приёмка:** минимум 2 контрольных кадра + промежуточный переход проверяются инспекцией ключей; `verify.ps1` зелёный.

#### Шаг `T-017` — Смысловое позирование в сцене (`semantic_pose_in_scene`: стул, диван, мостик)
- **Цель:** посадить модель на стул, положить на диван, поставить в мостик с опорой на реальные габариты сцены.
- **Файлы:** `Scripts/blender_live_addon.py`, `Scripts/daz_live_exec.dsa`, `Docs/skills/creative_posing_mirror.md`, `Services/ContextLoaderService.cs`.
- **Сделать:**
  - В Blender и DAZ добавить action `inspect_scene_spatial` (точное `world_bbox` всех объектов/мебели в сцене: `min/max X,Y,Z`, центр, высота верхней грани, например сиденье стула/спинка/подушка дивана, плюс контактные зоны тела: таз, пятки, лопатки, ладони).
  - В Blender добавить параметрический постановщик/солвер `fit_pose_to_surface` (`mode`: `sit_on_object`, `lie_on_object`, `bridge_on_floor`, `stand_on_surface`), который автоматически вычисляет смещение корневой кости `pelvis`/`hip` и углы сгиба бёдер/коленей/торса/рук относительно `targetObject` + запускает `validate_scene_qa` на отсутствие проваливания в мебель, а затем передаёт в DAZ или рендерит в VLM для финальной правки.
- **Приёмка:** модель садится на произвольный стул/диван по его `bbox` без прохождения меша сквозь сиденье; `verify.ps1` зелёный.

#### Шаг `T-018` — Кросс-поколенческая конвертация Genesis ↔ Genesis (`convert_genesis`, расширяет `T-008`)
- **Цель:** перенос модели и одежды между поколениями `Genesis 1 / 2 / 3 / 8 / 9`.
- **Файлы:** `Scripts/blender_worker.py`, `Scripts/blender_live_addon.py`, `Services/BoneMappingService.cs`, `Docs/skills/daz_cross_gen_clothing.md`, `Universal3DHub.Tests/`.
- **Сделать:**
  - Добавить прямой профиль перехода `SourceGenesis -> InzoiBase -> TargetGenesis` (либо прямую таблицу кросс-маппинга `G1..G9 <-> G1..G9` через канонический словарь `BoneMappingService` без порчи существующих правил `ToModKit`/`ToDaz`!).
  - В Blender: автоматическое приведение углов T-Pose (`G1–G3`) ↔ A-Pose (`G8–G9`), `Apply Pose as Rest Pose` с сохранением Shape Keys, перенос весов и подгонка одежды/обуви на целевое поколение + экспорт обратно в DAZ.
- **Приёмка:** юнит-тесты маппинга всех пар `G3↔G8`, `G8↔G9`, `G2↔G8` зелёные; `verify.ps1` зелёный.

#### Шаг `T-019` — Преобразование вида модели в гибридное существо (`transform_species_hybrid`: кентавр, фея, гарпия, нага)
> Разбить на 2 подшага (самая сложная геометрическая задача — выполнять только после Фаз A и B!):
- **`T-019a` (Контракт и рецепты гибридов `HybridCreatureSpec`):**
  - В `Docs/skills/creative_proportions_fantasy.md` и новом JSON/словаре профилей (в `Docs/` или `Models/`) описать стандартные схемы сборки:
    - `centaur` (верх человека от талии `spine_01`/`abdomenLower` + корпус лошади без шеи/головы, сшивка по поясному кольцу, `pelvis` связан с конским туловищем);
    - `fairy_winged` (человек + левое/правое крыло, привязанные к `spine_03`/`chest` с собственной цепочкой костей `wing_l_1..N`, `wing_r_1..N`);
    - `harpy` (верх/лицо женщины + птичьи крылья вместо/поверх рук и птичьи ноги/когти от бедра/колена с авто-коррекцией длины до `Z=0`);
    - `naga_lamia` (верх женщины до талии/бёдер + змеиное туловище/хвост с цепочкой костей `tail_01..tail_12`, начинающейся от `pelvis`).
- **`T-019b` (Blender-сборщик `assemble_hybrid_creature`):**
  - В `Scripts/blender_live_addon.py` (вынесенный модуль `Scripts/blender_ops_hybrid.py`) реализовать детерминированные операции:
    1. обрезка ненужных зон исходных мешей (по `vertex_group` / `bone` / плоскости разреза `cut_z` или `cut_plane`, удаляя человеческие ноги у кентавра/змеи или конскую голову);
    2. выравнивание масштаба и стыковочного кольца (совмещение границ `seam_ring_a` и `seam_ring_b`, `bridge_edge_loops` или `Voxel/Shrinkwrap + smooth seam` только в узкой полосе стыка, **не трогая лицо и сохранённые Shape Keys!**);
    3. объединение арматур (`join_armatures` + перепривязка родителя к `spine_01`/`pelvis`/`chest`) и мягкий `Data Transfer` весов на зоне шва;
    4. `render_qa_views` + `validate_scene_qa` для проверки разрывов и веса вершин.
- **Приёмка:** все 4 архетипа собираются без оторванных мешей и с корректным скиннингом; `verify.ps1` зелёный.

---

## 6. Чеклист передачи смены между агентами (перед завершением лимита)

Каждый ИИ-агент перед тем, как сказать пользователю «лимит заканчивается / шаг готов к заливке на GitHub», **обязан** выполнить:
1. Проверить статус сборки и тестов (`pwsh tools/verify.ps1`), записать результат (`PASS` / `FAIL` + ключевые строки) в `logs/build.txt` и `handoff/KNOWN-ISSUES.md`.
2. Обновить `handoff/STATE.json`:
   - указать завершённую/следующую `task` (например `"T-011"`);
   - переключить `turn` (`"agent"` ↔ `"gemini"`);
   - зафиксировать текущий `base` SHA, `round`, `bounces` и короткий `comment`.
3. Подготовить папку следующей задачи `handoff/tasks/<NEXT_ID>/`:
   - `brief.md` (10–20 строк: цель, критерии приёмки, ограничения);
   - `files.txt` (минимальный список файлов + диапазоны строк);
   - прогнать `python tools/make_bundle.py <NEXT_ID>` (чтобы сразу был готов `context.md`, `bundle.md` и `diff.patch`).
4. Кратко сообщить владельцу:
   - что именно сделано и какие файлы изменены;
   - зелёный/красный статус `verify.ps1`;
   - точную команду для следующего агента на новой сессии:
     > *«Скачай проект с https://github.com/vollod/Universal-3D-Hub, прочитай `PROMT.md`, `AGENTS.md`, `handoff/STATE.json` и выполни задачу `<NEXT_ID>` из `handoff/tasks/<NEXT_ID>/brief.md`»*.
