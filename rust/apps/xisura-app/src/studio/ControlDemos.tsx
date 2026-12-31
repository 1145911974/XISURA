import { useState, type ReactNode } from 'react';
import { MorphIcon } from 'morphicons/react';
import { RotateCcw, Snowflake } from 'lucide';

export type ControlVariantId = 'A' | 'B' | 'C' | 'D' | 'E' | 'F';

export interface ControlDemoGroup {
  id: string;
  scope: string;
  title: string;
  summary: string;
  columns: 2 | 3;
  renderCurrent: () => ReactNode;
  variants: Array<{
    id: ControlVariantId;
    name: string;
    desc: string;
    render: () => ReactNode;
  }>;
}

/* ── Shared studio helper: clean capsule bar ── */
function MiniCapsule({
  label,
  valueText,
  value,
  min,
  max,
  step = 1,
  fill = 'linear-gradient(90deg, rgba(var(--studio-accent-rgb), 0.52), var(--studio-accent))',
  height = 34,
  onChange,
}: {
  label: string;
  valueText: string;
  value: number;
  min: number;
  max: number;
  step?: number;
  fill?: string;
  height?: number;
  onChange: (v: number) => void;
}) {
  const pct = max > min ? Math.max(0, Math.min(100, ((value - min) / (max - min)) * 100)) : 0;
  return (
    <div style={{ position: 'relative', width: '100%', height, borderRadius: 999, background: 'rgba(148,163,184,0.16)', border: '1px solid var(--studio-hairline)', overflow: 'hidden' }}>
      <div style={{ position: 'absolute', inset: '0 auto 0 0', width: `${pct}%`, background: fill, transition: 'width 70ms linear' }} />
      <div style={{ position: 'relative', zIndex: 1, height: '100%', padding: '0 13px', display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 12, fontWeight: 620, color: '#fff', textShadow: '0 1px 3px rgba(0,0,0,0.42)', pointerEvents: 'none' }}>
        <span style={{ whiteSpace: 'nowrap' }}>{label}</span>
        <span className="tabular" style={{ whiteSpace: 'nowrap' }}>{valueText}</span>
      </div>
      <input
        type="range"
        min={min}
        max={max}
        step={step}
        value={value}
        onChange={(e) => onChange(Number(e.target.value))}
        style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', opacity: 0, margin: 0, cursor: 'default', zIndex: 2 }}
      />
    </div>
  );
}

/* ── 1. 全局 · 拖动条视觉样式（6 套方案 A–F） ── */
function SliderStyleA() {
  const [val, setVal] = useState(64);
  return <MiniCapsule label="核心偏移" valueText={`+${val} MHz`} value={val} min={0} max={120} step={5} onChange={setVal} height={38} fill="linear-gradient(90deg, rgba(91,237,99,0.52), #5bed63)" />;
}

function SliderStyleB() {
  const [val, setVal] = useState(68);
  const pct = (val / 120) * 100;
  return (
    <div style={{ position: 'relative', width: '100%', height: 38, borderRadius: 12, background: 'rgba(148,163,184,0.14)', border: '1px solid rgba(255,255,255,0.14)', overflow: 'hidden', backdropFilter: 'blur(8px)' }}>
      <div style={{ position: 'absolute', inset: '0 auto 0 0', width: `${pct}%`, background: 'linear-gradient(90deg, rgba(var(--studio-accent-rgb), 0.14), rgba(var(--studio-accent-rgb), 0.46))', transition: 'width 70ms linear' }} />
      <div style={{ position: 'absolute', top: 4, bottom: 4, left: `calc(${pct}% - 2px)`, width: 4, borderRadius: 99, background: '#fff', boxShadow: '0 0 12px var(--studio-accent), 0 0 4px #fff', transition: 'left 70ms linear', pointerEvents: 'none' }} />
      <div style={{ position: 'relative', zIndex: 1, height: '100%', padding: '0 14px', display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 12.5, fontWeight: 620, color: '#fff', textShadow: '0 1px 4px rgba(0,0,0,0.45)', pointerEvents: 'none' }}>
        <span>核心偏移</span>
        <span className="tabular">+{val} MHz</span>
      </div>
      <input type="range" min={0} max={120} step={5} value={val} onChange={(e) => setVal(Number(e.target.value))} style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', opacity: 0, margin: 0, cursor: 'default', zIndex: 2 }} />
    </div>
  );
}

function SliderStyleC() {
  const [segs, setSegs] = useState(12);
  const total = 20;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8, width: '100%' }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12, fontWeight: 600 }}>
        <span>核心偏移</span>
        <span className="tabular" style={{ color: segs >= 16 ? '#ff5a5f' : segs >= 13 ? '#ffaa2b' : 'var(--studio-accent)' }}>+{segs * 5} MHz</span>
      </div>
      <div style={{ display: 'grid', gridTemplateColumns: `repeat(${total}, 1fr)`, gap: 3, height: 22 }}>
        {Array.from({ length: total }, (_, i) => {
          const lit = i < segs;
          const color = i >= 16 ? '#ff3b5c' : i >= 13 ? '#ffaa2b' : 'var(--studio-accent)';
          return (
            <button
              key={i}
              type="button"
              onClick={() => setSegs(i + 1)}
              aria-label={`设置档位 ${i + 1}`}
              style={{ border: 'none', borderRadius: 3, padding: 0, background: lit ? color : 'rgba(148,163,184,0.18)', boxShadow: lit ? `0 0 8px ${color}55` : 'none', cursor: 'default', transition: 'background 110ms ease' }}
            />
          );
        })}
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 9.5, color: 'var(--studio-muted)' }}>
        <span>点击任意格快调</span><span>{segs}/{total} 格</span>
      </div>
    </div>
  );
}

function SliderStyleD() {
  const [val, setVal] = useState(72);
  const pct = (val / 120) * 100;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 4, width: '100%', paddingTop: 22, position: 'relative' }}>
      <span
        className="tabular"
        style={{
          position: 'absolute',
          top: 0,
          left: `clamp(26px, ${pct}%, calc(100% - 26px))`,
          transform: 'translateX(-50%)',
          padding: '2px 8px',
          borderRadius: 999,
          background: 'var(--studio-accent)',
          color: '#fff',
          fontSize: 10.5,
          fontWeight: 680,
          boxShadow: '0 4px 12px rgba(var(--studio-accent-rgb), 0.42)',
          pointerEvents: 'none',
          whiteSpace: 'nowrap',
        }}
      >
        +{val} MHz
      </span>
      <div style={{ position: 'relative', height: 14, display: 'flex', alignItems: 'center' }}>
        <div style={{ width: '100%', height: 5, borderRadius: 99, background: 'rgba(148,163,184,0.22)', overflow: 'hidden' }}>
          <div style={{ width: `${pct}%`, height: '100%', background: 'var(--studio-accent)' }} />
        </div>
        <div style={{ position: 'absolute', left: `calc(${pct}% - 7px)`, width: 14, height: 14, borderRadius: '50%', background: '#fff', border: '2.5px solid var(--studio-accent)', boxShadow: '0 2px 8px rgba(0,0,0,0.4)', pointerEvents: 'none' }} />
        <input type="range" min={0} max={120} step={5} value={val} onChange={(e) => setVal(Number(e.target.value))} style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', opacity: 0, margin: 0, cursor: 'default' }} />
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', padding: '2px 2px 0' }}>
        {[0, 30, 60, 90, 120].map((t) => (
          <div key={t} style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 2 }}>
            <span style={{ width: 1, height: 5, background: 'rgba(148,163,184,0.36)' }} />
            <span className="tabular" style={{ fontSize: 9, color: 'var(--studio-muted)' }}>{t}</span>
          </div>
        ))}
      </div>
    </div>
  );
}

