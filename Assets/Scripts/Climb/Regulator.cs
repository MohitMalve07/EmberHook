using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    public enum OwlAttack { None, Weights, Pendulum, Feathers }

    /// <summary>The Clockwork boss, an owl with a clock face. The gear in its chest can only be hooked while the hands line up.</summary>
    public sealed class Regulator : Boss
    {
        public sealed class Weight
        {
            public Vector2 Position;
        }

        public sealed class Feather
        {
            public Vector2 Position;
            public Vector2 Velocity;
        }

        public const float FeatherRadius = 0.3f;
        public const float BobRadius = 0.8f;
        public static readonly Vector2 WeightHalfSize = new(0.9f, 0.6f);
        private const float BodyY = 15f;
        private const float HazardTop = 12.2f; // below the body, so a strike is safe
        private const float PivotY = 24f;
        private const float SwingFrom = 5.6f; // beyond the wall
        private const float LowestSwing = 2f;
        private const float HighestSwing = 10f;
        private const float FeatherFan = 25f;
        private const float FlattestFeather = 50f; // degrees off straight down

        private readonly List<Weight> _weights = new();
        private readonly List<Feather> _feathers = new();
        private float _clock;
        private float _attackTime;
        private int _dropped;
        private float _swingLength;

        public override string Name => "Regulator";
        public override IReadOnlyList<HookTarget> Targets { get; }
        public override Vector2 WayOut => Home;
        protected override Vector2 Home => new(0f, Bottom + BodyY);
        /// <summary>Hardly up: his eyes are right under the health bar.</summary>
        protected override Vector2 MostShift => new(0.7f, 0.1f);
        /// <summary>He looks where it starts, and follows the pendulum across.</summary>
        protected override float Lean => Attack == OwlAttack.Weights ? -WeightWay : Attack == OwlAttack.Pendulum ? Warning ? -SwingWay : SwingWay : base.Lean;
        protected override float MostHealth => Tuning.regulatorHealth;
        protected override Vector2 HalfSize => new(2.6f, 2.2f);

        public HookTarget Chest { get; }
        public OwlAttack Attack => (OwlAttack)AttackNumber;
        public IReadOnlyList<Weight> Weights => _weights;
        public IReadOnlyList<Feather> Feathers => _feathers;
        /// <summary>1 drops the weights from left to right, -1 from right to left.</summary>
        public int WeightWay { get; private set; }
        /// <summary>1 swings to the right, -1 to the left.</summary>
        public int SwingWay { get; private set; }
        public bool Swinging => Attack == OwlAttack.Pendulum && !Warning;
        public Vector2 Pivot => new(0f, Bottom + PivotY);
        /// <summary>How often the hands have met. Grows smoothly, so the picture never jumps.</summary>
        public float Meetings => _clock / Tuning.regulatorLineUpEvery;
        /// <summary>How far the minute hand is ahead of the hour hand, from 0 to 1 turn. They line up at 0.</summary>
        public float HandGap => Mathf.Repeat(Meetings, 1f);

        public Regulator(float bottom, ClimbTuning tuning) : base(bottom, tuning)
        {
            Chest = new HookTarget(new Vector2(0f, bottom + BodyY), TargetKind.BossWeakPoint) { Hidden = true };
            Targets = new[] { Chest };
            _clock = tuning.regulatorOpenTime; // just closed, so he sees the hands come together
        }

        /// <summary>The lane that gets the first, second or third weight, from 0.</summary>
        public int WeightLane(int turn) => WeightWay > 0 ? turn : WickRow.Lanes - 1 - turn;

        /// <param name="share">0 where the swing starts, 1 where it ends.</param>
        public Vector2 BobAt(float share)
        {
            float widest = Mathf.Asin(SwingFrom / _swingLength);
            float angle = -SwingWay * widest * Mathf.Cos(share * Mathf.PI);
            return Pivot + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * _swingLength;
        }

        public Vector2 Bob => BobAt(Mathf.Clamp01(_attackTime / Tuning.regulatorSwingTime));

        protected override void PlaceParts() => Chest.Position = Center;

        /// <summary>Nothing on it comes loose.</summary>
        public override void Pull(HookTarget part) { }

        public override float Gap(Vector2 hero, Vector2 half)
        {
            float gap = float.MaxValue;
            foreach (Weight weight in _weights) gap = Mathf.Min(gap, Shapes.BoxGap(hero, half, weight.Position, WeightHalfSize));
            foreach (Feather feather in _feathers) gap = Mathf.Min(gap, RoundGap(hero, half, feather.Position, FeatherRadius));
            if (Swinging) gap = Mathf.Min(gap, RoundGap(hero, half, Bob, BobRadius));
            return gap;
        }

        private static float RoundGap(Vector2 hero, Vector2 half, Vector2 at, float radius) =>
            Mathf.Max(0f, Shapes.BoxGap(hero, half, at, Vector2.zero) - radius);

        protected override float WarningTime => Attack == OwlAttack.Weights ? Tuning.regulatorWeightWarning
            : Attack == OwlAttack.Pendulum ? Tuning.regulatorSwingWarning : Tuning.regulatorFeatherWarning;

        protected override float AttackTime => Attack == OwlAttack.Weights ? Tuning.regulatorWeightEvery * WickRow.Lanes
            : Attack == OwlAttack.Pendulum ? Tuning.regulatorSwingTime : 0f;

        protected override void StepBody(HookTarget hooked, float dt)
        {
            if (hooked != Chest) _clock += dt; // the hands wait for a hero who was in time
            // Open for the same time before and after the hands meet.
            float share = Tuning.regulatorOpenTime / Tuning.regulatorLineUpEvery / 2f;
            Open = hooked == Chest || HandGap < share || HandGap > 1f - share;
            Chest.Hidden = !Open;

            for (int i = _weights.Count - 1; i >= 0; i--)
            {
                _weights[i].Position += Vector2.down * (Tuning.regulatorWeightSpeed * dt);
                if (_weights[i].Position.y < Bottom) _weights.RemoveAt(i);
            }
            for (int i = _feathers.Count - 1; i >= 0; i--)
            {
                Feather feather = _feathers[i];
                feather.Position += feather.Velocity * dt;
                if (feather.Position.y < Bottom || Mathf.Abs(feather.Position.x) > Tuning.shaftHalfWidth) _feathers.RemoveAt(i);
            }
        }

        protected override void Aim(Vector2 hero)
        {
            WeightWay = hero.x < 0f ? -1 : 1; // the far side falls first, and his own side last
            SwingWay = hero.x < 0f ? -1 : 1;
            _swingLength = PivotY - Mathf.Clamp(hero.y - Bottom, LowestSwing, HighestSwing);
        }

        protected override void Begin(Vector2 hero)
        {
            _attackTime = 0f;
            _dropped = 0;
            if (Attack != OwlAttack.Feathers) return;
            Vector2 from = Center + Vector2.down * (BodyY - HazardTop);
            float aim = Mathf.Clamp(Vector2.SignedAngle(Vector2.down, hero - from), -FlattestFeather, FlattestFeather);
            for (int i = -1; i <= 1; i++)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, aim + i * FeatherFan) * Vector2.down;
                _feathers.Add(new Feather { Position = from, Velocity = way * Tuning.regulatorFeatherSpeed });
            }
        }

        protected override void During(float dt)
        {
            if (Attack == OwlAttack.Weights && _dropped < WickRow.Lanes && _attackTime >= _dropped * Tuning.regulatorWeightEvery)
                _weights.Add(new Weight { Position = new Vector2(WickRow.LaneX(WeightLane(_dropped++), Tuning.shaftHalfWidth), Bottom + HazardTop) });
            _attackTime += dt;
        }

        protected override void ClearHazards()
        {
            _weights.Clear();
            _feathers.Clear();
        }
    }
}
