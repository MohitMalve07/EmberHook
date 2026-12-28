using UnityEngine;

namespace EmberHook
{
    /// <summary>One climb: the tower, the hero and the rising line. Ends when the line reaches the hero's feet.</summary>
    public sealed class ClimbRun
    {
        public const float StepTime = 1f / 60f;
        private const float BuildAhead = 40f;
        private const float KeepBelow = 4f;

        private readonly ClimbTuning _tuning;
        private readonly float _startY;

        public uint Seed { get; }
        public Tower Tower { get; }
        public Climber Hero { get; }
        public float LineY { get; private set; }
        public float Seconds { get; private set; }
        public bool Started { get; private set; }
        public bool Ended { get; private set; }

        /// <summary>Best height so far, in meters.</summary>
        public int Height { get; private set; }

        public ClimbRun(uint seed, ClimbTuning tuning)
        {
            Seed = seed;
            _tuning = tuning;
            _startY = tuning.heroHalfHeight;
            Tower = new Tower(seed, tuning);
            Hero = new Climber(new Vector2(0f, _startY), tuning);
            LineY = Hero.FeetY - tuning.lineStartGap;
            Tower.BuildTo(BuildAhead);
        }

        public void Step(in ClimbInput input)
        {
            if (Ended) return;

            Hero.Step(input, Tower, StepTime);
            Height = Mathf.Max(Height, Mathf.FloorToInt((Hero.Position.y - _startY) * _tuning.metersPerUnit));

            // The clock and the line wait for the first hook.
            Started |= Hero.Hooks > 0;
            if (!Started) return;
            Seconds += StepTime;
            LineY = Mathf.Max(LineY + _tuning.lineSpeedMeters / _tuning.metersPerUnit * StepTime,
                Hero.FeetY - _tuning.lineMaxGap);
            Ended = Hero.FeetY <= LineY;

            Tower.BuildTo(Hero.Position.y + BuildAhead);
            Tower.RemoveBelow(LineY - KeepBelow);
        }
    }
}
