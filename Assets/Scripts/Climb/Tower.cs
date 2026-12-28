using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    public sealed class Ledge
    {
        /// <summary>Middle of the top surface.</summary>
        public Vector2 Top { get; }
        public float HalfWidth { get; }
        public bool Brazier { get; }
        public bool Lit { get; internal set; }
        // Each ledge counts once in the run's measurements.
        internal bool Landed { get; set; }
        internal bool Passed { get; set; }

        public Ledge(Vector2 top, float halfWidth, bool brazier = false)
        {
            Top = top;
            HalfWidth = halfWidth;
            Brazier = brazier;
        }
    }

    /// <summary>Stacks hand-made rooms upward in random order: mirrored for variety, most from the current tier, the rest easier.</summary>
    public sealed class Tower
    {
        private const float FirstRoomY = 5f;
        private const int LongestMirrorStreak = 2;

        private readonly List<HookTarget> _targets = new();
        private readonly List<HookTarget> _rings = new();
        private readonly List<Enemy> _enemies = new();
        private readonly List<Ledge> _ledges = new();
        private readonly List<Vector2> _hiddenCoins = new();
        private readonly List<Room> _choices = new();
        private readonly SeededRng _rng;
        private readonly ClimbTuning _tuning;
        private float _nextRoomY = FirstRoomY;
        private float _nextBrazierY;
        private Room _lastRoom;
        private bool _lastMirror;
        private int _mirrorStreak;

        /// <summary>Everything the hook can pick.</summary>
        public IReadOnlyList<HookTarget> Targets => _targets;
        public IReadOnlyList<HookTarget> Rings => _rings;
        public IReadOnlyList<Enemy> Enemies => _enemies;
        public IReadOnlyList<Ledge> Ledges => _ledges;
        public IReadOnlyList<Vector2> HiddenCoins => _hiddenCoins;

        public Tower(uint seed, ClimbTuning tuning)
        {
            _rng = new SeededRng(seed);
            _tuning = tuning;
            _nextBrazierY = BrazierStep;
            _ledges.Add(new Ledge(Vector2.zero, tuning.shaftHalfWidth) { Landed = true, Passed = true });
            AddRing(new Vector2(0f, tuning.heroHalfHeight + 3f));
        }

        private float BrazierStep => _tuning.brazierEveryMeters / _tuning.metersPerUnit;

        public void BuildTo(float height)
        {
            while (_nextRoomY < height) AddRoom();
        }

        public void RemoveBelow(float height)
        {
            for (int i = _targets.Count - 1; i >= 0; i--)
                if (_targets[i].Gone || _targets[i].Position.y < height) _targets.RemoveAt(i);
            for (int i = _rings.Count - 1; i >= 0; i--)
                if (_rings[i].Position.y < height) _rings.RemoveAt(i);
            for (int i = _enemies.Count - 1; i >= 0; i--)
                if (_enemies[i].Gone || _enemies[i].Position.y < height) _enemies.RemoveAt(i);
            for (int i = _ledges.Count - 1; i >= 0; i--)
                if (_ledges[i].Top.y < height) _ledges.RemoveAt(i);
            for (int i = _hiddenCoins.Count - 1; i >= 0; i--)
                if (_hiddenCoins[i].y < height) _hiddenCoins.RemoveAt(i);
        }

        /// <summary>For things that are not part of a room, such as a fallen lantern.</summary>
        public void AddTarget(HookTarget target) => _targets.Add(target);

        public void TakeHiddenCoin(int index) => _hiddenCoins.RemoveAt(index);

        public bool RopeBlocked(Vector2 from, Vector2 to)
        {
            for (int i = 0; i < _enemies.Count; i++)
                if (_enemies[i].Type == EnemyKind.Thornball && Blocks(_enemies[i].Position, _enemies[i].Radius, from, to)) return true;
            return false;
        }

        public static bool Blocks(Vector2 center, float radius, Vector2 from, Vector2 to)
        {
            Vector2 rope = to - from;
            float along = rope.sqrMagnitude == 0f ? 0f : Mathf.Clamp01(Vector2.Dot(center - from, rope) / rope.sqrMagnitude);
            return Vector2.Distance(from + rope * along, center) < radius;
        }

        private void AddRoom()
        {
            int tier = _tuning.TierAt(_nextRoomY * _tuning.metersPerUnit);
            int wanted = tier == 0 || _rng.NextFloat() < _tuning.currentTierShare ? tier : _rng.NextInt(0, tier);
            _choices.Clear();
            foreach (Room candidate in _tuning.rooms.rooms)
                if (candidate.tier == wanted && candidate != _lastRoom) _choices.Add(candidate);
            Room room = _choices[_rng.NextInt(0, _choices.Count)];

            bool mirror = _rng.NextFloat() < 0.5f;
            if (_mirrorStreak >= LongestMirrorStreak) mirror = !_lastMirror;
            _mirrorStreak = mirror == _lastMirror ? _mirrorStreak + 1 : 1;
            _lastMirror = mirror;
            _lastRoom = room;

            Vector2 Place(Vector2 local) => new(mirror ? -local.x : local.x, local.y + _nextRoomY);
            foreach (Vector2 ring in room.rings) AddRing(Place(ring));
            foreach (LedgeSpot spot in room.ledges)
            {
                Vector2 top = Place(spot.top);
                bool brazier = top.y >= _nextBrazierY;
                if (brazier) _nextBrazierY += BrazierStep;
                _ledges.Add(new Ledge(top, spot.halfWidth, brazier));
            }
            foreach (EnemySpot spot in room.enemies)
            {
                var enemy = new Enemy(spot.type, Place(spot.at), tier, _rng.NextFloat(), _tuning);
                _enemies.Add(enemy);
                if (enemy.Hookable) _targets.Add(enemy);
            }
            foreach (Vector2 coin in room.hiddenCoins) _hiddenCoins.Add(Place(coin));
            _nextRoomY += room.height;
        }

        private void AddRing(Vector2 position)
        {
            var ring = new HookTarget(position);
            _rings.Add(ring);
            _targets.Add(ring);
        }
    }
}
