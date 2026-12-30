// 1:1 Port of Phase 2 Unity marine physics:
// - Right-handed Three.js Y-up with bow facing -Z when yaw = 0:
//     forward = (-sin(yaw), 0, -cos(yaw))
//     right   = ( cos(yaw), 0, -sin(yaw))
//   Turn RIGHT (steer +1, CW wheel) in Ahead => yaw decreases (-Y) => bow turns RIGHT (+X)!
//   Turn LEFT  (steer -1, CCW wheel) in Ahead => yaw increases (+Y) => bow turns LEFT (-X)!
//   Astern flips rudder swing authentically.
import { sampleWaterSurface } from './water.js';

export const MPS_TO_KNOTS = 1.943844;
export const KNOTS_TO_MPS = 0.514444;
export const SAFE_DOCK_KNOTS = 2.0;

export const TELEGRAPH_NOTCHES = [
  { id: -3, label: 'FULL ASTERN', throttle: -1.00 },
  { id: -2, label: 'HALF ASTERN', throttle: -0.66 },
  { id: -1, label: 'SLOW ASTERN', throttle: -0.33 },
  { id:  0, label: 'STOP (N)',    throttle:  0.00 },
  { id:  1, label: 'DEAD SLOW',   throttle:  0.22 },
  { id:  2, label: 'SLOW AHEAD',  throttle:  0.45 },
  { id:  3, label: 'HALF AHEAD',  throttle:  0.72 },
  { id:  4, label: 'FULL AHEAD',  throttle:  1.00 }
];

export const SHIP_SPECS = [
  {
    id: 'skiff',
    name: 'Harbor Skiff Taxi',
    cls: 'Small',
    price: 2500,
    pax: 6,
    cargo: 6,
    length: 7.8,
    beam: 2.7,
    draft: 0.7,
    massKg: 2400,
    maxKnots: 21,
    accel: 6.2,
    reverseRatio: 0.5,
    maxRudderDeg: 35,
    rudderRate: 52,
    turnAuthority: 0.68,
    spoolSec: 1.1,
    hasBowThruster: false,
    hasSternThruster: false,
    isSail: false,
    auxAssist: false,
    wheelLockDeg: 720,
    woodenWheel: false,
    wakeWidth: 2.4,
    camHelm:  { x: 0, y: 2.15, z: 1.35, lookZ: -12 },
    camBow:   { x: 0, y: 1.65, z: -3.2, lookZ: -20 },
    camChase: { dist: 16, height: 6.5 },
    camTop:   { height: 34 },
    camBroad: { x: 15, y: 3.8 }
  },
  {
    id: 'ferry',
    name: 'Metro River Ferry',
    cls: 'Medium',
    price: 45000,
    pax: 40,
    cargo: 45,
    length: 22,
    beam: 6.8,
    draft: 1.5,
    massKg: 52000,
    maxKnots: 17,
    accel: 3.4,
    reverseRatio: 0.48,
    maxRudderDeg: 34,
    rudderRate: 36,
    turnAuthority: 0.42,
    spoolSec: 1.8,
    hasBowThruster: true,
    hasSternThruster: false,
    isSail: false,
    auxAssist: false,
    wheelLockDeg: 720,
    woodenWheel: false,
    wakeWidth: 6.0,
    camHelm:  { x: 0, y: 6.2, z: -3.2, lookZ: -28 },
    camBow:   { x: 0, y: 3.4, z: -9.8, lookZ: -32 },
    camChase: { dist: 34, height: 12 },
    camTop:   { height: 58 },
    camBroad: { x: 32, y: 7.5 }
  },
  {
    id: 'corsair',
    name: 'Obsidian Corsair',
    cls: 'Heritage Sail Galleon',
    price: 350000,
    pax: 35,
    cargo: 40,
    length: 34,
    beam: 9.4,
    draft: 3.0,
    massKg: 260000,
    maxKnots: 16,
    accel: 2.8,
    reverseRatio: 0.38,
    maxRudderDeg: 32,
    rudderRate: 28,
    turnAuthority: 0.36,
    spoolSec: 2.1,
    hasBowThruster: false,
    hasSternThruster: false,
    isSail: true,
    auxAssist: true,
    wheelLockDeg: 900,
    woodenWheel: true,
    wakeWidth: 7.6,
    camHelm:  { x: 0, y: 6.75, z: 10.6, lookZ: -24 },
    camBow:   { x: 0, y: 5.0, z: -15.2, lookZ: -40 },
    camChase: { dist: 50, height: 18 },
    camTop:   { height: 78 },
    camBroad: { x: 46, y: 11.5 }
  },
  {
    id: 'cruise',
    name: 'Meridian Mega Cruise',
    cls: 'XL Heavy',
    price: 750000,
    pax: 260,
    cargo: 300,
    length: 62,
    beam: 13.5,
    draft: 4.0,
    massKg: 3200000,
    maxKnots: 19,
    accel: 1.9,
    reverseRatio: 0.42,
    maxRudderDeg: 30,
    rudderRate: 18,
    turnAuthority: 0.24,
    spoolSec: 3.2,
    hasBowThruster: true,
    hasSternThruster: true,
    isSail: false,
    auxAssist: false,
    wheelLockDeg: 720,
    woodenWheel: false,
    wakeWidth: 12.0,
    camHelm:  { x: 0, y: 15.8, z: -18.2, lookZ: -64 },
    camBow:   { x: 0, y: 7.8, z: -29.5, lookZ: -66 },
    camChase: { dist: 84, height: 28 },
    camTop:   { height: 118 },
    camBroad: { x: 74, y: 19 }
  }
];

