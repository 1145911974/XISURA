import { bridge } from '../api/bridge';

interface TitleBarProps {
  version: string;
  activeModeLabel: string;
}

export function TitleBar({ version, activeModeLabel }: TitleBarProps) {
  return (
    <header className="titlebar" data-tauri-drag-region>
      <div className="titlebar-brand" data-tauri-drag-region>
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" aria-hidden="true">
          <path d="M4.5 7.5L12 3.8L19.5 7.5" stroke="var(--accent)" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" />
          <path d="M3.5 12H20.5" stroke="#ffffff" strokeWidth="2.4" strokeLinecap="round" />
          <path d="M4.5 16.5L12 20.2L19.5 16.5" stroke="rgba(255,255,255,0.55)" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" />
        </svg>
        <span>XISURA 蛟龙控制台</span>
        <span className="titlebar-tag">Rust v{version}</span>
        <span className="titlebar-tag">{activeModeLabel}</span>
      </div>
      <div className="titlebar-controls">
        <button className="win-btn" aria-label="最小化" onClick={() => void bridge.windowMinimize()}>
          <svg width="12" height="12" viewBox="0 0 12 12"><line x1="2" y1="6" x2="10" y2="6" stroke="currentColor" strokeWidth="1.4" strokeLinecap="round" /></svg>
        </button>
        <button className="win-btn" aria-label="最大化" onClick={() => void bridge.windowToggleMaximize()}>
          <svg width="12" height="12" viewBox="0 0 12 12"><rect x="2.2" y="2.2" width="7.6" height="7.6" rx="1.2" fill="none" stroke="currentColor" strokeWidth="1.3" /></svg>
        </button>
        <button className="win-btn close" aria-label="关闭到托盘" onClick={() => void bridge.windowCloseToTray()}>
          <svg width="12" height="12" viewBox="0 0 12 12"><path d="M2.5 2.5L9.5 9.5M9.5 2.5L2.5 9.5" stroke="currentColor" strokeWidth="1.4" strokeLinecap="round" /></svg>
        </button>
      </div>
    </header>
  );
}
