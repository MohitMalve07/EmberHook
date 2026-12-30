using System;
using System.Collections.Generic;

namespace EmberHook
{
    /// <summary>What windows and daily tasks count. New ones go at the end, because a save keeps the numbers in this order.</summary>
    public enum Feat
    {
        // The best of one run.
        Height, Chain, RunCoins, Pot, Hurled, Throw, Crushed, Braziers, Singed, Wicks, Fusions, Catches, Unhurt, Bosses, BossesUnhurt,
        // All runs together.
        Climbed, Banked, HurledInAll, SparkedInAll, CrushedInAll, BraziersInAll, SingedInAll, CatchesInAll, DoorsInAll, LanternsInAll, BossesInAll, Tasks
    }

    public static class Feats
    {
        public static readonly IReadOnlyList<Feat> All = (Feat[])Enum.GetValues(typeof(Feat));

        /// <summary>Runs add up. For any other feat only the best run counts.</summary>
        public static bool InAll(Feat feat) => feat is Feat.Climbed or Feat.Banked or Feat.HurledInAll or Feat.SparkedInAll or Feat.CrushedInAll or
            Feat.BraziersInAll or Feat.SingedInAll or Feat.CatchesInAll or Feat.DoorsInAll or Feat.LanternsInAll or Feat.BossesInAll or Feat.Tasks;

        /// <summary>How much of it one run did. Tasks are none of a run's business, the save counts them.</summary>
        public static int Of(ClimbRun run, Feat feat) => feat switch
        {
            Feat.Height or Feat.Climbed => run.Height,
            Feat.Chain => run.Hero.LongestChain,
            Feat.RunCoins or Feat.Banked => run.Pot.Banked,
            Feat.Pot => run.Stats.BestPot,
            Feat.Hurled or Feat.HurledInAll => run.Stats.HookKills, // whatever the hook defeats is thrown
            Feat.Throw => run.Stats.BestThrow,
            Feat.Crushed or Feat.CrushedInAll => run.Stats.ToppleHits,
            Feat.Braziers or Feat.BraziersInAll => run.Stats.BraziersLit,
            Feat.Singed or Feat.SingedInAll => run.Stats.Singed,
            Feat.Wicks => run.Wicks.Burning.Count,
            Feat.Fusions => run.Wicks.Fusions,
            Feat.Catches or Feat.CatchesInAll => run.Hero.CleanCatches,
            Feat.Unhurt => run.Stats.UnhurtMeters,
            Feat.Bosses or Feat.BossesInAll => run.Stats.BossesBeaten,
            Feat.BossesUnhurt => run.Stats.BossesUnhurt,
            Feat.SparkedInAll => run.Stats.SparkKills,
            Feat.DoorsInAll => run.Stats.DoorsOpened,
            Feat.LanternsInAll => run.Stats.LanternsClaimed,
            Feat.Tasks => 0,
            _ => throw new ArgumentOutOfRangeException(nameof(feat), feat, "nothing counts this")
        };

        /// <summary>What was done before and one more run.</summary>
        public static int Add(Feat feat, int before, ClimbRun run) => InAll(feat) ? before + Of(run, feat) : Math.Max(before, Of(run, feat));

        /// <param name="where">IN ALL, or TODAY for a daily task. Only for feats that add up.</param>
        public static string Words(Feat feat, int needs, string where = "IN ALL")
        {
            string n = AvatarWords.Number(needs), s = needs == 1 ? "" : "S", foes = needs == 1 ? "FOE" : "FOES";
            return feat switch
            {
                Feat.Height => $"REACH {n} M",
                Feat.Chain => $"X{n} CHAIN",
                Feat.RunCoins => $"{n} COINS IN 1 RUN",
                Feat.Pot => $"BANK A POT OF {n}",
                Feat.Hurled => $"HURL {n} {foes} IN 1 RUN",
                Feat.Throw => $"{n} {foes} WITH 1 HOOK",
                Feat.Crushed => $"CRUSH {n} {foes} IN 1 RUN",
                Feat.Braziers => $"{n} BRAZIER{s} IN 1 RUN",
                Feat.Singed => $"SINGED X{n} IN 1 RUN",
                Feat.Wicks => needs == 1 ? "LIGHT 1 WICK" : $"{n} WICKS IN 1 RUN",
                Feat.Fusions => needs == 1 ? "FUSE 2 WICKS" : $"{n} FUSIONS IN 1 RUN",
                Feat.Catches => $"{n} CLEAN CATCHES IN 1 RUN",
                Feat.Unhurt => $"{n} M UNHURT",
                Feat.Bosses => needs switch { 1 => "BEAT THE STOCKPOT", 2 => "BEAT THE OVERDUE", 3 => "BEAT THE REGULATOR", _ => $"{n} BOSSES IN 1 RUN" }, // none can be passed by
                Feat.BossesUnhurt => needs == 1 ? "BEAT 1 BOSS UNHURT" : $"{n} BOSSES UNHURT IN 1 RUN",
                Feat.Climbed => $"CLIMB {n} M {where}",
                Feat.Banked => $"BANK {n} COINS {where}",
                Feat.HurledInAll => $"HURL {n} {foes} {where}",
                Feat.SparkedInAll => $"SPARK {n} {foes} {where}",
                Feat.CrushedInAll => $"CRUSH {n} {foes} {where}",
                Feat.BraziersInAll => needs == 1 ? "LIGHT 1 BRAZIER" : $"{n} BRAZIERS {where}",
                Feat.SingedInAll => needs == 1 ? "GET SINGED" : $"SINGED X{n} {where}",
                Feat.CatchesInAll => $"{n} CLEAN CATCHES {where}",
                Feat.DoorsInAll => needs == 1 ? "FIND 1 SECRET DOOR" : $"{n} SECRET DOORS {where}",
                Feat.LanternsInAll => needs == 1 ? "FETCH YOUR LANTERN" : $"FETCH {n} LANTERNS {where}",
                Feat.BossesInAll => $"BEAT {n} BOSS{(needs == 1 ? "" : "ES")} {where}",
                Feat.Tasks => $"{n} DAILY TASKS",
                _ => throw new ArgumentOutOfRangeException(nameof(feat), feat, "no words for this")
            };
        }
    }
}
