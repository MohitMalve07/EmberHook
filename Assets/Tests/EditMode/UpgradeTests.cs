using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    public class UpgradeTests
    {
        private readonly List<Object> _made = new();
        private ClimbTuning _tuning;

        [SetUp]
        public void LoadTuning() => _tuning = TestTuning.Load();

        [TearDown]
        public void DropCopies()
        {
            foreach (Object made in _made) Object.DestroyImmediate(made);
            _made.Clear();
        }

        private PlayerSave With(UpgradeKind kind, int level)
        {
            var save = new PlayerSave { coins = 100000, earned = new List<UpgradeKind>(Upgrades.All) };
            for (int i = 0; i < level; i++) save = save.With(kind, _tuning);
            return save;
        }

        private ClimbTuning Raised(PlayerSave save, ClimbTuning from = null)
        {
            ClimbTuning raised = Upgrades.Raise(from != null ? from : _tuning, save);
            _made.Add(raised);
            return raised;
        }

        private static List<string> Different(ClimbTuning a, ClimbTuning b) => typeof(ClimbTuning).GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Where(f => f.FieldType.IsPrimitive && !f.GetValue(a).Equals(f.GetValue(b))).Select(f => f.Name).ToList();

        [Test]
        public void WithoutUpgradesNothingChanges() =>
            Assert.AreEqual(JsonUtility.ToJson(_tuning), JsonUtility.ToJson(Raised(new PlayerSave())));

        [TestCase(UpgradeKind.CoinMagnet, "coinMagnet", 0.45f, 1.8f)]
        [TestCase(UpgradeKind.SparkPower, "sparkDamage", 1.08f, 1.4f)]
        [TestCase(UpgradeKind.ExtraFlame, "flames", 4f, 6f)]
        [TestCase(UpgradeKind.LongArm, "hookReach", 6.3f, 7.2f)]
        [TestCase(UpgradeKind.HardHitter, "strikeDamage", 5f, 8f)]
        [TestCase(UpgradeKind.HeavyThrow, "blazeShove", 2f, 3.5f)]
        [TestCase(UpgradeKind.DeepPot, "potBonus", 0.08f, 0.4f)]
        [TestCase(UpgradeKind.WarmStart, "startChain", 3f, 3f)]
        public void EachUpgradeRaisesOnlyItsOwnNumber(UpgradeKind kind, string field, float first, float full)
        {
            string before = JsonUtility.ToJson(_tuning);
            int levels = _tuning.upgrades[(int)kind].prices.Length;
            foreach ((int level, float value) in new[] { (1, first), (levels, full) })
            {
                ClimbTuning raised = Raised(With(kind, level));
                CollectionAssert.AreEqual(new[] { field }, Different(_tuning, raised));
                Assert.AreEqual(value, System.Convert.ToSingle(typeof(ClimbTuning).GetField(field).GetValue(raised)), 0.0001f);
            }
            Assert.AreEqual(before, JsonUtility.ToJson(_tuning), "the shared numbers stay as they are");
        }

        [Test]
        public void ThePricesAreTheOnesOfTheDesign()
        {
            Assert.AreEqual(Upgrades.All.Count, _tuning.upgrades.Length);
            CollectionAssert.AreEqual(new[] { (4, 60, 700), (5, 90, 1450), (3, 150, 3000), (4, 100, 1400), (4, 100, 1400), (4, 120, 950), (5, 130, 3500), (1, 4000, 4000) },
                _tuning.upgrades.Select(u => (u.prices.Length, u.prices[0], u.prices[^1])));
            foreach (UpgradeNumbers upgrade in _tuning.upgrades) CollectionAssert.IsOrdered(upgrade.prices);
            CollectionAssert.IsOrdered(_tuning.masteryPrices);
            CollectionAssert.IsOrdered(_tuning.masteryFoes);
            Assert.AreEqual(_tuning.masteryFoes.Length, _tuning.masteryPrices.Length);
            int all = _tuning.upgrades.Sum(u => u.prices.Sum()) + _tuning.lanterns.Sum(l => l.price) + _tuning.lanterns.Length * _tuning.masteryPrices.Sum();
            Assert.That(all, Is.InRange(40000, 45000), "the GDD allows the whole shop 45,000 coins, or about 185 regular runs");
        }

        [Test]
        public void ALevelNeedsItsTaskAndItsPriceAndEndsAtTheLast()
        {
            Assert.IsNull(new PlayerSave { coins = 59 }.With(UpgradeKind.CoinMagnet, _tuning));
            Assert.IsNull(new PlayerSave { coins = 9999 }.With(UpgradeKind.LongArm, _tuning), "not earned");
            var before = new PlayerSave { coins = 100, earned = { UpgradeKind.LongArm } };
            PlayerSave after = before.With(UpgradeKind.LongArm, _tuning);
            Assert.AreEqual((0, 1), (after.coins, after.Level(UpgradeKind.LongArm, _tuning)));
            Assert.AreEqual((100, 0), (before.coins, before.Level(UpgradeKind.LongArm, _tuning)), "the save from before stays as it was");

            foreach (UpgradeKind kind in Upgrades.All)
            {
                UpgradeNumbers numbers = _tuning.upgrades[(int)kind];
                PlayerSave full = With(kind, numbers.prices.Length);
                Assert.AreEqual(100000 - numbers.prices.Sum(), full.coins);
                Assert.IsTrue(full.IsFull(kind, _tuning));
                Assert.IsNull(full.With(kind, _tuning));
            }
            Assert.AreEqual(3, new PlayerSave { upgrades = { 0, 0, 99 } }.Level(UpgradeKind.ExtraFlame, _tuning), "from a version with more levels");
        }

        [TestCase(UpgradeKind.LongArm, 5)]
        [TestCase(UpgradeKind.HardHitter, 10)]
        [TestCase(UpgradeKind.HeavyThrow, 3)]
        [TestCase(UpgradeKind.DeepPot, 3)]
        [TestCase(UpgradeKind.WarmStart, 10)]
        public void ARunOpensAnUpgradeAtTheRightCountAndItStaysOpen(UpgradeKind kind, int count)
        {
            Assert.IsFalse(After(count - 1).IsOpen(kind, _tuning));
            PlayerSave open = After(count);
            CollectionAssert.AreEqual(new[] { kind }, open.earned);
            CollectionAssert.AreEqual(new[] { kind }, open.After(new ClimbRun(4, _tuning), _tuning).earned, "a poor run later takes nothing away");

            PlayerSave After(int done)
            {
                var run = new ClimbRun(4, _tuning);
                if (kind == UpgradeKind.LongArm) typeof(Climber).GetProperty(nameof(Climber.LongestChain)).SetValue(run.Hero, done);
                if (kind == UpgradeKind.HardHitter) run.Stats.Strikes = done;
                if (kind == UpgradeKind.HeavyThrow) run.Stats.HookKills = done;
                if (kind == UpgradeKind.DeepPot) run.Stats.BraziersLit = done;
                if (kind == UpgradeKind.WarmStart) run.Stats.BestHeat = LanternHeat.At(done);
                return new PlayerSave().After(run, _tuning);
            }
        }

        [Test]
        public void OnlyHooksThatDoDamageAreStrikes()
        {
            int strikes = 0, strips = 0, bites = 0;
            foreach (string floor in new[] { "The Library", "The Clockwork" })
            {
                ClimbTuning tuning = TestTuning.WithFirst(floor, 0, 0, 0);
                _made.Add(tuning);
                tuning.flames = 50;
                for (uint seed = 1; seed <= 12; seed++)
                {
                    int expected = 0;
                    Enemy roped = null;
                    bool shielded = false;
                    ClimbRun run = new ClimbBot(tuning) { LikesEnemies = true }.Play(seed, 40f, r =>
                    {
                        if (r.Hero.ArrivedAt is Enemy { Type: EnemyKind.FalseRing }) bites++;
                        else if (r.Hero.ArrivedAt is Enemy hit && hit == roped && shielded) strips++;
                        else if (r.Hero.ArrivedAt?.Kind is TargetKind.Enemy or TargetKind.BossWeakPoint) expected++;
                        roped = r.Hero.Hooked as Enemy;
                        shielded = roped is { Shielded: true };
                        return false;
                    });
                    Assert.AreEqual(expected, run.Stats.Strikes, $"{floor} {seed}");
                    strikes += expected;
                }
            }
            Assert.Greater(Mathf.Min(strikes, strips, bites), 0, $"{strikes} strikes, {strips} shields, {bites} bites");
        }

        [Test]
        public void ADeepPotOwesTheHalfCoinsToTheNextPot()
        {
            var pot = new CoinPot(0.08f);
            int paid = 0;
            for (int i = 0; i < 25; i++)
            {
                pot.Add(1);
                paid += pot.Pay(1);
            }
            Assert.AreEqual((27, 27), (paid, pot.Banked), "25 pots of one coin pay 8% more together");
            pot.Add(100);
            Assert.AreEqual(100, pot.Lose());
            Assert.AreEqual(0, pot.Pay(2));
            pot.Add(100);
            Assert.AreEqual(216, pot.Pay(2));
        }

        [Test]
        public void AWarmStartLastsUntilTheFirstHookAndAddsToIt()
        {
            var run = new ClimbRun(4, Raised(With(UpgradeKind.WarmStart, 1)));
            var watcher = new RunWatcher();
            watcher.Begin(run);
            for (int i = 0; i < 120; i++)
            {
                run.Step(default);
                watcher.AfterStep(run);
            }
            Assert.AreEqual((3, Heat.Warm), (run.Hero.Chain, run.Heat));
            CollectionAssert.DoesNotContain(watcher.New.Select(h => h.What), RunEvent.HeatUp);
            run.Step(new ClimbInput { HookPressed = true });
            for (int i = 0; i < 60 && run.Hero.Chain == 3; i++) run.Step(default);
            Assert.AreEqual(4, run.Hero.Chain);
        }

        [Test]
        public void ACoinMagnetMakesCoinsFlyToHim()
        {
            Assert.AreEqual(0, Caught(_tuning));
            Assert.AreEqual(1, Caught(Raised(With(UpgradeKind.CoinMagnet, 4))));

            static int Caught(ClimbTuning tuning)
            {
                var run = new ClimbRun(4, tuning);
                var coins = (List<LooseCoin>)typeof(ClimbRun).GetField("_coins", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
                coins.Add(new LooseCoin { Position = run.Hero.Position + new Vector2(2.5f, 0.2f) });
                run.Step(default);
                Assert.AreEqual(0, run.Pot.Banked, "it is seen to fly");
                for (int i = 0; i < 10; i++) run.Step(default);
                return run.Pot.Banked;
            }
        }
    }
}
