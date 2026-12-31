import { useEffect, useState, type ReactNode } from 'react';
import { MorphIcon } from 'morphicons/react';
import {
  Activity,
  BatteryCharging,
  ChevronRight,
  Clock,
  Fan,
  Flame,
  Gamepad2,
  Gauge,
  Gpu,
  House,
  LaptopMinimalCheck,
  Layers2,
  Leaf,
  Lightbulb,
  Monitor,
  MonitorUp,
  PanelLeftClose,
  PanelLeftOpen,
  Settings,
  SlidersHorizontal,
  Snowflake,
  Sparkles,
  Wind,
  Zap,
} from 'lucide';
import type { VariantChoice } from './iconCatalog';

export interface PanelDemoGroup {
  id: string;
  page: string;
  title: string;
  summary: string;
  layout: 'grid3' | 'stack';
  variants: [
    { id: VariantChoice; name: string; desc: string; render: () => ReactNode },
    { id: VariantChoice; name: string; desc: string; render: () => ReactNode },
    { id: VariantChoice; name: string; desc: string; render: () => ReactNode },
  ];
}

const MODE_LIST = [
  { id: 'office', label: '办公', watts: '45W', color: '#38a8ff', rgb: '56, 168, 255', icon: LaptopMinimalCheck },
  { id: 'gaming', label: '游戏', watts: '120W', color: '#ff7a18', rgb: '255, 122, 24', icon: Gamepad2 },
  { id: 'turbo', label: '狂飙', watts: '140W', color: '#ff2438', rgb: '255, 36, 56', icon: Zap },
  { id: 'custom', label: '自定义', watts: '自由', color: '#b666ff', rgb: '182, 102, 255', icon: SlidersHorizontal },
] as const;

/* ── 1. 首页 · 性能模式切换栏 ── */
function ModeBarDemoA() {
  const [idx, setIdx] = useState(2);
  const [sub, setSub] = useState(1);
  const cur = MODE_LIST[idx];
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ position: 'relative', display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', padding: 4, borderRadius: 12, background: 'rgba(255,255,255,0.05)', border: '1px solid var(--studio-hairline)' }}>
        <div
          style={{
            position: 'absolute',
            top: 4,
            bottom: 4,
            left: 4,
            width: 'calc((100% - 8px) / 4)',
            borderRadius: 9,
            background: `rgba(${cur.rgb}, 0.24)`,
            border: `1px solid rgba(${cur.rgb}, 0.62)`,
            transform: `translate3d(${idx * 100}%, 0, 0)`,
            transition: 'transform 280ms cubic-bezier(0.22, 1, 0.36, 1), background 240ms ease, border-color 240ms ease',
            pointerEvents: 'none',
          }}
        />
        {MODE_LIST.map((m, i) => (
          <button
            key={m.id}
            type="button"
            onClick={() => setIdx(i)}
            style={{ position: 'relative', zIndex: 1, height: 42, border: 'none', background: 'transparent', display: 'inline-flex', alignItems: 'center', justifyContent: 'center', gap: 7, fontSize: 13, fontWeight: idx === i ? 640 : 520, color: idx === i ? '#fff' : 'var(--studio-muted)', cursor: 'default' }}
          >
            <MorphIcon icon={m.icon} size={16} color={idx === i ? '#fff' : 'currentColor'} strokeWidth={1.9} />
            <span>{m.label}</span>
          </button>
        ))}
      </div>
      {(cur.id === 'turbo' || cur.id === 'custom') && (
        <div style={{ display: 'flex', gap: 6, justifyContent: 'center' }}>
          {(cur.id === 'turbo' ? ['静音狂飙', '默认狂飙', '极限狂飙'] : ['静音创作者', '平衡高能', '极客释放']).map((lbl, i) => (
            <button
              key={lbl}
              type="button"
              onClick={() => setSub(i)}
              style={{
                height: 26,
                padding: '0 12px',
                borderRadius: 999,
                border: sub === i ? `1px solid rgba(${cur.rgb}, 0.65)` : '1px solid var(--studio-hairline)',
                background: sub === i ? `rgba(${cur.rgb}, 0.22)` : 'var(--studio-card)',
                color: sub === i ? 'var(--studio-fg)' : 'var(--studio-muted)',
                fontSize: 11.5,
                fontWeight: sub === i ? 620 : 500,
                cursor: 'default',
                transition: 'all 180ms ease',
              }}
            >
              {lbl}
            </button>
          ))}
        </div>
      )}
    </div>
  );
}

function ModeBarDemoB() {
  const [idx, setIdx] = useState(1);
  return (
    <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 10 }}>
      {MODE_LIST.map((m, i) => {
        const active = idx === i;
        return (
          <button
            key={m.id}
            type="button"
            onClick={() => setIdx(i)}
            style={{
              position: 'relative',
              height: 68,
              padding: '0 12px',
              borderRadius: 12,
              border: active ? `1px solid rgba(${m.rgb}, 0.7)` : '1px solid var(--studio-hairline)',
              background: active ? `linear-gradient(155deg, rgba(${m.rgb}, 0.26), rgba(${m.rgb}, 0.08))` : 'var(--studio-card)',
              boxShadow: active ? `0 8px 20px rgba(${m.rgb}, 0.20)` : 'none',
              transform: active ? 'translateY(-2px)' : 'none',
              display: 'flex',
              flexDirection: 'column',
              alignItems: 'flex-start',
              justifyContent: 'center',
              gap: 3,
              cursor: 'default',
              overflow: 'hidden',
              transition: 'all 220ms cubic-bezier(0.22, 1, 0.36, 1)',
            }}
          >
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
              <MorphIcon icon={m.icon} size={15} color={active ? m.color : 'var(--studio-muted)'} strokeWidth={2} />
              <span style={{ fontSize: 13, fontWeight: 640, color: active ? 'var(--studio-fg)' : 'var(--studio-muted)' }}>{m.label}</span>
            </div>
            <span className="tabular" style={{ fontSize: 10.5, color: 'var(--studio-muted)' }}>目标 {m.watts}</span>
            <span
              style={{
                position: 'absolute',
                left: 12,
                right: 12,
                bottom: 0,
                height: 2.5,
                borderRadius: 99,
                background: m.color,
                opacity: active ? 1 : 0,
                transform: active ? 'scaleX(1)' : 'scaleX(0.3)',
                transition: 'all 240ms cubic-bezier(0.22, 1, 0.36, 1)',
              }}
            />
          </button>
        );
      })}
    </div>
  );
}

