# T-107 — C# Интеграция инструментов в `AiCopilotViewModel` и `ContextLoaderService`

- **Статус:** `awaiting_windows_verify`
- **База:** `409b0d8` (`409b0d82e985ff8001e4261090907472348cd495`)
- **Целевые файлы:**
  - `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs`
  - `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs`
- **Патч относительно `409b0d8`:** `handoff/tasks/T-107/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-107/diff.patch`)

## Цель
1. В `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs`:
   - подмешивать в системный промпт `StationCapabilities.ForContext(context)?.FormatPromptSummary()` **только активной станции** (без дампа лишних станций и при `General` ничего лишнего не добавлять);
   - документировать в `AppendAgentToolsPrompt` новые/расширенные `agent_tool` по профилю активной станции: `export_station_fbx`, `capture_qa_views` (с алиасом `render_qa_check`), `validate_unity_asset` (в профиле Unity, без `exec`), обновлённый `prepare_modkit_package` (с `modkit_qa_report.json`) и `validate_scene_qa`.
2. В `Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs`:
   - расширить `capture_qa_views` (и алиас `render_qa_check`) на все 6 станций через `LiveBridgeService.CaptureStationQaViewsAsync` (с VLM-коллажем 2x2 и прозрачным Blender headless fallback);
   - унифицировать `validate_scene_qa` через `LiveBridgeService.ValidateStationSceneQaAsync`;
   - зарегистрировать `validate_unity_asset` (маршрутизация в `NodeType.Unity`, без `exec`), `export_station_fbx` / `export_fbx` (через `LiveBridgeService.ExportStationFbxAsync`) и обновить `prepare_modkit_package` на прямой вызов `_modKitAdapter.PrepareModKitPackageAsync(..., liveBridgeService: _liveBridge)` с возвратом QA-отчёта `modkit_qa_report.json`.

## Критерии приёмки
1. `dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64` и `dotnet test Universal3DHub/Universal3DHub.sln -c Release` завершаются без ошибок и предупреждений.
2. `pwsh tools/verify.ps1` возвращает `STATUS: PASS`.
