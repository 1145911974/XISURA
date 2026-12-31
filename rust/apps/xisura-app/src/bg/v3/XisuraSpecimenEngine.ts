import { createMicroTextures, type MicroTexturePack } from './microTextures';
import {
  ANCHOR_COUNT,
  buildAnchorPack,
  buildCausticGridUvs,
  CAUSTIC_TOTAL_VERTS,
} from './specimenGeometry';
import { SPECIMEN_BY_ID, SPECIMENS, type SpecimenId } from './specimenMeta';
import {
  ANCHOR_V3_FRAG,
  ANCHOR_V3_VERT,
  CAUSTICS_V3_FRAG,
  CAUSTICS_V3_VERT,
  COMPOSITE_AGX_FRAG,
  DK_DOWNSAMPLE_FRAG,
  DK_EXTRACT_FRAG,
  DK_UPSAMPLE_FRAG,
  FULLSCREEN_V3_VERT,
  REFRACT_BACKPLATE_FRAG,
  UNIFIED_SURFACE_V3_FRAG,
} from './shadersV3';

export type SpecimenPerfMode = 'breath30' | 'smooth60' | 'freeze';
export type SpecimenResCap = '1280x800' | '960x600';

export interface SpecimenEngineStats {
  webglOk: boolean;
  renderer: string;
  hdrFloat: boolean;
  blueNoiseLoaded: boolean;
  compileErrors: string[];
  glErrors: number;
  width: number;
  height: number;
  fps: number;
  frameMs: number;
  drawCalls: number;
  vramEstimateMiB: number;
  textureBytes: number;
  srcId: SpecimenId;
  dstId: SpecimenId;
  morphT: number;
  playing: boolean;
  perfMode: SpecimenPerfMode;
  resCap: SpecimenResCap;
  grayTest: boolean;
}

interface ProgramWrap {
  prog: WebGLProgram;
  u: Record<string, WebGLUniformLocation | null>;
}

interface Fbo {
  fbo: WebGLFramebuffer;
  tex: WebGLTexture;
  w: number;
  h: number;
}

interface AnchorGpu {
  pos: WebGLBuffer;
  vel: WebGLBuffer;
  meta: WebGLBuffer;
}

// ── Minimal Oklab Hue-Locked Chroma Interpolation (prevents muddy grey/brown mid-morph!) ──
function rgbToOklab(c: [number, number, number]): [number, number, number] {
  const l = Math.cbrt(0.4122214708 * c[0] + 0.5363325363 * c[1] + 0.0514459929 * c[2]);
  const m = Math.cbrt(0.2119034982 * c[0] + 0.6806995451 * c[1] + 0.1073969566 * c[2]);
  const s = Math.cbrt(0.0883024619 * c[0] + 0.2817188376 * c[1] + 0.6299787005 * c[2]);
  return [
    0.2104542553 * l + 0.793617785 * m - 0.0040720468 * s,
    1.9779984951 * l - 2.428592205 * m + 0.4505937099 * s,
    0.0259040371 * l + 0.7827717662 * m - 0.808675766 * s,
  ];
}

function oklabToRgb(lab: [number, number, number]): [number, number, number] {
  const l = lab[0] + 0.3963377774 * lab[1] + 0.2158037573 * lab[2];
  const m = lab[0] - 0.1055613458 * lab[1] - 0.0638541728 * lab[2];
  const s = lab[0] - 0.0894841775 * lab[1] - 1.291485548 * lab[2];
  const l3 = l * l * l;
  const m3 = m * m * m;
  const s3 = s * s * s;
  return [
    Math.max(0, 4.0767416621 * l3 - 3.3077115913 * m3 + 0.2309699292 * s3),
    Math.max(0, -1.2684380046 * l3 + 2.6097574011 * m3 - 0.3413193965 * s3),
    Math.max(0, -0.0041960863 * l3 - 0.7034186147 * m3 + 1.707614701 * s3),
  ];
}

function mixLightOklab(
  srcId: SpecimenId,
  dstId: SpecimenId,
  t: number,
): [number, number, number] {
  const a = SPECIMEN_BY_ID[srcId];
  const b = SPECIMEN_BY_ID[dstId];
  const la = rgbToOklab(a.keyLightColor);
  const lb = rgbToOklab(b.keyLightColor);

  const ca = Math.hypot(la[1], la[2]);
  const cb = Math.hypot(lb[1], lb[2]);
  const ha = Math.atan2(la[2], la[1]);
  const hb = Math.atan2(lb[2], lb[1]);

  let targetH = ha;
  if (a.isAchromatic && !b.isAchromatic) {
    targetH = hb; // Lock hue to chromatic destination!
  } else if (!a.isAchromatic && b.isAchromatic) {
    targetH = ha; // Lock hue to chromatic source!
  } else {
    let dh = hb - ha;
    if (dh > Math.PI) dh -= Math.PI * 2;
    if (dh < -Math.PI) dh += Math.PI * 2;
    targetH = ha + dh * t;
  }
  const L = la[0] + (lb[0] - la[0]) * t;
  const C = ca + (cb - ca) * t;
  return oklabToRgb([L, C * Math.cos(targetH), C * Math.sin(targetH)]);
}

