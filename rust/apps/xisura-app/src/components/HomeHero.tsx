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

/** 100% New Wave Logo SVGs ONLY — zero classic dragon emblem. */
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
    turbo:
      tier === 'quiet'
        ? [90, 90, 84, 92, 54]
        : tier === 'standard'
        ? [94, 94, 89, 94, 46]
        : [98, 97, 94, 96, 36],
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

/**
 * 1:1 HomeHero.xaml (positioned at left=292, top=158, 609×835 inside 1672×1045 stage).
 */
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

  const cx = 180;
  const cy = 180;
  const maxR = 104;
  const angleOf = (i: number) => -Math.PI / 2 + (i * 2 * Math.PI) / 5;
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
    <div style={{ position: 'absolute', left: 292, top: 158, width: 609, height: 835 }}>
      {/* Top Toggle Pill (left=205.5, top=9, 198×48, radius 10) */}
      <div
        className="hero-seg-v1"
        style={{ position: 'absolute', left: 205.5, top: 9, width: 198, height: 48, borderRadius: 10 }}
        role="tablist"
        aria-label="主视觉切换"
      >
        <div className={`hero-seg-plate ${view === 'radar' ? 'radar' : ''}`} />
        <button
          type="button"
          role="tab"
          aria-selected={view === 'logo'}
          className={`hero-seg-btn ${view === 'logo' ? 'active' : ''}`}
          style={{ fontSize: 16 }}
          onClick={() => setView('logo')}
        >
          Logo
        </button>
        <button
          type="button"
          role="tab"
          aria-selected={view === 'radar'}
          className={`hero-seg-btn ${view === 'radar' ? 'active' : ''}`}
          style={{ fontSize: 16 }}
          onClick={() => setView('radar')}
        >
          性能
        </button>
      </div>

      {/* Wave Logo / 5-Axis Radar (left=144.5, top=108, 320×320) */}
      <div style={{ position: 'absolute', left: 144.5, top: 108, width: 320, height: 320 }}>
        {/* SoftBackground radial glow behind New Wave Logo */}
        <div
          aria-hidden="true"
          style={{
            position: 'absolute',
            inset: -44,
            borderRadius: '50%',
            background: `radial-gradient(circle, rgba(${meta.rgb}, 0.24) 0%, rgba(${meta.rgb}, 0.06) 46%, transparent 72%)`,
            opacity: view === 'logo' ? 1 : 0,
            transition: 'opacity 0.34s ease, background 0.45s ease',
            pointerEvents: 'none',
          }}
        />
        <div
          style={{
            position: 'relative',
            width: '100%',
            height: '100%',
            opacity: view === 'logo' ? 1 : 0,
            transform: view === 'logo' ? 'translateY(0) scale(1)' : 'translateY(6px) scale(0.95)',
            transition: 'opacity 0.28s cubic-bezier(0.22,1,0.36,1), transform 0.28s cubic-bezier(0.22,1,0.36,1)',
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
            transform: view === 'radar' ? 'translateY(0) scale(1)' : 'translateY(-6px) scale(0.95)',
            transition: 'opacity 0.28s cubic-bezier(0.22,1,0.36,1), transform 0.28s cubic-bezier(0.22,1,0.36,1)',
            pointerEvents: view === 'radar' ? 'auto' : 'none',
          }}
          aria-label="五维性能雷达图"
        >
          <path d={ringPath(1)} fill="rgba(18,22,32,0.74)" stroke="rgba(255,255,255,0.2)" strokeWidth="2" />
          <path d={ringPath(0.67)} fill="none" stroke="rgba(255,255,255,0.16)" strokeWidth="1" />
          <path d={ringPath(0.34)} fill="none" stroke="rgba(255,255,255,0.12)" strokeWidth="1" />
          {RADAR_AXES.map((_, i) => {
            const p = ptOf(i, maxR);
            return <line key={i} x1={cx} y1={cy} x2={p.x} y2={p.y} stroke="rgba(255,255,255,0.16)" strokeWidth="1" />;
          })}
          <path
            d={dataPath}
            fill={`rgba(${meta.rgb}, 0.36)`}
            stroke={meta.accent}
            strokeWidth="3"
            strokeLinejoin="round"
            style={{ filter: `drop-shadow(0 0 14px rgba(${meta.rgb}, 0.5))`, transition: 'all 0.35s cubic-bezier(0.22,1,0.36,1)' }}
          />
          {scores.map((v, i) => {
            const lp = ptOf(i, maxR + 36);
            return (
              <g key={RADAR_AXES[i]}>
                <text x={lp.x} y={lp.y - 6} textAnchor="middle" fill="rgba(229,233,240,0.78)" fontSize="13" fontWeight="500">
                  {RADAR_AXES[i]}
                </text>
                <text x={lp.x} y={lp.y + 14} textAnchor="middle" fill={meta.accent} fontSize="17" fontWeight="600" className="tabular">
                  {v}
                </text>
              </g>
            );
          })}
        </svg>
      </div>

      {/* XISURA Wordmark (left=72, top=460, 465×45, img height 40) */}
      <div style={{ position: 'absolute', left: 72, top: 460, width: 465, height: 45, display: 'flex', justifyContent: 'center', alignItems: 'flex-start', pointerEvents: 'none' }}>
        <img src="./Brand/XisuraWordmark.svg" alt="XISURA" style={{ width: 218, height: 40, objectFit: 'contain', display: 'block' }} />
      </div>

      {/* Hardware Lines (left=72, top=518, 465px, font-size 16, gap 8) */}
      <div
        style={{
          position: 'absolute',
          left: 72,
          top: 518,
          width: 465,
          display: 'flex',
          flexDirection: 'column',
          alignItems: 'center',
          gap: 8,
          fontSize: 16,
          fontWeight: 500,
          color: 'rgba(255,255,255,0.91)',
          textAlign: 'center',
        }}
      >
        <span>{cpuName || 'CPU 未知'}</span>
        <span>{gpuName || 'GPU 未知'}</span>
      </div>

      {/* Square Adaptive Mode Button (left=225.5, top=610, 158×148, radius 28) */}
      <button
        type="button"
        className={`auto-mode-square ${automationEnabled ? 'active' : ''}`}
        style={{ position: 'absolute', left: 225.5, top: 610, width: 158, height: 148, borderRadius: 28, gap: 6 }}
        aria-pressed={automationEnabled}
        onClick={onToggleAutomation}
      >
        <div className="auto-halo-orbs" aria-hidden="true">
          <div style={{ position: 'absolute', left: -30, top: -25, width: 180, height: 130, borderRadius: '50%', background: 'radial-gradient(circle, rgba(46,124,255,0.72), transparent 70%)' }} />
          <div style={{ position: 'absolute', left: -35, top: 0, width: 140, height: 180, borderRadius: '50%', background: 'radial-gradient(circle, rgba(46,220,255,0.62), transparent 70%)' }} />
          <div style={{ position: 'absolute', left: 30, top: -30, width: 160, height: 110, borderRadius: '50%', background: 'radial-gradient(circle, rgba(75,140,255,0.7), transparent 70%)' }} />
          <div style={{ position: 'absolute', left: 65, top: 20, width: 140, height: 160, borderRadius: '50%', background: 'radial-gradient(circle, rgba(255,179,59,0.7), transparent 70%)' }} />
          <div style={{ position: 'absolute', left: 0, top: 70, width: 170, height: 120, borderRadius: '50%', background: 'radial-gradient(circle, rgba(69,211,154,0.6), transparent 70%)' }} />
          <div style={{ position: 'absolute', left: -45, top: 65, width: 150, height: 160, borderRadius: '50%', background: 'radial-gradient(circle, rgba(58,217,216,0.64), transparent 70%)' }} />
        </div>
        <span style={{ position: 'relative', zIndex: 2, width: 34, height: 34, display: 'grid', placeItems: 'center' }}>
          <KineticIcon name="automation" size={34} active={automationEnabled} />
        </span>
        <span style={{ position: 'relative', zIndex: 2, fontSize: 15, fontWeight: 600 }}>自适应模式</span>
      </button>
    </div>
  );
}
