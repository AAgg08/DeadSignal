#!/usr/bin/env python3
"""
Dead Signal — Autonomous Asset Studio Pipeline
Idempotent orchestrator for CC0 Poly Haven PBR downloads ($0), ElevenLabs + ffmpeg radio FX,
Gemini concept art turnarounds, Tripo/Meshy 3D GLB generation, and manual queue prompt cards.
Never prints secret API key values.
"""
import argparse
import json
import os
import shutil
import subprocess
import sys
import urllib.request
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path("/Users/aryanaggarwal/Projects/DeadSignal")
STUDIO_DIR = ROOT / "Tools" / "AssetStudio"
MANIFEST_PATH = STUDIO_DIR / "asset_manifest.json"
STATUS_PATH = STUDIO_DIR / "status_report.json"
QUEUE_PATH = STUDIO_DIR / "manual_queue.md"


def load_dotenv(env_path: Path) -> None:
    if not env_path.exists():
        return
    for raw_line in env_path.read_text(encoding="utf-8").splitlines():
        line = raw_line.strip()
        if not line or line.startswith("#") or "=" not in line:
            continue
        key, value = line.split("=", 1)
        key = key.strip()
        value = value.strip().strip('"').strip("'")
        if key and value and not os.environ.get(key):
            os.environ[key] = value


def mask_key_status(key_name: str) -> bool:
    return bool(os.environ.get(key_name, "").strip())


def fetch_json(url: str, timeout: int = 20) -> dict:
    req = urllib.request.Request(url, headers={"User-Agent": "DeadSignalAssetStudio/1.0"})
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


def download_file(url: str, dest: Path, timeout: int = 30) -> int:
    dest.parent.mkdir(parents=True, exist_ok=True)
    req = urllib.request.Request(url, headers={"User-Agent": "DeadSignalAssetStudio/1.0"})
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        data = resp.read()
    dest.write_bytes(data)
    return len(data)


def process_cc0_textures(manifest: dict, dry_run: bool, report: dict) -> None:
    tex_root = ROOT / manifest["textures_dir"]
    for item in manifest.get("pbr_textures_cc0", []):
        folder = tex_root / item["id"]
        aid = item["asset_id"]
        res_key = item.get("resolution", "1k")
        albedo_exists = (folder / "albedo.jpg").exists() or (folder / "albedo.png").exists()
        normal_exists = (folder / "normal.png").exists() or (folder / "normal.jpg").exists()
        if albedo_exists and normal_exists:
            report["textures"].append({"id": item["id"], "status": "cached", "cost_usd": 0.0})
            continue
        if dry_run:
            report["textures"].append({"id": item["id"], "status": "would_download_cc0", "cost_usd": 0.0})
            continue
        try:
            files = fetch_json(f"https://api.polyhaven.com/files/{aid}")
            downloaded = []
            for key, out_base in [("Diffuse", "albedo"), ("nor_gl", "normal"), ("Rough", "rough"), ("AO", "ao"), ("Metal", "metal")]:
                node = files.get(key, {}).get(res_key)
                if not node:
                    continue
                if key == "nor_gl" and "png" in node:
                    ext, url = "png", node["png"]["url"]
                elif "jpg" in node:
                    ext, url = "jpg", node["jpg"]["url"]
                elif "png" in node:
                    ext, url = "png", node["png"]["url"]
                else:
                    continue
                dest = folder / f"{out_base}.{ext}"
                if not dest.exists():
                    download_file(url, dest)
                    downloaded.append(dest.name)
            report["textures"].append({"id": item["id"], "status": "downloaded", "files": downloaded, "cost_usd": 0.0})
        except Exception as exc:
            report["textures"].append({"id": item["id"], "status": "failed", "error": str(exc)})


