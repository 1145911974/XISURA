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
  formatValue?: (v: number) => string;
  help?: HelpSpec;
  onChange: (next: number) => void;
}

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
  formatValue,
  help,
  onChange,
}: ProSliderProps) {
  const clamp = (v: number) => Math.max(min, Math.min(max, Math.round(v / step) * step));
  const pct = max > min ? ((value - min) / (max - min)) * 100 : 0;
  const recPct = recommended != null && max > min ? ((recommended - min) / (max - min)) * 100 : null;
  const display = formatValue ? formatValue(value) : `${value}${unit ? ` ${unit}` : ''}`;

  const stepper = (
    <div className="stepper-box" style={compact ? { width: 112 } : undefined}>
      <button
        type="button"
        className="stepper-btn"
        aria-label={`降低 ${label}`}
        onClick={() => onChange(clamp(value - step))}
      >
        −
      </button>
      <span className="stepper-val">{display}</span>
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

  const track = (
    <div className="pro-slider-track-wrap">
      <div className="pro-slider-rail">
        <input
          type="range"
          className="pro-range"
          aria-label={label}
          min={min}
          max={max}
          step={step}
          value={value}
          style={{
            background: `linear-gradient(90deg, var(--accent) 0%, var(--accent) ${pct}%, rgba(255,255,255,0.14) ${pct}%, rgba(255,255,255,0.14) 100%)`,
          }}
          onChange={(e) => onChange(Number(e.target.value))}
        />
        {recPct != null && (
          <span
            className="pro-slider-rec-tick"
            style={{ left: `${Math.max(1, Math.min(99, recPct))}%` }}
            title={`推荐值：${recommended}${unit}`}
          />
        )}
      </div>
      <div className="pro-slider-scale">
        <span>{min}{unit}</span>
        {recommended != null && (
          <span style={{ color: 'rgba(255,255,255,0.62)' }}>推荐 {recommended}{unit}</span>
        )}
        <span>{max}{unit}</span>
      </div>
    </div>
  );

  if (compact) {
    return (
      <div className="pro-slider-row compact">
        <div className="pro-slider-compact-head">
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
          {stepper}
        </div>
        {track}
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

      {track}
      {stepper}
    </div>
  );
}
