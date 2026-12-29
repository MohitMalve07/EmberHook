using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>The Tallow lantern: one straight spark upward, by itself. Heat makes it faster, and White heat makes it pierce.</summary>
    public sealed class SparkGun
    {
        public struct Spark
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Life;
            public bool Pierces;
            public Enemy LastHit;
        }

        private const float SparkRadius = 0.1f;
        private const float TwinGap = 0.25f;
        private const float BurstLife = 0.2f;
        private readonly ClimbTuning _tuning;
        private readonly List<Spark> _sparks = new();
        private float _wait;

        public IReadOnlyList<Spark> Sparks => _sparks;
        public int Fired { get; private set; }
        /// <summary>The Twin Flame wick: two sparks side by side.</summary>
        public bool Twin { get; internal set; }
        public float Damage { get; internal set; }
        /// <summary>The Lighthouse fusion: at White heat a beam swings from wall to wall above him.</summary>
        public bool Lighthouse { get; internal set; }
        public bool Beaming { get; private set; }
        public Vector2 BeamFrom { get; private set; }
        public Vector2 BeamTo { get; private set; }

        private readonly HashSet<Enemy> _swept = new();
        private float _sweep;

        public SparkGun(ClimbTuning tuning)
        {
            _tuning = tuning;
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
                bool spent = spark.Life <= 0f || Mathf.Abs(spark.Position.x) > _tuning.shaftHalfWidth || HitSomething(ref spark, tower, defeated);
                if (!spent && tower.Boss != null && tower.Boss.Covers(spark.Position))
                {
                    if (tower.Boss.Open) bossDamage += Damage;
                    spent = true;
                }
                if (spent) _sparks.RemoveAt(i);
                else _sparks[i] = spark;
            }

            Beaming = Lighthouse && heat == Heat.White;
            if (Beaming) Sweep(from, tower, defeated, dt);

            _wait -= dt;
            if (_wait > 0f) return bossDamage;
            _wait += _tuning.sparkInterval / (heat >= Heat.Bright ? _tuning.brightFireRate : heat == Heat.Warm ? _tuning.warmFireRate : 1f);
            Fired++;
            Vector2 muzzle = from + Vector2.up * _tuning.heroHalfHeight;
            float life = (_tuning.sparkRange - _tuning.heroHalfHeight) / _tuning.sparkSpeed;
            if (Twin)
            {
                Add(muzzle + Vector2.left * TwinGap, Vector2.up, life, heat);
                Add(muzzle + Vector2.right * TwinGap, Vector2.up, life, heat);
            }
            else Add(muzzle, Vector2.up, life, heat);
            return bossDamage;
        }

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
            Add(at, new Vector2(-1f, 1f).normalized, BurstLife, heat);
            Add(at, new Vector2(1f, 1f).normalized, BurstLife, heat);
        }

        private void Add(Vector2 at, Vector2 direction, float life, Heat heat) =>
            _sparks.Add(new Spark { Position = at, Velocity = direction * _tuning.sparkSpeed, Life = life, Pierces = heat == Heat.White });

        private bool HitSomething(ref Spark spark, Tower tower, List<Enemy> defeated)
        {
            for (int i = 0; i < tower.Enemies.Count; i++)
            {
                Enemy enemy = tower.Enemies[i];
                if (enemy.Gone || enemy == spark.LastHit || !enemy.Touches(spark.Position, SparkRadius)) continue;
                if (enemy.Claimed) continue;
                if (enemy.Type == EnemyKind.FalseRing) continue; // as through a real ring, or sparks would spot the liar for him
                if (enemy.Type == EnemyKind.Thornball || enemy.Shielded) return true;
                if (Hurt(enemy, 1f)) defeated.Add(enemy);
                if (!spark.Pierces) return true;
                spark.LastHit = enemy;
            }
            return false;
        }
    }
}
