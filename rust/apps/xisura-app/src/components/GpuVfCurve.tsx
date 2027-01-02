import { useEffect, useRef, useState } from 'react';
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

interface VfNode {
  mv: number;
  baseMhz: number;
  offset: number;
}

const INITIAL_NODES: VfNode[] = DEFAULT_BASE.map((p) => ({ mv: p.mv, baseMhz: p.mhz, offset: 0 }));

function baseClockAt(mv: number): number {
  if (mv <= DEFAULT_BASE[0].mv) return DEFAULT_BASE[0].mhz;
  const last = DEFAULT_BASE[DEFAULT_BASE.length - 1];
  if (mv >= last.mv) return last.mhz;
  for (let i = 0; i < DEFAULT_BASE.length - 1; i++) {
    const a = DEFAULT_BASE[i];
    const b = DEFAULT_BASE[i + 1];
    if (mv >= a.mv && mv <= b.mv) {
      const t = (mv - a.mv) / (b.mv - a.mv);
      return Math.round((a.mhz + (b.mhz - a.mhz) * t) / 15) * 15;
    }
  }
  return last.mhz;
}

/**
 * Full 1:1 GpuVoltageFrequencyCurve.xaml (height 486px, responsive ResizeObserver plot width):
 * - Header row with 基础 / 线性 / 手动 (98×38)
 * - Left responsive plot | 1px vertical divider | Right inspector
 * - Linear mode: left-click empty canvas adds key point, drag adjusts offset, right-click removes, live DragTooltip
 * - Manual mode: voltage bin stepper selector + per-bin offset stepper + readback vs preview
 */
interface GpuVfCurveProps {
  vfNodeCount?: number;
  onResetCurve?: () => void;
}

