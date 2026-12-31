// XISURA BG Studio v4 (Pass 2 Cinema-Grade Rewrite) — 6 Unleashed Real-Time GPU Worlds
// Strict Linear HDR (RGBA16F) -> 3-Level Dual-Kawase Bloom -> Single-Encode AgX -> Triangular CC0 Blue-Noise Dither.

export const V4_FULLSCREEN_VERT = `#version 300 es
precision highp float;

out vec2 vUv;

void main() {
  vec2 pos = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2);
  vUv = pos;
  gl_Position = vec4(pos * 2.0 - 1.0, 0.0, 1.0);
}
`;

const COMMON_GLSL = `
const float PI = 3.14159265359;

mat2 rot2(float a) {
  float c = cos(a);
  float s = sin(a);
  return mat2(c, -s, s, c);
}

float hash21(vec2 p) {
  p = fract(p * vec2(234.34, 435.345));
  p += dot(p, p + 34.23);
  return fract(p.x * p.y);
}

float hash31(vec3 p) {
  p = fract(p * 0.1031);
  p += dot(p, p.zyx + 31.32);
  return fract((p.x + p.y) * p.z);
}

float vnoise2(vec2 p) {
  vec2 i = floor(p);
  vec2 f = fract(p);
  vec2 u = f * f * (3.0 - 2.0 * f);
  return mix(
    mix(hash21(i), hash21(i + vec2(1.0, 0.0)), u.x),
    mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), u.x),
    u.y
  );
}

float vnoise3(vec3 p) {
  vec3 i = floor(p);
  vec3 f = fract(p);
  vec3 u = f * f * (3.0 - 2.0 * f);
  float n000 = hash31(i + vec3(0,0,0));
  float n100 = hash31(i + vec3(1,0,0));
  float n010 = hash31(i + vec3(0,1,0));
  float n110 = hash31(i + vec3(1,1,0));
  float n001 = hash31(i + vec3(0,0,1));
  float n101 = hash31(i + vec3(1,0,1));
  float n011 = hash31(i + vec3(0,1,1));
  float n111 = hash31(i + vec3(1,1,1));
  return mix(
    mix(mix(n000, n100, u.x), mix(n010, n110, u.x), u.y),
    mix(mix(n001, n101, u.x), mix(n011, n111, u.x), u.y),
    u.z
  );
}

float fbm2(vec2 p) {
  float sum = 0.0;
  float amp = 0.5;
  mat2 m = mat2(0.80, 0.60, -0.60, 0.80);
  for (int i = 0; i < 5; i++) {
    sum += amp * vnoise2(p);
    p = m * p * 2.03 + vec2(1.7, 9.2);
    amp *= 0.5;
  }
  return sum;
}

float fbm3(vec3 p) {
  float sum = 0.0;
  float amp = 0.52;
  for (int i = 0; i < 4; i++) {
    sum += amp * vnoise3(p);
    p = p * 2.06 + vec3(3.1, 7.7, 5.3);
    amp *= 0.5;
  }
  return sum;
}

vec3 starField(vec3 dir, float density, float brightness) {
  vec3 col = vec3(0.0);
  for (int layer = 0; layer < 2; layer++) {
    float scale = layer == 0 ? 118.0 : 230.0;
    vec3 p = dir * scale;
    vec3 cell = floor(p);
    vec3 f = fract(p) - 0.5;
    float r = hash31(cell + float(layer) * 71.3);
    if (r > density) {
      vec3 off = (vec3(fract(r * 13.7), fract(r * 27.3), fract(r * 41.1)) - 0.5) * 0.48;
      float d = length(f - off);
      float s = exp(-d * d * (layer == 0 ? 110.0 : 160.0));
      float tint = fract(r * 91.7);
      vec3 sCol = mix(vec3(0.72, 0.86, 1.0), vec3(1.0, 0.88, 0.72), tint);
      col += sCol * s * brightness * (layer == 0 ? 1.0 : 0.52) * smoothstep(density, 1.0, r);
    }
  }
  return col;
}

vec3 palette3(float t, vec3 deepC, vec3 midC, vec3 hotC) {
  float u = clamp(t, 0.0, 1.0);
  vec3 c1 = mix(deepC, midC, smoothstep(0.0, 0.52, u));
  return mix(c1, hotC, smoothstep(0.45, 1.0, u));
}

float smin(float a, float b, float k) {
  float h = max(k - abs(a - b), 0.0) / k;
  return min(a, b) - h * h * k * 0.25;
}

float revSmooth(float lo, float hi, float x) {
  return 1.0 - smoothstep(lo, hi, x);
}
`;

