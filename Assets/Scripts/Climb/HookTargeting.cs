using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    public static class HookTargeting
    {
        /// <summary>
        /// Picks what the next tap will hook: the target closest to the steering direction, or the nearest one above
        /// with no steering. Never far from the aim, so he hooks only where the player points. Null when nothing is there.
        /// </summary>
        /// <param name="aim">Steering from -1 to 1. It tilts the aim from straight up toward that side.</param>
        /// <param name="framed">The target shown now. It wins near ties so the frame does not flicker.</param>
        /// <param name="ignore">The target being used, which cannot be picked again yet.</param>
        public static HookTarget Pick(IReadOnlyList<HookTarget> targets, Vector2 from, float aim,
            HookTarget framed, HookTarget ignore, float reach, ClimbTuning tuning)
        {
            bool steering = Mathf.Abs(aim) >= tuning.steerAimThreshold;
            float tilt = aim * tuning.maxAimAngle * Mathf.Deg2Rad;
            var aimDirection = new Vector2(Mathf.Sin(tilt), Mathf.Cos(tilt));

            HookTarget best = null;
            float bestScore = float.MaxValue;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < targets.Count; i++)
            {
                HookTarget target = targets[i];
                if (target == ignore || !target.Available) continue;
                Vector2 offset = target.Position - from;
                float distance = offset.magnitude;
                if (offset.y < 0f || distance > reach) continue;

                float off = Vector2.Angle(aimDirection, offset);
                if (off > tuning.maxAimError) continue;
                float score = steering ? off : distance;
                if (target == framed) score *= 1f - tuning.switchMargin;
                if (score > bestScore || (score == bestScore && distance >= bestDistance)) continue;

                best = target;
                bestScore = score;
                bestDistance = distance;
            }
            return best;
        }
    }
}
