import { useState } from 'react';
import { FanCurveEditor } from '../components/FanCurveEditor';
import { FanTurbine } from '../components/FanTurbine';
import { PagePresetToolbar } from '../components/PagePresetToolbar';
import { ProSlider } from '../components/ProSlider';
import {
  type ControlModeId,
  type FanControlMode,
  type FanCurvePoint,
  type FanPlan,
  type ModePreset,
  type PresetCatalogState,
  type TelemetrySnapshot,
} from '../types/contracts';

interface FanPageProps {
  activeMode: ControlModeId;
  activePreset: ModePreset;
  presetCatalog: PresetCatalogState;
  telemetry: TelemetrySnapshot;
  strongCooling: boolean;
  onToggleStrongCooling: (enabled: boolean) => void;
  onApplyFan: (plan: FanPlan) => void;
  onApplyPreset: (preset: ModePreset) => void;
  onSavePreset: (preset: ModePreset) => void;
}

const makePresetCurve = (bias: number): FanCurvePoint[] => [
  { tempC: 40, dutyPercent: Math.max(0, Math.min(100, 22 + bias)) },
  { tempC: 55, dutyPercent: Math.max(0, Math.min(100, 36 + bias)) },
  { tempC: 68, dutyPercent: Math.max(0, Math.min(100, 54 + bias)) },
  { tempC: 78, dutyPercent: Math.max(0, Math.min(100, 72 + bias)) },
  { tempC: 88, dutyPercent: Math.max(0, Math.min(100, 92 + bias)) },
];

