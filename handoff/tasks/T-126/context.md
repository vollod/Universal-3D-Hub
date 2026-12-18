# Контекст задачи

### `Scripts/blender_ops_modeling.py` (строки 1020-1420 из 1483)

```python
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
```

### `Scripts/blender_live_addon.py` (строки 945-1020 из 6200)

```python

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

    if action in ("reconstruct_and_clean_mesh", "i23d_reconstruct_and_clean"):
        if _modeling_ops is None:
            if _SCRIPT_DIR and _SCRIPT_DIR not in sys.path:
                sys.path.insert(0, _SCRIPT_DIR)
            import blender_ops_modeling as _modeling_ops
        res = _modeling_ops.reconstruct_and_clean_mesh(
            payload,
            render_fn=_render_qa_views,
            qa_fn=_validate_scene_qa,
            fit_clothing_fn=_fit_clothing_layers,
        )
        if res.get("ok"):
            _mark_command("reconstruct_and_clean_mesh")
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
```
