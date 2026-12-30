import { useSpringValue } from './morphEngine';

export type KineticIconName =
  | 'home'
  | 'performance'
  | 'gpu'
  | 'fan'
  | 'lighting'
  | 'automation'
  | 'settings'
  | 'mode-office'
  | 'mode-gaming'
  | 'mode-turbo'
  | 'mode-turbo-quiet'
  | 'mode-turbo-extreme'
  | 'mode-custom'
  | 'mode-custom1'
  | 'mode-custom2'
  | 'mode-custom3'
  | 'mux-hybrid'
  | 'mux-discrete'
  | 'mux-integrated'
  | 'strategy-quiet'
  | 'strategy-balanced'
  | 'strategy-response'
  | 'wifi'
  | 'bluetooth'
  | 'fn-lock'
  | 'win-lock'
  | 'touchpad'
  | 'lid-logo'
  | 'strong-cooling'
  | 'mic-mute'
  | 'keep-awake'
  | 'osd'
  | 'high-refresh'
  | 'auto-schedule'
  | 'kb-backlight'
  | 'cpu'
  | 'gpu-chip'
  | 'ram-stick'
  | 'storage-drive'
  | 'fan-blade';

interface KineticIconProps {
  name: KineticIconName;
  size?: number;
  active?: boolean;
  brightDefault?: boolean;
  className?: string;
}

function rrect(x: number, y: number, w: number, h: number, r: number): string {
  const rad = Math.min(r, w / 2, h / 2);
  return `M ${x + rad},${y} H ${x + w - rad} Q ${x + w},${y} ${x + w},${y + rad} V ${y + h - rad} Q ${x + w},${y + h} ${x + w - rad},${y + h} H ${x + rad} Q ${x},${y + h} ${x},${y + h - rad} V ${y + rad} Q ${x},${y} ${x + rad},${y} Z`;
}

function rotPt(x: number, y: number, deg: number, cx = 12, cy = 12): [number, number] {
  const rad = (deg * Math.PI) / 180;
  const dx = x - cx;
  const dy = y - cy;
  return [cx + dx * Math.cos(rad) - dy * Math.sin(rad), cy + dx * Math.sin(rad) + dy * Math.cos(rad)];
}

function turbineBlade(deg: number): string {
  const pts: Array<[number, number]> = [
    [10.8, 9.6], [9.4, 6.2], [11.4, 2.9], [15.5, 3.6], [17.3, 5.2], [15.6, 8.85], [13.6, 10.1],
  ];
  const r = pts.map(([x, y]) => rotPt(x, y, deg));
  const f = (n: number) => n.toFixed(2);
  return `M ${f(r[0][0])},${f(r[0][1])} C ${f(r[1][0])},${f(r[1][1])} ${f(r[2][0])},${f(r[2][1])} ${f(r[3][0])},${f(r[3][1])} C ${f(r[4][0])},${f(r[4][1])} ${f(r[5][0])},${f(r[5][1])} ${f(r[6][0])},${f(r[6][1])} A 2.4,2.4 0 0 0 ${f(r[0][0])},${f(r[0][1])} Z`;
}

function sparkle4(cx: number, cy: number, outer: number, inner: number): string {
  return `M ${cx},${cy - outer} Q ${cx + inner},${cy - inner} ${cx + outer},${cy} Q ${cx + inner},${cy + inner} ${cx},${cy + outer} Q ${cx - inner},${cy + inner} ${cx - outer},${cy} Q ${cx - inner},${cy - inner} ${cx},${cy - outer} Z`;
}

function threeRotor(cx: number, cy: number, r1: number, r2: number): string {
  return [0, 120, 240]
    .map((deg) => {
      const [x1, y1] = rotPt(cx, cy - r1, deg, cx, cy);
      const [x2, y2] = rotPt(cx, cy - r2, deg, cx, cy);
      return `M ${x1.toFixed(2)},${y1.toFixed(2)} L ${x2.toFixed(2)},${y2.toFixed(2)}`;
    })
    .join(' ');
}

const BRAND_HEX =
  'M 10.62,2.62 C 11.47,2.13 12.53,2.13 13.38,2.62 L 19.62,6.25 C 20.50,6.75 21.03,7.63 21.03,8.63 V 15.37 C 21.03,16.37 20.50,17.25 19.62,17.75 L 13.38,21.38 C 12.53,21.87 11.47,21.87 10.62,21.38 L 4.38,17.75 C 3.50,17.25 2.97,16.37 2.97,15.37 V 8.63 C 2.97,7.63 3.50,6.75 4.38,6.25 Z';
const BRAND_WAVE =
  'M 3.05,12.25 C 5.45,13.65 7.45,8.70 10.15,8.70 C 12.85,8.70 14.05,15.15 16.90,15.15 C 18.70,15.15 19.75,13.15 20.95,11.75';

