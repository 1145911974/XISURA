// Shared geometry builders for the Round-1 Flagship Tri-Specimen Engine:
//   - 160x100 Forward-Splatted Caustics Light-Ray Grid (for 7C dual-layer liquid jade refraction)
//   - 4,096 Stratified Persistent Anchor Particles (6B ridge micro-dust, 7C submerged caustic motes, 3B trapped prism dust)

export const CAUSTIC_GRID_X = 160;
export const CAUSTIC_GRID_Y = 100;
export const CAUSTIC_VERTS_PER_CELL = 6;
export const CAUSTIC_TOTAL_VERTS = (CAUSTIC_GRID_X - 1) * (CAUSTIC_GRID_Y - 1) * CAUSTIC_VERTS_PER_CELL;

export const ANCHOR_COUNT = 4096;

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

/**
 * Builds indexed triangle grid in UV [0, 1] x [0, 1] for forward-splatted caustics.
 * Using triangle list keeps WebGL2 draw calls simple and zero-extension portable.
 */
export function buildCausticGridUvs(): Float32Array {
  const arr = new Float32Array(CAUSTIC_TOTAL_VERTS * 2);
  let ptr = 0;
  for (let y = 0; y < CAUSTIC_GRID_Y - 1; y++) {
    const v0 = y / (CAUSTIC_GRID_Y - 1);
    const v1 = (y + 1) / (CAUSTIC_GRID_Y - 1);
    for (let x = 0; x < CAUSTIC_GRID_X - 1; x++) {
      const u0 = x / (CAUSTIC_GRID_X - 1);
      const u1 = (x + 1) / (CAUSTIC_GRID_X - 1);
      // Tri 1
      arr[ptr++] = u0; arr[ptr++] = v0;
      arr[ptr++] = u1; arr[ptr++] = v0;
      arr[ptr++] = u1; arr[ptr++] = v1;
      // Tri 2
      arr[ptr++] = u0; arr[ptr++] = v0;
      arr[ptr++] = u1; arr[ptr++] = v1;
      arr[ptr++] = u0; arr[ptr++] = v1;
    }
  }
  return arr;
}

export interface AnchorPack {
  pos: Float32Array;   // vec3 (x, y in NDC [-1, 1]*aspect, z depth)
  vel: Float32Array;   // vec3 initial tangent velocity for cubic Hermite
  meta: Float32Array;  // vec4 (sizePx, alpha, kind/glow, phase)
}

function mix(a: number, b: number, t: number): number {
  return a + (b - a) * t;
}

/**
 * Builds 4,096 stratified anchor samples per specimen:
 *   0 = 6B Graphite Origami (sparse ultra-fine silver dust along mountain/valley creases)
 *   1 = 7C Dual-Layer Liquid Jade (submerged glowing emerald caustic motes & crest sparkles)
 *   2 = 3B Refractive Prisms (warm molten-amber trapped dust motes strictly inside prism envelopes & ember chasm)
 */
