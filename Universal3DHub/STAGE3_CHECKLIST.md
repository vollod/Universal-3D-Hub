# Пошаговый чек-лист боевого теста переноса первой модели (Этап 3)

## 1. Подготовка перед запуском
1. Пересоберите решение `Universal3DHub/Universal3DHub.sln` в Visual Studio 2026 (`Ctrl+Shift+B`) — все 4 скрипта из папки `Scripts/` (`blender_worker.py`, `max_worker.py`, `max_manual_open.py`, `daz_bridge.dsa`) автоматически скопируются в выходную директорию и при первом запуске попадут в вашу `ScriptsDirectory`.
2. Откройте **«Настройки...»** в `Universal3DHub`:
   * Проверьте пути к `DAZStudio.exe`, `blender.exe` (4.2+), `3dsmax.exe`, `3dsmaxbatch.exe`, `ModKitProjectsDir`.
   * Проверьте пути к эталонам `ZoiFemaleBodyFbxPath`, `ZoiMaleBodyFbxPath`, `ZoiBaseSkeletonFbxPath`.
   * Убедитесь, что опция **«Авто-конвертация текстур в PBR UE5»** включена.

---

## 2. Тест №1 (Прямой перенос одежды DAZ → Blender → LocalAI → 3ds Max → ModKit)
1. Откройте сцену с **Genesis 8 Female** и одеждой (например, курткой или платьем) в **DAZ Studio**, выделите предмет одежды (или фигуру) во вьюпорте.
2. В `Universal3DHub` выберите:
   * Тип ассета: `Clothing`
   * Направление: `ToModKit` (`Genesis8Female → InzoiBase`)
   * Пресет: **«Пресет: DAZ → Blender → AI → Max → ModKit»**
   * Шаг `DAZ` можно оставить `Auto` (тихий экспорт через `daz_bridge.dsa`) или `Manual` (для проверки скрытия ресниц/бровей и `SubD=0`).
3. Нажмите **«Запустить маршрут»**.
4. **Контроль шага `DAZ`:**
   * В `Workspace\Job_<id>\current.fbx` должен появиться FBX без ресниц/бровей и морфов, а рядом (или в `Textures\`) — собранные текстуры `.fbm`.
5. **Контроль шага `Blender`:**
   * `blender_worker.py` в логе должен вывести: выравнивание осей (`Z-Up`), дельту A-позы (`локоть +19.78°, бедро -5.45°`), слияние весов (включая `l/rPectoral -> spine_05`), `Limit Total = 4`, генерацию 3 скриншотов в `Job_<id>\Previews\` и экспорт без обертки `Armature` (`root` в `0,0,0`).
6. **Контроль шага `LocalAI`:**
   * Если запущен LM Studio / Ollama с VLM-моделью, ИИ получит `manifest.json` + 3 рендера и вернет JSON-вердикт (`approve` или корректирующий `bpy`/`pymxs`-скрипт).
7. **Контроль шага `3dsMax [Manual]`:**
   * Автоматически откроется 3ds Max со сценой `current.fbx` (в сантиметрах) и замороженным X-Ray слоем `Zoi_Reference_Mannequin`.
   * В Listener выполните `HubExportWip()` (или экспортируйте вручную в `current.fbx`) и нажмите **«Продолжить»** в окне WPF.
8. **Контроль шага `ModKit`:**
   * `TexturePipelineService` автоматически сконвертирует текстуры в `T_<AssetName>_D.png`, `T_<AssetName>_N.png` (DirectX Y-invert) и `T_<AssetName>_ORM.png`.
   * В папке `ModKitProjectsDir\<AssetName>\` появятся готовый `<AssetName>.fbx` и `Textures\T_*.png`.
   * Импортируйте FBX в **inZOI ModKit** и убедитесь, что корень называется `root` (без `Armature`), скелет привязан корректно и карта нормалей/ORM отображается без инвертированного рельефа.

---

## 3. Тест №2 (Статичный проп с коллизией UCX_ и UV1)
1. Задайте тип ассета `StaticProp`, укажите исходный FBX и маршрут `Blender [Auto] → ModKit [Auto]`.
2. Убедитесь, что в итоговом FBX появился меш `UCX_<MeshName>` без материалов, сгенерирована вторая UV-карта `UV1_Lightmap` и все нормали вывернуты наружу.

---

## 4. Тест №3 (Обратный маршрут `ToDaz`: ModKit → Blender → DAZ)
1. Нажмите пресет **«ModKit → Blender → AI → DAZ»** (`InzoiBase → Genesis8Female`).
2. Проверьте, что `blender_worker.py` корректно сворачивает `258` доп. костей Zoi, удаляет `17` IK/Interaction костей, разворачивает оси `-90°` по X в `Y-Up` и `daz_bridge.dsa` импортирует ассет обратно в DAZ Studio без диалогов.
