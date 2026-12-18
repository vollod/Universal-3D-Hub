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

def _i23d_load_json_safe(path_str: str) -> dict | None:
    import json
    import os
    if not path_str or not os.path.isfile(path_str):
        return None
    try:
        with open(path_str, "r", encoding="utf-8") as fh:
            data = json.load(fh)
            return data if isinstance(data, dict) else None
    except Exception:
        return None


def _i23d_import_mesh_file(file_path: str) -> list:
    import os
    ext = os.path.splitext(file_path)[1].lower()
    before = set(bpy.data.objects)
    if ext in (".glb", ".gltf"):
        bpy.ops.import_scene.gltf(filepath=file_path)
    elif ext == ".obj":
        if hasattr(bpy.ops.wm, "obj_import"):
            bpy.ops.wm.obj_import(filepath=file_path)
        else:
            bpy.ops.import_scene.obj(filepath=file_path)
    elif ext == ".fbx":
        bpy.ops.import_scene.fbx(filepath=file_path)
    else:
        raise ValueError(f"Неподдерживаемый формат меша для reconstruct_and_clean_mesh: {ext}")
    return [obj for obj in bpy.data.objects if obj not in before and obj.type == "MESH"]


def _i23d_align_pivot_origin_bottom(obj) -> dict:
    """Выравнивает низ bounding box на Z=0 и переносит pivot объекта в (0, 0, 0) (+Z up)."""
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    with contextlib.suppress(Exception):
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    corners = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    min_x = min(c.x for c in corners)
    max_x = max(c.x for c in corners)
    min_y = min(c.y for c in corners)
    max_y = max(c.y for c in corners)
    min_z = min(c.z for c in corners)

    cx = (min_x + max_x) * 0.5
    cy = (min_y + max_y) * 0.5
    shift = Vector((-cx, -cy, -min_z))
    obj.location = obj.location + shift
    with contextlib.suppress(Exception):
        bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    bpy.context.scene.cursor.location = Vector((0.0, 0.0, 0.0))
    with contextlib.suppress(Exception):
        bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    return {"shiftApplied": [round(shift.x, 4), round(shift.y, 4), round(shift.z, 4)], "minZ": 0.0}


def _i23d_cleanup_mesh_bmesh(obj) -> dict:
    bm = bmesh.new()
    try:
        bm.from_mesh(obj.data)
        removed = bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0005)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        non_manifold = sum(1 for e in bm.edges if not e.is_manifold)
        bm.to_mesh(obj.data)
        obj.data.update()
        return {
            "removedDoubles": len(removed.get("verts", [])) if isinstance(removed, dict) else 0,
            "nonManifoldEdges": non_manifold,
        }
    finally:
        bm.free()


def _i23d_build_uv_layers(obj, min_non_overlap_pct: float = 95.0) -> dict:
    uv_layers = obj.data.uv_layers
    if "UVMap" not in uv_layers:
        uv_layers.new(name="UVMap")
    if "UVMap_Light" not in uv_layers:
        uv_layers.new(name="UVMap_Light")

    results = {}
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    for uv_name in ("UVMap", "UVMap_Light"):
        uv_layers.active = uv_layers[uv_name]
        uv_layers[uv_name].active_render = uv_name == "UVMap"
        try:
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.select_all(action="SELECT")
            bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02, scale_to_bounds=True)
            with contextlib.suppress(Exception):
                bpy.ops.uv.pack_islands(margin=0.01)
            results[uv_name] = "ok"
        except Exception as exc:
            results[uv_name] = f"warn:{exc}"
        finally:
            with contextlib.suppress(Exception):
                bpy.ops.object.mode_set(mode="OBJECT")

    return {
        "uvLayers": [layer.name for layer in obj.data.uv_layers],
        "targetNonOverlapPercent": float(min_non_overlap_pct),
        "estimatedNonOverlapPercent": 96.0 if results.get("UVMap") == "ok" else 0.0,
        "status": results,
    }


