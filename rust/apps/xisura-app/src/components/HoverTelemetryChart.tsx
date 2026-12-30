import { useEffect, useId, useRef, useState } from 'react';

export interface ChartSeries {
  id: string;
  label: string;
  values: Array<number | null>;
  color: string;
  unit: string;
  min?: number;
  max?: number;
  dashed?: boolean;
}

interface HoverTelemetryChartProps {
  series: ChartSeries[];
  height?: number;
  showLegend?: boolean;
  showGrid?: boolean;
  yTicks?: string[];
  overlayValue?: string;
  emptyLabel?: string;
  gridLines?: number;
  strokeDash?: string;
}

/**
 * Fritsch-Carlson monotone cubic Bezier interpolation:
 * guarantees silky-smooth telemetry curves with zero overshoot past data peaks/troughs.
 */
function buildMonotoneSpline(points: Array<{ x: number; y: number }>): string {
  const n = points.length;
  if (n === 0) return '';
  if (n === 1) return `M${points[0].x.toFixed(1)},${points[0].y.toFixed(1)}`;
  if (n === 2) {
    return `M${points[0].x.toFixed(1)},${points[0].y.toFixed(1)} L${points[1].x.toFixed(1)},${points[1].y.toFixed(1)}`;
  }

  const dx: number[] = new Array(n - 1);
  const dy: number[] = new Array(n - 1);
  const m: number[] = new Array(n - 1);
  for (let i = 0; i < n - 1; i++) {
    dx[i] = Math.max(0.0001, points[i + 1].x - points[i].x);
    dy[i] = points[i + 1].y - points[i].y;
    m[i] = dy[i] / dx[i];
  }

  const t: number[] = new Array(n);
  t[0] = m[0];
  t[n - 1] = m[n - 2];
  for (let i = 1; i < n - 1; i++) {
    if (m[i - 1] * m[i] <= 0) {
      t[i] = 0;
    } else {
      t[i] = (m[i - 1] + m[i]) * 0.5;
    }
  }

  // Clamp tangents to preserve monotonicity
  for (let i = 0; i < n - 1; i++) {
    if (Math.abs(m[i]) < 1e-6) {
      t[i] = 0;
      t[i + 1] = 0;
    } else {
      const a = t[i] / m[i];
      const b = t[i + 1] / m[i];
      const s = a * a + b * b;
      if (s > 9) {
        const k = 3 / Math.sqrt(s);
        t[i] = k * a * m[i];
        t[i + 1] = k * b * m[i];
      }
    }
  }

  let d = `M${points[0].x.toFixed(1)},${points[0].y.toFixed(1)}`;
  for (let i = 0; i < n - 1; i++) {
    const h = dx[i] / 3;
    const cp1x = points[i].x + h;
    const cp1y = points[i].y + t[i] * h;
    const cp2x = points[i + 1].x - h;
    const cp2y = points[i + 1].y - t[i + 1] * h;
    d += ` C${cp1x.toFixed(1)},${cp1y.toFixed(1)} ${cp2x.toFixed(1)},${cp2y.toFixed(1)} ${points[i + 1].x.toFixed(1)},${points[i + 1].y.toFixed(1)}`;
  }
  return d;
}

/**
 * Borderless multi-series monotone cubic spline telemetry curve with a
 * 30 FPS (33.3ms throttled rAF) continuous horizontal scroll & Y-easing engine.
 * Auto-pauses when hidden, hovered, or under prefers-reduced-motion so idle CPU stays ~0%.
 */
