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

function polarToCartesian(cx: number, cy: number, r: number, angleDeg: number) {
  const rad = (angleDeg * Math.PI) / 180;
  return { x: cx + r * Math.cos(rad), y: cy + r * Math.sin(rad) };
}

function describeArc(cx: number, cy: number, r: number, startDeg: number, endDeg: number): string {
  const sweep = endDeg - startDeg;
  const clamped = Math.max(0.5, Math.min(359.5, Math.abs(sweep)));
  const start = polarToCartesian(cx, cy, r, startDeg);
  const end = polarToCartesian(cx, cy, r, startDeg + (sweep >= 0 ? clamped : -clamped));
  const largeArc = clamped > 180 ? 1 : 0;
  const sweepFlag = sweep >= 0 ? 1 : 0;
  return `M ${start.x.toFixed(2)} ${start.y.toFixed(2)} A ${r} ${r} 0 ${largeArc} ${sweepFlag} ${end.x.toFixed(2)} ${end.y.toFixed(2)}`;
}

/**
 * Aerospace precision concentric CPU operating boundary instrument (430 × 342px).
 * - 60-tick compass bezel ring around a sleek 4-quadrant arc array
 * - Glowing tip indicators + fine elbow leader lines to 4 corner stats
 * - Layered brushed metallic CPU silicon die core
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
  const cx = 215;
  const cy = 171;
  const bezelR = 108;
  const arcR = 88;
  const guideR = 63;

  const tempFrac = tempC != null ? Math.max(0.06, Math.min(1, tempC / Math.max(1, tempLimitC))) : 0;
  const powerFrac = powerW != null ? Math.max(0.06, Math.min(1, powerW / Math.max(1, powerLimitW))) : 0;
  const freqCap = freqLimitMhz > 0 ? freqLimitMhz : 5400;
  const freqFrac = freqMhz != null ? Math.max(0.06, Math.min(1, freqMhz / freqCap)) : 0;
  const voltFrac = voltageMv != null ? Math.max(0.06, Math.min(1, (voltageMv - 450) / 1050)) : 0.36;

  // 4 symmetric 66° quadrant arcs with crisp breathing gaps
  const quadrants = [
    {
      id: 'temp',
      start: 192,
      span: 66,
      frac: tempFrac,
      color: '#FF3B5C',
      grad: 'url(#aero-temp)',
      track: 'rgba(255, 59, 92, 0.16)',
    },
    {
      id: 'pwr',
      start: 282,
      span: 66,
      frac: powerFrac,
      color: '#FF8A2B',
      grad: 'url(#aero-pwr)',
      track: 'rgba(255, 138, 43, 0.16)',
    },
    {
      id: 'freq',
      start: 12,
      span: 66,
      frac: freqFrac,
      color: '#38BDF8',
      grad: 'url(#aero-freq)',
      track: 'rgba(56, 189, 248, 0.16)',
    },
    {
      id: 'volt',
      start: 102,
      span: 66,
      frac: voltFrac,
      color: '#A86BFF',
      grad: 'url(#aero-volt)',
      track: 'rgba(168, 107, 255, 0.16)',
    },
  ];

  // 60 aerospace compass ticks (major every 5 ticks / 30°, medium every 15°)
  const ticks = Array.from({ length: 60 }, (_, i) => {
    const ang = i * 6;
    const isMajor = i % 5 === 0;
    const isCardinal = i % 15 === 0;
    const inner = isCardinal ? bezelR - 9 : isMajor ? bezelR - 6 : bezelR - 3.5;
    const p1 = polarToCartesian(cx, cy, inner, ang);
    const p2 = polarToCartesian(cx, cy, bezelR, ang);
    return { p1, p2, isMajor, isCardinal };
  });

  // Fine elbow leader lines anchoring corner callouts to quadrant midpoints
  const leaders = [
    { x1: 132, y1: 108, x2: 112, y2: 78, x3: 92, y3: 78, color: 'rgba(255,59,92,0.52)' },
    { x1: 298, y1: 108, x2: 318, y2: 78, x3: 338, y3: 78, color: 'rgba(255,138,43,0.52)' },
    { x1: 132, y1: 234, x2: 112, y2: 266, x3: 92, y3: 266, color: 'rgba(168,107,255,0.52)' },
    { x1: 298, y1: 234, x2: 318, y2: 266, x3: 338, y3: 266, color: 'rgba(56,189,248,0.52)' },
  ];

  const pinOffsets = [-22, -13, -4, 4, 13, 22];

  return (
    <div style={{ position: 'relative', width: 430, height: 342, margin: '0 auto', userSelect: 'none' }} className="tabular">
      <svg
        width={430}
        height={342}
        viewBox="0 0 430 342"
        style={{ position: 'absolute', inset: 0, display: 'block' }}
        aria-label="CPU 运行边界仪表"
      >
        <defs>
          <radialGradient id="aero-halo" cx="50%" cy="50%" r="50%">
            <stop offset="0%" stopColor="rgba(255,255,255,0.06)" />
            <stop offset="68%" stopColor="rgba(10,14,24,0.34)" />
            <stop offset="100%" stopColor="rgba(10,14,24,0)" />
          </radialGradient>
          <linearGradient id="aero-substrate" x1="0" y1="0" x2="1" y2="1">
            <stop offset="0%" stopColor="#1e2533" />
            <stop offset="50%" stopColor="#0e131d" />
            <stop offset="100%" stopColor="#161c28" />
          </linearGradient>
          <linearGradient id="aero-ihs" x1="0" y1="0" x2="1" y2="1">
            <stop offset="0%" stopColor="#353f52" />
            <stop offset="48%" stopColor="#1d2431" />
            <stop offset="100%" stopColor="#2a3242" />
          </linearGradient>
          <linearGradient id="aero-temp" x1="0" y1="1" x2="1" y2="0">
            <stop offset="0%" stopColor="#E11D48" />
            <stop offset="100%" stopColor="#FF6B81" />
          </linearGradient>
          <linearGradient id="aero-pwr" x1="0" y1="0" x2="1" y2="1">
            <stop offset="0%" stopColor="#FBBF24" />
            <stop offset="100%" stopColor="#FF7A1A" />
          </linearGradient>
          <linearGradient id="aero-freq" x1="1" y1="0" x2="0" y2="1">
            <stop offset="0%" stopColor="#7DD3FC" />
            <stop offset="100%" stopColor="#0EA5E9" />
          </linearGradient>
          <linearGradient id="aero-volt" x1="1" y1="1" x2="0" y2="0">
            <stop offset="0%" stopColor="#C084FC" />
            <stop offset="100%" stopColor="#7C3AED" />
          </linearGradient>
        </defs>

        {/* Subtle instrument halo backdrop */}
        <circle cx={cx} cy={cy} r={126} fill="url(#aero-halo)" />

        {/* Outer compass ring */}
        <circle cx={cx} cy={cy} r={bezelR + 5} fill="none" stroke="rgba(255,255,255,0.08)" strokeWidth="1" />
        <circle cx={cx} cy={cy} r={bezelR} fill="none" stroke="rgba(255,255,255,0.12)" strokeWidth="1" />

        {/* 60 precision ticks */}
        {ticks.map((t, idx) => (
          <line
            key={idx}
            x1={t.p1.x}
            y1={t.p1.y}
            x2={t.p2.x}
            y2={t.p2.y}
            stroke={t.isCardinal ? 'rgba(255,255,255,0.52)' : t.isMajor ? 'rgba(255,255,255,0.28)' : 'rgba(255,255,255,0.12)'}
            strokeWidth={t.isCardinal ? 1.5 : 1}
            strokeLinecap="round"
          />
        ))}

        {/* Leader lines */}
        {leaders.map((l, idx) => (
          <g key={idx}>
            <polyline
              points={`${l.x1},${l.y1} ${l.x2},${l.y2} ${l.x3},${l.y3}`}
              fill="none"
              stroke="rgba(255,255,255,0.20)"
              strokeWidth="1"
              strokeLinejoin="round"
            />
            <circle cx={l.x1} cy={l.y1} r="2.1" fill={l.color} />
          </g>
        ))}

        {/* Inner dashed guide ring */}
        <circle
          cx={cx}
          cy={cy}
          r={guideR}
          fill="none"
          stroke="rgba(255,255,255,0.14)"
          strokeWidth="1"
          strokeDasharray="2 5"
        />

        {/* 4 sleek quadrant arcs + glowing tip dots */}
        {quadrants.map((q) => {
          const endDeg = q.start + q.span * q.frac;
          const tip = polarToCartesian(cx, cy, arcR, endDeg);
          return (
            <g key={q.id}>
              <path
                d={describeArc(cx, cy, arcR, q.start, q.start + q.span)}
                fill="none"
                stroke={q.track}
                strokeWidth="7.5"
                strokeLinecap="round"
              />
              {q.frac > 0 && (
                <>
                  <path
                    d={describeArc(cx, cy, arcR, q.start, endDeg)}
                    fill="none"
                    stroke={q.color}
                    strokeOpacity="0.24"
                    strokeWidth="13"
                    strokeLinecap="round"
                    style={{ transition: 'd 0.35s ease' }}
                  />
                  <path
                    d={describeArc(cx, cy, arcR, q.start, endDeg)}
                    fill="none"
                    stroke={q.grad}
                    strokeWidth="7.5"
                    strokeLinecap="round"
                    style={{ transition: 'd 0.35s ease' }}
                  />
                  <circle cx={tip.x} cy={tip.y} r="4.2" fill="#FFFFFF" stroke={q.color} strokeWidth="2" />
                </>
              )}
            </g>
          );
        })}

        {/* Metallic CPU Silicon Die (4-side micro pins + chamfered substrate + brushed IHS) */}
        <g>
          {pinOffsets.map((off) => (
            <g key={off} stroke="rgba(255,255,255,0.38)" strokeWidth="1.6" strokeLinecap="round">
              <line x1={cx + off} y1={cy - 42} x2={cx + off} y2={cy - 37} />
              <line x1={cx + off} y1={cy + 37} x2={cx + off} y2={cy + 42} />
              <line x1={cx - 42} y1={cy + off} x2={cx - 37} y2={cy + off} />
              <line x1={cx + 37} y1={cy + off} x2={cx + 42} y2={cy + off} />
            </g>
          ))}
          <rect
            x={cx - 37}
            y={cy - 37}
            width={74}
            height={74}
            rx={14}
            fill="url(#aero-substrate)"
            stroke="rgba(255,255,255,0.28)"
            strokeWidth="1.2"
          />
          <rect
            x={cx - 24}
            y={cy - 24}
            width={48}
            height={48}
            rx={9}
            fill="url(#aero-ihs)"
            stroke="rgba(255,255,255,0.42)"
            strokeWidth="1"
          />
          {/* Subtle micro alignment notch */}
          <path d={`M ${cx - 31},${cy - 25} L ${cx - 25},${cy - 31}`} stroke="rgba(255,255,255,0.45)" strokeWidth="1.4" strokeLinecap="round" />
          <text x={cx} y={cy - 4} textAnchor="middle" fill="rgba(255,255,255,0.68)" fontSize="9.5" fontWeight="600" letterSpacing="1.4">
            CPU
          </text>
          <text x={cx} y={cy + 15} textAnchor="middle" fill="#FFFFFF" fontSize="18" fontWeight="650">
            {tempC != null ? `${tempC.toFixed(0)}°` : '--'}
          </text>
        </g>
      </svg>

      {/* Top-Left: 温度墙 */}
      <div style={{ position: 'absolute', left: 0, top: 34, display: 'flex', flexDirection: 'column', gap: 1 }}>
        <span style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.68)' }}>温度墙</span>
        <span style={{ fontSize: 24, fontWeight: 650, color: '#FF4D6A', lineHeight: '29px', whiteSpace: 'nowrap' }}>
          {tempC != null ? `${tempC.toFixed(0)}°C` : '--°C'}
        </span>
        <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.52)' }}>上限 {tempLimitC}°C</span>
      </div>

      {/* Top-Right: 持续功耗 */}
      <div style={{ position: 'absolute', right: 0, top: 34, display: 'flex', flexDirection: 'column', alignItems: 'flex-end', gap: 1 }}>
        <span style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.68)' }}>持续功耗</span>
        <span style={{ fontSize: 24, fontWeight: 650, color: '#FF9B42', lineHeight: '29px', whiteSpace: 'nowrap' }}>
          {powerW != null ? `${powerW.toFixed(0)} W` : '-- W'}
        </span>
        <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.52)' }}>上限 {powerLimitW} W</span>
      </div>

      {/* Bottom-Left: 曲线优化 */}
      <div style={{ position: 'absolute', left: 0, bottom: 26, display: 'flex', flexDirection: 'column', gap: 1 }}>
        <span style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.68)' }}>曲线优化</span>
        <span style={{ fontSize: 20, fontWeight: 650, color: '#C084FC', lineHeight: '26px', whiteSpace: 'nowrap' }}>
          {voltageMv != null ? `${voltageMv.toFixed(0)} mV` : '-- mV'}
        </span>
        <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.52)' }}>{curveNote}</span>
      </div>

      {/* Bottom-Right: 频率偏移 */}
      <div style={{ position: 'absolute', right: 0, bottom: 26, display: 'flex', flexDirection: 'column', alignItems: 'flex-end', gap: 1 }}>
        <span style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.68)' }}>频率上限</span>
        <span style={{ fontSize: 20, fontWeight: 650, color: '#38BDF8', lineHeight: '26px', whiteSpace: 'nowrap' }}>
          {freqMhz != null ? `${freqMhz.toFixed(0)} MHz` : '-- MHz'}
        </span>
        <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.52)' }}>
          {freqLimitMhz > 0 ? `上限 ${freqLimitMhz} MHz` : '不限制'}
        </span>
      </div>
    </div>
  );
}
