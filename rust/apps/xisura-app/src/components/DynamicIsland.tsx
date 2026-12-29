import { useEffect, useState } from 'react';

export interface IslandNotice {
  id: number;
  title: string;
  detail?: string;
  tone?: 'info' | 'ok' | 'error';
}

interface DynamicIslandProps {
  notice: IslandNotice | null;
  onDismiss: () => void;
}

/**
 * Single unified top-center Dynamic Island notification pill.
 * Expands and contracts symmetrically horizontally from center (no upward fly-out, no text jitter).
 */
export function DynamicIsland({ notice, onDismiss }: DynamicIslandProps) {
  const [rendered, setRendered] = useState<IslandNotice | null>(notice);
  const [phase, setPhase] = useState<'idle' | 'open' | 'closing'>(notice ? 'open' : 'idle');

  useEffect(() => {
    if (!notice) {
      if (rendered) {
        setPhase('closing');
        const t = window.setTimeout(() => {
          setRendered(null);
          setPhase('idle');
        }, 320);
        return () => window.clearTimeout(t);
      }
      return;
    }

    setRendered(notice);
    const raf = window.requestAnimationFrame(() => setPhase('open'));
    const hide = window.setTimeout(() => {
      setPhase('closing');
      window.setTimeout(() => {
        onDismiss();
      }, 320);
    }, 2400);

    return () => {
      window.cancelAnimationFrame(raf);
      window.clearTimeout(hide);
    };
  }, [notice?.id]); // eslint-disable-line react-hooks/exhaustive-deps

  if (!rendered && phase === 'idle') return null;

  return (
    <div className="island-anchor" role="status" aria-live="polite">
      <div className={`island-pill ${phase}`}>
        <span className={`island-indicator ${rendered?.tone ?? 'info'}`} />
        <div className="island-body" style={{ flexDirection: 'row', alignItems: 'center', gap: 8 }}>
          <span className="island-title">{rendered?.title}</span>
          {rendered?.detail ? <span className="island-detail">· {rendered.detail}</span> : null}
        </div>
      </div>
    </div>
  );
}
