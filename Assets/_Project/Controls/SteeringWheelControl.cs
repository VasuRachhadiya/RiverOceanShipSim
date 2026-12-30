using UnityEngine;
using UnityEngine.EventSystems;

namespace ShipSim.Controls
{
    /// <summary>
    /// Interactive multi-turn (720°/900°) virtual steering wheel with continuous polar unwrap
    /// (zero ±180° jump glitches), natural centering resistance, and wave-kickback feedback.
    /// CW drag (negative Z rotation) = Right / Starboard (+1). CCW drag (+Z rotation) = Left / Port (-1).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SteeringWheelControl : MonoBehaviour, ISteeringSource, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Wheel Mechanics")]
        [SerializeField] private RectTransform wheelGraphic = null;
        [SerializeField] private float maxTurnAngleDegrees = 360f; // 720° lock-to-lock default
        [SerializeField] private float sensitivity = 1.0f;
        [SerializeField] private float autoReturnSpeedDegPerSec = 260f;
        [SerializeField] private bool enableAutoReturn = true;

        private RectTransform _selfRect;
        private bool _isHeld;
        private float _previousPointerAngleDeg;
        private float _currentWheelAngleZDeg; // + = CCW (Left/Port), - = CW (Right/Starboard)
        private float _kickbackOffsetZDeg;

        public float WheelAngleZDegrees => _currentWheelAngleZDeg;

        /// <summary>-1 = Left (Port, CCW wheel), +1 = Right (Starboard, CW wheel).</summary>
        public float SteeringNormalized => maxTurnAngleDegrees > 1f
            ? Mathf.Clamp(-_currentWheelAngleZDeg / maxTurnAngleDegrees, -1f, 1f)
            : 0f;

        private void Awake()
        {
            _selfRect = GetComponent<RectTransform>();
            if (wheelGraphic == null) wheelGraphic = _selfRect;
        }

        public void Configure(float lockToLockDegrees, float userSensitivity, float autoReturnNormalized)
        {
            maxTurnAngleDegrees = Mathf.Clamp(lockToLockDegrees * 0.5f, 120f, 540f);
            sensitivity = Mathf.Clamp(userSensitivity, 0.4f, 2.2f);
            autoReturnSpeedDegPerSec = Mathf.Lerp(0f, 420f, Mathf.Clamp01(autoReturnNormalized));
            enableAutoReturn = autoReturnNormalized > 0.01f;
        }

        public void ApplyWaveKickback(float impulse01, float timeSeconds)
        {
            if (impulse01 <= 0.01f) return;
            float sign = Mathf.Sin(timeSeconds * 47f) >= 0f ? 1f : -1f;
            _kickbackOffsetZDeg = Mathf.Clamp(_kickbackOffsetZDeg + sign * impulse01 * 9f, -14f, 14f);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isHeld = true;
            _previousPointerAngleDeg = ComputePointerPolarAngleDeg(eventData.position, eventData.pressEventCamera);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isHeld) return;
            float currentAngle = ComputePointerPolarAngleDeg(eventData.position, eventData.pressEventCamera);
            ApplyAngleDelta(currentAngle - _previousPointerAngleDeg);
            _previousPointerAngleDeg = currentAngle;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isHeld = false;
        }

        /// <summary>
        /// Pure delta step exposed for deterministic unit testing of wrap-around and CW/CCW directionality.
        /// Positive deltaAngle (CCW drag) rotates wheel CCW (+Z) -> Left (-1 steering).
        /// Negative deltaAngle (CW drag) rotates wheel CW (-Z) -> Right (+1 steering).
        /// </summary>
        public void ApplyAngleDelta(float rawDeltaDegrees)
        {
            float shortestDelta = DeltaAngleDegrees(0f, rawDeltaDegrees) * sensitivity;
            _currentWheelAngleZDeg = Mathf.Clamp(_currentWheelAngleZDeg + shortestDelta, -maxTurnAngleDegrees, maxTurnAngleDegrees);
        }

        public void Tick(float deltaTime)
        {
            if (!_isHeld && enableAutoReturn)
            {
                float maxStep = autoReturnSpeedDegPerSec * deltaTime;
                if (Mathf.Abs(_currentWheelAngleZDeg) <= maxStep)
                {
                    _currentWheelAngleZDeg = 0f;
                }
                else
                {
                    _currentWheelAngleZDeg -= Mathf.Sign(_currentWheelAngleZDeg) * maxStep;
                }
            }

            // Decay wave kickback offset quickly so wheel stays steady and readable.
            _kickbackOffsetZDeg = Mathf.Lerp(_kickbackOffsetZDeg, 0f, Mathf.Clamp01(deltaTime * 14f));

            if (wheelGraphic != null)
            {
                wheelGraphic.localRotation = Quaternion.Euler(0f, 0f, _currentWheelAngleZDeg + _kickbackOffsetZDeg);
            }
        }

        public void ResetSteering()
        {
            _isHeld = false;
            _currentWheelAngleZDeg = 0f;
            _kickbackOffsetZDeg = 0f;
        }

        private float ComputePointerPolarAngleDeg(Vector2 screenPos, Camera eventCamera)
        {
            Vector2 localPoint;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_selfRect, screenPos, eventCamera, out localPoint);
            return Mathf.Atan2(localPoint.y, localPoint.x) * Mathf.Rad2Deg;
        }

        private static float DeltaAngleDegrees(float current, float target)
        {
            float num = Mathf.Repeat(target - current, 360f);
            if (num > 180f) num -= 360f;
            return num;
        }
    }
}
