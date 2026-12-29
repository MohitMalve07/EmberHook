using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    /// <summary>Pot, Heat, health, Blaze, sparks, enemies, hurling and fallen lanterns.</summary>
    public class RunRuleTests
    {
        private const float Dt = ClimbRun.StepTime;
        private readonly ClimbTuning _tuning = TestTuning.Load();
        private static ClimbInput Idle => default;
        private static ClimbInput Press => new() { HookPressed = true };

        private Enemy Make(EnemyKind type, float x, float y, int tier = 0) => new(type, new Vector2(x, y), tier, 0f, _tuning);

        // ---- Heat and pot

        [TestCase(0, Heat.Cold)] [TestCase(2, Heat.Cold)] [TestCase(3, Heat.Warm)] [TestCase(5, Heat.Warm)]
        [TestCase(6, Heat.Bright)] [TestCase(9, Heat.Bright)] [TestCase(10, Heat.White)] [TestCase(50, Heat.White)]
        public void ChainSetsTheHeat(int chain, Heat heat) => Assert.AreEqual(heat, LanternHeat.At(chain));

        [TestCase(1, 0, 3)] [TestCase(2, 1, 4)] [TestCase(5, 2, 7)] [TestCase(10, 5, 12)] [TestCase(25, 5, 12)]
        public void HooksAddToThePotUntilChainTen(int chain, int ring, int enemy)
        {
            var pot = new CoinPot();
            pot.HookRing(chain);
            Assert.AreEqual(ring, pot.Held);
            pot.Lose();
            pot.HookEnemy(chain);
            Assert.AreEqual(enemy, pot.Held);
            Assert.AreEqual(0, pot.Banked);
        }

        [Test]
        public void PayingLosingAndDoubling()
        {
            var pot = new CoinPot();
            pot.HookEnemy(4);
            Assert.AreEqual(6, pot.Pay(false));
            pot.HookEnemy(4);
            Assert.AreEqual(12, pot.Pay(true));
            pot.HookEnemy(4);
            Assert.AreEqual(6, pot.Lose());
            Assert.AreEqual(18, pot.Banked, "banked coins are safe");
            Assert.AreEqual(0, pot.Held);
        }

        // ---- Blaze

        [Test]
        public void AShoveWorksEvenAtTheMaximumGap()
        {
            var blaze = new Blaze(100f, _tuning);
            blaze.Step(120f, 0, Dt);
            Assert.AreEqual(106f, blaze.Y, 0.01f, "never more than 14 below");
            blaze.Eat();
            blaze.Step(120f, 0, Dt);
            Assert.AreEqual(104.5f, blaze.Y, 0.1f);
            for (int i = 0; i < 60 * 4; i++) blaze.Step(120f + i * 0.1f, 0, Dt);
            Assert.AreEqual(120f + 239 * 0.1f - 14f, blaze.Y, 0.01f, "it wins the shove back");
        }

        [Test]
        public void TheBlazeSpeedsUpWithEachTier()
        {
            float Speed(int tier)
            {
                var blaze = new Blaze(0f, _tuning);
                float before = blaze.Y;
                for (int i = 0; i < 60; i++) blaze.Step(0f, tier, Dt);
                return (blaze.Y - before) * _tuning.metersPerUnit;
            }
            Assert.AreEqual(10f, Speed(0), 0.05f);
            Assert.AreEqual(11.4f, Speed(1), 0.05f);
            Assert.AreEqual(0, _tuning.TierAt(799f));
            Assert.AreEqual(1, _tuning.TierAt(800f));
            Assert.AreEqual(2, _tuning.TierAt(9000f));
        }

        [Test]
        public void TouchingTheBlazeCostsAFlameAndThrowsTheHeroTenUnits()
        {
            var run = new ClimbRun(1, _tuning);
            run.Step(Idle);
            run.Step(Press);
            for (int i = 0; i < 900 && run.Flames == 3; i++) run.Step(Idle);
            Assert.AreEqual(2, run.Flames);
            Assert.IsTrue(run.Safe);
            float from = run.Hero.Position.y, top = from;
            while (run.Hero.Velocity.y > 0f)
            {
                run.Step(Idle);
                top = Mathf.Max(top, run.Hero.Position.y);
            }
            Assert.AreEqual(10f, top - from, 0.3f);

            for (int i = 0; i < 3000 && !run.Ended; i++) run.Step(Idle);
            Assert.IsTrue(run.Ended);
            Assert.AreEqual(0, run.Flames);
            Assert.AreEqual("Blaze", run.EndCause);
            Assert.AreEqual(3, run.Stats.HurtByBlaze);
        }

        // ---- Sparks

        private int ShotsPerSecond(Heat heat)
        {
            var gun = new SparkGun(_tuning);
            var tower = new Tower(1, _tuning);
            var defeated = new List<Enemy>();
            for (int i = 0; i < 6000; i++) gun.Step(new Vector2(0f, -90f), heat, tower, defeated, Dt);
            return gun.Fired;
        }

        [Test]
        public void HeatSpeedsUpTheSparks()
        {
            float cold = ShotsPerSecond(Heat.Cold);
            Assert.AreEqual(1.15f, ShotsPerSecond(Heat.Warm) / cold, 0.02f);
            Assert.AreEqual(1.30f, ShotsPerSecond(Heat.Bright) / cold, 0.02f);
            Assert.Greater(_tuning.sparkSpeed, _tuning.zipSpeed);
        }

        [Test]
        public void ShieldsStopSparksUntilStrippedAndTheClaimedEnemyIsSafe()
        {
            Tower tower = TowerWith(EnemyKind.ShieldGuard, out Enemy guard);
            var gun = new SparkGun(_tuning);
            var defeated = new List<Enemy>();
            Vector2 below = guard.Position + Vector2.down * 3f;
            float health = guard.Health;
            void Shoot(int steps) { for (int i = 0; i < steps && !guard.Gone; i++) gun.Step(below, Heat.White, tower, defeated, Dt); }

            Shoot(120);
            Assert.AreEqual(health, guard.Health);
            guard.Strip();
            guard.Claimed = true;
            Shoot(120);
            Assert.AreEqual(health, guard.Health);
            guard.Claimed = false;
            Shoot(600);
            Assert.IsTrue(guard.Gone);
        }

        /// <summary>A real tower cut down to one enemy of the wanted type.</summary>
        private Tower TowerWith(EnemyKind type, out Enemy enemy)
        {
            for (uint seed = 0; seed < 50; seed++)
            {
                var tower = new Tower(seed, _tuning);
                tower.BuildTo(270f);
                enemy = tower.Enemies.FirstOrDefault(e => e.Type == type && tower.Enemies.All(o => o == e || Vector2.Distance(o.Position, e.Position) > 2.5f));
                if (enemy != null) return tower;
            }
            enemy = null;
            Assert.Fail("no " + type);
            return null;
        }

        // ---- Enemies

        [Test]
        public void EnemyHealthFollowsTheDesign()
        {
            Assert.AreEqual(2, Make(EnemyKind.SootSprite, 0, 0).Health);
            Assert.AreEqual(3, Make(EnemyKind.SootSprite, 0, 0, 2).Health);
            Assert.AreEqual(5, Make(EnemyKind.ShieldGuard, 0, 0).Health);
            Assert.AreEqual(7, Make(EnemyKind.ShieldGuard, 0, 0, 2).Health);
            Assert.IsFalse(Make(EnemyKind.Thornball, 0, 0).Hookable);
        }

        [Test]
        public void AMothChasesOnlyABrightLanternAndWarnsFirst()
        {
            Enemy moth = Make(EnemyKind.PageMoth, 0f, 10f);
            var hero = new Vector2(0f, 6f);
            for (int i = 0; i < 60; i++) moth.Step(hero, Heat.Warm, Dt);
            Assert.IsFalse(moth.Warning || moth.Chasing);

            Vector2 at = moth.Position;
            float warned = 0f;
            for (int i = 0; i < 60 && !moth.Chasing; i++)
            {
                moth.Step(hero, Heat.Bright, Dt);
                if (!moth.Warning) continue;
                warned += Dt;
                Assert.AreEqual(at, moth.Position, "it holds still while it warns");
            }
            Assert.GreaterOrEqual(warned, 0.35f - 2f * Dt);
            Assert.IsTrue(moth.Chasing);
        }

        [Test]
        public void AThornballInTheRopesPathBlocksIt()
        {
            var ball = new Vector2(0f, 3f);
            Assert.IsTrue(Tower.Blocks(ball, 0.8f, Vector2.zero, new Vector2(0f, 6f)));
            Assert.IsFalse(Tower.Blocks(ball, 0.8f, Vector2.zero, new Vector2(4f, 2f)));
            Assert.IsFalse(Tower.Blocks(ball, 0.8f, Vector2.zero, new Vector2(0f, 2f)), "behind the target does not count");
        }

        // ---- Whole runs, found by letting a simple player climb until the thing happens

        private ClimbRun PlayUntil(System.Func<ClimbRun, bool> done, bool enemiesFirst = false, bool banks = false,
            IReadOnlyList<FallenLantern> lanterns = null)
        {
            for (uint seed = 1; seed < 60; seed++)
            {
                bool happened = false;
                ClimbRun run = new ClimbBot(_tuning) { Rhythm = 0.6f, LikesEnemies = enemiesFirst, Wary = enemiesFirst, Banks = banks }
                    .Play(seed, 90f, r => happened = done(r), lanterns);
                if (happened) return run;
            }
            Assert.Fail("never happened in 60 runs");
            return null;
        }

        [Test]
        public void StrikingASpriteFillsThePotAndHurlsTheBody()
        {
            ClimbRun run = PlayUntil(r => r.Stats.HookKills == 1, true);
            Assert.AreEqual(1, run.Bodies.Count);
            Assert.GreaterOrEqual(run.Pot.Held, run.Hero.Chain + 2);
            Assert.Less(run.Bodies[0].Velocity.y, 0f);
        }

        [Test]
        public void AFedBlazeDropsBackAndTheFifthMealThrowsATreasure()
        {
            int meals = 0;
            float before = 0f;
            bool dropped = false;
            ClimbRun run = PlayUntil(r =>
            {
                if (r.Blaze.Meals > meals) dropped |= r.Blaze.Y < before;
                meals = r.Blaze.Meals;
                before = r.Blaze.Y;
                return r.Blaze.Meals == 5;
            }, true);
            Assert.IsTrue(dropped);
            HookTarget treasure = run.Tower.Targets.Single(t => t.Kind == TargetKind.Treasure);
            float top = treasure.Position.y, hero = run.Hero.Position.y;
            for (int i = 0; i < 600 && !treasure.Gone && !run.Ended; i++)
            {
                run.Step(Idle);
                top = Mathf.Max(top, treasure.Position.y);
            }
            Assert.Greater(top, hero, "it flies up past the player");
            Assert.IsTrue(treasure.Gone || run.Ended, "it is lost if nobody hooks it");
        }

        [Test]
        public void StrippingAGuardDropsCoinsAndDoesNotHurtTheHero()
        {
            ClimbRun run = PlayUntil(r => r.Hero.ArrivedAt is Enemy { Type: EnemyKind.ShieldGuard }, true);
            var guard = (Enemy)run.Hero.ArrivedAt;
            Assert.IsFalse(guard.Shielded);
            Assert.IsFalse(guard.Gone);
            Assert.AreEqual(_tuning.shieldCoins, run.Coins.Count);
            int flames = run.Flames;
            for (int i = 0; i < 12; i++) run.Step(Idle);
            Assert.AreEqual(flames, run.Flames, "the hero starts inside the guard and must get out unhurt");
        }

        [Test]
        public void ABrazierPaysDoubleOnceWithAChainOfThree()
        {
            int held = 0, banked = 0;
            ClimbRun run = PlayUntil(r =>
            {
                if (r.Stats.PotsAtBraziers == 1) return true;
                held = r.Pot.Held;
                banked = r.Pot.Banked;
                return false;
            }, banks: true);
            Assert.AreEqual(NoteKind.Brazier, run.Note);
            Assert.AreEqual(held * 2, run.NoteCoins);
            Assert.GreaterOrEqual(run.Pot.Banked, banked + held * 2);
            Assert.AreEqual(0, run.Hero.Chain);
            Assert.AreEqual(1, run.Tower.Ledges.Count(l => l.Lit));
        }

        [Test]
        public void GettingHurtLosesThePotButNotBankedCoinsOrTheChain()
        {
            int held = 0, banked = 0, chain = 0;
            ClimbRun run = PlayUntil(r =>
            {
                if (r.Stats.PotsLost == 1) return true;
                held = r.Pot.Held;
                banked = r.Pot.Banked;
                chain = r.Hero.Chain;
                return false;
            });
            Assert.Greater(held, 0);
            Assert.AreEqual(0, run.Pot.Held);
            Assert.GreaterOrEqual(run.Pot.Banked, banked);
            Assert.GreaterOrEqual(run.Hero.Chain, chain);
        }

        [Test]
        public void HiddenCoinsNeedABrightLantern()
        {
            ClimbRun run = PlayUntil(r => r.Heat < Heat.Bright && r.Tower.HiddenCoins.Any(c => Vector2.Distance(c, r.Hero.Position) < _tuning.coinPickupRadius));
            Vector2 coin = run.Tower.HiddenCoins.First(c => Vector2.Distance(c, run.Hero.Position) < _tuning.coinPickupRadius);
            CollectionAssert.Contains(run.Tower.HiddenCoins, coin);
            int before = 0;
            PlayUntil(r =>
            {
                bool took = before > 0 && r.Heat >= Heat.Bright && r.Tower.HiddenCoins.Count < before;
                before = r.Tower.HiddenCoins.Count(c => Vector2.Distance(c, r.Hero.Position) < 3f) > 0 ? r.Tower.HiddenCoins.Count : 0;
                return took;
            });
        }

        // ---- Fallen lantern

        [Test]
        public void AFallenLanternPaysAQuarterAndWaitsThreeRuns()
        {
            var waiting = new List<FallenLantern>();
            waiting = FallenLanterns.AfterRun(waiting, 500, 103, _tuning);
            Assert.AreEqual(25, waiting[0].bonus);
            Assert.AreEqual(500, waiting[0].height);
            for (int run = 2; run <= 3; run++)
            {
                waiting = FallenLanterns.AfterRun(waiting, 100, 0, _tuning);
                Assert.AreEqual(1, waiting.Count, "still there for run " + (run + 1));
            }
            Assert.IsEmpty(FallenLanterns.AfterRun(waiting, 100, 0, _tuning));

            waiting[0].Claimed = true;
            Assert.IsEmpty(FallenLanterns.AfterRun(waiting, 100, 3, _tuning), "claimed, and 3 coins are too few for a bonus");
        }

        [Test]
        public void HookingAFallenLanternPaysItsBonus()
        {
            var lantern = new FallenLantern { height = 60, bonus = 40, runsLeft = 3 };
            ClimbRun run = PlayUntil(r => r.Stats.LanternsClaimed == 1, lanterns: new[] { lantern });
            Assert.IsTrue(lantern.Claimed);
            Assert.AreEqual(NoteKind.FallenLantern, run.Note);
            Assert.GreaterOrEqual(run.Pot.Banked, 40);
        }

        [Test]
        public void LanternsSurviveSavingAndABrokenSave()
        {
            string real = FallenLanterns.Key;
            FallenLanterns.Key = "test_fallen_lanterns";
            try
            {
                FallenLanterns.Save(new List<FallenLantern> { new() { height = 321, bonus = 12, runsLeft = 2 } });
                Assert.AreEqual(321, FallenLanterns.Load().Single().height);
                PlayerPrefs.SetString(FallenLanterns.Key, "not json");
                Assert.IsEmpty(FallenLanterns.Load());
                PlayerPrefs.DeleteKey(FallenLanterns.Key);
                Assert.IsEmpty(FallenLanterns.Load());
            }
            finally
            {
                PlayerPrefs.DeleteKey(FallenLanterns.Key);
                FallenLanterns.Key = real;
            }
        }
    }
}