function ModeBarDemoC() {
  const [idx, setIdx] = useState(0);
  const cur = MODE_LIST[idx];
  return (
    <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 16, padding: '8px 14px', borderRadius: 999, background: 'var(--studio-card)', border: '1px solid var(--studio-hairline)' }}>
      <div style={{ display: 'flex', gap: 4, flex: 1 }}>
        {MODE_LIST.map((m, i) => {
          const active = idx === i;
          return (
            <button
              key={m.id}
              type="button"
              onClick={() => setIdx(i)}
              style={{
                flex: active ? 1.35 : 1,
                height: 36,
                borderRadius: 999,
                border: 'none',
                background: active ? m.color : 'transparent',
                color: active ? '#fff' : 'var(--studio-muted)',
                fontSize: 12.5,
                fontWeight: active ? 640 : 520,
                display: 'inline-flex',
                alignItems: 'center',
                justifyContent: 'center',
                gap: 6,
                cursor: 'default',
                transition: 'all 260ms cubic-bezier(0.22, 1, 0.36, 1)',
              }}
            >
              <MorphIcon icon={m.icon} size={15} color={active ? '#fff' : 'currentColor'} strokeWidth={1.9} />
              <span>{m.label}</span>
            </button>
          );
        })}
      </div>
      <span className="tabular" style={{ fontSize: 11, fontWeight: 600, color: cur.color, paddingRight: 4, whiteSpace: 'nowrap' }}>
        {cur.watts}
      </span>
    </div>
  );
}

/* ── 2. 首页 · 硬件遥测双联卡 ── */
function useSimPulse() {
  const [tick, setTick] = useState(0);
  useEffect(() => {
    const t = window.setInterval(() => setTick((v) => v + 1), 900);
    return () => window.clearInterval(t);
  }, []);
  return tick;
}

function TelemetryDemoA() {
  const tick = useSimPulse();
  const cpuT = 56 + Math.round(Math.sin(tick * 0.7) * 6);
  const gpuT = 49 + Math.round(Math.cos(tick * 0.5) * 5);
  const r = 26;
  const circ = 2 * Math.PI * r * 0.75;
  return (
    <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10 }}>
      {[
        { label: 'CPU', temp: cpuT, power: 42, color: '#ff3b5c' },
        { label: 'GPU', temp: gpuT, power: 36, color: '#38a8ff' },
      ].map((d) => {
        const dash = ((d.temp - 30) / 70) * circ;
        return (
          <div key={d.label} style={{ padding: 12, borderRadius: 12, background: 'var(--studio-card)', border: '1px solid var(--studio-hairline)', display: 'flex', alignItems: 'center', gap: 10 }}>
            <svg width="64" height="64" viewBox="0 0 64 64" style={{ flexShrink: 0 }}>
              <circle cx="32" cy="32" r={r} fill="none" stroke="rgba(148,163,184,0.2)" strokeWidth="5" strokeDasharray={`${circ} 999`} strokeLinecap="round" transform="rotate(135 32 32)" />
              <circle cx="32" cy="32" r={r} fill="none" stroke={d.color} strokeWidth="5" strokeDasharray={`${Math.max(6, dash)} 999`} strokeLinecap="round" transform="rotate(135 32 32)" style={{ transition: 'stroke-dasharray 700ms ease' }} />
              <text x="32" y="36" textAnchor="middle" fill="var(--studio-fg)" fontSize="13" fontWeight="700">{d.temp}°</text>
            </svg>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              <strong style={{ fontSize: 12 }}>{d.label}</strong>
              <span className="tabular" style={{ fontSize: 10.5, color: 'var(--studio-muted)' }}>{d.power} W</span>
            </div>
          </div>
        );
      })}
    </div>
  );
}

function TelemetryDemoB() {
  const tick = useSimPulse();
  const cpuT = 58 + Math.round(Math.sin(tick * 0.6) * 5);
  const gpuT = 51 + Math.round(Math.cos(tick * 0.6) * 4);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
      {[
        { label: '处理器 CPU', temp: cpuT, load: 34 + (tick % 9), color: '#ff3b5c' },
        { label: '显卡 GPU', temp: gpuT, load: 22 + (tick % 7), color: '#38a8ff' },
      ].map((d) => (
        <div key={d.label} style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
            <span style={{ fontSize: 11.5, color: 'var(--studio-muted)' }}>{d.label} · {d.load}%</span>
            <strong className="tabular" style={{ fontSize: 22, fontWeight: 700, color: 'var(--studio-fg)' }}>{d.temp} °C</strong>
          </div>
          <div style={{ height: 6, borderRadius: 999, background: 'rgba(148,163,184,0.18)', overflow: 'hidden' }}>
            <div style={{ height: '100%', width: `${d.temp}%`, borderRadius: 999, background: `linear-gradient(90deg, ${d.color}88, ${d.color})`, transition: 'width 650ms ease' }} />
          </div>
        </div>
      ))}
    </div>
  );
}

