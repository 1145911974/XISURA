export type FlagshipModeId = 'office' | 'gaming' | 'turbo' | 'custom1' | 'custom2' | 'custom3';

export interface FlagshipStyleMeta {
  index: number;
  id: string;
  name: string;
  tag: string;
  subtitle: string;
  defaultMode: FlagshipModeId;
}

export interface FlagshipModeMeta {
  id: FlagshipModeId;
  label: string;
  accentHex: string;
  /** 3-stop linear HDR cinema palette tuned specifically for AgX tonemap */
  deepRgb: [number, number, number];
  midRgb: [number, number, number];
  hotRgb: [number, number, number];
  /** Physical dynamics morphed smoothly on mode switch (zero cross-fade!) */
  energy: number;
  flowSpeed: number;
  turbulence: number;
  cameraTilt: number;
  exposure: number;
  bloomStrength: number;
  bloomThreshold: number;
}

export const FLAGSHIP_STYLES: readonly FlagshipStyleMeta[] = [
  {
    index: 0,
    id: 'singularity',
    name: '引力日冕',
    tag: 'Interstellar · 光线弯曲',
    subtitle: '3D 引力透镜吸积盘 · 多普勒增亮与光子环',
    defaultMode: 'gaming',
  },
  {
    index: 1,
    id: 'obsidian-chrome',
    name: '液态黑曜雕塑',
    tag: 'Apple Pro · Raymarch SDF',
    subtitle: '暗室柔光箱反射 · 融球液态金属与薄膜虹彩',
    defaultMode: 'custom1',
  },
  {
    index: 2,
    id: 'silk-aurora',
    name: '极光丝绸帷幕',
    tag: 'macOS / PS5 · 体积绸带',
    subtitle: '多层半透明 3D 丝绸波浪 · 切向菲涅尔光晕',
    defaultMode: 'office',
  },
  {
    index: 3,
    id: 'volumetric-nebula',
    name: '深空体积星云',
    tag: 'JWST · 体积散射',
    subtitle: '蓝噪抖动 3D 光线步进 · 暗尘剪影与电离裂隙',
    defaultMode: 'custom3',
  },
  {
    index: 4,
    id: 'vortex-plasma',
    name: '流体磁涡流光',
    tag: 'Curl Fluid · 湿面焦散',
    subtitle: '三阶旋度卷曲流体 · 黑曜暗谷与双高光能量脉',
    defaultMode: 'custom2',
  },
  {
    index: 5,
    id: 'obsidian-chamber',
    name: '暗黑光棱廊道',
    tag: 'Concept · 建筑光影',
    subtitle: '3D 阳极黑曜曲面肋拱 · 嵌入式间接光缝与镜面地影',
    defaultMode: 'turbo',
  },
] as const;

export const FLAGSHIP_MODES: readonly FlagshipModeMeta[] = [
  {
    id: 'office',
    label: '办公',
    accentHex: '#38a8ff',
    deepRgb: [0.008, 0.045, 0.24],
    midRgb: [0.06, 0.42, 1.05],
    hotRgb: [0.68, 0.92, 1.55],
    energy: 0.42,
    flowSpeed: 0.55,
    turbulence: 0.35,
    cameraTilt: -0.06,
    exposure: 1.02,
    bloomStrength: 0.42,
    bloomThreshold: 0.58,
  },
  {
    id: 'gaming',
    label: '游戏',
    accentHex: '#ff8a1f',
    deepRgb: [0.18, 0.025, 0.005],
    midRgb: [1.15, 0.28, 0.025],
    hotRgb: [1.85, 1.15, 0.52],
    energy: 0.72,
    flowSpeed: 0.92,
    turbulence: 0.65,
    cameraTilt: 0.02,
    exposure: 1.05,
    bloomStrength: 0.50,
    bloomThreshold: 0.54,
  },
  {
    id: 'turbo',
    label: '狂飙',
    accentHex: '#ff1f38',
    deepRgb: [0.16, 0.004, 0.012],
    midRgb: [1.28, 0.038, 0.075],
    hotRgb: [1.95, 0.55, 0.38],
    energy: 1.0,
    flowSpeed: 1.48,
    turbulence: 0.95,
    cameraTilt: 0.09,
    exposure: 1.08,
    bloomStrength: 0.56,
    bloomThreshold: 0.52,
  },
  {
    id: 'custom1',
    label: '自定义 1',
    accentHex: '#cbd5e1',
    deepRgb: [0.04, 0.05, 0.068],
    midRgb: [0.42, 0.47, 0.56],
    hotRgb: [1.32, 1.38, 1.48],
    energy: 0.52,
    flowSpeed: 0.68,
    turbulence: 0.42,
    cameraTilt: -0.03,
    exposure: 1.04,
    bloomStrength: 0.32,
    bloomThreshold: 0.68,
  },
  {
    id: 'custom2',
    label: '自定义 2',
    accentHex: '#2ee89a',
    deepRgb: [0.004, 0.085, 0.042],
    midRgb: [0.045, 0.88, 0.46],
    hotRgb: [0.78, 1.55, 1.18],
    energy: 0.64,
    flowSpeed: 0.82,
    turbulence: 0.58,
    cameraTilt: 0.04,
    exposure: 1.04,
    bloomStrength: 0.46,
    bloomThreshold: 0.56,
  },
  {
    id: 'custom3',
    label: '自定义 3',
    accentHex: '#b666ff',
    deepRgb: [0.065, 0.012, 0.18],
    midRgb: [0.56, 0.14, 1.18],
    hotRgb: [1.28, 0.72, 1.65],
    energy: 0.76,
    flowSpeed: 0.96,
    turbulence: 0.72,
    cameraTilt: -0.05,
    exposure: 1.06,
    bloomStrength: 0.52,
    bloomThreshold: 0.54,
  },
] as const;

export const MODE_BY_ID: Record<FlagshipModeId, FlagshipModeMeta> = {
  office: FLAGSHIP_MODES[0],
  gaming: FLAGSHIP_MODES[1],
  turbo: FLAGSHIP_MODES[2],
  custom1: FLAGSHIP_MODES[3],
  custom2: FLAGSHIP_MODES[4],
  custom3: FLAGSHIP_MODES[5],
};
