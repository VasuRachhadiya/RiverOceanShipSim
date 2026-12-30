using ShipSim.Core;
using UnityEngine;

namespace ShipSim.Water
{
    /// <summary>
    /// Deterministic multi-directional Gerstner wave solver shared identically between
    /// CPU multi-point hull buoyancy and the MobileRealisticWater URP shader.
    /// Zero heap allocations per sample.
    /// </summary>
    public sealed class OceanWaveSolver
    {
        public const int MaxSupportedWaves = 8;
        private const float Gravity = 9.81f;

        private readonly WaterEnvironmentProfileSO _profile;
        private readonly Vector4[] _gpuDirAmp = new Vector4[MaxSupportedWaves];
        private readonly Vector4[] _gpuParams = new Vector4[MaxSupportedWaves];

        private int _activeWaveCount = 4;
        private float _seaStateMultiplier = 1f;
        private float _baseWaterLevelY;

        private static readonly int WaveDirAmpId = Shader.PropertyToID("_WaveDirAmp");
        private static readonly int WaveParamsId = Shader.PropertyToID("_WaveParams");
        private static readonly int WaveCountId = Shader.PropertyToID("_WaveCount");
        private static readonly int WaterTimeId = Shader.PropertyToID("_ShipSimWaterTime");
        private static readonly int SeaStateMultId = Shader.PropertyToID("_SeaStateMultiplier");
        private static readonly int WaterLevelYId = Shader.PropertyToID("_BaseWaterLevelY");

        public int ActiveWaveCount => _activeWaveCount;
        public float SeaStateMultiplier => _seaStateMultiplier;

        public OceanWaveSolver(WaterEnvironmentProfileSO profile, float baseWaterLevelY = 0f)
        {
            _profile = profile;
            _baseWaterLevelY = baseWaterLevelY;
            SetSeaState(SeaStatePreset.Breezy);
            SetQualityWaveCount(profile != null && profile.Waves != null ? profile.Waves.Length : 4);
        }

        public void SetBaseWaterLevel(float levelY) => _baseWaterLevelY = levelY;

        public void SetSeaState(SeaStatePreset preset)
        {
            _seaStateMultiplier = _profile != null ? _profile.GetSeaStateMultiplier(preset) : 1f;
            RebuildGpuBuffers();
        }

        public void SetQualityWaveCount(int waveCount)
        {
            int available = _profile != null && _profile.Waves != null ? _profile.Waves.Length : 0;
            _activeWaveCount = Mathf.Clamp(waveCount, 0, System.Math.Min(available, MaxSupportedWaves));
            RebuildGpuBuffers();
        }

        public void PushShaderGlobals(float waterTimeSeconds)
        {
            Shader.SetGlobalFloat(WaterTimeId, waterTimeSeconds);
            Shader.SetGlobalInt(WaveCountId, _activeWaveCount);
            Shader.SetGlobalFloat(SeaStateMultId, _seaStateMultiplier);
            Shader.SetGlobalFloat(WaterLevelYId, _baseWaterLevelY);
            Shader.SetGlobalVectorArray(WaveDirAmpId, _gpuDirAmp);
            Shader.SetGlobalVectorArray(WaveParamsId, _gpuParams);
        }

        /// <summary>
        /// Evaluates Gerstner surface elevation, analytical normal, and crest foam factor at (worldX, worldZ).
        /// </summary>
        public void Sample(float worldX, float worldZ, float waterTime, out float height, out Vector3 normal, out float crestFoam)
        {
            float sumY = _baseWaterLevelY;
            float tangentX = 1f, tangentY = 0f, tangentZ = 0f;
            float binormalX = 0f, binormalY = 0f, binormalZ = 1f;
            float maxCrest = 0f;

            for (int i = 0; i < _activeWaveCount; i++)
            {
                Vector4 da = _gpuDirAmp[i];   // xy = normalized dir, z = effective amp, w = steepness
                Vector4 pr = _gpuParams[i];   // x = k (wavenumber), y = omega (rad/s), z = wavelength, w = spare

                float dx = da.x;
                float dz = da.y;
                float amp = da.z;
                float steepness = da.w;
                float k = pr.x;
                float omega = pr.y;

                // Keep Q * k * A <= 0.9 to prevent Gerstner loop self-intersections.
                float q = (k * amp > 0.0001f) ? Mathf.Min(steepness, 0.9f / Mathf.Max(1, _activeWaveCount)) / (k * amp) : 0f;

                float phase = k * (dx * worldX + dz * worldZ) - omega * waterTime;
                float sinP = Mathf.Sin(phase);
                float cosP = Mathf.Cos(phase);

                float qa = q * amp;
                float wa = k * amp;

                sumY += amp * sinP;
                maxCrest = Mathf.Max(maxCrest, Mathf.Clamp01((sinP - 0.55f) / 0.45f) * Mathf.Clamp01(amp * 1.6f));

                // Partial derivatives wrt x and z matching vertex displacement in MobileRealisticWater.shader
                tangentX -= q * dx * dx * wa * sinP;
                tangentY += dx * wa * cosP;
                tangentZ -= q * dx * dz * wa * sinP;

                binormalX -= q * dx * dz * wa * sinP;
                binormalY += dz * wa * cosP;
                binormalZ -= q * dz * dz * wa * sinP;
            }

            height = sumY;

            // Cross(binormal, tangent) points UP (+Y) in Unity's left-handed Y-up frame.
            float nx = binormalY * tangentZ - binormalZ * tangentY;
            float ny = binormalZ * tangentX - binormalX * tangentZ;
            float nz = binormalX * tangentY - binormalY * tangentX;
            float lenSq = nx * nx + ny * ny + nz * nz;
            if (lenSq > 1e-6f)
            {
                float invLen = 1f / Mathf.Sqrt(lenSq);
                normal = new Vector3(nx * invLen, ny * invLen, nz * invLen);
            }
            else
            {
                normal = new Vector3(0f, 1f, 0f);
            }

            crestFoam = Mathf.Clamp01(maxCrest);
        }

        private void RebuildGpuBuffers()
        {
            for (int i = 0; i < MaxSupportedWaves; i++)
            {
                if (_profile == null || _profile.Waves == null || i >= _profile.Waves.Length)
                {
                    _gpuDirAmp[i] = new Vector4(1f, 0f, 0f, 0f);
                    _gpuParams[i] = new Vector4(1f, 1f, 10f, 0f);
                    continue;
                }

                var w = _profile.Waves[i];
                Vector2 dir = w.Direction.sqrMagnitude > 0.0001f ? w.Direction.normalized : Vector2.right;
                float amp = Mathf.Max(0.001f, w.Amplitude * _seaStateMultiplier);
                float wavelength = Mathf.Max(1.0f, w.Wavelength);
                float k = (2f * Mathf.PI) / wavelength;
                float omega = Mathf.Sqrt(Gravity * k) * Mathf.Max(0.2f, w.SpeedScale);

                _gpuDirAmp[i] = new Vector4(dir.x, dir.y, amp, Mathf.Clamp(w.Steepness, 0f, 0.85f));
                _gpuParams[i] = new Vector4(k, omega, wavelength, 0f);
            }
        }
    }
}
