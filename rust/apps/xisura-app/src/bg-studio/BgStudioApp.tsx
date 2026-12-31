import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { BG_SCENES } from '../bg/sceneMeta';
import { XisuraBgEngine, type BgEngineStats, type BgPerfMode } from '../bg/XisuraBgEngine';

type ViewMode = 'side' | 'split' | 'full';

function clampInt(raw: string | null, fallback: number, min: number, max: number): number {
  if (raw == null || raw === '') return fallback;
  const n = Number.parseInt(raw, 10);
  return Number.isFinite(n) ? Math.max(min, Math.min(max, n)) : fallback;
}

function clampFloat(raw: string | null, fallback: number, min: number, max: number): number {
  if (raw == null || raw === '') return fallback;
  const n = Number.parseFloat(raw);
  return Number.isFinite(n) ? Math.max(min, Math.min(max, n)) : fallback;
}

export function BgStudioApp() {
  const params = useMemo(() => new URLSearchParams(window.location.search), []);
  const initView: ViewMode =
    params.get('view') === 'full' ? 'full' : params.get('view') === 'split' ? 'split' : 'side';
  const initScene = clampInt(params.get('scene'), 0, 0, BG_SCENES.length - 1);
  const hasMorph = params.has('morph');
  const initFrom = params.has('from')
    ? clampInt(params.get('from'), initScene, 0, BG_SCENES.length - 1)
    : initScene;
  const initMorph = hasMorph ? clampFloat(params.get('morph'), 1, 0, 1) : 1;

  const [viewMode, setViewMode] = useState<ViewMode>(initView);
  const [activeScene, setActiveScene] = useState(initScene);
  const [fromScene, setFromScene] = useState(initFrom);
  const [morphT, setMorphT] = useState(initMorph);
  const [durationMs, setDurationMs] = useState(1300);
  const [perfMode, setPerfMode] = useState<BgPerfMode>('breath30');
  const [showGlass, setShowGlass] = useState(params.get('glass') === '1');
  const [hudVisible, setHudVisible] = useState(params.get('hud') !== '0');
  const [splitPct, setSplitPct] = useState(52);
  const [tourActive, setTourActive] = useState(false);

  const [stats, setStats] = useState<BgEngineStats>({
    webglOk: true,
    floatFbo: true,
    compileErrors: [],
    fps: 0,
    frameMs: 0,
    fromScene: initFrom,
    toScene: initScene,
    morphT: initMorph,
    morphing: false,
    perfMode: 'breath30',
  });

  const canvasRef = useRef<HTMLCanvasElement>(null);
  const engineRef = useRef<XisuraBgEngine | null>(null);
  const splitDragRef = useRef(false);
  const tourTimerRef = useRef<number | null>(null);

  const currentMeta = BG_SCENES[activeScene];
  const fromMeta = BG_SCENES[fromScene];

  // Mount / re-observe WebGL2 engine when viewMode layout moves the canvas container
  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const engine = new XisuraBgEngine(canvas, activeScene, (next) => {
      setStats(next);
      setFromScene(next.fromScene);
      setMorphT(next.morphT);
    });
    engineRef.current = engine;
    engine.setPerfMode(perfMode);
    if (hasMorph && initMorph < 0.999) {
      engine.setScrub(initFrom, initScene, initMorph);
    }

    const syncSize = () => {
      const w = canvas.clientWidth || window.innerWidth;
      const h = canvas.clientHeight || window.innerHeight;
      engine.resize(w, h);
    };
    const ro = new ResizeObserver(syncSize);
    ro.observe(canvas);
    syncSize();
    engine.renderOnce();

    const onPointerMove = (e: PointerEvent) => {
      const nx = (e.clientX / Math.max(window.innerWidth, 1)) * 2 - 1;
      const ny = -((e.clientY / Math.max(window.innerHeight, 1)) * 2 - 1);
      engine.setPointer(nx, ny);
      if (splitDragRef.current) {
        setSplitPct(Math.max(8, Math.min(92, (e.clientX / Math.max(window.innerWidth, 1)) * 100)));
      }
    };
    const onPointerUp = () => {
      splitDragRef.current = false;
    };
    window.addEventListener('pointermove', onPointerMove, { passive: true });
    window.addEventListener('pointerup', onPointerUp);

    return () => {
      window.removeEventListener('pointermove', onPointerMove);
      window.removeEventListener('pointerup', onPointerUp);
      ro.disconnect();
      engine.destroy();
      engineRef.current = null;
    };
    // Intentionally recreate once on viewMode switch so canvas parent change stays crystal clean
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [viewMode]);

  useEffect(() => {
    engineRef.current?.setPerfMode(perfMode);
  }, [perfMode]);

  // Keyboard shortcut H to toggle HUD
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'h' || e.key === 'H') {
        setHudVisible((v) => !v);
      }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, []);

  const handleSelectScene = useCallback(
    (idx: number) => {
      if (idx === activeScene && morphT >= 0.999) return;
      setFromScene(activeScene);
      setActiveScene(idx);
      engineRef.current?.setScene(idx, durationMs);
    },
    [activeScene, durationMs, morphT],
  );

  // Auto Tour: sequentially morph through all 9 scenes
  useEffect(() => {
    if (!tourActive) {
      if (tourTimerRef.current != null) {
        window.clearTimeout(tourTimerRef.current);
        tourTimerRef.current = null;
      }
      return;
    }
    const nextIdx = (activeScene + 1) % BG_SCENES.length;
    tourTimerRef.current = window.setTimeout(() => {
      setFromScene(activeScene);
      setActiveScene(nextIdx);
      engineRef.current?.setScene(nextIdx, durationMs);
    }, durationMs + 1100);
    return () => {
      if (tourTimerRef.current != null) window.clearTimeout(tourTimerRef.current);
    };
  }, [tourActive, activeScene, durationMs]);

  const handleScrub = (val: number) => {
    setTourActive(false);
    const t = Math.max(0, Math.min(1, val / 1000));
    const pairFrom = fromScene === activeScene ? (activeScene + BG_SCENES.length - 1) % BG_SCENES.length : fromScene;
    setFromScene(pairFrom);
    setMorphT(t);
    engineRef.current?.setScrub(pairFrom, activeScene, t);
  };

  const handleReplay = () => {
    setTourActive(false);
    const pairFrom = fromScene === activeScene ? (activeScene + BG_SCENES.length - 1) % BG_SCENES.length : fromScene;
    setFromScene(pairFrom);
    engineRef.current?.setScrub(pairFrom, activeScene, 0);
    window.requestAnimationFrame(() => {
      engineRef.current?.replayMorph(durationMs);
    });
  };

  const liveCanvas = <canvas ref={canvasRef} className="bgs-canvas-live" aria-label="XISURA 实时动态背景" />;

  return (
    <div
      className={`bgs-root ${hudVisible ? '' : 'bgs-hud-hidden'}`}
      style={{ '--bgs-accent': currentMeta.accentHex } as React.CSSProperties}
    >
      {/* ── Main Stage ── */}
      {viewMode === 'side' ? (
        <div className="bgs-stage-side">
          <div className="bgs-side-card">
            <div className="bgs-side-label">
              <span className="bgs-dot" style={{ background: currentMeta.accentHex }} />
              <strong>实时三层 WebGL2</strong>
              <small>HDR + Bloom + ACES · {currentMeta.morphHint}</small>
            </div>
            <div className="bgs-side-canvas-wrap">{liveCanvas}</div>
          </div>
          <div className="bgs-side-card">
            <div className="bgs-side-label">
              <strong>原图参考</strong>
              <small>{currentMeta.sceneId}/plate-16x10.png</small>
            </div>
            <div className="bgs-side-canvas-wrap">
              <img className="bgs-side-img" src={currentMeta.platePath} alt={currentMeta.displayName} />
            </div>
          </div>
        </div>
      ) : (
        <div className="bgs-stage-full">
          {liveCanvas}
          {viewMode === 'split' && (
            <>
              <img
                className="bgs-split-ref"
                src={currentMeta.platePath}
                alt={currentMeta.displayName}
                style={{ clipPath: `inset(0 0 0 ${splitPct}%)` }}
              />
              <div className="bgs-split-line" style={{ left: `${splitPct}%` }}>
                <button
                  type="button"
                  className="bgs-split-handle"
                  title="拖动对比实时与原图"
                  onPointerDown={() => {
                    splitDragRef.current = true;
                  }}
                >
                  ⇄
                </button>
              </div>
              <div className="bgs-side-label" style={{ top: 64, left: 18 }}>
                <strong>左侧：实时 WebGL2</strong>
              </div>
              <div className="bgs-side-label" style={{ top: 64, left: 'auto', right: 18 }}>
                <strong>右侧：原图参考</strong>
              </div>
            </>
          )}
        </div>
      )}

      {/* ── Optional Frosted Glass Console Overlay ── */}
      {showGlass && viewMode !== 'side' && (
        <div className="bgs-glass-overlay">
          <div className="bgs-mock-card">
            <span className="bgs-mock-title">XISURA 导航预览</span>
            {['主页', '性能', '显卡', '风扇', '灯光', '自动', '设置'].map((item, idx) => (
              <div
                key={item}
                style={{
                  padding: '8px 12px',
                  borderRadius: 10,
                  fontSize: 13,
                  background: idx === 0 ? 'rgba(255,255,255,0.12)' : 'transparent',
                  border: idx === 0 ? '1px solid rgba(255,255,255,0.22)' : '1px solid transparent',
                }}
              >
                {item}
              </div>
            ))}
          </div>
          <div />
          <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
            <div className="bgs-mock-card">
              <span className="bgs-mock-title">处理器 CPU · 玻璃可读性模拟</span>
              <span className="bgs-mock-num">54 °C</span>
              <div className="bgs-mock-bar"><i style={{ width: '42%' }} /></div>
            </div>
            <div className="bgs-mock-card">
              <span className="bgs-mock-title">独立显卡 GPU · 玻璃可读性模拟</span>
              <span className="bgs-mock-num">48 °C</span>
              <div className="bgs-mock-bar"><i style={{ width: '28%' }} /></div>
            </div>
          </div>
        </div>
      )}

      {/* ── Compile Error Banner (Only shown if GLSL fails!) ── */}
      {stats.compileErrors.length > 0 && (
        <div className="bgs-err-banner">
          WebGL2 编译诊断：{stats.compileErrors.join(' | ')}
        </div>
      )}

      {/* ── Top HUD Bar ── */}
      <div className="bgs-hud-top">
        <div className="bgs-pill bgs-brand">
          <span className="bgs-dot" style={{ background: currentMeta.accentHex, width: 9, height: 9 }} />
          <strong>XISURA 动态背景精修工坊 v2</strong>
          <span>三层统一物理变形 · 零淡入淡出</span>
        </div>

        <div className="bgs-pill">
          <button type="button" className={`bgs-btn ${viewMode === 'side' ? 'active' : ''}`} onClick={() => setViewMode('side')}>
            并排对比
          </button>
          <button type="button" className={`bgs-btn ${viewMode === 'split' ? 'active' : ''}`} onClick={() => setViewMode('split')}>
            分屏拉帘
          </button>
          <button type="button" className={`bgs-btn ${viewMode === 'full' ? 'active' : ''}`} onClick={() => setViewMode('full')}>
            全屏沉浸
          </button>
          <button
            type="button"
            className={`bgs-btn primary ${tourActive ? 'active' : ''}`}
            onClick={() => setTourActive((v) => !v)}
          >
            {tourActive ? '暂停巡览' : '一键链路演示'}
          </button>
        </div>

        <div className="bgs-pill">
          <button type="button" className={`bgs-btn ${perfMode === 'breath30' ? 'active' : ''}`} onClick={() => setPerfMode('breath30')}>
            30fps 呼吸
          </button>
          <button type="button" className={`bgs-btn ${perfMode === 'smooth60' ? 'active' : ''}`} onClick={() => setPerfMode('smooth60')}>
            60fps 满帧
          </button>
          <button type="button" className={`bgs-btn ${perfMode === 'freeze' ? 'active' : ''}`} onClick={() => setPerfMode('freeze')}>
            冻结 0%
          </button>
          {([900, 1300, 2200] as const).map((ms) => (
            <button
              key={ms}
              type="button"
              className={`bgs-btn ${durationMs === ms ? 'active' : ''}`}
              onClick={() => setDurationMs(ms)}
            >
              {(ms / 1000).toFixed(1)}s
            </button>
          ))}
          <button type="button" className={`bgs-btn ${showGlass ? 'active' : ''}`} onClick={() => setShowGlass((v) => !v)}>
            磨砂模拟
          </button>
          <button type="button" className="bgs-btn" onClick={() => setHudVisible(false)}>
            隐藏 UI (H)
          </button>
        </div>
      </div>

      {/* ── Bottom HUD Bar ── */}
      <div className="bgs-hud-bottom">
        <div className="bgs-pill bgs-morph-bar">
          <span className="bgs-morph-label">元素联动形变检视</span>
          <span className="bgs-morph-pair">
            {fromScene === activeScene ? `静止态 · ${currentMeta.displayName}` : `${fromMeta.displayName} → ${currentMeta.displayName}`}
          </span>
          <input
            type="range"
            className="bgs-slider"
            min={0}
            max={1000}
            value={Math.round(morphT * 1000)}
            onChange={(e) => handleScrub(Number(e.target.value))}
          />
          <span className="bgs-pct">{Math.round(morphT * 100)}%</span>
          <button type="button" className="bgs-btn" onClick={handleReplay}>
            重播过渡
          </button>
        </div>

        <div className="bgs-pill bgs-scene-bar">
          {BG_SCENES.map((s) => (
            <button
              key={s.sceneId}
              type="button"
              className={`bgs-scene-btn ${s.index === activeScene ? 'active' : ''}`}
              onClick={() => {
                setTourActive(false);
                handleSelectScene(s.index);
              }}
            >
              <span className="bgs-dot" style={{ background: s.accentHex }} />
              {s.index + 1}. {s.modeGroup} · {s.displayName}
            </button>
          ))}
        </div>

        <div className="bgs-diag">
          <span>{currentMeta.modeGroup} · {currentMeta.displayName}</span>
          <span className={stats.compileErrors.length === 0 && stats.webglOk ? 'bgs-ok' : 'bgs-err'}>
            WebGL2 管线 {stats.compileErrors.length === 0 && stats.webglOk ? '正常 (0 异常)' : `异常 (${stats.compileErrors.length})`}
          </span>
          <span>FBO: {stats.floatFbo ? 'RGBA16F HDR' : 'RGBA8 回退'}</span>
          <span>FPS: {stats.fps}</span>
          <span>帧耗时: {stats.frameMs.toFixed(2)} ms</span>
          <span>过渡: {Math.round(morphT * 100)}%</span>
        </div>
      </div>
    </div>
  );
}
