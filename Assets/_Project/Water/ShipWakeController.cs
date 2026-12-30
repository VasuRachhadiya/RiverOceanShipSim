using ShipSim.Core;
using UnityEngine;

namespace ShipSim.Water
{
    /// <summary>
    /// Direction state fed into <see cref="ShipWakeController"/> without creating a circular
    /// dependency between Water and Vessels assemblies.
    /// </summary>
    public readonly struct WakeDriveState
    {
        public readonly Vector3 VesselWorldPosition;
        public readonly Vector3 VesselForward;
        public readonly Vector3 VesselRight;
        public readonly float SignedThrottleNormalized; // -1 Full Astern .. 0 Neutral .. +1 Full Ahead
        public readonly float RudderAngleNormalized;    // -1 Port .. +1 Starboard
        public readonly float ForwardSpeedMps;          // + Ahead, - Astern
        public readonly float BowSprayThresholdMps;
        public readonly float VesselBeamMeters;
        public readonly float SternOffsetLocalZ;        // Negative (aft of pivot)
        public readonly float BowOffsetLocalZ;          // Positive (forward of pivot)
        public readonly float TurbulenceScale;

        public WakeDriveState(
            Vector3 pos,
            Vector3 forward,
            Vector3 right,
            float signedThrottle,
            float rudderNorm,
            float forwardSpeedMps,
            float sprayThresholdMps,
            float beamMeters,
            float sternOffsetZ,
            float bowOffsetZ,
            float turbulenceScale)
        {
            VesselWorldPosition = pos;
            VesselForward = forward;
            VesselRight = right;
            SignedThrottleNormalized = signedThrottle;
            RudderAngleNormalized = rudderNorm;
            ForwardSpeedMps = forwardSpeedMps;
            BowSprayThresholdMps = sprayThresholdMps;
            VesselBeamMeters = beamMeters;
            SternOffsetLocalZ = sternOffsetZ;
            BowOffsetLocalZ = bowOffsetZ;
            TurbulenceScale = turbulenceScale;
        }
    }

    /// <summary>
    /// Pure simulation output describing active wake direction & intensity (also exposed for unit testing & audio).
    /// </summary>
    public readonly struct WakeEmissionSnapshot
    {
        public readonly Vector3 WashFlowWorldDirection;
        public readonly Vector3 EmissionWorldOrigin;
        public readonly float PropellerBoilIntensity;
        public readonly float KelvinArmIntensity;
        public readonly float BowSprayIntensity;
        public readonly bool IsReversingWash;

        public WakeEmissionSnapshot(
            Vector3 washDir,
            Vector3 origin,
            float boil,
            float kelvin,
            float bowSpray,
            bool reversing)
        {
            WashFlowWorldDirection = washDir;
            EmissionWorldOrigin = origin;
            PropellerBoilIntensity = boil;
            KelvinArmIntensity = kelvin;
            BowSprayIntensity = bowSpray;
            IsReversingWash = reversing;
        }
    }

    /// <summary>
    /// Spawns dynamic stern propeller boil, trailing Kelvin V-wake arms (~19.47° half-angle),
    /// reverse prop-wash redirection around hull sides, and pooled directional bow spray particles.
    /// </summary>
    public sealed class ShipWakeController : MonoBehaviour
    {
        // Classic Kelvin wake half-angle: arcsin(1/3) ≈ 19.47°
        public const float KelvinHalfAngleRadians = 0.3398369f;

        [Header("Materials & Particle VFX")]
        [SerializeField] private Material wakeRibbonMaterial = null;
        [SerializeField] private ParticleSystem sternBoilParticles = null;
        [SerializeField] private ParticleSystem bowSprayPortParticles = null;
        [SerializeField] private ParticleSystem bowSprayStarboardParticles = null;

        [Header("Tuning")]
        [SerializeField] private float emitIntervalSeconds = 0.12f;
        [SerializeField] private float baseLifetimeSeconds = 5.5f;
        [SerializeField] private float verticalOffsetMeters = 0.04f;

        private WakeRibbonMesh _sternRibbon;
        private WakeRibbonMesh _portKelvinRibbon;
        private WakeRibbonMesh _starboardKelvinRibbon;

        private GameObject _sternMeshObj;
        private GameObject _portMeshObj;
        private GameObject _starboardMeshObj;

        private IWaterSurfaceProvider _waterProvider;
        private float _emitTimer;
        private int _maxSegments = 80;
        private int _maxSplashParticles = 64;

        public WakeEmissionSnapshot LastSnapshot { get; private set; }
        public int ActiveSternPointCount => _sternRibbon != null ? _sternRibbon.PointCount : 0;

