using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    /// <summary>Rings on gears, the False Ring and The Regulator.</summary>
    public class ClockworkTests
    {
        private const float Dt = ClimbRun.StepTime;
        private static readonly Vector2 Half = new(0.3f, 0.55f);
        private static readonly ClimbInput Press = new() { HookPressed = true };
        private ClimbTuning _tuning;

        [SetUp]
        public void PutTheClockworkFirst() => _tuning = TestTuning.WithFirst("The Clockwork", 0, 0, 0);

        [TearDown]
        public void Drop() => TestTuning.Drop(_tuning);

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

        // ---- Gears

        [Test]
        public void OnlyClockworkRoomsHaveGearsAndTheyStayInTheShaft()
        {
            ClimbTuning real = TestTuning.Load();
            for (uint seed = 0; seed < 50; seed++)
            {
                var tower = new Tower(seed, real);
                for (tower.BuildTo(1190f); !tower.Boss.Beaten; tower.BuildTo(1190f)) tower.Boss.Damage(9999f);
                const float clockwork = 800f, edge = 15f;
                Assert.IsTrue(tower.Rings.Where(r => r.Position.y < clockwork).All(r => r.Gear == null));
                Assert.IsTrue(tower.Enemies.Where(e => e.Type == EnemyKind.FalseRing).All(e => e.Gear != null && e.Position.y > clockwork));
                HookTarget[] high = tower.Rings.Where(r => r.Position.y > clockwork + edge).ToArray();
                Assert.IsTrue(high.Where(r => r.Position.y < 1060f).All(r => r.Gear != null));
                Assert.IsTrue(high.Any(r => r.Gear == null), "the arena's rings hang still");
                for (int i = 0; i < 10; i++)
                {
                    tower.TurnGears(0.25f);
                    foreach (HookTarget ring in tower.Rings.Where(r => r.Gear != null))
                    {
                        Assert.LessOrEqual(Mathf.Abs(ring.Position.x), real.shaftHalfWidth - real.heroHalfWidth, "he can always get to it");
                        Assert.AreEqual(real.gearRadius, Vector2.Distance(ring.Position, ring.Gear.Center), 0.001f);
                    }
                }
            }
        }

        [Test]
        public void AGearsSpeedIsHowFastItsRingReallyMoves()
        {
            var tower = new Tower(3, _tuning);
            tower.BuildTo(60f);
            HookTarget ring = tower.Rings.First(r => r.Gear != null);
            for (int i = 0; i < 200; i++)
            {
                Vector2 before = ring.Position;
                tower.TurnGears(Dt);
                Assert.Less(Vector2.Distance((ring.Position - before) / Dt, ring.Gear.Velocity), 0.1f);
                Assert.GreaterOrEqual(ring.Gear.Lift.y, 0f, "a sinking ring never slows him");
            }
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void AWellTimedCatchAddsTheGearsSpeedAndAPlainOneDoesNot(bool early, bool late)
        {
            int lifted = 0, plain = 0;
            for (uint seed = 1; seed <= 40; seed++)
            {
                foreach (bool timed in new[] { true, false })
                {
                    ClimbRun run = Zipping(seed);
                    if (run == null) continue;
                    HookTarget ring = run.Hero.Hooked;
                    if (timed && early)
                        while (Vector2.Distance(run.Hero.Position, ring.Position) > _tuning.catchEarly * _tuning.zipSpeed * 0.5f) run.Step(default);
                    if (timed && early) run.Step(Press);
                    while (run.Hero.State != HookState.Ready) run.Step(default);
                    if (timed && late) run.Step(Press);
                    if (!timed)
                    {
                        Assert.AreEqual(Vector2.zero, run.Hero.GearLift);
                        plain++;
                        continue;
                    }
                    Assert.IsTrue(run.Hero.CaughtClean);
                    Assert.Less(Vector2.Distance(ring.Gear.Lift, run.Hero.GearLift), 0.3f);
                    float still = _tuning.launchSpeed * (1f + _tuning.momentumStep * run.Hero.Momentum);
                    Assert.AreEqual(still + run.Hero.GearLift.y, run.Hero.Velocity.y, _tuning.gravity * Dt + 0.01f);
                    if (run.Hero.GearLift.y > 1f) lifted++;
                }
            }
            Assert.Greater(lifted, 3);
            Assert.Greater(plain, 3);
        }

        /// <summary>A run in the moment he is on the rope to a ring on a gear.</summary>
        private ClimbRun Zipping(uint seed)
        {
            bool there = false;
            ClimbRun run = new ClimbBot(_tuning).Play(seed, 30f, r => there = r.Seconds > 3f && r.Hero.State == HookState.Zipping
                && r.Hero.Hooked is { Kind: TargetKind.Ring, Gear: not null } && Vector2.Distance(r.Hero.Position, r.Hero.Hooked.Position) > 2f);
            return there ? run : null;
        }

        [Test]
        public void ASwingLetGoAsTheRingRisesFliesHigher()
        {
            var speeds = new List<float>();
            for (int wait = 0; wait < 24; wait++)
            {
                ClimbRun run = Zipping(5);
                while (run.Hero.State != HookState.Swinging) run.Step(new ClimbInput { HookHeld = true });
                for (int i = 0; i < 15 + wait * 6; i++) run.Step(new ClimbInput { HookHeld = true });
                Gear gear = run.Hero.Hooked.Gear;
                run.Step(default);
                Assert.Less(Vector2.Distance(gear.Lift, run.Hero.GearLift), 0.01f);
                speeds.Add(run.Hero.GearLift.y);
            }
            Assert.Greater(speeds.Max(), 1.5f);
            Assert.AreEqual(0f, speeds.Min());
        }

        // ---- The False Ring

        [Test]
        public void TheFalseRingBlinksEvery1AndAHalfSecondsAndIsHeardNearby()
        {
            var near = new Enemy(EnemyKind.FalseRing, Vector2.zero, 2, 0.3f, _tuning);
            var far = new Enemy(EnemyKind.FalseRing, Vector2.zero, 2, 0.3f, _tuning);
            Assert.AreEqual(1f, near.Health);
            int shut = 0, heard = 0;
            for (int i = 0; i < 60 * 15; i++)
            {
                near.Step(new Vector2(0f, -4f), Heat.Cold, Dt);
                far.Step(new Vector2(0f, -20f), Heat.Cold, Dt);
                if (near.Blinking) shut++;
                if (near.WarnsNow) heard++;
                Assert.IsFalse(far.WarnsNow);
                Assert.IsFalse(near.Warning, "no mark above it, or anyone would know");
            }
            Assert.AreEqual(10, heard, 1);
            Assert.AreEqual(_tuning.falseRingBlinkTime * 10f, shut * Dt, 0.4f);
            Assert.GreaterOrEqual(_tuning.falseRingBlinkTime, 0.35f);
        }

        [Test]
        public void HookingAFalseRingBitesAndPaysNothing()
        {
            Enemy bitten = null;
            int flames = 0, pot = 0, kills = 0;
            ClimbRun run = PlayUntil(r =>
            {
                if (r.Hero.ArrivedAt is Enemy { Type: EnemyKind.FalseRing } ring && r.Flames < flames)
                {
                    bitten = ring;
                    return true;
                }
                (flames, pot, kills) = (r.Flames, r.Pot.Held, r.Stats.HookKills);
                return false;
            });
            Assert.IsTrue(bitten.Gone, "it bites once");
            Assert.AreEqual(flames - 1, run.Flames);
            Assert.AreEqual(0, run.Pot.Held);
            Assert.AreEqual(kills, run.Stats.HookKills);
            Assert.IsTrue(run.Ended || run.Hero.State == HookState.Ready, "he still flies on");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AWellTimedBiteIsNoPrize(bool early)
        {
            int bites = 0;
            for (uint seed = 1; seed <= 60; seed++)
            {
                bool there = false;
                ClimbRun run = new ClimbBot(_tuning) { CatchError = 0.05f }.Play(seed, 60f, r => there = r.Hero.State == HookState.Zipping
                    && r.Hero.Hooked is Enemy { Type: EnemyKind.FalseRing } && Vector2.Distance(r.Hero.Position, r.Hero.Hooked.Position) < 0.8f);
                if (!there) continue;
                int chain = run.Hero.Chain, clean = run.Hero.CleanCatches, coins = run.Pot.Banked;
                if (early) run.Step(Press);
                while (run.Hero.State == HookState.Zipping) run.Step(default);
                if (run.Ended) continue;
                if (!early) run.Step(Press);
                bites++;
                Assert.LessOrEqual(run.Hero.Chain, chain);
                Assert.AreEqual(clean, run.Hero.CleanCatches);
                Assert.AreEqual(Vector2.zero, run.Hero.GearLift);
                Assert.AreEqual(coins, run.Pot.Banked);
            }
            Assert.Greater(bites, 3);
        }

        [Test]
        public void SparksPassThroughAFalseRing()
        {
            var tower = new Tower(3, _tuning);
            tower.BuildTo(200f);
            Enemy ring = tower.Enemies.First(e => e.Type == EnemyKind.FalseRing);
            var gun = new SparkGun(_tuning);
            var defeated = new List<Enemy>();
            bool crossed = false;
            for (int i = 0; i < 120; i++)
            {
                gun.Step(ring.Position + Vector2.down * 1.5f, Heat.Cold, tower, defeated, Dt);
                CollectionAssert.DoesNotContain(defeated, ring);
                crossed |= gun.Sparks.Any(s => s.Position.y > ring.Position.y + ring.Radius && Mathf.Abs(s.Position.x - ring.Position.x) < ring.Radius);
            }
            Assert.IsTrue(crossed);
            Assert.IsFalse(ring.Gone);
        }

        [Test]
        public void TheClockWeightFallsOnEnemies() =>
            PlayUntil(run => run.Tower.Topples.Any(t => t.Type == ToppleKind.ClockWeight && t.Hits > 0));

        [Test]
        public void TouchingAFalseRingIsHarmless()
        {
            int touched = 0;
            for (uint seed = 1; seed <= 60; seed++)
            {
                int hurts = 0;
                new ClimbBot(_tuning) { Wary = true }.Play(seed, 40f, run =>
                {
                    Enemy ring = run.Tower.Enemies.FirstOrDefault(e => e.Type == EnemyKind.FalseRing && !e.Gone && e.Touches(run.Hero.Position, 0.3f));
                    bool alone = run.Tower.Enemies.All(e => e == ring || Vector2.Distance(e.Position, run.Hero.Position) > 2.5f) && run.Hero.FeetY > run.Blaze.Y + 1f && run.Fight == null;
                    if (ring != null && alone && run.Hero.State == HookState.Ready)
                    {
                        touched++;
                        Assert.AreEqual(hurts, run.Stats.Hurts);
                    }
                    hurts = run.Stats.Hurts;
                    return false;
                });
            }
            Assert.Greater(touched, 0);
        }

        // ---- The Regulator

        [Test]
        public void TheChestOpensOnlyWhileTheHandsLineUpAndNeverShutsOnTheRope()
        {
            var boss = new Regulator(0f, _tuning);
            int openings = 0;
            float open = 0f, longest = 0f;
            bool before = false;
            for (int i = 0; i < 60 * 20; i++)
            {
                boss.Step(Vector2.zero, null, Dt);
                Assert.AreEqual(boss.Open, boss.Chest.Available);
                if (boss.Open) Assert.Less(Mathf.Min(boss.HandGap, 1f - boss.HandGap), 0.25f, "the hands are close");
                if (boss.Open && !before) openings++;
                open = boss.Open ? open + Dt : 0f;
                longest = Mathf.Max(longest, open);
                before = boss.Open;
            }
            Assert.AreEqual(20f / _tuning.regulatorLineUpEvery, openings, 1f);
            Assert.AreEqual(_tuning.regulatorOpenTime, longest, 0.05f);

            while (!boss.Open) boss.Step(Vector2.zero, null, Dt);
            for (int i = 0; i < 60 * 5; i++) boss.Step(Vector2.zero, boss.Chest, Dt);
            Assert.IsTrue(boss.Open);
        }

        [Test]
        public void EveryAttackWarnsLongEnoughAndCanBeDodged()
        {
            foreach (bool angry in new[] { false, true })
            {
                var hero = new Vector2(0.5f, 6f);
                var boss = new Regulator(0f, _tuning);
                if (angry) boss.Damage(_tuning.regulatorHealth * 0.6f);
                Assert.AreEqual(angry, boss.Angry);
                var hit = new HashSet<OwlAttack>();
                float warned = 0f;
                for (int i = 0; i < 60 * 60; i++)
                {
                    boss.Step(hero, null, Dt);
                    if (boss.Warning) warned += Dt;
                    else if (warned > 0f)
                    {
                        Assert.GreaterOrEqual(warned, 0.35f);
                        warned = 0f;
                    }
                    Assert.Greater(boss.Gap(boss.Chest.Position, Half), 0f, "a strike is safe");
                    Assert.IsTrue(Enumerable.Range(-39, 79).Any(x => boss.Gap(new Vector2(x * 0.1f, hero.y), Half) > 0.3f), "there is always room beside it");
                    if (boss.Swinging) Assert.Greater(boss.Gap(hero + Vector2.up * 2.5f, Half), 0f, "the pendulum passes under him");
                    if (boss.Gap(hero, Half) > 0f) continue;
                    if (boss.Swinging) hit.Add(OwlAttack.Pendulum);
                    else hit.Add(boss.Weights.Count > 0 ? OwlAttack.Weights : OwlAttack.Feathers);
                }
                Assert.AreEqual(angry ? 3 : 2, hit.Count, "standing still gets hit by all of them, and the third waits until it is angry");
            }
        }

        [Test]
        public void TheWeightsFallInTheOrderShownAndNeverTwoAtOneHeight()
        {
            var boss = new Regulator(0f, _tuning);
            while (boss.Attack != OwlAttack.Weights || !boss.Warning) boss.Step(new Vector2(-3f, 5f), null, Dt);
            Assert.AreEqual(2, boss.WeightLane(0), "far from him first");
            var order = new List<int>();
            var seen = new HashSet<Regulator.Weight>();
            for (int i = 0; i < 60 * 3; i++)
            {
                boss.Step(new Vector2(-3f, 5f), null, Dt);
                foreach (Regulator.Weight weight in boss.Weights)
                    if (seen.Add(weight)) order.Add(WickRow.LaneAt(weight.Position.x, _tuning.shaftHalfWidth));
                for (int k = 1; k < boss.Weights.Count; k++)
                    Assert.Greater(boss.Weights[k].Position.y - boss.Weights[k - 1].Position.y, 2f * (Half.y + Regulator.WeightHalfSize.y));
            }
            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, order);
        }

        [Test]
        public void TheFightCanBeWonInTimeAndPays80Coins()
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
                        Assert.That(r.Pot.Banked - before, Is.InRange(80, 82), "a loose coin may land in the same step");
                    }
                    return paid && r.Hero.Position.y > r.Tower.Boss.Bottom + 25f;
                });
                Assert.AreEqual(1, run.Stats.BossesBeaten, $"seed {seed} never won: {run.Stats.BossSeconds} s");
                seconds.Add(run.Stats.BossSeconds);
            }
            seconds.Sort();
            TestContext.WriteLine($"fight: {seconds[3]:F0} to {seconds[26]:F0} s, median {seconds[15]:F0} s");
            Assert.That(seconds[15], Is.InRange(17f, 28f), $"the design wants 20 to 25 s: {seconds[3]:F0} to {seconds[26]:F0}");
        }
    }
}
