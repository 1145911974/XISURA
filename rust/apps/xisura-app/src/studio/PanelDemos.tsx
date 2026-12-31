import { useEffect, useState, type ReactNode } from 'react';
import { MorphIcon } from 'morphicons/react';
import {
  Activity,
  BatteryCharging,
  Bluetooth,
  Check,
  Clock,
  Cpu,
  Fan,
  Flame,
  Gamepad2,
  Gauge,
  HardDrive,
  Keyboard,
  LaptopMinimalCheck,
  Layers2,
  Lightbulb,
  MemoryStick,
  Moon,
  Plus,
  Rocket,
  Scale,
  Snowflake,
  Sparkles,
  Sun,
  Thermometer,
  Wifi,
  Wind,
  Zap,
} from 'lucide';
import type { VariantChoice } from './iconCatalog';

export interface FinalizedPanelSummary {
  id: string;
  page: string;
  title: string;
  status: string;
  note: string;
}

export const FINALIZED_PANELS_SUMMARY: FinalizedPanelSummary[] = [
  { id: 'perf-sliders', page: '性能', title: '基础调校滑轨控件', status: '已应用 · 液态胶囊', note: '统一为图二风格胶囊填充轨（全局滑轨一致）' },
  { id: 'settings-layout', page: '设置', title: '电源与托盘规则排版', status: '已应用 · 方案 A', note: '顶部指标流 + 定宽分段开关' },
  { id: 'perf-advanced', page: '性能', title: '高级 CPU 调校 / 逐核曲线', status: '已应用 · 方案 B', note: 'CCD 分组液态滑轨' },
  { id: 'gpu-overview', page: '显卡', title: 'GPU 概览与核心参数卡', status: '已应用 · 方案 C', note: '液态全景遥测带（全部 12 板块已定案）' },
  { id: 'gpu-tuning', page: '显卡', title: '频率调节与 V/F 曲线', status: '已应用 · 方案 A', note: '液态双胶囊偏移轨（已统一 ProSlider）' },
  { id: 'auto-rules', page: '自动', title: '触发条件与应用规则列表', status: '已应用 · 方案 A', note: '精简应用开关清单' },
  { id: 'preset-picker', page: '全局', title: '模式与预设选择弹窗', status: '已应用 · 方案 A', note: '左模式右预设双栏' },
  { id: 'home-mode-bar', page: '首页', title: '性能模式切换栏', status: '保持现状', note: '无需再修改' },
  { id: 'home-telemetry', page: '首页', title: '硬件遥测双联卡', status: '保持现状', note: '无需再修改' },
  { id: 'home-sys-cards', page: '首页', title: '内存 / 存储 / 风扇底部三联卡', status: '保持现状', note: '第 3 轮已标记不修改' },
  { id: 'perf-boundary', page: '性能', title: 'CPU 运行边界可视化', status: '保持现状', note: '第 3 轮已标记不修改' },
  { id: 'fan-deck', page: '风扇', title: '转速仪表与控制策略', status: '保持现状', note: '无需再修改' },
  { id: 'fan-curve', page: '风扇', title: '温度响应曲线编辑器', status: '保持现状', note: '第 3 轮已标记不修改' },
  { id: 'lighting-studio', page: '灯光', title: '键盘灯效预览与调色区', status: '保持现状', note: '第 3 轮已标记不修改' },
  { id: 'auto-decision', page: '自动', title: '当前判定与调度策略', status: '保持现状', note: '第 3 轮已标记不修改' },
  { id: 'quick-console-layout', page: '快捷控制台', title: '快捷控制台整体排布结构', status: '保持现状', note: '第 3 轮已标记不修改' },
  { id: 'quick-console-fan', page: '快捷控制台', title: '内联风扇控制区', status: '保持现状', note: '第 3 轮已标记不修改' },
  { id: 'sidebar-nav', page: '全局', title: '左侧导航栏排布', status: '保持现状', note: '无需再修改' },
  { id: 'gpu-mux', page: '显卡', title: '显卡切换与信号链路', status: '保持视觉 · 已动态化', note: '已新增流动光包与端口脉冲动画' },
];

export interface PanelDemoGroup {
  id: string;
  page: string;
  title: string;
  summary: string;
  layout: 'grid3' | 'stack';
  round4?: boolean;
  renderCurrent: () => ReactNode;
  variants: [
    { id: VariantChoice; name: string; desc: string; render: () => ReactNode },
    { id: VariantChoice; name: string; desc: string; render: () => ReactNode },
    { id: VariantChoice; name: string; desc: string; render: () => ReactNode },
  ];
}

function useSimPulse(ms = 900) {
  const [tick, setTick] = useState(0);
  useEffect(() => {
    const t = window.setInterval(() => setTick((v) => v + 1), ms);
    return () => window.clearInterval(t);
  }, [ms]);
  return tick;
}

/* ── 1. 首页 · 内存 / 存储 / 风扇底部三联卡 ── */
function HomeSysCardsA() {
  const tick = useSimPulse();
  const ramPct = 49 + Math.round(Math.sin(tick * 0.5) * 4);
  const fanRpm = 2940 + Math.round(Math.cos(tick * 0.6) * 90);
  const items = [
    { icon: MemoryStick, label: '内存', val: `${((ramPct / 100) * 31.2).toFixed(1)} GB`, pct: ramPct, color: '#a855f7' },
    { icon: HardDrive, label: '存储', val: '834 GB', pct: 59, color: '#10b981' },
    { icon: Wind, label: '风扇', val: `${fanRpm}`, pct: Math.round(((fanRpm - 1800) / 4000) * 100), color: 'var(--studio-accent)' },
  ];
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
      {items.map((it) => (
        <div key={it.label} style={{ display: 'grid', gridTemplateColumns: '68px 1fr 54px', alignItems: 'center', gap: 8, padding: '8px 10px', borderRadius: 11, background: 'var(--studio-card)' }}>
          <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: 11.5, fontWeight: 600 }}>
            <MorphIcon icon={it.icon} size={14} color={it.color} />
            {it.label}
          </span>
          <div style={{ height: 7, borderRadius: 999, background: 'rgba(148,163,184,0.16)', overflow: 'hidden' }}>
            <div style={{ height: '100%', width: `${it.pct}%`, borderRadius: 999, background: it.color, transition: 'width 650ms ease' }} />
          </div>
          <strong className="tabular" style={{ fontSize: 11, textAlign: 'right' }}>{it.val}</strong>
        </div>
      ))}
    </div>
  );
}

function HomeSysCardsB() {
  const tick = useSimPulse();
  const ramPct = 51 + Math.round(Math.sin(tick * 0.4) * 5);
  const items = [
    { label: '内存', main: `${ramPct}%`, sub: '15.9 / 31.2G', pct: ramPct, color: '#a855f7' },
    { label: '存储', main: '59%', sub: '834 / 1407G', pct: 59, color: '#10b981' },
    { label: '散热', main: `${2920 + Math.round(Math.cos(tick * 0.6) * 80)}`, sub: 'RPM 均衡', pct: 46, color: '#38a8ff' },
  ];
  const r = 21;
  const circ = 2 * Math.PI * r;
  return (
    <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 8 }}>
      {items.map((it) => (
        <div key={it.label} style={{ padding: '10px 6px', borderRadius: 12, background: 'var(--studio-card)', display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 4 }}>
          <div style={{ position: 'relative', width: 52, height: 52, display: 'grid', placeItems: 'center' }}>
            <svg width="52" height="52" viewBox="0 0 52 52">
              <circle cx="26" cy="26" r={r} fill="none" stroke="rgba(148,163,184,0.16)" strokeWidth="4.5" />
              <circle cx="26" cy="26" r={r} fill="none" stroke={it.color} strokeWidth="4.5" strokeLinecap="round" strokeDasharray={`${(it.pct / 100) * circ} ${circ}`} transform="rotate(-90 26 26)" style={{ transition: 'stroke-dasharray 650ms ease' }} />
            </svg>
            <strong className="tabular" style={{ position: 'absolute', fontSize: 10.5 }}>{it.main}</strong>
          </div>
          <span style={{ fontSize: 11, fontWeight: 620 }}>{it.label}</span>
          <span className="tabular" style={{ fontSize: 9.5, color: 'var(--studio-muted)' }}>{it.sub}</span>
        </div>
      ))}
    </div>
  );
}

function HomeSysCardsC() {
  const tick = useSimPulse();
  const rpm = 2950 + Math.round(Math.sin(tick * 0.7) * 110);
  return (
    <div style={{ padding: '12px 10px', borderRadius: 13, background: 'var(--studio-card)', border: '1px solid var(--studio-hairline)', display: 'grid', gridTemplateColumns: '1fr 1px 1fr 1px 1fr', alignItems: 'center', textAlign: 'center' }}>
      <div>
        <div style={{ fontSize: 10, color: 'var(--studio-muted)' }}>内存 RAM</div>
        <strong className="tabular" style={{ fontSize: 16 }}>15.9<span style={{ fontSize: 10, opacity: 0.7 }}> G</span></strong>
        <div style={{ fontSize: 9.5, color: '#a855f7' }}>DDR5 · 5600</div>
      </div>
      <div style={{ width: 1, height: 34, background: 'var(--studio-hairline)' }} />
      <div>
        <div style={{ fontSize: 10, color: 'var(--studio-muted)' }}>存储 SSD</div>
        <strong className="tabular" style={{ fontSize: 16 }}>834<span style={{ fontSize: 10, opacity: 0.7 }}> G</span></strong>
        <div style={{ fontSize: 9.5, color: '#10b981' }}>健康 99%</div>
      </div>
      <div style={{ width: 1, height: 34, background: 'var(--studio-hairline)' }} />
      <div>
        <div style={{ fontSize: 10, color: 'var(--studio-muted)' }}>双扇转速</div>
        <strong className="tabular" style={{ fontSize: 16 }}>{rpm}</strong>
        <div style={{ fontSize: 9.5, color: 'var(--studio-accent)' }}>EC 自动</div>
      </div>
    </div>
  );
}

