"""
Universal 3D Hub — Blender 4.x Background & Manual Worker (Этап 3)
Совместимо с Blender 4.2+ (bpy) и контрактом manifest.json / bone_mapping.json (v1.1.0).

Запуск из C# (BlenderAdapter):
  blender.exe --background --python "Scripts/blender_worker.py" -- "<path_to_manifest.json>"
"""

import json
import math
import os
import re
import shutil
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector


# ---------------------------------------------------------------------------
# Утилиты чтения аргументов, manifest.json и bone_mapping.json
# ---------------------------------------------------------------------------

def get_manifest_path() -> Path:
    if "--" in sys.argv:
        extra_args = sys.argv[sys.argv.index("--") + 1 :]
        if extra_args and extra_args[0].strip():
            return Path(extra_args[0].strip())

    env_path = os.environ.get("HUB_MANIFEST_PATH", "").strip()
    if env_path:
        return Path(env_path)

    local_app_data = os.environ.get("LOCALAPPDATA", "")
    if local_app_data:
        marker = Path(local_app_data) / "Universal3DHub" / "active_manifest.txt"
        if marker.exists():
            text = marker.read_text(encoding="utf-8").strip()
            if text:
                return Path(text)

    raise RuntimeError("Не передан путь к manifest.json (ни через '--', ни через HUB_MANIFEST_PATH).")


def load_json(path: Path) -> dict:
    with path.open("r", encoding="utf-8") as fh:
        return json.load(fh)


def save_json(path: Path, payload: dict) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", encoding="utf-8") as fh:
        json.dump(payload, fh, indent=2, ensure_ascii=False)


def log(msg: str) -> None:
    print(f"[blender_worker] {msg}", flush=True)


# ---------------------------------------------------------------------------
# Управление сценой и импорт/экспорт FBX (строго по api_examples_ref.txt)
# ---------------------------------------------------------------------------

def clear_scene() -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    # Настраиваем единицы сцены: метрические с 1 unit = 1 cm (совместимо с DAZ / UE5 / ModKit)
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 0.01


def import_fbx_blender(fbx_path: Path, use_anim: bool = True) -> list[bpy.types.Object]:
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(
        filepath=str(fbx_path),
        use_anim=use_anim,
        ignore_leaf_bones=False,
        automatic_bone_orientation=False,  # ВАЖНО: сохраняет точные оси костей DAZ/UE5
        use_prepost_rot=True,
    )
    after = set(bpy.data.objects)
    imported = [obj for obj in after - before]
    log(f"Импортировано объектов из {fbx_path.name}: {len(imported)}")
    return imported


def export_fbx_for_ue5(
    fbx_path: Path,
    export_anim: bool = False,
    bake_anim: bool = False,
    use_selection: bool = False,
) -> None:
    fbx_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=use_selection,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_NONE",
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="FACE",       # Сглаживание для UE5 (без предупреждений Smoothing Groups)
        use_tspace=True,               # Экспорт тангентов
        add_leaf_bones=False,          # ВАЖНО: не добавлять концевые мусорные кости
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        armature_nodetype="NULL",      # Предотвращает создание лишней root-обертки Armature в UE5
        bake_anim=bake_anim,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        path_mode="COPY",
        embed_textures=False,
    )
    log(f"Экспортирован FBX для UE5/ModKit: {fbx_path}")


def export_fbx_for_unity(
    fbx_path: Path,
    export_anim: bool = False,
    bake_anim: bool = False,
    use_selection: bool = False,
    use_mesh_modifiers: bool = False,
) -> None:
    fbx_path.parent.mkdir(parents=True, exist_ok=True)
    unit_scale = float(bpy.context.scene.unit_settings.scale_length)
    scale_val = 0.01 if abs(unit_scale - 0.01) < 1e-4 else 1.0
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=use_selection,
        global_scale=scale_val,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="FACE",
        use_tspace=True,
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        armature_nodetype="NULL",
        use_mesh_modifiers=use_mesh_modifiers,
        bake_anim=bake_anim,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        path_mode="COPY",
        embed_textures=False,
    )
    log(f"Экспортирован FBX для Unity (Y-Up, global_scale={scale_val}): {fbx_path}")


def export_fbx_for_daz(
    fbx_path: Path,
    export_anim: bool = False,
    use_selection: bool = False,
) -> None:
    fbx_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=use_selection,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_NONE",
        axis_forward="Z",
        axis_up="Y",
        mesh_smooth_type="FACE",
        use_tspace=True,
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        armature_nodetype="NULL",
        bake_anim=export_anim,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        path_mode="COPY",
        embed_textures=False,
    )
    log(f"Экспортирован FBX для DAZ Studio (Y-Up): {fbx_path}")


# ---------------------------------------------------------------------------
# Вспомогательные функции работы с объектами и трансформациями
# ---------------------------------------------------------------------------

def get_armatures(objects=None) -> list[bpy.types.Object]:
    pool = objects if objects is not None else bpy.data.objects
    return [obj for obj in pool if obj.type == "ARMATURE"]


def get_meshes(objects=None) -> list[bpy.types.Object]:
    pool = objects if objects is not None else bpy.data.objects
    return [obj for obj in pool if obj.type == "MESH"]


def deselect_all() -> None:
    for obj in bpy.context.selected_objects:
        obj.select_set(False)


def activate_object(obj: bpy.types.Object) -> None:
    deselect_all()
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def apply_object_transforms(obj: bpy.types.Object, location=True, rotation=True, scale=True) -> None:
    activate_object(obj)
    bpy.ops.object.transform_apply(location=location, rotation=rotation, scale=scale)


def apply_all_mesh_modifiers_except_armature(mesh_obj: bpy.types.Object) -> None:
    activate_object(mesh_obj)
    for mod in list(mesh_obj.modifiers):
        if mod.type == "ARMATURE":
            continue
        try:
            bpy.ops.object.modifier_apply(modifier=mod.name)
        except Exception as exc:
            log(f"Предупреждение: не удалось применить модификатор '{mod.name}' на {mesh_obj.name}: {exc}")


def ensure_centimeter_scale(objects: list[bpy.types.Object]) -> None:
    """
    Если FBX импортировался в метрах (высота около 1.5–1.9 единиц вместо 150–190),
    масштабирует сцену в сантиметры (x100) и применяет Scale=1.
    """
    meshes = get_meshes(objects)
    armatures = get_armatures(objects)
    targets = armatures if armatures else meshes
    if not targets:
        return

    max_dim = 0.0
    for obj in meshes + armatures:
        bbox = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
        if not bbox:
            continue
        z_span = max(v.z for v in bbox) - min(v.z for v in bbox)
        y_span = max(v.y for v in bbox) - min(v.y for v in bbox)
        max_dim = max(max_dim, z_span, y_span)

    if 0.05 < max_dim < 5.0:
        log(f"Обнаружен масштаб в метрах (габарит {max_dim:.3f}). Применяем x100 -> сантиметры.")
        for obj in objects:
            if obj.parent is None:
                obj.scale = obj.scale * 100.0
                obj.location = obj.location * 100.0
        bpy.context.view_layer.update()

    # Применяем масштаб у корневых объектов и мешей
    for arm in armatures:
        apply_object_transforms(arm, location=False, rotation=False, scale=True)
    for mesh in meshes:
        apply_object_transforms(mesh, location=False, rotation=False, scale=True)


# ---------------------------------------------------------------------------
# Пересчет осей (Y-Up <-> Z-Up) и коррекция A-позы по bone_mapping.json
# ---------------------------------------------------------------------------

def detect_is_y_up(armature_obj: bpy.types.Object | None, meshes: list[bpy.types.Object]) -> bool:
    """
    Определяет по координатам костей головы/таза (или габаритам меша),
    ориентирован ли импортированный скелет в Y-Up вместо Z-Up.
    """
    if armature_obj is not None:
        head_bone = None
        pelvis_bone = None
        for b in armature_obj.data.bones:
            lname = b.name.lower()
            if lname == "head":
                head_bone = b
            elif lname in ("pelvis", "hip"):
                pelvis_bone = b
        if head_bone is not None:
            head_world = armature_obj.matrix_world @ head_bone.head_local
            pelvis_world = (
                armature_obj.matrix_world @ pelvis_bone.head_local
                if pelvis_bone is not None
                else Vector((0.0, 0.0, 0.0))
            )
            delta = head_world - pelvis_world
            return abs(delta.y) > abs(delta.z)

    if meshes:
        mesh = meshes[0]
        bbox = [mesh.matrix_world @ Vector(c) for c in mesh.bound_box]
        y_span = max(v.y for v in bbox) - min(v.y for v in bbox)
        z_span = max(v.z for v in bbox) - min(v.z for v in bbox)
        return y_span > z_span * 1.15

    return False


def align_coordinate_axes(
    direction: str,
    armature_obj: bpy.types.Object | None,
    meshes: list[bpy.types.Object],
    mapping_doc: dict,
) -> None:
    """
    Выполняет поворот +90° (ToModKit) или -90° (ToDaz) по оси X при необходимости,
    исключая двойной поворот после use_prepost_rot=True.
    """
    coord = mapping_doc.get("coordinateSystem", {})
    rot_cfg = coord.get("toModKitAxisRotationDeg" if direction != "ToDaz" else "toDazAxisRotationDeg", {})
    is_y_up = detect_is_y_up(armature_obj, meshes)

    roots = [o for o in bpy.data.objects if o.parent is None]
    if direction == "ToDaz":
        if not is_y_up:
            rx_deg = float(rot_cfg.get("x", -90.0))
            log(f"Конвертация осей ToDaz: Z-Up -> Y-Up (Rx {rx_deg:+.1f}°).")
            for obj in roots:
                obj.rotation_euler.rotate_axis("X", math.radians(rx_deg))
                apply_object_transforms(obj, location=False, rotation=True, scale=False)
        else:
            log("Сцена уже ориентирована в Y-Up (ToDaz); дополнительный поворот X пропущен.")
        return

    # ToModKit / Custom -> Z-Up
    if is_y_up:
        rx_deg = float(rot_cfg.get("x", 90.0))
        log(f"Конвертация осей ToModKit: Y-Up -> Z-Up (Rx {rx_deg:+.1f}°).")
        for obj in roots:
            obj.rotation_euler.rotate_axis("X", math.radians(rx_deg))
            apply_object_transforms(obj, location=False, rotation=True, scale=False)
    else:
        log("Сцена уже ориентирована в Z-Up (после FBX pre/post rotation); двойной поворот X не требуется.")

    # Применяем обнуление трансформ для всех объектов перед модификациями
    for obj in roots:
        apply_object_transforms(obj, location=True, rotation=True, scale=True)


