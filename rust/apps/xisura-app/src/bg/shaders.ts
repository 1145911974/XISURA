// Strictly validated WebGL2 GLSL ES 3.00 shaders for XISURA Unified 3-Layer Dynamic Background Engine.
// ZERO duplicate local identifiers, explicit precision qualifiers, safe math clamps everywhere.

export const FULLSCREEN_VERT = `#version 300 es
precision highp float;

out vec2 vUv;

void main() {
  vec2 pos = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2);
  vUv = pos;
  gl_Position = vec4(pos * 2.0 - 1.0, 0.0, 1.0);
}
`;

export const VOLUMETRIC_SURFACE_FRAG = `#version 300 es
precision highp float;

in vec2 vUv;
out vec4 fragColor;

uniform vec2 uResolution;
uniform float uTime;
uniform float uMorph;
uniform vec2 uPointer;
uniform vec3 uVoidA;
uniform vec3 uVoidB;
uniform vec4 uVolA;
uniform vec4 uVolB;
uniform vec3 uAmbientA;
uniform vec3 uAmbientB;
uniform vec2 uAmbCenterA;
uniform vec2 uAmbCenterB;

float hash21(vec2 p) {
  p = fract(p * vec2(123.34, 456.21));
  p += dot(p, p + 45.32);
  return fract(p.x * p.y);
}

float vnoise(vec2 p) {
  vec2 i = floor(p);
  vec2 f = fract(p);
  vec2 u = f * f * (3.0 - 2.0 * f);
  return mix(
    mix(hash21(i), hash21(i + vec2(1.0, 0.0)), u.x),
    mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), u.x),
    u.y
  );
}

mat2 rot2(float a) {
  float c = cos(a);
  float s = sin(a);
  return mat2(c, -s, s, c);
}

float fbm6(vec2 p) {
  float sum = 0.0;
  float amp = 0.52;
  mat2 m = mat2(0.80, 0.60, -0.60, 0.80);
  for (int i = 0; i < 6; i++) {
    sum += amp * vnoise(p);
    p = m * p * 2.04 + vec2(1.7, 9.2);
    amp *= 0.50;
  }
  return sum;
}

float fbm4(vec2 p) {
  float sum = 0.0;
  float amp = 0.52;
  mat2 m = mat2(0.82, 0.57, -0.57, 0.82);
  for (int i = 0; i < 4; i++) {
    sum += amp * vnoise(p);
    p = m * p * 2.02 + vec2(3.1, 4.7);
    amp *= 0.50;
  }
  return sum;
}

// ── Scene 2: game_volumetric_cloud (炽焰星云) ──
vec3 renderNebula(vec2 p, float t, float morphTwist) {
  vec2 q = rot2(morphTwist * 0.45) * p;
  float drift = t * 0.025;

  // Two-stage domain warp for organic astrophysical dust billows
  vec2 wp = q * vec2(1.15, 1.25) + vec2(drift * 0.55, -drift * 0.25);
  vec2 warp1 = vec2(
    fbm4(wp * 1.45 + vec2(0.0, 1.4)),
    fbm4(wp * 1.45 + vec2(5.2, 1.3))
  );
  vec2 warp2 = vec2(
    fbm4(wp * 2.25 + warp1 * 2.4 + vec2(1.7, 9.2) + drift),
    fbm4(wp * 2.25 + warp1 * 2.4 + vec2(8.3, 2.8) - drift * 0.8)
  );
  float cloud = fbm6(wp * 1.85 + warp2 * 1.65);
  float fine = fbm4(wp * 4.8 + warp1 * 2.8 + vec2(-drift * 0.7, drift * 0.4));

  // Diagonal incandescent rift: (-0.42, 0.65) -> (-0.04, 0.02) -> (0.38, -0.52)
  float riftLine = abs((q.x + 0.02) * 0.90 + (q.y - 0.04) * 0.56 - (warp1.x - 0.5) * 0.36);
  float riftEnv = exp(-riftLine * riftLine * 11.5) * exp(-dot(q - vec2(-0.04, 0.04), q - vec2(-0.04, 0.04)) * 1.15);

  // Secondary lower-right ember pocket matching original plate
  vec2 p2 = q - vec2(0.68, -0.56);
  float pocket2 = exp(-dot(p2 * vec2(1.05, 1.35), p2 * vec2(1.05, 1.35)) * 9.5);

  // Bright upper-left core hot spot
  vec2 coreOff = q - vec2(-0.08, 0.16);
  float coreHot = exp(-dot(coreOff * vec2(1.35, 1.0), coreOff * vec2(1.35, 1.0)) * 7.8);

  // Dense obsidian foreground clouds occlude the glowing rift sharply
  float cloudRich = cloud * 0.72 + fine * 0.34;
  float billowMask = smoothstep(0.38, 0.78, cloudRich);
  float rimBacklight = pow(max(0.0, 1.0 - abs(cloudRich - 0.50) * 4.4), 2.8);
  float fineFilaments = pow(max(0.0, 1.0 - abs(fine - 0.50) * 3.8), 2.6);

  // Deep saturated volcanic colors (avoid washed-out yellow!)
  float crevice = (coreHot * 1.15 + riftEnv * 0.92 + pocket2 * 0.62);
  vec3 plumMist = vec3(0.14, 0.032, 0.068) * smoothstep(0.30, 0.72, cloudRich) * exp(-dot(q + vec2(0.36, 0.08), q + vec2(0.36, 0.08)) * 1.15);
  vec3 deepEmber = vec3(0.55, 0.075, 0.012) * crevice * (0.28 + 0.95 * rimBacklight + 0.45 * fineFilaments);
  vec3 brightFlame = vec3(1.18, 0.28, 0.025) * (coreHot * 0.95 + riftEnv * 0.78 + pocket2 * 0.42) * pow(max(0.0, rimBacklight * 0.85 + fineFilaments * 0.45), 1.35);
  vec3 incandescent = vec3(1.65, 0.92, 0.42) * pow(max(0.0, coreHot * rimBacklight), 2.15) * 1.35;

  // Heavy obsidian cloud silhouettes cut dramatically across the bright glowing chasm
  float occl = mix(1.0, 0.06, smoothstep(0.54, 0.78, cloudRich));
  vec3 col = (deepEmber + brightFlame + incandescent) * occl + plumMist * (1.0 - 0.55 * billowMask);

  // Deep obsidian void vignette keeping corners velvety black
  float vig = smoothstep(1.85, 0.48, length(q * vec2(0.74, 1.02)));
  return col * vig;
}

// ── Scene 7: custom_preset_2_liquid_jade (液态翡翠) ──
float jadeHeight(vec2 p, float t) {
  vec2 q = p * vec2(1.08, 1.04);
  float slowT = t * 0.11;
  // Large sweeping organic fluid folds inspired by molten black-emerald glass sculpture
  vec2 w = q;
  w += 0.58 * vec2(
    sin(q.y * 2.05 + slowT * 0.8) + 0.52 * cos((q.x * 1.35 - q.y * 1.55) - slowT * 0.55),
    cos(q.x * 1.85 - slowT * 0.7) + 0.48 * sin((q.x * 1.45 + q.y * 1.25) + slowT * 0.45)
  );
  w += 0.34 * vec2(
    sin(w.y * 2.95 - w.x * 1.35 + slowT * 0.5),
    cos(w.x * 2.75 + w.y * 1.45 - slowT * 0.45)
  );

  float f1 = sin(w.x * 2.85 + cos(w.y * 2.35) * 1.45);
  float f2 = cos(w.y * 2.65 - sin(w.x * 2.15) * 1.25);
  // Very narrow glossy liquid ridge crests separated by wide pitch-black obsidian pools!
  float ridgeA = pow(max(0.0, 1.0 - abs(f1)), 2.95);
  float ridgeB = pow(max(0.0, 1.0 - abs(f2)), 3.25);
  return ridgeA * 0.68 + ridgeB * 0.52;
}

vec3 renderLiquidJade(vec2 p, float t, float morphTwist, vec2 ptr) {
  vec2 q = rot2(morphTwist * 0.55) * p;
  float eps = 0.0065;
  float hC = jadeHeight(q, t);
  float hX = jadeHeight(q + vec2(eps, 0.0), t);
  float hY = jadeHeight(q + vec2(0.0, eps), t);

  vec3 N = normalize(vec3((hC - hX) * 7.8, (hC - hY) * 7.8, 1.0));
  vec3 V = vec3(0.0, 0.0, 1.0);

  vec3 L1 = normalize(vec3(-0.32 + ptr.x * 0.16, 0.34 + ptr.y * 0.14, 0.70));
  vec3 L2 = normalize(vec3(0.58, -0.42, 0.62));
  vec3 H1 = normalize(L1 + V);
  vec3 H2 = normalize(L2 + V);

  float NdotL1 = max(dot(N, L1), 0.0);
  float NdotV = max(dot(N, V), 0.0);
  float slopeEdge = length(N.xy);
  float fresnel = pow(max(0.0, 1.0 - NdotV), 4.5);

  // Razor-sharp wet dielectric specular highlights along thin liquid crests ONLY
  float specRazor1 = pow(max(dot(N, H1), 0.0), 190.0);
  float specRazor2 = pow(max(dot(N, H2), 0.0), 130.0);
  float specGloss = pow(max(dot(N, H1), 0.0), 42.0);

  // Pitch obsidian valleys, glowing narrow emerald glass ridges
  float causticPool = 0.42 + 1.05 * exp(-dot(q - vec2(-0.22, 0.18), q - vec2(-0.22, 0.18)) * 2.1);
  float crestMask = smoothstep(0.18, 0.78, hC);
  float thinRim = smoothstep(0.58, 0.94, slopeEdge) * crestMask;

  vec3 obsidian = vec3(0.001, 0.006, 0.004);
  vec3 deepJade = vec3(0.010, 0.26, 0.13) * crestMask * (0.28 + 0.72 * NdotL1) * causticPool;
  vec3 glassRim = vec3(0.06, 0.92, 0.52) * (thinRim * 1.28 + fresnel * crestMask * 0.95) * causticPool;
  vec3 specJade = vec3(0.16, 0.96, 0.62) * specGloss * thinRim * 0.95 * causticPool;
  vec3 specMint = vec3(0.90, 1.0, 0.96) * (specRazor1 * 2.2 + specRazor2 * 0.85) * (0.38 + 0.85 * causticPool);

  vec3 col = obsidian + deepJade + glassRim + specJade + specMint;
  float vig = smoothstep(2.05, 0.50, length(q * vec2(0.75, 1.0)));
  return col * vig;
}

// ── Scene 5: turbo_hex_pressure_cells (猩红蜂巢) molten core backing ──
vec3 renderHexCore(vec2 p, float t) {
  vec2 core = p - vec2(-0.48, 0.26);
  float r = length(core * vec2(0.95, 1.05));
  float n1 = fbm4(core * 5.8 + vec2(t * 0.14, -t * 0.11));
  float n2 = fbm4(core * 12.0 - vec2(t * 0.18, t * 0.16));
  float coreFalloff = exp(-r * r * 7.8);
  float seamWash = exp(-r * r * 2.1);
  float cracks = pow(max(0.0, 1.0 - abs(n1 - 0.5) * 4.2), 2.8);
  float hot = pow(max(0.0, n2), 2.0) * coreFalloff;

  vec3 col = vec3(0.42, 0.008, 0.015) * seamWash * (0.22 + 0.45 * n1);
  col += vec3(1.15, 0.03, 0.04) * coreFalloff * (0.45 + 0.95 * cracks);
  col += vec3(1.45, 0.18, 0.08) * hot * 0.78;
  return col;
}

void main() {
  float aspect = uResolution.x / max(uResolution.y, 1.0);
  vec2 p = (vUv * 2.0 - 1.0);
  p.x *= aspect;

  // Smooth morph curve
  float e = uMorph * uMorph * (3.0 - 2.0 * uMorph);
  float midPulse = sin(uMorph * 3.14159265);
  float morphTwist = midPulse * 0.85;

  // Base cosmic void calibrated per scene
  vec3 col = mix(uVoidA, uVoidB, e);

  // Subtle scene-colored ambient pool anchored to focal point (keeps right side dark!)
  vec2 cA = uAmbCenterA * vec2(aspect, 1.0);
  vec2 cB = uAmbCenterB * vec2(aspect, 1.0);
  vec2 cMix = mix(cA, cB, e);
  vec3 ambCol = mix(uAmbientA, uAmbientB, e);
  float ambW = mix(uVolA.w, uVolB.w, e);
  float ambDist = length((p - cMix) * vec2(0.75, 0.95));
  col += ambCol * exp(-ambDist * ambDist * 1.6) * ambW;

  // Volumetric Nebula (Index 2)
  float nebW = mix(uVolA.x, uVolB.x, e);
  if (nebW > 0.002) {
    vec2 np = p * (1.0 + midPulse * (uVolA.x > uVolB.x ? 0.22 : -0.14));
    vec3 neb = renderNebula(np, uTime, morphTwist * (uVolA.x > uVolB.x ? 1.0 : -1.0));
    col += neb * smoothstep(0.0, 0.95, nebW);
  }

  // Liquid Jade Surface (Index 7)
  float jadeW = mix(uVolA.y, uVolB.y, e);
  if (jadeW > 0.002) {
    vec2 jp = p * (1.0 + midPulse * (uVolA.y > uVolB.y ? 0.18 : -0.12));
    vec3 jade = renderLiquidJade(jp, uTime, morphTwist * (uVolA.y > uVolB.y ? -1.0 : 1.0), uPointer);
    col = mix(col, col * 0.15 + jade, smoothstep(0.0, 0.95, jadeW));
  }

  // Hex Core Molten Glow (Index 5)
  float hexW = mix(uVolA.z, uVolB.z, e);
  if (hexW > 0.002) {
    col += renderHexCore(p, uTime) * smoothstep(0.0, 0.95, hexW);
  }

  fragColor = vec4(col, 1.0);
}
`;

