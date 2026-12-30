import { useEffect, useRef, useState } from 'react';

/**
 * Zero-dependency spring-physics & Procrustes polar path-morphing engine
 * inspired by guillermolg00/morphicons and Remocn/remocn motion primitives.
 *
 * - Single global requestAnimationFrame scheduler across ALL icons on screen.
 * - Semi-implicit Euler spring preserving live velocity on rapid mid-flight toggles.
 * - Auto-stops rAF completely once every spring settles (0% idle CPU).
 * - Honors prefers-reduced-motion and document.hidden automatically.
 */

export interface SpringConfig {
  stiffness?: number;
  damping?: number;
  mass?: number;
}

interface SpringEntry {
  x: number;
  v: number;
  target: number;
  k: number;
  c: number;
  m: number;
  onUpdate: (value: number) => void;
}

const DEFAULT_SPRING: Required<SpringConfig> = {
  stiffness: 300,
  damping: 24,
  mass: 1,
};

const activeSprings = new Set<SpringEntry>();
let globalRafId = 0;
let lastFrameTime = 0;

function globalTick(now: number) {
  if (document.hidden) {
    for (const entry of activeSprings) {
      entry.x = entry.target;
      entry.v = 0;
      entry.onUpdate(entry.x);
    }
    activeSprings.clear();
    globalRafId = 0;
    return;
  }

  const dt = Math.min(0.032, Math.max(0.001, (now - lastFrameTime) / 1000));
  lastFrameTime = now;

  const toRemove: SpringEntry[] = [];
  for (const entry of activeSprings) {
    const force = -entry.k * (entry.x - entry.target) - entry.c * entry.v;
    entry.v += (force / entry.m) * dt;
    entry.x += entry.v * dt;

    if (Math.abs(entry.x - entry.target) < 0.001 && Math.abs(entry.v) < 0.001) {
      entry.x = entry.target;
      entry.v = 0;
      entry.onUpdate(entry.x);
      toRemove.push(entry);
    } else {
      entry.onUpdate(entry.x);
    }
  }

  for (const entry of toRemove) {
    activeSprings.delete(entry);
  }

  if (activeSprings.size > 0) {
    globalRafId = window.requestAnimationFrame(globalTick);
  } else {
    globalRafId = 0;
  }
}

function scheduleSpring(entry: SpringEntry) {
  activeSprings.add(entry);
  if (!globalRafId) {
    lastFrameTime = performance.now();
    globalRafId = window.requestAnimationFrame(globalTick);
  }
}

function prefersReducedMotion(): boolean {
  return (
    typeof window !== 'undefined' &&
    Boolean(window.matchMedia?.('(prefers-reduced-motion: reduce)').matches)
  );
}

/**
 * Inertial velocity-preserving spring value driven by the single global rAF loop.
 * Initializes synchronously to `target` so frame-0 / SSR / screenshots are crisp.
 */
export function useSpringValue(target: number, config: SpringConfig = {}): number {
  const [value, setValue] = useState(target);
  const entryRef = useRef<SpringEntry | null>(null);

  if (!entryRef.current) {
    entryRef.current = {
      x: target,
      v: 0,
      target,
      k: config.stiffness ?? DEFAULT_SPRING.stiffness,
      c: config.damping ?? DEFAULT_SPRING.damping,
      m: config.mass ?? DEFAULT_SPRING.mass,
      onUpdate: setValue,
    };
  }

  useEffect(() => {
    const entry = entryRef.current!;
    entry.k = config.stiffness ?? DEFAULT_SPRING.stiffness;
    entry.c = config.damping ?? DEFAULT_SPRING.damping;
    entry.m = config.mass ?? DEFAULT_SPRING.mass;
    entry.target = target;
    entry.onUpdate = setValue;

    if (document.hidden || prefersReducedMotion()) {
      activeSprings.delete(entry);
      entry.x = target;
      entry.v = 0;
      setValue(target);
      return;
    }

    if (Math.abs(entry.x - target) < 0.001 && Math.abs(entry.v) < 0.001) {
      return;
    }

    scheduleSpring(entry);
  }, [target, config.stiffness, config.damping, config.mass]);

  useEffect(() => {
    const entry = entryRef.current!;
    return () => {
      activeSprings.delete(entry);
    };
  }, []);

  return value;
}