function SliderStyleE() {
  const [val, setVal] = useState(82);
  const pct = (val / 120) * 100;
  const hot = val >= 80;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 7, width: '100%' }}>
      <div style={{ position: 'relative', height: 34, borderRadius: 999, background: 'rgba(148,163,184,0.16)', border: '1px solid var(--studio-hairline)', overflow: 'hidden' }}>
        <div style={{ position: 'absolute', inset: '0 auto 0 0', width: `${pct}%`, background: hot ? 'linear-gradient(90deg, #10b981 0%, #38a8ff 52%, #ff7a18 78%, #ff2438 100%)' : 'linear-gradient(90deg, #10b981 0%, #38a8ff 100%)', transition: 'width 70ms linear' }} />
        <div style={{ position: 'absolute', left: '66.6%', top: 0, bottom: 0, width: 2, background: 'rgba(255,255,255,0.65)', pointerEvents: 'none' }} title="推荐安全线 +80" />
        <div style={{ position: 'relative', zIndex: 1, height: '100%', padding: '0 13px', display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 12, fontWeight: 620, color: '#fff', textShadow: '0 1px 3px rgba(0,0,0,0.45)', pointerEvents: 'none' }}>
          <span>核心偏移</span>
          <span className="tabular">+{val} MHz</span>
        </div>
        <input type="range" min={0} max={120} step={5} value={val} onChange={(e) => setVal(Number(e.target.value))} style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', opacity: 0, margin: 0, cursor: 'default', zIndex: 2 }} />
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 10 }}>
        <span style={{ color: 'var(--studio-muted)' }}>白线为推荐上限 (+80)</span>
        <span style={{ padding: '1px 7px', borderRadius: 99, background: hot ? 'rgba(255,59,92,0.2)' : 'rgba(16,185,129,0.2)', color: hot ? '#ff6b81' : '#34d399', fontWeight: 620 }}>
          {hot ? '激进超频区' : '安全稳定区'}
        </span>
      </div>
    </div>
  );
}

function SliderStyleF() {
  const [val, setVal] = useState(60);
  const pct = (val / 120) * 100;
  return (
    <div style={{ width: '100%', height: 38, borderRadius: 999, background: 'rgba(148,163,184,0.16)', border: '1px solid var(--studio-hairline)', padding: 3, display: 'flex', alignItems: 'center', gap: 6 }}>
      <button type="button" onClick={() => setVal((v) => Math.max(0, v - 5))} style={{ width: 30, height: 30, borderRadius: '50%', border: 'none', background: 'rgba(255,255,255,0.09)', color: '#fff', fontSize: 15, fontWeight: 600, cursor: 'default', flexShrink: 0 }}>−</button>
      <div style={{ position: 'relative', flex: 1, height: '100%', borderRadius: 999, overflow: 'hidden', display: 'flex', alignItems: 'center' }}>
        <div style={{ position: 'absolute', inset: '0 auto 0 0', width: `${pct}%`, borderRadius: 999, background: 'linear-gradient(90deg, rgba(var(--studio-accent-rgb), 0.48), var(--studio-accent))', transition: 'width 70ms linear' }} />
        <div style={{ position: 'relative', zIndex: 1, width: '100%', padding: '0 10px', display: 'flex', justifyContent: 'space-between', fontSize: 11.5, fontWeight: 620, color: '#fff', textShadow: '0 1px 3px rgba(0,0,0,0.4)', pointerEvents: 'none' }}>
          <span>核心偏移</span>
          <span className="tabular">+{val} MHz</span>
        </div>
        <input type="range" min={0} max={120} step={5} value={val} onChange={(e) => setVal(Number(e.target.value))} style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', opacity: 0, margin: 0, cursor: 'default', zIndex: 2 }} />
      </div>
      <button type="button" onClick={() => setVal((v) => Math.min(120, v + 5))} style={{ width: 30, height: 30, borderRadius: '50%', border: 'none', background: 'rgba(255,255,255,0.09)', color: '#fff', fontSize: 15, fontWeight: 600, cursor: 'default', flexShrink: 0 }}>+</button>
    </div>
  );
}

/* ── 2. 显卡 / 性能 · 正负双向偏移调节 (-1000 ~ +1000 MHz) ── */
function BipolarOffsetCurrent() {
  const [val, setVal] = useState(120);
  return <MiniCapsule label="核心偏移" valueText={`${val >= 0 ? '+' : ''}${val} MHz`} value={val} min={-1000} max={1000} step={20} onChange={setVal} />;
}

function BipolarOffsetA() {
  const [val, setVal] = useState(240);
  const absPct = (Math.abs(val) / 1000) * 50;
  const isPos = val >= 0;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 6, width: '100%' }}>
      <div style={{ position: 'relative', height: 36, borderRadius: 999, background: 'rgba(148,163,184,0.16)', border: '1px solid var(--studio-hairline)', overflow: 'hidden' }}>
        <div
          style={{
            position: 'absolute',
            top: 0,
            bottom: 0,
            left: isPos ? '50%' : `${50 - absPct}%`,
            width: `${absPct}%`,
            background: isPos ? 'linear-gradient(90deg, rgba(91,237,99,0.5), #5bed63)' : 'linear-gradient(270deg, rgba(56,168,255,0.5), #38a8ff)',
            transition: 'all 70ms linear',
          }}
        />
        <div style={{ position: 'absolute', left: '50%', top: 0, bottom: 0, width: 2, background: 'rgba(255,255,255,0.72)', transform: 'translateX(-50%)', pointerEvents: 'none', zIndex: 1 }} />
        <div style={{ position: 'relative', zIndex: 1, height: '100%', padding: '0 14px', display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 12, fontWeight: 620, color: '#fff', textShadow: '0 1px 3px rgba(0,0,0,0.42)', pointerEvents: 'none' }}>
          <span>核心偏移</span>
          <span className="tabular">{val > 0 ? `+${val}` : val} MHz</span>
        </div>
        <input type="range" min={-1000} max={1000} step={20} value={val} onChange={(e) => setVal(Number(e.target.value))} style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', opacity: 0, margin: 0, cursor: 'default', zIndex: 2 }} />
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 10, color: 'var(--studio-muted)' }}>
        <span>-1000</span>
        <button type="button" className="pick-btn" style={{ height: 20, padding: '0 8px', fontSize: 9.5 }} onClick={() => setVal(0)}>归零 0</button>
        <span>+1000</span>
      </div>
    </div>
  );
}

function BipolarOffsetB() {
  const [val, setVal] = useState(-160);
  const pct = ((val + 1000) / 2000) * 100;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8, width: '100%' }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <strong className="tabular" style={{ fontSize: 15, color: val < 0 ? '#38a8ff' : val > 0 ? '#5bed63' : 'var(--studio-fg)' }}>
          {val > 0 ? `+${val}` : val} MHz
        </strong>
        <button type="button" className="pick-btn" style={{ height: 22 }} onClick={() => setVal(0)}>一键归零</button>
      </div>
      <div style={{ position: 'relative', height: 20, display: 'flex', alignItems: 'center' }}>
        <div style={{ width: '100%', height: 4, borderRadius: 99, background: 'rgba(148,163,184,0.22)' }} />
        <span style={{ position: 'absolute', left: '50%', width: 2, height: 14, background: 'rgba(255,255,255,0.6)', transform: 'translateX(-50%)', pointerEvents: 'none' }} />
        <span style={{ position: 'absolute', left: `calc(${pct}% - 7px)`, width: 14, height: 14, borderRadius: '50%', background: '#fff', border: `2.5px solid ${val < 0 ? '#38a8ff' : '#5bed63'}`, pointerEvents: 'none' }} />
        <input type="range" min={-1000} max={1000} step={20} value={val} onChange={(e) => { const n = Number(e.target.value); setVal(Math.abs(n) <= 40 ? 0 : n); }} style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', opacity: 0, margin: 0, cursor: 'default' }} />
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 9.5, color: 'var(--studio-muted)' }}>
        <span>-1000 降频</span><span>0 基准（磁吸）</span><span>+1000 超频</span>
      </div>
    </div>
  );
}