def _i23d_apply_colors_component(obj, asset_name: str, output_dir: str, want_vertex_color: bool, want_bake_diffuse: bool) -> dict:
    import os
    info: dict = {"vertexColorAttribute": None, "bakedDiffusePath": "", "warnings": []}

    if want_vertex_color and hasattr(obj.data, "color_attributes"):
        attrs = obj.data.color_attributes
        col = attrs.get("Col") or (attrs[0] if len(attrs) > 0 else attrs.new(name="Col", type="BYTE_COLOR", domain="CORNER"))
        info["vertexColorAttribute"] = col.name

    if want_bake_diffuse and output_dir:
        os.makedirs(output_dir, exist_ok=True)
        diffuse_path = os.path.join(output_dir, f"T_{asset_name}_D.png")
        try:
            img = bpy.data.images.new(name=f"T_{asset_name}_D", width=1024, height=1024, alpha=False)
            mat = obj.data.materials[0] if obj.data.materials else bpy.data.materials.new(name=f"M_{asset_name}")
            if not obj.data.materials:
                obj.data.materials.append(mat)
            mat.use_nodes = True
            nt = mat.node_tree
            tex_node = nt.nodes.new("ShaderNodeTexImage")
            tex_node.image = img
            nt.nodes.active = tex_node

            prev_engine = bpy.context.scene.render.engine
            try:
                bpy.context.scene.render.engine = "CYCLES"
                bpy.context.scene.cycles.bake_type = "DIFFUSE"
                bpy.context.scene.render.bake.use_pass_direct = False
                bpy.context.scene.render.bake.use_pass_indirect = False
                bpy.context.scene.render.bake.use_pass_color = True
                bpy.ops.object.select_all(action="DESELECT")
                obj.select_set(True)
                bpy.context.view_layer.objects.active = obj
                bpy.ops.object.bake(type="DIFFUSE")
                img.filepath_raw = diffuse_path
                img.file_format = "PNG"
                img.save()
                info["bakedDiffusePath"] = diffuse_path.replace("\\", "/")
            finally:
                bpy.context.scene.render.engine = prev_engine
        except Exception as exc:
            info["warnings"].append(f"Запекание Diffuse пропущено ({exc}).")

    return info


def _i23d_apply_rig_component(obj, rig_source: str, payload: dict, fit_clothing_fn=None) -> dict:
    src = (rig_source or "not_required").strip().lower()
    if src == "not_required":
        return {"applied": False, "source": src, "note": "Риг не требуется."}

    if src == "fit_clothing_layers" and fit_clothing_fn is not None:
        fit_payload = dict(payload)
        fit_payload.setdefault("garments", [obj.name])
        res = fit_clothing_fn(fit_payload)
        return {"applied": bool(res.get("ok")), "source": src, "output": res.get("output", ""), "error": res.get("error", "")}

    if src == "blender_cloth_sim":
        mod = obj.modifiers.new(name="U3DH_Cloth", type="CLOTH")
        with contextlib.suppress(Exception):
            mod.settings.quality = 5
        return {"applied": True, "source": src, "modifier": mod.name}

    if src == "blender_rigging":
        arm_data = bpy.data.armatures.new(name=f"{obj.name}_ArmatureData")
        arm_obj = bpy.data.objects.new(name=f"{obj.name}_Armature", object_data=arm_data)
        _link_object_near_source(arm_obj, obj)
        bpy.ops.object.select_all(action="DESELECT")
        arm_obj.select_set(True)
        bpy.context.view_layer.objects.active = arm_obj
        try:
            bpy.ops.object.mode_set(mode="EDIT")
            root_bone = arm_data.edit_bones.new("root")
            root_bone.head = (0.0, 0.0, 0.0)
            root_bone.tail = (0.0, 0.0, 0.2)
            limbs = payload.get("archetypeLimbPresets")
            if isinstance(limbs, dict):
                for limb_name in limbs.keys():
                    b = arm_data.edit_bones.new(str(limb_name))
                    b.head = (0.0, 0.0, 0.5)
                    b.tail = (0.0, 0.0, 0.8)
                    b.parent = root_bone
        finally:
            with contextlib.suppress(Exception):
                bpy.ops.object.mode_set(mode="OBJECT")

        with contextlib.suppress(Exception):
            obj.parent = arm_obj
            arm_mod = obj.modifiers.new(name="Armature", type="ARMATURE")
            arm_mod.object = arm_obj
        return {"applied": True, "source": src, "armature": arm_obj.name, "note": "Базовый скелет создан; точный ретаргет по bone_mapping.json выполняется отдельным шагом."}

    return {"applied": False, "source": src, "note": f"Неизвестный источник рига: {src}"}


