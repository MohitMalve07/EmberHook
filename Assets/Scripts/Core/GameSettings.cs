using UnityEngine;

namespace EmberHook
{
    public enum GameSwitch { Shake, Flashes, Vibration }

    /// <summary>The player's switches, all on at first, and how he tilts. Saved on the device.</summary>
    public static class GameSettings
    {
        /// <summary>Tests point this elsewhere so they never touch the player's switches.</summary>
        public static string KeyPrefix { get; set; } = "switch_";

        public static bool IsOn(GameSwitch which) => PlayerPrefs.GetInt(KeyPrefix + which, 1) == 1;

        public static void Set(GameSwitch which, bool on) => PlayerPrefs.SetInt(KeyPrefix + which, on ? 1 : 0);

        /// <summary>Which of the sensitivities in ClimbTuning, from 0. The middle one at first.</summary>
        public static int TiltLevel
        {
            get => PlayerPrefs.GetInt(KeyPrefix + "tilt_level", 2);
            set => PlayerPrefs.SetInt(KeyPrefix + "tilt_level", value);
        }

        /// <summary>The lean that counts as straight, in degrees. 0 is a level phone.</summary>
        public static float TiltCenter
        {
            get => PlayerPrefs.GetFloat(KeyPrefix + "tilt_center", 0f);
            set => PlayerPrefs.SetFloat(KeyPrefix + "tilt_center", value);
        }
    }
}
