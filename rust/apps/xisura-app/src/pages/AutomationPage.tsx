import { useState } from 'react';
import { KineticIcon } from '../components/KineticIcon';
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
  onUpdateConfig: (next: AutomationConfig) => void;
  onReleaseOverride: () => void;
}

const STRATEGIES: Array<{ id: AutomationStrategy; name: string; sub: string; desc: string; recommended?: boolean }> = [
  { id: 'quietFirst', name: '安静优先', sub: '低噪、慢切换', desc: '优先控制噪声，适合日常办公与轻度使用' },
  { id: 'balanced', name: '均衡自适应', sub: '兼顾性能与噪声', desc: '根据负载与应用状态智能切换，平衡体验', recommended: true },
  { id: 'performanceFirst', name: '响应优先', sub: '快速响应、较少等待', desc: '更快切换到高性能，适合游戏与高负载场景' },
];

/**
 * 1:1 AutomationWorkspaceV2.xaml (1380px, padding 30px 18px 28px):
 * - Header (126px): title + 218×52 status badge + 恢复推荐 + 保存方案
 * - Card 1: 当前判定 (min-height 208px, 8-column strip 197:47:194:284:91:91:92:107)
 * - Card 2: 调度策略 (min-height 226px, 3 radio cards min-height 129px)
 * - Row 3: 1fr (目标映射 min-height 316) | 1fr (触发条件 min-height 316, fits completely!)
 */
