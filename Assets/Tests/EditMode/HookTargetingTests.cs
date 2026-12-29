using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    public class HookTargetingTests
    {
        private readonly ClimbTuning _tuning = TestTuning.Load();

        private HookTarget Pick(HookTarget framed, HookTarget ignore, params HookTarget[] rings) =>
            HookTargeting.Pick(rings, Vector2.zero, framed, ignore, _tuning.hookReach, _tuning.hookAngle, _tuning);

        private static HookTarget Ring(float x, float y) => new(new Vector2(x, y));

        private static HookTarget At(float angle, TargetKind kind = TargetKind.Ring) =>
            new(new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad)) * 4f, kind);

        [Test]
        public void NothingInReachGivesNoTarget()
        {
            Assert.IsNull(Pick(null, null));
            Assert.IsNull(Pick(null, null, Ring(0f, 6.1f), Ring(0f, -1f)));
        }

        [Test]
        public void TheNearestAboveIsPicked()
        {
            HookTarget near = Ring(-1f, 2f);
            Assert.AreSame(near, Pick(null, null, Ring(0f, 4f), near, Ring(0f, -0.5f)));
        }

        [Test]
        public void HeMustBeRoughlyUnderARing()
        {
            foreach (float side in new[] { -1f, 1f })
            {
                HookTarget inside = At(side * (_tuning.hookAngle - 1f)), outside = At(side * (_tuning.hookAngle + 1f));
                Assert.AreSame(inside, Pick(null, null, inside));
                Assert.IsNull(Pick(null, null, outside));
            }
        }

        [TestCase(TargetKind.BossPart)]
        [TestCase(TargetKind.BossWeakPoint)]
        public void TheBossIsBigEnoughFromAnySide(TargetKind kind)
        {
            HookTarget boss = At(80f, kind);
            Assert.AreSame(boss, Pick(null, null, boss));
        }

        [Test]
        public void TheRingInUseIsSkipped()
        {
            HookTarget used = Ring(0f, 0f), next = Ring(1f, 4f);
            Assert.AreSame(next, Pick(null, used, used, next));
        }

        [Test]
        public void TheFrameHoldsThroughNearTiesOnly()
        {
            HookTarget framed = Ring(-1.5f, 3f), nearTie = Ring(1.5f, 2.9f), clearWinner = Ring(0.7f, 1.5f);
            Assert.AreSame(framed, Pick(framed, null, framed, nearTie));
            Assert.AreSame(clearWinner, Pick(framed, null, framed, clearWinner));
        }
    }
}
