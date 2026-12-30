namespace EmberHook
{
    /// <summary>What a playtest measures.</summary>
    public sealed class RunStats
    {
        public int LedgesLanded;
        /// <summary>Climbed past while carrying a pot: the choice this prototype tests.</summary>
        public int LedgesSkipped;
        public int PotsAtLedges;
        public int PotsAtBraziers;
        /// <summary>With or without a pot to pay.</summary>
        public int BraziersLit;
        public int PotsLost;
        /// <summary>Hooks that did damage, to enemies and bosses. One that only takes a shield off is none.</summary>
        public int Strikes;
        public int HookKills;
        public int SparkKills;
        /// <summary>Those of them with the lantern he came with, not with one that a room lent him.</summary>
        public int CarriedKills;
        public int HurlHits;
        public int RopeBounces;
        public int HurtByBlaze;
        public int HurtByEnemies;
        public int LanternsClaimed;
        public Heat BestHeat;
        public int Topples;
        public int ToppleHits;
        public int Singed;
        public int DoorsOpened;
        public int WickRowsSeen;
        public int CoinsStolen;
        public int BossesReached;
        public int BossesBeaten;
        /// <summary>All boss fights together.</summary>
        public float BossSeconds;
        public int HurtByBoss;
        public int SecondWinds;
        /// <summary>Candles that gave a flame back.</summary>
        public int CandlesTaken;
        /// <summary>The most enemies that one hook took: the one he threw and those it hit.</summary>
        public int BestThrow;
        /// <summary>The most coins he landed with at once.</summary>
        public int BestPot;
        /// <summary>His height until something hurt him.</summary>
        public int UnhurtMeters;
        public int BossesUnhurt;
        /// <summary>Counts every hit, also one that leaves the flames as they were, like the Spare Candle's.</summary>
        public int Hurts => HurtByBlaze + HurtByEnemies + HurtByBoss;
    }
}
