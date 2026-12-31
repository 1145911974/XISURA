import { BG_SCENES } from './sceneMeta';
import {
  buildFacetSceneData,
  buildFacetStaticBuffers,
  buildParticleSceneData,
  buildRibbonSceneData,
  buildRibbonStaticBuffers,
  FACET_TOTAL_VERTS,
  PARTICLE_COUNT,
  RIBBON_TOTAL_VERTS,
} from './sceneGeometry';
import {
  BLOOM_EXTRACT_FRAG,
  BLUR_FRAG,
  COMPOSITE_ACES_FRAG,
  FACET_FRAG,
  FACET_VERT,
  FULLSCREEN_VERT,
  PARTICLE_FRAG,
  PARTICLE_VERT,
  RIBBON_FRAG,
  RIBBON_VERT,
  VOLUMETRIC_SURFACE_FRAG,
} from './shaders';

export type BgPerfMode = 'breath30' | 'smooth60' | 'freeze';

export interface BgEngineStats {
  webglOk: boolean;
  floatFbo: boolean;
  compileErrors: string[];
  fps: number;
  frameMs: number;
  fromScene: number;
  toScene: number;
  morphT: number;
  morphing: boolean;
  perfMode: BgPerfMode;
}

interface ProgramWrap {
  prog: WebGLProgram;
  uniforms: Record<string, WebGLUniformLocation | null>;
}

interface FboTarget {
  fbo: WebGLFramebuffer;
  tex: WebGLTexture;
  w: number;
  h: number;
}

interface SceneGpuPack {
  facetPos: WebGLBuffer;
  facetNorm: WebGLBuffer;
  facetCol: WebGLBuffer;
  facetMat: WebGLBuffer;
  ribbonPos: WebGLBuffer;
  ribbonNext: WebGLBuffer;
  ribbonCol: WebGLBuffer;
  ribbonWidth: WebGLBuffer;
  partPos: WebGLBuffer;
  partCol: WebGLBuffer;
  partMeta: WebGLBuffer;
}

function clamp(v: number, lo: number, hi: number): number {
  return Math.max(lo, Math.min(hi, v));
}

function mix(a: number, b: number, t: number): number {
  return a + (b - a) * t;
}

export class XisuraBgEngine {
  private canvas: HTMLCanvasElement;
  private gl: WebGL2RenderingContext | null = null;
  private floatFbo = false;
  private compileErrors: string[] = [];

  private pVol: ProgramWrap | null = null;
  private pFacet: ProgramWrap | null = null;
  private pRibbon: ProgramWrap | null = null;
  private pParticle: ProgramWrap | null = null;
  private pBloomExt: ProgramWrap | null = null;
  private pBlur: ProgramWrap | null = null;
  private pComposite: ProgramWrap | null = null;

  private emptyVao: WebGLVertexArrayObject | null = null;
  private facetVao: WebGLVertexArrayObject | null = null;
  private ribbonVao: WebGLVertexArrayObject | null = null;
  private particleVao: WebGLVertexArrayObject | null = null;

  private facetEdgeBuf: WebGLBuffer | null = null;
  private facetSeedBuf: WebGLBuffer | null = null;
  private ribbonSideBuf: WebGLBuffer | null = null;
  private ribbonAlongBuf: WebGLBuffer | null = null;
  private ribbonIdBuf: WebGLBuffer | null = null;
  private scenePacks: SceneGpuPack[] = [];

  private hdrFbo: FboTarget | null = null;
  private bloomFboA: FboTarget | null = null;
  private bloomFboB: FboTarget | null = null;

  private width = 1280;
  private height = 800;
  private dpr = 1;

  private fromScene = 0;
  private toScene = 0;
  private boundFrom = -1;
  private boundTo = -1;
  private morphT = 1.0;
  private morphing = false;
  private morphStartMs = 0;
  private morphDurationMs = 1300;
  private scrubbing = false;

  private perfMode: BgPerfMode = 'breath30';
  private pointerX = 0;
  private pointerY = 0;
  private targetPtrX = 0;
  private targetPtrY = 0;

