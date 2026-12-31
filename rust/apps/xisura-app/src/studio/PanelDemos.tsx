import { useEffect, useState, type ReactNode } from 'react';
import { MorphIcon } from 'morphicons/react';
import {
  Activity,
  BatteryCharging,
  ChevronRight,
  Clock,
  Cpu,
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
  round2?: boolean;
  variants: [
    { id: VariantChoice; name: string; desc: string; render: () => ReactNode },
    { id: VariantChoice; name: string; desc: string; render: () => ReactNode },
    { id: VariantChoice; name: string; desc: string; render: () => ReactNode },
  ];
}

const MODE_LIST = [
  { id: 'office', label: '办公', watts: '45W', temp: '82°C', color: '#38a8ff', rgb: '56, 168, 255', icon: LaptopMinimalCheck },
  { id: 'gaming', label: '游戏', watts: '120W', temp: '92°C', color: '#ff7a18', rgb: '255, 122, 24', icon: Gamepad2 },
  { id: 'turbo', label: '狂飙', watts: '140W', temp: '95°C', color: '#ff2438', rgb: '255, 36, 56', icon: Zap },
  { id: 'custom', label: '自定义', watts: '自由', temp: '自定', color: '#b666ff', rgb: '182, 102, 255', icon: SlidersHorizontal },
] as const;

function useSimPulse() {
  const [tick, setTick] = useState(0);
  useEffect(() => {
    const t = window.setInterval(() => setTick((v) => v + 1), 850);
    return () => window.clearInterval(t);
  }, []);
  return tick;
}

/* ── 1. 首页 · 性能模式切换栏（第 2 轮精修） ── */
function ModeBarDemoA() {
  const [idx, setIdx] = useState(2);
  const [sub, setSub] = useState(1);
  const cur = MODE_LIST[idx];
  const hasSub = cur.id === 'turbo' || cur.id === 'custom';
  const subs = cur.id === 'turbo' ? ['静音', '默认', '极限'] : ['创作者', '平衡', '极客'];
  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
      <div style={{ position: 'relative', flex: 1, display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', padding: 4, borderRadius: 999, background: 'rgba(255,255,255,0.05)', border: '1px solid var(--studio-hairline)' }}>
        <div
          style={{
            position: 'absolute',
            top: 4,
            bottom: 4,
            left: 4,
            width: 'calc((100% - 8px) / 4)',
            borderRadius: 999,
            background: `linear-gradient(135deg, rgba(${cur.rgb}, 0.86), rgba(${cur.rgb}, 0.45))`,
            boxShadow: `0 6px 20px rgba(${cur.rgb}, 0.34)`,
            transform: `translate3d(${idx * 100}%, 0, 0)`,
            transition: 'transform 280ms cubic-bezier(0.22, 1, 0.36, 1), background 220ms ease, box-shadow 220ms ease',
            pointerEvents: 'none',
          }}
        />
        {MODE_LIST.map((m, i) => (
          <button
            key={m.id}
            type="button"
            onClick={() => setIdx(i)}
            style={{ position: 'relative', zIndex: 1, height: 38, border: 'none', background: 'transparent', display: 'inline-flex', alignItems: 'center', justifyContent: 'center', gap: 7, fontSize: 13, fontWeight: idx === i ? 650 : 520, color: idx === i ? '#fff' : 'var(--studio-muted)', cursor: 'default' }}
          >
            <MorphIcon icon={m.icon} size={15.5} color={idx === i ? '#fff' : 'currentColor'} strokeWidth={2} />
            <span>{m.label}</span>
          </button>
        ))}
      </div>

      {/* Same-row sliding sub-tier pill cluster (zero vertical layout jump!) */}
      <div
        style={{
          display: 'inline-flex',
          alignItems: 'center',
          gap: 3,
          padding: hasSub ? 4 : 0,
          maxWidth: hasSub ? 220 : 0,
          opacity: hasSub ? 1 : 0,
          overflow: 'hidden',
          borderRadius: 999,
          background: 'rgba(255,255,255,0.05)',
          border: hasSub ? `1px solid rgba(${cur.rgb}, 0.42)` : '0px solid transparent',
          transition: 'max-width 280ms cubic-bezier(0.22, 1, 0.36, 1), opacity 200ms ease, padding 220ms ease',
          flexShrink: 0,
        }}
      >
        {subs.map((s, i) => (
          <button
            key={s}
            type="button"
            onClick={() => setSub(i)}
            style={{
              height: 30,
              padding: '0 11px',
              borderRadius: 999,
              border: 'none',
              background: sub === i ? cur.color : 'transparent',
              color: sub === i ? '#fff' : 'var(--studio-muted)',
              fontSize: 11.5,
              fontWeight: sub === i ? 640 : 500,
              whiteSpace: 'nowrap',
              cursor: 'default',
            }}
          >
            {s}
          </button>
        ))}
      </div>
    </div>
  );
}

function ModeBarDemoB() {
  const [idx, setIdx] = useState(2);
  const [turboSub, setTurboSub] = useState(1);
  const [customSub, setCustomSub] = useState(1);
  return (
    <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 10 }}>
      {MODE_LIST.map((m, i) => {
        const active = idx === i;
        const isTurbo = m.id === 'turbo';
        const isCustom = m.id === 'custom';
        return (
          <div
            key={m.id}
            onClick={() => setIdx(i)}
            style={{
              position: 'relative',
              height: 78,
              padding: '10px 12px',
              borderRadius: 14,
              border: active ? `1px solid rgba(${m.rgb}, 0.72)` : '1px solid var(--studio-hairline)',
              background: active ? `linear-gradient(155deg, rgba(${m.rgb}, 0.28), rgba(${m.rgb}, 0.08))` : 'var(--studio-card)',
              boxShadow: active ? `0 10px 24px rgba(${m.rgb}, 0.22)` : 'none',
              transform: active ? 'translateY(-2px)' : 'none',
              display: 'flex',
              flexDirection: 'column',
              justifyContent: 'space-between',
              cursor: 'default',
              overflow: 'hidden',
              transition: 'all 220ms cubic-bezier(0.22, 1, 0.36, 1)',
            }}
          >
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                <MorphIcon icon={m.icon} size={16} color={active ? m.color : 'var(--studio-muted)'} strokeWidth={2} />
                <strong style={{ fontSize: 13.5, color: active ? 'var(--studio-fg)' : 'var(--studio-muted)' }}>{m.label}</strong>
              </span>
              <span className="tabular" style={{ fontSize: 10, padding: '1px 6px', borderRadius: 99, background: active ? `rgba(${m.rgb}, 0.24)` : 'rgba(148,163,184,0.12)', color: active ? 'var(--studio-fg)' : 'var(--studio-muted)' }}>
                {m.watts}
              </span>
            </div>

            {active && (isTurbo || isCustom) ? (
              <div style={{ display: 'flex', gap: 4 }}>
                {(isTurbo ? ['静音', '默认', '极限'] : ['自定1', '自定2', '自定3']).map((lbl, s) => {
                  const chosen = isTurbo ? turboSub === s : customSub === s;
                  return (
                    <button
                      key={lbl}
                      type="button"
                      onClick={(e) => {
                        e.stopPropagation();
                        if (isTurbo) setTurboSub(s);
                        else setCustomSub(s);
                      }}
                      style={{
                        flex: 1,
                        height: 22,
                        borderRadius: 6,
                        border: 'none',
                        background: chosen ? m.color : 'rgba(255,255,255,0.08)',
                        color: chosen ? '#fff' : 'var(--studio-muted)',
                        fontSize: 10,
                        fontWeight: chosen ? 640 : 500,
                        cursor: 'default',
                      }}
                    >
                      {lbl}
                    </button>
                  );
                })}
              </div>
            ) : (
              <span style={{ fontSize: 10.5, color: 'var(--studio-muted)' }}>温墙 {m.temp} · 点击切换</span>
            )}
            <span style={{ position: 'absolute', left: 0, right: 0, bottom: 0, height: 2.5, background: m.color, opacity: active ? 1 : 0, transition: 'opacity 200ms ease' }} />
          </div>
        );
      })}
    </div>
  );
}

