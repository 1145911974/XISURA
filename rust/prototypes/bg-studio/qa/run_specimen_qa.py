"""Automated Playwright + gate.py QA runner for XISURA Round-1 Flagship Tri-Specimens (6B / 7C / 3B)."""
from __future__ import annotations

import csv
import functools
import http.server
import json
import socket
import sys
import threading
import time
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from playwright.sync_api import sync_playwright

import gate

ROOT = Path(__file__).resolve().parents[1]
DIST_DIR = ROOT / "dist"
PLATES_DIR = ROOT.parents[1] / "apps" / "xisura-app" / "public" / "ModeScenes"
BASELINE_CSV = Path(__file__).resolve().with_name("baseline.csv")

SPECIMENS = [
    ("6B", "6", "custom_preset_1_graphite_strata"),
    ("7C", "7", "custom_preset_2_liquid_jade"),
    ("3B", "3", "game_facet_arena"),
]
PAIRS = [
    ("6B", "7C"),
    ("7C", "6B"),
    ("6B", "3B"),
    ("3B", "6B"),
    ("7C", "3B"),
    ("3B", "7C"),
]
MIDS = [0.20, 0.45, 0.75]


def free_port() -> int:
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as s:
        s.bind(("127.0.0.1", 0))
        return s.getsockname()[1]


def rel_lum_srgb(rgb: np.ndarray) -> np.ndarray:
    c = np.clip(rgb / 255.0, 0.0, 1.0)
    lin = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    return 0.2126 * lin[..., 0] + 0.7152 * lin[..., 1] + 0.0722 * lin[..., 2]


def contrast_ratio(l1: np.ndarray, l2: np.ndarray) -> np.ndarray:
    hi = np.maximum(l1, l2)
    lo = np.minimum(l1, l2)
    return (hi + 0.05) / (lo + 0.05)


def measure_glass_wcag(img_path: Path) -> dict[str, float]:
    """Composite exact production .glass-card worst-case region (right telemetry zone) over blurred bg."""
    with Image.open(img_path) as im:
        blur = im.convert("RGB").filter(ImageFilter.GaussianBlur(radius=16))
        arr = np.asarray(blur, dtype=np.float32)
    # Right card telemetry zone matches production card placement
    roi = arr[80:460, 860:1240]
    # Blend dark production glass background rgba(8, 12, 20, 0.54)
    glass_bg = roi * (1.0 - 0.54) + np.array([8.0, 12.0, 20.0], dtype=np.float32) * 0.54
    lum_bg = rel_lum_srgb(glass_bg)

    def worst_for(rgba_fg: tuple[float, float, float, float]) -> float:
        a = rgba_fg[3]
        fg = glass_bg * (1.0 - a) + np.array(rgba_fg[:3], dtype=np.float32) * a
        lum_fg = rel_lum_srgb(fg)
        return float(np.min(contrast_ratio(lum_fg, lum_bg)))

    return {
        "primary_min": round(worst_for((244, 247, 252, 1.0)), 2),
        "secondary_min": round(worst_for((226, 232, 244, 0.78)), 2),
        "muted_min": round(worst_for((203, 213, 232, 0.54)), 2),
    }


def revised_check(metrics: np.ndarray, refs: np.ndarray) -> list[str]:
    low, high = refs.min(axis=0), refs.max(axis=0)
    upper_black = min(99.7, high[0] + 10.0)
    checks = [
        ("black32", low[0] - 5.0 <= metrics[0] <= upper_black),
        ("right95", metrics[1] <= high[1] + 6.0),
        ("right99", metrics[2] <= high[2] + 12.0),
        ("left99.9", metrics[3] >= low[3] * 0.55),
    ]
    return [name for name, ok in checks if not ok]


def wait_raf(page, count: int = 3) -> None:
    page.evaluate(
        f"""() => new Promise(resolve => {{
            let n = {count};
            function tick() {{ if (--n <= 0) resolve(); else requestAnimationFrame(tick); }}
            requestAnimationFrame(tick);
        }})"""
    )