  private rafId = 0;
  private lastRenderMs = 0;
  private simTime = 0;
  private fpsAccum = 0;
  private fpsFrames = 0;
  private currentFps = 0;
  private lastFrameCostMs = 0;
  private destroyed = false;
  private needsStaticFrame = true;
  private onStats?: (stats: BgEngineStats) => void;
  private lastStatsEmitMs = 0;

  constructor(canvas: HTMLCanvasElement, initialScene = 0, onStats?: (stats: BgEngineStats) => void) {
    this.canvas = canvas;
    this.fromScene = clamp(initialScene, 0, BG_SCENES.length - 1);
    this.toScene = this.fromScene;
    this.onStats = onStats;

    this.handleContextLost = this.handleContextLost.bind(this);
    this.handleContextRestored = this.handleContextRestored.bind(this);
    this.handleVisibility = this.handleVisibility.bind(this);
    this.loop = this.loop.bind(this);

    canvas.addEventListener('webglcontextlost', this.handleContextLost);
    canvas.addEventListener('webglcontextrestored', this.handleContextRestored);
    document.addEventListener('visibilitychange', this.handleVisibility);

    this.init();
    this.startLoop();
  }

  private handleContextLost(e: Event): void {
    e.preventDefault();
    if (this.rafId) {
      cancelAnimationFrame(this.rafId);
      this.rafId = 0;
    }
  }

  private handleContextRestored(): void {
    if (this.destroyed) return;
    this.boundFrom = -1;
    this.boundTo = -1;
    this.scenePacks = [];
    this.init();
    this.needsStaticFrame = true;
    this.startLoop();
  }

  private handleVisibility(): void {
    if (document.hidden) {
      if (this.rafId) {
        cancelAnimationFrame(this.rafId);
        this.rafId = 0;
      }
    } else if (!this.destroyed) {
      this.lastRenderMs = performance.now();
      this.needsStaticFrame = true;
      this.startLoop();
    }
  }

