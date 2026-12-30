import { useEffect, useState } from 'react';
import { HomeHero } from '../components/HomeHero';
import { HoverTelemetryChart } from '../components/HoverTelemetryChart';
import { KineticIcon } from '../components/KineticIcon';
import {
  MODE_META,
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

/**
 * 1:1 MonitorPanel.xaml (356.5 × 438px, padding 18px, radius 16px)
 * Rows: 38px header | 142px thermal | 142px usage (borderless chart!) | 78px 2-col metric capsule (NO top border!)
 */
function MonitorPanelV174({
  title,
  iconSrc,
  tempC,
  refTempC,
  usagePercent,
  usageHistory,
  seriesId,
  detail1Label,
  detail1Value,
  detail2Label,
  detail2Value,
}: {
  title: string;
  iconSrc: string;
  tempC: number | null;
  refTempC: number;
  usagePercent: number | null;
  usageHistory: Array<number | null>;
  seriesId: string;
  detail1Label: string;
  detail1Value: string;
  detail2Label: string;
  detail2Value: string;
}) {
  const dotPct = tempC != null ? Math.max(4, Math.min(96, ((tempC - 25) / 75) * 100)) : null;
  const wallPct = Math.max(10, Math.min(98, ((refTempC - 25) / 75) * 100));

  return (
    <div
      className="glass-card"
      style={{
        height: 438,
        padding: 18,
        borderRadius: 16,
        display: 'grid',
        gridTemplateRows: '38px 142px 142px 78px',
        alignItems: 'center',
      }}
    >
      {/* Row 0: 38px Header */}
      <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
        <div style={{ width: 32, height: 32, display: 'grid', placeItems: 'center' }}>
          <img src={iconSrc} alt="" width={22} height={22} style={{ display: 'block', objectFit: 'contain' }} />
        </div>
        <span style={{ fontSize: 20, fontWeight: 600, color: '#fff' }}>{title}</span>
      </div>

      {/* Row 1: 142px Thermal Field (112px value | 184px 14-stop rail) */}
      <div
        style={{
          width: 312,
          padding: '0 8px',
          margin: '0 auto',
          display: 'grid',
          gridTemplateColumns: '112px 184px',
          alignItems: 'center',
        }}
      >
        <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
          <span className="tabular" style={{ fontSize: 30, fontWeight: 600, color: '#fff', lineHeight: 1.05, whiteSpace: 'nowrap' }}>
            {tempC != null ? `${tempC.toFixed(0)} °C` : '-- °C'}
          </span>
          <span style={{ fontSize: 14, fontWeight: 600, color: 'rgba(255,255,255,0.72)' }}>
            {tempStatusLabel(tempC)}
          </span>
        </div>

        <div style={{ width: 184, display: 'flex', flexDirection: 'column', gap: 6 }}>
          <div style={{ position: 'relative', width: 184, height: 22, display: 'flex', alignItems: 'center' }}>
            <div className="thermal-spectrum-bar" style={{ height: 8, borderRadius: 4 }} />
            <span className="thermal-wall-tick" style={{ left: `${wallPct}%`, width: 4, top: 0, bottom: 0 }} />
            {dotPct != null && <span className="thermal-dot" style={{ left: `${dotPct}%` }} />}
          </div>
          <div style={{ position: 'relative', width: 184, height: 18, fontSize: 9, color: 'rgba(255,255,255,0.66)' }}>
            <span style={{ position: 'absolute', left: 19 }}>40°C</span>
            <span style={{ position: 'absolute', left: 76 }}>60°C</span>
            <span style={{ position: 'absolute', left: 143 }}>80°C</span>
          </div>
          <div className="tabular" style={{ textAlign: 'right', fontSize: 14, fontWeight: 600, color: 'rgba(255,255,255,0.72)' }}>
            参考 {refTempC}°C
          </div>
        </div>
      </div>

      {/* Row 2: 142px Usage Zone (最近 60 秒 + 24px ticks + 286×85px BORDERLESS curve) */}
      <div style={{ height: 118, display: 'flex', flexDirection: 'column', justifyContent: 'space-between' }}>
        <span style={{ fontSize: 12, color: 'rgba(255,255,255,0.66)', height: 24, lineHeight: '24px' }}>最近 60 秒</span>
        <HoverTelemetryChart
          height={85}
          showLegend={false}
          yTicks={['100', '50', '0']}
          overlayValue={usagePercent != null ? `${usagePercent.toFixed(0)} %` : '-- %'}
          series={[{ id: seriesId, label: '负载', values: usageHistory, color: 'var(--accent)', unit: '%', min: 0, max: 100 }]}
        />
      </div>

      {/* Row 3: 78px Metric Capsule (NO top border, ONLY vertical center divider!) */}
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', alignItems: 'center' }}>
        <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 3 }}>
          <span style={{ fontSize: 12, color: 'rgba(255,255,255,0.66)' }}>{detail1Label}</span>
          <span className="tabular" style={{ fontSize: 16, fontWeight: 600, color: '#fff' }}>{detail1Value}</span>
        </div>
        <div
          style={{
            display: 'flex',
            flexDirection: 'column',
            alignItems: 'center',
            gap: 3,
            borderLeft: '1px solid rgba(255,255,255,0.14)',
          }}
        >
          <span style={{ fontSize: 12, color: 'rgba(255,255,255,0.66)' }}>{detail2Label}</span>
          <span className="tabular" style={{ fontSize: 16, fontWeight: 600, color: '#fff' }}>{detail2Value}</span>
        </div>
      </div>
    </div>
  );
}

