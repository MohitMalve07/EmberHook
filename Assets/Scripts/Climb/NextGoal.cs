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

        /// <summary>The boss when he fell to it. Otherwise whatever waits first above him: wicks or a boss.</summary>
        /// <param name="boss">The last one the tower built. Null before the first.</param>
        public static NextGoal For(int height, Boss boss, bool fighting, ClimbTuning tuning)
        {
            if (fighting) return new NextGoal("BEAT THE " + boss.Name.ToUpperInvariant(), 1f - boss.HealthShare);

            int wicks = Above(height, tuning.firstWickMeters, tuning.floorMeters);
            // Its arena starts at the first room edge past the planned height, so ask the one already built.
            int fight = boss != null && !boss.Beaten
                ? Mathf.RoundToInt(boss.Bottom * tuning.metersPerUnit)
                : Above(height, tuning.bossMeters, tuning.floorMeters);
            string name = tuning.FloorAt(fight).boss.ToString().ToUpperInvariant();
            return wicks < fight
                ? new NextGoal($"WICKS AT {wicks} M", (float)height / wicks)
                : new NextGoal($"THE {name} AT {fight} M", (float)height / fight);
        }

        private static int Above(int height, float first, float every) =>
            Mathf.RoundToInt(first + every * Mathf.Max(0, Mathf.FloorToInt((height - first) / every) + 1));
    }
}
