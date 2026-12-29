import { useState } from 'react';
import { FanCurveEditor } from '../components/FanCurveEditor';
import { FanTurbine } from '../components/FanTurbine';
import { PagePresetToolbar } from '../components/PagePresetToolbar';
import { ParamHelpPopover } from '../components/ParamHelpPopover';
import { ProSlider } from '../components/ProSlider';
import type {
  ControlModeId,
  FanControlMode,
  FanCurvePoint,
  FanPlan,
  ModePreset,
  PresetCatalogState,
  TelemetrySnapshot,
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

const DEFAULT_CPU_CURVE: FanCurvePoint[] = [
  { tempC: 40, dutyPercent: 34 },
  { tempC: 55, dutyPercent: 48 },
  { tempC: 68, dutyPercent: 66 },
  { tempC: 78, dutyPercent: 84 },
  { tempC: 88, dutyPercent: 100 },
];

const DEFAULT_GPU_CURVE: FanCurvePoint[] = [
  { tempC: 42, dutyPercent: 30 },
  { tempC: 58, dutyPercent: 46 },
  { tempC: 70, dutyPercent: 64 },
  { tempC: 80, dutyPercent: 82 },
  { tempC: 88, dutyPercent: 100 },
];

/**
 * 1:1 FanWorkspaceV2.xaml + FanCurveWorkspaceV2.xaml (1380px, padding 30px 18px 28px, row-gap 16px):
 * - Header (126px) with PagePresetToolbar restored
 * - Row 1: Single full-width 风扇总览 card (2 centered turbines separated by 1px divider)
 * - Row 2: 1fr (full-width responsive FanCurveEditor + node editor footer) | 312px (tight balanced 控制策略)
 */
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
  const [plan, setPlan] = useState<FanPlan>(() => ({
    ...activePreset.fan,
    cpuCurve: activePreset.fan.cpuCurve?.length ? activePreset.fan.cpuCurve : DEFAULT_CPU_CURVE,
    gpuCurve: activePreset.fan.gpuCurve?.length ? activePreset.fan.gpuCurve : DEFAULT_GPU_CURVE,
  }));
  const [isDirty, setIsDirty] = useState(false);
  const [curveTarget, setCurveTarget] = useState<'cpu' | 'gpu'>('cpu');
  const [sharedCurve, setSharedCurve] = useState(false);
  const [selectedNode, setSelectedNode] = useState(1);
  const [autoMaxEnabled, setAutoMaxEnabled] = useState(false);
  const [autoMaxRpm, setAutoMaxRpm] = useState(5800);
  const [fixedRpm, setFixedRpm] = useState(3000);

  const activeCurve = curveTarget === 'cpu' ? plan.cpuCurve : plan.gpuCurve;
  const activeAccent = curveTarget === 'cpu' ? '#FF244F' : '#00D4FF';
  const activeTemp = curveTarget === 'cpu' ? telemetry.cpuTempC : telemetry.gpuTempC;
  const recCurve = curveTarget === 'cpu' ? DEFAULT_CPU_CURVE : DEFAULT_GPU_CURVE;

  const setActiveCurve = (next: FanCurvePoint[]) => {
    setPlan((p) =>
      sharedCurve
        ? { ...p, cpuCurve: next, gpuCurve: next }
        : curveTarget === 'cpu'
        ? { ...p, cpuCurve: next }
        : { ...p, gpuCurve: next },
    );
    setIsDirty(true);
  };

  const selPt = activeCurve[Math.min(selectedNode, activeCurve.length - 1)] ?? activeCurve[0];
  const peakPt = activeCurve[activeCurve.length - 1] ?? selPt;

  const handleAddNode = () => {
    if (activeCurve.length >= 7) return;
    const mid = Math.min(activeCurve.length - 2, Math.max(0, selectedNode));
    const a = activeCurve[mid];
    const b = activeCurve[mid + 1];
    if (!a || !b || b.tempC - a.tempC < 4) return;
    const added = {
      tempC: Math.round((a.tempC + b.tempC) / 2),
      dutyPercent: Math.round((a.dutyPercent + b.dutyPercent) / 2),
    };
    const next = [...activeCurve.slice(0, mid + 1), added, ...activeCurve.slice(mid + 1)];
    setActiveCurve(next);
    setSelectedNode(mid + 1);
  };

  const handleDeleteNode = () => {
    if (activeCurve.length <= 3) return;
    const next = activeCurve.filter((_, i) => i !== selectedNode);
    setActiveCurve(next);
    setSelectedNode(Math.max(0, selectedNode - 1));
  };

  const updateSelectedPoint = (patch: Partial<FanCurvePoint>) => {
    const idx = Math.min(selectedNode, activeCurve.length - 1);
    const prevT = idx > 0 ? activeCurve[idx - 1].tempC + 2 : 30;
    const nextT = idx < activeCurve.length - 1 ? activeCurve[idx + 1].tempC - 2 : 100;
    const updated = activeCurve.map((p, i) => {
      if (i !== idx) return p;
      const t = patch.tempC != null ? Math.max(prevT, Math.min(nextT, patch.tempC)) : p.tempC;
      const d = patch.dutyPercent != null ? Math.max(0, Math.min(100, patch.dutyPercent)) : p.dutyPercent;
      return { tempC: t, dutyPercent: d };
    });
    setActiveCurve(updated);
  };

  const autoMaxActive = plan.mode === 'auto' && autoMaxEnabled;

  return (
    <div style={{ width: '100%', padding: '22px 18px 20px', display: 'flex', flexDirection: 'column', gap: 14 }}>
      {/* Header (94px) */}
      <div style={{ height: 94, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 16 }}>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
          <h1 style={{ margin: 0, fontSize: 32, fontWeight: 600, color: '#F8FBFF' }}>风扇</h1>
          <p style={{ margin: 0, fontSize: 14, color: 'rgba(229,233,240,0.72)' }}>实时监测双风扇转速与温度，支持强冷切换与风扇策略调节</p>
        </div>

        <PagePresetToolbar
          activePreset={activePreset}
          presetCatalog={presetCatalog}
          subtitle="跟随模式切换"
          isDirty={isDirty}
          onApplyPreset={(p) => {
            onApplyPreset(p);
            setIsDirty(false);
          }}
          onSaveCurrent={() => {
            onApplyFan(plan);
            onSavePreset({ ...activePreset, fan: plan });
            setIsDirty(false);
          }}
          onRestoreRecommended={() => {
            setPlan((p) => ({ ...p, cpuCurve: DEFAULT_CPU_CURVE, gpuCurve: DEFAULT_GPU_CURVE }));
            setIsDirty(true);
          }}
        />
      </div>

      {/* Row 1: Single Full-Width 风扇总览 Card */}
      <div className="glass-card" style={{ padding: '14px 18px', borderRadius: 16, display: 'flex', flexDirection: 'column', gap: 6 }}>
        <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10 }}>
          <span style={{ fontSize: 22, fontWeight: 600, color: '#fff' }}>风扇总览</span>
          <ParamHelpPopover
            title="风扇总览"
            effect="展示 CPU 与 GPU 双风扇的实时转速与对应核心温度。"
            safeRange="常规转速 0–5800 RPM；强冷模式拉高至全速。"
            recommended="日常建议使用 EC 自动或温度曲线。"
            risk="长期固定低转速可能在高负载下引发降频。"
          />
          <span style={{ fontSize: 13.5, color: 'rgba(229,233,240,0.68)' }}>实时转速与温度</span>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1px 1fr', alignItems: 'center', padding: '0' }}>
          <FanTurbine label="CPU 风扇" rpm={telemetry.cpuFanRpm} tempC={telemetry.cpuTempC} roleColor="#FF244F" />
          <div style={{ width: 1, height: 136, background: 'rgba(255,255,255,0.14)' }} />
          <FanTurbine label="GPU 风扇" rpm={telemetry.gpuFanRpm} tempC={telemetry.gpuTempC} roleColor="#00D4FF" />
        </div>
      </div>

      {/* Row 2: 1fr (FanCurveWorkspaceV2) | 312px (控制策略) */}
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 312px', gap: 14, alignItems: 'stretch' }}>
        {/* Left: 温度响应曲线 (edge-to-edge responsive plot directly on card surface!) */}
        <div className="glass-card" style={{ padding: '15px 18px', borderRadius: 16, display: 'flex', flexDirection: 'column', gap: 10, minWidth: 0 }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 12 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10, minWidth: 0 }}>
              <span style={{ fontSize: 22, fontWeight: 600, color: '#fff', whiteSpace: 'nowrap' }}>温度响应曲线</span>
              <ParamHelpPopover
                title="温度响应曲线"
                effect="按核心温度线性插值目标风扇转速占比，兼顾静音与散热。"
                safeRange="3–7 个节点；温度范围 30–100°C 且保持单调递增。"
                recommended="推荐保留 88°C / 100% 满载保护点。"
                risk="高温区间转速过低会导致降频与机身积热。"
              />
              <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.64)', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                当前编辑：{activePreset.name}
              </span>
            </div>

            <div style={{ display: 'inline-flex', gap: 6, flexShrink: 0 }}>
              <button
                type="button"
                className="btn btn-sm"
                style={{
                  color: '#FF718C',
                  borderColor: curveTarget === 'cpu' ? '#FF244F' : 'rgba(255,255,255,0.16)',
                  background: curveTarget === 'cpu' ? 'linear-gradient(135deg, rgba(74,20,37,0.72), rgba(143,30,61,0.72))' : undefined,
                }}
                onClick={() => setCurveTarget('cpu')}
              >
                CPU
              </button>
              <button
                type="button"
                className="btn btn-sm"
                style={{
                  color: '#66E7FF',
                  borderColor: curveTarget === 'gpu' ? '#00D4FF' : 'rgba(255,255,255,0.16)',
                  background: curveTarget === 'gpu' ? 'linear-gradient(135deg, rgba(11,61,79,0.72), rgba(10,107,128,0.72))' : undefined,
                }}
                onClick={() => setCurveTarget('gpu')}
              >
                GPU
              </button>
            </div>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
            <div style={{ display: 'inline-flex', borderRadius: 8, overflow: 'hidden', border: '1px solid rgba(255,255,255,0.2)' }}>
              <button
                type="button"
                onClick={() => setSharedCurve(false)}
                style={{
                  width: 142,
                  height: 34,
                  border: 'none',
                  background: !sharedCurve ? 'rgba(var(--accent-rgb), 0.24)' : 'rgba(18,22,32,0.56)',
                  color: '#fff',
                  fontSize: 13.5,
                  fontWeight: 600,
                  cursor: 'pointer',
                  transition: 'background 0.18s ease',
                }}
              >
                独立双曲线
              </button>
              <button
                type="button"
                onClick={() => setSharedCurve(true)}
                style={{
                  width: 142,
                  height: 34,
                  border: 'none',
                  borderLeft: '1px solid rgba(255,255,255,0.16)',
                  background: sharedCurve ? 'rgba(var(--accent-rgb), 0.24)' : 'rgba(18,22,32,0.56)',
                  color: '#fff',
                  fontSize: 13.5,
                  fontWeight: 600,
                  cursor: 'pointer',
                  transition: 'background 0.18s ease',
                }}
              >
                双扇共用一条
              </button>
            </div>

            <button
              type="button"
              className="btn btn-sm"
              style={{ height: 34 }}
              onClick={() => setActiveCurve(recCurve)}
            >
              恢复推荐曲线
            </button>
          </div>

          <div style={{ display: 'flex', flexDirection: 'column', gap: 4, flex: 1, justifyContent: 'center' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11.5, color: 'rgba(229,233,240,0.68)' }}>
              <span>目标转速 (%)</span>
              <span>虚线：推荐曲线</span>
            </div>
            <FanCurveEditor
              points={activeCurve}
              recommendedPoints={recCurve}
              accentColor={activeAccent}
              liveTempC={activeTemp}
              selectedIdx={selectedNode}
              onSelectPoint={setSelectedNode}
              onChange={(next) => {
                setActiveCurve(next);
                setPlan((p) => ({ ...p, mode: 'curve' }));
              }}
            />
            <div style={{ textAlign: 'center', fontSize: 11.5, color: 'rgba(229,233,240,0.64)' }}>温度 (°C)</div>
          </div>

          {/* Bottom 1px Divider Node Editor Row */}
          <div style={{ borderTop: '1px solid rgba(255,255,255,0.14)', paddingTop: 12, display: 'grid', gridTemplateColumns: 'auto auto 1fr 114px 114px', gap: 10, alignItems: 'center' }}>
            <button type="button" className="btn btn-sm" onClick={handleAddNode} disabled={activeCurve.length >= 7}>
              ＋ 添加节点
            </button>
            <button type="button" className="btn btn-sm" onClick={handleDeleteNode} disabled={activeCurve.length <= 3}>
              删除节点
            </button>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 2, paddingLeft: 4 }}>
              <span className="tabular" style={{ fontSize: 12.5, fontWeight: 600 }}>
                节点 {Math.min(selectedNode, activeCurve.length - 1) + 1} · {selPt.tempC}°C / {selPt.dutyPercent}%
              </span>
              <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.6)' }}>空白处按下加点 · 拖动定位</span>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
              <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.72)' }}>温度 (°C)</span>
              <div className="stepper-box" style={{ width: 114, height: 34 }}>
                <button type="button" className="stepper-btn" onClick={() => updateSelectedPoint({ tempC: selPt.tempC - 1 })}>−</button>
                <span className="stepper-val">{selPt.tempC}</span>
                <button type="button" className="stepper-btn" onClick={() => updateSelectedPoint({ tempC: selPt.tempC + 1 })}>+</button>
              </div>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
              <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.72)' }}>目标转速 (%)</span>
              <div className="stepper-box" style={{ width: 114, height: 34 }}>
                <button type="button" className="stepper-btn" onClick={() => updateSelectedPoint({ dutyPercent: selPt.dutyPercent - 2 })}>−</button>
                <span className="stepper-val">{selPt.dutyPercent}</span>
                <button type="button" className="stepper-btn" onClick={() => updateSelectedPoint({ dutyPercent: selPt.dutyPercent + 2 })}>+</button>
              </div>
            </div>
          </div>
        </div>

        {/* Right: 312px 控制策略 — tight balanced flow matching FanWorkspaceV2.xaml (zero giant blank void!) */}
        <div className="glass-card" style={{ width: 312, padding: '15px 18px', borderRadius: 16, display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 8 }}>
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
            <span style={{ fontSize: 22, fontWeight: 600, color: '#fff' }}>控制策略</span>
            <ParamHelpPopover
              title="控制策略"
              effect="切换 EC 自动温控、固定转速或自定义温度曲线。"
              safeRange="固定转速与自动上限范围 1800–5800 RPM。"
              recommended="温度曲线可兼顾静音与满载降温。"
              risk="固定过低转速会导致高温降频。"
              align="right"
            />
          </div>

          {/* Radio 1: EC 自动 + always-visible ceiling slider & stepper */}
          <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
            <button
              type="button"
              className="fan-strategy-radio"
              onClick={() => {
                setPlan((p) => ({ ...p, mode: 'auto' as FanControlMode }));
                setIsDirty(true);
              }}
            >
              <span className={`xis-radio ${plan.mode === 'auto' ? 'checked' : ''}`}><span className="xis-radio-dot" /></span>
              EC 自动
            </button>
            <div style={{ paddingLeft: 28, opacity: plan.mode === 'auto' ? 1 : 0.44, transition: 'opacity 0.2s ease', display: 'flex', flexDirection: 'column', gap: 8 }}>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ fontSize: 12.5, color: 'rgba(229,233,240,0.76)' }}>最大目标转速</span>
                <button
                  type="button"
                  aria-label="限制 EC 自动目标转速"
                  aria-pressed={autoMaxEnabled}
                  className={`toggle ${autoMaxEnabled ? 'on' : ''}`}
                  onClick={() => {
                    setAutoMaxEnabled((v) => !v);
                    setPlan((p) => ({ ...p, mode: 'auto' }));
                    setIsDirty(true);
                  }}
                />
              </div>
              <div style={{ opacity: autoMaxActive ? 1 : 0.48, transition: 'opacity 0.2s ease' }}>
                <ProSlider
                  compact
                  label="目标上限"
                  value={autoMaxRpm}
                  min={1800}
                  max={5800}
                  step={100}
                  unit="RPM"
                  disabled={!autoMaxActive}
                  onChange={(v) => {
                    setAutoMaxRpm(v);
                    setIsDirty(true);
                  }}
                />
              </div>
            </div>
          </div>

          <div style={{ height: 1, background: 'rgba(255,255,255,0.1)' }} />

          {/* Radio 2: 固定转速 */}
          <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
            <button
              type="button"
              className="fan-strategy-radio"
              onClick={() => {
                setPlan((p) => ({ ...p, mode: 'fixed' as FanControlMode }));
                setIsDirty(true);
              }}
            >
              <span className={`xis-radio ${plan.mode === 'fixed' ? 'checked' : ''}`}><span className="xis-radio-dot" /></span>
              固定转速
            </button>
            <div style={{ paddingLeft: 28, opacity: plan.mode === 'fixed' ? 1 : 0.44, transition: 'opacity 0.2s ease' }}>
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
                  setIsDirty(true);
                }}
              />
            </div>
          </div>

          <div style={{ height: 1, background: 'rgba(255,255,255,0.1)' }} />

          {/* Radio 3: 温度曲线 */}
          <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
            <button
              type="button"
              className="fan-strategy-radio"
              onClick={() => {
                setPlan((p) => ({ ...p, mode: 'curve' as FanControlMode }));
                setIsDirty(true);
              }}
            >
              <span className={`xis-radio ${plan.mode === 'curve' ? 'checked' : ''}`}><span className="xis-radio-dot" /></span>
              温度曲线
            </button>
            <div style={{ paddingLeft: 28, display: 'flex', flexDirection: 'column', gap: 8 }}>
              <span className="tabular" style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.62)', lineHeight: 1.45 }}>
                {sharedCurve ? '双扇共用曲线' : '独立双曲线'} · {curveTarget.toUpperCase()} {activeCurve.length} 节点 · 最高 {peakPt.tempC}°C / {peakPt.dutyPercent}%
              </span>
              <button
                type="button"
                className="btn btn-accent btn-sm"
                style={{ alignSelf: 'flex-start', padding: '0 16px', height: 32 }}
                onClick={() => {
                  onApplyFan(plan);
                  setIsDirty(false);
                }}
              >
                应用曲线
              </button>
            </div>
          </div>

          <div style={{ height: 1, background: 'rgba(255,255,255,0.14)', marginTop: 2 }} />

          {/* 即时散热 — anchored cleanly right below divider */}
          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
              <span style={{ fontSize: 15, fontWeight: 600 }}>即时散热</span>
              <span style={{ fontSize: 11, color: strongCooling ? '#FF718C' : 'rgba(229,233,240,0.56)' }}>
                {strongCooling ? '全速运行中' : '按策略运行'}
              </span>
            </div>
            <button
              type="button"
              className={`btn ${strongCooling ? 'btn-accent' : ''}`}
              style={{
                width: '100%',
                height: 38,
                fontSize: 14,
                fontWeight: 600,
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
