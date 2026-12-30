using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EmberHook.Tests
{
    public class AvatarTests
    {
        private ClimbTuning _tuning;

        [SetUp]
        public void Load() => _tuning = TestTuning.Load();

        private static IEnumerable<AvatarKind> Earned => Avatars.All.Skip(1);

        private static PlayerSave With(AvatarKind kind, int amount)
        {
            var save = new PlayerSave { version = SaveFile.Version };
            switch (kind)
            {
                case AvatarKind.Sweep: save.climbed = amount; break;
                case AvatarKind.Cook or AvatarKind.Knight: save.bosses = amount; break;
                case AvatarKind.Librarian or AvatarKind.Moonkeeper: save.banked = amount; break;
                case AvatarKind.Clockmaker: save.goodRuns = amount; break;
                case AvatarKind.EmberKing: save.bestHeight = amount; break;
            }
            return save;
        }

        [Test]
        public void EveryLookHasTheSameFramesInTheSamePlacesAsTheFirst()
        {
            HeroLooks.Look[] looks = AssetDatabase.LoadAssetAtPath<HeroLooks>("Assets/Data/HeroLooks.asset").looks;
            Assert.AreEqual(Avatars.All.Count, looks.Length);
            List<Sprite> first = Frames(looks[0]);
            for (int i = 1; i < looks.Length; i++)
            {
                List<Sprite> own = Frames(looks[i]);
                Assert.AreEqual(first.Count, own.Count, $"{(AvatarKind)i}");
                for (int f = 0; f < own.Count; f++)
                {
                    Assert.AreEqual((first[f].rect.size, first[f].pivot), (own[f].rect.size, own[f].pivot), own[f].name);
                    StringAssert.Contains(((AvatarKind)i).ToString().ToLowerInvariant(), own[f].name, "nothing borrowed from another look");
                }
                CollectionAssert.AreEqual(looks[0].actions.Select(c => (c.frames.Length, c.fps)), looks[i].actions.Select(c => (c.frames.Length, c.fps)));
                CollectionAssert.AreEqual(looks[0].scared.Select(c => (c.frames.Length, c.fps)), looks[i].scared.Select(c => (c.frames.Length, c.fps)));
            }
        }

        private static List<Sprite> Frames(HeroLooks.Look look) =>
            look.actions.Concat(look.scared).SelectMany(c => c.frames).Concat(look.arms).Concat(look.scarves).Concat(look.lanterns).Append(look.locked).ToList();

        [Test]
        public void TheFirstIsEveryonesAndTheOthersAreLocked()
        {
            PlayerSave fresh = new PlayerSave().CaughtUp(_tuning);
            Assert.AreEqual(AvatarKind.Lamplighter, fresh.Worn);
            Assert.IsNull(fresh.NewAvatar);
            foreach (AvatarKind kind in Earned)
            {
                Assert.IsFalse(fresh.Has(kind), $"{kind}");
                Assert.IsNull(fresh.Wearing(kind), "locked ones cannot be worn");
            }
        }

        [TestCaseSource(nameof(Earned))]
        public void EachUnlocksExactlyAtItsMilestone(AvatarKind kind)
        {
            int needs = _tuning.avatarNeeds[(int)kind];
            Assert.IsFalse(With(kind, needs - 1).CaughtUp(_tuning).Has(kind));
            PlayerSave save = With(kind, needs).CaughtUp(_tuning);
            Assert.IsTrue(save.Has(kind));
            Assert.AreEqual(kind, save.Wearing(kind).Worn);
            Assert.AreEqual(AvatarKind.Lamplighter, save.Worn, "the save from before stays as it was");
            CollectionAssert.AreEqual(save.avatars, save.CaughtUp(_tuning).avatars, "only once");
        }

        [Test]
        public void ARunCountsOnceHoweverOftenItIsSaved()
        {
            // Any run that brings coins home.
            ClimbRun run = Enumerable.Range(1, 20).Select(seed => new ClimbBot(_tuning) { Rhythm = 0.4f }.Play((uint)seed)).First(r => r.Pot.Banked > 0);
            var before = new PlayerSave { climbed = 100, banked = 50, bosses = 2, goodRuns = 1 };
            before.After(run, _tuning);
            PlayerSave after = before.After(run, _tuning);
            Assert.AreEqual((100 + run.Height, 50 + run.Pot.Banked, 2 + run.Stats.BossesBeaten), (after.climbed, after.banked, after.bosses));
            Assert.AreEqual(run.Height >= _tuning.floorMeters ? 2 : 1, after.goodRuns);
            Assert.AreEqual((100, 50, 2, 0), (before.climbed, before.banked, before.bosses, before.avatars.Count));
        }

        [Test]
        public void SpendingTakesNoProgressAway()
        {
            var save = new PlayerSave { coins = 300, bestHeight = 200, banked = 300 };
            PlayerSave poorer = save.With(LanternKind.Fan, _tuning);
            Assert.AreEqual((50, 300), (poorer.coins, poorer.banked));
        }

        [Test]
        public void ASaveFromBeforeTheAvatarsGetsCreditOnce()
        {
            var old = new PlayerSave { version = 1, coins = 50, bestHeight = 1700, runs = 20, bought = { LanternKind.Fan, LanternKind.Firework }, upgrades = { 1, 0, 3 } };
            PlayerSave save = old.CaughtUp(_tuning);
            const int spent = 250 + 600 + 60 + 150 + 420 + 1200; // what they cost then
            Assert.AreEqual((1700, 50 + spent, 1, 1), (save.climbed, save.banked, save.bosses, save.goodRuns));
            Assert.AreEqual(AvatarKind.Cook, save.NewAvatar, "he passed a boss");

            save.version = SaveFile.Version;
            save.coins += 1000;
            Assert.AreEqual(50 + spent, save.CaughtUp(_tuning).banked);
        }

        [Test]
        public void HigherGoalsTakeNothingAwayFromAPlayerWhoHasIt()
        {
            var old = new PlayerSave
            {
                version = SaveFile.Version, bestHeight = 1700, bosses = 25, banked = 30000, goodRuns = 10, upgrades = { 4, 5, 3, 4, 4, 4, 5, 1 }, earned = { UpgradeKind.LongArm },
                bought = { LanternKind.Fan, LanternKind.Firework }, avatars = { AvatarKind.Cook, AvatarKind.Clockmaker, AvatarKind.Knight, AvatarKind.Moonkeeper }
            };
            PlayerSave save = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(old)).CaughtUp(_tuning);
            foreach (AvatarKind kind in old.avatars) Assert.IsTrue(save.Has(kind), $"{kind}");
            foreach (UpgradeKind kind in Upgrades.All) Assert.IsTrue(save.IsFull(kind, _tuning), $"{kind}");
            Assert.IsTrue(save.IsOpen(UpgradeKind.LongArm, _tuning) && save.Owns(LanternKind.Firework));
        }

        [Test]
        public void NewOnesAreShownOneAfterTheOther()
        {
            PlayerSave save = With(AvatarKind.Knight, _tuning.avatarNeeds[(int)AvatarKind.Knight]).CaughtUp(_tuning);
            Assert.AreEqual(AvatarKind.Cook, save.NewAvatar);
            save = save.WithAvatarShown();
            Assert.AreEqual(AvatarKind.Knight, save.NewAvatar);
            Assert.IsNull(save.WithAvatarShown().NewAvatar);
        }

        [Test]
        public void EveryWordFitsThePanelAndTheFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Interface/ui_font_capitals.fontsettings");
            foreach (AvatarKind kind in Avatars.All)
                foreach ((string words, int size) in new[] { (AvatarWords.Name(kind), 2), (AvatarWords.Line(kind), 1), (AvatarWords.Task(kind, _tuning), 1) })
                {
                    int width = 0;
                    foreach (char c in words)
                    {
                        Assert.IsTrue(font.GetCharacterInfo(c, out CharacterInfo glyph) || c == ' ', $"no '{c}' in the font");
                        width += glyph.advance * size;
                    }
                    Assert.LessOrEqual(width, 158, words);
                }
        }
    }
}
