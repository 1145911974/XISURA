import { useEffect, useRef, useState } from 'react';
import type { QuickSettingKey } from '../types/contracts';
import { KineticIcon, type KineticIconName } from './KineticIcon';

export const QUICK_META: Record<QuickSettingKey, { label: string; icon: KineticIconName }> = {
  wifi: { label: 'Wi-Fi', icon: 'wifi' },
  bluetooth: { label: '蓝牙', icon: 'bluetooth' },
  fnLock: { label: 'Fn 锁定', icon: 'fn-lock' },
  winKeyLock: { label: 'Win 锁定', icon: 'win-lock' },
  touchpad: { label: '触控板', icon: 'touchpad' },
  lidLogo: { label: 'A 面标志', icon: 'lid-logo' },
  strongCooling: { label: '强冷散热', icon: 'strong-cooling' },
  micMute: { label: '麦克风静音', icon: 'mic-mute' },
  keepAwake: { label: '防休眠', icon: 'keep-awake' },
  osdEnabled: { label: 'OSD 提示', icon: 'osd' },
  highRefresh: { label: '高刷切换', icon: 'high-refresh' },
  autoSchedule: { label: '自动调度', icon: 'auto-schedule' },
  keyboardBacklight: { label: '键盘背光', icon: 'kb-backlight' },
};

export const ALL_QUICK_KEYS: QuickSettingKey[] = Object.keys(QUICK_META) as QuickSettingKey[];

interface QuickMenuEditorModalProps {
  visibleKeys: QuickSettingKey[];
  onSave: (next: QuickSettingKey[]) => void;
  onClose: () => void;
}

/**
 * Interactive 3x3 preview & checklist modal with custom dark-glass checkboxes,
 * sleek translucent scrollbar (zero white native chrome), and cursor-offset-preserving drag.
 */
