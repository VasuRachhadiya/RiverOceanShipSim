using ShipSim.Core;
using UnityEngine;

namespace ShipSim.Vessels
{
    /// <summary>
    /// Handles authentic marine propulsion: telegraph notches, continuous throttle spool inertia,
    /// reverse thrust, prop walk, bow/stern lateral thrusters, sail/wind propulsion, anchor hold,
    /// and strict mooring/parking clamping (allowed ONLY inside berth below 2.0 knots).
    /// </summary>
    public sealed class ShipPropulsionController
    {
        private readonly ShipSpecSO _spec;

        public float SpoolThrottleNormalized { get; private set; } // -1 Astern .. 0 Neutral .. +1 Ahead
        public TelegraphNotch ActiveTelegraph { get; private set; } = TelegraphNotch.StopNeutral;
        public float FuelNormalized { get; private set; } = 1f;
        public bool AnchorDeployed { get; private set; }
        public bool IsMoored { get; private set; }
        public bool InsideValidDockZone { get; private set; }
        public Vector3 AnchorWorldPoint { get; private set; }
        public float WindRelativeAngleDegrees { get; private set; }
        public float SailEfficiency { get; private set; }
        public float RedlineSecondsAccumulated { get; private set; }

        public ShipPropulsionController(ShipSpecSO spec, float initialFuelNormalized = 1f)
        {
            _spec = spec;
            FuelNormalized = Mathf.Clamp01(initialFuelNormalized);
        }

        public void SetFuelNormalized(float value) => FuelNormalized = Mathf.Clamp01(value);
        public void SetDockZoneState(bool insideValidZone) => InsideValidDockZone = insideValidZone;

        public static float TelegraphToThrottle(TelegraphNotch notch)
        {
            switch (notch)
            {
                case TelegraphNotch.FullAstern: return -1.0f;
                case TelegraphNotch.HalfAstern: return -0.66f;
                case TelegraphNotch.SlowAstern: return -0.33f;
                case TelegraphNotch.StopNeutral: return 0.0f;
                case TelegraphNotch.DeadSlowAhead: return 0.22f;
                case TelegraphNotch.SlowAhead: return 0.45f;
                case TelegraphNotch.HalfAhead: return 0.72f;
                case TelegraphNotch.FullAhead: return 1.0f;
                default: return 0f;
            }
        }

        public bool TryToggleMooring(float currentSpeedKnots)
        {
            if (IsMoored)
            {
                IsMoored = false;
                return true;
            }

            // Strict maritime rule: mooring lines ONLY clamp inside valid dock zone below safe speed.
            if (!InsideValidDockZone || currentSpeedKnots > ProjectConstants.SafeDockingSpeedKnots)
            {
                return false;
            }

            IsMoored = true;
            AnchorDeployed = false;
            ActiveTelegraph = TelegraphNotch.StopNeutral;
            SpoolThrottleNormalized = 0f;
            return true;
        }

        public void ToggleAnchor(Vector3 currentWorldPosition)
        {
            if (IsMoored) return;
            AnchorDeployed = !AnchorDeployed;
            if (AnchorDeployed)
            {
                AnchorWorldPoint = new Vector3(currentWorldPosition.x, 0f, currentWorldPosition.z);
            }
        }

