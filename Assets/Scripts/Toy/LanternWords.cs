using System;

namespace EmberHook
{
    public static class LanternWords
    {
        public static string Name(LanternKind kind) => kind.ToString().ToUpperInvariant();

        /// <summary>Short enough to stand beside a button.</summary>
        public static string Sparks(LanternKind kind) => kind switch
        {
            LanternKind.Tallow => "1 SPARK",
            LanternKind.Fan => "3 SPREAD OUT",
            LanternKind.Firework => "3 HEAVY ONES",
            LanternKind.Prism => "2 THAT BOUNCE",
            LanternKind.Bullseye => "STEADY BEAM",
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}
