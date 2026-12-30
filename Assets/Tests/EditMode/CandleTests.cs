using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    public class CandleTests
    {
        private ClimbTuning _tuning;

        [SetUp]
        public void LoadTuning() => _tuning = TestTuning.Load();

        /// <summary>Plays with a bot that wants every candle, and looks at each step.</summary>
        private ClimbRun Play(uint seed, ClimbTuning tuning, float seconds, Action<ClimbRun> look)
        {
            var run = new ClimbRun(seed, tuning);
            new ClimbBot(tuning) { Rhythm = 0.45f, Wary = true, WantsCandles = true }.Play(run, seconds, r =>
            {
                look(r);
                return false;
            });
            return run;
        }

        [Test]
        public void ACandleGivesBackOneFlameAndPaysCoinsWhenHeHasThemAll()
        {
            int healed = 0, paid = 0;
            for (uint seed = 1; seed <= 40 && (healed == 0 || paid == 0); seed++)
            {
                int flames = _tuning.flames, taken = 0, notes = 0, beaten = 0, hurts = 0, lit = 0, most = _tuning.flames;
                Play(seed, _tuning, 120f, run =>
                {
                    Assert.LessOrEqual(run.Flames, run.MostFlames);
                    // Whatever else changes his flames.
                    bool other = run.Stats.BraziersLit != lit || run.Stats.BossesBeaten != beaten || run.Stats.Hurts != hurts || run.MostFlames != most;
                    if (run.Stats.CandlesTaken != taken)
                    {
                        if (!other)
                        {
                            healed++;
                            Assert.AreEqual(flames + 1, run.Flames);
                        }
                    }
                    else if (run.NoteCount != notes && run.Note == NoteKind.Candle)
                    {
                        paid++;
                        Assert.AreEqual(run.MostFlames, run.Flames);
                        Assert.GreaterOrEqual(run.NoteCoins, _tuning.candleCoins);
                    }
                    (flames, taken, notes, beaten) = (run.Flames, run.Stats.CandlesTaken, run.NoteCount, run.Stats.BossesBeaten);
                    (hurts, lit, most) = (run.Stats.Hurts, run.Stats.BraziersLit, run.MostFlames);
                });
            }
            Assert.Greater(healed, 0);
            Assert.Greater(paid, 0);
        }

        [Test]
        public void NoCandleHangsInTheRoomsThatTeach()
        {
            int seen = 0;
            for (uint seed = 1; seed <= 40; seed++)
            {
                var run = new ClimbRun(seed, _tuning, null, true);
                Assert.Greater(run.Tower.TaughtTo * _tuning.metersPerUnit, _tuning.firstWickMeters, "the first wicks are one of them");
                new ClimbBot(_tuning) { Rhythm = 0.45f, Wary = true }.Play(run, 60f, r =>
                {
                    foreach (Vector2 candle in r.Candles) Assert.GreaterOrEqual(candle.y, r.Tower.TaughtTo);
                    seen += r.Candles.Count;
                    return false;
                });
            }
            Assert.Greater(seen, 0);
        }

        [Test]
        public void CandlesHangRarelyNeverInAnArenaAndChangeNoTower()
        {
            ClimbTuning none = UnityEngine.Object.Instantiate(_tuning);
            none.candleEveryMeters = 0f;
            try
            {
                for (uint seed = 1; seed <= 12; seed++)
                {
                    var seen = new HashSet<Vector2>();
                    float top = 0f;
                    ClimbRun run = Play(seed, _tuning, 90f, r =>
                    {
                        top = r.Hero.Position.y;
                        foreach (Vector2 candle in r.Candles)
                        {
                            if (!seen.Add(candle)) continue;
                            Boss boss = r.Tower.Boss;
                            float height = boss == null ? 0f : _tuning.FloorAt(boss.Bottom * _tuning.metersPerUnit).arena.height;
                            Assert.IsFalse(boss != null && candle.y > boss.Bottom && candle.y < boss.Bottom + height, "in an arena");
                            Assert.Less(Mathf.Abs(candle.x), _tuning.shaftHalfWidth);
                        }
                    });
                    float[] heights = seen.Select(c => c.y * _tuning.metersPerUnit).OrderBy(y => y).ToArray();
                    if (heights.Length > 0) Assert.GreaterOrEqual(heights[0], _tuning.firstCandleMeters - 1f);
                    Assert.LessOrEqual(heights.Length, 2 + run.Height / (0.8f * _tuning.candleEveryMeters - 60f), "a rare thing");

                    ClimbRun with = new(seed, _tuning), without = new(seed, none);
                    CollectionAssert.AreEqual(without.Tower.Targets.Select(t => t.Position), with.Tower.Targets.Select(t => t.Position));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(none);
            }
        }
    }
}