function sCurve5(x: number): number {
  const u = Math.max(0, Math.min(1, x));
  return u * u * u * (u * (u * 6 - 15) + 10);
}

function clamp(v: number, lo: number, hi: number): number {
  return Math.max(lo, Math.min(hi, v));
}

export class XisuraSpecimenEngine {
  private canvas: HTMLCanvasElement;
  private gl: WebGL2RenderingContext | null = null;
  private rendererName = 'unknown';
  private hdrFloat = false;
  private compileErrors: string[] = [];
  private glErrorCount = 0;

  private micro: MicroTexturePack | null = null;
  private pCaustics: ProgramWrap | null = null;
  private pRefractBg: ProgramWrap | null = null;
  private pSurface: ProgramWrap | null = null;
  private pAnchor: ProgramWrap | null = null;
  private pExtract: ProgramWrap | null = null;
  private pDown: ProgramWrap | null = null;
  private pUp: ProgramWrap | null = null;
  private pComposite: ProgramWrap | null = null;

  private emptyVao: WebGLVertexArrayObject | null = null;
  private causticVao: WebGLVertexArrayObject | null = null;
  private causticUvBuf: WebGLBuffer | null = null;
  private anchorVao: WebGLVertexArrayObject | null = null;
  private anchors: AnchorGpu[] = [];

  private hdrFbo: Fbo | null = null;
  private causticsFbo: Fbo | null = null;
  private refractFbo: Fbo | null = null;
  private bloomDown: Fbo[] = [];
  private bloomUp: Fbo[] = [];

  private resCap: SpecimenResCap = '1280x800';
  private width = 1280;
  private height = 800;
  private dpr = 1;

  private srcId: SpecimenId = '6B';
  private dstId: SpecimenId = '6B';
  private boundSrcIdx = -1;
  private boundDstIdx = -1;
  private morphT = 1.0;
  private playing = false;
  private durationMs = 1400;
  private playStartMs = 0;
  private fixedClock = false;

  private perfMode: SpecimenPerfMode = 'breath30';
  private grayTest = false;
  private simTime = 1.2; // deterministic pleasing non-zero start
  private ptrX = 0;
  private ptrY = 0;
  private tgtPtrX = 0;
  private tgtPtrY = 0;

  private rafId = 0;
  private lastRenderMs = 0;
  private fpsAccum = 0;
  private fpsFrames = 0;
  private fps = 0;
  private frameMs = 0;
  private drawCalls = 0;
  private dirty = true;
  private destroyed = false;
  private freezeSnap: HTMLCanvasElement | null = null;
  private onStats?: (s: SpecimenEngineStats) => void;
  private lastEmitMs = 0;

  constructor(
    canvas: HTMLCanvasElement,
    initialId: SpecimenId = '6B',
    onStats?: (s: SpecimenEngineStats) => void,
  ) {
    this.canvas = canvas;
    this.srcId = initialId;
    this.dstId = initialId;
    this.onStats = onStats;

    this.onContextLost = this.onContextLost.bind(this);
    this.onContextRestored = this.onContextRestored.bind(this);
    this.onVisibility = this.onVisibility.bind(this);
    this.loop = this.loop.bind(this);

    canvas.addEventListener('webglcontextlost', this.onContextLost);
    canvas.addEventListener('webglcontextrestored', this.onContextRestored);
    document.addEventListener('visibilitychange', this.onVisibility);

    this.init();
    this.startLoop();
  }

  private onContextLost(e: Event): void {
    e.preventDefault();
    if (this.rafId) { cancelAnimationFrame(this.rafId); this.rafId = 0; }
  }

  private onContextRestored(): void {
    if (this.destroyed) return;
    this.boundSrcIdx = -1;
    this.boundDstIdx = -1;
    this.init();
    this.dirty = true;
    this.startLoop();
  }

  private onVisibility(): void {
    if (document.hidden) {
      if (this.rafId) { cancelAnimationFrame(this.rafId); this.rafId = 0; }
    } else if (!this.destroyed && this.perfMode !== 'freeze') {
      this.lastRenderMs = performance.now();
      this.dirty = true;
      this.startLoop();
    }
  }

