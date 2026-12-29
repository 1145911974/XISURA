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
 * Interactive 3x3 preview & checklist modal with cursor-offset-preserving drag reorder.
 * Dragging a tile keeps the exact grab offset under the cursor instead of snapping to center.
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
        <div className="card-head" style={{ marginBottom: 14 }}>
          <div>
            <h3 className="card-title" style={{ fontSize: 16 }}>自定义快捷菜单</h3>
            <span className="card-hint">拖动左侧图标调整顺序（最多选择 9 项，当前已选 {selected.length}/9）</span>
          </div>
          <button type="button" className="btn btn-sm" onClick={onClose}>关闭</button>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: '276px 1px 1fr', gap: 20, alignItems: 'start' }}>
          {/* Left: 3x3 Preview with offset-preserving ghost */}
          <div>
            <div
              ref={surfaceRef}
              className="well"
              style={{
                position: 'relative',
                display: 'grid',
                gridTemplateColumns: 'repeat(3, 1fr)',
                gridTemplateRows: 'repeat(3, 76px)',
                gap: 8,
                padding: 12,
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
                        borderRadius: 11,
                        border: '1px dashed rgba(255,255,255,0.1)',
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
                      borderRadius: 11,
                      border: isTarget ? '1.5px solid var(--accent)' : '1px solid rgba(255,255,255,0.14)',
                      background: isDragging ? 'rgba(255,255,255,0.04)' : 'rgba(var(--accent-rgb), 0.14)',
                      display: 'flex',
                      flexDirection: 'column',
                      alignItems: 'center',
                      justifyContent: 'center',
                      gap: 6,
                      cursor: 'grab',
                      opacity: isDragging ? 0.35 : 1,
                    }}
                  >
                    <KineticIcon name={info.icon} size={20} active />
                    <span style={{ fontSize: 10.5, color: '#fff', whiteSpace: 'nowrap' }}>{info.label}</span>
                  </div>
                );
              })}

              {dragKey && ghostPos && (
                <div
                  style={{
                    position: 'absolute',
                    left: ghostPos.x,
                    top: ghostPos.y,
                    width: 78,
                    height: 76,
                    borderRadius: 11,
                    border: '1.5px solid var(--accent)',
                    background: 'rgba(var(--accent-rgb), 0.34)',
                    boxShadow: '0 14px 32px rgba(0,0,0,0.65)',
                    display: 'flex',
                    flexDirection: 'column',
                    alignItems: 'center',
                    justifyContent: 'center',
                    gap: 6,
                    pointerEvents: 'none',
                    zIndex: 10,
                  }}
                >
                  <KineticIcon name={QUICK_META[dragKey].icon} size={22} active />
                  <span style={{ fontSize: 10.5, color: '#fff' }}>{QUICK_META[dragKey].label}</span>
                </div>
              )}
            </div>
          </div>

          <div style={{ width: 1, height: 262, background: 'rgba(255,255,255,0.08)' }} />

          {/* Right: Checklist */}
          <div style={{ maxHeight: 270, overflowY: 'auto', display: 'flex', flexDirection: 'column', gap: 4, paddingRight: 4 }}>
            {ALL_QUICK_KEYS.map((key) => {
              const checked = selected.includes(key);
              const disabled = !checked && selected.length >= 9;
              const info = QUICK_META[key];
              return (
                <label
                  key={key}
                  style={{
                    display: 'grid',
                    gridTemplateColumns: '20px 24px 1fr',
                    alignItems: 'center',
                    gap: 10,
                    padding: '7px 10px',
                    borderRadius: 9,
                    background: checked ? 'rgba(var(--accent-rgb), 0.12)' : 'rgba(255,255,255,0.03)',
                    border: `1px solid ${checked ? 'rgba(var(--accent-rgb), 0.34)' : 'rgba(255,255,255,0.06)'}`,
                    cursor: disabled ? 'not-allowed' : 'pointer',
                    opacity: disabled ? 0.45 : 1,
                  }}
                >
                  <input
                    type="checkbox"
                    checked={checked}
                    disabled={disabled}
                    onChange={() => toggleKey(key)}
                    style={{ accentColor: 'var(--accent)', width: 15, height: 15, margin: 0 }}
                  />
                  <KineticIcon name={info.icon} size={18} active={checked} />
                  <span style={{ fontSize: 12.5, lineHeight: 1, color: checked ? '#fff' : 'var(--text-secondary)' }}>
                    {info.label}
                  </span>
                </label>
              );
            })}
          </div>
        </div>

        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8, marginTop: 18 }}>
          <button type="button" className="btn" onClick={() => setSelected(ALL_QUICK_KEYS.slice(0, 9))}>恢复默认 9 项</button>
          <button type="button" className="btn btn-accent" onClick={() => { onSave(selected); onClose(); }}>
            保存布局
          </button>
        </div>
      </div>
    </div>
  );
}
