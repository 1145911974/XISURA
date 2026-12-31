import { createMicroTextures, type MicroTexturePack } from '../v3/microTextures';
import {
  FLAGSHIP_MODES,
  FLAGSHIP_STYLES,
  MODE_BY_ID,
  type FlagshipModeId,
} from './flagshipMeta';
import {
  V4_COMPOSITE_AGX_FRAG,
  V4_DK_DOWN_FRAG,
  V4_DK_EXTRACT_FRAG,
  V4_DK_UP_FRAG,
  V4_FULLSCREEN_VERT,
  V4_WORLD_FRAGS,
} from './shadersV4';

export type FlagshipPerfMode = 'breath30' | 'smooth60' | 'freeze';
export type FlagshipResCap = '1280x800' | '960x600';

export interface FlagshipStats {
  webglOk: boolean;
  renderer: string;
  hdrFloat: boolean;
  blueNoiseLoaded: boolean;
  compileErrors: string[];
  glErrors: number;
  styleIndex: number;
  modeId: FlagshipModeId;
  width: number;
  height: number;
  fps: number;
  frameMs: number;
  vramMiB: number;
  perfMode: FlagshipPerfMode;
  resCap: FlagshipResCap;
}

interface Prog {
  prog: WebGLProgram;
  u: Record<string, WebGLUniformLocation | null>;
}

interface Fbo {
  fbo: WebGLFramebuffer;
  tex: WebGLTexture;
  w: number;
  h: number;
}

function clamp(v: number, lo: number, hi: number): number {
  return Math.max(lo, Math.min(hi, v));
}

function sCurve5(x: number): number {
  const u = clamp(x, 0, 1);
  return u * u * u * (u * (u * 6 - 15) + 10);
}

function mix(a: number, b: number, t: number): number {
  return a + (b - a) * t;
}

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

/** Oklch hue-preserving interpolation so mode transitions stay vivid (zero muddy taupe midpoints!) */
function mix3(
  a: [number, number, number],
  b: [number, number, number],
  t: number,
): [number, number, number] {
  const la = rgbToOklab(a);
  const lb = rgbToOklab(b);
  const ca = Math.hypot(la[1], la[2]);
  const cb = Math.hypot(lb[1], lb[2]);
  let ha = Math.atan2(la[2], la[1]);
  let hb = Math.atan2(lb[2], lb[1]);
  if (ca < 0.02 && cb >= 0.02) ha = hb;
  else if (cb < 0.02 && ca >= 0.02) hb = ha;
  let dh = hb - ha;
  if (dh > Math.PI) dh -= Math.PI * 2;
  if (dh < -Math.PI) dh += Math.PI * 2;
  const h = ha + dh * t;
  const L = mix(la[0], lb[0], t);
  const C = mix(ca, cb, t);
  return oklabToRgb([L, C * Math.cos(h), C * Math.sin(h)]);
}

export class XisuraFlagshipEngine {
  private canvas: HTMLCanvasElement;
  private gl: WebGL2RenderingContext | null = null;
  private rendererName = 'unknown';
  private hdrFloat = false;
  private compileErrors: string[] = [];
  private glErrors = 0;

  private micro: MicroTexturePack | null = null;
  private worldProgs: Array<Prog | null> = [];
  private pExtract: Prog | null = null;
  private pDown: Prog | null = null;
  private pUp: Prog | null = null;
  private pComp: Prog | null = null;
  private emptyVao: WebGLVertexArrayObject | null = null;

  private hdrFbo: Fbo | null = null;
  private bloomDown: Fbo[] = [];
  private bloomUp: Fbo[] = [];

  private resCap: FlagshipResCap = '1280x800';
  private width = 1280;
  private height = 800;

  private styleIndex = 0;
  private fromMode: FlagshipModeId = 'gaming';
  private toMode: FlagshipModeId = 'gaming';
  private modeT = 1.0;
  private modeMorphing = false;
  private modeStartMs = 0;
  private modeDurMs = 1150;

  private perfMode: FlagshipPerfMode = 'breath30';
  private simTime = 4.2;
  private flowTime = 6.5;
  private fixedClock = false;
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
  private dirty = true;
  private destroyed = false;
  private onStats?: (s: FlagshipStats) => void;
  private lastEmitMs = 0;

