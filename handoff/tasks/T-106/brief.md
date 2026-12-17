# T-106 — C# Конвейер `prepare_modkit_package` и `modkit_qa_report.json`

- **Статус:** `awaiting_windows_verify`
- **База:** `0f1f980`
- **Целевой файл:** `Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs`
- **Патч относительно `0f1f980`:** `handoff/tasks/T-106/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-106/diff.patch`)

## Цель
Добавить в `Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs`:
1. **`PrepareModKitPackageAsync`** (`prepare_modkit_package`) по `Docs/modkit_rules.md`:
   - при доступности Blender headless (`LiveBridgeService.IsBlenderHeadlessAvailable`) прогон: `cleanup_bone_suffixes`, `limit_weights_and_normalize` (`<= 4` + `Normalize All`), `ensure_uv1_lightmap` (`UV1`) и `export_modkit_fbx` в `ModKitProjectsDir/<CleanAsset>/<CleanAsset>.fbx`;
   - аудит FBX и контекста сцены: целевой скелет `InzoiBase`, наличие корневой кости `root` и её координат `(0,0,0)`, отсутствие обёртки `Armature`, проверка `UV1`, поиск коллизий `UCX_<MeshName>` (обязательных для `AssetType.StaticProp` при `RequireUcxCollisionForStaticProp`), проверка имён и числа слотов материалов (`<= 5`, латиница без пробелов);
   - автоматическая конвертация и аудит PBR-текстур через `TexturePipelineService.ProcessForModKit` (`_D`, DirectX `_N` с Y-инверсией, `_ORM`, `_M`) и проверка степеней двойки `512..4096`;
   - сохранение структурированного **`modkit_qa_report.json`** в папку пакета ModKit (и дублирование в `Outbox/Job_<JobId>/`).
2. Сохранение обратной совместимости `ImportFromWorkspaceAsync` через вызов `PrepareModKitPackageAsync`.

## Критерии приёмки
1. `dotnet build Universal3DHub/Universal3DHub.sln -c Release` и `dotnet test Universal3DHub/Universal3DHub.sln -c Release` завершаются без ошибок.
2. `pwsh tools/verify.ps1` возвращает `STATUS: PASS`.
