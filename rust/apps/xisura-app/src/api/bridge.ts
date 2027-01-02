import { invoke } from '@tauri-apps/api/core';
import {
  type AppSettings,
  type AutomationConfig,
  type BackgroundAssetDescriptor,
  type BootstrapPayload,
  type ControlModeId,
  type CpuTuningPlan,
  type FanPlan,
  type GpuTuningPlan,
  type KeyboardLightingPlan,
  type ModePreset,
  type MuxMode,
  type PresetCatalogState,
  type QuickSettingKey,
  type QuickSettingsState,
  type TelemetrySnapshot,
  type TurboBranchTier,
} from '../types/contracts';

const isTauri = (): boolean => typeof window !== 'undefined' && '__TAURI_INTERNALS__' in window;
let wallpaperPromise: Promise<string | null> | null = null;

const STATIC_BACKGROUNDS: BackgroundAssetDescriptor[] = [
  { sceneId: 'office_orbital_focus', displayName: '星轨聚焦', mode: 'office', variant: 0, accentHex: '#38a8ff', kind: 'staticPlate', assetPath: 'ModeScenes/office_orbital_focus/plate-16x10.png' },
  { sceneId: 'office_constellation_flow', displayName: '星图流线', mode: 'office', variant: 1, accentHex: '#4ca8ff', kind: 'staticPlate', assetPath: 'ModeScenes/office_constellation_flow/plate-16x10.png' },
  { sceneId: 'game_volumetric_cloud', displayName: '炽焰星云', mode: 'gaming', variant: 0, accentHex: '#ff7a18', kind: 'staticPlate', assetPath: 'ModeScenes/game_volumetric_cloud/plate-16x10.png' },
  { sceneId: 'game_facet_arena', displayName: '琥珀晶面', mode: 'gaming', variant: 1, accentHex: '#ffaa2b', kind: 'staticPlate', assetPath: 'ModeScenes/game_facet_arena/plate-16x10.png' },
  { sceneId: 'turbo_digital_fault_planes', displayName: '红光断层', mode: 'turbo', variant: 0, accentHex: '#ff1e32', kind: 'staticPlate', assetPath: 'ModeScenes/turbo_digital_fault_planes/plate-16x10.png' },
  { sceneId: 'turbo_hex_pressure_cells', displayName: '猩红蜂巢', mode: 'turbo', variant: 1, accentHex: '#ff1a2e', kind: 'staticPlate', assetPath: 'ModeScenes/turbo_hex_pressure_cells/plate-16x10.png' },
  { sceneId: 'custom_preset_1_graphite_strata', displayName: '石墨层岩', mode: 'custom1', variant: 0, accentHex: '#cbd5e1', kind: 'staticPlate', assetPath: 'ModeScenes/custom_preset_1_graphite_strata/plate-16x10.png' },
  { sceneId: 'custom_preset_2_liquid_jade', displayName: '液态翡翠', mode: 'custom2', variant: 0, accentHex: '#2ee89a', kind: 'staticPlate', assetPath: 'ModeScenes/custom_preset_2_liquid_jade/plate-16x10.png' },
  { sceneId: 'custom_preset_3_purple_filaments', displayName: '极光紫丝', mode: 'custom3', variant: 0, accentHex: '#b666ff', kind: 'staticPlate', assetPath: 'ModeScenes/custom_preset_3_purple_filaments/plate-16x10.png' },
];

const recommendedCurve = (bias: number) => [
  { tempC: 40, dutyPercent: Math.max(0, Math.min(100, 22 + bias)) },
  { tempC: 55, dutyPercent: Math.max(0, Math.min(100, 36 + bias)) },
  { tempC: 68, dutyPercent: Math.max(0, Math.min(100, 54 + bias)) },
  { tempC: 78, dutyPercent: Math.max(0, Math.min(100, 72 + bias)) },
  { tempC: 88, dutyPercent: Math.max(0, Math.min(100, 92 + bias)) },
];

