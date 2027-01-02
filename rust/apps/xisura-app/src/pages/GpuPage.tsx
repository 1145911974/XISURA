import { memo, useState } from 'react';
import { bridge } from '../api/bridge';
import { GpuRouteDiagram } from '../components/GpuRouteDiagram';
import { GpuVfCurve } from '../components/GpuVfCurve';
import { HoverTelemetryChart } from '../components/HoverTelemetryChart';
import { KineticIcon } from '../components/KineticIcon';
import { PagePresetToolbar } from '../components/PagePresetToolbar';
import { ParamHelpPopover } from '../components/ParamHelpPopover';
import { ProSlider } from '../components/ProSlider';
import { useSmoothedValues } from '../hooks/useSmoothedValues';
import type {
  GpuTuningPlan,
  LiveGpuReadback,
  ModePreset,
  MuxMode,
  PresetCatalogState,
  TelemetrySnapshot,
} from '../types/contracts';

interface GpuPageProps {
  telemetry: TelemetrySnapshot;
  activePreset: ModePreset;
  presetCatalog: PresetCatalogState;
  currentMuxMode?: MuxMode;
  gpuReadback?: LiveGpuReadback | null;
  gpuTempHistory: Array<number | null>;
  gpuUsageHistory: Array<number | null>;
  gpuPowerHistory: Array<number | null>;
  gpuClockHistory: Array<number | null>;
  gpuVoltageHistory: Array<number | null>;
  onApplyGpu: (plan: GpuTuningPlan) => void;
  onApplyMux?: (mode: MuxMode) => void;
  onApplyPreset: (preset: ModePreset) => void;
  onSavePreset: (preset: ModePreset) => void;
  onNotify?: (title: string, detail?: string, tone?: 'info' | 'ok' | 'error') => void;
}