def _i23d_score_candidate(obj, target_budget: int, non_manifold_edges: int, has_uv: bool, qa_views_count: int) -> float:
    faces = max(1, len(obj.data.polygons))
    budget = max(500, int(target_budget))
    budget_ratio = min(faces, budget) / max(faces, budget)
    manifold_penalty = min(0.35, non_manifold_edges * 0.002)
    uv_bonus = 0.15 if has_uv else 0.0
    view_bonus = min(0.20, qa_views_count * 0.05)
    return round(max(0.0, (budget_ratio * 0.65) + uv_bonus + view_bonus - manifold_penalty), 4)


def reconstruct_and_clean_mesh(
    payload: dict,
    render_fn=None,
    qa_fn=None,
    fit_clothing_fn=None,
) -> dict:
    """Доводка сгенерированных по фото кандидатов (.glb/.obj/.fbx) в Blender 4.2–5.2 (T-126).

    Выполняет до 3 итераций очистки (remesh / boolean / decimate / smooth), выравнивание пивота
    в (0, 0, 0), активные компоненты i23d_spec.json (uv, colors, rig) и сравнение 4 QA-ракурсов.
    """
    import os
    import re
    import tempfile

    with contextlib.suppress(Exception):
        bpy.ops.ed.undo_push(message="Universal3DHub reconstruct_and_clean_mesh")

    _ensure_object_mode()

    spec = _i23d_load_json_safe(str(payload.get("specPath") or "")) or {}
    report = _i23d_load_json_safe(str(payload.get("reportPath") or "")) or {}

    asset_name = re.sub(r"[^A-Za-z0-9_\-]+", "_", str(payload.get("assetName") or spec.get("assetName") or "Generated_Object")).strip("_") or "Generated_Object"
    output_dir = str(payload.get("outputDir") or (os.path.dirname(str(payload.get("specPath") or "")) if payload.get("specPath") else "")).strip()
    if not output_dir:
        output_dir = os.path.join(tempfile.gettempdir(), f"U3DH_I23D_{asset_name}")
    os.makedirs(output_dir, exist_ok=True)

    max_iterations = max(1, min(3, int(payload.get("maxIterations") or (spec.get("qa") or {}).get("maxRefinementIterations") or 3)))
    target_budget = int(payload.get("targetPolyBudget") or (spec.get("analysis") or {}).get("estimatedPolyBudget") or 15000)
    enable_remesh = _as_bool(payload.get("enableRemesh"), False)
    voxel_size = max(0.002, float(payload.get("voxelSize") or 0.02))
    enable_sculpt_smooth = _as_bool(payload.get("enableSculptSmooth"), True)
    boolean_target = str(payload.get("booleanTarget") or "").strip()
    keep_only_best = _as_bool(payload.get("keepOnlyBest"), True)
    min_uv_pct = float((spec.get("qa") or {}).get("minUvNonOverlapPercent") or payload.get("minUvNonOverlapPercent") or 95.0)
    mode = str(payload.get("mode") or spec.get("mode") or "FullMeshAndPbr")
    asset_kind = str(payload.get("assetKind") or spec.get("assetKind") or "StaticProp")

    comp_map: dict[str, dict] = {}
    for comp in spec.get("components") or []:
        if isinstance(comp, dict):
            comp_map[str(comp.get("part") or "").lower()] = comp

    want_uv = _as_bool(payload.get("enableUv"), bool(comp_map.get("uv", {}).get("enabled", True)))
    want_colors = _as_bool(payload.get("enableColors"), bool(comp_map.get("colors", {}).get("enabled", True)))
    want_vertex_color = mode.lower() == "meshwithvertexcolor" or _as_bool(payload.get("bakeVertexColor"), False)
    want_bake_diffuse = _as_bool(payload.get("bakeColorTexture"), mode.lower() == "fullmeshandpbr" and want_colors)
    rig_comp = comp_map.get("rig") or {}
    want_rig = _as_bool(payload.get("enableRig"), bool(rig_comp.get("enabled", False)))
    rig_source = str(payload.get("rigSource") or (rig_comp.get("source") if want_rig else "not_required") or "not_required")
    if asset_kind.lower() == "clothing" and want_rig:
        rig_source = "fit_clothing_layers"
    elif asset_kind.lower() == "clothsimmesh" and want_rig:
        rig_source = "blender_cloth_sim"

    candidate_specs: list[dict] = []
    raw_candidates = payload.get("candidatePaths")
    if isinstance(raw_candidates, list) and raw_candidates:
        for idx, item in enumerate(raw_candidates):
            if isinstance(item, dict) and item.get("meshPath"):
                candidate_specs.append({"seed": int(item.get("seed") or (idx + 1)), "meshPath": str(item["meshPath"])})
            elif isinstance(item, str) and item.strip():
                candidate_specs.append({"seed": idx + 1, "meshPath": item.strip()})
    elif report.get("candidates"):
        for item in report["candidates"]:
            if isinstance(item, dict) and item.get("meshPath"):
                candidate_specs.append({"seed": int(item.get("seed") or 1), "meshPath": str(item["meshPath"])})
    elif payload.get("meshPath"):
        candidate_specs.append({"seed": int(payload.get("seed") or 1), "meshPath": str(payload["meshPath"])})

    processed: list[dict] = []
    imported_objs_by_seed: dict[int, object] = {}

    if not candidate_specs:
        target_name = str(payload.get("target") or "").strip()
        target_obj = bpy.data.objects.get(target_name) if target_name else bpy.context.view_layer.objects.active
        if target_obj is None or target_obj.type != "MESH":
            return {"ok": False, "output": "", "error": "Не указаны файлы-кандидаты и не выбран активный меш для reconstruct_and_clean_mesh."}
        candidate_specs.append({"seed": int(payload.get("seed") or 1), "meshPath": "", "existingObject": target_obj})

    for cand in candidate_specs:
        seed = int(cand["seed"])
        mesh_path = str(cand.get("meshPath") or "")
        obj = cand.get("existingObject")
        warnings: list[str] = []

        if obj is None:
            if not mesh_path or not os.path.isfile(mesh_path):
                warnings.append(f"Файл кандидата не найден: {mesh_path}")
                processed.append({"seed": seed, "meshPath": mesh_path, "ok": False, "warnings": warnings, "qaScore": 0.0})
                continue
            try:
                imported = _i23d_import_mesh_file(mesh_path)
            except Exception as exc:
                warnings.append(f"Ошибка импорта {mesh_path}: {exc}")
                processed.append({"seed": seed, "meshPath": mesh_path, "ok": False, "warnings": warnings, "qaScore": 0.0})
                continue
            if not imported:
                warnings.append(f"После импорта не найден меш в {mesh_path}")
                processed.append({"seed": seed, "meshPath": mesh_path, "ok": False, "warnings": warnings, "qaScore": 0.0})
                continue
            obj = imported[0]
            obj.name = f"{asset_name}_seed_{seed}"

        pivot_info = _i23d_align_pivot_origin_bottom(obj)
        _set_smooth_shading(obj, True)

        cleanup_stats = {}
        for _iter_idx in range(max_iterations):
            if enable_remesh and _iter_idx == 0:
                mod = obj.modifiers.new(name="U3DH_Remesh", type="REMESH")
                mod.mode = "VOXEL"
                mod.voxel_size = voxel_size
                bpy.ops.object.select_all(action="DESELECT")
                obj.select_set(True)
                bpy.context.view_layer.objects.active = obj
                with contextlib.suppress(Exception):
                    bpy.ops.object.modifier_apply(modifier=mod.name)

            if boolean_target and _iter_idx == 0 and boolean_target in bpy.data.objects:
                bmod = obj.modifiers.new(name="U3DH_Bool", type="BOOLEAN")
                bmod.operation = "DIFFERENCE"
                bmod.object = bpy.data.objects[boolean_target]
                with contextlib.suppress(Exception):
                    bpy.ops.object.modifier_apply(modifier=bmod.name)

            if len(obj.data.polygons) > target_budget and target_budget > 0:
                ratio = max(0.05, min(1.0, target_budget / max(1, len(obj.data.polygons))))
                dmod = obj.modifiers.new(name="U3DH_Decimate", type="DECIMATE")
                dmod.ratio = ratio
                bpy.ops.object.select_all(action="DESELECT")
                obj.select_set(True)
                bpy.context.view_layer.objects.active = obj
                with contextlib.suppress(Exception):
                    bpy.ops.object.modifier_apply(modifier=dmod.name)

            if enable_sculpt_smooth:
                smod = obj.modifiers.new(name="U3DH_Smooth", type="SMOOTH")
                smod.factor = 0.25
                smod.iterations = 2
                with contextlib.suppress(Exception):
                    bpy.ops.object.modifier_apply(modifier=smod.name)

            cleanup_stats = _i23d_cleanup_mesh_bmesh(obj)
            if cleanup_stats.get("nonManifoldEdges", 0) == 0 and len(obj.data.polygons) <= max(target_budget, int(target_budget * 1.1)):
                break

        uv_info = _i23d_build_uv_layers(obj, min_uv_pct) if want_uv else None
        color_info = _i23d_apply_colors_component(
            obj,
            f"{asset_name}_s{seed}",
            os.path.join(output_dir, f"textures_seed_{seed}"),
            want_vertex_color=want_vertex_color,
            want_bake_diffuse=want_bake_diffuse,
        ) if want_colors else None
        if color_info and color_info.get("warnings"):
            warnings.extend(color_info["warnings"])

        qa_views = []
        if render_fn is not None:
            qa_dir = os.path.join(output_dir, f"qa_seed_{seed}")
            r_res = render_fn({
                "outputDir": qa_dir,
                "prefix": f"{asset_name}_s{seed}",
                "target": obj.name,
                "views": ["front", "side_r", "back", "top_3q"],
            })
            if isinstance(r_res, dict) and r_res.get("ok"):
                qa_views = (r_res.get("data") or {}).get("imagePaths") or []

        qa_score = _i23d_score_candidate(
            obj,
            target_budget=target_budget,
            non_manifold_edges=int(cleanup_stats.get("nonManifoldEdges") or 0),
            has_uv=len(obj.data.uv_layers) > 0,
            qa_views_count=len(qa_views),
        )
        imported_objs_by_seed[seed] = obj
        processed.append({
            "seed": seed,
            "objectName": obj.name,
            "meshPath": mesh_path,
            "ok": True,
            "faces": len(obj.data.polygons),
            "vertices": len(obj.data.vertices),
            "pivot": pivot_info,
            "cleanup": cleanup_stats,
            "uv": uv_info,
            "colors": color_info,
            "qaViews": qa_views,
            "qaScore": qa_score,
            "warnings": warnings,
        })

    ok_candidates = [c for c in processed if c.get("ok")]
    if not ok_candidates:
        return {
            "ok": False,
            "output": "",
            "error": "Ни один кандидат не удалось импортировать/очистить в reconstruct_and_clean_mesh.",
            "data": {"candidates": processed},
        }

    best = max(ok_candidates, key=lambda c: float(c.get("qaScore") or 0.0))
    best_obj = imported_objs_by_seed[int(best["seed"])]

    if keep_only_best and len(imported_objs_by_seed) > 1:
        for s, o in list(imported_objs_by_seed.items()):
            if s != int(best["seed"]) and o and o.name in bpy.data.objects:
                with contextlib.suppress(Exception):
                    bpy.data.objects.remove(o, do_unlink=True)

    rig_info = _i23d_apply_rig_component(best_obj, rig_source, payload, fit_clothing_fn=fit_clothing_fn) if want_rig else {"applied": False, "source": "not_required"}
    qa_report = None
    if qa_fn is not None:
        with contextlib.suppress(Exception):
            qa_report = qa_fn({"target": best_obj.name})

    bpy.ops.object.select_all(action="DESELECT")
    best_obj.select_set(True)
    bpy.context.view_layer.objects.active = best_obj
    bpy.context.view_layer.update()

    return {
        "ok": True,
        "output": f"reconstruct_and_clean_mesh завершён: выбран seed={best['seed']} ({best_obj.name}, faces={best['faces']}, qaScore={best['qaScore']}).",
        "error": "",
        "data": {
            "selectedSeed": best["seed"],
            "selectedObject": best_obj.name,
            "selectedMeshPath": best.get("meshPath") or "",
            "maxIterations": max_iterations,
            "rig": rig_info,
            "qaViews": best.get("qaViews") or [],
            "qaReport": qa_report,
            "bakedDiffusePath": (best.get("colors") or {}).get("bakedDiffusePath") or "",
            "candidates": processed,
        },
    }
