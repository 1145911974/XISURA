import type { IconNode } from 'morphicons/react';
import {
  Activity,
  Aperture,
  AppWindow,
  AudioLines,
  BarChart3,
  BatteryCharging,
  BatteryFull,
  Bell,
  BellOff,
  Bluetooth,
  BluetoothConnected,
  BluetoothOff,
  BluetoothSearching,
  Bolt,
  Bot,
  BrainCircuit,
  Briefcase,
  CalendarClock,
  Cast,
  ChartArea,
  CircuitBoard,
  Clock,
  Coffee,
  Cog,
  Command,
  Compass,
  Cpu,
  Crosshair,
  Database,
  Disc,
  Eye,
  EyeOff,
  Fan,
  Feather,
  FileText,
  Flame,
  FlameKindling,
  Gamepad,
  Gamepad2,
  Gauge,
  Gem,
  Gpu,
  Grid2x2,
  Hand,
  HardDrive,
  Headphones,
  Hexagon,
  Home,
  House,
  HousePlug,
  Joystick,
  KeyRound,
  Keyboard,
  KeyboardOff,
  Lamp,
  LampDesk,
  Laptop,
  LaptopMinimal,
  LaptopMinimalCheck,
  Layers,
  Layers2,
  Layers3,
  LayoutDashboard,
  LayoutGrid,
  Leaf,
  Lightbulb,
  LightbulbOff,
  LineChart,
  Lock,
  LockOpen,
  MemoryStick,
  MessageSquare,
  MessageSquareOff,
  Mic,
  MicOff,
  Microchip,
  Monitor,
  MonitorCheck,
  MonitorOff,
  MonitorPlay,
  MonitorUp,
  Moon,
  MoonStar,
  MousePointer,
  MousePointerClick,
  Nfc,
  Palette,
  PanelTop,
  PanelsTopLeft,
  PictureInPicture2,
  PlugZap,
  Pointer,
  Power,
  Radio,
  Rainbow,
  RefreshCw,
  Rocket,
  RotateCw,
  Save,
  Scale,
  Server,
  Settings,
  Settings2,
  Shield,
  ShieldAlert,
  ShieldCheck,
  Signal,
  SignalZero,
  Sliders,
  SlidersHorizontal,
  Snowflake,
  Sparkle,
  Sparkles,
  Spotlight,
  Square,
  SquareCode,
  SquareDot,
  SquareSparkles,
  SquareStar,
  Star,
  StarOff,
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
  Tv,
  Unlock,
  Volume2,
  VolumeX,
  WandSparkles,
  Waves,
  Wifi,
  WifiHigh,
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
  special?: 'high-refresh-a' | 'high-refresh-b' | 'high-refresh-c' | 'osd-a' | 'osd-b' | 'osd-c';
}

