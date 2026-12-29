import type { ControlPageId, QuickSettingKey, QuickSettingsState } from '../types/contracts';
import { KineticIcon, type KineticIconName } from './KineticIcon';
import { QUICK_META } from './QuickMenuEditorModal';

interface SidebarProps {
  activePage: ControlPageId;
  onSelect: (page: ControlPageId) => void;
  backendMode: string;
  strongCooling: boolean;
  quickSettings: QuickSettingsState;
  visibleQuickKeys: QuickSettingKey[];
  onToggleQuick: (key: QuickSettingKey) => void;
  onOpenQuickEditor: () => void;
}

const NAV_ITEMS: Array<{ id: ControlPageId; label: string; icon: KineticIconName; shortcut: string }> = [
  { id: 'home', label: '主页', icon: 'home', shortcut: 'Ctrl+1' },
  { id: 'performance', label: '性能', icon: 'performance', shortcut: 'Ctrl+2' },
  { id: 'gpu', label: '显卡', icon: 'gpu', shortcut: 'Ctrl+3' },
  { id: 'fan', label: '风扇', icon: 'fan', shortcut: 'Ctrl+4' },
  { id: 'lighting', label: '灯光', icon: 'lighting', shortcut: 'Ctrl+5' },
  { id: 'automation', label: '自动', icon: 'automation', shortcut: 'Ctrl+6' },
  { id: 'settings', label: '设置', icon: 'settings', shortcut: 'Ctrl+7' },
];

export function Sidebar({
  activePage,
  onSelect,
  backendMode,
  strongCooling,
  quickSettings,
  visibleQuickKeys,
  onToggleQuick,
  onOpenQuickEditor,
}: SidebarProps) {
  return (
    <aside className="sidebar-v1" aria-label="主导航">
      {/* Top: Authentic SidebarQuip + Mode-Accent Hand-Drawn Underline */}
      <div className="sidebar-quip-box" title="Have you tried turning it off and on again?">
        <img src="./Brand/SidebarQuip.svg" alt="Have you tried turning it off and on again?" className="sidebar-quip-img" />
        <svg viewBox="0 0 110 10" className="sidebar-quip-underline" aria-hidden="true">
          <path
            d="M 2,4 C 24,0 60,7 98,2 M 54,8.5 Q 76,5.5 104,7.5"
            fill="none"
            stroke="var(--accent)"
            strokeWidth="1.9"
            strokeLinecap="round"
          />
        </svg>
      </div>

      {/* Middle: Full-bleed v1.0.174 Navigation Rail */}
      <nav className="nav-list-v1">
        {NAV_ITEMS.map((item) => {
          const isActive = activePage === item.id;
          return (
            <button
              key={item.id}
              type="button"
              className={`nav-row-v1 ${isActive ? 'active' : ''}`}
              aria-current={isActive ? 'page' : undefined}
              title={`${item.label} (${item.shortcut})`}
              onClick={() => onSelect(item.id)}
            >
              <span className="nav-row-icon">
                <KineticIcon name={item.icon} size={22} active={isActive} />
              </span>
              <span className="nav-row-label">{item.label}</span>
              <span className="nav-row-chevron" aria-hidden="true">
                <svg width="8" height="12" viewBox="0 0 8 12" fill="none">
                  <path d="M1.5 1.5L6 6L1.5 10.5" stroke="var(--accent)" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" />
                </svg>
              </span>
            </button>
          );
        })}
      </nav>

      {/* Bottom: Persistent 3x3 Quick Menu matching HomeSidebar.xaml */}
      <div className="sidebar-quick-dock">
        <div className="sidebar-quick-head">
          <span className="sidebar-quick-title">快捷菜单</span>
          <button
            type="button"
            className="sidebar-quick-edit"
            onClick={onOpenQuickEditor}
            title="编辑快捷菜单"
            aria-label="编辑快捷菜单"
          >
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round">
              <path d="M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7" />
              <path d="M18.5 2.5a2.12 2.12 0 0 1 3 3L12 15l-4 1 1-4 9.5-9.5z" />
            </svg>
          </button>
        </div>

        <div className="sidebar-quick-grid">
          {visibleQuickKeys.slice(0, 9).map((key) => {
            const info = QUICK_META[key];
            const isOn = !!quickSettings.values[key] || (key === 'strongCooling' && strongCooling);
            return (
              <button
                key={key}
                type="button"
                className={`sidebar-qtile ${isOn ? 'active' : ''}`}
                title={`${info.label}${isOn ? ' · 已开启' : ' · 未开启'}`}
                aria-label={info.label}
                aria-pressed={isOn}
                onClick={() => onToggleQuick(key)}
              >
                <KineticIcon name={info.icon} size={22} active={isOn} />
              </button>
            );
          })}
        </div>

        <div className="sidebar-mini-status" title={backendMode}>
          <span className={`status-dot ${strongCooling ? 'warn' : ''}`} style={{ width: 6, height: 6, marginRight: 5 }} />
          <span>{strongCooling ? '强冷散热运行中' : '服务已就绪'}</span>
        </div>
      </div>
    </aside>
  );
}
