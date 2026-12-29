using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>Which version of a wall brick to show: 0 dark, 1 lit, 2 lit with edges. All distances are in art pixels.</summary>
    public static class BrickLight
    {
        public const int Versions = 3;
        public const int BrickWidth = 20;
        public const int BrickHeight = 10;
        public const float BrazierOuter = 56f;
        public const float BrazierInner = 32f;
        private const float RingHalfWidth = 9f;

        /// <summary>Art Bible, Lantern Heat: x = outer ring, y = inner ring.</summary>
        public static Vector2 Radii(Heat heat) => heat switch
        {
            Heat.Cold => new Vector2(34f, 16f),
            Heat.Warm => new Vector2(56f, 32f),
            Heat.Bright => new Vector2(80f, 50f),
            _ => new Vector2(150f, 84f)
        };

        public static Vector2 Center(int column, int row) =>
            new(column * BrickWidth - Shift(row) + BrickWidth / 2, row * BrickHeight + BrickHeight / 2);

        /// <summary>Every other row sits half a brick to the left.</summary>
        public static int Shift(int row) => (row & 1) * (BrickWidth / 2);

        public static int Level(int column, int row, Vector2 lantern, Vector2 radii, IReadOnlyList<Vector2> braziers)
        {
            Vector2 center = Center(column, row);
            bool staysDark = StaysDark(column, row);
            int level = Level(Vector2.Distance(center, lantern), radii.x, radii.y, staysDark);
            for (int i = 0; i < braziers.Count && level < 2; i++)
                level = Mathf.Max(level, Level(Vector2.Distance(center, braziers[i]), BrazierOuter, BrazierInner, staysDark));
            return level;
        }

        private static int Level(float distance, float outer, float inner, bool staysDark) =>
            distance < inner ? 2 : distance < outer && !staysDark ? 1 : 0;

        /// <summary>The ring of bricks that flares up when Heat rises.</summary>
        public static bool OnRing(int column, int row, Vector2 lantern, float radius) =>
            Mathf.Abs(Vector2.Distance(Center(column, row), lantern) - radius) < RingHalfWidth;

        /// <summary>One brick in eight ignores the outer ring, which hides the circle. Always the same bricks.</summary>
        public static bool StaysDark(int column, int row) => (Hash(column, row) & 7u) == 0u;

        /// <summary>From 0 to 1, always the same for one brick.</summary>
        public static float Chance(int column, int row) => (Hash(column, row) >> 8 & 0xFFu) / 255f;

        private static uint Hash(int column, int row)
        {
            unchecked
            {
                uint hash = (uint)column * 73856093u ^ (uint)row * 19349663u;
                hash = (hash ^ (hash >> 13)) * 1274126177u;
                return hash ^ (hash >> 16);
            }
        }
    }
}
