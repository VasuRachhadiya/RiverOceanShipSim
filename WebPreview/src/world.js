// Detailed River & Ocean world: embankments, arched bridge, glowing side-parking slips,
// tropical white-sand lagoon beach, rocky lighthouse island with rotating volumetric beam,
// channel buoys, seagulls, and proportioned passenger crowds with rolling luggage.
import * as THREE from 'three';

function stdMat(color, rough = 0.72, metal = 0.05, emissive = 0) {
  return new THREE.MeshStandardMaterial({
    color,
    roughness: rough,
    metalness: metal,
    emissive,
    emissiveIntensity: emissive ? 1.4 : 0
  });
}

// Realistic proportioned humanoid passenger (no blocky cubes!) carrying rolling suitcase/bag
function createPassengerFigure(skinHex, topHex, pantsHex, hasSuitcase, hasHat) {
  const g = new THREE.Group();
  const skin = stdMat(skinHex, 0.65, 0.02);
  const top = stdMat(topHex, 0.78, 0.02);
  const pants = stdMat(pantsHex, 0.82, 0.02);

  for (const lx of [-0.11, 0.11]) {
    const leg = new THREE.Mesh(new THREE.CapsuleGeometry(0.085, 0.62, 6, 8), pants);
    leg.position.set(lx, 0.44, 0);
    g.add(leg);
  }
  const torso = new THREE.Mesh(new THREE.CapsuleGeometry(0.18, 0.42, 6, 10), top);
  torso.position.y = 1.12;
  torso.scale.set(1.05, 1.0, 0.72);
  g.add(torso);

  const head = new THREE.Mesh(new THREE.SphereGeometry(0.145, 12, 10), skin);
  head.position.y = 1.62;
  g.add(head);

  if (hasHat) {
    const brim = new THREE.Mesh(new THREE.CylinderGeometry(0.27, 0.27, 0.03, 12), stdMat(0xe8d5a8, 0.85));
    brim.position.y = 1.72;
    const crown = new THREE.Mesh(new THREE.CylinderGeometry(0.13, 0.16, 0.12, 12), stdMat(0xe8d5a8, 0.85));
    crown.position.y = 1.79;
    g.add(brim, crown);
  }

  for (const ax of [-0.24, 0.24]) {
    const arm = new THREE.Mesh(new THREE.CapsuleGeometry(0.055, 0.42, 5, 8), skin);
    arm.position.set(ax, 1.12, 0);
    g.add(arm);
  }

  if (hasSuitcase) {
    const caseColor = [0x243d5c, 0x8b2c2c, 0x2f5d47, 0xb8862b][Math.floor(Math.random() * 4)];
    const bag = new THREE.Mesh(new THREE.BoxGeometry(0.24, 0.44, 0.36), stdMat(caseColor, 0.55, 0.25));
    bag.position.set(0.38, 0.26, 0.05);
    const handle = new THREE.Mesh(new THREE.CylinderGeometry(0.015, 0.015, 0.42, 6), stdMat(0x222222, 0.4, 0.8));
    handle.position.set(0.38, 0.65, 0.05);
    g.add(bag, handle);
  }
  return g;
}

function createPalmTree(x, y, z, scale = 1) {
  const g = new THREE.Group();
  const trunk = new THREE.Mesh(new THREE.CylinderGeometry(0.18 * scale, 0.34 * scale, 6.8 * scale, 8), stdMat(0x7c5a38, 0.9));
  trunk.position.y = 3.2 * scale;
  trunk.rotation.z = (Math.random() - 0.5) * 0.22;
  g.add(trunk);
  const leafMat = stdMat(0x2e7d32, 0.78);
  for (let i = 0; i < 6; i++) {
    const a = (i / 6) * Math.PI * 2;
    const frond = new THREE.Mesh(new THREE.ConeGeometry(1.1 * scale, 4.4 * scale, 5), leafMat);
    frond.position.set(Math.cos(a) * 1.45 * scale, 6.4 * scale, Math.sin(a) * 1.45 * scale);
    frond.rotation.z = Math.cos(a) * 1.15;
    frond.rotation.x = -Math.sin(a) * 1.15;
    g.add(frond);
  }
  g.position.set(x, y, z);
  return g;
}

