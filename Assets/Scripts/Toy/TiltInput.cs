using UnityEngine;
using UnityEngine.InputSystem;

namespace EmberHook
{
    /// <summary>Reads the accelerometer on every screen, so the settings can show the tilt. Runs before the game that steers with it.</summary>
    [DefaultExecutionOrder(-10)]
    public sealed class TiltInput : MonoBehaviour
    {
        private const float ReadingsPerSecond = 60f;

        [SerializeField] private ClimbTuning tuning;

        private TiltSteering _tilt;
        private float _center;

        /// <summary>-1 full left, 1 full right. 0 without an accelerometer.</summary>
        public float Steer { get; private set; }
        /// <summary>From 0, the slowest.</summary>
        public int Level { get; private set; }
        public int Levels => tuning.tiltFull.Length;

        private void Awake()
        {
            _tilt = new TiltSteering(tuning);
            _center = GameSettings.TiltCenter;
            Level = GameSettings.TiltLevel;
        }

        private void OnDisable()
        {
            if (Accelerometer.current != null) InputSystem.DisableDevice(Accelerometer.current); // it costs battery
        }

        private void Update()
        {
            Accelerometer sensor = Accelerometer.current;
            if (sensor == null) return;
            if (!sensor.enabled)
            {
                InputSystem.EnableDevice(sensor); // sensors are off until someone asks
                sensor.samplingFrequency = ReadingsPerSecond;
            }
            _tilt.Feel(sensor.acceleration.ReadValue(), Time.unscaledDeltaTime);
            Steer = _tilt.Steer(_center, Level);
        }

        /// <summary>The way he holds the phone now is straight.</summary>
        public void SetCenter() => GameSettings.TiltCenter = _center = _tilt.Center();

        /// <summary>A level phone is straight again.</summary>
        public void ResetCenter() => GameSettings.TiltCenter = _center = 0f;

        public void NextLevel() => GameSettings.TiltLevel = Level = (Level + 1) % Levels;
    }
}
