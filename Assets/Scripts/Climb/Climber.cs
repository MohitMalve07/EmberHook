using UnityEngine;

namespace EmberHook
{
    public struct ClimbInput
    {
        /// <summary>-1 full left, 1 full right.</summary>
        public float Steer;
        public bool HookPressed;
        public bool HookHeld;
    }

    public enum HookState { Ready, Flying, Zipping, Swinging }

    /// <summary>The hero: steering, falling, ledges and the hook. No Unity physics, so tests can run whole climbs quickly.</summary>
    public sealed class Climber
    {
        private readonly ClimbTuning _tuning;
        private float _hookTimer;
        private float _recharge;
        private float _hover;
        private float _wait;
        private float _emptyFor;
        private HookTarget _lost;
        private float _sinceFramed = float.MaxValue;
        private float _sinceTap = float.MaxValue;
        private float _holdTime;
        private float _swingAngle;
        private float _swingTime;
        private float _swingTurn;
        private bool _clean;
        private float _sinceLaunch = float.MaxValue;
        private float _pulled;
        private Vector2 _rope;
        private HookTarget _used;

        public Vector2 Position { get; private set; }
        public Vector2 Velocity { get; private set; }
        public bool Grounded { get; private set; }
        public HookState State { get; private set; }

        /// <summary>The nearest target he could hook from here.</summary>
        public HookTarget Framed { get; private set; }
        /// <summary>A Thornball is in the rope's path: a tap now bounces off.</summary>
        public bool FrameBlocked { get; private set; }
        /// <summary>The target the rope is on, or null.</summary>
        public HookTarget Hooked { get; private set; }
        public bool Recharging => _recharge > 0f;
        /// <summary>How full the hand is after a miss or a slip, from 0 to 1.</summary>
        public float Recharged => _recharge > 0f ? 1f - _recharge / _wait : 1f;
        /// <summary>What the frame is drawn on: the framed target, or the one a tap still gets though he just lost it.</summary>
        public HookTarget Aim => Framed ?? (State == HookState.Ready ? JustLost() : null);
        /// <summary>A tap now hooks what he aims at.</summary>
        public bool TapHooks => State == HookState.Ready && !Recharging && !FrameBlocked && Aim != null;
        /// <summary>A boss leaves long gaps with nothing to hook, so taps are forgiven more.</summary>
        public bool Fighting { get; set; }
        /// <summary>How far the hook looks. A wick makes it longer.</summary>
        public float Reach { get; internal set; }
        /// <summary>Straight up off a target. A wick can add to it.</summary>
        public float LaunchSpeed { get; internal set; }

        // What happened in the last step.
        public HookTarget ArrivedAt { get; private set; }
        public Ledge LandedOn { get; private set; }
        public bool RopeBounced { get; private set; }
        /// <summary>He tapped with nothing to hook, or with an empty hand.</summary>
        public bool Missed { get; private set; }
        /// <summary>He tapped just as he reached the target, and launches faster.</summary>
        public bool CaughtClean { get; private set; }
        /// <summary>He tapped too early and dropped off the rope.</summary>
        public bool LetGo { get; private set; }
        /// <summary>Speed that a gear added to a well-timed release.</summary>
        public Vector2 GearLift { get; private set; }

        /// <summary>Clean catches in a row, up to a limit. Each one speeds up the rope and the launch.</summary>
        public int Momentum { get; private set; }
        public int CleanCatches { get; private set; }
        public int LetGos { get; private set; }

        public int Chain { get; private set; }
        public int LongestChain { get; private set; }
        public int Hooks { get; private set; }
        public int EmptyTaps { get; private set; }

        public float FeetY => Position.y - _tuning.heroHalfHeight;
        private float Haste => 1f + _tuning.momentumStep * Momentum;
        private float RopeSpeed => _tuning.zipSpeed * Haste;
        /// <summary>How far the thrown rope has reached, from 0 to 1.</summary>
        public float ThrowProgress => 1f - Mathf.Clamp01(_hookTimer / _tuning.hookFlightTime);

