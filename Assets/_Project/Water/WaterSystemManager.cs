using ShipSim.Core;
using UnityEngine;

namespace ShipSim.Water
{
    /// <summary>
    /// Unified dual-environment water provider blending spline-driven river currents
    /// with multi-directional Gerstner ocean waves. Registers itself in <see cref="ServiceRegistry"/>.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class WaterSystemManager : MonoBehaviour, IWaterSurfaceProvider
    {
        [Header("Environment Profiles")]
        [SerializeField] private WaterEnvironmentProfileSO oceanProfile = null;
        [SerializeField] private WaterEnvironmentProfileSO riverProfile = null;
        [SerializeField] private RiverFlowField riverFlowField = null;

        [Header("Default Atmospheric Conditions")]
        [SerializeField] private SeaStatePreset initialSeaState = SeaStatePreset.Breezy;
        [SerializeField] private Vector3 windVectorMps = new Vector3(4.5f, 0f, 3.0f);
        [SerializeField] private float oceanSurfaceLevelY = 0f;
        [SerializeField] private float oceanDefaultDepthMeters = 28f;

        private OceanWaveSolver _oceanSolver;
        private OceanWaveSolver _riverRippleSolver;
        private SeaStatePreset _activeSeaState;
        private float _waterTime;

        public SeaStatePreset ActiveSeaState => _activeSeaState;
        public Vector3 ActiveWindVector => windVectorMps;
        public float WaterTime => _waterTime;
        public WaterEnvironmentProfileSO OceanProfile => oceanProfile;
        public WaterEnvironmentProfileSO RiverProfile => riverProfile;

        private void Awake()
        {
            Initialize(oceanProfile, riverProfile, riverFlowField, initialSeaState);
            ServiceRegistry.Register<IWaterSurfaceProvider>(this);
            ServiceRegistry.Register(this);

            if (ServiceRegistry.TryResolve<QualityManager>(out var qm))
            {
                qm.OnProfileApplied += HandleQualityChanged;
                if (qm.ActiveProfile != null)
                {
                    HandleQualityChanged(qm.ActiveProfile);
                }
            }
        }

        public void Initialize(
            WaterEnvironmentProfileSO ocean,
            WaterEnvironmentProfileSO river,
            RiverFlowField flowField,
            SeaStatePreset seaState)
        {
            oceanProfile = ocean;
            riverProfile = river;
            riverFlowField = flowField;
            _oceanSolver = new OceanWaveSolver(oceanProfile, oceanSurfaceLevelY);
            _riverRippleSolver = new OceanWaveSolver(
                riverProfile,
                flowField != null ? flowField.RiverSurfaceLevelY : oceanSurfaceLevelY);
            SetSeaState(seaState);
        }

        private void Update()
        {
            AdvanceSimulation(Time.deltaTime);
            _oceanSolver?.PushShaderGlobals(_waterTime);
        }

        public void AdvanceSimulation(float deltaTime)
        {
            _waterTime += Mathf.Max(0f, deltaTime);
        }

        public void SetSeaState(SeaStatePreset preset)
        {
            _activeSeaState = preset;
            _oceanSolver?.SetSeaState(preset);
            // River ripples stay milder than open ocean swells.
            _riverRippleSolver?.SetSeaState(preset == SeaStatePreset.Stormy ? SeaStatePreset.Breezy : SeaStatePreset.Calm);
        }

        public void SetWindVector(Vector3 windMps)
        {
            windVectorMps = windMps;
        }

        public WaterSurfaceSample SampleSurface(Vector3 worldPosition)
        {
            float oceanH = oceanSurfaceLevelY;
            Vector3 oceanN = new Vector3(0f, 1f, 0f);
            float oceanFoam = 0f;
            _oceanSolver?.Sample(worldPosition.x, worldPosition.z, _waterTime, out oceanH, out oceanN, out oceanFoam);

            if (riverFlowField != null &&
                riverFlowField.TrySample(worldPosition, out Vector3 current, out float riverWeight, out float riverDepth))
            {
                float riverH = riverFlowField.RiverSurfaceLevelY;
                Vector3 riverN = new Vector3(0f, 1f, 0f);
                float riverFoam = 0f;
                _riverRippleSolver?.Sample(worldPosition.x, worldPosition.z, _waterTime, out riverH, out riverN, out riverFoam);

                if (riverWeight >= 0.99f)
                {
                    return new WaterSurfaceSample(riverH, riverN, current, riverFoam * 0.4f, riverDepth, WaterDomain.River);
                }

                float h = Mathf.Lerp(oceanH, riverH, riverWeight);
                Vector3 n = Vector3.Normalize(Vector3.Lerp(oceanN, riverN, riverWeight));
                float f = Mathf.Lerp(oceanFoam, riverFoam * 0.4f, riverWeight);
                float d = Mathf.Lerp(oceanDefaultDepthMeters, riverDepth, riverWeight);
                return new WaterSurfaceSample(h, n, current * riverWeight, f, d, WaterDomain.EstuaryTransition);
            }

            return new WaterSurfaceSample(oceanH, oceanN, new Vector3(0f, 0f, 0f), oceanFoam, oceanDefaultDepthMeters, WaterDomain.Ocean);
        }

        public Vector3 SampleCurrentVelocity(Vector3 worldPosition)
        {
            if (riverFlowField != null &&
                riverFlowField.TrySample(worldPosition, out Vector3 current, out float riverWeight, out _))
            {
                return current * riverWeight;
            }
            return new Vector3(0f, 0f, 0f);
        }

        private void HandleQualityChanged(GraphicsTierProfileSO profile)
        {
            if (profile == null) return;
            _oceanSolver?.SetQualityWaveCount(profile.GerstnerWaveCount);
            _riverRippleSolver?.SetQualityWaveCount(System.Math.Min(3, profile.GerstnerWaveCount));

            if (profile.EnableDepthTextureForWater)
            {
                Shader.EnableKeyword("_SHIPSIM_USE_DEPTH_TEX");
            }
            else
            {
                Shader.DisableKeyword("_SHIPSIM_USE_DEPTH_TEX");
            }
        }

        private void OnDestroy()
        {
            if (ServiceRegistry.TryResolve<QualityManager>(out var qm))
            {
                qm.OnProfileApplied -= HandleQualityChanged;
            }
            ServiceRegistry.Unregister<IWaterSurfaceProvider>(this);
            ServiceRegistry.Unregister(this);
        }
    }
}