// ── WORLD 0: 引力日冕 (Interstellar Gargantua — Properly Framed, Pure Pitch-Black Shadow Hole!) ──
export const WORLD_0_SINGULARITY_FRAG = `#version 300 es
precision highp float;

in vec2 vUv;
out vec4 fragColor;

uniform vec2 uResolution;
uniform float uTime;
uniform float uFlowTime;
uniform vec2 uPointer;
uniform vec3 uDeep;
uniform vec3 uMid;
uniform vec3 uHot;
uniform float uEnergy;
uniform float uTurb;
uniform float uTilt;
uniform sampler2D uBlueNoise;

${COMMON_GLSL}

void main() {
  float aspect = uResolution.x / max(uResolution.y, 1.0);
  vec2 uv = (vUv * 2.0 - 1.0);
  uv.x *= aspect;

  // Pulled back cleanly so the ENTIRE majestic Gargantua halo + photon ring + dark cosmic void frame hero space!
  vec3 camPos = vec3(1.25 + uPointer.x * 0.35, 1.48 + uPointer.y * 0.22 + uTilt * 2.0, 11.4);
  vec3 target = vec3(0.68, -0.05, 0.0);
  vec3 fwd = normalize(target - camPos);
  vec3 right = normalize(cross(fwd, vec3(0.0, 1.0, 0.0)));
  vec3 up = cross(right, fwd);
  vec3 rd = normalize(fwd * 2.10 + right * uv.x + up * uv.y);

  mat2 tiltM = rot2(0.19 + uTilt * 0.38);
  camPos.xy = tiltM * camPos.xy;
  rd.xy = tiltM * rd.xy;

  float bn = texture(uBlueNoise, mod(gl_FragCoord.xy, 64.0) / 64.0).r;
  vec3 pos = camPos;
  vec3 vel = rd;
  float rs = 1.05;
  float hitHorizon = 0.0;
  vec3 accum = vec3(0.0);
  float trans = 1.0;
  float photonRing = 0.0;

  for (int i = 0; i < 82; i++) {
    float r = length(pos);
    if (r < rs) { hitHorizon = 1.0; break; }
    if (r > 24.0) break;

    float stepSz = clamp(0.05 + r * 0.052, 0.05, 0.52);
    if (i == 0) stepSz *= (0.45 + 0.55 * bn);

    float grav = 1.78 / max(r * r * r, 0.28);
    vel = normalize(vel - pos * (grav * stepSz));
    vec3 nextPos = pos + vel * stepSz;

    // Razor-thin blazing photon sphere ring hugging event horizon edge
    float rDiff = r - rs * 1.16;
    photonRing += exp(-rDiff * rDiff * 240.0) * stepSz * 0.095;

    // Thin swirling Keplerian accretion disk
    float radial = length(pos.xz);
    bool crossed = (pos.y * nextPos.y < 0.0);
    if ((crossed || abs(pos.y) < 0.08) && radial > rs * 1.48 && radial < 4.95) {
      float tP = crossed ? (-pos.y / (nextPos.y - pos.y + 1e-5)) : 0.5;
      vec3 hit = mix(pos, nextPos, clamp(tP, 0.0, 1.0));
      float hr = length(hit.xz);
      float ang = atan(hit.z, hit.x);
      float omega = 1.25 / max(pow(hr, 1.15), 0.55);
      float swirl = ang + uFlowTime * (0.24 + 0.30 * omega) + hr * 2.8;

      float f1 = fbm2(vec2(hr * 3.6, swirl * 2.4));
      float f2 = fbm2(vec2(hr * 9.2 - uFlowTime * 0.16, swirl * 3.8 + f1 * 1.4));
      // Organic turbulent plasma wisps instead of uniform concentric grooves!
      float wisps = 0.35 + 0.65 * smoothstep(0.22, 0.86, f1 * 0.62 + f2 * 0.48);
      float fineArc = 0.65 + 0.35 * sin(hr * 9.5 + f1 * 5.2);
      float env = smoothstep(rs * 1.48, rs * 1.92, hr) * revSmooth(2.05, 4.95, hr);
      float yFade = exp(-abs(hit.y) * 18.0);

      // Relativistic Doppler beaming: brighter approaching left crescent!
      float doppler = clamp(0.68 - 0.58 * sin(ang + 0.25), 0.22, 1.48);
      float d = env * yFade * wisps * fineArc * (0.55 + 0.65 * f2);
      float temp = clamp(0.12 + 0.85 * exp(-(hr - rs * 1.55) * 0.92) * doppler + 0.18 * f2, 0.0, 1.0);

      vec3 pCol = palette3(temp, uDeep, uMid, uHot);
      float a = clamp(d * (crossed ? 0.88 : 0.14), 0.0, 0.95);
      accum += trans * pCol * doppler * a * (0.95 + 0.65 * uEnergy);
      trans *= (1.0 - a * 0.55);
    }
    pos = nextPos;
  }

  vec3 bg = vec3(0.0002, 0.0004, 0.0012);
  if (hitHorizon < 0.5) {
    bg += starField(vel, 0.988, 1.05) + starField(vel, 0.968, 0.26);
  }
  // Keep event horizon shadow pure obsidian black except the thin front-crossing disk!
  vec3 ringCol = palette3(0.86, uDeep, uMid, uHot) * photonRing * (0.90 + 0.60 * uEnergy) * (hitHorizon < 0.5 ? 1.0 : 0.25);
  float sideCalm = revSmooth(0.15, 1.9, uv.x);
  vec3 col = bg * trans + (accum + ringCol) * (0.68 + 0.32 * sideCalm);

  fragColor = vec4(max(col, vec3(0.0)), 1.0);
}
`;

