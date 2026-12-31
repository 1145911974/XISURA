import { useEffect, useState } from 'react';
import { bridge } from '../api/bridge';
import type { MuxMode } from '../types/contracts';
import { KineticIcon } from './KineticIcon';

interface GpuRouteDiagramProps {
  currentMode: MuxMode;
  configuredMode: MuxMode;
  gpuName?: string | null;
  onSelectMode: (mode: MuxMode) => void;
}

const MODE_LABEL: Record<MuxMode, string> = {
  hybrid: '混合输出',
  discrete: '独显直连',
  integrated: '核显模式',
};

const GREEN = '#5BED63';
const RED = '#FF5058';
const CYAN = '#2FE0F5';

function routeGeometry(sourceY: number, targetY: number, endpointX: number, singlePath: boolean): string {
  const trunkY = singlePath ? targetY : sourceY;
  return `M 144,${sourceY} L 190,${sourceY} C 226,${sourceY} 254,${trunkY} 286,${trunkY} C 320,${trunkY} 344,${targetY} 378,${targetY} L ${endpointX},${targetY}`;
}

function transferGeometry(mergeY: number): string {
  return `M 144,36.5 L 190,36.5 C 226,36.5 254,${mergeY} 286,${mergeY}`;
}

function compactGpuName(name?: string | null): string {
  if (!name) return 'NVIDIA';
  return name.replace(/NVIDIA GeForce /i, '').replace(/ Laptop GPU/i, '').trim();
}

/**
 * 3-Mode GPU MUX Route Diagram (763 × 286):
 * - Left 150px: 混合输出 / 独显直连 / 核显模式 (3 buttons) + 已设置模式 status
 * - Right top 105px: Active display card with real Windows desktop wallpaper clipped into LaptopNeutralFrame.png
 * - Right bottom 131px: Live 3-mode topology route (Hybrid / Discrete / Integrated)
 */
