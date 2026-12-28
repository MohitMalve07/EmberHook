using UnityEngine;

namespace EmberHook
{
    /// <summary>The living fire below. It climbs, never trails far behind, and can be fed.</summary>
    public sealed class Blaze
    {
        private const float WaitSpeed = 8f;
        private readonly ClimbTuning _tuning;
        private float _extraGap;

        public float Y { get; private set; }
        public int Meals { get; private set; }

        public Blaze(float feetY, ClimbTuning tuning)
        {
            _tuning = tuning;
            Y = feetY - tuning.blazeStartGap;
        }

        public void Step(float feetY, int tier, float dt)
        {
            float meters = _tuning.blazeSpeedMeters + _tuning.blazeSpeedPerTierMeters * tier;
            _extraGap = Mathf.Max(0f, _extraGap - _tuning.shoveRecovery * dt);
            Y = Mathf.Max(Y + meters / _tuning.metersPerUnit * dt, feetY - _tuning.blazeMaxGap - _extraGap);
        }

        /// <summary>During a boss fight it waits at the bottom of the arena.</summary>
        public void Wait(float y, float feetY, float dt)
        {
            Y = Mathf.MoveTowards(Y, y, WaitSpeed * dt);
            _extraGap = Mathf.Max(0f, feetY - Y - _tuning.blazeMaxGap); // or it would leap up when the fight ends
        }

        /// <returns>True when this meal makes it burp a treasure.</returns>
        public bool Eat(float shoveTimes = 1f)
        {
            float shove = _tuning.blazeShove * shoveTimes;
            Y -= shove;
            _extraGap += shove; // or the maximum gap would undo the shove at once
            return ++Meals % _tuning.mealsPerBurp == 0;
        }
    }
}