// ── Layer 2: Persistent 3D Faceted Plates (180 × 6-triangle fans) ──
export const FACET_VERT = `#version 300 es
precision highp float;

// Static attributes (2)
layout(location = 0) in float aEdge;
layout(location = 1) in float aSeed;

// Scene A attributes (4)
layout(location = 2) in vec3 aPosA;
layout(location = 3) in vec3 aNormA;
layout(location = 4) in vec4 aColA;
layout(location = 5) in vec4 aMatA; // x=matId (0=hidden,1=amberShard,2=faultPlane,3=hexCell,4=graphite), y=rimPow, z=glow, w=alpha

// Scene B attributes (4)
layout(location = 6) in vec3 aPosB;
layout(location = 7) in vec3 aNormB;
layout(location = 8) in vec4 aColB;
layout(location = 9) in vec4 aMatB;

uniform vec2 uResolution;
uniform float uTime;
uniform float uMorph;
uniform vec2 uPointer;

out float vEdge;
out float vSeed;
out vec3 vNorm;
out vec3 vWorldPos;
out vec4 vCol;
out vec4 vMat;
out float vVisible;
out float vMatA;
out float vMatB;

void main() {
  // Stagger each plate's physical morph curve using deterministic seed
  float delay = aSeed * 0.28;
  float localT = clamp((uMorph - delay) / max(0.001, 1.0 - 0.28), 0.0, 1.0);
  float e = localT * localT * (3.0 - 2.0 * localT);
  float arc = sin(localT * 3.14159265);

  vec3 pos = mix(aPosA, aPosB, e);
  vec3 norm = normalize(mix(aNormA, aNormB, e) + vec3(0.0, 0.0, 0.001));
  vec4 col = mix(aColA, aColB, e);
  vec4 mat = mix(aMatA, aMatB, e);

  // Subtle physical swirl displacement mid-morph so plates fly/rotate instead of fading flat
  float twist = arc * (0.28 + 0.35 * sin(aSeed * 19.3));
  float cs = cos(twist);
  float sn = sin(twist);
  pos.xy = mat2(cs, -sn, sn, cs) * pos.xy;
  pos.z += arc * (sin(aSeed * 37.7) * 0.45);

  // Subtle idle breathing / perspective drift per material type
  float idlePhase = uTime * 0.45 + aSeed * 6.28318;
  float activeMask = max(aMatA.w, aMatB.w);
  float driftScale = mix(0.012, 0.032, step(1.5, mat.x) * step(mat.x, 2.5));
  pos.x += sin(idlePhase * 0.7) * driftScale * activeMask;
  pos.y += cos(idlePhase * 0.6) * driftScale * activeMask;
  // Fault planes (matId ~ 2) pulse gently forward in Z
  if (abs(aMatA.x - 2.0) < 0.2 && abs(aMatB.x - 2.0) < 0.2 && uMorph > 0.98) {
    pos.z += sin(uTime * 0.55 + aSeed * 12.0) * 0.14;
  }

  // Gentle pointer parallax
  pos.x += uPointer.x * (0.04 + 0.03 * clamp(-pos.z, -1.0, 1.5)) * activeMask;
  pos.y += uPointer.y * (0.03 + 0.02 * clamp(-pos.z, -1.0, 1.5)) * activeMask;

  // Perspective camera projection (aspect-aware)
  float aspect = uResolution.x / max(uResolution.y, 1.0);
  float camZ = 2.65;
  float zDist = max(0.35, camZ - pos.z);
  float fovScale = 2.20 / zDist;

  gl_Position = vec4(pos.x * fovScale / max(aspect / 1.6, 0.65), pos.y * fovScale, clamp(pos.z * -0.15, -0.95, 0.95), 1.0);

  vEdge = aEdge;
  vSeed = aSeed;
  vNorm = norm;
  vWorldPos = pos;
  vCol = col;
  vMat = mat;
  vMatA = aMatA.x;
  vMatB = aMatB.x;
  vVisible = mat.w;
}
`;

