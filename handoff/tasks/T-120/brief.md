# T-120 — C# Метаданные `AssetProvenance` и чекпоинты сцен `save`/`restore`

- **Цель:** Добавить сквозную историю происхождения ассета (`AssetProvenance`) и единый механизм сохранения/отката чекпоинтов сцен (`SaveSceneCheckpointAsync` / `RestoreSceneCheckpointAsync` / `ListSceneCheckpoints`) перед длинными рецептами на всех 6 станциях (**DAZ Studio, Blender, 3ds Max, Unreal Engine 5, Unity, inZOI ModKit**).

## Что реализовано

1. **`Universal3DHub/Universal3DHub/Models/PipelineManifest.cs`:**
   - Добавлен класс `AssetProvenance` (`SourceStation`, `TargetStation`, `SourceAssetPath`, `SourceUpAxis`, `SourceForwardAxis`, `TargetUpAxis`, `TargetForwardAxis`, `UnitScaleCm`, `ConversionScaleFactor`, `SourceNormalConvention`, `NormalFormat`, `BakedMorphs`, `ActiveMorphValues`, `SkeletonGeneration`, `AppliedConversions`, `CapturedAtUtc`) и фабричный метод `AssetProvenance.CreateForTransfer(...)`, автоматически рассчитывающий оси, масштаб и необходимость Normal Y-flip через `StationCapabilities.ForStation(...)`.
   - Добавлен класс `SceneCheckpointRecord` (`CheckpointId`, `Label`, `Station`, `Strategy`, `SnapshotPath`, `SceneBackupPath`, `PoseHierarchyJsonPath`, `MaterialsSpecPath`, `ManifestSnapshotPath`, `CreatedAtUtc`, `Notes`).
   - В `PipelineManifest` добавлены свойства `Provenance`, `SceneCheckpoints` и метод `RecordProvenance(...)` для объединения накопленных морфов/значений и истории конвертаций.

2. **`Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs`:**
   - Добавлены рекорды `SceneCheckpointResult` и `AssetProvenanceValidationResult`, а также методы `RecordAssetProvenance(...)` и `ValidateAssetProvenance(...)`.
   - Реализован `SaveSceneCheckpointAsync`: создаёт версионированный чекпоинт в `checkpointDir/cp_*`, сохраняет резервную копию нативной сцены (`.blend` для Blender, `.duf` ES5 для DAZ, `.max` для 3ds Max, состояние уровня + FBX для UE5, структурированный FBX + JSON-снимки **строго без `exec`** для Unity, staging-снимки для ModKit), опциональные `pose_hierarchy.json`, `materials_spec.json` и `manifest_backup.json`, а также поддерживает `OfflineManifestAndFileSnapshot` fallback.
   - Реализованы `RestoreSceneCheckpointAsync` (по пути/папке `checkpoint.json` или по `SceneCheckpointRecord`) и `ListSceneCheckpoints`.
   - В `ExecuteStationStructuredActionAsync` добавлена маршрутизация действий `save_checkpoint` (`save_scene_checkpoint`), `restore_checkpoint` (`restore_scene_checkpoint`), `list_checkpoints` (`list_scene_checkpoints`) и `record_provenance`.