function ModeBarDemoC() {
  const [idx, setIdx] = useState(0);
  const [tier, setTier] = useState(1);
  const cur = MODE_LIST[idx];
  return (
    <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 10 }}>
      <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6, padding: 5, borderRadius: 999, background: 'rgba(15,23,42,0.45)', border: '1px solid var(--studio-hairline)', boxShadow: '0 10px 28px rgba(0,0,0,0.28)' }}>
        {MODE_LIST.map((m, i) => {
          const active = idx === i;
          return (
            <button
              key={m.id}
              type="button"
              onClick={() => setIdx(i)}
              style={{
                height: 36,
                padding: active ? '0 20px' : '0 14px',
                borderRadius: 999,
                border: 'none',
                background: active ? `linear-gradient(135deg, ${m.color}, rgba(${m.rgb}, 0.72))` : 'transparent',
                color: active ? '#fff' : 'var(--studio-muted)',
                boxShadow: active ? `0 0 18px rgba(${m.rgb}, 0.36)` : 'none',
                fontSize: 12.5,
                fontWeight: active ? 640 : 520,
                display: 'inline-flex',
                alignItems: 'center',
                gap: 6,
                cursor: 'default',
                transition: 'all 260ms cubic-bezier(0.22, 1, 0.36, 1)',
              }}
            >
              <MorphIcon icon={m.icon} size={15} color={active ? '#fff' : 'currentColor'} strokeWidth={2} />
              <span>{m.label}</span>
            </button>
          );
        })}
      </div>
      <div style={{ display: 'inline-flex', alignItems: 'center', gap: 12, fontSize: 11, color: 'var(--studio-muted)' }}>
        <span style={{ color: cur.color, fontWeight: 620 }}>当前：{cur.label}（{cur.watts}）</span>
        {(cur.id === 'turbo' || cur.id === 'custom') && (
          <div style={{ display: 'inline-flex', gap: 8 }}>
            {(cur.id === 'turbo' ? ['静音狂飙', '默认狂飙', '极限狂飙'] : ['静音创作者', '平衡高能', '极客释放']).map((lbl, i) => (
              <button
                key={lbl}
                type="button"
                onClick={() => setTier(i)}
                style={{ border: 'none', borderBottom: tier === i ? `2px solid ${cur.color}` : '2px solid transparent', background: 'transparent', padding: '0 2px 2px', color: tier === i ? 'var(--studio-fg)' : 'var(--studio-muted)', fontSize: 11, fontWeight: tier === i ? 640 : 500, cursor: 'default' }}
              >
                {lbl}
              </button>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}

/* ── 2. 首页 · 硬件遥测双联卡（第 2 轮精修） ── */
function TelemetryDemoA() {
  const tick = useSimPulse();
  const cpuT = 56 + Math.round(Math.sin(tick * 0.7) * 6);
  const gpuT = 49 + Math.round(Math.cos(tick * 0.5) * 4);
  const mkWave = (base: number, amp: number, ph: number) =>
    Array.from({ length: 12 }, (_, i) => `${i * 11},${(34 - ((base + Math.sin(tick * 0.55 + i * 0.6 + ph) * amp - 30) / 65) * 28).toFixed(1)}`).join(' ');
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      {[
        { label: 'CPU', temp: cpuT, sub: '42 W · 2940 RPM', color: '#ff3b5c', wave: mkWave(cpuT, 7, 0) },
        { label: 'GPU', temp: gpuT, sub: '36 W · 3020 RPM', color: '#38a8ff', wave: mkWave(gpuT, 5, 1.5) },
      ].map((d) => (
        <div key={d.label} style={{ padding: '10px 12px', borderRadius: 12, background: 'var(--studio-card)', display: 'flex', flexDirection: 'column', gap: 6 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
            <span style={{ fontSize: 11.5, fontWeight: 620 }}>{d.label} <span style={{ color: 'var(--studio-muted)', fontWeight: 450, fontSize: 10.5 }}>· {d.sub}</span></span>
            <strong className="tabular" style={{ fontSize: 19, color: d.color }}>{d.temp} °C</strong>
          </div>
          <svg width="100%" height="34" viewBox="0 0 121 36" preserveAspectRatio="none">
            <polyline points={d.wave} fill="none" stroke={d.color} strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" />
          </svg>
        </div>
      ))}
    </div>
  );
}

function TelemetryDemoB() {
  const tick = useSimPulse();
  const rows = [
    { label: 'CPU 温度', val: `${56 + Math.round(Math.sin(tick * 0.6) * 5)} °C`, pct: 56 + Math.sin(tick * 0.6) * 6, c1: '#ff7a18', c2: '#ff2438' },
    { label: 'GPU 温度', val: `${49 + Math.round(Math.cos(tick * 0.5) * 4)} °C`, pct: 49 + Math.cos(tick * 0.5) * 5, c1: '#38a8ff', c2: '#06b6d4' },
    { label: '内存占用', val: '15.2 / 31.2 GB', pct: 49, c1: '#a855f7', c2: '#6366f1' },
    { label: '存储空间', val: '834 / 1407 GB', pct: 59, c1: '#10b981', c2: '#14b8a6' },
  ];
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
      {rows.map((r) => (
        <div key={r.label} style={{ position: 'relative', height: 32, borderRadius: 999, background: 'rgba(148,163,184,0.14)', overflow: 'hidden' }}>
          <div style={{ position: 'absolute', inset: '0 auto 0 0', width: `${r.pct}%`, borderRadius: 999, background: `linear-gradient(90deg, ${r.c1}aa, ${r.c2})`, transition: 'width 650ms ease' }} />
          <div style={{ position: 'relative', zIndex: 1, height: '100%', padding: '0 13px', display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 11.5, fontWeight: 600, color: '#fff' }}>
            <span>{r.label}</span>
            <span className="tabular">{r.val}</span>
          </div>
        </div>
      ))}
    </div>
  );
}

function TelemetryDemoC() {
  const tick = useSimPulse();
  const cpuT = 57 + Math.round(Math.sin(tick * 0.65) * 6);
  const gpuT = 50 + Math.round(Math.cos(tick * 0.55) * 5);
  const r = 34;
  const arcLen = 2 * Math.PI * r * (240 / 360);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'flex', justifyContent: 'space-around', alignItems: 'center' }}>
        {[{ n: 'CPU', t: cpuT }, { n: 'GPU', t: gpuT }].map((d) => {
          const pct = Math.max(0.08, Math.min(1, (d.t - 30) / 70));
          return (
            <div key={d.n} style={{ position: 'relative', width: 92, height: 84, display: 'grid', placeItems: 'center' }}>
              <svg width="92" height="84" viewBox="0 0 92 92">
                <defs>
                  <linearGradient id={`grad-${d.n}`} x1="0" y1="1" x2="1" y2="0">
                    <stop offset="0%" stopColor="#38a8ff" />
                    <stop offset="55%" stopColor="#ffaa2b" />
                    <stop offset="100%" stopColor="#ff2438" />
                  </linearGradient>
                </defs>
                <circle cx="46" cy="48" r={r} fill="none" stroke="rgba(148,163,184,0.18)" strokeWidth="7" strokeDasharray={`${arcLen} 999`} strokeLinecap="round" transform="rotate(150 46 48)" />
                <circle cx="46" cy="48" r={r} fill="none" stroke={`url(#grad-${d.n})`} strokeWidth="7" strokeDasharray={`${pct * arcLen} 999`} strokeLinecap="round" transform="rotate(150 46 48)" style={{ transition: 'stroke-dasharray 650ms ease' }} />
              </svg>
              <div style={{ position: 'absolute', display: 'flex', flexDirection: 'column', alignItems: 'center', marginTop: 8 }}>
                <strong className="tabular" style={{ fontSize: 18 }}>{d.t}°</strong>
                <span style={{ fontSize: 9.5, color: 'var(--studio-muted)' }}>{d.n}</span>
              </div>
            </div>
          );
        })}
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-around', fontSize: 10.5, color: 'var(--studio-muted)', paddingTop: 6, borderTop: '1px solid var(--studio-hairline)' }}>
        <span>内存 15.2 / 31.2 GB</span>
        <span>存储 834 / 1407 GB</span>
      </div>
    </div>
  );
}

/* ── 3. 性能页 · 基础调校滑轨控件（第 1 轮已锁定方案 B） ── */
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
      <input type="range" className="studio-slider" min={45} max={75} value={val} onChange={(e) => setVal(Number(e.target.value))} style={{ background: `linear-gradient(90deg, var(--studio-accent) ${((val - 45) / 30) * 100}%, rgba(148,163,184,0.22) 0%)` }} />
    </div>
  );
}

