import { useEffect, useRef } from 'react';

interface ColorWheelProps {
  colorHex: string;
  size?: number;
  onChange: (hex: string) => void;
}

function rgbToHex(r: number, g: number, b: number): string {
  return `#${[r, g, b]
    .map((n) => Math.max(0, Math.min(255, Math.round(n))).toString(16).padStart(2, '0'))
    .join('')}`.toUpperCase();
}

function hexToRgb(hex: string): [number, number, number] {
  const clean = hex.replace('#', '');
  const full = clean.length === 3 ? clean.split('').map((c) => c + c).join('') : clean.padEnd(6, '0').slice(0, 6);
  const n = Number.parseInt(full, 16);
  if (Number.isNaN(n)) return [0, 215, 232];
  return [(n >> 16) & 255, (n >> 8) & 255, n & 255];
}

function rgbToHsv(r: number, g: number, b: number): { h: number; s: number; v: number } {
  const rn = r / 255;
  const gn = g / 255;
  const bn = b / 255;
  const max = Math.max(rn, gn, bn);
  const min = Math.min(rn, gn, bn);
  const d = max - min;
  let h = 0;
  if (d !== 0) {
    if (max === rn) h = ((gn - bn) / d) % 6;
    else if (max === gn) h = (bn - rn) / d + 2;
    else h = (rn - gn) / d + 4;
    h *= 60;
    if (h < 0) h += 360;
  }
  return { h, s: max === 0 ? 0 : d / max, v: max };
}

function hsvToRgb(h: number, s: number, v: number): [number, number, number] {
  const c = v * s;
  const x = c * (1 - Math.abs(((h / 60) % 2) - 1));
  const m = v - c;
  let [r, g, b] = [0, 0, 0];
  if (h < 60) [r, g, b] = [c, x, 0];
  else if (h < 120) [r, g, b] = [x, c, 0];
  else if (h < 180) [r, g, b] = [0, c, x];
  else if (h < 240) [r, g, b] = [0, x, c];
  else if (h < 300) [r, g, b] = [x, 0, c];
  else [r, g, b] = [c, 0, x];
  return [Math.round((r + m) * 255), Math.round((g + m) * 255), Math.round((b + m) * 255)];
}

/**
 * Exact 1:1 port of release108 LightingColorWheel.cs (220 × 220):
 * - Hollow outer Hue ring (r = 88..106)
 * - Inner 114 × 114 Saturation/Value rounded square (x = 53..167, y = 53..167, rx = 3)
 * - Outer Hue ring knob (r=9, black 4px + white 2px)
 * - Inner SV reticle (r=5, black 3px + white 1.5px)
 */
