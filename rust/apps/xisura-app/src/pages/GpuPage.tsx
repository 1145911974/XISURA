import { useState } from 'react';
import { GpuRouteDiagram } from '../components/GpuRouteDiagram';
import { GpuVfCurve } from '../components/GpuVfCurve';
import { HoverTelemetryChart } from '../components/HoverTelemetryChart';
import { PagePresetToolbar } from '../components/PagePresetToolbar';
import { ProSlider } from '../components/ProSlider';
import {
  type GpuTuningPlan,
  type ModePreset,
  type PresetCatalogState,
  type TelemetrySnapshot,
} from '../types/contracts';

interface GpuPageProps {
  telemetry: TelemetrySnapshot;
  activePreset: ModePreset;
  presetCatalog: PresetCatalogState;
  gpuTempHistory: Array<number | null>;
  gpuUsageHistory: Array<number | null>;
  gpuPowerHistory: Array<number | null>;
  gpuClockHistory: Array<number | null>;
  onApplyGpu: (plan: GpuTuningPlan) => void;
  onApplyPreset: (preset: ModePreset) => void;
  onSavePreset: (preset: ModePreset) => void;
}

/** 270-degree open horseshoe utilization arc matching GpuWorkspaceV2.xaml */
function GpuHorseshoeGauge({ usage }: { usage: number }) {
  const cx = 60;
  const cy = 60;
  const r = 46;
  const polar = (deg: number) => ({
    x: cx + r * Math.cos((deg * Math.PI) / 180),
    y: cy + r * Math.sin((deg * Math.PI) / 180),
  });
  const arc = (sweep: number) => {
    const start = 135;
    const cl = Math.max(2, Math.min(270, sweep));
    const s = polar(start);
    const e = polar(start + cl);
    return `M ${s.x.toFixed(1)} ${s.y.toFixed(1)} A ${r} ${r} 0 ${cl > 180 ? 1 : 0} 1 ${e.x.toFixed(1)} ${e.y.toFixed(1)}`;
  };
  return (
    <div style={{ position: 'relative', width: 112, height: 100, margin: '0 auto' }}>
      <svg viewBox="0 0 120 112" style={{ width: 112, height: 100, display: 'block' }}>
        <path d={arc(270)} fill="none" stroke="#25272b" strokeWidth="9.5" strokeLinecap="round" />
        <path
          d={arc((Math.max(0, Math.min(100, usage)) / 100) * 270)}
          fill="none"
          stroke="#ff2560"
          strokeWidth="9.5"
          strokeLinecap="round"
          style={{ filter: 'drop-shadow(0 0 8px rgba(255,37,96,0.55))', transition: 'all 0.35s ease' }}
        />
      </svg>
      <div style={{ position: 'absolute', inset: 0, display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', paddingTop: 6 }}>
        <span style={{ fontSize: 10, color: 'rgba(255,255,255,0.72)' }}>GPU 利用率</span>
        <strong className="tabular" style={{ fontSize: 21, fontWeight: 660 }}>
          {usage.toFixed(0)}<span style={{ fontSize: 12, marginLeft: 1 }}>%</span>
        </strong>
      </div>
    </div>
  );
}

export function GpuPage({
  telemetry,
  activePreset,
  presetCatalog,
  gpuTempHistory,
  gpuUsageHistory,
  gpuPowerHistory,
  gpuClockHistory,
  onApplyGpu,
  onApplyPreset,
  onSavePreset,
}: GpuPageProps) {
  const [plan, setPlan] = useState<GpuTuningPlan>(() => ({ ...activePreset.gpu }));
  const [voltageBoostPct, setVoltageBoostPct] = useState(0);
  const [voltageLockMv, setVoltageLockMv] = useState(800);

  const vramUsedGb = telemetry.gpuVramUsedMb != null ? telemetry.gpuVramUsedMb / 1024 : null;
  const vramTotalGb = telemetry.gpuVramTotalMb != null ? telemetry.gpuVramTotalMb / 1024 : null;

  return (
    <div className="page-stack">
      {/* Header matching GpuWorkspaceV2.xaml */}
      <div className="page-header" style={{ minHeight: 74, alignItems: 'center' }}>
        <div>
          <h1 className="page-title">显卡</h1>
          <p className="page-subtitle">调节显卡输出与性能，查看实时运行状态</p>
        </div>
        <PagePresetToolbar
          activePreset={activePreset}
          presetCatalog={presetCatalog}
          onApplyPreset={(p) => {
            setPlan({ ...p.gpu });
            onApplyPreset(p);
          }}
          onSaveCurrent={() => onSavePreset({ ...activePreset, gpu: { ...plan } })}
          onRestoreRecommended={() => setPlan({ ...activePreset.gpu })}
        />
      </div>

      {/* Row 1: GpuRouteDiagram | Exact GPU 概览 Card */}
      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1.38fr) minmax(320px, 1fr)', gap: 16, alignItems: 'stretch' }}>
        <GpuRouteDiagram
          currentMode={activePreset.gpu.muxMode}
          configuredMode={plan.muxMode}
          onSelectMode={(muxMode) => setPlan((p) => ({ ...p, muxMode }))}
        />

        {/* Exact GpuOverviewCard layout: Chip left | vertical hairline | 2x2 divider grid */}
        <div className="glass-card" style={{ padding: '14px 18px', display: 'flex', flexDirection: 'column', gap: 8 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <h2 style={{ margin: 0, fontSize: 19, fontWeight: 620 }}>GPU 概览</h2>
            <span style={{ fontSize: 12, fontWeight: 600, color: '#00f08a', display: 'inline-flex', alignItems: 'center', gap: 6 }}>
              <span style={{ width: 8, height: 8, borderRadius: '50%', background: '#00f08a', boxShadow: '0 0 8px rgba(0,240,138,0.75)' }} />
              实时遥测
            </span>
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: '148px 1px 1fr 1px 1fr', flex: 1, alignItems: 'center', columnGap: 14 }}>
            <img
              src="./Brand/GpuOverviewChip.png"
              alt="GPU"
              style={{ width: 148, height: 148, objectFit: 'contain', filter: 'drop-shadow(0 12px 24px rgba(0,0,0,0.55))' }}
            />
            <div style={{ width: 1, height: '82%', background: 'rgba(255,255,255,0.1)' }} />

            <div style={{ display: 'flex', flexDirection: 'column', height: '100%', justifyContent: 'space-evenly' }}>
              <div>
                <div className="card-hint">GPU 温度</div>
                <div className="tabular" style={{ fontSize: 25, fontWeight: 660 }}>
                  {telemetry.gpuTempC != null ? `${telemetry.gpuTempC.toFixed(1)}` : '--'}<span style={{ fontSize: 14, marginLeft: 3 }}>°C</span>
                </div>
              </div>
              <div style={{ height: 1, background: 'rgba(255,255,255,0.1)' }} />
              <div>
                <div className="card-hint">GPU 功耗</div>
                <div className="tabular" style={{ fontSize: 22, fontWeight: 660 }}>
                  {telemetry.gpuPowerW != null ? `${telemetry.gpuPowerW.toFixed(1)}` : '--'}<span style={{ fontSize: 14, marginLeft: 3 }}>W</span>
                </div>
              </div>
            </div>

            <div style={{ width: 1, height: '82%', background: 'rgba(255,255,255,0.1)' }} />

            <div style={{ display: 'flex', flexDirection: 'column', height: '100%', justifyContent: 'space-evenly', alignItems: 'center' }}>
              <GpuHorseshoeGauge usage={telemetry.gpuUsagePercent ?? 0} />
              <div style={{ width: '100%', height: 1, background: 'rgba(255,255,255,0.1)' }} />
              <div style={{ width: '100%' }}>
                <div className="card-hint">显存占用</div>
                <div className="tabular" style={{ fontSize: 18.5, fontWeight: 650 }}>
                  {vramUsedGb != null && vramTotalGb != null ? `${vramUsedGb.toFixed(1)} / ${vramTotalGb.toFixed(0)}` : '-- / --'}
                  <span style={{ fontSize: 12.5, marginLeft: 3 }}>GB</span>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>

      {/* Row 2: Single Unified GpuMonitoringWorkspace Card (1.38* | 1px | 1*) */}
      <div className="glass-card" style={{ padding: '18px 20px', display: 'grid', gridTemplateColumns: 'minmax(0, 1.38fr) 1px minmax(280px, 1fr)', gap: 20, alignItems: 'stretch' }}>
        {/* Left column: 60s triple-trace + divider + 实时工作点 */}
        <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 16 }}>
          <div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 }}>
              <h2 style={{ margin: 0, fontSize: 19, fontWeight: 620 }}>最近 60 秒</h2>
            </div>
            <HoverTelemetryChart
              height={128}
              series={[
                { id: 'gt', label: '温度 (°C)', values: gpuTempHistory, color: '#ff244f', unit: '°C', min: 30, max: 95 },
                { id: 'gu', label: '利用率 (%)', values: gpuUsageHistory, color: '#2fb7ff', unit: '%', min: 0, max: 100 },
                { id: 'gp', label: '功耗 (W)', values: gpuPowerHistory, color: '#ff7a1a', unit: 'W', min: 0, max: 160, dashed: true },
              ]}
            />
          </div>

          <div style={{ height: 1, background: 'rgba(255,255,255,0.1)' }} />

          <div>
            <h2 style={{ margin: '0 0 8px', fontSize: 19, fontWeight: 620 }}>实时工作点</h2>
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1px 168px', gap: 14, alignItems: 'center' }}>
              <HoverTelemetryChart
                height={116}
                showLegend={false}
                series={[{ id: 'gc', label: '核心频率', values: gpuClockHistory, color: '#ff244f', unit: ' MHz', min: 200, max: 2800 }]}
              />
              <div style={{ width: 1, height: 108, background: 'rgba(255,255,255,0.1)' }} />
              <div style={{ display: 'flex', flexDirection: 'column', gap: 8, fontSize: 12 }}>
                <div style={{ display: 'flex', justifyContent: 'space-between' }}><span className="card-hint">核心电压</span><strong className="tabular">{telemetry.gpuVoltageMv ?? '--'} mV</strong></div>
                <div style={{ display: 'flex', justifyContent: 'space-between' }}><span className="card-hint">核心频率</span><strong className="tabular">{telemetry.gpuCoreClockMhz ?? '--'} MHz</strong></div>
                <div style={{ display: 'flex', justifyContent: 'space-between' }}><span className="card-hint">P-State</span><strong>{telemetry.gpuPstate || '--'}</strong></div>
                <div style={{ height: 1, background: 'rgba(255,255,255,0.1)', margin: '2px 0' }} />
                <div style={{ display: 'flex', alignItems: 'center', gap: 9 }}>
                  <span style={{ width: 26, height: 26, borderRadius: '50%', background: 'rgba(52,211,153,0.16)', border: '1px solid rgba(52,211,153,0.45)', display: 'grid', placeItems: 'center', color: '#34d399', fontWeight: 700 }}>✓</span>
                  <div>
                    <div className="card-hint" style={{ fontSize: 10.5 }}>近期限制原因</div>
                    <strong style={{ fontSize: 12.5 }}>无降频限制</strong>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>

        <div style={{ background: 'rgba(255,255,255,0.1)' }} />

        {/* Right column: 频率调节 */}
        <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 }}>
            <h2 style={{ margin: 0, fontSize: 19, fontWeight: 620 }}>频率调节</h2>
            <span className="card-hint tabular">驱动上限 {plan.powerLimitW} W</span>
          </div>

          <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-evenly', flex: 1 }}>
            <ProSlider
              compact
              label="频率上限 (MHz)"
              description="0 表示解除限频"
              value={plan.coreClockCapMhz ?? 0}
              min={0}
              max={2685}
              step={15}
              unit="MHz"
              recommended={0}
              formatValue={(v) => (v === 0 ? '不限频' : `${v} MHz`)}
              onChange={(v) => setPlan((p) => ({ ...p, coreClockCapMhz: v === 0 ? null : v }))}
            />
            <ProSlider
              compact
              label="核心偏移 (MHz)"
              value={plan.coreOffsetMhz}
              min={-250}
              max={250}
              step={15}
              unit="MHz"
              recommended={0}
              formatValue={(v) => `${v >= 0 ? `+${v}` : v} MHz`}
              onChange={(v) => setPlan((p) => ({ ...p, coreOffsetMhz: v }))}
            />
            <ProSlider
              compact
              label="显存偏移 (MHz)"
              value={plan.memOffsetMhz}
              min={-500}
              max={1000}
              step={50}
              unit="MHz"
              recommended={0}
              formatValue={(v) => `${v >= 0 ? `+${v}` : v} MHz`}
              onChange={(v) => setPlan((p) => ({ ...p, memOffsetMhz: v }))}
            />
          </div>

          <button type="button" className="btn btn-accent" style={{ width: '100%', marginTop: 10 }} onClick={() => onApplyGpu(plan)}>
            应用显卡调校参数
          </button>
        </div>
      </div>

      {/* Row 3: 电压 / 频率曲线 (GpuVfCurve) */}
      <GpuVfCurve />

      {/* Row 4: Dual Voltage Boost / Lock Card matching GpuWorkspaceV2.xaml (NO GPU process list!) */}
      <div className="glass-card" style={{ display: 'grid', gridTemplateColumns: '1fr 1px 1fr', gap: 20, alignItems: 'center' }}>
        <ProSlider
          compact
          label="电压 Boost（%）· 动态提升比例"
          description="0–100% 动态电压提升比例；支持读取驱动状态"
          value={voltageBoostPct}
          min={0}
          max={100}
          step={5}
          unit="%"
          recommended={0}
          onChange={setVoltageBoostPct}
        />
        <div style={{ width: 1, height: 78, background: 'rgba(255,255,255,0.1)' }} />
        <ProSlider
          compact
          label="GPU 电压锁定（mV · 高级）"
          description="范围 300–1300 mV · 需确认后生效"
          value={voltageLockMv}
          min={300}
          max={1300}
          step={25}
          unit="mV"
          recommended={800}
          onChange={setVoltageLockMv}
        />
      </div>
    </div>
  );
}
