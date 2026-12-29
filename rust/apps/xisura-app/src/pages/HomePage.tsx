import { useState } from 'react';
import { HomeHero } from '../components/HomeHero';
import { HoverTelemetryChart } from '../components/HoverTelemetryChart';
import { KineticIcon, type KineticIconName } from '../components/KineticIcon';
import { QUICK_META, QuickMenuEditorModal } from '../components/QuickMenuEditorModal';
import {
  MODE_META,
  type ControlModeId,
  type QuickSettingKey,
  type QuickSettingsState,
  type TelemetrySnapshot,
  type TurboBranchTier,
} from '../types/contracts';

interface HomePageProps {
  activeMode: ControlModeId;
  turboTier: TurboBranchTier;
  strongCooling: boolean;
  automationEnabled: boolean;
  automationReason: string;
  telemetry: TelemetrySnapshot;
  cpuTempHistory: Array<number | null>;
  cpuUsageHistory: Array<number | null>;
  gpuTempHistory: Array<number | null>;
  gpuUsageHistory: Array<number | null>;
  cpuFanHistory: Array<number | null>;
  gpuFanHistory: Array<number | null>;
  quickSettings: QuickSettingsState;
  visibleQuickKeys: QuickSettingKey[];
  initialHeroView?: 'logo' | 'radar';
  onSaveQuickKeys: (next: QuickSettingKey[]) => void;
  onSelectMode: (mode: ControlModeId) => void;
  onSelectTurboTier: (tier: TurboBranchTier) => void;
  onToggleQuick: (key: QuickSettingKey) => void;
  onToggleAutomation: () => void;
}

const MODE_ORDER: ControlModeId[] = ['office', 'gaming', 'turbo', 'custom1', 'custom2', 'custom3'];
const MODE_ICON: Record<ControlModeId, KineticIconName> = {
  office: 'mode-office',
  gaming: 'mode-gaming',
  turbo: 'mode-turbo',
  custom1: 'mode-custom1',
  custom2: 'mode-custom2',
  custom3: 'mode-custom3',
};

function ArcRing({ percent, color, label }: { percent: number; color: string; label: string }) {
  const r = 24;
  const c = 2 * Math.PI * r;
  const clamped = Math.max(0, Math.min(100, percent));
  return (
    <div style={{ position: 'relative', width: 58, height: 58, flexShrink: 0 }}>
      <svg viewBox="0 0 60 60" style={{ width: 58, height: 58, transform: 'rotate(-90deg)' }}>
        <circle cx="30" cy="30" r={r} fill="none" stroke="rgba(255,255,255,0.09)" strokeWidth="5.5" />
        <circle
          cx="30"
          cy="30"
          r={r}
          fill="none"
          stroke={color}
          strokeWidth="5.5"
          strokeLinecap="round"
          strokeDasharray={c}
          strokeDashoffset={c * (1 - clamped / 100)}
          style={{ filter: `drop-shadow(0 0 7px ${color})`, transition: 'stroke-dashoffset 0.4s cubic-bezier(0.22,1,0.36,1)' }}
        />
      </svg>
      <div style={{ position: 'absolute', inset: 0, display: 'grid', placeItems: 'center', fontSize: 11.5, fontWeight: 700, fontVariantNumeric: 'tabular-nums' }}>
        {label}
      </div>
    </div>
  );
}

