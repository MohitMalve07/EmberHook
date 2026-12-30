using System;

namespace EmberHook
{
    public static class WickWords
    {
        public static string Name(Wick wick) => wick switch
        {
            Wick.LongRope => "LONG ROPE",
            Wick.DoubleKnot => "DOUBLE KNOT",
            Wick.Wildfire => "WILDFIRE",
            Wick.TwinFlame => "TWIN FLAME",
            Wick.BowlingBall => "BOWLING BALL",
            Wick.BadTaste => "BAD TASTE",
            Wick.SpareCandle => "SPARE CANDLE",
            Wick.WarmHeart => "WARM HEART",
            Wick.SpringCoil => "SPRING COIL",
            Wick.MagnetTip => "MAGNET TIP",
            Wick.HotOil => "HOT OIL",
            Wick.SlowBurn => "SLOW BURN",
            Wick.LooseChange => "LOOSE CHANGE",
            Wick.ShortFuse => "SHORT FUSE",
            Wick.GlassLamp => "GLASS LAMP",
            _ => throw new ArgumentOutOfRangeException()
        };

        /// <summary>Short lines, narrow enough for a lane.</summary>
        public static string Effect(Wick wick, ClimbTuning tuning) => wick switch
        {
            Wick.LongRope => $"+{Percent(tuning.longRopeReach / tuning.hookReach)}%\nREACH",
            Wick.DoubleKnot => "STRIKES\nHIT 2",
            Wick.Wildfire => "+2 SPARKS\nPER KILL",
            Wick.TwinFlame => "+1 SPARK",
            Wick.BowlingBall => "THROWS\nPIERCE",
            Wick.BadTaste => $"BLAZE\nSINKS X{tuning.badTasteShove:0}",
            Wick.SpareCandle => "SURVIVE\n1 LAST HIT",
            Wick.WarmHeart => $"{tuning.warmHeartEvery} BRAZIERS:\n+1 FLAME",
            Wick.SpringCoil => $"+{Percent(tuning.springCoilLaunch / tuning.launchSpeed)}%\nLAUNCH",
            Wick.MagnetTip => "HOOKS PULL\nCOINS",
            Wick.HotOil => "FALLING\nJUNK BURNS",
            Wick.SlowBurn => "LAND: KEEP\nSOME HEAT",
            Wick.LooseChange => $"+{tuning.looseChangeCoins} COINS\nPER THROW",
            Wick.ShortFuse => "LEDGES X0,\nBRAZIER X4",
            Wick.GlassLamp => $"+{Percent(tuning.glassLampDamage - 1f)}%\nDAMAGE,\n-1 FLAME",
            _ => throw new ArgumentOutOfRangeException()
        };

        private static int Percent(float share) => (int)Math.Round(share * 100f);

        public static string Name(Fusion fusion) => fusion switch
        {
            Fusion.ChainLightning => "CHAIN LIGHTNING",
            Fusion.WreckingBall => "WRECKING BALL",
            Fusion.GoldFishing => "GOLD FISHING",
            Fusion.Lighthouse => "LIGHTHOUSE",
            _ => throw new ArgumentOutOfRangeException()
        };

        public static string Effect(Fusion fusion) => fusion switch
        {
            Fusion.ChainLightning => "STRIKES HIT ALL",
            Fusion.WreckingBall => "THROWN FOES GROW",
            Fusion.GoldFishing => "HOOKS GRAB GOLD",
            Fusion.Lighthouse => "WHITE HEAT: +1 BEAM",
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}