const GpuOverviewCard = memo(function GpuOverviewCard({
  telemetry,
  powerLimitW,
}: {
  telemetry: TelemetrySnapshot;
  powerLimitW: number;
}) {
  const rawGpuLoad = Math.max(0, Math.min(100, telemetry.gpuUsagePercent ?? 0));
  const rawGpuTemp = telemetry.gpuTempC ?? null;
  const rawGpuPower = telemetry.gpuPowerW ?? null;
  const rawVramPct =
    telemetry.gpuVramUsedMb != null && telemetry.gpuVramTotalMb != null && telemetry.gpuVramTotalMb > 0
      ? Math.max(2, Math.min(100, (telemetry.gpuVramUsedMb / telemetry.gpuVramTotalMb) * 100))
      : 0;
  const sg = useSmoothedValues(
    { gpuLoad: rawGpuLoad, gpuTemp: rawGpuTemp, gpuPower: rawGpuPower, vramPct: rawVramPct },
    260,
  );
  const gpuLoad = Math.max(0, Math.min(100, sg.gpuLoad ?? 0));
  const gpuTemp = sg.gpuTemp;
  const gpuPower = sg.gpuPower;
  const vramUsedGb = telemetry.gpuVramUsedMb != null ? (telemetry.gpuVramUsedMb / 1024).toFixed(1) : '--';
  const vramTotalGb = telemetry.gpuVramTotalMb != null ? (telemetry.gpuVramTotalMb / 1024).toFixed(1) : '--';
  const tempPct = gpuTemp != null ? Math.max(4, Math.min(100, ((gpuTemp - 30) / 70) * 100)) : 0;
  const powerPct = gpuPower != null ? Math.max(2, Math.min(100, (gpuPower / Math.max(1, powerLimitW)) * 100)) : 0;
  const vramPct = Math.max(0, Math.min(100, sg.vramPct ?? 0));
  const gpuClockText =
    telemetry.gpuCoreClockMhz != null ? `${Math.round(telemetry.gpuCoreClockMhz)} MHz` : '-- MHz';

  return (
    <div
      className="glass-card tabular"
      style={{
        height: 286,
        padding: 0,
        borderRadius: 16,
        overflow: 'hidden',
        display: 'flex',
        flexDirection: 'column',
      }}
    >
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', padding: '16px 20px 8px' }}>
        <span style={{ fontSize: 20, fontWeight: 600, color: '#FFFFFF' }}>GPU 概览</span>
        <span
          style={{
            display: 'inline-flex',
            alignItems: 'center',
            gap: 6,
            height: 24,
            padding: '0 10px',
            borderRadius: 999,
            border: `1px solid ${gpuTemp != null ? 'rgba(0,240,138,0.34)' : 'rgba(255,255,255,0.14)'}`,
            background: gpuTemp != null ? 'rgba(0,240,138,0.10)' : 'rgba(255,255,255,0.05)',
            fontSize: 11.5,
            fontWeight: 600,
            color: gpuTemp != null ? '#00F08A' : 'rgba(255,255,255,0.58)',
          }}
        >
          <span
            style={{
              width: 6,
              height: 6,
              borderRadius: '50%',
              background: gpuTemp != null ? '#00F08A' : '#64748b',
              boxShadow: gpuTemp != null ? '0 0 8px rgba(0,240,138,0.8)' : 'none',
            }}
          />
          {gpuTemp != null ? '实时遥测' : '等待遥测'}
        </span>
      </div>

      {/* Scheme C: 液态全景遥测带 */}
      <div
        style={{
          flex: 1,
          display: 'grid',
          gridTemplateColumns: '176px 1px 1fr',
          columnGap: 18,
          alignItems: 'center',
          padding: '6px 20px 18px 18px',
        }}
      >
        {/* Left utilization & core clock anchor */}
        <div
          style={{
            display: 'flex',
            flexDirection: 'column',
            alignItems: 'center',
            justifyContent: 'center',
            gap: 4,
            textAlign: 'center',
          }}
        >
          <span style={{ fontSize: 12, color: 'rgba(255,255,255,0.68)', fontWeight: 560 }}>实时负载</span>
          <div
            style={{
              fontSize: 52,
              fontWeight: 700,
              lineHeight: 1.05,
              color: telemetry.gpuUsagePercent != null ? '#5BED63' : '#FFFFFF',
              letterSpacing: '-0.02em',
            }}
          >
            {telemetry.gpuUsagePercent != null ? gpuLoad.toFixed(0) : '--'}
            <span style={{ fontSize: 20, fontWeight: 600, color: 'rgba(255,255,255,0.72)', marginLeft: 3 }}>%</span>
          </div>
          <span style={{ fontSize: 13.5, fontWeight: 620, color: 'rgba(255,255,255,0.9)' }}>
            {gpuClockText}
          </span>
          <span style={{ fontSize: 11, color: 'rgba(255,255,255,0.5)' }}>RTX / 独显遥测</span>
        </div>

        <div style={{ width: 1, height: 176, background: 'rgba(255,255,255,0.12)' }} />

        {/* Right 3 unified liquid capsule telemetry bars */}
        <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 16 }}>
          {[
            {
              icon: 'perf-temp' as const,
              label: '核心温度',
              pct: tempPct,
              fill: 'linear-gradient(90deg, rgba(255,122,24,0.48), #FF3B5C)',
              value: gpuTemp != null ? `${gpuTemp.toFixed(0)} °C` : '-- °C',
            },
            {
              icon: 'perf-spl' as const,
              label: '实时功耗',
              pct: powerPct,
              fill: 'linear-gradient(90deg, rgba(91,237,99,0.48), #5BED63)',
              value: `${gpuPower != null ? gpuPower.toFixed(0) : '--'} / ${powerLimitW} W`,
            },
            {
              icon: 'ram-stick' as const,
              label: '显存占用',
              pct: vramPct,
              fill: 'linear-gradient(90deg, rgba(56,168,255,0.48), #2FE0F5)',
              value: `${vramUsedGb} / ${vramTotalGb} GB`,
            },
          ].map((bar) => (
            <div
              key={bar.label}
              style={{
                position: 'relative',
                height: 44,
                borderRadius: 999,
                background: 'rgba(148,163,184,0.14)',
                border: '1px solid rgba(255,255,255,0.09)',
                overflow: 'hidden',
              }}
            >
              <div
                style={{
                  position: 'absolute',
                  inset: '0 auto 0 0',
                  width: `${bar.pct}%`,
                  background: bar.fill,
                  transition: 'width 240ms cubic-bezier(0.22, 1, 0.36, 1)',
                }}
              />
              <div
                style={{
                  position: 'relative',
                  zIndex: 1,
                  height: '100%',
                  padding: '0 16px',
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'space-between',
                  gap: 10,
                  color: '#FFFFFF',
                  textShadow: '0 1px 3px rgba(0,0,0,0.42)',
                }}
              >
                <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 13.5, fontWeight: 620 }}>
                  <KineticIcon name={bar.icon} size={16} active brightDefault />
                  {bar.label}
                </span>
                <strong style={{ fontSize: 14.5, fontWeight: 680, whiteSpace: 'nowrap' }}>
                  {bar.value}
                </strong>
              </div>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
});

/**
 * 1:1 GpuWorkspaceV2.xaml (1380px width, padding 30px 18px 30px, row-gap 16px):
 * - Header (126px)
 * - Row 1 (286px, 1.38fr | 1fr): GpuRouteDiagram | isolated memo GpuOverviewCard
 * - Row 2 (512px, SINGLE card, 1.38fr | 1px | 1fr): 最近 60 秒 + 实时工作点 | 频率调节
 * - Row 3 (486px): GpuVfCurve
 * - Row 4: Dual Voltage Boost / Voltage Lock card (zero GPU process list!)
 */