function makeDefaultPresets(): PresetCatalogState {
  const mk = (
    mode: ControlModeId,
    slot: number,
    name: string,
    hw: ModePreset['hardwareMode'],
    tier: TurboBranchTier | null,
    spl: number,
    sppt: number,
    tempLimitC: number,
    boostPolicy: ModePreset['cpu']['boostPolicy'],
    co: number,
    gpuW: number,
    mux: ModePreset['gpu']['muxMode'],
    bias: number,
    colorHex: string,
    highRefresh: boolean,
  ): ModePreset => ({
    key: { mode, slot },
    name,
    hardwareMode: hw,
    turboTier: tier,
    cpu: { splWatts: spl, spptWatts: sppt, tempLimitC, boostPolicy, pboScalar: 1, allCoreCurve: co, perCoreCurve: Array(8).fill(co) },
    gpu: { muxMode: mux, coreOffsetMhz: 0, memOffsetMhz: 0, powerLimitW: gpuW, coreClockCapMhz: null },
    fan: { mode: tier === 'extreme' ? 'curve' : 'auto', fixedDutyPercent: 60, maxRpm: null, fixedRpm: null, cpuCurve: recommendedCurve(bias), gpuCurve: recommendedCurve(bias) },
    lighting: { effect: 'static', colorHex, brightnessPercent: 80, lidLogoEnabled: true, followModeAccent: true },
    preferHighRefresh: highRefresh,
  });

  const presets: Record<string, ModePreset> = {
    'Office:1': mk('office', 1, '极静续航', 'quiet', null, 35, 45, 78, 'disabled', 0, 50, 'hybrid', -18, '#38a8ff', false),
    'Office:2': mk('office', 2, '办公静音', 'quiet', null, 45, 55, 82, 'disabled', 0, 55, 'hybrid', -12, '#38a8ff', false),
    'Office:3': mk('office', 3, '轻快办公', 'quiet', null, 55, 65, 85, 'efficient', 0, 75, 'hybrid', -6, '#38a8ff', true),
    'Gaming:1': mk('gaming', 1, '低温游戏', 'balanced', null, 70, 90, 88, 'efficient', -8, 105, 'hybrid', -4, '#ff7a18', true),
    'Gaming:2': mk('gaming', 2, '游戏均衡', 'balanced', null, 85, 105, 92, 'efficient', -10, 120, 'hybrid', 0, '#ff7a18', true),
    'Gaming:3': mk('gaming', 3, '满血游戏', 'balanced', null, 100, 120, 94, 'aggressive', -12, 135, 'hybrid', 6, '#ff7a18', true),
    'Turbo:1': mk('turbo', 1, '静音狂飙', 'turbo', 'quiet', 95, 115, 94, 'efficient', -12, 130, 'hybrid', -4, '#ff3b4a', true),
    'Turbo:2': mk('turbo', 2, '默认狂飙', 'turbo', 'standard', 108, 128, 95, 'aggressive', -13, 140, 'hybrid', 4, '#ff2438', true),
    'Turbo:3': mk('turbo', 3, '极限狂飙', 'turbo', 'extreme', 120, 140, 96, 'aggressive', -15, 150, 'discrete', 12, '#ff1a2e', true),
    'Custom1:1': mk('custom1', 1, '静音创作者', 'quiet', null, 55, 70, 86, 'efficient', -8, 75, 'hybrid', -8, '#cbd5e1', false),
    'Custom1:2': mk('custom1', 2, '影像剪辑', 'quiet', null, 75, 95, 90, 'efficient', -10, 105, 'hybrid', -2, '#cbd5e1', true),
    'Custom1:3': mk('custom1', 3, '低温长续航', 'quiet', null, 42, 52, 80, 'disabled', -4, 55, 'hybrid', -14, '#cbd5e1', false),
    'Custom2:1': mk('custom2', 1, '轻载均衡', 'balanced', null, 70, 90, 88, 'efficient', -10, 100, 'hybrid', -4, '#2ee89a', true),
    'Custom2:2': mk('custom2', 2, '平衡高能', 'balanced', null, 90, 110, 92, 'efficient', -12, 125, 'hybrid', 0, '#2ee89a', true),
    'Custom2:3': mk('custom2', 3, '渲染加速', 'balanced', null, 105, 125, 94, 'aggressive', -14, 140, 'hybrid', 6, '#2ee89a', true),
    'Custom3:1': mk('custom3', 1, '电竞低延迟', 'turbo', null, 95, 115, 93, 'aggressive', -12, 130, 'hybrid', 2, '#b666ff', true),
    'Custom3:2': mk('custom3', 2, '强效散热', 'turbo', null, 108, 128, 92, 'aggressive', -14, 140, 'hybrid', 8, '#b666ff', true),
    'Custom3:3': mk('custom3', 3, '极客释放', 'turbo', null, 115, 135, 95, 'aggressive', -15, 145, 'discrete', 8, '#b666ff', true),
  };
  return { revision: 1, presets };
}

