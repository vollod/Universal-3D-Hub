# T-125 — Фаза 3: CLI-воркер `i23d_worker.py`, ComfyUI workflow и оркестратор `ImageTo3dService.cs`

- **Цель:** Реализовать двухфазный конвейер генерации 3D-ассетов по фото/скриншоту:
  1. `BuildPlanSpecAsync` — сборка `i23d_spec.json` (`status = awaiting_confirmation`) с честным указанием источника каждого компонента (`i23d_worker` для `mesh`/`uv`, `blender_rigging` / `fit_clothing_layers` / `blender_cloth_sim` для `rig`, `generative_texture_service` для `texture`/`colors`).
  2. `ExecutePlanSpecAsync` — однократная выгрузка LLM/VLM из VRAM (`LocalAiService.UnloadVramWithReportAsync`), пакетный запуск `Scripts/i23d_worker.py --spec i23d_spec.json` по всем `seeds`, достройка companion PBR-карт (`GenerativeTextureService.SynthesizeCompanionPbrMaps`) и запись `ImageTo3dProvenance` / `AssetProvenance`.

## Что реализовано

1. **`Scripts/comfyui_image_to_3d_workflow.json`:** шаблон ComfyUI API workflow с подстановкой `__IMAGE__`, `__SEED__`, `__QUALITY__`, `__LOW_VRAM__`, `__CPU_OFFLOAD__`, `__OUTPUT_PREFIX__`.
2. **`Scripts/i23d_worker.py`:** stdlib-only CLI-воркер (`--spec`, `--report`, `--comfy-url`, `--gradio-url`, `--workflow`, `--timeout`, `--dry-run`). Проверяет `status == approved`, запрещает `cloud_api` без `allowCloudBackend`, не позволяет `rig` ссылаться на `i23d_worker`, гоняет все `seeds` пакетом за один запуск и пишет `i23d_report.json` + JSON-прогресс в stdout.
3. **`Universal3DHub/Universal3DHub/Services/ImageTo3dService.cs`:** методы `BuildPlanSpecAsync`, `ApproveAndSaveSpec`, `ExecutePlanSpecAsync`, `ResolveHonestRigSource`.
4. **`AGENTS.md`:** добавлено упоминание `ImageTo3dService.cs`, `i23d_worker.py` и `comfyui_image_to_3d_workflow.json`.

## Проверка

- `python -m py_compile Scripts/i23d_worker.py`
- `dotnet build "Universal3DHub/Universal3DHub.sln" -c Release -r win-x64`
- `dotnet test "Universal3DHub/Universal3DHub.sln" -c Release`
- `powershell -ExecutionPolicy Bypass -File tools\verify.ps1` (`STATUS: PASS`)
