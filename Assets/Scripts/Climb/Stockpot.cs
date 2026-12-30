using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    public enum PotAttack { None, SoupLob, ArmSlam, BoilOver }

    /// <summary>The Kitchens boss. Pull the lid off by its ring, then strike the soup before the lid comes back.</summary>
    public sealed class Stockpot : Boss
    {
        public sealed class Blob
        {
            public Vector2 Position;
            public Vector2 Velocity;
            /// <summary>Only falling soup hurts. It rises from the pot's mouth, right where the hero strikes.</summary>
            public bool Falling => Velocity.y <= 0f;
        }

        public const float BlobRadius = 0.35f;
        public static readonly Vector2 ArmHalfSize = new(1.9f, 0.5f);
        private const float LidY = 16.2f;
        private const float SoupY = 15.2f;
        private const float PotY = 13f;
        private const float ArmTop = 12f;
        private const float ArmBottom = 3f;
        private const float ColumnTop = 13f; // over the upper side rings, below the soup
        public const float BlobGravity = 12f;
        private const float BlobRise = 9f;
        private const float BlobSpread = 2.4f;

        private readonly List<Blob> _blobs = new();
        private float _lidTimer;
        private float _sheltered;

        public override string Name => "Stockpot";
        public override IReadOnlyList<HookTarget> Targets { get; }
        public override Vector2 WayOut => new(0f, Bottom + LidY);
        protected override Vector2 Home => new(0f, Bottom + PotY);
        protected override Vector2 MostShift => new(0.9f, 0.4f);
        protected override float Lean => Attack == PotAttack.ArmSlam ? ArmSide : Attack == PotAttack.BoilOver ? 0f : base.Lean;
        protected override float MostHealth => Tuning.bossHealth;
        protected override Vector2 HalfSize => new(3.4f, 2.9f);

        public HookTarget Lid { get; }
        public HookTarget Soup { get; }
        public PotAttack Attack => (PotAttack)AttackNumber;
        /// <summary>-1 left, 1 right.</summary>
        public int ArmSide { get; private set; }
        public Vector2 Arm { get; private set; }
        public IReadOnlyList<Blob> Blobs => _blobs;
        public float ColumnHeight => ColumnTop;

        public Stockpot(float bottom, ClimbTuning tuning) : base(bottom, tuning)
        {
            Lid = new HookTarget(new Vector2(0f, bottom + LidY), TargetKind.BossPart);
            Soup = new HookTarget(new Vector2(0f, bottom + SoupY), TargetKind.BossWeakPoint) { Hidden = true };
            Targets = new[] { Lid, Soup };
        }

        protected override void PlaceParts()
        {
            Lid.Position = Center + Vector2.up * (LidY - PotY);
            Soup.Position = Center + Vector2.up * (SoupY - PotY);
        }

        public override void Pull(HookTarget part)
        {
            Open = true;
            _lidTimer = Tuning.bossOpenTime;
            Lid.Hidden = true;
            Soup.Hidden = false;
        }

        public override float Gap(Vector2 hero, Vector2 half)
        {
            float gap = float.MaxValue;
            foreach (Blob blob in _blobs)
                if (blob.Falling && _sheltered <= 0f) gap = Mathf.Min(gap, Mathf.Max(0f, Shapes.BoxGap(hero, half, blob.Position, Vector2.zero) - BlobRadius));
            if (Warning) return gap;
            if (Attack == PotAttack.ArmSlam) gap = Mathf.Min(gap, Shapes.BoxGap(hero, half, Arm, ArmHalfSize));
            if (Attack == PotAttack.BoilOver) gap = Mathf.Min(gap, LaneGap(hero, half, ColumnTop));
            return gap;
        }

        protected override float WarningTime => Attack == PotAttack.SoupLob ? Tuning.bossLobWarning
            : Attack == PotAttack.ArmSlam ? Tuning.bossSlamWarning : Tuning.bossBoilWarning;

        protected override float AttackTime => Attack == PotAttack.SoupLob ? 0f : Attack == PotAttack.ArmSlam ? Tuning.bossSlamTime : Tuning.bossBoilTime;

        protected override void StepBody(HookTarget hooked, float dt)
        {
            // On the way to the lid or the soup he cannot dodge, and the launch throws him up into the drops.
            _sheltered = hooked == Lid || hooked == Soup ? Tuning.bossSoupShelter : _sheltered - dt;
            _lidTimer -= dt;
            if (!Open && hooked == Soup)
            {
                // The lid was a moment too late for him.
                Open = Lid.Hidden = true;
                Soup.Hidden = false;
                _lidTimer = 0f;
            }
            if (Open && _lidTimer <= 0f && hooked != Soup) Shut();
            else if (!Open && _lidTimer <= 0f) Lid.Hidden = false;

            for (int i = _blobs.Count - 1; i >= 0; i--)
            {
                Blob blob = _blobs[i];
                blob.Velocity.y -= BlobGravity * dt;
                blob.Position += blob.Velocity * dt;
                if (blob.Position.y < Bottom) _blobs.RemoveAt(i);
            }
        }

        private void Shut()
        {
            Open = false;
            Soup.Hidden = true;
            _lidTimer = Tuning.bossShutTime; // the lid ring is gray for a moment
        }

        protected override void Aim(Vector2 hero)
        {
            ArmSide = hero.x < 0f ? -1 : 1;
            Arm = new Vector2(ArmSide * (Tuning.shaftHalfWidth - ArmHalfSize.x), Bottom + ArmTop);
        }

        protected override void Begin(Vector2 hero)
        {
            if (Attack != PotAttack.SoupLob) return;
            for (int i = -1; i <= 1; i++) Lob(hero, i * BlobSpread);
        }

        protected override void During(float dt)
        {
            if (Attack == PotAttack.ArmSlam) Arm += Vector2.down * ((ArmTop - ArmBottom) / Tuning.bossSlamTime * dt);
        }

        protected override void ClearHazards() => _blobs.Clear();

        private void Lob(Vector2 hero, float side)
        {
            Vector2 from = Soup.Position;
            float limit = Tuning.shaftHalfWidth - BlobRadius;
            float x = Mathf.Clamp(hero.x + side, -limit, limit);
            float drop = Mathf.Max(0f, from.y - hero.y);
            float time = (BlobRise + Mathf.Sqrt(BlobRise * BlobRise + 2f * BlobGravity * drop)) / BlobGravity;
            _blobs.Add(new Blob { Position = from, Velocity = new Vector2((x - from.x) / time, BlobRise) });
        }
    }
}
