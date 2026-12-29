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
        private float _catchIn = float.MaxValue;
        private bool _onRope;
        private SeededRng _rng;

        /// <summary>Seconds between a launch and the next tap.</summary>
        public float Rhythm = 0.6f;
        public float TapGap;
        public bool Steers = true;
        public bool LikesEnemies;
        /// <summary>With a chain of 3 or more, drops onto a brazier in reach instead of climbing on.</summary>
        public bool Banks;

        /// <summary>Taps every TapGap seconds, whether something is framed or not.</summary>
        public bool Blind;
        /// <summary>Also taps as he reaches each target, off by up to this many seconds. Negative: never tries.</summary>
        public float CatchError = -1f;
        /// <summary>Hooks an enemy he is about to touch, or steers around it.</summary>
        public bool Wary;

        public ClimbBot(ClimbTuning tuning) => _tuning = tuning;

        public ClimbRun Play(uint seed, float limit = 90f, System.Func<ClimbRun, bool> until = null, IReadOnlyList<FallenLantern> lanterns = null, bool opening = false)
        {
            var run = new ClimbRun(seed, _tuning, lanterns, opening);
            Play(run, limit, until);
            return run;
        }

        public void Play(ClimbRun run, float limit, System.Func<ClimbRun, bool> until = null)
        {
            _rng = new SeededRng(run.Seed);
            // The clock waits for the first hook, so a bot that never hooks needs this limit too. Without it the Editor freezes.
            int steps = Mathf.CeilToInt(2f * limit / ClimbRun.StepTime);
            for (int i = 0; i < steps && !run.Ended && run.Seconds < limit; i++)
            {
                run.Step(Decide(run));
                if (until != null && until(run)) break;
            }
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
                bool soup = run.Fight != null && DodgeBlob(run, out steer);
                if (soup) _air = Mathf.Min(_air, Rhythm - ClimbRun.StepTime); // waits for the soup to pass
                else if (run.Fight != null && Dodge(run, out float away)) steer = away;
                else if (goal != null) 
                {
                    // Drifts under it, then points at it for the tap.
                    Vector2 to = goal.Position - hero.Position;
                    bool pointing = _air >= Rhythm - ReadTime;
                    steer = Mathf.Clamp(pointing ? Vector2.SignedAngle(to, Vector2.up) / _tuning.maxAimAngle : to.x / 2f, -1f, 1f);
                }
            }
            if (Blind)
            {
                if (_sinceTap < TapGap) return new ClimbInput { Steer = steer, Aim = steer };
                _sinceTap = 0f;
                return new ClimbInput { Steer = steer, Aim = steer, HookPressed = true };
            }
            if (Catch(hero)) return new ClimbInput { Steer = steer, Aim = steer, HookPressed = true };
            if (Wary && hero.State == HookState.Ready && Ahead(run) is Enemy near)
            {
                if (hero.Framed == near && !hero.FrameBlocked && !hero.Recharging) return new ClimbInput { Steer = steer, Aim = steer, HookPressed = true };
                float side = hero.Position.x < near.Position.x ? -1f : 1f;
                if (near.Hookable && near.Position.y > hero.Position.y) return new ClimbInput { Steer = side, Aim = -side * 0.5f };
                steer = side;
            }
            bool press = _seen != null && !hero.Recharging && !(Steers && hero.FrameBlocked) && _air >= Rhythm
                && _seenFor >= Mathf.Min(Rhythm, ReadTime) && _sinceTap >= TapGap;
            if (press) _sinceTap = 0f;
            return new ClimbInput { Steer = steer, Aim = steer, HookPressed = press };
        }

        private static Enemy Ahead(ClimbRun run)
        {
            const float look = 0.3f;
            foreach (Enemy enemy in run.Tower.Enemies)
            {
                if (enemy.Gone) continue;
                for (float t = 0f; t <= look; t += 0.05f)
                    if (Vector2.Distance(run.Hero.Position + run.Hero.Velocity * t, enemy.Position) < enemy.Radius + 0.6f) return enemy;
            }
            return null;
        }

        /// <summary>Aims a tap at the moment he reaches the target. Once for each rope.</summary>
        private bool Catch(Climber hero)
        {
            if (CatchError < 0f) return false;
            bool onRope = hero.State == HookState.Zipping;
            if (onRope && !_onRope)
                _catchIn = Vector2.Distance(hero.Position, hero.Hooked.Position) / _tuning.zipSpeed + (_rng.NextFloat() * 2f - 1f) * CatchError;
            _onRope = onRope;
            _catchIn -= ClimbRun.StepTime;
            if (_catchIn > 0f) return false;
            _catchIn = float.MaxValue;
            return true;
        }

        private HookTarget Goal(ClimbRun run)
        {
            Vector2 from = run.Hero.Position;
            HookTarget best = null;
            float bestScore = float.MinValue;
            foreach (HookTarget target in run.Tower.Targets)
            {
                if (!target.Available || target.Position.y <= from.y || Vector2.Distance(target.Position, from) > run.Hero.Reach) continue;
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

        /// <summary>Leaves the side of the arm, and heads for the lane that stays cool.</summary>
        private bool Dodge(ClimbRun run, out float steer)
        {
            Stockpot boss = run.Fight;
            float x = run.Hero.Position.x;
            steer = 0f;
            if (boss.Attack == PotAttack.ArmSlam) steer = x * boss.ArmSide > -1f ? -boss.ArmSide : 0f;
            else if (boss.Attack == PotAttack.BoilOver) steer = Mathf.Clamp(WickRow.LaneX(boss.SafeLane, _tuning.shaftHalfWidth) - x, -1f, 1f);
            else return false;
            return true;
        }

        private static bool DodgeBlob(ClimbRun run, out float steer)
        {
            steer = 0f;
            foreach (Stockpot.Blob blob in run.Fight.Blobs)
            {
                float drop = blob.Position.y - run.Hero.Position.y;
                float rise = blob.Velocity.y;
                float root = rise * rise + 2f * Stockpot.BlobGravity * drop;
                if (root < 0f) continue; // it no longer gets this high
                float x = run.Hero.Position.x - (blob.Position.x + blob.Velocity.x * (rise + Mathf.Sqrt(root)) / Stockpot.BlobGravity);
                if (Mathf.Abs(x) > 1f) continue;
                steer = x < 0f ? -1f : 1f;
                return true;
            }
            return false;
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