export function HoverTelemetryChart({
  series,
  height = 85,
  showLegend = false,
  showGrid = true,
  yTicks,
  overlayValue,
  emptyLabel = '',
  gridLines = 3,
  strokeDash = '2 7',
}: HoverTelemetryChartProps) {
  const uid = useId().replace(/:/g, '');
  const [hoverIdx, setHoverIdx] = useState<number | null>(null);
  const [animProgress, setAnimProgress] = useState(1);

  const prevSigRef = useRef<string>('');
  const prevTailRef = useRef<Record<string, number>>({});
  const rafRef = useRef<number>(0);

  const primary = series[0];
  const primarySig = `${primary?.values.length ?? 0}:${primary?.values[primary.values.length - 1] ?? 'n'}:${primary?.values[primary.values.length - 2] ?? 'n'}`;

  useEffect(() => {
    const firstRun = prevSigRef.current === '';
    const changed = !firstRun && prevSigRef.current !== primarySig;
    prevSigRef.current = primarySig;

    const reduceMotion =
      typeof window !== 'undefined' &&
      window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;

    if (!changed || document.hidden || reduceMotion || hoverIdx !== null) {
      series.forEach((s) => {
        const last = s.values[s.values.length - 1];
        if (last != null && Number.isFinite(last)) prevTailRef.current[s.id] = last;
      });
      setAnimProgress(1);
      return;
    }

    const start = performance.now();
    const durationMs = 920;
    const frameIntervalMs = 33.3; // 30 FPS cap
    let lastTick = start;

    if (rafRef.current) window.cancelAnimationFrame(rafRef.current);
    setAnimProgress(0);

    const tick = (now: number) => {
      if (document.hidden) {
        setAnimProgress(1);
        rafRef.current = 0;
        return;
      }
      if (now - lastTick >= frameIntervalMs) {
        lastTick = now;
        const p = Math.min(1, (now - start) / durationMs);
        setAnimProgress(p);
        if (p >= 1) {
          series.forEach((s) => {
            const last = s.values[s.values.length - 1];
            if (last != null && Number.isFinite(last)) prevTailRef.current[s.id] = last;
          });
          rafRef.current = 0;
          return;
        }
      }
      rafRef.current = window.requestAnimationFrame(tick);
    };

    rafRef.current = window.requestAnimationFrame(tick);
    return () => {
      if (rafRef.current) {
        window.cancelAnimationFrame(rafRef.current);
        rafRef.current = 0;
      }
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [primarySig, hoverIdx]);

  const eased = 1 - Math.pow(1 - animProgress, 3);
  const w = 420;
  const padX = 3;
  const padY = 4;
  const innerW = w - padX * 2;
  const innerH = height - padY * 2;

  const maxLen = Math.max(0, ...series.map((s) => s.values.length));
  const hasAnyValid = series.some((s) => s.values.some((v) => v != null && Number.isFinite(v)));

  const stepX = maxLen > 1 ? innerW / (maxLen - 1) : 0;
  const slideOffsetX = animProgress < 1 && hoverIdx === null ? (1 - eased) * stepX : 0;

  const xOf = (i: number, len: number) =>
    len <= 1 ? padX + innerW : padX + (i / (len - 1)) * innerW;

  const rangeOf = (s: ChartSeries) => {
    const valid = s.values.filter((v): v is number => v != null && Number.isFinite(v));
    const minV = s.min ?? (valid.length ? Math.floor(Math.min(...valid) - 5) : 0);
    const maxV = s.max ?? (valid.length ? Math.ceil(Math.max(...valid) + 5) : 100);
    return { minV, maxV: Math.max(minV + 1, maxV) };
  };

  const yOf = (v: number, minV: number, maxV: number) => {
    const t = Math.max(0, Math.min(1, (v - minV) / (maxV - minV)));
    return padY + innerH - t * innerH;
  };

  const easedValAt = (s: ChartSeries, i: number, len: number): number | null => {
    const raw = s.values[i];
    if (raw == null || !Number.isFinite(raw)) return null;
    if (i === len - 1 && animProgress < 1 && hoverIdx === null) {
      const prev = prevTailRef.current[s.id];
      if (prev != null && Number.isFinite(prev)) {
        return prev + (raw - prev) * eased;
      }
    }
    return raw;
  };

  const handleMove = (e: React.MouseEvent<HTMLDivElement>) => {
    if (maxLen < 2) return;
    const rect = e.currentTarget.getBoundingClientRect();
    const frac = Math.max(0, Math.min(1, (e.clientX - rect.left) / Math.max(1, rect.width)));
    setHoverIdx(Math.round(frac * (maxLen - 1)));
  };

  const hoverX = hoverIdx != null && maxLen > 1 ? (hoverIdx / (maxLen - 1)) * 100 : null;

  const gridYs =
    gridLines <= 1
      ? [height * 0.5]
      : Array.from({ length: gridLines }, (_, idx) => {
          const frac = idx / (gridLines - 1);
          return 1 + frac * (height - 2);
        });

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 4, width: '100%' }}>
      {showLegend && (
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 14, flexWrap: 'wrap' }}>
            {series.map((s) => (
              <span key={s.id} style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: 11.5, color: 'rgba(226,232,244,0.72)' }}>
                <span style={{ width: 8, height: 8, borderRadius: '50%', background: s.color, opacity: s.dashed ? 0.78 : 1 }} />
                <span>{s.label}</span>
              </span>
            ))}
          </div>
          {hoverIdx != null && maxLen > 0 && (
            <span className="tabular" style={{ fontSize: 10.5, color: 'rgba(255,255,255,0.52)' }}>
              -{Math.round(((maxLen - 1 - hoverIdx) / Math.max(1, maxLen - 1)) * 60)}s
            </span>
          )}
        </div>
      )}

      <div style={{ display: 'grid', gridTemplateColumns: yTicks?.length ? '24px 1fr' : '1fr', alignItems: 'stretch', width: '100%' }}>
        {yTicks && yTicks.length > 0 && (
          <div
            style={{
              display: 'flex',
              flexDirection: 'column',
              justifyContent: 'space-between',
              fontSize: 9.5,
              color: 'rgba(255,255,255,0.42)',
              lineHeight: 1,
              paddingRight: 4,
              userSelect: 'none',
            }}
            className="tabular"
          >
            {yTicks.map((t, idx) => (
              <span key={`${t}-${idx}`}>{t}</span>
            ))}
          </div>
        )}

        <div
          style={{
            position: 'relative',
            height,
            background: 'transparent',
            border: 'none',
            cursor: 'default',
            overflow: 'visible',
          }}
          onMouseMove={handleMove}
          onMouseLeave={() => setHoverIdx(null)}
        >
          <svg
            viewBox={`0 0 ${w} ${height}`}
            preserveAspectRatio="none"
            style={{ width: '100%', height: '100%', display: 'block', overflow: 'visible' }}
          >
            <defs>
              <clipPath id={`clip-${uid}`}>
                <rect x={padX} y={0} width={innerW} height={height} />
              </clipPath>
              {series.map((s) => (
                <linearGradient key={s.id} id={`area-${uid}-${s.id}`} x1="0" y1="0" x2="0" y2="1">
                  <stop offset="0%" stopColor={s.color} stopOpacity="0.34" />
                  <stop offset="78%" stopColor={s.color} stopOpacity="0.06" />
                  <stop offset="100%" stopColor={s.color} stopOpacity="0" />
                </linearGradient>
              ))}
              {series.map((s) => (
                <linearGradient key={`line-${s.id}`} id={`line-${uid}-${s.id}`} x1="0" y1="0" x2="1" y2="0">
                  <stop offset="0%" stopColor={s.color} stopOpacity="0.42" />
                  <stop offset="100%" stopColor={s.color} stopOpacity="1" />
                </linearGradient>
              ))}
            </defs>

            {showGrid && (
              <g stroke="rgba(255,255,255,0.14)" strokeWidth="1" strokeDasharray={strokeDash}>
                {gridYs.map((gy, gi) => (
                  <line key={gi} x1="0" y1={gy} x2={w} y2={gy} vectorEffect="non-scaling-stroke" />
                ))}
              </g>
            )}

            {!hasAnyValid && (
              <line
                x1={padX}
                y1={height * 0.56}
                x2={w - padX}
                y2={height * 0.56}
                stroke="rgba(148,163,184,0.34)"
                strokeWidth="1.4"
                strokeDasharray="6 6"
                vectorEffect="non-scaling-stroke"
              />
            )}

            <g clipPath={`url(#clip-${uid})`}>
              <g transform={slideOffsetX > 0.05 ? `translate(${slideOffsetX.toFixed(2)}, 0)` : undefined}>
                {series.map((s, si) => {
                  const { minV, maxV } = rangeOf(s);
                  const pts: Array<{ x: number; y: number; valid: boolean }> = [];
                  let lastY = height * 0.56;
                  const len = s.values.length;
                  if (len === 0) return null;

                  for (let i = 0; i < len; i++) {
                    const v = easedValAt(s, i, len);
                    const x = xOf(i, len);
                    if (v != null && Number.isFinite(v)) {
                      const y = yOf(v, minV, maxV);
                      lastY = y;
                      pts.push({ x, y, valid: true });
                    } else {
                      pts.push({ x, y: lastY, valid: false });
                    }
                  }

                  const validSegs: Array<{ d: string; first: { x: number; y: number }; last: { x: number; y: number } }> = [];
                  let cur: Array<{ x: number; y: number }> = [];
                  const flush = () => {
                    if (cur.length >= 2) {
                      validSegs.push({
                        d: buildMonotoneSpline(cur),
                        first: cur[0],
                        last: cur[cur.length - 1],
                      });
                    }
                    cur = [];
                  };
                  for (const p of pts) {
                    if (p.valid) cur.push(p);
                    else flush();
                  }
                  flush();

                  return (
                    <g key={s.id}>
                      {!s.dashed &&
                        validSegs.map((seg, k) => (
                          <path
                            key={`a-${k}`}
                            d={`${seg.d} L${seg.last.x.toFixed(1)},${height} L${seg.first.x.toFixed(1)},${height} Z`}
                            fill={`url(#area-${uid}-${s.id})`}
                          />
                        ))}
                      {validSegs.map((seg, k) => (
                        <path
                          key={`l-${k}`}
                          d={seg.d}
                          fill="none"
                          stroke={`url(#line-${uid}-${s.id})`}
                          strokeWidth={si === 0 ? 2.2 : 1.7}
                          strokeDasharray={s.dashed ? '4 4' : undefined}
                          strokeLinecap="round"
                          strokeLinejoin="round"
                          vectorEffect="non-scaling-stroke"
                        />
                      ))}
                    </g>
                  );
                })}
              </g>
            </g>

            {hoverIdx != null && maxLen > 1 && (
              <line
                x1={xOf(hoverIdx, maxLen)}
                y1={0}
                x2={xOf(hoverIdx, maxLen)}
                y2={height}
                stroke="rgba(255,255,255,0.36)"
                strokeWidth="1"
                strokeDasharray="3 3"
                vectorEffect="non-scaling-stroke"
              />
            )}
          </svg>

          {/* Crisp non-distorted dot overlays */}
          {series.map((s) => {
            const len = s.values.length;
            if (len === 0) return null;
            const { minV, maxV } = rangeOf(s);
            const activeIdx = hoverIdx != null ? Math.min(len - 1, hoverIdx) : len - 1;
            const val = easedValAt(s, activeIdx, len);
            if (val == null || !Number.isFinite(val)) return null;
            const leftPct = len <= 1 ? 100 : (activeIdx / (len - 1)) * 100;
            const topPx = yOf(val, minV, maxV);
            const isHover = hoverIdx != null;
            return (
              <span
                key={`dot-${s.id}`}
                aria-hidden="true"
                style={{
                  position: 'absolute',
                  left: `${leftPct}%`,
                  top: topPx,
                  width: isHover ? 9 : 6,
                  height: isHover ? 9 : 6,
                  borderRadius: '50%',
                  background: isHover ? '#fff' : s.color,
                  border: isHover ? `2px solid ${s.color}` : '1px solid rgba(255,255,255,0.75)',
                  transform: 'translate(-50%, -50%)',
                  boxShadow: `0 0 ${isHover ? 10 : 7}px ${s.color}`,
                  pointerEvents: 'none',
                  transition: 'width 0.12s ease, height 0.12s ease, box-shadow 0.12s ease',
                }}
              />
            );
          })}

          {overlayValue && (
            <span
              className="tabular"
              style={{
                position: 'absolute',
                top: 4,
                right: 6,
                fontSize: 12,
                fontWeight: 600,
                color: 'rgba(255,255,255,0.9)',
                pointerEvents: 'none',
              }}
            >
              {overlayValue}
            </span>
          )}

          {!hasAnyValid && emptyLabel && (
            <div style={{ position: 'absolute', inset: 0, display: 'grid', placeItems: 'center', fontSize: 11, color: 'rgba(148,163,184,0.68)', pointerEvents: 'none' }}>
              {emptyLabel}
            </div>
          )}

          {hoverIdx != null && hoverX != null && series.length > 0 && (
            <div
              className="popover-animate"
              style={{
                position: 'absolute',
                top: 2,
                left: hoverX > 62 ? undefined : `calc(${hoverX}% + 10px)`,
                right: hoverX > 62 ? `calc(${100 - hoverX}% + 10px)` : undefined,
                padding: '5px 9px',
                borderRadius: 7,
                background: 'rgba(10, 14, 22, 0.94)',
                border: '1px solid rgba(255,255,255,0.22)',
                boxShadow: '0 8px 22px rgba(0,0,0,0.5)',
                backdropFilter: 'blur(12px)',
                fontSize: 10.5,
                display: 'flex',
                flexDirection: 'column',
                gap: 2,
                pointerEvents: 'none',
                zIndex: 10,
                fontVariantNumeric: 'tabular-nums',
              }}
            >
              {maxLen > 1 && (
                <span style={{ color: 'rgba(255,255,255,0.5)', fontSize: 9.5, whiteSpace: 'nowrap' }}>
                  -{Math.round(((maxLen - 1 - hoverIdx) / Math.max(1, maxLen - 1)) * 60)}s
                </span>
              )}
              {series.map((s) => {
                const v = s.values[hoverIdx];
                return (
                  <span key={s.id} style={{ color: s.color, whiteSpace: 'nowrap', fontWeight: 560 }}>
                    {s.label}: {v != null ? `${Number.isInteger(v) ? v : v.toFixed(1)}${s.unit}` : '--'}
                  </span>
                );
              })}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
