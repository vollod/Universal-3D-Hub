# Пошаговый чек-лист проверки Этапа 2 (Universal3DHub · .NET 9.0 WPF)

## 1. Сборка в Visual Studio 2026 / .NET 9 SDK (Windows 10 x64)
1. Скачайте архив проекта из веб-приложения и распакуйте его (либо скопируйте папку `Universal3DHub` и файлы `bone_mapping.json` / `bone_mapping_spec.md` рядом).
2. Откройте `Universal3DHub/Universal3DHub.sln` в **Visual Studio 2026** (конфигурация `Debug | Any CPU` или `Release | Any CPU`, Target: `net9.0-windows`, `win-x64`) или выполните в терминале:
   ```powershell
   cd Universal3DHub
   dotnet build Universal3DHub.sln -c Release
   ```
3. Убедитесь, что сборка прошла с **0 ошибок**, а `bone_mapping.json` автоматически скопировался в выходную папку `bin/Release/net9.0-windows/win-x64/`.

---

## 2. Проверка настроек и эталонных мешей Zoi
1. Запустите `Universal3DHub.exe` и откройте **«Настройки...»**.
2. На вкладке **«Программы и Workspace»** проверьте пути к `DAZStudio.exe`, `blender.exe`, `3dsmax.exe`, `3dsmaxbatch.exe`, папке `Workspace`, папке `Scripts` и `bone_mapping.json`.
3. На вкладке **«Эталонные меши Zoi и Риггинг»**:
   * Задайте пути к `ZoiFemaleBodyFbxPath`, `ZoiMaleBodyFbxPath` и `ZoiBaseSkeletonFbxPath`.
   * Проверьте значения по умолчанию:
     * `Принудительно сливать Twist в родителя` = **выкл.** (по умолчанию Twist 1:1).
     * `Сохранять грудные кости 1:1` = **выкл.** (по умолчанию `l/rPectoral` сливаются в `spine_05`).
4. На вкладке **«Локальный ИИ и VRAM»** нажмите **«Проверить подключение ИИ»** (при запущенном LM Studio / Ollama на `http://localhost:1234/v1`) и убедитесь в статусе `OK`.
5. Нажмите **«Сохранить»** — строка сводки вверху главного окна должна обновить статус опций.

---

## 3. Проверка двустороннего конструктора маршрутов и `manifest.json`
1. Выберите пресет **«Пресет: DAZ → Blender → AI → Max → ModKit»**, переключите шаг `DAZ` или `Blender` в `Manual` (клик по кнопке режима в строке шага), нажмите **«Запустить маршрут»**.
2. Убедитесь, что:
   * В `Workspace\Job_<timestamp>\` создался `manifest.json`, содержащий `boneMappingPath`, `referenceMeshes` и `riggingOptions`.
   * При отсутствии скриптов Этапа 3 (`daz_worker.dsa` / `blender_worker.py`) в режиме `Auto` ошибка CLI корректно отображается в панели **«Ошибки CLI (StandardError)»** и копируется кнопкой **«Скопировать лог ошибки»**.
   * В режиме `Manual` маршрут ставится на паузу (`WaitingForUser`), внизу справа появляется оранжевая кнопка **«Продолжить»**, а при нажатии — маршрут идет к следующему шагу.
3. Переключите пресет на **«ModKit → Blender → AI → DAZ»** и проверьте автоматическую смену направления (`ToDaz`) и скелетов (`InzoiBase → Genesis8Female`).
