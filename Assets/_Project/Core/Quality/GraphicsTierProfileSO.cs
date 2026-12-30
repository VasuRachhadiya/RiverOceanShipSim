using UnityEngine;

namespace ShipSim.Core
{
    /// <summary>
    /// Data-driven profile defining rendering, anti-flicker, anti-blur, water, wake, and crowd budgets
    /// for a specific <see cref="GraphicsQualityTier"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "GraphicsTierProfile", menuName = "ShipSim/Graphics/Tier Profile")]
    public sealed class GraphicsTierProfileSO : ScriptableObject
    {
        [Header("Tier Identity")]
        public GraphicsQualityTier Tier = GraphicsQualityTier.Medium;
        public string DisplayName = "Medium";
        [Tooltip("60 FPS on mid/high phones, 30 FPS on budget devices.")]
        [Range(30, 120)] public int TargetFrameRate = 60;

        [Header("Resolution & Sharpness (Anti-Blur)")]
        [Range(0.75f, 1.0f)] public float RenderScale = 0.95f;
        [Tooltip("Hardware MSAA count (0, 2, 4). Preferred over TAA to eliminate wake/mast ghosting.")]
        public int MsaaSampleCount = 2;
        [Tooltip("Enable sharp FXAA on Low tier only when MSAA is disabled.")]
        public bool UseFxaaFallback = false;
        [Tooltip("Never enable TAA for maritime scenes with thin masts, rigging, and stern foam trails.")]
        public bool EnforceTemporalAaOff = true;
        public bool EnforceMotionBlurOff = true;
        public bool EnforceDepthOfFieldOff = true;
        public bool EnableHdr = false;
        [Range(0f, 0.25f)] public float MaxAllowedBloomIntensity = 0.0f;
        [Range(1.0f, 2.0f)] public float BloomThreshold = 1.25f;

        [Header("Texture Clarity")]
        [Tooltip("0 = full resolution, 1 = half resolution.")]
        [Range(0, 2)] public int GlobalTextureMipmapLimit = 0;
        [Range(2, 16)] public int AnisotropicLevel = 8;

        [Header("Shadows (Anti-Shimmer & Anti-Acne)")]
        public bool EnableMainLightShadows = true;
        [Range(256, 4096)] public int ShadowMapResolution = 1024;
        [Range(15f, 160f)] public float ShadowDistance = 45f;
        [Range(1, 2)] public int ShadowCascadeCount = 1;
        [Range(0.1f, 0.5f)] public float TwoCascadeSplit = 0.22f;
        [Range(0.5f, 3.0f)] public float ShadowDepthBias = 1.2f;
        [Range(0.5f, 3.0f)] public float ShadowNormalBias = 1.4f;
        public bool SoftShadows = false;

        [Header("Camera Precision & LOD (Anti-Flicker)")]
        public float ExteriorNearClip = ProjectConstants.ExteriorCameraNearClip;
        public float ExteriorFarClip = ProjectConstants.ExteriorCameraFarClip;
        [Range(0.5f, 2.0f)] public float LodBias = 1.0f;
        [Range(0, 1)] public int MaximumLodLevel = 0;
        public bool EnableLodCrossFade = true;

        [Header("Water, Wake & Crowd Budgets")]
        [Range(2, 8)] public int GerstnerWaveCount = 4;
        [Tooltip("Keep false on Low/Medium mobile tiers to avoid extra tile-GPU resolve passes.")]
        public bool EnableDepthTextureForWater = false;
        public bool EnableOpaqueTextureForRefraction = false;
        public bool EnablePlanarReflections = false;
        [Range(24, 256)] public int MaxWakeSegments = 80;
        [Range(16, 300)] public int MaxSplashParticles = 64;
        [Range(12, 200)] public int MaxVisiblePassengers = 45;
    }
}
