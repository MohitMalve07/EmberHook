using System;
using UnityEngine;

namespace EmberHook
{
    /// <summary>All layers of every avatar. Each has the same frames in the same places, so any of them can climb.</summary>
    [CreateAssetMenu(menuName = "EmberHook/Hero Looks")]
    public sealed class HeroLooks : ScriptableObject
    {
        [Serializable]
        public sealed class Look
        {
            [Tooltip("In the order of the HeroAction enum.")]
            public SpriteClip[] actions;
            [Tooltip("The first six actions again, with wide eyes.")]
            public SpriteClip[] scared;
            [Tooltip("16 angles, counterclockwise from pointing right.")]
            public Sprite[] arms;
            [Tooltip("8 directions with two flutter frames each.")]
            public Sprite[] scarves;
            [Tooltip("Three tilts for each Heat, then three without a flame.")]
            public Sprite[] lanterns;
            [Tooltip("Cold and asleep, until he is earned.")]
            public Sprite locked;
        }

        [Tooltip("In the order of the AvatarKind enum.")]
        public Look[] looks;
    }
}