// ── WORLD 1: 液态黑曜雕塑 (Apple Pro Event-grade Twisting Ribbed Chrome Torus-Knot!) ──
export const WORLD_1_OBSIDIAN_FRAG = `#version 300 es
precision highp float;

in vec2 vUv;
out vec4 fragColor;

uniform vec2 uResolution;
uniform float uTime;
uniform float uFlowTime;
uniform vec2 uPointer;
uniform vec3 uDeep;
uniform vec3 uMid;
uniform vec3 uHot;
uniform float uEnergy;
uniform float uTurb;
uniform float uTilt;
uniform sampler2D uMatCapTex;

${COMMON_GLSL}

// Sculpted floating twisted architectural chrome torus-knot (zero lumpy potato!)
float mapKnot(vec3 p) {
  vec3 q = p;
  q.xz = rot2(uFlowTime * 0.18 + uPointer.x * 0.24) * q.xz;
  q.xy = rot2(-0.32 + uTilt * 0.55 + sin(uFlowTime * 0.12) * 0.14) * q.xy;
  q.yz = rot2(0.42 + cos(uFlowTime * 0.10) * 0.12) * q.yz;

  // Classic trefoil / Mobius twisted sculptural ribbon ring
  float ang = atan(q.z, q.x);
  float rMajor = 1.28 + 0.18 * cos(ang * 3.0 + uFlowTime * 0.25);
  vec2 c = vec2(length(q.xz) - rMajor, q.y - 0.32 * sin(ang * 3.0 + uFlowTime * 0.25));

  // Twist cross-section smoothly 1.5 turns around ring -> razor bevel ridges catch studio light!
  float tw = ang * 1.5 + uFlowTime * 0.18;
  c = rot2(tw) * c;

  // Rounded-triangle beveled sculptural cross-section (sleek industrial anodized blades!)
  float lobe = 0.065 * cos(atan(c.y, c.x) * 3.0) * (1.0 + 0.35 * uTurb);
  vec2 sq = abs(c) - vec2(0.32, 0.13);
  float ribbon = length(max(sq, 0.0)) + min(max(sq.x, sq.y), 0.0) - 0.045 + lobe;

  // Interlocking sleek inner obsidian floating ring
  vec3 q2 = q;
  q2.xz = rot2(-uFlowTime * 0.22) * q2.xz;
  q2.yz = rot2(1.18) * q2.yz;
  float inner = length(vec2(length(q2.xz) - 0.68, q2.y)) - 0.055;
  return min(ribbon, inner);
}

vec3 knotNormal(vec3 p) {
  float e = 0.0025;
  vec2 k = vec2(1.0, -1.0);
  return normalize(
    k.xyy * mapKnot(p + k.xyy * e) +
    k.yyx * mapKnot(p + k.yyx * e) +
    k.yxy * mapKnot(p + k.yxy * e) +
    k.xxx * mapKnot(p + k.xxx * e)
  );
}

void main() {
  float aspect = uResolution.x / max(uResolution.y, 1.0);
  vec2 uv = (vUv * 2.0 - 1.0);
  uv.x *= aspect;

  // Positioned cleanly in hero center-left void leaving right telemetry glass crisp & dark
  vec3 ro = vec3(0.42 + uPointer.x * 0.22, 0.08 + uPointer.y * 0.16, 4.95);
  vec3 rd = normalize(vec3(uv.x, uv.y, -2.05));

  float dist = 0.0;
  float hit = 0.0;
  vec3 p = ro;
  for (int i = 0; i < 80; i++) {
    p = ro + rd * dist;
    float d = mapKnot(p);
    if (d < 0.0018) { hit = 1.0; break; }
    if (dist > 11.0) break;
    dist += d * 0.72;
  }

  float halo = exp(-dot(uv - vec2(-0.22, 0.0), uv - vec2(-0.22, 0.0)) * 0.95);
  vec3 col = vec3(0.0003, 0.0004, 0.0008) + uDeep * halo * (0.14 + 0.10 * uEnergy);

  if (hit > 0.5) {
    vec3 N = knotNormal(p);
    vec3 V = -rd;
    vec3 R = reflect(rd, N);

    // Pure high-contrast darkroom studio mirror chrome!
    float NdotV = max(dot(N, V), 0.0);
    float fres = 0.08 + 0.92 * pow(1.0 - NdotV, 3.6);
    vec3 mc = texture(uMatCapTex, clamp(R.xy * 0.46 + 0.5, 0.01, 0.99)).rgb;

    // Two razor studio softbox strips directly from reflection vector R (mirror chrome crispness!)
    float strip1 = exp(-pow(abs(R.y - 0.55), 2.0) * 48.0) * smoothstep(-0.8, 0.2, -R.x);
    float strip2 = exp(-pow(abs(R.x * 0.7 + R.y * 0.7 + 0.45), 2.0) * 65.0);
    float ao = clamp(0.28 + 0.72 * smoothstep(0.0, 0.85, length(p) - 0.52), 0.2, 1.0);

    vec3 irid = 0.5 + 0.5 * cos(6.28318 * (vec3(0.0, 0.33, 0.67) + NdotV * 0.75 + uTime * 0.025));
    vec3 chrome = mix(vec3(0.85, 0.90, 0.98), uHot, 0.28) * (mc * 0.42 + strip1 * 1.45 + strip2 * 0.85) * fres * ao;
    vec3 rim = palette3(clamp(fres * 1.1, 0.0, 1.0), uDeep, uMid, uHot) * fres * (0.45 + 0.48 * uEnergy) * ao;

    col = vec3(0.002, 0.0025, 0.004) * ao + chrome + rim + irid * fres * 0.032;
  }

  float rightCalm = revSmooth(0.30, 2.05, uv.x);
  fragColor = vec4(max(col * (0.65 + 0.35 * rightCalm), vec3(0.0)), 1.0);
}
`;

