using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    /// <summary>A tap must not get lost. Where it still costs something, the wait has an end.</summary>
    public class HookReliabilityTests
    {
        private const float Dt = ClimbRun.StepTime;
        private static ClimbInput Idle => default;
        private static ClimbInput Press => new() { HookPressed = true };
        private readonly ClimbTuning _tuning = TestTuning.Load();

        private Tower _tower;
        private Climber _hero;

        // Far below the built tower, so a test hangs up its own rings.
        private void InTheAir(bool fight)
        {
            _tower = new Tower(1, _tuning);
            _hero = new Climber(new Vector2(0f, -50f), _tuning) { Fighting = fight };
            Wait(0.1f);
        }

        private void Wait(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Dt); i++) _hero.Step(Idle, _tower, Dt);
        }

        private void RingOverhead() => _tower.AddRing(_hero.Position + Vector2.up * 3f);

        [TestCase(true)]
        [TestCase(false)]
        public void AMissCostsTheSameWaitInAFight(bool fight)
        {
            InTheAir(fight);
            _hero.Step(Press, _tower, Dt);
            Wait(_tuning.missRecharge - 0.05f);
            Assert.AreEqual(1, _hero.EmptyTaps);
            Assert.IsTrue(_hero.Recharging);
            Wait(0.1f);
            Assert.IsFalse(_hero.Recharging);
        }

        [TestCase(true, 0.3f)]
        [TestCase(true, 0.1f)]
        [TestCase(false, 0.3f)]
        [TestCase(false, 0.45f)]
        public void TryingAgainNeverLocksTheHandForLong(bool fight, float gap)
        {
            float longest = (fight ? _tuning.fightLongestWait : _tuning.longestWait) + gap + 3f * Dt;
            InTheAir(fight);
            _hero.Step(Press, _tower, Dt);
            float since = Dt, next = gap;
            while (_hero.Hooks == 0 && since < 5f)
            {
                if (_hero.EmptyTaps == 1) RingOverhead(); // there is always something to hook from now on
                bool tap = since >= next;
                if (tap) next += gap;
                _hero.Step(tap ? Press : Idle, _tower, Dt);
                since += Dt;
            }
            Assert.LessOrEqual(since, longest);
        }

        [Test]
        public void MashingWhileClimbingKeepsTheHandEmpty()
        {
            InTheAir(false);
            for (int i = 0; i < 12; i++)
            {
                _hero.Step(Press, _tower, Dt);
                Wait(0.2f);
                RingOverhead();
            }
            Assert.AreEqual(0, _hero.Hooks);
            Wait(_tuning.missRecharge);
            Assert.IsFalse(_hero.Recharging, "it fills as soon as he stops");
        }

        [TestCase(true, 0.1f, true)]
        [TestCase(true, 0.15f, false)]
        [TestCase(false, 0.05f, true)]
        [TestCase(false, 0.09f, false)]
        public void ATapJustAfterTheFrameWentAwayStillHooks(bool fight, float late, bool hooks)
        {
            InTheAir(fight);
            _tower.AddRing(_hero.Position + Vector2.up * 0.6f);
            _hero.Throw(2f);
            _hero.Step(Idle, _tower, Dt);
            Assert.IsNotNull(_hero.Framed);
            while (_hero.Framed != null) _hero.Step(Idle, _tower, Dt); // he flies past it
            Assert.IsTrue(_hero.TapHooks);
            Wait(late - 2f * Dt); // one step has passed, and the tap takes one
            _hero.Step(Press, _tower, Dt);
            Assert.AreEqual(hooks, _hero.Hooked != null);
        }

        [Test]
        public void ATargetBehindAThornballAlsoForgetsTheOneBeforeIt()
        {
            InTheAir(true);
            RingOverhead();
            HookTarget old = _tower.Targets[^1];
            _hero.Step(Idle, _tower, Dt);
            Assert.AreSame(old, _hero.Framed);
            Hide(old);

            _tower.AddRing(_hero.Position + Vector2.up * 3.5f);
            HookTarget behind = _tower.Targets[^1];
            var thorn = new Enemy(EnemyKind.Thornball, _hero.Position + Vector2.up * 2f, 0, 0f, _tuning);
            ((List<Enemy>)typeof(Tower).GetField("_enemies", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_tower)).Add(thorn);
            Wait(0.05f);
            Assert.AreSame(behind, _hero.Framed);
            Assert.IsTrue(_hero.FrameBlocked);
            Hide(behind);
            Wait(0.05f);
            Assert.IsNull(_hero.Aim);
        }

        private static void Hide(HookTarget target) => typeof(HookTarget).GetProperty(nameof(HookTarget.Hidden)).SetValue(target, true);

        [TestCase("The Kitchens")]
        [TestCase("The Library")]
        [TestCase("The Clockwork")]
        public void ABossThatJustShutIsStillStruck(string floor)
        {
            ClimbTuning tuning = TestTuning.WithFirst(floor, 0);
            tuning.bossMeters = 60f;
            tuning.flames = 99;
            for (uint seed = 1; seed < 80; seed++)
            {
                tuning.bossOpenTime = 1.5f + seed % 4 * 0.5f; // so it shuts at all kinds of moments
                HookTarget weak = null;
                bool JustShut(ClimbRun r)
                {
                    if (r.Fight == null) return false;
                    weak = r.Fight.Targets.First(t => t.Kind == TargetKind.BossWeakPoint);
                    return weak.Hidden && r.Hero.TapHooks && r.Hero.Aim == weak;
                }
                ClimbRun run = new ClimbBot(tuning) { Rhythm = 0.7f }.Play(seed, 90f, JustShut);
                if (weak == null || run.Hero.Aim != weak || !weak.Hidden) continue;

                float health = run.Fight.Health;
                run.Step(Press);
                Assert.AreSame(weak, run.Hero.Hooked);
                run.Step(Idle);
                Assert.IsTrue(run.Fight.Open, "it opens again for the rope that caught it");
                for (int i = 0; i < 60 && run.Hero.Hooked != null; i++) run.Step(Idle);
                Assert.LessOrEqual(run.Fight.Health, health - tuning.strikeDamage);
                run.Step(Idle);
                Assert.IsTrue(weak.Hidden, "and shuts behind him");
                TestTuning.Drop(tuning);
                return;
            }
            Assert.Fail("no bot was a moment too late");
        }

        [Test]
        public void ThePulledLidIsNotOfferedAgain()
        {
            ClimbTuning tuning = TestTuning.WithFirst("The Kitchens", 0);
            tuning.bossMeters = 60f;
            tuning.flames = 99;
            ClimbRun run = new ClimbBot(tuning).Play(1, 90f, r => r.Hero.ArrivedAt is { Kind: TargetKind.BossPart });
            HookTarget lid = run.Hero.ArrivedAt;
            Assert.IsNotNull(lid);
            for (int i = 0; i < 60; i++)
            {
                run.Step(Idle);
                Assert.AreNotSame(lid, run.Hero.Aim);
            }
            TestTuning.Drop(tuning);
        }
    }
}
