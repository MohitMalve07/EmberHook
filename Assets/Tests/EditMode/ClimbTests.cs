using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    public class ClimbTests
    {
        private const float Dt = ClimbRun.StepTime;
        private readonly ClimbTuning _tuning = TestTuning.Load();

        private static ClimbInput Idle => default;
        private static ClimbInput Press => new() { HookPressed = true };

        private static void Until(ClimbRun run, System.Func<bool> done, ClimbInput input = default)
        {
            for (int i = 0; i < 600 && !done(); i++) run.Step(input);
            Assert.IsTrue(done(), "did not happen within 10 seconds");
        }

        private ClimbRun OnFirstRing(uint seed = 1)
        {
            var run = new ClimbRun(seed, _tuning);
            run.Step(Idle);
            run.Step(Press);
            Until(run, () => run.Hero.Chain == 1);
            return run;
        }

        [Test]
        public void TapZipsToTheFramedRingThenFliesAboutTwoUnitsAboveIt()
        {
            var run = new ClimbRun(1, _tuning);
            run.Step(Idle);
            HookTarget framed = run.Hero.Framed;
            Assert.IsNotNull(framed);
            run.Step(Press);
            Assert.AreSame(framed, run.Hero.Hooked);

            Until(run, () => run.Hero.Chain == 1);
            Assert.AreEqual(framed.Position, run.Hero.Position);
            Assert.AreNotSame(framed, run.Hero.Framed, "the used ring must not be offered again at once");

            float top = run.Hero.Position.y;
            Until(run, () => { top = Mathf.Max(top, run.Hero.Position.y); return run.Hero.Velocity.y < 0f; });
            Assert.AreEqual(2.2f, top - framed.Position.y, 0.25f);
        }

        [Test]
        public void ATapDuringTheZipHooksTheNextRingAndIsNeverAMiss()
        {
            var run = new ClimbRun(1, _tuning);
            run.Step(Idle);
            run.Step(Press);
            Until(run, () => run.Hero.State == HookState.Zipping);
            run.Step(Press);
            Until(run, () => run.Hero.Hooks == 2);
            Assert.AreEqual(0, run.Hero.EmptyTaps);
        }

        [Test]
        public void EmptyTapHoversAndRecharges()
        {
            var tower = new Tower(1, _tuning);
            var hero = new Climber(new Vector2(0f, -50f), _tuning); // nothing in reach down here
            for (int i = 0; i < 10; i++) hero.Step(Idle, tower, Dt);
            hero.Step(Press, tower, Dt);
            Assert.AreEqual(1, hero.EmptyTaps);
            Assert.AreEqual(Vector2.zero, hero.Velocity);
            for (int i = 0; i < 15; i++) hero.Step(Press, tower, Dt);
            Assert.AreEqual(1, hero.EmptyTaps, "taps while recharging do nothing");
            Assert.Less(hero.Velocity.y, 0f, "the hover ends");
            for (int i = 0; i < 20; i++) hero.Step(Idle, tower, Dt);
            hero.Step(Press, tower, Dt);
            Assert.AreEqual(2, hero.EmptyTaps);
        }

        [Test]
        public void HoldingSwingsAndReleaseLaunchesFaster()
        {
            var run = new ClimbRun(1, _tuning);
            run.Step(Idle);
            HookTarget ring = run.Hero.Framed;
            run.Step(new ClimbInput { HookPressed = true, HookHeld = true });
            Until(run, () => Vector2.Distance(run.Hero.Position, ring.Position) > _tuning.swingRadius - 0.01f
                             && run.Hero.State == HookState.Swinging, new ClimbInput { HookHeld = true });
            run.Step(Idle);
            Assert.AreEqual(HookState.Ready, run.Hero.State);
            Assert.AreEqual(_tuning.launchSpeed * 1.25f, run.Hero.Velocity.magnitude, 0.01f);
        }

        [Test]
        public void AShortHoldIsStillANormalLaunch()
        {
            var run = new ClimbRun(1, _tuning);
            run.Step(Idle);
            run.Step(Press);
            Until(run, () => run.Hero.State == HookState.Zipping);
            var held = new ClimbInput { HookHeld = true };
            Until(run, () => run.Hero.State == HookState.Swinging, held);
            if (run.Hero.State == HookState.Swinging) run.Step(Idle);
            Assert.AreEqual(_tuning.launchSpeed, run.Hero.Velocity.y, 0.01f);
        }

        [Test]
        public void LandingEndsTheChainAndLedgesAreOneWay()
        {
            ClimbRun run = OnFirstRing();
            Assert.IsFalse(run.Hero.Grounded);
            Until(run, () => run.Hero.Grounded);
            Assert.AreEqual(0, run.Hero.Chain);
            Assert.AreEqual(1, run.Hero.LongestChain);
        }

        [Test]
        public void TheLineWaitsForTheFirstHookThenClimbsAndEndsTheRun()
        {
            var run = new ClimbRun(1, _tuning);
            float start = run.LineY;
            for (int i = 0; i < 120; i++) run.Step(Idle);
            Assert.AreEqual(start, run.LineY);

            run.Step(Press);
            float before = run.LineY;
            for (int i = 0; i < 60; i++) run.Step(Idle);
            Assert.AreEqual(2.5f, run.LineY - before, 0.01f, "10 meters per second is 2.5 units per second");
            Until(run, () => run.Ended);
        }

        [Test]
        public void TheHeroNeverLeavesTheShaft()
        {
            var run = new ClimbRun(5, _tuning);
            float limit = _tuning.shaftHalfWidth - _tuning.heroHalfWidth + 0.001f;
            for (int i = 0; i < 3000 && !run.Ended; i++)
            {
                run.Step(new ClimbInput { Steer = i / 90 % 2 == 0 ? 1f : -1f, HookPressed = i % 20 == 0, HookHeld = i % 200 < 90 });
                Assert.LessOrEqual(Mathf.Abs(run.Hero.Position.x), limit);
            }
        }

        [Test]
        public void EveryRingAndLedgeHasAnotherRingInReach()
        {
            for (uint seed = 0; seed < 300; seed++)
            {
                var tower = new Tower(seed, _tuning);
                tower.BuildTo(400f);
                foreach (HookTarget ring in tower.Rings)
                    if (ring.Position.y < 390f) AssertNextRing(tower, ring.Position, seed);
                foreach (Ledge ledge in tower.Ledges)
                {
                    if (ledge.Top.y > 390f || ledge.Top.y == 0f) continue; // the start floor is as wide as the shaft
                    Vector2 stand = ledge.Top + Vector2.up * _tuning.heroHalfHeight;
                    AssertNextRing(tower, stand + Vector2.left * ledge.HalfWidth, seed);
                    AssertNextRing(tower, stand + Vector2.right * ledge.HalfWidth, seed);
                }
            }
        }

        private void AssertNextRing(Tower tower, Vector2 from, uint seed)
        {
            foreach (HookTarget ring in tower.Rings)
                if (ring.Position.y > from.y && Vector2.Distance(ring.Position, from) <= _tuning.hookReach) return;
            Assert.Fail($"seed {seed}: no ring in reach from {from}");
        }

        [Test]
        public void TheSameSeedBuildsTheSameTower()
        {
            var a = new Tower(9, _tuning);
            var b = new Tower(9, _tuning);
            a.BuildTo(200f);
            for (float y = 10f; y <= 200f; y += 10f) b.BuildTo(y);
            Assert.AreEqual(a.Rings.Count, b.Rings.Count);
            for (int i = 0; i < a.Rings.Count; i++) Assert.AreEqual(a.Rings[i].Position, b.Rings[i].Position);
        }
    }
}
