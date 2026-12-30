import { useEffect, useRef, useState } from 'react';
import { flushSync } from 'react-dom';
import { listen } from '@tauri-apps/api/event';
import { MorphIcon } from 'morphicons/react';
import { ExternalLink, MonitorOff, Moon, Settings, Sun } from 'lucide';
import { bridge } from '../api/bridge';
import {
  MODE_META,
  type BootstrapPayload,
  type ControlModeId,
  type QuickSettingKey,
  type TurboBranchTier,
} from '../types/contracts';
import { KineticIcon } from './KineticIcon';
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

/**
 * Tray Quick Console (380 × 504):
 * - Native Windows 11 DWM hardware rounded corners (flush edge-to-edge inside Tauri, zero double border/corner gap).
 * - Circular View Transition ripple expanding outward from the Sun/Moon toggle button.
 * - Full high-contrast Dark & Light Mode control/icon palette powered by morphicons + lucide.
 */
export function TrayQuickConsole() {
  const [boot, setBoot] = useState<BootstrapPayload | null>(null);
  const [lightTheme, setLightTheme] = useState<boolean>(loadInitialLightTheme);
  const [powerLabel, setPowerLabel] = useState<'能效' | '平衡' | '性能'>('平衡');
  const [overlay, setOverlay] = useState<'none' | 'modes' | 'fan'>('none');
  const [quickKeys] = useState<QuickSettingKey[]>(loadQuickKeys);
  const themeBtnRef = useRef<HTMLButtonElement | null>(null);

  const syncAccentVars = (mode: ControlModeId, isLight: boolean) => {
    const acc = isLight ? LIGHT_ACCENT[mode] : { hex: MODE_META[mode].accent, rgb: MODE_META[mode].rgb };
    document.documentElement.style.setProperty('--accent', acc.hex);
    document.documentElement.style.setProperty('--accent-rgb', acc.rgb);
  };

  useEffect(() => {
    let alive = true;
    const load = () => {
      void bridge.getBootstrap().then((data) => {
        if (!alive) return;
        setBoot(data);
        syncAccentVars(data.activeMode, lightTheme);
      });
    };
    load();

    const timer = window.setInterval(() => {
      void bridge.getTelemetry().then((snap) => {
        if (!alive) return;
        setBoot((prev) => (prev ? { ...prev, telemetry: snap } : prev));
      });
    }, 1000);

    let unlisten: (() => void) | undefined;
    if (bridge.isTauri()) {
      void listen('xisura-state-changed', () => load()).then((fn) => {
        unlisten = fn;
      });
    }

    return () => {
      alive = false;
      window.clearInterval(timer);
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

  const bgPanel = lightTheme
    ? 'linear-gradient(160deg, #F5F8FC 0%, #E7EEF7 100%)'
    : 'linear-gradient(160deg, #161E2C 0%, #0E131D 100%)';
  const bgCard = lightTheme ? 'rgba(255, 255, 255, 0.90)' : 'rgba(28, 36, 51, 0.80)';
  const cardShadow = lightTheme
    ? '0 2px 8px rgba(15, 23, 42, 0.055), inset 0 1px 0 rgba(255, 255, 255, 0.9)'
    : 'inset 0 1px 0 rgba(255, 255, 255, 0.08)';
  const borderCol = lightTheme ? 'rgba(15, 23, 42, 0.09)' : 'rgba(255, 255, 255, 0.13)';
  const fgPrimary = lightTheme ? '#0F172A' : '#F1F5F9';
  const fgMuted = lightTheme ? '#475569' : '#94A3B8';
  const iconInactiveColor = lightTheme ? '#334155' : 'rgba(255, 255, 255, 0.80)';
  const activeColor = lightTheme ? lAcc.hex : meta.accent;
  const activeRgb = lightTheme ? lAcc.rgb : meta.rgb;

  const selectMode = (mode: ControlModeId) => {
    setBoot((prev) => (prev ? { ...prev, activeMode: mode } : prev));
    syncAccentVars(mode, lightTheme);
    void bridge.setMode(mode);
    setOverlay('none');
  };

  const selectTurboTier = (tier: TurboBranchTier) => {
    setBoot((prev) => (prev ? { ...prev, activeMode: 'turbo', turboTier: tier } : prev));
    syncAccentVars('turbo', lightTheme);
    void bridge.applyTurboBranch(tier);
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

  const modeDisplayName =
    boot.activeMode === 'turbo'
      ? boot.turboTier === 'quiet'
        ? '静音狂飙'
        : boot.turboTier === 'extreme'
        ? '极限狂飙'
        : '狂飙'
      : meta.label;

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
          background: `linear-gradient(135deg, rgba(${activeRgb}, ${lightTheme ? 0.12 : 0.19}) 0%, rgba(${activeRgb}, ${lightTheme ? 0.03 : 0.04}) 48%, transparent 100%)`,
          pointerEvents: 'none',
        }}
      />

      <div
        style={{
          position: 'relative',
          zIndex: 1,
          height: '100%',
          padding: 16,
          display: 'grid',
          gridTemplateRows: '36px 68px 104px 18px 1fr 30px',
          rowGap: 10,
        }}
      >
        {/* Row 1: Header */}
        <div style={{ display: 'grid', gridTemplateColumns: '32px 1fr auto', columnGap: 9, alignItems: 'center' }}>
          <img src={WAVE_LOGO_BY_MODE[boot.activeMode]} alt="XISURA" width={32} height={32} style={{ display: 'block' }} />
          <div style={{ display: 'flex', flexDirection: 'column', lineHeight: 1.15 }}>
            <span style={{ fontSize: 14, fontWeight: 700, letterSpacing: '0.03em' }}>XISURA</span>
            <span style={{ fontSize: 10, color: fgMuted, letterSpacing: '0.08em' }}>快捷控制台</span>
          </div>
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
            <button
              type="button"
              className="tray-pill-btn"
              onClick={() => setPowerLabel((p) => (p === '能效' ? '平衡' : p === '平衡' ? '性能' : '能效'))}
              style={{
                height: 26,
                padding: '0 9px',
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
                height: 26,
                padding: '0 9px',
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
                width: 28,
                height: 28,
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
                size={16}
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
                width: 28,
                height: 28,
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
                size={16}
                color={fgPrimary}
                strokeWidth={1.9}
                spring="snappy"
                reducedMotion="user"
              />
            </button>
          </div>
        </div>

        {/* Row 2: Active Mode Selector + Adaptive Switch */}
        <div style={{ display: 'grid', gridTemplateColumns: '1fr auto', alignItems: 'center', columnGap: 10 }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
            <span style={{ fontSize: 10, color: fgMuted }}>当前性能模式</span>
            <button
              type="button"
              onClick={() => setOverlay((v) => (v === 'modes' ? 'none' : 'modes'))}
              style={{
                display: 'inline-flex',
                alignItems: 'center',
                gap: 8,
                background: 'transparent',
                border: 'none',
                padding: 0,
                color: fgPrimary,
                cursor: 'default',
                textAlign: 'left',
              }}
            >
              <span style={{ fontSize: 25, fontWeight: 700, lineHeight: 1.1 }}>{modeDisplayName}</span>
              <svg
                width="11"
                height="11"
                viewBox="0 0 12 12"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.9"
                strokeLinecap="round"
                strokeLinejoin="round"
                style={{ transform: overlay === 'modes' ? 'rotate(180deg)' : 'none', transition: 'transform 0.2s ease' }}
              >
                <path d="M2.5 4.5L6 8L9.5 4.5" />
              </svg>
            </button>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', gap: 8, marginTop: 14 }}>
            <span style={{ fontSize: 11, fontWeight: 600, color: fgPrimary }}>自适应模式</span>
            <button
              type="button"
              aria-label="自适应模式"
              className={`toggle ${boot.automationConfig.enabled ? 'on' : ''}`}
              onClick={toggleAuto}
            />
          </div>
        </div>

        {/* Row 3: Dual Telemetry Cards */}
        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', columnGap: 8 }}>
          <div
            style={{
              borderRadius: 12,
              background: bgCard,
              border: `1px solid ${borderCol}`,
              boxShadow: cardShadow,
              padding: '10px 11px',
              display: 'flex',
              flexDirection: 'column',
              justifyContent: 'space-between',
            }}
            className="tabular"
          >
            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10.5 }}>
              <strong>CPU</strong>
              <span style={{ color: fgMuted }}>{t.cpuUsagePercent != null ? `${t.cpuUsagePercent.toFixed(0)}% 负载` : '-- 负载'}</span>
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
              <strong style={{ fontSize: 22, fontWeight: 700 }}>{t.cpuTempC != null ? `${t.cpuTempC.toFixed(0)} °C` : '-- °C'}</strong>
              <span style={{ fontSize: 10.5, color: fgMuted }}>{t.cpuPackagePowerW != null ? `${t.cpuPackagePowerW.toFixed(0)} W` : '-- W'}</span>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 1, fontSize: 9.5, color: fgMuted }}>
              <span>风扇 {t.cpuFanRpm != null ? `${t.cpuFanRpm} RPM` : '-- RPM'}</span>
              <span>内存 {memUsed} / {memTotal} GB</span>
            </div>
          </div>

          <div
            style={{
              borderRadius: 12,
              background: bgCard,
              border: `1px solid ${borderCol}`,
              boxShadow: cardShadow,
              padding: '10px 11px',
              display: 'flex',
              flexDirection: 'column',
              justifyContent: 'space-between',
            }}
            className="tabular"
          >
            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10.5 }}>
              <strong>GPU</strong>
              <span style={{ color: fgMuted }}>{t.gpuUsagePercent != null ? `${t.gpuUsagePercent.toFixed(0)}% 负载` : '-- 负载'}</span>
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
              <strong style={{ fontSize: 22, fontWeight: 700 }}>{t.gpuTempC != null ? `${t.gpuTempC.toFixed(0)} °C` : '-- °C'}</strong>
              <span style={{ fontSize: 10.5, color: fgMuted }}>{t.gpuPowerW != null ? `${t.gpuPowerW.toFixed(0)} W` : '-- W'}</span>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 1, fontSize: 9.5, color: fgMuted }}>
              <span>风扇 {t.gpuFanRpm != null ? `${t.gpuFanRpm} RPM` : '-- RPM'}</span>
              <span>{t.acPowerConnected ? `交流电 · ${t.batteryPercent ?? '--'}%` : `电池 · ${t.batteryPercent ?? '--'}%`}</span>
            </div>
          </div>
        </div>

        {/* Row 4: Section label */}
        <span style={{ fontSize: 10.5, color: fgMuted, alignSelf: 'center', fontWeight: 560 }}>快捷控制</span>

        {/* Row 5: 3×2 Quick Toggle Grid (high-contrast Light Mode + crisp Dark Mode) */}
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gridTemplateRows: 'repeat(2, 62px)', gap: 9, alignContent: 'center' }}>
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
                <KineticIcon name={info.icon} size={20} active={isOn} colorOverride={tileIconColor} />
                <span style={{ fontSize: 10.5, fontWeight: isOn ? 620 : 520 }}>{info.label}</span>
              </button>
            );
          })}
        </div>

        {/* Row 6: Footer Bar */}
        <div style={{ borderTop: `1px solid ${borderCol}`, paddingTop: 6, display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 10.5 }}>
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 14 }}>
            <button
              type="button"
              onClick={() => setOverlay((v) => (v === 'fan' ? 'none' : 'fan'))}
              style={{ background: 'transparent', border: 'none', color: fgMuted, display: 'inline-flex', alignItems: 'center', gap: 5, padding: 0, cursor: 'default', fontWeight: 520 }}
            >
              <KineticIcon
                name="strong-cooling"
                size={14}
                active={boot.strongCoolingActive}
                colorOverride={boot.strongCoolingActive ? (lightTheme ? '#E11D48' : '#FF3B5C') : fgMuted}
              />
              <span>风扇控制</span>
            </button>
            <button
              type="button"
              onClick={() => void bridge.setQuickSetting('keepAwake', false)}
              style={{ background: 'transparent', border: 'none', color: fgMuted, display: 'inline-flex', alignItems: 'center', gap: 5, padding: 0, cursor: 'default', fontWeight: 520 }}
            >
              <MorphIcon icon={MonitorOff} size={13.5} color={fgMuted} strokeWidth={1.9} reducedMotion="user" />
              <span>息屏</span>
            </button>
          </div>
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

      {/* Inline Selector Overlay (Modes + 3-Tier Turbo / Fan Strong Cooling) */}
      {overlay !== 'none' && (
        <div
          onMouseDown={() => setOverlay('none')}
          style={{
            position: 'absolute',
            inset: 0,
            zIndex: 20,
            background: lightTheme ? 'rgba(15, 23, 42, 0.20)' : 'rgba(0, 0, 0, 0.38)',
            backdropFilter: 'blur(4px)',
          }}
        >
          <div
            className="popover-animate"
            onMouseDown={(e) => e.stopPropagation()}
            style={{
              margin: '120px 16px 0',
              padding: 12,
              borderRadius: 12,
              background: lightTheme ? 'rgba(255, 255, 255, 0.97)' : '#121824',
              border: `1px solid ${borderCol}`,
              boxShadow: lightTheme ? '0 16px 36px rgba(15, 23, 42, 0.16)' : '0 16px 36px rgba(0, 0, 0, 0.50)',
              display: 'flex',
              flexDirection: 'column',
              gap: 10,
            }}
          >
            {overlay === 'modes' ? (
              <>
                <span style={{ fontSize: 11.5, fontWeight: 620, color: fgPrimary }}>切换性能模式</span>
                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 6 }}>
                  {(['office', 'gaming', 'turbo', 'custom1', 'custom2', 'custom3'] as ControlModeId[]).map((mid) => {
                    const m = MODE_META[mid];
                    const ma = lightTheme ? LIGHT_ACCENT[mid] : { hex: m.accent, rgb: m.rgb };
                    const active = boot.activeMode === mid;
                    return (
                      <button
                        key={mid}
                        type="button"
                        onClick={() => selectMode(mid)}
                        style={{
                          height: 54,
                          borderRadius: 9,
                          border: `1px solid ${active ? ma.hex : borderCol}`,
                          background: active
                            ? lightTheme
                              ? `rgba(${ma.rgb}, 0.14)`
                              : `rgba(${ma.rgb}, 0.22)`
                            : bgCard,
                          color: fgPrimary,
                          fontSize: 12,
                          fontWeight: 600,
                          display: 'flex',
                          flexDirection: 'column',
                          alignItems: 'center',
                          justifyContent: 'center',
                          gap: 3,
                          cursor: 'default',
                        }}
                      >
                        <span style={{ width: 8, height: 8, borderRadius: '50%', background: ma.hex }} />
                        {m.label}
                      </button>
                    );
                  })}
                </div>
                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 6, borderTop: `1px solid ${borderCol}`, paddingTop: 8 }}>
                  {([['quiet', '静音狂飙'], ['standard', '默认狂飙'], ['extreme', '极限狂飙']] as const).map(([tid, lbl]) => {
                    const active = boot.activeMode === 'turbo' && boot.turboTier === tid;
                    return (
                      <button
                        key={tid}
                        type="button"
                        onClick={() => selectTurboTier(tid)}
                        style={{
                          height: 30,
                          borderRadius: 7,
                          border: `1px solid ${active ? '#E11D48' : borderCol}`,
                          background: active ? (lightTheme ? 'rgba(225, 29, 72, 0.12)' : 'rgba(255, 36, 56, 0.22)') : 'transparent',
                          color: active ? (lightTheme ? '#BE123C' : '#FFFFFF') : fgPrimary,
                          fontSize: 11,
                          fontWeight: active ? 650 : 520,
                          cursor: 'default',
                        }}
                      >
                        {lbl}
                      </button>
                    );
                  })}
                </div>
              </>
            ) : (
              <>
                <span style={{ fontSize: 11.5, fontWeight: 620, color: fgPrimary }}>快捷风扇控制</span>
                <button
                  type="button"
                  onClick={() => {
                    const next = !boot.strongCoolingActive;
                    setBoot((prev) => (prev ? { ...prev, strongCoolingActive: next } : prev));
                    void bridge.setStrongCooling(next);
                  }}
                  style={{
                    height: 38,
                    borderRadius: 9,
                    border: `1px solid ${boot.strongCoolingActive ? '#E11D48' : borderCol}`,
                    background: boot.strongCoolingActive
                      ? lightTheme
                        ? 'linear-gradient(145deg, #E11D48 0%, #BE123C 100%)'
                        : 'rgba(255, 36, 79, 0.28)'
                      : bgCard,
                    color: boot.strongCoolingActive ? '#FFFFFF' : fgPrimary,
                    fontSize: 12.5,
                    fontWeight: 600,
                    cursor: 'default',
                  }}
                >
                  {boot.strongCoolingActive ? '强冷散热 · 已开启（点击关闭）' : '开启强冷散热（全速）'}
                </button>
                <button
                  type="button"
                  onClick={() => void bridge.openMainPage('fan')}
                  style={{
                    height: 34,
                    borderRadius: 9,
                    border: `1px solid ${borderCol}`,
                    background: 'transparent',
                    color: fgMuted,
                    fontSize: 11.5,
                    cursor: 'default',
                  }}
                >
                  打开完整风扇曲线调节 →
                </button>
              </>
            )}
          </div>
        </div>
      )}
    </div>
  );
}
