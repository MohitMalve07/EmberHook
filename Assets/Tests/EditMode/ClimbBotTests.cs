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

        private const float ReadTime = 0.15f;

        /// <summary>Steers toward the highest ring in reach and taps a set time after each launch, once the frame is steady.</summary>
        private ClimbRun Play(uint seed, float rhythm, bool steers, float tapGap = 0f)
        {
            var run = new ClimbRun(seed, _tuning);
            HookTarget seen = null;
            float seenFor = 0f, air = 0f, sinceTap = 0f;
            while (!run.Ended && run.Seconds < Limit)
            {
                Climber hero = run.Hero;
                seenFor = hero.Framed == seen ? seenFor + ClimbRun.StepTime : 0f;
                seen = hero.Framed;
                air = hero.State == HookState.Ready ? air + ClimbRun.StepTime : 0f;

                float steer = 0f;
                if (steers)
                {
                    HookTarget goal = run.Tower.Rings.LastOrDefault(r => r.Position.y > hero.Position.y
                        && Vector2.Distance(r.Position, hero.Position) <= _tuning.hookReach);
                    if (goal != null) steer = Mathf.Clamp((goal.Position.x - hero.Position.x) / 2f, -1f, 1f);
                }
                sinceTap += ClimbRun.StepTime;
                bool press = seen != null && air >= rhythm && seenFor >= Mathf.Min(rhythm, ReadTime) && sinceTap >= tapGap;
                if (press) sinceTap = 0f;
                run.Step(new ClimbInput { Steer = steer, Aim = steer, HookPressed = press });
            }
            return run;
        }

        private static float Speed(List<ClimbRun> runs) => runs.Sum(r => (float)r.Height) / runs.Sum(r => r.Seconds);

        private List<ClimbRun> PlayMany(string name, float rhythm, bool steers, float tapGap = 0f)
        {
            List<ClimbRun> runs = Enumerable.Range(1, Runs).Select(seed => Play((uint)seed, rhythm, steers, tapGap)).ToList();
            float Median(System.Func<ClimbRun, float> value) => runs.Select(value).OrderBy(v => v).ElementAt(Runs / 2);
            TestContext.WriteLine($"{name}: speed {Speed(runs):F1} m/s, " +
                $"median {Median(r => r.Height):F0} m in {Median(r => r.Seconds):F0} s, longest chain {Median(r => r.Hero.LongestChain):F0}, " +
                $"still climbing at {Limit:F0} s {runs.Count(r => !r.Ended)}/{Runs}");
            return runs;
        }

        [Test]
        public void ASteadyPlayerCanKeepClimbing()
        {
            List<ClimbRun> runs = PlayMany("steady, taps 0.6 s after launch", 0.6f, true);
            Assert.Greater(runs.Count(r => !r.Ended), Runs * 9 / 10, "the tower must not have dead ends");
        }

        [Test]
        public void ARegularPlayerClimbsAboutSeventeenMetersPerSecond()
        {
            // Tapping near the end of the 0.9 s in the air is the design document's regular player.
            Assert.AreEqual(17f, Speed(PlayMany("regular, taps 0.7 s after launch", 0.7f, true)), 3f);
        }

        [Test]
        public void SpeedsForOtherPlayers()
        {
            PlayMany("quick, 0.3 s", 0.3f, true);
            PlayMany("new, 0.8 s", 0.8f, true);
            PlayMany("masher, 5 taps a second, no steering", 0f, false, 0.2f);
            PlayMany("perfect masher, no steering", 0f, false);
        }
    }
}
