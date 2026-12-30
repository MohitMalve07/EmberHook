using System.Collections.Generic;

namespace EmberHook
{
    /// <summary>In the order of the small pictures on the results.</summary>
    public enum NewsKind { Window, Task, Lantern, Upgrade }

    /// <summary>What one run changed for good. Avatars are missing here, because each has a show of its own.</summary>
    public sealed class RunNews
    {
        private readonly List<(NewsKind kind, string words)> _lines = new();

        public IReadOnlyList<(NewsKind kind, string words)> Lines => _lines;
        /// <summary>Higher than ever. Never on the first run, which has nothing to beat.</summary>
        public bool NewBest { get; }
        public int Best { get; }

        /// <param name="before">The save from before the run.</param>
        /// <param name="after">The same with the run.</param>
        public RunNews(PlayerSave before, PlayerSave after, ClimbTuning tuning)
        {
            Best = after.bestHeight;
            NewBest = before.runs > 0 && after.bestHeight > before.bestHeight;
            for (int i = 0; i < after.tasks.Count; i++)
                if (after.tasks[i].Finished && !before.tasks[i].Finished) _lines.Add((NewsKind.Task, $"+{after.tasks[i].coins}  {after.tasks[i].Words}"));
            for (int i = before.windows.Count; i < after.windows.Count; i++)
                _lines.Add((NewsKind.Window, $"+{Windows.Coins(after.windows[i], tuning)}  {Windows.Words(after.windows[i])}"));
            for (int i = 0; i < tuning.lanterns.Length; i++)
            {
                int at = tuning.lanterns[i].unlockMeters;
                if (at > before.bestHeight && at <= after.bestHeight) _lines.Add((NewsKind.Lantern, $"FOR SALE: {LanternWords.Name((LanternKind)i)}"));
            }
            LanternKind used = after.Carried;
            if (after.IsMasteryOpen(used, tuning) && !before.IsMasteryOpen(used, tuning)) _lines.Add((NewsKind.Lantern, $"FOR SALE: {LanternWords.Mastery(used)}"));
            for (int i = before.earned.Count; i < after.earned.Count; i++)
                _lines.Add((NewsKind.Upgrade, $"FOR SALE: {UpgradeWords.Name(after.earned[i])}"));
        }
    }
}
