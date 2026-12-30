using System;
using UnityEngine;

namespace ShipSim.Vessels
{
    public enum VesselClass
    {
        Small = 0,
        SmallMedium = 1,
        Medium = 2,
        MediumHigh = 3,
        Large = 4,
        ExtraLargeHeavy = 5,
        HeritageSail = 6
    }

    /// <summary>
    /// Engine telegraph notch levels matching realistic maritime propulsion orders.
    /// </summary>
    public enum TelegraphNotch
    {
        FullAstern = -3,
        HalfAstern = -2,
        SlowAstern = -1,
        StopNeutral = 0,
        DeadSlowAhead = 1,
        SlowAhead = 2,
        HalfAhead = 3,
        FullAhead = 4
    }

    /// <summary>
    /// Local-space buoyancy probe point along a vessel hull (bow, stern, port, starboard, midship).
    /// </summary>
    [Serializable]
    public struct BuoyancyProbePoint
    {
        public string Label;
        public Vector3 LocalPosition;
        [Range(0.2f, 3.0f)] public float Weight;
        [Range(0.2f, 3.0f)] public float SampleRadius;

        public BuoyancyProbePoint(string label, Vector3 localPosition, float weight = 1f, float sampleRadius = 0.8f)
        {
            Label = label;
            LocalPosition = localPosition;
            Weight = weight;
            SampleRadius = sampleRadius;
        }
    }

    /// <summary>
    /// Complete ScriptableObject specification for each vessel in the fleet—driving physics,
    /// hydrodynamics, wake scale, steering wheel ergonomics, sailing rig, capacity, and pricing.
    /// </summary>
    [CreateAssetMenu(fileName = "ShipSpec", menuName = "ShipSim/Vessels/Ship Spec")]
    public sealed class ShipSpecSO : ScriptableObject
    {
        [Header("Identity & Fleet Tier")]
        public string VesselId = "ship_river_skiff";
        public string DisplayName = "Harbor Skiff Taxi";
        public VesselClass Class = VesselClass.Small;
        [TextArea(2, 4)] public string Description;
        public bool IsStarterVessel = false;
        public double PurchasePrice = 2500.0;
        public Sprite ShopThumbnail;
        public GameObject Prefab;

        [Header("Dimensions & Hydrodynamics")]
        public float LengthMeters = 7.5f;
        public float BeamMeters = 2.6f;
        public float DraftMeters = 0.7f;
        public float MastAirDraftMeters = 3.2f;
        public float MassKg = 2400f;
        public float BuoyancyStiffness = 1.0f;
        public float VerticalHeaveDamping = 3.8f;
        public float PitchRollDamping = 4.2f;
        public float LinearWaterDrag = 0.45f;
        public float LateralKeelDrag = 2.4f;
        public float AngularWaterDrag = 1.8f;
        public float WaveSlamDamping = 1.2f;
        public BuoyancyProbePoint[] BuoyancyProbes =
        {
            new BuoyancyProbePoint("Bow", new Vector3(0f, -0.3f, 3.2f), 1.1f),
            new BuoyancyProbePoint("Stern", new Vector3(0f, -0.3f, -3.2f), 1.1f),
            new BuoyancyProbePoint("PortMid", new Vector3(-1.1f, -0.3f, 0f), 0.9f),
            new BuoyancyProbePoint("StarboardMid", new Vector3(1.1f, -0.3f, 0f), 0.9f)
        };

        [Header("Propulsion & Telegraph")]
        public bool HasTwinEngines = false;
        public float MaxAheadForceNewtons = 16000f;
        public float MaxAsternForceNewtons = 10500f;
        public float MaxSpeedKnots = 18f;
        public float ReverseSpeedFactor = 0.48f;
        [Tooltip("Engine spool inertia (seconds from Neutral to Full Ahead).")]
        public float ThrottleSpoolTimeSeconds = 1.6f;
        public float PropWalkTorqueBias = 0.08f;
        public AnimationCurve EngineThrustCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Rudder & Tactile Steering Wheel")]
        public float MaxRudderAngleDegrees = 35f;
        public float RudderTurnRateDegPerSec = 42f;
        public float RudderTorqueNewtons = 14000f;
        [Tooltip("Minimum prop wash / forward flow keeping rudder responsive at low speed.")]
        [Range(0.05f, 0.5f)] public float PropWashRudderFloor = 0.16f;
        [Tooltip("Wheel turns lock-to-lock (720 = 2 full rotations).")]
        public float WheelLockToLockDegrees = 720f;
        public bool UsesCarvedWoodenWheel = false;
        [Range(0f, 1f)] public float WaveKickbackHapticStrength = 0.25f;

        [Header("Thrusters (Close-Quarter Side Parking)")]
        public bool HasBowThruster = false;
        public float BowThrusterForceNewtons = 0f;
        public bool HasSternThruster = false;
        public float SternThrusterForceNewtons = 0f;

        [Header("Heritage Sail & Wind Dynamics")]
        public bool IsSailingVessel = false;
        public int MastCount = 0;
        public float SailAreaSqMeters = 0f;
        public float MaxSailEfficiencyAngleDeg = 135f;
        [Tooltip("Optional auxiliary steam/magic assist thrust for stress-free taxi docking.")]
        public bool SupportsAuxiliaryParkingAssist = false;
        public float AuxiliaryAssistForceNewtons = 0f;

        [Header("Wake & Spray Scaling")]
        public float WakeWidthMeters = 2.4f;
        public float SternWakeEmitOffsetZ = -3.6f;
        public float BowSprayEmitOffsetZ = 3.5f;
        [Range(0.5f, 5.0f)] public float WakeTurbulenceScale = 1.0f;

        [Header("Capacity, Fuel & Economy")]
        public int MaxPassengers = 6;
        public int MaxLuggageUnits = 6;
        public float FuelCapacityLiters = 180f;
        public float FuelBurnLitersPerMinAtFull = 1.8f;
        public float BaseFareMultiplier = 1.0f;
        public float RepairCostPerDamagePercent = 18f;
        public float ComfortRollSensitivity = 1.0f;

        [Header("Camera & Helm Anchor Offsets (Local Space)")]
        public Vector3 HelmCameraLocalOffset = new Vector3(0f, 1.9f, -1.2f);
        public Vector3 BowCameraLocalOffset = new Vector3(0f, 1.5f, 3.6f);
        public Vector3 ChaseCameraOffset = new Vector3(0f, 4.5f, -11f);
        public float TopDownDockingHeight = 28f;
        public float OrbitMinDistance = 6f;
        public float OrbitMaxDistance = 26f;
        public Vector3 BroadsideCameraOffset = new Vector3(13f, 3.2f, 0f);
    }
}
