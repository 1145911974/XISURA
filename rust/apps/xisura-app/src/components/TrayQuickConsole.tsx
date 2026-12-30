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
  Settings,
  Sun,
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
import { QUICK_META } from './QuickMenuEditorModal';

const WAVE_LOGO_BY_MODE: Record<ControlModeId, string> = {
  office: './Brand/JiaolongCOffice-Home.svg',
  gaming: './Brand/JiaolongCGaming-Home.svg',
  turbo: './Brand/JiaolongCTurbo-Home.svg',
  custom1: './Brand/JiaolongCCustom1-Home.svg',
  custom2: './Brand/JiaolongCCustom2-Home.svg',
  custom3: './Brand/JiaolongCCustom3-Home.svg',
};

// High-contrast saturated mode accents tailored for Light Mode surfaces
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
    const raw = window.localStorage.getItem(QUICK_STORAGE_KEY);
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

function loadInitialOverlay(): 'none' | 'modes' | 'presets' | 'strategies' {
  try {
    const ov = new URLSearchParams(window.location.search).get('overlay');
    if (ov === 'modes' || ov === 'presets' || ov === 'strategies') return ov;
  } catch {
    // ignore
  }
  return 'none';
}

function loadInitialFanTab(): 'auto' | 'fixed' | 'strong' | null {
  try {
    const ft = new URLSearchParams(window.location.search).get('fanTab');
    if (ft === 'auto' || ft === 'fixed' || ft === 'strong') return ft;
  } catch {
    // ignore
  }
  return null;
}

/**
 * Tray Quick Console (400 × 632):
 * - Native Windows 11 DWM hardware rounded corners (flush edge-to-edge inside Tauri).
 * - Circular View Transition ripple expanding outward from the Sun/Moon toggle button.
 * - Exact C++终版 two-step Mode → 3-Preset drill-down picker + Adaptive Strategy picker.
 * - Direct inline Full Fan Control Deck (EC 自动 + 最大目标上限 RPM, CPU·GPU 固定转速 RPM, 强冷全速).
 */