// ── WORLD 2: 极光丝绸帷幕 (macOS Sequoia / PS5 Flowing Gradient Silk Sheets — Zero Sine Tubes, Zero Square Bokeh!) ──
export const WORLD_2_AURORA_FRAG = `#version 300 es
precision highp float;

in vec2 vUv;
out vec4 fragColor;

uniform vec2 uResolution;
uniform float uTime;
uniform float uFlowTime;
uniform vec2 uPointer;
uniform vec3 uDeep;
uniform vec3 uMid;
uniform vec3 uHot;
uniform float uEnergy;
uniform float uTurb;
uniform float uTilt;

${COMMON_GLSL}

void main() {
  float aspect = uResolution.x / max(uResolution.y, 1.0);
  vec2 p = (vUv * 2.0 - 1.0);
  p.x *= aspect;
  vec2 q = rot2(-0.24 + uTilt * 0.30) * (p - uPointer * 0.04);

  // Rich midnight obsidian canvas
  vec3 col = vec3(0.0004, 0.0007, 0.0018);

  // 4 broad sweeping layered translucent silk folds inspired by Apple Sequoia wallpaper!
  float silkAlpha = 0.0;
  for (int i = 0; i < 4; i++) {
    float fi = float(i);
    float s = uFlowTime * (0.14 + fi * 0.03);
    float baseLine = -0.32 + fi * 0.28 + 0.22 * sin(q.x * (0.72 + fi * 0.14) + s + fi * 1.45)
                   + 0.09 * cos(q.x * 1.45 - s * 0.65 + fi * 2.2) * (0.7 + 0.4 * uTurb);

    float d = q.y - baseLine;
    // Silk fold: sharp crisp illuminated upper crest smoothly fading downward into deep dark indigo valley!
    float crest = exp(-d * d * (36.0 - fi * 3.5));
    float sheetDown = smoothstep(-0.82, 0.0, d) * revSmooth(-0.02, 0.04, d);
    float dNeg = min(d, 0.0);
    // Strictly positive sheen [0.24 .. 1.00] (fixes negative subtraction dark-hole artifact!)
    float sheen = 0.24 + 0.76 * (0.5 + 0.5 * sin(q.x * 1.15 + fi * 1.9 - s * 0.75));
    float depth = 0.40 + 0.60 * (fi / 3.0);

    // Rich translucent gradient from hot crest rim -> vibrant mid silk -> deep velvet shadow
    float gradT = clamp(exp(dNeg * 5.2) * (0.52 + 0.48 * sheen), 0.0, 1.0);
    vec3 foldCol = palette3(gradT, uDeep, uMid, uHot);
    float lum = (sheetDown * exp(dNeg * 3.6) * 0.46 + crest * 0.52) * sheen * depth * (0.64 + 0.48 * uEnergy);

    // Darken behind each overlapping foreground sheet so folds have genuine 3D physical depth!
    float occ = revSmooth(-0.018, 0.028, d);
    col = mix(col, col * (1.0 - 0.62 * occ), 0.86);
    col += foldCol * lum;
    silkAlpha = max(silkAlpha, clamp(lum * 1.45, 0.0, 0.92));
  }

  // Crisp micro-pinpoint cosmic stardust attenuated softly behind luminous silk curtains
  float starMask = 1.0 - silkAlpha * 0.72;
  for (int k = 0; k < 2; k++) {
    vec2 sp = p * (k == 0 ? 22.0 : 40.0) + vec2(uFlowTime * 0.025, -uFlowTime * 0.012);
    vec2 cell = floor(sp);
    vec2 f = fract(sp) - 0.5;
    float r = hash21(cell + float(k) * 53.7);
    if (r > (k == 0 ? 0.962 : 0.955)) {
      vec2 off = (vec2(fract(r * 13.7), fract(r * 27.9)) - 0.5) * 0.42;
      float d2 = dot(f - off, f - off);
      float dotGlow = exp(-d2 * (k == 0 ? 520.0 : 680.0)) * revSmooth(0.03, 0.16, sqrt(d2));
      float twinkle = 0.72 + 0.28 * sin(uTime * 1.6 + r * 62.8);
      col += mix(uHot, vec3(1.0), 0.65) * dotGlow * twinkle * starMask * (k == 0 ? 0.62 : 0.30);
    }
  }

  float rightCalm = revSmooth(-0.25, 1.85, p.x);
  fragColor = vec4(max(col * (0.28 + 0.72 * rightCalm), vec3(0.0)), 1.0);
}
`;