function SliderDemoB() {
  const [val, setVal] = useState(64);
  const pct = ((val - 45) / 30) * 100;
  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
      <div style={{ position: 'relative', flex: 1, height: 36, borderRadius: 999, background: 'rgba(148,163,184,0.16)', overflow: 'hidden' }}>
        <div style={{ position: 'absolute', inset: '0 auto 0 0', width: `${pct}%`, background: 'linear-gradient(90deg, rgba(var(--studio-accent-rgb), 0.55), var(--studio-accent))', transition: 'width 80ms linear' }} />
        <div style={{ position: 'relative', zIndex: 1, height: '100%', padding: '0 14px', display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 12, fontWeight: 600, color: '#fff', pointerEvents: 'none' }}>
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
  const hot = val >= 68;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12 }}>
        <span style={{ fontWeight: 600 }}>短时功耗 SPPT</span>
        <span className="tabular" style={{ color: hot ? '#ff5a5f' : 'var(--studio-accent)', fontWeight: 700 }}>{val} W {hot ? '· 激进区' : '· 安全区'}</span>
      </div>
      <input type="range" className="studio-slider" min={45} max={75} value={val} onChange={(e) => setVal(Number(e.target.value))} style={{ background: `linear-gradient(90deg, #10b981 0%, #38a8ff 52%, #ff7a18 76%, #ff2438 100%)` }} />
    </div>
  );
}

