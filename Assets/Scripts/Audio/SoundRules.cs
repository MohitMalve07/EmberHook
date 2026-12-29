using UnityEngine;

namespace EmberHook
{
    /// <summary>The Art Bible's numbers for sound.</summary>
    public static class SoundRules
    {
        private const float ChainStep = 0.09f;
        private const float ChainMost = 0.4f;
        private const float CoinStep = 0.06f;
        private const float CoinMost = 0.36f;
        private const int FreeVoices = 4;
        private const float Softest = 0.55f;
        private const float GrowlFrom = 6f; // world units between the Blaze and his feet
        private const float GrowlFull = 1f;

        /// <param name="chain">The chain with this hook, so 1 for the first.</param>
        public static float HookPitch(int chain) => 1f + Mathf.Min(ChainMost, ChainStep * Mathf.Max(0, chain - 1));

        /// <param name="streak">Coins taken quickly before this one.</param>
        public static float CoinPitch(int streak) => 1f + Mathf.Min(CoinMost, CoinStep * streak);

        /// <summary>From five sounds at once, each new one is quieter.</summary>
        /// <param name="playing">Sounds already heard.</param>
        public static float Softened(int playing) =>
            playing < FreeVoices ? 1f : Mathf.Max(Softest, Mathf.Sqrt((FreeVoices - 1f) / playing));

        /// <summary>The Blaze growls louder the closer it is, from 0 to 1.</summary>
        public static float Growl(float gap) => Mathf.InverseLerp(GrowlFrom, GrowlFull, gap);
    }
}
