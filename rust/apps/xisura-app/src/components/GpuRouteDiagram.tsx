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

function routeGeometry(sourceY: number, targetY: number, endpointX: number, singleHybrid: boolean): string {
  const trunkY = singleHybrid ? targetY : sourceY;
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
 * Exact 1:1 port of release108 GpuRouteDiagram.xaml + GpuRouteDiagram.xaml.cs (763 × 286):
 * - Left 150px: 混合输出 (49px) / 独显直连 (49px) + 当前生效模式 / 已设置模式
 * - Right top 105px: ActiveDisplaysHost with real LaptopNeutralFrame.png + WallpaperForest.png clipped screen
 * - Right bottom 131px: TopologyHost with real NvidiaEyeWhite.svg / AmdArrow.svg source nodes & S-curve Bezier route
 */
export function GpuRouteDiagram({ currentMode, configuredMode, gpuName, onSelectMode }: GpuRouteDiagramProps) {
  const pending = currentMode !== configuredMode;
  const isHybrid = currentMode === 'hybrid';
  const activeColor = isHybrid ? RED : GREEN;
  const sourceY = isHybrid ? 94.5 : 36.5;
  const targetY = 65.5;
  const endpointX = 409.5;
  const routePath = routeGeometry(sourceY, targetY, endpointX, isHybrid);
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
      {/* Left: 2 Buttons + Mode Status */}
      <div style={{ display: 'grid', gridTemplateRows: '49px 49px 1fr', rowGap: 9 }}>
        <button
          type="button"
          className={`btn ${configuredMode === 'hybrid' ? 'btn-accent' : ''}`}
          style={{
            width: '100%',
            height: 49,
            borderRadius: 8,
            fontSize: 16,
            fontWeight: 600,
            justifyContent: 'center',
            gap: 10,
          }}
          onClick={() => onSelectMode('hybrid')}
        >
          <KineticIcon name="mux-hybrid" size={22} active={configuredMode === 'hybrid'} />
          混合输出
        </button>

        <button
          type="button"
          className={`btn ${configuredMode === 'discrete' ? 'btn-accent' : ''}`}
          style={{
            width: '100%',
            height: 49,
            borderRadius: 8,
            fontSize: 16,
            fontWeight: 600,
            justifyContent: 'center',
            gap: 10,
          }}
          onClick={() => onSelectMode('discrete')}
        >
          <KineticIcon name="mux-discrete" size={22} active={configuredMode === 'discrete'} />
          独显直连
        </button>

        <div style={{ display: 'grid', gridTemplateRows: '1fr 1px 1fr', margin: '0 11px' }}>
          <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 2 }}>
            <span style={{ fontSize: 11, opacity: 0.84 }}>当前生效模式</span>
            <strong style={{ fontSize: 16, fontWeight: 700, color: activeColor }}>
              {MODE_LABEL[currentMode]}
            </strong>
          </div>
          <div style={{ background: 'rgba(255,255,255,0.14)' }} />
          <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 2 }}>
            <span style={{ fontSize: 11, opacity: 0.84 }}>已设置模式</span>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
              <strong style={{ fontSize: 16, fontWeight: 700, color: 'var(--accent)' }}>
                {MODE_LABEL[configuredMode]}
              </strong>
              {pending && <span style={{ fontSize: 10, color: '#FF914D', fontWeight: 600 }}>待重启</span>}
            </div>
          </div>
        </div>
      </div>

      <div style={{ background: 'rgba(255,255,255,0.14)' }} />

      {/* Right: Top ActiveDisplaysHost (105px) + 1px divider + Bottom TopologyHost (131px) */}
      <div style={{ display: 'grid', gridTemplateRows: '105px 11px 131px', paddingLeft: 3 }}>
        {/* Active Display Card matching BuildDisplayCard */}
        <div
          style={{
            height: 99,
            margin: '3px 0',
            borderRadius: 10,
            border: `1.5px solid ${isHybrid ? 'rgba(255,80,88,0.63)' : 'rgba(91,237,99,0.63)'}`,
            background: 'rgba(11, 14, 22, 0.82)',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            padding: '5px 16px',
            gap: 16,
          }}
        >
          {/* Authentic LaptopNeutralFrame.png with clipped WallpaperForest.png */}
          <svg viewBox="0 0 120 80" width="132" height="86" style={{ display: 'block', flexShrink: 0 }}>
            <defs>
              <clipPath id="laptop-screen-cut">
                <rect x="20.2" y="9.3" width="79.5" height="43.1" />
              </clipPath>
            </defs>
            <image href="./GpuRoute/LaptopNeutralFrame.png" x="0" y="0" width="120" height="80" preserveAspectRatio="none" />
            <image href="./GpuRoute/WallpaperForest.png" x="20.2" y="9.3" width="79.5" height="43.1" preserveAspectRatio="xMidYMid slice" clipPath="url(#laptop-screen-cut)" />
          </svg>

          <div style={{ display: 'flex', flexDirection: 'column', gap: 2, minWidth: 0 }}>
            <span style={{ fontSize: 13.5, fontWeight: 600, color: '#fff' }}>主屏 · 笔记本内屏</span>
            <span style={{ fontSize: 11, fontWeight: 500, color: activeColor }}>
              {isHybrid ? '混合输出 · dGPU ↝ iGPU' : 'dGPU 扫描输出'}
            </span>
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
            <clipPath id="route-clip">
              <rect x="144" y="0" width={endpointX - 144} height="131" />
            </clipPath>
          </defs>

          {/* Soft glow + crisp S-curve route */}
          <path d={routePath} fill="none" stroke={activeColor} strokeWidth="10" opacity="0.17" clipPath="url(#route-clip)" />
          <path d={routePath} fill="none" stroke={activeColor} strokeWidth="2.7" />

          {/* Hybrid transfer capability hint arc */}
          {isHybrid && (
            <path d={transferPath} fill="none" stroke="url(#mux-transfer-grad)" strokeWidth="2.7" strokeLinecap="round" />
          )}

          {/* dGPU Source Node (18, 15.5, 126×42) */}
          <g transform="translate(18, 15.5)">
            <rect width="126" height="42" rx="9" fill="rgba(14,20,24,0.72)" stroke={GREEN} strokeOpacity={isHybrid ? 0.55 : 0.72} strokeWidth="1" />
            <path d="M 9,1 H 40 V 41 H 9 A 8,8 0 0 1 1,33 V 9 A 8,8 0 0 1 9,1 Z" fill={GREEN} fillOpacity="0.22" />
            <image href="./GpuRoute/NvidiaEyeWhite.svg" x="8" y="9" width="24" height="24" />
            <line x1="40" y1="7.5" x2="40" y2="34.5" stroke={GREEN} strokeOpacity="0.55" strokeWidth="1" />
            <text x="48" y="18" fill="#fff" fontSize="11.5" fontWeight="600">dGPU</text>
            <text x="48" y="32" fill="rgba(255,255,255,0.82)" fontSize="9.8">{compactGpuName(gpuName)}</text>
          </g>

          {/* iGPU Source Node (18, 73.5, 126×42) */}
          <g transform="translate(18, 73.5)">
            <rect width="126" height="42" rx="9" fill="rgba(14,20,24,0.72)" stroke={RED} strokeOpacity={isHybrid ? 0.72 : 0.4} strokeWidth="1" />
            <path d="M 9,1 H 40 V 41 H 9 A 8,8 0 0 1 1,33 V 9 A 8,8 0 0 1 9,1 Z" fill={RED} fillOpacity={isHybrid ? 0.22 : 0.14} />
            <image href="./GpuRoute/AmdArrow.svg" x="10" y="11" width="20" height="20" />
            <line x1="40" y1="7.5" x2="40" y2="34.5" stroke={RED} strokeOpacity="0.55" strokeWidth="1" />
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
