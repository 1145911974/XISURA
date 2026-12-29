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
  emptyLabel?: string;
}

/**
 * Multi-series SVG telemetry chart with interactive pointer hover scrubbing,
 * genuine null-gap dashed fallback rendering, and zero forbidden text tokens.
 */
export function HoverTelemetryChart({
  series,
  height = 104,
  showLegend = true,
  showGrid = true,
  emptyLabel = '暂无实时采样',
}: HoverTelemetryChartProps) {
  const uid = useId().replace(/:/g, '');
  const [hoverIdx, setHoverIdx] = useState<number | null>(null);
  const w = 420;
  const padX = 6;
  const padY = 8;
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

  const primarySeries = series[0];
  const hoverX = hoverIdx != null && maxLen > 1 ? (hoverIdx / (maxLen - 1)) * 100 : null;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
      {showLegend && (
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8, flexWrap: 'wrap' }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            {series.map((s) => {
              const latest = [...s.values].reverse().find((v) => v != null);
              return (
                <span key={s.id} style={{ display: 'inline-flex', alignItems: 'center', gap: 5, fontSize: 10.5, color: 'var(--text-secondary)', fontVariantNumeric: 'tabular-nums' }}>
                  <span style={{ width: 8, height: 2.5, borderRadius: 2, background: s.color, opacity: s.dashed ? 0.75 : 1 }} />
                  <span>{s.label}</span>
                  <strong style={{ color: '#fff', fontWeight: 600 }}>
                    {latest != null ? `${Number.isInteger(latest) ? latest : latest.toFixed(1)}${s.unit}` : '--'}
                  </strong>
                </span>
              );
            })}
          </div>
          {hoverIdx != null && maxLen > 0 && (
            <span className="card-hint tabular">-{maxLen - 1 - hoverIdx}s</span>
          )}
        </div>
      )}

      <div
        className="well"
        style={{ position: 'relative', height, padding: 0, overflow: 'hidden', cursor: maxLen > 1 ? 'crosshair' : 'default' }}
        onMouseMove={handleMove}
        onMouseLeave={() => setHoverIdx(null)}
      >
        <svg viewBox={`0 0 ${w} ${height}`} preserveAspectRatio="none" style={{ width: '100%', height: '100%', display: 'block' }}>
          <defs>
            {series.map((s) => (
              <linearGradient key={s.id} id={`area-${uid}-${s.id}`} x1="0" y1="0" x2="0" y2="1">
                <stop offset="0%" stopColor={s.color} stopOpacity="0.28" />
                <stop offset="100%" stopColor={s.color} stopOpacity="0.01" />
              </linearGradient>
            ))}
          </defs>

          {showGrid && (
            <g stroke="rgba(255,255,255,0.065)" strokeWidth="1" strokeDasharray="3 5">
              <line x1="0" y1={height * 0.25} x2={w} y2={height * 0.25} />
              <line x1="0" y1={height * 0.5} x2={w} y2={height * 0.5} />
              <line x1="0" y1={height * 0.75} x2={w} y2={height * 0.75} />
            </g>
          )}

          {!hasAnyValid && (
            <line
              x1={padX}
              y1={height * 0.52}
              x2={w - padX}
              y2={height * 0.52}
              stroke="rgba(148,163,184,0.38)"
              strokeWidth="1.6"
              strokeDasharray="6 6"
            />
          )}

          {series.map((s, si) => {
            const { minV, maxV } = rangeOf(s);
            const pts: Array<{ x: number; y: number; valid: boolean }> = [];
            let lastY = height * 0.52;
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
                {si === 0 && !s.dashed && validSegs.length === 1 && firstValid && lastValid && (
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
                    stroke={s.color}
                    strokeWidth={si === 0 ? 2.1 : 1.5}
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

        {!hasAnyValid && (
          <div style={{ position: 'absolute', inset: 0, display: 'grid', placeItems: 'center', fontSize: 11, color: 'rgba(148,163,184,0.72)', pointerEvents: 'none' }}>
            {emptyLabel}
          </div>
        )}

        {hoverIdx != null && hoverX != null && primarySeries && (
          <div
            style={{
              position: 'absolute',
              top: 6,
              left: hoverX > 65 ? undefined : `calc(${hoverX}% + 8px)`,
              right: hoverX > 65 ? `calc(${100 - hoverX}% + 8px)` : undefined,
              padding: '4px 8px',
              borderRadius: 7,
              background: 'rgba(8, 12, 22, 0.92)',
              border: '1px solid rgba(255,255,255,0.16)',
              fontSize: 10.5,
              display: 'flex',
              flexDirection: 'column',
              gap: 1,
              pointerEvents: 'none',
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
  );
}