export const FACET_FRAG = `#version 300 es
precision highp float;

in float vEdge;
in float vSeed;
in vec3 vNorm;
in vec3 vWorldPos;
in vec4 vCol;
in vec4 vMat;
in float vVisible;
in float vMatA;
in float vMatB;

uniform float uTime;
uniform float uMorph;
uniform vec2 uPointer;

out vec4 fragColor;

float hash12(vec2 p) {
  vec3 p3 = fract(vec3(p.xyx) * 0.1031);
  p3 += dot(p3, p3.yzx + 33.33);
  return fract((p3.x + p3.y) * p3.z);
}

void main() {
  if (vVisible < 0.008) discard;

  vec3 N = normalize(vNorm);
  vec3 V = vec3(0.0, 0.0, 1.0);
  vec3 baseCol = vCol.rgb;
  float rimPow = max(1.0, vMat.y);
  float glow = vMat.z;

  // Select dominant style blending smoothly during morph
  float e = uMorph * uMorph * (3.0 - 2.0 * uMorph);
  float isGraphite = mix(step(3.5, vMatA), step(3.5, vMatB), e);
  float isHex = mix(step(2.5, vMatA) * step(vMatA, 3.5), step(2.5, vMatB) * step(vMatB, 3.5), e);
  float isFault = mix(step(1.5, vMatA) * step(vMatA, 2.5), step(1.5, vMatB) * step(vMatB, 2.5), e);
  float isAmber = mix(step(0.5, vMatA) * step(vMatA, 1.5), step(0.5, vMatB) * step(vMatB, 1.5), e);

  // Subtle brushed metal / frosted obsidian surface micro-texture
  float grainCoord = vWorldPos.x * 95.0 * (0.4 + 0.6 * cos(vSeed * 6.28)) + vWorldPos.y * 95.0 * sin(vSeed * 6.28);
  float brush = (hash12(vec2(floor(grainCoord), floor(vSeed * 120.0))) - 0.5) * 0.06;
  float speck = hash12(floor(vWorldPos.xy * 180.0 + vSeed * 13.0));

  // Edge bevel factor (mathematically exact 1.0 along plate perimeter!)
  float rimSoft = pow(clamp(vEdge, 0.0, 1.0), rimPow);
  float rimHair = smoothstep(0.86, 0.992, vEdge);
  float innerBevel = smoothstep(0.70, 0.90, vEdge) * (1.0 - smoothstep(0.92, 1.0, vEdge));

  vec3 outCol = vec3(0.0);
  float outAlpha = vVisible;

  // ── Amber Obsidian Glass Shards (Scene 3) ──
  if (isAmber > 0.01) {
    vec3 L = normalize(vec3(-0.35 + uPointer.x * 0.25, 0.25, 0.80));
    float spec = pow(max(dot(N, normalize(L + V)), 0.0), 38.0);
    float dust = smoothstep(0.76, 0.99, speck) * 0.07 * (0.35 + 0.65 * glow);
    // Deep dark smoked obsidian interior (only 5-6 hero shards burn molten amber!)
    vec3 body = baseCol * (0.018 + 0.026 * abs(N.x) + dust) + vec3(0.18, 0.08, 0.02) * spec * 0.25;
    vec3 edgeLight = vec3(1.0, 0.42, 0.06) * (rimHair * (0.26 + 1.65 * glow) + rimSoft * (0.03 + 0.48 * glow));
    vec3 hotCore = vec3(1.65, 0.72, 0.22) * pow(clamp(vEdge, 0.0, 1.0), 12.0) * max(0.0, glow - 0.55) * 1.4;
    outCol += (body + edgeLight + hotCore) * isAmber;
    outAlpha *= mix(1.0, 0.48 + 0.48 * rimHair + 0.20 * glow, isAmber);
  }

  // ── Ruby Fault Perspective Planes (Scene 4) ──
  if (isFault > 0.01) {
    float depthFade = smoothstep(-3.2, 0.65, vWorldPos.z);
    // Carve pitch-black vanishing void eye at (-0.32, 0.08)!
    float eyeDist = length((vWorldPos.xy - vec2(-0.32, 0.08)) * vec2(1.05, 1.15));
    float eyeVoid = smoothstep(0.14, 0.48, eyeDist);
    float sheen = 0.04 + 0.24 * pow(max(0.0, 1.0 - abs(vWorldPos.y * 1.5 - sin(vSeed * 9.0) * 0.4)), 2.8);
    float internalGlow = (0.055 + sheen * 0.42 + brush * 0.18) * (0.28 + 0.78 * glow);
    // Deep saturated pure ruby crimson (zero pastel pink!)
    vec3 rubyBody = vec3(0.92, 0.008, 0.016) * internalGlow;
    vec3 rubyEdge = vec3(1.38, 0.024, 0.036) * rimHair * (0.34 + 1.15 * glow);
    vec3 rubyHot = vec3(1.65, 0.14, 0.10) * smoothstep(0.955, 1.0, vEdge) * max(0.0, glow - 0.4) * 0.75;
    float pulse = 0.92 + 0.08 * sin(uTime * 1.1 + vSeed * 15.0);
    outCol += (rubyBody + rubyEdge + rubyHot) * (0.22 + 0.78 * depthFade) * eyeVoid * pulse * isFault;
    outAlpha *= mix(1.0, (0.28 + 0.56 * rimHair + 0.18 * glow) * (0.18 + 0.82 * depthFade) * eyeVoid, isFault);
  }

  // ── Beveled Hex Pressure Cells (Scene 5) ──
  if (isHex > 0.01) {
    vec2 core = vWorldPos.xy - vec2(-0.48, 0.26);
    float distCore = length(core);
    float coreLight = exp(-distCore * distCore * 2.15);
    vec2 toCore = normalize(-core + vec2(0.001));
    float dirRim = clamp(dot(normalize(vNorm.xy + toCore * 0.72), toCore) * 0.5 + 0.5, 0.18, 1.0);
    float glassGrain = smoothstep(0.70, 0.99, speck) * 0.035;
    // Deep obsidian-ruby plate interiors so bright crimson edges pop like jewels!
    vec3 cellBody = vec3(0.028, 0.001, 0.002) * (0.65 + 2.4 * coreLight) + vec3(0.24, 0.01, 0.015) * glassGrain * coreLight;
    vec3 cellGlow = vec3(0.78, 0.015, 0.025) * (rimSoft * 0.20 * coreLight + innerBevel * 0.22 * coreLight);
    vec3 cellRim = mix(vec3(0.92, 0.015, 0.025), vec3(1.55, 0.14, 0.09), coreLight) * rimHair * (0.30 + 1.55 * (coreLight + glow * 0.42)) * dirRim;
    outCol += (cellBody + cellGlow + cellRim) * isHex;
    outAlpha *= mix(1.0, 0.94 + 0.06 * rimHair, isHex);
  }

  // ── Brushed Graphite Architectural Origami (Scene 6) ──
  if (isGraphite > 0.01) {
    // Dramatic architectural top-left key light over deep charcoal matte aluminum slabs
    vec3 Lkey = normalize(vec3(-0.62 + uPointer.x * 0.20, 0.62 + uPointer.y * 0.16, 0.68));
    float diff = max(dot(N, Lkey), 0.0);
    float specMetal = pow(max(dot(N, normalize(Lkey + V)), 0.0), 36.0);
    float microBrush = brush * 0.18;
    float baseVal = clamp(0.012 + 0.135 * pow(diff, 1.45) + microBrush, 0.004, 0.42);
    vec3 slab = vec3(baseVal * 0.98, baseVal, baseVal * 1.04) * (0.38 + 0.92 * vCol.r);
    slab += vec3(0.28, 0.30, 0.34) * specMetal * (0.28 + 0.72 * glow);
    // Razor metallic silver crease glint on edges
    float edgeSheen = smoothstep(0.92, 0.996, vEdge) * (0.08 + 0.78 * glow);
    slab += vec3(0.88, 0.91, 0.96) * edgeSheen;
    slab *= mix(0.22, 1.0, smoothstep(-0.65, 0.35, vWorldPos.z));
    outCol += slab * isGraphite;
    outAlpha *= mix(1.0, 0.995, isGraphite);
  }

  // Fallback blend during non-geometry transition edge cases
  float anyMat = isAmber + isFault + isHex + isGraphite;
  if (anyMat < 0.01) discard;

  fragColor = vec4(outCol, clamp(outAlpha, 0.0, 1.0));
}
`;

