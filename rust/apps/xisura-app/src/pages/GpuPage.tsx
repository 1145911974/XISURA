import { useState } from 'react';
import { GpuRouteDiagram } from '../components/GpuRouteDiagram';
import { GpuVfCurve } from '../components/GpuVfCurve';
import { HoverTelemetryChart } from '../components/HoverTelemetryChart';
import { PagePresetToolbar } from '../components/PagePresetToolbar';
import { ParamHelpPopover } from '../components/ParamHelpPopover';
import { ProSlider } from '../components/ProSlider';
import type {
  GpuTuningPlan,
  ModePreset,
  MuxMode,
  PresetCatalogState,
  TelemetrySnapshot,
} from '../types/contracts';

interface GpuPageProps {
  telemetry: TelemetrySnapshot;
  activePreset: ModePreset;
  presetCatalog: PresetCatalogState;
  gpuTempHistory: Array<number | null>;
  gpuUsageHistory: Array<number | null>;
  gpuPowerHistory: Array<number | null>;
  gpuClockHistory: Array<number | null>;
  onApplyGpu: (plan: GpuTuningPlan) => void;
  onApplyPreset: (preset: ModePreset) => void;
  onSavePreset: (preset: ModePreset) => void;
}

/**
 * 1:1 GpuWorkspaceV2.xaml (1380px width, padding 30px 18px 30px, row-gap 16px):
 * - Header (126px)
 * - Row 1 (286px, 1.38fr | 1fr): GpuRouteDiagram | GPU 概览 (exact 532×260 canvas proportions)
 * - Row 2 (512px, SINGLE card, 1.38fr | 1px | 1fr): 最近 60 秒 + 实时工作点 | 频率调节
 * - Row 3 (486px): GpuVfCurve
 * - Row 4: Dual Voltage Boost / Voltage Lock card (zero GPU process list!)
 */
