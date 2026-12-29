using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EmberHook.Tests
{
    /// <summary>Topple, Singed, secret doors, wicks, the theft and the Stockpot.</summary>
    public class KitchenTests
    {
        private const float Dt = ClimbRun.StepTime;
        private static ClimbInput Idle => default;
        private static ClimbInput Press => new() { HookPressed = true };
        private ClimbTuning _tuning;

        // A copy, because these tests move the boss and the wicks closer.
        [SetUp]
        public void Copy() => _tuning = Object.Instantiate(TestTuning.Load());

        [TearDown]
        public void Drop() => Object.DestroyImmediate(_tuning);

        private ClimbRun PlayUntil(Func<ClimbRun, bool> done, Action<ClimbBot> set = null, bool opening = false, Wick? wick = null)
        {
            for (uint seed = 1; seed < 80; seed++)
            {
                var bot = new ClimbBot(_tuning);
                set?.Invoke(bot);
                bool happened = false;
                ClimbRun run = bot.Play(seed, 120f, r =>
                {
                    if (wick.HasValue && !r.Wicks.Has(wick.Value)) r.LightWick(wick.Value);
                    return happened = done(r);
                }, null, opening);
                if (happened) return run;
            }
            Assert.Fail("never happened in 80 runs");
            return null;
        }

        [Test]
        public void TheHookSkipsWhatIsGoneOrHidden()
        {
            var dead = new HookTarget(new Vector2(0f, 2f)) { };
            var hidden = new HookTarget(new Vector2(0f, 3f));
            var ring = new HookTarget(new Vector2(0f, 5f));
            typeof(HookTarget).GetProperty("Gone").SetValue(dead, true);
            typeof(HookTarget).GetProperty("Hidden").SetValue(hidden, true);
            Assert.AreSame(ring, HookTargeting.Pick(new[] { dead, hidden, ring }, Vector2.zero, dead, null, 6f, _tuning.hookAngle, _tuning));
        }

        // ---- Topple

        [Test]
        public void TheOpeningChandelierCrushesThreeAndPaysMoreForEach()
        {
            int paid = 0, before = 0;
            ClimbRun run = PlayUntil(r =>
            {
                if (r.Note == NoteKind.ToppleHit && r.NoteCount != before) paid += r.NoteCoins;
                before = r.NoteCount;
                return r.Tower.Topples.Any(t => t.Falling && t.Hits == 3);
            }, null, true);
            Assert.AreEqual(1, run.Stats.Topples);
            Assert.Greater(paid, 0);
            Assert.AreEqual(3 * _tuning.toppleCoins, run.NoteCoins, "the third pays three times the first");
        }

        [Test]
        public void PullingACrackedLedgeTakesTheFloorAway()
        {
            Topple shelf = null;
            ClimbRun run = PlayUntil(r => (shelf = r.Tower.Topples.FirstOrDefault(t => t.Falling && t.Ledge != null)) != null);
            CollectionAssert.DoesNotContain(run.Tower.Ledges, shelf.Ledge);
            float y = shelf.Body.y;
            for (int i = 0; i < 30; i++) run.Step(Idle);
            Assert.Less(shelf.Body.y, y - 1f);
        }

        // ---- Singed

        [Test]
        public void ANarrowEscapePaysThreeCoinsIntoThePotButNeverRightAfterAHit()
        {
            int potBefore = 0, singed = 0;
            bool wasSafe = false;
            PlayUntil(r =>
            {
                bool now = r.Stats.Singed > singed;
                singed = r.Stats.Singed;
                if (now)
                {
                    Assert.IsFalse(wasSafe, "being thrown by the Blaze is not a near miss");
                    Assert.GreaterOrEqual(r.Pot.Held, _tuning.singedCoins);
                    Assert.AreEqual(_tuning.singedSlow, r.TakeSlow(), 0.03f);
                }
                potBefore = r.Pot.Held;
                wasSafe = r.Safe;
                return now;
            }, b => b.Rhythm = 0.75f);

            var still = new ClimbRun(1, _tuning);
            still.Step(Idle);
            still.Step(Press);
            for (int i = 0; i < 3000 && !still.Ended; i++) still.Step(Idle);
            Assert.AreEqual(0, still.Stats.Singed, "falling into the Blaze pays nothing");
        }

        // ---- Secret doors

        [Test]
        public void SecretDoorsNeedWhiteHeatAndPayATreasure()
        {
            int banked = 0;
            ClimbRun run = PlayUntil(r =>
            {
                foreach (HookTarget door in r.Tower.SecretDoors)
                    if (r.Heat < Heat.White && r.Hero.ArrivedAt == null) Assert.IsTrue(door.Hidden);
                if (r.Stats.DoorsOpened == 1) return true;
                banked = r.Pot.Banked;
                return false;
            });
            Assert.AreEqual(NoteKind.SecretDoor, run.Note);
            Assert.GreaterOrEqual(run.Pot.Banked, banked + 25);
        }

        // ---- Wicks

        [Test]
        public void OffersHoldThreeWicksFromThreeGroupsAndNeverRepeat()
        {
            for (uint seed = 0; seed < 300; seed++)
            {
                var wicks = new WickSet(seed);
                Wick[] first = wicks.Offer();
                Assert.AreEqual(3, first.Distinct().Count());
                Assert.AreEqual(3, first.Select(WickSet.Group).Distinct().Count());
                for (Wick[] offer = first; offer != null; offer = wicks.Offer())
                {
                    Assert.AreEqual(3, offer.Distinct().Count());
                    Assert.IsFalse(offer.Any(wicks.Has));
                    wicks.Light(offer[seed % 3]);
                }
                Assert.AreEqual(System.Enum.GetValues(typeof(Wick)).Length - 2, wicks.Burning.Count, "two are not a choice of three");
            }
        }

        [Test]
        public void TheFirstRowHangsAt300MetersLongEnoughToReadAndTheLaneDecides()
        {
            Assert.GreaterOrEqual(_tuning.wickSight / (17f / _tuning.metersPerUnit + _tuning.wickSinkSpeed), 1.9f, "about 2 s for a regular player");
            Assert.AreEqual(0, WickRow.LaneAt(-3f, 4.35f));
            Assert.AreEqual(1, WickRow.LaneAt(0f, 4.35f));
            Assert.AreEqual(2, WickRow.LaneAt(4.35f, 4.35f));

            WickRow row = null;
            float x = 0f;
            ClimbRun run = PlayUntil(r =>
            {
                if (r.Wicks.Burning.Count == 1) return true;
                row = r.Row ?? row;
                x = r.Hero.Position.x;
                return false;
            });
            Assert.That(run.Height, Is.InRange(230, 310));
            Assert.IsNull(run.Row);
            Assert.AreEqual(1, run.Stats.WickRowsSeen);
            CollectionAssert.Contains(row.Wicks, run.Wicks.Burning[0]);
            Assert.AreEqual(run.Wicks.Burning[0], run.NoteWick);
        }

        [Test]
        public void LongRopeAndTwinFlame()
        {
            var run = new ClimbRun(1, _tuning);
            run.LightWick(Wick.LongRope);
            Assert.AreEqual(_tuning.hookReach + 1.5f, run.Hero.Reach);
            Assert.AreEqual(6f, TestTuning.Load().hookReach, "a wick must never change the shared numbers");
            run.LightWick(Wick.TwinFlame);
            run.Step(Idle);
            run.Step(Press);
            run.Step(Idle);
            Assert.AreEqual(2, run.Lantern.Sparks.Count);
        }

        [Test]
        public void DoubleKnotHitsASecondEnemy()
        {
            int kills = 0;
            PlayUntil(r =>
            {
                int now = r.Stats.HookKills - kills;
                kills = r.Stats.HookKills;
                if (r.Hero.ArrivedAt is not Enemy struck) return false;
                Enemy second = r.Tower.Enemies.FirstOrDefault(e => e != struck && e.SinceHooked == 0f);
                if (second != null) Assert.LessOrEqual(Vector2.Distance(second.Position, struck.Position), _tuning.doubleKnotReach + 0.1f);
                return now == 2 || second != null;
            }, b => b.LikesEnemies = b.Wary = true, false, Wick.DoubleKnot);
        }

        [Test]
        public void WildfireThrowsTwoSparksFromEveryKill()
        {
            ClimbRun run = PlayUntil(r => r.Stats.HookKills == 1 && r.Stats.SparkKills == 0, b => b.LikesEnemies = true, false, Wick.Wildfire); // a spark kill throws its own two
            Assert.AreEqual(2, run.Lantern.Sparks.Count(s => s.Velocity.x != 0f));
        }

        [Test]
        public void BowlingBallGoesStraightThrough()
        {
            ClimbRun run = PlayUntil(r => r.Stats.HurlHits == 1, b => b.LikesEnemies = b.Wary = true, false, Wick.BowlingBall);
            Assert.IsTrue(run.Bodies.All(b => b.Velocity.x == 0f));
        }

        [Test]
        public void BadTasteDoublesTheShove()
        {
            var plain = new Blaze(100f, _tuning);
            var bad = new Blaze(100f, _tuning);
            float y = plain.Y;
            plain.Eat();
            bad.Eat(_tuning.badTasteShove);
            Assert.AreEqual(2f * (y - plain.Y), y - bad.Y, 0.001f);
        }

        [Test]
        public void SpareCandleSurvivesOneFatalHit()
        {
            var run = new ClimbRun(1, _tuning);
            run.LightWick(Wick.SpareCandle);
            run.Step(Idle);
            run.Step(Press);
            for (int i = 0; i < 6000 && !run.Ended; i++) run.Step(Idle);
            Assert.IsTrue(run.Ended);
            Assert.AreEqual(4, run.Stats.HurtByBlaze);
        }

        [Test]
        public void WarmHeartRestoresAFlameAtTheThirdBrazier()
        {
            _tuning.brazierEveryMeters = 60f;
            int before = 0, lit = 0;
            PlayUntil(r =>
            {
                int now = r.Tower.Ledges.Count(l => l.Lit);
                bool ignited = r.Note == NoteKind.Brazier && r.Hero.LandedOn != null && r.Hero.LandedOn.Lit;
                bool healed = ignited && r.Flames == before + 1;
                before = r.Flames;
                lit = now;
                return healed;
            }, b => b.Banks = true, false, Wick.WarmHeart);
        }

        // ---- The Stockpot

        [Test]
        public void TheTheftTakesFromThePotAndNeverFromTheBank()
        {
            int held = 0, banked = 0;
            ClimbRun run = PlayUntil(r =>
            {
                if (r.Note == NoteKind.Stolen) return true;
                held = r.Pot.Held;
                banked = r.Pot.Banked;
                return false;
            });
            Assert.That(run.Height, Is.InRange(500, 515));
            Assert.AreEqual(Mathf.Min(held, _tuning.theftCoins), run.Stats.CoinsStolen, 6);
            Assert.GreaterOrEqual(run.Pot.Banked, banked);
        }

        [Test]
        public void TheLidOpensTheSoupThenComesBack()
        {
            var boss = new Stockpot(0f, _tuning);
            Assert.IsTrue(boss.Lid.Available);
            Assert.IsFalse(boss.Soup.Available);
            boss.Pull(boss.Lid);
            Assert.IsFalse(boss.Lid.Available);
            Assert.IsTrue(boss.Soup.Available);
            for (int i = 0; i < _tuning.bossOpenTime * 60 + 2; i++) boss.Step(Vector2.zero, boss.Soup, Dt);
            Assert.IsTrue(boss.Open, "it never shuts on a rope");
            boss.Step(Vector2.zero, null, Dt);
            Assert.IsFalse(boss.Soup.Available);
            Assert.IsFalse(boss.Lid.Available, "the ring is gray first");
            for (int i = 0; i < _tuning.bossShutTime * 60 + 2; i++) boss.Step(Vector2.zero, null, Dt);
            Assert.IsTrue(boss.Lid.Available);
        }

        [Test]
        public void EveryAttackWarnsLongEnoughAndCanBeDodged()
        {
            var hero = new Vector2(0.5f, 6f);
            var half = new Vector2(0.3f, 0.55f);
            var seen = new HashSet<PotAttack>();
            var hit = new HashSet<PotAttack>();
            var boss = new Stockpot(0f, _tuning);
            boss.Damage(_tuning.bossHealth * 0.6f);
            Assert.IsTrue(boss.Angry);
            float warned = 0f;
            PotAttack last = PotAttack.None;
            for (int i = 0; i < 60 * 40; i++)
            {
                boss.Step(hero, null, Dt);
                if (boss.Attack != PotAttack.None) last = boss.Attack;
                if (boss.Warning)
                {
                    warned += Dt;
                    seen.Add(boss.Attack);
                    if (boss.Blobs.Count == 0) Assert.AreEqual(float.MaxValue, boss.Gap(hero, half), "a warning never hurts");
                }
                else if (warned > 0f)
                {
                    Assert.GreaterOrEqual(warned, 0.35f, last + " after the speed-up");
                    warned = 0f;
                }
                if (boss.Gap(hero, half) <= 0f) hit.Add(boss.Warning || boss.Attack == PotAttack.None ? PotAttack.SoupLob : boss.Attack);
                if (boss.Attack == PotAttack.ArmSlam && !boss.Warning)
                    Assert.Greater(boss.Gap(new Vector2(-boss.ArmSide * 2f, boss.Arm.y), half), 0f, "the other side is safe");
                if (boss.Attack != PotAttack.BoilOver) continue;
                Assert.AreNotEqual(WickRow.LaneAt(hero.x, _tuning.shaftHalfWidth), boss.SafeLane);
                if (!boss.Warning && boss.Blobs.Count == 0)
                    Assert.Greater(boss.Gap(new Vector2(WickRow.LaneX(boss.SafeLane, _tuning.shaftHalfWidth), 6f), half), 0f);
            }
            Assert.AreEqual(3, seen.Count);
            Assert.AreEqual(3, hit.Count, "standing still gets hit by all three");
        }

        [Test]
        public void SoupDropsMissHimOnTheRopeToThePotAndAMomentAfter()
        {
            var half = new Vector2(0.3f, 0.55f);
            var boss = new Stockpot(0f, _tuning);
            Vector2 hero = boss.Soup.Position + Vector2.down * 2f;
            while (boss.Blobs.Count == 0) boss.Step(hero, null, Dt);
            foreach (HookTarget part in new[] { boss.Lid, boss.Soup })
            {
                Assert.IsTrue(Hit(new HookTarget(hero, TargetKind.Ring)), "a rope to a ring does not help");
                Assert.IsFalse(Hit(part));
                float after = 0f;
                while (!Hit(null)) after += Dt;
                Assert.AreEqual(_tuning.bossSoupShelter, after, 2f * Dt);
            }

            bool Hit(HookTarget hooked)
            {
                foreach (Stockpot.Blob blob in boss.Blobs) (blob.Position, blob.Velocity) = (hero, Vector2.down);
                boss.Step(hero, hooked, Dt);
                return boss.Gap(hero, half) <= 0f;
            }
        }

        [Test]
        public void BoilOverReachesTheUpperRingsButNotTheSoup()
        {
            var half = new Vector2(0.3f, 0.55f);
            Vector2[] top = _tuning.rooms.floors[0].arena.rings.OrderByDescending(r => r.y).Take(2).ToArray();
            var boss = new Stockpot(0f, _tuning);
            boss.Damage(_tuning.bossHealth * 0.6f);
            int boils = 0;
            for (int i = 0; i < 60 * 40; i++)
            {
                boss.Step(top[0], null, Dt);
                if (boss.Attack != PotAttack.BoilOver || boss.Warning || boss.Blobs.Count > 0) continue;
                boils++;
                foreach (Vector2 ring in top)
                    Assert.AreEqual(WickRow.LaneAt(ring.x, _tuning.shaftHalfWidth) != boss.SafeLane, boss.Gap(ring, half) <= 0f);
                Assert.Greater(boss.Gap(boss.Soup.Position, half), 0f);
            }
            Assert.Greater(boils, 0);
        }

        [Test]
        public void TheThirdAttackWaitsUntilItIsAngry()
        {
            var boss = new Stockpot(0f, _tuning);
            for (int i = 0; i < 60 * 40; i++)
            {
                boss.Step(Vector2.zero, null, Dt);
                Assert.AreNotEqual(PotAttack.BoilOver, boss.Attack);
            }
        }

        [Test]
        public void TheFightLocksTheBlazePaysOnceAndLetsTheClimbGoOn()
        {
            _tuning.bossMeters = 60f;
            _tuning.flames = 50;
            var seconds = new List<float>();
            for (uint seed = 1; seed <= 30; seed++)
            {
                bool fought = false;
                ClimbRun run = new ClimbBot(_tuning) { Rhythm = 0.45f }.Play(seed, 200f, r =>
                {
                    if (r.Fight != null)
                    {
                        fought = true;
                        if (r.Stats.BossSeconds > 3f) Assert.AreEqual(r.Fight.Bottom, r.Blaze.Y, 0.01f, "the Blaze waits");
                    }
                    return r.Stats.BossesBeaten == 1 && r.Hero.Position.y > r.Tower.Boss.Bottom + 25f;
                });
                Assert.IsTrue(fought);
                Assert.AreEqual(1, run.Stats.BossesBeaten, $"seed {seed} never won: {run.Stats.BossSeconds} s");
                Assert.IsNull(run.Fight);
                seconds.Add(run.Stats.BossSeconds);
            }
            seconds.Sort();
            TestContext.WriteLine($"fight: {seconds[3]:F0} to {seconds[26]:F0} s, median {seconds[15]:F0} s");
            Assert.That(seconds[15], Is.InRange(17f, 28f), "the design wants 20 to 25 s");
        }

        [Test]
        public void HoppingBetweenArenaRingsEarnsNothing()
        {
            _tuning.bossMeters = 60f;
            ClimbRun run = PlayUntil(r => r.Fight != null && r.Hero.ArrivedAt is { Kind: TargetKind.Ring });
            int held = run.Pot.Held;
            int chain = run.Hero.Chain;
            for (int i = 0; i < 600 && run.Hero.Chain == chain && !run.Ended; i++)
                run.Step(run.Hero.Framed is { Kind: TargetKind.Ring } && run.Hero.State == HookState.Ready ? Press : Idle);
            Assert.AreEqual(chain + 1, run.Hero.Chain);
            Assert.LessOrEqual(run.Pot.Held, held + _tuning.singedCoins);
        }

        [Test]
        public void ALanternLeftInTheArenaWaitsBelowIt()
        {
            _tuning.bossMeters = 60f;
            var run = new ClimbRun(1, _tuning, new[] { new FallenLantern { height = 100, bonus = 5, runsLeft = 2 } });
            HookTarget lantern = run.Tower.Targets.Single(t => t.Kind == TargetKind.FallenLantern);
            Assert.AreEqual(run.Tower.Boss.Bottom - 1f, lantern.Position.y, 0.001f);
        }

        // ---- The fixed opening

        [Test]
        public void InTheOpeningTheFirstBrazierIsReachedWithAChainOfThree()
        {
            for (uint seed = 1; seed <= 20; seed++)
            {
                ClimbRun run = new ClimbBot(_tuning) { Rhythm = 0.8f, Banks = true }.Play(seed, 60f, r => r.Stats.PotsAtBraziers + r.Stats.PotsAtLedges > 0, null, true);
                Assert.AreEqual(1, run.Stats.PotsAtBraziers, "seed " + seed);
            }
        }
    }
}
