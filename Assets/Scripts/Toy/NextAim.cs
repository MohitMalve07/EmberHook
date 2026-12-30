using System;
using UnityEngine;

namespace EmberHook
{
    /// <summary>The one thing the results name, chosen from everything he works for.</summary>
    public readonly struct NextAim
    {
        private const int CloseMeters = 100;
        private const float CloseFight = 0.5f;

        /// <summary>What kind of thing it is.</summary>
        public readonly string Head;
        public readonly string Words;
        /// <summary>How much is done, in numbers. It may be empty.</summary>
        public readonly string Count;
        /// <summary>0 to 1.</summary>
        public readonly float Share;
        /// <summary>This run nearly made it.</summary>
        public readonly bool Close;
        /// <summary>Where he can buy it right now, or null.</summary>
        public readonly GameScreen? Shop;

        private NextAim(string head, string words, string count, float share, bool close = false, GameScreen? shop = null)
        {
            Head = head;
            Words = words;
            Count = count;
            Share = Mathf.Clamp01(share);
            Close = close;
            Shop = shop;
        }

        /// <summary>What he just missed. Then what this run can pay. Then whatever is nearest.</summary>
        /// <param name="before">The save from before the run.</param>
        /// <param name="after">The same with the run.</param>
        public static NextAim For(ClimbRun run, PlayerSave before, PlayerSave after, ClimbTuning tuning)
        {
            NextGoal goal = NextGoal.For(run.Height, run.Tower.Boss, run.Fight != null, tuning);
            var tower = new NextAim("NEXT", goal.Words, "", goal.Share, goal.At == 0 ? goal.Share >= CloseFight : goal.At - run.Height <= CloseMeters);
            if (tower.Close) return tower;
            int missed = before.bestHeight - run.Height;
            if (before.runs > 0 && missed is >= 0 and <= CloseMeters)
                return new NextAim("YOUR BEST", $"BEAT {AvatarWords.Number(before.bestHeight)} M", "", (float)run.Height / (before.bestHeight + 1), true);

            foreach (UpgradeKind kind in Upgrades.All)
                if (after.CanBuy(kind, tuning) && !before.CanBuy(kind, tuning)) return new NextAim("YOU CAN BUY", UpgradeWords.Name(kind), "", 1f, false, GameScreen.Upgrades);
            foreach (LanternKind kind in Enum.GetValues(typeof(LanternKind)))
                if (after.CanBuy(kind, tuning) && !before.CanBuy(kind, tuning)) return new NextAim("YOU CAN BUY", LanternWords.Name(kind) + " LANTERN", "", 1f, false, GameScreen.Lanterns);
            if (after.CanMaster(after.Carried, tuning) && !before.CanMaster(after.Carried, tuning))
                return new NextAim("YOU CAN BUY", LanternWords.Mastery(after.Carried), "", 1f, false, GameScreen.Lanterns);
            return Nearest(tower, after, tuning);
        }

        private static NextAim Nearest(NextAim best, PlayerSave save, ClimbTuning tuning)
        {
            void Offer(string head, string words, int done, int needs)
            {
                if (done >= needs || (float)done / needs <= best.Share) return; // what he could buy all along is no news
                best = new NextAim(head, words, $"{AvatarWords.Number(done)}/{AvatarWords.Number(needs)}", (float)done / needs);
            }

            foreach (UpgradeKind kind in Upgrades.All)
                if (save.IsOpen(kind, tuning) && !save.IsFull(kind, tuning)) Offer("NEXT UPGRADE", UpgradeWords.Name(kind), save.coins, save.Price(kind, tuning));
            foreach (LanternKind kind in Enum.GetValues(typeof(LanternKind)))
                if (!save.Owns(kind) && save.bestHeight >= tuning.lanterns[(int)kind].unlockMeters)
                    Offer("NEXT LANTERN", LanternWords.Name(kind) + " LANTERN", save.coins, tuning.lanterns[(int)kind].price);
            LanternKind used = save.Carried;
            int step = save.Mastery(used, tuning);
            if (save.IsMasteryOpen(used, tuning)) Offer("NEXT MASTERY", LanternWords.Mastery(used), save.coins, tuning.masteryPrices[step]);
            else if (!save.IsMastered(used, tuning)) Offer(LanternWords.Mastery(used), LanternWords.MasteryTask(tuning.masteryFoes[step]), save.Sparked(used), tuning.masteryFoes[step]);
            foreach (AvatarKind kind in Avatars.All)
                if (!save.Has(kind)) Offer("NEXT AVATAR", AvatarWords.Task(kind, tuning), Avatars.Done(kind, save), tuning.avatarNeeds[(int)kind]);
            if (Windows.Closest(save) is { } window) Offer("NEXT WINDOW", Windows.Words(window), save.Done(Windows.All[window].feat), Windows.All[window].needs);
            foreach (DailyTask task in save.tasks) Offer("DAILY TASK", task.Words, task.done, task.needs);
            return best;
        }
    }
}
