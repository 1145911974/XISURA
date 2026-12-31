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
  accentFill?: string;
  help?: HelpSpec;
  onChange: (next: number) => void;
}

/**
 * Unified Liquid Capsule Slider (图二 Style):
 * - Full-pill dark translucent track with crisp-edge left-to-right gradient fill
 * - Left bold label + right bold tabular readout directly inside the capsule
 * - Native smooth drag, keyboard, and mouse-wheel stepping (zero non-native cursors)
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
  disabled = false,
  accentFill,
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

  const renderCapsule = (height: number, fontSize: number, showScale: boolean, scaleSize = 11.5) => (
    <div style={{ display: 'flex', flexDirection: 'column', width: '100%', gap: 4 }}>
      <div
        className={`liquid-capsule-slider ${disabled ? 'is-disabled' : ''}`}
        style={{ height }}
        onWheel={handleWheel}
      >
        <div
          className="liquid-capsule-fill"
          style={{
            width: `${pct}%`,
            ...(accentFill ? { background: accentFill } : {}),
          }}
        />
        {recPct != null && (
          <span
            className={`liquid-capsule-rec ${isRecMatch ? 'matched' : ''}`}
            style={{ left: `${recPct}%` }}
            title={`推荐值：${recommended}${unit}`}
          />
        )}
        <div className="liquid-capsule-content" style={{ fontSize }}>
          <span style={{ whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
            {label}
          </span>
          <span className="tabular" style={{ whiteSpace: 'nowrap', flexShrink: 0 }}>
            {display}
          </span>
        </div>
        <input
          type="range"
          className="liquid-capsule-input"
          aria-label={label}
          min={min}
          max={max}
          step={step}
          value={value}
          disabled={disabled}
          onChange={(e) => onChange(Number(e.target.value))}
        />
      </div>

      {showScale && (
        <div
          className="tabular"
          style={{
            display: 'flex',
            justifyContent: 'space-between',
            fontSize: scaleSize,
            color: 'rgba(229,233,240,0.62)',
            padding: '0 6px',
            pointerEvents: 'none',
          }}
        >
          <span>{min}{unit && scaleSize <= 12 ? unit : ''}</span>
          {recommended != null && (
            <span>推荐 {recommended}{unit && scaleSize <= 12 ? unit : ''}</span>
          )}
          <span>{max}{unit && scaleSize <= 12 ? unit : ''}</span>
        </div>
      )}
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
          {renderCapsule(38, 13, true, 12)}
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

  const miniStepBtn = (delta: number, sym: string, aria: string) => (
    <button
      type="button"
      className="btn btn-sm"
      disabled={disabled}
      aria-label={aria}
      style={{
        width: 28,
        height: 32,
        padding: 0,
        borderRadius: 999,
        display: 'grid',
        placeItems: 'center',
        fontSize: 15,
        flexShrink: 0,
        cursor: 'default',
      }}
      onClick={() => onChange(clamp(value + delta))}
    >
      {sym}
    </button>
  );

  if (mode === 'compact') {
    const hasTopRow = Boolean(accessory || description);
    return (
      <div style={{ display: 'flex', flexDirection: 'column', gap: 6, width: '100%' }}>
        {hasTopRow && (
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8, minHeight: 20 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 7, minWidth: 0 }}>
              {description && (
                <span style={{ fontSize: 11.5, color: 'rgba(229,233,240,0.68)', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                  {description}
                </span>
              )}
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
            {accessory && <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6, flexShrink: 0 }}>{accessory}</div>}
          </div>
        )}
        <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
          {miniStepBtn(-step, '−', `降低 ${label}`)}
          <div style={{ flex: 1, minWidth: 0 }}>
            {renderCapsule(34, 12.5, true, 11)}
          </div>
          {miniStepBtn(step, '+', `提高 ${label}`)}
          {!hasTopRow && help && (
            <div style={{ flexShrink: 0, display: 'inline-flex', alignItems: 'center', marginBottom: 18 }}>
              <ParamHelpPopover
                title={label}
                effect={help.effect}
                safeRange={help.safeRange}
                risk={help.risk}
                recommended={help.recommended}
              />
            </div>
          )}
        </div>
      </div>
    );
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 6, width: '100%' }}>
      {(help || description) && (
        <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
          {description && <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.68)' }}>{description}</span>}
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
      )}
      <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
        {miniStepBtn(-step, '−', `降低 ${label}`)}
        <div style={{ flex: 1, minWidth: 0 }}>
          {renderCapsule(36, 13, true, 11.5)}
        </div>
        {miniStepBtn(step, '+', `提高 ${label}`)}
      </div>
    </div>
  );
}
