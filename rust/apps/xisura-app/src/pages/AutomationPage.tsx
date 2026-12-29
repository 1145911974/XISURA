import { useState } from 'react';
import { KineticIcon, type KineticIconName } from '../components/KineticIcon';
import { ProSlider } from '../components/ProSlider';
import {
  MODE_META,
  type AutomationConfig,
  type AutomationStatus,
  type AutomationStrategy,
  type ControlModeId,
  type TelemetrySnapshot,
} from '../types/contracts';

interface AutomationPageProps {
  config: AutomationConfig;
  status: AutomationStatus;
  activeMode: ControlModeId;
  telemetry: TelemetrySnapshot;
  onUpdateConfig: (cfg: AutomationConfig) => void;
  onReleaseOverride: () => void;
}

const STRATEGIES: Array<{ id: AutomationStrategy; label: string; tag?: string; short: string; note: string; icon: KineticIconName }> = [
  { id: 'quietFirst', label: '安静优先', short: '低噪、慢切换', note: '优先控制噪声，适合日常办公与轻度使用', icon: 'strategy-quiet' },
  { id: 'balanced', label: '均衡自适应', tag: '推荐', short: '兼顾性能与噪声', note: '根据负载与应用状态智能切换，平衡体验', icon: 'strategy-balanced' },
  { id: 'performanceFirst', label: '响应优先', short: '快速响应、较少等待', note: '更快切换到高性能，适合游戏与高负载场景', icon: 'strategy-perf' },
];