def strip_blender_suffix(name: str) -> str:
    """Убирает суффиксы Blender вроде '.001', '.002' (и вложенные дубли) от прикрепленных фигур DAZ."""
    return re.sub(r"(?:\.\d{3,})+$", "", name)


def detect_daz_profile_from_armature(
    armature_obj: bpy.types.Object | None,
    hint_skeleton: str,
) -> str | None:
    """Определяет поколение DAZ по фактическим костям скелета на случай, если в UI забыли переключить пресет."""
    if armature_obj is None:
        return None
    names = {strip_blender_suffix(b.name) for b in armature_obj.data.bones}
    is_male = "male" in hint_skeleton.lower() and "female" not in hint_skeleton.lower()
    if not is_male:
        arm_lower = armature_obj.name.lower()
        if "male" in arm_lower and "female" not in arm_lower:
            is_male = True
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


_GENESIS_KEYS = {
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


def normalize_genesis_profile_key(raw: str | None) -> str | None:
    if not raw:
        return None
    token = re.sub(r"[\s_\-]+", "", str(raw).strip().lower())
    return _GENESIS_KEYS.get(token)


def is_genesis_skeleton_key(raw: str | None) -> bool:
    return normalize_genesis_profile_key(raw) is not None


def _normalize_secondary_daz_token(bone_name: str) -> str:
    tok = re.sub(r"[\s_\-]+", "", bone_name.strip().lower())
    if tok.endswith("metatarsals"):
        tok = tok[:-1]
    return tok


def compute_cross_genesis_pose_delta(source_profile: dict, target_profile: dict) -> dict:
    src_delta = source_profile.get("referencePoseDelta", {})
    tgt_delta = target_profile.get("referencePoseDelta", {})
    src_coord = source_profile.get("coordinateSystem", {})
    tgt_coord = target_profile.get("coordinateSystem", {})

    upper_arm_deg = round(
        float(tgt_delta.get("upperArmDownFromHorizontalDeg", {}).get("daz", 0.0))
        - float(src_delta.get("upperArmDownFromHorizontalDeg", {}).get("daz", 0.0)),
        4,
    )
    elbow_deg = round(
        float(tgt_delta.get("elbowForwardBendDeg", {}).get("daz", 0.0))
        - float(src_delta.get("elbowForwardBendDeg", {}).get("daz", 0.0)),
        4,
    )
    thigh_deg = round(
        float(tgt_delta.get("thighOutwardSplayDeg", {}).get("daz", 0.0))
        - float(src_delta.get("thighOutwardSplayDeg", {}).get("daz", 0.0)),
        4,
    )

    src_scale = float(src_coord.get("uniformHeightScaleToModKit", 1.0))
    tgt_scale = float(tgt_coord.get("uniformHeightScaleToModKit", 1.0))
    scale_ratio = round(src_scale / tgt_scale, 4) if (src_scale > 0.1 and tgt_scale > 0.1) else 1.0

    return {
        "sourcePose": str(src_delta.get("dazPose", "Pose")),
        "targetPose": str(tgt_delta.get("dazPose", "Pose")),
        "upperArmDownFromHorizontalDeg": upper_arm_deg,
        "elbowForwardBendDeg": elbow_deg,
        "thighOutwardSplayDeg": thigh_deg,
        "scaleRatio": scale_ratio,
    }


def get_cross_genesis_bone_map(
    source_profile: dict,
    target_profile: dict,
    rigging_opts: dict,
    same_profile: bool = False,
) -> dict[str, str]:
    force_strip_twist = bool(rigging_opts.get("forceMergeTwistToParent", False))
    preserve_pectoral = bool(rigging_opts.get("preservePectoralBones", True))

    src_mod = source_profile.get("toModKit", {})
    tgt_mod = target_profile.get("toModKit", {})
    tgt_daz = target_profile.get("toDaz", {})

    if same_profile:
        eff = {b: b for b in src_mod.get("directBoneMap", {}).keys()}
        for b in src_mod.get("weightMergeRules", {}).keys():
            eff.setdefault(b, b)
        if force_strip_twist:
            for tb, parent_canon in src_mod.get("optionalStripTwistToParent", {}).items():
                if parent_canon in tgt_daz.get("directBoneMap", {}):
                    eff[tb] = tgt_daz["directBoneMap"][parent_canon]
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

    target_exact = set(tgt_mod.get("directBoneMap", {}).keys()) | set(tgt_mod.get("weightMergeRules", {}).keys())
    target_norm: dict[str, str] = {}
    for tb in target_exact:
        target_norm.setdefault(_normalize_secondary_daz_token(tb), tb)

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

        norm_sb = _normalize_secondary_daz_token(sb)
        if norm_sb in target_norm:
            eff[sb] = target_norm[norm_sb]
            continue

        fb = canon_to_target.get(rule.get("targetBone", ""))
        if fb:
            eff[sb] = fb

    if force_strip_twist:
        for tb, parent_canon in src_mod.get("optionalStripTwistToParent", {}).items():
            if parent_canon in canon_to_target:
                eff[tb] = canon_to_target[parent_canon]

    if preserve_pectoral:
        for pb, canon_pec in src_mod.get("optionalPreservePectoralMap", {}).items():
            if canon_pec in canon_to_target:
                eff[pb] = canon_to_target[canon_pec]

    return eff


def resolve_active_mapping_profile(
    mapping_doc: dict,
    manifest: dict,
    direction: str,
    armature_obj: bpy.types.Object | None,
) -> tuple[dict, str]:
    profiles = mapping_doc.get("profiles", {})
    if not isinstance(profiles, dict) or not profiles:
        return mapping_doc, str(mapping_doc.get("sourceSkeleton", "Genesis8Female"))

    cur_raw = str(manifest.get("currentSkeleton", ""))
    tgt_raw = str(manifest.get("targetSkeleton", ""))
    is_cross_gen = is_genesis_skeleton_key(cur_raw) and is_genesis_skeleton_key(tgt_raw)

    hint_key = normalize_genesis_profile_key(tgt_raw if (direction == "ToDaz" and not is_cross_gen) else cur_raw) or (tgt_raw if direction == "ToDaz" else cur_raw)
    if direction != "ToDaz" or is_cross_gen:
        detected = detect_daz_profile_from_armature(armature_obj, hint_key)
        if detected and detected in profiles:
            if hint_key != detected:
                log(f"Автоопределение скелета DAZ по костям: '{detected}' (в manifest указан '{hint_key}').")
            return profiles[detected], detected

    if hint_key in profiles:
        return profiles[hint_key], hint_key

    return mapping_doc, str(mapping_doc.get("sourceSkeleton", "Genesis8Female"))


def get_effective_bone_map(
    mapping_profile: dict,
    direction: str,
    rigging_opts: dict,
    mapping_doc: dict | None = None,
    target_skeleton: str = "InzoiBase",
) -> dict[str, str]:
    target_gen_key = normalize_genesis_profile_key(target_skeleton)
    if target_gen_key and mapping_doc and target_gen_key in mapping_doc.get("profiles", {}) and "toModKit" in mapping_profile:
        source_gen_key = normalize_genesis_profile_key(mapping_profile.get("skeletonKey") or mapping_profile.get("sourceSkeleton"))
        target_profile = mapping_doc["profiles"][target_gen_key]
        return get_cross_genesis_bone_map(
            mapping_profile,
            target_profile,
            rigging_opts,
            same_profile=(source_gen_key == target_gen_key),
        )

    force_strip_twist = bool(rigging_opts.get("forceMergeTwistToParent", False))
    preserve_pectoral = bool(rigging_opts.get("preservePectoralBones", False))

    if direction == "ToDaz":
        sec = mapping_profile.get("toDaz", {})
        eff = dict(sec.get("directBoneMap", {}))
        for src, rule in sec.get("weightMergeRules", {}).items():
            eff[src] = rule["targetBone"]
        for util_bone, fallback in sec.get("utilityBoneFallback", {}).items():
            eff.setdefault(util_bone, fallback)
        return eff

    sec = mapping_profile.get("toModKit", {})
    eff = dict(sec.get("directBoneMap", {}))
    for src, rule in sec.get("weightMergeRules", {}).items():
        eff[src] = rule["targetBone"]

    if force_strip_twist:
        for twist_bone, parent_bone in sec.get("optionalStripTwistToParent", {}).items():
            eff[twist_bone] = parent_bone

    if preserve_pectoral:
        for pec_bone, target_pec in sec.get("optionalPreservePectoralMap", {}).items():
            eff[pec_bone] = target_pec

    # Цепочка на целевой профиль движка (InzoiBase -> Ue5Mannequin / UnityHumanoid)
    if mapping_doc and target_skeleton:
        tp = mapping_doc.get("targetProfiles", {}).get(target_skeleton)
        if isinstance(tp, dict):
            c2t = tp.get("canonicalToTargetMap", {})
            if isinstance(c2t, dict) and c2t:
                for src_k in list(eff.keys()):
                    canon = eff[src_k]
                    if canon in c2t and c2t[canon]:
                        eff[src_k] = c2t[canon]

    return eff


def resolve_mapped_target(
    name: str,
    effective_map: dict[str, str],
    valid_targets: set[str] | None = None,
) -> str | None:
    if name in effective_map:
        return effective_map[name]
    base = strip_blender_suffix(name)
    if base != name:
        if base in effective_map:
            return effective_map[base]
        if valid_targets is not None and base in valid_targets:
            return base
    return None


def append_anatomical_bone_fallbacks(
    effective_map: dict[str, str],
    armature_obj: bpy.types.Object | None,
    meshes: list[bpy.types.Object],
    direction: str,
) -> int:
    """
    При экспорте анатомических дополнений из DAZ (exportAnatomicalMeshes=True)
    дополнительные кости без маппинга (genitalia/shaft/labia/pelvic_att и т.д.)
    сливаются в pelvis для совместимости с ToModKit.
    """
    if direction == "ToDaz":
        return 0

    anatomical_keywords = (
        "genital", "penis", "shaft", "scrot", "testic", "glans",
        "vagina", "labia", "clit", "anus", "rectum", "pelvic_att", "phallus"
    )
    candidate_names: set[str] = set()
    if armature_obj is not None:
        candidate_names.update(b.name for b in armature_obj.data.bones)
    for m in meshes:
        candidate_names.update(vg.name for vg in m.vertex_groups)

    added = 0
    for name in candidate_names:
        if resolve_mapped_target(name, effective_map) is not None or name == "root":
            continue
        lname = name.lower()
        if any(kw in lname for kw in anatomical_keywords):
            effective_map[name] = "pelvis"
            added += 1

    if added > 0:
        log(f"Анатомический режим: {added} доп. костей сопоставлены -> pelvis для совместимости с ModKit.")
    return added


def _rotate_pose_bone_world_axis(
    armature_obj: bpy.types.Object,
    pose_bone: bpy.types.PoseBone,
    world_axis: Vector,
    angle_deg: float,
) -> None:
    if abs(angle_deg) < 1e-4 or world_axis.length < 1e-6:
        return
    pose_bone.rotation_mode = "XYZ"
    world_rot = Matrix.Rotation(math.radians(angle_deg), 3, world_axis.normalized())
    bone_rot_world = (armature_obj.matrix_world @ pose_bone.matrix).to_3x3().normalized()
    local_rot = (bone_rot_world.inverted() @ world_rot @ bone_rot_world).to_euler("XYZ")
    pose_bone.rotation_euler = Euler(
        (
            pose_bone.rotation_euler.x + local_rot.x,
            pose_bone.rotation_euler.y + local_rot.y,
            pose_bone.rotation_euler.z + local_rot.z,
        ),
        "XYZ",
    )


def _bake_armature_pose_onto_meshes(
    armature_obj: bpy.types.Object,
    meshes: list[bpy.types.Object],
) -> int:
    """
    Запекает текущую позу арматуры в меши с сохранением Shape Keys:
    для мешей с Shape Keys вычисляет дельту через depsgraph и сдвигает Basis + дельты всех ключевых форм.
    """
    baked = 0
    for mesh in meshes:
        arm_mods = [m for m in mesh.modifiers if m.type == "ARMATURE" and m.object == armature_obj]
        if not arm_mods:
            continue
        has_shape_keys = bool(mesh.data.shape_keys and len(mesh.data.shape_keys.key_blocks) > 0)
        if not has_shape_keys:
            activate_object(mesh)
            mod_name = arm_mods[0].name
            try:
                bpy.ops.object.modifier_apply(modifier=mod_name)
                new_mod = mesh.modifiers.new(name="Armature", type="ARMATURE")
                new_mod.object = armature_obj
                baked += 1
            except Exception as exc:
                log(f"Предупреждение при запекании позы на меше {mesh.name}: {exc}")
            continue

        saved_vis = [(m, m.show_viewport) for m in mesh.modifiers]
        try:
            for m, _ in saved_vis:
                m.show_viewport = (m.type == "ARMATURE" and m.object == armature_obj)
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
                    baked += 1
            finally:
                eval_obj.to_mesh_clear()
        except Exception as exc:
            log(f"Предупреждение при Shape-Key-safe запекании позы на {mesh.name}: {exc}")
        finally:
            for m, vis in saved_vis:
                m.show_viewport = vis

    activate_object(armature_obj)
    bpy.ops.object.mode_set(mode="POSE")
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    return baked


def apply_a_pose_correction(
    armature_obj: bpy.types.Object,
    meshes: list[bpy.types.Object],
    mapping_profile: dict,
    direction: str,
    asset_type: str,
    target_profile: dict | None = None,
) -> None:
    """
    Применяет дельту позы (T-Pose/A-Pose) из выбранного профиля mapping_profile['referencePoseDelta']
    (или прямую дельту SourceGenesis -> TargetGenesis, если передан target_profile).
    """
    if asset_type in ("StaticProp", "Animation"):
        return

    if target_profile is not None:
        cross = compute_cross_genesis_pose_delta(mapping_profile, target_profile)
        upper_arm_deg = cross["upperArmDownFromHorizontalDeg"]
        elbow_deg = cross["elbowForwardBendDeg"]
        thigh_deg = cross["thighOutwardSplayDeg"]
        pose_label = f"{cross['sourcePose']} -> {cross['targetPose']}"
    else:
        pose_delta = mapping_profile.get("referencePoseDelta", {})
        sign = -1.0 if direction == "ToDaz" else 1.0
        upper_arm_deg = float(pose_delta.get("upperArmDownFromHorizontalDeg", {}).get("deltaToModKit", -1.90)) * sign
        elbow_deg = float(pose_delta.get("elbowForwardBendDeg", {}).get("deltaToModKit", 19.78)) * sign
        thigh_deg = float(pose_delta.get("thighOutwardSplayDeg", {}).get("deltaToModKit", -5.45)) * sign
        pose_label = str(pose_delta.get("dazPose", "Pose"))

    if abs(upper_arm_deg) < 0.05 and abs(elbow_deg) < 0.05 and abs(thigh_deg) < 0.05:
        log(f"Коррекция позы ({pose_label}): углы совпадают, шаг пропущен.")
        return

    upper_left_names = ("lShldrBend", "lShldr", "l_upperarm", "upperarm_l")
    upper_right_names = ("rShldrBend", "rShldr", "r_upperarm", "upperarm_r")
    fore_left_names = ("lForearmBend", "lForeArm", "l_forearm", "lowerarm_l")
    fore_right_names = ("rForearmBend", "rForeArm", "r_forearm", "lowerarm_r")
    thigh_left_names = ("lThighBend", "lThigh", "l_thigh", "thigh_l")
    thigh_right_names = ("rThighBend", "rThigh", "r_thigh", "thigh_r")

    activate_object(armature_obj)
    bpy.ops.object.mode_set(mode="POSE")

    def find_first_bone(names: tuple[str, ...]) -> bpy.types.PoseBone | None:
        for n in names:
            pb = armature_obj.pose.bones.get(n)
            if pb is not None:
                return pb
        return None

    applied_count = 0

    pb_ul = find_first_bone(upper_left_names)
    pb_ur = find_first_bone(upper_right_names)
    pb_tl = find_first_bone(thigh_left_names)
    pb_tr = find_first_bone(thigh_right_names)

    if pb_ul is not None:
        _rotate_pose_bone_world_axis(armature_obj, pb_ul, Vector((0.0, 1.0, 0.0)), -upper_arm_deg)
        applied_count += 1
    if pb_ur is not None:
        _rotate_pose_bone_world_axis(armature_obj, pb_ur, Vector((0.0, 1.0, 0.0)), upper_arm_deg)
        applied_count += 1
    if pb_tl is not None:
        _rotate_pose_bone_world_axis(armature_obj, pb_tl, Vector((0.0, 1.0, 0.0)), -thigh_deg)
        applied_count += 1
    if pb_tr is not None:
        _rotate_pose_bone_world_axis(armature_obj, pb_tr, Vector((0.0, 1.0, 0.0)), thigh_deg)
        applied_count += 1

    bpy.context.view_layer.update()

    pb_fl = find_first_bone(fore_left_names)
    pb_fr = find_first_bone(fore_right_names)
    forward_dir = Vector((0.0, -1.0, 0.0))

    if pb_fl is not None:
        if pb_ul is not None:
            arm_dir_l = ((armature_obj.matrix_world @ pb_fl.head) - (armature_obj.matrix_world @ pb_ul.head)).normalized()
            hinge_l = arm_dir_l.cross(forward_dir)
            if hinge_l.length < 1e-4:
                hinge_l = Vector((0.0, 0.0, -1.0))
        else:
            hinge_l = Vector((0.0, 0.0, -1.0))
        _rotate_pose_bone_world_axis(armature_obj, pb_fl, hinge_l, elbow_deg)
        applied_count += 1

    if pb_fr is not None:
        if pb_ur is not None:
            arm_dir_r = ((armature_obj.matrix_world @ pb_fr.head) - (armature_obj.matrix_world @ pb_ur.head)).normalized()
            hinge_r = arm_dir_r.cross(forward_dir)
            if hinge_r.length < 1e-4:
                hinge_r = Vector((0.0, 0.0, 1.0))
        else:
            hinge_r = Vector((0.0, 0.0, 1.0))
        _rotate_pose_bone_world_axis(armature_obj, pb_fr, hinge_r, elbow_deg)
        applied_count += 1

    bpy.ops.object.mode_set(mode="OBJECT")

    if applied_count == 0:
        log("A-поза: целевые кости плеч/локтей/бедер не обнаружены, шаг пропущен.")
        return

    log(f"Коррекция позы ({pose_label}): {applied_count} суставов (плечо {upper_arm_deg:+.2f}°, локоть {elbow_deg:+.2f}°, бедро {thigh_deg:+.2f}°).")
    _bake_armature_pose_onto_meshes(armature_obj, meshes)


# ---------------------------------------------------------------------------
# Перенос/слияние весов (Vertex Groups) и перестройка иерархии скелета
# ---------------------------------------------------------------------------

def merge_vertex_groups_on_mesh(
    mesh_obj: bpy.types.Object,
    effective_map: dict[str, str],
    utility_bones: set[str],
    max_influences: int,
) -> list[str]:
    """
    Сливает веса лишних групп (включая дубликаты .001+ прикрепленных фигур DAZ) в целевые кости,
    удаляет utility-кости, фиксирует немаппированные группы и применяет Limit Total + Normalize All.
    """
    vgroups = mesh_obj.vertex_groups
    if not vgroups:
        return []

    valid_targets = set(effective_map.values())
    existing_names = {vg.name for vg in vgroups}
    sources_to_process = list(existing_names)

    for src_name in sources_to_process:
        base_name = strip_blender_suffix(src_name)
        if (src_name in utility_bones or base_name in utility_bones) and resolve_mapped_target(src_name, effective_map, valid_targets) is None:
            vg = vgroups.get(src_name)
            if vg is not None:
                vgroups.remove(vg)
            continue

        target_name = resolve_mapped_target(src_name, effective_map, valid_targets)
        if not target_name or target_name == src_name:
            continue

        src_vg = vgroups.get(src_name)
        if src_vg is None:
            continue

        # Переименование 1:1, если целевая группа еще не существует
        tgt_vg = vgroups.get(target_name)
        if tgt_vg is None:
            src_vg.name = target_name
            continue

        # Аддитивное слияние весов из src_vg в tgt_vg
        src_idx = src_vg.index
        for vert in mesh_obj.data.vertices:
            src_weight = 0.0
            for g in vert.groups:
                if g.group == src_idx:
                    src_weight = g.weight
                    break
            if src_weight <= 0.0:
                continue

            prev_tgt = 0.0
            for g in vert.groups:
                if g.group == tgt_vg.index:
                    prev_tgt = g.weight
                    break
            merged_weight = min(1.0, prev_tgt + src_weight)
            tgt_vg.add([vert.index], merged_weight, "REPLACE")

        vgroups.remove(src_vg)

    # Проверяем оставшиеся немаппированные группы
    unmapped = [vg.name for vg in vgroups if vg.name not in valid_targets]

    # Ограничение влияний на вершину до max_influences (UE5 = 4) + Normalize All
    activate_object(mesh_obj)
    if len(vgroups) > 0:
        bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=max(1, max_influences))
        bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)

    return unmapped


