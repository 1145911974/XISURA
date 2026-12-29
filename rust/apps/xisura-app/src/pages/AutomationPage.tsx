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

const STRATEGIES: Array<{ id: AutomationStrategy; label: string; desc: string; icon: KineticIconName }> = [
  { id: 'quietFirst', label: '静音优先', desc: '低负载与离电优先保持办公静音，温升滞后更宽容', icon: 'strategy-quiet' },
  { id: 'balanced', label: '均衡调度', desc: '日常响应与风扇噪声均衡，游戏/高负载自动升档', icon: 'strategy-balanced' },
  { id: 'performanceFirst', label: '性能优先', desc: '插电与前台重负载立即释放高功耗档位', icon: 'strategy-perf' },
];

const ARB_PRIORITY = [
  '安全保护与高温降频',
  '手动强冷散热开关',
  '用户临时手动锁定',
  '前台进程白名单规则',
  '锁屏静音节能规则',
  '热滞后防抖判定',
  'AC/DC 供电默认档位',
  '兜底均衡模式',
];

export function AutomationPage({
  config,
  status,
  activeMode,
  telemetry,
  onUpdateConfig,
  onReleaseOverride,
}: AutomationPageProps) {
  const [newExe, setNewExe] = useState('');
  const [newMode, setNewMode] = useState<ControlModeId>('gaming');
  const [lockQuiet, setLockQuiet] = useState(true);
  const [showEvidence, setShowEvidence] = useState(false);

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
      <div className="page-header">
        <div>
          <h1 className="page-title">自动调度 · 智能策略</h1>
          <p className="page-subtitle">EMA 平滑热滞后判定、前台应用规则与 8 级仲裁优先级栈</p>
        </div>
        <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
          <span className={`badge ${config.enabled ? 'ok' : ''}`}>
            {config.enabled ? '● 自动调度已开启' : '自动调度已暂停'}
          </span>
          {status.manualOverrideActive && (
            <button type="button" className="btn btn-sm" onClick={onReleaseOverride}>
              解除手动锁定
            </button>
          )}
          <button
            type="button"
            className={`btn ${config.enabled ? '' : 'btn-accent'}`}
            onClick={() => onUpdateConfig({ ...config, enabled: !config.enabled })}
          >
            {config.enabled ? '暂停调度' : '开启自动调度'}
          </button>
        </div>
      </div>

      {/* Current Decision Pipeline Deck */}
      <div className="glass-card accent-rim" style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
        <div className="card-head" style={{ marginBottom: 0 }}>
          <div className="card-title-row">
            <h2 className="card-title" style={{ fontSize: 15 }}>当前判定流水线</h2>
            <span className="badge">{decision?.reason ?? '等待下一次采样周期'}</span>
          </div>
          <button type="button" className="btn btn-sm" onClick={() => setShowEvidence((v) => !v)}>
            {showEvidence ? '收起依据' : '查看依据'}
          </button>
        </div>

        <div className="decision-pipeline">
          <div className="decision-node">
            <span style={{ width: 10, height: 10, borderRadius: '50%', background: MODE_META[activeMode].accent, boxShadow: `0 0 10px ${MODE_META[activeMode].accent}` }} />
            <div>
              <div className="card-hint">当前运行模式</div>
              <strong style={{ fontSize: 15 }}>{MODE_META[activeMode].label}</strong>
            </div>
          </div>

          <div style={{ color: 'var(--accent)', fontSize: 18, fontWeight: 700, padding: '0 4px' }}>→</div>

          <div className="decision-node candidate">
            <span style={{ width: 10, height: 10, borderRadius: '50%', background: MODE_META[candidate].accent, boxShadow: `0 0 10px ${MODE_META[candidate].accent}` }} />
            <div>
              <div className="card-hint">推荐候选模式</div>
              <strong style={{ fontSize: 15 }}>{MODE_META[candidate].label}</strong>
            </div>
          </div>
        </div>

        {/* 4 live sensor KPI tiles */}
        <div className="grid-4">
          <div className="well" style={{ padding: '10px 12px' }}>
            <div className="card-hint">供电状态</div>
            <strong style={{ fontSize: 14 }}>{telemetry.acPowerConnected ? 'AC 插电供电' : '电池直流供电'}</strong>
          </div>
          <div className="well" style={{ padding: '10px 12px' }}>
            <div className="card-hint">CPU 负载</div>
            <strong className="tabular" style={{ fontSize: 14 }}>{telemetry.cpuUsagePercent != null ? `${telemetry.cpuUsagePercent.toFixed(1)}%` : '--'}</strong>
          </div>
          <div className="well" style={{ padding: '10px 12px' }}>
            <div className="card-hint">GPU 负载</div>
            <strong className="tabular" style={{ fontSize: 14 }}>{telemetry.gpuUsagePercent != null ? `${telemetry.gpuUsagePercent.toFixed(1)}%` : '--'}</strong>
          </div>
          <div className="well" style={{ padding: '10px 12px' }}>
            <div className="card-hint">EMA 平滑温度</div>
            <strong className="tabular" style={{ fontSize: 14 }}>{filteredCpu != null ? `${filteredCpu.toFixed(1)} °C` : '--'}</strong>
          </div>
        </div>

        {showEvidence && (
          <div className="well" style={{ padding: '10px 12px', fontSize: 11.5, color: 'var(--text-secondary)', lineHeight: 1.5 }}>
            EMA 平滑权重 α = {config.thermal.emaAlpha}；升温触发阈值 {config.thermal.highTempC}°C，降温回落阈值 {config.thermal.lowTempC}°C，防抖驻留 {config.thermal.dwellSecs}s。当前状态：{status.manualOverrideActive ? '用户手动锁定生效中，暂停自动覆盖' : '允许依据优先级栈自动切换'}。
          </div>
        )}
      </div>

      {/* 3 Strategy Cards */}
      <div className="grid-3">
        {STRATEGIES.map((st) => {
          const active = config.strategy === st.id;
          return (
            <button
              key={st.id}
              type="button"
              className={`glass-card ${active ? 'accent-rim' : ''}`}
              style={{
                textAlign: 'left',
                cursor: 'pointer',
                display: 'flex',
                flexDirection: 'column',
                gap: 8,
              }}
              onClick={() => onUpdateConfig({ ...config, strategy: st.id })}
            >
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', width: '100%' }}>
                <span className="card-title-row">
                  <KineticIcon name={st.icon} size={22} active={active} />
                  <strong style={{ fontSize: 14.5 }}>{st.label}</strong>
                </span>
                <span className={`badge ${active ? 'accent' : ''}`}>{active ? '当前方案' : '使用'}</span>
              </div>
              <span className="card-hint" style={{ fontSize: 11.5, lineHeight: 1.45 }}>{st.desc}</span>
            </button>
          );
        })}
      </div>

      {/* Mapping & Hysteresis + App Rules (stretched evenly!) */}
      <div className="grid-2" style={{ alignItems: 'stretch' }}>
        <div className="glass-card">
          <h2 className="card-title" style={{ fontSize: 14.5, marginBottom: 8 }}>供电映射与热滞后参数</h2>
          <div className="setting-row">
            <span className="setting-row-title">插电默认模式 (AC)</span>
            <select
              className="xis-select"
              value={config.acDefaultMode}
              onChange={(e) => onUpdateConfig({ ...config, acDefaultMode: e.target.value as ControlModeId })}
            >
              {(Object.keys(MODE_META) as ControlModeId[]).map((m) => (
                <option key={m} value={m}>{MODE_META[m].label}</option>
              ))}
            </select>
          </div>
          <div className="setting-row">
            <span className="setting-row-title">离电默认模式 (DC)</span>
            <select
              className="xis-select"
              value={config.dcDefaultMode}
              onChange={(e) => onUpdateConfig({ ...config, dcDefaultMode: e.target.value as ControlModeId })}
            >
              {(Object.keys(MODE_META) as ControlModeId[]).map((m) => (
                <option key={m} value={m}>{MODE_META[m].label}</option>
              ))}
            </select>
          </div>
          <div className="setting-row">
            <div className="setting-row-copy">
              <span className="setting-row-title">锁屏自动静音</span>
              <span className="setting-row-desc">Windows 锁屏后自动回落静音办公档</span>
            </div>
            <button type="button" className={`toggle ${lockQuiet ? 'on' : ''}`} onClick={() => setLockQuiet((v) => !v)} />
          </div>

          <ProSlider
            label="升温触发阈值"
            value={config.thermal.highTempC}
            min={65}
            max={95}
            step={1}
            unit="°C"
            recommended={82}
            onChange={(v) => onUpdateConfig({ ...config, thermal: { ...config.thermal, highTempC: v } })}
          />
          <ProSlider
            label="降温回落阈值"
            value={config.thermal.lowTempC}
            min={45}
            max={80}
            step={1}
            unit="°C"
            recommended={68}
            onChange={(v) => onUpdateConfig({ ...config, thermal: { ...config.thermal, lowTempC: v } })}
          />
          <ProSlider
            label="防抖驻留时间"
            value={config.thermal.dwellSecs}
            min={2}
            max={20}
            step={1}
            unit="s"
            recommended={6}
            onChange={(v) => onUpdateConfig({ ...config, thermal: { ...config.thermal, dwellSecs: v } })}
          />
        </div>

        <div className="glass-card" style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 12 }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <h2 className="card-title" style={{ fontSize: 15 }}>前台应用白名单规则</h2>
            <span className="badge ok">已启用 {config.appRules.filter((r) => r.enabled).length} 条</span>
          </div>
          <div style={{ display: 'flex', gap: 8 }}>
            <input
              type="text"
              className="xis-input"
              placeholder="例如: Blender.exe"
              value={newExe}
              onChange={(e) => setNewExe(e.target.value)}
              style={{ flex: 1, minWidth: 0 }}
            />
            <select className="xis-select" value={newMode} onChange={(e) => setNewMode(e.target.value as ControlModeId)} style={{ minWidth: 106 }}>
              {(Object.keys(MODE_META) as ControlModeId[]).map((m) => (
                <option key={m} value={m}>{MODE_META[m].label}</option>
              ))}
            </select>
            <button type="button" className="btn btn-accent" onClick={addRule}>添加</button>
          </div>

          <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
            {config.appRules.map((rule, idx) => (
              <div key={`${rule.exeName}-${idx}`} className="well" style={{ padding: '9px 12px', display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8 }}>
                <button
                  type="button"
                  onClick={() => {
                    const next = config.appRules.map((r, i) => (i === idx ? { ...r, enabled: !r.enabled } : r));
                    onUpdateConfig({ ...config, appRules: next });
                  }}
                  style={{ display: 'inline-flex', alignItems: 'center', gap: 10, background: 'transparent', border: 'none', padding: 0, cursor: 'pointer', color: '#fff' }}
                >
                  <span className={`xis-checkbox ${rule.enabled ? 'checked' : ''}`}>
                    {rule.enabled && (
                      <svg width="11" height="11" viewBox="0 0 12 12" fill="none">
                        <path d="M2.2 6.2L4.8 8.8L9.8 3.4" stroke="#ffffff" strokeWidth="2.1" strokeLinecap="round" strokeLinejoin="round" />
                      </svg>
                    )}
                  </span>
                  <span style={{ fontFamily: 'var(--font-mono)', fontSize: 12 }}>{rule.exeName}</span>
                </button>
                <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                  <span className="badge accent">{MODE_META[rule.targetMode].label}</span>
                  <button
                    type="button"
                    className="btn btn-sm"
                    onClick={() => onUpdateConfig({ ...config, appRules: config.appRules.filter((_, i) => i !== idx) })}
                  >
                    删除
                  </button>
                </div>
              </div>
            ))}
          </div>

          {/* 1-Click Popular App Preset Chips */}
          <div style={{ display: 'flex', flexDirection: 'column', gap: 6, marginTop: 4 }}>
            <span className="card-hint">快捷添加常见应用</span>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
              {([
                ['BlackMythWukong.exe', 'turbo'],
                ['Blender.exe', 'turbo'],
                ['PremierePro.exe', 'gaming'],
                ['LeagueClient.exe', 'gaming'],
              ] as Array<[string, ControlModeId]>).map(([exe, mode]) => {
                const exists = config.appRules.some((r) => r.exeName.toLowerCase() === exe.toLowerCase());
                return (
                  <button
                    key={exe}
                    type="button"
                    className="btn btn-sm"
                    disabled={exists}
                    style={{ opacity: exists ? 0.42 : 1 }}
                    onClick={() => onUpdateConfig({ ...config, appRules: [...config.appRules, { exeName: exe, targetMode: mode, enabled: true }] })}
                  >
                    + {exe.replace('.exe', '')}
                  </button>
                );
              })}
            </div>
          </div>
          </div>

          <div className="well" style={{ padding: '9px 12px', display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 11.5, color: 'var(--text-secondary)' }}>
            <span><span className="status-dot" />前台进程监听器就绪</span>
            <span>匹配优先级 #4</span>
          </div>
        </div>
      </div>

      {/* 8-Level Arbitration Priority Stack */}
      <div className="glass-card">
        <div className="card-head" style={{ marginBottom: 10 }}>
          <h2 className="card-title" style={{ fontSize: 14.5 }}>8 级仲裁优先级栈</h2>
          <span className="card-hint">编号越小优先级越高，严格避免规则冲突振荡</span>
        </div>
        <div className="arb-stack">
          {ARB_PRIORITY.map((item, i) => (
            <div key={item} className="arb-chip">
              <span className="arb-rank">{i + 1}</span>
              <span>{item}</span>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
