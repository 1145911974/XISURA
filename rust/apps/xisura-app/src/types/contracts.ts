export type PerformanceMode = 'quiet' | 'balanced' | 'turbo' | 'custom';
export type ControlModeId = 'office' | 'gaming' | 'turbo' | 'custom1' | 'custom2' | 'custom3';
export type TurboBranchTier = 'quiet' | 'standard' | 'extreme';
export type ControlPageId = 'home' | 'performance' | 'gpu' | 'fan' | 'lighting' | 'automation' | 'settings';
export type FanControlMode = 'auto' | 'fixed' | 'curve' | 'strongCooling';
export type CpuBoostPolicy = 'disabled' | 'efficient' | 'aggressive';
export type MuxMode = 'hybrid' | 'discrete' | 'integrated';
export type KeyboardEffect = 'static' | 'breathing' | 'wave' | 'off';
export type AutomationStrategy = 'quietFirst' | 'balanced' | 'performanceFirst';

export type QuickSettingKey =
  | 'wifi'
  | 'bluetooth'
  | 'fnLock'
  | 'winKeyLock'
  | 'touchpad'
  | 'lidLogo'
  | 'strongCooling'
  | 'micMute'
  | 'keepAwake'
  | 'osdEnabled'
  | 'highRefresh'
  | 'autoSchedule'
  | 'keyboardBacklight';

export interface BackgroundAssetDescriptor {
  sceneId: string;
  displayName: string;
  mode: ControlModeId;
  variant: number;
  accentHex: string;
  kind: 'staticPlate' | 'proceduralReserved';
  assetPath: string;
}

export interface TelemetrySnapshot {
  capturedAtUtc: string;
  cpuTempC: number | null;
  cpuUsagePercent: number | null;
  cpuFreqMhz: number | null;
  cpuPackagePowerW: number | null;
  gpuTempC: number | null;
  gpuUsagePercent: number | null;
  gpuPowerW: number | null;
  gpuVramUsedMb: number | null;
  gpuVramTotalMb: number | null;
  gpuCoreClockMhz: number | null;
  ramUsedMb: number | null;
  ramTotalMb: number | null;
  diskUsagePercent: number | null;
  batteryPercent: number | null;
  acPowerConnected: boolean | null;
  batteryHealthPercent: number | null;
  batteryDesignMwh: number | null;
  batteryFullMwh: number | null;
  cpuFanRpm: number | null;
  gpuFanRpm: number | null;
  activeMode: ControlModeId | null;
  strongCoolingActive: boolean | null;
  refreshRateHz: number | null;
  cpuName?: string | null;
  gpuName?: string | null;
  cpuLogicalCores?: number | null;
  gpuVoltageMv?: number | null;
  gpuPstate?: string | null;
  systemDriveUsedGb?: number | null;
  systemDriveTotalGb?: number | null;
  allDrivesUsedGb?: number | null;
  allDrivesTotalGb?: number | null;
  deviceModel?: string | null;
}

export interface FanCurvePoint {
  tempC: number;
  dutyPercent: number;
}

export interface FanPlan {
  mode: FanControlMode;
  fixedDutyPercent: number;
  maxRpm?: number | null;
  fixedRpm?: number | null;
  cpuCurve: FanCurvePoint[];
  gpuCurve: FanCurvePoint[];
}

export interface CpuTuningPlan {
  splWatts: number;
  spptWatts: number;
  tempLimitC: number;
  boostPolicy: CpuBoostPolicy;
  pboScalar: number;
  allCoreCurve: number;
  perCoreCurve: number[];
}

export interface GpuTuningPlan {
  muxMode: MuxMode;
  coreOffsetMhz: number;
  memOffsetMhz: number;
  powerLimitW: number;
  coreClockCapMhz: number | null;
}

export interface KeyboardLightingPlan {
  effect: KeyboardEffect;
  colorHex: string;
  brightnessPercent: number;
  lidLogoEnabled: boolean;
  followModeAccent: boolean;
}

export interface QuickSettingsState {
  values: Record<QuickSettingKey, boolean>;
}

export interface ModePreset {
  key: { mode: ControlModeId; slot: number };
  name: string;
  hardwareMode: PerformanceMode;
  turboTier: TurboBranchTier | null;
  cpu: CpuTuningPlan;
  gpu: GpuTuningPlan;
  fan: FanPlan;
  lighting: KeyboardLightingPlan;
  preferHighRefresh: boolean;
}

export interface PresetCatalogState {
  revision: number;
  presets: Record<string, ModePreset>;
}

export interface AppProfileRule {
  exeName: string;
  targetMode: ControlModeId;
  enabled: boolean;
}

