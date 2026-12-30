import { useState } from 'react';
import { GpuRouteDiagram } from '../components/GpuRouteDiagram';
import { GpuVfCurve } from '../components/GpuVfCurve';
import { HoverTelemetryChart } from '../components/HoverTelemetryChart';
import { PagePresetToolbar } from '../components/PagePresetToolbar';
import { ParamHelpPopover } from '../components/ParamHelpPopover';
import { ProSlider } from '../components/ProSlider';
import { useSmoothedValues } from '../hooks/useSmoothedValues';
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
  const powerPct = gpuPower != null ? Math.max(2, Math.min(100, (gpuPower / Math.max(1, plan.powerLimitW)) * 100)) : 0;
  const vramPct = Math.max(0, Math.min(100, sg.vramPct ?? 0));

  // Precision 270° open horseshoe utilization gauge (r=74, center 100,100)
  const arcR = 74;
  const arcLen = 2 * Math.PI * arcR * 0.75;
  const arcDash = (gpuLoad / 100) * arcLen;
  const tipAngleDeg = 135 + (gpuLoad / 100) * 270;
  const tipRad = (tipAngleDeg * Math.PI) / 180;
  const tipX = 100 + arcR * Math.cos(tipRad);
  const tipY = 100 + arcR * Math.sin(tipRad);
  const gaugeTicks = Array.from({ length: 25 }, (_, i) => {
    const deg = 135 + (i / 24) * 270;
    const rad = (deg * Math.PI) / 180;
    const isMajor = i % 6 === 0;
    const r1 = isMajor ? 84 : 86;
    const r2 = 91;
    return {
      x1: 100 + r1 * Math.cos(rad),
      y1: 100 + r1 * Math.sin(rad),
      x2: 100 + r2 * Math.cos(rad),
      y2: 100 + r2 * Math.sin(rad),
      isMajor,
    };
  });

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

      {/* Row 1 (286px, 1.38fr | 1fr): GpuRouteDiagram | Modern Vector GPU 概览 */}
      <div style={{ display: 'grid', gridTemplateColumns: '1.38fr 1fr', gap: 16, height: 286 }}>
        <GpuRouteDiagram currentMode="hybrid" configuredMode={muxMode} gpuName={telemetry.gpuName} onSelectMode={setMuxMode} />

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
          {/* Header Row */}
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

          {/* 2-Column Body: Left 270° GPU Silicon Die Gauge | Hairline | Right 3-row Telemetry Bars */}
          <div style={{ flex: 1, display: 'grid', gridTemplateColumns: '216px 1px 1fr', alignItems: 'stretch', padding: '0 18px 16px 10px' }}>
            <div style={{ display: 'grid', placeItems: 'center' }}>
              <svg viewBox="0 0 200 200" width="194" height="194" style={{ display: 'block' }} aria-label="GPU 利用率仪表">
                <defs>
                  <linearGradient id="gpu-util-grad" x1="0" y1="1" x2="1" y2="0">
                    <stop offset="0%" stopColor="#FF2560" />
                    <stop offset="100%" stopColor="#FF6B4A" />
                  </linearGradient>
                  <linearGradient id="gpu-die-sub" x1="0" y1="0" x2="1" y2="1">
                    <stop offset="0%" stopColor="#202837" />
                    <stop offset="50%" stopColor="#0f141e" />
                    <stop offset="100%" stopColor="#181f2c" />
                  </linearGradient>
                  <linearGradient id="gpu-die-core" x1="0" y1="0" x2="1" y2="1">
                    <stop offset="0%" stopColor="#353f52" />
                    <stop offset="100%" stopColor="#1d2432" />
                  </linearGradient>
                </defs>

                {gaugeTicks.map((tk, i) => (
                  <line
                    key={i}
                    x1={tk.x1}
                    y1={tk.y1}
                    x2={tk.x2}
                    y2={tk.y2}
                    stroke={tk.isMajor ? 'rgba(255,255,255,0.44)' : 'rgba(255,255,255,0.16)'}
                    strokeWidth={tk.isMajor ? 1.5 : 1}
                    strokeLinecap="round"
                  />
                ))}

                {/* 270° Recessed Track */}
                <circle
                  cx="100"
                  cy="100"
                  r={arcR}
                  fill="none"
                  stroke="rgba(255,255,255,0.10)"
                  strokeWidth="9"
                  strokeLinecap="round"
                  strokeDasharray={`${arcLen} 500`}
                  transform="rotate(135 100 100)"
                />
                {/* Soft Glow Underlay */}
                <circle
                  cx="100"
                  cy="100"
                  r={arcR}
                  fill="none"
                  stroke="#FF2560"
                  strokeOpacity="0.22"
                  strokeWidth="14"
                  strokeLinecap="round"
                  strokeDasharray={`${arcDash} 500`}
                  transform="rotate(135 100 100)"
                />
                {/* Crisp Gradient Active Arc */}
                <circle
                  cx="100"
                  cy="100"
                  r={arcR}
                  fill="none"
                  stroke="url(#gpu-util-grad)"
                  strokeWidth="9"
                  strokeLinecap="round"
                  strokeDasharray={`${arcDash} 500`}
                  transform="rotate(135 100 100)"
                />
                {gpuLoad > 0 && <circle cx={tipX} cy={tipY} r="4.5" fill="#FFFFFF" stroke="#FF3B6B" strokeWidth="2" />}

                {/* Central Vector Metallic GPU Silicon Die */}
                <g>
                  {[-28, -17, -6, 6, 17, 28].map((o) => (
                    <g key={o} stroke="rgba(255,255,255,0.28)" strokeWidth="1.4" strokeLinecap="round">
                      <line x1={100 + o} y1={50} x2={100 + o} y2={55} />
                      <line x1={100 + o} y1={145} x2={100 + o} y2={150} />
                      <line x1={50} y1={100 + o} x2={55} y2={100 + o} />
                      <line x1={145} y1={100 + o} x2={150} y2={100 + o} />
                    </g>
                  ))}
                  <rect x="55" y="55" width="90" height="90" rx="18" fill="url(#gpu-die-sub)" stroke="rgba(255,255,255,0.24)" strokeWidth="1.2" />
                  <rect x="65" y="65" width="70" height="70" rx="12" fill="url(#gpu-die-core)" stroke="rgba(255,255,255,0.34)" strokeWidth="1" />
                  <text x="100" y="99" textAnchor="middle" fill="#FFFFFF" fontSize="28" fontWeight="650">
                    {telemetry.gpuUsagePercent != null ? gpuLoad.toFixed(0) : '--'}
                    <tspan fontSize="13" fontWeight="600" fill="rgba(255,255,255,0.72)"> %</tspan>
                  </text>
                  <text x="100" y="120" textAnchor="middle" fill="rgba(255,255,255,0.66)" fontSize="10.5" fontWeight="560" letterSpacing="0.5">
                    GPU 利用率
                  </text>
                </g>
              </svg>
            </div>

            <div style={{ background: 'rgba(255,255,255,0.12)', margin: '10px 0' }} />

            {/* Right: 3 Clean Hairline-Separated Telemetry Rows */}
            <div style={{ display: 'grid', gridTemplateRows: '1fr 1px 1fr 1px 1fr', paddingLeft: 18 }}>
              {/* Row 1: GPU 温度 */}
              <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 8 }}>
                <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                  <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 12.5, color: 'rgba(255,255,255,0.74)' }}>
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="#FFFFFF" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round">
                      <path d="M14 14.76V5a2 2 0 1 0-4 0v9.76a4 4 0 1 0 4 0Z" />
                      <line x1="12" y1="9" x2="12" y2="17" />
                    </svg>
                    GPU 温度
                  </span>
                  <span style={{ fontSize: 22, fontWeight: 650, color: '#FFFFFF', lineHeight: 1 }}>
                    {gpuTemp != null ? gpuTemp.toFixed(0) : '--'}
                    <span style={{ fontSize: 13, fontWeight: 560, color: 'rgba(255,255,255,0.68)', marginLeft: 3 }}>°C</span>
                  </span>
                </div>
                <div className="thermal-spectrum-bar" style={{ height: 5, borderRadius: 999 }}>
                  <div
                    className="thermal-dot"
                    style={{ left: `${tempPct}%`, width: 10, height: 10, borderWidth: 1.5, transition: 'none' }}
                  />
                </div>
              </div>

              <div style={{ background: 'rgba(255,255,255,0.10)' }} />

              {/* Row 2: GPU 功耗 */}
              <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 8 }}>
                <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                  <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 12.5, color: 'rgba(255,255,255,0.74)' }}>
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="#FFFFFF" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round">
                      <path d="M13 2 4 14h7l-1 8 9-12h-7l1-8Z" />
                    </svg>
                    GPU 功耗
                  </span>
                  <span style={{ fontSize: 22, fontWeight: 650, color: '#FFFFFF', lineHeight: 1 }}>
                    {gpuPower != null ? gpuPower.toFixed(0) : '--'}
                    <span style={{ fontSize: 13, fontWeight: 560, color: 'rgba(255,255,255,0.68)', marginLeft: 3 }}>W</span>
                    <span style={{ fontSize: 11, fontWeight: 500, color: 'rgba(255,255,255,0.46)', marginLeft: 6 }}>/ {plan.powerLimitW}W</span>
                  </span>
                </div>
                <div style={{ height: 5, borderRadius: 999, background: 'rgba(255,255,255,0.10)', overflow: 'hidden' }}>
                  <div
                    style={{
                      width: `${powerPct}%`,
                      height: '100%',
                      borderRadius: 999,
                      background: 'linear-gradient(90deg, #FF7A1A 0%, #FFB22F 100%)',
                    }}
                  />
                </div>
              </div>

              <div style={{ background: 'rgba(255,255,255,0.10)' }} />

              {/* Row 3: 显存占用 */}
              <div style={{ display: 'flex', flexDirection: 'column', justifyContent: 'center', gap: 8 }}>
                <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                  <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 12.5, color: 'rgba(255,255,255,0.74)' }}>
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="#FFFFFF" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round">
                      <rect x="3" y="7" width="18" height="10" rx="2" />
                      <path d="M7 10.5v3M11 10.5v3M15 10.5v3M18 10.5v3M6 17v2.5M10 17v2.5M14 17v2.5M18 17v2.5" />
                    </svg>
                    显存占用
                  </span>
                  <span style={{ fontSize: 19, fontWeight: 650, color: '#FFFFFF', lineHeight: 1 }}>
                    {vramUsedGb} / {vramTotalGb}
                    <span style={{ fontSize: 12, fontWeight: 560, color: 'rgba(255,255,255,0.68)', marginLeft: 4 }}>GB</span>
                  </span>
                </div>
                <div style={{ height: 5, borderRadius: 999, background: 'rgba(255,255,255,0.10)', overflow: 'hidden' }}>
                  <div
                    style={{
                      width: `${vramPct}%`,
                      height: '100%',
                      borderRadius: 999,
                      background: 'linear-gradient(90deg, #38BDF8 0%, #818CF8 100%)',
                    }}
                  />
                </div>
              </div>
            </div>
          </div>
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
