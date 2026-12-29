import { useState } from 'react';
import { MODE_META, type ControlModeId, type TurboBranchTier } from '../types/contracts';

interface HomeHeroProps {
  activeMode: ControlModeId;
  turboTier: TurboBranchTier;
  strongCooling: boolean;
  automationEnabled: boolean;
  automationReason: string;
  cpuName?: string | null;
  gpuName?: string | null;
  initialView?: 'logo' | 'radar';
  onToggleAutomation: () => void;
}

const CORE_ASSETS: Record<ControlModeId, string> = {
  office: './Brand/HeroLogoCoreOffice.png',
  gaming: './Brand/HeroLogoCoreGaming.png',
  turbo: './Brand/HeroLogoCoreTurbo.png',
  custom1: './Brand/HeroLogoCoreCustomProfile1.png',
  custom2: './Brand/HeroLogoCoreCustomProfile2.png',
  custom3: './Brand/HeroLogoCoreCustomProfile3.png',
};

const RADAR_AXES = ['CPU', 'GPU', '散热', '响应', '静音'] as const;

function getRadarScores(mode: ControlModeId, tier: TurboBranchTier, strongCooling: boolean): number[] {
  const base: Record<ControlModeId, number[]> = {
    office: [58, 42, 68, 76, 94],
    gaming: [84, 86, 80, 88, 62],
    turbo: tier === 'quiet' ? [90, 90, 84, 92, 54] : [98, 97, 94, 96, 36],
    custom1: [66, 56, 74, 80, 88],
    custom2: [86, 84, 82, 88, 64],
    custom3: [95, 94, 90, 94, 46],
  };
  const s = [...base[mode]];
  if (strongCooling) {
    s[2] = Math.min(100, s[2] + 14);
    s[4] = Math.max(18, s[4] - 24);
  }
  return s;
}

