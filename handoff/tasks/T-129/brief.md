# T-129 — Двухфазный UI/инструмент `generate_object_from_image` в Копилоте

- **База:** `341fd84` (`main` HEAD)
- **Файлы:** `ViewModels/AiCopilotViewModel.cs`, `Views/AiCopilotView.xaml`, `Views/AiCopilotView.xaml.cs`
- **Статус:** `awaiting_windows_verify`

## Что сделано
1. **`AiCopilotViewModel.cs`:**
   - Добавлены свойства состояния `I23dReferencePath`/`I23dReferenceLabel`, `I23dAssetName`, `I23dMode`, `I23dAssetKind`, `I23dQuality`, `I23dSeedCount` (1–8), `I23dDirectImportTo3dsMax`, `PendingI23dSpecPath`, `PendingI23dSummary`, `HasPendingI23dSpec`, а также списки `I23dModeOptions`/`I23dAssetKindOptions`/`I23dQualityOptions`.
   - Добавлены команды `SelectI23dImageCommand`, `UseScreenshotForI23dCommand`, `PrepareI23dPlanCommand` (Фаза 1), `ConfirmI23dRunCommand` (Фаза 2), `CancelI23dPlanCommand` и метод `SetI23dReferenceFromDrop`.
   - Зарегистрирован `agent_tool` `generate_object_from_image` (алиасы `image_to_3d`, `i23d_generate`) со строгим двухфазным выполнением: без `confirm=true` и существующей спеки собирается только `i23d_spec.json` со статусом `awaiting_confirmation`, выводится сводка в чат и цикл агента останавливается до подтверждения пользователем.
2. **`AiCopilotView.xaml`:**
   - Над полем ввода добавлена компактная панель Image→3D (`Фото...`, `Из F9`, выбор режима, качества, количества `seed`, флаг `В 3ds Max`, кнопка `План`) и полоса подтверждения (`Подтвердить и запустить` / `Отмена`, видимая при `HasPendingI23dSpec`).
3. **`AiCopilotView.xaml.cs`:**
   - Добавлена поддержка drag-and-drop файла изображения на компактную панель Image→3D (`I23dPanel_DragOver`, `I23dPanel_Drop`).

## Проверка
- Linux: XML well-formed check `AiCopilotView.xaml`, проверка всех `DynamicResource`-ключей, валидность `handoff/STATE.json`, `git apply --check --ignore-whitespace handoff/tasks/T-129/diff.patch`.
- Windows: `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1` в `D:\AAUniversal3DHub_GitHub\Universal3DHub`.
