# Очередь задач

Порядок — приоритет. Задача берётся в работу только когда `handoff/STATE.json` свободен.
Оценки — в человеко-днях Агента, без учёта ожидания ответов Gemini.
Детальные требования по шагам для **DAZ Studio и Blender** см. в корневом **`PROMT.md`**.

## В работе

- Текущий подшаг **T-012b** завершён (ожидает прогона `pwsh tools/verify.ps1` на Windows); следующий кандидат по плану — **T-013** (условный морфинг `morph_by_condition` в DAZ и Blender).

## Выполнено (ожидает прогона `pwsh tools/verify.ps1` на Windows)

- **T-012b** — Скилл и VLM-цикл параметрического моделирования (`Docs/skills/creative_modeling_blender.md` с циклом «черновик → модификаторы → `render_qa_views` → `validate_scene_qa` → правка» и защитой Shape Keys, подключение в `ContextLoaderService.cs`, обновление `ContextLoaderAndCopilotTests.cs` и тест в `BlenderModelingOpsTests.cs`).

## Проверено и закрыто (`verify.ps1` `STATUS: PASS`)

- **T-012a** — Параметрическое моделирование ИИ-моделью в Blender (`Scripts/blender_ops_modeling.py`: `create_primitive_part`, `edit_mesh_bmesh`, `add_or_apply_modifier` с защитой Shape Keys и без `use_auto_smooth`), диспетчеризация в `Scripts/blender_live_addon.py`, подсказки в `ContextLoaderService.cs` и 4 теста в `BlenderModelingOpsTests.cs` (`verify.ps1`: 99/99).

- **T-008** — Кросс-поколенческая посадка одежды (`shrinkwrap + transfer weights + corrective smooth`): действие `fit_clothing_cross_gen` в `Scripts/blender_live_addon.py` (`SHRINKWRAP` с защитой Shape Keys, перенос весов `DATA_TRANSFER` + `KDTree` fallback, привязка `ARMATURE` и `limitWeights`, `CORRECTIVE_SMOOTH`, замер пересечений `BVHTree` до/после), расширение рецепта `fit_clothing` в `PipelineRecipeService.cs`, подсказки в `ContextLoaderService.cs` и 12 тестовых кейсов в `CrossGenClothingTests.cs` (`verify.ps1`: 95/95).

- **T-007** — IK и контакты стоп для `pose_to_pose`: 2-костный IK ног с калибровкой полюса колена и запеканием ключей (`apply_foot_ik_contacts` в `Scripts/blender_live_addon.py`), расширение рецепта `pose_to_pose` (`footContacts`, `pinFeet`, `pinMode`, `soleOffsetZ`, `denseSampleStep`) в `PipelineRecipeService.cs`, подсказки в `ContextLoaderService.cs` и 11 тестовых кейсов в `PoseFootIkTests.cs` (`verify.ps1`: 83/83).

