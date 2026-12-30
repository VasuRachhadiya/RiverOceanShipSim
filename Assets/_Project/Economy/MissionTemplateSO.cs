using ShipSim.Core;
using ShipSim.Vessels;
using ShipSim.World;
using UnityEngine;

namespace ShipSim.Economy
{
    /// <summary>
    /// Template driving procedural job board dispatch entries with route requirements and payouts.
    /// </summary>
    [CreateAssetMenu(fileName = "MissionTemplate", menuName = "ShipSim/Economy/Mission Template")]
    public sealed class MissionTemplateSO : ScriptableObject
    {
        public string TemplateId = "mission_river_hop";
        public string Title = "Riverfront Commuter Hop";
        public MissionCategory Category = MissionCategory.ShortRiverHop;
        public BiomeType PickupBiome = BiomeType.UrbanRiverfront;
        public BiomeType DropoffBiome = BiomeType.HistoricWarehousePier;
        public SeaStatePreset DefaultSeaState = SeaStatePreset.Calm;

        [Header("Passenger & Cargo Load")]
        public int MinPassengers = 2;
        public int MaxPassengers = 6;
        public int MinLuggage = 2;
        public int MaxLuggage = 8;

        [Header("Distance & Time Window")]
        public float MinDistanceKm = 0.5f;
        public float MaxDistanceKm = 1.5f;
        public float TimeWindowSeconds = 240f;

        [Header("Vessel Eligibility")]
        public VesselClass MinimumVesselClass = VesselClass.Small;
        public bool RequiresSailingVessel = false;
        [Range(0.5f, 3.0f)] public float FareMultiplier = 1.0f;
    }
}