export function AutomationPage({
  config,
  status,
  activeMode,
  telemetry,
  onUpdateConfig,
  onReleaseOverride,
}: AutomationPageProps) {
  const [mapScope, setMapScope] = useState<'ac' | 'dc'>('ac');
  const [newExe, setNewExe] = useState('');
  const [newMode, setNewMode] = useState<ControlModeId>('gaming');
  const [showDetails, setShowDetails] = useState(false);

  const decision = status.lastDecision;
  const candidate = decision?.recommendedMode ?? activeMode;
  const filteredCpu = decision?.filteredCpuTempC ?? telemetry.cpuTempC;

  const addRule = () => {
    const clean = newExe.trim();
    if (!clean) return;
    onUpdateConfig({
      ...config,
      appRules: [...config.appRules, { exeName: clean, targetMode: newMode, enabled: true }],
    });
    setNewExe('');
  };

  return (
    <div className="page-stack">
      {/* Header matching AutomationWorkspaceV2.xaml */}
      <div className="page-header" style={{ minHeight: 74, alignItems: 'center' }}>
        <div>
          <h1 className="page-title">自动调度</h1>
          <p className="page-subtitle">按负载、电源与应用状态选择已保存的模式预设</p>
        </div>
        <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
          <button
            type="button"
            className="btn"
            style={{ height: 42, padding: '0 18px', borderColor: config.enabled ? 'var(--accent)' : undefined }}
            onClick={() => onUpdateConfig({ ...config, enabled: !config.enabled })}
          >
            <span className={`status-dot ${config.enabled ? '' : 'warn'}`} style={{ marginRight: 2 }} />
            {config.enabled ? '自动调度已开启' : '自动调度已关闭'}
          </button>
          {status.manualOverrideActive && (
            <button type="button" className="btn" style={{ height: 42 }} onClick={onReleaseOverride}>
              解除手动锁定
            </button>
          )}
          <button
            type="button"
            className="btn btn-accent"
            style={{ height: 42, padding: '0 18px' }}
            onClick={() => onUpdateConfig({ ...config })}
          >
            保存方案
          </button>
        </div>
      </div>

      {/* Card 1: 当前判定 — Exact Single-Row 8-Block Strip (AutomationWorkspaceV2.xaml) */}
      <div className="glass-card" style={{ padding: '18px 20px', display: 'flex', flexDirection: 'column', gap: 16 }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <h2 style={{ margin: 0, fontSize: 21, fontWeight: 620 }}>当前判定</h2>
          <button
            type="button"
            style={{ background: 'transparent', border: 'none', color: 'rgba(226,232,244,0.72)', fontSize: 12.5, cursor: 'pointer' }}
            onClick={() => setShowDetails((v) => !v)}
          >
            查看依据 {showDetails ? '⌃' : '⌄'}
          </button>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: '1.1fr 28px 1.1fr 1.6fr 0.62fr 0.62fr 0.62fr 0.7fr', gap: 10, alignItems: 'stretch' }}>
          <div className="well" style={{ padding: '12px 14px', display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 4 }}>
            <span className="card-hint">当前模式</span>
            <strong style={{ fontSize: 21 }}>{MODE_META[activeMode].label}</strong>
            <span className="card-hint" style={{ fontSize: 11 }}>以服务状态为准</span>
          </div>

          <div style={{ display: 'grid', placeItems: 'center', color: 'var(--accent)', fontSize: 18, fontWeight: 700 }}>→</div>

          <div className="well" style={{ padding: '12px 14px', borderColor: 'var(--accent)', display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 4 }}>
            <span className="card-hint">候选模式</span>
            <strong style={{ fontSize: 21 }}>{MODE_META[candidate].label}</strong>
            <span className="card-hint" style={{ fontSize: 11 }}>{decision?.shouldSwitch ? '建议切换' : '保持当前'}</span>
          </div>

          <div className="well" style={{ padding: '12px 14px', display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 4 }}>
            <span className="card-hint">判定原因</span>
            <strong style={{ fontSize: 15.5 }}>{decision?.reason ?? (config.enabled ? '正在评估传感数据' : '首页未开启自动')}</strong>
            <span className="card-hint" style={{ fontSize: 11 }}>负载与应用状态作为判定依据</span>
          </div>

          <div className="well" style={{ padding: '10px 6px', display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 4 }}>
            <KineticIcon name="battery" size={24} active />
            <span style={{ fontSize: 12.5, fontWeight: 600 }}>{telemetry.acPowerConnected ? '交流电' : '电池'}</span>
          </div>

          <div className="well" style={{ padding: '10px 6px', display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 2 }}>
            <KineticIcon name="cpu" size={22} active />
            <span className="card-hint" style={{ fontSize: 10.5 }}>CPU</span>
            <strong className="tabular" style={{ fontSize: 15 }}>{telemetry.cpuUsagePercent != null ? `${telemetry.cpuUsagePercent.toFixed(0)}%` : '--'}</strong>
          </div>

          <div className="well" style={{ padding: '10px 6px', display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 2 }}>
            <KineticIcon name="gpu-chip" size={22} active />
            <span className="card-hint" style={{ fontSize: 10.5 }}>GPU</span>
            <strong className="tabular" style={{ fontSize: 15 }}>{telemetry.gpuUsagePercent != null ? `${telemetry.gpuUsagePercent.toFixed(0)}%` : '--'}</strong>
          </div>

          <div className="well" style={{ padding: '10px 6px', display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 2 }}>
            <KineticIcon name="fan-blade" size={22} active />
            <span className="card-hint" style={{ fontSize: 10.5 }}>EMA 温度</span>
            <strong className="tabular" style={{ fontSize: 14 }}>{filteredCpu != null ? `${filteredCpu.toFixed(0)}°C` : '--'}</strong>
          </div>
        </div>

        {showDetails && (
          <div className="well" style={{ padding: '10px 14px', fontSize: 12, color: 'var(--text-secondary)' }}>
            EMA 滤波 α = {config.thermal.emaAlpha} · 升温阈值 {config.thermal.highTempC}°C · 降温阈值 {config.thermal.lowTempC}°C · 驻留防抖 {config.thermal.dwellSecs}s
          </div>
        )}
      </div>

      {/* Card 2: 调度策略 — 3 Wide Radio Cards */}
      <div className="glass-card" style={{ padding: '18px 20px', display: 'flex', flexDirection: 'column', gap: 14 }}>
        <div style={{ display: 'flex', alignItems: 'baseline', gap: 16 }}>
          <h2 style={{ margin: 0, fontSize: 21, fontWeight: 620 }}>调度策略</h2>
          <span className="card-hint" style={{ fontSize: 13 }}>选择自动调度的总体策略，不同策略在性能、噪声与切换时机上有所侧重。</span>
        </div>

        <div className="grid-3">
          {STRATEGIES.map((st) => {
            const active = config.strategy === st.id;
            return (
              <button
                key={st.id}
                type="button"
                className="well"
                onClick={() => onUpdateConfig({ ...config, strategy: st.id })}
                style={{
                  padding: '18px 20px',
                  borderColor: active ? 'var(--accent)' : 'rgba(255,255,255,0.1)',
                  background: active ? 'linear-gradient(155deg, rgba(var(--accent-rgb), 0.16), rgba(8,12,20,0.72))' : undefined,
                  cursor: 'pointer',
                  textAlign: 'left',
                  display: 'grid',
                  gridTemplateColumns: '22px 44px 1fr',
                  rowGap: 10,
                  columnGap: 14,
                  alignItems: 'center',
                }}
              >
                <span className={`xis-radio ${active ? 'checked' : ''}`} style={{ alignSelf: 'start', marginTop: 4 }}><span className="xis-radio-dot" /></span>
                <KineticIcon name={st.icon} size={36} active={active} />
                <div>
                  <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                    <strong style={{ fontSize: 18 }}>{st.label}</strong>
                    {st.tag && <span className="badge accent" style={{ height: 20, fontSize: 10.5 }}>{st.tag}</span>}
                  </div>
                  <div className="card-hint" style={{ fontSize: 13.5, marginTop: 2 }}>{st.short}</div>
                </div>
                <span style={{ gridColumn: '2 / 4', fontSize: 12.5, color: 'rgba(226,232,244,0.68)' }}>{st.note}</span>
              </button>
            );
          })}
        </div>
      </div>

      {/* Row 3: 目标映射 | 触发条件 (2 Equal Columns matching AutomationWorkspaceV2.xaml) */}
      <div className="grid-2" style={{ alignItems: 'stretch' }}>
        <div className="glass-card" style={{ padding: '18px 20px', display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <div>
              <h2 style={{ margin: 0, fontSize: 21, fontWeight: 620 }}>目标映射</h2>
              <p className="card-hint" style={{ margin: '4px 0 0', fontSize: 12.5 }}>为不同使用场景选择要切换的目标模式预设。</p>
            </div>
            <div className="seg-group" style={{ padding: 2 }}>
              <button type="button" className={`seg-btn ${mapScope === 'ac' ? 'active' : ''}`} onClick={() => setMapScope('ac')}>交流电</button>
              <button type="button" className={`seg-btn ${mapScope === 'dc' ? 'active' : ''}`} onClick={() => setMapScope('dc')}>电池</button>
            </div>
          </div>

          {([
            ['办公', 'mode-office', mapScope === 'ac' ? config.dcDefaultMode : config.dcDefaultMode, (m: ControlModeId) => onUpdateConfig({ ...config, dcDefaultMode: m })],
            ['游戏', 'mode-gaming', mapScope === 'ac' ? config.acDefaultMode : 'gaming', (m: ControlModeId) => onUpdateConfig({ ...config, acDefaultMode: m })],
            ['狂飙', 'mode-turbo', 'turbo' as ControlModeId, () => {}],
          ] as Array<[string, KineticIconName, ControlModeId, (m: ControlModeId) => void]>).map(([label, icon, val, onCh]) => (
            <div key={label} style={{ display: 'grid', gridTemplateColumns: '34px 58px 1fr 116px', gap: 12, alignItems: 'center', padding: '6px 0' }}>
              <KineticIcon name={icon} size={24} active />
              <strong style={{ fontSize: 15.5 }}>{label}</strong>
              <select className="xis-select" value={val} onChange={(e) => onCh(e.target.value as ControlModeId)} style={{ width: '100%', height: 38 }}>
                {(Object.keys(MODE_META) as ControlModeId[]).map((m) => (
                  <option key={m} value={m}>{MODE_META[m].label}</option>
                ))}
              </select>
              <div className="well" style={{ height: 38, display: 'flex', alignItems: 'center', justifyContent: 'center', gap: 6, color: '#68b87d', fontSize: 13, fontWeight: 560 }}>
                <span>●</span> 已引用
              </div>
            </div>
          ))}
        </div>

        <div className="glass-card" style={{ padding: '18px 20px', display: 'flex', flexDirection: 'column', gap: 10 }}>
          <div>
            <h2 style={{ margin: 0, fontSize: 21, fontWeight: 620 }}>触发条件</h2>
            <p className="card-hint" style={{ margin: '4px 0 0', fontSize: 12.5 }}>满足以下条件时，评估对应的目标模式。</p>
          </div>

          <ProSlider label="升温触发阈值" value={config.thermal.highTempC} min={65} max={95} step={1} unit="°C" recommended={82} onChange={(v) => onUpdateConfig({ ...config, thermal: { ...config.thermal, highTempC: v } })} />
          <ProSlider label="降温回落阈值" value={config.thermal.lowTempC} min={45} max={80} step={1} unit="°C" recommended={68} onChange={(v) => onUpdateConfig({ ...config, thermal: { ...config.thermal, lowTempC: v } })} />
          <ProSlider label="防抖驻留时间" value={config.thermal.dwellSecs} min={2} max={20} step={1} unit="s" recommended={6} onChange={(v) => onUpdateConfig({ ...config, thermal: { ...config.thermal, dwellSecs: v } })} />

          <div style={{ display: 'flex', gap: 8, marginTop: 4 }}>
            <input type="text" className="xis-input" placeholder="添加应用规则，如 Blender.exe" value={newExe} onChange={(e) => setNewExe(e.target.value)} style={{ flex: 1, minWidth: 0 }} />
            <select className="xis-select" value={newMode} onChange={(e) => setNewMode(e.target.value as ControlModeId)} style={{ minWidth: 100 }}>
              {(Object.keys(MODE_META) as ControlModeId[]).map((m) => <option key={m} value={m}>{MODE_META[m].label}</option>)}
            </select>
            <button type="button" className="btn btn-accent" onClick={addRule}>添加</button>
          </div>

          <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
            {config.appRules.map((rule, idx) => (
              <div key={`${rule.exeName}-${idx}`} className="well" style={{ padding: '7px 12px', display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <button
                  type="button"
                  onClick={() => {
                    const next = config.appRules.map((r, i) => (i === idx ? { ...r, enabled: !r.enabled } : r));
                    onUpdateConfig({ ...config, appRules: next });
                  }}
                  style={{ display: 'inline-flex', alignItems: 'center', gap: 9, background: 'transparent', border: 'none', padding: 0, cursor: 'pointer', color: '#fff' }}
                >
                  <span className={`xis-checkbox ${rule.enabled ? 'checked' : ''}`}>
                    {rule.enabled && (
                      <svg width="11" height="11" viewBox="0 0 12 12" fill="none"><path d="M2.2 6.2L4.8 8.8L9.8 3.4" stroke="#fff" strokeWidth="2.1" strokeLinecap="round" strokeLinejoin="round" /></svg>
                    )}
                  </span>
                  <span style={{ fontFamily: 'var(--font-mono)', fontSize: 12 }}>{rule.exeName}</span>
                </button>
                <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                  <span className="badge accent">{MODE_META[rule.targetMode].label}</span>
                  <button type="button" className="btn btn-sm" onClick={() => onUpdateConfig({ ...config, appRules: config.appRules.filter((_, i) => i !== idx) })}>删除</button>
                </div>
              </div>
            ))}
          </div>
        </div>
      </div>
    </div>
  );
}
