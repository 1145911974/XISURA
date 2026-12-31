import type { IconNode } from 'morphicons/react';
import {
  Activity,
  Aperture,
  AudioLines,
  BarChart3,
  BatteryCharging,
  BatteryFull,
  BellOff,
  Bluetooth,
  BluetoothConnected,
  BluetoothOff,
  BluetoothSearching,
  Bolt,
  Briefcase,
  Cable,
  ChartArea,
  CircuitBoard,
  Clock,
  Coffee,
  Cog,
  Combine,
  Compass,
  Cpu,
  Crosshair,
  Database,
  Disc,
  Eclipse,
  Eye,
  EyeOff,
  Fan,
  Feather,
  Flame,
  FlameKindling,
  Gamepad,
  Gamepad2,
  Gauge,
  Gpu,
  Grid2x2,
  HardDrive,
  Home,
  House,
  HousePlug,
  Joystick,
  Keyboard,
  KeyboardOff,
  LampDesk,
  Laptop,
  LaptopMinimal,
  LaptopMinimalCheck,
  Layers,
  Layers2,
  LayoutDashboard,
  LayoutGrid,
  Leaf,
  Lightbulb,
  LineChart,
  Lock,
  MemoryStick,
  Mic,
  MicOff,
  MicVocal,
  Microchip,
  Monitor,
  MonitorCheck,
  MonitorOff,
  MonitorPlay,
  MonitorUp,
  Moon,
  MoonStar,
  MouseOff,
  MousePointerClick,
  Orbit,
  PictureInPicture2,
  PlugZap,
  Power,
  Radar,
  Rainbow,
  RefreshCw,
  Rocket,
  RotateCw,
  Save,
  Scale,
  Server,
  Settings,
  Settings2,
  ShieldCheck,
  Sliders,
  SlidersHorizontal,
  Snowflake,
  Sparkle,
  Sparkles,
  SquareCode,
  SquareDot,
  SquareSparkles,
  Sun,
  SunDim,
  SunMedium,
  Swords,
  Target,
  Thermometer,
  ThermometerSun,
  Timer,
  Tornado,
  Touchpad,
  TouchpadOff,
  TrendingUp,
  Trophy,
  Volume1,
  VolumeX,
  WandSparkles,
  Waves,
  Waypoints,
  Wifi,
  WifiHigh,
  WifiLow,
  WifiOff,
  Wind,
  Workflow,
  Wrench,
  Zap,
} from 'lucide';

export type VariantChoice = 'A' | 'B' | 'C';

export type IconGroupId = 'nav' | 'modes' | 'quick' | 'muxStrategy' | 'hardware';

export interface IconStyleOption {
  id: VariantChoice;
  name: string;
  pairLabel: string;
  note: string;
  offIcon: IconNode;
  onIcon: IconNode;
  special?:
    | 'high-refresh-a'
    | 'high-refresh-b'
    | 'high-refresh-c'
    | 'osd-a'
    | 'osd-b'
    | 'osd-c'
    | 'fn-a'
    | 'fn-b'
    | 'win-a'
    | 'win-b'
    | 'touchpad-b'
    | 'lid-wave-b'
    | 'lid-emblem-c'
    | 'auto-ring-a'
    | 'auto-badge-b';
}

export interface IconCatalogEntry {
  id: string;
  label: string;
  group: IconGroupId;
  currentNote: string;
  /** Pre-replacement baseline shown on the left side of Before/After comparisons */
  currentOff: IconNode;
  currentOn: IconNode;
  currentSpecial?: 'osd-current' | 'high-refresh-current';
  round5?: boolean;
  options: [IconStyleOption, IconStyleOption, IconStyleOption];
}

export const ICON_GROUPS: Array<{ id: IconGroupId; label: string; count: number }> = [
  { id: 'nav', label: '侧边栏导航', count: 7 },
  { id: 'modes', label: '性能模式', count: 6 },
  { id: 'quick', label: '快捷控制', count: 13 },
  { id: 'muxStrategy', label: '显卡与策略', count: 6 },
  { id: 'hardware', label: '硬件与调校', count: 8 },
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
  if (spark) segs.push(['path', { d: 'M19.5 2v3M18 3.5h3' }]);
  return segs;
}

const CUSTOM_IDLE = makeFaderNode(12, 12, 12);
const CUSTOM_ACTIVE = makeFaderNode(16.5, 8, 14.5, true);

const GPU_CARD_OFF: IconNode = [
  ['rect', { x: '2', y: '5.5', width: '20', height: '13', rx: '2.5' }],
  ['circle', { cx: '8.2', cy: '12', r: '3.2' }],
  ['circle', { cx: '15.8', cy: '12', r: '3.2' }],
  ['line', { x1: '5.5', y1: '18.5', x2: '5.5', y2: '20.5' }],
  ['line', { x1: '9.5', y1: '18.5', x2: '9.5', y2: '20.5' }],
];
const GPU_CARD_ON: IconNode = [
  ['rect', { x: '2', y: '5.5', width: '20', height: '13', rx: '2.5' }],
  ['circle', { cx: '8.2', cy: '12', r: '3.4' }],
  ['circle', { cx: '8.2', cy: '12', r: '1.1' }],
  ['circle', { cx: '15.8', cy: '12', r: '3.4' }],
  ['circle', { cx: '15.8', cy: '12', r: '1.1' }],
  ['path', { d: 'M5.5 18.5v2M9.5 18.5v2M14.5 18.5v2M18.5 18.5v2' }],
];