export interface IconCatalogEntry {
  id: string;
  label: string;
  group: IconGroupId;
  currentNote: string;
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

export const ICON_CATALOG: IconCatalogEntry[] = [
  // ── 1. 侧边栏导航 (7) ──
  {
    id: 'home',
    label: '主页',
    group: 'nav',
    currentNote: '当前：House ↔ HousePlug',
    options: [
      { id: 'A', name: '小屋通电（当前）', pairLabel: 'House → HousePlug', note: '亲和直觉，选中态带电源插口', offIcon: House, onIcon: HousePlug },
      { id: 'B', name: '总览仪表盘', pairLabel: 'Grid2x2 → LayoutDashboard', note: '控制台工具感更强', offIcon: Grid2x2, onIcon: LayoutDashboard },
      { id: 'C', name: '罗盘导向', pairLabel: 'Home → Compass', note: '轻盈科技感变形', offIcon: Home, onIcon: Compass },
    ],
  },
  {
    id: 'performance',
    label: '性能',
    group: 'nav',
    currentNote: '当前：Gauge ↔ Activity',
    options: [
      { id: 'A', name: '仪表脉搏（当前）', pairLabel: 'Gauge → Activity', note: '表盘平滑变为波形', offIcon: Gauge, onIcon: Activity },
      { id: 'B', name: '瞬时跃升', pairLabel: 'Gauge → Zap', note: '速度与爆发力更直观', offIcon: Gauge, onIcon: Zap },
      { id: 'C', name: '面积曲线', pairLabel: 'LineChart → ChartArea', note: '偏监测分析语义', offIcon: LineChart, onIcon: ChartArea },
    ],
  },
  {
    id: 'gpu',
    label: '显卡',
    group: 'nav',
    currentNote: '当前：Monitor ↔ Gpu',
    options: [
      { id: 'A', name: '显屏芯片（当前）', pairLabel: 'Monitor → Gpu', note: '显示器变显卡核心', offIcon: Monitor, onIcon: Gpu },
      { id: 'B', name: '多层渲染', pairLabel: 'MonitorPlay → Layers3', note: '强调图形管线与独显', offIcon: MonitorPlay, onIcon: Layers3 },
      { id: 'C', name: '电路核心', pairLabel: 'Tv → CircuitBoard', note: '硬件极客质感', offIcon: Tv, onIcon: CircuitBoard },
    ],
  },
  {
    id: 'fan',
    label: '风扇',
    group: 'nav',
    currentNote: '当前：Fan ↔ Wind',
    options: [
      { id: 'A', name: '扇叶风流（当前）', pairLabel: 'Fan → Wind', note: '静态扇叶变气流', offIcon: Fan, onIcon: Wind },
      { id: 'B', name: '旋涡气流', pairLabel: 'Fan → Tornado', note: '强风散热更有张力', offIcon: Fan, onIcon: Tornado },
      { id: 'C', name: '双环导流', pairLabel: 'RotateCw → Waves', note: '极简流线风格', offIcon: RotateCw, onIcon: Waves },
    ],
  },
  {
    id: 'lighting',
    label: '灯光',
    group: 'nav',
    currentNote: '当前：Lightbulb ↔ Sun',
    options: [
      { id: 'A', name: '灯泡晨光（当前）', pairLabel: 'Lightbulb → Sun', note: '点亮即光芒展开', offIcon: Lightbulb, onIcon: Sun },
      { id: 'B', name: '流光调色', pairLabel: 'Lamp → Palette', note: '突出 RGB 氛围定制', offIcon: Lamp, onIcon: Palette },
      { id: 'C', name: '星芒彩虹', pairLabel: 'Sparkle → Rainbow', note: '更绚丽灵动', offIcon: Sparkle, onIcon: Rainbow },
    ],
  },
  {
    id: 'automation',
    label: '自动',
    group: 'nav',
    currentNote: '当前：Clock ↔ Sparkles',
    options: [
      { id: 'A', name: '时钟星芒（当前）', pairLabel: 'Clock → Sparkles', note: '定时与智能兼具', offIcon: Clock, onIcon: Sparkles },
      { id: 'B', name: '智能引擎', pairLabel: 'Timer → Bot', note: '强调自动托管', offIcon: Timer, onIcon: Bot },
      { id: 'C', name: '策略编排', pairLabel: 'Workflow → BrainCircuit', note: '偏规则与调度逻辑', offIcon: Workflow, onIcon: BrainCircuit },
    ],
  },
  {
    id: 'settings',
    label: '设置',
    group: 'nav',
    currentNote: '当前：Settings ↔ SlidersHorizontal',
    options: [
      { id: 'A', name: '齿轮滑轨（当前）', pairLabel: 'Settings → SlidersHorizontal', note: '经典顺滑变形', offIcon: Settings, onIcon: SlidersHorizontal },
      { id: 'B', name: '双控调节', pairLabel: 'Cog → Settings2', note: '更精致机械感', offIcon: Cog, onIcon: Settings2 },
      { id: 'C', name: '工具定制', pairLabel: 'Wrench → Sliders', note: '偏深度维护工具感', offIcon: Wrench, onIcon: Sliders },
    ],
  },

  // ── 2. 性能模式 (6) ──
  {
    id: 'mode-office',
    label: '办公模式',
    group: 'modes',
    currentNote: '当前：Laptop ↔ LaptopMinimalCheck',
    options: [
      { id: 'A', name: '笔电勾选（当前）', pairLabel: 'Laptop → LaptopMinimalCheck', note: '简洁干净', offIcon: Laptop, onIcon: LaptopMinimalCheck },
      { id: 'B', name: '轻量羽翼', pairLabel: 'LaptopMinimal → Feather', note: '突出安静与轻负载', offIcon: LaptopMinimal, onIcon: Feather },
      { id: 'C', name: '商务文档', pairLabel: 'Briefcase → Coffee', note: '办公氛围鲜明', offIcon: Briefcase, onIcon: Coffee },
    ],
  },
  {
    id: 'mode-gaming',
    label: '游戏模式',
    group: 'modes',
    currentNote: '当前：Gamepad ↔ Gamepad2',
    options: [
      { id: 'A', name: '手柄进化（当前）', pairLabel: 'Gamepad → Gamepad2', note: '稳重经典', offIcon: Gamepad, onIcon: Gamepad2 },
      { id: 'B', name: '竞技准星', pairLabel: 'Target → Crosshair', note: 'FPS 电竞锋利感', offIcon: Target, onIcon: Crosshair },
      { id: 'C', name: '荣耀双刃', pairLabel: 'Joystick → Swords', note: '战斗张力最强', offIcon: Joystick, onIcon: Swords },
    ],
  },
  {
    id: 'mode-turbo',
    label: '默认狂飙',
    group: 'modes',
    currentNote: '当前：Zap 静态',
    options: [
      { id: 'A', name: '闪电蓄力（当前）', pairLabel: 'Zap → Bolt', note: '简洁有力', offIcon: Zap, onIcon: Bolt },
      { id: 'B', name: '火箭升空', pairLabel: 'Zap → Rocket', note: '释放感最强', offIcon: Zap, onIcon: Rocket },
      { id: 'C', name: '烈焰爆发', pairLabel: 'FlameKindling → Flame', note: '直观体现满血高能', offIcon: FlameKindling, onIcon: Flame },
    ],
  },
  {
    id: 'mode-turbo-quiet',
    label: '静音狂飙',
    group: 'modes',
    currentNote: '当前：Zap ↔ MoonStar',
    options: [
      { id: 'A', name: '闪电星月（当前）', pairLabel: 'Zap → MoonStar', note: '静谧高能反差', offIcon: Zap, onIcon: MoonStar },
      { id: 'B', name: '静音释放', pairLabel: 'Volume2 → VolumeX', note: '直观强调降噪', offIcon: Volume2, onIcon: VolumeX },
      { id: 'C', name: '柔羽高能', pairLabel: 'Feather → Moon', note: '轻量安静风格', offIcon: Feather, onIcon: Moon },
    ],
  },
  {
    id: 'mode-turbo-extreme',
    label: '极限狂飙',
    group: 'modes',
    currentNote: '当前：Zap ↔ Flame',
    options: [
      { id: 'A', name: '烈焰满载（当前）', pairLabel: 'Zap → Flame', note: '炽烈辨识度高', offIcon: Zap, onIcon: Flame },
      { id: 'B', name: '巅峰奖杯', pairLabel: 'Flame → Trophy', note: '突出极限成绩', offIcon: Flame, onIcon: Trophy },
      { id: 'C', name: '极速推进', pairLabel: 'Bolt → Rocket', note: '动感跃迁最强', offIcon: Bolt, onIcon: Rocket },
    ],
  },
  {
    id: 'mode-custom',
    label: '自定义模式',
    group: 'modes',
    currentNote: '当前：三滑轨定制 IconNode',
    options: [
      { id: 'A', name: '三轨调音（当前）', pairLabel: 'FaderIdle → FaderActive', note: '旋钮位移直观可控', offIcon: CUSTOM_IDLE, onIcon: CUSTOM_ACTIVE },
      { id: 'B', name: '双排控制', pairLabel: 'Sliders → SlidersHorizontal', note: '官方极简滑轨', offIcon: Sliders, onIcon: SlidersHorizontal },
      { id: 'C', name: '星芒魔杖', pairLabel: 'Cog → WandSparkles', note: '强调自由创作', offIcon: Cog, onIcon: WandSparkles },
    ],
  },

  // ── 3. 快捷控制菜单 (13) ──
  {
    id: 'wifi',
    label: 'Wi-Fi',
    group: 'quick',
    currentNote: '当前：WifiOff ↔ Wifi',
    options: [
      { id: 'A', name: '标准无线（当前）', pairLabel: 'WifiOff → Wifi', note: '最符合系统直觉', offIcon: WifiOff, onIcon: Wifi },
      { id: 'B', name: '信号满格', pairLabel: 'SignalZero → Signal', note: '柱状信号语义', offIcon: SignalZero, onIcon: Signal },
      { id: 'C', name: '高增益电波', pairLabel: 'Radio → WifiHigh', note: '强调无线强度', offIcon: Radio, onIcon: WifiHigh },
    ],
  },
  {
    id: 'bluetooth',
    label: '蓝牙',
    group: 'quick',
    currentNote: '当前：BluetoothOff ↔ BluetoothConnected',
    options: [
      { id: 'A', name: '连接态（当前）', pairLabel: 'BluetoothOff → BluetoothConnected', note: '两侧连接点醒目', offIcon: BluetoothOff, onIcon: BluetoothConnected },
      { id: 'B', name: '搜索配对', pairLabel: 'Bluetooth → BluetoothSearching', note: '动态电波感', offIcon: Bluetooth, onIcon: BluetoothSearching },
      { id: 'C', name: '近场互联', pairLabel: 'Cast → Nfc', note: '更极简几何符号', offIcon: Cast, onIcon: Nfc },
    ],
  },
  {
    id: 'fn-lock',
    label: 'Fn 锁定',
    group: 'quick',
    currentNote: '当前：Keyboard ↔ Lock',
    options: [
      { id: 'A', name: '键盘上锁（当前）', pairLabel: 'Keyboard → Lock', note: '状态对比鲜明', offIcon: Keyboard, onIcon: Lock },
      { id: 'B', name: '开锁切换', pairLabel: 'LockOpen → Lock', note: '锁定动作最直观', offIcon: LockOpen, onIcon: Lock },
      { id: 'C', name: '按键密钥', pairLabel: 'Command → KeyRound', note: '突出功能键属性', offIcon: Command, onIcon: KeyRound },
    ],
  },
  {
    id: 'win-lock',
    label: 'Win 锁定',
    group: 'quick',
    currentNote: '当前：LayoutGrid ↔ ShieldCheck',
    options: [
      { id: 'A', name: '四格防护（当前）', pairLabel: 'LayoutGrid → ShieldCheck', note: '寓意防误触护盾', offIcon: LayoutGrid, onIcon: ShieldCheck },
      { id: 'B', name: '窗口加锁', pairLabel: 'AppWindow → Lock', note: '语义直白清晰', offIcon: AppWindow, onIcon: Lock },
      { id: 'C', name: '警戒盾牌', pairLabel: 'Shield → ShieldAlert', note: '电竞防误触警示感', offIcon: Shield, onIcon: ShieldAlert },
    ],
  },
  {
    id: 'touchpad',
    label: '触控板',
    group: 'quick',
    currentNote: '当前：TouchpadOff ↔ Touchpad',
    options: [
      { id: 'A', name: '标准触控板（当前）', pairLabel: 'TouchpadOff → Touchpad', note: '一眼可辨', offIcon: TouchpadOff, onIcon: Touchpad },
      { id: 'B', name: '手势点击', pairLabel: 'Hand → MousePointerClick', note: '强调交互反馈', offIcon: Hand, onIcon: MousePointerClick },
      { id: 'C', name: '指针切换', pairLabel: 'Pointer → MousePointer', note: '极简线性轮廓', offIcon: Pointer, onIcon: MousePointer },
    ],
  },
  {
    id: 'lid-logo',
    label: 'A 面标志',
    group: 'quick',
    currentNote: '当前：SquareDot ↔ SquareSparkles',
    options: [
      { id: 'A', name: '机盖星芒（当前）', pairLabel: 'SquareDot → SquareSparkles', note: '贴合 A 面发光铭牌', offIcon: SquareDot, onIcon: SquareSparkles },
      { id: 'B', name: '星徽面板', pairLabel: 'Square → SquareStar', note: '方正硬朗机盖标', offIcon: Square, onIcon: SquareStar },
      { id: 'C', name: '钻石光影', pairLabel: 'Hexagon → Gem', note: '早期宝石徽章风格', offIcon: Hexagon, onIcon: Gem },
    ],
  },
  {
    id: 'strong-cooling',
    label: '强冷散热',
    group: 'quick',
    currentNote: '当前：Fan ↔ Snowflake',
    options: [
      { id: 'A', name: '风扇冰晶（当前）', pairLabel: 'Fan → Snowflake', note: '散热降温联想强', offIcon: Fan, onIcon: Snowflake },
      { id: 'B', name: '飓风全速', pairLabel: 'Wind → Tornado', note: '强调强力风量', offIcon: Wind, onIcon: Tornado },
      { id: 'C', name: '冰点温标', pairLabel: 'Thermometer → Snowflake', note: '温度与极冷结合', offIcon: Thermometer, onIcon: Snowflake },
    ],
  },
  {
    id: 'mic-mute',
    label: '麦克风静音',
    group: 'quick',
    currentNote: '当前：Mic ↔ MicOff',
    options: [
      { id: 'A', name: '标准静音（当前）', pairLabel: 'Mic → MicOff', note: '通用语义最清晰', offIcon: Mic, onIcon: MicOff },
      { id: 'B', name: '声波切断', pairLabel: 'AudioLines → MicOff', note: '波形感更现代', offIcon: AudioLines, onIcon: MicOff },
      { id: 'C', name: '耳麦静音', pairLabel: 'Headphones → MicOff', note: '游戏耳麦场景感', offIcon: Headphones, onIcon: MicOff },
    ],
  },
  {
    id: 'keep-awake',
    label: '防休眠',
    group: 'quick',
    currentNote: '当前：Moon ↔ Sun',
    options: [
      { id: 'A', name: '月夜昼阳（当前）', pairLabel: 'Moon → Sun', note: '明暗语义清晰', offIcon: Moon, onIcon: Sun },
      { id: 'B', name: '常亮清醒', pairLabel: 'EyeOff → Eye', note: '屏幕常亮更直白', offIcon: EyeOff, onIcon: Eye },
      { id: 'C', name: '提神咖啡', pairLabel: 'MoonStar → Coffee', note: '轻松趣味风格', offIcon: MoonStar, onIcon: Coffee },
    ],
  },
  {
    id: 'osd',
    label: 'OSD 提示',
    group: 'quick',
    currentNote: '当前：MonitorOff ↔ MonitorCheck',
    options: [
      { id: 'A', name: '屏幕开关（当前）', pairLabel: 'MonitorOff → MonitorCheck', note: '干净利落', offIcon: MonitorOff, onIcon: MonitorCheck, special: 'osd-a' },
      { id: 'B', name: '屏内 OSD 徽章', pairLabel: 'OSD 关 → OSD 开', note: '直接显示屏幕内 OSD 字样', offIcon: MonitorOff, onIcon: MonitorCheck, special: 'osd-b' },
      { id: 'C', name: '浮层通知', pairLabel: 'BellOff → PictureInPicture2', note: '突出桌面悬浮层语义', offIcon: BellOff, onIcon: PictureInPicture2, special: 'osd-c' },
    ],
  },
  {
    id: 'high-refresh',
    label: '高刷切换',
    group: 'quick',
    currentNote: '当前：60 ↔ 240 方框徽章',
    options: [
      { id: 'A', name: '圆角数显（当前）', pairLabel: '60 → 240', note: '清晰直读刷新率', offIcon: Monitor, onIcon: Monitor, special: 'high-refresh-a' },
      { id: 'B', name: '药丸胶囊', pairLabel: '60Hz → 240Hz', note: '紧凑双倍流畅感', offIcon: Monitor, onIcon: Monitor, special: 'high-refresh-b' },
      { id: 'C', name: '极简角标', pairLabel: '60° → 240°', note: '外环动效强调提速', offIcon: Monitor, onIcon: Monitor, special: 'high-refresh-c' },
    ],
  },
  {
    id: 'auto-schedule',
    label: '自动调度',
    group: 'quick',
    currentNote: '当前：Clock ↔ Sparkles',
    options: [
      { id: 'A', name: '时钟星芒（当前）', pairLabel: 'Clock → Sparkles', note: '与导航图标一致', offIcon: Clock, onIcon: Sparkles },
      { id: 'B', name: '日程切换', pairLabel: 'CalendarClock → RefreshCw', note: '突出策略轮询', offIcon: CalendarClock, onIcon: RefreshCw },
      { id: 'C', name: '智慧中枢', pairLabel: 'Workflow → Bot', note: '强调自动决策', offIcon: Workflow, onIcon: Bot },
    ],
  },
  {
    id: 'kb-backlight',
    label: '键盘背光',
    group: 'quick',
    currentNote: '当前：Keyboard ↔ SunMedium',
    options: [
      { id: 'A', name: '键盘发光（当前）', pairLabel: 'Keyboard → SunMedium', note: '切换对比明显', offIcon: Keyboard, onIcon: SunMedium },
      { id: 'B', name: '按键开关', pairLabel: 'KeyboardOff → Keyboard', note: '最直观的开/关', offIcon: KeyboardOff, onIcon: Keyboard },
      { id: 'C', name: '柔光台灯', pairLabel: 'SunDim → LampDesk', note: '柔和光效氛围', offIcon: SunDim, onIcon: LampDesk },
    ],
  },

  // ── 4. 显卡与自动策略 (6) ──
  {
    id: 'mux-hybrid',
    label: '混合输出',
    group: 'muxStrategy',
    currentNote: '当前：Layers ↔ Layers2',
    options: [
      { id: 'A', name: '双层叠加（当前）', pairLabel: 'Layers → Layers2', note: '表示核显+独显协同', offIcon: Layers, onIcon: Layers2 },
      { id: 'B', name: '智能切换', pairLabel: 'RefreshCw → Layers3', note: '突出自动路由', offIcon: RefreshCw, onIcon: Layers3 },
      { id: 'C', name: '面板协同', pairLabel: 'PanelsTopLeft → PanelTop', note: '轻量抽象感', offIcon: PanelsTopLeft, onIcon: PanelTop },
    ],
  },
  {
    id: 'mux-discrete',
    label: '独显直连',
    group: 'muxStrategy',
    currentNote: '当前：Monitor ↔ MonitorUp',
    options: [
      { id: 'A', name: '直连屏幕（当前）', pairLabel: 'Monitor → MonitorUp', note: '直输出箭头', offIcon: Monitor, onIcon: MonitorUp },
      { id: 'B', name: '核心直通', pairLabel: 'Cpu → Gpu', note: '硬件级直连感', offIcon: Cpu, onIcon: Gpu },
      { id: 'C', name: '满血输出', pairLabel: 'MonitorPlay → Zap', note: '强调极致帧率', offIcon: MonitorPlay, onIcon: Zap },
    ],
  },
  {
    id: 'mux-integrated',
    label: '核显模式',
    group: 'muxStrategy',
    currentNote: '当前：Leaf ↔ BatteryCharging',
    options: [
      { id: 'A', name: '节能续航（当前）', pairLabel: 'Leaf → BatteryCharging', note: '突出环保省电', offIcon: Leaf, onIcon: BatteryCharging },
      { id: 'B', name: '满电常青', pairLabel: 'BatteryFull → Leaf', note: '续航指示更强', offIcon: BatteryFull, onIcon: Leaf },
      { id: 'C', name: '低耗轻芯', pairLabel: 'Microchip → Power', note: '简洁硬件语义', offIcon: Microchip, onIcon: Power },
    ],
  },
  {
    id: 'strategy-quiet',
    label: '安静优先',
    group: 'muxStrategy',
    currentNote: '当前：Moon ↔ MoonStar',
    options: [
      { id: 'A', name: '星月静谧（当前）', pairLabel: 'Moon → MoonStar', note: '柔美宁静', offIcon: Moon, onIcon: MoonStar },
      { id: 'B', name: '低噪静音', pairLabel: 'Volume2 → VolumeX', note: '最直白静音含义', offIcon: Volume2, onIcon: VolumeX },
      { id: 'C', name: '轻羽护耳', pairLabel: 'Leaf → Feather', note: '轻量舒适质感', offIcon: Leaf, onIcon: Feather },
    ],
  },
  {
    id: 'strategy-balanced',
    label: '均衡自适应',
    group: 'muxStrategy',
    currentNote: '当前：Scale ↔ RefreshCw',
    options: [
      { id: 'A', name: '天平循环（当前）', pairLabel: 'Scale → RefreshCw', note: '均衡与自动兼具', offIcon: Scale, onIcon: RefreshCw },
      { id: 'B', name: '光圈聚焦', pairLabel: 'Compass → Aperture', note: '精密平衡感', offIcon: Compass, onIcon: Aperture },
      { id: 'C', name: '双轨协调', pairLabel: 'Workflow → SlidersHorizontal', note: '强调调度逻辑', offIcon: Workflow, onIcon: SlidersHorizontal },
    ],
  },
  {
    id: 'strategy-response',
    label: '响应优先',
    group: 'muxStrategy',
    currentNote: '当前：Zap ↔ Rocket',
    options: [
      { id: 'A', name: '闪电火箭（当前）', pairLabel: 'Zap → Rocket', note: '瞬间起飞感', offIcon: Zap, onIcon: Rocket },
      { id: 'B', name: '极速指针', pairLabel: 'Gauge → Bolt', note: '响应迅捷', offIcon: Gauge, onIcon: Bolt },
      { id: 'C', name: '高能跃迁', pairLabel: 'TrendingUp → Flame', note: '积极拉升语义', offIcon: TrendingUp, onIcon: Flame },
    ],
  },

  // ── 5. 硬件与性能调校 (8) ──
  {
    id: 'cpu',
    label: '处理器 CPU',
    group: 'hardware',
    currentNote: '当前：Cpu 静态',
    options: [
      { id: 'A', name: '标准芯片（当前）', pairLabel: 'Cpu → Microchip', note: '清晰经典', offIcon: Cpu, onIcon: Microchip },
      { id: 'B', name: '主板架构', pairLabel: 'Cpu → CircuitBoard', note: '科技感更强', offIcon: Cpu, onIcon: CircuitBoard },
      { id: 'C', name: '算力核心', pairLabel: 'SquareCode → Cpu', note: '极客硬核风格', offIcon: SquareCode, onIcon: Cpu },
    ],
  },
  {
    id: 'ram-stick',
    label: '内存 RAM',
    group: 'hardware',
    currentNote: '当前：MemoryStick 静态',
    options: [
      { id: 'A', name: '内存条（当前）', pairLabel: 'MemoryStick → Layers2', note: '高辨识度专属图标', offIcon: MemoryStick, onIcon: Layers2 },
      { id: 'B', name: '数据阵列', pairLabel: 'Server → MemoryStick', note: '容量与带宽感', offIcon: Server, onIcon: MemoryStick },
      { id: 'C', name: '高速通道', pairLabel: 'Database → Zap', note: '强调吞吐速度', offIcon: Database, onIcon: Zap },
    ],
  },
  {
    id: 'storage-drive',
    label: '存储硬盘',
    group: 'hardware',
    currentNote: '当前：HardDrive 静态',
    options: [
      { id: 'A', name: '硬盘盒（当前）', pairLabel: 'HardDrive → Save', note: '直观可靠', offIcon: HardDrive, onIcon: Save },
      { id: 'B', name: '光盘存储', pairLabel: 'Disc → HardDrive', note: '经典媒介感', offIcon: Disc, onIcon: HardDrive },
      { id: 'C', name: '数据仓库', pairLabel: 'Database → Server', note: '强调大容量', offIcon: Database, onIcon: Server },
    ],
  },
  {
    id: 'perf-curve',
    label: '曲线优化',
    group: 'hardware',
    currentNote: '当前：TrendingUp 静态',
    options: [
      { id: 'A', name: '趋势折线（当前）', pairLabel: 'TrendingUp → ChartArea', note: '简洁明了', offIcon: TrendingUp, onIcon: ChartArea },
      { id: 'B', name: '动态波形', pairLabel: 'LineChart → Activity', note: '实时压测感', offIcon: LineChart, onIcon: Activity },
      { id: 'C', name: '微调参数', pairLabel: 'Sliders → TrendingUp', note: '突出可调特性', offIcon: Sliders, onIcon: TrendingUp },
    ],
  },
  {
    id: 'perf-clock',
    label: '频率上限',
    group: 'hardware',
    currentNote: '当前：Gauge 静态',
    options: [
      { id: 'A', name: '速度表盘（当前）', pairLabel: 'Gauge → Timer', note: '经典频率语义', offIcon: Gauge, onIcon: Timer },
      { id: 'B', name: '频率柱图', pairLabel: 'BarChart3 → Gauge', note: '强调主频档位', offIcon: BarChart3, onIcon: Gauge },
      { id: 'C', name: '睿频加速', pairLabel: 'Clock → Rocket', note: '速度跃迁感', offIcon: Clock, onIcon: Rocket },
    ],
  },
  {
    id: 'perf-temp',
    label: '温度墙',
    group: 'hardware',
    currentNote: '当前：Thermometer 静态',
    options: [
      { id: 'A', name: '温度计（当前）', pairLabel: 'Thermometer → ThermometerSun', note: '升温变化直观', offIcon: Thermometer, onIcon: ThermometerSun },
      { id: 'B', name: '热限警戒', pairLabel: 'Thermometer → Flame', note: '强调上限阈值', offIcon: Thermometer, onIcon: Flame },
      { id: 'C', name: '冷暖平衡', pairLabel: 'Snowflake → ThermometerSun', note: '散热控制对比强', offIcon: Snowflake, onIcon: ThermometerSun },
    ],
  },
  {
    id: 'perf-spl',
    label: '持续功耗',
    group: 'hardware',
    currentNote: '当前：Zap 静态',
    options: [
      { id: 'A', name: '稳定电流（当前）', pairLabel: 'Zap → PlugZap', note: '代表长时稳态供电', offIcon: Zap, onIcon: PlugZap },
      { id: 'B', name: '稳压续航', pairLabel: 'BatteryCharging → Zap', note: '强调持续输出', offIcon: BatteryCharging, onIcon: Zap },
      { id: 'C', name: '恒流波纹', pairLabel: 'Waves → Bolt', note: '柔和连续功耗感', offIcon: Waves, onIcon: Bolt },
    ],
  },
  {
    id: 'perf-sppt',
    label: '短时功耗',
    group: 'hardware',
    currentNote: '当前：Flame 静态',
    options: [
      { id: 'A', name: '瞬时烈焰（当前）', pairLabel: 'FlameKindling → Flame', note: '爆发力强', offIcon: FlameKindling, onIcon: Flame },
      { id: 'B', name: '脉冲尖峰', pairLabel: 'Activity → Bolt', note: '科学体现短时峰值', offIcon: Activity, onIcon: Bolt },
      { id: 'C', name: '闪充助推', pairLabel: 'Sparkles → Rocket', note: '突出加速响应', offIcon: Sparkles, onIcon: Rocket },
    ],
  },
];

// Re-export helpers for studio preview chips
export const STUDIO_UNUSED_ICONS = {
  Bell,
  FileText,
  LightbulbOff,
  MessageSquare,
  MessageSquareOff,
  Spotlight,
  Star,
  StarOff,
  Unlock,
};
