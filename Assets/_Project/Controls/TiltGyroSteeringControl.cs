using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ShipSim.Controls
{
    /// <summary>
    /// Mobile tilt/gyroscope steering with low-pass jitter filtering, dead-zone curve,
    /// sensitivity scaling, and one-tap horizon recentering.
    /// </summary>
    public sealed class TiltGyroSteeringControl : MonoBehaviour, ISteeringSource
    {
        [SerializeField] private float sensitivity = 1.2f;
        [SerializeField] private float deadZoneDegrees = 3.0f;
        [SerializeField] private float fullLockTiltDegrees = 28.0f;
        [SerializeField] private float smoothingRate = 10.0f;

        private float _calibrationOffsetDeg;
        private float _smoothedSteering;

        public float CalibrationOffsetDegrees => _calibrationOffsetDeg;
        public float SteeringNormalized => _smoothedSteering;

        public void Configure(float userSensitivity, float userDeadZoneDeg, float offsetDeg)
        {
            sensitivity = Mathf.Clamp(userSensitivity, 0.4f, 2.5f);
            deadZoneDegrees = Mathf.Clamp(userDeadZoneDeg, 0f, 10f);
            _calibrationOffsetDeg = offsetDeg;
        }

        public void RecenterCalibration()
        {
            _calibrationOffsetDeg = ReadRawDeviceRollDegrees();
        }

        public float EvaluateTilt(float rawTiltDegrees, float deltaTime)
        {
            float relativeDeg = rawTiltDegrees - _calibrationOffsetDeg;
            float absDeg = Mathf.Abs(relativeDeg);

            float target = 0f;
            if (absDeg > deadZoneDegrees)
            {
                float span = Mathf.Max(5f, fullLockTiltDegrees - deadZoneDegrees);
                float t = Mathf.Clamp01((absDeg - deadZoneDegrees) / span);
                // Smooth quadratic ramp gives fine center control for straight channels.
                target = Mathf.Sign(relativeDeg) * Mathf.Clamp01(t * t * 0.65f + t * 0.35f) * sensitivity;
                target = Mathf.Clamp(target, -1f, 1f);
            }

            _smoothedSteering = Mathf.Lerp(_smoothedSteering, target, Mathf.Clamp01(deltaTime * smoothingRate));
            return _smoothedSteering;
        }

        public void Tick(float deltaTime)
        {
            EvaluateTilt(ReadRawDeviceRollDegrees(), deltaTime);
        }

        public void ResetSteering()
        {
            _smoothedSteering = 0f;
        }

        private static float ReadRawDeviceRollDegrees()
        {
#if ENABLE_INPUT_SYSTEM
            var accelSensor = Accelerometer.current;
            if (accelSensor != null)
            {
                if (!accelSensor.enabled) InputSystem.EnableDevice(accelSensor);
                Vector3 a = accelSensor.acceleration.ReadValue();
                return Mathf.Atan2(a.x, -a.z) * Mathf.Rad2Deg * 0.6f;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            // Accelerometer X in landscape mode: tilted right (+X) -> steer right (+1).
            Vector3 acc = Input.acceleration;
            return Mathf.Atan2(acc.x, -acc.z) * Mathf.Rad2Deg * 0.6f;
#else
            return 0f;
#endif
        }
    }
}
