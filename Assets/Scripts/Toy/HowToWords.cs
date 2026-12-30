using System;

namespace EmberHook
{
    public enum HowToPage { Tilt, Hook, Fight, Flames, Goal }

    /// <summary>The help, in as few words as it takes. The first runs teach without any, this is to look it up.</summary>
    public static class HowToWords
    {
        /// <summary>The most lines a page can have.</summary>
        public const int Rows = 4;

        public static string Title(HowToPage page) => page.ToString().ToUpperInvariant();

        /// <summary>Each stands beside a small picture.</summary>
        public static string[] Lines(HowToPage page, ClimbTuning tuning) => page switch
        {
            HowToPage.Tilt => new[] { "TILT TO STEER", "A SMALL TILT IS ENOUGH", "TUNE IT IN SETTINGS" },
            HowToPage.Hook => new[] { "CYAN GLOW? TAP TO HOOK", "RINGS: HOLD TO SWING", "DO NOT LAND: CHAIN GROWS" },
            HowToPage.Fight => new[] { "SPARKS FIRE ON THEIR OWN", "HOOK A FOE TO HURL IT", "HOOKS PULL SHIELDS OFF", "BOSS: HOOK WHAT IS CYAN" },
            HowToPage.Flames => new[] { "HIT: -1 FLAME, POT LOST", "CANDLE: +1 FLAME", "BEAT A BOSS: +1 FLAME", "NO FLAMES: RUN OVER" },
            HowToPage.Goal => new[] { "CLIMB! THE BLAZE FOLLOWS", "LAND TO BANK THE POT", $"WICKS FROM {AvatarWords.Number((int)tuning.firstWickMeters)} M: POWERS", "COINS BUY UPGRADES" },
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}
