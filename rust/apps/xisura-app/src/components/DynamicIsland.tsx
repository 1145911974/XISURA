import { useEffect, useRef, useState } from 'react';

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
 * Uses tracked timer refs to avoid premature dismiss or flicker on rapid updates,
 * expands/contracts symmetrically horizontally from center with smooth text cross-fade.
 */
export function DynamicIsland({ notice, onDismiss }: DynamicIslandProps) {
  const [rendered, setRendered] = useState<IslandNotice | null>(notice);
  const [phase, setPhase] = useState<'idle' | 'open' | 'closing'>(notice ? 'open' : 'idle');
  const hideTimerRef = useRef<number | null>(null);
  const dismissTimerRef = useRef<number | null>(null);
  const onDismissRef = useRef(onDismiss);
  onDismissRef.current = onDismiss;

  const clearTimers = () => {
    if (hideTimerRef.current != null) {
      window.clearTimeout(hideTimerRef.current);
      hideTimerRef.current = null;
    }
    if (dismissTimerRef.current != null) {
      window.clearTimeout(dismissTimerRef.current);
      dismissTimerRef.current = null;
    }
  };

  useEffect(() => {
    clearTimers();

    if (!notice) {
      if (rendered) {
        setPhase('closing');
        dismissTimerRef.current = window.setTimeout(() => {
          setRendered(null);
          setPhase('idle');
        }, 320);
      }
      return clearTimers;
    }

    setRendered(notice);
    const raf = window.requestAnimationFrame(() => setPhase('open'));
    hideTimerRef.current = window.setTimeout(() => {
      setPhase('closing');
      dismissTimerRef.current = window.setTimeout(() => {
        setRendered(null);
        setPhase('idle');
        onDismissRef.current();
      }, 320);
    }, 2400);

    return () => {
      window.cancelAnimationFrame(raf);
      clearTimers();
    };
  }, [notice?.id]); // eslint-disable-line react-hooks/exhaustive-deps

  if (!rendered && phase === 'idle') return null;

  return (
    <div className="island-anchor" role="status" aria-live="polite">
      <div className={`island-pill ${phase}`}>
        <span className={`island-indicator ${rendered?.tone ?? 'info'}`} />
        <div
          key={rendered?.id}
          className="island-body island-text-enter"
          style={{ display: 'inline-flex', flexDirection: 'row', alignItems: 'center', gap: 8 }}
        >
          <span className="island-title">{rendered?.title}</span>
          {rendered?.detail ? <span className="island-detail">· {rendered.detail}</span> : null}
        </div>
      </div>
    </div>
  );
}
