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
        private Room[] Rooms => _tuning.rooms.rooms;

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
            Assert.AreEqual(8, Rooms.Length);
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
                foreach (int tier in new[] { 0, 1, 2 })
                    Assert.GreaterOrEqual(Rooms.Count(r => r.tier == tier), 2, "a tier needs two rooms, so none repeats at once");
            }
            foreach (EnemyKind kind in System.Enum.GetValues(typeof(EnemyKind)))
                Assert.IsTrue(Rooms.Any(r => r.enemies.Any(e => e.type == kind)), kind + " is in no room");
        }

        [Test]
        public void AThousandTowersHaveAWayUpAndABrazierEvery200Meters()
        {
            for (uint seed = 0; seed < 1000; seed++)
            {
                var tower = new Tower(seed, _tuning);
                tower.BuildTo(700f); // 2,800 m reaches the hardest tier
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
                tower.BuildTo(700f);
                guards += tower.Enemies.Count(e => e.Position.y > 520f && e.Type != EnemyKind.SootSprite);
                sprites += tower.Enemies.Count(e => e.Position.y > 520f && e.Type == EnemyKind.SootSprite);
                Assert.Greater(tower.Rings.Count(r => r.Position.x < 0f), 40);
                Assert.Greater(tower.Rings.Count(r => r.Position.x > 0f), 40);
            }
            Assert.Greater(guards, sprites);
        }
    }
}
