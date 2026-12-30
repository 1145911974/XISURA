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

function semiPt(cx: number, cy: number, r: number, frac: number): { x: number; y: number } {
  // 180° (left) -> 360° (right)
  const rad = ((180 + Math.max(0, Math.min(1, frac)) * 180) * Math.PI) / 180;
  return { x: cx + r * Math.cos(rad), y: cy + r * Math.sin(rad) };
}

function semiArcPath(cx: number, cy: number, r: number, startFrac: number, endFrac: number): string {
  const s = semiPt(cx, cy, r, startFrac);
  const e = semiPt(cx, cy, r, endFrac);
  return `M ${s.x.toFixed(2)} ${s.y.toFixed(2)} A ${r} ${r} 0 0 1 ${e.x.toFixed(2)} ${e.y.toFixed(2)}`;
}

/**
 * Flagship OEM-grade CPU Operating Boundary Instrument (430 × 342px).
 * - Top Zone (188px): Precision 180° dual-arc Thermal × Power cockpit dial with 40 calibration ticks,
 *   wall notch marker, luminous live tip pip, hero temperature readout & headroom status badge.
 * - Bottom Zone (142px): Flat 2×2 architectural telemetry rail matrix separated by 1px hairlines.
 * - Isolated 30 FPS exponential smoothing so PerformancePage never re-renders mid-tween.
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
  const cy = 158;
  const outerR = 126;
  const innerR = 108;

  const tempMin = 30;
  const tempMax = 105;
  const tempFrac = sv.tempC != null ? Math.max(0.02, Math.min(1, (sv.tempC - tempMin) / (tempMax - tempMin))) : 0;
  const wallFrac = Math.max(0.05, Math.min(1, (tempLimitC - tempMin) / (tempMax - tempMin)));
  const powerFrac = sv.powerW != null ? Math.max(0.02, Math.min(1, sv.powerW / Math.max(1, powerLimitW))) : 0;
  const freqCap = freqLimitMhz > 0 ? freqLimitMhz : 5400;
  const freqFrac = sv.freqMhz != null ? Math.max(0.02, Math.min(1, sv.freqMhz / freqCap)) : 0;
  const voltFrac = sv.voltageMv != null ? Math.max(0.02, Math.min(1, (sv.voltageMv - 500) / 1000)) : 0;

  const headroom = sv.tempC != null ? Math.round(tempLimitC - sv.tempC) : null;
  const statusColor =
    headroom == null ? '#64748b' : headroom >= 20 ? '#34d399' : headroom >= 8 ? '#fbbf24' : '#f87171';
  const statusText =
    headroom == null
      ? '等待遥测读回'
      : headroom >= 20
      ? `热余量 ${headroom}°C · 充裕`
      : headroom >= 8
      ? `热余量 ${headroom}°C · 均衡`
      : `热余量 ${Math.max(0, headroom)}°C · 接近温墙`;

  const tempTip = semiPt(cx, cy, outerR, tempFrac);
  const wallIn = semiPt(cx, cy, outerR - 8, wallFrac);
  const wallOut = semiPt(cx, cy, outerR + 9, wallFrac);

  const ticks = Array.from({ length: 41 }, (_, i) => {
    const f = i / 40;
    const isMajor = i % 10 === 0;
    const isMid = i % 5 === 0 && !isMajor;
    const p1 = semiPt(cx, cy, outerR + 13, f);
    const p2 = semiPt(cx, cy, outerR + (isMajor ? 22 : isMid ? 18.5 : 16), f);
    return { p1, p2, isMajor, isMid };
  });

  const freqLabel =
    sv.freqMhz != null ? `${(sv.freqMhz / 1000).toFixed(2)} GHz` : '-- GHz';
  const freqCapLabel =
    freqLimitMhz > 0 ? `上限 ${(freqLimitMhz / 1000).toFixed(1)} GHz` : '上限 不限制';

  return (
    <div
      className="tabular"
      style={{
        width: '100%',
        height: 342,
        display: 'flex',
        flexDirection: 'column',
        justifyContent: 'space-between',
        userSelect: 'none',
      }}
    >
      {/* Top Zone: Precision 180° Dual-Arc Thermal × Power Cockpit */}
      <svg
        width="100%"
        height={188}
        viewBox="0 0 430 188"
        style={{ display: 'block', overflow: 'visible' }}
        aria-label="CPU 运行边界双弧仪表"
      >
        <defs>
          <linearGradient id="cockpit-thermal" x1="0" y1="0" x2="1" y2="0">
            <stop offset="0%" stopColor="#38BDF8" />
            <stop offset="52%" stopColor="#FBBF24" />
            <stop offset="100%" stopColor="#FF3B5C" />
          </linearGradient>
          <linearGradient id="cockpit-power" x1="0" y1="0" x2="1" y2="0">
            <stop offset="0%" stopColor="#FF8A2B" />
            <stop offset="100%" stopColor="#FBBF24" />
          </linearGradient>
          <radialGradient id="cockpit-aura" cx="50%" cy="84%" r="54%">
            <stop offset="0%" stopColor="rgba(var(--accent-rgb), 0.16)" />
            <stop offset="68%" stopColor="rgba(var(--accent-rgb), 0.03)" />
            <stop offset="100%" stopColor="rgba(0,0,0,0)" />
          </radialGradient>
        </defs>

        {/* Subtle ambient dome wash inside cockpit */}
        <path d={semiArcPath(cx, cy, outerR, 0, 1) + ` L ${cx} ${cy} Z`} fill="url(#cockpit-aura)" />

        {/* 40 Outer Calibration Ticks */}
        {ticks.map((tk, i) => (
          <line
            key={i}
            x1={tk.p1.x}
            y1={tk.p1.y}
            x2={tk.p2.x}
            y2={tk.p2.y}
            stroke={tk.isMajor ? 'rgba(255,255,255,0.52)' : tk.isMid ? 'rgba(255,255,255,0.28)' : 'rgba(255,255,255,0.12)'}
            strokeWidth={tk.isMajor ? 1.5 : 1}
            strokeLinecap="round"
          />
        ))}

        {/* Scale Endpoint Micro Labels */}
        <text x={cx - outerR - 14} y={cy + 16} textAnchor="middle" fill="rgba(255,255,255,0.40)" fontSize="9.5">30°</text>
        <text x={cx + outerR + 14} y={cy + 16} textAnchor="middle" fill="rgba(255,255,255,0.40)" fontSize="9.5">105°</text>

        {/* Primary Thermal Track + Active Spectrum Arc */}
        <path d={semiArcPath(cx, cy, outerR, 0, 1)} fill="none" stroke="rgba(255,255,255,0.10)" strokeWidth="10" strokeLinecap="round" />
        {tempFrac > 0 && (
          <>
            <path d={semiArcPath(cx, cy, outerR, 0, tempFrac)} fill="none" stroke="url(#cockpit-thermal)" strokeWidth="16" strokeOpacity="0.20" strokeLinecap="round" />
            <path d={semiArcPath(cx, cy, outerR, 0, tempFrac)} fill="none" stroke="url(#cockpit-thermal)" strokeWidth="10" strokeLinecap="round" />
            <circle cx={tempTip.x} cy={tempTip.y} r="5.2" fill="#FFFFFF" stroke="#0d1320" strokeWidth="2" />
          </>
        )}

        {/* Crisp Radial Temperature Wall Notch */}
        <line
          x1={wallIn.x}
          y1={wallIn.y}
          x2={wallOut.x}
          y2={wallOut.y}
          stroke="#FFFFFF"
          strokeWidth="2.2"
          strokeLinecap="round"
        />

        {/* Secondary Inner Power Envelope Arc */}
        <path d={semiArcPath(cx, cy, innerR, 0, 1)} fill="none" stroke="rgba(255,255,255,0.08)" strokeWidth="4.5" strokeLinecap="round" />
        {powerFrac > 0 && (
          <path d={semiArcPath(cx, cy, innerR, 0, powerFrac)} fill="none" stroke="url(#cockpit-power)" strokeWidth="4.5" strokeLinecap="round" />
        )}

        {/* Center Hero Readout */}
        <text x={cx} y={cy - 58} textAnchor="middle" fill="rgba(255,255,255,0.58)" fontSize="11" fontWeight="560" letterSpacing="1.2">
          CPU 核心温度
        </text>
        <text x={cx} y={cy - 12} textAnchor="middle" fill="#FFFFFF" fontSize="42" fontWeight="680" letterSpacing="-0.8">
          {sv.tempC != null ? sv.tempC.toFixed(0) : '--'}
          <tspan fontSize="20" fontWeight="560" fill="rgba(255,255,255,0.72)"> °C</tspan>
        </text>

        {/* Subtle Status Pill */}
        <g transform={`translate(${cx}, ${cy + 11})`}>
          <rect x="-78" y="-11" width="156" height="22" rx="11" fill="rgba(255,255,255,0.06)" stroke="rgba(255,255,255,0.12)" strokeWidth="1" />
          <circle cx="-63" cy="0" r="3.4" fill={statusColor} />
          <text x="6" y="3.8" textAnchor="middle" fill="rgba(255,255,255,0.84)" fontSize="10.8" fontWeight="550">
            {statusText}
          </text>
        </g>
      </svg>

      {/* Bottom Zone: 2×2 Architectural Telemetry Rail Matrix (1px cross-hairlines, ZERO box-in-box) */}
      <div
        style={{
          height: 142,
          display: 'grid',
          gridTemplateColumns: '1fr 1px 1fr',
          gridTemplateRows: '1fr 1px 1fr',
          borderTop: '1px solid rgba(255,255,255,0.10)',
        }}
      >
        {/* Cell 1: 温度边界 */}
        <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 7, padding: '0 16px 0 4px' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
            <span style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.62)' }}>温度边界</span>
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.46)' }}>上限 {tempLimitC} °C</span>
          </div>
          <span style={{ fontSize: 20, fontWeight: 650, color: '#FFFFFF', lineHeight: 1 }}>
            {sv.tempC != null ? `${sv.tempC.toFixed(0)} °C` : '-- °C'}
          </span>
          <div className="thermal-spectrum-bar" style={{ height: 4, borderRadius: 999 }}>
            <div className="thermal-dot" style={{ left: `${(tempFrac * 100).toFixed(1)}%`, width: 9, height: 9, borderWidth: 1.5, transition: 'none' }} />
            <div className="thermal-wall-tick" style={{ left: `${(wallFrac * 100).toFixed(1)}%`, width: 2.5, top: -3, bottom: -3 }} />
          </div>
        </div>

        <div style={{ background: 'rgba(255,255,255,0.10)', margin: '10px 0' }} />

        {/* Cell 2: 封装功耗 SPL */}
        <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 7, padding: '0 4px 0 16px' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
            <span style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.62)' }}>封装功耗</span>
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.46)' }}>上限 {powerLimitW} W</span>
          </div>
          <span style={{ fontSize: 20, fontWeight: 650, color: '#FFFFFF', lineHeight: 1 }}>
            {sv.powerW != null ? `${sv.powerW.toFixed(0)} W` : '-- W'}
          </span>
          <div style={{ height: 4, borderRadius: 999, background: 'rgba(255,255,255,0.10)', overflow: 'hidden' }}>
            <div style={{ width: `${(powerFrac * 100).toFixed(1)}%`, height: '100%', borderRadius: 999, background: 'linear-gradient(90deg, #FF7A1A 0%, #FBBF24 100%)' }} />
          </div>
        </div>

        <div style={{ background: 'rgba(255,255,255,0.10)' }} />
        <div style={{ background: 'rgba(255,255,255,0.10)' }} />
        <div style={{ background: 'rgba(255,255,255,0.10)' }} />

        {/* Cell 3: 核心频率 */}
        <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 7, padding: '0 16px 0 4px' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
            <span style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.62)' }}>核心频率</span>
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.46)' }}>{freqCapLabel}</span>
          </div>
          <span style={{ fontSize: 20, fontWeight: 650, color: '#FFFFFF', lineHeight: 1 }}>{freqLabel}</span>
          <div style={{ height: 4, borderRadius: 999, background: 'rgba(255,255,255,0.10)', overflow: 'hidden' }}>
            <div style={{ width: `${(freqFrac * 100).toFixed(1)}%`, height: '100%', borderRadius: 999, background: 'linear-gradient(90deg, #0EA5E9 0%, #7DD3FC 100%)' }} />
          </div>
        </div>

        <div style={{ background: 'rgba(255,255,255,0.10)', margin: '10px 0' }} />

        {/* Cell 4: 电压 / 曲线 */}
        <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 7, padding: '0 4px 0 16px' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
            <span style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.62)' }}>核心电压</span>
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.46)' }}>{curveNote}</span>
          </div>
          <span style={{ fontSize: 20, fontWeight: 650, color: '#FFFFFF', lineHeight: 1 }}>
            {sv.voltageMv != null ? `${sv.voltageMv.toFixed(0)} mV` : '-- mV'}
          </span>
          <div style={{ height: 4, borderRadius: 999, background: 'rgba(255,255,255,0.10)', overflow: 'hidden' }}>
            <div style={{ width: `${(voltFrac * 100).toFixed(1)}%`, height: '100%', borderRadius: 999, background: 'linear-gradient(90deg, #7C3AED 0%, #C084FC 100%)' }} />
          </div>
        </div>
      </div>
    </div>
  );
}
