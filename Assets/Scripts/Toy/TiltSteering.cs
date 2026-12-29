using UnityEngine;

namespace EmberHook
{
    /// <summary>
    /// Turns the pull of gravity on the phone into steering. Only the lean to the left or right counts,
    /// so it steers the same upright, leaned back, flat on a table or held overhead.
    /// </summary>
    public sealed class TiltSteering
    {
        /// <summary>A center further out leaves no room to lean that way.</summary>
        private const float MostCenter = 45f;
        private const float LeastPull = 0.1f; // a falling phone feels nothing

        private readonly ClimbTuning _tuning;
        private Vector3 _pull;

        /// <summary>Degrees from level, positive with the right edge down.</summary>
        public float Lean => Mathf.Asin(Mathf.Clamp(_pull.normalized.x, -1f, 1f)) * Mathf.Rad2Deg;

        public TiltSteering(ClimbTuning tuning) => _tuning = tuning;

        /// <param name="acceleration">In g and screen directions, as the Input System gives it: (0, -1, 0) for an upright phone.</param>
        public void Feel(Vector3 acceleration, float dt)
        {
            if (acceleration.magnitude < LeastPull) return;
            // The first reading counts at once, or the hero would drift while it settles.
            _pull = _pull == Vector3.zero ? acceleration : Vector3.Lerp(_pull, acceleration, 1f - Mathf.Exp(-dt / _tuning.tiltSmoothing));
        }

        /// <summary>The lean he holds now, as a new center.</summary>
        public float Center() => Mathf.Clamp(Lean, -MostCenter, MostCenter);

        /// <returns>-1 full left, 1 full right.</returns>
        public float Steer(float center, int level)
        {
            float off = Lean - center;
            float full = _tuning.tiltFull[Mathf.Clamp(level, 0, _tuning.tiltFull.Length - 1)];
            return Mathf.Sign(off) * Mathf.InverseLerp(_tuning.tiltDeadZone, full, Mathf.Abs(off));
        }
    }
}
