import { useState } from 'react';
import {
  MODE_META,
  type ControlModeId,
  type KeyboardEffect,
  type KeyboardLightingPlan,
  type ModePreset,
} from '../types/contracts';
import { KineticIcon } from '../components/KineticIcon';

interface LightingPageProps {
  activeMode: ControlModeId;
  activePreset: ModePreset;
  onApplyLighting: (plan: KeyboardLightingPlan) => void;
}

const SWATCHES = ['#38a8ff', '#ff7a18', '#ff2438', '#2ee89a', '#b666ff', '#e2e8f0'];

export function LightingPage({ activeMode, activePreset, onApplyLighting }: LightingPageProps) {
  const [plan, setPlan] = useState<KeyboardLightingPlan>(activePreset.lighting);
  const accent = plan.followModeAccent ? MODE_META[activeMode].accent : plan.colorHex;

  const update = (patch: Partial<KeyboardLightingPlan>) => {
    setPlan((prev) => ({ ...prev, ...patch }));
  };

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1 className="page-title">灯光管理</h1>
          <p className="page-subtitle">键盘 RGB 背光 · 蛟龙背板灯（与当前模式主题色联动）</p>
        </div>
        <button type="button" className="btn primary" onClick={() => onApplyLighting({ ...plan, colorHex: accent })}>
          应用灯光设置
        </button>
      </div>

      {/* Live Preview Deck */}
      <section className="glass-card" style={{ padding: '22px 24px' }}>
        <div
          style={{
            height: 112,
            borderRadius: 12,
            border: `1px solid ${plan.effect === 'off' ? 'rgba(255,255,255,0.1)' : accent}`,
            background:
              plan.effect === 'off'
                ? 'rgba(5,7,11,0.8)'
                : `radial-gradient(ellipse at center, ${accent}44 0%, rgba(7,10,16,0.85) 75%)`,
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            gap: 24,
            transition: 'all 0.3s ease',
          }}
        >
          <KineticIcon name="kb-backlight" size={32} active={plan.effect !== 'off'} />
          <div style={{ textAlign: 'center' }}>
            <div style={{ fontSize: 15, fontWeight: 600 }}>实时灯效预览</div>
            <div className="card-hint">
              {plan.effect === 'off' ? '已关闭背光' : `亮度 ${plan.brightnessPercent}% · ${accent.toUpperCase()}`}
            </div>
          </div>
          <KineticIcon name="lid-logo" size={32} active={plan.lidLogoEnabled} />
        </div>
      </section>

      <section className="glass-card">
        <div className="setting-row">
          <div className="setting-row-copy">
            <span className="setting-row-title">键盘灯效模式</span>
            <span className="setting-row-desc">MI/16 硬件背光控制</span>
          </div>
          <div className="seg-group">
            {([
              ['static', '常亮'],
              ['breathing', '呼吸'],
              ['wave', '流光'],
              ['off', '关闭'],
            ] as Array<[KeyboardEffect, string]>).map(([eff, label]) => (
              <button
                key={eff}
                type="button"
                className={`seg-btn ${plan.effect === eff ? 'active' : ''}`}
                onClick={() => update({ effect: eff })}
              >
                {label}
              </button>
            ))}
          </div>
        </div>

        <div className="setting-row">
          <div className="setting-row-copy">
            <span className="setting-row-title">跟随当前模式主题色</span>
            <span className="setting-row-desc">切换办公/游戏/狂飙/自定义时自动同步颜色</span>
          </div>
          <button
            type="button"
            role="switch"
            aria-checked={plan.followModeAccent}
            className={`toggle ${plan.followModeAccent ? 'on' : ''}`}
            onClick={() => update({ followModeAccent: !plan.followModeAccent })}
          />
        </div>

        <div className="setting-row">
          <div className="setting-row-copy">
            <span className="setting-row-title">自定义色板</span>
            <span className="setting-row-desc">关闭跟随模式色后可直接指定主色</span>
          </div>
          <div style={{ display: 'flex', gap: 8 }}>
            {SWATCHES.map((hex) => (
              <button
                key={hex}
                type="button"
                aria-label={`选择颜色 ${hex}`}
                style={{
                  width: 26,
                  height: 26,
                  borderRadius: '50%',
                  background: hex,
                  border: accent === hex ? '2px solid #fff' : '1px solid rgba(255,255,255,0.2)',
                  cursor: 'pointer',
                  boxShadow: accent === hex ? `0 0 10px ${hex}` : 'none',
                }}
                onClick={() => update({ colorHex: hex, followModeAccent: false })}
              />
            ))}
          </div>
        </div>

        <div className="param-row">
          <div className="param-label">
            <span className="param-name">背光亮度</span>
            <span className="param-desc">MI/18 分级调节</span>
          </div>
          <input
            className="xis-slider"
            type="range"
            min={0}
            max={100}
            value={plan.brightnessPercent}
            onChange={(e) => update({ brightnessPercent: Number(e.target.value) })}
          />
          <div className="param-readout">{plan.brightnessPercent}%</div>
        </div>

        <div className="setting-row">
          <div className="setting-row-copy">
            <span className="setting-row-title">A 面背板灯</span>
            <span className="setting-row-desc">独立控制机身外盖 XISURA 标识灯效</span>
          </div>
          <button
            type="button"
            role="switch"
            aria-checked={plan.lidLogoEnabled}
            className={`toggle ${plan.lidLogoEnabled ? 'on' : ''}`}
            onClick={() => update({ lidLogoEnabled: !plan.lidLogoEnabled })}
          />
        </div>
      </section>
    </div>
  );
}
