using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EmberHook.Tests
{
    public class GoalTests
    {
        private const int Day = 20817;
        private ClimbTuning _tuning;

        [SetUp]
        public void Load() => _tuning = TestTuning.Load();

        private ClimbRun Climb(uint seed, float seconds = 40f) => new ClimbBot(_tuning).Play(seed, seconds);

        private static string State(PlayerSave save) => JsonUtility.ToJson(save);

        // Windows.

        [Test]
        public void TheTowerHasFortyDifferentGoalsForFourFloorsOfTen()
        {
            Assert.AreEqual(40, Windows.All.Count);
            Assert.AreEqual(40, Windows.All.Distinct().Count());
            Assert.AreEqual(4, _tuning.windowCoins.Length);
            Assert.IsTrue(Windows.All.All(w => w.needs > 0));
            foreach (IGrouping<Feat, int> feat in Windows.All.GroupBy(w => w.feat, w => w.needs))
                CollectionAssert.IsOrdered(feat, $"{feat.Key} asks more on a higher floor");
        }

        [Test]
        public void EachWindowLightsExactlyWhenItsGoalIsReachedAndPaysOnce()
        {
            for (int i = 0; i < Windows.All.Count; i++)
            {
                (Feat feat, int needs) = Windows.All[i];
                Assert.IsFalse(With(feat, needs - 1).CaughtUp(_tuning).windows.Contains(i), Windows.Words(i));
                PlayerSave lit = With(feat, needs).CaughtUp(_tuning);
                Assert.IsTrue(lit.windows.Contains(i), Windows.Words(i));
                Assert.AreEqual(lit.windows.Sum(w => Windows.Coins(w, _tuning)), lit.coins);
                Assert.AreEqual(State(lit), State(lit.CaughtUp(_tuning)), "never twice");
            }
        }

        private static PlayerSave With(Feat feat, int amount)
        {
            var save = new PlayerSave { version = SaveFile.Version };
            switch (feat)
            {
                case Feat.Height: save.bestHeight = amount; break;
                case Feat.Climbed: save.climbed = amount; break;
                case Feat.Banked: save.banked = amount; break;
                case Feat.BossesInAll: save.bosses = amount; break;
                case Feat.Tasks: save.tasksDone = amount; break;
                default:
                    save.feats.AddRange(Enumerable.Repeat(0, (int)feat));
                    save.feats.Add(amount);
                    break;
            }
            Assert.AreEqual(amount, save.Done(feat));
            return save;
        }

        [Test]
        public void ARunCountsOnceHoweverOftenItIsSaved()
        {
            PlayerSave before = new PlayerSave { version = SaveFile.Version }.ForDay(Day, _tuning);
            string untouched = State(before);
            ClimbRun run = Climb(3);
            PlayerSave after = before.After(run, _tuning);
            Assert.AreEqual(State(after), State(before.After(run, _tuning)));
            Assert.AreEqual(untouched, State(before), "the save from before stays as it was");
            Assert.IsNotEmpty(after.windows, "the first runs light the first windows");

            PlayerSave twice = after.After(run, _tuning);
            Assert.AreEqual(2 * run.Stats.SparkKills, twice.Done(Feat.SparkedInAll), "all runs together");
            Assert.AreEqual(run.Hero.LongestChain, twice.Done(Feat.Chain), "the best run");
        }

        [Test]
        public void EveryCoinIsPaidByTheRunAWindowOrATask()
        {
            PlayerSave save = new PlayerSave { version = SaveFile.Version }.ForDay(Day, _tuning);
            for (uint seed = 1; seed <= 6; seed++)
            {
                ClimbRun run = Climb(seed, 25f);
                PlayerSave next = save.After(run, _tuning);
                int windows = next.windows.Skip(save.windows.Count).Sum(w => Windows.Coins(w, _tuning));
                int tasks = next.tasks.Where((t, i) => t.Finished && !save.tasks[i].Finished).Sum(t => t.coins);
                Assert.AreEqual(run.Pot.Banked + windows + tasks, next.coins - save.coins);
                Assert.AreEqual(run.Pot.Banked, next.banked - save.banked, "only what he banked himself counts for avatars");
                save = next;
            }
            Assert.IsNotEmpty(save.windows);
        }

        // Daily tasks.

        [Test]
        public void EachDayHasThreeDifferentTasksThatPayWhatTheGddAllows()
        {
            var seen = new HashSet<Feat>();
            foreach (int best in new[] { 0, 699, 700, 1600, 5000 })
                for (int day = Day; day < Day + 200; day++)
                {
                    List<DailyTask> tasks = DailyTasks.Of(day, best, _tuning);
                    Assert.AreEqual(3, tasks.Select(t => t.feat).Distinct().Count());
                    Assert.IsTrue(tasks.All(t => t.needs > 0 && t.done == 0));
                    Assert.AreEqual(300, tasks.Sum(t => t.coins));
                    CollectionAssert.AreEqual(tasks, DailyTasks.Of(day, best, _tuning), "the day alone decides");
                    if (best < 700) Assert.IsFalse(tasks.Exists(t => t.feat == Feat.BossesInAll), "he never saw one");
                    seen.UnionWith(tasks.Select(t => t.feat));
                }
            Assert.Greater(seen.Count, 8, "not the same few every day");
        }

        [Test]
        public void NewTasksComeWithANewDayAndNeverByTurningTheClockBack()
        {
            PlayerSave today = new PlayerSave().ForDay(Day, _tuning);
            Assert.AreSame(today, today.ForDay(Day, _tuning));
            Assert.AreSame(today, today.ForDay(Day - 1, _tuning), "a flight west");
            PlayerSave tomorrow = today.ForDay(Day + 1, _tuning);
            Assert.AreEqual((Day + 1, 3), (tomorrow.taskDay, tomorrow.tasks.Count));
            Assert.AreSame(tomorrow, tomorrow.ForDay(Day, _tuning), "the clock turned back to roll again");
            Assert.AreEqual(Day, new PlayerSave { taskDay = Day + 400 }.ForDay(Day, _tuning).taskDay, "the clock was wrong before");
        }

        [Test]
        public void ATaskPaysOnceWhenItIsDoneAndCountsForItsWindow()
        {
            var save = new PlayerSave { version = SaveFile.Version, taskDay = Day, tasks = { new DailyTask { feat = Feat.SparkedInAll, needs = 1, coins = 60 }, new DailyTask { feat = Feat.Chain, needs = 9999, coins = 150 } } };
            ClimbRun run = Climb(3);
            Assert.Greater(run.Stats.SparkKills, 0);
            PlayerSave after = save.After(run, _tuning);
            Assert.AreEqual((1, true, false), (after.tasksDone, after.tasks[0].Finished, after.tasks[1].Finished));
            Assert.AreEqual(run.Hero.LongestChain, after.tasks[1].done);
            Assert.AreEqual(1, after.After(run, _tuning).tasksDone);
            Assert.AreEqual(0, save.tasks[0].done, "the save from before stays as it was");
        }

        // What the results say.

        [Test]
        public void TheResultsNameEverythingThatIsNew()
        {
            ClimbRun run = Climb(3);
            PlayerSave before = new PlayerSave { version = SaveFile.Version, runs = 4, bestHeight = run.Height - 1, tasks = { new DailyTask { feat = Feat.SparkedInAll, needs = 1, coins = 60 } } }.CaughtUp(_tuning);
            PlayerSave after = before.After(run, _tuning);
            var news = new RunNews(before, after, _tuning);
            Assert.IsTrue(news.NewBest);
            Assert.AreEqual(run.Height, news.Best);
            Assert.AreEqual(1, news.Lines.Count(l => l.kind == NewsKind.Task));
            Assert.AreEqual(after.windows.Count - before.windows.Count, news.Lines.Count(l => l.kind == NewsKind.Window));
            Assert.AreEqual(after.earned.Count, news.Lines.Count(l => l.kind == NewsKind.Upgrade));

            Assert.IsFalse(new RunNews(new PlayerSave(), new PlayerSave().After(run, _tuning), _tuning).NewBest, "nothing to beat on the first run");
            Assert.IsEmpty(new RunNews(after, after, _tuning).Lines);
        }

        [Test]
        public void ANearMissComesFirstThenWhatHeCanBuyThenTheNearest()
        {
            var run = new ClimbRun(4, _tuning); // still on the ground: 300 m to the first wicks
            PlayerSave Rich(int coins, int best = 0) => new() { version = SaveFile.Version, runs = 9, coins = coins, bestHeight = best };

            NextAim near = NextAim.For(run, Rich(0, 60), Rich(0, 60), _tuning);
            Assert.IsTrue(near.Close);
            StringAssert.Contains("60 M", near.Words);

            NextAim buy = NextAim.For(run, Rich(59, 400), Rich(60, 400), _tuning);
            Assert.AreEqual((GameScreen.Upgrades, "COIN MAGNET"), (buy.Shop.Value, buy.Words));

            PlayerSave saving = Rich(55, 400);
            NextAim next = NextAim.For(run, saving, saving, _tuning);
            Assert.IsNull(next.Shop);
            Assert.AreEqual((false, "55/60"), (next.Close, next.Count));

            NextAim old = NextAim.For(run, Rich(5000, 400), Rich(5000, 400), _tuning);
            Assert.IsNull(old.Shop, "what he could buy all along is no news");
        }

        [Test]
        public void ABossHeNeverTouchedIsNoNearMiss()
        {
            ClimbTuning tuning = TestTuning.WithFirst("The Kitchens", 0);
            tuning.bossMeters = 60f;
            bool AtTheDoor(ClimbRun r) => r.Fight == null && r.Tower.Boss is { Beaten: false } boss && r.Height >= Mathf.RoundToInt(boss.Bottom * tuning.metersPerUnit);
            ClimbRun run = null;
            for (uint seed = 1; seed < 40 && (run == null || !AtTheDoor(run)); seed++) run = new ClimbBot(tuning).Play(seed, 30f, AtTheDoor);
            Assert.IsTrue(AtTheDoor(run), "no bot came to the door");

            PlayerSave Rich(int coins) => new() { version = SaveFile.Version, runs = 9, coins = coins, bestHeight = 900 };
            NextAim aim = NextAim.For(run, Rich(59), Rich(60), tuning);
            Assert.AreEqual((false, GameScreen.Upgrades), (aim.Close, aim.Shop.Value));
        }

        [Test]
        public void EveryWordFitsItsPlaceAndTheFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Interface/ui_font_capitals.fontsettings");
            void Fits(string words, int most)
            {
                int width = 0;
                foreach (char c in words)
                {
                    Assert.IsTrue(font.GetCharacterInfo(c, out CharacterInfo glyph) || c == ' ', $"no '{c}' in the font");
                    width += glyph.advance;
                }
                Assert.LessOrEqual(width, most, words);
            }

            foreach (Wick wick in System.Enum.GetValues(typeof(Wick)))
            {
                string[] lines = WickWords.Effect(wick, _tuning).Split('\n');
                Assert.LessOrEqual(lines.Length, 3, "a few lines under the name");
                foreach (string line in lines.Concat(WickWords.Name(wick).Split(' '))) Fits(line, 42); // a lane, and a gap to the next
            }
            foreach (Fusion fusion in System.Enum.GetValues(typeof(Fusion)))
                if (fusion != Fusion.None) Fits(WickWords.Name(fusion) + "!", 73); // drawn at twice the size, with a picture on its left
            CollectionAssert.AllItemsAreUnique(Enumerable.Range(0, Windows.All.Count).Select(Windows.Words), "one run, or all runs together");
            for (int i = 0; i < Windows.All.Count; i++)
            {
                Fits(Windows.Words(i), 144); // the panel of the next goal
                Fits($"+{Windows.Coins(i, _tuning)}  {Windows.Words(i)}", 162); // the news over the results
            }
            foreach (HowToPage page in System.Enum.GetValues(typeof(HowToPage)))
            {
                string[] lines = HowToWords.Lines(page, _tuning);
                Assert.That(lines.Length, Is.InRange(3, HowToWords.Rows));
                foreach (string line in lines) Fits(line, 130);
            }
            foreach (LanternKind kind in System.Enum.GetValues(typeof(LanternKind)))
            {
                Fits(LanternWords.Mastery(kind), 90);
                Fits("FOR SALE: " + LanternWords.Mastery(kind), 162);
            }
            foreach (int foes in _tuning.masteryFoes) Fits(LanternWords.MasteryTask(foes), 74); // before its pips
            Fits(LanternWords.MasteryEffect(_tuning), 74);
            foreach (int best in new[] { 0, 700, 1600 })
                for (int day = Day; day < Day + 200; day++)
                    foreach (DailyTask task in DailyTasks.Of(day, best, _tuning))
                    {
                        Fits(task.Words, 134); // beside its coins
                        Fits($"+{task.coins}  {task.Words}", 162);
                    }
        }
    }
}
