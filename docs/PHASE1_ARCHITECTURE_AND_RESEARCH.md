# Phase 1 — Research Benchmarks, Graphics Spec & System Architecture

> **Project**: River & Ocean Ship Taxi Simulation (Mobile-First: Android / iOS + Editor Keyboard/Gamepad)  
> **Target Engine**: Unity 6 (`6000.0 LTS`) · Universal Render Pipeline (URP 17) · Cinemachine 3 · New Input System · AI Navigation  
> **Local Environment Note**: Unity Editor is not installed on this workstation; `.NET SDK 11` is available, so all C# scripts will be cleanly verified via a scratch Unity-API-stub Roslyn compile check (`dotnet build`) while Unity Editor auto-setup scripts (`Assets/_Project/Editor/`) generate URP assets, quality tiers, layers, and starter ScriptableObjects immediately upon opening in Unity.

---

## 1. Play Store Simulation Benchmark Research

### 1.1 Driving, Bus & Taxi Simulators
Benchmarked: *Bus Simulator: Ultimate*, *Car Parking Multiplayer*, *Taxi Sim 2022*, *Truckers of Europe 3*.

| Pillar | Proven Play Store Best Practice | Applied to River & Ocean Ship Taxi |
| :--- | :--- | :--- |
| **Steering Ergonomics** | Never force one control scheme. Top titles ship **Wheel + Left/Right Arrows + Tilt/Gyro**, with adjustable sensitivity, dead-zone, and auto-return options. | Live-switchable **Steering Wheel** (default, 720° rotation, port/starboard accurate), **Tilt/Gyro** (calibrated + one-tap recenter), and **Arrow Paddles** (progressive hold curve). |
| **Thumb-Zone Layout** | Steering anchored to bottom-left thumb arc; throttle/brake/reverse on bottom-right thumb arc; telemetry tucked into top corners to preserve center forward sightline. | Left thumb: Wheel / Arrows / Bow Thruster toggle. Right thumb: Telegraph Throttle Lever (`Full Ahead → Stop → Full Astern`) + optional pedals. Top corners: Speed (kn), Heading, Depth, Fuel, Fare/Comfort pill. |
| **Contextual Controls** | Show door-open, boarding, and parking-sensor prompts **only when relevant** (stationary or inside a dock zone) so the screen stays uncluttered. | `MOOR / PARK (P)` + `LOWER GANGPLANK` + Dock Alignment Radar automatically surface inside a berth zone under 2.5 knots; `SAIL TRIM` slider appears only on sail vessels (Galleon, Clipper). |
| **Touch Target Sizing** | Minimum **48×48 dp** visual size with padded invisible hitboxes to prevent mis-taps during tight maneuvers. | Every touch button enforces `>= 56 dp` padded raycast target (`TouchHitboxPadding`) + safe-area inset fitter for notches/Dynamic Island. |
| **Economy Pacing** | *Truckers of Europe 3* earns stronger player goodwill than aggressive paywall grinders: fair payouts that reward **smooth, damage-free handling** while making fuel & repairs meaningful profit factors. | Transparent fare receipt (`Base + Luggage + Comfort Bonus + Parking Alignment Bonus + On-Time Bonus − Hull Repairs − Fuel − Berthing Fee`). Fair grind curve with zero forced wait timers; optional ad/reward hooks isolated cleanly behind an interface. |

### 1.2 Flight Simulators
Benchmarked: *Infinite Flight*, *Aerofly FS Global*, *RFS – Real Flight Simulator*.

| Pillar | Proven Play Store Best Practice | Applied to River & Ocean Ship Taxi |
| :--- | :--- | :--- |
| **Camera Smoothness & Clarity** | Inertial interpolation between cockpit/exterior/tower cameras; zero abrupt jump cuts; swipe-to-look-around free look. | Cinemachine 3 rig managing 6 modes (**Helm 1P**, **Bow**, **Chase**, **Top-Down Docking**, **Free Orbit 360°**, **Broadside**) with smooth eased blends (`0.35–0.65 s`) and drag-orbit override. |
| **Panel Hierarchy** | Utility controls tucked into compact slide-out drawers (RFS pattern) while preserving razor-sharp instrument readability (Aerofly pattern). | Auxiliary drawer houses Horn, Nav Lights, Deck Spotlights, Anchor, Autopilot/Assist toggle (for sail vessels), and Chart Radar expand—keeping the helm view clean and authentic. |
| **Session Flexibility** | Support both **2–5 minute quick hops** and longer scenic/multi-stop excursions to match mobile battery and commute sessions. | Short river hops (`0.5–1.5 km`, ~2–4 min), Ocean beach shuttles (~4–7 min), Lighthouse & Cruise charters (~6–12 min), all cleanly resumable via atomic JSON save checkpoints. |

