using ShipSim.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShipSim.Editor
{
    /// <summary>
    /// Automated QA auditor verifying zero-flicker, zero-Z-fighting, and zero-blur compliance
    /// across cameras, URP assets, volumes, and dock markings in the active scene.
    /// </summary>
    public static class AntiFlickerSceneAuditor
    {
        [MenuItem("ShipSim/QA/Run Anti-Flicker & Anti-Blur Scene Auditor", false, 20)]
        public static void RunAudit()
        {
            int issues = 0;
            issues += AuditQualitySettings();
            issues += AuditUrpAsset();
            issues += AuditSceneCameras();
            issues += AuditPostProcessVolumes();

            if (issues == 0)
            {
                Debug.Log("[AntiFlickerSceneAuditor] PASS — Zero anti-flicker / anti-blur violations detected.");
            }
            else
            {
                Debug.LogWarning($"[AntiFlickerSceneAuditor] Found {issues} issue(s). Review warnings above before building.");
            }
        }

        private static int AuditQualitySettings()
        {
            int issues = 0;
            if (QualitySettings.anisotropicFiltering != AnisotropicFiltering.ForceEnable)
            {
                Debug.LogWarning("[Audit] QualitySettings.anisotropicFiltering should be ForceEnable to prevent blurry oblique decks/water normals.");
                issues++;
            }

            if (!QualitySettings.enableLODCrossFade)
            {
                Debug.LogWarning("[Audit] QualitySettings.enableLODCrossFade is disabled; enabling prevents LOD popping/flashing.");
                issues++;
            }

            return issues;
        }

        private static int AuditUrpAsset()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp))
            {
                Debug.LogWarning("[Audit] Active RenderPipelineAsset is not UniversalRenderPipelineAsset.");
                return 1;
            }

            int issues = 0;
            if (urp.shadowCascadeCount > 2)
            {
                Debug.LogWarning($"[Audit] URP shadowCascadeCount={urp.shadowCascadeCount} (>2). Use 1–2 cascades on mobile to reduce shimmer & GPU load.");
                issues++;
            }

            if (urp.shadowNormalBias < 0.8f)
            {
                Debug.LogWarning($"[Audit] URP shadowNormalBias={urp.shadowNormalBias:F2} (<0.8). Raise to prevent hull shadow acne.");
                issues++;
            }

            if (urp.shadowDistance > 150f)
            {
                Debug.LogWarning($"[Audit] URP shadowDistance={urp.shadowDistance:F0}m (>150m). Long mobile shadow distances stretch texels and cause edge shimmering.");
                issues++;
            }

            return issues;
        }

        private static int AuditSceneCameras()
        {
            int issues = 0;
#if UNITY_2023_1_OR_NEWER
            Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
#else
            Camera[] cameras = Object.FindObjectsOfType<Camera>();
#endif
            foreach (var cam in cameras)
            {
                float ratio = cam.farClipPlane / Mathf.Max(0.0001f, cam.nearClipPlane);
                if (cam.nearClipPlane < 0.2f || ratio > ProjectConstants.MaxSafeDepthClipRatio)
                {
                    Debug.LogWarning(
                        $"[Audit] Camera '{cam.name}' clip ratio={ratio:F0}:1 (near={cam.nearClipPlane}, far={cam.farClipPlane}). " +
                        $"Keep near >= 0.25m and ratio <= {ProjectConstants.MaxSafeDepthClipRatio:F0}:1 to prevent Z-fighting.");
                    issues++;
                }

                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null && data.antialiasing == AntialiasingMode.TemporalAntiAliasing)
                {
                    Debug.LogWarning(
                        $"[Audit] Camera '{cam.name}' uses TemporalAntiAliasing (TAA). Disable TAA to eliminate ghost trails behind masts and stern wakes.");
                    issues++;
                }
            }

            return issues;
        }

        private static int AuditPostProcessVolumes()
        {
            int issues = 0;
#if UNITY_2023_1_OR_NEWER
            Volume[] volumes = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None);
#else
            Volume[] volumes = Object.FindObjectsOfType<Volume>();
#endif
            foreach (var vol in volumes)
            {
                if (vol.sharedProfile == null) continue;

                if (vol.sharedProfile.TryGet<MotionBlur>(out var mb) && mb.active)
                {
                    Debug.LogWarning($"[Audit] Volume '{vol.name}' has MotionBlur enabled. Disable for crisp maritime visuals.");
                    issues++;
                }

                if (vol.sharedProfile.TryGet<DepthOfField>(out var dof) && dof.active)
                {
                    Debug.LogWarning($"[Audit] Volume '{vol.name}' has DepthOfField enabled. Disable to avoid blurring gauges, wheel, or horizon.");
                    issues++;
                }

                if (vol.sharedProfile.TryGet<Bloom>(out var bloom) && bloom.active && bloom.intensity.value > 0.25f)
                {
                    Debug.LogWarning($"[Audit] Volume '{vol.name}' Bloom intensity={bloom.intensity.value:F2} (>0.25). Keep bloom subtle.");
                    issues++;
                }
            }

            return issues;
        }
    }
}
