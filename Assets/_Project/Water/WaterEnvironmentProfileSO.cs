using System;
using UnityEngine;

namespace ShipSim.Water
{
    /// <summary>
    /// Describes a single directional Gerstner wave component shared by CPU buoyancy and GPU shaders.
    /// </summary>
    [Serializable]
    public struct GerstnerWaveComponent
    {
        public Vector2 Direction;
        [Range(0.02f, 2.5f)] public float Amplitude;
        [Range(2f, 120f)] public float Wavelength;
        [Range(0f, 0.85f)] public float Steepness;
        [Range(0.2f, 2.5f)] public float SpeedScale;

        public GerstnerWaveComponent(Vector2 direction, float amplitude, float wavelength, float steepness, float speedScale = 1f)
        {
            Direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            Amplitude = amplitude;
            Wavelength = wavelength;
            Steepness = steepness;
            SpeedScale = speedScale;
        }
    }

    /// <summary>
    /// Shared configuration for ocean Gerstner wave fields and spline-driven river currents.
    /// </summary>
    [CreateAssetMenu(fileName = "WaterProfile", menuName = "ShipSim/Water/Environment Profile")]
    public sealed class WaterEnvironmentProfileSO : ScriptableObject
    {
        [Header("Identity")]
        public string ProfileId = "water_ocean_default";
        public string DisplayName = "Ocean Default";
        public ShipSim.Core.WaterDomain Domain = ShipSim.Core.WaterDomain.Ocean;

        [Header("Gerstner Wave Spectrum (CPU + GPU Synced)")]
        public GerstnerWaveComponent[] Waves =
        {
            new GerstnerWaveComponent(new Vector2(0.92f, 0.38f), 0.55f, 34f, 0.28f, 1.0f),
            new GerstnerWaveComponent(new Vector2(0.45f, 0.89f), 0.32f, 21f, 0.24f, 1.08f),
            new GerstnerWaveComponent(new Vector2(-0.62f, 0.78f), 0.20f, 13f, 0.20f, 1.15f),
            new GerstnerWaveComponent(new Vector2(0.18f, -0.98f), 0.12f, 7.5f, 0.16f, 1.24f),
            new GerstnerWaveComponent(new Vector2(-0.88f, -0.46f), 0.08f, 4.8f, 0.14f, 1.32f),
            new GerstnerWaveComponent(new Vector2(0.70f, -0.71f), 0.05f, 3.1f, 0.12f, 1.40f)
        };

        [Header("Sea State Amplitude Multipliers")]
        [Range(0.1f, 0.6f)] public float CalmMultiplier = 0.35f;
        [Range(0.5f, 1.2f)] public float BreezyMultiplier = 0.85f;
        [Range(1.0f, 2.2f)] public float ChoppyMultiplier = 1.45f;
        [Range(1.5f, 3.0f)] public float StormyMultiplier = 2.25f;

        [Header("Depth Absorption & Visuals")]
        public Color ShallowColor = new Color(0.08f, 0.58f, 0.62f, 0.86f);
        public Color DeepColor = new Color(0.02f, 0.12f, 0.28f, 0.96f);
        public Color FoamColor = new Color(0.92f, 0.96f, 0.99f, 0.95f);
        [Range(0.5f, 20f)] public float DepthAbsorptionDistance = 6.5f;
        [Range(0.5f, 5f)] public float FresnelPower = 3.2f;
        [Range(0.1f, 2.5f)] public float ShorelineFoamWidth = 1.1f;

        [Header("River Current Defaults (Used for River/Estuary Profiles)")]
        [Range(0f, 6f)] public float CenterCurrentSpeedMps = 1.8f;
        [Range(0f, 1f)] public float DockSlipCurrentFactor = 0.18f;
        [Tooltip("Cross-channel velocity falloff from center (t=0) to riverbank (t=1).")]
        public AnimationCurve CrossChannelFlowCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f);

        [Header("Wake & Foam Rules")]
        [Range(0.5f, 12f)] public float BaseWakeLifetimeSeconds = 5.5f;
        [Range(0.015f, 0.08f)] public float WakeSurfaceVerticalOffset = 0.035f;
        [Range(1f, 10f)] public float BowSpraySpeedThresholdMps = 3.2f;

        public float GetSeaStateMultiplier(ShipSim.Core.SeaStatePreset preset)
        {
            switch (preset)
            {
                case ShipSim.Core.SeaStatePreset.Calm: return CalmMultiplier;
                case ShipSim.Core.SeaStatePreset.Breezy: return BreezyMultiplier;
                case ShipSim.Core.SeaStatePreset.ChoppySwell: return ChoppyMultiplier;
                case ShipSim.Core.SeaStatePreset.Stormy: return StormyMultiplier;
                default: return 1.0f;
            }
        }
    }
}
