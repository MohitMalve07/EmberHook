using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>Two per group, in the order Hook, Lantern, Hurl, Survival.</summary>
    public enum Wick { LongRope, DoubleKnot, Wildfire, TwinFlame, BowlingBall, BadTaste, SpareCandle, WarmHeart }

    /// <summary>Three wicks hanging across the shaft, sinking slowly. The hero takes the one whose lane they pass through.</summary>
    public sealed class WickRow
    {
        public const int Lanes = 3;
        private readonly Wick[] _wicks;

        public IReadOnlyList<Wick> Wicks => _wicks;
        public float Y { get; private set; }

        public WickRow(float y, Wick[] wicks)
        {
            Y = y;
            _wicks = wicks;
        }

        public void Sink(float distance) => Y -= distance;

        public static int LaneAt(float x, float shaftHalfWidth) =>
            Mathf.Clamp(Mathf.FloorToInt((x + shaftHalfWidth) / (2f * shaftHalfWidth) * Lanes), 0, Lanes - 1);

        public static float LaneX(int lane, float shaftHalfWidth) => (lane - 1) * 2f * shaftHalfWidth / Lanes;
    }

    /// <summary>The wicks burning in this run, and what the next row offers.</summary>
    public sealed class WickSet
    {
        private const int Kinds = 8;
        private readonly List<Wick> _burning = new();
        private readonly SeededRng _rng;

        public IReadOnlyList<Wick> Burning => _burning;

        // Its own random stream, so taking a wick never changes the tower.
        public WickSet(uint seed) => _rng = new SeededRng(seed ^ 0x5EED1E55u);

        public bool Has(Wick wick) => _burning.Contains(wick);

        public void Light(Wick wick) => _burning.Add(wick);

        public static int Group(Wick wick) => (int)wick / 2;

        /// <returns>Three wicks from three groups while that is possible, or null when too few are left.</returns>
        public Wick[] Offer()
        {
            var left = new List<Wick>();
            for (int i = 0; i < Kinds; i++)
                if (!Has((Wick)i)) left.Add((Wick)i);
            if (left.Count < WickRow.Lanes) return null;

            var offer = new Wick[WickRow.Lanes];
            for (int lane = 0; lane < WickRow.Lanes; lane++)
            {
                int start = _rng.NextInt(0, left.Count), pick = start;
                for (int i = 0; i < left.Count; i++)
                {
                    int next = (start + i) % left.Count;
                    if (!GroupOffered(offer, lane, left[next])) { pick = next; break; }
                }
                offer[lane] = left[pick];
                left.RemoveAt(pick);
            }
            return offer;
        }

        private static bool GroupOffered(Wick[] offer, int lanes, Wick wick)
        {
            for (int i = 0; i < lanes; i++)
                if (Group(offer[i]) == Group(wick)) return true;
            return false;
        }
    }
}