const HOME_BODY = 'M 4.8,11.1 L 10.7,5.2 Q 12.0,4.0 13.3,5.2 L 19.2,11.1 V 18.1 Q 19.2,20.3 17.0,20.3 H 7.0 Q 4.8,20.3 4.8,18.1 Z';
const HOME_ROOF = 'M 3.2,11.5 L 10.6,4.5 Q 12.0,3.2 13.4,4.5 L 20.8,11.5';
const HOME_DOOR = 'M 9.6,20.3 V 15.5 A 2.4,2.4 0 0 1 14.4,15.5 V 20.3';
const GAUGE_SHELL = 'M 4.4,17.4 A 8.9,8.9 0 1 1 19.6,17.4 Q 18.9,18.6 17.4,18.6 H 6.6 Q 5.1,18.6 4.4,17.4 Z';
const GAUGE_ARC = 'M 6.5,16.1 A 6.6,6.6 0 0 1 17.5,16.1';
const BULB_PATH = 'M 12.0,4.4 A 5.3,5.3 0 0 0 8.6,13.7 C 9.3,14.3 9.7,15.1 9.8,16.1 H 14.2 C 14.3,15.1 14.7,14.3 15.4,13.7 A 5.3,5.3 0 0 0 12.0,4.4 Z';
const GEAR_D =
  'M 10.8,3.2 Q 12,2.9 13.2,3.2 L 13.9,5.3 C 14.5,5.5 15.0,5.8 15.5,6.1 L 17.5,5.1 Q 18.6,5.8 19.2,6.8 L 18.1,8.7 C 18.4,9.2 18.7,9.8 18.9,10.3 L 20.9,10.9 Q 21.1,12 20.9,13.1 L 18.9,13.7 C 18.7,14.3 18.4,14.8 18.1,15.3 L 19.2,17.2 Q 18.5,18.3 17.5,18.9 L 15.5,17.9 C 15.0,18.2 14.5,18.5 13.9,18.7 L 13.2,20.8 Q 12,21.1 10.8,20.8 L 10.1,18.7 C 9.5,18.5 9.0,18.2 8.5,17.9 L 6.5,18.9 Q 5.4,18.2 4.8,17.2 L 5.9,15.3 C 5.6,14.8 5.3,14.3 5.1,13.7 L 3.1,13.1 Q 2.9,12 3.1,10.9 L 5.1,10.3 C 5.3,9.7 5.6,9.2 5.9,8.7 L 4.8,6.8 Q 5.5,5.7 6.5,5.1 L 8.5,6.1 C 9.0,5.8 9.5,5.5 10.1,5.3 Z';
const LAPTOP_LID = rrect(3.4, 3.8, 17.2, 12.0, 2.5);
const LAPTOP_BASE = 'M 2.1,17.4 H 21.9 Q 22.3,17.4 22.0,18.3 C 21.6,19.3 20.6,19.8 19.2,19.8 H 4.8 C 3.4,19.8 2.4,19.3 2.0,18.3 Q 1.7,17.4 2.1,17.4 Z';
const PAD_BODY =
  'M 6.8,6.2 H 17.2 C 19.6,6.2 21.3,7.9 21.7,10.5 L 22.2,15.0 C 22.4,17.0 20.9,18.4 19.1,18.4 C 17.6,18.4 16.5,17.5 15.7,16.1 L 15.0,14.9 H 9.0 L 8.3,16.1 C 7.5,17.5 6.4,18.4 4.9,18.4 C 3.1,18.4 1.6,17.0 1.8,15.0 L 2.3,10.5 C 2.7,7.9 4.4,6.2 6.8,6.2 Z';
const BOLT_D = 'M 12.7,3.8 L 6.3,12.2 Q 5.7,13.0 6.7,13.0 H 11.1 L 10.4,19.6 Q 10.25,20.7 11.05,19.8 L 17.7,11.6 Q 18.3,10.8 17.3,10.8 H 12.9 L 13.55,4.4 Q 13.7,3.3 12.7,3.8 Z';
const QUIET_MOON_D = 'M 20.1,10.2 A 3.3,3.3 0 1 1 17.5,4.8 A 2.6,2.6 0 0 0 20.1,10.2 Z';
const OFFICE_SCREEN = rrect(2.4, 3.4, 19.2, 12.8, 2.8);
const GPU_CARD = rrect(4.4, 6.8, 16.8, 10.2, 3.0);

const clamp01 = (v: number) => Math.max(0, Math.min(1, v));

/**
 * Pure-White Spring-Physics Kinetic Icon System (24×24 grid, optical box 3..21).
 * Powered by a single global rAF spring engine (`morphEngine.ts`) inspired by morphicons + remocn:
 * - Zero theme-color tinting (100% pure crisp white optical hierarchy).
 * - Velocity-preserving spring physics for continuous organic morphing mid-flight.
 * - `brightDefault` renders unhovered mode-bar icons in crisp full white (#FFFFFF) matching hover state.
 * - Zero perpetual idle fan spin; settles to 0% CPU usage automatically.
 */
