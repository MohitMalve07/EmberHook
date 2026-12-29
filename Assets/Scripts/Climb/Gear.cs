using UnityEngine;

namespace EmberHook
{
    /// <summary>What a ring rides on in the Clockwork. A False Ring rides one too, or it would give itself away.</summary>
    public sealed class Gear
    {
        private const float WallRoom = 0.5f; // half a ring

        private readonly Vector2 _spot;
        private readonly int _index;

        public Vector2 Center { get; }
        /// <summary>How fast its rider moves.</summary>
        public Vector2 Velocity { get; private set; }
        /// <summary>In degrees, for drawing.</summary>
        public float Turn { get; private set; }

        /// <summary>What a well-timed release adds. A sinking ring never slows him.</summary>
        public Vector2 Lift => new(Velocity.x, Mathf.Max(0f, Velocity.y));

        /// <param name="spot">Where the ring would hang without a gear.</param>
        /// <param name="index">Its number in the room. Neighbours turn against each other.</param>
        public Gear(Vector2 spot, int index, ClimbTuning tuning)
        {
            _spot = spot;
            _index = index;
            Center = CenterOf(spot, tuning);
        }

        /// <summary>All rings rise at the same time, so the floor has one beat to learn.</summary>
        public static Vector2 At(Vector2 spot, int index, float time, ClimbTuning tuning)
        {
            float angle = time / tuning.gearTurnTime * 2f * Mathf.PI;
            return CenterOf(spot, tuning) + new Vector2(Way(index) * Mathf.Cos(angle), Mathf.Sin(angle)) * tuning.gearRadius;
        }

        internal Vector2 Ride(float time, ClimbTuning tuning)
        {
            Vector2 now = At(_spot, _index, time, tuning);
            float speed = 2f * Mathf.PI / tuning.gearTurnTime;
            Vector2 arm = now - Center;
            Velocity = new Vector2(-arm.y, arm.x) * (Way(_index) * speed);
            Turn = Way(_index) * time / tuning.gearTurnTime * 360f;
            return now;
        }

        private static int Way(int index) => index % 2 == 0 ? 1 : -1;

        private static Vector2 CenterOf(Vector2 spot, ClimbTuning tuning)
        {
            float limit = tuning.shaftHalfWidth - WallRoom - tuning.gearRadius;
            return new Vector2(Mathf.Clamp(spot.x, -limit, limit), spot.y);
        }
    }
}
