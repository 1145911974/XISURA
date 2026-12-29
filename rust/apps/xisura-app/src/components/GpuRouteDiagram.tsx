import type { MuxMode } from '../types/contracts';
import { KineticIcon } from './KineticIcon';

interface GpuRouteDiagramProps {
  currentMode: MuxMode;
  configuredMode: MuxMode;
  onSelectMode: (mode: MuxMode) => void;
}

const MODE_LABEL: Record<MuxMode, string> = {
  hybrid: '混合输出',
  discrete: '独显直连',
  integrated: '核显模式',
};

/**
 * 1:1 GpuRouteDiagram.xaml (height 286px, 150px | 1px | 1fr, padding 18px, ZERO nested ".well" boxes):
 * - Left: ONLY 2 buttons (混合输出, 独显直连, each 49px height) + 当前生效模式 / 已设置模式
 * - Right: Top active display strip (105px) + 1px divider + bottom SVG routing topology (131px)
 */
export function GpuRouteDiagram({ currentMode, configuredMode, onSelectMode }: GpuRouteDiagramProps) {
  const pending = currentMode !== configuredMode;
  const igpuActive = configuredMode === 'hybrid' || configuredMode === 'integrated';
  const dgpuActive = configuredMode === 'hybrid' || configuredMode === 'discrete';

  return (
    <div
      className="glass-card"
      style={{
        height: 286,
        padding: 18,
        borderRadius: 16,
        display: 'grid',
        gridTemplateColumns: '150px 1px 1fr',
        columnGap: 14,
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
            justifyContent: 'flex-start',
            paddingLeft: 14,
            gap: 10,
          }}
          onClick={() => onSelectMode('hybrid')}
        >
          <KineticIcon name="gpu" size={20} active={configuredMode === 'hybrid'} />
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
            justifyContent: 'flex-start',
            paddingLeft: 14,
            gap: 10,
          }}
          onClick={() => onSelectMode('discrete')}
        >
          <KineticIcon name="gpu-chip" size={20} active={configuredMode === 'discrete'} />
          独显直连
        </button>

        <div style={{ display: 'grid', gridTemplateRows: '1fr 1px 1fr', padding: '0 8px' }}>
          <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 2 }}>
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.72)' }}>当前生效模式</span>
            <strong style={{ fontSize: 16, fontWeight: 700, color: currentMode === 'hybrid' ? '#FF5058' : '#5BED63' }}>
              {MODE_LABEL[currentMode]}
            </strong>
          </div>
          <div style={{ background: 'rgba(255,255,255,0.14)' }} />
          <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 2 }}>
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.72)' }}>已设置模式</span>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
              <strong style={{ fontSize: 16, fontWeight: 700, color: 'var(--accent)' }}>
                {MODE_LABEL[configuredMode]}
              </strong>
              {pending && <span style={{ fontSize: 10, color: '#FF914D', fontWeight: 600 }}>待重启</span>}
            </div>
          </div>
        </div>
      </div>

      <div style={{ background: 'rgba(255,255,255,0.14)' }} />

      {/* Right: Top Active Display Strip + 1px divider + Bottom Routing Topology (ZERO nested .well!) */}
      <div style={{ display: 'grid', gridTemplateRows: '100px 1px 1fr', rowGap: 6, alignItems: 'center' }}>
        {/* Active Display Cards Strip */}
        <div style={{ display: 'flex', alignItems: 'center', gap: 18, padding: '0 6px' }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
            <div
              style={{
                width: 82,
                height: 54,
                borderRadius: 6,
                border: '2px solid #2FE0F5',
                background: 'linear-gradient(135deg, rgba(47,224,245,0.22), rgba(10,16,28,0.85))',
                display: 'grid',
                placeItems: 'center',
                fontSize: 10,
                fontWeight: 600,
                color: '#fff',
              }}
            >
              16&quot; 内屏
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              <span style={{ fontSize: 13.5, fontWeight: 600, color: '#fff' }}>内置显示器 · 主屏</span>
              <span className="tabular" style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.72)' }}>2560 × 1600 · 240 Hz</span>
              <span style={{ fontSize: 10.5, color: '#6ee7b7' }}>
                {dgpuActive && !igpuActive ? '由 RTX 独显直出' : '由核显合成输出'}
              </span>
            </div>
          </div>

          <div style={{ height: 48, width: 1, background: 'rgba(255,255,255,0.1)' }} />

          <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.62)' }}>外接 HDMI / Type-C</span>
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.45)' }}>未检测到外接显示器</span>
          </div>
        </div>

        <div style={{ background: 'rgba(255,255,255,0.14)' }} />

        {/* Routing Topology SVG directly on the card surface */}
        <svg viewBox="0 0 544 131" style={{ width: '100%', height: 131, display: 'block' }} aria-label="MUX 显示输出链路拓扑">
          <path
            d="M150 32 C192 32, 192 66, 228 66"
            fill="none"
            stroke={igpuActive ? '#FF5058' : 'rgba(255,255,255,0.14)'}
            strokeWidth={igpuActive ? 2.6 : 1.5}
            className={igpuActive ? 'mux-flow-active' : undefined}
          />
          <path
            d="M150 98 C192 98, 192 66, 228 66"
            fill="none"
            stroke={dgpuActive ? '#5BED63' : 'rgba(255,255,255,0.14)'}
            strokeWidth={dgpuActive ? 2.6 : 1.5}
            className={dgpuActive ? 'mux-flow-active' : undefined}
          />
          <path
            d="M316 66 C352 66, 352 34, 388 34"
            fill="none"
            stroke="#2FE0F5"
            strokeWidth="2.6"
            className="mux-flow-active"
          />
          <path
            d="M316 66 C352 66, 352 98, 388 98"
            fill="none"
            stroke="rgba(255,255,255,0.18)"
            strokeWidth="1.5"
            strokeDasharray="4 4"
          />

          <rect x="8" y="10" width="142" height="44" rx="9" fill="rgba(16,20,28,0.82)" stroke={igpuActive ? '#FF5058' : 'rgba(255,255,255,0.14)'} strokeWidth="1.4" />
          <text x="22" y="29" fill="#fff" fontSize="11.5" fontWeight="600">AMD Radeon 核显</text>
          <text x="22" y="45" fill={igpuActive ? '#FF9096' : 'rgba(255,255,255,0.4)'} fontSize="10">{igpuActive ? '低功耗输出通道' : '已旁路'}</text>

          <rect x="8" y="76" width="142" height="44" rx="9" fill="rgba(16,20,28,0.82)" stroke={dgpuActive ? '#5BED63' : 'rgba(255,255,255,0.14)'} strokeWidth="1.4" />
          <text x="22" y="95" fill="#fff" fontSize="11.5" fontWeight="600">NVIDIA RTX 独显</text>
          <text x="22" y="111" fill={dgpuActive ? '#8EFF95' : 'rgba(255,255,255,0.4)'} fontSize="10">{dgpuActive ? (configuredMode === 'discrete' ? '直连 · 零损耗' : '按需渲染加速') : '已休眠'}</text>

          <rect x="228" y="40" width="88" height="52" rx="10" fill="rgba(var(--accent-rgb), 0.16)" stroke="var(--accent)" strokeWidth="1.6" />
          <text x="272" y="63" textAnchor="middle" fill="#fff" fontSize="13" fontWeight="700">MUX</text>
          <text x="272" y="80" textAnchor="middle" fill="rgba(255,255,255,0.75)" fontSize="9.5">{MODE_LABEL[configuredMode]}</text>

          <rect x="388" y="12" width="148" height="44" rx="9" fill="rgba(16,20,28,0.82)" stroke="#2FE0F5" strokeWidth="1.4" />
          <text x="402" y="31" fill="#fff" fontSize="11.5" fontWeight="600">内置 16&quot; 屏幕</text>
          <text x="402" y="47" fill="#8BF0FC" fontSize="10">2560×1600 · 240Hz</text>

          <rect x="388" y="76" width="148" height="44" rx="9" fill="rgba(16,20,28,0.48)" stroke="rgba(255,255,255,0.18)" strokeWidth="1.2" strokeDasharray="4 3" />
          <text x="402" y="95" fill="rgba(255,255,255,0.72)" fontSize="11.5" fontWeight="600">HDMI / Type-C</text>
          <text x="402" y="111" fill="rgba(255,255,255,0.42)" fontSize="10">未接入显示设备</text>
        </svg>
      </div>
    </div>
  );
}
