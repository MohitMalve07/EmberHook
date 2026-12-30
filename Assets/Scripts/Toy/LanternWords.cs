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
            LanternKind.Fan => "3 WIDE SPARKS",
            LanternKind.Firework => "3 HEAVY SPARKS",
            LanternKind.Prism => "2 BOUNCY SPARKS",
            LanternKind.Bullseye => "STEADY BEAM",
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}