def remap_armature_bones(
    armature_obj: bpy.types.Object,
    effective_map: dict[str, str],
    direction: str,
    mapping_profile: dict,
    utility_bones: set[str],
    target_daz_arm_name: str | None = None,
) -> list[str]:
    """
    Переименовывает основные кости скелета согласно effective_map, удаляет лишние
    twist/corrective/utility кости и дубли (.001+ прикрепленных фигур DAZ) с переподключением детей,
    для ToModKit гарантирует корень 'root', а для ToDaz / GenesisToGenesis сохраняет корень DAZ 'hip'.
    """
    unmapped_bones: list[str] = []
    valid_targets = set(effective_map.values())
    is_daz_target = direction in ("ToDaz", "GenesisToGenesis")

    # 1. Имя объекта арматуры
    if is_daz_target:
        daz_arm_name = target_daz_arm_name or mapping_profile.get("coordinateSystem", {}).get("daz", {}).get("armatureName", "Genesis8Female")
        armature_obj.name = daz_arm_name
        armature_obj.data.name = daz_arm_name
    else:
        armature_obj.name = "root"
        armature_obj.data.name = "root"

    activate_object(armature_obj)
    bpy.ops.object.mode_set(mode="EDIT")
    edit_bones = armature_obj.data.edit_bones

    # Для ToModKit: создаем/проверяем корневую кость 'root' в (0, 0, 0)
    if not is_daz_target:
        root_eb = edit_bones.get("root")
        if root_eb is None:
            root_eb = edit_bones.new("root")
            root_eb.head = Vector((0.0, 0.0, 0.0))
            root_eb.tail = Vector((0.0, 0.0, 10.0))
            root_eb.use_deform = False
        else:
            root_eb.head = Vector((0.0, 0.0, 0.0))
            if (root_eb.tail - root_eb.head).length < 1e-4:
                root_eb.tail = Vector((0.0, 0.0, 10.0))

    # Находим уникальные прямые переименования (где target еще не занят другой костью)
    direct_map = (
        effective_map
        if direction == "GenesisToGenesis"
        else (
            mapping_profile.get("toDaz", {}).get("directBoneMap", {})
            if direction == "ToDaz"
            else mapping_profile.get("toModKit", {}).get("directBoneMap", {})
        )
    )

    # Сначала переименовываем прямые пары 1:1
    for src_name, dst_name in direct_map.items():
        if src_name == dst_name:
            continue
        if effective_map.get(src_name) != dst_name:
            continue
        eb = edit_bones.get(src_name)
        if eb is not None and edit_bones.get(dst_name) is None:
            eb.name = dst_name

    # Удаляем лишние/слитые кости и суффиксные дубликаты (.001+), переводя детей на целевую кость
    bones_snapshot = [eb.name for eb in edit_bones]
    for b_name in bones_snapshot:
        if not is_daz_target and b_name == "root":
            continue
        eb = edit_bones.get(b_name)
        if eb is None:
            continue

        base_name = strip_blender_suffix(b_name)
        is_suffix_dup = (base_name != b_name)

        if b_name in valid_targets and not is_suffix_dup:
            continue

        if b_name in utility_bones or base_name in utility_bones:
            parent_eb = eb.parent
            for child in list(eb.children):
                child.parent = parent_eb
            edit_bones.remove(eb)
            continue

        target_name = resolve_mapped_target(b_name, effective_map, valid_targets)
        if target_name and target_name != b_name:
            target_eb = edit_bones.get(target_name)
            if target_eb is None:
                eb.name = target_name
            else:
                for child in list(eb.children):
                    if child != target_eb:
                        child.parent = target_eb
                edit_bones.remove(eb)
        else:
            unmapped_bones.append(b_name)

    # Привязываем верхние корневые кости к 'root' (для ToModKit) или освобождаем hip (для ToDaz / GenesisToGenesis)
    if not is_daz_target:
        root_eb = edit_bones.get("root")
        pelvis_eb = edit_bones.get("pelvis") or edit_bones.get("hip")
        if root_eb is not None:
            for eb in list(edit_bones):
                if eb.name != "root" and eb.parent is None:
                    eb.parent = root_eb
            if pelvis_eb is not None and pelvis_eb.parent != root_eb:
                pelvis_eb.parent = root_eb
    else:
        root_eb = edit_bones.get("root")
        if root_eb is not None:
            for child in list(root_eb.children):
                child.parent = None
            edit_bones.remove(root_eb)
        hip_eb = edit_bones.get("hip") or edit_bones.get("pelvis")
        if hip_eb is not None and hip_eb.parent is not None:
            hip_eb.parent = None

    bpy.ops.object.mode_set(mode="OBJECT")
    return sorted(set(unmapped_bones))


