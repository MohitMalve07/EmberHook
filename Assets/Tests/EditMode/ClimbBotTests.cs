using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    /// <summary>Simple players that show whether the tower can be climbed. They cannot show whether it is fun.</summary>
    public class ClimbBotTests
    {
        private const int Runs = 200;
        private const float Limit = 90f;
        private readonly ClimbTuning _tuning = TestTuning.Load();

        private ClimbRun Play(uint seed, float rhythm, bool steers, float tapGap = 0f, float limit = Limit) =>
            new ClimbBot(_tuning) { Rhythm = rhythm, Steers = steers, TapGap = tapGap }.Play(seed, limit);

        private static float Speed(List<ClimbRun> runs) => runs.Sum(r => (float)r.Height) / runs.Sum(r => r.Seconds);

        private List<ClimbRun> PlayMany(string name, float rhythm, bool steers, float tapGap = 0f, float limit = Limit)
        {
            List<ClimbRun> runs = Enumerable.Range(1, Runs).Select(seed => Play((uint)seed, rhythm, steers, tapGap, limit)).ToList();
            float Median(System.Func<ClimbRun, float> value) => runs.Select(value).OrderBy(v => v).ElementAt(Runs / 2);
            TestContext.WriteLine($"{name}: speed {Speed(runs):F1} m/s, " +
                $"median {Median(r => r.Height):F0} m in {Median(r => r.Seconds):F0} s, longest chain {Median(r => r.Hero.LongestChain):F0}, " +
                $"still climbing at {limit:F0} s {runs.Count(r => !r.Ended)}/{Runs}");
            return runs;
        }

        [Test]
        public void ASteadyPlayerNeverGetsStuck()
        {
            // Enemies may end a run, but a tower with dead ends would show up as Blaze burns.
            List<ClimbRun> runs = PlayMany("steady, taps 0.6 s after launch", 0.6f, true);
            Assert.Less(runs.Sum(r => r.Stats.HurtByBlaze), Runs / 10);
        }

        [TestCase(2f, false)]
        [TestCase(3f, false)]
        [TestCase(4f, true)]
        [TestCase(5f, false)]
        [TestCase(5f, true)]
        [TestCase(7f, true)]
        [TestCase(9f, false)]
        [TestCase(9f, true)]
        public void MashingRarelyReachesTheBoss(float taps, bool steers)
        {
            int reached = Enumerable.Range(1, Runs)
                .Count(seed => new ClimbBot(_tuning) { Rhythm = 0f, Blind = true, TapGap = 1f / taps, Steers = steers }.Play((uint)seed).Stats.BossesReached > 0);
            Assert.LessOrEqual(reached, Runs / 20);
        }

        [Test]
        public void CleanCatchesClimbFasterAndRarelySlip()
        {
            List<ClimbRun> plain = PlayMany("quick, plain", 0.3f, true);
            List<ClimbRun> clean = Enumerable.Range(1, Runs)
                .Select(seed => new ClimbBot(_tuning) { Rhythm = 0.3f, CatchError = 0.06f }.Play((uint)seed, Limit)).ToList();
            Assert.Greater(Speed(clean), Speed(plain) * 1.05f);
            Assert.Less(clean.Sum(r => r.Hero.LetGos), clean.Sum(r => r.Hero.Hooks) / 20);
        }

        [Test]
        public void BankingAtBraziersEarnsFarMoreThanOnlyClimbing()
        {
            int Coins(bool banks) => Enumerable.Range(1, Runs)
                .Sum(seed => new ClimbBot(_tuning) { Banks = banks }.Play((uint)seed, Limit).Pot.Banked);
            Assert.Greater(Coins(true), Coins(false) * 2);
        }

        [Test]
        public void ARegularPlayerClimbsAboutSeventeenMetersPerSecond()
        {
            // Tapping near the end of the 0.9 s in the air is the design document's regular player.
            Assert.AreEqual(17f, Speed(PlayMany("regular, taps 0.7 s after launch", 0.7f, true)), 3f);
        }
    }
}