function BipolarOffsetC() {
  const [val, setVal] = useState(125);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 10 }}>
      <strong className="tabular" style={{ fontSize: 24, color: val < 0 ? '#38a8ff' : val > 0 ? '#5bed63' : 'var(--studio-fg)' }}>
        {val > 0 ? `+${val}` : val} <span style={{ fontSize: 12, color: 'var(--studio-muted)' }}>MHz</span>
      </strong>
      <div style={{ display: 'flex', gap: 5, flexWrap: 'wrap', justifyContent: 'center' }}>
        {[-100, -25, 0, 25, 100].map((d) => (
          <button
            key={d}
            type="button"
            className={`pick-btn ${d === 0 && val === 0 ? 'is-picked' : ''}`}
            style={{ height: 26, padding: '0 10px', fontSize: 11 }}
            onClick={() => setVal((v) => (d === 0 ? 0 : Math.max(-1000, Math.min(1000, v + d))))}
          >
            {d === 0 ? '归零' : d > 0 ? `+${d}` : d}
          </button>
        ))}
      </div>
    </div>
  );
}

function BipolarOffsetD() {
  const [val, setVal] = useState(200);
  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 8, width: '100%' }}>
      <div style={{ flex: 1 }}>
        <MiniCapsule label="核心偏移" valueText={`${val > 0 ? '+' : ''}${val} MHz`} value={val} min={-1000} max={1000} step={20} onChange={setVal} fill="linear-gradient(90deg, rgba(91,237,99,0.5), #5bed63)" />
      </div>
      {val !== 0 && (
        <button type="button" className="studio-btn" style={{ width: 32, height: 32, padding: 0, justifyContent: 'center', borderRadius: '50%' }} title="重置为 0" onClick={() => setVal(0)}>
          <MorphIcon icon={RotateCcw} size={13} color="currentColor" strokeWidth={2.2} />
        </button>
      )}
    </div>
  );
}

/* ── 3. 性能高级 · 精密数值步进与编辑框 (PPT / TDC / EDC / 电压) ── */
function NumericStepperCurrent() {
  const [val, setVal] = useState(55);
  return (
    <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
      <div style={{ display: 'flex', flexDirection: 'column' }}>
        <strong style={{ fontSize: 12 }}>PPT（总封装功耗）</strong>
        <span style={{ fontSize: 10, color: 'var(--studio-muted)' }}>推荐 55 W · 上限 120 W</span>
      </div>
      <div style={{ display: 'inline-flex', alignItems: 'center', borderRadius: 8, border: '1px solid var(--studio-border)', background: 'var(--studio-card)', height: 32 }}>
        <button type="button" onClick={() => setVal((v) => Math.max(45, v - 1))} style={{ width: 28, height: '100%', border: 'none', background: 'transparent', cursor: 'default' }}>−</button>
        <span className="tabular" style={{ minWidth: 38, textAlign: 'center', fontWeight: 650 }}>{val}</span>
        <button type="button" onClick={() => setVal((v) => Math.min(120, v + 1))} style={{ width: 28, height: '100%', border: 'none', background: 'transparent', cursor: 'default' }}>+</button>
      </div>
    </div>
  );
}

function NumericStepperA() {
  const [val, setVal] = useState(65);
  const pct = ((val - 45) / 75) * 100;
  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
      <div style={{ position: 'relative', flex: 1, height: 36, borderRadius: 999, border: '1px solid var(--studio-border)', background: 'rgba(148,163,184,0.12)', overflow: 'hidden', display: 'flex', alignItems: 'center', justifyContent: 'space-between', padding: '0 5px' }}>
        <div style={{ position: 'absolute', inset: 'auto 0 0 0', height: 3, width: `${pct}%`, background: 'var(--studio-accent)', transition: 'width 120ms ease' }} />
        <button type="button" onClick={() => setVal((v) => Math.max(45, v - 5))} style={{ width: 26, height: 26, borderRadius: '50%', border: 'none', background: 'rgba(255,255,255,0.08)', color: '#fff', cursor: 'default' }}>−</button>
        <span className="tabular" style={{ fontSize: 13, fontWeight: 680 }}>PPT · {val} W</span>
        <button type="button" onClick={() => setVal((v) => Math.min(120, v + 5))} style={{ width: 26, height: 26, borderRadius: '50%', border: 'none', background: 'rgba(255,255,255,0.08)', color: '#fff', cursor: 'default' }}>+</button>
      </div>
      <button type="button" className="pick-btn" style={{ height: 26 }} onClick={() => setVal(55)}>推荐</button>
    </div>
  );
}

function NumericStepperB() {
  const [val, setVal] = useState(70);
  const [dragX, setDragX] = useState<number | null>(null);
  const [startV, setStartV] = useState(70);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
      <div
        onPointerDown={(e) => {
          e.currentTarget.setPointerCapture(e.pointerId);
          setDragX(e.clientX);
          setStartV(val);
        }}
        onPointerMove={(e) => {
          if (dragX == null) return;
          const delta = Math.round((e.clientX - dragX) / 3);
          setVal(Math.max(45, Math.min(120, startV + delta)));
        }}
        onPointerUp={() => setDragX(null)}
        style={{ position: 'relative', height: 40, borderRadius: 12, border: dragX != null ? '1px solid var(--studio-accent)' : '1px solid var(--studio-border)', background: 'var(--studio-card)', overflow: 'hidden', display: 'flex', alignItems: 'center', justifyContent: 'space-between', padding: '0 14px', userSelect: 'none', cursor: 'default' }}
      >
        <div style={{ position: 'absolute', inset: 'auto 0 0 0', height: 4, width: `${((val - 45) / 75) * 100}%`, background: 'var(--studio-accent)' }} />
        <span style={{ fontSize: 12, color: 'var(--studio-muted)' }}>↔ 按住左右拖动调数</span>
        <strong className="tabular" style={{ fontSize: 16 }}>{val} W</strong>
      </div>
      <div style={{ fontSize: 10, color: 'var(--studio-muted)', textAlign: 'right' }}>范围 45–120 W · 松手即止</div>
    </div>
  );
}

