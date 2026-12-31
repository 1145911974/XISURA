"""Playwright QA & WCAG contrast audit for XISURA BG Studio v4 (6 Unleashed Real-Time GPU Worlds)."""
from __future__ import annotations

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

DIST_DIR = Path(__file__).resolve().parents[1] / "dist"

STYLES = [
    (0, "singularity", "gaming"),
    (1, "obsidian-chrome", "custom1"),
    (2, "silk-aurora", "office"),
    (3, "volumetric-nebula", "custom3"),
    (4, "vortex-plasma", "custom2"),
    (5, "obsidian-chamber", "turbo"),
]


def free_port() -> int:
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as s:
        s.bind(("127.0.0.1", 0))
        return s.getsockname()[1]


def rel_lum(rgb: np.ndarray) -> np.ndarray:
    c = np.clip(rgb / 255.0, 0.0, 1.0)
    lin = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    return 0.2126 * lin[..., 0] + 0.7152 * lin[..., 1] + 0.0722 * lin[..., 2]


def measure_stats_and_wcag(path: Path) -> dict:
    with Image.open(path) as im:
        rgb = np.asarray(im.convert("RGB"), dtype=np.float32)
        y = rgb @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)
        blur = np.asarray(im.convert("RGB").filter(ImageFilter.GaussianBlur(radius=16)), dtype=np.float32)

    roi = blur[110:470, 840:1245]
    glass_bg = roi * (1.0 - 0.54) + np.array([8.0, 12.0, 20.0], dtype=np.float32) * 0.54
    lum_bg = rel_lum(glass_bg)

    def worst(fg_rgba: tuple[float, float, float, float]) -> float:
        a = fg_rgba[3]
        fg = glass_bg * (1.0 - a) + np.array(fg_rgba[:3], dtype=np.float32) * a
        lum_fg = rel_lum(fg)
        hi = np.maximum(lum_fg, lum_bg)
        lo = np.minimum(lum_fg, lum_bg)
        return round(float(np.min((hi + 0.05) / (lo + 0.05))), 2)

    return {
        "black32_pct": round(float((y < 32).mean() * 100), 2),
        "right_p95": round(float(np.percentile(y[:, 832:], 95)), 2),
        "mean_luma": round(float(y.mean()), 2),
        "peak_p999": round(float(np.percentile(y, 99.9)), 2),
        "wcag_primary": worst((244, 247, 252, 1.0)),
        "wcag_secondary": worst((226, 232, 244, 0.78)),
    }


def wait_raf(page, n: int = 3) -> None:
    page.evaluate(
        f"""() => new Promise(res => {{
            let c = {n};
            function f() {{ if (--c <= 0) res(); else requestAnimationFrame(f); }}
            requestAnimationFrame(f);
        }})"""
    )