/* ── 2. 性能 · CPU 运行边界可视化 ── */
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
            <rect x="148" y="10" width="50" height="44" fill="rgba(255,36,56,0.18)" />
            <text x="173" y="24" textAnchor="middle" fill="#ff5a5f" fontSize="8.5">温墙区</text>
            <line x1="26" y1="54" x2="198" y2="54" stroke="rgba(148,163,184,0.22)" strokeDasharray="3 3" />
            <line x1="148" y1="10" x2="148" y2="94" stroke="rgba(255,90,95,0.45)" strokeDasharray="3 3" />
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

/* ── 3. 性能 · 高级 CPU 调校 / 逐核曲线 ── */
function PerfAdvancedA() {
  const [vals, setVals] = useState([-15, -18, -12, -16, -20, -14, -15, -10]);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 6 }}>
        {vals.map((v, i) => (
          <div key={i} style={{ padding: '7px 4px', borderRadius: 9, background: 'var(--studio-card)', textAlign: 'center', display: 'flex', flexDirection: 'column', gap: 3 }}>
            <span style={{ fontSize: 9.5, color: 'var(--studio-muted)' }}>C{i}</span>
            <strong className="tabular" style={{ fontSize: 12, color: 'var(--studio-accent)' }}>{v}</strong>
            <div style={{ display: 'flex', justifyContent: 'center', gap: 3 }}>
              <button type="button" className="pick-btn" style={{ width: 18, height: 18, padding: 0, fontSize: 10 }} onClick={() => setVals((arr) => arr.map((x, k) => (k === i ? Math.max(-30, x - 1) : x)))}>-</button>
              <button type="button" className="pick-btn" style={{ width: 18, height: 18, padding: 0, fontSize: 10 }} onClick={() => setVals((arr) => arr.map((x, k) => (k === i ? Math.min(0, x + 1) : x)))}>+</button>
            </div>
          </div>
        ))}
      </div>
      <div style={{ fontSize: 10, color: 'var(--studio-muted)', textAlign: 'center' }}>独立微调每核 Curve Optimizer 偏移 (-30 ~ 0)</div>
    </div>
  );
}

function PerfAdvancedB() {
  const [base, setBase] = useState(-15);
  const [group, setGroup] = useState<'all' | 'ccd0' | 'ccd1'>('all');
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 4, padding: 3, borderRadius: 999, background: 'rgba(148,163,184,0.14)' }}>
        {([['all', '全核联动'], ['ccd0', 'CCD0 频核'], ['ccd1', 'CCD1 能效']] as const).map(([k, lbl]) => (
          <button key={k} type="button" onClick={() => setGroup(k)} style={{ height: 24, borderRadius: 999, border: 'none', background: group === k ? 'var(--studio-accent)' : 'transparent', color: group === k ? '#fff' : 'var(--studio-muted)', fontSize: 10.5, fontWeight: 600, cursor: 'default' }}>{lbl}</button>
        ))}
      </div>
      <div style={{ position: 'relative', height: 34, borderRadius: 999, background: 'rgba(148,163,184,0.16)', overflow: 'hidden' }}>
        <div style={{ position: 'absolute', inset: '0 auto 0 0', width: `${(Math.abs(base) / 30) * 100}%`, background: 'linear-gradient(90deg, rgba(var(--studio-accent-rgb), 0.55), var(--studio-accent))', transition: 'width 100ms linear' }} />
        <div style={{ position: 'relative', zIndex: 1, height: '100%', padding: '0 13px', display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 11.5, fontWeight: 600, color: '#fff', pointerEvents: 'none' }}>
          <span>曲线负压偏移</span>
          <span className="tabular">{base} mV</span>
        </div>
        <input type="range" min={-30} max={0} value={base} onChange={(e) => setBase(Number(e.target.value))} style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', opacity: 0, cursor: 'default' }} />
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10, color: 'var(--studio-muted)' }}>
        <span>稳健保守 (-10)</span><span>甜点推荐 (-18)</span><span>极限激进 (-30)</span>
      </div>
    </div>
  );
}

function PerfAdvancedC() {
  const [tier, setTier] = useState<'safe' | 'sweet' | 'extreme'>('sweet');
  const [open, setOpen] = useState(false);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 6 }}>
        {([['safe', '稳健', '-10'], ['sweet', '甜点', '-18'], ['extreme', '极限', '-25']] as const).map(([k, t, v]) => (
          <button key={k} type="button" onClick={() => setTier(k)} style={{ padding: '10px 6px', borderRadius: 10, border: tier === k ? '1px solid var(--studio-accent)' : '1px solid var(--studio-hairline)', background: tier === k ? 'rgba(var(--studio-accent-rgb), 0.16)' : 'var(--studio-card)', cursor: 'default', display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 2 }}>
            <strong style={{ fontSize: 12 }}>{t}</strong>
            <span className="tabular" style={{ fontSize: 11, color: 'var(--studio-accent)' }}>{v}</span>
          </button>
        ))}
      </div>
      <button type="button" className="pick-btn" style={{ alignSelf: 'center', height: 24 }} onClick={() => setOpen((v) => !v)}>
        {open ? '收起逐核详情 ▲' : '展开逐核微调 ▼'}
      </button>
      {open && (
        <div style={{ display: 'flex', justifyContent: 'space-around', fontSize: 10, color: 'var(--studio-muted)', paddingTop: 4, borderTop: '1px solid var(--studio-hairline)' }}>
          {['C0', 'C1', 'C2', 'C3', 'C4', 'C5'].map((c) => <span key={c} className="tabular">{c}:{tier === 'safe' ? '-10' : tier === 'sweet' ? '-18' : '-25'}</span>)}
        </div>
      )}
    </div>
  );
}

