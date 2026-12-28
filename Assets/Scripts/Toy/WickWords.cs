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
            _ => "WARM HEART"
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
            _ => "3RD BRAZIER HEALS"
        };
    }
}
