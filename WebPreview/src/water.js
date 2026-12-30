// Synced CPU/GPU Gerstner wave ocean solver + spline-driven river current field.
// Mirrors Unity Assets/_Project/Water/OceanWaveSolver.cs and RiverFlowField.cs.
import * as THREE from 'three';

export const SEA_STATES = {
  calm:   { label: 'Calm',         mult: 0.35, wind: 2.2 },
  breezy: { label: 'Breezy',       mult: 0.85, wind: 5.0 },
  choppy: { label: 'Choppy Swell', mult: 1.45, wind: 8.6 },
  stormy: { label: 'Stormy',       mult: 2.15, wind: 13.0 }
};

export const GERSTNER_WAVES = [
  { dx: 0.92, dz: 0.38,  amp: 0.52, wl: 34.0, steep: 0.28, speed: 1.00 },
  { dx: 0.45, dz: 0.89,  amp: 0.30, wl: 21.0, steep: 0.24, speed: 1.08 },
  { dx: -0.62, dz: 0.78, amp: 0.19, wl: 13.0, steep: 0.20, speed: 1.15 },
  { dx: 0.18, dz: -0.98, amp: 0.12, wl: 7.5,  steep: 0.16, speed: 1.24 },
  { dx: -0.88, dz: -0.46, amp: 0.08, wl: 4.8, steep: 0.14, speed: 1.32 },
  { dx: 0.70, dz: -0.71, amp: 0.05, wl: 3.2,  steep: 0.12, speed: 1.40 }
].map(w => {
  const len = Math.hypot(w.dx, w.dz);
  const k = (2 * Math.PI) / w.wl;
  return {
    dx: w.dx / len,
    dz: w.dz / len,
    amp: w.amp,
    steep: w.steep,
    k,
    omega: Math.sqrt(9.81 * k) * w.speed
  };
});

// River channel flows north (upstream z=+420) down to ocean estuary (z=-40) and out to sea (z < -40)
export const RIVER_HALF_WIDTH = 56;
export const CALM_SLIPS = [
  { x: -46, z: 245, r: 24, mult: 0.12 }, // Central Riverfront Slip 1 (West)
  { x: 46,  z: 145, r: 24, mult: 0.12 }, // Historic Warehouse Slip 2 (East)
  { x: -46, z: 55,  r: 26, mult: 0.14 }  // Promenade Ferry Slip 3 (West)
];

export function sampleRiverCurrent(x, z) {
  if (z < -80 || z > 460) {
    return { vx: 0, vz: 0, weight: 0, depth: 24 };
  }
  const absX = Math.abs(x);
  const maxBank = RIVER_HALF_WIDTH * 1.4;
  if (absX > maxBank) {
    return { vx: 0, vz: 0, weight: 0, depth: 20 };
  }

  // Smooth river mouth blend from z=0 (river) into z=-80 (open ocean)
  const mouthBlend = z >= 0 ? 1 : Math.max(0, (z + 80) / 80);
  const lateralNorm = Math.min(1, absX / RIVER_HALF_WIDTH);
  const bankBlend = absX <= RIVER_HALF_WIDTH ? 1 : Math.max(0, 1 - (absX - RIVER_HALF_WIDTH) / (RIVER_HALF_WIDTH * 0.4));
  const weight = mouthBlend * bankBlend;

  // Parabolic cross-channel flow: swift center (2.1 m/s), slow banks
  let crossFactor = Math.max(0.14, 1 - 0.86 * lateralNorm * lateralNorm);
  for (const s of CALM_SLIPS) {
    const d = Math.hypot(x - s.x, z - s.z);
    if (d < s.r) {
      const edge = 1 - d / s.r;
      crossFactor = Math.min(crossFactor, 1 + (s.mult - 1) * edge);
    }
  }

  const speed = 2.1 * crossFactor * weight;
  // River flows downstream toward the ocean (-Z direction!)
  return {
    vx: 0,
    vz: -speed,
    weight,
    depth: 9.5 - 7.8 * lateralNorm * lateralNorm
  };
}

export function sampleOceanWave(x, z, time, seaMult) {
  let h = 0;
  let crest = 0;
  const count = GERSTNER_WAVES.length;
  for (let i = 0; i < count; i++) {
    const w = GERSTNER_WAVES[i];
    const amp = w.amp * seaMult;
    const phase = w.k * (w.dx * x + w.dz * z) - w.omega * time;
    const s = Math.sin(phase);
    h += amp * s;
    const c = Math.max(0, Math.min(1, (s - 0.52) / 0.48)) * Math.min(1, amp * 1.4);
    if (c > crest) crest = c;
  }
  return { height: h, crest };
}

