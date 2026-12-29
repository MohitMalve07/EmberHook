using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>Fires upward by itself, in the pattern of the lantern he carries. Heat makes it faster, and White heat makes sparks pierce.</summary>
    public sealed class SparkGun
    {
        public struct Spark
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Life;
            /// <summary>In Tallow sparks.</summary>
            public float Power;
            public bool Pierces;
            public bool Bounces;
            public Enemy LastHit;
        }

        private const float SparkRadius = 0.1f;
        private const float TwinGap = 0.25f;
        private const float BurstLife = 0.2f;
        private const int FireworkSparks = 3;
        private const float ShineRadius = 0.2f;
        private readonly ClimbTuning _tuning;
        private readonly List<Spark> _sparks = new();
        private float _wait;
        private LanternKind _kind;
        private int _rowLeft; // of the Firework
        private float _tick;  // of the Bullseye

        public IReadOnlyList<Spark> Sparks => _sparks;
        public int Fired { get; private set; }
        /// <summary>The Bullseye: a steady beam straight up.</summary>
        public bool Shining { get; private set; }
        public Vector2 ShineFrom { get; private set; }
        public Vector2 ShineTo { get; private set; }

        public LanternKind Kind
        {
            get => _kind;
            internal set
            {
                _kind = value;
                _rowLeft = 0;
                Shining = false;
            }
        }

        /// <summary>The Twin Flame wick: one more spark each time.</summary>
        public bool Twin { get; internal set; }
        public float Damage { get; internal set; }
        /// <summary>The Lighthouse fusion: at White heat a beam swings from wall to wall above him.</summary>
        public bool Lighthouse { get; internal set; }
        public bool Beaming { get; private set; }
        public Vector2 BeamFrom { get; private set; }
        public Vector2 BeamTo { get; private set; }

        private readonly HashSet<Enemy> _swept = new();
        private float _sweep;

        public SparkGun(ClimbTuning tuning, LanternKind kind = LanternKind.Tallow)
        {
            _tuning = tuning;
            _kind = kind;
            Damage = tuning.sparkDamage;
        }

        /// <param name="defeated">Filled with the enemies that sparks defeated in this step.</param>
        /// <returns>Damage done to the boss in this step.</returns>
        public float Step(Vector2 from, Heat heat, Tower tower, List<Enemy> defeated, float dt)
        {
            defeated.Clear();
            float bossDamage = 0f;
            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                Spark spark = _sparks[i];
                spark.Position += spark.Velocity * dt;
                spark.Life -= dt;
                if (spark.Bounces) Bounce(ref spark);
                bool spent = spark.Life <= 0f || Mathf.Abs(spark.Position.x) > _tuning.shaftHalfWidth || HitSomething(ref spark, tower, defeated);
                if (!spent && tower.Boss != null && tower.Boss.Covers(spark.Position))
                {
                    if (tower.Boss.Open) bossDamage += Damage * spark.Power;
                    spent = true;
                }
                if (spent) _sparks.RemoveAt(i);
                else _sparks[i] = spark;
            }

            Beaming = Lighthouse && heat == Heat.White;
            if (Beaming) Sweep(from, tower, defeated, dt);

            float rate = heat >= Heat.Bright ? _tuning.brightFireRate : heat == Heat.Warm ? _tuning.warmFireRate : 1f;
            Vector2 muzzle = from + Vector2.up * _tuning.heroHalfHeight;
            if (Kind == LanternKind.Bullseye) bossDamage += Shine(muzzle, tower, defeated, dt * rate);

            _wait -= dt;
            if (_wait > 0f) return bossDamage;
            _wait += Fire(muzzle, heat) / rate;
            Fired++;
            return bossDamage;
        }

        /// <returns>Seconds to the next shot when cold.</returns>
        private float Fire(Vector2 muzzle, Heat heat)
        {
            LanternNumbers numbers = _tuning.lanterns[(int)Kind];
            switch (Kind)
            {
                case LanternKind.Fan:
                    for (int i = -1; i <= 1; i++) Aim(muzzle, i * _tuning.fanAngle, heat, numbers.damage);
                    if (Twin) Aim(muzzle + Vector2.right * TwinGap, 0f, heat, numbers.damage); // four spread evenly would leave a hole straight above
                    break;
                case LanternKind.Firework:
                    int row = FireworkSparks + (Twin ? 1 : 0);
                    if (_rowLeft == 0) _rowLeft = row;
                    _rowLeft--;
                    Aim(muzzle, 0f, heat, numbers.damage);
                    return _rowLeft > 0 ? _tuning.fireworkGap : numbers.interval - _tuning.fireworkGap * (row - 1);
                case LanternKind.Prism:
                    Aim(muzzle, -_tuning.prismAngle, heat, numbers.damage, true);
                    Aim(muzzle, _tuning.prismAngle, heat, numbers.damage, true);
                    if (Twin) Aim(muzzle, 0f, heat, numbers.damage);
                    break;
                case LanternKind.Bullseye: // the beam has its own clock, this one is only for its sound and the extra spark
                    LanternNumbers tallow = _tuning.lanterns[(int)LanternKind.Tallow];
                    if (Twin) Aim(muzzle + Vector2.right * TwinGap, 0f, heat, tallow.damage);
                    return tallow.interval;
                default:
                    if (Twin) Aim(muzzle + Vector2.left * TwinGap, 0f, heat, numbers.damage);
                    Aim(Twin ? muzzle + Vector2.right * TwinGap : muzzle, 0f, heat, numbers.damage);
                    break;
            }
            return numbers.interval;
        }

        /// <summary>Goes through everything that sparks can hurt. A Thornball, a shield or a boss ends it.</summary>
        /// <returns>Damage done to the boss.</returns>
        private float Shine(Vector2 from, Tower tower, List<Enemy> defeated, float dt)
        {
            float top = from.y + _tuning.sparkRange - _tuning.heroHalfHeight;
            foreach (Enemy enemy in tower.Enemies)
                if (!enemy.Gone && !enemy.Claimed && (enemy.Type == EnemyKind.Thornball || enemy.Shielded) && InShine(enemy, from, top))
                    top = Mathf.Max(from.y, enemy.Position.y - enemy.Radius);
            Boss boss = tower.Boss != null && !tower.Boss.Beaten ? tower.Boss : null;
            bool onBoss = false;
            for (float y = from.y; boss != null && !onBoss && y < top; y += ShineRadius)
                if (onBoss = boss.Covers(new Vector2(from.x, y))) top = y;
            Shining = true;
            ShineFrom = from;
            ShineTo = new Vector2(from.x, top);

            _tick -= dt;
            if (_tick > 0f) return 0f;
            LanternNumbers numbers = _tuning.lanterns[(int)LanternKind.Bullseye];
            _tick += numbers.interval;
            foreach (Enemy enemy in tower.Enemies)
                if (enemy.FairGame && !enemy.Claimed && !enemy.Shielded && InShine(enemy, from, top) && Hurt(enemy, numbers.damage)) defeated.Add(enemy);
            return onBoss && boss.Open ? Damage * numbers.damage : 0f;
        }

        private static bool InShine(Enemy enemy, Vector2 from, float top) =>
            Mathf.Abs(enemy.Position.x - from.x) <= enemy.Radius + ShineRadius && enemy.Position.y + enemy.Radius > from.y && enemy.Position.y - enemy.Radius < top;

        /// <summary>It passes over a boss. Twin Flame alone already shortens those fights a lot.</summary>
        private void Sweep(Vector2 from, Tower tower, List<Enemy> defeated, float dt)
        {
            float before = Mathf.PingPong(_sweep, 1f);
            _sweep += dt / _tuning.beamSweepTime;
            float share = Mathf.PingPong(_sweep, 1f);
            if (Mathf.Floor(_sweep) != Mathf.Floor(_sweep - dt / _tuning.beamSweepTime))
                _swept.Clear(); // each swing hits everything once
            BeamFrom = from;
            BeamTo = BeamEnd(from, share);
            Vector2 last = BeamEnd(from, before);
            foreach (Enemy enemy in tower.Enemies)
            {
                if (!enemy.FairGame || enemy.Claimed || enemy.Shielded || !Crosses(from, last, BeamTo, enemy.Position, enemy.Radius) || !_swept.Add(enemy)) continue;
                if (Hurt(enemy, _tuning.beamDamage)) defeated.Add(enemy);
            }
        }

        private Vector2 BeamEnd(Vector2 from, float share)
        {
            float angle = Mathf.Lerp(-_tuning.beamWidest, _tuning.beamWidest, share) * Mathf.Deg2Rad;
            return from + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * _tuning.sparkRange;
        }

        private static bool Crosses(Vector2 from, Vector2 last, Vector2 now, Vector2 at, float radius) =>
            Tower.Blocks(at, radius, from, now) || Tower.Blocks(at, radius, from, last);

        /// <param name="times">How many sparks it is worth.</param>
        /// <returns>True when it is defeated.</returns>
        private bool Hurt(Enemy enemy, float times)
        {
            if (!enemy.Damage(Damage * times)) return false;
            enemy.Gone = true;
            return true;
        }

        /// <summary>The Wildfire wick: a kill throws a spark to each side.</summary>
        public void Burst(Vector2 at, Heat heat)
        {
            Add(at, new Vector2(-1f, 1f).normalized, BurstLife, heat, 1f);
            Add(at, new Vector2(1f, 1f).normalized, BurstLife, heat, 1f);
        }

        /// <summary>However slanted, it climbs as fast as a straight one. So he never outruns it, and it ends at the top of the range.</summary>
        private void Aim(Vector2 at, float degrees, Heat heat, float power, bool bounces = false) =>
            Add(at, new Vector2(Mathf.Tan(degrees * Mathf.Deg2Rad), 1f), (_tuning.sparkRange - _tuning.heroHalfHeight) / _tuning.sparkSpeed, heat, power, bounces);

        private void Add(Vector2 at, Vector2 direction, float life, Heat heat, float power, bool bounces = false) =>
            _sparks.Add(new Spark { Position = at, Velocity = direction * _tuning.sparkSpeed, Life = life, Power = power, Pierces = heat == Heat.White, Bounces = bounces });

        private void Bounce(ref Spark spark)
        {
            float past = Mathf.Abs(spark.Position.x) - _tuning.shaftHalfWidth;
            if (past <= 0f) return;
            spark.Position.x -= 2f * past * Mathf.Sign(spark.Position.x);
            spark.Velocity.x = -spark.Velocity.x;
        }

        private bool HitSomething(ref Spark spark, Tower tower, List<Enemy> defeated)
        {
            for (int i = 0; i < tower.Enemies.Count; i++)
            {
                Enemy enemy = tower.Enemies[i];
                if (enemy.Gone || enemy == spark.LastHit || !enemy.Touches(spark.Position, SparkRadius)) continue;
                if (enemy.Claimed) continue;
                if (enemy.Type == EnemyKind.FalseRing) continue; // as through a real ring, or sparks would spot the liar for him
                if (enemy.Type == EnemyKind.Thornball || enemy.Shielded) return true;
                if (Hurt(enemy, spark.Power)) defeated.Add(enemy);
                if (!spark.Pierces) return true;
                spark.LastHit = enemy;
            }
            return false;
        }
    }
}
