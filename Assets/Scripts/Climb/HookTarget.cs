using UnityEngine;

namespace EmberHook
{
    public sealed class HookTarget
    {
        public readonly Vector2 Position;

        public HookTarget(Vector2 position) => Position = position;
    }
}
