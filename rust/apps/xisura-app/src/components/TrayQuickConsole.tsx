import { useEffect, useState } from 'react';
import { listen } from '@tauri-apps/api/event';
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

const QUICK_KEYS_DEFAULT: QuickSettingKey[] = [
  'wifi',
  'bluetooth',
  'fnLock',
  'winKeyLock',
  'touchpad',
  'lidLogo',
];

const QUICK_STORAGE_KEY = 'xisura.quickMenu.visible.v2';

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

/**
 * 1:1 port of release108 Prototype/TrayQuickConsoleWindow.xaml (380 × 504)
 * with optical micro-frosted glass, light/dark toggle, 6 modes + 3-tier turbo picker,
 * live CPU/GPU telemetry, quick control grid & bottom fan/display/open actions.
 */
export function TrayQuickConsole() {
  const [boot, setBoot] = useState<BootstrapPayload | null>(null);
  const [lightTheme, setLightTheme] = useState(false);
  const [powerLabel, setPowerLabel] = useState<'能效' | '平衡' | '性能'>('平衡');
  const [overlay, setOverlay] = useState<'none' | 'modes' | 'fan'>('none');
  const [quickKeys] = useState<QuickSettingKey[]>(loadQuickKeys);

  useEffect(() => {
    let alive = true;
    const load = () => {
      void bridge.getBootstrap().then((data) => {
        if (!alive) return;
        setBoot(data);
        const meta = MODE_META[data.activeMode];
        document.documentElement.style.setProperty('--accent', meta.accent);
        document.documentElement.style.setProperty('--accent-rgb', meta.rgb);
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
  }, []);

  if (!boot) {
    return (
      <div style={{ width: '100vw', height: '100vh', display: 'grid', placeItems: 'center', background: '#0e131d', color: '#94a3b8', fontSize: 12 }}>
        正在连接…
      </div>
    );
  }

  const meta = MODE_META[boot.activeMode];
  const t = boot.telemetry;
  const memUsed = t.ramUsedMb != null ? (t.ramUsedMb / 1024).toFixed(1) : '--';
  const memTotal = t.ramTotalMb != null ? (t.ramTotalMb / 1024).toFixed(1) : '--';
  const isHighHz = (t.refreshRateHz ?? 240) > 100;
  const hzText = t.refreshRateHz != null ? `${t.refreshRateHz} Hz` : isHighHz ? '240 Hz' : '60 Hz';

  const bgPanel = lightTheme ? 'rgba(244, 247, 252, 0.96)' : 'linear-gradient(160deg, #161e2c 0%, #0e131d 100%)';
  const bgCard = lightTheme ? 'rgba(255, 255, 255, 0.88)' : 'rgba(28, 36, 51, 0.82)';
  const borderCol = lightTheme ? 'rgba(15, 23, 42, 0.14)' : 'rgba(255, 255, 255, 0.14)';
  const fgPrimary = lightTheme ? '#0f172a' : '#f0f3f9';
  const fgMuted = lightTheme ? '#526277' : '#98a6bc';

  const selectMode = (mode: ControlModeId) => {
    setBoot((prev) => (prev ? { ...prev, activeMode: mode } : prev));
    document.documentElement.style.setProperty('--accent', MODE_META[mode].accent);
    document.documentElement.style.setProperty('--accent-rgb', MODE_META[mode].rgb);
    void bridge.setMode(mode);
    setOverlay('none');
  };

  const selectTurboTier = (tier: TurboBranchTier) => {
    setBoot((prev) => (prev ? { ...prev, activeMode: 'turbo', turboTier: tier } : prev));
    document.documentElement.style.setProperty('--accent', MODE_META.turbo.accent);
    document.documentElement.style.setProperty('--accent-rgb', MODE_META.turbo.rgb);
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
      style={{
        position: 'relative',
        width: '100vw',
        height: '100vh',
        background: bgPanel,
        color: fgPrimary,
        overflow: 'hidden',
        userSelect: 'none',
        border: `1px solid ${borderCol}`,
        borderRadius: 16,
        boxSizing: 'border-box',
      }}
    >
      {/* Ambient mode corner glow */}
      <div
        aria-hidden="true"
        style={{
          position: 'absolute',
          inset: 0,
          background: `linear-gradient(135deg, rgba(${meta.rgb}, ${lightTheme ? 0.14 : 0.18}) 0%, rgba(${meta.rgb}, 0.04) 48%, transparent 100%)`,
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
              onClick={() => setPowerLabel((p) => (p === '能效' ? '平衡' : p === '平衡' ? '性能' : '能效'))}
              style={{
                height: 26,
                padding: '0 8px',
                borderRadius: 8,
                background: bgCard,
                border: `1px solid ${borderCol}`,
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
              onClick={() => toggleQuick('highRefresh')}
              style={{
                height: 26,
                padding: '0 8px',
                borderRadius: 8,
                background: bgCard,
                border: `1px solid ${borderCol}`,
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
              type="button"
              onClick={() => setLightTheme((v) => !v)}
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
              {lightTheme ? (
                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round">
                  <path d="M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z" />
                </svg>
              ) : (
                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round">
                  <circle cx="12" cy="12" r="4" />
                  <path d="M12 2v2M12 20v2M4.93 4.93l1.41 1.41M17.66 17.66l1.41 1.41M2 12h2M20 12h2M6.34 17.66l-1.41 1.41M19.07 4.93l-1.41 1.41" />
                </svg>
              )}
            </button>
            <button
              type="button"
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
              <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round">
                <circle cx="12" cy="12" r="3" />
                <path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9c.26.604.852.997 1.51 1H21a2 2 0 1 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z" />
              </svg>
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
              <svg width="11" height="11" viewBox="0 0 12 12" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round" style={{ transform: overlay === 'modes' ? 'rotate(180deg)' : 'none', transition: 'transform 0.2s ease' }}>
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
          <div style={{ borderRadius: 12, background: bgCard, border: `1px solid ${borderCol}`, padding: '10px 11px', display: 'flex', flexDirection: 'column', justifyContent: 'space-between' }} className="tabular">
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

          <div style={{ borderRadius: 12, background: bgCard, border: `1px solid ${borderCol}`, padding: '10px 11px', display: 'flex', flexDirection: 'column', justifyContent: 'space-between' }} className="tabular">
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
        <span style={{ fontSize: 10.5, color: fgMuted, alignSelf: 'center' }}>快捷控制</span>

        {/* Row 5: 3×2 Quick Toggle Grid */}
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gridTemplateRows: 'repeat(2, 62px)', gap: 9, alignContent: 'center' }}>
          {quickKeys.slice(0, 6).map((key) => {
            const info = QUICK_META[key];
            const isOn = !!boot.quickSettings.values[key] || (key === 'strongCooling' && boot.strongCoolingActive);
            return (
              <button
                key={key}
                type="button"
                onClick={() => toggleQuick(key)}
                style={{
                  borderRadius: 11,
                  border: `1px solid ${isOn ? meta.accent : borderCol}`,
                  background: isOn ? `rgba(${meta.rgb}, ${lightTheme ? 0.2 : 0.24})` : bgCard,
                  color: fgPrimary,
                  display: 'flex',
                  flexDirection: 'column',
                  alignItems: 'center',
                  justifyContent: 'center',
                  gap: 4,
                  cursor: 'default',
                  transition: 'border-color 0.2s ease, background 0.2s ease',
                }}
              >
                <KineticIcon name={info.icon} size={20} active={isOn} />
                <span style={{ fontSize: 10.5, fontWeight: isOn ? 600 : 480 }}>{info.label}</span>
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
              style={{ background: 'transparent', border: 'none', color: fgMuted, display: 'inline-flex', alignItems: 'center', gap: 5, padding: 0, cursor: 'default' }}
            >
              <KineticIcon name="strong-cooling" size={14} active={boot.strongCoolingActive} />
              <span>风扇控制</span>
            </button>
            <button
              type="button"
              onClick={() => void bridge.setQuickSetting('keepAwake', false)}
              style={{ background: 'transparent', border: 'none', color: fgMuted, display: 'inline-flex', alignItems: 'center', gap: 5, padding: 0, cursor: 'default' }}
            >
              <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round">
                <rect x="2" y="3" width="20" height="14" rx="2" />
                <path d="M8 21h8M12 17v4" />
              </svg>
              <span>息屏</span>
            </button>
          </div>
          <button
            type="button"
            onClick={() => void bridge.openMainPage('home')}
            style={{ background: 'transparent', border: 'none', color: fgPrimary, fontWeight: 600, display: 'inline-flex', alignItems: 'center', gap: 5, padding: 0, cursor: 'default' }}
          >
            <span>开启控制台</span>
            <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
              <path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6M15 3h6v6M10 14L21 3" />
            </svg>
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
            background: 'rgba(0, 0, 0, 0.35)',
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
              background: lightTheme ? '#f8fafc' : '#121824',
              border: `1px solid ${borderCol}`,
              boxShadow: '0 16px 36px rgba(0,0,0,0.5)',
              display: 'flex',
              flexDirection: 'column',
              gap: 10,
            }}
          >
            {overlay === 'modes' ? (
              <>
                <span style={{ fontSize: 11.5, fontWeight: 600 }}>切换性能模式</span>
                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 6 }}>
                  {(['office', 'gaming', 'turbo', 'custom1', 'custom2', 'custom3'] as ControlModeId[]).map((mid) => {
                    const m = MODE_META[mid];
                    const active = boot.activeMode === mid;
                    return (
                      <button
                        key={mid}
                        type="button"
                        onClick={() => selectMode(mid)}
                        style={{
                          height: 54,
                          borderRadius: 9,
                          border: `1px solid ${active ? m.accent : borderCol}`,
                          background: active ? `rgba(${m.rgb}, 0.22)` : bgCard,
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
                        <span style={{ width: 8, height: 8, borderRadius: '50%', background: m.accent }} />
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
                          border: `1px solid ${active ? '#ff2438' : borderCol}`,
                          background: active ? 'rgba(255, 36, 56, 0.22)' : 'transparent',
                          color: fgPrimary,
                          fontSize: 11,
                          fontWeight: active ? 650 : 500,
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
                <span style={{ fontSize: 11.5, fontWeight: 600 }}>快捷风扇控制</span>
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
                    border: `1px solid ${boot.strongCoolingActive ? '#ff244f' : borderCol}`,
                    background: boot.strongCoolingActive ? 'rgba(255, 36, 79, 0.28)' : bgCard,
                    color: fgPrimary,
                    fontSize: 12.5,
                    fontWeight: 600,
                    cursor: 'default',
                  }}
                >
                  {boot.strongCoolingActive ? '强冷散热 · 已开启（点击关闭）' : '开启强冷散热（全速）'}
                </button>
                <button
                  type="button"
                  onClick={() => {
                    void bridge.openMainPage('fan');
                  }}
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
