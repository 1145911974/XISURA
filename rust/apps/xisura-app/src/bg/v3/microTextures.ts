// Shared procedural micro-textures + CC0 64x64 Blue Noise loader (~167 KiB raw total).
// Zero external HDRI downloads; zero duplicate GPU assets across specimens.

export interface MicroTexturePack {
  brushedHeight: WebGLTexture; // 256x256 R8 periodic tangent-convolved brushed metal
  microNormal: WebGLTexture;   // 128x128 RG8 central-difference micro-normal perturbation
  studioMatCap: WebGLTexture;  // 128x128 RGBA8 dual softbox strip-light + negative-fill MatCap
  blueNoise: WebGLTexture;     // 64x64 R8 CC0 blue noise (loaded from ./BgAssets/blue_noise_64.png)
  byteBudget: number;
  blueNoiseLoaded: boolean;
  destroy: () => void;
}

function mulberry32(seed: number): () => number {
  let a = seed >>> 0;
  return () => {
    a |= 0;
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

function clampByte(v: number): number {
  return Math.max(0, Math.min(255, Math.round(v)));
}

function makePeriodicBrushedHeight(size = 256): Uint8Array {
  const rng = mulberry32(0x6b7c3b11);
  const raw = new Float32Array(size * size);
  for (let i = 0; i < raw.length; i++) raw[i] = rng();

  // Horizontal tangent convolution (periodic wrap) -> silky anodized brushed aluminum
  const pass1 = new Float32Array(size * size);
  const halfK = 22;
  for (let y = 0; y < size; y++) {
    const rowOff = y * size;
    // Slight deterministic per-row amplitude variation for fine machined look
    const rowGain = 0.65 + 0.35 * (0.5 + 0.5 * Math.sin(y * 0.73 + Math.sin(y * 0.19) * 2.4));
    for (let x = 0; x < size; x++) {
      let sum = 0;
      let wsum = 0;
      for (let k = -halfK; k <= halfK; k++) {
        const w = Math.exp(-(k * k) / (2 * 9.5 * 9.5));
        const sx = (x + k + size) % size;
        sum += raw[rowOff + sx] * w;
        wsum += w;
      }
      pass1[rowOff + x] = (sum / wsum) * rowGain;
    }
  }

  // Tiny vertical coupling to prevent harsh 1px stair-stepping
  const out = new Uint8Array(size * size);
  let minV = 1, maxV = 0;
  const finalF = new Float32Array(size * size);
  for (let y = 0; y < size; y++) {
    const ym = ((y - 1 + size) % size) * size;
    const y0 = y * size;
    const yp = ((y + 1) % size) * size;
    for (let x = 0; x < size; x++) {
      const v = pass1[ym + x] * 0.2 + pass1[y0 + x] * 0.6 + pass1[yp + x] * 0.2;
      finalF[y0 + x] = v;
      if (v < minV) minV = v;
      if (v > maxV) maxV = v;
    }
  }
  const span = Math.max(0.001, maxV - minV);
  for (let i = 0; i < out.length; i++) {
    out[i] = clampByte(((finalF[i] - minV) / span) * 255);
  }
  return out;
}

function makePeriodicMicroNormal(size = 128): Uint8Array {
  const rng = mulberry32(0x7c3b6b22);
  const h = new Float32Array(size * size);
  // Multi-frequency periodic smooth value field for glass micro-waviness
  for (let i = 0; i < h.length; i++) h[i] = rng();
  const smooth = new Float32Array(size * size);
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      let s = 0;
      for (let dy = -2; dy <= 2; dy++) {
        const sy = ((y + dy + size) % size) * size;
        for (let dx = -2; dx <= 2; dx++) {
          const sx = (x + dx + size) % size;
          const w = Math.exp(-(dx * dx + dy * dy) / 3.2);
          s += h[sy + sx] * w;
        }
      }
      smooth[y * size + x] = s;
    }
  }

  // RG8 central differences packed to [0..255] (0.5 neutral)
  const out = new Uint8Array(size * size * 2);
  for (let y = 0; y < size; y++) {
    const ym = ((y - 1 + size) % size) * size;
    const y0 = y * size;
    const yp = ((y + 1) % size) * size;
    for (let x = 0; x < size; x++) {
      const xm = (x - 1 + size) % size;
      const xp = (x + 1) % size;
      const gx = (smooth[y0 + xp] - smooth[y0 + xm]) * 0.65;
      const gy = (smooth[yp + x] - smooth[ym + x]) * 0.65;
      const idx = (y0 + x) * 2;
      out[idx] = clampByte(127.5 + gx * 90);
      out[idx + 1] = clampByte(127.5 + gy * 90);
    }
  }
  return out;
}

