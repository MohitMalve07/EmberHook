using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    public class HookTargetingTests
    {
        private readonly ClimbTuning _tuning = TestTuning.Load();

        private HookTarget Pick(float aim, HookTarget framed, HookTarget ignore, params HookTarget[] rings) =>
            HookTargeting.Pick(rings, Vector2.zero, aim, framed, ignore, _tuning.hookReach, _tuning);

        private static HookTarget Ring(float x, float y) => new(new Vector2(x, y));

        [Test]
        public void NothingInReachGivesNoTarget()
        {
            Assert.IsNull(Pick(0f, null, null));
            Assert.IsNull(Pick(0f, null, null, Ring(0f, 6.1f), Ring(0f, -1f), Ring(4.5f, 4.5f)));
        }

        [Test]
        public void NoSteeringTakesTheNearestAbove()
        {
            HookTarget near = Ring(-1f, 2f);
            Assert.AreSame(near, Pick(0f, null, null, Ring(0f, 4f), near, Ring(0f, -0.5f)));
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void SteeringBeatsANearerRingOnTheOtherSide(float side)
        {
            HookTarget wanted = Ring(3f * side, 3f);
            Assert.AreSame(wanted, Pick(side, null, null, Ring(-1f * side, 1.5f), wanted));
        }

        [Test]
        public void SteeringStillPrefersClimbingOverGoingSideways()
        {
            HookTarget up = Ring(2.5f, 3.5f);
            Assert.AreSame(up, Pick(1f, null, null, Ring(4f, 0.1f), up));
        }

        [Test]
        public void ARingFarFromTheAimIsNeverPicked()
        {
            HookTarget only = Ring(-3f, 2f);
            Assert.IsNull(Pick(1f, null, null, only));
            Assert.IsNull(Pick(0f, null, null, only));
            Assert.AreSame(only, Pick(-1f, null, null, only));
        }

        [Test]
        public void EveryRingAboveCanBeAimedAtWithTheKeyboard()
        {
            for (int angle = -88; angle <= 88; angle += 2)
            {
                HookTarget ring = Ring(4f * Mathf.Sin(angle * Mathf.Deg2Rad), 4f * Mathf.Cos(angle * Mathf.Deg2Rad));
                Assert.IsTrue(new[] { -1f, 0f, 1f }.Any(aim => Pick(aim, null, null, ring) == ring), $"{angle} degrees from straight up");
            }
        }

        [Test]
        public void TheRingInUseIsSkipped()
        {
            HookTarget used = Ring(0f, 0f), next = Ring(1f, 4f);
            Assert.AreSame(next, Pick(0f, null, used, used, next));
        }

        [Test]
        public void TheFrameHoldsThroughNearTiesOnly()
        {
            HookTarget framed = Ring(-1.5f, 3f), nearTie = Ring(1.5f, 2.9f), clearWinner = Ring(0.7f, 1.5f);
            Assert.AreSame(framed, Pick(0f, framed, null, framed, nearTie));
            Assert.AreSame(clearWinner, Pick(0f, framed, null, framed, clearWinner));
        }
    }
}