// ── Layer 3: Continuous Anti-Aliased Silk Ribbons (96 strands × 36 segments) ──
export const RIBBON_VERT = `#version 300 es
precision highp float;

// Static (3)
layout(location = 0) in float aSide;
layout(location = 1) in float aAlong;
layout(location = 2) in float aStrandId;

// Scene A (4)
layout(location = 3) in vec3 aPosA;
layout(location = 4) in vec3 aNextA;
layout(location = 5) in vec4 aColA;
layout(location = 6) in float aWidthA;

// Scene B (4)
layout(location = 7) in vec3 aPosB;
layout(location = 8) in vec3 aNextB;
layout(location = 9) in vec4 aColB;
layout(location = 10) in float aWidthB;

uniform vec2 uResolution;
uniform float uTime;
uniform float uMorph;
uniform vec2 uPointer;

out float vSide;
out float vAlong;
out vec4 vCol;
out float vStrandId;

vec3 curlArc(vec3 p, float tArc, float seed, float along) {
  float ang = seed * 6.28318 + along * 4.2;
  return p + vec3(
    sin(ang) * 0.28 + cos(seed * 17.3) * 0.16,
    cos(ang * 1.13) * 0.24 + sin(seed * 11.7) * 0.12,
    sin(ang * 0.8 + seed * 5.0) * 0.30
  ) * tArc;
}

void main() {
  float delay = aStrandId * 0.24;
  float localT = clamp((uMorph - delay) / max(0.001, 1.0 - 0.24), 0.0, 1.0);
  float e = localT * localT * (3.0 - 2.0 * localT);
  float arc = sin(localT * 3.14159265);

  vec3 pos = curlArc(mix(aPosA, aPosB, e), arc, aStrandId, aAlong);
  vec3 nxt = curlArc(mix(aNextA, aNextB, e), arc, aStrandId, aAlong + 0.028);
  vec4 col = mix(aColA, aColB, e);
  float w = mix(aWidthA, aWidthB, e);

  // Subtle living shimmer drift
  float breath = sin(uTime * 0.65 + aStrandId * 9.0 + aAlong * 5.0);
  pos.x += breath * 0.008;
  pos.y += cos(uTime * 0.55 + aStrandId * 7.0 + aAlong * 4.0) * 0.008;
  nxt.x += breath * 0.008;
  nxt.y += cos(uTime * 0.55 + aStrandId * 7.0 + aAlong * 4.0) * 0.008;

  // Pointer parallax
  pos.xy += uPointer * 0.028;
  nxt.xy += uPointer * 0.028;

  float aspect = uResolution.x / max(uResolution.y, 1.0);
  vec2 clipP = vec2(pos.x / max(aspect / 1.6, 0.65), pos.y);
  vec2 clipN = vec2(nxt.x / max(aspect / 1.6, 0.65), nxt.y);
  vec2 dir = normalize(clipN - clipP + vec2(0.0001, 0.0));
  vec2 perp = vec2(-dir.y, dir.x);

  // Convert desired pixel thickness into clip-space width
  vec2 pxToClip = 2.0 / max(uResolution, vec2(1.0));
  float halfWidth = max(0.0, w * (1.0 + arc * 0.4));
  vec2 offset = perp * aSide * halfWidth * pxToClip * max(uResolution.y / 820.0, 0.75);

  gl_Position = vec4(clipP + offset, 0.0, 1.0);
  vSide = aSide;
  vAlong = aAlong;
  vCol = col;
  vStrandId = aStrandId;
}
`;

