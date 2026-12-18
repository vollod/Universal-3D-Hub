#!/usr/bin/env python3
"""CLI-воркер пакетной генерации 3D-ассетов по фото/скриншоту (Фаза 3, T-125).

Использование:
    python Scripts/i23d_worker.py --spec path/to/i23d_spec.json [--report path/to/i23d_report.json]
                                  [--comfy-url http://127.0.0.1:8188]
                                  [--gradio-url http://127.0.0.1:7861]
                                  [--workflow Scripts/comfyui_image_to_3d_workflow.json]
                                  [--timeout 1800] [--dry-run]

Принципы:
- Только stdlib Python 3 (без жёстких зависимостей от тяжёлых ML-пакетов в оркестраторе).
- Строго двухфазная дисциплина: отказывается запускать генерацию, если spec.status != "approved"
  (кроме режима --dry-run).
- Облачный бэкенд запрещён, если spec.allowCloudBackend != true.
- Пакетный прогон ВСЕХ seeds за один запуск воркера (без пинг-понга с LLM в VRAM).
- Эмитит JSON-строки heartbeat/progress в stdout и всегда записывает i23d_report.json.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import mimetypes
import os
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from datetime import datetime, timezone
from pathlib import Path
from typing import Any


def utc_now_iso() -> str:
    return datetime.now(timezone.utc).isoformat()


def emit_progress(phase: str, percent: float, message: str, seed: int | None = None) -> None:
    payload: dict[str, Any] = {
        "type": "progress",
        "phase": phase,
        "progress": round(max(0.0, min(100.0, percent)), 1),
        "message": message,
        "timestampUtc": utc_now_iso(),
    }
    if seed is not None:
        payload["seed"] = seed
    print(json.dumps(payload, ensure_ascii=False), flush=True)


def compute_sha256(path: Path) -> str:
    if not path.is_file():
        return ""
    h = hashlib.sha256()
    with path.open("rb") as fh:
        for chunk in iter(lambda: fh.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def write_json(path: Path, data: dict[str, Any]) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")


def http_get_json(url: str, timeout: float = 5.0) -> tuple[bool, Any, str]:
    req = urllib.request.Request(url, headers={"Accept": "application/json", "User-Agent": "Universal3DHub-i23d"})
    try:
        with urllib.request.urlopen(req, timeout=timeout) as resp:
            raw = resp.read().decode("utf-8", errors="replace")
            return True, json.loads(raw) if raw.strip() else {}, ""
    except urllib.error.HTTPError as exc:
        return False, None, f"HTTP {exc.code}: {exc.reason}"
    except Exception as exc:  # noqa: BLE001
        return False, None, str(exc)


def http_post_json(url: str, body: dict[str, Any], timeout: float = 30.0) -> tuple[bool, Any, str]:
    data = json.dumps(body).encode("utf-8")
    req = urllib.request.Request(
        url,
        data=data,
        method="POST",
        headers={"Content-Type": "application/json", "Accept": "application/json", "User-Agent": "Universal3DHub-i23d"},
    )
    try:
        with urllib.request.urlopen(req, timeout=timeout) as resp:
            raw = resp.read().decode("utf-8", errors="replace")
            return True, json.loads(raw) if raw.strip() else {}, ""
    except urllib.error.HTTPError as exc:
        detail = ""
        try:
            detail = exc.read().decode("utf-8", errors="replace")[:400]
        except Exception:  # noqa: BLE001
            pass
        return False, None, f"HTTP {exc.code}: {exc.reason} {detail}".strip()
    except Exception as exc:  # noqa: BLE001
        return False, None, str(exc)


def upload_image_comfyui(base_url: str, image_path: Path, timeout: float = 30.0) -> tuple[bool, str, str]:
    boundary = f"----U3DHBoundary{int(time.time() * 1000)}"
    mime_type = mimetypes.guess_type(str(image_path))[0] or "image/png"
    file_bytes = image_path.read_bytes()

    parts = [
        f"--{boundary}\r\n".encode("utf-8"),
        f'Content-Disposition: form-data; name="image"; filename="{image_path.name}"\r\n'.encode("utf-8"),
        f"Content-Type: {mime_type}\r\n\r\n".encode("utf-8"),
        file_bytes,
        b"\r\n",
        f"--{boundary}\r\n".encode("utf-8"),
        b'Content-Disposition: form-data; name="overwrite"\r\n\r\ntrue\r\n',
        f"--{boundary}--\r\n".encode("utf-8"),
    ]
    payload = b"".join(parts)
    url = base_url.rstrip("/") + "/upload/image"
    req = urllib.request.Request(
        url,
        data=payload,
        method="POST",
        headers={"Content-Type": f"multipart/form-data; boundary={boundary}", "User-Agent": "Universal3DHub-i23d"},
    )
    try:
        with urllib.request.urlopen(req, timeout=timeout) as resp:
            data = json.loads(resp.read().decode("utf-8", errors="replace"))
            name = data.get("name") or image_path.name
            subfolder = data.get("subfolder") or ""
            return True, f"{subfolder}/{name}".lstrip("/"), ""
    except Exception as exc:  # noqa: BLE001
        return False, "", str(exc)


def substitute_workflow_tokens(obj: Any, tokens: dict[str, Any]) -> Any:
    if isinstance(obj, dict):
        return {k: substitute_workflow_tokens(v, tokens) for k, v in obj.items() if k != "_meta"}
    if isinstance(obj, list):
        return [substitute_workflow_tokens(v, tokens) for v in obj]
    if isinstance(obj, str) and obj in tokens:
        return tokens[obj]
    return obj


def download_comfy_file(base_url: str, filename: str, subfolder: str, file_type: str, target_path: Path, timeout: float = 60.0) -> bool:
    query = urllib.parse.urlencode({"filename": filename, "subfolder": subfolder, "type": file_type})
    url = f"{base_url.rstrip('/')}/view?{query}"
    try:
        with urllib.request.urlopen(url, timeout=timeout) as resp:
            target_path.parent.mkdir(parents=True, exist_ok=True)
            target_path.write_bytes(resp.read())
            return True
    except Exception:  # noqa: BLE001
        return False


def resolve_effective_seeds(spec: dict[str, Any]) -> list[int]:
    for comp in spec.get("components") or []:
        if str(comp.get("part", "")).lower() == "mesh" and comp.get("enabled", True):
            comp_seeds = comp.get("seeds") or []
            if comp_seeds:
                return [int(s) for s in comp_seeds]
    raw = spec.get("seeds") or []
    if raw:
        return [int(s) for s in raw]
    return [101, 202, 303] if str(spec.get("quality", "draft")).lower() == "best" else [101]


def resolve_rig_source(spec: dict[str, Any]) -> str:
    for comp in spec.get("components") or []:
        if str(comp.get("part", "")).lower() == "rig":
            if not comp.get("enabled", False):
                return "not_required"
            return str(comp.get("source") or "blender_rigging")
    return "not_required"


def build_provenance(
    spec: dict[str, Any],
    backend_kind: str,
    model_name: str,
    model_license: str,
    selected_seed: int,
    ref_sha256: str,
    notes: str = "",
) -> dict[str, Any]:
    ref = spec.get("reference") or {}
    return {
        "backendModel": model_name,
        "backendKind": backend_kind,
        "license": model_license,
        "seed": int(selected_seed),
        "referenceImagePath": str(ref.get("imagePath") or ""),
        "referenceSha256": ref_sha256,
        "generatedAtUtc": utc_now_iso(),
        "quality": str(spec.get("quality") or "draft").lower(),
        "mode": str(spec.get("mode") or "FullMeshAndPbr"),
        "assetKind": str(spec.get("assetKind") or "StaticProp"),
        "exportTarget": str(spec.get("exportTarget") or "Blender"),
        "isStaticPropOutput": True,
        "rigSource": resolve_rig_source(spec),
        "notes": notes,
    }


def make_base_report(spec: dict[str, Any]) -> dict[str, Any]:
    return {
        "schemaVersion": 1,
        "specId": str(spec.get("specId") or ""),
        "jobId": str(spec.get("jobId") or ""),
        "ok": False,
        "error": "",
        "backendUsed": "",
        "modelName": "",
        "modelLicense": "",
        "quality": str(spec.get("quality") or "draft").lower(),
        "selectedSeed": None,
        "selectedMeshPath": "",
        "candidates": [],
        "generatedTextures": {},
        "warnings": [],
        "totalElapsedSeconds": 0.0,
        "completedAtUtc": utc_now_iso(),
        "provenance": None,
    }


def validate_spec_for_execution(spec: dict[str, Any], dry_run: bool) -> list[str]:
    errs: list[str] = []
    status = str(spec.get("status") or "").lower()
    if not dry_run and status != "approved":
        errs.append(
            f"Спека имеет статус '{status}', ожидается 'approved'. Подтвердите план перед запуском воркера."
        )
    backend = str(spec.get("backend") or "auto").lower()
    if backend == "cloud_api" and not bool(spec.get("allowCloudBackend", False)):
        errs.append("Облачный бэкенд запрещён без явного разрешения (allowCloudBackend = true).")

    for comp in spec.get("components") or []:
        if str(comp.get("part", "")).lower() == "rig" and comp.get("enabled", False):
            src = str(comp.get("source") or "").strip().lower()
            if src == "i23d_worker":
                errs.append(
                    "Воркер image-to-3D не создаёт риг напрямую: укажите честный источник для rig (blender_rigging / fit_clothing_layers)."
                )
    return errs


def run_comfyui_batch(
    spec: dict[str, Any],
    base_url: str,
    workflow_path: Path,
    output_dir: Path,
    seeds: list[int],
    ref_path: Path,
    deadline: float,
) -> tuple[bool, list[dict[str, Any]], dict[str, str], list[str], str]:
    warnings: list[str] = []
    if not workflow_path.is_file():
        return False, [], {}, warnings, f"Не найден workflow ComfyUI: {workflow_path}"

    raw_workflow = json.loads(workflow_path.read_text(encoding="utf-8"))
    ok_up, uploaded_name, err_up = upload_image_comfyui(base_url, ref_path)
    if not ok_up:
        return False, [], {}, warnings, f"Не удалось загрузить референс в ComfyUI: {err_up}"

    asset_slug = "".join(ch if ch.isalnum() or ch in ("_", "-") else "_" for ch in str(spec.get("assetName") or "Asset"))
    quality = str(spec.get("quality") or "draft").lower()
    low_vram = bool(spec.get("lowVramMode", True))
    cpu_offload = bool(spec.get("cpuOffload", True))

    candidates: list[dict[str, Any]] = []
    generated_textures: dict[str, str] = {}

    for idx, seed in enumerate(seeds):
        remaining = deadline - time.monotonic()
        if remaining <= 0:
            warnings.append(f"Таймаут достигнут перед seed={seed}.")
            break

        seed_start = time.monotonic()
        pct = 10.0 + (idx / max(1, len(seeds))) * 80.0
        emit_progress("comfyui_seed", pct, f"ComfyUI генерация seed={seed} ({idx + 1}/{len(seeds)})", seed=seed)

        prompt_graph = substitute_workflow_tokens(
            raw_workflow,
            {
                "__IMAGE__": uploaded_name,
                "__SEED__": int(seed),
                "__QUALITY__": quality,
                "__LOW_VRAM__": low_vram,
                "__CPU_OFFLOAD__": cpu_offload,
                "__OUTPUT_PREFIX__": f"{asset_slug}_s{seed}",
            },
        )
        ok_p, p_resp, err_p = http_post_json(f"{base_url.rstrip('/')}/prompt", {"prompt": prompt_graph})
        if not ok_p or not isinstance(p_resp, dict) or "prompt_id" not in p_resp:
            warnings.append(f"ComfyUI /prompt ошибка для seed={seed}: {err_p or p_resp}")
            continue

        prompt_id = str(p_resp["prompt_id"])
        hist_outputs: dict[str, Any] | None = None
        while time.monotonic() < deadline:
            ok_h, h_resp, _ = http_get_json(f"{base_url.rstrip('/')}/history/{prompt_id}", timeout=10.0)
            if ok_h and isinstance(h_resp, dict) and prompt_id in h_resp:
                entry = h_resp[prompt_id] or {}
                hist_outputs = entry.get("outputs") or {}
                break
            emit_progress("comfyui_wait", pct + 2.0, f"Ожидание ComfyUI prompt_id={prompt_id}", seed=seed)
            time.sleep(2.0)

        if hist_outputs is None:
            warnings.append(f"Таймаут ожидания ComfyUI для seed={seed} (prompt_id={prompt_id}).")
            continue

        seed_dir = output_dir / f"seed_{seed}"
        seed_dir.mkdir(parents=True, exist_ok=True)
        mesh_path = ""
        previews: list[str] = []

        for _node_id, node_out in hist_outputs.items():
            if not isinstance(node_out, dict):
                continue
            for item in node_out.get("meshes") or node_out.get("files") or []:
                fname = str(item.get("filename") or "")
                if not fname:
                    continue
                target = seed_dir / fname
                if download_comfy_file(base_url, fname, str(item.get("subfolder") or ""), str(item.get("type") or "output"), target):
                    if not mesh_path and target.suffix.lower() in (".glb", ".obj", ".fbx", ".gltf"):
                        mesh_path = str(target)
            for item in node_out.get("images") or []:
                fname = str(item.get("filename") or "")
                if not fname:
                    continue
                target = seed_dir / fname
                if download_comfy_file(base_url, fname, str(item.get("subfolder") or ""), str(item.get("type") or "output"), target):
                    previews.append(str(target))
                    lower = fname.lower()
                    if ("_d." in lower or "albedo" in lower or "diffuse" in lower) and "D" not in generated_textures:
                        generated_textures["D"] = str(target)

        candidates.append(
            {
                "seed": int(seed),
                "meshPath": mesh_path,
                "previewImages": previews,
                "triangleCount": 0,
                "vertexCount": 0,
                "hasVertexColors": str(spec.get("mode", "")).lower() == "meshwithvertexcolor",
                "hasUv": bool(mesh_path),
                "qaScore": round(1.0 if mesh_path else 0.0, 3),
                "elapsedSeconds": round(time.monotonic() - seed_start, 2),
                "notes": f"prompt_id={prompt_id}" if mesh_path else "Меш не найден в ответах ComfyUI.",
            }
        )

    ok_any = any(c.get("meshPath") for c in candidates)
    err_msg = "" if ok_any else "ComfyUI не вернул ни одного готового 3D-файла (.glb/.obj/.fbx)."
    return ok_any, candidates, generated_textures, warnings, err_msg


def run_gradio_batch(
    spec: dict[str, Any],
    base_url: str,
    seeds: list[int],
    deadline: float,
) -> tuple[bool, list[dict[str, Any]], dict[str, str], list[str], str]:
    warnings: list[str] = []
    ok_cfg, cfg_data, err_cfg = http_get_json(f"{base_url.rstrip('/')}/config", timeout=5.0)
    if not ok_cfg:
        return False, [], {}, warnings, f"Gradio/Pinokio недоступен ({base_url}): {err_cfg}"

    api_hint = ""
    if isinstance(cfg_data, dict):
        api_hint = str(cfg_data.get("title") or cfg_data.get("version") or "gradio")

    # Проверяем наличие endpoints, не выдумывая несовместимую схему запроса.
    warnings.append(
        f"Обнаружен локальный Gradio/Pinokio ({api_hint}), но адаптер конкретного API-метода "
        f"требует настройки под выбранный workflow (seeds={seeds}, remaining={int(max(0, deadline - time.monotonic()))}s)."
    )
    return False, [], {}, warnings, "Gradio/Pinokio обнаружен, настройте ComfyUI workflow или конкретный endpoint Gradio."


def run_dry_run_batch(
    spec: dict[str, Any],
    output_dir: Path,
    seeds: list[int],
) -> tuple[list[dict[str, Any]], dict[str, str]]:
    output_dir.mkdir(parents=True, exist_ok=True)
    candidates: list[dict[str, Any]] = []
    for idx, seed in enumerate(seeds):
        emit_progress("dry_run_seed", 20.0 + (idx / max(1, len(seeds))) * 70.0, f"Dry-run симуляция seed={seed}", seed=seed)
        mesh_stub = output_dir / f"dry_run_seed_{seed}.json"
        write_json(
            mesh_stub,
            {
                "dryRun": True,
                "seed": int(seed),
                "assetName": spec.get("assetName"),
                "lowVramMode": bool(spec.get("lowVramMode", True)),
                "cpuOffload": bool(spec.get("cpuOffload", True)),
                "note": "Тестовый маркер без вызова GPU.",
            },
        )
        candidates.append(
            {
                "seed": int(seed),
                "meshPath": str(mesh_stub),
                "previewImages": [],
                "triangleCount": 0,
                "vertexCount": 0,
                "hasVertexColors": str(spec.get("mode", "")).lower() == "meshwithvertexcolor",
                "hasUv": True,
                "qaScore": round(0.8 + (idx * 0.01), 3),
                "elapsedSeconds": 0.01,
                "notes": "dry-run (GPU не вызывался)",
            }
        )
    return candidates, {}


def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if hasattr(sys.stderr, "reconfigure"):
        sys.stderr.reconfigure(encoding="utf-8", errors="replace")

    parser = argparse.ArgumentParser(description="Universal 3D Hub — локальный воркер image-to-3D")
    parser.add_argument("--spec", required=True, help="Путь к i23d_spec.json")
    parser.add_argument("--report", default="", help="Путь к выходному i23d_report.json")
    parser.add_argument("--comfy-url", default="http://127.0.0.1:8188", help="URL локального ComfyUI")
    parser.add_argument("--gradio-url", default="http://127.0.0.1:7861", help="URL локального Gradio/Pinokio")
    parser.add_argument(
        "--workflow",
        default=str(Path(__file__).resolve().parent / "comfyui_image_to_3d_workflow.json"),
        help="Путь к шаблону workflow ComfyUI",
    )
    parser.add_argument("--timeout", type=int, default=0, help="Таймаут в секундах (по умолчанию из спеки, макс 1800)")
    parser.add_argument("--dry-run", action="store_true", help="Тестовый прогон без обращения к GPU-серверу")
    args = parser.parse_args()

    started = time.monotonic()
    spec_path = Path(args.spec).resolve()
    if not spec_path.is_file():
        print(f"Спека не найдена: {spec_path}", file=sys.stderr)
        return 2

    spec = json.loads(spec_path.read_text(encoding="utf-8"))
    report_path = Path(args.report).resolve() if args.report else spec_path.parent / "i23d_report.json"
    output_dir = spec_path.parent / "candidates"
    report = make_base_report(spec)

    validation_errors = validate_spec_for_execution(spec, args.dry_run)
    if validation_errors:
        report["error"] = " | ".join(validation_errors)
        report["completedAtUtc"] = utc_now_iso()
        write_json(report_path, report)
        emit_progress("error", 0.0, report["error"])
        return 2

    ref_info = spec.get("reference") or {}
    ref_path = Path(str(ref_info.get("imagePath") or ""))
    ref_sha = str(ref_info.get("sha256") or "") or compute_sha256(ref_path)
    seeds = resolve_effective_seeds(spec)
    timeout_s = args.timeout if args.timeout > 0 else int(spec.get("timeoutSeconds") or 1800)
    timeout_s = max(60, min(1800, timeout_s))
    deadline = started + timeout_s

    emit_progress(
        "start",
        5.0,
        f"Старт пакетной генерации: seeds={seeds}, low_vram={spec.get('lowVramMode', True)}, cpu_offload={spec.get('cpuOffload', True)}",
    )

    if args.dry_run:
        candidates, textures = run_dry_run_batch(spec, output_dir, seeds)
        best = max(candidates, key=lambda c: float(c.get("qaScore") or 0.0)) if candidates else None
        report["ok"] = bool(candidates)
        report["backendUsed"] = "dry_run"
        report["modelName"] = "dry_run_validator"
        report["modelLicense"] = "MIT"
        report["candidates"] = candidates
        report["generatedTextures"] = textures
        report["selectedSeed"] = best["seed"] if best else None
        report["selectedMeshPath"] = best["meshPath"] if best else ""
        report["totalElapsedSeconds"] = round(time.monotonic() - started, 2)
        report["completedAtUtc"] = utc_now_iso()
        if best:
            report["provenance"] = build_provenance(
                spec,
                backend_kind="dry_run",
                model_name="dry_run_validator",
                model_license="MIT",
                selected_seed=int(best["seed"]),
                ref_sha256=ref_sha,
                notes="Dry-run проверка схемы без GPU.",
            )
        write_json(report_path, report)
        emit_progress("done", 100.0, f"Dry-run завершён: {len(candidates)} кандидатов.")
        return 0

    if not ref_path.is_file():
        report["error"] = f"Референсное изображение не найдено: {ref_path}"
        report["totalElapsedSeconds"] = round(time.monotonic() - started, 2)
        report["completedAtUtc"] = utc_now_iso()
        write_json(report_path, report)
        emit_progress("error", 0.0, report["error"])
        return 2

    requested_backend = str(spec.get("backend") or "auto").lower()
    errors: list[str] = []
    ok = False
    candidates: list[dict[str, Any]] = []
    textures: dict[str, str] = {}
    warnings: list[str] = []
    backend_used = ""

    if requested_backend in ("auto", "comfyui"):
        ok_sys, _sys_info, err_sys = http_get_json(f"{args.comfy_url.rstrip('/')}/system_stats", timeout=4.0)
        if ok_sys:
            ok, candidates, textures, warnings, err_msg = run_comfyui_batch(
                spec, args.comfy_url, Path(args.workflow), output_dir, seeds, ref_path, deadline
            )
            backend_used = "comfyui"
            if err_msg:
                errors.append(err_msg)
        else:
            errors.append(f"ComfyUI ({args.comfy_url}) недоступен: {err_sys}")

    if not ok and requested_backend in ("auto", "gradio_pinokio"):
        ok_g, cand_g, tex_g, warn_g, err_g = run_gradio_batch(spec, args.gradio_url, seeds, deadline)
        warnings.extend(warn_g)
        if ok_g:
            ok = True
            candidates = cand_g
            textures = tex_g
            backend_used = "gradio_pinokio"
        elif err_g:
            errors.append(err_g)

    report["ok"] = ok
    report["backendUsed"] = backend_used or requested_backend
    report["modelName"] = "local_comfyui_i23d" if backend_used == "comfyui" else backend_used
    report["modelLicense"] = "verify-local-model-license"
    report["candidates"] = candidates
    report["generatedTextures"] = textures
    report["warnings"] = warnings
    report["totalElapsedSeconds"] = round(time.monotonic() - started, 2)
    report["completedAtUtc"] = utc_now_iso()

    if ok and candidates:
        valid_candidates = [c for c in candidates if c.get("meshPath")]
        best = max(valid_candidates or candidates, key=lambda c: float(c.get("qaScore") or 0.0))
        report["selectedSeed"] = best["seed"]
        report["selectedMeshPath"] = best["meshPath"]
        report["provenance"] = build_provenance(
            spec,
            backend_kind=backend_used,
            model_name=report["modelName"],
            model_license=report["modelLicense"],
            selected_seed=int(best["seed"]),
            ref_sha256=ref_sha,
            notes="Статический меш без рига; кости/одежда добавляются отдельным шагом.",
        )
        write_json(report_path, report)
        emit_progress("done", 100.0, f"Готово: выбран seed={best['seed']}, кандидатов={len(candidates)}", seed=int(best["seed"]))
        return 0

    report["error"] = " | ".join(errors) if errors else "Не удалось получить ответ от локального image-to-3D бэкенда."
    write_json(report_path, report)
    emit_progress("error", 0.0, report["error"])
    return 2


if __name__ == "__main__":
    raise SystemExit(main())
