using System;

namespace EmberHook
{
    /// <summary>Where the player may choose an ad. Saved by number, so only add at the end.</summary>
    public enum AdPlace { SecondWind, DoubleCoins, HeadStart, LanternLoan, NightCrate }

    /// <summary>
    /// Whoever plays the ads. Nothing else in the game knows which service that is: a real one is one class with this interface.
    /// The game waits for the answer, so it must come for every ad, also for one that failed to load, broke off or was closed.
    /// </summary>
    public interface IAdService
    {
        /// <summary>An ad could start right now.</summary>
        bool Ready { get; }

        /// <param name="done">Call it on Unity's main thread when the ad is gone. True only when the service says that the reward is earned. A second call changes nothing.</param>
        void Show(AdPlace place, Action<bool> done);
    }
}