# ---------------------------------------------------------------------------
# Авто-посадка одежды и перенос весов с референсного меша Zoi (ZoiFemale / ZoiMale)
# ---------------------------------------------------------------------------

def pick_zoi_reference_body(manifest: dict) -> Path | None:
    ref_cfg = manifest.get("referenceMeshes", {})
    cur_skel = str(manifest.get("currentSkeleton", ""))
    prompt = str(manifest.get("aiDirectives", {}).get("userPrompt", "")).lower()

    is_male = "male" in cur_skel.lower() and "female" not in cur_skel.lower()
    if "male" in prompt and "female" not in prompt:
        is_male = True

    candidate_str = ref_cfg.get("zoiMaleBodyFbxPath" if is_male else "zoiFemaleBodyFbxPath", "")
    if candidate_str and Path(candidate_str).exists():
        return Path(candidate_str)

    # Fallback на женское тело, если мужское не найдено
    fallback_str = ref_cfg.get("zoiFemaleBodyFbxPath", "")
    if fallback_str and Path(fallback_str).exists():
        return Path(fallback_str)

    return None


def autofit_clothing_to_zoi_reference(
    clothing_meshes: list[bpy.types.Object],
    target_armature: bpy.types.Object | None,
    ref_body_fbx: Path,
    mapping_profile: dict,
    max_influences: int,
    preserve_custom_proportions: bool = False,
) -> None:
    """
    Импортирует эталонный меш тела Zoi, подгоняет масштаб/посадку одежды по высоте,
    при необходимости переносит чистые веса (Data Transfer) и удаляет временный эталон.
    """
    log(f"Авто-посадка одежды по эталону Zoi: {ref_body_fbx}")
    ref_imported = import_fbx_blender(ref_body_fbx, use_anim=False)
    ref_meshes = get_meshes(ref_imported)
    ref_armatures = get_armatures(ref_imported)

    if not ref_meshes:
        log("Предупреждение: в эталонном FBX Zoi не найдено мешей. Очистка временных объектов.")
        for obj in ref_imported:
            bpy.data.objects.remove(obj, do_unlink=True)
        return

    ensure_centimeter_scale(ref_imported)
    ref_body = max(ref_meshes, key=lambda m: len(m.data.vertices))

    coord_cfg = mapping_profile.get("coordinateSystem", {})
    scale_factor = float(coord_cfg.get("uniformHeightScaleToModKit", 0.944))
    pelvis_scale = float(coord_cfg.get("pelvisHeightScaleToModKit", 0.8935))
    if preserve_custom_proportions:
        log("PreserveCustomProportions=True: нормализация роста (0.944) пропущена для сохранения авторских пропорций.")
    elif abs(scale_factor - 1.0) > 5e-3 and clothing_meshes:
        log(
            f"Применен базовый масштаб меша {scale_factor:.4f} (по высоте головы; "
            f"для таза/root motion ориентир ~{pelvis_scale:.4f}, сверьте посадку с {ref_body_fbx.name})."
        )
        if target_armature is not None:
            target_armature.scale = target_armature.scale * scale_factor
            apply_object_transforms(target_armature, location=False, rotation=False, scale=True)
        for m in clothing_meshes:
            if m.parent != target_armature:
                m.scale = m.scale * scale_factor
            apply_object_transforms(m, location=False, rotation=False, scale=True)

    # Если у целевой одежды отсутствуют веса (например, статичный меш одежды без рига) — переносим Data Transfer
    for cloth in clothing_meshes:
        if len(cloth.vertex_groups) == 0 and len(ref_body.vertex_groups) > 0:
            log(f"Перенос весов (DATA_TRANSFER) с эталона Zoi на одежду {cloth.name}...")
            activate_object(cloth)
            dt_mod = cloth.modifiers.new(name="ZoiWeightTransfer", type="DATA_TRANSFER")
            dt_mod.object = ref_body
            dt_mod.use_vert_data = True
            dt_mod.data_types_verts = {"VGROUP_WEIGHTS"}
            dt_mod.vert_mapping = "POLYINTERP_NEAREST"
            bpy.ops.object.datalayout_transfer(modifier=dt_mod.name)
            bpy.ops.object.modifier_apply(modifier=dt_mod.name)

            bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=max(1, max_influences))
            bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)

    # Если у эталона есть скелет Zoi, перепривязываем недостающие кости/модификатор к эталонному скелету при отсутствии target_armature
    if target_armature is None and ref_armatures:
        kept_armature = ref_armatures[0]
        kept_armature.name = "root"
        kept_armature.data.name = "root"
        for cloth in clothing_meshes:
            cloth.parent = kept_armature
            if not any(m.type == "ARMATURE" for m in cloth.modifiers):
                arm_mod = cloth.modifiers.new(name="Armature", type="ARMATURE")
                arm_mod.object = kept_armature
        ref_imported = [obj for obj in ref_imported if obj != kept_armature]

    # Удаляем временные объекты эталонного тела
    for obj in ref_imported:
        if obj.name in bpy.data.objects:
            bpy.data.objects.remove(obj, do_unlink=True)