- **T-006** — Blender headless как основной исполнитель (`--background`), DAZ — только ассеты и экспорт: CLI-раннер в `Scripts/blender_live_addon.py`, `PreferBlenderHeadless` (`AppSettings.cs` / `SettingsWindow.xaml`), маршрутизация и fallback в `LiveBridgeService.cs`, проброс контекста `.blend`-сцены в `AiCopilotViewModel.cs`, разделение ролей в `ContextLoaderService.cs` и 8 тестов в `BlenderHeadlessTests.cs` (`verify.ps1`: 72/72).
- **T-004** — Детерминированные JSON-рецепты пайплайна (`pose_to_pose`, `fit_clothing`, `morph_by_condition`, `material_swap`, `convert_model`): добавлены `Models/PipelineRecipeModels.cs` и `Services/PipelineRecipeService.cs`, интеграция `run_recipe` + авто-QA (`validate_scene_qa` и при необходимости `render_qa_check`) в `AiCopilotViewModel.cs`, подсказки в `ContextLoaderService.cs` и юнит-тесты в `PipelineRecipeServiceTests.cs` (`verify.ps1`: 64/64).
- **T-003** — Геометрические QA-валидаторы `validate_scene_qa` в `Scripts/blender_live_addon.py` (`unmappedBones`, `NaN`/`Inf` матриц, пустые материалы, `BVHTree` клиппинг с зоной тела, контакт со стопами) и `Scripts/daz_live_exec.dsa` + парсер `ParseSceneQaReport` и инструмент Копилота `validate_scene_qa` + тесты в `QaRenderAndCaptureTests.cs` (`verify.ps1`: 50/50).
- **T-002** — Авто-рендер 4 ракурсов `render_qa_views` (`Scripts/blender_live_addon.py`, Workbench) и `capture_qa_views` (`Scripts/daz_live_exec.dsa`, OpenGL), склейка коллажа 2×2 в `WindowCaptureService.ComposeQaCollageFromFiles` и инструмент Копилота `render_qa_check` с авто-отправкой в `VlmModelName` + тесты в `QaRenderAndCaptureTests.cs` (`verify.ps1`: 48/48).
- **T-010** — Быстрый асинхронный C#-индексатор личных библиотек DAZ `DazLibraryIndexService` (`daz_library_index.json`), токенный поиск без подстрочных ложных срабатываний (`ear` не находит `footwear`/`headwear`), фильтры `category`/`generation`/`gender`, интеграция в `LiveBridgeService.SearchDazLibraryAsync` и `AiCopilotViewModel`, тесты в `DazLibraryIndexServiceTests.cs` (`verify.ps1`: 44/44).
- **T-005** — Конфигурируемый лимит шагов агента `AppSettings.MaxCopilotAgentSteps` (14, диапазон `5..30`, поле в `SettingsWindow.xaml`) + защита от зацикливания `agent_tool` (`BuildAgentToolSignature`, `EvaluateConsecutiveToolCall`) + тесты в `ContextLoaderAndCopilotTests.cs` (`verify.ps1`: 40/40).
- **T-001** — корневая кость `hip` vs `pelvis` в `bone_mapping.json` (Вариант A + `.001+` в `Scripts/blender_worker.py` + `bone_mapping_spec.md` + тест обратимости для 9 профилей).
- **T-011** — надёжное обновление комплектных скриптов `AppSettings.SyncBundledScripts` со сравнением SHA256 и резервной копией `.bak` в `Backups/Scripts/` + `AppSettingsScriptSyncTests.cs`.

## Дальше

| ID | Задача | Зачем | Оценка |
|---|---|---|---|
| T-009 | Генеративные текстуры (SD/Flux локально) с проверкой PBR-карт | последнее по важности: сначала стабильный пайплайн | 5–8 |
| T-013 | Условный морфинг (`morph_by_condition`) в DAZ и Blender | поиск по категориям, клэмпинг пределов, ключи морфов и защита Shape Keys от `Decimate`/`Remesh` | 2–3 |
| T-014 | Одевать / раздевать и подгонять слои (одежда, бельё, обувь, аксессуары, украшения) в DAZ + Blender | послойный стек `Shrinkwrap` + жёсткое крепление украшений к костям + высота каблука (подшаги `T-014a`/`T-014b`) | 4–6 |
| T-015 | Смена текстур, материалов и цвета (персонаж, одежда, бельё, обувь, аксессуары, украшения, мебель) | точечное изменение слотов, цветов и PBR/Iray-карт без поломки остальных поверхностей (подшаги `T-015a`/`T-015b`) | 3–4 |
| T-016 | Полная анимация `pose_to_pose` от позы A до позы Б (30 FPS, брейкдауны, удержание стоп/рук) | плавные переходы с опорой на пол и поддержкой Slotted Actions 4.4–5.2 (расширение `T-007`) | 3–4 |
| T-017 | Смысловое позирование в сцене (`semantic_pose_in_scene`: стул, диван, мостик) | инспекция `world_bbox` мебели и расчёт контактов без левитации и проваливания сквозь сиденье | 3–5 |
| T-018 | Конвертация моделей и одежды Genesis ↔ Genesis (`G1`–`G9`) | перенос скелета, A/T-позы, весов и Shape Keys между поколениями DAZ в Blender ↔ DAZ (расширение `T-008`) | 4–5 |
| T-019 | Преобразование вида модели (`transform_species_hybrid`: кентавр, фея, гарпия, нага/змея) | обрезка и сшивка мешей на стыке, перенос весов, объединение арматур и 4-ракурсный QA (подшаги `T-019a`/`T-019b`) | 6–8 |

## Правила ведения

- Одна задача — один патч — один коммит.
- Задача без критериев приёмки в работу не берётся.
- Если задача расползлась больше чем на 3 круга — её надо резать.