/* ── 4. 显卡 · GPU 概览与核心参数卡（第 4 轮全新三套 + 当前真实还原） ── */
function GpuOverviewCurrent() {
  const tick = useSimPulse();
  const util = 2 + Math.round(Math.abs(Math.sin(tick * 0.5)) * 18);
  const temp = 45 + Math.round(Math.sin(tick * 0.4) * 3);
  const pwr = 17 + Math.round(Math.abs(Math.cos(tick * 0.4)) * 12);
  const r = 34;
  const arcLen = 2 * Math.PI * r * 0.75;
  return (
    <div style={{ display: 'grid', gridTemplateColumns: '92px 1px 1fr', gap: 10, alignItems: 'center', padding: '6px 4px' }}>
      <div style={{ position: 'relative', width: 92, height: 92, display: 'grid', placeItems: 'center' }}>
        <svg width="92" height="92" viewBox="0 0 92 92">
          <circle cx="46" cy="46" r={r} fill="none" stroke="rgba(255,255,255,0.12)" strokeWidth="5.5" strokeLinecap="round" strokeDasharray={`${arcLen} 400`} transform="rotate(135 46 46)" />
          <circle cx="46" cy="46" r={r} fill="none" stroke="#ff2560" strokeWidth="5.5" strokeLinecap="round" strokeDasharray={`${(util / 100) * arcLen} 400`} transform="rotate(135 46 46)" style={{ transition: 'stroke-dasharray 500ms ease' }} />
          <rect x="27" y="27" width="38" height="38" rx="9" fill="#131924" stroke="rgba(255,255,255,0.22)" />
        </svg>
        <div style={{ position: 'absolute', textAlign: 'center', lineHeight: 1.05 }}>
          <strong className="tabular" style={{ fontSize: 13 }}>{util}%</strong>
          <div style={{ fontSize: 7.5, color: 'var(--studio-muted)' }}>利用率</div>
        </div>
      </div>
      <div style={{ width: 1, height: 82, background: 'var(--studio-hairline)' }} />
      <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
        {[
          { k: 'GPU 温度', v: `${temp} °C`, pct: ((temp - 30) / 70) * 100, c: 'linear-gradient(90deg,#38a8ff,#ffaa2b,#ff2438)' },
          { k: 'GPU 功耗', v: `${pwr} / 55W`, pct: (pwr / 55) * 100, c: 'linear-gradient(90deg,#ff7a1a,#ffb22f)' },
          { k: '显存占用', v: '3.3 / 8.0 GB', pct: 41, c: 'linear-gradient(90deg,#38bdf8,#818cf8)' },
        ].map((row) => (
          <div key={row.k} style={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10 }}>
              <span style={{ color: 'var(--studio-muted)' }}>{row.k}</span>
              <strong className="tabular">{row.v}</strong>
            </div>
            <div style={{ height: 4, borderRadius: 99, background: 'rgba(148,163,184,0.18)', overflow: 'hidden' }}>
              <div style={{ height: '100%', width: `${row.pct}%`, borderRadius: 99, background: row.c, transition: 'width 500ms ease' }} />
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}

function GpuOverviewR4A() {
  const tick = useSimPulse();
  const util = 42 + Math.round(Math.sin(tick * 0.55) * 18);
  const temp = 54 + Math.round(Math.cos(tick * 0.45) * 6);
  const pwr = 56 + Math.round(Math.sin(tick * 0.6) * 14);
  const vram = 48;
  const r1 = 36;
  const r2 = 27;
  const arc1 = 2 * Math.PI * r1 * 0.78;
  const arc2 = 2 * Math.PI * r2 * 0.78;
  return (
    <div style={{ display: 'grid', gridTemplateColumns: '96px 1fr', gap: 12, alignItems: 'center' }}>
      <div style={{ position: 'relative', width: 96, height: 96, display: 'grid', placeItems: 'center' }}>
        <svg width="96" height="96" viewBox="0 0 96 96">
          <circle cx="48" cy="48" r={r1} fill="none" stroke="rgba(148,163,184,0.16)" strokeWidth="6" strokeLinecap="round" strokeDasharray={`${arc1} 400`} transform="rotate(130 48 48)" />
          <circle cx="48" cy="48" r={r1} fill="none" stroke="#5bed63" strokeWidth="6" strokeLinecap="round" strokeDasharray={`${(util / 100) * arc1} 400`} transform="rotate(130 48 48)" style={{ transition: 'stroke-dasharray 500ms ease' }} />
          <circle cx="48" cy="48" r={r2} fill="none" stroke="rgba(148,163,184,0.14)" strokeWidth="4.5" strokeLinecap="round" strokeDasharray={`${arc2} 400`} transform="rotate(130 48 48)" />
          <circle cx="48" cy="48" r={r2} fill="none" stroke="#ff7a18" strokeWidth="4.5" strokeLinecap="round" strokeDasharray={`${((temp - 30) / 70) * arc2} 400`} transform="rotate(130 48 48)" style={{ transition: 'stroke-dasharray 500ms ease' }} />
        </svg>
        <div style={{ position: 'absolute', textAlign: 'center', lineHeight: 1.05 }}>
          <strong className="tabular" style={{ fontSize: 15, color: '#5bed63' }}>{util}%</strong>
          <div className="tabular" style={{ fontSize: 9, color: '#ffaa2b' }}>{temp}°C</div>
        </div>
      </div>
      <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
        <div style={{ position: 'relative', height: 30, borderRadius: 999, background: 'rgba(148,163,184,0.16)', overflow: 'hidden' }}>
          <div style={{ position: 'absolute', inset: '0 auto 0 0', width: `${(pwr / 140) * 100}%`, background: 'linear-gradient(90deg, rgba(255,122,24,0.52), #ff7a18)', transition: 'width 500ms ease' }} />
          <div style={{ position: 'relative', zIndex: 1, height: '100%', padding: '0 12px', display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 11, fontWeight: 620, color: '#fff' }}>
            <span>GPU 功耗</span>
            <span className="tabular">{pwr} / 140W</span>
          </div>
        </div>
        <div style={{ position: 'relative', height: 30, borderRadius: 999, background: 'rgba(148,163,184,0.16)', overflow: 'hidden' }}>
          <div style={{ position: 'absolute', inset: '0 auto 0 0', width: `${vram}%`, background: 'linear-gradient(90deg, rgba(47,224,245,0.48), #2fe0f5)', transition: 'width 500ms ease' }} />
          <div style={{ position: 'relative', zIndex: 1, height: '100%', padding: '0 12px', display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 11, fontWeight: 620, color: '#fff' }}>
            <span>显存占用</span>
            <span className="tabular">3.8 / 8.0G</span>
          </div>
        </div>
      </div>
    </div>
  );
}

function GpuOverviewR4B() {
  const tick = useSimPulse();
  const temp = 53 + Math.round(Math.sin(tick * 0.5) * 4);
  const pwr = 68 + Math.round(Math.cos(tick * 0.6) * 12);
  const clk = 1980 + Math.round(Math.sin(tick * 0.5) * 180);
  const tiles = [
    { k: '核心温度', v: `${temp}°C`, pct: ((temp - 30) / 70) * 100, c: '#ff7a18' },
    { k: '实时功耗', v: `${pwr} W`, pct: (pwr / 140) * 100, c: '#ffb22f' },
    { k: '显存占用', v: '3.8/8.0G', pct: 48, c: '#2fe0f5' },
    { k: '核心频率', v: `${clk}`, pct: (clk / 2685) * 100, c: '#5bed63' },
  ];
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <strong style={{ fontSize: 12 }}>RTX 4060 Laptop</strong>
        <span style={{ fontSize: 9.5, padding: '2px 7px', borderRadius: 99, background: 'rgba(91,237,99,0.16)', color: '#5bed63', fontWeight: 620 }}>● P0 实时遥测</span>
      </div>
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 7 }}>
        {tiles.map((t) => (
          <div key={t.k} style={{ padding: '8px 10px', borderRadius: 10, background: 'var(--studio-card)', display: 'flex', flexDirection: 'column', gap: 5 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
              <span style={{ fontSize: 9.5, color: 'var(--studio-muted)' }}>{t.k}</span>
              <strong className="tabular" style={{ fontSize: 12.5 }}>{t.v}</strong>
            </div>
            <div style={{ height: 4, borderRadius: 99, background: 'rgba(148,163,184,0.16)', overflow: 'hidden' }}>
              <div style={{ height: '100%', width: `${t.pct}%`, borderRadius: 99, background: t.c, transition: 'width 500ms ease' }} />
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}

function GpuOverviewR4C() {
  const tick = useSimPulse();
  const util = 58 + Math.round(Math.sin(tick * 0.55) * 16);
  const temp = 55 + Math.round(Math.cos(tick * 0.45) * 5);
  const pwr = 74 + Math.round(Math.sin(tick * 0.6) * 14);
  return (
    <div style={{ display: 'grid', gridTemplateColumns: '86px 1px 1fr', gap: 12, alignItems: 'center' }}>
      <div style={{ textAlign: 'center', display: 'flex', flexDirection: 'column', gap: 2 }}>
        <span style={{ fontSize: 9.5, color: 'var(--studio-muted)' }}>实时负载</span>
        <strong className="tabular" style={{ fontSize: 28, color: '#5bed63', lineHeight: 1.05 }}>{util}<span style={{ fontSize: 12 }}>%</span></strong>
        <span className="tabular" style={{ fontSize: 9.5, color: 'var(--studio-muted)' }}>2175 MHz</span>
      </div>
      <div style={{ width: 1, height: 86, background: 'var(--studio-hairline)' }} />
      <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
        {[
          { k: '核心温度', v: `${temp} °C`, pct: ((temp - 30) / 70) * 100, c: 'linear-gradient(90deg, rgba(255,122,24,0.5), #ff3b5c)' },
          { k: '实时功耗', v: `${pwr} W`, pct: (pwr / 140) * 100, c: 'linear-gradient(90deg, rgba(91,237,99,0.5), #5bed63)' },
          { k: '显存占用', v: '3.8 / 8.0G', pct: 48, c: 'linear-gradient(90deg, rgba(56,168,255,0.5), #2fe0f5)' },
        ].map((r) => (
          <div key={r.k} style={{ position: 'relative', height: 26, borderRadius: 999, background: 'rgba(148,163,184,0.16)', overflow: 'hidden' }}>
            <div style={{ position: 'absolute', inset: '0 auto 0 0', width: `${r.pct}%`, background: r.c, transition: 'width 500ms ease' }} />
            <div style={{ position: 'relative', zIndex: 1, height: '100%', padding: '0 11px', display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 10.5, fontWeight: 620, color: '#fff' }}>
              <span>{r.k}</span>
              <span className="tabular">{r.v}</span>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}

/* ── 5. 显卡 · 频率调节与 V/F 曲线 ── */
function GpuTuningA() {
  const [core, setCore] = useState(120);
  const [mem, setMem] = useState(400);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      {[
        { k: '核心偏移', v: core, min: -200, max: 300, unit: 'MHz', set: setCore },
        { k: '显存偏移', v: mem, min: -200, max: 1000, unit: 'MHz', set: setMem },
      ].map((s) => (
        <div key={s.k} style={{ position: 'relative', height: 32, borderRadius: 999, background: 'rgba(148,163,184,0.16)', overflow: 'hidden' }}>
          <div style={{ position: 'absolute', inset: '0 auto 0 0', width: `${((s.v - s.min) / (s.max - s.min)) * 100}%`, background: 'linear-gradient(90deg, rgba(91,237,99,0.55), #5bed63)', transition: 'width 90ms linear' }} />
          <div style={{ position: 'relative', zIndex: 1, height: '100%', padding: '0 12px', display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 11, fontWeight: 600, color: '#fff', pointerEvents: 'none' }}>
            <span>{s.k}</span>
            <span className="tabular">{s.v >= 0 ? `+${s.v}` : s.v} {s.unit}</span>
          </div>
          <input type="range" min={s.min} max={s.max} step={10} value={s.v} onChange={(e) => s.set(Number(e.target.value))} style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', opacity: 0, cursor: 'default' }} />
        </div>
      ))}
    </div>
  );
}

function GpuTuningB() {
  const [shift, setShift] = useState(110);
  const pts = [0, 1, 2, 3, 4].map((i) => `${18 + i * 44},${86 - i * 13 - Math.round(shift / 14)}`).join(' ');
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
      <svg width="100%" height="94" viewBox="0 0 212 94">
        <line x1="16" y1="86" x2="198" y2="86" stroke="rgba(148,163,184,0.22)" />
        <polyline points="18,86 62,73 106,60 150,47 194,34" fill="none" stroke="rgba(148,163,184,0.4)" strokeDasharray="3 3" strokeWidth="1.5" />
        <polyline points={pts} fill="none" stroke="#5bed63" strokeWidth="2.4" strokeLinecap="round" style={{ transition: 'all 180ms ease' }} />
        {[0, 1, 2, 3, 4].map((i) => (
          <circle key={i} cx={18 + i * 44} cy={86 - i * 13 - Math.round(shift / 14)} r="3.6" fill="#fff" stroke="#5bed63" strokeWidth="2" />
        ))}
      </svg>
      <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
        <span style={{ fontSize: 10, color: 'var(--studio-muted)', whiteSpace: 'nowrap' }}>曲线抬升</span>
        <input type="range" className="studio-slider" min={-100} max={240} step={10} value={shift} onChange={(e) => setShift(Number(e.target.value))} style={{ background: `linear-gradient(90deg, #5bed63 ${((shift + 100) / 340) * 100}%, rgba(148,163,184,0.22) 0%)` }} />
        <span className="tabular" style={{ fontSize: 10, width: 42, textAlign: 'right' }}>+{shift}</span>
      </div>
    </div>
  );
}

function GpuTuningC() {
  const [preset, setPreset] = useState<'quiet' | 'std' | 'oc'>('std');
  const [custom, setCustom] = useState(false);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 6 }}>
        {([['quiet', '省电', '-150'], ['std', '默认', '0'], ['oc', '超频', '+150']] as const).map(([id, lbl, val]) => (
          <button key={id} type="button" onClick={() => setPreset(id)} style={{ padding: '10px 6px', borderRadius: 10, border: preset === id ? '1px solid #5bed63' : '1px solid var(--studio-hairline)', background: preset === id ? 'rgba(91,237,99,0.16)' : 'var(--studio-card)', cursor: 'default', display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 2 }}>
            <strong style={{ fontSize: 11.5 }}>{lbl}</strong>
            <span className="tabular" style={{ fontSize: 10, color: preset === id ? '#5bed63' : 'var(--studio-muted)' }}>{val} MHz</span>
          </button>
        ))}
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 10.5 }}>
        <span style={{ color: 'var(--studio-muted)' }}>高级偏移微调</span>
        <button type="button" className="pick-btn" style={{ height: 22 }} onClick={() => setCustom((v) => !v)}>{custom ? '收起' : '展开'}</button>
      </div>
      {custom && <div style={{ fontSize: 10, color: 'var(--studio-accent)', textAlign: 'center' }}>核心 +120 MHz · 显存 +400 MHz（可单独重置）</div>}
    </div>
  );
}

/* ── 6. 风扇 · 温度响应曲线编辑器 ── */
function FanCurveA() {
  const [pts, setPts] = useState([18, 34, 52, 74, 96]);
  const temps = [35, 50, 65, 80, 95];
  const poly = pts.map((y, i) => `${20 + i * 44},${92 - y * 0.78}`).join(' ');
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
      <svg width="100%" height="98" viewBox="0 0 216 102">
        <line x1="16" y1="92" x2="202" y2="92" stroke="rgba(148,163,184,0.22)" />
        <polygon points={`20,92 ${poly} 196,92`} fill="rgba(var(--studio-accent-rgb), 0.16)" />
        <polyline points={poly} fill="none" stroke="var(--studio-accent)" strokeWidth="2.4" strokeLinecap="round" />
        {pts.map((y, i) => (
          <g key={i} onClick={() => setPts((arr) => arr.map((v, k) => (k === i ? Math.min(100, v + 8 > 100 ? 18 : v + 8) : v)))} style={{ cursor: 'default' }}>
            <circle cx={20 + i * 44} cy={92 - y * 0.78} r="6.5" fill="#fff" stroke="var(--studio-accent)" strokeWidth="2.2" />
            <text x={20 + i * 44} y="100" textAnchor="middle" fill="var(--studio-muted)" fontSize="8.5">{temps[i]}°</text>
          </g>
        ))}
      </svg>
      <div style={{ fontSize: 10, color: 'var(--studio-muted)', textAlign: 'center' }}>点击任意圆点可实时调节对应温度转速</div>
    </div>
  );
}

function FanCurveB() {
  const [pts, setPts] = useState([20, 38, 56, 78, 95]);
  const temps = [35, 50, 65, 80, 95];
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(5, 1fr)', gap: 6, alignItems: 'end', height: 96, padding: '6px 4px 0' }}>
        {pts.map((p, i) => (
          <div key={i} style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 4, height: '100%' }}>
            <span className="tabular" style={{ fontSize: 9.5, fontWeight: 600 }}>{p}%</span>
            <button
              type="button"
              onClick={() => setPts((arr) => arr.map((v, k) => (k === i ? (v >= 95 ? 20 : Math.min(100, v + 12)) : v)))}
              style={{ flex: 1, width: '100%', maxWidth: 26, borderRadius: 999, border: 'none', background: 'rgba(148,163,184,0.16)', padding: 0, display: 'flex', alignItems: 'flex-end', overflow: 'hidden', cursor: 'default' }}
            >
              <div style={{ width: '100%', height: `${p}%`, borderRadius: 999, background: p > 80 ? 'linear-gradient(180deg, #ff2438, #ff7a18)' : 'linear-gradient(180deg, var(--studio-accent), rgba(var(--studio-accent-rgb), 0.45))', transition: 'height 220ms ease' }} />
            </button>
            <span style={{ fontSize: 9, color: 'var(--studio-muted)' }}>{temps[i]}°</span>
          </div>
        ))}
      </div>
      <div style={{ fontSize: 10, color: 'var(--studio-muted)', textAlign: 'center' }}>点击竖柱调整各温阶目标占空比</div>
    </div>
  );
}

