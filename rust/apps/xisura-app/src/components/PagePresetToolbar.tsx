import { useEffect, useRef, useState } from 'react';
import { MODE_META, type ModePreset, type PresetCatalogState } from '../types/contracts';

interface PagePresetToolbarProps {
  activePreset: ModePreset;
  presetCatalog: PresetCatalogState;
  subtitle?: string;
  onApplyPreset: (preset: ModePreset) => void;
  onSaveCurrent: () => void;
  onRestoreRecommended?: () => void;
}

export function PagePresetToolbar({
  activePreset,
  presetCatalog,
  subtitle = '跟随模式切换',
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
    <div className="preset-toolbar" ref={wrapRef}>
      <div className="preset-toolbar-meta">
        <div>当前生效 · <strong style={{ color: 'var(--text-primary)' }}>{activePreset.name}</strong></div>
        <div>{subtitle}</div>
      </div>

      <button
        type="button"
        className="btn"
        aria-expanded={openMenu === 'presets'}
        onClick={() => setOpenMenu((m) => (m === 'presets' ? 'none' : 'presets'))}
      >
        <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round">
          <path d="M14 3H7a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8z" />
          <path d="M14 3v5h5" />
        </svg>
        使用预设
        <svg width="11" height="11" viewBox="0 0 12 12" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round">
          <path d="M2.5 4.5L6 8L9.5 4.5" />
        </svg>
      </button>

      <button type="button" className="btn btn-accent" onClick={onSaveCurrent}>
        保存预设
      </button>

      <button
        type="button"
        className="btn"
        aria-label="更多预设操作"
        style={{ width: 32, padding: 0 }}
        onClick={() => setOpenMenu((m) => (m === 'more' ? 'none' : 'more'))}
      >
        ···
      </button>

      {openMenu === 'presets' && (
        <div className="preset-dropdown" role="menu">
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
                  <span style={{ fontSize: 12, fontWeight: isCur ? 620 : 500 }}>{preset.name}</span>
                </span>
                <span className="card-hint">{meta.label}</span>
              </button>
            );
          })}
        </div>
      )}

      {openMenu === 'more' && (
        <div className="preset-dropdown" style={{ width: 196 }} role="menu">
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
