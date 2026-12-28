namespace EmberHook
{
    /// <summary>
    /// Seeded xorshift32 random numbers. Same seed, same sequence on every device, which the Daily Tower needs.
    /// </summary>
    public sealed class SeededRng
    {
        private uint _state;

        public SeededRng(uint seed)
        {
            ulong z = seed + 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            z ^= z >> 31;
            _state = (uint)z;
            if (_state == 0u) _state = 0x6D2B79F5u; // xorshift never leaves zero
        }

        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            uint range = (uint)(maxExclusive - minInclusive);
            return minInclusive + (int)(NextUInt() % range);
        }

        /// <summary>From 0 up to, but not including, 1.</summary>
        public float NextFloat() => (NextUInt() & 0x00FFFFFFu) / 16777216f;
    }
}