function TelemetryDemoC() {
  const tick = useSimPulse();
  const items = [
    { k: 'CPU', v: `${55 + (tick % 5)} °C`, s: '42 W' },
    { k: 'GPU', v: `${48 + (tick % 4)} °C`, s: '34 W' },
    { k: '内存', v: '15.2 GB', s: '48%' },
    { k: '存储', v: '834 GB', s: '59%' },
  ];
  return (
    <div style={{ display: 'grid', gridTemplateColumns: '1fr 1px 1fr', borderRadius: 12, background: 'var(--studio-card)', border: '1px solid var(--studio-hairline)', padding: '6px 0' }}>
      {items.map((it, i) => (
        <div key={it.k} style={{ display: 'contents' }}>
          <div style={{ padding: '10px 14px', borderTop: i >= 2 ? '1px solid var(--studio-hairline)' : 'none', display: 'flex', flexDirection: 'column', gap: 1 }}>
            <span style={{ fontSize: 10.5, color: 'var(--studio-muted)' }}>{it.k}</span>
            <strong className="tabular" style={{ fontSize: 16, fontWeight: 700 }}>{it.v}</strong>
            <span className="tabular" style={{ fontSize: 10, color: 'var(--studio-muted)' }}>{it.s}</span>
          </div>
          {i % 2 === 0 && <div style={{ width: 1, background: 'var(--studio-hairline)' }} />}
        </div>
      ))}
    </div>
  );
}

/* ── 3. 性能页 · 基础调校滑轨控件 ── */
function SliderDemoA() {
  const [val, setVal] = useState(62);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <span style={{ fontSize: 12.5, fontWeight: 600 }}>持续功耗 SPL</span>
        <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
          <button type="button" className="pick-btn" style={{ width: 24, height: 24, padding: 0 }} onClick={() => setVal((v) => Math.max(45, v - 1))}>-</button>
          <span className="tabular" style={{ width: 44, textAlign: 'center', fontWeight: 700 }}>{val} W</span>
          <button type="button" className="pick-btn" style={{ width: 24, height: 24, padding: 0 }} onClick={() => setVal((v) => Math.min(75, v + 1))}>+</button>
        </div>
      </div>
      <div style={{ position: 'relative' }}>
        <input type="range" className="studio-slider" min={45} max={75} value={val} onChange={(e) => setVal(Number(e.target.value))} style={{ background: `linear-gradient(90deg, var(--studio-accent) ${((val - 45) / 30) * 100}%, rgba(148,163,184,0.22) 0%)` }} />
        <div style={{ position: 'absolute', left: `${((55 - 45) / 30) * 100}%`, top: 1, width: 2, height: 11, background: '#fff', borderRadius: 2, pointerEvents: 'none' }} title="推荐值 55W" />
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10, color: 'var(--studio-muted)' }}>
        <span>45 W</span><span>推荐 55 W</span><span>75 W</span>
      </div>
    </div>
  );
}

function SliderDemoB() {
  const [val, setVal] = useState(64);
  const pct = ((val - 45) / 30) * 100;
  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
      <div style={{ position: 'relative', flex: 1, height: 34, borderRadius: 999, background: 'rgba(148,163,184,0.16)', overflow: 'hidden' }}>
        <div style={{ position: 'absolute', inset: '0 auto 0 0', width: `${pct}%`, background: 'linear-gradient(90deg, rgba(var(--studio-accent-rgb), 0.55), var(--studio-accent))', transition: 'width 80ms linear' }} />
        <div style={{ position: 'relative', zIndex: 1, height: '100%', padding: '0 14px', display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 11.5, fontWeight: 600, color: '#fff', pointerEvents: 'none' }}>
          <span>持续功耗</span>
          <span className="tabular">{val} W</span>
        </div>
        <input type="range" min={45} max={75} value={val} onChange={(e) => setVal(Number(e.target.value))} style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', opacity: 0, cursor: 'default', zIndex: 2 }} />
      </div>
    </div>
  );
}

function SliderDemoC() {
  const [val, setVal] = useState(69);
  const pct = ((val - 45) / 30) * 100;
  const hot = val >= 68;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12 }}>
        <span style={{ fontWeight: 600 }}>短时功耗 SPPT</span>
        <span className="tabular" style={{ color: hot ? '#ff5a5f' : 'var(--studio-accent)', fontWeight: 700 }}>{val} W {hot ? '· 激进区' : '· 安全区'}</span>
      </div>
      <input
        type="range"
        className="studio-slider"
        min={45}
        max={75}
        value={val}
        onChange={(e) => setVal(Number(e.target.value))}
        style={{ background: `linear-gradient(90deg, #10b981 0%, #38a8ff 52%, #ff7a18 76%, #ff2438 100%)` }}
      />
      <div style={{ height: 3, borderRadius: 99, background: hot ? 'rgba(255,36,56,0.45)' : 'rgba(var(--studio-accent-rgb),0.25)', width: `${pct}%`, transition: 'all 180ms ease' }} />
    </div>
  );
}

/* ── 4. 性能页 · CPU 运行边界可视化 ── */
function BoundaryDemoA({ load }: { load: number }) {
  const r1 = 56;
  const r2 = 43;
  const half1 = Math.PI * r1;
  const half2 = Math.PI * r2;
  const freq = (2.4 + (load / 100) * 2.6).toFixed(2);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center' }}>
      <svg width="160" height="96" viewBox="0 0 160 96">
        <path d="M 24 84 A 56 56 0 0 1 136 84" fill="none" stroke="rgba(148,163,184,0.18)" strokeWidth="8" strokeLinecap="round" />
        <path d="M 24 84 A 56 56 0 0 1 136 84" fill="none" stroke="var(--studio-accent)" strokeWidth="8" strokeLinecap="round" strokeDasharray={`${(load / 100) * half1} 999`} style={{ transition: 'stroke-dasharray 260ms ease' }} />
        <path d="M 37 84 A 43 43 0 0 1 123 84" fill="none" stroke="rgba(148,163,184,0.15)" strokeWidth="6" strokeLinecap="round" />
        <path d="M 37 84 A 43 43 0 0 1 123 84" fill="none" stroke="#ff5a5f" strokeWidth="6" strokeLinecap="round" strokeDasharray={`${Math.min(1, load / 110) * half2} 999`} style={{ transition: 'stroke-dasharray 260ms ease' }} />
        <text x="80" y="70" textAnchor="middle" fill="var(--studio-fg)" fontSize="18" fontWeight="700">{freq}</text>
        <text x="80" y="84" textAnchor="middle" fill="var(--studio-muted)" fontSize="10">GHz</text>
      </svg>
    </div>
  );
}