export function HomeHero({
  activeMode,
  turboTier,
  strongCooling,
  automationEnabled,
  automationReason,
  cpuName,
  gpuName,
  initialView = 'logo',
  onToggleAutomation,
}: HomeHeroProps) {
  const [view, setView] = useState<'logo' | 'radar'>(initialView);
  const meta = MODE_META[activeMode];
  const scores = getRadarScores(activeMode, turboTier, strongCooling);

  // Pentagon radar geometry
  const cx = 130;
  const cy = 104;
  const maxR = 72;
  const angleOf = (i: number) => (-Math.PI / 2) + (i * 2 * Math.PI) / 5;
  const ptOf = (i: number, r: number) => ({
    x: cx + Math.cos(angleOf(i)) * r,
    y: cy + Math.sin(angleOf(i)) * r,
  });
  const ringPath = (frac: number) =>
    RADAR_AXES.map((_, i) => {
      const p = ptOf(i, maxR * frac);
      return `${i === 0 ? 'M' : 'L'}${p.x.toFixed(1)},${p.y.toFixed(1)}`;
    }).join(' ') + ' Z';
  const dataPath =
    scores
      .map((v, i) => {
        const p = ptOf(i, maxR * (v / 100));
        return `${i === 0 ? 'M' : 'L'}${p.x.toFixed(1)},${p.y.toFixed(1)}`;
      })
      .join(' ') + ' Z';

  return (
    <div className="glass-card hero-showcase accent-rim">
      <div className="hero-aura" />

      {/* Top segmented switch: Logo | 性能雷达 */}
      <div className="seg-group" role="tablist" aria-label="主视觉切换" style={{ position: 'relative', zIndex: 2 }}>
        <button
          type="button"
          role="tab"
          aria-selected={view === 'logo'}
          className={`seg-btn ${view === 'logo' ? 'active' : ''}`}
          onClick={() => setView('logo')}
        >
          品牌徽标
        </button>
        <button
          type="button"
          role="tab"
          aria-selected={view === 'radar'}
          className={`seg-btn ${view === 'radar' ? 'active' : ''}`}
          onClick={() => setView('radar')}
        >
          性能雷达
        </button>
      </div>

      {/* Stage: Authentic Layered Emblem vs Interactive 5-Axis Radar */}
      <div className="hero-stage" style={{ position: 'relative', zIndex: 2 }}>
        {view === 'logo' ? (
          <div className="hero-emblem-stack" aria-label={`XISURA ${meta.label} 徽标`}>
            {(Object.keys(CORE_ASSETS) as ControlModeId[]).map((mode) => (
              <img
                key={mode}
                src={CORE_ASSETS[mode]}
                alt=""
                draggable={false}
                className={`hero-emblem-img hero-emblem-core ${activeMode === mode ? 'active' : ''}`}
              />
            ))}
            <img
              src="./Brand/HeroLogoNeutralShell.png"
              alt="XISURA"
              draggable={false}
              className="hero-emblem-img"
              style={{ opacity: 0.94 }}
            />
          </div>
        ) : (
          <svg viewBox="0 0 260 206" style={{ width: '100%', maxWidth: 268, height: 204, overflow: 'visible' }} aria-label="五维性能雷达图">
            {[0.33, 0.66, 1].map((frac) => (
              <path key={frac} d={ringPath(frac)} fill="none" stroke="rgba(255,255,255,0.12)" strokeWidth="1" />
            ))}
            {RADAR_AXES.map((_, i) => {
              const p = ptOf(i, maxR);
              return <line key={i} x1={cx} y1={cy} x2={p.x} y2={p.y} stroke="rgba(255,255,255,0.10)" strokeWidth="1" />;
            })}
            <path
              d={dataPath}
              fill={`rgba(${meta.rgb}, 0.28)`}
              stroke={meta.accent}
              strokeWidth="2.4"
              strokeLinejoin="round"
              style={{ filter: `drop-shadow(0 0 12px rgba(${meta.rgb}, 0.52))`, transition: 'all 0.35s cubic-bezier(0.22,1,0.36,1)' }}
            />
            {scores.map((v, i) => {
              const p = ptOf(i, maxR * (v / 100));
              const lp = ptOf(i, maxR + 22);
              return (
                <g key={RADAR_AXES[i]}>
                  <circle cx={p.x} cy={p.y} r="3.6" fill="#fff" stroke={meta.accent} strokeWidth="2" />
                  <text x={lp.x} y={lp.y - 3} textAnchor="middle" fill="rgba(255,255,255,0.88)" fontSize="11" fontWeight="600">
                    {RADAR_AXES[i]}
                  </text>
                  <text x={lp.x} y={lp.y + 10} textAnchor="middle" fill={meta.accent} fontSize="10.5" fontWeight="700" className="tabular">
                    {v}
                  </text>
                </g>
              );
            })}
          </svg>
        )}
      </div>

      {/* Wordmark & Hardware Pills */}
      <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 8, position: 'relative', zIndex: 2 }}>
        <img src="./Brand/XisuraWordmark.svg" alt="XISURA" className="hero-wordmark" />
        <div className="hero-hw-pills">
          <span className="badge">{cpuName || 'AMD Ryzen 7 7745HX'}</span>
          <span className="badge">{(gpuName || 'NVIDIA RTX 4070').replace('NVIDIA GeForce ', '')}</span>
        </div>
      </div>

      {/* Prominent Adaptive Mode Aurora Card CTA */}
      <button
        type="button"
        className={`adaptive-cta ${automationEnabled ? 'active' : ''}`}
        onClick={onToggleAutomation}
        style={{ position: 'relative', zIndex: 2 }}
      >
        <div style={{ textAlign: 'left', display: 'flex', flexDirection: 'column', gap: 2 }}>
          <span style={{ fontSize: 13.5, fontWeight: 680, color: '#fff', display: 'inline-flex', alignItems: 'center', gap: 7 }}>
            <span
              style={{
                width: 8,
                height: 8,
                borderRadius: '50%',
                background: automationEnabled ? '#34d399' : 'rgba(255,255,255,0.35)',
                boxShadow: automationEnabled ? '0 0 10px rgba(52,211,153,0.85)' : 'none',
              }}
            />
            自适应模式 · {automationEnabled ? '已开启' : '已暂停'}
          </span>
          <span style={{ fontSize: 11, color: 'var(--text-secondary)' }}>{automationReason}</span>
        </div>
        <span className={`badge ${automationEnabled ? 'ok' : ''}`}>
          {automationEnabled ? '智能接管中' : '点击启用'}
        </span>
      </button>
    </div>
  );
}
