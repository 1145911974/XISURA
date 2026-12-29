import type { KeyboardEffect } from '../types/contracts';

interface KeyboardDeckPreviewProps {
  colorHex: string;
  brightnessPercent: number;
  effect: KeyboardEffect;
  speed: number;
  lidLogoEnabled: boolean;
}

const ROWS: Array<Array<{ l: string; w?: number }>> = [
  [
    { l: 'Esc', w: 1.2 }, { l: 'F1' }, { l: 'F2' }, { l: 'F3' }, { l: 'F4' },
    { l: 'F5' }, { l: 'F6' }, { l: 'F7' }, { l: 'F8' }, { l: 'F9' },
    { l: 'F10' }, { l: 'F11' }, { l: 'F12' }, { l: 'Del', w: 1.15 }, { l: 'Home', w: 1.15 }, { l: 'End', w: 1.05 }, { l: 'PgUp', w: 1.15 }, { l: 'PgDn', w: 1.15 },
  ],
  [
    { l: '`' }, { l: '1' }, { l: '2' }, { l: '3' }, { l: '4' }, { l: '5' }, { l: '6' }, { l: '7' }, { l: '8' }, { l: '9' }, { l: '0' }, { l: '-' }, { l: '=' },
    { l: 'Back', w: 1.9 }, { l: 'Num', w: 1.05 }, { l: '/' }, { l: '*' }, { l: '-' },
  ],
  [
    { l: 'Tab', w: 1.45 }, { l: 'Q' }, { l: 'W' }, { l: 'E' }, { l: 'R' }, { l: 'T' }, { l: 'Y' }, { l: 'U' }, { l: 'I' }, { l: 'O' }, { l: 'P' }, { l: '[' }, { l: ']' },
    { l: '\\', w: 1.45 }, { l: '7' }, { l: '8' }, { l: '9' }, { l: '+' },
  ],
  [
    { l: 'Caps', w: 1.75 }, { l: 'A' }, { l: 'S' }, { l: 'D' }, { l: 'F' }, { l: 'G' }, { l: 'H' }, { l: 'J' }, { l: 'K' }, { l: 'L' }, { l: ';' }, { l: '\'' },
    { l: 'Enter', w: 2.15 }, { l: '4' }, { l: '5' }, { l: '6' }, { l: '←' },
  ],
  [
    { l: 'Shift', w: 2.2 }, { l: 'Z' }, { l: 'X' }, { l: 'C' }, { l: 'V' }, { l: 'B' }, { l: 'N' }, { l: 'M' }, { l: ',' }, { l: '.' }, { l: '/' },
    { l: 'Shift', w: 1.8 }, { l: '↑' }, { l: '1' }, { l: '2' }, { l: '3' }, { l: '↵' },
  ],
  [
    { l: 'Ctrl', w: 1.25 }, { l: 'Win' }, { l: 'Alt', w: 1.15 },
    { l: 'Space', w: 5.7 },
    { l: 'Alt', w: 1.1 }, { l: 'Fn' }, { l: 'Ctrl', w: 1.2 }, { l: '←' }, { l: '↓' }, { l: '→' },
    { l: '0', w: 1.9 }, { l: '.' },
  ],
];

const WAVE_COLORS = ['#38a8ff', '#22d3ee', '#34d399', '#fbbf24', '#fb923c', '#f43f5e', '#c084fc'];

/**
 * Full-width borderless keyboard backlight deck matching LightingWorkspaceV2.xaml (364px).
 * Zero nested card header box!
 */
export function KeyboardDeckPreview({
  colorHex,
  brightnessPercent,
  effect,
  speed,
}: KeyboardDeckPreviewProps) {
  const active = effect !== 'off' && brightnessPercent > 0;
  const alpha = active ? Math.max(0.24, brightnessPercent / 100) : 0;
  const breathDur = `${Math.max(1.2, 3.6 / Math.max(0.5, speed)).toFixed(2)}s`;

  return (
    <div
      aria-label="键盘背光实时预览"
      style={{
        width: '100%',
        padding: '18px 20px',
        borderRadius: 14,
        background: 'rgba(6, 8, 14, 0.72)',
        border: '1px solid rgba(255,255,255,0.1)',
        display: 'flex',
        flexDirection: 'column',
        gap: 9,
      }}
    >
      {ROWS.map((row, ri) => (
        <div key={ri} style={{ display: 'flex', gap: 7, width: '100%' }}>
          {row.map((key, ki) => {
            const keyColor = effect === 'wave' ? WAVE_COLORS[(ki + ri) % WAVE_COLORS.length] : colorHex;
            return (
              <div
                key={`${ri}-${ki}`}
                style={{
                  flex: key.w ?? 1,
                  minWidth: 0,
                  height: 44,
                  borderRadius: 8,
                  border: `1px solid ${active ? keyColor : 'rgba(255,255,255,0.12)'}`,
                  background: active ? 'rgba(14, 18, 28, 0.85)' : 'rgba(14, 18, 28, 0.5)',
                  color: active ? '#f8fafc' : 'rgba(255,255,255,0.34)',
                  fontSize: key.l.length > 2 ? 11 : 12.5,
                  fontWeight: 560,
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'center',
                  whiteSpace: 'nowrap',
                  boxShadow: active
                    ? `0 0 ${Math.round(10 * alpha)}px ${keyColor}66, inset 0 -2px ${Math.round(12 * alpha)}px ${keyColor}44`
                    : 'none',
                  textShadow: active ? `0 0 8px ${keyColor}` : 'none',
                  animation: active && effect === 'breathing' ? `kbBreath ${breathDur} ease-in-out infinite` : undefined,
                  transition: 'border-color 0.2s ease, box-shadow 0.2s ease',
                }}
              >
                {key.l}
              </div>
            );
          })}
        </div>
      ))}
    </div>
  );
}