export function AutomationPage({
  config,
  status,
  activeMode,
  telemetry,
  onUpdateConfig,
  onReleaseOverride,
}: AutomationPageProps) {
  const [powerScope, setPowerScope] = useState<'ac' | 'dc'>('ac');
  const [showDetails, setShowDetails] = useState(false);
  const [editingConditions, setEditingConditions] = useState(false);
  const [rulesExpanded, setRulesExpanded] = useState(false);
  const [upTemp, setUpTemp] = useState(82);
  const [downTemp, setDownTemp] = useState(68);
  const [gameGpuLoad, setGameGpuLoad] = useState(45);
  const [returnLoad, setReturnLoad] = useState(20);
  const [holdSec, setHoldSec] = useState(6);
  const [newExe, setNewExe] = useState('');
  const [newExeMode, setNewExeMode] = useState<ControlModeId>('gaming');
  const [mapping, setMapping] = useState<Record<'ac' | 'dc', Record<'office' | 'game' | 'turbo', ControlModeId>>>({
    ac: { office: 'office', game: 'gaming', turbo: 'turbo' },
    dc: { office: 'office', game: 'office', turbo: 'gaming' },
  });

  const curMeta = MODE_META[activeMode];
  const candidateMode = status.enabled ? activeMode : activeMode;
  const candMeta = MODE_META[candidateMode];

  const handleRestoreDefaults = () => {
    setUpTemp(82);
    setDownTemp(68);
    setGameGpuLoad(45);
    setReturnLoad(20);
    setHoldSec(6);
    setMapping({
      ac: { office: 'office', game: 'gaming', turbo: 'turbo' },
      dc: { office: 'office', game: 'office', turbo: 'gaming' },
    });
    onUpdateConfig({ ...config, strategy: 'balanced' });
  };

  const handleAddRule = () => {
    const trimmed = newExe.trim();
    if (!trimmed) return;
    const exeName = trimmed.toLowerCase().endsWith('.exe') ? trimmed : `${trimmed}.exe`;
    if (config.appRules.some((r) => r.exeName.toLowerCase() === exeName.toLowerCase())) return;
    onUpdateConfig({
      ...config,
      appRules: [...config.appRules, { exeName, targetMode: newExeMode, enabled: true }],
    });
    setNewExe('');
  };

  const handleToggleRule = (exeName: string) => {
    onUpdateConfig({
      ...config,
      appRules: config.appRules.map((r) => (r.exeName === exeName ? { ...r, enabled: !r.enabled } : r)),
    });
  };

  const handleDeleteRule = (exeName: string) => {
    onUpdateConfig({
      ...config,
      appRules: config.appRules.filter((r) => r.exeName !== exeName),
    });
  };

  return (
    <div style={{ width: '100%', padding: '30px 18px 28px', display: 'flex', flexDirection: 'column', gap: 16 }}>
      {/* Header (126px) */}
      <div style={{ height: 126, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 16 }}>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
          <h1 style={{ margin: 0, fontSize: 32, fontWeight: 600, color: '#F8FBFF' }}>自动调度</h1>
          <p style={{ margin: 0, fontSize: 14, color: 'rgba(229,233,240,0.72)' }}>按负载、电源与应用状态选择已保存的模式预设</p>
        </div>

        <div style={{ display: 'flex', alignItems: 'center', gap: 14 }}>
          <button
            type="button"
            onClick={() => onUpdateConfig({ ...config, enabled: !config.enabled })}
            style={{
              width: 218,
              height: 52,
              borderRadius: 10,
              background: 'rgba(18, 22, 32, 0.76)',
              border: `1px solid ${config.enabled ? 'var(--accent)' : 'rgba(255,255,255,0.2)'}`,
              color: config.enabled ? '#fff' : 'rgba(229,233,240,0.72)',
              display: 'inline-flex',
              alignItems: 'center',
              justifyContent: 'center',
              gap: 8,
              fontSize: 13.5,
              fontWeight: 560,
              cursor: 'pointer',
            }}
          >
            <span style={{ width: 8, height: 8, borderRadius: '50%', background: config.enabled ? '#34d399' : '#f59e0b' }} />
            {config.enabled ? '自动调度运行中' : '自动调度已关闭'}
          </button>

          <button type="button" className="btn" style={{ height: 52, padding: '0 20px', borderRadius: 12, fontSize: 14.5 }} onClick={handleRestoreDefaults}>
            恢复推荐
          </button>

          <button
            type="button"
            className="btn btn-accent"
            style={{ height: 52, padding: '0 22px', borderRadius: 12, fontSize: 14.5 }}
            onClick={() => onUpdateConfig({ ...config })}
          >
            保存方案
          </button>
        </div>
      </div>

      {/* Card 1: 当前判定 (min-height 208px, 8-column strip) */}
      <div className="glass-card" style={{ minHeight: 208, padding: 18, borderRadius: 16, display: 'flex', flexDirection: 'column', gap: 20 }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
          <span style={{ fontSize: 22, fontWeight: 600, color: '#fff' }}>当前判定</span>
          <button
            type="button"
            onClick={() => setShowDetails((v) => !v)}
            style={{ background: 'transparent', border: 'none', color: 'rgba(229,233,240,0.72)', fontSize: 13, cursor: 'pointer' }}
          >
            {showDetails ? '收起依据  ⌃' : '查看依据  ⌄'}
          </button>
        </div>

        <div
          style={{
            display: 'grid',
            gridTemplateColumns: '197fr 47fr 194fr 284fr 91fr 91fr 92fr 107fr',
            columnGap: 10,
            height: 116,
            alignItems: 'stretch',
          }}
        >
          {/* Current Mode */}
          <div style={{ borderRadius: 11, background: 'rgba(11,14,22,0.78)', border: '1.5px solid rgba(255,255,255,0.16)', padding: '12px 16px', display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 6 }}>
            <span style={{ fontSize: 14, color: 'rgba(229,233,240,0.72)' }}>当前模式</span>
            <strong style={{ fontSize: 22, fontWeight: 600 }}>{curMeta.label}</strong>
            <span style={{ fontSize: 12.5, color: 'rgba(229,233,240,0.62)' }}>以服务状态为准</span>
          </div>

          {/* Arrow */}
          <div style={{ display: 'grid', placeItems: 'center' }}>
            <img src="./Automation/DecisionArrow.png" alt="" width={36} height={34} style={{ objectFit: 'contain' }} />
          </div>

          {/* Candidate Mode */}
          <div style={{ borderRadius: 11, background: 'rgba(11,14,22,0.78)', border: '1.5px solid var(--accent)', padding: '12px 16px', display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 6 }}>
            <span style={{ fontSize: 14, color: 'rgba(229,233,240,0.72)' }}>候选模式</span>
            <strong style={{ fontSize: 22, fontWeight: 600 }}>{candMeta.label}</strong>
            <span style={{ fontSize: 12.5, color: 'rgba(229,233,240,0.62)' }}>
              {status.manualOverrideActive ? '手动锁定中' : status.enabled ? '实时判定中' : '等待开启自动'}
            </span>
          </div>

          {/* Reason */}
          <div style={{ borderRadius: 11, background: 'rgba(11,14,22,0.78)', border: '1.5px solid rgba(255,255,255,0.16)', padding: '12px 16px', display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 6 }}>
            <span style={{ fontSize: 14, color: 'rgba(229,233,240,0.72)' }}>判定原因</span>
            <strong style={{ fontSize: 17, fontWeight: 600 }}>
              {status.manualOverrideActive ? '手动切换保护中' : status.enabled ? '负载平稳 · 维持当前档位' : '首页未开启自动'}
            </strong>
            <span style={{ fontSize: 12.5, color: 'rgba(229,233,240,0.62)' }}>负载与应用状态作为判定依据</span>
          </div>

          {/* Power */}
          <div style={{ borderRadius: 11, background: 'rgba(11,14,22,0.78)', border: '1.5px solid rgba(255,255,255,0.16)', display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 6, padding: '8px 4px' }}>
            <img src="./Automation/DecisionPower.png" alt="" width={34} height={36} style={{ objectFit: 'contain' }} />
            <strong style={{ fontSize: 14 }}>{telemetry.acPowerConnected ? '交流电' : '电池'}</strong>
          </div>

          {/* CPU */}
          <div style={{ borderRadius: 11, background: 'rgba(11,14,22,0.78)', border: '1.5px solid rgba(255,255,255,0.16)', display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 2, padding: '8px 4px' }} className="tabular">
            <img src="./Automation/DecisionCpu.png" alt="" width={34} height={36} style={{ objectFit: 'contain' }} />
            <span style={{ fontSize: 12.5, color: 'rgba(229,233,240,0.72)' }}>CPU</span>
            <strong style={{ fontSize: 16.5 }}>{telemetry.cpuUsagePercent != null ? `${telemetry.cpuUsagePercent.toFixed(0)}%` : '--'}</strong>
          </div>

          {/* GPU */}
          <div style={{ borderRadius: 11, background: 'rgba(11,14,22,0.78)', border: '1.5px solid rgba(255,255,255,0.16)', display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 2, padding: '8px 4px' }} className="tabular">
            <img src="./Automation/DecisionGpu.png" alt="" width={34} height={36} style={{ objectFit: 'contain' }} />
            <span style={{ fontSize: 12.5, color: 'rgba(229,233,240,0.72)' }}>GPU</span>
            <strong style={{ fontSize: 16.5 }}>{telemetry.gpuUsagePercent != null ? `${telemetry.gpuUsagePercent.toFixed(0)}%` : '--'}</strong>
          </div>

          {/* Thermal */}
          <div style={{ borderRadius: 11, background: 'rgba(11,14,22,0.78)', border: '1.5px solid rgba(255,255,255,0.16)', display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 2, padding: '8px 4px' }} className="tabular">
            <img src="./Automation/DecisionThermal.png" alt="" width={34} height={36} style={{ objectFit: 'contain' }} />
            <span style={{ fontSize: 12.5, color: 'rgba(229,233,240,0.72)' }}>EMA 温度</span>
            <strong style={{ fontSize: 16.5 }}>{telemetry.cpuTempC != null ? `${telemetry.cpuTempC.toFixed(0)}°C` : '--'}</strong>
          </div>
        </div>

        <div className={`collapsible-grid ${showDetails ? 'open' : ''}`}>
          <div className="collapsible-inner">
            <div style={{ fontSize: 12.5, color: 'rgba(229,233,240,0.72)', borderTop: '1px solid rgba(255,255,255,0.1)', paddingTop: 12, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <span>传感器与目标预设在验证后参与自动判定；GPU ≥ {gameGpuLoad}% 进游戏，CPU ≥ {upTemp}°C 进狂飙，双核 &lt; {returnLoad}% 且温度 &lt; {downTemp}°C 回办公，防抖驻留 {holdSec}s。</span>
              {status.manualOverrideActive && (
                <button type="button" className="btn btn-sm" onClick={onReleaseOverride}>解除手动锁定</button>
              )}
            </div>
          </div>
        </div>
      </div>

      {/* Card 2: 调度策略 (min-height 226px, 3 radio cards) */}
      <div className="glass-card" style={{ minHeight: 226, padding: 18, borderRadius: 16, display: 'flex', flexDirection: 'column', gap: 16 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 20 }}>
          <span style={{ fontSize: 22, fontWeight: 600, color: '#fff' }}>调度策略</span>
          <span style={{ fontSize: 15, color: 'rgba(229,233,240,0.72)' }}>选择自动调度的总体策略，不同策略在性能、噪声与切换时机上有所侧重。</span>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 14 }}>
          {STRATEGIES.map((s) => {
            const active = config.strategy === s.id;
            return (
              <button
                key={s.id}
                type="button"
                onClick={() => onUpdateConfig({ ...config, strategy: s.id })}
                style={{
                  minHeight: 132,
                  padding: '18px 20px',
                  borderRadius: 12,
                  background: active ? 'rgba(var(--accent-rgb), 0.14)' : 'rgba(11,14,22,0.74)',
                  border: `1px solid ${active ? 'var(--accent)' : 'rgba(255,255,255,0.16)'}`,
                  color: '#fff',
                  textAlign: 'left',
                  cursor: 'pointer',
                  display: 'grid',
                  gridTemplateColumns: '24px 52px 1fr',
                  gridTemplateRows: '62px 1fr',
                  columnGap: 16,
                  rowGap: 10,
                  transition: 'border-color 0.2s ease, background 0.2s ease',
                }}
              >
                <span className={`xis-radio ${active ? 'checked' : ''}`} style={{ marginTop: 6 }}>
                  <span className="xis-radio-dot" />
                </span>
                <span style={{ display: 'grid', placeItems: 'center' }}>
                  <KineticIcon
                    name={s.id === 'quietFirst' ? 'strategy-quiet' : s.id === 'balanced' ? 'strategy-balanced' : 'strategy-response'}
                    size={44}
                    active={active}
                  />
                </span>
                <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 5 }}>
                  <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10 }}>
                    <span style={{ fontSize: 20, fontWeight: 600 }}>{s.name}</span>
                    {s.recommended && (
                      <span style={{ fontSize: 12.5, padding: '1px 7px', borderRadius: 5, border: '1px solid var(--accent)', background: 'rgba(18,22,32,0.8)', color: '#fff' }}>
                        推荐
                      </span>
                    )}
                  </div>
                  <span style={{ fontSize: 15, color: 'rgba(229,233,240,0.72)' }}>{s.sub}</span>
                </div>
                <span style={{ gridColumn: '2 / 4', fontSize: 13.5, color: 'rgba(229,233,240,0.68)', alignSelf: 'end' }}>
                  {s.desc}
                </span>
              </button>
            );
          })}
        </div>
      </div>

      {/* Row 3: 1fr (目标映射) | 1fr (触发条件) — fits cleanly inside 1045px! */}
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 16, alignItems: 'start' }}>
        {/* Left: 目标映射 */}
        <div className="glass-card" style={{ padding: 18, borderRadius: 16, minHeight: 316, display: 'flex', flexDirection: 'column', gap: 8 }}>
          <div style={{ height: 62, display: 'flex', flexDirection: 'column', justifyContent: 'space-between' }}>
            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
              <span style={{ fontSize: 22, fontWeight: 600, color: '#fff' }}>目标映射</span>
              <div style={{ display: 'inline-flex', gap: 6 }}>
                <button
                  type="button"
                  className={`btn btn-sm ${powerScope === 'ac' ? 'btn-accent' : ''}`}
                  style={{ height: 30, borderRadius: 8 }}
                  onClick={() => setPowerScope('ac')}
                >
                  交流电
                </button>
                <button
                  type="button"
                  className={`btn btn-sm ${powerScope === 'dc' ? 'btn-accent' : ''}`}
                  style={{ height: 30, borderRadius: 8 }}
                  onClick={() => setPowerScope('dc')}
                >
                  电池
                </button>
              </div>
            </div>
            <span style={{ fontSize: 14.5, color: 'rgba(229,233,240,0.72)' }}>为不同使用场景选择要切换的目标模式预设。</span>
          </div>

          {([
            ['office', '办公', './Automation/TargetOffice.png', '已引用', true],
            ['game', '游戏', './Automation/TargetGame.png', '已引用', true],
            ['turbo', '狂飙', './Automation/TargetTurbo.png', '热条件待验证', false],
          ] as const).map(([key, label, iconSrc, badgeText, ok]) => (
            <div key={key} style={{ display: 'grid', gridTemplateColumns: '1fr 160px', gap: 20, height: 64, alignItems: 'center' }}>
              <div style={{ display: 'grid', gridTemplateColumns: '42px 66px 1fr', gap: 10, alignItems: 'center' }}>
                <img src={iconSrc} alt="" width={40} height={34} style={{ objectFit: 'contain' }} />
                <span style={{ fontSize: 17, fontWeight: 600 }}>{label}</span>
                <select
                  className="xis-select"
                  style={{ height: 46, borderRadius: 10, fontSize: 15 }}
                  value={mapping[powerScope][key]}
                  onChange={(e) =>
                    setMapping((prev) => ({
                      ...prev,
                      [powerScope]: { ...prev[powerScope], [key]: e.target.value as ControlModeId },
                    }))
                  }
                >
                  {(Object.keys(MODE_META) as ControlModeId[]).map((mid) => (
                    <option key={mid} value={mid}>{MODE_META[mid].label}</option>
                  ))}
                </select>
              </div>

              <div
                style={{
                  height: 46,
                  borderRadius: 9,
                  background: ok ? 'rgba(11,14,22,0.78)' : 'rgba(18,22,32,0.68)',
                  border: '1px solid rgba(255,255,255,0.16)',
                  padding: '0 12px',
                  display: 'flex',
                  alignItems: 'center',
                  gap: 9,
                  fontSize: ok ? 15 : 13.5,
                  color: ok ? '#68B87D' : 'rgba(229,233,240,0.72)',
                }}
              >
                {ok ? (
                  <span
                    style={{
                      width: 18,
                      height: 18,
                      borderRadius: '50%',
                      background: '#68B87D',
                      color: '#18271B',
                      fontSize: 11,
                      fontWeight: 700,
                      display: 'grid',
                      placeItems: 'center',
                      flexShrink: 0,
                    }}
                  >
                    ✓
                  </span>
                ) : (
                  <img src="./Automation/InlineInfo.png" alt="" width={22} height={22} style={{ objectFit: 'contain', flexShrink: 0 }} />
                )}
                <span>{badgeText}</span>
              </div>
            </div>
          ))}
        </div>

        {/* Right: 触发条件 (clean summary rows + expandable 编辑条件!) */}
        <div className="glass-card" style={{ padding: 18, borderRadius: 16, minHeight: 316, display: 'flex', flexDirection: 'column', gap: 10 }}>
          <div style={{ height: 62, display: 'flex', alignItems: 'flex-start', justifyContent: 'space-between', gap: 12 }}>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
              <span style={{ fontSize: 22, fontWeight: 600, color: '#fff' }}>触发条件</span>
              <span style={{ fontSize: 14.5, color: 'rgba(229,233,240,0.72)' }}>满足以下条件时，评估对应的目标模式。</span>
            </div>
            <button
              type="button"
              className={`btn ${editingConditions ? 'btn-accent' : ''}`}
              style={{ height: 48, padding: '0 20px', borderRadius: 12, fontSize: 14 }}
              onClick={() => setEditingConditions((v) => !v)}
            >
              {editingConditions ? '完成编辑' : '编辑条件'}
            </button>
          </div>

          <div className={`collapsible-grid ${editingConditions ? 'open' : ''}`}>
            <div className="collapsible-inner" style={{ display: 'flex', flexDirection: 'column', gap: 10, paddingBottom: 4 }}>
              <ProSlider compact label="游戏触发 GPU 负载" value={gameGpuLoad} min={15} max={90} step={5} unit="%" recommended={45} onChange={setGameGpuLoad} />
              <ProSlider compact label="狂飙升温触发阈值" value={upTemp} min={65} max={95} step={1} unit="°C" recommended={82} onChange={setUpTemp} />
              <ProSlider compact label="降温回落阈值" value={downTemp} min={45} max={80} step={1} unit="°C" recommended={68} onChange={setDownTemp} />
              <ProSlider compact label="回到办公负载上限" value={returnLoad} min={5} max={50} step={5} unit="%" recommended={20} onChange={setReturnLoad} />
              <ProSlider compact label="防抖驻留时间" value={holdSec} min={2} max={20} step={1} unit="s" recommended={6} onChange={setHoldSec} />
            </div>
          </div>

          <div className={`collapsible-grid ${!editingConditions ? 'open' : ''}`}>
            <div className="collapsible-inner" style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              {(() => {
                const cycleVal = (cur: number, min: number, max: number, step: number, back: boolean) => {
                  if (back) return cur - step < min ? max : cur - step;
                  return cur + step > max ? min : cur + step;
                };
                const inlineChip = (text: string, onStep: (back: boolean) => void) => (
                  <button
                    type="button"
                    className="tabular"
                    title="点击步进调节（Shift+点击减小）"
                    onClick={(e) => onStep(e.shiftKey)}
                    style={{
                      display: 'inline-flex',
                      alignItems: 'center',
                      padding: '1px 8px',
                      margin: '0 3px',
                      borderRadius: 6,
                      border: '1px solid rgba(var(--accent-rgb), 0.55)',
                      background: 'rgba(var(--accent-rgb), 0.18)',
                      color: '#FFFFFF',
                      fontSize: 13.5,
                      fontWeight: 660,
                      cursor: 'default',
                      verticalAlign: 'baseline',
                      transition: 'background 140ms ease, border-color 140ms ease',
                    }}
                  >
                    {text}
                  </button>
                );

                return (
                  <>
                    <div style={{ minHeight: 48, padding: '6px 12px', borderRadius: 10, background: 'rgba(18,22,32,0.68)', border: '1px solid rgba(255,255,255,0.14)', display: 'grid', gridTemplateColumns: '36px 96px 1fr', gap: 12, alignItems: 'center' }}>
                      <img src="./Automation/TargetGame.png" alt="" width={36} height={30} style={{ objectFit: 'contain' }} />
                      <span style={{ fontSize: 16.5, fontWeight: 600 }}>进入游戏</span>
                      <span style={{ fontSize: 14, color: 'rgba(229,233,240,0.82)', display: 'flex', flexWrap: 'wrap', alignItems: 'center', rowGap: 4 }}>
                        GPU ≥ {inlineChip(`${gameGpuLoad}%`, (b) => setGameGpuLoad((v) => cycleVal(v, 15, 90, 5, b)))} 或温度 ≥ {inlineChip(`${downTemp}°C`, (b) => setDownTemp((v) => cycleVal(v, 45, 80, 2, b)))} 持续 {inlineChip(`${holdSec}s`, (b) => setHoldSec((v) => cycleVal(v, 2, 20, 2, b)))}
                      </span>
                    </div>
                    <div style={{ minHeight: 48, padding: '6px 12px', borderRadius: 10, background: 'rgba(18,22,32,0.68)', border: '1px solid rgba(255,255,255,0.14)', display: 'grid', gridTemplateColumns: '36px 96px 1fr', gap: 12, alignItems: 'center' }}>
                      <img src="./Automation/TargetTurbo.png" alt="" width={36} height={30} style={{ objectFit: 'contain' }} />
                      <span style={{ fontSize: 16.5, fontWeight: 600 }}>进入狂飙</span>
                      <span style={{ fontSize: 14, color: 'rgba(229,233,240,0.82)', display: 'flex', flexWrap: 'wrap', alignItems: 'center', rowGap: 4 }}>
                        CPU ≥ {inlineChip(`${upTemp}°C`, (b) => setUpTemp((v) => cycleVal(v, 65, 95, 2, b)))} 且交流电供电持续 {inlineChip(`${holdSec}s`, (b) => setHoldSec((v) => cycleVal(v, 2, 20, 2, b)))}
                      </span>
                    </div>
                    <div style={{ minHeight: 48, padding: '6px 12px', borderRadius: 10, background: 'rgba(18,22,32,0.68)', border: '1px solid rgba(255,255,255,0.14)', display: 'grid', gridTemplateColumns: '36px 96px 1fr', gap: 12, alignItems: 'center' }}>
                      <img src="./Automation/ConditionReturn.png" alt="" width={34} height={34} style={{ objectFit: 'contain' }} />
                      <span style={{ fontSize: 16.5, fontWeight: 600 }}>回到办公</span>
                      <span style={{ fontSize: 14, color: 'rgba(229,233,240,0.82)', display: 'flex', flexWrap: 'wrap', alignItems: 'center', rowGap: 4 }}>
                        双核心负载低于 {inlineChip(`${returnLoad}%`, (b) => setReturnLoad((v) => cycleVal(v, 5, 50, 5, b)))} 且温度 &lt; {inlineChip(`${downTemp}°C`, (b) => setDownTemp((v) => cycleVal(v, 45, 80, 2, b)))}
                      </span>
                    </div>
                  </>
                );
              })()}
            </div>
          </div>

          <button
            type="button"
            className="btn"
            style={{ width: '100%', height: 48, borderRadius: 10, padding: '0 14px', justifyContent: 'space-between', fontSize: 16 }}
            onClick={() => setRulesExpanded((v) => !v)}
          >
            <span style={{ display: 'inline-flex', alignItems: 'center', gap: 12 }}>
              <img src="./Automation/RulesDocument.png" alt="" width={26} height={28} style={{ objectFit: 'contain' }} />
              应用规则与决策记录
            </span>
            <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: 14, color: 'rgba(229,233,240,0.72)' }}>
              {rulesExpanded ? '收起' : '展开'}
              <img src="./Automation/SelectorChevron.png" alt="" width={20} height={18} style={{ objectFit: 'contain', transform: rulesExpanded ? 'rotate(180deg)' : 'none', transition: 'transform 0.24s cubic-bezier(0.22,1,0.36,1)' }} />
            </span>
          </button>

          <div className={`collapsible-grid ${rulesExpanded ? 'open' : ''}`}>
            <div className="collapsible-inner" style={{ display: 'flex', flexDirection: 'column', gap: 8, paddingTop: 4 }}>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 104px auto', gap: 8, alignItems: 'center' }}>
                <input
                  type="text"
                  className="perf-value-box-v2"
                  style={{ width: '100%', height: 34, fontSize: 12.5, fontWeight: 400, textAlign: 'left', padding: '0 10px' }}
                  placeholder="输入进程名，如 game.exe"
                  value={newExe}
                  onChange={(e) => setNewExe(e.target.value)}
                  onKeyDown={(e) => { if (e.key === 'Enter') handleAddRule(); }}
                />
                <select
                  className="xis-select"
                  style={{ height: 34, borderRadius: 8, fontSize: 12.5 }}
                  value={newExeMode}
                  onChange={(e) => setNewExeMode(e.target.value as ControlModeId)}
                >
                  {(Object.keys(MODE_META) as ControlModeId[]).map((mid) => (
                    <option key={mid} value={mid}>{MODE_META[mid].label}</option>
                  ))}
                </select>
                <button type="button" className="btn btn-sm btn-accent" style={{ height: 34 }} onClick={handleAddRule}>
                  ＋ 添加
                </button>
              </div>
              {config.appRules.map((r) => {
                const targetMeta = MODE_META[r.targetMode];
                return (
                  <div
                    key={r.exeName}
                    style={{
                      display: 'flex',
                      justifyContent: 'space-between',
                      alignItems: 'center',
                      padding: '8px 12px',
                      borderRadius: 10,
                      background: 'rgba(18, 22, 32, 0.72)',
                      border: '1px solid rgba(255,255,255,0.12)',
                      opacity: r.enabled ? 1 : 0.55,
                      transition: 'opacity 180ms ease, border-color 180ms ease',
                    }}
                  >
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 1, minWidth: 0 }}>
                      <strong style={{ fontSize: 13, color: '#F8FBFF', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                        {r.exeName}
                      </strong>
                      <span style={{ fontSize: 11, fontWeight: 560, color: targetMeta.accent }}>
                        → {targetMeta.label}
                      </span>
                    </div>
                    <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10, flexShrink: 0 }}>
                      <button
                        type="button"
                        aria-label={`启用规则 ${r.exeName}`}
                        aria-pressed={r.enabled}
                        className={`toggle ${r.enabled ? 'on' : ''}`}
                        onClick={() => handleToggleRule(r.exeName)}
                      />
                      <button
                        type="button"
                        className="btn btn-sm"
                        style={{ height: 26, padding: '0 8px', fontSize: 11 }}
                        onClick={() => handleDeleteRule(r.exeName)}
                      >
                        删除
                      </button>
                    </div>
                  </div>
                );
              })}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
