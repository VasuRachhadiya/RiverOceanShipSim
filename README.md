# River & Ocean Ship Taxi Simulation (Unity 6 URP)

Mobile-first (Android/iOS, plus Editor keyboard/gamepad) maritime taxi simulation built with **Unity 6 (`6000.0 LTS`)** and **URP 17**.

## Quick Start (Opening in Unity)
1. Install **Unity 6000.0 LTS** via Unity Hub with Android / iOS Build Support.
2. Open `c:\Projects\RiverOceanShipSim` in Unity Hub — Unity will resolve `Packages/manifest.json` and generate `.meta` files automatically.
3. Run menu item **`ShipSim → Phase 1 → Run Full Project Setup Wizard`**. This:
   - Configures tags, layers (`Water`, `Vessel`, `Dock`, `DockZone`, `Bridge`, `Character`, `Interactable`, `Minimap`), and collision matrix.
   - Enforces anti-flicker & anti-blur quality defaults (Anisotropic ForceEnable, LOD Cross-Fade, mobile ASTC defaults, vSync off / target FPS).
   - Creates starter ScriptableObject assets under `Assets/_Project/Data/`:
     - 4 `GraphicsTierProfileSO` tiers (`Low`, `Medium`, `High`, `Ultra`)
     - 2 `WaterEnvironmentProfileSO` profiles (Ocean Gerstner + River Spline)
     - 8 `ShipSpecSO` fleet vessels (including `Obsidian Corsair` triple-masted dark galleon)
     - `GameEconomyConfigSO` pricing/bonus config + starter `UpgradeDefinitionSO` items
4. Run menu item **`ShipSim → QA → Run Anti-Flicker & Anti-Blur Scene Auditor`** on any scene before shipping to verify camera near/far clip ratios, disabled TAA/MotionBlur/DoF, shadow biases, and coplanar geometry risks.

## Modular Architecture (`Assets/_Project/`)
Strictly layered via `.asmdef` assembly definitions:
- `Core/` — State machine, async scene loader, quality tier manager, encrypted atomic JSON save system, event bus, object pool, service registry.
- `Water/` — `WaterEnvironmentProfileSO`, `IWaterSurfaceProvider`, Gerstner wave & river spline contracts (Phase 2 implementation).
- `Vessels/` — `ShipSpecSO`, propulsion/helm/thruster/sail contracts (Phase 2–3).
- `Controls/` — Touch steering wheel, tilt calibration, arrows, telegraph lever, `SafeAreaFitter`.
- `Cameras/` — Cinemachine 3 rig & 6 camera modes (Phase 3).
- `World/` — `DockDefinitionSO`, biomes, lighthouses, floating origin (Phase 4).
- `Characters/` — Passenger AI, gangplank boarding, LOD crowds (Phase 4).
- `Economy/` — `MissionTemplateSO`, `UpgradeDefinitionSO`, `GameEconomyConfigSO`, dispatcher & shop (Phase 4).
- `Audio/` — 3D spatial engine/wake/creak/foghorn audio (Phase 5).
- `UI/` — Native-DPI overlay HUD, receipt, job board, settings.
- `Editor/` — One-click setup wizard, graphics enforcer, anti-flicker/anti-blur scene auditor.

## Anti-Flicker & Anti-Blur Guarantees
- **TAA, Motion Blur, Depth of Field**: Disabled across all tiers.
- **Anti-Aliasing**: Hardware **MSAA 2× / 4×** on Medium/High/Ultra; sharp FXAA fallback on Low.
- **Camera Depth Precision**: Exterior `0.5 m / 2500 m` (5000:1), Helm 1P `0.25 m / 1200 m` (4800:1) + Floating Origin recentering.
- **Anisotropic Filtering**: Force enabled (`4×`–`16×`) so decks, signage, and water normals stay crisp.
- **Native-Res UI**: `Screen Space - Overlay` canvas immune to dynamic `renderScale < 1.0`.
