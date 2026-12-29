using System;
using UnityEngine;

namespace EmberHook
{
    /// <summary>What each floor of the tower looks like, found by the floor's name.</summary>
    [CreateAssetMenu(menuName = "EmberHook/Floor Looks")]
    public sealed class FloorLooks : ScriptableObject
    {
        [Serializable]
        public struct Prop
        {
            [Tooltip("Dark, lit and bright.")]
            public Sprite[] levels;
        }

        [Serializable]
        public sealed class Look
        {
            public string floor;
            public Sprite[] ledges;
            public Prop[] props;
            public Sprite[] chips;
            public Sprite front;
            [Tooltip("Steam, loose pages or dust.")]
            public SpriteClip drift;
            [Tooltip("How far it drifts before it is gone, in world units.")]
            public Vector2 driftBy;
        }

        [Tooltip("In the order of the bricks in the wall pictures, bottom to top.")]
        public Look[] floors;

        public int IndexOf(string floor)
        {
            for (int i = 0; i < floors.Length; i++)
                if (floors[i].floor == floor) return i;
            throw new ArgumentOutOfRangeException(nameof(floor), floor, "no look for this floor");
        }
    }
}
