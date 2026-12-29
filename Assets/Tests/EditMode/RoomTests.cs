using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    /// <summary>
    /// The room checker. From every ring and both ends of every ledge, a higher ring must be in reach.
    /// Enemies do not count, because they move and die.
    /// </summary>
    public class RoomTests
    {
        private readonly ClimbTuning _tuning = TestTuning.Load();
        /// <summary>The rooms that come up at random. The rest belong to the fixed opening.</summary>
        private Room[] Rooms => _tuning.rooms.rooms.Concat(_tuning.rooms.floors.SelectMany(f => f.rooms)).Where(r => r.tier >= 0).ToArray();

        private sealed class Layout
        {
            public readonly List<Vector2> Rings = new();
            public readonly List<Vector2> Stands = new();
            public readonly List<Vector2> Thorns = new();
        }

        private void Add(Layout layout, Room room, bool mirror, float y)
        {
            Vector2 Place(Vector2 p) => new(mirror ? -p.x : p.x, p.y + y);
            layout.Rings.AddRange(room.rings.Select(Place));
            foreach (LedgeSpot ledge in room.ledges)
                foreach (float end in new[] { -ledge.halfWidth, ledge.halfWidth })
                    layout.Stands.Add(Place(ledge.top + new Vector2(end, _tuning.heroHalfHeight)));
            foreach (ToppleSpot shelf in room.topples.Where(d => d.type == ToppleKind.CrackedLedge))
                foreach (float end in new[] { -shelf.halfWidth, shelf.halfWidth })
                    layout.Stands.Add(Place(shelf.body + new Vector2(end, _tuning.heroHalfHeight)));
            layout.Thorns.AddRange(room.enemies.Where(e => e.type == EnemyKind.Thornball).Select(e => Place(e.at)));
        }

        /// <summary>Checks everything below the height. Above it, the next room has not been placed yet.</summary>
        private void Check(Layout layout, float below, string where)
        {
            foreach (Vector2 from in layout.Rings.Concat(layout.Stands).Where(p => p.y < below))
            {
                List<Vector2> next = layout.Rings.Where(r => r.y > from.y + 0.1f && Vector2.Distance(r, from) <= _tuning.hookReach).ToList();
                Assert.IsNotEmpty(next, $"{where}: no higher ring in reach from {from}");

                const int moments = 32;
                int open = 0;
                for (int i = 0; i < moments; i++)
                {
                    float time = _tuning.thornSwingTime * i / moments;
                    if (next.Any(r => !layout.Thorns.Any(t => Tower.Blocks(Enemy.ThornAt(t, time, _tuning), 0.8f, from, r)))) open++;
                }
                Assert.GreaterOrEqual(open, moments / 2, $"{where}: a Thornball blocks every way up from {from} for most of its swing");
            }
        }

        [Test]
        public void EveryJoinInEveryMirrorHasAWayUp()
        {
            int joins = 0;
            foreach (Room lower in Rooms)
                foreach (Room upper in Rooms)
                    for (int mirrors = 0; mirrors < 4; mirrors++)
                    {
                        var layout = new Layout();
                        Add(layout, lower, (mirrors & 1) != 0, 0f);
                        Add(layout, upper, (mirrors & 2) != 0, lower.height);
                        Check(layout, lower.height, $"{lower.name} under {upper.name}, mirrors {mirrors}");
                        joins++;
                    }
            Assert.AreEqual(Rooms.Length * Rooms.Length * 4, joins);
        }

        [Test]
        public void RoomsAreWellFormed()
        {
            Assert.AreEqual(16, Rooms.Length);
            float limit = _tuning.shaftHalfWidth;
            foreach (Room room in Rooms)
            {
                Assert.IsNotEmpty(room.ledges, room.name + " needs a ledge that can become a brazier");
                foreach (Vector2 ring in room.rings)
                {
                    Assert.LessOrEqual(Mathf.Abs(ring.x), limit - 1f, room.name);
                    Assert.That(ring.y, Is.InRange(0f, room.height), room.name);
                    foreach (LedgeSpot ledge in room.ledges)
                    {
                        float dx = Mathf.Max(0f, Mathf.Abs(ring.x - ledge.top.x) - ledge.halfWidth);
                        Assert.Greater(new Vector2(dx, ring.y - ledge.top.y).magnitude, 0.6f, $"{room.name}: ring {ring} sits in a ledge");
                    }
                }
                foreach (LedgeSpot ledge in room.ledges)
                    Assert.LessOrEqual(Mathf.Abs(ledge.top.x) + ledge.halfWidth, limit + 0.001f, room.name + ": ledge in the wall");
            }
            foreach (Floor floor in _tuning.rooms.floors)
                foreach (int tier in new[] { 0, 1, 2 })
                    Assert.GreaterOrEqual(_tuning.rooms.rooms.Concat(floor.rooms).Count(r => r.tier == tier), 2, $"{floor.name}: a tier needs two rooms, so none repeats at once");
            foreach (EnemyKind kind in System.Enum.GetValues(typeof(EnemyKind)))
                Assert.IsTrue(Rooms.Any(r => r.enemies.Any(e => e.type == kind)), kind + " is in no room");
        }

        [Test]
        public void AThousandTowersHaveAWayUpAndABrazierEvery200Meters()
        {
            for (uint seed = 0; seed < 1000; seed++)
            {
                var tower = new Tower(seed, _tuning);
                BuildPastBosses(tower, 700f); // 2,800 m reaches the hardest tier
                var layout = new Layout();
                layout.Rings.AddRange(tower.Rings.Select(r => r.Position));
                foreach (Ledge ledge in tower.Ledges.Skip(1)) // the opening floor is as wide as the shaft
                {
                    layout.Stands.Add(ledge.Top + new Vector2(-ledge.HalfWidth, _tuning.heroHalfHeight));
                    layout.Stands.Add(ledge.Top + new Vector2(ledge.HalfWidth, _tuning.heroHalfHeight));
                }
                foreach (Vector2 from in layout.Rings.Concat(layout.Stands).Where(p => p.y < 690f))
                    Assert.IsTrue(HasHigherRing(tower, from), $"seed {seed}: stuck at {from}");

                float[] braziers = tower.Ledges.Where(l => l.Brazier).Select(l => l.Top.y * _tuning.metersPerUnit).ToArray();
                Assert.AreEqual(200f, braziers.Last() / braziers.Length, 15f, "average spacing in meters");
                for (int i = 1; i < braziers.Length; i++) Assert.That(braziers[i] - braziers[i - 1], Is.InRange(100f, 300f));
            }
        }

        private bool HasHigherRing(Tower tower, Vector2 from)
        {
            foreach (HookTarget ring in tower.Rings)
                if (ring.Position.y > from.y + 0.1f && Vector2.Distance(ring.Position, from) <= _tuning.hookReach) return true;
            return false;
        }

        [Test]
        public void MostRoomsComeFromTheCurrentTierAndMirrorsMix()
        {
            // The hard tier's own enemies show which rooms were chosen above 2,000 m.
            int guards = 0, sprites = 0;
            for (uint seed = 0; seed < 100; seed++)
            {
                var tower = new Tower(seed, _tuning);
                tower.BuildTo(190f);
                Assert.IsTrue(tower.Enemies.All(e => e.Type == EnemyKind.SootSprite), "only easy rooms before 800 m");
                BuildPastBosses(tower, 700f);
                guards += tower.Enemies.Count(e => e.Position.y > 520f && e.Type != EnemyKind.SootSprite);
                sprites += tower.Enemies.Count(e => e.Position.y > 520f && e.Type == EnemyKind.SootSprite);
                Assert.Greater(tower.Rings.Count(r => r.Position.x < 0f), 40);
                Assert.Greater(tower.Rings.Count(r => r.Position.x > 0f), 40);
            }
            Assert.Greater(guards, sprites);
        }

        /// <summary>What a run does when it wins: the boss goes, and a ring takes its place.</summary>
        private static void BuildPastBosses(Tower tower, float height)
        {
            for (tower.BuildTo(height); tower.Boss != null && !tower.Boss.Beaten; tower.BuildTo(height))
            {
                tower.Boss.Damage(9999f);
                tower.AddRing(tower.Boss.WayOut);
            }
        }

        [Test]
        public void TheOpeningTeachesInOrderAndHasAWayUp()
        {
            var layout = new Layout();
            float y = 5f, brazier = 0f, sprites = 0f, chandelier = 0f, guard = 0f;
            foreach (string name in _tuning.rooms.opening)
            {
                Room room = _tuning.rooms.Find(name);
                Add(layout, room, false, y);
                if (sprites == 0f && room.enemies.Length > 0) sprites = y;
                if (brazier == 0f && room.ledges.Any(l => l.brazier)) brazier = y + room.ledges[0].top.y;
                if (room.topples.Length > 0) chandelier = y;
                if (guard == 0f && room.enemies.Any(e => e.type == EnemyKind.ShieldGuard)) guard = y;
                y += room.height;
            }
            Check(layout, y - 14f, "opening");
            float m = _tuning.metersPerUnit;
            Assert.Less(sprites, brazier);
            Assert.That(brazier * m, Is.InRange(120f, 200f), "the first brazier is about 12 s in");
            Assert.Greater(chandelier * m, _tuning.firstWickMeters, "the wicks come before the chandelier");
            Assert.Greater(guard, chandelier);
            Assert.Less(guard * m, _tuning.theftMeters, "the theft comes last");
            Assert.IsFalse(layout.Stands.Any(s => s.y < brazier), "nothing may end the chain before the first brazier");
        }

        [Test]
        public void TheArenaFitsTheShortestScreenAndConnectsBothWays()
        {
            foreach (Floor floor in _tuning.rooms.floors) Assert.LessOrEqual(floor.arena.height, 20f);
            for (uint seed = 0; seed < 200; seed++)
            {
                var tower = new Tower(seed, _tuning);
                tower.BuildTo(700f);
                Boss boss = tower.Boss;
                Assert.That(boss.Bottom * _tuning.metersPerUnit, Is.InRange(_tuning.bossMeters, _tuning.bossMeters + 60f));
                Assert.IsTrue(tower.Targets.All(t => t.Position.y <= boss.Targets[0].Position.y), "nothing to hook above a living boss");
                foreach (HookTarget ring in tower.Rings.Where(r => r.Position.y < boss.Bottom + 8f))
                    Assert.IsTrue(HasHigherRing(tower, ring.Position), $"seed {seed}: no way into the arena from {ring.Position}");
                boss.Damage(9999f);
                tower.AddRing(boss.WayOut);
                BuildPastBosses(tower, 750f);
                Assert.IsInstanceOf<Overdue>(tower.Boss);
                foreach (HookTarget ring in tower.Rings.Where(r => r.Position.y < 735f))
                    Assert.IsTrue(HasHigherRing(tower, ring.Position), $"seed {seed}: no way out of an arena from {ring.Position}");
            }
        }

        [Test]
        public void ACrackedLedgeIsNeverABrazier()
        {
            int found = 0;
            for (uint seed = 0; seed < 100; seed++)
            {
                var tower = new Tower(seed, _tuning);
                BuildPastBosses(tower, 700f);
                foreach (Topple shelf in tower.Topples.Where(t => t.Ledge != null))
                {
                    found++;
                    Assert.IsFalse(shelf.Ledge.Brazier);
                    CollectionAssert.Contains(tower.Ledges, shelf.Ledge);
                }
            }
            Assert.Greater(found, 0);
        }
    }
}
