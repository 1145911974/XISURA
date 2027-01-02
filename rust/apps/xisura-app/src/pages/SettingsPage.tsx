import { useEffect, useState } from 'react';
import { bridge } from '../api/bridge';
import type { AppSettings, BackgroundAssetDescriptor, TelemetrySnapshot } from '../types/contracts';

interface SettingsPageProps {
  version: string;
  backendMode: string;
  serviceConnected: boolean;
  serviceError?: string | null;
  boardProduct?: string | null;
  biosVersion?: string | null;
  telemetry: TelemetrySnapshot;
  backgrounds: BackgroundAssetDescriptor[];
  selectedSceneId: string;
  quickMenuCount: number;
  osdEnabled: boolean;
  appSettings: AppSettings;
  supportedRefreshRates: number[];
  windowsPowerMode: 'efficiency' | 'balanced' | 'performance';
  onSelectBackground: (sceneId: string) => void;
  onOpenQuickEditor: () => void;
  onToggleOsd: () => void;
  onUpdateAppSettings: (next: AppSettings) => void;
  onChangeRefreshRate: (hz: number) => void;
  onChangePowerMode: (mode: 'efficiency' | 'balanced' | 'performance') => void;
  onReconnect: () => void;
  onNotify: (title: string, detail?: string, tone?: 'info' | 'ok' | 'error') => void;
}

function pickRefreshChoices(supported: number[]): number[] {
  const unique = Array.from(new Set(supported.filter((n) => n >= 30 && n <= 1000))).sort((a, b) => a - b);
  if (unique.length === 0) return [60, 165, 240];
  if (unique.length <= 3) return unique;
  return [unique[0], unique[Math.floor((unique.length - 1) / 2)], unique[unique.length - 1]];
}

/**
 * 1:1 4-band PrototypePageWorkspace.xaml Settings (100% New Wave Logo ONLY, zero classic logo option!):
 * - Fully wired to live JiaolongControlService + native Win32 Registry/Display/Power/Battery APIs.
 */
