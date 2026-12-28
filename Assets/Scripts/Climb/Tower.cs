using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    public readonly struct Ledge
    {
        /// <summary>Middle of the top surface.</summary>
        public readonly Vector2 Top;
        public readonly float HalfWidth;

        public Ledge(Vector2 top, float halfWidth)
        {
            Top = top;
            HalfWidth = halfWidth;
        }
    }

    /// <summary>
    /// Endless rings and ledges for the toy. Every ring and ledge has another ring in reach, and forks offer a real choice.
    /// </summary>
    public sealed class Tower
    {
        private readonly List<HookTarget> _rings = new();
        private readonly List<Ledge> _ledges = new();
        private readonly SeededRng _rng;
        private readonly ClimbTuning _tuning;
        private Vector2 _lastRing;
        private int _ringsToLedge;

        public IReadOnlyList<HookTarget> Rings => _rings;
        public IReadOnlyList<Ledge> Ledges => _ledges;

        public Tower(uint seed, ClimbTuning tuning)
        {
            _rng = new SeededRng(seed);
            _tuning = tuning;
            _ledges.Add(new Ledge(Vector2.zero, tuning.shaftHalfWidth));
            _lastRing = new Vector2(0f, tuning.heroHalfHeight + 3f);
            _rings.Add(new HookTarget(_lastRing));
            _ringsToLedge = _rng.NextInt(tuning.ledgeEveryMin, tuning.ledgeEveryMax + 1);
        }

        public void BuildTo(float height)
        {
            while (_lastRing.y < height) AddRing();
        }

        public void RemoveBelow(float height)
        {
            // Both lists are built from the bottom up.
            while (_rings.Count > 0 && _rings[0].Position.y < height) _rings.RemoveAt(0);
            while (_ledges.Count > 0 && _ledges[0].Top.y < height) _ledges.RemoveAt(0);
        }

        private void AddRing()
        {
            Vector2 previous = _lastRing;
            float rise = Range(_tuning.ringRiseMin, _tuning.ringRiseMax);
            float side = Mathf.Sqrt(_tuning.ringLinkMax * _tuning.ringLinkMax - rise * rise);
            float limit = _tuning.shaftHalfWidth - _tuning.ringWallMargin;
            float x = Range(Mathf.Max(-limit, previous.x - side), Mathf.Min(limit, previous.x + side));
            _lastRing = new Vector2(x, previous.y + rise);

            AddFork(previous, limit);
            _rings.Add(new HookTarget(_lastRing));

            if (--_ringsToLedge > 0) return;
            _ringsToLedge = _rng.NextInt(_tuning.ledgeEveryMin, _tuning.ledgeEveryMax + 1);
            float half = Range(_tuning.ledgeHalfWidthMin, _tuning.ledgeHalfWidthMax);
            float ledgeX = Mathf.Clamp(_lastRing.x + Range(-2f, 2f), -_tuning.shaftHalfWidth + half, _tuning.shaftHalfWidth - half);
            _ledges.Add(new Ledge(new Vector2(ledgeX, _lastRing.y - Range(2.2f, 3.2f)), half));
        }

        /// <summary>A second ring beside the newest one, close enough to compete with it and still linked to the path.</summary>
        private void AddFork(Vector2 previous, float limit)
        {
            bool wanted = _rng.NextFloat() < _tuning.forkChance;
            float x = _lastRing.x + (_lastRing.x > 0f ? -1f : 1f) * Range(2f, 4f);
            float y = _lastRing.y + Range(-1f, -0.2f); // below the main ring, so that ring is the fork's way on
            var fork = new Vector2(x, y);
            if (!wanted || Mathf.Abs(x) > limit) return;
            if (Vector2.Distance(previous, fork) > _tuning.ringLinkMax || Vector2.Distance(fork, _lastRing) > _tuning.ringLinkMax) return;
            _rings.Add(new HookTarget(fork));
        }

        private float Range(float min, float max) => min + (max - min) * _rng.NextFloat();
    }
}