// ── WORLD 3: 深空体积星云 (JWST Pillars-style High-Contrast 3D Raymarched Dust & Ionized Chasm!) ──
export const WORLD_3_NEBULA_FRAG = `#version 300 es
precision highp float;

in vec2 vUv;
out vec4 fragColor;

uniform vec2 uResolution;
uniform float uTime;
uniform float uFlowTime;
uniform vec2 uPointer;
uniform vec3 uDeep;
uniform vec3 uMid;
uniform vec3 uHot;
uniform float uEnergy;
uniform float uTurb;
uniform float uTilt;
uniform sampler2D uBlueNoise;

${COMMON_GLSL}

float nebulaDensity(vec3 p) {
  vec3 q = p * 0.78 + vec3(uFlowTime * 0.022, -uFlowTime * 0.010, uFlowTime * 0.014);
  vec3 warp = vec3(
    fbm3(q + vec3(0.0, 2.1, 4.3)),
    fbm3(q + vec3(5.2, 1.3, 0.7)),
    fbm3(q + vec3(1.7, 9.2, 2.8))
  );
  // Crisp curved JWST-style glowing filament rift framed by deep obsidian cosmic voids
  float n = fbm3(q * 2.15 + warp * (2.05 + 0.45 * uTurb));
  float fine = fbm3(q * 4.2 - warp * 1.25);
  float ridge = pow(max(0.0, 1.0 - abs(n - 0.50) * 4.2), 2.4);
  float rift = abs((p.x + 0.25) * 0.76 + p.y * 0.62 + (warp.x - 0.5) * 0.85);
  float envelope = exp(-rift * rift * 4.4) * exp(-dot(p * vec3(0.58, 0.72, 0.62), p * vec3(0.58, 0.72, 0.62)));
  return clamp((ridge * 0.88 + fine * 0.30 - 0.40) * 2.8 * envelope, 0.0, 1.0);
}

void main() {
  float aspect = uResolution.x / max(uResolution.y, 1.0);
  vec2 uv = (vUv * 2.0 - 1.0);
  uv.x *= aspect;

  vec3 ro = vec3(0.28 + uPointer.x * 0.20, uPointer.y * 0.14 + uTilt * 0.45, 4.45);
  vec3 rd = normalize(vec3(uv.x, uv.y, -1.95));

  // Subtler blue-noise jitter reduces stipple grain drastically inside translucent gas!
  float bn = texture(uBlueNoise, mod(gl_FragCoord.xy, 64.0) / 64.0).r;
  float dist = 1.2 + bn * 0.12;
  vec3 lightDir = normalize(vec3(-0.46, 0.42, 0.42));
  float cosT = dot(rd, lightDir);
  float phase = 0.26 + 0.74 * pow(max(0.0, cosT * 0.5 + 0.5), 2.6);

  vec3 col = vec3(0.0002, 0.0003, 0.0010);
  float trans = 1.0;

  for (int i = 0; i < 36; i++) {
    vec3 p = ro + rd * dist;
    float d = nebulaDensity(p);
    if (d > 0.008) {
      float dLight = nebulaDensity(p + lightDir * 0.30) + 0.72 * nebulaDensity(p + lightDir * 0.72);
      float shadow = exp(-dLight * 8.2);
      // Glowing ionized ionization cliff rims contrasting against velvety obsidian dust!
      float hotRim = pow(clamp(1.0 - abs(d - 0.28) * 3.8, 0.0, 1.0), 2.6) * shadow;
      float coreGlow = exp(-d * 3.4) * d * 2.6;
      vec3 emit = palette3(clamp(0.08 + shadow * 0.85 + hotRim * 0.45, 0.0, 1.0), uDeep, uMid, uHot);
      float a = 1.0 - exp(-d * 0.62);
      col += trans * a * emit * (0.015 + 0.36 * shadow + 0.95 * hotRim * phase + 0.18 * coreGlow) * (0.72 + 0.48 * uEnergy);
      trans *= (1.0 - a * 0.92);
      if (trans < 0.02) break;
    }
    dist += 0.145;
  }

  // Luminous distant core star cluster subtly peeking along the diagonal nebula rift
  float riftDist = abs((uv.x + 0.22) * 0.76 + uv.y * 0.62);
  col += uMid * exp(-riftDist * riftDist * 14.0) * 0.026 * (0.55 + 0.45 * uEnergy) * trans;

  // Crisp pinpoint O-M spectral stars shining vividly through pitch-black voids
  col += (starField(rd, 0.985, 1.15) + starField(rd, 0.962, 0.28)) * (0.18 + 0.82 * trans);

  float rightCalm = revSmooth(0.0, 1.95, uv.x);
  fragColor = vec4(max(col * (0.38 + 0.62 * rightCalm), vec3(0.0)), 1.0);
}
`;

