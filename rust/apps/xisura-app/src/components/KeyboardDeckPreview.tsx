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
    { l: 'F10' }, { l: 'F11' }, { l: 'F12' }, { l: 'Del', w: 1.2 }, { l: 'Home' }, { l: 'End' }, { l: 'PgUp' }, { l: 'PgDn' },
  ],
  [
    { l: '`' }, { l: '1' }, { l: '2' }, { l: '3' }, { l: '4' }, { l: '5' }, { l: '6' }, { l: '7' }, { l: '8' }, { l: '9' }, { l: '0' }, { l: '-' }, { l: '=' },
    { l: 'Back', w: 1.8 }, { l: 'Num' }, { l: '/' }, { l: '*' }, { l: '-' },
  ],
  [
    { l: 'Tab', w: 1.4 }, { l: 'Q' }, { l: 'W' }, { l: 'E' }, { l: 'R' }, { l: 'T' }, { l: 'Y' }, { l: 'U' }, { l: 'I' }, { l: 'O' }, { l: 'P' }, { l: '[' }, { l: ']' },
    { l: '\\', w: 1.4 }, { l: '7' }, { l: '8' }, { l: '9' }, { l: '+' },
  ],
  [
    { l: 'Caps', w: 1.7 }, { l: 'A' }, { l: 'S' }, { l: 'D' }, { l: 'F' }, { l: 'G' }, { l: 'H' }, { l: 'J' }, { l: 'K' }, { l: 'L' }, { l: ';' }, { l: '\'' },
    { l: 'Enter', w: 2.1 }, { l: '4' }, { l: '5' }, { l: '6' }, { l: '←' },
  ],
  [
    { l: 'Shift', w: 2.15 }, { l: 'Z' }, { l: 'X' }, { l: 'C' }, { l: 'V' }, { l: 'B' }, { l: 'N' }, { l: 'M' }, { l: ',' }, { l: '.' }, { l: '/' },
    { l: 'Shift', w: 1.75 }, { l: '↑' }, { l: '1' }, { l: '2' }, { l: '3' }, { l: '↵' },
  ],
  [
    { l: 'Ctrl', w: 1.25 }, { l: 'Win' }, { l: 'Alt', w: 1.15 },
    { l: 'Space', w: 5.55 },
    { l: 'Alt', w: 1.1 }, { l: 'Fn' }, { l: 'Ctrl', w: 1.2 }, { l: '←' }, { l: '↓' }, { l: '→' },
    { l: '0', w: 1.9 }, { l: '.' },
  ],
];

const WAVE_COLORS = ['#38a8ff', '#22d3ee', '#34d399', '#fbbf24', '#fb923c', '#f43f5e', '#c084fc'];

export function KeyboardDeckPreview({
  colorHex,
  brightnessPercent,
  effect,
  speed,
  lidLogoEnabled,
}: KeyboardDeckPreviewProps) {
  const active = effect !== 'off' && brightnessPercent > 0;
  const alpha = active ? Math.max(0.22, brightnessPercent / 100) : 0;
  const breathDur = `${Math.max(1.2, 3.6 / Math.max(0.5, speed)).toFixed(2)}s`;

  return (
    <div className="glass-card" style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
      <div className="card-head" style={{ marginBottom: 0 }}>
        <div className="card-title-row">
          <h3 className="card-title" style={{ fontSize: 14.5 }}>蛟龙 16 Pro · 2023 全尺寸键盘背光预览</h3>
          <span className={`badge ${active ? 'accent' : ''}`}>
            {effect === 'off' ? '已关闭' : effect === 'breathing' ? '呼吸灯效' : effect === 'wave' ? '彩虹波浪' : '静态常亮'}
          </span>
        </div>

        {/* Mini A-lid logo indicator */}
        <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 11.5, color: 'var(--text-secondary)' }}>
          <span
            style={{
              width: 24,
              height: 24,
              borderRadius: 7,
              background: 'rgba(4,7,13,0.85)',
              border: `1px solid ${lidLogoEnabled ? colorHex : 'rgba(255,255,255,0.16)'}`,
              boxShadow: lidLogoEnabled ? `0 0 12px ${colorHex}` : 'none',
              display: 'grid',
              placeItems: 'center',
              transition: 'all 0.25s ease',
            }}
          >
            <img src="./Brand/JiaolongWaveApp.svg" alt="XISURA" width={16} height={16} style={{ opacity: lidLogoEnabled ? 1 : 0.28, display: 'block', borderRadius: 3 }} />
          </span>
          A 面标志 {lidLogoEnabled ? '点亮' : '关闭'}
        </div>
      </div>

      <div className="kb-chassis" aria-label="键盘背光实时预览">
        {ROWS.map((row, ri) => (
          <div key={ri} className="kb-row">
            {row.map((key, ki) => {
              const keyColor = effect === 'wave' ? WAVE_COLORS[(ki + ri) % WAVE_COLORS.length] : colorHex;
              return (
                <div
                  key={`${ri}-${ki}`}
                  className="kb-key"
                  style={{
                    height: 32,
                    fontSize: 10.5,
                    flex: key.w ?? 1,
                    borderColor: active ? keyColor : 'rgba(255,255,255,0.10)',
                    color: active ? '#f8fafc' : 'rgba(255,255,255,0.34)',
                    boxShadow: active
                      ? `0 0 ${Math.round(8 * alpha)}px ${keyColor}66, inset 0 -2px ${Math.round(10 * alpha)}px ${keyColor}38`
                      : 'none',
                    textShadow: active ? `0 0 8px ${keyColor}` : 'none',
                    animation: active && effect === 'breathing' ? `kbBreath ${breathDur} ease-in-out infinite` : undefined,
                  }}
                >
                  {key.l}
                </div>
              );
            })}
          </div>
        ))}
      </div>
    </div>
  );
}