export const RIBBON_FRAG = `#version 300 es
precision highp float;

in float vSide;
in float vAlong;
in vec4 vCol;
in float vStrandId;

uniform float uTime;

out vec4 fragColor;

void main() {
  if (vCol.a < 0.004) discard;
  // Smooth anti-aliased Gaussian cross-section
  float crossProfile = exp(-vSide * vSide * 3.8);
  // Traveling subtle energy glint along each silk strand
  float wavePos = fract(uTime * 0.14 + vStrandId * 1.37);
  float d = abs(vAlong - wavePos);
  float shimmer = 1.0 + 0.55 * exp(-min(d, 1.0 - d) * 14.0);
  // Graceful taper at ends
  float ends = smoothstep(0.0, 0.08, vAlong) * smoothstep(1.0, 0.92, vAlong);
  float alpha = vCol.a * crossProfile * ends;
  if (alpha < 0.003) discard;
  fragColor = vec4(vCol.rgb * shimmer * alpha, alpha);
}
`;

// ── Layer 4: Persistent 16,384 Micro-Particles & 4-Point Diffraction Star Flares ──
export const PARTICLE_VERT = `#version 300 es
precision highp float;

// Scene A (3)
layout(location = 0) in vec3 aPosA;
layout(location = 1) in vec3 aColA;
layout(location = 2) in vec4 aMetaA; // x=size, y=alpha, z=flareType (0=dot,1=4ptStar), w=phase

// Scene B (3)
layout(location = 3) in vec3 aPosB;
layout(location = 4) in vec3 aColB;
layout(location = 5) in vec4 aMetaB;

uniform vec2 uResolution;
uniform float uDpr;
uniform float uTime;
uniform float uMorph;
uniform vec2 uPointer;

out vec3 vCol;
out float vAlpha;
out float vFlare;
out float vPhase;

void main() {
  float seed = aMetaA.w * 0.6 + aMetaB.w * 0.4;
  float delay = seed * 0.30;
  float localT = clamp((uMorph - delay) / max(0.001, 1.0 - 0.30), 0.0, 1.0);
  float e = localT * localT * (3.0 - 2.0 * localT);
  float arc = sin(localT * 3.14159265);

  vec3 pos = mix(aPosA, aPosB, e);
  vec3 col = mix(aColA, aColB, e);
  float sz = mix(aMetaA.x, aMetaB.x, e);
  float alpha = mix(aMetaA.y, aMetaB.y, e);
  float flare = mix(aMetaA.z, aMetaB.z, e);

  // Curved 3D swirl arc during transition so points visibly stream from shape A to B!
  vec3 perp = normalize(vec3(-pos.y + 0.02, pos.x + 0.01, sin(seed * 18.0)));
  float swirlMag = (0.16 + 0.24 * sin(seed * 27.1)) * arc;
  pos += perp * swirlMag;
  pos.z += cos(seed * 21.7) * 0.25 * arc;

  // Gentle organic breathing in idle state
  float idl = uTime * (0.42 + 0.35 * seed) + seed * 6.28318;
  float isStar = step(0.5, flare);
  float drift = mix(0.009, 0.002, isStar);
  pos.x += sin(idl) * drift + uPointer.x * (0.028 + 0.02 * clamp(pos.z, -0.5, 0.8));
  pos.y += cos(idl * 0.87) * drift + uPointer.y * (0.022 + 0.015 * clamp(pos.z, -0.5, 0.8));

  float aspect = uResolution.x / max(uResolution.y, 1.0);
  vec2 clipXY = vec2(pos.x / max(aspect / 1.6, 0.65), pos.y);
  gl_Position = vec4(clipXY, 0.0, 1.0);

  // Scale size gently by DPR and viewport height, boost mid-morph sparks slightly
  float vpScale = max(uResolution.y / 820.0, 0.72) * uDpr;
  float morphBoost = 1.0 + arc * 0.22 * (1.0 - isStar);
  gl_PointSize = clamp(sz * vpScale * morphBoost, 1.0, 64.0 * uDpr);

  float twinkle = 0.86 + 0.14 * sin(uTime * (1.4 + seed * 1.8) + seed * 31.0);
  vCol = col * (1.0 + arc * 0.28 * (1.0 - isStar));
  vAlpha = alpha * twinkle;
  vFlare = flare;
  vPhase = seed;
}
`;