const sim = {
  activeMode: 'office' as ControlModeId,
  activePresetSlot: 2,
  turboTier: 'standard' as TurboBranchTier,
  strongCooling: false,
  activeFanPlan: {
    mode: 'auto',
    fixedDutyPercent: 60,
    maxRpm: null,
    fixedRpm: 3000,
    cpuCurve: recommendedCurve(0),
    gpuCurve: recommendedCurve(0),
  } as FanPlan,
  tick: 0,
  quickSettings: {
    values: {
      wifi: true,
      bluetooth: true,
      fnLock: false,
      winKeyLock: false,
      touchpad: true,
      lidLogo: true,
      strongCooling: false,
      micMute: false,
      keepAwake: false,
      osdEnabled: true,
      highRefresh: true,
      autoSchedule: false,
      keyboardBacklight: true,
    },
  } as QuickSettingsState,
  presetCatalog: makeDefaultPresets(),
  automationConfig: {
    enabled: false,
    strategy: 'balanced',
    acDefaultMode: 'gaming',
    dcDefaultMode: 'office',
    thermal: { highTempC: 82, lowTempC: 68, dwellSecs: 6, emaAlpha: 0.25 },
    appRules: [
      { exeName: 'Cyberpunk2077.exe', targetMode: 'turbo', enabled: true },
      { exeName: 'GenshinImpact.exe', targetMode: 'gaming', enabled: true },
    ],
  } as AutomationConfig,
  manualOverride: false,
  windowsPowerMode: 'balanced' as 'efficiency' | 'balanced' | 'performance',
  currentMuxMode: 'hybrid' as MuxMode,
  appSettings: {
    startup: false,
    rememberSize: true,
    keepOnExit: true,
    trayTheme: 'dark' as 'dark' | 'light',
    autoRefreshOnPower: true,
    closeBehavior: 'destroy' as 'destroy' | 'hide' | 'exit',
    windowWidth: null,
    windowHeight: null,
  } as AppSettings,
};

