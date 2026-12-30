using ShipSim.Vessels;
using UnityEngine;

namespace ShipSim.Controls
{
    /// <summary>
    /// Holds marine Engine Order Telegraph state, optional touch Gas/Brake pedals,
    /// Bow/Stern thruster paddles, sail trim slider, and one-shot auxiliary deck actions.
    /// </summary>
    public sealed class TelegraphThrottleControl : MonoBehaviour
    {
        private TelegraphNotch _notch = TelegraphNotch.StopNeutral;
        private float _continuousThrottle;
        private float _brakeHeld;
        private float _bowThruster;
        private float _sternThruster;
        private float _sailTrim = 0.75f;
        private bool _auxiliaryAssist;
        private bool _hornHeld;

        private bool _moorQueued;
        private bool _anchorQueued;
        private bool _navLightsQueued;
        private bool _spotlightsQueued;

        public TelegraphNotch ActiveNotch => _notch;
        public float ThrottleNormalized => _continuousThrottle;
        public float BrakeNormalized => _brakeHeld;
        public float BowThruster => _bowThruster;
        public float SternThruster => _sternThruster;
        public float SailTrim => _sailTrim;
        public bool AuxiliaryAssist => _auxiliaryAssist;
        public bool HornHeld => _hornHeld;

        public void SetTelegraphNotch(int notchValue)
        {
            _notch = (TelegraphNotch)Mathf.Clamp(notchValue, (int)TelegraphNotch.FullAstern, (int)TelegraphNotch.FullAhead);
            _continuousThrottle = ShipPropulsionController.TelegraphToThrottle(_notch);
        }

        public void StepTelegraphUp() => SetTelegraphNotch((int)_notch + 1);
        public void StepTelegraphDown() => SetTelegraphNotch((int)_notch - 1);
        public void SetStopNeutral() => SetTelegraphNotch((int)TelegraphNotch.StopNeutral);

        public void SetContinuousThrottle(float value)
        {
            _continuousThrottle = Mathf.Clamp(value, -1f, 1f);
            _notch = QuantizeToNotch(_continuousThrottle);
        }

        public void SetGasPedalHeld(bool held)
        {
            if (held) SetContinuousThrottle(1f);
            else if (_continuousThrottle > 0f) SetStopNeutral();
        }

        public void SetBrakePedalHeld(bool held) => _brakeHeld = held ? 1f : 0f;
        public void SetReversePedalHeld(bool held)
        {
            if (held) SetContinuousThrottle(-0.75f);
            else if (_continuousThrottle < 0f) SetStopNeutral();
        }

        public void SetBowThrusterPort(bool held) => _bowThruster = held ? -1f : (_bowThruster < 0f ? 0f : _bowThruster);
        public void SetBowThrusterStarboard(bool held) => _bowThruster = held ? 1f : (_bowThruster > 0f ? 0f : _bowThruster);
        public void SetSternThrusterPort(bool held) => _sternThruster = held ? -1f : (_sternThruster < 0f ? 0f : _sternThruster);
        public void SetSternThrusterStarboard(bool held) => _sternThruster = held ? 1f : (_sternThruster > 0f ? 0f : _sternThruster);
        public void SetSailTrim(float trim01) => _sailTrim = Mathf.Clamp01(trim01);
        public void SetAuxiliaryAssist(bool enabled) => _auxiliaryAssist = enabled;
        public void SetHornHeld(bool held) => _hornHeld = held;

        public void PressMoorToggle() => _moorQueued = true;
        public void PressAnchorToggle() => _anchorQueued = true;
        public void PressNavLightsToggle() => _navLightsQueued = true;
        public void PressSpotlightsToggle() => _spotlightsQueued = true;

        public void ConsumeOneShots(ref ShipInputFrame frame)
        {
            frame.Throttle = _continuousThrottle;
            frame.Telegraph = _notch;
            frame.Brake = _brakeHeld;
            frame.BowThruster = _bowThruster;
            frame.SternThruster = _sternThruster;
            frame.SailTrim = _sailTrim;
            frame.AuxiliaryAssistEnabled = _auxiliaryAssist;
            frame.HornHeld = _hornHeld;

            if (_moorQueued) { frame.ToggleMoorPressed = true; _moorQueued = false; }
            if (_anchorQueued) { frame.ToggleAnchorPressed = true; _anchorQueued = false; }
            if (_navLightsQueued) { frame.ToggleNavLightsPressed = true; _navLightsQueued = false; }
            if (_spotlightsQueued) { frame.ToggleSpotlightsPressed = true; _spotlightsQueued = false; }
        }

        private static TelegraphNotch QuantizeToNotch(float throttle)
        {
            if (throttle <= -0.82f) return TelegraphNotch.FullAstern;
            if (throttle <= -0.50f) return TelegraphNotch.HalfAstern;
            if (throttle <= -0.15f) return TelegraphNotch.SlowAstern;
            if (throttle < 0.12f) return TelegraphNotch.StopNeutral;
            if (throttle < 0.34f) return TelegraphNotch.DeadSlowAhead;
            if (throttle < 0.58f) return TelegraphNotch.SlowAhead;
            if (throttle < 0.85f) return TelegraphNotch.HalfAhead;
            return TelegraphNotch.FullAhead;
        }
    }
}