### 1.3 Maritime & Ship Handling Simulators
Benchmarked: *Ship Handling*, *Ship Simulator Extremes*, *European Ship Simulator*, mobile port-docking sims.

| Pillar | Proven Play Store Best Practice | Applied to River & Ocean Ship Taxi |
| :--- | :--- | :--- |
| **Engine Telegraph** | Replace arcade gas pedals with notched **Engine Order Telegraph** (`Full / Half / Slow / Dead Slow / Stop / Astern`) while allowing continuous slider or pedal option. | Primary vertical Telegraph Lever with tactile detent notches (plus optional touch Gas/Brake pedals in Settings) driving delayed diesel/steam RPM inertia. |
| **Close-Quarter Control** | Dedicated **Port/Starboard Bow Thruster** buttons (plus Stern Thruster on mega cruise ships) to counter crosswind and current during side-parking. | Side-thruster paddles unlock automatically on ferries, yachts, and cruise ships (optional on Galleon magic/steam assist toggle), firing lateral water-jet foam VFX. |
| **Environmental Authenticity** | Current drift, prop walk, rudder delay, and stern-pivot turning—plus overhead/radar views to judge narrow berth angles. | Multi-point buoyancy + river spline current field + stern-offset rudder torque + dedicated Top-Down Docking Camera with world-space slip alignment guides and distance arrows. |

---

## 2. Technical Stack, Performance & Anti-Flicker / Anti-Blur Spec

### 2.1 Engine & Package Baseline (`Unity 6000.0 LTS`)
- **Render Pipeline**: `com.unity.render-pipelines.universal` (URP 17) — single Forward/Forward+ mobile renderer architecture with a clean `IGraphicsTierApplier` abstraction so future Desktop/PC High-End assets (planar reflections, higher-res compute FFT waves) swap in with zero gameplay edits.
- **Core Packages**: `com.unity.cinemachine` (3.x), `com.unity.inputsystem`, `com.unity.ai.navigation`, `com.unity.ugui` (includes TextMeshPro in Unity 6), `com.unity.mathematics`.
- **Target Frame Rates**:
  - Mid/High-end phones: **60 FPS locked** (`Application.targetFrameRate = 60`, `vSyncCount = 0`).
  - Budget phones: **30+ FPS stable** (`Application.targetFrameRate = 30`, adaptive thermal headroom).
- **Texture & Mesh Standards**: ASTC compression (`4×4` UI/signage/helm gauges, `6×6` hero ship hulls/characters/normals, `8×8` environment tiling), GPU instancing enabled on buoys/props/beach crowds, static batching for riverfronts, object pooling for wake ribbons/splash particles/luggage/NPCs, and 3-tier LODs (`LOD0/LOD1/LOD2 + Cull`) on ships, buildings, and human characters.

### 2.2 Graphics Quality Tiers (`GraphicsTierProfileSO`)

