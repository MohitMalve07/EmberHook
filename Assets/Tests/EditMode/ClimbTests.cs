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

        private ClimbRun OnFirstRing(uint seed = 1, ClimbInput after = default)
        {
            var run = new ClimbRun(seed, _tuning);
            run.Step(Idle);
            run.Step(Press);
            Until(run, () => run.Hero.Chain == 1, after);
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
        public void AnEarlyTapLetsGoOfTheRope()
        {
            var run = new ClimbRun(1, _tuning);
            run.Step(Idle);
            run.Step(Press);
            run.Step(Press); // the second half of a double tap
            Assert.AreEqual(HookState.Flying, run.Hero.State);
            Until(run, () => run.Hero.State == HookState.Zipping);
            run.Step(Idle);
            run.Step(Press);
            Assert.IsTrue(run.Hero.LetGo);
            Assert.IsNull(run.Hero.Hooked);
            Assert.IsTrue(run.Hero.Recharging, "the hand comes back empty, like after a miss");
            Assert.AreEqual(0, run.Hero.Chain);
            Assert.Less(run.Hero.Velocity.magnitude, _tuning.launchSpeed, "a short pull is a slow flight");
        }

        [Test]
        public void ATapOnArrivalIsACleanCatchEarlyOrLate()
        {
            foreach (bool late in new[] { false, true })
            {
                var run = new ClimbRun(1, _tuning);
                run.Step(Idle);
                HookTarget ring = run.Hero.Framed;
                run.Step(Press);
                Until(run, () => late ? run.Hero.Chain == 1
                    : run.Hero.State == HookState.Zipping && Vector2.Distance(run.Hero.Position, ring.Position) < _tuning.catchEarly * _tuning.zipSpeed);
                run.Step(Press);
                Until(run, () => run.Hero.CleanCatches == 1);
                Assert.AreEqual(2, run.Hero.Chain, "worth two steps of the chain");
                Assert.AreEqual(1, run.Hero.Hooks, "the tap is used up");
                Assert.AreEqual(1, run.Hero.Momentum);
                Assert.AreEqual(_tuning.launchSpeed * (1f + _tuning.momentumStep), run.Hero.Velocity.y, 0.5f);
                run.Step(Press);
                Assert.AreEqual(1, run.Hero.CleanCatches, "only once for each hook");
            }
        }

        [Test]
        public void APlainCatchLosesTheMomentum()
        {
            var run = new ClimbRun(1, _tuning);
            new ClimbBot(_tuning) { CatchError = 0f }.Play(run, 30f, r => r.Hero.Momentum == _tuning.momentumMost);
            Assert.AreEqual(_tuning.momentumMost, run.Hero.Momentum);
            Assert.Less(_tuning.zipSpeed * (1f + _tuning.momentumStep * _tuning.momentumMost), _tuning.sparkSpeed, "sparks must beat the rope");
            new ClimbBot(_tuning).Play(run, 60f, r => r.Hero.Momentum == 0);
            Assert.AreEqual(0, run.Hero.Momentum);
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void TheLaunchGoesWhereHeSteers(float side)
        {
            ClimbRun run = OnFirstRing(1, new ClimbInput { Steer = side });
            Assert.AreEqual(side * _tuning.launchSideSpeed, run.Hero.Velocity.x, 0.01f);
            run.Step(new ClimbInput { Steer = side, HookPressed = true });
            Assert.AreEqual(1, run.Hero.CleanCatches);
            Assert.Greater(run.Hero.Velocity.x * side, _tuning.launchSideSpeed);
        }

        [Test]
        public void WithNoSteeringHeFliesOnTheWayTheRopePulled()
        {
            var tower = new Tower(1, _tuning);
            HookTarget ring = tower.Rings[0];
            foreach (float side in new[] { -1f, 1f })
            {
                var hero = new Climber(ring.Position + new Vector2(side, -2.5f), _tuning); // under it, but not straight
                hero.Step(Idle, tower, Dt);
                Assert.AreSame(ring, hero.Framed);
                hero.Step(Press, tower, Dt);
                for (int i = 0; i < 60 && hero.Chain == 0; i++) hero.Step(Idle, tower, Dt);
                Assert.Less(hero.Velocity.x * side, -0.5f);
            }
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
            for (int i = 0; i < 12; i++) hero.Step(Idle, tower, Dt);
            hero.Step(Press, tower, Dt);
            Assert.AreEqual(1, hero.EmptyTaps, "a tap while recharging is not a new miss");
            Assert.Less(hero.Velocity.y, 0f, "the hover ends");
            for (int i = 0; i < 25; i++) hero.Step(Idle, tower, Dt);
            Assert.IsTrue(hero.Recharging, "but in the air it starts the wait over");
            for (int i = 0; i < 15; i++) hero.Step(Idle, tower, Dt);
            hero.Step(Press, tower, Dt);
            Assert.AreEqual(2, hero.EmptyTaps);
        }

        [Test]
        public void TappingOnALedgeNeverKeepsTheHandEmpty()
        {
            var run = new ClimbRun(1, _tuning);
            for (int i = 0; i < 60; i++) run.Step(new ClimbInput { Steer = 1f });
            Assert.IsNull(run.Hero.Framed, "at the wall, the first ring is too far to the side");
            run.Step(Press);
            Assert.IsTrue(run.Hero.Recharging);
            int steps = Mathf.CeilToInt(_tuning.missRecharge / Dt) + 1;
            for (int i = 0; i < steps && run.Hero.EmptyTaps == 1; i++) run.Step(Press);
            Assert.AreEqual(2, run.Hero.EmptyTaps, "the wait ended while he kept tapping");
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
        public void SteeringTurnsTheSwingAtAnyTime()
        {
            var run = new ClimbRun(1, _tuning);
            run.Step(Idle);
            HookTarget ring = run.Hero.Framed;
            run.Step(new ClimbInput { HookPressed = true, HookHeld = true });
            var right = new ClimbInput { Steer = 1f, HookHeld = true };
            Until(run, () => run.Hero.Position.x > ring.Position.x + 0.5f, right);
            Until(run, () => run.Hero.Position.x < ring.Position.x - 0.5f && run.Hero.Position.y < ring.Position.y, new ClimbInput { Steer = -1f, HookHeld = true });
            Assert.AreEqual(HookState.Swinging, run.Hero.State);
            run.Step(new ClimbInput { Steer = -1f });
            Assert.Less(run.Hero.Velocity.x, 0f, "he flies off the way he turned");
            Assert.Greater(run.Hero.Velocity.y, 0f);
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
        public void TheBlazeWaitsForTheFirstHookThenClimbs()
        {
            var run = new ClimbRun(1, _tuning);
            float start = run.Blaze.Y;
            for (int i = 0; i < 120; i++) run.Step(Idle);
            Assert.AreEqual(start, run.Blaze.Y);

            run.Step(Press);
            float before = run.Blaze.Y;
            for (int i = 0; i < 60; i++) run.Step(Idle);
            Assert.AreEqual(2.5f, run.Blaze.Y - before, 0.01f, "10 meters per second is 2.5 units per second");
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
        public void TheSameSeedBuildsTheSameTower()
        {
            var a = new Tower(9, _tuning);
            var b = new Tower(9, _tuning);
            a.BuildTo(200f);
            for (float y = 10f; y <= 200f; y += 10f) b.BuildTo(y);
            Assert.AreEqual(a.Rings.Count, b.Rings.Count);
            for (int i = 0; i < a.Rings.Count; i++) Assert.AreEqual(a.Rings[i].Position, b.Rings[i].Position);
            Assert.AreEqual(a.Enemies.Count, b.Enemies.Count);
        }

        [Test]
        public void AFallCanBeSavedByARingAtHisSide()
        {
            var tower = new Tower(1, _tuning);
            var hero = new Climber(new Vector2(0f, -50f), _tuning); // far below the built tower
            tower.AddRing(new Vector2(0f, -54f)); // below him never counts
            tower.AddRing(new Vector2(3f, -48f));
            HookTarget side = tower.Targets[^1];

            hero.Throw(0.5f);
            while (hero.Velocity.y >= 0f)
            {
                Assert.IsNull(hero.Framed, "on the way up he must be roughly under it");
                hero.Step(Idle, tower, Dt);
            }
            for (int i = 0; i < 12; i++) hero.Step(Idle, tower, Dt);
            Assert.AreSame(side, hero.Framed);
            float low = hero.Position.y;
            hero.Step(Press, tower, Dt);
            Assert.AreSame(side, hero.Hooked);
            for (int i = 0; i < 60; i++) hero.Step(Idle, tower, Dt);
            Assert.AreEqual(1, hero.Chain);
            Assert.Greater(hero.Position.y, low, "he climbs again");
        }

        [Test]
        public void InAFallTheRingOverheadStillComesFirst()
        {
            var tower = new Tower(1, _tuning);
            var hero = new Climber(new Vector2(0f, -50f), _tuning);
            tower.AddRing(new Vector2(0f, -46f));
            HookTarget overhead = tower.Targets[^1];
            tower.AddRing(new Vector2(2f, -49.5f));

            hero.Throw(0.1f);
            while (hero.Velocity.y > -2f * _tuning.rescueFallSpeed) hero.Step(Idle, tower, Dt);
            Assert.AreSame(overhead, hero.Framed);
        }
    }
}
