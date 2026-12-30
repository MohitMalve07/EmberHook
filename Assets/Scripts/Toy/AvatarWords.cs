using System;

namespace EmberHook
{
    public static class AvatarWords
    {
        public static string Name(AvatarKind kind) => kind == AvatarKind.EmberKing ? "EMBER KING" : kind.ToString().ToUpperInvariant();

        /// <summary>Who he is, in a few words.</summary>
        public static string Line(AvatarKind kind) => kind switch
        {
            AvatarKind.Lamplighter => "NO FEAR",
            AvatarKind.Sweep => "SOOT-PROOF",
            AvatarKind.Cook => "WANTS HIS SOUP",
            AvatarKind.Librarian => "SHH!",
            AvatarKind.Clockmaker => "NEVER LATE",
            AvatarKind.Knight => "WICK GUARD",
            AvatarKind.Moonkeeper => "MOON IN A JAR",
            AvatarKind.EmberKing => "THE BLAZE BOWS",
            _ => throw new ArgumentOutOfRangeException()
        };

        /// <summary>What unlocks him.</summary>
        public static string Task(AvatarKind kind, ClimbTuning tuning)
        {
            int needs = tuning.avatarNeeds[(int)kind];
            return kind switch
            {
                AvatarKind.Lamplighter => "FREE",
                AvatarKind.Sweep => $"CLIMB {Number(needs)} M IN ALL",
                AvatarKind.Cook or AvatarKind.Knight => needs == 1 ? "BEAT A BOSS" : $"BEAT {Number(needs)} BOSSES IN ALL",
                AvatarKind.Librarian or AvatarKind.Moonkeeper => $"BANK {Number(needs)} COINS IN ALL",
                AvatarKind.Clockmaker => $"PASS {Number((int)tuning.floorMeters)} M, {Number(needs)} RUNS",
                AvatarKind.EmberKing => $"REACH {Number(needs)} M",
                _ => throw new ArgumentOutOfRangeException()
            };
        }

        public static string Number(int number) => FormattableString.Invariant($"{number:N0}");
    }
}
