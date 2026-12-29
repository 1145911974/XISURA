import { HomeHero } from '../components/HomeHero';
import { HoverTelemetryChart } from '../components/HoverTelemetryChart';
import { KineticIcon } from '../components/KineticIcon';
import {
  type ControlModeId,
  type TelemetrySnapshot,
  type TurboBranchTier,
} from '../types/contracts';

interface HomePageProps {
  activeMode: ControlModeId;
  turboTier: TurboBranchTier;
  strongCooling: boolean;
  automationEnabled: boolean;
  telemetry: TelemetrySnapshot;
  cpuTempHistory: Array<number | null>;
  cpuUsageHistory: Array<number | null>;
  gpuTempHistory: Array<number | null>;
  gpuUsageHistory: Array<number | null>;
  cpuFanHistory: Array<number | null>;
  gpuFanHistory: Array<number | null>;
  initialHeroView?: 'logo' | 'radar';
  onSelectMode: (mode: ControlModeId) => void;
  onSelectTurboTier: (tier: TurboBranchTier) => void;
  onToggleAutomation: () => void;
}

const MEM_BAR_HEIGHTS = [34, 46, 54, 48, 39, 28, 42, 52, 44, 31];

function tempStatusLabel(t: number | null): string {
  if (t == null) return '温度未知';
  if (t < 52) return '凉爽';
  if (t < 72) return '正常';
  if (t < 86) return '偏高';
  return '高温';
}

function MonitorPanelV1({
  title,
  iconName,
  tempC,
  refTempC,
  usagePercent,
  usageHistory,
  detail1Label,
  detail1Value,
  detail2Label,
  detail2Value,
}: {
  title: string;
  iconName: 'cpu' | 'gpu-chip';
  tempC: number | null;
  refTempC: number;
  usagePercent: number | null;
  usageHistory: Array<number | null>;
  detail1Label: string;
  detail1Value: string;
  detail2Label: string;
  detail2Value: string;
}) {
  const dotPct = tempC != null ? Math.max(2, Math.min(98, ((tempC - 25) / 75) * 100)) : null;
  const wallPct = Math.max(10, Math.min(98, ((refTempC - 25) / 75) * 100));

  return (
    <div className="glass-card" style={{ padding: '16px 18px', display: 'flex', flexDirection: 'column', gap: 14, justifyContent: 'space-between' }}>
      {/* Title Row */}
      <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10 }}>
        <KineticIcon name={iconName} size={22} active />
        <span style={{ fontSize: 17, fontWeight: 620 }}>{title}</span>
      </div>

      {/* Thermal Zone with 14-Stop Thermal Spectrum Bar */}
      <div style={{ display: 'grid', gridTemplateColumns: '116px 1fr', gap: 14, alignItems: 'center' }}>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
          <div className="tabular" style={{ fontSize: 31, fontWeight: 670, lineHeight: 1.05 }}>
            {tempC != null ? `${tempC.toFixed(1)} °C` : '-- °C'}
          </div>
          <div style={{ fontSize: 13, fontWeight: 560, color: 'rgba(255,255,255,0.74)' }}>
            {tempStatusLabel(tempC)}
          </div>
        </div>

        <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
          <div className="thermal-spectrum-bar">
            <span className="thermal-wall-tick" style={{ left: `${wallPct}%` }} />
            {dotPct != null && <span className="thermal-dot" style={{ left: `${dotPct}%` }} />}
          </div>
          <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 9.5, color: 'rgba(255,255,255,0.62)', padding: '0 8px' }}>
            <span>40°C</span>
            <span>60°C</span>
            <span>80°C</span>
          </div>
          <div className="tabular" style={{ textAlign: 'right', fontSize: 12, color: 'rgba(255,255,255,0.72)', fontWeight: 550 }}>
            参考 {refTempC}°C
          </div>
        </div>
      </div>

      {/* Usage Zone (最近 60 秒) */}
      <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11.5, color: 'rgba(255,255,255,0.65)' }}>
          <span>最近 60 秒</span>
          <strong className="tabular" style={{ color: '#fff', fontSize: 12 }}>
            {usagePercent != null ? `${usagePercent.toFixed(0)} %` : '-- %'}
          </strong>
        </div>
        <HoverTelemetryChart
          height={114}
          showLegend={false}
          series={[{ id: `${iconName}-u`, label: '负载', values: usageHistory, color: 'var(--accent)', unit: '%', min: 0, max: 100 }]}
          emptyLabel="等待采样"
        />
      </div>

      {/* Bottom 2-Column Metric Capsule */}
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1px 1fr', alignItems: 'center', paddingTop: 6, borderTop: '1px solid rgba(255,255,255,0.08)' }}>
        <div style={{ textAlign: 'center', display: 'flex', flexDirection: 'column', gap: 2 }}>
          <span style={{ fontSize: 11.5, color: 'rgba(255,255,255,0.65)' }}>{detail1Label}</span>
          <strong className="tabular" style={{ fontSize: 15, fontWeight: 620 }}>{detail1Value}</strong>
        </div>
        <div style={{ height: 30, background: 'rgba(255,255,255,0.12)' }} />
        <div style={{ textAlign: 'center', display: 'flex', flexDirection: 'column', gap: 2 }}>
          <span style={{ fontSize: 11.5, color: 'rgba(255,255,255,0.65)' }}>{detail2Label}</span>
          <strong className="tabular" style={{ fontSize: 15, fontWeight: 620 }}>{detail2Value}</strong>
        </div>
      </div>
    </div>
  );
}

