import type { ControlPageId } from '../types/contracts';
import { KineticIcon, type KineticIconName } from './KineticIcon';

interface SidebarProps {
  activePage: ControlPageId;
  onSelect: (page: ControlPageId) => void;
  backendMode: string;
  strongCooling: boolean;
  deviceModel?: string | null;
}

const NAV_ITEMS: Array<{ id: ControlPageId; label: string; icon: KineticIconName; shortcut: string }> = [
  { id: 'home', label: '首页总览', icon: 'home', shortcut: 'Ctrl+1' },
  { id: 'performance', label: '性能调校', icon: 'performance', shortcut: 'Ctrl+2' },
  { id: 'gpu', label: '显卡控制', icon: 'gpu', shortcut: 'Ctrl+3' },
  { id: 'fan', label: '风扇曲线', icon: 'fan', shortcut: 'Ctrl+4' },
  { id: 'lighting', label: '灯光管理', icon: 'lighting', shortcut: 'Ctrl+5' },
  { id: 'automation', label: '自动调度', icon: 'automation', shortcut: 'Ctrl+6' },
  { id: 'settings', label: '系统设置', icon: 'settings', shortcut: 'Ctrl+7' },
];

export function Sidebar({ activePage, onSelect, backendMode, strongCooling, deviceModel }: SidebarProps) {
  return (
    <aside className="sidebar" aria-label="主导航">
      <div>
        <div className="sidebar-brand-block">
          <img src="./Brand/XisuraWordmark.svg" alt="XISURA" className="sidebar-wordmark" />
          <span className="sidebar-model-sub">{deviceModel || 'MECHREVO 蛟龙 16 Pro'}</span>
        </div>

        <nav className="nav-list">
          {NAV_ITEMS.map((item) => {
            const isActive = activePage === item.id;
            return (
              <button
                key={item.id}
                type="button"
                className={`nav-pill ${isActive ? 'active' : ''}`}
                aria-current={isActive ? 'page' : undefined}
                title={`${item.label} (${item.shortcut})`}
                onClick={() => onSelect(item.id)}
              >
                <KineticIcon name={item.icon} size={20} active={isActive} />
                <span className="nav-pill-label">{item.label}</span>
              </button>
            );
          })}
        </nav>
      </div>

      <div className="sidebar-footer">
        <div className="sidebar-status-row">
          <span>
            <span className={`status-dot ${strongCooling ? 'warn' : ''}`} />
            {strongCooling ? '强冷散热运行中' : '控制台已就绪'}
          </span>
          <span style={{ fontSize: 10.5, color: 'var(--text-muted)' }}>Ctrl+1–7</span>
        </div>
        <div className="card-hint" style={{ whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
          {backendMode}
        </div>
      </div>
    </aside>
  );
}
