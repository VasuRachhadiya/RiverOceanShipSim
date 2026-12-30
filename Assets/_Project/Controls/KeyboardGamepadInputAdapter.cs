using ShipSim.Vessels;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ShipSim.Controls
{
    /// <summary>
    /// Editor & desktop keyboard/gamepad testing adapter so developers can drive,
    /// dock, anchor, sound horns, and trim sails alongside mobile touch controls.
    /// </summary>
    public sealed class KeyboardGamepadInputAdapter : MonoBehaviour
    {
        public bool HasActiveSteering { get; private set; }
        public float SteeringValue { get; private set; }
        public bool HasActiveThrottle { get; private set; }
        public float ThrottleValue { get; private set; }

        public void Sample(ref ShipInputFrame frame)
        {
            HasActiveSteering = false;
            HasActiveThrottle = false;
            SteeringValue = 0f;
            ThrottleValue = 0f;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                float steer = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
                if (Mathf.Abs(steer) > 0.01f)
                {
                    HasActiveSteering = true;
                    SteeringValue = steer;
                    frame.Steering = steer;
                }

                float throttle = 0f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttle -= 1f;
                if (Mathf.Abs(throttle) > 0.01f)
                {
                    HasActiveThrottle = true;
                    ThrottleValue = throttle;
                    frame.Throttle = throttle;
                    frame.Telegraph = throttle > 0f ? TelegraphNotch.FullAhead : TelegraphNotch.FullAstern;
                }

                if (kb.spaceKey.isPressed) frame.Brake = 1f;
                if (kb.qKey.isPressed) frame.BowThruster = -1f;
                if (kb.eKey.isPressed) frame.BowThruster = 1f;
                if (kb.zKey.isPressed) frame.SternThruster = -1f;
                if (kb.cKey.isPressed) frame.SternThruster = 1f;
                if (kb.pKey.wasPressedThisFrame) frame.ToggleMoorPressed = true;
                if (kb.xKey.wasPressedThisFrame) frame.ToggleAnchorPressed = true;
                if (kb.hKey.isPressed) frame.HornHeld = true;
                if (kb.lKey.wasPressedThisFrame) frame.ToggleNavLightsPressed = true;
                if (kb.fKey.wasPressedThisFrame) frame.ToggleSpotlightsPressed = true;
                if (kb.leftBracketKey.isPressed) frame.SailTrim = Mathf.Clamp01(frame.SailTrim - 0.02f);
                if (kb.rightBracketKey.isPressed) frame.SailTrim = Mathf.Clamp01(frame.SailTrim + 0.02f);
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                float stickX = pad.leftStick.x.ReadValue();
                if (Mathf.Abs(stickX) > 0.12f)
                {
                    HasActiveSteering = true;
                    frame.Steering = stickX;
                }

                float trigger = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                if (Mathf.Abs(trigger) > 0.08f)
                {
                    HasActiveThrottle = true;
                    frame.Throttle = trigger;
                }
            }
#endif
        }
    }
}
