import { useEffect, useRef, useState } from 'react';
import { flushSync } from 'react-dom';
import { listen } from '@tauri-apps/api/event';
import { MorphIcon } from 'morphicons/react';
import {
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  ExternalLink,
  MonitorOff,
  Moon,
  Plus,
  Settings,
  Sun,
  X,
} from 'lucide';
import { bridge } from '../api/bridge';
import {
  MODE_META,
  type AutomationStrategy,
  type BootstrapPayload,
  type ControlModeId,
  type FanPlan,
  type QuickSettingKey,
} from '../types/contracts';
import { KineticIcon, type KineticIconName } from './KineticIcon';
import { ALL_QUICK_KEYS, QUICK_META } from './QuickMenuEditorModal';

const WAVE_LOGO_BY_MODE: Record<ControlModeId, string> = {
  office: './Brand/JiaolongCOffice-Home.svg',
  gaming: './Brand/JiaolongCGaming-Home.svg',
  turbo: './Brand/JiaolongCTurbo-Home.svg',
  custom1: './Brand/JiaolongCCustom1-Home.svg',
  custom2: './Brand/JiaolongCCustom2-Home.svg',
  custom3: './Brand/JiaolongCCustom3-Home.svg',
};

const LIGHT_ACCENT: Record<ControlModeId, { hex: string; deep: string; rgb: string }> = {
  office: { hex: '#1A73E8', deep: '#1558B0', rgb: '26, 115, 232' },
  gaming: { hex: '#EA580C', deep: '#C2410C', rgb: '234, 88, 12' },
  turbo: { hex: '#E11D48', deep: '#BE123C', rgb: '225, 29, 72' },
  custom1: { hex: '#475569', deep: '#334155', rgb: '71, 85, 105' },
  custom2: { hex: '#059669', deep: '#047857', rgb: '5, 150, 105' },
  custom3: { hex: '#7C3AED', deep: '#6D28D9', rgb: '124, 58, 237' },
};

const MODE_ICON: Record<ControlModeId, KineticIconName> = {
  office: 'mode-office',
  gaming: 'mode-gaming',
  turbo: 'mode-turbo',
  custom1: 'mode-custom1',
  custom2: 'mode-custom2',
  custom3: 'mode-custom3',
};

const STRATEGY_META: Array<{ id: AutomationStrategy; label: string; desc: string }> = [
  { id: 'quietFirst', label: '安静优先', desc: '延迟升档 · 优先低噪声运行' },
  { id: 'balanced', label: '均衡自适应', desc: '温度与响应速度平衡调度' },
  { id: 'performanceFirst', label: '响应优先', desc: '积极升档 · 减少负载瞬态延迟' },
];

const QUICK_KEYS_DEFAULT: QuickSettingKey[] = [
  'wifi',
  'bluetooth',
  'fnLock',
  'winKeyLock',
  'touchpad',
  'lidLogo',
];

const TRAY_QUICK_STORAGE_KEY = 'xisura.trayQuickMenu.visible.v1';
const QUICK_STORAGE_KEY = 'xisura.quickMenu.visible.v2';
const THEME_STORAGE_KEY = 'xisura.trayConsole.theme';
const RPM_MIN = 1800;
const RPM_MAX = 5800;
const RPM_STEP = 100;

function catalogKey(mode: ControlModeId, slot: number): string {
  return `${mode[0].toUpperCase()}${mode.slice(1)}:${slot}`;
}

function loadQuickKeys(): QuickSettingKey[] {
  try {
    const raw =
      window.localStorage.getItem(TRAY_QUICK_STORAGE_KEY) ??
      window.localStorage.getItem(QUICK_STORAGE_KEY);
    if (!raw) return QUICK_KEYS_DEFAULT;
    const parsed = JSON.parse(raw) as unknown;
    if (!Array.isArray(parsed)) return QUICK_KEYS_DEFAULT;
    const valid = parsed.filter((k): k is QuickSettingKey => k in QUICK_META);
    return valid.length ? valid.slice(0, 6) : QUICK_KEYS_DEFAULT;
  } catch {
    return QUICK_KEYS_DEFAULT;
  }
}

function loadInitialLightTheme(): boolean {
  try {
    const qp = new URLSearchParams(window.location.search).get('theme');
    if (qp === 'light') return true;
    if (qp === 'dark') return false;
    return window.localStorage.getItem(THEME_STORAGE_KEY) === 'light';
  } catch {
    return false;
  }
}

function loadInitialOverlay(): 'none' | 'modes' | 'presets' | 'strategies' | 'quick-edit' {
  try {
    const ov = new URLSearchParams(window.location.search).get('overlay');
    if (ov === 'modes' || ov === 'presets' || ov === 'strategies' || ov === 'quick-edit') return ov;
  } catch {
    // ignore
  }
  return 'none';
}

function loadInitialFanTab(): 'auto' | 'fixed' | 'curve' | 'strong' | null {
  try {
    const ft = new URLSearchParams(window.location.search).get('fanTab');
    if (ft === 'auto' || ft === 'fixed' || ft === 'curve' || ft === 'strong') return ft;
  } catch {
    // ignore
  }
  return null;
}

const CURVE_PRESETS: Record<
  'quiet' | 'balanced' | 'aggressive',
  { label: string; points: Array<{ tempC: number; dutyPercent: number }> }
> = {
  quiet: {
    label: '静音',
    points: [
      { tempC: 40, dutyPercent: 14 },
      { tempC: 55, dutyPercent: 26 },
      { tempC: 68, dutyPercent: 44 },
      { tempC: 78, dutyPercent: 62 },
      { tempC: 88, dutyPercent: 82 },
    ],
  },
  balanced: {
    label: '均衡',
    points: [
      { tempC: 40, dutyPercent: 22 },
      { tempC: 55, dutyPercent: 36 },
      { tempC: 68, dutyPercent: 54 },
      { tempC: 78, dutyPercent: 72 },
      { tempC: 88, dutyPercent: 92 },
    ],
  },
  aggressive: {
    label: '激进',
    points: [
      { tempC: 40, dutyPercent: 32 },
      { tempC: 55, dutyPercent: 46 },
      { tempC: 68, dutyPercent: 64 },
      { tempC: 78, dutyPercent: 82 },
      { tempC: 88, dutyPercent: 100 },
    ],
  },
};

/**
 * Compact Tray Quick Console (368 × 496):
 * - Flat hairline-separated layout (zero box-in-box nesting).
 * - Native Windows 11 DWM rounded corners (flush edge-to-edge inside Tauri).
 * - Circular View Transition ripple expanding outward from the Sun/Moon toggle button.
 * - Direct inline full Fan Control (EC 自动 + 上限, 固定转速, 强冷全速) with auto-apply on release.
 * - Exact C++终版 two-step Mode → 3-Preset drill-down picker + Adaptive Strategy picker.
 */
