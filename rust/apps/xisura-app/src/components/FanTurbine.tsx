interface FanTurbineProps {
  label: string;
  roleColor: string;
  rpm: number | null;
  tempC: number | null;
}

const MAX_RPM = 7000;
const BLADES = 11;

/**
 * Dual-ring metallic turbine + continuous vertical capsule RPM bar matching FanWorkspaceV2.xaml 1:1.
 */
export function FanTurbine({ label, roleColor, rpm, tempC }: FanTurbineProps) {
  const safeRpm = rpm ?? 0;
  const pct = Math.max(0, Math.min(100, (safeRpm / MAX_RPM) * 100));
  const spinDur = safeRpm <= 100 ? '0s' : `${Math.max(0.32, Math.min(4.2, 5200 / safeRpm)).toFixed(2)}s`;

  return (
    <div style={{ display: 'grid', gridTemplateColumns: '176px 1fr 74px', gap: 18, alignItems: 'center', padding: '0 8px' }}>
      {/* Metallic SVG turbine assembly */}
      <div style={{ position: 'relative', width: 176, height: 176, display: 'grid', placeItems: 'center' }}>
        <svg
          viewBox="0 0 200 200"
          style={{ width: 176, height: 176, display: 'block', '--spin-dur': spinDur } as React.CSSProperties}
          aria-label={`${label} 涡轮风扇`}
        >
          <defs>
            <radialGradient id={`halo-${label}`} cx="50%" cy="50%" r="50%">
              <stop offset="55%" stopColor={roleColor} stopOpacity="0.24" />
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
          <circle cx="100" cy="100" r="76" fill="#0c1119" stroke={roleColor} strokeWidth="2.5" style={{ filter: `drop-shadow(0 0 8px ${roleColor})` }} />
          <circle cx="100" cy="100" r="70" fill="#05070b" stroke="#475569" strokeWidth="1" />

          <g className={safeRpm > 100 ? 'turbine-rotor' : undefined}>
            {Array.from({ length: BLADES }).map((_, i) => (
              <path
                key={i}
                d="M100 100 C104 72, 118 46, 134 38 C122 58, 114 78, 108 100 Z"
                fill="rgba(148,163,184,0.34)"
                stroke="rgba(226,232,240,0.45)"
                strokeWidth="0.7"
                transform={`rotate(${(i * 360) / BLADES} 100 100)`}
              />
            ))}
          </g>

          <circle cx="100" cy="100" r="24" fill={`url(#hub-${label})`} stroke="#94a3b8" strokeWidth="1.5" />
          <circle cx="100" cy="100" r="10" fill="#0f172a" stroke={roleColor} strokeWidth="1.6" />
        </svg>
      </div>

      {/* Telemetry readout matching FanWorkspaceV2.xaml */}
      <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
        <span style={{ fontSize: 17, fontWeight: 620 }}>{label}</span>
        <div className="tabular" style={{ fontSize: 29, fontWeight: 660, lineHeight: 1.05 }}>
          {rpm != null ? rpm : '--'} <span style={{ fontSize: 15, fontWeight: 500, color: 'rgba(226,232,244,0.7)' }}>RPM</span>
        </div>
        <span className="card-hint tabular" style={{ fontSize: 13 }}>
          {tempC != null ? `${tempC.toFixed(1)} °C` : '-- °C'}
        </span>
      </div>

      {/* Continuous Vertical Capsule Bar + Scale Ticks (7000..0) */}
      <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'flex-start', gap: 6 }}>
        <span style={{ fontSize: 10.5, color: 'var(--text-muted)' }}>RPM</span>
        <div style={{ display: 'flex', alignItems: 'stretch', gap: 8, height: 126 }}>
          <div className="fan-capsule-track">
            <div
              className="fan-capsule-fill"
              style={{
                height: `${pct}%`,
                background: roleColor,
                boxShadow: `0 0 12px ${roleColor}`,
              }}
            />
          </div>
          <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', fontSize: 9.5, color: 'rgba(226,232,244,0.6)', fontVariantNumeric: 'tabular-nums' }}>
            <span>7000</span>
            <span>5600</span>
            <span>4200</span>
            <span>2800</span>
            <span>1400</span>
            <span>0</span>
          </div>
        </div>
      </div>
    </div>
  );
}