  private init(): void {
    this.compileErrors = [];
    const gl = this.canvas.getContext('webgl2', {
      alpha: false,
      antialias: true,
      depth: false,
      stencil: false,
      powerPreference: 'high-performance',
      preserveDrawingBuffer: true,
    });
    if (!gl) {
      this.compileErrors.push('WebGL2 上下文创建失败');
      this.emitStats(true);
      return;
    }
    this.gl = gl;
    // Prefer RGBA16F + HALF_FLOAT (core WebGL2 linearly filterable & 50% VRAM); fall back to RGBA8
    const floatExt = gl.getExtension('EXT_color_buffer_float');
    this.floatFbo = Boolean(floatExt);
    if (!this.floatFbo) {
      gl.getExtension('EXT_color_buffer_half_float');
    }

    this.pVol = this.createProgram('VolumetricSurface', FULLSCREEN_VERT, VOLUMETRIC_SURFACE_FRAG, [
      'uResolution', 'uTime', 'uMorph', 'uPointer',
      'uVoidA', 'uVoidB', 'uVolA', 'uVolB',
      'uAmbientA', 'uAmbientB', 'uAmbCenterA', 'uAmbCenterB',
    ]);
    this.pFacet = this.createProgram('FacetMesh', FACET_VERT, FACET_FRAG, [
      'uResolution', 'uTime', 'uMorph', 'uPointer',
    ]);
    this.pRibbon = this.createProgram('SilkRibbon', RIBBON_VERT, RIBBON_FRAG, [
      'uResolution', 'uTime', 'uMorph', 'uPointer',
    ]);
    this.pParticle = this.createProgram('Particles', PARTICLE_VERT, PARTICLE_FRAG, [
      'uResolution', 'uDpr', 'uTime', 'uMorph', 'uPointer',
    ]);
    this.pBloomExt = this.createProgram('BloomExtract', FULLSCREEN_VERT, BLOOM_EXTRACT_FRAG, [
      'uScene', 'uThreshold',
    ]);
    this.pBlur = this.createProgram('GaussianBlur', FULLSCREEN_VERT, BLUR_FRAG, [
      'uTex', 'uDir',
    ]);
    this.pComposite = this.createProgram('CompositeACES', FULLSCREEN_VERT, COMPOSITE_ACES_FRAG, [
      'uScene', 'uBloom', 'uBloomStrength', 'uExposure',
    ]);

    this.emptyVao = gl.createVertexArray();

    // Shared static VAOs & buffers
    const fStatic = buildFacetStaticBuffers();
    this.facetEdgeBuf = this.makeBuffer(fStatic.edge);
    this.facetSeedBuf = this.makeBuffer(fStatic.seed);
    this.facetVao = gl.createVertexArray();
    gl.bindVertexArray(this.facetVao);
    this.bindAttrib(0, this.facetEdgeBuf, 1);
    this.bindAttrib(1, this.facetSeedBuf, 1);

    const rStatic = buildRibbonStaticBuffers();
    this.ribbonSideBuf = this.makeBuffer(rStatic.side);
    this.ribbonAlongBuf = this.makeBuffer(rStatic.along);
    this.ribbonIdBuf = this.makeBuffer(rStatic.strandId);
    this.ribbonVao = gl.createVertexArray();
    gl.bindVertexArray(this.ribbonVao);
    this.bindAttrib(0, this.ribbonSideBuf, 1);
    this.bindAttrib(1, this.ribbonAlongBuf, 1);
    this.bindAttrib(2, this.ribbonIdBuf, 1);

    this.particleVao = gl.createVertexArray();
    gl.bindVertexArray(null);

    // Pre-build & upload all 9 scene geometry packs ONCE
    this.scenePacks = [];
    for (let s = 0; s < BG_SCENES.length; s++) {
      const f = buildFacetSceneData(s);
      const r = buildRibbonSceneData(s);
      const p = buildParticleSceneData(s);
      this.scenePacks.push({
        facetPos: this.makeBuffer(f.pos),
        facetNorm: this.makeBuffer(f.norm),
        facetCol: this.makeBuffer(f.col),
        facetMat: this.makeBuffer(f.mat),
        ribbonPos: this.makeBuffer(r.pos),
        ribbonNext: this.makeBuffer(r.next),
        ribbonCol: this.makeBuffer(r.col),
        ribbonWidth: this.makeBuffer(r.width),
        partPos: this.makeBuffer(p.pos),
        partCol: this.makeBuffer(p.col),
        partMeta: this.makeBuffer(p.meta),
      });
    }

    this.bindScenePair(this.fromScene, this.toScene);
    this.resize(this.canvas.clientWidth || 1280, this.canvas.clientHeight || 800);
    this.needsStaticFrame = true;
    this.emitStats(true);
  }

  private compileShader(label: string, type: number, src: string): WebGLShader | null {
    const gl = this.gl!;
    const sh = gl.createShader(type);
    if (!sh) return null;
    gl.shaderSource(sh, src);
    gl.compileShader(sh);
    if (!gl.getShaderParameter(sh, gl.COMPILE_STATUS)) {
      const log = gl.getShaderInfoLog(sh) || 'unknown compile error';
      this.compileErrors.push(`[${label}] ${log.trim()}`);
      gl.deleteShader(sh);
      return null;
    }
    return sh;
  }

  private createProgram(label: string, vSrc: string, fSrc: string, uniformNames: string[]): ProgramWrap | null {
    const gl = this.gl!;
    const vs = this.compileShader(`${label}:VS`, gl.VERTEX_SHADER, vSrc);
    const fs = this.compileShader(`${label}:FS`, gl.FRAGMENT_SHADER, fSrc);
    if (!vs || !fs) return null;
    const prog = gl.createProgram();
    if (!prog) return null;
    gl.attachShader(prog, vs);
    gl.attachShader(prog, fs);
    gl.linkProgram(prog);
    gl.deleteShader(vs);
    gl.deleteShader(fs);
    if (!gl.getProgramParameter(prog, gl.LINK_STATUS)) {
      const log = gl.getProgramInfoLog(prog) || 'unknown link error';
      this.compileErrors.push(`[${label}:LINK] ${log.trim()}`);
      gl.deleteProgram(prog);
      return null;
    }
    const uniforms: Record<string, WebGLUniformLocation | null> = {};
    for (const u of uniformNames) {
      uniforms[u] = gl.getUniformLocation(prog, u);
    }
    return { prog, uniforms };
  }

