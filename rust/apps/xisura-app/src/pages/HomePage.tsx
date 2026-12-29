import { useState } from 'react';
import {
  MODE_META,
  type ControlModeId,
  type QuickSettingKey,
  type QuickSettingsState,
  type TelemetrySnapshot,
  type TurboBranchTier,
} from '../types/contracts';
import { KineticIcon, type KineticIconName } from '../components/KineticIcon';
import { TelemetryChart } from '../components/TelemetryChart';

interface HomePageProps {
  activeMode: ControlModeId;
  turboTier: TurboBranchTier;
  strongCooling: boolean;
  telemetry: TelemetrySnapshot;
  cpuTempHistory: Array<number | null>;
  gpuTempHistory: Array<number | null>;
  quickSettings: QuickSettingsState;
  onSelectMode: (mode: ControlModeId) => void;
  onSelectTurboTier: (tier: TurboBranchTier) => void;
  onToggleQuick: (key: QuickSettingKey) => void;
}

const MODE_ORDER: Array<{ id: ControlModeId; icon: KineticIconName }> = [
  { id: 'office', icon: 'mode-office' },
  { id: 'gaming', icon: 'mode-gaming' },
  { id: 'turbo', icon: 'mode-turbo' },
  { id: 'custom1', icon: 'mode-custom1' },
  { id: 'custom2', icon: 'mode-custom2' },
  { id: 'custom3', icon: 'mode-custom3' },
];

const DEFAULT_QUICK_ORDER: Array<{ key: QuickSettingKey; label: string; icon: KineticIconName }> = [
  { key: 'wifi', label: 'Wi-Fi', icon: 'wifi' },
  { key: 'bluetooth', label: '蓝牙', icon: 'bluetooth' },
  { key: 'fnLock', label: 'Fn 锁定', icon: 'fn-lock' },
  { key: 'winKeyLock', label: 'Win 键锁', icon: 'win-lock' },
  { key: 'touchpad', label: '触控板', icon: 'touchpad' },
  { key: 'lidLogo', label: '背板灯', icon: 'lid-logo' },
  { key: 'strongCooling', label: '强冷散热', icon: 'strong-cooling' },
  { key: 'micMute', label: '麦克风静音', icon: 'mic-mute' },
  { key: 'keepAwake', label: '防休眠', icon: 'keep-awake' },
  { key: 'osdEnabled', label: 'OSD 提示', icon: 'osd' },
  { key: 'highRefresh', label: '高刷切换', icon: 'high-refresh' },
  { key: 'autoSchedule', label: '自动调度', icon: 'auto-schedule' },
  { key: 'keyboardBacklight', label: '键盘背光', icon: 'kb-backlight' },
];

