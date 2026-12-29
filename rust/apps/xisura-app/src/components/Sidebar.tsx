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

/**
 * 1:1 HomeSidebar.xaml (292 × 1045 exact canvas coordinates):
 * - SidebarQuip at (30, 18) 232×74
 * - 7 Nav rows starting at top=106, each 292×74, 28px icon at margin-left 44, 20px centered label
 * - 快捷菜单 header at (36, 738) 220×32
 * - QuickSettingsGrid 3×3 of 61×61px tiles at (36, 790) 220×214 (row-gap 12, col-gap 15)
 */
export function Sidebar({
  activePage,
  onSelect,
  strongCooling,
  quickSettings,
  visibleQuickKeys,
  onToggleQuick,
  onOpenQuickEditor,
}: SidebarProps) {
  const activeIdx = Math.max(0, NAV_ITEMS.findIndex((item) => item.id === activePage));

  return (
    <aside className="sidebar-stage-v174" aria-label="主导航">
      {/* SidebarQuip (left=30, top=18, 232×74) */}
      <div
        style={{
          position: 'absolute',
          left: 30,
          top: 18,
          width: 232,
          height: 74,
          display: 'flex',
          flexDirection: 'column',
          alignItems: 'center',
          justifyContent: 'center',
        }}
        title="Have you tried turning it off and on again?"
      >
        <img
          src="./Brand/SidebarQuip.svg"
          alt="Have you tried turning it off and on again?"
          style={{ width: 232, height: 72, objectFit: 'contain', display: 'block', opacity: 0.94 }}
        />
        <svg
          viewBox="0 0 105 10"
          style={{ position: 'absolute', bottom: 2, left: '50%', transform: 'translateX(-50%)', width: 105, height: 10, opacity: 0.85 }}
          aria-hidden="true"
        >
          <path
            d="M 1,4 C 23,0 59,8 97,2 M 56,9 Q 77,6 102,8"
            fill="none"
            stroke="var(--accent)"
            strokeWidth="1.8"
            strokeLinecap="round"
          />
        </svg>
      </div>

      {/* Sliding Selection Indicator (top=106, 292×74) */}
      <div
        className="nav-indicator-v174"
        style={{ transform: `translateY(${activeIdx * 74}px)` }}
        aria-hidden="true"
      >
        <div className="nav-indicator-bar" />
        <svg className="nav-indicator-chevron" width="8" height="12" viewBox="0 0 8 12" fill="none">
          <path d="M1.5 1.5L6 6L1.5 10.5" stroke="var(--accent)" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" />
        </svg>
      </div>

      {/* 7 Navigation Buttons (top=106, each 292×74) */}
      <nav style={{ position: 'absolute', left: 0, top: 106, width: 292, zIndex: 2 }}>
        {NAV_ITEMS.map((item) => {
          const isActive = activePage === item.id;
          return (
            <button
              key={item.id}
              type="button"
              className={`nav-btn-v174 ${isActive ? 'active' : ''}`}
              aria-current={isActive ? 'page' : undefined}
              title={`${item.label} (${item.shortcut})`}
              onClick={() => onSelect(item.id)}
            >
              <span
                style={{
                  position: 'absolute',
                  left: 44,
                  top: '50%',
                  transform: 'translateY(-50%)',
                  width: 28,
                  height: 28,
                  display: 'grid',
                  placeItems: 'center',
                }}
              >
                <KineticIcon name={item.icon} size={28} active={isActive} />
              </span>
              <span
                style={{
                  fontSize: 20,
                  fontWeight: isActive ? 600 : 500,
                  color: isActive ? '#FFFFFF' : 'rgba(255,255,255,0.72)',
                  lineHeight: '26px',
                  transition: 'color 0.2s ease',
                }}
              >
                {item.label}
              </span>
              <span className="nav-shortcut-pill" aria-hidden="true">{item.shortcut}</span>
            </button>
          );
        })}
      </nav>

      {/* 快捷菜单 Header (left=36, top=738, 220×32) */}
      <div
        style={{
          position: 'absolute',
          left: 36,
          top: 738,
          width: 220,
          height: 32,
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
        }}
      >
        <span style={{ fontSize: 16, fontWeight: 600, color: '#FFFFFF' }}>快捷菜单</span>
        <button
          type="button"
          onClick={onOpenQuickEditor}
          title="编辑快捷菜单"
          aria-label="编辑快捷菜单"
          className="sidebar-edit-btn-v174"
        >
          <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round">
            <path d="M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7" />
            <path d="M18.5 2.5a2.12 2.12 0 0 1 3 3L12 15l-4 1 1-4 9.5-9.5z" />
          </svg>
        </button>
      </div>

      {/* QuickSettingsGrid 3×3 (left=36, top=790, 220×214, tiles 61×61, row-gap 12, col-gap 15) */}
      <div
        style={{
          position: 'absolute',
          left: 36,
          top: 790,
          width: 220,
          height: 214,
          display: 'grid',
          gridTemplateColumns: 'repeat(3, 61px)',
          gridTemplateRows: 'repeat(3, 61px)',
          columnGap: 15,
          rowGap: 12,
        }}
      >
        {visibleQuickKeys.slice(0, 9).map((key) => {
          const info = QUICK_META[key];
          const isOn = !!quickSettings.values[key] || (key === 'strongCooling' && strongCooling);
          return (
            <button
              key={key}
              type="button"
              className={`qtile-v174 ${isOn ? 'active' : ''}`}
              title={`${info.label}${isOn ? ' · 已开启' : ' · 未开启'}`}
              aria-label={info.label}
              aria-pressed={isOn}
              onClick={() => onToggleQuick(key)}
            >
              <KineticIcon name={info.icon} size={26} active={isOn} />
            </button>
          );
        })}
      </div>
    </aside>
  );
}
