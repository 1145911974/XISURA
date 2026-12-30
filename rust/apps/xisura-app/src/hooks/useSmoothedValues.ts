import { useEffect, useRef, useState } from 'react';

/**
 * Smoothly interpolates numeric telemetry values at a capped 30 FPS (33.3ms step)
 * using frame-rate-independent exponential damping so gauges/bars glide fluidly
 * without stepping or twitching.
 *
 * Initializes synchronously to target values (clean static initial render/screenshots)
 * and auto-stops rAF once converged or when hidden/reduced-motion is active.
 */
export function useSmoothedValues<T extends Record<string, number | null>>(
  targets: T,
  tauMs = 260,
): T {
  const [smoothed, setSmoothed] = useState<T>(targets);
  const currentRef = useRef<Record<string, number | null>>({ ...targets });
  const targetRef = useRef<T>(targets);
  const rafRef = useRef<number>(0);

  const keySig = Object.keys(targets)
    .map((k) => `${k}:${targets[k] ?? 'n'}`)
    .join('|');

  useEffect(() => {
    targetRef.current = targets;
    const reduceMotion =
      typeof window !== 'undefined' &&
      window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;

    if (document.hidden || reduceMotion) {
      currentRef.current = { ...targets };
      setSmoothed({ ...targets });
      return;
    }

    let needsAnim = false;
    for (const k of Object.keys(targets)) {
      const tVal = targets[k];
      const cVal = currentRef.current[k];
      if (tVal == null || !Number.isFinite(tVal)) {
        currentRef.current[k] = tVal;
      } else if (cVal == null || !Number.isFinite(cVal)) {
        currentRef.current[k] = tVal;
      } else if (Math.abs(tVal - cVal) > 0.06) {
        needsAnim = true;
      }
    }

    if (!needsAnim) {
      setSmoothed({ ...targets });
      return;
    }

    if (rafRef.current) window.cancelAnimationFrame(rafRef.current);
    let lastTick = performance.now();
    const frameIntervalMs = 33.3; // 30 FPS cap

    const step = (now: number) => {
      if (document.hidden) {
        currentRef.current = { ...targetRef.current };
        setSmoothed({ ...targetRef.current });
        rafRef.current = 0;
        return;
      }
      const dt = now - lastTick;
      if (dt >= frameIntervalMs) {
        lastTick = now;
        const alpha = 1 - Math.exp(-Math.min(dt, 120) / Math.max(40, tauMs));
        let remaining = false;
        const next: Record<string, number | null> = {};
        const tgt = targetRef.current;
        for (const k of Object.keys(tgt)) {
          const tv = tgt[k];
          const cv = currentRef.current[k];
          if (tv == null || !Number.isFinite(tv)) {
            next[k] = tv;
          } else if (cv == null || !Number.isFinite(cv)) {
            next[k] = tv;
          } else {
            const nv = cv + (tv - cv) * alpha;
            if (Math.abs(tv - nv) <= 0.06) {
              next[k] = tv;
            } else {
              next[k] = nv;
              remaining = true;
            }
          }
        }
        currentRef.current = next;
        setSmoothed(next as T);
        if (!remaining) {
          rafRef.current = 0;
          return;
        }
      }
      rafRef.current = window.requestAnimationFrame(step);
    };

    rafRef.current = window.requestAnimationFrame(step);
    return () => {
      if (rafRef.current) {
        window.cancelAnimationFrame(rafRef.current);
        rafRef.current = 0;
      }
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [keySig, tauMs]);

  return smoothed;
}
