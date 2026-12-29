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
            foreach (SoundId warning in new[] { SoundId.WarningSoup, SoundId.WarningArm, SoundId.WarningBoil }) Assert.AreEqual(160, Rank(warning));
            Assert.AreEqual(150, Rank(SoundId.HookHit), "below every warning");
            Assert.AreEqual(110, Rank(SoundId.Coin));
            foreach (SoundId quiet in new[] { SoundId.Spark, SoundId.Step })
            {
                Assert.That(Rank(quiet), Is.InRange(60, 100));
                Assert.That(set.sounds[(int)quiet].randomPitch, Is.InRange(0.04f, 0.12f));
            }
        }

        [Test]
        public void TheFourKitchensLayersAreEquallyLongAndStartOnTheSameSample()
        {
            AudioClip[] layers = Set.kitchens;
            Assert.AreEqual(4, layers.Length);
            Assert.AreEqual(1, layers.Select(l => l.samples).Distinct().Count(), "or they drift apart at the first loop");
            Assert.AreEqual(1, layers.Select(l => l.frequency).Distinct().Count());
            Assert.AreEqual(16 * 4 * 60f / 124f, layers[0].length, 0.001f, "16 bars at 124 beats per minute");
            foreach (AudioClip layer in layers) Assert.AreEqual(AudioClipLoadType.CompressedInMemory, layer.loadType, "a streamed layer starts late");
            Assert.AreEqual(16 * 4 * 60f / 96f, Set.menu.length, 0.001f);
            Assert.AreEqual(16 * 4 * 60f / 150f, Set.boss.length, 0.001f);
        }

        [Test]
        public void EveryAudioFileIsInTheCredits()
        {
            string credits = File.ReadAllText(Folder + "/AUDIO_CREDITS.md");
            string[] files = Directory.GetFiles(Folder, "*.*", SearchOption.AllDirectories).Where(f => f.EndsWith(".ogg") || f.EndsWith(".wav")).ToArray();
            Assert.AreEqual(19, files.Length);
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