export class ShipPhysics {
  constructor(spec) {
    this.reset(spec, 0, 200, 0);
  }

  reset(spec, x = 0, z = 200, yaw = 0) {
    this.spec = spec;
    this.x = x;
    this.y = 0;
    this.z = z;
    this.vx = 0;
    this.vz = 0;
    this.vy = 0;
    this.yaw = yaw;       // rad: 0 = facing -Z (toward ocean!), -PI/2 = +X (right/east), +PI/2 = -X (left/west)
    this.yawRate = 0;
    this.pitch = 0;
    this.roll = 0;
    this.spoolThrottle = 0;
    this.rudderDeg = 0;
    this.fuel = 1.0;
    this.hull = 1.0;
    this.comfort = 1.0;
    this.anchorDeployed = false;
    this.anchorX = x;
    this.anchorZ = z;
    this.isMoored = false;
    this.insideDock = null;
    this.sailEff = 0;
    this.windRelDeg = 0;
    this.waveKick = 0;
    this.waterDepth = 9.0;
    this.domain = 'River';
  }

  getForward() {
    return { x: -Math.sin(this.yaw), z: -Math.cos(this.yaw) };
  }

  getRight() {
    return { x: Math.cos(this.yaw), z: -Math.sin(this.yaw) };
  }

  getSpeedKnots() {
    return Math.hypot(this.vx, this.vz) * MPS_TO_KNOTS;
  }

  getHeadingDeg() {
    return ((-this.yaw * 180) / Math.PI % 360 + 360) % 360;
  }

  toggleAnchor() {
    if (this.isMoored) return false;
    this.anchorDeployed = !this.anchorDeployed;
    if (this.anchorDeployed) {
      this.anchorX = this.x;
      this.anchorZ = this.z;
    }
    return this.anchorDeployed;
  }

  tryToggleMoor() {
    if (this.isMoored) {
      this.isMoored = false;
      return { ok: true, moored: false };
    }
    if (!this.insideDock) {
      return { ok: false, reason: 'Enter a glowing side-parking berth first.' };
    }
    if (this.getSpeedKnots() > SAFE_DOCK_KNOTS) {
      return { ok: false, reason: `Slow below ${SAFE_DOCK_KNOTS.toFixed(1)} kn to moor (now ${this.getSpeedKnots().toFixed(1)} kn).` };
    }
    this.isMoored = true;
    this.anchorDeployed = false;
    this.vx = 0;
    this.vz = 0;
    this.yawRate = 0;
    this.spoolThrottle = 0;
    return { ok: true, moored: true, dock: this.insideDock };
  }

