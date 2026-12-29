using System;
using UnityEngine;

namespace EmberHook
{
    /// <summary>What coins make better for good. The save keeps these by number, so new ones go at the end.</summary>
    public enum UpgradeKind { CoinMagnet, SparkPower, ExtraFlame, LongArm, HardHitter, HeavyThrow, DeepPot, WarmStart }

    [Serializable]
    public struct UpgradeNumbers
    {
        [Tooltip("Units, coins, flames or a share, whatever it raises. For Warm Start, the chain a run begins with.")]
        public float perLevel;
        [Tooltip("How often he must do in one run what it improves. 0: for sale from the start.")]
        public int needs;
        [Tooltip("One for each level.")]
        public int[] prices;

        public UpgradeNumbers(float perLevel, int needs, params int[] prices)
        {
            this.perLevel = perLevel;
            this.needs = needs;
            this.prices = prices;
        }
    }
}
