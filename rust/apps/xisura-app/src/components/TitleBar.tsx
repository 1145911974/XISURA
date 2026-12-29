import { bridge } from '../api/bridge';

interface TitleBarProps {
  version: string;
  activeModeLabel: string;
  showMiniTelemetry?: boolean;
  cpuTempC?: number | null;
  gpuTempC?: number | null;
  cpuFanRpm?: number | null;
}

export function TitleBar({
  version,
  activeModeLabel,
  showMiniTelemetry = false,
  cpuTempC = null,
  gpuTempC = null,
  cpuFanRpm = null,
}: TitleBarProps) {
  return (
    <header className="titlebar" data-tauri-drag-region>
      <div className="titlebar-brand" data-tauri-drag-region>
        <img
          src="./Brand/JiaolongWaveApp.svg"
          alt="XISURA"
          width={18}
          height={18}
          style={{ display: 'block', borderRadius: 4 }}
        />
        <span>XISURA</span>
        <span className="titlebar-tag">v{version}</span>
        <span className="titlebar-tag accent">
          <span className="titlebar-mini-dot" />
          {activeModeLabel}
        </span>
      </div>

      <div className="titlebar-right">
        {showMiniTelemetry && (
          <div className="titlebar-telemetry-pill" aria-label="实时硬件概览">
            <span>
              <span style={{ color: 'var(--cpu-accent)', fontWeight: 600 }}>CPU</span>{' '}
              {cpuTempC != null ? `${cpuTempC.toFixed(0)}°C` : '--'}
            </span>
            <span>
              <span style={{ color: 'var(--gpu-accent)', fontWeight: 600 }}>GPU</span>{' '}
              {gpuTempC != null ? `${gpuTempC.toFixed(0)}°C` : '--'}
            </span>
            {cpuFanRpm != null && <span>{cpuFanRpm} RPM</span>}
          </div>
        )}
        <div className="titlebar-controls">
          <button className="win-btn" aria-label="最小化" onClick={() => void bridge.windowMinimize()}>
            <svg width="12" height="12" viewBox="0 0 12 12">
              <line x1="2" y1="6" x2="10" y2="6" stroke="currentColor" strokeWidth="1.4" strokeLinecap="round" />
            </svg>
          </button>
          <button className="win-btn" aria-label="最大化" onClick={() => void bridge.windowToggleMaximize()}>
            <svg width="12" height="12" viewBox="0 0 12 12">
              <rect x="2.2" y="2.2" width="7.6" height="7.6" rx="1.2" fill="none" stroke="currentColor" strokeWidth="1.3" />
            </svg>
          </button>
          <button className="win-btn close" aria-label="关闭到托盘" onClick={() => void bridge.windowCloseToTray()}>
            <svg width="12" height="12" viewBox="0 0 12 12">
              <path d="M2.5 2.5L9.5 9.5M9.5 2.5L2.5 9.5" stroke="currentColor" strokeWidth="1.4" strokeLinecap="round" />
            </svg>
          </button>
        </div>
      </div>
    </header>
  );
}
