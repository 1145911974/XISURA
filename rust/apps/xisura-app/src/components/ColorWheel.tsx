import { useEffect, useRef } from 'react';

const SWATCHES: Array<{ name: string; hex: string }> = [
  { name: '极光蓝', hex: '#38a8ff' },
  { name: '冰川青', hex: '#22d3ee' },
  { name: '矩阵绿', hex: '#2ee89a' },
  { name: '电能黄', hex: '#facc15' },
  { name: '炽热橙', hex: '#ff7a18' },
  { name: '狂飙红', hex: '#ff2438' },
  { name: '赛博粉', hex: '#f472b6' },
  { name: '霓虹紫', hex: '#b666ff' },
  { name: '深邃靛', hex: '#6366f1' },
  { name: '纯净白', hex: '#f1f5f9' },
];

interface ColorWheelProps {
  colorHex: string;
  onChange: (hex: string) => void;
}

function rgbToHex(r: number, g: number, b: number): string {
  return `#${[r, g, b].map((n) => Math.max(0, Math.min(255, Math.round(n))).toString(16).padStart(2, '0')).join('')}`;
}

function hexToRgb(hex: string): [number, number, number] {
  const clean = hex.replace('#', '');
  const full = clean.length === 3 ? clean.split('').map((c) => c + c).join('') : clean.padEnd(6, '0').slice(0, 6);
  const n = Number.parseInt(full, 16);
  if (Number.isNaN(n)) return [56, 168, 255];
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

export function ColorWheel({ colorHex, onChange }: ColorWheelProps) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const [r, g, b] = hexToRgb(colorHex);
  const { h, s } = rgbToHsv(r, g, b);
  const size = 134;
  const rad = size / 2;
  const reticleX = rad + Math.cos((h * Math.PI) / 180) * (s * (rad - 6));
  const reticleY = rad + Math.sin((h * Math.PI) / 180) * (s * (rad - 6));

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;
    ctx.clearRect(0, 0, size, size);

    for (let deg = 0; deg < 360; deg += 1) {
      const start = ((deg - 1) * Math.PI) / 180;
      const end = ((deg + 1.5) * Math.PI) / 180;
      const grad = ctx.createRadialGradient(rad, rad, 0, rad, rad, rad);
      grad.addColorStop(0, '#ffffff');
      grad.addColorStop(1, `hsl(${deg}, 100%, 50%)`);
      ctx.beginPath();
      ctx.moveTo(rad, rad);
      ctx.arc(rad, rad, rad - 1, start, end);
      ctx.closePath();
      ctx.fillStyle = grad;
      ctx.fill();
    }
  }, [rad]);

  const pickAt = (e: React.PointerEvent<HTMLCanvasElement>) => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const rect = canvas.getBoundingClientRect();
    const x = ((e.clientX - rect.left) / rect.width) * size;
    const y = ((e.clientY - rect.top) / rect.height) * size;
    const dx = x - rad;
    const dy = y - rad;
    const dist = Math.hypot(dx, dy);
    if (dist > rad - 1) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;
    const px = ctx.getImageData(Math.floor(x), Math.floor(y), 1, 1).data;
    onChange(rgbToHex(px[0], px[1], px[2]));
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 12, justifyContent: 'space-between', flex: 1 }}>
      <div style={{ display: 'flex', alignItems: 'center', gap: 16 }}>
        <div style={{ position: 'relative', width: size, height: size, flexShrink: 0 }}>
          <canvas
            ref={canvasRef}
            width={size}
            height={size}
            style={{
              width: size,
              height: size,
              borderRadius: '50%',
              cursor: 'crosshair',
              border: '2px solid rgba(255,255,255,0.22)',
              boxShadow: `0 0 24px ${colorHex}44`,
              touchAction: 'none',
              display: 'block',
            }}
            onPointerDown={(e) => {
              e.currentTarget.setPointerCapture(e.pointerId);
              pickAt(e);
            }}
            onPointerMove={(e) => {
              if (e.buttons === 1) pickAt(e);
            }}
          />
          <span
            style={{
              position: 'absolute',
              left: reticleX,
              top: reticleY,
              width: 14,
              height: 14,
              borderRadius: '50%',
              border: '2.5px solid #fff',
              boxShadow: '0 0 8px rgba(0,0,0,0.85)',
              transform: 'translate(-50%, -50%)',
              pointerEvents: 'none',
            }}
          />
        </div>

        <div style={{ display: 'flex', flexDirection: 'column', gap: 10, flex: 1 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <span style={{ width: 30, height: 30, borderRadius: 8, background: colorHex, border: '1px solid rgba(255,255,255,0.3)', boxShadow: `0 0 12px ${colorHex}88`, flexShrink: 0 }} />
            <input
              type="text"
              className="xis-input tabular"
              value={colorHex.toUpperCase()}
              style={{ minWidth: 0, width: '100%', height: 32, fontFamily: 'var(--font-mono)', fontSize: 12.5 }}
              aria-label="HEX 颜色值"
              onChange={(e) => {
                if (/^#[0-9a-fA-F]{6}$/.test(e.target.value)) onChange(e.target.value);
              }}
            />
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 6 }}>
            {([['R', r], ['G', g], ['B', b]] as const).map(([lbl, val], idx) => (
              <label key={lbl} style={{ display: 'flex', flexDirection: 'column', gap: 3, fontSize: 10.5, color: 'var(--text-muted)' }}>
                {lbl}
                <input
                  type="number"
                  min={0}
                  max={255}
                  value={val}
                  className="xis-input tabular"
                  style={{ minWidth: 0, width: '100%', height: 30, padding: '0 6px', fontSize: 12 }}
                  onChange={(e) => {
                    const next: [number, number, number] = [r, g, b];
                    next[idx] = Math.max(0, Math.min(255, Number(e.target.value) || 0));
                    onChange(rgbToHex(next[0], next[1], next[2]));
                  }}
                />
              </label>
            ))}
          </div>
        </div>
      </div>

      {/* 10 Enlarged Esports Swatches */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(5, 1fr)', gap: 8 }}>
        {SWATCHES.map((sw) => {
          const active = sw.hex.toLowerCase() === colorHex.toLowerCase();
          return (
            <button
              key={sw.hex}
              type="button"
              title={sw.name}
              aria-label={sw.name}
              onClick={() => onChange(sw.hex)}
              style={{
                height: 26,
                borderRadius: 7,
                border: active ? '2px solid #fff' : '1px solid rgba(255,255,255,0.2)',
                background: sw.hex,
                cursor: 'pointer',
                boxShadow: active ? `0 0 14px ${sw.hex}` : 'none',
                padding: 0,
                transition: 'transform 0.14s ease',
              }}
            />
          );
        })}
      </div>
    </div>
  );
}
