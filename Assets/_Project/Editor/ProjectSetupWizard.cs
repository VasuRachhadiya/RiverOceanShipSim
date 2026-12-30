using System.IO;
using ShipSim.Core;
using ShipSim.Economy;
using ShipSim.Vessels;
using ShipSim.Water;
using UnityEditor;
using UnityEngine;

namespace ShipSim.Editor
{
    /// <summary>
    /// One-click Phase 1 bootstrap wizard creating layers, anti-blur/anti-flicker defaults,
    /// and all starter ScriptableObject assets for Graphics Tiers, Water, Fleet (8 ships),
    /// Economy, and Upgrades.
    /// </summary>
    public static class ProjectSetupWizard
    {
        private const string DataRoot = "Assets/_Project/Data";

        [MenuItem("ShipSim/Phase 1/Run Full Project Setup Wizard", false, 1)]
        public static void RunFullSetup()
        {
            ConfigurePhysicsLayers();
            ConfigureGlobalQualityDefaults();
            CreateGraphicsTierAssets();
            CreateWaterProfileAssets();
            CreateFleetShipSpecs();
            CreateEconomyAndUpgradeAssets();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectSetupWizard] Phase 1 setup complete! Starter assets generated under Assets/_Project/Data/.");
        }

        private static void ConfigurePhysicsLayers()
        {
            var tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets == null || tagManagerAssets.Length == 0)
            {
                Debug.LogWarning("[ProjectSetupWizard] TagManager.asset not accessible.");
                return;
            }

            var tagManager = new SerializedObject(tagManagerAssets[0]);
            var layersProp = tagManager.FindProperty("layers");
            if (layersProp == null) return;

            string[] requiredLayers =
            {
                ProjectConstants.LayerWater,
                ProjectConstants.LayerVessel,
                ProjectConstants.LayerDock,
                ProjectConstants.LayerDockZone,
                ProjectConstants.LayerBridge,
                ProjectConstants.LayerCharacter,
                ProjectConstants.LayerInteractable,
                ProjectConstants.LayerMinimap
            };

