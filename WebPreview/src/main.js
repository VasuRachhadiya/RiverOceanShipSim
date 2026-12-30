import * as THREE from 'three';
import { createWaterMesh, sampleWaterSurface, SEA_STATES } from './water.js';
import { SHIP_SPECS, ShipPhysics, TELEGRAPH_NOTCHES, SAFE_DOCK_KNOTS } from './physics.js';
import { buildShipModel, animateSails, WakeSystem } from './ships.js';
import { buildWorld } from './world.js';
import { MarineAudio } from './audio.js';

const CAMERA_MODES = ['Chase', 'Helm 1P', 'Bow', 'Top-Down', 'Orbit 360°', 'Broadside'];
const TIME_PRESETS = {
  day:    { sky: 0x87c2eb, fog: 0x9bc8e8, sun: 0xfff5dc, sunI: 2.3, hemi: 1.05, sunPos: [120, 180, -140], beam: 0.12 },
  sunset: { sky: 0xe69564, fog: 0xd98a62, sun: 0xffb36b, sunI: 2.1, hemi: 0.68, sunPos: [200, 48, -180],  beam: 0.30 },
  night:  { sky: 0x0b1729, fog: 0x0d1d33, sun: 0x8bb0e8, sunI: 0.55, hemi: 0.32, sunPos: [-120, 110, 90], beam: 0.44 }
};

// --- Renderer & Scene (Strict Anti-Flicker & Anti-Blur Baseline) ---
const canvas = document.getElementById('simCanvas');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
renderer.setSize(window.innerWidth, window.innerHeight);
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.02;

const scene = new THREE.Scene();
scene.background = new THREE.Color(TIME_PRESETS.day.sky);
scene.fog = new THREE.FogExp2(TIME_PRESETS.day.fog, 0.0014);

// Ratio 2500 / 0.5 = 5000:1 -> zero Z-fighting across riverfronts, docks & ocean horizon
const camera = new THREE.PerspectiveCamera(56, window.innerWidth / window.innerHeight, 0.5, 2500);
camera.position.set(0, 8, 220);

const hemiLight = new THREE.HemisphereLight(0xd9eeff, 0x3b5868, 1.05);
scene.add(hemiLight);

const sunLight = new THREE.DirectionalLight(0xfff5dc, 2.3);
sunLight.position.set(120, 180, -140);
sunLight.castShadow = true;
sunLight.shadow.mapSize.set(1024, 1024);
sunLight.shadow.camera.near = 20;
sunLight.shadow.camera.far = 420;
sunLight.shadow.normalBias = 0.08;
scene.add(sunLight);

// --- World, Water & Wake ---
let seaStateKey = 'breezy';
const waterMesh = createWaterMesh(seaStateKey);
scene.add(waterMesh);
const world = buildWorld(scene);
const wake = new WakeSystem(scene);
const audio = new MarineAudio();

// --- Ship State ---
let activeSpec = SHIP_SPECS[0];
let shipPhys = new ShipPhysics(activeSpec);
let shipVisual = buildShipModel(activeSpec);
scene.add(shipVisual.root);

// --- Controls & UI State ---
let cash = 2500;
let camModeIdx = 0; // Default Chase (click/press C for Helm 1P!)
let steerMode = 'wheel'; // 'wheel' | 'arrows'
let wheelAngleDeg = 0;   // CSS CW = +deg = Right/Starboard; CCW = -deg = Left/Port
let draggingWheel = false;
let prevWheelPtrAngle = 0;
let arrowL = false, arrowR = false;
let telegraphNotch = 0;
let bowThrL = false, bowThrR = false;
let stnThrL = false, stnThrR = false;
let navLightsOn = true;
let hornHeld = false;
let orbitYaw = 0.65, orbitPitch = 0.28, orbitDist = 30;
let draggingOrbit = false, prevOrbitX = 0, prevOrbitY = 0;
const keys = new Set();

