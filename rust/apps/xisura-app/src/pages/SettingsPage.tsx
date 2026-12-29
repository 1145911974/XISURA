import { useState } from 'react';
import { bridge } from '../api/bridge';
import { type BackgroundAssetDescriptor, type TelemetrySnapshot } from '../types/contracts';

interface SettingsPageProps {
  version: string;
  backendMode: string;
  telemetry: TelemetrySnapshot;
  backgrounds: BackgroundAssetDescriptor[];
  selectedSceneId: string;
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
  onSelectBackground,
  onOpenQuickEditor,
  onNotify,
}: SettingsPageProps) {
  const [closeMode, setCloseMode] = useState<'destroy' | 'hide' | 'exit'>('destroy');
  const [refreshHz, setRefreshHz] = useState<240 | 60>(telemetry.refreshRateHz === 60 ? 60 : 240);
  const [powerPlan, setPowerPlan] = useState('balanced');
  const [osdEnabled, setOsdEnabled] = useState(true);
  const [diagPreview, setDiagPreview] = useState<string | null>(null);

  const handleCloseMode = (next: 'destroy' | 'hide' | 'exit') => {
    setCloseMode(next);
    void bridge.setCloseBehavior(next);
    onNotify(
      '关闭行为已更新',
      next === 'destroy' ? '关闭窗口销毁 WebView2 驻留托盘' : next === 'hide' ? '关闭窗口隐藏至托盘' : '关闭窗口直接退出',
      'ok',
    );
  };

  const handleExportDiag = async () => {
    const json = await bridge.exportDiagnosticsJson();
    setDiagPreview(json);
    try {
      await navigator.clipboard.writeText(json);
      onNotify('诊断 JSON 已复制', '可直接粘贴排查或保存为文件', 'ok');
    } catch {
      onNotify('诊断 JSON 已生成', '已在下方展示快照内容', 'info');
    }
  };

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1 className="page-title">系统设置 · 诊断</h1>
          <p className="page-subtitle">扁平 Bento 布局 · 硬件身份、托盘驻留策略、显示联动与静态场景预览</p>
        </div>
        <button type="button" className="btn btn-accent" onClick={() => void handleExportDiag()}>
          导出诊断 JSON
        </button>
      </div>

      {/* Flat Non-Nested 2-Column Bento Grid */}
      <div className="grid-2" style={{ alignItems: 'start' }}>
        <div className="glass-card">
          <h2 className="card-title" style={{ fontSize: 14.5, marginBottom: 4 }}>硬件身份与服务健康</h2>
          <div className="setting-row">
            <span className="setting-row-title">设备型号</span>
            <span className="badge">{telemetry.deviceModel || 'MECHREVO 蛟龙 16 Pro'}</span>
          </div>
          <div className="setting-row">
            <span className="setting-row-title">处理器 / 显卡</span>
            <span className="card-hint" style={{ textAlign: 'right' }}>
              {(telemetry.cpuName || 'Ryzen 7 7745HX').replace('AMD ', '')} · {(telemetry.gpuName || 'RTX 4070').replace('NVIDIA GeForce ', '')}
            </span>
          </div>
          <div className="setting-row">
            <span className="setting-row-title">控制台版本</span>
            <span className="badge accent">Tauri v2 · v{version}</span>
          </div>
          <div className="setting-row">
            <span className="setting-row-title">后端运行模式</span>
            <span className="badge ok">{backendMode}</span>
          </div>
        </div>

        <div className="glass-card">
          <h2 className="card-title" style={{ fontSize: 14.5, marginBottom: 4 }}>电池健康与电源诊断</h2>
          <div className="setting-row">
            <span className="setting-row-title">当前电量 / 供电</span>
            <span className="tabular" style={{ fontWeight: 600 }}>
              {telemetry.batteryPercent != null ? `${telemetry.batteryPercent}%` : '--'} · {telemetry.acPowerConnected ? 'AC 交流供电' : '电池供电'}
            </span>
          </div>
          <div className="setting-row">
            <span className="setting-row-title">电池健康度估算</span>
            <span className="badge ok tabular">
              {telemetry.batteryHealthPercent != null ? `${telemetry.batteryHealthPercent.toFixed(1)}%` : '隔离只读模式待接入'}
            </span>
          </div>
          <div className="setting-row">
            <span className="setting-row-title">设计容量 / 满充容量</span>
            <span className="card-hint tabular">
              {telemetry.batteryDesignMwh != null && telemetry.batteryFullMwh != null
                ? `${(telemetry.batteryDesignMwh / 1000).toFixed(1)} Wh / ${(telemetry.batteryFullMwh / 1000).toFixed(1)} Wh`
                : '需 WMI 电池报表权限'}
            </span>
          </div>
          <div className="setting-row">
            <span className="setting-row-title">快捷菜单布局</span>
            <button type="button" className="btn btn-sm" onClick={onOpenQuickEditor}>
              自定义快捷项
            </button>
          </div>
        </div>

        <div className="glass-card">
          <h2 className="card-title" style={{ fontSize: 14.5, marginBottom: 4 }}>显示与电源联动</h2>
          <div className="setting-row">
            <div className="setting-row-copy">
              <span className="setting-row-title">屏幕刷新率</span>
              <span className="setting-row-desc">高帧率或续航模式快速切换</span>
            </div>
            <div className="seg-group">
              <button type="button" className={`seg-btn ${refreshHz === 240 ? 'active' : ''}`} onClick={() => setRefreshHz(240)}>240 Hz</button>
              <button type="button" className={`seg-btn ${refreshHz === 60 ? 'active' : ''}`} onClick={() => setRefreshHz(60)}>60 Hz</button>
            </div>
          </div>
          <div className="setting-row">
            <div className="setting-row-copy">
              <span className="setting-row-title">Windows 电源计划</span>
              <span className="setting-row-desc">控制操作系统调度策略</span>
            </div>
            <select className="xis-select" value={powerPlan} onChange={(e) => setPowerPlan(e.target.value)} style={{ minWidth: 120 }}>
              <option value="saver">节能</option>
              <option value="balanced">平衡</option>
              <option value="high">高性能</option>
              <option value="ultimate">卓越性能</option>
            </select>
          </div>
          <div className="setting-row">
            <div className="setting-row-copy">
              <span className="setting-row-title">系统 OSD 提示</span>
              <span className="setting-row-desc">切换 Fn/模式时显示桌面提示</span>
            </div>
            <button type="button" className={`toggle ${osdEnabled ? 'on' : ''}`} onClick={() => setOsdEnabled((v) => !v)} />
          </div>
        </div>

        <div className="glass-card">
          <h2 className="card-title" style={{ fontSize: 14.5, marginBottom: 4 }}>托盘驻留规则</h2>
          <p className="card-hint" style={{ margin: '0 0 12px', lineHeight: 1.45 }}>
            点击关闭按钮时的默认行为。推荐「销毁窗口驻留托盘」以释放 WebView2 内存，Rust 核心进程仅占约 40 MB。
          </p>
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

      {diagPreview && (
        <div className="glass-card">
          <div className="card-head" style={{ marginBottom: 8 }}>
            <h2 className="card-title" style={{ fontSize: 14 }}>诊断快照 JSON</h2>
            <button type="button" className="btn btn-sm" onClick={() => setDiagPreview(null)}>收起</button>
          </div>
          <pre
            className="well"
            style={{
              margin: 0,
              padding: 12,
              fontSize: 11,
              fontFamily: 'var(--font-mono)',
              maxHeight: 200,
              overflow: 'auto',
              color: '#cbd5e1',
            }}
          >
            {diagPreview}
          </pre>
        </div>
      )}

      {/* Swappable 9-Plate Static Background Gallery */}
      <div className="glass-card">
        <div className="card-head" style={{ marginBottom: 10 }}>
          <h2 className="card-title" style={{ fontSize: 14.5 }}>静态背景场景预览（9 套原图）</h2>
          <span className="card-hint">隔离在 BackgroundLayer.tsx · 后续可单文件无缝替换为程序化引擎</span>
        </div>
        <div className="plate-grid">
          {backgrounds.map((bg) => (
            <button
              key={bg.sceneId}
              type="button"
              className={`plate-thumb ${selectedSceneId === bg.sceneId ? 'active' : ''}`}
              onClick={() => onSelectBackground(bg.sceneId)}
            >
              <img src={`./${bg.assetPath}`} alt={bg.displayName} />
              <span className="plate-thumb-label">{bg.displayName}</span>
            </button>
          ))}
        </div>
      </div>
    </div>
  );
}