export interface ThermalHysteresisConfig {
  highTempC: number;
  lowTempC: number;
  dwellSecs: number;
  emaAlpha: number;
}

export interface AutomationConfig {
  enabled: boolean;
  strategy: AutomationStrategy;
  acDefaultMode: ControlModeId;
  dcDefaultMode: ControlModeId;
  thermal: ThermalHysteresisConfig;
  appRules: AppProfileRule[];
}

export interface AutomationDecision {
  recommendedMode: ControlModeId;
  shouldSwitch: boolean;
  reason: string;
  filteredCpuTempC: number | null;
  filteredGpuTempC: number | null;
}

export interface AutomationStatus {
  enabled: boolean;
  strategy: AutomationStrategy;
  manualOverrideActive: boolean;
  lastDecision: AutomationDecision | null;
}

export interface AppSettings {
  startup: boolean;
  rememberSize: boolean;
  keepOnExit: boolean;
  trayTheme: 'dark' | 'light';
  autoRefreshOnPower: boolean;
  closeBehavior: 'destroy' | 'hide' | 'exit';
  windowWidth?: number | null;
  windowHeight?: number | null;
}

export interface LiveCpuReadback {
  temperatureLimitC?: number | null;
  splWatts?: number | null;
  spptWatts?: number | null;
  maxFrequencyMhz?: number | null;
  acMaxFrequencyMhz?: number | null;
  dcMaxFrequencyMhz?: number | null;
  boostEnabled?: boolean | null;
  enabledCoreCount?: number | null;
  installedLogicalProcessors?: number | null;
  negativeCurveOptimizer?: number | null;
  pboScalar?: number | null;
  perCoreCurveOptimizer?: Record<string, number> | null;
  stapmWatts?: number | null;
  fastPptWatts?: number | null;
  slowPptWatts?: number | null;
  pptWatts?: number | null;
  vrmCurrentMa?: number | null;
  tdcCurrentMa?: number | null;
  edcCurrentMa?: number | null;
  mp1TemperatureC?: number | null;
  rsmuTemperatureC?: number | null;
}

export interface LiveGpuReadback {
  powerMinW?: number | null;
  powerMaxW?: number | null;
  powerSubmittedW?: number | null;
  clockMinMhz?: number | null;
  clockMaxMhz?: number | null;
  clockSubmittedMhz?: number | null;
  coreOffsetMhz?: number | null;
  memOffsetMhz?: number | null;
  voltageBoostPercent?: number | null;
  vfNodeCount: number;
}

export interface BootstrapPayload {
  activeMode: ControlModeId;
  activePresetSlot?: number;
  turboTier: TurboBranchTier;
  strongCoolingActive: boolean;
  activeFanPlan?: FanPlan;
  telemetry: TelemetrySnapshot;
  quickSettings: QuickSettingsState;
  presetCatalog: PresetCatalogState;
  automationConfig: AutomationConfig;
  automationStatus: AutomationStatus;
  backgrounds: BackgroundAssetDescriptor[];
  recoveryNote: string | null;
  appVersion: string;
  backendMode: string;
  serviceConnected?: boolean;
  serviceError?: string | null;
  boardProduct?: string | null;
  biosVersion?: string | null;
  currentMuxMode?: MuxMode;
  cpuReadback?: LiveCpuReadback | null;
  gpuReadback?: LiveGpuReadback | null;
  supportedRefreshRates?: number[];
  windowsPowerMode?: 'efficiency' | 'balanced' | 'performance';
  appSettings?: AppSettings;
}

export const MODE_META: Record<
  ControlModeId,
  { label: string; accent: string; rgb: string; hw: PerformanceMode; defaultSlot: number }
> = {
  office: { label: '办公', accent: '#38a8ff', rgb: '56, 168, 255', hw: 'quiet', defaultSlot: 2 },
  gaming: { label: '游戏', accent: '#ff7a18', rgb: '255, 122, 24', hw: 'balanced', defaultSlot: 2 },
  turbo: { label: '狂飙', accent: '#ff2438', rgb: '255, 36, 56', hw: 'turbo', defaultSlot: 2 },
  custom1: { label: '自定义 1', accent: '#cbd5e1', rgb: '203, 213, 225', hw: 'quiet', defaultSlot: 1 },
  custom2: { label: '自定义 2', accent: '#2ee89a', rgb: '46, 232, 154', hw: 'balanced', defaultSlot: 2 },
  custom3: { label: '自定义 3', accent: '#b666ff', rgb: '182, 102, 255', hw: 'turbo', defaultSlot: 3 },
};
