# T-124 — Фаза 3: Контракты `ImageTo3dModels.cs` и настройки в `AppSettings.cs`

- **Цель:** Добавить строгие C#-контракты двухфазной реконструкции 3D-ассетов по фото/скриншоту (`i23d_spec.json` и `i23d_report.json`) и настройки локальных бэкендов (ComfyUI `:8188`, GradioPinokio) в `AppSettings.cs`.

## Что реализовано

1. **`Universal3DHub/Universal3DHub/Models/ImageTo3dModels.cs`:**
   - Перечисления: `ImageTo3dMode` (`FullMeshAndPbr`, `MeshWithVertexColor`, `MeshOnlyGray`, `TextureOnlyFromImage`), `ImageTo3dAssetKind` (`StaticProp`, `HumanoidCharacter`, `QuadrupedAnimal`, `Clothing`, `ClothSimMesh`), `I23dQualityLevel` (`draft`/`final`/`best`), `I23dComponentPart` (`mesh`/`rig`/`uv`/`texture`/`colors`), `I23dSpecStatus` (`awaiting_confirmation`/`approved`/`running`/`completed`/`failed`/`cancelled`), `I23dBackendKind` (`auto`/`comfyui`/`gradio_pinokio`/`cloud_api`).
   - Схема двухфазной план-спеки `I23dSpec` (`i23d_spec.json`) с `Reference`, `Analysis`, `Components`, `Seeds`, `Quality`, `Qa`, `ExportTarget`, `DirectImportTo3dsMax`, `LowVramMode`, `CpuOffload`, `AllowCloudBackend`, `TimeoutSeconds` (до `1800` сек), методами `GetComponent`, `SetComponentEnabled`, `MarkApproved`, `Validate` (включая проверку честного источника рига — не `i23d_worker` — и запрет облака без явного разрешения), `BuildHumanReadableSummary`, `SaveToFile`/`LoadFromFile`.
   - Контракт отчёта воркера `I23dReport` (`i23d_report.json`) и кандидатов `I23dCandidateResult` (`SaveToFile`/`LoadFromFile`).
   - Контракт происхождения сгенерированного ассета `ImageTo3dProvenance` (назван отдельно от существующего `AssetProvenance` в `PipelineManifest.cs`, чтобы исключить коллизию типов `CS0101`).
   - Запрос/результат сервиса: `ImageTo3dRequest` и `ImageTo3dResult`.

2. **`Universal3DHub/Universal3DHub/Models/AppSettings.cs`:**
   - Константы таймаута (`60..1800` сек, по умолчанию `1800`) и числа `seed` (`1..8`, по умолчанию `3`).
   - Настройки локальных бэкендов: `I23dBackend = "auto"`, `I23dComfyUiBaseUrl = "http://127.0.0.1:8188"`, `I23dComfyUiWorkflowPath`, `I23dGradioPinokioBaseUrl = "http://127.0.0.1:7861"`, `I23dPythonExePath`, `I23dWorkerScriptPath`, `I23dLowVramMode = true`, `I23dCpuOffload = true`, `UnloadAiBeforeI23dGeneration = true`, `EnableCloudI23d = false`, `CloudI23dBaseUrl`, `I23dTimeoutSeconds = 1800`, `I23dDefaultSeedCount = 3`, `I23dDefaultQuality = Draft`, `I23dDefaultMode = FullMeshAndPbr`, `I23dDirectImportTo3dsMax = false`.
   - Нормализаторы `NormalizeI23dTimeoutSeconds` и `NormalizeI23dSeedCount`, подключённые в `NormalizeCopilotSettings()`.

## Проверка

- `dotnet build "Universal3DHub/Universal3DHub.sln" -c Release -r win-x64`
- `dotnet test "Universal3DHub/Universal3DHub.sln" -c Release`
- `powershell -ExecutionPolicy Bypass -File tools\verify.ps1` (`STATUS: PASS`)