export const PARTICLE_FRAG = `#version 300 es
precision highp float;

in vec3 vCol;
in float vAlpha;
in float vFlare;
in float vPhase;

out vec4 fragColor;

void main() {
  if (vAlpha < 0.004) discard;
  vec2 uv = gl_PointCoord - 0.5;
  float d = length(uv) * 2.0;

  if (vFlare > 0.45) {
    // Crisp astrophysical 4-point diffraction star flare
    float core = exp(-d * d * 18.0);
    float halo = exp(-d * d * 3.8) * 0.42;
    float spikeX = exp(-abs(uv.y) * 32.0) * exp(-abs(uv.x) * 4.4);
    float spikeY = exp(-abs(uv.x) * 32.0) * exp(-abs(uv.y) * 4.4);
    float diag = (exp(-abs(uv.x - uv.y) * 26.0) + exp(-abs(uv.x + uv.y) * 26.0)) * exp(-d * 4.5) * 0.22;
    float energy = core * 1.55 + halo + (spikeX + spikeY) * 0.72 + diag;
    float alpha = clamp(energy * vAlpha, 0.0, 1.0);
    if (alpha < 0.003) discard;
    vec3 starTint = mix(vCol, vec3(1.0, 0.99, 1.0), clamp(core * 0.85, 0.0, 1.0));
    fragColor = vec4(starTint * energy * vAlpha, alpha);
  } else {
    if (d > 1.0) discard;
    float soft = pow(max(0.0, 1.0 - d), 1.9);
    float alpha = soft * vAlpha;
    fragColor = vec4(vCol * alpha, alpha);
  }
}
`;

