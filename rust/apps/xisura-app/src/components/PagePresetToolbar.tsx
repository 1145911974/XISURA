import { useEffect, useRef, useState } from 'react';
import { MorphIcon } from 'morphicons/react';
import { ChevronDown, FileText, MoreHorizontal } from 'lucide';
import {
  MODE_META,
  type ControlModeId,
  type ModePreset,
  type PresetCatalogState,
} from '../types/contracts';
import { KineticIcon, type KineticIconName } from './KineticIcon';

interface PagePresetToolbarProps {
  activePreset: ModePreset;
  presetCatalog: PresetCatalogState;
  subtitle?: string;
  isDirty?: boolean;
  onApplyPreset: (preset: ModePreset) => void;
  onSaveCurrent: () => void;
  onRestoreRecommended?: () => void;
}

const MODE_ORDER: Array<{ id: ControlModeId; label: string; icon: KineticIconName }> = [
  { id: 'office', label: '办公模式', icon: 'mode-office' },
  { id: 'gaming', label: '游戏模式', icon: 'mode-gaming' },
  { id: 'turbo', label: '狂飙模式', icon: 'mode-turbo' },
  { id: 'custom1', label: '自定义 1', icon: 'mode-custom1' },
  { id: 'custom2', label: '自定义 2', icon: 'mode-custom2' },
  { id: 'custom3', label: '自定义 3', icon: 'mode-custom3' },
];

function catalogKey(mode: ControlModeId, slot: number): string {
  return `${mode[0].toUpperCase()}${mode.slice(1)}:${slot}`;
}

function fanModeLabel(mode: ModePreset['fan']['mode']): string {
  switch (mode) {
    case 'curve':
      return '曲线';
    case 'fixed':
      return '固定';
    case 'strongCooling':
      return '强冷';
    default:
      return 'EC 自动';
  }
}