/* ── 4. 性能页 · CPU 运行边界可视化（第 2 轮精修） ── */
function BoundaryWrapperR2({ mode }: { mode: 'A' | 'B' | 'C' }) {
  const [load, setLoad] = useState(68);
  const temp = Math.round(44 + load * 0.52);
  const watts = Math.round(22 + load * 0.56);
  const freq = (2.2 + load * 0.029).toFixed(2);
  const nearWall = temp >= 86;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      {mode === 'A' && (
        <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 2 }}>
          <svg width="176" height="104" viewBox="0 0 176 104">
            <path d="M 22 90 A 66 66 0 0 1 154 90" fill="none" stroke="rgba(148,163,184,0.18)" strokeWidth="9" strokeDasharray="6 5" />
            <path d="M 22 90 A 66 66 0 0 1 154 90" fill="none" stroke="var(--studio-accent)" strokeWidth="9" strokeLinecap="round" strokeDasharray={`${(load / 100) * 207} 999`} style={{ transition: 'stroke-dasharray 240ms ease' }} />
            <path d="M 38 90 A 50 50 0 0 1 138 90" fill="none" stroke={nearWall ? '#ff2438' : '#ff7a18'} strokeWidth="5.5" strokeLinecap="round" strokeDasharray={`${((temp - 35) / 65) * 157} 999`} style={{ transition: 'stroke-dasharray 240ms ease' }} />
            <text x="88" y="72" textAnchor="middle" fill="var(--studio-fg)" fontSize="20" fontWeight="700">{freq}</text>
            <text x="88" y="88" textAnchor="middle" fill="var(--studio-muted)" fontSize="9.5">GHz · {watts}W · {temp}°C</text>
          </svg>
          <span style={{ fontSize: 10, padding: '2px 8px', borderRadius: 99, background: nearWall ? 'rgba(255,36,56,0.2)' : 'rgba(16,185,129,0.18)', color: nearWall ? '#ff5a5f' : '#34d399', fontWeight: 600 }}>
            {nearWall ? '接近温度墙' : '未降频 · 余量充足'}
          </span>
        </div>
      )}

      {mode === 'B' && (
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 10, padding: '0 10px', height: 118, alignItems: 'end' }}>
          {[
            { k: 'SPL', v: `${watts}W`, pct: Math.min(100, (watts / 75) * 100), top: 'var(--studio-accent)', bot: 'rgba(var(--studio-accent-rgb), 0.42)' },
            { k: 'SPPT', v: `${watts + 14}W`, pct: Math.min(100, ((watts + 14) / 96) * 100), top: '#ff7a18', bot: 'rgba(255, 122, 24, 0.42)' },
            { k: '温度墙', v: `${temp}°`, pct: Math.min(100, (temp / 100) * 100), top: nearWall ? '#ff2438' : '#10b981', bot: nearWall ? 'rgba(255, 36, 56, 0.42)' : 'rgba(16, 185, 129, 0.42)' },
          ].map((col) => (
            <div key={col.k} style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 5, height: '100%' }}>
              <span className="tabular" style={{ fontSize: 10.5, fontWeight: 700 }}>{col.v}</span>
              <div style={{ flex: 1, width: '100%', maxWidth: 44, borderRadius: 999, background: 'rgba(148,163,184,0.16)', overflow: 'hidden', display: 'flex', alignItems: 'flex-end' }}>
                <div style={{ width: '100%', height: `${col.pct}%`, borderRadius: 999, background: `linear-gradient(180deg, ${col.top}, ${col.bot})`, transition: 'height 260ms cubic-bezier(0.22, 1, 0.36, 1)' }} />
              </div>
              <span style={{ fontSize: 10, color: 'var(--studio-muted)' }}>{col.k}</span>
            </div>
          ))}
        </div>
      )}

      {mode === 'C' && (
        <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center' }}>
          <svg width="100%" height="118" viewBox="0 0 210 118">
            <rect x="26" y="10" width="172" height="84" rx="6" fill="rgba(148,163,184,0.08)" stroke="var(--studio-hairline)" />
            <rect x="148" y="10" width="50" height="44" rx="0" fill="rgba(255,36,56,0.18)" />
            <text x="173" y="24" textAnchor="middle" fill="#ff5a5f" fontSize="8.5">温墙区</text>
            <line x1="26" y1="54" x2="198" y2="54" stroke="rgba(148,163,184,0.22)" strokeDasharray="3 3" />
            <line x1="148" y1="10" x2="148" y2="94" stroke="rgba(255,90,95,0.45)" strokeDasharray="3 3" />
            {/* Operating point */}
            {(() => {
              const px = 26 + ((temp - 35) / 65) * 168;
              const py = 92 - ((watts - 15) / 70) * 78;
              return (
                <>
                  <circle cx={px} cy={py} r="11" fill={nearWall ? 'rgba(255,36,56,0.28)' : 'rgba(var(--studio-accent-rgb),0.28)'} style={{ transition: 'all 260ms ease' }} />
                  <circle cx={px} cy={py} r="4.8" fill={nearWall ? '#ff2438' : 'var(--studio-accent)'} stroke="#fff" strokeWidth="1.5" style={{ transition: 'all 260ms ease' }} />
                </>
              );
            })()}
            <text x="112" y="110" textAnchor="middle" fill="var(--studio-muted)" fontSize="9.5">温度 (°C) →</text>
            <text x="12" y="52" textAnchor="middle" fill="var(--studio-muted)" fontSize="9.5" transform="rotate(-90 12 52)">功耗 W</text>
          </svg>
        </div>
      )}

      <div style={{ display: 'flex', alignItems: 'center', gap: 8, paddingTop: 6, borderTop: '1px solid var(--studio-hairline)' }}>
        <span style={{ fontSize: 10, color: 'var(--studio-muted)', whiteSpace: 'nowrap' }}>模拟负载</span>
        <input type="range" className="studio-slider" min={10} max={100} value={load} onChange={(e) => setLoad(Number(e.target.value))} style={{ background: `linear-gradient(90deg, var(--studio-accent) ${load}%, rgba(148,163,184,0.22) 0%)` }} />
        <span className="tabular" style={{ fontSize: 10, fontWeight: 600, width: 32, textAlign: 'right' }}>{load}%</span>
      </div>
    </div>
  );
}

/* ── 5. 显卡页 · MUX 切换与信号链路（第 2 轮精修） ── */
const MUX_R2 = [
  { id: 'hybrid', label: '混合输出', fps: 86, bat: 78, reboot: '无需重启', color: '#38a8ff', icon: Layers2 },
  { id: 'discrete', label: '独显直连', fps: 100, bat: 34, reboot: '需重启生效', color: '#ff3b5c', icon: MonitorUp },
  { id: 'integrated', label: '核显模式', fps: 42, bat: 100, reboot: '低功耗静音', color: '#10b981', icon: Leaf },
] as const;

function MuxDemoR2A() {
  const [cur, setCur] = useState<'hybrid' | 'discrete' | 'integrated'>('hybrid');
  const active = MUX_R2.find((m) => m.id === cur)!;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'grid', gridTemplateColumns: '64px 1fr 78px', gap: 8, alignItems: 'center' }}>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
          <div style={{ padding: '6px 0', borderRadius: 8, border: `1.5px solid ${cur === 'discrete' ? 'rgba(148,163,184,0.25)' : '#10b981'}`, textAlign: 'center', fontSize: 9.5, fontWeight: 600, opacity: cur === 'discrete' ? 0.45 : 1 }}>AMD 核显</div>
          <div style={{ padding: '6px 0', borderRadius: 8, border: `1.5px solid ${cur === 'integrated' ? 'rgba(148,163,184,0.25)' : '#ff3b5c'}`, textAlign: 'center', fontSize: 9.5, fontWeight: 600, opacity: cur === 'integrated' ? 0.45 : 1 }}>RTX 独显</div>
        </div>
        <svg width="100%" height="58" viewBox="0 0 80 58">
          <path d="M 0 15 C 32 15, 42 29, 80 29" fill="none" stroke={cur !== 'discrete' ? '#10b981' : 'rgba(148,163,184,0.18)'} strokeWidth="2.2" className={cur !== 'discrete' ? 'flow-dash' : ''} />
          <path d="M 0 43 C 32 43, 42 29, 80 29" fill="none" stroke={cur !== 'integrated' ? '#ff3b5c' : 'rgba(148,163,184,0.18)'} strokeWidth="2.2" className={cur !== 'integrated' ? 'flow-dash' : ''} />
        </svg>
        <div style={{ height: 54, borderRadius: 8, border: `2px solid ${active.color}`, backgroundImage: 'linear-gradient(145deg, rgba(56,168,255,0.25), rgba(15,23,42,0.88))', display: 'grid', placeItems: 'center', fontSize: 9.5, fontWeight: 700, color: '#fff', boxShadow: `0 0 16px ${active.color}38` }}>
          主屏直显
        </div>
      </div>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 5 }}>
        {MUX_R2.map((m) => (
          <button key={m.id} type="button" onClick={() => setCur(m.id)} style={{ height: 26, borderRadius: 7, border: 'none', background: cur === m.id ? m.color : 'var(--studio-card)', color: cur === m.id ? '#fff' : 'var(--studio-muted)', fontSize: 10.5, fontWeight: 600, cursor: 'default' }}>
            {m.label}
          </button>
        ))}
      </div>
    </div>
  );
}

