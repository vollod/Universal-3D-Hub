# T-128 — `GenerateObjectFromImageAsync`, DAZ static prop и лицензии в `README.md`

- **База:** `341fd84` (`main` HEAD)
- **Файлы:** `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`, `Scripts/daz_live_exec.dsa`, `README.md`
- **Статус:** `awaiting_windows_verify`

## Что сделано
1. **`Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`:**
   - Добавлен сквозной двухфазный метод `GenerateObjectFromImageAsync`:
     - Фаза 1 (пустой `specPathToExecute`): вызывает `ImageTo3dService.BuildPlanSpecAsync` и возвращает `i23d_spec.json` со статусом `awaiting_confirmation` без запуска воркера.
     - Фаза 2 (передан `specPathToExecute`): при `confirmApproved == true` вызывает `ImageTo3dService.ApproveAndSaveSpec`, затем `ImageTo3dService.ExecutePlanSpecAsync`, после чего маршрутизирует статический ассет:
       - `Blender` — `reconstruct_and_clean_mesh`;
       - `Max3ds` — при `.glb`/`.gltf` сначала Blender `reconstruct_and_clean_mesh`, затем `import_reconstructed_asset`;
       - `DAZ` — при `.glb`/`.gltf` сначала Blender `reconstruct_and_clean_mesh`, затем `import_static_prop` (честно как статический пропс, не фигура);
       - `Unreal` / `Unity` / `ModKit` — очистка в Blender и экспорт FBX через `ExportStationFbxAsync` с предупреждением, что правки делаются в Blender/3ds Max.
   - Добавлен приватный хелпер `TryReadJsonStringField` для безопасного извлечения `selectedMeshPath` / `bakedDiffusePath`.
2. **`Scripts/daz_live_exec.dsa` (строго ES5):**
   - Добавлены `dazNodeExistsInListEs5`, `setDazControlFloatSafeEs5`, `runImportStaticPropAction` и зарегистрированы алиасы `import_static_prop`, `import_reconstructed_prop`, `i23d_import_prop` внутри существующего блока `beginUndo()` / `acceptUndo()` / `cancelUndo()`.
   - Импортирует `.fbx`/`.obj` (отклоняет `.glb`/`.gltf` с честной ошибкой), выравнивает нижнюю центральную точку bbox к `(0, floorY, 0)` (`+Y up`, cm) и `setOrigin(new DzVec3(0, floorY, 0))`, применяет Iray `Base Color` и карты текстур (`Diffuse`/`Normal`/`Roughness`/`Metallic`) через существующие хелперы `setMaterialColorProp`/`setMaterialTextureProp`.
3. **`README.md`:**
   - Добавлен раздел **«Лицензии стороннего ПО и ответственность»**: границы лицензии MIT, ассеты DAZ (`.duf`/морфы/dForce), запрет использования студенческих лицензий (3ds Max Education) для коммерции, статус сгенерированных объектов как статических пропсов и ответственность пользователя за EULA и авторские права.

## Проверка
- Linux: строгий ES5-линтер и проверка баланса скобок `Scripts/daz_live_exec.dsa` (`0` нарушений, `brace=0, paren=0`), валидность `handoff/STATE.json`, `git apply --check --ignore-whitespace handoff/tasks/T-128/diff.patch`.
- Windows: `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1` в `D:\AAUniversal3DHub_GitHub\Universal3DHub`.