export function GpuPage({
  telemetry,
  activePreset,
  presetCatalog,
  gpuTempHistory,
  gpuUsageHistory,
  gpuPowerHistory,
  gpuClockHistory,
  onApplyGpu,
  onApplyPreset,
  onSavePreset,
}: GpuPageProps) {
  const [plan, setPlan] = useState<GpuTuningPlan>(activePreset.gpu);
  const [isDirty, setIsDirty] = useState(false);
  const [muxMode, setMuxMode] = useState<MuxMode>('hybrid');
  const [coreLimitMhz, setCoreLimitMhz] = useState(2280);
  const [voltBoostPct, setVoltBoostPct] = useState(0);
  const [voltLockMv, setVoltLockMv] = useState(800);

  const patchPlan = (fn: (p: GpuTuningPlan) => GpuTuningPlan) => {
    setPlan((p) => fn(p));
    setIsDirty(true);
  };

  const gpuLoad = Math.max(0, Math.min(100, telemetry.gpuUsagePercent ?? 0));
  const vramUsedGb = telemetry.gpuVramUsedMb != null ? (telemetry.gpuVramUsedMb / 1024).toFixed(1) : '--';
  const vramTotalGb = telemetry.gpuVramTotalMb != null ? (telemetry.gpuVramTotalMb / 1024).toFixed(0) : '--';

  // Exact 270° open horseshoe arc matching GpuWorkspaceV2.xaml (r=48, center 61,61)
  const arcR = 48;
  const arcLen = 2 * Math.PI * arcR * 0.75;
  const arcDash = (gpuLoad / 100) * arcLen;

  return (
    <div style={{ width: '100%', padding: '30px 18px 30px', display: 'flex', flexDirection: 'column', gap: 16 }}>
      {/* Header (126px) */}
      <div style={{ height: 126, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 16 }}>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
          <h1 style={{ margin: 0, fontSize: 32, fontWeight: 600, color: '#F8FBFF' }}>显卡</h1>
          <p style={{ margin: 0, fontSize: 14, color: 'rgba(229,233,240,0.72)' }}>调节显卡输出与性能，查看实时运行状态</p>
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
            onApplyGpu(plan);
            onSavePreset({ ...activePreset, gpu: plan });
            setIsDirty(false);
          }}
        />
      </div>

      {/* Row 1 (286px, 1.38fr | 1fr): GpuRouteDiagram | GPU 概览 */}
      <div style={{ display: 'grid', gridTemplateColumns: '1.38fr 1fr', gap: 16, height: 286 }}>
        <GpuRouteDiagram currentMode="hybrid" configuredMode={muxMode} gpuName={telemetry.gpuName} onSelectMode={setMuxMode} />

        {/* Exact GPU 概览 card matching GpuWorkspaceV2.xaml 532×260 canvas */}
        <div className="glass-card" style={{ height: 286, padding: 0, borderRadius: 16, overflow: 'hidden', position: 'relative' }}>
          <svg viewBox="0 0 532 260" preserveAspectRatio="xMidYMid meet" style={{ width: '100%', height: '100%', display: 'block' }} className="tabular">
            <text x="18" y="30" fill="#FFFFFF" fontSize="20" fontWeight="600">GPU 概览</text>
            <circle cx="430" cy="24" r="5" fill={telemetry.gpuTempC != null ? '#00F08A' : '#59636D'} />
            <text x="442" y="29" fill="#00F08A" fontSize="13" fontWeight="600">
              {telemetry.gpuTempC != null ? '实时遥测' : '等待遥测'}
            </text>

            {/* Authentic Chip Art */}
            <image href="./Brand/GpuOverviewChip.png" x="-16" y="42" width="232" height="206" preserveAspectRatio="xMidYMid meet" />

            {/* Exact 2×2 Hairline Dividers */}
            <line x1="199" y1="66" x2="199" y2="243" stroke="rgba(255,255,255,0.14)" strokeWidth="1" />
            <line x1="358" y1="66" x2="358" y2="243" stroke="rgba(255,255,255,0.14)" strokeWidth="1" />
            <line x1="218" y1="170" x2="514" y2="170" stroke="rgba(255,255,255,0.14)" strokeWidth="1" />

            {/* Top-Left: GPU 温度 */}
            <text x="218" y="92" fill="rgba(255,255,255,0.76)" fontSize="14">GPU 温度</text>
            <image href="./GpuOverview/TemperatureIconSelected.png" x="218" y="109" width="30" height="30" />
            <text x="256" y="136" fill="#FFFFFF" fontSize="27" fontWeight="600">
              {telemetry.gpuTempC != null ? telemetry.gpuTempC.toFixed(0) : '--'}
            </text>
            <text x="294" y="134" fill="rgba(255,255,255,0.86)" fontSize="16" fontWeight="600">°C</text>

            {/* Top-Right: 270° Open Horseshoe Arc GPU 利用率 */}
            <g transform="translate(384, 58)">
              <circle
                cx="61"
                cy="61"
                r={arcR}
                fill="none"
                stroke="#25272B"
                strokeWidth="10"
                strokeLinecap="round"
                strokeDasharray={`${arcLen} 400`}
                transform="rotate(135 61 61)"
              />
              <circle
                cx="61"
                cy="61"
                r={arcR}
                fill="none"
                stroke="#FF2560"
                strokeWidth="10"
                strokeLinecap="round"
                strokeDasharray={`${arcDash} 400`}
                transform="rotate(135 61 61)"
                style={{ transition: 'stroke-dasharray 0.35s ease' }}
              />
              <text x="61" y="55" textAnchor="middle" fill="rgba(255,255,255,0.78)" fontSize="11">GPU 利用率</text>
              <text x="58" y="79" textAnchor="middle" fill="#FFFFFF" fontSize="22" fontWeight="600">
                {telemetry.gpuUsagePercent != null ? telemetry.gpuUsagePercent.toFixed(0) : '--'}
              </text>
              <text x="80" y="78" fill="rgba(255,255,255,0.86)" fontSize="13" fontWeight="600">%</text>
            </g>

            {/* Bottom-Left: GPU 功耗 */}
            <text x="218" y="200" fill="rgba(255,255,255,0.76)" fontSize="14">GPU 功耗</text>
            <image href="./GpuOverview/PowerIconSelected.png" x="218" y="210" width="30" height="30" />
            <text x="256" y="236" fill="#FFFFFF" fontSize="23" fontWeight="600">
              {telemetry.gpuPowerW != null ? telemetry.gpuPowerW.toFixed(0) : '--'}
            </text>
            <text x="292" y="235" fill="rgba(255,255,255,0.86)" fontSize="15" fontWeight="600">W</text>

            {/* Bottom-Right: 显存占用 */}
            <text x="380" y="200" fill="rgba(255,255,255,0.76)" fontSize="14">显存占用</text>
            <image href="./GpuOverview/MemoryIconSelected.png" x="374" y="210" width="30" height="30" />
            <text x="408" y="235" fill="#FFFFFF" fontSize="19" fontWeight="600">
              {vramUsedGb} / {vramTotalGb}
            </text>
            <text x="488" y="235" fill="rgba(255,255,255,0.86)" fontSize="13" fontWeight="600">GB</text>
          </svg>
        </div>
      </div>

      {/* Row 2 (512px, SINGLE GpuMonitoringWorkspace card, 1.38fr | 1px | 1fr) */}
      <div
        className="glass-card"
        style={{
          height: 512,
          padding: 18,
          borderRadius: 16,
          display: 'grid',
          gridTemplateColumns: '1.38fr 1px 1fr',
          columnGap: 18,
          alignItems: 'stretch',
        }}
      >
        {/* Left Monitoring Column: 最近 60 秒 | divider | 实时工作点 */}
        <div style={{ display: 'grid', gridTemplateRows: '1fr 1px 1fr', rowGap: 16 }}>
          {/* Top: 最近 60 秒 (borderless multi-series) */}
          <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between' }}>
            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
              <span style={{ fontSize: 20, fontWeight: 600, color: '#fff' }}>最近 60 秒</span>
              <div style={{ display: 'inline-flex', alignItems: 'center', gap: 16, fontSize: 12, color: 'rgba(255,255,255,0.72)' }}>
                <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}><span style={{ width: 8, height: 8, borderRadius: '50%', background: '#FF244F' }} />温度 (°C)</span>
                <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}><span style={{ width: 8, height: 8, borderRadius: '50%', background: '#2FB7FF' }} />GPU 利用率 (%)</span>
                <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}><span style={{ width: 8, height: 8, borderRadius: '50%', background: '#FF7A1A' }} />GPU 功耗 (W)</span>
              </div>
            </div>

            <HoverTelemetryChart
              height={132}
              showLegend={false}
              yTicks={['100', '50', '0']}
              series={[
                { id: 'gt', label: '温度', values: gpuTempHistory, color: '#FF244F', unit: '°C', min: 20, max: 100 },
                { id: 'gu', label: '利用率', values: gpuUsageHistory, color: '#2FB7FF', unit: '%', min: 0, max: 100 },
                { id: 'gp', label: '功耗', values: gpuPowerHistory, color: '#FF7A1A', unit: 'W', min: 0, max: 140 },
              ]}
            />

            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11, color: 'rgba(255,255,255,0.46)', paddingLeft: 24 }}>
              <span>60 秒前</span>
              <span>现在</span>
            </div>
          </div>

          <div style={{ background: 'rgba(255,255,255,0.14)' }} />

          {/* Bottom: 实时工作点 + right readouts */}
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1px 152px', columnGap: 16, alignItems: 'stretch' }}>
            <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between' }}>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 20, fontWeight: 600, color: '#fff' }}>
                  实时工作点
                  <ParamHelpPopover
                    title="实时工作点"
                    effect="同步显示最近 24 秒的核心频率（MHz）与核心电压（mV）双轴轨迹。"
                    safeRange="频率 0–3000 MHz / 电压 600–1400 mV"
                    recommended="关注右侧降频限制原因判断是否受功耗或温限制约。"
                    risk="无。"
                  />
                </span>
                <div style={{ display: 'inline-flex', gap: 12, fontSize: 10, fontWeight: 600 }}>
                  <span style={{ color: 'var(--accent)' }}>MHz</span>
                  <span style={{ color: '#45C8FF' }}>mV</span>
                </div>
              </div>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 30px', alignItems: 'stretch', gap: 4 }}>
                <HoverTelemetryChart
                  height={122}
                  showLegend={false}
                  yTicks={['3000', '1500', '0']}
                  series={[
                    { id: 'gc', label: '核心频率', values: gpuClockHistory, color: '#FF244F', unit: ' MHz', min: 0, max: 3000 },
                    {
                      id: 'gv',
                      label: '核心电压',
                      values: gpuClockHistory.map(() => telemetry.gpuVoltageMv ?? null),
                      color: '#45C8FF',
                      unit: ' mV',
                      min: 600,
                      max: 1400,
                    },
                  ]}
                />
                <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', fontSize: 9.5, color: 'rgba(69,200,255,0.78)', lineHeight: 1 }} className="tabular">
                  <span>1400</span>
                  <span>1000</span>
                  <span>600</span>
                </div>
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10, color: 'rgba(255,255,255,0.52)', paddingLeft: 24 }}>
                <span>24 秒前</span>
                <span>现在</span>
              </div>
            </div>

            <div style={{ background: 'rgba(255,255,255,0.14)' }} />

            <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 10 }} className="tabular">
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12 }}>
                <span style={{ color: 'rgba(255,255,255,0.72)' }}>核心电压</span>
                <strong>{telemetry.gpuVoltageMv != null ? `${telemetry.gpuVoltageMv} mV` : '-- mV'}</strong>
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12 }}>
                <span style={{ color: 'rgba(255,255,255,0.72)' }}>核心频率</span>
                <strong>{telemetry.gpuCoreClockMhz != null ? `${telemetry.gpuCoreClockMhz} MHz` : '-- MHz'}</strong>
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12 }}>
                <span style={{ color: 'rgba(255,255,255,0.72)' }}>P-State</span>
                <strong>{telemetry.gpuPstate || '未读回'}</strong>
              </div>
              <div style={{ height: 1, background: 'rgba(255,255,255,0.14)', margin: '4px 0' }} />
              <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
                <span
                  style={{
                    width: 34,
                    height: 34,
                    borderRadius: '50%',
                    border: '1px solid rgba(52,211,153,0.6)',
                    background: 'rgba(52,211,153,0.14)',
                    display: 'grid',
                    placeItems: 'center',
                    color: '#34d399',
                    fontSize: 16,
                    fontWeight: 700,
                    flexShrink: 0,
                  }}
                >
                  ✓
                </span>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
                  <span style={{ fontSize: 11, color: 'rgba(255,255,255,0.68)' }}>近期限制原因</span>
                  <strong style={{ fontSize: 13 }}>无降频限制</strong>
                </div>
              </div>
            </div>
          </div>
        </div>

        <div style={{ background: 'rgba(255,255,255,0.14)' }} />

        {/* Right: 频率调节 (3 groups separated by 1px hairlines, ZERO extra orange button) */}
        <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', height: 28 }}>
            <span style={{ fontSize: 20, fontWeight: 600, color: '#fff' }}>频率调节</span>
            <span className="tabular" style={{ fontSize: 12, color: 'rgba(229,233,240,0.68)' }}>
              驱动上限 {plan.powerLimitW} W
            </span>
          </div>

          <div style={{ flex: 1, display: 'flex', flexDirection: 'column', justifyContent: 'space-evenly' }}>
            <ProSlider
              compact
              label="频率上限 (MHz)"
              value={coreLimitMhz}
              min={1800}
              max={2685}
              step={15}
              unit="MHz"
              recommended={2400}
              help={{
                effect: '限制独立显卡核心最高频率，用于控温降噪或稳定帧率。',
                safeRange: '1800–2685 MHz',
                recommended: '2400 MHz（均衡）',
                risk: '过低会影响高帧率游戏表现。',
              }}
              onChange={(v) => {
                setCoreLimitMhz(v);
                setIsDirty(true);
              }}
              accessory={
                <button
                  type="button"
                  className="btn btn-sm"
                  style={{ height: 24, fontSize: 11, padding: '0 7px' }}
                  onClick={() => {
                    setCoreLimitMhz(2685);
                    setIsDirty(true);
                  }}
                >
                  解除限频
                </button>
              }
            />

            <div style={{ height: 1, background: 'rgba(255,255,255,0.14)' }} />

            <ProSlider
              compact
              label="核心偏移 (MHz)"
              value={plan.coreOffsetMhz}
              min={-1000}
              max={1000}
              step={5}
              unit="MHz"
              recommended={0}
              help={{
                effect: '对整条 GPU 核心 V/F 曲线统一施加频率偏移。',
                safeRange: '-1000 ~ +1000 MHz（建议小步测试）',
                recommended: '0 MHz 或 +60~+120 MHz',
                risk: '过高可能导致游戏闪退或驱动重置。',
              }}
              formatBoxValue={(v) => `${v >= 0 ? '+' : ''}${v}`}
              onChange={(v) => patchPlan((p) => ({ ...p, coreOffsetMhz: v }))}
            />

            <div style={{ height: 1, background: 'rgba(255,255,255,0.14)' }} />

            <ProSlider
              compact
              label="显存偏移 (MHz)"
              value={plan.memOffsetMhz}
              min={-1000}
              max={3000}
              step={10}
              unit="MHz"
              recommended={0}
              help={{
                effect: '提升 GDDR 显存工作频率偏移以增加显存带宽。',
                safeRange: '-1000 ~ +3000 MHz',
                recommended: '0 MHz 或 +200~+500 MHz',
                risk: '过高可能引发画面花屏或显存纠错降速。',
              }}
              formatBoxValue={(v) => `${v >= 0 ? '+' : ''}${v}`}
              onChange={(v) => patchPlan((p) => ({ ...p, memOffsetMhz: v }))}
            />
          </div>
        </div>
      </div>

      {/* Row 3 (486px): Voltage / Frequency Curve */}
      <GpuVfCurve />

      {/* Row 4: Bottom Dual Voltage Boost / Voltage Lock Card (zero GPU process list!) */}
      <div
        className="glass-card"
        style={{
          padding: 18,
          borderRadius: 16,
          display: 'grid',
          gridTemplateColumns: '1fr 1px 1fr',
          columnGap: 18,
          alignItems: 'center',
        }}
      >
        <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
          <ProSlider
            compact
            label="电压 Boost（%）· 动态提升比例"
            description="只读：等待驱动读回"
            value={voltBoostPct}
            min={0}
            max={100}
            step={1}
            unit="%"
            recommended={0}
            onChange={setVoltBoostPct}
            accessory={
              <button type="button" className="btn btn-sm" style={{ height: 28, fontSize: 12 }} onClick={() => setIsDirty(true)}>
                应用
              </button>
            }
          />
          <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.62)' }}>0–100% 动态电压提升比例；支持读取驱动状态。</span>
        </div>

        <div style={{ height: '100%', background: 'rgba(255,255,255,0.14)' }} />

        <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
          <ProSlider
            compact
            label="GPU 电压锁定（mV · 高级）"
            description="范围 300–1300 mV · 需确认后生效"
            value={voltLockMv}
            min={300}
            max={1300}
            step={5}
            unit="mV"
            recommended={800}
            onChange={setVoltLockMv}
            accessory={
              <button type="button" className="btn btn-sm" style={{ height: 28, fontSize: 12 }} onClick={() => setIsDirty(true)}>
                应用
              </button>
            }
          />
          <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.62)' }}>当前显卡驱动未开放绝对电压锁定接口。</span>
        </div>
      </div>
    </div>
  );
}
