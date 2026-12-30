using UnityEngine;

namespace ShipSim.Economy
{
    public enum UpgradeCategory
    {
        EngineTuning = 0,
        RudderResponse = 1,
        BowThrusterPower = 2,
        HullReinforcement = 3,
        LuxurySeating = 4,
        RadarRange = 5,
        CosmeticPaint = 6,
        CosmeticLanterns = 7
    }

    /// <summary>
    /// Defines a vessel performance, comfort, navigation, or cosmetic upgrade track.
    /// </summary>
    [CreateAssetMenu(fileName = "UpgradeDefinition", menuName = "ShipSim/Economy/Upgrade Definition")]
    public sealed class UpgradeDefinitionSO : ScriptableObject
    {
        public string UpgradeId = "upg_engine_tuning";
        public string DisplayName = "Engine Tuning";
        [TextArea(2, 3)] public string Description;
        public UpgradeCategory Category = UpgradeCategory.EngineTuning;
        [Range(1, 5)] public int MaxLevel = 5;
        public float BaseCost = 800f;
        [Range(1.2f, 2.5f)] public float CostGrowthMultiplier = 1.65f;
        [Tooltip("Percent improvement per level (e.g., 0.08 = +8% per level).")]
        [Range(0f, 0.3f)] public float BonusPerLevel = 0.08f;

        public double GetCostForNextLevel(int currentLevel)
        {
            if (currentLevel >= MaxLevel) return 0.0;
            return System.Math.Round(BaseCost * Mathf.Pow(CostGrowthMultiplier, currentLevel), 0);
        }

        public float GetTotalMultiplier(int level)
        {
            return 1.0f + Mathf.Clamp(level, 0, MaxLevel) * BonusPerLevel;
        }
    }
}