function BoundaryDemoB({ load }: { load: number }) {
  const f = 0.35 + (load / 100) * 0.6;
  const p = 0.25 + (load / 100) * 0.7;
  const t = 0.3 + (load / 100) * 0.58;
  const h = 0.9 - (load / 100) * 0.55;
  const cx = 76;
  const cy = 52;
  const rad = 38;
  const pts = `${cx},${cy - rad * f} ${cx + rad * p},${cy} ${cx},${cy + rad * t} ${cx - rad * h},${cy}`;
  return (
    <div style={{ display: 'flex', justifyContent: 'center' }}>
      <svg width="152" height="104" viewBox="0 0 152 104">
        <polygon points={`${cx},${cy - rad} ${cx + rad},${cy} ${cx},${cy + rad} ${cx - rad},${cy}`} fill="none" stroke="rgba(148,163,184,0.26)" strokeWidth="1" />
        <polygon points={pts} fill="rgba(var(--studio-accent-rgb), 0.25)" stroke="var(--studio-accent)" strokeWidth="2" style={{ transition: 'all 260ms cubic-bezier(0.22, 1, 0.36, 1)' }} />
        <text x={cx} y="9" textAnchor="middle" fill="var(--studio-muted)" fontSize="9.5">频率</text>
        <text x="134" y={cy + 3} textAnchor="middle" fill="var(--studio-muted)" fontSize="9.5">功耗</text>
        <text x={cx} y="100" textAnchor="middle" fill="var(--studio-muted)" fontSize="9.5">温度</text>
        <text x="18" y={cy + 3} textAnchor="middle" fill="var(--studio-muted)" fontSize="9.5">余量</text>
      </svg>
    </div>
  );
}

function BoundaryDemoC({ load }: { load: number }) {
  const rows = [
    { label: 'SPL', val: `${Math.round(25 + load * 0.5)} / 75 W`, pct: 33 + load * 0.67, color: 'var(--studio-accent)' },
    { label: 'SPPT', val: `${Math.round(30 + load * 0.62)} / 92 W`, pct: 30 + load * 0.7, color: '#ff7a18' },
    { label: '温墙', val: `${Math.round(45 + load * 0.45)} / 95 °C`, pct: 45 + load * 0.52, color: '#ff3b5c' },
  ];
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      {rows.map((r) => (
        <div key={r.label} style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10.5 }}>
            <strong style={{ color: 'var(--studio-fg)' }}>{r.label}</strong>
            <span className="tabular" style={{ color: 'var(--studio-muted)' }}>{r.val}</span>
          </div>
          <div style={{ height: 7, borderRadius: 999, background: 'rgba(148,163,184,0.16)', overflow: 'hidden' }}>
            <div style={{ height: '100%', width: `${Math.min(100, r.pct)}%`, borderRadius: 999, background: r.color, transition: 'width 240ms ease' }} />
          </div>
        </div>
      ))}
    </div>
  );
}

function BoundaryWrapper({ mode }: { mode: 'A' | 'B' | 'C' }) {
  const [load, setLoad] = useState(64);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      {mode === 'A' ? <BoundaryDemoA load={load} /> : mode === 'B' ? <BoundaryDemoB load={load} /> : <BoundaryDemoC load={load} />}
      <div style={{ display: 'flex', alignItems: 'center', gap: 8, paddingTop: 6, borderTop: '1px solid var(--studio-hairline)' }}>
        <span style={{ fontSize: 10, color: 'var(--studio-muted)', whiteSpace: 'nowrap' }}>模拟负载</span>
        <input type="range" className="studio-slider" min={10} max={100} value={load} onChange={(e) => setLoad(Number(e.target.value))} style={{ background: `linear-gradient(90deg, var(--studio-accent) ${load}%, rgba(148,163,184,0.22) 0%)` }} />
        <span className="tabular" style={{ fontSize: 10, fontWeight: 600, width: 32, textAlign: 'right' }}>{load}%</span>
      </div>
    </div>
  );
}

/* ── 5. 显卡页 · MUX 切换与信号链路 ── */
const MUX_ITEMS = [
  { id: 'hybrid', label: '混合输出', sub: '平衡续航与性能', icon: Layers2, color: '#38a8ff' },
  { id: 'discrete', label: '独显直连', sub: '最低延迟满血帧率', icon: MonitorUp, color: '#ff3b5c' },
  { id: 'integrated', label: '核显模式', sub: '极致安静长续航', icon: Leaf, color: '#10b981' },
] as const;

function MuxDemoA() {
  const [cur, setCur] = useState('hybrid');
  return (
    <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 8 }}>
      {MUX_ITEMS.map((m) => {
        const on = cur === m.id;
        return (
          <button key={m.id} type="button" onClick={() => setCur(m.id)} style={{ position: 'relative', padding: '12px 8px', borderRadius: 10, border: on ? `1px solid ${m.color}` : '1px solid var(--studio-hairline)', background: on ? `${m.color}22` : 'var(--studio-card)', display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 5, cursor: 'default', overflow: 'hidden', transition: 'all 200ms ease' }}>
            <span style={{ position: 'absolute', top: 0, left: 0, right: 0, height: 2.5, background: on ? m.color : 'transparent' }} />
            <MorphIcon icon={m.icon} size={18} color={on ? m.color : 'var(--studio-muted)'} strokeWidth={1.9} />
            <span style={{ fontSize: 11.5, fontWeight: 600 }}>{m.label}</span>
          </button>
        );
      })}
    </div>
  );
}