function sampleSimTelemetry(): TelemetrySnapshot {
  sim.tick += 1;
  const w = Math.sin(sim.tick * 0.45);
  const baseCpu = sim.activeMode === 'turbo' ? 68 : sim.activeMode === 'gaming' ? 61 : 49;
  const baseGpu = sim.activeMode === 'turbo' ? 56 : sim.activeMode === 'gaming' ? 52 : 44;
  const fan = sim.strongCooling ? 5200 : Math.round(1850 + baseCpu * 22 + w * 45);
  return {
    capturedAtUtc: `unix:${Math.floor(Date.now() / 1000)}`,
    cpuTempC: Math.round((baseCpu + w * 2.4) * 10) / 10,
    cpuUsagePercent: Math.round((22 + Math.abs(w) * 14) * 10) / 10,
    cpuFreqMhz: sim.activeMode === 'office' ? 2450 : 4420,
    cpuPackagePowerW: Math.round((sim.activeMode === 'office' ? 18 : 54 + w * 8) * 10) / 10,
    gpuTempC: Math.round((baseGpu + w * 1.6) * 10) / 10,
    gpuUsagePercent: Math.round((sim.activeMode === 'office' ? 2 : 16 + Math.abs(w) * 10) * 10) / 10,
    gpuPowerW: Math.round((15.2 + Math.abs(w) * 4.5) * 10) / 10,
    gpuVramUsedMb: 3341,
    gpuVramTotalMb: 8188,
    gpuCoreClockMhz: 1980,
    ramUsedMb: 15332,
    ramTotalMb: 31924,
    diskUsagePercent: 87.5,
    batteryPercent: 95,
    acPowerConnected: true,
    batteryHealthPercent: 98.4,
    batteryDesignMwh: 80000,
    batteryFullMwh: 78720,
    cpuFanRpm: fan,
    gpuFanRpm: fan + 75,
    activeMode: sim.activeMode,
    strongCoolingActive: sim.strongCooling,
    refreshRateHz: sim.quickSettings.values.highRefresh ? 240 : 60,
    cpuName: 'AMD Ryzen 7 7745HX',
    gpuName: 'NVIDIA GeForce RTX 4070 Laptop GPU',
    cpuLogicalCores: 16,
    gpuVoltageMv: sim.activeMode === 'turbo' ? 995 : sim.activeMode === 'gaming' ? 910 : 725,
    gpuPstate: sim.activeMode === 'office' ? 'P8' : 'P0',
    systemDriveUsedGb: 248.6,
    systemDriveTotalGb: 476.0,
    allDrivesUsedGb: 834.2,
    allDrivesTotalGb: 1407.5,
    deviceModel: 'MECHREVO 蛟龙 16 Pro',
  };
}

