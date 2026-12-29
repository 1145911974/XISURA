import { useState } from 'react';
import { ColorWheel } from '../components/ColorWheel';
import { KeyboardDeckPreview } from '../components/KeyboardDeckPreview';
import { KineticIcon } from '../components/KineticIcon';
import { PagePresetToolbar } from '../components/PagePresetToolbar';
import { ParamHelpPopover } from '../components/ParamHelpPopover';
import {
  MODE_META,
  type ControlModeId,
  type KeyboardEffect,
  type KeyboardLightingPlan,
  type ModePreset,
  type PresetCatalogState,
} from '../types/contracts';

interface LightingPageProps {
  activeMode: ControlModeId;
  activePreset: ModePreset;
  presetCatalog: PresetCatalogState;
  onApplyLighting: (plan: KeyboardLightingPlan) => void;
  onApplyPreset: (preset: ModePreset) => void;
  onSavePreset: (preset: ModePreset) => void;
}

const BRIGHTNESS_LEVELS = [
  { label: '关闭', value: 0 },
  { label: '低', value: 33 },
  { label: '中', value: 66 },
  { label: '高', value: 100 },
];

export function LightingPage({
  activeMode,
  activePreset,
  presetCatalog,
  onApplyLighting,
  onApplyPreset,
  onSavePreset,
}: LightingPageProps) {
  const [plan, setPlan] = useState<KeyboardLightingPlan>(() => ({ ...activePreset.lighting }));
  const [speed, setSpeed] = useState<number>(1.0);

  const effectiveHex = plan.followModeAccent ? MODE_META[activeMode].accent : plan.colorHex;
  const bStep = Math.round(plan.brightnessPercent / 33.3);

  return (
    <div className="page-stack">
      {/* Header matching LightingWorkspaceV2.xaml */}
      <div className="page-header" style={{ minHeight: 74, alignItems: 'center' }}>
        <div>
          <h1 className="page-title">灯光</h1>
          <p className="page-subtitle">设置键盘与机身灯光效果</p>
        </div>
        <PagePresetToolbar
          activePreset={activePreset}
          presetCatalog={presetCatalog}
          onApplyPreset={(p) => {
            setPlan({ ...p.lighting });
            onApplyPreset(p);
          }}
          onSaveCurrent={() => onSavePreset({ ...activePreset, lighting: { ...plan } })}
          onRestoreRecommended={() => setPlan({ ...activePreset.lighting })}
        />
      </div>

      {/* Row 1: 设备预览 + Full Keyboard Deck */}
      <KeyboardDeckPreview
        colorHex={effectiveHex}
        brightnessPercent={plan.brightnessPercent}
        effect={plan.effect}
        speed={speed}
        lidLogoEnabled={plan.lidLogoEnabled}
      />

      {/* Row 2: Exact 1.02* | 1.7* | 1* Asymmetric 3-Column Grid (LightingWorkspaceV2.xaml) */}
      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(240px, 1.02fr) minmax(380px, 1.7fr) minmax(240px, 1fr)', gap: 16, alignItems: 'stretch' }}>
        {/* Col 1: 灯效与亮度 */}
        <div className="glass-card" style={{ padding: '18px 20px', display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 14 }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
              <h2 style={{ margin: 0, fontSize: 21, fontWeight: 620 }}>灯效与亮度</h2>
              <ParamHelpPopover title="灯效规则" effect="设置整把键盘统一灯光效果、亮度档位及变化速度。" safeRange="0–3 档亮度 · 0.5×–2.0× 速度" recommended="日常常亮中档，游戏呼吸或渐变" risk="关闭亮度不会影响键盘功能。" />
            </div>

            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(2, 1fr)', gap: 6 }}>
              {([
                ['static', '常亮'],
                ['wave', '渐变'],
                ['breathing', '呼吸'],
                ['off', '关闭'],
              ] as Array<[KeyboardEffect, string]>).map(([id, lbl]) => (
                <button
                  key={id}
                  type="button"
                  className={`btn ${plan.effect === id ? 'btn-accent' : ''}`}
                  style={{ height: 38 }}
                  onClick={() => setPlan((p) => ({ ...p, effect: id }))}
                >
                  {lbl}
                </button>
              ))}
            </div>

            {/* 4-Step Brightness Slider (关闭 / 低 / 中 / 高) */}
            <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 13.5 }}>
                <span>亮度</span>
                <span className="card-hint">{BRIGHTNESS_LEVELS[Math.min(3, bStep)].label}</span>
              </div>
              <input
                type="range"
                className="pro-range"
                min={0}
                max={3}
                step={1}
                value={Math.min(3, bStep)}
                onChange={(e) => {
                  const idx = Number(e.target.value);
                  setPlan((p) => ({ ...p, brightnessPercent: BRIGHTNESS_LEVELS[idx].value }));
                }}
              />
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11.5, color: 'rgba(226,232,244,0.68)' }}>
                {BRIGHTNESS_LEVELS.map((l) => <span key={l.label}>{l.label}</span>)}
              </div>
            </div>

            {/* 变色速度 Slider */}
            <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 13.5 }}>
                <span>变色速度</span>
                <span className="tabular" style={{ fontFamily: 'var(--font-mono)', fontSize: 12.5 }}>{speed.toFixed(2).replace(/\.00$/, '')}×</span>
              </div>
              <input
                type="range"
                className="pro-range"
                min={0.5}
                max={2}
                step={0.25}
                value={speed}
                onChange={(e) => setSpeed(Number(e.target.value))}
              />
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11, color: 'var(--text-muted)' }}>
                <span>慢 · 0.5×</span>
                <span>快 · 2×</span>
              </div>
            </div>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8 }}>
            <span className="card-hint">整把键盘统一变色</span>
            <button type="button" className="btn btn-accent btn-sm" onClick={() => onApplyLighting({ ...plan, colorHex: effectiveHex })}>
              应用灯效
            </button>
          </div>
        </div>

        {/* Col 2: 灯光颜色 (Wide 1.7* card — ColorWheel side-by-side with HEX/RGB/Swatches!) */}
        <div className="glass-card" style={{ padding: '18px 20px', display: 'flex', flexDirection: 'column', gap: 14 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <h2 style={{ margin: 0, fontSize: 21, fontWeight: 620 }}>灯光颜色</h2>
            <button
              type="button"
              className="btn btn-sm"
              onClick={() => setPlan((p) => ({ ...p, followModeAccent: false, colorHex: MODE_META[activeMode].accent }))}
            >
              恢复默认
            </button>
          </div>
          <ColorWheel
            colorHex={effectiveHex}
            onChange={(hex) => setPlan((p) => ({ ...p, followModeAccent: false, colorHex: hex }))}
          />
        </div>

        {/* Col 3: 标志与恢复 */}
        <div className="glass-card" style={{ padding: '18px 20px', display: 'flex', flexDirection: 'column', justifyContent: 'space-between' }}>
          <h2 style={{ margin: 0, fontSize: 21, fontWeight: 620 }}>标志与恢复</h2>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 12, padding: '16px 0' }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 12 }}>
              <KineticIcon name="lid-logo" size={26} active={plan.lidLogoEnabled} />
              <div>
                <div style={{ fontSize: 15.5, fontWeight: 600 }}>A 面标志</div>
                <div className="card-hint">仅支持开关</div>
              </div>
            </div>
            <button
              type="button"
              className={`toggle ${plan.lidLogoEnabled ? 'on' : ''}`}
              aria-pressed={plan.lidLogoEnabled}
              onClick={() => setPlan((p) => ({ ...p, lidLogoEnabled: !p.lidLogoEnabled }))}
            />
          </div>

          <div style={{ height: 1, background: 'rgba(255,255,255,0.1)' }} />

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', padding: '12px 0' }}>
            <div>
              <div style={{ fontSize: 15.5, fontWeight: 600 }}>启动时恢复</div>
              <div className="card-hint">恢复上次成功应用的设置</div>
            </div>
            <span className="card-hint" style={{ fontSize: 13.5 }}>自动</span>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', padding: '12px 0 4px' }}>
            <div>
              <div style={{ fontSize: 15.5, fontWeight: 600 }}>唤醒后恢复</div>
              <div className="card-hint">唤醒后恢复已使用灯效</div>
            </div>
            <span className="card-hint" style={{ fontSize: 13.5 }}>自动</span>
          </div>
        </div>
      </div>
    </div>
  );
}
