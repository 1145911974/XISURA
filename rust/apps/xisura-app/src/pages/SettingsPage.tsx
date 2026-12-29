import { useState } from 'react';
import { bridge } from '../api/bridge';
import type { BackgroundAssetDescriptor, TelemetrySnapshot } from '../types/contracts';

interface SettingsPageProps {
  version: string;
  backendMode: string;
  telemetry: TelemetrySnapshot;
  backgrounds: BackgroundAssetDescriptor[];
  selectedSceneId: string;
  onSelectBackground: (sceneId: string) => void;
  onNotify: (title: string, detail?: string, tone?: 'info' | 'ok' | 'error') => void;
}

/**
 * Clean 2-column Bento Settings layout (ZERO card-in-card nesting, right-sized controls).
 */
export function SettingsPage({
  version,
  backendMode,
  telemetry,
  backgrounds,
  selectedSceneId,
  onSelectBackground,
  onNotify,
}: SettingsPageProps) {
  const [trayMode, setTrayMode] = useState<'destroy' | 'hide' | 'exit'>('destroy');
  const [autoStart, setAutoStart] = useState(true);
  const [powerLink, setPowerLink] = useState('auto');
  const [refreshLink, setRefreshLink] = useState('240-60');

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1 className="page-title">系统设置</h1>
          <p className="page-subtitle">应用行为 · 显示与电源联动 · 静态背景切换（后期可全量替换为程序化背景）</p>
        </div>
        <button
          type="button"
          className="btn"
          onClick={() => onNotify('诊断信息已就绪', `版本 v${version} · 独立隔离模式`, 'ok')}
        >
          测试灵动岛通知
        </button>
      </div>

      {/* Top Row: Runtime Overview & Battery Health (flat bento metrics, no nested cards!) */}
      <section className="grid-2">
        <div className="glass-card">
          <div className="card-head">
            <h2 className="card-title">运行总览</h2>
            <span className="titlebar-tag">v{version}</span>
          </div>
          <div className="setting-row">
            <span className="setting-row-title">后端架构</span>
            <span className="card-hint">纯 Rust Service + Tauri v2</span>
          </div>
          <div className="setting-row">
            <span className="setting-row-title">运行模式</span>
            <span className="card-hint">{backendMode}</span>
          </div>
          <div className="setting-row">
            <span className="setting-row-title">背景渲染层</span>
            <span className="card-hint">静态 PNG 抽象层（待替换）</span>
          </div>
        </div>

        <div className="glass-card">
          <div className="card-head">
            <h2 className="card-title">电池与健康状态</h2>
            <span className="card-hint">{telemetry.acPowerConnected === false ? '电池放电' : '交流供电'}</span>
          </div>
          <div className="setting-row">
            <span className="setting-row-title">当前电量</span>
            <strong>{telemetry.batteryPercent ?? '--'}%</strong>
          </div>
          <div className="setting-row">
            <span className="setting-row-title">电池健康度 (估测)</span>
            <strong>
              {telemetry.batteryHealthPercent ? `${telemetry.batteryHealthPercent.toFixed(1)}%` : '待接 WMI 详读'}
            </strong>
          </div>
          <div className="setting-row">
            <span className="setting-row-title">满充 / 设计容量</span>
            <span className="card-hint">
              {telemetry.batteryFullMwh && telemetry.batteryDesignMwh
                ? `${(telemetry.batteryFullMwh / 1000).toFixed(1)} / ${(telemetry.batteryDesignMwh / 1000).toFixed(1)} Wh`
                : '并行只读模式未读取'}
            </span>
          </div>
        </div>
      </section>

      {/* Bottom Row: App Behavior + Display/Power Linkage */}
      <section className="grid-2">
        <div className="glass-card">
          <div className="card-head">
            <h2 className="card-title">应用行为与托盘驻留</h2>
          </div>
          <div className="setting-row">
            <div className="setting-row-copy">
              <span className="setting-row-title">开机自启动</span>
              <span className="setting-row-desc">静默启动至系统托盘</span>
            </div>
            <button
              type="button"
              role="switch"
              aria-checked={autoStart}
              className={`toggle ${autoStart ? 'on' : ''}`}
              onClick={() => setAutoStart((v) => !v)}
            />
          </div>
          <div className="setting-row">
            <div className="setting-row-copy">
              <span className="setting-row-title">关闭窗口时行为</span>
              <span className="setting-row-desc">销毁窗口可释放 WebView2 内存（常驻约 15 MB）</span>
            </div>
            <select
              className="xis-select"
              aria-label="托盘驻留规则"
              value={trayMode}
              onChange={(e) => {
                const next = e.target.value as 'destroy' | 'hide' | 'exit';
                setTrayMode(next);
                void bridge.setCloseBehavior(next);
              }}
            >
              <option value="destroy">销毁窗口并留托盘</option>
              <option value="hide">仅隐藏窗口</option>
              <option value="exit">直接退出</option>
            </select>
          </div>
        </div>

        <div className="glass-card">
          <div className="card-head">
            <h2 className="card-title">显示与电源联动</h2>
          </div>
          <div className="setting-row">
            <div className="setting-row-copy">
              <span className="setting-row-title">屏幕刷新率联动</span>
              <span className="setting-row-desc">按供电或模式切换刷新率</span>
            </div>
            <select
              className="xis-select"
              aria-label="屏幕刷新率联动"
              value={refreshLink}
              onChange={(e) => setRefreshLink(e.target.value)}
            >
              <option value="240-60">插电 240Hz / 电池 60Hz</option>
              <option value="keep">保持系统当前设置</option>
            </select>
          </div>
          <div className="setting-row">
            <div className="setting-row-copy">
              <span className="setting-row-title">Windows 电源管理</span>
              <span className="setting-row-desc">跟随性能模式调整系统电源计划</span>
            </div>
            <select
              className="xis-select"
              aria-label="Windows 电源管理"
              value={powerLink}
              onChange={(e) => setPowerLink(e.target.value)}
            >
              <option value="auto">随模式自动联动</option>
              <option value="manual">仅手动调节</option>
            </select>
          </div>
        </div>
      </section>

      {/* Static Background Plate Picker (Single replacement seam until procedural backgrounds are built) */}
      <section className="glass-card">
        <div className="card-head">
          <div className="card-title-row">
            <h2 className="card-title">静态背景贴图预览（暂代）</h2>
            <span className="card-hint">后期完成程序化背景后将统一替换 BackgroundLayer.tsx</span>
          </div>
        </div>
        <div className="plate-grid">
          {backgrounds.map((bg) => (
            <button
              key={bg.sceneId}
              type="button"
              className={`plate-thumb ${selectedSceneId === bg.sceneId ? 'active' : ''}`}
              onClick={() => onSelectBackground(bg.sceneId)}
            >
              <img src={`./${bg.assetPath}`} alt={bg.displayName} loading="lazy" />
              <span className="plate-thumb-label">{bg.displayName}</span>
            </button>
          ))}
        </div>
      </section>
    </div>
  );
}