function MuxDemoB() {
  const [cur, setCur] = useState<'hybrid' | 'discrete' | 'integrated'>('discrete');
  const activeColor = MUX_ITEMS.find((m) => m.id === cur)!.color;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', padding: 3, borderRadius: 9, background: 'var(--studio-card)' }}>
        {MUX_ITEMS.map((m) => (
          <button key={m.id} type="button" onClick={() => setCur(m.id)} style={{ height: 26, borderRadius: 7, border: 'none', background: cur === m.id ? activeColor : 'transparent', color: cur === m.id ? '#fff' : 'var(--studio-muted)', fontSize: 11, fontWeight: 600, cursor: 'default', transition: 'all 180ms ease' }}>
            {m.label}
          </button>
        ))}
      </div>
      <svg width="100%" height="44" viewBox="0 0 240 44">
        <rect x="6" y="8" width="52" height="28" rx="6" fill="none" stroke={cur === 'discrete' ? 'rgba(148,163,184,0.35)' : '#10b981'} strokeWidth="1.5" />
        <text x="32" y="25" textAnchor="middle" fill="var(--studio-fg)" fontSize="9.5">iGPU</text>
        <rect x="94" y="8" width="52" height="28" rx="6" fill="none" stroke={cur === 'integrated' ? 'rgba(148,163,184,0.35)' : '#ff3b5c'} strokeWidth="1.5" />
        <text x="120" y="25" textAnchor="middle" fill="var(--studio-fg)" fontSize="9.5">dGPU</text>
        <rect x="182" y="8" width="52" height="28" rx="6" fill="none" stroke={activeColor} strokeWidth="1.8" />
        <text x="208" y="25" textAnchor="middle" fill="var(--studio-fg)" fontSize="9.5">主屏</text>
        <line x1="58" y1="22" x2="94" y2="22" stroke={cur === 'hybrid' ? activeColor : 'rgba(148,163,184,0.22)'} strokeWidth="2" className={cur === 'hybrid' ? 'flow-dash' : ''} />
        <line x1="146" y1="22" x2="182" y2="22" stroke={cur !== 'integrated' ? activeColor : 'rgba(148,163,184,0.22)'} strokeWidth="2" className={cur !== 'integrated' ? 'flow-dash' : ''} />
      </svg>
    </div>
  );
}

function MuxDemoC() {
  const [cur, setCur] = useState('hybrid');
  const active = MUX_ITEMS.find((m) => m.id === cur)!;
  return (
    <div style={{ display: 'grid', gridTemplateColumns: '1fr 78px', gap: 10, alignItems: 'center' }}>
      <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
        {MUX_ITEMS.map((m) => (
          <button key={m.id} type="button" onClick={() => setCur(m.id)} style={{ padding: '6px 9px', borderRadius: 8, border: cur === m.id ? `1px solid ${m.color}` : '1px solid transparent', background: cur === m.id ? `${m.color}1e` : 'var(--studio-card)', display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 11, fontWeight: cur === m.id ? 620 : 500, cursor: 'default' }}>
            <span>{m.label}</span>
            <span style={{ width: 6, height: 6, borderRadius: '50%', background: cur === m.id ? m.color : 'rgba(148,163,184,0.3)' }} />
          </button>
        ))}
      </div>
      <div style={{ height: 66, borderRadius: 9, border: `2px solid ${active.color}`, background: `linear-gradient(135deg, ${active.color}44, rgba(15,23,42,0.85))`, boxShadow: `0 0 18px ${active.color}33`, display: 'grid', placeItems: 'center', fontSize: 9.5, fontWeight: 600, color: '#fff', transition: 'all 240ms ease' }}>
        主屏预览
      </div>
    </div>
  );
}

/* ── 6. 风扇页 · 转速仪表与策略栏 ── */
function FanDemoA() {
  const [mode, setMode] = useState<'自动' | '固定' | '曲线' | '强冷'>('自动');
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
      <div style={{ display: 'flex', justifyContent: 'space-around', alignItems: 'center' }}>
        {[{ n: 'CPU', r: mode === '强冷' ? '最高' : '2940' }, { n: 'GPU', r: mode === '强冷' ? '最高' : '3020' }].map((f) => (
          <div key={f.n} style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 4 }}>
            <div style={{ width: 46, height: 46, borderRadius: '50%', border: `2px solid ${mode === '强冷' ? '#ff3b5c' : 'var(--studio-accent)'}`, display: 'grid', placeItems: 'center' }}>
              <MorphIcon icon={mode === '强冷' ? Snowflake : Fan} size={20} color={mode === '强冷' ? '#ff3b5c' : 'var(--studio-accent)'} />
            </div>
            <span className="tabular" style={{ fontSize: 11, fontWeight: 600 }}>{f.n} · {f.r}</span>
          </div>
        ))}
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', paddingTop: 8, borderTop: '1px solid var(--studio-hairline)' }}>
        {(['自动', '固定', '曲线', '强冷'] as const).map((m) => (
          <button key={m} type="button" onClick={() => setMode(m)} style={{ height: 24, padding: '0 10px', borderRadius: 6, border: 'none', background: mode === m ? (m === '强冷' ? '#e11d48' : 'rgba(var(--studio-accent-rgb), 0.24)') : 'transparent', color: mode === m ? '#fff' : 'var(--studio-muted)', fontSize: 11, fontWeight: mode === m ? 620 : 500, cursor: 'default' }}>
            {m}
          </button>
        ))}
      </div>
    </div>
  );
}

