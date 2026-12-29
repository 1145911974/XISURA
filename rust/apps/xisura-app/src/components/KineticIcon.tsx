import type { CSSProperties } from 'react';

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
  className?: string;
}

function rrect(x: number, y: number, w: number, h: number, r: number): string {
  const rad = Math.min(r, w / 2, h / 2);
  return `M ${x + rad},${y} H ${x + w - rad} Q ${x + w},${y} ${x + w},${y + rad} V ${y + h - rad} Q ${x + w},${y + h} ${x + w - rad},${y + h} H ${x + rad} Q ${x},${y + h} ${x},${y + h - rad} V ${y + rad} Q ${x},${y} ${x + rad},${y} Z`;
}

function circ(cx: number, cy: number, r: number): string {
  return `M ${cx - r},${cy} A ${r},${r} 0 1 0 ${cx + r},${cy} A ${r},${r} 0 1 0 ${cx - r},${cy} Z`;
}

function rotPt(x: number, y: number, deg: number, cx = 12, cy = 12): [number, number] {
  const rad = (deg * Math.PI) / 180;
  const dx = x - cx;
  const dy = y - cy;
  return [cx + dx * Math.cos(rad) - dy * Math.sin(rad), cy + dx * Math.sin(rad) + dy * Math.cos(rad)];
}

