using System;
using System.Collections.Generic;

namespace EmberHook
{
    /// <summary>
    /// What one ad pays. It is fixed and checked before the ad starts, and Offer is the only way to get one,
    /// so neither a button nor an ad service can name an amount.
    /// </summary>
    public readonly struct Reward
    {
        public readonly AdPlace Place;
        /// <summary>The coins, the lantern or the wick. 0 for a Second Wind.</summary>
        public readonly int What;
        /// <summary>The day it counts for. The ad may end after midnight.</summary>
        public readonly int Day;

        private Reward(AdPlace place, int what, int day)
        {
            Place = place;
            What = what;
            Day = day;
        }

        /// <param name="run">For a Second Wind the run that just ended, for Double Coins the finished one. Otherwise it may be null.</param>
        /// <param name="lane">Which of the three wicks, for a Head Start.</param>
        /// <returns>Null when there is nothing to give, or today's are used up.</returns>
        public static Reward? Offer(AdPlace place, PlayerSave save, ClimbRun run, ClimbTuning tuning, int today, int lane = 0)
        {
            if (save.AdsLeft(place, tuning, today) <= 0) return null;
            int? what = null;
            switch (place)
            {
                case AdPlace.SecondWind when run is { Ended: true } && run.Stats.SecondWinds == 0:
                    what = 0;
                    break;
                case AdPlace.DoubleCoins when run != null && run.Pot.Banked > 0:
                    what = run.Pot.Banked;
                    break;
                case AdPlace.LanternLoan when Rewards.Loan(save, today) != LanternKind.Tallow:
                    what = (int)Rewards.Loan(save, today);
                    break;
                case AdPlace.NightCrate:
                    what = tuning.crateCoins;
                    break;
                // Not in the first runs: the fixed opening teaches the hook, and the first wick is met at its own height.
                case AdPlace.HeadStart when save.firstWicks.Count == 0 && save.runs >= tuning.openingRuns:
                    what = (int)Rewards.FirstWicks(save, today)[lane];
                    break;
            }
            return what is { } amount ? new Reward(place, amount, today) : null;
        }
    }

    /// <summary>What the ads offer today. It changes only with the day and with each ad used, so closing and opening again never deals new ones.</summary>
    public static class Rewards
    {
        // shortcut: trusts the phone's clock, so setting it ahead gives new ads. Ask a server if that ever costs money
        public static int Today => (int)(DateTime.Now.Date - DateTime.UnixEpoch).TotalDays;

        /// <summary>The lantern he may borrow for one run. They take turns.</summary>
        /// <returns>The Tallow when there is none to lend, or one is lent already.</returns>
        public static LanternKind Loan(PlayerSave save, int today)
        {
            List<LanternKind> kinds = save.NotOwned();
            return save.loan != LanternKind.Tallow || kinds.Count == 0 ? LanternKind.Tallow : kinds[(today + save.AdsUsed(AdPlace.LanternLoan, today)) % kinds.Count];
        }

        /// <summary>The three wicks he may choose one of. Its own random stream, so the tower stays as it is.</summary>
        public static Wick[] FirstWicks(PlayerSave save, int today) =>
            new WickSet((uint)(today * 16 + save.AdsUsed(AdPlace.HeadStart, today))).Offer();
    }
}