            for (int i = 0; i < requiredLayers.Length; i++)
            {
                int slotIndex = 8 + i;
                if (slotIndex >= layersProp.arraySize) break;
                var element = layersProp.GetArrayElementAtIndex(slotIndex);
                if (string.IsNullOrEmpty(element.stringValue))
                {
                    element.stringValue = requiredLayers[i];
                }
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureGlobalQualityDefaults()
        {
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.enableLODCrossFade = true;
            QualitySettings.vSyncCount = 0;
        }

        private static void CreateGraphicsTierAssets()
        {
            string folder = $"{DataRoot}/Graphics";
            EnsureFolder(folder);

            foreach (GraphicsQualityTier tier in System.Enum.GetValues(typeof(GraphicsQualityTier)))
            {
                string path = $"{folder}/GraphicsTier_{tier}.asset";
                if (AssetDatabase.LoadAssetAtPath<GraphicsTierProfileSO>(path) != null) continue;

                var profile = QualityManager.CreateFallbackRuntimeProfile(tier);
                profile.name = $"GraphicsTier_{tier}";
                AssetDatabase.CreateAsset(profile, path);
            }
        }

        private static void CreateWaterProfileAssets()
        {
            string folder = $"{DataRoot}/Water";
            EnsureFolder(folder);

            string oceanPath = $"{folder}/WaterProfile_OceanDefault.asset";
            if (AssetDatabase.LoadAssetAtPath<WaterEnvironmentProfileSO>(oceanPath) == null)
            {
                var ocean = ScriptableObject.CreateInstance<WaterEnvironmentProfileSO>();
                ocean.ProfileId = "water_ocean_default";
                ocean.DisplayName = "Ocean Default";
                ocean.Domain = WaterDomain.Ocean;
                AssetDatabase.CreateAsset(ocean, oceanPath);
            }

            string riverPath = $"{folder}/WaterProfile_RiverDefault.asset";
            if (AssetDatabase.LoadAssetAtPath<WaterEnvironmentProfileSO>(riverPath) == null)
            {
                var river = ScriptableObject.CreateInstance<WaterEnvironmentProfileSO>();
                river.ProfileId = "water_river_default";
                river.DisplayName = "River Flow Default";
                river.Domain = WaterDomain.River;
                river.ShallowColor = new Color(0.11f, 0.34f, 0.36f, 0.90f);
                river.DeepColor = new Color(0.05f, 0.16f, 0.21f, 0.96f);
                river.CenterCurrentSpeedMps = 1.85f;
                river.DockSlipCurrentFactor = 0.15f;
                river.Waves = new[]
                {
                    new GerstnerWaveComponent(new Vector2(0.0f, -1.0f), 0.08f, 9f, 0.12f, 1.1f),
                    new GerstnerWaveComponent(new Vector2(0.35f, -0.94f), 0.05f, 5.2f, 0.10f, 1.3f),
                    new GerstnerWaveComponent(new Vector2(-0.42f, -0.91f), 0.04f, 3.8f, 0.08f, 1.45f)
                };
                AssetDatabase.CreateAsset(river, riverPath);
            }
        }

        private static void CreateFleetShipSpecs()
        {
            string folder = $"{DataRoot}/Ships";
            EnsureFolder(folder);

            CreateShipAsset(folder, "ship_river_skiff", "Harbor Skiff Taxi", VesselClass.Small, 2500, true,
                7.5f, 2.6f, 0.7f, 2.8f, 2400f, 18f, 6, 6, 1.0f, false, 0f, false, 0f, false, 0, false, false, 180f, 1.8f);

            CreateShipAsset(folder, "ship_coastal_launch", "Coastal Wave Launch", VesselClass.SmallMedium, 12000, false,
                10.5f, 3.2f, 0.9f, 3.6f, 4800f, 28f, 8, 8, 1.25f, false, 0f, false, 0f, false, 0, false, false, 320f, 3.4f);

            CreateShipAsset(folder, "ship_river_ferry", "Metro River Ferry", VesselClass.Medium, 45000, false,
                24f, 7.2f, 1.6f, 7.5f, 52000f, 15f, 40, 45, 1.6f, true, 32000f, false, 0f, false, 0, false, false, 1200f, 5.2f);

            CreateShipAsset(folder, "ship_catamaran", "Azure Reef Catamaran", VesselClass.MediumHigh, 95000, false,
                28f, 10.5f, 1.4f, 8.2f, 46000f, 22f, 60, 50, 1.9f, true, 28000f, false, 0f, false, 0, false, false, 1500f, 6.4f);

            CreateShipAsset(folder, "ship_clipper_brig", "Tradewind Clipper", VesselClass.HeritageSail, 165000, false,
                34f, 8.4f, 3.2f, 24f, 140000f, 13f, 24, 20, 2.6f, false, 0f, false, 0f, true, 2, true, true, 400f, 1.0f);

            CreateShipAsset(folder, "ship_luxury_yacht", "Sovereign 42 Yacht", VesselClass.Large, 220000, false,
                42f, 9.0f, 2.4f, 13f, 185000f, 24f, 20, 30, 3.6f, true, 65000f, false, 0f, false, 0, false, false, 4200f, 11.5f);

            // Trademark-safe dark weathered triple-masted pirate galleon
            var galleon = CreateShipAsset(folder, "ship_obsidian_corsair", "Obsidian Corsair", VesselClass.HeritageSail, 350000, false,
                44f, 11.0f, 3.8f, 31f, 320000f, 14f, 35, 40, 3.4f, false, 0f, false, 0f, true, 3, true, true, 600f, 1.2f);
            if (galleon != null)
            {
                galleon.Description = "Dark weathered triple-masted galleon featuring billowing black sails, brass stern lantern gallery, rigging, cannons, and a heavily carved multi-spoke wooden wheel with wave kickback.";
                galleon.WaveKickbackHapticStrength = 0.75f;
                galleon.SailAreaSqMeters = 640f;
                galleon.AuxiliaryAssistForceNewtons = 95000f;
                galleon.WheelLockToLockDegrees = 900f;
                EditorUtility.SetDirty(galleon);
            }

            CreateShipAsset(folder, "ship_mega_cruise", "Meridian Mega Cruise", VesselClass.ExtraLargeHeavy, 750000, false,
                128f, 22f, 6.2f, 38f, 9500000f, 19f, 260, 300, 6.2f, true, 820000f, true, 760000f, false, 0, false, false, 26000f, 28f);
        }

        private static ShipSpecSO CreateShipAsset(
            string folder, string id, string displayName, VesselClass vClass, double price, bool starter,
            float length, float beam, float draft, float mastAirDraft, float massKg, float maxKnots,
            int pax, int cargo, float fareMult, bool bowThruster, float bowForce, bool sternThruster,
            float sternForce, bool isSail, int masts, bool woodenWheel, bool auxAssist,
            float fuelCap, float fuelBurnPerMin)
        {
            string path = $"{folder}/{id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<ShipSpecSO>(path);
            if (existing != null) return existing;

            var spec = ScriptableObject.CreateInstance<ShipSpecSO>();
            spec.VesselId = id;
            spec.DisplayName = displayName;
            spec.Class = vClass;
            spec.PurchasePrice = price;
            spec.IsStarterVessel = starter;
            spec.LengthMeters = length;
            spec.BeamMeters = beam;
            spec.DraftMeters = draft;
            spec.MastAirDraftMeters = mastAirDraft;
            spec.MassKg = massKg;
            spec.MaxSpeedKnots = maxKnots;
            spec.MaxPassengers = pax;
            spec.MaxLuggageUnits = cargo;
            spec.BaseFareMultiplier = fareMult;
            spec.HasBowThruster = bowThruster;
            spec.BowThrusterForceNewtons = bowForce;
            spec.HasSternThruster = sternThruster;
            spec.SternThrusterForceNewtons = sternForce;
            spec.IsSailingVessel = isSail;
            spec.MastCount = masts;
            spec.UsesCarvedWoodenWheel = woodenWheel;
            spec.SupportsAuxiliaryParkingAssist = auxAssist;
            spec.FuelCapacityLiters = fuelCap;
            spec.FuelBurnLitersPerMinAtFull = fuelBurnPerMin;

            // Scale force & damping proportionally to displacement mass.
            spec.MaxAheadForceNewtons = massKg * 5.2f;
            spec.MaxAsternForceNewtons = massKg * 3.4f;
            spec.RudderTorqueNewtons = massKg * 4.1f;
            spec.HasTwinEngines = vClass >= VesselClass.Medium && !isSail;
            spec.WakeWidthMeters = beam * 0.92f;
            spec.SternWakeEmitOffsetZ = -length * 0.48f;
            spec.BowSprayEmitOffsetZ = length * 0.47f;
            spec.WakeTurbulenceScale = Mathf.Clamp(beam / 3.0f, 0.8f, 4.5f);

            float halfL = length * 0.42f;
            float halfB = beam * 0.42f;
            float keelY = -draft * 0.45f;
            spec.BuoyancyProbes = new[]
            {
                new BuoyancyProbePoint("Bow", new Vector3(0f, keelY, halfL), 1.15f),
                new BuoyancyProbePoint("Stern", new Vector3(0f, keelY, -halfL), 1.15f),
                new BuoyancyProbePoint("PortMid", new Vector3(-halfB, keelY, 0f), 0.95f),
                new BuoyancyProbePoint("StarboardMid", new Vector3(halfB, keelY, 0f), 0.95f),
                new BuoyancyProbePoint("PortBow", new Vector3(-halfB * 0.7f, keelY, halfL * 0.55f), 0.8f),
                new BuoyancyProbePoint("StarboardBow", new Vector3(halfB * 0.7f, keelY, halfL * 0.55f), 0.8f)
            };

            spec.HelmCameraLocalOffset = new Vector3(0f, Mathf.Clamp(beam * 0.55f, 1.8f, 12f), -length * 0.14f);
            spec.BowCameraLocalOffset = new Vector3(0f, Mathf.Clamp(beam * 0.4f, 1.4f, 9f), length * 0.44f);
            spec.ChaseCameraOffset = new Vector3(0f, Mathf.Max(4.5f, length * 0.30f), -Mathf.Max(11f, length * 1.15f));
            spec.TopDownDockingHeight = Mathf.Max(26f, length * 1.55f);
            spec.OrbitMinDistance = Mathf.Max(6f, length * 0.65f);
            spec.OrbitMaxDistance = Mathf.Max(26f, length * 2.25f);
            spec.BroadsideCameraOffset = new Vector3(Mathf.Max(13f, length * 0.95f), Mathf.Max(3.2f, beam * 0.85f), 0f);

            AssetDatabase.CreateAsset(spec, path);
            return spec;
        }

        private static void CreateEconomyAndUpgradeAssets()
        {
            string folder = $"{DataRoot}/Economy";
            EnsureFolder(folder);

            string econPath = $"{folder}/GameEconomyConfig.asset";
            if (AssetDatabase.LoadAssetAtPath<GameEconomyConfigSO>(econPath) == null)
            {
                var econ = ScriptableObject.CreateInstance<GameEconomyConfigSO>();
                AssetDatabase.CreateAsset(econ, econPath);
            }

            CreateUpgrade(folder, "upg_engine", "Engine Tuning", UpgradeCategory.EngineTuning, 800f, 0.08f);
            CreateUpgrade(folder, "upg_rudder", "Rudder & Steering Response", UpgradeCategory.RudderResponse, 650f, 0.09f);
            CreateUpgrade(folder, "upg_thruster", "Bow Thruster Power", UpgradeCategory.BowThrusterPower, 1200f, 0.12f);
            CreateUpgrade(folder, "upg_hull", "Hull Reinforcement", UpgradeCategory.HullReinforcement, 950f, 0.10f);
            CreateUpgrade(folder, "upg_luxury", "Luxury Seating & Comfort", UpgradeCategory.LuxurySeating, 1400f, 0.11f);
            CreateUpgrade(folder, "upg_radar", "Navigation Radar Range", UpgradeCategory.RadarRange, 700f, 0.15f);
        }

        private static void CreateUpgrade(string folder, string id, string title, UpgradeCategory cat, float baseCost, float bonusPerLevel)
        {
            string path = $"{folder}/{id}.asset";
            if (AssetDatabase.LoadAssetAtPath<UpgradeDefinitionSO>(path) != null) return;

            var upg = ScriptableObject.CreateInstance<UpgradeDefinitionSO>();
            upg.UpgradeId = id;
            upg.DisplayName = title;
            upg.Category = cat;
            upg.BaseCost = baseCost;
            upg.BonusPerLevel = bonusPerLevel;
            AssetDatabase.CreateAsset(upg, path);
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            string leaf = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