export function buildAnchorPack(specimenIndex: number, seed = 731): AnchorPack {
  const rng = mulberry32(seed * 9973 + specimenIndex * 4999 + 17);
  const pos = new Float32Array(ANCHOR_COUNT * 3);
  const vel = new Float32Array(ANCHOR_COUNT * 3);
  const meta = new Float32Array(ANCHOR_COUNT * 4);

  const setA = (
    i: number,
    x: number,
    y: number,
    z: number,
    vx: number,
    vy: number,
    vz: number,
    sz: number,
    alpha: number,
    glow: number,
    phase: number,
  ) => {
    pos[i * 3] = x; pos[i * 3 + 1] = y; pos[i * 3 + 2] = z;
    vel[i * 3] = vx; vel[i * 3 + 1] = vy; vel[i * 3 + 2] = vz;
    meta[i * 4] = sz; meta[i * 4 + 1] = alpha; meta[i * 4 + 2] = glow; meta[i * 4 + 3] = phase;
  };

  if (specimenIndex === 0) {
    // 6B Graphite Origami: Crisp sparse brushed-silver micro-glints along the 5 architectural fold lines
    const creases: Array<[number, number, number, number]> = [
      [-1.12, 0.56, 0.22, -0.02],   // main left-to-center diagonal crease
      [-1.18, 0.26, 0.08, -0.14],   // lower-left secondary ridge
      [-0.74, -0.96, 0.14, 0.02],   // ascending sharp blade crease
      [-0.14, 0.94, 0.20, 0.06],    // upper-center mountain ridge
      [0.14, 0.02, 1.12, -0.22],    // right terrace seam
    ];
    for (let i = 0; i < ANCHOR_COUNT; i++) {
      const c = creases[i % creases.length];
      const u = rng();
      const spread = (rng() - 0.5) * (i % 7 === 0 ? 0.06 : 0.012);
      const nx = -(c[3] - c[1]);
      const ny = c[2] - c[0];
      const nLen = Math.hypot(nx, ny) || 1;
      const x = mix(c[0], c[2], u) + (nx / nLen) * spread;
      const y = mix(c[1], c[3], u) + (ny / nLen) * spread;
      const rightFade = Math.max(0.08, Math.min(1, 1.0 - (x - 0.22) * 0.85));
      const visible = rng() < 0.26 * rightFade;
      setA(
        i, x, y, (rng() - 0.5) * 0.18,
        (c[2] - c[0]) * 0.03, (c[3] - c[1]) * 0.03, 0,
        visible ? 1.0 + rng() * 1.4 : 0.6,
        visible ? 0.05 + rng() * 0.18 * rightFade : 0.0,
        0.55 + rng() * 0.45,
        rng(),
      );
    }
  } else if (specimenIndex === 1) {
    // 7C Liquid Jade: Organic caustic sparkles drifting along sweeping S-folds
    for (let i = 0; i < ANCHOR_COUNT; i++) {
      const s = rng();
      const band = i % 3;
      const x = mix(-1.05, 0.92, s) + (rng() - 0.5) * 0.16;
      const waveY =
        band === 0
          ? 0.28 + Math.sin(x * 2.9 + 0.5) * 0.34
          : band === 1
          ? -0.18 + Math.cos(x * 2.5 - 0.3) * 0.28
          : 0.04 + Math.sin(x * 3.4 - 1.1) * 0.42;
      const y = waveY + (rng() - 0.5) * 0.14;
      const focus = Math.exp(-((x + 0.32) ** 2 + (y - 0.20) ** 2) * 1.55);
      const visible = rng() < 0.48;
      setA(
        i, x, y, (rng() - 0.5) * 0.24,
        0.04 * Math.cos(y * 3.0), 0.04 * Math.sin(x * 2.8), 0,
        visible ? 1.0 + rng() * (rng() < 0.08 ? 2.4 : 1.3) : 0.6,
        visible ? (0.04 + 0.26 * focus) : 0.0,
        0.6 + 0.4 * focus,
        rng(),
      );
    }
  } else {
    // 3B Refractive Prisms: Molten amber sparks & internal prism trapped dust near (-0.52, -0.44) & (-0.06, 0.02)
    const centers: Array<[number, number, number]> = [
      [-0.54, -0.42, 0.30], // blazing bottom-left amber fissure
      [-0.08, 0.02, 0.34],  // central hero prism chamber
      [-0.28, 0.28, 0.26],  // upper-left refracting prism
      [0.08, -0.34, 0.22],  // lower-center glint wedge
    ];
    for (let i = 0; i < ANCHOR_COUNT; i++) {
      const c = centers[i % centers.length];
      const ang = rng() * Math.PI * 2;
      const dist = Math.pow(rng(), 1.35) * c[2];
      const x = c[0] + Math.cos(ang) * dist * 1.15;
      const y = c[1] + Math.sin(ang) * dist;
      const hot = Math.exp(-(dist * dist) / (c[2] * c[2] * 0.38));
      const isSpark = rng() < 0.09;
      setA(
        i, x, y, (rng() - 0.5) * 0.32,
        Math.cos(ang) * 0.05, Math.sin(ang) * 0.05, 0.02,
        isSpark ? 2.2 + rng() * 2.2 : 1.0 + rng() * 1.2,
        (0.03 + 0.38 * hot) * (isSpark ? 1.55 : 0.72),
        0.4 + 0.6 * hot,
        rng(),
      );
    }
  }

  return { pos, vel, meta };
}
