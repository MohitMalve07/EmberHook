using System;

namespace EmberHook
{
    /// <summary>Where the player may choose an ad. Saved by number, so only add at the end.</summary>
    public enum AdPlace { SecondWind, DoubleCoins, HeadStart, LanternLoan, NightCrate }

    /// <summary>Whoever plays the ads. Nothing else in the game knows which service that is.</summary>
    public interface IAdService
    {
        /// <summary>An ad could start right now.</summary>
        bool Ready { get; }

        /// <param name="done">Called once, when the ad is gone. True only when it was seen to its end.</param>
        void Show(AdPlace place, Action<bool> done);
    }
}