/**
 * 1:1 PrototypeWindow.xaml Home layout inside 1672×1045 stage:
 * - HomeHero (292, 158) 609×835
 * - HomeMonitorGrid (901, 88) 729×728
 * - HomeModeBar (901, 832) 729×168
 */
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
  const [lastCustomMode, setLastCustomMode] = useState<'custom1' | 'custom2' | 'custom3'>('custom1');

  useEffect(() => {
    if (isCustomActive) setLastCustomMode(activeMode);
  }, [activeMode, isCustomActive]);

  const effectiveCustomMode = isCustomActive ? activeMode : lastCustomMode;
  const customCellRgb = MODE_META[effectiveCustomMode].rgb;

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
    <>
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

      {/* HomeMonitorGrid (left=901, top=88, 729×728) */}
      <div
        style={{
          position: 'absolute',
          left: 901,
          top: 88,
          width: 729,
          height: 728,
          display: 'grid',
          gridTemplateRows: '438px 272px',
          rowGap: 16,
        }}
      >
        {/* Top Row: CPU & GPU MonitorPanel pair */}
        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', columnGap: 16 }}>
          <MonitorPanelV174
            title="处理器 CPU"
            iconSrc="./Icons/HomeMonitorCpuFilled.svg"
            tempC={telemetry.cpuTempC}
            refTempC={cpuRef}
            usagePercent={telemetry.cpuUsagePercent}
            usageHistory={cpuUsageHistory}
            seriesId="hm-cpu-u"
            detail1Label="频率（平滑）"
            detail1Value={telemetry.cpuFreqMhz != null ? `${(telemetry.cpuFreqMhz / 1000).toFixed(2)} GHz` : '--'}
            detail2Label="功耗"
            detail2Value={telemetry.cpuPackagePowerW != null ? `${telemetry.cpuPackagePowerW.toFixed(0)} W` : '--'}
          />
          <MonitorPanelV174
            title="显卡 GPU"
            iconSrc="./Icons/HomeMonitorGpuFilled.svg"
            tempC={telemetry.gpuTempC}
            refTempC={gpuRef}
            usagePercent={telemetry.gpuUsagePercent}
            usageHistory={gpuUsageHistory}
            seriesId="hm-gpu-u"
            detail1Label="显存"
            detail1Value={
              telemetry.gpuVramUsedMb != null && telemetry.gpuVramTotalMb != null
                ? `${(telemetry.gpuVramUsedMb / 1024).toFixed(1)} / ${(telemetry.gpuVramTotalMb / 1024).toFixed(1)} GB`
                : '-- / -- GB'
            }
            detail2Label="功耗"
            detail2Value={telemetry.gpuPowerW != null ? `${telemetry.gpuPowerW.toFixed(0)} W` : '--'}
          />
        </div>

        {/* Bottom Unified Card: Memory (0.8fr) | Storage (1.45fr) | Fan (1.05fr) */}
        <div
          className="glass-card"
          style={{
            height: 272,
            padding: 18,
            borderRadius: 16,
            display: 'grid',
            gridTemplateColumns: '0.8fr 1.45fr 1.05fr',
            columnGap: 18,
            alignItems: 'stretch',
          }}
        >
          {/* Memory */}
          <div style={{ display: 'grid', gridTemplateRows: '38px 1fr' }}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
              <img src="./Icons/HomeMonitorMemoryFilled.svg" alt="" width={22} height={22} style={{ display: 'block' }} />
              <span style={{ fontSize: 18, fontWeight: 600, color: '#fff' }}>内存</span>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 12 }}>
              <span className="tabular" style={{ fontSize: 21, fontWeight: 600, color: '#fff', whiteSpace: 'nowrap' }}>
                {memUsedGb != null && memTotalGb != null ? `${memUsedGb.toFixed(1)} / ${memTotalGb.toFixed(1)} GB` : '-- / -- GB'}
              </span>
              <div className="mem-eq-v1" style={{ width: 145, height: 62 }} aria-label="内存占用阶梯柱">
                {MEM_BAR_HEIGHTS.map((h, i) => (
                  <div key={i} className={`mem-cap-v1 ${i < memLit ? 'lit' : ''}`} style={{ width: 10, height: h }}>
                    <div className="mem-cap-fill" />
                  </div>
                ))}
              </div>
            </div>
          </div>

          {/* Storage */}
          <div
            style={{
              display: 'grid',
              gridTemplateRows: '38px 1fr 1fr',
              rowGap: 10,
              borderLeft: '1px solid rgba(255,255,255,0.14)',
              paddingLeft: 18,
            }}
          >
            <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
              <img src="./Icons/HomeMonitorStorageFilled.svg" alt="" width={22} height={22} style={{ display: 'block' }} />
              <span style={{ fontSize: 18, fontWeight: 600, color: '#fff' }}>存储</span>
            </div>

            <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 10 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 13 }}>
                <span style={{ color: 'rgba(255,255,255,0.84)' }}>C 盘</span>
                <strong className="tabular" style={{ fontWeight: 600, color: '#fff' }}>
                  {sysUsed != null && sysTotal != null ? `${sysUsed.toFixed(0)} / ${sysTotal.toFixed(0)} GB` : `${sysPct.toFixed(0)}%`}
                </strong>
              </div>
              <div className="storage-bar-track" style={{ height: 16, borderRadius: 5, border: '1px solid rgba(255,255,255,0.14)', background: 'rgba(255,255,255,0.09)' }}>
                <div className="storage-bar-fill" style={{ width: `${Math.min(100, sysPct)}%`, borderRadius: 4, background: 'linear-gradient(90deg, rgba(var(--accent-rgb), 0.55), var(--accent))' }} />
              </div>
              <span className="tabular" style={{ fontSize: 13, color: 'rgba(255,255,255,0.72)' }}>
                {sysRemain != null ? `剩余 ${sysRemain.toFixed(0)} GB` : '剩余 -- GB'}
              </span>
            </div>

            <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 10 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 13 }}>
                <span style={{ color: 'rgba(255,255,255,0.84)' }}>所有盘</span>
                <strong className="tabular" style={{ fontWeight: 600, color: '#fff' }}>
                  {allUsed != null && allTotal != null ? `${allUsed.toFixed(0)} / ${allTotal.toFixed(0)} GB` : `${allPct.toFixed(0)}%`}
                </strong>
              </div>
              <div className="storage-bar-track" style={{ height: 16, borderRadius: 5, border: '1px solid rgba(255,255,255,0.14)', background: 'rgba(255,255,255,0.09)' }}>
                <div className="storage-bar-fill" style={{ width: `${Math.min(100, allPct)}%`, borderRadius: 4, background: 'linear-gradient(90deg, rgba(var(--accent-rgb), 0.55), var(--accent))' }} />
              </div>
              <span className="tabular" style={{ fontSize: 13, color: 'rgba(255,255,255,0.72)' }}>
                {allRemain != null ? `剩余 ${allRemain.toFixed(0)} GB` : '剩余 -- GB'}
              </span>
            </div>
          </div>

          {/* Fans (borderless stacked 52px curves!) */}
          <div
            style={{
              display: 'grid',
              gridTemplateRows: '38px 1fr 1fr',
              borderLeft: '1px solid rgba(255,255,255,0.14)',
              paddingLeft: 18,
            }}
          >
            <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
              <img src="./Icons/HomeMonitorFanFilled.svg" alt="" width={22} height={22} style={{ display: 'block' }} />
              <span style={{ fontSize: 18, fontWeight: 600, color: '#fff' }}>风扇</span>
            </div>

            <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', padding: '6px 0 4px', height: 78, alignSelf: 'center' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 13 }}>
                <span style={{ color: 'rgba(255,255,255,0.84)' }}>CPU 风扇</span>
                <strong className="tabular" style={{ fontWeight: 600, color: '#fff' }}>
                  {telemetry.cpuFanRpm != null ? `${telemetry.cpuFanRpm} RPM` : '-- RPM'}
                </strong>
              </div>
              <div style={{ padding: '0 8px' }}>
                <HoverTelemetryChart
                  height={52}
                  showLegend={false}
                  series={[{ id: 'hf-cpu', label: 'CPU', values: cpuFanHistory, color: 'var(--accent)', unit: ' RPM', min: 0, max: 6000 }]}
                />
              </div>
            </div>

            <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', padding: '4px 0 0', height: 78, alignSelf: 'center' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 13 }}>
                <span style={{ color: 'rgba(255,255,255,0.84)' }}>GPU 风扇</span>
                <strong className="tabular" style={{ fontWeight: 600, color: '#fff' }}>
                  {telemetry.gpuFanRpm != null ? `${telemetry.gpuFanRpm} RPM` : '-- RPM'}
                </strong>
              </div>
              <div style={{ padding: '0 8px' }}>
                <HoverTelemetryChart
                  height={52}
                  showLegend={false}
                  series={[{ id: 'hf-gpu', label: 'GPU', values: gpuFanHistory, color: 'var(--accent)', unit: ' RPM', min: 0, max: 6000 }]}
                />
              </div>
            </div>
          </div>
        </div>
      </div>

      {/* HomeModeBar (left=901, top=832, 729×168, radius 20) — exact C++ 终版 layout & side-by-side expansion */}
      <div
        className="mode-bar-v1"
        style={{
          position: 'absolute',
          left: 901,
          top: 832,
          width: 729,
          height: 168,
          borderRadius: 20,
          '--active-col': activeMode === 'office' ? 0 : activeMode === 'gaming' ? 1 : activeMode === 'turbo' ? 2 : 3,
        } as React.CSSProperties}
        role="group"
        aria-label="性能模式切换栏"
      >
        <div className="mode-bar-sliding-plate" aria-hidden="true" />

        {/* Office */}
        <div className={`mode-cell-v1 ${activeMode === 'office' ? 'active' : ''}`} style={{ '--cell-rgb': '28, 147, 255' } as React.CSSProperties}>
          <button type="button" className="mode-cell-main-btn" onClick={() => onSelectMode('office')}>
            <span className="mode-icon-wrap">
              <span className="mode-silhouette-glow mode-glow-office" aria-hidden="true" />
              <span className="mode-icon-scale">
                <KineticIcon name="mode-office" size={36} active={activeMode === 'office'} brightDefault />
              </span>
            </span>
            <span style={{ fontSize: 18, fontWeight: 600 }}>办公</span>
            <span className="mode-cell-indicator" style={{ width: 46 }} />
          </button>
        </div>
        <div className="mode-bar-divider" style={{ margin: '18px 0' }} />

        {/* Gaming */}
        <div className={`mode-cell-v1 ${activeMode === 'gaming' ? 'active' : ''}`} style={{ '--cell-rgb': '255, 104, 20' } as React.CSSProperties}>
          <button type="button" className="mode-cell-main-btn" onClick={() => onSelectMode('gaming')}>
            <span className="mode-icon-wrap">
              <span className="mode-silhouette-glow mode-glow-gaming" aria-hidden="true" />
              <span className="mode-icon-scale">
                <KineticIcon name="mode-gaming" size={36} active={activeMode === 'gaming'} brightDefault />
              </span>
            </span>
            <span style={{ fontSize: 18, fontWeight: 600 }}>游戏</span>
            <span className="mode-cell-indicator" style={{ width: 46 }} />
          </button>
        </div>
        <div className="mode-bar-divider" style={{ margin: '18px 0' }} />

        {/* Turbo — exact HomeModeBar.xaml: side-by-side [⚡] 狂飙 header + bottom 2-col 静音狂飙 | 极限狂飙 */}
        <div className={`mode-cell-v1 turbo ${activeMode === 'turbo' ? 'active' : ''}`} style={{ '--cell-rgb': '255, 36, 79' } as React.CSSProperties}>
          <button
            type="button"
            className="mode-cell-hit"
            aria-label="狂飙模式"
            onClick={() => (activeMode === 'turbo' ? onSelectTurboTier('standard') : onSelectMode('turbo'))}
          />
          {activeMode === 'turbo' && (
            <button
              type="button"
              className="mode-turbo-header-hit"
              aria-label="默认狂飙"
              onClick={() => onSelectTurboTier('standard')}
            />
          )}
          <div className="mode-exp-icon-host" aria-hidden="true">
            <span className="mode-silhouette-glow mode-glow-turbo" />
            <span className="mode-icon-scale">
              <KineticIcon
                name={
                  activeMode === 'turbo'
                    ? turboTier === 'quiet'
                      ? 'mode-turbo-quiet'
                      : turboTier === 'extreme'
                      ? 'mode-turbo-extreme'
                      : 'mode-turbo'
                    : 'mode-turbo'
                }
                size={36}
                active={activeMode === 'turbo'}
                brightDefault
              />
            </span>
          </div>
          <div className="mode-exp-label-host" aria-hidden="true">
            <span style={{ fontSize: 18, fontWeight: 600, lineHeight: '22px' }}>狂飙</span>
            <span
              className={`mode-turbo-std-indicator ${activeMode === 'turbo' && turboTier === 'standard' ? 'active' : ''}`}
            />
          </div>
          <div className="mode-exp-options" style={{ '--sub-count': 2 } as React.CSSProperties}>
            {([['quiet', '静音狂飙'], ['extreme', '极限狂飙']] as const).map(([tid, lbl]) => (
              <button
                key={tid}
                type="button"
                className={`mode-exp-opt-btn ${activeMode === 'turbo' && turboTier === tid ? 'active' : ''}`}
                onClick={() => onSelectTurboTier(tid)}
              >
                <span>{lbl}</span>
                <span className="mode-exp-opt-bar" style={{ width: 32 }} />
              </button>
            ))}
          </div>
        </div>
        <div className="mode-bar-divider" style={{ margin: '18px 0' }} />

        {/* Custom — exact HomeModeBar.xaml: side-by-side [≡] 自定义 header + bottom 3-col 预设一 | 预设二 | 预设三 */}
        <div className={`mode-cell-v1 custom ${isCustomActive ? 'active' : ''}`} style={{ '--cell-rgb': customCellRgb } as React.CSSProperties}>
          <button
            type="button"
            className="mode-cell-hit"
            aria-label="自定义模式"
            onClick={() => onSelectMode(effectiveCustomMode)}
          />
          <div className="mode-exp-icon-host" aria-hidden="true">
            <span className="mode-silhouette-glow mode-glow-custom" />
            <span className="mode-icon-scale">
              <KineticIcon
                name={
                  isCustomActive
                    ? activeMode === 'custom2'
                      ? 'mode-custom2'
                      : activeMode === 'custom3'
                      ? 'mode-custom3'
                      : 'mode-custom1'
                    : 'mode-custom'
                }
                size={36}
                active={isCustomActive}
                brightDefault
              />
            </span>
          </div>
          <div className="mode-exp-label-host" aria-hidden="true">
            <span style={{ fontSize: 18, fontWeight: 600, lineHeight: '22px' }}>自定义</span>
          </div>
          <div className="mode-exp-options" style={{ '--sub-count': 3, left: 5, right: 5 } as React.CSSProperties}>
            {([['custom1', '预设一'], ['custom2', '预设二'], ['custom3', '预设三']] as const).map(([cid, lbl]) => (
              <button
                key={cid}
                type="button"
                className={`mode-exp-opt-btn ${activeMode === cid ? 'active' : ''}`}
                onClick={() => onSelectMode(cid)}
              >
                <span>{lbl}</span>
                <span className="mode-exp-opt-bar" style={{ width: 28 }} />
              </button>
            ))}
          </div>
        </div>
      </div>
    </>
  );
}
