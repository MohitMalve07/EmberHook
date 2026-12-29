using System;
using System.Collections.Generic;

namespace EmberHook
{
    /// <summary>One of today's tasks, and how much of it is done. It holds its own numbers, so an update of the game never changes it halfway.</summary>
    [Serializable]
    public struct DailyTask
    {
        public Feat feat;
        public int needs;
        public int done;
        public int coins;

        public readonly bool Finished => done >= needs;
        public readonly string Words => Feats.Words(feat, needs, "TODAY");
    }

    /// <summary>One easy, one medium and one hard task a day. The day alone picks them, so no server is needed.</summary>
    public static class DailyTasks
    {
        public const int Count = 3;
        private static readonly int[] BandsFrom = { 0, 700, 1600 }; // meters of his best climb

        // What each asks of a new, a regular and a skilled player. 0 is not for him yet.
        private static readonly (Feat feat, int[] needs)[][] Tiers =
        {
            new[]
            {
                // About one run.
                (Feat.Climbed, new[] { 600, 1200, 2000 }), (Feat.HurledInAll, new[] { 2, 4, 8 }), (Feat.SparkedInAll, new[] { 10, 15, 20 }),
                (Feat.CrushedInAll, new[] { 3, 8, 10 }), (Feat.Banked, new[] { 60, 200, 300 })
            },
            new[]
            {
                // About three runs.
                (Feat.Climbed, new[] { 1500, 3500, 5000 }), (Feat.SparkedInAll, new[] { 30, 50, 60 }), (Feat.BraziersInAll, new[] { 3, 6, 10 }),
                (Feat.CrushedInAll, new[] { 8, 25, 30 }), (Feat.Banked, new[] { 200, 600, 1000 }), (Feat.HurledInAll, new[] { 5, 10, 25 }), (Feat.SingedInAll, new[] { 2, 3, 5 })
            },
            new[]
            {
                // One good run.
                (Feat.Height, new[] { 500, 1100, 1900 }), (Feat.Chain, new[] { 10, 20, 30 }), (Feat.RunCoins, new[] { 120, 350, 600 }), (Feat.Throw, new[] { 2, 2, 3 }),
                (Feat.Unhurt, new[] { 300, 500, 700 }), (Feat.Hurled, new[] { 3, 5, 12 }), (Feat.BossesInAll, new[] { 0, 1, 3 })
            }
        };

        public static List<DailyTask> Of(int day, int bestHeight, ClimbTuning tuning)
        {
            var rng = new SeededRng((uint)day ^ 0xDA117A5Cu);
            int band = Array.FindLastIndex(BandsFrom, from => bestHeight >= from);
            var tasks = new List<DailyTask>();
            for (int tier = 0; tier < Count; tier++)
            {
                (Feat feat, int[] needs)[] open = Array.FindAll(Tiers[tier], t => t.needs[band] > 0 && !tasks.Exists(other => other.feat == t.feat));
                (Feat feat, int[] needs) = open[rng.NextInt(0, open.Length)];
                tasks.Add(new DailyTask { feat = feat, needs = needs[band], coins = tuning.dailyCoins[tier] });
            }
            return tasks;
        }
    }
}