  private makeBuffer(data: Float32Array): WebGLBuffer {
    const gl = this.gl!;
    const buf = gl.createBuffer()!;
    gl.bindBuffer(gl.ARRAY_BUFFER, buf);
    gl.bufferData(gl.ARRAY_BUFFER, data, gl.STATIC_DRAW);
    return buf;
  }

  private bindAttrib(loc: number, buf: WebGLBuffer, size: number): void {
    const gl = this.gl!;
    gl.bindBuffer(gl.ARRAY_BUFFER, buf);
    gl.enableVertexAttribArray(loc);
    gl.vertexAttribPointer(loc, size, gl.FLOAT, false, 0, 0);
  }

  private bindScenePair(aIdx: number, bIdx: number): void {
    const gl = this.gl;
    if (!gl || this.scenePacks.length < BG_SCENES.length) return;
    if (aIdx === this.boundFrom && bIdx === this.boundTo) return;
    const pA = this.scenePacks[aIdx];
    const pB = this.scenePacks[bIdx];

    gl.bindVertexArray(this.facetVao);
    this.bindAttrib(2, pA.facetPos, 3);
    this.bindAttrib(3, pA.facetNorm, 3);
    this.bindAttrib(4, pA.facetCol, 4);
    this.bindAttrib(5, pA.facetMat, 4);
    this.bindAttrib(6, pB.facetPos, 3);
    this.bindAttrib(7, pB.facetNorm, 3);
    this.bindAttrib(8, pB.facetCol, 4);
    this.bindAttrib(9, pB.facetMat, 4);

    gl.bindVertexArray(this.ribbonVao);
    this.bindAttrib(3, pA.ribbonPos, 3);
    this.bindAttrib(4, pA.ribbonNext, 3);
    this.bindAttrib(5, pA.ribbonCol, 4);
    this.bindAttrib(6, pA.ribbonWidth, 1);
    this.bindAttrib(7, pB.ribbonPos, 3);
    this.bindAttrib(8, pB.ribbonNext, 3);
    this.bindAttrib(9, pB.ribbonCol, 4);
    this.bindAttrib(10, pB.ribbonWidth, 1);

    gl.bindVertexArray(this.particleVao);
    this.bindAttrib(0, pA.partPos, 3);
    this.bindAttrib(1, pA.partCol, 3);
    this.bindAttrib(2, pA.partMeta, 4);
    this.bindAttrib(3, pB.partPos, 3);
    this.bindAttrib(4, pB.partCol, 3);
    this.bindAttrib(5, pB.partMeta, 4);

    gl.bindVertexArray(null);
    this.boundFrom = aIdx;
    this.boundTo = bIdx;
  }

