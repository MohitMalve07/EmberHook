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

        /// <summary>Steers to a candle nearby when he lost a flame.</summary>
        public bool WantsCandles;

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
                return new ClimbInput { Steer = toFire };
            }

            float steer = 0f;
            if (Steers)
            {
                HookTarget goal = Goal(run);
                bool soup = run.Fight != null && (DodgeBlob(run, out steer) || DodgePage(run, out steer) || DodgeDrop(run, out steer));
                if (soup) _air = Mathf.Min(_air, Rhythm - ClimbRun.StepTime); // waits for the soup to pass
                else if (run.Fight != null && Dodge(run, out float away)) steer = away;
                else if (goal != null) steer = Mathf.Clamp((goal.Position.x - hero.Position.x) / 2f, -1f, 1f);
            }
            if (WantsCandles && run.Fight == null && run.Flames < run.MostFlames)
                foreach (Vector2 candle in run.Candles)
                    if (candle.y - hero.Position.y is > -1.5f and < 5f) steer = Mathf.Clamp((candle.x - hero.Position.x) / 2f, -1f, 1f);
            if (Blind)
            {
                if (_sinceTap < TapGap) return new ClimbInput { Steer = steer };
                _sinceTap = 0f;
                return new ClimbInput { Steer = steer, HookPressed = true };
            }
            if (Catch(hero)) return new ClimbInput { Steer = steer, HookPressed = true };
            if (Wary && hero.State == HookState.Ready && Ahead(run) is Enemy near)
            {
                if (hero.Framed == near && !hero.FrameBlocked && !hero.Recharging) return new ClimbInput { Steer = steer, HookPressed = true };
                steer = hero.Position.x < near.Position.x ? -1f : 1f;
            }
            if (Steers && InTheDive(run)) _air = Mathf.Max(_air, Rhythm);
            bool press = _seen != null && !(Wary && IsFalse(_seen)) && !hero.Recharging && !(Steers && hero.FrameBlocked) && _air >= Rhythm
                && _seenFor >= Mathf.Min(Rhythm, ReadTime) && _sinceTap >= TapGap;
            if (press) _sinceTap = 0f;
            return new ClimbInput { Steer = steer, HookPressed = press };
        }

        private static Enemy Ahead(ClimbRun run)
        {
            const float look = 0.3f;
            foreach (Enemy enemy in run.Tower.Enemies)
            {
                if (enemy.Gone || IsFalse(enemy)) continue;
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
            // With one wing down he crosses to the other bookcase, even while it is out of reach.
            if (run.Fight is Overdue moth && moth.Pinned(0) != moth.Pinned(1)) return moth.Bolts[moth.Pinned(0) ? 1 : 0];
            HookTarget best = null;
            float bestScore = float.MinValue;
            foreach (HookTarget target in run.Tower.Targets)
            {
                if (Wary && IsFalse(target)) continue; // the others are fooled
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
            Boss boss = run.Fight;
            float x = run.Hero.Position.x;
            steer = 0f;
            if (boss is Stockpot { Attack: PotAttack.ArmSlam } pot) steer = x * pot.ArmSide > -1f ? -pot.ArmSide : 0f;
            else if (boss is not Regulator && boss.AttackNumber == 3) steer = Mathf.Clamp(WickRow.LaneX(boss.SafeLane, _tuning.shaftHalfWidth) - x, -1f, 1f);
            else return false;
            return true;
        }

        private static bool DodgeBlob(ClimbRun run, out float steer)
        {
            steer = 0f;
            if (run.Fight is not Stockpot pot) return false;
            foreach (Stockpot.Blob blob in pot.Blobs)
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

        private static bool DodgePage(ClimbRun run, out float steer)
        {
            steer = 0f;
            if (run.Fight is not Overdue moth) return false;
            foreach (Overdue.Page page in moth.Pages)
            {
                float drop = page.Position.y - run.Hero.Position.y, x = run.Hero.Position.x - page.Position.x;
                if (drop < -1f || drop > 4f || Mathf.Abs(x) > 1.2f) continue;
                steer = x < 0f ? -1f : 1f;
                return true;
            }
            return false;
        }

        /// <summary>The moth is about to cross at his height, so he hooks up out of its way.</summary>
        private static bool InTheDive(ClimbRun run)
        {
            float y = run.Hero.Position.y;
            if (run.Fight is Regulator { Attack: OwlAttack.Pendulum } owl) return Mathf.Abs(owl.BobAt(0.5f).y - y) < Regulator.BobRadius + 1f;
            return run.Fight is Overdue { Attack: MothAttack.Dive } moth && Mathf.Abs(moth.Diver.y - y) < Overdue.DiveHalfSize.y + 1f;
        }

        private static bool IsFalse(HookTarget target) => target is Enemy { Type: EnemyKind.FalseRing };

        /// <summary>Leaves the lane under a weight for the one that was hit before it, and steps out of a feather's way.</summary>
        private bool DodgeDrop(ClimbRun run, out float steer)
        {
            steer = 0f;
            if (run.Fight is not Regulator owl) return false;
            Vector2 at = run.Hero.Position;
            foreach (Regulator.Weight weight in owl.Weights)
            {
                float drop = weight.Position.y - at.y, x = at.x - weight.Position.x;
                if (drop < -1f || drop > 8f || Mathf.Abs(x) > 1.5f) continue;
                int lane = WickRow.LaneAt(weight.Position.x, _tuning.shaftHalfWidth);
                steer = lane == owl.WeightLane(0) ? owl.WeightWay : -owl.WeightWay;
                return true;
            }
            foreach (Regulator.Feather feather in owl.Feathers)
            {
                float time = (at.y - feather.Position.y) / feather.Velocity.y;
                float x = at.x - (feather.Position.x + feather.Velocity.x * time);
                if (time < 0f || time > 0.7f || Mathf.Abs(x) > 1f) continue;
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