// ── WORLD 4: 流体磁涡流光 (Silky Molten Liquid Marble — Smooth Large Organic Curves!) ──
export const WORLD_4_VORTEX_FRAG = `#version 300 es
precision highp float;

in vec2 vUv;
out vec4 fragColor;

uniform vec2 uResolution;
uniform float uTime;
uniform float uFlowTime;
uniform vec2 uPointer;
uniform vec3 uDeep;
uniform vec3 uMid;
uniform vec3 uHot;
uniform float uEnergy;
uniform float uTurb;
uniform float uTilt;

${COMMON_GLSL}

float fluidField(vec2 p, float t) {
  vec2 q = p * vec2(0.95, 0.95) + uPointer * 0.06;
  // Smooth large dual magnetic vortices (zero crinkly high-freq chatter!)
  vec2 v1 = vec2(-0.42 + sin(t * 0.16) * 0.18, 0.14 + cos(t * 0.13) * 0.16);
  vec2 v2 = vec2(0.18 + cos(t * 0.15) * 0.18, -0.22 + sin(t * 0.18) * 0.14);
  vec2 d1 = q - v1;
  vec2 d2 = q - v2;
  q = rot2(0.82 * exp(-dot(d1, d1) * 1.15) - 0.68 * exp(-dot(d2, d2) * 1.05)) * q;

  vec2 w = q + 0.56 * vec2(
    sin(q.y * 1.65 + t * 0.24) + 0.35 * cos((q.x - q.y) * 1.25 - t * 0.18),
    cos(q.x * 1.55 - t * 0.21) + 0.35 * sin((q.x + q.y) * 1.18 + t * 0.16)
  ) * (0.85 + 0.32 * uTurb);
  vec2 w2 = w + 0.32 * vec2(
    sin(w.y * 2.35 + t * 0.22),
    cos(w.x * 2.20 - t * 0.20)
  );
  // Smooth satin wave folds (lower exponent keeps velvety curved slopes!)
  float f1 = sin(w2.x * 2.25 + cos(w2.y * 1.95) * 1.25);
  float f2 = cos(w2.y * 2.15 - sin(w2.x * 1.85) * 1.15);
  return pow(max(0.0, 1.0 - abs(f1)), 1.95) * 0.64 + pow(max(0.0, 1.0 - abs(f2)), 2.25) * 0.44;
}

void main() {
  float aspect = uResolution.x / max(uResolution.y, 1.0);
  vec2 p = (vUv * 2.0 - 1.0);
  p.x *= aspect;

  float t = uFlowTime * 0.58;
  float eps = 0.008;
  float hC = fluidField(p, t);
  float hX = fluidField(p + vec2(eps, 0.0), t);
  float hY = fluidField(p + vec2(0.0, eps), t);

  vec3 N = normalize(vec3((hC - hX) * 6.5, (hC - hY) * 6.5, 1.0));
  vec3 V = vec3(0.0, 0.0, 1.0);
  vec3 L1 = normalize(vec3(-0.48, 0.56, 0.68));
  vec3 L2 = normalize(vec3(0.58, -0.40, 0.68));
  vec3 H1 = normalize(L1 + V);
  vec3 H2 = normalize(L2 + V);

  float NdotV = max(dot(N, V), 0.0);
  float fres = 0.047 + 0.953 * pow(1.0 - NdotV, 4.4);
  float specSharp = pow(max(dot(N, H1), 0.0), 145.0);
  float specRim = pow(max(dot(N, H2), 0.0), 95.0);
  float slope = length(N.xy);

  float focus = 0.22 + 1.05 * exp(-dot(p - vec2(-0.34, 0.12), p - vec2(-0.34, 0.12)) * 1.15);
  float vein = smoothstep(0.28, 0.92, hC);
  vec3 bodyCol = palette3(clamp(vein * 0.72 + slope * 0.35, 0.0, 1.0), uDeep, uMid, uHot);

  vec3 obsidian = vec3(0.0003, 0.0005, 0.0008);
  vec3 col = obsidian
           + bodyCol * (vein * 0.34 + smoothstep(0.45, 0.92, slope) * vein * 0.85) * focus * (0.65 + 0.45 * uEnergy)
           + uMid * fres * vein * 0.28 * focus
           + mix(uHot, vec3(1.0), 0.42) * (specSharp * 1.85 + specRim * 0.48) * (0.28 + 0.85 * focus);

  float rightCalm = revSmooth(-0.48, 1.68, p.x);
  fragColor = vec4(max(col * (0.14 + 0.86 * rightCalm), vec3(0.0)), 1.0);
}
`;

