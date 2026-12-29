using System;
using System.Collections.Generic;

namespace EmberHook
{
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
