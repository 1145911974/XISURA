import { useEffect, useMemo, useRef, useState } from 'react';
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

  const displayOrder = useMemo(() => {
    if (!dragKey || dropIdx == null) return selected;
    const from = selected.indexOf(dragKey);
    if (from === -1) return selected;
    const target = Math.max(0, Math.min(selected.length - 1, dropIdx));
    if (from === target) return selected;
    const next = [...selected];
    const [moved] = next.splice(from, 1);
    next.splice(target, 0, moved);
    return next;
  }, [selected, dragKey, dropIdx]);

  const handleTileDown = (e: React.PointerEvent<HTMLDivElement>, key: QuickSettingKey, visualIdx: number) => {
    const tileRect = e.currentTarget.getBoundingClientRect();
    const surfaceRect = surfaceRef.current?.getBoundingClientRect();
    if (!surfaceRect) return;
    grabOffset.current = { dx: e.clientX - tileRect.left, dy: e.clientY - tileRect.top };
    setDragKey(key);
    setDropIdx(visualIdx);
    setGhostPos({ x: tileRect.left - surfaceRect.left, y: tileRect.top - surfaceRect.top });
    surfaceRef.current?.setPointerCapture(e.pointerId);
  };

  const handlePointerMove = (e: React.PointerEvent<HTMLDivElement>) => {
    if (!dragKey || !surfaceRef.current) return;
    const rect = surfaceRef.current.getBoundingClientRect();
    const gx = e.clientX - rect.left - grabOffset.current.dx;
    const gy = e.clientY - rect.top - grabOffset.current.dy;
    setGhostPos({ x: gx, y: gy });
    const cx = Math.max(0, Math.min(rect.width - 1, gx + 30.5));
    const cy = Math.max(0, Math.min(rect.height - 1, gy + 30.5));
    const col = Math.max(0, Math.min(2, Math.floor(cx / 75)));
    const row = Math.max(0, Math.min(2, Math.floor(cy / 74)));
    setDropIdx(Math.min(Math.max(0, selected.length - 1), row * 3 + col));
  };

  const handlePointerUp = () => {
    if (dragKey && dropIdx != null) {
      setSelected(displayOrder);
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
              style={{
                width: 238,
                height: 238,
                margin: '10px auto 0',
                padding: 13,
                borderRadius: 12,
                background: 'rgba(10, 14, 22, 0.88)',
                border: '1px solid rgba(255,255,255,0.1)',
                boxSizing: 'border-box',
                userSelect: 'none',
                touchAction: 'none',
              }}
            >
              <div
                ref={surfaceRef}
                style={{
                  position: 'relative',
                  width: 211,
                  height: 209,
                  touchAction: 'none',
                }}
                onPointerMove={handlePointerMove}
                onPointerUp={handlePointerUp}
                onPointerCancel={handlePointerUp}
              >
                {/* Static slot outlines + live landing gap highlight */}
                {Array.from({ length: 9 }).map((_, idx) => {
                  const sx = (idx % 3) * 75;
                  const sy = Math.floor(idx / 3) * 74;
                  const isGap = dragKey != null && dropIdx === idx;
                  return (
                    <div
                      key={`slot-${idx}`}
                      style={{
                        position: 'absolute',
                        top: 0,
                        left: 0,
                        width: 61,
                        height: 61,
                        borderRadius: 11,
                        border: isGap ? '1.5px dashed var(--accent)' : '1px solid rgba(255,255,255,0.08)',
                        background: isGap ? 'rgba(var(--accent-rgb), 0.14)' : 'rgba(255,255,255,0.025)',
                        transform: `translate3d(${sx}px, ${sy}px, 0)`,
                        transition: 'border-color 140ms ease, background 140ms ease',
                        boxSizing: 'border-box',
                      }}
                    />
                  );
                })}

                {/* Active tiles in fixed canonical DOM order for smooth CSS squeeze transitions */}
                {ALL_QUICK_KEYS.filter((k) => selected.includes(k)).map((key) => {
                  const visualIdx = displayOrder.indexOf(key);
                  if (visualIdx === -1) return null;
                  const info = QUICK_META[key];
                  const isDragging = dragKey === key;
                  const tx = (visualIdx % 3) * 75;
                  const ty = Math.floor(visualIdx / 3) * 74;
                  return (
                    <div
                      key={key}
                      className="squeeze-tile"
                      title={info.label}
                      onPointerDown={(e) => handleTileDown(e, key, visualIdx)}
                      style={{
                        position: 'absolute',
                        top: 0,
                        left: 0,
                        width: 61,
                        height: 61,
                        borderRadius: 11,
                        border: '1px solid rgba(var(--accent-rgb), 0.7)',
                        background: 'rgba(var(--accent-rgb), 0.24)',
                        display: 'grid',
                        placeItems: 'center',
                        cursor: 'default',
                        opacity: isDragging ? 0 : 1,
                        pointerEvents: isDragging ? 'none' : 'auto',
                        transform: `translate3d(${tx}px, ${ty}px, 0)`,
                        boxSizing: 'border-box',
                        zIndex: 2,
                      }}
                    >
                      <KineticIcon name={info.icon} size={26} active />
                    </div>
                  );
                })}

                {/* Floating dragged ghost following pointer at exact grab offset */}
                {dragKey && ghostPos && (
                  <div
                    style={{
                      position: 'absolute',
                      top: 0,
                      left: 0,
                      width: 61,
                      height: 61,
                      borderRadius: 11,
                      border: '1.5px solid var(--accent)',
                      background: 'rgba(var(--accent-rgb), 0.44)',
                      boxShadow: '0 12px 28px rgba(0,0,0,0.72)',
                      display: 'grid',
                      placeItems: 'center',
                      pointerEvents: 'none',
                      transform: `translate3d(${ghostPos.x}px, ${ghostPos.y}px, 0) scale(1.06)`,
                      transformOrigin: 'center',
                      boxSizing: 'border-box',
                      zIndex: 20,
                    }}
                  >
                    <KineticIcon name={QUICK_META[dragKey].icon} size={26} active />
                  </div>
                )}
              </div>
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