// --- Mission / Taxi Loop ---
let missionIdx = 0;
const MISSIONS = [
  { pickup: 'central',   dropoff: 'lagoon',     label: 'Tropical Lagoon Beach Shuttle', pax: 6,  luggage: 8,  base: 1150 },
  { pickup: 'lagoon',    dropoff: 'lighthouse', label: 'Lighthouse & Island Charter',   pax: 12, luggage: 10, base: 2450 },
  { pickup: 'promenade', dropoff: 'warehouse',  label: 'Riverfront Commuter Express',   pax: 18, luggage: 20, base: 720  },
  { pickup: 'warehouse', dropoff: 'lagoon',     label: 'Scenic Estuary Vacation Run',   pax: 24, luggage: 22, base: 1880 }
];
let missionStage = 'pickup'; // 'pickup' | 'boarding' | 'voyage' | 'disembark'
let boardingTimer = 0;
let activeMission = MISSIONS[0];

// --- DOM Elements ---
const $ = id => document.getElementById(id);
const valSpeed = $('valSpeed'), valHeading = $('valHeading'), valDepth = $('valDepth');
const valRudder = $('valRudder'), valDomain = $('valDomain'), valWheelDeg = $('valWheelDeg');
const valCash = $('valCash'), valFuel = $('valFuel'), valComfort = $('valComfort');
const valTelegraph = $('valTelegraph'), valSailEff = $('valSailEff');
const virtualWheel = $('virtualWheel'), rngTelegraph = $('rngTelegraph');
const rngSail = $('rngSail'), chkAux = $('chkAux'), sailPanel = $('sailPanel');
const btnCam = $('btnCam'), camLabel = $('camLabel'), btnSteerMode = $('btnSteerMode');
const wheelContainer = $('wheelContainer'), arrowContainer = $('arrowContainer');
const dockPrompt = $('dockPrompt'), dockPromptName = $('dockPromptName'), dockPromptHint = $('dockPromptHint');
const boardingBar = $('boardingBar'), boardingFill = $('boardingFill'), boardingLabel = $('boardingLabel');
const receiptModal = $('receiptModal'), radarCtx = $('radarCanvas').getContext('2d');
const toastEl = $('bannerToast');
let toastTimer = 0;

function showToast(msg, dur = 2.6) {
  toastEl.textContent = msg;
  toastEl.classList.remove('hidden');
  toastTimer = dur;
}

function getDock(id) {
  return world.docks.find(d => d.id === id) || world.docks[0];
}

function updateMissionHud() {
  const pick = getDock(activeMission.pickup);
  const drop = getDock(activeMission.dropoff);
  $('missionTitle').textContent = activeMission.label;
  if (missionStage === 'pickup' || missionStage === 'boarding') {
    $('missionBadge').textContent = 'PICKUP';
    $('missionMeta').textContent = `Dock at ${pick.name} (${activeMission.pax} pax, ${activeMission.luggage} bags)`;
  } else {
    $('missionBadge').textContent = 'DROP-OFF';
    $('missionMeta').textContent = `Deliver to ${drop.name} · Est. $${activeMission.base.toLocaleString()}`;
  }
}

function selectShip(shipId) {
  const spec = SHIP_SPECS.find(s => s.id === shipId) || SHIP_SPECS[0];
  scene.remove(shipVisual.root);
  activeSpec = spec;
  shipPhys.reset(spec, 0, 210, 0);
  shipVisual = buildShipModel(spec);
  scene.add(shipVisual.root);
  wake.clear();
  wheelAngleDeg = 0;
  setTelegraph(0);

  document.body.classList.toggle('corsair-theme', spec.id === 'corsair');
  sailPanel.classList.toggle('hidden', !spec.isSail);
  $('btnBowL').classList.toggle('hidden', !spec.hasBowThruster && !spec.auxAssist);
  $('btnBowR').classList.toggle('hidden', !spec.hasBowThruster && !spec.auxAssist);
  $('btnSternL').classList.toggle('hidden', !spec.hasSternThruster);
  $('btnSternR').classList.toggle('hidden', !spec.hasSternThruster);
  orbitDist = spec.camChase.dist * 1.1;

  if (spec.id === 'corsair') {
    showToast('Obsidian Corsair loaded — carved wooden wheel & sail trim active!');
  } else {
    showToast(`Switched to ${spec.name}`);
  }
}