  step(dt, input, waterTime, seaMult, windVec, colliders) {
    const s = this.spec;
    const fwd = this.getForward();
    const right = this.getRight();

    // Multi-point buoyancy sampling (bow, stern, port, starboard)
    const hL = s.length * 0.42;
    const hB = s.beam * 0.42;
    const bowS = sampleWaterSurface(this.x + fwd.x * hL, this.z + fwd.z * hL, waterTime, seaMult);
    const stnS = sampleWaterSurface(this.x - fwd.x * hL, this.z - fwd.z * hL, waterTime, seaMult);
    const prtS = sampleWaterSurface(this.x - right.x * hB, this.z - right.z * hB, waterTime, seaMult);
    const stbS = sampleWaterSurface(this.x + right.x * hB, this.z + right.z * hB, waterTime, seaMult);
    const midS = sampleWaterSurface(this.x, this.z, waterTime, seaMult);

    this.waterDepth = midS.depth;
    this.domain = midS.domain;

    const avgY = (bowS.height + stnS.height + prtS.height + stbS.height + midS.height) / 5;
    const wavePitch = Math.atan2(bowS.height - stnS.height, s.length * 0.84) * (s.massKg > 500000 ? 0.45 : 0.9);
    const waveRoll = Math.atan2(prtS.height - stbS.height, s.beam * 0.84) * (s.massKg > 500000 ? 0.45 : 0.9);

    this.waveKick = Math.max(0, (Math.abs(bowS.height - stnS.height) - 0.35) * (s.woodenWheel ? 1.1 : 0.35));

    if (this.isMoored) {
      this.y += (avgY - this.y) * Math.min(1, dt * 4);
      this.pitch += (wavePitch * 0.35 - this.pitch) * Math.min(1, dt * 5);
      this.roll += (waveRoll * 0.35 - this.roll) * Math.min(1, dt * 5);
      this.rudderDeg += (0 - this.rudderDeg) * Math.min(1, dt * 4);
      return;
    }

    // Throttle spool inertia + brake reverse damping
    let targetThrottle = input.throttle;
    if (input.brake > 0.05 && Math.abs(targetThrottle) < 0.05) {
      const fs = this.vx * fwd.x + this.vz * fwd.z;
      if (Math.abs(fs) > 0.15) targetThrottle = -Math.sign(fs) * 0.65;
    }
    const maxStep = dt / s.spoolSec;
    if (Math.abs(targetThrottle - this.spoolThrottle) <= maxStep) {
      this.spoolThrottle = targetThrottle;
    } else {
      this.spoolThrottle += Math.sign(targetThrottle - this.spoolThrottle) * maxStep;
    }

    // Main propulsion thrust (sail ships use Wind + Sail Trim unless Aux Assist enabled)
    let driveAccel = 0;
    if (s.isSail) {
      const wm = Math.hypot(windVec.x, windVec.z);
      if (wm > 0.1) {
        const align = (fwd.x * windVec.x + fwd.z * windVec.z) / wm;
        this.windRelDeg = (Math.acos(Math.max(-1, Math.min(1, align))) * 180) / Math.PI;
        const polar = align > -0.65 ? Math.min(1, (align + 0.65) / 1.15) : 0;
        this.sailEff = polar * input.sailTrim;
        driveAccel += s.accel * 1.15 * this.sailEff;
      }
      if (input.auxAssist) {
        driveAccel += this.spoolThrottle * s.accel * (this.spoolThrottle < 0 ? s.reverseRatio * 1.4 : 1.0);
      }
    } else {
      driveAccel += this.spoolThrottle * s.accel * (this.spoolThrottle < 0 ? s.reverseRatio * 1.25 : 1.0);
    }

    this.vx += fwd.x * driveAccel * dt;
    this.vz += fwd.z * driveAccel * dt;

    if (Math.abs(this.spoolThrottle) > 0.05 && (!s.isSail || input.auxAssist)) {
      this.fuel = Math.max(0.05, this.fuel - Math.abs(this.spoolThrottle) * dt * 0.0022);
    }

    // Bow & Stern Thrusters (close-quarter side-parking)
    const bowCap = s.hasBowThruster ? 1.85 : (s.auxAssist && input.auxAssist ? 1.4 : 0);
    if (Math.abs(input.bowThruster) > 0.01 && bowCap > 0) {
      // Push bow laterally (+1 = Starboard/Right => yaw decreases!)
      this.vx += right.x * input.bowThruster * bowCap * 0.55 * dt;
      this.vz += right.z * input.bowThruster * bowCap * 0.55 * dt;
      this.yawRate -= input.bowThruster * 0.34 * dt;
    }
    if (s.hasSternThruster && Math.abs(input.sternThruster) > 0.01) {
      this.vx += right.x * input.sternThruster * 1.65 * 0.5 * dt;
      this.vz += right.z * input.sternThruster * 1.65 * 0.5 * dt;
      this.yawRate += input.sternThruster * 0.28 * dt;
    }

    // Rudder angle delay + exact directional sign
    const targetRudder = input.steer * s.maxRudderDeg;
    const rStep = s.rudderRate * dt;
    if (Math.abs(targetRudder - this.rudderDeg) <= rStep) {
      this.rudderDeg = targetRudder;
    } else {
      this.rudderDeg += Math.sign(targetRudder - this.rudderDeg) * rStep;
    }
    const rudderNorm = this.rudderDeg / s.maxRudderDeg; // -1 Left(Port) .. +1 Right(Starboard)

    const relVx = this.vx - midS.vx;
    const relVz = this.vz - midS.vz;
    const fwdSpeed = relVx * fwd.x + relVz * fwd.z;
    const latSpeed = relVx * right.x + relVz * right.z;

    const propWash = Math.abs(this.spoolThrottle) * 0.45;
    const authority = Math.min(1, Math.max(0.18, Math.abs(fwdSpeed) * 0.16 + propWash));
    const flowSign = fwdSpeed < -0.35 ? -1 : 1; // Backing astern flips rudder swing!

    // RIGHT rudder (+1) in Ahead => yawRate DECREASES (-Y right-handed) => bow turns RIGHT (+X)!
    this.yawRate -= rudderNorm * flowSign * s.turnAuthority * authority * dt * 2.2;

    // Hydrodynamic keel drag relative to live river/ocean current (drifts naturally downstream!)
    this.vx -= fwd.x * fwdSpeed * 0.42 * dt + right.x * latSpeed * 2.2 * dt;
    this.vz -= fwd.z * fwdSpeed * 0.42 * dt + right.z * latSpeed * 2.2 * dt;
    this.yawRate *= Math.exp(-1.9 * dt);

    // Anchor chain restoring spring resisting river current drift
    if (this.anchorDeployed) {
      const dx = this.x - this.anchorX;
      const dz = this.z - this.anchorZ;
      const dist = Math.hypot(dx, dz);
      if (dist > 1.2) {
        const pull = Math.min(5.0, (dist - 1.2) * 2.6);
        this.vx -= (dx / dist) * pull * dt;
        this.vz -= (dz / dist) * pull * dt;
      }
      this.vx *= Math.exp(-2.8 * dt);
      this.vz *= Math.exp(-2.8 * dt);
    }

    // Soft speed limit
    const maxMps = s.maxKnots * KNOTS_TO_MPS * (this.spoolThrottle < -0.05 ? s.reverseRatio : 1);
    const spd = Math.hypot(this.vx - midS.vx, this.vz - midS.vz);
    if (spd > maxMps && maxMps > 0.5) {
      const scale = maxMps / spd;
      this.vx = midS.vx + (this.vx - midS.vx) * scale;
      this.vz = midS.vz + (this.vz - midS.vz) * scale;
    }

    this.x += this.vx * dt;
    this.z += this.vz * dt;
    this.yaw += this.yawRate * dt;

    // World boundary soft containment (open ocean horizon)
    this.x = Math.max(-460, Math.min(460, this.x));
    this.z = Math.max(-460, Math.min(410, this.z));

    // Simple robust collision resolution against piers, riverbanks, islands & bridge pillars
    let hitSeverity = 0;
    const hullR = Math.max(2.2, s.beam * 0.55);
    for (const c of colliders) {
      if (c.type === 'circle') {
        const dx = this.x - c.x;
        const dz = this.z - c.z;
        const minDist = c.r + hullR;
        const d = Math.hypot(dx, dz);
        if (d < minDist && d > 0.001) {
          const nx = dx / d, nz = dz / d;
          this.x = c.x + nx * minDist;
          this.z = c.z + nz * minDist;
          const vn = this.vx * nx + this.vz * nz;
          if (vn < 0) {
            hitSeverity = Math.max(hitSeverity, Math.abs(vn) / 6.0);
            this.vx -= nx * vn * 1.25;
            this.vz -= nz * vn * 1.25;
          }
        }
      } else if (c.type === 'box') {
        const cx = Math.max(c.minX, Math.min(c.maxX, this.x));
        const cz = Math.max(c.minZ, Math.min(c.maxZ, this.z));
        const dx = this.x - cx;
        const dz = this.z - cz;
        const d = Math.hypot(dx, dz);
        if (d < hullR && d > 0.0001) {
          const nx = dx / d, nz = dz / d;
          this.x = cx + nx * hullR;
          this.z = cz + nz * hullR;
          const vn = this.vx * nx + this.vz * nz;
          if (vn < 0) {
            hitSeverity = Math.max(hitSeverity, Math.abs(vn) / 6.0);
            this.vx -= nx * vn * 1.2;
            this.vz -= nz * vn * 1.2;
          }
        }
      }
    }

    if (hitSeverity > 0.14) {
      this.hull = Math.max(0.15, this.hull - hitSeverity * 0.09);
      this.comfort = Math.max(0.2, this.comfort - hitSeverity * 0.14);
    }

    // Heave, pitch & roll response (with turn heel leaning)
    const heelTurn = rudderNorm * Math.min(1, Math.max(-0.5, fwdSpeed / 10)) * 0.08;
    const heaveAlpha = Math.min(1, dt * (s.massKg > 500000 ? 2.4 : 6.0));
    this.y += (avgY - this.y) * heaveAlpha;
    this.pitch += (wavePitch - this.pitch) * heaveAlpha;
    this.roll += (waveRoll + heelTurn - this.roll) * heaveAlpha;
  }
}