function FanCurveC() {
  const [preset, setPreset] = useState<'quiet' | 'bal' | 'agg'>('bal');
  const curves = {
    quiet: '20,86 64,78 108,68 152,52 196,26',
    bal: '20,82 64,68 108,52 152,32 196,16',
    agg: '20,70 64,50 108,34 152,18 196,10',
  };
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 4, padding: 3, borderRadius: 999, background: 'rgba(148,163,184,0.14)' }}>
        {([['quiet', '静音'], ['bal', '均衡'], ['agg', '激进']] as const).map(([k, lbl]) => (
          <button key={k} type="button" onClick={() => setPreset(k)} style={{ height: 24, borderRadius: 999, border: 'none', background: preset === k ? 'var(--studio-accent)' : 'transparent', color: preset === k ? '#fff' : 'var(--studio-muted)', fontSize: 10.5, fontWeight: 600, cursor: 'default' }}>{lbl}</button>
        ))}
      </div>
      <svg width="100%" height="68" viewBox="0 0 216 92">
        <polyline points={curves[preset]} fill="none" stroke="var(--studio-accent)" strokeWidth="2.8" strokeLinecap="round" style={{ transition: 'all 260ms ease' }} />
      </svg>
    </div>
  );
}

/* ── 7. 灯光 · 键盘灯效预览与调色区 ── */
const KB_COLORS = ['#38a8ff', '#ff7a18', '#ff2438', '#10b981', '#a855f7'];
function LightingA() {
  const [color, setColor] = useState(KB_COLORS[0]);
  const [bright, setBright] = useState(75);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ padding: '10px', borderRadius: 10, background: 'rgba(15,23,42,0.55)', border: `1px solid ${color}66`, boxShadow: `0 0 18px ${color}33`, display: 'grid', gridTemplateColumns: 'repeat(10, 1fr)', gap: 3, opacity: 0.35 + bright * 0.0065 }}>
        {Array.from({ length: 20 }, (_, i) => (
          <div key={i} style={{ height: 11, borderRadius: 3, background: color, opacity: 0.65 + (i % 4) * 0.09 }} />
        ))}
      </div>
      <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
        {KB_COLORS.map((c) => (
          <button key={c} type="button" onClick={() => setColor(c)} style={{ width: 18, height: 18, borderRadius: '50%', background: c, border: color === c ? '2px solid #fff' : '2px solid transparent', cursor: 'default' }} />
        ))}
        <input type="range" className="studio-slider" min={10} max={100} value={bright} onChange={(e) => setBright(Number(e.target.value))} style={{ flex: 1, background: `linear-gradient(90deg, ${color} ${bright}%, rgba(148,163,184,0.22) 0%)` }} />
      </div>
    </div>
  );
}

function LightingB() {
  const [fx, setFx] = useState<'static' | 'breath' | 'wave' | 'sync'>('wave');
  return (
    <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 7 }}>
      {([['static', '常亮', Sun], ['breath', '呼吸', Sparkles], ['wave', '流光', Lightbulb], ['sync', '随模式', Layers2]] as const).map(([id, lbl, Icon]) => (
        <button key={id} type="button" onClick={() => setFx(id)} style={{ padding: '12px 10px', borderRadius: 11, border: fx === id ? '1px solid var(--studio-accent)' : '1px solid var(--studio-hairline)', background: fx === id ? 'rgba(var(--studio-accent-rgb), 0.18)' : 'var(--studio-card)', display: 'flex', alignItems: 'center', gap: 8, cursor: 'default' }}>
          <MorphIcon icon={Icon} size={15} color={fx === id ? 'var(--studio-accent)' : 'var(--studio-muted)'} />
          <strong style={{ fontSize: 11.5 }}>{lbl}</strong>
        </button>
      ))}
    </div>
  );
}

function LightingC() {
  const [hue, setHue] = useState(210);
  const [zone, setZone] = useState<'kb' | 'lid'>('kb');
  const col = `hsl(${hue} 92% 60%)`;
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
        <div style={{ width: 46, height: 46, borderRadius: '50%', background: col, boxShadow: `0 0 22px ${col}88`, border: '2px solid rgba(255,255,255,0.6)', flexShrink: 0 }} />
        <div style={{ flex: 1, display: 'flex', flexDirection: 'column', gap: 6 }}>
          <div style={{ display: 'flex', gap: 4 }}>
            {([['kb', '键盘区'], ['lid', 'A 面灯']] as const).map(([k, lbl]) => (
              <button key={k} type="button" className={`pick-btn ${zone === k ? 'is-picked' : ''}`} style={{ height: 22 }} onClick={() => setZone(k)}>{lbl}</button>
            ))}
          </div>
          <input type="range" className="studio-slider" min={0} max={360} value={hue} onChange={(e) => setHue(Number(e.target.value))} style={{ background: 'linear-gradient(90deg, #ff2438, #ffaa2b, #10b981, #38a8ff, #a855f7, #ff2438)' }} />
        </div>
      </div>
    </div>
  );
}

