// Detailed procedural 3D ships + animated steering wheel + billowing sails + stern wake & bow spray pools.
import * as THREE from 'three';
import { sampleWaterSurface } from './water.js';

function makeMat(color, rough = 0.55, metal = 0.1, emissive = 0) {
  return new THREE.MeshStandardMaterial({
    color,
    roughness: rough,
    metalness: metal,
    emissive,
    emissiveIntensity: emissive ? 1.5 : 0
  });
}

function buildSpokedWheel(radius, spokes, woodColor, brassColor) {
  const grp = new THREE.Group();
  const rim = new THREE.Mesh(
    new THREE.TorusGeometry(radius, radius * 0.10, 10, 28),
    makeMat(woodColor, 0.55, 0.15)
  );
  grp.add(rim);

  const innerRing = new THREE.Mesh(
    new THREE.TorusGeometry(radius * 0.68, radius * 0.045, 8, 22),
    makeMat(brassColor, 0.35, 0.8)
  );
  grp.add(innerRing);

  const hub = new THREE.Mesh(
    new THREE.CylinderGeometry(radius * 0.18, radius * 0.18, radius * 0.16, 12),
    makeMat(brassColor, 0.3, 0.85)
  );
  hub.rotation.x = Math.PI / 2;
  grp.add(hub);

  const spokeGeo = new THREE.CylinderGeometry(radius * 0.04, radius * 0.032, radius * 2.52, 8);
  const spokeMat = makeMat(woodColor, 0.5, 0.12);
  for (let i = 0; i < spokes / 2; i++) {
    const sp = new THREE.Mesh(spokeGeo, spokeMat);
    sp.rotation.z = (i * Math.PI) / (spokes / 2);
    grp.add(sp);
  }
  return grp;
}

function addNavLights(root, halfBeam, bowZ, sternZ, mastY) {
  const lights = new THREE.Group();
  const port = new THREE.Mesh(new THREE.SphereGeometry(0.18, 10, 8), makeMat(0xff2a2a, 0.3, 0, 0xff2222));
  port.position.set(-halfBeam, 2.2, bowZ * 0.35);
  const stbd = new THREE.Mesh(new THREE.SphereGeometry(0.18, 10, 8), makeMat(0x28ff54, 0.3, 0, 0x22ff44));
  stbd.position.set(halfBeam, 2.2, bowZ * 0.35);
  const mast = new THREE.Mesh(new THREE.SphereGeometry(0.2, 10, 8), makeMat(0xfff6d0, 0.3, 0, 0xfff0b0));
  mast.position.set(0, mastY, -bowZ * 0.08);
  const spot = new THREE.SpotLight(0xfff2cc, 0, 95, Math.PI / 5, 0.5, 1.3);
  spot.position.set(0, mastY * 0.55, bowZ * 0.65);
  spot.target.position.set(0, 0, bowZ - 55);
  lights.add(port, stbd, mast, spot, spot.target);
  root.add(lights);
  return { group: lights, spot };
}