function NumericStepperC() {
  const [val, setVal] = useState(80);
  return (
    <div style={{ padding: '10px 12px', borderRadius: 12, background: 'var(--studio-card)', border: '1px solid var(--studio-hairline)', display: 'flex', flexDirection: 'column', gap: 7 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <strong style={{ fontSize: 12 }}>PPT（总封装功耗）</strong>
        <div style={{ display: 'inline-flex', gap: 5, fontSize: 10 }}>
          <span className="studio-badge-tag">推荐 55</span>
          <span style={{ color: 'var(--studio-muted)', paddingTop: 2 }}>上限 120</span>
        </div>
      </div>
      <MiniCapsule label="目标" valueText={`${val} W`} value={val} min={45} max={120} step={1} onChange={setVal} height={28} />
    </div>
  );
}

function NumericStepperD() {
  const [val, setVal] = useState(55);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 5 }}>
        {[45, 55, 75, 95].map((p) => (
          <button key={p} type="button" onClick={() => setVal(p)} style={{ height: 28, borderRadius: 8, border: val === p ? '1px solid var(--studio-accent)' : '1px solid var(--studio-hairline)', background: val === p ? 'rgba(var(--studio-accent-rgb),0.2)' : 'var(--studio-card)', fontSize: 11, fontWeight: 620, cursor: 'default' }}>
            {p}W
          </button>
        ))}
      </div>
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 11.5 }}>
        <span style={{ color: 'var(--studio-muted)' }}>微调</span>
        <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
          <button type="button" className="pick-btn" style={{ width: 24, height: 24, padding: 0 }} onClick={() => setVal((v) => Math.max(45, v - 1))}>−</button>
          <strong className="tabular" style={{ width: 42, textAlign: 'center' }}>{val} W</strong>
          <button type="button" className="pick-btn" style={{ width: 24, height: 24, padding: 0 }} onClick={() => setVal((v) => Math.min(120, v + 1))}>+</button>
        </div>
      </div>
    </div>
  );
}

/* ── 4. 性能 · 功耗与温度墙联动调校区 (SPL / SPPT / 温度墙) ── */
function PowerTempCurrent() {
  const [spl, setSpl] = useState(55);
  const [sppt, setSppt] = useState(65);
  const [temp, setTemp] = useState(85);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
      <MiniCapsule label="温度墙" valueText={`${temp} °C`} value={temp} min={45} max={100} onChange={setTemp} height={28} />
      <MiniCapsule label="持续 SPL" valueText={`${spl} W`} value={spl} min={45} max={75} onChange={setSpl} height={28} />
      <MiniCapsule label="短时 SPPT" valueText={`${sppt} W`} value={sppt} min={45} max={75} onChange={setSppt} height={28} />
    </div>
  );
}

function PowerTempA() {
  const [spl, setSpl] = useState(52);
  const [sppt, setSppt] = useState(67);
  const delta = sppt - spl;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10.5 }}>
        <span style={{ color: 'var(--studio-muted)' }}>智能联动（SPL ≤ SPPT）</span>
        <span className="studio-badge-tag">爆发余量 +{delta}W</span>
      </div>
      <MiniCapsule
        label="持续 SPL"
        valueText={`${spl} W`}
        value={spl}
        min={45}
        max={75}
        onChange={(v) => {
          setSpl(v);
          if (v > sppt) setSppt(v);
        }}
        height={30}
      />
      <MiniCapsule
        label="短时 SPPT"
        valueText={`${sppt} W`}
        value={sppt}
        min={45}
        max={75}
        fill="linear-gradient(90deg, rgba(255,122,24,0.5), #ff3b5c)"
        onChange={(v) => {
          setSppt(v);
          if (v < spl) setSpl(v);
        }}
        height={30}
      />
    </div>
  );
}

function PowerTempB() {
  const [vals, setVals] = useState({ spl: 55, sppt: 65, temp: 85 });
  const items = [
    { k: 'spl' as const, label: 'SPL', unit: 'W', min: 45, max: 75, c: '#38a8ff' },
    { k: 'sppt' as const, label: 'SPPT', unit: 'W', min: 45, max: 75, c: '#ff7a18' },
    { k: 'temp' as const, label: '温墙', unit: '°C', min: 45, max: 100, c: '#ff3b5c' },
  ];
  return (
    <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 7 }}>
      {items.map((it) => (
        <div key={it.k} style={{ padding: '8px 6px', borderRadius: 10, background: 'var(--studio-card)', display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 5 }}>
          <span style={{ fontSize: 10, color: 'var(--studio-muted)' }}>{it.label}</span>
          <strong className="tabular" style={{ fontSize: 15, color: it.c }}>{vals[it.k]}{it.unit}</strong>
          <div style={{ display: 'flex', gap: 4 }}>
            <button type="button" className="pick-btn" style={{ width: 20, height: 20, padding: 0 }} onClick={() => setVals((s) => ({ ...s, [it.k]: Math.max(it.min, s[it.k] - 2) }))}>−</button>
            <button type="button" className="pick-btn" style={{ width: 20, height: 20, padding: 0 }} onClick={() => setVals((s) => ({ ...s, [it.k]: Math.min(it.max, s[it.k] + 2) }))}>+</button>
          </div>
        </div>
      ))}
    </div>
  );
}

function PowerTempC() {
  const [tier, setTier] = useState<'q' | 'b' | 'f'>('b');
  const [open, setOpen] = useState(false);
  const presets = { q: { spl: 45, sppt: 55, temp: 75 }, b: { spl: 55, sppt: 65, temp: 85 }, f: { spl: 75, sppt: 75, temp: 95 } };
  const cur = presets[tier];
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 5 }}>
        {([['q', '静音 45W'], ['b', '均衡 55W'], ['f', '满血 75W']] as const).map(([k, lbl]) => (
          <button key={k} type="button" onClick={() => setTier(k)} style={{ height: 30, borderRadius: 9, border: tier === k ? '1px solid var(--studio-accent)' : '1px solid var(--studio-hairline)', background: tier === k ? 'rgba(var(--studio-accent-rgb),0.2)' : 'var(--studio-card)', fontSize: 10.5, fontWeight: 620, cursor: 'default' }}>{lbl}</button>
        ))}
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 10.5 }}>
        <span className="tabular" style={{ color: 'var(--studio-muted)' }}>SPL {cur.spl}W · SPPT {cur.sppt}W · {cur.temp}°C</span>
        <button type="button" className="pick-btn" style={{ height: 22 }} onClick={() => setOpen((v) => !v)}>{open ? '收起' : '精调'}</button>
      </div>
      {open && <MiniCapsule label="温墙微调" valueText={`${cur.temp} °C`} value={cur.temp} min={45} max={100} onChange={() => {}} height={26} />}
    </div>
  );
}

/* ── 5. 风扇 · 转速数值调节 (1800–5800 RPM) ── */
function RpmTargetCurrent() {
  const [rpm, setRpm] = useState(3200);
  return <MiniCapsule label="共同固定" valueText={`${rpm} RPM`} value={rpm} min={1800} max={5800} step={100} onChange={setRpm} />;
}

function RpmTargetA() {
  const [rpm, setRpm] = useState(3400);
  const db = Math.round(24 + ((rpm - 1800) / 4000) * 28);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
      <MiniCapsule
        label={`目标转速 · ~${db} dB`}
        valueText={`${rpm} RPM`}
        value={rpm}
        min={1800}
        max={5800}
        step={100}
        fill="linear-gradient(90deg, #10b981 0%, #38a8ff 42%, #ff7a18 75%, #ff2438 100%)"
        onChange={setRpm}
      />
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 9.5, color: 'var(--studio-muted)' }}>
        <span>静音 &lt;32dB</span><span>均衡 38dB</span><span>高风压 48dB</span>
      </div>
    </div>
  );
}

function RpmTargetB() {
  const [rpm, setRpm] = useState(3000);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 5 }}>
        {([2200, 3000, 4200, 5800] as const).map((v) => (
          <button key={v} type="button" onClick={() => setRpm(v)} style={{ height: 26, borderRadius: 7, border: rpm === v ? '1px solid var(--studio-accent)' : '1px solid var(--studio-hairline)', background: rpm === v ? 'rgba(var(--studio-accent-rgb),0.2)' : 'var(--studio-card)', fontSize: 10.5, fontWeight: 600, cursor: 'default' }}>
            {v === 5800 ? '最高' : v}
          </button>
        ))}
      </div>
      <MiniCapsule label="精调转速" valueText={`${rpm} RPM`} value={rpm} min={1800} max={5800} step={100} onChange={setRpm} height={30} />
    </div>
  );
}

