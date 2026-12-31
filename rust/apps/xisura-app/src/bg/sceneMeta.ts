export interface BgSceneMeta {
  index: number;
  sceneId: string;
  displayName: string;
  modeGroup: string;
  accentHex: string;
  platePath: string;
  voidRgb: [number, number, number];
  /**
   * Volumetric layer weights:
   * x = nebula (game_volumetric_cloud)
   * y = liquid jade (custom_preset_2_liquid_jade)
   * z = hex core glow (turbo_hex_pressure_cells)
   * w = soft ambient vignette glow strength
   */
  volWeights: [number, number, number, number];
  ambientRgb: [number, number, number];
  ambientCenter: [number, number];
  bloomStrength: number;
  exposure: number;
  morphHint: string;
}

export const BG_SCENES: readonly BgSceneMeta[] = [
  {
    index: 0,
    sceneId: 'office_orbital_focus',
    displayName: '星轨聚焦',
    modeGroup: '办公 1',
    accentHex: '#38a8ff',
    platePath: './ModeScenes/office_orbital_focus/plate-16x10.png',
    voidRgb: [0.0005, 0.0018, 0.009],
    volWeights: [0, 0, 0, 0.10],
    ambientRgb: [0.04, 0.24, 0.85],
    ambientCenter: [-0.26, 0.14],
    bloomStrength: 0.62,
    exposure: 1.02,
    morphHint: '星轨点环',
  },
  {
    index: 1,
    sceneId: 'office_constellation_flow',
    displayName: '星图流线',
    modeGroup: '办公 2',
    accentHex: '#4ca8ff',
    platePath: './ModeScenes/office_constellation_flow/plate-16x10.png',
    voidRgb: [0.0005, 0.0015, 0.009],
    volWeights: [0, 0, 0, 0.08],
    ambientRgb: [0.04, 0.22, 0.85],
    ambientCenter: [-0.01, -0.39],
    bloomStrength: 0.74,
    exposure: 1.02,
    morphHint: '引力星网',
  },
  {
    index: 2,
    sceneId: 'game_volumetric_cloud',
    displayName: '炽焰星云',
    modeGroup: '游戏 1',
    accentHex: '#ff7a18',
    platePath: './ModeScenes/game_volumetric_cloud/plate-16x10.png',
    voidRgb: [0.001, 0.0005, 0.0005],
    volWeights: [1, 0, 0, 0.04],
    ambientRgb: [0.92, 0.26, 0.03],
    ambientCenter: [-0.04, 0.02],
    bloomStrength: 0.48,
    exposure: 0.96,
    morphHint: '体积星云',
  },
  {
    index: 3,
    sceneId: 'game_facet_arena',
    displayName: '琥珀晶面',
    modeGroup: '游戏 2',
    accentHex: '#ffaa2b',
    platePath: './ModeScenes/game_facet_arena/plate-16x10.png',
    voidRgb: [0.001, 0.0005, 0.0002],
    volWeights: [0, 0, 0, 0.06],
    ambientRgb: [0.85, 0.32, 0.04],
    ambientCenter: [-0.20, 0.0],
    bloomStrength: 0.68,
    exposure: 1.02,
    morphHint: '黑曜碎晶',
  },
  {
    index: 4,
    sceneId: 'turbo_digital_fault_planes',
    displayName: '红光断层',
    modeGroup: '狂飙 1',
    accentHex: '#ff1e32',
    platePath: './ModeScenes/turbo_digital_fault_planes/plate-16x10.png',
    voidRgb: [0.001, 0.0, 0.0002],
    volWeights: [0, 0, 0, 0.05],
    ambientRgb: [0.85, 0.015, 0.03],
    ambientCenter: [-0.32, 0.08],
    bloomStrength: 0.62,
    exposure: 1.04,
    morphHint: '透视断层',
  },
  {
    index: 5,
    sceneId: 'turbo_hex_pressure_cells',
    displayName: '猩红蜂巢',
    modeGroup: '狂飙 2',
    accentHex: '#ff1a2e',
    platePath: './ModeScenes/turbo_hex_pressure_cells/plate-16x10.png',
    voidRgb: [0.001, 0.0, 0.0002],
    volWeights: [0, 0, 1, 0.04],
    ambientRgb: [0.92, 0.015, 0.03],
    ambientCenter: [-0.48, 0.26],
    bloomStrength: 0.68,
    exposure: 1.04,
    morphHint: '六棱压甲',
  },
  {
    index: 6,
    sceneId: 'custom_preset_1_graphite_strata',
    displayName: '石墨层岩',
    modeGroup: '自定义 1',
    accentHex: '#cbd5e1',
    platePath: './ModeScenes/custom_preset_1_graphite_strata/plate-16x10.png',
    voidRgb: [0.003, 0.0035, 0.004],
    volWeights: [0, 0, 0, 0.04],
    ambientRgb: [0.48, 0.50, 0.55],
    ambientCenter: [-0.15, 0.35],
    bloomStrength: 0.16,
    exposure: 0.98,
    morphHint: '折面拉丝',
  },
  {
    index: 7,
    sceneId: 'custom_preset_2_liquid_jade',
    displayName: '液态翡翠',
    modeGroup: '自定义 2',
    accentHex: '#2ee89a',
    platePath: './ModeScenes/custom_preset_2_liquid_jade/plate-16x10.png',
    voidRgb: [0.0004, 0.0025, 0.0015],
    volWeights: [0, 1, 0, 0.04],
    ambientRgb: [0.05, 0.78, 0.45],
    ambientCenter: [-0.22, 0.18],
    bloomStrength: 0.48,
    exposure: 1.02,
    morphHint: '翡翠波面',
  },
  {
    index: 8,
    sceneId: 'custom_preset_3_purple_filaments',
    displayName: '极光紫丝',
    modeGroup: '自定义 3',
    accentHex: '#b666ff',
    platePath: './ModeScenes/custom_preset_3_purple_filaments/plate-16x10.png',
    voidRgb: [0.0008, 0.0004, 0.004],
    volWeights: [0, 0, 0, 0.08],
    ambientRgb: [0.42, 0.08, 0.90],
    ambientCenter: [-0.26, 0.48],
    bloomStrength: 0.68,
    exposure: 1.02,
    morphHint: '极光丝浪',
  },
] as const;

export function findSceneIndexById(sceneId: string): number {
  const idx = BG_SCENES.findIndex((s) => s.sceneId === sceneId);
  return idx >= 0 ? idx : 0;
}