        public Climber(Vector2 position, ClimbTuning tuning)
        {
            _tuning = tuning;
            Position = position;
            Reach = tuning.hookReach;
            Chain = tuning.startChain;
            LaunchSpeed = tuning.launchSpeed;
            Grounded = true;
        }

        public void Step(in ClimbInput input, Tower tower, float dt)
        {
            _recharge = Mathf.Max(0f, _recharge - dt);
            _emptyFor += dt;
            ArrivedAt = null;
            LandedOn = null;
            RopeBounced = false;
            Missed = false;
            CaughtClean = false;
            LetGo = false;
            GearLift = Vector2.zero;
            _sinceLaunch += dt;
            _sinceTap += dt;
            _sinceFramed += dt;
            if (Framed == null || !Framed.Available) Pick(tower); // the target went away since the last step

            switch (State)
            {
                case HookState.Ready:
                    if (input.HookPressed) Tap(input.Steer);
                    if (State == HookState.Ready || State == HookState.Flying) Move(input.Steer, tower, dt);
                    break;
                case HookState.Flying:
                    Move(input.Steer, tower, dt); // too short to judge a tap, so a double tap does nothing
                    _hookTimer -= dt;
                    if (_hookTimer <= 0f) State = HookState.Zipping;
                    break;
                case HookState.Zipping:
                    if (input.HookPressed) TapOnRope();
                    if (State == HookState.Zipping) Zip(input, dt);
                    break;
                case HookState.Swinging:
                    Swing(input, dt);
                    break;
            }

            if (input.HookPressed) _sinceTap = 0f;
            _holdTime = input.HookHeld ? _holdTime + dt : 0f;

            // A used ring comes back once the hero has dropped below it.
            if (Hooked == null && _used != null && Position.y < _used.Position.y - _tuning.heroHalfHeight) _used = null;

            Pick(tower);
        }

        /// <summary>The Blaze throws the hero upward and breaks whatever the hook was doing. The chain survives.</summary>
        public void Throw(float height)
        {
            Launch(new Vector2(Velocity.x, Mathf.Sqrt(2f * _tuning.gravity * height)));
            Momentum = 0;
            _sinceLaunch = float.MaxValue;
            _hover = 0f;
            Grounded = false;
        }

        /// <param name="slowly">Slow Burn: only one level of heat is lost.</param>
        public void EndChain(bool slowly = false)
        {
            Chain = slowly ? LanternHeat.Cooled(Chain) : 0;
            Momentum = 0;
        }

        private void AddToChain()
        {
            Chain++;
            LongestChain = Mathf.Max(LongestChain, Chain);
        }

        private void Pick(Tower tower)
        {
            // While the rope is out, show the target that will be next from the ring.
            Vector2 from = Hooked != null ? Hooked.Position : Position;
            HookTarget shown = Framed;
            Framed = HookTargeting.Pick(tower.Targets, from, shown, _used, Reach, _tuning.hookAngle, _tuning);
            // As he falls the rings slip out to his sides, so any one still above him may save him.
            bool falling = Hooked == null && !Grounded && Velocity.y < -_tuning.rescueFallSpeed;
            if (Framed == null && falling) Framed = HookTargeting.Pick(tower.Targets, from, shown, _used, Reach, 90f, _tuning);
            FrameBlocked = Framed != null && tower.RopeBlocked(from, Framed.Position);

            if (Framed == null) return;
            _sinceFramed = 0f;
            _lost = FrameBlocked || Hooked != null ? null : Framed; // from the rope it may be far away
        }

        private float FrameMemory => Fighting ? _tuning.fightFrameMemory : _tuning.frameMemory;

        /// <summary>The target whose frame went away while his thumb was on its way down. It is still close, so nothing else is checked.</summary>
        private HookTarget JustLost() =>
            _sinceFramed <= FrameMemory && _lost is { Gone: false } && _lost != _used
            && _lost.Position.y > Position.y - _tuning.heroHalfHeight ? _lost : null;

