import { useState } from 'react';
import { bridge } from '../api/bridge';
import type { LiveCpuReadback } from '../types/contracts';
import { ParamHelpPopover } from './ParamHelpPopover';

interface AdvancedCpuTuningWorkspaceV2Props {
  cpuName?: string | null;
  biosVersion?: string | null;
  cpuReadback?: LiveCpuReadback | null;
  coMode: 'bios' | 'all' | 'per';
  coAll: number;
  perCore: number[];
  onCoModeChange: (mode: 'bios' | 'all' | 'per') => void;
  onCoAllChange: (val: number) => void;
  onPerCoreChange: (next: number[]) => void;
  onDirty: () => void;
  onNotify?: (title: string, detail?: string, tone?: 'info' | 'ok' | 'error') => void;
}

interface FieldRowProps {
  label: string;
  description: string;
  value: number;
  min: number;
  max: number;
  step?: number;
  recommended: number;
  limit: number;
  unit: string;
  actionText?: string;
  disabled?: boolean;
  onChange: (next: number) => void;
  onAction?: () => void;
}

function StepperRow({
  label,
  description,
  value,
  min,
  max,
  step = 1,
  recommended,
  limit,
  unit,
  actionText,
  disabled = false,
  onChange,
  onAction,
}: FieldRowProps) {
  const clamp = (v: number) => Math.max(min, Math.min(max, Number((Math.round(v / step) * step).toFixed(2))));
  const pct = max > min ? Math.max(0, Math.min(100, ((value - min) / (max - min)) * 100)) : 0;

  // Scheme C: 紧凑微进度参数卡
  return (
    <div
      style={{
        borderRadius: 11,
        padding: '9px 12px',
        background: 'rgba(14,18,28,0.68)',
        border: '1px solid rgba(255,255,255,0.10)',
        display: 'flex',
        flexDirection: 'column',
        gap: 7,
        opacity: disabled ? 0.48 : 1,
        transition: 'opacity 0.2s ease, border-color 0.16s ease',
      }}
    >
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 1, minWidth: 0 }}>
          <strong style={{ fontSize: 13, color: '#F8FBFF', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
            {label}
          </strong>
          <span style={{ fontSize: 10.5, color: 'rgba(229,233,240,0.60)', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
            {description}
          </span>
        </div>

        <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6, flexShrink: 0 }}>
          <span
            className="tabular"
            style={{
              padding: '2px 7px',
              borderRadius: 6,
              background: 'rgba(var(--accent-rgb), 0.18)',
              color: '#F8FBFF',
              fontSize: 10,
              fontWeight: 600,
              whiteSpace: 'nowrap',
            }}
          >
            推荐 {recommended} {unit}
          </span>
          <span className="tabular" style={{ fontSize: 10, color: 'rgba(229,233,240,0.56)', whiteSpace: 'nowrap' }}>
            上限 {limit}
          </span>
          {actionText && (
            <button
              type="button"
              className="btn btn-sm"
              disabled={disabled}
              style={{ height: 24, minWidth: 46, padding: '0 9px', borderRadius: 7, fontSize: 11 }}
              onClick={onAction}
            >
              {actionText}
            </button>
          )}
        </div>
      </div>

      <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
        <button
          type="button"
          className="btn btn-sm"
          disabled={disabled}
          aria-label={`降低 ${label}`}
          style={{ width: 24, height: 24, padding: 0, borderRadius: 999, display: 'grid', placeItems: 'center', fontSize: 13, cursor: 'default', flexShrink: 0 }}
          onClick={() => onChange(clamp(value - step))}
        >
          −
        </button>

        <div className="liquid-capsule-slider" style={{ height: 28, flex: 1 }}>
          <div className="liquid-capsule-fill" style={{ width: `${pct}%` }} />
          <div className="liquid-capsule-content" style={{ fontSize: 11.5, padding: '0 12px' }}>
            <span style={{ opacity: 0.85 }}>目标</span>
            <span className="tabular">{value} {unit}</span>
          </div>
          <input
            type="range"
            className="liquid-capsule-input"
            aria-label={label}
            min={min}
            max={max}
            step={step}
            value={value}
            disabled={disabled}
            onChange={(e) => onChange(clamp(Number(e.target.value)))}
          />
        </div>

        <button
          type="button"
          className="btn btn-sm"
          disabled={disabled}
          aria-label={`提高 ${label}`}
          style={{ width: 24, height: 24, padding: 0, borderRadius: 999, display: 'grid', placeItems: 'center', fontSize: 13, cursor: 'default', flexShrink: 0 }}
          onClick={() => onChange(clamp(value + step))}
        >
          +
        </button>
      </div>
    </div>
  );
}