export function ColorWheel({ colorHex, size = 216, onChange }: ColorWheelProps) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const dragMode = useRef<0 | 1 | 2>(0);
  const hueRef = useRef<number>(184);

  const [r, g, b] = hexToRgb(colorHex);
  const hsv = rgbToHsv(r, g, b);
  if (hsv.s > 0.01 && hsv.v > 0.01) hueRef.current = hsv.h;
  const h = hueRef.current;
  const s = hsv.s;
  const v = hsv.v;

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    canvas.width = Math.round(size * dpr);
    canvas.height = Math.round(size * dpr);
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    const scale = (size / 220) * dpr;
    ctx.setTransform(scale, 0, 0, scale, 0, 0);
    ctx.clearRect(0, 0, 220, 220);

    // 1. Hollow outer Hue ring (r = 88..106)
    for (let angle = 0; angle < 720; angle++) {
      const a = (angle * Math.PI) / 360;
      const [cr, cg, cb] = hsvToRgb(angle / 2, 1, 1);
      ctx.beginPath();
      ctx.moveTo(110 + 88 * Math.cos(a), 110 + 88 * Math.sin(a));
      ctx.lineTo(110 + 106 * Math.cos(a), 110 + 106 * Math.sin(a));
      ctx.strokeStyle = `rgb(${cr},${cg},${cb})`;
      ctx.lineWidth = 1.4;
      ctx.stroke();
    }

    // 2. Inner 114×114 SV rounded square (53..167, r=3)
    const [hr, hg, hb] = hsvToRgb(h, 1, 1);
    ctx.save();
    ctx.beginPath();
    ctx.roundRect(53, 53, 114, 114, 3);
    ctx.clip();

    const satGrad = ctx.createLinearGradient(53, 53, 167, 53);
    satGrad.addColorStop(0, '#FFFFFF');
    satGrad.addColorStop(1, `rgb(${hr},${hg},${hb})`);
    ctx.fillStyle = satGrad;
    ctx.fillRect(53, 53, 114, 114);

    const valGrad = ctx.createLinearGradient(53, 53, 53, 167);
    valGrad.addColorStop(0, 'rgba(0,0,0,0)');
    valGrad.addColorStop(1, '#000000');
    ctx.fillStyle = valGrad;
    ctx.fillRect(53, 53, 114, 114);
    ctx.restore();

    ctx.beginPath();
    ctx.roundRect(53, 53, 114, 114, 3);
    ctx.strokeStyle = 'rgba(255,255,255,0.35)';
    ctx.lineWidth = 1;
    ctx.stroke();

    // 3. Hue ring knob (r=9, black 4px + white 2px)
    const hx = 110 + 97 * Math.cos((h * Math.PI) / 180);
    const hy = 110 + 97 * Math.sin((h * Math.PI) / 180);
    ctx.beginPath();
    ctx.arc(hx, hy, 9, 0, Math.PI * 2);
    ctx.fillStyle = `rgb(${hr},${hg},${hb})`;
    ctx.fill();
    ctx.beginPath();
    ctx.arc(hx, hy, 10, 0, Math.PI * 2);
    ctx.strokeStyle = '#000000';
    ctx.lineWidth = 4;
    ctx.stroke();
    ctx.strokeStyle = '#FFFFFF';
    ctx.lineWidth = 2;
    ctx.stroke();

    // 4. Inner SV reticle (r=5, black 3px + white 1.5px)
    const sx = 53 + s * 114;
    const sy = 53 + (1 - v) * 114;
    ctx.beginPath();
    ctx.arc(sx, sy, 5, 0, Math.PI * 2);
    ctx.strokeStyle = '#000000';
    ctx.lineWidth = 3;
    ctx.stroke();
    ctx.strokeStyle = '#FFFFFF';
    ctx.lineWidth = 1.5;
    ctx.stroke();
  }, [h, s, v, size]);

  const toLogical = (e: React.PointerEvent<HTMLCanvasElement>): [number, number] => {
    const rect = e.currentTarget.getBoundingClientRect();
    return [((e.clientX - rect.left) / rect.width) * 220, ((e.clientY - rect.top) / rect.height) * 220];
  };

  const applyAt = (px: number, py: number) => {
    if (dragMode.current === 1) {
      const nextH = ((Math.atan2(py - 110, px - 110) * 180) / Math.PI + 360) % 360;
      hueRef.current = nextH;
      const [nr, ng, nb] = hsvToRgb(nextH, s, v);
      onChange(rgbToHex(nr, ng, nb));
    } else if (dragMode.current === 2) {
      const nextS = Math.max(0, Math.min(1, (px - 53) / 114));
      const nextV = 1 - Math.max(0, Math.min(1, (py - 53) / 114));
      const [nr, ng, nb] = hsvToRgb(h, nextS, nextV);
      onChange(rgbToHex(nr, ng, nb));
    }
  };

  return (
    <canvas
      ref={canvasRef}
      aria-label="色环与饱和度明度选区"
      style={{ width: size, height: size, display: 'block', cursor: 'crosshair', touchAction: 'none' }}
      onPointerDown={(e) => {
        const [px, py] = toLogical(e);
        const rad = Math.hypot(px - 110, py - 110);
        if (rad >= 84 && rad <= 110) dragMode.current = 1;
        else if (px >= 53 && px <= 167 && py >= 53 && py <= 167) dragMode.current = 2;
        else dragMode.current = 0;
        if (dragMode.current !== 0) {
          e.currentTarget.setPointerCapture(e.pointerId);
          applyAt(px, py);
        }
      }}
      onPointerMove={(e) => {
        if (dragMode.current === 0) return;
        const [px, py] = toLogical(e);
        applyAt(px, py);
      }}
      onPointerUp={() => {
        dragMode.current = 0;
      }}
      onPointerCancel={() => {
        dragMode.current = 0;
      }}
    />
  );
}
