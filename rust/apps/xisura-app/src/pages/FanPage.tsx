import { useState } from 'react';
import { FanCurveEditor } from '../components/FanCurveEditor';
import { FanTurbine } from '../components/FanTurbine';
import { PagePresetToolbar } from '../components/PagePresetToolbar';
import { ParamHelpPopover } from '../components/ParamHelpPopover';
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
  const [autoMaxRpm, setAutoMaxRpm] = useState(5800);
  const [fixedRpm, setFixedRpm] = useState(3000);

  const curve = target === 'cpu' ? plan.cpuCurve : plan.gpuCurve;
  const setCurve = (next: FanCurvePoint[]) => {
    setPlan((p) => (target === 'cpu' ? { ...p, mode: 'curve', cpuCurve: next } : { ...p, mode: 'curve', gpuCurve: next }));
  };

  return (
    <div className="page-stack">
      {/* Header matching FanWorkspaceV2.xaml */}
      <div className="page-header" style={{ minHeight: 74, alignItems: 'center' }}>
        <div>
          <h1 className="page-title">风扇</h1>
          <p className="page-subtitle">实时监测双风扇转速与温度，支持强冷切换与风扇策略调节</p>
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

      {/* Row 1: Single Full-Width 风扇总览 Card */}
      <div className="glass-card" style={{ padding: '18px 20px', display: 'flex', flexDirection: 'column', gap: 10 }}>
        <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10 }}>
          <h2 style={{ margin: 0, fontSize: 21, fontWeight: 620 }}>风扇总览</h2>
          <ParamHelpPopover title="风扇总览" effect="显示 CPU 与 GPU 双涡轮风扇实时转速及对应温度。" safeRange="0 ~ 7000 RPM" recommended="日常安静 1800–3200 RPM" risk="强冷模式将风扇拉满至最大散热转速。" />
          <span className="card-hint">实时转速与温度</span>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1px 1fr', gap: 18, alignItems: 'center' }}>
          <FanTurbine label="CPU 风扇" roleColor="#ff244f" rpm={telemetry.cpuFanRpm} tempC={telemetry.cpuTempC} />
          <div style={{ width: 1, height: 146, background: 'rgba(255,255,255,0.1)' }} />
          <FanTurbine label="GPU 风扇" roleColor="#00d4ff" rpm={telemetry.gpuFanRpm} tempC={telemetry.gpuTempC} />
        </div>
      </div>

      {/* Row 2: Curve Workspace | 320px Control Strategy (1:1 FanWorkspaceV2.xaml) */}
      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1fr) 320px', gap: 16, alignItems: 'stretch' }}>
        <div className="glass-card" style={{ padding: '18px 20px', display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 14 }}>
          <div className="card-head" style={{ marginBottom: 0 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 12 }}>
              <h2 style={{ margin: 0, fontSize: 21, fontWeight: 620 }}>风扇曲线</h2>
              <div className="seg-group">
                <button type="button" className={`seg-btn ${target === 'cpu' ? 'active' : ''}`} onClick={() => setTarget('cpu')}>CPU</button>
                <button type="button" className={`seg-btn ${target === 'gpu' ? 'active' : ''}`} onClick={() => setTarget('gpu')}>GPU</button>
              </div>
            </div>
            <div style={{ display: 'flex', gap: 6 }}>
              {([['静音', -14], ['均衡', 0], ['狂暴', 14]] as const).map(([lbl, bias]) => (
                <button key={lbl} type="button" className="btn btn-sm" onClick={() => setCurve(makePresetCurve(bias))}>{lbl}</button>
              ))}
            </div>
          </div>

          <div className="well" style={{ padding: '16px 10px 8px' }}>
            <FanCurveEditor
              points={curve}
              accentColor={target === 'cpu' ? '#ff244f' : '#00d4ff'}
              liveTempC={target === 'cpu' ? telemetry.cpuTempC : telemetry.gpuTempC}
              onChange={setCurve}
            />
          </div>

          <span className="card-hint">拖动任意节点调整温度与转速占空比映射 · 绿点为当前实时工作点</span>
        </div>

        {/* Right 320px 控制策略 with Vertical Radio Stack matching FanWorkspaceV2.xaml */}
        <div className="glass-card" style={{ padding: '18px 20px', display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 14 }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
              <h2 style={{ margin: 0, fontSize: 21, fontWeight: 620 }}>控制策略</h2>
              <ParamHelpPopover title="控制策略" effect="选择 EC 自动温控、固定转速或自定义温度曲线。" safeRange="1800 ~ 5800 RPM" recommended="日常使用推荐 EC 自动或温度曲线" risk="极低固定转速在高负载下会导致温度快速升高。" />
            </div>

            {/* Radio 1: EC 自动 */}
            <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
              <button
                type="button"
                onClick={() => setPlan((p) => ({ ...p, mode: 'auto' as FanControlMode }))}
                style={{ display: 'inline-flex', alignItems: 'center', gap: 10, background: 'transparent', border: 'none', padding: 0, color: '#fff', fontSize: 15, fontWeight: 560, cursor: 'pointer' }}
              >
                <span className={`xis-radio ${plan.mode === 'auto' ? 'checked' : ''}`}><span className="xis-radio-dot" /></span>
                EC 自动
              </button>
              <div style={{ paddingLeft: 30, opacity: plan.mode === 'auto' ? 1 : 0.45, display: 'flex', flexDirection: 'column', gap: 6 }}>
                <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                  <span style={{ fontSize: 12.5, color: 'var(--text-secondary)' }}>最大目标转速</span>
                  <button type="button" className={`toggle ${autoMaxEnabled ? 'on' : ''}`} onClick={() => setAutoMaxEnabled((v) => !v)} />
                </div>
                {autoMaxEnabled && (
                  <ProSlider compact label="目标上限" value={autoMaxRpm} min={1800} max={5800} step={100} unit="RPM" onChange={setAutoMaxRpm} />
                )}
              </div>
            </div>

            {/* Radio 2: 固定转速 */}
            <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
              <button
                type="button"
                onClick={() => setPlan((p) => ({ ...p, mode: 'fixed' as FanControlMode }))}
                style={{ display: 'inline-flex', alignItems: 'center', gap: 10, background: 'transparent', border: 'none', padding: 0, color: '#fff', fontSize: 15, fontWeight: 560, cursor: 'pointer' }}
              >
                <span className={`xis-radio ${plan.mode === 'fixed' ? 'checked' : ''}`}><span className="xis-radio-dot" /></span>
                固定转速
              </button>
              <div style={{ paddingLeft: 30, opacity: plan.mode === 'fixed' ? 1 : 0.45 }}>
                <ProSlider
                  compact
                  label="目标转速"
                  value={fixedRpm}
                  min={1800}
                  max={5800}
                  step={100}
                  unit="RPM"
                  onChange={(v) => {
                    setFixedRpm(v);
                    setPlan((p) => ({ ...p, mode: 'fixed', fixedDutyPercent: Math.round(((v - 1800) / 4000) * 100) }));
                  }}
                />
              </div>
            </div>

            {/* Radio 3: 温度曲线 */}
            <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              <button
                type="button"
                onClick={() => setPlan((p) => ({ ...p, mode: 'curve' as FanControlMode }))}
                style={{ display: 'inline-flex', alignItems: 'center', gap: 10, background: 'transparent', border: 'none', padding: 0, color: '#fff', fontSize: 15, fontWeight: 560, cursor: 'pointer' }}
              >
                <span className={`xis-radio ${plan.mode === 'curve' ? 'checked' : ''}`}><span className="xis-radio-dot" /></span>
                温度曲线
              </button>
              <div style={{ paddingLeft: 30 }}>
                <button type="button" className="btn btn-accent btn-sm" onClick={() => onApplyFan(plan)}>
                  应用曲线
                </button>
              </div>
            </div>
          </div>

          {/* Divider + 即时散热 · 强冷 */}
          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
            <div style={{ height: 1, background: 'rgba(255,255,255,0.1)' }} />
            <span style={{ fontSize: 15, fontWeight: 620 }}>即时散热</span>
            <button
              type="button"
              className={`btn ${strongCooling ? 'btn-accent' : ''}`}
              style={{
                width: '100%',
                height: 40,
                fontSize: 14,
                fontWeight: 620,
                borderColor: strongCooling ? '#ff244f' : undefined,
                background: strongCooling ? 'rgba(255, 36, 79, 0.28)' : undefined,
              }}
              onClick={() => onToggleStrongCooling(!strongCooling)}
            >
              {strongCooling ? '强冷 · 已开启（点击关闭）' : '强冷'}
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
