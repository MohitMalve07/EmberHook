using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EmberHook.Tests
{
    public class SaveFileTests
    {
        private string _realFolder, _realRuns, _realLanterns;

        [SetUp]
        public void UseAnEmptyFolder()
        {
            _realFolder = SaveFile.Folder;
            _realRuns = ToyGame.RunsKey;
            _realLanterns = FallenLanterns.Key;
            SaveFile.Folder = Path.Combine(Application.temporaryCachePath, "test_save");
            ToyGame.RunsKey = "test_runs_finished";
            FallenLanterns.Key = "test_fallen_lanterns";
            Forget();
            Directory.CreateDirectory(SaveFile.Folder);
        }

        [TearDown]
        public void BackToTheRealOne()
        {
            Forget();
            SaveFile.Folder = _realFolder;
            ToyGame.RunsKey = _realRuns;
            FallenLanterns.Key = _realLanterns;
        }

        private static void Forget()
        {
            if (Directory.Exists(SaveFile.Folder)) Directory.Delete(SaveFile.Folder, true);
            PlayerPrefs.DeleteKey(ToyGame.RunsKey);
            PlayerPrefs.DeleteKey(FallenLanterns.Key);
        }

        private static void WriteCoins(params int[] coins)
        {
            foreach (int amount in coins) Assert.IsTrue(SaveFile.Write(new PlayerSave { coins = amount }));
        }

        [Test]
        public void EverythingComesBack()
        {
            SaveFile.Write(new PlayerSave { coins = 1234, bestHeight = 1650, runs = 17, lanterns = { new FallenLantern { height = 321, bonus = 12, runsLeft = 2 } } });
            PlayerSave back = SaveFile.Load();
            Assert.AreEqual((SaveFile.Version, 1234, 1650, 17), (back.version, back.coins, back.bestHeight, back.runs));
            FallenLantern lantern = back.lanterns.Single();
            Assert.AreEqual((321, 12, 2), (lantern.height, lantern.bonus, lantern.runsLeft));
        }

        [Test]
        public void TheNewestOfManyWritesLoads()
        {
            for (int i = 1; i <= 5; i++)
            {
                WriteCoins(i);
                Assert.AreEqual(i, SaveFile.Load().coins);
            }
        }

        [TestCase("")]
        [TestCase("no checksum")]
        [TestCase("half")]
        [TestCase("one digit")]
        public void ADamagedCopyFallsBackToTheOneBeforeAndLeavesItAlone(string damage)
        {
            WriteCoins(100, 200, 300); // the last one is in the first file
            string path = SaveFile.PathOf(0), good = File.ReadAllText(path);
            File.WriteAllText(path, damage switch
            {
                "half" => good.Substring(0, good.Length / 2),
                "one digit" => good.Replace("300", "900"),
                _ => damage
            });
            Assert.AreEqual(200, SaveFile.Load().coins);

            string kept = File.ReadAllText(SaveFile.PathOf(1));
            WriteCoins(250);
            Assert.AreEqual(kept, File.ReadAllText(SaveFile.PathOf(1)), "the only good copy stays until the new one is done");
            Assert.AreEqual(250, SaveFile.Load().coins);
        }

        [Test]
        public void TwoDamagedCopiesStartFreshAndCanBeWrittenAgain()
        {
            WriteCoins(100, 200);
            for (int slot = 0; slot < 2; slot++) File.WriteAllText(SaveFile.PathOf(slot), "x\n{");
            Assert.AreEqual(0, SaveFile.Load().coins);
            WriteCoins(5);
            Assert.AreEqual(5, SaveFile.Load().coins);
        }

        [Test]
        public void ASaveWithMissingOrUnknownFieldsStillLoads()
        {
            const string json = "{\"version\":1,\"number\":3,\"coins\":70,\"hats\":4}";
            File.WriteAllText(SaveFile.PathOf(0), Hash128.Compute(json) + "\n" + json);
            PlayerSave save = SaveFile.Load();
            Assert.AreEqual((70, 0), (save.coins, save.runs));
            Assert.IsEmpty(save.lanterns);
            Assert.AreEqual(LanternKind.Tallow, save.Carried);
            Assert.AreEqual(4, save.NotOwned().Count, "a save from before the lanterns");
            Assert.AreEqual((0, false), (save.Level(UpgradeKind.WarmStart, TestTuning.Load()), save.IsOpen(UpgradeKind.WarmStart, TestTuning.Load())));
        }

        [Test]
        public void ALanternNeedsItsHeightAndItsPriceAndIsPaidOnce()
        {
            ClimbTuning tuning = TestTuning.Load();
            var poor = new PlayerSave { coins = 249, bestHeight = 5000 };
            Assert.IsNull(poor.With(LanternKind.Fan, tuning));
            Assert.IsNull(new PlayerSave { coins = 9999, bestHeight = 199 }.With(LanternKind.Fan, tuning));

            var before = new PlayerSave { coins = 300, bestHeight = 200, windows = { 0 } }; // its window is paid already
            PlayerSave bought = before.With(LanternKind.Fan, tuning);
            Assert.AreEqual((50, LanternKind.Fan), (bought.coins, bought.Carried));
            Assert.AreEqual((300, false), (before.coins, before.Owns(LanternKind.Fan)), "the save from before stays as it was");
            Assert.AreEqual((50, LanternKind.Tallow), (bought.With(LanternKind.Tallow, tuning).coins, bought.With(LanternKind.Tallow, tuning).Carried));
            Assert.AreEqual(50, bought.With(LanternKind.Tallow, tuning).With(LanternKind.Fan, tuning).coins, "his already");

            SaveFile.Write(bought.After(new ClimbRun(4, tuning), tuning));
            PlayerSave back = SaveFile.Load();
            Assert.AreEqual((50, LanternKind.Fan, 3), (back.coins, back.Carried, back.NotOwned().Count), "a run keeps what he bought");
            Assert.AreEqual(LanternKind.Tallow, new PlayerSave { picked = (LanternKind)9 }.Carried, "from a newer version");
        }

        [Test]
        public void ProgressFromBeforeTheSaveFileIsTakenOverOnce()
        {
            PlayerPrefs.SetInt(ToyGame.RunsKey, 12);
            PlayerPrefs.SetString(FallenLanterns.Key, "{\"lanterns\":[{\"height\":640,\"bonus\":9,\"runsLeft\":1}]}");
            PlayerSave save = SaveFile.Load();
            Assert.AreEqual((12, 640), (save.runs, save.lanterns.Single().height));
            Assert.IsFalse(File.Exists(SaveFile.PathOf(0)), "loading writes nothing");

            SaveFile.Write(new PlayerSave { runs = 13 });
            Assert.AreEqual(13, SaveFile.Load().runs);
            Assert.IsEmpty(SaveFile.Load().lanterns);

            Directory.Delete(SaveFile.Folder, true);
            PlayerPrefs.SetString(FallenLanterns.Key, "not json");
            Assert.IsEmpty(SaveFile.Load().lanterns);
        }

        [Test]
        public void ADeviceThatRefusesToWriteIsSurvived()
        {
            SaveFile.Folder = Path.Combine(SaveFile.Folder, "missing");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Progress not saved"));
            Assert.IsFalse(SaveFile.Write(new PlayerSave { coins = 1 }));
            Assert.AreEqual(0, SaveFile.Load().coins);
        }

        [Test]
        public void ARunIsAddedOnceHoweverOftenItIsSaved()
        {
            ClimbTuning tuning = TestTuning.Load();
            var before = new PlayerSave { coins = 50, bestHeight = 5, runs = 3 };
            var run = new ClimbRun(4, tuning);
            run.Pot.Bank(40);
            PlayerSave paused = before.After(run, tuning);
            Assert.AreEqual((90, 4, 1), (paused.coins, paused.runs, paused.lanterns.Count));
            run.Pot.Bank(20);
            PlayerSave ended = before.After(run, tuning);
            Assert.AreEqual((110, 5, 4, 1), (ended.coins, ended.bestHeight, ended.runs, ended.lanterns.Count));
            Assert.AreEqual((170, 5), (ended.After(run, tuning).coins, ended.After(run, tuning).runs), "the next run counts on top");
        }
    }
}
