using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    /// <summary>The five ad rewards: their limits, what they give, and going on after the last flame.</summary>
    [Explicit("The ads are switched off for now")]
    public class RewardTests
    {
        private const float Dt = ClimbRun.StepTime;
        private const int Day = 20000;
        private readonly ClimbTuning _tuning = TestTuning.Load();

        // ---- Limits

        [TestCase(AdPlace.DoubleCoins, 5)] [TestCase(AdPlace.HeadStart, 3)] [TestCase(AdPlace.LanternLoan, 2)] [TestCase(AdPlace.NightCrate, 1)]
        public void EachRewardStopsAtItsLimitAndIsBackTheNextDay(AdPlace place, int most)
        {
            var save = new PlayerSave();
            for (int i = 0; i < most; i++) save = save.With(place, 1, _tuning, Day);
            Assert.AreEqual(0, save.AdsLeft(place, _tuning, Day));
            Assert.IsNull(save.With(place, 1, _tuning, Day));
            Assert.AreEqual(most, save.AdsLeft(place, _tuning, Day + 1));
            Assert.AreEqual(most - 1, save.With(place, 1, _tuning, Day + 1).AdsLeft(place, _tuning, Day + 1));
        }

        [Test]
        public void OneRewardDoesNotUseUpAnother()
        {
            PlayerSave save = new PlayerSave().With(AdPlace.NightCrate, 150, _tuning, Day).With(AdPlace.DoubleCoins, 70, _tuning, Day);
            Assert.AreEqual((220, 0, 4, 3), (save.coins, save.AdsLeft(AdPlace.NightCrate, _tuning, Day), save.AdsLeft(AdPlace.DoubleCoins, _tuning, Day), save.AdsLeft(AdPlace.HeadStart, _tuning, Day)));
            Assert.Greater(save.AdsLeft(AdPlace.SecondWind, _tuning, Day), 0, "it has no daily limit");
        }

        [Test]
        public void ThePassChangesNoLimit()
        {
            PlayerSave save = new PlayerSave { pass = true }.With(AdPlace.NightCrate, 150, _tuning, Day);
            Assert.IsNull(save.With(AdPlace.NightCrate, 150, _tuning, Day));
        }

        [Test]
        public void AnOlderSaveHasEveryRewardAndNothingLent()
        {
            var save = JsonUtility.FromJson<PlayerSave>("{\"version\":1,\"coins\":12,\"runs\":9}");
            Assert.AreEqual((1, LanternKind.Tallow, 0, false), (save.AdsLeft(AdPlace.NightCrate, _tuning, Day), save.NextLantern, save.firstWicks.Count, save.pass));
        }

        // ---- The next run

        [Test]
        public void ALentLanternLastsOneRunOnEveryFloorAndNoRoomLendsIt()
        {
            PlayerSave save = new PlayerSave { coins = 1000, bestHeight = 900 }.With(AdPlace.LanternLoan, (int)LanternKind.Prism, _tuning, Day);
            save = save.With(LanternKind.Fan, _tuning);
            Assert.AreEqual((LanternKind.Prism, LanternKind.Fan), (save.NextLantern, save.Carried), "buying another one keeps the loan");
            save = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(save));
            Assert.AreEqual(LanternKind.Prism, save.NextLantern, "also after a restart");
            CollectionAssert.DoesNotContain(save.NotOwned(), LanternKind.Prism);

            ClimbTuning low = Object.Instantiate(_tuning);
            low.floorMeters = 60f;
            var run = new ClimbRun(1, low, carried: save.NextLantern);
            new ClimbBot(low).Play(run, 60f, r => r.Height > 130);
            Object.DestroyImmediate(low);
            Assert.Greater(run.Height, 130, "two floors on");
            Assert.AreEqual(LanternKind.Prism, run.Lantern.Kind, "a new floor takes back only what a room lent");
            Assert.AreEqual(LanternKind.Fan, save.After(run, _tuning).NextLantern);
        }

        [Test]
        public void EveryLanternHeDoesNotOwnIsLentInTurn()
        {
            var save = new PlayerSave { bought = { LanternKind.Fan } };
            var lent = Enumerable.Range(Day, 3).Select(day => Rewards.Loan(save, day)).ToArray();
            CollectionAssert.AreEquivalent(new[] { LanternKind.Firework, LanternKind.Prism, LanternKind.Bullseye }, lent);
            Assert.AreEqual(LanternKind.Tallow, Rewards.Loan(save.With(AdPlace.LanternLoan, (int)LanternKind.Prism, _tuning, Day), Day), "one at a time");
            save.bought = new List<LanternKind> { LanternKind.Fan, LanternKind.Firework, LanternKind.Prism, LanternKind.Bullseye };
            Assert.AreEqual(LanternKind.Tallow, Rewards.Loan(save, Day), "he has them all");
        }

        [Test]
        public void TheFirstWicksStayTheSameUntilOneIsTakenAndDifferOverTheDays()
        {
            var save = new PlayerSave { runs = 5 };
            CollectionAssert.AreEqual(Rewards.FirstWicks(save, Day), Rewards.FirstWicks(new PlayerSave { runs = 8, coins = 90 }, Day));
            var seen = new HashSet<Wick>();
            for (int day = 0; day < 60; day++) seen.UnionWith(Rewards.FirstWicks(save, Day + day));
            Assert.AreEqual(15, seen.Count, "each wick comes at some time");

            save = save.With(AdPlace.HeadStart, (int)Wick.LongRope, _tuning, Day);
            CollectionAssert.AreEqual(new[] { Wick.LongRope }, save.firstWicks);
            CollectionAssert.IsEmpty(save.After(new ClimbRun(1, _tuning), _tuning).firstWicks, "for one run");
        }

        // ---- Second Wind

        /// <summary>Bots lose their last flame in every way there is: in the Blaze, to enemies, on the rope and in a boss fight.</summary>
        [Test]
        public void HeGoesOnWithOneFlameWhereverHeLostTheLast()
        {
            ClimbTuning tuning = Object.Instantiate(_tuning);
            tuning.bossMeters = 500f;
            var ends = new HashSet<string>();
            int roped = 0;
            for (uint seed = 1; seed <= 60; seed++)
            {
                ClimbRun run = new ClimbBot(tuning) { Rhythm = 0.3f + seed % 4 * 0.1f, LikesEnemies = seed % 3 == 0 }.Play(seed, 240f);
                if (!run.Ended) continue;
                ends.Add(run.EndCause == "Blaze" ? "Blaze" : run.Fight != null ? "boss" : "enemy");
                if (run.Hero.Hooked != null) roped++;
                float blaze = run.Blaze.Y;
                int meals = run.Blaze.Meals, height = run.Height;

                run.Revive();
                Assert.AreEqual((false, 1, true, ""), (run.Ended, run.Flames, run.Safe, run.EndCause));
                Assert.AreEqual(blaze - 10f, run.Blaze.Y, 0.001f);
                Assert.AreEqual((meals, height), (run.Blaze.Meals, run.Height), "it is no meal, and the climb is kept");
                Assert.IsNull(run.Hero.Hooked);
                // A fixed number of steps: a hit in the step that ends the safe time makes him safe again, and a run that ended stays so.
                for (int i = 1; i < Mathf.FloorToInt(tuning.safeTime / Dt); i++) run.Step(default);
                Assert.IsFalse(run.Ended, $"seed {seed}: he did nothing in the safe time and is still there");
            }
            Object.DestroyImmediate(tuning);
            CollectionAssert.AreEquivalent(new[] { "Blaze", "enemy", "boss" }, ends, "the bots tried them all");
            Assert.Greater(roped, 0);
        }

        [Test]
        public void TheBlazeStaysBackBeyondItsMaximumGap()
        {
            var blaze = new Blaze(100f, _tuning);
            blaze.Step(120f, 0, Dt);
            blaze.DropBack(10f);
            blaze.Step(120f, 0, Dt);
            Assert.AreEqual(96f, blaze.Y, 0.1f);
        }
    }
}
