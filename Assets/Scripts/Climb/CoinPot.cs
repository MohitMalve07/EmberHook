using UnityEngine;

namespace EmberHook
{
    /// <summary>Chained hooks fill the pot. Landing pays it, and getting hurt loses it. Banked coins are always safe.</summary>
    public sealed class CoinPot
    {
        private const int GrowthEnds = 10;
        private readonly float _bonus;
        private float _rest; // the part of a coin that a small pot could not pay goes on top of the next one

        public int Held { get; private set; }
        public int Banked { get; private set; }

        /// <param name="bonus">Share that every pot pays on top.</param>
        public CoinPot(float bonus = 0f) => _bonus = bonus;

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
        public int Pay(int times)
        {
            float extra = Held * times * _bonus + _rest;
            int whole = Mathf.FloorToInt(extra + 0.001f);
            _rest = extra - whole;
            int paid = Held * times + whole;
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
