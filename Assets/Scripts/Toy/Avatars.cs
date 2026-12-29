using System;
using System.Collections.Generic;

namespace EmberHook
{
    /// <summary>Who climbs. Only a look: none of them climbs better. In the order in which players tend to earn them.</summary>
    public enum AvatarKind { Lamplighter, Sweep, Cook, Librarian, Clockmaker, Knight, Moonkeeper, EmberKing }

    /// <summary>What a player has to do for each avatar. How much of it stands in ClimbTuning.</summary>
    public static class Avatars
    {
        public static readonly IReadOnlyList<AvatarKind> All = (AvatarKind[])Enum.GetValues(typeof(AvatarKind));

        /// <summary>How far he is, in the same unit as ClimbTuning.avatarNeeds. It never goes down.</summary>
        public static int Done(AvatarKind kind, PlayerSave save) => kind switch
        {
            AvatarKind.Lamplighter => 0,
            AvatarKind.Sweep => save.climbed,
            AvatarKind.Cook => save.bosses,
            AvatarKind.Librarian => save.banked,
            AvatarKind.Clockmaker => save.goodRuns,
            AvatarKind.Knight => save.bosses,
            AvatarKind.Moonkeeper => save.banked,
            AvatarKind.EmberKing => save.bestHeight,
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}
