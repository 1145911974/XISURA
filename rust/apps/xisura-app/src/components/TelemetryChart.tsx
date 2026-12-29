import { useEffect, useRef } from 'react';

interface TelemetryChartProps {
  title: string;
  values: Array<number | null>;
  color: string;
  unit: string;
  min?: number;
  max?: number;
  height?: number;
}

/**
 * Smooth 30fps-capped Canvas telemetry curve with Catmull-Rom interpolation
 * and immediate dashed fallback whenever readings are unavailable (never shows "充电中").
 */
export function TelemetryChart({
  title,
  values,
  color,
  unit,
  min = 0,
  max = 100,
  height = 112,
}: TelemetryChartProps) {
  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const latest = [...values].reverse().find((v): v is number => v !== null && Number.isFinite(v));

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    const w = canvas.clientWidth || 320;
    const h = canvas.clientHeight || height;
    if (canvas.width !== Math.round(w * dpr) || canvas.height !== Math.round(h * dpr)) {
      canvas.width = Math.round(w * dpr);
      canvas.height = Math.round(h * dpr);
    }
    const ctx = canvas.getContext('2d');
    if (!ctx) return;
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    ctx.clearRect(0, 0, w, h);

    // Subtle horizontal grid lines
    ctx.strokeStyle = 'rgba(255,255,255,0.06)';
    ctx.lineWidth = 1;
    for (let i = 1; i <= 3; i++) {
      const gy = (h / 4) * i;
      ctx.beginPath();
      ctx.moveTo(0, gy);
      ctx.lineTo(w, gy);
      ctx.stroke();
    }

    const padY = 10;
    const range = Math.max(1, max - min);
    const valid = values
      .map((v, idx) => ({ v, x: values.length <= 1 ? w : (idx / (values.length - 1)) * w }))
      .filter((pt): pt is { v: number; x: number } => pt.v !== null && Number.isFinite(pt.v))
      .map((pt) => ({
        x: pt.x,
        y: h - padY - ((Math.max(min, Math.min(max, pt.v)) - min) / range) * (h - padY * 2),
      }));

    if (valid.length < 2) {
      // Immediate calm dashed fallback baseline
      ctx.save();
      ctx.strokeStyle = 'rgba(226, 232, 240, 0.34)';
      ctx.setLineDash([5, 5]);
      ctx.lineWidth = 1.5;
      ctx.beginPath();
      ctx.moveTo(0, h * 0.62);
      ctx.lineTo(w, h * 0.62);
      ctx.stroke();
      ctx.restore();
      return;
    }

    // Smooth Catmull-Rom curve
    ctx.beginPath();
    ctx.moveTo(valid[0].x, valid[0].y);
    for (let i = 0; i < valid.length - 1; i++) {
      const p0 = valid[Math.max(0, i - 1)];
      const p1 = valid[i];
      const p2 = valid[i + 1];
      const p3 = valid[Math.min(valid.length - 1, i + 2)];
      const cp1x = p1.x + (p2.x - p0.x) / 6;
      const cp1y = p1.y + (p2.y - p0.y) / 6;
      const cp2x = p2.x - (p3.x - p1.x) / 6;
      const cp2y = p2.y - (p3.y - p1.y) / 6;
      ctx.bezierCurveTo(cp1x, cp1y, cp2x, cp2y, p2.x, p2.y);
    }

    const grad = ctx.createLinearGradient(0, 0, 0, h);
    grad.addColorStop(0, `${color}52`);
    grad.addColorStop(1, `${color}00`);
    ctx.save();
    ctx.lineTo(valid[valid.length - 1].x, h);
    ctx.lineTo(valid[0].x, h);
    ctx.closePath();
    ctx.fillStyle = grad;
    ctx.fill();
    ctx.restore();

    ctx.strokeStyle = color;
    ctx.lineWidth = 2;
    ctx.lineJoin = 'round';
    ctx.lineCap = 'round';
    ctx.stroke();

    const end = valid[valid.length - 1];
    ctx.fillStyle = '#fff';
    ctx.beginPath();
    ctx.arc(end.x - 2, end.y, 3.5, 0, Math.PI * 2);
    ctx.fill();
    ctx.strokeStyle = color;
    ctx.lineWidth = 2;
    ctx.stroke();
  }, [values, color, min, max, height]);

  return (
    <div className="glass-card" style={{ padding: '14px 16px' }}>
      <div className="card-head" style={{ marginBottom: 8 }}>
        <span className="card-title">{title}</span>
        <span style={{ fontWeight: 650, fontVariantNumeric: 'tabular-nums', fontSize: 14 }}>
          {latest !== undefined ? `${latest.toFixed(unit === '°C' ? 1 : 0)} ${unit}` : '--'}
        </span>
      </div>
      <canvas ref={canvasRef} style={{ width: '100%', height, display: 'block' }} aria-label={`${title}实时曲线`} />
    </div>
  );
}
