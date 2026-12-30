using System;
using UnityEngine;

namespace ShipSim.Economy
{
    public enum MissionCategory
    {
        ShortRiverHop = 0,
        ScenicRiverTour = 1,
        OceanBeachShuttle = 2,
        LighthouseCharter = 3,
        HeritageGalleonVoyage = 4,
        VipYachtExcursion = 5,
        MegaCruiseExcursion = 6
    }

    /// <summary>
    /// Central editable pricing, bonus, deduction, and balancing table for the taxi economy.
    /// Tuned toward fair simulation-authentic progression (no forced wait-timer grind walls).
    /// </summary>
    [CreateAssetMenu(fileName = "GameEconomyConfig", menuName = "ShipSim/Economy/Economy Config")]
    public sealed class GameEconomyConfigSO : ScriptableObject
    {
        [Header("Luggage & Per-Passenger Pricing")]
        public float FarePerSuitcase = 15f;
        public float FuelPricePerLiter = 1.65f;
        public float HighTierMarinaFee = 65f;

        [Header("Bonus Percentages (Editable Baseline)")]
        [Range(0f, 0.5f)] public float MinSmoothComfortBonusPct = 0.10f;
        [Range(0f, 0.6f)] public float MaxSmoothComfortBonusPct = 0.30f;
        [Range(0f, 0.5f)] public float PerfectSideParkingBonusPct = 0.15f;
        [Range(0f, 0.5f)] public float MinOnTimeBonusPct = 0.10f;
        [Range(0f, 0.5f)] public float MaxOnTimeBonusPct = 0.25f;

        [Header("Comfort Penalty Weights")]
        [Range(0f, 0.5f)] public float HardImpactPenalty = 0.14f;
        [Range(0f, 0.3f)] public float JerkyTurnPenalty = 0.04f;
        [Range(0f, 0.2f)] public float ExcessiveWaveSlamPenalty = 0.05f;
        [Range(0f, 0.2f)] public float RedlineEnginePenaltyPerSec = 0.015f;

        [Header("Route Base Fare Ranges")]
        public FareBand[] RouteFareBands =
        {
            new FareBand(MissionCategory.ShortRiverHop, 150f, 450f),
            new FareBand(MissionCategory.ScenicRiverTour, 500f, 1200f),
            new FareBand(MissionCategory.OceanBeachShuttle, 650f, 2200f),
            new FareBand(MissionCategory.LighthouseCharter, 1500f, 4500f),
            new FareBand(MissionCategory.HeritageGalleonVoyage, 4000f, 14000f),
            new FareBand(MissionCategory.VipYachtExcursion, 5000f, 18000f),
            new FareBand(MissionCategory.MegaCruiseExcursion, 8500f, 25000f)
        };

        public FareBand GetBand(MissionCategory category)
        {
            if (RouteFareBands != null)
            {
                for (int i = 0; i < RouteFareBands.Length; i++)
                {
                    if (RouteFareBands[i].Category == category)
                    {
                        return RouteFareBands[i];
                    }
                }
            }

            return new FareBand(category, 200f, 500f);
        }
    }

    [Serializable]
    public struct FareBand
    {
        public MissionCategory Category;
        public float MinBaseFare;
        public float MaxBaseFare;

        public FareBand(MissionCategory category, float minBaseFare, float maxBaseFare)
        {
            Category = category;
            MinBaseFare = minBaseFare;
            MaxBaseFare = maxBaseFare;
        }
    }
}