        private void Awake()
        {
            _sternRibbon = new WakeRibbonMesh("SternPropWash_Ribbon", _maxSegments);
            _portKelvinRibbon = new WakeRibbonMesh("KelvinWake_Port_Ribbon", _maxSegments);
            _starboardKelvinRibbon = new WakeRibbonMesh("KelvinWake_Starboard_Ribbon", _maxSegments);

            _sternMeshObj = CreateRibbonRenderer("SternPropWash", _sternRibbon.Mesh);
            _portMeshObj = CreateRibbonRenderer("KelvinPort", _portKelvinRibbon.Mesh);
            _starboardMeshObj = CreateRibbonRenderer("KelvinStarboard", _starboardKelvinRibbon.Mesh);

            if (ServiceRegistry.TryResolve<QualityManager>(out var qm))
            {
                qm.OnProfileApplied += ApplyQualityBudget;
                if (qm.ActiveProfile != null) ApplyQualityBudget(qm.ActiveProfile);
            }
        }

        public void SetWaterProvider(IWaterSurfaceProvider provider) => _waterProvider = provider;

        /// <summary>
        /// Pure calculation mapping throttle, rudder angle, and speed to physically accurate
        /// stern wash flow direction (aft in Ahead, deflected by rudder, flipped forward around hull in Astern).
        /// </summary>
        public static WakeEmissionSnapshot EvaluateEmission(in WakeDriveState state)
        {
            float absThrottle = Mathf.Abs(state.SignedThrottleNormalized);
            float absSpeed = Mathf.Abs(state.ForwardSpeedMps);
            bool reversing = state.SignedThrottleNormalized < -0.05f;

            // Deflect propeller jet oppositely to rudder turn angle (rudder right (+1) pushes water left (-X)).
            float deflect = -state.RudderAngleNormalized * 0.42f;
            float baseDirSign = reversing ? 1f : -1f; // Ahead -> pushes wash aft (-Forward); Astern -> pushes forward (+Forward)

            Vector3 washDir = new Vector3(
                state.VesselForward.x * baseDirSign + state.VesselRight.x * deflect,
                0f,
                state.VesselForward.z * baseDirSign + state.VesselRight.z * deflect);
            float washLenSq = washDir.x * washDir.x + washDir.z * washDir.z;
            if (washLenSq > 1e-5f)
            {
                float inv = 1f / Mathf.Sqrt(washLenSq);
                washDir = new Vector3(washDir.x * inv, 0f, washDir.z * inv);
            }

            Vector3 sternOrigin = new Vector3(
                state.VesselWorldPosition.x + state.VesselForward.x * state.SternOffsetLocalZ,
                state.VesselWorldPosition.y,
                state.VesselWorldPosition.z + state.VesselForward.z * state.SternOffsetLocalZ);

            float boilIntensity = Mathf.Clamp01((absThrottle * 0.85f + Mathf.Clamp01(absSpeed / 10f) * 0.35f) * state.TurbulenceScale * 0.7f);
            float kelvinIntensity = reversing ? 0f : Mathf.Clamp01((absSpeed - 0.8f) / 7.5f);
            float bowSpray = (!reversing && state.ForwardSpeedMps > state.BowSprayThresholdMps)
                ? Mathf.Clamp01((state.ForwardSpeedMps - state.BowSprayThresholdMps) / 8.0f)
                : 0f;

            return new WakeEmissionSnapshot(washDir, sternOrigin, boilIntensity, kelvinIntensity, bowSpray, reversing);
        }

        public void TickWake(in WakeDriveState state, float deltaTime)
        {
            if (_waterProvider == null)
            {
                ServiceRegistry.TryResolve(out _waterProvider);
            }

            WakeEmissionSnapshot snap = EvaluateEmission(state);
            LastSnapshot = snap;

            _emitTimer += deltaTime;
            if (_emitTimer >= emitIntervalSeconds)
            {
                _emitTimer = 0f;
                EmitRibbonSamples(state, snap);
            }

            float expansion = 0.55f + state.TurbulenceScale * 0.38f;
            _sternRibbon?.StepAndRebuildMesh(deltaTime, _waterProvider, verticalOffsetMeters, expansion);
            _portKelvinRibbon?.StepAndRebuildMesh(deltaTime, _waterProvider, verticalOffsetMeters * 0.85f, expansion * 0.45f);
            _starboardKelvinRibbon?.StepAndRebuildMesh(deltaTime, _waterProvider, verticalOffsetMeters * 0.85f, expansion * 0.45f);

            UpdateParticlePool(sternBoilParticles, snap.PropellerBoilIntensity, snap.EmissionWorldOrigin, snap.WashFlowWorldDirection);

            Vector3 bowPos = new Vector3(
                state.VesselWorldPosition.x + state.VesselForward.x * state.BowOffsetLocalZ,
                state.VesselWorldPosition.y,
                state.VesselWorldPosition.z + state.VesselForward.z * state.BowOffsetLocalZ);

            Vector3 portSprayDir = new Vector3(-state.VesselRight.x - state.VesselForward.x * 0.25f, 0.35f, -state.VesselRight.z - state.VesselForward.z * 0.25f);
            Vector3 stbdSprayDir = new Vector3(state.VesselRight.x - state.VesselForward.x * 0.25f, 0.35f, state.VesselRight.z - state.VesselForward.z * 0.25f);

            UpdateParticlePool(bowSprayPortParticles, snap.BowSprayIntensity, bowPos, portSprayDir);
            UpdateParticlePool(bowSprayStarboardParticles, snap.BowSprayIntensity, bowPos, stbdSprayDir);
        }

