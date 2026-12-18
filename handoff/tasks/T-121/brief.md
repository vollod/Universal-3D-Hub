# T-121 — C# Диспетчер VRAM-бюджета и progress/heartbeat долгих команд

- **Цель:** Обеспечить гарантированную выгрузку LLM/VLM перед тяжёлыми шагами Unreal Engine 5 / DAZ Studio Iray при включённом профиле 8–12 ГБ VRAM и отслеживание `progress`/`heartbeat` долгих команд без ложных таймаутов во всех мостах (**TCP**, **DAZ FileQueue**, **Blender headless**).

## Что реализовано

1. **`Universal3DHub/Universal3DHub/Services/LocalAiService.cs`:**
   - Добавлены типы диспетчера VRAM-бюджета: `VramWorkloadKind`, `VramUnloadResult`, `VramBudgetSnapshot` и событие `VramUnloadCompleted`.
   - Реализована классификация тяжёлых операций `ClassifyHeavyWorkload`, `IsHeavyUe5OrDazIrayStep`, `RequiresPreStepVramUnload` и `IsConstrainedVramProfile` (профиль 8–12 ГБ VRAM на базе `UnloadModelBeforeHeavy3DStep` / `UnloadAiBeforeSdGeneration`).
   - В `EvaluateAndGenerateScriptAsync`, `SendCopilotChatAsync` и `StreamCopilotChatAsync` добавлен учёт активности модели (`MarkModelInferenceActivity`), сбрасывающий флаг выгруженной VRAM сразу после инференса LLM/VLM.
   - Добавлены `PrepareVramForHeavyStepAsync` и `UnloadVramWithReportAsync` (с потокобезопасным `SemaphoreSlim` и дедупликацией только при подтверждённом пустом состоянии без нового инференса):
     - повторная попытка и разбор ответа для `CustomUnloadEndpointUrl` (AgentOrchestrator `/v1/unload`);
     - опрос активных моделей Ollama `GET /api/ps` → `keep_alive = 0` → повторная проверка `/api/ps` для подтверждения освобождения VRAM;
     - проверка загруженных моделей LM Studio `/api/v0/models` и выгрузка через `lms unload --all` с повтором при транзиентном сбое.

2. **`Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`:**
   - Добавлены рекорды `StationCommandProgress` и `CommandHeartbeatPolicy`, событие `CommandProgressChanged`, `AttachVramBudgetDispatcher(LocalAiService)` и перегрузка `ExecuteStationCommandWithProgressAsync` с `IProgress<StationCommandProgress>` и переопределением политики heartbeat.
   - Перед тяжёлыми шагами UE5 и DAZ Iray / экспорта (`EnsurePreStepVramBudgetAsync`) автоматически выполняется гарантированная выгрузка VRAM через диспетчер `LocalAiService` при включённом профиле 8–12 ГБ VRAM.
   - В `SendTcpCommandAsync` добавлен потоковый разбор промежуточных JSON-фреймов (`TryParseStreamProgressFrame`: `type: "progress"|"heartbeat"|"status"`, `heartbeat: true`, `status: "running"`) с продлением окна бездействия без ложных таймаутов и верхним предохранительным лимитом `MaxWallClock`.
   - В `SendDazBridgePayloadAsync` добавлен мониторинг `daz_progress.json` и `daz_heartbeat.txt` (как `LastWriteTimeUtc`, так и содержимого) для продления ожидания при живом рендере Iray/экспорте, а также `DazBridgeDirectoryOverride` для изолированного тестирования.
   - В `ExecuteBlenderHeadlessAsync` добавлен сброс таймера бездействия и ретрансляция прогресса по строкам вывода Blender (`[PROGRESS]`, `Fra:`, `Sample `, `[HUB]`, JSON progress).
