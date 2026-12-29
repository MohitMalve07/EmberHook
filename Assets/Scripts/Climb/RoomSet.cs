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
        [Tooltip("Always a brazier. Other ledges become one about every 200 m.")]
        public bool brazier;
    }

    [Serializable]
    public struct ToppleSpot
    {
        public ToppleKind type;
        [Tooltip("What the hook takes. Far from the body, it is a lever.")]
        public Vector2 bolt;
        [Tooltip("The middle of the falling object. For a cracked ledge, the middle of its top surface.")]
        public Vector2 body;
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
        [Tooltip("0 easy, 1 medium, 2 hard, -1 never at random.")]
        public int tier;
        public float height;
        public Vector2[] rings;
        [Tooltip("At least one. Any ledge can become a brazier.")]
        public LedgeSpot[] ledges;
        public EnemySpot[] enemies;
        public Vector2[] hiddenCoins;
        public ToppleSpot[] topples;
        [Tooltip("Appear only at White heat.")]
        public Vector2[] secretDoors;
        [Tooltip("Shut until every enemy of the room that can be hooked is beaten. Open from the start in a room without any.")]
        public Vector2[] chests;
    }

    /// <summary>What a floor changes. Rules add up, because the Second Night needs two at once.</summary>
    [Flags]
    public enum FloorRules { None = 0, BurningLedges = 1, GearRings = 2 }

    public enum BossKind { Stockpot, Overdue, Regulator }

    [Serializable]
    public sealed class Floor
    {
        public string name;
        public FloorRules rules;
        [Tooltip("Only on this floor. Together with the shared rooms, each tier in use needs at least two.")]
        public Room[] rooms;
        public BossKind boss;
        public int bossCoins;
        [Tooltip("Where the boss is fought. The camera locks, so it must fit the shortest screen: 20 units.")]
        public Room arena;
    }

    /// <summary>All rooms. RoomTests checks every room, mirrored version and join, so run it after editing one.</summary>
    [CreateAssetMenu(menuName = "EmberHook/Room Set")]
    public sealed class RoomSet : ScriptableObject
    {
        [Tooltip("For any floor, and those only for the fixed opening.")]
        public Room[] rooms;
        [Tooltip("One on every floor, in turns. Their tier does not matter.")]
        public Room[] special;
        [Tooltip("Bottom to top. Above the last one they start over.")]
        public Floor[] floors;
        [Tooltip("Room names, bottom to top, for the first runs. It teaches one job of the hook at a time.")]
        public string[] opening;

        public Room Find(string name)
        {
            foreach (Room room in rooms)
                if (room.name == name) return room;
            foreach (Room room in special)
                if (room.name == name) return room;
            foreach (Floor floor in floors)
                foreach (Room room in floor.rooms)
                    if (room.name == name) return room;
            throw new ArgumentException("no room named " + name);
        }
    }
}
