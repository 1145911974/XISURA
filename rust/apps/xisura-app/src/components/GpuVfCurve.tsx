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

export function GpuVfCurve() {
  const [mode, setMode] = useState<VfMode>('linear');
  const [offsets, setOffsets] = useState<number[]>(() => Array(DEFAULT_BASE.length).fill(0));
  const [selectedIdx, setSelectedIdx] = useState<number>(3);
  const [targetVoltage, setTargetVoltage] = useState<number>(950);
  const [targetFreq, setTargetFreq] = useState<number>(2220);
  const [dragIdx, setDragIdx] = useState<number | null>(null);
  const svgRef = useRef<SVGSVGElement>(null);

  const W = 760;
  const H = 228;
  const pad = { l: 48, r: 18, t: 16, b: 28 };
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
    <div className="glass-card" style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
      <div className="card-head" style={{ marginBottom: 0 }}>
        <div className="card-title-row">
          <h3 className="card-title" style={{ fontSize: 15 }}>电压 / 频率 (V/F) 曲线工作室</h3>
          <ParamHelpPopover
            title="GPU V/F 曲线"
            effect="在相同电压下提升频率可实现降压超频，或在目标电压处拉平上限降低功耗与发热。"
            safeRange="单点偏移 -225 ~ +225 MHz"
            recommended="先在 900–975 mV 尝试 +60 ~ +90 MHz 或稳压锁定"
            risk="过度拉高偏移可能导致游戏闪退或驱动重置；点击「恢复默认」可立即清零。"
          />
        </div>

        <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
          <div className="seg-group">
            {([['basic', '基础'], ['linear', '线性'], ['manual', '手动']] as const).map(([id, label]) => (
              <button
                key={id}
                type="button"
                className={`seg-btn ${mode === id ? 'active' : ''}`}
                onClick={() => setMode(id)}
              >
                {label}
              </button>
            ))}
          </div>
          <button
            type="button"
            className="btn btn-sm"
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

      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1fr) 276px', gap: 14, alignItems: 'stretch' }}>
        <div className="well" style={{ padding: '8px 10px 4px', position: 'relative' }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', padding: '0 4px 4px', fontSize: 10.5, color: 'var(--text-muted)' }}>
            <span>{mode === 'basic' ? '目标电压点锁定最高频率平台' : '上下拖动控制点微调各电压档位频率偏移'}</span>
            <span style={{ display: 'inline-flex', gap: 12 }}>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
                <span style={{ width: 12, borderTop: '2px dashed #94a3b8' }} /> 硬件读回
              </span>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
                <span style={{ width: 12, borderTop: '2.5px solid var(--accent)' }} /> 调整预览
              </span>
            </span>
          </div>

          <svg
            ref={svgRef}
            viewBox={`0 0 ${W} ${H}`}
            style={{ width: '100%', height: H, display: 'block', touchAction: 'none' }}
            onPointerMove={handleSvgMove}
            onPointerUp={() => setDragIdx(null)}
            onPointerLeave={() => setDragIdx(null)}
          >
            {/* Horizontal grid */}
            {[1000, 1400, 1800, 2200, 2600].map((mhz) => (
              <g key={mhz}>
                <line x1={pad.l} y1={yOf(mhz)} x2={W - pad.r} y2={yOf(mhz)} stroke="rgba(255,255,255,0.06)" strokeDasharray="3 5" />
                <text x={pad.l - 8} y={yOf(mhz) + 3.5} textAnchor="end" fill="rgba(203,213,232,0.5)" fontSize="10" className="tabular">{mhz}</text>
              </g>
            ))}
            {/* Vertical grid */}
            {DEFAULT_BASE.map((p) => (
              <g key={p.mv}>
                <line x1={xOf(p.mv)} y1={pad.t} x2={xOf(p.mv)} y2={H - pad.b} stroke="rgba(255,255,255,0.05)" strokeDasharray="3 5" />
                <text x={xOf(p.mv)} y={H - 10} textAnchor="middle" fill="rgba(203,213,232,0.5)" fontSize="10" className="tabular">{p.mv} mV</text>
              </g>
            ))}

            <path d={pathOf(DEFAULT_BASE)} fill="none" stroke="#94a3b8" strokeWidth="1.8" strokeDasharray="5 5" opacity="0.72" />
            <path d={pathOf(previewPoints)} fill="none" stroke="var(--accent)" strokeWidth="3" strokeLinejoin="round" style={{ filter: 'drop-shadow(0 0 8px rgba(var(--accent-rgb), 0.45))' }} />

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
                  <circle cx={xOf(p.mv)} cy={yOf(p.mhz)} r={sel ? 12 : 9} fill="rgba(var(--accent-rgb), 0.16)" opacity={sel ? 1 : 0} />
                  <circle
                    cx={xOf(p.mv)}
                    cy={yOf(p.mhz)}
                    r={sel ? 6.5 : 5}
                    fill={sel ? '#fff' : 'var(--accent)'}
                    stroke={sel ? 'var(--accent)' : '#fff'}
                    strokeWidth="2"
                  />
                </g>
              );
            })}

            {mode === 'basic' && (
              <g>
                <line x1={xOf(targetVoltage)} y1={pad.t} x2={xOf(targetVoltage)} y2={H - pad.b} stroke="rgba(255,255,255,0.45)" strokeDasharray="4 4" />
                <circle cx={xOf(targetVoltage)} cy={yOf(targetFreq)} r="7" fill="var(--accent)" stroke="#fff" strokeWidth="2.5" />
              </g>
            )}
          </svg>
        </div>

        {/* Right contextual panel */}
        <div className="well" style={{ padding: 14, display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 10 }}>
          {mode === 'basic' ? (
            <>
              <div style={{ fontSize: 13, fontWeight: 620 }}>电压锁定平台</div>
              <div className="setting-row" style={{ padding: '6px 0' }}>
                <span className="card-hint">目标电压档位</span>
                <div className="stepper-box" style={{ width: 120 }}>
                  <button type="button" className="stepper-btn" onClick={() => setTargetVoltage((v) => Math.max(700, v - 25))}>−</button>
                  <span className="stepper-val">{targetVoltage} mV</span>
                  <button type="button" className="stepper-btn" onClick={() => setTargetVoltage((v) => Math.min(1100, v + 25))}>+</button>
                </div>
              </div>
              <div className="setting-row" style={{ padding: '6px 0' }}>
                <span className="card-hint">目标平台频率</span>
                <div className="stepper-box" style={{ width: 120 }}>
                  <button type="button" className="stepper-btn" onClick={() => setTargetFreq((v) => Math.max(1200, v - 30))}>−</button>
                  <span className="stepper-val">{targetFreq} MHz</span>
                  <button type="button" className="stepper-btn" onClick={() => setTargetFreq((v) => Math.min(2650, v + 30))}>+</button>
                </div>
              </div>
              <div className="card-hint" style={{ lineHeight: 1.45 }}>
                超过 {targetVoltage} mV 的节点将钳位至 ≤ {targetFreq} MHz，有效降低满载瞬时功耗与温度尖峰。
              </div>
            </>
          ) : (
            <>
              <div style={{ fontSize: 13, fontWeight: 620 }}>{mode === 'linear' ? '线性模式 · 关键控制点' : '手动模式 · 单档精调'}</div>
              <div className="setting-row" style={{ padding: '6px 0' }}>
                <span className="card-hint">选中电压档位</span>
                <strong className="tabular" style={{ fontSize: 13 }}>{selBase.mv} mV</strong>
              </div>
              <div className="setting-row" style={{ padding: '6px 0' }}>
                <span className="card-hint">驱动基准频率</span>
                <strong className="tabular" style={{ fontSize: 13 }}>{selBase.mhz} MHz</strong>
              </div>
              <div className="setting-row" style={{ padding: '6px 0' }}>
                <span className="card-hint">频率偏移</span>
                <div className="stepper-box" style={{ width: 120 }}>
                  <button type="button" className="stepper-btn" onClick={() => adjustSelected(-15)}>−</button>
                  <span className="stepper-val">{selOffset >= 0 ? `+${selOffset}` : selOffset} MHz</span>
                  <button type="button" className="stepper-btn" onClick={() => adjustSelected(15)}>+</button>
                </div>
              </div>
              <div className="setting-row" style={{ padding: '6px 0', borderBottom: 'none' }}>
                <span className="card-hint">调整预览</span>
                <strong className="tabular" style={{ fontSize: 13, color: 'var(--accent)' }}>{selBase.mhz + selOffset} MHz</strong>
              </div>
            </>
          )}
          <div style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: 10.5, color: 'var(--text-muted)' }}>
            <span className="status-dot" style={{ marginRight: 2 }} />
            曲线调节与隔离预览模式已就绪
          </div>
        </div>
      </div>
    </div>
  );
}
