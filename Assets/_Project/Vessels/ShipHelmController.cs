using UnityEngine;

namespace ShipSim.Vessels
{
    /// <summary>
    /// 100% directional-accurate marine rudder and steering-wheel physics controller.
    /// Left input (-1) -> Wheel rotates CCW (+Z looking forward), rudder angles Port (-deg),
    /// bow turns LEFT (-Y yaw in Ahead). Right input (+1) -> Wheel rotates CW (-Z),
    /// rudder angles Starboard (+deg), bow turns RIGHT (+Y yaw in Ahead).
    /// Backing Astern reverses rudder swing just like real single/twin-screw vessels.
    /// </summary>
    public sealed class ShipHelmController
    {
        private readonly ShipSpecSO _spec;

        public float RudderAngleDegrees { get; private set; }
        public float WheelVisualAngleZDegrees { get; private set; }
        public float LastWaveKickbackImpulse { get; private set; }

        public float RudderNormalized =>
            _spec != null && _spec.MaxRudderAngleDegrees > 0.01f
                ? Mathf.Clamp(RudderAngleDegrees / _spec.MaxRudderAngleDegrees, -1f, 1f)
                : 0f;

        public ShipHelmController(ShipSpecSO spec)
        {
            _spec = spec;
        }

        public void Step(
            Rigidbody body,
            float steeringInput,
            float signedThrottle,
            float waveSlamImpulse,
            float fixedDeltaTime,
            bool moored)
        {
            LastWaveKickbackImpulse = 0f;
            if (body == null || _spec == null) return;

            if (moored)
            {
                RudderAngleDegrees = MoveTowards(RudderAngleDegrees, 0f, _spec.RudderTurnRateDegPerSec * fixedDeltaTime);
                UpdateWheelVisualAngle();
                return;
            }

            float clampedInput = Mathf.Clamp(steeringInput, -1f, 1f);
            float targetRudderDeg = clampedInput * _spec.MaxRudderAngleDegrees;

            // Delayed authentic hydraulic / rope-linkage rudder actuation.
            RudderAngleDegrees = MoveTowards(
                RudderAngleDegrees,
                targetRudderDeg,
                _spec.RudderTurnRateDegPerSec * fixedDeltaTime);

            // Physical wave kickback feedback (signature tactile feel for carved wooden wheel on Obsidian Corsair).
            if (waveSlamImpulse > 0.1f && _spec.WaveKickbackHapticStrength > 0f)
            {
                LastWaveKickbackImpulse = Mathf.Clamp01(waveSlamImpulse * _spec.WaveKickbackHapticStrength * 0.35f);
            }

            UpdateWheelVisualAngle();

            // Rudder authority scales with water flow past the rudder (forward speed + minimum prop wash).
            float forwardSpeed = Vector3.Dot(body.velocity, body.transform.forward);
            float absFlow = Mathf.Abs(forwardSpeed);
            float propWash = Mathf.Abs(signedThrottle) * _spec.PropWashRudderFloor * 5.0f;
            float authority = Mathf.Clamp01((absFlow * 0.22f + propWash) / 1.4f);
            authority = Mathf.Max(authority, _spec.PropWashRudderFloor * Mathf.Clamp01(Mathf.Abs(signedThrottle)));

            // Backing astern reverses rudder swing direction (realistic stern-pivot handling).
            float flowDirectionSign = forwardSpeed < -0.35f ? -1f : 1f;

            // Unity Y-up left-handed frame: +Y torque rotates bow (+Z) RIGHT (+X / Starboard).
            // RudderNormalized > 0 (Right/Starboard) => +Y yaw torque in Ahead.
            float yawTorque = RudderNormalized * flowDirectionSign * _spec.RudderTorqueNewtons * authority;
            body.AddTorque(new Vector3(0f, yawTorque, 0f), ForceMode.Force);

            // Subtle inward/outward roll heel during hard turns at speed (vessel leans convincingly).
            float heelFactor = Mathf.Clamp(forwardSpeed / 10f, -0.5f, 1.0f);
            float heelTorque = -RudderNormalized * heelFactor * _spec.RudderTorqueNewtons * 0.16f;
            body.AddTorque(body.transform.forward * heelTorque, ForceMode.Force);
        }

        private void UpdateWheelVisualAngle()
        {
            // Looking forward toward +Z from helm seat:
            //   Right turn (+Rudder) = Clockwise wheel rotation = NEGATIVE Z Euler angle.
            //   Left turn (-Rudder) = Counter-clockwise wheel rotation = POSITIVE Z Euler angle.
            float halfLock = _spec.WheelLockToLockDegrees * 0.5f;
            WheelVisualAngleZDegrees = -RudderNormalized * halfLock;
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Mathf.Abs(target - current) <= maxDelta) return target;
            return current + Mathf.Sign(target - current) * maxDelta;
        }
    }
}
