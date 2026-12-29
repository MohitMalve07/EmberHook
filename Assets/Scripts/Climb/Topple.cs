using UnityEngine;

namespace EmberHook
{
    public enum ToppleKind { Chandelier, PanRack, CrackedLedge, Bookcase, ClockWeight }

    /// <summary>Something heavy that the hook pulls down. The hook takes the bolt, and the body crashes through everything below.</summary>
    public sealed class Topple : HookTarget
    {
        public const float HalfHeight = 0.75f;
        private const float LeverDistance = 2.5f;

        public ToppleKind Type { get; }
        public Vector2 Body { get; private set; }
        public float HalfWidth { get; }
        public bool Falling { get; private set; }
        public int Hits { get; internal set; }
        /// <summary>The bolt sits away from the body, so it is drawn as a lever.</summary>
        public bool Lever { get; }
        /// <summary>Only for a cracked ledge: what the hero can stand on until it falls.</summary>
        public Ledge Ledge { get; }

        private float _speed;

        public Topple(ToppleKind type, Vector2 bolt, Vector2 body, float halfWidth) : base(bolt, TargetKind.Bolt)
        {
            Type = type;
            Body = body;
            HalfWidth = halfWidth;
            Lever = Vector2.Distance(bolt, body) > LeverDistance;
            if (type == ToppleKind.CrackedLedge) Ledge = new Ledge(body, halfWidth);
        }

        public void Drop()
        {
            Gone = true; // the bolt is used up, the body still falls
            Falling = true;
        }

        public void Fall(ClimbTuning tuning, float dt)
        {
            _speed = Mathf.Min(_speed + tuning.gravity * dt, tuning.toppleMaxSpeed);
            Body += Vector2.down * (_speed * dt);
        }

        public bool Crushes(Enemy enemy) =>
            Shapes.BoxGap(Body, new Vector2(HalfWidth, HalfHeight), enemy.Position, Vector2.zero) <= enemy.Radius;
    }
}