export function GpuVfCurve({ vfNodeCount = 127, onResetCurve }: GpuVfCurveProps = {}) {
  const [mode, setMode] = useState<VfMode>('linear');
  const [nodes, setNodes] = useState<VfNode[]>(INITIAL_NODES);
  const [selectedMv, setSelectedMv] = useState<number>(875);
  const [targetVoltage, setTargetVoltage] = useState<number>(950);
  const [targetFreq, setTargetFreq] = useState<number>(2220);
  const [dragMv, setDragMv] = useState<number | null>(null);
  const [dragBasic, setDragBasic] = useState(false);
  const [plotW, setPlotW] = useState<number>(860);

  const wrapRef = useRef<HTMLDivElement>(null);
  const svgRef = useRef<SVGSVGElement>(null);

  useEffect(() => {
    const el = wrapRef.current;
    if (!el) return;
    const sync = () => {
      const w = Math.round(el.clientWidth);
      if (w >= 420) setPlotW(w);
    };
    sync();
    const ro = new ResizeObserver(sync);
    ro.observe(el);
    return () => ro.disconnect();
  }, []);

  const H = 278;
  const pad = { l: 46, r: 18, t: 16, b: 28 };
  const iw = plotW - pad.l - pad.r;
  const ih = H - pad.t - pad.b;

  const minMv = 620;
  const maxMv = 1130;
  const minMhz = 800;
  const maxMhz = 2750;

  const xOf = (mv: number) => pad.l + ((mv - minMv) / (maxMv - minMv)) * iw;
  const yOf = (mhz: number) => pad.t + ih - ((mhz - minMhz) / (maxMhz - minMhz)) * ih;

  const previewPoints: VfPoint[] = nodes.map((n) => {
    const raw =
      mode === 'basic' && n.mv >= targetVoltage
        ? Math.min(targetFreq, n.baseMhz)
        : n.baseMhz + n.offset;
    return { mv: n.mv, mhz: Math.max(minMhz, Math.min(maxMhz, raw)) };
  });

  const pathOf = (pts: VfPoint[]) =>
    pts.map((p, i) => `${i === 0 ? 'M' : 'L'}${xOf(p.mv).toFixed(1)},${yOf(p.mhz).toFixed(1)}`).join(' ');

  const selNode = nodes.find((n) => n.mv === selectedMv) ?? nodes[Math.min(3, nodes.length - 1)];

  const handleSvgMove = (e: React.PointerEvent<SVGSVGElement>) => {
    if (!svgRef.current) return;
    const rect = svgRef.current.getBoundingClientRect();
    const xPx = ((e.clientX - rect.left) / rect.width) * plotW;
    const yPx = ((e.clientY - rect.top) / rect.height) * H;
    const rawMhz = Math.round((minMhz + ((pad.t + ih - yPx) / ih) * (maxMhz - minMhz)) / 15) * 15;

    if (dragBasic && mode === 'basic') {
      const mv = Math.max(650, Math.min(1100, Math.round((minMv + ((xPx - pad.l) / iw) * (maxMv - minMv)) / 25) * 25));
      setTargetVoltage(mv);
      setTargetFreq(Math.max(1100, Math.min(2685, rawMhz)));
      return;
    }

    if (dragMv != null) {
      setNodes((prev) =>
        prev.map((n) => {
          if (n.mv !== dragMv) return n;
          const delta = Math.max(-200, Math.min(200, rawMhz - n.baseMhz));
          return { ...n, offset: delta };
        }),
      );
    }
  };

  const handleCanvasAdd = (e: React.PointerEvent<SVGRectElement>) => {
    if (mode !== 'linear' || nodes.length >= 11 || !svgRef.current) return;
    const rect = svgRef.current.getBoundingClientRect();
    const xPx = ((e.clientX - rect.left) / rect.width) * plotW;
    const yPx = ((e.clientY - rect.top) / rect.height) * H;
    const mv = Math.max(650, Math.min(1100, Math.round((minMv + ((xPx - pad.l) / iw) * (maxMv - minMv)) / 25) * 25));
    if (nodes.some((n) => Math.abs(n.mv - mv) < 25)) return;
    const baseMhz = baseClockAt(mv);
    const targetMhz = Math.round((minMhz + ((pad.t + ih - yPx) / ih) * (maxMhz - minMhz)) / 15) * 15;
    const offset = Math.max(-200, Math.min(200, targetMhz - baseMhz));
    setNodes((prev) => [...prev, { mv, baseMhz, offset }].sort((a, b) => a.mv - b.mv));
    setSelectedMv(mv);
    setDragMv(mv);
    svgRef.current.setPointerCapture(e.pointerId);
  };

  const handleDeleteNode = (mv: number) => {
    if (mode !== 'linear' || nodes.length <= 3) return;
    const next = nodes.filter((n) => n.mv !== mv);
    setNodes(next);
    if (selectedMv === mv) setSelectedMv(next[Math.floor(next.length / 2)].mv);
  };

  const adjustSelected = (deltaStep: number) => {
    setNodes((prev) =>
      prev.map((n) => (n.mv === selNode.mv ? { ...n, offset: Math.max(-200, Math.min(200, n.offset + deltaStep)) } : n)),
    );
  };

  const stepManualVoltage = (delta: number) => {
    const idx = nodes.findIndex((n) => n.mv === selNode.mv);
    const nextIdx = Math.max(0, Math.min(nodes.length - 1, idx + delta));
    setSelectedMv(nodes[nextIdx].mv);
  };

  const activeDragNode = dragMv != null ? nodes.find((n) => n.mv === dragMv) : null;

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
      {/* Main Body: Left Responsive Chart + Right Inspector separated by 1px divider */}
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1px 366px', padding: '18px 24px 12px', columnGap: 24, minWidth: 0 }}>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 12, minWidth: 0 }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 12 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10 }}>
              <span style={{ fontSize: 22, fontWeight: 600, color: '#fff' }}>电压 / 频率曲线</span>
              <ParamHelpPopover
                title="GPU V/F 曲线"
                effect="在相同电压下提升频率可实现降压超频，或在目标电压处拉平上限降低功耗与发热。"
                safeRange="单点偏移 -200 ~ +200 MHz"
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
            <span>
              {mode === 'basic'
                ? '拖动锚点或右侧步进设定目标电压平台'
                : mode === 'linear'
                ? '左键空白加点 · 上下拖动调偏 · 右键删除节点'
                : '选择电压档位后精确调整该点频率偏移'}
            </span>
            <span style={{ display: 'inline-flex', gap: 16 }}>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                <span style={{ width: 18, borderTop: '2px dashed #9AA3AD' }} /> 硬件读回
              </span>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                <span style={{ width: 18, borderTop: '3px solid var(--accent)' }} /> 调整预览
              </span>
            </span>
          </div>

          <div ref={wrapRef} style={{ position: 'relative', width: '100%', height: H }}>
            <svg
              ref={svgRef}
              viewBox={`0 0 ${plotW} ${H}`}
              style={{ width: '100%', height: H, display: 'block', touchAction: 'none' }}
              onPointerMove={handleSvgMove}
              onPointerUp={() => {
                setDragMv(null);
                setDragBasic(false);
              }}
              onPointerLeave={() => {
                setDragMv(null);
                setDragBasic(false);
              }}
            >
              <rect
                x={pad.l}
                y={pad.t}
                width={iw}
                height={ih}
                fill="rgba(0,0,0,0.08)"
                stroke="rgba(255,255,255,0.2)"
                strokeWidth="1"
                style={{ cursor: 'default' }}
                onPointerDown={handleCanvasAdd}
              />
              {[1000, 1400, 1800, 2200, 2600].map((mhz) => (
                <g key={mhz} pointerEvents="none">
                  <line x1={pad.l} y1={yOf(mhz)} x2={plotW - pad.r} y2={yOf(mhz)} stroke="rgba(255,255,255,0.12)" strokeDasharray="3 5" />
                  <text x={pad.l - 8} y={yOf(mhz) + 3.5} textAnchor="end" fill="rgba(229,233,240,0.65)" fontSize="10" className="tabular">{mhz}</text>
                </g>
              ))}
              {DEFAULT_BASE.map((p) => (
                <g key={p.mv} pointerEvents="none">
                  <line x1={xOf(p.mv)} y1={pad.t} x2={xOf(p.mv)} y2={H - pad.b} stroke="rgba(255,255,255,0.09)" strokeDasharray="3 5" />
                  <text x={xOf(p.mv)} y={H - 10} textAnchor="middle" fill="rgba(229,233,240,0.65)" fontSize="10" className="tabular">{p.mv}</text>
                </g>
              ))}
              <text x={plotW - pad.r} y={H - 2} textAnchor="end" fill="rgba(229,233,240,0.72)" fontSize="11">电压 (mV)</text>

              <path d={pathOf(DEFAULT_BASE)} fill="none" stroke="#9AA3AD" strokeWidth="2" strokeDasharray="4 4" opacity="0.72" pointerEvents="none" />
              <path d={pathOf(previewPoints)} fill="none" stroke="var(--accent)" strokeWidth="3.5" strokeLinejoin="round" pointerEvents="none" />

              {mode !== 'basic' &&
                previewPoints.map((p) => {
                  const sel = p.mv === selNode.mv;
                  return (
                    <g
                      key={p.mv}
                      style={{ cursor: 'default' }}
                      onContextMenu={(e) => {
                        e.preventDefault();
                        handleDeleteNode(p.mv);
                      }}
                      onPointerDown={(e) => {
                        if (e.button === 2) return;
                        e.stopPropagation();
                        setSelectedMv(p.mv);
                        setDragMv(p.mv);
                        svgRef.current?.setPointerCapture(e.pointerId);
                      }}
                    >
                      <circle
                        cx={xOf(p.mv)}
                        cy={yOf(p.mhz)}
                        r={sel ? 14 : 9}
                        fill="rgba(var(--accent-rgb), 0.22)"
                        opacity={sel ? 1 : 0}
                        style={{ transition: 'r 0.16s ease, opacity 0.16s ease' }}
                      />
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
                <g
                  style={{ cursor: 'default' }}
                  onPointerDown={(e) => {
                    e.stopPropagation();
                    setDragBasic(true);
                    svgRef.current?.setPointerCapture(e.pointerId);
                  }}
                >
                  <line x1={xOf(targetVoltage)} y1={pad.t} x2={xOf(targetVoltage)} y2={H - pad.b} stroke="rgba(255,255,255,0.55)" strokeDasharray="3 4" />
                  <circle cx={xOf(targetVoltage)} cy={yOf(targetFreq)} r="14" fill="rgba(var(--accent-rgb), 0.2)" />
                  <circle cx={xOf(targetVoltage)} cy={yOf(targetFreq)} r="8" fill="var(--accent)" stroke="#fff" strokeWidth="2.5" />
                </g>
              )}
            </svg>

            {/* Floating DragTooltip matching GpuVoltageFrequencyCurve.xaml */}
            {activeDragNode && (
              <div
                className="tabular popover-animate"
                style={{
                  position: 'absolute',
                  left: Math.min(plotW - 172, Math.max(pad.l + 8, xOf(activeDragNode.mv) - 78)),
                  top: Math.max(4, yOf(activeDragNode.baseMhz + activeDragNode.offset) - 42),
                  height: 30,
                  padding: '0 10px',
                  borderRadius: 7,
                  background: 'rgba(13, 17, 26, 0.94)',
                  border: '1px solid var(--accent)',
                  display: 'flex',
                  alignItems: 'center',
                  fontSize: 11.5,
                  fontWeight: 600,
                  color: '#fff',
                  pointerEvents: 'none',
                  whiteSpace: 'nowrap',
                }}
              >
                {activeDragNode.mv} mV · {activeDragNode.baseMhz + activeDragNode.offset} MHz ({activeDragNode.offset >= 0 ? `+${activeDragNode.offset}` : activeDragNode.offset})
              </div>
            )}
          </div>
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
                    <button type="button" className="stepper-btn" onClick={() => setTargetVoltage((v) => Math.max(650, v - 25))}>−</button>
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
                    <button type="button" className="stepper-btn" onClick={() => setTargetFreq((v) => Math.max(1100, v - 30))}>−</button>
                    <span className="stepper-val">{targetFreq}</span>
                    <button type="button" className="stepper-btn" onClick={() => setTargetFreq((v) => Math.min(2685, v + 30))}>+</button>
                  </div>
                  <span style={{ fontSize: 14, opacity: 0.76 }}>MHz</span>
                </div>
              </div>
              <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 15 }}>
                <span style={{ opacity: 0.76 }}>驱动读回</span>
                <strong className="tabular">{targetVoltage} mV · {baseClockAt(targetVoltage)} MHz</strong>
              </div>
              <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 15 }}>
                <span style={{ opacity: 0.76 }}>目标平台</span>
                <strong className="tabular" style={{ color: 'var(--accent)' }}>{targetVoltage} mV · {targetFreq} MHz</strong>
              </div>
            </div>
          ) : mode === 'manual' ? (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ fontSize: 15, fontWeight: 600 }}>选中电压档位</span>
                <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                  <div className="stepper-box" style={{ width: 138, height: 40 }}>
                    <button type="button" className="stepper-btn" onClick={() => stepManualVoltage(-1)}>−</button>
                    <span className="stepper-val">{selNode.mv}</span>
                    <button type="button" className="stepper-btn" onClick={() => stepManualVoltage(1)}>+</button>
                  </div>
                  <span style={{ fontSize: 14, opacity: 0.76 }}>mV</span>
                </div>
              </div>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ fontSize: 15, fontWeight: 600 }}>该点频率偏移</span>
                <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                  <div className="stepper-box" style={{ width: 138, height: 40 }}>
                    <button type="button" className="stepper-btn" onClick={() => adjustSelected(-5)}>−</button>
                    <span className="stepper-val">{selNode.offset >= 0 ? `+${selNode.offset}` : selNode.offset}</span>
                    <button type="button" className="stepper-btn" onClick={() => adjustSelected(5)}>+</button>
                  </div>
                  <span style={{ fontSize: 14, opacity: 0.76 }}>MHz</span>
                </div>
              </div>
              <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 15 }}>
                <span style={{ opacity: 0.76 }}>驱动读回</span>
                <strong className="tabular">{selNode.mv} mV · {selNode.baseMhz} MHz</strong>
              </div>
              <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 15 }}>
                <span style={{ opacity: 0.76 }}>当前预览</span>
                <strong className="tabular" style={{ color: 'var(--accent)' }}>{selNode.mv} mV · {selNode.baseMhz + selNode.offset} MHz</strong>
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
                <strong className="tabular" style={{ fontSize: 16 }}>{selNode.mv} mV · {selNode.baseMhz + selNode.offset} MHz</strong>
              </div>
              <div style={{ height: 66, padding: '0 14px', borderRadius: 10, background: 'rgba(255,255,255,0.06)', border: '1px solid rgba(255,255,255,0.16)', display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ fontSize: 15, opacity: 0.72 }}>频率偏移</span>
                <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                  <div className="stepper-box" style={{ width: 116, height: 42 }}>
                    <button type="button" className="stepper-btn" onClick={() => adjustSelected(-5)}>−</button>
                    <span className="stepper-val">{selNode.offset >= 0 ? `+${selNode.offset}` : selNode.offset}</span>
                    <button type="button" className="stepper-btn" onClick={() => adjustSelected(5)}>+</button>
                  </div>
                  <span style={{ fontSize: 12, opacity: 0.72 }}>MHz</span>
                </div>
              </div>
              <span style={{ fontSize: 12, opacity: 0.7 }}>左键添加/拖动 · 右键删除（当前 {nodes.length} 点）</span>
            </div>
          )}
        </div>
      </div>

      {/* Bottom 1px Divider Footer Bar */}
      <div style={{ borderTop: '1px solid rgba(255,255,255,0.18)', padding: '0 28px', display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
        <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10, fontSize: 14, color: 'rgba(229,233,240,0.78)' }}>
          <span style={{ width: 10, height: 10, borderRadius: '50%', background: '#34d399' }} />
          驱动 V/F 曲线已同步（{vfNodeCount > 0 ? `${vfNodeCount} 节点` : '就绪'}）
        </div>
        <button
          type="button"
          className="btn"
          style={{ width: 112, height: 36, borderRadius: 9 }}
          onClick={() => {
            setNodes(INITIAL_NODES);
            setSelectedMv(875);
            setTargetVoltage(950);
            setTargetFreq(2220);
            onResetCurve?.();
          }}
        >
          恢复默认
        </button>
      </div>
    </div>
  );
}