const TURBO_FAN_OFF: IconNode = [
  ['circle', { cx: '12', cy: '12', r: '9' }],
  ['circle', { cx: '12', cy: '12', r: '2' }],
  ['path', { d: 'M12 10c0-3.2 2.4-5.2 4.6-4.4' }],
  ['path', { d: 'M14 12c3.2 0 5.2 2.4 4.4 4.6' }],
  ['path', { d: 'M12 14c0 3.2-2.4 5.2-4.6 4.4' }],
  ['path', { d: 'M10 12c-3.2 0-5.2-2.4-4.4-4.6' }],
];
const TURBO_FAN_ON: IconNode = [
  ['circle', { cx: '12', cy: '12', r: '8.2' }],
  ['circle', { cx: '12', cy: '12', r: '2.2' }],
  ['path', { d: 'M12 9.8c0-3.4 2.8-5.4 5.2-4.2' }],
  ['path', { d: 'M14.2 12c3.4 0 5.4 2.8 4.2 5.2' }],
  ['path', { d: 'M12 14.2c0 3.4-2.8 5.4-5.2 4.2' }],
  ['path', { d: 'M9.8 12c-3.4 0-5.4-2.8-4.2-5.2' }],
  ['path', { d: 'M3 4.5h3M18 19.5h3M19.5 3v3M4.5 18v3' }],
];

const RAM_OFF: IconNode = [
  ['rect', { x: '2', y: '6.5', width: '20', height: '9.5', rx: '1.8' }],
  ['line', { x1: '6.5', y1: '9.5', x2: '6.5', y2: '13' }],
  ['line', { x1: '12', y1: '9.5', x2: '12', y2: '13' }],
  ['line', { x1: '17.5', y1: '9.5', x2: '17.5', y2: '13' }],
  ['line', { x1: '6', y1: '16', x2: '6', y2: '18.5' }],
  ['line', { x1: '10', y1: '16', x2: '10', y2: '18.5' }],
  ['line', { x1: '14', y1: '16', x2: '14', y2: '18.5' }],
  ['line', { x1: '18', y1: '16', x2: '18', y2: '18.5' }],
];
const RAM_ON: IconNode = [
  ['rect', { x: '2', y: '5.5', width: '20', height: '10.5', rx: '1.8' }],
  ['rect', { x: '5', y: '8.5', width: '3.2', height: '4.5', rx: '0.6' }],
  ['rect', { x: '10.4', y: '8.5', width: '3.2', height: '4.5', rx: '0.6' }],
  ['rect', { x: '15.8', y: '8.5', width: '3.2', height: '4.5', rx: '0.6' }],
  ['path', { d: 'M5.5 16v3M9.5 16v3M14.5 16v3M18.5 16v3' }],
];

// Round-5 bespoke optical prism refracting light beams
const PRISM_OFF: IconNode = [
  ['polygon', { points: '12,4 20,18.5 4,18.5' }],
  ['line', { x1: '2', y1: '13', x2: '7', y2: '13' }],
];
const PRISM_ON: IconNode = [
  ['polygon', { points: '11,4 18,18.5 4,18.5' }],
  ['line', { x1: '1.5', y1: '13', x2: '6.8', y2: '13' }],
  ['line', { x1: '15.5', y1: '10.5', x2: '21.5', y2: '7.5' }],
  ['line', { x1: '16.5', y1: '13.5', x2: '22', y2: '13.5' }],
  ['line', { x1: '17.2', y1: '16.5', x2: '21.5', y2: '19.5' }],
];

// Round-5 bespoke MUX dual-chip merge into display screen (mirrors GpuRouteDiagram!)
const MUX_MERGE_OFF: IconNode = [
  ['rect', { x: '2', y: '4.5', width: '6', height: '5.5', rx: '1.4' }],
  ['rect', { x: '2', y: '14', width: '6', height: '5.5', rx: '1.4' }],
  ['rect', { x: '15', y: '8', width: '7', height: '8', rx: '1.6' }],
  ['path', { d: 'M8 7.5c3.5 0 3.5 4.5 7 4.5' }],
];
const MUX_MERGE_ON: IconNode = [
  ['rect', { x: '2', y: '4.5', width: '6', height: '5.5', rx: '1.4' }],
  ['rect', { x: '2', y: '14', width: '6', height: '5.5', rx: '1.4' }],
  ['rect', { x: '15', y: '7.5', width: '7', height: '9', rx: '1.6' }],
  ['path', { d: 'M8 7.2c3.8 0 3.6 4.8 7 4.8' }],
  ['path', { d: 'M8 16.8c3.8 0 3.6-4.8 7-4.8' }],
  ['circle', { cx: '18.5', cy: '12', r: '1.2' }],
];

// Round-5 bespoke dual overlapping GPU chips with sync link
const MUX_DUAL_OFF: IconNode = [
  ['rect', { x: '2.5', y: '4', width: '11.5', height: '9.5', rx: '2' }],
  ['rect', { x: '10', y: '10.5', width: '11.5', height: '9.5', rx: '2' }],
];
const MUX_DUAL_ON: IconNode = [
  ['rect', { x: '2.5', y: '4', width: '11.5', height: '9.5', rx: '2' }],
  ['rect', { x: '10', y: '10.5', width: '11.5', height: '9.5', rx: '2' }],
  ['path', { d: 'M16.5 6.5h2.5v2.5' }],
  ['path', { d: 'M7.5 17.5H5V15' }],
  ['circle', { cx: '12', cy: '12', r: '1.3' }],
];

