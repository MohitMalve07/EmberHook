using UnityEngine;

namespace EmberHook
{
    public enum TargetKind { Ring, Enemy, FallenLantern, Treasure }

    public class HookTarget
    {
        public TargetKind Kind { get; }
        public Vector2 Position { get; internal set; }
        /// <summary>Defeated, claimed or lost. It can no longer be hooked.</summary>
        public bool Gone { get; internal set; }

        public HookTarget(Vector2 position, TargetKind kind = TargetKind.Ring)
        {
            Position = position;
            Kind = kind;
        }
    }
}