# ---------------------------------------------------------------------------
# Статичные объекты (StaticProp): нормали, UV1 Lightmap, коллизия UCX_ и Decimate
# ---------------------------------------------------------------------------

def process_static_prop_geometry(meshes: list[bpy.types.Object], user_prompt: str) -> None:
    prompt_lower = user_prompt.lower()
    want_decimate = any(k in prompt_lower for k in ("decimate", "уменьши полигон", "лоупол", "lowpoly", "оптимиз"))
    decimate_ratio = 0.7 if "30%" in prompt_lower else 0.5

    for mesh_obj in list(meshes):
        if mesh_obj.name.startswith("UCX_"):
            continue

        activate_object(mesh_obj)

        # 1. Выворачивание нормалей наружу (Recalculate Outside)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.normals_make_consistent(inside=False)
        bpy.ops.object.mode_set(mode="OBJECT")

        # 2. Опциональный Decimate при превышении бюджета или по запросу пользователя
        poly_count = len(mesh_obj.data.polygons)
        if (want_decimate or poly_count > 50000) and poly_count > 1500:
            ratio = decimate_ratio if want_decimate else min(0.5, 25000.0 / poly_count)
            dec = mesh_obj.modifiers.new(name="HubDecimate", type="DECIMATE")
            dec.ratio = max(0.15, min(0.95, ratio))
            bpy.ops.object.modifier_apply(modifier=dec.name)
            log(f"Decimate на {mesh_obj.name}: {poly_count} -> {len(mesh_obj.data.polygons)} полигонов.")

        # 3. Проверка и генерация UV1 (Lightmap UV в пределах [0..1] без перекрытий)
        uv_layers = mesh_obj.data.uv_layers
        if len(uv_layers) == 0:
            uv_layers.new(name="UVMap")
        if len(uv_layers) < 2:
            uv1 = uv_layers.new(name="UV1_Lightmap")
            uv_layers.active = uv1
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.select_all(action="SELECT")
            try:
                bpy.ops.uv.lightmap_pack(PREF_CONTEXT="ALL_FACES", PREF_PACK_IN_ONE=True, PREF_BOX_DIV=12, PREF_MARGIN_DIV=0.1)
            except Exception:
                bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02)
            bpy.ops.object.mode_set(mode="OBJECT")
            uv_layers.active_index = 0
            log(f"Сгенерирована карта UV1_Lightmap для {mesh_obj.name}.")

        # 4. Генерация упрощенной выпуклой коллизии UCX_<MeshName>
        ucx_name = f"UCX_{mesh_obj.name}"
        if bpy.data.objects.get(ucx_name) is None:
            bm = bmesh.new()
            bm.from_mesh(mesh_obj.data)
            res = bmesh.ops.convex_hull(bm, input=bm.verts)
            # Удаляем внутреннюю геометрию, не вошедшую в выпуклую оболочку
            geom_hull = set(res.get("geom", []))
            for v in list(bm.verts):
                if v not in geom_hull:
                    bm.verts.remove(v)
            ucx_mesh = bpy.data.meshes.new(ucx_name)
            bm.to_mesh(ucx_mesh)
            bm.free()

            ucx_obj = bpy.data.objects.new(ucx_name, ucx_mesh)
            ucx_obj.matrix_world = mesh_obj.matrix_world.copy()
            bpy.context.collection.objects.link(ucx_obj)
            ucx_obj.data.materials.clear()
            log(f"Создан меш коллизии UE5: {ucx_name} ({len(ucx_mesh.polygons)} граней).")


# ---------------------------------------------------------------------------
# Сверка роста Zoi (165-175 см), углов A-позы, смещения каблука и дескриптор мода
# ---------------------------------------------------------------------------

ZOI_HEIGHT_MIN_CM = 165.0
ZOI_HEIGHT_MAX_CM = 175.0
ZOI_REF_UPPER_ARM_DOWN_DEG = -49.97
ZOI_REF_ELBOW_BEND_DEG = 35.92
ZOI_REF_THIGH_SPLAY_DEG = 2.50
ZOI_TOL_UPPER_ARM_DEG = 6.0
ZOI_TOL_ELBOW_DEG = 8.0
ZOI_TOL_THIGH_DEG = 4.0


def strip_ucx_collision_meshes(meshes: list[bpy.types.Object]) -> list[str]:
    removed: list[str] = []
    for obj in list(meshes):
        if obj.name.startswith("UCX_"):
            removed.append(obj.name)
            bpy.data.objects.remove(obj, do_unlink=True)
    if removed:
        log(f"Обратный разбор: удалены служебные меши коллизий UCX ({len(removed)} шт.).")
    return removed


def _vec_angle_deg(v1: Vector, v2: Vector) -> float | None:
    if v1.length < 1e-5 or v2.length < 1e-5:
        return None
    dot_val = max(-1.0, min(1.0, v1.normalized().dot(v2.normalized())))
    return math.degrees(math.acos(dot_val))


def _find_armature_bone_world(armature_obj: bpy.types.Object, names: tuple[str, ...]) -> Vector | None:
    for n in names:
        bone = armature_obj.data.bones.get(n)
        if bone is not None:
            return armature_obj.matrix_world @ bone.head_local
    return None


