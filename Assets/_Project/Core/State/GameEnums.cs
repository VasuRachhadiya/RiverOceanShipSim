using System;

namespace ShipSim.Core
{
    /// <summary>
    /// High-level lifecycle states for the Ship Taxi Simulation.
    /// </summary>
    public enum GameState
    {
        Boot = 0,
        MainMenu = 1,
        Loading = 2,
        Playing = 3,
        Mooring = 4,
        MissionReceipt = 5,
        Shop = 6,
        Paused = 7
    }

    /// <summary>
    /// Switchable marine steering modes exposed in Settings and HUD.
    /// </summary>
    public enum SteeringInputMode
    {
        SteeringWheel = 0,
        TiltGyro = 1,
        ArrowButtons = 2
    }

    /// <summary>
    /// Throttle control presentation style.
    /// </summary>
    public enum ThrottleInputStyle
    {
        TelegraphLever = 0,
        TouchPedals = 1
    }

    /// <summary>
    /// Scalable visual quality tiers aligned with mobile & desktop headroom.
    /// </summary>
    public enum GraphicsQualityTier
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3
    }

    /// <summary>
    /// Sea state presets affecting wave amplitude, spray, and ship roll damping.
    /// </summary>
    public enum SeaStatePreset
    {
        Calm = 0,
        Breezy = 1,
        ChoppySwell = 2,
        Stormy = 3
    }

    /// <summary>
    /// Active water domain for rendering and hydrodynamic rules.
    /// </summary>
    public enum WaterDomain
    {
        River = 0,
        Ocean = 1,
        EstuaryTransition = 2
    }

    /// <summary>
    /// Helper constants shared across modules for strict anti-flicker & physics hygiene.
    /// </summary>
    public static class ProjectConstants
    {
        public const int CurrentSaveVersion = 1;
        public const float MetersPerSecondToKnots = 1.943844f;
        public const float KnotsToMetersPerSecond = 0.514444f;
        public const float SafeDockingSpeedKnots = 2.0f;

        // Strict Anti-Flicker depth-buffer ratio limits (Near/Far <= 5000 on 24-bit depth buffers)
        public const float ExteriorCameraNearClip = 0.50f;
        public const float ExteriorCameraFarClip = 2500.0f;
        public const float HelmCameraNearClip = 0.25f;
        public const float HelmCameraFarClip = 1200.0f;
        public const float MaxSafeDepthClipRatio = 5500.0f;

        // Minimum vertical/normal offset for coplanar markings, parking lines, and decals
        public const float MinDecalSurfaceOffsetMeters = 0.015f;

        // Floating origin shift threshold to keep world coordinates precise far from (0,0,0)
        public const float FloatingOriginThresholdMeters = 2000.0f;

        // Minimum mobile touch hitbox size in density-independent pixels
        public const float MinTouchTargetDp = 56.0f;

        // Physics layer names configured by ProjectSetupWizard
        public const string LayerWater = "Water";
        public const string LayerVessel = "Vessel";
        public const string LayerDock = "Dock";
        public const string LayerDockZone = "DockZone";
        public const string LayerBridge = "Bridge";
        public const string LayerCharacter = "Character";
        public const string LayerInteractable = "Interactable";
        public const string LayerMinimap = "Minimap";
    }
}