/* ── 8. 自动 · 当前判定与调度策略 ── */
function AutoDecisionA() {
  const [strat, setStrat] = useState<'quiet' | 'bal' | 'resp'>('bal');
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <strong style={{ fontSize: 12.5 }}>当前判定：办公模式</strong>
        <span className="studio-badge-tag">AC · 24%</span>
      </div>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 5 }}>
        {([['quiet', '安静', Moon], ['bal', '均衡', Scale], ['resp', '响应', Rocket]] as const).map(([k, lbl, Icon]) => (
          <button key={k} type="button" onClick={() => setStrat(k)} style={{ padding: '9px 6px', borderRadius: 10, border: strat === k ? '1px solid var(--studio-accent)' : '1px solid var(--studio-hairline)', background: strat === k ? 'rgba(var(--studio-accent-rgb), 0.16)' : 'var(--studio-card)', display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 4, cursor: 'default' }}>
            <MorphIcon icon={Icon} size={15} color={strat === k ? 'var(--studio-accent)' : 'var(--studio-muted)'} />
            <span style={{ fontSize: 11, fontWeight: 600 }}>{lbl}</span>
          </button>
        ))}
      </div>
    </div>
  );
}

function AutoDecisionB() {
  const [strat, setStrat] = useState(1);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div style={{ padding: '8px 10px', borderRadius: 10, background: 'var(--studio-card)', display: 'flex', justifyContent: 'space-between', fontSize: 11 }}>
        <span>检测：交流电 + 轻负载</span>
        <strong style={{ color: 'var(--studio-accent)' }}>→ 建议办公</strong>
      </div>
      <div style={{ position: 'relative', display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', padding: 3, borderRadius: 999, background: 'rgba(148,163,184,0.14)' }}>
        <div style={{ position: 'absolute', top: 3, bottom: 3, left: 3, width: 'calc((100% - 6px) / 3)', borderRadius: 999, background: 'var(--studio-accent)', transform: `translate3d(${strat * 100}%, 0, 0)`, transition: 'transform 220ms cubic-bezier(0.22, 1, 0.36, 1)' }} />
        {['安静优先', '均衡调度', '响应优先'].map((lbl, i) => (
          <button key={lbl} type="button" onClick={() => setStrat(i)} style={{ position: 'relative', zIndex: 1, height: 26, border: 'none', background: 'transparent', color: strat === i ? '#fff' : 'var(--studio-muted)', fontSize: 10.5, fontWeight: 620, cursor: 'default' }}>{lbl}</button>
        ))}
      </div>
    </div>
  );
}

function AutoDecisionC() {
  const [autoOn, setAutoOn] = useState(true);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', padding: '10px 12px', borderRadius: 11, background: 'var(--studio-card)' }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
          <MorphIcon icon={Activity} size={16} color={autoOn ? '#34d399' : 'var(--studio-muted)'} />
          <div>
            <div style={{ fontSize: 12, fontWeight: 640 }}>{autoOn ? '自动调度已接管' : '手动模式保持中'}</div>
            <div style={{ fontSize: 9.5, color: 'var(--studio-muted)' }}>CPU 54°C · GPU 49°C · AC</div>
          </div>
        </div>
        <button type="button" onClick={() => setAutoOn((v) => !v)} style={{ width: 38, height: 20, borderRadius: 999, border: 'none', background: autoOn ? 'var(--studio-accent)' : 'rgba(148,163,184,0.28)', position: 'relative', cursor: 'default' }}>
          <span style={{ position: 'absolute', top: 2.5, left: autoOn ? 20 : 2.5, width: 15, height: 15, borderRadius: '50%', background: '#fff', transition: 'left 180ms ease' }} />
        </button>
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10, color: 'var(--studio-muted)', padding: '0 4px' }}>
        <span>● 供电满足</span><span>● 温度稳定</span><span>○ 无游戏进程</span>
      </div>
    </div>
  );
}

/* ── 9. 自动 · 触发条件与应用规则列表 ── */
function AutoRulesA() {
  const [on, setOn] = useState([true, true, false]);
  const rows = [
    { app: 'Cyberpunk2077.exe', mode: '狂飙', color: '#ff2438' },
    { app: 'Blender.exe', mode: '游戏', color: '#ff7a18' },
    { app: 'Word / 浏览器', mode: '办公', color: '#38a8ff' },
  ];
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
      {rows.map((r, i) => (
        <div key={r.app} style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', padding: '7px 10px', borderRadius: 9, background: 'var(--studio-card)', opacity: on[i] ? 1 : 0.55 }}>
          <div style={{ display: 'flex', flexDirection: 'column' }}>
            <strong style={{ fontSize: 11.5 }}>{r.app}</strong>
            <span style={{ fontSize: 9.5, color: r.color }}>→ {r.mode}</span>
          </div>
          <button type="button" onClick={() => setOn((a) => a.map((v, k) => (k === i ? !v : v)))} style={{ width: 32, height: 18, borderRadius: 999, border: 'none', background: on[i] ? 'var(--studio-accent)' : 'rgba(148,163,184,0.28)', position: 'relative', cursor: 'default' }}>
            <span style={{ position: 'absolute', top: 2, left: on[i] ? 16 : 2, width: 14, height: 14, borderRadius: '50%', background: '#fff', transition: 'left 160ms ease' }} />
          </button>
        </div>
      ))}
    </div>
  );
}

function AutoRulesB() {
  const [pick, setPick] = useState('ac');
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
      <div style={{ display: 'flex', gap: 6 }}>
        <button type="button" className={`pick-btn ${pick === 'ac' ? 'is-picked' : ''}`} onClick={() => setPick('ac')}>⚡ 插电规则</button>
        <button type="button" className={`pick-btn ${pick === 'dc' ? 'is-picked' : ''}`} onClick={() => setPick('dc')}>🍃 电池规则</button>
        <button type="button" className="pick-btn" style={{ marginLeft: 'auto', display: 'inline-flex', alignItems: 'center', gap: 3 }}>
          <MorphIcon icon={Plus} size={11} color="currentColor" /> 添加
        </button>
      </div>
      <div style={{ display: 'flex', flexDirection: 'column', gap: 5, fontSize: 11 }}>
        <div style={{ padding: '8px 10px', borderRadius: 9, background: 'var(--studio-card)', display: 'flex', justifyContent: 'space-between' }}>
          <span>CPU 负载 &gt; 65%（持续 5s）</span>
          <strong style={{ color: 'var(--studio-accent)' }}>{pick === 'ac' ? '切游戏' : '保持办公'}</strong>
        </div>
        <div style={{ padding: '8px 10px', borderRadius: 9, background: 'var(--studio-card)', display: 'flex', justifyContent: 'space-between' }}>
          <span>全屏 3D 应用启动</span>
          <strong style={{ color: '#ff3b5c' }}>{pick === 'ac' ? '切狂飙' : '切均衡'}</strong>
        </div>
      </div>
    </div>
  );
}

function AutoRulesC() {
  const [active, setActive] = useState<string[]>(['2077', 'blender']);
  const chips = [
    { id: '2077', lbl: '赛博朋克 2077 · 狂飙' },
    { id: 'blender', lbl: 'Blender · 游戏' },
    { id: 'pr', lbl: 'Premiere · 游戏' },
    { id: 'vs', lbl: 'VS Code · 办公' },
  ];
  return (
    <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
      {chips.map((c) => {
        const on = active.includes(c.id);
        return (
          <button key={c.id} type="button" onClick={() => setActive((arr) => (on ? arr.filter((x) => x !== c.id) : [...arr, c.id]))} style={{ padding: '6px 10px', borderRadius: 999, border: on ? '1px solid var(--studio-accent)' : '1px solid var(--studio-hairline)', background: on ? 'rgba(var(--studio-accent-rgb), 0.16)' : 'var(--studio-card)', color: on ? 'var(--studio-fg)' : 'var(--studio-muted)', fontSize: 10.5, fontWeight: 560, display: 'inline-flex', alignItems: 'center', gap: 5, cursor: 'default' }}>
            {on && <MorphIcon icon={Check} size={11} color="var(--studio-accent)" strokeWidth={2.5} />}
            <span>{c.lbl}</span>
          </button>
        );
      })}
    </div>
  );
}

/* ── 10. 快捷控制台 · 整体排布结构（368×496 比例缩放模拟） ── */
function QuickConsoleLayoutA() {
  const [mode, setMode] = useState(0);
  const modes = [
    { lbl: '办公', c: '#38a8ff' },
    { lbl: '游戏', c: '#ff7a18' },
    { lbl: '狂飙', c: '#ff2438' },
  ];
  return (
    <div style={{ maxWidth: 256, width: '100%', margin: '0 auto', padding: 12, borderRadius: 14, background: 'rgba(10,14,22,0.75)', border: '1px solid var(--studio-border)', display: 'flex', flexDirection: 'column', gap: 9 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 11 }}>
        <strong>XISURA 快捷控</strong>
        <span className="tabular" style={{ color: 'var(--studio-muted)' }}>AC · 99%</span>
      </div>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 4, padding: 3, borderRadius: 9, background: 'rgba(255,255,255,0.06)' }}>
        {modes.map((m, i) => (
          <button key={m.lbl} type="button" onClick={() => setMode(i)} style={{ height: 24, borderRadius: 6, border: 'none', background: mode === i ? m.c : 'transparent', color: mode === i ? '#fff' : 'var(--studio-muted)', fontSize: 10, fontWeight: 620, cursor: 'default' }}>{m.lbl}</button>
        ))}
      </div>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 5 }}>
        {[Wifi, Bluetooth, Keyboard, Snowflake, Lightbulb, Clock].map((Icon, i) => (
          <div key={i} style={{ height: 36, borderRadius: 8, background: i < 2 ? 'rgba(var(--studio-accent-rgb),0.22)' : 'rgba(255,255,255,0.06)', display: 'grid', placeItems: 'center' }}>
            <MorphIcon icon={Icon} size={14} color={i < 2 ? '#fff' : 'var(--studio-muted)'} />
          </div>
        ))}
      </div>
      <div style={{ paddingTop: 7, borderTop: '1px solid var(--studio-hairline)', fontSize: 10, display: 'flex', justifyContent: 'space-between', color: 'var(--studio-muted)' }}>
        <span>风扇：EC 自动</span>
        <span className="tabular">2940 RPM</span>
      </div>
    </div>
  );
}