def measure_zoi_posture_and_heel(
    armature_obj: bpy.types.Object | None,
    meshes: list[bpy.types.Object],
    heel_offset_cm: float = 0.0,
) -> dict:
    """
    Измеряет габаритный рост (см), углы A-позы (плечи/локти/бёдра) в Z-Up и нижнюю точку MinZ (см)
    для сверки с эталоном inZOI Zoi (165-175 см, плечи -49.97°, локти +35.92°, бёдра +2.50°).
    """
    visible_meshes = [m for m in meshes if not m.name.startswith("UCX_")]
    min_z = None
    max_z = None
    for m in visible_meshes:
        bbox = [m.matrix_world @ Vector(c) for c in m.bound_box]
        if not bbox:
            continue
        cur_min = min(v.z for v in bbox)
        cur_max = max(v.z for v in bbox)
        min_z = cur_min if min_z is None else min(min_z, cur_min)
        max_z = cur_max if max_z is None else max(max_z, cur_max)

    if min_z is None or max_z is None:
        if armature_obj is not None and armature_obj.data.bones:
            pts = [armature_obj.matrix_world @ b.head_local for b in armature_obj.data.bones]
            pts.extend([armature_obj.matrix_world @ b.tail_local for b in armature_obj.data.bones])
            min_z = min(p.z for p in pts)
            max_z = max(p.z for p in pts)
        else:
            min_z = 0.0
            max_z = 0.0

    total_height_cm = round(max(0.0, max_z - min_z), 3)
    min_z_cm = round(min_z, 3)

    pelvis_head_cm = None
    skel_head_cm = None
    upper_arm_deg = None
    elbow_deg = None
    thigh_splay_deg = None

    if armature_obj is not None:
        pelvis_pt = _find_armature_bone_world(armature_obj, ("pelvis", "hip"))
        head_pt = _find_armature_bone_world(armature_obj, ("head",))
        if pelvis_pt is not None:
            pelvis_head_cm = round(pelvis_pt.z, 3)
        if head_pt is not None:
            skel_head_cm = round(head_pt.z, 3)

        # Плечи и локти
        ul = _find_armature_bone_world(armature_obj, ("upperarm_l", "l_upperarm", "lShldrBend", "lShldr"))
        fl = _find_armature_bone_world(armature_obj, ("lowerarm_l", "l_forearm", "lForearmBend", "lForeArm"))
        hl = _find_armature_bone_world(armature_obj, ("hand_l", "l_hand", "lHand"))
        ur = _find_armature_bone_world(armature_obj, ("upperarm_r", "r_upperarm", "rShldrBend", "rShldr"))
        fr = _find_armature_bone_world(armature_obj, ("lowerarm_r", "r_forearm", "rForearmBend", "rForeArm"))
        hr = _find_armature_bone_world(armature_obj, ("hand_r", "r_hand", "rHand"))

        arm_angles: list[float] = []
        elbow_angles: list[float] = []
        for u_pt, f_pt, h_pt in ((ul, fl, hl), (ur, fr, hr)):
            if u_pt is not None and f_pt is not None:
                v_arm = f_pt - u_pt
                horiz_len = math.hypot(v_arm.x, v_arm.y)
                if horiz_len > 1e-4 or abs(v_arm.z) > 1e-4:
                    arm_angles.append(math.degrees(math.atan2(v_arm.z, max(horiz_len, 1e-5))))
                if h_pt is not None:
                    v_fore = h_pt - f_pt
                    bend = _vec_angle_deg(v_arm, v_fore)
                    if bend is not None:
                        elbow_angles.append(bend)

        if arm_angles:
            upper_arm_deg = round(sum(arm_angles) / len(arm_angles), 2)
        if elbow_angles:
            elbow_deg = round(sum(elbow_angles) / len(elbow_angles), 2)

        # Бёдра (отвод наружу от вертикали -Z)
        tl = _find_armature_bone_world(armature_obj, ("thigh_l", "l_thigh", "lThighBend", "lThigh"))
        cl = _find_armature_bone_world(armature_obj, ("calf_l", "l_shin", "lShin"))
        tr = _find_armature_bone_world(armature_obj, ("thigh_r", "r_thigh", "rThighBend", "rThigh"))
        cr = _find_armature_bone_world(armature_obj, ("calf_r", "r_shin", "rShin"))

        splay_angles: list[float] = []
        for t_pt, c_pt in ((tl, cl), (tr, cr)):
            if t_pt is not None and c_pt is not None:
                v_leg = c_pt - t_pt
                if abs(v_leg.z) > 1e-4:
                    splay_angles.append(math.degrees(math.atan2(abs(v_leg.x), abs(v_leg.z))))
        if splay_angles:
            thigh_splay_deg = round(sum(splay_angles) / len(splay_angles), 2)

    deviations: dict[str, float] = {}
    pose_ok = True
    if upper_arm_deg is not None:
        dev_arm = round(upper_arm_deg - ZOI_REF_UPPER_ARM_DOWN_DEG, 2)
        deviations["upperArmDownDeg"] = dev_arm
        if abs(dev_arm) > ZOI_TOL_UPPER_ARM_DEG:
            pose_ok = False
    if elbow_deg is not None:
        dev_elbow = round(elbow_deg - ZOI_REF_ELBOW_BEND_DEG, 2)
        deviations["elbowForwardBendDeg"] = dev_elbow
        if abs(dev_elbow) > ZOI_TOL_ELBOW_DEG:
            pose_ok = False
    if thigh_splay_deg is not None:
        dev_thigh = round(thigh_splay_deg - ZOI_REF_THIGH_SPLAY_DEG, 2)
        deviations["thighOutwardSplayDeg"] = dev_thigh
        if abs(dev_thigh) > ZOI_TOL_THIGH_DEG:
            pose_ok = False

    height_ok = (ZOI_HEIGHT_MIN_CM <= total_height_cm <= ZOI_HEIGHT_MAX_CM) if total_height_cm > 1.0 else False
    grounded_at_zero = abs(min_z_cm - heel_offset_cm) <= 1.0 or abs(min_z_cm) <= 1.0

    return {
        "totalHeightCm": total_height_cm,
        "expectedHeightMinCm": ZOI_HEIGHT_MIN_CM,
        "expectedHeightMaxCm": ZOI_HEIGHT_MAX_CM,
        "heightWithinZoiRange": height_ok,
        "skeletonHeadHeightCm": skel_head_cm,
        "pelvisHeightCm": pelvis_head_cm,
        "upperArmDownDeg": upper_arm_deg,
        "elbowForwardBendDeg": elbow_deg,
        "thighOutwardSplayDeg": thigh_splay_deg,
        "aPoseDeviationsDeg": deviations,
        "aPoseMatchesZoi": pose_ok,
        "minZCm": min_z_cm,
        "heelOffsetCm": round(float(heel_offset_cm), 3),
        "groundedAtZero": grounded_at_zero,
    }


def apply_heel_offset_grounding(
    armature_obj: bpy.types.Object | None,
    meshes: list[bpy.types.Object],
    heel_offset_cm: float,
    auto_ground: bool = False,
) -> float:
    """
    Применяет выравнивание по полу/каблуку (heelOffsetCm) с сохранением корневой кости root в (0,0,0):
    - при auto_ground выравнивает нижнюю границу мешей к Z=0 (или Z=heel_offset_cm для обуви без рига);
    - при heel_offset_cm != 0 у скелетного персонажа поднимает таз/меши без смещения 'root'.
    """
    visible_meshes = [m for m in meshes if not m.name.startswith("UCX_")]
    if not visible_meshes:
        return 0.0

    cur_min_z = min(
        min((m.matrix_world @ Vector(c)).z for c in m.bound_box)
        for m in visible_meshes
    )

    shift_z = 0.0
    if auto_ground:
        target_floor = float(heel_offset_cm) if armature_obj is None else 0.0
        shift_z = target_floor - cur_min_z
    elif abs(heel_offset_cm) > 1e-4 and armature_obj is not None:
        shift_z = float(heel_offset_cm)

    if abs(shift_z) <= 1e-4:
        return 0.0

    if armature_obj is None:
        for m in visible_meshes:
            m.location.z += shift_z
            apply_object_transforms(m, location=True, rotation=False, scale=False)
        log(f"Grounding / HeelOffset (Static/Mesh): сдвиг Z={shift_z:+.2f} см (MinZ {cur_min_z:.2f} -> {cur_min_z + shift_z:.2f}).")
        return round(shift_z, 3)

    # Для скелета оставляем root в (0,0,0), смещая меши и тазовую цепочку (pelvis/hip) в Edit Mode
    activate_object(armature_obj)
    bpy.ops.object.mode_set(mode="EDIT")
    root_eb = armature_obj.data.edit_bones.get("root")
    for eb in armature_obj.data.edit_bones:
        if eb.name == "root":
            eb.head = Vector((0.0, 0.0, 0.0))
            if (eb.tail - eb.head).length < 1e-4:
                eb.tail = Vector((0.0, 0.0, 10.0))
            continue
        eb.head.z += shift_z
        eb.tail.z += shift_z
    bpy.ops.object.mode_set(mode="OBJECT")

    for m in visible_meshes:
        m.location.z += shift_z
        apply_object_transforms(m, location=True, rotation=False, scale=False)

    log(f"HeelOffset / Grounding (Skeleton): сдвиг +{shift_z:.2f} см при фиксированном root=(0,0,0).")
    return round(shift_z, 3)


def build_mod_descriptor_payload(
    manifest: dict,
    posture_metrics: dict,
    material_slots: list[str],
    meshes: list[bpy.types.Object],
    fbx_path: Path,
) -> dict:
    clean_name = re.sub(r"[^A-Za-z0-9_\-]+", "_", str(manifest.get("assetName", "ModKit_Asset")).strip()) or "ModKit_Asset"
    ucx_names = sorted({m.name for m in meshes if m.name.startswith("UCX_")})
    return {
        "schemaVersion": "1.0",
        "modId": f"hub_{clean_name.lower()}",
        "displayName": str(manifest.get("assetName", clean_name)),
        "cleanAssetName": clean_name,
        "assetType": str(manifest.get("assetType", "Clothing")),
        "targetSkeleton": str(manifest.get("targetSkeleton", "InzoiBase")),
        "entryFbx": fbx_path.name,
        "texturesDir": "Textures",
        "coordinateSystem": {
            "upAxis": "+Z",
            "forwardAxis": "+X",
            "unitScaleCm": 1.0,
            "normalFormat": "DirectX",
        },
        "zoiSpec": posture_metrics,
        "materialSlots": material_slots,
        "ucxCollisionMeshes": ucx_names,
    }


# ---------------------------------------------------------------------------
# Нормализация слотов материалов (ModKit требует латиницу без пробелов)
# ---------------------------------------------------------------------------

def sanitize_material_slots(meshes: list[bpy.types.Object]) -> list[str]:
    collected_slots: list[str] = []
    for mesh_obj in meshes:
        if mesh_obj.name.startswith("UCX_"):
            continue
        for slot in mesh_obj.material_slots:
            mat = slot.material
            if mat is None:
                continue
            clean = re.sub(r"[^A-Za-z0-9_]+", "_", mat.name.strip()).strip("_")
            if not clean:
                clean = "Material_Main"
            if not clean.startswith("MI_"):
                clean = f"MI_{clean}"
            if mat.name != clean:
                mat.name = clean
            if clean not in collected_slots:
                collected_slots.append(clean)
    return collected_slots


