using UnityEngine;

namespace EmberHook
{
    /// <summary>A treasure that belongs to a room. It cannot be hooked while one of its guards lives.</summary>
    public sealed class Chest : HookTarget
    {
        private readonly Enemy[] _guards;

        public bool Guarded => _guards.Length > 0;

        public Chest(Vector2 position, Enemy[] guards) : base(position, TargetKind.Treasure)
        {
            _guards = guards;
            Hidden = Guarded;
        }

        public void Step() => Hidden = System.Array.Exists(_guards, g => !g.Gone);
    }
}
