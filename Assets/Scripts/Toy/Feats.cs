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
            string n = AvatarWords.Number(needs), s = needs == 1 ? "" : "S", y = needs == 1 ? "Y" : "IES";
            return feat switch
            {
                Feat.Height => $"CLIMB {n} M IN ONE RUN",
                Feat.Chain => $"REACH A CHAIN OF X{n}",
                Feat.RunCoins => $"BANK {n} COINS IN ONE RUN",
                Feat.Pot => $"LAND WITH A POT OF {n} COINS",
                Feat.Hurled => $"HURL {n} ENEM{y} IN ONE RUN",
                Feat.Throw => $"TAKE {n} ENEM{y} WITH ONE HOOK",
                Feat.Crushed => $"CRUSH {n} ENEM{y} IN ONE RUN",
                Feat.Braziers => $"LIGHT {n} BRAZIER{s} IN ONE RUN",
                Feat.Singed => $"GET SINGED {n} TIMES IN ONE RUN",
                Feat.Wicks => needs == 1 ? "LIGHT A WICK" : $"LIGHT {n} WICKS IN ONE RUN",
                Feat.Fusions => needs == 1 ? "FUSE TWO WICKS" : $"MAKE {n} FUSIONS IN ONE RUN",
                Feat.Catches => $"MAKE {n} CLEAN CATCHES IN ONE RUN",
                Feat.Unhurt => $"CLIMB {n} M UNHURT",
                Feat.Bosses => needs switch { 1 => "BEAT THE STOCKPOT", 2 => "BEAT THE OVERDUE", 3 => "BEAT THE REGULATOR", _ => $"BEAT {n} BOSSES IN ONE RUN" }, // none can be passed by
                Feat.BossesUnhurt => needs == 1 ? "BEAT A BOSS UNHURT" : $"BEAT {n} BOSSES UNHURT IN ONE RUN",
                Feat.Climbed => $"CLIMB {n} M {where}",
                Feat.Banked => $"BANK {n} COINS {where}",
                Feat.HurledInAll => $"HURL {n} ENEM{y} {where}",
                Feat.SparkedInAll => $"BURN {n} ENEM{y} WITH SPARKS {where}",
                Feat.CrushedInAll => $"CRUSH {n} ENEM{y} {where}",
                Feat.BraziersInAll => needs == 1 ? "LIGHT A BRAZIER" : $"LIGHT {n} BRAZIERS {where}",
                Feat.SingedInAll => needs == 1 ? "GET SINGED BY THE BLAZE" : $"GET SINGED {n} TIMES {where}",
                Feat.CatchesInAll => $"MAKE {n} CLEAN CATCHES {where}",
                Feat.DoorsInAll => needs == 1 ? "FIND A SECRET DOOR" : $"FIND {n} SECRET DOORS {where}",
                Feat.LanternsInAll => needs == 1 ? "FETCH YOUR FALLEN LANTERN" : $"FETCH {n} FALLEN LANTERNS {where}",
                Feat.BossesInAll => $"BEAT {n} BOSS{(needs == 1 ? "" : "ES")} {where}",
                Feat.Tasks => $"FINISH {n} DAILY TASKS",
                _ => throw new ArgumentOutOfRangeException(nameof(feat), feat, "no words for this")
            };
        }
    }
}