export function QuickMenuEditorModal({ visibleKeys, onSave, onClose }: QuickMenuEditorModalProps) {
  const [selected, setSelected] = useState<QuickSettingKey[]>(visibleKeys);
  const [dragKey, setDragKey] = useState<QuickSettingKey | null>(null);
  const [dropIdx, setDropIdx] = useState<number | null>(null);
  const [ghostPos, setGhostPos] = useState<{ x: number; y: number } | null>(null);
  const grabOffset = useRef<{ dx: number; dy: number }>({ dx: 0, dy: 0 });
  const surfaceRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onClose();
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [onClose]);

  const toggleKey = (key: QuickSettingKey) => {
    setSelected((prev) => {
      if (prev.includes(key)) return prev.filter((k) => k !== key);
      if (prev.length >= 9) return prev;
      return [...prev, key];
    });
  };

  const handleTileDown = (e: React.PointerEvent<HTMLDivElement>, key: QuickSettingKey, idx: number) => {
    const tileRect = e.currentTarget.getBoundingClientRect();
    const surfaceRect = surfaceRef.current?.getBoundingClientRect();
    if (!surfaceRect) return;
    grabOffset.current = { dx: e.clientX - tileRect.left, dy: e.clientY - tileRect.top };
    setDragKey(key);
    setDropIdx(idx);
    setGhostPos({ x: tileRect.left - surfaceRect.left, y: tileRect.top - surfaceRect.top });
    e.currentTarget.setPointerCapture(e.pointerId);
  };

  const handlePointerMove = (e: React.PointerEvent<HTMLDivElement>) => {
    if (!dragKey || !surfaceRef.current) return;
    const rect = surfaceRef.current.getBoundingClientRect();
    setGhostPos({
      x: e.clientX - rect.left - grabOffset.current.dx,
      y: e.clientY - rect.top - grabOffset.current.dy,
    });
    const relX = Math.max(0, Math.min(rect.width - 1, e.clientX - rect.left));
    const relY = Math.max(0, Math.min(rect.height - 1, e.clientY - rect.top));
    const col = Math.min(2, Math.floor((relX / rect.width) * 3));
    const row = Math.min(2, Math.floor((relY / rect.height) * 3));
    setDropIdx(Math.min(selected.length - 1, row * 3 + col));
  };

  const handlePointerUp = () => {
    if (dragKey && dropIdx != null) {
      setSelected((prev) => {
        const from = prev.indexOf(dragKey);
        if (from === -1 || from === dropIdx) return prev;
        const next = [...prev];
        const [moved] = next.splice(from, 1);
        next.splice(dropIdx, 0, moved);
        return next;
      });
    }
    setDragKey(null);
    setDropIdx(null);
    setGhostPos(null);
  };

  return (
    <div className="modal-backdrop" role="dialog" aria-modal="true" aria-label="自定义快捷菜单" onMouseDown={onClose}>
      <div className="modal-glass" onMouseDown={(e) => e.stopPropagation()}>
        <div className="card-head" style={{ marginBottom: 18 }}>
          <div>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10 }}>
              <h3 className="card-title" style={{ fontSize: 18, fontWeight: 680 }}>自定义快捷菜单</h3>
              <span className="badge accent">已选 {selected.length} / 9</span>
            </div>
            <div className="card-hint" style={{ marginTop: 4 }}>
              拖动左侧九宫格磁贴可自由排序，右侧勾选控制显示项（最多 9 项）
            </div>
          </div>
          <button type="button" className="btn btn-sm" onClick={onClose}>关闭</button>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: '306px 1px 1fr', gap: 22, alignItems: 'stretch' }}>
          {/* Left: Enlarged 3x3 Preview with offset-preserving ghost */}
          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <span style={{ fontSize: 12.5, fontWeight: 600, color: 'var(--text-secondary)' }}>预览与排序</span>
              <span className="badge" style={{ height: 20, fontSize: 10.5 }}>按住拖动排序</span>
            </div>
            <div
              ref={surfaceRef}
              className="well"
              style={{
                position: 'relative',
                display: 'grid',
                gridTemplateColumns: 'repeat(3, 1fr)',
                gridTemplateRows: 'repeat(3, 86px)',
                gap: 10,
                padding: 14,
                userSelect: 'none',
                touchAction: 'none',
              }}
              onPointerMove={handlePointerMove}
              onPointerUp={handlePointerUp}
              onPointerCancel={handlePointerUp}
            >
              {Array.from({ length: 9 }).map((_, idx) => {
                const key = selected[idx];
                const isTarget = dragKey && dropIdx === idx;
                if (!key) {
                  return (
                    <div
                      key={`empty-${idx}`}
                      style={{
                        borderRadius: 12,
                        border: '1px dashed rgba(255,255,255,0.12)',
                        background: 'rgba(255,255,255,0.02)',
                      }}
                    />
                  );
                }
                const info = QUICK_META[key];
                const isDragging = dragKey === key;
                return (
                  <div
                    key={key}
                    onPointerDown={(e) => handleTileDown(e, key, idx)}
                    style={{
                      borderRadius: 12,
                      border: isTarget ? '1.5px solid var(--accent)' : '1px solid rgba(var(--accent-rgb), 0.28)',
                      background: isDragging ? 'rgba(255,255,255,0.04)' : 'linear-gradient(155deg, rgba(var(--accent-rgb), 0.20), rgba(var(--accent-rgb), 0.08))',
                      boxShadow: isDragging ? 'none' : 'inset 0 1px 0 rgba(255,255,255,0.12)',
                      display: 'flex',
                      flexDirection: 'column',
                      alignItems: 'center',
                      justifyContent: 'center',
                      gap: 7,
                      cursor: 'grab',
                      opacity: isDragging ? 0.32 : 1,
                      transition: 'border-color 0.16s ease, background 0.16s ease',
                    }}
                  >
                    <KineticIcon name={info.icon} size={24} active />
                    <span style={{ fontSize: 11.5, fontWeight: 550, color: '#fff', whiteSpace: 'nowrap' }}>{info.label}</span>
                  </div>
                );
              })}

              {dragKey && ghostPos && (
                <div
                  style={{
                    position: 'absolute',
                    left: ghostPos.x,
                    top: ghostPos.y,
                    width: 86,
                    height: 86,
                    borderRadius: 12,
                    border: '1.5px solid var(--accent)',
                    background: 'rgba(var(--accent-rgb), 0.38)',
                    boxShadow: '0 16px 36px rgba(0,0,0,0.72)',
                    display: 'flex',
                    flexDirection: 'column',
                    alignItems: 'center',
                    justifyContent: 'center',
                    gap: 7,
                    pointerEvents: 'none',
                    zIndex: 10,
                  }}
                >
                  <KineticIcon name={QUICK_META[dragKey].icon} size={24} active />
                  <span style={{ fontSize: 11.5, fontWeight: 600, color: '#fff' }}>{QUICK_META[dragKey].label}</span>
                </div>
              )}
            </div>
          </div>

          <div style={{ width: 1, background: 'rgba(255,255,255,0.09)' }} />

          {/* Right: Sleek Dark Checklist with Custom Glass Checkboxes */}
          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <span style={{ fontSize: 12.5, fontWeight: 600, color: 'var(--text-secondary)' }}>全部快捷功能</span>
              <span className="card-hint">共 {ALL_QUICK_KEYS.length} 项</span>
            </div>
            <div
              className="well"
              style={{
                maxHeight: 306,
                overflowY: 'auto',
                padding: '8px 10px 8px 8px',
                display: 'flex',
                flexDirection: 'column',
                gap: 6,
              }}
            >
              {ALL_QUICK_KEYS.map((key) => {
                const checked = selected.includes(key);
                const disabled = !checked && selected.length >= 9;
                const info = QUICK_META[key];
                return (
                  <button
                    key={key}
                    type="button"
                    role="checkbox"
                    aria-checked={checked}
                    disabled={disabled}
                    onClick={() => toggleKey(key)}
                    style={{
                      width: '100%',
                      height: 44,
                      flexShrink: 0,
                      display: 'grid',
                      gridTemplateColumns: '22px 26px 1fr auto',
                      alignItems: 'center',
                      gap: 11,
                      padding: '0 12px',
                      borderRadius: 10,
                      background: checked
                        ? 'linear-gradient(90deg, rgba(var(--accent-rgb), 0.18), rgba(var(--accent-rgb), 0.08))'
                        : 'rgba(255,255,255,0.03)',
                      border: `1px solid ${checked ? 'rgba(var(--accent-rgb), 0.42)' : 'rgba(255,255,255,0.07)'}`,
                      cursor: disabled ? 'not-allowed' : 'pointer',
                      opacity: disabled ? 0.44 : 1,
                      textAlign: 'left',
                      transition: 'background 0.16s ease, border-color 0.16s ease',
                    }}
                  >
                    <span className={`xis-checkbox ${checked ? 'checked' : ''} ${disabled ? 'disabled' : ''}`}>
                      {checked && (
                        <svg width="12" height="12" viewBox="0 0 12 12" fill="none">
                          <path d="M2.2 6.2L4.8 8.8L9.8 3.4" stroke="#ffffff" strokeWidth="2.1" strokeLinecap="round" strokeLinejoin="round" />
                        </svg>
                      )}
                    </span>
                    <span style={{ display: 'inline-flex', alignItems: 'center', justifyContent: 'center' }}>
                      <KineticIcon name={info.icon} size={20} active={checked} />
                    </span>
                    <span style={{ fontSize: 13.5, fontWeight: checked ? 580 : 500, lineHeight: 1, color: checked ? '#fff' : 'var(--text-secondary)' }}>
                      {info.label}
                    </span>
                    {checked && (
                      <span className="card-hint tabular" style={{ fontSize: 10.5 }}>
                        #{selected.indexOf(key) + 1}
                      </span>
                    )}
                  </button>
                );
              })}
            </div>
          </div>
        </div>

        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 10, marginTop: 20 }}>
          <button type="button" className="btn" onClick={() => setSelected(ALL_QUICK_KEYS.slice(0, 9))}>
            恢复默认 9 项
          </button>
          <button type="button" className="btn btn-accent" onClick={() => { onSave(selected); onClose(); }}>
            保存布局
          </button>
        </div>
      </div>
    </div>
  );
}