export function KineticIcon({ name, size = 24, active = false, brightDefault = false, className }: KineticIconProps) {
  const t = useSpringValue(active ? 1 : 0, { stiffness: 320, damping: 24 });
  const c = clamp01(t);

  // Target states for multi-variant persistent single-tree mode icons
  const isCustom1 = active && name === 'mode-custom1';
  const isCustom2 = active && name === 'mode-custom2';
  const isCustom3 = active && name === 'mode-custom3';
  const k1 = useSpringValue(isCustom1 ? 7.2 : isCustom2 ? 12.4 : isCustom3 ? 16.8 : 12, { stiffness: 290, damping: 22 });
  const k2 = useSpringValue(isCustom1 ? 9.2 : isCustom2 ? 14.6 : isCustom3 ? 17.6 : 12, { stiffness: 260, damping: 21 });
  const k3 = useSpringValue(isCustom1 ? 6.8 : isCustom2 ? 10.6 : isCustom3 ? 15.8 : 12, { stiffness: 240, damping: 20 });
  const sparkP = useSpringValue(isCustom3 ? 1 : 0, { stiffness: 320, damping: 20 });

  const isTurboQuiet = active && name === 'mode-turbo-quiet';
  const isTurboExtreme = active && name === 'mode-turbo-extreme';
  const quietP = clamp01(useSpringValue(isTurboQuiet ? 1 : 0, { stiffness: 300, damping: 24 }));
  const extremeP = clamp01(useSpringValue(isTurboExtreme ? 1 : 0, { stiffness: 320, damping: 22 }));
  const stdArcP = clamp01(useSpringValue(active && !isTurboQuiet && (name === 'mode-turbo' || name === 'mode-turbo-extreme') ? 1 : 0, { stiffness: 300, damping: 24 }));

  const inactiveAlpha = brightDefault ? 0.96 : 0.78;
  const strokeAlpha = inactiveAlpha + (1 - inactiveAlpha) * c;
  const stroke = `rgba(255,255,255,${strokeAlpha.toFixed(3)})`;
  const hiAlpha = (brightDefault ? 0.9 : 0.64) + (brightDefault ? 0.1 : 0.34) * c;
  const hi = `rgba(255,255,255,${hiAlpha.toFixed(3)})`;
  const sw = 1.76 + 0.2 * c;
  const tint = `rgba(255,255,255,${(0.16 * c).toFixed(3)})`;
  const tintSoft = `rgba(255,255,255,${(0.09 * c).toFixed(3)})`;

  const common = {
    width: size,
    height: size,
    viewBox: '0 0 24 24',
    fill: 'none',
    strokeLinecap: 'round' as const,
    strokeLinejoin: 'round' as const,
    className,
    style: { display: 'block', flexShrink: 0, overflow: 'visible' },
    'aria-hidden': true as const,
  };

  switch (name) {
    case 'home':
      return (
        <svg {...common}>
          <g transform={`translate(0 ${(0.35 - 0.8 * t).toFixed(2)}) scale(${(0.96 + 0.04 * t).toFixed(3)})`} style={{ transformOrigin: '12px 12px' }}>
            <path d={HOME_BODY} fill={tint} stroke={stroke} strokeWidth={sw} />
            <path d={HOME_ROOF} stroke={stroke} strokeWidth={1.76 + 0.28 * c} />
          </g>
          <g transform={`scale(1 ${(0.76 + 0.24 * t).toFixed(3)})`} style={{ transformOrigin: '12px 20.3px' }}>
            <path d={`${HOME_DOOR} Z`} fill={`rgba(255,255,255,${(0.28 * c).toFixed(3)})`} stroke="none" />
            <path d={HOME_DOOR} stroke={hi} strokeWidth={1.65} />
          </g>
        </svg>
      );

    case 'performance':
      return (
        <svg {...common}>
          <path d={GAUGE_SHELL} fill={tintSoft} stroke={stroke} strokeWidth={sw} />
          <path
            d={GAUGE_ARC}
            stroke="#FFFFFF"
            strokeWidth={1.85}
            strokeDasharray="24"
            strokeDashoffset={(24 * (1 - c)).toFixed(2)}
            opacity={(0.92 * c).toFixed(2)}
          />
          <path d="M 12,5.6 L 12,7.1 M 6.4,10.5 L 7.6,11.2 M 17.6,10.5 L 16.4,11.2" stroke={stroke} strokeWidth={1.55} />
          <g transform={`rotate(${(-46 + 92 * t).toFixed(2)} 12 14.4)`}>
            <path d="M 12,14.4 L 12,7.6" stroke={hi} strokeWidth={1.75 + 0.3 * c} />
            <circle cx="12" cy="14.4" r="1.85" stroke={stroke} strokeWidth={1.6} fill={c > 0.5 ? '#FFFFFF' : '#0b0f18'} />
          </g>
        </svg>
      );

    case 'gpu':
    case 'gpu-chip':
      return (
        <svg {...common}>
          <g transform={`translate(0 ${(0.3 - 0.65 * t).toFixed(2)})`}>
            <path d="M 2.8,6.4 Q 4.4,6.2 4.4,7.8 V 18.6" stroke={stroke} strokeWidth={sw} />
            <path d={GPU_CARD} fill={tint} stroke={stroke} strokeWidth={sw} />
            <path d="M 7.8,17.0 V 18.3 Q 7.8,19.2 8.8,19.2 H 14.6 Q 15.6,19.2 15.6,18.3 V 17.0" stroke={stroke} strokeWidth={1.55} />
            <circle cx="9.6" cy="11.9" r="2.7" stroke={stroke} strokeWidth={1.45} fill={tintSoft} />
            <circle cx="16.0" cy="11.9" r="2.7" stroke={stroke} strokeWidth={1.45} fill={tintSoft} />
          </g>
          <g transform={`rotate(${(180 * t).toFixed(1)} 9.6 11.9)`}>
            <path d={threeRotor(9.6, 11.9, 0.7, 2.1)} stroke={hi} strokeWidth={1.45} />
          </g>
          <g transform={`rotate(${(180 * t).toFixed(1)} 16 11.9)`}>
            <path d={threeRotor(16.0, 11.9, 0.7, 2.1)} stroke={hi} strokeWidth={1.45} />
          </g>
        </svg>
      );

    case 'fan':
    case 'fan-blade':
    case 'strong-cooling': {
      const blades = [0, 90, 180, 270].map(turbineBlade);
      return (
        <svg {...common}>
          <g transform={`rotate(${(240 * t).toFixed(1)} 12 12)`}>
            {blades.map((b, i) => (
              <path key={i} d={b} fill={tint} stroke={stroke} strokeWidth={1.55 + 0.18 * c} />
            ))}
            <circle cx="12" cy="12" r="2.45" stroke={stroke} strokeWidth={1.65} fill={c > 0.35 ? '#0a0e16' : 'transparent'} />
            <circle cx="12" cy="12" r={(1.15 * c).toFixed(2)} fill="#FFFFFF" stroke="none" opacity={c.toFixed(2)} />
          </g>
          <path d="M 19.3,4.8 A 10.3,10.3 0 0 1 21.9,10.2" stroke="#FFFFFF" strokeWidth={1.55} strokeDasharray="10" strokeDashoffset={(10 * (1 - c)).toFixed(2)} opacity={(0.85 * c).toFixed(2)} />
          <path d="M 4.7,19.2 A 10.3,10.3 0 0 1 2.1,13.8" stroke="#FFFFFF" strokeWidth={1.55} strokeDasharray="10" strokeDashoffset={(10 * (1 - c)).toFixed(2)} opacity={(0.85 * c).toFixed(2)} />
        </svg>
      );
    }

    case 'lighting':
      return (
        <svg {...common}>
          <g transform={`translate(0 ${(0.45 - 0.8 * t).toFixed(2)}) scale(${(0.96 + 0.04 * t).toFixed(3)})`} style={{ transformOrigin: '12px 18px' }}>
            <path d={BULB_PATH} fill={tint} stroke={stroke} strokeWidth={sw} />
            <path d="M 9.8,18.5 H 14.2 M 10.8,20.6 H 13.2" stroke={stroke} strokeWidth={1.75} />
            <circle cx="12" cy="9.8" r="1.75" fill={`rgba(255,255,255,${c.toFixed(2)})`} stroke={hi} strokeWidth={1.45} opacity={(0.42 + 0.58 * c).toFixed(2)} />
          </g>
          <g transform={`scale(${(0.55 + 0.45 * t).toFixed(3)})`} opacity={(0.92 * c).toFixed(2)} style={{ transformOrigin: '12px 9.8px' }}>
            <path d="M 12,1.4 V 2.8 M 4.0,4.5 L 5.0,5.5 M 20.0,4.5 L 19.0,5.5 M 2.9,10.1 H 4.3 M 21.1,10.1 H 19.7" stroke="#FFFFFF" strokeWidth={1.7} />
          </g>
        </svg>
      );

    case 'automation':
    case 'auto-schedule':
      return (
        <svg {...common}>
          <g transform={`rotate(${(36 * t).toFixed(1)} 12 12)`}>
            <path d="M 4.5,11.6 A 7.5,7.5 0 0 1 12.2,4.3" stroke={hi} strokeWidth={1.5} />
            <path d="M 19.5,12.4 A 7.5,7.5 0 0 1 11.8,19.7" stroke="#FFFFFF" strokeWidth={1.5} opacity={(0.88 * c).toFixed(2)} />
          </g>
          <g transform={`rotate(${(90 * t).toFixed(1)} 10.3 13.2) scale(${(0.86 + 0.14 * t).toFixed(3)})`} style={{ transformOrigin: '10.3px 13.2px' }}>
            <path d={sparkle4(10.3, 13.2, 6.4, 1.55)} fill={tint} stroke={stroke} strokeWidth={sw} />
          </g>
          <g transform={`rotate(${(90 * t).toFixed(1)} 17.8 6.2) scale(${(0.62 + 0.44 * t).toFixed(3)})`} style={{ transformOrigin: '17.8px 6.2px' }}>
            <path d={sparkle4(17.8, 6.2, 3.5, 0.85)} fill={`rgba(255,255,255,${(0.28 * c).toFixed(2)})`} stroke={hi} strokeWidth={1.5} />
          </g>
        </svg>
      );

    case 'settings':
      return (
        <svg {...common}>
          <g transform={`rotate(${(60 * t).toFixed(1)} 12 12)`}>
            <path d={GEAR_D} fill={tint} stroke={stroke} strokeWidth={sw} />
            <circle cx="12" cy="12" r="3.1" stroke={stroke} strokeWidth={1.7} fill="#0a0e16" />
            <circle cx="12" cy="12" r={(1.25 * c).toFixed(2)} fill="#FFFFFF" stroke="none" opacity={c.toFixed(2)} />
          </g>
        </svg>
      );

    case 'mode-office':
      return (
        <svg {...common}>
          <g transform={`translate(0 ${(0.35 - 0.75 * t).toFixed(2)}) scale(${(0.97 + 0.03 * t).toFixed(3)})`} style={{ transformOrigin: '12px 9.8px' }}>
            <path d={LAPTOP_LID} fill={tint} stroke={stroke} strokeWidth={sw} />
          </g>
          <path d={LAPTOP_BASE} fill={tintSoft} stroke={stroke} strokeWidth={1.65} />
          {/* Spring-unfolding workspace panels inside screen */}
          <rect
            x="6.2"
            y="6.2"
            width="4.2"
            height="7.2"
            rx="1"
            fill={`rgba(255,255,255,${(0.26 * c).toFixed(2)})`}
            stroke="#FFFFFF"
            strokeWidth={1.15}
            opacity={c.toFixed(2)}
            transform={`translate(0 ${(3.6 * (1 - c)).toFixed(2)}) scale(1 ${(0.2 + 0.8 * c).toFixed(3)})`}
            style={{ transformOrigin: '8.3px 13.4px' }}
          />
          <rect
            x="11.8"
            y="6.2"
            width="6.0"
            height="3.2"
            rx="0.9"
            fill={`rgba(255,255,255,${(0.18 * c).toFixed(2)})`}
            stroke="#FFFFFF"
            strokeWidth={1.1}
            opacity={(0.94 * c).toFixed(2)}
            transform={`scale(${(0.2 + 0.8 * c).toFixed(3)} 1)`}
            style={{ transformOrigin: '11.8px 7.8px' }}
          />
          <rect
            x="11.8"
            y="10.4"
            width="6.0"
            height="3.0"
            rx="0.9"
            fill="transparent"
            stroke="rgba(255,255,255,0.85)"
            strokeWidth={1.1}
            opacity={(0.88 * c).toFixed(2)}
            transform={`scale(${(0.2 + 0.8 * c).toFixed(3)} 1)`}
            style={{ transformOrigin: '11.8px 11.9px' }}
          />
          <line
            x1="8.4"
            y1="9.8"
            x2="15.6"
            y2="9.8"
            stroke={stroke}
            strokeWidth={1.5}
            opacity={((brightDefault ? 0.9 : 0.72) * (1 - c)).toFixed(2)}
          />
        </svg>
      );

    case 'mode-gaming':
      return (
        <svg {...common}>
          <g transform={`translate(0 ${(0.3 - 0.7 * t).toFixed(2)}) scale(${(0.96 + 0.05 * t).toFixed(3)})`} style={{ transformOrigin: '12px 12px' }}>
            <path
              d="M 5.6,4.5 H 8.8 M 15.2,4.5 H 18.4"
              stroke={stroke}
              strokeWidth={1.7}
              opacity={(brightDefault ? 0.86 + 0.14 * c : c).toFixed(2)}
              transform={`translate(0 ${(1.2 * (1 - c)).toFixed(2)})`}
            />
            <path d={PAD_BODY} fill={tint} stroke={stroke} strokeWidth={sw} />
            <path d="M 7.6,9.4 V 13.0 M 5.8,11.2 H 9.4" stroke={hi} strokeWidth={1.7} />
            <g fill={hi} stroke="none">
              <circle cx="16.4" cy="9.4" r={(0.94 + 0.14 * c).toFixed(2)} />
              <circle cx="16.4" cy="13.0" r={(0.94 + 0.14 * c).toFixed(2)} />
              <circle cx="14.6" cy="11.2" r={(0.94 + 0.14 * c).toFixed(2)} />
              <circle cx="18.2" cy="11.2" r={(0.94 + 0.14 * c).toFixed(2)} />
            </g>
          </g>
        </svg>
      );

    // Persistent SINGLE-TREE Turbo lightning spring morph
    case 'mode-turbo':
    case 'mode-turbo-quiet':
    case 'mode-turbo-extreme': {
      const bx = -2.0 * quietP;
      const by = 0.35 - 0.7 * c + 0.45 * quietP - 0.15 * extremeP;
      const bs = 0.95 + 0.07 * c - 0.12 * quietP + 0.05 * extremeP;
      return (
        <svg {...common}>
          <g transform={`translate(${bx.toFixed(2)} ${by.toFixed(2)}) scale(${bs.toFixed(3)})`} style={{ transformOrigin: '12px 12px' }}>
            <path d={BOLT_D} fill={tint} stroke={stroke} strokeWidth={1.76 + 0.24 * c} />
          </g>
          <path
            d="M 5.6,7.6 A 7.6,7.6 0 0 0 4.3,13.6 M 18.4,16.4 A 7.6,7.6 0 0 0 19.7,10.4"
            stroke="#FFFFFF"
            strokeWidth={1.5 + 0.18 * extremeP}
            opacity={(0.92 * stdArcP).toFixed(2)}
            transform={`scale(${(0.8 + 0.2 * stdArcP).toFixed(3)})`}
            style={{ transformOrigin: '12px 12px' }}
          />
          <path
            d="M 4.0,6.2 A 9.4,9.4 0 0 0 2.6,14.8 M 20.0,17.8 A 9.4,9.4 0 0 0 21.4,9.2"
            stroke="rgba(255,255,255,0.82)"
            strokeWidth={1.35}
            opacity={(0.92 * extremeP).toFixed(2)}
            transform={`scale(${(0.76 + 0.24 * extremeP).toFixed(3)})`}
            style={{ transformOrigin: '12px 12px' }}
          />
          <path
            d="M 17.6,5.2 L 20.1,3.1 M 6.4,18.8 L 3.9,20.9"
            stroke="#FFFFFF"
            strokeWidth={1.55}
            opacity={(0.95 * extremeP).toFixed(2)}
            transform={`scale(${(0.45 + 0.55 * extremeP).toFixed(3)})`}
            style={{ transformOrigin: '12px 12px' }}
          />
          <path
            d={QUIET_MOON_D}
            fill={`rgba(255,255,255,${(0.28 * quietP).toFixed(2)})`}
            stroke="#FFFFFF"
            strokeWidth={1.45}
            opacity={quietP.toFixed(2)}
            transform={`translate(${(2.4 * (1 - quietP)).toFixed(2)} ${(-1.4 * (1 - quietP)).toFixed(2)}) scale(${(0.55 + 0.45 * quietP).toFixed(3)})`}
            style={{ transformOrigin: '17.6px 7.8px' }}
          />
          <path
            d="M 14.2,16.8 Q 16.8,15.5 19.6,16.8 M 15.0,19.1 Q 16.8,18.2 18.7,19.1"
            stroke="#FFFFFF"
            strokeWidth={1.4}
            opacity={(0.9 * quietP).toFixed(2)}
            transform={`translate(${(3 * (1 - quietP)).toFixed(2)} 0)`}
          />
        </svg>
      );
    }

    // Persistent SINGLE-TREE Custom 3-fader spring morph (velocity-preserving knobs!)
    case 'mode-custom':
    case 'mode-custom1':
    case 'mode-custom2':
    case 'mode-custom3': {
      const ks = [k1, k2, k3];
      const ys = [6.5, 12.0, 17.5];
      const trackMin = 3.6;
      const trackMax = 20.4;
      const trackSpan = trackMax - trackMin;
      const customActive = active && name !== 'mode-custom';
      return (
        <svg {...common}>
          {ks.map((k, i) => {
            const fillScale = Math.max(0, Math.min(1, (k - trackMin) / trackSpan));
            return (
              <g key={i}>
                <line x1={trackMin} y1={ys[i]} x2={trackMax} y2={ys[i]} stroke={brightDefault ? 'rgba(255,255,255,0.48)' : 'rgba(255,255,255,0.34)'} strokeWidth={1.55} />
                <line
                  x1={trackMin}
                  y1={ys[i]}
                  x2={trackMax}
                  y2={ys[i]}
                  stroke="#FFFFFF"
                  strokeWidth={1.55 + 0.4 * c}
                  opacity={(customActive ? 0.96 : brightDefault ? 0.88 : 0.44).toFixed(2)}
                  transform={`scale(${fillScale.toFixed(3)} 1)`}
                  style={{ transformOrigin: `${trackMin}px ${ys[i]}px` }}
                />
                <circle
                  cx={k.toFixed(2)}
                  cy={ys[i]}
                  r="2.18"
                  fill={customActive ? '#FFFFFF' : '#0b0f18'}
                  stroke={stroke}
                  strokeWidth={1.65}
                />
              </g>
            );
          })}
          <path
            d={sparkle4(20.0, 3.6, 2.0, 0.45)}
            fill="#FFFFFF"
            stroke="none"
            opacity={(0.95 * clamp01(sparkP)).toFixed(2)}
            transform={`scale(${(0.2 + 0.8 * clamp01(sparkP)).toFixed(3)})`}
            style={{ transformOrigin: '20px 3.6px' }}
          />
        </svg>
      );
    }

    case 'lid-logo':
      return (
        <svg {...common}>
          <g transform={`scale(${(0.95 + 0.09 * t).toFixed(3)})`} style={{ transformOrigin: '12px 12px' }}>
            <path d={BRAND_HEX} fill={tint} stroke={stroke} strokeWidth={sw} />
            <path d={BRAND_WAVE} stroke={hi} strokeWidth={1.8 + 0.4 * c} />
          </g>
        </svg>
      );

    case 'mux-hybrid':
      return (
        <svg {...common}>
          <path d={rrect(3.2, 4.8, 11.8, 9.4, 2.6)} stroke={stroke} strokeWidth={sw} transform={`translate(${(-0.6 * t).toFixed(2)} ${(-0.5 * t).toFixed(2)})`} />
          <path d={rrect(9.0, 9.8, 11.8, 9.4, 2.6)} fill={tint} stroke={stroke} strokeWidth={sw} transform={`translate(${(0.6 * t).toFixed(2)} ${(0.5 * t).toFixed(2)})`} />
        </svg>
      );

    case 'mux-discrete':
      return (
        <svg {...common}>
          <path d={OFFICE_SCREEN} fill={tint} stroke={stroke} strokeWidth={sw} transform={`translate(0 ${(-0.4 * t).toFixed(2)})`} />
          <path d="M 8.8,19.8 H 15.2 M 12,16.2 V 19.8" stroke={stroke} strokeWidth={1.75} />
          <path
            d="M 12.6,6.8 L 9.6,10.6 H 12.0 L 11.4,13.6 L 14.4,9.8 H 12.0 Z"
            fill={`rgba(255,255,255,${(0.32 * c).toFixed(2)})`}
            stroke={hi}
            strokeWidth={1.25}
            transform={`scale(${(0.92 + 0.16 * t).toFixed(3)})`}
            style={{ transformOrigin: '12px 10.2px' }}
          />
        </svg>
      );

    case 'mux-integrated':
      return (
        <svg {...common}>
          <path d={rrect(5.2, 5.2, 13.6, 13.6, 3.6)} fill={tint} stroke={stroke} strokeWidth={sw} transform={`scale(${(0.95 + 0.08 * t).toFixed(3)})`} style={{ transformOrigin: '12px 12px' }} />
          <path
            d="M 8.6,14.8 C 8.6,10.4 11.8,8.6 15.6,8.6 C 15.6,12.4 13.8,15.6 9.4,15.6 Z"
            fill={`rgba(255,255,255,${(0.28 * c).toFixed(2)})`}
            stroke={hi}
            strokeWidth={1.45}
            transform={`scale(${(0.92 + 0.14 * t).toFixed(3)})`}
            style={{ transformOrigin: '12px 12px' }}
          />
          <path d="M 9.0,15.2 L 13.0,11.2" stroke={hi} strokeWidth={1.35} opacity={(0.6 + 0.4 * c).toFixed(2)} />
        </svg>
      );

    case 'strategy-quiet':
      return (
        <svg {...common}>
          <path d="M 15.4,15.6 A 6.6,6.6 0 1 1 11.2,4.4 A 5.4,5.4 0 0 0 15.4,15.6 Z" fill={tint} stroke={stroke} strokeWidth={sw} transform={`rotate(${(-14 + 20 * t).toFixed(1)} 11.5 12.2)`} />
          <path d={sparkle4(17.8, 7.2, 2.3, 0.55)} fill={`rgba(255,255,255,${c.toFixed(2)})`} stroke={hi} strokeWidth={1.2} opacity={(0.55 + 0.45 * c).toFixed(2)} />
        </svg>
      );

    case 'strategy-balanced':
      return (
        <svg {...common}>
          <g transform={`rotate(${(180 * t).toFixed(1)} 12 12)`}>
            <path d="M 5.4,10.2 A 6.9,6.9 0 0 1 18.2,8.4 M 16.0,8.2 H 18.5 V 5.7 M 18.6,13.8 A 6.9,6.9 0 0 1 5.8,15.6 M 8.0,15.8 H 5.5 V 18.3" stroke={stroke} strokeWidth={sw} />
          </g>
          <circle cx="12" cy="12" r="2.2" fill={`rgba(255,255,255,${c.toFixed(2)})`} stroke={hi} strokeWidth={1.6} />
        </svg>
      );

    case 'strategy-response':
      return (
        <svg {...common}>
          <path d="M 8.6,12.4 C 6.2,13.4 4.8,15.8 4.4,19.6 C 8.2,19.2 10.6,17.8 11.6,15.4 Z" fill="#FFFFFF" stroke="none" opacity={(0.9 * c).toFixed(2)} transform={`scale(${(0.4 + 0.6 * c).toFixed(3)})`} style={{ transformOrigin: '9.5px 14.5px' }} />
          <g transform={`translate(${(-0.7 + 1.4 * t).toFixed(2)} ${(0.7 - 1.4 * t).toFixed(2)})`}>
            <path d="M 18.8,5.2 C 19.3,5.7 18.6,10.2 15.1,13.7 L 10.3,8.9 C 13.8,5.4 18.3,4.7 18.8,5.2 Z" fill={tint} stroke={stroke} strokeWidth={sw} />
            <path d="M 10.3,8.9 L 7.0,9.5 L 9.0,11.6 M 15.1,13.7 L 14.5,17.0 L 12.4,15.0" stroke={stroke} strokeWidth={1.6} />
            <circle cx="14.5" cy="9.5" r="1.5" stroke={hi} strokeWidth={1.45} />
          </g>
        </svg>
      );

    case 'wifi':
      return (
        <svg {...common}>
          <circle cx="12" cy="19.1" r={(1.45 + 0.45 * c).toFixed(2)} fill={hi} stroke="none" />
          <path d="M 9.3,16.1 A 4.1,4.1 0 0 1 14.7,16.1" stroke={stroke} strokeWidth={sw} opacity={(0.7 + 0.3 * c).toFixed(2)} />
          <path d="M 6.3,12.7 A 8.2,8.2 0 0 1 17.7,12.7" stroke={stroke} strokeWidth={sw} opacity={(0.56 + 0.44 * c).toFixed(2)} />
          <path d="M 3.3,9.2 A 12.5,12.5 0 0 1 20.7,9.2" stroke={stroke} strokeWidth={sw} opacity={(0.42 + 0.58 * c).toFixed(2)} />
        </svg>
      );

    case 'bluetooth':
      return (
        <svg {...common}>
          <circle cx="12" cy="12" r="9.2" fill={tint} stroke="rgba(255,255,255,0.75)" strokeWidth={1.3} opacity={c.toFixed(2)} transform={`scale(${(0.72 + 0.28 * t).toFixed(3)})`} style={{ transformOrigin: '12px 12px' }} />
          <path d="M 7.3,7.8 L 16.7,16.2 L 12.0,20.4 V 3.6 L 16.7,7.8 L 7.3,16.2" stroke={stroke} strokeWidth={sw} transform={`scale(${(1 - 0.1 * t).toFixed(3)})`} style={{ transformOrigin: '12px 12px' }} />
        </svg>
      );

    case 'fn-lock':
      return (
        <svg {...common}>
          <path d={rrect(3.4, 5.2, 17.2, 13.6, 3.8)} fill={tint} stroke={stroke} strokeWidth={sw} transform={`translate(0 ${(-0.2 + 0.65 * t).toFixed(2)}) scale(${(1 - 0.04 * t).toFixed(3)})`} style={{ transformOrigin: '12px 12px' }} />
          <path d="M 7.5,15.2 V 9.8 Q 7.5,9.0 8.3,9.0 H 11.1 M 7.5,12.2 H 10.2 M 13.4,15.2 V 10.8 A 1.7,1.7 0 0 1 16.8,10.8 V 15.2" stroke={hi} strokeWidth={sw} transform={`translate(0 ${(0.35 * t).toFixed(2)})`} />
        </svg>
      );

    case 'win-lock':
      return (
        <svg {...common}>
          <g transform={`scale(${(0.96 + 0.07 * t).toFixed(3)})`} style={{ transformOrigin: '12px 12px' }}>
            <path d={rrect(4.2, 4.2, 6.8, 6.8, 2.0)} fill={`rgba(255,255,255,${(0.24 * c).toFixed(2)})`} stroke={stroke} strokeWidth={1.65} />
            <path d={rrect(13.0, 4.2, 6.8, 6.8, 2.0)} fill={tintSoft} stroke={stroke} strokeWidth={1.65} />
            <path d={rrect(4.2, 13.0, 6.8, 6.8, 2.0)} fill={tintSoft} stroke={stroke} strokeWidth={1.65} />
            <path d={rrect(13.0, 13.0, 6.8, 6.8, 2.0)} fill={`rgba(255,255,255,${(0.24 * c).toFixed(2)})`} stroke={stroke} strokeWidth={1.65} />
          </g>
        </svg>
      );

    case 'touchpad':
      return (
        <svg {...common}>
          <path d={rrect(3.2, 5.0, 17.6, 14.0, 3.4)} fill={tint} stroke={stroke} strokeWidth={sw} transform={`scale(${(0.97 + 0.05 * t).toFixed(3)})`} style={{ transformOrigin: '12px 12px' }} />
          <path d="M 3.6,14.2 H 20.4 M 12.0,14.2 V 18.8" stroke={hi} strokeWidth={1.65} />
        </svg>
      );

    case 'mic-mute':
      return (
        <svg {...common}>
          <path d={rrect(9.2, 3.4, 5.6, 9.6, 2.8)} fill={tint} stroke={stroke} strokeWidth={sw} />
          <path d="M 6.2,11.2 A 5.8,5.8 0 0 0 17.8,11.2 M 12.0,17.0 V 20.4 M 9.0,20.4 H 15.0" stroke={stroke} strokeWidth={1.72} />
          <line x1="4.4" y1="4.4" x2="19.6" y2="19.6" stroke="#FFFFFF" strokeWidth={2.05} strokeDasharray="22" strokeDashoffset={(22 * (1 - c)).toFixed(2)} opacity={c.toFixed(2)} />
        </svg>
      );

    case 'keep-awake':
      return (
        <svg {...common}>
          <circle cx="12" cy="12" r={(3.9 + 0.4 * c).toFixed(2)} fill={tint} stroke={stroke} strokeWidth={sw} />
          <g transform={`rotate(${(45 * t).toFixed(1)} 12 12) scale(${(0.84 + 0.2 * t).toFixed(3)})`} style={{ transformOrigin: '12px 12px' }}>
            {Array.from({ length: 8 }, (_, i) => {
              const [x1, y1] = rotPt(12, 2.8, i * 45);
              const [x2, y2] = rotPt(12, 5.0, i * 45);
              return <line key={i} x1={x1} y1={y1} x2={x2} y2={y2} stroke={hi} strokeWidth={1.65} />;
            })}
          </g>
        </svg>
      );

    case 'osd':
      return (
        <svg {...common}>
          <path d={OFFICE_SCREEN} fill={tintSoft} stroke={stroke} strokeWidth={sw} />
          <path d="M 8.4,20.2 H 15.6 M 12.0,16.2 V 20.2" stroke={stroke} strokeWidth={1.75} />
          <path
            d={rrect(3.8, 6.2, 16.4, 7.2, 2.2)}
            fill="rgba(255,255,255,0.22)"
            stroke="#FFFFFF"
            strokeWidth={1.2}
            opacity={c.toFixed(2)}
            transform={`scale(${(0.32 + 0.68 * t).toFixed(3)} 1)`}
            style={{ transformOrigin: '12px 9.8px' }}
          />
          <text x="12" y="11.6" textAnchor="middle" fill={stroke} fontSize="5.8" fontWeight="700" stroke="none" fontFamily="Segoe UI, sans-serif">
            OSD
          </text>
        </svg>
      );

    case 'high-refresh':
      return (
        <svg {...common}>
          <path d={rrect(2.4, 4.0, 19.2, 16.0, 3.6)} fill={tint} stroke={stroke} strokeWidth={sw} />
          <text x="12" y={(14.2 - 12 * t).toFixed(2)} textAnchor="middle" fill={stroke} fontSize="8.2" fontWeight="700" stroke="none" fontFamily="Segoe UI, sans-serif" opacity={(1 - c).toFixed(2)}>
            60
          </text>
          <text x="12" y={(25.5 - 12 * t).toFixed(2)} textAnchor="middle" fill="#FFFFFF" fontSize="7.2" fontWeight="700" stroke="none" fontFamily="Segoe UI, sans-serif" opacity={c.toFixed(2)}>
            240
          </text>
          <line x1="6.2" y1="17.2" x2="17.8" y2="17.2" stroke="#FFFFFF" strokeWidth={1.65} opacity={(0.92 * c).toFixed(2)} transform={`scale(${c.toFixed(3)} 1)`} style={{ transformOrigin: '12px 17.2px' }} />
        </svg>
      );

    case 'kb-backlight':
      return (
        <svg {...common}>
          <path d={rrect(3.0, 10.4, 18.0, 9.4, 3.0)} fill={tint} stroke={stroke} strokeWidth={sw} />
          <path d="M 6.8,13.7 H 7.6 M 10.3,13.7 H 11.1 M 13.8,13.7 H 14.6 M 17.0,13.7 H 17.6 M 8.0,16.8 H 16.0" stroke={hi} strokeWidth={1.6} />
          <path
            d="M 6.4,5.0 L 8.3,7.6 M 12.0,3.4 V 6.8 M 17.6,5.0 L 15.7,7.6"
            stroke="#FFFFFF"
            strokeWidth={1.5 + 0.35 * c}
            opacity={(0.32 + 0.6 * c).toFixed(2)}
            transform={`translate(0 ${(1.6 - 2.1 * t).toFixed(2)}) scale(1 ${(0.65 + 0.45 * t).toFixed(3)})`}
            style={{ transformOrigin: '12px 8.5px' }}
          />
        </svg>
      );

    case 'cpu':
      return (
        <svg {...common}>
          <path d="M 9.3,3.4 V 6.2 M 12,3.4 V 6.2 M 14.7,3.4 V 6.2 M 9.3,17.8 V 20.6 M 12,17.8 V 20.6 M 14.7,17.8 V 20.6 M 3.4,9.3 H 6.2 M 3.4,12 H 6.2 M 3.4,14.7 H 6.2 M 17.8,9.3 H 20.6 M 17.8,12 H 20.6 M 17.8,14.7 H 20.6" stroke={stroke} strokeWidth={1.55} />
          <path d={rrect(6.5, 6.5, 11.0, 11.0, 3.0)} fill={tint} stroke={stroke} strokeWidth={sw} />
          <path d={rrect(9.6, 9.6, 4.8, 4.8, 1.4)} stroke={hi} strokeWidth={1.5} />
        </svg>
      );

    case 'ram-stick':
      return (
        <svg {...common}>
          <rect x="3" y="7" width="18" height="9" rx="2.2" stroke={stroke} strokeWidth={sw} fill={tint} />
          <path d="M 7,10 V 13 M 11,10 V 13 M 15,10 V 13 M 18,10 V 13 M 6,16 V 19 M 10,16 V 19 M 14,16 V 19 M 18,16 V 19" stroke={stroke} strokeWidth={1.5} />
        </svg>
      );

    case 'storage-drive':
      return (
        <svg {...common}>
          <rect x="4" y="4" width="16" height="16" rx="3" stroke={stroke} strokeWidth={sw} fill={tint} />
          <line x1="4" y1="14" x2="20" y2="14" stroke={stroke} strokeWidth={1.6} />
          <circle cx="8.5" cy="17" r="1.05" fill={hi} stroke="none" />
        </svg>
      );
  }
}