/**
 * 1:1 C++终版 PagePresetToolbar.xaml + ModePresetPicker.xaml:
 * Right-aligned 52px pill buttons ([📄 使用预设 ⌄], optional [保存预设] when dirty, [···])
 * with ContextText underneath, plus the 600×386 two-column preset picker popover
 * (left: 6 modes, right: 3 tall preset slot cards with parameter summary & 正在使用 badge).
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
  const initialOpen =
    typeof window !== 'undefined' &&
    new URLSearchParams(window.location.search).get('openPresetPicker') === '1'
      ? 'presets'
      : 'none';
  const [openMenu, setOpenMenu] = useState<'none' | 'presets' | 'more'>(initialOpen);
  const [browsingMode, setBrowsingMode] = useState<ControlModeId>(activePreset.key.mode);
  const wrapRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (openMenu === 'none') return;
    const onDown = (e: MouseEvent) => {
      if (wrapRef.current && !wrapRef.current.contains(e.target as Node)) {
        setOpenMenu('none');
      }
    };
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') setOpenMenu('none');
    };
    window.addEventListener('mousedown', onDown);
    window.addEventListener('keydown', onKey);
    return () => {
      window.removeEventListener('mousedown', onDown);
      window.removeEventListener('keydown', onKey);
    };
  }, [openMenu]);

  const togglePresets = () => {
    setOpenMenu((prev) => {
      if (prev === 'presets') return 'none';
      setBrowsingMode(activePreset.key.mode);
      return 'presets';
    });
  };

  const browsingMeta = MODE_META[browsingMode];

  return (
    <div ref={wrapRef} style={{ position: 'relative', display: 'flex', flexDirection: 'column', alignItems: 'flex-end' }}>
      <div style={{ display: 'flex', alignItems: 'center', gap: 10, height: 52 }}>
        <button
          type="button"
          className="btn preset-pill-v2"
          aria-expanded={openMenu === 'presets'}
          onClick={togglePresets}
          style={{
            height: 52,
            padding: '0 18px',
            borderRadius: 12,
            fontSize: 15,
            fontWeight: 600,
            gap: 10,
            background: openMenu === 'presets' ? 'rgba(26, 32, 46, 0.88)' : 'rgba(14, 18, 28, 0.72)',
            borderColor: openMenu === 'presets' ? 'rgba(var(--accent-rgb), 0.55)' : 'rgba(255,255,255,0.2)',
            cursor: 'default',
          }}
        >
          <MorphIcon icon={FileText} size={17} color="#F1F5F9" strokeWidth={1.85} reducedMotion="user" />
          <span>使用预设</span>
          <span
            style={{
              display: 'inline-flex',
              transform: openMenu === 'presets' ? 'rotate(180deg)' : 'none',
              transition: 'transform 0.2s cubic-bezier(0.22, 1, 0.36, 1)',
            }}
          >
            <MorphIcon icon={ChevronDown} size={14} color="rgba(229,233,240,0.82)" strokeWidth={1.9} reducedMotion="user" />
          </span>
        </button>

        {isDirty && (
          <button
            type="button"
            className="btn btn-accent"
            style={{ height: 52, padding: '0 20px', borderRadius: 12, fontSize: 15, fontWeight: 600, cursor: 'default' }}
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
            background: openMenu === 'more' ? 'rgba(26, 32, 46, 0.88)' : 'rgba(14, 18, 28, 0.72)',
            borderColor: openMenu === 'more' ? 'rgba(255,255,255,0.34)' : 'rgba(255,255,255,0.2)',
            cursor: 'default',
          }}
          onClick={() => setOpenMenu((m) => (m === 'more' ? 'none' : 'more'))}
        >
          <MorphIcon icon={MoreHorizontal} size={19} color="#F1F5F9" strokeWidth={2} reducedMotion="user" />
        </button>
      </div>

      <div style={{ marginTop: 8, marginRight: 4, fontSize: 13, color: 'rgba(229,233,240,0.72)', textAlign: 'right' }}>
        当前使用：{MODE_META[activePreset.key.mode].label} · {activePreset.name} &nbsp;｜&nbsp; {subtitle}
      </div>

      {openMenu === 'presets' && (
        <div
          className="preset-picker-surface popover-animate"
          role="dialog"
          aria-label="选择模式与预设"
          style={{ top: 58, right: 0 }}
        >
          <div style={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
            <div style={{ fontSize: 19, fontWeight: 600, color: '#F8FBFF', lineHeight: 1.2 }}>选择模式与预设</div>
            <div style={{ fontSize: 12.5, color: 'rgba(229,233,240,0.62)' }}>6 个模式 · 每个模式 3 个预设</div>
          </div>

          <div
            style={{
              display: 'grid',
              gridTemplateColumns: '186px 1px 1fr',
              columnGap: 16,
              marginTop: 14,
              alignItems: 'stretch',
            }}
          >
            {/* Left column: 6 modes */}
            <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
              {MODE_ORDER.map((m) => {
                const isBrowsing = browsingMode === m.id;
                const isActiveMode = activePreset.key.mode === m.id;
                const mMeta = MODE_META[m.id];
                return (
                  <button
                    key={m.id}
                    type="button"
                    className={`preset-mode-row ${isBrowsing ? 'is-selected' : ''}`}
                    onClick={() => setBrowsingMode(m.id)}
                    style={{
                      background: isBrowsing ? `rgba(${mMeta.rgb}, 0.18)` : undefined,
                      borderColor: isBrowsing ? `rgba(${mMeta.rgb}, 0.56)` : undefined,
                    }}
                  >
                    <span style={{ display: 'inline-flex', alignItems: 'center', gap: 11 }}>
                      <KineticIcon
                        name={m.icon}
                        size={17}
                        active={isBrowsing}
                        colorOverride={isBrowsing ? '#FFFFFF' : 'rgba(229,233,240,0.78)'}
                      />
                      <span style={{ fontSize: 14, fontWeight: isBrowsing ? 620 : 500, color: isBrowsing ? '#FFFFFF' : 'rgba(241,245,249,0.88)' }}>
                        {m.label}
                      </span>
                    </span>
                    {isActiveMode && (
                      <span
                        aria-hidden="true"
                        style={{
                          width: 7,
                          height: 7,
                          borderRadius: '50%',
                          background: mMeta.accent,
                          boxShadow: `0 0 8px ${mMeta.accent}`,
                        }}
                      />
                    )}
                  </button>
                );
              })}
            </div>

            <div style={{ width: 1, background: 'rgba(255,255,255,0.14)' }} />

            {/* Right column: 3 tall preset cards for browsingMode */}
            <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              {[1, 2, 3].map((slot) => {
                const preset = presetCatalog.presets[catalogKey(browsingMode, slot)];
                const isUsing = activePreset.key.mode === browsingMode && activePreset.key.slot === slot;
                const displayName = preset?.name ?? `预设 ${slot}`;
                const summary = preset
                  ? `${preset.cpu.tempLimitC}°C · ${preset.cpu.splWatts}W · GPU ${preset.gpu.powerLimitW}W · ${fanModeLabel(preset.fan.mode)}`
                  : '尚未配置参数';
                return (
                  <button
                    key={slot}
                    type="button"
                    disabled={!preset}
                    className={`preset-slot-card ${isUsing ? 'is-using' : ''}`}
                    onClick={() => {
                      if (!preset) return;
                      onApplyPreset(preset);
                      setOpenMenu('none');
                    }}
                    style={{
                      background: isUsing ? `rgba(${browsingMeta.rgb}, 0.16)` : undefined,
                      borderColor: isUsing ? `rgba(${browsingMeta.rgb}, 0.56)` : undefined,
                      opacity: preset ? 1 : 0.55,
                    }}
                  >
                    <span
                      style={{
                        width: 20,
                        height: 20,
                        borderRadius: '50%',
                        border: `2px solid ${isUsing ? browsingMeta.accent : 'rgba(255,255,255,0.52)'}`,
                        display: 'grid',
                        placeItems: 'center',
                        flexShrink: 0,
                      }}
                    >
                      {isUsing && (
                        <span
                          style={{
                            width: 10,
                            height: 10,
                            borderRadius: '50%',
                            background: browsingMeta.accent,
                            boxShadow: `0 0 8px rgba(${browsingMeta.rgb}, 0.6)`,
                          }}
                        />
                      )}
                    </span>

                    <div style={{ flex: 1, minWidth: 0, display: 'flex', flexDirection: 'column', gap: 4, textAlign: 'left' }}>
                      <div style={{ display: 'flex', alignItems: 'baseline', gap: 8, minWidth: 0 }}>
                        <span
                          style={{
                            fontSize: 15.5,
                            fontWeight: 600,
                            color: '#F8FBFF',
                            whiteSpace: 'nowrap',
                            overflow: 'hidden',
                            textOverflow: 'ellipsis',
                          }}
                        >
                          {displayName}
                        </span>
                        <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.52)', flexShrink: 0 }}>预设 {slot}</span>
                      </div>
                      <span
                        className="tabular"
                        style={{
                          fontSize: 12,
                          color: 'rgba(229,233,240,0.68)',
                          whiteSpace: 'nowrap',
                          overflow: 'hidden',
                          textOverflow: 'ellipsis',
                        }}
                      >
                        {summary}
                      </span>
                    </div>

                    {isUsing && (
                      <span
                        style={{
                          padding: '4px 10px',
                          borderRadius: 12,
                          background: 'rgba(32, 138, 85, 0.88)',
                          color: '#FFFFFF',
                          fontSize: 11,
                          fontWeight: 600,
                          flexShrink: 0,
                          whiteSpace: 'nowrap',
                        }}
                      >
                        正在使用
                      </span>
                    )}
                  </button>
                );
              })}
            </div>
          </div>
        </div>
      )}

      {openMenu === 'more' && (
        <div className="preset-dropdown popover-animate" style={{ top: 58, right: 0, width: 204 }} role="menu">
          <button
            type="button"
            role="menuitem"
            className="preset-item"
            style={{ cursor: 'default' }}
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
              style={{ cursor: 'default' }}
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
            style={{ cursor: 'default' }}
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
