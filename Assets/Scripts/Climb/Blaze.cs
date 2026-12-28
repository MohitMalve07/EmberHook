using UnityEngine;

namespace EmberHook
{
    /// <summary>The living fire below. It climbs, never trails far behind, and can be fed.</summary>
    public sealed class Blaze
    {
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

        /// <returns>True when this meal makes it burp a treasure.</returns>
        public bool Eat()
        {
            Y -= _tuning.blazeShove;
            _extraGap += _tuning.blazeShove; // or the maximum gap would undo the shove at once
            return ++Meals % _tuning.mealsPerBurp == 0;
        }
    }
}
