import { useState } from 'react';
import { ColorWheel } from '../components/ColorWheel';
import { KeyboardDeckPreview } from '../components/KeyboardDeckPreview';
import { KineticIcon } from '../components/KineticIcon';
import { PagePresetToolbar } from '../components/PagePresetToolbar';
import { ParamHelpPopover } from '../components/ParamHelpPopover';
import type {
  ControlModeId,
  KeyboardLightingPlan,
  ModePreset,
  PresetCatalogState,
} from '../types/contracts';

interface LightingPageProps {
  activeMode: ControlModeId;
  activePreset: ModePreset;
  presetCatalog: PresetCatalogState;
  onApplyLighting: (plan: KeyboardLightingPlan) => void;
  onApplyPreset: (preset: ModePreset) => void;
  onSavePreset: (preset: ModePreset) => void;
}

const SWATCHES = ['#00D7E8', '#3B82F6', '#8B5CF6', '#FF3B5C', '#FF8A1F', '#F8FBFF'];

function hexToRgb(hex: string): [number, number, number] {
  const clean = hex.replace('#', '');
  if (clean.length !== 6) return [0, 215, 232];
  return [
    parseInt(clean.slice(0, 2), 16) || 0,
    parseInt(clean.slice(2, 4), 16) || 0,
    parseInt(clean.slice(4, 6), 16) || 0,
  ];
}

function rgbToHex(r: number, g: number, b: number): string {
  const clamp = (n: number) => Math.max(0, Math.min(255, Math.round(n))).toString(16).padStart(2, '0');
  return `#${clamp(r)}${clamp(g)}${clamp(b)}`.toUpperCase();
}

/**
 * 1:1 LightingWorkspaceV2.xaml (1380px, padding 30px 18px 28px, row-gap 16px):
 * - Header (126px)
 * - Row 1: 设备预览 full keyboard (height 364px, zero nested box!)
 * - Row 2: 1.02fr (ONLY 常亮/渐变, 4-step 亮度, 变色速度) | 1.7fr (216px ColorWheel + HEX/RGB/6 swatches) | 1fr (标志与恢复)
 */
