using UnityEngine;

namespace EmberHook
{
    public static class Shapes
    {
        /// <summary>Empty space between two boxes. 0 when they touch or overlap.</summary>
        public static float BoxGap(Vector2 a, Vector2 halfA, Vector2 b, Vector2 halfB)
        {
            float x = Mathf.Max(0f, Mathf.Abs(a.x - b.x) - halfA.x - halfB.x);
            float y = Mathf.Max(0f, Mathf.Abs(a.y - b.y) - halfA.y - halfB.y);
            return Mathf.Sqrt(x * x + y * y);
        }
    }
}
