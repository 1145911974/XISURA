import { useState } from 'react';
import { CpuBoundaryGauge } from '../components/CpuBoundaryGauge';
import { HoverTelemetryChart } from '../components/HoverTelemetryChart';
import { PagePresetToolbar } from '../components/PagePresetToolbar';
import { ParamHelpPopover } from '../components/ParamHelpPopover';
import { ProSlider } from '../components/ProSlider';
import {
  type ControlModeId,
  type CpuBoostPolicy,
  type CpuTuningPlan,
  type ModePreset,
  type PresetCatalogState,
  type TelemetrySnapshot,
} from '../types/contracts';

interface PerformancePageProps {
  activeMode: ControlModeId;
  activePreset: ModePreset;
  presetCatalog: PresetCatalogState;
  telemetry: TelemetrySnapshot;
  cpuTempHistory: Array<number | null>;
  cpuUsageHistory: Array<number | null>;
  initialAdvancedOpen?: boolean;
  onApplyCpu: (plan: CpuTuningPlan) => void;
  onApplyPreset: (preset: ModePreset) => void;
  onSavePreset: (preset: ModePreset) => void;
}

function PerfRowIcon({ src }: { src: string }) {
  return (
    <div style={{ width: 34, height: 34, display: 'grid', placeItems: 'center', flexShrink: 0 }}>
      <img src={src} alt="" width={30} height={30} style={{ display: 'block', objectFit: 'contain' }} />
    </div>
  );
}