        private void EmitRibbonSamples(in WakeDriveState state, in WakeEmissionSnapshot snap)
        {
            float surfaceY = _waterProvider != null
                ? _waterProvider.SampleSurface(snap.EmissionWorldOrigin).Height + verticalOffsetMeters
                : verticalOffsetMeters;

            if (snap.PropellerBoilIntensity > 0.04f)
            {
                Vector3 boilPos = new Vector3(snap.EmissionWorldOrigin.x, surfaceY, snap.EmissionWorldOrigin.z);
                float boilHalfWidth = state.VesselBeamMeters * (snap.IsReversingWash ? 0.62f : 0.42f);
                _sternRibbon.EmitPoint(
                    boilPos,
                    state.VesselRight,
                    boilHalfWidth,
                    snap.PropellerBoilIntensity,
                    baseLifetimeSeconds * (snap.IsReversingWash ? 0.65f : 1.0f));
            }

            if (snap.KelvinArmIntensity > 0.05f)
            {
                float halfBeam = state.VesselBeamMeters * 0.48f;
                Vector3 portOrigin = new Vector3(
                    snap.EmissionWorldOrigin.x - state.VesselRight.x * halfBeam,
                    surfaceY,
                    snap.EmissionWorldOrigin.z - state.VesselRight.z * halfBeam);
                Vector3 stbdOrigin = new Vector3(
                    snap.EmissionWorldOrigin.x + state.VesselRight.x * halfBeam,
                    surfaceY,
                    snap.EmissionWorldOrigin.z + state.VesselRight.z * halfBeam);

                // Perpendicular to aft-left (-sin, -cos) is (cos, -sin) = RotateY(+θ); aft-right is RotateY(-θ).
                Vector3 portLat = RotateY(state.VesselRight, KelvinHalfAngleRadians);
                Vector3 stbdLat = RotateY(state.VesselRight, -KelvinHalfAngleRadians);

                float armWidth = Mathf.Clamp(state.VesselBeamMeters * 0.16f, 0.35f, 1.8f);
                _portKelvinRibbon.EmitPoint(portOrigin, portLat, armWidth, snap.KelvinArmIntensity, baseLifetimeSeconds * 1.15f);
                _starboardKelvinRibbon.EmitPoint(stbdOrigin, stbdLat, armWidth, snap.KelvinArmIntensity, baseLifetimeSeconds * 1.15f);
            }
        }

        private void UpdateParticlePool(ParticleSystem ps, float intensity, Vector3 pos, Vector3 dir)
        {
            if (ps == null) return;
            var main = ps.main;
            main.maxParticles = _maxSplashParticles;
            var emission = ps.emission;
            emission.enabled = intensity > 0.04f;
            emission.rateOverTime = intensity * (_maxSplashParticles * 0.6f);

            var t = ps.transform;
            t.position = pos;
            if (dir.x * dir.x + dir.y * dir.y + dir.z * dir.z > 1e-4f)
            {
                t.forward = dir;
            }
        }

        private GameObject CreateRibbonRenderer(string childName, Mesh targetMesh)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(null, false); // World-space vertices stay anchored as vessel moves.
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = targetMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = wakeRibbonMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sortingOrder = 2910;
            return go;
        }

        private void ApplyQualityBudget(GraphicsTierProfileSO profile)
        {
            if (profile == null) return;
            _maxSegments = profile.MaxWakeSegments;
            _maxSplashParticles = profile.MaxSplashParticles;
            _sternRibbon?.SetMaxSegments(_maxSegments);
            _portKelvinRibbon?.SetMaxSegments(Mathf.Max(16, _maxSegments * 3 / 4));
            _starboardKelvinRibbon?.SetMaxSegments(Mathf.Max(16, _maxSegments * 3 / 4));
        }

        private static Vector3 RotateY(Vector3 v, float radians)
        {
            float c = Mathf.Cos(radians);
            float s = Mathf.Sin(radians);
            return new Vector3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c);
        }

        private void OnDestroy()
        {
            if (ServiceRegistry.TryResolve<QualityManager>(out var qm))
            {
                qm.OnProfileApplied -= ApplyQualityBudget;
            }
            if (_sternMeshObj != null) Destroy(_sternMeshObj);
            if (_portMeshObj != null) Destroy(_portMeshObj);
            if (_starboardMeshObj != null) Destroy(_starboardMeshObj);
        }
    }
}
