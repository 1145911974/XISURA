import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  DIRECTED_PAIRS,
  SPECIMEN_BY_ID,
  SPECIMENS,
  type SpecimenId,
} from '../bg/v3/specimenMeta';
import {
  XisuraSpecimenEngine,
  type SpecimenEngineStats,
  type SpecimenPerfMode,
  type SpecimenResCap,
} from '../bg/v3/XisuraSpecimenEngine';

type ViewMode = 'side' | 'split' | 'full' | 'raw';

declare global {
  interface Window {
    __BG_STUDIO_TEST__?: {
      ready: () => boolean;
      setPair: (src: SpecimenId, dst: SpecimenId) => void;
      seek: (t: number, fixedSimTime?: number) => void;
      setView: (view: ViewMode) => void;
      setGlass: (on: boolean) => void;
      setHud: (on: boolean) => void;
      setGrayTest: (on: boolean) => void;
      captureStats: () => SpecimenEngineStats & { gray18CenterRgb?: [number, number, number] };
    };
  }
}

function parseSpecimen(raw: string | null, fallback: SpecimenId): SpecimenId {
  if (raw === '6B' || raw === '7C' || raw === '3B') return raw;
  return fallback;
}

function parseView(raw: string | null): ViewMode {
  if (raw === 'full' || raw === 'split' || raw === 'raw' || raw === 'side') return raw;
  return 'side';
}