| Setting | Low (Budget 30 FPS) | Medium (Default 60 FPS) | High (Flagship 60 FPS) | Ultra (High-End / PC 60+) |
| :--- | :--- | :--- | :--- | :--- |
| **Render Scale** | `0.85` (UI stays native `1.0`) | `0.95` | `1.0` | `1.0` |
| **Anti-Aliasing** | FXAA (sharp edges, no TAA) | **MSAA 2×** | **MSAA 4×** | **MSAA 4×** + SMAA opt |
| **HDR** | Off (bandwidth saver) | Off (LDR crisp tones) | On (subtle lantern glow) | On |
| **Shadows** | Hard, `512`, 1 cascade, `28 m` | Soft-Low, `1024`, 1 cascade, `45 m` | Soft, `2048`, 2 cascades, `85 m` | Soft, `2048`, 2 cascades, `140 m` |
| **Anisotropic Filtering** | ForceEnable `4×` | ForceEnable `8×` | ForceEnable `8×` | ForceEnable `16×` |
| **Water Quality** | 3 Gerstner waves, vertex foam, **no DepthTex** | 4 Gerstner waves, vertex + shore mask, **no DepthTex** | 6 Gerstner waves, DepthTex shore gradient/foam, Fresnel refl | 8 Gerstner waves, DepthTex + planar/probe refl |
| **Wake Ribbon / Pool** | 40 segments / 24 splash | 80 segments / 64 splash | 140 segments / 128 splash | 220 segments / 256 splash |
| **Crowd & LOD Bias** | Max 20 visible, `LOD Bias 0.7` | Max 45 visible, `LOD Bias 1.0` | Max 85 visible, `LOD Bias 1.35` | Max 140 visible, `LOD Bias 1.8` |
| **Motion Blur / DoF / TAA** | **OFF** | **OFF** | **OFF** | **OFF** |
| **Bloom** | Off | Off | Subtle (`threshold 1.25`, `intensity 0.12`) | Subtle (`threshold 1.15`, `intensity 0.18`) |

> [!IMPORTANT]
> **Why Depth/Opaque Texture stays OFF on Low & Medium**: Enabling `CameraDepthTexture` / `CameraOpaqueTexture` on tile-based mobile GPUs (Adreno/Mali) forces an extra resolve pass and tanks fill-rate. Our shoreline foam & depth absorption shader reads baked vertex-color coastal depth on Low/Medium and upgrades seamlessly to real screen-depth intersection on High/Ultra.

### 2.3 Strict Anti-Flicker / Zero-Z-Fighting Rules
Enforced both at runtime by `QualityManager` and in-editor by `AntiFlickerSceneAuditor`:
1. **Depth Buffer Ratio Guard**: Never pair `nearClipPlane = 0.01` with `farClipPlane = 50000`.
   - Exterior cameras: `near = 0.5 m`, `far = 2500 m` (ratio `5000:1`, ultra-stable on 24-bit depth buffers).
   - Helm / First-Person view: `near = 0.25 m`, `far = 1200 m` (ratio `4800:1`, keeps carved steering wheel and distant lighthouses razor-sharp with zero clipping or Z-fighting).
   - World recentering (`FloatingOrigin`) shifts world roots cleanly if vessels travel past `±2000 m` from origin.
2. **Coplanar Offset Rule**: Painted dock parking lines, berth numbers, pier markings, and shoreline foam decals must sit **≥ `0.015 m` above supporting geometry** along surface normals AND use shader `Offset -1, -1` (`RenderQueue = Geometry+10` / `Transparent-100`).
3. **Shadow Shimmer & Acne Elimination**:
   - Calibrated `shadowDepthBias` (`1.0–1.5`) and `shadowNormalBias` (`1.2–1.8`) per tier.
   - Directional light frustum texel snapping and limited cascade counts (`1–2` cascades with stable split ratios `0.22`).
   - Disable shadows on tiny flickering props (ropes, distant gulls, buoys < 1 m).
4. **LOD Popping / Flashing Prevention**: Enable `LODFadeMode.CrossFade` with `lodCrossFadeDuration` hysteresis (`animatedCrossFading`) so meshes never flicker between LOD0/LOD1 at threshold boundaries.
5. **Reflection & Transparent Sorting Stability**: Explicit `sortingOrder` hierarchy on water (`2900`), foam ribbons (`2910`), bow spray (`2950`), glass bridge windows (`3000`), and world-space berth guides (`3010`).

