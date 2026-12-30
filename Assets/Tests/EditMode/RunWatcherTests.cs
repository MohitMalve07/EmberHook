using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    /// <summary>What sound and effects are told must match what the run counted.</summary>
    public class RunWatcherTests
    {
        private ClimbTuning _tuning;

        [SetUp]
        public void Copy() => _tuning = Object.Instantiate(TestTuning.Load());

        [TearDown]
        public void Drop() => Object.DestroyImmediate(_tuning);

        private ClimbRun Watch(uint seed, List<Happening> told, System.Action<ClimbRun> before = null)
        {
            RunWatcher watcher = null;
            return new ClimbBot(_tuning) { Banks = seed % 2 == 0, LikesEnemies = seed % 3 == 0, CatchError = seed % 5 == 0 ? 0.12f : -1f }.Play(seed, 120f, run =>
            {
                if (watcher == null)
                {
                    before?.Invoke(run);
                    watcher = new RunWatcher();
                    watcher.Begin(run);
                    return false;
                }
                watcher.AfterStep(run);
                told.AddRange(watcher.New);
                watcher.Clear();
                return false;
            });
        }

        [Test]
        public void EverythingTheRunCountsIsToldOnce()
        {
            _tuning.bossMeters = 300f;
            _tuning.brazierEveryMeters = 60f;
            _tuning.flames = 6;
            var seen = new HashSet<RunEvent>();
            int emptyBraziers = 0;
            for (uint seed = 1; seed <= 40; seed++)
            {
                var told = new List<Happening>();
                ClimbRun run = Watch(seed, told);
                int Count(RunEvent what) => told.Count(h => h.What == what);
                RunStats stats = run.Stats;
                Assert.AreEqual(stats.HurtByBlaze + stats.HurtByBoss + stats.HurtByEnemies, Count(RunEvent.Hurt), $"seed {seed}");
                Assert.AreEqual(stats.HookKills, Count(RunEvent.Hurled), $"seed {seed}");
                Assert.AreEqual(stats.Singed, Count(RunEvent.Singed), $"seed {seed}");
                Assert.AreEqual(stats.BossesBeaten, Count(RunEvent.BossBeaten), $"seed {seed}");
                Assert.AreEqual(stats.BraziersLit, Count(RunEvent.BrazierLit), $"seed {seed}");
                Assert.AreEqual(run.Blaze.Meals, Count(RunEvent.BlazeMeal), $"seed {seed}");
                Assert.AreEqual(run.Lantern.Fired, Count(RunEvent.Spark), 1, $"seed {seed}");
                Assert.AreEqual(run.Hero.CleanCatches, Count(RunEvent.CleanCatch), $"seed {seed}");
                Assert.AreEqual(run.Hero.LetGos, Count(RunEvent.LetGo), $"seed {seed}");
                Assert.AreEqual(run.Ended ? 1 : 0, Count(RunEvent.LastFlameOut), $"seed {seed}");
                Assert.That(Count(RunEvent.HookHit), Is.InRange(run.Hero.Hooks - stats.HurtByBlaze - stats.HurtByBoss - 1, run.Hero.Hooks), $"seed {seed}: these hits drop a flying rope");
                emptyBraziers += told.Count(h => h.What == RunEvent.BrazierLit && h.Count == 0);
                seen.UnionWith(told.Select(h => h.What));
            }
            seen.Remove(RunEvent.Fusion); // too rare here, see below
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(RunEvent)).Cast<RunEvent>().Where(e => e != RunEvent.Fusion), seen, "each one happens in 40 runs");
            TestContext.WriteLine($"braziers lit without a pot: {emptyBraziers}");
        }

        [Test]
        public void AHitThatTheSpareCandleSavesStillHurts()
        {
            _tuning.flames = 1;
            var told = new List<Happening>();
            var run = new ClimbRun(1, _tuning);
            run.LightWick(Wick.SpareCandle);
            run.Step(default);
            var watcher = new RunWatcher();
            watcher.Begin(run);
            for (int i = 0; i < 6000 && !run.Ended; i++)
            {
                run.Step(new ClimbInput { HookPressed = i == 0 });
                watcher.AfterStep(run);
            }
            Assert.AreEqual(2, watcher.New.Count(h => h.What == RunEvent.Hurt), "the flames look the same before and after the first one");
            Assert.AreEqual(1, watcher.New.Count(h => h.What == RunEvent.LastFlameOut));
        }

        [Test]
        public void ABrazierWithoutAPotIsStillToldAndPaysNothing()
        {
            var told = new List<Happening>();
            _tuning.brazierEveryMeters = 60f;
            for (uint seed = 2; seed < 400 && !told.Any(h => h.What == RunEvent.BrazierLit && h.Count == 0); seed += 2)
            {
                told.Clear();
                Watch(seed, told, run => run.Pot.Steal(0));
            }
            Assert.IsTrue(told.Any(h => h.What == RunEvent.BrazierLit && h.Count == 0));
        }

        [TestCase(Fusion.ChainLightning, Wick.DoubleKnot, Wick.Wildfire)]
        [TestCase(Fusion.WreckingBall, Wick.BowlingBall, Wick.BadTaste)]
        [TestCase(Fusion.GoldFishing, Wick.LongRope, Wick.MagnetTip)]
        [TestCase(Fusion.Lighthouse, Wick.SlowBurn, Wick.TwinFlame)]
        public void AFusionIsToldWhenItDoesSomethingAndNeverWithHalfOfIt(Fusion fusion, Wick one, Wick other)
        {
            _tuning.firstWickMeters = 1e6f; // no others
            int Count(params Wick[] wicks)
            {
                int count = 0;
                for (uint seed = 3; seed <= 30; seed += 3)
                {
                    var told = new List<Happening>();
                    Watch(seed, told, run => { foreach (Wick wick in wicks) run.LightWick(wick); });
                    Happening[] tricks = told.Where(h => h.What == RunEvent.Fusion).ToArray();
                    Assert.IsTrue(tricks.All(h => h.Count == (int)fusion));
                    Assert.Less(tricks.Length, told.Count(h => h.What == RunEvent.HookHit) + 1, "not at every step");
                    count += tricks.Length;
                }
                return count;
            }
            int both = Count(one, other);
            TestContext.WriteLine($"{fusion}: {both} times in 10 runs");
            Assert.Greater(both, 0);
            Assert.AreEqual(0, Count(one));
            Assert.AreEqual(0, Count(other));
        }

        [Test]
        public void HookHitsCarryTheChainThatSetsTheirPitch()
        {
            var told = new List<Happening>();
            Watch(4, told);
            int[] chains = told.Where(h => h.What == RunEvent.HookHit).Select(h => h.Count).ToArray();
            Assert.AreEqual(1, chains[0]);
            Assert.AreEqual(2, chains[1]);
            Assert.Greater(chains.Max(), 5);
        }
    }
}