def main() -> int:
    out_dir = Path(sys.argv[1]).resolve()
    out_dir.mkdir(parents=True, exist_ok=True)

    port = free_port()

    class Q(http.server.SimpleHTTPRequestHandler):
        def __init__(self, *args, **kwargs):
            super().__init__(*args, directory=str(DIST_DIR), **kwargs)

        def log_message(self, format, *args):  # noqa: A002
            pass

    srv = http.server.ThreadingHTTPServer(("127.0.0.1", port), Q)
    threading.Thread(target=srv.serve_forever, daemon=True).start()

    report: dict = {"styles": {}, "errors": []}
    try:
        with sync_playwright() as pw:
            b = pw.chromium.launch(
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
            page = b.new_page(viewport={"width": 1280, "height": 800}, device_scale_factor=1)
            page.on("pageerror", lambda e: report["errors"].append("PAGE: " + str(e)))
            page.on("console", lambda m: report["errors"].append(m.text) if m.type == "error" else None)

            page.goto(f"http://127.0.0.1:{port}/bg-studio.html?style=0&hud=0", wait_until="networkidle")
            page.wait_for_function("() => window.__BG_STUDIO_V4__ && window.__BG_STUDIO_V4__.ready()", timeout=25000)
            time.sleep(0.4)
            wait_raf(page, 3)

            stats0 = page.evaluate("() => window.__BG_STUDIO_V4__.captureStats()")
            report["engine"] = {
                "renderer": stats0.get("renderer"),
                "hdrFloat": stats0.get("hdrFloat"),
                "blueNoiseLoaded": stats0.get("blueNoiseLoaded"),
                "compileErrors": stats0.get("compileErrors"),
                "glErrors": stats0.get("glErrors"),
                "vramMiB": stats0.get("vramMiB"),
            }

            # Stitch 3x2 overlay sheet (with real XISURA HomePage frosted glass overlay!)
            tw, th = 640, 400
            ov_sheet = Image.new("RGB", (tw * 2 + 18, th * 3 + 24), (4, 6, 12))
            ov_draw = ImageDraw.Draw(ov_sheet)

            for idx, slug, mode in STYLES:
                page.evaluate(f"() => {{ window.__BG_STUDIO_V4__.setOverlay(false); window.__BG_STUDIO_V4__.setHud(false); window.__BG_STUDIO_V4__.setStyle({idx}, false); window.__BG_STUDIO_V4__.seekMode('{mode}','{mode}',1.0,4.2); }}")
                wait_raf(page, 3)
                clean_p = out_dir / f"v4_{idx}_{slug}_{mode}.png"
                page.screenshot(path=str(clean_p))
                report["styles"][f"{idx}_{slug}"] = measure_stats_and_wcag(clean_p)

                # Overlay preview shot
                page.evaluate("() => window.__BG_STUDIO_V4__.setOverlay(true)")
                wait_raf(page, 2)
                ov_p = out_dir / f"_ov_{idx}.png"
                page.screenshot(path=str(ov_p))
                thumb = Image.open(ov_p).convert("RGB").resize((tw, th), Image.Resampling.LANCZOS)
                gx = 6 + (idx % 2) * (tw + 6)
                gy = 6 + (idx // 2) * (th + 6)
                ov_sheet.paste(thumb, (gx, gy))
                ov_draw.rectangle([gx + 8, gy + 8, gx + 210, gy + 30], fill=(4, 7, 14))
                ov_draw.text((gx + 14, gy + 13), f"{idx+1}. {slug} ({mode})", fill=(244, 247, 252))
                ov_p.unlink(missing_ok=True)

            ov_sheet.save(out_dir / "v4_overlay_3x2_sheet.png")

            # Live mode-morph sheet on Style 0 (Singularity): office -> gaming -> turbo -> custom2 -> custom3
            page.evaluate("() => { window.__BG_STUDIO_V4__.setOverlay(false); window.__BG_STUDIO_V4__.setStyle(0, false); }")
            morph_sheet = Image.new("RGB", (426 * 3 + 24, 266 * 2 + 18), (4, 6, 12))
            mdraw = ImageDraw.Draw(morph_sheet)
            samples = [
                ("office", "office", 1.0, "1. Office (Blue)"),
                ("office", "gaming", 0.5, "2. Morph 50% -> Gaming"),
                ("gaming", "gaming", 1.0, "3. Gaming (Amber)"),
                ("gaming", "turbo", 0.5, "4. Morph 50% -> Turbo"),
                ("turbo", "custom2", 0.5, "5. Morph 50% -> Jade"),
                ("custom3", "custom3", 1.0, "6. Custom3 (Violet)"),
            ]
            for i, (fm, tm, tv, lbl) in enumerate(samples):
                page.evaluate(f"() => window.__BG_STUDIO_V4__.seekMode('{fm}','{tm}',{tv},4.2)")
                wait_raf(page, 2)
                mp = out_dir / f"_mp_{i}.png"
                page.screenshot(path=str(mp))
                th_im = Image.open(mp).convert("RGB").resize((426, 266), Image.Resampling.LANCZOS)
                mx = 6 + (i % 3) * 432
                my = 6 + (i // 3) * 272
                morph_sheet.paste(th_im, (mx, my))
                mdraw.rectangle([mx + 8, my + 8, mx + 200, my + 30], fill=(4, 7, 14))
                mdraw.text((mx + 14, my + 13), lbl, fill=(244, 247, 252))
                mp.unlink(missing_ok=True)
            morph_sheet.save(out_dir / "v4_singularity_modes_sheet.png")
            b.close()
    finally:
        srv.shutdown()

    (out_dir / "v4_qa_report.json").write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding="utf-8")
    print(json.dumps(report, indent=2, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
