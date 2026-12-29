import { useState } from 'react';
import { ColorWheel } from '../components/ColorWheel';
import { KeyboardDeckPreview } from '../components/KeyboardDeckPreview';
import { PagePresetToolbar } from '../components/PagePresetToolbar';
import { ProSlider } from '../components/ProSlider';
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

const BRIGHTNESS_PRESETS = [
  { label: '关闭', value: 0 },
  { label: '低', value: 30 },
  { label: '中', value: 65 },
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

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1 className="page-title">灯光管理 · RGB</h1>
          <p className="page-subtitle">全尺寸键盘背光实时模拟、HSV 调色盘与 A 面标志联动</p>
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

      {/* Top: Full Interactive Laptop Keyboard Deck Preview */}
      <KeyboardDeckPreview
        colorHex={effectiveHex}
        brightnessPercent={plan.brightnessPercent}
        effect={plan.effect}
        speed={speed}
        lidLogoEnabled={plan.lidLogoEnabled}
      />

      {/* Bottom: 3-Column Studio Deck */}
      <div className="grid-3" style={{ alignItems: 'stretch' }}>
        {/* Col 1: Effect & Brightness */}
        <div className="glass-card" style={{ padding: '14px 16px', display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 10 }}>
          <div>
            <h2 className="card-title" style={{ fontSize: 14.5, marginBottom: 8 }}>灯效与亮度</h2>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(2, 1fr)', gap: 6, marginBottom: 10 }}>
              {([
                ['static', '静态常亮'],
                ['breathing', '呼吸律动'],
                ['wave', '彩虹波浪'],
                ['off', '关闭背光'],
              ] as Array<[KeyboardEffect, string]>).map(([id, lbl]) => (
                <button
                  key={id}
                  type="button"
                  className={`btn btn-sm ${plan.effect === id ? 'btn-accent' : ''}`}
                  onClick={() => setPlan((p) => ({ ...p, effect: id }))}
                >
                  {lbl}
                </button>
              ))}
            </div>

            <div style={{ marginBottom: 6 }}>
              <div className="card-hint" style={{ marginBottom: 4 }}>快捷亮度档位</div>
              <div className="seg-group" style={{ width: '100%', display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)' }}>
                {BRIGHTNESS_PRESETS.map((bp) => (
                  <button
                    key={bp.label}
                    type="button"
                    className={`seg-btn ${Math.abs(plan.brightnessPercent - bp.value) <= 10 ? 'active' : ''}`}
                    style={{ height: 26 }}
                    onClick={() => setPlan((p) => ({ ...p, brightnessPercent: bp.value }))}
                  >
                    {bp.label}
                  </button>
                ))}
              </div>
            </div>

            <ProSlider
              compact
              label="精细亮度调节"
              value={plan.brightnessPercent}
              min={0}
              max={100}
              step={5}
              unit="%"
              recommended={80}
              onChange={(v) => setPlan((p) => ({ ...p, brightnessPercent: v }))}
            />

            <ProSlider
              compact
              label="灯效速度"
              value={speed}
              min={0.5}
              max={2.0}
              step={0.1}
              unit="×"
              recommended={1.0}
              formatValue={(v) => `${v.toFixed(1)}×`}
              onChange={setSpeed}
            />
          </div>

          <button type="button" className="btn btn-accent" style={{ width: '100%' }} onClick={() => onApplyLighting({ ...plan, colorHex: effectiveHex })}>
            应用灯光方案
          </button>
        </div>

        {/* Col 2: Interactive Color Wheel & Swatches */}
        <div className="glass-card" style={{ padding: '14px 16px', display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 10 }}>
          <div className="card-head" style={{ marginBottom: 0 }}>
            <h2 className="card-title" style={{ fontSize: 14.5 }}>灯光颜色工作室</h2>
            <button
              type="button"
              className="btn btn-sm"
              onClick={() => setPlan((p) => ({ ...p, followModeAccent: false, colorHex: MODE_META[activeMode].accent }))}
            >
              恢复模式色
            </button>
          </div>
          <ColorWheel
            colorHex={effectiveHex}
            onChange={(hex) => setPlan((p) => ({ ...p, followModeAccent: false, colorHex: hex }))}
          />
        </div>

        {/* Col 3: A-Lid Logo & Auto-Restore Rules */}
        <div className="glass-card" style={{ padding: '14px 16px', display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 4 }}>
          <h2 className="card-title" style={{ fontSize: 14.5, marginBottom: 4 }}>标志与恢复策略</h2>

          <div className="setting-row">
            <div className="setting-row-copy">
              <span className="setting-row-title">A 面背板标志</span>
              <span className="setting-row-desc">独立控制顶盖 XISURA 灯效</span>
            </div>
            <button
              type="button"
              className={`toggle ${plan.lidLogoEnabled ? 'on' : ''}`}
              aria-pressed={plan.lidLogoEnabled}
              onClick={() => setPlan((p) => ({ ...p, lidLogoEnabled: !p.lidLogoEnabled }))}
            />
          </div>

          <div className="setting-row">
            <div className="setting-row-copy">
              <span className="setting-row-title">跟随模式主题色</span>
              <span className="setting-row-desc">切换办公 / 游戏 / 狂飙自动同步</span>
            </div>
            <button
              type="button"
              className={`toggle ${plan.followModeAccent ? 'on' : ''}`}
              aria-pressed={plan.followModeAccent}
              onClick={() => setPlan((p) => ({ ...p, followModeAccent: !p.followModeAccent }))}
            />
          </div>

          <div className="setting-row">
            <div className="setting-row-copy">
              <span className="setting-row-title">系统启动时恢复</span>
              <span className="setting-row-desc">开机后自动写入上次灯效配置</span>
            </div>
            <span className="badge ok">自动</span>
          </div>

          <div className="setting-row" style={{ borderBottom: 'none' }}>
            <div className="setting-row-copy">
              <span className="setting-row-title">睡眠唤醒后恢复</span>
              <span className="setting-row-desc">防止 EC 复位导致背光熄灭</span>
            </div>
            <span className="badge ok">自动</span>
          </div>
        </div>
      </div>
    </div>
  );
}
