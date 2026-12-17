# Пакет задачи T-113

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: unknown


## Состояние обмена

```json
{
  "schema": 1,
  "stage": "Cross-Station Parity (T-101..T-123)",
  "task": "T-113",
  "turn": "agent",
  "base": "409b0d8",
  "round": 13,
  "bounces": 0,
  "updated": "2026-12-17T13:52:00-08:00",
  "instructions_for_next_agent": [
    "1. Обязательно начинайте сессию с чтения AGENTS.md и handoff/STATE.json.",
    "2. Выполняйте строго 1–2 атомарных шага за раз (максимум 1–2 файла кода за шаг).",
    "3. Соблюдайте ограничения движков: строго ES5 для Scripts/*.dsa (запрещены let, const, =>, шаблонные строки `...`), явный undo во всех 3D-редакторах и корректные координатные оси станций.",
    "4. После завершения шага обновите handoff/STATE.json (переведите status выполненного шага в 'done', установите следующий task, сохраняйте turn = 'agent' или 'gemini'), прогоните 'dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64' и 'dotnet test Universal3DHub/Universal3DHub.sln -c Release' (и pwsh tools/verify.ps1) и сообщите пользователю о готовности к коммиту/проверке на Windows."
  ],
  "steps": [
    {
      "id": "T-101",
      "title": "DAZ Studio: export_fbx и расширенный inspect_scene",
      "status": "done",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5 (без let, const, =>, `...`). Добавить action='export_fbx' через App.getExportMgr() (DzFbxExporter, FBX Binary, без камер/света, с морфами, учёт осей DAZ +Y up, в beginUndo/acceptUndo/cancelUndo) и расширить inspectCurrentScene (inspect_scene) списком ненулевых морфов (nonZeroMorphs) и проверкой свежести daz_heartbeat.txt (heartbeat).",
      "acceptance": "ES5-проверка (нет let/const/=>/`), dotnet build Universal3DHub/Universal3DHub.sln -c Release -r win-x64, dotnet test Universal3DHub/Universal3DHub.sln -c Release, pwsh tools/verify.ps1"
    },
    {
      "id": "T-102",
      "title": "3ds Max: capture_qa_views (4 ракурса PNG)",
      "status": "done",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить action='capture_qa_views' (захват 4 ракурсов вьюпорта front/side_r/back/top_3q в PNG в outputDir с возвратом путей для VLM, учёт +Z up в 3ds Max, pymxs.undo / восстановление камеры и ракурса в try/finally).",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-103",
      "title": "Unreal Engine 5: export_fbx и capture_qa_views",
      "status": "done",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='export_fbx' (unreal.AssetExportTask + unreal.ExporterFBX без диалогов, в ScopedEditorTransaction, координаты +Z up / см) и action='capture_qa_views' (захват 3–4 ракурсов уровня в PNG через Slate post-tick callback с восстановлением положения камеры).",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-104",
      "title": "Unity Editor: capture_qa_views, export_fbx и validate_unity_asset",
      "status": "done",
      "files": [
        "Scripts/UnityLiveBridge.cs"
      ],
      "requirements": "Без добавления команды exec! Реализовать action='capture_qa_views' (скрытая Camera -> RenderTexture -> PNG в +Y up с DestroyImmediate в finally), action='export_fbx' (через reflection UnityEditor.Formats.Fbx.Exporter с понятным статусом при отсутствии пакета, Undo для сцены) и action='validate_unity_asset' (проверка SkinnedMeshRenderer, Humanoid Avatar, Missing Scripts, розовых/InternalErrorShader материалов).",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release, проверка отсутствия exec в Scripts/UnityLiveBridge.cs"
    },
    {
      "id": "T-105",
      "title": "C# Матрица StationCapabilities и fallback через Blender headless",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub/Models/StationCapabilities.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Создать StationCapabilities для 6 станций (SupportsExec, SupportsDirectExportFbx, SupportsCaptureQaViews, UpAxis, ForwardAxis, UnitScaleCm) и добавить в LiveBridgeService прозрачный fallback через Blender headless (--background), если станция не поддерживает операцию напрямую.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-106",
      "title": "C# Конвейер prepare_modkit_package и modkit_qa_report.json",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs"
      ],
      "requirements": "Добавить PrepareModKitPackageAsync (prepare_modkit_package) по Docs/modkit_rules.md: проверка/подготовка костей InzoiBase, <=4 веса + Normalize All, root в (0,0,0), UV1, UCX_, проверка/конвертация текстур _D/_N DirectX/_ORM с сохранением modkit_qa_report.json.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-107",
      "title": "C# Интеграция инструментов в AiCopilotViewModel и ContextLoaderService",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs",
        "Universal3DHub/Universal3DHub/Services/ContextLoaderService.cs"
      ],
      "requirements": "Зарегистрировать agent_tool: export_station_fbx, validate_unity_asset, prepare_modkit_package, расширенный capture_qa_views; подмешивать StationCapabilities только активной станции в системный промпт Копилота.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-108",
      "title": "Документация AGENTS.md и актуализация скиллов Docs/skills/*",
      "status": "done",
      "files": [
        "AGENTS.md",
        "Docs/skills/ue5_rigging_and_materials.md",
        "Docs/skills/unity_humanoid_and_urp.md",
        "Docs/skills/modkit_qa_and_textures.md"
      ],
      "requirements": "Актуализировать таблицы инструментов/возможностей в AGENTS.md и скиллах UE5/Unity/ModKit (без изменения общего числа документов 20 и скиллов 16).",
      "acceptance": "dotnet test -c Release (включая ContextLoader_LoadsAll20KnowledgeDocumentsIncluding16Skills)"
    },
    {
      "id": "T-109",
      "title": "Юнит-тесты StationCapabilities, ModKit QA и ES5-линтер для DAZ",
      "status": "done",
      "files": [
        "Universal3DHub/Universal3DHub.Tests/StationCapabilitiesAndModKitTests.cs",
        "Universal3DHub/Universal3DHub.Tests/DazScriptEs5LinterTests.cs"
      ],
      "requirements": "Добавить тесты на StationCapabilities и fallback, тесты на prepare_modkit_package (коллизии, DirectX-нормали, отчёт) и автоматический тест-линтер синтаксиса ES5 для Scripts/daz_live_exec.dsa (запрет let, const, =>, шаблонных строк `...`).",
      "acceptance": "pwsh tools/verify.ps1 STATUS: PASS (0 warnings, 0 errors, все тесты зелёные)"
    },
    {
      "id": "T-110",
      "title": "DAZ Studio: preflight перед экспортом и detect_generation",
      "status": "done",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5. Добавить action='preflight_export' (скрытие ресниц/бровей/геошеллов, SubD=0, заморозка dForce в beginUndo/acceptUndo) и action='detect_generation' (определение Genesis 1–9 и коллизий имён узлов).",
      "acceptance": "ES5-проверка, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-111",
      "title": "DAZ Studio: extract_materials_spec (Iray в JSON)",
      "status": "done",
      "files": [
        "Scripts/daz_live_exec.dsa"
      ],
      "requirements": "Строго ES5. Добавить action='extract_materials_spec' для экспорта поверхностей Iray (Base Color, Roughness, Metallic, Normal, Cutout Opacity и пути карт) в формат materials_spec.json.",
      "acceptance": "ES5-проверка, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-112",
      "title": "Blender: единый пресетный export_fbx под все 6 станций",
      "status": "done",
      "files": [
        "Scripts/blender_live_addon.py"
      ],
      "requirements": "Добавить action='export_fbx' с параметром targetEngine/preset (modkit, ue5, unity, daz, max), корректными осями, масштабом, armature_nodetype='NULL' для ModKit и undo_push.",
      "acceptance": "python -m py_compile Scripts/blender_live_addon.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-113",
      "title": "Blender: генераторы коллизий UCX и LOD-уровней",
      "status": "awaiting_windows_verify",
      "files": [
        "Scripts/blender_ops_modeling.py",
        "Scripts/blender_live_addon.py"
      ],
      "requirements": "Добавить actions 'generate_collision_ucx' (упрощённые выпуклые UCX_<Mesh> для UE5/ModKit) и 'generate_lods' (LOD0/LOD1/LOD2 с защитой Shape Keys и undo_push, без use_auto_smooth).",
      "acceptance": "python -m py_compile Scripts/blender_ops_modeling.py Scripts/blender_live_addon.py, dotnet test -c Release"
    },
    {
      "id": "T-114",
      "title": "3ds Max: apply_materials_spec и extract_materials_spec",
      "status": "pending",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить actions 'apply_materials_spec' и 'extract_materials_spec' для PhysicalMaterial (текстуры _D/_N/_ORM, параметры PBR) с pymxs.undo.",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet test -c Release"
    },
    {
      "id": "T-115",
      "title": "3ds Max: validate_scene_qa и модификаторы оптимизации/пивота",
      "status": "pending",
      "files": [
        "Scripts/max_live_listener.py"
      ],
      "requirements": "Добавить action='validate_scene_qa' (лимит весов Skin <= 4, UV1, XForm, нормали) и детерминированные actions 'optimize_mesh_prooptimizer' / 'align_pivot_origin' с pymxs.undo.",
      "acceptance": "python -m py_compile Scripts/max_live_listener.py, dotnet test -c Release"
    },
    {
      "id": "T-116",
      "title": "UE5: import_animation_fbx и авто-флаги текстур/масок",
      "status": "pending",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='import_animation_fbx' на указанный Skeleton и в import_textures_ue5 / apply_materials_spec проставлять sRGB=False, TC_Masks (_ORM), TC_Normalmap (_N), BLEND_Masked в ScopedEditorTransaction.",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet test -c Release"
    },
    {
      "id": "T-117",
      "title": "UE5: validate_ue5_asset и extract_materials_spec",
      "status": "pending",
      "files": [
        "Scripts/ue5_live_bridge.py"
      ],
      "requirements": "Добавить action='validate_ue5_asset' (PhysicsAsset, Lightmap UV1, пустые слоты материалов, перебор слотов) и action='extract_materials_spec' для MaterialInstance.",
      "acceptance": "python -m py_compile Scripts/ue5_live_bridge.py, dotnet test -c Release"
    },
    {
      "id": "T-118",
      "title": "Unity: Humanoid bone remapping, import_animation_clip, Prefab и волосы/кожа",
      "status": "pending",
      "files": [
        "Scripts/UnityLiveBridge.cs"
      ],
      "requirements": "Без exec! Расширить import_fbx_humanoid маппингом костей из bone_mapping.json в HumanDescription, добавить 'import_animation_clip', 'create_prefab_from_selection' (коллайдер/LODGroup) и профили Alpha Clip/Double-Sided.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release, проверка отсутствия exec"
    },
    {
      "id": "T-119",
      "title": "C# Сквозной конвертер материалов и PBR-карт между 6 станциями",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Services/TexturePipelineService.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Добавить конвертацию OpenGL<->DirectX Y-flip, SpecGloss<->MetalRough и упаковку/распаковку _ORM <-> Unity _MaskMap для кросс-станционного переноса materials_spec.json.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-120",
      "title": "C# Метаданные AssetProvenance и чекпоинты сцен save/restore",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Models/PipelineManifest.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Добавить AssetProvenance (оси, масштаб, формат нормалей, запечённые морфы) и методы SaveSceneCheckpointAsync / RestoreSceneCheckpointAsync перед длинными рецептами.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-121",
      "title": "C# Диспетчер VRAM-бюджета и progress/heartbeat долгих команд",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Services/LocalAiService.cs",
        "Universal3DHub/Universal3DHub/Services/LiveBridgeService.cs"
      ],
      "requirements": "Обеспечить гарантированную выгрузку LLM/VLM перед тяжёлым шагом UE5/DAZ Iray при включенном профиле 8-12 ГБ VRAM и отслеживание progress/heartbeat без ложных таймаутов.",
      "acceptance": "dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-122",
      "title": "inZOI ModKit: сверка A-позы/роста Zoi, дескрипторы и обратный разбор",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/Services/Nodes/ModKitAdapter.cs",
        "Scripts/blender_worker.py"
      ],
      "requirements": "Добавить проверку роста Zoi (165-175 см), углов A-позы и смещения каблука, генерацию метаданных мода и обратный перенос из ModKit FBX + текстур в Blender/DAZ.",
      "acceptance": "python -m py_compile Scripts/blender_worker.py, dotnet build -c Release -r win-x64, dotnet test -c Release"
    },
    {
      "id": "T-123",
      "title": "Интеграция Фазы 2 в Копилот и регрессионные тесты",
      "status": "pending",
      "files": [
        "Universal3DHub/Universal3DHub/ViewModels/AiCopilotViewModel.cs",
        "Universal3DHub/Universal3DHub.Tests/CrossStationExtendedTests.cs"
      ],
      "requirements": "Зарегистрировать новые agent_tool Фазы 2 в Копилоте и добавить полный набор юнит-тестов для материалов, чекпоинтов, VRAM-диспетчера, UCX/LOD и ModKit.",
      "acceptance": "pwsh tools/verify.ps1 STATUS: PASS (0 warnings, 0 errors, все тесты зелёные)"
    }
  ],
  "comment": "T-112 verified PASS on Windows (264/264 tests, 0 warnings, 0 errors). T-113 implemented in Scripts/blender_ops_modeling.py and Scripts/blender_live_addon.py: added generate_collision_ucx (convex_hull/box UCX_<Mesh> with maxFaces decimate+rehull and undo_push) and generate_lods (LOD0/LOD1/LOD2 with Shape Key stack protection, undo_push, and zero use_auto_smooth references); patch handoff/tasks/T-113/diff.patch relative to T-112 awaiting Windows verify.ps1."
}
```


## Задача

# T-113 — Blender: генераторы коллизий `UCX` и `LOD`-уровней

- **Статус:** `awaiting_windows_verify`
- **База:** `409b0d8` + `T-112` (`Scripts/blender_live_addon.py`)
- **Целевые файлы:**
  - `Scripts/blender_ops_modeling.py`
  - `Scripts/blender_live_addon.py`
- **Патч поверх `T-112`:** `handoff/tasks/T-113/diff.patch` (`git apply --ignore-whitespace handoff/tasks/T-113/diff.patch`)

## Цель
1. Добавить `generate_collision_ucx` (алиасы `generate_ucx`, `create_collision_ucx`) в `Scripts/blender_ops_modeling.py` + `Scripts/blender_live_addon.py`:
   - построение упрощённых выпуклых коллизий `UCX_<Mesh>` (`bmesh.ops.convex_hull` или `box`, пересчёт нормалей, при превышении `maxFaces` упрощение Decimate + повторный `convex_hull`), wireframe-отображение, скрытие от рендера, очистка материалов и `bpy.ops.ed.undo_push`.
2. Добавить `generate_lods` (алиас `create_lods`) в `Scripts/blender_ops_modeling.py` + `Scripts/blender_live_addon.py`:
   - генерация `<Mesh>_LOD0` / `<Mesh>_LOD1` / `<Mesh>_LOD2` (настраиваемые `ratios`, по умолчанию `[1.0, 0.5, 0.25]`);
   - защита Shape Keys (`shapeKeyStrategy="protect_stack"` по умолчанию оставляет `DECIMATE` в стеке без разрушительного `modifier_apply`, исходный меш не изменяется);
   - полигональное сглаживание через `_set_smooth_shading` без устаревшего API Blender, с `bpy.ops.ed.undo_push`.

## Критерии приёмки
1. `python -m py_compile Scripts/blender_ops_modeling.py Scripts/blender_live_addon.py` и отсутствие устаревшего `use_auto_smooth`.
2. `pwsh tools/verify.ps1` возвращает `STATUS: PASS` (0 warnings, 0 errors, 264/264 теста зелёные).



## Исходники


### `Scripts/blender_ops_modeling.py` (1025 строк)

```python
"""
Параметрическое моделирование ИИ-моделью в Blender 4.2–5.2 для Universal 3D Hub (T-012a).

Содержит структурированные операции (совместимые с Blender 4.2–5.2 без устаревшего API автосглаживания)
и с защитой Shape Keys от разрушающих операций топологии / modifier_apply:
  - create_primitive_part
  - edit_mesh_bmesh
  - add_or_apply_modifier
  - generate_collision_ucx
  - generate_lods
"""

from __future__ import annotations

import contextlib
import math

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

_SUPPORTED_PRIMITIVES = {
    "cube",
    "box",
    "cylinder",
    "sphere",
    "uv_sphere",
    "icosphere",
    "ico_sphere",
    "cone",
    "torus",
    "plane",
    "grid",
    "bezier_curve",
    "curve",
}

_SUPPORTED_MODIFIERS = {
    "SUBSURF",
    "SOLIDIFY",
    "MIRROR",
    "BEVEL",
    "SHRINKWRAP",
    "BOOLEAN",
    "DISPLACE",
    "LATTICE",
    "DATA_TRANSFER",
    "DECIMATE",
    "REMESH",
    "SMOOTH",
    "CORRECTIVE_SMOOTH",
    "WEIGHTED_NORMAL",
    "TRIANGULATE",
}

_TOPOLOGY_CHANGING_MODIFIERS = {
    "SUBSURF",
    "SOLIDIFY",
    "MIRROR",
    "BEVEL",
    "BOOLEAN",
    "DECIMATE",
    "REMESH",
    "TRIANGULATE",
}

_DEFORM_ONLY_MODIFIERS = {
    "SHRINKWRAP",
    "DISPLACE",
    "LATTICE",
    "SMOOTH",
    "CORRECTIVE_SMOOTH",
}


def _as_bool(raw, default: bool) -> bool:
    if raw is None:
        return default
    if isinstance(raw, bool):
        return raw
    s = str(raw).strip().lower()
    if s in ("true", "1", "yes", "on", "da", "да"):
        return True
    if s in ("false", "0", "no", "off", "net", "нет"):
        return False
    return default


def _parse_vec3(raw, default=(0.0, 0.0, 0.0)) -> Vector:
    if isinstance(raw, (int, float)):
        v = float(raw)
        return Vector((v, v, v))
    if isinstance(raw, (list, tuple)) and len(raw) >= 3:
        return Vector((float(raw[0]), float(raw[1]), float(raw[2])))
    return Vector(default)


def _has_shape_keys(obj) -> bool:
    return bool(
        obj is not None
        and obj.type == "MESH"
        and obj.data is not None
        and obj.data.shape_keys is not None
        and len(obj.data.shape_keys.key_blocks) > 0
    )


def _set_smooth_shading(obj, enabled: bool) -> None:
    if obj is None or obj.type != "MESH" or obj.data is None:
        return
    # В Blender 4.2–5.2 use_auto_smooth удалён: выставляем полигональное сглаживание напрямую.
    for poly in obj.data.polygons:
        poly.use_smooth = bool(enabled)


def _ensure_object_mode() -> None:
    with contextlib.suppress(Exception):
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")


def _bake_deform_modifier_into_basis_shapekey(obj, mod_name: str) -> None:
    mod = obj.modifiers.get(mod_name)
    if mod is None:
        return

    _ensure_object_mode()
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    saved_vis = [(m, m.show_viewport) for m in obj.modifiers]
    try:
        for m, _ in saved_vis:
            m.show_viewport = m.name == mod_name
        bpy.context.view_layer.update()
        depsgraph = bpy.context.evaluated_depsgraph_get()
        eval_obj = obj.evaluated_get(depsgraph)
        eval_mesh = eval_obj.to_mesh()
        try:
            basis = obj.data.shape_keys.key_blocks[0]
            if len(eval_mesh.vertices) == len(basis.data):
                for idx, ev in enumerate(eval_mesh.vertices):
                    basis.data[idx].co = ev.co.copy()
        finally:
            eval_obj.to_mesh_clear()
    finally:
        for m, vis in saved_vis:
            with contextlib.suppress(Exception):
                m.show_viewport = vis
        with contextlib.suppress(Exception):
            obj.modifiers.remove(mod)


def create_primitive_part(payload: dict) -> dict:
    scene = bpy.context.scene
    prim_raw = str(payload.get("primitive") or payload.get("type") or payload.get("shape") or "cube").strip().lower()
    if prim_raw not in _SUPPORTED_PRIMITIVES:
        return {
            "ok": False,
            "output": "",
            "error": f"Неизвестный тип примитива '{prim_raw}'. Допустимые: {', '.join(sorted(_SUPPORTED_PRIMITIVES))}.",
        }

    obj_name = str(payload.get("name") or f"Hub_{prim_raw}").strip() or f"Hub_{prim_raw}"
    loc = _parse_vec3(payload.get("location"), (0.0, 0.0, 0.0))
    rot_deg = _parse_vec3(payload.get("rotationDeg"), (0.0, 0.0, 0.0))
    rot_rad = Euler([math.radians(a) for a in rot_deg], "XYZ")

    raw_scale = payload.get("scale")
    raw_dims = payload.get("dimensions")
    scale_vec = _parse_vec3(raw_scale, (1.0, 1.0, 1.0))

    prev_active = bpy.context.view_layer.objects.active
    _ensure_object_mode()

    created_obj = None
    try:
        if prim_raw in ("bezier_curve", "curve"):
            curve_data = bpy.data.curves.new(name=f"{obj_name}_CurveData", type="CURVE")
            curve_data.dimensions = "3D"
            curve_data.resolution_u = max(2, min(64, int(payload.get("resolutionU", 12))))
            curve_data.bevel_depth = max(0.0, float(payload.get("bevelDepth", 0.015)))
            curve_data.bevel_resolution = max(0, min(16, int(payload.get("bevelResolution", 4))))
            curve_data.use_fill_caps = _as_bool(payload.get("fillCaps"), True)

            raw_points = payload.get("points")
            if not isinstance(raw_points, (list, tuple)) or len(raw_points) < 2:
                raw_points = [[0.0, 0.0, 0.0], [0.25, 0.0, 0.1], [0.5, 0.0, 0.0]]

            spline = curve_data.splines.new(type="NURBS" if _as_bool(payload.get("nurbs"), True) else "POLY")
            spline.points.add(len(raw_points) - 1)
            for idx, pt in enumerate(raw_points):
                if isinstance(pt, dict):
                    v = _parse_vec3(pt.get("co") or pt.get("point"), (0.0, 0.0, 0.0))
                    r = float(pt.get("radius", 1.0))
                else:
                    v = _parse_vec3(pt, (0.0, 0.0, 0.0))
                    r = 1.0
                spline.points[idx].co = (v.x, v.y, v.z, 1.0)
                spline.points[idx].radius = r

            if spline.type == "NURBS":
                spline.use_endpoint_u = not _as_bool(payload.get("cyclic"), False)
            spline.use_cyclic_u = _as_bool(payload.get("cyclic"), False)

            created_obj = bpy.data.objects.new(obj_name, curve_data)
            scene.collection.objects.link(created_obj)
            created_obj.location = loc
            created_obj.rotation_euler = rot_rad
            created_obj.scale = scale_vec
        else:
            bpy.ops.object.select_all(action="DESELECT")
            size_val = max(1e-4, float(payload.get("size", 1.0)))
            segments = max(3, min(128, int(payload.get("segments", 24))))
            rings = max(3, min(64, int(payload.get("rings", 16))))

            if prim_raw in ("cube", "box"):
                bpy.ops.mesh.primitive_cube_add(size=size_val, location=loc, rotation=rot_rad)
            elif prim_raw == "cylinder":
                radius = max(1e-4, float(payload.get("radius", size_val * 0.5)))
                depth = max(1e-4, float(payload.get("depth", size_val)))
                bpy.ops.mesh.primitive_cylinder_add(vertices=segments, radius=radius, depth=depth, location=loc, rotation=rot_rad)
            elif prim_raw in ("sphere", "uv_sphere"):
                radius = max(1e-4, float(payload.get("radius", size_val * 0.5)))
                bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius, location=loc, rotation=rot_rad)
            elif prim_raw in ("icosphere", "ico_sphere"):
                radius = max(1e-4, float(payload.get("radius", size_val * 0.5)))
                subdivs = max(1, min(5, int(payload.get("subdivisions", 2))))
                bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdivs, radius=radius, location=loc, rotation=rot_rad)
            elif prim_raw == "cone":
                r1 = max(0.0, float(payload.get("radius1", payload.get("radius", size_val * 0.5))))
                r2 = max(0.0, float(payload.get("radius2", 0.0)))
                depth = max(1e-4, float(payload.get("depth", size_val)))
                bpy.ops.mesh.primitive_cone_add(vertices=segments, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot_rad)
            elif prim_raw == "torus":
                major_r = max(1e-4, float(payload.get("majorRadius", size_val * 0.5)))
                minor_r = max(1e-4, float(payload.get("minorRadius", size_val * 0.15)))
                bpy.ops.mesh.primitive_torus_add(
                    major_segments=segments,
                    minor_segments=max(3, min(64, int(payload.get("minorSegments", 12)))),
                    major_radius=major_r,
                    minor_radius=minor_r,
                    location=loc,
                    rotation=rot_rad,
                )
            elif prim_raw == "plane":
                bpy.ops.mesh.primitive_plane_add(size=size_val, location=loc, rotation=rot_rad)
            elif prim_raw == "grid":
                x_sub = max(2, min(128, int(payload.get("xSubdivisions", segments))))
                y_sub = max(2, min(128, int(payload.get("ySubdivisions", segments))))
                bpy.ops.mesh.primitive_grid_add(x_subdivisions=x_sub, y_subdivisions=y_sub, size=size_val, location=loc, rotation=rot_rad)

            created_obj = bpy.context.view_layer.objects.active
            created_obj.name = obj_name
            if raw_dims is not None:
                bpy.context.view_layer.update()
                created_obj.dimensions = _parse_vec3(raw_dims, (1.0, 1.0, 1.0))
            elif raw_scale is not None:
                created_obj.scale = scale_vec

            if _as_bool(payload.get("applyScale"), False):
                bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

            if "smoothShading" in payload:
                _set_smooth_shading(created_obj, _as_bool(payload.get("smoothShading"), False))

        # Жёсткая привязка к объекту или конкретной кости (аксессуары, ремни, крылья, украшения)
        parent_name = str(payload.get("parent") or payload.get("attachTo") or "").strip()
        bone_name = str(payload.get("bone") or payload.get("parentBone") or "").strip()
        attached_bone = None
        if parent_name:
            parent_obj = bpy.data.objects.get(parent_name)
            if parent_obj is None:
                return {
                    "ok": False,
                    "output": "",
                    "error": f"Создан объект '{created_obj.name}', но родительский объект '{parent_name}' не найден.",
                }
            saved_mw = created_obj.matrix_world.copy()
            if bone_name and parent_obj.type == "ARMATURE" and parent_obj.data and bone_name in parent_obj.data.bones:
                created_obj.parent = parent_obj
                created_obj.parent_type = "BONE"
                created_obj.parent_bone = bone_name
                attached_bone = bone_name
            else:
                created_obj.parent = parent_obj
            if _as_bool(payload.get("keepWorldTransform"), True):
                created_obj.matrix_world = saved_mw

        bpy.context.view_layer.update()
        v_count = len(created_obj.data.vertices) if created_obj.type == "MESH" else 0
        p_count = len(created_obj.data.polygons) if created_obj.type == "MESH" else 0
        dims_out = [round(float(d), 4) for d in created_obj.dimensions]

        return {
            "ok": True,
            "output": f"Создан примитив '{created_obj.name}' ({prim_raw}, dimensions={dims_out}" + (f", bone={attached_bone}" if attached_bone else "") + ").",
            "error": "",
            "data": {
                "object": created_obj.name,
                "type": prim_raw,
                "blenderType": created_obj.type,
                "location": [round(float(x), 4) for x in created_obj.location],
                "dimensions": dims_out,
                "vertexCount": v_count,
                "polyCount": p_count,
                "attachedToBone": attached_bone,
            },
        }
    finally:
        with contextlib.suppress(Exception):
            if prev_active and prev_active.name in bpy.data.objects:
                bpy.context.view_layer.objects.active = prev_active


def _select_bmesh_vertices(bm, mesh_obj, payload: dict) -> list:
    region = str(payload.get("region") or payload.get("selection") or "all").strip().lower()
    space = str(payload.get("space") or "local").strip().lower()
    world_mat = mesh_obj.matrix_world if space == "world" else Matrix.Identity(4)

    verts = list(bm.verts)
    if region == "all":
        return verts

    if region == "bbox":
        b_min = _parse_vec3(payload.get("bboxMin"), (-1e9, -1e9, -1e9))
        b_max = _parse_vec3(payload.get("bboxMax"), (1e9, 1e9, 1e9))
        selected = []
        for v in verts:
            p = world_mat @ v.co
            if b_min.x <= p.x <= b_max.x and b_min.y <= p.y <= b_max.y and b_min.z <= p.z <= b_max.z:
                selected.append(v)
        return selected

    if region in ("vertex_group", "vgroup", "group"):
        vg_name = str(payload.get("vertexGroup") or payload.get("group") or "").strip()
        vg = mesh_obj.vertex_groups.get(vg_name) if vg_name else None
        if vg is None:
            return []
        min_w = float(payload.get("minWeight", 0.001))
        dvert_lay = bm.verts.layers.deform.active
        if dvert_lay is None:
            return []
        return [v for v in verts if v[dvert_lay].get(vg.index, 0.0) >= min_w]

    if region == "side":
        side = str(payload.get("side") or "left").strip().lower()
        eps = float(payload.get("threshold", 0.0))
        if not verts:
            return []
        xs = [(world_mat @ v.co).x for v in verts]
        ys = [(world_mat @ v.co).y for v in verts]
        zs = [(world_mat @ v.co).z for v in verts]
        cx = (min(xs) + max(xs)) * 0.5
        cy = (min(ys) + max(ys)) * 0.5
        cz = (min(zs) + max(zs)) * 0.5
        selected = []
        for v in verts:
            p = world_mat @ v.co
            if side in ("left", "+x") and p.x >= cx + eps:
                selected.append(v)
            elif side in ("right", "-x") and p.x <= cx - eps:
                selected.append(v)
            elif side in ("top", "+z") and p.z >= cz + eps:
                selected.append(v)
            elif side in ("bottom", "-z") and p.z <= cz - eps:
                selected.append(v)
            elif side in ("front", "-y") and p.y <= cy - eps:
                selected.append(v)
            elif side in ("back", "+y") and p.y >= cy + eps:
                selected.append(v)
        return selected

    return verts


def edit_mesh_bmesh(payload: dict) -> dict:
    target_name = str(payload.get("target") or "").strip()
    mesh_obj = bpy.data.objects.get(target_name) if target_name else bpy.context.view_layer.objects.active
    if mesh_obj is None or mesh_obj.type != "MESH" or mesh_obj.data is None:
        return {"ok": False, "output": "", "error": f"Целевой Mesh-объект '{target_name or '<active>'}' не найден."}

    op = str(payload.get("operation") or payload.get("op") or "").strip().lower()
    if not op:
        return {"ok": False, "output": "", "error": "Не указана операция edit_mesh_bmesh (operation)."}

    topology_ops = {"extrude", "inset", "bevel", "bisect"}
    supported_ops = topology_ops | {"translate", "move", "scale", "rotate", "smooth", "relax", "inflate", "taper", "recalc_normals"}
    if op not in supported_ops:
        return {
            "ok": False,
            "output": "",
            "error": f"Неизвестная операция BMesh '{op}'. Допустимые: {', '.join(sorted(supported_ops))}.",
        }

    if op in topology_ops and _has_shape_keys(mesh_obj) and not _as_bool(payload.get("forceTopologyWithShapeKeys"), False):
        return {
            "ok": False,
            "output": "",
            "error": (
                f"Операция топологии '{op}' на меше '{mesh_obj.name}' заблокирована для защиты существующих Shape Keys. "
                "Используйте неразрушающие модификаторы (`add_or_apply_modifier` с mode='add') или вершинную деформацию (`translate`/`scale`/`smooth`/`inflate`)."
            ),
        }

    _ensure_object_mode()
    v_before = len(mesh_obj.data.vertices)
    p_before = len(mesh_obj.data.polygons)

    bm = bmesh.new()
    bm.from_mesh(mesh_obj.data)
    bm.verts.ensure_lookup_table()
    bm.edges.ensure_lookup_table()
    bm.faces.ensure_lookup_table()

    try:
        sel_verts = _select_bmesh_vertices(bm, mesh_obj, payload)
        if not sel_verts and op != "recalc_normals":
            return {
                "ok": False,
                "output": "",
                "error": f"В меше '{mesh_obj.name}' не выбрано ни одной вершины по заданному фильтру.",
            }

        sel_set = set(sel_verts)
        center = (sum((v.co for v in sel_verts), Vector((0.0, 0.0, 0.0))) / len(sel_verts)) if sel_verts else Vector((0.0, 0.0, 0.0))

        if op in ("translate", "move"):
            offset = _parse_vec3(payload.get("offset") or payload.get("delta"), (0.0, 0.0, 0.0))
            prop_rad = float(payload.get("proportionalRadius", 0.0))
            if prop_rad > 1e-6:
                for v in bm.verts:
                    dist = (v.co - center).length
                    if dist <= prop_rad:
                        w = 0.5 * (1.0 + math.cos(math.pi * dist / prop_rad))
                        v.co += offset * w
            else:
                bmesh.ops.translate(bm, verts=sel_verts, vec=offset)
        elif op == "scale":
            factor = _parse_vec3(payload.get("factor") or payload.get("scale"), (1.0, 1.0, 1.0))
            pivot = _parse_vec3(payload.get("pivot"), tuple(center)) if payload.get("pivot") is not None else center
            mat_scale = Matrix.Translation(pivot) @ Matrix.Diagonal((factor.x, factor.y, factor.z, 1.0)) @ Matrix.Translation(-pivot)
            bmesh.ops.transform(bm, matrix=mat_scale, verts=sel_verts)
        elif op == "rotate":
            rot_deg = _parse_vec3(payload.get("rotationDeg"), (0.0, 0.0, 0.0))
            pivot = _parse_vec3(payload.get("pivot"), tuple(center)) if payload.get("pivot") is not None else center
            rot_m = Euler([math.radians(a) for a in rot_deg], "XYZ").to_matrix().to_4x4()
            mat_rot = Matrix.Translation(pivot) @ rot_m @ Matrix.Translation(-pivot)
            bmesh.ops.transform(bm, matrix=mat_rot, verts=sel_verts)
        elif op in ("smooth", "relax"):
            factor = max(0.0, min(1.0, float(payload.get("factor", 0.5))))
            iters = max(1, min(20, int(payload.get("iterations", 2))))
            for _ in range(iters):
                bmesh.ops.smooth_vert(bm, verts=sel_verts, factor=factor, use_axis_x=True, use_axis_y=True, use_axis_z=True)
        elif op in ("inflate", "taper"):
            amount = float(payload.get("amount", 0.01))
            bm.normal_update()
            for v in sel_verts:
                v.co += v.normal * amount
        elif op == "extrude":
            sel_faces = [f for f in bm.faces if all(v in sel_set for v in f.verts)]
            geom_in = sel_faces if sel_faces else [e for e in bm.edges if all(v in sel_set for v in e.verts)]
            if not geom_in:
                return {"ok": False, "output": "", "error": "Для extrude не найдено подходящих граней/рёбер в выбранной зоне."}
            ret = bmesh.ops.extrude_face_region(bm, geom=geom_in)
            extruded_verts = [g for g in ret.get("geom", []) if isinstance(g, bmesh.types.BMVert)]
            if payload.get("offset") is not None:
                offset = _parse_vec3(payload.get("offset"), (0.0, 0.0, 0.05))
                bmesh.ops.translate(bm, verts=extruded_verts, vec=offset)
            else:
                norm_dist = float(payload.get("normalOffset", 0.02))
                bm.normal_update()
                for v in extruded_verts:
                    v.co += v.normal * norm_dist
        elif op == "inset":
            sel_faces = [f for f in bm.faces if all(v in sel_set for v in f.verts)]
            if not sel_faces:
                return {"ok": False, "output": "", "error": "Для inset не найдено граней в выбранной зоне."}
            bmesh.ops.inset_region(
                bm,
                faces=sel_faces,
                thickness=max(0.0, float(payload.get("thickness", 0.02))),
                depth=float(payload.get("depth", 0.0)),
                use_even_offset=_as_bool(payload.get("evenOffset"), True),
            )
        elif op == "bevel":
            sel_edges = [e for e in bm.edges if all(v in sel_set for v in e.verts)]
            geom = sel_edges if sel_edges else sel_verts
            bmesh.ops.bevel(
                bm,
                geom=geom,
                offset=max(1e-5, float(payload.get("offset", 0.01))),
                segments=max(1, min(16, int(payload.get("segments", 2)))),
                affect="EDGES" if sel_edges else "VERTICES",
            )
        elif op == "bisect":
            plane_pt = _parse_vec3(payload.get("planePoint"), (0.0, 0.0, 0.0))
            plane_no = _parse_vec3(payload.get("planeNormal"), (1.0, 0.0, 0.0))
            if plane_no.length < 1e-6:
                plane_no = Vector((1.0, 0.0, 0.0))
            geom_all = list(bm.verts) + list(bm.edges) + list(bm.faces)
            bmesh.ops.bisect_plane(
                bm,
                geom=geom_all,
                plane_co=plane_pt,
                plane_no=plane_no.normalized(),
                clear_inner=_as_bool(payload.get("clearInner"), False),
                clear_outer=_as_bool(payload.get("clearOuter"), False),
                use_snap_center=False,
            )
            if _as_bool(payload.get("fill"), False):
                boundary_edges = [e for e in bm.edges if e.is_boundary]
                if boundary_edges:
                    with contextlib.suppress(Exception):
                        bmesh.ops.holes_fill(bm, edges=boundary_edges, sides=0)
        elif op == "recalc_normals":
            bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))

        bm.normal_update()
        bm.to_mesh(mesh_obj.data)
        mesh_obj.data.update()
        bpy.context.view_layer.update()
    finally:
        bm.free()

    v_after = len(mesh_obj.data.vertices)
    p_after = len(mesh_obj.data.polygons)
    return {
        "ok": True,
        "output": f"BMesh операция '{op}' выполнена на '{mesh_obj.name}': вершин {v_before} -> {v_after}, граней {p_before} -> {p_after}.",
        "error": "",
        "data": {
            "object": mesh_obj.name,
            "operation": op,
            "affectedVertices": len(sel_verts),
            "vertexCountBefore": v_before,
            "vertexCountAfter": v_after,
            "polyCountBefore": p_before,
            "polyCountAfter": p_after,
        },
    }


def add_or_apply_modifier(payload: dict) -> dict:
    target_name = str(payload.get("target") or "").strip()
    obj = bpy.data.objects.get(target_name) if target_name else bpy.context.view_layer.objects.active
    if obj is None or obj.type != "MESH" or obj.data is None:
        return {"ok": False, "output": "", "error": f"Целевой Mesh-объект '{target_name or '<active>'}' не найден."}

    mod_type = str(payload.get("modifierType") or payload.get("type") or "").strip().upper()
    mode = str(payload.get("mode") or "add").strip().lower()
    if mode not in ("add", "apply", "update", "remove"):
        return {"ok": False, "output": "", "error": f"Недопустимый mode='{mode}'. Допустимы: add, apply, update, remove."}

    mod_name = str(payload.get("name") or (f"Hub_{mod_type}" if mod_type else "")).strip()
    if mode == "remove":
        mod = obj.modifiers.get(mod_name) if mod_name else None
        if mod is None and mod_type:
            mod = next((m for m in obj.modifiers if m.type == mod_type), None)
        if mod is None:
            return {"ok": False, "output": "", "error": f"Модификатор '{mod_name or mod_type}' на '{obj.name}' не найден."}
        removed_name = mod.name
        obj.modifiers.remove(mod)
        return {
            "ok": True,
            "output": f"Модификатор '{removed_name}' удалён с '{obj.name}'.",
            "error": "",
            "data": {"object": obj.name, "modifier": removed_name, "mode": "remove"},
        }

    if mod_type not in _SUPPORTED_MODIFIERS:
        return {
            "ok": False,
            "output": "",
            "error": f"Неподдерживаемый тип модификатора '{mod_type}'. Допустимые: {', '.join(sorted(_SUPPORTED_MODIFIERS))}.",
        }

    has_sk = _has_shape_keys(obj)
    if has_sk and mod_type in ("DECIMATE", "REMESH") and not _as_bool(payload.get("stripShapeKeysOnApply"), False):
        return {
            "ok": False,
            "output": "",
            "error": (
                f"Модификатор '{mod_type}' на '{obj.name}' заблокирован: на меше присутствуют Shape Keys, "
                "и Decimate/Remesh разрушает морфы."
            ),
        }

    if mode == "apply" and has_sk and mod_type in _TOPOLOGY_CHANGING_MODIFIERS and not _as_bool(payload.get("stripShapeKeysOnApply"), False):
        return {
            "ok": False,
            "output": "",
            "error": (
                f"Применение модификатора '{mod_type}' на '{obj.name}' заблокировано для защиты Shape Keys (иначе морфы будут уничтожены). "
                "Оставьте его в стеке (`mode='add'`) либо используйте деформацию без смены топологии."
            ),
        }

    _ensure_object_mode()
    cfg = payload.get("params") if isinstance(payload.get("params"), dict) else payload

    if _as_bool(payload.get("replaceExisting"), True) and mode == "add":
        existing = obj.modifiers.get(mod_name)
        if existing is not None:
            obj.modifiers.remove(existing)

    mod = obj.modifiers.get(mod_name)
    if mod is None:
        mod = obj.modifiers.new(name=mod_name, type=mod_type)

    target_obj_name = str(
        cfg.get("object")
        or cfg.get("targetObject")
        or cfg.get("shrinkwrapTarget")
        or cfg.get("booleanTarget")
        or cfg.get("latticeTarget")
        or cfg.get("sourceObject")
        or ""
    ).strip()
    ref_obj = bpy.data.objects.get(target_obj_name) if target_obj_name else None

    if mod_type == "SUBSURF":
        mod.levels = max(0, min(5, int(cfg.get("levels", 2))))
        mod.render_levels = max(0, min(5, int(cfg.get("renderLevels", mod.levels))))
    elif mod_type == "SOLIDIFY":
        mod.thickness = float(cfg.get("thickness", 0.01))
        mod.offset = max(-1.0, min(1.0, float(cfg.get("offset", 1.0))))
        mod.use_rim = _as_bool(cfg.get("useRim"), True)
        mod.use_even_offset = _as_bool(cfg.get("useEvenOffset"), True)
    elif mod_type == "MIRROR":
        axes = cfg.get("useAxis")
        if isinstance(axes, (list, tuple)) and len(axes) >= 3:
            mod.use_axis = (bool(axes[0]), bool(axes[1]), bool(axes[2]))
        elif isinstance(axes, str):
            ax_u = axes.upper()
            mod.use_axis = ("X" in ax_u, "Y" in ax_u, "Z" in ax_u)
        mod.use_clip = _as_bool(cfg.get("useClip"), True)
        if "mergeThreshold" in cfg:
            mod.merge_threshold = max(0.0, float(cfg["mergeThreshold"]))
    elif mod_type == "BEVEL":
        mod.width = max(0.0, float(cfg.get("width", 0.01)))
        mod.segments = max(1, min(16, int(cfg.get("segments", 2))))
        if "limitMethod" in cfg:
            mod.limit_method = str(cfg["limitMethod"]).strip().upper()
        if "angleLimitDeg" in cfg:
            mod.angle_limit = math.radians(float(cfg["angleLimitDeg"]))
    elif mod_type == "SHRINKWRAP":
        if ref_obj is None:
            return {"ok": False, "output": "", "error": "Для SHRINKWRAP укажите целевой объект (object / shrinkwrapTarget)."}
        mod.target = ref_obj
        mod.wrap_method = str(cfg.get("wrapMethod", "NEAREST_SURFACEPOINT")).strip().upper()
        mod.wrap_mode = str(cfg.get("wrapMode", "OUTSIDE_SURFACE")).strip().upper()
        mod.offset = float(cfg.get("offset", 0.004))
    elif mod_type == "BOOLEAN":
        if ref_obj is None:
            return {"ok": False, "output": "", "error": "Для BOOLEAN укажите второй объект (object / booleanTarget)."}
        mod.operation = str(cfg.get("operation", "DIFFERENCE")).strip().upper()
        mod.object = ref_obj
        if "solver" in cfg and hasattr(mod, "solver"):
            mod.solver = str(cfg["solver"]).strip().upper()
    elif mod_type == "DISPLACE":
        mod.strength = float(cfg.get("strength", 0.05))
        mod.mid_level = float(cfg.get("midLevel", 0.5))
        if "direction" in cfg:
            mod.direction = str(cfg["direction"]).strip().upper()
        if "vertexGroup" in cfg:
            mod.vertex_group = str(cfg["vertexGroup"]).strip()
    elif mod_type == "LATTICE":
        if ref_obj is None or ref_obj.type != "LATTICE":
            return {"ok": False, "output": "", "error": "Для LATTICE укажите объект типа LATTICE (object / latticeTarget)."}
        mod.object = ref_obj
        mod.strength = max(0.0, min(1.0, float(cfg.get("strength", 1.0))))
        if "vertexGroup" in cfg:
            mod.vertex_group = str(cfg["vertexGroup"]).strip()
    elif mod_type == "DATA_TRANSFER":
        if ref_obj is None or ref_obj.type != "MESH":
            return {"ok": False, "output": "", "error": "Для DATA_TRANSFER укажите исходный Mesh (object / sourceObject)."}
        mod.object = ref_obj
        mod.use_vert_data = True
        mod.data_types_verts = {"VGROUP_WEIGHTS"}
        mod.vert_mapping = str(cfg.get("vertMapping", "POLYINTERP_NEAREST")).strip().upper()
    elif mod_type == "DECIMATE":
        mod.ratio = max(0.05, min(1.0, float(cfg.get("ratio", 0.5))))
        if "decimateType" in cfg:
            mod.decimate_type = str(cfg["decimateType"]).strip().upper()
    elif mod_type == "REMESH":
        mod.mode = str(cfg.get("remeshMode", "VOXEL")).strip().upper()
        if "voxelSize" in cfg:
            mod.voxel_size = max(0.001, float(cfg["voxelSize"]))
        if "octreeDepth" in cfg:
            mod.octree_depth = max(1, min(10, int(cfg["octreeDepth"])))
        mod.use_smooth_shade = _as_bool(cfg.get("useSmoothShade"), True)
    elif mod_type in ("SMOOTH", "CORRECTIVE_SMOOTH"):
        mod.factor = max(0.0, min(1.0, float(cfg.get("factor", 0.5))))
        mod.iterations = max(1, min(30, int(cfg.get("iterations", 5))))

    applied = False
    if mode == "apply":
        if has_sk and mod_type in _DEFORM_ONLY_MODIFIERS:
            _bake_deform_modifier_into_basis_shapekey(obj, mod.name)
            applied = True
        else:
            if has_sk and _as_bool(payload.get("stripShapeKeysOnApply"), False):
                obj.shape_key_clear()
            bpy.ops.object.select_all(action="DESELECT")
            obj.select_set(True)
            bpy.context.view_layer.objects.active = obj
            if mod_type == "DATA_TRANSFER":
                bpy.ops.object.datalayout_transfer(modifier=mod.name)
            bpy.ops.object.modifier_apply(modifier=mod.name)
            applied = True
            if mod_type == "BOOLEAN" and ref_obj is not None and _as_bool(payload.get("removeTargetAfterApply"), False):
                with contextlib.suppress(Exception):
                    bpy.data.objects.remove(ref_obj, do_unlink=True)

    bpy.context.view_layer.update()
    return {
        "ok": True,
        "output": f"Модификатор {mod_type} ('{mod_name}') {'применён' if applied else 'настроен в стеке'} на '{obj.name}'.",
        "error": "",
        "data": {
            "object": obj.name,
            "modifier": mod_name,
            "type": mod_type,
            "mode": mode,
            "applied": applied,
            "hasShapeKeys": _has_shape_keys(obj),
            "modifiersInStack": [m.name for m in obj.modifiers],
        },
    }


def _resolve_modeling_targets(payload: dict, exclude_prefixes: tuple[str, ...] = ("UCX_",)) -> list:
    target_name = str(payload.get("target") or payload.get("object") or "").strip()
    if target_name:
        direct = bpy.data.objects.get(target_name)
        if direct is None:
            q_low = target_name.lower()
            direct = next((o for o in bpy.context.scene.objects if q_low in o.name.lower()), None)
        if direct is None:
            return []
        if direct.type == "MESH":
            return [direct]
        return [
            c for c in getattr(direct, "children_recursive", [])
            if c.type == "MESH" and not any(c.name.startswith(px) for px in exclude_prefixes)
        ]

    selected = [
        o for o in bpy.context.selected_objects
        if o.type == "MESH" and not any(o.name.startswith(px) for px in exclude_prefixes)
    ]
    if selected:
        return selected

    return [
        o for o in bpy.context.scene.objects
        if o.type == "MESH" and not any(o.name.startswith(px) for px in exclude_prefixes)
    ]


def _link_object_near_source(obj, source_obj) -> None:
    linked = False
    if source_obj is not None:
        for col in getattr(source_obj, "users_collection", []):
            with contextlib.suppress(Exception):
                col.objects.link(obj)
                linked = True
                break
    if not linked:
        bpy.context.scene.collection.objects.link(obj)


def generate_collision_ucx(payload: dict) -> dict:
    with contextlib.suppress(Exception):
        bpy.ops.ed.undo_push(message="Universal3DHub generate_collision_ucx")

    targets = _resolve_modeling_targets(payload, exclude_prefixes=("UCX_",))
    if not targets:
        return {"ok": False, "output": "", "error": "Подходящие Mesh-объекты для generate_collision_ucx не найдены."}

    mode = str(payload.get("mode") or "convex_hull").strip().lower()
    prefix = str(payload.get("prefix") or "UCX_").strip() or "UCX_"
    if not prefix.endswith("_"):
        prefix += "_"
    replace_existing = _as_bool(payload.get("replaceExisting"), True)
    hide_in_render = _as_bool(payload.get("hideInRender"), True)
    max_faces = max(12, min(4096, int(payload.get("maxFaces", 128))))

    prev_selected = list(bpy.context.selected_objects)
    prev_active = bpy.context.view_layer.objects.active
    _ensure_object_mode()

    created: list[dict] = []
    try:
        for src_obj in targets:
            if src_obj.data is None or len(src_obj.data.vertices) == 0:
                continue

            ucx_name = f"{prefix}{src_obj.name}"
            existing = bpy.data.objects.get(ucx_name)
            if existing is not None:
                if replace_existing:
                    old_data = existing.data
                    bpy.data.objects.remove(existing, do_unlink=True)
                    if old_data is not None and old_data.users == 0:
                        with contextlib.suppress(Exception):
                            bpy.data.meshes.remove(old_data)
                else:
                    continue

            bm = bmesh.new()
            try:
                if mode == "box":
                    bbox_corners = [Vector(c) for c in src_obj.bound_box]
                    min_v = Vector((min(v.x for v in bbox_corners), min(v.y for v in bbox_corners), min(v.z for v in bbox_corners)))
                    max_v = Vector((max(v.x for v in bbox_corners), max(v.y for v in bbox_corners), max(v.z for v in bbox_corners)))
                    center = (min_v + max_v) * 0.5
                    dims = max_v - min_v
                    mat = Matrix.Translation(center) @ Matrix.Diagonal((max(dims.x, 1e-4), max(dims.y, 1e-4), max(dims.z, 1e-4), 1.0))
                    bmesh.ops.create_cube(bm, size=1.0, matrix=mat)
                else:
                    bm.from_mesh(src_obj.data)
                    res = bmesh.ops.convex_hull(bm, input=bm.verts)
                    geom_hull = set(res.get("geom", []))
                    for v in list(bm.verts):
                        if v not in geom_hull:
                            bm.verts.remove(v)
                    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

                ucx_mesh = bpy.data.meshes.new(ucx_name)
                bm.to_mesh(ucx_mesh)
            finally:
                bm.free()

            ucx_mesh.materials.clear()
            ucx_obj = bpy.data.objects.new(ucx_name, ucx_mesh)
            ucx_obj.matrix_world = src_obj.matrix_world.copy()
            if src_obj.parent is not None:
                ucx_obj.parent = src_obj.parent
                ucx_obj.matrix_parent_inverse = src_obj.matrix_parent_inverse.copy()
            ucx_obj.display_type = "WIRE"
            ucx_obj.hide_render = hide_in_render
            _link_object_near_source(ucx_obj, src_obj)

            # Если выпуклая оболочка слишком плотная, аккуратно упрощаем Decimate + повторный convex_hull
            if mode != "box" and len(ucx_mesh.polygons) > max_faces:
                ratio = max(0.05, min(1.0, float(max_faces) / float(len(ucx_mesh.polygons))))
                dec = ucx_obj.modifiers.new(name="UCX_Decimate", type="DECIMATE")
                dec.ratio = ratio
                bpy.ops.object.select_all(action="DESELECT")
                ucx_obj.select_set(True)
                bpy.context.view_layer.objects.active = ucx_obj
                bpy.ops.object.modifier_apply(modifier=dec.name)

                bm_re = bmesh.new()
                try:
                    bm_re.from_mesh(ucx_obj.data)
                    res_re = bmesh.ops.convex_hull(bm_re, input=bm_re.verts)
                    geom_re = set(res_re.get("geom", []))
                    for v in list(bm_re.verts):
                        if v not in geom_re:
                            bm_re.verts.remove(v)
                    bmesh.ops.recalc_face_normals(bm_re, faces=bm_re.faces)
                    bm_re.to_mesh(ucx_obj.data)
                finally:
                    bm_re.free()
                ucx_obj.data.update()

            created.append({
                "source": src_obj.name,
                "ucxObject": ucx_obj.name,
                "mode": mode,
                "vertices": len(ucx_obj.data.vertices),
                "faces": len(ucx_obj.data.polygons),
            })
    finally:
        with contextlib.suppress(Exception):
            bpy.ops.object.select_all(action="DESELECT")
            for obj in prev_selected:
                if obj and obj.name in bpy.data.objects:
                    obj.select_set(True)
            bpy.context.view_layer.objects.active = prev_active

    bpy.context.view_layer.update()
    return {
        "ok": True,
        "output": f"Сгенерированы коллизии UCX: {len(created)} шт. ({', '.join(c['ucxObject'] for c in created)}).",
        "error": "",
        "data": {
            "mode": mode,
            "count": len(created),
            "created": created,
        },
    }


def _copy_lod_mesh_object(src_obj, lod_name: str, link_source_obj):
    new_mesh = src_obj.data.copy()
    new_mesh.name = lod_name
    lod_obj = src_obj.copy()
    lod_obj.name = lod_name
    lod_obj.data = new_mesh
    _link_object_near_source(lod_obj, link_source_obj)
    return lod_obj


def generate_lods(payload: dict) -> dict:
    with contextlib.suppress(Exception):
        bpy.ops.ed.undo_push(message="Universal3DHub generate_lods")

    targets = [
        o for o in _resolve_modeling_targets(payload, exclude_prefixes=("UCX_",))
        if not ("_LOD" in o.name and o.name.rsplit("_LOD", 1)[-1].isdigit())
    ]
    if not targets:
        return {"ok": False, "output": "", "error": "Подходящие Mesh-объекты для generate_lods не найдены."}

    raw_ratios = payload.get("ratios")
    if isinstance(raw_ratios, (list, tuple)) and len(raw_ratios) >= 1:
        ratios = [max(0.05, min(1.0, float(r))) for r in raw_ratios[:6]]
    else:
        lod1_ratio = max(0.05, min(0.95, float(payload.get("lod1Ratio", 0.5))))
        lod2_ratio = max(0.05, min(0.95, float(payload.get("lod2Ratio", 0.25))))
        ratios = [1.0, lod1_ratio, lod2_ratio]

    create_lod0 = _as_bool(payload.get("createLod0"), True)
    replace_existing = _as_bool(payload.get("replaceExisting"), True)
    smooth_shading = _as_bool(payload.get("smoothShading"), True)
    shape_key_strategy = str(payload.get("shapeKeyStrategy") or "protect_stack").strip().lower()
    if shape_key_strategy not in ("protect_stack", "strip_on_lods"):
        shape_key_strategy = "protect_stack"

    prev_selected = list(bpy.context.selected_objects)
    prev_active = bpy.context.view_layer.objects.active
    _ensure_object_mode()

    generated: list[dict] = []
    try:
        for src_obj in targets:
            if src_obj.data is None:
                continue
            src_has_sk = _has_shape_keys(src_obj)
            lod_entries: list[dict] = []

            for level_idx, ratio in enumerate(ratios):
                if level_idx == 0 and not create_lod0:
                    continue

                lod_name = f"{src_obj.name}_LOD{level_idx}"
                existing = bpy.data.objects.get(lod_name)
                if existing is not None:
                    if replace_existing:
                        old_data = existing.data
                        bpy.data.objects.remove(existing, do_unlink=True)
                        if old_data is not None and old_data.users == 0:
                            with contextlib.suppress(Exception):
                                bpy.data.meshes.remove(old_data)
                    else:
                        continue

                lod_obj = _copy_lod_mesh_object(src_obj, lod_name, src_obj)
                _set_smooth_shading(lod_obj, smooth_shading)

                applied_decimate = False
                protection_mode = "none"
                if ratio < 0.999:
                    mod = lod_obj.modifiers.new(name=f"LOD{level_idx}_Decimate", type="DECIMATE")
                    mod.decimate_type = "COLLAPSE"
                    mod.ratio = ratio

                    if src_has_sk and shape_key_strategy == "protect_stack":
                        # Защита Shape Keys: оставляем Decimate в стеке без разрушительного modifier_apply.
                        protection_mode = "shape_keys_preserved_in_stack"
                    else:
                        if src_has_sk and shape_key_strategy == "strip_on_lods":
                            with contextlib.suppress(Exception):
                                lod_obj.shape_key_clear()
                            protection_mode = "source_shape_keys_untouched_lod_stripped"

                        bpy.ops.object.select_all(action="DESELECT")
                        lod_obj.select_set(True)
                        bpy.context.view_layer.objects.active = lod_obj
                        bpy.ops.object.modifier_apply(modifier=mod.name)
                        applied_decimate = True

                lod_entries.append({
                    "level": level_idx,
                    "object": lod_obj.name,
                    "ratio": ratio,
                    "faces": len(lod_obj.data.polygons),
                    "vertices": len(lod_obj.data.vertices),
                    "hasShapeKeys": _has_shape_keys(lod_obj),
                    "decimateApplied": applied_decimate,
                    "shapeKeyProtection": protection_mode,
                })

            generated.append({
                "source": src_obj.name,
                "sourceFaces": len(src_obj.data.polygons),
                "sourceHasShapeKeys": src_has_sk,
                "lods": lod_entries,
            })
    finally:
        with contextlib.suppress(Exception):
            bpy.ops.object.select_all(action="DESELECT")
            for obj in prev_selected:
                if obj and obj.name in bpy.data.objects:
                    obj.select_set(True)
            bpy.context.view_layer.objects.active = prev_active

    bpy.context.view_layer.update()
    total_lods = sum(len(item["lods"]) for item in generated)
    return {
        "ok": True,
        "output": f"Сгенерированы LOD-уровни: {total_lods} шт. для {len(generated)} мешей (ratios={ratios}, shapeKeyStrategy={shape_key_strategy}).",
        "error": "",
        "data": {
            "ratios": ratios,
            "shapeKeyStrategy": shape_key_strategy,
            "totalLodsCreated": total_lods,
            "meshes": generated,
        },
    }
```

### `Scripts/blender_live_addon.py` (6185 строк)

```python
"""
Universal 3D Hub — Live Command Bridge Addon for Blender 4.2 – 5.x (Этап 4+)

Установка:
  Edit -> Preferences -> Add-ons -> Install from Disk -> Scripts/blender_live_addon.py
  Панель управления находится в 3D Viewport -> боковое меню N -> вкладка "3D Hub".

Возможности:
  - Поднимает локальный TCP JSON-сервер на 127.0.0.1:17346.
  - Безопасно выполняет bpy-скрипты и атомарные команды (inspect_scene, action) в главном потоке через bpy.app.timers.
  - Перед каждым выполнением принудительно создает шаг отката (bpy.ops.ed.undo_push).
"""

bl_info = {
    "name": "Universal 3D Hub Live Bridge",
    "author": "Universal 3D Hub",
    "version": (1, 5, 0),
    "blender": (4, 2, 0),
    "location": "View3D > Sidebar (N) > 3D Hub",
    "description": "Живой мост TCP для агента Blender 4.2–5.x из Universal 3D Hub (inspect_scene с аддонами/морфами/материалами/ключами, creative action, exec + Undo)",
    "category": "3D View",
}

import contextlib
import fnmatch
import io
import json
import math
import os
import queue
import re
import socket
import sys
import tempfile
import threading
import time
import traceback

_SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if _SCRIPT_DIR and _SCRIPT_DIR not in sys.path:
    sys.path.insert(0, _SCRIPT_DIR)

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector
try:
    from mathutils.bvhtree import BVHTree
except Exception:
    BVHTree = None

try:
    import blender_ops_modeling as _modeling_ops
except Exception:
    _modeling_ops = None

try:
    import blender_ops_hybrid as _hybrid_ops
except Exception:
    _hybrid_ops = None

HOST = "127.0.0.1"
DEFAULT_PORT = 17346

_server_socket = None
_server_thread = None
_running = False
_cmd_queue: "queue.Queue[tuple[dict, threading.Event, dict]]" = queue.Queue()
_state = {
    "connected": False,
    "port": DEFAULT_PORT,
    "last_command": "Ожидание команд...",
    "last_time": "-",
    "commands_count": 0,
}

_SUFFIX_RE = re.compile(r"\.\d{3,}$")


def _mark_command(label: str) -> None:
    _state["commands_count"] += 1
    _state["last_time"] = time.strftime("%H:%M:%S")
    _state["last_command"] = label


def _collect_enabled_addons() -> list[str]:
    addons = []
    with contextlib.suppress(Exception):
        for addon in bpy.context.preferences.addons:
            addons.append(str(addon.module))
    return sorted(addons)[:60]


def _collect_materials_summary(max_mats: int = 35) -> list[dict]:
    mats = []
    for mat in list(bpy.data.materials)[:max_mats]:
        info = {"name": mat.name, "useNodes": bool(mat.use_nodes), "textures": []}
        if mat.use_nodes and mat.node_tree:
            for node in mat.node_tree.nodes:
                if node.type == "TEX_IMAGE" and getattr(node, "image", None):
                    info["textures"].append(node.image.name)
                elif node.type == "BSDF_PRINCIPLED":
                    base_col = node.inputs.get("Base Color")
                    rough = node.inputs.get("Roughness")
                    metal = node.inputs.get("Metallic")
                    em_str = node.inputs.get("Emission Strength")
                    if base_col:
                        info["baseColor"] = [round(float(c), 3) for c in base_col.default_value[:4]]
                    if rough:
                        info["roughness"] = round(float(rough.default_value), 3)
                    if metal:
                        info["metallic"] = round(float(metal.default_value), 3)
                    if em_str:
                        info["emissionStrength"] = round(float(em_str.default_value), 3)
        mats.append(info)
    return mats


def _collect_actions_summary(max_actions: int = 20) -> list[dict]:
    items = []
    for act in list(bpy.data.actions)[:max_actions]:
        entry = {
            "name": act.name,
            "frameRange": [round(float(act.frame_range[0]), 2), round(float(act.frame_range[1]), 2)],
        }
        # Совместимость со старым API (fcurves) и новым Slotted Actions (Blender 4.4–5.x)
        with contextlib.suppress(Exception):
            if hasattr(act, "layers"):
                entry["layersCount"] = len(act.layers)
                entry["slotsCount"] = len(getattr(act, "slots", []))
            elif hasattr(act, "fcurves"):
                entry["fcurvesCount"] = len(act.fcurves)
        items.append(entry)
    return items


def _inspect_scene(payload: dict) -> dict:
    scene = bpy.context.scene
    active = bpy.context.active_object
    selected_names = [obj.name for obj in bpy.context.selected_objects[:20]]
    max_objects = int(payload.get("maxObjects", 60))

    objects_info = []
    mesh_count = 0
    armature_count = 0
    over_limit_meshes = []

    for obj in list(scene.objects)[:max_objects]:
        entry = {
            "name": obj.name,
            "type": obj.type,
            "parent": obj.parent.name if obj.parent else None,
            "visible": bool(obj.visible_get()),
            "location": [round(float(v), 4) for v in obj.location],
            "dimensions": [round(float(v), 4) for v in obj.dimensions],
            "modifiers": [f"{m.type}:{m.name}" for m in obj.modifiers[:10]],
        }
        if obj.animation_data and obj.animation_data.action:
            entry["activeAction"] = obj.animation_data.action.name

        if obj.type == "MESH" and obj.data is not None:
            mesh_count += 1
            mesh = obj.data
            max_inf = 0
            if len(obj.vertex_groups) > 0 and len(mesh.vertices) > 0:
                step = max(1, len(mesh.vertices) // 2000)
                for idx in range(0, len(mesh.vertices), step):
                    cnt = len(mesh.vertices[idx].groups)
                    if cnt > max_inf:
                        max_inf = cnt
            if max_inf > 4:
                over_limit_meshes.append(f"{obj.name}({max_inf})")

            entry["vertexCount"] = len(mesh.vertices)
            entry["polyCount"] = len(mesh.polygons)
            entry["uvLayers"] = [uv.name for uv in mesh.uv_layers]
            entry["materialSlots"] = [
                (slot.material.name if slot.material else "<Empty>")
                for slot in obj.material_slots[:20]
            ]
            entry["vertexGroupsCount"] = len(obj.vertex_groups)
            entry["sampleVertexGroups"] = [vg.name for vg in obj.vertex_groups[:25]]
            entry["maxBoneInfluencesSampled"] = max_inf
            if mesh.shape_keys:
                entry["shapeKeysCount"] = len(mesh.shape_keys.key_blocks)
                entry["shapeKeys"] = [
                    {"name": kb.name, "value": round(float(kb.value), 3)}
                    for kb in list(mesh.shape_keys.key_blocks)[:35]
                ]
            else:
                entry["shapeKeysCount"] = 0
        elif obj.type == "ARMATURE" and obj.data is not None:
            armature_count += 1
            bones = obj.data.bones
            has_root = "root" in bones
            root_at_origin = False
            if has_root:
                head = bones["root"].head_local
                root_at_origin = head.length < 0.001
            entry["boneCount"] = len(bones)
            entry["hasRootBone"] = has_root
            entry["rootAtOrigin"] = root_at_origin
            entry["sampleBones"] = [b.name for b in list(bones)[:40]]

        objects_info.append(entry)

    enabled_addons = _collect_enabled_addons()
    materials_summary = _collect_materials_summary()
    actions_summary = _collect_actions_summary()

    data = {
        "blenderVersion": bpy.app.version_string,
        "sceneName": scene.name,
        "unitSystem": scene.unit_settings.system,
        "unitScale": float(scene.unit_settings.scale_length),
        "fps": int(scene.render.fps),
        "frameCurrent": int(scene.frame_current),
        "frameRange": [int(scene.frame_start), int(scene.frame_end)],
        "activeObject": active.name if active else None,
        "selectedObjects": selected_names,
        "totalObjectsInScene": len(scene.objects),
        "meshCount": mesh_count,
        "armatureCount": armature_count,
        "meshesExceeding4BoneLimit": over_limit_meshes,
        "enabledAddons": enabled_addons,
        "materials": materials_summary,
        "actions": actions_summary,
        "objects": objects_info,
    }

    summary = (
        f"Blender {bpy.app.version_string}: объектов={len(scene.objects)} "
        f"(Mesh={mesh_count}, Armature={armature_count}), аддонов={len(enabled_addons)}, "
        f"материалов={len(materials_summary)}, экшенов={len(actions_summary)}, активный={data['activeObject']}"
    )
    if over_limit_meshes:
        summary += f", >4 весов: {', '.join(over_limit_meshes)}"

    _mark_command("inspect_scene")
    return {"ok": True, "output": summary, "error": "", "data": data}


def _resolve_target_meshes(target_name: str | None) -> list:
    if target_name:
        obj = bpy.data.objects.get(target_name)
        if obj and obj.type == "MESH":
            return [obj]
        return []
    selected = [o for o in bpy.context.selected_objects if o.type == "MESH"]
    if selected:
        return selected
    return [o for o in bpy.context.scene.objects if o.type == "MESH"]


_FBX_STATION_PRESETS = {
    "modkit": {
        "display": "inZOI ModKit",
        "axis_forward": "-Y",
        "axis_up": "Z",
        "global_scale": 1.0,
        "apply_unit_scale": True,
        "apply_scale_options": "FBX_SCALE_NONE",
        "armature_nodetype": "NULL",
        "add_leaf_bones": False,
        "primary_bone_axis": "Y",
        "secondary_bone_axis": "X",
        "mesh_smooth_type": "FACE",
        "use_tspace": True,
        "default_bake_anim": True,
        "coord": {"upAxis": "+Z", "forwardAxis": "+X", "unitScaleCm": 1.0},
    },
    "ue5": {
        "display": "Unreal Engine 5",
        "axis_forward": "-Y",
        "axis_up": "Z",
        "global_scale": 1.0,
        "apply_unit_scale": True,
        "apply_scale_options": "FBX_SCALE_NONE",
        "armature_nodetype": "NULL",
        "add_leaf_bones": False,
        "primary_bone_axis": "Y",
        "secondary_bone_axis": "X",
        "mesh_smooth_type": "FACE",
        "use_tspace": True,
        "default_bake_anim": True,
        "coord": {"upAxis": "+Z", "forwardAxis": "+X", "unitScaleCm": 1.0},
    },
    "unity": {
        "display": "Unity Editor",
        "axis_forward": "-Z",
        "axis_up": "Y",
        "global_scale": "unity_auto",
        "apply_unit_scale": True,
        "apply_scale_options": "FBX_SCALE_UNITS",
        "armature_nodetype": "NULL",
        "add_leaf_bones": False,
        "primary_bone_axis": "Y",
        "secondary_bone_axis": "X",
        "mesh_smooth_type": "FACE",
        "use_tspace": True,
        "default_bake_anim": True,
        "coord": {"upAxis": "+Y", "forwardAxis": "+Z", "unitScaleCm": 100.0},
    },
    "daz": {
        "display": "DAZ Studio",
        "axis_forward": "Z",
        "axis_up": "Y",
        "global_scale": 1.0,
        "apply_unit_scale": True,
        "apply_scale_options": "FBX_SCALE_NONE",
        "armature_nodetype": "NULL",
        "add_leaf_bones": False,
        "primary_bone_axis": "Y",
        "secondary_bone_axis": "X",
        "mesh_smooth_type": "FACE",
        "use_tspace": True,
        "default_bake_anim": False,
        "coord": {"upAxis": "+Y", "forwardAxis": "+Z", "unitScaleCm": 1.0},
    },
    "max": {
        "display": "3ds Max",
        "axis_forward": "-Y",
        "axis_up": "Z",
        "global_scale": 1.0,
        "apply_unit_scale": True,
        "apply_scale_options": "FBX_SCALE_NONE",
        "armature_nodetype": "NULL",
        "add_leaf_bones": False,
        "primary_bone_axis": "Y",
        "secondary_bone_axis": "X",
        "mesh_smooth_type": "FACE",
        "use_tspace": True,
        "default_bake_anim": True,
        "coord": {"upAxis": "+Z", "forwardAxis": "-Y", "unitScaleCm": 1.0},
    },
    "blender": {
        "display": "Blender",
        "axis_forward": "-Y",
        "axis_up": "Z",
        "global_scale": 1.0,
        "apply_unit_scale": True,
        "apply_scale_options": "FBX_SCALE_NONE",
        "armature_nodetype": "NULL",
        "add_leaf_bones": False,
        "primary_bone_axis": "Y",
        "secondary_bone_axis": "X",
        "mesh_smooth_type": "FACE",
        "use_tspace": True,
        "default_bake_anim": True,
        "coord": {"upAxis": "+Z", "forwardAxis": "-Y", "unitScaleCm": 100.0},
    },
}

_FBX_PRESET_ALIASES = {
    "modkit": "modkit",
    "inzoi": "modkit",
    "inzoi_modkit": "modkit",
    "inzoimodkit": "modkit",
    "ue5": "ue5",
    "unreal": "ue5",
    "unrealengine5": "ue5",
    "unreal_engine_5": "ue5",
    "unity": "unity",
    "unity3d": "unity",
    "unity_editor": "unity",
    "daz": "daz",
    "daz_studio": "daz",
    "dazstudio": "daz",
    "max": "max",
    "max3ds": "max",
    "3dsmax": "max",
    "3ds_max": "max",
    "blender": "blender",
    "default": "blender",
}


def _resolve_fbx_preset_key(raw_value: str | None) -> str:
    cleaned = str(raw_value or "").strip().lower().replace(" ", "_")
    if not cleaned:
        return "blender"
    return _FBX_PRESET_ALIASES.get(cleaned, "")


def _export_fbx_with_preset(payload: dict, forced_preset: str | None = None) -> dict:
    fbx_path = str(payload.get("path") or payload.get("exportPath") or "").strip()
    if not fbx_path:
        return {"ok": False, "output": "", "error": "Не указан путь экспорта (path)."}

    raw_preset = forced_preset if forced_preset is not None else (
        payload.get("targetEngine")
        or payload.get("preset")
        or payload.get("engine")
        or payload.get("station")
        or "blender"
    )
    preset_key = _resolve_fbx_preset_key(str(raw_preset))
    if not preset_key or preset_key not in _FBX_STATION_PRESETS:
        return {
            "ok": False,
            "output": "",
            "error": f"Неизвестный пресет/станция FBX '{raw_preset}'. Допустимые: modkit, ue5, unity, daz, max, blender.",
        }

    cfg = _FBX_STATION_PRESETS[preset_key]
    unit_scale = float(bpy.context.scene.unit_settings.scale_length)
    if "globalScale" in payload and payload.get("globalScale") is not None:
        scale_val = float(payload.get("globalScale"))
    elif cfg["global_scale"] == "unity_auto":
        scale_val = 0.01 if abs(unit_scale - 0.01) < 1e-4 else 1.0
    else:
        scale_val = float(cfg["global_scale"])

    use_selection = bool(payload.get("selectedOnly", payload.get("useSelection", False)))
    bake_anim = bool(payload.get("bakeAnim", payload.get("includeAnimation", cfg["default_bake_anim"])))
    use_mesh_mods = bool(payload.get("applyMeshModifiers", payload.get("useMeshModifiers", False)))
    armature_nodetype = str(payload.get("armatureNodeType") or cfg["armature_nodetype"]).upper()
    if preset_key == "modkit":
        armature_nodetype = "NULL"

    add_leaf_bones = bool(payload.get("addLeafBones", cfg["add_leaf_bones"]))
    embed_textures = bool(payload.get("embedTextures", False))
    target_query = str(payload.get("target") or "").strip()
    include_children = bool(payload.get("includeChildren", True))

    with contextlib.suppress(Exception):
        bpy.ops.ed.undo_push(message=f"Universal3DHub export_fbx ({preset_key})")

    os.makedirs(os.path.dirname(os.path.abspath(fbx_path)), exist_ok=True)

    prev_selected = list(bpy.context.selected_objects)
    prev_active = bpy.context.view_layer.objects.active
    selection_changed = False

    try:
        if target_query:
            target_obj = bpy.data.objects.get(target_query)
            if target_obj is None:
                q_low = target_query.lower()
                target_obj = next(
                    (o for o in bpy.context.scene.objects if q_low in o.name.lower()),
                    None,
                )
            if target_obj is None:
                return {"ok": False, "output": "", "error": f"Целевой объект '{target_query}' не найден для export_fbx."}

            with contextlib.suppress(Exception):
                if bpy.context.mode != "OBJECT":
                    bpy.ops.object.mode_set(mode="OBJECT")
            bpy.ops.object.select_all(action="DESELECT")
            target_obj.select_set(True)
            if include_children:
                for child in getattr(target_obj, "children_recursive", []):
                    child.select_set(True)
            bpy.context.view_layer.objects.active = target_obj
            use_selection = True
            selection_changed = True

        bpy.ops.export_scene.fbx(
            filepath=fbx_path,
            use_selection=use_selection,
            global_scale=scale_val,
            apply_unit_scale=bool(cfg["apply_unit_scale"]),
            apply_scale_options=str(cfg["apply_scale_options"]),
            axis_forward=str(cfg["axis_forward"]),
            axis_up=str(cfg["axis_up"]),
            armature_nodetype=armature_nodetype,
            add_leaf_bones=add_leaf_bones,
            primary_bone_axis=str(cfg["primary_bone_axis"]),
            secondary_bone_axis=str(cfg["secondary_bone_axis"]),
            mesh_smooth_type=str(cfg["mesh_smooth_type"]),
            use_tspace=bool(cfg["use_tspace"]),
            use_mesh_modifiers=use_mesh_mods,
            bake_anim=bake_anim,
            bake_anim_use_all_bones=True,
            bake_anim_use_nla_strips=False,
            bake_anim_use_all_actions=False,
            bake_anim_force_startend_keying=True,
            path_mode="COPY",
            embed_textures=embed_textures,
        )
    finally:
        if selection_changed:
            with contextlib.suppress(Exception):
                bpy.ops.object.select_all(action="DESELECT")
                for obj in prev_selected:
                    if obj and obj.name in bpy.data.objects:
                        obj.select_set(True)
                bpy.context.view_layer.objects.active = prev_active

    _mark_command("export_fbx")
    return {
        "ok": True,
        "output": f"FBX экспортирован из Blender (пресет {preset_key} / {cfg['display']}, up={cfg['axis_up']}, forward={cfg['axis_forward']}, scale={scale_val}): {fbx_path}",
        "error": "",
        "data": {
            "exportedPath": fbx_path,
            "preset": preset_key,
            "targetEngine": preset_key,
            "globalScale": scale_val,
            "axisUp": cfg["axis_up"],
            "axisForward": cfg["axis_forward"],
            "armatureNodeType": armature_nodetype,
            "selectedOnly": use_selection,
            "bakeAnim": bake_anim,
            "coordinateSystem": dict(cfg["coord"]),
        },
    }


def _run_structured_action(payload: dict) -> dict:
    action = str(payload.get("action", "")).strip().lower()
    if not action:
        return {"ok": False, "output": "", "error": "Не указано поле action."}

    with contextlib.suppress(Exception):
        bpy.ops.ed.undo_push(message=f"Universal3DHub Action: {action}")

    if action == "limit_weights_and_normalize":
        limit = int(payload.get("limit", 4))
        target_name = payload.get("target")
        meshes = _resolve_target_meshes(target_name)
        if not meshes:
            return {"ok": False, "output": "", "error": "Подходящие Mesh-объекты не найдены."}

        prev_active = bpy.context.view_layer.objects.active
        processed = []
        for obj in meshes:
            if len(obj.vertex_groups) == 0:
                continue
            bpy.ops.object.select_all(action="DESELECT")
            obj.select_set(True)
            bpy.context.view_layer.objects.active = obj
            with contextlib.suppress(Exception):
                if bpy.context.mode != "OBJECT":
                    bpy.ops.object.mode_set(mode="OBJECT")
            bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=limit)
            bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
            processed.append(obj.name)

        bpy.context.view_layer.objects.active = prev_active
        _mark_command(action)
        return {
            "ok": True,
            "output": f"Веса ограничены до <= {limit} и нормализованы на мешах: {', '.join(processed) or 'нет групп вершин'}.",
            "error": "",
            "data": {"processed": processed, "limit": limit},
        }

    if action == "cleanup_bone_suffixes":
        target_name = payload.get("target")
        meshes = _resolve_target_meshes(target_name)
        if not meshes:
            return {"ok": False, "output": "", "error": "Mesh-объекты не найдены."}

        renamed_count = 0
        merged_count = 0
        for obj in meshes:
            mesh = obj.data
            groups = list(obj.vertex_groups)
            for vg in groups:
                clean_name = _SUFFIX_RE.sub("", vg.name)
                if clean_name == vg.name:
                    continue
                existing = obj.vertex_groups.get(clean_name)
                if existing is None:
                    vg.name = clean_name
                    renamed_count += 1
                else:
                    src_idx = vg.index
                    for v in mesh.vertices:
                        for g in v.groups:
                            if g.group == src_idx and g.weight > 0.0:
                                existing.add([v.index], g.weight, "ADD")
                    obj.vertex_groups.remove(vg)
                    merged_count += 1

        _mark_command(action)
        return {
            "ok": True,
            "output": f"Очистка суффиксов (.001+): переименовано {renamed_count}, объединено {merged_count}.",
            "error": "",
            "data": {"renamed": renamed_count, "merged": merged_count},
        }

    if action == "ensure_uv1_lightmap":
        target_name = payload.get("target")
        meshes = _resolve_target_meshes(target_name)
        if not meshes:
            return {"ok": False, "output": "", "error": "Mesh-объекты не найдены."}

        created_uv1 = []
        for obj in meshes:
            uvs = obj.data.uv_layers
            if len(uvs) >= 2:
                continue
            uv_layer = uvs.new(name="UV1")
            uvs.active = uv_layer
            bpy.ops.object.select_all(action="DESELECT")
            obj.select_set(True)
            bpy.context.view_layer.objects.active = obj
            with contextlib.suppress(Exception):
                bpy.ops.object.mode_set(mode="EDIT")
                bpy.ops.mesh.select_all(action="SELECT")
                bpy.ops.uv.lightmap_pack(PREF_CONTEXT="ALL_FACES", PREF_PACK_IN_ONE=True, PREF_MARGIN_DIV=0.2)
                bpy.ops.object.mode_set(mode="OBJECT")
            created_uv1.append(obj.name)

        _mark_command(action)
        return {
            "ok": True,
            "output": f"Канал UV1 проверен/добавлен: {', '.join(created_uv1) if created_uv1 else 'у всех мешей уже есть >= 2 UV'}.",
            "error": "",
            "data": {"updatedMeshes": created_uv1},
        }

    if action == "import_fbx":
        fbx_path = str(payload.get("path", "")).strip()
        if not fbx_path or not os.path.exists(fbx_path):
            return {"ok": False, "output": "", "error": f"FBX-файл не найден: {fbx_path}"}

        bpy.ops.import_scene.fbx(
            filepath=fbx_path,
            use_anim=bool(payload.get("useAnim", True)),
            automatic_bone_orientation=False,
        )
        _mark_command(action)
        return {
            "ok": True,
            "output": f"FBX импортирован в Blender: {fbx_path}",
            "error": "",
            "data": {"importedPath": fbx_path, "totalObjects": len(bpy.context.scene.objects)},
        }

    if action == "export_fbx":
        return _export_fbx_with_preset(payload)

    if action in ("export_modkit_fbx", "export_ue5_fbx", "export_unity_fbx", "export_daz_fbx"):
        forced = (
            "modkit" if action == "export_modkit_fbx"
            else "ue5" if action == "export_ue5_fbx"
            else "unity" if action == "export_unity_fbx"
            else "daz"
        )
        res = _export_fbx_with_preset(payload, forced_preset=forced)
        _mark_command(action)
        return res

    if action == "list_addons":
        addons = _collect_enabled_addons()
        _mark_command(action)
        return {
            "ok": True,
            "output": f"Активных аддонов Blender: {len(addons)}",
            "error": "",
            "data": {"enabledAddons": addons},
        }

    if action in ("search_shape_keys", "get_active_shape_keys"):
        import re as _re
        target_name = payload.get("target")
        meshes = _resolve_target_meshes(target_name) if target_name else [o for o in bpy.context.scene.objects if o.type == "MESH"]
        if not meshes:
            return {"ok": False, "output": "", "error": "Mesh-объекты в сцене не найдены."}

        query_raw = str(payload.get("query") or "").strip().lower()
        category_raw = str(payload.get("category") or "").strip().lower()
        active_only = bool(payload.get("activeOnly", action == "get_active_shape_keys"))
        limit = max(1, int(payload.get("limit", 60)))
        query_tokens = [t for t in _re.split(r"[\s,;|]+", query_raw) if t]

        def _infer_sk_category(sk_name: str) -> str:
            low = sk_name.lower()
            if any(p in low for p in ("facs_", "phm", "smile", "frown", "brow", "blink", "eye", "jaw", "mouth", "lip", "cheek", "nose", "tongue", "expr")):
                return "expressions"
            if any(p in low for p in ("fbm", "pbm", "body", "athletic", "muscular", "heavy", "thin", "slim", "waist", "hip", "chest", "torso", "leg", "arm", "ear")):
                return "shapes"
            if any(p in low for p in ("jcm", "cbs", "mcm", "pose", "corrective")):
                return "pose_controls"
            return "general"

        matches = []
        for m_obj in meshes:
            sk_data = getattr(m_obj.data, "shape_keys", None)
            if not sk_data:
                continue
            for kb in sk_data.key_blocks:
                if kb.name == "Basis":
                    continue
                is_active = abs(float(kb.value)) > 1e-4
                if active_only and not is_active:
                    continue
                sk_cat = _infer_sk_category(kb.name)
                if category_raw and category_raw not in sk_cat and category_raw not in kb.name.lower():
                    continue
                hay = f"{kb.name} {sk_cat}".lower()
                if query_tokens and not all(tok in hay for tok in query_tokens):
                    continue
                matches.append({
                    "mesh": m_obj.name,
                    "name": kb.name,
                    "category": sk_cat,
                    "value": round(float(kb.value), 5),
                    "min": round(float(kb.slider_min), 5),
                    "max": round(float(kb.slider_max), 5),
                    "active": is_active,
                })
                if len(matches) >= limit:
                    break
            if len(matches) >= limit:
                break

        _mark_command(action)
        return {
            "ok": True,
            "output": f"Shape Keys ({'активные' if active_only else 'поиск'}): найдено {len(matches)}.",
            "error": "",
            "data": {"matchCount": len(matches), "activeOnly": active_only, "category": category_raw, "matches": matches},
        }

    if action == "set_shape_keys":
        import re as _re
        target_name = payload.get("target")
        meshes = _resolve_target_meshes(target_name)
        if not meshes:
            return {"ok": False, "output": "", "error": "Целевой Mesh-объект не найден."}
        mesh_obj = meshes[0]
        if not mesh_obj.data.shape_keys:
            mesh_obj.shape_key_add(name="Basis", from_mix=False)

        shape_items = payload.get("shapes") or payload.get("shapeKeys") or payload.get("morphs") or {}
        if isinstance(shape_items, list):
            items_iter = [
                (str(x.get("name", "")).strip(), float(x.get("value", 0.0)), x.get("frame"))
                for x in shape_items
                if isinstance(x, dict) and str(x.get("name", "")).strip()
            ]
        elif isinstance(shape_items, dict):
            items_iter = [(str(k).strip(), float(v), None) for k, v in shape_items.items() if str(k).strip()]
        else:
            s_name = str(payload.get("name", "")).strip()
            items_iter = [(s_name, float(payload.get("value", 1.0)), None)] if s_name else []

        if not items_iter:
            return {"ok": False, "output": "", "error": "Не указаны Shape Keys для изменения."}

        def _norm_sk(s: str) -> str:
            return _re.sub(r"[\s_\-]+", "", s.strip().lower())

        _SYNONYMS = {
            "elfears": ["elf", "earpoint", "pointedear", "ear"],
            "pointedears": ["earpoint", "elf", "pointed", "ear"],
            "smile": ["smile", "grin", "happy", "mouthsmile"],
            "frown": ["frown", "sad", "scowl"],
            "blink": ["blink", "eyesclosed", "eyeclose"],
            "athletic": ["athletic", "fitness", "muscular", "tone"],
            "muscular": ["muscular", "fitness", "athletic", "bodybuilder"],
            "slim": ["slim", "thin", "slender"],
            "heavy": ["heavy", "voluptuous", "weight"],
            "fangs": ["fang", "canine", "vampire"],
        }

        def _resolve_shape_key_block(key_blocks, query_name: str):
            exact = key_blocks.get(query_name)
            if exact is not None:
                return exact
            q_norm = _norm_sk(query_name)
            candidates = [kb for kb in key_blocks if kb.name != "Basis"]
            for kb in candidates:
                if _norm_sk(kb.name) == q_norm:
                    return kb
            if match_by_substring:
                q_tokens = [t for t in _re.split(r"[\s_\-]+", query_name.strip().lower()) if t]
                sub_hits = [kb for kb in candidates if all(tok in kb.name.lower() for tok in q_tokens)]
                if sub_hits:
                    sub_hits.sort(key=lambda kb: len(kb.name))
                    return sub_hits[0]
                syn_terms = _SYNONYMS.get(q_norm, [])
                if syn_terms:
                    syn_hits = [kb for kb in candidates if any(term in _norm_sk(kb.name) for term in syn_terms)]
                    if syn_hits:
                        syn_hits.sort(key=lambda kb: len(kb.name))
                        return syn_hits[0]
            return None

        clamp_to_limits = bool(payload.get("clampToLimits", True))
        match_by_substring = bool(payload.get("matchBySubstring", True))
        reset_others = bool(payload.get("resetOthers", payload.get("reset_others", False)))
        clamp_min_override = payload.get("clampMin")
        clamp_max_override = payload.get("clampMax")
        default_frame = payload.get("frame")

        applied = []
        clamped = []
        reset_keys = []
        missing = []
        touched_names = set()

        for sk_name, sk_val, item_frame in items_iter:
            kb = _resolve_shape_key_block(mesh_obj.data.shape_keys.key_blocks, sk_name)
            if kb is None:
                missing.append(sk_name)
                continue

            val = float(sk_val)
            if clamp_to_limits:
                orig_val = val
                s_min = float(kb.slider_min)
                s_max = float(kb.slider_max)
                if s_max > s_min:
                    val = max(s_min, min(s_max, val))
                if clamp_min_override is not None:
                    val = max(float(clamp_min_override), val)
                if clamp_max_override is not None:
                    val = min(float(clamp_max_override), val)
                if abs(val - orig_val) > 1e-6:
                    clamped.append(f"{kb.name}: {orig_val} -> {val}")

            kb.value = val
            eff_frame = item_frame if item_frame is not None else default_frame
            if eff_frame is not None:
                f_int = int(eff_frame)
                bpy.context.scene.frame_set(f_int)
                kb.keyframe_insert(data_path="value", frame=f_int)

            touched_names.add(kb.name)
            applied.append(f"{kb.name}={val}")

        if reset_others:
            for kb in mesh_obj.data.shape_keys.key_blocks:
                if kb.name == "Basis" or kb.name in touched_names:
                    continue
                if abs(float(kb.value)) > 1e-4:
                    kb.value = 0.0
                    if default_frame is not None:
                        kb.keyframe_insert(data_path="value", frame=int(default_frame))
                    reset_keys.append(kb.name)

        _mark_command(action)
        return {
            "ok": True,
            "output": (
                f"Shape Keys на {mesh_obj.name}: {', '.join(applied) or 'не найдены'}"
                + (f" (ограничено: {len(clamped)})" if clamped else "")
                + (f" (сброшено: {len(reset_keys)})" if reset_keys else "")
                + (f" (пропущено: {', '.join(missing)})" if missing else "")
            ),
            "error": "",
            "data": {
                "mesh": mesh_obj.name,
                "applied": applied,
                "clamped": clamped,
                "reset": reset_keys,
                "missing": missing,
            },
        }

    if action == "pose_bone_keyframe":
        import math
        target_name = payload.get("target")
        arm_obj = bpy.data.objects.get(target_name) if target_name else None
        if arm_obj is None:
            arm_obj = bpy.context.active_object if (bpy.context.active_object and bpy.context.active_object.type == "ARMATURE") else next((o for o in bpy.context.scene.objects if o.type == "ARMATURE"), None)
        if arm_obj is None or arm_obj.type != "ARMATURE":
            return {"ok": False, "output": "", "error": "Арматура не найдена."}

        keyframes = payload.get("keyframes")
        if not isinstance(keyframes, list) or not keyframes:
            keyframes = [payload]

        bpy.ops.object.select_all(action="DESELECT")
        arm_obj.select_set(True)
        bpy.context.view_layer.objects.active = arm_obj
        bpy.ops.object.mode_set(mode="POSE")

        applied = []
        missing = []
        for kf in keyframes:
            bone_name = str(kf.get("bone", "")).strip()
            pbone = arm_obj.pose.bones.get(bone_name)
            if pbone is None:
                missing.append(bone_name)
                continue
            pbone.rotation_mode = "XYZ"
            if "rotationDeg" in kf and isinstance(kf["rotationDeg"], (list, tuple)) and len(kf["rotationDeg"]) == 3:
                pbone.rotation_euler = Euler([math.radians(float(a)) for a in kf["rotationDeg"]], "XYZ")
            if "location" in kf and isinstance(kf["location"], (list, tuple)) and len(kf["location"]) == 3:
                pbone.location = Vector([float(v) for v in kf["location"]])
            if "scale" in kf and isinstance(kf["scale"], (list, tuple)) and len(kf["scale"]) == 3:
                pbone.scale = Vector([float(v) for v in kf["scale"]])

            frame = kf.get("frame")
            if frame is not None:
                f_int = int(frame)
                bpy.context.scene.frame_set(f_int)
                if "rotationDeg" in kf:
                    pbone.keyframe_insert(data_path="rotation_euler", frame=f_int)
                if "location" in kf:
                    pbone.keyframe_insert(data_path="location", frame=f_int)
                if "scale" in kf:
                    pbone.keyframe_insert(data_path="scale", frame=f_int)
            applied.append(bone_name)

        if payload.get("fps") is not None:
            fps_val = max(1, min(240, int(payload["fps"])))
            bpy.context.scene.render.fps = fps_val
            bpy.context.scene.render.fps_base = 1.0
        if payload.get("interpolation") is not None or payload.get("handleType") is not None:
            _apply_action_curve_interpolation(
                arm_obj,
                str(payload.get("interpolation") or "BEZIER"),
                str(payload.get("handleType") or "AUTO_CLAMPED"),
            )

        _mark_command(action)
        return {
            "ok": True,
            "output": f"Поза/ключи обновлены на {arm_obj.name}: {', '.join(applied) or '0 костей'}" + (f" (не найдены: {', '.join(missing)})" if missing else ""),
            "error": "",
            "data": {"armature": arm_obj.name, "applied": applied, "missing": missing},
        }

    if action in ("pose_to_pose_animate", "animate_pose_to_pose", "pose_to_pose_animation"):
        return _pose_to_pose_animate(payload)

    if action == "capture_scene_pose_hierarchy":
        return _capture_scene_pose_hierarchy(payload)

    if action == "apply_baked_animation":
        return _apply_baked_animation(payload)

    if action in ("assign_pbr_material", "material_texture_swap", "swap_material", "set_material_pbr"):
        return _material_texture_swap(payload)

    if action == "pose_to_pose_ik" or action == "apply_foot_ik_contacts":
        return _apply_foot_ik_contacts(payload)

    if action in ("fit_clothing_cross_gen", "cross_gen_fit_clothing", "fit_cross_gen"):
        return _fit_clothing_cross_gen(payload)

    if action in ("convert_genesis", "genesis_convert", "convert_daz_generation"):
        return _convert_genesis(payload)

    if action in ("fit_clothing_layers", "fit_layers", "layered_fit_clothing"):
        return _fit_clothing_layers(payload)

    if action in ("rigid_bone_attach", "attach_rigid_to_bone", "bone_attach_rigid"):
        return _rigid_bone_attach(payload)

    if action in (
        "create_primitive_part",
        "edit_mesh_bmesh",
        "add_or_apply_modifier",
        "generate_collision_ucx",
        "generate_ucx",
        "create_collision_ucx",
        "generate_lods",
        "create_lods",
    ):
        global _modeling_ops
        if _modeling_ops is None:
            if _SCRIPT_DIR and _SCRIPT_DIR not in sys.path:
                sys.path.insert(0, _SCRIPT_DIR)
            import blender_ops_modeling as _modeling_ops
        fn_name = (
            "generate_collision_ucx" if action in ("generate_collision_ucx", "generate_ucx", "create_collision_ucx")
            else "generate_lods" if action in ("generate_lods", "create_lods")
            else action
        )
        fn = getattr(_modeling_ops, fn_name)
        res = fn(payload)
        if res.get("ok"):
            _mark_command(fn_name)
        return res

    if action in ("assemble_hybrid_creature", "assemble_hybrid", "transform_species_hybrid"):
        global _hybrid_ops
        if _hybrid_ops is None:
            if _SCRIPT_DIR and _SCRIPT_DIR not in sys.path:
                sys.path.insert(0, _SCRIPT_DIR)
            import blender_ops_hybrid as _hybrid_ops
        res = _hybrid_ops.assemble_hybrid_creature(
            payload,
            qa_fn=_validate_scene_qa,
            render_fn=_render_qa_views,
        )
        if res.get("ok"):
            _mark_command("assemble_hybrid_creature")
        return res

    if action in ("inspect_scene_spatial", "spatial_inspect", "inspect_spatial"):
        return _inspect_scene_spatial(payload)

    if action in ("fit_pose_to_surface", "semantic_pose_in_scene", "semantic_pose"):
        return _fit_pose_to_surface(payload)

    if action == "render_qa_views":
        return _render_qa_views(payload)

    if action == "validate_scene_qa":
        return _validate_scene_qa(payload)

    return {"ok": False, "output": "", "error": f"Неизвестное действие Blender: {action}"}


def _find_bone_by_candidates(arm_obj, candidates: tuple[str, ...]):
    pbones = arm_obj.pose.bones
    for name in candidates:
        if name in pbones:
            return pbones[name]

    lower_map = {pb.name.lower(): pb for pb in pbones}
    for name in candidates:
        hit = lower_map.get(name.lower())
        if hit is not None:
            return hit

    stripped_map = {_SUFFIX_RE.sub("", pb.name).lower(): pb for pb in pbones}
    for name in candidates:
        hit = stripped_map.get(name.lower())
        if hit is not None:
            return hit
    return None


def _resolve_leg_chains(arm_obj) -> dict:
    pelvis = _find_bone_by_candidates(arm_obj, ("pelvis", "hip", "hips", "root_motion", "spine_00"))
    left = {
        "side": "left",
        "thigh": _find_bone_by_candidates(arm_obj, ("thigh_l", "lThighBend", "lThigh", "l_thigh", "LeftUpperLeg", "LeftUpLeg", "thigh.L", "Thigh_L")),
        "shin": _find_bone_by_candidates(arm_obj, ("calf_l", "lShin", "l_shin", "LeftLowerLeg", "LeftLeg", "shin.L", "Calf_L")),
        "foot": _find_bone_by_candidates(arm_obj, ("foot_l", "lFoot", "l_foot", "LeftFoot", "foot.L", "Foot_L")),
        "toe": _find_bone_by_candidates(arm_obj, ("ball_l", "lToe", "l_toes", "LeftToes", "toe.L", "Ball_L")),
    }
    right = {
        "side": "right",
        "thigh": _find_bone_by_candidates(arm_obj, ("thigh_r", "rThighBend", "rThigh", "r_thigh", "RightUpperLeg", "RightUpLeg", "thigh.R", "Thigh_R")),
        "shin": _find_bone_by_candidates(arm_obj, ("calf_r", "rShin", "r_shin", "RightLowerLeg", "RightLeg", "shin.R", "Calf_R")),
        "foot": _find_bone_by_candidates(arm_obj, ("foot_r", "rFoot", "r_foot", "RightFoot", "foot.R", "Foot_R")),
        "toe": _find_bone_by_candidates(arm_obj, ("ball_r", "rToe", "r_toes", "RightToes", "toe.R", "Ball_R")),
    }

    skeleton_type = "Custom"
    if left["thigh"] and left["thigh"].name == "thigh_l":
        skeleton_type = "InzoiBase/UE5"
    elif left["thigh"] and left["thigh"].name in ("lThighBend", "lThigh", "l_thigh"):
        skeleton_type = "Genesis/DAZ"
    elif left["thigh"] and left["thigh"].name == "LeftUpperLeg":
        skeleton_type = "UnityHumanoid"
    elif left["thigh"] and left["thigh"].name == "thigh.L":
        skeleton_type = "Rigify"

    return {
        "skeletonType": skeleton_type,
        "pelvis": pelvis,
        "left": left,
        "right": right,
    }


def _collect_action_keyframe_frames(arm_obj) -> list[int]:
    frames = set()
    ad = getattr(arm_obj, "animation_data", None)
    act = ad.action if ad else None
    if act is not None:
        # Blender 4.4–5.2 Slotted Actions API
        if hasattr(act, "layers"):
            for layer in act.layers:
                for strip in getattr(layer, "strips", []):
                    for bag in getattr(strip, "channelbags", []):
                        for fc in getattr(bag, "fcurves", []):
                            for kp in getattr(fc, "keyframe_points", []):
                                frames.add(int(round(float(kp.co[0]))))
        if hasattr(act, "fcurves"):
            for fc in act.fcurves:
                for kp in getattr(fc, "keyframe_points", []):
                    frames.add(int(round(float(kp.co[0]))))
    if not frames:
        frames.add(int(bpy.context.scene.frame_current))
    return sorted(frames)


def _estimate_character_mesh_z_bounds(arm_obj) -> tuple[float | None, float | None]:
    min_z = None
    max_z = None
    for obj in bpy.context.scene.objects:
        if obj.type != "MESH" or obj.data is None:
            continue
        bound_to_arm = obj.parent == arm_obj or any(
            m.type == "ARMATURE" and m.object == arm_obj for m in obj.modifiers
        )
        if not bound_to_arm:
            continue
        with contextlib.suppress(Exception):
            for corner in obj.bound_box:
                wpt = obj.matrix_world @ Vector(corner)
                if math.isfinite(float(wpt.z)):
                    z_val = float(wpt.z)
                    min_z = z_val if min_z is None else min(min_z, z_val)
                    max_z = z_val if max_z is None else max(max_z, z_val)
    return min_z, max_z


def _compute_knee_pole_world(arm_obj, chain: dict, fallback_forward: Vector) -> Vector:
    thigh_w = arm_obj.matrix_world @ chain["thigh"].head
    knee_w = arm_obj.matrix_world @ chain["shin"].head
    ankle_w = arm_obj.matrix_world @ chain["foot"].head

    leg_vec = ankle_w - thigh_w
    leg_len = max(leg_vec.length, 0.05)
    if leg_vec.length > 1e-5:
        leg_axis = leg_vec.normalized()
        to_knee = knee_w - thigh_w
        bend_dir = to_knee - leg_axis * to_knee.dot(leg_axis)
    else:
        bend_dir = Vector((0.0, 0.0, 0.0))

    if bend_dir.length < max(0.005, leg_len * 0.02):
        bend_dir = fallback_forward.copy()
        bend_dir.z = 0.0
    if bend_dir.length < 1e-5:
        bend_dir = Vector((0.0, -1.0, 0.0))

    return knee_w + bend_dir.normalized() * max(0.35, leg_len * 0.75)


def _insert_pose_bone_rotation_key(pbone, frame_int: int) -> None:
    if pbone.rotation_mode == "QUATERNION":
        pbone.keyframe_insert(data_path="rotation_quaternion", frame=frame_int)
    elif pbone.rotation_mode == "AXIS_ANGLE":
        pbone.keyframe_insert(data_path="rotation_axis_angle", frame=frame_int)
    else:
        pbone.keyframe_insert(data_path="rotation_euler", frame=frame_int)


def _apply_foot_ik_contacts(payload: dict) -> dict:
    scene = bpy.context.scene
    target_name = payload.get("target")
    arm_obj = bpy.data.objects.get(target_name) if target_name else None
    if arm_obj is None:
        arm_obj = (
            bpy.context.active_object
            if (bpy.context.active_object and bpy.context.active_object.type == "ARMATURE")
            else next((o for o in scene.objects if o.type == "ARMATURE"), None)
        )
    if arm_obj is None or arm_obj.type != "ARMATURE":
        return {"ok": False, "output": "", "error": "Арматура для IK/контактов стоп не найдена."}

    feet_mode = str(payload.get("feet", "both")).strip().lower()
    if feet_mode in ("none", "off", "false"):
        return {
            "ok": True,
            "output": "IK/контакты стоп пропущены (feet=none).",
            "error": "",
            "data": {"armature": arm_obj.name, "skipped": True},
        }
    if feet_mode in ("true", "all"):
        feet_mode = "both"

    pin_mode = str(payload.get("pinMode", "hybrid")).strip().lower()
    if pin_mode not in ("lock_world", "snap_floor", "hybrid"):
        return {
            "ok": False,
            "output": "",
            "error": f"Неподдерживаемый pinMode='{pin_mode}'. Допустимы: lock_world, snap_floor, hybrid.",
        }

    floor_z = float(payload.get("floorZ", 0.0))
    bake_to_keyframes = bool(payload.get("bakeToKeyframes", True))
    adjust_pelvis_z = bool(payload.get("adjustPelvisZ", True))
    lock_rotation = bool(payload.get("lockRotation", True))
    explicit_sole_offset = payload.get("soleOffsetZ")

    raw_frames = payload.get("frames")
    frames: list[int] = []
    if isinstance(raw_frames, (list, tuple)) and len(raw_frames) > 0:
        frames = sorted({int(f) for f in raw_frames})
    elif payload.get("frameStart") is not None and payload.get("frameEnd") is not None:
        f_start = int(payload["frameStart"])
        f_end = int(payload["frameEnd"])
        f_step = max(1, int(payload.get("frameStep", 1)))
        frames = list(range(min(f_start, f_end), max(f_start, f_end) + 1, f_step))
    else:
        frames = _collect_action_keyframe_frames(arm_obj)

    if not frames:
        frames = [int(scene.frame_current)]

    dense_step = payload.get("denseSampleStep")
    if dense_step is not None and len(frames) >= 2:
        step_val = max(1, int(dense_step))
        sampled = set(frames)
        sampled.update(range(frames[0], frames[-1] + 1, step_val))
        frames = sorted(sampled)

    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="POSE")

    rig = _resolve_leg_chains(arm_obj)
    active_sides: list[str] = []
    if feet_mode in ("both", "left", "l"):
        active_sides.append("left")
    if feet_mode in ("both", "right", "r"):
        active_sides.append("right")

    valid_chains: dict[str, dict] = {}
    for side in active_sides:
        ch = rig[side]
        if ch["thigh"] is not None and ch["shin"] is not None and ch["foot"] is not None:
            valid_chains[side] = ch

    if not valid_chains:
        return {
            "ok": False,
            "output": "",
            "error": f"Не найдены цепочки костей ног (thigh/calf/foot) у арматуры '{arm_obj.name}'.",
        }

    prev_frame = int(scene.frame_current)
    ref_frame = frames[0]
    scene.frame_set(ref_frame)
    bpy.context.view_layer.update()

    # Определяем прямую ось персонажа (-Y для ModKit/Blender) и масштаб сцены
    arm_rot3 = arm_obj.matrix_world.to_3x3()
    char_forward = (arm_rot3 @ Vector((0.0, -1.0, 0.0))).normalized()

    sample_chain = next(iter(valid_chains.values()))
    thigh_len = ((arm_obj.matrix_world @ sample_chain["shin"].head) - (arm_obj.matrix_world @ sample_chain["thigh"].head)).length
    shin_len = ((arm_obj.matrix_world @ sample_chain["foot"].head) - (arm_obj.matrix_world @ sample_chain["shin"].head)).length
    leg_len = max(thigh_len + shin_len, 0.1)

    # Высота лодыжки над подошвой меша на опорном кадре
    mesh_min_z_ref, mesh_max_z_ref = _estimate_character_mesh_z_bounds(arm_obj)
    sole_offsets: dict[str, float] = {}
    for side, ch in valid_chains.items():
        if explicit_sole_offset is not None:
            sole_offsets[side] = float(explicit_sole_offset)
        else:
            ankle_z = float((arm_obj.matrix_world @ ch["foot"].head).z)
            if ch["toe"] is not None:
                toe_z = float((arm_obj.matrix_world @ ch["toe"].head).z)
                lowest_bone_z = min(ankle_z, toe_z)
            else:
                lowest_bone_z = ankle_z
            if mesh_min_z_ref is not None:
                est = max(0.0, ankle_z - mesh_min_z_ref)
                sole_offsets[side] = min(est, leg_len * 0.35)
            else:
                sole_offsets[side] = max(0.0, ankle_z - lowest_bone_z)

    # Индексируем явные контакты (если переданы)
    raw_contacts = payload.get("contacts")
    explicit_contacts: dict[tuple[str, int], dict] = {}
    if isinstance(raw_contacts, list):
        for c_item in raw_contacts:
            if not isinstance(c_item, dict):
                continue
            c_side = str(c_item.get("foot", "both")).strip().lower()
            target_sides = list(valid_chains.keys()) if c_side in ("both", "all") else (["left"] if c_side in ("left", "l") else (["right"] if c_side in ("right", "r") else []))
            if c_item.get("frame") is not None:
                c_frames = [int(c_item["frame"])]
            elif c_item.get("startFrame") is not None and c_item.get("endFrame") is not None:
                fs = int(c_item["startFrame"])
                fe = int(c_item["endFrame"])
                c_frames = [f for f in frames if min(fs, fe) <= f <= max(fs, fe)] or [fs, fe]
            else:
                c_frames = frames
            for ts in target_sides:
                if ts not in valid_chains:
                    continue
                for cf in c_frames:
                    explicit_contacts[(ts, int(cf))] = c_item

    # Снимаем опорные позиции стоп и их исходное поведение до IK
    anchor_world: dict[str, Vector] = {}
    anchor_rot_euler: dict[str, Euler] = {}
    fk_foot_positions: dict[tuple[str, int], Vector] = {}
    fk_foot_rotations: dict[tuple[str, int], Euler] = {}

    for f in frames:
        scene.frame_set(f)
        bpy.context.view_layer.update()
        for side, ch in valid_chains.items():
            foot_w = arm_obj.matrix_world @ ch["foot"].matrix
            pos = foot_w.to_translation()
            rot = foot_w.to_euler("XYZ")
            fk_foot_positions[(side, f)] = pos.copy()
            fk_foot_rotations[(side, f)] = rot.copy()
            if side not in anchor_world:
                anchored = pos.copy()
                anchored.z = floor_z + sole_offsets[side]
                anchor_world[side] = anchored
                anchor_rot_euler[side] = rot.copy()

    def _calc_drift(pos_map: dict[tuple[str, int], Vector]) -> float:
        max_d = 0.0
        for side in valid_chains:
            base = anchor_world[side]
            for f in frames:
                p = pos_map[(side, f)]
                spec = explicit_contacts.get((side, f))
                check_pin = (pin_mode == "lock_world") or (spec is not None and bool(spec.get("pinXY", True)))
                if check_pin:
                    d_xy = math.hypot(p.x - base.x, p.y - base.y)
                    d_z = abs(p.z - (floor_z + sole_offsets[side]))
                    max_d = max(max_d, math.sqrt(d_xy * d_xy + d_z * d_z))
                else:
                    max_d = max(max_d, abs(p.z - (floor_z + sole_offsets[side])))
        return max_d

    drift_before = _calc_drift(fk_foot_positions)

    # Создаём временные IK-таргеты, полюса и ограничения
    created_empties = []
    created_constraints = []
    ik_targets: dict[str, object] = {}
    ik_poles: dict[str, object] = {}

    try:
        scene.frame_set(ref_frame)
        bpy.context.view_layer.update()

        for side, ch in valid_chains.items():
            tag = "L" if side == "left" else "R"
            tgt_empty = bpy.data.objects.new(f"_Hub_IK_Target_{tag}", None)
            tgt_empty.empty_display_type = "PLAIN_AXES"
            tgt_empty.empty_display_size = max(0.05, leg_len * 0.12)
            tgt_empty.location = anchor_world[side]
            tgt_empty.rotation_euler = anchor_rot_euler[side]
            scene.collection.objects.link(tgt_empty)
            created_empties.append(tgt_empty)
            ik_targets[side] = tgt_empty

            pole_empty = bpy.data.objects.new(f"_Hub_IK_Pole_{tag}", None)
            pole_empty.empty_display_type = "SPHERE"
            pole_empty.empty_display_size = max(0.03, leg_len * 0.08)
            pole_empty.location = _compute_knee_pole_world(arm_obj, ch, char_forward)
            scene.collection.objects.link(pole_empty)
            created_empties.append(pole_empty)
            ik_poles[side] = pole_empty

            # Калибруем pole_angle так, чтобы колено не проворачивалось при включении IK
            shin_pb = ch["shin"]
            orig_knee_w = (arm_obj.matrix_world @ shin_pb.head).copy()
            orig_foot_w = (arm_obj.matrix_world @ ch["foot"].head).copy()
            tgt_empty.location = orig_foot_w

            ik_c = shin_pb.constraints.new(type="IK")
            ik_c.name = f"_Hub_FootIK_{tag}"
            ik_c.target = tgt_empty
            ik_c.pole_target = pole_empty
            ik_c.chain_count = 2
            ik_c.use_tail = True
            created_constraints.append((shin_pb, ik_c))

            best_angle = 0.0
            best_dist = 1e9
            for deg_candidate in (-90, -45, 0, 45, 90, 135, 180, -135):
                ik_c.pole_angle = math.radians(deg_candidate)
                bpy.context.view_layer.update()
                eval_knee_w = arm_obj.matrix_world @ shin_pb.head
                d = (eval_knee_w - orig_knee_w).length
                if d < best_dist:
                    best_dist = d
                    best_angle = float(ik_c.pole_angle)
            ik_c.pole_angle = best_angle

            if lock_rotation:
                rot_c = ch["foot"].constraints.new(type="COPY_ROTATION")
                rot_c.name = f"_Hub_FootRot_{tag}"
                rot_c.target = tgt_empty
                rot_c.target_space = "WORLD"
                rot_c.owner_space = "WORLD"
                created_constraints.append((ch["foot"], rot_c))

        # Проход 1: решаем IK на каждом кадре (при необходимости компенсируя высоту pelvis)
        solved_frame_data: dict[int, dict] = {}
        pelvis_pb = rig["pelvis"]

        for f in frames:
            scene.frame_set(f)
            bpy.context.view_layer.update()

            frame_targets: dict[str, tuple[Vector, Euler, bool]] = {}
            max_down_shift = 0.0
            max_up_shift = 0.0

            for side, ch in valid_chains.items():
                fk_pos = fk_foot_positions[(side, f)]
                fk_rot = fk_foot_rotations[(side, f)]
                spec = explicit_contacts.get((side, f))
                f_floor = float(spec["floorZ"]) if (spec and spec.get("floorZ") is not None) else floor_z
                target_z = f_floor + sole_offsets[side]

                if spec and isinstance(spec.get("anchorWorld"), (list, tuple)) and len(spec["anchorWorld"]) >= 3:
                    aw = spec["anchorWorld"]
                    t_pos = Vector((float(aw[0]), float(aw[1]), float(aw[2]) + (sole_offsets[side] if explicit_sole_offset is not None else 0.0)))
                elif pin_mode == "lock_world" or (spec is not None and bool(spec.get("pinXY", True))):
                    base = anchor_world[side]
                    t_pos = Vector((base.x, base.y, target_z))
                elif pin_mode == "snap_floor":
                    t_pos = Vector((fk_pos.x, fk_pos.y, target_z))
                else:
                    # hybrid: удерживаем X/Y если нога близко к полу (<= 8% длины ноги), и всегда прижимаем к floorZ при провале
                    z_snap_band = max(0.04, leg_len * 0.08)
                    if abs(fk_pos.z - target_z) <= z_snap_band:
                        base = anchor_world[side]
                        t_pos = Vector((base.x, base.y, target_z))
                    else:
                        t_pos = Vector((fk_pos.x, fk_pos.y, max(fk_pos.z, target_z)))

                use_rot_lock = bool(spec.get("lockRotation", lock_rotation)) if spec else lock_rotation
                t_rot = anchor_rot_euler[side] if (use_rot_lock and pin_mode != "snap_floor") else fk_rot
                frame_targets[side] = (t_pos, t_rot, use_rot_lock)

                if adjust_pelvis_z and pelvis_pb is not None:
                    thigh_w = arm_obj.matrix_world @ ch["thigh"].head
                    need_dist = (thigh_w - t_pos).length
                    safe_reach = max(0.05, (thigh_len + shin_len) * 0.985)
                    if need_dist > safe_reach:
                        # Опускаем таз, если нога не дотягивается до пола
                        dz = thigh_w.z - t_pos.z
                        horiz2 = max(0.0, (thigh_w.x - t_pos.x) ** 2 + (thigh_w.y - t_pos.y) ** 2)
                        max_dz = math.sqrt(max(0.0, safe_reach * safe_reach - horiz2))
                        shift = max(0.0, dz - max_dz)
                        max_down_shift = max(max_down_shift, min(shift, leg_len * 0.45))
                    elif fk_pos.z < target_z - 1e-4:
                        max_up_shift = max(max_up_shift, min(target_z - fk_pos.z, leg_len * 0.45))

            pelvis_world_mat = None
            if adjust_pelvis_z and pelvis_pb is not None and (max_down_shift > 1e-5 or max_up_shift > 1e-5):
                pelvis_shift_z = max_up_shift - max_down_shift
                pw = (arm_obj.matrix_world @ pelvis_pb.matrix).copy()
                pw.translation.z += pelvis_shift_z
                pelvis_pb.matrix = arm_obj.matrix_world.inverted() @ pw
                bpy.context.view_layer.update()
                pelvis_world_mat = pelvis_pb.matrix.copy()

            for side, (t_pos, t_rot, use_rot_lock) in frame_targets.items():
                ik_targets[side].location = t_pos
                ik_targets[side].rotation_euler = t_rot
                ik_poles[side].location = _compute_knee_pole_world(arm_obj, valid_chains[side], char_forward)
                for pb_c, c_obj in created_constraints:
                    if c_obj.type == "COPY_ROTATION" and pb_c == valid_chains[side]["foot"]:
                        c_obj.mute = not use_rot_lock

            bpy.context.view_layer.update()

            frame_bones = {}
            if pelvis_world_mat is not None and pelvis_pb is not None:
                frame_bones[pelvis_pb.name] = ("pelvis", pelvis_world_mat)
            for side, ch in valid_chains.items():
                for role in ("thigh", "shin", "foot"):
                    pb = ch[role]
                    frame_bones[pb.name] = (role, pb.matrix.copy())

            solved_frame_data[f] = {
                "bones": frame_bones,
                "targets": frame_targets,
            }

            if not bake_to_keyframes:
                for side, (t_pos, t_rot, _) in frame_targets.items():
                    ik_targets[side].keyframe_insert(data_path="location", frame=f)
                    ik_targets[side].keyframe_insert(data_path="rotation_euler", frame=f)
                if pelvis_world_mat is not None and pelvis_pb is not None:
                    pelvis_pb.keyframe_insert(data_path="location", frame=f)

        # Проход 2: при bakeToKeyframes удаляем временные IK-объекты и запекаем прямые ключи костей
        if bake_to_keyframes:
            for pb, c_obj in created_constraints:
                with contextlib.suppress(Exception):
                    pb.constraints.remove(c_obj)
            created_constraints.clear()
            for emp in created_empties:
                with contextlib.suppress(Exception):
                    bpy.data.objects.remove(emp, do_unlink=True)
            created_empties.clear()

            for f in frames:
                scene.frame_set(f)
                bpy.context.view_layer.update()
                bone_mats = solved_frame_data[f]["bones"]

                if pelvis_pb is not None and pelvis_pb.name in bone_mats:
                    _, pmat = bone_mats[pelvis_pb.name]
                    pelvis_pb.matrix = pmat
                    bpy.context.view_layer.update()
                    pelvis_pb.keyframe_insert(data_path="location", frame=f)

                for side, ch in valid_chains.items():
                    for role in ("thigh", "shin", "foot"):
                        pb = ch[role]
                        _, smat = bone_mats[pb.name]
                        pb.matrix = smat
                        bpy.context.view_layer.update()
                        _insert_pose_bone_rotation_key(pb, f)

        # Замеряем остаточный дрифт стоп после IK
        after_positions: dict[tuple[str, int], Vector] = {}
        for f in frames:
            scene.frame_set(f)
            bpy.context.view_layer.update()
            for side, ch in valid_chains.items():
                after_positions[(side, f)] = (arm_obj.matrix_world @ ch["foot"].matrix).to_translation().copy()
        drift_after = _calc_drift(after_positions)
    finally:
        if bake_to_keyframes:
            for pb, c_obj in created_constraints:
                with contextlib.suppress(Exception):
                    pb.constraints.remove(c_obj)
            for emp in created_empties:
                with contextlib.suppress(Exception):
                    bpy.data.objects.remove(emp, do_unlink=True)
        with contextlib.suppress(Exception):
            scene.frame_set(prev_frame)
            bpy.context.view_layer.update()

    _mark_command("apply_foot_ik_contacts")
    return {
        "ok": True,
        "output": (
            f"IK и контакты стоп ({rig['skeletonType']}, pinMode={pin_mode}, floorZ={floor_z:.3f}) "
            f"применены к {len(frames)} кадрам; отклонение стоп: {drift_before:.4f} -> {drift_after:.4f} (baked={bake_to_keyframes})."
        ),
        "error": "",
        "data": {
            "armature": arm_obj.name,
            "skeletonType": rig["skeletonType"],
            "feet": feet_mode,
            "pinMode": pin_mode,
            "floorZ": floor_z,
            "soleOffsetZ": {k: round(v, 4) for k, v in sole_offsets.items()},
            "framesSolved": frames,
            "bakedToKeyframes": bake_to_keyframes,
            "maxFootDriftBefore": round(drift_before, 5),
            "maxFootDriftAfter": round(drift_after, 5),
            "chains": {
                s: {k: (v.name if v is not None else None) for k, v in ch.items() if k != "side"}
                for s, ch in valid_chains.items()
            },
        },
    }


def _iter_action_fcurves(arm_obj):
    ad = getattr(arm_obj, "animation_data", None)
    act = ad.action if ad else None
    if act is None:
        return [], False

    curves = []
    seen = set()
    used_slotted = False
    if hasattr(act, "layers"):
        used_slotted = True
        slot = getattr(ad, "action_slot", None)
        for layer in act.layers:
            for strip in getattr(layer, "strips", []):
                if slot is not None and hasattr(strip, "channelbag"):
                    with contextlib.suppress(Exception):
                        bag = strip.channelbag(slot)
                        if bag is not None:
                            for fc in getattr(bag, "fcurves", []):
                                if id(fc) not in seen:
                                    seen.add(id(fc))
                                    curves.append(fc)
                for bag in getattr(strip, "channelbags", []):
                    for fc in getattr(bag, "fcurves", []):
                        if id(fc) not in seen:
                            seen.add(id(fc))
                            curves.append(fc)
    if hasattr(act, "fcurves"):
        for fc in act.fcurves:
            if id(fc) not in seen:
                seen.add(id(fc))
                curves.append(fc)
    return curves, used_slotted


def _apply_action_curve_interpolation(
    arm_obj,
    interpolation: str = "BEZIER",
    handle_type: str = "AUTO_CLAMPED",
    frame_min: int | None = None,
    frame_max: int | None = None,
) -> dict:
    interp = str(interpolation or "BEZIER").strip().upper()
    if interp not in ("BEZIER", "LINEAR", "CONSTANT"):
        interp = "BEZIER"
    handle = str(handle_type or "AUTO_CLAMPED").strip().upper()
    if handle not in ("AUTO_CLAMPED", "AUTO", "ALIGNED", "FREE", "VECTOR"):
        handle = "AUTO_CLAMPED"

    curves, used_slotted = _iter_action_fcurves(arm_obj)
    updated_keys = 0
    for fc in curves:
        kps = getattr(fc, "keyframe_points", None)
        if not kps:
            continue
        for kp in kps:
            f_pos = float(kp.co[0])
            if frame_min is not None and f_pos < float(frame_min) - 1e-4:
                continue
            if frame_max is not None and f_pos > float(frame_max) + 1e-4:
                continue
            with contextlib.suppress(Exception):
                kp.interpolation = interp
            if interp == "BEZIER":
                with contextlib.suppress(Exception):
                    kp.handle_left_type = handle
                    kp.handle_right_type = handle
            updated_keys += 1
        with contextlib.suppress(Exception):
            fc.update()

    return {
        "fcurvesCount": len(curves),
        "updatedKeyframes": updated_keys,
        "interpolation": interp,
        "handleType": handle,
        "slottedActionsUsed": used_slotted,
    }


def _clear_action_range(arm_obj, frame_min: int, frame_max: int) -> int:
    curves, _ = _iter_action_fcurves(arm_obj)
    removed = 0
    for fc in curves:
        kps = getattr(fc, "keyframe_points", None)
        if not kps:
            continue
        for idx in range(len(kps) - 1, -1, -1):
            kp = kps[idx]
            f_pos = float(kp.co[0])
            if float(frame_min) - 1e-4 <= f_pos <= float(frame_max) + 1e-4:
                with contextlib.suppress(Exception):
                    kps.remove(kp, fast=True)
                    removed += 1
        with contextlib.suppress(Exception):
            fc.update()
    return removed


def _resolve_hand_chains(arm_obj) -> dict:
    return {
        "left": {
            "upperarm": _find_bone_by_candidates(arm_obj, ("upperarm_l", "lShldrBend", "lShldr", "l_upperarm", "LeftUpperArm", "upper_arm.L")),
            "forearm": _find_bone_by_candidates(arm_obj, ("lowerarm_l", "lForearmBend", "lForeArm", "l_forearm", "LeftLowerArm", "forearm.L")),
            "hand": _find_bone_by_candidates(arm_obj, ("hand_l", "lHand", "l_hand", "LeftHand", "hand.L")),
        },
        "right": {
            "upperarm": _find_bone_by_candidates(arm_obj, ("upperarm_r", "rShldrBend", "rShldr", "r_upperarm", "RightUpperArm", "upper_arm.R")),
            "forearm": _find_bone_by_candidates(arm_obj, ("lowerarm_r", "rForearmBend", "rForeArm", "r_forearm", "RightLowerArm", "forearm.R")),
            "hand": _find_bone_by_candidates(arm_obj, ("hand_r", "rHand", "r_hand", "RightHand", "hand.R")),
        },
    }


def _apply_hand_ik_pins(arm_obj, hand_contacts: list, dense_step: int = 1) -> dict:
    if not isinstance(hand_contacts, list) or not hand_contacts:
        return {"applied": False, "pinnedHands": []}

    scene = bpy.context.scene
    hands = _resolve_hand_chains(arm_obj)
    pinned_summary = []
    prev_frame = int(scene.frame_current)
    created_empties = []
    created_constraints = []

    try:
        for h_item in hand_contacts:
            if not isinstance(h_item, dict):
                continue
            side_raw = str(h_item.get("hand") or h_item.get("side") or "both").strip().lower()
            target_sides = ["left", "right"] if side_raw in ("both", "all") else (["left"] if side_raw in ("left", "l") else (["right"] if side_raw in ("right", "r") else []))
            fs = int(h_item.get("startFrame", h_item.get("frame", scene.frame_start)))
            fe = int(h_item.get("endFrame", h_item.get("frame", fs)))
            f_list = list(range(min(fs, fe), max(fs, fe) + 1, max(1, dense_step)))
            if max(fs, fe) not in f_list:
                f_list.append(max(fs, fe))

            for side in target_sides:
                ch = hands.get(side)
                if not ch or ch["forearm"] is None or ch["hand"] is None:
                    continue

                scene.frame_set(f_list[0])
                bpy.context.view_layer.update()
                anchor_raw = h_item.get("anchorWorld")
                if isinstance(anchor_raw, (list, tuple)) and len(anchor_raw) == 3:
                    anchor_pos = Vector((float(anchor_raw[0]), float(anchor_raw[1]), float(anchor_raw[2])))
                else:
                    anchor_pos = (arm_obj.matrix_world @ ch["hand"].head).copy()

                emp = bpy.data.objects.new(f"Hub_HandIK_{side}", None)
                emp.empty_display_type = "PLAIN_AXES"
                emp.empty_display_size = 0.08
                emp.location = anchor_pos
                scene.collection.objects.link(emp)
                created_empties.append(emp)

                ik_con = ch["forearm"].constraints.new("IK")
                ik_con.target = emp
                ik_con.chain_count = 2 if ch["upperarm"] is not None else 1
                created_constraints.append((ch["forearm"], ik_con))

                solved = {}
                for f in f_list:
                    scene.frame_set(f)
                    emp.location = anchor_pos
                    bpy.context.view_layer.update()
                    frame_mats = {}
                    for role in ("upperarm", "forearm", "hand"):
                        if ch[role] is not None:
                            frame_mats[role] = ch[role].matrix.copy()
                    solved[f] = frame_mats

                for pb, c_obj in list(created_constraints):
                    if pb == ch["forearm"]:
                        with contextlib.suppress(Exception):
                            pb.constraints.remove(c_obj)
                        created_constraints.remove((pb, c_obj))

                for f in f_list:
                    scene.frame_set(f)
                    bpy.context.view_layer.update()
                    for role in ("upperarm", "forearm", "hand"):
                        pb = ch[role]
                        if pb is not None and role in solved[f]:
                            pb.matrix = solved[f][role]
                            bpy.context.view_layer.update()
                            _insert_pose_bone_rotation_key(pb, f)

                pinned_summary.append({"side": side, "frames": [f_list[0], f_list[-1]], "anchor": [round(anchor_pos.x, 4), round(anchor_pos.y, 4), round(anchor_pos.z, 4)]})
    finally:
        for pb, c_obj in created_constraints:
            with contextlib.suppress(Exception):
                pb.constraints.remove(c_obj)
        for emp in created_empties:
            with contextlib.suppress(Exception):
                bpy.data.objects.remove(emp, do_unlink=True)
        with contextlib.suppress(Exception):
            scene.frame_set(prev_frame)
            bpy.context.view_layer.update()

    return {"applied": len(pinned_summary) > 0, "pinnedHands": pinned_summary}


def _pose_to_pose_animate(payload: dict) -> dict:
    scene = bpy.context.scene
    target_name = payload.get("target")
    arm_obj = bpy.data.objects.get(target_name) if target_name else None
    if arm_obj is None:
        arm_obj = (
            bpy.context.active_object
            if (bpy.context.active_object and bpy.context.active_object.type == "ARMATURE")
            else next((o for o in scene.objects if o.type == "ARMATURE"), None)
        )
    if arm_obj is None or arm_obj.type != "ARMATURE":
        return {"ok": False, "output": "", "error": "Арматура для pose_to_pose_animate не найдена."}

    fps_val = max(1, min(240, int(payload.get("fps", 30))))
    scene.render.fps = fps_val
    scene.render.fps_base = 1.0

    interpolation = str(payload.get("interpolation") or "BEZIER").strip().upper()
    handle_type = str(payload.get("handleType") or "AUTO_CLAMPED").strip().upper()
    clear_range = _parse_bool_flag(payload.get("clearRange"), False)

    # Нормализуем вход: poses[] ИЛИ keyframes[] ИЛИ startPose/endPose
    pose_entries = []
    raw_poses = payload.get("poses")
    if isinstance(raw_poses, list) and raw_poses:
        for p_idx, p_item in enumerate(raw_poses):
            if not isinstance(p_item, dict):
                continue
            f_val = int(p_item.get("frame", p_idx * 15))
            pose_entries.append({
                "frame": f_val,
                "label": str(p_item.get("label") or f"pose_{p_idx}"),
                "bones": p_item.get("bones") if isinstance(p_item.get("bones"), (dict, list)) else {},
                "rootLocation": p_item.get("rootLocation"),
                "pelvisLocation": p_item.get("pelvisLocation"),
                "ikConstraints": p_item.get("ikConstraints"),
            })
    else:
        for block_key, def_frame in (("startPose", 0), ("endPose", 30)):
            blk = payload.get(block_key)
            if isinstance(blk, dict):
                pose_entries.append({
                    "frame": int(blk.get("frame", def_frame)),
                    "label": str(blk.get("label") or block_key),
                    "bones": blk.get("bones") if isinstance(blk.get("bones"), (dict, list)) else {},
                    "rootLocation": blk.get("rootLocation"),
                    "pelvisLocation": blk.get("pelvisLocation"),
                    "ikConstraints": blk.get("ikConstraints"),
                })

    flat_keyframes = payload.get("keyframes") if isinstance(payload.get("keyframes"), list) else []
    if not pose_entries and not flat_keyframes:
        return {
            "ok": False,
            "output": "",
            "error": "pose_to_pose_animate требует непустой массив poses, startPose/endPose или keyframes.",
        }

    # Собираем диапазон кадров
    all_frames = []
    for pe in pose_entries:
        all_frames.append(int(pe["frame"]))
    for kf in flat_keyframes:
        if isinstance(kf, dict) and kf.get("frame") is not None:
            all_frames.append(int(kf["frame"]))
    if not all_frames:
        all_frames = [int(scene.frame_current)]

    frame_min = min(all_frames)
    frame_max = max(all_frames)
    scene.frame_start = min(int(scene.frame_start), frame_min) if scene.frame_start > 0 else frame_min
    scene.frame_end = max(int(scene.frame_end), frame_max)

    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="POSE")

    removed_keys = 0
    if clear_range:
        removed_keys = _clear_action_range(arm_obj, frame_min, frame_max)

    applied_bones = []
    missing_bones = []
    collected_hand_ik = []
    collected_foot_ik = []
    prev_frame = int(scene.frame_current)

    def _apply_single_bone_transform(bone_query: str, spec, frame_int: int) -> None:
        pb = _find_bone_by_candidates(arm_obj, (bone_query,))
        if pb is None:
            if bone_query not in missing_bones:
                missing_bones.append(bone_query)
            return

        pb.rotation_mode = "XYZ"
        rot_deg = None
        loc_vec = None
        scale_vec = None
        if isinstance(spec, (list, tuple)) and len(spec) == 3:
            rot_deg = spec
        elif isinstance(spec, dict):
            rot_deg = spec.get("rotationDeg") or spec.get("rotation")
            loc_vec = spec.get("location")
            scale_vec = spec.get("scale")

        if isinstance(rot_deg, (list, tuple)) and len(rot_deg) == 3:
            pb.rotation_euler = Euler([math.radians(float(a)) for a in rot_deg], "XYZ")
            pb.keyframe_insert(data_path="rotation_euler", frame=frame_int)
        if isinstance(loc_vec, (list, tuple)) and len(loc_vec) == 3:
            pb.location = Vector([float(v) for v in loc_vec])
            pb.keyframe_insert(data_path="location", frame=frame_int)
        if isinstance(scale_vec, (list, tuple)) and len(scale_vec) == 3:
            pb.scale = Vector([float(v) for v in scale_vec])
            pb.keyframe_insert(data_path="scale", frame=frame_int)

        if pb.name not in applied_bones:
            applied_bones.append(pb.name)

    try:
        for pe in sorted(pose_entries, key=lambda x: int(x["frame"])):
            f_int = int(pe["frame"])
            scene.frame_set(f_int)

            if isinstance(pe.get("rootLocation"), (list, tuple)) and len(pe["rootLocation"]) == 3:
                root_pb = _find_bone_by_candidates(arm_obj, ("root", "hip", "pelvis", "Hips"))
                if root_pb is not None:
                    root_pb.location = Vector([float(v) for v in pe["rootLocation"]])
                    root_pb.keyframe_insert(data_path="location", frame=f_int)
                    if root_pb.name not in applied_bones:
                        applied_bones.append(root_pb.name)

            if isinstance(pe.get("pelvisLocation"), (list, tuple)) and len(pe["pelvisLocation"]) == 3:
                pelvis_pb = _find_bone_by_candidates(arm_obj, ("pelvis", "hip", "Hips"))
                if pelvis_pb is not None:
                    pelvis_pb.location = Vector([float(v) for v in pe["pelvisLocation"]])
                    pelvis_pb.keyframe_insert(data_path="location", frame=f_int)
                    if pelvis_pb.name not in applied_bones:
                        applied_bones.append(pelvis_pb.name)

            bones_spec = pe.get("bones")
            if isinstance(bones_spec, dict):
                for b_name, b_val in bones_spec.items():
                    _apply_single_bone_transform(str(b_name).strip(), b_val, f_int)
            elif isinstance(bones_spec, list):
                for b_item in bones_spec:
                    if isinstance(b_item, dict) and b_item.get("bone"):
                        _apply_single_bone_transform(str(b_item["bone"]).strip(), b_item, f_int)

            ik_c = pe.get("ikConstraints")
            if isinstance(ik_c, dict):
                if isinstance(ik_c.get("feet"), list):
                    collected_foot_ik.extend(ik_c["feet"])
                if isinstance(ik_c.get("hands"), list):
                    collected_hand_ik.extend(ik_c["hands"])

        for kf in flat_keyframes:
            if not isinstance(kf, dict) or not kf.get("bone"):
                continue
            f_int = int(kf.get("frame", scene.frame_current))
            scene.frame_set(f_int)
            _apply_single_bone_transform(str(kf["bone"]).strip(), kf, f_int)

        bpy.context.view_layer.update()

        # Опциональный IK-пиннинг кистей рук
        hand_contacts = payload.get("handContacts") if isinstance(payload.get("handContacts"), list) else []
        if collected_hand_ik:
            hand_contacts = list(hand_contacts) + collected_hand_ik
        hand_result = None
        if hand_contacts:
            hand_result = _apply_hand_ik_pins(arm_obj, hand_contacts, dense_step=max(1, int(payload.get("denseSampleStep", 1))))

        # Опциональный IK-пиннинг стоп + компенсация высоты таза по полу
        keep_feet = _parse_bool_flag(payload.get("keepFeetOnFloor"), False)
        pin_feet = payload.get("pinFeet")
        foot_contacts = payload.get("footContacts")
        if collected_foot_ik and not isinstance(foot_contacts, list):
            foot_contacts = collected_foot_ik

        foot_ik_result = None
        wants_foot_ik = keep_feet or (pin_feet is not None and pin_feet is not False) or (foot_contacts is not None and str(foot_contacts).lower() not in ("none", "false", ""))
        if wants_foot_ik:
            ik_payload = {
                "target": arm_obj.name,
                "feet": foot_contacts if isinstance(foot_contacts, str) else ("both" if keep_feet or pin_feet is True else (str(pin_feet) if isinstance(pin_feet, str) else "both")),
                "pinMode": str(payload.get("pinMode") or ("snap_floor" if keep_feet and pin_feet is None else "hybrid")),
                "floorZ": float(payload.get("floorZ", 0.0)),
                "bakeToKeyframes": _parse_bool_flag(payload.get("bakeToKeyframes"), True),
                "adjustPelvisZ": _parse_bool_flag(payload.get("adjustPelvisZ"), True),
                "denseSampleStep": int(payload.get("denseSampleStep", 2 if len(all_frames) >= 2 else 1)),
                "frames": sorted(set(all_frames)),
            }
            if payload.get("soleOffsetZ") is not None:
                ik_payload["soleOffsetZ"] = float(payload["soleOffsetZ"])
            if isinstance(foot_contacts, list):
                ik_payload["contacts"] = foot_contacts
            ik_res = _apply_foot_ik_contacts(ik_payload)
            foot_ik_result = ik_res.get("data")

        curve_info = _apply_action_curve_interpolation(
            arm_obj,
            interpolation=interpolation,
            handle_type=handle_type,
            frame_min=frame_min,
            frame_max=frame_max,
        )
    finally:
        with contextlib.suppress(Exception):
            scene.frame_set(prev_frame)
            bpy.context.view_layer.update()

    _mark_command("pose_to_pose_animate")
    return {
        "ok": True,
        "output": (
            f"Анимация pose_to_pose_animate ({fps_val} FPS, {interpolation}/{handle_type}) на {arm_obj.name}: "
            f"кадры {frame_min}..{frame_max}, костей={len(applied_bones)}, кривых={curve_info['fcurvesCount']}."
        ),
        "error": "",
        "data": {
            "armature": arm_obj.name,
            "fps": fps_val,
            "frameStart": frame_min,
            "frameEnd": frame_max,
            "frames": sorted(set(all_frames)),
            "poseCount": len(pose_entries) if pose_entries else len(set(all_frames)),
            "appliedBones": applied_bones,
            "missingBones": missing_bones,
            "removedKeysInRange": removed_keys,
            "interpolation": curve_info["interpolation"],
            "handleType": curve_info["handleType"],
            "slottedActionsUsed": curve_info["slottedActionsUsed"],
            "fcurvesCount": curve_info["fcurvesCount"],
            "footIk": foot_ik_result,
            "handContacts": hand_result,
        },
    }


def _blender_to_cm_factor(scene) -> float:
    unit_settings = getattr(scene, "unit_settings", None)
    scale_len = float(getattr(unit_settings, "scale_length", 1.0) or 1.0) if unit_settings else 1.0
    return 100.0 * scale_len


def _ensure_slotted_action(id_owner, action_name: str):
    if id_owner is None:
        return None
    ad = getattr(id_owner, "animation_data", None)
    if ad is None and hasattr(id_owner, "animation_data_create"):
        ad = id_owner.animation_data_create()
    if ad is None:
        return None
    if ad.action is None:
        ad.action = bpy.data.actions.new(name=action_name)
    act = ad.action
    if act is not None and hasattr(act, "slots") and getattr(ad, "action_slot", None) is None:
        slot = None
        if len(act.slots) > 0:
            slot = act.slots[0]
        elif hasattr(act.slots, "new"):
            with contextlib.suppress(Exception):
                slot = act.slots.new(
                    id_type=getattr(id_owner, "id_type", "OBJECT"),
                    name=getattr(id_owner, "name", action_name),
                )
        if slot is not None:
            with contextlib.suppress(Exception):
                ad.action_slot = slot
    return ad


def _solver_vec_from_blender_pos(vec, factor_cm: float) -> dict:
    return {
        "x": round(float(vec.x) * factor_cm, 4),
        "y": round(float(vec.y) * factor_cm, 4),
        "z": round(float(vec.z) * factor_cm, 4),
    }


def _solver_quat_from_blender(q) -> dict:
    qn = q.normalized() if q.length > 1e-8 else Quaternion((1.0, 0.0, 0.0, 0.0))
    return {
        "x": round(float(qn.x), 6),
        "y": round(float(qn.y), 6),
        "z": round(float(qn.z), 6),
        "w": round(float(qn.w), 6),
    }


def _detect_blender_skeleton_type(arm_obj, skeleton_hint: str | None = None) -> str:
    bone_names = set(arm_obj.pose.bones.keys()) if arm_obj and arm_obj.pose else set()
    if "l_upperarm" in bone_names or "spine4" in bone_names:
        return "Genesis9"
    if "lShldrBend" in bone_names or "abdomenLower" in bone_names:
        return skeleton_hint if (skeleton_hint and skeleton_hint.startswith("Genesis")) else "Genesis8Female"
    if "upperarm_l" in bone_names and "clavicle_l" in bone_names:
        return "Ue5Mannequin"
    if "LeftUpperArm" in bone_names or "Hips" in bone_names:
        return "UnityHumanoid"
    if skeleton_hint and skeleton_hint != "None":
        return skeleton_hint
    return "Genesis8Female"


def _is_mesh_clothing_for_armature(obj, body_mesh_name: str | None) -> bool:
    if obj.name == body_mesh_name:
        return False
    low = obj.name.lower()
    cloth_kw = (
        "cloth", "dress", "shirt", "jacket", "coat", "pants", "skirt", "trouser",
        "boots", "shoes", "heel", "armor", "cloak", "robe", "hood", "glove",
        "belt", "garment", "outfit", "hair", "bra", "panties", "shorts",
    )
    return any(k in low for k in cloth_kw) or body_mesh_name is not None


def _collect_armature_bound_meshes(scene, arm_obj) -> list:
    bound = []
    for obj in scene.objects:
        if obj.type != "MESH" or obj.data is None:
            continue
        is_bound = (obj.parent == arm_obj)
        if not is_bound:
            for mod in getattr(obj, "modifiers", []):
                if mod.type == "ARMATURE" and getattr(mod, "object", None) == arm_obj:
                    is_bound = True
                    break
        if is_bound:
            bound.append(obj)
    return bound


def _topological_pose_bones(arm_obj) -> list:
    ordered = []
    visited = set()

    def visit(pb):
        if pb.name in visited:
            return
        if pb.parent is not None:
            visit(pb.parent)
        visited.add(pb.name)
        ordered.append(pb)

    for pb in arm_obj.pose.bones:
        visit(pb)
    return ordered


def _capture_scene_pose_hierarchy(payload: dict) -> dict:
    scene = bpy.context.scene
    target_name = payload.get("target") or payload.get("armatureName")
    arm_obj = bpy.data.objects.get(target_name) if target_name else None
    if arm_obj is None:
        arm_obj = (
            bpy.context.active_object
            if (bpy.context.active_object and bpy.context.active_object.type == "ARMATURE")
            else next((o for o in scene.objects if o.type == "ARMATURE"), None)
        )
    if arm_obj is None or arm_obj.type != "ARMATURE":
        return {"ok": False, "output": "", "error": "Арматура для capture_scene_pose_hierarchy не найдена."}

    bpy.context.view_layer.update()
    factor_cm = _blender_to_cm_factor(scene)
    skeleton_hint = str(payload.get("skeletonHint") or "").strip() or None
    skeleton_type = _detect_blender_skeleton_type(arm_obj, skeleton_hint)

    arm_world = arm_obj.matrix_world
    ordered_bones = _topological_pose_bones(arm_obj)
    world_pos_by_name = {}
    world_rot_by_name = {}
    bones_out = []

    for pb in ordered_bones:
        bone_world = arm_world @ pb.matrix
        w_pos, w_rot, w_scale = bone_world.decompose()
        world_pos_by_name[pb.name] = w_pos
        world_rot_by_name[pb.name] = w_rot

        parent_name = pb.parent.name if pb.parent is not None else None
        if parent_name and parent_name in world_pos_by_name:
            p_pos = world_pos_by_name[parent_name]
            p_rot = world_rot_by_name[parent_name]
            local_pos_v = p_rot.inverted() @ (w_pos - p_pos)
            local_rot_q = p_rot.inverted() @ w_rot
            cal_len_cm = float((w_pos - p_pos).length * factor_cm)
        else:
            local_pos_v = w_pos
            local_rot_q = w_rot
            cal_len_cm = 0.0

        bones_out.append({
            "name": pb.name,
            "parent_name": parent_name,
            "world_position": _solver_vec_from_blender_pos(w_pos, factor_cm),
            "world_rotation": _solver_quat_from_blender(w_rot),
            "local_position": _solver_vec_from_blender_pos(local_pos_v, factor_cm),
            "local_rotation": _solver_quat_from_blender(local_rot_q),
            "scale": {
                "x": round(float(w_scale.x), 4),
                "y": round(float(w_scale.y), 4),
                "z": round(float(w_scale.z), 4),
            },
            "calibrated_length_cm": round(cal_len_cm, 3),
        })

    # Считываем существующие ключевые кадры с Action / Slotted Actions арматуры
    keyframe_poses = []
    curves, _ = _iter_action_fcurves(arm_obj)
    frame_set = set()
    for fc in curves:
        for kp in getattr(fc, "keyframe_points", []):
            frame_set.add(int(round(float(kp.co[0]))))
    sampled_frames = sorted(frame_set)[:24]
    if sampled_frames:
        prev_frame = int(scene.frame_current)
        try:
            for f_int in sampled_frames:
                scene.frame_set(f_int)
                bpy.context.view_layer.update()
                pose_bones = {}
                w_rot_map = {}
                w_pos_map = {}
                for pb in ordered_bones:
                    bw = arm_obj.matrix_world @ pb.matrix
                    wp, wr, _ = bw.decompose()
                    w_pos_map[pb.name] = wp
                    w_rot_map[pb.name] = wr
                    if pb.parent and pb.parent.name in w_rot_map:
                        lp = w_rot_map[pb.parent.name].inverted() @ (wp - w_pos_map[pb.parent.name])
                        lr = w_rot_map[pb.parent.name].inverted() @ wr
                    else:
                        lp = wp
                        lr = wr
                    pose_bones[pb.name] = {
                        "local_position": _solver_vec_from_blender_pos(lp, factor_cm),
                        "local_rotation": _solver_quat_from_blender(lr),
                    }
                keyframe_poses.append({"frame": f_int, "bones": pose_bones})
        finally:
            with contextlib.suppress(Exception):
                scene.frame_set(prev_frame)
                bpy.context.view_layer.update()

    bound_meshes = _collect_armature_bound_meshes(scene, arm_obj)
    bound_set = set(o.name for o in bound_meshes)

    body_mesh_name = None
    max_verts = -1
    for m_obj in bound_meshes:
        low_m = m_obj.name.lower()
        is_explicit_cloth = any(k in low_m for k in ("cloth", "dress", "shirt", "jacket", "skirt", "pants", "shoes", "boots", "hair"))
        v_count = len(m_obj.data.vertices)
        if not is_explicit_cloth and v_count > max_verts:
            max_verts = v_count
            body_mesh_name = m_obj.name

    morph_targets = []
    for m_obj in bound_meshes:
        sk = getattr(m_obj.data, "shape_keys", None)
        if sk is None:
            continue
        is_cloth = _is_mesh_clothing_for_armature(m_obj, body_mesh_name)
        for kb in getattr(sk, "key_blocks", []):
            if kb.name == "Basis":
                continue
            morph_targets.append({
                "mesh_name": m_obj.name,
                "morph_name": kb.name,
                "value": round(float(kb.value), 4),
                "is_clothing_mesh": is_cloth,
            })

    prop_nodes = []
    for obj in scene.objects:
        if obj == arm_obj or obj.type in ("CAMERA", "LIGHT", "ARMATURE"):
            continue
        if obj.name in bound_set:
            continue
        pw_pos, pw_rot, pw_scale = obj.matrix_world.decompose()
        p_name = None
        if getattr(obj, "parent", None) is not None:
            p_name = obj.parent_bone if getattr(obj, "parent_bone", "") else obj.parent.name
        prop_nodes.append({
            "name": obj.name,
            "parent_name": p_name,
            "world_position": _solver_vec_from_blender_pos(pw_pos, factor_cm),
            "world_rotation": _solver_quat_from_blender(pw_rot),
            "scale": {
                "x": round(float(pw_scale.x), 4),
                "y": round(float(pw_scale.y), 4),
                "z": round(float(pw_scale.z), 4),
            },
        })

    data = {
        "active_station": "Blender",
        "skeleton_type": skeleton_type,
        "archetype": "humanoid",
        "armature_name": arm_obj.name,
        "bones": bones_out,
        "keyframe_poses": keyframe_poses,
        "prop_nodes": prop_nodes,
        "morph_targets": morph_targets,
    }
    return {
        "ok": True,
        "output": f"Захвачена иерархия позы Blender ({arm_obj.name}): костей={len(bones_out)}, пропсов={len(prop_nodes)}, морфов={len(morph_targets)}.",
        "error": "",
        "data": data,
    }


def _apply_baked_animation(payload: dict) -> dict:
    scene = bpy.context.scene
    target_name = payload.get("target")
    arm_obj = bpy.data.objects.get(target_name) if target_name else None
    if arm_obj is None:
        arm_obj = (
            bpy.context.active_object
            if (bpy.context.active_object and bpy.context.active_object.type == "ARMATURE")
            else next((o for o in scene.objects if o.type == "ARMATURE"), None)
        )
    if arm_obj is None or arm_obj.type != "ARMATURE":
        return {"ok": False, "output": "", "error": "Арматура для apply_baked_animation не найдена."}

    frames = payload.get("frames")
    if not isinstance(frames, list) or len(frames) == 0:
        return {"ok": False, "output": "", "error": "apply_baked_animation требует непустой массив frames."}

    with contextlib.suppress(Exception):
        bpy.ops.ed.undo_push(message=f"Universal3DHub apply_baked_animation ({arm_obj.name})")

    fps_val = max(1, min(240, int(payload.get("fps", 30))))
    scene.render.fps = fps_val
    scene.render.fps_base = 1.0

    factor_cm = _blender_to_cm_factor(scene)
    cm_to_blender = 1.0 / factor_cm if factor_cm > 1e-6 else 0.01
    clear_range = _parse_bool_flag(payload.get("clear_range"), True)

    sorted_frames = sorted(
        (f for f in frames if isinstance(f, dict)),
        key=lambda f: int(f.get("frame", 0)),
    )
    all_frame_nums = [int(f.get("frame", 0)) for f in sorted_frames]
    frame_min = min(all_frame_nums)
    frame_max = max(all_frame_nums)
    scene.frame_start = min(int(scene.frame_start), frame_min) if scene.frame_start > 0 else frame_min
    scene.frame_end = max(int(scene.frame_end), frame_max)

    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    with contextlib.suppress(Exception):
        bpy.ops.object.mode_set(mode="POSE")

    _ensure_slotted_action(arm_obj, f"{arm_obj.name}_BioAction")

    # Кэш костей (case-insensitive + stripped .001)
    pbone_cache = {}
    pbone_lower = {}
    for pb in arm_obj.pose.bones:
        pbone_cache[pb.name] = pb
        pbone_lower[pb.name.lower()] = pb
        pbone_lower[_SUFFIX_RE.sub("", pb.name).lower()] = pb

    ordered_bones = _topological_pose_bones(arm_obj)

    # Кэш пропсов и ShapeKeys (тело + одежда)
    prop_cache = {}
    prop_lower = {}
    for obj in scene.objects:
        prop_cache[obj.name] = obj
        prop_lower[obj.name.lower()] = obj

    morph_cache: dict[str, list] = {}
    morph_lower: dict[str, list] = {}
    bound_meshes = _collect_armature_bound_meshes(scene, arm_obj)
    for m_obj in bound_meshes:
        sk = getattr(m_obj.data, "shape_keys", None)
        if sk is None:
            continue
        for kb in getattr(sk, "key_blocks", []):
            if kb.name == "Basis":
                continue
            morph_cache.setdefault(kb.name, []).append((sk, kb))
            morph_lower.setdefault(kb.name.lower(), []).append((sk, kb))

    if clear_range:
        _clear_action_range(arm_obj, frame_min, frame_max)
        for sk_list in morph_cache.values():
            for sk_owner, _kb in sk_list:
                _clear_action_range(sk_owner, frame_min, frame_max)

    arm_world = arm_obj.matrix_world
    arm_inv_mat = arm_world.inverted()
    arm_inv_rot = arm_world.to_quaternion().inverted()

    rest_rel_by_bone = {}
    for pb in ordered_bones:
        if pb.parent is not None:
            rest_rel_by_bone[pb.name] = pb.parent.bone.matrix_local.inverted() @ pb.bone.matrix_local
        else:
            rest_rel_by_bone[pb.name] = pb.bone.matrix_local.copy()

    def _resolve_pbone(name_str: str):
        pb = pbone_cache.get(name_str) or pbone_lower.get(name_str.lower())
        if pb is None:
            pb = _find_bone_by_candidates(arm_obj, (name_str,))
        return pb

    applied_bone_keys = 0
    applied_prop_keys = 0
    applied_morph_keys = 0
    missing_bones = []
    missing_props = []
    slotted_morph_owners = set()
    slotted_prop_owners = set()
    prev_frame = int(scene.frame_current)

    try:
        for fr in sorted_frames:
            f_int = int(fr.get("frame", 0))
            scene.frame_set(f_int)

            bones_map = fr.get("bones") if isinstance(fr.get("bones"), dict) else {}
            frame_by_pbone_name = {}
            for b_key, b_val in bones_map.items():
                pb = _resolve_pbone(str(b_key))
                if pb is None:
                    if str(b_key) not in missing_bones:
                        missing_bones.append(str(b_key))
                    continue
                frame_by_pbone_name[pb.name] = b_val

            frame_arm_mats = {}
            for pb in ordered_bones:
                b_val = frame_by_pbone_name.get(pb.name)
                if b_val is None or not isinstance(b_val, dict):
                    frame_arm_mats[pb.name] = pb.matrix.copy()
                    continue

                wr = b_val.get("world_rotation")
                lr = b_val.get("local_rotation")
                parent_arm_mat = frame_arm_mats.get(pb.parent.name, pb.parent.matrix) if pb.parent else Matrix.Identity(4)
                rest_rel = rest_rel_by_bone[pb.name]
                ref_mat = parent_arm_mat @ rest_rel

                if isinstance(wr, dict):
                    w_quat = Quaternion((
                        float(wr.get("w", 1.0)),
                        float(wr.get("x", 0.0)),
                        float(wr.get("y", 0.0)),
                        float(wr.get("z", 0.0)),
                    )).normalized()
                    target_arm_rot = arm_inv_rot @ w_quat
                elif isinstance(lr, dict):
                    l_quat = Quaternion((
                        float(lr.get("w", 1.0)),
                        float(lr.get("x", 0.0)),
                        float(lr.get("y", 0.0)),
                        float(lr.get("z", 0.0)),
                    )).normalized()
                    if pb.parent is not None:
                        target_arm_rot = parent_arm_mat.to_quaternion() @ l_quat
                    else:
                        target_arm_rot = arm_inv_rot @ l_quat
                else:
                    target_arm_rot = ref_mat.to_quaternion()

                is_root_bone = (pb.parent is None) or (pb.name.lower() in ("pelvis", "hips", "hip", "root"))
                wp = b_val.get("world_position")
                if is_root_bone and isinstance(wp, dict):
                    w_pos_vec = Vector((
                        float(wp.get("x", 0.0)),
                        float(wp.get("y", 0.0)),
                        float(wp.get("z", 0.0)),
                    )) * cm_to_blender
                    target_arm_pos = arm_inv_mat @ w_pos_vec
                else:
                    target_arm_pos = ref_mat.to_translation()

                target_arm_mat = Matrix.Translation(target_arm_pos) @ target_arm_rot.to_matrix().to_4x4()
                basis_mat = ref_mat.inverted() @ target_arm_mat

                pb.rotation_mode = "QUATERNION"
                pb.rotation_quaternion = basis_mat.to_quaternion()
                pb.keyframe_insert(data_path="rotation_quaternion", frame=f_int)
                if is_root_bone and isinstance(wp, dict):
                    pb.location = basis_mat.to_translation()
                    pb.keyframe_insert(data_path="location", frame=f_int)

                frame_arm_mats[pb.name] = target_arm_mat
                applied_bone_keys += 1

            props_map = fr.get("props") if isinstance(fr.get("props"), dict) else {}
            for p_key, p_val in props_map.items():
                if not isinstance(p_val, dict):
                    continue
                p_obj = prop_cache.get(str(p_key)) or prop_lower.get(str(p_key).lower())
                if p_obj is None:
                    if str(p_key) not in missing_props:
                        missing_props.append(str(p_key))
                    continue
                if id(p_obj) not in slotted_prop_owners:
                    _ensure_slotted_action(p_obj, f"{p_obj.name}_SocketAction")
                    if clear_range:
                        _clear_action_range(p_obj, frame_min, frame_max)
                    slotted_prop_owners.add(id(p_obj))

                p_wp = p_val.get("world_position")
                if isinstance(p_wp, dict):
                    p_obj.location = Vector((
                        float(p_wp.get("x", 0.0)),
                        float(p_wp.get("y", 0.0)),
                        float(p_wp.get("z", 0.0)),
                    )) * cm_to_blender
                    p_obj.keyframe_insert(data_path="location", frame=f_int)

                p_wr = p_val.get("world_rotation")
                if isinstance(p_wr, dict):
                    p_obj.rotation_mode = "QUATERNION"
                    p_obj.rotation_quaternion = Quaternion((
                        float(p_wr.get("w", 1.0)),
                        float(p_wr.get("x", 0.0)),
                        float(p_wr.get("y", 0.0)),
                        float(p_wr.get("z", 0.0)),
                    )).normalized()
                    p_obj.keyframe_insert(data_path="rotation_quaternion", frame=f_int)
                applied_prop_keys += 1

            morphs_map = fr.get("morphs") if isinstance(fr.get("morphs"), dict) else {}
            for m_key, m_val in morphs_map.items():
                targets = morph_cache.get(str(m_key)) or morph_lower.get(str(m_key).lower())
                if not targets:
                    continue
                f_val = float(m_val)
                for sk_owner, kb in targets:
                    if id(sk_owner) not in slotted_morph_owners:
                        _ensure_slotted_action(sk_owner, f"{sk_owner.name}_MorphAction")
                        slotted_morph_owners.add(id(sk_owner))
                    kb.value = f_val
                    kb.keyframe_insert(data_path="value", frame=f_int)
                    applied_morph_keys += 1

        curve_info = _apply_action_curve_interpolation(
            arm_obj,
            interpolation="LINEAR",
            handle_type="AUTO_CLAMPED",
            frame_min=frame_min,
            frame_max=frame_max,
        )
    finally:
        with contextlib.suppress(Exception):
            scene.frame_set(prev_frame)
            bpy.context.view_layer.update()

    _mark_command("apply_baked_animation")
    return {
        "ok": True,
        "output": (
            f"Запечена анимация apply_baked_animation ({fps_val} FPS) на {arm_obj.name}: "
            f"кадры {frame_min}..{frame_max}, костей={applied_bone_keys}, пропсов={applied_prop_keys}, морфов={applied_morph_keys}."
        ),
        "error": "",
        "data": {
            "armature": arm_obj.name,
            "fps": fps_val,
            "start_frame": frame_min,
            "end_frame": frame_max,
            "frames_count": len(sorted_frames),
            "applied_bone_keys": applied_bone_keys,
            "applied_prop_keys": applied_prop_keys,
            "applied_morph_keys": applied_morph_keys,
            "missing_bones": missing_bones,
            "missing_props": missing_props,
            "slottedActionsUsed": curve_info["slottedActionsUsed"],
        },
    }


def _compute_object_world_bbox(obj) -> dict:
    min_v = Vector((1e9, 1e9, 1e9))
    max_v = Vector((-1e9, -1e9, -1e9))
    found = False
    with contextlib.suppress(Exception):
        for corner in obj.bound_box:
            wpt = obj.matrix_world @ Vector(corner)
            if all(math.isfinite(float(c)) for c in wpt):
                min_v.x = min(min_v.x, float(wpt.x))
                min_v.y = min(min_v.y, float(wpt.y))
                min_v.z = min(min_v.z, float(wpt.z))
                max_v.x = max(max_v.x, float(wpt.x))
                max_v.y = max(max_v.y, float(wpt.y))
                max_v.z = max(max_v.z, float(wpt.z))
                found = True

    if not found:
        loc = obj.matrix_world.translation
        min_v = Vector((float(loc.x), float(loc.y), float(loc.z)))
        max_v = min_v.copy()

    dims = max_v - min_v
    center = (min_v + max_v) * 0.5
    seat_top_z = float(max_v.z)
    seat_center = [round(float(center.x), 4), round(float(center.y), 4), round(seat_top_z, 4)]

    # Для стульев/диванов со спинкой ищем горизонтальную площадку сиденья между 18% и 74% высоты
    if obj.type == "MESH" and obj.data is not None and len(obj.data.polygons) > 0 and dims.z > 0.15:
        with contextlib.suppress(Exception):
            rot3 = obj.matrix_world.to_3x3()
            low_band = min_v.z + dims.z * 0.18
            high_band = min_v.z + dims.z * 0.74
            bins: dict[int, list] = {}
            for poly in obj.data.polygons:
                wn = (rot3 @ poly.normal)
                if wn.length < 1e-6:
                    continue
                if wn.normalized().z < 0.75:
                    continue
                wc = obj.matrix_world @ poly.center
                wz = float(wc.z)
                if low_band <= wz <= high_band:
                    b_key = int(round(wz * 50.0))  # шаг ~2 см
                    entry = bins.setdefault(b_key, [0.0, 0.0, 0.0, 0.0])
                    area = max(float(poly.area), 1e-5)
                    entry[0] += area
                    entry[1] += float(wc.x) * area
                    entry[2] += float(wc.y) * area
                    entry[3] += wz * area
            if bins:
                best_bin = max(bins.values(), key=lambda item: item[0])
                total_area = best_bin[0]
                if total_area > 0.02:
                    est_z = best_bin[3] / total_area
                    seat_top_z = est_z
                    seat_center = [
                        round(best_bin[1] / total_area, 4),
                        round(best_bin[2] / total_area, 4),
                        round(est_z, 4),
                    ]

    return {
        "min": [round(float(min_v.x), 4), round(float(min_v.y), 4), round(float(min_v.z), 4)],
        "max": [round(float(max_v.x), 4), round(float(max_v.y), 4), round(float(max_v.z), 4)],
        "center": [round(float(center.x), 4), round(float(center.y), 4), round(float(center.z), 4)],
        "dimensions": [round(float(dims.x), 4), round(float(dims.y), 4), round(float(dims.z), 4)],
        "bottomZ": round(float(min_v.z), 4),
        "topZ": round(float(max_v.z), 4),
        "seatTopZ": round(float(seat_top_z), 4),
        "seatCenter": seat_center,
    }


def _classify_spatial_role(obj) -> str:
    lower = obj.name.lower()
    if any(k in lower for k in ("floor", "ground", "terrain", "stage", "plane", "пол")):
        return "floor"
    if any(k in lower for k in ("chair", "sofa", "couch", "bed", "table", "desk", "bench", "stool", "throne", "armchair", "ottoman", "lounger", "mattress", "furniture", "стул", "диван", "кресл", "кроват", "скам")):
        return "furniture"
    if obj.type == "ARMATURE":
        return "character"
    return _classify_qa_layer(obj.name)


def _collect_body_contact_zones(arm_obj) -> dict:
    if arm_obj is None or arm_obj.type != "ARMATURE":
        return {}

    def _pt(candidates: tuple[str, ...], use_tail: bool = False):
        pb = _find_bone_by_candidates(arm_obj, candidates)
        if pb is None:
            return None
        w = arm_obj.matrix_world @ (pb.tail if use_tail else pb.head)
        return [round(float(w.x), 4), round(float(w.y), 4), round(float(w.z), 4)]

    leg_chains = _resolve_leg_chains(arm_obj)
    hand_chains = _resolve_hand_chains(arm_obj)

    pelvis_pb = leg_chains.get("pelvis")
    pelvis_w = (arm_obj.matrix_world @ pelvis_pb.head) if pelvis_pb is not None else None
    left_foot_pb = leg_chains["left"].get("foot")
    right_foot_pb = leg_chains["right"].get("foot")
    left_hand_pb = hand_chains["left"].get("hand")
    right_hand_pb = hand_chains["right"].get("hand")

    zones = {
        "pelvis": [round(float(pelvis_w.x), 4), round(float(pelvis_w.y), 4), round(float(pelvis_w.z), 4)] if pelvis_w else None,
        "leftHeel": [round(float((arm_obj.matrix_world @ left_foot_pb.head).x), 4), round(float((arm_obj.matrix_world @ left_foot_pb.head).y), 4), round(float((arm_obj.matrix_world @ left_foot_pb.head).z), 4)] if left_foot_pb else None,
        "rightHeel": [round(float((arm_obj.matrix_world @ right_foot_pb.head).x), 4), round(float((arm_obj.matrix_world @ right_foot_pb.head).y), 4), round(float((arm_obj.matrix_world @ right_foot_pb.head).z), 4)] if right_foot_pb else None,
        "scapulae": _pt(("spine_03", "chest", "chestUpper", "chestLower", "Spine2", "upper_chest")),
        "leftPalm": [round(float((arm_obj.matrix_world @ left_hand_pb.head).x), 4), round(float((arm_obj.matrix_world @ left_hand_pb.head).y), 4), round(float((arm_obj.matrix_world @ left_hand_pb.head).z), 4)] if left_hand_pb else None,
        "rightPalm": [round(float((arm_obj.matrix_world @ right_hand_pb.head).x), 4), round(float((arm_obj.matrix_world @ right_hand_pb.head).y), 4), round(float((arm_obj.matrix_world @ right_hand_pb.head).z), 4)] if right_hand_pb else None,
        "head": _pt(("head", "Head")),
    }
    return {k: v for k, v in zones.items() if v is not None}


def _inspect_scene_spatial(payload: dict) -> dict:
    scene = bpy.context.scene
    target_arm_name = str(payload.get("target") or "").strip()
    filter_query = str(payload.get("query") or payload.get("targetObject") or "").strip().lower()

    arm_obj = bpy.data.objects.get(target_arm_name) if target_arm_name else None
    if arm_obj is None:
        arm_obj = (
            bpy.context.active_object
            if (bpy.context.active_object and bpy.context.active_object.type == "ARMATURE")
            else next((o for o in scene.objects if o.type == "ARMATURE"), None)
        )

    objects_info = []
    furniture_list = []

    for obj in scene.objects:
        if obj.type not in ("MESH", "ARMATURE") or not obj.visible_get():
            continue
        if filter_query and filter_query not in obj.name.lower() and obj != arm_obj:
            continue

        bbox = _compute_object_world_bbox(obj)
        role = _classify_spatial_role(obj)
        is_furniture = role == "furniture"
        entry = {
            "name": obj.name,
            "type": obj.type,
            "role": role,
            "isFurniture": is_furniture,
            "world_bbox": bbox,
        }
        objects_info.append(entry)
        if is_furniture:
            furniture_list.append(entry)

    contact_zones = _collect_body_contact_zones(arm_obj) if arm_obj else {}
    _mark_command("inspect_scene_spatial")
    return {
        "ok": True,
        "output": f"Пространственный анализ сцены Blender: объектов={len(objects_info)}, мебели={len(furniture_list)}" + (f", арматура={arm_obj.name}" if arm_obj else "") + ".",
        "error": "",
        "data": {
            "armature": arm_obj.name if arm_obj else None,
            "objectCount": len(objects_info),
            "furnitureCount": len(furniture_list),
            "objects": objects_info,
            "furniture": furniture_list,
            "contactZones": contact_zones,
        },
    }


def _aim_pose_bone_world(arm_obj, pb, desired_world_dir: Vector) -> None:
    if pb is None or desired_world_dir.length < 1e-6:
        return
    desired_dir = desired_world_dir.normalized()
    bpy.context.view_layer.update()
    cur_vec = (arm_obj.matrix_world @ pb.tail) - (arm_obj.matrix_world @ pb.head)
    if cur_vec.length < 1e-6:
        return
    cur_dir = cur_vec.normalized()
    rot_world = cur_dir.rotation_difference(desired_dir)
    arm_rot3 = arm_obj.matrix_world.to_3x3()
    if abs(arm_rot3.determinant()) < 1e-9:
        return
    delta_arm3 = arm_rot3.inverted() @ rot_world.to_matrix() @ arm_rot3
    pb.rotation_mode = "XYZ"
    loc, cur_q, scale = pb.matrix.decompose()
    new_rot3 = delta_arm3 @ cur_q.to_matrix()
    pb.matrix = Matrix.Translation(loc) @ new_rot3.to_4x4() @ Matrix.Diagonal(scale.to_4d())
    bpy.context.view_layer.update()


def _resolve_character_meshes(arm_obj) -> list:
    meshes = []
    for obj in bpy.context.scene.objects:
        if obj.type != "MESH" or not obj.visible_get():
            continue
        if obj.parent == arm_obj or any(m.type == "ARMATURE" and m.object == arm_obj for m in obj.modifiers):
            meshes.append(obj)
    return meshes


def _fit_pose_to_surface(payload: dict) -> dict:
    scene = bpy.context.scene
    raw_mode = str(payload.get("mode") or payload.get("poseMode") or "sit_on_object").strip().lower()
    mode_aliases = {
        "sit": "sit_on_object",
        "sit_on_object": "sit_on_object",
        "chair": "sit_on_object",
        "sofa": "sit_on_object",
        "lie": "lie_on_object",
        "lie_on_object": "lie_on_object",
        "sleep": "lie_on_object",
        "bed": "lie_on_object",
        "bridge": "bridge_on_floor",
        "bridge_on_floor": "bridge_on_floor",
        "backbend": "bridge_on_floor",
        "arch": "bridge_on_floor",
        "stand": "stand_on_surface",
        "stand_on_surface": "stand_on_surface",
        "floor": "stand_on_surface",
    }
    mode = mode_aliases.get(raw_mode)
    if mode is None:
        return {
            "ok": False,
            "output": "",
            "error": f"Неподдерживаемый режим fit_pose_to_surface mode='{raw_mode}'. Доступны: sit_on_object, lie_on_object, bridge_on_floor, stand_on_surface.",
        }

    target_name = payload.get("target")
    arm_obj = bpy.data.objects.get(str(target_name)) if target_name else None
    if arm_obj is None:
        arm_obj = (
            bpy.context.active_object
            if (bpy.context.active_object and bpy.context.active_object.type == "ARMATURE")
            else next((o for o in scene.objects if o.type == "ARMATURE"), None)
        )
    if arm_obj is None or arm_obj.type != "ARMATURE":
        return {"ok": False, "output": "", "error": "Арматура для fit_pose_to_surface не найдена."}

    target_obj_name = str(payload.get("targetObject") or payload.get("surfaceObject") or payload.get("furniture") or "").strip()
    surface_obj = bpy.data.objects.get(target_obj_name) if target_obj_name else None
    if surface_obj is None and target_obj_name:
        lower_q = target_obj_name.lower()
        surface_obj = next((o for o in scene.objects if o.type == "MESH" and lower_q in o.name.lower()), None)
    if surface_obj is None and mode in ("sit_on_object", "lie_on_object"):
        surface_obj = next(
            (o for o in scene.objects if o.type == "MESH" and o.visible_get() and _classify_spatial_role(o) == "furniture"),
            None,
        )
        if surface_obj is None:
            return {
                "ok": False,
                "output": "",
                "error": f"Не найден целевой объект мебели (targetObject='{target_obj_name or 'не указан'}') для режима '{mode}'. Сначала вызовите inspect_scene_spatial.",
            }

    floor_z = float(payload.get("floorZ", 0.0))
    seat_offset_z = float(payload.get("seatOffsetZ", payload.get("surfaceMarginZ", 0.015)))
    validate_qa = _parse_bool_flag(payload.get("validateQa"), True)
    run_foot_ik = _parse_bool_flag(payload.get("runFootIk"), True)
    frame_arg = payload.get("frame")
    insert_keyframe = (frame_arg is not None) or _parse_bool_flag(payload.get("keyframe"), False)
    target_frame = int(frame_arg) if frame_arg is not None else int(scene.frame_current)
    if insert_keyframe:
        scene.frame_set(target_frame)

    surface_bbox = _compute_object_world_bbox(surface_obj) if surface_obj is not None else None
    leg_chains = _resolve_leg_chains(arm_obj)
    hand_chains = _resolve_hand_chains(arm_obj)
    pelvis_pb = leg_chains.get("pelvis")
    root_pb = _find_bone_by_candidates(arm_obj, ("root", "Root"))
    mover_pb = pelvis_pb or root_pb

    spine_01 = _find_bone_by_candidates(arm_obj, ("spine_01", "abdomenLower", "abdomen", "Spine", "spine"))
    spine_02 = _find_bone_by_candidates(arm_obj, ("spine_02", "abdomenUpper", "abdomen2", "Spine1", "spine.001"))
    spine_03 = _find_bone_by_candidates(arm_obj, ("spine_03", "chestLower", "chestUpper", "chest", "Spine2", "spine.002"))
    neck_pb = _find_bone_by_candidates(arm_obj, ("neck_01", "neckLower", "neck", "Neck"))

    with contextlib.suppress(Exception):
        bpy.ops.ed.undo_push(message=f"Universal3DHub fit_pose_to_surface ({mode})")

    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="POSE")

    for pb in arm_obj.pose.bones:
        pb.rotation_mode = "XYZ"
        pb.rotation_euler = Euler((0.0, 0.0, 0.0), "XYZ")
        pb.location = Vector((0.0, 0.0, 0.0))
    bpy.context.view_layer.update()

    # Определяем «перед» персонажа в мировых координатах (по стопам или матрице арматуры)
    char_forward = (arm_obj.matrix_world.to_3x3() @ Vector((0.0, -1.0, 0.0))).normalized()
    lf = leg_chains["left"].get("foot")
    lt = leg_chains["left"].get("toe")
    if lf is not None and lt is not None:
        foot_dir = (arm_obj.matrix_world @ lt.head) - (arm_obj.matrix_world @ lf.head)
        foot_dir.z = 0.0
        if foot_dir.length > 0.02:
            char_forward = foot_dir.normalized()

    modified_bones = []
    if mover_pb is not None:
        modified_bones.append(mover_pb)

    def _shift_mover_world(delta_world: Vector) -> None:
        if mover_pb is None:
            return
        arm_inv3 = arm_obj.matrix_world.to_3x3().inverted()
        bone_rest_inv3 = mover_pb.bone.matrix_local.to_3x3().inverted()
        local_delta = bone_rest_inv3 @ (arm_inv3 @ delta_world)
        mover_pb.location = mover_pb.location + local_delta
        bpy.context.view_layer.update()

    def _safe_aim(pb, desired_dir: Vector) -> None:
        if pb is not None:
            _aim_pose_bone_world(arm_obj, pb, desired_dir)
            if pb not in modified_bones:
                modified_bones.append(pb)

    if mode == "sit_on_object":
        seat_center = Vector(surface_bbox["seatCenter"])
        seat_top_z = float(surface_bbox["seatTopZ"])
        # Если указан явный вектор forward в payload или по направлению персонажа
        fwd = Vector((char_forward.x, char_forward.y, 0.0)).normalized()
        thigh_dir = (fwd * 0.96 + Vector((0.0, 0.0, 0.08))).normalized()
        shin_dir = (Vector((0.0, 0.0, -0.98)) + fwd * 0.14).normalized()

        for side in ("left", "right"):
            ch = leg_chains[side]
            _safe_aim(ch.get("thigh"), thigh_dir)
            _safe_aim(ch.get("shin"), shin_dir)
            _safe_aim(ch.get("foot"), fwd)

        # Расслабленные руки на коленях/бёдрах
        for side in ("left", "right"):
            hch = hand_chains[side]
            _safe_aim(hch.get("upperarm"), (Vector((0.0, 0.0, -0.9)) + fwd * 0.35).normalized())
            _safe_aim(hch.get("forearm"), (fwd * 0.85 + Vector((0.0, 0.0, -0.45))).normalized())

        # Опускаем таз на высоту сиденья с учётом половины толщины бёдер (~0.09 м)
        if mover_pb is not None:
            cur_pelvis_w = arm_obj.matrix_world @ mover_pb.head
            target_pelvis_w = Vector((seat_center.x, seat_center.y, seat_top_z + 0.09 + seat_offset_z))
            _shift_mover_world(target_pelvis_w - cur_pelvis_w)

    elif mode == "lie_on_object":
        bed_center = Vector(surface_bbox["center"])
        dims = surface_bbox["dimensions"]
        lie_z = float(surface_bbox["seatTopZ"]) if float(surface_bbox["seatTopZ"]) > float(surface_bbox["bottomZ"]) + 0.05 else float(surface_bbox["topZ"])
        # Определяем длинную горизонтальную ось дивана/кровати
        lie_axis = Vector((1.0, 0.0, 0.0)) if dims[0] >= dims[1] else Vector((0.0, 1.0, 0.0))
        if mover_pb is not None:
            _safe_aim(mover_pb, Vector((0.0, 0.0, 1.0)))  # выравниваем базовый вектор вверх
            # Наклоняем корпус назад на -86..90° вдоль lie_axis
            arm_rot3 = arm_obj.matrix_world.to_3x3()
            supine_rot_w = Vector((0.0, 0.0, 1.0)).rotation_difference(-lie_axis)
            delta_arm3 = arm_rot3.inverted() @ supine_rot_w.to_matrix() @ arm_rot3
            loc_m, cur_qm, scale_m = mover_pb.matrix.decompose()
            mover_pb.matrix = Matrix.Translation(loc_m) @ (delta_arm3 @ cur_qm.to_matrix()).to_4x4() @ Matrix.Diagonal(scale_m.to_4d())
            bpy.context.view_layer.update()

        for side in ("left", "right"):
            ch = leg_chains[side]
            _safe_aim(ch.get("thigh"), (lie_axis * 0.98 + Vector((0.0, 0.0, 0.12))).normalized())
            _safe_aim(ch.get("shin"), (lie_axis * 0.92 + Vector((0.0, 0.0, -0.2))).normalized())

        for sp in (spine_01, spine_02, spine_03):
            _safe_aim(sp, (-lie_axis * 0.99 + Vector((0.0, 0.0, 0.1))).normalized())

        # Выравниваем самую нижнюю точку тела/одежды на lie_z + seat_offset_z
        char_min_z, _ = _estimate_character_mesh_z_bounds(arm_obj)
        if char_min_z is not None and mover_pb is not None:
            cur_pelvis_w = arm_obj.matrix_world @ mover_pb.head
            dx = bed_center.x - cur_pelvis_w.x
            dy = bed_center.y - cur_pelvis_w.y
            dz = (lie_z + seat_offset_z) - char_min_z
            _shift_mover_world(Vector((dx, dy, dz)))

    elif mode == "bridge_on_floor":
        fwd = Vector((char_forward.x, char_forward.y, 0.0)).normalized()
        # Таз приподнят к дуге мостика, спина выгибается назад, руки тянутся к полу позади головы, колени согнуты
        if mover_pb is not None:
            _safe_aim(mover_pb, (Vector((0.0, 0.0, 0.72)) - fwd * 0.68).normalized())
        for sp in (spine_01, spine_02, spine_03, neck_pb):
            _safe_aim(sp, (-fwd * 0.95 - Vector((0.0, 0.0, 0.28))).normalized())

        for side in ("left", "right"):
            hch = hand_chains[side]
            _safe_aim(hch.get("upperarm"), (-fwd * 0.35 - Vector((0.0, 0.0, 0.93))).normalized())
            _safe_aim(hch.get("forearm"), Vector((0.0, 0.0, -1.0)))
            ch = leg_chains[side]
            _safe_aim(ch.get("thigh"), (fwd * 0.85 + Vector((0.0, 0.0, 0.52))).normalized())
            _safe_aim(ch.get("shin"), (Vector((0.0, 0.0, -0.94)) + fwd * 0.34).normalized())
            _safe_aim(ch.get("foot"), fwd)

        # Опускаем или поднимаем так, чтобы нижние конечности (пятки/ладони) стояли на floor_z
        char_min_z, _ = _estimate_character_mesh_z_bounds(arm_obj)
        if char_min_z is not None:
            _shift_mover_world(Vector((0.0, 0.0, floor_z - char_min_z)))

    elif mode == "stand_on_surface":
        surf_z = float(surface_bbox["topZ"]) if surface_bbox is not None else floor_z
        char_min_z, _ = _estimate_character_mesh_z_bounds(arm_obj)
        if char_min_z is not None:
            target_xy = Vector((0.0, 0.0, 0.0))
            if surface_bbox is not None and mover_pb is not None:
                c = Vector(surface_bbox["center"])
                pw = arm_obj.matrix_world @ mover_pb.head
                target_xy = Vector((c.x - pw.x, c.y - pw.y, 0.0))
            _shift_mover_world(Vector((target_xy.x, target_xy.y, (surf_z + max(0.0, seat_offset_z * 0.25)) - char_min_z)))

    # Доп. BVH-проверка проваливания сквозь целевую мебель: мягкий подъём +0.008 м шагами (до 6 итераций)
    bvh_lifts = 0
    if surface_obj is not None and BVHTree is not None and mode in ("sit_on_object", "lie_on_object"):
        char_meshes = _resolve_character_meshes(arm_obj)
        body_meshes = [m for m in char_meshes if _classify_qa_layer(m.name) == "body"] or char_meshes[:1]
        if body_meshes:
            for _ in range(6):
                depsgraph = bpy.context.evaluated_depsgraph_get()
                with contextlib.suppress(Exception):
                    surf_bvh = BVHTree.FromObject(surface_obj, depsgraph)
                    has_overlap = False
                    for bm in body_meshes:
                        bm_bvh = BVHTree.FromObject(bm, depsgraph)
                        if len(bm_bvh.overlap(surf_bvh)) > 12:
                            has_overlap = True
                            break
                    if not has_overlap:
                        break
                    _shift_mover_world(Vector((0.0, 0.0, 0.012)))
                    bvh_lifts += 1

    # Фиксация стоп на полу при сидении/стоянии/мостике
    foot_ik_data = None
    if run_foot_ik and mode in ("sit_on_object", "bridge_on_floor", "stand_on_surface"):
        ik_floor = float(surface_bbox["topZ"]) if (mode == "stand_on_surface" and surface_bbox is not None) else floor_z
        with contextlib.suppress(Exception):
            ik_res = _apply_foot_ik_contacts({
                "target": arm_obj.name,
                "feet": "both",
                "pinMode": "snap_floor",
                "floorZ": ik_floor,
                "adjustPelvisZ": (mode == "stand_on_surface"),
                "bakeToKeyframes": insert_keyframe,
                "frames": [target_frame],
            })
            foot_ik_data = ik_res.get("data")

    if insert_keyframe:
        for pb in modified_bones:
            _insert_pose_bone_rotation_key(pb, target_frame)
            if pb == mover_pb:
                pb.keyframe_insert(data_path="location", frame=target_frame)

    qa_report = None
    if validate_qa:
        with contextlib.suppress(Exception):
            qa_res = _validate_scene_qa({
                "target": arm_obj.name,
                "floorZ": floor_z,
                "checkFloor": (mode != "lie_on_object"),
            })
            qa_report = qa_res.get("data")

    contact_zones = _collect_body_contact_zones(arm_obj)
    _mark_command("fit_pose_to_surface")
    return {
        "ok": True,
        "output": (
            f"Поза '{mode}' применена к {arm_obj.name}"
            + (f" на объект '{surface_obj.name}'" if surface_obj is not None else f" на пол Z={floor_z:.2f}")
            + f" (BVH-лифтов={bvh_lifts})."
        ),
        "error": "",
        "data": {
            "armature": arm_obj.name,
            "mode": mode,
            "targetObject": surface_obj.name if surface_obj is not None else None,
            "surfaceBbox": surface_bbox,
            "floorZ": floor_z,
            "bvhClearanceSteps": bvh_lifts,
            "keyframedFrame": target_frame if insert_keyframe else None,
            "contactZones": contact_zones,
            "footIk": foot_ik_data,
            "qaReport": qa_report,
        },
    }


def _parse_bool_flag(raw, default: bool) -> bool:
    if raw is None:
        return default
    if isinstance(raw, bool):
        return raw
    s = str(raw).strip().lower()
    if s in ("true", "1", "yes", "on", "da", "да"):
        return True
    if s in ("false", "0", "no", "off", "net", "нет"):
        return False
    return default


def _count_mesh_bvh_overlap(mesh_a, mesh_b) -> int | None:
    if BVHTree is None:
        return None
    with contextlib.suppress(Exception):
        depsgraph = bpy.context.evaluated_depsgraph_get()
        bvh_a = BVHTree.FromObject(mesh_a, depsgraph)
        bvh_b = BVHTree.FromObject(mesh_b, depsgraph)
        return len(bvh_a.overlap(bvh_b))
    return None


def _apply_or_bake_modifier_safe(mesh_obj, mod_name: str) -> None:
    mod = mesh_obj.modifiers.get(mod_name)
    if mod is None:
        return

    with contextlib.suppress(Exception):
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")

    bpy.ops.object.select_all(action="DESELECT")
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_obj

    has_shape_keys = bool(mesh_obj.data.shape_keys and len(mesh_obj.data.shape_keys.key_blocks) > 0)
    if not has_shape_keys:
        bpy.ops.object.modifier_apply(modifier=mod_name)
        return

    # При наличии Shape Keys modifier_apply запрещён: переносим результат в Basis через depsgraph
    saved_vis = [(m, m.show_viewport) for m in mesh_obj.modifiers]
    try:
        for m, _ in saved_vis:
            m.show_viewport = (m.name == mod_name)
        bpy.context.view_layer.update()
        depsgraph = bpy.context.evaluated_depsgraph_get()
        eval_obj = mesh_obj.evaluated_get(depsgraph)
        eval_mesh = eval_obj.to_mesh()
        try:
            basis = mesh_obj.data.shape_keys.key_blocks[0]
            if len(eval_mesh.vertices) == len(basis.data):
                for idx, ev in enumerate(eval_mesh.vertices):
                    basis.data[idx].co = ev.co.copy()
        finally:
            eval_obj.to_mesh_clear()
    finally:
        for m, vis in saved_vis:
            with contextlib.suppress(Exception):
                m.show_viewport = vis
        with contextlib.suppress(Exception):
            mesh_obj.modifiers.remove(mod)


def _transfer_weights_kdtree_fallback(src_body, dst_cloth, clear_existing: bool = True) -> int:
    from mathutils.kdtree import KDTree

    if clear_existing:
        dst_cloth.vertex_groups.clear()

    src_verts = src_body.data.vertices
    if len(src_verts) == 0 or len(src_body.vertex_groups) == 0:
        return 0

    src_group_names = {vg.index: vg.name for vg in src_body.vertex_groups}
    kd = KDTree(len(src_verts))
    src_world = src_body.matrix_world
    for idx, v in enumerate(src_verts):
        kd.insert(src_world @ v.co, idx)
    kd.balance()

    dst_groups: dict[str, object] = {vg.name: vg for vg in dst_cloth.vertex_groups}
    dst_world = dst_cloth.matrix_world
    transferred_verts = 0

    for dv in dst_cloth.data.vertices:
        w_pos = dst_world @ dv.co
        nearest = kd.find_n(w_pos, 4)
        if not nearest:
            continue
        accum: dict[str, float] = {}
        total_w = 0.0
        for _, src_idx, dist in nearest:
            inv_d = 1.0 / max(float(dist), 1e-5)
            total_w += inv_d
            for g in src_verts[src_idx].groups:
                if g.weight <= 0.0:
                    continue
                g_name = src_group_names.get(g.group)
                if not g_name:
                    continue
                accum[g_name] = accum.get(g_name, 0.0) + float(g.weight) * inv_d

        if not accum or total_w <= 0.0:
            continue
        norm_sum = sum(accum.values())
        if norm_sum <= 0.0:
            continue
        for g_name, raw_w in accum.items():
            vg = dst_groups.get(g_name)
            if vg is None:
                vg = dst_cloth.vertex_groups.new(name=g_name)
                dst_groups[g_name] = vg
            vg.add([dv.index], raw_w / norm_sum, "REPLACE")
        transferred_verts += 1

    return transferred_verts


def _resolve_cross_gen_body_and_armature(payload: dict):
    scene = bpy.context.scene
    body_name = str(payload.get("bodyTarget") or payload.get("bodyMesh") or payload.get("target") or "").strip()

    body_obj = None
    target_arm = None

    if body_name:
        cand = bpy.data.objects.get(body_name)
        if cand is not None:
            if cand.type == "MESH":
                body_obj = cand
            elif cand.type == "ARMATURE":
                target_arm = cand
                bound_meshes = [
                    o
                    for o in scene.objects
                    if o.type == "MESH"
                    and o.data is not None
                    and (
                        o.parent == target_arm
                        or any(m.type == "ARMATURE" and m.object == target_arm for m in o.modifiers)
                    )
                ]
                body_cands = [o for o in bound_meshes if _classify_qa_layer(o.name) == "body"]
                pool = body_cands or bound_meshes
                if pool:
                    body_obj = max(pool, key=lambda o: len(o.data.vertices))

    if body_obj is None:
        visible_meshes = [o for o in scene.objects if o.type == "MESH" and o.data is not None and o.visible_get()]
        body_cands = [o for o in visible_meshes if _classify_qa_layer(o.name) == "body"]
        if body_cands:
            body_obj = max(body_cands, key=lambda o: len(o.data.vertices))

    if body_obj is not None and target_arm is None:
        arm_mod = next((m for m in body_obj.modifiers if m.type == "ARMATURE" and m.object), None)
        if arm_mod is not None:
            target_arm = arm_mod.object
        elif body_obj.parent is not None and body_obj.parent.type == "ARMATURE":
            target_arm = body_obj.parent
        else:
            target_arm = next((o for o in scene.objects if o.type == "ARMATURE"), None)

    return body_obj, target_arm


def _resolve_cross_gen_clothing_meshes(payload: dict, body_obj) -> list:
    scene = bpy.context.scene
    requested_names: list[str] = []

    raw_items = payload.get("items")
    if isinstance(raw_items, (list, tuple)):
        for it in raw_items:
            s = str(it).strip()
            if s:
                requested_names.append(s)

    for key in ("itemName", "clothing", "clothMesh", "garment"):
        raw_val = payload.get(key)
        if raw_val:
            for part in str(raw_val).split(","):
                s = part.strip()
                if s and s not in requested_names:
                    requested_names.append(s)

    resolved: list = []
    if requested_names:
        for name in requested_names:
            obj = bpy.data.objects.get(name)
            if obj is None:
                continue
            if obj.type == "MESH" and obj != body_obj:
                if obj not in resolved:
                    resolved.append(obj)
            elif obj.type in ("ARMATURE", "EMPTY"):
                for child in scene.objects:
                    if child.type == "MESH" and child != body_obj and child.parent == obj and child not in resolved:
                        resolved.append(child)
        return resolved

    for obj in scene.objects:
        if obj.type != "MESH" or obj.data is None or obj == body_obj or not obj.visible_get():
            continue
        if _classify_qa_layer(obj.name) in ("clothing", "underwear"):
            resolved.append(obj)
    return resolved


def _fit_clothing_cross_gen(payload: dict) -> dict:
    scene = bpy.context.scene
    body_obj, target_arm = _resolve_cross_gen_body_and_armature(payload)
    if body_obj is None:
        return {
            "ok": False,
            "output": "",
            "error": "Целевой меш тела (bodyTarget/target) не найден в сцене Blender.",
        }

    clothing_meshes = _resolve_cross_gen_clothing_meshes(payload, body_obj)
    if not clothing_meshes:
        return {
            "ok": False,
            "output": "",
            "error": "Меши одежды для кросс-поколенческой посадки не найдены (укажите itemName/clothing).",
        }

    wrap_mode = str(payload.get("wrapMode", "OUTSIDE_SURFACE")).strip().upper()
    if wrap_mode not in ("OUTSIDE_SURFACE", "ON_SURFACE", "ABOVE_SURFACE"):
        return {
            "ok": False,
            "output": "",
            "error": f"Недопустимый wrapMode='{wrap_mode}'. Допустимы: OUTSIDE_SURFACE, ON_SURFACE, ABOVE_SURFACE.",
        }

    body_zs = [(body_obj.matrix_world @ Vector(c)).z for c in body_obj.bound_box]
    body_height = max(body_zs) - min(body_zs) if body_zs else 1.7
    unit_scale_ratio = max(body_height / 1.7, 0.01)

    do_shrinkwrap = _parse_bool_flag(payload.get("shrinkwrap"), True)
    raw_offset = payload.get("shrinkwrapOffset")
    shrinkwrap_offset = float(raw_offset) if raw_offset is not None else round(0.004 * unit_scale_ratio, 5)
    if not math.isfinite(shrinkwrap_offset) or shrinkwrap_offset < 0.0:
        return {
            "ok": False,
            "output": "",
            "error": f"Некорректный shrinkwrapOffset={shrinkwrap_offset} (должен быть >= 0).",
        }

    do_transfer = _parse_bool_flag(payload.get("transferWeights"), True)
    clear_existing_weights = _parse_bool_flag(payload.get("clearExistingWeights"), True)
    limit_weights = max(1, min(8, int(payload.get("limitWeights", 4))))

    do_corrective = _parse_bool_flag(payload.get("correctiveSmooth"), True)
    smooth_factor = max(0.0, min(1.0, float(payload.get("smoothFactor", 0.5))))
    smooth_iterations = max(1, min(30, int(payload.get("smoothIterations", 5))))
    keep_corrective = _parse_bool_flag(payload.get("keepCorrectiveSmoothModifier"), True)

    source_gen = str(payload.get("sourceGeneration") or "").strip()
    target_gen = str(payload.get("targetGeneration") or "").strip()

    prev_active = bpy.context.view_layer.objects.active
    with contextlib.suppress(Exception):
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")

    fitted_details = []
    total_overlap_before = 0
    total_overlap_after = 0
    bvh_available = BVHTree is not None

    try:
        for cloth in clothing_meshes:
            overlap_before = _count_mesh_bvh_overlap(body_obj, cloth)
            if overlap_before is not None:
                total_overlap_before += overlap_before

            # 1) Shrinkwrap по целевому телу
            shrinkwrap_done = False
            if do_shrinkwrap:
                saved_arm_vis = []
                for m in cloth.modifiers:
                    if m.type == "ARMATURE":
                        saved_arm_vis.append((m, m.show_viewport))
                        m.show_viewport = False

                sw_name = "Hub_CrossGen_Shrinkwrap"
                old_sw = cloth.modifiers.get(sw_name)
                if old_sw is not None:
                    cloth.modifiers.remove(old_sw)

                sw = cloth.modifiers.new(name=sw_name, type="SHRINKWRAP")
                sw.target = body_obj
                sw.wrap_method = "NEAREST_SURFACEPOINT"
                sw.wrap_mode = wrap_mode
                sw.offset = shrinkwrap_offset
                sw.use_negative_direction = False
                with contextlib.suppress(Exception):
                    idx = cloth.modifiers.find(sw.name)
                    if idx > 0:
                        cloth.modifiers.move(idx, 0)

                try:
                    _apply_or_bake_modifier_safe(cloth, sw.name)
                    shrinkwrap_done = True
                finally:
                    for m, vis in saved_arm_vis:
                        with contextlib.suppress(Exception):
                            m.show_viewport = vis

            # 2) Перенос весов с тела (DATA_TRANSFER / KDTree fallback) + перепривязка Armature + limit/normalize
            weights_done = False
            transfer_method = "none"
            if do_transfer and len(body_obj.vertex_groups) > 0:
                if clear_existing_weights:
                    cloth.vertex_groups.clear()

                has_shape_keys = bool(cloth.data.shape_keys and len(cloth.data.shape_keys.key_blocks) > 0)
                if not has_shape_keys:
                    try:
                        bpy.ops.object.select_all(action="DESELECT")
                        cloth.select_set(True)
                        bpy.context.view_layer.objects.active = cloth
                        dt = cloth.modifiers.new(name="Hub_CrossGen_WeightTransfer", type="DATA_TRANSFER")
                        dt.object = body_obj
                        dt.use_vert_data = True
                        dt.data_types_verts = {"VGROUP_WEIGHTS"}
                        dt.vert_mapping = "POLYINTERP_NEAREST"
                        bpy.ops.object.datalayout_transfer(modifier=dt.name)
                        bpy.ops.object.modifier_apply(modifier=dt.name)
                        transfer_method = "DATA_TRANSFER"
                        weights_done = True
                    except Exception:
                        with contextlib.suppress(Exception):
                            m_dt = cloth.modifiers.get("Hub_CrossGen_WeightTransfer")
                            if m_dt is not None:
                                cloth.modifiers.remove(m_dt)
                        _transfer_weights_kdtree_fallback(body_obj, cloth, clear_existing=clear_existing_weights)
                        transfer_method = "KDTree"
                        weights_done = True
                else:
                    try:
                        bpy.ops.object.select_all(action="DESELECT")
                        cloth.select_set(True)
                        body_obj.select_set(True)
                        bpy.context.view_layer.objects.active = body_obj
                        bpy.ops.object.data_transfer(
                            data_type="VGROUP_WEIGHTS",
                            vert_mapping="POLYINTERP_NEAREST",
                            layers_select_src="ALL",
                            layers_select_dst="NAME",
                        )
                        if len(cloth.vertex_groups) > 0:
                            transfer_method = "op_data_transfer"
                            weights_done = True
                        else:
                            _transfer_weights_kdtree_fallback(body_obj, cloth, clear_existing=clear_existing_weights)
                            transfer_method = "KDTree"
                            weights_done = True
                    except Exception:
                        _transfer_weights_kdtree_fallback(body_obj, cloth, clear_existing=clear_existing_weights)
                        transfer_method = "KDTree"
                        weights_done = True

                if target_arm is not None:
                    arm_mod = next((m for m in cloth.modifiers if m.type == "ARMATURE"), None)
                    if arm_mod is None:
                        arm_mod = cloth.modifiers.new(name="Armature", type="ARMATURE")
                    arm_mod.object = target_arm
                    if cloth.parent != target_arm:
                        saved_mw = cloth.matrix_world.copy()
                        cloth.parent = target_arm
                        cloth.matrix_world = saved_mw

                if len(cloth.vertex_groups) > 0:
                    bpy.ops.object.select_all(action="DESELECT")
                    cloth.select_set(True)
                    bpy.context.view_layer.objects.active = cloth
                    bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=limit_weights)
                    bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)

            # 3) Corrective Smooth после Armature
            corrective_done = False
            if do_corrective:
                cs_name = "Hub_CrossGen_CorrectiveSmooth"
                old_cs = cloth.modifiers.get(cs_name)
                if old_cs is not None:
                    cloth.modifiers.remove(old_cs)
                cs = cloth.modifiers.new(name=cs_name, type="CORRECTIVE_SMOOTH")
                cs.factor = smooth_factor
                cs.iterations = smooth_iterations
                cs.smooth_type = "SIMPLE"
                cs.use_pin_boundary = True
                cs.rest_source = "ORCO"
                if not keep_corrective:
                    _apply_or_bake_modifier_safe(cloth, cs.name)
                corrective_done = True

            bpy.context.view_layer.update()
            overlap_after = _count_mesh_bvh_overlap(body_obj, cloth)
            if overlap_after is not None:
                total_overlap_after += overlap_after

            fitted_details.append({
                "mesh": cloth.name,
                "vertexGroupsCount": len(cloth.vertex_groups),
                "shrinkwrapApplied": shrinkwrap_done,
                "weightsTransferred": weights_done,
                "weightTransferMethod": transfer_method,
                "correctiveSmoothApplied": corrective_done,
                "keepCorrectiveSmoothModifier": keep_corrective,
                "overlapBefore": overlap_before,
                "overlapAfter": overlap_after,
            })
    finally:
        with contextlib.suppress(Exception):
            bpy.context.view_layer.objects.active = prev_active

    gen_label = f" ({source_gen} -> {target_gen})" if (source_gen or target_gen) else ""
    bvh_note = f", пересечения граней BVHTree: {total_overlap_before} -> {total_overlap_after}" if bvh_available else ""
    _mark_command("fit_clothing_cross_gen")
    return {
        "ok": True,
        "output": (
            f"Кросс-поколенческая посадка одежды{gen_label} выполнена на {len(fitted_details)} мешах "
            f"относительно '{body_obj.name}' (shrinkwrap={do_shrinkwrap}, transferWeights={do_transfer}, "
            f"correctiveSmooth={do_corrective}, limitWeights={limit_weights}{bvh_note})."
        ),
        "error": "",
        "data": {
            "bodyMesh": body_obj.name,
            "targetArmature": target_arm.name if target_arm is not None else None,
            "sourceGeneration": source_gen or None,
            "targetGeneration": target_gen or None,
            "wrapMode": wrap_mode,
            "shrinkwrapOffset": shrinkwrap_offset,
            "shrinkwrapApplied": do_shrinkwrap,
            "weightsTransferred": do_transfer,
            "correctiveSmoothApplied": do_corrective,
            "limitWeights": limit_weights,
            "overlapBefore": total_overlap_before if bvh_available else None,
            "overlapAfter": total_overlap_after if bvh_available else None,
            "fittedMeshes": fitted_details,
        },
    }


_GENESIS_KEY_ALIASES = {
    "genesis1female": "Genesis1Female",
    "g1": "Genesis1Female",
    "g1f": "Genesis1Female",
    "genesis1": "Genesis1Female",
    "genesis1male": "Genesis1Male",
    "g1m": "Genesis1Male",
    "genesis2female": "Genesis2Female",
    "g2": "Genesis2Female",
    "g2f": "Genesis2Female",
    "genesis2": "Genesis2Female",
    "genesis2male": "Genesis2Male",
    "g2m": "Genesis2Male",
    "genesis3female": "Genesis3Female",
    "g3": "Genesis3Female",
    "g3f": "Genesis3Female",
    "genesis3": "Genesis3Female",
    "genesis3male": "Genesis3Male",
    "g3m": "Genesis3Male",
    "genesis8female": "Genesis8Female",
    "g8": "Genesis8Female",
    "g8f": "Genesis8Female",
    "genesis8": "Genesis8Female",
    "genesis8male": "Genesis8Male",
    "g8m": "Genesis8Male",
    "genesis9": "Genesis9",
    "g9": "Genesis9",
    "g9f": "Genesis9",
    "g9m": "Genesis9",
    "genesis9female": "Genesis9",
    "genesis9male": "Genesis9",
}


def _normalize_genesis_profile_key(raw: str | None) -> str | None:
    if not raw:
        return None
    token = re.sub(r"[\s_\-]+", "", str(raw).strip().lower())
    return _GENESIS_KEY_ALIASES.get(token)


def _detect_genesis_profile_from_armature(arm_obj, hint: str | None = None) -> str | None:
    if arm_obj is None or arm_obj.type != "ARMATURE":
        return None
    names = {_SUFFIX_RE.sub("", b.name) for b in arm_obj.data.bones}
    hint_low = (hint or "").lower()
    arm_low = arm_obj.name.lower()
    is_male = ("male" in hint_low and "female" not in hint_low) or ("male" in arm_low and "female" not in arm_low)
    gender = "Male" if is_male else "Female"

    if "l_thigh" in names or "spine1" in names or "l_upperarm" in names:
        return "Genesis9"
    if "lHeel" in names or "rHeel" in names:
        return f"Genesis3{gender}"
    if "lShldrBend" in names or "abdomenLower" in names:
        return f"Genesis8{gender}"
    if "abdomen2" in names and "lShldr" in names:
        if "lSmallToe1" in names or "rSmallToe1" in names:
            return f"Genesis2{gender}"
        return f"Genesis1{gender}"
    return None


def _load_bone_mapping_doc(payload: dict) -> dict | None:
    candidates = []
    explicit = str(payload.get("boneMappingPath") or "").strip()
    if explicit:
        candidates.append(explicit)
    if _SCRIPT_DIR:
        candidates.append(os.path.join(os.path.dirname(_SCRIPT_DIR), "bone_mapping.json"))
        candidates.append(os.path.join(_SCRIPT_DIR, "bone_mapping.json"))
    local_app = os.environ.get("LOCALAPPDATA", "")
    if local_app:
        candidates.append(os.path.join(local_app, "Universal3DHub", "bone_mapping.json"))
    for cand in candidates:
        if cand and os.path.exists(cand):
            with open(cand, "r", encoding="utf-8") as fh:
                return json.load(fh)
    return None


def _compute_cross_genesis_bone_map(
    src_profile: dict,
    tgt_profile: dict,
    same_profile: bool = False,
    force_strip_twist: bool = False,
    preserve_pectoral: bool = True,
) -> dict[str, str]:
    src_mod = src_profile.get("toModKit", {})
    tgt_mod = tgt_profile.get("toModKit", {})
    tgt_daz = tgt_profile.get("toDaz", {})

    if same_profile:
        eff = {b: b for b in src_mod.get("directBoneMap", {}).keys()}
        for b in src_mod.get("weightMergeRules", {}).keys():
            eff.setdefault(b, b)
        if force_strip_twist:
            for tb, p_canon in src_mod.get("optionalStripTwistToParent", {}).items():
                if p_canon in tgt_daz.get("directBoneMap", {}):
                    eff[tb] = tgt_daz["directBoneMap"][p_canon]
        if not preserve_pectoral:
            for pb, rule in src_mod.get("weightMergeRules", {}).items():
                if rule.get("category") == "pectoral_default_merge":
                    chest = tgt_daz.get("directBoneMap", {}).get(rule.get("targetBone", ""))
                    if chest:
                        eff[pb] = chest
        return eff

    canon_to_target: dict[str, str] = dict(tgt_daz.get("directBoneMap", {}))
    for c_extra, rule in tgt_daz.get("weightMergeRules", {}).items():
        canon_to_target.setdefault(c_extra, rule["targetBone"])
    for u_bone, fb in tgt_daz.get("utilityBoneFallback", {}).items():
        canon_to_target.setdefault(u_bone, fb)
    if preserve_pectoral:
        for tgt_pec, canon_pec in tgt_mod.get("optionalPreservePectoralMap", {}).items():
            canon_to_target[canon_pec] = tgt_pec

    def _norm_sec(name: str) -> str:
        tok = re.sub(r"[\s_\-]+", "", name.strip().lower())
        return tok[:-1] if tok.endswith("metatarsals") else tok

    target_exact = set(tgt_mod.get("directBoneMap", {}).keys()) | set(tgt_mod.get("weightMergeRules", {}).keys())
    target_norm: dict[str, str] = {}
    for tb in target_exact:
        target_norm.setdefault(_norm_sec(tb), tb)

    eff: dict[str, str] = {}
    for sb, canon in src_mod.get("directBoneMap", {}).items():
        if canon in canon_to_target:
            eff[sb] = canon_to_target[canon]

    for sb, rule in src_mod.get("weightMergeRules", {}).items():
        if rule.get("category") == "pectoral_default_merge":
            if preserve_pectoral:
                canon_pec = src_mod.get("optionalPreservePectoralMap", {}).get(sb)
                if canon_pec and canon_pec in canon_to_target:
                    eff[sb] = canon_to_target[canon_pec]
                    continue
            merged = canon_to_target.get(rule.get("targetBone", ""))
            if merged:
                eff[sb] = merged
            continue
        if sb in target_exact:
            eff[sb] = sb
            continue
        norm_sb = _norm_sec(sb)
        if norm_sb in target_norm:
            eff[sb] = target_norm[norm_sb]
            continue
        fb = canon_to_target.get(rule.get("targetBone", ""))
        if fb:
            eff[sb] = fb

    if force_strip_twist:
        for tb, p_canon in src_mod.get("optionalStripTwistToParent", {}).items():
            if p_canon in canon_to_target:
                eff[tb] = canon_to_target[p_canon]
    if preserve_pectoral:
        for pb, canon_pec in src_mod.get("optionalPreservePectoralMap", {}).items():
            if canon_pec in canon_to_target:
                eff[pb] = canon_to_target[canon_pec]
    return eff


def _rotate_pose_bone_world_axis_deg(arm_obj, pose_bone, world_axis: Vector, angle_deg: float) -> None:
    if abs(angle_deg) < 1e-4 or world_axis.length < 1e-6:
        return
    pose_bone.rotation_mode = "XYZ"
    world_rot = Matrix.Rotation(math.radians(angle_deg), 3, world_axis.normalized())
    bone_rot_world = (arm_obj.matrix_world @ pose_bone.matrix).to_3x3().normalized()
    local_rot = (bone_rot_world.inverted() @ world_rot @ bone_rot_world).to_euler("XYZ")
    pose_bone.rotation_euler = Euler(
        (
            pose_bone.rotation_euler.x + local_rot.x,
            pose_bone.rotation_euler.y + local_rot.y,
            pose_bone.rotation_euler.z + local_rot.z,
        ),
        "XYZ",
    )


def _bake_pose_and_apply_rest_preserve_shape_keys(arm_obj, meshes: list) -> dict:
    baked_meshes = []
    preserved_shape_key_meshes = []

    with contextlib.suppress(Exception):
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")

    for mesh in meshes:
        arm_mods = [m for m in mesh.modifiers if m.type == "ARMATURE" and m.object == arm_obj]
        if not arm_mods:
            continue
        has_sk = bool(mesh.data.shape_keys and len(mesh.data.shape_keys.key_blocks) > 0)
        if not has_sk:
            bpy.ops.object.select_all(action="DESELECT")
            mesh.select_set(True)
            bpy.context.view_layer.objects.active = mesh
            mod_name = arm_mods[0].name
            bpy.ops.object.modifier_apply(modifier=mod_name)
            new_mod = mesh.modifiers.new(name="Armature", type="ARMATURE")
            new_mod.object = arm_obj
            baked_meshes.append(mesh.name)
            continue

        saved_vis = [(m, m.show_viewport) for m in mesh.modifiers]
        try:
            for m, _ in saved_vis:
                m.show_viewport = (m.type == "ARMATURE" and m.object == arm_obj)
            bpy.context.view_layer.update()
            depsgraph = bpy.context.evaluated_depsgraph_get()
            eval_obj = mesh.evaluated_get(depsgraph)
            eval_mesh = eval_obj.to_mesh()
            try:
                key_blocks = mesh.data.shape_keys.key_blocks
                basis = key_blocks[0]
                if len(eval_mesh.vertices) == len(basis.data):
                    deltas = [eval_mesh.vertices[idx].co - basis.data[idx].co for idx in range(len(basis.data))]
                    for idx, delta in enumerate(deltas):
                        basis.data[idx].co = basis.data[idx].co + delta
                    for kb in key_blocks[1:]:
                        if len(kb.data) == len(deltas):
                            for idx, delta in enumerate(deltas):
                                kb.data[idx].co = kb.data[idx].co + delta
                    baked_meshes.append(mesh.name)
                    preserved_shape_key_meshes.append(mesh.name)
            finally:
                eval_obj.to_mesh_clear()
        finally:
            for m, vis in saved_vis:
                with contextlib.suppress(Exception):
                    m.show_viewport = vis

    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="POSE")
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode="OBJECT")

    return {
        "bakedMeshes": baked_meshes,
        "preservedShapeKeyMeshes": preserved_shape_key_meshes,
    }


def _convert_genesis(payload: dict) -> dict:
    scene = bpy.context.scene
    mapping_doc = _load_bone_mapping_doc(payload)
    if not mapping_doc or not isinstance(mapping_doc.get("profiles"), dict):
        return {
            "ok": False,
            "output": "",
            "error": "Файл bone_mapping.json не найден или не содержит профилей Genesis (укажите boneMappingPath).",
        }

    profiles = mapping_doc["profiles"]
    arm_name = str(payload.get("armature") or payload.get("target") or "").strip()
    arm_obj = bpy.data.objects.get(arm_name) if arm_name else None
    if arm_obj is not None and arm_obj.type == "MESH":
        arm_mod = next((m for m in arm_obj.modifiers if m.type == "ARMATURE" and m.object), None)
        arm_obj = arm_mod.object if arm_mod is not None else (arm_obj.parent if arm_obj.parent and arm_obj.parent.type == "ARMATURE" else None)
    if arm_obj is None:
        if bpy.context.active_object and bpy.context.active_object.type == "ARMATURE":
            arm_obj = bpy.context.active_object
        else:
            arm_obj = next((o for o in scene.objects if o.type == "ARMATURE"), None)

    if arm_obj is None or arm_obj.type != "ARMATURE":
        return {"ok": False, "output": "", "error": "Целевая арматура Genesis не найдена в сцене Blender."}

    raw_src = payload.get("sourceGeneration") or payload.get("sourceSkeleton")
    raw_tgt = payload.get("targetGeneration") or payload.get("targetSkeleton")
    target_key = _normalize_genesis_profile_key(raw_tgt)
    if not target_key or target_key not in profiles:
        return {
            "ok": False,
            "output": "",
            "error": f"Укажите корректное целевое поколение Genesis (G1–G9, получено: '{raw_tgt}').",
        }

    source_key = _normalize_genesis_profile_key(raw_src) or _detect_genesis_profile_from_armature(arm_obj, str(raw_src or ""))
    if not source_key or source_key not in profiles:
        return {
            "ok": False,
            "output": "",
            "error": f"Не удалось определить исходное поколение Genesis (укажите sourceGeneration: G1..G9, получено: '{raw_src}').",
        }

    src_profile = profiles[source_key]
    tgt_profile = profiles[target_key]

    # Сбор целевых мешей, привязанных к арматуре (или указанных явно)
    target_meshes = []
    explicit_items = payload.get("meshes") or payload.get("items")
    if isinstance(explicit_items, (list, tuple)) and explicit_items:
        for item_name in explicit_items:
            obj = bpy.data.objects.get(str(item_name).strip())
            if obj is not None and obj.type == "MESH" and obj not in target_meshes:
                target_meshes.append(obj)
    if not target_meshes:
        for obj in scene.objects:
            if obj.type != "MESH" or obj.data is None:
                continue
            if obj.parent == arm_obj or any(m.type == "ARMATURE" and m.object == arm_obj for m in obj.modifiers):
                target_meshes.append(obj)

    convert_pose = _parse_bool_flag(payload.get("convertPose"), True)
    remap_bones = _parse_bool_flag(payload.get("remapBones"), True)
    force_strip_twist = _parse_bool_flag(payload.get("forceMergeTwistToParent"), False)
    preserve_pectoral = _parse_bool_flag(payload.get("preservePectoralBones"), True)
    cleanup_suffixes = _parse_bool_flag(payload.get("cleanupBoneSuffixes"), True)
    limit_weights = max(1, min(16, int(payload.get("limitWeights", 8))))
    fit_clothing = _parse_bool_flag(payload.get("fitClothing"), False)
    run_qa = _parse_bool_flag(payload.get("runQa"), True)

    prev_active = bpy.context.view_layer.objects.active
    with contextlib.suppress(Exception):
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")

    pose_info = {"applied": False, "upperArmDeg": 0.0, "elbowDeg": 0.0, "thighDeg": 0.0, "preservedShapeKeyMeshes": []}
    remap_info = {"renamedBones": 0, "removedBones": 0, "updatedMeshes": [], "unmappedBones": []}
    fit_result = None
    export_result_path = None

    try:
        # 1. Приведение T-Pose (G1-G3) <-> A-Pose (G8-G9) + Apply Pose as Rest Pose с защитой Shape Keys
        if convert_pose and source_key != target_key:
            src_pd = src_profile.get("referencePoseDelta", {})
            tgt_pd = tgt_profile.get("referencePoseDelta", {})
            upper_deg = round(
                float(tgt_pd.get("upperArmDownFromHorizontalDeg", {}).get("daz", 0.0))
                - float(src_pd.get("upperArmDownFromHorizontalDeg", {}).get("daz", 0.0)),
                4,
            )
            elbow_deg = round(
                float(tgt_pd.get("elbowForwardBendDeg", {}).get("daz", 0.0))
                - float(src_pd.get("elbowForwardBendDeg", {}).get("daz", 0.0)),
                4,
            )
            thigh_deg = round(
                float(tgt_pd.get("thighOutwardSplayDeg", {}).get("daz", 0.0))
                - float(src_pd.get("thighOutwardSplayDeg", {}).get("daz", 0.0)),
                4,
            )
            pose_info["upperArmDeg"] = upper_deg
            pose_info["elbowDeg"] = elbow_deg
            pose_info["thighDeg"] = thigh_deg

            if abs(upper_deg) > 0.05 or abs(elbow_deg) > 0.05 or abs(thigh_deg) > 0.05:
                bpy.ops.object.select_all(action="DESELECT")
                arm_obj.select_set(True)
                bpy.context.view_layer.objects.active = arm_obj
                bpy.ops.object.mode_set(mode="POSE")

                pb_ul = _find_bone_by_candidates(arm_obj, ("lShldrBend", "lShldr", "l_upperarm", "upperarm_l"))
                pb_ur = _find_bone_by_candidates(arm_obj, ("rShldrBend", "rShldr", "r_upperarm", "upperarm_r"))
                pb_tl = _find_bone_by_candidates(arm_obj, ("lThighBend", "lThigh", "l_thigh", "thigh_l"))
                pb_tr = _find_bone_by_candidates(arm_obj, ("rThighBend", "rThigh", "r_thigh", "thigh_r"))
                pb_fl = _find_bone_by_candidates(arm_obj, ("lForearmBend", "lForeArm", "l_forearm", "lowerarm_l"))
                pb_fr = _find_bone_by_candidates(arm_obj, ("rForearmBend", "rForeArm", "r_forearm", "lowerarm_r"))

                if pb_ul is not None:
                    _rotate_pose_bone_world_axis_deg(arm_obj, pb_ul, Vector((0.0, 1.0, 0.0)), -upper_deg)
                if pb_ur is not None:
                    _rotate_pose_bone_world_axis_deg(arm_obj, pb_ur, Vector((0.0, 1.0, 0.0)), upper_deg)
                if pb_tl is not None:
                    _rotate_pose_bone_world_axis_deg(arm_obj, pb_tl, Vector((0.0, 1.0, 0.0)), -thigh_deg)
                if pb_tr is not None:
                    _rotate_pose_bone_world_axis_deg(arm_obj, pb_tr, Vector((0.0, 1.0, 0.0)), thigh_deg)

                bpy.context.view_layer.update()
                forward_dir = Vector((0.0, -1.0, 0.0))
                if pb_fl is not None:
                    hinge_l = ((arm_obj.matrix_world @ pb_fl.head) - (arm_obj.matrix_world @ pb_ul.head)).normalized().cross(forward_dir) if pb_ul is not None else Vector((0.0, 0.0, -1.0))
                    if hinge_l.length < 1e-4:
                        hinge_l = Vector((0.0, 0.0, -1.0))
                    _rotate_pose_bone_world_axis_deg(arm_obj, pb_fl, hinge_l, elbow_deg)
                if pb_fr is not None:
                    hinge_r = ((arm_obj.matrix_world @ pb_fr.head) - (arm_obj.matrix_world @ pb_ur.head)).normalized().cross(forward_dir) if pb_ur is not None else Vector((0.0, 0.0, 1.0))
                    if hinge_r.length < 1e-4:
                        hinge_r = Vector((0.0, 0.0, 1.0))
                    _rotate_pose_bone_world_axis_deg(arm_obj, pb_fr, hinge_r, elbow_deg)

                bpy.ops.object.mode_set(mode="OBJECT")
                bake_res = _bake_pose_and_apply_rest_preserve_shape_keys(arm_obj, target_meshes)
                pose_info["applied"] = True
                pose_info["bakedMeshes"] = bake_res["bakedMeshes"]
                pose_info["preservedShapeKeyMeshes"] = bake_res["preservedShapeKeyMeshes"]

        # 2. Перенос весов и ремаппинг скелета SourceGenesis -> InzoiBase -> TargetGenesis
        if remap_bones:
            effective_map = _compute_cross_genesis_bone_map(
                src_profile,
                tgt_profile,
                same_profile=(source_key == target_key),
                force_strip_twist=force_strip_twist,
                preserve_pectoral=preserve_pectoral,
            )
            valid_targets = set(effective_map.values())
            utility_bones = set(src_profile.get("toDaz", {}).get("nonDeformingUtilityBones", []))

            def _resolve_tgt_name(raw_name: str):
                if raw_name in effective_map:
                    return effective_map[raw_name]
                if cleanup_suffixes:
                    base = _SUFFIX_RE.sub("", raw_name)
                    if base != raw_name:
                        if base in effective_map:
                            return effective_map[base]
                        if base in valid_targets:
                            return base
                return None

            unmapped_all = set()
            for m_obj in target_meshes:
                vgroups = m_obj.vertex_groups
                if len(vgroups) == 0:
                    continue
                for src_vg_name in [vg.name for vg in vgroups]:
                    base_vg = _SUFFIX_RE.sub("", src_vg_name) if cleanup_suffixes else src_vg_name
                    if (src_vg_name in utility_bones or base_vg in utility_bones) and _resolve_tgt_name(src_vg_name) is None:
                        vg_rm = vgroups.get(src_vg_name)
                        if vg_rm is not None:
                            vgroups.remove(vg_rm)
                        continue
                    dst_vg_name = _resolve_tgt_name(src_vg_name)
                    if not dst_vg_name or dst_vg_name == src_vg_name:
                        continue
                    src_vg = vgroups.get(src_vg_name)
                    if src_vg is None:
                        continue
                    dst_vg = vgroups.get(dst_vg_name)
                    if dst_vg is None:
                        src_vg.name = dst_vg_name
                        continue
                    src_idx = src_vg.index
                    for vert in m_obj.data.vertices:
                        sw = 0.0
                        for g in vert.groups:
                            if g.group == src_idx:
                                sw = g.weight
                                break
                        if sw <= 0.0:
                            continue
                        pw = 0.0
                        for g in vert.groups:
                            if g.group == dst_vg.index:
                                pw = g.weight
                                break
                        dst_vg.add([vert.index], min(1.0, pw + sw), "REPLACE")
                    vgroups.remove(src_vg)

                bpy.ops.object.select_all(action="DESELECT")
                m_obj.select_set(True)
                bpy.context.view_layer.objects.active = m_obj
                if len(vgroups) > 0:
                    bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=limit_weights)
                    bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
                remap_info["updatedMeshes"].append(m_obj.name)
                for vg in vgroups:
                    if vg.name not in valid_targets:
                        unmapped_all.add(vg.name)

            # Ремаппинг костей арматуры
            bpy.ops.object.select_all(action="DESELECT")
            arm_obj.select_set(True)
            bpy.context.view_layer.objects.active = arm_obj
            bpy.ops.object.mode_set(mode="EDIT")
            edit_bones = arm_obj.data.edit_bones

            for src_b, dst_b in effective_map.items():
                if src_b == dst_b:
                    continue
                eb = edit_bones.get(src_b)
                if eb is not None and edit_bones.get(dst_b) is None:
                    eb.name = dst_b
                    remap_info["renamedBones"] += 1

            for b_name in [eb.name for eb in edit_bones]:
                eb = edit_bones.get(b_name)
                if eb is None:
                    continue
                base_b = _SUFFIX_RE.sub("", b_name) if cleanup_suffixes else b_name
                is_dup = (base_b != b_name)
                if b_name in valid_targets and not is_dup:
                    continue
                if b_name in utility_bones or base_b in utility_bones:
                    p_eb = eb.parent
                    for ch in list(eb.children):
                        ch.parent = p_eb
                    edit_bones.remove(eb)
                    remap_info["removedBones"] += 1
                    continue
                tgt_b = _resolve_tgt_name(b_name)
                if tgt_b and tgt_b != b_name:
                    tgt_eb = edit_bones.get(tgt_b)
                    if tgt_eb is None:
                        eb.name = tgt_b
                        remap_info["renamedBones"] += 1
                    else:
                        for ch in list(eb.children):
                            if ch != tgt_eb:
                                ch.parent = tgt_eb
                        edit_bones.remove(eb)
                        remap_info["removedBones"] += 1
                else:
                    unmapped_all.add(b_name)

            root_eb = edit_bones.get("root")
            if root_eb is not None:
                for ch in list(root_eb.children):
                    ch.parent = None
                edit_bones.remove(root_eb)
            hip_eb = edit_bones.get("hip") or edit_bones.get("pelvis")
            if hip_eb is not None and hip_eb.parent is not None:
                hip_eb.parent = None

            bpy.ops.object.mode_set(mode="OBJECT")
            arm_obj.name = target_key
            if arm_obj.data is not None:
                arm_obj.data.name = target_key
            remap_info["unmappedBones"] = sorted(unmapped_all)

        # 3. Опциональная подгонка одежды/обуви на целевое тело в сцене (Shrinkwrap + DataTransfer + CorrectiveSmooth)
        body_target_name = str(payload.get("bodyTarget") or payload.get("targetBodyMesh") or "").strip()
        if fit_clothing or body_target_name:
            cg_payload = {
                "bodyTarget": body_target_name,
                "items": payload.get("clothingItems") or [m.name for m in target_meshes if _classify_qa_layer(m.name) in ("clothing", "underwear", "shoes", "armor")],
                "sourceGeneration": source_key,
                "targetGeneration": target_key,
                "shrinkwrap": _parse_bool_flag(payload.get("shrinkwrap"), True),
                "shrinkwrapOffset": payload.get("shrinkwrapOffset"),
                "transferWeights": _parse_bool_flag(payload.get("transferWeights"), True),
                "correctiveSmooth": _parse_bool_flag(payload.get("correctiveSmooth"), True),
                "limitWeights": limit_weights,
            }
            if cg_payload["items"]:
                fit_res = _fit_clothing_cross_gen(cg_payload)
                fit_result = fit_res.get("data") if fit_res.get("ok") else {"error": fit_res.get("error")}

        # 4. Опциональный экспорт FBX обратно в DAZ Studio (Y-Up)
        export_path = str(payload.get("exportPath") or payload.get("path") or "").strip()
        if export_path:
            os.makedirs(os.path.dirname(os.path.abspath(export_path)), exist_ok=True)
            bpy.ops.object.select_all(action="DESELECT")
            arm_obj.select_set(True)
            for m_obj in target_meshes:
                m_obj.select_set(True)
            bpy.ops.export_scene.fbx(
                filepath=export_path,
                use_selection=bool(payload.get("selectedOnly", False)),
                global_scale=float(payload.get("globalScale", 1.0)),
                apply_unit_scale=True,
                apply_scale_options="FBX_SCALE_NONE",
                axis_forward="Z",
                axis_up="Y",
                armature_nodetype="NULL",
                add_leaf_bones=False,
                primary_bone_axis="Y",
                secondary_bone_axis="X",
                mesh_smooth_type="FACE",
                use_mesh_modifiers=False,
                bake_anim=bool(payload.get("bakeAnim", False)),
            )
            export_result_path = export_path

        qa_report = None
        if run_qa:
            qa_res = _validate_scene_qa({"target": arm_obj.name, "floorZ": float(payload.get("floorZ", 0.0))})
            if qa_res.get("ok"):
                qa_report = qa_res.get("data")
    finally:
        with contextlib.suppress(Exception):
            bpy.context.view_layer.objects.active = prev_active

    _mark_command("convert_genesis")
    return {
        "ok": True,
        "output": (
            f"Конвертация {source_key} -> {target_key} завершена: "
            f"поза={pose_info['applied']} (плечо={pose_info['upperArmDeg']:+.1f}°, ShapeKeys={len(pose_info['preservedShapeKeyMeshes'])}), "
            f"костей переименовано={remap_info['renamedBones']}, удалено={remap_info['removedBones']}, "
            f"мешей={len(target_meshes)}"
            + (f", экспорт={export_result_path}" if export_result_path else "")
        ),
        "error": "",
        "data": {
            "sourceGeneration": source_key,
            "targetGeneration": target_key,
            "armature": arm_obj.name,
            "pose": pose_info,
            "remap": remap_info,
            "fitClothing": fit_result,
            "exportPath": export_result_path,
            "qaReport": qa_report,
        },
    }


_WARDROBE_LAYER_PRIORITY = {
    "body": 0,
    "underwear": 1,
    "clothing": 2,
    "armor": 3,
    "outerwear": 3,
    "accessories": 3,
    "shoes": 4,
    "jewelry": 5,
}

_DEFAULT_LAYER_OFFSET_M = {
    "underwear": 0.002,
    "clothing": 0.0045,
    "armor": 0.007,
    "outerwear": 0.0065,
    "accessories": 0.005,
    "shoes": 0.0035,
    "jewelry": 0.0,
}

_RIGID_BONE_ALIASES = {
    "head": ("head", "Head", "head_01"),
    "neck": ("neck_01", "neck", "Neck", "neckLower", "neckUpper"),
    "neck_01": ("neck_01", "neck", "Neck", "neckLower", "neckUpper"),
    "hand_l": ("hand_l", "lHand", "l_hand", "LeftHand", "mixamorig:LeftHand"),
    "hand_r": ("hand_r", "rHand", "r_hand", "RightHand", "mixamorig:RightHand"),
    "foot_l": ("foot_l", "lFoot", "l_foot", "LeftFoot", "mixamorig:LeftFoot"),
    "foot_r": ("foot_r", "rFoot", "r_foot", "RightFoot", "mixamorig:RightFoot"),
    "spine_01": ("spine_01", "abdomenLower", "abdomen", "Spine", "spine"),
    "spine_02": ("spine_02", "abdomenUpper", "chestLower", "chest", "Spine1"),
    "spine_03": ("spine_03", "chestUpper", "chest", "UpperChest", "Spine2"),
    "pelvis": ("pelvis", "hip", "Hips", "Pelvis"),
    "lowerarm_l": ("lowerarm_l", "lForearm", "lForeArm", "l_forearm", "LeftForeArm"),
    "lowerarm_r": ("lowerarm_r", "rForearm", "rForeArm", "r_forearm", "RightForeArm"),
    "clavicle_l": ("clavicle_l", "lCollar", "l_collar", "LeftShoulder"),
    "clavicle_r": ("clavicle_r", "rCollar", "r_collar", "RightShoulder"),
}


def _normalize_wardrobe_layer(raw_layer: str | None, obj_name: str = "") -> str:
    text = (raw_layer or "").strip().lower()
    if text:
        if any(k in text for k in ("underwear", "lingerie", "panties", "briefs", "bra", "bikini", "under", "бель")):
            return "underwear"
        if any(k in text for k in ("jewel", "ring", "earring", "glass", "eyewear", "choker", "necklace", "crown", "tiara", "watch", "piercing", "rigid", "украш", "очк", "серьг", "кольц")):
            return "jewelry"
        if any(k in text for k in ("shoe", "heel", "boot", "sneaker", "sandal", "footwear", "обув", "туфл", "сапог", "каблук")):
            return "shoes"
        if any(k in text for k in ("armor", "outer", "coat", "jacket", "cape", "cloak", "belt", "broach", "брон", "пальт", "плащ", "куртк")):
            return "armor"
        if any(k in text for k in ("accessor", "prop", "аксессуар")):
            return "accessories"
        if any(k in text for k in ("body", "skin", "тело", "кож")):
            return "body"
        if any(k in text for k in ("cloth", "dress", "shirt", "pants", "skirt", "top", "одежд", "плать")):
            return "clothing"

    lower = obj_name.lower()
    if any(k in lower for k in ("chair", "sofa", "couch", "bed", "table", "desk", "bench", "stool", "throne", "furniture")):
        return "furniture"
    if any(k in lower for k in ("earring", "necklace", "bracelet", "choker", "glasses", "eyewear", "sunglass", "tiara", "crown", "hairpin", "broach", "pendant", "piercing", "jewelry", "ring")):
        return "jewelry"
    if any(k in lower for k in ("shoe", "heel", "boot", "sneaker", "sandal", "pump", "loafer", "slipper", "stiletto", "footwear")):
        return "shoes"
    if any(k in lower for k in ("underwear", "lingerie", "panties", "briefs", "bra", "bikini", "boxer", "thong")):
        return "underwear"
    if any(k in lower for k in ("armor", "cuirass", "pauldron", "trench", "overcoat", "cape", "cloak", "shield", "holster")):
        return "armor"
    if any(k in lower for k in ("body", "skin", "genesis", "zoi_female", "zoi_male", "character_base")):
        return "body"
    return "clothing"


def _infer_default_bone_for_accessory(obj, body_obj=None) -> str:
    lower = obj.name.lower()
    if any(k in lower for k in ("earring", "ear", "glass", "eyewear", "sunglass", "tiara", "crown", "hair", "hat", "cap", "helm", "head", "nose", "lip")):
        return "head"
    if any(k in lower for k in ("necklace", "choker", "collar", "pendant", "neck")):
        return "neck_01"
    if any(k in lower for k in ("ring_l", "l_ring", "bracelet_l", "watch_l", "glove_l", "hand_l", "lhand")):
        return "hand_l"
    if any(k in lower for k in ("ring_r", "r_ring", "bracelet_r", "watch_r", "glove_r", "hand_r", "rhand")):
        return "hand_r"
    if any(k in lower for k in ("ring", "bracelet", "watch")):
        return "hand_l"
    if any(k in lower for k in ("shoe_l", "boot_l", "heel_l", "anklet_l", "foot_l", "lfoot")):
        return "foot_l"
    if any(k in lower for k in ("shoe_r", "boot_r", "heel_r", "anklet_r", "foot_r", "rfoot")):
        return "foot_r"
    if any(k in lower for k in ("belt", "waist", "hip", "holster", "pelvis")):
        return "pelvis"

    if body_obj is not None and obj.bound_box and body_obj.bound_box:
        body_zs = [(body_obj.matrix_world @ Vector(c)).z for c in body_obj.bound_box]
        obj_zs = [(obj.matrix_world @ Vector(c)).z for c in obj.bound_box]
        if body_zs and obj_zs:
            bmin, bmax = min(body_zs), max(body_zs)
            span = max(bmax - bmin, 0.05)
            obj_center_z = (min(obj_zs) + max(obj_zs)) * 0.5
            frac = (obj_center_z - bmin) / span
            if frac >= 0.86:
                return "head"
            if frac >= 0.78:
                return "neck_01"
            if frac >= 0.56:
                return "spine_02"
            if frac >= 0.40:
                return "pelvis"
            return "foot_l"
    return "head"


def _resolve_armature_bone_name(arm_obj, requested_bone: str | None) -> str | None:
    if arm_obj is None or arm_obj.data is None or not arm_obj.data.bones:
        return None
    req = (requested_bone or "").strip()
    bones = arm_obj.data.bones
    if not req:
        req = "head"

    if req in bones:
        return req

    lower_map = {b.name.lower(): b.name for b in bones}
    req_low = req.lower()
    if req_low in lower_map:
        return lower_map[req_low]

    stripped_map = {_SUFFIX_RE.sub("", b.name).lower(): b.name for b in bones}
    if req_low in stripped_map:
        return stripped_map[req_low]

    candidates = _RIGID_BONE_ALIASES.get(req_low, (req,))
    for cand in candidates:
        if cand in bones:
            return cand
        c_low = cand.lower()
        if c_low in lower_map:
            return lower_map[c_low]
        if c_low in stripped_map:
            return stripped_map[c_low]

    for b in bones:
        if req_low in b.name.lower():
            return b.name
    return None


def _transfer_weights_with_shape_key_safety(
    src_mesh,
    dst_mesh,
    target_arm=None,
    clear_existing: bool = True,
    limit_weights: int = 4,
) -> tuple[bool, str]:
    if src_mesh is None or len(src_mesh.vertex_groups) == 0:
        return False, "none"

    if clear_existing:
        dst_mesh.vertex_groups.clear()

    transfer_method = "none"
    weights_done = False
    has_shape_keys = bool(dst_mesh.data.shape_keys and len(dst_mesh.data.shape_keys.key_blocks) > 0)

    if not has_shape_keys:
        try:
            bpy.ops.object.select_all(action="DESELECT")
            dst_mesh.select_set(True)
            bpy.context.view_layer.objects.active = dst_mesh
            dt = dst_mesh.modifiers.new(name="Hub_CrossGen_WeightTransfer", type="DATA_TRANSFER")
            dt.object = src_mesh
            dt.use_vert_data = True
            dt.data_types_verts = {"VGROUP_WEIGHTS"}
            dt.vert_mapping = "POLYINTERP_NEAREST"
            bpy.ops.object.datalayout_transfer(modifier=dt.name)
            bpy.ops.object.modifier_apply(modifier=dt.name)
            transfer_method = "DATA_TRANSFER"
            weights_done = True
        except Exception:
            with contextlib.suppress(Exception):
                m_dt = dst_mesh.modifiers.get("Hub_CrossGen_WeightTransfer")
                if m_dt is not None:
                    dst_mesh.modifiers.remove(m_dt)
            _transfer_weights_kdtree_fallback(src_mesh, dst_mesh, clear_existing=clear_existing)
            transfer_method = "KDTree"
            weights_done = True
    else:
        try:
            bpy.ops.object.select_all(action="DESELECT")
            dst_mesh.select_set(True)
            src_mesh.select_set(True)
            bpy.context.view_layer.objects.active = src_mesh
            bpy.ops.object.data_transfer(
                data_type="VGROUP_WEIGHTS",
                vert_mapping="POLYINTERP_NEAREST",
                layers_select_src="ALL",
                layers_select_dst="NAME",
            )
            if len(dst_mesh.vertex_groups) > 0:
                transfer_method = "op_data_transfer"
                weights_done = True
            else:
                _transfer_weights_kdtree_fallback(src_mesh, dst_mesh, clear_existing=clear_existing)
                transfer_method = "KDTree"
                weights_done = True
        except Exception:
            _transfer_weights_kdtree_fallback(src_mesh, dst_mesh, clear_existing=clear_existing)
            transfer_method = "KDTree"
            weights_done = True

    if target_arm is not None:
        arm_mod = next((m for m in dst_mesh.modifiers if m.type == "ARMATURE"), None)
        if arm_mod is None:
            arm_mod = dst_mesh.modifiers.new(name="Armature", type="ARMATURE")
        arm_mod.object = target_arm
        if dst_mesh.parent != target_arm or dst_mesh.parent_type == "BONE":
            saved_mw = dst_mesh.matrix_world.copy()
            dst_mesh.parent = target_arm
            dst_mesh.parent_type = "OBJECT"
            dst_mesh.matrix_world = saved_mw

    if len(dst_mesh.vertex_groups) > 0:
        bpy.ops.object.select_all(action="DESELECT")
        dst_mesh.select_set(True)
        bpy.context.view_layer.objects.active = dst_mesh
        bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=limit_weights)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)

    return weights_done, transfer_method


def _rigid_bone_attach_single(
    obj,
    arm_obj,
    requested_bone: str | None,
    attach_mode: str = "bone_parent",
    remove_shrinkwrap: bool = True,
    snap_to_bone: bool = False,
    location_offset=None,
    rotation_offset_deg=None,
    body_obj=None,
) -> dict:
    if remove_shrinkwrap:
        for m in list(obj.modifiers):
            if m.type == "SHRINKWRAP" or m.name.startswith("Hub_CrossGen_Shrinkwrap") or m.name.startswith("Hub_Layer_Shrinkwrap"):
                obj.modifiers.remove(m)

    bone_query = requested_bone or _infer_default_bone_for_accessory(obj, body_obj)
    resolved_bone = _resolve_armature_bone_name(arm_obj, bone_query)
    if not resolved_bone:
        raise ValueError(f"Целевая кость '{bone_query}' не найдена в скелете '{arm_obj.name}'.")

    mode_clean = (attach_mode or "bone_parent").strip().lower()
    if mode_clean not in ("bone_parent", "child_of", "vertex_group"):
        mode_clean = "bone_parent"

    pbone = arm_obj.pose.bones.get(resolved_bone)
    bone_obj = arm_obj.data.bones.get(resolved_bone)

    # Очищаем старый CHILD_OF, если переключаемся
    for c in list(obj.constraints):
        if c.type == "CHILD_OF" and c.name.startswith("Hub_RigidAttach"):
            obj.constraints.remove(c)

    if mode_clean == "bone_parent":
        # Удаляем Armature-модификатор с украшения, чтобы оно не растягивалось скином
        for m in list(obj.modifiers):
            if m.type == "ARMATURE":
                obj.modifiers.remove(m)
        saved_mw = obj.matrix_world.copy()
        obj.parent = arm_obj
        obj.parent_type = "BONE"
        obj.parent_bone = resolved_bone
        if snap_to_bone and bone_obj is not None:
            bone_world_pos = arm_obj.matrix_world @ (pbone.head if pbone else bone_obj.head_local)
            obj.matrix_world = Matrix.Translation(bone_world_pos)
        else:
            obj.matrix_world = saved_mw
    elif mode_clean == "child_of":
        for m in list(obj.modifiers):
            if m.type == "ARMATURE":
                obj.modifiers.remove(m)
        if obj.parent == arm_obj and obj.parent_type == "BONE":
            saved_mw = obj.matrix_world.copy()
            obj.parent = None
            obj.parent_type = "OBJECT"
            obj.matrix_world = saved_mw
        con = obj.constraints.new(type="CHILD_OF")
        con.name = f"Hub_RigidAttach_{resolved_bone}"
        con.target = arm_obj
        con.subtarget = resolved_bone
        if snap_to_bone and pbone is not None:
            con.inverse_matrix = Matrix.Identity(4)
        elif pbone is not None:
            bone_world = arm_obj.matrix_world @ pbone.matrix
            with contextlib.suppress(Exception):
                con.inverse_matrix = bone_world.inverted()
    else:
        # rigid vertex_group (1.0 вес одной кости — безопасно для экспорта в FBX/UE5/Unity без деформации Shrinkwrap)
        if obj.type == "MESH" and obj.data is not None:
            obj.vertex_groups.clear()
            vg = obj.vertex_groups.new(name=resolved_bone)
            all_indices = [v.index for v in obj.data.vertices]
            if all_indices:
                vg.add(all_indices, 1.0, "REPLACE")
            arm_mod = next((m for m in obj.modifiers if m.type == "ARMATURE"), None)
            if arm_mod is None:
                arm_mod = obj.modifiers.new(name="Armature", type="ARMATURE")
            arm_mod.object = arm_obj
            saved_mw = obj.matrix_world.copy()
            obj.parent = arm_obj
            obj.parent_type = "OBJECT"
            obj.matrix_world = saved_mw

    if isinstance(location_offset, (list, tuple)) and len(location_offset) == 3:
        obj.location = (
            float(obj.location[0]) + float(location_offset[0]),
            float(obj.location[1]) + float(location_offset[1]),
            float(obj.location[2]) + float(location_offset[2]),
        )

    if isinstance(rotation_offset_deg, (list, tuple)) and len(rotation_offset_deg) == 3:
        obj.rotation_euler = (
            float(obj.rotation_euler[0]) + math.radians(float(rotation_offset_deg[0])),
            float(obj.rotation_euler[1]) + math.radians(float(rotation_offset_deg[1])),
            float(obj.rotation_euler[2]) + math.radians(float(rotation_offset_deg[2])),
        )

    return {
        "mesh": obj.name,
        "layer": _normalize_wardrobe_layer(None, obj.name),
        "mode": "rigid_bone_attach",
        "attachMode": mode_clean,
        "bone": resolved_bone,
        "armature": arm_obj.name,
        "shrinkwrapRemoved": remove_shrinkwrap,
        "shapeKeysCount": len(obj.data.shape_keys.key_blocks) if (obj.type == "MESH" and obj.data and obj.data.shape_keys) else 0,
    }


def _rigid_bone_attach(payload: dict) -> dict:
    body_obj, target_arm = _resolve_cross_gen_body_and_armature(payload)
    if target_arm is None:
        return {
            "ok": False,
            "output": "",
            "error": "Целевой скелет (Armature) для жёсткого крепления украшения не найден в сцене Blender.",
        }

    candidate_names: list[str] = []
    for key in ("object", "itemName", "targetMesh", "name", "accessory", "jewelry"):
        val = payload.get(key)
        if val and str(val).strip():
            for part in str(val).split(","):
                s = part.strip()
                if s and s not in candidate_names:
                    candidate_names.append(s)

    raw_items = payload.get("items")
    if isinstance(raw_items, (list, tuple)):
        for it in raw_items:
            s = str(it).strip()
            if s and s not in candidate_names:
                candidate_names.append(s)

    if not candidate_names:
        return {
            "ok": False,
            "output": "",
            "error": "Укажите object / itemName / items (имя украшения или аксессуара в сцене) для rigid_bone_attach.",
        }

    requested_bone = str(payload.get("bone") or payload.get("attachToBone") or "").strip() or None
    attach_mode = str(payload.get("attachMode") or "bone_parent").strip().lower()
    remove_shrinkwrap = _parse_bool_flag(payload.get("removeShrinkwrap"), True)
    snap_to_bone = _parse_bool_flag(payload.get("snapToBone"), False)
    location_offset = payload.get("locationOffset")
    rotation_offset_deg = payload.get("rotationOffsetDeg")

    prev_active = bpy.context.view_layer.objects.active
    with contextlib.suppress(Exception):
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")

    attached = []
    try:
        for obj_name in candidate_names:
            obj = bpy.data.objects.get(obj_name)
            if obj is None or obj == body_obj or obj == target_arm:
                return {
                    "ok": False,
                    "output": "",
                    "error": f"Объект украшения/аксессуара '{obj_name}' не найден в сцене Blender.",
                }
            res_item = _rigid_bone_attach_single(
                obj=obj,
                arm_obj=target_arm,
                requested_bone=requested_bone,
                attach_mode=attach_mode,
                remove_shrinkwrap=remove_shrinkwrap,
                snap_to_bone=snap_to_bone,
                location_offset=location_offset,
                rotation_offset_deg=rotation_offset_deg,
                body_obj=body_obj,
            )
            attached.append(res_item)
        bpy.context.view_layer.update()
    except ValueError as ve:
        return {"ok": False, "output": "", "error": str(ve)}
    finally:
        with contextlib.suppress(Exception):
            bpy.context.view_layer.objects.active = prev_active

    _mark_command("rigid_bone_attach")
    bones_desc = ", ".join(f"{a['mesh']}->{a['bone']}" for a in attached)
    return {
        "ok": True,
        "output": f"Жёсткое крепление к кости ({attach_mode}) без искажения Shrinkwrap выполнено: {bones_desc}.",
        "error": "",
        "data": {
            "armature": target_arm.name,
            "attachMode": attach_mode,
            "attachedItems": attached,
        },
    }


def _fit_clothing_layers(payload: dict) -> dict:
    scene = bpy.context.scene
    body_obj, target_arm = _resolve_cross_gen_body_and_armature(payload)
    if body_obj is None:
        return {
            "ok": False,
            "output": "",
            "error": "Целевой меш тела (bodyTarget/target) не найден в сцене Blender.",
        }

    default_wrap_mode = str(payload.get("wrapMode", "OUTSIDE_SURFACE")).strip().upper()
    if default_wrap_mode not in ("OUTSIDE_SURFACE", "ON_SURFACE", "ABOVE_SURFACE", "OUTSIDE"):
        return {
            "ok": False,
            "output": "",
            "error": f"Недопустимый wrapMode='{default_wrap_mode}'. Допустимы: OUTSIDE_SURFACE, ON_SURFACE, ABOVE_SURFACE, OUTSIDE.",
        }

    body_zs = [(body_obj.matrix_world @ Vector(c)).z for c in body_obj.bound_box]
    body_height = max(body_zs) - min(body_zs) if body_zs else 1.7
    unit_scale_ratio = max(body_height / 1.7, 0.01)

    global_offset_override = payload.get("shrinkwrapOffset")
    if global_offset_override is not None:
        global_offset_override = float(global_offset_override)
        if not math.isfinite(global_offset_override) or global_offset_override < 0.0:
            return {
                "ok": False,
                "output": "",
                "error": f"Некорректный shrinkwrapOffset={global_offset_override} (должен быть >= 0).",
            }

    do_shrinkwrap = _parse_bool_flag(payload.get("shrinkwrap"), True)
    do_transfer = _parse_bool_flag(payload.get("transferWeights"), True)
    clear_existing_weights = _parse_bool_flag(payload.get("clearExistingWeights"), True)
    limit_weights = max(1, min(8, int(payload.get("limitWeights", 4))))
    do_corrective = _parse_bool_flag(payload.get("correctiveSmooth"), True)
    smooth_factor = max(0.0, min(1.0, float(payload.get("smoothFactor", 0.5))))
    smooth_iterations = max(1, min(30, int(payload.get("smoothIterations", 5))))
    keep_corrective = _parse_bool_flag(payload.get("keepCorrectiveSmoothModifier"), True)
    default_attach_mode = str(payload.get("attachMode") or "bone_parent").strip().lower()
    default_weight_source = str(payload.get("weightSource") or "auto").strip().lower()
    run_qa = _parse_bool_flag(payload.get("validateQa"), True)
    floor_z = float(payload.get("floorZ", 0.0))

    raw_layers = payload.get("layers")
    layer_specs: list[dict] = []

    if isinstance(raw_layers, (list, tuple)) and len(raw_layers) > 0:
        for idx, entry in enumerate(raw_layers):
            if isinstance(entry, str):
                name = entry.strip()
                if not name:
                    continue
                obj = bpy.data.objects.get(name)
                if obj is None or obj == body_obj:
                    continue
                layer_kind = _normalize_wardrobe_layer(None, obj.name)
                layer_specs.append({
                    "obj": obj,
                    "layer": layer_kind,
                    "priority": _WARDROBE_LAYER_PRIORITY.get(layer_kind, 2),
                    "index": idx,
                    "raw": {},
                })
            elif isinstance(entry, dict):
                obj_name = str(entry.get("name") or entry.get("itemName") or entry.get("object") or entry.get("mesh") or "").strip()
                if not obj_name:
                    continue
                obj = bpy.data.objects.get(obj_name)
                if obj is None or obj == body_obj:
                    continue
                layer_kind = _normalize_wardrobe_layer(entry.get("layer") or entry.get("category"), obj.name)
                explicit_prio = entry.get("priority")
                prio = int(explicit_prio) if explicit_prio is not None else _WARDROBE_LAYER_PRIORITY.get(layer_kind, 2)
                layer_specs.append({
                    "obj": obj,
                    "layer": layer_kind,
                    "priority": prio,
                    "index": idx,
                    "raw": entry,
                })
    else:
        has_explicit_items = bool(
            payload.get("items")
            or payload.get("itemName")
            or payload.get("clothing")
            or payload.get("clothMesh")
            or payload.get("garment")
        )
        meshes = _resolve_cross_gen_clothing_meshes(payload, body_obj) if has_explicit_items else []
        if not has_explicit_items:
            # Автообнаружение всех видимых слоёв (бельё, одежда, броня, обувь, украшения) в сцене
            for o in scene.objects:
                if o.type != "MESH" or o.data is None or o == body_obj or not o.visible_get():
                    continue
                lk = _normalize_wardrobe_layer(None, o.name)
                if lk not in ("body", "furniture"):
                    meshes.append(o)
        for idx, obj in enumerate(meshes):
            layer_kind = _normalize_wardrobe_layer(None, obj.name)
            layer_specs.append({
                "obj": obj,
                "layer": layer_kind,
                "priority": _WARDROBE_LAYER_PRIORITY.get(layer_kind, 2),
                "index": idx,
                "raw": {},
            })

    if not layer_specs:
        return {
            "ok": False,
            "output": "",
            "error": "Слои одежды/обуви/украшений для послойной подгонки не найдены (укажите layers или items).",
        }

    # Детерминированная сортировка по стеку: body(0) -> underwear(1) -> clothing(2) -> armor(3) -> shoes(4) -> jewelry(5)
    layer_specs.sort(key=lambda s: (s["priority"], s["index"]))

    prev_active = bpy.context.view_layer.objects.active
    with contextlib.suppress(Exception):
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")

    fitted_surface_chain: list[tuple[object, float]] = [(body_obj, 0.0)]
    fitted_details = []
    rigid_details = []
    bvh_available = BVHTree is not None

    try:
        for spec in layer_specs:
            cloth = spec["obj"]
            layer_kind = spec["layer"]
            entry = spec["raw"]

            explicit_mode = str(entry.get("mode") or "auto").strip().lower()
            requested_bone = str(entry.get("bone") or entry.get("attachToBone") or "").strip() or None
            is_rigid = (
                explicit_mode == "rigid"
                or (explicit_mode != "shrinkwrap" and (layer_kind == "jewelry" or requested_bone is not None))
            )

            if is_rigid:
                if target_arm is None:
                    return {
                        "ok": False,
                        "output": "",
                        "error": f"Для жёсткого крепления '{cloth.name}' требуется скелет (Armature), но он не найден.",
                    }
                rigid_info = _rigid_bone_attach_single(
                    obj=cloth,
                    arm_obj=target_arm,
                    requested_bone=requested_bone,
                    attach_mode=str(entry.get("attachMode") or default_attach_mode),
                    remove_shrinkwrap=_parse_bool_flag(entry.get("removeShrinkwrap"), True),
                    snap_to_bone=_parse_bool_flag(entry.get("snapToBone"), False),
                    location_offset=entry.get("locationOffset"),
                    rotation_offset_deg=entry.get("rotationOffsetDeg"),
                    body_obj=body_obj,
                )
                rigid_details.append(rigid_info)
                fitted_details.append(rigid_info)
                continue

            raw_layer_offset = entry.get("offset") if entry.get("offset") is not None else entry.get("shrinkwrapOffset")
            if raw_layer_offset is not None:
                layer_offset = float(raw_layer_offset)
            elif global_offset_override is not None:
                layer_offset = float(global_offset_override)
            else:
                base_off = _DEFAULT_LAYER_OFFSET_M.get(layer_kind, 0.0045)
                layer_offset = round(base_off * unit_scale_ratio, 5)

            if not math.isfinite(layer_offset) or layer_offset < 0.0:
                return {
                    "ok": False,
                    "output": "",
                    "error": f"Некорректный offset={layer_offset} для слоя '{cloth.name}'.",
                }

            item_wrap_mode = str(entry.get("wrapMode") or default_wrap_mode).strip().upper()
            item_shrinkwrap = _parse_bool_flag(entry.get("shrinkwrap"), do_shrinkwrap)
            item_transfer = _parse_bool_flag(entry.get("transferWeights"), do_transfer)
            item_corrective = _parse_bool_flag(entry.get("correctiveSmooth"), do_corrective)
            item_keep_cs = _parse_bool_flag(entry.get("keepCorrectiveSmoothModifier"), keep_corrective)
            item_limit_weights = max(1, min(8, int(entry.get("limitWeights", limit_weights))))
            item_weight_source = str(entry.get("weightSource") or default_weight_source).strip().lower()

            overlap_body_before = _count_mesh_bvh_overlap(body_obj, cloth)
            prev_layer_obj = fitted_surface_chain[-1][0] if len(fitted_surface_chain) > 1 else None
            overlap_prev_before = _count_mesh_bvh_overlap(prev_layer_obj, cloth) if prev_layer_obj is not None else None

            # 1) Послойный Shrinkwrap с сохранением Shape Keys:
            #    сначала по body_obj (базовая форма), затем OUTSIDE по всем предыдущим слоям (чтобы не просвечивали)
            shrinkwrap_targets_applied: list[str] = []
            if item_shrinkwrap:
                saved_arm_vis = []
                for m in cloth.modifiers:
                    if m.type == "ARMATURE":
                        saved_arm_vis.append((m, m.show_viewport))
                        m.show_viewport = False

                try:
                    for idx_ref, (ref_obj, ref_offset) in enumerate(fitted_surface_chain):
                        sw_name = f"Hub_Layer_Shrinkwrap_{idx_ref}"
                        old_sw = cloth.modifiers.get(sw_name)
                        if old_sw is not None:
                            cloth.modifiers.remove(old_sw)

                        sw = cloth.modifiers.new(name=sw_name, type="SHRINKWRAP")
                        sw.target = ref_obj
                        sw.wrap_method = "NEAREST_SURFACEPOINT"
                        if idx_ref == 0:
                            sw.wrap_mode = item_wrap_mode
                            sw.offset = layer_offset
                        else:
                            # Для поверх-лежащих слоёв выталкиваем только провалившиеся внутрь вершины (OUTSIDE)
                            sw.wrap_mode = "OUTSIDE"
                            sw.offset = max(round(0.0015 * unit_scale_ratio, 5), round(abs(layer_offset - ref_offset), 5))
                        sw.use_negative_direction = False
                        with contextlib.suppress(Exception):
                            idx_mod = cloth.modifiers.find(sw.name)
                            if idx_mod > 0:
                                cloth.modifiers.move(idx_mod, 0)

                        _apply_or_bake_modifier_safe(cloth, sw.name)
                        shrinkwrap_targets_applied.append(ref_obj.name)
                finally:
                    for m, vis in saved_arm_vis:
                        with contextlib.suppress(Exception):
                            m.show_viewport = vis

            # 2) Перенос весов от предыдущего слоя (если указан previous_layer и есть группы) или тела + Armature
            weight_src = (
                prev_layer_obj
                if (item_weight_source == "previous_layer" and prev_layer_obj is not None and len(prev_layer_obj.vertex_groups) > 0)
                else body_obj
            )
            weights_done = False
            transfer_method = "none"
            if item_transfer:
                weights_done, transfer_method = _transfer_weights_with_shape_key_safety(
                    src_mesh=weight_src,
                    dst_mesh=cloth,
                    target_arm=target_arm,
                    clear_existing=clear_existing_weights,
                    limit_weights=item_limit_weights,
                )

            # 3) Corrective Smooth после Armature (защищая Shape Keys при отключённом keepCorrectiveSmoothModifier)
            corrective_done = False
            if item_corrective:
                cs_name = "Hub_CrossGen_CorrectiveSmooth"
                old_cs = cloth.modifiers.get(cs_name)
                if old_cs is not None:
                    cloth.modifiers.remove(old_cs)
                cs = cloth.modifiers.new(name=cs_name, type="CORRECTIVE_SMOOTH")
                cs.factor = smooth_factor
                cs.iterations = smooth_iterations
                cs.smooth_type = "SIMPLE"
                cs.use_pin_boundary = True
                cs.rest_source = "ORCO"
                if not item_keep_cs:
                    _apply_or_bake_modifier_safe(cloth, cs.name)
                corrective_done = True

            bpy.context.view_layer.update()
            overlap_body_after = _count_mesh_bvh_overlap(body_obj, cloth)
            overlap_prev_after = _count_mesh_bvh_overlap(prev_layer_obj, cloth) if prev_layer_obj is not None else None

            fitted_surface_chain.append((cloth, layer_offset))
            fitted_details.append({
                "mesh": cloth.name,
                "layer": layer_kind,
                "priority": spec["priority"],
                "mode": "layered_shrinkwrap",
                "shrinkwrapOffset": layer_offset,
                "shrinkwrapTargets": shrinkwrap_targets_applied,
                "weightsTransferred": weights_done,
                "weightSource": weight_src.name if weights_done else None,
                "weightTransferMethod": transfer_method,
                "correctiveSmoothApplied": corrective_done,
                "keepCorrectiveSmoothModifier": item_keep_cs,
                "shapeKeysCount": len(cloth.data.shape_keys.key_blocks) if (cloth.data and cloth.data.shape_keys) else 0,
                "overlapBodyBefore": overlap_body_before,
                "overlapBodyAfter": overlap_body_after,
                "overlapPrevBefore": overlap_prev_before,
                "overlapPrevAfter": overlap_prev_after,
            })
    except ValueError as ve:
        return {"ok": False, "output": "", "error": str(ve)}
    finally:
        with contextlib.suppress(Exception):
            bpy.context.view_layer.objects.active = prev_active

    qa_data = None
    qa_note = ""
    if run_qa:
        qa_res = _validate_scene_qa({
            "target": body_obj.name,
            "floorZ": floor_z,
            "checkBones": True,
            "checkMaterials": _parse_bool_flag(payload.get("checkMaterials"), False),
            "checkClipping": True,
            "checkFloor": _parse_bool_flag(payload.get("checkFloor"), False),
        })
        if qa_res.get("ok"):
            qa_data = qa_res.get("data")
            clip_pairs = qa_data.get("clippingPairCount", 0) if isinstance(qa_data, dict) else 0
            qa_note = f", validate_scene_qa clippingPairs={clip_pairs}"

    _mark_command("fit_clothing_layers")
    stack_summary = " -> ".join(f"{d['mesh']}({d['layer']})" for d in fitted_details)
    return {
        "ok": True,
        "output": (
            f"Послойная подгонка выполнена на {len(fitted_details)} слоях относительно '{body_obj.name}': "
            f"{stack_summary} (жёстких креплений={len(rigid_details)}{qa_note})."
        ),
        "error": "",
        "data": {
            "bodyMesh": body_obj.name,
            "targetArmature": target_arm.name if target_arm is not None else None,
            "bvhAvailable": bvh_available,
            "fittedLayers": fitted_details,
            "rigidAttachments": rigid_details,
            "qaReport": qa_data,
        },
    }


_MATERIAL_PRESETS = {
    "skin": {"roughness": 0.48, "metallic": 0.0, "ior": 1.4, "specular": 0.45, "subsurfaceWeight": 0.15, "coatWeight": 0.05},
    "silk": {"roughness": 0.22, "metallic": 0.0, "ior": 1.55, "specular": 0.6, "coatWeight": 0.1},
    "denim": {"roughness": 0.82, "metallic": 0.0, "ior": 1.45, "specular": 0.25, "defaultColor": [0.16, 0.25, 0.42, 1.0]},
    "fabric": {"roughness": 0.85, "metallic": 0.0, "ior": 1.45, "specular": 0.25},
    "leather": {"roughness": 0.38, "metallic": 0.0, "ior": 1.5, "specular": 0.5, "coatWeight": 0.12, "defaultColor": [0.22, 0.13, 0.08, 1.0]},
    "gold": {"roughness": 0.18, "metallic": 1.0, "ior": 1.5, "specular": 0.5, "defaultColor": [0.85, 0.65, 0.22, 1.0]},
    "silver": {"roughness": 0.16, "metallic": 1.0, "ior": 1.5, "specular": 0.5, "defaultColor": [0.88, 0.89, 0.91, 1.0]},
    "chrome": {"roughness": 0.06, "metallic": 1.0, "ior": 1.5, "specular": 0.8, "defaultColor": [0.92, 0.93, 0.95, 1.0]},
    "wood": {"roughness": 0.62, "metallic": 0.0, "ior": 1.5, "specular": 0.4, "defaultColor": [0.36, 0.22, 0.11, 1.0]},
    "glass": {"roughness": 0.05, "metallic": 0.0, "ior": 1.52, "specular": 0.5, "transmissionWeight": 0.92, "alpha": 0.25, "defaultColor": [0.92, 0.97, 1.0, 1.0]},
}


def _parse_rgba_value(raw) -> list[float] | None:
    if raw is None:
        return None
    if isinstance(raw, str):
        s = raw.strip()
        if s.startswith("#"):
            s = s[1:]
        if len(s) in (6, 8) and all(ch in "0123456789abcdefABCDEF" for ch in s):
            r = int(s[0:2], 16) / 255.0
            g = int(s[2:4], 16) / 255.0
            b = int(s[4:6], 16) / 255.0
            a = int(s[6:8], 16) / 255.0 if len(s) == 8 else 1.0
            return [round(r, 4), round(g, 4), round(b, 4), round(a, 4)]
        return None
    if isinstance(raw, (list, tuple)) and len(raw) >= 3:
        vals = [float(x) for x in raw[:4]]
        if any(v > 1.0 for v in vals[:3]):
            vals = [v / 255.0 for v in vals[:3]] + ([vals[3] / 255.0 if vals[3] > 1.0 else vals[3]] if len(vals) > 3 else [1.0])
        elif len(vals) == 3:
            vals.append(1.0)
        return [max(0.0, min(1.0, round(v, 4))) for v in vals[:4]]
    return None


def _get_bsdf_input(bsdf, *names: str):
    for n in names:
        sock = bsdf.inputs.get(n)
        if sock is not None:
            return sock
    return None


def _set_image_colorspace_safe(img, is_non_color: bool) -> str:
    candidates = ("Non-Color", "Linear", "Raw") if is_non_color else ("sRGB",)
    for cs_name in candidates:
        try:
            img.colorspace_settings.name = cs_name
            return cs_name
        except Exception:
            continue
    return getattr(img.colorspace_settings, "name", "")


def _ensure_principled_tree(mat):
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
    out_node = next((n for n in nt.nodes if n.type == "OUTPUT_MATERIAL"), None)
    if bsdf is None:
        nt.nodes.clear()
        out_node = nt.nodes.new("ShaderNodeOutputMaterial")
        bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
        nt.links.new(bsdf.outputs["BSDF"], out_node.inputs["Surface"])
    elif out_node is None:
        out_node = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(bsdf.outputs["BSDF"], out_node.inputs["Surface"])
    return nt, bsdf


def _find_or_create_uv_node(nt):
    tex_coord = next((n for n in nt.nodes if n.type == "TEX_COORD"), None)
    if tex_coord is None:
        tex_coord = nt.nodes.new("ShaderNodeTexCoord")
        tex_coord.location = (-780, 0)
    return tex_coord


def _find_upstream_tex_image(socket, visited=None):
    if socket is None or not socket.is_linked:
        return None
    if visited is None:
        visited = set()
    for link in socket.links:
        src_node = link.from_node
        if src_node in visited:
            continue
        visited.add(src_node)
        if src_node.type == "TEX_IMAGE":
            return src_node
        for inp in src_node.inputs:
            found = _find_upstream_tex_image(inp, visited)
            if found is not None:
                return found
    return None


def _bind_pbr_texture_slot(nt, bsdf, slot_kind: str, image_path: str, normal_strength: float = 1.0) -> dict:
    abs_path = os.path.abspath(image_path.strip())
    if not os.path.isfile(abs_path):
        raise ValueError(f"Файл текстуры ({slot_kind}) не найден: {image_path}")

    img = bpy.data.images.load(abs_path, check_existing=True)
    is_non_color = slot_kind in ("normal", "roughness", "metallic", "ao")
    applied_cs = _set_image_colorspace_safe(img, is_non_color=is_non_color)
    tex_coord = _find_or_create_uv_node(nt)

    if slot_kind == "normal":
        norm_sock = _get_bsdf_input(bsdf, "Normal")
        if norm_sock is None:
            raise ValueError("У Principled BSDF отсутствует сокет Normal.")
        existing_nmap = norm_sock.links[0].from_node if norm_sock.is_linked and norm_sock.links[0].from_node.type == "NORMAL_MAP" else None
        existing_tex = _find_upstream_tex_image(norm_sock)
        if existing_tex is not None:
            existing_tex.image = img
            tex_node = existing_tex
            nmap_node = existing_nmap
        else:
            nmap_node = existing_nmap or nt.nodes.new("ShaderNodeNormalMap")
            nmap_node.location = (-220, -240)
            tex_node = nt.nodes.new("ShaderNodeTexImage")
            tex_node.location = (-520, -240)
            tex_node.image = img
            if "UV" in tex_coord.outputs:
                nt.links.new(tex_coord.outputs["UV"], tex_node.inputs["Vector"])
            nt.links.new(tex_node.outputs["Color"], nmap_node.inputs["Color"])
            nt.links.new(nmap_node.outputs["Normal"], norm_sock)
        if nmap_node is not None and "Strength" in nmap_node.inputs:
            nmap_node.inputs["Strength"].default_value = float(normal_strength)
        return {"slot": "normal", "path": abs_path.replace("\\", "/"), "colorspace": applied_cs, "image": img.name}

    if slot_kind == "ao":
        base_sock = _get_bsdf_input(bsdf, "Base Color")
        if base_sock is None:
            return {"slot": "ao", "path": abs_path.replace("\\", "/"), "colorspace": applied_cs, "image": img.name}
        tex_node = next((n for n in nt.nodes if n.type == "TEX_IMAGE" and n.label == "Hub_AO_Map"), None)
        if tex_node is None:
            tex_node = nt.nodes.new("ShaderNodeTexImage")
            tex_node.label = "Hub_AO_Map"
            tex_node.location = (-520, 420)
            if "UV" in tex_coord.outputs:
                nt.links.new(tex_coord.outputs["UV"], tex_node.inputs["Vector"])
        tex_node.image = img
        mix_node = next((n for n in nt.nodes if n.type == "MIX" and n.label == "Hub_AO_Multiply"), None)
        if mix_node is None and base_sock.is_linked:
            with contextlib.suppress(Exception):
                mix_node = nt.nodes.new("ShaderNodeMix")
                mix_node.data_type = "RGBA"
                mix_node.blend_type = "MULTIPLY"
                mix_node.label = "Hub_AO_Multiply"
                mix_node.location = (-220, 260)
                prev_from = base_sock.links[0].from_socket
                nt.links.remove(base_sock.links[0])
                nt.links.new(prev_from, mix_node.inputs[6])  # A (RGBA)
                nt.links.new(tex_node.outputs["Color"], mix_node.inputs[7])  # B (RGBA)
                mix_node.inputs[0].default_value = 1.0  # Factor
                nt.links.new(mix_node.outputs[2], base_sock)  # Result (RGBA)
        return {"slot": "ao", "path": abs_path.replace("\\", "/"), "colorspace": applied_cs, "image": img.name}

    sock_map = {
        "diffuse": ("Base Color",),
        "roughness": ("Roughness",),
        "metallic": ("Metallic",),
        "emission": ("Emission Color", "Emission"),
    }
    pos_map = {
        "diffuse": (-520, 240),
        "roughness": (-520, 20),
        "metallic": (-520, -100),
        "emission": (-520, -380),
    }
    target_sock = _get_bsdf_input(bsdf, *sock_map[slot_kind])
    if target_sock is None:
        raise ValueError(f"У Principled BSDF отсутствует сокет для {slot_kind}.")

    existing_tex = _find_upstream_tex_image(target_sock)
    if existing_tex is not None:
        existing_tex.image = img
        tex_node = existing_tex
    else:
        for old_link in list(target_sock.links):
            nt.links.remove(old_link)
        tex_node = nt.nodes.new("ShaderNodeTexImage")
        tex_node.location = pos_map.get(slot_kind, (-520, 0))
        tex_node.image = img
        if "UV" in tex_coord.outputs:
            nt.links.new(tex_coord.outputs["UV"], tex_node.inputs["Vector"])
        nt.links.new(tex_node.outputs["Color"], target_sock)

    return {"slot": slot_kind, "path": abs_path.replace("\\", "/"), "colorspace": applied_cs, "image": img.name}


def _matches_wildcard_or_substring(candidate: str, pattern: str) -> bool:
    c_low = (candidate or "").strip().lower()
    p_low = (pattern or "").strip().lower()
    if not p_low:
        return True
    if any(ch in p_low for ch in ("*", "?", "[")):
        return fnmatch.fnmatchcase(c_low, p_low)
    return p_low == c_low or p_low in c_low


def _resolve_material_swap_targets(payload: dict):
    scene = bpy.context.scene
    target_raw = str(payload.get("target") or "").strip()
    target_category = str(payload.get("targetCategory") or payload.get("category") or "").strip().lower()
    slot_pattern = str(
        payload.get("slotPattern")
        or payload.get("pattern")
        or payload.get("slot")
        or payload.get("material")
        or ""
    ).strip()
    slot_index_raw = payload.get("slotIndex")
    slot_index = int(slot_index_raw) if slot_index_raw is not None else None

    all_meshes = [o for o in scene.objects if o.type == "MESH" and o.data is not None and not o.name.startswith("UCX_")]
    filtered_meshes = []

    known_categories = {"body", "clothing", "underwear", "armor", "shoes", "jewelry", "furniture", "accessories"}
    if target_raw and not target_category and target_raw.lower() in known_categories and bpy.data.objects.get(target_raw) is None:
        target_category = target_raw.lower()
        target_raw = ""

    for m_obj in all_meshes:
        if target_raw:
            if not _matches_wildcard_or_substring(m_obj.name, target_raw):
                parent_ok = m_obj.parent is not None and _matches_wildcard_or_substring(m_obj.parent.name, target_raw)
                if not parent_ok:
                    continue
        if target_category:
            cat = _normalize_wardrobe_layer(None, m_obj.name)
            cat_match = (
                cat == target_category
                or (target_category == "clothing" and cat in ("clothing", "underwear", "armor"))
                or (target_category == "accessories" and cat in ("accessories", "armor", "jewelry"))
            )
            if not cat_match:
                continue
        filtered_meshes.append(m_obj)

    matched_slots: list[tuple[object, int, object]] = []
    for m_obj in filtered_meshes:
        for idx, slot in enumerate(m_obj.material_slots):
            if slot_index is not None and idx != slot_index:
                continue
            mat = slot.material
            mat_or_slot_name = (mat.name if mat is not None else slot.name) or f"slot_{idx}"
            if slot_pattern and not _matches_wildcard_or_substring(mat_or_slot_name, slot_pattern):
                continue
            if mat is None:
                new_mat_name = slot_pattern if (slot_pattern and not any(ch in slot_pattern for ch in "*?[")) else f"MI_{m_obj.name}_{idx}"
                mat = bpy.data.materials.get(new_mat_name) or bpy.data.materials.new(name=new_mat_name)
                slot.material = mat
            matched_slots.append((m_obj, idx, mat))

    return filtered_meshes, matched_slots


def _serialize_material_spec_entry(mat) -> dict:
    bsdf = None
    if getattr(mat, "use_nodes", False) and mat.node_tree:
        bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)

    def _sfloat(sock_names, default_val):
        sock = _get_bsdf_input(bsdf, *sock_names) if bsdf else None
        if sock is None:
            return default_val
        try:
            return round(float(sock.default_value), 4)
        except Exception:
            return default_val

    def _srgba(sock_names, default_val):
        sock = _get_bsdf_input(bsdf, *sock_names) if bsdf else None
        if sock is None:
            return default_val
        try:
            return [round(float(x), 4) for x in list(sock.default_value)[:4]]
        except Exception:
            return default_val

    def _linked_path(sock_names):
        if bsdf is None:
            return None
        sock = _get_bsdf_input(bsdf, *sock_names)
        tex = _find_upstream_tex_image(sock)
        if tex is not None and getattr(tex, "image", None) is not None and getattr(tex.image, "filepath", ""):
            return bpy.path.abspath(tex.image.filepath).replace("\\", "/")
        return None

    alpha_val = _sfloat(("Alpha",), 1.0)
    alpha_sock = _get_bsdf_input(bsdf, "Alpha") if bsdf else None
    alpha_linked = bool(alpha_sock and alpha_sock.is_linked)
    lower_name = mat.name.lower()
    alpha_mode = "OPAQUE"
    if alpha_linked or alpha_val < 0.99 or any(k in lower_name for k in ("hair", "lash", "brow", "glass", "cornea", "lace", "transparent")):
        alpha_mode = "BLEND" if any(k in lower_name for k in ("glass", "cornea", "water")) else "MASK"

    em_strength = _sfloat(("Emission Strength",), 0.0)
    em_rgba = _srgba(("Emission Color", "Emission"), [0.0, 0.0, 0.0, 1.0])

    entry = {
        "name": mat.name,
        "baseColor": _srgba(("Base Color",), [0.8, 0.8, 0.8, 1.0]),
        "metallic": _sfloat(("Metallic",), 0.0),
        "roughness": _sfloat(("Roughness",), 0.5),
        "ior": _sfloat(("IOR",), 1.5),
        "specular": _sfloat(("Specular IOR Level", "Specular"), 0.5),
        "emissionColor": em_rgba,
        "emissionStrength": em_strength,
        "alpha": alpha_val,
        "alphaMode": alpha_mode,
    }
    diff_p = _linked_path(("Base Color",))
    rough_p = _linked_path(("Roughness",))
    met_p = _linked_path(("Metallic",))
    norm_p = _linked_path(("Normal",))
    if diff_p:
        entry["diffusePath"] = diff_p
    if rough_p:
        entry["roughnessPath"] = rough_p
    if met_p:
        entry["metallicPath"] = met_p
    if norm_p:
        entry["normalPath"] = norm_p
    return entry


def _auto_update_materials_spec_json(payload: dict, touched_materials: list) -> str | None:
    if not _parse_bool_flag(payload.get("autoSaveMaterialsSpec"), True):
        return None

    explicit_spec = str(payload.get("materialsSpecPath") or "").strip()
    job_dir = str(payload.get("jobDir") or payload.get("taskDir") or "").strip()

    if explicit_spec:
        spec_path = explicit_spec
    elif job_dir:
        spec_path = os.path.join(job_dir, "materials_spec.json")
    elif getattr(bpy.data, "filepath", ""):
        spec_path = os.path.join(os.path.dirname(os.path.abspath(bpy.data.filepath)), "materials_spec.json")
    else:
        return None

    existing_specs: list[dict] = []
    if os.path.isfile(spec_path):
        with contextlib.suppress(Exception):
            with open(spec_path, "r", encoding="utf-8") as fh:
                loaded = json.load(fh)
            if isinstance(loaded, dict) and isinstance(loaded.get("materials"), list):
                existing_specs = [dict(x) for x in loaded["materials"] if isinstance(x, dict) and x.get("name")]

    by_name = {entry["name"]: idx for idx, entry in enumerate(existing_specs)}
    for mat in touched_materials:
        updated = _serialize_material_spec_entry(mat)
        if mat.name in by_name:
            existing_specs[by_name[mat.name]] = updated
        else:
            by_name[mat.name] = len(existing_specs)
            existing_specs.append(updated)

    if not existing_specs:
        return None

    spec_dir = os.path.dirname(os.path.abspath(spec_path))
    if spec_dir:
        os.makedirs(spec_dir, exist_ok=True)
    with open(spec_path, "w", encoding="utf-8") as fh:
        json.dump({"materials": existing_specs}, fh, ensure_ascii=False, indent=2)
    return spec_path.replace("\\", "/")


def _material_texture_swap(payload: dict) -> dict:
    preset_raw = str(payload.get("preset") or "").strip().lower()
    preset_cfg = _MATERIAL_PRESETS.get(preset_raw)
    if preset_raw and preset_cfg is None:
        return {
            "ok": False,
            "output": "",
            "error": f"Неизвестный пресет материала '{preset_raw}'. Доступные: {', '.join(sorted(_MATERIAL_PRESETS.keys()))}.",
        }

    filtered_meshes, matched_slots = _resolve_material_swap_targets(payload)
    touched_materials = []
    seen_mat_names = set()
    assigned_info = []

    if not matched_slots:
        # Обратная совместимость assign_pbr_material: если задано точное имя материала без масок, создаем/берём его
        fallback_name = str(payload.get("material") or payload.get("slot") or "").strip()
        has_wildcard = any(ch in fallback_name for ch in "*?[")
        if fallback_name and not has_wildcard:
            mat = bpy.data.materials.get(fallback_name) or bpy.data.materials.new(name=fallback_name)
            touched_materials.append(mat)
            seen_mat_names.add(mat.name)
            if filtered_meshes:
                m0 = filtered_meshes[0]
                if len(m0.data.materials) == 0:
                    m0.data.materials.append(mat)
                else:
                    m0.data.materials[0] = mat
                assigned_info.append({"mesh": m0.name, "slotIndex": 0, "material": mat.name})
        elif not fallback_name and not payload.get("target") and not payload.get("targetCategory") and not payload.get("category") and not payload.get("slotPattern"):
            mat = bpy.data.materials.get("MI_Hub_Material") or bpy.data.materials.new(name="MI_Hub_Material")
            touched_materials.append(mat)
            seen_mat_names.add(mat.name)
        else:
            return {
                "ok": False,
                "output": "",
                "error": "Подходящие слоты материалов по заданному фильтру (target/category/slotPattern) не найдены.",
            }
    else:
        for m_obj, idx, mat in matched_slots:
            assigned_info.append({"mesh": m_obj.name, "slotIndex": idx, "material": mat.name})
            if mat.name not in seen_mat_names:
                seen_mat_names.add(mat.name)
                touched_materials.append(mat)

    base_color_rgba = _parse_rgba_value(payload.get("baseColor") if "baseColor" in payload else payload.get("color"))
    emission_rgba = _parse_rgba_value(payload.get("emissionColor"))
    tint_texture = _parse_bool_flag(payload.get("tintTexture"), False)

    tex_inputs = {
        "diffuse": str(payload.get("diffusePath") or payload.get("baseColorPath") or payload.get("albedoPath") or "").strip(),
        "roughness": str(payload.get("roughnessPath") or "").strip(),
        "metallic": str(payload.get("metallicPath") or "").strip(),
        "normal": str(payload.get("normalPath") or "").strip(),
        "ao": str(payload.get("aoPath") or "").strip(),
        "emission": str(payload.get("emissionPath") or "").strip(),
    }
    normal_strength = float(payload.get("normalStrength", 1.0))

    try:
        tex_reports = []
        for mat in touched_materials:
            nt, bsdf = _ensure_principled_tree(mat)

            if preset_cfg:
                if base_color_rgba is None and not tex_inputs["diffuse"] and "defaultColor" in preset_cfg:
                    bc_sock = _get_bsdf_input(bsdf, "Base Color")
                    if bc_sock is not None:
                        bc_sock.default_value = preset_cfg["defaultColor"]
                if "roughness" not in payload and "roughness" in preset_cfg:
                    r_sock = _get_bsdf_input(bsdf, "Roughness")
                    if r_sock is not None:
                        r_sock.default_value = float(preset_cfg["roughness"])
                if "metallic" not in payload and "metallic" in preset_cfg:
                    m_sock = _get_bsdf_input(bsdf, "Metallic")
                    if m_sock is not None:
                        m_sock.default_value = float(preset_cfg["metallic"])
                if "ior" not in payload and "ior" in preset_cfg:
                    ior_sock = _get_bsdf_input(bsdf, "IOR")
                    if ior_sock is not None:
                        ior_sock.default_value = float(preset_cfg["ior"])
                if "specular" not in payload and "specular" in preset_cfg:
                    sp_sock = _get_bsdf_input(bsdf, "Specular IOR Level", "Specular")
                    if sp_sock is not None:
                        sp_sock.default_value = float(preset_cfg["specular"])
                if "subsurfaceWeight" not in payload and "subsurfaceWeight" in preset_cfg:
                    ss_sock = _get_bsdf_input(bsdf, "Subsurface Weight", "Subsurface")
                    if ss_sock is not None:
                        ss_sock.default_value = float(preset_cfg["subsurfaceWeight"])
                if "coatWeight" not in payload and "coatWeight" in preset_cfg:
                    cw_sock = _get_bsdf_input(bsdf, "Coat Weight", "Clearcoat")
                    if cw_sock is not None:
                        cw_sock.default_value = float(preset_cfg["coatWeight"])
                if "transmissionWeight" not in payload and "transmissionWeight" in preset_cfg:
                    tr_sock = _get_bsdf_input(bsdf, "Transmission Weight", "Transmission")
                    if tr_sock is not None:
                        tr_sock.default_value = float(preset_cfg["transmissionWeight"])
                if "alpha" not in payload and "opacity" not in payload and "alpha" in preset_cfg:
                    al_sock = _get_bsdf_input(bsdf, "Alpha")
                    if al_sock is not None:
                        al_sock.default_value = float(preset_cfg["alpha"])

            if base_color_rgba is not None:
                bc_sock = _get_bsdf_input(bsdf, "Base Color")
                if bc_sock is not None:
                    if bc_sock.is_linked and not tex_inputs["diffuse"]:
                        if tint_texture:
                            with contextlib.suppress(Exception):
                                mix_tint = nt.nodes.new("ShaderNodeMix")
                                mix_tint.data_type = "RGBA"
                                mix_tint.blend_type = "MULTIPLY"
                                mix_tint.label = "Hub_Color_Tint"
                                mix_tint.location = (-220, 200)
                                prev_sock = bc_sock.links[0].from_socket
                                nt.links.remove(bc_sock.links[0])
                                nt.links.new(prev_sock, mix_tint.inputs[6])
                                mix_tint.inputs[7].default_value = base_color_rgba
                                mix_tint.inputs[0].default_value = 1.0
                                nt.links.new(mix_tint.outputs[2], bc_sock)
                        else:
                            for l in list(bc_sock.links):
                                nt.links.remove(l)
                            bc_sock.default_value = base_color_rgba
                    else:
                        bc_sock.default_value = base_color_rgba

            if "roughness" in payload:
                r_sock = _get_bsdf_input(bsdf, "Roughness")
                if r_sock is not None:
                    r_sock.default_value = max(0.0, min(1.0, float(payload["roughness"])))
            if "metallic" in payload:
                m_sock = _get_bsdf_input(bsdf, "Metallic")
                if m_sock is not None:
                    m_sock.default_value = max(0.0, min(1.0, float(payload["metallic"])))
            if "ior" in payload:
                ior_sock = _get_bsdf_input(bsdf, "IOR")
                if ior_sock is not None:
                    ior_sock.default_value = max(1.0, float(payload["ior"]))
            if "specular" in payload:
                spec_sock = _get_bsdf_input(bsdf, "Specular IOR Level", "Specular")
                if spec_sock is not None:
                    spec_sock.default_value = max(0.0, min(1.0, float(payload["specular"])))
            if "alpha" in payload or "opacity" in payload:
                al_val = float(payload.get("alpha", payload.get("opacity", 1.0)))
                al_sock = _get_bsdf_input(bsdf, "Alpha")
                if al_sock is not None:
                    al_sock.default_value = max(0.0, min(1.0, al_val))
            if "subsurfaceWeight" in payload or "subsurface" in payload:
                ss_val = float(payload.get("subsurfaceWeight", payload.get("subsurface", 0.0)))
                ss_sock = _get_bsdf_input(bsdf, "Subsurface Weight", "Subsurface")
                if ss_sock is not None:
                    ss_sock.default_value = max(0.0, min(1.0, ss_val))
            if "coatWeight" in payload:
                cw_sock = _get_bsdf_input(bsdf, "Coat Weight", "Clearcoat")
                if cw_sock is not None:
                    cw_sock.default_value = max(0.0, min(1.0, float(payload["coatWeight"])))
            if "transmissionWeight" in payload:
                tr_sock = _get_bsdf_input(bsdf, "Transmission Weight", "Transmission")
                if tr_sock is not None:
                    tr_sock.default_value = max(0.0, min(1.0, float(payload["transmissionWeight"])))
            if emission_rgba is not None:
                ec_sock = _get_bsdf_input(bsdf, "Emission Color", "Emission")
                if ec_sock is not None:
                    ec_sock.default_value = emission_rgba
            if "emissionStrength" in payload:
                es_sock = _get_bsdf_input(bsdf, "Emission Strength")
                if es_sock is not None:
                    es_sock.default_value = max(0.0, float(payload["emissionStrength"]))

            for skind in ("diffuse", "roughness", "metallic", "normal", "ao", "emission"):
                if tex_inputs[skind]:
                    tex_rep = _bind_pbr_texture_slot(nt, bsdf, skind, tex_inputs[skind], normal_strength=normal_strength)
                    tex_reports.append({"material": mat.name, **tex_rep})
    except ValueError as ve:
        return {"ok": False, "output": "", "error": str(ve)}

    updated_spec_path = _auto_update_materials_spec_json(payload, touched_materials)
    mat_names = [m.name for m in touched_materials]
    action_label = str(payload.get("action") or "material_texture_swap").strip().lower()
    _mark_command(action_label)
    spec_note = f", обновлен materials_spec.json" if updated_spec_path else ""
    tex_note = f", текстур={len(tex_reports)}" if tex_reports else ""
    preset_note = f", preset={preset_raw}" if preset_raw else ""
    return {
        "ok": True,
        "output": f"Материалы Principled BSDF обновлены ({len(mat_names)}): {', '.join(mat_names)}{preset_note}{tex_note}{spec_note}.",
        "error": "",
        "data": {
            "material": mat_names[0] if len(mat_names) == 1 else mat_names,
            "materials": mat_names,
            "preset": preset_raw or None,
            "assignedSlots": assigned_info,
            "texturesBound": tex_reports,
            "materialsSpecPath": updated_spec_path,
        },
    }


def _classify_qa_layer(obj_name: str) -> str:
    lower = obj_name.lower()
    if any(k in lower for k in ("chair", "sofa", "couch", "bed", "table", "desk", "bench", "stool", "throne", "furniture")):
        return "furniture"
    if any(k in lower for k in ("underwear", "lingerie", "panties", "briefs", "bra", "bikini", "boxer", "thong")):
        return "underwear"
    if any(k in lower for k in ("earring", "necklace", "bracelet", "choker", "glasses", "eyewear", "sunglass", "tiara", "crown", "hairpin", "broach", "pendant", "piercing", "jewelry")):
        return "jewelry"
    if any(k in lower for k in ("shoe", "heel", "boot", "sneaker", "sandal", "pump", "loafer", "slipper", "stiletto", "footwear")):
        return "shoes"
    if any(k in lower for k in ("armor", "cuirass", "pauldron", "cape", "cloak", "trench", "overcoat")):
        return "armor"
    if any(k in lower for k in ("body", "skin", "genesis", "zoi_female", "zoi_male", "character_base")):
        return "body"
    return "clothing"


def _infer_clip_zone(z_val: float, body_min_z: float, body_max_z: float) -> str:
    span = max(body_max_z - body_min_z, 0.05)
    frac = (z_val - body_min_z) / span
    if frac < 0.14:
        return "feet"
    if frac < 0.46:
        return "thigh"
    if frac < 0.60:
        return "pelvis"
    if frac < 0.85:
        return "chest"
    return "head_neck"


def _validate_scene_qa(payload: dict) -> dict:
    scene = bpy.context.scene
    floor_z = float(payload.get("floorZ", 0.0))
    check_bones = bool(payload.get("checkBones", True))
    check_materials = bool(payload.get("checkMaterials", True))
    check_clipping = bool(payload.get("checkClipping", True))
    check_floor = bool(payload.get("checkFloor", True))
    target_name = str(payload.get("target") or "").strip()

    issues = []
    unmapped_bones = []
    nan_items = []
    empty_material_items = []
    clipping_items = []

    visible_meshes = []
    armatures = []
    for obj in scene.objects:
        if target_name and obj.name != target_name and (obj.parent is None or obj.parent.name != target_name):
            # Если указан target, всё равно проверяем его меши/арматуру и связанные объекты сцены при клиппинге
            pass
        mat_bad = False
        for row in obj.matrix_world:
            for val in row:
                if not math.isfinite(float(val)):
                    mat_bad = True
                    break
            if mat_bad:
                break
        if mat_bad:
            nan_items.append(obj.name)
            issues.append({
                "code": "nan_matrix",
                "severity": "error",
                "object": obj.name,
                "zone": "transform",
                "detail": f"Объект '{obj.name}' содержит NaN/Inf в matrix_world.",
            })

        if obj.type == "ARMATURE" and obj.data is not None:
            armatures.append(obj)
        elif obj.type == "MESH" and obj.data is not None and obj.visible_get():
            visible_meshes.append(obj)

    if check_bones:
        primary_arm = armatures[0] if armatures else None
        for arm in armatures:
            bone_names = set(arm.data.bones.keys())
            for bone in arm.data.bones:
                if _SUFFIX_RE.search(bone.name):
                    unmapped_bones.append(f"{arm.name}:{bone.name}")
                    issues.append({
                        "code": "bone_suffix",
                        "severity": "warning",
                        "object": arm.name,
                        "zone": bone.name,
                        "detail": f"У кости '{bone.name}' не снят суффикс .001+.",
                    })
                coords_ok = all(math.isfinite(float(c)) for c in bone.head_local) and all(
                    math.isfinite(float(c)) for c in bone.tail_local
                )
                if not coords_ok:
                    nan_items.append(f"{arm.name}:{bone.name}")
                    issues.append({
                        "code": "nan_bone",
                        "severity": "error",
                        "object": arm.name,
                        "zone": bone.name,
                        "detail": f"Кость '{bone.name}' содержит NaN/Inf координаты.",
                    })

        for mesh_obj in visible_meshes:
            arm_mod = next((m for m in mesh_obj.modifiers if m.type == "ARMATURE" and m.object), None)
            ref_arm = arm_mod.object if arm_mod else (mesh_obj.parent if mesh_obj.parent and mesh_obj.parent.type == "ARMATURE" else primary_arm)
            if ref_arm and ref_arm.data and len(mesh_obj.vertex_groups) > 0:
                valid_bones = set(ref_arm.data.bones.keys())
                for vg in mesh_obj.vertex_groups:
                    if vg.name not in valid_bones:
                        unmapped_bones.append(f"{mesh_obj.name}:{vg.name}")
                        issues.append({
                            "code": "unmapped_bone",
                            "severity": "error",
                            "object": mesh_obj.name,
                            "zone": vg.name,
                            "detail": f"Группа вершин '{vg.name}' не найдена в скелете '{ref_arm.name}'.",
                        })

    if check_materials:
        for mesh_obj in visible_meshes:
            mesh = mesh_obj.data
            if len(mesh.materials) == 0:
                empty_material_items.append(mesh_obj.name)
                issues.append({
                    "code": "no_materials",
                    "severity": "error",
                    "object": mesh_obj.name,
                    "zone": "materials",
                    "detail": f"У меша '{mesh_obj.name}' отсутствуют слоты материалов.",
                })
                continue
            for idx, mat in enumerate(mesh.materials):
                if mat is None:
                    empty_material_items.append(f"{mesh_obj.name}[{idx}]")
                    issues.append({
                        "code": "empty_material_slot",
                        "severity": "error",
                        "object": mesh_obj.name,
                        "zone": f"slot_{idx}",
                        "detail": f"Пустой слот материала [{idx}] у меша '{mesh_obj.name}'.",
                    })
                elif mat.use_nodes and (mat.node_tree is None or len(mat.node_tree.nodes) == 0):
                    empty_material_items.append(f"{mesh_obj.name}:{mat.name}")
                    issues.append({
                        "code": "empty_material_graph",
                        "severity": "warning",
                        "object": mesh_obj.name,
                        "zone": mat.name,
                        "detail": f"Материал '{mat.name}' не содержит узлов шейдера.",
                    })

    min_z = None
    body_min_z = 0.0
    body_max_z = 1.7
    body_found = False

    for mesh_obj in visible_meshes:
        layer = _classify_qa_layer(mesh_obj.name)
        for corner in mesh_obj.bound_box:
            wpt = mesh_obj.matrix_world @ Vector(corner)
            if math.isfinite(wpt.z):
                if min_z is None or wpt.z < min_z:
                    min_z = float(wpt.z)
                if layer == "body":
                    if not body_found:
                        body_min_z = float(wpt.z)
                        body_max_z = float(wpt.z)
                        body_found = True
                    else:
                        body_min_z = min(body_min_z, float(wpt.z))
                        body_max_z = max(body_max_z, float(wpt.z))

    if not body_found and min_z is not None:
        body_min_z = min_z
        body_max_z = min_z + 1.6

    floor_delta = (min_z - floor_z) if min_z is not None else None
    if check_floor and floor_delta is not None:
        if floor_delta > 0.03:
            issues.append({
                "code": "floating_above_floor",
                "severity": "warning",
                "object": visible_meshes[0].name if visible_meshes else "scene",
                "zone": "feet",
                "detail": f"Модель парит над полом Z={floor_z:.3f} (зазор {floor_delta:.3f} м).",
            })
        elif floor_delta < -0.02:
            issues.append({
                "code": "sunk_below_floor",
                "severity": "warning",
                "object": visible_meshes[0].name if visible_meshes else "scene",
                "zone": "feet",
                "detail": f"Модель проваливается ниже пола Z={floor_z:.3f} (глубина {abs(floor_delta):.3f} м).",
            })

    if check_clipping and BVHTree is not None and len(visible_meshes) >= 2:
        depsgraph = bpy.context.evaluated_depsgraph_get()
        bvhs = {}
        layers = {o.name: _classify_qa_layer(o.name) for o in visible_meshes}
        for obj in visible_meshes:
            with contextlib.suppress(Exception):
                bvhs[obj.name] = BVHTree.FromObject(obj, depsgraph)

        checked_pairs = set()
        for a_obj in visible_meshes:
            for b_obj in visible_meshes:
                if a_obj == b_obj:
                    continue
                pair_key = tuple(sorted((a_obj.name, b_obj.name)))
                if pair_key in checked_pairs:
                    continue
                checked_pairs.add(pair_key)

                la = layers[a_obj.name]
                lb = layers[b_obj.name]
                should_check = (
                    (la == "body" and lb in ("clothing", "underwear", "armor", "shoes", "furniture"))
                    or (lb == "body" and la in ("clothing", "underwear", "armor", "shoes", "furniture"))
                    or (la == "underwear" and lb in ("clothing", "armor", "furniture"))
                    or (lb == "underwear" and la in ("clothing", "armor", "furniture"))
                    or (la in ("clothing", "armor", "shoes") and lb == "furniture")
                    or (lb in ("clothing", "armor", "shoes") and la == "furniture")
                )
                if not should_check or a_obj.name not in bvhs or b_obj.name not in bvhs:
                    continue

                overlaps = bvhs[a_obj.name].overlap(bvhs[b_obj.name])
                if len(overlaps) > 0:
                    # Определяем зону по средней высоте пересечённых полигонов первого меша
                    sample_z = []
                    poly_count = len(a_obj.data.polygons)
                    for p_idx, _ in overlaps[:48]:
                        if 0 <= p_idx < poly_count:
                            center_w = a_obj.matrix_world @ a_obj.data.polygons[p_idx].center
                            sample_z.append(float(center_w.z))
                    zone = _infer_clip_zone(sum(sample_z) / len(sample_z), body_min_z, body_max_z) if sample_z else "pelvis"
                    clipping_items.append({
                        "meshA": a_obj.name,
                        "meshB": b_obj.name,
                        "overlapFaces": len(overlaps),
                        "zone": zone,
                    })
                    issues.append({
                        "code": "mesh_clipping",
                        "severity": "warning",
                        "object": f"{a_obj.name} <-> {b_obj.name}",
                        "zone": zone,
                        "detail": f"Пересечение BVHTree между '{a_obj.name}' и '{b_obj.name}' ({len(overlaps)} граней, зона: {zone}).",
                    })

    passed = len(issues) == 0
    summary = (
        f"QA-проверка пройдена без замечаний (мешей={len(visible_meshes)}, unmappedBones=0)."
        if passed
        else f"QA-проверка нашла {len(issues)} замечаний (unmappedBones={len(unmapped_bones)}, emptyMats={len(empty_material_items)}, clipping={len(clipping_items)})."
    )
    _mark_command("validate_scene_qa")
    return {
        "ok": True,
        "output": summary,
        "error": "",
        "data": {
            "passed": passed,
            "issueCount": len(issues),
            "unmappedBones": len(unmapped_bones),
            "nanMatricesCount": len(nan_items),
            "emptyMaterialSlotsCount": len(empty_material_items),
            "clippingPairCount": len(clipping_items),
            "minZ": round(min_z, 4) if min_z is not None else None,
            "floorDelta": round(floor_delta, 4) if floor_delta is not None else None,
            "issues": issues[:60],
        },
    }


def _compute_qa_bounds(target_name: str | None) -> tuple[Vector, float]:
    objs = []
    if target_name:
        obj = bpy.data.objects.get(str(target_name))
        if obj:
            objs.append(obj)
            for child in bpy.data.objects:
                if child.parent == obj:
                    objs.append(child)

    if not objs:
        objs = [
            o
            for o in bpy.context.scene.objects
            if o.type in ("MESH", "ARMATURE") and o.visible_get()
        ]

    min_v = Vector((1e9, 1e9, 1e9))
    max_v = Vector((-1e9, -1e9, -1e9))
    found = False

    for obj in objs:
        with contextlib.suppress(Exception):
            for corner in obj.bound_box:
                world_pt = obj.matrix_world @ Vector(corner)
                min_v.x = min(min_v.x, world_pt.x)
                min_v.y = min(min_v.y, world_pt.y)
                min_v.z = min(min_v.z, world_pt.z)
                max_v.x = max(max_v.x, world_pt.x)
                max_v.y = max(max_v.y, world_pt.y)
                max_v.z = max(max_v.z, world_pt.z)
                found = True

    if not found:
        return Vector((0.0, 0.0, 0.9)), 1.0

    center = (min_v + max_v) * 0.5
    radius = max((max_v - min_v).length * 0.5, 0.25)
    return center, radius


def _render_qa_views(payload: dict) -> dict:
    scene = bpy.context.scene
    output_dir = str(payload.get("outputDir") or os.path.join(tempfile.gettempdir(), "Universal3DHub_QA")).strip()
    os.makedirs(output_dir, exist_ok=True)
    prefix = re.sub(r"[^A-Za-z0-9_\-]+", "_", str(payload.get("prefix") or "qa")).strip("_") or "qa"
    target_name = payload.get("target")

    req_views = payload.get("views")
    if not isinstance(req_views, list) or not req_views:
        req_views = ["front", "side_r", "back", "top_3q"]

    res_raw = payload.get("resolution")
    width, height = 512, 512
    if isinstance(res_raw, (list, tuple)) and len(res_raw) >= 2:
        width = max(256, min(1024, int(res_raw[0])))
        height = max(256, min(1024, int(res_raw[1])))

    center, radius = _compute_qa_bounds(target_name)
    dist = max(radius * 2.45, 0.85)

    view_offsets = {
        "front": Vector((0.0, -dist, 0.0)),
        "side_r": Vector((dist, 0.0, 0.0)),
        "back": Vector((0.0, dist, 0.0)),
        "top_3q": Vector((dist * 0.65, -dist * 0.65, dist * 0.55)),
    }

    render = scene.render
    prev_engine = render.engine
    prev_res_x = render.resolution_x
    prev_res_y = render.resolution_y
    prev_res_pct = render.resolution_percentage
    prev_filepath = render.filepath
    prev_format = render.image_settings.file_format
    prev_camera = scene.camera

    cam_data = bpy.data.cameras.new(name="_Hub_QA_CamData")
    cam_data.lens = 42.0
    cam_data.clip_start = 0.01
    cam_data.clip_end = max(100.0, dist * 20.0)
    cam_obj = bpy.data.objects.new(name="_Hub_QA_Cam", object_data=cam_data)
    scene.collection.objects.link(cam_obj)

    rendered_views = []
    image_paths = []
    try:
        # Предпочитаем Workbench (0.2-0.4 сек на кадр, минимальный расход 8 ГБ VRAM)
        with contextlib.suppress(Exception):
            render.engine = "BLENDER_WORKBENCH"
        if render.engine != "BLENDER_WORKBENCH":
            with contextlib.suppress(Exception):
                render.engine = "BLENDER_EEVEE_NEXT"
        if render.engine not in ("BLENDER_WORKBENCH", "BLENDER_EEVEE_NEXT"):
            with contextlib.suppress(Exception):
                render.engine = "BLENDER_EEVEE"

        render.resolution_x = width
        render.resolution_y = height
        render.resolution_percentage = 100
        render.image_settings.file_format = "PNG"
        scene.camera = cam_obj

        for raw_view in req_views:
            view_key = str(raw_view).strip().lower()
            if view_key not in view_offsets:
                continue
            cam_pos = center + view_offsets[view_key]
            cam_obj.location = cam_pos
            direction = (center - cam_pos).normalized()
            cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()

            out_path = os.path.join(output_dir, f"{prefix}_{view_key}.png").replace("\\", "/")
            render.filepath = out_path
            bpy.ops.render.render(write_still=True)

            rendered_views.append({"view": view_key, "path": out_path})
            image_paths.append(out_path)
    finally:
        render.engine = prev_engine
        render.resolution_x = prev_res_x
        render.resolution_y = prev_res_y
        render.resolution_percentage = prev_res_pct
        render.filepath = prev_filepath
        render.image_settings.file_format = prev_format
        scene.camera = prev_camera
        with contextlib.suppress(Exception):
            bpy.data.objects.remove(cam_obj, do_unlink=True)
        with contextlib.suppress(Exception):
            bpy.data.cameras.remove(cam_data)

    _mark_command("render_qa_views")
    return {
        "ok": True,
        "output": f"Снято {len(rendered_views)} QA-ракурсов ({render.engine}) в {output_dir}.",
        "error": "",
        "data": {
            "outputDir": output_dir.replace("\\", "/"),
            "views": rendered_views,
            "imagePaths": image_paths,
        },
    }


def _execute_in_main_thread(payload: dict) -> dict:
    cmd = str(payload.get("cmd", "ping")).strip().lower()
    if cmd == "ping":
        active_name = bpy.context.active_object.name if bpy.context.active_object else "None"
        return {
            "ok": True,
            "app": "Blender",
            "version": bpy.app.version_string,
            "activeObject": active_name,
            "objectCount": len(bpy.data.objects),
            "output": f"Blender {bpy.app.version_string} готов (активный объект: {active_name}).",
            "error": "",
        }

    if cmd == "inspect_scene":
        return _inspect_scene(payload)

    if cmd == "action":
        return _run_structured_action(payload)

    if cmd != "exec":
        return {"ok": False, "output": "", "error": f"Неизвестная команда: {cmd}"}

    code = str(payload.get("code", ""))
    if not code.strip():
        return {"ok": False, "output": "", "error": "Пустой код скрипта."}

    try:
        bpy.ops.ed.undo_push(message="Universal3DHub AI Command")
    except Exception:
        pass

    stdout_buf = io.StringIO()
    stderr_buf = io.StringIO()
    exec_globals = {
        "__builtins__": __builtins__,
        "bpy": bpy,
        "bmesh": bmesh,
        "Vector": Vector,
        "Matrix": Matrix,
        "Euler": Euler,
        "C": bpy.context,
        "D": bpy.data,
    }

    ok = True
    error_text = ""
    try:
        with contextlib.redirect_stdout(stdout_buf), contextlib.redirect_stderr(stderr_buf):
            exec(compile(code, "<universal3d_hub_ai>", "exec"), exec_globals)
    except Exception:
        ok = False
        error_text = traceback.format_exc()

    _mark_command("exec OK" if ok else "Ошибка exec")

    err_combined = stderr_buf.getvalue()
    if error_text:
        err_combined = f"{err_combined}\n{error_text}".strip()

    return {
        "ok": ok,
        "output": stdout_buf.getvalue().strip(),
        "error": err_combined,
    }


def _timer_poll():
    if not _running:
        return None

    processed = False
    while not _cmd_queue.empty():
        payload, done_event, result_holder = _cmd_queue.get_nowait()
        try:
            result_holder["data"] = _execute_in_main_thread(payload)
        except Exception as exc:
            result_holder["data"] = {"ok": False, "output": "", "error": str(exc)}
        finally:
            done_event.set()
            processed = True

    if processed:
        for window in bpy.context.window_manager.windows:
            for area in window.screen.areas:
                if area.type == "VIEW_3D":
                    area.tag_redraw()

    return 0.08


def _handle_client(conn: socket.socket) -> None:
    try:
        chunks = []
        while True:
            data = conn.recv(65536)
            if not data:
                break
            chunks.append(data)
            if b"\n" in data:
                break

        raw = b"".join(chunks).decode("utf-8", errors="replace").strip()
        if not raw:
            return

        payload = json.loads(raw)
        done_event = threading.Event()
        result_holder: dict = {}
        _cmd_queue.put((payload, done_event, result_holder))

        if not done_event.wait(timeout=120.0):
            resp = {"ok": False, "output": "", "error": "Таймаут выполнения в главном потоке Blender."}
        else:
            resp = result_holder.get("data", {"ok": False, "output": "", "error": "Нет ответа."})

        conn.sendall((json.dumps(resp, ensure_ascii=False) + "\n").encode("utf-8"))
    except Exception as exc:
        with contextlib.suppress(Exception):
            err_json = json.dumps({"ok": False, "output": "", "error": str(exc)}, ensure_ascii=False) + "\n"
            conn.sendall(err_json.encode("utf-8"))
    finally:
        with contextlib.suppress(Exception):
            conn.close()


def _server_loop(port: int) -> None:
    global _server_socket
    try:
        srv = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        srv.bind((HOST, port))
        srv.listen(8)
        srv.settimeout(0.5)
        _server_socket = srv
        _state["connected"] = True

        while _running:
            try:
                conn, _ = srv.accept()
                threading.Thread(target=_handle_client, args=(conn,), daemon=True).start()
            except socket.timeout:
                continue
            except OSError:
                break
    except Exception as exc:
        _state["last_command"] = f"Ошибка сокета: {exc}"
    finally:
        _state["connected"] = False
        if _server_socket is not None:
            with contextlib.suppress(Exception):
                _server_socket.close()
            _server_socket = None


def start_bridge(port: int = DEFAULT_PORT) -> None:
    global _running, _server_thread
    if _running:
        return
    _state["port"] = port
    _running = True
    _server_thread = threading.Thread(target=_server_loop, args=(port,), daemon=True)
    _server_thread.start()
    if not bpy.app.timers.is_registered(_timer_poll):
        bpy.app.timers.register(_timer_poll, first_interval=0.08, persistent=True)


def stop_bridge() -> None:
    global _running, _server_socket
    _running = False
    _state["connected"] = False
    if _server_socket is not None:
        with contextlib.suppress(Exception):
            _server_socket.close()
        _server_socket = None
    if bpy.app.timers.is_registered(_timer_poll):
        bpy.app.timers.unregister(_timer_poll)


class HUB_OT_ToggleBridge(bpy.types.Operator):
    bl_idname = "hub_live.toggle_bridge"
    bl_label = "Вкл / Выкл Live Bridge"
    bl_description = "Запустить или остановить TCP-сервер для связи с Universal 3D Hub"

    def execute(self, context):
        if _running:
            stop_bridge()
            self.report({"INFO"}, "Live Bridge остановлен.")
        else:
            start_bridge(DEFAULT_PORT)
            self.report({"INFO"}, f"Live Bridge запущен на {HOST}:{DEFAULT_PORT}")
        return {"FINISHED"}


class HUB_PT_LivePanel(bpy.types.Panel):
    bl_label = "Universal 3D Hub"
    bl_idname = "HUB_PT_live_panel"
    bl_space_type = "VIEW_3D"
    bl_region_type = "UI"
    bl_category = "3D Hub"

    def draw(self, context):
        layout = self.layout
        box = layout.box()
        status_text = "ПОДКЛЮЧЕНО (Live)" if _state["connected"] else "ОСТАНОВЛЕН"
        box.label(text=f"Статус: {status_text}", icon="LINKED" if _state["connected"] else "UNLINKED")
        box.label(text=f"Порт: {HOST}:{_state['port']}")
        box.label(text=f"Команд выполнено: {_state['commands_count']}")
        box.label(text=f"Последняя: {_state['last_command']} ({_state['last_time']})")

        btn_label = "Остановить Live Bridge" if _running else "Запустить Live Bridge"
        layout.operator("hub_live.toggle_bridge", text=btn_label, icon="PLAY" if not _running else "PAUSE")


CLASSES = (
    HUB_OT_ToggleBridge,
    HUB_PT_LivePanel,
)


def register():
    for cls in CLASSES:
        bpy.utils.register_class(cls)
    if not bpy.app.background:
        start_bridge(DEFAULT_PORT)


def unregister():
    stop_bridge()
    for cls in reversed(CLASSES):
        bpy.utils.unregister_class(cls)


def _parse_headless_args() -> dict:
    argv = sys.argv
    extra = argv[argv.index("--") + 1 :] if "--" in argv else []
    parsed = {
        "command": "",
        "result": "",
        "scene": "",
        "seed_fbx": "",
        "reset_scene": False,
    }
    i = 0
    while i < len(extra):
        tok = extra[i]
        if tok == "--hub-command" and i + 1 < len(extra):
            parsed["command"] = extra[i + 1]
            i += 2
        elif tok == "--hub-result" and i + 1 < len(extra):
            parsed["result"] = extra[i + 1]
            i += 2
        elif tok == "--hub-scene" and i + 1 < len(extra):
            parsed["scene"] = extra[i + 1]
            i += 2
        elif tok == "--hub-seed-fbx" and i + 1 < len(extra):
            parsed["seed_fbx"] = extra[i + 1]
            i += 2
        elif tok == "--hub-reset-scene":
            parsed["reset_scene"] = True
            i += 1
        else:
            i += 1
    return parsed


def _run_headless_cli() -> int:
    args = _parse_headless_args()
    cmd_path = str(args.get("command") or "").strip()
    res_path = str(args.get("result") or "").strip()
    scene_path = str(args.get("scene") or "").strip()
    seed_fbx = str(args.get("seed_fbx") or "").strip()
    reset_scene = bool(args.get("reset_scene"))

    def _write_result(payload_out: dict) -> None:
        if not res_path:
            return
        parent = os.path.dirname(os.path.abspath(res_path))
        if parent:
            os.makedirs(parent, exist_ok=True)
        with open(res_path, "w", encoding="utf-8") as fh:
            json.dump(payload_out, fh, ensure_ascii=False, indent=2)

    try:
        if not cmd_path or not os.path.exists(cmd_path):
            _write_result({"ok": False, "output": "", "error": f"Файл команды не найден: {cmd_path}"})
            return 1

        with open(cmd_path, "r", encoding="utf-8-sig") as fh:
            payload = json.load(fh)

        scene_loaded_from_blend = False
        seeded_from_fbx = False
        if scene_path and os.path.exists(scene_path) and not reset_scene:
            bpy.ops.wm.open_mainfile(filepath=scene_path)
            scene_loaded_from_blend = True
        elif seed_fbx and os.path.exists(seed_fbx):
            cmd_name = str(payload.get("cmd", "")).strip().lower()
            action_name = str(payload.get("action", "")).strip().lower()
            if not (cmd_name == "action" and action_name == "import_fbx"):
                for obj in list(bpy.data.objects):
                    bpy.data.objects.remove(obj, do_unlink=True)
                bpy.ops.import_scene.fbx(
                    filepath=seed_fbx,
                    use_anim=True,
                    automatic_bone_orientation=False,
                )
                seeded_from_fbx = True

        result = _execute_in_main_thread(payload)

        if result.get("ok") and scene_path:
            cmd_name = str(payload.get("cmd", "ping")).strip().lower()
            action_name = str(payload.get("action", "")).strip().lower()
            read_only_actions = {
                "inspect_scene",
                "inspect_scene_spatial",
                "spatial_inspect",
                "inspect_spatial",
                "capture_scene_pose_hierarchy",
                "render_qa_views",
                "validate_scene_qa",
                "list_addons",
            }
            should_save = (
                cmd_name == "exec"
                or (cmd_name == "action" and action_name not in read_only_actions)
                or (seeded_from_fbx and not scene_loaded_from_blend)
            )
            if should_save:
                scene_parent = os.path.dirname(os.path.abspath(scene_path))
                if scene_parent:
                    os.makedirs(scene_parent, exist_ok=True)
                bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(scene_path))

        _write_result(result)
        return 0
    except Exception as exc:
        _write_result(
            {
                "ok": False,
                "output": "",
                "error": f"Headless Blender ошибка: {exc}",
            }
        )
        return 1


if __name__ == "__main__":
    if "--hub-command" in sys.argv:
        sys.exit(_run_headless_cli())
    if not bpy.app.background:
        register()
```



## Контракт ответа (обязателен)

## 5. Формат ответа Gemini

Ровно четыре блока, в таком порядке. Без преамбул и извинений.

````markdown
## ПЛАН
1–5 пунктов: что и зачем.

## ПАТЧ
```diff
--- a/путь/файл.cs
+++ b/путь/файл.cs
@@ ...
```
Новый файл целиком — блоком ```file path=путь/файл.cs

## ПРОВЕРКА
Команды и критерии, по которым видно, что готово.

## РИСКИ
Что может сломаться и куда смотреть глазами.
````

Правила:
- **Один патч — одна задача.** Не «заодно поправил ещё пять файлов».
- **Не выдумывать API.** Ссылаться только на то, что есть в `context.md`.
- **Unified diff обязателен**; при сомнении — полный файл в блоке `file`.
- Если данных не хватает — блок `## ПЛАН` с одним пунктом «нужен файл X» и пустой `## ПАТЧ`.