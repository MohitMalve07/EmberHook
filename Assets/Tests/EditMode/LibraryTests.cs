using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EmberHook.Tests
{
    /// <summary>Burning ledges, the Page Moth's and the Bellows Imp's warnings, floors, and The Overdue.</summary>
    public class LibraryTests
    {
        private const float Dt = ClimbRun.StepTime;
        private static readonly Vector2 Half = new(0.3f, 0.55f);
        private ClimbTuning _tuning;

        // The Library first, at the difficulty it has from 1,600 m on, because no quick test climbs that far.
        [SetUp]
        public void PutTheLibraryFirst()
        {
            _tuning = Object.Instantiate(TestTuning.Load());
            _tuning.rooms = Object.Instantiate(_tuning.rooms);
            Array.Reverse(_tuning.rooms.floors);
            _tuning.tierStartMeters = new[] { 0, 0, 400 };
        }

        [TearDown]
        public void Drop()
        {
            Object.DestroyImmediate(_tuning.rooms);
            Object.DestroyImmediate(_tuning);
        }

        private ClimbRun PlayUntil(Func<ClimbRun, bool> done, Action<ClimbBot> set = null)
        {
            for (uint seed = 1; seed < 80; seed++)
            {
                var bot = new ClimbBot(_tuning);
                set?.Invoke(bot);
                bool happened = false;
                ClimbRun run = bot.Play(seed, 120f, r => happened = done(r));
                if (happened) return run;
            }
            Assert.Fail("never happened in 80 runs");
            return null;
        }

        // ---- Floors

        [Test]
        public void EachFloorHasItsOwnRuleRoomsAndBoss()
        {
            ClimbTuning real = TestTuning.Load();
            Assert.AreEqual("The Kitchens", real.FloorAt(1599f).name);
            Assert.AreEqual("The Library", real.FloorAt(1600f).name);
            Assert.AreEqual("The Kitchens", real.FloorAt(3200f).name, "finished floors repeat");
            for (uint seed = 0; seed < 50; seed++)
            {
                var tower = new Tower(seed, real);
                tower.BuildTo(300f);
                Assert.IsInstanceOf<Stockpot>(tower.Boss);
                tower.Boss.Damage(9999f);
                tower.BuildTo(700f);
                Assert.IsInstanceOf<Overdue>(tower.Boss);
                Assert.That(tower.Boss.Bottom * real.metersPerUnit, Is.InRange(2700f, 2760f));

                const float library = 400f, edge = 15f; // a room that starts below the border still belongs to the floor below
                Assert.IsTrue(tower.Ledges.Where(l => l.Top.y < library).All(l => !l.Wooden));
                Assert.IsTrue(tower.Ledges.Where(l => l.Top.y > library + edge).All(l => l.Wooden != l.Brazier), "all wood, but for the stone braziers");
                Assert.IsTrue(tower.Enemies.Where(e => e.Type is EnemyKind.PageMoth or EnemyKind.BellowsImp).All(e => e.Position.y > library));
                Assert.IsTrue(tower.Topples.Where(t => t.Position.y > library + edge).All(t => t.Type == ToppleKind.Bookcase));
            }
        }

        [Test]
        public void AWoodenLedgeBurnsAwayAfterTheFirstLandingAndDropsHim()
        {
            Ledge ledge = null;
            ClimbRun run = PlayUntil(r => (ledge = r.Hero.LandedOn) is { Wooden: true }, b => b.Rhythm = 0.9f);
            Assert.IsTrue(ledge.Burning);
            float burned = 0f;
            while (run.Tower.Ledges.Contains(ledge) && burned < 3f)
            {
                run.Step(default);
                burned += Dt;
            }
            Assert.AreEqual(1.2f, burned, 0.03f);
            run.Step(default);
            run.Step(default);
            Assert.IsFalse(run.Hero.Grounded);
        }

        // ---- The Bellows Imp

        private Enemy Imp(int tier = 0) => new(EnemyKind.BellowsImp, Vector2.zero, tier, 0f, _tuning);

        [Test]
        public void TheImpSwellsLongEnoughBeforeEachShot()
        {
            Assert.AreEqual(3, Imp().Health);
            Assert.AreEqual(4, Imp(2).Health);
            Enemy imp = Imp();
            float warned = 0f;
            int shots = 0, squeaks = 0;
            for (int i = 0; i < 60 * 10; i++)
            {
                imp.Step(new Vector2(0f, 5f), Heat.Cold, Dt);
                if (imp.WarnsNow) squeaks++;
                if (imp.Warning) warned += Dt;
                if (!imp.Fires) continue;
                shots++;
                Assert.GreaterOrEqual(warned, 0.35f);
                warned = 0f;
            }
            Assert.Greater(shots, 3);
            Assert.AreEqual(shots, squeaks, 1, "each shot is heard first");
        }

        [Test]
        public void TheImpNeverFiresFromOutOfSightOrOnTheRope()
        {
            Enemy far = Imp(), hooked = Imp();
            hooked.Claimed = true;
            for (int i = 0; i < 60 * 5; i++)
            {
                far.Step(new Vector2(0f, _tuning.impSight + 1f), Heat.Cold, Dt);
                hooked.Step(new Vector2(0f, 3f), Heat.Cold, Dt);
                Assert.IsFalse(far.Fires || far.Warning || hooked.Fires || hooked.Warning);
            }
        }

        [Test]
        public void NothingWarnsOrFiresFromInsideTheBlazeOrDuringABossFight()
        {
            _tuning.flames = 50;
            int covered = 0, fighting = 0;
            for (uint seed = 1; seed <= 40; seed++)
            {
                _tuning.bossMeters = 60f + seed * 5f; // so that different rooms end up under the arena
                new ClimbBot(_tuning) { Rhythm = seed % 2 == 0 ? 0.6f : 0.95f }.Play(seed, 60f, run =>
                {
                    if (run.Fight != null && run.Fireballs.Count > 0 && run.Stats.BossSeconds > 5f) Assert.Fail("a new fireball in a boss fight");
                    foreach (Enemy enemy in run.Tower.Enemies)
                    {
                        if (enemy.Type is not (EnemyKind.BellowsImp or EnemyKind.PageMoth) || Vector2.Distance(enemy.Position, run.Hero.Position) > 6f) continue;
                        // One step of grace, because the Blaze rises and the fight begins after the enemies had their turn.
                        bool under = enemy.Position.y < run.Blaze.Y - 0.5f, fight = run.Stats.BossSeconds > 0.1f && run.Fight != null;
                        if (!under && !fight) continue;
                        if (under) covered++;
                        else fighting++;
                        Assert.IsFalse(enemy.Warning || enemy.WarnsNow || enemy.Fires || enemy.Chasing, $"seed {seed}, {enemy.Type}");
                    }
                    return false;
                });
            }
            Assert.Greater(covered, 0, "no enemy under the Blaze");
            Assert.Greater(fighting, 0, "no enemy near a fight");
        }

        [Test]
        public void FireballsFlyAtHimAndCostOneFlame()
        {
            ClimbRun run = PlayUntil(r => r.Fireballs.Count == 1);
            Fireball ball = run.Fireballs[0];
            Assert.AreEqual(_tuning.fireballSpeed, ball.Velocity.magnitude, 0.01f);
            Assert.Greater(Vector2.Dot(ball.Velocity, run.Hero.Position - ball.Position), 0f);

            int flames = 0;
            run = PlayUntil(r =>
            {
                if (r.EndCause == "BellowsImp") return true;
                flames = r.Flames;
                return false;
            });
            Assert.AreEqual(1, flames);
        }

        // ---- The Overdue

        [Test]
        public void BothWingsMustBePinnedAndThenItBreaksFree()
        {
            var boss = new Overdue(0f, _tuning);
            Assert.IsTrue(boss.Bolts.All(b => b.Available));
            boss.Pull(boss.Bolts[0]);
            Assert.IsFalse(boss.Open);
            for (int i = 0; i < 60 * 20; i++) boss.Step(Vector2.zero, null, Dt);
            Assert.IsTrue(boss.Pinned(0), "one pinned wing stays down");
            Assert.IsFalse(boss.Bolts[0].Available);
            Assert.IsFalse(boss.Body.Available);

            boss.Pull(boss.Bolts[1]);
            Assert.IsTrue(boss.Open && boss.Body.Available);
            for (int i = 0; i < _tuning.bossOpenTime * 60 + 2; i++) boss.Step(Vector2.zero, boss.Body, Dt);
            Assert.IsTrue(boss.Open, "never while the rope is on it");
            boss.Step(Vector2.zero, null, Dt);
            Assert.IsFalse(boss.Open || boss.Body.Available || boss.Pinned(0) || boss.Pinned(1));
            Assert.IsFalse(boss.Bolts.Any(b => b.Available), "the bookcases go back up first");
            for (int i = 0; i < _tuning.bossShutTime * 60 + 2; i++) boss.Step(Vector2.zero, null, Dt);
            Assert.IsTrue(boss.Bolts.All(b => b.Available), "it can always be pinned again");
        }

        [Test]
        public void ItDivesUntilBothWingsArePinned()
        {
            var boss = new Overdue(0f, _tuning);
            while (!boss.Diving) boss.Step(new Vector2(0f, 6f), null, Dt);
            boss.Pull(boss.Bolts[1]);
            Assert.IsTrue(boss.Diving, "one wing is enough");
            boss.Pull(boss.Bolts[0]);
            Assert.AreEqual(MothAttack.None, boss.Attack, "the second bookcase ends the dive");
            for (int i = 0; i < 60 * 30; i++)
            {
                boss.Step(new Vector2(0f, 6f), boss.Body, Dt); // the rope on it keeps it pinned
                Assert.AreNotEqual(MothAttack.Dive, boss.Attack);
            }
        }

        [Test]
        public void EveryAttackWarnsLongEnoughAndCanBeDodged()
        {
            foreach (bool angry in new[] { false, true })
            {
                var hero = new Vector2(0.5f, 6f);
                var boss = new Overdue(0f, _tuning);
                if (angry) boss.Damage(_tuning.overdueHealth * 0.6f);
                Assert.AreEqual(angry, boss.Angry);
                var hit = new HashSet<MothAttack>();
                float warned = 0f;
                for (int i = 0; i < 60 * 60; i++)
                {
                    boss.Step(hero, null, Dt);
                    if (boss.Warning)
                    {
                        warned += Dt;
                        if (boss.Pages.Count == 0) Assert.AreEqual(float.MaxValue, boss.Gap(hero, Half), "a warning never hurts");
                    }
                    else if (warned > 0f)
                    {
                        Assert.GreaterOrEqual(warned, 0.35f);
                        warned = 0f;
                    }
                    if (boss.Pages.Count > 0)
                    {
                        // Somewhere at his height there is always room for him between the pages.
                        if (!boss.Diving && boss.Attack != MothAttack.PageStorm)
                            Assert.IsTrue(Enumerable.Range(-39, 79).Any(x => boss.Gap(new Vector2(x * 0.1f, hero.y), Half) > 0f));
                        if (boss.Pages.Any(p => Shapes.BoxGap(hero, Half, p.Position, Vector2.zero) <= Overdue.PageRadius)) hit.Add(MothAttack.PageFall);
                    }
                    if (boss.Diving)
                    {
                        Assert.Greater(boss.Gap(hero + Vector2.up * 2f, Half), 0f, "a dive passes under him");
                        if (Shapes.BoxGap(hero, Half, boss.Diver, Overdue.DiveHalfSize) <= 0f) hit.Add(MothAttack.Dive);
                    }
                    if (boss.Attack != MothAttack.PageStorm || boss.Warning || boss.Pages.Count > 0) continue;
                    if (boss.Gap(hero, Half) <= 0f) hit.Add(MothAttack.PageStorm);
                    Assert.Greater(boss.Gap(new Vector2(WickRow.LaneX(boss.SafeLane, _tuning.shaftHalfWidth), 6f), Half), 0f);
                    Assert.Greater(boss.Gap(boss.Body.Position, Half), 0f, "a strike is safe");
                }
                Assert.AreEqual(angry ? 3 : 2, hit.Count, "standing still gets hit by all of them, and the third waits until it is angry");
            }
        }

        [Test]
        public void TheFightCanBeWonInTimeAndPaysMoreThanTheStockpot()
        {
            _tuning.bossMeters = 60f;
            _tuning.flames = 50;
            var seconds = new List<float>();
            for (uint seed = 1; seed <= 30; seed++)
            {
                int before = 0;
                bool paid = false;
                ClimbRun run = new ClimbBot(_tuning) { Rhythm = 0.45f }.Play(seed, 200f, r =>
                {
                    if (r.Stats.BossesBeaten == 0) before = r.Pot.Banked;
                    else if (!paid)
                    {
                        paid = true;
                        Assert.That(r.Pot.Banked - before, Is.InRange(60, 62), "a loose coin may land in the same step");
                    }
                    return paid && r.Hero.Position.y > r.Tower.Boss.Bottom + 25f;
                });
                Assert.AreEqual(1, run.Stats.BossesBeaten, $"seed {seed} never won: {run.Stats.BossSeconds} s");
                seconds.Add(run.Stats.BossSeconds);
            }
            seconds.Sort();
            TestContext.WriteLine($"fight: {seconds[3]:F0} to {seconds[26]:F0} s, median {seconds[15]:F0} s");
            Assert.That(seconds[15], Is.InRange(17f, 28f), "the design wants 20 to 25 s");
        }
    }
}
