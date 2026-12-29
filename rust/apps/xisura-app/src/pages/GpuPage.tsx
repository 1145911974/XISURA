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

  const vramUsedGb = telemetry.gpuVramUsedMb != null ? telemetry.gpuVramUsedMb / 1024 : null;
  const vramTotalGb = telemetry.gpuVramTotalMb != null ? telemetry.gpuVramTotalMb / 1024 : null;
  const vramPct = vramUsedGb != null && vramTotalGb ? (vramUsedGb / vramTotalGb) * 100 : 0;

  const usage = telemetry.gpuUsagePercent ?? 0;
  const r = 34;
  const c = 2 * Math.PI * r;

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1 className="page-title">显卡控制 · GPU</h1>
          <p className="page-subtitle">MUX 输出链路拓扑、实时功耗频率与 V/F 电压频率曲线工作室</p>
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

      {/* Top Row: MUX Route Topology + Sculptural GPU Overview Card */}
      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1.38fr) minmax(300px, 1fr)', gap: 14, alignItems: 'stretch' }}>
        <GpuRouteDiagram
          currentMode={activePreset.gpu.muxMode}
          configuredMode={plan.muxMode}
          onSelectMode={(muxMode) => setPlan((p) => ({ ...p, muxMode }))}
        />

        <div className="glass-card" style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 12 }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 12 }}>
              <img
                src="./Brand/GpuOverviewChip.png"
                alt=""
                width={52}
                height={52}
                style={{ borderRadius: 12, objectFit: 'contain', filter: 'drop-shadow(0 0 14px rgba(var(--gpu-rgb), 0.42))' }}
              />
              <div>
                <div style={{ fontSize: 15, fontWeight: 660 }}>
                  {(telemetry.gpuName || 'RTX 4070 Laptop GPU').replace('NVIDIA GeForce ', '')}
                </div>
                <div className="card-hint tabular" style={{ marginTop: 2 }}>
                  {telemetry.gpuPstate ? `P-State ${telemetry.gpuPstate}` : '实时遥测'} · {telemetry.gpuCoreClockMhz ?? '--'} MHz · {telemetry.gpuVoltageMv != null ? `${telemetry.gpuVoltageMv} mV` : '-- mV'}
                </div>
              </div>
            </div>
            <span className="badge ok">● LIVE</span>
          </div>

          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
            <span className="badge tabular">频率 {telemetry.gpuCoreClockMhz ?? '--'} MHz</span>
            <span className="badge tabular">电压 {telemetry.gpuVoltageMv ?? '--'} mV</span>
            <span className="badge">状态 {telemetry.gpuPstate || '--'}</span>
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: '98px 1fr', gap: 16, alignItems: 'center' }}>
            <div style={{ position: 'relative', width: 96, height: 96 }}>
              <svg viewBox="0 0 84 84" style={{ width: 96, height: 96, transform: 'rotate(-90deg)' }}>
                <circle cx="42" cy="42" r={r} fill="none" stroke="rgba(255,255,255,0.09)" strokeWidth="7" />
                <circle
                  cx="42"
                  cy="42"
                  r={r}
                  fill="none"
                  stroke="var(--gpu-accent)"
                  strokeWidth="7"
                  strokeLinecap="round"
                  strokeDasharray={c}
                  strokeDashoffset={c * (1 - Math.max(0, Math.min(100, usage)) / 100)}
                  style={{ filter: 'drop-shadow(0 0 8px rgba(var(--gpu-rgb), 0.6))', transition: 'stroke-dashoffset 0.35s ease' }}
                />
              </svg>
              <div style={{ position: 'absolute', inset: 0, display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', fontVariantNumeric: 'tabular-nums' }}>
                <strong style={{ fontSize: 19 }}>{usage.toFixed(0)}%</strong>
                <span style={{ fontSize: 10, color: 'var(--text-muted)' }}>利用率</span>
              </div>
            </div>

            <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8 }}>
                <div className="well" style={{ padding: '7px 10px' }}>
                  <div className="card-hint">核心温度</div>
                  <strong className="tabular" style={{ fontSize: 16 }}>{telemetry.gpuTempC != null ? `${telemetry.gpuTempC.toFixed(1)}°C` : '--'}</strong>
                </div>
                <div className="well" style={{ padding: '7px 10px' }}>
                  <div className="card-hint">实时功耗</div>
                  <strong className="tabular" style={{ fontSize: 16 }}>{telemetry.gpuPowerW != null ? `${telemetry.gpuPowerW.toFixed(1)} W` : '--'}</strong>
                </div>
              </div>
              <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10.5, color: 'var(--text-secondary)' }}>
                  <span>显存占用</span>
                  <span className="tabular">{vramUsedGb != null && vramTotalGb != null ? `${vramUsedGb.toFixed(1)} / ${vramTotalGb.toFixed(0)} GB` : '--'}</span>
                </div>
                <div className="storage-bar-track">
                  <div className="storage-bar-fill" style={{ width: `${vramPct}%`, background: 'linear-gradient(90deg, #22d3ee, #38a8ff)' }} />
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>

      {/* Middle Row: 60s Triple-Trace & Operating Point Charts + Precision Tuning (stretched evenly!) */}
      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1.32fr) minmax(320px, 1fr)', gap: 15, alignItems: 'stretch' }}>
        <div className="glass-card" style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 12 }}>
          <HoverTelemetryChart
            height={140}
            series={[
              { id: 'g-t', label: '温度', values: gpuTempHistory, color: '#22d3ee', unit: '°C', min: 30, max: 95 },
              { id: 'g-u', label: '利用率', values: gpuUsageHistory, color: '#34d399', unit: '%', min: 0, max: 100 },
              { id: 'g-p', label: '功耗', values: gpuPowerHistory, color: '#fbbf24', unit: 'W', min: 0, max: 160, dashed: true },
            ]}
          />
          <HoverTelemetryChart
            height={112}
            series={[
              { id: 'g-c', label: '核心频率', values: gpuClockHistory, color: '#a78bfa', unit: ' MHz', min: 200, max: 2800 },
            ]}
          />
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 8 }}>
            <div className="well" style={{ padding: '7px 10px' }}><div className="card-hint">核心电压</div><strong className="tabular">{telemetry.gpuVoltageMv ?? '--'} mV</strong></div>
            <div className="well" style={{ padding: '7px 10px' }}><div className="card-hint">核心频率</div><strong className="tabular">{telemetry.gpuCoreClockMhz ?? '--'} MHz</strong></div>
            <div className="well" style={{ padding: '7px 10px' }}><div className="card-hint">性能状态</div><strong>{telemetry.gpuPstate || '--'}</strong></div>
            <div className="well" style={{ padding: '7px 10px' }}><div className="card-hint">限制原因</div><strong style={{ color: 'var(--ok)' }}>无降频</strong></div>
          </div>
        </div>

        <div className="glass-card">
          <div className="card-head">
            <h2 className="card-title" style={{ fontSize: 15 }}>精细调频调压</h2>
            <button type="button" className="btn btn-accent btn-sm" onClick={() => onApplyGpu(plan)}>
              应用显卡设置
            </button>
          </div>

          <ProSlider
            compact
            label="动态功耗墙 (TGP)"
            description="决定独显持续满载功率上限"
            value={plan.powerLimitW}
            min={45}
            max={175}
            step={5}
            unit="W"
            recommended={120}
            onChange={(v) => setPlan((p) => ({ ...p, powerLimitW: v }))}
          />
          <ProSlider
            compact
            label="核心频率偏移"
            description="提升核心 Boost 曲线整体高度"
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
            label="显存频率偏移"
            description="提升 GDDR6 带宽，改善高分屏帧率"
            value={plan.memOffsetMhz}
            min={-500}
            max={1000}
            step={50}
            unit="MHz"
            recommended={0}
            formatValue={(v) => `${v >= 0 ? `+${v}` : v} MHz`}
            onChange={(v) => setPlan((p) => ({ ...p, memOffsetMhz: v }))}
          />
          <ProSlider
            compact
            label="核心频率上限"
            description="0 表示解除限频"
            value={plan.coreClockCapMhz ?? 0}
            min={0}
            max={2650}
            step={50}
            unit="MHz"
            recommended={0}
            formatValue={(v) => (v === 0 ? '不限频' : `${v} MHz`)}
            onChange={(v) => setPlan((p) => ({ ...p, coreClockCapMhz: v === 0 ? null : v }))}
          />
        </div>
      </div>

      {/* Bottom: Interactive GPU Voltage / Frequency Curve Studio (NO process list!) */}
      <GpuVfCurve />
    </div>
  );
}
