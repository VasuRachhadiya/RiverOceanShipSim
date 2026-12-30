using UnityEngine;

namespace ShipSim.Controls
{
    /// <summary>
    /// Left/Right directional touch paddles with progressive hold sensitivity
    /// so brief taps produce gentle course corrections while sustained holds reach full rudder.
    /// </summary>
    public sealed class ArrowSteeringControl : MonoBehaviour, ISteeringSource
    {
        [SerializeField] private float rampUpRate = 1.85f;
        [SerializeField] private float returnRate = 2.6f;

        private bool _leftHeld;
        private bool _rightHeld;
        private float _currentSteering;

        public float SteeringNormalized => _currentSteering;

        public void SetLeftHeld(bool held) => _leftHeld = held;
        public void SetRightHeld(bool held) => _rightHeld = held;

        public void Tick(float deltaTime)
        {
            float target = 0f;
            if (_leftHeld && !_rightHeld) target = -1f;
            else if (_rightHeld && !_leftHeld) target = 1f;

            float rate = Mathf.Abs(target) > 0.01f ? rampUpRate : returnRate;
            float maxDelta = rate * deltaTime;
            if (Mathf.Abs(target - _currentSteering) <= maxDelta)
            {
                _currentSteering = target;
            }
            else
            {
                _currentSteering += Mathf.Sign(target - _currentSteering) * maxDelta;
            }
        }

        public void ResetSteering()
        {
            _leftHeld = false;
            _rightHeld = false;
            _currentSteering = 0f;
        }
    }
}