// ── Post-Processing: Selective HDR Bloom + Separable Gaussian + ACES Filmic + Dither ──
export const BLOOM_EXTRACT_FRAG = `#version 300 es
precision highp float;

in vec2 vUv;
out vec4 fragColor;

uniform sampler2D uScene;
uniform float uThreshold;

void main() {
  vec3 c = texture(uScene, vUv).rgb;
  float luma = dot(c, vec3(0.2126, 0.7152, 0.0722));
  float soft = max(0.0, luma - uThreshold);
  float weight = soft / max(luma, 0.0001);
  // Subtle knee boost for ultra-thin glowing hairlines and star spikes
  fragColor = vec4(c * weight * 1.15, 1.0);
}
`;

export const BLUR_FRAG = `#version 300 es
precision highp float;

in vec2 vUv;
out vec4 fragColor;

uniform sampler2D uTex;
uniform vec2 uDir;

void main() {
  vec3 sum = texture(uTex, vUv).rgb * 0.227027;
  sum += texture(uTex, vUv + uDir * 1.384615).rgb * 0.316216;
  sum += texture(uTex, vUv - uDir * 1.384615).rgb * 0.316216;
  sum += texture(uTex, vUv + uDir * 3.230769).rgb * 0.070270;
  sum += texture(uTex, vUv - uDir * 3.230769).rgb * 0.070270;
  fragColor = vec4(sum, 1.0);
}
`;

