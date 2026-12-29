import { useState } from 'react';
import {
  MODE_META,
  type ControlModeId,
  type CpuBoostPolicy,
  type CpuTuningPlan,
  type ModePreset,
} from '../types/contracts';

interface PerformancePageProps {
  activeMode: ControlModeId;
  activePreset: ModePreset;
  onApplyCpu: (plan: CpuTuningPlan) => void;
  onSavePreset: (next: ModePreset) => void;
}

export function PerformancePage({
  activeMode,
  activePreset,
  onApplyCpu,
  onSavePreset,
}: PerformancePageProps) {
  const [plan, setPlan] = useState<CpuTuningPlan>(activePreset.cpu);
  const [advOpen, setAdvOpen] = useState(false);

  const update = (patch: Partial<CpuTuningPlan>) => setPlan((prev) => ({ ...prev, ...patch }));

  const applyAll = () => {
    onApplyCpu(plan);
    onSavePreset({ ...activePreset, cpu: plan });
  };

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1 className="page-title">性能调校</h1>
          <p className="page-subtitle">当前绑定模式：{MODE_META[activeMode].label} · 默认即刻可用</p>
        </div>
        <div style={{ display: 'flex', gap: 8 }}>
          <button
            type="button"
            className="btn"
            onClick={() => setPlan(activePreset.cpu)}
          >
            恢复预设
          </button>
          <button type="button" className="btn primary" onClick={applyAll}>
            应用并保存到预设
          </button>
        </div>
      </div>

      {/* Basic CPU Limits */}
      <section className="glass-card">
        <div className="card-head">
          <h2 className="card-title">基础功耗与温度边界</h2>
          <span className="card-hint">MI/23 · Dragon Range</span>
        </div>

        <div className="param-row">
          <div className="param-label">
            <span className="param-name">持续功耗 (SPL)</span>
            <span className="param-desc">长时间满载封装功耗上限</span>
          </div>
          <input
            className="xis-slider"
            type="range"
            min={25}
            max={140}
            value={plan.splWatts}
            onChange={(e) => update({ splWatts: Number(e.target.value) })}
          />
          <div className="param-readout">{plan.splWatts} W</div>
        </div>

        <div className="param-row">
          <div className="param-label">
            <span className="param-name">短时功耗 (SPPT)</span>
            <span className="param-desc">瞬时睿频爆发功耗上限</span>
          </div>
          <input
            className="xis-slider"
            type="range"
            min={35}
            max={160}
            value={plan.spptWatts}
            onChange={(e) => update({ spptWatts: Number(e.target.value) })}
          />
          <div className="param-readout">{plan.spptWatts} W</div>
        </div>

        <div className="param-row">
          <div className="param-label">
            <span className="param-name">温度墙上限</span>
            <span className="param-desc">触发动态降频的封装温度</span>
          </div>
          <input
            className="xis-slider"
            type="range"
            min={70}
            max={98}
            value={plan.tempLimitC}
            onChange={(e) => update({ tempLimitC: Number(e.target.value) })}
          />
          <div className="param-readout">{plan.tempLimitC} °C</div>
        </div>

        <div className="setting-row" style={{ paddingTop: 14 }}>
          <div className="setting-row-copy">
            <span className="setting-row-title">CPU 睿频策略</span>
            <span className="setting-row-desc">控制高负载频率拉升激进程度</span>
          </div>
          <div className="seg-group" role="group" aria-label="CPU 睿频策略">
            {([
              ['disabled', '静音关闭'],
              ['efficient', '能效优先'],
              ['aggressive', '激进爆发'],
            ] as Array<[CpuBoostPolicy, string]>).map(([val, label]) => (
              <button
                key={val}
                type="button"
                className={`seg-btn ${plan.boostPolicy === val ? 'active' : ''}`}
                onClick={() => update({ boostPolicy: val })}
              >
                {label}
              </button>
            ))}
          </div>
        </div>
      </section>

      {/* Expandable Advanced Ryzen SMU Section (uniform glass material, zero left-side glare) */}
      <section className="glass-card">
        <button
          type="button"
          className="card-head"
          style={{ width: '100%', background: 'none', border: 'none', padding: 0, margin: advOpen ? '0 0 12px' : 0, cursor: 'pointer', textAlign: 'left' }}
          aria-expanded={advOpen}
          onClick={() => setAdvOpen((v) => !v)}
        >
          <div className="card-title-row">
            <h2 className="card-title">高级 CPU 调校</h2>
            <span className="card-hint">Ryzen SMU · PBO / 曲线优化 · 逐核心调节</span>
          </div>
          <span className="card-hint">{advOpen ? '收起 ▲' : '展开 ▼'}</span>
        </button>

        {advOpen && (
          <div>
            <div className="param-row">
              <div className="param-label">
                <span className="param-name">PBO Scalar 倍率</span>
                <span className="param-desc">提高持续睿频电压容忍度</span>
              </div>
              <input
                className="xis-slider"
                type="range"
                min={1}
                max={10}
                value={plan.pboScalar}
                onChange={(e) => update({ pboScalar: Number(e.target.value) })}
              />
              <div className="param-readout">{plan.pboScalar}×</div>
            </div>

            <div className="param-row">
              <div className="param-label">
                <span className="param-name">全核负压 (Curve Optimizer)</span>
                <span className="param-desc">安全区间 -50 ~ 0</span>
              </div>
              <input
                className="xis-slider"
                type="range"
                min={-35}
                max={0}
                value={plan.allCoreCurve}
                onChange={(e) => {
                  const v = Number(e.target.value);
                  update({ allCoreCurve: v, perCoreCurve: Array(8).fill(v) });
                }}
              />
              <div className="param-readout">{plan.allCoreCurve}</div>
            </div>

            <div className="grid-4" style={{ marginTop: 12 }}>
              {plan.perCoreCurve.map((val, idx) => (
                <div key={idx} className="metric-tile" style={{ padding: '10px 12px' }}>
                  <div className="metric-tile-top">
                    <span>核心 {idx}</span>
                    <strong>{val}</strong>
                  </div>
                  <input
                    className="xis-slider"
                    type="range"
                    min={-35}
                    max={0}
                    value={val}
                    onChange={(e) => {
                      const next = [...plan.perCoreCurve];
                      next[idx] = Number(e.target.value);
                      update({ perCoreCurve: next });
                    }}
                  />
                </div>
              ))}
            </div>
          </div>
        )}
      </section>
    </div>
  );
}
