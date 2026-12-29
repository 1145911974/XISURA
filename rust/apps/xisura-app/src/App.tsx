import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { bridge } from './api/bridge';
import { BackgroundLayer } from './components/BackgroundLayer';
import { DynamicIsland, type IslandNotice } from './components/DynamicIsland';
import { Sidebar } from './components/Sidebar';
import { TitleBar } from './components/TitleBar';
import { AutomationPage } from './pages/AutomationPage';
import { FanPage } from './pages/FanPage';
import { GpuPage } from './pages/GpuPage';
import { HomePage } from './pages/HomePage';
import { LightingPage } from './pages/LightingPage';
import { PerformancePage } from './pages/PerformancePage';
import { SettingsPage } from './pages/SettingsPage';
import {
  MODE_META,
  type BootstrapPayload,
  type ControlModeId,
  type ControlPageId,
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

export default function App() {
  const params = useMemo(() => new URLSearchParams(window.location.search), []);
  const initialPage = VALID_PAGES.includes(params.get('page') as ControlPageId)
    ? (params.get('page') as ControlPageId)
    : 'home';
  const urlMode = VALID_MODES.includes(params.get('mode') as ControlModeId)
    ? (params.get('mode') as ControlModeId)
    : null;

  const [boot, setBoot] = useState<BootstrapPayload | null>(null);
  const [page, setPage] = useState<ControlPageId>(initialPage);
  const [activeMode, setActiveMode] = useState<ControlModeId>(urlMode ?? 'office');
  const [turboTier, setTurboTier] = useState<TurboBranchTier>('extreme');
  const [overrideSceneId, setOverrideSceneId] = useState<string | null>(null);
  const [cpuHist, setCpuHist] = useState<Array<number | null>>([]);
  const [gpuHist, setGpuHist] = useState<Array<number | null>>([]);
  const [notice, setNotice] = useState<IslandNotice | null>(
    params.get('toast') === '1'
      ? { id: 1, title: '强冷散热 · 已开启', detail: '双风扇已拉高至全速散热', tone: 'ok' }
      : null,
  );
  const nextNoticeId = useRef(2);

  const notify = useCallback((title: string, detail?: string, tone: 'info' | 'ok' | 'error' = 'info') => {
    setNotice({ id: nextNoticeId.current++, title, detail, tone });
  }, []);

  useEffect(() => {
    let alive = true;
    void bridge.getBootstrap().then((data) => {
      if (!alive) return;
      setBoot(data);
      const modeToUse = urlMode ?? data.activeMode;
      setActiveMode(modeToUse);
      setTurboTier(data.turboTier);
      setCpuHist(Array.from({ length: 18 }, (_, i) => (data.telemetry.cpuTempC ?? 50) + Math.sin(i * 0.6) * 2.2));
      setGpuHist(Array.from({ length: 18 }, (_, i) => (data.telemetry.gpuTempC ?? 44) + Math.cos(i * 0.5) * 1.4));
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

  // 1s live telemetry polling
  useEffect(() => {
    const timer = window.setInterval(() => {
      void bridge.getTelemetry().then((snap) => {
        setBoot((prev) => (prev ? { ...prev, telemetry: snap } : prev));
        setCpuHist((h) => [...h.slice(-27), snap.cpuTempC]);
        setGpuHist((h) => [...h.slice(-27), snap.gpuTempC]);
      });
    }, 1000);
    return () => window.clearInterval(timer);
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

  const presetKey = `${activeMode[0].toUpperCase()}${activeMode.slice(1)}:${
    activeMode === 'turbo' ? (turboTier === 'quiet' ? 1 : 2) : MODE_META[activeMode].defaultSlot
  }`;
  const activePreset = boot.presetCatalog.presets[presetKey] ?? Object.values(boot.presetCatalog.presets)[0];

  // Mode switches intentionally suppress Dynamic Island for instant zero-stutter feedback
  const handleSelectMode = (mode: ControlModeId) => {
    setActiveMode(mode);
    setOverrideSceneId(null);
    void bridge.setMode(mode);
  };

  const handleSelectTurboTier = (tier: TurboBranchTier) => {
    setActiveMode('turbo');
    setTurboTier(tier);
    setOverrideSceneId(null);
    void bridge.applyTurboBranch(tier);
  };

  const handleToggleQuick = (key: QuickSettingKey) => {
    const nextVal = !boot.quickSettings.values[key];
    void bridge.setQuickSetting(key, nextVal).then((qs) => {
      setBoot((prev) =>
        prev
          ? {
              ...prev,
              quickSettings: qs,
              strongCoolingActive: key === 'strongCooling' ? nextVal : prev.strongCoolingActive,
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
        notify('高刷切换', nextVal ? '已切换至 240 Hz' : '已切换至 60 Hz', 'info');
      } else if (key === 'osdEnabled') {
        notify('系统 OSD 提示', nextVal ? '已开启显示' : '已隐藏显示', 'info');
      }
    });
  };

  return (
    <div className="app-shell">
      <BackgroundLayer asset={activeBg} />
      <TitleBar version={boot.appVersion} activeModeLabel={MODE_META[activeMode].label} />
      <DynamicIsland notice={notice} onDismiss={() => setNotice(null)} />

      <Sidebar
        activePage={page}
        onSelect={setPage}
        backendMode={boot.backendMode}
        strongCooling={boot.strongCoolingActive}
      />

      <main className="content">
        {page === 'home' && (
          <HomePage
            activeMode={activeMode}
            turboTier={turboTier}
            strongCooling={boot.strongCoolingActive}
            telemetry={boot.telemetry}
            cpuTempHistory={cpuHist}
            gpuTempHistory={gpuHist}
            quickSettings={boot.quickSettings}
            onSelectMode={handleSelectMode}
            onSelectTurboTier={handleSelectTurboTier}
            onToggleQuick={handleToggleQuick}
          />
        )}
        {page === 'performance' && (
          <PerformancePage
            key={presetKey}
            activeMode={activeMode}
            activePreset={activePreset}
            onApplyCpu={(plan) => {
              void bridge.applyCpuTuning(plan);
              notify('CPU 参数已应用', `SPL ${plan.splWatts}W / SPPT ${plan.spptWatts}W / ${plan.tempLimitC}°C`, 'ok');
            }}
            onSavePreset={(preset) => {
              void bridge.savePreset(preset).then((presetCatalog) => {
                setBoot((prev) => (prev ? { ...prev, presetCatalog } : prev));
              });
            }}
          />
        )}
        {page === 'gpu' && (
          <GpuPage
            key={presetKey}
            telemetry={boot.telemetry}
            activePreset={activePreset}
            onApplyGpu={(plan) => {
              void bridge.applyGpuTuning(plan);
              notify('显卡参数已应用', `功耗墙 ${plan.powerLimitW}W`, 'ok');
            }}
            onSavePreset={(preset) => {
              void bridge.savePreset(preset).then((presetCatalog) => {
                setBoot((prev) => (prev ? { ...prev, presetCatalog } : prev));
              });
            }}
          />
        )}
        {page === 'fan' && (
          <FanPage
            key={presetKey}
            activeMode={activeMode}
            activePreset={activePreset}
            telemetry={boot.telemetry}
            strongCooling={boot.strongCoolingActive}
            onToggleStrongCooling={(enabled) => {
              void bridge.setStrongCooling(enabled);
              setBoot((prev) => (prev ? { ...prev, strongCoolingActive: enabled } : prev));
              notify(
                enabled ? '强冷散热 · 已开启' : '强冷散热 · 已关闭',
                enabled ? '双风扇已拉高至全速散热' : '已恢复温控策略',
                'ok',
              );
            }}
            onApplyFan={(plan) => {
              void bridge.applyFanPlan(plan);
              notify('风扇方案已应用', plan.mode === 'curve' ? '自定义曲线已生效' : '模式已更新', 'ok');
            }}
          />
        )}
        {page === 'lighting' && (
          <LightingPage
            key={presetKey}
            activeMode={activeMode}
            activePreset={activePreset}
            onApplyLighting={(plan) => {
              void bridge.applyLighting(plan);
              notify('灯光已更新', `亮度 ${plan.brightnessPercent}%`, 'ok');
            }}
          />
        )}
        {page === 'automation' && (
          <AutomationPage
            config={boot.automationConfig}
            status={boot.automationStatus}
            onUpdateConfig={(cfg) => {
              void bridge.updateAutomation(cfg);
              setBoot((prev) =>
                prev
                  ? {
                      ...prev,
                      automationConfig: cfg,
                      automationStatus: { ...prev.automationStatus, enabled: cfg.enabled, strategy: cfg.strategy },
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
            telemetry={boot.telemetry}
            backgrounds={boot.backgrounds}
            selectedSceneId={activeBg.sceneId}
            onSelectBackground={setOverrideSceneId}
            onNotify={notify}
          />
        )}
      </main>
    </div>
  );
}
