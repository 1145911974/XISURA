import { useState, type ReactNode } from 'react';
import { ParamHelpPopover } from './ParamHelpPopover';

interface HelpSpec {
  effect: string;
  safeRange: string;
  risk: string;
  recommended: string;
}

interface ProSliderProps {
  label: string;
  description?: string;
  value: number;
  min: number;
  max: number;
  step?: number;
  unit: string;
  recommended?: number;
  compact?: boolean;
  variant?: 'row-v2' | 'compact' | 'default';
  icon?: ReactNode;
  accessory?: ReactNode;
  trailingWidth?: number;
  formatValue?: (v: number) => string;
  formatBoxValue?: (v: number) => string;
  showCurrentAbove?: boolean;
  disabled?: boolean;
  help?: HelpSpec;
  onChange: (next: number) => void;
}

/**
 * 1:1 PerformanceParameterRowV2 + PerformanceTuningRailV2:
 * - variant="row-v2": exact 102px height, 5-column layout (56 | 157 | 1fr | 98 | trailingWidth)
 * - compact: stacked head + stepper + tuning rail for narrow GPU / Fan columns
 */
export function ProSlider({
  label,
  description,
  value,
  min,
  max,
  step = 1,
  unit,
  recommended,
  compact = false,
  variant,
  icon,
  accessory,
  trailingWidth = 52,
  formatValue,
  formatBoxValue,
  showCurrentAbove = true,
  disabled = false,
  help,
  onChange,
}: ProSliderProps) {
  const mode = variant ?? (compact ? 'compact' : 'default');
  const clamp = (v: number) => Math.max(min, Math.min(max, Math.round(v / step) * step));
  const [editing, setEditing] = useState(false);
  const [draft, setDraft] = useState('');
  const pct = max > min ? Math.max(0, Math.min(100, ((value - min) / (max - min)) * 100)) : 0;
  const recPct = recommended != null && max > min ? Math.max(1, Math.min(99, ((recommended - min) / (max - min)) * 100)) : null;
  const isRecMatch = recommended != null && value === recommended;
  const display = formatValue ? formatValue(value) : `${value}${unit ? ` ${unit}` : ''}`;
  const boxDisplay = formatBoxValue ? formatBoxValue(value) : `${value}`;

  const commitDraft = () => {
    setEditing(false);
    const n = Number(draft.trim());
    if (draft.trim() !== '' && Number.isFinite(n)) onChange(clamp(n));
  };

  const handleWheel = (e: React.WheelEvent) => {
    if (disabled) return;
    if (Math.abs(e.deltaY) < 1) return;
    e.preventDefault();
    onChange(clamp(value + (e.deltaY < 0 ? step : -step)));
  };

  const renderRail = (withTopLabel: boolean, labelSize = 14) => (
    <div style={{ display: 'flex', flexDirection: 'column', width: '100%', opacity: disabled ? 0.48 : 1 }}>
      {withTopLabel && (
        <div style={{ position: 'relative', height: 22, pointerEvents: 'none' }}>
          <span
            className="tabular"
            style={{
              position: 'absolute',
              left: `${pct}%`,
              transform: pct < 12 ? 'translateX(0)' : pct > 88 ? 'translateX(-100%)' : 'translateX(-50%)',
              bottom: 2,
              fontSize: 15,
              fontWeight: 600,
              color: '#F8FBFF',
              whiteSpace: 'nowrap',
            }}
          >
            {display}
          </span>
        </div>
      )}

      <div style={{ position: 'relative', height: 20, display: 'flex', alignItems: 'center' }}>
        <input
          type="range"
          className="pro-range v2"
          aria-label={label}
          min={min}
          max={max}
          step={step}
          value={value}
          disabled={disabled}
          style={{
            background: `linear-gradient(90deg, var(--accent) 0%, var(--accent) ${pct}%, rgba(255,255,255,0.16) ${pct}%, rgba(255,255,255,0.16) 100%)`,
          }}
          onChange={(e) => onChange(Number(e.target.value))}
        />
        {recPct != null && (
          <span
            className={`pro-slider-rec-tick v2 ${isRecMatch ? 'matched' : ''}`}
            style={{ left: `${recPct}%` }}
            title={`推荐值：${recommended}${unit}`}
          />
        )}
      </div>

      <div
        className="tabular"
        style={{
          display: 'flex',
          justifyContent: 'space-between',
          fontSize: labelSize,
          color: 'rgba(229,233,240,0.68)',
          marginTop: 2,
          pointerEvents: 'none',
        }}
      >
        <span>{min}{unit && labelSize <= 12 ? unit : ''}</span>
        {recommended != null && (
          <span>推荐 {recommended}{unit && labelSize <= 12 ? unit : ''}</span>
        )}
        <span>{max}{unit && labelSize <= 12 ? unit : ''}</span>
      </div>
    </div>
  );

  if (mode === 'row-v2') {
    return (
      <div
        style={{
          height: 102,
          display: 'grid',
          gridTemplateColumns: `56px 160px 1fr 98px ${trailingWidth}px`,
          columnGap: 12,
          alignItems: 'center',
        }}
      >
        <div style={{ width: 40, height: 42, display: 'grid', placeItems: 'center', justifySelf: 'center' }}>
          {icon}
        </div>

        <div style={{ display: 'flex', flexDirection: 'column', gap: 5, minWidth: 0 }}>
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
            <span style={{ fontSize: 19, fontWeight: 600, color: '#F8FBFF', whiteSpace: 'nowrap' }}>{label}</span>
            {help && (
              <ParamHelpPopover
                title={label}
                effect={help.effect}
                safeRange={help.safeRange}
                risk={help.risk}
                recommended={help.recommended}
              />
            )}
          </div>
          {description && (
            <span style={{ fontSize: 14, color: 'rgba(229,233,240,0.72)', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
              {description}
            </span>
          )}
        </div>

        <div style={{ padding: '0 8px' }}>
          {renderRail(showCurrentAbove, 14)}
        </div>

        <input
          type="text"
          className="perf-value-box-v2 tabular"
          value={editing ? draft : boxDisplay}
          disabled={disabled}
          aria-label={`${label} 数值`}
          onFocus={() => {
            setDraft(String(value));
            setEditing(true);
          }}
          onChange={(e) => setDraft(e.target.value)}
          onBlur={commitDraft}
          onWheel={handleWheel}
          onKeyDown={(e) => {
            if (e.key === 'Enter') {
              e.currentTarget.blur();
            } else if (e.key === 'Escape') {
              setEditing(false);
              e.currentTarget.blur();
            }
          }}
        />

        <div style={{ display: 'flex', alignItems: 'center', gap: 8, justifyContent: 'flex-start' }}>
          {unit && <span style={{ fontSize: 16, color: 'rgba(229,233,240,0.72)', whiteSpace: 'nowrap' }}>{unit}</span>}
          {accessory}
        </div>
      </div>
    );
  }

  const stepper = (
    <div className="stepper-box" style={{ width: mode === 'compact' ? 114 : 124, height: 36 }} onWheel={handleWheel}>
      <button
        type="button"
        className="stepper-btn"
        aria-label={`降低 ${label}`}
        onClick={() => onChange(clamp(value - step))}
      >
        −
      </button>
      <span className="stepper-val">{formatBoxValue ? formatBoxValue(value) : display}</span>
      <button
        type="button"
        className="stepper-btn"
        aria-label={`提高 ${label}`}
        onClick={() => onChange(clamp(value + step))}
      >
        +
      </button>
    </div>
  );

  if (mode === 'compact') {
    return (
      <div style={{ display: 'flex', flexDirection: 'column', gap: 8, width: '100%' }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8 }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 2, minWidth: 0 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 7 }}>
              <span style={{ fontSize: 14, fontWeight: 560, color: '#F8FBFF' }}>{label}</span>
              {help && (
                <ParamHelpPopover
                  title={label}
                  effect={help.effect}
                  safeRange={help.safeRange}
                  risk={help.risk}
                  recommended={help.recommended}
                />
              )}
              {accessory}
            </div>
            {description && <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.62)' }}>{description}</span>}
          </div>
          {stepper}
        </div>
        {renderRail(false, 11.5)}
      </div>
    );
  }

  return (
    <div className="pro-slider-row">
      <div className="pro-slider-label">
        <div className="pro-slider-name-row">
          <span className="pro-slider-name">{label}</span>
          {help && (
            <ParamHelpPopover
              title={label}
              effect={help.effect}
              safeRange={help.safeRange}
              risk={help.risk}
              recommended={help.recommended}
            />
          )}
        </div>
        {description && <span className="pro-slider-desc">{description}</span>}
      </div>
      {renderRail(false, 12)}
      {stepper}
    </div>
  );
}