export const COMPOSITE_ACES_FRAG = `#version 300 es
precision highp float;

in vec2 vUv;
out vec4 fragColor;

uniform sampler2D uScene;
uniform sampler2D uBloom;
uniform float uBloomStrength;
uniform float uExposure;

float hashDither(vec2 p) {
  return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453);
}

vec3 acesFilm(vec3 x) {
  float a = 2.51;
  float b = 0.03;
  float c = 2.43;
  float d = 0.59;
  float e = 0.14;
  return clamp((x * (a * x + b)) / (x * (c * x + d) + e), 0.0, 1.0);
}

void main() {
  vec3 hdr = texture(uScene, vUv).rgb + texture(uBloom, vUv).rgb * uBloomStrength;
  vec3 mapped = acesFilm(hdr * uExposure);
  // Subtle OLED-calibrated contrast response (NO washed-out double pow(1/2.2) shadow lift!)
  vec3 finalCol = pow(max(mapped, vec3(0.0)), vec3(1.08));
  // Triangular anti-banding dither (eliminates dark gradient steps completely)
  float dither = (hashDither(gl_FragCoord.xy) + hashDither(gl_FragCoord.xy + vec2(37.0, 17.0)) - 1.0) / 255.0;
  fragColor = vec4(clamp(finalCol + dither, 0.0, 1.0), 1.0);
}
`;