function MuxDemoR2B() {
  const [cur, setCur] = useState<'hybrid' | 'discrete' | 'integrated'>('discrete');
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
      {MUX_R2.map((m) => {
        const on = cur === m.id;
        return (
          <button key={m.id} type="button" onClick={() => setCur(m.id)} style={{ padding: '8px 10px', borderRadius: 10, border: on ? `1px solid ${m.color}` : '1px solid var(--studio-hairline)', background: on ? `${m.color}1e` : 'var(--studio-card)', display: 'grid', gridTemplateColumns: '64px 1fr', gap: 10, alignItems: 'center', textAlign: 'left', cursor: 'default', transition: 'all 180ms ease' }}>
            <div style={{ display: 'flex', flexDirection: 'column' }}>
              <strong style={{ fontSize: 11.5, color: on ? m.color : 'var(--studio-fg)' }}>{m.label}</strong>
              <span style={{ fontSize: 9, color: 'var(--studio-muted)' }}>{m.reboot}</span>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
              <div style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: 9, color: 'var(--studio-muted)' }}>
                <span style={{ width: 22 }}>帧率</span>
                <div style={{ flex: 1, height: 4, borderRadius: 99, background: 'rgba(148,163,184,0.18)' }}><div style={{ height: '100%', width: `${m.fps}%`, borderRadius: 99, background: m.color }} /></div>
              </div>
              <div style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: 9, color: 'var(--studio-muted)' }}>
                <span style={{ width: 22 }}>续航</span>
                <div style={{ flex: 1, height: 4, borderRadius: 99, background: 'rgba(148,163,184,0.18)' }}><div style={{ height: '100%', width: `${m.bat}%`, borderRadius: 99, background: '#10b981' }} /></div>
              </div>
            </div>
          </button>
        );
      })}
    </div>
  );
}

function MuxDemoR2C() {
  const [cur, setCur] = useState<'hybrid' | 'discrete' | 'integrated'>('hybrid');
  const active = MUX_R2.find((m) => m.id === cur)!;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
      <div style={{ position: 'relative', display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', padding: 3, borderRadius: 999, background: 'rgba(148,163,184,0.14)' }}>
        {MUX_R2.map((m) => (
          <button key={m.id} type="button" onClick={() => setCur(m.id)} style={{ height: 28, borderRadius: 999, border: 'none', background: cur === m.id ? m.color : 'transparent', color: cur === m.id ? '#fff' : 'var(--studio-muted)', fontSize: 11, fontWeight: 620, cursor: 'default', transition: 'all 200ms ease' }}>
            {m.label}
          </button>
        ))}
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-around', padding: '10px 8px', borderRadius: 10, background: 'var(--studio-card)', fontSize: 10.5 }}>
        <div style={{ textAlign: 'center' }}><div style={{ color: 'var(--studio-muted)', fontSize: 9.5 }}>链路</div><strong>{cur === 'discrete' ? '直连输出' : cur === 'integrated' ? '纯核显' : '动态协同'}</strong></div>
        <div style={{ width: 1, background: 'var(--studio-hairline)' }} />
        <div style={{ textAlign: 'center' }}><div style={{ color: 'var(--studio-muted)', fontSize: 9.5 }}>推荐刷新率</div><strong style={{ color: active.color }}>{cur === 'integrated' ? '60 Hz' : '240 Hz'}</strong></div>
        <div style={{ width: 1, background: 'var(--studio-hairline)' }} />
        <div style={{ textAlign: 'center' }}><div style={{ color: 'var(--studio-muted)', fontSize: 9.5 }}>生效方式</div><strong>{active.reboot}</strong></div>
      </div>
    </div>
  );
}

/* ── 6. 风扇页 · 转速仪表与策略栏（第 2 轮精修） ── */
function FanDemoR2A() {
  const [mode, setMode] = useState<'自动' | '固定' | '曲线' | '强冷'>('自动');
  const [rpm, setRpm] = useState(3200);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'flex', justifyContent: 'space-around' }}>
        {['CPU 扇', 'GPU 扇'].map((n, i) => (
          <div key={n} style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 4 }}>
            <div style={{ width: 52, height: 52, borderRadius: '50%', border: `2px solid ${mode === '强冷' ? '#ff2438' : 'var(--studio-accent)'}`, boxShadow: mode === '强冷' ? '0 0 16px rgba(255,36,56,0.35)' : '0 0 14px rgba(var(--studio-accent-rgb),0.22)', display: 'grid', placeItems: 'center' }}>
              <MorphIcon icon={mode === '强冷' ? Snowflake : Fan} size={22} color={mode === '强冷' ? '#ff2438' : 'var(--studio-accent)'} />
            </div>
            <span className="tabular" style={{ fontSize: 10.5, fontWeight: 620 }}>{n} · {mode === '强冷' ? '最高' : mode === '固定' ? rpm : 2940 + i * 80}</span>
          </div>
        ))}
      </div>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 4, padding: 3, borderRadius: 999, background: 'rgba(148,163,184,0.14)' }}>
        {(['自动', '固定', '曲线', '强冷'] as const).map((m) => (
          <button key={m} type="button" onClick={() => setMode(m)} style={{ height: 24, borderRadius: 999, border: 'none', background: mode === m ? (m === '强冷' ? '#e11d48' : 'var(--studio-accent)') : 'transparent', color: mode === m ? '#fff' : 'var(--studio-muted)', fontSize: 10.5, fontWeight: 600, cursor: 'default' }}>
            {m}
          </button>
        ))}
      </div>
      {mode === '固定' && (
        <input type="range" className="studio-slider" min={1800} max={5800} step={100} value={rpm} onChange={(e) => setRpm(Number(e.target.value))} style={{ background: `linear-gradient(90deg, var(--studio-accent) ${((rpm - 1800) / 4000) * 100}%, rgba(148,163,184,0.22) 0%)` }} />
      )}
    </div>
  );
}

