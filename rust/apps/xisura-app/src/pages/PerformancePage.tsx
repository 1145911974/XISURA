import { useState } from 'react';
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

  // Advanced SMU fields (uniform L1 glass surface)
  const [tdcA, setTdcA] = useState(95);
  const [edcA, setEdcA] = useState(140);
  const [stapmW, setStapmW] = useState(plan.splWatts);
  const [fastPptW, setFastPptW] = useState(plan.spptWatts);
  const [vrmA, setVrmA] = useState(90);
  const [coreParkAc, setCoreParkAc] = useState(100);
  const [coreParkDc, setCoreParkDc] = useState(25);
  const [bootThreads, setBootThreads] = useState(telemetry.cpuLogicalCores ?? 16);

  const tempHeadroom = telemetry.cpuTempC != null ? Math.max(0, plan.tempLimitC - telemetry.cpuTempC) : null;
  const powerPct = telemetry.cpuPackagePowerW != null ? Math.min(100, (telemetry.cpuPackagePowerW / Math.max(1, plan.spptWatts)) * 100) : 0;

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1 className="page-title">性能调校 · CPU</h1>
          <p className="page-subtitle">Ryzen 7 7745HX 功耗墙、温度墙、Curve Optimizer 与 SMU 运行边界</p>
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

      {/* Top 2-column grid (60% Basic Tuning / 40% Boundary + Telemetry, stretched evenly!) */}
      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1.48fr) minmax(320px, 1fr)', gap: 15, alignItems: 'stretch', flex: 1 }}>
        <div className="glass-card">
          <div className="card-head">
            <div className="card-title-row">
              <h2 className="card-title" style={{ fontSize: 15 }}>基础调校</h2>
              <span className="badge">当前值 / 推荐值</span>
            </div>
            <button type="button" className="btn btn-accent btn-sm" onClick={() => onApplyCpu(plan)}>
              应用参数
            </button>
          </div>

          {/* Curve Optimizer mode row */}
          <div className="pro-slider-row" style={{ gridTemplateColumns: 'minmax(150px,196px) 1fr' }}>
            <div className="pro-slider-label">
              <div className="pro-slider-name-row">
                <span className="pro-slider-name">曲线优化 (CO)</span>
                <ParamHelpPopover
                  title="Curve Optimizer 曲线优化"
                  effect="为 Zen4 核心施加负电压偏移，在相同功耗下提升睿频并显著降温。"
                  safeRange="-50 ~ 0 步"
                  recommended="全核 -10 ~ -15 步（稳定甜点）"
                  risk="负值过大可能导致低负载蓝屏或重启，可切回「沿用 BIOS」恢复。"
                />
              </div>
              <span className="pro-slider-desc">全核或逐核降压降温</span>
            </div>
            <div style={{ display: 'flex', justifyContent: 'flex-end' }}>
              <div className="seg-group">
                {([['bios', '沿用 BIOS'], ['all', '全核统一'], ['per', '逐核设置']] as const).map(([id, lbl]) => (
                  <button
                    key={id}
                    type="button"
                    className={`seg-btn ${coMode === id ? 'active' : ''}`}
                    onClick={() => {
                      setCoMode(id);
                      if (id === 'bios') setPlan((p) => ({ ...p, allCoreCurve: 0 }));
                    }}
                  >
                    {lbl}
                  </button>
                ))}
              </div>
            </div>
          </div>

          {coMode === 'all' && (
            <ProSlider
              label="全核曲线偏移"
              description="所有 8 个核心统一偏移"
              value={plan.allCoreCurve}
              min={-50}
              max={0}
              step={1}
              unit="步"
              recommended={-12}
              onChange={(v) => setPlan((p) => ({ ...p, allCoreCurve: v, perCoreCurve: Array(8).fill(v) }))}
            />
          )}

          {coMode === 'per' && (
            <div className="well" style={{ padding: 12, margin: '8px 0', display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 8 }}>
              {plan.perCoreCurve.map((val, idx) => (
                <div key={idx} style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10.5, color: 'var(--text-secondary)' }}>
                    <span>核心 {idx}</span>
                    <strong className="tabular">{val}</strong>
                  </div>
                  <input
                    type="range"
                    className="pro-range"
                    min={-50}
                    max={0}
                    value={val}
                    onChange={(e) => {
                      const v = Number(e.target.value);
                      setPlan((p) => ({
                        ...p,
                        perCoreCurve: p.perCoreCurve.map((x, i) => (i === idx ? v : x)),
                      }));
                    }}
                  />
                </div>
              ))}
            </div>
          )}

          {/* Frequency cap row */}
          <div className="pro-slider-row" style={{ gridTemplateColumns: 'minmax(150px,196px) 1fr 122px' }}>
            <div className="pro-slider-label">
              <div className="pro-slider-name-row">
                <span className="pro-slider-name">频率上限</span>
                <div className="seg-group" style={{ padding: 2, marginLeft: 4 }}>
                  <button type="button" className={`seg-btn ${freqScope === 'ac' ? 'active' : ''}`} style={{ height: 19, padding: '0 6px', fontSize: 10 }} onClick={() => setFreqScope('ac')}>AC</button>
                  <button type="button" className={`seg-btn ${freqScope === 'dc' ? 'active' : ''}`} style={{ height: 19, padding: '0 6px', fontSize: 10 }} onClick={() => setFreqScope('dc')}>DC</button>
                </div>
              </div>
              <span className="pro-slider-desc">0 表示不限制最高睿频</span>
            </div>
            <input
              type="range"
              className="pro-range"
              min={0}
              max={5.4}
              step={0.1}
              value={freqCapGhz}
              onChange={(e) => setFreqCapGhz(Number(e.target.value))}
            />
            <div className="stepper-box">
              <button type="button" className="stepper-btn" onClick={() => setFreqCapGhz((v) => Math.max(0, Math.round((v - 0.1) * 10) / 10))}>−</button>
              <span className="stepper-val">{freqCapGhz === 0 ? '不限制' : `${freqCapGhz.toFixed(1)}G`}</span>
              <button type="button" className="stepper-btn" onClick={() => setFreqCapGhz((v) => Math.min(5.4, Math.round((v + 0.1) * 10) / 10))}>+</button>
            </div>
          </div>

          <ProSlider
            label="温度墙 (TjMax)"
            description="核心触及上限时自动收频控温"
            value={plan.tempLimitC}
            min={65}
            max={100}
            step={1}
            unit="°C"
            recommended={92}
            help={{
              effect: '设定处理器允许的最高结温上限。',
              safeRange: '65 ~ 100 °C',
              recommended: '日常/游戏推荐 92 °C，追求静音可降至 82 °C',
              risk: '长期 95°C+ 运行会增加风扇噪音并加速硅脂老化。',
            }}
            onChange={(v) => setPlan((p) => ({ ...p, tempLimitC: v }))}
          />
          <ProSlider
            label="持续功耗 SPL"
            description="长时间满载封装功耗上限"
            value={plan.splWatts}
            min={25}
            max={135}
            step={5}
            unit="W"
            recommended={85}
            help={{
              effect: '控制持续渲染、编译等长负载时的稳态 CPU 功耗。',
              safeRange: '25 ~ 135 W',
              recommended: '游戏均衡 85 W，极限释放 120 W',
              risk: '过高可能导致双烤时抢占独显散热余量。',
            }}
            onChange={(v) => setPlan((p) => ({ ...p, splWatts: v }))}
          />
          <ProSlider
            label="短时功耗 SPPT"
            description="突发睿频峰值功耗上限"
            value={plan.spptWatts}
            min={35}
            max={150}
            step={5}
            unit="W"
            recommended={105}
            help={{
              effect: '允许短暂爆发负载超出 SPL，提升应用启动与加载速度。',
              safeRange: '35 ~ 150 W（建议 ≥ SPL）',
              recommended: '105 W ~ 125 W',
              risk: '瞬时功率过高会引起风扇短促拉高转速。',
            }}
            onChange={(v) => setPlan((p) => ({ ...p, spptWatts: v }))}
          />
        </div>

        {/* Right: CPU Operating Boundary Envelope + Telemetry */}
        <div className="glass-card" style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 14 }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
          <div className="card-head" style={{ marginBottom: 0 }}>
            <h2 className="card-title" style={{ fontSize: 15.5 }}>运行边界与实时遥测</h2>
            <span className="badge ok">安全闭环</span>
          </div>

          {/* Operating Boundary Visualizer */}
          <div className="well" style={{ padding: 15, display: 'flex', flexDirection: 'column', gap: 12 }}>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 10 }}>
              <div>
                <div className="card-hint">热余量</div>
                <div className="tabular" style={{ fontSize: 22, fontWeight: 700, color: tempHeadroom != null && tempHeadroom < 10 ? 'var(--warn)' : '#fff' }}>
                  {tempHeadroom != null ? `${tempHeadroom.toFixed(0)}°C` : '--'}
                </div>
              </div>
              <div>
                <div className="card-hint">SPL / SPPT</div>
                <div className="tabular" style={{ fontSize: 22, fontWeight: 700 }}>
                  {plan.splWatts}/{plan.spptWatts}W
                </div>
              </div>
              <div>
                <div className="card-hint">温度墙</div>
                <div className="tabular" style={{ fontSize: 22, fontWeight: 700, color: 'var(--cpu-accent)' }}>
                  {plan.tempLimitC}°C
                </div>
              </div>
            </div>

            <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11, color: 'var(--text-muted)' }}>
                <span>实时功耗包络占用</span>
                <span className="tabular">{telemetry.cpuPackagePowerW != null ? `${telemetry.cpuPackagePowerW.toFixed(1)} W` : '-- W'}</span>
              </div>
              <div className="storage-bar-track" style={{ height: 9 }}>
                <div
                  className={`storage-bar-fill ${powerPct > 88 ? 'warn' : ''}`}
                  style={{ width: `${powerPct}%`, background: 'linear-gradient(90deg, var(--accent), var(--cpu-accent))' }}
                />
              </div>
            </div>
          </div>

          <HoverTelemetryChart
            height={162}
            series={[
              { id: 'perf-cpu-t', label: 'CPU 温度', values: cpuTempHistory, color: '#ff4d63', unit: '°C', min: 30, max: 100 },
              { id: 'perf-cpu-u', label: 'CPU 负载', values: cpuUsageHistory, color: '#38a8ff', unit: '%', min: 0, max: 100, dashed: true },
            ]}
            emptyLabel="等待 CPU 温度/负载采样"
          />
          </div>

          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 7 }}>
            <button
              type="button"
              className="btn btn-sm"
              onClick={() => setPlan((p) => ({ ...p, splWatts: 45, spptWatts: 55, tempLimitC: 82, allCoreCurve: -10, boostPolicy: 'disabled' }))}
            >
              静音低噪
            </button>
            <button
              type="button"
              className="btn btn-sm"
              onClick={() => setPlan((p) => ({ ...p, splWatts: 85, spptWatts: 105, tempLimitC: 92, allCoreCurve: -12, boostPolicy: 'efficient' }))}
            >
              游戏均衡
            </button>
            <button
              type="button"
              className="btn btn-sm"
              onClick={() => setPlan((p) => ({ ...p, splWatts: 120, spptWatts: 140, tempLimitC: 96, allCoreCurve: -15, boostPolicy: 'aggressive' }))}
            >
              满血释放
            </button>
          </div>

          <div className="setting-row" style={{ padding: '6px 0' }}>
            <div className="setting-row-copy">
              <span className="setting-row-title">处理器睿频 Boost</span>
              <span className="setting-row-desc">影响单核突发响应速度</span>
            </div>
            <div className="seg-group">
              {([['disabled', '关'], ['efficient', '节能'], ['aggressive', '激进']] as Array<[CpuBoostPolicy, string]>).map(([id, lbl]) => (
                <button
                  key={id}
                  type="button"
                  className={`seg-btn ${plan.boostPolicy === id ? 'active' : ''}`}
                  onClick={() => setPlan((p) => ({ ...p, boostPolicy: id }))}
                >
                  {lbl}
                </button>
              ))}
            </div>
          </div>

          <div className="setting-row" style={{ padding: '6px 0', borderBottom: 'none' }}>
            <div className="setting-row-copy">
              <span className="setting-row-title">Windows 电源计划</span>
              <span className="setting-row-desc">{telemetry.acPowerConnected ? 'AC 交流供电' : '电池直流供电'}</span>
            </div>
            <select
              className="xis-select"
              value={powerPlan}
              onChange={(e) => setPowerPlan(e.target.value)}
              style={{ minWidth: 128 }}
            >
              <option value="saver">节能</option>
              <option value="balanced">平衡</option>
              <option value="high">高性能</option>
              <option value="ultimate">卓越性能</option>
            </select>
          </div>
          </div>
        </div>
      </div>

      {/* Collapsible Advanced CPU Tuning (Uniform L1 glass card — zero mismatched glare!) */}
      <div className="glass-card" style={{ padding: 0, overflow: 'hidden' }}>
        <button
          type="button"
          onClick={() => setAdvancedOpen((v) => !v)}
          style={{
            width: '100%',
            padding: '14px 18px',
            background: 'transparent',
            border: 'none',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'space-between',
            cursor: 'pointer',
            color: '#fff',
          }}
        >
          <span style={{ display: 'inline-flex', alignItems: 'center', gap: 12 }}>
            <span style={{ fontSize: 13, transform: advancedOpen ? 'rotate(90deg)' : 'rotate(0deg)', transition: 'transform 0.2s ease' }}>▸</span>
            <strong style={{ fontSize: 15.5 }}>高级 CPU 调校</strong>
            <span className="badge tabular">TDC {tdcA}A</span>
            <span className="badge tabular">EDC {edcA}A</span>
            <span className="badge tabular">PBO {plan.pboScalar}×</span>
            <span className="badge">8C / {telemetry.cpuLogicalCores ?? 16}T</span>
          </span>
          <span className="badge">{advancedOpen ? '收起' : '展开'}</span>
        </button>

        {advancedOpen && (
          <div style={{ padding: '0 18px 18px', borderTop: '1px solid rgba(255,255,255,0.07)', display: 'grid', gridTemplateColumns: 'repeat(2, minmax(0, 1fr))', gap: 18 }}>
            <div style={{ paddingTop: 12 }}>
              <h3 className="card-title" style={{ marginBottom: 6 }}>功耗与电流 · 单向进阶限值</h3>
              <ProSlider label="TDC 持续电流" value={tdcA} min={40} max={200} step={5} unit="A" recommended={95} onChange={setTdcA} />
              <ProSlider label="EDC 峰值电流" value={edcA} min={60} max={200} step={5} unit="A" recommended={140} onChange={setEdcA} />
              <ProSlider label="STAPM 平均功耗" value={stapmW} min={35} max={135} step={5} unit="W" recommended={55} onChange={setStapmW} />
              <ProSlider label="Fast PPT 瞬时功耗" value={fastPptW} min={45} max={150} step={5} unit="W" recommended={105} onChange={setFastPptW} />
              <ProSlider label="VRM 供电电流墙" value={vrmA} min={50} max={200} step={5} unit="A" recommended={90} onChange={setVrmA} />
            </div>

            <div style={{ paddingTop: 12 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 6 }}>
                <h3 className="card-title">核心拓扑 · 停泊与 PBO</h3>
                <span className="badge">8 核 / {telemetry.cpuLogicalCores ?? 16} 线程</span>
              </div>
              <ProSlider label="启动逻辑处理器上限" value={bootThreads} min={2} max={16} step={2} unit="线程" recommended={16} onChange={setBootThreads} />
              <ProSlider label="核心停泊 · 接通电源" value={coreParkAc} min={0} max={100} step={5} unit="%" recommended={100} onChange={setCoreParkAc} />
              <ProSlider label="核心停泊 · 电池供电" value={coreParkDc} min={0} max={100} step={5} unit="%" recommended={25} onChange={setCoreParkDc} />
              <ProSlider label="PBO Scalar 倍频尺度" value={plan.pboScalar} min={1} max={10} step={1} unit="X" recommended={1} onChange={(v) => setPlan((p) => ({ ...p, pboScalar: v }))} />

              <div className="well" style={{ marginTop: 10, padding: '10px 12px', fontSize: 11, color: 'var(--text-secondary)', lineHeight: 1.45 }}>
                当前平台（Ryzen 7 7745HX）暂未开放全核手动锁频/定压寄存器写入，建议优先使用上方 PBO 与 Curve Optimizer 曲线优化获取最佳能效比。
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
