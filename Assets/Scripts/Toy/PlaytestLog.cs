using System;
using System.IO;
using UnityEngine;

namespace EmberHook
{
    /// <summary>Appends one line per run to a CSV file on the device.</summary>
    public static class PlaytestLog
    {
        private const string Header = "utc,control,seed,height_m,seconds,end,hooks,longest_chain,empty_taps,wait_before_run_s," +
            "coins,pots_at_ledges,pots_at_braziers,pots_lost,ledges_landed,ledges_skipped_with_pot,best_heat," +
            "hook_kills,spark_kills,hurl_hits,blaze_meals,rope_bounces,hurt_by_blaze,hurt_by_enemies,lanterns_claimed";

        /// <summary>Tests point this elsewhere so their runs stay out of the real log.</summary>
        public static string FilePath { get; set; } = Path.Combine(Application.persistentDataPath, "playtest_log_2.csv");

        public static string Row(ClimbRun run, HookControl control, string end, float waitBefore)
        {
            RunStats stats = run.Stats;
            FormattableString row = $"{DateTime.UtcNow:s},{control},{run.Seed},{run.Height},{run.Seconds:F1},{end},{run.Hero.Hooks},{run.Hero.LongestChain},{run.Hero.EmptyTaps},{(waitBefore < 0f ? (float?)null : waitBefore):F1},{run.Pot.Banked},{stats.PotsAtLedges},{stats.PotsAtBraziers},{stats.PotsLost},{stats.LedgesLanded},{stats.LedgesSkipped},{stats.BestHeat},{stats.HookKills},{stats.SparkKills},{stats.HurlHits},{run.Blaze.Meals},{stats.RopeBounces},{stats.HurtByBlaze},{stats.HurtByEnemies},{stats.LanternsClaimed}";
            return FormattableString.Invariant(row);
        }

        public static void Append(string row)
        {
            try
            {
                if (!File.Exists(FilePath)) File.WriteAllText(FilePath, Header + "\n");
                File.AppendAllText(FilePath, row + "\n");
            }
            catch (IOException e)
            {
                Debug.LogWarning("Playtest log not saved: " + e.Message); // a full disk must not stop the game
            }
        }
    }
}
