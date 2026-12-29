using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>What all bosses share: health, the attack clock, the parts to hook, and hazards that fill whole lanes.</summary>
    public abstract class Boss
    {
        public const float ColumnHalfWidth = 1.1f;

        protected readonly ClimbTuning Tuning;
        private float _timer;

        /// <summary>The bottom of the arena, where the Blaze waits.</summary>
        public float Bottom { get; }
        public float Health { get; private set; }
        public float HealthShare => Mathf.Max(0f, Health / MostHealth);
        /// <summary>Below 45% health: faster, with one more attack.</summary>
        public bool Angry => HealthShare < Tuning.bossAngryShare;
        public bool Beaten => Health <= 0f;
        /// <summary>The weak point is bare. Only then do sparks hurt.</summary>
        public bool Open { get; protected set; }

        /// <summary>0 for none. The third one waits until it is angry.</summary>
        public int AttackNumber { get; private set; }
        /// <summary>True while the attack is only announced and cannot hurt yet.</summary>
        public bool Warning { get; private set; }
        /// <summary>For an attack that fills two of the three lanes.</summary>
        public int SafeLane { get; private set; }
        protected int Announced { get; private set; }

        public abstract string Name { get; }
        public abstract Vector2 Center { get; }
        /// <summary>Everything the hook can take from it.</summary>
        public abstract IReadOnlyList<HookTarget> Targets { get; }
        /// <summary>Where a ring appears when it is beaten.</summary>
        public abstract Vector2 WayOut { get; }

        protected abstract float MostHealth { get; }
        protected abstract Vector2 HalfSize { get; }

        protected Boss(float bottom, ClimbTuning tuning)
        {
            Tuning = tuning;
            Bottom = bottom;
            Health = MostHealth;
            _timer = tuning.bossAttackEvery;
        }

        /// <param name="hooked">What the rope is on. The weak point never closes on a hero who is already on the way in.</param>
        public void Step(Vector2 hero, HookTarget hooked, float dt)
        {
            if (Beaten) return;
            if (Angry) dt *= Tuning.bossAngrySpeed;

            StepBody(hooked, dt);
            _timer -= dt;
            if (AttackNumber == 0)
            {
                if (_timer <= 0f) Announce(hero);
            }
            else if (Warning)
            {
                if (_timer > 0f) return;
                Warning = false;
                _timer = AttackTime;
                Begin(hero);
            }
            else
            {
                During(dt);
                if (_timer <= 0f) EndAttack();
            }
        }

        /// <summary>The hook pulled something loose.</summary>
        public abstract void Pull(HookTarget part);

        /// <returns>True when this beats it.</returns>
        public bool Damage(float amount)
        {
            if (Beaten) return false;
            Health -= amount;
            if (!Beaten) return false;
            foreach (HookTarget part in Targets) part.Gone = true;
            AttackNumber = 0;
            ClearHazards();
            return true;
        }

        /// <summary>It stops sparks here, and they only hurt it while it is open.</summary>
        public bool Covers(Vector2 point) => !Beaten && Shapes.BoxGap(Center, HalfSize, point, Vector2.zero) <= 0f;

        /// <summary>Distance from the hero to the nearest thing that hurts right now. 0 is a hit.</summary>
        public abstract float Gap(Vector2 hero, Vector2 half);

        /// <summary>For the current attack.</summary>
        protected abstract float WarningTime { get; }
        protected abstract float AttackTime { get; }
        /// <summary>The next one in turn, unless it cannot be done right now.</summary>
        protected virtual int Choose(int next) => next;
        protected abstract void StepBody(HookTarget hooked, float dt);
        protected abstract void Aim(Vector2 hero);
        protected abstract void Begin(Vector2 hero);
        protected abstract void During(float dt);
        protected abstract void ClearHazards();

        protected void EndAttack()
        {
            AttackNumber = 0;
            Warning = false;
            _timer = Tuning.bossAttackEvery;
        }

        /// <summary>Distance to the two hot lanes, from the arena's bottom up to this height.</summary>
        protected float LaneGap(Vector2 hero, Vector2 half, float height)
        {
            float gap = float.MaxValue;
            for (int lane = 0; lane < WickRow.Lanes; lane++)
            {
                if (lane == SafeLane) continue;
                var middle = new Vector2(WickRow.LaneX(lane, Tuning.shaftHalfWidth), Bottom + height / 2f);
                gap = Mathf.Min(gap, Shapes.BoxGap(hero, half, middle, new Vector2(ColumnHalfWidth, height / 2f)));
            }
            return gap;
        }

        private void Announce(Vector2 hero)
        {
            AttackNumber = Choose(1 + Announced % (Angry ? 3 : 2));
            Announced++;
            Warning = true;
            _timer = WarningTime;
            // The safe lane is always next to the hero, never under them.
            int lane = WickRow.LaneAt(hero.x, Tuning.shaftHalfWidth);
            SafeLane = lane != 1 ? 1 : Announced % 2 == 0 ? 0 : 2;
            Aim(hero);
        }
    }
}
