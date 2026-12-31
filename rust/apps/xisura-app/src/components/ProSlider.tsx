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
 * Unified XISURA Final Slider System:
 * - Unidirectional (`!(min < 0 && max > 0)`): **Scheme D — 纤细标尺 + 悬浮气泡**
 * - Bipolar (`min < 0 && max > 0`): **Scheme A — 零点居中双向液态胶囊** (ice-blue negative, emerald positive, clickable 归零 0)
 * - Native default cursors everywhere, smooth drag + keyboard + mouse-wheel support.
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
  help,
  onChange,
}: ProSliderProps) {
  const mode = variant ?? (compact ? 'compact' : 'default');
  const clamp = (v: number) => Math.max(min, Math.min(max, Math.round(v / step) * step));
  const [editing, setEditing] = useState(false);
  const [draft, setDraft] = useState('');
  const isBipolar = min < 0 && max > 0;
  const pct = max > min ? Math.max(0, Math.min(100, ((value - min) / (max - min)) * 100)) : 0;
  const recPct = recommended != null && max > min ? Math.max(1, Math.min(99, ((recommended - min) / (max - min)) * 100)) : null;
  const rawDisplay = formatValue ? formatValue(value) : `${value}${unit ? ` ${unit}` : ''}`;
  const signedDisplay = isBipolar && value > 0 && !rawDisplay.startsWith('+') ? `+${rawDisplay}` : rawDisplay;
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

  const renderBipolarCapsule = (height = 36) => {
    const zeroPct = ((0 - min) / (max - min)) * 100;
    const isPos = value >= 0;
    const fillLeft = isPos ? zeroPct : pct;
    const fillWidth = Math.abs(pct - zeroPct);

    return (
      <div
        style={{ display: 'flex', flexDirection: 'column', width: '100%', gap: 5, opacity: disabled ? 0.44 : 1 }}
        onWheel={handleWheel}
      >
        <div
          className="liquid-capsule-slider"
          style={{ height, borderColor: 'rgba(255,255,255,0.09)' }}
        >
          <div
            style={{
              position: 'absolute',
              top: 0,
              bottom: 0,
              left: `${fillLeft}%`,
              width: `${fillWidth}%`,
              background: isPos
                ? 'linear-gradient(90deg, rgba(91,237,99,0.48), #5BED63)'
                : 'linear-gradient(270deg, rgba(56,168,255,0.48), #38A8FF)',
              transition: 'left 70ms linear, width 70ms linear',
              pointerEvents: 'none',
            }}
          />
          <div
            style={{
              position: 'absolute',
              left: `${zeroPct}%`,
              top: 0,
              bottom: 0,
              width: 2,
              background: 'rgba(255,255,255,0.72)',
              transform: 'translateX(-50%)',
              pointerEvents: 'none',
              zIndex: 1,
            }}
          />
          <div className="liquid-capsule-content" style={{ fontSize: 12.5 }}>
            <span style={{ whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
              {label}
            </span>
            <span className="tabular" style={{ whiteSpace: 'nowrap', flexShrink: 0 }}>
              {signedDisplay}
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

        <div
          className="tabular"
          style={{
            display: 'flex',
            justifyContent: 'space-between',
            alignItems: 'center',
            fontSize: 10.5,
            color: 'rgba(229,233,240,0.62)',
            padding: '0 4px',
          }}
        >
          <span>{min}</span>
          <button
            type="button"
            disabled={disabled}
            onClick={() => onChange(0)}
            style={{
              height: 20,
              padding: '0 9px',
              borderRadius: 999,
              border: `1px solid ${value === 0 ? 'var(--accent)' : 'rgba(255,255,255,0.16)'}`,
              background: value === 0 ? 'rgba(var(--accent-rgb), 0.22)' : 'rgba(255,255,255,0.06)',
              color: value === 0 ? '#FFFFFF' : 'rgba(229,233,240,0.82)',
              fontSize: 10,
              fontWeight: 600,
              cursor: 'default',
            }}
          >
            归零 0
          </button>
          <span>+{max}</span>
        </div>
      </div>
    );
  };

  const renderSchemeDRuler = (showLabelRow: boolean, labelSize = 11.5) => {
    const tickCount = 5;
    const ticks = Array.from({ length: tickCount }, (_, i) => {
      const ratio = i / (tickCount - 1);
      const raw = min + (max - min) * ratio;
      const rounded = Math.round(raw / step) * step;
      return rounded;
    });

    return (
      <div
        style={{
          display: 'flex',
          flexDirection: 'column',
          width: '100%',
          opacity: disabled ? 0.44 : 1,
        }}
        onWheel={handleWheel}
      >
        {showLabelRow && (
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 2 }}>
            <span style={{ fontSize: 12.5, fontWeight: 560, color: 'rgba(248,251,255,0.9)' }}>
              {label}
            </span>
            {recommended != null && (
              <span className="tabular" style={{ fontSize: 10.5, color: 'rgba(229,233,240,0.56)' }}>
                推荐 {recommended}{unit}
              </span>
            )}
          </div>
        )}

        <div style={{ position: 'relative', width: '100%', paddingTop: 22 }}>
          {/* Floating pill value bubble tracking thumb */}
          <span
            className="tabular"
            style={{
              position: 'absolute',
              top: 0,
              left: `clamp(30px, ${pct}%, calc(100% - 30px))`,
              transform: 'translateX(-50%)',
              padding: '2px 8px',
              borderRadius: 999,
              background: 'var(--accent)',
              color: '#FFFFFF',
              fontSize: 10.5,
              fontWeight: 680,
              boxShadow: '0 4px 12px rgba(var(--accent-rgb), 0.42)',
              pointerEvents: 'none',
              whiteSpace: 'nowrap',
              transition: 'left 60ms linear',
            }}
          >
            {rawDisplay}
          </span>

          {/* Sleek 5px track + circular thumb */}
          <div style={{ position: 'relative', height: 16, display: 'flex', alignItems: 'center' }}>
            <div style={{ width: '100%', height: 5, borderRadius: 99, background: 'rgba(148,163,184,0.22)', overflow: 'hidden' }}>
              <div style={{ width: `${pct}%`, height: '100%', background: 'var(--accent)', transition: 'width 60ms linear' }} />
            </div>
            {recPct != null && (
              <span
                title={`推荐值：${recommended}${unit}`}
                style={{
                  position: 'absolute',
                  left: `${recPct}%`,
                  width: 2,
                  height: 11,
                  borderRadius: 1,
                  background: 'rgba(255,255,255,0.55)',
                  transform: 'translateX(-50%)',
                  pointerEvents: 'none',
                }}
              />
            )}
            <div
              style={{
                position: 'absolute',
                left: `calc(${pct}% - 7px)`,
                width: 14,
                height: 14,
                borderRadius: '50%',
                background: '#FFFFFF',
                border: '2.5px solid var(--accent)',
                boxShadow: '0 2px 8px rgba(0,0,0,0.45)',
                pointerEvents: 'none',
                transition: 'left 60ms linear',
              }}
            />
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

          {/* 5-tick precision ruler */}
          <div style={{ display: 'flex', justifyContent: 'space-between', padding: '2px 2px 0', pointerEvents: 'none' }}>
            {ticks.map((t, idx) => (
              <div key={idx} style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 2 }}>
                <span style={{ width: 1, height: 5, background: 'rgba(148,163,184,0.36)' }} />
                <span className="tabular" style={{ fontSize: labelSize - 1, color: 'rgba(229,233,240,0.58)' }}>
                  {t}
                </span>
              </div>
            ))}
          </div>
        </div>
      </div>
    );
  };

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
          {isBipolar ? renderBipolarCapsule(36) : renderSchemeDRuler(false, 11.5)}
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
        width: 26,
        height: 28,
        padding: 0,
        borderRadius: 999,
        display: 'grid',
        placeItems: 'center',
        fontSize: 14,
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
            {isBipolar ? renderBipolarCapsule(34) : renderSchemeDRuler(true, 11)}
          </div>
          {miniStepBtn(step, '+', `提高 ${label}`)}
          {!hasTopRow && help && (
            <div style={{ flexShrink: 0, display: 'inline-flex', alignItems: 'center' }}>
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
          {isBipolar ? renderBipolarCapsule(36) : renderSchemeDRuler(true, 11.5)}
        </div>
        {miniStepBtn(step, '+', `提高 ${label}`)}
      </div>
    </div>
  );
}