export function buildShipModel(spec) {
  const root = new THREE.Group();
  let helmWheel = null;
  let sails = [];
  let gangplank = null;

  if (spec.id === 'skiff') {
    // Classic wooden harbor river taxi skiff
    const hull = new THREE.Mesh(new THREE.BoxGeometry(2.6, 1.0, 6.4), makeMat(0x6c4223, 0.72, 0.05));
    hull.position.y = 0.25;
    hull.castShadow = true;
    const bow = new THREE.Mesh(new THREE.ConeGeometry(1.85, 2.4, 4), makeMat(0x6c4223, 0.72, 0.05));
    bow.rotation.set(-Math.PI / 2, Math.PI / 4, 0);
    bow.scale.set(1, 1, 0.55);
    bow.position.set(0, 0.25, -3.9);
    const gunwale = new THREE.Mesh(new THREE.BoxGeometry(2.85, 0.16, 6.6), makeMat(0xd9be8a, 0.55));
    gunwale.position.y = 0.78;
    const canopy = new THREE.Mesh(new THREE.BoxGeometry(2.3, 0.12, 3.6), makeMat(0xf4efe6, 0.6));
    canopy.position.set(0, 2.1, 0.6);
    for (const px of [-1.0, 1.0]) {
      for (const pz of [-0.9, 2.0]) {
        const post = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.05, 1.4, 8), makeMat(0x2a2f35, 0.4, 0.7));
        post.position.set(px, 1.45, pz);
        root.add(post);
      }
    }
    const consoleBox = new THREE.Mesh(new THREE.BoxGeometry(0.9, 0.85, 0.6), makeMat(0x2c3642, 0.5, 0.3));
    consoleBox.position.set(0, 1.05, -0.35);
    helmWheel = buildSpokedWheel(0.32, 6, 0x3b2718, 0xcba14a);
    helmWheel.position.set(0, 1.48, 0.0);
    const seats = new THREE.Mesh(new THREE.BoxGeometry(2.1, 0.32, 0.6), makeMat(0xaa442c, 0.65));
    seats.position.set(0, 0.82, 1.65);
    root.add(hull, bow, gunwale, canopy, consoleBox, helmWheel, seats);
  } else if (spec.id === 'ferry') {
    const hull = new THREE.Mesh(new THREE.BoxGeometry(6.6, 2.1, 18.0), makeMat(0x1f3a52, 0.48, 0.25));
    hull.position.y = 0.55;
    hull.castShadow = true;
    const stripe = new THREE.Mesh(new THREE.BoxGeometry(6.8, 0.35, 18.2), makeMat(0xf0b22d, 0.4, 0.15));
    stripe.position.y = 1.45;
    const bow = new THREE.Mesh(new THREE.ConeGeometry(4.7, 5.2, 4), makeMat(0x1f3a52, 0.48, 0.25));
    bow.rotation.set(-Math.PI / 2, Math.PI / 4, 0);
    bow.scale.set(1, 1, 0.46);
    bow.position.set(0, 0.55, -11.3);
    const mainCabin = new THREE.Mesh(new THREE.BoxGeometry(5.6, 2.6, 12.2), makeMat(0xf0f4f7, 0.4, 0.1));
    mainCabin.position.set(0, 2.9, 1.2);
    const glass = new THREE.Mesh(new THREE.BoxGeometry(5.72, 1.15, 10.6), makeMat(0x1f4b66, 0.15, 0.75));
    glass.position.set(0, 3.1, 1.2);
    const bridge = new THREE.Mesh(new THREE.BoxGeometry(4.8, 2.0, 4.4), makeMat(0xf6f8fa, 0.35, 0.15));
    bridge.position.set(0, 5.2, -3.2);
    const bGlass = new THREE.Mesh(new THREE.BoxGeometry(4.92, 0.95, 3.2), makeMat(0x15354c, 0.15, 0.8));
    bGlass.position.set(0, 5.35, -3.95);
    const dash = new THREE.Mesh(new THREE.BoxGeometry(3.2, 0.9, 0.8), makeMat(0x222930, 0.5, 0.35));
    dash.position.set(0, 4.7, -4.65);
    helmWheel = buildSpokedWheel(0.45, 8, 0x3b2c20, 0xc9a350);
    helmWheel.position.set(0, 5.25, -4.18);
    root.add(hull, stripe, bow, mainCabin, glass, bridge, bGlass, dash, helmWheel);
  } else if (spec.id === 'corsair') {
    // OBSIDIAN CORSAIR — Trademark-safe weathered dark triple-masted pirate galleon
    const darkOak = makeMat(0x1c1715, 0.82, 0.08);
    const railOak = makeMat(0x2a211c, 0.78, 0.1);
    const blackSailMat = new THREE.MeshStandardMaterial({
      color: 0x161418,
      roughness: 0.92,
      metalness: 0.02,
      side: THREE.DoubleSide
    });
    const brassMat = makeMat(0xc99c3c, 0.32, 0.86, 0x3b2404);
    const lanternMat = makeMat(0xffc966, 0.25, 0.2, 0xff9f2e);

    const lowerHull = new THREE.Mesh(new THREE.BoxGeometry(8.6, 3.6, 26), darkOak);
    lowerHull.position.y = 1.1;
    lowerHull.castShadow = true;
    const bowProw = new THREE.Mesh(new THREE.ConeGeometry(6.1, 8.8, 4), darkOak);
    bowProw.rotation.set(-Math.PI / 2, Math.PI / 4, 0);
    bowProw.scale.set(1, 1, 0.6);
    bowProw.position.set(0, 1.35, -16.8);
    const bowsprit = new THREE.Mesh(new THREE.CylinderGeometry(0.18, 0.38, 12.0, 10), railOak);
    bowsprit.rotation.x = Math.PI / 2.42;
    bowsprit.position.set(0, 4.4, -20.5);

    const deck = new THREE.Mesh(new THREE.BoxGeometry(8.2, 0.3, 25), makeMat(0x3a2d24, 0.85));
    deck.position.y = 2.95;

    // Raised stern quarterdeck + ornate brass stern gallery & glowing lanterns
    const quarterDeck = new THREE.Mesh(new THREE.BoxGeometry(8.3, 2.4, 9.2), darkOak);
    quarterDeck.position.set(0, 4.15, 9.6);
    const gallery = new THREE.Mesh(new THREE.BoxGeometry(7.8, 1.4, 0.6), brassMat);
    gallery.position.set(0, 4.2, 14.2);
    for (const lx of [-2.4, 0, 2.4]) {
      const lamp = new THREE.Mesh(new THREE.BoxGeometry(0.55, 0.9, 0.55), lanternMat);
      lamp.position.set(lx, 5.85, 14.25);
      root.add(lamp);
      if (lx === 0) {
        const pl = new THREE.PointLight(0xffaa44, 18, 28);
        pl.position.set(0, 6.0, 14.6);
        root.add(pl);
      }
    }

    // Gunport cannons along both flanks
    for (let z = -7; z <= 6; z += 4.3) {
      for (const side of [-1, 1]) {
        const barrel = new THREE.Mesh(new THREE.CylinderGeometry(0.18, 0.24, 1.6, 8), makeMat(0x1f2226, 0.45, 0.85));
        barrel.rotation.z = side * (Math.PI / 2);
        barrel.position.set(side * 4.55, 2.35, z);
        root.add(barrel);
      }
    }

    // 3 Tall Masts + yardarms + billowing curved black sails
    const mastDefs = [
      { z: -7.5, h: 20, w: 9.2, sH: 6.2 },
      { z: 0.8,  h: 26, w: 12.0, sH: 8.2 },
      { z: 8.8,  h: 18, w: 8.0, sH: 5.5 }
    ];
    for (const m of mastDefs) {
      const mast = new THREE.Mesh(new THREE.CylinderGeometry(0.24, 0.46, m.h, 10), railOak);
      mast.position.set(0, 2.8 + m.h * 0.5, m.z);
      root.add(mast);

      for (const tier of [0.46, 0.78]) {
        const y = 2.8 + m.h * tier;
        const yard = new THREE.Mesh(new THREE.CylinderGeometry(0.12, 0.14, m.w * (tier > 0.6 ? 0.74 : 1), 8), railOak);
        yard.rotation.z = Math.PI / 2;
        yard.position.set(0, y + m.sH * 0.45, m.z - 0.3);
        root.add(yard);

        const sailGeo = new THREE.PlaneGeometry(m.w * (tier > 0.6 ? 0.72 : 0.96), m.sH * (tier > 0.6 ? 0.68 : 0.95), 8, 6);
        const sailMesh = new THREE.Mesh(sailGeo, blackSailMat);
        sailMesh.position.set(0, y, m.z - 0.48);
        sailMesh.userData = { basePos: sailGeo.attributes.position.array.slice() };
        sails.push(sailMesh);
        root.add(sailMesh);
      }
    }

    // SIGNATURE CARVED MULTI-SPOKE WOODEN SHIP'S WHEEL on the quarterdeck helm!
    const binnacle = new THREE.Mesh(new THREE.BoxGeometry(0.95, 1.35, 0.95), railOak);
    binnacle.position.set(0, 5.95, 9.5);
    const compassTop = new THREE.Mesh(new THREE.CylinderGeometry(0.32, 0.35, 0.18, 16), brassMat);
    compassTop.position.set(0, 6.68, 9.5);
    helmWheel = buildSpokedWheel(0.76, 10, 0x4b2f1b, 0xd4a644);
    helmWheel.position.set(0, 6.18, 9.95);
    root.add(lowerHull, bowProw, bowsprit, deck, quarterDeck, gallery, binnacle, compassTop, helmWheel);
  } else {
    // MERIDIAN MEGA CRUISE SHIP
    const hull = new THREE.Mesh(new THREE.BoxGeometry(13.2, 5.4, 52.0), makeMat(0x0f2744, 0.42, 0.25));
    hull.position.y = 1.8;
    hull.castShadow = true;
    const redStripe = new THREE.Mesh(new THREE.BoxGeometry(13.4, 0.7, 52.2), makeMat(0xc42e35, 0.45));
    redStripe.position.y = 0.25;
    const bow = new THREE.Mesh(new THREE.ConeGeometry(9.35, 13.0, 4), makeMat(0x0f2744, 0.42, 0.25));
    bow.rotation.set(-Math.PI / 2, Math.PI / 4, 0);
    bow.scale.set(1, 1, 0.58);
    bow.position.set(0, 1.8, -31.8);
    root.add(hull, redStripe, bow);

    const white = makeMat(0xf4f7fa, 0.35, 0.12);
    const darkGlass = makeMat(0x163854, 0.12, 0.85);
    for (let d = 0; d < 4; d++) {
      const len = 42 - d * 5.2;
      const deckBlock = new THREE.Mesh(new THREE.BoxGeometry(11.6 - d * 0.6, 2.35, len), white);
      deckBlock.position.set(0, 5.6 + d * 2.45, 2.5 + d * 0.9);
      const winBand = new THREE.Mesh(new THREE.BoxGeometry(11.75 - d * 0.6, 0.9, len - 2.0), darkGlass);
      winBand.position.set(0, 5.75 + d * 2.45, 2.5 + d * 0.9);
      root.add(deckBlock, winBand);
    }
    const bridgeWing = new THREE.Mesh(new THREE.BoxGeometry(15.2, 2.2, 4.8), white);
    bridgeWing.position.set(0, 14.8, -19.2);
    const bGlass = new THREE.Mesh(new THREE.BoxGeometry(15.35, 1.15, 2.8), darkGlass);
    bGlass.position.set(0, 15.05, -20.5);
    const funnel = new THREE.Mesh(new THREE.CylinderGeometry(1.9, 2.6, 5.8, 16), makeMat(0xc42e35, 0.42, 0.25));
    funnel.position.set(0, 17.6, 9.5);
    helmWheel = buildSpokedWheel(0.45, 6, 0x262f3a, 0xd4b054);
    helmWheel.position.set(0, 14.95, -20.0);
    root.add(bridgeWing, bGlass, funnel, helmWheel);
  }

  // Gangplank (deploys automatically when moored in Parking Mode!)
  gangplank = new THREE.Mesh(new THREE.BoxGeometry(1.6, 0.14, 5.8), makeMat(0x8e6945, 0.78));
  gangplank.position.set(-spec.beam * 0.65, 1.4, 0);
  gangplank.rotation.y = Math.PI / 2;
  gangplank.visible = false;
  root.add(gangplank);

  const nav = addNavLights(root, spec.beam * 0.52, -spec.length * 0.46, spec.length * 0.46, Math.max(4, spec.beam * 0.95));
  return { root, helmWheel, sails, navLights: nav, gangplank };
}

