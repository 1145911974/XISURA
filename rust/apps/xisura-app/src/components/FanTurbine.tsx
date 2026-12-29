interface FanTurbineProps {
  label: string;
  roleColor: string;
  rpm: number | null;
  tempC: number | null;
  dutyHint?: number;
}

const MAX_RPM = 7000;
const BLADES = 11;

export function FanTurbine({ label, roleColor, rpm, tempC, dutyHint }: FanTurbineProps) {
  const safeRpm = rpm ?? 0;
  const pct = Math.max(0, Math.min(100, (safeRpm / MAX_RPM) * 100));
  const spinDur = safeRpm <= 100 ? '0s' : `${Math.max(0.32, Math.min(4.2, 5200 / safeRpm)).toFixed(2)}s`;
  const segments = 12;

  return (
    <div className="fan-turbine-unit" style={{ gridTemplateColumns: '172px 1fr 62px', gap: 18 }}>
      {/* Dual-ring brushed metallic turbine assembly */}
      <div style={{ position: 'relative', width: 172, height: 172, display: 'grid', placeItems: 'center' }}>
        <svg
          viewBox="0 0 200 200"
          style={{ width: 172, height: 172, display: 'block', '--spin-dur': spinDur } as React.CSSProperties}
          aria-label={`${label} 涡轮风扇可视化`}
        >
          <defs>
            <radialGradient id={`halo-${label}`} cx="50%" cy="50%" r="50%">
              <stop offset="55%" stopColor={roleColor} stopOpacity="0.22" />
              <stop offset="100%" stopColor={roleColor} stopOpacity="0" />
            </radialGradient>
            <radialGradient id={`hub-${label}`} cx="38%" cy="32%" r="68%">
              <stop offset="0%" stopColor="#64748b" />
              <stop offset="55%" stopColor="#1e293b" />
              <stop offset="100%" stopColor="#090d14" />
            </radialGradient>
          </defs>
          <circle cx="100" cy="100" r="96" fill={`url(#halo-${label})`} />
          <circle cx="100" cy="100" r="84" fill="#070a0f" stroke="#334155" strokeWidth="6" />
          <circle cx="100" cy="100" r="76" fill="#0c1119" stroke={roleColor} strokeWidth="2.4" opacity="0.88" style={{ filter: `drop-shadow(0 0 8px ${roleColor})` }} />
          <circle cx="100" cy="100" r="70" fill="#05070b" stroke="#475569" strokeWidth="1" />

          <g className={safeRpm > 100 ? 'turbine-rotor' : undefined}>
            {Array.from({ length: BLADES }).map((_, i) => {
              const deg = (i * 360) / BLADES;
              return (
                <path
                  key={i}
                  d="M100 100 C104 72, 118 46, 134 38 C122 58, 114 78, 108 100 Z"
                  fill="rgba(148,163,184,0.34)"
                  stroke="rgba(226,232,240,0.45)"
                  strokeWidth="0.7"
                  transform={`rotate(${deg} 100 100)`}
                />
              );
            })}
          </g>

          <circle cx="100" cy="100" r="24" fill={`url(#hub-${label})`} stroke="#94a3b8" strokeWidth="1.5" />
          <circle cx="100" cy="100" r="10" fill="#0f172a" stroke={roleColor} strokeWidth="1.6" />
        </svg>
      </div>

      {/* Telemetry readout */}
      <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
        <div style={{ display: 'inline-flex', alignItems: 'center', gap: 7 }}>
          <span style={{ width: 8, height: 8, borderRadius: '50%', background: roleColor, boxShadow: `0 0 10px ${roleColor}` }} />
          <span style={{ fontSize: 13.5, fontWeight: 650 }}>{label}</span>
        </div>
        <div className="tabular" style={{ fontFamily: 'var(--font-display)', fontSize: 36, fontWeight: 700, lineHeight: 1.05 }}>
          {rpm != null ? rpm : '--'}
          <span style={{ fontSize: 14, fontWeight: 500, color: 'var(--text-muted)', marginLeft: 5 }}>RPM</span>
        </div>
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          <span className="badge tabular">{tempC != null ? `${tempC.toFixed(1)} °C` : '-- °C'}</span>
          <span className="badge tabular">{dutyHint != null ? `目标 ${dutyHint}%` : `负载 ${pct.toFixed(0)}%`}</span>
        </div>
      </div>

      {/* Vertical segmented 0–7000 RPM level bar */}
      <div style={{ display: 'flex', alignItems: 'stretch', gap: 6, height: 144 }}>
        <div style={{ flex: 1, display: 'flex', flexDirection: 'column-reverse', gap: 3, justifyContent: 'space-between' }}>
          {Array.from({ length: segments }).map((_, i) => {
            const threshold = ((i + 1) / segments) * 100;
            const lit = pct >= threshold - 4;
            return (
              <div
                key={i}
                style={{
                  flex: 1,
                  borderRadius: 2.5,
                  background: lit ? roleColor : 'rgba(255,255,255,0.09)',
                  boxShadow: lit ? `0 0 7px ${roleColor}` : 'none',
                  transition: 'background 0.25s ease',
                }}
              />
            );
          })}
        </div>
        <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', fontSize: 9.5, color: 'var(--text-muted)', fontVariantNumeric: 'tabular-nums' }}>
          <span>7k</span>
          <span>5.6k</span>
          <span>4.2k</span>
          <span>2.8k</span>
          <span>1.4k</span>
          <span>0</span>
        </div>
      </div>
    </div>
  );
}