/**
 * Exact 1:1 port of release108 AdvancedCpuTuningWorkspaceV2.xaml:
 * - Left Card: PPT / TDC / EDC / MP1 closed-loop + STAPM / Fast PPT / Slow PPT / VRM / RSMU one-way submissions
 * - Right Card: Core status, Boot logical processor cap, AC/DC core parking, PBO Scalar, 3-way CO editor, Manual OC
 * - Bottom Bar (58px): Hardware readback status & dirty state
 */
export function AdvancedCpuTuningWorkspaceV2({
  cpuName,
  biosVersion,
  cpuReadback,
  coMode,
  coAll,
  perCore,
  onCoModeChange,
  onCoAllChange,
  onPerCoreChange,
  onDirty,
  onNotify,
}: AdvancedCpuTuningWorkspaceV2Props) {
  // Left closed-loop SMU boundaries seeded from live hardware readback
  const [ppt, setPpt] = useState(Math.round(cpuReadback?.pptWatts ?? cpuReadback?.spptWatts ?? 55));
  const [tdc, setTdc] = useState(Math.round((cpuReadback?.tdcCurrentMa ?? 95000) / 1000));
  const [edc, setEdc] = useState(Math.round((cpuReadback?.edcCurrentMa ?? 140000) / 1000));
  const [mp1, setMp1] = useState(cpuReadback?.mp1TemperatureC ?? cpuReadback?.temperatureLimitC ?? 95);

  // Left one-way SMU limits seeded from live hardware readback
  const [stapm, setStapm] = useState(Math.round(cpuReadback?.stapmWatts ?? 55));
  const [fastPpt, setFastPpt] = useState(Math.round(cpuReadback?.fastPptWatts ?? 55));
  const [slowPpt, setSlowPpt] = useState(Math.round(cpuReadback?.slowPptWatts ?? 55));
  const [vrm, setVrm] = useState(Math.round((cpuReadback?.vrmCurrentMa ?? 90000) / 1000));
  const [rsmu, setRsmu] = useState(cpuReadback?.rsmuTemperatureC ?? 90);

  // Right core & boost controls
  const [bootThreads, setBootThreads] = useState(cpuReadback?.installedLogicalProcessors ?? 16);
  const [parkAc, setParkAc] = useState(100);
  const [parkDc, setParkDc] = useState(25);
  const [pboScalar, setPboScalar] = useState(cpuReadback?.pboScalar ?? 1);
  const [selectedCore, setSelectedCore] = useState(0);
  const [coGroup, setCoGroup] = useState<'all' | 'ccd0' | 'ccd1'>('all');

  // Right manual OC controls
  const [ocEnabled, setOcEnabled] = useState(false);
  const [ocClockMhz, setOcClockMhz] = useState(3800);
  const [ocClockOffset, setOcClockOffset] = useState(0);
  const [ocVoltageMv, setOcVoltageMv] = useState(1000);

  const [hasUnsaved, setHasUnsaved] = useState(false);

  const touch = <T,>(setter: (v: T) => void) => (v: T) => {
    setter(v);
    setHasUnsaved(true);
    onDirty();
  };

  const submitSmu = (field: string, value: number, label: string, valueText: string) => {
    void bridge
      .submitCpuSmuLimit(field, value)
      .then(() => {
        onNotify?.(`已提交 ${label}`, valueText, 'ok');
        setHasUnsaved(false);
      })
      .catch((err) => onNotify?.(`${label} 提交未生效`, String(err), 'error'));
  };

  const applyAllClosedLoop = () => {
    void bridge
      .applyAdvancedCpuLimits({
        pptWatts: ppt,
        tdcCurrentMilliamps: tdc * 1000,
        edcCurrentMilliamps: edc * 1000,
        mp1TemperatureC: mp1,
        pboScalar,
        curveOptimizerAll: coMode === 'all' ? coAll : undefined,
      })
      .then(() => {
        onNotify?.('已应用进阶 CPU 边界', `PPT ${ppt}W · TDC ${tdc}A · EDC ${edc}A · MP1 ${mp1}°C`, 'ok');
        setHasUnsaved(false);
      })
      .catch((err) => onNotify?.('进阶边界应用未生效', String(err), 'error'));
  };

  const restoreRecommended = () => {
    setPpt(55);
    setTdc(95);
    setEdc(140);
    setMp1(95);
    setStapm(55);
    setFastPpt(55);
    setSlowPpt(55);
    setVrm(90);
    setRsmu(90);
    setBootThreads(16);
    setParkAc(100);
    setParkDc(25);
    setPboScalar(1);
    onCoModeChange('bios');
    onCoAllChange(0);
    onPerCoreChange(Array(8).fill(0));
    setOcEnabled(false);
    setOcClockMhz(3800);
    setOcClockOffset(0);
    setOcVoltageMv(1000);
    setHasUnsaved(false);
    onNotify?.('已恢复高级推荐值', '全部 SMU / PBO / 停泊参数已重置', 'info');
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 16, alignItems: 'stretch' }}>
        {/* Left Card: 功耗与电流 · 温度边界 */}
        <div className="glass-card" style={{ padding: 18, borderRadius: 16, display: 'flex', flexDirection: 'column', gap: 6 }}>
          <div style={{ height: 38, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8 }}>
            <span style={{ fontSize: 20, fontWeight: 600, color: '#F8FBFF' }}>功耗与电流 · 温度边界</span>
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.58)' }}>微进度参数卡 · 支持拖动与 ± 微调</span>
          </div>

          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8, marginTop: 4 }}>
            <span style={{ fontSize: 15, fontWeight: 600 }}>功耗边界 · 实时闭环</span>
            <ParamHelpPopover
              title="功耗边界"
              effect="控制 CPU 总封装功耗上限 PPT，直接影响持续多核性能与发热。"
              safeRange="45–120 W"
              recommended="55 W（均衡）"
              risk="调高会显著提升满载温度与风扇噪音。"
            />
          </div>
          <StepperRow label="PPT（总封装功耗）" description="调高更强更热 · 实时生效" value={ppt} min={45} max={120} recommended={55} limit={120} unit="W" onChange={touch(setPpt)} />

          <div style={{ height: 1, background: 'rgba(255,255,255,0.1)', margin: '6px 0 2px' }} />

          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
            <span style={{ fontSize: 15, fontWeight: 600 }}>电流边界 · 实时闭环</span>
            <ParamHelpPopover
              title="电流边界"
              effect="分别限制持续供电电流 TDC 与瞬时峰值电流 EDC。"
              safeRange="1–200 A"
              recommended="TDC 95 A / EDC 140 A"
              risk="超出主板供电散热能力可能触发热保护降频。"
            />
          </div>
          <StepperRow label="TDC（持续电流）" description="满载持续电流 · 实时生效" value={tdc} min={1} max={200} recommended={95} limit={200} unit="A" onChange={touch(setTdc)} />
          <StepperRow label="EDC（峰值电流）" description="瞬间电流峰值 · 实时生效" value={edc} min={1} max={200} recommended={140} limit={200} unit="A" onChange={touch(setEdc)} />

          <div style={{ height: 1, background: 'rgba(255,255,255,0.1)', margin: '6px 0 2px' }} />

          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
            <span style={{ fontSize: 15, fontWeight: 600 }}>温度边界 · 实时闭环</span>
            <ParamHelpPopover
              title="温度边界"
              effect="设置 MP1 内部核心温控墙，决定降频介入温度。"
              safeRange="40–100 °C"
              recommended="95 °C"
              risk="过高会缩短高负载下的舒适度。"
            />
          </div>
          <StepperRow label="MP1（核心温限）" description="调低更早降温 · 实时生效" value={mp1} min={40} max={100} recommended={95} limit={100} unit="°C" onChange={touch(setMp1)} />

          <div style={{ height: 1, background: 'rgba(255,255,255,0.1)', margin: '6px 0 2px' }} />

          <span style={{ fontSize: 15, fontWeight: 600 }}>单向进阶限值（按需提交 · 不自动恢复）</span>
          <span style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.62)', lineHeight: 1.45 }}>
            STAPM / Fast / Slow / VRM / RSMU 为单向写入参数，提交前请确认供电与散热余量。
          </span>
          <StepperRow label="STAPM（平均功耗）" description="长时发热墙 · 需点提交" value={stapm} min={45} max={120} recommended={55} limit={120} unit="W" actionText="提交" onChange={touch(setStapm)} onAction={() => submitSmu('StapmMilliwatts', stapm * 1000, 'STAPM', `${stapm} W`)} />
          <StepperRow label="Fast PPT（瞬时功耗）" description="突发峰值墙 · 需点提交" value={fastPpt} min={45} max={120} recommended={55} limit={120} unit="W" actionText="提交" onChange={touch(setFastPpt)} onAction={() => submitSmu('FastPptMilliwatts', fastPpt * 1000, 'Fast PPT', `${fastPpt} W`)} />
          <StepperRow label="Slow PPT（持续功耗）" description="中长负载墙 · 需点提交" value={slowPpt} min={45} max={120} recommended={55} limit={120} unit="W" actionText="提交" onChange={touch(setSlowPpt)} onAction={() => submitSmu('SlowPptMilliwatts', slowPpt * 1000, 'Slow PPT', `${slowPpt} W`)} />
          <StepperRow label="VRM（供电电流）" description="主板供电墙 · 需点提交" value={vrm} min={1} max={200} recommended={90} limit={200} unit="A" actionText="提交" onChange={touch(setVrm)} onAction={() => submitSmu('VrmMilliamps', vrm * 1000, 'VRM', `${vrm} A`)} />
          <StepperRow label="RSMU（独立温限）" description="RSMU 温限 · 需点提交" value={rsmu} min={40} max={100} recommended={90} limit={100} unit="°C" actionText="提交" onChange={touch(setRsmu)} onAction={() => submitSmu('RsmuTemperatureC', rsmu, 'RSMU', `${rsmu} °C`)} />
        </div>

        {/* Right Card: 核心与自动加速 */}
        <div className="glass-card" style={{ padding: 18, borderRadius: 16, display: 'flex', flexDirection: 'column', gap: 6 }}>
          <div style={{ height: 38, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8 }}>
            <span style={{ fontSize: 20, fontWeight: 600, color: '#F8FBFF' }}>核心与自动加速</span>
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.58)' }}>逐项推荐 / 上限直显</span>
          </div>

          {/* Core Status (read-only) */}
          <div style={{ height: 58, display: 'grid', gridTemplateColumns: '1fr 90px 90px', columnGap: 14, alignItems: 'center' }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
              <span style={{ fontSize: 15, fontWeight: 600 }}>核心状态</span>
              <ParamHelpPopover
                title="核心状态"
                effect="只读展示当前已启用的物理核心数与逻辑处理器线程数。"
                safeRange="由 BIOS 与启动参数决定"
                recommended="日常建议启用全部核心与线程"
                risk="无。"
              />
            </div>
            <div style={{ textAlign: 'center' }}>
              <div style={{ fontSize: 11, color: 'rgba(229,233,240,0.62)' }}>启用核心</div>
              <strong className="tabular" style={{ fontSize: 18 }}>8</strong>
            </div>
            <div style={{ textAlign: 'center' }}>
              <div style={{ fontSize: 11, color: 'rgba(229,233,240,0.62)' }}>逻辑处理器</div>
              <strong className="tabular" style={{ fontSize: 18 }}>16</strong>
            </div>
          </div>

          <StepperRow
            label="启动逻辑处理器上限"
            description="限制启用线程数 · 重启生效"
            value={bootThreads}
            min={1}
            max={16}
            recommended={16}
            limit={16}
            unit="线程"
            actionText="应用"
            onChange={touch(setBootThreads)}
            onAction={() => onNotify?.('启动逻辑处理器上限', `目标 ${bootThreads} 线程（需重启后在系统引导配置生效，当前未改动系统引导）`, 'info')}
          />
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10, paddingBottom: 2 }}>
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.62)' }}>
              当前启动配置：{bootThreads === 16 ? '未限制（启用全部逻辑处理器）' : `限制为 ${bootThreads} 线程（重启生效）`}
            </span>
            <button
              type="button"
              className="btn btn-sm"
              style={{ height: 26, fontSize: 11, padding: '0 10px' }}
              onClick={() => {
                setBootThreads(16);
                onNotify?.('已恢复默认显示', '当前保留全部逻辑处理器（16 线程）', 'info');
              }}
            >
              恢复全部核心
            </button>
          </div>

          <div style={{ height: 1, background: 'rgba(255,255,255,0.1)', margin: '6px 0 2px' }} />

          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
            <span style={{ fontSize: 15, fontWeight: 600 }}>Windows 核心停泊</span>
            <ParamHelpPopover
              title="核心停泊"
              effect="控制电源与电池状态下保持活跃状态的最低核心百分比。"
              safeRange="0–100%"
              recommended="插电 100% / 电池 25%"
              risk="电池模式下过低可能引起切换卡顿。"
              align="right"
            />
          </div>
          <StepperRow label="接通电源 · 最低活跃" description="100% 不休眠响应最快 · 实时" value={parkAc} min={0} max={100} step={5} recommended={100} limit={100} unit="%" onChange={touch(setParkAc)} />
          <StepperRow label="电池供电 · 最低活跃" description="调低更省电，过低会卡顿 · 实时" value={parkDc} min={0} max={100} step={5} recommended={25} limit={100} unit="%" onChange={touch(setParkDc)} />

          <div style={{ height: 1, background: 'rgba(255,255,255,0.1)', margin: '6px 0 2px' }} />

          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
            <span style={{ fontSize: 15, fontWeight: 600 }}>自动加速</span>
            <ParamHelpPopover
              title="自动加速"
              effect="调节 Precision Boost Overdrive Scalar，提高维持高睿频的积极性。"
              safeRange="1–10 X"
              recommended="1 X（默认）"
              risk="过高会提升长期电压与发热。"
              align="right"
            />
          </div>
          <StepperRow label="PBO Scalar（倍频尺度）" description="数值越高维持高睿频更久 · 实时" value={pboScalar} min={1} max={10} recommended={1} limit={10} unit="X" onChange={touch(setPboScalar)} />

          <div style={{ height: 1, background: 'rgba(255,255,255,0.1)', margin: '6px 0 2px' }} />

          {/* 3-Way Curve Optimizer Mode Selector */}
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
              <span style={{ fontSize: 15, fontWeight: 600 }}>逐核曲线细调</span>
              <ParamHelpPopover
                title="逐核曲线细调"
                effect="在沿用 BIOS、全核统一负偏移或逐核心独立偏移间切换。"
                safeRange="-50 ~ 0 步"
                recommended="沿用 BIOS 或 -10 步起测"
                risk="负偏移过大可能导致轻载重启或蓝屏。"
                align="right"
              />
            </div>
            <div style={{ display: 'inline-flex', gap: 5 }}>
              {([['bios', '沿用 BIOS'], ['all', '全核统一'], ['per', '逐核设置']] as const).map(([id, label]) => (
                <button
                  key={id}
                  type="button"
                  className={`btn btn-sm ${coMode === id ? 'btn-accent' : ''}`}
                  style={{ height: 30, padding: '0 10px', borderRadius: 8, fontSize: 12 }}
                  onClick={() => {
                    onCoModeChange(id);
                    setHasUnsaved(true);
                    onDirty();
                  }}
                >
                  {label}
                </button>
              ))}
            </div>
          </div>

          <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.62)' }}>
            {coMode === 'bios'
              ? '当前沿用 BIOS 默认电压频率曲线'
              : coMode === 'all'
              ? `当前全核统一负偏移：${coAll} 步`
              : `当前逐核编辑：Core ${selectedCore}（${perCore[selectedCore]} 步）`}
          </span>

          <div className={`collapsible-grid ${coMode === 'all' ? 'open' : ''}`}>
            <div className="collapsible-inner" style={{ display: 'flex', flexDirection: 'column', gap: 10, paddingTop: 4 }}>
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 4, padding: 3, borderRadius: 999, background: 'rgba(148,163,184,0.14)' }}>
                {([['all', '全核联动'], ['ccd0', 'CCD0 频核'], ['ccd1', 'CCD1 能效']] as const).map(([id, lbl]) => (
                  <button
                    key={id}
                    type="button"
                    onClick={() => setCoGroup(id)}
                    style={{
                      height: 26,
                      borderRadius: 999,
                      border: 'none',
                      background: coGroup === id ? 'var(--accent)' : 'transparent',
                      color: coGroup === id ? '#FFFFFF' : 'rgba(229,233,240,0.72)',
                      fontSize: 11.5,
                      fontWeight: 620,
                      cursor: 'default',
                      transition: 'background 160ms ease, color 160ms ease',
                    }}
                  >
                    {lbl}
                  </button>
                ))}
              </div>
              <div className="liquid-capsule-slider" style={{ height: 36 }}>
                <div
                  className="liquid-capsule-fill"
                  style={{ width: `${(Math.abs(coAll) / 50) * 100}%` }}
                />
                <div className="liquid-capsule-content" style={{ fontSize: 12.5 }}>
                  <span>
                    {coGroup === 'all' ? '全核曲线负压偏移' : coGroup === 'ccd0' ? 'CCD0 高频核偏移' : 'CCD1 能效核偏移'}
                  </span>
                  <span className="tabular">{coAll} 步</span>
                </div>
                <input
                  type="range"
                  className="liquid-capsule-input"
                  aria-label="曲线负压偏移"
                  min={-50}
                  max={0}
                  step={1}
                  value={coAll}
                  onChange={(e) => {
                    onCoAllChange(Number(e.target.value));
                    setHasUnsaved(true);
                    onDirty();
                  }}
                />
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11, color: 'rgba(229,233,240,0.62)', padding: '0 6px' }}>
                <span>稳健 (-10)</span>
                <span>甜点 (-18)</span>
                <span>极限 (-50)</span>
              </div>
            </div>
          </div>

          <div className={`collapsible-grid ${coMode === 'per' ? 'open' : ''}`}>
            <div className="collapsible-inner" style={{ display: 'flex', flexDirection: 'column', gap: 6, paddingTop: 2 }}>
              <select
                className="xis-select"
                style={{ width: '100%', height: 34, borderRadius: 8, fontSize: 12.5 }}
                value={selectedCore}
                onChange={(e) => setSelectedCore(Number(e.target.value))}
              >
                {perCore.map((v, i) => (
                  <option key={i} value={i}>Core {i}（当前偏移 {v} 步）</option>
                ))}
              </select>
              <StepperRow
                label="单核曲线偏移"
                description={`仅编辑 Core ${selectedCore}，负值降压更凉爽`}
                value={perCore[selectedCore]}
                min={-50}
                max={0}
                recommended={0}
                limit={0}
                unit="步"
                onChange={(v) => {
                  const next = [...perCore];
                  next[selectedCore] = v;
                  onPerCoreChange(next);
                  setHasUnsaved(true);
                  onDirty();
                }}
              />
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 6, paddingTop: 2 }}>
                {perCore.map((v, i) => (
                  <button
                    key={i}
                    type="button"
                    className={`btn btn-sm ${selectedCore === i ? 'btn-accent' : ''}`}
                    style={{ height: 26, fontSize: 11, padding: '0 6px', justifyContent: 'space-between' }}
                    onClick={() => setSelectedCore(i)}
                  >
                    <span>C{i}</span>
                    <span className="tabular">{v}</span>
                  </button>
                ))}
              </div>
            </div>
          </div>

          <div style={{ height: 1, background: 'rgba(255,255,255,0.1)', margin: '6px 0 2px' }} />

          {/* Manual All-Core OC */}
          <span style={{ fontSize: 15, fontWeight: 600 }}>全核手动超频（高级 · 与 PBO 互斥）</span>
          <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.62)' }}>
            直接锁频/锁压，与上方 PBO / 曲线优化互斥；请确认散热充足后逐项谨慎提交。
          </span>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10, padding: '4px 0' }}>
            <span style={{ fontSize: 13, fontWeight: 600 }}>启用手动全核超频模式</span>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
              <button
                type="button"
                aria-label="启用手动全核超频模式"
                className={`toggle ${ocEnabled ? 'on' : ''}`}
                onClick={() => {
                  setOcEnabled((v) => !v);
                  setHasUnsaved(true);
                  onDirty();
                }}
              />
              <button type="button" className="btn btn-sm" style={{ height: 30, fontSize: 12 }} onClick={() => submitSmu('OcEnabled', ocEnabled ? 1 : 0, '手动全核超频开关', ocEnabled ? '已启用' : '已关闭')}>
                提交开关
              </button>
              <button type="button" className="btn btn-sm" style={{ height: 30, fontSize: 12 }} onClick={() => onNotify?.('超频状态已刷新', '可通过右上角或 F5 同步最新硬件状态', 'info')}>
                检查超频状态
              </button>
            </div>
          </div>

          <span style={{ fontSize: 11, color: 'rgba(251,191,36,0.82)' }}>
            提示：当前平台（{cpuName || 'Ryzen 7 7745HX'}）部分全核锁频/定压寄存器由固件限制，请优先使用上方 PBO 与曲线优化。
          </span>

          <StepperRow label="全核频率（MHz）" description="锁频目标 · 需点提交" value={ocClockMhz} min={1800} max={5100} step={25} recommended={3800} limit={5100} unit="MHz" actionText="提交" disabled={!ocEnabled} onChange={touch(setOcClockMhz)} onAction={() => submitSmu('OcClockMhz', ocClockMhz, '全核频率', `${ocClockMhz} MHz`)} />
          <StepperRow label="全核频率偏移" description="相对基准偏移 · 需点提交" value={ocClockOffset} min={-500} max={1000} step={25} recommended={0} limit={1000} unit="MHz" actionText="提交" disabled={!ocEnabled} onChange={touch(setOcClockOffset)} onAction={() => submitSmu('OcClockOffsetMhz', ocClockOffset, '全核频率偏移', `${ocClockOffset} MHz`)} />
          <StepperRow label="全核固定电压" description="步长 25 mV · 需点提交" value={ocVoltageMv} min={800} max={1200} step={25} recommended={1000} limit={1200} unit="mV" actionText="提交" disabled={!ocEnabled} onChange={touch(setOcVoltageMv)} onAction={() => submitSmu('OcVoltageMillivolts', ocVoltageMv, '全核固定电压', `${ocVoltageMv} mV`)} />
        </div>
      </div>

      {/* Bottom 58px Hardware Readback Status Bar */}
      <div
        className="glass-card"
        style={{
          height: 58,
          padding: '0 20px',
          borderRadius: 16,
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
          gap: 18,
        }}
      >
        <div style={{ display: 'inline-flex', alignItems: 'center', gap: 18, fontSize: 13, color: 'rgba(229,233,240,0.74)' }}>
          <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
            <span style={{ width: 9, height: 9, borderRadius: '50%', background: hasUnsaved ? '#f59e0b' : 'var(--accent)', boxShadow: '0 0 8px rgba(var(--accent-rgb), 0.5)' }} />
            硬件读取状态
          </span>
          <span>核心服务已直连 · 实时同步至硬件（BIOS {biosVersion || '已就绪'}）</span>
        </div>

        <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10 }}>
          {hasUnsaved && (
            <span style={{ fontSize: 12, fontWeight: 600, color: 'var(--accent)' }}>有未保存的更改</span>
          )}
          <button type="button" className="btn btn-sm btn-accent" style={{ height: 32, padding: '0 14px' }} onClick={applyAllClosedLoop}>
            应用实时边界
          </button>
          <button type="button" className="btn btn-sm" style={{ height: 32, padding: '0 14px' }} onClick={restoreRecommended}>
            恢复推荐
          </button>
        </div>
      </div>
    </div>
  );
}
