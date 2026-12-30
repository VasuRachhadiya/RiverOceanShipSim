using ShipSim.Core;
using ShipSim.Vessels;
using UnityEngine;

namespace ShipSim.Controls
{
    /// <summary>
    /// Live-switchable control multiplexer routing the active <see cref="SteeringInputMode"/>
    /// (Wheel / Tilt / Arrows), Telegraph/Pedal controls, and optional Editor Keyboard/Gamepad input
    /// into the currently piloted <see cref="ShipController"/>.
    /// </summary>
    public sealed class ShipInputMux : MonoBehaviour
    {
        [Header("Target Vessel")]
        [SerializeField] private ShipController activeShip = null;

        [Header("Switchable Steering Sources")]
        [SerializeField] private SteeringWheelControl wheelControl = null;
        [SerializeField] private TiltGyroSteeringControl tiltControl = null;
        [SerializeField] private ArrowSteeringControl arrowControl = null;

        [Header("Throttle & Auxiliary Controls")]
        [SerializeField] private TelegraphThrottleControl telegraphControl = null;
        [SerializeField] private KeyboardGamepadInputAdapter keyboardAdapter = null;

        private SteeringInputMode _activeMode = SteeringInputMode.SteeringWheel;
        private bool _hapticsEnabled = true;

        public SteeringInputMode ActiveSteeringMode => _activeMode;

        private void OnEnable()
        {
            ApplySettingsFromSave();
            if (ServiceRegistry.TryResolve<GameEventBus>(out var bus))
            {
                bus.Subscribe<ControlSettingsChangedEvent>(HandleSettingsChanged);
            }
        }

        private void OnDisable()
        {
            if (ServiceRegistry.TryResolve<GameEventBus>(out var bus))
            {
                bus.Unsubscribe<ControlSettingsChangedEvent>(HandleSettingsChanged);
            }
        }

        public void SetActiveShip(ShipController ship)
        {
            activeShip = ship;
            ApplySettingsFromSave();
        }

        public void SetSteeringMode(SteeringInputMode mode)
        {
            _activeMode = mode;
            wheelControl?.gameObject.SetActive(mode == SteeringInputMode.SteeringWheel);
            arrowControl?.gameObject.SetActive(mode == SteeringInputMode.ArrowButtons);

            wheelControl?.ResetSteering();
            tiltControl?.ResetSteering();
            arrowControl?.ResetSteering();
        }

        public void RecenterTilt() => tiltControl?.RecenterCalibration();

        private void Update()
        {
            if (activeShip == null) return;

            float dt = Time.deltaTime;
            ISteeringSource activeSource = GetActiveSteeringSource();
            activeSource?.Tick(dt);

            ShipInputFrame frame = ShipInputFrame.Neutral;
            if (activeSource != null)
            {
                frame.Steering = activeSource.SteeringNormalized;
            }

            if (telegraphControl != null)
            {
                telegraphControl.ConsumeOneShots(ref frame);
            }

            // Desktop/Editor testing overlays cleanly without fighting active touch input.
            if (keyboardAdapter != null)
            {
                keyboardAdapter.Sample(ref frame);
            }

            activeShip.ApplyInput(frame);

            // Feed tactile wave kickback to virtual carved wheel (e.g., Obsidian Corsair).
            float kick = activeShip.Telemetry.WaveKickbackImpulse;
            if (_activeMode == SteeringInputMode.SteeringWheel && wheelControl != null && kick > 0.05f)
            {
                wheelControl.ApplyWaveKickback(kick, Time.time);
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                if (_hapticsEnabled && kick > 0.45f)
                {
                    Handheld.Vibrate();
                }
#endif
            }
        }

        private ISteeringSource GetActiveSteeringSource()
        {
            switch (_activeMode)
            {
                case SteeringInputMode.TiltGyro: return tiltControl;
                case SteeringInputMode.ArrowButtons: return arrowControl;
                default: return wheelControl;
            }
        }

        private void HandleSettingsChanged(ControlSettingsChangedEvent evt)
        {
            ApplySettingsFromSave();
        }

        private void ApplySettingsFromSave()
        {
            if (!ServiceRegistry.TryResolve<SaveSystem>(out var saveSys) || saveSys.CurrentData?.Controls == null)
            {
                return;
            }

            var cfg = saveSys.CurrentData.Controls;
            _hapticsEnabled = cfg.EnableHaptics;

            if (wheelControl != null)
            {
                float lockToLock = activeShip != null && activeShip.Spec != null
                    ? activeShip.Spec.WheelLockToLockDegrees
                    : 720f;
                wheelControl.Configure(lockToLock, cfg.SteeringSensitivity, cfg.SteeringAutoReturnSpeed);
            }

            if (tiltControl != null)
            {
                tiltControl.Configure(cfg.TiltSensitivity, cfg.TiltDeadZoneDegrees, cfg.TiltCalibrationOffset);
            }

            SetSteeringMode(cfg.SteeringMode);
        }
    }
}