export const bridge = {
  isTauri,
  async getBootstrap(): Promise<BootstrapPayload> {
    if (isTauri()) return invoke<BootstrapPayload>('get_bootstrap');
    return {
      activeMode: sim.activeMode,
      activePresetSlot: sim.activePresetSlot,
      turboTier: sim.turboTier,
      strongCoolingActive: sim.strongCooling,
      activeFanPlan: sim.activeFanPlan,
      telemetry: sampleSimTelemetry(),
      quickSettings: { values: { ...sim.quickSettings.values } },
      presetCatalog: sim.presetCatalog,
      automationConfig: sim.automationConfig,
      automationStatus: {
        enabled: sim.automationConfig.enabled,
        strategy: sim.automationConfig.strategy,
        manualOverrideActive: sim.manualOverride,
        lastDecision: {
          recommendedMode: sim.activeMode,
          shouldSwitch: false,
          reason: sim.automationConfig.enabled ? '插电供电默认策略' : '自动调度未开启',
          filteredCpuTempC: 51.4,
          filteredGpuTempC: 45.2,
        },
      },
      backgrounds: STATIC_BACKGROUNDS,
      recoveryNote: null,
      appVersion: '2.0.0-alpha.1',
      backendMode: '本地预览模式',
      serviceConnected: true,
      serviceError: null,
      boardProduct: 'MRID6-23',
      biosVersion: 'PREVIEW',
      currentMuxMode: sim.currentMuxMode,
      cpuReadback: null,
      gpuReadback: null,
      supportedRefreshRates: [60, 165, 240],
      windowsPowerMode: sim.windowsPowerMode,
      appSettings: { ...sim.appSettings },
    };
  },
  async reconnectService(): Promise<BootstrapPayload> {
    if (isTauri()) return invoke<BootstrapPayload>('reconnect_service');
    return bridge.getBootstrap();
  },
  async updateAppSettings(settings: AppSettings): Promise<AppSettings> {
    if (isTauri()) return invoke<AppSettings>('update_app_settings', { settings });
    sim.appSettings = { ...settings };
    return { ...sim.appSettings };
  },
  async setDisplayRefreshRate(hz: number): Promise<number> {
    if (isTauri()) return invoke<number>('set_display_refresh_rate', { hz });
    sim.quickSettings.values.highRefresh = hz >= 120;
    return hz;
  },
  async setWindowsPowerMode(
    mode: 'efficiency' | 'balanced' | 'performance',
  ): Promise<'efficiency' | 'balanced' | 'performance'> {
    if (isTauri()) return invoke<'efficiency' | 'balanced' | 'performance'>('set_windows_power_mode', { mode });
    sim.windowsPowerMode = mode;
    return mode;
  },
  async setMuxMode(mode: MuxMode): Promise<void> {
    if (isTauri()) {
      await invoke('set_mux_mode', { mode });
      return;
    }
    sim.currentMuxMode = mode;
  },
  async turnOffDisplay(): Promise<void> {
    if (isTauri()) await invoke('turn_off_display');
  },
  async submitCpuSmuLimit(field: string, value: number): Promise<void> {
    if (isTauri()) await invoke('submit_cpu_smu_limit', { field, value });
  },
  async applyAdvancedCpuLimits(limits: Record<string, unknown>): Promise<void> {
    if (isTauri()) await invoke('apply_advanced_cpu_limits', { limits });
  },
  async setGpuFrequencyLimit(megahertz: number | null): Promise<void> {
    if (isTauri()) await invoke('set_gpu_frequency_limit', { megahertz });
  },
  async setGpuVoltageBoost(expectedPercent: number, percent: number): Promise<void> {
    if (isTauri()) await invoke('set_gpu_voltage_boost', { expectedPercent, percent });
  },
  async setGpuVoltageLock(millivolts: number): Promise<void> {
    if (isTauri()) await invoke('set_gpu_voltage_lock', { millivolts });
  },
  async resetGpuVfCurve(): Promise<void> {
    if (isTauri()) await invoke('reset_gpu_vf_curve');
  },
  async getTelemetry(): Promise<TelemetrySnapshot> {
    if (isTauri()) return invoke<TelemetrySnapshot>('get_telemetry');
    return sampleSimTelemetry();
  },
  async setMode(mode: ControlModeId): Promise<void> {
    if (isTauri()) {
      await invoke('set_mode', { logicalMode: mode });
      return;
    }
    sim.activeMode = mode;
    sim.activePresetSlot = mode === 'turbo' ? (sim.turboTier === 'quiet' ? 1 : sim.turboTier === 'extreme' ? 3 : 2) : mode === 'custom1' ? 1 : mode === 'custom3' ? 3 : 2;
    sim.manualOverride = true;
  },
  async applyPresetSlot(mode: ControlModeId, slot: number): Promise<void> {
    if (isTauri()) {
      await invoke('apply_preset_slot', { mode, slot });
      return;
    }
    sim.activeMode = mode;
    sim.activePresetSlot = Math.max(1, Math.min(3, slot));
    if (mode === 'turbo') {
      sim.turboTier = slot === 1 ? 'quiet' : slot === 3 ? 'extreme' : 'standard';
    }
    sim.manualOverride = true;
  },
  async applyTurboBranch(tier: TurboBranchTier): Promise<void> {
    if (isTauri()) {
      await invoke('apply_turbo_branch', { tier });
      return;
    }
    sim.activeMode = 'turbo';
    sim.turboTier = tier;
    sim.activePresetSlot = tier === 'quiet' ? 1 : tier === 'extreme' ? 3 : 2;
    sim.manualOverride = true;
  },
  async setStrongCooling(enabled: boolean): Promise<void> {
    if (isTauri()) {
      await invoke('set_strong_cooling', { enabled });
      return;
    }
    sim.strongCooling = enabled;
    sim.activeFanPlan = { ...sim.activeFanPlan, mode: enabled ? 'strongCooling' : 'auto' };
    sim.quickSettings.values.strongCooling = enabled;
    sim.manualOverride = enabled;
  },
  async applyFanPlan(plan: FanPlan): Promise<void> {
    if (isTauri()) {
      await invoke('apply_fan_plan', { plan });
      return;
    }
    sim.activeFanPlan = plan;
    sim.strongCooling = plan.mode === 'strongCooling';
    sim.quickSettings.values.strongCooling = sim.strongCooling;
  },
  async applyCpuTuning(plan: CpuTuningPlan): Promise<void> {
    if (isTauri()) await invoke('apply_cpu_tuning', { plan });
  },
  async applyGpuTuning(plan: GpuTuningPlan): Promise<void> {
    if (isTauri()) await invoke('apply_gpu_tuning', { plan });
  },
  async applyLighting(plan: KeyboardLightingPlan): Promise<void> {
    if (isTauri()) {
      await invoke('apply_lighting', { plan });
      return;
    }
    sim.quickSettings.values.lidLogo = plan.lidLogoEnabled;
  },
  async setQuickSetting(key: QuickSettingKey, enabled: boolean): Promise<QuickSettingsState> {
    if (isTauri()) return invoke<QuickSettingsState>('set_quick_setting', { key, enabled });
    sim.quickSettings.values[key] = enabled;
    if (key === 'strongCooling') sim.strongCooling = enabled;
    if (key === 'autoSchedule') sim.automationConfig.enabled = enabled;
    return { values: { ...sim.quickSettings.values } };
  },
  async savePreset(preset: ModePreset): Promise<PresetCatalogState> {
    if (isTauri()) return invoke<PresetCatalogState>('save_preset', { preset });
    const k = `${preset.key.mode[0].toUpperCase()}${preset.key.mode.slice(1)}:${preset.key.slot}`;
    sim.presetCatalog = {
      revision: sim.presetCatalog.revision + 1,
      presets: { ...sim.presetCatalog.presets, [k]: preset },
    };
    return sim.presetCatalog;
  },
  async updateAutomation(config: AutomationConfig): Promise<void> {
    if (isTauri()) {
      await invoke('update_automation', { config });
      return;
    }
    sim.automationConfig = config;
    sim.quickSettings.values.autoSchedule = config.enabled;
  },
  async releaseManualOverride(): Promise<void> {
    if (isTauri()) {
      await invoke('release_manual_override');
      return;
    }
    sim.manualOverride = false;
  },
  async windowMinimize(): Promise<void> {
    if (isTauri()) await invoke('window_minimize');
  },
  async windowToggleMaximize(): Promise<void> {
    if (isTauri()) await invoke('window_toggle_maximize');
  },
  async windowCloseToTray(): Promise<void> {
    if (isTauri()) await invoke('window_close_to_tray');
  },
  async setCloseBehavior(behavior: 'destroy' | 'hide' | 'exit'): Promise<void> {
    if (isTauri()) await invoke('set_close_behavior', { behavior });
  },
  async openMainPage(page: string): Promise<void> {
    if (isTauri()) await invoke('open_main_page', { page });
  },
  async hideQuickConsole(): Promise<void> {
    if (isTauri()) await invoke('hide_quick_console');
  },
  getDesktopWallpaperDataUrl(): Promise<string | null> {
    if (!isTauri()) return Promise.resolve(null);
    if (!wallpaperPromise) {
      wallpaperPromise = invoke<string | null>('get_desktop_wallpaper_data_url').catch(() => null);
    }
    return wallpaperPromise;
  },
  async exportDiagnosticsJson(): Promise<string> {
    if (isTauri()) return invoke<string>('export_diagnostics_json');
    return JSON.stringify(
      {
        app: 'XISURA 蛟龙控制台',
        version: '2.0.0-alpha.1',
        backendMode: '本地预览模式',
        activeMode: sim.activeMode,
        turboTier: sim.turboTier,
        strongCoolingActive: sim.strongCooling,
        telemetry: sampleSimTelemetry(),
        presetCatalogRevision: sim.presetCatalog.revision,
      },
      null,
      2,
    );
  },
};
