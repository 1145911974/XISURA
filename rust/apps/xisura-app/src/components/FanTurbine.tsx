import { useEffect, useRef } from 'react';

interface FanTurbineProps {
  label: string;
  roleColor: string;
  rpm: number | null;
  tempC: number | null;
}

const MAX_RPM = 7000;
const BLADE_COUNT = 9;
// Exact blade geometry from release108 FanAssembly.xaml.cs
const BLADE_PATH =
  'M 230,195 C 185,155 169,83 193,51 A 216,216 0 0 1 305,47 C 278,91 298,154 281,195 C 263,191 245,191 230,195 Z';

/**
 * Exact 1:1 port of release108 FanAssembly.xaml + FanAssembly.xaml.cs
 * upgraded with a physics-inertia rAF angular-velocity rotor:
 * speeding up or coasting down glides smoothly with zero phase snapping.
 */
export function FanTurbine({ label, roleColor, rpm, tempC }: FanTurbineProps) {
  const safeRpm = rpm ?? 0;
  const pct = Math.max(0, Math.min(100, (safeRpm / MAX_RPM) * 100));
  const idSafe = label.replace(/\s+/g, '-');

  const rotorRef = useRef<SVGGElement | null>(null);
  const angleRef = useRef(0);
  const velRef = useRef(0);
  const targetVelRef = useRef(0);

  // Update target angular velocity (deg/sec) whenever RPM changes
  targetVelRef.current = safeRpm <= 100 ? 0 : Math.min(1080, (safeRpm / 5800) * 860);

  useEffect(() => {
    const prefersReduced =
      typeof window !== 'undefined' &&
      window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
    if (prefersReduced) return;

    let rafId = 0;
    let lastTs = performance.now();

    const step = (ts: number) => {
      const dt = Math.min(0.05, Math.max(0.001, (ts - lastTs) / 1000));
      lastTs = ts;

      const target = targetVelRef.current;
      // Smooth exponential damping for realistic inertia spin-up & coast-down
      velRef.current += (target - velRef.current) * Math.min(1, dt * 2.8);
      if (target === 0 && Math.abs(velRef.current) < 0.8) {
        velRef.current = 0;
      }

      if (velRef.current !== 0) {
        angleRef.current = (angleRef.current + velRef.current * dt) % 360;
        if (rotorRef.current) {
          rotorRef.current.setAttribute('transform', `rotate(${angleRef.current.toFixed(2)} 256 256)`);
        }
      }

      if (!document.hidden) {
        rafId = window.requestAnimationFrame(step);
      } else {
        rafId = window.requestAnimationFrame(step);
      }
    };

    rafId = window.requestAnimationFrame(step);
    return () => window.cancelAnimationFrame(rafId);
  }, []);

  const ticks = [
    { y: 7, text: '7000' },
    { y: 32, text: '5600' },
    { y: 57, text: '4200' },
    { y: 82, text: '2800' },
    { y: 107, text: '1400' },
    { y: 132, text: '0' },
  ];

  return (
    <div style={{ display: 'grid', gridTemplateColumns: '188px 1fr 74px', columnGap: 18, alignItems: 'center', width: 530, margin: '0 auto', padding: '0 12px' }}>
      {/* 188×188 FanAssembly */}
      <svg
        width={188}
        height={188}
        viewBox="0 0 512 512"
        style={{ display: 'block' }}
        aria-label={`${label} 涡轮风扇`}
      >
        <defs>
          <radialGradient id={`fan-halo-${idSafe}`} cx="50%" cy="50%" r="50%">
            <stop offset="0%" stopColor={roleColor} stopOpacity="0" />
            <stop offset="72%" stopColor={roleColor} stopOpacity="0" />
            <stop offset="81%" stopColor={roleColor} stopOpacity="0.62" />
            <stop offset="88%" stopColor={roleColor} stopOpacity="0.28" />
            <stop offset="95%" stopColor={roleColor} stopOpacity="0.08" />
            <stop offset="100%" stopColor={roleColor} stopOpacity="0" />
          </radialGradient>
          <linearGradient id={`blade-grad-${idSafe}`} x1="18%" y1="0%" x2="86%" y2="100%">
            <stop offset="0%" stopColor="#4E545E" />
            <stop offset="46%" stopColor="#1F232A" />
            <stop offset="100%" stopColor="#090B0F" />
          </linearGradient>
        </defs>

        {/* Ambient Halo */}
        <circle
          cx="256"
          cy="256"
          r="256"
          fill={`url(#fan-halo-${idSafe})`}
          opacity={safeRpm > 100 ? Math.min(0.95, 0.52 + (pct / 100) * 0.45) : 0.34}
          style={{ transition: 'opacity 0.5s ease' }}
        />

        {/* Concentric Metallic Housing Rings (exact radii from FanAssembly.xaml) */}
        <circle cx="256" cy="256" r="222" fill="#090B0F" stroke="#3E434B" strokeWidth="8" />
        <circle cx="256" cy="256" r="212" fill="#11141A" stroke="#747A83" strokeWidth="3" />
        <circle cx="256" cy="256" r="196" fill="#07090D" stroke="#252A31" strokeWidth="12" />
        <circle
          cx="256"
          cy="256"
          r="190"
          fill="none"
          stroke={roleColor}
          strokeWidth="8"
          opacity={safeRpm > 100 ? 0.84 : 0.48}
          style={{ transition: 'opacity 0.4s ease' }}
        />
        <circle cx="256" cy="256" r="183" fill="#05070A" stroke="#565C65" strokeWidth="2" />

        {/* 9 Sculpted Aerodynamic Blades with Physics-Inertia Rotation */}
        <g transform="translate(256,256) scale(0.832) translate(-256,-256)">
          <g ref={rotorRef}>
            {Array.from({ length: BLADE_COUNT }).map((_, i) => (
              <path
                key={i}
                d={BLADE_PATH}
                fill={`url(#blade-grad-${idSafe})`}
                stroke="#05070A"
                strokeWidth="3"
                transform={`rotate(${(i * 360) / BLADE_COUNT} 256 256)`}
              />
            ))}
          </g>
        </g>

        <circle cx="256" cy="256" r="183" fill="none" stroke="#686E77" strokeWidth="3" />

        {/* 5-Layer Metallic CenterCap */}
        <circle cx="256" cy="256" r="80" fill="#07090C" />
        <circle cx="256" cy="256" r="74" fill="#2D3137" stroke="#777D85" strokeWidth="2" />
        <circle cx="256" cy="256" r="56" fill="#171A1F" stroke="#555B63" strokeWidth="2" />
        <circle cx="256" cy="256" r="42" fill="#2B3036" opacity="0.72" />
        <circle cx="256" cy="256" r="32" fill="rgba(255,255,255,0.20)" />
      </svg>

      {/* Center Readout Stack */}
      <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
        <span style={{ fontSize: 17, fontWeight: 600, color: '#fff' }}>{label}</span>
        <div className="tabular" style={{ fontSize: 27, fontWeight: 600, color: '#fff', lineHeight: 1.05, whiteSpace: 'nowrap' }}>
          {rpm != null ? `${rpm} RPM` : '-- RPM'}
        </div>
        <span className="tabular" style={{ fontSize: 13.5, color: 'rgba(229,233,240,0.72)' }}>
          {tempC != null ? `${tempC.toFixed(1)} °C` : '-- °C'}
        </span>
      </div>

      {/* Right Capsule Bar + Meniscus Specular + Tick Lines (7000..0) */}
      <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
        <span style={{ fontSize: 11, color: '#fff' }}>RPM</span>
        <div style={{ position: 'relative', width: 74, height: 139 }}>
          <div
            style={{
              position: 'absolute',
              left: 0,
              top: 7,
              width: 24,
              height: 125,
              borderRadius: 10,
              background: '#111318',
              border: '1px solid #747980',
              padding: 2,
              display: 'flex',
              alignItems: 'flex-end',
              overflow: 'hidden',
            }}
          >
            <div
              style={{
                position: 'relative',
                width: '100%',
                height: `${pct}%`,
                borderRadius: 7,
                background: roleColor,
                boxShadow: pct > 2 ? `0 0 12px ${roleColor}` : 'none',
                transition: 'height 0.42s cubic-bezier(0.22,1,0.36,1), box-shadow 0.3s ease',
              }}
            >
              {pct > 8 && (
                <div
                  style={{
                    position: 'absolute',
                    left: 2,
                    right: 2,
                    top: 2,
                    height: 4,
                    borderRadius: 99,
                    background: 'rgba(255,255,255,0.42)',
                  }}
                />
              )}
            </div>
          </div>
          <svg width="74" height="139" style={{ position: 'absolute', inset: 0, pointerEvents: 'none' }}>
            {ticks.map((t) => (
              <g key={t.text}>
                <line x1="30" x2="36" y1={t.y} y2={t.y} stroke="#90949A" strokeWidth="1" />
                <text x="42" y={t.y + 3.5} fontSize="10" fill="rgba(229,233,240,0.72)" className="tabular">
                  {t.text}
                </text>
              </g>
            ))}
          </svg>
        </div>
      </div>
    </div>
  );
}
