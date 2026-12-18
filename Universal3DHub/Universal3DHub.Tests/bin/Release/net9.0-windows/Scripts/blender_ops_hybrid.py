"""
Сборщик гибридных существ для Blender 4.2–5.2 в Universal 3D Hub (T-019b).

Реализует детерминированную операцию `assemble_hybrid_creature` для 4 фэнтези-архетипов
(`centaur`, `fairy_winged`, `harpy`, `naga_lamia`) по контракту `Docs/hybrid_creature_profiles.json`:
  1. Обрезка верхнего и нижнего/присоединяемого мешей с защитой вершин лица и Shape Keys.
  2. Выравнивание масштаба, совмещение стыковочных колец и сшивка (`bridge_edge_loops` + fallback-мост в bmesh)
     с полосовым сглаживанием шва без деформации лица.
  3. Объединение арматур (`join_armatures`), удаление отрезанных костей с сохранением иерархии,
     привязка цепей (`wing_l_1..4`, `wing_r_1..4`, `bird_thigh_*`, `tail_01..12`) к `pelvis`/`spine_03`
     и перенос/смешивание весов на зоне шва (`KDTree` + `limitWeights`).
  4. Автокоррекция высоты до пола `Z=0` и автозапуск `validate_scene_qa` / `render_qa_views`.
"""

from __future__ import annotations

import contextlib
import json
import math
import os
import re

import bmesh
import bpy
from mathutils import Vector
from mathutils.kdtree import KDTree

_SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
_SUFFIX_RE = re.compile(r"\.\d{3,}$")

_FACE_PROTECTED_TOKENS = (
    "head",
    "face",
    "jaw",
    "chin",
    "eye",
    "eyelash",
    "eyebrow",
    "brow",
    "lid",
    "lip",
    "mouth",
    "tongue",
    "teeth",
    "tooth",
    "nose",
    "nostril",
    "cheek",
    "ear",
    "neck_02",
    "neckupper",
)

_ARCHETYPE_ALIASES = {
    "centaur": "centaur",
    "кентавр": "centaur",
    "horsehybrid": "centaur",
    "fairywinged": "fairy_winged",
    "fairy": "fairy_winged",
    "winged": "fairy_winged",
    "фея": "fairy_winged",
    "крылья": "fairy_winged",
    "эльфкрылья": "fairy_winged",
    "harpy": "harpy",
    "гарпия": "harpy",
    "birdhybrid": "harpy",
    "сирин": "harpy",
    "nagalamia": "naga_lamia",
    "naga": "naga_lamia",
    "lamia": "naga_lamia",
    "нага": "naga_lamia",
    "ламия": "naga_lamia",
    "змея": "naga_lamia",
    "snakehybrid": "naga_lamia",
}