function FanDemoR2B() {
  const [rpm, setRpm] = useState(3100);
  const db = Math.round(24 + ((rpm - 1800) / 4000) * 28);
  const pct = ((rpm - 1800) / 4000) * 100;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
        <strong className="tabular" style={{ fontSize: 20 }}>{rpm} <span style={{ fontSize: 11, color: 'var(--studio-muted)', fontWeight: 500 }}>RPM</span></strong>
        <span className="tabular" style={{ fontSize: 11.5, fontWeight: 620, color: db > 44 ? '#ff5a5f' : db > 35 ? '#ffaa2b' : '#34d399' }}>估算噪声 {db} dB</span>
      </div>
      <div style={{ position: 'relative', height: 28, borderRadius: 999, background: 'rgba(148,163,184,0.16)', overflow: 'hidden' }}>
        <div style={{ position: 'absolute', inset: '0 auto 0 0', width: `${pct}%`, borderRadius: 999, background: 'linear-gradient(90deg, #10b981, #38a8ff, #ff7a18, #ff2438)', transition: 'width 100ms linear' }} />
        <input type="range" min={1800} max={5800} step={100} value={rpm} onChange={(e) => setRpm(Number(e.target.value))} style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', opacity: 0, cursor: 'default' }} />
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 9.5, color: 'var(--studio-muted)' }}>
        <span>静音 &lt;32dB</span><span>均衡 38dB</span><span>高风压 48dB</span>
      </div>
    </div>
  );
}

function FanDemoR2C() {
  const [mode, setMode] = useState<'自动' | '固定' | '曲线' | '强冷'>('曲线');
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1px 1fr', padding: '8px 0', borderBottom: '1px solid var(--studio-hairline)' }}>
        <div style={{ textAlign: 'center' }}><div style={{ fontSize: 9.5, color: 'var(--studio-muted)' }}>CPU 风扇</div><strong className="tabular" style={{ fontSize: 20 }}>{mode === '强冷' ? 'MAX' : '2940'}</strong></div>
        <div style={{ width: 1, background: 'var(--studio-hairline)' }} />
        <div style={{ textAlign: 'center' }}><div style={{ fontSize: 9.5, color: 'var(--studio-muted)' }}>GPU 风扇</div><strong className="tabular" style={{ fontSize: 20 }}>{mode === '强冷' ? 'MAX' : '3020'}</strong></div>
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', padding: '0 4px' }}>
        {(['自动', '固定', '曲线', '强冷'] as const).map((m) => (
          <button key={m} type="button" onClick={() => setMode(m)} style={{ border: 'none', borderBottom: mode === m ? `2px solid ${m === '强冷' ? '#ff2438' : 'var(--studio-accent)'}` : '2px solid transparent', background: 'transparent', padding: '2px 6px 4px', color: mode === m ? 'var(--studio-fg)' : 'var(--studio-muted)', fontSize: 11.5, fontWeight: mode === m ? 640 : 500, cursor: 'default' }}>
            {m}
          </button>
        ))}
      </div>
    </div>
  );
}

/* ── 7. 左侧导航栏排布（第 2 轮精修） ── */
const NAV_R2 = [
  { id: 'home', label: '主页', icon: House },
  { id: 'perf', label: '性能', icon: Gauge },
  { id: 'gpu', label: '显卡', icon: Gpu },
  { id: 'fan', label: '风扇', icon: Wind },
];

function SidebarDemoR2A() {
  const [idx, setIdx] = useState(1);
  return (
    <div style={{ position: 'relative', display: 'flex', flexDirection: 'column', gap: 6 }}>
      <div style={{ position: 'absolute', left: 0, right: 0, top: 0, height: 36, borderRadius: 999, background: 'linear-gradient(90deg, rgba(var(--studio-accent-rgb), 0.30), rgba(var(--studio-accent-rgb), 0.08))', transform: `translate3d(0, ${idx * 42}px, 0)`, transition: 'transform 260ms cubic-bezier(0.22, 1, 0.36, 1)', pointerEvents: 'none' }}>
        <span style={{ position: 'absolute', left: 6, top: 9, bottom: 9, width: 3.5, borderRadius: 99, background: 'var(--studio-accent)', boxShadow: '0 0 10px var(--studio-accent)' }} />
      </div>
      {NAV_R2.map((it, i) => (
        <button key={it.id} type="button" onClick={() => setIdx(i)} style={{ position: 'relative', zIndex: 1, height: 36, padding: '0 18px', border: 'none', background: 'transparent', display: 'flex', alignItems: 'center', gap: 16, color: idx === i ? 'var(--studio-fg)' : 'var(--studio-muted)', fontWeight: idx === i ? 650 : 500, cursor: 'default' }}>
          <MorphIcon icon={it.icon} size={17} color={idx === i ? 'var(--studio-accent)' : 'currentColor'} />
          <span>{it.label}</span>
        </button>
      ))}
    </div>
  );
}

function SidebarDemoR2B() {
  const [idx, setIdx] = useState(0);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
      {NAV_R2.map((it, i) => (
        <button key={it.id} type="button" onClick={() => setIdx(i)} style={{ position: 'relative', height: 36, padding: '0 16px', borderRadius: 10, border: idx === i ? '1px solid rgba(var(--studio-accent-rgb), 0.45)' : '1px solid transparent', background: idx === i ? 'rgba(var(--studio-accent-rgb), 0.14)' : 'transparent', display: 'flex', alignItems: 'center', justifyContent: 'center', color: idx === i ? 'var(--studio-fg)' : 'var(--studio-muted)', fontWeight: idx === i ? 640 : 500, cursor: 'default', transition: 'all 180ms ease' }}>
          <span style={{ position: 'absolute', left: 16, display: 'inline-flex' }}>
            <MorphIcon icon={it.icon} size={16.5} color={idx === i ? '#fff' : 'currentColor'} />
          </span>
          <span>{it.label}</span>
          <span style={{ position: 'absolute', right: 14, display: 'inline-flex', opacity: idx === i ? 1 : 0 }}>
            <MorphIcon icon={ChevronRight} size={13} color="var(--studio-accent)" />
          </span>
        </button>
      ))}
    </div>
  );
}

