using System;
using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>A lantern left where a run ended. Hooking it on a later run claims its bonus.</summary>
    [Serializable]
    public sealed class FallenLantern
    {
        public int height;
        public int bonus;
        public int runsLeft;
        [NonSerialized] public bool Claimed;
    }

    /// <summary>
    /// Remembers fallen lanterns between runs. Each run leaves its own, so up to three wait at once:
    /// a single slot would let every new run wipe the one the player is still chasing.
    /// </summary>
    public static class FallenLanterns
    {
        [Serializable]
        private sealed class Saved
        {
            public List<FallenLantern> lanterns = new();
        }

        /// <summary>Tests point this elsewhere so they never touch the player's lanterns.</summary>
        public static string Key { get; set; } = "fallen_lanterns";

        public static List<FallenLantern> Load()
        {
            try
            {
                return JsonUtility.FromJson<Saved>(PlayerPrefs.GetString(Key, "{}")).lanterns;
            }
            catch (ArgumentException)
            {
                return new List<FallenLantern>(); // unreadable save: start without lanterns
            }
        }

        public static void Save(List<FallenLantern> lanterns)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(new Saved { lanterns = lanterns }));
            PlayerPrefs.Save();
        }

        /// <summary>What waits for the next run, after a run that ended at this height with these coins.</summary>
        public static List<FallenLantern> AfterRun(List<FallenLantern> before, int height, int coins, ClimbTuning tuning)
        {
            var after = new List<FallenLantern>();
            foreach (FallenLantern lantern in before)
                if (!lantern.Claimed && lantern.runsLeft > 1)
                    after.Add(new FallenLantern { height = lantern.height, bonus = lantern.bonus, runsLeft = lantern.runsLeft - 1 });

            int bonus = Mathf.FloorToInt(coins * tuning.fallenLanternShare);
            if (bonus > 0) after.Add(new FallenLantern { height = height, bonus = bonus, runsLeft = tuning.fallenLanternRuns });
            return after;
        }
    }
}
