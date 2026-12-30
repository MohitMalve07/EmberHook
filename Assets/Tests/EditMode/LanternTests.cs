using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    public class LanternTests
    {
        private const float Dt = ClimbRun.StepTime;
        private static readonly LanternKind[] Kinds = (LanternKind[])Enum.GetValues(typeof(LanternKind));
        private static readonly LanternKind[] Lendable = Kinds.Skip(1).ToArray();
        private ClimbTuning _tuning;

        [SetUp]
        public void LoadTuning() => _tuning = TestTuning.Load();

        /// <summary>An empty shaft with still enemies at these places above the lantern.</summary>
        private Tower With(EnemyKind type, out Enemy[] enemies, params Vector2[] at)
        {
            var tower = new Tower(1, _tuning);
            enemies = at.Select(p => new Enemy(type, p, 0, 0f, _tuning)).ToArray();
            ((List<Enemy>)typeof(Tower).GetField("_enemies", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(tower)).AddRange(enemies);
            return tower;
        }

        /// <returns>Seconds until all are gone, 20 at most.</returns>
        private float TimeToClear(LanternKind kind, EnemyKind type, params Vector2[] at)
        {
            Tower tower = With(type, out Enemy[] enemies, at);
            foreach (Enemy enemy in enemies) enemy.Strip();
            var gun = new SparkGun(_tuning, kind);
            float time = 0f;
            for (; time < 20f && enemies.Any(e => !e.Gone); time += Dt) gun.Step(Vector2.zero, Heat.Cold, tower, new List<Enemy>(), Dt);
            return time;
        }

        private LanternKind Fastest(EnemyKind type, params Vector2[] at) => Kinds.OrderBy(k => TimeToClear(k, type, at)).First();

        [Test]
        public void EachLanternIsBestAtItsOwnJob()
        {
            Assert.AreEqual(_tuning.lanterns.Length, Kinds.Length);
            Assert.AreEqual(LanternKind.Fan, Fastest(EnemyKind.SootSprite, new Vector2(-1.5f, 6f), new Vector2(0f, 6f), new Vector2(1.5f, 6f)));
            Assert.AreEqual(LanternKind.Firework, Fastest(EnemyKind.ShieldGuard, new Vector2(0f, 5f)));
            Assert.AreEqual(LanternKind.Prism, Fastest(EnemyKind.SootSprite, new Vector2(-3.4f, 6f), new Vector2(3.4f, 6f)));
            Assert.AreEqual(LanternKind.Bullseye, Fastest(EnemyKind.SootSprite, new Vector2(0f, 4f), new Vector2(0f, 6f), new Vector2(0f, 8f)));
        }

        [Test]
        public void OneFireworkRowFinishesAGuardWithoutItsShield() =>
            Assert.Less(TimeToClear(LanternKind.Firework, EnemyKind.ShieldGuard, new Vector2(0f, 5f)), 3f * _tuning.fireworkGap + 5f / _tuning.sparkSpeed);

        [TestCase(LanternKind.Tallow, 1)]
        [TestCase(LanternKind.Fan, 3)]
        [TestCase(LanternKind.Firework, 3)]
        [TestCase(LanternKind.Prism, 2)]
        [TestCase(LanternKind.Bullseye, 0)]
        public void TwinFlameAddsOneSparkToEveryPattern(LanternKind kind, int sparks)
        {
            foreach (bool twin in new[] { false, true })
            {
                var run = new ClimbRun(1, _tuning, null, false, kind);
                if (twin) run.LightWick(Wick.TwinFlame);
                Tower empty = With(EnemyKind.SootSprite, out _);
                run.Lantern.Step(Vector2.zero, Heat.Cold, empty, new List<Enemy>(), Dt);
                for (int i = 0; i < 13; i++) run.Lantern.Step(Vector2.zero, Heat.Cold, empty, new List<Enemy>(), Dt);
                Assert.AreEqual(sparks + (twin ? 1 : 0), run.Lantern.Sparks.Count);
            }
        }

        [Test]
        public void SparksStayInTheShaftInTheRangeAndAheadOfTheRope()
        {
            float fastest = _tuning.zipSpeed * (1f + _tuning.momentumStep * _tuning.momentumMost);
            foreach (LanternKind kind in Kinds)
                foreach (float x in new[] { 0f, 3.9f })
                {
                    var gun = new SparkGun(_tuning, kind);
                    Tower empty = With(EnemyKind.SootSprite, out _);
                    float highest = 0f;
                    bool turned = false;
                    for (int i = 0; i < 300; i++)
                    {
                        gun.Step(new Vector2(x, 0f), Heat.Bright, empty, new List<Enemy>(), Dt);
                        foreach (SparkGun.Spark spark in gun.Sparks)
                        {
                            Assert.LessOrEqual(Mathf.Abs(spark.Position.x), _tuning.shaftHalfWidth);
                            Assert.Greater(spark.Velocity.y, fastest, kind.ToString());
                            highest = Mathf.Max(highest, spark.Position.y);
                            turned |= spark.Velocity.x * (spark.Position.x - x) < 0f;
                        }
                        if (gun.Shining) highest = gun.ShineTo.y;
                    }
                    Assert.AreEqual(_tuning.sparkRange, highest, 0.5f, kind.ToString());
                    Assert.AreEqual(kind == LanternKind.Prism, turned, $"{kind} from {x}");
                }
        }

        [Test]
        public void TheBeamGoesThroughEnemiesButNotThroughShieldsThornballsOrTheOneOnTheRope()
        {
            var gun = new SparkGun(_tuning, LanternKind.Bullseye);
            Tower tower = With(EnemyKind.SootSprite, out Enemy[] sprites, new Vector2(0f, 4f), new Vector2(0f, 8f));
            sprites[0].Claimed = true;
            var defeated = new List<Enemy>();
            for (int i = 0; i < 120; i++) gun.Step(Vector2.zero, Heat.Cold, tower, defeated, Dt);
            Assert.AreEqual((false, true), (sprites[0].Gone, sprites[1].Gone));
            Assert.AreEqual(2f / _tuning.lanterns[0].interval, gun.Fired, 1.5f, "it sounds as often as a Tallow, not with each tick");

            foreach (EnemyKind wall in new[] { EnemyKind.ShieldGuard, EnemyKind.Thornball })
            {
                tower = With(wall, out Enemy[] walls, new Vector2(0f, 5f));
                gun = new SparkGun(_tuning, LanternKind.Bullseye);
                float health = walls[0].Health;
                for (int i = 0; i < 60; i++) gun.Step(Vector2.right * walls[0].Position.x, Heat.White, tower, defeated, Dt);
                Assert.AreEqual(health, walls[0].Health);
                Assert.AreEqual(walls[0].Position.y - walls[0].Radius, gun.ShineTo.y, 0.01f, wall.ToString());
            }
        }

        [Test]
        public void EveryLanternHurtsABossOnlyWhileItIsOpen()
        {
            foreach (LanternKind kind in Kinds)
                foreach (string floor in new[] { "The Kitchens", "The Library", "The Clockwork" })
                {
                    ClimbTuning tuning = TestTuning.WithFirst(floor, 0);
                    var tower = new Tower(1, tuning);
                    tower.BuildTo(tuning.bossMeters / tuning.metersPerUnit + 30f);
                    Vector2 below = tower.Boss.Center + Vector2.down * 5f;
                    float Damage()
                    {
                        var gun = new SparkGun(tuning, kind);
                        float sum = 0f;
                        for (int i = 0; i < 90; i++) sum += gun.Step(below, Heat.Cold, tower, new List<Enemy>(), Dt);
                        return sum;
                    }
                    PropertyInfo open = typeof(Boss).GetProperty("Open");
                    open.SetValue(tower.Boss, false);
                    Assert.AreEqual(0f, Damage(), $"{kind} {floor}");
                    open.SetValue(tower.Boss, true);
                    Assert.Greater(Damage(), 0f, $"{kind} {floor}");
                    TestTuning.Drop(tuning);
                }
        }

        // ---- Mastery

        private ClimbTuning Mastered(int step)
        {
            var save = new PlayerSave();
            foreach (LanternKind _ in Kinds) save.mastery.Add(step);
            return Upgrades.Raise(_tuning, save);
        }

        [Test]
        public void EachStepOfMasteryFiresFasterAndNothingElseChanges()
        {
            float[] before = _tuning.lanterns.Select(l => l.interval).ToArray();
            ClimbTuning full = Mastered(3);
            for (int i = 0; i < Kinds.Length; i++)
            {
                Assert.AreEqual(before[i] / 1.15f, full.lanterns[i].interval, 0.0001f);
                Assert.AreEqual(before[i], _tuning.lanterns[i].interval, "the shared numbers stay as they are");
                full.lanterns[i].interval = before[i];
            }
            Assert.AreEqual(JsonUtility.ToJson(_tuning), JsonUtility.ToJson(full));
            UnityEngine.Object.DestroyImmediate(full);
        }

        [Test]
        public void MasteredLanternsAreStillBestAtTheirOwnJob()
        {
            _tuning = Mastered(3);
            EachLanternIsBestAtItsOwnJob();
            OneFireworkRowFinishesAGuardWithoutItsShield();
            UnityEngine.Object.DestroyImmediate(_tuning);
        }

        [Test]
        public void AStepNeedsItsFoesAndItsPriceAndEndsAtTheLast()
        {
            int foes = _tuning.masteryFoes[0], price = _tuning.masteryPrices[0];
            Assert.IsNull(new PlayerSave { coins = 99999, sparked = { foes - 1 } }.WithMastery(LanternKind.Tallow, _tuning));
            Assert.IsNull(new PlayerSave { coins = price - 1, sparked = { foes } }.WithMastery(LanternKind.Tallow, _tuning));
            Assert.IsNull(new PlayerSave { coins = 99999, sparked = { 0, 9999 } }.WithMastery(LanternKind.Fan, _tuning), "not his");

            var save = new PlayerSave { coins = 99999, sparked = { 9999 } };
            PlayerSave once = save.WithMastery(LanternKind.Tallow, _tuning);
            Assert.AreEqual((99999 - price, 1, 0), (once.coins, once.Mastery(LanternKind.Tallow, _tuning), save.Mastery(LanternKind.Tallow, _tuning)));
            foreach (int _ in _tuning.masteryPrices) save = save.WithMastery(LanternKind.Tallow, _tuning);
            Assert.AreEqual(99999 - _tuning.masteryPrices.Sum(), save.coins);
            Assert.IsNull(save.WithMastery(LanternKind.Tallow, _tuning));
            Assert.AreEqual(0, save.Mastery(LanternKind.Bullseye, _tuning));
            Assert.AreEqual(0, JsonUtility.FromJson<PlayerSave>("{\"version\":2,\"runs\":9}").Mastery(LanternKind.Tallow, _tuning), "an older save");
        }

        [Test]
        public void OnlyHisOwnLanternTeachesAndARunCountsOnce()
        {
            ClimbRun Play(LanternKind carried) => Enumerable.Range(1, 40).Select(seed =>
            {
                var run = new ClimbRun((uint)seed, _tuning, null, false, carried);
                new ClimbBot(_tuning) { Rhythm = 0.5f }.Play(run, 90f);
                return run;
            }).First(r => r.Stats.SparkKills > 2);

            ClimbRun fan = Play(LanternKind.Fan);
            Assert.AreEqual(fan.Stats.SparkKills, fan.Stats.CarriedKills, "no room lent him one");
            var save = new PlayerSave { bought = { LanternKind.Fan }, sparked = { 7, 10 } };
            save.After(fan, _tuning);
            CollectionAssert.AreEqual(new[] { 7, 10 + fan.Stats.CarriedKills }, save.After(fan, _tuning).sparked);
            CollectionAssert.AreEqual(new[] { 7, 10 }, save.sparked);
            CollectionAssert.AreEqual(new[] { 7 }, new PlayerSave { loan = LanternKind.Fan, sparked = { 7 } }.After(fan, _tuning).sparked, "an ad lent it");
        }

        // ---- Lent for a floor

        [Test]
        public void OneLanternHeDoesNotOwnHangsLowInTheTowerAndNothingElseChanges()
        {
            float window = _tuning.lentToMeters / _tuning.metersPerUnit;
            for (uint seed = 1; seed <= 60; seed++)
            {
                ClimbRun Play(bool opening, LanternKind[] lendable)
                {
                    var played = new ClimbRun(seed, _tuning, null, opening, LanternKind.Tallow, lendable);
                    new ClimbBot(_tuning).Play(played, 30f, r => r.Hero.Position.y > 8f); // long before anything hangs on the screen
                    Assert.Greater(played.Hero.Position.y, 8f);
                    return played;
                }

                ClimbRun plain = Play(false, null), run = Play(false, new[] { LanternKind.Prism }), taught = Play(true, Lendable);
                Tower tower = run.Tower;
                LentLantern lent = tower.Targets.OfType<LentLantern>().Single();
                Assert.Greater(lent.Position.y - run.Hero.Position.y, 14f, "it was there before the screen showed the place");
                Assert.AreEqual(LanternKind.Prism, lent.Lantern);
                Assert.That(lent.Position.y * _tuning.metersPerUnit, Is.InRange(_tuning.lentFromMeters, _tuning.lentToMeters));
                Assert.IsTrue(tower.Targets.All(t => t == lent || Vector2.Distance(t.Position, lent.Position) > 1f));
                CollectionAssert.AreEqual(plain.Tower.Targets.Select(t => t.Position), tower.Targets.Where(t => t != lent).Select(t => t.Position));

                new ClimbBot(_tuning).Play(taught, 60f, r =>
                {
                    CollectionAssert.IsEmpty(r.Tower.Targets.OfType<LentLantern>(), "not in the rooms that teach");
                    return r.Hero.Position.y > window;
                });
            }
        }

        [Test]
        public void HeKeepsALentLanternUntilTheFloorEnds()
        {
            ClimbTuning tuning = UnityEngine.Object.Instantiate(_tuning);
            tuning.flames = 30;
            tuning.floorMeters = 400f;
            tuning.bossMeters = 1e6f;
            tuning.specialFromMeters = tuning.specialToMeters = 1e6f;
            int returned = 0;
            for (uint seed = 1; seed <= 40 && returned < 3; seed++)
            {
                var run = new ClimbRun(seed, tuning, null, false, LanternKind.Tallow, Lendable);
                int floor = 0;
                new ClimbBot(tuning).Play(run, 60f, r =>
                {
                    int now = tuning.FloorNumber(r.Height);
                    if (now > floor)
                    {
                        if (r.Borrowed.Count > 0 && r.Hero.ArrivedAt is not LentLantern)
                        {
                            Assert.AreEqual(LanternKind.Tallow, r.Lantern.Kind);
                            returned++;
                            return true;
                        }
                        floor = now;
                    }
                    else if (r.Hero.ArrivedAt is LentLantern taken)
                    {
                        Assert.AreEqual((taken.Lantern, NoteKind.Borrowed), (r.Lantern.Kind, r.Note));
                        Assert.IsTrue(taken.Gone);
                    }
                    return false;
                });
            }
            UnityEngine.Object.DestroyImmediate(tuning);
            Assert.AreEqual(3, returned);
        }
    }
}
