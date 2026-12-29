import { useEffect, useRef, useState } from 'react';

interface ParamHelpPopoverProps {
  title: string;
  effect: string;
  safeRange: string;
  risk: string;
  recommended: string;
  align?: 'left' | 'right';
}

export function ParamHelpPopover({
  title,
  effect,
  safeRange,
  risk,
  recommended,
  align = 'left',
}: ParamHelpPopoverProps) {
  const [open, setOpen] = useState(false);
  const wrapRef = useRef<HTMLSpanElement>(null);

  useEffect(() => {
    if (!open) return;
    const onDown = (e: MouseEvent) => {
      if (wrapRef.current && !wrapRef.current.contains(e.target as Node)) {
        setOpen(false);
      }
    };
    window.addEventListener('mousedown', onDown);
    return () => window.removeEventListener('mousedown', onDown);
  }, [open]);

  return (
    <span className="help-wrap" ref={wrapRef}>
      <button
        type="button"
        className="help-btn"
        aria-label={`${title} 参数说明`}
        aria-expanded={open}
        onClick={(e) => {
          e.stopPropagation();
          setOpen((v) => !v);
        }}
      >
        ?
      </button>
      {open && (
        <div className={`popover-card popover-animate ${align === 'right' ? 'align-right' : ''}`} role="dialog" aria-label={title}>
          <div className="popover-title">{title}</div>
          <div className="popover-row"><strong>作用：</strong>{effect}</div>
          <div className="popover-row"><strong>安全范围：</strong>{safeRange}</div>
          <div className="popover-row"><strong>推荐值：</strong><span style={{ color: 'var(--accent)' }}>{recommended}</span></div>
          <div className="popover-row"><strong>风险提示：</strong>{risk}</div>
        </div>
      )}
    </span>
  );
}