export function animateSails(sails, time, sailTrim, eff) {
  for (const s of sails) {
    s.scale.y = Math.max(0.22, sailTrim);
    const pos = s.geometry.attributes.position;
    const base = s.userData.basePos;
    const billow = (0.35 + eff * 1.45) * sailTrim;
    for (let i = 0; i < pos.count; i++) {
      const bx = base[i * 3];
      const by = base[i * 3 + 1];
      const bz = base[i * 3 + 2];
      const u = Math.cos((bx / 6.0) * 1.2);
      const v = Math.cos((by / 5.0) * 1.1);
      const ripple = Math.sin(time * 3.1 + by * 0.8 + bx * 0.4) * 0.12;
      pos.setZ(i, bz - Math.max(0, u * v) * billow + ripple);
    }
    pos.needsUpdate = true;
    s.geometry.computeVertexNormals();
  }
}

// Dynamic anti-Z-fighting stern propeller boil + Kelvin V-wake arms + bow spray pool
export class WakeSystem {
  constructor(scene) {
    this.scene = scene;
    this.maxItems = 140;
    this.foamItems = [];
    this.sprayItems = [];
    this.timer = 0;

    const foamGeo = new THREE.PlaneGeometry(1, 1);
    foamGeo.rotateX(-Math.PI / 2);
    this.foamGeo = foamGeo;

    const sprayGeo = new THREE.SphereGeometry(0.22, 6, 5);
    this.sprayGeo = sprayGeo;
  }