function setTelegraph(notchVal) {
  telegraphNotch = Math.max(-3, Math.min(4, Math.round(notchVal)));
  rngTelegraph.value = String(telegraphNotch);
  const entry = TELEGRAPH_NOTCHES.find(n => n.id === telegraphNotch);
  valTelegraph.textContent = entry ? entry.label : 'STOP (N)';
}

function cycleCamera() {
  camModeIdx = (camModeIdx + 1) % CAMERA_MODES.length;
  camLabel.textContent = CAMERA_MODES[camModeIdx];
  showToast(`Camera: ${CAMERA_MODES[camModeIdx]}`);
}

function applyTimeOfDay(key) {
  const p = TIME_PRESETS[key] || TIME_PRESETS.day;
  scene.background.setHex(p.sky);
  scene.fog.color.setHex(p.fog);
  waterMesh.material.uniforms.uFogColor.value.setHex(p.fog);
  waterMesh.material.uniforms.uSkyColor.value.setHex(p.sky);
  waterMesh.material.uniforms.uSunColor.value.setHex(p.sun);
  waterMesh.material.uniforms.uSunDir.value.set(...p.sunPos).normalize();
  sunLight.color.setHex(p.sun);
  sunLight.intensity = p.sunI;
  sunLight.position.set(...p.sunPos);
  hemiLight.intensity = p.hemi;
  world.beamMat.opacity = p.beam;
  world.beaconLight.intensity = key === 'day' ? 1.5 : 8.5;
}

function triggerMoor() {
  audio.unlock();
  const res = shipPhys.tryToggleMoor();
  if (!res.ok) {
    showToast(res.reason, 3.0);
    return;
  }
  audio.playBell();
  if (!res.moored) {
    shipVisual.gangplank.visible = false;
    showToast('Lines cast off — underway!');
    return;
  }
  shipVisual.gangplank.visible = true;

  const targetId = missionStage === 'pickup' ? activeMission.pickup : activeMission.dropoff;
  if (res.dock.id === targetId) {
    missionStage = missionStage === 'pickup' ? 'boarding' : 'disembark';
    boardingTimer = 0;
    boardingBar.classList.remove('hidden');
    boardingLabel.textContent = missionStage === 'boarding'
      ? `Gangplank lowered — boarding ${activeMission.pax} passengers...`
      : 'Passengers disembarking...';
  } else {
    showToast(`Moored at ${res.dock.name} (refueled & ready!).`);
    shipPhys.fuel = 1.0;
    shipPhys.hull = 1.0;
  }
}

function finishVoyage() {
  const dropDock = getDock(activeMission.dropoff);
  const base = activeMission.base;
  const luggageBonus = activeMission.luggage * 15;
  const comfortBonus = Math.round(base * (0.10 + shipPhys.comfort * 0.20));
  const parkBonus = Math.round(base * 0.15);
  const fuelFee = Math.round((1.0 - shipPhys.fuel) * 180);
  const berthFee = dropDock.fee;
  const repairFee = Math.round((1.0 - shipPhys.hull) * 260);
  const net = Math.max(100, base + luggageBonus + comfortBonus + parkBonus - fuelFee - berthFee - repairFee);
  cash += net;

  $('receiptRoute').textContent = `${getDock(activeMission.pickup).name} → ${dropDock.name}`;
  $('receiptLines').innerHTML = [
    ['Base Route Fare', `+$${base}`],
    [`Luggage (${activeMission.luggage} bags × $15)`, `+$${luggageBonus}`],
    [`Smooth Comfort Bonus (${Math.round(shipPhys.comfort * 100)}%)`, `+$${comfortBonus}`],
    ['Perfect Side-Parking Bonus', `+$${parkBonus}`],
    ['Fuel Refill Fee', `-$${fuelFee}`],
    ['Marina Berthing Fee', `-$${berthFee}`],
    ...(repairFee > 0 ? [['Hull Repair Deduction', `-$${repairFee}`]] : [])
  ].map(([k, v]) => `<div class="receipt-line"><span>${k}</span><strong>${v}</strong></div>`).join('');
  $('receiptTotal').textContent = `$${net.toLocaleString()}`;
  receiptModal.classList.remove('hidden');

  shipPhys.fuel = 1.0;
  shipPhys.hull = 1.0;
  shipPhys.comfort = 1.0;
}