function turbineBlade(deg: number): string {
  const pts: Array<[number, number]> = [
    [10.8, 9.6], [9.3, 6.2], [11.4, 2.75], [15.65, 3.5], [17.55, 5.2], [15.75, 8.85], [13.65, 10.1],
  ];
  const r = pts.map(([x, y]) => rotPt(x, y, deg));
  const f = (n: number) => n.toFixed(2);
  return `M ${f(r[0][0])},${f(r[0][1])} C ${f(r[1][0])},${f(r[1][1])} ${f(r[2][0])},${f(r[2][1])} ${f(r[3][0])},${f(r[3][1])} C ${f(r[4][0])},${f(r[4][1])} ${f(r[5][0])},${f(r[5][1])} ${f(r[6][0])},${f(r[6][1])} A 2.50,2.50 0 0 0 ${f(r[0][0])},${f(r[0][1])} Z`;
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

// Exact paths ported from release108 KineticIcon.cs
const BRAND_HEX =
  'M 10.62,2.62 C 11.47,2.13 12.53,2.13 13.38,2.62 L 19.62,6.25 C 20.50,6.75 21.03,7.63 21.03,8.63 V 15.37 C 21.03,16.37 20.50,17.25 19.62,17.75 L 13.38,21.38 C 12.53,21.87 11.47,21.87 10.62,21.38 L 4.38,17.75 C 3.50,17.25 2.97,16.37 2.97,15.37 V 8.63 C 2.97,7.63 3.50,6.75 4.38,6.25 Z';
const BRAND_WAVE =
  'M 3.05,12.25 C 5.45,13.65 7.45,8.70 10.15,8.70 C 12.85,8.70 14.05,15.15 16.90,15.15 C 18.70,15.15 19.75,13.15 20.95,11.75';

const HOME_BODY = 'M 4.6,11.1 L 10.7,5.2 Q 12.0,4.0 13.3,5.2 L 19.4,11.1 V 18.2 Q 19.4,20.5 17.1,20.5 H 6.9 Q 4.6,20.5 4.6,18.2 Z';
const HOME_ROOF = 'M 3.0,11.5 L 10.6,4.4 Q 12.0,3.2 13.4,4.4 L 21.0,11.5';
const HOME_DOOR = 'M 9.6,20.5 V 15.6 A 2.4,2.4 0 0 1 14.4,15.6 V 20.5';
const HOME_DOOR_CUT = `${HOME_DOOR} Z`;
const GAUGE_SHELL = 'M 4.4,17.4 A 8.9,8.9 0 1 1 19.6,17.4 Q 18.9,18.6 17.4,18.6 H 6.6 Q 5.1,18.6 4.4,17.4 Z';
const BULB_PATH = 'M 12.0,4.3 A 5.4,5.4 0 0 0 8.5,13.8 C 9.2,14.4 9.6,15.2 9.7,16.2 H 14.3 C 14.4,15.2 14.8,14.4 15.5,13.8 A 5.4,5.4 0 0 0 12.0,4.3 Z';
const GEAR_D =
  'M 10.8,3.2 Q 12,2.9 13.2,3.2 L 13.9,5.3 C 14.5,5.5 15.0,5.8 15.5,6.1 L 17.5,5.1 Q 18.6,5.8 19.2,6.8 L 18.1,8.7 C 18.4,9.2 18.7,9.8 18.9,10.3 L 20.9,10.9 Q 21.1,12 20.9,13.1 L 18.9,13.7 C 18.7,14.3 18.4,14.8 18.1,15.3 L 19.2,17.2 Q 18.5,18.3 17.5,18.9 L 15.5,17.9 C 15.0,18.2 14.5,18.5 13.9,18.7 L 13.2,20.8 Q 12,21.1 10.8,20.8 L 10.1,18.7 C 9.5,18.5 9.0,18.2 8.5,17.9 L 6.5,18.9 Q 5.4,18.2 4.8,17.2 L 5.9,15.3 C 5.6,14.8 5.3,14.3 5.1,13.7 L 3.1,13.1 Q 2.9,12 3.1,10.9 L 5.1,10.3 C 5.3,9.7 5.6,9.2 5.9,8.7 L 4.8,6.8 Q 5.5,5.7 6.5,5.1 L 8.5,6.1 C 9.0,5.8 9.5,5.5 10.1,5.3 Z';
const LAPTOP_LID = rrect(3.4, 3.8, 17.2, 12.0, 2.2);
const LAPTOP_CUT = rrect(5.0, 5.4, 14.0, 8.8, 1.0);
const LAPTOP_BASE = 'M 2.0,17.3 H 22.0 Q 22.5,17.3 22.1,18.3 C 21.7,19.4 20.6,19.9 19.1,19.9 H 4.9 C 3.4,19.9 2.3,19.4 1.9,18.3 Q 1.5,17.3 2.0,17.3 Z';
const PAD_BODY =
  'M 6.8,6.0 H 17.2 C 19.7,6.0 21.4,7.8 21.8,10.5 L 22.3,15.2 C 22.5,17.2 21.0,18.6 19.1,18.6 C 17.6,18.6 16.5,17.6 15.7,16.2 L 15.0,15.0 H 9.0 L 8.3,16.2 C 7.5,17.6 6.4,18.6 4.9,18.6 C 3.0,18.6 1.5,17.2 1.7,15.2 L 2.2,10.5 C 2.6,7.8 4.3,6.0 6.8,6.0 Z';
const BOLT_D = 'M 12.7,3.8 L 6.3,12.2 Q 5.7,13.0 6.7,13.0 H 11.1 L 10.4,19.6 Q 10.25,20.7 11.05,19.8 L 17.7,11.6 Q 18.3,10.8 17.3,10.8 H 12.9 L 13.55,4.4 Q 13.7,3.3 12.7,3.8 Z';
const QUIET_BOLT_D = 'M 10.6,4.2 L 5.1,12.1 Q 4.6,12.8 5.5,12.8 H 9.1 L 8.5,18.9 Q 8.4,19.9 9.1,19.1 L 14.8,11.5 Q 15.3,10.8 14.4,10.8 H 10.8 L 11.4,4.8 Q 11.5,3.8 10.6,4.2 Z';
const QUIET_MOON_D = 'M 19.6,10.6 A 3.5,3.5 0 1 1 16.9,4.8 A 2.8,2.8 0 0 0 19.6,10.6 Z';
const OFFICE_SCREEN = rrect(2.0, 3.0, 20.0, 13.2, 2.8);
const GPU_CARD = rrect(4.4, 6.8, 16.8, 10.2, 3.0);

const spring = 'transform 0.42s cubic-bezier(0.22, 1.35, 0.36, 1), opacity 0.28s ease';
const smooth = 'transform 0.46s cubic-bezier(0.22, 1, 0.36, 1), opacity 0.28s ease';

function gStyle(transform: string, origin = '12px 12px', transition = spring): CSSProperties {
  return { transform, transformOrigin: origin, transition };
}

/**
 * 1:1 Web SVG port of release108 Prototype/Controls/KineticIcon.cs.
 * Exact rounded-stroke geometry, F0 evenodd cutouts, dual-state active fill & kinetic transitions.
 * Strictly zero perpetual spin animations.
 */
export function KineticIcon({ name, size = 24, active = false, className }: KineticIconProps) {
  const stroke = active ? '#FFFFFF' : 'rgba(255,255,255,0.78)';
  const accent = 'var(--accent)';
  const fillSoft = active ? 'rgba(255,255,255,0.92)' : 'transparent';
  const fillDim = active ? 'rgba(255,255,255,0.22)' : 'transparent';

  const common = {
    width: size,
    height: size,
    viewBox: '0 0 24 24',
    fill: 'none',
    strokeLinecap: 'round' as const,
    strokeLinejoin: 'round' as const,
    className,
    style: { display: 'block', flexShrink: 0 },
    'aria-hidden': true as const,
  };

  switch (name) {
    case 'home':
      return (
        <svg {...common}>
          <g style={gStyle(active ? 'translateY(-0.5px)' : 'translateY(0.6px) scale(0.96)')}>
            <path d={`${HOME_BODY} ${HOME_DOOR_CUT}`} fill={fillSoft} fillRule="evenodd" stroke="none" style={{ transition: 'fill 0.24s ease' }} />
            <path d={HOME_BODY} stroke={stroke} strokeWidth={active ? 1.9 : 1.75} />
            <path d={HOME_ROOF} stroke={stroke} strokeWidth={active ? 2.0 : 1.75} />
          </g>
          <g style={gStyle(active ? 'scaleY(1)' : 'scaleY(0.65)', '12px 20.5px')}>
            <path d={HOME_DOOR_CUT} fill={active ? accent : 'none'} stroke="none" />
            <path d={HOME_DOOR} stroke={active ? accent : stroke} strokeWidth={1.6} />
          </g>
        </svg>
      );

    case 'performance':
      return (
        <svg {...common}>
          <path d={GAUGE_SHELL} fill={fillDim} stroke={stroke} strokeWidth={active ? 1.95 : 1.75} />
          <path d="M 12,5.7 L 12,7.2 M 6.4,10.4 L 7.7,11.2 M 17.6,10.4 L 16.3,11.2" stroke={active ? accent : stroke} strokeWidth={1.65} />
          <g style={gStyle(active ? 'rotate(40deg)' : 'rotate(-56deg)', '12px 14.4px', smooth)}>
            <path d="M 12,14.4 L 12,7.4" stroke={active ? accent : stroke} strokeWidth={active ? 2.05 : 1.75} />
            <circle cx="12" cy="14.4" r="1.8" stroke={stroke} strokeWidth={1.6} fill={active ? '#fff' : 'none'} />
          </g>
        </svg>
      );

    case 'gpu':
    case 'gpu-chip':
      return (
        <svg {...common}>
          <g style={gStyle(active ? 'translateY(-0.5px)' : 'translateY(0.4px)')}>
            <path d={`${GPU_CARD} ${circ(9.6, 11.9, 2.75)} ${circ(16.0, 11.9, 2.75)}`} fill={fillSoft} fillRule="evenodd" stroke="none" />
            <path d="M 2.8,6.4 Q 4.4,6.2 4.4,7.8 V 18.6" stroke={stroke} strokeWidth={active ? 1.9 : 1.75} />
            <path d={GPU_CARD} stroke={stroke} strokeWidth={active ? 1.9 : 1.75} />
            <path d="M 7.8,17.0 V 18.3 Q 7.8,19.3 8.8,19.3 H 14.6 Q 15.6,19.3 15.6,18.3 V 17.0" stroke={stroke} strokeWidth={1.6} />
            <circle cx="9.6" cy="11.9" r="2.75" stroke={stroke} strokeWidth={1.45} />
            <circle cx="16.0" cy="11.9" r="2.75" stroke={stroke} strokeWidth={1.45} />
          </g>
          <g style={gStyle(active ? 'rotate(240deg)' : 'rotate(0deg)', '9.6px 11.9px', smooth)}>
            <path d={threeRotor(9.6, 11.9, 0.7, 2.15)} stroke={active ? accent : stroke} strokeWidth={1.45} />
          </g>
          <g style={gStyle(active ? 'rotate(240deg)' : 'rotate(0deg)', '16px 11.9px', smooth)}>
            <path d={threeRotor(16.0, 11.9, 0.7, 2.15)} stroke={active ? accent : stroke} strokeWidth={1.45} />
          </g>
        </svg>
      );

    case 'fan':
    case 'fan-blade':
    case 'strong-cooling': {
      const blades = [0, 90, 180, 270].map(turbineBlade);
      return (
        <svg {...common}>
          <g style={gStyle(active ? 'rotate(270deg)' : 'rotate(0deg)', '12px 12px', smooth)}>
            {blades.map((b, i) => (
              <path key={i} d={b} fill={fillSoft} stroke={stroke} strokeWidth={active ? 1.75 : 1.55} />
            ))}
            <circle cx="12" cy="12" r="2.5" stroke={stroke} strokeWidth={1.65} fill={active ? '#0a0e16' : 'none'} />
            {active && <circle cx="12" cy="12" r="1.0" fill={accent} stroke="none" />}
          </g>
          <path
            d="M 19.3,4.8 A 10.4,10.4 0 0 1 22.0,10.2 M 4.7,19.2 A 10.4,10.4 0 0 1 2.0,13.8"
            stroke={accent}
            strokeWidth={1.55}
            style={{ opacity: active ? 1 : 0, transform: active ? 'scale(1)' : 'scale(0.8)', transformOrigin: '12px 12px', transition: spring }}
          />
        </svg>
      );
    }

    case 'lighting':
      return (
        <svg {...common}>
          <g style={gStyle(active ? 'translateY(-0.5px)' : 'translateY(0.6px) rotate(-4deg)', '12px 18px')}>
            <path d={BULB_PATH} fill={fillSoft} stroke={stroke} strokeWidth={active ? 1.9 : 1.75} />
            <path d="M 9.8,18.5 L 14.2,18.5 M 10.8,20.7 L 13.2,20.7" stroke={stroke} strokeWidth={1.8} />
            {active && <circle cx="12" cy="9.8" r="1.5" stroke={accent} strokeWidth={1.5} />}
          </g>
          <path
            d="M 12,1.3 L 12,2.6 M 3.8,4.4 L 4.9,5.4 M 20.2,4.4 L 19.1,5.4 M 2.8,10.2 L 4.2,10.2 M 21.2,10.2 L 19.8,10.2"
            stroke={accent}
            strokeWidth={1.7}
            style={{ opacity: active ? 1 : 0, transform: active ? 'scale(1)' : 'scale(0.4)', transformOrigin: '12px 10px', transition: spring }}
          />
        </svg>
      );

    case 'automation':
    case 'auto-schedule':
      return (
        <svg {...common}>
          <g style={gStyle(active ? 'rotate(45deg)' : 'rotate(0deg)', '12px 12px', smooth)}>
            <path d="M 4.4,11.6 A 7.6,7.6 0 0 1 12.2,4.2" stroke={active ? accent : stroke} strokeWidth={1.45} />
            {active && <path d="M 19.6,12.4 A 7.6,7.6 0 0 1 11.8,19.8" stroke={accent} strokeWidth={1.45} />}
          </g>
          <g style={gStyle(active ? 'scale(1) rotate(90deg)' : 'scale(0.84) rotate(0deg)', '10.2px 13.4px', smooth)}>
            <path d={sparkle4(10.2, 13.4, 6.6, 1.55)} fill={fillSoft} stroke={stroke} strokeWidth={1.75} />
          </g>
          <g style={gStyle(active ? 'scale(1) rotate(90deg)' : 'scale(0.6) rotate(0deg)', '17.8px 6.2px', smooth)}>
            <path d={sparkle4(17.8, 6.2, 3.6, 0.85)} fill={active ? accent : 'none'} stroke={active ? accent : stroke} strokeWidth={1.5} />
          </g>
        </svg>
      );

    case 'settings':
    case 'mode-custom':
      return (
        <svg {...common}>
          <g style={gStyle(active ? 'rotate(90deg)' : 'rotate(0deg)', '12px 12px', smooth)}>
            <path d={`${GEAR_D} ${circ(12, 12, 3.1)}`} fill={fillSoft} fillRule="evenodd" stroke="none" />
            <path d={GEAR_D} stroke={stroke} strokeWidth={active ? 1.9 : 1.75} />
            <circle cx="12" cy="12" r="3.1" stroke={stroke} strokeWidth={1.75} />
            {active && <circle cx="12" cy="12" r="1.2" fill={accent} stroke="none" />}
          </g>
        </svg>
      );

    case 'mode-office':
      return (
        <svg {...common}>
          <g style={gStyle(active ? 'translateY(-0.4px)' : 'translateY(0.35px) scale(0.98)', '12px 9.8px')}>
            <path d={`${LAPTOP_LID} ${LAPTOP_CUT}`} fill={fillSoft} fillRule="evenodd" stroke="none" />
            <path d={LAPTOP_LID} stroke={stroke} strokeWidth={active ? 1.9 : 1.7} />
          </g>
          <path d={LAPTOP_BASE} fill={fillSoft} stroke={stroke} strokeWidth={1.6} />
          {!active ? (
            <path d="M 8.2,9.8 L 15.8,9.8" stroke={stroke} strokeWidth={1.4} />
          ) : (
            <g>
              <path d="M 7.5,7.4 L 7.5,12.2" stroke={accent} strokeWidth={1.6} />
              <path d="M 10.4,7.4 L 16.4,7.4 M 10.4,9.8 L 16.4,9.8 M 10.4,12.2 L 14.4,12.2" stroke={stroke} strokeWidth={1.3} />
            </g>
          )}
        </svg>
      );

    case 'mode-gaming':
      return (
        <svg {...common}>
          <g style={gStyle(active ? 'translateY(-0.4px) scale(1.02)' : 'translateY(0.4px) scale(0.96)')}>
            <path d={`${PAD_BODY} ${circ(7.4, 11.1, 2.75)} ${circ(16.6, 11.1, 2.75)}`} fill={fillSoft} fillRule="evenodd" stroke="none" />
            <path d={PAD_BODY} stroke={stroke} strokeWidth={active ? 1.9 : 1.75} />
            <path d="M 5.6,4.5 H 8.8 M 15.2,4.5 H 18.4" stroke={active ? accent : 'transparent'} strokeWidth={1.5} />
          </g>
          <path d="M 7.4,9.1 L 7.4,13.1 M 5.4,11.1 L 9.4,11.1" stroke={active ? accent : stroke} strokeWidth={1.7} />
          <g fill={active ? accent : stroke} stroke="none">
            <circle cx="16.6" cy="9.3" r="0.9" />
            <circle cx="16.6" cy="12.9" r="0.9" />
            <circle cx="14.8" cy="11.1" r="0.9" />
            <circle cx="18.4" cy="11.1" r="0.9" />
          </g>
        </svg>
      );

    case 'mode-turbo':
      return (
        <svg {...common}>
          <path d={BOLT_D} fill={fillSoft} stroke={stroke} strokeWidth={active ? 1.9 : 1.75} style={gStyle(active ? 'translateY(-0.5px)' : 'translateY(0.6px) rotate(-6deg)')} />
          <path
            d="M 5.4,7.4 A 7.8,7.8 0 0 0 4.0,13.6 M 18.6,16.6 A 7.8,7.8 0 0 0 20.0,10.4"
            stroke={accent}
            strokeWidth={1.55}
            style={{ opacity: active ? 1 : 0, transition: spring }}
          />
          {active && <circle cx="18.6" cy="5.6" r="1.0" fill={accent} stroke="none" />}
        </svg>
      );

    case 'mode-turbo-quiet':
      return (
        <svg {...common}>
          <path d={QUIET_BOLT_D} fill={fillSoft} stroke={stroke} strokeWidth={active ? 1.85 : 1.65} style={gStyle(active ? 'translateY(-0.4px)' : 'translateY(0.5px) scale(0.96)')} />
          <path d={QUIET_MOON_D} fill={active ? accent : 'none'} stroke={active ? accent : stroke} strokeWidth={1.4} style={gStyle(active ? 'rotate(8deg) scale(1.06)' : 'rotate(-14deg) scale(0.9)', '17px 8px')} />
          <path
            d="M 13.8,16.8 Q 16.6,15.4 19.6,16.8 M 14.8,19.1 Q 16.6,18.2 18.6,19.1"
            stroke={accent}
            strokeWidth={1.45}
            style={{ opacity: active ? 1 : 0, transform: active ? 'translateY(0)' : 'translateY(2px)', transition: spring }}
          />
        </svg>
      );

    case 'mode-turbo-extreme':
      return (
        <svg {...common}>
          <path d={BOLT_D} fill={fillSoft} stroke={stroke} strokeWidth={active ? 2.0 : 1.8} style={gStyle(active ? 'scale(1.04) translateY(-0.5px)' : 'scale(0.96)')} />
          <path d="M 4.7,6.6 A 8.8,8.8 0 0 0 3.3,14.6 M 19.3,17.4 A 8.8,8.8 0 0 0 20.7,9.4" stroke={active ? accent : stroke} strokeWidth={active ? 1.75 : 1.4} style={gStyle(active ? 'scale(1.03)' : 'scale(0.88)', '12px 12px')} />
          <path
            d="M 6.7,8.4 A 6.4,6.4 0 0 0 5.8,13.6 M 17.3,15.6 A 6.4,6.4 0 0 0 18.2,10.4"
            stroke={stroke}
            strokeWidth={1.35}
            style={{ opacity: active ? 1 : 0, transition: spring }}
          />
          <path
            d="M 17.2,5.8 L 19.8,3.6 M 6.8,18.2 L 4.2,20.4"
            stroke={accent}
            strokeWidth={1.55}
            style={{ opacity: active ? 1 : 0, transform: active ? 'scale(1)' : 'scale(0.6)', transformOrigin: '12px 12px', transition: spring }}
          />
        </svg>
      );

    case 'mode-custom1':
    case 'mode-custom2':
    case 'mode-custom3': {
      const ks = name === 'mode-custom1' ? [7.8, 9.4, 7.2] : name === 'mode-custom2' ? [12.0, 14.2, 10.6] : [16.0, 16.8, 15.4];
      const ys = [6.5, 12.0, 17.5];
      return (
        <svg {...common}>
          {ks.map((k, i) => (
            <g key={i}>
              <line x1="3.4" y1={ys[i]} x2="20.6" y2={ys[i]} stroke={stroke} strokeOpacity={active ? 0.52 : 0.72} strokeWidth={1.45} />
              <line x1="3.4" y1={ys[i]} x2={Math.max(3.4, k - 2.0)} y2={ys[i]} stroke={active ? accent : stroke} strokeWidth={active ? 1.9 : 1.45} style={{ transition: smooth }} />
              <circle
                cx={0}
                cy={ys[i]}
                r="1.95"
                fill={active ? accent : '#0c111a'}
                stroke={active ? '#fff' : stroke}
                strokeWidth={1.55}
                style={{ transform: `translateX(${k}px)`, transition: 'transform 0.34s cubic-bezier(0.22, 1, 0.36, 1), fill 0.24s ease' }}
              />
            </g>
          ))}
          <circle cx="20.2" cy="3.8" r="1.1" fill={accent} stroke="none" style={{ opacity: name === 'mode-custom3' && active ? 1 : 0, transition: spring }} />
        </svg>
      );
    }

    case 'lid-logo':
      return (
        <svg {...common}>
          <path d={BRAND_HEX} fill={active ? 'rgba(255,255,255,0.18)' : 'none'} stroke={stroke} strokeWidth={active ? 2.0 : 1.75} style={gStyle(active ? 'scale(1.04)' : 'scale(0.94)')} />
          <path d={BRAND_WAVE} stroke={active ? '#FFFFFF' : stroke} strokeWidth={active ? 2.35 : 1.85} />
        </svg>
      );

    case 'mux-hybrid':
      return (
        <svg {...common}>
          <path d={rrect(3.2, 4.8, 11.8, 9.4, 2.6)} stroke={stroke} strokeWidth={active ? 1.9 : 1.7} style={gStyle(active ? 'translate(-0.6px, -0.5px)' : 'translate(0, 0)')} />
          <path d={rrect(9.0, 9.8, 11.8, 9.4, 2.6)} fill={fillSoft} stroke={stroke} strokeWidth={active ? 1.9 : 1.7} style={gStyle(active ? 'translate(0.6px, 0.5px)' : 'translate(0, 0)')} />
        </svg>
      );

    case 'mux-discrete':
      return (
        <svg {...common}>
          <path d={OFFICE_SCREEN} fill={fillSoft} stroke={stroke} strokeWidth={active ? 1.9 : 1.75} style={gStyle(active ? 'translateY(-0.4px)' : 'translateY(0)')} />
          <path d="M 8.8,19.8 L 15.2,19.8 M 12,16.8 L 12,19.8" stroke={stroke} strokeWidth={1.85} />
          <path d="M 12.6,7.4 L 9.6,11.1 H 12.0 L 11.4,14.1 L 14.4,10.4 H 12.0 Z" fill={active ? accent : 'none'} stroke={active ? accent : stroke} strokeWidth={1.2} style={gStyle(active ? 'scale(1.12)' : 'scale(0.92)', '12px 10.8px')} />
        </svg>
      );

    case 'strategy-quiet':
      return (
        <svg {...common}>
          <path d="M 15.4,15.6 A 6.6,6.6 0 1 1 11.2,4.4 A 5.4,5.4 0 0 0 15.4,15.6 Z" fill={fillSoft} stroke={stroke} strokeWidth={active ? 1.9 : 1.75} style={gStyle(active ? 'rotate(6deg)' : 'rotate(-14deg)', '11.5px 12.2px')} />
          <path d={sparkle4(17.8, 7.2, 2.3, 0.55)} fill={active ? accent : 'none'} stroke={active ? accent : stroke} strokeWidth={1.2} />
        </svg>
      );

    case 'strategy-balanced':
      return (
        <svg {...common}>
          <g style={gStyle(active ? 'rotate(180deg)' : 'rotate(0deg)', '12px 12px', smooth)}>
            <path d="M 5.4,10.2 A 6.9,6.9 0 0 1 18.2,8.4 M 16.0,8.2 H 18.5 V 5.7 M 18.6,13.8 A 6.9,6.9 0 0 1 5.8,15.6 M 8.0,15.8 H 5.5 V 18.3" stroke={stroke} strokeWidth={active ? 1.95 : 1.7} />
          </g>
          <circle cx="12" cy="12" r="2.2" fill={active ? accent : 'none'} stroke={active ? accent : stroke} strokeWidth={1.6} />
        </svg>
      );

    case 'strategy-response':
      return (
        <svg {...common}>
          {active && (
            <path d="M 8.6,12.4 C 6.2,13.4 4.8,15.8 4.4,19.6 C 8.2,19.2 10.6,17.8 11.6,15.4 Z" fill={accent} stroke="none" />
          )}
          <g style={gStyle(active ? 'translate(0.8px, -0.8px)' : 'translate(-1px, 1px)', '13px 11px')}>
            <path d={`M 18.8,5.2 C 19.3,5.7 18.6,10.2 15.1,13.7 L 10.3,8.9 C 13.8,5.4 18.3,4.7 18.8,5.2 Z ${circ(14.5, 9.5, 1.5)}`} fill={fillSoft} fillRule="evenodd" stroke="none" />
            <path d="M 18.8,5.2 C 19.3,5.7 18.6,10.2 15.1,13.7 L 10.3,8.9 C 13.8,5.4 18.3,4.7 18.8,5.2 Z" stroke={stroke} strokeWidth={active ? 1.9 : 1.75} />
            <path d="M 10.3,8.9 L 7.0,9.5 L 9.0,11.6 M 15.1,13.7 L 14.5,17.0 L 12.4,15.0" stroke={stroke} strokeWidth={1.65} />
            <circle cx="14.5" cy="9.5" r="1.5" stroke={stroke} strokeWidth={1.45} />
          </g>
        </svg>
      );

    case 'wifi':
      return (
        <svg {...common}>
          <circle cx="12" cy="19.1" r={active ? 1.9 : 1.45} fill={active ? accent : stroke} stroke="none" style={{ transition: 'r 0.25s ease, fill 0.25s ease' }} />
          <path d="M 9.3,16.1 A 4.1,4.1 0 0 1 14.7,16.1" stroke={stroke} strokeWidth={active ? 2.05 : 1.75} style={{ opacity: active ? 1 : 0.72, transform: active ? 'scale(1)' : 'scale(0.94)', transformOrigin: '12px 19px', transition: 'transform 0.28s cubic-bezier(0.22,1,0.36,1) 0ms, opacity 0.22s ease' }} />
          <path d="M 6.3,12.7 A 8.2,8.2 0 0 1 17.7,12.7" stroke={stroke} strokeWidth={active ? 2.05 : 1.75} style={{ opacity: active ? 1 : 0.6, transform: active ? 'scale(1)' : 'scale(0.92)', transformOrigin: '12px 19px', transition: 'transform 0.32s cubic-bezier(0.22,1,0.36,1) 50ms, opacity 0.24s ease' }} />
          <path d="M 3.1,9.1 A 12.8,12.8 0 0 1 20.9,9.1" stroke={stroke} strokeWidth={active ? 2.05 : 1.75} style={{ opacity: active ? 1 : 0.48, transform: active ? 'scale(1)' : 'scale(0.9)', transformOrigin: '12px 19px', transition: 'transform 0.36s cubic-bezier(0.22,1,0.36,1) 100ms, opacity 0.26s ease' }} />
        </svg>
      );

    case 'bluetooth':
      return (
        <svg {...common}>
          <circle cx="12" cy="12" r="9.2" fill="rgba(255,255,255,0.14)" stroke={accent} strokeWidth={1.35} style={{ opacity: active ? 1 : 0, transform: active ? 'scale(1)' : 'scale(0.72)', transformOrigin: '12px 12px', transition: spring }} />
          <path d="M 7.1,7.7 L 16.8,16.3 L 12.0,20.6 V 3.4 L 16.8,7.7 L 7.1,16.3" stroke={stroke} strokeWidth={active ? 2.0 : 1.75} style={gStyle(active ? 'scale(0.92)' : 'scale(1)')} />
        </svg>
      );

    case 'fn-lock':
      return (
        <svg {...common}>
          <path d={rrect(3.4, 5.2, 17.2, 13.6, 3.8)} fill={fillDim} stroke={active ? accent : stroke} strokeWidth={active ? 1.95 : 1.75} style={gStyle(active ? 'translateY(0.5px) scale(0.96)' : 'translateY(-0.3px)')} />
          <path d="M 7.5,15.2 V 9.8 Q 7.5,9.0 8.3,9.0 H 11.1 M 7.5,12.2 H 10.2 M 13.4,15.2 V 10.8 A 1.7,1.7 0 0 1 16.8,10.8 V 15.2" stroke={active ? '#fff' : stroke} strokeWidth={active ? 1.9 : 1.7} style={gStyle(active ? 'translateY(0.4px)' : 'translateY(0)')} />
        </svg>
      );

    case 'win-lock':
      return (
        <svg {...common}>
          <g style={gStyle(active ? 'scale(1.04)' : 'scale(0.96)')}>
            <path d={rrect(4, 4, 7, 7, 2.1)} fill={active ? accent : fillSoft} stroke={active ? accent : stroke} strokeWidth={1.65} style={{ transition: 'fill 0.22s ease, stroke 0.22s ease' }} />
            <path d={rrect(13, 4, 7, 7, 2.1)} fill={fillSoft} stroke={stroke} strokeWidth={1.65} style={{ transition: 'fill 0.22s ease' }} />
            <path d={rrect(4, 13, 7, 7, 2.1)} fill={fillSoft} stroke={stroke} strokeWidth={1.65} style={{ transition: 'fill 0.22s ease' }} />
            <path d={rrect(13, 13, 7, 7, 2.1)} fill={active ? accent : fillSoft} stroke={active ? accent : stroke} strokeWidth={1.65} style={{ transition: 'fill 0.22s ease, stroke 0.22s ease' }} />
          </g>
        </svg>
      );

    case 'touchpad':
      return (
        <svg {...common}>
          <path d={rrect(3.2, 5.0, 17.6, 14.0, 3.4)} fill={fillDim} stroke={stroke} strokeWidth={active ? 1.9 : 1.75} style={gStyle(active ? 'scale(1.02)' : 'scale(0.97)')} />
          <path d="M 3.6,14.2 L 20.4,14.2 M 12.0,14.2 L 12.0,18.8" stroke={active ? accent : stroke} strokeWidth={1.65} style={{ transition: 'stroke 0.22s ease' }} />
        </svg>
      );

    case 'mic-mute':
      return (
        <svg {...common}>
          <path d={rrect(9.2, 3.4, 5.6, 9.6, 2.8)} fill={fillSoft} stroke={stroke} strokeWidth={1.75} />
          <path d="M 6.2,11.2 A 5.8,5.8 0 0 0 17.8,11.2 M 12.0,17.0 V 20.4 M 9.0,20.4 H 15.0" stroke={stroke} strokeWidth={1.75} />
          <line x1="4.5" y1="4.5" x2="19.5" y2="19.5" stroke={accent} strokeWidth={2.1} style={{ opacity: active ? 1 : 0, transition: spring }} />
        </svg>
      );

    case 'keep-awake':
      return (
        <svg {...common}>
          <circle cx="12" cy="12" r={active ? 4.3 : 4.0} fill={fillSoft} stroke={stroke} strokeWidth={1.8} />
          <g style={gStyle(active ? 'rotate(90deg) scale(1.04)' : 'rotate(0deg) scale(0.84)', '12px 12px', smooth)}>
            {Array.from({ length: 8 }, (_, i) => {
              const [x1, y1] = rotPt(12, 2.9, i * 45);
              const [x2, y2] = rotPt(12, 5.1, i * 45);
              return <line key={i} x1={x1} y1={y1} x2={x2} y2={y2} stroke={active ? accent : stroke} strokeWidth={1.65} />;
            })}
          </g>
        </svg>
      );

    case 'osd':
      return (
        <svg {...common}>
          <path d={rrect(2.0, 3.2, 20.0, 13.2, 2.8)} stroke={stroke} strokeWidth={active ? 1.9 : 1.7} />
          <path d="M 8.4,20.2 L 15.6,20.2 M 12.0,16.4 L 12.0,20.2" stroke={stroke} strokeWidth={1.85} />
          <path
            d={rrect(3.5, 6.0, 17.0, 7.6, 2.2)}
            fill="rgba(var(--accent-rgb), 0.35)"
            stroke={accent}
            strokeWidth={1.2}
            style={{ opacity: active ? 1 : 0, transform: active ? 'scaleX(1)' : 'scaleX(0.35)', transformOrigin: '12px 9.8px', transition: spring }}
          />
          <text x="12" y="11.6" textAnchor="middle" fill={stroke} fontSize="5.8" fontWeight="700" stroke="none" fontFamily="Segoe UI, sans-serif">
            OSD
          </text>
        </svg>
      );

    case 'high-refresh':
      return (
        <svg {...common}>
          <path d={rrect(2.0, 4.0, 20.0, 16.0, 3.6)} fill={fillDim} stroke={stroke} strokeWidth={active ? 1.9 : 1.75} />
          <text
            x="12"
            y="13.6"
            textAnchor="middle"
            fill={stroke}
            fontSize={active ? '7.2' : '8.2'}
            fontWeight="700"
            stroke="none"
            fontFamily="Segoe UI, sans-serif"
            style={{ transform: active ? 'scale(1.04)' : 'scale(0.95)', transformOrigin: '12px 12px', transition: spring }}
          >
            {active ? '240' : '60'}
          </text>
          <line
            x1="6.2"
            y1="17.2"
            x2="17.8"
            y2="17.2"
            stroke={accent}
            strokeWidth={1.6}
            style={{ opacity: active ? 1 : 0, transform: active ? 'scaleX(1)' : 'scaleX(0)', transformOrigin: '12px 17.2px', transition: spring }}
          />
        </svg>
      );

    case 'kb-backlight':
      return (
        <svg {...common}>
          <path d={rrect(3.0, 10.4, 18.0, 9.4, 3.0)} fill={fillDim} stroke={stroke} strokeWidth={active ? 1.9 : 1.75} />
          <path d="M 6.8,13.7 H 7.6 M 10.3,13.7 H 11.1 M 13.8,13.7 H 14.6 M 17.0,13.7 H 17.6 M 8.0,16.8 H 16.0" stroke={stroke} strokeWidth={1.65} />
          <path
            d="M 6.4,5.0 L 8.3,7.6 M 12.0,3.4 L 12.0,6.8 M 17.6,5.0 L 15.7,7.6"
            stroke={active ? accent : stroke}
            strokeWidth={active ? 1.9 : 1.5}
            style={{ opacity: active ? 1 : 0.35, transform: active ? 'translateY(-0.6px) scaleY(1.12)' : 'translateY(1.6px) scaleY(0.65)', transformOrigin: '12px 8.5px', transition: spring }}
          />
        </svg>
      );

    case 'cpu':
      return (
        <svg {...common}>
          <path d="M 9.3,3.4 V 6.2 M 12,3.4 V 6.2 M 14.7,3.4 V 6.2 M 9.3,17.8 V 20.6 M 12,17.8 V 20.6 M 14.7,17.8 V 20.6 M 3.4,9.3 H 6.2 M 3.4,12 H 6.2 M 3.4,14.7 H 6.2 M 17.8,9.3 H 20.6 M 17.8,12 H 20.6 M 17.8,14.7 H 20.6" stroke={stroke} strokeWidth={1.55} />
          <path d={`${rrect(6.5, 6.5, 11.0, 11.0, 3.0)} ${rrect(9.6, 9.6, 4.8, 4.8, 1.4)}`} fill={fillSoft} fillRule="evenodd" stroke="none" />
          <path d={rrect(6.5, 6.5, 11.0, 11.0, 3.0)} stroke={stroke} strokeWidth={1.8} />
        </svg>
      );

    case 'ram-stick':
      return (
        <svg {...common}>
          <rect x="3" y="7" width="18" height="9" rx="2" stroke={stroke} strokeWidth="1.75" fill={fillDim} />
          <path d="M 7,10 V 13 M 11,10 V 13 M 15,10 V 13 M 18,10 V 13 M 6,16 V 19 M 10,16 V 19 M 14,16 V 19 M 18,16 V 19" stroke={stroke} strokeWidth="1.5" />
        </svg>
      );

    case 'storage-drive':
      return (
        <svg {...common}>
          <rect x="4" y="4" width="16" height="16" rx="3" stroke={stroke} strokeWidth="1.75" fill={fillDim} />
          <line x1="4" y1="14" x2="20" y2="14" stroke={stroke} strokeWidth="1.6" />
          <circle cx="8.5" cy="17" r="1" fill={stroke} stroke="none" />
        </svg>
      );
  }
}
