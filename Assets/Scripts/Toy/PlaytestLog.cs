using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace EmberHook
{
    /// <summary>Appends one line per run to a CSV file on the device.</summary>
    public static class PlaytestLog
    {
        private const string Header = "utc,control,seed,height_m,seconds,end,hooks,longest_chain,empty_taps,wait_before_run_s";

        /// <summary>Tests point this elsewhere so their runs stay out of the real log.</summary>
        public static string FilePath { get; set; } = Path.Combine(Application.persistentDataPath, "playtest_log.csv");

        public static string Row(ClimbRun run, HookControl control, string end, float waitBefore) =>
            string.Join(",",
                DateTime.UtcNow.ToString("s", CultureInfo.InvariantCulture),
                control,
                run.Seed.ToString(CultureInfo.InvariantCulture),
                run.Height.ToString(CultureInfo.InvariantCulture),
                run.Seconds.ToString("F1", CultureInfo.InvariantCulture),
                end,
                run.Hero.Hooks.ToString(CultureInfo.InvariantCulture),
                run.Hero.LongestChain.ToString(CultureInfo.InvariantCulture),
                run.Hero.EmptyTaps.ToString(CultureInfo.InvariantCulture),
                waitBefore < 0f ? "" : waitBefore.ToString("F1", CultureInfo.InvariantCulture));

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