function QuickConsoleLayoutB() {
  const [tiles, setTiles] = useState([true, true, false, true]);
  return (
    <div style={{ maxWidth: 256, width: '100%', margin: '0 auto', padding: 12, borderRadius: 14, background: 'rgba(10,14,22,0.75)', border: '1px solid var(--studio-border)', display: 'flex', flexDirection: 'column', gap: 9 }}>
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1px 1fr', padding: '6px 0', background: 'rgba(255,255,255,0.05)', borderRadius: 10, textAlign: 'center' }}>
        <div><div style={{ fontSize: 9, color: 'var(--studio-muted)' }}>CPU</div><strong className="tabular" style={{ fontSize: 14 }}>54°C</strong></div>
        <div style={{ width: 1, background: 'var(--studio-hairline)' }} />
        <div><div style={{ fontSize: 9, color: 'var(--studio-muted)' }}>GPU</div><strong className="tabular" style={{ fontSize: 14 }}>49°C</strong></div>
      </div>
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 5 }}>
        {(['Wi-Fi', '蓝牙', '键盘灯', '高刷 240'] as const).map((lbl, i) => (
          <button key={lbl} type="button" onClick={() => setTiles((a) => a.map((v, k) => (k === i ? !v : v)))} style={{ height: 34, borderRadius: 9, border: 'none', background: tiles[i] ? 'rgba(var(--studio-accent-rgb),0.28)' : 'rgba(255,255,255,0.06)', color: tiles[i] ? '#fff' : 'var(--studio-muted)', fontSize: 10.5, fontWeight: 600, cursor: 'default' }}>{lbl}</button>
        ))}
      </div>
      <div style={{ fontSize: 9.5, color: 'var(--studio-muted)', textAlign: 'center' }}>单列极简紧凑 · 无框扁平化层次</div>
    </div>
  );
}

function QuickConsoleLayoutC() {
  const [sub, setSub] = useState<'main' | 'fan'>('main');
  return (
    <div style={{ maxWidth: 256, width: '100%', margin: '0 auto', padding: 12, borderRadius: 14, background: 'rgba(10,14,22,0.75)', border: '1px solid var(--studio-border)', display: 'flex', flexDirection: 'column', gap: 9 }}>
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 4, padding: 3, borderRadius: 999, background: 'rgba(255,255,255,0.06)' }}>
        <button type="button" onClick={() => setSub('main')} style={{ height: 22, borderRadius: 999, border: 'none', background: sub === 'main' ? 'var(--studio-accent)' : 'transparent', color: sub === 'main' ? '#fff' : 'var(--studio-muted)', fontSize: 10, fontWeight: 600, cursor: 'default' }}>快捷控制</button>
        <button type="button" onClick={() => setSub('fan')} style={{ height: 22, borderRadius: 999, border: 'none', background: sub === 'fan' ? 'var(--studio-accent)' : 'transparent', color: sub === 'fan' ? '#fff' : 'var(--studio-muted)', fontSize: 10, fontWeight: 600, cursor: 'default' }}>散热与风扇</button>
      </div>
      {sub === 'main' ? (
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 5 }}>
          {['Wi-Fi', '蓝牙', 'Fn锁', 'Win锁', '触控', 'A面灯'].map((t, i) => (
            <div key={t} style={{ height: 38, borderRadius: 8, background: i % 2 === 0 ? 'rgba(var(--studio-accent-rgb),0.2)' : 'rgba(255,255,255,0.06)', display: 'grid', placeItems: 'center', fontSize: 9.5 }}>{t}</div>
          ))}
        </div>
      ) : (
        <div style={{ height: 81, display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 6, padding: '0 4px' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10 }}><span>强冷 / 自动 / 固定 / 曲线</span><strong className="tabular">2940</strong></div>
          <div style={{ height: 8, borderRadius: 999, background: 'rgba(148,163,184,0.2)', overflow: 'hidden' }}>
            <div style={{ width: '58%', height: '100%', background: 'var(--studio-accent)', borderRadius: 999 }} />
          </div>
        </div>
      )}
    </div>
  );
}

/* ── 11. 快捷控制台 · 内联风扇控制区 ── */
function QuickFanA() {
  const [tab, setTab] = useState<'auto' | 'fixed' | 'curve' | 'max'>('auto');
  const [rpm, setRpm] = useState(3200);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 4, padding: 3, borderRadius: 999, background: 'rgba(148,163,184,0.14)' }}>
        {([['auto', '自动'], ['fixed', '固定'], ['curve', '曲线'], ['max', '强冷']] as const).map(([k, lbl]) => (
          <button key={k} type="button" onClick={() => setTab(k)} style={{ height: 24, borderRadius: 999, border: 'none', background: tab === k ? (k === 'max' ? '#e11d48' : 'var(--studio-accent)') : 'transparent', color: tab === k ? '#fff' : 'var(--studio-muted)', fontSize: 10.5, fontWeight: 600, cursor: 'default' }}>{lbl}</button>
        ))}
      </div>
      <div style={{ minHeight: 36, display: 'flex', alignItems: 'center', justifyContent: 'center', padding: '0 4px' }}>
        {tab === 'fixed' ? (
          <input type="range" className="studio-slider" min={1800} max={5800} step={100} value={rpm} onChange={(e) => setRpm(Number(e.target.value))} style={{ background: `linear-gradient(90deg, var(--studio-accent) ${((rpm - 1800) / 4000) * 100}%, rgba(148,163,184,0.22) 0%)` }} />
        ) : (
          <span style={{ fontSize: 11, color: 'var(--studio-muted)' }}>
            {tab === 'auto' ? 'EC 自动调度（静音均衡）' : tab === 'curve' ? '静音 / 均衡 / 激进 温度曲线' : '双扇拉满至最高转速'}
          </span>
        )}
      </div>
    </div>
  );
}

function QuickFanB() {
  const [val, setVal] = useState(55);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 11 }}>
        <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}><MorphIcon icon={Fan} size={13.5} color="var(--studio-accent)" /> 目标风量</span>
        <strong className="tabular">{val === 100 ? '最高转速' : `${Math.round(1800 + val * 40)} RPM`}</strong>
      </div>
      <div style={{ position: 'relative', height: 28, borderRadius: 999, background: 'rgba(148,163,184,0.16)', overflow: 'hidden' }}>
        <div style={{ position: 'absolute', inset: '0 auto 0 0', width: `${val}%`, borderRadius: 999, background: val >= 95 ? 'linear-gradient(90deg, #ff7a18, #ff2438)' : 'linear-gradient(90deg, rgba(var(--studio-accent-rgb), 0.55), var(--studio-accent))', transition: 'width 100ms linear' }} />
        <input type="range" min={0} max={100} step={5} value={val} onChange={(e) => setVal(Number(e.target.value))} style={{ position: 'absolute', inset: 0, width: '100%', height: '100%', opacity: 0, cursor: 'default' }} />
      </div>
      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 9.5, color: 'var(--studio-muted)' }}>
        <span>静音</span><span>均衡</span><span>全速强冷</span>
      </div>
    </div>
  );
}

function QuickFanC() {
  const [curve, setCurve] = useState<'quiet' | 'bal' | 'agg'>('bal');
  const [maxOn, setMaxOn] = useState(false);
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
      <div style={{ display: 'flex', gap: 6, alignItems: 'center' }}>
        <button type="button" onClick={() => setMaxOn((v) => !v)} style={{ height: 30, padding: '0 12px', borderRadius: 999, border: maxOn ? '1px solid #ff2438' : '1px solid var(--studio-hairline)', background: maxOn ? 'rgba(255,36,56,0.22)' : 'var(--studio-card)', color: maxOn ? '#fff' : 'var(--studio-fg)', fontSize: 11, fontWeight: 620, display: 'inline-flex', alignItems: 'center', gap: 5, cursor: 'default' }}>
          <MorphIcon icon={Snowflake} size={13} color={maxOn ? '#ff5a5f' : 'currentColor'} /> 强冷
        </button>
        <div style={{ flex: 1, display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 3, padding: 2, borderRadius: 999, background: 'rgba(148,163,184,0.14)' }}>
          {([['quiet', '静'], ['bal', '均'], ['agg', '激']] as const).map(([k, lbl]) => (
            <button key={k} type="button" onClick={() => { setMaxOn(false); setCurve(k); }} style={{ height: 26, borderRadius: 999, border: 'none', background: !maxOn && curve === k ? 'var(--studio-accent)' : 'transparent', color: !maxOn && curve === k ? '#fff' : 'var(--studio-muted)', fontSize: 10.5, fontWeight: 600, cursor: 'default' }}>{lbl}</button>
          ))}
        </div>
      </div>
      <div style={{ fontSize: 10, color: 'var(--studio-muted)', textAlign: 'center' }}>一键强冷与三档曲线并排，零多余层级</div>
    </div>
  );
}

