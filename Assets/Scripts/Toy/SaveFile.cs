using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EmberHook
{
    /// <summary>What the player keeps between runs. A field that an older save lacks loads with its default.</summary>
    [Serializable]
    public sealed class PlayerSave
    {
        public int version;
        /// <summary>Goes up with each write, so the newest copy is known.</summary>
        public int number;
        public int coins;
        public int bestHeight;
        public int runs;
        public List<FallenLantern> lanterns = new();
        /// <summary>The lanterns he bought. The Tallow is everyone's and not listed.</summary>
        public List<LanternKind> bought = new();
        /// <summary>The lantern he picked. Ask Carried instead.</summary>
        public LanternKind picked;

        /// <summary>Levels in the order of the UpgradeKind enum. It may be shorter than the enum. Ask Level instead.</summary>
        public List<int> upgrades = new();
        /// <summary>The upgrades he earned the right to buy.</summary>
        public List<UpgradeKind> earned = new();

        /// <summary>Foes that each lantern of his defeated. In the order of the LanternKind enum, and it may be shorter. Ask Sparked instead.</summary>
        public List<int> sparked = new();
        /// <summary>Steps of mastery, in the same order. Ask Mastery instead.</summary>
        public List<int> mastery = new();

        // All his runs together. None of these ever goes down.
        /// <summary>In meters.</summary>
        public int climbed;
        /// <summary>Coins that runs brought home. The coins he has go down when he buys something.</summary>
        public int banked;
        public int bosses;
        /// <summary>Runs that passed the first floor.</summary>
        public int goodRuns;
        /// <summary>The avatars he earned, oldest first. The Lamplighter is everyone's and not listed.</summary>
        public List<AvatarKind> avatars = new();
        /// <summary>How many of them he was shown. The phone may close the game before he sees a new one.</summary>
        public int avatarsShown;
        /// <summary>The avatar he picked. Ask Worn instead.</summary>
        public AvatarKind avatar;

        /// <summary>Lent for the next run by an ad. The Tallow means none.</summary>
        public LanternKind loan;
        /// <summary>Burns from the start of the next run. A list, because the first wick has the number 0.</summary>
        public List<Wick> firstWicks = new();
        /// <summary>The day the ads below were counted on, in days since 1970.</summary>
        public int adDay;
        /// <summary>In the order of the AdPlace enum. It may be shorter than the enum. Ask AdsUsed instead.</summary>
        public List<int> adCounts = new();
        /// <summary>The Lamplighter Pass: every ad reward at once, within the same limits.</summary>
        // shortcut: nothing sells it yet, and a hand can write it in the file. Ask the store for the purchase when there is one
        public bool pass;

        /// <summary>In the order of the Feat enum, and it may be shorter. Ask Done instead.</summary>
        public List<int> feats = new();
        /// <summary>The windows he lit, oldest first. Each is a place in Windows.All.</summary>
        public List<int> windows = new();
        /// <summary>How many of them he saw light up.</summary>
        public int windowsShown;
        /// <summary>The day of the tasks below, in days since 1970.</summary>
        public int taskDay;
        public List<DailyTask> tasks = new();
        /// <summary>Of all days.</summary>
        public int tasksDone;

        public LanternKind Carried => Owns(picked) ? picked : LanternKind.Tallow;

        public AvatarKind Worn => Has(avatar) ? avatar : AvatarKind.Lamplighter;

        public bool Has(AvatarKind kind) => kind == AvatarKind.Lamplighter || avatars.Contains(kind);

        /// <summary>The next one to show him, or null.</summary>
        public AvatarKind? NewAvatar => avatarsShown < avatars.Count ? avatars[avatarsShown] : null;

        /// <summary>How much of it he ever did. The best run, or all of them together.</summary>
        public int Done(Feat feat) => feat switch
        {
            // Counted since before there were windows.
            Feat.Height => bestHeight,
            Feat.Climbed => climbed,
            Feat.Banked => banked,
            Feat.BossesInAll => bosses,
            Feat.Tasks => tasksDone,
            _ => (int)feat < feats.Count ? feats[(int)feat] : 0
        };

        public bool Owns(LanternKind kind) => kind == LanternKind.Tallow || bought.Contains(kind);

        public bool CanBuy(LanternKind kind, ClimbTuning tuning) =>
            !Owns(kind) && bestHeight >= tuning.lanterns[(int)kind].unlockMeters && coins >= tuning.lanterns[(int)kind].price;

        public int Sparked(LanternKind kind) => (int)kind < sparked.Count ? sparked[(int)kind] : 0;

        public int Mastery(LanternKind kind, ClimbTuning tuning) => (int)kind < mastery.Count ? Mathf.Clamp(mastery[(int)kind], 0, tuning.masteryPrices.Length) : 0;

        public bool IsMastered(LanternKind kind, ClimbTuning tuning) => Mastery(kind, tuning) == tuning.masteryPrices.Length;

        /// <summary>He used it enough for the next step, and may pay for it.</summary>
        public bool IsMasteryOpen(LanternKind kind, ClimbTuning tuning) =>
            Owns(kind) && !IsMastered(kind, tuning) && Sparked(kind) >= tuning.masteryFoes[Mastery(kind, tuning)];

        public bool CanMaster(LanternKind kind, ClimbTuning tuning) => IsMasteryOpen(kind, tuning) && coins >= tuning.masteryPrices[Mastery(kind, tuning)];

        /// <summary>What the next run starts with.</summary>
        public LanternKind NextLantern => loan != LanternKind.Tallow ? loan : Carried;

        /// <summary>What rooms and ads may lend him.</summary>
        public List<LanternKind> NotOwned()
        {
            var kinds = new List<LanternKind>((LanternKind[])Enum.GetValues(typeof(LanternKind)));
            kinds.RemoveAll(kind => Owns(kind) || kind == loan);
            return kinds;
        }

        public int Level(UpgradeKind kind, ClimbTuning tuning) =>
            (int)kind < upgrades.Count ? Mathf.Clamp(upgrades[(int)kind], 0, tuning.upgrades[(int)kind].prices.Length) : 0;

        public bool IsOpen(UpgradeKind kind, ClimbTuning tuning) => tuning.upgrades[(int)kind].needs == 0 || earned.Contains(kind);

        public bool IsFull(UpgradeKind kind, ClimbTuning tuning) => Level(kind, tuning) == tuning.upgrades[(int)kind].prices.Length;

        /// <summary>Of the next level. There must be one.</summary>
        public int Price(UpgradeKind kind, ClimbTuning tuning) => tuning.upgrades[(int)kind].prices[Level(kind, tuning)];

        public bool CanBuy(UpgradeKind kind, ClimbTuning tuning) =>
            IsOpen(kind, tuning) && !IsFull(kind, tuning) && coins >= Price(kind, tuning);

        /// <summary>Turned back by one day the counts stay, like the tasks, so a clock deals no new ads that way.</summary>
        private int AdDayAt(int today) => today == adDay - 1 ? adDay : today;

        public int AdsUsed(AdPlace place, int today) => AdDayAt(today) == adDay && (int)place < adCounts.Count ? adCounts[(int)place] : 0;

        public int AdsLeft(AdPlace place, ClimbTuning tuning, int today)
        {
            int most = tuning.adsPerDay[(int)place];
            return most == 0 ? int.MaxValue : most - AdsUsed(place, today);
        }

        // Each change makes a new save, so the one from before a run stays as it was.

        /// <summary>With one more run on top. Counted from the save before that run, so it may be asked again as the run goes on.</summary>
        public PlayerSave After(ClimbRun run, ClimbTuning tuning)
        {
            var next = (PlayerSave)MemberwiseClone();
            next.coins += run.Pot.Banked;
            next.bestHeight = Mathf.Max(bestHeight, run.Height);
            next.runs++;
            next.lanterns = FallenLanterns.AfterRun(lanterns, run.Height, run.Pot.Banked, tuning);
            next.loan = LanternKind.Tallow;
            next.firstWicks = new List<Wick>();
            next.earned = new List<UpgradeKind>(earned);
            foreach (UpgradeKind kind in Upgrades.All)
                if (!IsOpen(kind, tuning) && Upgrades.Earned(kind, run, tuning)) next.earned.Add(kind);
            next.climbed += run.Height;
            next.banked += run.Pot.Banked;
            next.bosses += run.Stats.BossesBeaten;
            if (Owns(run.Carried)) next.sparked = Changed(sparked, (int)run.Carried, Sparked(run.Carried) + run.Stats.CarriedKills); // a lent one teaches him nothing
            if (run.Height >= tuning.floorMeters) next.goodRuns++;
            next.Count(run);
            next.EarnAvatars(tuning);
            next.LightWindows(tuning);
            return next;
        }

        private void Count(ClimbRun run)
        {
            var before = feats;
            feats = new List<int>();
            foreach (Feat feat in Feats.All) feats.Add(Feats.Add(feat, (int)feat < before.Count ? before[(int)feat] : 0, run));

            tasks = new List<DailyTask>(tasks);
            for (int i = 0; i < tasks.Count; i++)
            {
                DailyTask task = tasks[i];
                bool had = task.Finished;
                task.done = Feats.Add(task.feat, task.done, run);
                tasks[i] = task;
                if (had || !task.Finished) continue;
                tasksDone++;
                coins += task.coins;
            }
        }

        private void LightWindows(ClimbTuning tuning)
        {
            windows = new List<int>(windows);
            for (int i = 0; i < Windows.All.Count; i++)
            {
                if (windows.Contains(i) || Done(Windows.All[i].feat) < Windows.All[i].needs) continue;
                windows.Add(i);
                coins += Windows.Coins(i, tuning);
            }
        }

        /// <summary>With the tasks of this day. The same save when it has them.</summary>
        public PlayerSave ForDay(int today, ClimbTuning tuning)
        {
            // Turned back by one day the old tasks stay, or a flight west would pay twice. Farther back, the clock was wrong before.
            if (today == taskDay || today == taskDay - 1) return this;
            var next = (PlayerSave)MemberwiseClone();
            next.taskDay = today;
            next.tasks = DailyTasks.Of(today, bestHeight, tuning);
            return next;
        }

        /// <summary>After he saw all lit windows on the menu.</summary>
        public PlayerSave WithWindowsShown()
        {
            var next = (PlayerSave)MemberwiseClone();
            next.windowsShown = windows.Count;
            return next;
        }

        private void EarnAvatars(ClimbTuning tuning)
        {
            avatars = new List<AvatarKind>(avatars);
            foreach (AvatarKind kind in Avatars.All)
                if (!Has(kind) && Avatars.Done(kind, this) >= tuning.avatarNeeds[(int)kind]) avatars.Add(kind);
        }

        // What those players paid. Today's prices would give them avatars they never earned.
        private static readonly int[] FirstLanternPrices = { 0, 250, 600, 1200, 2400 };
        private static readonly int[][] FirstUpgradePrices =
        {
            new[] { 60, 110, 210, 400 }, new[] { 90, 180, 360, 720, 1450 }, new[] { 150, 420, 1200 }, new[] { 100, 200, 400, 800 },
            new[] { 100, 200, 400, 800 }, new[] { 120, 240, 480, 950 }, new[] { 130, 270, 550, 1120, 2300 }, new[] { 3000 }
        };

        /// <summary>A save from before the avatars gets credit for what it can prove. Any other comes back as it is.</summary>
        public PlayerSave CaughtUp(ClimbTuning tuning)
        {
            var next = (PlayerSave)MemberwiseClone();
            if (version < SaveFile.AvatarsVersion)
            {
                next.climbed = bestHeight;
                next.banked = coins;
                foreach (LanternKind kind in bought) next.banked += FirstLanternPrices[(int)kind];
                foreach (UpgradeKind kind in Upgrades.All)
                    for (int i = 0; i < Level(kind, tuning); i++) next.banked += FirstUpgradePrices[(int)kind][i];
                next.bosses = tuning.FloorNumber(bestHeight); // one guards the end of every floor
                next.goodRuns = Mathf.Min(1, next.bosses);
            }
            next.EarnAvatars(tuning);
            next.LightWindows(tuning);
            return next;
        }

        /// <returns>Null when he has not earned that one.</returns>
        public PlayerSave Wearing(AvatarKind kind)
        {
            if (!Has(kind)) return null;
            var next = (PlayerSave)MemberwiseClone();
            next.avatar = kind;
            return next;
        }

        /// <summary>After he was shown the next new avatar.</summary>
        public PlayerSave WithAvatarShown()
        {
            var next = (PlayerSave)MemberwiseClone();
            next.avatarsShown++;
            return next;
        }

        /// <summary>Picks a lantern, and buys it first when it is not his yet.</summary>
        /// <returns>Null when he cannot have it.</returns>
        public PlayerSave With(LanternKind kind, ClimbTuning tuning)
        {
            bool buys = CanBuy(kind, tuning);
            if (!buys && !Owns(kind)) return null;
            var next = (PlayerSave)MemberwiseClone();
            next.picked = kind;
            if (!buys) return next;
            next.coins -= tuning.lanterns[(int)kind].price;
            next.bought = new List<LanternKind>(bought) { kind };
            return next;
        }

        /// <summary>With one more level of an upgrade.</summary>
        /// <returns>Null when he cannot buy it.</returns>
        public PlayerSave With(UpgradeKind kind, ClimbTuning tuning)
        {
            if (!CanBuy(kind, tuning)) return null;
            var next = (PlayerSave)MemberwiseClone();
            next.coins -= Price(kind, tuning);
            next.upgrades = Changed(upgrades, (int)kind, Level(kind, tuning) + 1);
            return next;
        }

        /// <summary>With one more step of mastery.</summary>
        /// <returns>Null when he has not used the lantern enough or cannot pay.</returns>
        public PlayerSave WithMastery(LanternKind kind, ClimbTuning tuning)
        {
            if (!CanMaster(kind, tuning)) return null;
            var next = (PlayerSave)MemberwiseClone();
            next.coins -= tuning.masteryPrices[Mastery(kind, tuning)];
            next.mastery = Changed(mastery, (int)kind, Mastery(kind, tuning) + 1);
            return next;
        }

        /// <summary>
        /// With the reward of one ad, which counts for the day it was offered on. The Second Wind belongs to the run, not to the save.
        /// It adds to nothing that unlocks: not to the banked coins, and not to any count of what he did.
        /// </summary>
        /// <returns>Null when that day's are used up.</returns>
        public PlayerSave With(Reward reward, ClimbTuning tuning)
        {
            if (AdsLeft(reward.Place, tuning, reward.Day) <= 0) return null;
            var next = (PlayerSave)MemberwiseClone();
            next.adDay = AdDayAt(reward.Day);
            next.adCounts = Changed(next.adDay == adDay ? adCounts : new List<int>(), (int)reward.Place, AdsUsed(reward.Place, reward.Day) + 1);
            if (reward.Place is AdPlace.DoubleCoins or AdPlace.NightCrate) next.coins += reward.What;
            if (reward.Place == AdPlace.LanternLoan) next.loan = (LanternKind)reward.What;
            if (reward.Place == AdPlace.HeadStart) next.firstWicks = new List<Wick> { (Wick)reward.What };
            return next;
        }

        /// <summary>A copy with one number changed. Older saves have shorter lists.</summary>
        private static List<int> Changed(List<int> list, int at, int value)
        {
            var next = new List<int>(list);
            while (next.Count <= at) next.Add(0);
            next[at] = value;
            return next;
        }
    }

    /// <summary>
    /// Keeps the save in two files that take turns, each with a checksum in its first line.
    /// A write never touches the newest good copy, so when the phone dies halfway only that write is lost.
    /// </summary>
    public static class SaveFile
    {
        /// <summary>Raise it when a field changes its meaning, and convert older saves in Load.</summary>
        // shortcut: an older app drops the fields it does not know, handle it when stores allow going back
        public const int Version = 2;
        /// <summary>From here on a save counts all runs together.</summary>
        public const int AvatarsVersion = 2;

        private static readonly string[] Names = { "save_a.txt", "save_b.txt" };

        /// <summary>Tests point this elsewhere so they never touch the player's save.</summary>
        public static string Folder { get; set; } = Application.persistentDataPath;

        public static string PathOf(int slot) => Path.Combine(Folder, Names[slot]);

        /// <summary>The newest good copy. Writes nothing.</summary>
        public static PlayerSave Load()
        {
            int newest = Newest(out PlayerSave save);
            if (newest >= 0) return save;
            // Before there was a save file, the runs and the lanterns were kept in the preferences.
            return new PlayerSave { runs = PlayerPrefs.GetInt(ToyGame.RunsKey, 0), lanterns = FallenLanterns.Load() };
        }

        /// <returns>False when the device refused. The copy from before is still good then.</returns>
        public static bool Write(PlayerSave save)
        {
            int newest = Newest(out PlayerSave before);
            save.version = Version;
            save.number = newest < 0 ? 1 : before.number + 1;
            string json = JsonUtility.ToJson(save);
            try
            {
                using var file = new FileStream(PathOf(newest == 0 ? 1 : 0), FileMode.Create);
                using var text = new StreamWriter(file);
                text.Write(Hash128.Compute(json) + "\n" + json);
                text.Flush();
                file.Flush(true); // onto the disk, not only to the system
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("Progress not saved: " + e.Message); // a full disk must not stop the game
                return false;
            }
        }

        /// <returns>The slot, or -1 when neither is good.</returns>
        private static int Newest(out PlayerSave save)
        {
            PlayerSave a = Read(0), b = Read(1);
            bool second = b != null && (a == null || b.number > a.number);
            save = second ? b : a;
            return save == null ? -1 : second ? 1 : 0;
        }

        /// <returns>Null when it is missing or damaged.</returns>
        private static PlayerSave Read(int slot)
        {
            try
            {
                if (!File.Exists(PathOf(slot))) return null;
                string[] parts = File.ReadAllText(PathOf(slot)).Split('\n', 2);
                return parts.Length == 2 && parts[0] == Hash128.Compute(parts[1]).ToString() ? JsonUtility.FromJson<PlayerSave>(parts[1]) : null;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return null;
            }
        }
    }
}