export function PerformancePage({
  activePreset,
  presetCatalog,
  telemetry,
  cpuTempHistory,
  cpuUsageHistory,
  initialAdvancedOpen = false,
  onApplyCpu,
  onApplyPreset,
  onSavePreset,
}: PerformancePageProps) {
  const [plan, setPlan] = useState<CpuTuningPlan>(() => ({ ...activePreset.cpu }));
  const [coMode, setCoMode] = useState<'bios' | 'all' | 'per'>(activePreset.cpu.allCoreCurve === 0 ? 'bios' : 'all');
  const [freqScope, setFreqScope] = useState<'ac' | 'dc'>('ac');
  const [freqCapGhz, setFreqCapGhz] = useState<number>(0);
  const [powerPlan, setPowerPlan] = useState<string>('balanced');
  const [advancedOpen, setAdvancedOpen] = useState<boolean>(initialAdvancedOpen);

  const [tdcA, setTdcA] = useState(95);
  const [edcA, setEdcA] = useState(140);
  const [stapmW, setStapmW] = useState(plan.splWatts);
  const [fastPptW, setFastPptW] = useState(plan.spptWatts);
  const [vrmA, setVrmA] = useState(90);
  const [coreParkAc, setCoreParkAc] = useState(100);
  const [coreParkDc, setCoreParkDc] = useState(25);
  const [bootThreads, setBootThreads] = useState(telemetry.cpuLogicalCores ?? 16);

  return (
    <div className="page-stack">
      {/* Header matching PerformanceWorkspaceV2.xaml */}
      <div className="page-header" style={{ minHeight: 74, alignItems: 'center' }}>
        <div>
          <h1 className="page-title">性能控制</h1>
          <p className="page-subtitle">精确调校 CPU 性能、平衡性能、温度与功耗</p>
        </div>
        <PagePresetToolbar
          activePreset={activePreset}
          presetCatalog={presetCatalog}
          onApplyPreset={(p) => {
            setPlan({ ...p.cpu });
            onApplyPreset(p);
          }}
          onSaveCurrent={() => onSavePreset({ ...activePreset, cpu: { ...plan } })}
          onRestoreRecommended={() => setPlan({ ...activePreset.cpu })}
        />
      </div>

      {/* Main 1.53* | 1* Grid matching PerformanceWorkspaceV2.xaml */}
      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1.53fr) minmax(320px, 1fr)', gap: 16, alignItems: 'stretch' }}>
        {/* Left: 基础调校 Card with 5 Authentic Linear Icons */}
        <div className="glass-card" style={{ padding: '18px 20px', display: 'flex', flexDirection: 'column' }}>
          <div className="card-head" style={{ marginBottom: 8 }}>
            <h2 style={{ margin: 0, fontSize: 22, fontWeight: 620 }}>基础调校</h2>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 18, fontSize: 12, color: 'rgba(226,232,244,0.74)' }}>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 7 }}>
                <span style={{ width: 9, height: 9, borderRadius: '50%', background: 'var(--accent)' }} />
                当前值
              </span>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 7 }}>
                <span style={{ width: 9, height: 9, borderRadius: '50%', background: '#ffffff' }} />
                推荐值
              </span>
              <button type="button" className="btn btn-accent btn-sm" onClick={() => onApplyCpu(plan)}>
                应用参数
              </button>
            </div>
          </div>

          {/* Row 1: 曲线优化 */}
          <div style={{ display: 'grid', gridTemplateColumns: '38px 1fr', gap: 12, alignItems: 'center', borderTop: '1px solid rgba(255,255,255,0.08)', padding: '12px 0' }}>
            <PerfRowIcon src="./Icons/PerfCurveOptimizer.svg" />
            <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
                <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                  <span style={{ fontSize: 15, fontWeight: 600 }}>曲线优化</span>
                  <ParamHelpPopover
                    title="曲线优化 (Curve Optimizer)"
                    effect="全核负偏移降低同频率下的请求电压，减少功耗与温度。"
                    safeRange="-50 ~ 0 步"
                    recommended="沿用 BIOS 或全核 -10 ~ -15 步"
                    risk="负偏移过大可能导致不稳定，可切回「沿用 BIOS」。"
                  />
                  <span className="card-hint">{coMode === 'bios' ? '沿用 BIOS' : coMode === 'all' ? '全核统一' : '逐核设置'}</span>
                </div>
                <select
                  className="xis-select"
                  value={coMode}
                  style={{ minWidth: 118, height: 32 }}
                  onChange={(e) => {
                    const next = e.target.value as 'bios' | 'all' | 'per';
                    setCoMode(next);
                    if (next === 'bios') setPlan((p) => ({ ...p, allCoreCurve: 0 }));
                  }}
                >
                  <option value="bios">沿用 BIOS</option>
                  <option value="all">全核统一</option>
                  <option value="per">逐核设置</option>
                </select>
              </div>
              {coMode === 'all' && (
                <ProSlider compact label="全核偏移" value={plan.allCoreCurve} min={-50} max={0} step={1} unit="步" recommended={-12} onChange={(v) => setPlan((p) => ({ ...p, allCoreCurve: v, perCoreCurve: Array(8).fill(v) }))} />
              )}
              {coMode === 'per' && (
                <div className="well" style={{ padding: 10, display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 8 }}>
                  {plan.perCoreCurve.map((val, idx) => (
                    <div key={idx} style={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10.5 }}>
                        <span>核心 {idx}</span><strong className="tabular">{val}</strong>
                      </div>
                      <input type="range" className="pro-range" min={-50} max={0} value={val} onChange={(e) => {
                        const v = Number(e.target.value);
                        setPlan((p) => ({ ...p, perCoreCurve: p.perCoreCurve.map((x, i) => (i === idx ? v : x)) }));
                      }} />
                    </div>
                  ))}
                </div>
              )}
            </div>
          </div>

          {/* Row 2: 频率上限 */}
          <div style={{ display: 'grid', gridTemplateColumns: '38px 1fr', gap: 12, alignItems: 'center', borderTop: '1px solid rgba(255,255,255,0.08)', padding: '12px 0' }}>
            <PerfRowIcon src="./Icons/PerfFrequencyLimit.svg" />
            <div>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 6 }}>
                <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                  <span style={{ fontSize: 15, fontWeight: 600 }}>频率上限</span>
                  <span className="card-hint">最高频率 · 0 表示不限制</span>
                </div>
                <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                  <div className="seg-group" style={{ padding: 2 }}>
                    <button type="button" className={`seg-btn ${freqScope === 'ac' ? 'active' : ''}`} style={{ height: 24, padding: '0 10px' }} onClick={() => setFreqScope('ac')}>AC</button>
                    <button type="button" className={`seg-btn ${freqScope === 'dc' ? 'active' : ''}`} style={{ height: 24, padding: '0 10px' }} onClick={() => setFreqScope('dc')}>DC</button>
                  </div>
                  <div className="stepper-box" style={{ width: 112, height: 30 }}>
                    <button type="button" className="stepper-btn" onClick={() => setFreqCapGhz((v) => Math.max(0, Math.round((v - 0.1) * 10) / 10))}>−</button>
                    <span className="stepper-val">{freqCapGhz === 0 ? '不限制' : `${freqCapGhz.toFixed(1)} GHz`}</span>
                    <button type="button" className="stepper-btn" onClick={() => setFreqCapGhz((v) => Math.min(5.4, Math.round((v + 0.1) * 10) / 10))}>+</button>
                  </div>
                </div>
              </div>
              <input type="range" className="pro-range" min={0} max={5.4} step={0.1} value={freqCapGhz} onChange={(e) => setFreqCapGhz(Number(e.target.value))} />
            </div>
          </div>

          {/* Row 3: 温度墙 */}
          <div style={{ display: 'grid', gridTemplateColumns: '38px 1fr', gap: 12, alignItems: 'center', borderTop: '1px solid rgba(255,255,255,0.08)', padding: '6px 0' }}>
            <PerfRowIcon src="./Icons/PerfTemperatureWall.svg" />
            <ProSlider compact label="温度墙" description="CPU 最高温度限制" value={plan.tempLimitC} min={45} max={100} step={1} unit="°C" recommended={92} onChange={(v) => setPlan((p) => ({ ...p, tempLimitC: v }))} />
          </div>

          {/* Row 4: 持续功耗 SPL */}
          <div style={{ display: 'grid', gridTemplateColumns: '38px 1fr', gap: 12, alignItems: 'center', borderTop: '1px solid rgba(255,255,255,0.08)', padding: '6px 0' }}>
            <PerfRowIcon src="./Icons/PerfSustainedPower.svg" />
            <ProSlider compact label="持续功耗" description="长时间稳定运行功耗 · SPL" value={plan.splWatts} min={45} max={120} step={5} unit="W" recommended={85} onChange={(v) => setPlan((p) => ({ ...p, splWatts: v }))} />
          </div>

          {/* Row 5: 短时功耗 SPPT */}
          <div style={{ display: 'grid', gridTemplateColumns: '38px 1fr', gap: 12, alignItems: 'center', borderTop: '1px solid rgba(255,255,255,0.08)', padding: '6px 0 0' }}>
            <PerfRowIcon src="./Icons/PerfBurstPower.svg" />
            <ProSlider compact label="短时功耗" description="短时加速最大功耗 · SPPT" value={plan.spptWatts} min={45} max={140} step={5} unit="W" recommended={105} onChange={(v) => setPlan((p) => ({ ...p, spptWatts: v }))} />
          </div>
        </div>

        {/* Right: CPU 运行边界 Card */}
        <div className="glass-card" style={{ padding: '18px 20px', display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 10 }}>
          <div className="card-head" style={{ marginBottom: 0 }}>
            <h2 style={{ margin: 0, fontSize: 22, fontWeight: 620 }}>CPU 运行边界</h2>
            <div style={{ textAlign: 'right' }}>
              <div style={{ fontSize: 12, color: 'var(--text-secondary)', display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                <span className="status-dot" style={{ marginRight: 0 }} />已连接
              </div>
              <div className="card-hint">实时读回</div>
            </div>
          </div>

          <CpuBoundaryGauge
            tempC={telemetry.cpuTempC}
            tempLimitC={plan.tempLimitC}
            powerW={telemetry.cpuPackagePowerW}
            powerLimitW={plan.spptWatts}
            freqMhz={telemetry.cpuFreqMhz}
          />

          <div style={{ borderTop: '1px solid rgba(255,255,255,0.08)', paddingTop: 10 }}>
            <HoverTelemetryChart
              height={72}
              series={[
                { id: 'perf-ct', label: '温度 (°C)', values: cpuTempHistory, color: '#ff244f', unit: '°C', min: 25, max: 105 },
                { id: 'perf-cu', label: '负载 (%)', values: cpuUsageHistory, color: '#ff7a1a', unit: '%', min: 0, max: 100, dashed: true },
              ]}
              emptyLabel="等待采样"
            />
          </div>

          <div>
            <div className="setting-row" style={{ padding: '10px 0' }}>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 14.5 }}>
                CPU Boost（睿频加速）
                <ParamHelpPopover title="CPU Boost" effect="控制处理器是否主动提升至高睿频。" safeRange="关闭 / 节能 / 激进" recommended="游戏推荐「节能」或「激进」" risk="关闭可大幅降温降噪，但影响单核响应。" />
              </span>
              <div className="seg-group" style={{ padding: 2 }}>
                {([['disabled', '关'], ['efficient', '节能'], ['aggressive', '激进']] as Array<[CpuBoostPolicy, string]>).map(([id, lbl]) => (
                  <button key={id} type="button" className={`seg-btn ${plan.boostPolicy === id ? 'active' : ''}`} style={{ height: 26, padding: '0 10px' }} onClick={() => setPlan((p) => ({ ...p, boostPolicy: id }))}>
                    {lbl}
                  </button>
                ))}
              </div>
            </div>
            <div className="setting-row" style={{ padding: '10px 0' }}>
              <span style={{ fontSize: 14.5 }}>Windows 电源计划</span>
              <select className="xis-select" value={powerPlan} onChange={(e) => setPowerPlan(e.target.value)} style={{ minWidth: 148 }}>
                <option value="saver">节能</option>
                <option value="balanced">平衡</option>
                <option value="high">高性能</option>
                <option value="ultimate">卓越性能</option>
              </select>
            </div>
            <div className="setting-row" style={{ padding: '10px 0' }}>
              <span style={{ fontSize: 13.5, color: 'var(--text-secondary)' }}>当前电源状态</span>
              <strong style={{ fontSize: 13.5 }}>{telemetry.acPowerConnected ? '交流电供电' : '电池供电'}</strong>
            </div>
            <div className="setting-row" style={{ padding: '10px 0 0', borderBottom: 'none' }}>
              <span style={{ fontSize: 13.5, color: 'var(--text-secondary)' }}>当前控制来源</span>
              <strong style={{ fontSize: 13.5 }}>XISURA Rust 隔离服务</strong>
            </div>
          </div>
        </div>
      </div>

      {/* Full-Width Tall Advanced CPU Tuning Bar (height: 76px matching v1.0.174!) */}
      <div className="glass-card" style={{ padding: 0, overflow: 'hidden' }}>
        <button
          type="button"
          onClick={() => setAdvancedOpen((v) => !v)}
          style={{
            width: '100%',
            height: 76,
            padding: '0 24px',
            background: 'transparent',
            border: 'none',
            display: 'flex',
            alignItems: 'center',
            gap: 22,
            cursor: 'pointer',
            color: '#fff',
          }}
        >
          <svg width="16" height="16" viewBox="0 0 16 16" fill="none" style={{ transform: advancedOpen ? 'rotate(90deg)' : 'rotate(0deg)', transition: 'transform 0.2s ease' }}>
            <path d="M5.5 3L10.5 8L5.5 13" stroke="#ffffff" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" />
          </svg>
          <span style={{ fontSize: 20, fontWeight: 620 }}>高级 CPU 调校</span>
          <span style={{ color: 'rgba(226,232,244,0.68)', fontSize: 13.5, display: 'inline-flex', gap: 14, alignItems: 'center' }}>
            <span>Ryzen SMU</span>
            <span style={{ opacity: 0.32 }}>|</span>
            <span>PBO / 曲线优化</span>
            <span style={{ opacity: 0.32 }}>|</span>
            <span>逐核心调节</span>
          </span>
        </button>

        {advancedOpen && (
          <div style={{ padding: '16px 22px 20px', borderTop: '1px solid rgba(255,255,255,0.08)', display: 'grid', gridTemplateColumns: 'repeat(2, minmax(0, 1fr))', gap: 22 }}>
            <div>
              <h3 style={{ margin: '0 0 8px', fontSize: 17, fontWeight: 620 }}>功耗与电流 · 温度边界</h3>
              <ProSlider label="TDC 持续电流" value={tdcA} min={40} max={200} step={5} unit="A" recommended={95} onChange={setTdcA} />
              <ProSlider label="EDC 峰值电流" value={edcA} min={60} max={200} step={5} unit="A" recommended={140} onChange={setEdcA} />
              <ProSlider label="STAPM 平均功耗" value={stapmW} min={35} max={135} step={5} unit="W" recommended={55} onChange={setStapmW} />
              <ProSlider label="Fast PPT 瞬时功耗" value={fastPptW} min={45} max={150} step={5} unit="W" recommended={105} onChange={setFastPptW} />
              <ProSlider label="VRM 供电电流" value={vrmA} min={50} max={200} step={5} unit="A" recommended={90} onChange={setVrmA} />
            </div>
            <div>
              <h3 style={{ margin: '0 0 8px', fontSize: 17, fontWeight: 620 }}>核心与自动加速</h3>
              <ProSlider label="启动逻辑处理器上限" value={bootThreads} min={2} max={16} step={2} unit="线程" recommended={16} onChange={setBootThreads} />
              <ProSlider label="接通电源 · 核心停泊" value={coreParkAc} min={0} max={100} step={5} unit="%" recommended={100} onChange={setCoreParkAc} />
              <ProSlider label="电池供电 · 核心停泊" value={coreParkDc} min={0} max={100} step={5} unit="%" recommended={25} onChange={setCoreParkDc} />
              <ProSlider label="PBO Scalar 倍频尺度" value={plan.pboScalar} min={1} max={10} step={1} unit="X" recommended={1} onChange={(v) => setPlan((p) => ({ ...p, pboScalar: v }))} />
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