        private void Tap(float steer)
        {
            // A thumb that comes a moment late still catches clean.
            if (!_clean && _sinceLaunch <= _tuning.catchLate) CatchClean(steer);
            else TryHook();
        }

        /// <summary>Close to the target it is a clean catch. Earlier, he lets go: no hook, and the hand comes back empty.</summary>
        private void TapOnRope()
        {
            float left = Vector2.Distance(Position, Hooked.Position);
            if (left <= _tuning.catchEarly * RopeSpeed)
            {
                _clean = true;
                return;
            }
            LetGo = true;
            LetGos++;
            Momentum = 0;
            Empty(_tuning.slipRecharge);
            Launch(_rope * (LaunchSpeed * _pulled / (_pulled + left))); // the longer the pull, the faster he flies on
        }

        private void CatchClean(float steer)
        {
            _clean = true;
            CaughtClean = true;
            CleanCatches++;
            AddToChain(); // a second step, so the lantern heats up faster
            Momentum = Mathf.Min(Momentum + 1, _tuning.momentumMost);
            Spring(steer, Haste);
            TakeGearLift();
        }

        /// <summary>Only a clean catch or the end of a swing gets it, because those are timed.</summary>
        private void TakeGearLift()
        {
            if (_used?.Gear == null) return;
            GearLift = _used.Gear.Lift;
            Velocity += GearLift;
        }

        /// <summary>Up off the target, and to the side he steers. With no steering he flies on the way the rope pulled.</summary>
        private void Spring(float steer, float haste)
        {
            float side = Mathf.Lerp(_rope.x * _tuning.ropeCarry, Mathf.Sign(steer), Mathf.Abs(steer)) * _tuning.launchSideSpeed;
            Launch(new Vector2(side, LaunchSpeed) * haste);
            _sinceLaunch = 0f;
        }

        private void TryHook()
        {
            if (Recharging)
            {
                Missed = true;
                if (Grounded) return; // or he might never leave the ledge
                // In the air a hasty tap starts the wait over, so spam stays empty. But a player who only tries again must get out.
                if (!Fighting) _wait = _tuning.missRecharge; // a slip becomes a miss
                bool mashing = !Fighting && _sinceTap < _tuning.mashGap;
                float most = mashing ? _wait : (Fighting ? _tuning.fightLongestWait : _tuning.longestWait) - _emptyFor;
                _recharge = Mathf.Max(_recharge, Mathf.Min(_wait, most));
                return;
            }
            HookTarget target = Aim;
            if (target == null)
            {
                Missed = true;
                if (_sinceFramed <= FrameMemory) return; // no price when the target was taken from him
                EmptyTaps++;
                Momentum = 0;
                Empty(_tuning.missRecharge);
                if (!Grounded) _hover = _tuning.missHover;
                return;
            }
            if (FrameBlocked)
            {
                RopeBounced = true;
                EndChain();
                return;
            }
            Hooked = _used = target;
            Hooks++;
            _hover = 0f;
            if (!_clean) Momentum = 0; // the last catch was a plain one
            _clean = false;
            _pulled = 0f;
            _hookTimer = _tuning.hookFlightTime;
            State = HookState.Flying;
        }

        private void Empty(float seconds)
        {
            _recharge = _wait = seconds;
            _emptyFor = 0f;
        }

        private void Zip(in ClimbInput input, float dt)
        {
            Grounded = false;
            Vector2 before = Position;
            Position = Vector2.MoveTowards(Position, Hooked.Position, RopeSpeed * dt);
            if (Position != before)
            {
                Velocity = (Position - before) / dt;
                _rope = Velocity.normalized;
                _pulled += Vector2.Distance(before, Position);
            }
            if (Position != Hooked.Position) return;
            Position = Hooked.Position; // Vector2 equality is approximate

            ArrivedAt = Hooked;
            if (Hooked is Enemy { Type: EnemyKind.FalseRing })
            {
                // However well he timed it, a bite never adds to his chain or his speed.
                _clean = false;
                Spring(input.Steer, 1f);
                _sinceLaunch = float.PositiveInfinity;
                return;
            }
            AddToChain();
            if (input.HookHeld && !_clean && Hooked.Kind == TargetKind.Ring)
            {
                _swingAngle = -90f;
                _swingTime = 0f;
                State = HookState.Swinging;
                return;
            }
            Arrive(input.Steer);
        }