function SidebarDemoR2C() {
  const [idx, setIdx] = useState(2);
  const [mini, setMini] = useState(false);
  return (
    <div style={{ width: mini ? 52 : '100%', borderRadius: 12, padding: 6, background: 'rgba(15,23,42,0.34)', border: '1px solid var(--studio-hairline)', display: 'flex', flexDirection: 'column', gap: 4, transition: 'width 240ms cubic-bezier(0.22, 1, 0.36, 1)' }}>
      <button type="button" onClick={() => setMini((v) => !v)} style={{ height: 26, padding: '0 8px', borderRadius: 7, border: 'none', background: 'transparent', display: 'flex', alignItems: 'center', justifyContent: mini ? 'center' : 'space-between', color: 'var(--studio-muted)', fontSize: 10.5, cursor: 'default' }}>
        {!mini && <span>导航坞</span>}
        <MorphIcon icon={mini ? PanelLeftOpen : PanelLeftClose} size={14} color="currentColor" />
      </button>
      {NAV_R2.map((it, i) => (
        <button key={it.id} type="button" onClick={() => setIdx(i)} style={{ height: 30, padding: mini ? 0 : '0 10px', borderRadius: 8, border: 'none', background: idx === i ? 'var(--studio-accent)' : 'transparent', color: idx === i ? '#fff' : 'var(--studio-muted)', display: 'flex', alignItems: 'center', justifyContent: mini ? 'center' : 'flex-start', gap: 10, cursor: 'default', overflow: 'hidden', whiteSpace: 'nowrap' }}>
          <MorphIcon icon={it.icon} size={15.5} color={idx === i ? '#fff' : 'currentColor'} />
          {!mini && <span style={{ fontSize: 12 }}>{it.label}</span>}
        </button>
      ))}
    </div>
  );
}

/* ── 8. 设置页 · 电源与托盘规则排版（第 2 轮精修） ── */
function SettingsDemoR2A() {
  const [hz, setHz] = useState<'60Hz' | '240Hz'>('240Hz');
  const [tray, setTray] = useState(true);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
      <div style={{ display: 'flex', justifyContent: 'space-around', padding: '6px 0 12px', borderBottom: '1px solid var(--studio-hairline)' }}>
        {[['电池健康', '98.4%'], ['当前供电', '交流电'], ['服务引擎', '运行中'], ['版本', 'v2.0']].map(([k, v]) => (
          <div key={k} style={{ textAlign: 'center' }}><div style={{ fontSize: 10.5, color: 'var(--studio-muted)' }}>{k}</div><strong className="tabular" style={{ fontSize: 15 }}>{v}</strong></div>
        ))}
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', padding: '2px 6px' }}>
        <span style={{ fontSize: 12.5 }}>屏幕刷新率（定宽不拉长）</span>
        <div style={{ width: 160, display: 'grid', gridTemplateColumns: '1fr 1fr', padding: 3, borderRadius: 999, background: 'rgba(148,163,184,0.16)' }}>
          {(['60Hz', '240Hz'] as const).map((v) => (
            <button key={v} type="button" onClick={() => setHz(v)} style={{ height: 26, borderRadius: 999, border: 'none', background: hz === v ? 'var(--studio-accent)' : 'transparent', color: hz === v ? '#fff' : 'var(--studio-muted)', fontSize: 11, fontWeight: 620, cursor: 'default' }}>{v}</button>
          ))}
        </div>
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', padding: '2px 6px' }}>
        <span style={{ fontSize: 12.5 }}>关闭主窗驻留托盘（释放渲染内存）</span>
        <button type="button" onClick={() => setTray((v) => !v)} style={{ height: 22, width: 40, borderRadius: 999, border: 'none', background: tray ? 'var(--studio-accent)' : 'rgba(148,163,184,0.28)', position: 'relative', cursor: 'default' }}>
          <span style={{ position: 'absolute', top: 3, left: tray ? 21 : 3, width: 16, height: 16, borderRadius: '50%', background: '#fff', transition: 'left 180ms ease' }} />
        </button>
      </div>
    </div>
  );
}

function SettingsDemoR2B() {
  const [rule, setRule] = useState<'destroy' | 'hide' | 'exit'>('destroy');
  const [cat, setCat] = useState('托盘规则');
  return (
    <div style={{ display: 'grid', gridTemplateColumns: '150px 1px 1fr', gap: 16, alignItems: 'center' }}>
      <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
        {['常规行为', '显示与电源', '托盘规则', '诊断维护'].map((c) => (
          <button key={c} type="button" onClick={() => setCat(c)} style={{ height: 30, padding: '0 10px', borderRadius: 7, border: 'none', background: cat === c ? 'rgba(var(--studio-accent-rgb), 0.2)' : 'transparent', color: cat === c ? 'var(--studio-fg)' : 'var(--studio-muted)', textAlign: 'left', fontSize: 12, fontWeight: cat === c ? 620 : 500, cursor: 'default' }}>{c}</button>
        ))}
      </div>
      <div style={{ width: 1, height: '100%', background: 'var(--studio-hairline)' }} />
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 8 }}>
        {([['destroy', '释放内存驻留', '推荐'], ['hide', '隐藏窗口秒开', '常驻'], ['exit', '彻底退出程序', '关闭']] as const).map(([id, title, tag]) => (
          <button key={id} type="button" onClick={() => setRule(id)} style={{ padding: '12px 10px', borderRadius: 10, border: rule === id ? '1px solid var(--studio-accent)' : '1px solid var(--studio-hairline)', background: rule === id ? 'rgba(var(--studio-accent-rgb), 0.16)' : 'var(--studio-card)', textAlign: 'left', display: 'flex', flexDirection: 'column', gap: 4, cursor: 'default' }}>
            <strong style={{ fontSize: 12 }}>{title}</strong>
            <span style={{ fontSize: 10, color: rule === id ? 'var(--studio-accent)' : 'var(--studio-muted)' }}>{tag}</span>
          </button>
        ))}
      </div>
    </div>
  );
}

