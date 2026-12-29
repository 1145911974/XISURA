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

function describeArc(cx: number, cy: number, r: number, startDeg: number, sweepDeg: number): string {
  const clamped = Math.max(0.5, Math.min(359.5, sweepDeg));
  const start = polarToCartesian(cx, cy, r, startDeg);
  const end = polarToCartesian(cx, cy, r, startDeg + clamped);
  const largeArc = clamped > 180 ? 1 : 0;
  return `M ${start.x.toFixed(2)} ${start.y.toFixed(2)} A ${r} ${r} 0 ${largeArc} 1 ${end.x.toFixed(2)} ${end.y.toFixed(2)}`;
}

/**
 * 1:1 CpuOperatingBoundaryV2.xaml (430 × 342px):
 * - 4 separate 74° quadrant arcs around r=116 center (170,170):
 *     Temp (188°, red), Power (278°, amber), Voltage (8°, purple), Frequency (98°, cyan)
 * - 12 clock ticks around outer perimeter
 * - Central 114×114 CPU die with 6 top pins + 6 bottom pins
 * - 4 corner stat blocks matching exact XAML colors & typography
 */
export function CpuBoundaryGauge({
  tempC,
  tempLimitC,
  powerW,
  powerLimitW,
  freqMhz,
  freqLimitMhz,
  voltageMv = null,
  curveNote = '自动',
}: CpuBoundaryGaugeProps) {
  const cx = 170;
  const cy = 170;
  const r = 116;
  const sweepMax = 74;

  const tempFrac = tempC != null ? Math.max(0.04, Math.min(1, tempC / Math.max(1, tempLimitC))) : 0;
  const powerFrac = powerW != null ? Math.max(0.04, Math.min(1, powerW / Math.max(1, powerLimitW))) : 0;
  const freqCap = freqLimitMhz > 0 ? freqLimitMhz : 5400;
  const freqFrac = freqMhz != null ? Math.max(0.04, Math.min(1, freqMhz / freqCap)) : 0;
  const voltFrac = voltageMv != null ? Math.max(0.04, Math.min(1, (voltageMv - 400) / 1100)) : 0.42;

  const pinXs = [127, 144, 161, 178, 195, 212];
  const ticks = Array.from({ length: 12 }, (_, i) => {
    const ang = i * 30;
    const isMajor = i % 3 === 0;
    const p1 = polarToCartesian(cx, cy, 161, ang);
    const p2 = polarToCartesian(cx, cy, 143, ang);
    return { p1, p2, isMajor };
  });

  return (
    <div style={{ position: 'relative', width: 430, height: 342, margin: '0 auto', userSelect: 'none' }} className="tabular">
      {/* Center 340×340 Quadrant Gauge SVG */}
      <svg
        width={340}
        height={340}
        viewBox="0 0 340 340"
        style={{ position: 'absolute', left: 45, top: 1, display: 'block' }}
        aria-label="CPU 四象限运行边界"
      >
        <defs>
          <linearGradient id="cb-temp" x1="0" y1="1" x2="1" y2="0">
            <stop offset="0%" stopColor="#FF1747" />
            <stop offset="100%" stopColor="#FF627B" />
          </linearGradient>
          <linearGradient id="cb-pwr" x1="0" y1="0" x2="1" y2="1">
            <stop offset="0%" stopColor="#FFB22F" />
            <stop offset="100%" stopColor="#FF7B1C" />
          </linearGradient>
          <linearGradient id="cb-volt" x1="1" y1="0" x2="0" y2="1">
            <stop offset="0%" stopColor="#D769FF" />
            <stop offset="100%" stopColor="#9F3CFF" />
          </linearGradient>
          <linearGradient id="cb-freq" x1="1" y1="1" x2="0" y2="0">
            <stop offset="0%" stopColor="#23B4FF" />
            <stop offset="100%" stopColor="#43D6FF" />
          </linearGradient>
        </defs>

        {/* Subtle Guide Rings */}
        <circle cx={cx} cy={cy} r={150} fill="none" stroke="rgba(255,255,255,0.085)" strokeWidth="2" />
        <circle cx={cx} cy={cy} r={135} fill="none" stroke="rgba(255,255,255,0.055)" strokeWidth="1" />
        <circle cx={cx} cy={cy} r={105} fill="none" stroke="rgba(255,255,255,0.095)" strokeWidth="1" />

        {/* Base Tracks (strokeWidth=22, round cap) */}
        <path d={describeArc(cx, cy, r, 188, sweepMax)} fill="none" stroke="rgba(255,49,86,0.31)" strokeWidth="22" strokeLinecap="round" />
        <path d={describeArc(cx, cy, r, 278, sweepMax)} fill="none" stroke="rgba(159,159,47,0.31)" strokeWidth="22" strokeLinecap="round" />
        <path d={describeArc(cx, cy, r, 8, sweepMax)} fill="none" stroke="rgba(186,67,255,0.34)" strokeWidth="22" strokeLinecap="round" />
        <path d={describeArc(cx, cy, r, 98, sweepMax)} fill="none" stroke="rgba(41,200,255,0.34)" strokeWidth="22" strokeLinecap="round" />

        {/* Intermediate Tinted Inner Arcs (#88 layer matching CpuOperatingBoundaryV2.xaml) */}
        {tempFrac > 0 && (
          <path d={describeArc(cx, cy, r, 188, sweepMax * tempFrac)} fill="none" stroke="rgba(255,49,86,0.53)" strokeWidth="22" strokeLinecap="round" />
        )}
        {powerFrac > 0 && (
          <path d={describeArc(cx, cy, r, 278, sweepMax * powerFrac)} fill="none" stroke="rgba(159,159,47,0.53)" strokeWidth="22" strokeLinecap="round" />
        )}
        {voltFrac > 0 && (
          <path d={describeArc(cx, cy, r, 8, sweepMax * voltFrac)} fill="none" stroke="rgba(186,67,255,0.53)" strokeWidth="22" strokeLinecap="round" />
        )}
        {freqFrac > 0 && (
          <path d={describeArc(cx, cy, r, 98, sweepMax * freqFrac)} fill="none" stroke="rgba(41,200,255,0.53)" strokeWidth="22" strokeLinecap="round" />
        )}

        {/* Active Inner Progress Arcs (strokeWidth=11, round cap) */}
        {tempFrac > 0 && (
          <path d={describeArc(cx, cy, r, 188, sweepMax * tempFrac)} fill="none" stroke="url(#cb-temp)" strokeWidth="11" strokeLinecap="round" />
        )}
        {powerFrac > 0 && (
          <path d={describeArc(cx, cy, r, 278, sweepMax * powerFrac)} fill="none" stroke="url(#cb-pwr)" strokeWidth="11" strokeLinecap="round" />
        )}
        {voltFrac > 0 && (
          <path d={describeArc(cx, cy, r, 8, sweepMax * voltFrac)} fill="none" stroke="url(#cb-volt)" strokeWidth="11" strokeLinecap="round" />
        )}
        {freqFrac > 0 && (
          <path d={describeArc(cx, cy, r, 98, sweepMax * freqFrac)} fill="none" stroke="url(#cb-freq)" strokeWidth="11" strokeLinecap="round" />
        )}

        {/* 12 Perimeter Ticks */}
        {ticks.map((t, i) => (
          <line
            key={i}
            x1={t.p1.x}
            y1={t.p1.y}
            x2={t.p2.x}
            y2={t.p2.y}
            stroke={t.isMajor ? 'rgba(255,255,255,0.44)' : 'rgba(255,255,255,0.32)'}
            strokeWidth="2"
          />
        ))}

        {/* Top & Bottom CPU Chip Pins */}
        {pinXs.map((px) => (
          <g key={px}>
            <line x1={px} y1={107} x2={px} y2={113} stroke="rgba(255,255,255,0.5)" strokeWidth="1.5" />
            <line x1={px} y1={227} x2={px} y2={233} stroke="rgba(255,255,255,0.5)" strokeWidth="1.5" />
          </g>
        ))}

        {/* Center CPU Chip (114×114 at 113,113) */}
        <rect x={113} y={113} width={114} height={114} rx={13} fill="rgba(8,11,17,0.95)" stroke="rgba(255,255,255,0.5)" strokeWidth="2" />
        <rect x={122} y={122} width={96} height={96} rx={8} fill="rgba(21,25,31,0.54)" stroke="rgba(255,255,255,0.22)" strokeWidth="1" />
        <text x={170} y={175} textAnchor="middle" fill="#FFFFFF" fontSize="20" fontWeight="600">CPU</text>
        <text x={170} y={194} textAnchor="middle" fill="rgba(229,233,240,0.68)" fontSize="9.5">
          {tempC != null ? '实时' : '未连接'}
        </text>
      </svg>

      {/* Top-Left: CPU 温度 */}
      <div style={{ position: 'absolute', left: 0, top: 0, display: 'flex', flexDirection: 'column', gap: 2 }}>
        <span style={{ fontSize: 30, fontWeight: 600, color: '#FF3156', lineHeight: '38px', whiteSpace: 'nowrap' }}>
          {tempC != null ? `${tempC.toFixed(0)} °C` : '-- °C'}
        </span>
        <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.72)' }}>CPU 温度</span>
        <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.68)' }}>上限 {tempLimitC}°C</span>
      </div>

      {/* Top-Right: 封装功耗 */}
      <div style={{ position: 'absolute', right: 0, top: 0, display: 'flex', flexDirection: 'column', alignItems: 'flex-end', gap: 2 }}>
        <span style={{ fontSize: 30, fontWeight: 600, color: '#FF9F2F', lineHeight: '38px', whiteSpace: 'nowrap' }}>
          {powerW != null ? `${powerW.toFixed(0)} W` : '-- W'}
        </span>
        <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.72)' }}>封装功耗</span>
        <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.68)' }}>上限 {powerLimitW} W</span>
      </div>

      {/* Bottom-Left: 核心频率（平滑） */}
      <div style={{ position: 'absolute', left: 0, bottom: 0, display: 'flex', flexDirection: 'column', gap: 2 }}>
        <span style={{ fontSize: 26, fontWeight: 600, color: '#29C8FF', lineHeight: '36px', whiteSpace: 'nowrap' }}>
          {freqMhz != null ? `${freqMhz.toFixed(0)} MHz` : '-- MHz'}
        </span>
        <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.72)' }}>核心频率（平滑）</span>
        <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.68)' }}>
          {freqLimitMhz > 0 ? `上限 ${freqLimitMhz} MHz` : '上限 不限制'}
        </span>
      </div>

      {/* Bottom-Right: 核心电压 */}
      <div style={{ position: 'absolute', right: 0, bottom: 0, display: 'flex', flexDirection: 'column', alignItems: 'flex-end', gap: 2 }}>
        <span style={{ fontSize: 26, fontWeight: 600, color: '#BA43FF', lineHeight: '36px', whiteSpace: 'nowrap' }}>
          {voltageMv != null ? `${voltageMv.toFixed(0)} mV` : '-- mV'}
        </span>
        <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.72)' }}>核心电压</span>
        <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.68)' }}>{curveNote}</span>
      </div>
    </div>
  );
}
