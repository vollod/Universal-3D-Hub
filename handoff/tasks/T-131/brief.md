# T-131 — Регрессионные тесты `ImageTo3dPipelineTests.cs` (финал Фазы 3)

- **База:** `341fd84` + применённые `T-124`–`T-130`
- **Файл:** `Universal3DHub/Universal3DHub.Tests/ImageTo3dPipelineTests.cs` (новый, 12 тестовых кейсов: 8 `[Fact]` + 4 `[Theory]`)
- **Статус:** `awaiting_windows_verify`

## Что покрыто тестами
1. Round-trip сериализация и схема `i23d_spec.json` / `i23d_report.json` (включая `Seeds`, `Candidates`, `ModelLicense`, `GeneratedTextures`).
2. Валидация честного источника рига (запрет `rig.source = i23d_worker`) и запрет `cloud_api` без opt-in.
3. Двухфазное подтверждение (`BuildPlanSpecAsync` создаёт `awaiting_confirmation` без запуска воркера; `ExecutePlanSpecAsync` блокируется до подтверждения).
4. `ApproveAndSaveSpec` → однократный пакетный запуск воркера (`RunCalls == 1` на 3 `seed`), проверка порядка выгрузки VRAM перед воркером и `Provenance.IsStaticPropOutput == true`.
5. Блокировка `cloud_api` при `settings.EnableCloudI23d = false` даже если `spec.AllowCloudBackend = true`.
6. Все 4 режима `ImageTo3dMode` и `ResolveHonestRigSource`.
7. Валидность `Scripts/comfyui_image_to_3d_workflow.json` и наличие всех 6 плейсхолдеров.
8. Строгий ES5-линтер для `Scripts/daz_live_exec.dsa` + наличие `import_static_prop` и `beginUndo`/`acceptUndo`.
9. Сквозные контракты станций (`blender_ops_modeling.py`/`blender_live_addon.py` `reconstruct_and_clean_mesh`, `max_live_listener.py` `import_reconstructed_asset` + `pymxs.undo`, отсутствие `exec` в `UnityLiveBridge.cs`) и загрузка `skills/creative_i23d_generation.md` (21 документ / 17 скиллов).

## Проверка
- Linux: odd-quote check (`0`), валидность `handoff/STATE.json`, `git apply --check --ignore-whitespace handoff/tasks/T-131/diff.patch`.
- Windows: `powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1` в `D:\AAUniversal3DHub_GitHub\Universal3DHub` (ожидается **288/288** тестов, `STATUS: PASS`).