function SettingsDemoR2C() {
  const [scene, setScene] = useState<'ac' | 'dc'>('ac');
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'inline-flex', gap: 6 }}>
        <button type="button" className={`pick-btn ${scene === 'ac' ? 'is-picked' : ''}`} onClick={() => setScene('ac')}>⚡ 插电主力场景</button>
        <button type="button" className={`pick-btn ${scene === 'dc' ? 'is-picked' : ''}`} onClick={() => setScene('dc')}>🍃 电池便携场景</button>
      </div>
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10 }}>
        <div style={{ padding: '10px 14px', borderRadius: 10, background: 'var(--studio-card)', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <span style={{ fontSize: 12 }}>自动刷新率</span>
          <strong className="tabular" style={{ color: 'var(--studio-accent)' }}>{scene === 'ac' ? '240 Hz' : '60 Hz'}</strong>
        </div>
        <div style={{ padding: '10px 14px', borderRadius: 10, background: 'var(--studio-card)', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <span style={{ fontSize: 12 }}>默认电源策略</span>
          <strong style={{ color: 'var(--studio-accent)' }}>{scene === 'ac' ? '性能模式' : '能效节能'}</strong>
        </div>
      </div>
    </div>
  );
}

export const _DEMO_ICONS_REF = [Activity, BatteryCharging, Clock, Cpu, Flame, Lightbulb, Monitor, Settings, Sparkles];

export const PANEL_DEMO_GROUPS: PanelDemoGroup[] = [
  {
    id: 'home-mode-bar',
    page: '首页',
    title: '性能模式切换栏',
    summary: '第 2 轮精修：同排滑动子档、机甲卡片坞与悬浮双岛三种高质感方向。',
    layout: 'stack',
    round2: true,
    variants: [
      { id: 'A', name: '液态磁吸光翼轨', desc: '渐变发光滑块 + 同排右侧滑出子档（不撑高页面）', render: () => <ModeBarDemoA /> },
      { id: 'B', name: '旗舰机甲卡片坞', desc: '功耗标牌 + 卡片内直接切换静音/默认/极限', render: () => <ModeBarDemoB /> },
      { id: 'C', name: '极光悬浮双岛', desc: '无边框一体悬浮主岛 + 底部轻盈文字子档条', render: () => <ModeBarDemoC /> },
    ],
  },
  {
    id: 'home-telemetry',
    page: '首页',
    title: '硬件遥测双联卡',
    summary: '第 2 轮精修：实时动态折线、呼应液态滑轨的能量槽与 240° 热力弧表。',
    layout: 'grid3',
    round2: true,
    variants: [
      { id: 'A', name: '旗舰双轨曲线仪', desc: '实时平滑波形 + 温度功耗风扇同览', render: () => <TelemetryDemoA /> },
      { id: 'B', name: '液态能量槽仪表', desc: '全宽圆角液态胶囊，风格与滑轨方案 B 统一', render: () => <TelemetryDemoB /> },
      { id: 'C', name: '240° 热力刻度弧表', desc: '冷→暖→红渐变圆弧 + 中央大数字', render: () => <TelemetryDemoC /> },
    ],
  },
  {
    id: 'perf-sliders',
    page: '性能',
    title: '基础调校滑轨控件',
    summary: '第 1 轮已选定：方案 B · 胶囊液态填充轨（已为你锁定保留）。',
    layout: 'grid3',
    round2: false,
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
    summary: '第 2 轮精修：拖动模拟负载滑轨，对比涡轮双弧、液态竖柱舱与 2D 相图。',
    layout: 'grid3',
    round2: true,
    variants: [
      { id: 'A', name: '涡轮双弧功率计', desc: '外刻度功耗弧 + 内热力弧 + 降频状态徽标', render: () => <BoundaryWrapperR2 mode="A" /> },
      { id: 'B', name: '液态三联竖柱舱', desc: 'SPL / SPPT / 温度墙液位实时起伏', render: () => <BoundaryWrapperR2 mode="B" /> },
      { id: 'C', name: '2D 功耗-温度相图', desc: '真实工作点坐标系 + 温墙警示区', render: () => <BoundaryWrapperR2 mode="C" /> },
    ],
  },
  {
    id: 'gpu-mux',
    page: '显卡',
    title: '显卡切换与信号链路',
    summary: '第 2 轮精修：双芯片光纤路由、帧率/续航对比卡与液态顶栏全景面板。',
    layout: 'grid3',
    round2: true,
    variants: [
      { id: 'A', name: '实景双芯片路由舞台', desc: 'AMD/RTX 芯片经光纤动态流向主屏', render: () => <MuxDemoR2A /> },
      { id: 'B', name: '帧率/续航双条特性卡', desc: '一目了然比较三档收益与重启提示', render: () => <MuxDemoR2B /> },
      { id: 'C', name: '液态顶栏 + 全景面板', desc: '紧凑胶囊切换 + 三栏链路快照', render: () => <MuxDemoR2C /> },
    ],
  },
  {
    id: 'fan-deck',
    page: '风扇',
    title: '转速仪表与控制策略',
    summary: '第 2 轮精修：精密双扇盘、声学分贝能量条与极简一体化散热坞。',
    layout: 'grid3',
    round2: true,
    variants: [
      { id: 'A', name: '双扇盘 + 液态四档栏', desc: '自动/固定/曲线/强冷切换，固定展开滑轨', render: () => <FanDemoR2A /> },
      { id: 'B', name: '声学分贝液态仪', desc: '估算 dB 噪声 + 渐变液态拖拽条', render: () => <FanDemoR2B /> },
      { id: 'C', name: '极简一体化散热坞', desc: '大号等宽双读数 + 无边框底线切换', render: () => <FanDemoR2C /> },
    ],
  },
  {
    id: 'sidebar-nav',
    page: '全局',
    title: '左侧导航栏排布',
    summary: '第 2 轮精修：液态全宽胶囊、对称居中长条与双层可折叠悬浮坞。',
    layout: 'grid3',
    round2: true,
    variants: [
      { id: 'A', name: '液态全宽胶囊追踪', desc: '宽呼吸间距 + 左侧发光竖条弹簧追踪', render: () => <SidebarDemoR2A /> },
      { id: 'B', name: '极简对称光学居中', desc: '图标微靠左 + 标题居中 + 微箭提示', render: () => <SidebarDemoR2B /> },
      { id: 'C', name: '双层玻璃可折叠坞', desc: '点击顶部按钮体验折叠/展开平滑过渡', render: () => <SidebarDemoR2C /> },
    ],
  },
  {
    id: 'settings-layout',
    page: '设置',
    title: '电源与托盘规则排版',
    summary: '第 2 轮精修：定宽控件流、左右锚点工作台与插电/电池双场景联动。',
    layout: 'stack',
    round2: true,
    variants: [
      { id: 'A', name: '顶部指标流 + 定宽清单', desc: '电池/供电/引擎一行展示 + 定宽分段开关', render: () => <SettingsDemoR2A /> },
      { id: 'B', name: '左右分栏锚点工作台', desc: '托盘驻留 3 选 1 卡片，消除留白空洞', render: () => <SettingsDemoR2B /> },
      { id: 'C', name: '场景联动双列卡片', desc: '插电主力 / 电池便携一键切换对比', render: () => <SettingsDemoR2C /> },
    ],
  },
];