// --- Wheel Drag (Continuous Polar Unwrap, CW = Right / +1, CCW = Left / -1) ---
function wheelPointerAngle(clientX, clientY) {
  const r = virtualWheel.getBoundingClientRect();
  return (Math.atan2(clientY - (r.top + r.height / 2), clientX - (r.left + r.width / 2)) * 180) / Math.PI;
}

function deltaAngle(d) {
  let r = ((d % 360) + 360) % 360;
  if (r > 180) r -= 360;
  return r;
}

virtualWheel.addEventListener('pointerdown', e => {
  audio.unlock();
  draggingWheel = true;
  prevWheelPtrAngle = wheelPointerAngle(e.clientX, e.clientY);
  virtualWheel.setPointerCapture(e.pointerId);
});
virtualWheel.addEventListener('pointermove', e => {
  if (!draggingWheel) return;
  const a = wheelPointerAngle(e.clientX, e.clientY);
  const d = deltaAngle(a - prevWheelPtrAngle);
  prevWheelPtrAngle = a;
  const halfLock = activeSpec.wheelLockDeg * 0.5;
  // Screen Y points down: dragging top of wheel RIGHT (CW) increases atan2 angle (+d)!
  wheelAngleDeg = Math.max(-halfLock, Math.min(halfLock, wheelAngleDeg + d));
});
virtualWheel.addEventListener('pointerup', () => { draggingWheel = false; });
virtualWheel.addEventListener('pointercancel', () => { draggingWheel = false; });

// --- Orbit Free Look on Canvas ---
canvas.addEventListener('pointerdown', e => {
  audio.unlock();
  draggingOrbit = true;
  prevOrbitX = e.clientX;
  prevOrbitY = e.clientY;
});
window.addEventListener('pointermove', e => {
  if (!draggingOrbit || draggingWheel) return;
  const dx = e.clientX - prevOrbitX;
  const dy = e.clientY - prevOrbitY;
  prevOrbitX = e.clientX;
  prevOrbitY = e.clientY;
  if (camModeIdx === 4) {
    orbitYaw -= dx * 0.008;
    orbitPitch = Math.max(0.08, Math.min(1.25, orbitPitch + dy * 0.006));
  }
});
window.addEventListener('pointerup', () => { draggingOrbit = false; });
canvas.addEventListener('wheel', e => {
  if (camModeIdx === 4) {
    orbitDist = Math.max(10, Math.min(140, orbitDist + e.deltaY * 0.04));
  }
}, { passive: true });

// --- UI & Keyboard Wiring ---
$('selShip').addEventListener('change', e => { audio.unlock(); selectShip(e.target.value); });
$('selSea').addEventListener('change', e => {
  seaStateKey = e.target.value;
  waterMesh.material.uniforms.uSeaMult.value = SEA_STATES[seaStateKey].mult;
  showToast(`Sea State: ${SEA_STATES[seaStateKey].label}`);
});
$('selTime').addEventListener('change', e => applyTimeOfDay(e.target.value));
btnCam.addEventListener('click', () => { audio.unlock(); cycleCamera(); });
btnSteerMode.addEventListener('click', () => {
  steerMode = steerMode === 'wheel' ? 'arrows' : 'wheel';
  wheelContainer.classList.toggle('hidden', steerMode !== 'wheel');
  arrowContainer.classList.toggle('hidden', steerMode !== 'arrows');
  btnSteerMode.textContent = steerMode === 'wheel' ? '☸ Wheel' : '◀▶ Arrows';
});

