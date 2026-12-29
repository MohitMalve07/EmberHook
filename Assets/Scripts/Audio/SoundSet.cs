using System;
using UnityEngine;

namespace EmberHook
{
    /// <summary>In the order of the sounds in SoundSet.</summary>
    public enum SoundId
    {
        Hurt, LastFlameOut, BossBeaten, Brazier, CoinRun, WarningSoup, WarningArm, WarningBoil, HookHit, Coin, Spark, Step
    }

    /// <summary>Every short sound with its loudness and rank. The ranks are the Art Bible's: a higher number matters more.</summary>
    [CreateAssetMenu(menuName = "EmberHook/Sound Set")]
    public sealed class SoundSet : ScriptableObject
    {
        [Serializable]
        public struct Sound
        {
            public SoundId id;
            public AudioClip clip;
            [Range(0f, 1f)] public float loudness;
            [Range(0, 255)] public int rank;
            [Tooltip("Random pitch, up or down by this share.")]
            [Range(0f, 0.12f)] public float randomPitch;
            [Tooltip("At this many at once, the oldest one starts again.")]
            public int most;
            [Tooltip("Seconds the music steps back.")]
            public float duck;
        }

        [Tooltip("In the order of the SoundId enum.")]
        public Sound[] sounds;

        [Header("Songs")]
        public AudioClip menu;
        public AudioClip boss;
        [Tooltip("In the order of the Heat enum. All four run together, and Heat decides how many are heard.")]
        public AudioClip[] kitchens;
        public AudioClip blazeGrowl;
    }
}
