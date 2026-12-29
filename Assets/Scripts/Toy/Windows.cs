using System.Collections.Generic;

namespace EmberHook
{
    /// <summary>The 40 goals. Each lights one window of the tower on the menu for good.</summary>
    public static class Windows
    {
        public const int PerFloor = 10;

        /// <summary>From the lowest floor up, each from its lower left window. A save keeps the places, so never move or remove one.</summary>
        public static readonly IReadOnlyList<(Feat feat, int needs)> All = new[]
        {
            // The Kitchens: what the first runs teach.
            (Feat.Height, 150), (Feat.Chain, 8), (Feat.HurledInAll, 10), (Feat.BraziersInAll, 1), (Feat.Wicks, 1),
            (Feat.Height, 500), (Feat.CrushedInAll, 20), (Feat.SingedInAll, 1), (Feat.LanternsInAll, 1), (Feat.RunCoins, 100),
            // The Library
            (Feat.Height, 1000), (Feat.Chain, 15), (Feat.SparkedInAll, 100), (Feat.Throw, 2), (Feat.DoorsInAll, 1),
            (Feat.Bosses, 1), (Feat.Pot, 80), (Feat.Unhurt, 600), (Feat.Tasks, 3), (Feat.Climbed, 10000),
            // The Clockwork
            (Feat.Throw, 3), (Feat.Chain, 30), (Feat.Braziers, 5), (Feat.BossesUnhurt, 1), (Feat.RunCoins, 500),
            (Feat.Height, 2000), (Feat.Fusions, 1), (Feat.HurledInAll, 100), (Feat.Catches, 10), (Feat.BossesInAll, 10),
            // The Spire: possible on three floors
            (Feat.Bosses, 2), (Feat.Chain, 60), (Feat.RunCoins, 1000), (Feat.Unhurt, 1000), (Feat.DoorsInAll, 10),
            (Feat.Height, 3200), (Feat.CrushedInAll, 500), (Feat.Tasks, 30), (Feat.Climbed, 100000), (Feat.Bosses, 3)
        };

        public static int Coins(int window, ClimbTuning tuning) => tuning.windowCoins[window / PerFloor];

        public static string Words(int window) => Feats.Words(All[window].feat, All[window].needs);

        /// <summary>From 0 to 1, and only a lit one is 1.</summary>
        public static float Share(int window, PlayerSave save) =>
            save.windows.Contains(window) ? 1f : (float)save.Done(All[window].feat) / All[window].needs;

        /// <returns>The dark window that he is closest to, or null when all are lit.</returns>
        public static int? Closest(PlayerSave save)
        {
            int? best = null;
            for (int i = 0; i < All.Count; i++)
                if (!save.windows.Contains(i) && (best == null || Share(i, save) > Share(best.Value, save))) best = i;
            return best;
        }
    }
}
