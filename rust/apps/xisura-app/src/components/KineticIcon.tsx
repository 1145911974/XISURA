import { MorphIcon, type IconNode } from 'morphicons/react';
import {
  Activity,
  BarChart3,
  BatteryCharging,
  BluetoothConnected,
  BluetoothOff,
  Bolt,
  Briefcase,
  Coffee,
  Cog,
  Combine,
  Compass,
  Cpu,
  Eye,
  EyeOff,
  Fan,
  Flame,
  Gauge,
  Gpu,
  HardDrive,
  Home,
  Joystick,
  Keyboard,
  KeyboardOff,
  LayoutGrid,
  Leaf,
  Lightbulb,
  LineChart,
  MemoryStick,
  Mic,
  MicOff,
  Microchip,
  Monitor,
  MonitorUp,
  Moon,
  MoonStar,
  Orbit,
  PlugZap,
  Radar,
  RefreshCw,
  Rocket,
  Save,
  Scale,
  Server,
  Settings,
  Settings2,
  ShieldCheck,
  Snowflake,
  Sparkles,
  SquareDot,
  SquareSparkles,
  Sun,
  Swords,
  Thermometer,
  ThermometerSun,
  Touchpad,
  TouchpadOff,
  TrendingUp,
  WandSparkles,
  Waypoints,
  Wifi,
  WifiOff,
  Wind,
  Workflow,
  Zap,
} from 'lucide';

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
  | 'fan-blade'
  | 'perf-curve'
  | 'perf-clock'
  | 'perf-temp'
  | 'perf-spl'
  | 'perf-sppt';

interface KineticIconProps {
  name: KineticIconName;
  size?: number;
  active?: boolean;
  brightDefault?: boolean;
  colorOverride?: string;
  className?: string;
}

/* ── Custom Lucide-spec IconNode definitions (24×24 rounded-linear stroke) ── */
function makeFaderNode(k1: number, k2: number, k3: number, spark = false): IconNode {
  const segs: Array<IconNode[number]> = [
    ['line', { x1: '3', y1: '6', x2: String(k1 - 2.2), y2: '6' }],
    ['line', { x1: String(k1 + 2.2), y1: '6', x2: '21', y2: '6' }],
    ['circle', { cx: String(k1), cy: '6', r: '2.1' }],
    ['line', { x1: '3', y1: '12', x2: String(k2 - 2.2), y2: '12' }],
    ['line', { x1: String(k2 + 2.2), y1: '12', x2: '21', y2: '12' }],
    ['circle', { cx: String(k2), cy: '12', r: '2.1' }],
    ['line', { x1: '3', y1: '18', x2: String(k3 - 2.2), y2: '18' }],
    ['line', { x1: String(k3 + 2.2), y1: '18', x2: '21', y2: '18' }],
    ['circle', { cx: String(k3), cy: '18', r: '2.1' }],
  ];
  if (spark) {
    segs.push(['path', { d: 'M19.5 2v3M18 3.5h3' }]);
  }
  return segs;
}

const CUSTOM_IDLE = makeFaderNode(12, 12, 12);
const CUSTOM_1 = makeFaderNode(7, 9.5, 6.8);
const CUSTOM_2 = makeFaderNode(12, 14.8, 10.5);
const CUSTOM_3 = makeFaderNode(16.8, 17.6, 15.6, true);

/**
 * Pure-White Studio Rounded-Linear Kinetic Icon System (Round 1-3 Confirmed: 35/40 updated!)
 * Powered by official `morphicons` (Procrustes polar spring morphing) + `lucide` IconNodes.
 * - Zero theme-color tinting (100% pure crisp white hierarchy).
 * - Custom pure-white SVGs for `osd` (B), `high-refresh` (C), and `fn-lock` (B).
 * - Pending Round-4 replacement: `lighting`, `auto-schedule`, `mux-hybrid`.
 */
