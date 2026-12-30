using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    /// <summary>The five ad rewards: their limits, what they give, and going on after the last flame.</summary>
    public class RewardTests
    {
        private const float Dt = ClimbRun.StepTime;
        private const int Day = 20000;
        private readonly ClimbTuning _tuning = TestTuning.Load();

        private ClimbRun _run;

        /// <summary>A finished run that brought coins home.</summary>
        [OneTimeSetUp]
        public void PlayOne() => _run = Enumerable.Range(1, 40).Select(seed => new ClimbBot(_tuning) { Rhythm = 0.4f }.Play((uint)seed, 240f)).First(r => r.Ended && r.Pot.Banked > 0);

        private PlayerSave Take(PlayerSave save, AdPlace place, int day = Day, int lane = 0) =>
            Reward.Offer(place, save, _run, _tuning, day, lane) is { } reward ? save.With(reward, _tuning) : null;

        /// <summary>What a run would do: use up what was lent.</summary>
        private static PlayerSave Used(PlayerSave save)
        {
            save.loan = LanternKind.Tallow;
            save.firstWicks = new List<Wick>();
            return save;
        }

        // ---- Limits

        [TestCase(AdPlace.DoubleCoins, 5)] [TestCase(AdPlace.HeadStart, 3)] [TestCase(AdPlace.LanternLoan, 2)] [TestCase(AdPlace.NightCrate, 1)]
        public void EachRewardStopsAtItsLimitAndIsBackTheNextDay(AdPlace place, int most)
        {
            var save = new PlayerSave { runs = 5 };
            Reward early = Reward.Offer(place, save, _run, _tuning, Day).Value;
            for (int i = 0; i < most; i++) save = Used(Take(save, place));
            Assert.AreEqual(0, save.AdsLeft(place, _tuning, Day));
            Assert.IsNull(Take(save, place));
            Assert.IsNull(save.With(early, _tuning), "nor with an offer from before");
            Assert.AreEqual(0, save.AdsLeft(place, _tuning, Day - 1), "a clock turned back deals no new ones");
            Assert.AreEqual(most, save.AdsLeft(place, _tuning, Day + 1));
            Assert.AreEqual(most - 1, Take(save, place, Day + 1).AdsLeft(place, _tuning, Day + 1));
        }

        [Test]
        public void OneRewardDoesNotUseUpAnother()
        {
            PlayerSave save = Take(Take(new PlayerSave(), AdPlace.NightCrate), AdPlace.DoubleCoins);
            Assert.AreEqual((150 + _run.Pot.Banked, 0, 4, 3), (save.coins, save.AdsLeft(AdPlace.NightCrate, _tuning, Day), save.AdsLeft(AdPlace.DoubleCoins, _tuning, Day), save.AdsLeft(AdPlace.HeadStart, _tuning, Day)));
            Assert.Greater(save.AdsLeft(AdPlace.SecondWind, _tuning, Day), 0, "it has no daily limit");
        }

        [Test]
        public void ThePassChangesNoLimit()
        {
            PlayerSave save = Take(new PlayerSave { pass = true }, AdPlace.NightCrate);
            Assert.IsNull(Take(save, AdPlace.NightCrate));
        }

        // ---- What may be offered

        [Test]
        public void NothingIsOfferedThatHeCouldNotUse()
        {
            var save = new PlayerSave { runs = 5 };
            Reward? Offer(AdPlace place, ClimbRun run) => Reward.Offer(place, save, run, _tuning, Day);
            var fresh = new ClimbRun(1, _tuning);
            foreach (ClimbRun run in new[] { null, fresh })
            {
                Assert.IsNull(Offer(AdPlace.SecondWind, run), "no run has ended");
                Assert.IsNull(Offer(AdPlace.DoubleCoins, run), "no coins");
            }
            ClimbRun over = new ClimbBot(_tuning).Play(3, 240f);
            Assert.IsNotNull(Offer(AdPlace.SecondWind, over));
            over.Revive();
            Assert.IsNull(Offer(AdPlace.SecondWind, over), "he flies again");
            for (int i = 0; i < 60 * 240 && !over.Ended; i++) over.Step(default);
            Assert.IsTrue(over.Ended);
            Assert.IsNull(Offer(AdPlace.SecondWind, over), "once per run");

            save.runs = _tuning.openingRuns - 1;
            Assert.IsNull(Offer(AdPlace.HeadStart, null), "the first runs teach");
        }

        [Test]
        public void ARewardPaysExactlyWhatTheRulesSay()
        {
            var save = new PlayerSave { runs = 5, coins = 10 };
            Assert.AreEqual(10 + _tuning.crateCoins, Take(save, AdPlace.NightCrate).coins);
            Assert.AreEqual(10 + _run.Pot.Banked, Take(save, AdPlace.DoubleCoins).coins);
            for (int lane = 0; lane < WickRow.Lanes; lane++)
                CollectionAssert.AreEqual(new[] { Rewards.FirstWicks(save, Day)[lane] }, Take(save, AdPlace.HeadStart, Day, lane).firstWicks);
            Assert.AreEqual(Rewards.Loan(save, Day), Take(save, AdPlace.LanternLoan).loan);
            Assert.AreEqual(10, save.coins, "the save from before stays as it was");
        }

        [Test]
        public void AnAdThatEndsAfterMidnightStillPaysAndCountsOnce()
        {
            var save = new PlayerSave { runs = 5 };
            Reward late = Reward.Offer(AdPlace.NightCrate, save, null, _tuning, Day).Value;
            PlayerSave paid = save.With(late, _tuning);
            Assert.AreEqual((150, 1), (paid.coins, paid.AdsLeft(AdPlace.NightCrate, _tuning, Day + 1)));

            PlayerSave next = Take(save, AdPlace.NightCrate, Day + 1); // the new day's was used while the old offer was open
            Assert.IsNull(next.With(late, _tuning));
        }

        /// <summary>Ads may save time. They never unlock.</summary>
        [Test]
        public void AdsAddNothingToWhatUnlocks()
        {
            PlayerSave save = new PlayerSave { version = SaveFile.Version, runs = 9, bestHeight = 900, banked = 500, climbed = 4000, sparked = { 12 } }.CaughtUp(_tuning);
            PlayerSave rich = save;
            for (int day = Day; day < Day + 400; day++)
                foreach (AdPlace place in System.Enum.GetValues(typeof(AdPlace)))
                    while (place != AdPlace.SecondWind && Take(rich, place, day) is { } more) rich = Used(more);
            Assert.Greater(rich.coins, 100000);
            rich = rich.CaughtUp(_tuning);
            string Unlocked(PlayerSave s) => JsonUtility.ToJson(new PlayerSave { banked = s.banked, climbed = s.climbed, bosses = s.bosses, goodRuns = s.goodRuns, bestHeight = s.bestHeight, runs = s.runs,
                avatars = s.avatars, windows = s.windows, feats = s.feats, tasksDone = s.tasksDone, earned = s.earned, sparked = s.sparked, mastery = s.mastery });
            Assert.AreEqual(Unlocked(save), Unlocked(rich));
            Assert.IsFalse(rich.CanMaster(LanternKind.Tallow, _tuning), "coins alone master nothing");
            Assert.IsFalse(rich.CanBuy(LanternKind.Bullseye, _tuning));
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
            PlayerSave save = new PlayerSave { coins = 1000, bestHeight = 900 };
            int day = Enumerable.Range(Day, 4).First(d => Rewards.Loan(save, d) == LanternKind.Prism);
            save = Take(save, AdPlace.LanternLoan, day);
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
            Assert.AreEqual(LanternKind.Tallow, Rewards.Loan(Take(save, AdPlace.LanternLoan), Day), "one at a time");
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

            save = Take(save, AdPlace.HeadStart);
            Assert.AreEqual(1, save.firstWicks.Count);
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
                ClimbRun run;
                if (seed % 6 > 0) run = new ClimbBot(tuning) { Rhythm = 0.3f + seed % 4 * 0.1f, LikesEnemies = seed % 3 == 0 }.Play(seed, 240f);
                else
                {
                    // One hook to start, and then he lets the Blaze have him.
                    run = new ClimbRun(seed, tuning);
                    for (int i = 0; i < 60 * 240 && !run.Ended; i++) run.Step(new ClimbInput { HookPressed = !run.Started });
                }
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