def main() -> int:
    if len(sys.argv) < 2:
        print("Usage: python run_specimen_qa.py <out_dir>")
        return 2
    out_dir = Path(sys.argv[1]).resolve()
    out_dir.mkdir(parents=True, exist_ok=True)

    with BASELINE_CSV.open(encoding="utf-8") as f:
        base_rows = {r[0]: np.array(list(map(float, r[4:])), dtype=np.float64) for r in list(csv.reader(f))[1:]}

    port = free_port()
    handler = functools.partial(http.server.SimpleHTTPRequestHandler, directory=str(DIST_DIR))

    class QuietHandler(http.server.SimpleHTTPRequestHandler):
        def __init__(self, *args, **kwargs):
            super().__init__(*args, directory=str(DIST_DIR), **kwargs)

        def log_message(self, format, *args):  # noqa: A002
            pass

    srv = http.server.ThreadingHTTPServer(("127.0.0.1", port), QuietHandler)
    th = threading.Thread(target=srv.serve_forever, daemon=True)
    th.start()

    report: dict = {"specimens": {}, "transitions": {}, "plates_wcag": {}, "endpoint_diffs": {}}
    id_to_base = {sid: bid for sid, bid, _ in SPECIMENS}

    try:
        # 1. Measure real WCAG baseline on original 3 plates
        for sid, _bid, folder in SPECIMENS:
            p = PLATES_DIR / folder / "plate-16x10.png"
            report["plates_wcag"][sid] = measure_glass_wcag(p)

        with sync_playwright() as pw:
            browser = pw.chromium.launch(
                channel="msedge",
                headless=True,
                args=[
                    "--enable-webgl",
                    "--use-gl=angle",
                    "--use-angle=swiftshader",
                    "--enable-unsafe-swiftshader",
                    "--ignore-gpu-blocklist",
                ],
            )
            ctx = browser.new_context(viewport={"width": 1280, "height": 800}, device_scale_factor=1)
            page = ctx.new_page()
            console_errors: list[str] = []
            page.on("pageerror", lambda err: console_errors.append(str(err)))
            page.on("console", lambda msg: console_errors.append(msg.text) if msg.type == "error" else None)

            page.goto(f"http://127.0.0.1:{port}/bg-studio.html?view=raw&src=6B&dst=6B&hud=0", wait_until="networkidle")
            page.wait_for_function("() => window.__BG_STUDIO_TEST__ && window.__BG_STUDIO_TEST__.ready()", timeout=15000)
            time.sleep(0.5)
            wait_raf(page, 4)

            # 2. 18% Linear Gray Calibration Check
            page.evaluate("() => window.__BG_STUDIO_TEST__.setGrayTest(true)")
            wait_raf(page, 2)
            gray_stats = page.evaluate("() => window.__BG_STUDIO_TEST__.captureStats()")
            report["gray18"] = gray_stats.get("gray18CenterRgb")
            page.evaluate("() => window.__BG_STUDIO_TEST__.setGrayTest(false)")
            wait_raf(page, 2)

            base_stats = page.evaluate("() => window.__BG_STUDIO_TEST__.captureStats()")
            report["engine"] = {
                "renderer": base_stats.get("renderer"),
                "hdrFloat": base_stats.get("hdrFloat"),
                "blueNoiseLoaded": base_stats.get("blueNoiseLoaded"),
                "compileErrors": base_stats.get("compileErrors"),
                "glErrors": base_stats.get("glErrors"),
                "vramEstimateMiB": base_stats.get("vramEstimateMiB"),
                "textureBytes": base_stats.get("textureBytes"),
                "drawCalls": base_stats.get("drawCalls"),
                "consoleErrors": console_errors,
            }

            # 3. Capture 3 static specimens (raw + side-by-side 2560x800 + real glass overlay)
            static_raw: dict[str, np.ndarray] = {}
            for sid, bid, folder in SPECIMENS:
                page.evaluate(f"() => {{ window.__BG_STUDIO_TEST__.setGlass(false); window.__BG_STUDIO_TEST__.setPair('{sid}','{sid}'); window.__BG_STUDIO_TEST__.seek(1.0, 1.2); }}")
                wait_raf(page, 3)
                raw_path = out_dir / f"raw_{sid}.png"
                page.screenshot(path=str(raw_path))
                static_raw[sid] = np.asarray(Image.open(raw_path).convert("RGB"), dtype=np.int16)

                m = gate.measure(raw_path)
                strict_bad = gate.check(m, np.array([base_rows[bid]]))
                rev_bad = revised_check(m, np.array([base_rows[bid]]))
                wcag = measure_glass_wcag(raw_path)
                report["specimens"][sid] = {
                    "black32_pct": round(float(m[0]), 2),
                    "right_p95": round(float(m[1]), 2),
                    "right_p99": round(float(m[2]), 2),
                    "left_p999": round(float(m[3]), 2),
                    "strict_gate": "PASS" if not strict_bad else f"FAIL: {','.join(strict_bad)}",
                    "revised_gate": "PASS" if not rev_bad else f"FAIL: {','.join(rev_bad)}",
                    "wcag": wcag,
                }

                # Stitch 2560x800 side-by-side vs original plate-16x10.png
                plate_path = PLATES_DIR / folder / "plate-16x10.png"
                comp = Image.new("RGB", (2560, 800))
                comp.paste(Image.open(raw_path).convert("RGB"), (0, 0))
                comp.paste(Image.open(plate_path).convert("RGB").resize((1280, 800)), (1280, 0))
                draw = ImageDraw.Draw(comp)
                draw.rectangle([14, 14, 340, 44], fill=(4, 7, 14))
                draw.text((24, 22), f"v3 LIVE: {sid}  black32={m[0]:.1f}%  r95={m[1]:.1f}", fill=(240, 246, 255))
                draw.rectangle([1294, 14, 1610, 44], fill=(4, 7, 14))
                draw.text((1304, 22), f"PLATE REF: {folder}", fill=(240, 246, 255))
                comp.save(out_dir / f"compare_{sid}.png")

                # Real .glass-card overlay screenshot
                page.evaluate("() => window.__BG_STUDIO_TEST__.setGlass(true)")
                wait_raf(page, 2)
                page.screenshot(path=str(out_dir / f"glass_{sid}.png"))
                page.evaluate("() => window.__BG_STUDIO_TEST__.setGlass(false)")

            # 4. Capture 6 directed transitions (endpoints + 20% / 45% / 75% + contact sheet)
            thumb_w, thumb_h = 426, 266
            sheet = Image.new("RGB", (thumb_w * 3 + 24, thumb_h * 6 + 48), (6, 9, 16))
            sdraw = ImageDraw.Draw(sheet)

            for r_idx, (src, dst) in enumerate(PAIRS):
                page.evaluate(f"() => window.__BG_STUDIO_TEST__.setPair('{src}','{dst}')")
                # Check endpoints t=0 and t=1
                for ep_t, ref_id in [(0.0, src), (1.0, dst)]:
                    page.evaluate(f"() => window.__BG_STUDIO_TEST__.seek({ep_t}, 1.2)")
                    wait_raf(page, 2)
                    ep_path = out_dir / f"_ep_{src}_{dst}_{int(ep_t)}.png"
                    page.screenshot(path=str(ep_path))
                    ep_arr = np.asarray(Image.open(ep_path).convert("RGB"), dtype=np.int16)
                    diff_p99 = float(np.percentile(np.abs(ep_arr - static_raw[ref_id]), 99))
                    report["endpoint_diffs"][f"{src}->{dst}@t={int(ep_t)}"] = round(diff_p99, 2)
                    ep_path.unlink(missing_ok=True)

                refs = np.array([base_rows[id_to_base[src]], base_rows[id_to_base[dst]]])
                pair_entry = {}
                for c_idx, t in enumerate(MIDS):
                    page.evaluate(f"() => window.__BG_STUDIO_TEST__.seek({t}, 1.2)")
                    wait_raf(page, 2)
                    fp = out_dir / f"{src}__{dst}__t{int(t*100):03d}.png"
                    page.screenshot(path=str(fp))
                    m = gate.measure(fp)
                    strict_bad = gate.check(m, refs)
                    rev_bad = revised_check(m, refs)
                    pair_entry[f"t={t:.2f}"] = {
                        "black32_pct": round(float(m[0]), 2),
                        "right_p95": round(float(m[1]), 2),
                        "strict_gate": "PASS" if not strict_bad else f"FAIL: {','.join(strict_bad)}",
                        "revised_gate": "PASS" if not rev_bad else f"FAIL: {','.join(rev_bad)}",
                    }
                    thumb = Image.open(fp).convert("RGB").resize((thumb_w, thumb_h), Image.Resampling.LANCZOS)
                    tx = 6 + c_idx * (thumb_w + 6)
                    ty = 6 + r_idx * (thumb_h + 7)
                    sheet.paste(thumb, (tx, ty))
                    sdraw.rectangle([tx + 6, ty + 6, tx + 210, ty + 28], fill=(4, 7, 14))
                    sdraw.text((tx + 12, ty + 11), f"{src}->{dst}  t={t:.2f}  b32={m[0]:.1f}%", fill=(240, 246, 255))
                report["transitions"][f"{src}->{dst}"] = pair_entry

            sheet.save(out_dir / "sheet_6_directed_morphs.png")
            browser.close()
    finally:
        srv.shutdown()

    (out_dir / "qa_report.json").write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding="utf-8")
    print(json.dumps(report, indent=2, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
