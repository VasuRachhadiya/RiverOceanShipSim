using UnityEngine;

namespace ShipSim.Vessels
{
    /// <summary>
    /// Unified vessel control command frame produced by touch HUD, tilt/gyro, arrow paddles,
    /// or keyboard/gamepad test adapters.
    /// </summary>
    public struct ShipInputFrame
    {
        /// <summary>-1 = Full Left (Port), 0 = Centered, +1 = Full Right (Starboard).</summary>
        public float Steering;
        /// <summary>-1 = Full Astern, 0 = Neutral, +1 = Full Ahead.</summary>
        public float Throttle;
        /// <summary>Active engine telegraph order notch (-3..+4).</summary>
        public TelegraphNotch Telegraph;
        /// <summary>0..1 brake/reverse-damping engagement.</summary>
        public float Brake;
        /// <summary>-1 = Port lateral push, +1 = Starboard lateral push.</summary>
        public float BowThruster;
        /// <summary>-1 = Port lateral push, +1 = Starboard lateral push.</summary>
        public float SternThruster;
        /// <summary>0 = Furled sails, 1 = Full billowing sails (heritage sail ships).</summary>
        public float SailTrim;
        /// <summary>Optional auxiliary parking assist toggle for sailing vessels.</summary>
        public bool AuxiliaryAssistEnabled;

        public bool ToggleMoorPressed;
        public bool ToggleAnchorPressed;
        public bool HornHeld;
        public bool ToggleNavLightsPressed;
        public bool ToggleSpotlightsPressed;

        public static ShipInputFrame Neutral => new ShipInputFrame
        {
            Telegraph = TelegraphNotch.StopNeutral,
            SailTrim = 0.75f
        };
    }

    /// <summary>
    /// Read-only live telemetry snapshot consumed by HUD gauges, cameras, economy, and audio.
    /// </summary>
    public readonly struct ShipTelemetrySnapshot
    {
        public readonly float SpeedKnots;
        public readonly float ForwardSpeedMps;
        public readonly float HeadingDegrees;
        public readonly float WaterDepthMeters;
        public readonly float RudderAngleDegrees;
        public readonly float WheelAngleDegrees;      // CCW (+) Left / Port, CW (-) Right / Starboard
        public readonly float SignedThrottleNormalized;
        public readonly TelegraphNotch Telegraph;
        public readonly float FuelNormalized;
        public readonly float HullIntegrityNormalized;
        public readonly float ComfortNormalized;
        public readonly float WindRelativeAngleDeg;
        public readonly float SailEfficiency;
        public readonly float WaveKickbackImpulse;
        public readonly bool AnchorDeployed;
        public readonly bool IsMoored;
        public readonly bool InsideValidDockZone;
        public readonly bool NavLightsOn;
        public readonly bool SpotlightsOn;
        public readonly bool HornActive;

        public ShipTelemetrySnapshot(
            float speedKnots,
            float forwardSpeedMps,
            float headingDegrees,
            float waterDepthMeters,
            float rudderAngleDegrees,
            float wheelAngleDegrees,
            float signedThrottleNormalized,
            TelegraphNotch telegraph,
            float fuelNormalized,
            float hullIntegrityNormalized,
            float comfortNormalized,
            float windRelativeAngleDeg,
            float sailEfficiency,
            float waveKickbackImpulse,
            bool anchorDeployed,
            bool isMoored,
            bool insideValidDockZone,
            bool navLightsOn,
            bool spotlightsOn,
            bool hornActive)
        {
            SpeedKnots = speedKnots;
            ForwardSpeedMps = forwardSpeedMps;
            HeadingDegrees = headingDegrees;
            WaterDepthMeters = waterDepthMeters;
            RudderAngleDegrees = rudderAngleDegrees;
            WheelAngleDegrees = wheelAngleDegrees;
            SignedThrottleNormalized = signedThrottleNormalized;
            Telegraph = telegraph;
            FuelNormalized = fuelNormalized;
            HullIntegrityNormalized = hullIntegrityNormalized;
            ComfortNormalized = comfortNormalized;
            WindRelativeAngleDeg = windRelativeAngleDeg;
            SailEfficiency = sailEfficiency;
            WaveKickbackImpulse = waveKickbackImpulse;
            AnchorDeployed = anchorDeployed;
            IsMoored = isMoored;
            InsideValidDockZone = insideValidDockZone;
            NavLightsOn = navLightsOn;
            SpotlightsOn = spotlightsOn;
            HornActive = hornActive;
        }
    }
}
