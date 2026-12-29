import { bridge } from '../api/bridge';

interface TitleBarProps {
  version?: string;
  activeModeLabel?: string;
  showMiniTelemetry?: boolean;
  cpuTempC?: number | null;
  gpuTempC?: number | null;
  cpuFanRpm?: number | null;
}

/**
 * Transparent floating drag strip matching v1.0.174 PrototypeWindow.xaml:
 * NO opaque horizontal black bar slicing across the window — just a seamless
 * drag region and minimalist top-right window controls.
 */
export function TitleBar(_props: TitleBarProps) {
  return (
    <header className="titlebar-float" aria-label="窗口控制">
      <div className="titlebar-drag-zone" data-tauri-drag-region />
      <div className="titlebar-controls">
        <button className="win-btn" aria-label="最小化" onClick={() => void bridge.windowMinimize()}>
          <svg width="11" height="11" viewBox="0 0 12 12">
            <line x1="1.5" y1="6" x2="10.5" y2="6" stroke="currentColor" strokeWidth="1.35" strokeLinecap="round" />
          </svg>
        </button>
        <button className="win-btn" aria-label="最大化" onClick={() => void bridge.windowToggleMaximize()}>
          <svg width="11" height="11" viewBox="0 0 12 12">
            <rect x="2" y="2" width="8" height="8" rx="1.2" fill="none" stroke="currentColor" strokeWidth="1.25" />
          </svg>
        </button>
        <button className="win-btn close" aria-label="关闭到托盘" onClick={() => void bridge.windowCloseToTray()}>
          <svg width="11" height="11" viewBox="0 0 12 12">
            <path d="M2.2 2.2L9.8 9.8M9.8 2.2L2.2 9.8" stroke="currentColor" strokeWidth="1.35" strokeLinecap="round" />
          </svg>
        </button>
      </div>
    </header>
  );
}