const bindHold = (id, fn) => {
  const el = $(id);
  el.addEventListener('pointerdown', e => { audio.unlock(); e.preventDefault(); fn(true); });
  const off = () => fn(false);
  el.addEventListener('pointerup', off);
  el.addEventListener('pointerleave', off);
  el.addEventListener('pointercancel', off);
};
bindHold('btnPort', v => arrowL = v);
bindHold('btnStbd', v => arrowR = v);
bindHold('btnBowL', v => bowThrL = v);
bindHold('btnBowR', v => bowThrR = v);
bindHold('btnSternL', v => stnThrL = v);
bindHold('btnSternR', v => stnThrR = v);
bindHold('btnHorn', v => hornHeld = v);

$('btnAnchor').addEventListener('click', () => {
  audio.unlock();
  const deployed = shipPhys.toggleAnchor();
  $('btnAnchor').classList.toggle('active', deployed);
  showToast(deployed ? 'Anchor dropped — holding against current!' : 'Anchor raised.');
});
$('btnLights').addEventListener('click', () => {
  navLightsOn = !navLightsOn;
  shipVisual.navLights.group.visible = navLightsOn;
  shipVisual.navLights.spot.intensity = navLightsOn ? 55 : 0;
  $('btnLights').classList.toggle('active', navLightsOn);
});
$('btnMoorContext').addEventListener('click', triggerMoor);
rngTelegraph.addEventListener('input', e => { audio.unlock(); setTelegraph(Number(e.target.value)); });
$('btnAstern').addEventListener('click', () => setTelegraph(Math.max(-3, telegraphNotch - 1)));
$('btnStop').addEventListener('click', () => setTelegraph(0));
$('btnAhead').addEventListener('click', () => setTelegraph(Math.min(4, telegraphNotch + 1)));
$('btnReceiptOk').addEventListener('click', () => {
  receiptModal.classList.add('hidden');
  missionIdx = (missionIdx + 1) % MISSIONS.length;
  activeMission = MISSIONS[missionIdx];
  missionStage = 'pickup';
  updateMissionHud();
  triggerMoor(); // Cast off automatically to begin next run smoothly!
});

window.addEventListener('keydown', e => {
  audio.unlock();
  const k = e.key.toLowerCase();
  keys.add(k);
  if (k === 'c') cycleCamera();
  if (k === 'p') triggerMoor();
  if (k === 'x') $('btnAnchor').click();
  if (k === 'l') $('btnLights').click();
  if (k === 'w' || k === 'arrowup') setTelegraph(telegraphNotch + 1);
  if (k === 's' || k === 'arrowdown') setTelegraph(telegraphNotch - 1);
  if (k === ' ') setTelegraph(0);
});
window.addEventListener('keyup', e => keys.delete(e.key.toLowerCase()));
window.addEventListener('resize', () => {
  camera.aspect = window.innerWidth / window.innerHeight;
  camera.updateProjectionMatrix();
  renderer.setSize(window.innerWidth, window.innerHeight);
});

