using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>What all bosses share: health, the attack clock, the parts to hook, and hazards that fill whole lanes.</summary>
    public abstract class Boss
    {
        public const float ColumnHalfWidth = 1.1f;

        protected readonly ClimbTuning Tuning;
        private const float BobRate = 2.2f;
        private const float BobShare = 0.35f;
        private const float DriftShare = 0.8f; // it leans the rest of the way for an attack
        private const float Recoil = 4f; // units a second, for a full strike
        private float _timer;
        private Vector2 _speed;
        private float _side = 1f;
        private float _bob;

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
        /// <summary>Where it is now. Only its body moves: what its attacks fill never does.</summary>
        public Vector2 Center => Home + Shift;
        public Vector2 Shift { get; protected set; }
        /// <summary>Everything the hook can take from it.</summary>
        public abstract IReadOnlyList<HookTarget> Targets { get; }
        /// <summary>Where a ring appears when it is beaten.</summary>
        public abstract Vector2 WayOut { get; }

        protected abstract float MostHealth { get; }
        protected abstract Vector2 Home { get; }
        /// <summary>How far it can go to both sides, and up. Never down, where the attacks begin and a strike must be safe.</summary>
        protected abstract Vector2 MostShift { get; }
        /// <summary>Something holds it in the middle.</summary>
        protected virtual bool Anchored => false;
        /// <summary>The side it leans to for the current attack: -1, 0 or 1.</summary>
        protected virtual float Lean => _side;
        protected virtual bool Rearing => Warning;
        /// <summary>How high it rears up for the current attack.</summary>
        protected virtual float Rise => MostShift.y;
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

            Move(hooked, dt);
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

        /// <summary>Drifts from side to side, rears up before an attack and leans into it. It holds still for a hero on the way in.</summary>
        private void Move(HookTarget hooked, float dt)
        {
            if (Tuning.bossDrift <= 0f) return;
            foreach (HookTarget part in Targets)
                if (part == hooked)
                {
                    _speed = Vector2.zero;
                    return;
                }
            _bob += dt * BobRate;
            var goal = new Vector2(MostShift.x * (AttackNumber != 0 ? Lean : _side * DriftShare), Rearing ? Rise : MostShift.y * BobShare * (1f + Mathf.Sin(_bob)) / 2f);
            if (Anchored) goal = Vector2.zero;
            Vector2 shift = Vector2.SmoothDamp(Shift, goal * Tuning.bossDrift, ref _speed, Tuning.bossDriftTime, Mathf.Infinity, dt);
            Shift = new Vector2(shift.x, Mathf.Max(0f, shift.y));
            PlaceParts();
        }

        /// <summary>Puts everything the hook can take back on the body.</summary>
        protected abstract void PlaceParts();

        /// <summary>The hook pulled something loose.</summary>
        public abstract void Pull(HookTarget part);

        /// <returns>True when this beats it.</returns>
        public bool Damage(float amount)
        {
            if (Beaten) return false;
            Health -= amount;
            _speed.y += Recoil * Tuning.bossDrift * Mathf.Min(1f, amount / Tuning.strikeDamage);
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
            if (!Open) _side = -_side; // open, it stays where he can strike it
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
