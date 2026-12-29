using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EmberHook.Tests
{
    /// <summary>The Art Bible's rules for sound, and the files behind them.</summary>
    public class SoundTests
    {
        private const string Folder = "Assets/Audio";
        private static SoundSet Set => AssetDatabase.LoadAssetAtPath<SoundSet>("Assets/Data/SoundSet.asset");

        [TestCase(1, 1f)] [TestCase(2, 1.09f)] [TestCase(5, 1.36f)] [TestCase(6, 1.4f)] [TestCase(40, 1.4f)]
        public void EachHookSoundsHigherUpTo40Percent(int chain, float pitch) =>
            Assert.AreEqual(pitch, SoundRules.HookPitch(chain), 0.001f);

        [TestCase(0, 1f)] [TestCase(1, 1.06f)] [TestCase(6, 1.36f)] [TestCase(30, 1.36f)]
        public void AStreakOfCoinsRisesUpTo36Percent(int streak, float pitch) =>
            Assert.AreEqual(pitch, SoundRules.CoinPitch(streak), 0.001f);

        [Test]
        public void TheFifthSoundIsTheFirstQuieterOne()
        {
            for (int playing = 0; playing < 4; playing++) Assert.AreEqual(1f, SoundRules.Softened(playing));
            Assert.Less(SoundRules.Softened(4), 1f);
            for (int playing = 5; playing < 16; playing++) Assert.LessOrEqual(SoundRules.Softened(playing), SoundRules.Softened(playing - 1));
            Assert.AreEqual(0.55f, SoundRules.Softened(15), 0.001f);
        }

        [Test]
        public void TheGrowlGrowsAsTheBlazeComesCloser()
        {
            Assert.AreEqual(0f, SoundRules.Growl(8f));
            Assert.Greater(SoundRules.Growl(2f), SoundRules.Growl(4f));
            Assert.AreEqual(1f, SoundRules.Growl(0.5f));
        }

        [Test]
        public void EverySoundIsInItsPlaceWithTheRankOfTheArtBible()
        {
            SoundSet set = Set;
            var ids = (SoundId[])Enum.GetValues(typeof(SoundId));
            CollectionAssert.AreEqual(ids, set.sounds.Select(s => s.id));
            Assert.IsTrue(set.sounds.All(s => s.clip != null && s.most > 0 && s.loudness > 0f));
            int Rank(SoundId id) => set.sounds[(int)id].rank;
            foreach (SoundId loud in new[] { SoundId.Hurt, SoundId.LastFlameOut, SoundId.BossBeaten })
            {
                Assert.That(Rank(loud), Is.InRange(200, 250));
                Assert.Greater(set.sounds[(int)loud].duck, 0f, "it pushes the music back");
            }
            Assert.AreEqual(180, Rank(SoundId.Brazier));
            SoundId[] warnings = ids.Where(id => id.ToString().StartsWith("Warning")).ToArray();
            Assert.AreEqual(3 * Enum.GetValues(typeof(BossKind)).Length + 3, warnings.Length, "three for each boss and one for each enemy that warns");
            foreach (SoundId warning in warnings) Assert.AreEqual(160, Rank(warning));
            Assert.AreEqual(warnings.Length, warnings.Select(w => set.sounds[(int)w].clip).Distinct().Count(), "each has its own sound");
            Assert.AreEqual(150, Rank(SoundId.HookHit), "below every warning");
            Assert.AreEqual(110, Rank(SoundId.Coin));
            Assert.AreEqual(Enum.GetValues(typeof(Fusion)).Length, 1 + ids.Count(id => id.ToString().StartsWith("Fusion")), "one for each, and none for None");
            Assert.AreEqual(SoundId.FusionLighthouse, SoundId.FusionLightning + (int)Fusion.Lighthouse - 1);
            foreach (SoundId fusion in ids.Where(id => id.ToString().StartsWith("Fusion"))) Assert.That(Rank(fusion), Is.InRange(111, 149), "between coins and hooks");
            foreach (SoundId quiet in new[] { SoundId.Spark, SoundId.Step })
            {
                Assert.That(Rank(quiet), Is.InRange(60, 100));
                Assert.That(set.sounds[(int)quiet].randomPitch, Is.InRange(0.04f, 0.12f));
            }
        }

        [TestCase(BossKind.Stockpot, SoundId.WarningSoup)]
        [TestCase(BossKind.Overdue, SoundId.WarningPages)]
        [TestCase(BossKind.Regulator, SoundId.WarningWeights)]
        public void TheWarningsOfABossStandTogetherInItsPlace(BossKind boss, SoundId first) =>
            Assert.AreEqual(first, SoundId.WarningSoup + 3 * (int)boss);

        [TestCase("The Kitchens", 124f)]
        [TestCase("The Library", 118f)]
        [TestCase("The Clockwork", 132f)]
        public void TheFourLayersOfAFloorAreEquallyLongAndStartOnTheSameSample(string floor, float tempo)
        {
            SoundSet.FloorSongs songs = Set.floors[Set.IndexOf(floor)];
            AudioClip[] layers = songs.layers;
            Assert.AreEqual(4, layers.Length);
            Assert.AreEqual(1, layers.Select(l => l.samples).Distinct().Count(), "or they drift apart at the first loop");
            Assert.AreEqual(1, layers.Select(l => l.frequency).Distinct().Count());
            Assert.AreEqual(16 * 4 * 60f / tempo, layers[0].length, 0.001f, "16 bars");
            foreach (AudioClip layer in layers) Assert.AreEqual(AudioClipLoadType.CompressedInMemory, layer.loadType, "a streamed layer starts late");
            Assert.AreEqual(16 * 4 * 60f / 150f, songs.boss.length, 0.001f);
        }

        [Test]
        public void EveryFloorHasItsOwnSongs()
        {
            SoundSet set = Set;
            foreach (Floor floor in TestTuning.Load().rooms.floors) Assert.DoesNotThrow(() => set.IndexOf(floor.name));
            AudioClip[] all = set.floors.SelectMany(f => f.layers.Append(f.boss)).Append(set.menu).ToArray();
            Assert.AreEqual(all.Length, all.Distinct().Count());
            Assert.AreEqual(16 * 4 * 60f / 96f, set.menu.length, 0.001f);
        }

        [Test]
        public void EveryAudioFileIsInTheCredits()
        {
            string credits = File.ReadAllText(Folder + "/AUDIO_CREDITS.md");
            string[] files = Directory.GetFiles(Folder, "*.*", SearchOption.AllDirectories).Where(f => f.EndsWith(".ogg") || f.EndsWith(".wav")).ToArray();
            Assert.AreEqual(42, files.Length);
            foreach (string file in files) StringAssert.Contains($"/{Path.GetFileName(file)}` |", credits);
            foreach (string source in Directory.GetFiles("Tools/audio_pipeline/sources"))
                StringAssert.Contains($"| `{Path.GetFileNameWithoutExtension(source)}` |", credits);
        }

        [Test]
        public void TheLimiterStopsLoudSoundAndLeavesQuietSoundAlone()
        {
            var limiter = new GameObject().AddComponent<MasterLimiter>();
            float[] quiet = { 0.5f, -0.4f, 0.3f, 0.2f };
            limiter.Process(quiet, 2);
            CollectionAssert.AreEqual(new[] { 0.5f, -0.4f, 0.3f, 0.2f }, quiet);
            float[] loud = { 2f, -1f, 0.5f, 3f };
            limiter.Process(loud, 2);
            Assert.LessOrEqual(loud.Max(Mathf.Abs), MasterLimiter.Ceiling + 0.0001f);
            Assert.AreEqual(-2f, loud[0] / loud[1], 0.001f, "both sides keep their balance");
            UnityEngine.Object.DestroyImmediate(limiter.gameObject);
        }
    }
}
