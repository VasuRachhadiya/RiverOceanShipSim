using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShipSim.Core
{
    /// <summary>
    /// Manages automatic hardware detection, manual tier selection, and runtime anti-flicker enforcement.
    /// </summary>
    public sealed class QualityManager
    {
        private readonly Dictionary<GraphicsQualityTier, GraphicsTierProfileSO> _profiles =
            new Dictionary<GraphicsQualityTier, GraphicsTierProfileSO>(4);
        private readonly IGraphicsTierApplier _applier;
        private readonly GameEventBus _eventBus;

        public GraphicsQualityTier ActiveTier { get; private set; } = GraphicsQualityTier.Medium;
        public GraphicsTierProfileSO ActiveProfile { get; private set; }

        public event Action<GraphicsTierProfileSO> OnProfileApplied;

        public QualityManager(
            IEnumerable<GraphicsTierProfileSO> profiles,
            IGraphicsTierApplier applier = null,
            GameEventBus eventBus = null)
        {
            _applier = applier ?? new UrpGraphicsTierApplier();
            _eventBus = eventBus;

            if (profiles != null)
            {
                foreach (var profile in profiles)
                {
                    if (profile != null)
                    {
                        _profiles[profile.Tier] = profile;
                    }
                }
            }
        }

        public GraphicsQualityTier DetectRecommendedTier()
        {
            int ramMb = SystemInfo.systemMemorySize;
            int vramMb = SystemInfo.graphicsMemorySize;
            int cores = SystemInfo.processorCount;

#if UNITY_EDITOR || UNITY_STANDALONE
            if (ramMb >= 12000 && vramMb >= 4000)
            {
                return GraphicsQualityTier.Ultra;
            }
            return GraphicsQualityTier.High;
#else
            if (ramMb < 3500 || vramMb < 1024 || cores <= 4)
            {
                return GraphicsQualityTier.Low;
            }
            if (ramMb < 6000 || vramMb < 2048)
            {
                return GraphicsQualityTier.Medium;
            }
            if (ramMb < 10000)
            {
                return GraphicsQualityTier.High;
            }
            return GraphicsQualityTier.Ultra;
#endif
        }

        public void ApplyTier(GraphicsQualityTier tier)
        {
            ActiveTier = tier;

            if (!_profiles.TryGetValue(tier, out var profile))
            {
                profile = CreateFallbackRuntimeProfile(tier);
                _profiles[tier] = profile;
            }

            ActiveProfile = profile;
            _applier.Apply(profile);

            OnProfileApplied?.Invoke(profile);
            _eventBus?.Publish(new QualityTierChangedEvent(tier));
        }

        public void ApplyCameraRules(Camera camera, bool isHelmView)
        {
            _applier.EnforceCameraAntiFlicker(camera, isHelmView, ActiveProfile);
        }

        public bool TryGetProfile(GraphicsQualityTier tier, out GraphicsTierProfileSO profile)
        {
            return _profiles.TryGetValue(tier, out profile);
        }

        public static GraphicsTierProfileSO CreateFallbackRuntimeProfile(GraphicsQualityTier tier)
        {
            var profile = ScriptableObject.CreateInstance<GraphicsTierProfileSO>();
            profile.name = $"RuntimeFallback_{tier}";
            profile.Tier = tier;
            profile.DisplayName = tier.ToString();

            switch (tier)
            {
                case GraphicsQualityTier.Low:
                    profile.TargetFrameRate = 30;
                    profile.RenderScale = 0.85f;
                    profile.MsaaSampleCount = 1;
                    profile.UseFxaaFallback = true;
                    profile.EnableHdr = false;
                    profile.ShadowMapResolution = 512;
                    profile.ShadowDistance = 28f;
                    profile.ShadowCascadeCount = 1;
                    profile.AnisotropicLevel = 4;
                    profile.LodBias = 0.7f;
                    profile.GerstnerWaveCount = 3;
                    profile.EnableDepthTextureForWater = false;
                    profile.MaxWakeSegments = 40;
                    profile.MaxSplashParticles = 24;
                    profile.MaxVisiblePassengers = 20;
                    break;

                case GraphicsQualityTier.Medium:
                    profile.TargetFrameRate = 60;
                    profile.RenderScale = 0.95f;
                    profile.MsaaSampleCount = 2;
                    profile.UseFxaaFallback = false;
                    profile.EnableHdr = false;
                    profile.ShadowMapResolution = 1024;
                    profile.ShadowDistance = 45f;
                    profile.ShadowCascadeCount = 1;
                    profile.AnisotropicLevel = 8;
                    profile.LodBias = 1.0f;
                    profile.GerstnerWaveCount = 4;
                    profile.EnableDepthTextureForWater = false;
                    profile.MaxWakeSegments = 80;
                    profile.MaxSplashParticles = 64;
                    profile.MaxVisiblePassengers = 45;
                    break;

                case GraphicsQualityTier.High:
                    profile.TargetFrameRate = 60;
                    profile.RenderScale = 1.0f;
                    profile.MsaaSampleCount = 4;
                    profile.UseFxaaFallback = false;
                    profile.EnableHdr = true;
                    profile.MaxAllowedBloomIntensity = 0.12f;
                    profile.BloomThreshold = 1.25f;
                    profile.ShadowMapResolution = 2048;
                    profile.ShadowDistance = 85f;
                    profile.ShadowCascadeCount = 2;
                    profile.AnisotropicLevel = 8;
                    profile.LodBias = 1.35f;
                    profile.GerstnerWaveCount = 6;
                    profile.EnableDepthTextureForWater = true;
                    profile.MaxWakeSegments = 140;
                    profile.MaxSplashParticles = 128;
                    profile.MaxVisiblePassengers = 85;
                    break;

                case GraphicsQualityTier.Ultra:
                    profile.TargetFrameRate = 60;
                    profile.RenderScale = 1.0f;
                    profile.MsaaSampleCount = 4;
                    profile.UseFxaaFallback = false;
                    profile.EnableHdr = true;
                    profile.MaxAllowedBloomIntensity = 0.18f;
                    profile.BloomThreshold = 1.15f;
                    profile.ShadowMapResolution = 2048;
                    profile.ShadowDistance = 140f;
                    profile.ShadowCascadeCount = 2;
                    profile.AnisotropicLevel = 16;
                    profile.LodBias = 1.8f;
                    profile.GerstnerWaveCount = 8;
                    profile.EnableDepthTextureForWater = true;
                    profile.EnablePlanarReflections = true;
                    profile.MaxWakeSegments = 220;
                    profile.MaxSplashParticles = 256;
                    profile.MaxVisiblePassengers = 140;
                    break;
            }

            return profile;
        }
    }
}
