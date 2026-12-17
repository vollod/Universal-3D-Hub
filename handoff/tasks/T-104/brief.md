# T-104 — Unity Editor: `capture_qa_views`, `export_fbx` и `validate_unity_asset`

- **Статус:** `done` (проверено на Windows: `verify.ps1 STATUS: PASS`, `250/250` тестов)
- **База:** `0f1f980`
- **Целевой файл:** `Scripts/UnityLiveBridge.cs`
- **Патч относительно `0f1f980`:** `handoff/tasks/T-104/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-104/diff.patch`)

## Цель
Добавить в `Scripts/UnityLiveBridge.cs` **без добавления команды `exec`**:
1. **`action = "capture_qa_views"`** (`CaptureQaViews` + `ComputeUnityQaBounds`):
   - создание скрытой временной `Camera` (`HideFlags.HideAndDontSave`), рендер 4 ракурсов (`front`, `side_r`, `back`, `top_3q`) через `RenderTexture` → `Texture2D.ReadPixels` → `EncodeToPNG()` в `outputDir`;
   - учёт осей Unity (`+Y up`, `+Z forward`, `unitScaleCm = 100.0`);
   - гарантированное восстановление `RenderTexture.active` и удаление временных `GameObject`, `RenderTexture`, `Texture2D` через `UnityEngine.Object.DestroyImmediate` в `finally`.
2. **`action = "export_fbx"`** (`ExportFbxViaReflection` + `FindUnityFbxExporterType`):
   - поиск `UnityEditor.Formats.Fbx.Exporter.ModelExporter` через reflection (`AppDomain.CurrentDomain.GetAssemblies()`);
   - понятный структурированный ответ при отсутствии пакета (`packageMissing: true`, `requiredPackage: "com.unity.formats.fbx"`);
   - вызов `ExportObjects` / `ExportObject` с `Undo.IncrementCurrentGroup()` / `Undo.CollapseUndoOperations(undoGroup)` и восстановлением `Selection.objects` в `finally`.
3. **`action = "validate_unity_asset"`** (`ValidateUnityAsset`):
   - проверка `SkinnedMeshRenderer` (`sharedMesh`, `bones`, `rootBone`), `Animator` / Humanoid `Avatar` (`isValid`, `isHuman`, `ModelImporter.animationType`), `Missing Scripts` (`GameObjectUtility.GetMonoBehavioursWithMissingScriptCount`), а также пустых слотов и розовых/битых шейдеров (`Hidden/InternalErrorShader`, `!shader.isSupported`).

## Критерии приёмки
1. В `Scripts/UnityLiveBridge.cs` полностью отсутствует команда `exec`.
2. `dotnet build Universal3DHub/Universal3DHub.sln -c Release`, `dotnet test Universal3DHub/Universal3DHub.sln -c Release` и `pwsh tools/verify.ps1` завершаются со статусом `STATUS: PASS`.
