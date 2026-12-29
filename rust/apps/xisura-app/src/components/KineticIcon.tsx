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
  | 'mode-custom1'
  | 'mode-custom2'
  | 'mode-custom3'
  | 'cpu'
  | 'gpu-chip'
  | 'ram-stick'
  | 'storage-drive'
  | 'battery'
  | 'fan-blade'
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
  | 'strategy-quiet'
  | 'strategy-balanced'
  | 'strategy-perf';

interface KineticIconProps {
  name: KineticIconName;
  size?: number;
  active?: boolean;
  className?: string;
}

/**
 * Unified rounded white linear SVG icon library (`24x24` viewBox, round caps/joins, 1.75px stroke).
 * Every icon smoothly morphs between idle and active states without perpetual spinning animations.
 */
export function KineticIcon({ name, size = 20, active = false, className = '' }: KineticIconProps) {
  const stroke = active ? '#FFFFFF' : 'rgba(226, 232, 244, 0.78)';
  const accent = active ? 'var(--accent)' : 'rgba(226, 232, 244, 0.35)';
  const softFill = active ? 'rgba(255, 255, 255, 0.14)' : 'transparent';

  return (
    <span className={`kinetic-icon ${active ? 'is-active' : ''} ${className}`} aria-hidden="true">
      <svg
        width={size}
        height={size}
        viewBox="0 0 24 24"
        fill="none"
        stroke={stroke}
        strokeWidth="1.75"
        strokeLinecap="round"
        strokeLinejoin="round"
      >
        {renderIconBody(name, active, stroke, accent, softFill)}
      </svg>
    </span>
  );
}