// --- Radar Renderer ---
function drawRadar() {
  const ctx = radarCtx;
  const w = 128, cx = 64, cy = 64, scale = 0.16;
  ctx.clearRect(0, 0, w, w);
  ctx.strokeStyle = 'rgba(110, 210, 225, 0.25)';
  ctx.beginPath(); ctx.arc(cx, cy, 40, 0, Math.PI * 2); ctx.stroke();

  // River banks relative to ship
  const rxL = cx + (-56 - shipPhys.x) * scale;
  const rxR = cx + (56 - shipPhys.x) * scale;
  ctx.strokeStyle = 'rgba(120, 175, 195, 0.45)';
  ctx.beginPath(); ctx.moveTo(rxL, cy - (400 - shipPhys.z) * scale); ctx.lineTo(rxL, cy - (0 - shipPhys.z) * scale); ctx.stroke();
  ctx.beginPath(); ctx.moveTo(rxR, cy - (400 - shipPhys.z) * scale); ctx.lineTo(rxR, cy - (0 - shipPhys.z) * scale); ctx.stroke();

  // Target pickup/drop-off dot
  const targetId = missionStage === 'pickup' || missionStage === 'boarding' ? activeMission.pickup : activeMission.dropoff;
  for (const d of world.docks) {
    const px = cx + (d.x - shipPhys.x) * scale;
    const py = cy + (d.z - shipPhys.z) * scale;
    const isTarget = d.id === targetId;
    ctx.fillStyle = isTarget ? (missionStage === 'pickup' ? '#ffb703' : '#38d399') : 'rgba(200,220,235,0.5)';
    ctx.beginPath(); ctx.arc(px, py, isTarget ? 5 : 2.5, 0, Math.PI * 2); ctx.fill();
  }

  // Player ship heading triangle at center
  ctx.save();
  ctx.translate(cx, cy);
  ctx.rotate(-shipPhys.yaw);
  ctx.fillStyle = '#ffffff';
  ctx.beginPath(); ctx.moveTo(0, -6); ctx.lineTo(-4, 5); ctx.lineTo(4, 5); ctx.closePath(); ctx.fill();
  ctx.restore();
}

// --- Smooth 6-Mode Camera Rig ---
const camTargetPos = new THREE.Vector3();
const camTargetLook = new THREE.Vector3();
function updateCamera(dt) {
  const s = activeSpec;
  const fwd = shipPhys.getForward();
  const right = shipPhys.getRight();
  const mode = CAMERA_MODES[camModeIdx];

  const toWorld = (lx, ly, lz) => new THREE.Vector3(
    shipPhys.x + right.x * lx - fwd.x * lz,
    shipPhys.y + ly,
    shipPhys.z + right.z * lx - fwd.z * lz
  );

  if (mode === 'Helm 1P') {
    camTargetPos.copy(toWorld(s.camHelm.x, s.camHelm.y, s.camHelm.z));
    camTargetLook.copy(toWorld(0, s.camHelm.y - 0.55, s.camHelm.lookZ));
  } else if (mode === 'Bow') {
    camTargetPos.copy(toWorld(s.camBow.x, s.camBow.y, s.camBow.z));
    camTargetLook.copy(toWorld(0, 1.0, s.camBow.lookZ));
  } else if (mode === 'Chase') {
    camTargetPos.set(
      shipPhys.x - fwd.x * s.camChase.dist,
      shipPhys.y + s.camChase.height,
      shipPhys.z - fwd.z * s.camChase.dist
    );
    camTargetLook.set(shipPhys.x + fwd.x * 12, shipPhys.y + 2.2, shipPhys.z + fwd.z * 12);
  } else if (mode === 'Top-Down') {
    camTargetPos.set(shipPhys.x, shipPhys.y + s.camTop.height, shipPhys.z + 4);
    camTargetLook.set(shipPhys.x, shipPhys.y, shipPhys.z - 2);
  } else if (mode === 'Orbit 360°') {
    camTargetPos.set(
      shipPhys.x + Math.sin(orbitYaw) * Math.cos(orbitPitch) * orbitDist,
      shipPhys.y + Math.sin(orbitPitch) * orbitDist + 3,
      shipPhys.z + Math.cos(orbitYaw) * Math.cos(orbitPitch) * orbitDist
    );
    camTargetLook.set(shipPhys.x, shipPhys.y + 2.4, shipPhys.z);
  } else {
    // Broadside Cinematic
    camTargetPos.copy(toWorld(s.camBroad.x, s.camBroad.y, 0));
    camTargetLook.set(shipPhys.x, shipPhys.y + 2.6, shipPhys.z);
  }

  const blend = mode === 'Helm 1P' ? Math.min(1, dt * 16) : Math.min(1, dt * 5.2);
  camera.position.lerp(camTargetPos, blend);
  camera.lookAt(camTargetLook);
}

// --- Main Loop ---
let lastTime = performance.now();
let simTime = 0;
selectShip('skiff');
updateMissionHud();
showToast('Welcome aboard! Drag the wheel or press A/D & W/S. Press C for Helm 1P view.');

