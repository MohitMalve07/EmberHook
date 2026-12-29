using System.Linq;
using UnityEditor;
using UnityEngine;

namespace EmberHook.Tests
{
    internal static class TestTuning
    {
        /// <summary>The same numbers the game plays with.</summary>
        public static ClimbTuning Load() => AssetDatabase.LoadAssetAtPath<ClimbTuning>("Assets/Data/ClimbTuning.asset");

        /// <summary>A copy with one floor at the bottom, at the difficulty it has in the real tower, because no quick test climbs that far. Drop it afterwards.</summary>
        public static ClimbTuning WithFirst(string floor, params int[] tierStartMeters)
        {
            ClimbTuning tuning = Object.Instantiate(Load());
            tuning.rooms = Object.Instantiate(tuning.rooms);
            tuning.rooms.floors = tuning.rooms.floors.OrderBy(f => f.name == floor ? 0 : 1).ToArray();
            tuning.tierStartMeters = tierStartMeters;
            return tuning;
        }

        public static void Drop(ClimbTuning copy)
        {
            Object.DestroyImmediate(copy.rooms);
            Object.DestroyImmediate(copy);
        }
    }
}
