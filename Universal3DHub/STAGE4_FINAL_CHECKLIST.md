# Этап 4 (Финальный) — Чек-лист сборки и полного тестирования Universal 3D Hub

Данный документ объединяет финальную проверку всех четырех этапов:
- **Этап 1:** Двусторонний контракт костей `bone_mapping.json` (v1.1.0) + `bone_mapping_spec.md`
- **Этап 2:** Каркас C# `.NET 9.0 WPF` (маршрутизатор `PipelineRouter`, `LocalAiService`, выгрузка VRAM)
- **Этап 3:** Рабочие 3D-скрипты и текстурный конвейер (`blender_worker.py`, `max_worker.py`, `max_manual_open.py`, `daz_bridge.dsa`, `TexturePipelineService`)
- **Этап 4:** Интерактивный 3D-Копилот (`AiCopilotView`), Живой мост (`LiveBridgeService` + плагины), локальная база знаний `Docs/` и кнопка **«Скопировать полный отчет об ошибке»**

---

## 1. Сборка и структура выходной папки (Visual Studio 2026)

1. Откройте `Universal3DHub/Universal3DHub.sln` в **Visual Studio 2026** (конфигурация `Debug` или `Release`, платформа `x64` / `Any CPU`).
2. Нажмите **Собрать решение (`Ctrl+Shift+B`)** и убедитесь, что сборка завершилась с **0 ошибок**.
3. Откройте выходную папку сборки (`bin\Debug\net9.0-windows\` или `bin\Release\net9.0-windows\`) и проверьте, что автоматически скопировались:
   - `bone_mapping.json`
   - папка `Scripts\` (7 файлов: `blender_worker.py`, `max_worker.py`, `max_manual_open.py`, `daz_bridge.dsa`, `blender_live_addon.py`, `max_live_listener.py`, `daz_live_exec.dsa`)
   - папка `Docs\` (3 файла: `modkit_rules.md`, `api_examples_ref.txt`, `bone_mapping_spec.md`)
4. Запустите `Universal3DHub.exe` и во вкладке **«3D-Копилот (AI) и Живой мост»** убедитесь, что отображается строка:
   `Docs: 3 (modkit_rules.md, api_examples_ref.txt, bone_mapping_spec.md)`.
5. Откройте **«Настройки...»** → проверьте пути к `Blender`, `3ds Max`, `DAZ Studio`, эталонным FBX телам Zoi (`ZoiFemaleBodyFbxPath`, `ZoiMaleBodyFbxPath`, `ZoiBaseSkeletonFbxPath`), адреса моделей LM Studio / Ollama и порты Live Bridge (`17346` для Blender, `17347` для 3ds Max).

---

## 2. Подключение и проверка «Живого моста» (Live Command Bridge)

### 2.1 Blender 4.2 – 5.x (`Scripts/blender_live_addon.py`)
1. Откройте Blender → **Edit → Preferences → Add-ons → Install from Disk...**
2. Выберите `Scripts/blender_live_addon.py`, поставьте галочку **Universal 3D Hub: Live Command Bridge**.
3. В 3D-вьюпорте нажмите клавишу **`N`** → перейдите на вкладку **3D Hub** → нажмите **Запустить Live Bridge** (порт `17346`).
4. В окне **Universal 3D Hub** нажмите **«Проверить мосты»** — статус должен показать `Blender: ON`.

### 2.2 Autodesk 3ds Max 2024+ (`Scripts/max_live_listener.py`)
1. Откройте 3ds Max → **Scripting → Run Script...** (или перетащите в окно вьюпорта) файл `Scripts/max_live_listener.py`.
2. Убедитесь, что в Max Listener появилось сообщение `3ds Max Live Listener started on 127.0.0.1:17347`.
3. В окне **Universal 3D Hub** нажмите **«Проверить мосты»** — статус должен показать `Max: ON`.

### 2.3 DAZ Studio (`Scripts/daz_live_exec.dsa`)
1. **Интерактивный режим (Watch):** запустите `Scripts/daz_live_exec.dsa` внутри DAZ Studio (через Script IDE или Content Library) при отсутствии ожидающей команды — откроется компактное окно **Universal 3D Hub — DAZ Live Bridge Watch**. Статус в C# сменится на `DAZ: Watch`.
2. **Режим очереди / CLI (`Queue`):** даже без открытого окна Watch, отправка кода создаст `daz_command.json` в `%LOCALAPPDATA%\Universal3DHub\LiveBridge\` и автоматически запустит `daz_live_exec.dsa`.

---

## 3. Тестирование 3D-Копилота (AI), скриншотов (F9 / Ctrl+Shift+F9) и Undo

1. **Контекстный запрос к базе Docs/:**
   - Выберите контекст **ModKit** и спросите: *«Какие требования к корневой кости, коллизиям статики и упаковке PBR-текстур для inZOI ModKit?»*
   - Убедитесь, что ИИ отвечает на русском языке с точным цитированием правил `root (0,0,0)`, `UCX_`, `UV1`, `T_<Name>_D`, `T_<Name>_N` (DirectX), `T_<Name>_ORM`.
2. **Захват скриншота активного окна для VLM:**
   - Переключитесь в окно Blender (или DAZ / 3ds Max / ModKit) и нажмите глобальную горячую клавишу **`Ctrl+Shift+F9`** (либо находясь в программе выберите контекст **Blender** и нажмите кнопку **«Скриншот окна (F9)»**).
   - Убедитесь, что над полем ввода появилась миниатюра захваченного окна с разрешением.
   - Отправьте вопрос с прикрепленным скриншотом — убедитесь, что запрос ушел на `VlmModelName` (`image_url` PNG Base64).
3. **Исполнение кода с безопасным Undo:**
   - Выберите контекст **Blender** и попросите копилота: *«Напиши короткий Python-скрипт для Blender, который создаст тестовый куб размером 0.2 м и назовет его Hub_Test_Cube»*.
   - Под блоком кода нажмите зеленую кнопку **«Выполнить в 3D-редакторе»**.
   - Убедитесь, что в Blender появился объект `Hub_Test_Cube`, в окне чата выведен результат выполнения, а нажатие **`Ctrl+Z` (Undo)** в самом Blender чисто откатывает это действие одним шагом (`Universal3DHub AI Command`).
   - Повторите аналогичный тест для **3ds Max** (`pymxs` + `Ctrl+Z`) и **DAZ Studio** (`.dsa` + `Ctrl+Z`).

---

## 4. Сквозной тест производственного маршрута (End-to-End Pipeline)

1. В левой панели **Universal 3D Hub** выберите пресет **DAZ → Blender → AI → Max → ModKit** (или **DAZ → Blender → ModKit**).
2. Заполните `AssetName`, `AssetType` (`Clothing`), укажите тестовый FBX (или исходник из DAZ) и папку текстур (содержащую Albedo, Normal OpenGL и Roughness/Metallic/AO).
3. Нажмите **«Запустить маршрут»**:
   - Перед запуском 3D-пакетов проверьте в журнале, что `LocalAiService` освобождает VRAM (`keep_alive=0` / `lms unload --all`).
   - Проверьте в `Staging/<JobId>/`:
     - сформирован `manifest.json` с полями `Direction`, `MaterialSlots`, `UnmappedBones`, `PreviewRenders`;
     - `blender_worker.py` перенес веса, выполнил `Limit Total = 4` + `Normalize All`, пересчитал оси/A-позу, сгенерировал 3 превью-рендера и экспортировал FBX без корневой ноды `Armature`;
     - `TexturePipelineService` сгенерировал `Textures_UE5/T_<Asset>_D.png`, `T_<Asset>_N.png` (инверсия G-канала), `T_<Asset>_ORM.png`;
     - на шаге `Manual` для 3ds Max нажатие **«Продолжить»** подхватывает экспортированный WIP FBX;
     - на финале `ModKitAdapter` копирует готовый FBX и PBR-текстуры в `Outbox/<AssetName>/`.

---

## 5. Проверка инструмента отладки («Скопировать полный отчет об ошибке»)

1. В нижней правой панели **«Ошибки CLI (StandardError) и диагностика»** нажмите красную кнопку **«Скопировать полный отчет об ошибке»**.
2. Вставьте содержимое буфера обмена в любой текстовый редактор и убедитесь, что в одном структурированном отчете присутствуют:
   - заголовок конфигурации (OS, .NET, статус Twist/Pectoral/VRAM);
   - полный актуальный **`manifest.json`** последнего запуска;
   - накопленные **ошибки CLI (`StandardError`)**;
   - полный **журнал выполнения шагов C#**;
   - последняя ошибка **3D-Копилота / Live Bridge** (при наличии).