export function sampleWaterSurface(x, z, time, seaMult) {
  const river = sampleRiverCurrent(x, z);
  const ocean = sampleOceanWave(x, z, time, seaMult);
  // Dampen ocean waves smoothly upstream inside river channel
  const waveScale = 1 - river.weight * 0.82;
  const height = ocean.height * waveScale;
  return {
    height,
    vx: river.vx,
    vz: river.vz,
    depth: river.weight > 0.5 ? river.depth : computeCoastalDepth(x, z),
    domain: river.weight > 0.6 ? 'River' : (river.weight > 0.05 ? 'Estuary' : 'Ocean'),
    crest: ocean.crest * waveScale
  };
}

export function computeCoastalDepth(x, z) {
  // Tropical lagoon beach island around (-170, -230)
  const dBeach = Math.hypot(x + 170, z + 230);
  // Rocky lighthouse island around (+175, -245)
  const dLight = Math.hypot(x - 175, z + 245);
  // Riverbank walls
  const dMinIsland = Math.min(dBeach - 54, dLight - 36);
  if (dMinIsland < 24) {
    return Math.max(0.4, dMinIsland * 0.65 + 1.2);
  }
  return 26;
}

export function createWaterMesh(seaStateKey = 'breezy') {
  const geo = new THREE.PlaneGeometry(1100, 1100, 160, 160);
  geo.rotateX(-Math.PI / 2);

  // Encode shore/riverbank attenuation cleanly into a custom attribute (no heavy depth tex pass!)
  const pos = geo.attributes.position;
  const shoreArr = new Float32Array(pos.count);
  const depthArr = new Float32Array(pos.count);
  for (let i = 0; i < pos.count; i++) {
    const wx = pos.getX(i);
    const wz = pos.getZ(i);
    const river = sampleRiverCurrent(wx, wz);
    const depth = river.weight > 0.35 ? river.depth : computeCoastalDepth(wx, wz);
    depthArr[i] = Math.min(1, depth / 14);
    shoreArr[i] = Math.min(1, Math.max(0.16, 1 - river.weight * 0.82));
  }
  geo.setAttribute('aDepth', new THREE.BufferAttribute(depthArr, 1));
  geo.setAttribute('aWaveScale', new THREE.BufferAttribute(shoreArr, 1));

  const waveDirs = GERSTNER_WAVES.map(w => new THREE.Vector4(w.dx, w.dz, w.amp, w.steep));
  const waveParams = GERSTNER_WAVES.map(w => new THREE.Vector4(w.k, w.omega, 0, 0));

  const uniforms = {
    uTime: { value: 0 },
    uSeaMult: { value: SEA_STATES[seaStateKey].mult },
    uWaveDirs: { value: waveDirs },
    uWaveParams: { value: waveParams },
    uSunDir: { value: new THREE.Vector3(0.48, 0.72, -0.5).normalize() },
    uSunColor: { value: new THREE.Color(0xfff4d6) },
    uShallowColor: { value: new THREE.Color(0x1498a6) },
    uDeepColor: { value: new THREE.Color(0x092447) },
    uSkyColor: { value: new THREE.Color(0x8ec5ea) },
    uFoamColor: { value: new THREE.Color(0xeef7ff) },
    uFogColor: { value: new THREE.Color(0x9bc8e8) },
    uFogDensity: { value: 0.0014 }
  };

  const mat = new THREE.ShaderMaterial({
    uniforms,
    transparent: false,
    depthWrite: true,
    vertexShader: /* glsl */ `
      uniform float uTime;
      uniform float uSeaMult;
      uniform vec4 uWaveDirs[6];
      uniform vec4 uWaveParams[6];
      attribute float aDepth;
      attribute float aWaveScale;
      varying vec3 vWorldPos;
      varying vec3 vNormal;
      varying float vDepth;
      varying float vCrest;
      varying float vRiverFlow;

      void main() {
        vec4 wp = modelMatrix * vec4(position, 1.0);
        float y = 0.0;
        vec3 tangent = vec3(1.0, 0.0, 0.0);
        vec3 binormal = vec3(0.0, 0.0, 1.0);
        float crest = 0.0;

        for (int i = 0; i < 6; i++) {
          vec2 dir = uWaveDirs[i].xy;
          float amp = uWaveDirs[i].z * uSeaMult * aWaveScale;
          float steep = uWaveDirs[i].w;
          float k = uWaveParams[i].x;
          float omega = uWaveParams[i].y;
          float q = (k * amp > 0.0001) ? min(steep, 0.14) / (k * amp) : 0.0;
          float phase = k * dot(dir, wp.xz) - omega * uTime;
          float sp = sin(phase);
          float cp = cos(phase);
          float wa = k * amp;

          y += amp * sp;
          crest = max(crest, clamp((sp - 0.50) / 0.50, 0.0, 1.0) * clamp(amp * 1.45, 0.0, 1.0));
          tangent += vec3(-q * dir.x * dir.x * wa * sp, dir.x * wa * cp, -q * dir.x * dir.y * wa * sp);
          binormal += vec3(-q * dir.x * dir.y * wa * sp, dir.y * wa * cp, -q * dir.y * dir.y * wa * sp);
        }

        wp.y = y;
        vWorldPos = wp.xyz;
        vNormal = normalize(cross(binormal, tangent));
        vDepth = aDepth;
        vCrest = crest;
        vRiverFlow = 1.0 - aWaveScale;
        gl_Position = projectionMatrix * viewMatrix * wp;
      }
    `,
    fragmentShader: /* glsl */ `
      uniform float uTime;
      uniform vec3 uSunDir;
      uniform vec3 uSunColor;
      uniform vec3 uShallowColor;
      uniform vec3 uDeepColor;
      uniform vec3 uSkyColor;
      uniform vec3 uFoamColor;
      uniform vec3 uFogColor;
      uniform float uFogDensity;
      varying vec3 vWorldPos;
      varying vec3 vNormal;
      varying float vDepth;
      varying float vCrest;
      varying float vRiverFlow;

      float hash21(vec2 p) {
        p = fract(p * vec2(123.34, 456.21));
        p += dot(p, p + 45.32);
        return fract(p.x * p.y);
      }

      float noise(vec2 p) {
        vec2 i = floor(p);
        vec2 f = fract(p);
        f = f * f * (3.0 - 2.0 * f);
        float a = hash21(i);
        float b = hash21(i + vec2(1.0, 0.0));
        float c = hash21(i + vec2(0.0, 1.0));
        float d = hash21(i + vec2(1.0, 1.0));
        return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
      }

      void main() {
        // Dual micro-ripple normals + river downstream flow lines
        vec2 flow = vec2(0.0, vRiverFlow * uTime * 2.1);
        vec2 uv1 = vWorldPos.xz * 0.17 + vec2(uTime * 0.24, uTime * 0.14) + flow * 0.18;
        vec2 uv2 = vWorldPos.xz * 0.29 + vec2(-uTime * 0.18, uTime * 0.21) + flow * 0.28;
        float n1 = noise(uv1) - 0.5;
        float n2 = noise(uv2) - 0.5;
        vec3 N = normalize(vNormal + vec3(n1 * 0.14 + n2 * 0.10, 0.0, n2 * 0.14 - n1 * 0.10));

        vec3 V = normalize(cameraPosition - vWorldPos);
        float fresnel = pow(1.0 - max(dot(N, V), 0.0), 3.3);
        vec3 baseWater = mix(uShallowColor, uDeepColor, smoothstep(0.05, 0.82, vDepth));

        // Subtle emerald/slate tint inside the river channel
        vec3 riverTint = vec3(0.07, 0.26, 0.29);
        baseWater = mix(baseWater, riverTint, vRiverFlow * 0.65);

        // Downstream streak glints so player visually feels river current velocity
        float streaks = smoothstep(0.62, 0.88, noise(vec2(vWorldPos.x * 0.35, vWorldPos.z * 0.08 + uTime * 0.95))) * vRiverFlow;

        float ndotl = clamp(dot(N, uSunDir) * 0.5 + 0.5, 0.22, 1.0);
        vec3 H = normalize(uSunDir + V);
        float spec = pow(max(dot(N, H), 0.0), 190.0) * 1.15;

        // Breaking shoreline foam + wave crest foam
        float shorePulse = 0.5 + 0.5 * sin(vDepth * 38.0 - uTime * 3.0);
        float shoreFoam = (1.0 - smoothstep(0.04, 0.26, vDepth)) * mix(0.45, 0.95, shorePulse);
        float foamMask = clamp(shoreFoam + vCrest * 0.68 + streaks * 0.28, 0.0, 1.0);

        vec3 color = mix(baseWater * ndotl, uSkyColor * (0.52 + 0.48 * fresnel), fresnel * 0.68);
        color += uSunColor * spec;
        color = mix(color, uFoamColor * ndotl, foamMask * 0.88);

        float dist = length(cameraPosition - vWorldPos);
        float fog = 1.0 - exp(-pow(dist * uFogDensity, 2.0));
        color = mix(color, uFogColor, clamp(fog, 0.0, 1.0));

        gl_FragColor = vec4(color, 1.0);
      }
    `
  });

  const mesh = new THREE.Mesh(geo, mat);
  mesh.receiveShadow = false;
  mesh.position.y = 0;
  return mesh;
}
