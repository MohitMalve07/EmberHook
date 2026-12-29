using System;
using UnityEngine;

namespace EmberHook
{
    /// <summary>In the order of the sounds in SoundSet.</summary>
    public enum SoundId
    {
        Hurt, LastFlameOut, BossBeaten, Brazier, CoinRun,
        // Three for each boss, in the order of BossKind and of its attacks.
        WarningSoup, WarningArm, WarningBoil, WarningPages, WarningDive, WarningStorm, WarningWeights, WarningSwing, WarningFeathers,
        WarningMoth, WarningImp, WarningFalseRing,
        HookHit, Coin, Spark, Step,
        // In the order of Fusion.
        FusionLightning, FusionBall, FusionFishing, FusionLighthouse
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

        [Serializable]
        public struct FloorSongs
        {
            public string floor;
            [Tooltip("In the order of the Heat enum. All four run together, and Heat decides how many are heard.")]
            public AudioClip[] layers;
            [Tooltip("With the lead sound of the floor.")]
            public AudioClip boss;
        }

        [Tooltip("In the order of the SoundId enum.")]
        public Sound[] sounds;

        [Header("Songs")]
        public AudioClip menu;
        public FloorSongs[] floors;
        public AudioClip blazeGrowl;

        public int IndexOf(string floor)
        {
            for (int i = 0; i < floors.Length; i++)
                if (floors[i].floor == floor) return i;
            throw new ArgumentOutOfRangeException(nameof(floor), floor, "no songs for this floor");
        }
    }
}
