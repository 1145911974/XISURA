import type { KeyboardEffect } from '../types/contracts';

interface KeyboardDeckPreviewProps {
  colorHex: string;
  brightnessPercent: number;
  effect: KeyboardEffect;
  speed: number;
  lidLogoEnabled: boolean;
}

interface KeyDef {
  label: string;
  x: number;
  y: number;
  w: number;
  h: number;
  outlined?: boolean;
  space?: boolean;
}

function buildMechrevoKeys(): KeyDef[] {
  const keys: KeyDef[] = [];

  // Function row (14 keys, y=14, h=43)
  const fnLabels = ['Esc', 'F1', 'F2', 'F3', 'F4', 'F5', 'F6', 'F7', 'F8', 'F9', 'F10', 'F11', 'F12', 'Insert\nPrtSc'];
  const fnStep = 864 / 14;
  fnLabels.forEach((label, i) => {
    keys.push({ label, x: 18 + i * fnStep, y: 14, w: fnStep - 7, h: 43 });
  });

  const addRow = (labels: string[], y: number, widths: number[]) => {
    let x = 18;
    labels.forEach((label, i) => {
      keys.push({
        label,
        x,
        y,
        w: widths[i],
        h: 53,
        outlined: label === 'W' || label === 'A' || label === 'S' || label === 'D',
      });
      x += widths[i] + 7;
    });
  };

  addRow(
    ['~\n`', '!\n1', '@\n2', '#\n3', '$\n4', '%\n5', '^\n6', '&\n7', '*\n8', '(\n9', ')\n0', '_\n-', '+\n=', 'Backspace'],
    65,
    [53, 53, 53, 53, 53, 53, 53, 53, 53, 53, 53, 53, 53, 77],
  );
  addRow(
    ['Tab', 'Q', 'W', 'E', 'R', 'T', 'Y', 'U', 'I', 'O', 'P', '{\n[', '}\n]', '|\n\\'],
    125,
    [77, 53, 53, 53, 53, 53, 53, 53, 53, 53, 53, 53, 53, 53],
  );
  addRow(
    ['Caps Lock', 'A', 'S', 'D', 'F', 'G', 'H', 'J', 'K', 'L', ':\n;', '"\n\'', 'Enter'],
    185,
    [88, 53, 53, 53, 53, 53, 53, 53, 53, 53, 53, 53, 102],
  );
  addRow(
    ['Shift', 'Z', 'X', 'C', 'V', 'B', 'N', 'M', '<\n,', '>\n.', '?\n/', 'Shift'],
    245,
    [123, 53, 53, 53, 53, 53, 53, 53, 53, 53, 53, 127],
  );

  // Bottom row + notched gamer Spacebar (exact points from LightingKeyboardPreview.cs)
  let x = 18;
  for (const [label, w] of [['Ctrl', 65], ['Fn', 47], ['⊞', 47], ['Alt', 53]] as const) {
    keys.push({ label, x, y: 305, w, h: 53 });
    x += w + 7;
  }
  keys.push({ label: '', x, y: 305, w: 245, h: 53, space: true });
  x += 252;
  keys.push({ label: 'Alt', x, y: 305, w: 53, h: 53 });
  x += 60;
  keys.push({ label: 'Ctrl', x, y: 305, w: 65, h: 53 });

  // Sunken arrow cluster with white inner outlines
  keys.push({ label: '↑', x: 762, y: 305, w: 53, h: 42, outlined: true });
  keys.push({ label: '←', x: 702, y: 354, w: 53, h: 42, outlined: true });
  keys.push({ label: '↓', x: 762, y: 354, w: 53, h: 42, outlined: true });
  keys.push({ label: '→', x: 822, y: 354, w: 53, h: 42, outlined: true });

  // 3-column Numpad
  const pad: string[][] = [
    ['*', '/', 'Del'],
    ['Num\nLock', '−', '+'],
    ['7\nHome', '8\n↑', '9\nPgUp'],
    ['4\n←', '5', '6\n→'],
    ['1\nEnd', '2\n↓', '3\nPgDn'],
    ['0\nIns', '.\nDel', 'Enter'],
  ];
  for (let r = 0; r < 6; r++) {
    for (let c = 0; c < 3; c++) {
      keys.push({
        label: pad[r][c],
        x: 898 + c * 60,
        y: r === 0 ? 14 : 65 + (r - 1) * 60,
        w: 53,
        h: r === 0 ? 43 : 53,
      });
    }
  }

  return keys;
}

