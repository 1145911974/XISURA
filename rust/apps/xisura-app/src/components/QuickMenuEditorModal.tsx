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
 * 1:1 QuickMenuEditor.xaml:
 * 620px dark glass modal, 260px left 3×3 icon-only 61×61px preview surface,
 * 1px vertical divider, right borderless flat 48px checklist rows with dark frosted scrollbar.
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
    <div className="modal-backdrop modal-backdrop-animate" role="dialog" aria-modal="true" aria-label="编辑快捷菜单" onMouseDown={onClose}>
      <div
        className="modal-glass modal-animate"
        style={{ width: 620, padding: 22, borderRadius: 14 }}
        onMouseDown={(e) => e.stopPropagation()}
      >
        <div style={{ display: 'grid', gridTemplateColumns: '260px 1px 1fr', gap: 20, alignItems: 'stretch' }}>
          {/* Left: 预览与排序 (exact 238×238 surface, 61×61 icon-only tiles) */}
          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
            <div style={{ fontSize: 15, fontWeight: 600, color: '#fff' }}>预览与排序</div>
            <div style={{ fontSize: 12, color: 'rgba(255,255,255,0.66)', marginTop: -4 }}>拖动按钮调整快捷菜单顺序</div>
            <div style={{ fontSize: 12, color: 'rgba(255,255,255,0.62)', marginTop: -4 }}>最多选择 9 项（已选 {selected.length}/9）</div>

            <div
              ref={surfaceRef}
              style={{
                position: 'relative',
                width: 238,
                height: 238,
                margin: '10px auto 0',
                padding: 13,
                borderRadius: 12,
                background: 'rgba(10, 14, 22, 0.88)',
                border: '1px solid rgba(255,255,255,0.1)',
                display: 'grid',
                gridTemplateColumns: 'repeat(3, 61px)',
                gridTemplateRows: 'repeat(3, 61px)',
                columnGap: 14,
                rowGap: 13,
                alignContent: 'center',
                justifyContent: 'center',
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
                        width: 61,
                        height: 61,
                        borderRadius: 11,
                        border: '1px solid rgba(255,255,255,0.1)',
                        background: 'rgba(255,255,255,0.03)',
                      }}
                    />
                  );
                }
                const info = QUICK_META[key];
                const isDragging = dragKey === key;
                return (
                  <div
                    key={key}
                    title={info.label}
                    onPointerDown={(e) => handleTileDown(e, key, idx)}
                    style={{
                      width: 61,
                      height: 61,
                      borderRadius: 11,
                      border: isTarget ? '1.5px solid var(--accent)' : '1px solid rgba(var(--accent-rgb), 0.7)',
                      background: isDragging ? 'rgba(255,255,255,0.05)' : 'rgba(var(--accent-rgb), 0.24)',
                      display: 'grid',
                      placeItems: 'center',
                      cursor: 'default',
                      opacity: isDragging ? 0.3 : 1,
                      transition: 'border-color 0.14s ease, background 0.14s ease',
                    }}
                  >
                    <KineticIcon name={info.icon} size={26} active />
                  </div>
                );
              })}

              {dragKey && ghostPos && (
                <div
                  style={{
                    position: 'absolute',
                    left: ghostPos.x,
                    top: ghostPos.y,
                    width: 61,
                    height: 61,
                    borderRadius: 11,
                    border: '1.5px solid var(--accent)',
                    background: 'rgba(var(--accent-rgb), 0.44)',
                    boxShadow: '0 12px 28px rgba(0,0,0,0.72)',
                    display: 'grid',
                    placeItems: 'center',
                    pointerEvents: 'none',
                    zIndex: 10,
                  }}
                >
                  <KineticIcon name={QUICK_META[dragKey].icon} size={26} active />
                </div>
              )}
            </div>
          </div>

          <div style={{ background: 'rgba(255,255,255,0.1)' }} />

          {/* Right: 快捷功能 — flat borderless rows (ZERO box-in-box!) */}
          <div style={{ display: 'flex', flexDirection: 'column', gap: 10, minWidth: 0 }}>
            <div>
              <div style={{ fontSize: 15, fontWeight: 600, color: '#fff' }}>快捷功能</div>
              <div style={{ fontSize: 12, color: 'rgba(255,255,255,0.66)', marginTop: 4 }}>选择要显示的快捷项</div>
            </div>
            <div
              style={{
                maxHeight: 288,
                overflowY: 'auto',
                paddingRight: 6,
                display: 'flex',
                flexDirection: 'column',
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
                    className="quick-checklist-row"
                    style={{
                      opacity: disabled ? 0.42 : 1,
                      cursor: disabled ? 'not-allowed' : 'pointer',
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
                      <KineticIcon name={info.icon} size={22} active={checked} />
                    </span>
                    <span style={{ fontSize: 13.5, color: checked ? '#fff' : 'rgba(255,255,255,0.82)', fontWeight: checked ? 560 : 480 }}>
                      {info.label}
                    </span>
                  </button>
                );
              })}
            </div>
          </div>
        </div>

        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 10, marginTop: 18, paddingTop: 14, borderTop: '1px solid rgba(255,255,255,0.08)' }}>
          <button type="button" className="btn btn-sm" onClick={() => setSelected(ALL_QUICK_KEYS.slice(0, 9))}>
            恢复默认
          </button>
          <button type="button" className="btn btn-accent btn-sm" onClick={() => { onSave(selected); onClose(); }}>
            保存并关闭
          </button>
        </div>
      </div>
    </div>
  );
}
