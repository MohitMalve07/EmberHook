using UnityEngine;

namespace EmberHook
{
    public enum EnemyKind { SootSprite, ShieldGuard, PageMoth, Thornball }

    public sealed class Enemy : HookTarget
    {
        private readonly ClimbTuning _tuning;
        private readonly Vector2 _home;
        private float _time;
        private float _direction;
        private float _flutterY;
        private float _warned;

        public EnemyKind Type { get; }
        public float Radius { get; }
        public float Health { get; private set; }
        public bool Shielded { get; private set; }
        /// <summary>Shown for the warning time before every attack.</summary>
        public bool Warning { get; private set; }
        public bool Chasing { get; private set; }
        public float SinceHooked { get; private set; } = float.MaxValue;
        /// <summary>The rope is on it. Nothing else may defeat it before the hero arrives.</summary>
        public bool Claimed { get; set; }

        public bool Hookable => Type != EnemyKind.Thornball;

        /// <param name="at">Where it starts. For a Thornball, where its chain hangs from.</param>
        /// <param name="phase">0 to 1: where in its movement it starts.</param>
        public Enemy(EnemyKind type, Vector2 at, int tier, float phase, ClimbTuning tuning) : base(at, TargetKind.Enemy)
        {
            _tuning = tuning;
            _home = at;
            _flutterY = at.y;
            _direction = phase < 0.5f ? -1f : 1f;
            Type = type;
            Shielded = type == EnemyKind.ShieldGuard;
            Radius = type == EnemyKind.Thornball ? 0.8f : 0.6f;
            Health = type == EnemyKind.ShieldGuard ? 5 + Mathf.Min(tier, 2) : 2 + Mathf.Min(tier, 1);
            _time = phase * (type == EnemyKind.Thornball ? tuning.thornSwingTime : 2f);
            if (type == EnemyKind.Thornball) Position = ThornAt(at, _time, tuning);
        }

        public static Vector2 ThornAt(Vector2 anchor, float time, ClimbTuning tuning)
        {
            float angle = tuning.thornSwingAngle * Mathf.Deg2Rad * Mathf.Sin(time / tuning.thornSwingTime * 2f * Mathf.PI);
            return anchor + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * tuning.thornRopeLength;
        }

        public void Step(Vector2 hero, Heat heat, float dt)
        {
            _time += dt;
            SinceHooked += dt;
            if (Type == EnemyKind.SootSprite) Position = _home + Vector2.up * (0.3f * Mathf.Sin(_time * Mathf.PI));
            else if (Type == EnemyKind.Thornball) Position = ThornAt(_home, _time, _tuning);
            else if (Type == EnemyKind.PageMoth) StepMoth(hero, heat, dt);
        }

        private void StepMoth(Vector2 hero, Heat heat, float dt)
        {
            bool drawn = heat >= Heat.Bright && Vector2.Distance(hero, Position) <= _tuning.mothSight;
            _warned = drawn ? _warned + dt : 0f;
            Warning = drawn && _warned < _tuning.warningTime;
            Chasing = drawn && !Warning;
            if (Warning) return; // it stops and stares first
            if (Chasing)
            {
                Position = Vector2.MoveTowards(Position, hero, _tuning.mothChaseSpeed * dt);
                _flutterY = Position.y;
                return;
            }
            float limit = _tuning.shaftHalfWidth - Radius;
            float x = Position.x + _direction * _tuning.mothSpeed * dt;
            if (Mathf.Abs(x) > limit) _direction = -Mathf.Sign(x);
            Position = new Vector2(Mathf.Clamp(x, -limit, limit), _flutterY + 0.4f * Mathf.Sin(_time * 4f));
        }

        public void Hook() => SinceHooked = 0f;

        public void Strip() => Shielded = false;

        /// <returns>True when this defeats it.</returns>
        public bool Damage(float amount)
        {
            Health -= amount;
            return Health <= 0f;
        }

        public bool Touches(Vector2 point, float reach) => Vector2.Distance(Position, point) <= Radius + reach;
    }
}