function FanDemoB() {
  const [rpm, setRpm] = useState(3200);
  const pct = ((rpm - 1800) / 4000) * 100;
  const zone = rpm < 2900 ? '静音区' : rpm < 4400 ? '均衡区' : '高风压区';
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11.5 }}>
        <span style={{ fontWeight: 600 }}>双扇声学目标</span>
        <span className="tabular" style={{ color: 'var(--studio-accent)', fontWeight: 700 }}>{rpm} RPM · {zone}</span>
      </div>
      <div style={{ height: 8, borderRadius: 999, background: 'linear-gradient(90deg, #10b981 0%, #38a8ff 46%, #ff7a18 76%, #ff2438 100%)', position: 'relative' }}>
        <div style={{ position: 'absolute', left: `${pct}%`, top: -3, width: 14, height: 14, marginLeft: -7, borderRadius: '50%', background: '#fff', border: '2.5px solid #0f172a', boxShadow: '0 2px 6px rgba(0,0,0,0.3)', transition: 'left 100ms ease' }} />
      </div>
      <input type="range" className="studio-slider" min={1800} max={5800} step={100} value={rpm} onChange={(e) => setRpm(Number(e.target.value))} style={{ background: `linear-gradient(90deg, var(--studio-accent) ${pct}%, rgba(148,163,184,0.22) 0%)` }} />
    </div>
  );
}

function FanDemoC() {
  const [prof, setProf] = useState<'quiet' | 'balanced' | 'turbo'>('balanced');
  const lines = {
    quiet: '0,44 26,38 56,28 84,18 112,10',
    balanced: '0,38 26,30 56,20 84,10 112,4',
    turbo: '0,28 26,20 56,10 84,4 112,2',
  };
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <svg width="100%" height="50" viewBox="0 0 112 48" preserveAspectRatio="none">
        <polyline points={lines[prof]} fill="none" stroke="var(--studio-accent)" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" style={{ transition: 'all 260ms ease' }} />
      </svg>
      <div style={{ display: 'flex', gap: 6, justifyContent: 'center' }}>
        {([['quiet', '静音'], ['balanced', '均衡'], ['turbo', '激进']] as const).map(([id, lbl]) => (
          <button key={id} type="button" onClick={() => setProf(id)} style={{ height: 24, padding: '0 12px', borderRadius: 999, border: 'none', background: prof === id ? 'var(--studio-accent)' : 'var(--studio-card)', color: prof === id ? '#fff' : 'var(--studio-muted)', fontSize: 11, fontWeight: 600, cursor: 'default' }}>
            {lbl}
          </button>
        ))}
      </div>
    </div>
  );
}

/* ── 7. 左侧导航栏 · 菜单动效排布 ── */
const NAV_ITEMS = [
  { id: 'home', label: '主页', icon: House },
  { id: 'perf', label: '性能', icon: Gauge },
  { id: 'gpu', label: '显卡', icon: Gpu },
  { id: 'fan', label: '风扇', icon: Wind },
];

function SidebarDemoA() {
  const [idx, setIdx] = useState(1);
  return (
    <div style={{ position: 'relative', display: 'flex', flexDirection: 'column', gap: 4 }}>
      <div style={{ position: 'absolute', left: 0, right: 0, top: 0, height: 34, borderRadius: 9, background: 'rgba(var(--studio-accent-rgb), 0.2)', transform: `translate3d(0, ${idx * 38}px, 0)`, transition: 'transform 260ms cubic-bezier(0.22, 1, 0.36, 1)', pointerEvents: 'none' }}>
        <span style={{ position: 'absolute', left: 0, top: 7, bottom: 7, width: 3, borderRadius: 99, background: 'var(--studio-accent)' }} />
      </div>
      {NAV_ITEMS.map((it, i) => (
        <button key={it.id} type="button" onClick={() => setIdx(i)} style={{ position: 'relative', zIndex: 1, height: 34, padding: '0 12px', border: 'none', background: 'transparent', display: 'flex', alignItems: 'center', gap: 10, color: idx === i ? 'var(--studio-fg)' : 'var(--studio-muted)', fontWeight: idx === i ? 640 : 500, cursor: 'default' }}>
          <MorphIcon icon={it.icon} size={16} color={idx === i ? 'var(--studio-accent)' : 'currentColor'} />
          <span>{it.label}</span>
        </button>
      ))}
    </div>
  );
}

function SidebarDemoB() {
  const [idx, setIdx] = useState(0);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
      {NAV_ITEMS.map((it, i) => (
        <button key={it.id} type="button" onClick={() => setIdx(i)} style={{ height: 34, padding: '0 12px', borderRadius: 8, border: 'none', background: idx === i ? 'var(--studio-card-hover)' : 'transparent', display: 'flex', alignItems: 'center', justifyContent: 'space-between', color: idx === i ? 'var(--studio-fg)' : 'var(--studio-muted)', fontWeight: idx === i ? 620 : 500, cursor: 'default', transition: 'all 180ms ease' }}>
          <span style={{ display: 'inline-flex', alignItems: 'center', gap: 12 }}>
            <MorphIcon icon={it.icon} size={16} color={idx === i ? 'var(--studio-fg)' : 'currentColor'} />
            <span>{it.label}</span>
          </span>
          <MorphIcon icon={ChevronRight} size={13} color={idx === i ? 'var(--studio-accent)' : 'transparent'} />
        </button>
      ))}
    </div>
  );
}