export function FanPage({
  activePreset,
  presetCatalog,
  telemetry,
  strongCooling,
  onToggleStrongCooling,
  onApplyFan,
  onApplyPreset,
  onSavePreset,
}: FanPageProps) {
  const [plan, setPlan] = useState<FanPlan>(() => ({ ...activePreset.fan }));
  const [target, setTarget] = useState<'cpu' | 'gpu'>('cpu');
  const [autoMaxEnabled, setAutoMaxEnabled] = useState(false);
  const [autoMaxRpm, setAutoMaxRpm] = useState(4600);
  const [fixedRpm, setFixedRpm] = useState(3400);
  const [responseMode, setResponseMode] = useState<'smooth' | 'agile'>('smooth');

  const curve = target === 'cpu' ? plan.cpuCurve : plan.gpuCurve;
  const avgDuty = Math.round(curve.reduce((sum, p) => sum + p.dutyPercent, 0) / Math.max(1, curve.length));
  const setCurve = (next: FanCurvePoint[]) => {
    setPlan((p) => (target === 'cpu' ? { ...p, mode: 'curve', cpuCurve: next } : { ...p, mode: 'curve', gpuCurve: next }));
  };

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1 className="page-title">风扇曲线 · 散热控制</h1>
          <p className="page-subtitle">双涡轮转速仪表、实时曲线工作点与 EC 智能温控上限</p>
        </div>
        <PagePresetToolbar
          activePreset={activePreset}
          presetCatalog={presetCatalog}
          onApplyPreset={(p) => {
            setPlan({ ...p.fan });
            onApplyPreset(p);
          }}
          onSaveCurrent={() => onSavePreset({ ...activePreset, fan: { ...plan } })}
          onRestoreRecommended={() => setPlan({ ...activePreset.fan })}
        />
      </div>

      {/* Top Dual Turbine Deck */}
      <div className="glass-card fan-turbine-deck">
        <FanTurbine
          label="CPU 涡轮风扇"
          roleColor="#ff4d63"
          rpm={telemetry.cpuFanRpm}
          tempC={telemetry.cpuTempC}
          dutyHint={strongCooling ? 100 : undefined}
        />
        <div style={{ width: 1, height: 120, background: 'rgba(255,255,255,0.09)' }} />
        <FanTurbine
          label="GPU 涡轮风扇"
          roleColor="#22d3ee"
          rpm={telemetry.gpuFanRpm}
          tempC={telemetry.gpuTempC}
          dutyHint={strongCooling ? 100 : undefined}
        />
      </div>

      {/* Bottom 2-Column Workspace: Curve Editor (60%) + Strategy Panel (40%) */}
      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1.48fr) minmax(300px, 1fr)', gap: 14, alignItems: 'stretch' }}>
        <div className="glass-card" style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="card-head" style={{ marginBottom: 0 }}>
            <div className="card-title-row">
              <h2 className="card-title" style={{ fontSize: 15 }}>交互式温控曲线</h2>
              <div className="seg-group">
                <button type="button" className={`seg-btn ${target === 'cpu' ? 'active' : ''}`} onClick={() => setTarget('cpu')}>CPU 风扇</button>
                <button type="button" className={`seg-btn ${target === 'gpu' ? 'active' : ''}`} onClick={() => setTarget('gpu')}>GPU 风扇</button>
              </div>
            </div>

            <div style={{ display: 'flex', gap: 5 }}>
              {([['静音', -14], ['均衡', 0], ['狂暴', 14]] as const).map(([lbl, bias]) => (
                <button key={lbl} type="button" className="btn btn-sm" onClick={() => setCurve(makePresetCurve(bias))}>
                  {lbl}
                </button>
              ))}
            </div>
          </div>

          <div className="well" style={{ padding: '14px 10px 8px' }}>
            <FanCurveEditor
              points={curve}
              accentColor={target === 'cpu' ? '#ff4d63' : '#22d3ee'}
              liveTempC={target === 'cpu' ? telemetry.cpuTempC : telemetry.gpuTempC}
              onChange={setCurve}
            />
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
            <span className="card-hint">拖动任意节点调整温度/转速映射 · 绿点为实时工作点</span>
            <button type="button" className="btn btn-accent btn-sm" onClick={() => onApplyFan({ ...plan, mode: 'curve' })}>
              应用曲线
            </button>
          </div>
        </div>

        <div className="glass-card" style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 12 }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
            <div className="card-head" style={{ marginBottom: 0 }}>
              <h2 className="card-title" style={{ fontSize: 15 }}>调速策略</h2>
              <span className={`badge ${strongCooling ? 'danger' : 'accent'}`}>
                {strongCooling ? '强冷全速中' : plan.mode === 'auto' ? 'EC 自动' : plan.mode === 'fixed' ? '固定转速' : '自定义曲线'}
              </span>
            </div>

            <div className="seg-group" style={{ width: '100%', display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)' }}>
              {([['auto', 'EC 自动'], ['fixed', '固定转速'], ['curve', '温度曲线']] as Array<[FanControlMode, string]>).map(([id, lbl]) => (
                <button
                  key={id}
                  type="button"
                  className={`seg-btn ${plan.mode === id ? 'active' : ''}`}
                  onClick={() => setPlan((p) => ({ ...p, mode: id }))}
                >
                  {lbl}
                </button>
              ))}
            </div>

            {plan.mode === 'auto' && (
              <div className="well" style={{ padding: '10px 14px' }}>
                <div className="setting-row" style={{ padding: '4px 0', borderBottom: autoMaxEnabled ? '1px solid rgba(255,255,255,0.06)' : 'none' }}>
                  <div className="setting-row-copy">
                    <span className="setting-row-title">限制最大目标转速</span>
                    <span className="setting-row-desc">在安静办公时抑制风扇尖啸</span>
                  </div>
                  <button
                    type="button"
                    className={`toggle ${autoMaxEnabled ? 'on' : ''}`}
                    aria-pressed={autoMaxEnabled}
                    onClick={() => setAutoMaxEnabled((v) => !v)}
                  />
                </div>
                {autoMaxEnabled && (
                  <ProSlider
                    label="上限转速"
                    value={autoMaxRpm}
                    min={1800}
                    max={5800}
                    step={200}
                    unit="RPM"
                    recommended={4200}
                    onChange={setAutoMaxRpm}
                  />
                )}
              </div>
            )}

            {plan.mode === 'fixed' && (
              <div className="well" style={{ padding: '8px 14px' }}>
                <ProSlider
                  compact
                  label="目标固定转速"
                  description="双风扇同步锁定"
                  value={fixedRpm}
                  min={1800}
                  max={5800}
                  step={100}
                  unit="RPM"
                  recommended={3400}
                  onChange={(v) => {
                    setFixedRpm(v);
                    setPlan((p) => ({ ...p, fixedDutyPercent: Math.round(((v - 1800) / 4000) * 100) }));
                  }}
                />
              </div>
            )}

            {plan.mode === 'curve' && (
              <div className="well" style={{ padding: '11px 13px', display: 'flex', flexDirection: 'column', gap: 7 }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                  <span style={{ fontSize: 12, fontWeight: 600 }}>
                    当前编辑：{target === 'cpu' ? 'CPU 曲线节点' : 'GPU 曲线节点'}
                  </span>
                  <span className="card-hint">{curve.length} 个控制点</span>
                </div>
                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(5, 1fr)', gap: 5 }}>
                  {curve.map((pt, i) => (
                    <div
                      key={i}
                      style={{
                        padding: '6px 4px',
                        borderRadius: 7,
                        background: 'rgba(255,255,255,0.04)',
                        border: '1px solid rgba(255,255,255,0.08)',
                        textAlign: 'center',
                        fontVariantNumeric: 'tabular-nums',
                      }}
                    >
                      <div style={{ fontSize: 10, color: 'var(--text-muted)' }}>{pt.tempC}°C</div>
                      <div style={{ fontSize: 12, fontWeight: 650, color: target === 'cpu' ? '#ff4d63' : '#22d3ee' }}>{pt.dutyPercent}%</div>
                    </div>
                  ))}
                </div>
              </div>
            )}

            <div className="well" style={{ padding: '10px 13px', display: 'flex', flexDirection: 'column', gap: 9 }}>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ fontSize: 12, fontWeight: 600 }}>温控响应迟滞</span>
                <div className="seg-group" style={{ padding: 2 }}>
                  <button type="button" className={`seg-btn ${responseMode === 'smooth' ? 'active' : ''}`} style={{ height: 24, padding: '0 9px', fontSize: 11 }} onClick={() => setResponseMode('smooth')}>平滑静音</button>
                  <button type="button" className={`seg-btn ${responseMode === 'agile' ? 'active' : ''}`} style={{ height: 24, padding: '0 9px', fontSize: 11 }} onClick={() => setResponseMode('agile')}>灵敏控温</button>
                </div>
              </div>
              <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11, color: 'var(--text-secondary)' }}>
                  <span>风量 / 噪声平衡预估</span>
                  <strong className="tabular">{avgDuty}% · {avgDuty > 65 ? '强效散热' : avgDuty > 45 ? '均衡' : '安静'}</strong>
                </div>
                <div className="storage-bar-track" style={{ height: 7 }}>
                  <div className="storage-bar-fill" style={{ width: `${avgDuty}%`, background: 'linear-gradient(90deg, #34d399, #fbbf24 65%, #ff4d63)' }} />
                </div>
              </div>
            </div>

            <button type="button" className="btn btn-accent" style={{ width: '100%' }} onClick={() => onApplyFan(plan)}>
              应用当前调速策略
            </button>
          </div>

          {/* Full-width Strong Cooling Boost CTA */}
          <button
            type="button"
            className={`adaptive-cta ${strongCooling ? 'active' : ''}`}
            style={{
              borderColor: strongCooling ? 'rgba(248, 113, 113, 0.72)' : 'rgba(255,255,255,0.14)',
              background: strongCooling
                ? 'linear-gradient(125deg, rgba(239, 68, 68, 0.30) 0%, rgba(251, 146, 60, 0.22) 100%)'
                : undefined,
            }}
            onClick={() => onToggleStrongCooling(!strongCooling)}
          >
            <div style={{ textAlign: 'left' }}>
              <div style={{ fontSize: 13.5, fontWeight: 680, color: '#fff' }}>
                即时散热 · 强冷 {strongCooling ? '已开启' : '未开启'}
              </div>
              <div style={{ fontSize: 11, color: 'var(--text-secondary)' }}>
                {strongCooling ? '双风扇已拉升至最大散热转速' : '一键拉满双风扇，快速导出积热'}
              </div>
            </div>
            <span className={`badge ${strongCooling ? 'danger' : ''}`}>
              {strongCooling ? '关闭强冷' : '开启强冷'}
            </span>
          </button>
        </div>
      </div>
    </div>
  );
}
