import { useState } from 'react';
import { AdvancedCpuTuningWorkspaceV2 } from '../components/AdvancedCpuTuningWorkspaceV2';
import { CpuBoundaryGauge } from '../components/CpuBoundaryGauge';
import { HoverTelemetryChart } from '../components/HoverTelemetryChart';
import { KineticIcon } from '../components/KineticIcon';
import { PagePresetToolbar } from '../components/PagePresetToolbar';
import { ParamHelpPopover } from '../components/ParamHelpPopover';
import { ProSlider } from '../components/ProSlider';
import type {
  ControlModeId,
  CpuTuningPlan,
  LiveCpuReadback,
  ModePreset,
  PresetCatalogState,
  TelemetrySnapshot,
} from '../types/contracts';

interface PerformancePageProps {
  activeMode: ControlModeId;
  activePreset: ModePreset;
  presetCatalog: PresetCatalogState;
  telemetry: TelemetrySnapshot;
  cpuReadback?: LiveCpuReadback | null;
  biosVersion?: string | null;
  windowsPowerMode?: 'efficiency' | 'balanced' | 'performance';
  cpuTempHistory: Array<number | null>;
  cpuUsageHistory: Array<number | null>;
  initialAdvancedOpen?: boolean;
  onApplyCpu: (plan: CpuTuningPlan) => void;
  onChangePowerMode?: (mode: 'efficiency' | 'balanced' | 'performance') => void;
  onApplyPreset: (preset: ModePreset) => void;
  onSavePreset: (preset: ModePreset) => void;
  onNotify?: (title: string, detail?: string, tone?: 'info' | 'ok' | 'error') => void;
}

const MODE_REC: Record<ControlModeId, { spl: number; sppt: number; temp: number; co: number }> = {
  office: { spl: 45, sppt: 55, temp: 75, co: -15 },
  gaming: { spl: 55, sppt: 65, temp: 85, co: -10 },
  turbo: { spl: 75, sppt: 75, temp: 95, co: -15 },
  custom1: { spl: 50, sppt: 60, temp: 80, co: -10 },
  custom2: { spl: 60, sppt: 70, temp: 88, co: -12 },
  custom3: { spl: 70, sppt: 75, temp: 92, co: -15 },
};

/**
 * 1:1 PerformanceWorkspaceV2.xaml (1380px width, padding 30px 18px 28px):
 * - Header (min-height 104, margin-bottom 16)
 * - Main Grid (height 708, 1.53fr | 1fr, gap 16)
 *   - Left: 基础调校 (5 single-row PerformanceParameterRowV2 with 1px horizontal dividers)
 *   - Right: CPU 运行边界 (4-quadrant CpuBoundaryGauge + 54px borderless trend + 4 hairline rows)
 * - Bottom: 高级 CPU 调校 expandable button (height 104)
 */
