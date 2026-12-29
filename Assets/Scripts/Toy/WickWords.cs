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

        public static string Effect(Wick wick) => wick switch
        {
            Wick.LongRope => "HOOK REACHES FARTHER",
            Wick.DoubleKnot => "STRIKES HIT TWO",
            Wick.Wildfire => "KILLS BURST INTO SPARKS",
            Wick.TwinFlame => "ONE MORE SPARK",
            Wick.BowlingBall => "THROWN FOES ROLL ON",
            Wick.BadTaste => "BLAZE SINKS TWICE AS FAR",
            Wick.SpareCandle => "SURVIVE ONE LAST HIT",
            Wick.WarmHeart => "3RD BRAZIER HEALS",
            Wick.SpringCoil => "HOOKS LAUNCH HIGHER",
            Wick.MagnetTip => "HOOKS PULL COINS",
            Wick.HotOil => "FALLING THINGS DRIP FIRE",
            Wick.SlowBurn => "LANDING KEEPS SOME HEAT",
            Wick.LooseChange => "THROWN FOES DROP COINS",
            Wick.ShortFuse => "ONLY BRAZIERS PAY: X4",
            Wick.GlassLamp => "STRONG SPARKS, 1 LESS FLAME",
            _ => throw new ArgumentOutOfRangeException()
        };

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
            Fusion.ChainLightning => "STRIKES ARC TO ALL",
            Fusion.WreckingBall => "THROWN FOES GROW",
            Fusion.GoldFishing => "HOOKS GRAB FAR GOLD",
            Fusion.Lighthouse => "WHITE HEAT SWEEPS A BEAM",
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}
