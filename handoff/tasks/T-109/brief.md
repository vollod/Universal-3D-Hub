# T-109 — Юнит-тесты `StationCapabilities`, ModKit QA и ES5-линтер для DAZ

- **Статус:** `awaiting_windows_verify`
- **База:** `409b0d8` (`409b0d82e985ff8001e4261090907472348cd495`)
- **Целевые файлы:**
  - `Universal3DHub/Universal3DHub.Tests/StationCapabilitiesAndModKitTests.cs`
  - `Universal3DHub/Universal3DHub.Tests/DazScriptEs5LinterTests.cs`
- **Патч относительно `409b0d8`:** `handoff/tasks/T-109/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-109/diff.patch`)

## Цель
1. `StationCapabilitiesAndModKitTests.cs`:
   - проверить матрицу `StationCapabilities` для всех 6 станций (оси, масштаб, конвенция нормалей, запрет `exec` в Unity/ModKit);
   - проверить `ShouldFallbackToBlenderHeadless` и фильтр `StationCapabilities` только для активной станции в `ContextLoaderService`;
   - проверить `ModKitAdapter.PrepareModKitPackageAsync` (DirectX Y-инверсия `_N`, `_ORM`, POT, коллизии `UCX_`, `UV1`, лимит весов `<= 4` и запись `modkit_qa_report.json`);
   - проверить маршрутизацию `validate_unity_asset` и валидацию параметров `export_station_fbx` в `AiCopilotViewModel`.
2. `DazScriptEs5LinterTests.cs`:
   - автоматический тест-линтер строгого ES5 для `Scripts/*.dsa` (запрет `let`, `const`, `=>`, шаблонных строк `` `...` `` вне комментариев и строковых литералов) + проверка отсутствия команды `exec` в `Scripts/UnityLiveBridge.cs`.

## Критерии приёмки
1. `pwsh tools/verify.ps1` возвращает `STATUS: PASS` (0 warnings, 0 errors, все тесты зелёные).