export function PerformancePage({
  activeMode,
  activePreset,
  presetCatalog,
  telemetry,
  cpuReadback,
  biosVersion,
  windowsPowerMode = 'balanced',
  cpuTempHistory,
  cpuUsageHistory,
  initialAdvancedOpen = false,
  onApplyCpu,
  onChangePowerMode,
  onApplyPreset,
  onSavePreset,
  onNotify,
}: PerformancePageProps) {
  const rec = MODE_REC[activeMode];
  const [plan, setPlan] = useState<CpuTuningPlan>({
    ...activePreset.cpu,
    splWatts: Math.min(75, Math.max(45, activePreset.cpu.splWatts || rec.spl)),
    spptWatts: Math.min(75, Math.max(45, activePreset.cpu.spptWatts || rec.sppt)),
  });
  const [isDirty, setIsDirty] = useState(false);
  const [freqRail, setFreqRail] = useState<'AC' | 'DC'>('AC');
  const [freqLimitAc, setFreqLimitAc] = useState(0);
  const [freqLimitDc, setFreqLimitDc] = useState(3200);
  const [coMode, setCoMode] = useState<'bios' | 'all' | 'per'>('bios');
  const [coAll, setCoAll] = useState(0);
  const [boostEnabled, setBoostEnabled] = useState(true);
  const winPlan: 'balanced' | 'efficiency' | 'high' =
    windowsPowerMode === 'performance' ? 'high' : windowsPowerMode;
  const [advancedOpen, setAdvancedOpen] = useState(initialAdvancedOpen);
  const [perCore, setPerCore] = useState<number[]>(Array(8).fill(0));

  const patchPlan = (fn: (p: CpuTuningPlan) => CpuTuningPlan) => {
    setPlan((p) => fn(p));
    setIsDirty(true);
  };

  const activeFreq = freqRail === 'AC' ? freqLimitAc : freqLimitDc;
  const setActiveFreq = (v: number) => {
    if (freqRail === 'AC') setFreqLimitAc(v);
    else setFreqLimitDc(v);
    setIsDirty(true);
  };

  const hasTemp = telemetry.cpuTempC != null;
  const curveNote = coMode === 'bios' ? '曲线：沿用 BIOS' : coMode === 'all' ? `曲线：${coAll} 步` : '曲线：逐核设置';

  return (
    <div style={{ width: '100%', padding: '30px 18px 28px', display: 'flex', flexDirection: 'column', gap: 16 }}>
      {/* Header (min-height 104) */}
      <div style={{ minHeight: 104, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 16 }}>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
          <h1 style={{ margin: 0, fontSize: 32, fontWeight: 600, color: '#F8FBFF' }}>性能控制</h1>
          <p style={{ margin: 0, fontSize: 14, color: 'rgba(229,233,240,0.72)' }}>精确调校 CPU 性能、平衡性能、温度与功耗</p>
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
            onApplyCpu(plan);
            onSavePreset({ ...activePreset, cpu: plan });
            setIsDirty(false);
          }}
          onRestoreRecommended={() => {
            patchPlan((p) => ({ ...p, splWatts: rec.spl, spptWatts: rec.sppt, tempLimitC: rec.temp }));
            setCoAll(rec.co);
          }}
        />
      </div>

      {/* Main Content Grid (height 708, 1.53fr | 1fr, gap 16) */}
      <div style={{ display: 'grid', gridTemplateColumns: '1.53fr 1fr', gap: 16, minHeight: 708 }}>
        {/* Left: 基础调校 (58px header + 5 single-row PerformanceParameterRowV2) */}
        <div className="glass-card" style={{ padding: 18, borderRadius: 16, display: 'flex', flexDirection: 'column', justifyContent: 'space-between' }}>
          <div style={{ height: 58, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 12 }}>
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: 12 }}>
              <span style={{ fontSize: 25, fontWeight: 600, color: '#F8FBFF' }}>基础调校</span>
              <span
                className="tabular"
                style={{
                  padding: '3px 10px',
                  borderRadius: 999,
                  background: 'rgba(var(--accent-rgb), 0.18)',
                  border: '1px solid rgba(var(--accent-rgb), 0.45)',
                  color: '#F8FBFF',
                  fontSize: 11.5,
                  fontWeight: 620,
                  whiteSpace: 'nowrap',
                }}
              >
                爆发余量 +{Math.max(0, plan.spptWatts - plan.splWatts)}W
              </span>
            </div>
            <div style={{ display: 'flex', alignItems: 'center', gap: 18, fontSize: 12, color: 'rgba(229,233,240,0.72)' }}>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 7 }}>
                <span style={{ width: 9, height: 9, borderRadius: '50%', background: 'var(--accent)' }} />
                当前值
              </span>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 7 }}>
                <span style={{ width: 9, height: 9, borderRadius: '50%', background: '#FFFFFF' }} />
                推荐值
              </span>
            </div>
          </div>

          <div style={{ display: 'flex', flexDirection: 'column', flex: 1, justifyContent: 'space-evenly' }}>
            {/* Row 1: 曲线优化 */}
            <ProSlider
              variant="row-v2"
              icon={<KineticIcon name="perf-curve" size={26} active brightDefault />}
              label="曲线优化"
              description={coMode === 'bios' ? '沿用 BIOS' : coMode === 'all' ? '全核统一负偏移' : '逐核心独立偏移'}
              value={coAll}
              min={-50}
              max={0}
              step={1}
              unit="步"
              recommended={0}
              disabled={coMode === 'bios'}
              trailingWidth={168}
              formatValue={(v) => `${v} 步`}
              formatBoxValue={(v) => (coMode === 'bios' ? '—' : `${v}`)}
              onChange={(v) => {
                setCoAll(v);
                setIsDirty(true);
              }}
              help={{
                effect: '全核负偏移降低同频率下的请求电压，可能减少功耗与温度。',
                safeRange: '沿用 BIOS 不额外写入；输入范围 -50–0 步。',
                recommended: '优先沿用 BIOS 或从接近 0 步开始逐步验证稳定性。',
                risk: '负偏移过大可能导致轻载或高负载重启。',
              }}
              accessory={
                <select
                  className="xis-select"
                  style={{ width: 116, height: 32, borderRadius: 8, fontSize: 12.5, padding: '0 26px 0 8px' }}
                  value={coMode}
                  onChange={(e) => {
                    setCoMode(e.target.value as 'bios' | 'all' | 'per');
                    setIsDirty(true);
                  }}
                >
                  <option value="bios">沿用 BIOS</option>
                  <option value="all">全核统一</option>
                  <option value="per">逐核设置</option>
                </select>
              }
            />

            <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />

            {/* Row 2: 频率上限 */}
            <ProSlider
              variant="row-v2"
              icon={<KineticIcon name="perf-clock" size={26} active brightDefault />}
              label="频率上限"
              description="最高频率"
              value={activeFreq}
              min={0}
              max={5400}
              step={100}
              unit="GHz"
              recommended={3800}
              trailingWidth={168}
              formatValue={(v) => (v === 0 ? '不限' : `${(v / 1000).toFixed(1)} GHz`)}
              formatBoxValue={(v) => (v === 0 ? '—' : (v / 1000).toFixed(1))}
              onChange={setActiveFreq}
              help={{
                effect: '限制处理器最高频率，不会锁定持续频率；空闲时仍自动降频。',
                safeRange: '0 表示不限制；正数范围 1.5–5.4 GHz。',
                recommended: '均衡档沿用本机频率配置。',
                risk: '降低上限可能损失峰值性能。',
              }}
              accessory={
                <div style={{ display: 'inline-flex', gap: 4 }}>
                  <button
                    type="button"
                    className={`btn btn-sm ${freqRail === 'AC' ? 'btn-accent' : ''}`}
                    style={{ height: 32, minWidth: 44, padding: '0 8px', borderRadius: 8 }}
                    onClick={() => setFreqRail('AC')}
                  >
                    AC
                  </button>
                  <button
                    type="button"
                    className={`btn btn-sm ${freqRail === 'DC' ? 'btn-accent' : ''}`}
                    style={{ height: 32, minWidth: 44, padding: '0 8px', borderRadius: 8 }}
                    onClick={() => setFreqRail('DC')}
                  >
                    DC
                  </button>
                </div>
              }
            />

            <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />

            {/* Row 3: 温度墙 */}
            <ProSlider
              variant="row-v2"
              icon={<KineticIcon name="perf-temp" size={26} active brightDefault />}
              label="温度墙"
              description="CPU 最高温度限制"
              value={plan.tempLimitC}
              min={45}
              max={100}
              step={1}
              unit="°C"
              recommended={rec.temp}
              trailingWidth={52}
              formatValue={(v) => `${v} °C`}
              onChange={(v) => patchPlan((p) => ({ ...p, tempLimitC: v }))}
              help={{
                effect: '限制处理器最高温度；降低会更早降频并更安静。',
                safeRange: '45–100°C。',
                recommended: `${rec.temp}°C。`,
                risk: '过高会增加热量与风扇噪声。',
              }}
            />

            <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />

            {/* Row 4: 持续功耗 SPL (Linked: keeps SPL <= SPPT) */}
            <ProSlider
              variant="row-v2"
              icon={<KineticIcon name="perf-spl" size={26} active brightDefault />}
              label="持续功耗"
              description="长时间稳定运行功耗 · SPL"
              value={plan.splWatts}
              min={45}
              max={75}
              step={1}
              unit="W"
              recommended={rec.spl}
              trailingWidth={52}
              formatValue={(v) => `${v} W`}
              onChange={(v) => patchPlan((p) => ({ ...p, splWatts: v, spptWatts: Math.max(p.spptWatts, v) }))}
              help={{
                effect: '设置处理器长时间负载功耗 SPL（拖动高于 SPPT 时自动同步上推 SPPT）。',
                safeRange: '45–75 W。',
                recommended: `${rec.spl} W。`,
                risk: '提高会增加持续温度与噪声。',
              }}
            />

            <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />

            {/* Row 5: 短时功耗 SPPT (Linked: keeps SPL <= SPPT) */}
            <ProSlider
              variant="row-v2"
              icon={<KineticIcon name="perf-sppt" size={26} active brightDefault />}
              label="短时功耗"
              description="短时加速 · 自动联动 SPL ≤ SPPT"
              value={plan.spptWatts}
              min={45}
              max={75}
              step={1}
              unit="W"
              recommended={rec.sppt}
              trailingWidth={52}
              formatValue={(v) => `${v} W`}
              onChange={(v) => patchPlan((p) => ({ ...p, spptWatts: v, splWatts: Math.min(p.splWatts, v) }))}
              help={{
                effect: '设置处理器短时加速功耗 SPPT（低于 SPL 时自动联动下调 SPL）。',
                safeRange: '45–75 W。',
                recommended: `${rec.sppt} W。`,
                risk: '提高会造成温度短时上冲。',
              }}
            />
          </div>
        </div>

        {/* Right: CPU 运行边界 (48px header | 342px 4-quadrant gauge | 54px borderless trend | 4 hairline rows) */}
        <div
          className="glass-card"
          style={{
            padding: 18,
            borderRadius: 16,
            display: 'grid',
            gridTemplateRows: '48px 342px auto 1fr',
          }}
        >
          <div style={{ display: 'flex', alignItems: 'flex-start', justifyContent: 'space-between' }}>
            <span style={{ fontSize: 25, fontWeight: 600, color: '#FFFFFF' }}>CPU 运行边界</span>
            <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'flex-end', gap: 2 }}>
              <div style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 12, color: 'rgba(229,233,240,0.72)' }}>
                <span style={{ width: 9, height: 9, borderRadius: '50%', background: hasTemp ? '#34d399' : '#69727F' }} />
                {hasTemp ? '已连接' : '未连接'}
              </div>
              <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.6)' }}>
                {hasTemp ? '实时读回' : '等待读回'}
              </span>
            </div>
          </div>

          <CpuBoundaryGauge
            tempC={telemetry.cpuTempC}
            tempLimitC={plan.tempLimitC}
            powerW={telemetry.cpuPackagePowerW}
            powerLimitW={plan.spptWatts}
            freqMhz={telemetry.cpuFreqMhz}
            freqLimitMhz={activeFreq}
            curveNote={curveNote}
          />

          <div style={{ borderTop: '1px solid rgba(255,255,255,0.12)', padding: '8px 0 6px', display: 'flex', flexDirection: 'column', gap: 4 }}>
            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 11.5 }}>
              <span style={{ fontWeight: 600, color: 'rgba(229,233,240,0.72)' }}>最近 60 秒</span>
              <div style={{ display: 'inline-flex', alignItems: 'center', gap: 12, color: 'rgba(229,233,240,0.72)' }}>
                <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}><span style={{ width: 7, height: 7, borderRadius: '50%', background: '#FF244F' }} />温度 (°C)</span>
                <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}><span style={{ width: 7, height: 7, borderRadius: '50%', background: '#FF7A1A' }} />负载 (%)</span>
              </div>
            </div>
            <HoverTelemetryChart
              height={54}
              showLegend={false}
              gridLines={2}
              series={[
                { id: 'pt', label: '温度 (°C)', values: cpuTempHistory, color: '#FF244F', unit: '°C', min: 25, max: 105 },
                { id: 'pl', label: '负载 (%)', values: cpuUsageHistory, color: '#FF7A1A', unit: '%', min: 0, max: 100, dashed: true },
              ]}
            />
          </div>

          {/* 4 Hairline System Rows */}
          <div style={{ display: 'grid', gridTemplateRows: 'repeat(4, 1fr)', alignItems: 'stretch' }}>
            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 15, color: '#FFFFFF' }}>
                CPU Boost（睿频加速）
                <ParamHelpPopover
                  title="CPU Boost"
                  effect="开启后 CPU 可按散热余量自动提升至高于基准的睿频频率。"
                  safeRange="开关切换，实时生效。"
                  recommended="插电建议开启；电池静音场景可关闭以显著降温。"
                  risk="关闭会明显降低单核响应速度。"
                  align="right"
                />
              </span>
              <button
                type="button"
                className={`toggle ${boostEnabled ? 'on' : ''}`}
                aria-label="CPU Boost"
                aria-pressed={boostEnabled}
                onClick={() => setBoostEnabled((v) => !v)}
              />
            </div>

            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', borderTop: '1px solid rgba(255,255,255,0.12)' }}>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 15, color: '#FFFFFF' }}>
                Windows 电源计划
                <ParamHelpPopover
                  title="Windows 电源计划"
                  effect="切换操作系统层面的电源调度策略。"
                  safeRange="最佳能效 / 平衡 / 最佳性能"
                  recommended="日常使用推荐平衡。"
                  risk="最佳性能会抬高待机频率与功耗。"
                  align="right"
                />
              </span>
              <select
                className="xis-select"
                style={{ width: 176, height: 38, borderRadius: 8, fontSize: 13.5 }}
                value={winPlan}
                onChange={(e) => {
                  const v = e.target.value as 'balanced' | 'efficiency' | 'high';
                  onChangePowerMode?.(v === 'high' ? 'performance' : v);
                }}
              >
                <option value="efficiency">最佳能效</option>
                <option value="balanced">平衡</option>
                <option value="high">最佳性能</option>
              </select>
            </div>

            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', borderTop: '1px solid rgba(255,255,255,0.12)' }}>
              <span style={{ fontSize: 14, color: 'rgba(229,233,240,0.72)' }}>当前电源状态</span>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 14, color: '#FFFFFF', fontWeight: 560 }}>
                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="#fff" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round">
                  <path d="M13 2L4 14h7l-1 8 9-12h-7l1-8z" />
                </svg>
                {telemetry.acPowerConnected ? '交流电供电' : '电池供电'}
              </span>
            </div>

            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', borderTop: '1px solid rgba(255,255,255,0.12)' }}>
              <span style={{ fontSize: 14, color: 'rgba(229,233,240,0.72)' }}>当前控制来源</span>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 14, color: '#FFFFFF', fontWeight: 560 }}>
                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="#fff" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round">
                  <rect x="2" y="3" width="20" height="14" rx="2" />
                  <path d="M8 21h8M12 17v4" />
                </svg>
                JiaolongControlService · 硬件直连
              </span>
            </div>
          </div>
        </div>
      </div>

      {/* Bottom: 104px 高级 CPU 调校 expandable bar */}
      <div className="glass-card" style={{ padding: 0, borderRadius: 16, overflow: 'hidden' }}>
        <button
          type="button"
          onClick={() => setAdvancedOpen((v) => !v)}
          style={{
            width: '100%',
            height: 104,
            padding: '0 24px',
            border: 'none',
            background: 'transparent',
            color: '#fff',
            display: 'flex',
            alignItems: 'center',
            gap: 24,
            cursor: 'pointer',
            textAlign: 'left',
          }}
        >
          <span style={{ display: 'inline-flex', transform: advancedOpen ? 'rotate(90deg)' : 'rotate(0deg)', transition: 'transform 0.24s cubic-bezier(0.22,1,0.36,1)' }}>
            <svg width="16" height="16" viewBox="0 0 16 16" fill="none">
              <path d="M5.5 3L10.5 8L5.5 13" stroke="#fff" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round" />
            </svg>
          </span>
          <span style={{ fontSize: 21, fontWeight: 600 }}>高级 CPU 调校</span>
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 18, fontSize: 14, color: 'rgba(229,233,240,0.72)' }}>
            <span>Ryzen SMU</span>
            <span style={{ opacity: 0.32 }}>|</span>
            <span>PBO / 曲线优化</span>
            <span style={{ opacity: 0.32 }}>|</span>
            <span>逐核心调节</span>
          </div>
        </button>
      </div>

      {/* Smooth collapsible 2-column AdvancedCpuTuningWorkspaceV2 */}
      <div className={`collapsible-grid ${advancedOpen ? 'open' : ''}`}>
        <div className="collapsible-inner">
          <AdvancedCpuTuningWorkspaceV2
            cpuName={telemetry.cpuName}
            biosVersion={biosVersion}
            cpuReadback={cpuReadback}
            coMode={coMode}
            coAll={coAll}
            perCore={perCore}
            onCoModeChange={setCoMode}
            onCoAllChange={setCoAll}
            onPerCoreChange={setPerCore}
            onDirty={() => setIsDirty(true)}
            onNotify={onNotify}
          />
        </div>
      </div>
    </div>
  );
}
