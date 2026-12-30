import { useEffect, useRef, useState } from 'react';
import type { FanCurvePoint } from '../types/contracts';

interface FanCurveEditorProps {
  points: FanCurvePoint[];
  accentColor: string;
  liveTempC?: number | null;
  selectedIdx?: number;
  recommendedPoints?: FanCurvePoint[];
  onSelectPoint?: (idx: number) => void;
  onChange: (next: FanCurvePoint[]) => void;
}

const H = 256;
const PAD_L = 42;
const PAD_R = 22;
const PAD_T = 26;
const PAD_B = 26;
const MIN_T = 30;
const MAX_T = 100;
const MAX_POINTS = 7;

function sampleDuty(points: FanCurvePoint[], tempC: number): number {
  if (!points.length) return 40;
  if (tempC <= points[0].tempC) return points[0].dutyPercent;
  const last = points[points.length - 1];
  if (tempC >= last.tempC) return last.dutyPercent;
  for (let i = 0; i < points.length - 1; i++) {
    const a = points[i];
    const b = points[i + 1];
    if (tempC >= a.tempC && tempC <= b.tempC) {
      const f = (tempC - a.tempC) / Math.max(1, b.tempC - a.tempC);
      return Math.round(a.dutyPercent + (b.dutyPercent - a.dutyPercent) * f);
    }
  }
  return last.dutyPercent;
}

function expandFullSpan(pts: FanCurvePoint[]): FanCurvePoint[] {
  if (!pts.length) return [];
  const out = [...pts];
  if (out[0].tempC > MIN_T) {
    out.unshift({ tempC: MIN_T, dutyPercent: out[0].dutyPercent });
  }
  const last = out[out.length - 1];
  if (last.tempC < MAX_T) {
    out.push({ tempC: MAX_T, dutyPercent: last.dutyPercent });
  }
  return out;
}

/**
 * Full-width responsive interactive fan curve plot matching FanCurveWorkspaceV2.xaml.
 * Uses ResizeObserver so the SVG viewBox matches its exact container width with zero side whitespace.
 * Supports: click empty canvas to add node (up to 7), drag nodes, hover highlight.
 */