// ── WORLD 5: 暗黑光棱廊道 (Blade Runner / Concept-Car Anodized Obsidian Vault with Crisp Laser Slits!) ──
export const WORLD_5_CHAMBER_FRAG = `#version 300 es
precision highp float;

in vec2 vUv;
out vec4 fragColor;

uniform vec2 uResolution;
uniform float uTime;
uniform float uFlowTime;
uniform vec2 uPointer;
uniform vec3 uDeep;
uniform vec3 uMid;
uniform vec3 uHot;
uniform float uEnergy;
uniform float uTurb;
uniform float uTilt;

${COMMON_GLSL}

vec2 mapChamber(vec3 p) {
  float repeatZ = 1.75;
  float zCell = mod(p.z + 0.875, repeatZ) - 0.875;
  float cellId = floor((p.z + 0.875) / repeatZ);

  float twist = sin(p.z * 0.12 + uFlowTime * 0.07) * (0.10 + 0.07 * uTurb) + uTilt * 0.30;
  vec2 xy = rot2(twist) * (p.xy - vec2(-0.34, -0.02));

  vec2 arch = vec2(xy.x * 0.82, xy.y * 1.15);
  float rArch = length(arch);
  float outerShell = 2.08 - rArch;
  float ribCut = max(abs(zCell) - 0.18, -(rArch - 1.72));
  float ribDist = max(outerShell, -ribCut);

  float pulse = 0.5 + 0.5 * sin(cellId * 0.70 - uFlowTime * 1.55);
  // Crisp narrow architectural recessed light slit
  float slitDist = max(abs(rArch - 2.00) - 0.014, abs(zCell) - 0.018);

  // Dark mirror floor smoothly separated from arch base
  float floorDist = p.y + 1.06;

  vec2 res = vec2(ribDist, 0.0);
  if (slitDist < res.x && pulse > 0.12) res = vec2(slitDist, 1.0);
  if (floorDist < res.x) res = vec2(floorDist, 2.0);
  return res;
}

vec3 chamberNormal(vec3 p) {
  float e = 0.004;
  vec2 k = vec2(1.0, -1.0);
  return normalize(
    k.xyy * mapChamber(p + k.xyy * e).x +
    k.yyx * mapChamber(p + k.yyx * e).x +
    k.yxy * mapChamber(p + k.yxy * e).x +
    k.xxx * mapChamber(p + k.xxx * e).x
  );
}

void main() {
  float aspect = uResolution.x / max(uResolution.y, 1.0);
  vec2 uv = (vUv * 2.0 - 1.0);
  uv.x *= aspect;

  float camZ = -uFlowTime * 1.10;
  vec3 ro = vec3(-0.18 + uPointer.x * 0.22, -0.34 + uPointer.y * 0.15, camZ);
  vec3 rd = normalize(vec3(uv.x, uv.y, -1.68));

  float dist = 0.0;
  float matId = -1.0;
  vec3 p = ro;
  float slitGlow = 0.0;

  for (int i = 0; i < 68; i++) {
    p = ro + rd * dist;
    vec2 h = mapChamber(p);
    if (h.y > 0.5 && h.y < 1.5) {
      slitGlow += exp(-max(h.x, 0.0) * 14.0) * 0.011 * exp(-dist * 0.11);
    }
    if (h.x < 0.0028) { matId = h.y; break; }
    if (dist > 26.0) break;
    dist += clamp(h.x * 0.85, 0.018, 0.85);
  }

  // Deep obsidian vanishing void fog (kills washed-out red haze!)
  float fog = exp(-dist * 0.13);
  vec3 fogCol = vec3(0.0004, 0.0003, 0.0006) + uDeep * 0.032 * (0.65 + 0.55 * uEnergy);
  vec3 col = fogCol;

  if (matId >= 0.0) {
    vec3 N = chamberNormal(p);
    float fres = pow(1.0 - max(dot(N, -rd), 0.0), 4.2);
    if (matId > 0.5 && matId < 1.5) {
      float cell = floor((p.z + 0.875) / 1.75);
      float pulse = 0.42 + 0.58 * sin(cell * 0.70 - uFlowTime * 1.55);
      // Saturated mid->deep laser core so AgX stays pure deep crimson instead of pink!
      col = mix(uMid, uHot, 0.25 * pulse) * (1.15 + 0.85 * uEnergy) * pulse;
    } else if (matId > 1.5) {
      // Wet pitch-black mirror floor reflecting overhead laser ribs cleanly
      vec3 R = reflect(rd, N);
      float zBand = pow(max(0.0, sin((p.z + R.z * 1.3) * (PI / 0.875))), 20.0);
      float floorFade = revSmooth(2.5, 22.0, dist);
      vec3 floorRef = uMid * zBand * 0.18 * fres * floorFade;
      col = vec3(0.0004, 0.0005, 0.0009) + floorRef * (0.65 + 0.55 * uEnergy);
    } else {
      float bayZ = mod(p.z + 0.875, 1.75) - 0.875;
      float bounce = exp(-abs(bayZ) * 6.5);
      col = vec3(0.0010, 0.0012, 0.0018)
          + uMid * bounce * 0.075 * (0.4 + 0.7 * fres) * (0.55 + 0.55 * uEnergy)
          + vec3(0.22, 0.26, 0.32) * fres * 0.025;
    }
    col = mix(fogCol, col, fog);
  }

  float horizon = exp(-dot(uv - vec2(-0.22, -0.02), uv - vec2(-0.22, -0.02)) * 3.8);
  col += uMid * (slitGlow * (0.65 + 0.55 * uEnergy) + horizon * 0.065 * (0.55 + 0.65 * uEnergy));

  float rightCalm = revSmooth(0.1, 1.9, uv.x);
  fragColor = vec4(max(col * (0.42 + 0.58 * rightCalm), vec3(0.0)), 1.0);
}
`;

export const V4_WORLD_FRAGS: readonly string[] = [
  WORLD_0_SINGULARITY_FRAG,
  WORLD_1_OBSIDIAN_FRAG,
  WORLD_2_AURORA_FRAG,
  WORLD_3_NEBULA_FRAG,
  WORLD_4_VORTEX_FRAG,
  WORLD_5_CHAMBER_FRAG,
];