function RpmTargetC() {
  const [sync, setSync] = useState(true);
  const [cpuRpm, setCpuRpm] = useState(3200);
  const [gpuRpm, setGpuRpm] = useState(2900);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <span style={{ fontSize: 11, color: 'var(--studio-muted)' }}>双扇策略</span>
        <button type="button" className={`pick-btn ${sync ? 'is-picked' : ''}`} style={{ height: 22 }} onClick={() => setSync((v) => !v)}>
          {sync ? '已同步双扇' : '独立调节中'}
        </button>
      </div>
      <MiniCapsule label={sync ? 'CPU+GPU' : 'CPU 扇'} valueText={`${cpuRpm} RPM`} value={cpuRpm} min={1800} max={5800} step={100} onChange={(v) => { setCpuRpm(v); if (sync) setGpuRpm(v); }} height={28} />
      {!sync && <MiniCapsule label="GPU 扇" valueText={`${gpuRpm} RPM`} value={gpuRpm} min={1800} max={5800} step={100} fill="linear-gradient(90deg, rgba(91,237,99,0.5), #5bed63)" onChange={setGpuRpm} height={28} />}
    </div>
  );
}

function RpmTargetD() {
  const [rpm, setRpm] = useState(3600);
  const [maxOn, setMaxOn] = useState(false);
  const showRpm = maxOn ? '最高' : `${rpm}`;
  return (
    <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 12 }}>
      <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', minWidth: 74 }}>
        <strong className="tabular" style={{ fontSize: 22, color: maxOn ? '#ff5a5f' : 'var(--studio-accent)' }}>{showRpm}</strong>
        <span style={{ fontSize: 9.5, color: 'var(--studio-muted)' }}>{maxOn ? '强冷模式' : 'RPM'}</span>
      </div>
      <div style={{ display: 'flex', gap: 5, flexWrap: 'wrap', justifyContent: 'flex-end' }}>
        <button type="button" className="pick-btn" style={{ height: 28 }} onClick={() => { setMaxOn(false); setRpm((v) => Math.max(1800, v - 200)); }}>−200</button>
        <button type="button" className="pick-btn" style={{ height: 28 }} onClick={() => { setMaxOn(false); setRpm((v) => Math.min(5800, v + 200)); }}>+200</button>
        <button type="button" className={`pick-btn ${maxOn ? 'is-unsatisfied' : ''}`} style={{ height: 28, display: 'inline-flex', alignItems: 'center', gap: 4 }} onClick={() => setMaxOn((v) => !v)}>
          <MorphIcon icon={Snowflake} size={11.5} color="currentColor" /> 强冷
        </button>
      </div>
    </div>
  );
}

/* ── 6. 自动 · 自动调度阈值调节 (负载 % / 升温 / 降温 / 防抖秒数) ── */
function AutoThreshCurrent() {
  const [up, setUp] = useState(82);
  const [down, setDown] = useState(68);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
      <MiniCapsule label="升温触发" valueText={`${up} °C`} value={up} min={65} max={95} onChange={setUp} height={26} />
      <MiniCapsule label="降温回落" valueText={`${down} °C`} value={down} min={45} max={80} onChange={setDown} height={26} />
    </div>
  );
}

function AutoThreshA() {
  const [down, setDown] = useState(68);
  const [up, setUp] = useState(82);
  const left = ((down - 45) / 50) * 100;
  const width = Math.max(6, ((up - down) / 50) * 100);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10.5 }}>
        <span style={{ color: '#38a8ff' }}>降温回落 {down}°C</span>
        <span className="studio-badge-tag">迟滞带宽 {up - down}°C</span>
        <span style={{ color: '#ff5a5f' }}>升温触发 {up}°C</span>
      </div>
      <div style={{ position: 'relative', height: 26, borderRadius: 999, background: 'rgba(148,163,184,0.16)', overflow: 'hidden' }}>
        <div style={{ position: 'absolute', top: 0, bottom: 0, left: `${left}%`, width: `${width}%`, background: 'linear-gradient(90deg, #38a8ff, #ffaa2b, #ff3b5c)', borderRadius: 999, transition: 'all 140ms ease' }} />
      </div>
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8 }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 10.5 }}>
          <span>降温</span>
          <div style={{ display: 'inline-flex', gap: 3 }}>
            <button type="button" className="pick-btn" style={{ width: 22, height: 22, padding: 0 }} onClick={() => setDown((v) => Math.max(45, v - 2))}>−</button>
            <button type="button" className="pick-btn" style={{ width: 22, height: 22, padding: 0 }} onClick={() => setDown((v) => Math.min(up - 4, v + 2))}>+</button>
          </div>
        </div>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 10.5 }}>
          <span>升温</span>
          <div style={{ display: 'inline-flex', gap: 3 }}>
            <button type="button" className="pick-btn" style={{ width: 22, height: 22, padding: 0 }} onClick={() => setUp((v) => Math.max(down + 4, v - 2))}>−</button>
            <button type="button" className="pick-btn" style={{ width: 22, height: 22, padding: 0 }} onClick={() => setUp((v) => Math.min(95, v + 2))}>+</button>
          </div>
        </div>
      </div>
    </div>
  );
}

function AutoThreshB() {
  const [gpuLoad, setGpuLoad] = useState(45);
  const [hold, setHold] = useState(6);
  const [upTemp, setUpTemp] = useState(82);
  const chip = (txt: string, onClick: () => void) => (
    <button type="button" onClick={onClick} style={{ padding: '1px 8px', borderRadius: 6, border: '1px solid rgba(var(--studio-accent-rgb),0.55)', background: 'rgba(var(--studio-accent-rgb),0.18)', color: '#fff', fontWeight: 650, fontSize: 11, cursor: 'default' }}>{txt}</button>
  );
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10, fontSize: 11.5 }}>
      <div style={{ padding: '8px 10px', borderRadius: 10, background: 'var(--studio-card)', display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 5 }}>
        <span>GPU 负载 ≥</span>
        {chip(`${gpuLoad}%`, () => setGpuLoad((v) => (v >= 80 ? 25 : v + 10)))}
        <span>持续</span>
        {chip(`${hold}s`, () => setHold((v) => (v >= 16 ? 2 : v + 2)))}
        <span>→ 游戏</span>
      </div>
      <div style={{ padding: '8px 10px', borderRadius: 10, background: 'var(--studio-card)', display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 5 }}>
        <span>CPU 温度 ≥</span>
        {chip(`${upTemp}°C`, () => setUpTemp((v) => (v >= 92 ? 72 : v + 4)))}
        <span>→ 狂飙（点击蓝块步进）</span>
      </div>
    </div>
  );
}

function AutoThreshC() {
  const [vals, setVals] = useState({ load: 45, up: 82, down: 68, hold: 6 });
  const rows = [
    { k: 'load' as const, label: '触发负载', unit: '%', min: 15, max: 90, step: 5 },
    { k: 'up' as const, label: '升温触发', unit: '°C', min: 65, max: 95, step: 2 },
    { k: 'down' as const, label: '降温回落', unit: '°C', min: 45, max: 80, step: 2 },
    { k: 'hold' as const, label: '防抖驻留', unit: 's', min: 2, max: 20, step: 2 },
  ];
  return (
    <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 7 }}>
      {rows.map((r) => (
        <div key={r.k} style={{ padding: '7px 9px', borderRadius: 9, background: 'var(--studio-card)', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <div>
            <div style={{ fontSize: 9.5, color: 'var(--studio-muted)' }}>{r.label}</div>
            <strong className="tabular" style={{ fontSize: 13 }}>{vals[r.k]}{r.unit}</strong>
          </div>
          <div style={{ display: 'flex', gap: 3 }}>
            <button type="button" className="pick-btn" style={{ width: 20, height: 20, padding: 0 }} onClick={() => setVals((s) => ({ ...s, [r.k]: Math.max(r.min, s[r.k] - r.step) }))}>−</button>
            <button type="button" className="pick-btn" style={{ width: 20, height: 20, padding: 0 }} onClick={() => setVals((s) => ({ ...s, [r.k]: Math.min(r.max, s[r.k] + r.step) }))}>+</button>
          </div>
        </div>
      ))}
    </div>
  );
}