  private init(): void {
    this.compileErrors = [];
    this.glErrorCount = 0;
    const gl = this.canvas.getContext('webgl2', {
      alpha: false,
      antialias: false, // HDR FBO + crisp shader bevels (no MSAA waste)
      depth: false,
      stencil: false,
      powerPreference: 'high-performance',
      preserveDrawingBuffer: false,
    });
    if (!gl) {
      this.compileErrors.push('WebGL2 上下文不可用');
      this.emitStats(true);
      return;
    }
    this.gl = gl;
    const dbg = gl.getExtension('WEBGL_debug_renderer_info');
    this.rendererName = dbg
      ? String(gl.getParameter(dbg.UNMASKED_RENDERER_WEBGL))
      : String(gl.getParameter(gl.RENDERER));

    this.hdrFloat = Boolean(gl.getExtension('EXT_color_buffer_float'));
    this.micro = createMicroTextures(gl, () => {
      this.dirty = true;
      this.emitStats(true);
    });

    this.pCaustics = this.createProgram('CausticsSplat', CAUSTICS_V3_VERT, CAUSTICS_V3_FRAG, [
      'uResolution', 'uTime', 'uJadeWeight', 'uPointer',
    ]);
    this.pRefractBg = this.createProgram('RefractBackplate', FULLSCREEN_V3_VERT, REFRACT_BACKPLATE_FRAG, [
      'uResolution', 'uTime', 'uW3B', 'uW7C', 'uW6B', 'uPointer',
    ]);
    this.pSurface = this.createProgram('UnifiedSurface', FULLSCREEN_V3_VERT, UNIFIED_SURFACE_V3_FRAG, [
      'uResolution', 'uTime', 'uMorphT', 'uWeights', 'uLightColor', 'uPointer', 'uLoadFactor',
      'uBrushedTex', 'uNormalTex', 'uMatCapTex', 'uCausticsTex', 'uRefractTex',
    ]);
    this.pAnchor = this.createProgram('Anchors', ANCHOR_V3_VERT, ANCHOR_V3_FRAG, [
      'uResolution', 'uDpr', 'uTime', 'uMorphT', 'uColorA', 'uColorB', 'uPointer',
    ]);
    this.pExtract = this.createProgram('DKExtract', FULLSCREEN_V3_VERT, DK_EXTRACT_FRAG, ['uScene', 'uThreshold']);
    this.pDown = this.createProgram('DKDown', FULLSCREEN_V3_VERT, DK_DOWNSAMPLE_FRAG, ['uTex', 'uHalfPixel']);
    this.pUp = this.createProgram('DKUp', FULLSCREEN_V3_VERT, DK_UPSAMPLE_FRAG, ['uTex', 'uHalfPixel']);
    this.pComposite = this.createProgram('CompositeAgX', FULLSCREEN_V3_VERT, COMPOSITE_AGX_FRAG, [
      'uScene', 'uBloom', 'uBlueNoise', 'uResolution', 'uBloomStrength', 'uExposure', 'uGrayTest', 'uHdrEnabled',
    ]);

    this.emptyVao = gl.createVertexArray();

    // Forward-splatted caustics light-ray grid
    this.causticVao = gl.createVertexArray();
    gl.bindVertexArray(this.causticVao);
    this.causticUvBuf = this.makeBuf(buildCausticGridUvs());
    gl.enableVertexAttribArray(0);
    gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);

    // 4,096 stratified anchor particles for 6B, 7C, 3B
    this.anchorVao = gl.createVertexArray();
    this.anchors = SPECIMENS.map((_, idx) => {
      const p = buildAnchorPack(idx, 731);
      return {
        pos: this.makeBuf(p.pos),
        vel: this.makeBuf(p.vel),
        meta: this.makeBuf(p.meta),
      };
    });
    gl.bindVertexArray(null);

