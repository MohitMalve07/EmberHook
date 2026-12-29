using NUnit.Framework;

namespace EmberHook.Tests
{
    public class NextGoalTests
    {
        [TestCase(0, "WICKS AT 300 M", 0f)]
        [TestCase(270, "WICKS AT 300 M", 0.9f)]
        [TestCase(300, "THE STOCKPOT AT 1,100 M", 300f / 1100f)]
        [TestCase(1100, "WICKS AT 1,900 M", 1100f / 1900f)]
        [TestCase(1950, "THE OVERDUE AT 2,700 M", 1950f / 2700f)]
        public void NamesWhatWaitsFirstAboveHim(int height, string words, float share)
        {
            NextGoal goal = NextGoal.For(height, null, false, TestTuning.Load());
            Assert.AreEqual(words, goal.Words);
            Assert.AreEqual(share, goal.Share, 0.001f);
        }

        [Test]
        public void TheStockpotIsTheGoalUntilItIsBeaten()
        {
            ClimbTuning tuning = TestTuning.Load();
            var boss = new Stockpot(1120f / tuning.metersPerUnit, tuning);
            Assert.AreEqual("THE STOCKPOT AT 1,120 M", NextGoal.For(1110, boss, false, tuning).Words, "where its arena really starts");

            boss.Pull(boss.Lid);
            boss.Damage(tuning.bossHealth * 0.6f);
            NextGoal lost = NextGoal.For(1130, boss, true, tuning);
            Assert.AreEqual("BEAT THE STOCKPOT", lost.Words);
            Assert.AreEqual(("BEAT THE STOCKPOT", 1f - boss.HealthShare), (NextGoal.For(1121, boss, false, tuning).Words, NextGoal.For(1121, boss, false, tuning).Share), "in its arena, before the fight began");
            Assert.AreEqual(0.6f, lost.Share, 0.001f);

            boss.Damage(tuning.bossHealth);
            Assert.AreEqual("WICKS AT 1,900 M", NextGoal.For(1190, boss, false, tuning).Words);
        }
    }
}