function AutoThreshD() {
  const [load, setLoad] = useState(45);
  const [up, setUp] = useState(82);
  const [down, setDown] = useState(68);
  const [hold, setHold] = useState(6);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
      <MiniCapsule label="游戏负载" valueText={`${load}%`} value={load} min={15} max={90} step={5} onChange={setLoad} height={24} />
      <MiniCapsule label="升温触发" valueText={`${up}°C`} value={up} min={65} max={95} onChange={setUp} height={24} />
      <MiniCapsule label="降温回落" valueText={`${down}°C`} value={down} min={45} max={80} onChange={setDown} height={24} />
      <MiniCapsule label="防抖时间" valueText={`${hold}s`} value={hold} min={2} max={20} onChange={setHold} height={24} />
    </div>
  );
}

/* ── 7. 灯光 · 亮度档位、速度倍率与 RGB / HEX 数值调节 ── */
function LightingNumCurrent() {
  const [b, setB] = useState(2);
  const [s, setS] = useState(1);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
      <MiniCapsule label="亮度" valueText={['关', '低', '中', '高'][b]} value={b} min={0} max={3} onChange={setB} height={28} />
      <MiniCapsule label="变色速度" valueText={`${s}×`} value={s} min={0.5} max={2} step={0.25} onChange={setS} height={28} />
    </div>
  );
}

function LightingNumA() {
  const [b, setB] = useState(2);
  const [s, setS] = useState(1);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 5 }}>
        {['关', '低', '中', '高'].map((lbl, i) => (
          <button key={lbl} type="button" onClick={() => setB(i)} style={{ height: 32, borderRadius: 9, border: b === i ? '1px solid var(--studio-accent)' : '1px solid var(--studio-hairline)', background: i <= b && b > 0 ? `rgba(var(--studio-accent-rgb), ${0.18 + i * 0.16})` : 'var(--studio-card)', color: '#fff', fontSize: 11.5, fontWeight: 620, cursor: 'default' }}>
            {lbl}
          </button>
        ))}
      </div>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 5 }}>
        {[0.5, 1, 1.5, 2].map((v) => (
          <button key={v} type="button" onClick={() => setS(v)} style={{ height: 24, borderRadius: 999, border: s === v ? '1px solid var(--studio-accent)' : '1px solid var(--studio-hairline)', background: s === v ? 'var(--studio-accent)' : 'transparent', color: s === v ? '#fff' : 'var(--studio-muted)', fontSize: 10.5, fontWeight: 600, cursor: 'default' }}>
            {v}×
          </button>
        ))}
      </div>
    </div>
  );
}

function LightingNumB() {
  const [r, setR] = useState(56);
  const [g, setG] = useState(168);
  const [b, setB] = useState(255);
  const hex = `#${[r, g, b].map((x) => x.toString(16).padStart(2, '0')).join('').toUpperCase()}`;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 2 }}>
        <span style={{ display: 'inline-flex', alignItems: 'center', gap: 7, fontSize: 11 }}>
          <span style={{ width: 16, height: 16, borderRadius: '50%', background: hex, boxShadow: `0 0 10px ${hex}` }} />
          <strong className="tabular">{hex}</strong>
        </span>
      </div>
      <MiniCapsule label="R 红" valueText={String(r)} value={r} min={0} max={255} fill="linear-gradient(90deg, rgba(255,59,92,0.5), #ff3b5c)" onChange={setR} height={24} />
      <MiniCapsule label="G 绿" valueText={String(g)} value={g} min={0} max={255} fill="linear-gradient(90deg, rgba(91,237,99,0.5), #5bed63)" onChange={setG} height={24} />
      <MiniCapsule label="B 蓝" valueText={String(b)} value={b} min={0} max={255} fill="linear-gradient(90deg, rgba(56,168,255,0.5), #38a8ff)" onChange={setB} height={24} />
    </div>
  );
}

function LightingNumC() {
  const [b, setB] = useState(2);
  const [s, setS] = useState(1.25);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8 }}>
        <MiniCapsule label="亮度" valueText={['关', '低', '中', '高'][b]} value={b} min={0} max={3} onChange={setB} height={34} />
        <MiniCapsule label="速度" valueText={`${s}×`} value={s} min={0.5} max={2} step={0.25} onChange={setS} height={34} />
      </div>
      <button type="button" className="pick-btn" style={{ alignSelf: 'flex-end', height: 24 }} onClick={() => setB((v) => (v === 0 ? 2 : 0))}>
        {b === 0 ? '恢复中亮度' : '一键熄灯'}
      </button>
    </div>
  );
}

function LightingNumD() {
  const [hue, setHue] = useState(208);
  const [b, setB] = useState(75);
  const col = `hsl(${hue} 95% 58%)`;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
      <div style={{ position: 'relative', height: 22, borderRadius: 999, background: 'linear-gradient(90deg,#ff2438,#ffaa2b,#10b981,#38a8ff,#a855f7,#ff2438)' }}>
        <span style={{ position: 'absolute', left: `calc(${(hue / 360) * 100}% - 8px)`, top: 3, width: 16, height: 16, borderRadius: '50%', background: '#fff', boxShadow: '0 2px 6px rgba(0,0,0,0.45)', pointerEvents: 'none' }} />
        <input type="range" min={0} max={360} value={hue} onChange={(e) => setHue(Number(e.target.value))} style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', opacity: 0, margin: 0, cursor: 'default' }} />
      </div>
      <MiniCapsule label="色相亮度" valueText={`${b}%`} value={b} min={0} max={100} fill={`linear-gradient(90deg, ${col}77, ${col})`} onChange={setB} height={32} />
    </div>
  );
}

/* ── 8. 全局 · 开关、分段选择与下拉控件 ── */
function ToggleSegCurrent() {
  return (
    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 11.5 }}>
      <span>Windows 电源模式</span>
      <div style={{ width: 148, height: 30, borderRadius: 8, border: '1px solid var(--studio-border)', background: 'var(--studio-card)', padding: '0 10px', display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
        <span>平衡</span><span style={{ opacity: 0.6 }}>▾</span>
      </div>
    </div>
  );
}

