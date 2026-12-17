# T-108 — Документация `AGENTS.md` и актуализация скиллов `Docs/skills/*`

- **Статус:** `awaiting_windows_verify`
- **База:** `409b0d8` (`409b0d82e985ff8001e4261090907472348cd495`)
- **Целевые файлы:**
  - `AGENTS.md`
  - `Docs/skills/ue5_rigging_and_materials.md`
  - `Docs/skills/unity_humanoid_and_urp.md`
  - `Docs/skills/modkit_qa_and_textures.md`
- **Патч относительно `409b0d8`:** `handoff/tasks/T-108/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-108/diff.patch`)

## Цель
1. В `AGENTS.md` добавить актуальную таблицу «Матрица возможностей 6 станций (`StationCapabilities`)», список сквозных `agent_tool`, правила по ES5 для DAZ (`Scripts/*.dsa`), запрет `exec` в `Scripts/UnityLiveBridge.cs` и явный `undo`.
2. В `Docs/skills/ue5_rigging_and_materials.md`, `Docs/skills/unity_humanoid_and_urp.md`, `Docs/skills/modkit_qa_and_textures.md` отразить новые инструменты (`export_station_fbx`, `capture_qa_views`, `validate_unity_asset` без `exec`, `prepare_modkit_package` с `modkit_qa_report.json` и Blender headless fallback), сохранив общее количество документов (20) и скиллов (16) и контракты `solve_bio_transition`.

## Критерии приёмки
1. `dotnet test Universal3DHub/Universal3DHub.sln -c Release` проходит (включая `ContextLoader_LoadsAll20KnowledgeDocumentsIncluding16Skills` и `BuildCopilotSystemPrompt_AndSixSkills_IncludeSolveBioTransitionContract`).
2. `pwsh tools/verify.ps1` возвращает `STATUS: PASS`.