function SidebarDemoC() {
  const [idx, setIdx] = useState(2);
  const [mini, setMini] = useState(false);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'flex-start', gap: 6 }}>
      <div style={{ width: mini ? 46 : '100%', display: 'flex', flexDirection: 'column', gap: 4, transition: 'width 240ms cubic-bezier(0.22, 1, 0.36, 1)' }}>
        <button type="button" onClick={() => setMini((v) => !v)} style={{ height: 26, padding: '0 10px', borderRadius: 7, border: 'none', background: 'var(--studio-card)', display: 'flex', alignItems: 'center', justifyContent: mini ? 'center' : 'flex-end', cursor: 'default' }} title="切换折叠">
          <MorphIcon icon={mini ? PanelLeftOpen : PanelLeftClose} size={14} color="var(--studio-muted)" />
        </button>
        {NAV_ITEMS.map((it, i) => (
          <button key={it.id} type="button" onClick={() => setIdx(i)} style={{ height: 30, padding: mini ? 0 : '0 10px', borderRadius: 8, border: 'none', background: idx === i ? 'var(--studio-accent)' : 'transparent', color: idx === i ? '#fff' : 'var(--studio-muted)', display: 'flex', alignItems: 'center', justifyContent: mini ? 'center' : 'flex-start', gap: 9, cursor: 'default', overflow: 'hidden', whiteSpace: 'nowrap' }}>
            <MorphIcon icon={it.icon} size={15} color={idx === i ? '#fff' : 'currentColor'} />
            {!mini && <span style={{ fontSize: 12 }}>{it.label}</span>}
          </button>
        ))}
      </div>
    </div>
  );
}

/* ── 8. 设置页 · 电源与托盘规则排版 ── */
function SettingsDemoA() {
  const [tray, setTray] = useState(true);
  const [osd, setOsd] = useState(true);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 8 }}>
        {[['电池健康', '98.4%'], ['当前模式', '办公静音'], ['服务状态', '已连接']].map(([k, v]) => (
          <div key={k} style={{ padding: '8px 12px', borderRadius: 10, background: 'var(--studio-card)', display: 'flex', flexDirection: 'column', gap: 2 }}>
            <span style={{ fontSize: 10.5, color: 'var(--studio-muted)' }}>{k}</span>
            <strong className="tabular" style={{ fontSize: 14 }}>{v}</strong>
          </div>
        ))}
      </div>
      <div style={{ borderTop: '1px solid var(--studio-hairline)' }}>
        {[
          { label: '关闭窗口驻留托盘（释放渲染内存）', on: tray, toggle: () => setTray((v) => !v) },
          { label: '系统 OSD 屏幕提示联动', on: osd, toggle: () => setOsd((v) => !v) },
        ].map((r) => (
          <div key={r.label} style={{ padding: '10px 4px', borderBottom: '1px solid var(--studio-hairline)', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <span style={{ fontSize: 12.5 }}>{r.label}</span>
            <button type="button" onClick={r.toggle} style={{ height: 22, width: 38, borderRadius: 999, border: 'none', background: r.on ? 'var(--studio-accent)' : 'rgba(148,163,184,0.28)', position: 'relative', cursor: 'default', transition: 'background 180ms ease' }}>
              <span style={{ position: 'absolute', top: 3, left: r.on ? 19 : 3, width: 16, height: 16, borderRadius: '50%', background: '#fff', transition: 'left 180ms cubic-bezier(0.22, 1, 0.36, 1)' }} />
            </button>
          </div>
        ))}
      </div>
    </div>
  );
}

function SettingsDemoB() {
  const [tab, setTab] = useState<'常规' | '电源与显示' | '托盘与系统'>('电源与显示');
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
      <div style={{ display: 'flex', gap: 16, borderBottom: '1px solid var(--studio-hairline)' }}>
        {(['常规', '电源与显示', '托盘与系统'] as const).map((t) => (
          <button key={t} type="button" onClick={() => setTab(t)} style={{ padding: '0 2px 8px', border: 'none', borderBottom: tab === t ? '2px solid var(--studio-accent)' : '2px solid transparent', background: 'transparent', color: tab === t ? 'var(--studio-fg)' : 'var(--studio-muted)', fontSize: 12.5, fontWeight: tab === t ? 640 : 500, cursor: 'default' }}>
            {t}
          </button>
        ))}
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', padding: '4px 0' }}>
        <span style={{ fontSize: 12.5, color: 'var(--studio-muted)' }}>
          {tab === '常规' ? '开机自动启动 XISURA' : tab === '电源与显示' ? '插电自动切 240Hz · 电池切 60Hz' : '点击关闭按钮时销毁 WebView2 窗口'}
        </span>
        <span className="studio-badge-tag">{tab}</span>
      </div>
    </div>
  );
}

