import { useState } from 'react';
import {
  MODE_META,
  type ControlModeId,
  type FanControlMode,
  type FanPlan,
  type ModePreset,
  type TelemetrySnapshot,
} from '../types/contracts';
import { FanCurveEditor } from '../components/FanCurveEditor';
import { KineticIcon } from '../components/KineticIcon';

interface FanPageProps {
  activeMode: ControlModeId;
  activePreset: ModePreset;
  telemetry: TelemetrySnapshot;
  strongCooling: boolean;
  onToggleStrongCooling: (enabled: boolean) => void;
  onApplyFan: (plan: FanPlan) => void;
}

export function FanPage({
  activeMode,
  activePreset,
  telemetry,
  strongCooling,
  onToggleStrongCooling,
  onApplyFan,
}: FanPageProps) {
  const [plan, setPlan] = useState<FanPlan>(activePreset.fan);
  const [curveTarget, setCurveTarget] = useState<'cpu' | 'gpu'>('cpu');

  const activePoints = curveTarget === 'cpu' ? plan.cpuCurve : plan.gpuCurve;

  const setFanMode = (mode: FanControlMode) => {
    const next = { ...plan, mode };
    setPlan(next);
    if (mode === 'strongCooling') onToggleStrongCooling(true);
    else if (strongCooling) onToggleStrongCooling(false);
    onApplyFan(next);
  };

  const resetCurve = () => {
    const base = [
      { tempC: 40, dutyPercent: 22 },
      { tempC: 55, dutyPercent: 36 },
      { tempC: 68, dutyPercent: 54 },
      { tempC: 78, dutyPercent: 72 },
      { tempC: 88, dutyPercent: 92 },
    ];
    setPlan((prev) => ({
      ...prev,
      cpuCurve: curveTarget === 'cpu' ? base : prev.cpuCurve,
      gpuCurve: curveTarget === 'gpu' ? base : prev.gpuCurve,
    }));
  };

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1 className="page-title">风扇曲线</h1>
          <p className="page-subtitle">双风扇独立温控 · 支持强冷散热全速切换与曲线拖拽</p>
        </div>
        <button
          type="button"
          className={`btn ${strongCooling ? 'danger' : 'primary'}`}
          onClick={() => onToggleStrongCooling(!strongCooling)}
        >
          <KineticIcon name="strong-cooling" size={16} active={strongCooling} />
          {strongCooling ? '关闭强冷散热' : '开启强冷散热'}
        </button>
      </div>

      {/* Dual Fan RPM Tiles (no perpetual spinning animation) */}
      <section className="grid-2">
        <div className="metric-tile" style={{ padding: '16px 20px' }}>
          <div className="metric-tile-top">
            <span>CPU 风扇转速</span>
            <KineticIcon name="fan-blade" size={20} active={strongCooling} />
          </div>
          <div className="metric-value">
            {telemetry.cpuFanRpm ?? '--'}
            <span className="metric-unit">RPM</span>
          </div>
          <div className="metric-sub">核心温度：{telemetry.cpuTempC?.toFixed(1) ?? '--'} °C</div>
        </div>
        <div className="metric-tile" style={{ padding: '16px 20px' }}>
          <div className="metric-tile-top">
            <span>GPU 风扇转速</span>
            <KineticIcon name="fan-blade" size={20} active={strongCooling} />
          </div>
          <div className="metric-value">
            {telemetry.gpuFanRpm ?? '--'}
            <span className="metric-unit">RPM</span>
          </div>
          <div className="metric-sub">核心温度：{telemetry.gpuTempC?.toFixed(1) ?? '--'} °C</div>
        </div>
      </section>

      {/* Mode Selector + Interactive Curve Editor */}
      <section className="glass-card">
        <div className="card-head">
          <div className="seg-group" role="group" aria-label="风扇控制模式">
            {([
              ['auto', '智能温控'],
              ['curve', '自定义曲线'],
              ['fixed', '固定转速'],
              ['strongCooling', '强冷全速'],
            ] as Array<[FanControlMode, string]>).map(([m, label]) => (
              <button
                key={m}
                type="button"
                className={`seg-btn ${(strongCooling ? 'strongCooling' : plan.mode) === m ? 'active' : ''}`}
                onClick={() => setFanMode(m)}
              >
                {label}
              </button>
            ))}
          </div>

          <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
            <div className="seg-group">
              <button type="button" className={`seg-btn ${curveTarget === 'cpu' ? 'active' : ''}`} onClick={() => setCurveTarget('cpu')}>
                CPU
              </button>
              <button type="button" className={`seg-btn ${curveTarget === 'gpu' ? 'active' : ''}`} onClick={() => setCurveTarget('gpu')}>
                GPU
              </button>
            </div>
            <button type="button" className="btn" onClick={resetCurve}>
              恢复推荐曲线
            </button>
            <button type="button" className="btn primary" onClick={() => onApplyFan(plan)}>
              应用风扇方案
            </button>
          </div>
        </div>

        {plan.mode === 'fixed' && !strongCooling && (
          <div className="param-row" style={{ marginBottom: 8 }}>
            <div className="param-label">
              <span className="param-name">固定占空比</span>
              <span className="param-desc">高温保护会自动接管</span>
            </div>
            <input
              className="xis-slider"
              type="range"
              min={25}
              max={100}
              value={plan.fixedDutyPercent}
              onChange={(e) => setPlan((p) => ({ ...p, fixedDutyPercent: Number(e.target.value) }))}
            />
            <div className="param-readout">{plan.fixedDutyPercent}%</div>
          </div>
        )}

        <FanCurveEditor
          points={activePoints}
          accentColor={curveTarget === 'cpu' ? MODE_META[activeMode].accent : '#34d399'}
          onChange={(next) =>
            setPlan((prev) => ({
              ...prev,
              mode: 'curve',
              cpuCurve: curveTarget === 'cpu' ? next : prev.cpuCurve,
              gpuCurve: curveTarget === 'gpu' ? next : prev.gpuCurve,
            }))
          }
        />
      </section>
    </div>
  );
}
