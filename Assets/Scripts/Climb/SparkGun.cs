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
            public float EndY;
            public bool Pierces;
            public Enemy LastHit;
        }

        private const float SparkRadius = 0.1f;
        private readonly ClimbTuning _tuning;
        private readonly List<Spark> _sparks = new();
        private float _wait;

        public IReadOnlyList<Spark> Sparks => _sparks;
        public int Fired { get; private set; }

        public SparkGun(ClimbTuning tuning) => _tuning = tuning;

        /// <param name="defeated">Filled with the enemies that sparks defeated in this step.</param>
        public void Step(Vector2 from, Heat heat, Tower tower, List<Enemy> defeated, float dt)
        {
            defeated.Clear();
            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                Spark spark = _sparks[i];
                spark.Position += Vector2.up * (_tuning.sparkSpeed * dt);
                bool spent = spark.Position.y > spark.EndY || HitSomething(ref spark, tower, defeated);
                if (spent) _sparks.RemoveAt(i);
                else _sparks[i] = spark;
            }

            _wait -= dt;
            if (_wait > 0f) return;
            _wait += _tuning.sparkInterval / (heat >= Heat.Bright ? _tuning.brightFireRate : heat == Heat.Warm ? _tuning.warmFireRate : 1f);
            Fired++;
            Vector2 muzzle = from + Vector2.up * _tuning.heroHalfHeight;
            _sparks.Add(new Spark { Position = muzzle, EndY = from.y + _tuning.sparkRange, Pierces = heat == Heat.White });
        }

        private bool HitSomething(ref Spark spark, Tower tower, List<Enemy> defeated)
        {
            for (int i = 0; i < tower.Enemies.Count; i++)
            {
                Enemy enemy = tower.Enemies[i];
                if (enemy.Gone || enemy == spark.LastHit || !enemy.Touches(spark.Position, SparkRadius)) continue;
                if (enemy.Claimed) continue;
                if (enemy.Type == EnemyKind.Thornball || enemy.Shielded) return true;
                if (enemy.Damage(_tuning.sparkDamage))
                {
                    enemy.Gone = true;
                    defeated.Add(enemy);
                }
                if (!spark.Pierces) return true;
                spark.LastHit = enemy;
            }
            return false;
        }
    }
}