export function GpuRouteDiagram({ currentMode, configuredMode, gpuName, onSelectMode }: GpuRouteDiagramProps) {
  const [wallpaperHref, setWallpaperHref] = useState<string>('./GpuRoute/WallpaperForest.png');

  useEffect(() => {
    let alive = true;
    void bridge.getDesktopWallpaperDataUrl().then((url) => {
      if (alive && url) setWallpaperHref(url);
    });
    return () => {
      alive = false;
    };
  }, []);

  const pending = currentMode !== configuredMode;
  const viewMode = configuredMode;
  const isHybrid = viewMode === 'hybrid';
  const isDiscrete = viewMode === 'discrete';
  const isIntegrated = viewMode === 'integrated';

  const activeColor = isDiscrete ? GREEN : isIntegrated ? CYAN : RED;
  const borderColor = isDiscrete
    ? 'rgba(91,237,99,0.63)'
    : isIntegrated
    ? 'rgba(47,224,245,0.63)'
    : 'rgba(255,80,88,0.63)';
  const routeSubtitle = isDiscrete
    ? '独显直连 · dGPU 扫描输出'
    : isIntegrated
    ? '核显模式 · 独显休眠节能'
    : '混合输出 · dGPU ↝ iGPU';

  const sourceY = isDiscrete ? 36.5 : 94.5;
  const targetY = 65.5;
  const endpointX = 409.5;
  const routePath = routeGeometry(sourceY, targetY, endpointX, !isDiscrete);
  const transferPath = transferGeometry(targetY);

  return (
    <div
      className="glass-card"
      style={{
        height: 286,
        padding: 18,
        borderRadius: 16,
        display: 'grid',
        gridTemplateColumns: '150px 1px 1fr',
        columnGap: 11,
        alignItems: 'stretch',
      }}
    >
      {/* Left: 3 MUX Buttons + Compact Configured Mode Status */}
      <div style={{ display: 'grid', gridTemplateRows: '44px 44px 44px 1fr', rowGap: 8 }}>
        <button
          type="button"
          className={`btn ${configuredMode === 'hybrid' ? 'btn-accent' : ''}`}
          style={{
            width: '100%',
            height: 44,
            borderRadius: 9,
            fontSize: 15,
            fontWeight: 600,
            justifyContent: 'center',
            gap: 9,
          }}
          onClick={() => onSelectMode('hybrid')}
        >
          <KineticIcon name="mux-hybrid" size={20} active={configuredMode === 'hybrid'} />
          混合输出
        </button>

        <button
          type="button"
          className={`btn ${configuredMode === 'discrete' ? 'btn-accent' : ''}`}
          style={{
            width: '100%',
            height: 44,
            borderRadius: 9,
            fontSize: 15,
            fontWeight: 600,
            justifyContent: 'center',
            gap: 9,
          }}
          onClick={() => onSelectMode('discrete')}
        >
          <KineticIcon name="mux-discrete" size={20} active={configuredMode === 'discrete'} />
          独显直连
        </button>

        <button
          type="button"
          className={`btn ${configuredMode === 'integrated' ? 'btn-accent' : ''}`}
          style={{
            width: '100%',
            height: 44,
            borderRadius: 9,
            fontSize: 15,
            fontWeight: 600,
            justifyContent: 'center',
            gap: 9,
          }}
          onClick={() => onSelectMode('integrated')}
        >
          <KineticIcon name="mux-integrated" size={20} active={configuredMode === 'integrated'} />
          核显模式
        </button>

        <div
          style={{
            display: 'flex',
            flexDirection: 'column',
            justifyContent: 'center',
            gap: 2,
            margin: '4px 10px 0',
            paddingTop: 8,
            borderTop: '1px solid rgba(255,255,255,0.12)',
          }}
        >
          <span style={{ fontSize: 11, opacity: 0.78 }}>已设置模式</span>
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6, flexWrap: 'nowrap' }}>
            <strong style={{ fontSize: 15.5, fontWeight: 700, color: activeColor, whiteSpace: 'nowrap' }}>
              {MODE_LABEL[configuredMode]}
            </strong>
            {pending && (
              <span style={{ fontSize: 10, color: '#FF914D', fontWeight: 600, whiteSpace: 'nowrap' }}>待重启</span>
            )}
          </div>
        </div>
      </div>

      <div style={{ background: 'rgba(255,255,255,0.14)' }} />

      {/* Right: Top ActiveDisplaysHost (105px) + 1px divider + Bottom TopologyHost (131px) */}
      <div style={{ display: 'grid', gridTemplateRows: '105px 11px 131px', paddingLeft: 3 }}>
        {/* Active Display Card with real desktop wallpaper ON TOP of LaptopNeutralFrame.png */}
        <div
          style={{
            height: 99,
            margin: '3px 0',
            borderRadius: 10,
            border: `1.5px solid ${borderColor}`,
            background: 'rgba(11, 14, 22, 0.82)',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            padding: '5px 16px',
            gap: 16,
            transition: 'border-color 0.25s ease',
          }}
        >
          <svg viewBox="0 0 120 80" width="132" height="86" style={{ display: 'block', flexShrink: 0 }}>
            <defs>
              <clipPath id="laptop-screen-cut">
                <rect x="20.2" y="9.3" width="79.5" height="43.1" rx="0.8" />
              </clipPath>
            </defs>
            <image href="./GpuRoute/LaptopNeutralFrame.png" x="0" y="0" width="120" height="80" preserveAspectRatio="none" />
            <image
              href={wallpaperHref}
              x="20.2"
              y="9.3"
              width="79.5"
              height="43.1"
              preserveAspectRatio="xMidYMid slice"
              clipPath="url(#laptop-screen-cut)"
            />
          </svg>

          <div style={{ display: 'flex', flexDirection: 'column', gap: 2, minWidth: 0 }}>
            <span style={{ fontSize: 13.5, fontWeight: 600, color: '#fff' }}>主屏 · 笔记本内屏</span>
            <span style={{ fontSize: 11, fontWeight: 500, color: activeColor }}>{routeSubtitle}</span>
            <span className="tabular" style={{ fontSize: 14.5, fontWeight: 600, color: '#fff' }}>2560 × 1600</span>
            <span style={{ fontSize: 10.5, opacity: 0.72 }}>内接显示 · 内置屏幕</span>
          </div>
        </div>

        <div style={{ display: 'flex', alignItems: 'center' }}>
          <div style={{ width: '100%', height: 1, background: 'rgba(255,255,255,0.14)' }} />
        </div>

        {/* Exact TopologyHost (541 × 131) */}
        <svg viewBox="0 0 541 131" style={{ width: '100%', height: 131, display: 'block', overflow: 'visible' }} aria-label="GPU 输出路径拓扑">
          <defs>
            <linearGradient id="mux-transfer-grad" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0%" stopColor={GREEN} />
              <stop offset="100%" stopColor={RED} />
            </linearGradient>
            <filter id="mux-packet-glow" x="-120%" y="-120%" width="340%" height="340%">
              <feGaussianBlur stdDeviation="2.6" result="blur" />
              <feMerge>
                <feMergeNode in="blur" />
                <feMergeNode in="SourceGraphic" />
              </feMerge>
            </filter>
            <clipPath id="route-clip">
              <rect x="144" y="0" width={endpointX - 144} height="131" />
            </clipPath>
          </defs>

          {/* Soft glow + crisp S-curve route */}
          <path d={routePath} fill="none" stroke={activeColor} strokeWidth="10" opacity="0.17" clipPath="url(#route-clip)" />
          <path d={routePath} fill="none" stroke={activeColor} strokeWidth="2.7" />
          {/* Flowing white signal highlight along active route */}
          <path
            d={routePath}
            fill="none"
            stroke="#FFFFFF"
            strokeWidth="2.1"
            strokeLinecap="round"
            opacity="0.72"
            clipPath="url(#route-clip)"
            className="gpu-route-flow"
          />

          {/* Hybrid transfer capability hint arc */}
          {isHybrid && (
            <>
              <path d={transferPath} fill="none" stroke="url(#mux-transfer-grad)" strokeWidth="2.7" strokeLinecap="round" />
              <path
                d={transferPath}
                fill="none"
                stroke="#FFFFFF"
                strokeWidth="1.9"
                strokeLinecap="round"
                opacity="0.68"
                clipPath="url(#route-clip)"
                className="gpu-route-flow-sub"
              />
            </>
          )}

          {/* Traveling glowing signal packets keyed by viewMode */}
          <g key={`packets-${viewMode}`} clipPath="url(#route-clip)">
            <circle r="3.4" fill="#FFFFFF" filter="url(#mux-packet-glow)">
              <animateMotion dur={isDiscrete ? '1.9s' : isIntegrated ? '2.8s' : '2.2s'} repeatCount="indefinite" path={routePath} />
            </circle>
            <circle r="2.6" fill={activeColor} opacity="0.92" filter="url(#mux-packet-glow)">
              <animateMotion dur={isDiscrete ? '1.9s' : isIntegrated ? '2.8s' : '2.2s'} begin={isDiscrete ? '-0.95s' : isIntegrated ? '-1.4s' : '-1.1s'} repeatCount="indefinite" path={routePath} />
            </circle>
            {isHybrid && (
              <>
                <circle r="3.1" fill="#FFFFFF" filter="url(#mux-packet-glow)">
                  <animateMotion dur="2.1s" repeatCount="indefinite" path={transferPath} />
                </circle>
                <circle r="2.3" fill={GREEN} opacity="0.9" filter="url(#mux-packet-glow)">
                  <animateMotion dur="2.1s" begin="-1.05s" repeatCount="indefinite" path={transferPath} />
                </circle>
              </>
            )}
          </g>

          {/* Pulsing arrival halo at display endpoint */}
          <circle
            cx={endpointX}
            cy={targetY}
            r="5.5"
            fill="none"
            stroke={activeColor}
            strokeWidth="1.6"
            className="gpu-route-port-pulse"
          />
          <circle cx={endpointX} cy={targetY} r="2.6" fill="#FFFFFF" opacity="0.92" />

          {/* dGPU Source Node (18, 15.5, 126×42) */}
          <g transform="translate(18, 15.5)" style={{ opacity: isIntegrated ? 0.38 : 1, transition: 'opacity 0.25s ease' }}>
            <rect width="126" height="42" rx="9" fill="rgba(14,20,24,0.72)" stroke={GREEN} strokeOpacity={isDiscrete ? 0.78 : 0.5} strokeWidth="1" />
            <path d="M 9,1 H 40 V 41 H 9 A 8,8 0 0 1 1,33 V 9 A 8,8 0 0 1 9,1 Z" fill={GREEN} fillOpacity="0.22" />
            <image href="./GpuRoute/NvidiaEyeWhite.svg" x="8" y="9" width="24" height="24" />
            <line x1="40" y1="7.5" x2="40" y2="34.5" stroke={GREEN} strokeOpacity="0.55" strokeWidth="1" />
            <text x="48" y="18" fill="#fff" fontSize="11.5" fontWeight="600">dGPU</text>
            <text x="48" y="32" fill="rgba(255,255,255,0.82)" fontSize="9.8">{isIntegrated ? '已休眠' : compactGpuName(gpuName)}</text>
          </g>

          {/* iGPU Source Node (18, 73.5, 126×42) */}
          <g transform="translate(18, 73.5)" style={{ opacity: isDiscrete ? 0.45 : 1, transition: 'opacity 0.25s ease' }}>
            <rect width="126" height="42" rx="9" fill="rgba(14,20,24,0.72)" stroke={isIntegrated ? CYAN : RED} strokeOpacity={isDiscrete ? 0.4 : 0.78} strokeWidth="1" />
            <path d="M 9,1 H 40 V 41 H 9 A 8,8 0 0 1 1,33 V 9 A 8,8 0 0 1 9,1 Z" fill={isIntegrated ? CYAN : RED} fillOpacity={isDiscrete ? 0.14 : 0.22} />
            <image href="./GpuRoute/AmdArrow.svg" x="10" y="11" width="20" height="20" />
            <line x1="40" y1="7.5" x2="40" y2="34.5" stroke={isIntegrated ? CYAN : RED} strokeOpacity="0.55" strokeWidth="1" />
            <text x="48" y="18" fill="#fff" fontSize="11.5" fontWeight="600">iGPU</text>
            <text x="48" y="32" fill="rgba(255,255,255,0.82)" fontSize="9.8">AMD</text>
          </g>

          {/* Glowing white internal laptop endpoint icon at (408, 56.5) */}
          <g transform="translate(408, 56.5)">
            <rect x="-2" y="-2" width="21" height="17" rx="3" fill="none" stroke={CYAN} strokeOpacity="0.22" strokeWidth="1.5" />
            <rect x="1.5" y="1" width="15" height="11" rx="1" fill="none" stroke="#F5F7F9" strokeWidth="1.4" />
            <line x1="1" y1="13" x2="17" y2="13" stroke="#F5F7F9" strokeWidth="1.4" strokeLinecap="round" />
            <line x1="3" y1="11.5" x2="1" y2="13" stroke="#F5F7F9" strokeWidth="1.4" strokeLinecap="round" />
            <line x1="15" y1="11.5" x2="17" y2="13" stroke="#F5F7F9" strokeWidth="1.4" strokeLinecap="round" />
          </g>

          {/* Endpoint Label at (431, 52.5) */}
          <text x="431" y="63" fill="#fff" fontSize="11" fontWeight="600">主屏 · 内屏</text>
          <text x="431" y="77" fill="rgba(255,255,255,0.74)" fontSize="10" className="tabular">内接显示 2560×1600</text>
        </svg>
      </div>
    </div>
  );
}
