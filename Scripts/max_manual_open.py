"""
Universal 3D Hub — 3ds Max 2024 Interactive Manual Script (Этап 3)
Автоматически импортирует текущий WIP-меш из manifest.json и эталонный манекен Zoi
в отдельный замороженный референс-слой при запуске шага 3ds Max в режиме Manual.

Команда запуска из C# (MaxAdapter):
  3dsmax.exe -U PythonHost "Scripts/max_manual_open.py"
"""

import json
import os
import sys
from pathlib import Path

import pymxs

rt = pymxs.runtime


def log(msg: str) -> None:
    print(f"[max_manual_open] {msg}", flush=True)


def get_manifest_path() -> Path:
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

    raise RuntimeError("Не найден путь к manifest.json (HUB_MANIFEST_PATH).")


def setup_ue5_units() -> None:
    rt.units.DisplayType = rt.Name("Metric")
    rt.units.MetricType = rt.Name("Centimeters")
    rt.units.SystemType = rt.Name("Centimeters")
    rt.units.SystemScale = 1.0


def import_fbx_max(fbx_path: Path, mode: str = "create") -> None:
    setup_ue5_units()
    rt.FBXImporterSetParam("Mode", rt.Name(mode))
    rt.FBXImporterSetParam("ScaleConversion", False)
    rt.FBXImporterSetParam("ScaleFactor", 1.0)
    rt.FBXImporterSetParam("SmoothingGroups", True)
    rt.FBXImporterSetParam("Skin", True)
    rt.FBXImporterSetParam("Animation", True)
    rt.FBXImporterSetParam("UpAxis", rt.Name("Z"))
    rt.importFile(str(fbx_path), rt.Name("noPrompt"), using=rt.FBXIMP)


def pick_zoi_reference_body(manifest: dict) -> Path | None:
    ref_cfg = manifest.get("referenceMeshes", {})
    cur_skel = str(manifest.get("currentSkeleton", ""))
    prompt = str(manifest.get("aiDirectives", {}).get("userPrompt", "")).lower()

    is_male = "male" in cur_skel.lower() and "female" not in cur_skel.lower()
    if "male" in prompt and "female" not in prompt:
        is_male = True

    candidate = ref_cfg.get("zoiMaleBodyFbxPath" if is_male else "zoiFemaleBodyFbxPath", "")
    if candidate and Path(candidate).exists():
        return Path(candidate)

    fallback = ref_cfg.get("zoiFemaleBodyFbxPath", "")
    if fallback and Path(fallback).exists():
        return Path(fallback)

    return None


def register_quick_export_helper(fbx_path: Path, is_anim: bool, up_axis: str) -> None:
    escaped = str(fbx_path).replace("\\", "\\\\")
    mxs = f'''
    global HubExportWip
    fn HubExportWip = (
        local refLayer = LayerManager.getLayerFromName "Zoi_Reference_Mannequin"
        if refLayer != undefined do refLayer.on = false
        FBXExporterSetParam "ASCII" false
        FBXExporterSetParam "FileVersion" #FBX202000
        FBXExporterSetParam "ScaleFactor" 1.0
        FBXExporterSetParam "UpAxis" #{up_axis}
        FBXExporterSetParam "SmoothingGroups" true
        FBXExporterSetParam "Tangents" true
        FBXExporterSetParam "Skin" true
        FBXExporterSetParam "Animation" {"true" if is_anim else "false"}
        FBXExporterSetParam "BakeAnimation" {"true" if is_anim else "false"}
        FBXExporterSetParam "EmbedTextures" false
        exportFile "{escaped}" #noPrompt selectedOnly:false using:FBXEXP
        if refLayer != undefined do refLayer.on = true
        format "[Universal3DHub] Экспорт завершен: {escaped}\\n"
    )
    '''
    rt.execute(mxs)


def main() -> int:
    manifest_path = get_manifest_path()
    with manifest_path.open("r", encoding="utf-8") as fh:
        manifest = json.load(fh)

    fbx_path = Path(manifest["fbxFilePath"])
    direction = str(manifest.get("direction", "ToModKit"))
    asset_type = str(manifest.get("assetType", "Clothing"))
    is_anim = asset_type == "Animation"

    setup_ue5_units()

    # 1. Импортируем рабочий WIP FBX
    if fbx_path.exists():
        import_fbx_max(fbx_path, mode="create")
        log(f"Импортирован WIP FBX: {fbx_path}")
    else:
        log(f"Внимание: WIP FBX пока не создан ({fbx_path}).")

    wip_nodes = set(rt.objects)

    # 2. Импортируем эталонный манекен Zoi в отдельный замороженный референс-слой
    ref_body = pick_zoi_reference_body(manifest)
    if ref_body is not None and direction != "ToDaz":
        import_fbx_max(ref_body, mode="merge")
        ref_nodes = [obj for obj in rt.objects if obj not in wip_nodes]
        if ref_nodes:
            ref_layer = rt.LayerManager.getLayerFromName("Zoi_Reference_Mannequin")
            if ref_layer is None:
                ref_layer = rt.LayerManager.newLayerFromName("Zoi_Reference_Mannequin")
            for node in ref_nodes:
                ref_layer.addNode(node)
                node.xray = True
                node.isFrozen = True
            ref_layer.isFrozen = True
            log(f"Эталонный манекен Zoi добавлен в замороженный X-Ray слой 'Zoi_Reference_Mannequin': {ref_body.name}")

    # 3. Выделяем WIP-меш и регистрируем быструю команду HubExportWip()
    if wip_nodes:
        rt.select(list(wip_nodes))
        rt.maxOps.zoomExtents()

    up_axis = "Y" if direction == "ToDaz" else "Z"
    register_quick_export_helper(fbx_path, is_anim=is_anim, up_axis=up_axis)

    log("=================================================================")
    log("Сцена готова к ручной правке (симуляция Cloth / Marvellous / скиннинг).")
    log(f"Для быстрого экспорта выполните в Listener: HubExportWip()")
    log(f"Или сохраните FBX вручную в: {fbx_path}")
    log("Затем нажмите «Продолжить» в окне Universal 3D Hub (WPF).")
    log("=================================================================")
    return 0


if __name__ == "__main__":
    try:
        main()
    except Exception as exc:
        print(f"[max_manual_open FATAL] {exc}", file=sys.stderr, flush=True)
        sys.exit(1)