/* ── Closed-form 2D Procrustes polar path morphing helpers ── */

interface Point2D {
  x: number;
  y: number;
}

function samplePathPoints(d: string, samples = 32): Point2D[] {
  const tokens = d.match(/[a-zA-Z]|[-+]?(?:\d*\.\d+|\d+)(?:[eE][-+]?\d+)?/g);
  if (!tokens || tokens.length === 0) return [];

  const raw: Point2D[] = [];
  let i = 0;
  let cmd = '';
  let cx = 0;
  let cy = 0;
  let sx = 0;
  let sy = 0;

  const num = () => Number(tokens[i++] ?? 0);

  while (i < tokens.length) {
    if (/^[a-zA-Z]$/.test(tokens[i])) {
      cmd = tokens[i++];
    }
    switch (cmd) {
      case 'M':
        cx = num();
        cy = num();
        sx = cx;
        sy = cy;
        raw.push({ x: cx, y: cy });
        cmd = 'L';
        break;
      case 'L':
        cx = num();
        cy = num();
        raw.push({ x: cx, y: cy });
        break;
      case 'H':
        cx = num();
        raw.push({ x: cx, y: cy });
        break;
      case 'V':
        cy = num();
        raw.push({ x: cx, y: cy });
        break;
      case 'Q': {
        const x1 = num();
        const y1 = num();
        const x2 = num();
        const y2 = num();
        for (let s = 1; s <= 4; s++) {
          const t = s / 4;
          const u = 1 - t;
          raw.push({
            x: u * u * cx + 2 * u * t * x1 + t * t * x2,
            y: u * u * cy + 2 * u * t * y1 + t * t * y2,
          });
        }
        cx = x2;
        cy = y2;
        break;
      }
      case 'C': {
        const x1 = num();
        const y1 = num();
        const x2 = num();
        const y2 = num();
        const x3 = num();
        const y3 = num();
        for (let s = 1; s <= 5; s++) {
          const t = s / 5;
          const u = 1 - t;
          raw.push({
            x: u * u * u * cx + 3 * u * u * t * x1 + 3 * u * t * t * x2 + t * t * t * x3,
            y: u * u * u * cy + 3 * u * u * t * y1 + 3 * u * t * t * y2 + t * t * t * y3,
          });
        }
        cx = x3;
        cy = y3;
        break;
      }
      case 'Z':
      case 'z':
        raw.push({ x: sx, y: sy });
        cx = sx;
        cy = sy;
        cmd = '';
        break;
      default:
        i++;
        break;
    }
  }

  if (raw.length === 0) return [];
  if (raw.length === 1) return Array.from({ length: samples }, () => ({ ...raw[0] }));

  // Uniform arc-length resampling
  const cum: number[] = [0];
  let total = 0;
  for (let k = 1; k < raw.length; k++) {
    total += Math.hypot(raw[k].x - raw[k - 1].x, raw[k].y - raw[k - 1].y);
    cum.push(total);
  }
  if (total < 1e-4) return Array.from({ length: samples }, () => ({ ...raw[0] }));

  const out: Point2D[] = [];
  let seg = 0;
  for (let k = 0; k < samples; k++) {
    const targetDist = (k / (samples - 1)) * total;
    while (seg < cum.length - 2 && cum[seg + 1] < targetDist) seg++;
    const d0 = cum[seg];
    const d1 = cum[seg + 1];
    const frac = d1 > d0 ? (targetDist - d0) / (d1 - d0) : 0;
    out.push({
      x: raw[seg].x + (raw[seg + 1].x - raw[seg].x) * frac,
      y: raw[seg].y + (raw[seg + 1].y - raw[seg].y) * frac,
    });
  }
  return out;
}

