import { MorphIcon, type IconNode } from 'morphicons/react';
import {
  Activity,
  BatteryCharging,
  BluetoothConnected,
  BluetoothOff,
  Clock,
  Cpu,
  Fan,
  Flame,
  Gamepad,
  Gamepad2,
  Gauge,
  Gpu,
  HardDrive,
  House,
  HousePlug,
  Keyboard,
  Laptop,
  LaptopMinimalCheck,
  Layers,
  Layers2,
  LayoutGrid,
  Leaf,
  Lightbulb,
  Lock,
  MemoryStick,
  Mic,
  MicOff,
  Monitor,
  MonitorCheck,
  MonitorOff,
  MonitorUp,
  Moon,
  MoonStar,
  RefreshCw,
  Rocket,
  Scale,
  Settings,
  ShieldCheck,
  SlidersHorizontal,
  Snowflake,
  Sparkles,
  Sun,
  SunMedium,
  Thermometer,
  Touchpad,
  TouchpadOff,
  TrendingUp,
  Wifi,
  WifiOff,
  Wind,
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
  className?: string;
}

/* ── Custom Lucide-spec IconNode definitions (24×24 rounded-linear stroke) ── */

const XISURA_LOGO_IDLE: IconNode = [
  [
    'path',
    {
      d: 'M12 3 19.5 7.3v9.4L12 21l-7.5-4.3V7.3Z',
    },
  ],
  [
    'path',
    {
      d: 'M4.8 12.2c2.2 1.2 4-3.2 6.6-3.2s3.8 5.8 6.4 5.8c1.1 0 1.9-1.1 2.4-2.1',
    },
  ],
];

const XISURA_LOGO_ACTIVE: IconNode = [
  [
    'path',
    {
      d: 'M12 2.2 20.5 7v10L12 21.8 3.5 17V7Z',
    },
  ],
  [
    'path',
    {
      d: 'M3.8 12c2.4 1.8 4.4-4 7.2-4s4.2 7 7.1 7c1.2 0 2.1-1.3 2.8-2.6',
    },
  ],
];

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
 * Pure-White Studio Rounded-Linear Kinetic Icon System
 * Powered by official `morphicons` (Procrustes polar spring morphing) + `lucide` IconNodes.
 * - Zero theme-color tinting (100% pure crisp white hierarchy).
 * - Universal spring-physics transitions between distinct inactive/active icon silhouettes.
 * - `brightDefault` keeps unhovered mode-bar icons bright white (#FFFFFF).
 */
export function KineticIcon({
  name,
  size = 24,
  active = false,
  brightDefault = false,
  className,
}: KineticIconProps) {
  const color = active || brightDefault ? '#FFFFFF' : 'rgba(255, 255, 255, 0.78)';
  const strokeWidth = active ? 2.0 : 1.78;

  // Special OSD display overlay preserving instant "OSD" readability while morphing Monitor <-> MonitorOff
  if (name === 'osd') {
    return (
      <span
        className={className}
        style={{ position: 'relative', width: size, height: size, display: 'inline-grid', placeItems: 'center', flexShrink: 0 }}
        aria-hidden="true"
      >
        <MorphIcon
          icon={active ? MonitorCheck : MonitorOff}
          size={size}
          color={color}
          strokeWidth={strokeWidth}
          spring="snappy"
          reducedMotion="user"
        />
      </span>
    );
  }

  // Special 60 <-> 240 refresh-rate badge preserving exact Hz clarity inside Lucide rounded bezel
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
        <rect x="2.5" y="4" width="19" height="16" rx="3.5" fill={active ? 'rgba(255,255,255,0.14)' : 'none'} />
        <text
          x="12"
          y={active ? '14.3' : '14.7'}
          textAnchor="middle"
          fill={color}
          stroke="none"
          fontSize={active ? '7.3' : '8.4'}
          fontWeight="700"
          fontFamily="Segoe UI, system-ui, sans-serif"
          style={{ transition: 'font-size 0.2s ease, opacity 0.2s ease' }}
        >
          {active ? '240' : '60'}
        </text>
      </svg>
    );
  }

  let iconNode: IconNode;
  switch (name) {
    // 7 Sidebar Nav
    case 'home':
      iconNode = active ? HousePlug : House;
      break;
    case 'performance':
      iconNode = active ? Activity : Gauge;
      break;
    case 'gpu':
    case 'gpu-chip':
      iconNode = active ? Gpu : Monitor;
      break;
    case 'fan':
    case 'fan-blade':
      iconNode = active ? Wind : Fan;
      break;
    case 'lighting':
      iconNode = active ? Sun : Lightbulb;
      break;
    case 'automation':
    case 'auto-schedule':
      iconNode = active ? Sparkles : Clock;
      break;
    case 'settings':
      iconNode = active ? SlidersHorizontal : Settings;
      break;

    // 4 Mode Bar Modes (with 3-tier Turbo & 3-preset Custom spring morphs)
    case 'mode-office':
      iconNode = active ? LaptopMinimalCheck : Laptop;
      break;
    case 'mode-gaming':
      iconNode = active ? Gamepad2 : Gamepad;
      break;
    case 'mode-turbo':
      iconNode = Zap;
      break;
    case 'mode-turbo-quiet':
      iconNode = active ? MoonStar : Zap;
      break;
    case 'mode-turbo-extreme':
      iconNode = active ? Flame : Zap;
      break;
    case 'mode-custom':
      iconNode = CUSTOM_IDLE;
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
      iconNode = active ? Layers2 : Layers;
      break;
    case 'mux-discrete':
      iconNode = active ? MonitorUp : Monitor;
      break;
    case 'mux-integrated':
      iconNode = active ? BatteryCharging : Leaf;
      break;

    // 3 Automation Strategies
    case 'strategy-quiet':
      iconNode = active ? MoonStar : Moon;
      break;
    case 'strategy-balanced':
      iconNode = active ? RefreshCw : Scale;
      break;
    case 'strategy-response':
      iconNode = active ? Rocket : Zap;
      break;

    // 13 Quick Menu Tiles (minus osd & high-refresh handled above)
    case 'wifi':
      iconNode = active ? Wifi : WifiOff;
      break;
    case 'bluetooth':
      iconNode = active ? BluetoothConnected : BluetoothOff;
      break;
    case 'fn-lock':
      iconNode = active ? Lock : Keyboard;
      break;
    case 'win-lock':
      iconNode = active ? ShieldCheck : LayoutGrid;
      break;
    case 'touchpad':
      iconNode = active ? Touchpad : TouchpadOff;
      break;
    case 'lid-logo':
      iconNode = active ? XISURA_LOGO_ACTIVE : XISURA_LOGO_IDLE;
      break;
    case 'strong-cooling':
      iconNode = active ? Snowflake : Fan;
      break;
    case 'mic-mute':
      iconNode = active ? MicOff : Mic;
      break;
    case 'keep-awake':
      iconNode = active ? Sun : Moon;
      break;
    case 'kb-backlight':
      iconNode = active ? SunMedium : Keyboard;
      break;

    // Hardware & Performance Tuning Rows
    case 'cpu':
      iconNode = Cpu;
      break;
    case 'ram-stick':
      iconNode = MemoryStick;
      break;
    case 'storage-drive':
      iconNode = HardDrive;
      break;
    case 'perf-curve':
      iconNode = TrendingUp;
      break;
    case 'perf-clock':
      iconNode = Gauge;
      break;
    case 'perf-temp':
      iconNode = Thermometer;
      break;
    case 'perf-spl':
      iconNode = Zap;
      break;
    case 'perf-sppt':
      iconNode = Flame;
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
