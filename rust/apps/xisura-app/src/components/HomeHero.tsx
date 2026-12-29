import { useState } from 'react';
import { MODE_META, type ControlModeId, type TurboBranchTier } from '../types/contracts';
import { KineticIcon } from './KineticIcon';

interface HomeHeroProps {
  activeMode: ControlModeId;
  turboTier: TurboBranchTier;
  strongCooling: boolean;
  automationEnabled: boolean;
  cpuName?: string | null;
  gpuName?: string | null;
  initialView?: 'logo' | 'radar';
  onToggleAutomation: () => void;
}

/** 100% New Wave/Explore Logo SVGs ONLY — zero classic dragon emblem. */
const WAVE_LOGO_ASSETS: Record<ControlModeId, string> = {
  office: './Brand/JiaolongCOffice-Home.svg',
  gaming: './Brand/JiaolongCGaming-Home.svg',
  turbo: './Brand/JiaolongCTurbo-Home.svg',
  custom1: './Brand/JiaolongCCustom1-Home.svg',
  custom2: './Brand/JiaolongCCustom2-Home.svg',
  custom3: './Brand/JiaolongCCustom3-Home.svg',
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
  cpuName,
  gpuName,
  initialView = 'logo',
  onToggleAutomation,
}: HomeHeroProps) {
  const [view, setView] = useState<'logo' | 'radar'>(initialView);
  const meta = MODE_META[activeMode];
  const scores = getRadarScores(activeMode, turboTier, strongCooling);

  // Pentagon radar geometry matching HomeHero.xaml
  const cx = 180;
  const cy = 180;
  const maxR = 104;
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
    <div className="home-hero-floating">
      {/* Top Centered Logo | 性能 Toggle Pill */}
      <div className="hero-seg-v1" role="tablist" aria-label="主视觉切换">
        <div className={`hero-seg-plate ${view === 'radar' ? 'radar' : ''}`} />
        <button
          type="button"
          role="tab"
          aria-selected={view === 'logo'}
          className={`hero-seg-btn ${view === 'logo' ? 'active' : ''}`}
          onClick={() => setView('logo')}
        >
          Logo
        </button>
        <button
          type="button"
          role="tab"
          aria-selected={view === 'radar'}
          className={`hero-seg-btn ${view === 'radar' ? 'active' : ''}`}
          onClick={() => setView('radar')}
        >
          性能
        </button>
      </div>

      {/* Floating New Wave Logo vs 5-Axis Radar Pentagon */}
      <div className="wave-logo-stage">
        <div
          style={{
            position: 'relative',
            width: '100%',
            height: '100%',
            opacity: view === 'logo' ? 1 : 0,
            transform: view === 'logo' ? 'scale(1)' : 'scale(0.95)',
            transition: 'opacity 0.34s cubic-bezier(0.22,1,0.36,1), transform 0.34s cubic-bezier(0.22,1,0.36,1)',
            pointerEvents: view === 'logo' ? 'auto' : 'none',
          }}
        >
          {(Object.keys(WAVE_LOGO_ASSETS) as ControlModeId[]).map((mode) => (
            <img
              key={mode}
              src={WAVE_LOGO_ASSETS[mode]}
              alt={`XISURA ${MODE_META[mode].label} 波纹标志`}
              draggable={false}
              className={`wave-logo-img ${activeMode === mode ? 'active' : ''}`}
            />
          ))}
        </div>

        <svg
          viewBox="0 0 360 360"
          style={{
            position: 'absolute',
            inset: 0,
            width: '100%',
            height: '100%',
            opacity: view === 'radar' ? 1 : 0,
            transform: view === 'radar' ? 'scale(1)' : 'scale(0.95)',
            transition: 'opacity 0.34s cubic-bezier(0.22,1,0.36,1), transform 0.34s cubic-bezier(0.22,1,0.36,1)',
            pointerEvents: view === 'radar' ? 'auto' : 'none',
          }}
          aria-label="五维性能雷达图"
        >
          <path d={ringPath(1)} fill="rgba(12,16,26,0.58)" stroke="rgba(255,255,255,0.2)" strokeWidth="2" />
          <path d={ringPath(0.67)} fill="none" stroke="rgba(255,255,255,0.16)" strokeWidth="1" />
          <path d={ringPath(0.34)} fill="none" stroke="rgba(255,255,255,0.12)" strokeWidth="1" />
          {RADAR_AXES.map((_, i) => {
            const p = ptOf(i, maxR);
            return <line key={i} x1={cx} y1={cy} x2={p.x} y2={p.y} stroke="rgba(255,255,255,0.16)" strokeWidth="1" />;
          })}
          <path
            d={dataPath}
            fill={`rgba(${meta.rgb}, 0.34)`}
            stroke={meta.accent}
            strokeWidth="3"
            strokeLinejoin="round"
            style={{ filter: `drop-shadow(0 0 14px rgba(${meta.rgb}, 0.55))`, transition: 'all 0.35s cubic-bezier(0.22,1,0.36,1)' }}
          />
          {scores.map((v, i) => {
            const lp = ptOf(i, maxR + 36);
            return (
              <g key={RADAR_AXES[i]}>
                <text x={lp.x} y={lp.y - 6} textAnchor="middle" fill="rgba(255,255,255,0.78)" fontSize="14" fontWeight="500">
                  {RADAR_AXES[i]}
                </text>
                <text x={lp.x} y={lp.y + 15} textAnchor="middle" fill={meta.accent} fontSize="17" fontWeight="700" className="tabular">
                  {v}
                </text>
              </g>
            );
          })}
        </svg>
      </div>

      {/* Wordmark + 2-Line Hardware Info */}
      <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 12 }}>
        <img src="./Brand/XisuraWordmark.svg" alt="XISURA" style={{ height: 32, width: 'auto', display: 'block' }} />
        <div className="hero-hw-lines" style={{ fontSize: 15 }}>
          <span>{cpuName || 'AMD Ryzen 7 7745HX'}</span>
          <span>{gpuName || 'NVIDIA GeForce RTX 4070 Laptop GPU'}</span>
        </div>
      </div>

      {/* Square Rounded Adaptive Mode Button with 6-Orb Aurora Halo */}
      <button
        type="button"
        className={`auto-mode-square ${automationEnabled ? 'active' : ''}`}
        aria-pressed={automationEnabled}
        onClick={onToggleAutomation}
      >
        <div className="auto-halo-orbs" aria-hidden="true">
          <div style={{ position: 'absolute', left: -12, top: -12, width: 120, height: 96, borderRadius: '50%', background: 'radial-gradient(circle, rgba(46,124,255,0.68), transparent 70%)' }} />
          <div style={{ position: 'absolute', right: -16, top: -10, width: 112, height: 92, borderRadius: '50%', background: 'radial-gradient(circle, rgba(255,179,59,0.58), transparent 70%)' }} />
          <div style={{ position: 'absolute', left: 10, bottom: -18, width: 130, height: 96, borderRadius: '50%', background: 'radial-gradient(circle, rgba(69,211,154,0.56), transparent 70%)' }} />
          <div style={{ position: 'absolute', right: -8, bottom: -16, width: 118, height: 100, borderRadius: '50%', background: 'radial-gradient(circle, rgba(58,217,216,0.58), transparent 70%)' }} />
        </div>
        <span style={{ position: 'relative', zIndex: 2 }}>
          <KineticIcon name="automation" size={34} active={automationEnabled} />
        </span>
        <span style={{ position: 'relative', zIndex: 2, fontSize: 15.5, fontWeight: 620 }}>
          自适应模式
        </span>
      </button>
    </div>
  );
}