_BUILTIN_PROFILES = {
    "centaur": {
        "archetype": "centaur",
        "upperCut": {
            "sourceRole": "human_upper",
            "keepBones": ["head", "neck_01", "neck_02", "clavicle_l", "clavicle_r", "upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r", "hand_l", "hand_r", "spine_01", "spine_02", "spine_03", "spine_04", "spine_05", "abdomenLower", "abdomenUpper", "chestLower", "chestUpper"],
            "discardBones": ["thigh_l", "thigh_r", "calf_l", "calf_r", "foot_l", "foot_r", "ball_l", "ball_r", "lThighBend", "rThighBend", "lShin", "rShin", "lFoot", "rFoot", "lToe", "rToe"],
            "cutPlane": "waist_below_spine_01",
            "defaultCutZRatio": 0.54,
            "keepAboveCut": True,
        },
        "lowerCut": {
            "sourceRole": "equine_body",
            "keepBones": ["horse_pelvis", "horse_spine_01", "horse_spine_02", "horse_chest", "horse_leg_fl_1", "horse_leg_fl_2", "horse_leg_fr_1", "horse_leg_fr_2", "horse_leg_bl_1", "horse_leg_bl_2", "horse_leg_br_1", "horse_leg_br_2", "tail_01", "tail_02", "tail_03"],
            "discardBones": ["horse_neck", "horse_neck_01", "horse_neck_02", "horse_head", "horse_jaw", "horse_ear_l", "horse_ear_r"],
            "cutPlane": "withers_front_chest",
            "defaultCutZRatio": 0.72,
            "keepAboveCut": False,
        },
        "seam": {
            "method": "bridge_edge_loops",
            "smoothIterations": 6,
            "smoothBandWidthMeters": 0.06,
            "autoScaleToMatchRing": True,
            "preserveFaceVertices": True,
            "preserveShapeKeys": True,
        },
        "rigJoin": {
            "primaryAttachBone": "pelvis",
            "dazAttachBone": "abdomenLower",
            "secondaryAttachBone": "horse_chest",
            "transferWeightsAtSeam": True,
            "weightTransferRadiusMeters": 0.08,
            "limitWeights": 4,
            "boneChains": {
                "equineSpine": ["horse_pelvis", "horse_spine_01", "horse_spine_02", "horse_chest"],
                "equineLegs": ["horse_leg_fl_1", "horse_leg_fr_1", "horse_leg_bl_1", "horse_leg_br_1"],
                "tail": ["tail_01", "tail_02", "tail_03", "tail_04"],
            },
        },
        "floorAlignment": {"alignToFloorZ": True, "floorZ": 0.0, "autoAdjustLegHeightToFloor": False},
    },
    "fairy_winged": {
        "archetype": "fairy_winged",
        "upperCut": {
            "sourceRole": "human_full",
            "keepBones": ["pelvis", "hip", "spine_01", "spine_02", "spine_03", "spine_04", "spine_05", "clavicle_l", "clavicle_r", "neck_01", "head", "thigh_l", "thigh_r", "calf_l", "calf_r", "foot_l", "foot_r"],
            "discardBones": [],
            "cutPlane": "none_full_body",
            "defaultCutZRatio": 0.0,
            "keepAboveCut": True,
        },
        "lowerCut": {
            "sourceRole": "wings_pair",
            "keepBones": ["wing_l_1", "wing_l_2", "wing_l_3", "wing_l_4", "wing_r_1", "wing_r_2", "wing_r_3", "wing_r_4"],
            "discardBones": [],
            "cutPlane": "wing_root_scapula",
            "defaultCutZRatio": 0.0,
            "keepAboveCut": True,
        },
        "seam": {
            "method": "attach_and_blend",
            "smoothIterations": 3,
            "smoothBandWidthMeters": 0.035,
            "autoScaleToMatchRing": False,
            "preserveFaceVertices": True,
            "preserveShapeKeys": True,
        },
        "rigJoin": {
            "primaryAttachBone": "spine_03",
            "dazAttachBone": "chestUpper",
            "secondaryAttachBone": "spine_04",
            "transferWeightsAtSeam": True,
            "weightTransferRadiusMeters": 0.045,
            "limitWeights": 4,
            "boneChains": {
                "wingLeft": ["wing_l_1", "wing_l_2", "wing_l_3", "wing_l_4"],
                "wingRight": ["wing_r_1", "wing_r_2", "wing_r_3", "wing_r_4"],
            },
        },
        "floorAlignment": {"alignToFloorZ": True, "floorZ": 0.0, "autoAdjustLegHeightToFloor": False},
    },
    "harpy": {
        "archetype": "harpy",
        "upperCut": {
            "sourceRole": "human_torso_and_face",
            "keepBones": ["head", "neck_01", "neck_02", "spine_01", "spine_02", "spine_03", "spine_04", "spine_05", "clavicle_l", "clavicle_r", "pelvis", "hip"],
            "discardBones": ["thigh_l", "thigh_r", "calf_l", "calf_r", "foot_l", "foot_r", "ball_l", "ball_r", "lThighBend", "rThighBend", "lShin", "rShin", "lFoot", "rFoot", "upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r", "hand_l", "hand_r", "lShldrBend", "rShldrBend", "lForearmBend", "rForearmBend", "lHand", "rHand"],
            "cutPlane": "pelvis_hip_thigh_socket",
            "defaultCutZRatio": 0.46,
            "keepAboveCut": True,
        },
        "lowerCut": {
            "sourceRole": "avian_wings_and_talons",
            "keepBones": ["wing_l_1", "wing_l_2", "wing_l_3", "wing_l_4", "wing_r_1", "wing_r_2", "wing_r_3", "wing_r_4", "bird_thigh_l", "bird_shin_l", "bird_tarsus_l", "bird_talon_l_1", "bird_thigh_r", "bird_shin_r", "bird_tarsus_r", "bird_talon_r_1"],
            "discardBones": ["bird_head", "bird_beak", "bird_body_torso"],
            "cutPlane": "thigh_knee_socket_and_shoulder",
            "defaultCutZRatio": 0.50,
            "keepAboveCut": False,
        },
        "seam": {
            "method": "bridge_edge_loops",
            "smoothIterations": 5,
            "smoothBandWidthMeters": 0.045,
            "autoScaleToMatchRing": True,
            "preserveFaceVertices": True,
            "preserveShapeKeys": True,
        },
        "rigJoin": {
            "primaryAttachBone": "pelvis",
            "dazAttachBone": "pelvis",
            "secondaryAttachBone": "spine_03",
            "transferWeightsAtSeam": True,
            "weightTransferRadiusMeters": 0.06,
            "limitWeights": 4,
            "boneChains": {
                "wingLeft": ["wing_l_1", "wing_l_2", "wing_l_3", "wing_l_4"],
                "wingRight": ["wing_r_1", "wing_r_2", "wing_r_3", "wing_r_4"],
                "talonLegLeft": ["bird_thigh_l", "bird_shin_l", "bird_tarsus_l", "bird_talon_l_1"],
                "talonLegRight": ["bird_thigh_r", "bird_shin_r", "bird_tarsus_r", "bird_talon_r_1"],
            },
        },
        "floorAlignment": {"alignToFloorZ": True, "floorZ": 0.0, "autoAdjustLegHeightToFloor": True},
    },
    "naga_lamia": {
        "archetype": "naga_lamia",
        "upperCut": {
            "sourceRole": "human_torso_and_hips",
            "keepBones": ["head", "neck_01", "neck_02", "clavicle_l", "clavicle_r", "upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r", "hand_l", "hand_r", "spine_01", "spine_02", "spine_03", "spine_04", "spine_05", "pelvis", "hip", "abdomenLower", "abdomenUpper", "chestLower", "chestUpper"],
            "discardBones": ["thigh_l", "thigh_r", "calf_l", "calf_r", "foot_l", "foot_r", "ball_l", "ball_r", "lThighBend", "rThighBend", "lShin", "rShin", "lFoot", "rFoot", "lToe", "rToe"],
            "cutPlane": "pelvis_hip_cut",
            "defaultCutZRatio": 0.48,
            "keepAboveCut": True,
        },
        "lowerCut": {
            "sourceRole": "serpent_tail_body",
            "keepBones": ["tail_01", "tail_02", "tail_03", "tail_04", "tail_05", "tail_06", "tail_07", "tail_08", "tail_09", "tail_10", "tail_11", "tail_12"],
            "discardBones": ["snake_head", "snake_jaw", "snake_neck_hood"],
            "cutPlane": "serpent_anterior_collar",
            "defaultCutZRatio": 0.85,
            "keepAboveCut": False,
        },
        "seam": {
            "method": "bridge_edge_loops",
            "smoothIterations": 6,
            "smoothBandWidthMeters": 0.055,
            "autoScaleToMatchRing": True,
            "preserveFaceVertices": True,
            "preserveShapeKeys": True,
        },
        "rigJoin": {
            "primaryAttachBone": "pelvis",
            "dazAttachBone": "pelvis",
            "secondaryAttachBone": "spine_01",
            "transferWeightsAtSeam": True,
            "weightTransferRadiusMeters": 0.075,
            "limitWeights": 4,
            "boneChains": {
                "serpentTail": ["tail_01", "tail_02", "tail_03", "tail_04", "tail_05", "tail_06", "tail_07", "tail_08", "tail_09", "tail_10", "tail_11", "tail_12"],
            },
        },
        "floorAlignment": {"alignToFloorZ": True, "floorZ": 0.0, "autoAdjustLegHeightToFloor": True},
    },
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


def _normalize_token(raw: str | None) -> str:
    if not raw:
        return ""
    return "".join(ch for ch in str(raw).lower() if ch not in ("_", "-") and not ch.isspace())


def _ensure_object_mode() -> None:
    with contextlib.suppress(Exception):
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")


def _load_profiles_catalog(explicit_path: str | None = None) -> dict:
    candidates = []
    if explicit_path:
        candidates.append(str(explicit_path))
    candidates.append(os.path.join(os.path.dirname(_SCRIPT_DIR), "Docs", "hybrid_creature_profiles.json"))
    candidates.append(os.path.join(_SCRIPT_DIR, "Docs", "hybrid_creature_profiles.json"))

    for path in candidates:
        if path and os.path.exists(path):
            with contextlib.suppress(Exception):
                with open(path, "r", encoding="utf-8-sig") as fh:
                    data = json.load(fh)
                if isinstance(data, dict) and isinstance(data.get("profiles"), dict):
                    return data["profiles"]
    return _BUILTIN_PROFILES


def _resolve_hybrid_profile(payload: dict) -> tuple[dict | None, str | None]:
    raw_arch = (
        payload.get("archetype")
        or payload.get("species")
        or payload.get("hybridType")
        or payload.get("targetSpecies")
        or ""
    )
    tok = _normalize_token(str(raw_arch))
    archetype_id = _ARCHETYPE_ALIASES.get(tok)
    if not archetype_id:
        return None, (
            f"Неизвестный или отсутствующий архетип гибрида '{raw_arch}'. "
            "Поддерживаются: centaur, fairy_winged, harpy, naga_lamia."
        )

    profiles = _load_profiles_catalog(payload.get("profilesPath"))
    base_spec = dict(profiles.get(archetype_id) or _BUILTIN_PROFILES[archetype_id])

    merged = {
        "archetype": archetype_id,
        "upperCut": dict(base_spec.get("upperCut") or {}),
        "lowerCut": dict(base_spec.get("lowerCut") or {}),
        "seam": dict(base_spec.get("seam") or {}),
        "rigJoin": dict(base_spec.get("rigJoin") or {}),
        "floorAlignment": dict(base_spec.get("floorAlignment") or {}),
    }

    for section in ("upperCut", "lowerCut", "seam", "rigJoin", "floorAlignment"):
        override = payload.get(section)
        if isinstance(override, dict):
            merged[section].update(override)

    if payload.get("seamMethod"):
        merged["seam"]["method"] = str(payload["seamMethod"]).strip()
    if "preserveShapeKeys" in payload:
        merged["seam"]["preserveShapeKeys"] = _as_bool(payload.get("preserveShapeKeys"), True)
    if "preserveFaceVertices" in payload:
        merged["seam"]["preserveFaceVertices"] = _as_bool(payload.get("preserveFaceVertices"), True)
    if "floorZ" in payload and payload.get("floorZ") is not None:
        merged["floorAlignment"]["floorZ"] = float(payload["floorZ"])

    if not _as_bool(merged["seam"].get("preserveFaceVertices"), True) or not _as_bool(merged["seam"].get("preserveShapeKeys"), True):
        return None, "В assemble_hybrid_creature запрещено отключать защиту вершин лица и Shape Keys (preserveFaceVertices/preserveShapeKeys = true)."

    return merged, None


def _get_armature_for_mesh(mesh_obj):
    if mesh_obj is None:
        return None
    for mod in mesh_obj.modifiers:
        if mod.type == "ARMATURE" and mod.object is not None and mod.object.type == "ARMATURE":
            return mod.object
    if mesh_obj.parent is not None and mesh_obj.parent.type == "ARMATURE":
        return mesh_obj.parent
    return None


def _primary_mesh_for_armature(arm_obj):
    meshes = [
        o
        for o in bpy.context.scene.objects
        if o.type == "MESH"
        and o.data is not None
        and (o.parent == arm_obj or any(m.type == "ARMATURE" and m.object == arm_obj for m in o.modifiers))
    ]
    if not meshes:
        return None
    meshes.sort(key=lambda o: len(o.data.vertices), reverse=True)
    return meshes[0]


def _resolve_mesh_by_name(raw_name: str | None):
    if not raw_name:
        return None
    name = str(raw_name).strip()
    obj = bpy.data.objects.get(name)
    if obj is None:
        low = name.lower()
        obj = next((o for o in bpy.context.scene.objects if o.name.lower() == low), None)
    if obj is None:
        low = name.lower()
        obj = next((o for o in bpy.context.scene.objects if low in o.name.lower() and o.type == "MESH"), None)
    if obj is None:
        return None
    if obj.type == "ARMATURE":
        return _primary_mesh_for_armature(obj)
    if obj.type == "MESH":
        return obj
    return None


def _score_mesh_as_human(mesh_obj) -> int:
    name_l = mesh_obj.name.lower()
    score = 0
    for kw in ("human", "genesis", "g8", "g9", "g3", "zoi", "body", "torso", "woman", "man"):
        if kw in name_l:
            score += 4
    for kw in ("horse", "equine", "snake", "serpent", "naga", "wing", "harpy", "bird", "talon"):
        if kw in name_l:
            score -= 6
    vg_names = {vg.name.lower() for vg in mesh_obj.vertex_groups}
    if any(b in vg_names for b in ("head", "spine_03", "pelvis", "hip")):
        score += 3
    if mesh_obj.data.shape_keys and len(mesh_obj.data.shape_keys.key_blocks) > 0:
        score += 3
    return score


def _score_mesh_as_lower(mesh_obj, archetype: str) -> int:
    name_l = mesh_obj.name.lower()
    vg_names = {vg.name.lower() for vg in mesh_obj.vertex_groups}
    score = 0
    tokens_by_arch = {
        "centaur": ("horse", "equine", "steed", "centaur", "mount", "horse_pelvis", "horse_chest"),
        "fairy_winged": ("wing", "fairy", "feather", "butterfly", "wing_l_1", "wing_r_1"),
        "harpy": ("harpy", "bird", "avian", "talon", "wing", "claw", "bird_thigh_l", "wing_l_1"),
        "naga_lamia": ("snake", "serpent", "naga", "lamia", "tail", "tail_01", "tail_04"),
    }
    for kw in tokens_by_arch.get(archetype, ()):
        if kw in name_l or kw in vg_names:
            score += 5
    return score


def _find_participants(payload: dict, archetype: str) -> tuple[object | None, list[object], str | None]:
    scene_meshes = [o for o in bpy.context.scene.objects if o.type == "MESH" and o.data is not None]
    if len(scene_meshes) < 2 and not (payload.get("upperObject") and payload.get("lowerObject")):
        return None, [], "В сцене Blender должно быть минимум два меша (верхняя модель человека и нижняя/присоединяемая часть гибрида)."

    upper_name = payload.get("upperObject") or payload.get("target")
    lower_name = payload.get("lowerObject")

    upper_mesh = _resolve_mesh_by_name(upper_name) if upper_name else None
    lower_meshes = []
    if lower_name:
        if isinstance(lower_name, (list, tuple)):
            for ln in lower_name:
                m = _resolve_mesh_by_name(ln)
                if m is not None and m not in lower_meshes:
                    lower_meshes.append(m)
        else:
            m = _resolve_mesh_by_name(str(lower_name))
            if m is not None:
                lower_meshes.append(m)

    extra_lowers = payload.get("lowerObjects")
    if isinstance(extra_lowers, (list, tuple)):
        for ln in extra_lowers:
            m = _resolve_mesh_by_name(ln)
            if m is not None and m not in lower_meshes:
                lower_meshes.append(m)

    if upper_mesh is None:
        candidates = [m for m in scene_meshes if m not in lower_meshes]
        candidates.sort(key=lambda m: (_score_mesh_as_human(m), len(m.data.vertices)), reverse=True)
        upper_mesh = candidates[0] if candidates else None

    if not lower_meshes:
        candidates = [m for m in scene_meshes if m != upper_mesh]
        candidates.sort(key=lambda m: (_score_mesh_as_lower(m, archetype), -_score_mesh_as_human(m), len(m.data.vertices)), reverse=True)
        if candidates:
            # Для крыльев или гарпии допускаем два меша (крылья + лапы) при совпадении ключевых слов
            if archetype in ("fairy_winged", "harpy"):
                scored = [c for c in candidates if _score_mesh_as_lower(c, archetype) > 0]
                lower_meshes = scored if scored else [candidates[0]]
            else:
                lower_meshes = [candidates[0]]

    if upper_mesh is None or not lower_meshes:
        return None, [], f"Не найдены оба исходных меша для сборки '{archetype}' (укажите upperObject и lowerObject)."

    if upper_mesh in lower_meshes:
        lower_meshes = [m for m in lower_meshes if m != upper_mesh]
    if not lower_meshes:
        return None, [], "upperObject и lowerObject указывают на один и тот же объект."

    return upper_mesh, lower_meshes, None


def _mesh_world_z_bounds(mesh_obj) -> tuple[float, float]:
    mw = mesh_obj.matrix_world
    zs = [(mw @ v.co).z for v in mesh_obj.data.vertices]
    if not zs:
        return 0.0, 1.0
    return min(zs), max(zs)


def _collect_face_protected_vertex_indices(mesh_obj, upper_max_z: float, upper_min_z: float) -> set[int]:
    protected = set()
    face_vg_indices = set()
    for vg in mesh_obj.vertex_groups:
        vg_l = _SUFFIX_RE.sub("", vg.name).lower()
        if any(tok in vg_l for tok in _FACE_PROTECTED_TOKENS):
            face_vg_indices.add(vg.index)

    mw = mesh_obj.matrix_world
    head_cutoff_z = upper_min_z + (upper_max_z - upper_min_z) * 0.80
    for vert in mesh_obj.data.vertices:
        if any(g.group in face_vg_indices and g.weight > 0.05 for g in vert.groups):
            protected.add(vert.index)
            continue
        if (mw @ vert.co).z >= head_cutoff_z:
            protected.add(vert.index)
    return protected


def _compute_cut_z_world(mesh_obj, cut_cfg: dict, override_cut_z: float | None) -> float | None:
    if cut_cfg.get("cutPlane") == "none_full_body" or cut_cfg.get("cutPlane") == "wing_root_scapula":
        return None
    if override_cut_z is not None:
        return float(override_cut_z)

    min_z, max_z = _mesh_world_z_bounds(mesh_obj)
    height = max(max_z - min_z, 1e-4)

    discard_set = {_SUFFIX_RE.sub("", str(b)).lower() for b in cut_cfg.get("discardBones", [])}
    discard_vg_idx = {
        vg.index
        for vg in mesh_obj.vertex_groups
        if _SUFFIX_RE.sub("", vg.name).lower() in discard_set
    }
    if discard_vg_idx and len(mesh_obj.data.vertices) > 0:
        mw = mesh_obj.matrix_world
        discard_zs = []
        for vert in mesh_obj.data.vertices:
            dw = sum(g.weight for g in vert.groups if g.group in discard_vg_idx)
            kw = sum(g.weight for g in vert.groups if g.group not in discard_vg_idx)
            if dw > kw and dw > 0.25:
                discard_zs.append((mw @ vert.co).z)
        if discard_zs:
            keep_above = _as_bool(cut_cfg.get("keepAboveCut"), True)
            return max(discard_zs) if keep_above else min(discard_zs)

    ratio = float(cut_cfg.get("defaultCutZRatio", 0.5))
    return min_z + height * max(0.05, min(0.95, ratio))


def _cut_mesh_preserving_shapekeys(
    mesh_obj,
    cut_cfg: dict,
    protected_indices: set[int] | None = None,
    override_cut_z: float | None = None,
    exclude_arms_for_harpy: bool = False,
) -> tuple[int, float | None]:
    cut_plane = str(cut_cfg.get("cutPlane") or "")
    if cut_plane in ("none_full_body", "wing_root_scapula") and not cut_cfg.get("discardBones"):
        return 0, None

    discard_set = {_SUFFIX_RE.sub("", str(b)).lower() for b in cut_cfg.get("discardBones", [])}
    discard_vg_idx = {
        vg.index
        for vg in mesh_obj.vertex_groups
        if _SUFFIX_RE.sub("", vg.name).lower() in discard_set
    }
    cut_z = _compute_cut_z_world(mesh_obj, cut_cfg, override_cut_z)
    keep_above = _as_bool(cut_cfg.get("keepAboveCut"), True)
    prot = protected_indices or set()

    # Индексы костей рук (актуально для гарпии при наличии вертексных весов)
    arm_vg_idx = set()
    if exclude_arms_for_harpy:
        arm_tokens = ("upperarm", "lowerarm", "hand", "shldrbend", "forearmbend")
        arm_vg_idx = {
            vg.index
            for vg in mesh_obj.vertex_groups
            if any(tok in _SUFFIX_RE.sub("", vg.name).lower() for tok in arm_tokens)
        }

    mw = mesh_obj.matrix_world
    verts_to_delete_indices = set()
    for vert in mesh_obj.data.vertices:
        if vert.index in prot:
            continue
        if arm_vg_idx:
            aw = sum(g.weight for g in vert.groups if g.group in arm_vg_idx)
            if aw > 0.45:
                verts_to_delete_indices.add(vert.index)
                continue
        if discard_vg_idx:
            dw = sum(g.weight for g in vert.groups if g.group in discard_vg_idx)
            if dw > 0.5:
                verts_to_delete_indices.add(vert.index)
                continue
        if cut_z is not None:
            wz = (mw @ vert.co).z
            if keep_above and wz < cut_z - 1e-4:
                verts_to_delete_indices.add(vert.index)
            elif (not keep_above) and wz > cut_z + 1e-4:
                verts_to_delete_indices.add(vert.index)

    if not verts_to_delete_indices or len(verts_to_delete_indices) >= len(mesh_obj.data.vertices):
        return 0, cut_z

    _ensure_object_mode()
    bpy.ops.object.select_all(action="DESELECT")
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_obj
    bpy.ops.object.mode_set(mode="EDIT")
    try:
        bm = bmesh.from_edit_mesh(mesh_obj.data)
        bm.verts.ensure_lookup_table()
        del_verts = [v for v in bm.verts if v.index in verts_to_delete_indices]
        deleted_count = len(del_verts)
        if del_verts:
            bmesh.ops.delete(bm, geom=del_verts, context="VERTS")
            bmesh.update_edit_mesh(mesh_obj.data)
    finally:
        bpy.ops.object.mode_set(mode="OBJECT")

    return deleted_count, cut_z


def _get_open_boundary_world_pts(mesh_obj, prefer_top: bool) -> list[Vector]:
    _ensure_object_mode()
    bm = bmesh.new()
    try:
        bm.from_mesh(mesh_obj.data)
        bm.verts.ensure_lookup_table()
        bm.edges.ensure_lookup_table()
        mw = mesh_obj.matrix_world
        boundary = [mw @ v.co for v in bm.verts if v.is_boundary]
        if boundary:
            return boundary
        pts = [mw @ v.co for v in bm.verts]
        if not pts:
            return []
        pts.sort(key=lambda p: p.z, reverse=prefer_top)
        return pts[: max(4, min(24, len(pts) // 4))]
    finally:
        bm.free()


def _ring_stats(pts: list[Vector]) -> tuple[Vector, float]:
    if not pts:
        return Vector((0.0, 0.0, 0.0)), 0.1
    center = sum(pts, Vector((0.0, 0.0, 0.0))) / float(len(pts))
    radii = [math.hypot(p.x - center.x, p.y - center.y) for p in pts]
    avg_r = sum(radii) / float(len(radii))
    return center, max(avg_r, 0.02)


def _align_lower_mesh_to_upper(
    upper_mesh,
    lower_mesh,
    spec: dict,
    archetype: str,
) -> dict:
    seam_cfg = spec.get("seam") or {}
    floor_cfg = spec.get("floorAlignment") or {}
    seam_method = str(seam_cfg.get("method") or "bridge_edge_loops")

    upper_min_z, upper_max_z = _mesh_world_z_bounds(upper_mesh)
    lower_min_z, lower_max_z = _mesh_world_z_bounds(lower_mesh)

    if seam_method == "attach_and_blend":
        # Крылья крепятся к верхней части спины (уровень ~74% высоты человека, чуть сзади по +Y)
        upper_center_xy = _ring_stats([upper_mesh.matrix_world @ v.co for v in upper_mesh.data.vertices])[0]
        target_pos = Vector((upper_center_xy.x, upper_center_xy.y + 0.08, upper_min_z + (upper_max_z - upper_min_z) * 0.74))
        low_center = _ring_stats([lower_mesh.matrix_world @ v.co for v in lower_mesh.data.vertices])[0]
        delta = target_pos - low_center
        lower_mesh.location += delta
        return {"scaledFactor": 1.0, "alignedToSeam": True, "mode": "attach_and_blend"}

    upper_ring = _get_open_boundary_world_pts(upper_mesh, prefer_top=False)
    lower_ring = _get_open_boundary_world_pts(lower_mesh, prefer_top=True)
    up_center, up_r = _ring_stats(upper_ring)
    low_center, low_r = _ring_stats(lower_ring)

    scale_factor = 1.0
    if _as_bool(seam_cfg.get("autoScaleToMatchRing"), True) and low_r > 1e-4:
        ratio = up_r / low_r
        scale_factor = max(0.45, min(2.25, ratio))
        if abs(scale_factor - 1.0) > 0.03:
            lower_mesh.scale = (
                lower_mesh.scale.x * scale_factor,
                lower_mesh.scale.y * scale_factor,
                lower_mesh.scale.z * scale_factor,
            )
            bpy.context.view_layer.update()
            lower_ring = _get_open_boundary_world_pts(lower_mesh, prefer_top=True)
            low_center, _ = _ring_stats(lower_ring)

    lower_mesh.location += (up_center - low_center)
    bpy.context.view_layer.update()

    # Для гарпии и наги при необходимости корректируем вертикальный масштаб нижней части до floorZ
    if _as_bool(floor_cfg.get("autoAdjustLegHeightToFloor"), False):
        target_floor_z = float(floor_cfg.get("floorZ", 0.0))
        new_low_min_z, _ = _mesh_world_z_bounds(lower_mesh)
        span_below_seam = max(up_center.z - new_low_min_z, 1e-4)
        desired_span = max(up_center.z - target_floor_z, 0.05)
        if span_below_seam > 0.02 and abs(desired_span - span_below_seam) > 0.03:
            z_ratio = max(0.60, min(1.50, desired_span / span_below_seam))
            lower_mesh.scale = (lower_mesh.scale.x, lower_mesh.scale.y, lower_mesh.scale.z * z_ratio)
            bpy.context.view_layer.update()
            lower_ring = _get_open_boundary_world_pts(lower_mesh, prefer_top=True)
            low_center, _ = _ring_stats(lower_ring)
            lower_mesh.location += (up_center - low_center)
            bpy.context.view_layer.update()

    return {"scaledFactor": round(scale_factor, 4), "alignedToSeam": True, "mode": seam_method, "seamCenter": [round(up_center.x, 4), round(up_center.y, 4), round(up_center.z, 4)]}


def _find_closest_boundary_loop(bm, seed_center: Vector, max_radius: float) -> list:
    boundary_verts = [v for v in bm.verts if v.is_boundary]
    if not boundary_verts:
        return []
    in_band = [v for v in boundary_verts if (v.co - seed_center).length <= max_radius]
    return in_band if len(in_band) >= 3 else boundary_verts


def _bridge_and_smooth_joined_seam(
    joined_mesh,
    seam_center_world: Vector,
    protected_face_coords: list[Vector],
    spec: dict,
) -> dict:
    seam_cfg = spec.get("seam") or {}
    method = str(seam_cfg.get("method") or "bridge_edge_loops")
    smooth_iters = max(0, min(16, int(seam_cfg.get("smoothIterations", 4))))
    band_width = max(0.01, float(seam_cfg.get("smoothBandWidthMeters", 0.05)))
    mw_inv = joined_mesh.matrix_world.inverted()
    mw = joined_mesh.matrix_world
    seam_center_local = mw_inv @ seam_center_world

    bridged_faces = 0
    smoothed_verts = 0

    if method == "attach_and_blend":
        return {"method": method, "bridgedFaces": 0, "smoothedVertices": 0}

    # Защищённые вершины лица (по координатам, чтобы не зависеть от перенумерации индексов после join)
    prot_tree = None
    if protected_face_coords:
        prot_tree = KDTree(len(protected_face_coords))
        for idx, pco in enumerate(protected_face_coords):
            prot_tree.insert(pco, idx)
        prot_tree.balance()

    def _is_face_protected(world_pt: Vector) -> bool:
        if prot_tree is None:
            return False
        _, _, dist = prot_tree.find(world_pt)
        return dist < 0.004

    _ensure_object_mode()
    bpy.ops.object.select_all(action="DESELECT")
    joined_mesh.select_set(True)
    bpy.context.view_layer.objects.active = joined_mesh
    bpy.ops.object.mode_set(mode="EDIT")
    try:
        bm = bmesh.from_edit_mesh(joined_mesh.data)
        bm.verts.ensure_lookup_table()
        bm.edges.ensure_lookup_table()
        bm.faces.ensure_lookup_table()

        search_r = max(band_width * 4.5, 0.35)
        boundary_verts = _find_closest_boundary_loop(bm, seam_center_local, search_r)

        if len(boundary_verts) >= 6:
            # Разделяем на верхний и нижний контур по Z относительно центра шва или связности граней
            above_v = [v for v in boundary_verts if v.co.z >= seam_center_local.z - 1e-4]
            below_v = [v for v in boundary_verts if v.co.z < seam_center_local.z - 1e-4]
            if above_v and below_v:
                for v in bm.verts:
                    v.select_set(False)
                for e in bm.edges:
                    e.select_set(False)
                boundary_set = set(above_v) | set(below_v)
                for e in bm.edges:
                    if e.is_boundary and e.verts[0] in boundary_set and e.verts[1] in boundary_set:
                        e.select_set(True)
                bm.select_flush(True)

                before_faces = len(bm.faces)
                with contextlib.suppress(Exception):
                    bpy.ops.mesh.bridge_edge_loops(number_cuts=1, interpolation="SURFACE", smoothness=1.0)
                    bm = bmesh.from_edit_mesh(joined_mesh.data)
                bridged_faces = max(0, len(bm.faces) - before_faces)

                # Fallback в чистом bmesh, если встроенный bridge_edge_loops не замкнул контуры с разным числом вершин
                if bridged_faces == 0:
                    bm.verts.ensure_lookup_table()
                    above_sorted = sorted(
                        [v for v in above_v if v.is_valid],
                        key=lambda v: math.atan2(v.co.y - seam_center_local.y, v.co.x - seam_center_local.x),
                    )
                    below_sorted = sorted(
                        [v for v in below_v if v.is_valid],
                        key=lambda v: math.atan2(v.co.y - seam_center_local.y, v.co.x - seam_center_local.x),
                    )
                    if len(above_sorted) >= 3 and len(below_sorted) >= 3:
                        na, nb = len(above_sorted), len(below_sorted)
                        steps = max(na, nb)
                        for k in range(steps):
                            a0 = above_sorted[(k * na) // steps % na]
                            a1 = above_sorted[((k + 1) * na) // steps % na]
                            b0 = below_sorted[(k * nb) // steps % nb]
                            b1 = below_sorted[((k + 1) * nb) // steps % nb]
                            tri_pts = [a0, b0, b1] if a0 == a1 else ([a0, a1, b0] if b0 == b1 else [a0, a1, b1, b0])
                            uniq = []
                            for vp in tri_pts:
                                if vp not in uniq:
                                    uniq.append(vp)
                            if len(uniq) >= 3:
                                with contextlib.suppress(ValueError):
                                    bm.faces.new(uniq)
                                    bridged_faces += 1

        bm.verts.ensure_lookup_table()
        if smooth_iters > 0:
            band_verts = [
                v
                for v in bm.verts
                if v.is_valid
                and (mw @ v.co - seam_center_world).length <= band_width
                and not _is_face_protected(mw @ v.co)
            ]
            smoothed_verts = len(band_verts)
            if band_verts:
                for _ in range(smooth_iters):
                    bmesh.ops.smooth_vert(bm, verts=band_verts, factor=0.45, use_axis_x=True, use_axis_y=True, use_axis_z=True)

        bmesh.update_edit_mesh(joined_mesh.data)
    finally:
        bpy.ops.object.mode_set(mode="OBJECT")

    return {"method": method, "bridgedFaces": bridged_faces, "smoothedVertices": smoothed_verts}


def _find_attach_edit_bone(edit_bones, rig_cfg: dict):
    candidates = [
        rig_cfg.get("primaryAttachBone"),
        rig_cfg.get("dazAttachBone"),
        rig_cfg.get("secondaryAttachBone"),
        "pelvis",
        "hip",
        "spine_03",
        "spine_01",
    ]
    for c in candidates:
        if not c:
            continue
        eb = edit_bones.get(str(c))
        if eb is not None:
            return eb
        low = str(c).lower()
        for b in edit_bones:
            if _SUFFIX_RE.sub("", b.name).lower() == low:
                return b
    return next(iter(edit_bones), None)


def _join_hybrid_armatures(
    upper_arm,
    lower_arms: list,
    joined_mesh,
    spec: dict,
) -> dict:
    if upper_arm is None and not lower_arms:
        return {"joinedArmature": None, "attachedRoots": [], "removedDiscardBones": 0}

    if upper_arm is None:
        upper_arm = lower_arms[0]
        lower_arms = lower_arms[1:]

    rig_cfg = spec.get("rigJoin") or {}
    upper_discard = {_SUFFIX_RE.sub("", str(b)).lower() for b in (spec.get("upperCut") or {}).get("discardBones", [])}
    lower_discard = {_SUFFIX_RE.sub("", str(b)).lower() for b in (spec.get("lowerCut") or {}).get("discardBones", [])}
    all_discard = upper_discard | lower_discard

    lower_arm_root_bones = []
    for la in lower_arms:
        if la is None or la == upper_arm:
            continue
        for b in la.data.bones:
            b_low = _SUFFIX_RE.sub("", b.name).lower()
            if b_low in all_discard:
                continue
            if b.parent is None or _SUFFIX_RE.sub("", b.parent.name).lower() in all_discard:
                lower_arm_root_bones.append(b.name)

    _ensure_object_mode()
    valid_lowers = [la for la in lower_arms if la is not None and la != upper_arm and la.name in bpy.data.objects]
    if valid_lowers:
        bpy.ops.object.select_all(action="DESELECT")
        for la in valid_lowers:
            la.select_set(True)
        upper_arm.select_set(True)
        bpy.context.view_layer.objects.active = upper_arm
        bpy.ops.object.join()

    # Убеждаемся, что меш привязан к объединённой арматуре
    joined_mesh.parent = upper_arm
    has_arm_mod = any(m.type == "ARMATURE" and m.object == upper_arm for m in joined_mesh.modifiers)
    if not has_arm_mod:
        for m in list(joined_mesh.modifiers):
            if m.type == "ARMATURE":
                joined_mesh.modifiers.remove(m)
        arm_mod = joined_mesh.modifiers.new(name="Armature", type="ARMATURE")
        arm_mod.object = upper_arm

    attached_roots = []
    removed_bones = 0

    bpy.ops.object.select_all(action="DESELECT")
    upper_arm.select_set(True)
    bpy.context.view_layer.objects.active = upper_arm
    bpy.ops.object.mode_set(mode="EDIT")
    try:
        ebs = upper_arm.data.edit_bones
        attach_eb = _find_attach_edit_bone(ebs, rig_cfg)

        # Сначала удаляем отрезанные кости с сохранением их оставшихся детей
        for b_name in [eb.name for eb in ebs]:
            eb = ebs.get(b_name)
            if eb is None:
                continue
            base_low = _SUFFIX_RE.sub("", b_name).lower()
            if base_low in all_discard:
                parent_eb = eb.parent
                for ch in list(eb.children):
                    ch.parent = parent_eb if parent_eb is not None else attach_eb
                    ch.use_connect = False
                ebs.remove(eb)
                removed_bones += 1

        # Связываем корневые кости присоединённой части и цепочки из spec.rigJoin.boneChains
        chain_roots = []
        for chain in (rig_cfg.get("boneChains") or {}).values():
            if isinstance(chain, list) and chain:
                chain_roots.append(str(chain[0]))
                for idx in range(len(chain) - 1):
                    c_eb = ebs.get(str(chain[idx]))
                    n_eb = ebs.get(str(chain[idx + 1]))
                    if c_eb is not None and n_eb is not None and n_eb.parent is None:
                        n_eb.parent = c_eb

        root_candidates = set(lower_arm_root_bones) | set(chain_roots)
        if attach_eb is not None:
            for root_name in sorted(root_candidates):
                reb = ebs.get(root_name)
                if reb is None or reb == attach_eb:
                    continue
                if reb.parent is None or _SUFFIX_RE.sub("", reb.parent.name).lower() in all_discard:
                    reb.parent = attach_eb
                    reb.use_connect = False
                    attached_roots.append(reb.name)
    finally:
        bpy.ops.object.mode_set(mode="OBJECT")

    return {
        "joinedArmature": upper_arm.name,
        "attachedRoots": attached_roots,
        "removedDiscardBones": removed_bones,
    }


def _blend_seam_weights_and_limit(
    joined_mesh,
    seam_center_world: Vector,
    spec: dict,
) -> dict:
    rig_cfg = spec.get("rigJoin") or {}
    limit_weights = max(1, min(8, int(rig_cfg.get("limitWeights", 4))))
    transfer_weights = _as_bool(rig_cfg.get("transferWeightsAtSeam"), True)
    radius = max(0.01, float(rig_cfg.get("weightTransferRadiusMeters", 0.06)))

    vgroups = joined_mesh.vertex_groups
    blended_verts = 0

    if transfer_weights and len(vgroups) > 0 and len(joined_mesh.data.vertices) > 0:
        primary_name = str(rig_cfg.get("primaryAttachBone") or "pelvis")
        secondary_name = str(rig_cfg.get("secondaryAttachBone") or "")
        primary_vg = vgroups.get(primary_name) or vgroups.get("pelvis") or vgroups.get("hip")
        secondary_vg = vgroups.get(secondary_name) if secondary_name else None

        mw = joined_mesh.matrix_world
        # KDTree для сглаженного смешивания весов между верхним и нижним слоем в полосе шва
        pts = [(mw @ v.co, v.index) for v in joined_mesh.data.vertices]
        tree = KDTree(len(pts))
        for pt, idx in pts:
            tree.insert(pt, idx)
        tree.balance()

        # Зафиксируем исходные веса в словаре до обновления
        orig_weights: dict[int, dict[int, float]] = {}
        for v in joined_mesh.data.vertices:
            if (mw @ v.co - seam_center_world).length <= radius * 2.5:
                orig_weights[v.index] = {g.group: g.weight for g in v.groups}

        for v_idx in list(orig_weights.keys()):
            v_world = mw @ joined_mesh.data.vertices[v_idx].co
            dist_seam = (v_world - seam_center_world).length
            if dist_seam > radius:
                continue
            neighbors = tree.find_range(v_world, radius * 0.65)
            if len(neighbors) <= 1:
                continue
            accum: dict[int, float] = {}
            total_w = 0.0
            for _, n_idx, n_dist in neighbors:
                nw = orig_weights.get(n_idx)
                if not nw:
                    continue
                falloff = max(0.05, 1.0 - (n_dist / max(radius * 0.65, 1e-4)))
                for g_idx, g_w in nw.items():
                    accum[g_idx] = accum.get(g_idx, 0.0) + g_w * falloff
                total_w += falloff
            if total_w > 1e-5 and accum:
                norm_sum = sum(accum.values())
                if norm_sum > 1e-5:
                    for g_idx, val in accum.items():
                        vg = next((g for g in vgroups if g.index == g_idx), None)
                        if vg is not None:
                            vg.add([v_idx], min(1.0, val / norm_sum), "REPLACE")
                    blended_verts += 1
            elif primary_vg is not None and secondary_vg is not None:
                primary_vg.add([v_idx], 0.5, "REPLACE")
                secondary_vg.add([v_idx], 0.5, "REPLACE")
                blended_verts += 1

    _ensure_object_mode()
    if len(vgroups) > 0:
        bpy.ops.object.select_all(action="DESELECT")
        joined_mesh.select_set(True)
        bpy.context.view_layer.objects.active = joined_mesh
        bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=limit_weights)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)

    return {"blendedVertices": blended_verts, "limitWeights": limit_weights}


def _align_hybrid_to_floor(joined_mesh, joined_arm, spec: dict) -> tuple[float, float]:
    floor_cfg = spec.get("floorAlignment") or {}
    target_floor_z = float(floor_cfg.get("floorZ", 0.0))
    min_z, _ = _mesh_world_z_bounds(joined_mesh)
    delta = target_floor_z - min_z
    if _as_bool(floor_cfg.get("alignToFloorZ"), True) and abs(delta) > 1e-4:
        if joined_arm is not None:
            joined_arm.location.z += delta
        else:
            joined_mesh.location.z += delta
        bpy.context.view_layer.update()
        min_z, _ = _mesh_world_z_bounds(joined_mesh)
    return round(min_z, 4), round(min_z - target_floor_z, 4)


def assemble_hybrid_creature(payload: dict, qa_fn=None, render_fn=None) -> dict:
    spec, err = _resolve_hybrid_profile(payload)
    if err is not None or spec is None:
        return {"ok": False, "output": "", "error": err or "Неверная спецификация гибрида."}

    archetype = spec["archetype"]
    upper_mesh, lower_meshes, find_err = _find_participants(payload, archetype)
    if find_err is not None or upper_mesh is None:
        return {"ok": False, "output": "", "error": find_err or "Не найдены исходные меши для гибрида."}

    prev_active = bpy.context.view_layer.objects.active
    _ensure_object_mode()

    upper_arm = _get_armature_for_mesh(upper_mesh)
    lower_arms = []
    for lm in lower_meshes:
        la = _get_armature_for_mesh(lm)
        if la is not None and la not in lower_arms and la != upper_arm:
            lower_arms.append(la)

    try:
        up_min_z, up_max_z = _mesh_world_z_bounds(upper_mesh)
        protected_indices = _collect_face_protected_vertex_indices(upper_mesh, up_max_z, up_min_z)
        protected_face_coords = [upper_mesh.matrix_world @ upper_mesh.data.vertices[i].co for i in protected_indices]
        before_shape_keys = len(upper_mesh.data.shape_keys.key_blocks) if upper_mesh.data.shape_keys else 0

        override_cut_z = float(payload["cutZ"]) if payload.get("cutZ") is not None else None
        upper_cut_count, upper_cut_z = _cut_mesh_preserving_shapekeys(
            upper_mesh,
            spec.get("upperCut") or {},
            protected_indices=protected_indices,
            override_cut_z=override_cut_z,
            exclude_arms_for_harpy=(archetype == "harpy"),
        )

        lower_cut_total = 0
        align_infos = []
        for lm in lower_meshes:
            l_cut_count, _ = _cut_mesh_preserving_shapekeys(
                lm,
                spec.get("lowerCut") or {},
                protected_indices=None,
                override_cut_z=None,
                exclude_arms_for_harpy=False,
            )
            lower_cut_total += l_cut_count
            align_infos.append(_align_lower_mesh_to_upper(upper_mesh, lm, spec, archetype))

        # Выбираем центр шва из первого выравнивания или центр нижней границы upper_mesh
        if align_infos and "seamCenter" in align_infos[0]:
            sc = align_infos[0]["seamCenter"]
            seam_center_world = Vector((sc[0], sc[1], sc[2]))
        else:
            up_ring = _get_open_boundary_world_pts(upper_mesh, prefer_top=False)
            seam_center_world = _ring_stats(up_ring)[0]

        # Применяем текущий масштаб lower_meshes перед join, чтобы локальные координаты шва не сбивались
        for lm in lower_meshes:
            bpy.ops.object.select_all(action="DESELECT")
            lm.select_set(True)
            bpy.context.view_layer.objects.active = lm
            with contextlib.suppress(Exception):
                bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

        # Объединяем меши с сохранением Shape Keys верхнего меша (upper_mesh активен)
        bpy.ops.object.select_all(action="DESELECT")
        for lm in lower_meshes:
            lm.select_set(True)
        upper_mesh.select_set(True)
        bpy.context.view_layer.objects.active = upper_mesh
        bpy.ops.object.join()
        joined_mesh = upper_mesh

        seam_info = _bridge_and_smooth_joined_seam(joined_mesh, seam_center_world, protected_face_coords, spec)
        rig_info = _join_hybrid_armatures(upper_arm, lower_arms, joined_mesh, spec)
        weight_info = _blend_seam_weights_and_limit(joined_mesh, seam_center_world, spec)
        joined_arm_obj = bpy.data.objects.get(rig_info["joinedArmature"]) if rig_info["joinedArmature"] else upper_arm
        min_z, floor_delta = _align_hybrid_to_floor(joined_mesh, joined_arm_obj, spec)

        after_shape_keys = len(joined_mesh.data.shape_keys.key_blocks) if joined_mesh.data.shape_keys else 0

        export_path = str(payload.get("exportPath") or payload.get("path") or "").strip()
        exported_path = None
        if export_path:
            os.makedirs(os.path.dirname(os.path.abspath(export_path)), exist_ok=True)
            bpy.ops.object.select_all(action="DESELECT")
            joined_mesh.select_set(True)
            if joined_arm_obj is not None:
                joined_arm_obj.select_set(True)
            bpy.ops.export_scene.fbx(
                filepath=export_path,
                use_selection=True,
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
                bake_anim=False,
            )
            exported_path = export_path

        qa_report = None
        if _as_bool(payload.get("runQa"), True) and callable(qa_fn):
            qa_target = joined_arm_obj.name if joined_arm_obj is not None else joined_mesh.name
            qa_res = qa_fn({"target": qa_target, "floorZ": float((spec.get("floorAlignment") or {}).get("floorZ", 0.0))})
            if isinstance(qa_res, dict) and qa_res.get("ok"):
                qa_report = qa_res.get("data")

        qa_views = None
        qa_dir = str(payload.get("qaOutputDir") or "").strip()
        if qa_dir and callable(render_fn):
            qa_target = joined_arm_obj.name if joined_arm_obj is not None else joined_mesh.name
            r_res = render_fn({"outputDir": qa_dir, "prefix": f"hybrid_{archetype}", "target": qa_target})
            if isinstance(r_res, dict) and r_res.get("ok"):
                qa_views = (r_res.get("data") or {}).get("views")

        return {
            "ok": True,
            "output": (
                f"Гибрид '{archetype}' собран на '{joined_mesh.name}': "
                f"обрезано вершин={upper_cut_count + lower_cut_total}, "
                f"сшито граней={seam_info['bridgedFaces']}, сглажено={seam_info['smoothedVertices']}, "
                f"ShapeKeys={before_shape_keys}->{after_shape_keys}, minZ={min_z}."
            ),
            "error": "",
            "data": {
                "archetype": archetype,
                "assembledMesh": joined_mesh.name,
                "armature": joined_arm_obj.name if joined_arm_obj is not None else None,
                "upperCutCount": upper_cut_count,
                "lowerCutCount": lower_cut_total,
                "upperCutZ": round(upper_cut_z, 4) if upper_cut_z is not None else None,
                "seam": seam_info,
                "rigJoin": rig_info,
                "weights": weight_info,
                "preservedShapeKeysBefore": before_shape_keys,
                "preservedShapeKeysAfter": after_shape_keys,
                "minZ": min_z,
                "floorDelta": floor_delta,
                "exportPath": exported_path,
                "qaReport": qa_report,
                "qaViews": qa_views,
            },
        }
    finally:
        with contextlib.suppress(Exception):
            _ensure_object_mode()
            if prev_active is not None and prev_active.name in bpy.data.objects:
                bpy.context.view_layer.objects.active = prev_active