function ToggleSegA() {
  const [idx, setIdx] = useState(1);
  return (
    <div style={{ position: 'relative', display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', padding: 3, borderRadius: 999, background: 'rgba(148,163,184,0.16)', width: '100%' }}>
      <div style={{ position: 'absolute', top: 3, bottom: 3, left: 3, width: 'calc((100% - 6px) / 3)', borderRadius: 999, background: 'var(--studio-accent)', transform: `translate3d(${idx * 100}%, 0, 0)`, transition: 'transform 220ms cubic-bezier(0.22,1,0.36,1)' }} />
      {['能效', '平衡', '性能'].map((t, i) => (
        <button key={t} type="button" onClick={() => setIdx(i)} style={{ position: 'relative', zIndex: 1, height: 30, border: 'none', background: 'transparent', color: idx === i ? '#fff' : 'var(--studio-muted)', fontSize: 12, fontWeight: 620, cursor: 'default' }}>{t}</button>
      ))}
    </div>
  );
}

function ToggleSegB() {
  const [hz, setHz] = useState(240);
  return (
    <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 8 }}>
      {[60, 165, 240].map((v) => (
        <button key={v} type="button" onClick={() => setHz(v)} style={{ height: 34, borderRadius: 10, border: hz === v ? '1px solid var(--studio-accent)' : '1px solid var(--studio-hairline)', background: hz === v ? 'rgba(var(--studio-accent-rgb),0.2)' : 'var(--studio-card)', boxShadow: hz === v ? '0 0 14px rgba(var(--studio-accent-rgb),0.25)' : 'none', color: hz === v ? '#fff' : 'var(--studio-muted)', fontSize: 12, fontWeight: 620, cursor: 'default' }}>{v} Hz</button>
      ))}
    </div>
  );
}

function ToggleSegC() {
  const [idx, setIdx] = useState(2);
  return (
    <div style={{ position: 'relative', display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', borderBottom: '1px solid var(--studio-hairline)' }}>
      {['安静', '均衡', '狂飙'].map((t, i) => (
        <button key={t} type="button" onClick={() => setIdx(i)} style={{ height: 34, border: 'none', background: 'transparent', color: idx === i ? '#fff' : 'var(--studio-muted)', fontSize: 12, fontWeight: idx === i ? 650 : 500, cursor: 'default' }}>{t}</button>
      ))}
      <div style={{ position: 'absolute', bottom: -1, left: 0, width: '33.33%', height: 2.5, borderRadius: 99, background: 'var(--studio-accent)', boxShadow: '0 0 10px var(--studio-accent)', transform: `translate3d(${idx * 100}%, 0, 0)`, transition: 'transform 220ms cubic-bezier(0.22,1,0.36,1)' }} />
    </div>
  );
}

function ToggleSegD() {
  const [on, setOn] = useState([true, false]);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
      {['开机自动启动', '电源切换自动调刷'].map((lbl, i) => (
        <div key={lbl} style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 12 }}>
          <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
            <span style={{ width: 6, height: 6, borderRadius: '50%', background: on[i] ? '#34d399' : '#64748b', boxShadow: on[i] ? '0 0 8px #34d399' : 'none' }} />
            {lbl}
          </span>
          <button type="button" onClick={() => setOn((a) => a.map((v, k) => (k === i ? !v : v)))} style={{ width: 38, height: 20, borderRadius: 999, border: 'none', background: on[i] ? 'var(--studio-accent)' : 'rgba(148,163,184,0.28)', position: 'relative', cursor: 'default' }}>
            <span style={{ position: 'absolute', top: 2.5, left: on[i] ? 20 : 2.5, width: 15, height: 15, borderRadius: '50%', background: '#fff', transition: 'left 180ms ease' }} />
          </button>
        </div>
      ))}
    </div>
  );
}

/* ── 9. 全局 · 参数提交、恢复推荐与预设保存操作栏 ── */
function PresetActCurrent() {
  return (
    <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8 }}>
      <span className="studio-btn">使用预设 ▾</span>
      <span className="studio-btn">⋯</span>
    </div>
  );
}

function PresetActA() {
  const [dirty, setDirty] = useState(2);
  return (
    <div style={{ padding: '8px 12px', borderRadius: 999, background: 'rgba(15,23,42,0.88)', border: '1px solid rgba(var(--studio-accent-rgb),0.5)', boxShadow: '0 8px 24px rgba(0,0,0,0.45)', display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 10 }}>
      <span style={{ fontSize: 11 }}>{dirty > 0 ? `已修改 ${dirty} 项参数` : '已全部同步'}</span>
      <div style={{ display: 'flex', gap: 6 }}>
        <button type="button" className="pick-btn" style={{ height: 24 }} onClick={() => setDirty(0)}>放弃</button>
        <button type="button" className="pick-btn is-picked" style={{ height: 24 }} onClick={() => setDirty(dirty > 0 ? 0 : 2)}>{dirty > 0 ? '立即应用' : '模拟修改'}</button>
      </div>
    </div>
  );
}

function PresetActB() {
  const [dirty, setDirty] = useState(true);
  return (
    <div style={{ display: 'flex', justifyContent: 'center', alignItems: 'center', gap: 8 }}>
      <button type="button" className="studio-btn" style={{ borderRadius: 999, height: 30 }} onClick={() => setDirty(false)}>恢复推荐</button>
      <button type="button" className="studio-btn studio-btn-primary" style={{ borderRadius: 999, height: 30, position: 'relative' }} onClick={() => setDirty((v) => !v)}>
        {dirty && <span style={{ width: 6, height: 6, borderRadius: '50%', background: '#fde047' }} />}
        <span>{dirty ? '保存并应用' : '已同步 ✓'}</span>
      </button>
    </div>
  );
}

function PresetActC() {
  const [val, setVal] = useState(64);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10.5 }}>
        <span style={{ color: '#34d399', fontWeight: 620 }}>● 实时生效中（免点保存）</span>
        <span className="tabular" style={{ color: 'var(--studio-muted)' }}>当前 {val}W</span>
      </div>
      <div style={{ display: 'flex', alignItems: 'center', gap: 7 }}>
        <div style={{ flex: 1 }}>
          <MiniCapsule label="SPL" valueText={`${val} W`} value={val} min={45} max={75} onChange={setVal} height={28} />
        </div>
        {val !== 55 && (
          <button type="button" className="studio-btn" style={{ width: 28, height: 28, padding: 0, borderRadius: '50%', justifyContent: 'center' }} title="恢复默认 55W" onClick={() => setVal(55)}>
            <MorphIcon icon={RotateCcw} size={12.5} color="currentColor" strokeWidth={2.2} />
          </button>
        )}
      </div>
    </div>
  );
}

