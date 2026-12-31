import { useEffect, useRef } from 'react';
import { findSceneIndexById } from './sceneMeta';
import { XisuraBgEngine, type BgPerfMode } from './XisuraBgEngine';

interface ProceduralBackgroundProps {
  sceneId: string;
  perfMode?: BgPerfMode;
  durationMs?: number;
  className?: string;
}

/**
 * Drop-in React wrapper around XisuraBgEngine (for Phase 2 replacement inside BackgroundLayer.tsx).
 * Currently only used inside BG Studio v2 until user approves replacing static ModeScenes.
 */
export function ProceduralBackground({
  sceneId,
  perfMode = 'breath30',
  durationMs = 1300,
  className,
}: ProceduralBackgroundProps) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const engineRef = useRef<XisuraBgEngine | null>(null);
  const initialIndexRef = useRef(findSceneIndexById(sceneId));

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const engine = new XisuraBgEngine(canvas, initialIndexRef.current);
    engineRef.current = engine;

    const ro = new ResizeObserver(() => {
      engine.resize(canvas.clientWidth || window.innerWidth, canvas.clientHeight || window.innerHeight);
    });
    ro.observe(canvas);

    const onMove = (e: PointerEvent) => {
      const nx = (e.clientX / Math.max(window.innerWidth, 1)) * 2 - 1;
      const ny = -((e.clientY / Math.max(window.innerHeight, 1)) * 2 - 1);
      engine.setPointer(nx, ny);
    };
    window.addEventListener('pointermove', onMove, { passive: true });

    return () => {
      window.removeEventListener('pointermove', onMove);
      ro.disconnect();
      engine.destroy();
      engineRef.current = null;
    };
  }, []);

  useEffect(() => {
    engineRef.current?.setScene(findSceneIndexById(sceneId), durationMs);
  }, [sceneId, durationMs]);

  useEffect(() => {
    engineRef.current?.setPerfMode(perfMode);
  }, [perfMode]);

  return (
    <canvas
      ref={canvasRef}
      className={className}
      aria-hidden="true"
      style={{
        position: 'absolute',
        inset: 0,
        width: '100%',
        height: '100%',
        display: 'block',
      }}
    />
  );
}
