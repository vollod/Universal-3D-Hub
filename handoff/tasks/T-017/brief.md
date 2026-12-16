# Задача T-017 — Смысловое позирование в сцене (`semantic_pose_in_scene`: `inspect_scene_spatial` → `fit_pose_to_surface`)

- **Статус:** проверено и закрыто (`verify.ps1` `STATUS: PASS`, `dotnet test` 146/146, 2026-12-16).
- **Цель:** дать ИИ-Копилоту точные мировые габариты сцены (`world_bbox`, `seatTopZ` / `seatTopYCm`, `contactZones` тела) и детерминированную постановку персонажа относительно мебели и пола без левитации и проваливания.

## Что сделано
1. **`Scripts/blender_live_addon.py`:**
   - Добавлен read-only action `inspect_scene_spatial` (`spatial_inspect`, `inspect_spatial`) -> `_inspect_scene_spatial`, возвращающий `world_bbox` (`min`, `max`, `center`, `dimensions`, `seatTopZ` по горизонтальным полигонам сиденья 18%..74% высоты, `seatCenter`), классификацию мебели (`floor`, `furniture`, `character`) и `contactZones` арматуры (`pelvis`, `leftHeel`, `rightHeel`, `scapulae`, `leftPalm`, `rightPalm`, `head`).
   - Добавлен action `fit_pose_to_surface` (`semantic_pose_in_scene`, `semantic_pose`) -> `_fit_pose_to_surface` с 4 режимами: `sit_on_object`, `lie_on_object`, `bridge_on_floor`, `stand_on_surface`, автовыравниванием по `seatTopZ` / `floorZ`, анти-клиппингом `BVHTree.FromObject`, фиксацией стоп через `_apply_foot_ik_contacts` и встроенным `validate_scene_qa`.
2. **`Scripts/daz_live_exec.dsa` (строгий ES5):**
   - Добавлен read-only action `inspect_scene_spatial` -> `runInspectSceneSpatialAction` (`computeNodeWorldBBoxCm` с `seatTopYCm`, `classifyDazSpatialRole`, `collectDazBodyContactZones`).
   - Добавлен atomic action с `beginUndo`/`acceptUndo` `fit_pose_to_surface` (`semantic_pose_in_scene`, `semantic_pose`) -> `runFitPoseToSurfaceAction` (`sit_on_object`, `lie_on_object`, `bridge_on_floor`, `stand_on_surface`) с выравниванием нижней границы и обуви по поверхности/полу и авто-`validate_scene_qa`.
3. **C# сервисы, Копилот и база знаний:**
   - `LiveBridgeService.cs`: добавлены `BuildInspectSceneSpatialPayload`, `BuildFitPoseToSurfacePayload`, `InspectBlenderSceneSpatialAsync`, `InspectDazSceneSpatialAsync`, `ExecuteBlenderFitPoseToSurfaceAsync`, `ExecuteDazFitPoseToSurfaceAsync`.
   - `AiCopilotViewModel.cs`: маршрутизация `inspect_scene_spatial` и `fit_pose_to_surface` (`semantic_pose_in_scene` / `semantic_pose`) на Blender и DAZ с разбором `qaReport`.
   - `ContextLoaderService.cs` и `Docs/skills/creative_posing_mirror.md`: документирован 2-шаговый пайплайн `inspect_scene_spatial` -> `fit_pose_to_surface`, увеличена квота подгрузки `creative_posing_mirror.md` до 2800 символов, расширены ключевые слова `wantsPose`.
4. **Тесты:**
   - `Universal3DHub/Universal3DHub.Tests/SemanticPoseInSceneTests.cs`: проверка билдеров `LiveBridgeService`, функций Blender и DAZ (strict ES5), промптов `ContextLoaderService` и роутинга `AiCopilotViewModel`.

## Приёмка
- На Windows подтверждено `pwsh tools/verify.ps1`: `dotnet build` 0 ошибок/предупреждений, `dotnet test` **146/146 PASS**, `py_compile` и `bone_mapping.json` ok.
