export type SpecimenId = '6B' | '7C' | '3B';

export interface SpecimenMeta {
  id: SpecimenId;
  index: number;
  baselineId: number;
  sceneId: string;
  label: string;
  subtitle: string;
  accentHex: string;
  platePath: string;
  /** Light chroma in linear RGB and focal origin in NDC [-1, 1] */
  keyLightDir: [number, number, number];
  keyLightColor: [number, number, number];
  focalNdc: [number, number];
  exposure: number;
  bloomStrength: number;
  bloomThreshold: number;
  isAchromatic: boolean;
}

export const SPECIMENS: readonly SpecimenMeta[] = [
  {
    id: '6B',
    index: 0,
    baselineId: 6,
    sceneId: 'custom_preset_1_graphite_strata',
    label: '6B 折纸建筑',
    subtitle: '各向异性拉丝石墨 · 折线铰链接触软影',
    accentHex: '#cbd5e1',
    platePath: './ModeScenes/custom_preset_1_graphite_strata/plate-16x10.png',
    keyLightDir: [-0.72, 0.62, 0.56],
    keyLightColor: [0.96, 0.98, 1.0],
    focalNdc: [-0.22, 0.04],
    exposure: 1.0,
    bloomStrength: 0.16,
    bloomThreshold: 0.85,
    isAchromatic: true,
  },
  {
    id: '7C',
    index: 1,
    baselineId: 7,
    sceneId: 'custom_preset_2_liquid_jade',
    label: '7C 双层焦散',
    subtitle: '前向泼溅翡翠焦散 · IOR 1.55 液态琉璃',
    accentHex: '#2ee89a',
    platePath: './ModeScenes/custom_preset_2_liquid_jade/plate-16x10.png',
    keyLightDir: [-0.42, 0.52, 0.74],
    keyLightColor: [0.22, 1.0, 0.66],
    focalNdc: [-0.32, 0.24],
    exposure: 1.04,
    bloomStrength: 0.44,
    bloomThreshold: 0.62,
    isAchromatic: false,
  },
  {
    id: '3B',
    index: 2,
    baselineId: 3,
    sceneId: 'game_facet_arena',
    label: '3B 折射棱镜',
    subtitle: '闭合凸棱镜光程吸收 · 黑曜色散与熔金背光',
    accentHex: '#ffaa2b',
    platePath: './ModeScenes/game_facet_arena/plate-16x10.png',
    keyLightDir: [-0.62, -0.46, 0.62],
    keyLightColor: [1.0, 0.52, 0.14],
    focalNdc: [-0.52, -0.44],
    exposure: 1.08,
    bloomStrength: 0.54,
    bloomThreshold: 0.56,
    isAchromatic: false,
  },
] as const;

export const SPECIMEN_BY_ID: Record<SpecimenId, SpecimenMeta> = {
  '6B': SPECIMENS[0],
  '7C': SPECIMENS[1],
  '3B': SPECIMENS[2],
};

export const DIRECTED_PAIRS: ReadonlyArray<{ src: SpecimenId; dst: SpecimenId; title: string }> = [
  { src: '6B', dst: '7C', title: '折纸液化 → 焦散' },
  { src: '7C', dst: '6B', title: '液脊凝折 → 石墨' },
  { src: '6B', dst: '3B', title: '折面膨胀 → 棱镜' },
  { src: '3B', dst: '6B', title: '棱镜压平 → 折纸' },
  { src: '7C', dst: '3B', title: '翠琉晶化 → 琥珀' },
  { src: '3B', dst: '7C', title: '熔棱融流 → 翡翠' },
];
