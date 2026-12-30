using System;
using System.Collections.Generic;

namespace ShipSim.Core
{
    /// <summary>
    /// Persistent player control, comfort, and ergonomics preferences.
    /// </summary>
    [Serializable]
    public sealed class ControlSettingsData
    {
        public SteeringInputMode SteeringMode = SteeringInputMode.SteeringWheel;
        public ThrottleInputStyle ThrottleStyle = ThrottleInputStyle.TelegraphLever;
        public float SteeringSensitivity = 1.0f;
        public float SteeringAutoReturnSpeed = 0.85f;
        public float TiltSensitivity = 1.2f;
        public float TiltDeadZoneDegrees = 3.0f;
        public float TiltCalibrationOffset = 0.0f;
        public bool EnableHaptics = true;
        public bool EnableSailParkingAssist = false;
        public bool ShowDockingGuides = true;
        public float HudScale = 1.0f;
        public float HudOpacity = 0.92f;
        public bool AutoGraphicsTier = true;
        public GraphicsQualityTier SelectedQualityTier = GraphicsQualityTier.Medium;
        public float MasterVolume = 0.9f;
        public float EngineVolume = 0.8f;
        public float AmbienceVolume = 0.85f;
    }

    /// <summary>
    /// Per-vessel ownership, wear, fuel, and upgrade state.
    /// </summary>
    [Serializable]
    public sealed class VesselSaveRecord
    {
        public string VesselId;
        public float FuelNormalized = 1.0f;
        public float HullIntegrityNormalized = 1.0f;
        public string ActivePaintId = "default";
        public string ActiveLanternId = "default";
        public List<UpgradeLevelRecord> UpgradeLevels = new List<UpgradeLevelRecord>();
    }

    [Serializable]
    public sealed class UpgradeLevelRecord
    {
        public string UpgradeId;
        public int Level;
    }

    /// <summary>
    /// Root JSON save payload persisted with atomic writes and AES-256-CBC + HMAC integrity.
    /// </summary>
    [Serializable]
    public sealed class PlayerSaveData
    {
        public int SaveVersion = ProjectConstants.CurrentSaveVersion;
        public long LastSavedUtcTicks;
        public double CashBalance = 2500.0;
        public int CompletedTrips;
        public int TotalPassengersDelivered;
        public float LifetimeDistanceNm;
        public float AverageComfortRating = 1.0f;
        public string ActiveVesselId = "ship_river_skiff";
        public List<VesselSaveRecord> OwnedVessels = new List<VesselSaveRecord>();
        public ControlSettingsData Controls = new ControlSettingsData();

        public static PlayerSaveData CreateDefault()
        {
            var data = new PlayerSaveData
            {
                SaveVersion = ProjectConstants.CurrentSaveVersion,
                LastSavedUtcTicks = DateTime.UtcNow.Ticks,
                CashBalance = 2500.0,
                ActiveVesselId = "ship_river_skiff"
            };
            data.OwnedVessels.Add(new VesselSaveRecord
            {
                VesselId = "ship_river_skiff",
                FuelNormalized = 1.0f,
                HullIntegrityNormalized = 1.0f
            });
            return data;
        }
    }
}