export function HomePage({
  activeMode,
  turboTier,
  strongCooling,
  telemetry,
  cpuTempHistory,
  gpuTempHistory,
  quickSettings,
  onSelectMode,
  onSelectTurboTier,
  onToggleQuick,
}: HomePageProps) {
  const [quickOrder, setQuickOrder] = useState(DEFAULT_QUICK_ORDER);
  const [dragKey, setDragKey] = useState<QuickSettingKey | null>(null);

  const fmt = (v: number | null, digits = 0) => (v !== null && Number.isFinite(v) ? v.toFixed(digits) : '--');
  const ramPct =
    telemetry.ramUsedMb && telemetry.ramTotalMb
      ? Math.round((telemetry.ramUsedMb / telemetry.ramTotalMb) * 100)
      : null;

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1 className="page-title">首页总览</h1>
          <p className="page-subtitle">实时硬件状态 · 一键模式直达（切换即时生效，不弹出遮挡提示）</p>
        </div>
        <div className="card-hint">
          {telemetry.acPowerConnected === false ? '电池供电' : '交流电源'} · {telemetry.batteryPercent ?? '--'}%
          {telemetry.refreshRateHz ? ` · ${telemetry.refreshRateHz} Hz` : ''}
        </div>
      </div>

      {/* Mode Switcher Bar (all 6 logical modes + Turbo Quiet/Extreme branch) */}
      <section className="glass-card" aria-label="性能模式切换">
        <div className="mode-rail">
          {MODE_ORDER.map(({ id, icon }) => {
            const meta = MODE_META[id];
            const isActive = activeMode === id;
            const effectiveIcon: KineticIconName =
              id === 'turbo'
                ? turboTier === 'quiet'
                  ? 'mode-turbo-quiet'
                  : 'mode-turbo-extreme'
                : icon;
            return (
              <button
                key={id}
                type="button"
                className={`mode-btn ${isActive ? 'active' : ''}`}
                style={{ ['--mode-accent' as string]: meta.accent }}
                aria-pressed={isActive}
                onClick={() => onSelectMode(id)}
              >
                <KineticIcon name={effectiveIcon} size={22} active={isActive} />
                <span className="mode-btn-label">{meta.label}</span>
              </button>
            );
          })}
        </div>

        {activeMode === 'turbo' && (
          <div className="turbo-subbar">
            <span className="card-hint">狂飙分支预设：</span>
            <div className="seg-group" role="group" aria-label="狂飙分支">
              <button
                type="button"
                className={`seg-btn ${turboTier === 'quiet' ? 'active' : ''}`}
                onClick={() => onSelectTurboTier('quiet')}
              >
                <KineticIcon name="mode-turbo-quiet" size={16} active={turboTier === 'quiet'} />
                静音狂飙
              </button>
              <button
                type="button"
                className={`seg-btn ${turboTier === 'extreme' ? 'active' : ''}`}
                onClick={() => onSelectTurboTier('extreme')}
              >
                <KineticIcon name="mode-turbo-extreme" size={16} active={turboTier === 'extreme'} />
                极限狂飙
              </button>
            </div>
          </div>
        )}
      </section>

      {/* Live Telemetry KPIs (distinct RAM vs Storage icons!) */}
      <section className="grid-4" aria-label="实时核心指标">
        <div className="metric-tile">
          <div className="metric-tile-top">
            <span>CPU 处理器</span>
            <KineticIcon name="cpu" size={18} active />
          </div>
          <div className="metric-value">
            {fmt(telemetry.cpuUsagePercent, 0)}
            <span className="metric-unit">%</span>
          </div>
          <div className="metric-sub">
            {telemetry.cpuFreqMhz ? `${telemetry.cpuFreqMhz} MHz` : '--'} · 温度 {fmt(telemetry.cpuTempC, 1)} °C
          </div>
        </div>

        <div className="metric-tile">
          <div className="metric-tile-top">
            <span>RTX 独显</span>
            <KineticIcon name="gpu-chip" size={18} active />
          </div>
          <div className="metric-value">
            {fmt(telemetry.gpuTempC, 0)}
            <span className="metric-unit">°C</span>
          </div>
          <div className="metric-sub">
            {fmt(telemetry.gpuPowerW, 1)} W · 占用 {fmt(telemetry.gpuUsagePercent, 0)}%
          </div>
        </div>

        <div className="metric-tile">
          <div className="metric-tile-top">
            <span>内存占用</span>
            <KineticIcon name="ram-stick" size={18} active />
          </div>
          <div className="metric-value">
            {ramPct ?? '--'}
            <span className="metric-unit">%</span>
          </div>
          <div className="metric-sub">
            {telemetry.ramUsedMb ? `${(telemetry.ramUsedMb / 1024).toFixed(1)} GB` : '--'} /{' '}
            {telemetry.ramTotalMb ? `${(telemetry.ramTotalMb / 1024).toFixed(1)} GB` : '--'}
          </div>
        </div>

        <div className="metric-tile">
          <div className="metric-tile-top">
            <span>固态存储</span>
            <KineticIcon name="storage-drive" size={18} active />
          </div>
          <div className="metric-value">
            {fmt(telemetry.diskUsagePercent, 0)}
            <span className="metric-unit">%</span>
          </div>
          <div className="metric-sub">
            风扇 {telemetry.cpuFanRpm ?? '--'} / {telemetry.gpuFanRpm ?? '--'} RPM {strongCooling ? '· 强冷' : ''}
          </div>
        </div>
      </section>

      {/* Smooth 30fps Telemetry Curves (no "充电中" label) */}
      <section className="grid-2" aria-label="实时温度曲线">
        <TelemetryChart title="CPU 封装温度" values={cpuTempHistory} color={MODE_META[activeMode].accent} unit="°C" min={30} max={100} />
        <TelemetryChart title="GPU 核心温度" values={gpuTempHistory} color="#34d399" unit="°C" min={30} max={95} />
      </section>

      {/* 13 Quick Controls (offset-preserving HTML5 drag using transparent ghost / exact cursor grab) */}
      <section className="glass-card" aria-label="快捷控制">
        <div className="card-head">
          <div className="card-title-row">
            <h2 className="card-title">快捷控制</h2>
            <span className="card-hint">支持按住原位拖动排序</span>
          </div>
          <span className="card-hint">
            高刷：{quickSettings.values.highRefresh ? '240 Hz' : '60 Hz'}
          </span>
        </div>
        <div className="quick-grid">
          {quickOrder.map((item) => {
            const on = !!quickSettings.values[item.key];
            return (
              <button
                key={item.key}
                type="button"
                draggable
                className={`quick-tile ${on ? 'active' : ''} ${dragKey === item.key ? 'dragging' : ''}`}
                aria-pressed={on}
                onClick={() => onToggleQuick(item.key)}
                onDragStart={(e) => {
                  setDragKey(item.key);
                  // Preserve exact click offset relative to the tile instead of snapping to center
                  const rect = e.currentTarget.getBoundingClientRect();
                  e.dataTransfer.setDragImage(e.currentTarget, e.clientX - rect.left, e.clientY - rect.top);
                  e.dataTransfer.effectAllowed = 'move';
                }}
                onDragOver={(e) => e.preventDefault()}
                onDrop={() => {
                  if (!dragKey || dragKey === item.key) return;
                  const next = [...quickOrder];
                  const fromIdx = next.findIndex((i) => i.key === dragKey);
                  const toIdx = next.findIndex((i) => i.key === item.key);
                  if (fromIdx >= 0 && toIdx >= 0) {
                    const [moved] = next.splice(fromIdx, 1);
                    next.splice(toIdx, 0, moved);
                    setQuickOrder(next);
                  }
                  setDragKey(null);
                }}
                onDragEnd={() => setDragKey(null)}
              >
                <KineticIcon name={item.icon} size={21} active={on} />
                <span className="quick-tile-label">{item.label}</span>
              </button>
            );
          })}
        </div>
      </section>
    </div>
  );
}
