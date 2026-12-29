using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    public enum Wick
    {
        LongRope, DoubleKnot, Wildfire, TwinFlame, BowlingBall, BadTaste, SpareCandle, WarmHeart,
        SpringCoil, MagnetTip, HotOil, SlowBurn, LooseChange, ShortFuse, GlassLamp
    }

    public enum WickGroup { Hook, Lantern, Hurl, Survival, Risk }

    /// <summary>What two matching wicks become. Both keep their own power too.</summary>
    public enum Fusion { None, ChainLightning, WreckingBall, GoldFishing, Lighthouse }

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
        // In the order of the Wick enum.
        private static readonly WickGroup[] Groups =
        {
            WickGroup.Hook, WickGroup.Hook, WickGroup.Lantern, WickGroup.Lantern, WickGroup.Hurl, WickGroup.Hurl, WickGroup.Survival, WickGroup.Survival,
            WickGroup.Hook, WickGroup.Hook, WickGroup.Lantern, WickGroup.Lantern, WickGroup.Hurl, WickGroup.Risk, WickGroup.Risk
        };

        private static readonly (Wick one, Wick other, Fusion fusion)[] Pairs =
        {
            (Wick.DoubleKnot, Wick.Wildfire, Fusion.ChainLightning), (Wick.BowlingBall, Wick.BadTaste, Fusion.WreckingBall),
            (Wick.LongRope, Wick.MagnetTip, Fusion.GoldFishing), (Wick.SlowBurn, Wick.TwinFlame, Fusion.Lighthouse)
        };

        private readonly List<Wick> _burning = new();
        private readonly SeededRng _rng;

        public IReadOnlyList<Wick> Burning => _burning;

        // Its own random stream, so taking a wick never changes the tower.
        public WickSet(uint seed) => _rng = new SeededRng(seed ^ 0x5EED1E55u);

        public bool Has(Wick wick) => _burning.Contains(wick);

        public void Light(Wick wick) => _burning.Add(wick);

        public bool Has(Fusion fusion)
        {
            foreach ((Wick one, Wick other, Fusion made) in Pairs)
                if (made == fusion) return Has(one) && Has(other);
            return false;
        }

        public int Fusions
        {
            get
            {
                int made = 0;
                foreach ((_, _, Fusion fusion) in Pairs)
                    if (Has(fusion)) made++;
                return made;
            }
        }

        /// <summary>The fusion this wick would make with one that burns already.</summary>
        public Fusion Completes(Wick wick)
        {
            foreach ((Wick one, Wick other, Fusion made) in Pairs)
                if (wick == one && Has(other) || wick == other && Has(one)) return made;
            return Fusion.None;
        }

        public static WickGroup Group(Wick wick) => Groups[(int)wick];

        /// <summary>With half of a pair burning, the other half is always offered: a run sees few rows.</summary>
        /// <returns>Three wicks from three groups while that is possible, or null when too few are left.</returns>
        public Wick[] Offer()
        {
            var left = new List<Wick>();
            for (int i = 0; i < Groups.Length; i++)
                if (!Has((Wick)i)) left.Add((Wick)i);
            if (left.Count < WickRow.Lanes) return null;

            var offer = new Wick[WickRow.Lanes];
            List<Wick> halves = left.FindAll(w => Completes(w) != Fusion.None);
            for (int lane = 0; lane < WickRow.Lanes; lane++)
            {
                int start = _rng.NextInt(0, left.Count), pick = start;
                for (int i = 0; i < left.Count; i++)
                {
                    int next = (start + i) % left.Count;
                    if (!GroupOffered(offer, lane, left[next])) { pick = next; break; }
                }
                if (lane == 0 && halves.Count > 0) pick = left.IndexOf(halves[start % halves.Count]);
                offer[lane] = left[pick];
                left.RemoveAt(pick);
            }
            if (halves.Count == 0) return offer;
            int to = _rng.NextInt(0, WickRow.Lanes); // or the other half would always hang on the left
            (offer[0], offer[to]) = (offer[to], offer[0]);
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
