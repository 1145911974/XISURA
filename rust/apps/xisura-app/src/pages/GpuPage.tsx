import { useState } from 'react';
import type { GpuTuningPlan, ModePreset, MuxMode, TelemetrySnapshot } from '../types/contracts';
import { KineticIcon } from '../components/KineticIcon';

interface GpuPageProps {
  telemetry: TelemetrySnapshot;
  activePreset: ModePreset;
  onApplyGpu: (plan: GpuTuningPlan) => void;
  onSavePreset: (next: ModePreset) => void;
}

export function GpuPage({ telemetry, activePreset, onApplyGpu, onSavePreset }: GpuPageProps) {
  const [plan, setPlan] = useState<GpuTuningPlan>(activePreset.gpu);
  const vramPct =
    telemetry.gpuVramUsedMb && telemetry.gpuVramTotalMb
      ? Math.round((telemetry.gpuVramUsedMb / telemetry.gpuVramTotalMb) * 100)
      : null;

  const update = (patch: Partial<GpuTuningPlan>) => setPlan((prev) => ({ ...prev, ...patch }));

  const applyAll = () => {
    onApplyGpu(plan);
    onSavePreset({ ...activePreset, gpu: plan });
  };

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1 className="page-title">显卡控制</h1>
          <p className="page-subtitle">输出模式切换 · 功耗释放与频率偏移（已移除冗余进程列表保持简洁）</p>
        </div>
        <button type="button" className="btn primary" onClick={applyAll}>
          应用显卡设置
        </button>
      </div>

      {/* Live RTX Metrics */}
      <section className="grid-4">
        <div className="metric-tile">
          <div className="metric-tile-top">
            <span>核心温度</span>
            <KineticIcon name="gpu-chip" size={18} active />
          </div>
          <div className="metric-value">
            {telemetry.gpuTempC?.toFixed(0) ?? '--'}
            <span className="metric-unit">°C</span>
          </div>
        </div>
        <div className="metric-tile">
          <div className="metric-tile-top">
            <span>实时功耗</span>
            <KineticIcon name="mode-turbo" size={18} active />
          </div>
          <div className="metric-value">
            {telemetry.gpuPowerW?.toFixed(1) ?? '--'}
            <span className="metric-unit">W</span>
          </div>
        </div>
        <div className="metric-tile">
          <div className="metric-tile-top">
            <span>核心频率</span>
            <KineticIcon name="performance" size={18} active />
          </div>
          <div className="metric-value">
            {telemetry.gpuCoreClockMhz ?? '--'}
            <span className="metric-unit">MHz</span>
          </div>
        </div>
        <div className="metric-tile">
          <div className="metric-tile-top">
            <span>显存占用</span>
            <KineticIcon name="ram-stick" size={18} active />
          </div>
          <div className="metric-value">
            {vramPct ?? '--'}
            <span className="metric-unit">%</span>
          </div>
          <div className="metric-sub">
            {telemetry.gpuVramUsedMb ?? '--'} / {telemetry.gpuVramTotalMb ?? '--'} MB
          </div>
        </div>
      </section>

      {/* MUX Switch */}
      <section className="glass-card">
        <div className="setting-row">
          <div className="setting-row-copy">
            <span className="setting-row-title">显卡输出模式 (MUX)</span>
            <span className="setting-row-desc">切换独显直连或混合输出后需重启生效</span>
          </div>
          <div className="seg-group" role="group" aria-label="显卡输出模式">
            {([
              ['hybrid', '混合输出'],
              ['discrete', '独显直连'],
              ['integrated', '集显省电'],
            ] as Array<[MuxMode, string]>).map(([m, label]) => (
              <button
                key={m}
                type="button"
                className={`seg-btn ${plan.muxMode === m ? 'active' : ''}`}
                onClick={() => update({ muxMode: m })}
              >
                {label}
              </button>
            ))}
          </div>
        </div>
      </section>

      {/* Tuning Controls */}
      <section className="glass-card">
        <div className="card-head">
          <h2 className="card-title">频率与功耗释放</h2>
          <span className="card-hint">支持安全回滚</span>
        </div>

        <div className="param-row">
          <div className="param-label">
            <span className="param-name">目标功耗墙</span>
            <span className="param-desc">动态分配范围 45–175 W</span>
          </div>
          <input
            className="xis-slider"
            type="range"
            min={45}
            max={175}
            value={plan.powerLimitW}
            onChange={(e) => update({ powerLimitW: Number(e.target.value) })}
          />
          <div className="param-readout">{plan.powerLimitW} W</div>
        </div>

        <div className="param-row">
          <div className="param-label">
            <span className="param-name">核心频率偏移</span>
            <span className="param-desc">轻度超频建议 +80 ~ +150 MHz</span>
          </div>
          <input
            className="xis-slider"
            type="range"
            min={-150}
            max={250}
            step={5}
            value={plan.coreOffsetMhz}
            onChange={(e) => update({ coreOffsetMhz: Number(e.target.value) })}
          />
          <div className="param-readout">
            {plan.coreOffsetMhz > 0 ? `+${plan.coreOffsetMhz}` : plan.coreOffsetMhz} MHz
          </div>
        </div>

        <div className="param-row">
          <div className="param-label">
            <span className="param-name">显存频率偏移</span>
            <span className="param-desc">高带宽渲染建议适度上调</span>
          </div>
          <input
            className="xis-slider"
            type="range"
            min={-200}
            max={600}
            step={10}
            value={plan.memOffsetMhz}
            onChange={(e) => update({ memOffsetMhz: Number(e.target.value) })}
          />
          <div className="param-readout">
            {plan.memOffsetMhz > 0 ? `+${plan.memOffsetMhz}` : plan.memOffsetMhz} MHz
          </div>
        </div>
      </section>
    </div>
  );
}
