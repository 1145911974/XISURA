import { useState } from 'react';
import { bridge } from '../api/bridge';
import { type BackgroundAssetDescriptor, type TelemetrySnapshot } from '../types/contracts';

interface SettingsPageProps {
  version: string;
  backendMode: string;
  telemetry: TelemetrySnapshot;
  backgrounds: BackgroundAssetDescriptor[];
  selectedSceneId: string;
  quickMenuCount: number;
  onSelectBackground: (sceneId: string) => void;
  onOpenQuickEditor: () => void;
  onNotify: (title: string, detail?: string, tone?: 'info' | 'ok' | 'error') => void;
}

export function SettingsPage({
  version,
  backendMode,
  telemetry,
  backgrounds,
  selectedSceneId,
  quickMenuCount,
  onSelectBackground,
  onOpenQuickEditor,
  onNotify,
}: SettingsPageProps) {
  const [closeMode, setCloseMode] = useState<'destroy' | 'hide' | 'exit'>('destroy');
  const [startup, setStartup] = useState(false);
  const [rememberSize, setRememberSize] = useState(true);
  const [keepOnExit, setKeepOnExit] = useState(true);
  const [osdEnabled, setOsdEnabled] = useState(true);
  const [refreshHz, setRefreshHz] = useState<240 | 60>(telemetry.refreshRateHz === 60 ? 60 : 240);
  const [powerPlan, setPowerPlan] = useState('Balanced');
  const [autoRefresh, setAutoRefresh] = useState(true);
  const [deviceOpen, setDeviceOpen] = useState(true);
  const [diagPreview, setDiagPreview] = useState<string | null>(null);

  const healthPct = telemetry.batteryHealthPercent;

  const handleCloseMode = (next: 'destroy' | 'hide' | 'exit') => {
    setCloseMode(next);
    void bridge.setCloseBehavior(next);
    onNotify(
      '托盘驻留策略已更新',
      next === 'destroy' ? '关闭窗口销毁 WebView2 驻留托盘' : next === 'hide' ? '关闭窗口隐藏至托盘' : '关闭窗口直接退出',
      'ok',
    );
  };

  const handleExportDiag = async () => {
    const json = await bridge.exportDiagnosticsJson();
    setDiagPreview(json);
    try {
      await navigator.clipboard.writeText(json);
      onNotify('诊断包已复制', '可直接粘贴排查或保存为 JSON 文件', 'ok');
    } catch {
      onNotify('诊断包已生成', '已在下方展示快照内容', 'info');
    }
  };

  return (
    <div className="page-stack">
      {/* Header matching PrototypePageWorkspace.xaml SettingsPage */}
      <div className="page-header">
        <div>
          <h1 className="page-title" style={{ fontSize: 26 }}>设置</h1>
          <p className="page-subtitle">调整日常使用偏好，管理快捷菜单与本机运行状态</p>
        </div>
        <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
          <span className="badge">Ctrl+1~7 切页</span>
          <span className="badge accent">本机与应用</span>
        </div>
      </div>

      {/* Band 1: Full-Width Hero Runtime & Health Ribbon */}
      <div className="glass-card" style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: 10 }}>
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 10 }}>
            <strong style={{ fontSize: 16 }}>运行总览</strong>
            <span className="badge accent">v{version}</span>
            <span className="card-hint">{backendMode}</span>
          </div>
          <span className="badge ok">● 已连接</span>
        </div>

        <div style={{ height: 1, background: 'rgba(255,255,255,0.08)' }} />

        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1px 1fr 1px 1fr 1px 1.35fr 1px 1.15fr', gap: 12, alignItems: 'center' }}>
          <div>
            <div className="card-hint">运行时长</div>
            <div style={{ fontSize: 14, fontWeight: 620, marginTop: 3 }}>隔离运行中</div>
          </div>
          <div style={{ height: 32, background: 'rgba(255,255,255,0.1)' }} />
          <div>
            <div className="card-hint">最近配置</div>
            <div style={{ fontSize: 14, fontWeight: 620, marginTop: 3 }}>已同步</div>
          </div>
          <div style={{ height: 32, background: 'rgba(255,255,255,0.1)' }} />
          <div>
            <div className="card-hint">待处理</div>
            <div style={{ fontSize: 14, fontWeight: 620, marginTop: 3 }}>0 项</div>
          </div>
          <div style={{ height: 32, background: 'rgba(255,255,255,0.1)' }} />
          <div>
            <div className="card-hint">电池健康</div>
            <div className="tabular" style={{ fontSize: 14, fontWeight: 620, margin: '2px 0 4px' }}>
              {healthPct != null ? `${healthPct.toFixed(1)}%` : '只读待接入'}
            </div>
            <div className="storage-bar-track" style={{ height: 4 }}>
              <div className="storage-bar-fill" style={{ width: `${healthPct ?? 0}%`, background: '#f59e0b' }} />
            </div>
          </div>
          <div style={{ height: 32, background: 'rgba(255,255,255,0.1)' }} />
          <div>
            <div className="card-hint">电量与供电</div>
            <div className="tabular" style={{ fontSize: 14, fontWeight: 620, marginTop: 3 }}>
              {telemetry.batteryPercent != null ? `${telemetry.batteryPercent}%` : '--'} · {telemetry.acPowerConnected ? 'AC' : '电池'}
            </div>
          </div>
        </div>
      </div>

      {/* Band 2: Asymmetric Bento Core (1.45fr 应用行为 | 1fr 外观与快捷菜单) */}
      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1.45fr) minmax(280px, 1fr)', gap: 14, alignItems: 'stretch' }}>
        <div className="glass-card" style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 12 }}>
          <div>
            <h2 className="card-title" style={{ fontSize: 15.5, marginBottom: 10 }}>应用行为</h2>
            <div style={{ height: 1, background: 'rgba(255,255,255,0.08)', marginBottom: 12 }} />
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 14 }}>
              <div className="setting-row" style={{ borderBottom: 'none', padding: 0 }}>
                <span className="setting-row-title">开机自启动</span>
                <button type="button" className={`toggle ${startup ? 'on' : ''}`} onClick={() => setStartup((v) => !v)} />
              </div>
              <div className="setting-row" style={{ borderBottom: 'none', padding: 0 }}>
                <span className="setting-row-title">记住窗口大小</span>
                <button type="button" className={`toggle ${rememberSize ? 'on' : ''}`} onClick={() => setRememberSize((v) => !v)} />
              </div>
              <div className="setting-row" style={{ borderBottom: 'none', padding: 0 }}>
                <span className="setting-row-title">退出后保留配置修改</span>
                <button type="button" className={`toggle ${keepOnExit ? 'on' : ''}`} onClick={() => setKeepOnExit((v) => !v)} />
              </div>
              <div className="setting-row" style={{ borderBottom: 'none', padding: 0 }}>
                <span className="setting-row-title">系统热键 OSD 提示</span>
                <button type="button" className={`toggle ${osdEnabled ? 'on' : ''}`} onClick={() => setOsdEnabled((v) => !v)} />
              </div>
            </div>
          </div>

          {/* Left-accent-bar tray residence strip (uniform fill, no patchy tint) */}
          <div style={{ borderRadius: 11, background: 'rgba(255,255,255,0.045)', border: '1px solid rgba(255,255,255,0.1)', padding: '10px 12px', display: 'flex', gap: 12, alignItems: 'center' }}>
            <div style={{ width: 3, alignSelf: 'stretch', borderRadius: 2, background: 'var(--accent)', flexShrink: 0 }} />
            <div style={{ flex: 1, display: 'flex', flexDirection: 'column', gap: 8 }}>
              <div style={{ fontSize: 12, fontWeight: 600 }}>托盘驻留规则 · 关闭窗口时默认释放 WebView2 内存</div>
              <div className="seg-group" style={{ width: '100%', display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)' }}>
                <button type="button" className={`seg-btn ${closeMode === 'destroy' ? 'active' : ''}`} onClick={() => handleCloseMode('destroy')}>
                  销毁驻留 (~40M)
                </button>
                <button type="button" className={`seg-btn ${closeMode === 'hide' ? 'active' : ''}`} onClick={() => handleCloseMode('hide')}>
                  隐藏瞬开
                </button>
                <button type="button" className={`seg-btn ${closeMode === 'exit' ? 'active' : ''}`} onClick={() => handleCloseMode('exit')}>
                  直接退出
                </button>
              </div>
            </div>
          </div>
        </div>

        <div className="glass-card" style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 12 }}>
          <div>
            <h2 className="card-title" style={{ fontSize: 15.5, marginBottom: 10 }}>外观与快捷菜单</h2>
            <div style={{ height: 1, background: 'rgba(255,255,255,0.08)', marginBottom: 10 }} />

            {/* Fixed New Wave Logo Identity (No Classic Logo Toggle per User Decision) */}
            <div className="setting-row" style={{ padding: '6px 0' }}>
              <div className="setting-row-copy">
                <span className="setting-row-title">品牌标志</span>
                <span className="setting-row-desc">全局统一新版波纹标志</span>
              </div>
              <div style={{ display: 'inline-flex', alignItems: 'center', gap: 7, padding: '4px 10px', borderRadius: 9, background: 'rgba(var(--accent-rgb), 0.14)', border: '1px solid rgba(var(--accent-rgb), 0.42)' }}>
                <img src="./Brand/JiaolongWaveApp.svg" alt="新版波纹标志" width={18} height={18} style={{ display: 'block' }} />
                <span style={{ fontSize: 12, fontWeight: 600 }}>探索波纹版</span>
              </div>
            </div>

            <div className="setting-row" style={{ padding: '8px 0' }}>
              <div className="setting-row-copy">
                <span className="setting-row-title">快捷菜单九宫格</span>
                <span className="setting-row-desc">当前已启用 {quickMenuCount} / 9 项快捷开关</span>
              </div>
              <button type="button" className="btn btn-accent btn-sm" onClick={onOpenQuickEditor}>
                编辑九宫格
              </button>
            </div>
          </div>

          <button type="button" className="btn" style={{ width: '100%' }} onClick={() => void handleExportDiag()}>
            导出诊断包 JSON
          </button>
        </div>
      </div>

      {/* Band 3: Content-Fitted Display & Power Linkage Strip */}
      <div className="glass-card" style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
        <h2 className="card-title" style={{ fontSize: 15.5 }}>显示与电源联动</h2>
        <div style={{ height: 1, background: 'rgba(255,255,255,0.08)' }} />
        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1px 1fr 1px 1fr', gap: 16, alignItems: 'center' }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
            <div className="setting-row-copy">
              <span className="setting-row-title">屏幕刷新率</span>
              <span className="setting-row-desc">主屏当前输出频率</span>
            </div>
            <div className="seg-group">
              <button type="button" className={`seg-btn ${refreshHz === 240 ? 'active' : ''}`} onClick={() => setRefreshHz(240)}>240 Hz</button>
              <button type="button" className={`seg-btn ${refreshHz === 60 ? 'active' : ''}`} onClick={() => setRefreshHz(60)}>60 Hz</button>
            </div>
          </div>

          <div style={{ height: 34, background: 'rgba(255,255,255,0.1)' }} />

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
            <div className="setting-row-copy">
              <span className="setting-row-title">Windows 电源模式</span>
              <span className="setting-row-desc">系统能效覆盖策略</span>
            </div>
            <select className="xis-select" value={powerPlan} onChange={(e) => setPowerPlan(e.target.value)} style={{ minWidth: 112 }}>
              <option value="BestPowerEfficiency">最佳能效</option>
              <option value="Balanced">平衡</option>
              <option value="BestPerformance">最佳性能</option>
            </select>
          </div>

          <div style={{ height: 34, background: 'rgba(255,255,255,0.1)' }} />

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
            <div className="setting-row-copy">
              <span className="setting-row-title">电源切换自动调刷</span>
              <span className="setting-row-desc">插电高刷 · 电池节能</span>
            </div>
            <button type="button" className={`toggle ${autoRefresh ? 'on' : ''}`} onClick={() => setAutoRefresh((v) => !v)} />
          </div>
        </div>
      </div>

      {/* Band 4: Asymmetric Footer (compact rows, all 9 plates cleanly framed!) */}
      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 0.95fr) minmax(0, 1.55fr)', gap: 14, alignItems: 'start' }}>
        <div className="glass-card" style={{ padding: 0, overflow: 'hidden', display: 'flex', flexDirection: 'column' }}>
          <button
            type="button"
            onClick={() => setDeviceOpen((v) => !v)}
            style={{ width: '100%', padding: '12px 18px', background: 'transparent', border: 'none', color: '#fff', display: 'flex', justifyContent: 'space-between', alignItems: 'center', cursor: 'pointer' }}
          >
            <strong style={{ fontSize: 14.5 }}>设备与服务详情</strong>
            <span className="card-hint">{deviceOpen ? '收起 ▲' : '展开 ▼'}</span>
          </button>
          {deviceOpen && (
            <div style={{ padding: '0 18px 10px', borderTop: '1px solid rgba(255,255,255,0.07)' }}>
              <div className="setting-row" style={{ padding: '8px 0' }}><span className="setting-row-title">设备型号</span><span className="badge">{telemetry.deviceModel || 'MECHREVO 蛟龙 16 Pro'}</span></div>
              <div className="setting-row" style={{ padding: '8px 0' }}><span className="setting-row-title">处理器</span><span className="card-hint">{telemetry.cpuName || 'AMD Ryzen 7 7745HX'}</span></div>
              <div className="setting-row" style={{ padding: '8px 0' }}><span className="setting-row-title">独立显卡</span><span className="card-hint">{telemetry.gpuName || 'NVIDIA GeForce RTX 4070'}</span></div>
              <div className="setting-row" style={{ padding: '8px 0' }}><span className="setting-row-title">背景引擎隔离</span><span className="badge ok">BackgroundLayer.tsx</span></div>
            </div>
          )}
        </div>

        <div className="glass-card" style={{ display: 'flex', flexDirection: 'column', gap: 10, padding: '14px 16px' }}>
          <div className="card-head" style={{ marginBottom: 0 }}>
            <h2 className="card-title" style={{ fontSize: 14.5 }}>静态背景场景（9 套原图）</h2>
            <span className="card-hint">可单文件无缝替换</span>
          </div>
          <div className="plate-grid" style={{ gridTemplateColumns: 'repeat(5, minmax(0, 1fr))', gap: 8 }}>
            {backgrounds.map((bg) => (
              <button
                key={bg.sceneId}
                type="button"
                className={`plate-thumb ${selectedSceneId === bg.sceneId ? 'active' : ''}`}
                style={{ aspectRatio: '16 / 9' }}
                onClick={() => onSelectBackground(bg.sceneId)}
              >
                <img src={`./${bg.assetPath}`} alt={bg.displayName} />
                <span className="plate-thumb-label">{bg.displayName}</span>
              </button>
            ))}
          </div>
        </div>
      </div>

      {diagPreview && (
        <div className="glass-card">
          <div className="card-head" style={{ marginBottom: 8 }}>
            <h2 className="card-title" style={{ fontSize: 14 }}>诊断快照 JSON</h2>
            <button type="button" className="btn btn-sm" onClick={() => setDiagPreview(null)}>收起</button>
          </div>
          <pre className="well" style={{ margin: 0, padding: 12, fontSize: 11, fontFamily: 'var(--font-mono)', maxHeight: 180, overflow: 'auto', color: '#cbd5e1' }}>
            {diagPreview}
          </pre>
        </div>
      )}
    </div>
  );
}
