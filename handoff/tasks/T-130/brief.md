# T-130 — Скилл `creative_i23d_generation.md` и обновление счётчика базы знаний

- **База:** `341fd84` + применённые `T-124`–`T-129`
- **Файлы:** `Docs/skills/creative_i23d_generation.md`, `Services/ContextLoaderService.cs`, `ContextLoaderAndCopilotTests.cs`, `AGENTS.md`, `README.md`
- **Статус:** `awaiting_windows_verify`

## Что сделано
1. Добавлен 17-й скилл **`Docs/skills/creative_i23d_generation.md`** (двухфазная схема `i23d_spec.json`, запрет сырых вершин, режимы/качество/VRAM-дисциплина, честный источник рига, маршрут Blender/Max/DAZ -> движки, лицензии и пример `agent_tool` `generate_object_from_image`).
2. **`ContextLoaderService.cs`:** зарегистрирован `skills/creative_i23d_generation.md` в списке скиллов и добавлена точечная подгрузка по ключевым словам `wantsI23d`.
3. **`ContextLoaderAndCopilotTests.cs`:** обновлены проверки счётчика с `20`/`16` на `21`/`17` (переименован тест `ContextLoader_LoadsAll21KnowledgeDocumentsIncluding17Skills`).
4. **`AGENTS.md` и `README.md`:** обновлены счётчики до `21` документа / `17` скиллов и добавлены `creative_modeling_blender.md` / `creative_i23d_generation.md` в дерево `README.md`.

## Проверка
- Linux: `git apply --check --ignore-whitespace handoff/tasks/T-130/diff.patch` против точного состояния после `T-129` (`rc=0`), валидность `handoff/STATE.json`.
- Windows: `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1` в `D:\AAUniversal3DHub_GitHub\Universal3DHub`.
