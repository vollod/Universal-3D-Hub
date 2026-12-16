# T-012b — Скилл и VLM-цикл параметрического моделирования (`creative_modeling_blender.md`)

- **Статус:** проверено и закрыто (`pwsh tools/verify.ps1` на Windows: `100/100 PASS`)
- **База:** `9064fe7` + локальные патчи `T-001`..`T-012a`
- **Тип:** знания агента / цикл самопроверки VLM + QA
- **Оценка:** 1–2 дня (подшаг 2 из 2 для `T-012`)

## Симптом или цель

После добавления инструментов `create_primitive_part`, `edit_mesh_bmesh` и `add_or_apply_modifier` (`T-012a`) локальной ИИ-модели нужен компактный пошаговый гайд с алгоритмом «черновик → модификаторы → `render_qa_views` → `validate_scene_qa` → правка формы» и строгими правилами защиты Shape Keys без раздувания контекста на 8 ГБ VRAM.

## Что сделано

1. `Docs/skills/creative_modeling_blender.md` — создан компактный скилл моделирования для Blender 4.2–5.2 с циклом создания деталей, правилами защиты Shape Keys, отказом от устаревшего API и готовыми шаблонами `agent_tool`.
2. `Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs` — зарегистрирован `skills/creative_modeling_blender.md` в `Reload()` (20 документов / 16 скиллов) и добавлена точечная автоподгрузка скилла в `AppendContextScopedDocs` при запросах на моделирование пропсов, аксессуаров, мебели и работу с `bmesh`/модификаторами.
3. `Universal3DHub/Universal3DHub.Tests/ContextLoaderAndCopilotTests.cs` и `Universal3DHub/Universal3DHub.Tests/BlenderModelingOpsTests.cs` — обновлены счётчики документов/скиллов (`20`/`16`) и добавлен тест подгрузки скилла в системный промпт Blender.

## Критерии приёмки

1. `pwsh tools/verify.ps1` полностью зелёный (`STATUS: PASS`, все тесты проходят).
2. `ContextLoaderService` загружает все 20 документов (включая 16 скиллов) и точечно подставляет `skills/creative_modeling_blender.md` при запросах моделирования.