/* ── 12. 全局 · 模式与预设选择弹窗 ── */
const PRESET_MODES = [
  { id: 'office', lbl: '办公', c: '#38a8ff', icon: LaptopMinimalCheck, slots: ['静音办公', '均衡商务', '长效续航'] },
  { id: 'gaming', lbl: '游戏', c: '#ff7a18', icon: Gamepad2, slots: ['低噪电竞', '高帧均衡', '满血输出'] },
  { id: 'turbo', lbl: '狂飙', c: '#ff2438', icon: Zap, slots: ['静音狂飙', '默认狂飙', '极限狂飙'] },
] as const;

function PresetPickerA() {
  const [mIdx, setMIdx] = useState(2);
  const [sIdx, setSIdx] = useState(1);
  const cur = PRESET_MODES[mIdx];
  return (
    <div style={{ display: 'grid', gridTemplateColumns: '86px 1fr', gap: 10 }}>
      <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
        {PRESET_MODES.map((m, i) => (
          <button key={m.id} type="button" onClick={() => { setMIdx(i); setSIdx(1); }} style={{ height: 30, borderRadius: 8, border: mIdx === i ? `1px solid ${m.c}` : '1px solid transparent', background: mIdx === i ? `${m.c}24` : 'var(--studio-card)', color: mIdx === i ? '#fff' : 'var(--studio-muted)', fontSize: 11, fontWeight: 600, display: 'inline-flex', alignItems: 'center', justifyContent: 'center', gap: 5, cursor: 'default' }}>
            <MorphIcon icon={m.icon} size={12.5} color={mIdx === i ? m.c : 'currentColor'} />
            {m.lbl}
          </button>
        ))}
      </div>
      <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
        {cur.slots.map((s, i) => (
          <button key={s} type="button" onClick={() => setSIdx(i)} style={{ height: 30, padding: '0 10px', borderRadius: 8, border: sIdx === i ? `1px solid ${cur.c}` : '1px solid var(--studio-hairline)', background: sIdx === i ? `${cur.c}1c` : 'var(--studio-card)', display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 11, cursor: 'default' }}>
            <span>{s}</span>
            {sIdx === i && <span style={{ fontSize: 9.5, color: cur.c, fontWeight: 650 }}>当前使用</span>}
          </button>
        ))}
      </div>
    </div>
  );
}

function PresetPickerB() {
  const [mIdx, setMIdx] = useState(1);
  const [sIdx, setSIdx] = useState(1);
  const cur = PRESET_MODES[mIdx];
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
      <div style={{ display: 'flex', gap: 12, borderBottom: '1px solid var(--studio-hairline)', paddingBottom: 5 }}>
        {PRESET_MODES.map((m, i) => (
          <button key={m.id} type="button" onClick={() => { setMIdx(i); setSIdx(1); }} style={{ border: 'none', borderBottom: mIdx === i ? `2px solid ${m.c}` : '2px solid transparent', background: 'transparent', padding: '0 4px 4px', color: mIdx === i ? '#fff' : 'var(--studio-muted)', fontSize: 11.5, fontWeight: 620, cursor: 'default' }}>{m.lbl}</button>
        ))}
      </div>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 6 }}>
        {cur.slots.map((s, i) => (
          <button key={s} type="button" onClick={() => setSIdx(i)} style={{ padding: '12px 6px', borderRadius: 10, border: sIdx === i ? `1px solid ${cur.c}` : '1px solid var(--studio-hairline)', background: sIdx === i ? `${cur.c}20` : 'var(--studio-card)', fontSize: 10.5, fontWeight: 600, cursor: 'default' }}>{s}</button>
        ))}
      </div>
    </div>
  );
}

function PresetPickerC() {
  const [sel, setSel] = useState('turbo-1');
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
      {PRESET_MODES.map((m) => (
        <div key={m.id} style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
          <span style={{ width: 32, fontSize: 10.5, fontWeight: 620, color: m.c }}>{m.lbl}</span>
          <div style={{ flex: 1, display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 4 }}>
            {m.slots.map((s, i) => {
              const id = `${m.id}-${i}`;
              const on = sel === id;
              return (
                <button key={id} type="button" onClick={() => setSel(id)} style={{ height: 26, borderRadius: 999, border: on ? `1px solid ${m.c}` : '1px solid var(--studio-hairline)', background: on ? m.c : 'var(--studio-card)', color: on ? '#fff' : 'var(--studio-muted)', fontSize: 9.5, fontWeight: 600, cursor: 'default', whiteSpace: 'nowrap' }}>{s.slice(0, 2)}</button>
              );
            })}
          </div>
        </div>
      ))}
    </div>
  );
}

/* ── Extra current baselines for unified Before/After overview ── */
function CurrentSimpleLabel({ title, lines }: { title: string; lines: string[] }) {
  return (
    <div style={{ padding: '10px 12px', borderRadius: 11, background: 'var(--studio-card)', border: '1px dashed var(--studio-border)', display: 'flex', flexDirection: 'column', gap: 5 }}>
      <strong style={{ fontSize: 11.5, color: 'var(--studio-fg)' }}>{title}</strong>
      {lines.map((l) => (
        <span key={l} style={{ fontSize: 10.5, color: 'var(--studio-muted)' }}>{l}</span>
      ))}
    </div>
  );
}

export const GLOBAL_REPLACED_HIGHLIGHTS: Array<{
  id: string;
  page: string;
  title: string;
  status: string;
  renderBefore: () => ReactNode;
  renderAfter: () => ReactNode;
}> = [
  {
    id: 'perf-sliders',
    page: '全局',
    title: '所有拖动条统一样式（图二液态胶囊）',
    status: '已应用',
    renderBefore: () => (
      <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11 }}><span>核心偏移</span><strong>+80 MHz</strong></div>
        <div style={{ height: 5, borderRadius: 99, background: 'rgba(148,163,184,0.2)', position: 'relative' }}>
          <div style={{ width: '54%', height: '100%', borderRadius: 99, background: 'var(--studio-accent)' }} />
          <span style={{ position: 'absolute', left: '54%', top: -5, width: 14, height: 14, borderRadius: '50%', background: '#fff', border: '2px solid var(--studio-accent)', transform: 'translateX(-50%)' }} />
        </div>
      </div>
    ),
    renderAfter: () => (
      <div style={{ position: 'relative', height: 36, borderRadius: 999, background: 'rgba(148,163,184,0.16)', border: '1px solid rgba(255,255,255,0.08)', overflow: 'hidden' }}>
        <div style={{ position: 'absolute', inset: '0 auto 0 0', width: '54%', background: 'linear-gradient(90deg, rgba(91,237,99,0.52), #5bed63)' }} />
        <div style={{ position: 'relative', zIndex: 1, height: '100%', padding: '0 14px', display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 12.5, fontWeight: 620, color: '#fff' }}>
          <span>核心偏移</span>
          <span className="tabular">+80 MHz</span>
        </div>
      </div>
    ),
  },
  {
    id: 'settings-layout',
    page: '设置',
    title: '显示与电源联动（定宽分段开关）',
    status: '已应用 · 方案 A',
    renderBefore: () => (
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 11.5 }}>
        <span>屏幕刷新率</span>
        <div style={{ width: 150, height: 30, borderRadius: 8, border: '1px solid var(--studio-border)', background: 'var(--studio-card)', padding: '0 10px', display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
          <span>240 Hz</span><span style={{ opacity: 0.6 }}>▾</span>
        </div>
      </div>
    ),
    renderAfter: () => (
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 11.5 }}>
        <span>屏幕刷新率</span>
        <div style={{ width: 168, display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 3, padding: 3, borderRadius: 999, background: 'rgba(148,163,184,0.16)' }}>
          {['60', '165', '240Hz'].map((v, i) => (
            <span key={v} style={{ height: 24, borderRadius: 999, background: i === 2 ? 'var(--studio-accent)' : 'transparent', color: i === 2 ? '#fff' : 'var(--studio-muted)', fontSize: 10.5, fontWeight: 620, display: 'grid', placeItems: 'center' }}>{v}</span>
          ))}
        </div>
      </div>
    ),
  },
];

export const _STUDIO_UNUSED_REF = [BatteryCharging, Cpu, Flame, Gauge, Thermometer];

