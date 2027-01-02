import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react';
import { listen } from '@tauri-apps/api/event';
import { bridge } from './api/bridge';
import { BackgroundLayer } from './components/BackgroundLayer';
import { DynamicIsland, type IslandNotice } from './components/DynamicIsland';
import { ALL_QUICK_KEYS, QuickMenuEditorModal } from './components/QuickMenuEditorModal';
import { Sidebar } from './components/Sidebar';
import { TitleBar } from './components/TitleBar';
import { TrayQuickConsole } from './components/TrayQuickConsole';
import { AutomationPage } from './pages/AutomationPage';
import { FanPage } from './pages/FanPage';
import { GpuPage } from './pages/GpuPage';
import { HomePage } from './pages/HomePage';
import { LightingPage } from './pages/LightingPage';
import { PerformancePage } from './pages/PerformancePage';
import { SettingsPage } from './pages/SettingsPage';
import {
  MODE_META,
  type AppSettings,
  type BootstrapPayload,
  type ControlModeId,
  type ControlPageId,
  type ModePreset,
  type MuxMode,
  type QuickSettingKey,
  type TurboBranchTier,
} from './types/contracts';

const VALID_PAGES: ControlPageId[] = [
  'home',
  'performance',
  'gpu',
  'fan',
  'lighting',
  'automation',
  'settings',
];
const VALID_MODES: ControlModeId[] = ['office', 'gaming', 'turbo', 'custom1', 'custom2', 'custom3'];
const QUICK_STORAGE_KEY = 'xisura.quickMenu.visible.v2';
const MAX_HISTORY = 32;

function loadQuickKeys(): QuickSettingKey[] {
  try {
    const raw = window.localStorage.getItem(QUICK_STORAGE_KEY);
    if (!raw) return ALL_QUICK_KEYS.slice(0, 9);
    const parsed = JSON.parse(raw) as unknown;
    if (!Array.isArray(parsed)) return ALL_QUICK_KEYS.slice(0, 9);
    const valid = parsed.filter((k): k is QuickSettingKey => ALL_QUICK_KEYS.includes(k as QuickSettingKey));
    return valid.length ? valid.slice(0, 9) : ALL_QUICK_KEYS.slice(0, 9);
  } catch {
    return ALL_QUICK_KEYS.slice(0, 9);
  }
}

interface TelemetryHistories {
  cpuTemp: Array<number | null>;
  cpuUsage: Array<number | null>;
  gpuTemp: Array<number | null>;
  gpuUsage: Array<number | null>;
  gpuPower: Array<number | null>;
  gpuClock: Array<number | null>;
  gpuVoltage: Array<number | null>;
  cpuFan: Array<number | null>;
  gpuFan: Array<number | null>;
}

const pushHist = (arr: Array<number | null>, val: number | null) =>
  [...arr.slice(-(MAX_HISTORY - 1)), val];

function seedNullable(val: number | null, count: number, wobble = 0): Array<number | null> {
  if (val == null) return Array<number | null>(count).fill(null);
  return Array.from({ length: count }, (_, i) => {
    const delta = wobble > 0 ? Math.sin(i * 0.55) * wobble : 0;
    return Math.round((val + delta) * 10) / 10;
  });
}

export default function App() {
  const isTrayConsole = useMemo(
    () => new URLSearchParams(window.location.search).get('surface') === 'tray-console',
    [],
  );
  if (isTrayConsole) return <TrayQuickConsole />;
  return <MainConsoleApp />;
}