function makeStudioStripMatCap(size = 128): Uint8Array {
  // Two rectangular softbox strip lights + crisp negative fill -> flagship product photography reflection
  const out = new Uint8Array(size * size * 4);
  for (let y = 0; y < size; y++) {
    const ny = 1 - (y / (size - 1)) * 2; // +1 top, -1 bottom
    for (let x = 0; x < size; x++) {
      const nx = (x / (size - 1)) * 2 - 1;
      const r2 = nx * nx + ny * ny;
      const nz = Math.sqrt(Math.max(0, 1 - Math.min(1, r2)));
      const outside = r2 > 1.0 ? 0.35 : 1.0;

      // Primary upper-left softbox strip (long angled architectural light box)
      const a1 = -0.58;
      const u1 = nx * Math.cos(a1) - ny * Math.sin(a1) + 0.24;
      const v1 = nx * Math.sin(a1) + ny * Math.cos(a1) - 0.38;
      const strip1 = Math.exp(-Math.pow(Math.max(0, Math.abs(u1) - 0.36), 2) * 32)
        * Math.exp(-Math.pow(Math.max(0, Math.abs(v1) - 0.055), 2) * 145);

      // Secondary lower-right subtle rim softbox (defines dark glass silhouettes!)
      const a2 = 0.42;
      const u2 = nx * Math.cos(a2) - ny * Math.sin(a2) - 0.32;
      const v2 = nx * Math.sin(a2) + ny * Math.cos(a2) + 0.56;
      const strip2 = Math.exp(-Math.pow(Math.max(0, Math.abs(u2) - 0.24), 2) * 28)
        * Math.exp(-Math.pow(Math.max(0, Math.abs(v2) - 0.045), 2) * 95);

      // Broad ambient dome falloff + crisp negative fill band
      const negFill = 1.0 - 0.62 * Math.exp(-Math.pow(nx - 0.08, 2) * 5.0 - Math.pow(ny + 0.02, 2) * 3.0);
      const base = (0.04 + 0.14 * nz) * negFill;
      const lum = (base + strip1 * 0.92 + strip2 * 0.34) * outside;

      const idx = (y * size + x) * 4;
      out[idx] = clampByte(lum * 246);
      out[idx + 1] = clampByte(lum * 250);
      out[idx + 2] = clampByte(lum * 255);
      out[idx + 3] = 255;
    }
  }
  return out;
}

function makeFallbackBlueNoise(size = 64): Uint8Array {
  // Deterministic high-frequency IGN fallback until ./BgAssets/blue_noise_64.png finishes decoding
  const out = new Uint8Array(size * size);
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const v = (52.9829189 * ((0.06711056 * x + 0.00583715 * y) % 1)) % 1;
      out[y * size + x] = clampByte(v * 255);
    }
  }
  return out;
}

export function createMicroTextures(
  gl: WebGL2RenderingContext,
  onReady?: () => void,
): MicroTexturePack {
  const createDataTex = (
    w: number,
    h: number,
    internalFormat: number,
    format: number,
    data: Uint8Array,
    filter: number,
  ): WebGLTexture => {
    const tex = gl.createTexture()!;
    gl.bindTexture(gl.TEXTURE_2D, tex);
    gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
    gl.texImage2D(gl.TEXTURE_2D, 0, internalFormat, w, h, 0, format, gl.UNSIGNED_BYTE, data);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, filter);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, filter);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.REPEAT);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.REPEAT);
    gl.bindTexture(gl.TEXTURE_2D, null);
    return tex;
  };

  const brushedHeight = createDataTex(256, 256, gl.R8, gl.RED, makePeriodicBrushedHeight(256), gl.LINEAR);
  const microNormal = createDataTex(128, 128, gl.RG8, gl.RG, makePeriodicMicroNormal(128), gl.LINEAR);
  const studioMatCap = createDataTex(128, 128, gl.RGBA8, gl.RGBA, makeStudioStripMatCap(128), gl.LINEAR);
  gl.bindTexture(gl.TEXTURE_2D, studioMatCap);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
  gl.bindTexture(gl.TEXTURE_2D, null);

  const blueNoise = createDataTex(64, 64, gl.R8, gl.RED, makeFallbackBlueNoise(64), gl.NEAREST);

  const pack: MicroTexturePack = {
    brushedHeight,
    microNormal,
    studioMatCap,
    blueNoise,
    byteBudget: 256 * 256 + 128 * 128 * 2 + 128 * 128 * 4 + 64 * 64, // 167,936 bytes
    blueNoiseLoaded: false,
    destroy: () => {
      gl.deleteTexture(brushedHeight);
      gl.deleteTexture(microNormal);
      gl.deleteTexture(studioMatCap);
      gl.deleteTexture(blueNoise);
    },
  };

  // Load real archived CC0 64x64 LDR_LLL1_0.png (Calinou)
  const img = new Image();
  img.crossOrigin = 'anonymous';
  img.onload = () => {
    try {
      const c = document.createElement('canvas');
      c.width = 64;
      c.height = 64;
      const ctx = c.getContext('2d');
      if (!ctx) return;
      ctx.drawImage(img, 0, 0, 64, 64);
      const rgba = ctx.getImageData(0, 0, 64, 64).data;
      const rOnly = new Uint8Array(64 * 64);
      for (let i = 0; i < rOnly.length; i++) rOnly[i] = rgba[i * 4];
      gl.bindTexture(gl.TEXTURE_2D, blueNoise);
      gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
      gl.texImage2D(gl.TEXTURE_2D, 0, gl.R8, 64, 64, 0, gl.RED, gl.UNSIGNED_BYTE, rOnly);
      gl.bindTexture(gl.TEXTURE_2D, null);
      pack.blueNoiseLoaded = true;
      onReady?.();
    } catch {
      // keep fallback noise safely
    }
  };
  img.src = './BgAssets/blue_noise_64.png';

  return pack;
}
