// Deterministic geometry & attribute builders for all 9 XISURA scenes.
// Every scene shares IDENTICAL buffer topology so any scene A morphs directly into any scene B:
//   - FACET_COUNT    = 180 plates × 6 triangles = 1,080 tris = 3,240 vertices
//   - RIBBON_STRANDS = 96 strands × 36 segments (35 quads × 6 verts = 210 verts/strand = 20,160 verts)
//   - PARTICLE_COUNT = 16,384 persistent micro-particles & 4-point star flares

export const FACET_COUNT = 180;
export const FACET_VERTS_PER_PLATE = 18; // 6-triangle fan around center
export const FACET_TOTAL_VERTS = FACET_COUNT * FACET_VERTS_PER_PLATE;

export const RIBBON_STRANDS = 96;
export const RIBBON_SEGMENTS = 36;
export const RIBBON_VERTS_PER_STRAND = (RIBBON_SEGMENTS - 1) * 6;
export const RIBBON_TOTAL_VERTS = RIBBON_STRANDS * RIBBON_VERTS_PER_STRAND;

export const PARTICLE_COUNT = 16384;

export interface FacetSceneBuffers {
  pos: Float32Array;   // 3 floats / vert
  norm: Float32Array;  // 3 floats / vert
  col: Float32Array;   // 4 floats / vert
  mat: Float32Array;   // 4 floats / vert (matId, rimPow, glow, alpha)
}

export interface RibbonSceneBuffers {
  pos: Float32Array;   // 3 floats / vert
  next: Float32Array;  // 3 floats / vert
  col: Float32Array;   // 4 floats / vert
  width: Float32Array; // 1 float / vert
}

