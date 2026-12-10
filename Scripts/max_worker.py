"""
Universal 3D Hub — 3ds Max 2024 CLI Batch Worker (Этап 3)
Запускается через 3dsmaxbatch.exe (Auto режим).

Команда запуска из C# (MaxAdapter):
  3dsmaxbatch.exe "Scripts/max_worker.py"
"""

import json
import os
import re
import sys
from pathlib import Path

import pymxs

rt = pymxs.runtime


def log(msg: str) -> None:
    print(f"[max_worker] {msg}", flush=True)


def get_manifest_path() -> Path:
    env_path = os.environ.get("HUB_MANIFEST_PATH", "").strip()
    if env_path:
        return Path(env_path)

    for arg in sys.argv[1:]:
        if arg.lower().endswith(".json") and Path(arg).exists():
            return Path(arg)

    local_app_data = os.environ.get("LOCALAPPDATA", "")
    if local_app_data:
        marker = Path(local_app_data) / "Universal3DHub" / "active_manifest.txt"
        if marker.exists():
            text = marker.read_text(encoding="utf-8").strip()
            if text:
                return Path(text)

    raise RuntimeError("Не найден путь к manifest.json (HUB_MANIFEST_PATH).")


def setup_ue5_units() -> None:
    rt.units.DisplayType = rt.Name("Metric")
    rt.units.MetricType = rt.Name("Centimeters")
    rt.units.SystemType = rt.Name("Centimeters")
    rt.units.SystemScale = 1.0


def import_fbx_max(fbx_path: Path) -> None:
    setup_ue5_units()
    rt.FBXImporterSetParam("Mode", rt.Name("create"))
    rt.FBXImporterSetParam("ScaleConversion", False)
    rt.FBXImporterSetParam("ScaleFactor", 1.0)
    rt.FBXImporterSetParam("SmoothingGroups", True)
    rt.FBXImporterSetParam("Skin", True)
    rt.FBXImporterSetParam("Animation", True)
    rt.FBXImporterSetParam("UpAxis", rt.Name("Z"))
    rt.importFile(str(fbx_path), rt.Name("noPrompt"), using=rt.FBXIMP)


def export_fbx_max(fbx_path: Path, export_selected: bool = False, export_animation: bool = False, up_axis: str = "Z") -> None:
    fbx_path.parent.mkdir(parents=True, exist_ok=True)
    rt.FBXExporterSetParam("ASCII", False)
    rt.FBXExporterSetParam("FileVersion", rt.Name("FBX202000"))
    rt.FBXExporterSetParam("ScaleFactor", 1.0)
    rt.FBXExporterSetParam("UpAxis", rt.Name(up_axis))
    rt.FBXExporterSetParam("SmoothingGroups", True)
    rt.FBXExporterSetParam("Tangents", True)  # Обязательно для Unreal Engine / ModKit
    rt.FBXExporterSetParam("Triangulate", False)
    rt.FBXExporterSetParam("Skin", True)
    rt.FBXExporterSetParam("Animation", export_animation)
    rt.FBXExporterSetParam("BakeAnimation", export_animation)
    rt.FBXExporterSetParam("EmbedTextures", False)
    rt.exportFile(str(fbx_path), rt.Name("noPrompt"), selectedOnly=export_selected, using=rt.FBXEXP)


def sanitize_materials_and_collect_slots() -> list[str]:
    slots: list[str] = []
    for mat in rt.sceneMaterials:
        if mat is None:
            continue
        clean = re.sub(r"[^A-Za-z0-9_]+", "_", str(mat.name).strip()).strip("_")
        if not clean:
            clean = "Material_Main"
        if not clean.startswith("MI_"):
            clean = f"MI_{clean}"
        if mat.name != clean:
            mat.name = clean
        if clean not in slots:
            slots.append(clean)
    return slots


def enforce_skin_bone_limit_and_normals(max_influences: int, is_static_prop: bool) -> None:
    geometry_nodes = [obj for obj in rt.objects if rt.superClassOf(obj) == rt.GeometryClass]

    for node in geometry_nodes:
        if str(node.name).startswith("UCX_"):
            continue

        # Проверяем модификатор Skin и ограничиваем количество влияний (UE5 = 4)
        for mod in node.modifiers:
            if rt.classOf(mod) == rt.Skin:
                mod.bone_Limit = max(1, max_influences)

        if is_static_prop:
            # Reset XForm и сглаживание (AutoSmooth) для устранения предупреждений ModKit
            rt.ResetXForm(node)
            rt.collapseStack(node)
            if not any(rt.classOf(m) == rt.Smooth for m in node.modifiers):
                smooth_mod = rt.Smooth()
                smooth_mod.autosmooth = True
                smooth_mod.threshold = 45.0
                rt.addModifier(node, smooth_mod)


def main() -> int:
    manifest_path = get_manifest_path()
    with manifest_path.open("r", encoding="utf-8") as fh:
        manifest = json.load(fh)

    fbx_path = Path(manifest["fbxFilePath"])
    if not fbx_path.exists():
        raise FileNotFoundError(f"Файл FBX не найден для 3ds Max: {fbx_path}")

    direction = str(manifest.get("direction", "ToModKit"))
    asset_type = str(manifest.get("assetType", "Clothing"))
    rigging_opts = manifest.get("riggingOptions", {})
    max_influences = int(rigging_opts.get("maxBoneInfluencesPerVertex", 4))
    target_fps = int(rigging_opts.get("targetAnimationFps", 30))
    is_anim = asset_type == "Animation"

    rt.resetMaxFile(rt.Name("noPrompt"))
    import_fbx_max(fbx_path)

    rt.frameRate = target_fps
    enforce_skin_bone_limit_and_normals(max_influences, is_static_prop=(asset_type == "StaticProp"))

    slots = sanitize_materials_and_collect_slots()
    if slots:
        manifest["materialSlots"] = slots

    up_axis = "Y" if direction == "ToDaz" else "Z"
    export_fbx_max(fbx_path, export_selected=False, export_animation=is_anim, up_axis=up_axis)

    with manifest_path.open("w", encoding="utf-8") as fh:
        json.dump(manifest, fh, indent=2, ensure_ascii=False)

    log(f"Пакетная обработка 3ds Max завершена: {fbx_path}")
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except Exception as exc:
        print(f"[max_worker FATAL] {exc}", file=sys.stderr, flush=True)
        sys.exit(1)
