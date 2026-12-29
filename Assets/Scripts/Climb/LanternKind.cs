using System;
using UnityEngine;

namespace EmberHook
{
    /// <summary>What he carries decides how his sparks fly. The save keeps these by number, so new ones go at the end.</summary>
    public enum LanternKind { Tallow, Fan, Firework, Prism, Bullseye }

    [Serializable]
    public struct LanternNumbers
    {
        [Tooltip("The best height that puts it up for sale.")]
        public int unlockMeters;
        public int price;
        [Tooltip("Of one spark, in Tallow sparks. For the Bullseye, of one tick of the beam.")]
        public float damage;
        [Tooltip("Seconds between shots when cold. For the Firework from one row to the next, for the Bullseye between ticks.")]
        public float interval;

        public LanternNumbers(int unlockMeters, int price, float damage, float interval)
        {
            this.unlockMeters = unlockMeters;
            this.price = price;
            this.damage = damage;
            this.interval = interval;
        }
    }

    /// <summary>Hangs in a room. He keeps it until the floor ends.</summary>
    public sealed class LentLantern : HookTarget
    {
        public LanternKind Lantern { get; }

        public LentLantern(Vector2 position, LanternKind lantern) : base(position, TargetKind.LentLantern) => Lantern = lantern;
    }
}
