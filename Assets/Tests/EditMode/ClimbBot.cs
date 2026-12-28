using System.Collections.Generic;
using UnityEngine;

namespace EmberHook.Tests
{
    /// <summary>A simple player. It shows whether things work and can be climbed, never whether they are fun.</summary>
    internal sealed class ClimbBot
    {
        private const float ReadTime = 0.15f;
        private readonly ClimbTuning _tuning;
        private HookTarget _seen;
        private float _seenFor;
        private float _air;
        private float _sinceTap;

        /// <summary>Seconds between a launch and the next tap.</summary>
        public float Rhythm = 0.6f;
        public float TapGap;
        public bool Steers = true;
        public bool LikesEnemies;
        /// <summary>With a chain of 3 or more, drops onto a brazier in reach instead of climbing on.</summary>
        public bool Banks;

        public ClimbBot(ClimbTuning tuning) => _tuning = tuning;

        public ClimbRun Play(uint seed, float limit = 90f, System.Func<ClimbRun, bool> until = null, IReadOnlyList<FallenLantern> lanterns = null)
        {
            var run = new ClimbRun(seed, _tuning, lanterns);
            while (!run.Ended && run.Seconds < limit)
            {
                run.Step(Decide(run));
                if (until != null && until(run)) break;
            }
            return run;
        }

        private ClimbInput Decide(ClimbRun run)
        {
            Climber hero = run.Hero;
            _seenFor = hero.Framed == _seen ? _seenFor + ClimbRun.StepTime : 0f;
            _seen = hero.Framed;
            _air = hero.State == HookState.Ready ? _air + ClimbRun.StepTime : 0f;
            _sinceTap += ClimbRun.StepTime;

            Ledge fire = Banks && hero.Chain >= _tuning.brazierMinChain && !hero.Grounded ? BrazierBelow(run) : null;
            if (fire != null)
            {
                float toFire = Mathf.Clamp((fire.Top.x - hero.Position.x) * 2f, -1f, 1f);
                return new ClimbInput { Steer = toFire, Aim = toFire };
            }

            float steer = 0f;
            if (Steers)
            {
                HookTarget goal = Goal(run);
                if (goal != null) steer = Mathf.Clamp((goal.Position.x - hero.Position.x) / 2f, -1f, 1f);
            }
            bool press = _seen != null && !(Steers && hero.FrameBlocked) && _air >= Rhythm
                && _seenFor >= Mathf.Min(Rhythm, ReadTime) && _sinceTap >= TapGap;
            if (press) _sinceTap = 0f;
            return new ClimbInput { Steer = steer, Aim = steer, HookPressed = press };
        }

        private HookTarget Goal(ClimbRun run)
        {
            Vector2 from = run.Hero.Position;
            HookTarget best = null;
            float bestScore = float.MinValue;
            foreach (HookTarget target in run.Tower.Targets)
            {
                if (target.Gone || target.Position.y <= from.y || Vector2.Distance(target.Position, from) > _tuning.hookReach) continue;
                if (run.Tower.RopeBlocked(from, target.Position)) continue;
                float score = target.Position.y;
                if (target.Kind >= TargetKind.FallenLantern) score += 200f;
                else if (LikesEnemies && target.Kind == TargetKind.Enemy) score += 100f;
                if (score <= bestScore) continue;
                best = target;
                bestScore = score;
            }
            return best;
        }

        private static Ledge BrazierBelow(ClimbRun run)
        {
            foreach (Ledge ledge in run.Tower.Ledges)
            {
                float drop = run.Hero.FeetY - ledge.Top.y;
                if (ledge.Brazier && !ledge.Lit && drop > 0f && drop < 5f) return ledge;
            }
            return null;
        }
    }
}
