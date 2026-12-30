using ShipSim.Core;
using ShipSim.Water;
using UnityEngine;

namespace ShipSim.Vessels
{
    /// <summary>
    /// Thin vessel orchestrator coordinating <see cref="BuoyancyHull"/>,
    /// <see cref="ShipPropulsionController"/>, <see cref="ShipHelmController"/>,
    /// wake emission, and live telemetry snapshots. Zero monolithic UI/economy logic.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ShipController : MonoBehaviour
    {
        [Header("Vessel Configuration")]
        [SerializeField] private ShipSpecSO spec = null;
        [SerializeField] private ShipWakeController wakeController = null;
        [SerializeField] private Transform helmWheelMeshTransform = null;

        private Rigidbody _body;
        private BuoyancyHull _buoyancy;
        private ShipPropulsionController _propulsion;
        private ShipHelmController _helm;
        private IWaterSurfaceProvider _waterProvider;

        private ShipInputFrame _pendingInput = ShipInputFrame.Neutral;
        private float _comfortNormalized = 1f;
        private float _hullIntegrityNormalized = 1f;
        private bool _navLightsOn;
        private bool _spotlightsOn;
        private bool _hornActive;

        public ShipSpecSO Spec => spec;
        public Rigidbody Body => _body;
        public ShipPropulsionController Propulsion => _propulsion;
        public ShipHelmController Helm => _helm;
        public ShipTelemetrySnapshot Telemetry { get; private set; }

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            if (spec != null)
            {
                Initialize(spec, _waterProvider);
            }
        }

        public void Initialize(ShipSpecSO shipSpec, IWaterSurfaceProvider waterProvider = null)
        {
            spec = shipSpec;
            _waterProvider = waterProvider;
            if (_body == null) _body = GetComponent<Rigidbody>();

            _body.mass = Mathf.Max(500f, spec.MassKg);
            _body.useGravity = true;
            _body.drag = 0f;         // Controlled accurately by BuoyancyHull hydrodynamic drag.
            _body.angularDrag = 0f;
            _body.interpolation = RigidbodyInterpolation.Interpolate;

            _buoyancy = new BuoyancyHull(spec);
            _propulsion = new ShipPropulsionController(spec);
            _helm = new ShipHelmController(spec);

            if (wakeController != null && _waterProvider != null)
            {
                wakeController.SetWaterProvider(_waterProvider);
            }
        }

        public void SetWaterProvider(IWaterSurfaceProvider provider)
        {
            _waterProvider = provider;
            wakeController?.SetWaterProvider(provider);
        }

        public void ApplyInput(in ShipInputFrame input)
        {
            _pendingInput = input;
            if (input.ToggleNavLightsPressed) _navLightsOn = !_navLightsOn;
            if (input.ToggleSpotlightsPressed) _spotlightsOn = !_spotlightsOn;
            _hornActive = input.HornHeld;
        }

        public void SetDockZoneAvailability(bool insideValidDock)
        {
            _propulsion?.SetDockZoneState(insideValidDock);
        }

        public void RegisterCollisionImpact(float impactSeverityNormalized)
        {
            float dmg = Mathf.Clamp01(impactSeverityNormalized);
            _hullIntegrityNormalized = Mathf.Clamp01(_hullIntegrityNormalized - dmg * 0.2f);
            _comfortNormalized = Mathf.Clamp01(_comfortNormalized - dmg * 0.25f);
        }

        public void RefillFuelAndRepair()
        {
            _propulsion?.SetFuelNormalized(1f);
            _hullIntegrityNormalized = 1f;
        }

        private void FixedUpdate()
        {
            StepPhysics(Time.fixedDeltaTime);
        }

        public void StepPhysics(float fixedDeltaTime)
        {
            if (spec == null || _body == null || _buoyancy == null) return;
            if (_waterProvider == null) ServiceRegistry.TryResolve(out _waterProvider);

            Vector3 wind = _waterProvider != null ? _waterProvider.ActiveWindVector : new Vector3(0f, 0f, 0f);

            _buoyancy.Step(_body, _waterProvider, fixedDeltaTime, _propulsion.IsMoored);
            _propulsion.Step(_body, _pendingInput, wind, _buoyancy.AverageCurrentVelocity, fixedDeltaTime);
            _helm.Step(
                _body,
                _pendingInput.Steering,
                _propulsion.SpoolThrottleNormalized,
                _buoyancy.LastWaveSlamImpulse,
                fixedDeltaTime,
                _propulsion.IsMoored);

            // Consume one-shot toggle buttons after physics processes them.
            _pendingInput.ToggleMoorPressed = false;
            _pendingInput.ToggleAnchorPressed = false;
            _pendingInput.ToggleNavLightsPressed = false;
            _pendingInput.ToggleSpotlightsPressed = false;

            // Update passenger comfort smoothly (gentle penalty for heavy wave slams)
            if (_buoyancy.LastWaveSlamImpulse > 1.5f)
            {
                _comfortNormalized = Mathf.Clamp01(_comfortNormalized - fixedDeltaTime * 0.03f * spec.ComfortRollSensitivity);
            }

            // Animate 3D cockpit/deck steering wheel identically to HUD wheel
            if (helmWheelMeshTransform != null)
            {
                helmWheelMeshTransform.localRotation = Quaternion.Euler(0f, 0f, _helm.WheelVisualAngleZDegrees);
            }

            // Drive dynamic stern wake, Kelvin arms, and bow spray
            Vector3 flatVel = new Vector3(_body.velocity.x, 0f, _body.velocity.z);
            float forwardSpeed = Vector3.Dot(flatVel, transform.forward);
            if (wakeController != null)
            {
                var driveState = new WakeDriveState(
                    _body.position,
                    transform.forward,
                    transform.right,
                    _propulsion.SpoolThrottleNormalized,
                    _helm.RudderNormalized,
                    forwardSpeed,
                    3.2f,
                    spec.BeamMeters,
                    spec.SternWakeEmitOffsetZ,
                    spec.BowSprayEmitOffsetZ,
                    spec.WakeTurbulenceScale);
                wakeController.TickWake(driveState, fixedDeltaTime);
            }

            float headingDeg = Mathf.Repeat(transform.eulerAngles.y, 360f);
            Telemetry = new ShipTelemetrySnapshot(
                flatVel.magnitude * ProjectConstants.MetersPerSecondToKnots,
                forwardSpeed,
                headingDeg,
                _buoyancy.AverageWaterDepthMeters,
                _helm.RudderAngleDegrees,
                _helm.WheelVisualAngleZDegrees,
                _propulsion.SpoolThrottleNormalized,
                _propulsion.ActiveTelegraph,
                _propulsion.FuelNormalized,
                _hullIntegrityNormalized,
                _comfortNormalized,
                _propulsion.WindRelativeAngleDegrees,
                _propulsion.SailEfficiency,
                _helm.LastWaveKickbackImpulse,
                _propulsion.AnchorDeployed,
                _propulsion.IsMoored,
                _propulsion.InsideValidDockZone,
                _navLightsOn,
                _spotlightsOn,
                _hornActive);
        }
    }
}