export function HomePage({
  activeMode,
  turboTier,
  strongCooling,
  automationEnabled,
  telemetry,
  cpuUsageHistory,
  gpuUsageHistory,
  cpuFanHistory,
  gpuFanHistory,
  initialHeroView = 'logo',
  onSelectMode,
  onSelectTurboTier,
  onToggleAutomation,
}: HomePageProps) {
  const isCustomActive = activeMode === 'custom1' || activeMode === 'custom2' || activeMode === 'custom3';

  const memUsedGb = telemetry.ramUsedMb != null ? telemetry.ramUsedMb / 1024 : null;
  const memTotalGb = telemetry.ramTotalMb != null ? telemetry.ramTotalMb / 1024 : null;
  const memPct = memUsedGb != null && memTotalGb ? (memUsedGb / memTotalGb) * 100 : 0;
  const memLit = Math.round((memPct / 100) * 10);

  const sysUsed = telemetry.systemDriveUsedGb;
  const sysTotal = telemetry.systemDriveTotalGb;
  const sysPct = sysUsed != null && sysTotal ? (sysUsed / sysTotal) * 100 : telemetry.diskUsagePercent ?? 0;
  const sysRemain = sysUsed != null && sysTotal ? Math.max(0, sysTotal - sysUsed) : null;

  const allUsed = telemetry.allDrivesUsedGb;
  const allTotal = telemetry.allDrivesTotalGb;
  const allPct = allUsed != null && allTotal ? (allUsed / allTotal) * 100 : telemetry.diskUsagePercent ?? 0;
  const allRemain = allUsed != null && allTotal ? Math.max(0, allTotal - allUsed) : null;

  const cpuRef = activeMode === 'turbo' ? 96 : activeMode === 'gaming' ? 92 : 82;
  const gpuRef = activeMode === 'turbo' ? 87 : activeMode === 'gaming' ? 84 : 78;

  return (
    <div className="home-v1-grid">
      {/* Left: Floating HomeHero with New Wave Logo / Radar + Adaptive Mode */}
      <HomeHero
        activeMode={activeMode}
        turboTier={turboTier}
        strongCooling={strongCooling}
        automationEnabled={automationEnabled}
        cpuName={telemetry.cpuName}
        gpuName={telemetry.gpuName}
        initialView={initialHeroView}
        onToggleAutomation={onToggleAutomation}
      />

      {/* Right: HomeMonitorGrid + 4-Column Expandable HomeModeBar */}
      <div style={{ display: 'grid', gridTemplateRows: '1.46fr 0.94fr 154px', gap: 15 }}>
        {/* Top Pair of MonitorPanel Cards */}
        <div className="grid-2" style={{ gap: 15 }}>
          <MonitorPanelV1
            title="处理器 CPU"
            iconName="cpu"
            tempC={telemetry.cpuTempC}
            refTempC={cpuRef}
            usagePercent={telemetry.cpuUsagePercent}
            usageHistory={cpuUsageHistory}
            detail1Label="频率（平滑）"
            detail1Value={telemetry.cpuFreqMhz != null ? `${(telemetry.cpuFreqMhz / 1000).toFixed(2)} GHz` : '--'}
            detail2Label="功耗"
            detail2Value={telemetry.cpuPackagePowerW != null ? `${telemetry.cpuPackagePowerW.toFixed(1)} W` : '--'}
          />
          <MonitorPanelV1
            title="显卡 GPU"
            iconName="gpu-chip"
            tempC={telemetry.gpuTempC}
            refTempC={gpuRef}
            usagePercent={telemetry.gpuUsagePercent}
            usageHistory={gpuUsageHistory}
            detail1Label="显存"
            detail1Value={
              telemetry.gpuVramUsedMb != null && telemetry.gpuVramTotalMb != null
                ? `${(telemetry.gpuVramUsedMb / 1024).toFixed(1)}/${(telemetry.gpuVramTotalMb / 1024).toFixed(0)} GB`
                : '--'
            }
            detail2Label="功耗"
            detail2Value={telemetry.gpuPowerW != null ? `${telemetry.gpuPowerW.toFixed(1)} W` : '--'}
          />
        </div>

        {/* Middle Unified Memory | Storage | Fans Acrylic Card */}
        <div className="glass-card" style={{ display: 'grid', gridTemplateColumns: '0.88fr 1px 1.38fr 1px 1.1fr', gap: 16, padding: '16px 18px', alignItems: 'stretch' }}>
          {/* Memory with 10 Staggered-Height Capsules */}
          <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 12 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 16, fontWeight: 600 }}>
              <KineticIcon name="ram-stick" size={20} active />
              内存
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 12, paddingBottom: 8 }}>
              <div className="tabular" style={{ fontSize: 21, fontWeight: 640 }}>
                {memUsedGb != null && memTotalGb != null ? `${memUsedGb.toFixed(1)}/${memTotalGb.toFixed(0)} GB` : '--/-- GB'}
              </div>
              <div className="mem-eq-v1" style={{ height: 68 }} aria-label="内存占用阶梯柱">
                {MEM_BAR_HEIGHTS.map((h, i) => (
                  <div key={i} className={`mem-cap-v1 ${i < memLit ? 'lit' : ''}`} style={{ height: h }}>
                    <div className="mem-cap-fill" />
                  </div>
                ))}
              </div>
            </div>
          </div>

          <div style={{ background: 'rgba(255,255,255,0.12)' }} />

          {/* Storage: C 盘 + 所有盘 */}
          <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 12 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 16, fontWeight: 600 }}>
              <KineticIcon name="storage-drive" size={20} active />
              存储
            </div>

            <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
              <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12.5 }}>
                  <span style={{ color: 'rgba(255,255,255,0.82)' }}>C 盘</span>
                  <strong className="tabular">
                    {sysUsed != null && sysTotal != null ? `${sysUsed.toFixed(0)}/${sysTotal.toFixed(0)} GB` : `${sysPct.toFixed(0)}%`}
                  </strong>
                </div>
                <div className="storage-bar-track" style={{ height: 11, borderRadius: 5 }}>
                  <div className="storage-bar-fill" style={{ width: `${Math.min(100, sysPct)}%`, background: 'linear-gradient(90deg, rgba(var(--accent-rgb), 0.7), var(--accent))' }} />
                </div>
                <span className="card-hint tabular">{sysRemain != null ? `剩余 ${sysRemain.toFixed(0)} GB` : '剩余 -- GB'}</span>
              </div>

              <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12.5 }}>
                  <span style={{ color: 'rgba(255,255,255,0.82)' }}>所有盘</span>
                  <strong className="tabular">
                    {allUsed != null && allTotal != null ? `${allUsed.toFixed(0)}/${allTotal.toFixed(0)} GB` : `${allPct.toFixed(0)}%`}
                  </strong>
                </div>
                <div className="storage-bar-track" style={{ height: 11, borderRadius: 5 }}>
                  <div className="storage-bar-fill" style={{ width: `${Math.min(100, allPct)}%`, background: 'linear-gradient(90deg, rgba(var(--accent-rgb), 0.7), var(--accent))' }} />
                </div>
                <span className="card-hint tabular">{allRemain != null ? `剩余 ${allRemain.toFixed(0)} GB` : '剩余 -- GB'}</span>
              </div>
            </div>
          </div>

          <div style={{ background: 'rgba(255,255,255,0.12)' }} />

          {/* Dual Fans stacked 60s curves */}
          <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 8 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 16, fontWeight: 600 }}>
              <KineticIcon name="fan-blade" size={20} active={strongCooling} />
              风扇
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12 }}>
                <span style={{ color: 'rgba(255,255,255,0.8)' }}>CPU 风扇</span>
                <strong className="tabular">{telemetry.cpuFanRpm != null ? `${telemetry.cpuFanRpm} RPM` : '-- RPM'}</strong>
              </div>
              <HoverTelemetryChart
                height={58}
                showLegend={false}
                series={[{ id: 'hf-cpu', label: 'CPU', values: cpuFanHistory, color: 'var(--accent)', unit: ' RPM', min: 0, max: 6000 }]}
                emptyLabel="--"
              />
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12 }}>
                <span style={{ color: 'rgba(255,255,255,0.8)' }}>GPU 风扇</span>
                <strong className="tabular">{telemetry.gpuFanRpm != null ? `${telemetry.gpuFanRpm} RPM` : '-- RPM'}</strong>
              </div>
              <HoverTelemetryChart
                height={58}
                showLegend={false}
                series={[{ id: 'hf-gpu', label: 'GPU', values: gpuFanHistory, color: 'var(--accent)', unit: ' RPM', min: 0, max: 6000 }]}
                emptyLabel="--"
              />
            </div>
          </div>
        </div>

        {/* Bottom 4-Column Expandable HomeModeBar (办公 | 游戏 | 狂飙 | 自定义) */}
        <div className="mode-bar-v1" role="group" aria-label="性能模式切换栏">
          {/* 办公 */}
          <div className={`mode-cell-v1 ${activeMode === 'office' ? 'active' : ''}`}>
            <button type="button" className="mode-cell-main-btn" onClick={() => onSelectMode('office')}>
              <KineticIcon name="mode-office" size={30} active={activeMode === 'office'} />
              <span style={{ fontSize: 15, fontWeight: 600 }}>办公</span>
              <span className="mode-cell-indicator" />
            </button>
          </div>
          <div className="mode-bar-divider" />

          {/* 游戏 */}
          <div className={`mode-cell-v1 ${activeMode === 'gaming' ? 'active' : ''}`}>
            <button type="button" className="mode-cell-main-btn" onClick={() => onSelectMode('gaming')}>
              <KineticIcon name="mode-gaming" size={30} active={activeMode === 'gaming'} />
              <span style={{ fontSize: 15, fontWeight: 600 }}>游戏</span>
              <span className="mode-cell-indicator" />
            </button>
          </div>
          <div className="mode-bar-divider" />

          {/* 狂飙 (expands inline to 静音狂飙 | 极限狂飙) */}
          <div className={`mode-cell-v1 has-sub ${activeMode === 'turbo' ? 'active' : ''}`}>
            <button type="button" className="mode-cell-main-btn" onClick={() => onSelectMode('turbo')}>
              <KineticIcon name="mode-turbo" size={30} active={activeMode === 'turbo'} />
              <span style={{ fontSize: 15, fontWeight: 600 }}>狂飙</span>
            </button>
            {activeMode === 'turbo' && (
              <div className="mode-sub-tray">
                <button
                  type="button"
                  className={`mode-sub-btn ${turboTier === 'quiet' ? 'active' : ''}`}
                  onClick={() => onSelectTurboTier('quiet')}
                >
                  <span>静音狂飙</span>
                  <span className="mode-sub-line" />
                </button>
                <button
                  type="button"
                  className={`mode-sub-btn ${turboTier === 'extreme' ? 'active' : ''}`}
                  onClick={() => onSelectTurboTier('extreme')}
                >
                  <span>极限狂飙</span>
                  <span className="mode-sub-line" />
                </button>
              </div>
            )}
          </div>
          <div className="mode-bar-divider" />

          {/* 自定义 (expands inline to 预设一 | 预设二 | 预设三) */}
          <div className={`mode-cell-v1 has-sub ${isCustomActive ? 'active' : ''}`}>
            <button
              type="button"
              className="mode-cell-main-btn"
              onClick={() => onSelectMode(isCustomActive ? activeMode : 'custom1')}
            >
              <KineticIcon name="mode-custom1" size={30} active={isCustomActive} />
              <span style={{ fontSize: 15, fontWeight: 600 }}>自定义</span>
            </button>
            {isCustomActive && (
              <div className="mode-sub-tray">
                {([['custom1', '预设一'], ['custom2', '预设二'], ['custom3', '预设三']] as const).map(([cid, lbl]) => (
                  <button
                    key={cid}
                    type="button"
                    className={`mode-sub-btn ${activeMode === cid ? 'active' : ''}`}
                    onClick={() => onSelectMode(cid)}
                  >
                    <span>{lbl}</span>
                    <span className="mode-sub-line" />
                  </button>
                ))}
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