// ── Shared Post-Processing (3-Level Dual-Kawase Bloom + Single-Encode AgX + Triangular Blue-Noise Dither) ──
export const V4_DK_EXTRACT_FRAG = `#version 300 es
precision highp float;

in vec2 vUv;
out vec4 fragColor;

uniform sampler2D uScene;
uniform float uThreshold;

void main() {
  vec3 c = texture(uScene, vUv).rgb;
  float luma = dot(c, vec3(0.2126, 0.7152, 0.0722));
  float knee = 0.25;
  float soft = clamp((luma - uThreshold + knee) / (2.0 * knee), 0.0, 1.0);
  soft = soft * soft * knee;
  float contrib = max(soft, luma - uThreshold) / max(luma, 0.0001);
  fragColor = vec4(c * contrib, 1.0);
}
`;

export const V4_DK_DOWN_FRAG = `#version 300 es
precision highp float;

in vec2 vUv;
out vec4 fragColor;

uniform sampler2D uTex;
uniform vec2 uHalfPixel;

void main() {
  vec3 sum = texture(uTex, vUv).rgb * 4.0;
  sum += texture(uTex, vUv - uHalfPixel.xy).rgb;
  sum += texture(uTex, vUv + uHalfPixel.xy).rgb;
  sum += texture(uTex, vUv + vec2(uHalfPixel.x, -uHalfPixel.y)).rgb;
  sum += texture(uTex, vUv - vec2(uHalfPixel.x, -uHalfPixel.y)).rgb;
  fragColor = vec4(sum * 0.125, 1.0);
}
`;

export const V4_DK_UP_FRAG = `#version 300 es
precision highp float;

in vec2 vUv;
out vec4 fragColor;

uniform sampler2D uTex;
uniform vec2 uHalfPixel;

void main() {
  vec2 hp = uHalfPixel;
  vec3 sum = texture(uTex, vUv + vec2(-hp.x * 2.0, 0.0)).rgb;
  sum += texture(uTex, vUv + vec2(-hp.x, hp.y)).rgb * 2.0;
  sum += texture(uTex, vUv + vec2(0.0, hp.y * 2.0)).rgb;
  sum += texture(uTex, vUv + vec2(hp.x, hp.y)).rgb * 2.0;
  sum += texture(uTex, vUv + vec2(hp.x * 2.0, 0.0)).rgb;
  sum += texture(uTex, vUv + vec2(hp.x, -hp.y)).rgb * 2.0;
  sum += texture(uTex, vUv + vec2(0.0, -hp.y * 2.0)).rgb;
  sum += texture(uTex, vUv + vec2(-hp.x, -hp.y)).rgb * 2.0;
  fragColor = vec4(sum / 12.0, 1.0);
}
`;

export const V4_COMPOSITE_AGX_FRAG = `#version 300 es
precision highp float;

in vec2 vUv;
out vec4 fragColor;

uniform sampler2D uScene;
uniform sampler2D uBloom;
uniform sampler2D uBlueNoise;
uniform float uBloomStrength;
uniform float uExposure;
uniform float uHdrEnabled;

vec3 linearToSrgb(vec3 c) {
  vec3 lo = c * 12.92;
  vec3 hi = 1.055 * pow(max(c, vec3(0.0)), vec3(1.0 / 2.4)) - 0.055;
  return mix(lo, hi, step(vec3(0.0031308), c));
}

vec3 agxDefaultContrastApprox(vec3 x) {
  vec3 x2 = x * x;
  vec3 x4 = x2 * x2;
  return + 15.5     * x4 * x2
         - 40.14    * x4 * x
         + 31.96    * x4
         - 6.868    * x2 * x
         + 0.4298   * x2
         + 0.1191   * x
         - 0.00232;
}

vec3 agxTonemap(vec3 col) {
  const mat3 agxMat = mat3(
    0.842479062253094, 0.0423282422610123, 0.0423756549057051,
    0.0784335999999992, 0.878468636469772, 0.0784336,
    0.0792237451477643, 0.0791661274605434, 0.879142973793104
  );
  const mat3 agxMatInv = mat3(
    1.19687900512017, -0.0528968517574562, -0.0529716355144438,
    -0.0980208811401368, 1.15190312990417, -0.0980434501171241,
    -0.0990297440797205, -0.0989611768448433, 1.15107367264116
  );
  vec3 val = agxMat * max(col, vec3(0.0));
  val = clamp(log2(max(val, vec3(1e-6))), -12.47393, 4.026069);
  val = (val + 12.47393) / (4.026069 + 12.47393);
  val = agxDefaultContrastApprox(val);
  val = agxMatInv * val;
  return clamp(val, 0.0, 1.0);
}

void main() {
  vec3 sceneLin = texture(uScene, vUv).rgb;
  vec3 bloomLin = uHdrEnabled > 0.5 ? texture(uBloom, vUv).rgb * uBloomStrength : vec3(0.0);
  vec3 hdr = (sceneLin + bloomLin) * uExposure;
  vec3 srgb = uHdrEnabled > 0.5 ? clamp(agxTonemap(hdr), 0.0, 1.0) : linearToSrgb(clamp(hdr, 0.0, 1.0));

  vec2 bn1 = mod(gl_FragCoord.xy, 64.0) / 64.0;
  vec2 bn2 = mod(gl_FragCoord.xy + vec2(37.0, 17.0), 64.0) / 64.0;
  float dither = (texture(uBlueNoise, bn1).r - texture(uBlueNoise, bn2).r) / 255.0;
  fragColor = vec4(clamp(srgb + dither, 0.0, 1.0), 1.0);
}
`;