  clear() {
    for (const f of this.foamItems) this.scene.remove(f.mesh);
    for (const s of this.sprayItems) this.scene.remove(s.mesh);
    this.foamItems = [];
    this.sprayItems = [];
  }

  spawnFoam(x, z, yaw, width, length, alpha, life, driftX, driftZ) {
    const mat = new THREE.MeshBasicMaterial({
      color: 0xf4fbff,
      transparent: true,
      opacity: alpha,
      depthWrite: false,
      polygonOffset: true,
      polygonOffsetFactor: -1,
      polygonOffsetUnits: -1
    });
    const mesh = new THREE.Mesh(this.foamGeo, mat);
    mesh.position.set(x, 0.08, z);
    mesh.rotation.y = yaw;
    mesh.scale.set(width, 1, length);
    mesh.renderOrder = 3;
    this.scene.add(mesh);
    this.foamItems.push({ mesh, age: 0, life, startAlpha: alpha, startW: width, startL: length, driftX, driftZ });
    if (this.foamItems.length > this.maxItems) {
      const old = this.foamItems.shift();
      this.scene.remove(old.mesh);
      old.mesh.material.dispose();
    }
  }

  spawnSpray(x, y, z, vx, vy, vz, life) {
    const mat = new THREE.MeshBasicMaterial({ color: 0xeef9ff, transparent: true, opacity: 0.72, depthWrite: false });
    const mesh = new THREE.Mesh(this.sprayGeo, mat);
    mesh.position.set(x, y, z);
    this.scene.add(mesh);
    this.sprayItems.push({ mesh, vx, vy, vz, age: 0, life });
    if (this.sprayItems.length > 64) {
      const old = this.sprayItems.shift();
      this.scene.remove(old.mesh);
      old.mesh.material.dispose();
    }
  }

