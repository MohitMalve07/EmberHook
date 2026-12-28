using System;
using UnityEngine;

namespace EmberHook
{
    [Serializable]
    public struct LedgeSpot
    {
        [Tooltip("Middle of the top surface.")]
        public Vector2 top;
        public float halfWidth;
    }

    [Serializable]
    public struct EnemySpot
    {
        public EnemyKind type;
        [Tooltip("For a Thornball, where its chain hangs from.")]
        public Vector2 at;
    }

    /// <summary>A hand-made piece of tower. Positions are in units: x from the shaft's middle, y from the room's bottom.</summary>
    [Serializable]
    public sealed class Room
    {
        public string name;
        [Tooltip("0 easy, 1 medium, 2 hard.")]
        public int tier;
        public float height;
        public Vector2[] rings;
        [Tooltip("At least one. Any ledge can become a brazier.")]
        public LedgeSpot[] ledges;
        public EnemySpot[] enemies;
        public Vector2[] hiddenCoins;
    }

    /// <summary>All rooms. RoomTests checks every room, mirrored version and join, so run it after editing one.</summary>
    [CreateAssetMenu(menuName = "EmberHook/Room Set")]
    public sealed class RoomSet : ScriptableObject
    {
        public Room[] rooms;
    }
}
