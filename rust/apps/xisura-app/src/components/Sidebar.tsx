import type { ControlPageId } from '../types/contracts';
import { KineticIcon, type KineticIconName } from './KineticIcon';

interface SidebarProps {
  activePage: ControlPageId;
  onSelect: (page: ControlPageId) => void;
  backendMode: string;
  strongCooling: boolean;
}

const NAV_ITEMS: Array<{ id: ControlPageId; label: string; icon: KineticIconName }> = [
  { id: 'home', label: '首页总览', icon: 'home' },
  { id: 'performance', label: '性能调校', icon: 'performance' },
  { id: 'gpu', label: '显卡控制', icon: 'gpu' },
  { id: 'fan', label: '风扇曲线', icon: 'fan' },
  { id: 'lighting', label: '灯光管理', icon: 'lighting' },
  { id: 'automation', label: '自动调度', icon: 'automation' },
  { id: 'settings', label: '系统设置', icon: 'settings' },
];

export function Sidebar({ activePage, onSelect, backendMode, strongCooling }: SidebarProps) {
  return (
    <aside className="sidebar" aria-label="主导航">
      <nav className="nav-list">
        {NAV_ITEMS.map((item) => {
          const isActive = activePage === item.id;
          return (
            <button
              key={item.id}
              type="button"
              className={`nav-pill ${isActive ? 'active' : ''}`}
              aria-current={isActive ? 'page' : undefined}
              onClick={() => onSelect(item.id)}
            >
              <KineticIcon name={item.icon} size={20} active={isActive} />
              <span className="nav-pill-label">{item.label}</span>
            </button>
          );
        })}
      </nav>

      <div className="sidebar-footer">
        <div className="sidebar-status-row">
          <span>
            <span className="status-dot" />
            服务已就绪
          </span>
          <span>{strongCooling ? '强冷中' : '正常'}</span>
        </div>
        <div className="card-hint">{backendMode}</div>
      </div>
    </aside>
  );
}