export function FanCurveEditor({
  points,
  accentColor,
  liveTempC,
  selectedIdx = 0,
  recommendedPoints,
  onSelectPoint,
  onChange,
}: FanCurveEditorProps) {
  const wrapRef = useRef<HTMLDivElement | null>(null);
  const svgRef = useRef<SVGSVGElement | null>(null);
  const [plotWidth, setPlotWidth] = useState<number>(940);
  const [dragIdx, setDragIdx] = useState<number | null>(null);
  const [hoverIdx, setHoverIdx] = useState<number | null>(null);

  useEffect(() => {
    const el = wrapRef.current;
    if (!el) return;
    const sync = () => {
      const w = Math.round(el.clientWidth);
      if (w >= 480) setPlotWidth(w);
    };
    sync();
    const ro = new ResizeObserver(sync);
    ro.observe(el);
    return () => ro.disconnect();
  }, []);

  const toX = (t: number) => PAD_L + ((t - MIN_T) / (MAX_T - MIN_T)) * (plotWidth - PAD_L - PAD_R);
  const toY = (d: number) => H - PAD_B - (d / 100) * (H - PAD_T - PAD_B);

  const fromClient = (clientX: number, clientY: number, idx: number) => {
    const svg = svgRef.current;
    if (!svg) return;
    const rect = svg.getBoundingClientRect();
    const x = ((clientX - rect.left) / rect.width) * plotWidth;
    const y = ((clientY - rect.top) / rect.height) * H;
    let tempC = Math.round(MIN_T + ((x - PAD_L) / (plotWidth - PAD_L - PAD_R)) * (MAX_T - MIN_T));
    const dutyPercent = Math.round(Math.max(0, Math.min(100, (1 - (y - PAD_T) / (H - PAD_T - PAD_B)) * 100)));

    const prevT = idx > 0 ? points[idx - 1].tempC + 2 : MIN_T;
    const nextT = idx < points.length - 1 ? points[idx + 1].tempC - 2 : MAX_T;
    tempC = Math.max(prevT, Math.min(nextT, tempC));

    const updated = points.map((p, i) => (i === idx ? { tempC, dutyPercent } : p));
    onChange(updated);
  };

  const handleCanvasDown = (e: React.PointerEvent<SVGRectElement>) => {
    if (points.length >= MAX_POINTS) return;
    const svg = svgRef.current;
    if (!svg) return;
    const rect = svg.getBoundingClientRect();
    const x = ((e.clientX - rect.left) / rect.width) * plotWidth;
    const y = ((e.clientY - rect.top) / rect.height) * H;
    const tempC = Math.round(Math.max(MIN_T, Math.min(MAX_T, MIN_T + ((x - PAD_L) / (plotWidth - PAD_L - PAD_R)) * (MAX_T - MIN_T))));
    const dutyPercent = Math.round(Math.max(0, Math.min(100, (1 - (y - PAD_T) / (H - PAD_T - PAD_B)) * 100)));

    if (points.some((p) => Math.abs(p.tempC - tempC) < 3)) return;
    const next = [...points, { tempC, dutyPercent }].sort((a, b) => a.tempC - b.tempC);
    const insertedIdx = next.findIndex((p) => p.tempC === tempC);
    onChange(next);
    if (insertedIdx >= 0) {
      onSelectPoint?.(insertedIdx);
      setDragIdx(insertedIdx);
      svg.setPointerCapture(e.pointerId);
    }
  };

  const fullPts = expandFullSpan(points);
  const fullRecPts = recommendedPoints ? expandFullSpan(recommendedPoints) : [];
  const pathD = fullPts.map((p, i) => `${i === 0 ? 'M' : 'L'} ${toX(p.tempC).toFixed(1)} ${toY(p.dutyPercent).toFixed(1)}`).join(' ');
  const areaD = fullPts.length
    ? `${pathD} L ${toX(fullPts[fullPts.length - 1].tempC).toFixed(1)} ${H - PAD_B} L ${toX(fullPts[0].tempC).toFixed(1)} ${H - PAD_B} Z`
    : '';
  const recD = fullRecPts.length
    ? fullRecPts.map((p, i) => `${i === 0 ? 'M' : 'L'} ${toX(p.tempC).toFixed(1)} ${toY(p.dutyPercent).toFixed(1)}`).join(' ')
    : undefined;
  const hasMinEdgeAnchor = points.length > 0 && points[0].tempC > MIN_T;
  const hasMaxEdgeAnchor = points.length > 0 && points[points.length - 1].tempC < MAX_T;

  const clampedLiveT = liveTempC != null ? Math.max(MIN_T, Math.min(MAX_T, liveTempC)) : null;
  const liveDuty = clampedLiveT != null ? sampleDuty(points, clampedLiveT) : null;
  const gradId = `fanAreaGrad-${accentColor.replace('#', '')}`;

  return (
    <div ref={wrapRef} style={{ width: '100%', height: H }}>
      <svg
        ref={svgRef}
        viewBox={`0 0 ${plotWidth} ${H}`}
        style={{ width: '100%', height: H, display: 'block', touchAction: 'none' }}
        onPointerMove={(e) => {
          if (dragIdx !== null) fromClient(e.clientX, e.clientY, dragIdx);
        }}
        onPointerUp={() => setDragIdx(null)}
        onPointerLeave={() => {
          setDragIdx(null);
          setHoverIdx(null);
        }}
        aria-label="交互式风扇曲线编辑器"
      >
        <defs>
          <linearGradient id={gradId} x1="0" y1="0" x2="0" y2="1">
            <stop offset="0%" stopColor={accentColor} stopOpacity="0.34" />
            <stop offset="100%" stopColor={accentColor} stopOpacity="0.01" />
          </linearGradient>
        </defs>

        {/* Horizontal gridlines + Y labels */}
        {[0, 25, 50, 75, 100].map((d) => (
          <g key={d}>
            <line x1={PAD_L} y1={toY(d)} x2={plotWidth - PAD_R} y2={toY(d)} stroke="rgba(255,255,255,0.1)" strokeDasharray="3 5" />
            <text x={PAD_L - 8} y={toY(d) + 4} textAnchor="end" fontSize="11" fill="rgba(226,232,244,0.56)" className="tabular">
              {d}%
            </text>
          </g>
        ))}

        {/* Vertical gridlines + X labels */}
        {[30, 45, 60, 75, 90, 100].map((t) => (
          <g key={t}>
            <line x1={toX(t)} y1={PAD_T} x2={toX(t)} y2={H - PAD_B} stroke="rgba(255,255,255,0.075)" strokeDasharray="3 5" />
            <text x={toX(t)} y={H - 9} textAnchor="middle" fontSize="11" fill="rgba(226,232,244,0.56)" className="tabular">
              {t}°C
            </text>
          </g>
        ))}

        {/* Clickable transparent hit area for inserting new node on empty canvas */}
        <rect
          x={PAD_L}
          y={PAD_T}
          width={plotWidth - PAD_L - PAD_R}
          height={H - PAD_T - PAD_B}
          fill="transparent"
          style={{ cursor: 'default' }}
          onPointerDown={handleCanvasDown}
        />

        {recD && (
          <path d={recD} fill="none" stroke="rgba(255,255,255,0.34)" strokeWidth="1.6" strokeDasharray="4 4" pointerEvents="none" />
        )}
        <path d={areaD} fill={`url(#${gradId})`} pointerEvents="none" style={{ transition: 'd 0.14s ease' }} />
        <path d={pathD} fill="none" stroke={accentColor} strokeWidth="2.8" strokeLinejoin="round" strokeLinecap="round" pointerEvents="none" />

        {hasMinEdgeAnchor && (
          <circle cx={toX(MIN_T)} cy={toY(points[0].dutyPercent)} r="3.2" fill="rgba(255,255,255,0.42)" stroke={accentColor} strokeWidth="1.2" pointerEvents="none" />
        )}
        {hasMaxEdgeAnchor && (
          <circle cx={toX(MAX_T)} cy={toY(points[points.length - 1].dutyPercent)} r="3.2" fill="rgba(255,255,255,0.42)" stroke={accentColor} strokeWidth="1.2" pointerEvents="none" />
        )}

        {clampedLiveT != null && liveDuty != null && (
          <g pointerEvents="none">
            <line x1={toX(clampedLiveT)} y1={PAD_T} x2={toX(clampedLiveT)} y2={H - PAD_B} stroke="#fff" strokeWidth="1" strokeDasharray="4 4" opacity="0.38" />
            <line x1={PAD_L} y1={toY(liveDuty)} x2={plotWidth - PAD_R} y2={toY(liveDuty)} stroke="#fff" strokeWidth="1" strokeDasharray="4 4" opacity="0.26" />
            <circle cx={toX(clampedLiveT)} cy={toY(liveDuty)} r="9" fill="rgba(52,211,153,0.22)" />
            <circle cx={toX(clampedLiveT)} cy={toY(liveDuty)} r="4.5" fill="#34d399" stroke="#fff" strokeWidth="1.6" />
            <text x={toX(clampedLiveT)} y={Math.min(H - PAD_B - 8, toY(liveDuty) + 21)} textAnchor="middle" fontSize="11" fill="#6ee7b7" fontWeight="600" className="tabular">
              实时 {clampedLiveT.toFixed(0)}°C / {liveDuty}%
            </text>
          </g>
        )}

        {points.map((p, idx) => {
          const isSel = idx === selectedIdx;
          const isHot = dragIdx === idx || hoverIdx === idx || isSel;
          return (
            <g
              key={idx}
              style={{ cursor: 'default' }}
              onPointerEnter={() => setHoverIdx(idx)}
              onPointerLeave={() => setHoverIdx((cur) => (cur === idx ? null : cur))}
              onPointerDown={(e) => {
                e.stopPropagation();
                e.currentTarget.setPointerCapture(e.pointerId);
                onSelectPoint?.(idx);
                setDragIdx(idx);
              }}
            >
              <circle
                cx={toX(p.tempC)}
                cy={toY(p.dutyPercent)}
                r={isHot ? 14 : 9}
                fill={accentColor}
                fillOpacity={isHot ? 0.3 : 0.16}
                style={{ transition: 'r 0.16s ease, fill-opacity 0.16s ease' }}
              />
              <circle
                cx={toX(p.tempC)}
                cy={toY(p.dutyPercent)}
                r={isSel ? 6.8 : 5.6}
                fill="#fff"
                stroke={accentColor}
                strokeWidth="2.5"
                style={{ transition: 'r 0.14s ease' }}
              />
              <text
                x={toX(p.tempC)}
                y={Math.max(16, toY(p.dutyPercent) - 14)}
                textAnchor="middle"
                fontSize="11.5"
                fontWeight={isSel ? '650' : '500'}
                fill={isSel ? '#ffffff' : 'rgba(241,245,249,0.88)'}
                className="tabular"
              >
                {p.tempC}° / {p.dutyPercent}%
              </text>
            </g>
          );
        })}
      </svg>
    </div>
  );
}