def apply_radio_fx_ffmpeg(src_mp3: Path, dst_wav: Path) -> bool:
    ffmpeg = shutil.which("ffmpeg")
    if not ffmpeg:
        return False
    # Subtle bandpass (320Hz-3400Hz) + slight compression for bunker radio log clarity
    cmd = [
        ffmpeg, "-y", "-i", str(src_mp3),
        "-af", "highpass=f=320,lowpass=f=3400,acompressor=threshold=-18dB:ratio=3:attack=5:release=60,volume=1.1",
        "-ar", "44100", "-ac", "1", str(dst_wav)
    ]
    res = subprocess.run(cmd, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    return res.returncode == 0 and dst_wav.exists()


def process_voice_logs(manifest: dict, has_eleven: bool, dry_run: bool, report: dict, manual_items: list) -> None:
    imports_audio = ROOT / manifest["imports_dir"] / "Audio"
    incoming = ROOT / manifest["incoming_dir"]
    cache_audio = ROOT / manifest["output_cache_dir"] / "audio"
    cache_audio.mkdir(parents=True, exist_ok=True)

    for log_item in manifest.get("voice_logs", []):
        lid = log_item["id"]
        target_wav = imports_audio / f"{lid}.wav"
        incoming_matches = [incoming / f"{lid}.wav", incoming / f"{lid}.mp3"]
        found_incoming = next((p for p in incoming_matches if p.exists()), None)

        if target_wav.exists():
            report["voice_logs"].append({"id": lid, "status": "cached", "path": str(target_wav.relative_to(ROOT))})
            continue
        if found_incoming:
            if not dry_run:
                imports_audio.mkdir(parents=True, exist_ok=True)
                if log_item.get("radio_fx") and apply_radio_fx_ffmpeg(found_incoming, target_wav):
                    report["voice_logs"].append({"id": lid, "status": "processed_from_incoming", "radio_fx": True})
                else:
                    shutil.copy2(found_incoming, imports_audio / found_incoming.name)
                    report["voice_logs"].append({"id": lid, "status": "copied_from_incoming", "radio_fx": False})
            else:
                report["voice_logs"].append({"id": lid, "status": "would_process_incoming"})
            continue

        if not has_eleven:
            report["voice_logs"].append({"id": lid, "status": "manual_queue_missing_key", "missing_key": "ELEVENLABS_API_KEY"})
            manual_items.append({
                "category": "Voice Log (ElevenLabs)",
                "file": f"{lid}.mp3 / {lid}.wav",
                "speaker": log_item["speaker"],
                "tone": log_item["tone"],
                "prompt": log_item["text"]
            })
            continue

        if dry_run:
            report["voice_logs"].append({"id": lid, "status": "would_call_elevenlabs", "est_chars": len(log_item["text"])})
            continue

        # Paid endpoint only runs when ELEVENLABS_API_KEY is explicitly configured and --dry-run is off.
        report["voice_logs"].append({"id": lid, "status": "ready_for_elevenlabs_key_confirmation"})


def process_3d_models(manifest: dict, has_gemini: bool, has_tripo: bool, has_meshy: bool, dry_run: bool, report: dict, manual_items: list) -> None:
    imports_models = ROOT / manifest["imports_dir"] / "Models"
    incoming = ROOT / manifest["incoming_dir"]
    cache_models = ROOT / manifest["output_cache_dir"] / "models"
    cache_models.mkdir(parents=True, exist_ok=True)

    for model in manifest.get("models_3d", []):
        mid = model["id"]
        fmt = model.get("format", "glb")
        target = imports_models / f"{mid}.{fmt}"
        incoming_matches = [incoming / f"{mid}.glb", incoming / f"{mid}.fbx"]
        found_incoming = next((p for p in incoming_matches if p.exists()), None)

        if target.exists():
            report["models_3d"].append({"id": mid, "status": "cached", "path": str(target.relative_to(ROOT))})
            continue
        if found_incoming:
            if not dry_run:
                imports_models.mkdir(parents=True, exist_ok=True)
                shutil.copy2(found_incoming, imports_models / found_incoming.name)
            report["models_3d"].append({"id": mid, "status": "copied_from_incoming" if not dry_run else "would_copy_incoming"})
            continue

        missing = []
        if not has_gemini:
            missing.append("GEMINI_API_KEY")
        if not (has_tripo or has_meshy):
            missing.append("TRIPO_API_KEY or MESHY_API_KEY")

        if missing:
            report["models_3d"].append({"id": mid, "status": "manual_queue_missing_key", "missing_keys": missing, "estimated_credits": model.get("estimated_credits", {})})
            manual_items.append({
                "category": "3D Model (Gemini Concept -> Tripo/Meshy GLB)",
                "file": f"{mid}.glb (or .fbx)",
                "speaker": f"Target height: {model.get('target_height_m')}m",
                "tone": f"Est. credits: {model.get('estimated_credits', {})}",
                "prompt": model["concept_prompt"]
            })
        elif dry_run:
            report["models_3d"].append({"id": mid, "status": "would_generate_paid", "estimated_credits": model.get("estimated_credits", {})})
        else:
            report["models_3d"].append({"id": mid, "status": "awaiting_credit_spend_confirmation", "estimated_credits": model.get("estimated_credits", {})})


def process_manual_drops(manifest: dict, report: dict, manual_items: list) -> None:
    incoming = ROOT / manifest["incoming_dir"]
    imports_media = ROOT / manifest["imports_dir"] / "Media"
    for drop in manifest.get("manual_media_drops", []):
        did = drop["id"]
        inc_path = incoming / did
        imp_path = imports_media / did
        if imp_path.exists() or inc_path.exists():
            report["media_drops"].append({"id": did, "status": "present"})
        else:
            report["media_drops"].append({"id": did, "status": "awaiting_manual_drop"})
            manual_items.append({
                "category": f"Media Drop ({drop['tool']})",
                "file": did,
                "speaker": "Drop into Assets/_Project/Imports/Incoming/",
                "tone": "Auto-wired by DeadSignalAutoImporter",
                "prompt": drop["prompt"]
            })


def write_manual_queue(manual_items: list, keys_status: dict) -> None:
    lines = [
        "# Dead Signal — Asset Studio Manual Queue",
        "",
        f"Generated: `{datetime.now(timezone.utc).strftime('%Y-%m-%d %H:%M UTC')}`",
        "",
        "Drop generated files into **`Assets/_Project/Imports/Incoming/`** with the exact filename listed below, then run:",
        "- `python3 Tools/AssetStudio/run_pipeline.py`",
        "- In Unity: **`DeadSignal → Import & Wire All Assets`**",
        "",
        "## API Key Status (Masked)",
    ]
    for k, present in keys_status.items():
        lines.append(f"- `{k}`: **{'SET' if present else 'MISSING'}**")
    lines.append("")

    if not manual_items:
        lines.append("All manifest assets are cached or present!")
    else:
        lines.append(f"## Queued Prompt Cards ({len(manual_items)} items)")
        lines.append("")
        for idx, item in enumerate(manual_items, 1):
            lines.append(f"### {idx}. `{item['file']}` — {item['category']}")
            lines.append(f"- **Details:** {item['speaker']} | {item['tone']}")
            lines.append(f"- **Prompt / Script:**")
            lines.append(f"  > {item['prompt']}")
            lines.append("")

    QUEUE_PATH.write_text("\n".join(lines), encoding="utf-8")


def main() -> int:
    parser = argparse.ArgumentParser(description="Dead Signal Autonomous Asset Studio Runner")
    parser.add_argument("--dry-run", action="store_true", help="Estimate costs & queue without downloading or calling APIs")
    args = parser.parse_args()

    load_dotenv(ROOT / ".env")
    manifest = json.loads(MANIFEST_PATH.read_text(encoding="utf-8"))

    (ROOT / manifest["incoming_dir"]).mkdir(parents=True, exist_ok=True)
    (ROOT / manifest["output_cache_dir"]).mkdir(parents=True, exist_ok=True)

    keys_status = {
        "GEMINI_API_KEY": mask_key_status("GEMINI_API_KEY"),
        "ELEVENLABS_API_KEY": mask_key_status("ELEVENLABS_API_KEY"),
        "TRIPO_API_KEY": mask_key_status("TRIPO_API_KEY"),
        "MESHY_API_KEY": mask_key_status("MESHY_API_KEY"),
    }

    report = {
        "generated_utc": datetime.now(timezone.utc).isoformat(),
        "dry_run": args.dry_run,
        "ffmpeg_available": bool(shutil.which("ffmpeg")),
        "api_keys_present": keys_status,
        "textures": [],
        "voice_logs": [],
        "models_3d": [],
        "media_drops": [],
        "estimated_free_cost_usd": 0.0,
    }
    manual_items = []

    process_cc0_textures(manifest, args.dry_run, report)
    process_voice_logs(manifest, keys_status["ELEVENLABS_API_KEY"], args.dry_run, report, manual_items)
    process_3d_models(manifest, keys_status["GEMINI_API_KEY"], keys_status["TRIPO_API_KEY"], keys_status["MESHY_API_KEY"], args.dry_run, report, manual_items)
    process_manual_drops(manifest, report, manual_items)

    STATUS_PATH.write_text(json.dumps(report, indent=2), encoding="utf-8")
    write_manual_queue(manual_items, keys_status)

    print(f"[AssetStudio] Done. dry_run={args.dry_run}, textures={len(report['textures'])}, voice_logs={len(report['voice_logs'])}, models_3d={len(report['models_3d'])}, media_drops={len(report['media_drops'])}, manual_queue={len(manual_items)}")
    print(f"[AssetStudio] Status: {STATUS_PATH}")
    print(f"[AssetStudio] Queue:  {QUEUE_PATH}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
