using UnityEngine;

namespace EmberHook
{
    public struct ClimbInput
    {
        /// <summary>-1 full left, 1 full right.</summary>
        public float Steer;
        /// <summary>Usually the same as Steer. Tap control keeps it a moment after the thumb lifts.</summary>
        public float Aim;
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
        private float _holdTime;
        private float _swingAngle;
        private float _swingTime;
        private float _swingTurn;
        private bool _nextHookQueued;
        private HookTarget _used;

        public Vector2 Position { get; private set; }
        public Vector2 Velocity { get; private set; }
        public bool Grounded { get; private set; }
        public HookState State { get; private set; }

        /// <summary>What a tap hooks right now. This is the ring to draw the frame on.</summary>
        public HookTarget Framed { get; private set; }
        /// <summary>A Thornball is in the rope's path: a tap now bounces off.</summary>
        public bool FrameBlocked { get; private set; }
        /// <summary>The target the rope is on, or null.</summary>
        public HookTarget Hooked { get; private set; }
        public bool Recharging => _recharge > 0f;
        /// <summary>How far the hook looks. A wick makes it longer.</summary>
        public float Reach { get; internal set; }

        // What happened in the last step.
        public HookTarget ArrivedAt { get; private set; }
        public Ledge LandedOn { get; private set; }
        public bool RopeBounced { get; private set; }

        public int Chain { get; private set; }
        public int LongestChain { get; private set; }
        public int Hooks { get; private set; }
        public int EmptyTaps { get; private set; }

        public float FeetY => Position.y - _tuning.heroHalfHeight;
        /// <summary>How far the thrown rope has reached, from 0 to 1.</summary>
        public float ThrowProgress => 1f - Mathf.Clamp01(_hookTimer / _tuning.hookFlightTime);

        public Climber(Vector2 position, ClimbTuning tuning)
        {
            _tuning = tuning;
            Position = position;
            Reach = tuning.hookReach;
            Grounded = true;
        }

        public void Step(in ClimbInput input, Tower tower, float dt)
        {
            _recharge = Mathf.Max(0f, _recharge - dt);
            ArrivedAt = null;
            LandedOn = null;
            RopeBounced = false;
            if (Framed != null && !Framed.Available) Pick(input.Aim, tower); // it changed since the last step

            switch (State)
            {
                case HookState.Ready:
                    if (input.HookPressed) TryHook();
                    if (State == HookState.Ready || State == HookState.Flying) Move(input.Steer, tower, dt);
                    break;
                case HookState.Flying:
                    _nextHookQueued |= input.HookPressed;
                    Move(input.Steer, tower, dt);
                    _hookTimer -= dt;
                    if (_hookTimer <= 0f) State = HookState.Zipping;
                    break;
                case HookState.Zipping:
                    _nextHookQueued |= input.HookPressed;
                    Zip(input, dt);
                    break;
                case HookState.Swinging:
                    Swing(input, dt);
                    break;
            }

            _holdTime = input.HookHeld ? _holdTime + dt : 0f;

            // A used ring comes back once the hero has dropped below it.
            if (Hooked == null && _used != null && Position.y < _used.Position.y - _tuning.heroHalfHeight) _used = null;

            Pick(input.Aim, tower);

            if (State != HookState.Ready || !_nextHookQueued) return;
            _nextHookQueued = false;
            if (Framed != null) TryHook(); // an early tap is never a miss
        }

        /// <summary>The Blaze throws the hero upward and breaks whatever the hook was doing. The chain survives.</summary>
        public void Throw(float height)
        {
            Launch(new Vector2(Velocity.x, Mathf.Sqrt(2f * _tuning.gravity * height)));
            _nextHookQueued = false;
            _hover = 0f;
            Grounded = false;
        }

        public void EndChain() => Chain = 0;

        private void Pick(float aim, Tower tower)
        {
            // While the rope is out, show the target that will be next from the ring.
            Vector2 from = Hooked != null ? Hooked.Position : Position;
            Framed = HookTargeting.Pick(tower.Targets, from, aim, Framed, _used, Reach, _tuning);
            FrameBlocked = Framed != null && tower.RopeBlocked(from, Framed.Position);
        }

        private void TryHook()
        {
            if (Recharging) return;
            if (Framed == null)
            {
                EmptyTaps++;
                _recharge = _tuning.missRecharge;
                if (!Grounded) _hover = _tuning.missHover;
                return;
            }
            if (FrameBlocked)
            {
                RopeBounced = true;
                EndChain();
                return;
            }
            Hooked = _used = Framed;
            Hooks++;
            _hover = 0f;
            _hookTimer = _tuning.hookFlightTime;
            State = HookState.Flying;
        }

        private void Zip(in ClimbInput input, float dt)
        {
            Grounded = false;
            Vector2 before = Position;
            Position = Vector2.MoveTowards(Position, Hooked.Position, _tuning.zipSpeed * dt);
            if (Position != before) Velocity = (Position - before) / dt;
            if (Position != Hooked.Position) return;
            Position = Hooked.Position; // Vector2 equality is approximate

            Chain++;
            LongestChain = Mathf.Max(LongestChain, Chain);
            ArrivedAt = Hooked;
            if (input.HookHeld && !_nextHookQueued && Hooked.Kind == TargetKind.Ring)
            {
                _swingAngle = -90f;
                _swingTime = 0f;
                State = HookState.Swinging;
                return;
            }
            Launch(new Vector2(input.Steer * _tuning.steerSpeed, _tuning.launchSpeed));
        }

        private void Swing(in ClimbInput input, float dt)
        {
            if (!input.HookHeld)
            {
                if (_holdTime < _tuning.swingMinHold)
                {
                    Launch(new Vector2(input.Steer * _tuning.steerSpeed, _tuning.launchSpeed));
                    return;
                }
                float exit = (_swingAngle + 90f * _swingTurn) * Mathf.Deg2Rad;
                Launch(new Vector2(Mathf.Cos(exit), Mathf.Sin(exit)) * (_tuning.launchSpeed * _tuning.swingLaunchBonus));
                return;
            }

            if (_holdTime < _tuning.swingMinHold) return; // still a tap until held long enough
            if (_swingTime == 0f)
            {
                float turn = Mathf.Abs(input.Steer) >= _tuning.steerAimThreshold ? input.Steer : Velocity.x;
                _swingTurn = turn < 0f ? -1f : 1f;
            }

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
