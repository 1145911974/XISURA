import { useId, useState } from 'react';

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
 * Borderless multi-series SVG telemetry curve matching v1.0.174 TelemetryCurve.xaml.
 * Zero nested ".well" boxes, smooth area fill, null-gap dashed fallback, interactive hover scrub.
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
  const w = 420;
  const padX = 2;
  const padY = 3;
  const innerW = w - padX * 2;
  const innerH = height - padY * 2;

  const maxLen = Math.max(0, ...series.map((s) => s.values.length));
  const hasAnyValid = series.some((s) => s.values.some((v) => v != null && Number.isFinite(v)));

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
            cursor: maxLen > 1 ? 'crosshair' : 'default',
            overflow: 'visible',
          }}
          onMouseMove={handleMove}
          onMouseLeave={() => setHoverIdx(null)}
        >
          <svg
            viewBox={`0 0 ${w} ${height}`}
            preserveAspectRatio="none"
            style={{ width: '100%', height: '100%', display: 'block' }}
          >
            <defs>
              {series.map((s) => (
                <linearGradient key={s.id} id={`area-${uid}-${s.id}`} x1="0" y1="0" x2="0" y2="1">
                  <stop offset="0%" stopColor={s.color} stopOpacity="0.32" />
                  <stop offset="100%" stopColor={s.color} stopOpacity="0" />
                </linearGradient>
              ))}
              {series.map((s) => (
                <linearGradient key={`line-${s.id}`} id={`line-${uid}-${s.id}`} x1="0" y1="0" x2="1" y2="0">
                  <stop offset="0%" stopColor={s.color} stopOpacity="0.45" />
                  <stop offset="100%" stopColor={s.color} stopOpacity="1" />
                </linearGradient>
              ))}
            </defs>

            {showGrid && (
              <g stroke="rgba(255,255,255,0.14)" strokeWidth="1" strokeDasharray={strokeDash}>
                {gridYs.map((gy, gi) => (
                  <line key={gi} x1="0" y1={gy} x2={w} y2={gy} />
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
                strokeWidth="1.5"
                strokeDasharray="6 6"
              />
            )}

            {series.map((s, si) => {
              const { minV, maxV } = rangeOf(s);
              const pts: Array<{ x: number; y: number; valid: boolean }> = [];
              let lastY = height * 0.56;
              const len = s.values.length;
              if (len === 0) return null;

              for (let i = 0; i < len; i++) {
                const v = s.values[i];
                const x = xOf(i, len);
                if (v != null && Number.isFinite(v)) {
                  const y = yOf(v, minV, maxV);
                  lastY = y;
                  pts.push({ x, y, valid: true });
                } else {
                  pts.push({ x, y: lastY, valid: false });
                }
              }

              const validSegs: string[] = [];
              let cur: Array<{ x: number; y: number }> = [];
              const flush = () => {
                if (cur.length >= 2) {
                  validSegs.push(cur.map((p, idx) => `${idx === 0 ? 'M' : 'L'}${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(' '));
                }
                cur = [];
              };
              for (const p of pts) {
                if (p.valid) cur.push(p);
                else flush();
              }
              flush();

              const firstValid = pts.find((p) => p.valid);
              const lastValid = [...pts].reverse().find((p) => p.valid);

              return (
                <g key={s.id}>
                  {!s.dashed && validSegs.length === 1 && firstValid && lastValid && (
                    <path
                      d={`${validSegs[0]} L${lastValid.x.toFixed(1)},${height} L${firstValid.x.toFixed(1)},${height} Z`}
                      fill={`url(#area-${uid}-${s.id})`}
                    />
                  )}
                  {validSegs.map((d, k) => (
                    <path
                      key={k}
                      d={d}
                      fill="none"
                      stroke={`url(#line-${uid}-${s.id})`}
                      strokeWidth={si === 0 ? 2.2 : 1.7}
                      strokeDasharray={s.dashed ? '4 4' : undefined}
                      strokeLinecap="round"
                      strokeLinejoin="round"
                    />
                  ))}
                </g>
              );
            })}

            {hoverIdx != null && maxLen > 1 && (
              <line
                x1={xOf(hoverIdx, maxLen)}
                y1={0}
                x2={xOf(hoverIdx, maxLen)}
                y2={height}
                stroke="rgba(255,255,255,0.34)"
                strokeWidth="1"
                strokeDasharray="3 3"
              />
            )}
          </svg>

          {overlayValue && (
            <span
              className="tabular"
              style={{
                position: 'absolute',
                top: 4,
                right: 4,
                fontSize: 12,
                fontWeight: 600,
                color: 'rgba(255,255,255,0.88)',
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
              style={{
                position: 'absolute',
                top: 2,
                left: hoverX > 62 ? undefined : `calc(${hoverX}% + 8px)`,
                right: hoverX > 62 ? `calc(${100 - hoverX}% + 8px)` : undefined,
                padding: '4px 8px',
                borderRadius: 6,
                background: 'rgba(10, 14, 22, 0.92)',
                border: '1px solid rgba(255,255,255,0.22)',
                fontSize: 10.5,
                display: 'flex',
                flexDirection: 'column',
                gap: 1,
                pointerEvents: 'none',
                zIndex: 10,
                fontVariantNumeric: 'tabular-nums',
              }}
            >
              {series.map((s) => {
                const v = s.values[hoverIdx];
                return (
                  <span key={s.id} style={{ color: s.color, whiteSpace: 'nowrap' }}>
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