  private createFbo(w: number, h: number): FboTarget {
    const gl = this.gl!;
    const tryAlloc = (useFloat: boolean): FboTarget => {
      const tex = gl.createTexture()!;
      gl.bindTexture(gl.TEXTURE_2D, tex);
      const internalFmt = useFloat ? gl.RGBA16F : gl.RGBA8;
      const type = useFloat ? gl.HALF_FLOAT : gl.UNSIGNED_BYTE;
      gl.texImage2D(gl.TEXTURE_2D, 0, internalFmt, w, h, 0, gl.RGBA, type, null);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);

      const fbo = gl.createFramebuffer()!;
      gl.bindFramebuffer(gl.FRAMEBUFFER, fbo);
      gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, tex, 0);
      return { fbo, tex, w, h };
    };

    let target = tryAlloc(this.floatFbo);
    if (this.floatFbo && gl.checkFramebufferStatus(gl.FRAMEBUFFER) !== gl.FRAMEBUFFER_COMPLETE) {
      this.deleteFbo(target);
      this.floatFbo = false;
      target = tryAlloc(false);
    }
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    return target;
  }

  private deleteFbo(t: FboTarget | null): void {
    if (!t || !this.gl) return;
    this.gl.deleteTexture(t.tex);
    this.gl.deleteFramebuffer(t.fbo);
  }

  public resize(cssW: number, cssH: number): void {
    if (!this.gl) return;
    this.dpr = Math.min(window.devicePixelRatio || 1, 2);
    const w = Math.max(64, Math.floor(cssW * this.dpr));
    const h = Math.max(64, Math.floor(cssH * this.dpr));
    if (w === this.width && h === this.height && this.hdrFbo) return;

    this.width = w;
    this.height = h;
    this.canvas.width = w;
    this.canvas.height = h;

    this.deleteFbo(this.hdrFbo);
    this.deleteFbo(this.bloomFboA);
    this.deleteFbo(this.bloomFboB);

    this.hdrFbo = this.createFbo(w, h);
    const bw = Math.max(32, Math.floor(w * 0.5));
    const bh = Math.max(32, Math.floor(h * 0.5));
    this.bloomFboA = this.createFbo(bw, bh);
    this.bloomFboB = this.createFbo(bw, bh);
    this.needsStaticFrame = true;
  }

  public setScene(targetIndex: number, durationMs = 1300): void {
    const next = clamp(targetIndex, 0, BG_SCENES.length - 1);
    if (next === this.toScene && !this.scrubbing && this.morphT >= 0.999) return;
    this.scrubbing = false;
    this.fromScene = this.morphT >= 0.99 ? this.toScene : this.fromScene;
    this.toScene = next;
    this.morphDurationMs = Math.max(250, durationMs);
    this.morphStartMs = performance.now();
    this.morphT = 0;
    this.morphing = true;
    this.bindScenePair(this.fromScene, this.toScene);
    this.needsStaticFrame = true;
    this.emitStats(true);
  }

  public replayMorph(durationMs?: number): void {
    this.scrubbing = false;
    if (durationMs != null) this.morphDurationMs = Math.max(250, durationMs);
    this.morphStartMs = performance.now();
    this.morphT = 0;
    this.morphing = true;
    this.bindScenePair(this.fromScene, this.toScene);
    this.needsStaticFrame = true;
    this.emitStats(true);
  }

  public setScrub(fromIndex: number, toIndex: number, t: number): void {
    this.fromScene = clamp(fromIndex, 0, BG_SCENES.length - 1);
    this.toScene = clamp(toIndex, 0, BG_SCENES.length - 1);
    this.morphT = clamp(t, 0, 1);
    this.morphing = false;
    this.scrubbing = true;
    this.bindScenePair(this.fromScene, this.toScene);
    this.needsStaticFrame = true;
    this.emitStats(true);
  }

  public setPerfMode(mode: BgPerfMode): void {
    this.perfMode = mode;
    this.needsStaticFrame = true;
    this.emitStats(true);
  }

  public setPointer(nx: number, ny: number): void {
    this.targetPtrX = clamp(nx, -1, 1);
    this.targetPtrY = clamp(ny, -1, 1);
    if (this.perfMode === 'freeze') this.needsStaticFrame = true;
  }

  public renderOnce(): void {
    this.renderFrame(performance.now());
  }

  public getStats(): BgEngineStats {
    return {
      webglOk: Boolean(this.gl) && this.compileErrors.length === 0,
      floatFbo: this.floatFbo,
      compileErrors: [...this.compileErrors],
      fps: this.currentFps,
      frameMs: this.lastFrameCostMs,
      fromScene: this.fromScene,
      toScene: this.toScene,
      morphT: this.morphT,
      morphing: this.morphing,
      perfMode: this.perfMode,
    };
  }

  private emitStats(force = false): void {
    if (!this.onStats) return;
    const now = performance.now();
    if (!force && now - this.lastStatsEmitMs < 240) return;
    this.lastStatsEmitMs = now;
    this.onStats(this.getStats());
  }

  private startLoop(): void {
    if (this.rafId || this.destroyed) return;
    this.rafId = requestAnimationFrame(this.loop);
  }

  private loop(nowMs: number): void {
    if (this.destroyed || document.hidden) {
      this.rafId = 0;
      return;
    }
    this.rafId = requestAnimationFrame(this.loop);

    // Update morph timeline
    if (this.morphing) {
      this.morphT = clamp((nowMs - this.morphStartMs) / this.morphDurationMs, 0, 1);
      if (this.morphT >= 1) {
        this.morphT = 1;
        this.morphing = false;
        this.needsStaticFrame = true;
        this.emitStats(true);
      }
    }

    // Adaptive FPS Governor: 60fps during transitions or smooth60; 30fps calm breathing; 0fps when frozen & idle
    const targetInterval = this.morphing || this.perfMode === 'smooth60' ? 14 : this.perfMode === 'breath30' ? 32 : Infinity;
    const elapsed = nowMs - this.lastRenderMs;
    if (!this.needsStaticFrame && elapsed < targetInterval) {
      return;
    }

    const dtSec = Math.min(elapsed / 1000, 0.1);
    if (this.perfMode !== 'freeze' || this.morphing) {
      this.simTime += dtSec > 0 ? dtSec : 0.016;
    }
    this.pointerX += (this.targetPtrX - this.pointerX) * 0.12;
    this.pointerY += (this.targetPtrY - this.pointerY) * 0.12;

    const t0 = performance.now();
    this.renderFrame(nowMs);
    this.lastFrameCostMs = Math.round((performance.now() - t0) * 100) / 100;
    this.lastRenderMs = nowMs;
    this.needsStaticFrame = false;

    this.fpsAccum += Math.max(1, elapsed);
    this.fpsFrames += 1;
    if (this.fpsAccum >= 500) {
      this.currentFps = Math.round((this.fpsFrames * 1000) / this.fpsAccum);
      this.fpsAccum = 0;
      this.fpsFrames = 0;
    }
    this.emitStats(false);
  }

  private renderFrame(_nowMs: number): void {
    const gl = this.gl;
    if (!gl || !this.hdrFbo || !this.bloomFboA || !this.bloomFboB) return;
    if (!this.pVol || !this.pFacet || !this.pRibbon || !this.pParticle || !this.pBloomExt || !this.pBlur || !this.pComposite) {
      return;
    }

    const metaA = BG_SCENES[this.fromScene];
    const metaB = BG_SCENES[this.toScene];
    const e = this.morphT * this.morphT * (3 - 2 * this.morphT);

    // 1. Render all 4 unified layers into HDR offscreen FBO
    gl.bindFramebuffer(gl.FRAMEBUFFER, this.hdrFbo.fbo);
    gl.viewport(0, 0, this.hdrFbo.w, this.hdrFbo.h);
    gl.disable(gl.BLEND);

    // Layer 1: Volumetric & Analytical-Normal Surface Pass
    gl.useProgram(this.pVol.prog);
    gl.uniform2f(this.pVol.uniforms.uResolution, this.hdrFbo.w, this.hdrFbo.h);
    gl.uniform1f(this.pVol.uniforms.uTime, this.simTime);
    gl.uniform1f(this.pVol.uniforms.uMorph, this.morphT);
    gl.uniform2f(this.pVol.uniforms.uPointer, this.pointerX, this.pointerY);
    gl.uniform3f(this.pVol.uniforms.uVoidA, metaA.voidRgb[0], metaA.voidRgb[1], metaA.voidRgb[2]);
    gl.uniform3f(this.pVol.uniforms.uVoidB, metaB.voidRgb[0], metaB.voidRgb[1], metaB.voidRgb[2]);
    gl.uniform4f(this.pVol.uniforms.uVolA, metaA.volWeights[0], metaA.volWeights[1], metaA.volWeights[2], metaA.volWeights[3]);
    gl.uniform4f(this.pVol.uniforms.uVolB, metaB.volWeights[0], metaB.volWeights[1], metaB.volWeights[2], metaB.volWeights[3]);
    gl.uniform3f(this.pVol.uniforms.uAmbientA, metaA.ambientRgb[0], metaA.ambientRgb[1], metaA.ambientRgb[2]);
    gl.uniform3f(this.pVol.uniforms.uAmbientB, metaB.ambientRgb[0], metaB.ambientRgb[1], metaB.ambientRgb[2]);
    gl.uniform2f(this.pVol.uniforms.uAmbCenterA, metaA.ambientCenter[0], metaA.ambientCenter[1]);
    gl.uniform2f(this.pVol.uniforms.uAmbCenterB, metaB.ambientCenter[0], metaB.ambientCenter[1]);
    gl.bindVertexArray(this.emptyVao);
    gl.drawArrays(gl.TRIANGLES, 0, 3);

    // Layer 2: Faceted 3D Mesh Pool (alpha blend for obsidian glass & architectural slabs)
    gl.enable(gl.BLEND);
    gl.blendFunc(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA);
    gl.useProgram(this.pFacet.prog);
    gl.uniform2f(this.pFacet.uniforms.uResolution, this.hdrFbo.w, this.hdrFbo.h);
    gl.uniform1f(this.pFacet.uniforms.uTime, this.simTime);
    gl.uniform1f(this.pFacet.uniforms.uMorph, this.morphT);
    gl.uniform2f(this.pFacet.uniforms.uPointer, this.pointerX, this.pointerY);
    gl.bindVertexArray(this.facetVao);
    gl.drawArrays(gl.TRIANGLES, 0, FACET_TOTAL_VERTS);

    // Layer 3: Continuous Anti-Aliased Silk Ribbons (premultiplied additive)
    gl.blendFunc(gl.ONE, gl.ONE);
    gl.useProgram(this.pRibbon.prog);
    gl.uniform2f(this.pRibbon.uniforms.uResolution, this.hdrFbo.w, this.hdrFbo.h);
    gl.uniform1f(this.pRibbon.uniforms.uTime, this.simTime);
    gl.uniform1f(this.pRibbon.uniforms.uMorph, this.morphT);
    gl.uniform2f(this.pRibbon.uniforms.uPointer, this.pointerX, this.pointerY);
    gl.bindVertexArray(this.ribbonVao);
    gl.drawArrays(gl.TRIANGLES, 0, RIBBON_TOTAL_VERTS);

    // Layer 4: 16,384 Persistent Micro-Particles & 4-Point Diffraction Star Flares
    gl.useProgram(this.pParticle.prog);
    gl.uniform2f(this.pParticle.uniforms.uResolution, this.hdrFbo.w, this.hdrFbo.h);
    gl.uniform1f(this.pParticle.uniforms.uDpr, this.dpr);
    gl.uniform1f(this.pParticle.uniforms.uTime, this.simTime);
    gl.uniform1f(this.pParticle.uniforms.uMorph, this.morphT);
    gl.uniform2f(this.pParticle.uniforms.uPointer, this.pointerX, this.pointerY);
    gl.bindVertexArray(this.particleVao);
    gl.drawArrays(gl.POINTS, 0, PARTICLE_COUNT);

    // 2. Bloom extract pass (half-res)
    gl.disable(gl.BLEND);
    gl.bindVertexArray(this.emptyVao);
    gl.bindFramebuffer(gl.FRAMEBUFFER, this.bloomFboA.fbo);
    gl.viewport(0, 0, this.bloomFboA.w, this.bloomFboA.h);
    gl.useProgram(this.pBloomExt.prog);
    gl.activeTexture(gl.TEXTURE0);
    gl.bindTexture(gl.TEXTURE_2D, this.hdrFbo.tex);
    gl.uniform1i(this.pBloomExt.uniforms.uScene, 0);
    gl.uniform1f(this.pBloomExt.uniforms.uThreshold, 0.56);
    gl.drawArrays(gl.TRIANGLES, 0, 3);

    // 3. Two-pass separable Gaussian blur (wide cinematic halo without muddying shadows)
    gl.useProgram(this.pBlur.prog);
    gl.uniform1i(this.pBlur.uniforms.uTex, 0);
    const invW = 1.0 / this.bloomFboA.w;
    const invH = 1.0 / this.bloomFboA.h;
    for (let pass = 0; pass < 2; pass++) {
      const spread = pass === 0 ? 1.35 : 2.85;
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.bloomFboB.fbo);
      gl.bindTexture(gl.TEXTURE_2D, this.bloomFboA.tex);
      gl.uniform2f(this.pBlur.uniforms.uDir, invW * spread, 0);
      gl.drawArrays(gl.TRIANGLES, 0, 3);

      gl.bindFramebuffer(gl.FRAMEBUFFER, this.bloomFboA.fbo);
      gl.bindTexture(gl.TEXTURE_2D, this.bloomFboB.tex);
      gl.uniform2f(this.pBlur.uniforms.uDir, 0, invH * spread);
      gl.drawArrays(gl.TRIANGLES, 0, 3);
    }

    // 4. Composite HDR + Bloom + ACES Filmic Tonemap + Anti-Banding Dither to screen
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    gl.viewport(0, 0, this.width, this.height);
    gl.useProgram(this.pComposite.prog);
    gl.activeTexture(gl.TEXTURE0);
    gl.bindTexture(gl.TEXTURE_2D, this.hdrFbo.tex);
    gl.uniform1i(this.pComposite.uniforms.uScene, 0);
    gl.activeTexture(gl.TEXTURE1);
    gl.bindTexture(gl.TEXTURE_2D, this.bloomFboA.tex);
    gl.uniform1i(this.pComposite.uniforms.uBloom, 1);
    gl.uniform1f(this.pComposite.uniforms.uBloomStrength, mix(metaA.bloomStrength, metaB.bloomStrength, e));
    gl.uniform1f(this.pComposite.uniforms.uExposure, mix(metaA.exposure, metaB.exposure, e));
    gl.drawArrays(gl.TRIANGLES, 0, 3);
  }

  public destroy(): void {
    this.destroyed = true;
    if (this.rafId) {
      cancelAnimationFrame(this.rafId);
      this.rafId = 0;
    }
    this.canvas.removeEventListener('webglcontextlost', this.handleContextLost);
    this.canvas.removeEventListener('webglcontextrestored', this.handleContextRestored);
    document.removeEventListener('visibilitychange', this.handleVisibility);

    const gl = this.gl;
    if (!gl) return;
    this.deleteFbo(this.hdrFbo);
    this.deleteFbo(this.bloomFboA);
    this.deleteFbo(this.bloomFboB);
    for (const p of this.scenePacks) {
      gl.deleteBuffer(p.facetPos); gl.deleteBuffer(p.facetNorm); gl.deleteBuffer(p.facetCol); gl.deleteBuffer(p.facetMat);
      gl.deleteBuffer(p.ribbonPos); gl.deleteBuffer(p.ribbonNext); gl.deleteBuffer(p.ribbonCol); gl.deleteBuffer(p.ribbonWidth);
      gl.deleteBuffer(p.partPos); gl.deleteBuffer(p.partCol); gl.deleteBuffer(p.partMeta);
    }
    for (const buf of [this.facetEdgeBuf, this.facetSeedBuf, this.ribbonSideBuf, this.ribbonAlongBuf, this.ribbonIdBuf]) {
      if (buf) gl.deleteBuffer(buf);
    }
    for (const vao of [this.emptyVao, this.facetVao, this.ribbonVao, this.particleVao]) {
      if (vao) gl.deleteVertexArray(vao);
    }
    for (const pr of [this.pVol, this.pFacet, this.pRibbon, this.pParticle, this.pBloomExt, this.pBlur, this.pComposite]) {
      if (pr) gl.deleteProgram(pr.prog);
    }
    this.gl = null;
  }
}
