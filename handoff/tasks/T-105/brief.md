# T-105 — C# Матрица `StationCapabilities` и fallback через Blender headless

- **Статус:** `done` (проверено на Windows: `verify.ps1 STATUS: PASS`, `250/250` тестов)
- **База:** `0f1f980`
- **Целевые файлы:**
  - `Universal3DHub/Universal3DHub/Models/StationCapabilities.cs`
  - `Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`
- **Патч относительно `0f1f980`:** `handoff/tasks/T-105/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-105/diff.patch`)

## Цель
1. Создать модель `StationCapabilities` для всех 6 станций (`DAZ`, `Blender`, `Max3ds`, `ModKit`, `Unreal`, `Unity`):
   - флаги `SupportsExec`, `SupportsDirectExportFbx`, `SupportsCaptureQaViews`, `SupportsDirectSceneQa`, `SupportsBlenderHeadlessFallback`;
   - координатные оси и масштаб (`UpAxis`, `ForwardAxis`, `UnitScaleCm`, `NormalConvention`, `TransportMode`, `BlenderFallbackExportAction`);
   - методы `ForStation(NodeType)`, `ForContext(CopilotContext)`, `All` и `FormatPromptSummary()`.
2. Добавить в `LiveBridgeService.cs`:
   - проверку `SupportsExec` в `ExecuteInLiveEditorAsync` (запрет `exec` для `Unity`/`ModKit`);
   - унифицированные маршрутизаторы `CaptureStationQaViewsAsync`, `ExportStationFbxAsync`, `ValidateStationSceneQaAsync`, `ExecuteStationStructuredActionAsync`;
   - правило `ShouldFallbackToBlenderHeadless` и прозрачный fallback через Blender headless (`--background`, `ExecuteBlenderHeadlessAsync`), если станция не поддерживает операцию напрямую (`ModKit`, `ValidateStationSceneQaAsync` для `Max3ds`/`Unreal`), если в Unity отсутствует `com.unity.formats.fbx` (`packageMissing`), либо если живой мост недоступен при наличии `BlenderHeadlessContext` (`SceneBlendPath` / `SeedFbxPath`).

## Критерии приёмки
1. `dotnet build Universal3DHub/Universal3DHub.sln -c Release` и `dotnet test Universal3DHub/Universal3DHub.sln -c Release` завершаются без ошибок.
2. `pwsh tools/verify.ps1` возвращает `STATUS: PASS`.
