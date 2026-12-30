using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    public class BossMoveTests
    {
        private const float Dt = ClimbRun.StepTime;
        private static readonly Vector2 Half = new(0.3f, 0.55f);
        private ClimbTuning _tuning;

        [SetUp]
        public void LoadTuning() => _tuning = TestTuning.Load();

        private Boss Make(BossKind kind, ClimbTuning tuning) => kind switch
        {
            BossKind.Overdue => new Overdue(0f, tuning),
            BossKind.Regulator => new Regulator(0f, tuning),
            _ => new Stockpot(0f, tuning)
        };

        [Test]
        public void ABossRoamsAndStaysAboveItsStrikes([Values] BossKind kind)
        {
            Boss boss = Make(kind, _tuning);
            Vector2 home = boss.Center;
            float left = 0f, right = 0f, up = 0f, fastest = 0f;
            Vector2 last = home;
            for (int i = 0; i < 60 * 60; i++)
            {
                boss.Step(new Vector2(0.5f, 6f), null, Dt);
                (left, right, up) = (Mathf.Min(left, boss.Shift.x), Mathf.Max(right, boss.Shift.x), Mathf.Max(up, boss.Shift.y));
                fastest = Mathf.Max(fastest, Vector2.Distance(last, boss.Center) / Dt);
                last = boss.Center;
                Assert.GreaterOrEqual(boss.Shift.y, 0f, "never down onto a hero it cannot hurt");
                Assert.AreEqual(home, boss.WayOut - Vector2.up * (boss.WayOut.y - home.y), "the way out stays where the rooms expect it");
            }
            Assert.Less(left, -0.4f);
            Assert.Greater(right, 0.4f);
            Assert.Greater(up, 0.04f);
            Assert.Less(Mathf.Max(-left, right), 1.1f, "subtle");
            Assert.Less(fastest, 14f, "it glides");
        }

        [Test]
        public void ABossHoldsStillForAHeroOnItsRope([Values] BossKind kind)
        {
            Boss boss = Make(kind, _tuning);
            for (int i = 0; i < 100; i++) boss.Step(Vector2.zero, null, Dt);
            HookTarget part = boss.Targets.First(t => t.Available || kind == BossKind.Regulator);
            Vector2 at = part.Position, center = boss.Center;
            for (int i = 0; i < 40; i++) boss.Step(Vector2.zero, part, Dt);
            Assert.AreEqual(at, part.Position);
            Assert.AreEqual(center, boss.Center);
        }

        /// <summary>The same attacks at the same times hurt the same places, wherever the body is. Only soup flies from the pot itself.</summary>
        [Test]
        public void MovingTheBodyMovesNoAttack([Values] BossKind kind)
        {
            ClimbTuning still = UnityEngine.Object.Instantiate(_tuning);
            still.bossDrift = 0f;
            try
            {
                Boss moves = Make(kind, _tuning), stands = Make(kind, still);
                for (int i = 0; i < 60 * 40; i++)
                {
                    var hero = new Vector2(2.5f * Mathf.Sin(i * 0.01f), 6f);
                    moves.Step(hero, null, Dt);
                    stands.Step(hero, null, Dt);
                    Assert.AreEqual((stands.AttackNumber, stands.Warning), (moves.AttackNumber, moves.Warning));
                    if (kind == BossKind.Stockpot && ((Stockpot)moves).Blobs.Count > 0) continue;
                    if (kind == BossKind.Regulator && ((Regulator)moves).Feathers.Count > 0) continue;
                    Assert.AreEqual(stands.Gap(hero, Half), moves.Gap(hero, Half), 0.0001f);
                }
                Assert.AreEqual(Vector2.zero, stands.Shift);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(still);
            }
        }
    }
}
