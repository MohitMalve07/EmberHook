using System;

namespace EmberHook
{
    public static class UpgradeWords
    {
        public static string Name(UpgradeKind kind) => kind switch
        {
            UpgradeKind.CoinMagnet => "COIN MAGNET",
            UpgradeKind.SparkPower => "SPARK POWER",
            UpgradeKind.ExtraFlame => "EXTRA FLAME",
            UpgradeKind.LongArm => "LONG ARM",
            UpgradeKind.HardHitter => "HARD HITTER",
            UpgradeKind.HeavyThrow => "HEAVY THROW",
            UpgradeKind.DeepPot => "DEEP POT",
            UpgradeKind.WarmStart => "WARM START",
            _ => throw new ArgumentOutOfRangeException()
        };

        /// <summary>What one level gives.</summary>
        public static string Effect(UpgradeKind kind, float perLevel)
        {
            FormattableString words = kind switch
            {
                UpgradeKind.CoinMagnet => $"+{perLevel:0.##} RANGE",
                UpgradeKind.SparkPower => $"+{perLevel * 100f:0}% DAMAGE",
                UpgradeKind.ExtraFlame => $"+{perLevel:0} FLAME",
                UpgradeKind.LongArm => $"+{perLevel:0.##} REACH",
                UpgradeKind.HardHitter => $"+{perLevel:0} STRIKE",
                UpgradeKind.HeavyThrow => $"+{perLevel:0.##} SHOVE",
                UpgradeKind.DeepPot => $"+{perLevel * 100f:0}% POT",
                UpgradeKind.WarmStart => $"START WARM",
                _ => throw new ArgumentOutOfRangeException()
            };
            return FormattableString.Invariant(words);
        }

        /// <summary>What puts it up for sale.</summary>
        public static string Task(UpgradeKind kind, int needs) => kind switch
        {
            UpgradeKind.LongArm => $"REACH X{needs} CHAIN",
            UpgradeKind.HardHitter => $"{needs} STRIKES IN 1 RUN",
            UpgradeKind.HeavyThrow => $"HURL {needs} FOES IN 1 RUN",
            UpgradeKind.DeepPot => $"{needs} BRAZIERS IN 1 RUN",
            UpgradeKind.WarmStart => "REACH WHITE HEAT",
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}