export function LightingPage({
  activePreset,
  presetCatalog,
  onApplyLighting,
  onApplyPreset,
  onSavePreset,
}: LightingPageProps) {
  const [plan, setPlan] = useState<KeyboardLightingPlan>(activePreset.lighting);
  const [isDirty, setIsDirty] = useState(false);
  const [speed, setSpeed] = useState(1);
  const [hexDraft, setHexDraft] = useState(activePreset.lighting.colorHex);

  const brightnessLevel = plan.brightnessPercent === 0 ? 0 : plan.brightnessPercent <= 35 ? 1 : plan.brightnessPercent <= 70 ? 2 : 3;
  const setBrightnessLevel = (lvl: number) => {
    const pct = [0, 33, 66, 100][lvl] ?? 66;
    setPlan((p) => ({ ...p, brightnessPercent: pct }));
    setIsDirty(true);
  };

  const [r, g, b] = hexToRgb(plan.colorHex);
  const setColor = (hex: string) => {
    const up = hex.toUpperCase();
    setPlan((p) => ({ ...p, colorHex: up }));
    setHexDraft(up);
    setIsDirty(true);
  };

  const setRgb = (nr: number, ng: number, nb: number) => setColor(rgbToHex(nr, ng, nb));

  const effectMode = plan.effect === 'static' ? 'static' : 'gradient';

  return (
    <div style={{ width: '100%', padding: '30px 18px 28px', display: 'flex', flexDirection: 'column', gap: 16 }}>
      {/* Header (126px) */}
      <div style={{ height: 126, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 16 }}>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
          <h1 style={{ margin: 0, fontSize: 32, fontWeight: 600, color: '#F8FBFF' }}>灯光</h1>
          <p style={{ margin: 0, fontSize: 14, color: 'rgba(229,233,240,0.72)' }}>设置键盘与机身灯光效果</p>
        </div>

        <PagePresetToolbar
          activePreset={activePreset}
          presetCatalog={presetCatalog}
          subtitle="跟随模式切换"
          isDirty={isDirty}
          onApplyPreset={(p) => {
            onApplyPreset(p);
            setIsDirty(false);
          }}
          onSaveCurrent={() => {
            onApplyLighting(plan);
            onSavePreset({ ...activePreset, lighting: plan });
            setIsDirty(false);
          }}
        />
      </div>

      {/* Row 1: 设备预览 (full keyboard deck, directly on card surface) */}
      <div className="glass-card" style={{ padding: 18, borderRadius: 16, display: 'flex', flexDirection: 'column', gap: 10 }}>
        <div style={{ display: 'grid', gridTemplateColumns: 'auto auto 1fr', columnGap: 20, alignItems: 'center' }}>
          <span style={{ fontSize: 22, fontWeight: 600, color: '#fff' }}>设备预览</span>
          <span style={{ fontSize: 13, color: 'rgba(229,233,240,0.68)' }}>蛟龙 16 Pro · 2023</span>
          <span style={{ fontSize: 13, color: 'rgba(229,233,240,0.64)' }}>
            整把键盘统一颜色 · {plan.lidLogoEnabled ? 'A 面标志已开启' : 'A 面标志已关闭'}
          </span>
        </div>

        <div style={{ minHeight: 364, display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
          <KeyboardDeckPreview colorHex={plan.colorHex} brightnessPercent={plan.brightnessPercent} effect={plan.effect} speed={speed} lidLogoEnabled={plan.lidLogoEnabled} />
        </div>
      </div>

      {/* Row 2: Exact 1.02fr | 1.7fr | 1fr 3-Column Studio */}
      <div style={{ display: 'grid', gridTemplateColumns: '1.02fr 1.7fr 1fr', gap: 16, alignItems: 'stretch' }}>
        {/* Col 1: 灯效与亮度 (ONLY 常亮 / 渐变!) */}
        <div className="glass-card" style={{ padding: 18, borderRadius: 16, display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 16 }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10 }}>
              <span style={{ fontSize: 22, fontWeight: 600, color: '#fff' }}>灯效与亮度</span>
              <ParamHelpPopover
                title="灯效规则"
                effect="控制整把键盘统一的静态常亮或平滑渐变灯效。"
                safeRange="亮度 4 档：关闭 / 低 / 中 / 高。"
                recommended="日常办公建议中亮度常亮。"
                risk="无。"
              />
            </div>

            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6 }}>
              <button
                type="button"
                className={`btn ${effectMode === 'static' ? 'btn-accent' : ''}`}
                style={{ height: 42, borderRadius: 9, fontSize: 14 }}
                onClick={() => {
                  setPlan((p) => ({ ...p, effect: 'static' }));
                  setIsDirty(true);
                }}
              >
                常亮
              </button>
              <button
                type="button"
                className={`btn ${effectMode === 'gradient' ? 'btn-accent' : ''}`}
                style={{ height: 42, borderRadius: 9, fontSize: 14 }}
                onClick={() => {
                  setPlan((p) => ({ ...p, effect: 'breathing' }));
                  setIsDirty(true);
                }}
              >
                渐变
              </button>
            </div>

            <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
              <span style={{ fontSize: 13.5, color: '#fff', fontWeight: 560 }}>亮度</span>
              <div style={{ position: 'relative', width: '100%', paddingTop: 22 }}>
                <span
                  className="tabular"
                  style={{
                    position: 'absolute',
                    top: 0,
                    left: `clamp(24px, ${(brightnessLevel / 3) * 100}%, calc(100% - 24px))`,
                    transform: 'translateX(-50%)',
                    padding: '2px 8px',
                    borderRadius: 999,
                    background: 'var(--accent)',
                    color: '#fff',
                    fontSize: 10.5,
                    fontWeight: 680,
                    boxShadow: '0 4px 12px rgba(var(--accent-rgb), 0.42)',
                    pointerEvents: 'none',
                    whiteSpace: 'nowrap',
                    transition: 'left 70ms linear',
                  }}
                >
                  {['关闭', '低', '中', '高'][brightnessLevel]}
                </span>
                <div style={{ position: 'relative', height: 16, display: 'flex', alignItems: 'center' }}>
                  <div style={{ width: '100%', height: 5, borderRadius: 99, background: 'rgba(148,163,184,0.22)', overflow: 'hidden' }}>
                    <div style={{ width: `${(brightnessLevel / 3) * 100}%`, height: '100%', background: 'var(--accent)', transition: 'width 70ms linear' }} />
                  </div>
                  <div
                    style={{
                      position: 'absolute',
                      left: `calc(${(brightnessLevel / 3) * 100}% - 7px)`,
                      width: 14,
                      height: 14,
                      borderRadius: '50%',
                      background: '#fff',
                      border: '2.5px solid var(--accent)',
                      boxShadow: '0 2px 8px rgba(0,0,0,0.45)',
                      pointerEvents: 'none',
                      transition: 'left 70ms linear',
                    }}
                  />
                  <input
                    type="range"
                    className="liquid-capsule-input"
                    aria-label="键盘背光亮度"
                    min={0}
                    max={3}
                    step={1}
                    value={brightnessLevel}
                    onChange={(e) => setBrightnessLevel(Number(e.target.value))}
                  />
                </div>
                <div style={{ display: 'flex', justifyContent: 'space-between', padding: '2px 2px 0', pointerEvents: 'none' }}>
                  {['关闭', '低', '中', '高'].map((lbl, idx) => (
                    <div key={lbl} style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 2 }}>
                      <span style={{ width: 1, height: 5, background: 'rgba(148,163,184,0.36)' }} />
                      <span style={{ fontSize: 10.5, color: brightnessLevel === idx ? '#fff' : 'rgba(229,233,240,0.62)', fontWeight: brightnessLevel === idx ? 600 : 400 }}>{lbl}</span>
                    </div>
                  ))}
                </div>
              </div>
            </div>

            <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
              <span style={{ fontSize: 13.5, color: '#fff', fontWeight: 560 }}>变色速度</span>
              <div style={{ position: 'relative', width: '100%', paddingTop: 22 }}>
                <span
                  className="tabular"
                  style={{
                    position: 'absolute',
                    top: 0,
                    left: `clamp(26px, ${((speed - 0.5) / 1.5) * 100}%, calc(100% - 26px))`,
                    transform: 'translateX(-50%)',
                    padding: '2px 8px',
                    borderRadius: 999,
                    background: 'var(--accent)',
                    color: '#fff',
                    fontSize: 10.5,
                    fontWeight: 680,
                    boxShadow: '0 4px 12px rgba(var(--accent-rgb), 0.42)',
                    pointerEvents: 'none',
                    whiteSpace: 'nowrap',
                    transition: 'left 70ms linear',
                  }}
                >
                  {speed}×
                </span>
                <div style={{ position: 'relative', height: 16, display: 'flex', alignItems: 'center' }}>
                  <div style={{ width: '100%', height: 5, borderRadius: 99, background: 'rgba(148,163,184,0.22)', overflow: 'hidden' }}>
                    <div style={{ width: `${((speed - 0.5) / 1.5) * 100}%`, height: '100%', background: 'var(--accent)', transition: 'width 70ms linear' }} />
                  </div>
                  <div
                    style={{
                      position: 'absolute',
                      left: `calc(${((speed - 0.5) / 1.5) * 100}% - 7px)`,
                      width: 14,
                      height: 14,
                      borderRadius: '50%',
                      background: '#fff',
                      border: '2.5px solid var(--accent)',
                      boxShadow: '0 2px 8px rgba(0,0,0,0.45)',
                      pointerEvents: 'none',
                      transition: 'left 70ms linear',
                    }}
                  />
                  <input
                    type="range"
                    className="liquid-capsule-input"
                    aria-label="变色速度"
                    min={0.5}
                    max={2}
                    step={0.25}
                    value={speed}
                    onChange={(e) => setSpeed(Number(e.target.value))}
                  />
                </div>
                <div style={{ display: 'flex', justifyContent: 'space-between', padding: '2px 2px 0', fontSize: 10.5, color: 'rgba(229,233,240,0.62)', pointerEvents: 'none' }}>
                  <span>0.5×</span>
                  <span>1.25×</span>
                  <span>2×</span>
                </div>
              </div>
            </div>
          </div>

          <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.64)' }}>整把键盘统一变色</span>
        </div>

        {/* Col 2: 灯光颜色 (216px ColorWheel + HEX/RGB/6 swatches) */}
        <div className="glass-card" style={{ padding: 18, borderRadius: 16, display: 'flex', flexDirection: 'column', gap: 14 }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
            <span style={{ fontSize: 22, fontWeight: 600, color: '#fff' }}>灯光颜色</span>
            <button type="button" className="btn btn-sm" onClick={() => setColor('#00D7E8')}>
              恢复默认
            </button>
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: '1.05fr 1fr', gap: 16, alignItems: 'center', flex: 1 }}>
            <div style={{ display: 'flex', justifyContent: 'center' }}>
              <ColorWheel colorHex={plan.colorHex} onChange={setColor} />
            </div>

            <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
              <input
                type="text"
                className="perf-value-box-v2"
                style={{ width: '100%', height: 38, fontSize: 15, fontFamily: 'Consolas, monospace', textAlign: 'left', padding: '0 12px' }}
                maxLength={7}
                value={hexDraft}
                aria-label="十六进制颜色"
                onChange={(e) => {
                  const v = e.target.value;
                  setHexDraft(v);
                  if (/^#[0-9a-fA-F]{6}$/.test(v)) setColor(v);
                }}
              />

              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 6 }}>
                {([['R', r, (v: number) => setRgb(v, g, b)], ['G', g, (v: number) => setRgb(r, v, b)], ['B', b, (v: number) => setRgb(r, g, v)]] as const).map(([lbl, val, fn]) => (
                  <div key={lbl} style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
                    <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.68)' }}>{lbl}</span>
                    <div className="stepper-box" style={{ width: '100%', height: 36 }}>
                      <button type="button" className="stepper-btn" onClick={() => fn(Math.max(0, val - 5))}>−</button>
                      <span className="stepper-val" style={{ fontSize: 13 }}>{val}</span>
                      <button type="button" className="stepper-btn" onClick={() => fn(Math.min(255, val + 5))}>+</button>
                    </div>
                  </div>
                ))}
              </div>

              {/* 1×6 Swatches */}
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(6, 1fr)', gap: 6 }}>
                {SWATCHES.map((sw) => {
                  const active = plan.colorHex.toUpperCase() === sw.toUpperCase();
                  return (
                    <button
                      key={sw}
                      type="button"
                      aria-label={`预设色 ${sw}`}
                      onClick={() => setColor(sw)}
                      style={{
                        height: 28,
                        borderRadius: 7,
                        border: active ? '2px solid #FFFFFF' : '1px solid rgba(255,255,255,0.2)',
                        background: sw,
                        cursor: 'pointer',
                        boxShadow: active ? `0 0 12px ${sw}` : 'none',
                      }}
                    />
                  );
                })}
              </div>
            </div>
          </div>
        </div>

        {/* Col 3: 标志与恢复 (exact 1px divider & Wave lid-logo) */}
        <div
          className="glass-card"
          style={{
            padding: 18,
            borderRadius: 16,
            display: 'grid',
            gridTemplateRows: 'auto 1fr 1px 1fr 1fr',
            rowGap: 10,
            alignItems: 'center',
          }}
        >
          <span style={{ fontSize: 22, fontWeight: 600, color: '#fff' }}>标志与恢复</span>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 12 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 12 }}>
              <KineticIcon name="lid-logo" size={26} active={plan.lidLogoEnabled} />
              <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
                <span style={{ fontSize: 16, fontWeight: 600 }}>A 面标志</span>
                <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.68)' }}>仅支持开关</span>
              </div>
            </div>
            <button
              type="button"
              className={`toggle ${plan.lidLogoEnabled ? 'on' : ''}`}
              aria-label="A 面标志"
              onClick={() => {
                setPlan((p) => ({ ...p, lidLogoEnabled: !p.lidLogoEnabled }));
                setIsDirty(true);
              }}
            />
          </div>

          <div style={{ background: 'rgba(255,255,255,0.14)' }} />

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
              <span style={{ fontSize: 16, fontWeight: 600 }}>启动时恢复</span>
              <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.68)' }}>恢复上次成功应用的设置</span>
            </div>
            <span style={{ fontSize: 14, color: 'rgba(229,233,240,0.72)' }}>自动</span>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
              <span style={{ fontSize: 16, fontWeight: 600 }}>唤醒后恢复</span>
              <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.68)' }}>唤醒后恢复已使用灯效</span>
            </div>
            <span style={{ fontSize: 14, color: 'rgba(229,233,240,0.72)' }}>自动</span>
          </div>
        </div>
      </div>
    </div>
  );
}
