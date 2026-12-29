using System;

namespace EmberHook
{
    public static class AvatarWords
    {
        public static string Name(AvatarKind kind) => kind == AvatarKind.EmberKing ? "EMBER KING" : kind.ToString().ToUpperInvariant();

        /// <summary>Who he is, in one line.</summary>
        public static string Line(AvatarKind kind) => kind switch
        {
            AvatarKind.Lamplighter => "ONE LAMP, NO FEAR.",
            AvatarKind.Sweep => "HAS SEEN WORSE CHIMNEYS.",
            AvatarKind.Cook => "WANTS THE SOUP BACK.",
            AvatarKind.Librarian => "SHH. THE MOTH IS READING.",
            AvatarKind.Clockmaker => "NEVER LATE, OFTEN WOUND UP.",
            AvatarKind.Knight => "SWORE TO GUARD ONE WICK.",
            AvatarKind.Moonkeeper => "KEEPS THE MOON IN A JAR.",
            AvatarKind.EmberKing => "EVEN THE BLAZE BOWS.",
            _ => throw new ArgumentOutOfRangeException()
        };

        /// <summary>What unlocks him.</summary>
        public static string Task(AvatarKind kind, ClimbTuning tuning)
        {
            int needs = tuning.avatarNeeds[(int)kind];
            return kind switch
            {
                AvatarKind.Lamplighter => "YOURS FROM THE START",
                AvatarKind.Sweep => $"CLIMB {Number(needs)} M IN ALL",
                AvatarKind.Cook or AvatarKind.Knight => needs == 1 ? "BEAT A BOSS" : $"BEAT {Number(needs)} BOSSES IN ALL",
                AvatarKind.Librarian or AvatarKind.Moonkeeper => $"BANK {Number(needs)} COINS IN ALL",
                AvatarKind.Clockmaker => $"PASS {Number((int)tuning.floorMeters)} M IN {Number(needs)} RUNS",
                AvatarKind.EmberKing => $"CLIMB {Number(needs)} M IN ONE RUN",
                _ => throw new ArgumentOutOfRangeException()
            };
        }

        public static string Number(int number) => FormattableString.Invariant($"{number:N0}");
    }
}
