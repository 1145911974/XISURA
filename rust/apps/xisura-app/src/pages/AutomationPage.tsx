import { useState } from 'react';
import {
  MODE_META,
  type AutomationConfig,
  type AutomationStatus,
  type AutomationStrategy,
  type ControlModeId,
} from '../types/contracts';
import { KineticIcon, type KineticIconName } from '../components/KineticIcon';

interface AutomationPageProps {
  config: AutomationConfig;
  status: AutomationStatus;
  onUpdateConfig: (next: AutomationConfig) => void;
  onReleaseOverride: () => void;
}

const STRATEGIES: Array<{ id: AutomationStrategy; label: string; desc: string; icon: KineticIconName }> = [
  { id: 'quietFirst', label: '静音优先', desc: '温和控温，优先低噪续航', icon: 'strategy-quiet' },
  { id: 'balanced', label: '均衡调度', desc: '日常办公与游戏智能切换', icon: 'strategy-balanced' },
  { id: 'performanceFirst', label: '性能优先', desc: '高负载快速进入狂飙释放', icon: 'strategy-perf' },
];

export function AutomationPage({
  config,
  status,
  onUpdateConfig,
  onReleaseOverride,
}: AutomationPageProps) {
  const [newExe, setNewExe] = useState('');
  const [newMode, setNewMode] = useState<ControlModeId>('gaming');

  const addRule = () => {
    const trimmed = newExe.trim();
    if (!trimmed) return;
    onUpdateConfig({
      ...config,
      appRules: [...config.appRules, { exeName: trimmed, targetMode: newMode, enabled: true }],
    });
    setNewExe('');
  };

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1 className="page-title">自动调度</h1>
          <p className="page-subtitle">EMA 平滑滤波 + 迟滞防抖（杜绝温度跳动与频繁切模式）</p>
        </div>
        <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
          {status.manualOverrideActive && (
            <button type="button" className="btn" onClick={onReleaseOverride}>
              解除手动锁定
            </button>
          )}
          <span className="card-hint">{config.enabled ? '调度运行中' : '已暂停'}</span>
          <button
            type="button"
            role="switch"
            aria-checked={config.enabled}
            className={`toggle ${config.enabled ? 'on' : ''}`}
            onClick={() => onUpdateConfig({ ...config, enabled: !config.enabled })}
          />
        </div>
      </div>

      {/* Live Decision Banner */}
      <section className="glass-card">
        <div className="grid-3">
          <div className="metric-tile">
            <div className="metric-tile-top"><span>当前仲裁结果</span></div>
            <div style={{ fontSize: 16, fontWeight: 650 }}>
              {status.lastDecision ? MODE_META[status.lastDecision.recommendedMode].label : '--'}
            </div>
            <div className="metric-sub">{status.lastDecision?.reason ?? '等待采样'}</div>
          </div>
          <div className="metric-tile">
            <div className="metric-tile-top"><span>EMA 平滑温度 (CPU / GPU)</span></div>
            <div style={{ fontSize: 18, fontWeight: 650, fontVariantNumeric: 'tabular-nums' }}>
              {status.lastDecision?.filteredCpuTempC?.toFixed(1) ?? '--'}° /{' '}
              {status.lastDecision?.filteredGpuTempC?.toFixed(1) ?? '--'}°
            </div>
            <div className="metric-sub">平滑系数 α = {config.thermal.emaAlpha}</div>
          </div>
          <div className="metric-tile">
            <div className="metric-tile-top"><span>控制优先级</span></div>
            <div style={{ fontSize: 13.5, fontWeight: 600 }}>
              {status.manualOverrideActive ? '手动锁定优先' : '规则 / 供电自动仲裁'}
            </div>
            <div className="metric-sub">迟滞区间 {config.thermal.lowTempC}°–{config.thermal.highTempC}°C</div>
          </div>
        </div>
      </section>

      {/* 3 Strategy Cards */}
      <section className="grid-3">
        {STRATEGIES.map((s) => {
          const active = config.strategy === s.id;
          return (
            <button
              key={s.id}
              type="button"
              className="glass-card"
              style={{
                cursor: 'pointer',
                textAlign: 'left',
                borderColor: active ? 'var(--accent-border)' : undefined,
                background: active ? 'rgba(var(--accent-rgb), 0.14)' : undefined,
              }}
              onClick={() => onUpdateConfig({ ...config, strategy: s.id })}
            >
              <div className="card-title-row" style={{ marginBottom: 6 }}>
                <KineticIcon name={s.icon} size={22} active={active} />
                <span className="card-title">{s.label}</span>
              </div>
              <div className="card-hint">{s.desc}</div>
            </button>
          );
        })}
      </section>

      {/* Power & App Rules */}
      <section className="glass-card">
        <div className="setting-row">
          <div className="setting-row-copy">
            <span className="setting-row-title">插电 / 电池默认模式</span>
            <span className="setting-row-desc">供电状态切换且未命中应用规则时生效</span>
          </div>
          <div style={{ display: 'flex', gap: 8 }}>
            <select
              className="xis-select"
              aria-label="插电默认模式"
              value={config.acDefaultMode}
              onChange={(e) => onUpdateConfig({ ...config, acDefaultMode: e.target.value as ControlModeId })}
            >
              {Object.entries(MODE_META).map(([k, v]) => (
                <option key={k} value={k}>插电 · {v.label}</option>
              ))}
            </select>
            <select
              className="xis-select"
              aria-label="电池默认模式"
              value={config.dcDefaultMode}
              onChange={(e) => onUpdateConfig({ ...config, dcDefaultMode: e.target.value as ControlModeId })}
            >
              {Object.entries(MODE_META).map(([k, v]) => (
                <option key={k} value={k}>电池 · {v.label}</option>
              ))}
            </select>
          </div>
        </div>

        <div className="card-head" style={{ marginTop: 14, marginBottom: 8 }}>
          <h2 className="card-title">前台应用联动规则</h2>
          <div style={{ display: 'flex', gap: 8 }}>
            <input
              className="xis-input"
              placeholder="例如: Game.exe"
              value={newExe}
              onChange={(e) => setNewExe(e.target.value)}
            />
            <select
              className="xis-select"
              value={newMode}
              onChange={(e) => setNewMode(e.target.value as ControlModeId)}
            >
              {Object.entries(MODE_META).map(([k, v]) => (
                <option key={k} value={k}>{v.label}</option>
              ))}
            </select>
            <button type="button" className="btn primary" onClick={addRule}>
              添加规则
            </button>
          </div>
        </div>

        {config.appRules.map((rule, idx) => (
          <div key={`${rule.exeName}-${idx}`} className="setting-row">
            <span style={{ fontFamily: 'var(--font-mono)', fontSize: 12.5 }}>{rule.exeName}</span>
            <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
              <span className="titlebar-tag">{MODE_META[rule.targetMode].label}</span>
              <button
                type="button"
                className="btn"
                onClick={() =>
                  onUpdateConfig({
                    ...config,
                    appRules: config.appRules.filter((_, i) => i !== idx),
                  })
                }
              >
                删除
              </button>
            </div>
          </div>
        ))}
      </section>
    </div>
  );
}
