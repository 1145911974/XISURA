import { useRef, useState } from 'react';
import { ParamHelpPopover } from './ParamHelpPopover';

interface VfPoint {
  mv: number;
  mhz: number;
}

const DEFAULT_BASE: VfPoint[] = [
  { mv: 650, mhz: 960 },
  { mv: 725, mhz: 1320 },
  { mv: 800, mhz: 1680 },
  { mv: 875, mhz: 1980 },
  { mv: 950, mhz: 2220 },
  { mv: 1025, mhz: 2415 },
  { mv: 1100, mhz: 2535 },
];

type VfMode = 'basic' | 'linear' | 'manual';

/**
 * 1:1 GpuVoltageFrequencyCurve.xaml (height 486px, ZERO nested ".well" boxes):
 * - Header row with 基础 / 线性 / 手动 (98×38)
 * - Left 820×278 chart | 1px vertical divider | Right inspector rows
 * - Bottom 1px footer divider with status dot + 恢复默认
 */
export function GpuVfCurve() {
  const [mode, setMode] = useState<VfMode>('linear');
  const [offsets, setOffsets] = useState<number[]>(() => Array(DEFAULT_BASE.length).fill(0));
  const [selectedIdx, setSelectedIdx] = useState<number>(3);
  const [targetVoltage, setTargetVoltage] = useState<number>(950);
  const [targetFreq, setTargetFreq] = useState<number>(2220);
  const [dragIdx, setDragIdx] = useState<number | null>(null);
  const svgRef = useRef<SVGSVGElement>(null);

  const W = 820;
  const H = 278;
  const pad = { l: 48, r: 16, t: 12, b: 28 };
  const iw = W - pad.l - pad.r;
  const ih = H - pad.t - pad.b;

  const minMv = 620;
  const maxMv = 1130;
  const minMhz = 800;
  const maxMhz = 2750;

  const xOf = (mv: number) => pad.l + ((mv - minMv) / (maxMv - minMv)) * iw;
  const yOf = (mhz: number) => pad.t + ih - ((mhz - minMhz) / (maxMhz - minMhz)) * ih;

  const previewPoints: VfPoint[] = DEFAULT_BASE.map((p, i) => {
    const raw =
      mode === 'basic' && p.mv >= targetVoltage
        ? Math.min(targetFreq, p.mhz)
        : p.mhz + offsets[i];
    return { mv: p.mv, mhz: Math.max(minMhz, Math.min(maxMhz, raw)) };
  });

  const pathOf = (pts: VfPoint[]) =>
    pts.map((p, i) => `${i === 0 ? 'M' : 'L'}${xOf(p.mv).toFixed(1)},${yOf(p.mhz).toFixed(1)}`).join(' ');

  const handleSvgMove = (e: React.PointerEvent<SVGSVGElement>) => {
    if (dragIdx == null || !svgRef.current) return;
    const rect = svgRef.current.getBoundingClientRect();
    const yPx = ((e.clientY - rect.top) / rect.height) * H;
    const mhz = Math.round((minMhz + ((pad.t + ih - yPx) / ih) * (maxMhz - minMhz)) / 15) * 15;
    const delta = Math.max(-225, Math.min(225, mhz - DEFAULT_BASE[dragIdx].mhz));
    setOffsets((prev) => prev.map((v, i) => (i === dragIdx ? delta : v)));
  };

  const adjustSelected = (deltaStep: number) => {
    setOffsets((prev) =>
      prev.map((v, i) => (i === selectedIdx ? Math.max(-225, Math.min(225, v + deltaStep)) : v)),
    );
  };

  const selBase = DEFAULT_BASE[selectedIdx];
  const selOffset = offsets[selectedIdx];

  return (
    <div
      className="glass-card"
      style={{
        height: 486,
        padding: 0,
        borderRadius: 16,
        display: 'grid',
        gridTemplateRows: '1fr 56px',
        overflow: 'hidden',
      }}
    >
      {/* Main Body: Left Chart + Right Inspector separated by 1px divider */}
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1px 366px', padding: '18px 24px 12px', columnGap: 24 }}>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10 }}>
              <span style={{ fontSize: 22, fontWeight: 600, color: '#fff' }}>电压 / 频率曲线</span>
              <ParamHelpPopover
                title="GPU V/F 曲线"
                effect="在相同电压下提升频率可实现降压超频，或在目标电压处拉平上限降低功耗与发热。"
                safeRange="单点偏移 -225 ~ +225 MHz"
                recommended="先在 900–975 mV 尝试 +60 ~ +90 MHz 或稳压锁定"
                risk="过度拉高偏移可能导致驱动重置；点击「恢复默认」可立即清零。"
              />
            </div>

            <div style={{ display: 'inline-flex', gap: 9 }}>
              {([['basic', '基础'], ['linear', '线性'], ['manual', '手动']] as const).map(([id, label]) => (
                <button
                  key={id}
                  type="button"
                  className={`btn ${mode === id ? 'btn-accent' : ''}`}
                  style={{ width: 98, height: 38, borderRadius: 9, fontSize: 13.5 }}
                  onClick={() => setMode(id)}
                >
                  {label}
                </button>
              ))}
            </div>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 12, color: 'rgba(229,233,240,0.72)' }}>
            <span>{mode === 'basic' ? '目标电压点锁定最高频率平台' : '少量控制点决定整条曲线'}</span>
            <span style={{ display: 'inline-flex', gap: 16 }}>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                <span style={{ width: 18, borderTop: '2px dashed #9AA3AD' }} /> 硬件读回
              </span>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                <span style={{ width: 18, borderTop: '3px solid var(--accent)' }} /> 调整预览
              </span>
            </span>
          </div>

          <svg
            ref={svgRef}
            viewBox={`0 0 ${W} ${H}`}
            style={{ width: '100%', height: 278, display: 'block', touchAction: 'none' }}
            onPointerMove={handleSvgMove}
            onPointerUp={() => setDragIdx(null)}
            onPointerLeave={() => setDragIdx(null)}
          >
            <rect x={pad.l} y={pad.t} width={iw} height={ih} fill="rgba(0,0,0,0.08)" stroke="rgba(255,255,255,0.2)" strokeWidth="1" />
            {[1000, 1400, 1800, 2200, 2600].map((mhz) => (
              <g key={mhz}>
                <line x1={pad.l} y1={yOf(mhz)} x2={W - pad.r} y2={yOf(mhz)} stroke="rgba(255,255,255,0.12)" strokeDasharray="3 5" />
                <text x={pad.l - 8} y={yOf(mhz) + 3.5} textAnchor="end" fill="rgba(229,233,240,0.65)" fontSize="10" className="tabular">{mhz}</text>
              </g>
            ))}
            {DEFAULT_BASE.map((p) => (
              <g key={p.mv}>
                <line x1={xOf(p.mv)} y1={pad.t} x2={xOf(p.mv)} y2={H - pad.b} stroke="rgba(255,255,255,0.09)" strokeDasharray="3 5" />
                <text x={xOf(p.mv)} y={H - 10} textAnchor="middle" fill="rgba(229,233,240,0.65)" fontSize="10" className="tabular">{p.mv}</text>
              </g>
            ))}
            <text x={W - pad.r} y={H - 2} textAnchor="end" fill="rgba(229,233,240,0.72)" fontSize="11">电压 (mV)</text>

            <path d={pathOf(DEFAULT_BASE)} fill="none" stroke="#9AA3AD" strokeWidth="2" strokeDasharray="4 4" opacity="0.72" />
            <path d={pathOf(previewPoints)} fill="none" stroke="var(--accent)" strokeWidth="3.5" strokeLinejoin="round" />

            {mode !== 'basic' && previewPoints.map((p, i) => {
              const sel = i === selectedIdx;
              return (
                <g
                  key={p.mv}
                  style={{ cursor: 'ns-resize' }}
                  onPointerDown={(e) => {
                    setSelectedIdx(i);
                    setDragIdx(i);
                    e.currentTarget.setPointerCapture(e.pointerId);
                  }}
                >
                  <circle cx={xOf(p.mv)} cy={yOf(p.mhz)} r={sel ? 14 : 9} fill="rgba(var(--accent-rgb), 0.18)" opacity={sel ? 1 : 0} />
                  <circle
                    cx={xOf(p.mv)}
                    cy={yOf(p.mhz)}
                    r={sel ? 7 : 5}
                    fill={sel ? 'var(--accent)' : '#fff'}
                    stroke={sel ? '#fff' : 'var(--accent)'}
                    strokeWidth="2.5"
                  />
                </g>
              );
            })}

            {mode === 'basic' && (
              <g>
                <line x1={xOf(targetVoltage)} y1={pad.t} x2={xOf(targetVoltage)} y2={H - pad.b} stroke="rgba(255,255,255,0.55)" strokeDasharray="3 4" />
                <circle cx={xOf(targetVoltage)} cy={yOf(targetFreq)} r="8" fill="var(--accent)" stroke="#fff" strokeWidth="2.5" />
              </g>
            )}
          </svg>
        </div>

        <div style={{ background: 'rgba(255,255,255,0.18)', margin: '0 0 8px' }} />

        {/* Right Inspector */}
        <div style={{ display: 'flex', flexDirection: 'column', gap: 18 }}>
          <span style={{ fontSize: 22, fontWeight: 600, color: '#fff' }}>
            {mode === 'basic' ? '基础模式 · 目标平台' : mode === 'linear' ? '线性模式 · 关键控制点' : '手动模式 · 单档精调'}
          </span>

          {mode === 'basic' ? (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ fontSize: 15, fontWeight: 600 }}>目标电压档位</span>
                <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                  <div className="stepper-box" style={{ width: 138, height: 40 }}>
                    <button type="button" className="stepper-btn" onClick={() => setTargetVoltage((v) => Math.max(700, v - 25))}>−</button>
                    <span className="stepper-val">{targetVoltage}</span>
                    <button type="button" className="stepper-btn" onClick={() => setTargetVoltage((v) => Math.min(1100, v + 25))}>+</button>
                  </div>
                  <span style={{ fontSize: 14, opacity: 0.76 }}>mV</span>
                </div>
              </div>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ fontSize: 15, fontWeight: 600 }}>目标频率</span>
                <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                  <div className="stepper-box" style={{ width: 138, height: 40 }}>
                    <button type="button" className="stepper-btn" onClick={() => setTargetFreq((v) => Math.max(1200, v - 30))}>−</button>
                    <span className="stepper-val">{targetFreq}</span>
                    <button type="button" className="stepper-btn" onClick={() => setTargetFreq((v) => Math.min(2650, v + 30))}>+</button>
                  </div>
                  <span style={{ fontSize: 14, opacity: 0.76 }}>MHz</span>
                </div>
              </div>
              <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 15 }}>
                <span style={{ opacity: 0.76 }}>驱动读回</span>
                <strong className="tabular">{selBase.mv} mV · {selBase.mhz} MHz</strong>
              </div>
              <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 15 }}>
                <span style={{ opacity: 0.76 }}>目标平台</span>
                <strong className="tabular" style={{ color: 'var(--accent)' }}>{targetVoltage} mV · {targetFreq} MHz</strong>
              </div>
            </div>
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
              <div style={{ height: 66, padding: '0 14px', borderRadius: 10, background: 'rgba(255,255,255,0.06)', border: '1px solid rgba(255,255,255,0.16)', display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ fontSize: 15, opacity: 0.72 }}>基准电压档</span>
                <strong style={{ fontSize: 16 }}>保持驱动原值</strong>
              </div>
              <div style={{ height: 66, padding: '0 14px', borderRadius: 10, background: 'rgba(255,255,255,0.06)', border: '1px solid rgba(255,255,255,0.16)', display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ fontSize: 15, opacity: 0.72 }}>选中控制点</span>
                <strong className="tabular" style={{ fontSize: 16 }}>{selBase.mv} mV · {selBase.mhz + selOffset} MHz</strong>
              </div>
              <div style={{ height: 66, padding: '0 14px', borderRadius: 10, background: 'rgba(255,255,255,0.06)', border: '1px solid rgba(255,255,255,0.16)', display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ fontSize: 15, opacity: 0.72 }}>频率偏移</span>
                <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                  <div className="stepper-box" style={{ width: 116, height: 42 }}>
                    <button type="button" className="stepper-btn" onClick={() => adjustSelected(-15)}>−</button>
                    <span className="stepper-val">{selOffset >= 0 ? `+${selOffset}` : selOffset}</span>
                    <button type="button" className="stepper-btn" onClick={() => adjustSelected(15)}>+</button>
                  </div>
                  <span style={{ fontSize: 12, opacity: 0.72 }}>MHz</span>
                </div>
              </div>
              <span style={{ fontSize: 12, opacity: 0.7 }}>上下拖动控制点 · 恢复默认可归零</span>
            </div>
          )}
        </div>
      </div>

      {/* Bottom 1px Divider Footer Bar */}
      <div style={{ borderTop: '1px solid rgba(255,255,255,0.18)', padding: '0 28px', display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
        <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10, fontSize: 14, color: 'rgba(229,233,240,0.78)' }}>
          <span style={{ width: 10, height: 10, borderRadius: '50%', background: '#34d399' }} />
          曲线能力已就绪（隔离预览模式）
        </div>
        <button
          type="button"
          className="btn"
          style={{ width: 112, height: 36, borderRadius: 9 }}
          onClick={() => {
            setOffsets(Array(DEFAULT_BASE.length).fill(0));
            setTargetVoltage(950);
            setTargetFreq(2220);
          }}
        >
          恢复默认
        </button>
      </div>
    </div>
  );
}
