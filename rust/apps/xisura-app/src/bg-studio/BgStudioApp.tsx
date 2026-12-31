import { useEffect, useMemo, useRef, useState } from 'react';
import {
  FLAGSHIP_MODES,
  FLAGSHIP_STYLES,
  MODE_BY_ID,
  type FlagshipModeId,
} from '../bg/v4/flagshipMeta';
import {
  XisuraFlagshipEngine,
  type FlagshipPerfMode,
  type FlagshipResCap,
  type FlagshipStats,
} from '../bg/v4/XisuraFlagshipEngine';

declare global {
  interface Window {
    __BG_STUDIO_V4__?: {
      ready: () => boolean;
      setStyle: (idx: number, useDefaultMode?: boolean) => void;
      setMode: (mode: FlagshipModeId, instant?: boolean) => void;
      seekMode: (from: FlagshipModeId, to: FlagshipModeId, t: number, fixedTime?: number) => void;
      setOverlay: (on: boolean) => void;
      setHud: (on: boolean) => void;
      captureStats: () => FlagshipStats;
    };
  }
}

export function BgStudioApp() {
  const params = useMemo(() => new URLSearchParams(window.location.search), []);
  const initStyle = Math.max(0, Math.min(FLAGSHIP_STYLES.length - 1, Number.parseInt(params.get('style') || '0', 10) || 0));
  const rawMode = params.get('mode') as FlagshipModeId | null;
  const initMode: FlagshipModeId =
    rawMode && rawMode in MODE_BY_ID ? rawMode : FLAGSHIP_STYLES[initStyle].defaultMode;

  const [styleIdx, setStyleIdx] = useState(initStyle);
  const [modeId, setModeId] = useState<FlagshipModeId>(initMode);
  const [showOverlay, setShowOverlay] = useState(params.get('overlay') === '1');
  const [hudVisible, setHudVisible] = useState(params.get('hud') !== '0');
  const [touring, setTouring] = useState(false);
  const [perfMode, setPerfMode] = useState<FlagshipPerfMode>('breath30');
  const [resCap, setResCap] = useState<FlagshipResCap>('1280x800');

  const [stats, setStats] = useState<FlagshipStats>({
    webglOk: true,
    renderer: 'initializing',
    hdrFloat: true,
    blueNoiseLoaded: false,
    compileErrors: [],
    glErrors: 0,
    styleIndex: initStyle,
    modeId: initMode,
    width: 1280,
    height: 800,
    fps: 0,
    frameMs: 0,
    vramMiB: 0,
    perfMode: 'breath30',
    resCap: '1280x800',
  });

  const canvasRef = useRef<HTMLCanvasElement>(null);
  const engineRef = useRef<XisuraFlagshipEngine | null>(null);

  const curStyle = FLAGSHIP_STYLES[styleIdx];
  const curMode = MODE_BY_ID[modeId];

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const engine = new XisuraFlagshipEngine(canvas, initStyle, initMode, (next) => {
      setStats(next);
      setStyleIdx(next.styleIndex);
      setModeId(next.modeId);
    });
    engineRef.current = engine;

    const onMove = (e: PointerEvent) => {
      const nx = (e.clientX / Math.max(window.innerWidth, 1)) * 2 - 1;
      const ny = -((e.clientY / Math.max(window.innerHeight, 1)) * 2 - 1);
      engine.setPointer(nx, ny);
    };
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'h' || e.key === 'H') setHudVisible((v) => !v);
    };
    window.addEventListener('pointermove', onMove, { passive: true });
    window.addEventListener('keydown', onKey);
    return () => {
      window.removeEventListener('pointermove', onMove);
      window.removeEventListener('keydown', onKey);
      engine.destroy();
      engineRef.current = null;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    engineRef.current?.setPerfMode(perfMode);
  }, [perfMode]);

  useEffect(() => {
    engineRef.current?.setResCap(resCap);
  }, [resCap]);

  // Mode physical morph auto-tour
  useEffect(() => {
    if (!touring) return;
    const idx = FLAGSHIP_MODES.findIndex((m) => m.id === modeId);
    const next = FLAGSHIP_MODES[(idx + 1) % FLAGSHIP_MODES.length].id;
    const timer = window.setTimeout(() => {
      setModeId(next);
      engineRef.current?.setMode(next);
    }, 2200);
    return () => window.clearTimeout(timer);
  }, [touring, modeId]);

  useEffect(() => {
    window.__BG_STUDIO_V4__ = {
      ready: () => Boolean(engineRef.current && stats.webglOk),
      setStyle: (idx, useDefaultMode = false) => {
        setStyleIdx(idx);
        if (useDefaultMode) setModeId(FLAGSHIP_STYLES[idx].defaultMode);
        engineRef.current?.setStyle(idx, useDefaultMode);
      },
      setMode: (m, instant = false) => {
        setModeId(m);
        engineRef.current?.setMode(m, instant);
      },
      seekMode: (f, tMode, t, fixedTime = 4.2) => {
        setModeId(tMode);
        engineRef.current?.seekMode(f, tMode, t, fixedTime);
      },
      setOverlay: (on) => setShowOverlay(on),
      setHud: (on) => setHudVisible(on),
      captureStats: () => engineRef.current?.getStats() ?? stats,
    };
    return () => { delete window.__BG_STUDIO_V4__; };
  }, [stats]);

  return (
    <div
      className={`v4-root ${hudVisible ? '' : 'v4-hud-off'}`}
      style={{ '--v4-accent': curMode.accentHex } as React.CSSProperties}
    >
      <canvas ref={canvasRef} className="v4-canvas" aria-label="XISURA 旗舰实时 GPU 动态背景" />

      {/* ── Optional Exact Production XISURA HomePage Frosted Glass Overlay ── */}
      {showOverlay && (
        <div className="v4-overlay">
          <div className="v4-glass v4-sidebar">
            <div style={{ fontSize: 12, fontWeight: 700, letterSpacing: '0.14em', color: 'rgba(226,232,244,0.8)', marginBottom: 8, paddingLeft: 10 }}>
              XISURA 2.0
            </div>
            {['主页', '性能', '显卡', '风扇', '灯光', '自动', '设置'].map((item, i) => (
              <div key={item} className={`v4-nav-item ${i === 0 ? 'active' : ''}`}>{item}</div>
            ))}
          </div>

          <div className="v4-hero-center">
            <img src="./Brand/JiaolongWaveApp.svg" alt="XISURA" width={116} height={116} style={{ filter: 'drop-shadow(0 12px 32px rgba(0,0,0,0.65))' }} />
            <div className="v4-hero-brand">XISURA</div>
            <div className="v4-hero-sub">AMD Ryzen 7 7745HX · RTX 4070 Laptop GPU</div>
          </div>

          <div className="v4-right-col">
            <div className="v4-glass">
              <div style={{ fontSize: 13, fontWeight: 600, color: '#f4f7fc', marginBottom: 6 }}>处理器 CPU</div>
              <div className="v4-metric-num">51 °C</div>
              <div style={{ fontSize: 12, color: 'rgba(226,232,244,0.78)', marginTop: 4 }}>凉爽 · 负载 28% · 22 W</div>
              <div className="v4-bar"><i style={{ width: '36%' }} /></div>
            </div>
            <div className="v4-glass">
              <div style={{ fontSize: 13, fontWeight: 600, color: '#f4f7fc', marginBottom: 6 }}>独立显卡 GPU</div>
              <div className="v4-metric-num">46 °C</div>
              <div style={{ fontSize: 12, color: 'rgba(226,232,244,0.78)', marginTop: 4 }}>显存 3.3 / 8.0 GB · 19 W</div>
              <div className="v4-bar"><i style={{ width: '24%' }} /></div>
            </div>
            <div className="v4-glass" style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 8, textAlign: 'center', fontSize: 12 }}>
              {FLAGSHIP_MODES.slice(0, 4).map((m) => (
                <div
                  key={m.id}
                  style={{
                    padding: '10px 4px',
                    borderRadius: 10,
                    background: m.id === modeId ? `color-mix(in srgb, ${m.accentHex} 24%, transparent)` : 'rgba(255,255,255,0.04)',
                    border: m.id === modeId ? `1px solid ${m.accentHex}` : '1px solid rgba(255,255,255,0.10)',
                    fontWeight: m.id === modeId ? 650 : 500,
                  }}
                >
                  {m.label}
                </div>
              ))}
            </div>
          </div>
        </div>
      )}

      {stats.compileErrors.length > 0 && (
        <div className="v4-err-banner">
          WebGL2 编译异常：{stats.compileErrors.join(' | ')}
        </div>
      )}

      {/* ── Top Floating HUD ── */}
      <div className="v4-top">
        <div className="v4-pill v4-brand">
          <span className="v4-dot" style={{ background: curMode.accentHex, width: 9, height: 9 }} />
          <strong>XISURA 旗舰动态背景工坊 v4</strong>
          <span>不受原图束缚 · 纯实时 3D GPU 渲染</span>
        </div>

        <div className="v4-pill">
          {FLAGSHIP_MODES.map((m) => (
            <button
              key={m.id}
              type="button"
              className={`v4-btn ${modeId === m.id ? 'active' : ''}`}
              onClick={() => {
                setTouring(false);
                setModeId(m.id);
                engineRef.current?.setMode(m.id);
              }}
            >
              <span className="v4-dot" style={{ background: m.accentHex, marginRight: 6 }} />
              {m.label}
            </button>
          ))}
          <button
            type="button"
            className={`v4-btn primary ${touring ? 'active' : ''}`}
            onClick={() => setTouring((v) => !v)}
          >
            {touring ? '暂停巡演' : '一键模式联动'}
          </button>
        </div>

        <div className="v4-pill">
          <button
            type="button"
            className={`v4-btn ${showOverlay ? 'active' : ''}`}
            onClick={() => setShowOverlay((v) => !v)}
          >
            主界面真机叠层
          </button>
          {(['breath30', 'smooth60', 'freeze'] as FlagshipPerfMode[]).map((pm) => (
            <button
              key={pm}
              type="button"
              className={`v4-btn ${perfMode === pm ? 'active' : ''}`}
              onClick={() => setPerfMode(pm)}
            >
              {pm === 'breath30' ? '30fps' : pm === 'smooth60' ? '60fps' : '冻结 0%'}
            </button>
          ))}
          {(['1280x800', '960x600'] as FlagshipResCap[]).map((rc) => (
            <button
              key={rc}
              type="button"
              className={`v4-btn ${resCap === rc ? 'active' : ''}`}
              onClick={() => setResCap(rc)}
            >
              {rc}
            </button>
          ))}
          <button type="button" className="v4-btn" onClick={() => setHudVisible(false)}>隐藏 (H)</button>
        </div>
      </div>

      {/* ── Bottom Style Selector (6 Distinct Real-Time GPU Worlds) ── */}
      <div className="v4-bottom">
        <div className="v4-style-strip">
          {FLAGSHIP_STYLES.map((st) => (
            <button
              key={st.id}
              type="button"
              className={`v4-style-card ${st.index === styleIdx ? 'active' : ''}`}
              onClick={() => {
                setTouring(false);
                setStyleIdx(st.index);
                setModeId(st.defaultMode);
                engineRef.current?.setStyle(st.index, true);
              }}
            >
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 6 }}>
                <strong>{st.index + 1}. {st.name}</strong>
                <span className="v4-dot" style={{ background: MODE_BY_ID[st.defaultMode].accentHex }} />
              </div>
              <small>{st.tag}</small>
            </button>
          ))}
        </div>

        <div className="v4-diag">
          <span>{curStyle.name} · {curStyle.subtitle}</span>
          <span className={stats.compileErrors.length === 0 && stats.glErrors === 0 && stats.webglOk ? 'v4-ok' : 'v4-err'}>
            WebGL2 {stats.compileErrors.length === 0 && stats.glErrors === 0 && stats.webglOk ? '0 异常' : `异常(${stats.compileErrors.length}/${stats.glErrors})`}
          </span>
          <span>{stats.hdrFloat ? 'RGBA16F HDR' : 'RGBA8'}</span>
          <span>{stats.width}×{stats.height}</span>
          <span>显存估算: {stats.vramMiB.toFixed(2)} MiB</span>
          <span>FPS: {stats.fps}</span>
          <span>帧耗时: {stats.frameMs.toFixed(1)} ms</span>
        </div>
      </div>
    </div>
  );
}
