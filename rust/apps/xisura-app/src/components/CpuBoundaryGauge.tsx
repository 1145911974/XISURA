import { useSmoothedValues } from '../hooks/useSmoothedValues';

interface CpuBoundaryGaugeProps {
  tempC: number | null;
  tempLimitC: number;
  powerW: number | null;
  powerLimitW: number;
  freqMhz: number | null;
  freqLimitMhz: number;
  voltageMv?: number | null;
  curveNote?: string;
}

function hexPoints(cx: number, cy: number, r: number): Array<[number, number]> {
  // Flat-left/right pointy-top hexagon matching the XISURA logo silhouette
  return Array.from({ length: 6 }, (_, i) => {
    const rad = ((i * 60 - 90) * Math.PI) / 180;
    return [cx + r * Math.cos(rad), cy + r * Math.sin(rad)];
  });
}

function roundedHexPath(cx: number, cy: number, r: number, corner = 10): string {
  const pts = hexPoints(cx, cy, r);
  const segs: string[] = [];
  for (let i = 0; i < 6; i++) {
    const prev = pts[(i + 5) % 6];
    const curr = pts[i];
    const next = pts[(i + 1) % 6];
    const v1x = prev[0] - curr[0];
    const v1y = prev[1] - curr[1];
    const l1 = Math.hypot(v1x, v1y);
    const v2x = next[0] - curr[0];
    const v2y = next[1] - curr[1];
    const l2 = Math.hypot(v2x, v2y);
    const c = Math.min(corner, l1 * 0.35, l2 * 0.35);
    const p1x = curr[0] + (v1x / l1) * c;
    const p1y = curr[1] + (v1y / l1) * c;
    const p2x = curr[0] + (v2x / l2) * c;
    const p2y = curr[1] + (v2y / l2) * c;
    segs.push(
      `${i === 0 ? 'M' : 'L'} ${p1x.toFixed(2)},${p1y.toFixed(2)} Q ${curr[0].toFixed(2)},${curr[1].toFixed(2)} ${p2x.toFixed(2)},${p2y.toFixed(2)}`,
    );
  }
  return `${segs.join(' ')} Z`;
}

function hexSegmentArc(
  cx: number,
  cy: number,
  r: number,
  startDeg: number,
  endDeg: number,
): string {
  const toPt = (deg: number) => {
    const rad = (deg * Math.PI) / 180;
    return { x: cx + r * Math.cos(rad), y: cy + r * Math.sin(rad) };
  };
  const s = toPt(startDeg);
  const e = toPt(endDeg);
  const sweep = Math.abs(endDeg - startDeg);
  return `M ${s.x.toFixed(2)} ${s.y.toFixed(2)} A ${r} ${r} 0 ${sweep > 180 ? 1 : 0} ${endDeg >= startDeg ? 1 : 0} ${e.x.toFixed(2)} ${e.y.toFixed(2)}`;
}

/**
 * XISURA Hex-Wave Obsidian CPU Operating Boundary Instrument (430 × 342px).
 * Matches the XISURA hexagonal wave brand language with 30 FPS exponentially smoothed
 * boundary arcs, luminous tip pips, and an embossed metallic hex-silicon core.
 */
