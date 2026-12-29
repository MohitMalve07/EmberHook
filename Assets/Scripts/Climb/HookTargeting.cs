using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    public static class HookTargeting
    {
        /// <summary>
        /// Picks what the next tap will hook: the nearest target above him, so he chooses by moving under one.
        /// The boss is big, so his parts count from any side. Null when nothing is in reach.
        /// </summary>
        /// <param name="framed">The target shown now. It wins near ties so the frame does not flicker.</param>
        /// <param name="ignore">The target being used, which cannot be picked again yet.</param>
        /// <param name="angle">How many degrees off straight up a target may be.</param>
        public static HookTarget Pick(IReadOnlyList<HookTarget> targets, Vector2 from,
            HookTarget framed, HookTarget ignore, float reach, float angle, ClimbTuning tuning)
        {
            HookTarget best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < targets.Count; i++)
            {
                HookTarget target = targets[i];
                if (target == ignore || !target.Available) continue;
                Vector2 offset = target.Position - from;
                float score = offset.magnitude;
                if (offset.y < 0f || score > reach) continue;
                bool boss = target.Kind is TargetKind.BossPart or TargetKind.BossWeakPoint;
                if (!boss && Vector2.Angle(Vector2.up, offset) > angle) continue;
                if (target == framed) score *= 1f - tuning.switchMargin;
                if (score >= bestScore) continue;

                best = target;
                bestScore = score;
            }
            return best;
        }
    }
}