export const PANEL_DEMO_GROUPS: PanelDemoGroup[] = [
  {
    id: 'home-sys-cards',
    page: '首页',
    title: '内存 / 存储 / 风扇底部三联卡',
    summary: '对比液态进度条、圆环仪表卡与无框单排数值带三种表现方式。',
    layout: 'grid3',
    renderCurrent: () => <CurrentSimpleLabel title="当前：首页底部三张独立玻璃卡" lines={['内存 · 存储 · 风扇各自独立边框与标题', '已标记：不修改此板块']} />,
    variants: [
      { id: 'A', name: '液态水平进度行', desc: '紧致横排条形进度 + 等宽右侧读数', render: () => <HomeSysCardsA /> },
      { id: 'B', name: '三联圆环仪表卡', desc: '百分比环形扫盘，直观对比三项余量', render: () => <HomeSysCardsB /> },
      { id: 'C', name: '极简无框指标带', desc: '细线分隔一体化呈现，零卡片嵌套', render: () => <HomeSysCardsC /> },
    ],
  },
  {
    id: 'perf-boundary',
    page: '性能',
    title: 'CPU 运行边界可视化',
    summary: '拖动模拟负载滑轨，对比涡轮双弧功率计、液态竖柱舱与 2D 功耗-温度相图。',
    layout: 'grid3',
    renderCurrent: () => <CurrentSimpleLabel title="当前：四象限 CpuBoundaryGauge" lines={['居中边界圆盘 + 底部 60 秒趋势条', '已标记：不修改此板块']} />,
    variants: [
      { id: 'A', name: '涡轮双弧功率计', desc: '外刻度功耗弧 + 内热力弧 + 降频状态徽标', render: () => <BoundaryWrapperR2 mode="A" /> },
      { id: 'B', name: '液态三联竖柱舱', desc: 'SPL / SPPT / 温度墙液位实时起伏', render: () => <BoundaryWrapperR2 mode="B" /> },
      { id: 'C', name: '2D 功耗-温度相图', desc: '真实工作点坐标系 + 温墙警示区', render: () => <BoundaryWrapperR2 mode="C" /> },
    ],
  },
  {
    id: 'perf-advanced',
    page: '性能',
    title: '高级 CPU 调校 / 逐核曲线',
    summary: '第 3 轮已选定并应用：方案 B（CCD 分组液态滑轨）。',
    layout: 'grid3',
    renderCurrent: () => <CurrentSimpleLabel title="更换前：传统加减步进框" lines={['逐核 / 全核仅用 ± 数值步进框调节', '无 CCD 快速分组切换']} />,
    variants: [
      { id: 'A', name: '8 核紧凑微调矩阵', desc: '逐核独立 +/- 步进，硬核玩家直控', render: () => <PerfAdvancedA /> },
      { id: 'B', name: 'CCD 分组液态滑轨', desc: '全核 / CCD0 / CCD1 快速批量偏移', render: () => <PerfAdvancedB /> },
      { id: 'C', name: '预设三档 + 折叠详情', desc: '默认简洁，按需展开逐核数据', render: () => <PerfAdvancedC /> },
    ],
  },
  {
    id: 'gpu-overview',
    page: '显卡',
    title: 'GPU 概览与核心参数卡',
    summary: '第 4 轮已选定并应用：方案 C（液态全景遥测带）。全部 12 个板块已定案！',
    layout: 'grid3',
    renderCurrent: () => <GpuOverviewCurrent />,
    variants: [
      { id: 'A', name: '双环遥测仪表台', desc: '外环利用率 + 内环温度，右侧液态胶囊功耗/显存', render: () => <GpuOverviewR4A /> },
      { id: 'B', name: '芯片状态矩阵卡', desc: '顶部 P0 状态头 + 2×2 精致四宫格指标卡', render: () => <GpuOverviewR4B /> },
      { id: 'C', name: '液态全景遥测带', desc: '大号负载锚点 + 三轨图二风液态胶囊条', render: () => <GpuOverviewR4C /> },
    ],
  },
  {
    id: 'gpu-tuning',
    page: '显卡',
    title: '频率调节与 V/F 曲线',
    summary: '第 3 轮已选定并应用：方案 A（已统一为图二液态胶囊滑轨）。',
    layout: 'grid3',
    renderCurrent: () => <CurrentSimpleLabel title="更换前：细线圆点滑轨 + 右侧步进器" lines={['名称在轨道上方，滑块与刻度分散', '视觉层级较碎']} />,
    variants: [
      { id: 'A', name: '液态双胶囊偏移轨', desc: '核心与显存偏移一体化拖拽', render: () => <GpuTuningA /> },
      { id: 'B', name: '实时 V/F 曲线联动', desc: '对照虚线基准实时显示曲线抬升', render: () => <GpuTuningB /> },
      { id: 'C', name: '省电 / 默认 / 超频预设', desc: '一键切换档位，按需展开高级微调', render: () => <GpuTuningC /> },
    ],
  },
  {
    id: 'fan-curve',
    page: '风扇',
    title: '温度响应曲线编辑器',
    summary: '对比经典可点选折线图、五温阶液态竖柱 equalizer 与极简三档预设曲线。',
    layout: 'grid3',
    renderCurrent: () => <CurrentSimpleLabel title="当前：独立/共用双曲线折线编辑器" lines={['5 节点可拖动，虚线推荐参考', '已标记：不修改此板块']} />,
    variants: [
      { id: 'A', name: '交互节点折线图', desc: '点击任意节点实时微调对应温阶转速', render: () => <FanCurveA /> },
      { id: 'B', name: '五温阶液态竖柱组', desc: '点击柱体升降，视觉层级直观清晰', render: () => <FanCurveB /> },
      { id: 'C', name: '三档极简预设曲线', desc: '静音 / 均衡 / 激进平滑过渡预览', render: () => <FanCurveC /> },
    ],
  },
  {
    id: 'lighting-studio',
    page: '灯光',
    title: '键盘灯效预览与调色区',
    summary: '对比实景键盘矩阵预览、四格灯效卡片与色相环 + 分区开关。',
    layout: 'grid3',
    renderCurrent: () => <CurrentSimpleLabel title="当前：色盘 + 常亮/渐变 + 亮度速度" lines={['本次已将亮度/变色速度滑轨升级为液态胶囊', '整体排版保持不变']} />,
    variants: [
      { id: 'A', name: '实时键帽矩阵预览', desc: '选色与亮度滑轨实时反馈键盘发光', render: () => <LightingA /> },
      { id: 'B', name: '四格灯效场景坞', desc: '常亮 / 呼吸 / 流光 / 随模式直观切换', render: () => <LightingB /> },
      { id: 'C', name: '色相光球 + 分区切换', desc: '键盘区与 A 面背板灯一键切换调色', render: () => <LightingC /> },
    ],
  },
  {
    id: 'auto-decision',
    page: '自动',
    title: '当前判定与调度策略',
    summary: '对比三枚策略方卡、液态滑动三段条与极简状态开关条。',
    layout: 'grid3',
    renderCurrent: () => <CurrentSimpleLabel title="当前：8 列判定条 + 3 张策略单选卡" lines={['已标记：不修改此板块']} />,
    variants: [
      { id: 'A', name: '判定摘要 + 策略三卡', desc: '图标与状态清晰分层', render: () => <AutoDecisionA /> },
      { id: 'B', name: '建议条 + 液态滑段', desc: '流畅弹簧滑块切换调度倾向', render: () => <AutoDecisionB /> },
      { id: 'C', name: '接管开关 + 三灯自检', desc: '直白展示供电/温度/进程条件状态', render: () => <AutoDecisionC /> },
    ],
  },
  {
    id: 'auto-rules',
    page: '自动',
    title: '触发条件与应用规则列表',
    summary: '第 3 轮已选定并应用：方案 A（精简应用开关清单）。',
    layout: 'grid3',
    renderCurrent: () => <CurrentSimpleLabel title="更换前：底线分隔勾选列表" lines={['复选框 + 单行文字，无卡片分组', '启用/禁用视觉区分较弱']} />,
    variants: [
      { id: 'A', name: '精简应用开关清单', desc: '每条规则一行，独立启停清晰克制', render: () => <AutoRulesA /> },
      { id: 'B', name: '插电 / 电池双标签页', desc: '按供电场景归类规则并快捷新增', render: () => <AutoRulesB /> },
      { id: 'C', name: '勾选式应用规则胶囊', desc: '极简省空间，适合大量游戏/工具列表', render: () => <AutoRulesC /> },
    ],
  },
  {
    id: 'quick-console-layout',
    page: '快捷控制台',
    title: '快捷控制台整体排布结构',
    summary: '按 368×496 真实紧凑比例模拟三种无边框层次结构。',
    layout: 'grid3',
    renderCurrent: () => <CurrentSimpleLabel title="当前：368×496 无框紧凑单屏" lines={['遥测带 + 3×2 快捷磁贴 + 内联风扇区', '已标记：不修改此板块']} />,
    variants: [
      { id: 'A', name: '顶栏模式 + 3×2 磁贴 + 底扇', desc: '延续当前高效率紧凑单屏布局', render: () => <QuickConsoleLayoutA /> },
      { id: 'B', name: '遥测条 + 2×2 大磁贴', desc: '点击面积更大，信息更稀疏大气', render: () => <QuickConsoleLayoutB /> },
      { id: 'C', name: '双页签（快捷 / 散热）', desc: '主控与风扇彻底分页，视觉最简洁', render: () => <QuickConsoleLayoutC /> },
    ],
  },
  {
    id: 'quick-console-fan',
    page: '快捷控制台',
    title: '内联风扇控制区',
    summary: '对比四档文字切换、单条全宽液态风量轨与强冷 + 三档曲线并排。',
    layout: 'grid3',
    renderCurrent: () => <CurrentSimpleLabel title="当前：自动 / 固定 / 曲线 / 强冷四档" lines={['本次已将滑轨升级为液态胶囊，整体保持不变']} />,
    variants: [
      { id: 'A', name: '四档液态切换条', desc: '自动 / 固定 / 曲线 / 强冷平滑切换', render: () => <QuickFanA /> },
      { id: 'B', name: '全宽风量液态胶囊轨', desc: '单手拖动直接从静音过渡到全速强冷', render: () => <QuickFanB /> },
      { id: 'C', name: '独立强冷 + 三曲线胶囊', desc: '高频操作零二级菜单直达', render: () => <QuickFanC /> },
    ],
  },
  {
    id: 'preset-picker',
    page: '全局',
    title: '模式与预设选择弹窗',
    summary: '第 3 轮已选定：方案 A（左模式右预设双栏，已与控制台保持一致）。',
    layout: 'grid3',
    renderCurrent: () => <CurrentSimpleLabel title="当前：左模式右预设双栏弹窗" lines={['600px 宽双栏，沿用 C++ 终版排布', '已选定方案 A']} />,
    variants: [
      { id: 'A', name: '左模式右预设双栏', desc: '延续 C++ 终版结构，切换路径最短', render: () => <PresetPickerA /> },
      { id: 'B', name: '顶部页签 + 三卡片', desc: '横向舒展感更强，卡片对比直观', render: () => <PresetPickerB /> },
      { id: 'C', name: '全模式一屏矩阵胶囊', desc: '免切换标签即可直点任意预设槽位', render: () => <PresetPickerC /> },
    ],
  },
];
