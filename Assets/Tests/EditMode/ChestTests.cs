using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EmberHook.Tests
{
    /// <summary>The chests of the special rooms, which come early here. RoomTests checks where they stand in the real tower.</summary>
    public class ChestTests
    {
        private ClimbTuning _tuning;

        [SetUp]
        public void Copy()
        {
            _tuning = Object.Instantiate(TestTuning.Load());
            _tuning.specialFromMeters = _tuning.specialToMeters = 60f; // not the very first room, or every run would enter it the same way
            _tuning.flames = 12;
        }

        [TearDown]
        public void Drop() => Object.DestroyImmediate(_tuning);

        private ClimbRun PlayUntil(bool guarded, Func<ClimbRun, Chest, bool> done, params Wick[] wicks)
        {
            for (uint seed = 1; seed < 80; seed++)
            {
                var run = new ClimbRun(seed, _tuning);
                Chest chest = run.Tower.Targets.OfType<Chest>().First();
                if (chest.Guarded != guarded) continue;
                foreach (Wick wick in wicks) run.LightWick(wick);
                bool happened = false;
                new ClimbBot(_tuning) { Rhythm = 0.4f, LikesEnemies = true, Wary = true }.Play(run, 30f, r => happened = done(r, chest));
                if (happened) return run;
            }
            Assert.Fail("never happened in 80 runs");
            return null;
        }

        [Test]
        public void AnUnguardedChestIsOpenAndPaysOnce()
        {
            int banked = 0;
            ClimbRun run = PlayUntil(false, (r, chest) =>
            {
                Assert.IsFalse(chest.Hidden);
                if (chest.Gone) return true;
                banked = r.Pot.Banked;
                return false;
            });
            Assert.AreEqual(NoteKind.Treasure, run.Note);
            Assert.That(run.Pot.Banked - banked, Is.InRange(_tuning.treasureCoins, _tuning.treasureCoins + 2), "a hidden coin may come with it");
        }

        [Test]
        public void AGuardedChestStaysShutUntilTheRoomIsBeaten()
        {
            Enemy[] guards = null;
            bool wasShut = false;
            ClimbRun run = PlayUntil(true, (r, chest) =>
            {
                if (r.Hero.Hooks == 0)
                {
                    guards = r.Tower.Enemies.Where(e => e.Hookable && e.Position.y < chest.Position.y && e.Position.y > chest.Position.y - 14f).ToArray();
                    wasShut = chest.Hidden;
                }
                if (guards.Any(g => !g.Gone)) Assert.IsTrue(chest.Hidden && !chest.Gone);
                return chest.Gone;
            });
            Assert.IsTrue(wasShut);
            Assert.AreEqual(3, guards.Length);
            Assert.AreEqual(_tuning.guardedChestCoins, run.NoteCoins);
        }

        [Test]
        public void GoldFishingGrabsAnOpenChestFromAfar() =>
            PlayUntil(false, (r, chest) => chest.Gone && r.Hero.ArrivedAt != null && r.Hero.ArrivedAt != chest, Wick.LongRope, Wick.MagnetTip);
    }
}