export const CONTROL_DEMO_GROUPS: ControlDemoGroup[] = [
  {
    id: 'slider-styles',
    scope: '全局',
    title: '拖动条视觉样式（6 套方案 A–F）',
    summary: '全控制台统一拖动条视觉语言，点击或拖动任意一条体验真实手感与反馈。',
    columns: 3,
    renderCurrent: () => <SliderStyleA />,
    variants: [
      { id: 'A', name: '液态全高胶囊（当前）', desc: '全圆角暗色槽 + 齐边渐变填充 + 内嵌左右白字', render: () => <SliderStyleA /> },
      { id: 'B', name: '磨砂胶囊 + 荧光指针线', desc: '柔雾渐变背景 + 右缘高亮发光竖针', render: () => <SliderStyleB /> },
      { id: 'C', name: 'LED 精密分段能量格', desc: '20 格分色发光刻度块，点击任意格直达', render: () => <SliderStyleC /> },
      { id: 'D', name: '纤细标尺 + 悬浮气泡', desc: '细轨精密刻度 + 跟随滑块的药丸数值气泡', render: () => <SliderStyleD /> },
      { id: 'E', name: '双色安全 / 超频分段', desc: '白线标明推荐上限，自动提示安全/激进区', render: () => <SliderStyleE /> },
      { id: 'F', name: '内联 ± 精密单行滑条', desc: '左右微步圆钮融合进同一枚胶囊，最省空间', render: () => <SliderStyleF /> },
    ],
  },
  {
    id: 'freq-offset-control',
    scope: '显卡 / 性能',
    title: '正负双向偏移调节（-1000 ~ +1000 MHz）',
    summary: '专门解决负值到正值偏移时“看不出 0 点在哪”的痛点，对比 4 种双向表达。',
    columns: 2,
    renderCurrent: () => <BipolarOffsetCurrent />,
    variants: [
      { id: 'A', name: '零点居中双向液态胶囊', desc: '0 点居中，负值向左冰蓝 / 正值向右翡翠绿', render: () => <BipolarOffsetA /> },
      { id: 'B', name: '双向刻度尺 + 归零磁吸', desc: '拖动靠近 0 自动吸附归零，清晰直读基准', render: () => <BipolarOffsetB /> },
      { id: 'C', name: '步进芯片速调矩阵', desc: '大号偏移读数 + -100/-25/归零/+25/+100', render: () => <BipolarOffsetC /> },
      { id: 'D', name: '液态胶囊 + 一键归零', desc: '非零时自动浮现右侧圆形复位按钮', render: () => <BipolarOffsetD /> },
    ],
  },
  {
    id: 'numeric-stepper',
    scope: '性能高级',
    title: '精密数值步进与编辑框（PPT / TDC / EDC / 电压）',
    summary: '替代传统枯燥小方框，对比 4 种更现代、更跟手的精密调参控件。',
    columns: 2,
    renderCurrent: () => <NumericStepperCurrent />,
    variants: [
      { id: 'A', name: '一体式磨砂步进胶囊', desc: '底缘微进度条 + 圆形 ± + 推荐一键复位', render: () => <NumericStepperA /> },
      { id: 'B', name: '指针左右拖拽调数框', desc: '直接按住数值框左右滑动无极调参', render: () => <NumericStepperB /> },
      { id: 'C', name: '紧凑微进度参数卡', desc: '推荐与上限徽章并列，配轻盈小胶囊滑轨', render: () => <NumericStepperC /> },
      { id: 'D', name: '常用档位速选 + 精调', desc: '45/55/75/95W 一键切换，下方细微步进', render: () => <NumericStepperD /> },
    ],
  },
  {
    id: 'temp-power-limits',
    scope: '性能',
    title: '功耗与温度墙联动调校区（SPL / SPPT / 温度墙）',
    summary: '对比智能防倒挂联动双轨、三列精密数字矩阵与场景快捷档。',
    columns: 3,
    renderCurrent: () => <PowerTempCurrent />,
    variants: [
      { id: 'A', name: 'SPL/SPPT 智能联动双轨', desc: '自动保持 SPL ≤ SPPT，实时显示爆发余量', render: () => <PowerTempA /> },
      { id: 'B', name: '三列精密数字矩阵', desc: '横排紧凑对比 SPL / SPPT / 温度墙', render: () => <PowerTempB /> },
      { id: 'C', name: '场景档位 + 展开精调', desc: '静音/均衡/满血一键切，需要再展开微调', render: () => <PowerTempC /> },
    ],
  },
  {
    id: 'rpm-target-control',
    scope: '风扇',
    title: '风扇转速数值调节（1800–5800 RPM）',
    summary: '对比声学分贝分区轨、常用转速锚点、双扇联动/独立与转速仪表按键。',
    columns: 2,
    renderCurrent: () => <RpmTargetCurrent />,
    variants: [
      { id: 'A', name: '声学分贝分区液态轨', desc: '静音 / 均衡 / 高风压渐变色带 + dB 估算', render: () => <RpmTargetA /> },
      { id: 'B', name: '常用转速锚点 + 精调轨', desc: '2200/3000/4200/最高 快选 + 下方精调', render: () => <RpmTargetB /> },
      { id: 'C', name: '双扇独立 / 联动切换', desc: '一键在双扇同步与 CPU/GPU 独立间切换', render: () => <RpmTargetC /> },
      { id: 'D', name: '大字读数 + 微步按键', desc: '紧凑数字锚点配 ±200 与一键强冷', render: () => <RpmTargetD /> },
    ],
  },
  {
    id: 'auto-threshold-tuning',
    scope: '自动',
    title: '自动调度阈值调节（负载 / 升降温 / 防抖秒数）',
    summary: '对比双端点迟滞温控带、自然语言内联芯片、2×2 阈值方卡与紧致参数表。',
    columns: 2,
    renderCurrent: () => <AutoThreshCurrent />,
    variants: [
      { id: 'A', name: '双端点迟滞温控区间条', desc: '直观展示降温回落与升温触发之间的带宽', render: () => <AutoThreshA /> },
      { id: 'B', name: '条件句内联数值芯片', desc: '像读句子一样直接点击蓝块修改阈值', render: () => <AutoThreshB /> },
      { id: 'C', name: '2×2 紧凑阈值方卡', desc: '四项核心阈值齐整排布，效率更高', render: () => <AutoThreshC /> },
      { id: 'D', name: '极简胶囊参数表', desc: '高密度 24px 迷你液态胶囊垂直排布', render: () => <AutoThreshD /> },
    ],
  },
  {
    id: 'lighting-numeric-control',
    scope: '灯光',
    title: '亮度档位、速度倍率与 RGB / HEX 调节',
    summary: '对比四格发光亮度块、RGB 三原色液态轨、双联胶囊与彩虹色相轨。',
    columns: 2,
    renderCurrent: () => <LightingNumCurrent />,
    variants: [
      { id: 'A', name: '四格发光亮度块 + 速度', desc: '按档位渐亮发光 + 圆角倍率药丸', render: () => <LightingNumA /> },
      { id: 'B', name: 'R / G / B 三原色独立轨', desc: '红绿蓝三条液态胶囊实时联动 HEX', render: () => <LightingNumB /> },
      { id: 'C', name: '亮度 / 速度双联胶囊', desc: '左右并排省高度 + 右下角一键熄灯', render: () => <LightingNumC /> },
      { id: 'D', name: '色相彩虹轨 + 亮度胶囊', desc: '色相滑条直接染亮下方亮度液态轨', render: () => <LightingNumD /> },
    ],
  },
  {
    id: 'toggle-segmented-controls',
    scope: '全局',
    title: '开关、分段选择与下拉控件',
    summary: '统一刷新率、电源计划、AC/DC 与常规布尔开关的交互质感。',
    columns: 2,
    renderCurrent: () => <ToggleSegCurrent />,
    variants: [
      { id: 'A', name: '弹簧滑块液态分段条', desc: '高亮胶囊顺滑横向滑动追踪选中项', render: () => <ToggleSegA /> },
      { id: 'B', name: '发光描边独立芯片组', desc: '独立圆角芯片 + 柔和主题外发光', render: () => <ToggleSegB /> },
      { id: 'C', name: '极简底线高亮页签', desc: '无边框文字 + 底部发光滑动指示线', render: () => <ToggleSegC /> },
      { id: 'D', name: '带状态灯开关行', desc: '微光状态 LED 与圆润拨动开关组合', render: () => <ToggleSegD /> },
    ],
  },
  {
    id: 'preset-slot-actions',
    scope: '全局',
    title: '参数提交、恢复推荐与预设保存操作栏',
    summary: '对比底部悬浮变更条、顶栏双胶囊操作与免保存即时生效模式。',
    columns: 3,
    renderCurrent: () => <PresetActCurrent />,
    variants: [
      { id: 'A', name: '底部悬浮变更条', desc: '改动参数时浮现，一键放弃或立即应用', render: () => <PresetActA /> },
      { id: 'B', name: '顶栏紧凑双胶囊', desc: '恢复推荐 + 带未保存黄点的保存应用', render: () => <PresetActB /> },
      { id: 'C', name: '实时生效 + 单项复位', desc: '免点保存，右侧小图标可随时单独还原', render: () => <PresetActC /> },
    ],
  },
];