  constructor(
    canvas: HTMLCanvasElement,
    initialStyle = 0,
    initialMode?: FlagshipModeId,
    onStats?: (s: FlagshipStats) => void,
  ) {
    this.canvas = canvas;
    this.styleIndex = clamp(initialStyle, 0, FLAGSHIP_STYLES.length - 1);
    const mode = initialMode ?? FLAGSHIP_STYLES[this.styleIndex].defaultMode;
    this.fromMode = mode;
    this.toMode = mode;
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
    this.glErrors = 0;
    const gl = this.canvas.getContext('webgl2', {
      alpha: false,
      antialias: false,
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

    const worldUniforms = [
      'uResolution', 'uTime', 'uFlowTime', 'uPointer',
      'uDeep', 'uMid', 'uHot', 'uEnergy', 'uTurb', 'uTilt',
      'uBlueNoise', 'uMatCapTex',
    ];
    this.worldProgs = V4_WORLD_FRAGS.map((fs, i) =>
      this.createProgram(`World_${i}_${FLAGSHIP_STYLES[i].id}`, V4_FULLSCREEN_VERT, fs, worldUniforms),
    );
    this.pExtract = this.createProgram('DKExtract', V4_FULLSCREEN_VERT, V4_DK_EXTRACT_FRAG, ['uScene', 'uThreshold']);
    this.pDown = this.createProgram('DKDown', V4_FULLSCREEN_VERT, V4_DK_DOWN_FRAG, ['uTex', 'uHalfPixel']);
    this.pUp = this.createProgram('DKUp', V4_FULLSCREEN_VERT, V4_DK_UP_FRAG, ['uTex', 'uHalfPixel']);
    this.pComp = this.createProgram('CompositeAgX', V4_FULLSCREEN_VERT, V4_COMPOSITE_AGX_FRAG, [
      'uScene', 'uBloom', 'uBlueNoise', 'uBloomStrength', 'uExposure', 'uHdrEnabled',
    ]);
    this.emptyVao = gl.createVertexArray();

    this.applySize();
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

  private createProgram(label: string, vsSrc: string, fsSrc: string, uNames: string[]): Prog | null {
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
    let f = make(this.hdrFloat);
    if (this.hdrFloat && gl.checkFramebufferStatus(gl.FRAMEBUFFER) !== gl.FRAMEBUFFER_COMPLETE) {
      gl.deleteTexture(f.tex);
      gl.deleteFramebuffer(f.fbo);
      this.hdrFloat = false;
      f = make(false);
    }
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    return f;
  }

  private delFbo(t: Fbo | null): void {
    if (!t || !this.gl) return;
    this.gl.deleteTexture(t.tex);
    this.gl.deleteFramebuffer(t.fbo);
  }

  private applySize(): void {
    if (!this.gl) return;
    const w = this.resCap === '960x600' ? 960 : 1280;
    const h = this.resCap === '960x600' ? 600 : 800;
    this.width = w;
    this.height = h;
    this.canvas.width = w;
    this.canvas.height = h;

    this.delFbo(this.hdrFbo);
    this.bloomDown.forEach((f) => this.delFbo(f));
    this.bloomUp.forEach((f) => this.delFbo(f));

    this.hdrFbo = this.createFbo(w, h);
    const hw = Math.max(64, w >> 1);
    const hh = Math.max(40, h >> 1);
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
    this.bloomDown.forEach(add);
    this.bloomUp.forEach(add);
    return Math.round((bytes / (1024 * 1024)) * 100) / 100;
  }

  public setStyle(index: number, autoSelectDefaultMode = false): void {
    const next = clamp(index, 0, FLAGSHIP_STYLES.length - 1);
    this.styleIndex = next;
    if (autoSelectDefaultMode) {
      this.setMode(FLAGSHIP_STYLES[next].defaultMode, true);
    }
    this.dirty = true;
    this.renderFrame();
    this.emitStats(true);
  }

  public setMode(mode: FlagshipModeId, instant = false): void {
    if (!FLAGSHIP_MODES.some((m) => m.id === mode)) return;
    if (instant || mode === this.toMode) {
      this.fromMode = mode;
      this.toMode = mode;
      this.modeT = 1;
      this.modeMorphing = false;
    } else {
      this.fromMode = this.modeT >= 0.99 ? this.toMode : this.fromMode;
      this.toMode = mode;
      this.modeT = 0;
      this.modeMorphing = true;
      this.modeStartMs = performance.now();
    }
    this.fixedClock = false;
    this.dirty = true;
    this.startLoop();
    this.emitStats(true);
  }

  public seekMode(from: FlagshipModeId, to: FlagshipModeId, t: number, fixedTime = 4.2): void {
    this.fromMode = from;
    this.toMode = to;
    this.modeT = clamp(t, 0, 1);
    this.modeMorphing = false;
    this.fixedClock = true;
    this.simTime = fixedTime;
    this.flowTime = fixedTime * 1.15;
    this.renderFrame();
    this.emitStats(true);
  }

  public setPerfMode(mode: FlagshipPerfMode): void {
    this.perfMode = mode;
    if (mode === 'freeze') {
      this.modeMorphing = false;
      this.renderFrame();
    } else {
      this.lastRenderMs = performance.now();
      this.dirty = true;
      this.startLoop();
    }
    this.emitStats(true);
  }

  public setResCap(cap: FlagshipResCap): void {
    if (cap === this.resCap) return;
    this.resCap = cap;
    this.applySize();
    this.renderFrame();
    this.emitStats(true);
  }

  public setPointer(nx: number, ny: number): void {
    this.tgtPtrX = clamp(nx, -1, 1);
    this.tgtPtrY = clamp(ny, -1, 1);
  }

  public getStats(): FlagshipStats {
    return {
      webglOk: Boolean(this.gl) && this.compileErrors.length === 0,
      renderer: this.rendererName,
      hdrFloat: this.hdrFloat,
      blueNoiseLoaded: this.micro?.blueNoiseLoaded ?? false,
      compileErrors: [...this.compileErrors],
      glErrors: this.glErrors,
      styleIndex: this.styleIndex,
      modeId: this.toMode,
      width: this.width,
      height: this.height,
      fps: this.fps,
      frameMs: this.frameMs,
      vramMiB: this.estimateVramMiB(),
      perfMode: this.perfMode,
      resCap: this.resCap,
    };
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
    if (this.perfMode === 'freeze' && !this.dirty && !this.modeMorphing) {
      this.rafId = 0;
      return;
    }
    this.rafId = requestAnimationFrame(this.loop);

    if (this.modeMorphing) {
      this.modeT = clamp((nowMs - this.modeStartMs) / this.modeDurMs, 0, 1);
      if (this.modeT >= 1) {
        this.modeT = 1;
        this.modeMorphing = false;
        this.dirty = true;
        this.emitStats(true);
      }
    }

    const minInt = this.modeMorphing || this.perfMode === 'smooth60' ? 14 : 32;
    const elapsed = nowMs - this.lastRenderMs;
    if (!this.dirty && elapsed < minInt) return;

    const dt = Math.min(Math.max(elapsed, 1) / 1000, 0.1);
    const e = sCurve5(this.modeT);
    const curSpd = mix(MODE_BY_ID[this.fromMode].flowSpeed, MODE_BY_ID[this.toMode].flowSpeed, e);
    if (!this.fixedClock && (this.perfMode !== 'freeze' || this.modeMorphing)) {
      this.simTime += dt;
      this.flowTime += dt * curSpd;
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
    const wp = this.worldProgs[this.styleIndex];
    if (!gl || !wp || !this.micro || !this.hdrFbo || !this.pExtract || !this.pDown || !this.pUp || !this.pComp) {
      return;
    }

    const e = sCurve5(this.modeT);
    const ma = MODE_BY_ID[this.fromMode];
    const mb = MODE_BY_ID[this.toMode];
    const deep = mix3(ma.deepRgb, mb.deepRgb, e);
    const mid = mix3(ma.midRgb, mb.midRgb, e);
    const hot = mix3(ma.hotRgb, mb.hotRgb, e);
    const energy = mix(ma.energy, mb.energy, e);
    const turb = mix(ma.turbulence, mb.turbulence, e);
    const tilt = mix(ma.cameraTilt, mb.cameraTilt, e);
    const exposure = mix(ma.exposure, mb.exposure, e);
    const bloomStr = mix(ma.bloomStrength, mb.bloomStrength, e);
    const bloomThr = mix(ma.bloomThreshold, mb.bloomThreshold, e);

    gl.disable(gl.BLEND);
    gl.bindVertexArray(this.emptyVao);

    // 1. Live world pass into RGBA16F HDR FBO
    gl.bindFramebuffer(gl.FRAMEBUFFER, this.hdrFbo.fbo);
    gl.viewport(0, 0, this.hdrFbo.w, this.hdrFbo.h);
    gl.useProgram(wp.prog);
    gl.uniform2f(wp.u.uResolution, this.hdrFbo.w, this.hdrFbo.h);
    gl.uniform1f(wp.u.uTime, this.simTime);
    gl.uniform1f(wp.u.uFlowTime, this.flowTime);
    gl.uniform2f(wp.u.uPointer, this.ptrX, this.ptrY);
    gl.uniform3f(wp.u.uDeep, deep[0], deep[1], deep[2]);
    gl.uniform3f(wp.u.uMid, mid[0], mid[1], mid[2]);
    gl.uniform3f(wp.u.uHot, hot[0], hot[1], hot[2]);
    gl.uniform1f(wp.u.uEnergy, energy);
    gl.uniform1f(wp.u.uTurb, turb);
    gl.uniform1f(wp.u.uTilt, tilt);
    gl.activeTexture(gl.TEXTURE0);
    gl.bindTexture(gl.TEXTURE_2D, this.micro.blueNoise);
    if (wp.u.uBlueNoise) gl.uniform1i(wp.u.uBlueNoise, 0);
    gl.activeTexture(gl.TEXTURE1);
    gl.bindTexture(gl.TEXTURE_2D, this.micro.studioMatCap);
    if (wp.u.uMatCapTex) gl.uniform1i(wp.u.uMatCapTex, 1);
    gl.drawArrays(gl.TRIANGLES, 0, 3);

    // 2. 3-Level Dual-Kawase Bloom pyramid
    if (this.hdrFloat) {
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.bloomDown[0].fbo);
      gl.viewport(0, 0, this.bloomDown[0].w, this.bloomDown[0].h);
      gl.useProgram(this.pExtract.prog);
      gl.activeTexture(gl.TEXTURE0);
      gl.bindTexture(gl.TEXTURE_2D, this.hdrFbo.tex);
      gl.uniform1i(this.pExtract.u.uScene, 0);
      gl.uniform1f(this.pExtract.u.uThreshold, bloomThr);
      gl.drawArrays(gl.TRIANGLES, 0, 3);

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
      }

      gl.useProgram(this.pUp.prog);
      gl.uniform1i(this.pUp.u.uTex, 0);
      let cur = this.bloomDown[2];
      for (let i = 1; i >= 0; i--) {
        const dst = this.bloomUp[i];
        gl.bindFramebuffer(gl.FRAMEBUFFER, dst.fbo);
        gl.viewport(0, 0, dst.w, dst.h);
        gl.bindTexture(gl.TEXTURE_2D, cur.tex);
        gl.uniform2f(this.pUp.u.uHalfPixel, 0.5 / cur.w, 0.5 / cur.h);
        gl.drawArrays(gl.TRIANGLES, 0, 3);
        cur = dst;
      }
    }

    // 3. Single-encode AgX + Triangular PDF CC0 Blue-Noise Dither
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    gl.viewport(0, 0, this.width, this.height);
    gl.useProgram(this.pComp.prog);
    gl.activeTexture(gl.TEXTURE0);
    gl.bindTexture(gl.TEXTURE_2D, this.hdrFbo.tex);
    gl.uniform1i(this.pComp.u.uScene, 0);
    gl.activeTexture(gl.TEXTURE1);
    gl.bindTexture(gl.TEXTURE_2D, this.bloomUp[0].tex);
    gl.uniform1i(this.pComp.u.uBloom, 1);
    gl.activeTexture(gl.TEXTURE2);
    gl.bindTexture(gl.TEXTURE_2D, this.micro.blueNoise);
    gl.uniform1i(this.pComp.u.uBlueNoise, 2);
    gl.uniform1f(this.pComp.u.uBloomStrength, bloomStr);
    gl.uniform1f(this.pComp.u.uExposure, exposure);
    gl.uniform1f(this.pComp.u.uHdrEnabled, this.hdrFloat ? 1.0 : 0.0);
    gl.drawArrays(gl.TRIANGLES, 0, 3);

    if (gl.getError() !== gl.NO_ERROR) this.glErrors++;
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
    this.bloomDown.forEach((f) => this.delFbo(f));
    this.bloomUp.forEach((f) => this.delFbo(f));
    if (this.emptyVao) gl.deleteVertexArray(this.emptyVao);
    this.worldProgs.forEach((p) => { if (p) gl.deleteProgram(p.prog); });
    [this.pExtract, this.pDown, this.pUp, this.pComp].forEach((p) => { if (p) gl.deleteProgram(p.prog); });
    this.gl = null;
  }
}
