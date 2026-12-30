using ShipSim.Core;
using UnityEngine;

namespace ShipSim.World
{
    public enum BiomeType
    {
        UrbanRiverfront = 0,
        HistoricWarehousePier = 1,
        TropicalLagoonBeach = 2,
        GoldenResortBeach = 3,
        RockyCliffCove = 4,
        SunsetSurfBeach = 5,
        LighthouseIsland = 6
    }

    public enum DockBerthType
    {
        RiverSideSlip = 0,
        WoodenBeachJetty = 1,
        LargeCruiseTerminal = 2,
        LighthouseLanding = 3
    }

    /// <summary>
    /// Metadata for riverfront parking slips, beach jetties, lighthouse landings, and cruise berths.
    /// </summary>
    [CreateAssetMenu(fileName = "DockDefinition", menuName = "ShipSim/World/Dock Definition")]
    public sealed class DockDefinitionSO : ScriptableObject
    {
        public string DockId = "dock_river_central";
        public string DisplayName = "Central Riverfront Pier 1";
        public BiomeType Biome = BiomeType.UrbanRiverfront;
        public WaterDomain WaterDomain = WaterDomain.River;
        public DockBerthType BerthType = DockBerthType.RiverSideSlip;

        [Header("Slip Constraints & Validation")]
        public float BerthLengthMeters = 28f;
        public float BerthWidthMeters = 9f;
        public float MaxSafeApproachSpeedKnots = ProjectConstants.SafeDockingSpeedKnots;
        [Range(5f, 30f)] public float MaxAlignmentAngleDegrees = 14f;
        public float MaxAllowedVesselDraftMeters = 4.5f;
        public float OverheadBridgeClearanceMeters = 999f;

        [Header("Economy & Amenities")]
        public bool HasFuelStation = true;
        public bool HasRepairService = true;
        public bool IsHighTierMarina = false;
        public float BerthingFee = 0f;
        [Range(0.5f, 3.0f)] public float PassengerDemandWeight = 1.0f;
    }
}