export function BgStudioApp() {
  const params = useMemo(() => new URLSearchParams(window.location.search), []);
  const initSrc = parseSpecimen(params.get('src'), '6B');
  const initDst = parseSpecimen(params.get('dst'), initSrc);
  const initT = params.has('t') ? Math.max(0, Math.min(1, Number.parseFloat(params.get('t') || '1') || 0)) : 1;

  const [viewMode, setViewMode] = useState<ViewMode>(parseView(params.get('view')));
  const [srcId, setSrcId] = useState<SpecimenId>(initSrc);
  const [dstId, setDstId] = useState<SpecimenId>(initDst);
  const [morphT, setMorphT] = useState(initT);
  const [playing, setPlaying] = useState(false);
  const [perfMode, setPerfMode] = useState<SpecimenPerfMode>('breath30');
  const [resCap, setResCap] = useState<SpecimenResCap>('1280x800');
  const [showGlass, setShowGlass] = useState(params.get('glass') === '1');
  const [hudVisible, setHudVisible] = useState(params.get('hud') !== '0');
  const [grayTest, setGrayTest] = useState(params.get('gray') === '1');
  const [splitPct, setSplitPct] = useState(50);

  const [stats, setStats] = useState<SpecimenEngineStats>({
    webglOk: true,
    renderer: 'initializing',
    hdrFloat: true,
    blueNoiseLoaded: false,
    compileErrors: [],
    glErrors: 0,
    width: 1280,
    height: 800,
    fps: 0,
    frameMs: 0,
    drawCalls: 0,
    vramEstimateMiB: 0,
    textureBytes: 0,
    srcId: initSrc,
    dstId: initDst,
    morphT: initT,
    playing: false,
    perfMode: 'breath30',
    resCap: '1280x800',
    grayTest: false,
  });

  const canvasRef = useRef<HTMLCanvasElement>(null);
  const engineRef = useRef<XisuraSpecimenEngine | null>(null);
  const splitDragRef = useRef(false);

  const dstMeta = SPECIMEN_BY_ID[dstId];
  const srcMeta = SPECIMEN_BY_ID[srcId];

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const engine = new XisuraSpecimenEngine(canvas, initDst, (next) => {
      setStats(next);
      setSrcId(next.srcId);
      setDstId(next.dstId);
      setMorphT(next.morphT);
      setPlaying(next.playing);
    });
    engineRef.current = engine;
    engine.setPerfMode(perfMode);
    engine.setResCap(resCap);
    engine.setPair(initSrc, initDst, false);
    if (params.has('t')) engine.seek(initT, 1.2);
    if (params.get('gray') === '1') engine.setGrayTest(true);

    const onMove = (e: PointerEvent) => {
      const nx = (e.clientX / Math.max(window.innerWidth, 1)) * 2 - 1;
      const ny = -((e.clientY / Math.max(window.innerHeight, 1)) * 2 - 1);
      engine.setPointer(nx, ny);
      if (splitDragRef.current) {
        setSplitPct(Math.max(8, Math.min(92, (e.clientX / Math.max(window.innerWidth, 1)) * 100)));
      }
    };
    const onUp = () => { splitDragRef.current = false; };
    window.addEventListener('pointermove', onMove, { passive: true });
    window.addEventListener('pointerup', onUp);

    return () => {
      window.removeEventListener('pointermove', onMove);
      window.removeEventListener('pointerup', onUp);
      engine.destroy();
      engineRef.current = null;
    };
    // Mount cleanly per viewMode so canvas slot change resets WebGL2 cleanly
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [viewMode]);

  useEffect(() => {
    engineRef.current?.setPerfMode(perfMode);
  }, [perfMode]);

  useEffect(() => {
    engineRef.current?.setResCap(resCap);
  }, [resCap]);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'h' || e.key === 'H') setHudVisible((v) => !v);
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, []);

  // Expose deterministic Playwright automated QA hook
  useEffect(() => {
    window.__BG_STUDIO_TEST__ = {
      ready: () => Boolean(engineRef.current && stats.webglOk),
      setPair: (s, d) => {
        setSrcId(s);
        setDstId(d);
        engineRef.current?.setPair(s, d, false);
      },
      seek: (t, fixedSimTime = 1.2) => {
        setMorphT(t);
        engineRef.current?.seek(t, fixedSimTime);
      },
      setView: (v) => setViewMode(v),
      setGlass: (on) => setShowGlass(on),
      setHud: (on) => setHudVisible(on),
      setGrayTest: (on) => {
        setGrayTest(on);
        engineRef.current?.setGrayTest(on);
      },
      captureStats: () => {
        const s = engineRef.current?.getStats() ?? stats;
        return {
          ...s,
          gray18CenterRgb: s.grayTest ? engineRef.current?.readPixelCenter() : undefined,
        };
      },
    };
    return () => { delete window.__BG_STUDIO_TEST__; };
  }, [stats]);

  const handleSelectPair = useCallback((s: SpecimenId, d: SpecimenId, autoPlay: boolean) => {
    setSrcId(s);
    setDstId(d);
    setGrayTest(false);
    engineRef.current?.setGrayTest(false);
    engineRef.current?.setPair(s, d, autoPlay, 1400);
    if (!autoPlay) engineRef.current?.seek(1.0, 1.2);
  }, []);

  const handleSwap = () => {
    handleSelectPair(dstId, srcId, true);
  };

  const handleScrub = (t: number) => {
    const clamped = Math.max(0, Math.min(1, t));
    setMorphT(clamped);
    engineRef.current?.seek(clamped, 1.2);
  };

  const handleExportDiag = () => {
    const s = engineRef.current?.getStats() ?? stats;
    const blob = new Blob([JSON.stringify(s, null, 2)], { type: 'application/json' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `xisura-bg-v3-diag-${s.srcId}-to-${s.dstId}.json`;
    a.click();
    URL.revokeObjectURL(url);
  };

  const liveCanvas = (
    <canvas
      ref={canvasRef}
      className={viewMode === 'raw' ? 'bgs-canvas-raw' : 'bgs-canvas-live'}
      aria-label="XISURA 三样板 WebGL2 动态背景"
    />
  );

  return (
    <div
      className={`bgs-root ${hudVisible && viewMode !== 'raw' ? '' : 'bgs-hud-hidden'}`}
      style={{ '--bgs-accent': dstMeta.accentHex } as React.CSSProperties}
    >
      {/* ── Main Stage ── */}
      {viewMode === 'side' ? (
        <div className="bgs-stage-side">
          <div className="bgs-side-card">
            <div className="bgs-side-label">
              <span className="bgs-dot" style={{ background: dstMeta.accentHex }} />
              <strong>v3 实时样板 · {dstMeta.label}</strong>
              <small>{dstMeta.subtitle}</small>
            </div>
            {liveCanvas}
          </div>
          <div className="bgs-side-card">
            <div className="bgs-side-label">
              <strong>母版参考</strong>
              <small>{dstMeta.sceneId}/plate-16x10.png</small>
            </div>
            <img className="bgs-side-img" src={dstMeta.platePath} alt={dstMeta.label} />
          </div>
        </div>
      ) : (
        <div className="bgs-stage-full">
          {liveCanvas}
          {viewMode === 'split' && (
            <>
              <img
                className="bgs-split-ref"
                src={dstMeta.platePath}
                alt={dstMeta.label}
                style={{ clipPath: `inset(0 0 0 ${splitPct}%)` }}
              />
              <div className="bgs-split-line" style={{ left: `${splitPct}%` }}>
                <button
                  type="button"
                  className="bgs-split-handle"
                  title="拖动对比实时样板与母版原图"
                  onPointerDown={() => { splitDragRef.current = true; }}
                >
                  ⇄
                </button>
              </div>
            </>
          )}
        </div>
      )}

      {/* ── Exact Production .glass-card Overlay ── */}
      {showGlass && (viewMode === 'full' || viewMode === 'raw') && (
        <div className="bgs-glass-overlay">
          <div className="bgs-prod-glass-card">
            <span className="bgs-glass-title">XISURA 导航预览</span>
            {['主页', '性能', '显卡', '风扇', '灯光', '自动', '设置'].map((item, idx) => (
              <div
                key={item}
                className={idx === 0 ? 'bgs-glass-title' : 'bgs-glass-body'}
                style={{
                  padding: '8px 12px',
                  borderRadius: 10,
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
            <div className="bgs-prod-glass-card">
              <span className="bgs-glass-title">处理器 CPU</span>
              <span className="bgs-glass-num">54 °C</span>
              <span className="bgs-glass-body">凉爽运行 · 主程序真实 blur(32px) saturate(1.45)</span>
              <span className="bgs-glass-muted">参考温度 82°C · 辅文 rgba(203,213,232,0.54)</span>
              <div className="bgs-glass-bar"><i style={{ width: '42%' }} /></div>
            </div>
            <div className="bgs-prod-glass-card">
              <span className="bgs-glass-title">独立显卡 GPU</span>
              <span className="bgs-glass-num">48 °C</span>
              <span className="bgs-glass-body">负载 24% · 功耗 28 W</span>
              <span className="bgs-glass-muted">显存 3.3 / 8.0 GB</span>
              <div className="bgs-glass-bar"><i style={{ width: '28%' }} /></div>
            </div>
          </div>
        </div>
      )}

      {/* ── Compile Error Banner ── */}
      {stats.compileErrors.length > 0 && (
        <div className="bgs-err-banner">
          WebGL2 编译异常：{stats.compileErrors.join(' | ')}
        </div>
      )}

      {/* ── Top HUD ── */}
      <div className="bgs-hud-top">
        <div className="bgs-pill bgs-brand">
          <span className="bgs-dot" style={{ background: dstMeta.accentHex, width: 9, height: 9 }} />
          <strong>XISURA 三样板精修工坊 v3</strong>
          <span>Linear HDR · Dual-Kawase · AgX · 64² 蓝噪</span>
        </div>

        <div className="bgs-pill">
          {(['side', 'split', 'full', 'raw'] as ViewMode[]).map((vm) => (
            <button
              key={vm}
              type="button"
              className={`bgs-btn ${viewMode === vm ? 'active' : ''}`}
              onClick={() => setViewMode(vm)}
            >
              {vm === 'side' ? '并排对比' : vm === 'split' ? '分屏拉帘' : vm === 'full' ? '全屏沉浸' : '原始无UI'}
            </button>
          ))}
          <button
            type="button"
            className={`bgs-btn ${showGlass ? 'active' : ''}`}
            onClick={() => setShowGlass((v) => !v)}
          >
            真实磨砂卡
          </button>
        </div>

        <div className="bgs-pill">
          {(['breath30', 'smooth60', 'freeze'] as SpecimenPerfMode[]).map((m) => (
            <button
              key={m}
              type="button"
              className={`bgs-btn ${perfMode === m ? 'active' : ''}`}
              onClick={() => setPerfMode(m)}
            >
              {m === 'breath30' ? '30fps' : m === 'smooth60' ? '60fps' : '冻结 0%'}
            </button>
          ))}
          {(['1280x800', '960x600'] as SpecimenResCap[]).map((rc) => (
            <button
              key={rc}
              type="button"
              className={`bgs-btn ${resCap === rc ? 'active' : ''}`}
              onClick={() => setResCap(rc)}
            >
              {rc}
            </button>
          ))}
          <button
            type="button"
            className={`bgs-btn ${grayTest ? 'active' : ''}`}
            onClick={() => {
              const next = !grayTest;
              setGrayTest(next);
              engineRef.current?.setGrayTest(next);
            }}
          >
            18% 灰阶
          </button>
          <button type="button" className="bgs-btn" onClick={handleExportDiag}>导出 JSON</button>
          <button type="button" className="bgs-btn" onClick={() => setHudVisible(false)}>隐藏 (H)</button>
        </div>
      </div>

      {/* ── Bottom HUD ── */}
      <div className="bgs-hud-bottom">
        {/* Source / Target + Progress Scrubber */}
        <div className="bgs-pill bgs-morph-bar">
          <div style={{ display: 'flex', alignItems: 'center', gap: 4 }}>
            <span style={{ fontSize: 11, color: 'var(--bgs-text-muted)' }}>源</span>
            {SPECIMENS.map((s) => (
              <button
                key={s.id}
                type="button"
                className={`bgs-btn ${srcId === s.id ? 'active' : ''}`}
                onClick={() => handleSelectPair(s.id, dstId, s.id !== dstId)}
              >
                {s.id}
              </button>
            ))}
          </div>

          <button type="button" className="bgs-btn" onClick={handleSwap} title="互换源与目标">⇄ 互换</button>

          <div style={{ display: 'flex', alignItems: 'center', gap: 4 }}>
            <span style={{ fontSize: 11, color: 'var(--bgs-text-muted)' }}>目标</span>
            {SPECIMENS.map((s) => (
              <button
                key={s.id}
                type="button"
                className={`bgs-btn ${dstId === s.id ? 'active' : ''}`}
                onClick={() => handleSelectPair(srcId, s.id, srcId !== s.id)}
              >
                {s.id}
              </button>
            ))}
          </div>

          <input
            type="range"
            className="bgs-slider"
            min={0}
            max={1000}
            value={Math.round(morphT * 1000)}
            onChange={(e) => handleScrub(Number(e.target.value) / 1000)}
          />
          <input
            type="number"
            className="bgs-num-input"
            step="0.05"
            min="0"
            max="1"
            value={morphT.toFixed(2)}
            onChange={(e) => handleScrub(Number.parseFloat(e.target.value) || 0)}
          />
          <button
            type="button"
            className="bgs-btn primary"
            onClick={() => (playing ? engineRef.current?.pause() : engineRef.current?.play(1400))}
          >
            {playing ? '暂停' : '播放'}
          </button>
          <button
            type="button"
            className="bgs-btn"
            onClick={() => {
              engineRef.current?.seek(0, 1.2);
              engineRef.current?.play(1400);
            }}
          >
            重播
          </button>
        </div>

        {/* 6 Directed Flagship Transitions */}
        <div className="bgs-pill" style={{ gap: 4 }}>
          {DIRECTED_PAIRS.map((pair) => {
            const active = srcId === pair.src && dstId === pair.dst;
            return (
              <button
                key={`${pair.src}-${pair.dst}`}
                type="button"
                className={`bgs-btn ${active ? 'active' : ''}`}
                onClick={() => handleSelectPair(pair.src, pair.dst, true)}
              >
                <span className="bgs-dot" style={{ background: SPECIMEN_BY_ID[pair.dst].accentHex, display: 'inline-block', marginRight: 5 }} />
                {pair.src}→{pair.dst} {pair.title}
              </button>
            );
          })}
        </div>

        {/* Diagnostics Pill */}
        <div className="bgs-diag">
          <span>{srcMeta.id} → {dstMeta.id}</span>
          <span className={stats.compileErrors.length === 0 && stats.glErrors === 0 && stats.webglOk ? 'bgs-ok' : 'bgs-err'}>
            WebGL2 {stats.compileErrors.length === 0 && stats.glErrors === 0 && stats.webglOk ? '0 异常' : `异常(${stats.compileErrors.length}/${stats.glErrors})`}
          </span>
          <span>{stats.hdrFloat ? 'RGBA16F HDR' : 'RGBA8 回退'}</span>
          <span>{stats.width}×{stats.height}</span>
          <span>附件估算: {stats.vramEstimateMiB.toFixed(2)} MiB</span>
          <span>蓝噪: {stats.blueNoiseLoaded ? 'CC0 64²' : 'Fallback'}</span>
          <span>FPS: {stats.fps}</span>
          <span>Draws: {stats.drawCalls}</span>
        </div>
      </div>
    </div>
  );
}
