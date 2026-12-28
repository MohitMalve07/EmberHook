using UnityEngine;

namespace EmberHook
{
    /// <summary>Chained hooks fill the pot. Landing pays it, and getting hurt loses it. Banked coins are always safe.</summary>
    public sealed class CoinPot
    {
        private const int GrowthEnds = 10;

        public int Held { get; private set; }
        public int Banked { get; private set; }

        /// <param name="chain">The chain including this hook.</param>
        public void HookRing(int chain) => Held += Mathf.Min(chain, GrowthEnds) / 2;

        public void HookEnemy(int chain) => Held += Mathf.Min(chain, GrowthEnds) + 2;

        public void Add(int coins) => Held += coins;

        /// <returns>What was really there to take.</returns>
        public int Steal(int coins)
        {
            int taken = Mathf.Min(coins, Held);
            Held -= taken;
            return taken;
        }

        public void Bank(int coins) => Banked += coins;

        /// <returns>The coins paid.</returns>
        public int Pay(bool twice)
        {
            int paid = twice ? Held * 2 : Held;
            Banked += paid;
            Held = 0;
            return paid;
        }

        public int Lose()
        {
            int lost = Held;
            Held = 0;
            return lost;
        }
    }
}