export function SettingsPage({
  version,
  backendMode,
  serviceConnected,
  serviceError,
  boardProduct,
  biosVersion,
  telemetry,
  backgrounds,
  selectedSceneId,
  quickMenuCount,
  osdEnabled,
  appSettings,
  supportedRefreshRates,
  windowsPowerMode,
  onSelectBackground,
  onOpenQuickEditor,
  onToggleOsd,
  onUpdateAppSettings,
  onChangeRefreshRate,
  onChangePowerMode,
  onReconnect,
  onNotify,
}: SettingsPageProps) {
  const [deviceOpen, setDeviceOpen] = useState(false);
  const [bgOpen, setBgOpen] = useState(false);
  const [uptimeSec, setUptimeSec] = useState(0);

  useEffect(() => {
    const start = Date.now();
    const t = window.setInterval(() => {
      setUptimeSec(Math.floor((Date.now() - start) / 1000));
    }, 1000);
    return () => window.clearInterval(t);
  }, []);

  const formatUptime = (s: number) => {
    const h = Math.floor(s / 3600).toString().padStart(2, '0');
    const m = Math.floor((s % 3600) / 60).toString().padStart(2, '0');
    const sec = (s % 60).toString().padStart(2, '0');
    return `${h}:${m}:${sec}`;
  };

  const healthPct = telemetry.batteryHealthPercent;
  const refreshChoices = pickRefreshChoices(supportedRefreshRates);
  const currentHz = telemetry.refreshRateHz ?? refreshChoices[refreshChoices.length - 1];

  const handleExportDiag = async () => {
    try {
      const json = await bridge.exportDiagnosticsJson();
      const blob = new Blob([json], { type: 'application/json' });
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `xisura-rust-diagnostics-${Date.now()}.json`;
      a.click();
      URL.revokeObjectURL(url);
      onNotify('诊断包已导出', '已保存本机实时状态快照 JSON', 'ok');
    } catch {
      onNotify('导出失败', '当前环境不支持本地下载', 'error');
    }
  };

  return (
    <div style={{ width: '100%', padding: '30px 18px 28px', display: 'flex', flexDirection: 'column', gap: 14 }}>
      {/* Header (126px) */}
      <div style={{ height: 126, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 14 }}>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
          <h1 style={{ margin: 0, fontSize: 31, fontWeight: 600, color: '#F8FBFF' }}>设置</h1>
          <p style={{ margin: 0, fontSize: 15, color: 'rgba(229,233,240,0.72)' }}>调整日常使用偏好，管理快捷菜单与本机运行状态</p>
        </div>

        <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
          <span style={{ padding: '7px 12px', borderRadius: 14, background: 'rgba(255,255,255,0.07)', border: '1px solid rgba(255,255,255,0.12)', fontSize: 11.5, color: 'rgba(229,233,240,0.72)' }}>
            Ctrl+1~7 切页 · F5 刷新
          </span>
          <span style={{ padding: '8px 14px', borderRadius: 14, background: 'rgba(18,22,32,0.76)', border: '1px solid var(--accent)', fontSize: 12, fontWeight: 600, color: 'var(--accent)' }}>
            本机与应用
          </span>
        </div>
      </div>

      {/* Band 1: Full-Width Hero Runtime & Health Ribbon */}
      <div className="glass-card" style={{ padding: '16px 20px', borderRadius: 16, display: 'flex', flexDirection: 'column', gap: 14 }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 14 }}>
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10 }}>
            <span style={{ fontSize: 18, fontWeight: 600 }}>运行总览</span>
            <span style={{ padding: '3px 9px', borderRadius: 9, border: '1px solid var(--accent)', color: 'var(--accent)', fontSize: 12, fontWeight: 600 }}>
              v{version}
            </span>
            <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.68)' }}>· {backendMode}</span>
          </div>

          <div
            title={serviceError ?? (serviceConnected ? '核心服务已连接' : '正在重新连接核心服务…')}
            style={{
              display: 'inline-flex',
              alignItems: 'center',
              gap: 7,
              padding: '5px 10px',
              borderRadius: 10,
              background: serviceConnected ? 'rgba(46,232,154,0.12)' : 'rgba(245,158,11,0.14)',
              border: `1px solid ${serviceConnected ? 'rgba(46,232,154,0.42)' : 'rgba(245,158,11,0.42)'}`,
              fontSize: 12,
              fontWeight: 600,
              color: serviceConnected ? '#A7F3D0' : '#FDE68A',
            }}
          >
            <span style={{ width: 7, height: 7, borderRadius: '50%', background: serviceConnected ? '#2EE89A' : '#F59E0B' }} />
            {serviceConnected ? '核心服务已连接' : '正在重连核心服务…'}
          </div>
        </div>

        <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />

        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1px 1fr 1px 1fr 1px 1.35fr 1px 1.15fr', columnGap: 14, alignItems: 'center', padding: '2px 4px' }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.68)' }}>运行时长</span>
            <strong className="tabular" style={{ fontSize: 15 }}>已运行 {formatUptime(uptimeSec)}</strong>
          </div>
          <div style={{ height: 36, background: 'rgba(255,255,255,0.12)' }} />
          <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.68)' }}>最近配置</span>
            <strong style={{ fontSize: 15 }}>{serviceConnected ? '已同步' : '本地缓存'}</strong>
          </div>
          <div style={{ height: 36, background: 'rgba(255,255,255,0.12)' }} />
          <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.68)' }}>服务状态</span>
            <strong className="tabular" style={{ fontSize: 15 }}>{serviceConnected ? '正常' : '未连接'}</strong>
          </div>
          <div style={{ height: 36, background: 'rgba(255,255,255,0.12)' }} />
          <div
            style={{ display: 'flex', flexDirection: 'column', gap: 5 }}
            title={
              telemetry.batteryDesignMwh && telemetry.batteryFullMwh
                ? `设计容量 ${telemetry.batteryDesignMwh} mWh · 当前满充 ${telemetry.batteryFullMwh} mWh`
                : '当前未读取到电池设计容量'
            }
          >
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.68)' }}>电池健康</span>
            <strong className="tabular" style={{ fontSize: 15 }}>{healthPct != null ? `${healthPct.toFixed(1)}%` : '--'}</strong>
            <div style={{ height: 4, borderRadius: 2, background: 'rgba(255,255,255,0.14)', overflow: 'hidden' }}>
              <div style={{ width: `${healthPct ?? 0}%`, height: '100%', background: '#F59E0B' }} />
            </div>
          </div>
          <div style={{ height: 36, background: 'rgba(255,255,255,0.12)' }} />
          <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
            <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.68)' }}>电量与供电</span>
            <strong className="tabular" style={{ fontSize: 15 }}>
              {telemetry.batteryPercent != null ? `${telemetry.batteryPercent}%` : '--'} · {telemetry.acPowerConnected ? 'AC' : '电池'}
            </strong>
          </div>
        </div>
      </div>

      {/* Band 2: Asymmetric Bento Core (1.45fr 应用行为 | 1fr 外观与快捷菜单) */}
      <div style={{ display: 'grid', gridTemplateColumns: '1.45fr 1fr', gap: 14, alignItems: 'stretch' }}>
        <div className="glass-card" style={{ padding: '16px 20px', borderRadius: 16, display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 14 }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
            <span style={{ fontSize: 17, fontWeight: 600 }}>应用行为</span>
            <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', columnGap: 20, rowGap: 14 }}>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ fontSize: 14 }}>开机自启动</span>
                <button
                  type="button"
                  className={`toggle ${appSettings.startup ? 'on' : ''}`}
                  onClick={() => onUpdateAppSettings({ ...appSettings, startup: !appSettings.startup })}
                />
              </div>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ fontSize: 14 }}>记住窗口大小</span>
                <button
                  type="button"
                  className={`toggle ${appSettings.rememberSize ? 'on' : ''}`}
                  onClick={() => onUpdateAppSettings({ ...appSettings, rememberSize: !appSettings.rememberSize })}
                />
              </div>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ fontSize: 14 }}>退出后保留配置修改</span>
                <button
                  type="button"
                  className={`toggle ${appSettings.keepOnExit ? 'on' : ''}`}
                  onClick={() => onUpdateAppSettings({ ...appSettings, keepOnExit: !appSettings.keepOnExit })}
                />
              </div>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <span style={{ fontSize: 14 }}>桌面屏幕浮窗提示（OSD）</span>
                <button type="button" className={`toggle ${osdEnabled ? 'on' : ''}`} onClick={onToggleOsd} />
              </div>
            </div>
          </div>

          <div style={{ borderRadius: 10, background: 'rgba(255,255,255,0.05)', border: '1px solid rgba(255,255,255,0.13)', padding: '10px 14px', display: 'flex', gap: 12, alignItems: 'stretch' }}>
            <div style={{ width: 3, borderRadius: 1.5, background: 'var(--accent)', flexShrink: 0 }} />
            <div style={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
              <span style={{ fontSize: 12, fontWeight: 600, color: '#fff' }}>托盘驻留规则 · 快捷菜单中的「OSD 提示」用于开关电脑热键 OSD 服务</span>
              <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.68)' }}>关闭窗口后隐藏至托盘继续运行并释放 WebView2 离屏内存；完全退出时按上方开关保留或恢复配置。</span>
            </div>
          </div>
        </div>

        <div className="glass-card" style={{ padding: '16px 20px', borderRadius: 16, display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 12 }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
            <span style={{ fontSize: 17, fontWeight: 600 }}>外观与快捷菜单</span>
            <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />

            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 12 }}>
              <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                <span style={{ fontSize: 13.5, fontWeight: 500 }}>Logo 样式</span>
                <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.65)' }}>全局统一新版波纹标志</span>
              </div>
              <div style={{ display: 'inline-flex', alignItems: 'center', gap: 7, padding: '6px 12px', borderRadius: 10, border: '1px solid rgba(var(--accent-rgb), 0.5)', background: 'rgba(var(--accent-rgb), 0.14)' }}>
                <img src="./Brand/JiaolongWaveApp.svg" alt="探索波纹版" width={18} height={18} />
                <span style={{ fontSize: 12.5, fontWeight: 600 }}>探索波纹版</span>
              </div>
            </div>

            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 12 }}>
              <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                <span style={{ fontSize: 13.5, fontWeight: 500 }}>快捷控制台主题</span>
                <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.65)' }}>托盘弹出面板明暗风格</span>
              </div>
              <select
                className="xis-select"
                style={{ width: 154, height: 36, borderRadius: 10, fontSize: 13 }}
                value={appSettings.trayTheme}
                onChange={(e) => onUpdateAppSettings({ ...appSettings, trayTheme: e.target.value as 'dark' | 'light' })}
              >
                <option value="dark">深色主题</option>
                <option value="light">浅色主题</option>
              </select>
            </div>
          </div>

          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
            <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />
            <span style={{ fontSize: 12, color: 'rgba(229,233,240,0.68)' }}>主菜单已启用 {quickMenuCount} / 9 项快捷开关</span>
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10 }}>
              <button
                type="button"
                className="btn"
                style={{ height: 36, borderRadius: 10, borderColor: 'var(--accent)', color: 'var(--accent)' }}
                onClick={onOpenQuickEditor}
              >
                主菜单九宫格
              </button>
              <button
                type="button"
                className="btn"
                style={{ height: 36, borderRadius: 10, borderColor: 'rgba(255,255,255,0.2)' }}
                onClick={() => void handleExportDiag()}
              >
                导出诊断包 JSON
              </button>
            </div>
          </div>
        </div>
      </div>

      {/* Band 3: Content-Fitted Precision Control Strip */}
      <div className="glass-card" style={{ padding: '16px 20px', borderRadius: 16, display: 'flex', flexDirection: 'column', gap: 12 }}>
        <span style={{ fontSize: 17, fontWeight: 600 }}>显示与电源联动</span>
        <div style={{ height: 1, background: 'rgba(255,255,255,0.12)' }} />
        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1px 1fr 1px 1fr', columnGap: 18, alignItems: 'center' }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 12 }}>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              <span style={{ fontSize: 13.5, fontWeight: 500 }}>屏幕刷新率</span>
              <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.65)' }}>定宽切换输出频率</span>
            </div>
            <div style={{ width: 176, display: 'grid', gridTemplateColumns: `repeat(${refreshChoices.length}, 1fr)`, gap: 3, padding: 3, borderRadius: 999, background: 'rgba(148,163,184,0.16)', flexShrink: 0 }}>
              {refreshChoices.map((hz) => {
                const active = Math.abs(currentHz - hz) <= 1;
                return (
                  <button
                    key={hz}
                    type="button"
                    onClick={() => onChangeRefreshRate(hz)}
                    style={{
                      height: 28,
                      borderRadius: 999,
                      border: 'none',
                      background: active ? 'var(--accent)' : 'transparent',
                      color: active ? '#FFFFFF' : 'rgba(229,233,240,0.72)',
                      fontSize: 11.5,
                      fontWeight: active ? 640 : 520,
                      cursor: 'default',
                      transition: 'background 160ms ease, color 160ms ease',
                    }}
                  >
                    {hz === refreshChoices[refreshChoices.length - 1] ? `${hz}Hz` : `${hz}`}
                  </button>
                );
              })}
            </div>
          </div>

          <div style={{ height: 38, background: 'rgba(255,255,255,0.12)' }} />

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 12 }}>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              <span style={{ fontSize: 13.5, fontWeight: 500 }}>Windows 电源模式</span>
              <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.65)' }}>定宽系统能效策略</span>
            </div>
            <div style={{ width: 176, display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 3, padding: 3, borderRadius: 999, background: 'rgba(148,163,184,0.16)', flexShrink: 0 }}>
              {([['efficiency', '能效'], ['balanced', '平衡'], ['performance', '性能']] as const).map(([id, lbl]) => (
                <button
                  key={id}
                  type="button"
                  onClick={() => onChangePowerMode(id)}
                  style={{
                    height: 28,
                    borderRadius: 999,
                    border: 'none',
                    background: windowsPowerMode === id ? 'var(--accent)' : 'transparent',
                    color: windowsPowerMode === id ? '#FFFFFF' : 'rgba(229,233,240,0.72)',
                    fontSize: 11.5,
                    fontWeight: windowsPowerMode === id ? 640 : 520,
                    cursor: 'default',
                    transition: 'background 160ms ease, color 160ms ease',
                  }}
                >
                  {lbl}
                </button>
              ))}
            </div>
          </div>

          <div style={{ height: 38, background: 'rgba(255,255,255,0.12)' }} />

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 12 }}>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              <span style={{ fontSize: 13.5, fontWeight: 500 }}>电源切换自动调刷</span>
              <span style={{ fontSize: 11, color: 'rgba(229,233,240,0.65)' }}>插电高刷 · 电池节能</span>
            </div>
            <button
              type="button"
              className={`toggle ${appSettings.autoRefreshOnPower ? 'on' : ''}`}
              onClick={() => onUpdateAppSettings({ ...appSettings, autoRefreshOnPower: !appSettings.autoRefreshOnPower })}
            />
          </div>
        </div>
      </div>

      {/* Band 4: Asymmetric Expandable Footer */}
      <div style={{ display: 'grid', gridTemplateColumns: '1.35fr 1fr', gap: 14, alignItems: 'start' }}>
        <div className="glass-card" style={{ padding: 0, borderRadius: 16, overflow: 'hidden' }}>
          <button
            type="button"
            onClick={() => setDeviceOpen((v) => !v)}
            style={{ width: '100%', padding: '14px 20px', border: 'none', background: 'transparent', color: '#fff', display: 'flex', alignItems: 'center', justifyContent: 'space-between', cursor: 'pointer' }}
          >
            <span style={{ fontSize: 17, fontWeight: 600 }}>设备与服务</span>
            <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 12, color: 'rgba(229,233,240,0.68)' }}>
              {deviceOpen ? '收起' : `${serviceConnected ? '核心服务直连' : '等待连接'} · 点击展开`}
              <span style={{ display: 'inline-flex', transform: deviceOpen ? 'rotate(180deg)' : 'rotate(0deg)', transition: 'transform 0.24s cubic-bezier(0.22,1,0.36,1)' }}>▼</span>
            </span>
          </button>

          <div className={`collapsible-grid ${deviceOpen ? 'open' : ''}`}>
            <div className="collapsible-inner">
              <div style={{ padding: '14px 20px 18px', borderTop: '1px solid rgba(255,255,255,0.1)', display: 'flex', flexDirection: 'column', gap: 14, fontSize: 13 }}>
                <span style={{ fontSize: 14.5, fontWeight: 600 }}>设备与固件</span>
                <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 12 }}>
                  <div><div className="card-hint">主板 / 型号</div><strong>{boardProduct ? `${telemetry.deviceModel || 'MECHREVO 蛟龙 16 Pro'} · ${boardProduct}` : telemetry.deviceModel || 'MECHREVO 蛟龙 16 Pro'}</strong></div>
                  <div><div className="card-hint">BIOS 版本</div><strong>{biosVersion || (serviceConnected ? '已连接（未上报）' : '待连接')}</strong></div>
                  <div><div className="card-hint">处理器</div><strong>{telemetry.cpuName || '未知'}</strong></div>
                  <div><div className="card-hint">独立显卡</div><strong>{telemetry.gpuName || '未知'}</strong></div>
                </div>
                <div style={{ height: 1, background: 'rgba(255,255,255,0.1)' }} />
                <span style={{ fontSize: 14.5, fontWeight: 600 }}>服务与依赖</span>
                <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 12 }}>
                  <div><div className="card-hint">核心服务</div><strong>JiaolongControlService · {serviceConnected ? '在线' : '离线'}</strong></div>
                  <div><div className="card-hint">恢复策略</div><strong>WAL 原子日志与断电回滚</strong></div>
                </div>
                {serviceError && (
                  <div style={{ fontSize: 11.5, color: '#FDE68A', padding: '8px 10px', borderRadius: 8, background: 'rgba(245,158,11,0.10)', border: '1px solid rgba(245,158,11,0.28)' }}>
                    最近连接信息：{serviceError}
                  </div>
                )}
                <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8, paddingTop: 2 }}>
                  <button
                    type="button"
                    className="btn btn-sm"
                    onClick={onReconnect}
                  >
                    一键重连与自检
                  </button>
                  <button type="button" className="btn btn-sm" onClick={() => void handleExportDiag()}>
                    导出诊断包
                  </button>
                  <button
                    type="button"
                    className="btn btn-sm"
                    onClick={() => onNotify('数据目录说明', '配置保存于 %LOCALAPPDATA%\\XisuraRustDev\\app_settings.json', 'info')}
                  >
                    查看配置说明
                  </button>
                </div>
              </div>
            </div>
          </div>
        </div>

        <div className="glass-card" style={{ padding: 0, borderRadius: 16, overflow: 'hidden' }}>
          <button
            type="button"
            onClick={() => setBgOpen((v) => !v)}
            style={{ width: '100%', padding: '14px 20px', border: 'none', background: 'transparent', color: '#fff', display: 'flex', alignItems: 'center', justifyContent: 'space-between', cursor: 'pointer' }}
          >
            <span style={{ fontSize: 17, fontWeight: 600 }}>静态背景场景</span>
            <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: 12, color: 'rgba(229,233,240,0.68)' }}>
              {bgOpen ? '收起' : `${backgrounds.length} 套原图 · 展开`}
              <span style={{ display: 'inline-flex', transform: bgOpen ? 'rotate(180deg)' : 'rotate(0deg)', transition: 'transform 0.24s cubic-bezier(0.22,1,0.36,1)' }}>▼</span>
            </span>
          </button>

          <div className={`collapsible-grid ${bgOpen ? 'open' : ''}`}>
            <div className="collapsible-inner">
              <div style={{ padding: '14px 20px 18px', borderTop: '1px solid rgba(255,255,255,0.1)', display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 8 }}>
                {backgrounds.map((bg) => {
                  const active = bg.sceneId === selectedSceneId;
                  return (
                    <button
                      key={bg.sceneId}
                      type="button"
                      onClick={() => onSelectBackground(bg.sceneId)}
                      style={{
                        position: 'relative',
                        aspectRatio: '16 / 10',
                        borderRadius: 8,
                        overflow: 'hidden',
                        border: active ? '2px solid var(--accent)' : '1px solid rgba(255,255,255,0.14)',
                        padding: 0,
                        cursor: 'pointer',
                        background: '#05070c',
                        transition: 'border-color 0.18s ease, transform 0.18s ease',
                      }}
                    >
                      <img src={bg.assetPath} alt={bg.displayName} style={{ width: '100%', height: '100%', objectFit: 'cover', display: 'block' }} />
                      <span style={{ position: 'absolute', left: 0, right: 0, bottom: 0, padding: '3px 6px', fontSize: 10, color: '#fff', background: 'linear-gradient(transparent, rgba(0,0,0,0.78))', textAlign: 'left' }}>
                        {bg.displayName}
                      </span>
                    </button>
                  );
                })}
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