function loop(now) {
  requestAnimationFrame(loop);
  const dt = Math.min(0.05, (now - lastTime) / 1000);
  lastTime = now;
  simTime += dt;

  // Update water shader clock
  const sea = SEA_STATES[seaStateKey];
  waterMesh.material.uniforms.uTime.value = simTime;

  // Gather steering input (Wheel OR Arrows + A/D keyboard)
  const halfLock = activeSpec.wheelLockDeg * 0.5;
  let steer = 0;
  if (keys.has('a') || keys.has('arrowleft') || arrowL) {
    steer = -1;
    wheelAngleDeg += (-halfLock * 0.85 - wheelAngleDeg) * Math.min(1, dt * 6);
  } else if (keys.has('d') || keys.has('arrowright') || arrowR) {
    steer = 1;
    wheelAngleDeg += (halfLock * 0.85 - wheelAngleDeg) * Math.min(1, dt * 6);
  } else {
    if (!draggingWheel) {
      // Auto-center wheel smoothly like hydraulic marine helm
      wheelAngleDeg *= Math.exp(-2.8 * dt);
      if (Math.abs(wheelAngleDeg) < 0.5) wheelAngleDeg = 0;
    }
    steer = wheelAngleDeg / halfLock;
  }

  // Update virtual wheel graphic (CSS rotate +deg = CW = Right/Starboard!)
  const kickDeg = shipPhys.waveKick * Math.sin(simTime * 36) * 4.5;
  virtualWheel.style.transform = `rotate(${wheelAngleDeg + kickDeg}deg)`;
  valWheelDeg.textContent = `${Math.round(wheelAngleDeg)}°`;

  const throttleObj = TELEGRAPH_NOTCHES.find(n => n.id === telegraphNotch);
  const input = {
    steer,
    throttle: throttleObj ? throttleObj.throttle : 0,
    brake: keys.has(' ') ? 1 : 0,
    bowThruster: (keys.has('q') || bowThrL ? -1 : 0) + (keys.has('e') || bowThrR ? 1 : 0),
    sternThruster: (keys.has('z') || stnThrL ? -1 : 0) + (keys.has('c') && false || stnThrR ? 1 : 0),
    sailTrim: Number(rngSail.value) / 100,
    auxAssist: chkAux.checked
  };
  if (keys.has('g')) input.sternThruster = 1; // spare right stern key alongside Z/button

  // Step vessel physics
  const windVec = { x: sea.wind * 0.65, z: -sea.wind * 0.76 };
  shipPhys.step(dt, input, simTime, sea.mult, windVec, world.colliders);

  // Sync ship 3D transform + animated 3D steering wheel + billowing black sails
  shipVisual.root.position.set(shipPhys.x, shipPhys.y, shipPhys.z);
  shipVisual.root.rotation.order = 'YXZ';
  shipVisual.root.rotation.y = shipPhys.yaw;
  shipVisual.root.rotation.x = shipPhys.pitch;
  shipVisual.root.rotation.z = -shipPhys.roll;
  if (shipVisual.helmWheel) {
    // Three.js Z rotation looking toward -Z bow: negative Z = CW = Right/Starboard!
    shipVisual.helmWheel.rotation.z = -(wheelAngleDeg * Math.PI) / 180;
  }
  if (shipVisual.sails.length > 0) {
    animateSails(shipVisual.sails, simTime, input.sailTrim, shipPhys.sailEff);
    valSailEff.textContent = `${Math.round(shipPhys.sailEff * 100)}%`;
  }

  // Wake trails & spray
  wake.update(dt, shipPhys, simTime, sea.mult);

  // Check valid side-parking berth proximity
  let insideDock = null;
  const activeTargetId = (missionStage === 'pickup' || missionStage === 'boarding') ? activeMission.pickup : activeMission.dropoff;
  for (const m of world.dockMarkers) {
    const d = m.dock;
    const isTarget = d.id === activeTargetId;
    const color = isTarget ? (missionStage === 'pickup' ? 0xffb703 : 0x38d399) : 0x5aa4c8;
    m.mat.color.setHex(color);
    m.mat.opacity = isTarget ? 0.24 + Math.sin(simTime * 4) * 0.08 : 0.12;
    for (const bm of m.beaconMats) bm.emissive.setHex(color);

    if (Math.abs(shipPhys.x - d.x) <= d.w * 0.65 && Math.abs(shipPhys.z - d.z) <= d.l * 0.58) {
      insideDock = d;
    }
  }
  shipPhys.insideDock = insideDock;

  // Contextual mooring prompt
  if (insideDock && !shipPhys.isMoored) {
    dockPrompt.classList.remove('hidden');
    dockPromptName.textContent = insideDock.name;
    const kn = shipPhys.getSpeedKnots();
    dockPromptHint.textContent = kn <= SAFE_DOCK_KNOTS
      ? 'Safe speed! Ready to lower gangplank.'
      : `Slow down below ${SAFE_DOCK_KNOTS.toFixed(1)} kn (now ${kn.toFixed(1)} kn)`;
  } else {
    dockPrompt.classList.add('hidden');
  }

  // Boarding / disembarking animation timer
  if (missionStage === 'boarding' || missionStage === 'disembark') {
    boardingTimer += dt;
    const pct = Math.min(1, boardingTimer / 2.2);
    boardingFill.style.width = `${pct * 100}%`;
    if (pct >= 1) {
      boardingBar.classList.add('hidden');
      if (missionStage === 'boarding') {
        missionStage = 'voyage';
        updateMissionHud();
        triggerMoor(); // Cast off automatically to head out on the voyage!
        showToast(`All aboard! Deliver to ${getDock(activeMission.dropoff).name}.`, 3.4);
      } else {
        missionStage = 'pickup';
        finishVoyage();
      }
    }
  }

  // Animate lighthouse beacon, buoys & seagulls
  world.beaconPivot.rotation.y += dt * 0.9;
  for (const b of world.buoys) {
    b.mesh.position.y = sampleWaterSurface(b.baseX, b.baseZ, simTime, sea.mult).height + 0.15;
    b.bulb.material.emissiveIntensity = Math.sin(simTime * 3.8 + b.phase) > 0.25 ? 2.4 : 0.15;
  }
  for (const g of world.gulls) {
    g.angle += dt * g.speed;
    g.group.position.set(g.cx + Math.cos(g.angle) * g.r, g.y + Math.sin(simTime * 2 + g.angle) * 1.2, g.cz + Math.sin(g.angle) * g.r);
    g.group.rotation.y = -g.angle;
    const flap = Math.sin(simTime * 6.5 + g.angle * 3) * 0.35;
    g.lw.rotation.z = flap;
    g.rw.rotation.z = -flap;
  }

  // Sound & HUD telemetry
  audio.update(Math.abs(shipPhys.spoolThrottle), shipPhys.getSpeedKnots(), hornHeld || keys.has('h'), activeSpec.id === 'cruise', activeSpec.isSail);
  valSpeed.textContent = shipPhys.getSpeedKnots().toFixed(1);
  valHeading.textContent = `${String(Math.round(shipPhys.getHeadingDeg())).padStart(3, '0')}°`;
  valDepth.textContent = `${shipPhys.waterDepth.toFixed(1)}m`;
  valRudder.textContent = `${Math.round(shipPhys.rudderDeg)}°`;
  valDomain.textContent = shipPhys.domain;
  valCash.textContent = `$${cash.toLocaleString()}`;
  valFuel.textContent = `${Math.round(shipPhys.fuel * 100)}%`;
  valComfort.textContent = `${Math.round(shipPhys.comfort * 100)}%`;

  if (toastTimer > 0) {
    toastTimer -= dt;
    if (toastTimer <= 0) toastEl.classList.add('hidden');
  }

  drawRadar();
  updateCamera(dt);
  renderer.render(scene, camera);
}

requestAnimationFrame(loop);
