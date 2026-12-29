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

        public LanternKind Carried => Owns(picked) ? picked : LanternKind.Tallow;

        public bool Owns(LanternKind kind) => kind == LanternKind.Tallow || bought.Contains(kind);

        public bool CanBuy(LanternKind kind, ClimbTuning tuning) =>
            !Owns(kind) && bestHeight >= tuning.lanterns[(int)kind].unlockMeters && coins >= tuning.lanterns[(int)kind].price;

        /// <summary>What rooms may lend him.</summary>
        public List<LanternKind> NotOwned()
        {
            var kinds = new List<LanternKind>((LanternKind[])Enum.GetValues(typeof(LanternKind)));
            kinds.RemoveAll(Owns);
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

        // Each change makes a new save, so the one from before a run stays as it was.

        /// <summary>With one more run on top. Counted from the save before that run, so it may be asked again as the run goes on.</summary>
        public PlayerSave After(ClimbRun run, ClimbTuning tuning)
        {
            var next = (PlayerSave)MemberwiseClone();
            next.coins += run.Pot.Banked;
            next.bestHeight = Mathf.Max(bestHeight, run.Height);
            next.runs++;
            next.lanterns = FallenLanterns.AfterRun(lanterns, run.Height, run.Pot.Banked, tuning);
            next.earned = new List<UpgradeKind>(earned);
            foreach (UpgradeKind kind in Upgrades.All)
                if (!IsOpen(kind, tuning) && Upgrades.Earned(kind, run, tuning)) next.earned.Add(kind);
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
            next.upgrades = new List<int>(upgrades);
            while (next.upgrades.Count <= (int)kind) next.upgrades.Add(0);
            next.upgrades[(int)kind] = Level(kind, tuning) + 1;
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
        public const int Version = 1;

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