def extract_and_save_material_specs(job_dir: Path, meshes: list[bpy.types.Object]) -> str:
    """
    Собирает параметры Principled BSDF для каждого слота материалов и сохраняет materials_spec.json,
    чтобы Unreal Engine 5 и Unity могли автоматически собрать PBR-материалы без ручной настройки.
    """
    specs: list[dict] = []
    seen: set[str] = set()

    def _safe_float(node, name: str, default: float) -> float:
        sock = node.inputs.get(name) if node else None
        if sock is None:
            return default
        try:
            return round(float(sock.default_value), 4)
        except Exception:
            return default

    def _safe_rgba(node, name: str, default: list[float]) -> list[float]:
        sock = node.inputs.get(name) if node else None
        if sock is None:
            return default
        try:
            val = list(sock.default_value)
            return [round(float(x), 4) for x in val[:4]]
        except Exception:
            return default

    for mesh_obj in meshes:
        if mesh_obj.name.startswith("UCX_"):
            continue
        for slot in mesh_obj.material_slots:
            mat = slot.material
            if mat is None or mat.name in seen:
                continue
            seen.add(mat.name)

            bsdf = None
            if getattr(mat, "use_nodes", False) and mat.node_tree:
                for n in mat.node_tree.nodes:
                    if n.type == "BSDF_PRINCIPLED":
                        bsdf = n
                        break

            alpha_val = _safe_float(bsdf, "Alpha", 1.0)
            alpha_linked = bool(bsdf and bsdf.inputs.get("Alpha") and bsdf.inputs["Alpha"].is_linked)
            lower_name = mat.name.lower()
            alpha_mode = "OPAQUE"
            if alpha_linked or alpha_val < 0.99 or any(k in lower_name for k in ("hair", "lash", "brow", "glass", "cornea", "lace", "transparent")):
                alpha_mode = "BLEND" if any(k in lower_name for k in ("glass", "cornea", "water")) else "MASK"

            em_strength = _safe_float(bsdf, "Emission Strength", 0.0)
            if em_strength == 0.0 and bsdf and bsdf.inputs.get("Emission") is not None:
                # Blender 3.x compatibility fallback
                em_rgba = _safe_rgba(bsdf, "Emission", [0.0, 0.0, 0.0, 1.0])
                if any(c > 0.01 for c in em_rgba[:3]):
                    em_strength = 1.0
            else:
                em_rgba = _safe_rgba(bsdf, "Emission Color", [0.0, 0.0, 0.0, 1.0])

            specs.append({
                "name": mat.name,
                "baseColor": _safe_rgba(bsdf, "Base Color", [0.8, 0.8, 0.8, 1.0]),
                "metallic": _safe_float(bsdf, "Metallic", 0.0),
                "roughness": _safe_float(bsdf, "Roughness", 0.5),
                "specular": _safe_float(bsdf, "Specular IOR Level", _safe_float(bsdf, "Specular", 0.5)),
                "emissionColor": em_rgba,
                "emissionStrength": em_strength,
                "alpha": alpha_val,
                "alphaMode": alpha_mode,
            })

    if not specs:
        return ""

    spec_path = job_dir / "materials_spec.json"
    save_json(spec_path, {"materials": specs})
    log(f"Сохранена спецификация материалов ({len(specs)} шт.): {spec_path.name}")
    return str(spec_path)


# ---------------------------------------------------------------------------
# Рендер 2–3 превью-скриншотов для VLM-инспектора (LocalAiService)
# ---------------------------------------------------------------------------

def render_vlm_previews(job_dir: Path, meshes: list[bpy.types.Object]) -> list[str]:
    if not meshes:
        return []

    previews_dir = job_dir / "Previews"
    previews_dir.mkdir(parents=True, exist_ok=True)

    # Скрываем UCX_-коллизии при рендере превью
    hidden_ucx = []
    visible_meshes = []
    for m in meshes:
        if m.name.startswith("UCX_"):
            hidden_ucx.append((m, m.hide_render))
            m.hide_render = True
        else:
            visible_meshes.append(m)

    if not visible_meshes:
        visible_meshes = meshes

    # Вычисляем общий bounding box сцены
    all_pts = []
    for m in visible_meshes:
        all_pts.extend([m.matrix_world @ Vector(c) for c in m.bound_box])

    min_v = Vector((min(p.x for p in all_pts), min(p.y for p in all_pts), min(p.z for p in all_pts)))
    max_v = Vector((max(p.x for p in all_pts), max(p.y for p in all_pts), max(p.z for p in all_pts)))
    center = (min_v + max_v) * 0.5
    radius = max((max_v - min_v).length * 0.5, 25.0)
    dist = radius * 2.15

    scene = bpy.context.scene
    # Выбираем доступный рендерер (Workbench идеален и стабилен в --background без проблем с VRAM)
    if "BLENDER_WORKBENCH" in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items.keys():
        scene.render.engine = "BLENDER_WORKBENCH"
    else:
        scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items.keys() else "BLENDER_EEVEE"

    scene.render.resolution_x = 896
    scene.render.resolution_y = 896
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"

    # Настройка базового освещения и камеры
    cam_data = bpy.data.cameras.new("HubVlmCamera")
    cam_data.clip_start = 0.5
    cam_data.clip_end = max(5000.0, dist * 10.0)
    cam_obj = bpy.data.objects.new("HubVlmCamera", cam_data)
    bpy.context.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    light_data = bpy.data.lights.new("HubVlmKeyLight", type="SUN")
    light_data.energy = 2.5
    light_obj = bpy.data.objects.new("HubVlmKeyLight", light_data)
    light_obj.rotation_euler = Euler((math.radians(55.0), 0.0, math.radians(-35.0)), "XYZ")
    bpy.context.collection.objects.link(light_obj)

    view_angles = [
        ("preview_front.png", Vector((0.0, -dist, radius * 0.15))),
        ("preview_34.png", Vector((dist * 0.65, -dist * 0.75, radius * 0.35))),
        ("preview_back.png", Vector((0.0, dist, radius * 0.15))),
    ]

    rendered_paths: list[str] = []
    for filename, offset in view_angles:
        cam_pos = center + offset
        cam_obj.location = cam_pos
        direction_vec = (center - cam_pos).normalized()
        cam_obj.rotation_euler = direction_vec.to_track_quat("-Z", "Y").to_euler()

        out_path = previews_dir / filename
        scene.render.filepath = str(out_path)
        try:
            bpy.ops.render.render(write_still=True)
            if out_path.exists():
                rendered_paths.append(str(out_path))
        except Exception as exc:
            log(f"Предупреждение при рендере превью {filename}: {exc}")

    # Удаляем служебную камеру и свет, возвращаем видимость UCX
    bpy.data.objects.remove(cam_obj, do_unlink=True)
    bpy.data.objects.remove(light_obj, do_unlink=True)
    for m, prev in hidden_ucx:
        m.hide_render = prev

    log(f"Создано VLM-превью: {len(rendered_paths)} шт.")
    return rendered_paths


# ---------------------------------------------------------------------------
# Основной конвейер обработки manifest.json
# ---------------------------------------------------------------------------