    this.bindAnchorPair(SPECIMEN_BY_ID[this.srcId].index, SPECIMEN_BY_ID[this.dstId].index);
    this.applyBackbufferSize();
    this.dirty = true;
    this.emitStats(true);
  }

  private compileShader(label: string, type: number, src: string): WebGLShader | null {
    const gl = this.gl!;
    const sh = gl.createShader(type);
    if (!sh) return null;
    gl.shaderSource(sh, src);
    gl.compileShader(sh);
    if (!gl.getShaderParameter(sh, gl.COMPILE_STATUS)) {
      this.compileErrors.push(`[${label}] ${String(gl.getShaderInfoLog(sh) || '').trim()}`);
      gl.deleteShader(sh);
      return null;
    }
    return sh;
  }

  private createProgram(label: string, vsSrc: string, fsSrc: string, uNames: string[]): ProgramWrap | null {
    const gl = this.gl!;
    const vs = this.compileShader(`${label}:VS`, gl.VERTEX_SHADER, vsSrc);
    const fs = this.compileShader(`${label}:FS`, gl.FRAGMENT_SHADER, fsSrc);
    if (!vs || !fs) return null;
    const prog = gl.createProgram();
    if (!prog) return null;
    gl.attachShader(prog, vs);
    gl.attachShader(prog, fs);
    gl.linkProgram(prog);
    gl.deleteShader(vs);
    gl.deleteShader(fs);
    if (!gl.getProgramParameter(prog, gl.LINK_STATUS)) {
      this.compileErrors.push(`[${label}:LINK] ${String(gl.getProgramInfoLog(prog) || '').trim()}`);
      gl.deleteProgram(prog);
      return null;
    }
    const u: Record<string, WebGLUniformLocation | null> = {};
    for (const k of uNames) u[k] = gl.getUniformLocation(prog, k);
    return { prog, u };
  }

  private makeBuf(data: Float32Array): WebGLBuffer {
    const gl = this.gl!;
    const buf = gl.createBuffer()!;
    gl.bindBuffer(gl.ARRAY_BUFFER, buf);
    gl.bufferData(gl.ARRAY_BUFFER, data, gl.STATIC_DRAW);
    return buf;
  }

  private bindAnchorPair(srcIdx: number, dstIdx: number): void {
    const gl = this.gl;
    if (!gl || !this.anchorVao || this.anchors.length < 3) return;
    if (srcIdx === this.boundSrcIdx && dstIdx === this.boundDstIdx) return;
    const a = this.anchors[srcIdx];
    const b = this.anchors[dstIdx];
    gl.bindVertexArray(this.anchorVao);
    const bind = (loc: number, buf: WebGLBuffer, sz: number) => {
      gl.bindBuffer(gl.ARRAY_BUFFER, buf);
      gl.enableVertexAttribArray(loc);
      gl.vertexAttribPointer(loc, sz, gl.FLOAT, false, 0, 0);
    };
    bind(0, a.pos, 3);
    bind(1, a.vel, 3);
    bind(2, a.meta, 4);
    bind(3, b.pos, 3);
    bind(4, b.vel, 3);
    bind(5, b.meta, 4);
    gl.bindVertexArray(null);
    this.boundSrcIdx = srcIdx;
    this.boundDstIdx = dstIdx;
  }

  private createFbo(w: number, h: number): Fbo {
    const gl = this.gl!;
    const make = (useFloat: boolean): Fbo => {
      const tex = gl.createTexture()!;
      gl.bindTexture(gl.TEXTURE_2D, tex);
      gl.texImage2D(
        gl.TEXTURE_2D, 0,
        useFloat ? gl.RGBA16F : gl.RGBA8,
        w, h, 0, gl.RGBA,
        useFloat ? gl.HALF_FLOAT : gl.UNSIGNED_BYTE,
        null,
      );
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
      const fbo = gl.createFramebuffer()!;
      gl.bindFramebuffer(gl.FRAMEBUFFER, fbo);
      gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, tex, 0);
      return { fbo, tex, w, h };
    };
    let target = make(this.hdrFloat);
    if (this.hdrFloat && gl.checkFramebufferStatus(gl.FRAMEBUFFER) !== gl.FRAMEBUFFER_COMPLETE) {
      gl.deleteTexture(target.tex);
      gl.deleteFramebuffer(target.fbo);
      this.hdrFloat = false;
      target = make(false);
    }
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    return target;
  }

  private delFbo(t: Fbo | null): void {
    if (!t || !this.gl) return;
    this.gl.deleteTexture(t.tex);
    this.gl.deleteFramebuffer(t.fbo);
  }

  private applyBackbufferSize(): void {
    if (!this.gl) return;
    const capW = this.resCap === '960x600' ? 960 : 1280;
    const capH = this.resCap === '960x600' ? 600 : 800;
    this.dpr = Math.min(window.devicePixelRatio || 1, 1.5);
    this.width = capW;
    this.height = capH;
    this.canvas.width = capW;
    this.canvas.height = capH;

    this.delFbo(this.hdrFbo);
    this.delFbo(this.causticsFbo);
    this.delFbo(this.refractFbo);
    this.bloomDown.forEach((f) => this.delFbo(f));
    this.bloomUp.forEach((f) => this.delFbo(f));

    this.hdrFbo = this.createFbo(capW, capH);
    const hw = Math.max(64, capW >> 1);
    const hh = Math.max(40, capH >> 1);
    this.causticsFbo = this.createFbo(hw, hh);
    this.refractFbo = this.createFbo(hw, hh);

    // 3-Level Dual-Kawase pyramid (1/2, 1/4, 1/8)
    this.bloomDown = [
      this.createFbo(hw, hh),
      this.createFbo(hw >> 1, hh >> 1),
      this.createFbo(hw >> 2, hh >> 2),
    ];
    this.bloomUp = [
      this.createFbo(hw, hh),
      this.createFbo(hw >> 1, hh >> 1),
      this.createFbo(hw >> 2, hh >> 2),
    ];
    this.dirty = true;
  }

  private estimateVramMiB(): number {
    const bpp = this.hdrFloat ? 8 : 4;
    let bytes = this.micro?.byteBudget ?? 0;
    const add = (f: Fbo | null) => { if (f) bytes += f.w * f.h * bpp; };
    add(this.hdrFbo);
    add(this.causticsFbo);
    add(this.refractFbo);
    this.bloomDown.forEach(add);
    this.bloomUp.forEach(add);
    return Math.round((bytes / (1024 * 1024)) * 100) / 100;
  }

  public setPair(src: SpecimenId, dst: SpecimenId, autoPlay = false, durationMs = 1400): void {
    this.srcId = src;
    this.dstId = dst;
    this.durationMs = Math.max(250, durationMs);
    this.bindAnchorPair(SPECIMEN_BY_ID[src].index, SPECIMEN_BY_ID[dst].index);
    if (autoPlay && src !== dst) {
      this.morphT = 0;
      this.playing = true;
      this.playStartMs = performance.now();
    } else {
      this.playing = false;
    }
    this.dirty = true;
    this.emitStats(true);
  }

  public seek(t: number, fixedSimTime = 1.2): void {
    this.playing = false;
    this.fixedClock = true;
    this.simTime = fixedSimTime;
    this.morphT = clamp(t, 0, 1);
    this.dirty = true;
    this.renderFrame();
    this.emitStats(true);
  }

  public play(durationMs = 1400): void {
    this.fixedClock = false;
    this.durationMs = Math.max(250, durationMs);
    if (this.morphT >= 0.999) this.morphT = 0;
    this.playStartMs = performance.now() - this.morphT * this.durationMs;
    this.playing = true;
    this.dirty = true;
    this.startLoop();
    this.emitStats(true);
  }

  public pause(): void {
    this.playing = false;
    this.emitStats(true);
  }

  public setPerfMode(mode: SpecimenPerfMode): void {
    this.perfMode = mode;
    if (mode === 'freeze') {
      this.playing = false;
      this.renderFrame();
      this.captureFreezeSnapshot();
    } else {
      this.freezeSnap = null;
      this.lastRenderMs = performance.now();
      this.dirty = true;
      this.startLoop();
    }
    this.emitStats(true);
  }

  private captureFreezeSnapshot(): void {
    const c = document.createElement('canvas');
    c.width = this.canvas.width;
    c.height = this.canvas.height;
    c.getContext('2d')?.drawImage(this.canvas, 0, 0);
    this.freezeSnap = c;
  }

  public setResCap(cap: SpecimenResCap): void {
    if (cap === this.resCap) return;
    this.resCap = cap;
    this.applyBackbufferSize();
    this.renderFrame();
    this.emitStats(true);
  }

  public setGrayTest(enabled: boolean): void {
    this.grayTest = enabled;
    this.dirty = true;
    this.renderFrame();
    this.emitStats(true);
  }

  public setPointer(nx: number, ny: number): void {
    this.tgtPtrX = clamp(nx, -1, 1);
    this.tgtPtrY = clamp(ny, -1, 1);
  }

  public getStats(): SpecimenEngineStats {
    return {
      webglOk: Boolean(this.gl) && this.compileErrors.length === 0,
      renderer: this.rendererName,
      hdrFloat: this.hdrFloat,
      blueNoiseLoaded: this.micro?.blueNoiseLoaded ?? false,
      compileErrors: [...this.compileErrors],
      glErrors: this.glErrorCount,
      width: this.width,
      height: this.height,
      fps: this.fps,
      frameMs: this.frameMs,
      drawCalls: this.drawCalls,
      vramEstimateMiB: this.estimateVramMiB(),
      textureBytes: this.micro?.byteBudget ?? 0,
      srcId: this.srcId,
      dstId: this.dstId,
      morphT: this.morphT,
      playing: this.playing,
      perfMode: this.perfMode,
      resCap: this.resCap,
      grayTest: this.grayTest,
    };
  }

  public readPixelCenter(): [number, number, number] {
    const gl = this.gl;
    if (!gl) return [0, 0, 0];
    this.renderFrame();
    const px = new Uint8Array(4);
    gl.readPixels(this.width >> 1, this.height >> 1, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, px);
    return [px[0], px[1], px[2]];
  }

  private emitStats(force = false): void {
    if (!this.onStats) return;
    const now = performance.now();
    if (!force && now - this.lastEmitMs < 240) return;
    this.lastEmitMs = now;
    this.onStats(this.getStats());
  }

  private startLoop(): void {
    if (this.rafId || this.destroyed || document.hidden) return;
    this.rafId = requestAnimationFrame(this.loop);
  }

  private loop(nowMs: number): void {
    if (this.destroyed || document.hidden) { this.rafId = 0; return; }
    if (this.perfMode === 'freeze' && !this.dirty && !this.playing) {
      this.rafId = 0;
      return;
    }
    this.rafId = requestAnimationFrame(this.loop);

    if (this.playing) {
      this.morphT = clamp((nowMs - this.playStartMs) / this.durationMs, 0, 1);
      if (this.morphT >= 1) {
        this.morphT = 1;
        this.playing = false;
        this.dirty = true;
        this.emitStats(true);
      }
    }

    const minInterval = this.playing || this.perfMode === 'smooth60' ? 14 : 32;
    const elapsed = nowMs - this.lastRenderMs;
    if (!this.dirty && elapsed < minInterval) return;

    if (!this.fixedClock && (this.perfMode !== 'freeze' || this.playing)) {
      this.simTime += Math.min(Math.max(elapsed, 1) / 1000, 0.1);
    }
    this.ptrX += (this.tgtPtrX - this.ptrX) * 0.10;
    this.ptrY += (this.tgtPtrY - this.ptrY) * 0.10;

    const t0 = performance.now();
    this.renderFrame();
    this.frameMs = Math.round((performance.now() - t0) * 100) / 100;
    this.lastRenderMs = nowMs;
    this.dirty = false;

    this.fpsAccum += Math.max(1, elapsed);
    this.fpsFrames += 1;
    if (this.fpsAccum >= 500) {
      this.fps = Math.round((this.fpsFrames * 1000) / this.fpsAccum);
      this.fpsAccum = 0;
      this.fpsFrames = 0;
    }
    this.emitStats(false);
  }

  private renderFrame(): void {
    const gl = this.gl;
    if (
      !gl || !this.micro || !this.hdrFbo || !this.causticsFbo || !this.refractFbo ||
      !this.pCaustics || !this.pRefractBg || !this.pSurface || !this.pAnchor ||
      !this.pExtract || !this.pDown || !this.pUp || !this.pComposite
    ) return;

    let draws = 0;
    const e = sCurve5(this.morphT);
    const sIdx = SPECIMEN_BY_ID[this.srcId].index;
    const dIdx = SPECIMEN_BY_ID[this.dstId].index;

    const weights: [number, number, number] = [0, 0, 0];
    weights[sIdx] += 1 - e;
    weights[dIdx] += e;

    const metaA = SPECIMEN_BY_ID[this.srcId];
    const metaB = SPECIMEN_BY_ID[this.dstId];
    const lightCol = mixLightOklab(this.srcId, this.dstId, e);
    const expMix = metaA.exposure + (metaB.exposure - metaA.exposure) * e;
    const bloomStr = metaA.bloomStrength + (metaB.bloomStrength - metaA.bloomStrength) * e;
    const bloomThr = metaA.bloomThreshold + (metaB.bloomThreshold - metaA.bloomThreshold) * e;

    // 1. Forward-splatted caustics pass (only when 7C weight > 0.004)
    if (weights[1] > 0.004) {
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.causticsFbo.fbo);
      gl.viewport(0, 0, this.causticsFbo.w, this.causticsFbo.h);
      gl.clearColor(0, 0, 0, 0);
      gl.clear(gl.COLOR_BUFFER_BIT);
      gl.enable(gl.BLEND);
      gl.blendFunc(gl.ONE, gl.ONE);
      gl.useProgram(this.pCaustics.prog);
      gl.uniform2f(this.pCaustics.u.uResolution, this.causticsFbo.w, this.causticsFbo.h);
      gl.uniform1f(this.pCaustics.u.uTime, this.simTime);
      gl.uniform1f(this.pCaustics.u.uJadeWeight, weights[1]);
      gl.uniform2f(this.pCaustics.u.uPointer, this.ptrX, this.ptrY);
      gl.bindVertexArray(this.causticVao);
      gl.drawArrays(gl.TRIANGLES, 0, CAUSTIC_TOTAL_VERTS);
      draws++;

      // Smooth forward-splatted caustics via 1-step Dual-Kawase (eliminates sawtooth spikes completely!)
      gl.disable(gl.BLEND);
      gl.bindVertexArray(this.emptyVao);
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.bloomDown[1].fbo);
      gl.viewport(0, 0, this.bloomDown[1].w, this.bloomDown[1].h);
      gl.useProgram(this.pDown.prog);
      gl.activeTexture(gl.TEXTURE0);
      gl.bindTexture(gl.TEXTURE_2D, this.causticsFbo.tex);
      gl.uniform1i(this.pDown.u.uTex, 0);
      gl.uniform2f(this.pDown.u.uHalfPixel, 0.75 / this.causticsFbo.w, 0.75 / this.causticsFbo.h);
      gl.drawArrays(gl.TRIANGLES, 0, 3);
      draws++;

      gl.bindFramebuffer(gl.FRAMEBUFFER, this.causticsFbo.fbo);
      gl.viewport(0, 0, this.causticsFbo.w, this.causticsFbo.h);
      gl.useProgram(this.pUp.prog);
      gl.bindTexture(gl.TEXTURE_2D, this.bloomDown[1].tex);
      gl.uniform1i(this.pUp.u.uTex, 0);
      gl.uniform2f(this.pUp.u.uHalfPixel, 0.75 / this.bloomDown[1].w, 0.75 / this.bloomDown[1].h);
      gl.drawArrays(gl.TRIANGLES, 0, 3);
      draws++;
    }

    // 2. Half-res warm backplate for 3B refractive prisms
    if (weights[2] > 0.004) {
      gl.disable(gl.BLEND);
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.refractFbo.fbo);
      gl.viewport(0, 0, this.refractFbo.w, this.refractFbo.h);
      gl.useProgram(this.pRefractBg.prog);
      gl.uniform2f(this.pRefractBg.u.uResolution, this.refractFbo.w, this.refractFbo.h);
      gl.uniform1f(this.pRefractBg.u.uTime, this.simTime);
      gl.uniform1f(this.pRefractBg.u.uW3B, weights[2]);
      gl.uniform1f(this.pRefractBg.u.uW7C, weights[1]);
      gl.uniform1f(this.pRefractBg.u.uW6B, weights[0]);
      gl.uniform2f(this.pRefractBg.u.uPointer, this.ptrX, this.ptrY);
      gl.bindVertexArray(this.emptyVao);
      gl.drawArrays(gl.TRIANGLES, 0, 3);
      draws++;
    }

    // 3. Main Linear HDR Unified Surface Pass (6B Origami <-> 7C Caustics <-> 3B Analytical Prisms)
    gl.disable(gl.BLEND);
    gl.bindFramebuffer(gl.FRAMEBUFFER, this.hdrFbo.fbo);
    gl.viewport(0, 0, this.hdrFbo.w, this.hdrFbo.h);
    gl.useProgram(this.pSurface.prog);
    gl.uniform2f(this.pSurface.u.uResolution, this.hdrFbo.w, this.hdrFbo.h);
    gl.uniform1f(this.pSurface.u.uTime, this.simTime);
    gl.uniform1f(this.pSurface.u.uMorphT, this.morphT);
    gl.uniform3f(this.pSurface.u.uWeights, weights[0], weights[1], weights[2]);
    gl.uniform3f(this.pSurface.u.uLightColor, lightCol[0], lightCol[1], lightCol[2]);
    gl.uniform2f(this.pSurface.u.uPointer, this.ptrX, this.ptrY);
    gl.uniform1f(this.pSurface.u.uLoadFactor, 0.0);

    gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, this.micro.brushedHeight);
    gl.uniform1i(this.pSurface.u.uBrushedTex, 0);
    gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, this.micro.microNormal);
    gl.uniform1i(this.pSurface.u.uNormalTex, 1);
    gl.activeTexture(gl.TEXTURE2); gl.bindTexture(gl.TEXTURE_2D, this.micro.studioMatCap);
    gl.uniform1i(this.pSurface.u.uMatCapTex, 2);
    gl.activeTexture(gl.TEXTURE3); gl.bindTexture(gl.TEXTURE_2D, this.causticsFbo.tex);
    gl.uniform1i(this.pSurface.u.uCausticsTex, 3);
    gl.activeTexture(gl.TEXTURE4); gl.bindTexture(gl.TEXTURE_2D, this.refractFbo.tex);
    gl.uniform1i(this.pSurface.u.uRefractTex, 4);

    gl.bindVertexArray(this.emptyVao);
    gl.drawArrays(gl.TRIANGLES, 0, 3);
    draws++;

    // 4. Stratified 4,096 Anchor Particles (Cubic Hermite + curl swirl)
    gl.enable(gl.BLEND);
    gl.blendFunc(gl.ONE, gl.ONE);
    gl.useProgram(this.pAnchor.prog);
    gl.uniform2f(this.pAnchor.u.uResolution, this.hdrFbo.w, this.hdrFbo.h);
    gl.uniform1f(this.pAnchor.u.uDpr, this.dpr);
    gl.uniform1f(this.pAnchor.u.uTime, this.simTime);
    gl.uniform1f(this.pAnchor.u.uMorphT, this.morphT);
    gl.uniform3f(this.pAnchor.u.uColorA, metaA.keyLightColor[0], metaA.keyLightColor[1], metaA.keyLightColor[2]);
    gl.uniform3f(this.pAnchor.u.uColorB, metaB.keyLightColor[0], metaB.keyLightColor[1], metaB.keyLightColor[2]);
    gl.uniform2f(this.pAnchor.u.uPointer, this.ptrX, this.ptrY);
    gl.bindVertexArray(this.anchorVao);
    gl.drawArrays(gl.POINTS, 0, ANCHOR_COUNT);
    draws++;

    // 5. 3-Level Dual-Kawase HDR Bloom Pyramid (only when HDR float is active)
    gl.disable(gl.BLEND);
    gl.bindVertexArray(this.emptyVao);
    if (this.hdrFloat && !this.grayTest) {
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.bloomDown[0].fbo);
      gl.viewport(0, 0, this.bloomDown[0].w, this.bloomDown[0].h);
      gl.useProgram(this.pExtract.prog);
      gl.activeTexture(gl.TEXTURE0);
      gl.bindTexture(gl.TEXTURE_2D, this.hdrFbo.tex);
      gl.uniform1i(this.pExtract.u.uScene, 0);
      gl.uniform1f(this.pExtract.u.uThreshold, bloomThr);
      gl.drawArrays(gl.TRIANGLES, 0, 3);
      draws++;

      // Downsample 1/2 -> 1/4 -> 1/8
      gl.useProgram(this.pDown.prog);
      gl.uniform1i(this.pDown.u.uTex, 0);
      for (let i = 1; i < 3; i++) {
        const src = this.bloomDown[i - 1];
        const dst = this.bloomDown[i];
        gl.bindFramebuffer(gl.FRAMEBUFFER, dst.fbo);
        gl.viewport(0, 0, dst.w, dst.h);
        gl.bindTexture(gl.TEXTURE_2D, src.tex);
        gl.uniform2f(this.pDown.u.uHalfPixel, 0.5 / src.w, 0.5 / src.h);
        gl.drawArrays(gl.TRIANGLES, 0, 3);
        draws++;
      }

      // Upsample 1/8 -> 1/4 -> 1/2
      gl.useProgram(this.pUp.prog);
      gl.uniform1i(this.pUp.u.uTex, 0);
      let curSrc = this.bloomDown[2];
      for (let i = 1; i >= 0; i--) {
        const dst = this.bloomUp[i];
        gl.bindFramebuffer(gl.FRAMEBUFFER, dst.fbo);
        gl.viewport(0, 0, dst.w, dst.h);
        gl.bindTexture(gl.TEXTURE_2D, curSrc.tex);
        gl.uniform2f(this.pUp.u.uHalfPixel, 0.5 / curSrc.w, 0.5 / curSrc.h);
        gl.drawArrays(gl.TRIANGLES, 0, 3);
        draws++;
        curSrc = dst;
      }
    }

    // 6. Composite -> AgX Tonemap -> Single sRGB Encode -> Triangular CC0 Blue-Noise Dither
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    gl.viewport(0, 0, this.width, this.height);
    gl.useProgram(this.pComposite.prog);
    gl.activeTexture(gl.TEXTURE0);
    gl.bindTexture(gl.TEXTURE_2D, this.hdrFbo.tex);
    gl.uniform1i(this.pComposite.u.uScene, 0);
    gl.activeTexture(gl.TEXTURE1);
    gl.bindTexture(gl.TEXTURE_2D, this.bloomUp[0].tex);
    gl.uniform1i(this.pComposite.u.uBloom, 1);
    gl.activeTexture(gl.TEXTURE2);
    gl.bindTexture(gl.TEXTURE_2D, this.micro.blueNoise);
    gl.uniform1i(this.pComposite.u.uBlueNoise, 2);
    gl.uniform2f(this.pComposite.u.uResolution, this.width, this.height);
    gl.uniform1f(this.pComposite.u.uBloomStrength, bloomStr);
    gl.uniform1f(this.pComposite.u.uExposure, expMix);
    gl.uniform1f(this.pComposite.u.uGrayTest, this.grayTest ? 1.0 : 0.0);
    gl.uniform1f(this.pComposite.u.uHdrEnabled, this.hdrFloat ? 1.0 : 0.0);
    gl.drawArrays(gl.TRIANGLES, 0, 3);
    draws++;

    this.drawCalls = draws;
    if (gl.getError() !== gl.NO_ERROR) this.glErrorCount++;
  }

  public getFreezeSnapshot(): HTMLCanvasElement | null {
    return this.freezeSnap;
  }

  public destroy(): void {
    this.destroyed = true;
    if (this.rafId) { cancelAnimationFrame(this.rafId); this.rafId = 0; }
    this.canvas.removeEventListener('webglcontextlost', this.onContextLost);
    this.canvas.removeEventListener('webglcontextrestored', this.onContextRestored);
    document.removeEventListener('visibilitychange', this.onVisibility);

    const gl = this.gl;
    if (!gl) return;
    this.micro?.destroy();
    this.delFbo(this.hdrFbo);
    this.delFbo(this.causticsFbo);
    this.delFbo(this.refractFbo);
    this.bloomDown.forEach((f) => this.delFbo(f));
    this.bloomUp.forEach((f) => this.delFbo(f));
    this.anchors.forEach((a) => { gl.deleteBuffer(a.pos); gl.deleteBuffer(a.vel); gl.deleteBuffer(a.meta); });
    if (this.causticUvBuf) gl.deleteBuffer(this.causticUvBuf);
    [this.emptyVao, this.causticVao, this.anchorVao].forEach((v) => { if (v) gl.deleteVertexArray(v); });
    [this.pCaustics, this.pRefractBg, this.pSurface, this.pAnchor, this.pExtract, this.pDown, this.pUp, this.pComposite]
      .forEach((p) => { if (p) gl.deleteProgram(p.prog); });
    this.gl = null;
  }
}