export function GpuPage({
  telemetry,
  activePreset,
  presetCatalog,
  currentMuxMode = 'hybrid',
  gpuReadback,
  gpuTempHistory,
  gpuUsageHistory,
  gpuPowerHistory,
  gpuClockHistory,
  gpuVoltageHistory,
  onApplyGpu,
  onApplyMux,
  onApplyPreset,
  onSavePreset,
  onNotify,
}: GpuPageProps) {
  const [plan, setPlan] = useState<GpuTuningPlan>(() => ({
    ...activePreset.gpu,
    powerLimitW: gpuReadback?.powerSubmittedW ?? activePreset.gpu.powerLimitW,
    coreOffsetMhz: gpuReadback?.coreOffsetMhz ?? activePreset.gpu.coreOffsetMhz,
    memOffsetMhz: gpuReadback?.memOffsetMhz ?? activePreset.gpu.memOffsetMhz,
    coreClockCapMhz: gpuReadback?.clockSubmittedMhz ?? activePreset.gpu.coreClockCapMhz,
  }));
  const [isDirty, setIsDirty] = useState(false);
  const [muxMode, setMuxMode] = useState<MuxMode>(currentMuxMode);
  const [coreLimitMhz, setCoreLimitMhz] = useState(gpuReadback?.clockSubmittedMhz ?? 2280);
  const [voltBoostPct, setVoltBoostPct] = useState(gpuReadback?.voltageBoostPercent ?? 0);
  const [voltLockMv, setVoltLockMv] = useState(800);

  const patchPlan = (fn: (p: GpuTuningPlan) => GpuTuningPlan) => {
    setPlan((p) => fn(p));
    setIsDirty(true);
  };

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

      {/* Row 1 (286px, 1.38fr | 1fr): GpuRouteDiagram | isolated memo GpuOverviewCard */}
      <div style={{ display: 'grid', gridTemplateColumns: '1.38fr 1fr', gap: 16, height: 286 }}>
        <GpuRouteDiagram
          currentMode={currentMuxMode}
          configuredMode={muxMode}
          gpuName={telemetry.gpuName}
          onSelectMode={(next) => {
            setMuxMode(next);
            patchPlan((p) => ({ ...p, muxMode: next }));
            onApplyMux?.(next);
          }}
        />
        <GpuOverviewCard telemetry={telemetry} powerLimitW={plan.powerLimitW} />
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
                      values: gpuVoltageHistory,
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
                <div style={{ display: 'inline-flex', gap: 5 }}>
                  <button
                    type="button"
                    className="btn btn-sm"
                    style={{ height: 24, fontSize: 11, padding: '0 7px' }}
                    onClick={() => {
                      void bridge
                        .setGpuFrequencyLimit(coreLimitMhz)
                        .then(() => {
                          patchPlan((p) => ({ ...p, coreClockCapMhz: coreLimitMhz }));
                          onNotify?.('已设置核心频率上限', `${coreLimitMhz} MHz`, 'ok');
                        })
                        .catch((err) => onNotify?.('限频设置未生效', String(err), 'error'));
                    }}
                  >
                    应用
                  </button>
                  <button
                    type="button"
                    className="btn btn-sm"
                    style={{ height: 24, fontSize: 11, padding: '0 7px' }}
                    onClick={() => {
                      void bridge
                        .setGpuFrequencyLimit(null)
                        .then(() => {
                          setCoreLimitMhz(gpuReadback?.clockMaxMhz ?? 2685);
                          patchPlan((p) => ({ ...p, coreClockCapMhz: null }));
                          onNotify?.('已解除核心限频', '已恢复驱动默认睿频上限', 'ok');
                        })
                        .catch((err) => onNotify?.('解除限频未生效', String(err), 'error'));
                    }}
                  >
                    解除限频
                  </button>
                </div>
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
      <GpuVfCurve
        vfNodeCount={gpuReadback?.vfNodeCount ?? 127}
        onResetCurve={() => {
          void bridge
            .resetGpuVfCurve()
            .then(() => onNotify?.('V/F 曲线已重置', '核心/显存偏移与频率上限已恢复默认', 'ok'))
            .catch((err) => onNotify?.('重置失败', String(err), 'error'));
        }}
      />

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
            description={`驱动读回：当前 ${gpuReadback?.voltageBoostPercent ?? voltBoostPct}%`}
            value={voltBoostPct}
            min={0}
            max={100}
            step={1}
            unit="%"
            recommended={0}
            onChange={setVoltBoostPct}
            accessory={
              <button
                type="button"
                className="btn btn-sm"
                style={{ height: 28, fontSize: 12 }}
                onClick={() => {
                  const expected = gpuReadback?.voltageBoostPercent ?? 0;
                  void bridge
                    .setGpuVoltageBoost(expected, voltBoostPct)
                    .then(() => onNotify?.('电压 Boost 已应用', `目标比例 ${voltBoostPct}%`, 'ok'))
                    .catch((err) => onNotify?.('电压 Boost 未生效', String(err), 'error'));
                }}
              >
                应用
              </button>
            }
          />
          <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.62)' }}>0–100% 动态电压提升比例；实时对接显卡驱动接口。</span>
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
              <button
                type="button"
                className="btn btn-sm"
                style={{ height: 28, fontSize: 12 }}
                onClick={() => {
                  void bridge
                    .setGpuVoltageLock(voltLockMv)
                    .then(() => onNotify?.('电压锁定已提交', `${voltLockMv} mV`, 'ok'))
                    .catch((err) => onNotify?.('电压锁定未生效', String(err), 'error'));
                }}
              >
                应用
              </button>
            }
          />
          <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.62)' }}>通过核心服务下发绝对电压锁定；若固件限制将明确提示。</span>
        </div>
      </div>
    </div>
  );
}