const ALL_KEYS = buildMechrevoKeys();

function spacebarPath(x: number, y: number, w: number, h: number): string {
  return `M ${x + 4},${y} L ${x + w - 4},${y} L ${x + w},${y + 4} L ${x + w},${y + h - 4} L ${x + w - 4},${y + h} L ${x + 95},${y + h} L ${x + 80},${y + h + 11} L ${x + 22},${y + h + 11} L ${x},${y + h - 7} L ${x},${y + 4} Z`;
}

/**
 * Exact 1:1 port of release108 LightingKeyboardPreview.cs (1090 × 412).
 * Borderless SVG floating directly on the 设备预览 card — ZERO nested outer box!
 */
export function KeyboardDeckPreview({
  colorHex,
  brightnessPercent,
  effect,
  speed,
}: KeyboardDeckPreviewProps) {
  const level = effect === 'off' || brightnessPercent === 0 ? 0 : brightnessPercent <= 35 ? 1 : brightnessPercent <= 70 ? 2 : 3;
  const edgeAlpha = level === 0 ? 0 : (80 + level * 50) / 255;
  const glowAlpha = level === 0 ? 0 : ((80 + level * 50) / 13) / 255;
  const breathDur = `${Math.max(1.2, 3.6 / Math.max(0.5, speed)).toFixed(2)}s`;

  return (
    <svg
      viewBox="0 0 1090 412"
      preserveAspectRatio="xMidYMid meet"
      aria-label="实机键盘布局预览，整把键盘统一颜色"
      style={{
        width: '100%',
        height: 364,
        display: 'block',
        animation: level > 0 && effect === 'breathing' ? `kbBreath ${breathDur} ease-in-out infinite` : undefined,
      }}
    >
      {ALL_KEYS.map((k, idx) => {
        const lines = k.label.split('\n');
        const fontSize = k.label.length > 8 ? 10 : k.label.length > 3 ? 12 : 14;
        const sd = k.space ? spacebarPath(k.x, k.y, k.w, k.h) : '';
        return (
          <g key={idx}>
            {level > 0 &&
              (k.space ? (
                <path d={sd} fill="none" stroke={colorHex} strokeOpacity={glowAlpha} strokeWidth="7" strokeLinejoin="round" />
              ) : (
                <rect x={k.x} y={k.y} width={k.w} height={k.h} rx={4} fill="none" stroke={colorHex} strokeOpacity={glowAlpha} strokeWidth="7" />
              ))}
            {k.space ? (
              <path
                d={sd}
                fill="#0F1316"
                stroke={level === 0 ? '#41474B' : colorHex}
                strokeOpacity={level === 0 ? 1 : edgeAlpha}
                strokeWidth="1.3"
                strokeLinejoin="round"
              />
            ) : (
              <rect
                x={k.x}
                y={k.y}
                width={k.w}
                height={k.h}
                rx={4}
                fill="#0F1316"
                stroke={level === 0 ? '#41474B' : colorHex}
                strokeOpacity={level === 0 ? 1 : edgeAlpha}
                strokeWidth="1.3"
              />
            )}
            {k.outlined && (
              <rect x={k.x + 2} y={k.y + 2} width={k.w - 4} height={k.h - 4} rx={2} fill="none" stroke="rgba(223,233,234,0.88)" strokeWidth="1.3" />
            )}
            {k.label &&
              (lines.length === 1 ? (
                <text
                  x={k.x + k.w / 2}
                  y={k.y + k.h / 2 + fontSize * 0.35}
                  textAnchor="middle"
                  fill="#DCE8EA"
                  fontSize={fontSize}
                  fontFamily="Segoe UI, sans-serif"
                >
                  {lines[0]}
                </text>
              ) : (
                <>
                  <text
                    x={k.x + k.w / 2}
                    y={k.y + k.h / 2 - 2}
                    textAnchor="middle"
                    fill="#DCE8EA"
                    fontSize={fontSize - 1}
                    fontFamily="Segoe UI, sans-serif"
                  >
                    {lines[0]}
                  </text>
                  <text
                    x={k.x + k.w / 2}
                    y={k.y + k.h / 2 + fontSize + 1}
                    textAnchor="middle"
                    fill="#DCE8EA"
                    fontSize={fontSize - 1}
                    fontFamily="Segoe UI, sans-serif"
                  >
                    {lines[1]}
                  </text>
                </>
              ))}
          </g>
        );
      })}
    </svg>
  );
}
