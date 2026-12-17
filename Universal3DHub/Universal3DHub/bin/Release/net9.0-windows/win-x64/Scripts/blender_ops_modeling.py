"""
Параметрическое моделирование ИИ-моделью в Blender 4.2–5.2 для Universal 3D Hub (T-012a).

Содержит структурированные операции (совместимые с Blender 4.2–5.2 без устаревшего API автосглаживания)
и с защитой Shape Keys от разрушающих операций топологии / modifier_apply:
  - create_primitive_part
  - edit_mesh_bmesh
  - add_or_apply_modifier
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