export function KineticIcon({
  name,
  size = 24,
  active = false,
  brightDefault = false,
  colorOverride,
  className,
}: KineticIconProps) {
  const color = colorOverride ?? (active || brightDefault ? '#FFFFFF' : 'rgba(255, 255, 255, 0.78)');
  const strokeWidth = active ? 2.0 : 1.78;

  // Confirmed OSD B: Monitor bezel with crisp "OSD" text inside, slashed when inactive
  if (name === 'osd') {
    return (
      <svg
        width={size}
        height={size}
        viewBox="0 0 24 24"
        fill="none"
        stroke={color}
        strokeWidth={strokeWidth}
        strokeLinecap="round"
        strokeLinejoin="round"
        className={className}
        style={{ display: 'block', flexShrink: 0, overflow: 'visible' }}
        aria-hidden="true"
      >
        <rect x="2.5" y="4" width="19" height="13" rx="2.5" />
        <path d="M8.5 20h7M12 17v3" />
        <text
          x="12"
          y="12.6"
          textAnchor="middle"
          fill={color}
          stroke="none"
          fontSize="5.8"
          fontWeight="700"
          opacity={active ? 1 : 0.42}
          style={{ transition: 'opacity 200ms ease' }}
        >
          OSD
        </text>
        {!active && <line x1="4" y1="3" x2="20" y2="18" stroke={color} strokeWidth="1.9" />}
      </svg>
    );
  }

  // Confirmed High-Refresh C: Circular dashed 60 <-> solid 240 ring badge
  if (name === 'high-refresh') {
    return (
      <svg
        width={size}
        height={size}
        viewBox="0 0 24 24"
        fill="none"
        stroke={color}
        strokeWidth={strokeWidth}
        strokeLinecap="round"
        strokeLinejoin="round"
        className={className}
        style={{ display: 'block', flexShrink: 0, overflow: 'visible' }}
        aria-hidden="true"
      >
        <circle
          cx="12"
          cy="12"
          r="9.5"
          strokeDasharray={active ? '60 0' : '4 3.5'}
          style={{ transition: 'stroke-dasharray 280ms ease' }}
        />
        <text
          x="12"
          y="14.5"
          textAnchor="middle"
          fill={color}
          stroke="none"
          fontSize={active ? '7.2' : '8.2'}
          fontWeight="700"
          fontFamily="Segoe UI, system-ui, sans-serif"
          style={{ transition: 'font-size 180ms ease' }}
        >
          {active ? '240' : '60'}
        </text>
      </svg>
    );
  }

  // Confirmed Fn-Lock B: Rounded "Fn" keycap with animated top-right lock badge when active
  if (name === 'fn-lock') {
    return (
      <svg
        width={size}
        height={size}
        viewBox="0 0 24 24"
        fill="none"
        stroke={color}
        strokeWidth={strokeWidth}
        strokeLinecap="round"
        strokeLinejoin="round"
        className={className}
        style={{ display: 'block', flexShrink: 0, overflow: 'visible' }}
        aria-hidden="true"
      >
        <rect x="2.5" y="5" width="19" height="14" rx="3.8" />
        <text
          x={active ? '10.6' : '12'}
          y="14.7"
          textAnchor="middle"
          fill={color}
          stroke="none"
          fontSize="8.6"
          fontWeight="700"
          fontFamily="Segoe UI, system-ui, sans-serif"
          style={{ transition: 'all 200ms ease' }}
        >
          Fn
        </text>
        <g
          style={{
            opacity: active ? 1 : 0,
            transform: active ? 'scale(1)' : 'scale(0.5)',
            transformOrigin: '18.5px 6.5px',
            transition: 'all 220ms cubic-bezier(0.22,1,0.36,1)',
          }}
        >
          <rect x="16" y="4.5" width="5.5" height="4.8" rx="1.2" fill={color} stroke="none" />
          <path d="M17.2 4.5V3.4a1.55 1.55 0 0 1 3.1 0v1.1" strokeWidth="1.4" />
        </g>
      </svg>
    );
  }

  let iconNode: IconNode;
  switch (name) {
    // 7 Sidebar Nav
    case 'home':
      iconNode = active ? Compass : Home; // Confirmed C
      break;
    case 'performance':
      iconNode = active ? Zap : Gauge; // Confirmed B
      break;
    case 'gpu':
    case 'gpu-chip':
      iconNode = active ? Gpu : Monitor; // Confirmed B
      break;
    case 'fan':
    case 'fan-blade':
      iconNode = active ? Wind : Fan; // Confirmed A
      break;
    case 'lighting':
      iconNode = active ? Sun : Lightbulb; // Confirmed keep
      break;
    case 'automation':
      iconNode = active ? Sparkles : Workflow; // Confirmed B
      break;
    case 'settings':
      iconNode = active ? Settings2 : Settings; // Confirmed A
      break;

    // 4 Mode Bar Modes (3-tier Turbo & 3-preset Custom)
    case 'mode-office':
      iconNode = active ? Coffee : Briefcase; // Confirmed C
      break;
    case 'mode-gaming':
      iconNode = active ? Swords : Joystick; // Confirmed C
      break;
    case 'mode-turbo':
      iconNode = active ? Rocket : Zap; // Confirmed B
      break;
    case 'mode-turbo-quiet':
      iconNode = active ? MoonStar : Zap; // Keep
      break;
    case 'mode-turbo-extreme':
      iconNode = active ? Rocket : Bolt; // Confirmed C
      break;
    case 'mode-custom':
      iconNode = active ? WandSparkles : Cog; // Confirmed C
      break;
    case 'mode-custom1':
      iconNode = active ? CUSTOM_1 : CUSTOM_IDLE;
      break;
    case 'mode-custom2':
      iconNode = active ? CUSTOM_2 : CUSTOM_IDLE;
      break;
    case 'mode-custom3':
      iconNode = active ? CUSTOM_3 : CUSTOM_IDLE;
      break;

    // 3 GPU MUX Modes
    case 'mux-hybrid':
      iconNode = active ? Combine : Waypoints; // Confirmed C
      break;
    case 'mux-discrete':
      iconNode = active ? MonitorUp : Monitor; // Confirmed A
      break;
    case 'mux-integrated':
      iconNode = active ? BatteryCharging : Leaf; // Confirmed A
      break;

    // 3 Automation Strategies
    case 'strategy-quiet':
      iconNode = active ? MoonStar : Moon; // Confirmed B
      break;
    case 'strategy-balanced':
      iconNode = active ? RefreshCw : Scale; // Confirmed A
      break;
    case 'strategy-response':
      iconNode = active ? Flame : TrendingUp; // Confirmed C
      break;

    // Quick Menu Tiles (osd, high-refresh, fn-lock handled above)
    case 'wifi':
      iconNode = active ? Wifi : WifiOff; // Confirmed A
      break;
    case 'bluetooth':
      iconNode = active ? BluetoothConnected : BluetoothOff; // Confirmed B
      break;
    case 'win-lock':
      iconNode = active ? ShieldCheck : LayoutGrid; // Keep
      break;
    case 'touchpad':
      iconNode = active ? Touchpad : TouchpadOff; // Confirmed A
      break;
    case 'lid-logo':
      iconNode = active ? SquareSparkles : SquareDot; // Confirmed A
      break;
    case 'strong-cooling':
      iconNode = active ? Snowflake : Fan; // Confirmed A
      break;
    case 'mic-mute':
      iconNode = active ? MicOff : Mic; // Confirmed A
      break;
    case 'keep-awake':
      iconNode = active ? Eye : EyeOff; // Confirmed A
      break;
    case 'auto-schedule':
      iconNode = active ? Radar : Orbit; // Confirmed C
      break;
    case 'kb-backlight':
      iconNode = active ? Keyboard : KeyboardOff; // Confirmed B
      break;

    // Hardware & Performance Tuning Rows
    case 'cpu':
      iconNode = active ? Microchip : Cpu; // Confirmed A
      break;
    case 'ram-stick':
      iconNode = active ? Server : MemoryStick; // Confirmed B
      break;
    case 'storage-drive':
      iconNode = active ? Save : HardDrive; // Confirmed A
      break;
    case 'perf-curve':
      iconNode = active ? Activity : LineChart; // Confirmed B
      break;
    case 'perf-clock':
      iconNode = active ? Gauge : BarChart3; // Confirmed B
      break;
    case 'perf-temp':
      iconNode = active ? ThermometerSun : Thermometer; // Confirmed A
      break;
    case 'perf-spl':
      iconNode = active ? PlugZap : Zap; // Confirmed A
      break;
    case 'perf-sppt':
      iconNode = active ? Flame : Gauge; // Confirmed C
      break;
  }

  return (
    <MorphIcon
      icon={iconNode}
      size={size}
      color={color}
      strokeWidth={strokeWidth}
      spring="snappy"
      reducedMotion="user"
      className={className}
      style={{ display: 'block', flexShrink: 0 }}
    />
  );
}