export function buildWorld(scene) {
  const colliders = [];
  const docks = [
    { id: 'central',    name: 'Central Riverfront Slip 1', x: -46, z: 245, w: 18, l: 44, biome: 'Riverfront',   fee: 0,  baseFare: 340,  pax: 6,  side: -1 },
    { id: 'warehouse',  name: 'Historic Warehouse Pier 2', x: 46,  z: 145, w: 18, l: 44, biome: 'Warehouse',    fee: 0,  baseFare: 480,  pax: 12, side: 1 },
    { id: 'promenade',  name: 'Promenade Ferry Slip 3',    x: -46, z: 55,  w: 20, l: 50, biome: 'Riverfront',   fee: 25, baseFare: 680,  pax: 24, side: -1 },
    { id: 'lagoon',     name: 'Tropical Lagoon Jetty',     x: -116, z: -215, w: 22, l: 46, biome: 'Beach Lagoon', fee: 40, baseFare: 1450, pax: 18, side: -1 },
    { id: 'lighthouse', name: 'Beacon Headland Landing',   x: 132, z: -225, w: 22, l: 42, biome: 'Lighthouse',   fee: 65, baseFare: 2650, pax: 14, side: 1 }
  ];

  // --- River Embankments & Urban Promenades ---
  const stoneMat = stdMat(0x7d8084, 0.85);
  const lawnMat = stdMat(0x4b7742, 0.9);
  const roofColors = [0x8b4a3d, 0x3b4e63, 0xa88f64, 0x5c6670];

  for (const side of [-1, 1]) {
    const bankX = side * 98;
    const bank = new THREE.Mesh(new THREE.BoxGeometry(84, 6.2, 460), stoneMat);
    bank.position.set(bankX, 0.6, 215);
    scene.add(bank);
    colliders.push({ type: 'box', minX: side * 56, maxX: side * 140, minZ: -15, maxZ: 445 });

    const park = new THREE.Mesh(new THREE.BoxGeometry(78, 0.5, 452), lawnMat);
    park.position.set(bankX + side * 4, 3.85, 215);
    scene.add(park);

    // Riverfront buildings, warehouses, streetlamps & trees
    for (let z = 25; z <= 390; z += 44) {
      const bH = 9 + ((z * 13 + side * 7) % 16);
      const bW = 18 + (z % 8);
      const b = new THREE.Mesh(new THREE.BoxGeometry(bW, bH, 24), stdMat(0xcac4b8, 0.8));
      b.position.set(side * 96, 3.8 + bH * 0.5, z);
      const roof = new THREE.Mesh(new THREE.BoxGeometry(bW + 0.8, 1.4, 24.8), stdMat(roofColors[(z + 100) % roofColors.length], 0.72));
      roof.position.set(side * 96, 3.8 + bH + 0.7, z);
      scene.add(b, roof);

      // Promenade streetlamp
      const pole = new THREE.Mesh(new THREE.CylinderGeometry(0.11, 0.14, 5.2, 6), stdMat(0x282d33, 0.45, 0.8));
      pole.position.set(side * 60, 6.2, z + 10);
      const bulb = new THREE.Mesh(new THREE.SphereGeometry(0.32, 8, 8), stdMat(0xffe7ad, 0.2, 0, 0xffcc66));
      bulb.position.set(side * 60, 8.9, z + 10);
      scene.add(pole, bulb);
    }
  }

  // --- Overhead Arched River Bridge (spanning channel at z = 98, tall clearance!) ---
  const bridgeDeck = new THREE.Mesh(new THREE.BoxGeometry(126, 2.2, 16), stdMat(0x6e7378, 0.8));
  bridgeDeck.position.set(0, 39.5, 98);
  const arch = new THREE.Mesh(new THREE.TorusGeometry(59, 2.1, 10, 42, Math.PI), stdMat(0x3a4a58, 0.6, 0.4));
  arch.position.set(0, 2.5, 98);
  scene.add(bridgeDeck, arch);

  // --- Tropical White-Sand Lagoon Beach Island (-170, -230) ---
  const beachSand = new THREE.Mesh(new THREE.CylinderGeometry(52, 68, 5.0, 28), stdMat(0xe8d6ad, 0.92));
  beachSand.position.set(-170, 0.2, -230);
  scene.add(beachSand);
  colliders.push({ type: 'circle', x: -170, z: -230, r: 52 });

  const dune = new THREE.Mesh(new THREE.SphereGeometry(28, 18, 12), stdMat(0x4f8446, 0.92));
  dune.scale.set(1.2, 0.35, 1.0);
  dune.position.set(-182, 2.2, -242);
  scene.add(dune);

  for (let i = 0; i < 12; i++) {
    const a = (i / 12) * Math.PI * 2;
    scene.add(createPalmTree(-170 + Math.cos(a) * 34, 2.5, -230 + Math.sin(a) * 34, 0.9 + (i % 3) * 0.2));
  }
  // Wooden beach jetty extending toward Lagoon berth
  const jetty = new THREE.Mesh(new THREE.BoxGeometry(28, 0.65, 5.2), stdMat(0x8a6744, 0.82));
  jetty.position.set(-122, 1.9, -215);
  scene.add(jetty);

  // Tiki parasols & beachgoers
  const umbrellaColors = [0xe84855, 0x2d82b7, 0xf9dc5c, 0x3bb273];
  for (let i = 0; i < 6; i++) {
    const px = -148 + (i % 3) * 11;
    const pz = -205 - Math.floor(i / 3) * 14;
    const umb = new THREE.Mesh(new THREE.ConeGeometry(2.1, 0.9, 8), stdMat(umbrellaColors[i % 4], 0.8));
    umb.position.set(px, 4.4, pz);
    const pole = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.06, 2.1, 6), stdMat(0x5a422b, 0.8));
    pole.position.set(px, 3.3, pz);
    scene.add(umb, pole);
  }

  // --- Rocky Cliffside Headland + Functioning Stone Lighthouse (+175, -245) ---
  const cliff = new THREE.Mesh(new THREE.CylinderGeometry(31, 44, 9.5, 16), stdMat(0x5d6268, 0.92));
  cliff.position.set(175, 2.0, -245);
  scene.add(cliff);
  colliders.push({ type: 'circle', x: 175, z: -245, r: 34 });

  const lhTower = new THREE.Mesh(new THREE.CylinderGeometry(3.2, 5.2, 26, 18), stdMat(0xf2efe9, 0.72));
  lhTower.position.set(175, 19.0, -245);
  const lhStripe = new THREE.Mesh(new THREE.CylinderGeometry(4.0, 4.6, 7.5, 18), stdMat(0xb8302c, 0.65));
  lhStripe.position.set(175, 16.5, -245);
  const lhCap = new THREE.Mesh(new THREE.ConeGeometry(3.9, 4.2, 16), stdMat(0x28323c, 0.4, 0.7));
  lhCap.position.set(175, 35.6, -245);
  const lhLantern = new THREE.Mesh(new THREE.CylinderGeometry(2.5, 2.5, 3.2, 12), stdMat(0xfff2bd, 0.2, 0, 0xffd270));
  lhLantern.position.set(175, 32.8, -245);
  scene.add(lhTower, lhStripe, lhCap, lhLantern);

  // Rotating volumetric lighthouse light beam
  const beaconPivot = new THREE.Group();
  beaconPivot.position.set(175, 32.8, -245);
  const beamGeo = new THREE.ConeGeometry(16, 145, 20, 1, true);
  beamGeo.translate(0, -72.5, 0);
  beamGeo.rotateZ(Math.PI / 2);
  const beamMat = new THREE.MeshBasicMaterial({
    color: 0xffe9a6,
    transparent: true,
    opacity: 0.14,
    depthWrite: false,
    side: THREE.DoubleSide
  });
  const beamA = new THREE.Mesh(beamGeo, beamMat);
  const beamB = new THREE.Mesh(beamGeo, beamMat);
  beamB.rotation.y = Math.PI;
  const beaconLight = new THREE.SpotLight(0xffe79e, 3.2, 220, Math.PI / 9, 0.6, 1.0);
  beaconLight.position.set(0, 0, 0);
  beaconLight.target.position.set(140, -14, 0);
  beaconPivot.add(beamA, beamB, beaconLight, beaconLight.target);
  scene.add(beaconPivot);

  const lhPier = new THREE.Mesh(new THREE.BoxGeometry(20, 0.65, 5.0), stdMat(0x7d654e, 0.84));
  lhPier.position.set(142, 1.8, -225);
  scene.add(lhPier);

  // --- Side-Parking Slips, Glowing Guides & Queued Passengers ---
  const dockMarkers = [];
  const passengerGroups = [];
  const skins = [0xf1c29b, 0xd19a6e, 0x8d5524, 0xe0ac69, 0xc68642];
  const tops = [0x2a6f97, 0xc94c4c, 0x3b8c6e, 0xe0a43b, 0xf2f2f2, 0x624c8a];
  const pants = [0x2b3440, 0x4e555d, 0x5c4a3a, 0x1e2c3a];

  for (const d of docks) {
    // Glowing anti-Z-fighting parking zone box lifted +0.16m above waterline
    const zoneMat = new THREE.MeshBasicMaterial({
      color: 0xffb703,
      transparent: true,
      opacity: 0.72,
      side: THREE.DoubleSide,
      depthWrite: false,
      polygonOffset: true,
      polygonOffsetFactor: -2
    });
    const zoneOutline = new THREE.Mesh(new THREE.PlaneGeometry(d.w, d.l), zoneMat);
    zoneOutline.rotation.x = -Math.PI / 2;
    zoneOutline.position.set(d.x, 0.16, d.z);
    zoneOutline.renderOrder = 4;
    zoneMat.opacity = 0.22;
    scene.add(zoneOutline);

    // Floating dock corner bollards
    const corners = [
      [d.x - d.w * 0.5, d.z - d.l * 0.5], [d.x + d.w * 0.5, d.z - d.l * 0.5],
      [d.x - d.w * 0.5, d.z + d.l * 0.5], [d.x + d.w * 0.5, d.z + d.l * 0.5]
    ];
    const beaconMats = [];
    for (const [cx, cz] of corners) {
      const bMat = stdMat(0xffb703, 0.3, 0.1, 0xffaa00);
      const post = new THREE.Mesh(new THREE.CylinderGeometry(0.32, 0.32, 2.2, 8), bMat);
      post.position.set(cx, 1.1, cz);
      scene.add(post);
      beaconMats.push(bMat);
    }

    // Queued passengers with suitcases standing on adjacent pier
    const pGroup = new THREE.Group();
    const pierX = d.x + d.side * (d.w * 0.68);
    const pierY = (d.biome === 'Riverfront' || d.biome === 'Warehouse') ? 3.85 : 2.15;
    for (let i = 0; i < Math.min(8, d.pax); i++) {
      const fig = createPassengerFigure(
        skins[i % skins.length],
        tops[(i + d.pax) % tops.length],
        pants[i % pants.length],
        i % 2 === 0,
        d.biome === 'Beach Lagoon' && i % 2 === 1
      );
      fig.position.set(pierX + d.side * (Math.floor(i / 4) * 1.4), pierY, d.z - 8 + (i % 4) * 3.4);
      pGroup.add(fig);
    }
    scene.add(pGroup);
    passengerGroups.push({ dockId: d.id, group: pGroup, baseY: pierY });

    dockMarkers.push({ dock: d, plane: zoneOutline, mat: zoneMat, beaconMats });
  }

  // --- Channel Buoys (Flashing Red Port / Green Starboard) ---
  const buoys = [];
  for (let z = 30; z >= -180; z -= 65) {
    for (const side of [-1, 1]) {
      const bx = side * 38;
      const col = side < 0 ? 0xe03232 : 0x22b84c;
      const buoy = new THREE.Mesh(new THREE.CylinderGeometry(0.65, 1.1, 2.4, 10), stdMat(col, 0.45, 0.25));
      const bulb = new THREE.Mesh(new THREE.SphereGeometry(0.28, 8, 8), stdMat(col, 0.2, 0, col));
      bulb.position.y = 1.65;
      buoy.add(bulb);
      buoy.position.set(bx, 0.2, z);
      scene.add(buoy);
      buoys.push({ mesh: buoy, bulb, phase: z * 0.1 + side, baseX: bx, baseZ: z });
    }
  }

  // --- Circling Seagulls ---
  const gulls = [];
  const gullMat = stdMat(0xf5f5f5, 0.6);
  for (let i = 0; i < 10; i++) {
    const g = new THREE.Group();
    const lw = new THREE.Mesh(new THREE.BoxGeometry(1.1, 0.08, 0.35), gullMat);
    lw.position.x = -0.55;
    const rw = new THREE.Mesh(new THREE.BoxGeometry(1.1, 0.08, 0.35), gullMat);
    rw.position.x = 0.55;
    g.add(lw, rw);
    scene.add(g);
    gulls.push({ group: g, lw, rw, cx: (i % 2 === 0 ? -155 : 165), cz: -225, r: 28 + i * 5, y: 18 + (i % 4) * 5, speed: 0.35 + (i % 3) * 0.12, angle: i * 0.9 });
  }

  return { docks, dockMarkers, colliders, beaconPivot, beamMat, beaconLight, buoys, gulls, passengerGroups };
}
