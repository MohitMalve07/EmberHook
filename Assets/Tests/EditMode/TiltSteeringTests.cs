using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    public class TiltSteeringTests
    {
        private const int Middle = 2;
        private readonly ClimbTuning _tuning = TestTuning.Load();

        /// <summary>Gravity as the phone feels it. Back: 0 upright, 90 flat on a table, 150 held overhead. Lean: right edge down.</summary>
        private static Vector3 Held(float back, float lean)
        {
            float b = back * Mathf.Deg2Rad, l = lean * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(l), -Mathf.Cos(b) * Mathf.Cos(l), -Mathf.Sin(b) * Mathf.Cos(l));
        }

        private TiltSteering Hold(float back, float lean)
        {
            var tilt = new TiltSteering(_tuning);
            tilt.Feel(Held(back, lean), 1f / 60f);
            return tilt;
        }

        [TestCase(0f)]
        [TestCase(45f)]
        [TestCase(90f)]
        [TestCase(150f)]
        public void TheSameLeanSteersTheSameHoweverThePhoneIsHeld(float back)
        {
            float full = _tuning.tiltFull[Middle], half = (_tuning.tiltDeadZone + full) / 2f;
            foreach (float side in new[] { -1f, 1f })
            {
                Assert.AreEqual(0f, Hold(back, side * _tuning.tiltDeadZone * 0.9f).Steer(0f, Middle), "a small wobble is not steering");
                Assert.AreEqual(side * 0.5f, Hold(back, side * half).Steer(0f, Middle), 0.01f);
                Assert.AreEqual(side, Hold(back, side * full).Steer(0f, Middle), 0.01f);
                Assert.AreEqual(side, Hold(back, side * 60f).Steer(0f, Middle));
            }
        }

        [Test]
        public void ANewCenterIsStraightAndSteersBothWaysFromThere()
        {
            foreach (float held in new[] { -80f, -20f, 20f, 80f })
            {
                float center = Hold(40f, held).Center();
                if (Mathf.Abs(held) < 45f) Assert.AreEqual(0f, Hold(70f, held).Steer(center, Middle), "also when he leans it back later");
                for (int level = 0; level < _tuning.tiltFull.Length; level++)
                {
                    Assert.AreEqual(1f, Hold(40f, center + _tuning.tiltFull[level]).Steer(center, level), 0.01f);
                    Assert.AreEqual(-1f, Hold(40f, center - _tuning.tiltFull[level]).Steer(center, level), 0.01f);
                }
            }
        }

        [Test]
        public void HigherSensitivityNeedsLessLean()
        {
            for (int level = 1; level < _tuning.tiltFull.Length; level++)
                Assert.Greater(Hold(30f, 7f).Steer(0f, level), Hold(30f, 7f).Steer(0f, level - 1));
            Assert.Greater(_tuning.tiltFull[^1], _tuning.tiltDeadZone);
        }

        [Test]
        public void ATurnAnswersFastAndTheKnockOfATapDoesNot()
        {
            TiltSteering tilt = Hold(30f, -18f);
            float time = 0f;
            for (; tilt.Steer(0f, Middle) < 0.5f && time < 1f; time += 1f / 60f) tilt.Feel(Held(30f, 18f), 1f / 60f);
            Assert.Less(time, 0.15f, "from full left to half right");

            tilt = Hold(30f, 0f);
            tilt.Feel(Held(30f, 0f) + new Vector3(0.12f, 0f, 0f), 1f / 60f); // one reading, 7 degrees off
            Assert.AreEqual(0f, tilt.Steer(0f, Middle));
            tilt.Feel(Vector3.zero, 1f / 60f);
            Assert.AreEqual(0f, tilt.Steer(0f, Middle), "a phone that feels nothing keeps its last lean");
        }
    }
}