export function HomePage({
  activeMode,
  turboTier,
  strongCooling,
  automationEnabled,
  automationReason,
  telemetry,
  cpuTempHistory,
  cpuUsageHistory,
  gpuTempHistory,
  gpuUsageHistory,
  cpuFanHistory,
  gpuFanHistory,
  quickSettings,
  visibleQuickKeys,
  initialHeroView = 'logo',
  onSaveQuickKeys,
  onSelectMode,
  onSelectTurboTier,
  onToggleQuick,
  onToggleAutomation,
}: HomePageProps) {
  const [editorOpen, setEditorOpen] = useState(false);

  const memUsedGb = telemetry.ramUsedMb != null ? telemetry.ramUsedMb / 1024 : null;
  const memTotalGb = telemetry.ramTotalMb != null ? telemetry.ramTotalMb / 1024 : null;
  const memPct = memUsedGb != null && memTotalGb ? (memUsedGb / memTotalGb) * 100 : 0;
  const memLitBars = Math.round((memPct / 100) * 10);

  const sysPct = telemetry.systemDriveUsedGb != null && telemetry.systemDriveTotalGb
    ? (telemetry.systemDriveUsedGb / telemetry.systemDriveTotalGb) * 100
    : telemetry.diskUsagePercent ?? 0;
  const allPct = telemetry.allDrivesUsedGb != null && telemetry.allDrivesTotalGb
    ? (telemetry.allDrivesUsedGb / telemetry.allDrivesTotalGb) * 100
    : telemetry.diskUsagePercent ?? 0;

  return (
    <div className="page-stack">
      <div className="home-grid">
        {/* Left Column: Hero Showcase + Quick Controls Dock */}
        <div className="home-left-col">
          <HomeHero
            activeMode={activeMode}
            turboTier={turboTier}
            strongCooling={strongCooling}
            automationEnabled={automationEnabled}
            automationReason={automationReason}
            cpuName={telemetry.cpuName}
            gpuName={telemetry.gpuName}
            initialView={initialHeroView}
            onToggleAutomation={onToggleAutomation}
          />

          <div className="glass-card" style={{ padding: '14px 16px' }}>
            <div className="card-head" style={{ marginBottom: 10 }}>
              <div className="card-title-row">
                <h3 className="card-title">快捷控制</h3>
                <span className="card-hint">{visibleQuickKeys.length} 项显示</span>
              </div>
              <button type="button" className="btn btn-sm" onClick={() => setEditorOpen(true)}>
                自定义排序
              </button>
            </div>

            <div className="quick-grid">
              {visibleQuickKeys.map((key) => {
                const info = QUICK_META[key];
                const isOn = !!quickSettings.values[key] || (key === 'strongCooling' && strongCooling);
                return (
                  <button
                    key={key}
                    type="button"
                    className={`quick-tile ${isOn ? 'active' : ''}`}
                    onClick={() => onToggleQuick(key)}
                    style={{ cursor: 'pointer' }}
                  >
                    <KineticIcon name={info.icon} size={17} active={isOn} />
                    <span className="quick-tile-label">{info.label}</span>
                  </button>
                );
              })}
            </div>
          </div>
        </div>

        {/* Right Column: Dual CPU/GPU Monitor Cards + Unified Memory/Storage/Fan Deck + Mode Bar */}
        <div className="home-right-col">
          <div className="monitor-pair">
            {/* CPU Monitor Card */}
            <div className="glass-card monitor-card">
              <div className="monitor-top">
                <div>
                  <div className="card-title-row" style={{ marginBottom: 4 }}>
                    <span style={{ width: 8, height: 8, borderRadius: '50%', background: 'var(--cpu-accent)', boxShadow: '0 0 9px var(--cpu-accent)' }} />
                    <span className="card-title">处理器 CPU</span>
                  </div>
                  <div className="monitor-kpi">
                    {telemetry.cpuTempC != null ? `${telemetry.cpuTempC.toFixed(1)}°` : '-- °C'}
                  </div>
                </div>
                <ArcRing
                  percent={telemetry.cpuUsagePercent ?? 0}
                  color="var(--cpu-accent)"
                  label={telemetry.cpuUsagePercent != null ? `${telemetry.cpuUsagePercent.toFixed(0)}%` : '--'}
                />
              </div>

              <div className="monitor-meta-row">
                <span className="badge">{telemetry.cpuFreqMhz != null ? `${(telemetry.cpuFreqMhz / 1000).toFixed(2)} GHz` : '-- GHz'}</span>
                <span className="badge">{telemetry.cpuPackagePowerW != null ? `${telemetry.cpuPackagePowerW.toFixed(1)} W` : '-- W'}</span>
                <span className="badge">{telemetry.cpuLogicalCores ?? 16} 线程</span>
              </div>

              <HoverTelemetryChart
                height={102}
                series={[
                  { id: 'cpu-temp', label: '温度', values: cpuTempHistory, color: '#ff4d63', unit: '°C', min: 30, max: 100 },
                  { id: 'cpu-load', label: '负载', values: cpuUsageHistory, color: '#fb923c', unit: '%', min: 0, max: 100, dashed: true },
                ]}
                emptyLabel="等待 CPU 温度/负载采样"
              />
            </div>

            {/* GPU Monitor Card */}
            <div className="glass-card monitor-card">
              <div className="monitor-top">
                <div>
                  <div className="card-title-row" style={{ marginBottom: 4 }}>
                    <span style={{ width: 8, height: 8, borderRadius: '50%', background: 'var(--gpu-accent)', boxShadow: '0 0 9px var(--gpu-accent)' }} />
                    <span className="card-title">显卡 GPU</span>
                  </div>
                  <div className="monitor-kpi">
                    {telemetry.gpuTempC != null ? `${telemetry.gpuTempC.toFixed(1)}°` : '-- °C'}
                  </div>
                </div>
                <ArcRing
                  percent={telemetry.gpuUsagePercent ?? 0}
                  color="var(--gpu-accent)"
                  label={telemetry.gpuUsagePercent != null ? `${telemetry.gpuUsagePercent.toFixed(0)}%` : '--'}
                />
              </div>

              <div className="monitor-meta-row">
                <span className="badge">{telemetry.gpuCoreClockMhz != null ? `${telemetry.gpuCoreClockMhz} MHz` : '-- MHz'}</span>
                <span className="badge">{telemetry.gpuPowerW != null ? `${telemetry.gpuPowerW.toFixed(1)} W` : '-- W'}</span>
                <span className="badge">
                  {telemetry.gpuVramUsedMb != null && telemetry.gpuVramTotalMb
                    ? `${(telemetry.gpuVramUsedMb / 1024).toFixed(1)}/${(telemetry.gpuVramTotalMb / 1024).toFixed(0)}G`
                    : '-- VRAM'}
                </span>
              </div>

              <HoverTelemetryChart
                height={102}
                series={[
                  { id: 'gpu-temp', label: '温度', values: gpuTempHistory, color: '#22d3ee', unit: '°C', min: 30, max: 95 },
                  { id: 'gpu-load', label: '负载', values: gpuUsageHistory, color: '#34d399', unit: '%', min: 0, max: 100, dashed: true },
                ]}
                emptyLabel="等待 GPU 温度/负载采样"
              />
            </div>
          </div>

          {/* Unified Memory · Storage · Dual Fans Instrument Deck */}
          <div className="glass-card deck-strip">
            {/* Memory 10-bar Equalizer */}
            <div className="deck-section">
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span className="card-title-row" style={{ fontSize: 12.5, fontWeight: 620 }}>
                  <KineticIcon name="ram-stick" size={16} active />
                  内存
                </span>
                <span className="badge tabular">{memPct.toFixed(0)}%</span>
              </div>
              <div className="well mem-eq" aria-label="内存占用均衡条">
                {Array.from({ length: 10 }).map((_, i) => (
                  <div
                    key={i}
                    className={`mem-bar ${i < memLitBars ? 'lit' : ''}`}
                    style={{ height: `${38 + i * 6.5}%` }}
                  />
                ))}
              </div>
              <div className="card-hint tabular">
                {memUsedGb != null && memTotalGb != null
                  ? `${memUsedGb.toFixed(1)} / ${memTotalGb.toFixed(0)} GB 已用`
                  : '读取中'}
              </div>
            </div>

            {/* Dual Storage Bars */}
            <div className="deck-section">
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span className="card-title-row" style={{ fontSize: 12.5, fontWeight: 620 }}>
                  <KineticIcon name="storage-drive" size={16} active />
                  存储空间
                </span>
                <span className="badge tabular">{allPct.toFixed(0)}%</span>
              </div>

              <div style={{ display: 'flex', flexDirection: 'column', gap: 9, marginTop: 2 }}>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11 }}>
                    <span style={{ color: 'var(--text-secondary)' }}>系统 C 盘</span>
                    <span className="tabular">
                      {telemetry.systemDriveUsedGb != null && telemetry.systemDriveTotalGb != null
                        ? `${telemetry.systemDriveUsedGb.toFixed(0)} / ${telemetry.systemDriveTotalGb.toFixed(0)}G`
                        : `${sysPct.toFixed(0)}%`}
                    </span>
                  </div>
                  <div className="storage-bar-track">
                    <div className={`storage-bar-fill ${sysPct > 85 ? 'warn' : ''}`} style={{ width: `${Math.min(100, sysPct)}%` }} />
                  </div>
                </div>

                <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11 }}>
                    <span style={{ color: 'var(--text-secondary)' }}>所有磁盘</span>
                    <span className="tabular">
                      {telemetry.allDrivesUsedGb != null && telemetry.allDrivesTotalGb != null
                        ? `${telemetry.allDrivesUsedGb.toFixed(0)} / ${telemetry.allDrivesTotalGb.toFixed(0)}G`
                        : `${allPct.toFixed(0)}%`}
                    </span>
                  </div>
                  <div className="storage-bar-track">
                    <div className={`storage-bar-fill ${allPct > 88 ? 'warn' : ''}`} style={{ width: `${Math.min(100, allPct)}%` }} />
                  </div>
                </div>
              </div>
            </div>

            {/* Dual Fans Live RPM Curves */}
            <div className="deck-section">
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span className="card-title-row" style={{ fontSize: 12.5, fontWeight: 620 }}>
                  <KineticIcon name="fan-blade" size={16} active={strongCooling} />
                  双风扇转速
                </span>
                <span className="card-hint tabular">
                  {telemetry.cpuFanRpm ?? '--'} / {telemetry.gpuFanRpm ?? '--'} RPM
                </span>
              </div>
              <HoverTelemetryChart
                height={70}
                showLegend={false}
                series={[
                  { id: 'fan-cpu', label: 'CPU', values: cpuFanHistory, color: '#ff4d63', unit: ' RPM', min: 0, max: 6000 },
                  { id: 'fan-gpu', label: 'GPU', values: gpuFanHistory, color: '#22d3ee', unit: ' RPM', min: 0, max: 6000 },
                ]}
                emptyLabel="风扇转速由 EC/服务回读"
              />
            </div>
          </div>

          {/* Performance Mode Rail + Turbo Sub-Branch */}
          <div className="glass-card" style={{ padding: '14px 16px', display: 'flex', flexDirection: 'column', gap: 10 }}>
            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: 8 }}>
              <div className="card-title-row">
                <h3 className="card-title">运行模式</h3>
                <span className="card-hint">即点即切 · 零弹窗干扰</span>
              </div>

              {activeMode === 'turbo' && (
                <div className="seg-group" aria-label="狂飙子档位">
                  <button
                    type="button"
                    className={`seg-btn ${turboTier === 'quiet' ? 'active' : ''}`}
                    onClick={() => onSelectTurboTier('quiet')}
                  >
                    静音狂飙
                  </button>
                  <button
                    type="button"
                    className={`seg-btn ${turboTier === 'extreme' ? 'active' : ''}`}
                    onClick={() => onSelectTurboTier('extreme')}
                  >
                    极限狂飙
                  </button>
                </div>
              )}
            </div>

            <div className="mode-rail">
              {MODE_ORDER.map((mode) => {
                const meta = MODE_META[mode];
                const isActive = activeMode === mode;
                return (
                  <button
                    key={mode}
                    type="button"
                    className={`mode-btn ${isActive ? 'active' : ''}`}
                    style={{ '--btn-accent': meta.accent, '--btn-rgb': meta.rgb } as React.CSSProperties}
                    aria-pressed={isActive}
                    onClick={() => onSelectMode(mode)}
                  >
                    <KineticIcon name={MODE_ICON[mode]} size={21} active={isActive} />
                    <span className="mode-btn-label">{meta.label}</span>
                  </button>
                );
              })}
            </div>
          </div>
        </div>
      </div>

      {editorOpen && (
        <QuickMenuEditorModal
          visibleKeys={visibleQuickKeys}
          onSave={onSaveQuickKeys}
          onClose={() => setEditorOpen(false)}
        />
      )}
    </div>
  );
}
