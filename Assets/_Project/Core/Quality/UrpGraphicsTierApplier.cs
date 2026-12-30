using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShipSim.Core
{
    /// <summary>
    /// URP 17 implementation enforcing strict anti-flicker, anti-blur, ASTC/anisotropic sharpness,
    /// and mobile tile-GPU bandwidth safeguards.
    /// </summary>
    public sealed class UrpGraphicsTierApplier : IGraphicsTierApplier
    {
        public void Apply(GraphicsTierProfileSO profile)
        {
            if (profile == null)
            {
                Debug.LogWarning("[UrpGraphicsTierApplier] Null tier profile ignored.");
                return;
            }

            Application.targetFrameRate = profile.TargetFrameRate;
            QualitySettings.vSyncCount = 0;

            // Keep oblique surfaces (deck planks, water normals, berth signage) crisp.
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.globalTextureMipmapLimit = profile.GlobalTextureMipmapLimit;
            QualitySettings.lodBias = profile.LodBias;
            QualitySettings.maximumLODLevel = profile.MaximumLodLevel;
            QualitySettings.enableLODCrossFade = profile.EnableLodCrossFade;

            int unityLevelIndex = Mathf.Clamp((int)profile.Tier, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            if (QualitySettings.GetQualityLevel() != unityLevelIndex)
            {
                QualitySettings.SetQualityLevel(unityLevelIndex, applyExpensiveChanges: true);
            }

            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urpAsset)
            {
                urpAsset.renderScale = Mathf.Clamp(profile.RenderScale, 0.75f, 1.0f);
                urpAsset.msaaSampleCount = NormalizeMsaa(profile.MsaaSampleCount);
                urpAsset.supportsHDR = profile.EnableHdr;
                urpAsset.supportsCameraDepthTexture = profile.EnableDepthTextureForWater;
                urpAsset.supportsCameraOpaqueTexture = profile.EnableOpaqueTextureForRefraction;

                urpAsset.shadowDistance = profile.ShadowDistance;
                urpAsset.shadowCascadeCount = Mathf.Clamp(profile.ShadowCascadeCount, 1, 2);
                urpAsset.cascade2Split = Mathf.Clamp(profile.TwoCascadeSplit, 0.1f, 0.5f);
                urpAsset.shadowDepthBias = profile.ShadowDepthBias;
                urpAsset.shadowNormalBias = profile.ShadowNormalBias;
                urpAsset.mainLightShadowmapResolution = profile.ShadowMapResolution;
            }
            else
            {
                Debug.LogWarning("[UrpGraphicsTierApplier] Active pipeline is not a UniversalRenderPipelineAsset.");
            }
        }

        public void EnforceCameraAntiFlicker(Camera camera, bool isHelmView, GraphicsTierProfileSO profile)
        {
            if (camera == null) return;

            float nearClip = isHelmView ? ProjectConstants.HelmCameraNearClip : ProjectConstants.ExteriorCameraNearClip;
            float farClip = isHelmView ? ProjectConstants.HelmCameraFarClip : ProjectConstants.ExteriorCameraFarClip;

            if (profile != null && !isHelmView)
            {
                nearClip = Mathf.Max(0.35f, profile.ExteriorNearClip);
                farClip = Mathf.Min(nearClip * ProjectConstants.MaxSafeDepthClipRatio, profile.ExteriorFarClip);
            }

            camera.nearClipPlane = nearClip;
            camera.farClipPlane = farClip;
            camera.allowHDR = profile != null && profile.EnableHdr;
            camera.allowMSAA = profile != null && profile.MsaaSampleCount > 1;

            var additional = camera.GetUniversalAdditionalCameraData();
            if (additional != null)
            {
                // Strict anti-blur rule: never allow TAA ghosting behind stern wakes or dark masts.
                if (profile == null || profile.EnforceTemporalAaOff)
                {
                    if (profile != null && profile.UseFxaaFallback && profile.MsaaSampleCount <= 1)
                    {
                        additional.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                        additional.antialiasingQuality = AntialiasingQuality.High;
                    }
                    else
                    {
                        additional.antialiasing = AntialiasingMode.None;
                    }
                }

                // Disable post-processing on cameras without explicit subtle HDR glow budgets.
                additional.renderPostProcessing = profile != null && profile.EnableHdr && profile.MaxAllowedBloomIntensity > 0f;
                additional.stopNaN = true;
                additional.dithering = false;
            }
        }

        private static int NormalizeMsaa(int requested)
        {
            if (requested >= 4) return 4;
            if (requested >= 2) return 2;
            return 1;
        }
    }
}
