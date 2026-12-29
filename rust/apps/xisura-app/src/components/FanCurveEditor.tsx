import { useRef, useState } from 'react';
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

const W = 740;
const H = 290;
const PAD_L = 44;
const PAD_R = 20;
const PAD_T = 28;
const PAD_B = 30;
const MIN_T = 30;
const MAX_T = 100;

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

/**
 * Borderless interactive fan curve plot matching FanCurveWorkspaceV2.xaml (310px tall).
 * Renders directly on the parent glass-card surface with optional dashed recommended curve.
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
  const svgRef = useRef<SVGSVGElement | null>(null);
  const [dragIdx, setDragIdx] = useState<number | null>(null);

  const toX = (t: number) => PAD_L + ((t - MIN_T) / (MAX_T - MIN_T)) * (W - PAD_L - PAD_R);
  const toY = (d: number) => H - PAD_B - (d / 100) * (H - PAD_T - PAD_B);

  const fromClient = (clientX: number, clientY: number, idx: number) => {
    const svg = svgRef.current;
    if (!svg) return;
    const rect = svg.getBoundingClientRect();
    const x = ((clientX - rect.left) / rect.width) * W;
    const y = ((clientY - rect.top) / rect.height) * H;
    let tempC = Math.round(MIN_T + ((x - PAD_L) / (W - PAD_L - PAD_R)) * (MAX_T - MIN_T));
    const dutyPercent = Math.round(Math.max(0, Math.min(100, (1 - (y - PAD_T) / (H - PAD_T - PAD_B)) * 100)));

    const prevT = idx > 0 ? points[idx - 1].tempC + 2 : MIN_T;
    const nextT = idx < points.length - 1 ? points[idx + 1].tempC - 2 : MAX_T;
    tempC = Math.max(prevT, Math.min(nextT, tempC));

    const updated = points.map((p, i) => (i === idx ? { tempC, dutyPercent } : p));
    onChange(updated);
  };

  const pathD = points.map((p, i) => `${i === 0 ? 'M' : 'L'} ${toX(p.tempC)} ${toY(p.dutyPercent)}`).join(' ');
  const areaD = `${pathD} L ${toX(points[points.length - 1].tempC)} ${H - PAD_B} L ${toX(points[0].tempC)} ${H - PAD_B} Z`;
  const recD = recommendedPoints?.map((p, i) => `${i === 0 ? 'M' : 'L'} ${toX(p.tempC)} ${toY(p.dutyPercent)}`).join(' ');

  const clampedLiveT = liveTempC != null ? Math.max(MIN_T, Math.min(MAX_T, liveTempC)) : null;
  const liveDuty = clampedLiveT != null ? sampleDuty(points, clampedLiveT) : null;

  return (
    <svg
      ref={svgRef}
      viewBox={`0 0 ${W} ${H}`}
      style={{ width: '100%', height: 290, display: 'block', touchAction: 'none' }}
      onPointerMove={(e) => {
        if (dragIdx !== null) fromClient(e.clientX, e.clientY, dragIdx);
      }}
      onPointerUp={() => setDragIdx(null)}
      onPointerLeave={() => setDragIdx(null)}
      aria-label="交互式风扇曲线编辑器"
    >
      <defs>
        <linearGradient id={`fanAreaGrad-${accentColor.replace('#', '')}`} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0%" stopColor={accentColor} stopOpacity="0.32" />
          <stop offset="100%" stopColor={accentColor} stopOpacity="0.01" />
        </linearGradient>
      </defs>

      {[0, 25, 50, 75, 100].map((d) => (
        <g key={d}>
          <line x1={PAD_L} y1={toY(d)} x2={W - PAD_R} y2={toY(d)} stroke="rgba(255,255,255,0.1)" strokeDasharray="3 5" />
          <text x={PAD_L - 8} y={toY(d) + 4} textAnchor="end" fontSize="11" fill="rgba(226,232,244,0.52)" className="tabular">
            {d}%
          </text>
        </g>
      ))}
      {[30, 45, 60, 75, 90, 100].map((t) => (
        <g key={t}>
          <line x1={toX(t)} y1={PAD_T} x2={toX(t)} y2={H - PAD_B} stroke="rgba(255,255,255,0.07)" strokeDasharray="3 5" />
          <text x={toX(t)} y={H - 9} textAnchor="middle" fontSize="11" fill="rgba(226,232,244,0.52)" className="tabular">
            {t}°C
          </text>
        </g>
      ))}

      {recD && (
        <path d={recD} fill="none" stroke="rgba(255,255,255,0.34)" strokeWidth="1.6" strokeDasharray="4 4" />
      )}
      <path d={areaD} fill={`url(#fanAreaGrad-${accentColor.replace('#', '')})`} />
      <path d={pathD} fill="none" stroke={accentColor} strokeWidth="2.8" strokeLinejoin="round" strokeLinecap="round" />

      {clampedLiveT != null && liveDuty != null && (
        <g pointerEvents="none">
          <line x1={toX(clampedLiveT)} y1={PAD_T} x2={toX(clampedLiveT)} y2={H - PAD_B} stroke="#fff" strokeWidth="1" strokeDasharray="4 4" opacity="0.4" />
          <line x1={PAD_L} y1={toY(liveDuty)} x2={W - PAD_R} y2={toY(liveDuty)} stroke="#fff" strokeWidth="1" strokeDasharray="4 4" opacity="0.28" />
          <circle cx={toX(clampedLiveT)} cy={toY(liveDuty)} r="9" fill="rgba(52,211,153,0.22)" />
          <circle cx={toX(clampedLiveT)} cy={toY(liveDuty)} r="4.5" fill="#34d399" stroke="#fff" strokeWidth="1.6" />
          <text x={toX(clampedLiveT)} y={toY(liveDuty) + 20} textAnchor="middle" fontSize="11" fill="#6ee7b7" fontWeight="600" className="tabular">
            实时 {clampedLiveT.toFixed(0)}°C / {liveDuty}%
          </text>
        </g>
      )}

      {points.map((p, idx) => {
        const isSel = idx === selectedIdx;
        return (
          <g
            key={idx}
            style={{ cursor: 'grab' }}
            onPointerDown={(e) => {
              e.currentTarget.setPointerCapture(e.pointerId);
              onSelectPoint?.(idx);
              setDragIdx(idx);
            }}
          >
            <circle cx={toX(p.tempC)} cy={toY(p.dutyPercent)} r={dragIdx === idx || isSel ? 12 : 8} fill={accentColor} fillOpacity="0.26" />
            <circle cx={toX(p.tempC)} cy={toY(p.dutyPercent)} r={isSel ? 6.5 : 5.5} fill="#fff" stroke={accentColor} strokeWidth="2.4" />
            <text x={toX(p.tempC)} y={toY(p.dutyPercent) - 14} textAnchor="middle" fontSize="11" fill="#f1f5f9" className="tabular">
              {p.tempC}° / {p.dutyPercent}%
            </text>
          </g>
        );
      })}
    </svg>
  );
}