        public void Step(
            Rigidbody body,
            in ShipInputFrame input,
            Vector3 windVectorMps,
            Vector3 currentVelocityMps,
            float fixedDeltaTime)
        {
            if (body == null || _spec == null) return;

            float speedKnots = new Vector3(body.velocity.x, 0f, body.velocity.z).magnitude * ProjectConstants.MetersPerSecondToKnots;
            if (input.ToggleMoorPressed)
            {
                TryToggleMooring(speedKnots);
            }
            if (input.ToggleAnchorPressed)
            {
                ToggleAnchor(body.position);
            }

            if (IsMoored)
            {
                SpoolThrottleNormalized = 0f;
                ActiveTelegraph = TelegraphNotch.StopNeutral;
                return;
            }

            // Combine telegraph/throttle lever with optional brake damping
            float targetThrottle = Mathf.Clamp(input.Throttle, -1f, 1f);
            ActiveTelegraph = input.Telegraph;
            if (input.Brake > 0.01f && Mathf.Abs(targetThrottle) < 0.05f)
            {
                float forwardSpeed = Vector3.Dot(body.velocity, body.transform.forward);
                if (Mathf.Abs(forwardSpeed) > 0.15f)
                {
                    targetThrottle = -Mathf.Sign(forwardSpeed) * input.Brake * 0.65f;
                }
            }

            // Disable engine thrust if out of fuel (sail vessels still catch wind!)
            bool hasEngineFuel = FuelNormalized > 0.0001f;
            if (!hasEngineFuel && !_spec.IsSailingVessel)
            {
                targetThrottle = 0f;
            }

            float spoolRate = 1f / Mathf.Max(0.2f, _spec.ThrottleSpoolTimeSeconds);
            SpoolThrottleNormalized = MoveTowards(SpoolThrottleNormalized, targetThrottle, spoolRate * fixedDeltaTime);

            Transform t = body.transform;
            Vector3 flatForward = new Vector3(t.forward.x, 0f, t.forward.z).normalized;
            Vector3 flatRight = new Vector3(t.right.x, 0f, t.right.z).normalized;

            // Main engine propulsion (or optional auxiliary steam/magic assist on heritage sail ships)
            float throttleMag = Mathf.Abs(SpoolThrottleNormalized);
            if (throttleMag > 0.01f && hasEngineFuel)
            {
                float curveVal = _spec.EngineThrustCurve != null ? _spec.EngineThrustCurve.Evaluate(throttleMag) : throttleMag;
                float forceMag;
                if (_spec.IsSailingVessel)
                {
                    forceMag = input.AuxiliaryAssistEnabled && _spec.SupportsAuxiliaryParkingAssist
                        ? _spec.AuxiliaryAssistForceNewtons * curveVal
                        : 0f;
                }
                else
                {
                    forceMag = (SpoolThrottleNormalized >= 0f ? _spec.MaxAheadForceNewtons : _spec.MaxAsternForceNewtons) * curveVal;
                }

                if (forceMag > 0f)
                {
                    float dirSign = SpoolThrottleNormalized >= 0f ? 1f : -1f;
                    body.AddForce(flatForward * (forceMag * dirSign), ForceMode.Force);

                    // Authentic single-screw prop walk torque bias (most noticeable when backing astern).
                    if (!_spec.HasTwinEngines && _spec.PropWalkTorqueBias > 0f)
                    {
                        float walkDir = dirSign < 0f ? -1f : 0.25f;
                        body.AddTorque(new Vector3(0f, walkDir * _spec.RudderTorqueNewtons * _spec.PropWalkTorqueBias * curveVal, 0f), ForceMode.Force);
                    }

                    // Consume fuel proportionally to throttle output
                    float litersBurned = (_spec.FuelBurnLitersPerMinAtFull / 60f) * throttleMag * fixedDeltaTime;
                    if (_spec.FuelCapacityLiters > 1f)
                    {
                        FuelNormalized = Mathf.Clamp01(FuelNormalized - (litersBurned / _spec.FuelCapacityLiters));
                    }

                    if (throttleMag > 0.94f)
                    {
                        RedlineSecondsAccumulated += fixedDeltaTime;
                    }
                }
            }

            // Heritage Sailing Rig: Wind + Sail Trim aerodynamics
            if (_spec.IsSailingVessel && _spec.SailAreaSqMeters > 1f)
            {
                float windMag = new Vector3(windVectorMps.x, 0f, windVectorMps.z).magnitude;
                if (windMag > 0.1f)
                {
                    Vector3 windDir = new Vector3(windVectorMps.x / windMag, 0f, windVectorMps.z / windMag);
                    // Dot = +1 running downwind, -1 head-to-wind (in irons)
                    float alignDot = Vector3.Dot(flatForward, windDir);
                    WindRelativeAngleDegrees = Mathf.Acos(Mathf.Clamp(alignDot, -1f, 1f)) * Mathf.Rad2Deg;

                    // Authentic sailing polar curve: zero thrust dead headwind (<35°), strong beam/broad reach, steady downwind.
                    float polarEfficiency = alignDot > -0.65f
                        ? Mathf.Clamp01((alignDot + 0.65f) / 1.15f)
                        : 0f;
                    SailEfficiency = polarEfficiency * Mathf.Clamp01(input.SailTrim);

                    float sailForce = 0.62f * _spec.SailAreaSqMeters * windMag * windMag * SailEfficiency;
                    float cappedSailForce = Mathf.Min(sailForce, _spec.MaxAheadForceNewtons * 1.15f);
                    body.AddForce(flatForward * cappedSailForce, ForceMode.Force);
                }
                else
                {
                    SailEfficiency = 0f;
                }
            }

            // Lateral Bow & Stern Thrusters (close-quarter side-parking in riverfront slips)
            bool assistThruster = _spec.SupportsAuxiliaryParkingAssist && input.AuxiliaryAssistEnabled;
            float bowCap = _spec.HasBowThruster ? _spec.BowThrusterForceNewtons : (assistThruster ? _spec.AuxiliaryAssistForceNewtons * 0.55f : 0f);
            if (Mathf.Abs(input.BowThruster) > 0.02f && bowCap > 0f)
            {
                Vector3 bowWorld = t.TransformPoint(new Vector3(0f, 0f, _spec.LengthMeters * 0.42f));
                body.AddForceAtPosition(flatRight * (input.BowThruster * bowCap), bowWorld, ForceMode.Force);
            }

            if (_spec.HasSternThruster && Mathf.Abs(input.SternThruster) > 0.02f && _spec.SternThrusterForceNewtons > 0f)
            {
                Vector3 sternWorld = t.TransformPoint(new Vector3(0f, 0f, -_spec.LengthMeters * 0.42f));
                body.AddForceAtPosition(flatRight * (input.SternThruster * _spec.SternThrusterForceNewtons), sternWorld, ForceMode.Force);
            }

            // Anchor Hold: restoring spring + heavy velocity damping counters river current and wind drift.
            if (AnchorDeployed)
            {
                Vector3 offset = new Vector3(body.position.x - AnchorWorldPoint.x, 0f, body.position.z - AnchorWorldPoint.z);
                float dist = offset.magnitude;
                if (dist > 1.2f)
                {
                    Vector3 pullDir = new Vector3(-offset.x / dist, 0f, -offset.z / dist);
                    float pullForce = Mathf.Min(_spec.MassKg * 4.5f, dist * _spec.MassKg * 1.8f);
                    body.AddForce(pullDir * pullForce, ForceMode.Force);
                }
                // Cancel excess drift momentum while letting the ship bob gently on waves.
                Vector3 flatVel = new Vector3(body.velocity.x, 0f, body.velocity.z);
                body.AddForce(-flatVel * (_spec.MassKg * 2.6f), ForceMode.Force);
            }

            // Soft top-speed cap per hull spec (ahead vs astern).
            float maxMps = _spec.MaxSpeedKnots * ProjectConstants.KnotsToMetersPerSecond *
                           (SpoolThrottleNormalized < -0.05f ? _spec.ReverseSpeedFactor : 1.0f);
            float forwardVel = Vector3.Dot(body.velocity - currentVelocityMps, flatForward);
            if (Mathf.Abs(forwardVel) > maxMps && maxMps > 0.5f)
            {
                float excess = Mathf.Abs(forwardVel) - maxMps;
                body.AddForce(-flatForward * (Mathf.Sign(forwardVel) * excess * _spec.MassKg * 2.5f), ForceMode.Force);
            }
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Mathf.Abs(target - current) <= maxDelta) return target;
            return current + Mathf.Sign(target - current) * maxDelta;
        }
    }
}
