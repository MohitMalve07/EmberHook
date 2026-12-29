using UnityEngine;

namespace EmberHook
{
    public enum GameSwitch { Shake, Flashes, Vibration }

    /// <summary>The player's switches, all on at first. Saved on the device.</summary>
    public static class GameSettings
    {
        /// <summary>Tests point this elsewhere so they never touch the player's switches.</summary>
        public static string KeyPrefix { get; set; } = "switch_";

        public static bool IsOn(GameSwitch which) => PlayerPrefs.GetInt(KeyPrefix + which, 1) == 1;

        public static void Set(GameSwitch which, bool on) => PlayerPrefs.SetInt(KeyPrefix + which, on ? 1 : 0);
    }
}