def main() -> int:
    manifest_path = get_manifest_path()
    manifest = load_json(manifest_path)

    job_dir = manifest_path.parent
    operation = os.environ.get("HUB_OPERATION", "import_and_process").strip()
    mode = os.environ.get("HUB_MODE", "Auto").strip()
    direction = str(manifest.get("direction", "ToModKit"))
    asset_type = str(manifest.get("assetType", "Clothing"))
    rigging_opts = manifest.get("riggingOptions", {})
    max_influences = int(rigging_opts.get("maxBoneInfluencesPerVertex", 4))
    target_fps = int(rigging_opts.get("targetAnimationFps", 30))

    bone_mapping_path = Path(manifest.get("boneMappingPath", ""))
    if not bone_mapping_path.exists():
        bone_mapping_path = Path(__file__).resolve().parent.parent / "bone_mapping.json"
    if not bone_mapping_path.exists():
        raise FileNotFoundError(f"Файл bone_mapping.json не найден: {bone_mapping_path}")

    mapping_doc = load_json(bone_mapping_path)

    fbx_path = Path(manifest["fbxFilePath"])
    if not fbx_path.exists():
        if operation == "export" and mode == "Manual":
            log(f"Режим Manual Export: исходный FBX еще не создан ({fbx_path}). Открыта пустая сцена.")
            return 0
        raise FileNotFoundError(f"Рабочий FBX не найден: {fbx_path}")

    clear_scene()
    imported = import_fbx_blender(fbx_path, use_anim=(asset_type == "Animation"))
    ensure_centimeter_scale(imported)

    armatures = get_armatures()
    meshes = get_meshes()
    primary_armature = armatures[0] if armatures else None

    mapping_profile, profile_key = resolve_active_mapping_profile(mapping_doc, manifest, direction, primary_armature)
    log(f"Активный профиль маппинга: {profile_key} ({direction}).")

    # В GUI Manual-режиме загружаем сцену и выходим, не закрывая окно Blender
    if mode == "Manual" and not bpy.app.background:
        if asset_type in ("Clothing", "Hair") and direction != "ToDaz":
            ref_body = pick_zoi_reference_body(manifest)
            if ref_body is not None:
                ref_objs = import_fbx_blender(ref_body, use_anim=False)
                for obj in ref_objs:
                    obj.display_type = "WIRE"
                    obj.hide_select = True
        log(f"Manual режим: сцена загружена. После правки экспортируйте FBX в {fbx_path}.")
        return 0

    target_skeleton = str(manifest.get("targetSkeleton", "InzoiBase"))
    target_gen_key = normalize_genesis_profile_key(target_skeleton)
    is_cross_gen = is_genesis_skeleton_key(profile_key) and target_gen_key is not None and target_gen_key in mapping_doc.get("profiles", {})
    export_morphs = bool(rigging_opts.get("exportMorphs", False))
    preserve_custom_proportions = bool(rigging_opts.get("preserveCustomProportions", False))
    heel_offset_cm = float(rigging_opts.get("heelOffsetCm", manifest.get("heelOffsetCm", 0.0)) or 0.0)
    auto_ground = bool(rigging_opts.get("autoGroundFloor", False))
    is_unpack_op = (operation == "unpack_modkit")

    # Применяем отложенные модификаторы перед обработкой геометрии и весов (кроме случаев сохранения Shape Keys)
    if not export_morphs:
        for m in meshes:
            apply_all_mesh_modifiers_except_armature(m)

    # При обратном разборе из ModKit (unpack_modkit или ToDaz с UCX) убираем коллизии UCX_*
    if (is_unpack_op or direction == "ToDaz") and not bool(rigging_opts.get("keepUcxCollisions", False)):
        strip_ucx_collision_meshes(meshes)
        meshes = get_meshes()

    # 1. Выравниваем сцену в Z-Up для всех промежуточных операций (поза, рост, каблук, перенос весов)
    # Финальный разворот Z-Up -> Y-Up (ToDaz) выполняется строго перед экспортом DAZ FBX.
    align_coordinate_axes("ToModKit", primary_armature, meshes, mapping_profile)

    # 2. Обработка StaticProp vs Skeletal (Clothing / Hair / Character / Animation / Genesis <-> Genesis)
    if asset_type == "StaticProp":
        if not is_unpack_op and direction != "ToDaz":
            process_static_prop_geometry(meshes, str(manifest.get("aiDirectives", {}).get("userPrompt", "")))
        manifest["unmappedBones"] = []
    elif is_cross_gen:
        target_gen_profile = mapping_doc["profiles"][target_gen_key]
        if primary_armature is not None:
            apply_a_pose_correction(
                primary_armature,
                meshes,
                mapping_profile,
                "GenesisToGenesis",
                asset_type,
                target_profile=target_gen_profile,
            )

        effective_map = get_cross_genesis_bone_map(
            mapping_profile,
            target_gen_profile,
            rigging_opts,
            same_profile=(profile_key == target_gen_key),
        )
        utility_bones = set(mapping_profile.get("toDaz", {}).get("nonDeformingUtilityBones", []))

        unmapped_all: set[str] = set()
        for m in meshes:
            unmapped_mesh = merge_vertex_groups_on_mesh(m, effective_map, utility_bones, max(max_influences, 8))
            unmapped_all.update(unmapped_mesh)

        if primary_armature is not None:
            unmapped_arm = remap_armature_bones(
                primary_armature,
                effective_map,
                "GenesisToGenesis",
                target_gen_profile,
                utility_bones,
                target_daz_arm_name=target_gen_key,
            )
            unmapped_all.update(unmapped_arm)

        manifest["unmappedBones"] = sorted(unmapped_all)
    else:
        # Коррекция дельты T/A-позы из выбранного профиля (G1/G2/G3/G8/G9 <-> InzoiBase/UE5)
        if primary_armature is not None and not export_morphs:
            apply_a_pose_correction(primary_armature, meshes, mapping_profile, direction, asset_type)

        # Обратное масштабирование роста InzoiBase -> DAZ при обратном переносе (ToDaz)
        if direction == "ToDaz" and not preserve_custom_proportions:
            coord_cfg = mapping_profile.get("coordinateSystem", {})
            daz_scale = float(coord_cfg.get("uniformHeightScaleToDaz", 1.0593))
            if abs(daz_scale - 1.0) > 5e-3:
                log(f"Обратное масштабирование роста InzoiBase -> DAZ: {daz_scale:.4f}.")
                if primary_armature is not None:
                    primary_armature.scale = primary_armature.scale * daz_scale
                    apply_object_transforms(primary_armature, location=False, rotation=False, scale=True)
                for m in meshes:
                    if m.parent != primary_armature:
                        m.scale = m.scale * daz_scale
                    apply_object_transforms(m, location=False, rotation=False, scale=True)

        # Авто-посадка одежды по референсу Zoi (ToModKit и только для целевого скелета InzoiBase)
        if direction != "ToDaz" and target_skeleton == "InzoiBase" and asset_type in ("Clothing", "Hair"):
            ref_body = pick_zoi_reference_body(manifest)
            if ref_body is not None:
                autofit_clothing_to_zoi_reference(
                    meshes,
                    primary_armature,
                    ref_body,
                    mapping_profile,
                    max_influences,
                    preserve_custom_proportions=preserve_custom_proportions,
                )
                armatures = get_armatures()
                primary_armature = armatures[0] if armatures else None

        # Слияние весов и перестройка скелета по bone_mapping.json v3.0.0
        effective_map = get_effective_bone_map(mapping_profile, direction, rigging_opts, mapping_doc, target_skeleton)
        if bool(rigging_opts.get("exportAnatomicalMeshes", False)):
            append_anatomical_bone_fallbacks(effective_map, primary_armature, meshes, direction)
        utility_bones = (
            set(mapping_profile.get("toDaz", {}).get("nonDeformingUtilityBones", []))
            if direction == "ToDaz"
            else set()
        )

        unmapped_all: set[str] = set()
        for m in meshes:
            unmapped_mesh = merge_vertex_groups_on_mesh(m, effective_map, utility_bones, max_influences)
            unmapped_all.update(unmapped_mesh)

        if primary_armature is not None:
            if target_skeleton == "UnityHumanoid" and direction != "ToDaz":
                # Для Unity корневая кость Humanoid — Hips (без обертки root)
                unmapped_arm = remap_armature_bones(primary_armature, effective_map, "ToDaz", mapping_profile, utility_bones)
                primary_armature.name = str(manifest.get("assetName", "UnityCharacter") or "UnityCharacter")
            else:
                unmapped_arm = remap_armature_bones(primary_armature, effective_map, direction, mapping_profile, utility_bones)
            unmapped_all.update(unmapped_arm)

        manifest["unmappedBones"] = sorted(unmapped_all)

    # 2b. Смещение каблука (heelOffsetCm) / заземление пола и замер Zoi роста + углов A-позы (строго в Z-Up)
    ground_shift_cm = 0.0
    if abs(heel_offset_cm) > 1e-4 or auto_ground:
        ground_shift_cm = apply_heel_offset_grounding(primary_armature, meshes, heel_offset_cm, auto_ground=auto_ground)

    zoi_posture_metrics = measure_zoi_posture_and_heel(primary_armature, meshes, heel_offset_cm=heel_offset_cm)
    zoi_posture_metrics["groundShiftAppliedCm"] = ground_shift_cm
    manifest["zoiPostureMetrics"] = zoi_posture_metrics
    save_json(job_dir / "zoi_posture_metrics.json", zoi_posture_metrics)
    log(
        f"Zoi QA (Z-Up): height={zoi_posture_metrics['totalHeightCm']}cm "
        f"(ok={zoi_posture_metrics['heightWithinZoiRange']}), "
        f"aPoseOk={zoi_posture_metrics['aPoseMatchesZoi']}, "
        f"minZ={zoi_posture_metrics['minZCm']}cm, heel={heel_offset_cm}cm."
    )

    # 3. Анимация: ресемплинг FPS (30 fps) и удаление мешей для целевого Animation FBX
    if asset_type == "Animation":
        bpy.context.scene.render.fps = target_fps
        if direction != "ToDaz" and not is_cross_gen:
            for m in list(get_meshes()):
                bpy.data.objects.remove(m, do_unlink=True)
            meshes = []

    # 4. Санитизация слотов материалов и экспорт спецификации Principled BSDF (materials_spec.json)
    if direction == "ToDaz" or is_unpack_op:
        # При обратном переносе в Blender/DAZ не навязываем префикс MI_
        manifest["materialSlots"] = [
            s.material.name
            for m in meshes if not m.name.startswith("UCX_")
            for s in m.material_slots if s.material is not None
        ]
    else:
        manifest["materialSlots"] = sanitize_material_slots(meshes)
    manifest["materialSpecsPath"] = extract_and_save_material_specs(job_dir, meshes)

    # Сохраняем дескриптор мода для ModKit (при ToModKit)
    if direction != "ToDaz" and not is_cross_gen and target_skeleton == "InzoiBase":
        descriptor_payload = build_mod_descriptor_payload(manifest, zoi_posture_metrics, manifest["materialSlots"], meshes, fbx_path)
        descriptor_path = job_dir / "mod_descriptor.json"
        save_json(descriptor_path, descriptor_payload)
        manifest["modDescriptorPath"] = str(descriptor_path)

    # 5. Рендер 2–3 превью-скриншотов для VLM-инспектора (LocalAiService)
    if meshes:
        manifest["previewRenders"] = render_vlm_previews(job_dir, meshes)

    # 6. Финальный разворот осей (для ToDaz -> Y-Up) и экспорт FBX обратно в current.fbx
    is_anim = asset_type == "Animation"
    if direction == "ToDaz" or is_cross_gen:
        target_daz_prof = mapping_doc.get("profiles", {}).get(target_gen_key, mapping_profile) if target_gen_key else mapping_profile
        align_coordinate_axes("ToDaz", primary_armature, meshes, target_daz_prof)
        export_fbx_for_daz(fbx_path, export_anim=is_anim, use_selection=False)
    elif target_skeleton == "UnityHumanoid":
        export_fbx_for_unity(fbx_path, export_anim=is_anim, bake_anim=is_anim, use_selection=False, use_mesh_modifiers=False)
    else:
        export_fbx_for_ue5(fbx_path, export_anim=is_anim, bake_anim=is_anim, use_selection=False)

    # Сохраняем обновленный manifest.json
    save_json(manifest_path, manifest)
    log("Обработка в Blender завершена успешно.")
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except Exception as exc:
        print(f"[blender_worker FATAL] {exc}", file=sys.stderr, flush=True)
        sys.exit(1)