function renderIconBody(
  name: KineticIconName,
  active: boolean,
  stroke: string,
  accent: string,
  softFill: string,
) {
  switch (name) {
    case 'home':
      return (
        <>
          <path className="k-anim" d="M4.5 10.5L12 4.5L19.5 10.5V18.5C19.5 19.33 18.83 20 18 20H6C5.17 20 4.5 19.33 4.5 18.5V10.5Z" fill={softFill} />
          <path className="k-anim" d="M9.5 20V14.5C9.5 13.95 9.95 13.5 10.5 13.5H13.5C14.05 13.5 14.5 13.95 14.5 14.5V20" style={{ transform: active ? 'scaleY(1.06)' : 'scaleY(1)' }} />
        </>
      );
    case 'performance':
      return (
        <>
          <path d="M5.5 16.5A8 8 0 1 1 18.5 16.5" opacity={active ? 1 : 0.72} />
          <path className="k-anim" d="M12 14L16.2 9.8" style={{ transformOrigin: '12px 14px', transform: active ? 'rotate(24deg)' : 'rotate(-36deg)' }} stroke={active ? accent : stroke} strokeWidth="2" />
          <circle cx="12" cy="14" r="1.4" fill={stroke} />
          <path d="M7.5 18.5H16.5" opacity="0.55" />
        </>
      );
    case 'gpu':
    case 'gpu-chip':
      return (
        <>
          <rect className="k-anim" x="4" y="6.5" width="16" height="11" rx="2.5" fill={softFill} />
          <circle className="k-anim" cx="9.2" cy="12" r="2.2" style={{ transform: active ? 'scale(1.12)' : 'scale(1)' }} />
          <path d="M14.5 10H17M14.5 14H17" opacity={active ? 1 : 0.65} />
          <path d="M7.5 17.5V19.5M12 17.5V19.5M16.5 17.5V19.5" opacity="0.7" />
        </>
      );
    case 'fan':
    case 'fan-blade':
    case 'strong-cooling':
      return (
        <>
          <circle cx="12" cy="12" r="8.2" opacity={active ? 0.92 : 0.55} />
          <g className="k-anim" style={{ transformOrigin: '12px 12px', transform: active ? 'rotate(90deg)' : 'rotate(0deg)' }}>
            <path d="M12 12C12 8.2 14.2 6.8 15.6 8.2C16.6 9.2 14.9 11.4 12 12Z" fill={softFill} />
            <path d="M12 12C15.8 12 17.2 14.2 15.8 15.6C14.8 16.6 12.6 14.9 12 12Z" fill={softFill} />
            <path d="M12 12C12 15.8 9.8 17.2 8.4 15.8C7.4 14.8 9.1 12.6 12 12Z" fill={softFill} />
            <path d="M12 12C8.2 12 6.8 9.8 8.2 8.4C9.2 7.4 11.4 9.1 12 12Z" fill={softFill} />
          </g>
          <circle cx="12" cy="12" r="1.4" fill={stroke} />
        </>
      );
    case 'lighting':
    case 'kb-backlight':
      return (
        <>
          <rect className="k-anim" x="3.5" y="10" width="17" height="8.5" rx="2.2" fill={softFill} />
          <path d="M7 13H7.01M10.3 13H10.31M13.6 13H13.61M17 13H17.01M8 16H16" strokeWidth="1.9" />
          <path className="k-anim" d="M8.5 7L7.5 5M12 6.5V4.2M15.5 7L16.5 5" opacity={active ? 1 : 0.3} style={{ transform: active ? 'translateY(-1px)' : 'translateY(1px)' }} stroke={active ? accent : stroke} />
        </>
      );
    case 'automation':
    case 'auto-schedule':
      return (
        <>
          <path className="k-anim" d="M12 4.5C16.14 4.5 19.5 7.86 19.5 12C19.5 16.14 16.14 19.5 12 19.5" opacity={active ? 1 : 0.65} style={{ transform: active ? 'rotate(18deg)' : 'rotate(0deg)' }} />
          <path className="k-anim" d="M12 19.5C7.86 19.5 4.5 16.14 4.5 12C4.5 7.86 7.86 4.5 12 4.5" strokeDasharray="3.2 2.8" />
          <path className="k-anim" d="M12 8.2L13.1 10.9L15.8 12L13.1 13.1L12 15.8L10.9 13.1L8.2 12L10.9 10.9L12 8.2Z" fill={softFill} style={{ transform: active ? 'scale(1.08)' : 'scale(0.88)' }} />
        </>
      );
    case 'settings':
      return (
        <>
          <path className="k-anim" d="M12 3.8L18.5 7.55V16.45L12 20.2L5.5 16.45V7.55L12 3.8Z" fill={softFill} style={{ transform: active ? 'rotate(30deg)' : 'rotate(0deg)' }} />
          <circle cx="12" cy="12" r="2.8" />
        </>
      );
    case 'mode-office':
      return (
        <>
          <rect x="4" y="6" width="16" height="10.5" rx="2.2" fill={softFill} />
          <path d="M3 19H21" />
          {/* Standby horizon bar morphs into workspace split lines when active */}
          <line className="k-anim" x1="8" y1="11.2" x2="8" y2="11.2" style={{ transform: active ? 'translateY(0px) scaleY(1)' : 'scaleY(0.1)', opacity: active ? 1 : 0 }} />
          <path className="k-anim" d="M7.5 13.6H16.5" style={{ opacity: active ? 0 : 0.85 }} />
          <g className="k-anim" style={{ opacity: active ? 1 : 0, transform: active ? 'translateX(0)' : 'translateX(-2px)' }}>
            <line x1="8.2" y1="8.5" x2="8.2" y2="14" />
            <line x1="11" y1="9.5" x2="16.2" y2="9.5" />
            <line x1="11" y1="11.6" x2="15.2" y2="11.6" />
            <line x1="11" y1="13.7" x2="14.2" y2="13.7" />
          </g>
        </>
      );
    case 'mode-gaming':
      return (
        <>
          <circle cx="12" cy="12" r="7.5" fill={softFill} opacity={active ? 1 : 0.72} />
          <path className="k-anim" d="M12 3.5V7M12 17V20.5M3.5 12H7M17 12H20.5" style={{ transform: active ? 'scale(1.06)' : 'scale(0.95)' }} />
          <circle className="k-anim" cx="12" cy="12" r="2.1" fill={active ? stroke : 'none'} />
        </>
      );
    case 'mode-turbo':
    case 'mode-turbo-extreme':
      return (
        <>
          <path className="k-anim" d="M13.2 4.2L6.8 13H12L10.8 19.8L17.2 11H12L13.2 4.2Z" fill={softFill} style={{ transform: active ? 'scale(1.08)' : 'scale(1)' }} />
          <path className="k-anim" d="M4.2 8.5A8.5 8.5 0 0 1 6.8 5.2M19.8 15.5A8.5 8.5 0 0 1 17.2 18.8" opacity={active ? 1 : 0} />
        </>
      );
    case 'mode-turbo-quiet':
      return (
        <>
          <path className="k-anim" d="M13.2 4.5L7.4 12.6H12L11 19.5L16.6 11.4H12L13.2 4.5Z" fill={softFill} opacity={active ? 1 : 0.85} />
          <path d="M4.8 12A7.2 7.2 0 0 1 12 4.8" opacity={active ? 0.85 : 0.35} />
        </>
      );
    case 'mode-custom1':
    case 'mode-custom2':
    case 'mode-custom3':
      return (
        <>
          <rect x="5" y="5" width="14" height="14" rx="4" fill={softFill} />
          <path d={name === 'mode-custom1' ? 'M12 8.5V15.5M10.5 9.8L12 8.5' : name === 'mode-custom2' ? 'M9.8 9.8A2.2 2.2 0 1 1 13.6 11.4L9.8 15.5H14.2' : 'M9.8 9.2H14L11.6 11.8A2.1 2.1 0 1 1 9.8 15.2'} strokeWidth="1.9" />
        </>
      );
    case 'cpu':
      return (
        <>
          <rect x="6.5" y="6.5" width="11" height="11" rx="2.2" fill={softFill} />
          <rect x="9.5" y="9.5" width="5" height="5" rx="1" />
          <path d="M9.5 4V6.5M14.5 4V6.5M9.5 17.5V20M14.5 17.5V20M4 9.5H6.5M4 14.5H6.5M17.5 9.5H20M17.5 14.5H20" opacity="0.78" />
        </>
      );
    case 'ram-stick':
      return (
        <>
          <rect x="3.5" y="7" width="17" height="8" rx="2" fill={softFill} />
          <path d="M7.2 10.2V11.8M10.4 10.2V11.8M13.6 10.2V11.8M16.8 10.2V11.8" strokeWidth="2" />
          <path d="M6.5 15V17.8M10.2 15V17.8M13.8 15V17.8M17.5 15V17.8" opacity="0.78" />
        </>
      );
    case 'storage-drive':
      return (
        <>
          <rect x="4.5" y="5" width="15" height="14" rx="2.4" fill={softFill} />
          <path d="M4.5 14H19.5" />
          <circle cx="16.2" cy="16.5" r="0.9" fill={stroke} />
          <path d="M8 9.2H16" opacity="0.65" />
        </>
      );
    case 'battery':
      return (
        <>
          <rect x="3.5" y="7.5" width="15" height="9" rx="2.2" fill={softFill} />
          <path d="M20.5 10.5V13.5" />
          <rect x="6" y="10" width={active ? '9.5' : '6.5'} height="4" rx="0.8" fill={stroke} stroke="none" />
        </>
      );
    case 'wifi':
      return (
        <>
          <path className="k-anim" d="M4.5 9.5A11 11 0 0 1 19.5 9.5" opacity={active ? 1 : 0.45} />
          <path className="k-anim" d="M7.5 12.8A7 7 0 0 1 16.5 12.8" opacity={active ? 1 : 0.65} />
          <path d="M10.2 15.8A3 3 0 0 1 13.8 15.8" />
          <circle cx="12" cy="18.2" r="1" fill={stroke} />
        </>
      );
    case 'bluetooth':
      return <path className="k-anim" d="M7.5 8L16.5 16L12 20V4L16.5 8L7.5 16" opacity={active ? 1 : 0.65} />;
    case 'fn-lock':
      return (
        <>
          <rect x="4" y="5.5" width="16" height="13" rx="3" fill={softFill} />
          <path d="M8.5 15V9.5H11.5M8.5 12.2H11M13.5 15V11.2M13.5 12.2A1.6 1.6 0 0 1 16.2 13.4V15" strokeWidth="1.65" />
        </>
      );
    case 'win-lock':
      return (
        <>
          <rect x="4.5" y="4.5" width="6.5" height="6.5" rx="1.4" fill={softFill} />
          <rect x="13" y="4.5" width="6.5" height="6.5" rx="1.4" fill={softFill} />
          <rect x="4.5" y="13" width="6.5" height="6.5" rx="1.4" fill={softFill} />
          <rect x="13" y="13" width="6.5" height="6.5" rx="1.4" fill={softFill} />
        </>
      );
    case 'touchpad':
      return (
        <>
          <rect x="3.5" y="5.5" width="17" height="13" rx="2.5" fill={softFill} />
          <path d="M3.5 14.2H20.5M12 14.2V18.5" opacity={active ? 1 : 0.6} />
        </>
      );
    case 'lid-logo':
      // Simplified New Wave Logo: rounded hexagon + flowing S-wave ribbon
      return (
        <>
          <path
            className="k-anim"
            d="M12 3.2L19.4 7.5V16.5L12 20.8L4.6 16.5V7.5L12 3.2Z"
            fill={softFill}
            opacity={active ? 1 : 0.72}
          />
          <path
            className="k-anim"
            d="M5.2 12.2C7.4 13.8 9.2 9.4 11.4 9.8C13.6 10.2 13.8 14.6 16.2 14.2C17.4 14 18.2 12.9 18.8 12.1"
            stroke={active ? '#FFFFFF' : stroke}
            strokeWidth="2.1"
            style={{ transform: active ? 'scale(1.04)' : 'scale(0.96)' }}
          />
        </>
      );
    case 'mic-mute':
      // Upright centered microphone + smooth diagonal mute slash
      return (
        <>
          <rect x="9.2" y="4" width="5.6" height="9.8" rx="2.8" fill={softFill} />
          <path d="M6.5 11.2A5.5 5.5 0 0 0 17.5 11.2M12 16.8V20M9 20H15" />
          <path className="k-anim" d="M5.2 5.2L18.8 18.8" stroke={active ? '#f87171' : stroke} strokeWidth="2" style={{ opacity: active ? 1 : 0, transform: active ? 'scale(1)' : 'scale(0.6)' }} />
        </>
      );
    case 'keep-awake':
      return (
        <>
          <circle cx="12" cy="12" r="4.2" fill={softFill} />
          <path className="k-anim" d="M12 3.8V5.6M12 18.4V20.2M3.8 12H5.6M18.4 12H20.2M6.2 6.2L7.5 7.5M16.5 16.5L17.8 17.8M17.8 6.2L16.5 7.5M7.5 16.5L6.2 17.8" opacity={active ? 1 : 0.45} style={{ transform: active ? 'rotate(22deg)' : 'rotate(0deg)' }} />
        </>
      );
    case 'osd':
      return (
        <>
          <rect x="3" y="4.5" width="18" height="12.5" rx="2.4" fill={softFill} />
          <path d="M9 20H15M12 17V20" />
          <text x="12" y="13.2" textAnchor="middle" fill={active ? '#fff' : stroke} stroke="none" fontSize="6.4" fontWeight="700" letterSpacing="0.4">
            OSD
          </text>
        </>
      );
    case 'high-refresh':
      return (
        <>
          <rect x="3" y="5" width="18" height="14" rx="3" fill={softFill} />
          <text x="12" y="14.5" textAnchor="middle" fill={active ? '#fff' : stroke} stroke="none" fontSize="7.6" fontWeight="700">
            {active ? '240' : '60'}
          </text>
        </>
      );
    case 'strategy-quiet':
      return (
        <>
          <path d="M15.8 5.2A7 7 0 1 0 18.8 14.5A5.4 5.4 0 0 1 15.8 5.2Z" fill={softFill} />
        </>
      );
    case 'strategy-balanced':
      return (
        <>
          <path d="M12 4.8V19.2M6.5 19.2H17.5" />
          <path d="M6.5 8.5L17.5 8.5" />
          <path d="M5 13.5L6.5 8.5L8 13.5H5ZM16 13.5L17.5 8.5L19 13.5H16Z" fill={softFill} />
        </>
      );
    case 'strategy-perf':
      return (
        <>
          <path d="M12.5 4L6.5 12.8H11.8L10.8 20L17.5 11.2H12.2L12.5 4Z" fill={softFill} />
        </>
      );
  }
}
