# T-006 — Blender headless как основной исполнитель (`--background`), DAZ — только ассеты и экспорт

- **Статус:** проверена и закрыта (`verify.ps1`: `STATUS: PASS`, 72/72)
- **База:** `9064fe7` + локальные патчи `T-001`, `T-011`, `T-005`, `T-010`, `T-002`, `T-003`, `T-004`
- **Тип:** архитектура исполнения / стабильность пайплайна
- **Оценка:** 3–5 дней

## Симптом или цель

DAZ Script UI-зависим (dForce, модальные окна и длинные операции в GUI зависают или требуют участия пользователя), а открытый GUI Blender через TCP `:17346` зависит от активной сессии окна.
Нужно перевести Blender на основной режим **headless `--background`** с сохранением состояния сцены `.blend` на ассет (`Staging/<Asset>/headless_scene.blend`) и авто-инициализацией из `manifest.FbxFilePath`, оставив DAZ роль поиска ассетов, загрузки `.duf`, морфов и экспорта FBX.

## Что сделано

1. `Scripts/blender_live_addon.py` — добавлен CLI-режим `--hub-command` / `--hub-result` / `--hub-scene` / `--hub-seed-fbx` / `--hub-reset-scene` (без запуска GUI/TCP в `bpy.app.background`, авто-сохранение `.blend` при мутациях).
2. `AppSettings.cs` и `SettingsWindow.xaml` — добавлен флаг `PreferBlenderHeadless` (default `true`) и чекбокс в настройках.
3. `LiveBridgeService.cs` — добавлены `BlenderHeadlessContext`, `IsBlenderHeadlessAvailable`, `BuildBlenderHeadlessArguments`, `ExecuteBlenderHeadlessAsync`, `ExecuteBlenderCommandAsync` (приоритет `--background` + автоматический fallback с TCP на headless при офлайн-порте) и отчёт в `CheckStatusesAsync`.
4. `AiCopilotViewModel.cs` — добавлен `ResolveHeadlessSceneBlendPath` / `BuildBlenderHeadlessContext`, проброс в `inspect_scene`, `run_recipe`, `blender_action`, `validate_scene_qa`, `render_qa_check`, `exec_blender`, переходы Hub и отображение статуса `Headless` / `Headless+Live`.
5. `ContextLoaderService.cs` — обновлены промпты для `DAZ` (поиск ассетов, морфы, экспорт FBX без UI-диалогов/dForce) и `Blender` (основной headless `--background` исполнитель).
6. `Universal3DHub.Tests/BlenderHeadlessTests.cs` — 8 юнит-тестов на аргументы, доступность, headless-маршрутизацию, fallback, статус, путь сцены, `AppSettings` и `ContextLoaderService`.

## Критерии приёмки

1. `pwsh tools/verify.ps1` полностью зелёный (`STATUS: PASS`, все тесты проходят).
2. При `PreferBlenderHeadless = true` все команды Blender (`inspect_scene`, `run_recipe`, `blender_action`, `validate_scene_qa`, `render_qa_check`, `exec_blender`) выполняются через `--background` без открытого окна Blender.
3. Промпты DAZ и Blender явно закрепляют разделение ролей.
