using System;

namespace EmberHook
{
    public static class LanternWords
    {
        public static string Name(LanternKind kind) => kind.ToString().ToUpperInvariant();

        public static string Mastery(LanternKind kind) => Name(kind) + " MASTERY";

        /// <summary>What one step gives.</summary>
        public static string MasteryEffect(ClimbTuning tuning) => FormattableString.Invariant($"+{tuning.masteryHaste * 100f:0}% FIRE RATE");

        /// <summary>What puts the next step up for sale.</summary>
        public static string MasteryTask(int foes) => $"SPARK {AvatarWords.Number(foes)} FOES";

        /// <summary>Short enough to stand beside a button.</summary>
        public static string Sparks(LanternKind kind) => kind switch
        {
            LanternKind.Tallow => "1 SPARK",
            LanternKind.Fan => "3 WIDE SPARKS",
            LanternKind.Firework => "3 HEAVY SPARKS",
            LanternKind.Prism => "2 BOUNCY SPARKS",
            LanternKind.Bullseye => "STEADY BEAM",
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}