export function TrayQuickConsole() {
  const [boot, setBoot] = useState<BootstrapPayload | null>(null);
  const [lightTheme, setLightTheme] = useState<boolean>(loadInitialLightTheme);
  const [powerLabel, setPowerLabel] = useState<'能效' | '平衡' | '性能'>('平衡');
  const [overlay, setOverlay] = useState<'none' | 'modes' | 'presets' | 'strategies' | 'quick-edit'>(loadInitialOverlay);
  const [browsingMode, setBrowsingMode] = useState<ControlModeId>('office');
  const [quickKeys, setQuickKeys] = useState<QuickSettingKey[]>(loadQuickKeys);
  const [editDraft, setEditDraft] = useState<QuickSettingKey[]>(loadQuickKeys);
  const [dragKey, setDragKey] = useState<QuickSettingKey | null>(null);
  const [dropIdx, setDropIdx] = useState<number | null>(null);
  const [ghostPos, setGhostPos] = useState<{ x: number; y: number } | null>(null);
  const grabOffsetRef = useRef<{ dx: number; dy: number }>({ dx: 0, dy: 0 });
  const editGridRef = useRef<HTMLDivElement | null>(null);

  const [fanTab, setFanTab] = useState<'auto' | 'fixed' | 'curve' | 'strong'>(() => loadInitialFanTab() ?? 'auto');
  const [curveProfile, setCurveProfile] = useState<'quiet' | 'balanced' | 'aggressive'>('balanced');
  const [autoCeilingEnabled, setAutoCeilingEnabled] = useState<boolean>(false);
  const [autoCeilingRpm, setAutoCeilingRpm] = useState<number>(4800);
  const [fixedRpm, setFixedRpm] = useState<number>(3200);

  const themeBtnRef = useRef<HTMLButtonElement | null>(null);
  const fanInitRef = useRef(false);

  const syncAccentVars = (mode: ControlModeId, isLight: boolean) => {
    const acc = isLight ? LIGHT_ACCENT[mode] : { hex: MODE_META[mode].accent, rgb: MODE_META[mode].rgb };
    document.documentElement.style.setProperty('--accent', acc.hex);
    document.documentElement.style.setProperty('--accent-rgb', acc.rgb);
  };

  const applyBootFanState = (data: BootstrapPayload, force = false) => {
    if (!force && fanInitRef.current) return;
    fanInitRef.current = true;
    if (loadInitialFanTab() != null) return;
    if (data.strongCoolingActive || data.activeFanPlan?.mode === 'strongCooling') {
      setFanTab('strong');
    } else if (data.activeFanPlan?.mode === 'fixed') {
      setFanTab('fixed');
    } else if (data.activeFanPlan?.mode === 'curve') {
      setFanTab('curve');
    } else {
      setFanTab('auto');
    }
    if (data.activeFanPlan?.maxRpm != null) {
      setAutoCeilingEnabled(true);
      setAutoCeilingRpm(Math.max(RPM_MIN, Math.min(RPM_MAX, data.activeFanPlan.maxRpm)));
    }
    if (data.activeFanPlan?.fixedRpm != null) {
      setFixedRpm(Math.max(RPM_MIN, Math.min(RPM_MAX, data.activeFanPlan.fixedRpm)));
    }
  };

  useEffect(() => {
    let alive = true;
    const load = (isSync = false) => {
      void bridge.getBootstrap().then((data) => {
        if (!alive) return;
        setBoot(data);
        syncAccentVars(data.activeMode, lightTheme);
        if (!isSync) {
          setBrowsingMode(data.activeMode);
          applyBootFanState(data, false);
          if (data.windowsPowerMode) {
            setPowerLabel(
              data.windowsPowerMode === 'efficiency'
                ? '能效'
                : data.windowsPowerMode === 'performance'
                ? '性能'
                : '平衡',
            );
          }
          if (data.appSettings?.trayTheme) {
            const qp = new URLSearchParams(window.location.search).get('theme');
            if (!qp) setLightTheme(data.appSettings.trayTheme === 'light');
          }
        }
      });
    };
    load(false);

    const timer = window.setInterval(() => {
      void bridge.getTelemetry().then((snap) => {
        if (!alive) return;
        setBoot((prev) => (prev ? { ...prev, telemetry: snap } : prev));
      });
    }, 1000);

    let unlisten: (() => void) | undefined;
    let unTheme: (() => void) | undefined;
    if (bridge.isTauri()) {
      void listen('xisura-state-changed', () => load(true)).then((fn) => {
        unlisten = fn;
      });
      void listen<string>('xisura-theme-changed', (ev) => {
        setLightTheme(ev.payload === 'light');
      }).then((fn) => {
        unTheme = fn;
      });
    }

    return () => {
      alive = false;
      window.clearInterval(timer);
      unlisten?.();
      unTheme?.();
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    if (boot) syncAccentVars(boot.activeMode, lightTheme);
    try {
      window.localStorage.setItem(THEME_STORAGE_KEY, lightTheme ? 'light' : 'dark');
    } catch {
      // ignore storage errors
    }
  }, [lightTheme, boot?.activeMode]); // eslint-disable-line react-hooks/exhaustive-deps

  useEffect(() => {
    if (overlay === 'none') return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') setOverlay('none');
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [overlay]);

  const handleToggleTheme = () => {
    const next = !lightTheme;
    const btn = themeBtnRef.current;
    const reduceMotion =
      typeof window !== 'undefined' &&
      window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
    const startVT = (document as Document & {
      startViewTransition?: (cb: () => void) => { ready: Promise<void> };
    }).startViewTransition;

    if (!startVT || !btn || reduceMotion) {
      setLightTheme(next);
      return;
    }

    const r = btn.getBoundingClientRect();
    const x = r.left + r.width / 2;
    const y = r.top + r.height / 2;
    const maxR = Math.hypot(Math.max(x, window.innerWidth - x), Math.max(y, window.innerHeight - y));

    const vt = startVT.call(document, () => {
      flushSync(() => {
        setLightTheme(next);
        if (boot) syncAccentVars(boot.activeMode, next);
      });
    });

    void vt.ready.then(() => {
      document.documentElement.animate(
        {
          clipPath: [
            `circle(0px at ${x.toFixed(1)}px ${y.toFixed(1)}px)`,
            `circle(${maxR.toFixed(1)}px at ${x.toFixed(1)}px ${y.toFixed(1)}px)`,
          ],
        },
        {
          duration: 440,
          easing: 'cubic-bezier(0.22, 1, 0.36, 1)',
          pseudoElement: '::view-transition-new(root)',
        },
      );
    });
  };

  if (!boot) {
    return (
      <div
        style={{
          width: '100vw',
          height: '100vh',
          display: 'grid',
          placeItems: 'center',
          background: lightTheme ? '#F1F5F9' : '#0E131D',
          color: lightTheme ? '#475569' : '#94A3B8',
          fontSize: 12,
        }}
      >
        正在连接…
      </div>
    );
  }

  const meta = MODE_META[boot.activeMode];
  const lAcc = LIGHT_ACCENT[boot.activeMode];
  const t = boot.telemetry;
  const memUsed = t.ramUsedMb != null ? (t.ramUsedMb / 1024).toFixed(1) : '--';
  const memTotal = t.ramTotalMb != null ? (t.ramTotalMb / 1024).toFixed(1) : '--';
  const isHighHz = (t.refreshRateHz ?? 240) > 100;
  const hzText = t.refreshRateHz != null ? `${t.refreshRateHz} Hz` : isHighHz ? '240 Hz' : '60 Hz';
  const inTauri = bridge.isTauri();

  const activeSlot =
    boot.activeMode === 'turbo'
      ? boot.turboTier === 'quiet'
        ? 1
        : boot.turboTier === 'extreme'
        ? 3
        : 2
      : boot.activePresetSlot ?? meta.defaultSlot;
  const activePreset = boot.presetCatalog.presets[catalogKey(boot.activeMode, activeSlot)];
  const activeStrategyMeta =
    STRATEGY_META.find((s) => s.id === boot.automationConfig.strategy) ?? STRATEGY_META[1];

  const bgPanel = lightTheme
    ? 'linear-gradient(160deg, #F4F7FC 0%, #E7EEF7 100%)'
    : 'linear-gradient(160deg, #151D2B 0%, #0D121B 100%)';
  const telemetryBg = lightTheme ? 'rgba(255, 255, 255, 0.86)' : 'rgba(255, 255, 255, 0.055)';
  const tileInactiveBg = lightTheme ? 'rgba(255, 255, 255, 0.80)' : 'rgba(255, 255, 255, 0.06)';
  const softOverlayRowBg = lightTheme ? 'rgba(15, 23, 42, 0.04)' : 'rgba(255, 255, 255, 0.055)';
  const hairline = lightTheme ? 'rgba(15, 23, 42, 0.09)' : 'rgba(255, 255, 255, 0.09)';
  const cardShadow = lightTheme ? '0 2px 8px rgba(15, 23, 42, 0.045)' : 'none';
  const fgPrimary = lightTheme ? '#0F172A' : '#F1F5F9';
  const fgMuted = lightTheme ? '#475569' : '#94A3B8';
  const iconInactiveColor = lightTheme ? '#334155' : 'rgba(255, 255, 255, 0.82)';
  const activeColor = lightTheme ? lAcc.hex : meta.accent;
  const activeRgb = lightTheme ? lAcc.rgb : meta.rgb;
  const strongHex = lightTheme ? '#E11D48' : '#FF3B5C';
  const strongRgb = lightTheme ? '225, 29, 72' : '255, 59, 92';

  const baseFanPlan = (): FanPlan =>
    boot.activeFanPlan ?? {
      mode: 'auto',
      fixedDutyPercent: 60,
      maxRpm: null,
      fixedRpm,
      cpuCurve: [
        { tempC: 40, dutyPercent: 22 },
        { tempC: 55, dutyPercent: 36 },
        { tempC: 68, dutyPercent: 54 },
        { tempC: 78, dutyPercent: 72 },
        { tempC: 88, dutyPercent: 92 },
      ],
      gpuCurve: [
        { tempC: 40, dutyPercent: 22 },
        { tempC: 55, dutyPercent: 36 },
        { tempC: 68, dutyPercent: 54 },
        { tempC: 78, dutyPercent: 72 },
        { tempC: 88, dutyPercent: 92 },
      ],
    };

  const applyFanAuto = (ceilingOn: boolean, rpm: number) => {
    const plan: FanPlan = {
      ...baseFanPlan(),
      mode: 'auto',
      maxRpm: ceilingOn ? rpm : null,
    };
    setFanTab('auto');
    setAutoCeilingEnabled(ceilingOn);
    setBoot((prev) =>
      prev
        ? {
            ...prev,
            strongCoolingActive: false,
            activeFanPlan: plan,
            quickSettings: { values: { ...prev.quickSettings.values, strongCooling: false } },
          }
        : prev,
    );
    void bridge.applyFanPlan(plan).catch(() => {
      void bridge.getBootstrap().then(setBoot);
    });
  };

  const applyFanFixed = (rpm: number) => {
    const duty = Math.max(0, Math.min(100, Math.round(((rpm - RPM_MIN) / (RPM_MAX - RPM_MIN)) * 100)));
    const plan: FanPlan = {
      ...baseFanPlan(),
      mode: 'fixed',
      fixedRpm: rpm,
      fixedDutyPercent: duty,
    };
    setFanTab('fixed');
    setFixedRpm(rpm);
    setBoot((prev) =>
      prev
        ? {
            ...prev,
            strongCoolingActive: false,
            activeFanPlan: plan,
            quickSettings: { values: { ...prev.quickSettings.values, strongCooling: false } },
          }
        : prev,
    );
    void bridge.applyFanPlan(plan).catch(() => {
      void bridge.getBootstrap().then(setBoot);
    });
  };

  const applyFanCurve = (profile: 'quiet' | 'balanced' | 'aggressive') => {
    const preset = CURVE_PRESETS[profile];
    const plan: FanPlan = {
      ...baseFanPlan(),
      mode: 'curve',
      cpuCurve: preset.points,
      gpuCurve: preset.points,
    };
    setFanTab('curve');
    setCurveProfile(profile);
    setBoot((prev) =>
      prev
        ? {
            ...prev,
            strongCoolingActive: false,
            activeFanPlan: plan,
            quickSettings: { values: { ...prev.quickSettings.values, strongCooling: false } },
          }
        : prev,
    );
    void bridge.applyFanPlan(plan).catch(() => {
      void bridge.getBootstrap().then(setBoot);
    });
  };

  const toggleStrongCooling = (enabled: boolean) => {
    setFanTab(enabled ? 'strong' : 'auto');
    setBoot((prev) =>
      prev
        ? {
            ...prev,
            strongCoolingActive: enabled,
            activeFanPlan: { ...baseFanPlan(), mode: enabled ? 'strongCooling' : 'auto' },
            quickSettings: { values: { ...prev.quickSettings.values, strongCooling: enabled } },
          }
        : prev,
    );
    void bridge.setStrongCooling(enabled).catch(() => {
      void bridge.getBootstrap().then(setBoot);
    });
  };

  const selectMode = (mode: ControlModeId) => {
    const slot = mode === 'turbo' ? 2 : MODE_META[mode].defaultSlot;
    setBoot((prev) =>
      prev
        ? {
            ...prev,
            activeMode: mode,
            activePresetSlot: slot,
            turboTier: mode === 'turbo' ? 'standard' : prev.turboTier,
          }
        : prev,
    );
    syncAccentVars(mode, lightTheme);
    void bridge.setMode(mode).catch(() => {
      void bridge.getBootstrap().then(setBoot);
    });
    setOverlay('none');
  };

  const selectPresetSlot = (mode: ControlModeId, slot: number) => {
    setBoot((prev) =>
      prev
        ? {
            ...prev,
            activeMode: mode,
            activePresetSlot: slot,
            turboTier:
              mode === 'turbo'
                ? slot === 1
                  ? 'quiet'
                  : slot === 3
                  ? 'extreme'
                  : 'standard'
                : prev.turboTier,
          }
        : prev,
    );
    syncAccentVars(mode, lightTheme);
    void bridge.applyPresetSlot(mode, slot).catch(() => {
      void bridge.getBootstrap().then(setBoot);
    });
    setOverlay('none');
  };

  const selectStrategy = (strategy: AutomationStrategy) => {
    setBoot((prev) =>
      prev
        ? {
            ...prev,
            automationConfig: { ...prev.automationConfig, strategy },
            automationStatus: { ...prev.automationStatus, strategy },
          }
        : prev,
    );
    void bridge.updateAutomation({ ...boot.automationConfig, strategy });
    setOverlay('none');
  };

  const toggleQuick = (key: QuickSettingKey) => {
    const next = !(boot.quickSettings.values[key] || (key === 'strongCooling' && boot.strongCoolingActive));
    setBoot((prev) =>
      prev
        ? {
            ...prev,
            strongCoolingActive: key === 'strongCooling' ? next : prev.strongCoolingActive,
            quickSettings: { values: { ...prev.quickSettings.values, [key]: next } },
          }
        : prev,
    );
    if (key === 'strongCooling') setFanTab(next ? 'strong' : 'auto');
    void bridge.setQuickSetting(key, next).catch(() => {
      void bridge.getBootstrap().then(setBoot);
    });
  };

  const toggleAuto = () => {
    const next = !boot.automationConfig.enabled;
    setBoot((prev) =>
      prev
        ? {
            ...prev,
            automationConfig: { ...prev.automationConfig, enabled: next },
            automationStatus: { ...prev.automationStatus, enabled: next },
          }
        : prev,
    );
    void bridge.updateAutomation({ ...boot.automationConfig, enabled: next });
  };

  const autoPct = ((autoCeilingRpm - RPM_MIN) / (RPM_MAX - RPM_MIN)) * 100;
  const fixedPct = ((fixedRpm - RPM_MIN) / (RPM_MAX - RPM_MIN)) * 100;

  return (
    <div
      className={`tray-console-root ${lightTheme ? 'tray-light' : 'tray-dark'}`}
      style={{
        position: 'relative',
        width: '100vw',
        height: '100vh',
        background: bgPanel,
        color: fgPrimary,
        overflow: 'hidden',
        userSelect: 'none',
        border: inTauri ? 'none' : `1px solid ${hairline}`,
        borderRadius: inTauri ? 0 : 12,
        boxSizing: 'border-box',
      }}
    >
      {/* Ambient mode corner glow */}
      <div
        aria-hidden="true"
        style={{
          position: 'absolute',
          inset: 0,
          background: `linear-gradient(135deg, rgba(${activeRgb}, ${lightTheme ? 0.11 : 0.18}) 0%, rgba(${activeRgb}, ${lightTheme ? 0.02 : 0.03}) 45%, transparent 100%)`,
          pointerEvents: 'none',
        }}
      />

      <div
        style={{
          position: 'relative',
          zIndex: 1,
          height: '100%',
          padding: '14px 16px 12px',
          display: 'flex',
          flexDirection: 'column',
          gap: 10,
          boxSizing: 'border-box',
        }}
      >
        {/* 1. Flat Header Bar (30px) — zero bordered pills */}
        <div style={{ height: 30, flexShrink: 0, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8 }}>
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
            <img src={WAVE_LOGO_BY_MODE[boot.activeMode]} alt="XISURA" width={26} height={26} style={{ display: 'block' }} />
            <span style={{ fontSize: 13.5, fontWeight: 700, letterSpacing: '0.03em' }}>XISURA</span>
          </div>

          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 2 }}>
            <button
              type="button"
              className="tray-flat-btn"
              onClick={() => {
                const nextMode =
                  powerLabel === '能效'
                    ? 'balanced'
                    : powerLabel === '平衡'
                    ? 'performance'
                    : 'efficiency';
                const nextLabel = nextMode === 'efficiency' ? '能效' : nextMode === 'performance' ? '性能' : '平衡';
                setPowerLabel(nextLabel);
                void bridge.setWindowsPowerMode(nextMode).catch(() => {
                  // Revert silently if OS rejects overlay switch
                  setPowerLabel(powerLabel);
                });
              }}
              title="切换 Windows 电源策略"
              style={{
                height: 24,
                padding: '0 7px',
                borderRadius: 6,
                background: 'transparent',
                border: 'none',
                color: fgMuted,
                fontSize: 10.5,
                fontWeight: 580,
                cursor: 'default',
              }}
            >
              {powerLabel}
            </button>
            <span style={{ color: fgMuted, opacity: 0.35, fontSize: 10 }}>·</span>
            <button
              type="button"
              className="tray-flat-btn"
              onClick={() => toggleQuick('highRefresh')}
              title="切换屏幕刷新率"
              style={{
                height: 24,
                padding: '0 7px',
                borderRadius: 6,
                background: 'transparent',
                border: 'none',
                color: fgMuted,
                fontSize: 10.5,
                fontWeight: 580,
                cursor: 'default',
              }}
            >
              {hzText}
            </button>
            <button
              ref={themeBtnRef}
              type="button"
              className="tray-icon-btn"
              onClick={handleToggleTheme}
              title={lightTheme ? '切换深色主题' : '切换浅色主题'}
              style={{
                width: 26,
                height: 26,
                borderRadius: 7,
                background: 'transparent',
                border: 'none',
                color: fgPrimary,
                display: 'grid',
                placeItems: 'center',
                cursor: 'default',
                marginLeft: 2,
              }}
            >
              <MorphIcon
                icon={lightTheme ? Moon : Sun}
                size={15}
                color={fgPrimary}
                strokeWidth={1.95}
                spring="snappy"
                reducedMotion="user"
              />
            </button>
            <button
              type="button"
              className="tray-icon-btn"
              onClick={() => void bridge.openMainPage('settings')}
              title="打开设置"
              style={{
                width: 26,
                height: 26,
                borderRadius: 7,
                background: 'transparent',
                border: 'none',
                color: fgPrimary,
                display: 'grid',
                placeItems: 'center',
                cursor: 'default',
              }}
            >
              <MorphIcon
                icon={Settings}
                size={15}
                color={fgPrimary}
                strokeWidth={1.9}
                spring="snappy"
                reducedMotion="user"
              />
            </button>
          </div>
        </div>

        {/* 2. Flat Mode & Adaptive Header (52px) — directly on canvas, zero outer box */}
        <div style={{ height: 52, flexShrink: 0, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 1, minWidth: 0 }}>
            <span style={{ fontSize: 10, color: fgMuted, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
              性能模式 · {activePreset?.name ?? `预设 ${activeSlot}`}
            </span>
            <button
              type="button"
              onClick={() => {
                setBrowsingMode(boot.activeMode);
                setOverlay((v) => (v === 'modes' || v === 'presets' ? 'none' : 'modes'));
              }}
              style={{
                display: 'inline-flex',
                alignItems: 'center',
                gap: 6,
                background: 'transparent',
                border: 'none',
                padding: 0,
                color: fgPrimary,
                cursor: 'default',
                textAlign: 'left',
              }}
            >
              <span style={{ fontSize: 23, fontWeight: 700, lineHeight: 1.1 }}>{meta.label}</span>
              <span
                style={{
                  display: 'inline-flex',
                  transform: overlay === 'modes' || overlay === 'presets' ? 'rotate(180deg)' : 'none',
                  transition: 'transform 0.2s ease',
                }}
              >
                <MorphIcon icon={ChevronDown} size={14} color={fgMuted} strokeWidth={2.1} reducedMotion="user" />
              </span>
            </button>
          </div>

          <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'flex-end', gap: 4, flexShrink: 0 }}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 7 }}>
              <span style={{ fontSize: 11, fontWeight: 600, color: fgPrimary }}>自适应</span>
              <button
                type="button"
                aria-label="自适应模式"
                className={`toggle ${boot.automationConfig.enabled ? 'on' : ''}`}
                onClick={toggleAuto}
              />
            </div>
            <button
              type="button"
              className="tray-flat-btn"
              onClick={() => setOverlay((v) => (v === 'strategies' ? 'none' : 'strategies'))}
              style={{
                height: 20,
                padding: '0 4px',
                borderRadius: 5,
                border: 'none',
                background: 'transparent',
                color: fgMuted,
                fontSize: 10,
                fontWeight: 540,
                display: 'inline-flex',
                alignItems: 'center',
                gap: 3,
                cursor: 'default',
              }}
              title="选择自适应调度策略"
            >
              <span>{activeStrategyMeta.label}</span>
              <MorphIcon icon={ChevronDown} size={10} color={fgMuted} strokeWidth={2} reducedMotion="user" />
            </button>
          </div>
        </div>

        {/* 3. Unified Single Telemetry Strip (66px) — ONE surface + 1px divider */}
        <div
          className="tabular"
          style={{
            height: 66,
            flexShrink: 0,
            borderRadius: 12,
            background: telemetryBg,
            boxShadow: cardShadow,
            display: 'grid',
            gridTemplateColumns: '1fr 1px 1fr',
            alignItems: 'stretch',
            padding: '8px 12px',
            boxSizing: 'border-box',
          }}
        >
          <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', paddingRight: 11 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10 }}>
              <strong style={{ color: fgPrimary }}>CPU</strong>
              <span style={{ color: fgMuted }}>
                {t.cpuUsagePercent != null ? `${t.cpuUsagePercent.toFixed(0)}%` : '--%'} · {t.cpuPackagePowerW != null ? `${t.cpuPackagePowerW.toFixed(0)}W` : '--W'}
              </span>
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
              <strong style={{ fontSize: 18.5, fontWeight: 700, lineHeight: 1.05 }}>{t.cpuTempC != null ? `${t.cpuTempC.toFixed(0)} °C` : '-- °C'}</strong>
              <span style={{ fontSize: 9.5, color: fgMuted }}>{t.cpuFanRpm != null ? `${t.cpuFanRpm} RPM` : '-- RPM'}</span>
            </div>
            <span style={{ fontSize: 9.5, color: fgMuted }}>内存 {memUsed} / {memTotal} GB</span>
          </div>

          <div style={{ width: 1, background: hairline, margin: '2px 0' }} />

          <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', paddingLeft: 11 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10 }}>
              <strong style={{ color: fgPrimary }}>GPU</strong>
              <span style={{ color: fgMuted }}>
                {t.gpuUsagePercent != null ? `${t.gpuUsagePercent.toFixed(0)}%` : '--%'} · {t.gpuPowerW != null ? `${t.gpuPowerW.toFixed(0)}W` : '--W'}
              </span>
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
              <strong style={{ fontSize: 18.5, fontWeight: 700, lineHeight: 1.05 }}>{t.gpuTempC != null ? `${t.gpuTempC.toFixed(0)} °C` : '-- °C'}</strong>
              <span style={{ fontSize: 9.5, color: fgMuted }}>{t.gpuFanRpm != null ? `${t.gpuFanRpm} RPM` : '-- RPM'}</span>
            </div>
            <span style={{ fontSize: 9.5, color: fgMuted }}>
              {t.acPowerConnected ? `交流电 · ${t.batteryPercent ?? '--'}%` : `电池 · ${t.batteryPercent ?? '--'}%`}
            </span>
          </div>
        </div>

        {/* 4. Flat Direct Inline Fan Control (82px) — thin hairlines only, zero nested boxes */}
        <div
          style={{
            flexShrink: 0,
            padding: '10px 0',
            borderTop: `1px solid ${hairline}`,
            borderBottom: `1px solid ${hairline}`,
            display: 'flex',
            flexDirection: 'column',
            gap: 9,
          }}
        >
          {/* Row 1: Icon + 4 symmetrical inline borderless tabs + edit link */}
          <div style={{ height: 24, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 6 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 4, minWidth: 0 }}>
              <KineticIcon
                name="strong-cooling"
                size={14}
                active={boot.strongCoolingActive}
                colorOverride={boot.strongCoolingActive ? strongHex : activeColor}
              />
              <span style={{ fontSize: 11.5, fontWeight: 620, color: fgPrimary, marginRight: 2 }}>风扇</span>
              <button
                type="button"
                className={`tray-seg-btn ${fanTab === 'auto' ? 'is-active' : ''}`}
                onClick={() => applyFanAuto(autoCeilingEnabled, autoCeilingRpm)}
                style={{
                  height: 22,
                  padding: '0 7px',
                  borderRadius: 6,
                  border: 'none',
                  fontSize: 10.5,
                  background: fanTab === 'auto' ? `rgba(${activeRgb}, ${lightTheme ? 0.14 : 0.24})` : 'transparent',
                  color: fanTab === 'auto' ? (lightTheme ? lAcc.deep : '#FFFFFF') : fgMuted,
                  fontWeight: fanTab === 'auto' ? 620 : 520,
                }}
              >
                自动
              </button>
              <button
                type="button"
                className={`tray-seg-btn ${fanTab === 'fixed' ? 'is-active' : ''}`}
                onClick={() => setFanTab('fixed')}
                style={{
                  height: 22,
                  padding: '0 7px',
                  borderRadius: 6,
                  border: 'none',
                  fontSize: 10.5,
                  background: fanTab === 'fixed' ? `rgba(${activeRgb}, ${lightTheme ? 0.14 : 0.24})` : 'transparent',
                  color: fanTab === 'fixed' ? (lightTheme ? lAcc.deep : '#FFFFFF') : fgMuted,
                  fontWeight: fanTab === 'fixed' ? 620 : 520,
                }}
              >
                固定
              </button>
              <button
                type="button"
                className={`tray-seg-btn ${fanTab === 'curve' ? 'is-active' : ''}`}
                onClick={() => applyFanCurve(curveProfile)}
                style={{
                  height: 22,
                  padding: '0 7px',
                  borderRadius: 6,
                  border: 'none',
                  fontSize: 10.5,
                  background: fanTab === 'curve' ? `rgba(${activeRgb}, ${lightTheme ? 0.14 : 0.24})` : 'transparent',
                  color: fanTab === 'curve' ? (lightTheme ? lAcc.deep : '#FFFFFF') : fgMuted,
                  fontWeight: fanTab === 'curve' ? 620 : 520,
                }}
              >
                曲线
              </button>
              <button
                type="button"
                className={`tray-seg-btn ${fanTab === 'strong' || boot.strongCoolingActive ? 'is-active' : ''}`}
                onClick={() => toggleStrongCooling(!boot.strongCoolingActive)}
                style={{
                  height: 22,
                  padding: '0 7px',
                  borderRadius: 6,
                  border: 'none',
                  fontSize: 10.5,
                  background:
                    fanTab === 'strong' || boot.strongCoolingActive
                      ? lightTheme
                        ? strongHex
                        : `rgba(${strongRgb}, 0.28)`
                      : 'transparent',
                  color: fanTab === 'strong' || boot.strongCoolingActive ? '#FFFFFF' : fgMuted,
                  fontWeight: fanTab === 'strong' || boot.strongCoolingActive ? 620 : 520,
                }}
              >
                强冷
              </button>
            </div>
            <button
              type="button"
              className="tray-flat-btn"
              onClick={() => void bridge.openMainPage('fan')}
              style={{
                background: 'transparent',
                border: 'none',
                padding: '2px 4px',
                borderRadius: 5,
                color: fgMuted,
                fontSize: 10,
                cursor: 'default',
                whiteSpace: 'nowrap',
                flexShrink: 0,
              }}
            >
              编辑 →
            </button>
          </div>

          {/* Row 2: Single clean inline liquid capsule slider or status line — auto-applies on release */}
          <div style={{ height: 28, display: 'flex', alignItems: 'center', gap: 8 }}>
            {fanTab === 'auto' && (
              <>
                <button
                  type="button"
                  onClick={() => applyFanAuto(!autoCeilingEnabled, autoCeilingRpm)}
                  style={{
                    display: 'inline-flex',
                    alignItems: 'center',
                    gap: 5,
                    background: 'transparent',
                    border: 'none',
                    padding: 0,
                    color: fgMuted,
                    fontSize: 10.5,
                    cursor: 'default',
                    flexShrink: 0,
                  }}
                >
                  <span
                    style={{
                      width: 14,
                      height: 14,
                      borderRadius: 4,
                      border: `1.5px solid ${autoCeilingEnabled ? activeColor : lightTheme ? 'rgba(15, 23, 42, 0.28)' : 'rgba(255, 255, 255, 0.32)'}`,
                      background: autoCeilingEnabled ? activeColor : 'transparent',
                      display: 'inline-grid',
                      placeItems: 'center',
                      color: '#FFFFFF',
                      fontSize: 9,
                      lineHeight: 1,
                    }}
                  >
                    {autoCeilingEnabled ? '✓' : ''}
                  </span>
                </button>
                <div
                  className={`liquid-capsule-slider ${!autoCeilingEnabled ? 'is-disabled' : ''}`}
                  style={{ height: 26, flex: 1 }}
                >
                  <div
                    className="liquid-capsule-fill"
                    style={{
                      width: `${autoCeilingEnabled ? autoPct : 0}%`,
                      background: `linear-gradient(90deg, ${activeColor}99, ${activeColor})`,
                    }}
                  />
                  <div className="liquid-capsule-content" style={{ fontSize: 10.5, padding: '0 11px' }}>
                    <span>自动上限</span>
                    <span className="tabular">{autoCeilingEnabled ? `${autoCeilingRpm} RPM` : '不限'}</span>
                  </div>
                  <input
                    type="range"
                    aria-label="EC 自动最大目标上限转速"
                    className="liquid-capsule-input"
                    min={RPM_MIN}
                    max={RPM_MAX}
                    step={RPM_STEP}
                    disabled={!autoCeilingEnabled}
                    value={autoCeilingRpm}
                    onChange={(e) => setAutoCeilingRpm(Number(e.target.value))}
                    onPointerUp={(e) => {
                      if (autoCeilingEnabled) applyFanAuto(true, Number(e.currentTarget.value));
                    }}
                    onKeyUp={(e) => {
                      if (autoCeilingEnabled) applyFanAuto(true, Number(e.currentTarget.value));
                    }}
                  />
                </div>
              </>
            )}

            {fanTab === 'fixed' && (
              <div className="liquid-capsule-slider" style={{ height: 26, flex: 1 }}>
                <div
                  className="liquid-capsule-fill"
                  style={{
                    width: `${fixedPct}%`,
                    background: `linear-gradient(90deg, ${activeColor}99, ${activeColor})`,
                  }}
                />
                <div className="liquid-capsule-content" style={{ fontSize: 10.5, padding: '0 11px' }}>
                  <span>共同固定</span>
                  <span className="tabular">{fixedRpm} RPM</span>
                </div>
                <input
                  type="range"
                  aria-label="CPU GPU 共同固定转速"
                  className="liquid-capsule-input"
                  min={RPM_MIN}
                  max={RPM_MAX}
                  step={RPM_STEP}
                  value={fixedRpm}
                  onChange={(e) => setFixedRpm(Number(e.target.value))}
                  onPointerUp={(e) => applyFanFixed(Number(e.currentTarget.value))}
                  onKeyUp={(e) => applyFanFixed(Number(e.currentTarget.value))}
                />
              </div>
            )}

            {fanTab === 'curve' && (() => {
              const pts = CURVE_PRESETS[curveProfile].points;
              const W = 92;
              const H = 20;
              const coords = pts.map((p) => {
                const x = ((p.tempC - 30) / 70) * W;
                const y = H - 2 - (p.dutyPercent / 100) * (H - 4);
                return { x, y };
              });
              const line = coords.map((c) => `${c.x.toFixed(1)},${c.y.toFixed(1)}`).join(' ');
              const area = `M ${coords[0].x.toFixed(1)},${H} L ${coords.map((c) => `${c.x.toFixed(1)},${c.y.toFixed(1)}`).join(' L ')} L ${coords[coords.length - 1].x.toFixed(1)},${H} Z`;
              return (
                <div style={{ flex: 1, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
                  <svg width={W} height={H} viewBox={`0 0 ${W} ${H}`} aria-hidden="true" style={{ flexShrink: 0, overflow: 'visible' }}>
                    <defs>
                      <linearGradient id="trayCurveFill" x1="0" y1="0" x2="0" y2="1">
                        <stop offset="0%" stopColor={activeColor} stopOpacity={lightTheme ? '0.28' : '0.32'} />
                        <stop offset="100%" stopColor={activeColor} stopOpacity="0.02" />
                      </linearGradient>
                    </defs>
                    <path d={area} fill="url(#trayCurveFill)" />
                    <polyline
                      points={line}
                      fill="none"
                      stroke={activeColor}
                      strokeWidth="1.8"
                      strokeLinecap="round"
                      strokeLinejoin="round"
                    />
                    {coords.map((c, idx) => (
                      <circle key={idx} cx={c.x} cy={c.y} r="1.9" fill={activeColor} />
                    ))}
                  </svg>

                  <div style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                    {(['quiet', 'balanced', 'aggressive'] as const).map((pid) => {
                      const active = curveProfile === pid;
                      return (
                        <button
                          key={pid}
                          type="button"
                          className={`tray-seg-btn ${active ? 'is-active' : ''}`}
                          onClick={() => applyFanCurve(pid)}
                          style={{
                            height: 20,
                            padding: '0 8px',
                            borderRadius: 6,
                            border: 'none',
                            fontSize: 10,
                            background: active ? `rgba(${activeRgb}, ${lightTheme ? 0.14 : 0.24})` : 'transparent',
                            color: active ? (lightTheme ? lAcc.deep : '#FFFFFF') : fgMuted,
                            fontWeight: active ? 620 : 520,
                          }}
                        >
                          {CURVE_PRESETS[pid].label}
                        </button>
                      );
                    })}
                  </div>
                </div>
              );
            })()}

            {fanTab === 'strong' && (
              <div style={{ flex: 1, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8 }}>
                <span style={{ fontSize: 11, fontWeight: 560, color: strongHex }}>
                  双风扇拉升至最高转速 · 不改变性能模式
                </span>
                <span style={{ fontSize: 10.5, fontWeight: 620, color: strongHex, flexShrink: 0 }}>
                  最高转速
                </span>
              </div>
            )}
          </div>
        </div>

        {/* 5. Quick Controls 3×2 Grid (flat, clean rounded tiles) */}
        <div style={{ flex: 1, minHeight: 128, display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 8 }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
            <span style={{ fontSize: 10.5, color: fgMuted, fontWeight: 560 }}>快捷控制</span>
            <button
              type="button"
              className="tray-flat-btn"
              onClick={() => {
                setEditDraft(quickKeys);
                setOverlay('quick-edit');
              }}
              style={{ background: 'transparent', border: 'none', padding: '1px 4px', borderRadius: 5, color: fgMuted, fontSize: 10, cursor: 'default' }}
            >
              编辑
            </button>
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gridTemplateRows: 'repeat(2, 52px)', gap: 7 }}>
            {quickKeys.slice(0, 6).map((key) => {
              const info = QUICK_META[key];
              const isOn = !!boot.quickSettings.values[key] || (key === 'strongCooling' && boot.strongCoolingActive);
              const tileBg = isOn
                ? lightTheme
                  ? `linear-gradient(145deg, ${lAcc.hex} 0%, ${lAcc.deep} 100%)`
                  : `rgba(${meta.rgb}, 0.28)`
                : tileInactiveBg;
              const tileFg = isOn ? '#FFFFFF' : fgPrimary;
              const tileIconColor = isOn ? '#FFFFFF' : iconInactiveColor;
              const tileShadow = isOn
                ? lightTheme
                  ? `0 3px 10px rgba(${lAcc.rgb}, 0.26)`
                  : `0 0 12px rgba(${meta.rgb}, 0.16)`
                : cardShadow;

              return (
                <button
                  key={key}
                  type="button"
                  className={`tray-quick-tile ${isOn ? 'is-on' : ''}`}
                  onClick={() => toggleQuick(key)}
                  style={{
                    borderRadius: 10,
                    border: isOn && !lightTheme ? `1px solid rgba(${meta.rgb}, 0.55)` : '1px solid transparent',
                    background: tileBg,
                    boxShadow: tileShadow,
                    color: tileFg,
                    display: 'flex',
                    flexDirection: 'column',
                    alignItems: 'center',
                    justifyContent: 'center',
                    gap: 3,
                    cursor: 'default',
                  }}
                >
                  <KineticIcon name={info.icon} size={18} active={isOn} colorOverride={tileIconColor} />
                  <span style={{ fontSize: 10.5, fontWeight: isOn ? 620 : 520 }}>{info.label}</span>
                </button>
              );
            })}
            {quickKeys.length < 6 && (
              <button
                type="button"
                className="tray-flat-btn"
                onClick={() => {
                  setEditDraft(quickKeys);
                  setOverlay('quick-edit');
                }}
                style={{
                  borderRadius: 10,
                  border: `1px dashed ${hairline}`,
                  background: 'transparent',
                  color: fgMuted,
                  display: 'flex',
                  flexDirection: 'column',
                  alignItems: 'center',
                  justifyContent: 'center',
                  gap: 2,
                  cursor: 'default',
                }}
              >
                <MorphIcon icon={Plus} size={16} color={fgMuted} strokeWidth={1.9} reducedMotion="user" />
                <span style={{ fontSize: 10 }}>添加</span>
              </button>
            )}
          </div>
        </div>

        {/* 6. Minimal Footer Bar (26px) */}
        <div style={{ height: 26, flexShrink: 0, borderTop: `1px solid ${hairline}`, paddingTop: 6, display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 10.5 }}>
          <button
            type="button"
            onClick={() => void bridge.turnOffDisplay()}
            style={{ background: 'transparent', border: 'none', color: fgMuted, display: 'inline-flex', alignItems: 'center', gap: 5, padding: 0, cursor: 'default', fontWeight: 520 }}
          >
            <MorphIcon icon={MonitorOff} size={13} color={fgMuted} strokeWidth={1.9} reducedMotion="user" />
            <span>息屏</span>
          </button>
          <button
            type="button"
            onClick={() => void bridge.openMainPage('home')}
            style={{ background: 'transparent', border: 'none', color: fgPrimary, fontWeight: 620, display: 'inline-flex', alignItems: 'center', gap: 5, padding: 0, cursor: 'default' }}
          >
            <span>开启控制台</span>
            <MorphIcon icon={ExternalLink} size={12} color={fgPrimary} strokeWidth={2} reducedMotion="user" />
          </button>
        </div>
      </div>

      {/* Flattened C++终版 Two-Step Selector Overlays */}
      {overlay !== 'none' && overlay !== 'quick-edit' && (
        <div
          onMouseDown={() => setOverlay('none')}
          style={{
            position: 'absolute',
            inset: 0,
            zIndex: 20,
            background: lightTheme ? 'rgba(15, 23, 42, 0.20)' : 'rgba(0, 0, 0, 0.44)',
            backdropFilter: 'blur(6px)',
            WebkitBackdropFilter: 'blur(6px)',
          }}
        >
          <div
            className="popover-animate"
            onMouseDown={(e) => e.stopPropagation()}
            style={{
              margin: '86px 14px 0',
              padding: 12,
              borderRadius: 13,
              background: lightTheme ? 'rgba(255, 255, 255, 0.97)' : 'rgba(18, 24, 36, 0.97)',
              border: `1px solid ${hairline}`,
              boxShadow: lightTheme ? '0 16px 36px rgba(15, 23, 42, 0.16)' : '0 18px 40px rgba(0, 0, 0, 0.52)',
              display: 'flex',
              flexDirection: 'column',
              gap: 9,
            }}
          >
            {overlay === 'modes' && (
              <>
                <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                  <span style={{ fontSize: 12, fontWeight: 640, color: fgPrimary }}>选择性能模式</span>
                  <span style={{ fontSize: 9.5, color: fgMuted }}>右侧 › 展开预设</span>
                </div>
                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 6 }}>
                  {(['office', 'gaming', 'turbo', 'custom1', 'custom2', 'custom3'] as ControlModeId[]).map((mid) => {
                    const m = MODE_META[mid];
                    const ma = lightTheme ? LIGHT_ACCENT[mid] : { hex: m.accent, rgb: m.rgb };
                    const active = boot.activeMode === mid;
                    return (
                      <div
                        key={mid}
                        style={{
                          height: 56,
                          borderRadius: 9,
                          border: active ? `1px solid ${ma.hex}` : '1px solid transparent',
                          background: active
                            ? lightTheme
                              ? `rgba(${ma.rgb}, 0.12)`
                              : `rgba(${ma.rgb}, 0.22)`
                            : softOverlayRowBg,
                          display: 'flex',
                          overflow: 'hidden',
                        }}
                      >
                        <button
                          type="button"
                          onClick={() => selectMode(mid)}
                          style={{
                            flex: 1,
                            background: 'transparent',
                            border: 'none',
                            padding: '0 2px',
                            color: fgPrimary,
                            display: 'flex',
                            flexDirection: 'column',
                            alignItems: 'center',
                            justifyContent: 'center',
                            gap: 4,
                            cursor: 'default',
                          }}
                        >
                          <KineticIcon
                            name={MODE_ICON[mid]}
                            size={16}
                            active={active}
                            colorOverride={active ? ma.hex : iconInactiveColor}
                          />
                          <span style={{ fontSize: 10, fontWeight: 600 }}>{m.label}</span>
                        </button>
                        <button
                          type="button"
                          className="tray-mode-drill-btn"
                          title={`展开 ${m.label} 的 3 个预设`}
                          onClick={() => {
                            setBrowsingMode(mid);
                            setOverlay('presets');
                          }}
                          style={{
                            width: 20,
                            background: 'transparent',
                            border: 'none',
                            borderLeft: `1px solid ${hairline}`,
                            color: fgMuted,
                            padding: 0,
                            display: 'grid',
                            placeItems: 'center',
                            cursor: 'default',
                          }}
                        >
                          <MorphIcon icon={ChevronRight} size={11} color={fgMuted} strokeWidth={2} reducedMotion="user" />
                        </button>
                      </div>
                    );
                  })}
                </div>
              </>
            )}

            {overlay === 'presets' && (
              <>
                <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8 }}>
                  <button
                    type="button"
                    className="tray-flat-btn"
                    onClick={() => setOverlay('modes')}
                    style={{
                      display: 'inline-flex',
                      alignItems: 'center',
                      gap: 2,
                      height: 22,
                      padding: '0 6px 0 3px',
                      borderRadius: 6,
                      border: 'none',
                      background: softOverlayRowBg,
                      color: fgPrimary,
                      fontSize: 10.5,
                      fontWeight: 560,
                      cursor: 'default',
                    }}
                  >
                    <MorphIcon icon={ChevronLeft} size={13} color={fgPrimary} strokeWidth={2} reducedMotion="user" />
                    <span>返回</span>
                  </button>
                  <span style={{ fontSize: 12, fontWeight: 640, color: fgPrimary }}>
                    {MODE_META[browsingMode].label} · 预设
                  </span>
                  <span style={{ width: 42 }} />
                </div>

                <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                  {[1, 2, 3].map((slot) => {
                    const preset = boot.presetCatalog.presets[catalogKey(browsingMode, slot)];
                    const bAcc = lightTheme ? LIGHT_ACCENT[browsingMode] : { hex: MODE_META[browsingMode].accent, rgb: MODE_META[browsingMode].rgb };
                    const isUsing = boot.activeMode === browsingMode && activeSlot === slot;
                    return (
                      <button
                        key={slot}
                        type="button"
                        disabled={!preset}
                        onClick={() => selectPresetSlot(browsingMode, slot)}
                        style={{
                          width: '100%',
                          padding: '9px 10px',
                          borderRadius: 9,
                          border: isUsing ? `1px solid ${bAcc.hex}` : '1px solid transparent',
                          background: isUsing
                            ? lightTheme
                              ? `rgba(${bAcc.rgb}, 0.12)`
                              : `rgba(${bAcc.rgb}, 0.22)`
                            : softOverlayRowBg,
                          display: 'grid',
                          gridTemplateColumns: '14px 1fr auto',
                          columnGap: 8,
                          alignItems: 'center',
                          textAlign: 'left',
                          cursor: 'default',
                        }}
                      >
                        <span className="tabular" style={{ fontSize: 11, fontWeight: 650, color: fgMuted }}>{slot}</span>
                        <div style={{ display: 'flex', flexDirection: 'column', gap: 2, minWidth: 0 }}>
                          <span style={{ fontSize: 11.5, fontWeight: 620, color: fgPrimary }}>
                            {preset?.name ?? `预设 ${slot}`}
                          </span>
                          <span className="tabular" style={{ fontSize: 9.5, color: fgMuted }}>
                            {preset ? `${preset.cpu.tempLimitC}°C · ${preset.cpu.splWatts}W · GPU ${preset.gpu.powerLimitW}W` : '尚未配置'}
                          </span>
                        </div>
                        <span
                          style={{
                            fontSize: 9.5,
                            fontWeight: 600,
                            padding: '2px 7px',
                            borderRadius: 999,
                            background: isUsing ? 'rgba(32, 138, 85, 0.88)' : 'transparent',
                            color: isUsing ? '#FFFFFF' : fgMuted,
                          }}
                        >
                          {isUsing ? '正在使用' : preset ? '可用' : '不可用'}
                        </span>
                      </button>
                    );
                  })}
                </div>

                <button
                  type="button"
                  className="tray-flat-btn"
                  onClick={() => void bridge.openMainPage('performance')}
                  style={{
                    height: 28,
                    borderRadius: 7,
                    border: 'none',
                    background: 'transparent',
                    color: fgMuted,
                    fontSize: 10.5,
                    fontWeight: 560,
                    cursor: 'default',
                  }}
                >
                  管理该模式的预设 →
                </button>
              </>
            )}

            {overlay === 'strategies' && (
              <>
                <span style={{ fontSize: 12, fontWeight: 640, color: fgPrimary }}>自适应调度策略</span>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                  {STRATEGY_META.map((s) => {
                    const active = boot.automationConfig.strategy === s.id;
                    return (
                      <button
                        key={s.id}
                        type="button"
                        onClick={() => selectStrategy(s.id)}
                        style={{
                          width: '100%',
                          padding: '9px 10px',
                          borderRadius: 9,
                          border: active ? `1px solid ${activeColor}` : '1px solid transparent',
                          background: active
                            ? lightTheme
                              ? `rgba(${activeRgb}, 0.12)`
                              : `rgba(${activeRgb}, 0.22)`
                            : softOverlayRowBg,
                          display: 'flex',
                          flexDirection: 'column',
                          alignItems: 'flex-start',
                          gap: 2,
                          textAlign: 'left',
                          cursor: 'default',
                        }}
                      >
                        <span style={{ fontSize: 11.5, fontWeight: 620, color: fgPrimary }}>
                          {s.label}
                          {active && (
                            <span style={{ fontSize: 9.5, color: lightTheme ? lAcc.deep : activeColor, marginLeft: 6 }}>
                              · 当前策略
                            </span>
                          )}
                        </span>
                        <span style={{ fontSize: 9.5, color: fgMuted }}>{s.desc}</span>
                      </button>
                    );
                  })}
                </div>
              </>
            )}
          </div>
        </div>
      )}

      {/* Full-Canvas Flat Shortcut Editor Sheet (368 × 496, zero box-in-box) */}
      {overlay === 'quick-edit' && (() => {
        const toggleDraftKey = (key: QuickSettingKey) => {
          setEditDraft((prev) => {
            if (prev.includes(key)) return prev.filter((k) => k !== key);
            if (prev.length >= 6) return prev;
            return [...prev, key];
          });
        };

        const editDisplayOrder = (() => {
          if (!dragKey || dropIdx == null) return editDraft;
          const from = editDraft.indexOf(dragKey);
          if (from === -1) return editDraft;
          const target = Math.max(0, Math.min(editDraft.length - 1, dropIdx));
          if (from === target) return editDraft;
          const next = [...editDraft];
          const [moved] = next.splice(from, 1);
          next.splice(target, 0, moved);
          return next;
        })();

        const handleEditTileDown = (e: React.PointerEvent<HTMLDivElement>, key: QuickSettingKey, visualIdx: number) => {
          const tileRect = e.currentTarget.getBoundingClientRect();
          const gridRect = editGridRef.current?.getBoundingClientRect();
          if (!gridRect) return;
          grabOffsetRef.current = { dx: e.clientX - tileRect.left, dy: e.clientY - tileRect.top };
          setDragKey(key);
          setDropIdx(visualIdx);
          setGhostPos({ x: tileRect.left - gridRect.left, y: tileRect.top - gridRect.top });
          editGridRef.current?.setPointerCapture(e.pointerId);
        };

        const handleEditGridMove = (e: React.PointerEvent<HTMLDivElement>) => {
          if (!dragKey || !editGridRef.current) return;
          const rect = editGridRef.current.getBoundingClientRect();
          const gx = e.clientX - rect.left - grabOffsetRef.current.dx;
          const gy = e.clientY - rect.top - grabOffsetRef.current.dy;
          setGhostPos({ x: gx, y: gy });
          const tileW = (rect.width - 14) / 3;
          const cx = Math.max(0, Math.min(rect.width - 1, gx + tileW / 2));
          const cy = Math.max(0, Math.min(rect.height - 1, gy + 24));
          const col = Math.max(0, Math.min(2, Math.floor(cx / (tileW + 7))));
          const row = Math.max(0, Math.min(1, Math.floor(cy / 55)));
          setDropIdx(Math.min(Math.max(0, editDraft.length - 1), row * 3 + col));
        };

        const handleEditGridUp = () => {
          if (dragKey && dropIdx != null) {
            setEditDraft(editDisplayOrder);
          }
          setDragKey(null);
          setDropIdx(null);
          setGhostPos(null);
        };

        const saveEdit = () => {
          const next = editDraft.slice(0, 6);
          setQuickKeys(next);
          try {
            window.localStorage.setItem(TRAY_QUICK_STORAGE_KEY, JSON.stringify(next));
          } catch {
            // ignore storage errors
          }
          setDragKey(null);
          setDropIdx(null);
          setGhostPos(null);
          setOverlay('none');
        };

        const checkboxBorder = lightTheme ? 'rgba(15, 23, 42, 0.28)' : 'rgba(255, 255, 255, 0.30)';

        return (
          <div
            className="popover-animate"
            role="dialog"
            aria-label="编辑快捷控制"
            style={{
              position: 'absolute',
              inset: 0,
              zIndex: 25,
              background: bgPanel,
              color: fgPrimary,
              display: 'flex',
              flexDirection: 'column',
              padding: '12px 16px 14px',
              boxSizing: 'border-box',
              overflow: 'hidden',
            }}
          >
            {/* Ambient subtle corner wash matching main sheet */}
            <div
              aria-hidden="true"
              style={{
                position: 'absolute',
                inset: 0,
                background: `linear-gradient(135deg, rgba(${activeRgb}, ${lightTheme ? 0.10 : 0.16}) 0%, transparent 45%)`,
                pointerEvents: 'none',
              }}
            />

            <div style={{ position: 'relative', zIndex: 1, flex: 1, minHeight: 0, display: 'flex', flexDirection: 'column' }}>
              {/* Header (36px) */}
              <div
                style={{
                  height: 36,
                  flexShrink: 0,
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'space-between',
                  gap: 8,
                  paddingBottom: 8,
                  borderBottom: `1px solid ${hairline}`,
                  boxSizing: 'border-box',
                }}
              >
                <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                  <button
                    type="button"
                    className="tray-icon-btn"
                    title="返回"
                    onClick={() => setOverlay('none')}
                    style={{
                      width: 24,
                      height: 24,
                      borderRadius: 6,
                      border: 'none',
                      background: 'transparent',
                      color: fgPrimary,
                      display: 'grid',
                      placeItems: 'center',
                      cursor: 'default',
                      padding: 0,
                    }}
                  >
                    <MorphIcon icon={ChevronLeft} size={16} color={fgPrimary} strokeWidth={2} reducedMotion="user" />
                  </button>
                  <span style={{ fontSize: 12.5, fontWeight: 650 }}>编辑快捷控制</span>
                </div>

                <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                  <span className="tabular" style={{ fontSize: 10.5, color: fgMuted }}>
                    {editDraft.length}/6
                  </span>
                  <button
                    type="button"
                    className="tray-flat-btn"
                    onClick={() => setEditDraft(QUICK_KEYS_DEFAULT)}
                    style={{
                      height: 24,
                      padding: '0 7px',
                      borderRadius: 6,
                      border: 'none',
                      background: 'transparent',
                      color: fgMuted,
                      fontSize: 10.5,
                      fontWeight: 540,
                      cursor: 'default',
                    }}
                  >
                    重置
                  </button>
                  <button
                    type="button"
                    onClick={saveEdit}
                    style={{
                      height: 24,
                      padding: '0 11px',
                      borderRadius: 7,
                      border: 'none',
                      background: lightTheme
                        ? `linear-gradient(145deg, ${lAcc.hex} 0%, ${lAcc.deep} 100%)`
                        : activeColor,
                      color: '#FFFFFF',
                      fontSize: 10.5,
                      fontWeight: 620,
                      cursor: 'default',
                    }}
                  >
                    完成
                  </button>
                </div>
              </div>

              {/* Upper 3×2 Drag-to-Reorder Preview */}
              <div
                style={{
                  flexShrink: 0,
                  padding: '10px 0 12px',
                  borderBottom: `1px solid ${hairline}`,
                  display: 'flex',
                  flexDirection: 'column',
                  gap: 8,
                }}
              >
                <span style={{ fontSize: 10, color: fgMuted }}>拖动排序 · 点击 × 移除（最多 6 项）</span>
                <div
                  ref={editGridRef}
                  onPointerMove={handleEditGridMove}
                  onPointerUp={handleEditGridUp}
                  onPointerCancel={handleEditGridUp}
                  style={{
                    position: 'relative',
                    height: 103,
                    userSelect: 'none',
                    touchAction: 'none',
                  }}
                >
                  {/* Base slot outlines + live landing gap highlight */}
                  <div
                    aria-hidden="true"
                    style={{
                      position: 'absolute',
                      inset: 0,
                      display: 'grid',
                      gridTemplateColumns: 'repeat(3, 1fr)',
                      gridTemplateRows: 'repeat(2, 48px)',
                      gap: 7,
                      pointerEvents: 'none',
                    }}
                  >
                    {Array.from({ length: 6 }).map((_, idx) => {
                      const isGap = dragKey != null && dropIdx === idx;
                      const isEmpty = idx >= editDraft.length;
                      return (
                        <div
                          key={`slot-${idx}`}
                          style={{
                            borderRadius: 10,
                            border: isGap
                              ? `1.5px dashed ${activeColor}`
                              : isEmpty
                              ? `1px dashed ${hairline}`
                              : '1px solid transparent',
                            background: isGap
                              ? `rgba(${activeRgb}, ${lightTheme ? 0.12 : 0.14})`
                              : 'transparent',
                            display: 'grid',
                            placeItems: 'center',
                            fontSize: 9.5,
                            color: fgMuted,
                            opacity: isGap ? 1 : 0.72,
                            transition: 'border-color 140ms ease, background 140ms ease',
                            boxSizing: 'border-box',
                          }}
                        >
                          {!isGap && isEmpty ? '空位' : null}
                        </div>
                      );
                    })}
                  </div>

                  {/* Active tiles in fixed canonical DOM order for smooth CSS squeeze transitions */}
                  {ALL_QUICK_KEYS.filter((k) => editDraft.includes(k)).map((key) => {
                    const visualIdx = editDisplayOrder.indexOf(key);
                    if (visualIdx === -1) return null;
                    const info = QUICK_META[key];
                    const isDragging = dragKey === key;
                    const col = visualIdx % 3;
                    const row = Math.floor(visualIdx / 3);
                    return (
                      <div
                        key={key}
                        className="squeeze-tile"
                        onPointerDown={(e) => handleEditTileDown(e, key, visualIdx)}
                        style={{
                          position: 'absolute',
                          top: 0,
                          left: 0,
                          width: 'calc((100% - 14px) / 3)',
                          height: 48,
                          borderRadius: 10,
                          border: lightTheme
                            ? '1px solid rgba(15, 23, 42, 0.06)'
                            : `1px solid rgba(${activeRgb}, 0.34)`,
                          background: lightTheme
                            ? `rgba(${activeRgb}, 0.10)`
                            : `rgba(${activeRgb}, 0.20)`,
                          display: 'flex',
                          flexDirection: 'column',
                          alignItems: 'center',
                          justifyContent: 'center',
                          gap: 2,
                          cursor: 'default',
                          opacity: isDragging ? 0 : 1,
                          pointerEvents: isDragging ? 'none' : 'auto',
                          transform: `translate3d(calc(${col} * (100% + 7px)), calc(${row} * (100% + 7px)), 0)`,
                          boxSizing: 'border-box',
                          zIndex: 2,
                        }}
                      >
                        <button
                          type="button"
                          title={`移除 ${info.label}`}
                          onPointerDown={(e) => e.stopPropagation()}
                          onClick={(e) => {
                            e.stopPropagation();
                            toggleDraftKey(key);
                          }}
                          style={{
                            position: 'absolute',
                            top: 3,
                            right: 3,
                            width: 15,
                            height: 15,
                            borderRadius: '50%',
                            border: 'none',
                            padding: 0,
                            background: lightTheme ? 'rgba(15, 23, 42, 0.10)' : 'rgba(255, 255, 255, 0.14)',
                            color: fgPrimary,
                            display: 'grid',
                            placeItems: 'center',
                            cursor: 'default',
                          }}
                        >
                          <MorphIcon icon={X} size={9.5} color={fgPrimary} strokeWidth={2.4} reducedMotion="user" />
                        </button>
                        <KineticIcon
                          name={info.icon}
                          size={16}
                          active
                          colorOverride={lightTheme ? lAcc.deep : '#FFFFFF'}
                        />
                        <span style={{ fontSize: 10, fontWeight: 560, color: lightTheme ? fgPrimary : '#FFFFFF' }}>
                          {info.label}
                        </span>
                      </div>
                    );
                  })}

                  {/* Floating dragged ghost following pointer at exact grab offset */}
                  {dragKey && ghostPos && (
                    <div
                      style={{
                        position: 'absolute',
                        top: 0,
                        left: 0,
                        width: 'calc((100% - 14px) / 3)',
                        height: 48,
                        borderRadius: 10,
                        border: `1.5px solid ${activeColor}`,
                        background: lightTheme
                          ? `linear-gradient(145deg, ${lAcc.hex} 0%, ${lAcc.deep} 100%)`
                          : `rgba(${activeRgb}, 0.42)`,
                        boxShadow: lightTheme
                          ? '0 10px 22px rgba(15, 23, 42, 0.22)'
                          : '0 12px 26px rgba(0, 0, 0, 0.56)',
                        display: 'flex',
                        flexDirection: 'column',
                        alignItems: 'center',
                        justifyContent: 'center',
                        gap: 2,
                        pointerEvents: 'none',
                        transform: `translate3d(${ghostPos.x}px, ${ghostPos.y}px, 0) scale(1.05)`,
                        transformOrigin: 'center',
                        boxSizing: 'border-box',
                        zIndex: 20,
                      }}
                    >
                      <KineticIcon name={QUICK_META[dragKey].icon} size={16} active colorOverride="#FFFFFF" />
                      <span style={{ fontSize: 10, fontWeight: 600, color: '#FFFFFF' }}>
                        {QUICK_META[dragKey].label}
                      </span>
                    </div>
                  )}
                </div>
              </div>

              {/* Lower 2-Column Flat Checklist (All 13 items) */}
              <div
                style={{
                  flex: 1,
                  minHeight: 0,
                  paddingTop: 10,
                  display: 'flex',
                  flexDirection: 'column',
                  gap: 7,
                }}
              >
                <span style={{ fontSize: 10, color: fgMuted, flexShrink: 0 }}>全部快捷项</span>
                <div
                  style={{
                    flex: 1,
                    minHeight: 0,
                    overflowY: 'auto',
                    display: 'grid',
                    gridTemplateColumns: '1fr 1fr',
                    gap: 5,
                    alignContent: 'start',
                  }}
                >
                  {ALL_QUICK_KEYS.map((key) => {
                    const checked = editDraft.includes(key);
                    const disabled = !checked && editDraft.length >= 6;
                    const info = QUICK_META[key];
                    return (
                      <button
                        key={key}
                        type="button"
                        role="checkbox"
                        aria-checked={checked}
                        disabled={disabled}
                        onClick={() => toggleDraftKey(key)}
                        className="tray-edit-row"
                        style={{
                          height: 31,
                          padding: '0 8px',
                          borderRadius: 8,
                          border: 'none',
                          background: checked
                            ? lightTheme
                              ? `rgba(${activeRgb}, 0.10)`
                              : `rgba(${activeRgb}, 0.18)`
                            : softOverlayRowBg,
                          display: 'flex',
                          alignItems: 'center',
                          gap: 7,
                          textAlign: 'left',
                          opacity: disabled ? 0.40 : 1,
                          cursor: 'default',
                          boxSizing: 'border-box',
                        }}
                      >
                        <span
                          style={{
                            width: 13,
                            height: 13,
                            borderRadius: 4,
                            flexShrink: 0,
                            border: `1.5px solid ${checked ? activeColor : checkboxBorder}`,
                            background: checked ? activeColor : 'transparent',
                            display: 'inline-grid',
                            placeItems: 'center',
                            color: '#FFFFFF',
                            fontSize: 9,
                            lineHeight: 1,
                          }}
                        >
                          {checked ? '✓' : ''}
                        </span>
                        <KineticIcon
                          name={info.icon}
                          size={14.5}
                          active={checked}
                          colorOverride={checked ? (lightTheme ? lAcc.deep : '#FFFFFF') : iconInactiveColor}
                        />
                        <span
                          style={{
                            fontSize: 10.5,
                            fontWeight: checked ? 600 : 500,
                            color: checked ? fgPrimary : fgMuted,
                            whiteSpace: 'nowrap',
                            overflow: 'hidden',
                            textOverflow: 'ellipsis',
                          }}
                        >
                          {info.label}
                        </span>
                      </button>
                    );
                  })}
                </div>
              </div>
            </div>
          </div>
        );
      })()}
    </div>
  );
}
