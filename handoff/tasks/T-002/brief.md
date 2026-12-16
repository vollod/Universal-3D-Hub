# T-002 — Авто-рендер 4 ракурсов и VLM-самопроверка агента

- **Статус:** готова к работе (`turn = agent`)
- **База:** `9064fe7` + локальные патчи `T-001`, `T-011`, `T-005`, `T-010`
- **Тип:** фича / визуальная QA-петля
- **Оценка:** 3–5 дней

## Симптом или цель

Сейчас скриншот отправляется агенту вручную по `F9` (`MainWindow.xaml.cs`), поэтому автономный цикл Копилота не видит визуальный результат своих действий в Blender и DAZ Studio.
Нужно добавить:
1. В `Scripts/blender_live_addon.py` — action `render_qa_views` (быстрый Workbench/Eevee-рендер 4 ракурсов `front`, `side_r`, `back`, `top_3q` в папку `Staging/.../qa_*.png`, без перегрузки 8 ГБ VRAM, ~1–2 сек).
2. В `Scripts/daz_live_exec.dsa` — action `capture_qa_views` (быстрый OpenGL/Viewport capture с 2–4 ракурсов) и инструмент Копилота `render_qa_check` в `LiveBridgeService.cs` / `AiCopilotViewModel.cs`, который при наличии VLM-модели прикрепляет снятые изображения к шагу проверки.

## Ограничения

- Не перегружать 8 ГБ VRAM (отказываться от Cycles / тяжёлого Iray raytrace; выгружать VLM/LLM перед тяжёлыми шагами согласно `UnloadModelBeforeHeavy3DStep`).
- DAZ Script остаётся ES5-совместимым без модальных диалогов; `max_*`, `ue5_*`, `Unity*`, `ModKitAdapter` не трогать.
- Код Blender аддона должен корректно компилироваться `py_compile` и работать в Blender 4.2–5.2.

## Критерии приёмки

1. `pwsh tools/verify.ps1` полностью зелёный (`STATUS: PASS`).
2. Action `render_qa_views` в Blender формирует 4 PNG с предсказуемыми путями (`front`, `side_r`, `back`, `top_3q`) и возвращает их JSON-списком.
3. Юнит-тест в `Universal3DHub.Tests/` проверяет парсинг `render_qa_check` и формирование QA-запроса/списка путей ракурсов.
