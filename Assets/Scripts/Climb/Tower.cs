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
        /// <summary>Burns away after the first landing. Braziers are stone and stay.</summary>
        public bool Wooden { get; }
        public bool Burning { get; internal set; }
        internal float BurnedFor { get; set; }
        // Each ledge counts once in the run's measurements.
        internal bool Landed { get; set; }
        internal bool Passed { get; set; }

        public Ledge(Vector2 top, float halfWidth, bool brazier = false, bool wooden = false)
        {
            Top = top;
            HalfWidth = halfWidth;
            Brazier = brazier;
            Wooden = wooden;
        }
    }

    /// <summary>Stacks hand-made rooms upward in random order: mirrored for variety, most from the current tier, the rest easier.</summary>
    public sealed class Tower
    {
        /// <summary>RoomFor looks this far around.</summary>
        public const float WidestClear = 3.5f;
        private const float FirstRoomY = 5f;
        private const int LongestMirrorStreak = 2;

        private readonly List<HookTarget> _targets = new();
        private readonly List<HookTarget> _rings = new();
        private readonly List<Enemy> _enemies = new();
        private readonly List<Ledge> _ledges = new();
        private readonly List<Vector2> _hiddenCoins = new();
        private readonly List<Topple> _topples = new();
        private readonly List<HookTarget> _doors = new();
        private readonly Queue<Room> _opening = new();
        private readonly List<Room> _choices = new();
        private readonly SeededRng _rng;
        private readonly ClimbTuning _tuning;
        private float _clock;
        private float _nextRoomY = FirstRoomY;
        private float _nextBrazierY;
        private float _nextBossY;
        private float _nextSpecialY = float.MaxValue;
        private int _nextSpecial;
        private Room _lastRoom;
        private bool _lastMirror;
        private int _mirrorStreak;

        /// <summary>Everything the hook can pick.</summary>
        public IReadOnlyList<HookTarget> Targets => _targets;
        public IReadOnlyList<HookTarget> Rings => _rings;
        public IReadOnlyList<Enemy> Enemies => _enemies;
        public IReadOnlyList<Ledge> Ledges => _ledges;
        public IReadOnlyList<Vector2> HiddenCoins => _hiddenCoins;
        public IReadOnlyList<Topple> Topples => _topples;
        public IReadOnlyList<HookTarget> SecretDoors => _doors;
        /// <summary>The boss of the arena built last, or null. Nothing is built above it until it is beaten.</summary>
        public Boss Boss { get; private set; }
        /// <summary>Where the rooms that teach the hook end.</summary>
        public float TaughtTo { get; }

        /// <param name="opening">Starts with the fixed rooms that teach the hook.</param>
        public Tower(uint seed, ClimbTuning tuning, bool opening = false)
        {
            _rng = new SeededRng(seed);
            _tuning = tuning;
            _nextBrazierY = BrazierStep;
            _nextBossY = tuning.bossMeters / tuning.metersPerUnit;
            if (tuning.rooms.special.Length > 0)
            {
                _nextSpecial = _rng.NextInt(0, tuning.rooms.special.Length);
                _nextSpecialY = SpecialY(0f);
            }
            if (opening)
                foreach (string name in tuning.rooms.opening) _opening.Enqueue(tuning.rooms.Find(name));
            TaughtTo = _nextRoomY;
            foreach (Room room in _opening) TaughtTo += room.height;
            _ledges.Add(new Ledge(Vector2.zero, tuning.shaftHalfWidth) { Landed = true, Passed = true });
            AddRing(new Vector2(0f, tuning.heroHalfHeight + 3f));
        }

        private float BrazierStep => _tuning.brazierEveryMeters / _tuning.metersPerUnit;

        private float SpecialY(float floorMeters) =>
            (floorMeters + Mathf.Lerp(_tuning.specialFromMeters, _tuning.specialToMeters, _rng.NextFloat())) / _tuning.metersPerUnit;

        public void BuildTo(float height)
        {
            while (_nextRoomY < height && (Boss == null || Boss.Beaten))
            {
                if (_nextRoomY >= _nextBossY) AddArena();
                else AddRoom();
            }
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
            for (int i = _topples.Count - 1; i >= 0; i--)
                if (_topples[i].Body.y < height) RemoveTopple(i);
            for (int i = _doors.Count - 1; i >= 0; i--)
                if (_doors[i].Gone || _doors[i].Position.y < height) _doors.RemoveAt(i);
        }

        /// <summary>For things that are not part of a room, such as a fallen lantern.</summary>
        public void AddTarget(HookTarget target) => _targets.Add(target);

        /// <summary>Whether something more to hook can hang here: clear of everything else, and with a ring to hook it from.</summary>
        public bool RoomFor(Vector2 at)
        {
            const float clear = 1.8f;
            foreach (HookTarget target in _targets)
                if (Vector2.Distance(target.Position, at) < clear + (target.Gear != null ? _tuning.gearRadius : 0f)) return false;
            foreach (Enemy enemy in _enemies)
                if (Vector2.Distance(enemy.Position, at) < (enemy.Type == EnemyKind.Thornball ? WidestClear : clear)) return false;
            foreach (Topple topple in _topples)
                if (Mathf.Abs(topple.Body.x - at.x) < clear + topple.HalfWidth && Mathf.Abs(topple.Body.y - at.y) < clear) return false;
            foreach (Ledge ledge in _ledges)
                if (Mathf.Abs(ledge.Top.x - at.x) < ledge.HalfWidth + 0.5f && Mathf.Abs(ledge.Top.y - at.y) < clear) return false;
            // He flies up from a ring and steers over on the way.
            return _rings.Exists(r => at.y - r.Position.y is > 2f and < 5f && Mathf.Abs(at.x - r.Position.x) < 2.5f);
        }

        /// <summary>Moves everything that rides on a gear.</summary>
        public void TurnGears(float dt)
        {
            _clock += dt;
            foreach (HookTarget target in _targets)
                if (target.Gear != null) target.Position = target.Gear.Ride(_clock, _tuning);
        }

        public void StepChests()
        {
            foreach (HookTarget target in _targets) (target as Chest)?.Step();
        }

        private void PutOnGear(HookTarget target, int index)
        {
            target.Gear = new Gear(target.Position, index, _tuning);
            target.Position = target.Gear.Ride(_clock, _tuning);
        }

        public void AddRing(Vector2 position) => AddRing(new HookTarget(position));

        private void AddRing(HookTarget ring)
        {
            _rings.Add(ring);
            _targets.Add(ring);
        }

        public void RemoveLedge(Ledge ledge) => _ledges.Remove(ledge);

        public void TakeHiddenCoin(int index) => _hiddenCoins.RemoveAt(index);

        public bool RopeBlocked(Vector2 from, Vector2 to)
        {
            for (int i = 0; i < _enemies.Count; i++)
                if (!_enemies[i].Gone && _enemies[i].Type == EnemyKind.Thornball && Blocks(_enemies[i].Position, _enemies[i].Radius, from, to)) return true;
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
            if (_opening.Count > 0)
            {
                Place(_opening.Dequeue(), tier, false);
                return;
            }
            Room room = _nextRoomY >= _nextSpecialY ? TakeSpecial() : Choose(tier);

            bool mirror = _rng.NextFloat() < 0.5f;
            if (_mirrorStreak >= LongestMirrorStreak) mirror = !_lastMirror;
            _mirrorStreak = mirror == _lastMirror ? _mirrorStreak + 1 : 1;
            _lastMirror = mirror;

            Place(room, tier, mirror);
        }

        private Room TakeSpecial()
        {
            Room[] special = _tuning.rooms.special;
            _nextSpecialY = SpecialY((_tuning.FloorNumber(_nextRoomY * _tuning.metersPerUnit) + 1) * _tuning.floorMeters);
            return special[_nextSpecial++ % special.Length];
        }

        private Room Choose(int tier)
        {
            int wanted = tier == 0 || _rng.NextFloat() < _tuning.currentTierShare ? tier : _rng.NextInt(0, tier);
            Room[] own = FloorHere.rooms;
            // With a single own room of this tier, the same one would keep coming back.
            bool onlyOwn = System.Array.FindAll(own, r => r.tier == wanted).Length > 1 && _rng.NextFloat() < _tuning.ownRoomChance;
            _choices.Clear();
            if (!onlyOwn) AddChoices(_tuning.rooms.rooms, wanted);
            AddChoices(own, wanted);
            return _choices[_rng.NextInt(0, _choices.Count)];
        }

        private Floor FloorHere => _tuning.FloorAt(_nextRoomY * _tuning.metersPerUnit);

        private void AddChoices(Room[] rooms, int tier)
        {
            foreach (Room room in rooms)
                if (room.tier == tier && room != _lastRoom) _choices.Add(room);
        }

        private void Place(Room room, int tier, bool mirror)
        {
            bool wood = (FloorHere.rules & FloorRules.BurningLedges) != 0;
            _lastRoom = room;
            Vector2 At(Vector2 local) => new(mirror ? -local.x : local.x, local.y + _nextRoomY);
            bool gears = (FloorHere.rules & FloorRules.GearRings) != 0;
            int riders = 0;
            foreach (Vector2 spot in room.rings)
            {
                var ring = new HookTarget(At(spot));
                if (gears) PutOnGear(ring, riders++);
                AddRing(ring);
            }
            foreach (LedgeSpot spot in room.ledges)
            {
                Vector2 top = At(spot.top);
                bool due = top.y >= _nextBrazierY;
                if (due) _nextBrazierY += BrazierStep;
                else if (spot.brazier) _nextBrazierY = top.y + BrazierStep;
                bool brazier = due || spot.brazier;
                _ledges.Add(new Ledge(top, spot.halfWidth, brazier, wood && !brazier));
            }
            var guards = new List<Enemy>();
            foreach (EnemySpot spot in room.enemies)
            {
                var enemy = new Enemy(spot.type, At(spot.at), tier, _rng.NextFloat(), _tuning);
                if (gears && spot.type == EnemyKind.FalseRing) PutOnGear(enemy, riders++);
                _enemies.Add(enemy);
                if (!enemy.Hookable) continue;
                _targets.Add(enemy);
                guards.Add(enemy);
            }
            foreach (Vector2 chest in room.chests) _targets.Add(new Chest(At(chest), guards.ToArray()));
            foreach (Vector2 coin in room.hiddenCoins) _hiddenCoins.Add(At(coin));
            foreach (ToppleSpot spot in room.topples)
            {
                var topple = new Topple(spot.type, At(spot.bolt), At(spot.body), spot.halfWidth);
                _topples.Add(topple);
                _targets.Add(topple);
                if (topple.Ledge != null) _ledges.Add(topple.Ledge);
            }
            foreach (Vector2 door in room.secretDoors)
            {
                var target = new HookTarget(At(door), TargetKind.SecretDoor) { Hidden = true };
                _doors.Add(target);
                _targets.Add(target);
            }
            _nextRoomY += room.height;
        }

        private void AddArena()
        {
            Room arena = FloorHere.arena;
            foreach (Vector2 ring in arena.rings) AddRing(ring + Vector2.up * _nextRoomY);
            Boss = FloorHere.boss switch
            {
                BossKind.Overdue => new Overdue(_nextRoomY, _tuning),
                BossKind.Regulator => new Regulator(_nextRoomY, _tuning),
                _ => new Stockpot(_nextRoomY, _tuning)
            };
            _targets.AddRange(Boss.Targets);
            _nextRoomY += arena.height;
            _nextBossY += _tuning.floorMeters / _tuning.metersPerUnit;
        }

        private void RemoveTopple(int index)
        {
            _targets.Remove(_topples[index]);
            _topples.RemoveAt(index);
        }
    }
}