        private void Arrive(float steer)
        {
            if (_clean) CatchClean(steer);
            else Spring(steer, 1f);
        }

        private void Swing(in ClimbInput input, float dt)
        {
            if (!input.HookHeld)
            {
                if (_holdTime < _tuning.swingMinHold)
                {
                    Arrive(input.Steer);
                    return;
                }
                _clean = true; // a real swing keeps the momentum
                float exit = (_swingAngle + 90f * _swingTurn) * Mathf.Deg2Rad;
                Launch(new Vector2(Mathf.Cos(exit), Mathf.Sin(exit)) * (LaunchSpeed * _tuning.swingLaunchBonus));
                TakeGearLift();
                return;
            }

            if (_holdTime < _tuning.swingMinHold) return; // still a tap until held long enough
            if (Mathf.Abs(input.Steer) >= _tuning.swingSteer) _swingTurn = Mathf.Sign(input.Steer); // steering turns the swing at any time
            else if (_swingTime == 0f) _swingTurn = Velocity.x < 0f ? -1f : 1f;

            _swingTime += dt;
            _swingAngle += _swingTurn * _tuning.launchSpeed / _tuning.swingRadius * Mathf.Rad2Deg * dt;
            float radius = _tuning.swingRadius * Mathf.Clamp01(_swingTime / _tuning.swingGrowTime);
            float angle = _swingAngle * Mathf.Deg2Rad;
            Vector2 position = Hooked.Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            Position = new Vector2(ClampToShaft(position.x), position.y);
        }

        private void Launch(Vector2 velocity)
        {
            Velocity = velocity;
            Hooked = null;
            State = HookState.Ready;
        }

        private void Move(float steer, Tower tower, float dt)
        {
            if (_hover > 0f)
            {
                _hover -= dt;
                Velocity = Vector2.zero;
                return;
            }

            float wanted = steer * _tuning.steerSpeed;
            float rate = Grounded ? _tuning.groundAccel : _tuning.airAccel;
            bool fasterThanSteering = steer * Velocity.x > 0f && Mathf.Abs(Velocity.x) > Mathf.Abs(wanted);
            if (!Grounded && (steer == 0f || fasterThanSteering)) rate = _tuning.airDrag;
            float vx = Mathf.MoveTowards(Velocity.x, wanted, rate * dt);
            float vy = Grounded ? 0f : Mathf.Max(Velocity.y - _tuning.gravity * dt, -_tuning.maxFallSpeed);

            float feetBefore = FeetY;
            Vector2 next = Position + new Vector2(vx, vy) * dt;
            float x = ClampToShaft(next.x);
            if (x != next.x) vx = 0f;
            Position = new Vector2(x, next.y);
            Velocity = new Vector2(vx, vy);

            bool wasGrounded = Grounded;
            Grounded = false;
            if (vy > 0f) return;
            for (int i = 0; i < tower.Ledges.Count; i++)
            {
                Ledge ledge = tower.Ledges[i];
                if (Mathf.Abs(x - ledge.Top.x) > ledge.HalfWidth + _tuning.heroHalfWidth) continue;
                if (feetBefore < ledge.Top.y - 0.001f || FeetY > ledge.Top.y + 0.001f) continue;
                Position = new Vector2(x, ledge.Top.y + _tuning.heroHalfHeight);
                Velocity = new Vector2(vx, 0f);
                Grounded = true;
                if (!wasGrounded && State == HookState.Ready) LandedOn = ledge;
                return;
            }
        }

        private float ClampToShaft(float x)
        {
            float limit = _tuning.shaftHalfWidth - _tuning.heroHalfWidth;
            return Mathf.Clamp(x, -limit, limit);
        }
    }
}