export interface ParticleSceneBuffers {
  pos: Float32Array;   // 3 floats / vert
  col: Float32Array;   // 3 floats / vert
  meta: Float32Array;  // 4 floats / vert (size, alpha, flareType, phase)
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

function clamp(v: number, lo: number, hi: number): number {
  return Math.max(lo, Math.min(hi, v));
}

function mix(a: number, b: number, t: number): number {
  return a + (b - a) * t;
}

function smoothstep(e0: number, e1: number, x: number): number {
  const t = clamp((x - e0) / (e1 - e0), 0, 1);
  return t * t * (3 - 2 * t);
}

// ── Shared static buffers ──
export function buildFacetStaticBuffers(): { edge: Float32Array; seed: Float32Array } {
  const edge = new Float32Array(FACET_TOTAL_VERTS);
  const seed = new Float32Array(FACET_TOTAL_VERTS);
  const rng = mulberry32(0x13572468);
  let vi = 0;
  for (let p = 0; p < FACET_COUNT; p++) {
    const s = rng();
    for (let k = 0; k < 6; k++) {
      edge[vi] = 0.0; seed[vi] = s; vi++;
      edge[vi] = 1.0; seed[vi] = s; vi++;
      edge[vi] = 1.0; seed[vi] = s; vi++;
    }
  }
  return { edge, seed };
}

export function buildRibbonStaticBuffers(): { side: Float32Array; along: Float32Array; strandId: Float32Array } {
  const side = new Float32Array(RIBBON_TOTAL_VERTS);
  const along = new Float32Array(RIBBON_TOTAL_VERTS);
  const strandId = new Float32Array(RIBBON_TOTAL_VERTS);
  let vi = 0;
  for (let s = 0; s < RIBBON_STRANDS; s++) {
    const sid = s / (RIBBON_STRANDS - 1);
    for (let i = 0; i < RIBBON_SEGMENTS - 1; i++) {
      const t0 = i / (RIBBON_SEGMENTS - 1);
      const t1 = (i + 1) / (RIBBON_SEGMENTS - 1);
      // 2 triangles forming segment quad
      const pattern: Array<[number, number]> = [
        [-1, t0], [1, t0], [1, t1],
        [-1, t0], [1, t1], [-1, t1],
      ];
      for (const [sd, al] of pattern) {
        side[vi] = sd;
        along[vi] = al;
        strandId[vi] = sid;
        vi++;
      }
    }
  }
  return { side, along, strandId };
}

// Helper: write a 6-perimeter-vertex plate fan centered at (cx, cy, cz)
function writePlate(
  b: FacetSceneBuffers,
  plateIdx: number,
  ring: ReadonlyArray<[number, number, number]>,
  center: [number, number, number],
  norm: [number, number, number],
  col: [number, number, number, number],
  mat: [number, number, number, number],
): void {
  let vi = plateIdx * FACET_VERTS_PER_PLATE;
  const nLen = Math.hypot(norm[0], norm[1], norm[2]) || 1;
  const nx = norm[0] / nLen;
  const ny = norm[1] / nLen;
  const nz = norm[2] / nLen;
  for (let k = 0; k < 6; k++) {
    const v0 = ring[k];
    const v1 = ring[(k + 1) % 6];
    const pts = [center, v0, v1];
    for (let j = 0; j < 3; j++) {
      const p = pts[j];
      b.pos[vi * 3] = p[0];
      b.pos[vi * 3 + 1] = p[1];
      b.pos[vi * 3 + 2] = p[2];
      b.norm[vi * 3] = nx;
      b.norm[vi * 3 + 1] = ny;
      b.norm[vi * 3 + 2] = nz;
      b.col[vi * 4] = col[0];
      b.col[vi * 4 + 1] = col[1];
      b.col[vi * 4 + 2] = col[2];
      b.col[vi * 4 + 3] = col[3];
      b.mat[vi * 4] = mat[0];
      b.mat[vi * 4 + 1] = mat[1];
      b.mat[vi * 4 + 2] = mat[2];
      b.mat[vi * 4 + 3] = mat[3];
      vi++;
    }
  }
}

function makeTriRing(
  v0: [number, number, number],
  v1: [number, number, number],
  v2: [number, number, number],
): Array<[number, number, number]> {
  const m01: [number, number, number] = [(v0[0] + v1[0]) * 0.5, (v0[1] + v1[1]) * 0.5, (v0[2] + v1[2]) * 0.5];
  const m12: [number, number, number] = [(v1[0] + v2[0]) * 0.5, (v1[1] + v2[1]) * 0.5, (v1[2] + v2[2]) * 0.5];
  const m20: [number, number, number] = [(v2[0] + v0[0]) * 0.5, (v2[1] + v0[1]) * 0.5, (v2[2] + v0[2]) * 0.5];
  return [v0, m01, v1, m12, v2, m20];
}

function makeQuadRing(
  a: [number, number, number],
  b: [number, number, number],
  c: [number, number, number],
  d: [number, number, number],
): Array<[number, number, number]> {
  const mab: [number, number, number] = [(a[0] + b[0]) * 0.5, (a[1] + b[1]) * 0.5, (a[2] + b[2]) * 0.5];
  const mcd: [number, number, number] = [(c[0] + d[0]) * 0.5, (c[1] + d[1]) * 0.5, (c[2] + d[2]) * 0.5];
  return [a, mab, b, c, mcd, d];
}

function ringCenter(ring: ReadonlyArray<[number, number, number]>): [number, number, number] {
  let sx = 0, sy = 0, sz = 0;
  for (const p of ring) { sx += p[0]; sy += p[1]; sz += p[2]; }
  return [sx / ring.length, sy / ring.length, sz / ring.length];
}

function faceNormal(a: [number, number, number], b: [number, number, number], c: [number, number, number]): [number, number, number] {
  const ux = b[0] - a[0], uy = b[1] - a[1], uz = b[2] - a[2];
  const vx = c[0] - a[0], vy = c[1] - a[1], vz = c[2] - a[2];
  let nx = uy * vz - uz * vy;
  let ny = uz * vx - ux * vz;
  let nz = ux * vy - uy * vx;
  if (nz < 0) { nx = -nx; ny = -ny; nz = -nz; }
  const len = Math.hypot(nx, ny, nz) || 1;
  return [nx / len, ny / len, nz / len];
}

// ── Shared Orbital Ring Geometry Helper (Scene 0) ──
function orbitalPoint(angle: number, ringNorm: number, extraScale = 1): [number, number] {
  // Kidney-pinched organically nested ellipse matching office_orbital_focus/plate-16x10.png
  const rx = (0.34 + ringNorm * 0.62) * extraScale;
  const ry = (0.21 + ringNorm * 0.42) * extraScale;
  // Subtle inward pinch on upper-right side for unmistakable organic signature
  const pinch = 1.0 - 0.14 * Math.pow(Math.max(0, Math.cos(angle - 0.45)), 2.2) * (0.35 + 0.65 * ringNorm);
  const lx = Math.cos(angle) * rx * pinch;
  const ly = Math.sin(angle) * ry * pinch;
  // Rotate -34 degrees (top-left sweeping down-right)
  const rot = -0.60;
  const c = Math.cos(rot);
  const s = Math.sin(rot);
  return [lx * c - ly * s - 0.14, lx * s + ly * c + 0.10];
}

// ── Shared Purple Silk Ribbon Path Helper (Scene 8) ──
function purpleWavePoint(u: number, strandNorm: number): [number, number, number] {
  // u in [0, 1]: grand OPEN looping S-wave matching custom_preset_3_purple_filaments/plate-16x10.png
  const x = mix(-1.62, 1.62, u);
  const spineY =
    0.72 * Math.exp(-Math.pow((u - 0.30) / 0.16, 2)) -
    0.42 * Math.exp(-Math.pow((u - 0.62) / 0.19, 2)) -
    0.72 * smoothstep(0.72, 1.02, u) +
    0.18 * Math.sin(u * Math.PI * 2.0 - 0.30) +
    0.04;
  // Wide airy gossamer fan that leaves the dark hollow eye open in the center!
  const spread = (strandNorm - 0.5) * 2.0;
  const twist = u * Math.PI * 1.8 + 0.5;
  const widthEnv = 0.08 + 0.42 * Math.pow(Math.sin(u * Math.PI), 0.78);
  const y = spineY + spread * widthEnv * Math.cos(twist * 0.45) - Math.abs(spread) * 0.16 * Math.exp(-Math.pow((u - 0.34) / 0.2, 2));
  const xOff = spread * widthEnv * 0.36 * Math.sin(twist * 0.5);
  const z = spread * 0.14 * Math.sin(twist * 0.5);
  return [x + xOff, y, z];
}

// ── Scene 1: Constellation Star Hubs & Bezier Links ──
const CONSTELLATION_HUBS: ReadonlyArray<[number, number, number]> = [
  [-0.01, -0.39, 1.00], // Primary dazzling sapphire star hub
  [-0.84,  0.57, 0.58],
  [-0.50,  0.71, 0.48],
  [-0.14,  0.74, 0.38],
  [-0.52,  0.26, 0.52],
  [-0.25, -0.18, 0.36],
  [-0.41, -0.52, 0.38],
  [ 0.31, -0.84, 0.40],
  [ 0.85,  0.70, 0.48],
  [ 0.96,  0.23, 0.40],
  [ 0.16,  0.46, 0.30],
  [ 0.58, -0.26, 0.34],
  [-0.78, -0.12, 0.28],
  [ 0.44,  0.18, 0.30],
];

const CONSTELLATION_LINKS: ReadonlyArray<[number, number, number]> = [
  [0, 1, 0.22], [0, 2, -0.18], [0, 3, 0.20], [0, 4, -0.14], [0, 5, 0.08],
  [0, 6, -0.12], [0, 7, 0.15], [0, 8, -0.28], [0, 9, -0.22], [0, 11, -0.16],
  [1, 2, 0.12], [2, 3, 0.09], [1, 4, -0.10], [4, 2, 0.14], [4, 5, -0.08],
  [4, 12, 0.11], [6, 12, -0.12], [8, 9, 0.12], [8, 10, -0.18], [3, 10, 0.10],
  [11, 9, -0.14], [13, 8, 0.16], [13, 0, -0.18], [7, 11, 0.14],
];

function evalQuadBezier(p0: [number, number], p1: [number, number], p2: [number, number], t: number): [number, number] {
  const it = 1 - t;
  return [
    it * it * p0[0] + 2 * it * t * p1[0] + t * t * p2[0],
    it * it * p0[1] + 2 * it * t * p1[1] + t * t * p2[1],
  ];
}

// ── Build FACET Buffers (Layer 2) ──
export function buildFacetSceneData(sceneIndex: number): FacetSceneBuffers {
  const b: FacetSceneBuffers = {
    pos: new Float32Array(FACET_TOTAL_VERTS * 3),
    norm: new Float32Array(FACET_TOTAL_VERTS * 3),
    col: new Float32Array(FACET_TOTAL_VERTS * 4),
    mat: new Float32Array(FACET_TOTAL_VERTS * 4),
  };
  const rng = mulberry32(0x7711aa00 + sceneIndex * 997);

  if (sceneIndex === 3) {
    // ── game_facet_arena (琥珀晶面): Exploded 3D obsidian-glass triangular shards ──
    const heroShards: Array<[Array<[number, number, number]>, number]> = [
      // Main bright hero focal triangles matching plate composition
      [[[-0.14, 0.03, 0.16], [-0.01, 0.16, 0.24], [-0.04, -0.09, 0.06]], 1.25],
      [[[-0.08, -0.26, 0.20], [0.06, -0.18, 0.10], [0.02, -0.44, 0.26]], 1.15],
      [[[-0.58, -0.42, 0.18], [-0.46, -0.34, 0.08], [-0.52, -0.52, 0.22]], 1.30],
      [[[-0.02, 0.42, 0.14], [0.08, 0.56, 0.06], [0.10, 0.36, 0.20]], 1.00],
      [[[-0.22, 0.12, 0.10], [-0.04, 0.28, 0.02], [-0.09, -0.03, 0.22]], 0.90],
      [[[0.14, -0.36, 0.12], [0.22, -0.58, 0.06], [0.16, -0.62, 0.18]], 0.85],
    ];

    for (let i = 0; i < FACET_COUNT; i++) {
      if (i < heroShards.length) {
        const [tri, glow] = heroShards[i];
        const ring = makeTriRing(tri[0], tri[1], tri[2]);
        const c = ringCenter(ring);
        const n = faceNormal(tri[0], tri[1], tri[2]);
        writePlate(b, i, ring, c, n, [1.0, 0.58, 0.18, 1.0], [1.0, 4.2, glow, 0.95]);
        continue;
      }

      // ~36 dramatic asymmetrical obsidian wings & crisp hero facets; remaining 138 tucked cleanly in chasm so negative space matches plate!
      if (i >= 42) {
        const a = rng() * Math.PI * 2;
        const d = rng() * 0.30;
        const cx = -0.16 + Math.cos(a) * d;
        const cy = Math.sin(a) * d * 0.7;
        const ring = makeTriRing([cx + 0.015, cy, -0.3], [cx - 0.01, cy + 0.015, -0.3], [cx - 0.01, cy - 0.015, -0.3]);
        writePlate(b, i, ring, [cx, cy, -0.3], [0, 0, 1], [0.55, 0.28, 0.06, 0.0], [1.0, 6.0, 0.0, 0.0]);
        continue;
      }
      const isBigWing = i < 20;
      const angle = rng() * Math.PI * 2;
      const dist = isBigWing ? 0.18 + rng() * 0.58 : 0.05 + rng() * 0.44;
      const cx = Math.cos(angle) * dist * 1.12 - 0.18 + (rng() - 0.5) * 0.14;
      const cy = Math.sin(angle) * dist * 0.70 + (rng() - 0.5) * 0.12;
      const cz = -0.55 + rng() * 0.90;

      const len = isBigWing ? 0.48 + rng() * 0.58 : 0.12 + rng() * 0.24;
      const width = len * (isBigWing ? 0.15 + rng() * 0.18 : 0.24 + rng() * 0.28);
      const dirA = Math.atan2(cy, cx + 0.18) + (rng() - 0.5) * 0.80;
      const ca = Math.cos(dirA), sa = Math.sin(dirA);
      const tip: [number, number, number] = [cx + ca * len, cy + sa * len, cz + (rng() - 0.5) * 0.20];
      const baseL: [number, number, number] = [cx - ca * len * 0.22 - sa * width, cy - sa * len * 0.22 + ca * width, cz + (rng() - 0.5) * 0.12];
      const baseR: [number, number, number] = [cx - ca * len * 0.22 + sa * width, cy - sa * len * 0.22 - ca * width, cz + (rng() - 0.5) * 0.12];

      const ring = makeTriRing(tip, baseL, baseR);
      const c = ringCenter(ring);
      const n = faceNormal(tip, baseL, baseR);
      const nearCenter = Math.exp(-((c[0] + 0.18) ** 2 + c[1] ** 2) * 3.8);
      const isLit = rng() < 0.22 * nearCenter;
      const glow = isLit ? 0.34 + rng() * 0.42 : 0.03 + rng() * 0.09;
      const col: [number, number, number, number] = isLit
        ? [1.0, 0.44 + rng() * 0.14, 0.07, 1.0]
        : [0.46, 0.24, 0.09, 1.0];
      writePlate(b, i, ring, c, n, col, [1.0, 7.5 + rng() * 4.0, glow, isBigWing ? 0.58 : 0.72]);
    }
    return b;
  }

  if (sceneIndex === 4) {
    // ── turbo_digital_fault_planes (红光断层): Crisp 1-point perspective ruby glass slabs leaving black void eye at (-0.32, 0.08) ──
    const eyeX = -0.32;
    const eyeY = 0.08;
    for (let i = 0; i < FACET_COUNT; i++) {
      if (i >= 54) {
        const a = rng() * Math.PI * 2;
        const d = 0.25 + rng() * 0.9;
        const x = eyeX + Math.cos(a) * d;
        const y = eyeY + Math.sin(a) * d * 0.7;
        const ring = makeQuadRing([x, y, -1.8], [x + 0.04, y, -1.8], [x + 0.04, y + 0.02, -1.8], [x, y + 0.02, -1.8]);
        writePlate(b, i, ring, [x, y, -1.8], [0, 0, 1], [0.9, 0.02, 0.03, 0.0], [2.0, 6.0, 0.0, 0.0]);
        continue;
      }
      const ang = (i / 54) * Math.PI * 2 + (rng() - 0.5) * 0.18;
      const depthBand = rng();
      const zFar = -1.9 + depthBand * 0.95;
      const zNear = zFar + 0.65 + rng() * 1.15;
      const radDirX = Math.cos(ang);
      const radDirY = Math.sin(ang);
      const isHero = i < 20;
      const rInner = isHero ? 0.28 + rng() * 0.28 : 0.34 + rng() * 0.44;
      const rOuter = rInner + (isHero ? 0.38 + rng() * 0.68 : 0.18 + rng() * 0.38);

      const yOff = eyeY + radDirY * (0.12 + rng() * 0.62);
      const h = isHero ? 0.052 + rng() * 0.088 : 0.022 + rng() * 0.045;
      const x0 = eyeX + radDirX * rInner * 1.12;
      const x1 = eyeX + radDirX * rOuter * 1.72;
      const a: [number, number, number] = [x0, yOff - h, zFar];
      const b2: [number, number, number] = [x1, yOff - h * 1.24, zNear];
      const c2: [number, number, number] = [x1, yOff + h * 1.24, zNear];
      const d: [number, number, number] = [x0, yOff + h, zFar];

      const ring = makeQuadRing(a, b2, c2, d);
      const center = ringCenter(ring);
      const norm = faceNormal(a, b2, c2);
      const glow = isHero ? 0.62 + rng() * 0.58 : 0.16 + rng() * 0.28;
      const col: [number, number, number, number] = [0.98, 0.018, 0.032, 1.0];
      writePlate(b, i, ring, center, norm, col, [2.0, 5.8, glow, isHero ? 0.86 : 0.52]);
    }
    return b;
  }

  if (sceneIndex === 5) {
    // ── turbo_hex_pressure_cells (猩红蜂巢): Clean non-overlapping warped hexagonal honeycomb around (-0.48, 0.26) ──
    const coreX = -0.48;
    const coreY = 0.26;
    const placed: Array<[number, number, number, number]> = [];
    // Regular axial honeycomb closely packed around core eye (-0.34, 0.24)
    const R = 0.165;
    const hexW = R * Math.sqrt(3);
    const hexH = R * 1.5;
    for (let row = -5; row <= 5; row++) {
      for (let col = -7; col <= 9; col++) {
        const bx = col * hexW + (Math.abs(row) % 2 === 1 ? hexW * 0.5 : 0);
        const by = row * hexH;
        const dist = Math.hypot(bx, by);
        const scale = 0.62 + 0.55 * Math.pow(Math.min(dist, 1.8) / 1.8, 0.85);
        const cx = coreX + bx * 0.92;
        const cy = coreY + by * 0.92;
        if (Math.abs(cx) > 1.28 || Math.abs(cy) > 1.15) continue;
        // Pack tight edge-to-edge with crisp thin ruby seams!
        const localR = R * 0.96 * clamp(scale * 0.96, 0.62, 1.18);
        placed.push([cx, cy, localR, Math.PI / 6]);
      }
    }
    placed.sort((p1, p2) => Math.hypot(p1[0] - coreX, p1[1] - coreY) - Math.hypot(p2[0] - coreX, p2[1] - coreY));
    const activeHex = Math.min(placed.length, FACET_COUNT);

    for (let i = 0; i < FACET_COUNT; i++) {
      if (i >= activeHex) {
        const a = rng() * Math.PI * 2;
        const d = rng() * 0.18;
        const cx = coreX + Math.cos(a) * d;
        const cy = coreY + Math.sin(a) * d;
        const hexRing: Array<[number, number, number]> = [];
        for (let k = 0; k < 6; k++) hexRing.push([cx + Math.cos((k * Math.PI) / 3) * 0.015, cy + Math.sin((k * Math.PI) / 3) * 0.015, -0.4]);
        writePlate(b, i, hexRing, [cx, cy, -0.4], [0, 0, 1], [0.9, 0.02, 0.03, 0.0], [3.0, 6.0, 0.0, 0.0]);
        continue;
      }
      const [cx, cy, rad, rot] = placed[i];
      const dist = Math.hypot((cx - coreX) / 1.12, cy - coreY);
      const tilt = (1.0 - smoothstep(0.0, 1.45, dist)) * 0.36;
      const dirX = (cx - coreX) / (dist + 0.001);
      const dirY = (cy - coreY) / (dist + 0.001);
      const zBase = -0.30 + smoothstep(0.0, 1.35, dist) * 0.58;

      const hexRing: Array<[number, number, number]> = [];
      for (let k = 0; k < 6; k++) {
        const a = rot + (k * Math.PI) / 3;
        const lx = Math.cos(a) * rad * 0.94;
        const ly = Math.sin(a) * rad * 0.94;
        const lz = zBase + (lx * dirX + ly * dirY) * tilt;
        hexRing.push([cx + lx, cy + ly, lz]);
      }
      const n = faceNormal(hexRing[0], hexRing[1], hexRing[2]);
      const glow = 0.20 + 1.05 * Math.exp(-dist * dist * 5.2);
      const col: [number, number, number, number] = [0.96, 0.015, 0.03, 1.0];
      writePlate(b, i, hexRing, [cx, cy, zBase], n, col, [3.0, 6.8, glow, 0.98]);
    }
    return b;
  }

  if (sceneIndex === 6) {
    // ── custom_preset_1_graphite_strata (石墨层岩): Clean full-bleed sculpted matte-graphite architectural slabs (NDC [-1..+1]) ──
    const heroSlabs: Array<{
      pts: [[number, number, number], [number, number, number], [number, number, number], [number, number, number]];
      val: number;
      glow: number;
      tilt: [number, number, number];
    }> = [
      // Dark architectural backdrop slate
      { pts: [[-1.25, 1.15, -0.4], [1.25, 1.15, -0.4], [1.25, -1.15, -0.4], [-1.25, -1.15, -0.4]], val: 0.14, glow: 0.0, tilt: [0.05, 0.1, 1] },
      // Broad upper-left matte silver diagonal strata fans converging smoothly to (0.14, 0.14)
      { pts: [[-1.25, 1.15, 0.18], [-0.15, 1.15, 0.12], [0.16, 0.16, 0.02], [-1.25, 0.88, 0.22]], val: 0.42, glow: 0.26, tilt: [-0.32, 0.40, 0.86] },
      { pts: [[-1.25, 0.88, 0.22], [0.16, 0.16, 0.04], [0.04, 0.06, -0.02], [-1.25, 0.60, 0.18]], val: 0.82, glow: 0.78, tilt: [-0.48, 0.52, 0.70] },
      { pts: [[-1.25, 0.60, 0.18], [0.04, 0.06, 0.00], [-0.10, -0.08, -0.06], [-1.25, 0.28, 0.14]], val: 0.44, glow: 0.40, tilt: [-0.26, 0.34, 0.90] },
      { pts: [[-1.25, 0.28, 0.14], [-0.10, -0.08, -0.04], [-0.34, -0.28, -0.10], [-1.25, -0.18, 0.08]], val: 0.28, glow: 0.22, tilt: [0.18, -0.22, 0.96] },
      { pts: [[-1.25, -0.18, 0.16], [-0.34, -0.28, 0.00], [-0.68, -1.15, 0.12], [-1.25, -1.15, 0.20]], val: 0.56, glow: 0.58, tilt: [-0.42, 0.40, 0.81] },
      // Upper-center-right crisp dark folded roof planes
      { pts: [[-0.18, 1.15, 0.14], [1.25, 1.15, 0.18], [1.25, 0.38, 0.04], [0.14, 0.16, -0.04]], val: 0.28, glow: 0.20, tilt: [0.22, -0.18, 0.96] },
      { pts: [[0.14, 0.16, 0.08], [1.25, 0.38, 0.16], [1.25, -0.04, 0.02], [-0.04, -0.08, -0.02]], val: 0.24, glow: 0.22, tilt: [0.12, -0.30, 0.94] },
      // Right sleek matte-graphite terraced slabs
      { pts: [[-0.04, -0.08, 0.10], [1.25, -0.04, 0.18], [1.25, -0.52, 0.06], [0.06, -0.44, -0.04]], val: 0.20, glow: 0.20, tilt: [0.24, -0.22, 0.94] },
      { pts: [[0.06, -0.44, 0.12], [1.25, -0.52, 0.20], [1.25, -1.15, 0.10], [-0.28, -1.15, 0.00]], val: 0.16, glow: 0.14, tilt: [0.16, -0.14, 0.97] },
      // Central hero faceted wedge + ascending lower-left blade
      { pts: [[-0.36, 0.42, 0.24], [0.16, 0.16, 0.14], [-0.08, -0.06, 0.02], [-0.42, 0.08, 0.08]], val: 0.90, glow: 0.85, tilt: [-0.56, 0.46, 0.68] },
      { pts: [[-0.92, -1.15, 0.22], [0.06, -0.04, 0.18], [-0.14, -0.16, 0.04], [-1.18, -1.15, 0.16]], val: 0.84, glow: 0.82, tilt: [-0.46, 0.50, 0.73] },
      { pts: [[-0.70, -1.15, 0.16], [0.06, -0.08, 0.12], [0.02, -0.44, 0.02], [-0.30, -1.15, 0.06]], val: 0.42, glow: 0.44, tilt: [-0.22, 0.36, 0.91] },
      // Razor silver crease specular strips
      { pts: [[-1.25, 0.89, 0.26], [0.18, 0.17, 0.16], [0.14, 0.14, 0.12], [-1.25, 0.84, 0.22]], val: 1.0, glow: 0.98, tilt: [-0.62, 0.62, 0.48] },
      { pts: [[-0.94, -1.15, 0.24], [0.08, -0.02, 0.20], [0.04, -0.06, 0.16], [-0.99, -1.15, 0.20]], val: 1.0, glow: 0.96, tilt: [-0.62, 0.62, 0.48] },
      { pts: [[-0.38, 0.43, 0.26], [0.18, 0.17, 0.18], [0.14, 0.13, 0.14], [-0.40, 0.38, 0.22]], val: 1.0, glow: 0.92, tilt: [-0.56, 0.56, 0.60] },
    ];

    for (let i = 0; i < FACET_COUNT; i++) {
      if (i < heroSlabs.length) {
        const hs = heroSlabs[i];
        const ring = makeQuadRing(hs.pts[0], hs.pts[1], hs.pts[2], hs.pts[3]);
        const c = ringCenter(ring);
        writePlate(b, i, ring, c, hs.tilt, [hs.val, hs.val, hs.val, 1.0], [4.0, 6.2, hs.glow, 1.0]);
      } else {
        // Tuck remaining 162 morph-pool plates invisibly along the main diagonal crease
        const u = rng();
        const x = mix(-1.45, 0.95, u);
        const y = mix(0.65, -0.22, u) + (rng() - 0.5) * 0.25;
        const ring = makeQuadRing([x, y, -0.2], [x + 0.04, y, -0.2], [x + 0.04, y + 0.02, -0.2], [x, y + 0.02, -0.2]);
        writePlate(b, i, ring, [x, y, -0.2], [0, 0, 1], [0.5, 0.5, 0.5, 0.0], [4.0, 6.0, 0.0, 0.0]);
      }
    }
    return b;
  }

  // ── Non-facet scenes (0, 1, 2, 7, 8): Plates gracefully fold & collapse along the target's main contour ──
  for (let i = 0; i < FACET_COUNT; i++) {
    const t = i / FACET_COUNT;
    let cx = 0, cy = 0, cz = -0.3;
    let ang = 0;
    let col: [number, number, number] = [0.2, 0.5, 1.0];
    if (sceneIndex === 0) {
      const [ox, oy] = orbitalPoint(t * Math.PI * 2, (i % 7) / 6);
      cx = ox; cy = oy; ang = t * Math.PI * 2 + 1.0;
      col = [0.15, 0.58, 1.0];
    } else if (sceneIndex === 1) {
      const h = CONSTELLATION_HUBS[i % CONSTELLATION_HUBS.length];
      cx = h[0]; cy = h[1]; ang = rng() * Math.PI * 2;
      col = [0.22, 0.56, 1.0];
    } else if (sceneIndex === 2) {
      cx = mix(-0.45, 0.45, t) + (rng() - 0.5) * 0.25;
      cy = mix(0.60, -0.50, t) + (rng() - 0.5) * 0.20;
      ang = -0.78;
      col = [1.0, 0.42, 0.10];
    } else if (sceneIndex === 7) {
      cx = (rng() - 0.5) * 2.2;
      cy = Math.sin(cx * 2.2) * 0.45 + (rng() - 0.5) * 0.55;
      ang = Math.cos(cx * 2.2) * 0.6;
      col = [0.12, 0.92, 0.58];
    } else {
      const wp = purpleWavePoint(t, 0.5);
      cx = wp[0]; cy = wp[1]; cz = wp[2]; ang = 0.25;
      col = [0.68, 0.34, 1.0];
    }
    const r = 0.008;
    const ca = Math.cos(ang) * r, sa = Math.sin(ang) * r;
    const ring = makeTriRing([cx + ca, cy + sa, cz], [cx - sa, cy + ca, cz], [cx - ca, cy - sa, cz]);
    writePlate(b, i, ring, [cx, cy, cz], [0, 0, 1], [col[0], col[1], col[2], 0], [0, 6.0, 0.0, 0.0]);
  }
  return b;
}

// ── Build RIBBON Buffers (Layer 3: 96 continuous curved luminous strands) ──
export function buildRibbonSceneData(sceneIndex: number): RibbonSceneBuffers {
  const b: RibbonSceneBuffers = {
    pos: new Float32Array(RIBBON_TOTAL_VERTS * 3),
    next: new Float32Array(RIBBON_TOTAL_VERTS * 3),
    col: new Float32Array(RIBBON_TOTAL_VERTS * 4),
    width: new Float32Array(RIBBON_TOTAL_VERTS),
  };
  const rng = mulberry32(0x33aa9911 + sceneIndex * 1301);

  // Helper: write a strand defined by a parametric sampler
  const writeStrand = (
    sIdx: number,
    sampler: (u: number) => [number, number, number],
    colorFn: (u: number) => [number, number, number, number],
    widthFn: (u: number) => number,
  ) => {
    const pts: Array<[number, number, number]> = [];
    const cols: Array<[number, number, number, number]> = [];
    const ws: number[] = [];
    for (let i = 0; i < RIBBON_SEGMENTS; i++) {
      const u = i / (RIBBON_SEGMENTS - 1);
      pts.push(sampler(u));
      cols.push(colorFn(u));
      ws.push(widthFn(u));
    }
    let vi = sIdx * RIBBON_VERTS_PER_STRAND;
    for (let i = 0; i < RIBBON_SEGMENTS - 1; i++) {
      const p0 = pts[i], p1 = pts[i + 1];
      const p2 = pts[Math.min(i + 2, RIBBON_SEGMENTS - 1)];
      const c0 = cols[i], c1 = cols[i + 1];
      const w0 = ws[i], w1 = ws[i + 1];
      const verts: Array<[[number, number, number], [number, number, number], [number, number, number, number], number]> = [
        [p0, p1, c0, w0], [p0, p1, c0, w0], [p1, p2, c1, w1],
        [p0, p1, c0, w0], [p1, p2, c1, w1], [p1, p2, c1, w1],
      ];
      for (const [cp, np, cc, cw] of verts) {
        b.pos[vi * 3] = cp[0]; b.pos[vi * 3 + 1] = cp[1]; b.pos[vi * 3 + 2] = cp[2];
        b.next[vi * 3] = np[0]; b.next[vi * 3 + 1] = np[1]; b.next[vi * 3 + 2] = np[2];
        b.col[vi * 4] = cc[0]; b.col[vi * 4 + 1] = cc[1]; b.col[vi * 4 + 2] = cc[2]; b.col[vi * 4 + 3] = cc[3];
        b.width[vi] = cw;
        vi++;
      }
    }
  };

  if (sceneIndex === 0) {
    // ── office_orbital_focus (星轨聚焦): 96 concentric pinched sapphire hairline arcs ──
    for (let s = 0; s < RIBBON_STRANDS; s++) {
      const rNorm = Math.pow(s / (RIBBON_STRANDS - 1), 1.05);
      const isHero = s === 2 || s === 14 || s === 22 || s === 28;
      const startAng = rng() * Math.PI * 2;
      const arcSpan = isHero ? Math.PI * 1.92 : Math.PI * (0.95 + rng() * 0.95);
      const baseAlpha = isHero ? 0.85 : (0.08 + 0.24 * Math.exp(-Math.pow((rNorm - 0.14) / 0.28, 2)));
      writeStrand(
        s,
        (u) => {
          const [ox, oy] = orbitalPoint(startAng + u * arcSpan, rNorm);
          return [ox, oy, 0];
        },
        (u) => {
          const a = startAng + u * arcSpan;
          // Bright electric sapphire caustic along upper-left curve (~130°-225°)
          const caustic = Math.pow(Math.max(0, Math.cos(a - 2.65)), 2.8);
          const intensity = 0.28 + 1.35 * caustic * (isHero ? 1.3 : 0.72);
          const cyan = 0.42 + 0.48 * caustic;
          return [0.06 + 0.28 * caustic, cyan * intensity, 1.05 * intensity, baseAlpha * (0.35 + 0.85 * caustic)];
        },
        () => (isHero ? 2.4 : 1.05 + rng() * 0.65),
      );
    }
    return b;
  }

  if (sceneIndex === 1) {
    // ── office_constellation_flow (星图流线): Graceful gravity bridges + sweeping right-side silk galaxy stream ──
    for (let s = 0; s < RIBBON_STRANDS; s++) {
      if (s < CONSTELLATION_LINKS.length * 2) {
        const [aIdx, bIdx, bend] = CONSTELLATION_LINKS[Math.floor(s / 2)];
        const pA = CONSTELLATION_HUBS[aIdx];
        const pB = CONSTELLATION_HUBS[bIdx];
        const midX = (pA[0] + pB[0]) * 0.5;
        const midY = (pA[1] + pB[1]) * 0.5;
        const dx = pB[0] - pA[0], dy = pB[1] - pA[1];
        const perpScale = bend + (s % 2 === 1 ? 0.08 : -0.04);
        const ctrl: [number, number] = [midX - dy * perpScale, midY + dx * perpScale];
        const bright = aIdx === 0 ? 0.48 : 0.22;
        writeStrand(
          s,
          (u) => {
            const [x, y] = evalQuadBezier([pA[0], pA[1]], ctrl, [pB[0], pB[1]], u);
            return [x, y, 0];
          },
          (u) => {
            const hubBoost = aIdx === 0 ? Math.exp(-u * 3.2) * 0.9 : 0.2;
            return [0.12 + 0.25 * hubBoost, 0.42 + 0.42 * hubBoost, 1.0 + 0.4 * hubBoost, bright * (0.45 + 0.75 * hubBoost)];
          },
          () => (aIdx === 0 && s % 2 === 0 ? 1.55 : 0.90),
        );
      } else {
        // Delicate gossamer silk streams sweeping toward upper-right
        const t = (s - CONSTELLATION_LINKS.length * 2) / (RIBBON_STRANDS - CONSTELLATION_LINKS.length * 2);
        const spread = (t - 0.5) * 0.62;
        const p0: [number, number] = [-0.01 + spread * 0.22, -0.39 - Math.abs(spread) * 0.18];
        const ctrl: [number, number] = [0.68 + spread * 0.55, -0.15 + spread * 0.75];
        const p2: [number, number] = [1.58, 0.78 + spread * 0.92];
        writeStrand(
          s,
          (u) => {
            const [x, y] = evalQuadBezier(p0, ctrl, p2, u);
            return [x, y + Math.sin(u * 6.2 + t * 8.0) * 0.04, 0];
          },
          (u) => [0.05, 0.26 + 0.18 * (1 - u), 0.95, (0.04 + 0.09 * (1 - Math.abs(t - 0.5) * 1.8)) * Math.sin(u * Math.PI)],
          () => 0.72 + rng() * 0.38,
        );
      }
    }
    return b;
  }

  if (sceneIndex === 8) {
    // ── custom_preset_3_purple_filaments (极光紫丝): Gossamer airy violet-indigo wave mesh ──
    for (let s = 0; s < RIBBON_STRANDS; s++) {
      const strandNorm = s / (RIBBON_STRANDS - 1);
      const isSpine = s % 11 === 0;
      const alpha = isSpine ? 0.28 : 0.065 + 0.085 * (1.0 - Math.abs(strandNorm - 0.5) * 1.6);
      writeStrand(
        s,
        (u) => purpleWavePoint(u, strandNorm),
        (u) => {
          const crest = Math.exp(-Math.pow((u - 0.30) / 0.15, 2)) + 0.85 * Math.exp(-Math.pow((u - 0.60) / 0.16, 2));
          const mixIndigo = Math.abs(strandNorm - 0.5) * 2.0;
          return [
            mix(0.56, 0.22, mixIndigo) * (0.55 + 0.65 * crest),
            mix(0.14, 0.06, mixIndigo) * (0.55 + 0.65 * crest),
            1.15 * (0.62 + 0.48 * crest),
            alpha * (0.36 + 0.72 * crest),
          ];
        },
        () => (isSpine ? 1.05 : 0.68),
      );
    }
    return b;
  }

  // ── Subtle luminous guide filaments for other scenes (keeps morphing 100% continuous!) ──
  for (let s = 0; s < RIBBON_STRANDS; s++) {
    const t = s / (RIBBON_STRANDS - 1);
    if (sceneIndex === 4) {
      // Crimson radial speed warp streaks from vanishing eye (-0.32, 0.08)
      const ang = t * Math.PI * 2;
      const r0 = 0.24 + rng() * 0.24;
      const r1 = r0 + 0.45 + rng() * 1.15;
      writeStrand(
        s,
        (u) => [-0.32 + Math.cos(ang) * mix(r0, r1, u), 0.08 + Math.sin(ang) * mix(r0, r1, u), 0],
        (u) => [1.0, 0.02, 0.04, (0.025 + 0.08 * (s % 6 === 0 ? 1 : 0.25)) * Math.sin(u * Math.PI)],
        () => 0.85,
      );
    } else if (sceneIndex === 7) {
      // Keep liquid jade surface completely pure (hide straight guide lines until morph!)
      writeStrand(
        s,
        (u) => [mix(-1.55, 1.55, u), Math.sin(u * Math.PI * 2 + t * 6.0) * 0.45, 0],
        () => [0.12, 0.90, 0.56, 0.0],
        () => 0.6,
      );
    } else {
      // Quietly fade into focal contour so mesh/volumetric hero dominates cleanly
      const ang = t * Math.PI * 2;
      const colRgb: [number, number, number] =
        sceneIndex === 2 ? [1.0, 0.38, 0.08]
        : sceneIndex === 3 ? [1.0, 0.56, 0.16]
        : sceneIndex === 5 ? [1.0, 0.06, 0.08]
        : [0.85, 0.88, 0.92];
      writeStrand(
        s,
        (u) => [Math.cos(ang + u * 0.4) * (0.28 + 0.2 * u), Math.sin(ang + u * 0.4) * (0.28 + 0.2 * u), 0],
        () => [colRgb[0], colRgb[1], colRgb[2], sceneIndex === 6 ? 0.0 : 0.015],
        () => 0.8,
      );
    }
  }
  return b;
}

// ── Build PARTICLE Buffers (Layer 4: 16,384 persistent micro-particles & 4-pt star flares) ──
export function buildParticleSceneData(sceneIndex: number): ParticleSceneBuffers {
  const b: ParticleSceneBuffers = {
    pos: new Float32Array(PARTICLE_COUNT * 3),
    col: new Float32Array(PARTICLE_COUNT * 3),
    meta: new Float32Array(PARTICLE_COUNT * 4), // size, alpha, flareType, phase
  };
  const rng = mulberry32(0x9a8b7c6d + sceneIndex * 2029);

  const setP = (i: number, x: number, y: number, z: number, r: number, g: number, bl: number, sz: number, a: number, flare = 0) => {
    b.pos[i * 3] = x; b.pos[i * 3 + 1] = y; b.pos[i * 3 + 2] = z;
    b.col[i * 3] = r; b.col[i * 3 + 1] = g; b.col[i * 3 + 2] = bl;
    b.meta[i * 4] = sz; b.meta[i * 4 + 1] = a; b.meta[i * 4 + 2] = flare; b.meta[i * 4 + 3] = rng();
  };

  if (sceneIndex === 0) {
    // ── office_orbital_focus (星轨聚焦): Ultra-fine dotted concentric sapphire stippling + 2 distant stars ──
    setP(0, 0.05, 0.92, 0.0, 0.45, 0.78, 1.35, 16, 0.92, 1.0);
    setP(1, -0.62, -0.85, 0.0, 0.35, 0.65, 1.25, 14, 0.78, 1.0);
    for (let i = 2; i < PARTICLE_COUNT; i++) {
      if (i > PARTICLE_COUNT - 320) {
        setP(i, (rng() - 0.5) * 3.1, (rng() - 0.5) * 1.9, -0.4, 0.25, 0.55, 1.0, 1.1 + rng() * 1.4, 0.08 + rng() * 0.22);
        continue;
      }
      // Cluster tightly near inner bright orbital band + diffuse outer halo rings
      const rPick = rng();
      const ringNorm = rPick < 0.36 ? rng() * 0.14 : Math.pow(rng(), 1.18);
      const ang = rng() * Math.PI * 2;
      const jitter = (rng() - 0.5) * (0.012 + 0.045 * ringNorm);
      const [ox, oy] = orbitalPoint(ang, clamp(ringNorm + jitter, 0, 1.05));
      // Intense glowing sapphire crescent on upper-left arc (~125°-225°)
      const caustic = Math.pow(Math.max(0, Math.cos(ang - 2.68)), 2.5);
      const bandBoost = Math.exp(-Math.pow((ringNorm - 0.06) / 0.09, 2)) * 1.4 + Math.exp(-Math.pow((ringNorm - 0.34) / 0.06, 2)) * 0.65;
      const br = clamp(0.14 + caustic * 0.92 * (0.4 + 0.85 * bandBoost), 0.08, 1.65);
      const isSpark = caustic > 0.65 && rng() < 0.09;
      setP(
        i, ox, oy, (rng() - 0.5) * 0.2,
        0.10 + 0.42 * br * 0.55,
        0.48 + 0.55 * br * 0.72,
        1.15 * br,
        isSpark ? 2.8 : 1.1 + rng() * 1.45,
        clamp(0.16 + 0.55 * br * (0.45 + 0.55 * (1 - ringNorm)), 0.05, 0.92),
      );
    }
    return b;
  }

  if (sceneIndex === 1) {
    // ── office_constellation_flow (星图流线): 14 bright 4-point star hubs + flowing filament dust ──
    for (let h = 0; h < CONSTELLATION_HUBS.length; h++) {
      const [hx, hy, strength] = CONSTELLATION_HUBS[h];
      setP(h, hx, hy, 0.1, 0.55 + 0.4 * strength, 0.82 + 0.18 * strength, 1.45, h === 0 ? 52 : 16 + 18 * strength, h === 0 ? 1.0 : 0.88, 1.0);
    }
    for (let i = CONSTELLATION_HUBS.length; i < PARTICLE_COUNT; i++) {
      if (i < 11000) {
        const [aIdx, bIdx, bend] = CONSTELLATION_LINKS[i % CONSTELLATION_LINKS.length];
        const pA = CONSTELLATION_HUBS[aIdx];
        const pB = CONSTELLATION_HUBS[bIdx];
        const u = rng();
        const midX = (pA[0] + pB[0]) * 0.5, midY = (pA[1] + pB[1]) * 0.5;
        const dx = pB[0] - pA[0], dy = pB[1] - pA[1];
        const ctrl: [number, number] = [midX - dy * bend, midY + dx * bend];
        const [bx, by] = evalQuadBezier([pA[0], pA[1]], ctrl, [pB[0], pB[1]], u);
        const spread = (rng() - 0.5) * 0.022;
        const hubGlow = aIdx === 0 ? Math.exp(-u * 2.8) * 1.1 : 0.25;
        setP(i, bx + spread, by + spread, 0, 0.14 + 0.3 * hubGlow, 0.48 + 0.4 * hubGlow, 1.1 + 0.3 * hubGlow, 1.0 + rng() * 1.5, clamp(0.08 + 0.38 * hubGlow + rng() * 0.16, 0.04, 0.72));
      } else {
        // Sparse deep-space stars
        setP(i, (rng() - 0.5) * 3.1, (rng() - 0.5) * 1.9, -0.3, 0.35, 0.65, 1.15, rng() < 0.015 ? 7 : 1.0 + rng() * 1.4, 0.08 + rng() * 0.32, rng() < 0.012 ? 1 : 0);
      }
    }
    return b;
  }

  if (sceneIndex === 2) {
    // ── game_volumetric_cloud (炽焰星云): Cosmic stars + glowing volcanic ember sparks along the rift ──
    for (let i = 0; i < PARTICLE_COUNT; i++) {
      if (i < 12000) {
        const u = rng();
        const cx = mix(-0.62, 0.68, u) + (rng() - 0.5) * 0.95;
        const cy = mix(0.76, -0.68, u) + (rng() - 0.5) * 0.65;
        const hot = Math.exp(-Math.pow(cx - -0.06, 2) * 3.2 - Math.pow(cy - 0.08, 2) * 3.2);
        setP(
          i, cx, cy, (rng() - 0.5) * 0.3,
          1.1 + 0.4 * hot, 0.36 + 0.55 * hot, 0.08 + 0.25 * hot,
          0.95 + rng() * (rng() < 0.04 ? 3.2 : 1.3),
          clamp(0.035 + 0.28 * hot + (rng() < 0.03 ? 0.38 : 0.02), 0.02, 0.78),
        );
      } else {
        // Crisp distant white-gold cosmic starfield
        const star = rng() < 0.008;
        setP(i, (rng() - 0.5) * 3.15, (rng() - 0.5) * 1.95, -0.5, 1.0, 0.85, 0.72, star ? 8 : 0.95 + rng() * 1.2, 0.05 + rng() * 0.28, star ? 1 : 0);
      }
    }
    return b;
  }

  if (sceneIndex === 3) {
    // ── game_facet_arena (琥珀晶面): Swirling molten amber dust & specular micro-sparks in central chasm ──
    for (let i = 0; i < PARTICLE_COUNT; i++) {
      const ang = rng() * Math.PI * 2;
      const dist = Math.pow(rng(), 1.45) * 1.15;
      const x = Math.cos(ang) * dist * 1.15 - 0.16;
      const y = Math.sin(ang) * dist * 0.76;
      const core = Math.exp(-dist * dist * 4.0);
      const isSpark = rng() < 0.04;
      setP(
        i, x, y, (rng() - 0.5) * 0.45,
        1.15, 0.46 + 0.48 * core, 0.08 + 0.28 * core,
        isSpark ? 2.6 + rng() * 2.0 : 0.95 + rng() * 1.25,
        clamp(0.04 + 0.38 * core * (isSpark ? 1.8 : 0.65), 0.02, 0.82),
      );
    }
    return b;
  }

  if (sceneIndex === 4) {
    // ── turbo_digital_fault_planes (红光断层): High-speed crimson dust radiating from (-0.32, 0.08) ──
    for (let i = 0; i < PARTICLE_COUNT; i++) {
      const ang = rng() * Math.PI * 2;
      const dist = 0.16 + Math.pow(rng(), 0.9) * 1.75;
      const x = -0.32 + Math.cos(ang) * dist * 1.25;
      const y = 0.08 + Math.sin(ang) * dist * 0.82;
      const br = smoothstep(0.16, 0.55, dist) * (0.45 + 0.55 * rng());
      setP(i, x, y, (rng() - 0.5) * 0.4, 1.15 * br, 0.05 + 0.12 * rng(), 0.08, 0.9 + rng() * 1.5, clamp(0.03 + 0.22 * br, 0.02, 0.56));
    }
    return b;
  }

  if (sceneIndex === 5) {
    // ── turbo_hex_pressure_cells (猩红蜂巢): Molten ruby micro-sparks in vortex core (-0.32, 0.26) ──
    for (let i = 0; i < PARTICLE_COUNT; i++) {
      const ang = rng() * Math.PI * 2;
      const dist = Math.pow(rng(), 1.85) * 1.1;
      const x = -0.32 + Math.cos(ang) * dist * 1.1;
      const y = 0.26 + Math.sin(ang) * dist * 0.92;
      const core = Math.exp(-dist * dist * 6.2);
      setP(i, x, y, (rng() - 0.5) * 0.2, 1.25, 0.08 + 0.24 * core, 0.06 + 0.10 * core, 1.0 + rng() * 2.1, clamp(0.02 + 0.42 * core, 0.015, 0.72));
    }
    return b;
  }

  if (sceneIndex === 6) {
    // ── custom_preset_1_graphite_strata (石墨层岩): Restrained monochrome brushed-silver dust glints ──
    for (let i = 0; i < PARTICLE_COUNT; i++) {
      const active = rng() < 0.10;
      setP(
        i, (rng() - 0.5) * 3.0, (rng() - 0.5) * 1.85, (rng() - 0.5) * 0.2,
        0.85, 0.88, 0.92,
        0.95 + rng() * 1.2,
        active ? 0.04 + rng() * 0.12 : 0.0,
      );
    }
    return b;
  }

  if (sceneIndex === 7) {
    // ── custom_preset_2_liquid_jade (液态翡翠): Crisp mint-emerald specular sparkle points on wet ridges ──
    for (let i = 0; i < PARTICLE_COUNT; i++) {
      const active = rng() < 0.26;
      const x = (rng() - 0.5) * 2.85;
      const y = (rng() - 0.5) * 1.78;
      const focus = Math.exp(-((x + 0.22) ** 2 + (y - 0.18) ** 2) * 1.6);
      setP(
        i, x, y, 0.05,
        0.35 + 0.5 * focus, 1.08, 0.68 + 0.25 * focus,
        1.0 + rng() * (rng() < 0.06 ? 2.4 : 1.1),
        active ? clamp(0.03 + 0.22 * focus, 0.02, 0.48) : 0.0,
      );
    }
    return b;
  }

  // ── custom_preset_3_purple_filaments (极光紫丝): Dotted silk wave mesh + luminous energy beads + iconic top-right 4-pt violet star! ──
  setP(0, 0.90, 0.66, 0.1, 0.92, 0.24, 1.55, 58, 1.0, 1.0); // Squarely framed upper-right violet flare!
  setP(1, 0.18, 0.74, 0.05, 0.72, 0.34, 1.35, 13, 0.65, 1.0);
  setP(2, -0.58, -0.52, 0.05, 0.62, 0.28, 1.28, 14, 0.72, 1.0);
  // Luminous pearl-violet energy beads spaced along bright wave crest
  for (let k = 3; k < 32; k++) {
    const u = 0.12 + ((k - 3) / 28) * 0.76 + (rng() - 0.5) * 0.015;
    const strandPick = k % 2 === 0 ? 0.48 : 0.20 + rng() * 0.60;
    const [wx, wy, wz] = purpleWavePoint(u, strandPick);
    setP(k, wx, wy, wz, 0.80, 0.42, 1.45, 5 + rng() * 6, 0.65 + rng() * 0.25, 1.0);
  }
  for (let i = 32; i < PARTICLE_COUNT; i++) {
    const u = rng();
    const strandNorm = rng();
    const [wx, wy, wz] = purpleWavePoint(u, strandNorm);
    const jx = (rng() - 0.5) * 0.010;
    const jy = (rng() - 0.5) * 0.010;
    const crest = Math.exp(-Math.pow((u - 0.30) / 0.16, 2)) + 0.85 * Math.exp(-Math.pow((u - 0.60) / 0.17, 2));
    const mixIndigo = Math.abs(strandNorm - 0.5) * 2.0;
    const isBead = rng() < 0.022;
    setP(
      i, wx + jx, wy + jy, wz,
      mix(0.62, 0.24, mixIndigo) * (0.55 + 0.70 * crest),
      mix(0.18, 0.08, mixIndigo) * (0.55 + 0.65 * crest),
      1.18 * (0.68 + 0.48 * crest),
      isBead ? 2.6 + rng() * 1.4 : 0.95 + rng() * 1.1,
      clamp(0.10 + 0.38 * crest * (1.0 - 0.45 * mixIndigo) + (isBead ? 0.26 : 0), 0.03, 0.76),
    );
  }
  return b;
}
