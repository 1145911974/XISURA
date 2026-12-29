import { useEffect, useRef, useState } from 'react';
import { MODE_META, type ModePreset, type PresetCatalogState } from '../types/contracts';

interface PagePresetToolbarProps {
  activePreset: ModePreset;
  presetCatalog: PresetCatalogState;
  subtitle?: string;
  isDirty?: boolean;
  onApplyPreset: (preset: ModePreset) => void;
  onSaveCurrent: () => void;
  onRestoreRecommended?: () => void;
}

/**
 * 1:1 PagePresetToolbar.xaml:
 * Right-aligned 52px pill buttons ([📄 使用预设 ⌄], optional [保存预设] when dirty, [···])
 * with compact ContextText line directly underneath.
 */
export function PagePresetToolbar({
  activePreset,
  presetCatalog,
  subtitle = '不随模式切换',
  isDirty = false,
  onApplyPreset,
  onSaveCurrent,
  onRestoreRecommended,
}: PagePresetToolbarProps) {
  const [openMenu, setOpenMenu] = useState<'none' | 'presets' | 'more'>('none');
  const wrapRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (openMenu === 'none') return;
    const onDown = (e: MouseEvent) => {
      if (wrapRef.current && !wrapRef.current.contains(e.target as Node)) {
        setOpenMenu('none');
      }
    };
    window.addEventListener('mousedown', onDown);
    return () => window.removeEventListener('mousedown', onDown);
  }, [openMenu]);

  const entries = Object.entries(presetCatalog.presets);

  return (
    <div ref={wrapRef} style={{ position: 'relative', display: 'flex', flexDirection: 'column', alignItems: 'flex-end' }}>
      <div style={{ display: 'flex', alignItems: 'center', gap: 10, height: 52 }}>
        <button
          type="button"
          className="btn preset-pill-v2"
          aria-expanded={openMenu === 'presets'}
          onClick={() => setOpenMenu((m) => (m === 'presets' ? 'none' : 'presets'))}
          style={{
            height: 52,
            padding: '0 18px',
            borderRadius: 12,
            fontSize: 15,
            fontWeight: 600,
            gap: 10,
            background: 'rgba(14, 18, 28, 0.72)',
            borderColor: 'rgba(255,255,255,0.2)',
          }}
        >
          <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round">
            <path d="M14 3H7a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8z" />
            <path d="M14 3v5h5" />
          </svg>
          使用预设
          <svg width="12" height="12" viewBox="0 0 12 12" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round">
            <path d="M2.5 4.5L6 8L9.5 4.5" />
          </svg>
        </button>

        {isDirty && (
          <button
            type="button"
            className="btn btn-accent"
            style={{ height: 52, padding: '0 20px', borderRadius: 12, fontSize: 15, fontWeight: 600 }}
            onClick={onSaveCurrent}
          >
            保存预设
          </button>
        )}

        <button
          type="button"
          className="btn"
          aria-label="更多预设操作"
          style={{
            width: 52,
            height: 52,
            padding: 0,
            borderRadius: 12,
            fontSize: 18,
            letterSpacing: 1,
            background: 'rgba(14, 18, 28, 0.72)',
            borderColor: 'rgba(255,255,255,0.2)',
          }}
          onClick={() => setOpenMenu((m) => (m === 'more' ? 'none' : 'more'))}
        >
          ···
        </button>
      </div>

      <div style={{ marginTop: 8, marginRight: 4, fontSize: 13, color: 'rgba(229,233,240,0.72)', textAlign: 'right' }}>
        {activePreset.name} · 手动设置 &nbsp;|&nbsp; {subtitle}
      </div>

      {openMenu === 'presets' && (
        <div className="preset-dropdown popover-animate" style={{ top: 58, right: 62 }} role="menu">
          {entries.map(([key, preset]) => {
            const isCur = preset.key.mode === activePreset.key.mode && preset.key.slot === activePreset.key.slot;
            const meta = MODE_META[preset.key.mode];
            return (
              <button
                key={key}
                type="button"
                role="menuitem"
                className={`preset-item ${isCur ? 'active' : ''}`}
                onClick={() => {
                  onApplyPreset(preset);
                  setOpenMenu('none');
                }}
              >
                <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                  <span style={{ width: 8, height: 8, borderRadius: '50%', background: meta.accent, boxShadow: `0 0 8px ${meta.accent}` }} />
                  <span style={{ fontSize: 13, fontWeight: isCur ? 620 : 500 }}>{preset.name}</span>
                </span>
                <span className="card-hint">{meta.label}</span>
              </button>
            );
          })}
        </div>
      )}

      {openMenu === 'more' && (
        <div className="preset-dropdown popover-animate" style={{ top: 58, right: 0, width: 204 }} role="menu">
          <button
            type="button"
            role="menuitem"
            className="preset-item"
            onClick={() => {
              onSaveCurrent();
              setOpenMenu('none');
            }}
          >
            <span>保存当前参数到预设</span>
          </button>
          {onRestoreRecommended && (
            <button
              type="button"
              role="menuitem"
              className="preset-item"
              onClick={() => {
                onRestoreRecommended();
                setOpenMenu('none');
              }}
            >
              <span>恢复当前模式推荐值</span>
            </button>
          )}
          <button
            type="button"
            role="menuitem"
            className="preset-item"
            onClick={() => {
              onApplyPreset(activePreset);
              setOpenMenu('none');
            }}
          >
            <span>放弃未保存微调</span>
          </button>
        </div>
      )}
    </div>
  );
}
