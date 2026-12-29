using System;
using UnityEngine;

namespace EmberHook
{
    /// <summary>The one thing the results screen names, and how close this run came to it.</summary>
    public readonly struct NextGoal
    {
        public readonly string Words;
        /// <summary>0 to 1.</summary>
        public readonly float Share;
        /// <summary>In meters. 0 for a boss whose arena he reached.</summary>
        public readonly int At;

        private NextGoal(string words, float share, int at = 0)
        {
            Words = words;
            At = at;
            Share = Mathf.Clamp01(share);
        }

        /// <summary>The boss when he fell to it. Otherwise whatever waits first above him: wicks or a boss.</summary>
        /// <param name="boss">The last one the tower built. Null before the first.</param>
        public static NextGoal For(int height, Boss boss, bool fighting, ClimbTuning tuning)
        {
            bool atTheDoor = boss != null && !boss.Beaten && height >= Mathf.RoundToInt(boss.Bottom * tuning.metersPerUnit);
            if (fighting || atTheDoor) return new NextGoal("BEAT THE " + boss.Name.ToUpperInvariant(), 1f - boss.HealthShare);

            int wicks = Above(height, tuning.firstWickMeters, tuning.floorMeters);
            // Its arena starts at the first room edge past the planned height, so ask the one already built.
            int fight = boss != null && !boss.Beaten
                ? Mathf.RoundToInt(boss.Bottom * tuning.metersPerUnit)
                : Above(height, tuning.bossMeters, tuning.floorMeters);
            string name = tuning.FloorAt(fight).boss.ToString().ToUpperInvariant();
            return wicks < fight
                ? new NextGoal(FormattableString.Invariant($"WICKS AT {wicks:N0} M"), (float)height / wicks, wicks)
                : new NextGoal(FormattableString.Invariant($"THE {name} AT {fight:N0} M"), (float)height / fight, fight);
        }

        private static int Above(int height, float first, float every) =>
            Mathf.RoundToInt(first + every * Mathf.Max(0, Mathf.FloorToInt((height - first) / every) + 1));
    }
}