export function CpuBoundaryGauge({
  tempC,
  tempLimitC,
  powerW,
  powerLimitW,
  freqMhz,
  freqLimitMhz,
  voltageMv = null,
  curveNote = '沿用 BIOS',
}: CpuBoundaryGaugeProps) {
  const sv = useSmoothedValues({ tempC, powerW, freqMhz, voltageMv }, 260);
  const cx = 215;
  const cy = 171;
  const arcR = 88;

  const tempFrac = sv.tempC != null ? Math.max(0.05, Math.min(1, sv.tempC / Math.max(1, tempLimitC))) : 0;
  const powerFrac = sv.powerW != null ? Math.max(0.05, Math.min(1, sv.powerW / Math.max(1, powerLimitW))) : 0;
  const freqCap = freqLimitMhz > 0 ? freqLimitMhz : 5400;
  const freqFrac = sv.freqMhz != null ? Math.max(0.05, Math.min(1, sv.freqMhz / freqCap)) : 0;
  const voltFrac = sv.voltageMv != null ? Math.max(0.05, Math.min(1, (sv.voltageMv - 450) / 1050)) : 0.34;

  const outerHexVerts = hexPoints(cx, cy, 118);

  const quads = [
    { id: 'temp', start: 194, span: 62, frac: tempFrac, color: '#FF3B5C', grad: 'url(#xh-temp)', track: 'rgba(255,59,92,0.16)' },
    { id: 'pwr',  start: 284, span: 62, frac: powerFrac, color: '#FF8A2B', grad: 'url(#xh-pwr)', track: 'rgba(255,138,43,0.16)' },
    { id: 'freq', start: 14,  span: 62, frac: freqFrac, color: '#38BDF8', grad: 'url(#xh-freq)', track: 'rgba(56,189,248,0.16)' },
    { id: 'volt', start: 104, span: 62, frac: voltFrac, color: '#A86BFF', grad: 'url(#xh-volt)', track: 'rgba(168,107,255,0.16)' },
  ];

  const leaders = [
    { x1: 128, y1: 112, x2: 108, y2: 78, x3: 88, y3: 78, color: '#FF3B5C' },
    { x1: 302, y1: 112, x2: 322, y2: 78, x3: 342, y3: 78, color: '#FF8A2B' },
    { x1: 128, y1: 230, x2: 108, y2: 266, x3: 88, y3: 266, color: '#A86BFF' },
    { x1: 302, y1: 230, x2: 322, y2: 266, x3: 342, y3: 266, color: '#38BDF8' },
  ];

  return (
    <div style={{ position: 'relative', width: 430, height: 342, margin: '0 auto', userSelect: 'none' }} className="tabular">
      <svg
        width={430}
        height={342}
        viewBox="0 0 430 342"
        style={{ position: 'absolute', inset: 0, display: 'block' }}
        aria-label="XISURA CPU 运行边界"
      >
        <defs>
          <radialGradient id="xh-glow" cx="50%" cy="50%" r="50%">
            <stop offset="0%" stopColor="rgba(var(--accent-rgb), 0.16)" />
            <stop offset="65%" stopColor="rgba(var(--accent-rgb), 0.04)" />
            <stop offset="100%" stopColor="rgba(0,0,0,0)" />
          </radialGradient>
          <linearGradient id="xh-core-fill" x1="0" y1="0" x2="1" y2="1">
            <stop offset="0%" stopColor="#1e2736" />
            <stop offset="50%" stopColor="#0d121c" />
            <stop offset="100%" stopColor="#161d2b" />
          </linearGradient>
          <linearGradient id="xh-temp" x1="0" y1="1" x2="1" y2="0">
            <stop offset="0%" stopColor="#E11D48" />
            <stop offset="100%" stopColor="#FF6B81" />
          </linearGradient>
          <linearGradient id="xh-pwr" x1="0" y1="0" x2="1" y2="1">
            <stop offset="0%" stopColor="#FBBF24" />
            <stop offset="100%" stopColor="#FF7A1A" />
          </linearGradient>
          <linearGradient id="xh-freq" x1="1" y1="0" x2="0" y2="1">
            <stop offset="0%" stopColor="#7DD3FC" />
            <stop offset="100%" stopColor="#0EA5E9" />
          </linearGradient>
          <linearGradient id="xh-volt" x1="1" y1="1" x2="0" y2="0">
            <stop offset="0%" stopColor="#C084FC" />
            <stop offset="100%" stopColor="#7C3AED" />
          </linearGradient>
          <clipPath id="xh-core-clip">
            <path d={roundedHexPath(cx, cy, 52, 12)} />
          </clipPath>
        </defs>

        {/* Soft mode-accent radial aura behind hex */}
        <circle cx={cx} cy={cy} r={126} fill="url(#xh-glow)" />

        {/* Outer XISURA Hex Wireframe */}
        <path
          d={roundedHexPath(cx, cy, 118, 18)}
          fill="rgba(8,12,20,0.22)"
          stroke="rgba(255,255,255,0.13)"
          strokeWidth="1.2"
        />
        <path
          d={roundedHexPath(cx, cy, 108, 16)}
          fill="none"
          stroke="rgba(255,255,255,0.06)"
          strokeWidth="1"
          strokeDasharray="3 6"
        />

        {/* Vertex accent micro-dots echoing precision engineering */}
        {outerHexVerts.map(([vx, vy], i) => (
          <circle key={i} cx={vx} cy={vy} r="2.2" fill="rgba(var(--accent-rgb), 0.72)" />
        ))}

        {/* Leader lines */}
        {leaders.map((l, idx) => (
          <g key={idx}>
            <polyline
              points={`${l.x1},${l.y1} ${l.x2},${l.y2} ${l.x3},${l.y3}`}
              fill="none"
              stroke="rgba(255,255,255,0.18)"
              strokeWidth="1"
              strokeLinejoin="round"
            />
            <circle cx={l.x1} cy={l.y1} r="2.2" fill={l.color} />
          </g>
        ))}

        {/* 4 Smoothed Quadrant Boundary Arcs */}
        {quads.map((q) => {
          const endDeg = q.start + q.span * q.frac;
          const rad = (endDeg * Math.PI) / 180;
          const tx = cx + arcR * Math.cos(rad);
          const ty = cy + arcR * Math.sin(rad);
          return (
            <g key={q.id}>
              <path
                d={hexSegmentArc(cx, cy, arcR, q.start, q.start + q.span)}
                fill="none"
                stroke={q.track}
                strokeWidth="7"
                strokeLinecap="round"
              />
              {q.frac > 0 && (
                <>
                  <path
                    d={hexSegmentArc(cx, cy, arcR, q.start, endDeg)}
                    fill="none"
                    stroke={q.color}
                    strokeOpacity="0.24"
                    strokeWidth="13"
                    strokeLinecap="round"
                  />
                  <path
                    d={hexSegmentArc(cx, cy, arcR, q.start, endDeg)}
                    fill="none"
                    stroke={q.grad}
                    strokeWidth="7"
                    strokeLinecap="round"
                  />
                  <circle cx={tx} cy={ty} r="4.2" fill="#FFFFFF" stroke={q.color} strokeWidth="2" />
                </>
              )}
            </g>
          );
        })}

        {/* Central XISURA Hex-Silicon Core with subtle embossed Wave watermark */}
        <path
          d={roundedHexPath(cx, cy, 56, 13)}
          fill="url(#xh-core-fill)"
          stroke="rgba(var(--accent-rgb), 0.52)"
          strokeWidth="1.5"
        />
        <g clipPath="url(#xh-core-clip)" opacity="0.24">
          <path
            d={`M ${cx - 56},${cy + 6} C ${cx - 34},${cy + 20} ${cx - 22},${cy - 22} ${cx - 2},${cy - 20} C ${cx + 18},${cy - 18} ${cx + 28},${cy + 24} ${cx + 56},${cy + 10}`}
            fill="none"
            stroke="var(--accent)"
            strokeWidth="11"
            strokeLinecap="round"
          />
          <path
            d={`M ${cx - 56},${cy + 6} C ${cx - 34},${cy + 20} ${cx - 22},${cy - 22} ${cx - 2},${cy - 20} C ${cx + 18},${cy - 18} ${cx + 28},${cy + 24} ${cx + 56},${cy + 10}`}
            fill="none"
            stroke="#FFFFFF"
            strokeWidth="3.2"
            strokeLinecap="round"
          />
        </g>
        <path
          d={roundedHexPath(cx, cy, 48, 11)}
          fill="none"
          stroke="rgba(255,255,255,0.22)"
          strokeWidth="1"
        />
        <text x={cx} y={cy - 10} textAnchor="middle" fill="rgba(255,255,255,0.68)" fontSize="9.5" fontWeight="600" letterSpacing="1.8">
          CPU
        </text>
        <text x={cx} y={cy + 14} textAnchor="middle" fill="#FFFFFF" fontSize="22" fontWeight="650">
          {sv.tempC != null ? `${sv.tempC.toFixed(0)}°` : '--'}
        </text>
      </svg>

      {/* Top-Left: 温度墙 */}
      <div style={{ position: 'absolute', left: 0, top: 34, display: 'flex', flexDirection: 'column', gap: 1 }}>
        <span style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.68)' }}>温度墙</span>
        <span style={{ fontSize: 24, fontWeight: 650, color: '#FF4D6A', lineHeight: '29px', whiteSpace: 'nowrap' }}>
          {sv.tempC != null ? `${sv.tempC.toFixed(0)}°C` : '--°C'}
        </span>
        <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.52)' }}>上限 {tempLimitC}°C</span>
      </div>

      {/* Top-Right: 持续功耗 */}
      <div style={{ position: 'absolute', right: 0, top: 34, display: 'flex', flexDirection: 'column', alignItems: 'flex-end', gap: 1 }}>
        <span style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.68)' }}>持续功耗</span>
        <span style={{ fontSize: 24, fontWeight: 650, color: '#FF9B42', lineHeight: '29px', whiteSpace: 'nowrap' }}>
          {sv.powerW != null ? `${sv.powerW.toFixed(0)} W` : '-- W'}
        </span>
        <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.52)' }}>上限 {powerLimitW} W</span>
      </div>

      {/* Bottom-Left: 曲线优化 */}
      <div style={{ position: 'absolute', left: 0, bottom: 26, display: 'flex', flexDirection: 'column', gap: 1 }}>
        <span style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.68)' }}>曲线优化</span>
        <span style={{ fontSize: 20, fontWeight: 650, color: '#C084FC', lineHeight: '26px', whiteSpace: 'nowrap' }}>
          {sv.voltageMv != null ? `${sv.voltageMv.toFixed(0)} mV` : '-- mV'}
        </span>
        <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.52)' }}>{curveNote}</span>
      </div>

      {/* Bottom-Right: 频率上限 */}
      <div style={{ position: 'absolute', right: 0, bottom: 26, display: 'flex', flexDirection: 'column', alignItems: 'flex-end', gap: 1 }}>
        <span style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.68)' }}>频率上限</span>
        <span style={{ fontSize: 20, fontWeight: 650, color: '#38BDF8', lineHeight: '26px', whiteSpace: 'nowrap' }}>
          {sv.freqMhz != null ? `${sv.freqMhz.toFixed(0)} MHz` : '-- MHz'}
        </span>
        <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.52)' }}>
          {freqLimitMhz > 0 ? `上限 ${freqLimitMhz} MHz` : '不限制'}
        </span>
      </div>
    </div>
  );
}