  update(dt, phys, waterTime, seaMult) {
    const fwd = phys.getForward();
    const right = phys.getRight();
    const absThrottle = Math.abs(phys.spoolThrottle);
    const fwdSpeed = phys.vx * fwd.x + phys.vz * fwd.z;
    const reversing = phys.spoolThrottle < -0.05;
    const rudderNorm = phys.rudderDeg / phys.spec.maxRudderDeg;

    this.timer += dt;
    if (this.timer >= 0.095) {
      this.timer = 0;
      const sternX = phys.x - fwd.x * (phys.spec.length * 0.49);
      const sternZ = phys.z - fwd.z * (phys.spec.length * 0.49);

      // Deflect propeller boil opposite rudder turn, flip forward around hull in Astern!
      const flowDir = reversing ? 1 : -1;
      const midSample = sampleWaterSurface(sternX, sternZ, waterTime, seaMult);
      const washSpeed = absThrottle * 5.2;
      const washVx = midSample.vx + (fwd.x * flowDir - right.x * rudderNorm * 0.45) * washSpeed;
      const washVz = midSample.vz + (fwd.z * flowDir - right.z * rudderNorm * 0.45) * washSpeed;

      if (absThrottle > 0.05 || Math.abs(fwdSpeed) > 0.7) {
        const intensity = Math.min(0.75, absThrottle * 0.62 + Math.abs(fwdSpeed) * 0.045);
        this.spawnFoam(
          sternX, sternZ, phys.yaw,
          phys.spec.wakeWidth * (reversing ? 1.18 : 0.72),
          Math.max(1.8, phys.spec.length * 0.14),
          intensity,
          reversing ? 2.4 : 4.2,
          washVx, washVz
        );
      }

      // Persistent Kelvin V-wake arms (~19.47° half-angle) when moving Ahead!
      if (!reversing && fwdSpeed > 1.2) {
        const halfB = phys.spec.beam * 0.5;
        const armAlpha = Math.min(0.62, (fwdSpeed - 1.0) / 8.5);
        for (const side of [-1, 1]) {
          const ax = sternX + right.x * halfB * side;
          const az = sternZ + right.z * halfB * side;
          this.spawnFoam(
            ax, az, phys.yaw + side * 0.34,
            Math.max(0.75, phys.spec.beam * 0.18),
            Math.max(2.6, fwdSpeed * 0.45),
            armAlpha,
            4.8,
            midSample.vx + right.x * side * 1.45,
            midSample.vz + right.z * side * 1.45
          );
        }
      }

      // Bow spray particles slicing through waves at speed
      if (!reversing && fwdSpeed > 3.2) {
        const bowX = phys.x + fwd.x * (phys.spec.length * 0.45);
        const bowZ = phys.z + fwd.z * (phys.spec.length * 0.45);
        for (const side of [-1, 1]) {
          this.spawnSpray(
            bowX + right.x * side * phys.spec.beam * 0.36,
            phys.y + 0.5,
            bowZ + right.z * side * phys.spec.beam * 0.36,
            phys.vx * 0.4 + right.x * side * (2.6 + Math.random() * 1.8),
            2.4 + Math.random() * 2.1,
            phys.vz * 0.4 + right.z * side * (2.6 + Math.random() * 1.8),
            0.75
          );
        }
      }
    }

    for (let i = this.foamItems.length - 1; i >= 0; i--) {
      const f = this.foamItems[i];
      f.age += dt;
      if (f.age >= f.life) {
        this.scene.remove(f.mesh);
        f.mesh.material.dispose();
        this.foamItems.splice(i, 1);
        continue;
      }
      const t = f.age / f.life;
      f.mesh.position.x += f.driftX * dt;
      f.mesh.position.z += f.driftZ * dt;
      f.mesh.position.y = sampleWaterSurface(f.mesh.position.x, f.mesh.position.z, waterTime, seaMult).height + 0.08;
      f.mesh.scale.set(f.startW * (1 + t * 2.1), 1, f.startL * (1 + t * 1.1));
      f.mesh.material.opacity = f.startAlpha * (1 - t) * (1 - t);
    }

    for (let i = this.sprayItems.length - 1; i >= 0; i--) {
      const sp = this.sprayItems[i];
      sp.age += dt;
      if (sp.age >= sp.life) {
        this.scene.remove(sp.mesh);
        sp.mesh.material.dispose();
        this.sprayItems.splice(i, 1);
        continue;
      }
      sp.vy -= 9.0 * dt;
      sp.mesh.position.x += sp.vx * dt;
      sp.mesh.position.y += sp.vy * dt;
      sp.mesh.position.z += sp.vz * dt;
      sp.mesh.material.opacity = 0.72 * (1 - sp.age / sp.life);
    }
  }
}