export function TrayQuickConsole() {
  const [boot, setBoot] = useState<BootstrapPayload | null>(null);
  const [lightTheme, setLightTheme] = useState<boolean>(loadInitialLightTheme);
  const [powerLabel, setPowerLabel] = useState<'能效' | '平衡' | '性能'>('平衡');
  const [overlay, setOverlay] = useState<'none' | 'modes' | 'presets' | 'strategies'>(loadInitialOverlay);
  const [browsingMode, setBrowsingMode] = useState<ControlModeId>('office');
  const [quickKeys] = useState<QuickSettingKey[]>(loadQuickKeys);

  // Direct inline fan control state synced with backend activeFanPlan / strongCoolingActive
  const [fanTab, setFanTab] = useState<'auto' | 'fixed' | 'strong'>(() => loadInitialFanTab() ?? 'auto');
  const [autoCeilingEnabled, setAutoCeilingEnabled] = useState<boolean>(false);
  const [autoCeilingRpm, setAutoCeilingRpm] = useState<number>(4800);
  const [fixedRpm, setFixedRpm] = useState<number>(3200);
  const [fanFeedback, setFanFeedback] = useState<string | null>(null);

  const themeBtnRef = useRef<HTMLButtonElement | null>(null);
  const fanInitRef = useRef(false);
  const fanFeedbackTimerRef = useRef<number | null>(null);

  const syncAccentVars = (mode: ControlModeId, isLight: boolean) => {
    const acc = isLight ? LIGHT_ACCENT[mode] : { hex: MODE_META[mode].accent, rgb: MODE_META[mode].rgb };
    document.documentElement.style.setProperty('--accent', acc.hex);
    document.documentElement.style.setProperty('--accent-rgb', acc.rgb);
  };

  const flashFanFeedback = (text: string) => {
    setFanFeedback(text);
    if (fanFeedbackTimerRef.current != null) window.clearTimeout(fanFeedbackTimerRef.current);
    fanFeedbackTimerRef.current = window.setTimeout(() => {
      setFanFeedback(null);
    }, 1800);
  };

  const applyBootFanState = (data: BootstrapPayload, force = false) => {
    if (!force && fanInitRef.current) return;
    fanInitRef.current = true;
    if (loadInitialFanTab() != null) return;
    if (data.strongCoolingActive || data.activeFanPlan?.mode === 'strongCooling') {
      setFanTab('strong');
    } else if (data.activeFanPlan?.mode === 'fixed') {
      setFanTab('fixed');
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
    if (bridge.isTauri()) {
      void listen('xisura-state-changed', () => load(true)).then((fn) => {
        unlisten = fn;
      });
    }

    return () => {
      alive = false;
      window.clearInterval(timer);
      if (fanFeedbackTimerRef.current != null) window.clearTimeout(fanFeedbackTimerRef.current);
      unlisten?.();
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
    ? 'linear-gradient(160deg, #F5F8FC 0%, #E7EEF7 100%)'
    : 'linear-gradient(160deg, #161E2C 0%, #0E131D 100%)';
  const bgCard = lightTheme ? 'rgba(255, 255, 255, 0.90)' : 'rgba(28, 36, 51, 0.78)';
  const bgSegTrack = lightTheme ? 'rgba(15, 23, 42, 0.06)' : 'rgba(255, 255, 255, 0.06)';
  const bgSubtlePill = lightTheme ? 'rgba(15, 23, 42, 0.055)' : 'rgba(255, 255, 255, 0.08)';
  const cardShadow = lightTheme
    ? '0 2px 8px rgba(15, 23, 42, 0.055), inset 0 1px 0 rgba(255, 255, 255, 0.9)'
    : 'inset 0 1px 0 rgba(255, 255, 255, 0.08)';
  const borderCol = lightTheme ? 'rgba(15, 23, 42, 0.09)' : 'rgba(255, 255, 255, 0.13)';
  const fgPrimary = lightTheme ? '#0F172A' : '#F1F5F9';
  const fgMuted = lightTheme ? '#475569' : '#94A3B8';
  const iconInactiveColor = lightTheme ? '#334155' : 'rgba(255, 255, 255, 0.80)';
  const activeColor = lightTheme ? lAcc.hex : meta.accent;
  const activeRgb = lightTheme ? lAcc.rgb : meta.rgb;
  const strongHex = lightTheme ? '#E11D48' : '#FF3B5C';
  const strongRgb = lightTheme ? '225, 29, 72' : '255, 59, 92';

  const baseFanPlan = (): FanPlan =>
    boot.activeFanPlan ?? {
      mode: 'auto',
      fixedDutyPercent: 60,
      maxRpm: null,
      fixedRpm: fixedRpm,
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
    void bridge.applyFanPlan(plan);
    flashFanFeedback(ceilingOn ? `已应用上限 ${rpm}` : '已切换 EC 自动');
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
    void bridge.applyFanPlan(plan);
    flashFanFeedback(`已固定 ${rpm} RPM`);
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
    void bridge.setStrongCooling(enabled);
    flashFanFeedback(enabled ? '强冷已开启' : '已退出强冷');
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
    void bridge.setMode(mode);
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
    void bridge.applyPresetSlot(mode, slot);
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
    void bridge.setQuickSetting(key, next);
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

  const isStrongActive = boot.strongCoolingActive || fanTab === 'strong';
  const fanStatusLabel = fanFeedback
    ? fanFeedback
    : boot.strongCoolingActive
    ? '强冷全速'
    : boot.activeFanPlan?.mode === 'fixed' && boot.activeFanPlan.fixedRpm != null
    ? `固定 ${boot.activeFanPlan.fixedRpm}`
    : boot.activeFanPlan?.maxRpm != null
    ? `上限 ${boot.activeFanPlan.maxRpm}`
    : 'EC 自动';

  const autoPct = ((autoCeilingRpm - RPM_MIN) / (RPM_MAX - RPM_MIN)) * 100;
  const fixedPct = ((fixedRpm - RPM_MIN) / (RPM_MAX - RPM_MIN)) * 100;
  const trackRest = lightTheme ? 'rgba(15, 23, 42, 0.14)' : 'rgba(255, 255, 255, 0.16)';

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
        // Inside Tauri, native DWM Win11 hardware rounded corners clip cleanly with zero double border!
        border: inTauri ? 'none' : `1px solid ${borderCol}`,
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
          background: `linear-gradient(135deg, rgba(${activeRgb}, ${lightTheme ? 0.12 : 0.19}) 0%, rgba(${activeRgb}, ${lightTheme ? 0.03 : 0.04}) 46%, transparent 100%)`,
          pointerEvents: 'none',
        }}
      />

      <div
        style={{
          position: 'relative',
          zIndex: 1,
          height: '100%',
          padding: '14px 16px',
          display: 'flex',
          flexDirection: 'column',
          gap: 10,
          boxSizing: 'border-box',
        }}
      >
        {/* 1. Header Bar (34px) */}
        <div style={{ height: 34, flexShrink: 0, display: 'grid', gridTemplateColumns: '30px 1fr auto', columnGap: 9, alignItems: 'center' }}>
          <img src={WAVE_LOGO_BY_MODE[boot.activeMode]} alt="XISURA" width={30} height={30} style={{ display: 'block' }} />
          <div style={{ display: 'flex', flexDirection: 'column', lineHeight: 1.15 }}>
            <span style={{ fontSize: 13.5, fontWeight: 700, letterSpacing: '0.03em' }}>XISURA</span>
            <span style={{ fontSize: 9.5, color: fgMuted, letterSpacing: '0.08em' }}>快捷控制台</span>
          </div>
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
            <button
              type="button"
              className="tray-pill-btn"
              onClick={() => setPowerLabel((p) => (p === '能效' ? '平衡' : p === '平衡' ? '性能' : '能效'))}
              style={{
                height: 25,
                padding: '0 8px',
                borderRadius: 8,
                background: bgCard,
                border: `1px solid ${borderCol}`,
                boxShadow: cardShadow,
                color: fgPrimary,
                fontSize: 10.5,
                fontWeight: 600,
                cursor: 'default',
              }}
              title="切换电源策略"
            >
              {powerLabel}
            </button>
            <button
              type="button"
              className="tray-pill-btn"
              onClick={() => toggleQuick('highRefresh')}
              style={{
                height: 25,
                padding: '0 8px',
                borderRadius: 8,
                background: bgCard,
                border: `1px solid ${borderCol}`,
                boxShadow: cardShadow,
                color: fgPrimary,
                fontSize: 10.5,
                fontWeight: 600,
                cursor: 'default',
              }}
              title="切换屏幕刷新率"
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
                width: 27,
                height: 27,
                borderRadius: 8,
                background: 'transparent',
                border: 'none',
                color: fgPrimary,
                display: 'grid',
                placeItems: 'center',
                cursor: 'default',
              }}
            >
              <MorphIcon
                icon={lightTheme ? Moon : Sun}
                size={15.5}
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
                width: 27,
                height: 27,
                borderRadius: 8,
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
                size={15.5}
                color={fgPrimary}
                strokeWidth={1.9}
                spring="snappy"
                reducedMotion="user"
              />
            </button>
          </div>
        </div>

        {/* 2. Unified Hero Mode & Adaptive Card (72px) */}
        <div
          style={{
            height: 72,
            flexShrink: 0,
            borderRadius: 13,
            background: bgCard,
            border: `1px solid ${borderCol}`,
            boxShadow: cardShadow,
            padding: '10px 13px',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'space-between',
            gap: 10,
            boxSizing: 'border-box',
          }}
        >
          <div style={{ display: 'flex', flexDirection: 'column', gap: 4, minWidth: 0, flex: 1 }}>
            <span style={{ fontSize: 10, color: fgMuted }}>当前性能模式</span>
            <button
              type="button"
              onClick={() => {
                setBrowsingMode(boot.activeMode);
                setOverlay((v) => (v === 'modes' || v === 'presets' ? 'none' : 'modes'));
              }}
              style={{
                display: 'inline-flex',
                alignItems: 'center',
                gap: 7,
                background: 'transparent',
                border: 'none',
                padding: 0,
                color: fgPrimary,
                cursor: 'default',
                textAlign: 'left',
                minWidth: 0,
              }}
            >
              <span style={{ fontSize: 21, fontWeight: 700, lineHeight: 1.1, whiteSpace: 'nowrap' }}>{meta.label}</span>
              <span
                style={{
                  fontSize: 10.5,
                  fontWeight: 560,
                  padding: '2px 7px',
                  borderRadius: 999,
                  background: `rgba(${activeRgb}, ${lightTheme ? 0.14 : 0.20})`,
                  color: lightTheme ? lAcc.deep : '#FFFFFF',
                  whiteSpace: 'nowrap',
                  overflow: 'hidden',
                  textOverflow: 'ellipsis',
                  maxWidth: 96,
                }}
              >
                {activePreset?.name ?? `预设 ${activeSlot}`}
              </span>
              <span
                style={{
                  display: 'inline-flex',
                  color: fgMuted,
                  transform: overlay === 'modes' || overlay === 'presets' ? 'rotate(180deg)' : 'none',
                  transition: 'transform 0.2s ease',
                  flexShrink: 0,
                }}
              >
                <MorphIcon icon={ChevronDown} size={13} color={fgMuted} strokeWidth={2} reducedMotion="user" />
              </span>
            </button>
          </div>

          <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'flex-end', gap: 6, flexShrink: 0 }}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 7 }}>
              <span style={{ fontSize: 11, fontWeight: 600, color: fgPrimary }}>自适应模式</span>
              <button
                type="button"
                aria-label="自适应模式"
                className={`toggle ${boot.automationConfig.enabled ? 'on' : ''}`}
                onClick={toggleAuto}
              />
            </div>
            <button
              type="button"
              onClick={() => setOverlay((v) => (v === 'strategies' ? 'none' : 'strategies'))}
              style={{
                height: 22,
                padding: '0 8px',
                borderRadius: 7,
                border: `1px solid ${overlay === 'strategies' ? activeColor : borderCol}`,
                background: bgSubtlePill,
                color: fgPrimary,
                fontSize: 10,
                fontWeight: 560,
                display: 'inline-flex',
                alignItems: 'center',
                gap: 4,
                cursor: 'default',
              }}
              title="选择自适应调度策略"
            >
              <span>{activeStrategyMeta.label}</span>
              <MorphIcon icon={ChevronDown} size={10.5} color={fgMuted} strokeWidth={2} reducedMotion="user" />
            </button>
          </div>
        </div>

        {/* 3. Dual Compact Telemetry Cards (82px) */}
        <div style={{ height: 82, flexShrink: 0, display: 'grid', gridTemplateColumns: '1fr 1fr', columnGap: 8 }}>
          <div
            style={{
              borderRadius: 12,
              background: bgCard,
              border: `1px solid ${borderCol}`,
              boxShadow: cardShadow,
              padding: '9px 11px',
              display: 'flex',
              flexDirection: 'column',
              justifyContent: 'space-between',
            }}
            className="tabular"
          >
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 10.5 }}>
              <strong>CPU</strong>
              <span style={{ color: fgMuted, fontSize: 10 }}>
                {t.cpuUsagePercent != null ? `${t.cpuUsagePercent.toFixed(0)}%` : '--%'} · {t.cpuPackagePowerW != null ? `${t.cpuPackagePowerW.toFixed(0)} W` : '-- W'}
              </span>
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
              <strong style={{ fontSize: 20, fontWeight: 700, lineHeight: 1.05 }}>{t.cpuTempC != null ? `${t.cpuTempC.toFixed(0)} °C` : '-- °C'}</strong>
              <span style={{ fontSize: 10, color: fgMuted }}>{t.cpuFanRpm != null ? `${t.cpuFanRpm} RPM` : '-- RPM'}</span>
            </div>
            <div style={{ fontSize: 9.5, color: fgMuted }}>内存 {memUsed} / {memTotal} GB</div>
          </div>

          <div
            style={{
              borderRadius: 12,
              background: bgCard,
              border: `1px solid ${borderCol}`,
              boxShadow: cardShadow,
              padding: '9px 11px',
              display: 'flex',
              flexDirection: 'column',
              justifyContent: 'space-between',
            }}
            className="tabular"
          >
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 10.5 }}>
              <strong>GPU</strong>
              <span style={{ color: fgMuted, fontSize: 10 }}>
                {t.gpuUsagePercent != null ? `${t.gpuUsagePercent.toFixed(0)}%` : '--%'} · {t.gpuPowerW != null ? `${t.gpuPowerW.toFixed(0)} W` : '-- W'}
              </span>
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
              <strong style={{ fontSize: 20, fontWeight: 700, lineHeight: 1.05 }}>{t.gpuTempC != null ? `${t.gpuTempC.toFixed(0)} °C` : '-- °C'}</strong>
              <span style={{ fontSize: 10, color: fgMuted }}>{t.gpuFanRpm != null ? `${t.gpuFanRpm} RPM` : '-- RPM'}</span>
            </div>
            <div style={{ fontSize: 9.5, color: fgMuted }}>
              {t.acPowerConnected ? `交流电 · ${t.batteryPercent ?? '--'}%` : `电池 · ${t.batteryPercent ?? '--'}%`}
            </div>
          </div>
        </div>

        {/* 4. Direct Inline Full Fan Control Deck (142px) */}
        <div
          style={{
            height: 142,
            flexShrink: 0,
            borderRadius: 13,
            background: bgCard,
            border: `1px solid ${isStrongActive && boot.strongCoolingActive ? `rgba(${strongRgb}, 0.48)` : borderCol}`,
            boxShadow: cardShadow,
            padding: '10px 12px',
            display: 'flex',
            flexDirection: 'column',
            justifyContent: 'space-between',
            gap: 8,
            boxSizing: 'border-box',
          }}
        >
          {/* Top row */}
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6, minWidth: 0 }}>
              <KineticIcon
                name="strong-cooling"
                size={15}
                active={boot.strongCoolingActive}
                colorOverride={boot.strongCoolingActive ? strongHex : activeColor}
              />
              <span style={{ fontSize: 12, fontWeight: 620, color: fgPrimary }}>风扇控制</span>
              <span
                className="tabular"
                style={{
                  fontSize: 9.5,
                  fontWeight: 600,
                  padding: '2px 7px',
                  borderRadius: 999,
                  background: boot.strongCoolingActive
                    ? `rgba(${strongRgb}, ${lightTheme ? 0.14 : 0.24})`
                    : bgSubtlePill,
                  color: boot.strongCoolingActive ? strongHex : fgMuted,
                  whiteSpace: 'nowrap',
                }}
              >
                {fanStatusLabel}
              </span>
            </div>
            <button
              type="button"
              onClick={() => void bridge.openMainPage('fan')}
              style={{
                background: 'transparent',
                border: 'none',
                padding: 0,
                color: lightTheme ? lAcc.deep : fgMuted,
                fontSize: 10.5,
                fontWeight: 560,
                cursor: 'default',
                whiteSpace: 'nowrap',
              }}
            >
              完整曲线 →
            </button>
          </div>

          {/* Segmented 3-mode strip */}
          <div
            style={{
              height: 30,
              padding: 3,
              borderRadius: 9,
              background: bgSegTrack,
              display: 'grid',
              gridTemplateColumns: 'repeat(3, 1fr)',
              gap: 3,
              boxSizing: 'border-box',
            }}
          >
            <button
              type="button"
              className={`tray-seg-btn ${fanTab === 'auto' ? 'is-active' : ''}`}
              onClick={() => applyFanAuto(autoCeilingEnabled, autoCeilingRpm)}
              style={{
                background: fanTab === 'auto' ? (lightTheme ? '#FFFFFF' : `rgba(${activeRgb}, 0.26)`) : 'transparent',
                borderColor: fanTab === 'auto' ? (lightTheme ? 'rgba(15,23,42,0.10)' : `rgba(${activeRgb}, 0.55)`) : 'transparent',
                color: fanTab === 'auto' ? fgPrimary : fgMuted,
                boxShadow: fanTab === 'auto' && lightTheme ? '0 1px 4px rgba(15,23,42,0.08)' : 'none',
              }}
            >
              EC 自动
            </button>
            <button
              type="button"
              className={`tray-seg-btn ${fanTab === 'fixed' ? 'is-active' : ''}`}
              onClick={() => setFanTab('fixed')}
              style={{
                background: fanTab === 'fixed' ? (lightTheme ? '#FFFFFF' : `rgba(${activeRgb}, 0.26)`) : 'transparent',
                borderColor: fanTab === 'fixed' ? (lightTheme ? 'rgba(15,23,42,0.10)' : `rgba(${activeRgb}, 0.55)`) : 'transparent',
                color: fanTab === 'fixed' ? fgPrimary : fgMuted,
                boxShadow: fanTab === 'fixed' && lightTheme ? '0 1px 4px rgba(15,23,42,0.08)' : 'none',
              }}
            >
              固定转速
            </button>
            <button
              type="button"
              className={`tray-seg-btn ${fanTab === 'strong' ? 'is-active' : ''}`}
              onClick={() => toggleStrongCooling(!boot.strongCoolingActive)}
              style={{
                background:
                  fanTab === 'strong' || boot.strongCoolingActive
                    ? lightTheme
                      ? 'linear-gradient(145deg, #E11D48 0%, #BE123C 100%)'
                      : 'rgba(255, 59, 92, 0.30)'
                    : 'transparent',
                borderColor:
                  fanTab === 'strong' || boot.strongCoolingActive
                    ? strongHex
                    : 'transparent',
                color: fanTab === 'strong' || boot.strongCoolingActive ? '#FFFFFF' : fgMuted,
              }}
            >
              强冷全速
            </button>
          </div>

          {/* Contextual inline control body */}
          <div style={{ height: 54, display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 6 }}>
            {fanTab === 'auto' && (
              <>
                <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 6 }}>
                  <button
                    type="button"
                    onClick={() => {
                      const next = !autoCeilingEnabled;
                      applyFanAuto(next, autoCeilingRpm);
                    }}
                    style={{
                      display: 'inline-flex',
                      alignItems: 'center',
                      gap: 5,
                      background: 'transparent',
                      border: 'none',
                      padding: 0,
                      color: fgPrimary,
                      fontSize: 10.5,
                      fontWeight: 540,
                      cursor: 'default',
                    }}
                  >
                    <span
                      style={{
                        width: 13,
                        height: 13,
                        borderRadius: 4,
                        border: `1.5px solid ${autoCeilingEnabled ? activeColor : lightTheme ? 'rgba(15, 23, 42, 0.28)' : 'rgba(255, 255, 255, 0.30)'}`,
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
                    <span>最大目标上限</span>
                  </button>
                  <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                    <span className="tabular" style={{ fontSize: 10.5, fontWeight: 600, color: autoCeilingEnabled ? fgPrimary : fgMuted }}>
                      {autoCeilingEnabled ? `${autoCeilingRpm} RPM` : '不限制'}
                    </span>
                    <button
                      type="button"
                      disabled={!autoCeilingEnabled}
                      onClick={() => applyFanAuto(true, autoCeilingRpm)}
                      style={{
                        height: 22,
                        padding: '0 9px',
                        borderRadius: 6,
                        border: `1px solid ${autoCeilingEnabled ? activeColor : borderCol}`,
                        background: autoCeilingEnabled
                          ? lightTheme
                            ? activeColor
                            : `rgba(${activeRgb}, 0.24)`
                          : 'transparent',
                        color: autoCeilingEnabled ? '#FFFFFF' : fgMuted,
                        fontSize: 10,
                        fontWeight: 600,
                        cursor: 'default',
                        opacity: autoCeilingEnabled ? 1 : 0.45,
                      }}
                    >
                      应用
                    </button>
                  </div>
                </div>
                <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                  <span className="tabular" style={{ fontSize: 9, color: fgMuted, width: 26 }}>1800</span>
                  <input
                    type="range"
                    aria-label="EC 自动最大目标上限转速"
                    className="tray-fan-slider"
                    min={RPM_MIN}
                    max={RPM_MAX}
                    step={RPM_STEP}
                    disabled={!autoCeilingEnabled}
                    value={autoCeilingRpm}
                    onChange={(e) => setAutoCeilingRpm(Number(e.target.value))}
                    style={{
                      background: `linear-gradient(to right, ${activeColor} 0%, ${activeColor} ${autoPct}%, ${trackRest} ${autoPct}%, ${trackRest} 100%)`,
                    }}
                  />
                  <span className="tabular" style={{ fontSize: 9, color: fgMuted, width: 26, textAlign: 'right' }}>5800</span>
                </div>
              </>
            )}

            {fanTab === 'fixed' && (
              <>
                <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 6 }}>
                  <span style={{ fontSize: 10.5, fontWeight: 540, color: fgPrimary }}>CPU · GPU 共同固定转速</span>
                  <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                    <span className="tabular" style={{ fontSize: 10.5, fontWeight: 600, color: fgPrimary }}>
                      {fixedRpm} RPM
                    </span>
                    <button
                      type="button"
                      onClick={() => applyFanFixed(fixedRpm)}
                      style={{
                        height: 22,
                        padding: '0 9px',
                        borderRadius: 6,
                        border: `1px solid ${activeColor}`,
                        background: lightTheme ? activeColor : `rgba(${activeRgb}, 0.24)`,
                        color: '#FFFFFF',
                        fontSize: 10,
                        fontWeight: 600,
                        cursor: 'default',
                      }}
                    >
                      应用
                    </button>
                  </div>
                </div>
                <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                  <span className="tabular" style={{ fontSize: 9, color: fgMuted, width: 26 }}>1800</span>
                  <input
                    type="range"
                    aria-label="CPU GPU 共同固定转速"
                    className="tray-fan-slider"
                    min={RPM_MIN}
                    max={RPM_MAX}
                    step={RPM_STEP}
                    value={fixedRpm}
                    onChange={(e) => setFixedRpm(Number(e.target.value))}
                    style={{
                      background: `linear-gradient(to right, ${activeColor} 0%, ${activeColor} ${fixedPct}%, ${trackRest} ${fixedPct}%, ${trackRest} 100%)`,
                    }}
                  />
                  <span className="tabular" style={{ fontSize: 9, color: fgMuted, width: 26, textAlign: 'right' }}>5800</span>
                </div>
              </>
            )}

            {fanTab === 'strong' && (
              <div
                style={{
                  height: 44,
                  padding: '0 10px',
                  borderRadius: 9,
                  background: `rgba(${strongRgb}, ${lightTheme ? 0.10 : 0.14})`,
                  border: `1px solid rgba(${strongRgb}, 0.36)`,
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'space-between',
                  gap: 8,
                }}
              >
                <div style={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
                  <span style={{ fontSize: 11, fontWeight: 620, color: strongHex }}>
                    {boot.strongCoolingActive ? '双风扇全速散热运行中' : '强冷全速待命'}
                  </span>
                  <span style={{ fontSize: 9.5, color: fgMuted }}>不改变当前性能模式</span>
                </div>
                <button
                  type="button"
                  onClick={() => toggleStrongCooling(!boot.strongCoolingActive)}
                  style={{
                    height: 26,
                    padding: '0 10px',
                    borderRadius: 7,
                    border: `1px solid ${strongHex}`,
                    background: boot.strongCoolingActive ? strongHex : 'transparent',
                    color: boot.strongCoolingActive ? '#FFFFFF' : strongHex,
                    fontSize: 10.5,
                    fontWeight: 600,
                    cursor: 'default',
                    flexShrink: 0,
                  }}
                >
                  {boot.strongCoolingActive ? '关闭强冷' : '立即开启'}
                </button>
              </div>
            )}
          </div>
        </div>

        {/* 5. Quick Controls Section + 3×2 Grid */}
        <div style={{ flex: 1, minHeight: 132, display: 'flex', flexDirection: 'column', gap: 7, justifyContent: 'center' }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
            <span style={{ fontSize: 10.5, color: fgMuted, fontWeight: 560 }}>快捷控制</span>
            <button
              type="button"
              onClick={() => void bridge.openMainPage('home')}
              style={{ background: 'transparent', border: 'none', padding: 0, color: fgMuted, fontSize: 10, cursor: 'default' }}
            >
              编辑
            </button>
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gridTemplateRows: 'repeat(2, 56px)', gap: 8 }}>
            {quickKeys.slice(0, 6).map((key) => {
              const info = QUICK_META[key];
              const isOn = !!boot.quickSettings.values[key] || (key === 'strongCooling' && boot.strongCoolingActive);
              const tileBg = isOn
                ? lightTheme
                  ? `linear-gradient(145deg, ${lAcc.hex} 0%, ${lAcc.deep} 100%)`
                  : `rgba(${meta.rgb}, 0.26)`
                : bgCard;
              const tileBorder = isOn ? activeColor : borderCol;
              const tileFg = isOn ? '#FFFFFF' : fgPrimary;
              const tileIconColor = isOn ? '#FFFFFF' : iconInactiveColor;
              const tileShadow = isOn
                ? lightTheme
                  ? `0 4px 12px rgba(${lAcc.rgb}, 0.28)`
                  : `inset 0 1px 0 rgba(255, 255, 255, 0.16), 0 0 14px rgba(${meta.rgb}, 0.20)`
                : cardShadow;

              return (
                <button
                  key={key}
                  type="button"
                  className={`tray-quick-tile ${isOn ? 'is-on' : ''}`}
                  onClick={() => toggleQuick(key)}
                  style={{
                    borderRadius: 11,
                    border: `1px solid ${tileBorder}`,
                    background: tileBg,
                    boxShadow: tileShadow,
                    color: tileFg,
                    display: 'flex',
                    flexDirection: 'column',
                    alignItems: 'center',
                    justifyContent: 'center',
                    gap: 4,
                    cursor: 'default',
                  }}
                >
                  <KineticIcon name={info.icon} size={19} active={isOn} colorOverride={tileIconColor} />
                  <span style={{ fontSize: 10.5, fontWeight: isOn ? 620 : 520 }}>{info.label}</span>
                </button>
              );
            })}
          </div>
        </div>

        {/* 6. Clean Footer Bar (28px) */}
        <div style={{ height: 28, flexShrink: 0, borderTop: `1px solid ${borderCol}`, paddingTop: 6, display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 10.5 }}>
          <button
            type="button"
            onClick={() => void bridge.setQuickSetting('keepAwake', false)}
            style={{ background: 'transparent', border: 'none', color: fgMuted, display: 'inline-flex', alignItems: 'center', gap: 5, padding: 0, cursor: 'default', fontWeight: 520 }}
          >
            <MorphIcon icon={MonitorOff} size={13.5} color={fgMuted} strokeWidth={1.9} reducedMotion="user" />
            <span>息屏</span>
          </button>
          <button
            type="button"
            onClick={() => void bridge.openMainPage('home')}
            style={{ background: 'transparent', border: 'none', color: fgPrimary, fontWeight: 620, display: 'inline-flex', alignItems: 'center', gap: 5, padding: 0, cursor: 'default' }}
          >
            <span>开启控制台</span>
            <MorphIcon icon={ExternalLink} size={12.5} color={fgPrimary} strokeWidth={2} reducedMotion="user" />
          </button>
        </div>
      </div>

      {/* C++终版 Two-Step Selector Overlays: Modes → 3-Preset Drill-down / Strategies */}
      {overlay !== 'none' && (
        <div
          onMouseDown={() => setOverlay('none')}
          style={{
            position: 'absolute',
            inset: 0,
            zIndex: 20,
            background: lightTheme ? 'rgba(15, 23, 42, 0.20)' : 'rgba(0, 0, 0, 0.44)',
            backdropFilter: 'blur(5px)',
            WebkitBackdropFilter: 'blur(5px)',
          }}
        >
          <div
            className="popover-animate"
            onMouseDown={(e) => e.stopPropagation()}
            style={{
              margin: '126px 16px 0',
              padding: 13,
              borderRadius: 13,
              background: lightTheme ? 'rgba(255, 255, 255, 0.97)' : 'rgba(18, 24, 36, 0.97)',
              border: `1px solid ${borderCol}`,
              boxShadow: lightTheme ? '0 18px 40px rgba(15, 23, 42, 0.18)' : '0 20px 44px rgba(0, 0, 0, 0.56)',
              display: 'flex',
              flexDirection: 'column',
              gap: 10,
            }}
          >
            {overlay === 'modes' && (
              <>
                <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                  <span style={{ fontSize: 12, fontWeight: 640, color: fgPrimary }}>选择性能模式</span>
                  <span style={{ fontSize: 9.5, color: fgMuted }}>点击右侧 › 展开 3 个预设</span>
                </div>
                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 7 }}>
                  {(['office', 'gaming', 'turbo', 'custom1', 'custom2', 'custom3'] as ControlModeId[]).map((mid) => {
                    const m = MODE_META[mid];
                    const ma = lightTheme ? LIGHT_ACCENT[mid] : { hex: m.accent, rgb: m.rgb };
                    const active = boot.activeMode === mid;
                    return (
                      <div
                        key={mid}
                        style={{
                          position: 'relative',
                          height: 58,
                          borderRadius: 10,
                          border: `1px solid ${active ? ma.hex : borderCol}`,
                          background: active
                            ? lightTheme
                              ? `rgba(${ma.rgb}, 0.12)`
                              : `rgba(${ma.rgb}, 0.22)`
                            : bgCard,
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
                            size={17}
                            active={active}
                            colorOverride={active ? ma.hex : iconInactiveColor}
                          />
                          <span style={{ fontSize: 10.5, fontWeight: 600 }}>{m.label}</span>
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
                            width: 22,
                            background: 'transparent',
                            border: 'none',
                            borderLeft: `1px solid ${borderCol}`,
                            color: fgMuted,
                            padding: 0,
                            display: 'grid',
                            placeItems: 'center',
                            cursor: 'default',
                          }}
                        >
                          <MorphIcon icon={ChevronRight} size={12} color={fgMuted} strokeWidth={2} reducedMotion="user" />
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
                    onClick={() => setOverlay('modes')}
                    style={{
                      display: 'inline-flex',
                      alignItems: 'center',
                      gap: 3,
                      height: 24,
                      padding: '0 8px 0 4px',
                      borderRadius: 7,
                      border: `1px solid ${borderCol}`,
                      background: bgSubtlePill,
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
                  <span style={{ width: 46 }} />
                </div>

                <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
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
                          padding: '9px 11px',
                          borderRadius: 9,
                          border: `1px solid ${isUsing ? bAcc.hex : borderCol}`,
                          background: isUsing
                            ? lightTheme
                              ? `rgba(${bAcc.rgb}, 0.12)`
                              : `rgba(${bAcc.rgb}, 0.22)`
                            : bgCard,
                          display: 'grid',
                          gridTemplateColumns: '16px 1fr auto',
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
                            background: isUsing ? 'rgba(32, 138, 85, 0.88)' : bgSubtlePill,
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
                  onClick={() => void bridge.openMainPage('performance')}
                  style={{
                    height: 32,
                    borderRadius: 8,
                    border: `1px solid ${borderCol}`,
                    background: 'transparent',
                    color: fgMuted,
                    fontSize: 11,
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
                <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
                  {STRATEGY_META.map((s) => {
                    const active = boot.automationConfig.strategy === s.id;
                    return (
                      <button
                        key={s.id}
                        type="button"
                        onClick={() => selectStrategy(s.id)}
                        style={{
                          width: '100%',
                          padding: '9px 11px',
                          borderRadius: 9,
                          border: `1px solid ${active ? activeColor : borderCol}`,
                          background: active
                            ? lightTheme
                              ? `rgba(${activeRgb}, 0.12)`
                              : `rgba(${activeRgb}, 0.22)`
                            : bgCard,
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
    </div>
  );
}
