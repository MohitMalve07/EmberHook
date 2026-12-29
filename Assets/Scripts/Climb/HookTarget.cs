using UnityEngine;

namespace EmberHook
{
    public enum TargetKind { Ring, Enemy, FallenLantern, Treasure, SecretDoor, Bolt, BossPart, BossWeakPoint, LentLantern }

    public class HookTarget
    {
        public TargetKind Kind { get; }
        public Vector2 Position { get; internal set; }
        /// <summary>Defeated, claimed or lost. It never comes back.</summary>
        public bool Gone { get; internal set; }
        /// <summary>Cannot be hooked right now: a secret door in the dark, or a covered part of a boss.</summary>
        public bool Hidden { get; internal set; }
        /// <summary>Null for anything that hangs still.</summary>
        public Gear Gear { get; internal set; }
        public bool Available => !Gone && !Hidden;

        public HookTarget(Vector2 position, TargetKind kind = TargetKind.Ring)
        {
            Position = position;
            Kind = kind;
        }
    }
}