function SettingsDemoC() {
  const [hz, setHz] = useState<'60Hz' | '240Hz'>('240Hz');
  const [pwr, setPwr] = useState<'平衡' | '性能'>('平衡');
  return (
    <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 12 }}>
      <div style={{ padding: '12px 14px', borderRadius: 11, background: 'var(--studio-card)', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <span style={{ fontSize: 12.5, fontWeight: 560 }}>屏幕刷新率</span>
        <div style={{ display: 'inline-flex', gap: 4 }}>
          {(['60Hz', '240Hz'] as const).map((v) => (
            <button key={v} type="button" onClick={() => setHz(v)} style={{ height: 26, width: 54, borderRadius: 7, border: 'none', background: hz === v ? 'var(--studio-accent)' : 'transparent', color: hz === v ? '#fff' : 'var(--studio-muted)', fontSize: 11, fontWeight: 600, cursor: 'default' }}>{v}</button>
          ))}
        </div>
      </div>
      <div style={{ padding: '12px 14px', borderRadius: 11, background: 'var(--studio-card)', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <span style={{ fontSize: 12.5, fontWeight: 560 }}>Windows 电源</span>
        <div style={{ display: 'inline-flex', gap: 4 }}>
          {(['平衡', '性能'] as const).map((v) => (
            <button key={v} type="button" onClick={() => setPwr(v)} style={{ height: 26, width: 48, borderRadius: 7, border: 'none', background: pwr === v ? 'var(--studio-accent)' : 'transparent', color: pwr === v ? '#fff' : 'var(--studio-muted)', fontSize: 11, fontWeight: 600, cursor: 'default' }}>{v}</button>
          ))}
        </div>
      </div>
    </div>
  );
}

// Unused imports kept cleanly referenced for bundle consistency
export const _DEMO_ICONS_REF = [Activity, BatteryCharging, Clock, Flame, Lightbulb, Monitor, Settings, Sparkles];

export const PANEL_DEMO_GROUPS: PanelDemoGroup[] = [
  {
    id: 'home-mode-bar',
    page: '首页',
    title: '性能模式切换栏',
    summary: '点击不同模式与子档位，体验滑块移动、光条与胶囊动画。',
    layout: 'stack',
    variants: [
      { id: 'A', name: '终版双轨胶囊', desc: '弹簧高亮滑块 + 下方独立子档胶囊', render: () => <ModeBarDemoA /> },
      { id: 'B', name: '驾驶舱分级卡片', desc: '功耗标牌 + 底部光条 + 微抬升光晕', render: () => <ModeBarDemoB /> },
      { id: 'C', name: '极简玻璃分段栏', desc: '无边框一体药丸 + 选中态自适应拓宽', render: () => <ModeBarDemoC /> },
    ],
  },
  {
    id: 'home-telemetry',
    page: '首页',
    title: '硬件遥测双联卡',
    summary: '实时模拟温度与负载变化，对比不同仪表密度与视觉层级。',
    layout: 'grid3',
    variants: [
      { id: 'A', name: '旗舰双弧仪表盘', desc: '圆环温弧 + 等宽核心读数', render: () => <TelemetryDemoA /> },
      { id: 'B', name: '大数字热力进度条', desc: '超大号温度读数 + 全宽渐变条', render: () => <TelemetryDemoB /> },
      { id: 'C', name: '紧凑四联监控板', desc: '单玻璃板细线分隔四项指标', render: () => <TelemetryDemoC /> },
    ],
  },
  {
    id: 'perf-sliders',
    page: '性能',
    title: '基础调校滑轨控件',
    summary: '直接拖动滑轨或点击 - / + 体验手感与读数反馈。',
    layout: 'grid3',
    variants: [
      { id: 'A', name: '标尺精密滑轨', desc: '推荐刻度线 + 步进按钮微调', render: () => <SliderDemoA /> },
      { id: 'B', name: '胶囊液态填充轨', desc: '宽圆角全填充进度 + 内嵌读数', render: () => <SliderDemoB /> },
      { id: 'C', name: '双色安全区间轨', desc: '安全/激进渐变色带 + 越界提示', render: () => <SliderDemoC /> },
    ],
  },
  {
    id: 'perf-boundary',
    page: '性能',
    title: 'CPU 运行边界可视化',
    summary: '拖动底部模拟负载滑轨，实时观察边界图形响应。',
    layout: 'grid3',
    variants: [
      { id: 'A', name: '180° 双环驾驶舱', desc: '同心功耗/温度双弧 + 中央频率', render: () => <BoundaryWrapper mode="A" /> },
      { id: 'B', name: '动态四维雷达矩阵', desc: '频率/功耗/温度/余量实时形变', render: () => <BoundaryWrapper mode="B" /> },
      { id: 'C', name: '水平三通道能量柱', desc: 'SPL / SPPT / 温墙直观占比', render: () => <BoundaryWrapper mode="C" /> },
    ],
  },
  {
    id: 'gpu-mux',
    page: '显卡',
    title: '显卡切换与信号链路',
    summary: '切换混合 / 独显直连 / 核显模式，观察流光路径与高亮。',
    layout: 'grid3',
    variants: [
      { id: 'A', name: '三卡横向高亮', desc: '顶部色带 + 图标染色联动', render: () => <MuxDemoA /> },
      { id: 'B', name: '分段胶囊 + 动态拓扑', desc: 'iGPU / dGPU → 主屏流动虚线', render: () => <MuxDemoB /> },
      { id: 'C', name: '竖排清单 + 主屏框', desc: '紧凑省横向空间 + 边框氛围光', render: () => <MuxDemoC /> },
    ],
  },
  {
    id: 'fan-deck',
    page: '风扇',
    title: '转速仪表与控制策略',
    summary: '体验模式切换、声学区间滑轨与实时曲线预设。',
    layout: 'grid3',
    variants: [
      { id: 'A', name: '双环仪表 + 四档栏', desc: '无边框自动/固定/曲线/强冷切换', render: () => <FanDemoA /> },
      { id: 'B', name: '声学分区标尺条', desc: '静音/均衡/高风压直观标尺', render: () => <FanDemoB /> },
      { id: 'C', name: '极简曲线预设胶囊', desc: '点击静音/均衡/激进实时变形', render: () => <FanDemoC /> },
    ],
  },
  {
    id: 'sidebar-nav',
    page: '全局',
    title: '左侧导航栏排布',
    summary: '点击切换页面项，对比滑移追踪、微箭聚焦与折叠模式。',
    layout: 'grid3',
    variants: [
      { id: 'A', name: '流体药丸滑动条', desc: '左侧发光竖条 + 背景弹簧追踪', render: () => <SidebarDemoA /> },
      { id: 'B', name: '宽间距柔和聚焦', desc: '无重边框 + 右侧微箭指示', render: () => <SidebarDemoB /> },
      { id: 'C', name: '可折叠紧凑图标坞', desc: '点击顶部按钮体验折叠/展开', render: () => <SidebarDemoC /> },
    ],
  },
  {
    id: 'settings-layout',
    page: '设置',
    title: '电源与托盘规则排版',
    summary: '解决留白过多与控件拉长变形问题，对比三种无套娃结构。',
    layout: 'stack',
    variants: [
      { id: 'A', name: 'Bento 摘要条 + 细线清单', desc: '上方三项核心状态 + 下方扁平开关行', render: () => <SettingsDemoA /> },
      { id: 'B', name: '分组标签页结构', desc: '常规 / 电源与显示 / 托盘与系统分区切换', render: () => <SettingsDemoB /> },
      { id: 'C', name: '紧凑定宽双栏面板', desc: '固定按钮宽度，杜绝随窗体拉长变形', render: () => <SettingsDemoC /> },
    ],
  },
];
