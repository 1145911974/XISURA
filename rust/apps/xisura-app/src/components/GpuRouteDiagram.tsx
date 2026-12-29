import type { MuxMode } from '../types/contracts';

interface GpuRouteDiagramProps {
  currentMode: MuxMode;
  configuredMode: MuxMode;
  onSelectMode: (mode: MuxMode) => void;
}

const MODE_LABEL: Record<MuxMode, string> = {
  hybrid: '混合输出',
  discrete: '独显直连',
  integrated: '纯核显模式',
};

export function GpuRouteDiagram({ currentMode, configuredMode, onSelectMode }: GpuRouteDiagramProps) {
  const pending = currentMode !== configuredMode;
  const igpuActive = configuredMode === 'hybrid' || configuredMode === 'integrated';
  const dgpuActive = configuredMode === 'hybrid' || configuredMode === 'discrete';

  return (
    <div className="glass-card" style={{ display: 'grid', gridTemplateColumns: '154px 1px 1fr', gap: 16, alignItems: 'stretch' }}>
      {/* Left controls */}
      <div style={{ display: 'flex', flexDirection: 'column', gap: 8, justifyContent: 'space-between' }}>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
          {(['hybrid', 'discrete', 'integrated'] as MuxMode[]).map((m) => (
            <button
              key={m}
              type="button"
              className={`btn ${configuredMode === m ? 'btn-accent' : ''}`}
              style={{ width: '100%', height: 42, justifyContent: 'flex-start', paddingLeft: 12 }}
              onClick={() => onSelectMode(m)}
            >
              <span
                style={{
                  width: 7,
                  height: 7,
                  borderRadius: '50%',
                  background: configuredMode === m ? '#fff' : 'rgba(255,255,255,0.28)',
                  boxShadow: configuredMode === m ? '0 0 8px var(--accent)' : 'none',
                }}
              />
              {MODE_LABEL[m]}
            </button>
          ))}
        </div>

        <div style={{ borderTop: '1px solid rgba(255,255,255,0.08)', paddingTop: 10, display: 'flex', flexDirection: 'column', gap: 6 }}>
          <div>
            <div className="card-hint">当前生效</div>
            <div style={{ fontSize: 13.5, fontWeight: 650 }}>{MODE_LABEL[currentMode]}</div>
          </div>
          <div>
            <div className="card-hint">已设置模式</div>
            <div style={{ fontSize: 13.5, fontWeight: 650, display: 'inline-flex', alignItems: 'center', gap: 6 }}>
              {MODE_LABEL[configuredMode]}
              {pending && <span className="badge warn" style={{ height: 18, fontSize: 9.5, padding: '0 6px' }}>待重启</span>}
            </div>
          </div>
        </div>
      </div>

      <div style={{ background: 'rgba(255,255,255,0.09)' }} />

      {/* Right animated SVG signal topology */}
      <div className="well" style={{ padding: '12px 14px', display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 8 }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
          <span style={{ fontSize: 12, fontWeight: 600 }}>MUX 显示输出链路拓扑</span>
          <span className="card-hint">点击左侧按钮切换路由</span>
        </div>

        <svg viewBox="0 0 520 146" style={{ width: '100%', height: 168, display: 'block' }} aria-label="MUX 显示信号流拓扑图">
          {/* Paths from GPUs to MUX */}
          <path
            d="M142 38 C184 38, 184 73, 218 73"
            fill="none"
            stroke={igpuActive ? '#38bdf8' : 'rgba(255,255,255,0.14)'}
            strokeWidth={igpuActive ? 2.6 : 1.5}
            className={igpuActive ? 'mux-flow-active' : undefined}
          />
          <path
            d="M142 108 C184 108, 184 73, 218 73"
            fill="none"
            stroke={dgpuActive ? 'var(--accent)' : 'rgba(255,255,255,0.14)'}
            strokeWidth={dgpuActive ? 2.8 : 1.5}
            className={dgpuActive ? 'mux-flow-active' : undefined}
          />
          {/* Paths from MUX to Displays */}
          <path
            d="M306 73 C338 73, 338 38, 372 38"
            fill="none"
            stroke={dgpuActive || igpuActive ? '#34d399' : 'rgba(255,255,255,0.14)'}
            strokeWidth="2.6"
            className="mux-flow-active"
          />
          <path
            d="M306 73 C338 73, 338 108, 372 108"
            fill="none"
            stroke={dgpuActive ? 'var(--accent)' : 'rgba(255,255,255,0.18)'}
            strokeWidth={dgpuActive ? 2.2 : 1.4}
            strokeDasharray="4 4"
          />

          {/* iGPU Node */}
          <rect x="8" y="14" width="134" height="48" rx="10" fill="rgba(12,18,30,0.9)" stroke={igpuActive ? '#38bdf8' : 'rgba(255,255,255,0.14)'} strokeWidth="1.5" />
          <text x="20" y="34" fill="#fff" fontSize="11.5" fontWeight="650">AMD Radeon 核显</text>
          <text x="20" y="50" fill={igpuActive ? '#7dd3fc' : 'rgba(255,255,255,0.45)'} fontSize="10">{igpuActive ? '在线 · 低功耗输出' : '已旁路'}</text>

          {/* dGPU Node */}
          <rect x="8" y="84" width="134" height="48" rx="10" fill="rgba(12,18,30,0.9)" stroke={dgpuActive ? 'var(--accent)' : 'rgba(255,255,255,0.14)'} strokeWidth="1.5" />
          <text x="20" y="104" fill="#fff" fontSize="11.5" fontWeight="650">NVIDIA RTX 独显</text>
          <text x="20" y="120" fill={dgpuActive ? '#fff' : 'rgba(255,255,255,0.45)'} fontSize="10">{dgpuActive ? (configuredMode === 'discrete' ? '直连 · 零损耗' : '按需渲染加速') : '已休眠'}</text>

          {/* MUX Switch Node */}
          <rect x="218" y="45" width="88" height="56" rx="12" fill="rgba(var(--accent-rgb), 0.16)" stroke="var(--accent)" strokeWidth="1.8" />
          <text x="262" y="69" textAnchor="middle" fill="#fff" fontSize="12.5" fontWeight="750">MUX</text>
          <text x="262" y="86" textAnchor="middle" fill="rgba(255,255,255,0.72)" fontSize="9.5">{MODE_LABEL[configuredMode]}</text>

          {/* Built-in Display */}
          <rect x="372" y="14" width="140" height="48" rx="10" fill="rgba(12,18,30,0.9)" stroke="#34d399" strokeWidth="1.4" />
          <text x="384" y="34" fill="#fff" fontSize="11.5" fontWeight="650">内置 16" 屏幕</text>
          <text x="384" y="50" fill="#6ee7b7" fontSize="10">2560×1600 · 240Hz</text>

          {/* External Display */}
          <rect x="372" y="84" width="140" height="48" rx="10" fill="rgba(12,18,30,0.8)" stroke="rgba(255,255,255,0.2)" strokeWidth="1.2" strokeDasharray="4 3" />
          <text x="384" y="104" fill="rgba(255,255,255,0.84)" fontSize="11.5" fontWeight="600">外接 HDMI / C 口</text>
          <text x="384" y="120" fill="rgba(255,255,255,0.48)" fontSize="10">支持独显直出</text>
        </svg>
      </div>
    </div>
  );
}
