using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    public enum MothAttack { None, PageFall, Dive, PageStorm }

    /// <summary>The Library boss, a giant moth of unpaid books. Pull a bookcase down on each wing, then strike the body before it breaks free.</summary>
    public sealed class Overdue : Boss
    {
        public sealed class Page
        {
            public Vector2 Position;
            internal float Middle;
            internal float Age;
        }

        public const float PageRadius = 0.35f;
        public static readonly Vector2 DiveHalfSize = new(1.4f, 0.6f);
        private const float BodyY = 15f;
        private const float BoltX = 3.2f;
        private const float BoltY = 15.6f;
        private const float PageTop = 13f; // below the body, so a strike is never hit by a new page
        private const float PageSpread = 2.9f;
        private const float PageSway = 0.5f;
        private const float PageSwayRate = 3f;
        private const float DiveFrom = 6f; // beyond the wall
        private const float DiveRise = 2.5f;
        private const float LowestDive = 2f;
        private const float HighestDive = 11.5f;

        private readonly List<Page> _pages = new();
        private readonly bool[] _pinned = new bool[2];
        private float _timer;
        private MothAttack _last;

        public override string Name => "Overdue";
        public override IReadOnlyList<HookTarget> Targets { get; }
        public override Vector2 WayOut => Home;
        protected override Vector2 Home => new(0f, Bottom + BodyY);
        protected override Vector2 MostShift => new(0.7f, 0.4f);
        /// <summary>A bookcase on a wing holds it. The bookcases hang in the tower and never move.</summary>
        protected override bool Anchored => _pinned[0] || _pinned[1];
        protected override float Lean => Attack == MothAttack.PageStorm ? 0f : Attack == MothAttack.Dive ? -DiveWay : base.Lean;
        /// <summary>It flies up before a dive, and comes back from up there.</summary>
        protected override bool Rearing => Warning || Diving;
        protected override float Rise => Attack == MothAttack.Dive ? DiveRise : base.Rise;
        protected override float MostHealth => Tuning.overdueHealth;
        protected override Vector2 HalfSize => new(3.6f, 1.6f);

        /// <summary>The bolts of the left and the right bookcase.</summary>
        public HookTarget[] Bolts { get; }
        public HookTarget Body { get; }
        public MothAttack Attack => (MothAttack)AttackNumber;
        public IReadOnlyList<Page> Pages => _pages;
        /// <summary>Where it is in the dive, or will start it.</summary>
        public Vector2 Diver { get; private set; }
        /// <summary>1 flies to the right, -1 to the left.</summary>
        public int DiveWay { get; private set; }
        public bool Diving => Attack == MothAttack.Dive && !Warning;
        public float ColumnHeight => PageTop;

        public Overdue(float bottom, ClimbTuning tuning) : base(bottom, tuning)
        {
            Bolts = new[]
            {
                new HookTarget(new Vector2(-BoltX, bottom + BoltY), TargetKind.BossPart),
                new HookTarget(new Vector2(BoltX, bottom + BoltY), TargetKind.BossPart)
            };
            Body = new HookTarget(new Vector2(0f, bottom + BodyY), TargetKind.BossWeakPoint) { Hidden = true };
            Targets = new[] { Bolts[0], Bolts[1], Body };
        }

        protected override void PlaceParts() => Body.Position = Center;

        /// <param name="side">0 left, 1 right.</param>
        public bool Pinned(int side) => _pinned[side];

        public override void Pull(HookTarget part)
        {
            _pinned[part == Bolts[0] ? 0 : 1] = true;
            part.Hidden = true;
            if (!_pinned[0] || !_pinned[1]) return; // with one wing free it still dives
            if (Attack == MothAttack.Dive) EndAttack();
            Open = true;
            Body.Hidden = false;
            _timer = Tuning.bossOpenTime;
        }

        public override float Gap(Vector2 hero, Vector2 half)
        {
            float gap = float.MaxValue;
            foreach (Page page in _pages)
                gap = Mathf.Min(gap, Mathf.Max(0f, Shapes.BoxGap(hero, half, page.Position, Vector2.zero) - PageRadius));
            if (Diving) gap = Mathf.Min(gap, Shapes.BoxGap(hero, half, Diver, DiveHalfSize));
            if (Attack == MothAttack.PageStorm && !Warning) gap = Mathf.Min(gap, LaneGap(hero, half, ColumnHeight));
            return gap;
        }

        protected override float WarningTime => Attack == MothAttack.PageFall ? Tuning.overduePageWarning
            : Attack == MothAttack.Dive ? Tuning.overdueDiveWarning : Tuning.overdueStormWarning;

        protected override float AttackTime => Attack == MothAttack.PageFall ? 0f : Attack == MothAttack.Dive ? Tuning.overdueDiveTime : Tuning.overdueStormTime;

        /// <summary>It dives as often as it can, because the hero soon has both wings pinned.</summary>
        protected override int Choose(int next)
        {
            if (next == (int)MothAttack.PageStorm) _last = MothAttack.PageStorm;
            else _last = Open || _last == MothAttack.Dive ? MothAttack.PageFall : MothAttack.Dive;
            return (int)_last;
        }

        protected override void StepBody(HookTarget hooked, float dt)
        {
            _timer -= dt;
            if (!Open && hooked == Body)
            {
                // The wings were a moment too late for him.
                Open = _pinned[0] = _pinned[1] = true;
                Body.Hidden = false;
                _timer = 0f;
            }
            if (Open && _timer <= 0f && hooked != Body) BreakFree();
            else if (!Open && _timer <= 0f)
                for (int side = 0; side < 2; side++) Bolts[side].Hidden = _pinned[side];

            for (int i = _pages.Count - 1; i >= 0; i--)
            {
                Page page = _pages[i];
                page.Age += dt;
                page.Position = new Vector2(page.Middle + PageSway * Mathf.Sin(page.Age * PageSwayRate), page.Position.y - Tuning.overduePageSpeed * dt);
                if (page.Position.y < Bottom) _pages.RemoveAt(i);
            }
        }

        private void BreakFree()
        {
            Open = false;
            Body.Hidden = true;
            _pinned[0] = _pinned[1] = false;
            _timer = Tuning.bossShutTime; // the bookcases go back up first
        }

        protected override void Aim(Vector2 hero)
        {
            DiveWay = hero.x < 0f ? -1 : 1; // from the far side, so there is time to leave
            Diver = new Vector2(-DiveWay * DiveFrom, Mathf.Clamp(hero.y, Bottom + LowestDive, Bottom + HighestDive));
        }

        protected override void Begin(Vector2 hero)
        {
            if (Attack != MothAttack.PageFall) return;
            for (int i = -2; i <= 2; i++)
            {
                float x = hero.x + i * PageSpread; // one for him, and gaps wide enough to stand in beside it
                if (Mathf.Abs(x) < Tuning.shaftHalfWidth) _pages.Add(new Page { Middle = x, Position = new Vector2(x, Bottom + PageTop) });
            }
        }

        protected override void During(float dt)
        {
            if (Attack == MothAttack.Dive) Diver += Vector2.right * (DiveWay * 2f * DiveFrom / Tuning.overdueDiveTime * dt);
        }

        protected override void ClearHazards() => _pages.Clear();
    }
}