export const ICON_CATALOG: IconCatalogEntry[] = [
  // ── 1. 侧边栏导航 (7) ──
  {
    id: 'home',
    label: '主页',
    group: 'nav',
    currentNote: '原：House ↔ HousePlug · 已定 C',
    currentOff: House,
    currentOn: HousePlug,
    options: [
      { id: 'A', name: '小屋通电', pairLabel: 'House → HousePlug', note: '亲和直觉，选中态带电源插口', offIcon: House, onIcon: HousePlug },
      { id: 'B', name: '总览仪表盘', pairLabel: 'Grid2x2 → LayoutDashboard', note: '控制台工具感更强', offIcon: Grid2x2, onIcon: LayoutDashboard },
      { id: 'C', name: '罗盘导向', pairLabel: 'Home → Compass', note: '轻盈科技感变形', offIcon: Home, onIcon: Compass },
    ],
  },
  {
    id: 'performance',
    label: '性能',
    group: 'nav',
    currentNote: '原：Gauge ↔ Activity · 已定 B',
    currentOff: Gauge,
    currentOn: Activity,
    options: [
      { id: 'A', name: '仪表脉搏', pairLabel: 'Gauge → Activity', note: '表盘平滑变为波形', offIcon: Gauge, onIcon: Activity },
      { id: 'B', name: '瞬时跃升', pairLabel: 'Gauge → Zap', note: '速度与爆发力更直观', offIcon: Gauge, onIcon: Zap },
      { id: 'C', name: '面积曲线', pairLabel: 'LineChart → ChartArea', note: '偏监测分析语义', offIcon: LineChart, onIcon: ChartArea },
    ],
  },
  {
    id: 'gpu',
    label: '显卡',
    group: 'nav',
    currentNote: '原：Monitor ↔ Gpu · 已定 B',
    currentOff: Monitor,
    currentOn: Gpu,
    options: [
      { id: 'A', name: '双扇独显卡片', pairLabel: 'DualFanOff → DualFanOn', note: '双风扇+金手指，一眼认出显卡', offIcon: GPU_CARD_OFF, onIcon: GPU_CARD_ON },
      { id: 'B', name: '显屏转核心', pairLabel: 'Monitor → Gpu', note: '显示器变形为 GPU 核心', offIcon: Monitor, onIcon: Gpu },
      { id: 'C', name: '电路板直显', pairLabel: 'CircuitBoard → Gpu', note: '硬件线路切入显卡芯片', offIcon: CircuitBoard, onIcon: Gpu },
    ],
  },
  {
    id: 'fan',
    label: '风扇',
    group: 'nav',
    currentNote: '原：Fan ↔ Wind · 已定 A',
    currentOff: Fan,
    currentOn: Wind,
    options: [
      { id: 'A', name: '扇叶风流', pairLabel: 'Fan → Wind', note: '静态扇叶变气流', offIcon: Fan, onIcon: Wind },
      { id: 'B', name: '旋涡气流', pairLabel: 'Fan → Tornado', note: '强风散热更有张力', offIcon: Fan, onIcon: Tornado },
      { id: 'C', name: '双环导流', pairLabel: 'RotateCw → Waves', note: '极简流线风格', offIcon: RotateCw, onIcon: Waves },
    ],
  },
  {
    id: 'lighting',
    label: '灯光',
    group: 'nav',
    currentNote: '第 5 轮精修：原 Lightbulb ↔ Sun',
    currentOff: Lightbulb,
    currentOn: Sun,
    round5: true,
    options: [
      { id: 'A', name: '棱镜色散光束', pairLabel: 'Prism → PrismBeams', note: '三棱镜折射出三道光谱光束，高辨识度', offIcon: PRISM_OFF, onIcon: PRISM_ON },
      { id: 'B', name: '彩虹流光弧', pairLabel: 'Eclipse → Rainbow', note: '暗蚀展开为三道圆润流光弧', offIcon: Eclipse, onIcon: Rainbow },
      { id: 'C', name: '星芒微光', pairLabel: 'Sparkle → Sparkles', note: '单星芒点亮为群星璀璨灯效', offIcon: Sparkle, onIcon: Sparkles },
    ],
  },
  {
    id: 'automation',
    label: '自动',
    group: 'nav',
    currentNote: '原：Clock ↔ Sparkles · 已定 B',
    currentOff: Clock,
    currentOn: Sparkles,
    options: [
      { id: 'A', name: '定时智控', pairLabel: 'Clock → WandSparkles', note: '时钟化作智能调度魔法', offIcon: Clock, onIcon: WandSparkles },
      { id: 'B', name: '流程唤醒', pairLabel: 'Workflow → Sparkles', note: '自动规则引擎语义', offIcon: Workflow, onIcon: Sparkles },
      { id: 'C', name: '智脑激活', pairLabel: 'Workflow → Cpu', note: '自动化芯片接管语义', offIcon: Workflow, onIcon: Cpu },
    ],
  },
  {
    id: 'settings',
    label: '设置',
    group: 'nav',
    currentNote: '原：Settings ↔ SlidersHorizontal · 已定 A',
    currentOff: Settings,
    currentOn: SlidersHorizontal,
    options: [
      { id: 'A', name: '双轨精调', pairLabel: 'Settings → Settings2', note: '齿轮变形为精细调节', offIcon: Settings, onIcon: Settings2 },
      { id: 'B', name: '齿轮工具', pairLabel: 'Cog → Wrench', note: '维护工具感更明确', offIcon: Cog, onIcon: Wrench },
      { id: 'C', name: '滑轨切换', pairLabel: 'SlidersHorizontal → Sliders', note: '横纵调参简洁干练', offIcon: SlidersHorizontal, onIcon: Sliders },
    ],
  },

  // ── 2. 性能模式 (6) ──
  {
    id: 'mode-office',
    label: '办公模式',
    group: 'modes',
    currentNote: '原：Laptop ↔ LaptopMinimalCheck · 已定 C',
    currentOff: Laptop,
    currentOn: LaptopMinimalCheck,
    options: [
      { id: 'A', name: '笔电勾选', pairLabel: 'Laptop → LaptopMinimalCheck', note: '简洁干净', offIcon: Laptop, onIcon: LaptopMinimalCheck },
      { id: 'B', name: '轻量羽翼', pairLabel: 'LaptopMinimal → Feather', note: '突出安静与轻负载', offIcon: LaptopMinimal, onIcon: Feather },
      { id: 'C', name: '商务咖啡', pairLabel: 'Briefcase → Coffee', note: '办公氛围鲜明', offIcon: Briefcase, onIcon: Coffee },
    ],
  },
  {
    id: 'mode-gaming',
    label: '游戏模式',
    group: 'modes',
    currentNote: '原：Gamepad ↔ Gamepad2 · 已定 C',
    currentOff: Gamepad,
    currentOn: Gamepad2,
    options: [
      { id: 'A', name: '手柄进化', pairLabel: 'Gamepad → Gamepad2', note: '稳重经典', offIcon: Gamepad, onIcon: Gamepad2 },
      { id: 'B', name: '竞技准星', pairLabel: 'Target → Crosshair', note: 'FPS 电竞锋利感', offIcon: Target, onIcon: Crosshair },
      { id: 'C', name: '荣耀双刃', pairLabel: 'Joystick → Swords', note: '战斗张力最强', offIcon: Joystick, onIcon: Swords },
    ],
  },
  {
    id: 'mode-turbo',
    label: '默认狂飙',
    group: 'modes',
    currentNote: '原：Zap 静态 · 已定 B',
    currentOff: Zap,
    currentOn: Zap,
    options: [
      { id: 'A', name: '闪电蓄力', pairLabel: 'Zap → Bolt', note: '简洁有力', offIcon: Zap, onIcon: Bolt },
      { id: 'B', name: '火箭升空', pairLabel: 'Zap → Rocket', note: '释放感最强', offIcon: Zap, onIcon: Rocket },
      { id: 'C', name: '烈焰爆发', pairLabel: 'FlameKindling → Flame', note: '直观体现满血高能', offIcon: FlameKindling, onIcon: Flame },
    ],
  },
  {
    id: 'mode-turbo-quiet',
    label: '静音狂飙',
    group: 'modes',
    currentNote: '已标记：保持原 Zap ↔ MoonStar',
    currentOff: Zap,
    currentOn: MoonStar,
    options: [
      { id: 'A', name: '静夜蓄电', pairLabel: 'Moon → Zap', note: '低噪切入高能爆发', offIcon: Moon, onIcon: Zap },
      { id: 'B', name: '轻羽烈焰', pairLabel: 'Feather → Flame', note: '轻盈低噪仍保火力', offIcon: Feather, onIcon: Flame },
      { id: 'C', name: '静音雷霆', pairLabel: 'VolumeX → Bolt', note: '直观融合静音+狂飙', offIcon: VolumeX, onIcon: Bolt },
    ],
  },
  {
    id: 'mode-turbo-extreme',
    label: '极限狂飙',
    group: 'modes',
    currentNote: '原：Zap ↔ Flame · 已定 C',
    currentOff: Zap,
    currentOn: Flame,
    options: [
      { id: 'A', name: '烈焰满载', pairLabel: 'Zap → Flame', note: '炽烈辨识度高', offIcon: Zap, onIcon: Flame },
      { id: 'B', name: '巅峰奖杯', pairLabel: 'Flame → Trophy', note: '突出极限成绩', offIcon: Flame, onIcon: Trophy },
      { id: 'C', name: '极速推进', pairLabel: 'Bolt → Rocket', note: '动感跃迁最强', offIcon: Bolt, onIcon: Rocket },
    ],
  },
  {
    id: 'mode-custom',
    label: '自定义模式',
    group: 'modes',
    currentNote: '原：三滑轨定制 · 已定 C',
    currentOff: CUSTOM_IDLE,
    currentOn: CUSTOM_ACTIVE,
    options: [
      { id: 'A', name: '三轨调音', pairLabel: 'FaderIdle → FaderActive', note: '旋钮位移直观可控', offIcon: CUSTOM_IDLE, onIcon: CUSTOM_ACTIVE },
      { id: 'B', name: '双排控制', pairLabel: 'Sliders → SlidersHorizontal', note: '官方极简滑轨', offIcon: Sliders, onIcon: SlidersHorizontal },
      { id: 'C', name: '星芒魔杖', pairLabel: 'Cog → WandSparkles', note: '强调自由创作', offIcon: Cog, onIcon: WandSparkles },
    ],
  },

  // ── 3. 快捷控制菜单 (13) ──
  {
    id: 'wifi',
    label: 'Wi-Fi',
    group: 'quick',
    currentNote: '原：WifiOff ↔ Wifi · 已定 A',
    currentOff: WifiOff,
    currentOn: Wifi,
    options: [
      { id: 'A', name: '无线开关', pairLabel: 'WifiOff → Wifi', note: '断开与满格清晰切换', offIcon: WifiOff, onIcon: Wifi },
      { id: 'B', name: '弱到强波', pairLabel: 'WifiLow → Wifi', note: '无斜线，圆润波纹扩散', offIcon: WifiLow, onIcon: Wifi },
      { id: 'C', name: '信号满格', pairLabel: 'WifiLow → WifiHigh', note: '由弱波纹满格点亮，关闭态清晰', offIcon: WifiLow, onIcon: WifiHigh },
    ],
  },
  {
    id: 'bluetooth',
    label: '蓝牙',
    group: 'quick',
    currentNote: '原：BluetoothOff ↔ BluetoothConnected · 已定 B',
    currentOff: BluetoothOff,
    currentOn: BluetoothConnected,
    options: [
      { id: 'A', name: '标准开关', pairLabel: 'BluetoothOff → Bluetooth', note: '最简洁通用', offIcon: BluetoothOff, onIcon: Bluetooth },
      { id: 'B', name: '连接脉冲', pairLabel: 'BluetoothOff → BluetoothConnected', note: '两侧点亮表示已连设备', offIcon: BluetoothOff, onIcon: BluetoothConnected },
      { id: 'C', name: '雷达配对', pairLabel: 'Bluetooth → BluetoothSearching', note: '开启即发射配对波纹', offIcon: Bluetooth, onIcon: BluetoothSearching },
    ],
  },
  {
    id: 'fn-lock',
    label: 'Fn 锁定',
    group: 'quick',
    currentNote: '原：Keyboard ↔ Lock · 已定 B',
    currentOff: Keyboard,
    currentOn: Lock,
    options: [
      { id: 'A', name: 'Fn 圆角键帽', pairLabel: 'Fn 虚线 → Fn 实框', note: '直接显示 Fn 字样，一眼即懂', offIcon: Keyboard, onIcon: Lock, special: 'fn-a' },
      { id: 'B', name: 'Fn 键帽锁标', pairLabel: 'Fn 键 → Fn + 角锁', note: '右上角锁标随启用浮现', offIcon: Keyboard, onIcon: Lock, special: 'fn-b' },
      { id: 'C', name: '键盘上锁', pairLabel: 'Keyboard → Lock', note: '经典形态变形对照', offIcon: Keyboard, onIcon: Lock },
    ],
  },
  {
    id: 'win-lock',
    label: 'Win 锁定',
    group: 'quick',
    currentNote: '已标记：保持原 LayoutGrid ↔ ShieldCheck',
    currentOff: LayoutGrid,
    currentOn: ShieldCheck,
    options: [
      { id: 'A', name: 'Win 四格锁环', pairLabel: 'Win 亮 → Win 锁框', note: '四格田字窗清晰可辨', offIcon: LayoutGrid, onIcon: Lock, special: 'win-a' },
      { id: 'B', name: 'Win 防误触锁', pairLabel: 'Win → Win + 微锁', note: '启用态右上角加防误触锁', offIcon: LayoutGrid, onIcon: Lock, special: 'win-b' },
      { id: 'C', name: '四格变挂锁', pairLabel: 'LayoutGrid → Lock', note: '简洁直白变形', offIcon: LayoutGrid, onIcon: Lock },
    ],
  },
  {
    id: 'touchpad',
    label: '触控板',
    group: 'quick',
    currentNote: '原：TouchpadOff ↔ Touchpad · 已定 A',
    currentOff: TouchpadOff,
    currentOn: Touchpad,
    options: [
      { id: 'A', name: '标准触控板', pairLabel: 'TouchpadOff → Touchpad', note: '官方标准辨识度高', offIcon: TouchpadOff, onIcon: Touchpad },
      { id: 'B', name: '触控板波纹', pairLabel: '双键禁用 → 触控波纹', note: '带真实底部双键与点按反馈', offIcon: TouchpadOff, onIcon: Touchpad, special: 'touchpad-b' },
      { id: 'C', name: '禁用转点击', pairLabel: 'MouseOff → MousePointerClick', note: '强调交互启用感', offIcon: MouseOff, onIcon: MousePointerClick },
    ],
  },
  {
    id: 'lid-logo',
    label: 'A 面标志',
    group: 'quick',
    currentNote: '原：SquareDot ↔ SquareSparkles · 已定 A',
    currentOff: SquareDot,
    currentOn: SquareSparkles,
    options: [
      { id: 'A', name: '机盖星芒', pairLabel: 'SquareDot → SquareSparkles', note: '极简发光面板', offIcon: SquareDot, onIcon: SquareSparkles },
      { id: 'B', name: '蛟龙波浪背板灯', pairLabel: '波浪暗线 → 波浪辉光', note: '直接简化软件 Logo 波浪线条', offIcon: SquareDot, onIcon: SquareSparkles, special: 'lid-wave-b' },
      { id: 'C', name: 'A 面发光菱标', pairLabel: '暗菱形 → 辐射光菱', note: '机盖中心菱形徽章放射光', offIcon: SquareDot, onIcon: SquareSparkles, special: 'lid-emblem-c' },
    ],
  },
  {
    id: 'strong-cooling',
    label: '强冷散热',
    group: 'quick',
    currentNote: '原：Fan ↔ Snowflake · 已定 A',
    currentOff: Fan,
    currentOn: Snowflake,
    options: [
      { id: 'A', name: '风扇冰晶', pairLabel: 'Fan → Snowflake', note: '极速制冷联想强', offIcon: Fan, onIcon: Snowflake },
      { id: 'B', name: '飓风气旋', pairLabel: 'Fan → Tornado', note: '大风量感十足', offIcon: Fan, onIcon: Tornado },
      { id: 'C', name: '强风涡轮', pairLabel: 'TurboFanOff → TurboFanOn', note: '定制圆润扇叶+四角风纹', offIcon: TURBO_FAN_OFF, onIcon: TURBO_FAN_ON },
    ],
  },
  {
    id: 'mic-mute',
    label: '麦克风静音',
    group: 'quick',
    currentNote: '原：Mic ↔ MicOff · 已定 A',
    currentOff: Mic,
    currentOn: MicOff,
    options: [
      { id: 'A', name: '竖直静音', pairLabel: 'Mic → MicOff', note: '严格居中对称不歪斜', offIcon: Mic, onIcon: MicOff },
      { id: 'B', name: '人声切断', pairLabel: 'MicVocal → MicOff', note: '收音网纹更精致', offIcon: MicVocal, onIcon: MicOff },
      { id: 'C', name: '麦克风声波', pairLabel: 'Mic → AudioLines', note: '突出收音活跃波形', offIcon: Mic, onIcon: AudioLines },
    ],
  },
  {
    id: 'keep-awake',
    label: '防休眠',
    group: 'quick',
    currentNote: '原：Moon ↔ Sun · 已定 A',
    currentOff: Moon,
    currentOn: Sun,
    options: [
      { id: 'A', name: '保持睁眼', pairLabel: 'EyeOff → Eye', note: '直观体现“常亮不睡”', offIcon: EyeOff, onIcon: Eye },
      { id: 'B', name: '息屏常亮', pairLabel: 'MonitorOff → Sun', note: '从黑屏唤醒至阳光常亮', offIcon: MonitorOff, onIcon: Sun },
      { id: 'C', name: '夜眠昼醒', pairLabel: 'Moon → SunMedium', note: '柔和昼夜语义', offIcon: Moon, onIcon: SunMedium },
    ],
  },
  {
    id: 'osd',
    label: 'OSD 提示',
    group: 'quick',
    currentNote: '原：MonitorOff ↔ MonitorCheck · 已定 B',
    currentOff: MonitorOff,
    currentOn: MonitorCheck,
    currentSpecial: 'osd-current',
    options: [
      { id: 'A', name: '屏幕开关', pairLabel: 'MonitorOff → MonitorCheck', note: '干净利落', offIcon: MonitorOff, onIcon: MonitorCheck, special: 'osd-a' },
      { id: 'B', name: '屏内 OSD 徽章', pairLabel: 'OSD 关 → OSD 开', note: '直接显示屏幕内 OSD 字样', offIcon: MonitorOff, onIcon: MonitorCheck, special: 'osd-b' },
      { id: 'C', name: '浮层通知', pairLabel: 'BellOff → PictureInPicture2', note: '突出桌面悬浮层语义', offIcon: BellOff, onIcon: PictureInPicture2, special: 'osd-c' },
    ],
  },
  {
    id: 'high-refresh',
    label: '高刷切换',
    group: 'quick',
    currentNote: '原：60 ↔ 240 方框徽章 · 已定 C',
    currentOff: Monitor,
    currentOn: Monitor,
    currentSpecial: 'high-refresh-current',
    options: [
      { id: 'A', name: '圆角数显', pairLabel: '60 → 240', note: '清晰直读刷新率', offIcon: Monitor, onIcon: Monitor, special: 'high-refresh-a' },
      { id: 'B', name: '药丸胶囊', pairLabel: '60Hz → 240Hz', note: '紧凑双倍流畅感', offIcon: Monitor, onIcon: Monitor, special: 'high-refresh-b' },
      { id: 'C', name: '极简角标', pairLabel: '60° → 240°', note: '外环动效强调提速', offIcon: Monitor, onIcon: Monitor, special: 'high-refresh-c' },
    ],
  },
  {
    id: 'auto-schedule',
    label: '自动调度',
    group: 'quick',
    currentNote: '第 5 轮精修：原 Clock ↔ Sparkles',
    currentOff: Clock,
    currentOn: Sparkles,
    round5: true,
    options: [
      { id: 'A', name: '圆环 AUTO 徽章', pairLabel: 'AUTO 虚环 → 实环流光', note: '与已选 60/240 圆环同系，直读即懂', offIcon: Clock, onIcon: Sparkles, special: 'auto-ring-a' },
      { id: 'B', name: '键帽 A 循环', pairLabel: 'A 键帽 → A + 环绕弧', note: '与已选 Fn 键帽同系，紧凑辨识度高', offIcon: Clock, onIcon: Sparkles, special: 'auto-badge-b' },
      { id: 'C', name: '轨道雷达巡航', pairLabel: 'Orbit → Radar', note: '自动侦测负载并智能切换语义', offIcon: Orbit, onIcon: Radar },
    ],
  },
  {
    id: 'kb-backlight',
    label: '键盘背光',
    group: 'quick',
    currentNote: '原：Keyboard ↔ SunMedium · 已定 B',
    currentOff: Keyboard,
    currentOn: SunMedium,
    options: [
      { id: 'A', name: '键盘发光', pairLabel: 'Keyboard → SunMedium', note: '切换对比明显', offIcon: Keyboard, onIcon: SunMedium },
      { id: 'B', name: '按键开关', pairLabel: 'KeyboardOff → Keyboard', note: '最直观的开/关', offIcon: KeyboardOff, onIcon: Keyboard },
      { id: 'C', name: '柔光台灯', pairLabel: 'SunDim → LampDesk', note: '柔和光效氛围', offIcon: SunDim, onIcon: LampDesk },
    ],
  },

  // ── 4. 显卡与自动策略 (6) ──
  {
    id: 'mux-hybrid',
    label: '混合输出',
    group: 'muxStrategy',
    currentNote: '第 5 轮精修：原 Layers ↔ Layers2',
    currentOff: Layers,
    currentOn: Layers2,
    round5: true,
    options: [
      { id: 'A', name: '双路合流进屏', pairLabel: 'MuxMergeOff → MuxMergeOn', note: '与显卡页信号拓扑图 1:1 同源呼应', offIcon: MUX_MERGE_OFF, onIcon: MUX_MERGE_ON },
      { id: 'B', name: '双显协同芯片', pairLabel: 'DualGpuOff → DualGpuOn', note: '双显卡芯片重叠并亮起协同互联', offIcon: MUX_DUAL_OFF, onIcon: MUX_DUAL_ON },
      { id: 'C', name: '节点智能汇流', pairLabel: 'Waypoints → Combine', note: '极简路径汇合语义', offIcon: Waypoints, onIcon: Combine },
    ],
  },
  {
    id: 'mux-discrete',
    label: '独显直连',
    group: 'muxStrategy',
    currentNote: '原：Monitor ↔ MonitorUp · 已定 A',
    currentOff: Monitor,
    currentOn: MonitorUp,
    options: [
      { id: 'A', name: '直连屏幕', pairLabel: 'Monitor → MonitorUp', note: '输出直通屏幕', offIcon: Monitor, onIcon: MonitorUp },
      { id: 'B', name: '独显出屏', pairLabel: 'Gpu → MonitorPlay', note: '芯片直接驱动高帧画面', offIcon: Gpu, onIcon: MonitorPlay },
      { id: 'C', name: '线缆直通', pairLabel: 'Cable → MonitorUp', note: '零中转硬件直连语义', offIcon: Cable, onIcon: MonitorUp },
    ],
  },
  {
    id: 'mux-integrated',
    label: '核显模式',
    group: 'muxStrategy',
    currentNote: '原：Leaf ↔ BatteryCharging · 已定 A',
    currentOff: Leaf,
    currentOn: BatteryCharging,
    options: [
      { id: 'A', name: '节能续航', pairLabel: 'Leaf → BatteryCharging', note: '突出环保省电', offIcon: Leaf, onIcon: BatteryCharging },
      { id: 'B', name: '满电常青', pairLabel: 'BatteryFull → Leaf', note: '续航指示更强', offIcon: BatteryFull, onIcon: Leaf },
      { id: 'C', name: '低耗轻芯', pairLabel: 'Microchip → Power', note: '简洁硬件语义', offIcon: Microchip, onIcon: Power },
    ],
  },
  {
    id: 'strategy-quiet',
    label: '安静优先',
    group: 'muxStrategy',
    currentNote: '原：Moon ↔ MoonStar · 已定 B',
    currentOff: Moon,
    currentOn: MoonStar,
    options: [
      { id: 'A', name: '低音转静音', pairLabel: 'Volume1 → VolumeX', note: '最直观降噪表达', offIcon: Volume1, onIcon: VolumeX },
      { id: 'B', name: '静谧星月', pairLabel: 'Moon → MoonStar', note: '夜间安静办公质感', offIcon: Moon, onIcon: MoonStar },
      { id: 'C', name: '微风柔羽', pairLabel: 'Wind → Feather', note: '低风噪柔顺散热', offIcon: Wind, onIcon: Feather },
    ],
  },
  {
    id: 'strategy-balanced',
    label: '均衡自适应',
    group: 'muxStrategy',
    currentNote: '原：Scale ↔ RefreshCw · 已定 A',
    currentOff: Scale,
    currentOn: RefreshCw,
    options: [
      { id: 'A', name: '天平循环', pairLabel: 'Scale → RefreshCw', note: '均衡与自动兼具', offIcon: Scale, onIcon: RefreshCw },
      { id: 'B', name: '光圈聚焦', pairLabel: 'Compass → Aperture', note: '精密平衡感', offIcon: Compass, onIcon: Aperture },
      { id: 'C', name: '双轨协调', pairLabel: 'Workflow → SlidersHorizontal', note: '强调调度逻辑', offIcon: Workflow, onIcon: SlidersHorizontal },
    ],
  },
  {
    id: 'strategy-response',
    label: '响应优先',
    group: 'muxStrategy',
    currentNote: '原：Zap ↔ Rocket · 已定 C',
    currentOff: Zap,
    currentOn: Rocket,
    options: [
      { id: 'A', name: '闪电火箭', pairLabel: 'Zap → Rocket', note: '瞬间起飞感', offIcon: Zap, onIcon: Rocket },
      { id: 'B', name: '极速指针', pairLabel: 'Gauge → Bolt', note: '响应迅捷', offIcon: Gauge, onIcon: Bolt },
      { id: 'C', name: '高能跃迁', pairLabel: 'TrendingUp → Flame', note: '积极拉升语义', offIcon: TrendingUp, onIcon: Flame },
    ],
  },

  // ── 5. 硬件与性能调校 (8) ──
  {
    id: 'cpu',
    label: '处理器 CPU',
    group: 'hardware',
    currentNote: '原：Cpu 静态 · 已定 A',
    currentOff: Cpu,
    currentOn: Cpu,
    options: [
      { id: 'A', name: '标准芯片', pairLabel: 'Cpu → Microchip', note: '清晰经典', offIcon: Cpu, onIcon: Microchip },
      { id: 'B', name: '主板架构', pairLabel: 'Cpu → CircuitBoard', note: '科技感更强', offIcon: Cpu, onIcon: CircuitBoard },
      { id: 'C', name: '算力核心', pairLabel: 'SquareCode → Cpu', note: '极客硬核风格', offIcon: SquareCode, onIcon: Cpu },
    ],
  },
  {
    id: 'ram-stick',
    label: '内存 RAM',
    group: 'hardware',
    currentNote: '原：MemoryStick 静态 · 已定 B',
    currentOff: MemoryStick,
    currentOn: MemoryStick,
    options: [
      { id: 'A', name: '双通道内存条', pairLabel: 'DimmOff → DimmOn', note: '三颗颗粒+金手指，极高辨识度', offIcon: RAM_OFF, onIcon: RAM_ON },
      { id: 'B', name: '内存转阵列', pairLabel: 'MemoryStick → Server', note: '强调大容量吞吐', offIcon: MemoryStick, onIcon: Server },
      { id: 'C', name: '内存直连芯', pairLabel: 'MemoryStick → Cpu', note: '强调低延迟直通', offIcon: MemoryStick, onIcon: Cpu },
    ],
  },
  {
    id: 'storage-drive',
    label: '存储硬盘',
    group: 'hardware',
    currentNote: '原：HardDrive 静态 · 已定 A',
    currentOff: HardDrive,
    currentOn: HardDrive,
    options: [
      { id: 'A', name: '硬盘盒', pairLabel: 'HardDrive → Save', note: '直观可靠', offIcon: HardDrive, onIcon: Save },
      { id: 'B', name: '光盘存储', pairLabel: 'Disc → HardDrive', note: '经典媒介感', offIcon: Disc, onIcon: HardDrive },
      { id: 'C', name: '数据仓库', pairLabel: 'Database → Server', note: '强调大容量', offIcon: Database, onIcon: Server },
    ],
  },
  {
    id: 'perf-curve',
    label: '曲线优化',
    group: 'hardware',
    currentNote: '原：TrendingUp 静态 · 已定 B',
    currentOff: TrendingUp,
    currentOn: TrendingUp,
    options: [
      { id: 'A', name: '趋势折线', pairLabel: 'TrendingUp → ChartArea', note: '简洁明了', offIcon: TrendingUp, onIcon: ChartArea },
      { id: 'B', name: '动态波形', pairLabel: 'LineChart → Activity', note: '实时压测感', offIcon: LineChart, onIcon: Activity },
      { id: 'C', name: '微调参数', pairLabel: 'Sliders → TrendingUp', note: '突出可调特性', offIcon: Sliders, onIcon: TrendingUp },
    ],
  },
  {
    id: 'perf-clock',
    label: '频率上限',
    group: 'hardware',
    currentNote: '原：Gauge 静态 · 已定 B',
    currentOff: Gauge,
    currentOn: Gauge,
    options: [
      { id: 'A', name: '速度表盘', pairLabel: 'Gauge → Timer', note: '经典频率语义', offIcon: Gauge, onIcon: Timer },
      { id: 'B', name: '频率柱图', pairLabel: 'BarChart3 → Gauge', note: '强调主频档位', offIcon: BarChart3, onIcon: Gauge },
      { id: 'C', name: '睿频加速', pairLabel: 'Clock → Rocket', note: '速度跃迁感', offIcon: Clock, onIcon: Rocket },
    ],
  },
  {
    id: 'perf-temp',
    label: '温度墙',
    group: 'hardware',
    currentNote: '原：Thermometer 静态 · 已定 A',
    currentOff: Thermometer,
    currentOn: Thermometer,
    options: [
      { id: 'A', name: '温度计', pairLabel: 'Thermometer → ThermometerSun', note: '升温变化直观', offIcon: Thermometer, onIcon: ThermometerSun },
      { id: 'B', name: '热限警戒', pairLabel: 'Thermometer → Flame', note: '强调上限阈值', offIcon: Thermometer, onIcon: Flame },
      { id: 'C', name: '冷暖平衡', pairLabel: 'Snowflake → ThermometerSun', note: '散热控制对比强', offIcon: Snowflake, onIcon: ThermometerSun },
    ],
  },
  {
    id: 'perf-spl',
    label: '持续功耗',
    group: 'hardware',
    currentNote: '原：Zap 静态 · 已定 A',
    currentOff: Zap,
    currentOn: Zap,
    options: [
      { id: 'A', name: '稳定电流', pairLabel: 'Zap → PlugZap', note: '代表长时稳态供电', offIcon: Zap, onIcon: PlugZap },
      { id: 'B', name: '稳压续航', pairLabel: 'BatteryCharging → Zap', note: '强调持续输出', offIcon: BatteryCharging, onIcon: Zap },
      { id: 'C', name: '恒流波纹', pairLabel: 'Waves → Bolt', note: '柔和连续功耗感', offIcon: Waves, onIcon: Bolt },
    ],
  },
  {
    id: 'perf-sppt',
    label: '短时功耗',
    group: 'hardware',
    currentNote: '原：Flame 静态 · 已定 C',
    currentOff: Flame,
    currentOn: Flame,
    options: [
      { id: 'A', name: '瞬时烈焰', pairLabel: 'FlameKindling → Flame', note: '火苗瞬间燃起', offIcon: FlameKindling, onIcon: Flame },
      { id: 'B', name: '闪电助推', pairLabel: 'Zap → Rocket', note: '清晰区别于持续功耗 SPL', offIcon: Zap, onIcon: Rocket },
      { id: 'C', name: '仪表冲红', pairLabel: 'Gauge → Flame', note: '短时冲刺拉满感', offIcon: Gauge, onIcon: Flame },
    ],
  },
];
