interface CpuBoundaryGaugeProps {
  tempC: number | null;
  tempLimitC: number;
  powerW: number | null;
  powerLimitW: number;
  freqMhz: number | null;
}

/**
 * Concentric radial CPU operating boundary instrument matching v1.0.174 CpuOperatingBoundaryV2.
 */
export function CpuBoundaryGauge({
  tempC,
  tempLimitC,
  powerW,
  powerLimitW,
  freqMhz,
}: CpuBoundaryGaugeProps) {
  const cx = 120;
  const cy = 120;

  // Helper to draw a 260-degree open arc starting from 140deg clockwise
  const polar = (r: number, deg: number) => {
    const rad = (deg * Math.PI) / 180;
    return { x: cx + r * Math.cos(rad), y: cy + r * Math.sin(rad) };
  };
  const arcPath = (r: number, startDeg: number, sweepDeg: number) => {
    const clamped = Math.max(2, Math.min(358, sweepDeg));
    const s = polar(r, startDeg);
    const e = polar(r, startDeg + clamped);
    const large = clamped > 180 ? 1 : 0;
    return `M ${s.x.toFixed(1)} ${s.y.toFixed(1)} A ${r} ${r} 0 ${large} 1 ${e.x.toFixed(1)} ${e.y.toFixed(1)}`;
  };

  const start = 140;
  const totalSweep = 260;

  const tempFrac = tempC != null ? Math.max(0.03, Math.min(1, tempC / Math.max(45, tempLimitC))) : 0;
  const pwrFrac = powerW != null ? Math.max(0.03, Math.min(1, powerW / Math.max(20, powerLimitW))) : 0;
  const freqFrac = freqMhz != null ? Math.max(0.04, Math.min(1, freqMhz / 5400)) : 0;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 10 }}>
      <svg viewBox="0 0 240 226" style={{ width: 236, height: 222, display: 'block' }} aria-label="CPU 运行边界仪表">
        {/* Outer Ring: Temperature */}
        <path d={arcPath(96, start, totalSweep)} fill="none" stroke="rgba(255,255,255,0.09)" strokeWidth="10" strokeLinecap="round" />
        {tempC != null && (
          <path
            d={arcPath(96, start, totalSweep * tempFrac)}
            fill="none"
            stroke="#ff244f"
            strokeWidth="10"
            strokeLinecap="round"
            style={{ filter: 'drop-shadow(0 0 8px rgba(255,36,79,0.55))', transition: 'all 0.35s ease' }}
          />
        )}

        {/* Middle Ring: Package Power */}
        <path d={arcPath(77, start, totalSweep)} fill="none" stroke="rgba(255,255,255,0.08)" strokeWidth="9" strokeLinecap="round" />
        {powerW != null && (
          <path
            d={arcPath(77, start, totalSweep * pwrFrac)}
            fill="none"
            stroke="#ff7a1a"
            strokeWidth="9"
            strokeLinecap="round"
            style={{ filter: 'drop-shadow(0 0 7px rgba(255,122,26,0.5))', transition: 'all 0.35s ease' }}
          />
        )}

        {/* Inner Ring: Core Clock */}
        <path d={arcPath(60, start, totalSweep)} fill="none" stroke="rgba(255,255,255,0.07)" strokeWidth="7" strokeLinecap="round" />
        {freqMhz != null && (
          <path
            d={arcPath(60, start, totalSweep * freqFrac)}
            fill="none"
            stroke="var(--accent)"
            strokeWidth="7"
            strokeLinecap="round"
            style={{ filter: 'drop-shadow(0 0 7px rgba(var(--accent-rgb),0.55))', transition: 'all 0.35s ease' }}
          />
        )}

        {/* Center Readout */}
        <text x={cx} y={cy - 8} textAnchor="middle" fill="#fff" fontSize="30" fontWeight="680" className="tabular">
          {tempC != null ? `${tempC.toFixed(0)}°` : '--'}
        </text>
        <text x={cx} y={cy + 14} textAnchor="middle" fill="rgba(226,232,244,0.7)" fontSize="11.5" fontWeight="550">
          上限 {tempLimitC}°C
        </text>
        <text x={cx} y={cy + 36} textAnchor="middle" fill="var(--accent)" fontSize="13.5" fontWeight="640" className="tabular">
          {powerW != null ? `${powerW.toFixed(1)} W` : '-- W'}
        </text>
      </svg>

      <div style={{ display: 'flex', justifyContent: 'center', gap: 18, fontSize: 11.5, color: 'rgba(226,232,244,0.74)' }}>
        <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
          <span style={{ width: 8, height: 8, borderRadius: '50%', background: '#ff244f' }} />
          温度 {tempC != null ? `${tempC.toFixed(0)}/${tempLimitC}°C` : '--'}
        </span>
        <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
          <span style={{ width: 8, height: 8, borderRadius: '50%', background: '#ff7a1a' }} />
          功耗 {powerW != null ? `${powerW.toFixed(0)}/${powerLimitW}W` : '--'}
        </span>
        <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
          <span style={{ width: 8, height: 8, borderRadius: '50%', background: 'var(--accent)' }} />
          频率 {freqMhz != null ? `${(freqMhz / 1000).toFixed(2)}G` : '--'}
        </span>
      </div>
    </div>
  );
}