function interpolateProcrustes(fromPts: Point2D[], toPts: Point2D[], t: number): string {
  const n = Math.min(fromPts.length, toPts.length);
  if (n === 0) return '';

  // Centroids
  let fx = 0, fy = 0, tx = 0, ty = 0;
  for (let i = 0; i < n; i++) {
    fx += fromPts[i].x; fy += fromPts[i].y;
    tx += toPts[i].x;   ty += toPts[i].y;
  }
  fx /= n; fy /= n; tx /= n; ty /= n;

  // Closed-form 2D Procrustes optimal rotation & uniform scale
  let num = 0, den = 0, fNorm = 0;
  for (let i = 0; i < n; i++) {
    const px = fromPts[i].x - fx;
    const py = fromPts[i].y - fy;
    const qx = toPts[i].x - tx;
    const qy = toPts[i].y - ty;
    den += px * qx + py * qy;
    num += px * qy - py * qx;
    fNorm += px * px + py * py;
  }
  const angle = Math.atan2(num, den);
  const scale = fNorm > 1e-4 ? Math.hypot(num, den) / fNorm : 1;

  // Interpolate similarity transform in polar space, plus local residual
  const curAngle = angle * t;
  const curScale = 1 + (scale - 1) * t;
  const cosA = Math.cos(curAngle);
  const sinA = Math.sin(curAngle);
  const cx = fx + (tx - fx) * t;
  const cy = fy + (ty - fy) * t;

  const invCos = Math.cos(-angle);
  const invSin = Math.sin(-angle);
  const invScale = scale > 1e-4 ? 1 / scale : 1;

  let d = '';
  for (let i = 0; i < n; i++) {
    const px = fromPts[i].x - fx;
    const py = fromPts[i].y - fy;
    // Target aligned back into source local frame for residual blend
    const qx = toPts[i].x - tx;
    const qy = toPts[i].y - ty;
    const qAlignedX = (qx * invCos - qy * invSin) * invScale;
    const qAlignedY = (qx * invSin + qy * invCos) * invScale;

    const bx = px + (qAlignedX - px) * t;
    const by = py + (qAlignedY - py) * t;

    const x = cx + (bx * cosA - by * sinA) * curScale;
    const y = cy + (bx * sinA + by * cosA) * curScale;
    d += `${i === 0 ? 'M' : 'L'}${x.toFixed(2)},${y.toFixed(2)}`;
  }
  return d;
}

/**
 * Spring-driven closed-form Procrustes SVG path morph hook.
 * Returns exact razor-sharp `targetPath` at rest and smoothly morphs in polar space mid-flight.
 */
export function useMorphPath(
  targetPath: string,
  samples = 32,
  config: SpringConfig = { stiffness: 280, damping: 23 },
): string {
  const fromPtsRef = useRef<Point2D[]>(samplePathPoints(targetPath, samples));
  const toPtsRef = useRef<Point2D[]>(fromPtsRef.current);
  const lastTargetRef = useRef(targetPath);
  const [phase, setPhase] = useState(0);

  if (lastTargetRef.current !== targetPath) {
    fromPtsRef.current = toPtsRef.current;
    toPtsRef.current = samplePathPoints(targetPath, samples);
    lastTargetRef.current = targetPath;
    setPhase((p) => p + 1);
  }

  const p = useSpringValue(phase, config);
  const frac = Math.max(0, Math.min(1.18, p - (phase - 1)));
  if (phase === 0 || Math.abs(p - phase) < 0.002) {
    return targetPath;
  }
  return interpolateProcrustes(fromPtsRef.current, toPtsRef.current, Math.max(0, Math.min(1, frac)));
}