### 2.4 Strict Anti-Blur / Anti-Ghosting Rules
1. **TAA Disabled Everywhere**: Temporal Anti-Aliasing creates unacceptable ghost smears behind dark galleon masts, moving rigging, and foaming stern wakes on mobile. We use **MSAA 2×/4×** (tile-friendly hardware AA on Adreno/Mali/Apple Silicon) with **SMAA/FXAA** fallback strictly on Low tier.
2. **Post-Process Blurs Disabled**: Motion Blur (`active = false`), Depth of Field (`active = false`), Vignette (`≤ 0.15` subtle edge only or off), Chromatic Aberration (`false`).
3. **Anisotropic Texture Clarity**: `QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable`; deck planks, water normals, dock signs, compass roses, and helm dials use `anisoLevel = 8` so oblique angles stay crisp instead of muddying into gray bands.
4. **Native-Resolution UI**: All HUD/gauge canvases run in `Screen Space - Overlay` at native display DPI (unaffected by `renderScale < 1.0` on budget phones!) using crisp TMP SDF fonts.

---

## 3. Modular Project & Assembly Architecture

Strict unidirectional dependency graph enforced via Unity `.asmdef` files—no giant monolithic managers, zero circular references, all tunable specs driven by `ScriptableObject` assets.

```mermaid
flowchart TD
    Core["ShipSim.Core<br/>(State, Save, Quality, Events, Pool, DI)"]
    Water["ShipSim.Water<br/>(Gerstner Waves, River Spline, Buoyancy, Wake)"]
    Vessels["ShipSim.Vessels<br/>(ShipSpecSO, Propulsion, Helm, Thrusters, Sails)"]
    Controls["ShipSim.Controls<br/>(Touch Wheel, Tilt, Arrows, Telegraph, SafeArea)"]
    Cameras["ShipSim.Cameras<br/>(Cinemachine 3 Rig, 6 Modes, Anti-Clip)"]
    World["ShipSim.World<br/>(Docks, Biomes, Lighthouses, TimeOfDay, Origin)"]
    Characters["ShipSim.Characters<br/>(Passenger AI, Gangplank Boarding, LOD Crowds)"]
    Economy["ShipSim.Economy<br/>(Jobs, Fare Calc, Dock Validator, Fleet Shop)"]
    Audio["ShipSim.Audio<br/>(3D Engine, Wake, Creak, Foghorn, Ambience)"]
    UI["ShipSim.UI<br/>(HUD, Receipt, Job Board, Settings, Gauges)"]
    Editor["ShipSim.Editor<br/>(Setup Wizard, Graphics Enforcer, Anti-Flicker Auditor)"]

    Water --> Core
    Audio --> Core
    World --> Core
    World --> Water
    Vessels --> Core
    Vessels --> Water
    Controls --> Core
    Controls --> Vessels
    Cameras --> Core
    Cameras --> Vessels
    Characters --> Core
    Characters --> World
    Economy --> Core
    Economy --> Vessels
    Economy --> World
    Economy --> Characters
    UI --> Core
    UI --> Vessels
    UI --> Controls
    UI --> Cameras
    UI --> Economy
    Editor --> Core
    Editor --> Water
    Editor --> Vessels
    Editor --> World
    Editor --> Economy
```

### Folder Hierarchy (`Assets/_Project/`)
```text
Assets/_Project/
├── Audio/          # 3D spatial sound controllers, audio clips, mixer profiles
├── Cameras/        # CameraRigManager, 6 camera presets, orbit/look handlers
├── Characters/     # PassengerAgent, GangplankPath, CrowdPoolManager, LOD presets
├── Controls/       # Steering wheel, tilt calibration, arrows, telegraph, SafeAreaFitter
├── Core/           # GameStateMachine, SceneLoader, QualityManager, SaveSystem, EventBus, Pool, ServiceRegistry
├── Data/           # Generated ScriptableObject instances (Ships, Tiers, Docks, Missions, Economy)
│   ├── Docks/
│   ├── Economy/
│   ├── Graphics/
│   ├── Missions/
│   ├── Ships/
│   └── Water/
├── Economy/        # MissionDispatcher, FareCalculator, DockValidator, FleetShop, UpgradeService
├── Editor/         # One-click ProjectSetupWizard, GraphicsSettingsEnforcer, AntiFlickerSceneAuditor
├── Materials/      # URP PBR materials & mobile water/foam shaders
├── Prefabs/        # Ships, docks, buoys, lighthouses, passengers, HUD prefabs
├── Scenes/         # Boot.unity, MainMenu.unity, RiverAndOcean.unity
├── UI/             # HUD presenters, job board, receipt modal, settings panel
├── Vessels/        # ShipSpecSO, ShipController, BuoyancyHull, SailWindController, BowThruster
├── Water/          # WaterEnvironmentProfileSO, OceanWaveSolver, RiverFlowField, SternWakeRenderer
└── World/          # BiomeManager, DockSlip, LighthouseBeacon, TimeOfDayController, FloatingOrigin
```

