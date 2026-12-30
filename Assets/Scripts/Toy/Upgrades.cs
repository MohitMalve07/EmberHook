using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EmberHook
{
    /// <summary>What the bought levels do to a run, and which runs open the way to more.</summary>
    public static class Upgrades
    {
        public static readonly IReadOnlyList<UpgradeKind> All = (UpgradeKind[])Enum.GetValues(typeof(UpgradeKind));

        /// <summary>A copy of the numbers with his upgrades in them. Destroy it after the run.</summary>
        public static ClimbTuning Raise(ClimbTuning tuning, PlayerSave save)
        {
            ClimbTuning raised = Object.Instantiate(tuning);
            raised.coinMagnet += By(UpgradeKind.CoinMagnet);
            raised.sparkDamage *= 1f + By(UpgradeKind.SparkPower);
            raised.flames += Mathf.RoundToInt(By(UpgradeKind.ExtraFlame));
            raised.hookReach += By(UpgradeKind.LongArm);
            raised.strikeDamage += Mathf.RoundToInt(By(UpgradeKind.HardHitter));
            raised.blazeShove += By(UpgradeKind.HeavyThrow);
            raised.potBonus += By(UpgradeKind.DeepPot);
            raised.startChain += Mathf.RoundToInt(By(UpgradeKind.WarmStart));
            foreach (LanternKind kind in Enum.GetValues(typeof(LanternKind))) raised.lanterns[(int)kind].interval /= 1f + tuning.masteryHaste * save.Mastery(kind, tuning);
            return raised;

            float By(UpgradeKind kind) => tuning.upgrades[(int)kind].perLevel * save.Level(kind, tuning);
        }

        /// <summary>Whether this run did often enough what the upgrade improves.</summary>
        public static bool Earned(UpgradeKind kind, ClimbRun run, ClimbTuning tuning)
        {
            int done = kind switch
            {
                UpgradeKind.LongArm => run.Hero.LongestChain,
                UpgradeKind.HardHitter => run.Stats.Strikes,
                UpgradeKind.HeavyThrow => run.Stats.HookKills, // whatever the hook defeats is thrown
                UpgradeKind.DeepPot => run.Stats.BraziersLit,
                UpgradeKind.WarmStart => run.Stats.BestHeat == Heat.White ? 1 : 0,
                _ => 0
            };
            return done >= tuning.upgrades[(int)kind].needs;
        }
    }
}