function MainConsoleApp() {
  const params = useMemo(() => new URLSearchParams(window.location.search), []);
  const initialPage = VALID_PAGES.includes(params.get('page') as ControlPageId)
    ? (params.get('page') as ControlPageId)
    : 'home';
  const urlMode = VALID_MODES.includes(params.get('mode') as ControlModeId)
    ? (params.get('mode') as ControlModeId)
    : null;
  const initialHeroView = params.get('view') === 'radar' ? 'radar' : 'logo';
  const initialAdvancedOpen = params.get('advanced') === '1';

  const [boot, setBoot] = useState<BootstrapPayload | null>(null);
  const [page, setPage] = useState<ControlPageId>(initialPage);
  const [activeMode, setActiveMode] = useState<ControlModeId>(urlMode ?? 'office');
  const [activeSlots, setActiveSlots] = useState<Record<ControlModeId, number>>({
    office: MODE_META.office.defaultSlot,
    gaming: MODE_META.gaming.defaultSlot,
    turbo: MODE_META.turbo.defaultSlot,
    custom1: MODE_META.custom1.defaultSlot,
    custom2: MODE_META.custom2.defaultSlot,
    custom3: MODE_META.custom3.defaultSlot,
  });
  const [turboTier, setTurboTier] = useState<TurboBranchTier>('standard');
  const [overrideSceneId, setOverrideSceneId] = useState<string | null>(null);
  const [visibleQuickKeys, setVisibleQuickKeys] = useState<QuickSettingKey[]>(loadQuickKeys);
  const [globalQuickEditorOpen, setGlobalQuickEditorOpen] = useState(() => params.get('modal') === 'quick');
  const viewportRef = useRef<HTMLDivElement>(null);
  const [stageScale, setStageScale] = useState(() =>
    Math.min(
      (document.documentElement.clientWidth || window.innerWidth) / 1672,
      (document.documentElement.clientHeight || window.innerHeight) / 1045,
    ),
  );

  useLayoutEffect(() => {
    const updateScale = () => {
      const w = document.documentElement.clientWidth || window.innerWidth;
      const h = document.documentElement.clientHeight || window.innerHeight;
      if (w > 0 && h > 0) setStageScale(Math.min(w / 1672, h / 1045));
    };
    updateScale();
    const ro = new ResizeObserver(updateScale);
    ro.observe(document.documentElement);
    window.addEventListener('resize', updateScale);
    return () => {
      ro.disconnect();
      window.removeEventListener('resize', updateScale);
    };
  }, [boot]);

  const [hist, setHist] = useState<TelemetryHistories>({
    cpuTemp: [],
    cpuUsage: [],
    gpuTemp: [],
    gpuUsage: [],
    gpuPower: [],
    gpuClock: [],
    gpuVoltage: [],
    cpuFan: [],
    gpuFan: [],
  });

  const [notice, setNotice] = useState<IslandNotice | null>(
    params.get('toast') === '1'
      ? { id: 1, title: '强冷散热 · 已开启', detail: '双风扇已拉高至全速散热', tone: 'ok' }
      : null,
  );
  const nextNoticeId = useRef(2);

  const notify = useCallback((title: string, detail?: string, tone: 'info' | 'ok' | 'error' = 'info') => {
    setNotice({ id: nextNoticeId.current++, title, detail, tone });
  }, []);

  // Keyboard shortcuts Ctrl+1..7 & F5 refresh/reconnect
  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && !e.shiftKey && !e.altKey) {
        const idx = Number(e.key) - 1;
        if (idx >= 0 && idx < VALID_PAGES.length) {
          e.preventDefault();
          setPage(VALID_PAGES[idx]);
        }
      } else if (e.key === 'F5') {
        e.preventDefault();
        void bridge
          .reconnectService()
          .then((data) => {
            setBoot(data);
            setActiveMode(data.activeMode);
            setTurboTier(data.turboTier);
            notify(
              data.serviceConnected ? '核心服务已连接' : '正在重新连接核心服务',
              data.serviceConnected
                ? `硬件状态已同步 · BIOS ${data.biosVersion ?? '已就绪'}`
                : data.serviceError ?? undefined,
              data.serviceConnected ? 'ok' : 'info',
            );
          })
          .catch((err) => notify('刷新失败', String(err), 'error'));
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [notify]);

  useEffect(() => {
    let alive = true;
    void bridge.getBootstrap().then((data) => {
      if (!alive) return;
      setBoot(data);
      const modeToUse = urlMode ?? data.activeMode;
      setActiveMode(modeToUse);
      setTurboTier(data.turboTier);
      if (data.activePresetSlot != null) {
        const clamped = Math.max(1, Math.min(3, data.activePresetSlot));
        setActiveSlots((prev) => ({ ...prev, [data.activeMode]: clamped }));
      }
      const t = data.telemetry;
      // Genuine null-safe seeding: never fabricate 50°C when sensor reports null!
      setHist({
        cpuTemp: seedNullable(t.cpuTempC, 18, 1.4),
        cpuUsage: seedNullable(t.cpuUsagePercent, 18, 3.2),
        gpuTemp: seedNullable(t.gpuTempC, 18, 1.1),
        gpuUsage: seedNullable(t.gpuUsagePercent, 18, 2.5),
        gpuPower: seedNullable(t.gpuPowerW, 18, 2.0),
        gpuClock: seedNullable(t.gpuCoreClockMhz, 18, 45),
        gpuVoltage: seedNullable(t.gpuVoltageMv ?? null, 18, 8),
        cpuFan: seedNullable(t.cpuFanRpm, 18, 40),
        gpuFan: seedNullable(t.gpuFanRpm, 18, 40),
      });
      if (data.recoveryNote) {
        notify('已从上次状态自动恢复', data.recoveryNote, 'info');
      }
    });
    return () => {
      alive = false;
    };
  }, [notify, urlMode]);

  // Dynamic CSS theme sync with active mode
  useEffect(() => {
    const meta = MODE_META[activeMode];
    document.documentElement.style.setProperty('--accent', meta.accent);
    document.documentElement.style.setProperty('--accent-rgb', meta.rgb);
  }, [activeMode]);

  // 1s live telemetry polling — auto-pauses when window is hidden/minimized
  useEffect(() => {
    const pull = () => {
      if (document.hidden) return;
      void bridge.getTelemetry().then((snap) => {
        setBoot((prev) => (prev ? { ...prev, telemetry: snap } : prev));
        setHist((h) => ({
          cpuTemp: pushHist(h.cpuTemp, snap.cpuTempC),
          cpuUsage: pushHist(h.cpuUsage, snap.cpuUsagePercent),
          gpuTemp: pushHist(h.gpuTemp, snap.gpuTempC),
          gpuUsage: pushHist(h.gpuUsage, snap.gpuUsagePercent),
          gpuPower: pushHist(h.gpuPower, snap.gpuPowerW),
          gpuClock: pushHist(h.gpuClock, snap.gpuCoreClockMhz),
          gpuVoltage: pushHist(h.gpuVoltage, snap.gpuVoltageMv ?? null),
          cpuFan: pushHist(h.cpuFan, snap.cpuFanRpm),
          gpuFan: pushHist(h.gpuFan, snap.gpuFanRpm),
        }));
      });
    };
    const timer = window.setInterval(pull, 1000);
    const onVis = () => {
      if (!document.hidden) pull();
    };
    document.addEventListener('visibilitychange', onVis);
    return () => {
      window.clearInterval(timer);
      document.removeEventListener('visibilitychange', onVis);
    };
  }, []);

  // Zero-re-render rAF-throttled card-only proximity spillover Reveal lighting
  useEffect(() => {
    let rafId = 0;
    let lastX = -600;
    let lastY = -600;
    const R = 230;
    const resetAll = () => {
      document.querySelectorAll<HTMLElement>('[data-glow-on="1"]').forEach((el) => {
        el.style.setProperty('--glow-alpha', '0');
        delete el.dataset.glowOn;
      });
    };
    const update = () => {
      rafId = 0;
      const cards = document.querySelectorAll<HTMLElement>('.glass-card, .mode-bar-v1');
      for (let i = 0; i < cards.length; i++) {
        const el = cards[i];
        const r = el.getBoundingClientRect();
        if (r.width === 0 || r.height === 0) continue;
        const dx = Math.max(r.left - lastX, 0, lastX - r.right);
        const dy = Math.max(r.top - lastY, 0, lastY - r.bottom);
        const dist = Math.hypot(dx, dy);
        if (dist < R) {
          const sx = el.offsetWidth / r.width;
          const sy = el.offsetHeight / r.height;
          el.style.setProperty('--mx', `${((lastX - r.left) * sx).toFixed(1)}px`);
          el.style.setProperty('--my', `${((lastY - r.top) * sy).toFixed(1)}px`);
          const alpha = Math.pow(1 - dist / R, 1.35);
          el.style.setProperty('--glow-alpha', alpha.toFixed(3));
          el.dataset.glowOn = '1';
        } else if (el.dataset.glowOn === '1') {
          el.style.setProperty('--glow-alpha', '0');
          delete el.dataset.glowOn;
        }
      }
    };
    const onMove = (e: PointerEvent) => {
      lastX = e.clientX;
      lastY = e.clientY;
      if (!rafId) rafId = window.requestAnimationFrame(update);
    };
    const onLeave = () => {
      lastX = -600;
      lastY = -600;
      resetAll();
    };
    document.addEventListener('pointermove', onMove, { passive: true });
    document.addEventListener('pointerleave', onLeave);
    return () => {
      document.removeEventListener('pointermove', onMove);
      document.removeEventListener('pointerleave', onLeave);
      if (rafId) window.cancelAnimationFrame(rafId);
      resetAll();
    };
  }, []);

  // Bidirectional sync from TrayQuickConsole window
  useEffect(() => {
    if (!bridge.isTauri()) return;
    let unState: (() => void) | undefined;
    let unNav: (() => void) | undefined;
    void listen('xisura-state-changed', () => {
      void bridge.getBootstrap().then((data) => {
        setBoot(data);
        setActiveMode(data.activeMode);
        setTurboTier(data.turboTier);
        if (data.activePresetSlot != null) {
          const clamped = Math.max(1, Math.min(3, data.activePresetSlot));
          setActiveSlots((prev) => ({ ...prev, [data.activeMode]: clamped }));
        }
      });
    }).then((fn) => {
      unState = fn;
    });
    void listen<string>('xisura-navigate', (ev) => {
      const target = ev.payload as ControlPageId;
      if (VALID_PAGES.includes(target)) setPage(target);
    }).then((fn) => {
      unNav = fn;
    });
    return () => {
      unState?.();
      unNav?.();
    };
  }, []);

  if (!boot) {
    return (
      <div style={{ width: '100vw', height: '100vh', display: 'grid', placeItems: 'center', background: '#020408', color: '#94a3b8' }}>
        正在连接 XISURA Rust 服务…
      </div>
    );
  }

  const activeBg =
    boot.backgrounds.find((b) => b.sceneId === overrideSceneId) ??
    boot.backgrounds.find((b) => b.mode === activeMode) ??
    boot.backgrounds[0];

  const activeSlotForMode =
    activeMode === 'turbo'
      ? turboTier === 'quiet'
        ? 1
        : turboTier === 'extreme'
        ? 3
        : 2
      : activeSlots[activeMode] ?? MODE_META[activeMode].defaultSlot;
  const presetKey = `${activeMode[0].toUpperCase()}${activeMode.slice(1)}:${activeSlotForMode}`;
  const activePreset = boot.presetCatalog.presets[presetKey] ?? Object.values(boot.presetCatalog.presets)[0];

  const handleSaveQuickKeys = (next: QuickSettingKey[]) => {
    setVisibleQuickKeys(next);
    try {
      window.localStorage.setItem(QUICK_STORAGE_KEY, JSON.stringify(next));
    } catch {
      // ignore storage errors
    }
    notify('快捷菜单已更新', `当前显示 ${next.length} 项快捷控制`, 'ok');
  };

  const errMsg = (err: unknown) => (err instanceof Error ? err.message : String(err));

  // Mode switches intentionally suppress Dynamic Island for instant zero-stutter feedback
  const handleSelectMode = (mode: ControlModeId) => {
    const prevMode = activeMode;
    setActiveMode(mode);
    setOverrideSceneId(null);
    void bridge.setMode(mode).catch((err) => {
      setActiveMode(prevMode);
      notify('模式切换未生效', errMsg(err), 'error');
    });
  };

  const handleSelectTurboTier = (tier: TurboBranchTier) => {
    const prevMode = activeMode;
    const prevTier = turboTier;
    const slot = tier === 'quiet' ? 1 : tier === 'extreme' ? 3 : 2;
    setActiveMode('turbo');
    setTurboTier(tier);
    setActiveSlots((prev) => ({ ...prev, turbo: slot }));
    setOverrideSceneId(null);
    void bridge.applyTurboBranch(tier).catch((err) => {
      setActiveMode(prevMode);
      setTurboTier(prevTier);
      notify('狂飙分支切换未生效', errMsg(err), 'error');
    });
  };

  const handleApplyPreset = (preset: ModePreset) => {
    const prevMode = activeMode;
    const prevTier = turboTier;
    setActiveMode(preset.key.mode);
    setActiveSlots((prev) => ({ ...prev, [preset.key.mode]: preset.key.slot }));
    if (preset.turboTier) setTurboTier(preset.turboTier);
    else if (preset.key.mode === 'turbo') {
      setTurboTier(preset.key.slot === 1 ? 'quiet' : preset.key.slot === 3 ? 'extreme' : 'standard');
    }
    setOverrideSceneId(null);
    void bridge
      .applyPresetSlot(preset.key.mode, preset.key.slot)
      .then(() => notify('已载入预设', `${MODE_META[preset.key.mode].label} · ${preset.name}`, 'ok'))
      .catch((err) => {
        setActiveMode(prevMode);
        setTurboTier(prevTier);
        notify('预设应用失败', errMsg(err), 'error');
      });
  };

  const handleSavePreset = (preset: ModePreset) => {
    void bridge
      .savePreset(preset)
      .then((presetCatalog) => {
        setBoot((prev) => (prev ? { ...prev, presetCatalog } : prev));
        notify('预设已保存', `${preset.name} 已写入本地目录`, 'ok');
      })
      .catch((err) => notify('预设保存失败', errMsg(err), 'error'));
  };

  const handleToggleQuick = (key: QuickSettingKey) => {
    const nextVal = !boot.quickSettings.values[key];
    void bridge
      .setQuickSetting(key, nextVal)
      .then((qs) => {
        setBoot((prev) =>
          prev
            ? {
                ...prev,
                quickSettings: qs,
                strongCoolingActive: key === 'strongCooling' ? nextVal : prev.strongCoolingActive,
                automationConfig: key === 'autoSchedule' ? { ...prev.automationConfig, enabled: nextVal } : prev.automationConfig,
                automationStatus: key === 'autoSchedule' ? { ...prev.automationStatus, enabled: nextVal } : prev.automationStatus,
              }
            : prev,
        );
        if (key === 'strongCooling') {
          notify(
            nextVal ? '强冷散热 · 已开启' : '强冷散热 · 已关闭',
            nextVal ? '双风扇已拉高至全速散热' : '已恢复智能风扇温控',
            'ok',
          );
        } else if (key === 'highRefresh') {
          notify('高刷切换', nextVal ? '已切换至高刷新率' : '已切换至 60 Hz', 'ok');
        } else if (key === 'osdEnabled') {
          notify('系统 OSD 提示', nextVal ? '已开启显示' : '已隐藏显示', 'ok');
        }
      })
      .catch((err) => notify('快捷设置未生效', errMsg(err), 'error'));
  };

  const handleUpdateAppSettings = (next: AppSettings) => {
    void bridge
      .updateAppSettings(next)
      .then((saved) => {
        setBoot((prev) => (prev ? { ...prev, appSettings: saved } : prev));
        notify('设置已保存', saved.startup !== boot.appSettings?.startup ? (saved.startup ? '已开启开机自启动' : '已关闭开机自启动') : undefined, 'ok');
      })
      .catch((err) => notify('保存设置失败', errMsg(err), 'error'));
  };

  const handleChangeRefreshRate = (hz: number) => {
    void bridge
      .setDisplayRefreshRate(hz)
      .then((actual) => {
        setBoot((prev) => (prev ? { ...prev, telemetry: { ...prev.telemetry, refreshRateHz: actual } } : prev));
        notify('刷新率已切换', `当前屏幕输出 ${actual} Hz`, 'ok');
      })
      .catch((err) => notify('刷新率切换失败', errMsg(err), 'error'));
  };

  const handleChangePowerMode = (mode: 'efficiency' | 'balanced' | 'performance') => {
    void bridge
      .setWindowsPowerMode(mode)
      .then((norm) => {
        setBoot((prev) => (prev ? { ...prev, windowsPowerMode: norm } : prev));
        const lbl = norm === 'efficiency' ? '最佳能效' : norm === 'performance' ? '最佳性能' : '平衡';
        notify('Windows 电源模式已切换', `当前策略：${lbl}`, 'ok');
      })
      .catch((err) => notify('电源模式切换失败', errMsg(err), 'error'));
  };

  const handleReconnect = () => {
    void bridge
      .reconnectService()
      .then((data) => {
        setBoot(data);
        setActiveMode(data.activeMode);
        setTurboTier(data.turboTier);
        notify(
          data.serviceConnected ? '核心服务连接正常' : '未连接到核心服务',
          data.serviceError ?? `BIOS ${data.biosVersion ?? '已同步'}`,
          data.serviceConnected ? 'ok' : 'error',
        );
      })
      .catch((err) => notify('重连失败', errMsg(err), 'error'));
  };

  const handleApplyMux = (mode: MuxMode) => {
    void bridge
      .setMuxMode(mode)
      .then(() => {
        setBoot((prev) => (prev ? { ...prev, currentMuxMode: mode } : prev));
        notify('输出模式已提交', '部分机型切换独显/混合后需重启生效', 'ok');
      })
      .catch((err) => notify('输出模式切换失败', errMsg(err), 'error'));
  };

  const handleToggleAutomation = () => {
    const nextCfg = { ...boot.automationConfig, enabled: !boot.automationConfig.enabled };
    void bridge.updateAutomation(nextCfg);
    setBoot((prev) =>
      prev
        ? {
            ...prev,
            automationConfig: nextCfg,
            automationStatus: { ...prev.automationStatus, enabled: nextCfg.enabled },
            quickSettings: { values: { ...prev.quickSettings.values, autoSchedule: nextCfg.enabled } },
          }
        : prev,
    );
    notify(nextCfg.enabled ? '自适应模式 · 已开启' : '自适应模式 · 已暂停', undefined, nextCfg.enabled ? 'ok' : 'info');
  };

  return (
    <div className="viewport-root" ref={viewportRef}>
      <div
        className="prototype-stage"
        style={{ transform: `translate(-50%, -50%) scale(${stageScale})` }}
      >
        <BackgroundLayer asset={activeBg} />
        <Sidebar
          activePage={page}
          onSelect={setPage}
          backendMode={boot.backendMode}
          strongCooling={boot.strongCoolingActive}
          quickSettings={boot.quickSettings}
          visibleQuickKeys={visibleQuickKeys}
          onToggleQuick={handleToggleQuick}
          onOpenQuickEditor={() => setGlobalQuickEditorOpen(true)}
        />

        {page === 'home' ? (
          <div key="home" className="page-transition-stage page-transition-abs">
            <HomePage
              activeMode={activeMode}
              turboTier={turboTier}
              strongCooling={boot.strongCoolingActive}
              automationEnabled={boot.automationConfig.enabled}
              telemetry={boot.telemetry}
              cpuTempHistory={hist.cpuTemp}
              cpuUsageHistory={hist.cpuUsage}
              gpuTempHistory={hist.gpuTemp}
              gpuUsageHistory={hist.gpuUsage}
              cpuFanHistory={hist.cpuFan}
              gpuFanHistory={hist.gpuFan}
              initialHeroView={initialHeroView}
              onSelectMode={handleSelectMode}
              onSelectTurboTier={handleSelectTurboTier}
              onToggleAutomation={handleToggleAutomation}
            />
          </div>
        ) : (
          <div className="stage-workspace-host">
            <main className="stage-workspace-scroll">
              <div key={page} className="page-transition-stage">
                {page === 'performance' && (
                  <PerformancePage
                    key={presetKey}
                    activeMode={activeMode}
                    activePreset={activePreset}
                    presetCatalog={boot.presetCatalog}
                    telemetry={boot.telemetry}
                    cpuReadback={boot.cpuReadback}
                    biosVersion={boot.biosVersion}
                    windowsPowerMode={boot.windowsPowerMode ?? 'balanced'}
                    cpuTempHistory={hist.cpuTemp}
                    cpuUsageHistory={hist.cpuUsage}
                    initialAdvancedOpen={initialAdvancedOpen}
                    onApplyCpu={(plan) => {
                      void bridge
                        .applyCpuTuning(plan)
                        .then(() =>
                          notify('CPU 参数已应用', `SPL ${plan.splWatts}W / SPPT ${plan.spptWatts}W / ${plan.tempLimitC}°C`, 'ok'),
                        )
                        .catch((err) => notify('CPU 参数未生效', errMsg(err), 'error'));
                    }}
                    onChangePowerMode={handleChangePowerMode}
                    onApplyPreset={handleApplyPreset}
                    onSavePreset={handleSavePreset}
                    onNotify={notify}
                  />
                )}
              {page === 'gpu' && (
                <GpuPage
                  key={presetKey}
                  telemetry={boot.telemetry}
                  activePreset={activePreset}
                  presetCatalog={boot.presetCatalog}
                  currentMuxMode={boot.currentMuxMode ?? 'hybrid'}
                  gpuReadback={boot.gpuReadback}
                  gpuTempHistory={hist.gpuTemp}
                  gpuUsageHistory={hist.gpuUsage}
                  gpuPowerHistory={hist.gpuPower}
                  gpuClockHistory={hist.gpuClock}
                  gpuVoltageHistory={hist.gpuVoltage}
                  onApplyGpu={(plan) => {
                    void bridge
                      .applyGpuTuning(plan)
                      .then(() => notify('显卡参数已应用', `功耗墙 ${plan.powerLimitW}W`, 'ok'))
                      .catch((err) => notify('显卡参数未生效', errMsg(err), 'error'));
                  }}
                  onApplyMux={handleApplyMux}
                  onApplyPreset={handleApplyPreset}
                  onSavePreset={handleSavePreset}
                  onNotify={notify}
                />
              )}
              {page === 'fan' && (
                <FanPage
                  key={presetKey}
                  activeMode={activeMode}
                  activePreset={activePreset}
                  presetCatalog={boot.presetCatalog}
                  telemetry={boot.telemetry}
                  strongCooling={boot.strongCoolingActive}
                  onToggleStrongCooling={(enabled) => {
                    void bridge
                      .setStrongCooling(enabled)
                      .then(() => {
                        setBoot((prev) => (prev ? { ...prev, strongCoolingActive: enabled } : prev));
                        notify(
                          enabled ? '强冷散热 · 已开启' : '强冷散热 · 已关闭',
                          enabled ? '双风扇已拉高至全速散热' : '已恢复温控策略',
                          'ok',
                        );
                      })
                      .catch((err) => notify('强冷切换未生效', errMsg(err), 'error'));
                  }}
                  onApplyFan={(plan) => {
                    void bridge
                      .applyFanPlan(plan)
                      .then(() => notify('风扇方案已应用', plan.mode === 'curve' ? '自定义曲线已生效' : '模式已更新', 'ok'))
                      .catch((err) => notify('风扇方案未生效', errMsg(err), 'error'));
                  }}
                  onApplyPreset={handleApplyPreset}
                  onSavePreset={handleSavePreset}
                />
              )}
              {page === 'lighting' && (
                <LightingPage
                  key={presetKey}
                  activeMode={activeMode}
                  activePreset={activePreset}
                  presetCatalog={boot.presetCatalog}
                  onApplyLighting={(plan) => {
                    void bridge
                      .applyLighting(plan)
                      .then(() => notify('灯光已更新', `亮度 ${plan.brightnessPercent}%`, 'ok'))
                      .catch((err) => notify('灯光设置未生效', errMsg(err), 'error'));
                  }}
                  onApplyPreset={handleApplyPreset}
                  onSavePreset={handleSavePreset}
                />
              )}
              {page === 'automation' && (
                <AutomationPage
                  config={boot.automationConfig}
                  status={boot.automationStatus}
                  activeMode={activeMode}
                  telemetry={boot.telemetry}
                  onUpdateConfig={(cfg) => {
                    void bridge.updateAutomation(cfg);
                    setBoot((prev) =>
                      prev
                        ? {
                            ...prev,
                            automationConfig: cfg,
                            automationStatus: { ...prev.automationStatus, enabled: cfg.enabled, strategy: cfg.strategy },
                            quickSettings: { values: { ...prev.quickSettings.values, autoSchedule: cfg.enabled } },
                          }
                        : prev,
                    );
                  }}
                  onReleaseOverride={() => {
                    void bridge.releaseManualOverride();
                    setBoot((prev) =>
                      prev ? { ...prev, automationStatus: { ...prev.automationStatus, manualOverrideActive: false } } : prev,
                    );
                    notify('已解除手动锁定', '自动调度已重新接管', 'info');
                  }}
                />
              )}
              {page === 'settings' && (
                <SettingsPage
                  version={boot.appVersion}
                  backendMode={boot.backendMode}
                  serviceConnected={boot.serviceConnected ?? false}
                  serviceError={boot.serviceError}
                  boardProduct={boot.boardProduct}
                  biosVersion={boot.biosVersion}
                  telemetry={boot.telemetry}
                  backgrounds={boot.backgrounds}
                  selectedSceneId={activeBg.sceneId}
                  quickMenuCount={visibleQuickKeys.length}
                  osdEnabled={boot.quickSettings.values.osdEnabled}
                  appSettings={
                    boot.appSettings ?? {
                      startup: false,
                      rememberSize: true,
                      keepOnExit: true,
                      trayTheme: 'dark',
                      autoRefreshOnPower: true,
                      closeBehavior: 'destroy',
                    }
                  }
                  supportedRefreshRates={boot.supportedRefreshRates ?? [60, 165, 240]}
                  windowsPowerMode={boot.windowsPowerMode ?? 'balanced'}
                  onSelectBackground={setOverrideSceneId}
                  onOpenQuickEditor={() => setGlobalQuickEditorOpen(true)}
                  onToggleOsd={() => handleToggleQuick('osdEnabled')}
                  onUpdateAppSettings={handleUpdateAppSettings}
                  onChangeRefreshRate={handleChangeRefreshRate}
                  onChangePowerMode={handleChangePowerMode}
                  onReconnect={handleReconnect}
                  onNotify={notify}
                />
              )}
              </div>
            </main>
            <div className="page-fade-top" aria-hidden="true" />
            <div className="page-fade-bottom" aria-hidden="true" />
          </div>
        )}
      </div>

      <TitleBar
        version={boot.appVersion}
        activeModeLabel={MODE_META[activeMode].label}
        showMiniTelemetry={page !== 'home'}
        cpuTempC={boot.telemetry.cpuTempC}
        gpuTempC={boot.telemetry.gpuTempC}
        cpuFanRpm={boot.telemetry.cpuFanRpm}
      />
      <DynamicIsland notice={notice} onDismiss={() => setNotice(null)} />

      {globalQuickEditorOpen && (
        <QuickMenuEditorModal
          visibleKeys={visibleQuickKeys}
          onSave={handleSaveQuickKeys}
          onClose={() => setGlobalQuickEditorOpen(false)}
        />
      )}
    </div>
  );
}