---

## 4. Fleet & Economy Data Schema Summary

### 4.1 Fleet Baseline (`ShipSpecSO`)
*(Note: Trademark-safe original name **"Obsidian Corsair"** for the dark weathered triple-masted pirate galleon—capturing weathered dark oak, billowing black sails, brass stern lantern gallery, rigging, cannons, and tactile carved multi-spoke wooden wheel.)*

| ID | Vessel Name | Class | Price | Pax | Cargo | Thrusters | Sail Rig |
| :--- | :--- | :--- | :---: | :---: | :---: | :---: | :---: |
| `ship_river_skiff` | Harbor Skiff Taxi | Small | \$2,500 | 6 | 6 | None | No |
| `ship_coastal_launch` | Coastal Wave Launch | Small-Med | \$12,000 | 8 | 8 | None | No |
| `ship_river_ferry` | Metro River Ferry | Medium | \$45,000 | 40 | 45 | Bow | No |
| `ship_catamaran` | Azure Reef Catamaran | Med-High | \$95,000 | 60 | 50 | Bow | No |
| `ship_clipper_brig` | Tradewind Clipper | Heritage Sail | \$165,000 | 24 | 20 | Optional Assist | Yes |
| `ship_luxury_yacht` | Sovereign 42 Yacht | Large | \$220,000 | 20 | 30 | Bow | No |
| `ship_obsidian_corsair` | **Obsidian Corsair** (Dark Galleon) | Heritage Sail | \$350,000 | 35 | 40 | Optional Steam Assist | Yes (3-Mast) |
| `ship_mega_cruise` | Meridian Mega Cruise | XL Heavy | \$750,000 | 260 | 300 | Dual Bow + Stern | No |

### 4.2 Economy Tuning Baseline (`GameEconomyConfigSO`)
- Short River Hop (0.5–1.5 km): **\$150–\$450** base + **\$15** per luggage item
- Scenic River Tour / Multi-Stop: **\$500–\$1,200**
- Ocean Beach Shuttle: **\$650–\$2,200**
- Lighthouse & Island Charter: **\$1,500–\$4,500**
- Heritage Galleon Voyage: **\$4,000–\$14,000**
- VIP Yacht / Mega Cruise Excursion: **\$5,000–\$25,000+**
- Modifiers: Comfort Bonus (`+10%` to `+30%`), Perfect Side-Parking (`+15%`), On-Time (`+10%` to `+25%`), Collision Repair Fee, Fuel Refill Cost, High-Tier Marina Berthing Fee.

---

## 5. Phased Execution Plan

- **Phase 1 (Current)**: Benchmark synthesis, URP anti-flicker/anti-blur graphics profile, Unity 6 project scaffolding, `Core/` runtime systems, all module `ScriptableObject` schemas, Editor auto-setup & Anti-Flicker Auditor tools, and C# compilation check.
- **Phase 2**: Dual water solver (Gerstner ocean waves + spline river current field), multi-point hull buoyancy, dynamic stern wake/propeller boil/Kelvin V-wake, and full directional-accurate steering (`Wheel`, `Tilt`, `Arrows`, `Telegraph`, `N/R/P`, `Anchor`, `Bow Thruster`).
- **Phase 3**: Starter ship specs & controllers (`Harbor Skiff`, `River Ferry`, `Mega Cruise`, `Obsidian Corsair` galleon with carved wooden wheel + wind/sail trim + haptics kickback) and Cinemachine 3 6-camera rig with smooth interpolation.
- **Phase 4**: Ocean beaches, lighthouses with volumetric rotating beacons, riverfront side-parking slips, realistic PBR human crowd/passenger boarding AI with luggage, and full taxi dispatch/pricing/upgrade loop.
- **Phase 5**: 3D spatial audio, day/night/weather polish, mobile safe-area/ergonomics audit, memory/LOD optimization, and full QA verification checklist.
