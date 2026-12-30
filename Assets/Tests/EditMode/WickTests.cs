using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EmberHook.Tests
{
    /// <summary>The seven wicks of Phase 4 and the four fusions. KitchenTests has the first eight wicks.</summary>
    public class WickTests
    {
        private ClimbTuning _tuning;

        [SetUp]
        public void Copy() => _tuning = Object.Instantiate(TestTuning.Load());

        [TearDown]
        public void Drop() => Object.DestroyImmediate(_tuning);

        /// <summary>Plays bots that burn these wicks from the start, until something happens in one of the runs.</summary>
        private ClimbRun PlayUntil(Func<ClimbRun, bool> done, Action<ClimbBot> set, params Wick[] wicks)
        {
            _tuning.firstWickMeters = 1e6f; // no others
            for (uint seed = 1; seed < 80; seed++)
            {
                var run = new ClimbRun(seed, _tuning);
                foreach (Wick wick in wicks) run.LightWick(wick);
                var bot = new ClimbBot(_tuning);
                set?.Invoke(bot);
                bool happened = false;
                bot.Play(run, 90f, r => happened = done(r));
                if (happened) return run;
            }
            Assert.Fail("never happened in 80 runs");
            return null;
        }

        private static void Fighter(ClimbBot bot) => bot.LikesEnemies = bot.Wary = true;
        private static void Quick(ClimbBot bot) => bot.Rhythm = 0.4f;

        // ---- Offers

        [Test]
        public void TheOtherHalfIsAlwaysOfferedAndInAnyLane()
        {
            var pairs = new[]
            {
                (Wick.DoubleKnot, Wick.Wildfire, Fusion.ChainLightning), (Wick.BowlingBall, Wick.BadTaste, Fusion.WreckingBall),
                (Wick.LongRope, Wick.MagnetTip, Fusion.GoldFishing), (Wick.SlowBurn, Wick.TwinFlame, Fusion.Lighthouse)
            };
            foreach ((Wick one, Wick other, Fusion fusion) in pairs)
                foreach ((Wick held, Wick missing) in new[] { (one, other), (other, one) })
                {
                    var lanes = new HashSet<int>();
                    for (uint seed = 0; seed < 60; seed++)
                    {
                        var wicks = new WickSet(seed);
                        wicks.Light(held);
                        Assert.AreEqual(fusion, wicks.Completes(missing));
                        Assert.IsFalse(wicks.Has(fusion));
                        Wick[] offer = wicks.Offer();
                        lanes.Add(Array.IndexOf(offer, missing));
                        Assert.AreEqual(3, offer.Select(WickSet.Group).Distinct().Count());
                        wicks.Light(missing);
                        Assert.IsTrue(wicks.Has(fusion));
                    }
                    CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, lanes);
                }
        }

        [Test]
        public void EveryWickAndFusionHasItsOwnWords()
        {
            var wicks = (Wick[])Enum.GetValues(typeof(Wick));
            Fusion[] fusions = ((Fusion[])Enum.GetValues(typeof(Fusion))).Where(f => f != Fusion.None).ToArray();
            Assert.AreEqual(15, wicks.Length);
            CollectionAssert.AllItemsAreUnique(wicks.Select(WickWords.Name).Concat(fusions.Select(WickWords.Name)));
            CollectionAssert.AllItemsAreUnique(wicks.Select(w => WickWords.Effect(w, _tuning)).Concat(fusions.Select(WickWords.Effect)));
            CollectionAssert.AreEquivalent(new[] { 4, 4, 3, 2, 2 }, wicks.GroupBy(WickSet.Group).Select(g => g.Count()));
        }

        // ---- Wicks

        [Test]
        public void SpringCoilLaunchesHigherAndLeavesTheSharedNumbersAlone()
        {
            float launch = TestTuning.Load().launchSpeed;
            ClimbRun run = PlayUntil(r => r.Hero.ArrivedAt != null && r.Hero.State == HookState.Ready && r.Hero.Momentum == 0, null, Wick.SpringCoil);
            Assert.AreEqual(launch + _tuning.springCoilLaunch, run.Hero.Velocity.y, 0.01f);
            Assert.AreEqual(launch, TestTuning.Load().launchSpeed);
            Assert.AreEqual(launch, _tuning.launchSpeed);
        }

        [Test]
        public void MagnetTipPullsCoinsThatAlwaysArrive()
        {
            ClimbRun run = PlayUntil(r => r.Coins.Count(c => c.Pulled) > 1 && r.Hero.ArrivedAt != null, Fighter, Wick.MagnetTip);
            int coins = run.Coins.Count(c => c.Pulled), banked = run.Pot.Banked;
            Assert.IsTrue(run.Coins.All(c => c.Pulled || Vector2.Distance(c.Position, run.Hero.Position) > _tuning.magnetReach));
            for (int i = 0; i < 30; i++) run.Step(default);
            Assert.IsFalse(run.Coins.Any(c => c.Pulled));
            Assert.GreaterOrEqual(run.Pot.Banked, banked + coins);
            Assert.Greater(_tuning.magnetSpeed, _tuning.zipSpeed * (1f + _tuning.momentumStep * _tuning.momentumMost));
        }

        [Test]
        public void HotOilBurnsEnemiesBesideTheFall()
        {
            int before = 0;
            PlayUntil(r =>
            {
                OilDrop hit = r.Oil.FirstOrDefault(d => d.Hit.Any(e => e.Gone));
                bool paid = hit != null && r.Stats.ToppleHits > before;
                before = r.Stats.ToppleHits;
                if (hit != null) Assert.IsTrue(hit.Hit.All(e => e.Type != EnemyKind.FalseRing && e.Hookable));
                return paid;
            }, null, Wick.HotOil);
        }

        [Test]
        public void SlowBurnLosesOneLevelOfHeatOnALedge()
        {
            foreach ((int chain, int after) in new[] { (0, 0), (2, 0), (4, 0), (6, 3), (9, 3), (10, 6), (40, 6) }) Assert.AreEqual(after, LanternHeat.Cooled(chain));
            foreach (bool burning in new[] { true, false })
            {
                int chain = 0;
                ClimbRun run = PlayUntil(r =>
                {
                    if (r.Hero.LandedOn != null && chain >= 6) return true;
                    chain = r.Hero.Chain;
                    return false;
                }, b => b.Banks = true, burning ? new[] { Wick.SlowBurn } : Array.Empty<Wick>());
                Assert.AreEqual(burning ? LanternHeat.Cooled(chain) : 0, run.Hero.Chain);
            }
        }

        [Test]
        public void LooseChangeScattersCoinsFromAThrownEnemy()
        {
            int coins = 0;
            PlayUntil(r =>
            {
                bool more = r.Stats.HookKills == 1 && r.Coins.Count == coins + _tuning.looseChangeCoins;
                coins = r.Coins.Count;
                return more;
            }, Fighter, Wick.LooseChange);
        }

        [Test]
        public void ShortFusePaysFourTimesAtABrazierAndNothingOnALedge()
        {
            foreach (bool fire in new[] { true, false })
            {
                int held = 0, banked = 0;
                ClimbRun run = PlayUntil(r =>
                {
                    if (r.Hero.LandedOn != null && held > 0 && r.Coins.Count == 0 && r.Note == NoteKind.Brazier == fire && r.Hero.LandedOn.Lit == fire) return true;
                    (held, banked) = (r.Pot.Held, r.Pot.Banked);
                    return false;
                }, b => { b.Banks = fire; b.Rhythm = fire ? 0.6f : 0.9f; }, Wick.ShortFuse);
                Assert.AreEqual(fire ? 0 : held, run.Pot.Held);
                Assert.AreEqual(fire ? banked + 4 * held : banked, run.Pot.Banked);
            }
        }

        [Test]
        public void GlassLampTakesAFlameForGoodButNeverTheLastOne()
        {
            var run = new ClimbRun(1, _tuning);
            run.LightWick(Wick.GlassLamp);
            Assert.AreEqual(2, run.Flames);
            Assert.AreEqual(2, run.MostFlames);
            Assert.AreEqual(1.5f * _tuning.sparkDamage, run.Lantern.Damage);
            _tuning.flames = 1;
            var last = new ClimbRun(1, _tuning);
            last.LightWick(Wick.GlassLamp);
            Assert.AreEqual(1, last.Flames);
            Assert.IsFalse(last.Ended);
        }

        // ---- Fusions

        [Test]
        public void TheSecondHalfTellsTheFusion()
        {
            var run = new ClimbRun(1, _tuning);
            run.LightWick(Wick.SlowBurn);
            Assert.AreEqual(NoteKind.WickLit, run.Note);
            run.LightWick(Wick.TwinFlame);
            Assert.AreEqual(NoteKind.Fused, run.Note);
            Assert.AreEqual(Fusion.Lighthouse, run.NoteFusion);
            Assert.AreEqual(2, run.Wicks.Burning.Count);
        }

        [Test]
        public void ChainLightningStrikesEveryEnemyOnScreen()
        {
            Dictionary<Enemy, Vector2> alive = new();
            ClimbRun run = PlayUntil(r =>
            {
                if (r.SinceArc == 0f && r.Arc.Count > 3) return true;
                alive = r.Tower.Enemies.Where(e => e.FairGame).ToDictionary(e => e, e => e.Position);
                return false;
            }, Fighter, Wick.DoubleKnot, Wick.Wildfire);
            float top = run.Hero.Position.y + _tuning.sparkRange;
            Enemy[] onScreen = alive.Where(e => e.Value.y > run.Blaze.Y + 1f && e.Value.y < top - 1f).Select(e => e.Key).ToArray();
            Assert.Greater(onScreen.Length, 2);
            Assert.IsTrue(onScreen.All(e => e.SinceHooked == 0f));
            Assert.IsTrue(alive.Where(e => e.Value.y > top + 1f).All(e => e.Key.SinceHooked > 0f), "nothing he cannot see");
        }

        [TestCase(Wick.DoubleKnot, Wick.DoubleKnot)]
        [TestCase(Wick.DoubleKnot, Wick.Wildfire)]
        [TestCase(Wick.SlowBurn, Wick.TwinFlame)]
        [TestCase(Wick.HotOil, Wick.HotOil)]
        public void NoPowerSpotsAFalseRingForHim(Wick one, Wick other)
        {
            ClimbTuning real = _tuning;
            _tuning = TestTuning.WithFirst("The Clockwork", 0, 0, 0);
            _tuning.firstWickMeters = 1e6f;
            try
            {
                int met = 0;
                for (uint seed = 1; seed <= 25; seed++)
                {
                    var run = new ClimbRun(seed, _tuning);
                    run.LightWick(one);
                    if (other != one) run.LightWick(other);
                    var bot = new ClimbBot(_tuning) { Rhythm = 0.35f };
                    Fighter(bot);
                    bot.Play(run, 40f, r =>
                    {
                        bool thrown = r.Bodies.Count > 0 || r.Tower.Topples.Any(t => t.Falling);
                        foreach (Enemy ring in r.Tower.Enemies.Where(e => e.Type == EnemyKind.FalseRing))
                        {
                            if (Vector2.Distance(ring.Position, r.Hero.Position) < 5f) met++;
                            if (ring != r.Hero.ArrivedAt) Assert.Greater(ring.SinceHooked, 0f);
                            Assert.IsFalse(r.Burst.Contains(ring.Position) && !thrown && ring != r.Hero.ArrivedAt);
                        }
                        return false;
                    });
                }
                Assert.Greater(met, 100);
            }
            finally
            {
                TestTuning.Drop(_tuning);
                _tuning = real;
            }
        }

        [Test]
        public void AWreckingBallGrowsWithEachHitUpToALimit()
        {
            ClimbRun run = PlayUntil(r => r.Bodies.Any(b => b.Hit.Count >= 3), Fighter, Wick.BowlingBall, Wick.BadTaste);
            foreach (HurledBody body in run.Bodies)
                Assert.AreEqual(Mathf.Min(HurledBody.StartRadius + _tuning.wreckingBallGrowth * (body.Hit.Count - 1), _tuning.wreckingBallMost), body.Radius, 0.001f);
            Assert.IsTrue(run.Bodies.All(b => Mathf.Abs(b.Position.x) <= _tuning.shaftHalfWidth - b.Radius + 0.001f || b.Hit.Count > 1), "it stays in the shaft");
        }

        [Test]
        public void GoldFishingGrabsTheTreasureFromAfar()
        {
            _tuning.mealsPerBurp = 1;
            PlayUntil(r => r.Note == NoteKind.Treasure && r.Hero.ArrivedAt != null && r.Hero.ArrivedAt.Kind != TargetKind.Treasure, Fighter, Wick.LongRope, Wick.MagnetTip);
        }

        [Test]
        public void TheLighthouseSweepsAtWhiteHeatOnlyAndHitsBesideHim()
        {
            float left = 0f, right = 0f;
            PlayUntil(r =>
            {
                Assert.AreEqual(r.Heat == Heat.White && r.Started, r.Lantern.Beaming || r.Heat == Heat.White && r.Hero.ArrivedAt != null, "one step after the heat");
                if (!r.Lantern.Beaming) return false;
                left = Mathf.Min(left, r.Lantern.BeamTo.x - r.Lantern.BeamFrom.x);
                right = Mathf.Max(right, r.Lantern.BeamTo.x - r.Lantern.BeamFrom.x);
                bool beside = r.Burst.Any(b => Mathf.Abs(b.x - r.Hero.Position.x) > 2f) && r.Bodies.Count == 0 && r.Tower.Topples.All(t => !t.Falling);
                return beside && left < -8f && right > 8f;
            }, Quick, Wick.SlowBurn, Wick.TwinFlame);
        }
    }
}
