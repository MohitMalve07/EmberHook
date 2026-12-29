using UnityEngine;

namespace EmberHook
{
    /// <summary>The one thing the results screen names, and how close this run came to it.</summary>
    public readonly struct NextGoal
    {
        public readonly string Words;
        /// <summary>0 to 1.</summary>
        public readonly float Share;

        private NextGoal(string words, float share)
        {
            Words = words;
            Share = Mathf.Clamp01(share);
        }

        /// <summary>The Stockpot when he fell to it. Otherwise whatever waits first above him: wicks or the Stockpot.</summary>
        /// <param name="boss">The last one the tower built. Null before the first.</param>
        public static NextGoal For(int height, Stockpot boss, bool fighting, ClimbTuning tuning)
        {
            if (fighting) return new NextGoal("BEAT THE STOCKPOT", 1f - boss.HealthShare);

            int wicks = Above(height, tuning.firstWickMeters, tuning.floorMeters);
            // Its arena starts at the first room edge past the planned height, so ask the one already built.
            int pot = boss != null && !boss.Beaten
                ? Mathf.RoundToInt(boss.Bottom * tuning.metersPerUnit)
                : Above(height, tuning.bossMeters, tuning.floorMeters);
            return wicks < pot
                ? new NextGoal($"WICKS AT {wicks} M", (float)height / wicks)
                : new NextGoal($"THE STOCKPOT AT {pot} M", (float)height / pot);
        }

        private static int Above(int height, float first, float every) =>
            Mathf.RoundToInt(first + every * Mathf.Max(0, Mathf.FloorToInt((height - first) / every) + 1));
    }
}
