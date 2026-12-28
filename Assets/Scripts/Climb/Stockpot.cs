using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    public enum PotAttack { None, SoupLob, ArmSlam, BoilOver }

    /// <summary>The Kitchens boss. Pull the lid off by its ring, then strike the soup before the lid comes back.</summary>
    public sealed class Stockpot
    {
        public sealed class Blob
        {
            public Vector2 Position;
            public Vector2 Velocity;
            /// <summary>Only falling soup hurts. It rises from the pot's mouth, right where the hero strikes.</summary>
            public bool Falling => Velocity.y <= 0f;
        }

        public const float BlobRadius = 0.35f;
        public const float ColumnHalfWidth = 1.1f;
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
        private static readonly Vector2 PotHalfSize = new(3.4f, 2.9f);

        private readonly ClimbTuning _tuning;
        private readonly List<Blob> _blobs = new();
        private float _lidTimer;
        private float _attackTimer;
        private int _nextAttack;

        /// <summary>The bottom of the arena, where the Blaze waits.</summary>
        public float Bottom { get; }
        public Vector2 Center => new(0f, Bottom + PotY);
        public HookTarget Lid { get; }
        public HookTarget Soup { get; }
        public bool Open { get; private set; }
        public float Health { get; private set; }
        public float HealthShare => Mathf.Max(0f, Health / _tuning.bossHealth);
        /// <summary>Below 45% health: faster, with one more attack.</summary>
        public bool Angry => HealthShare < _tuning.bossAngryShare;
        public bool Beaten => Health <= 0f;

        public PotAttack Attack { get; private set; }
        /// <summary>True while the attack is only announced and cannot hurt yet.</summary>
        public bool Warning { get; private set; }
        /// <summary>-1 left, 1 right.</summary>
        public int ArmSide { get; private set; }
        public Vector2 Arm { get; private set; }
        public int SafeLane { get; private set; }
        public IReadOnlyList<Blob> Blobs => _blobs;
        public float ColumnHeight => ColumnTop;

        public Stockpot(float bottom, ClimbTuning tuning)
        {
            _tuning = tuning;
            Bottom = bottom;
            Health = tuning.bossHealth;
            Lid = new HookTarget(new Vector2(0f, bottom + LidY), TargetKind.BossLid);
            Soup = new HookTarget(new Vector2(0f, bottom + SoupY), TargetKind.BossSoup) { Hidden = true };
            _attackTimer = tuning.bossAttackEvery;
        }

        /// <param name="hooked">What the rope is on. The lid never shuts on a hero who is already on the way in.</param>
        public void Step(Vector2 hero, HookTarget hooked, float dt)
        {
            if (Beaten) return;
            if (Angry) dt *= _tuning.bossAngrySpeed;

            _lidTimer -= dt;
            if (Open && _lidTimer <= 0f && hooked != Soup) Shut();
            else if (!Open && _lidTimer <= 0f) Lid.Hidden = false;

            StepBlobs(dt);
            _attackTimer -= dt;
            if (Attack == PotAttack.None)
            {
                if (_attackTimer <= 0f) Announce(hero);
            }
            else if (Warning)
            {
                if (_attackTimer <= 0f) Begin(hero);
            }
            else
            {
                if (Attack == PotAttack.ArmSlam)
                    Arm += Vector2.down * ((ArmTop - ArmBottom) / _tuning.bossSlamTime * dt);
                if (_attackTimer <= 0f) Finish();
            }
        }

        public void PullLid()
        {
            Open = true;
            _lidTimer = _tuning.bossOpenTime;
            Lid.Hidden = true;
            Soup.Hidden = false;
        }

        /// <returns>True when this beats it.</returns>
        public bool Damage(float amount)
        {
            if (Beaten) return false;
            Health -= amount;
            if (!Beaten) return false;
            Lid.Gone = Soup.Gone = true;
            _blobs.Clear();
            Attack = PotAttack.None;
            return true;
        }

        /// <summary>Sparks only hurt the pot while the lid is off.</summary>
        public bool Covers(Vector2 point) =>
            !Beaten && Shapes.BoxGap(Center, PotHalfSize, point, Vector2.zero) <= 0f;

        /// <summary>Distance from the hero to the nearest thing that hurts right now. 0 is a hit.</summary>
        public float Gap(Vector2 hero, Vector2 half)
        {
            float gap = float.MaxValue;
            foreach (Blob blob in _blobs)
                if (blob.Falling) gap = Mathf.Min(gap, Mathf.Max(0f, Shapes.BoxGap(hero, half, blob.Position, Vector2.zero) - BlobRadius));
            if (Warning) return gap;
            if (Attack == PotAttack.ArmSlam) gap = Mathf.Min(gap, Shapes.BoxGap(hero, half, Arm, ArmHalfSize));
            if (Attack != PotAttack.BoilOver) return gap;
            for (int lane = 0; lane < WickRow.Lanes; lane++)
            {
                if (lane == SafeLane) continue;
                var middle = new Vector2(WickRow.LaneX(lane, _tuning.shaftHalfWidth), Bottom + ColumnTop / 2f);
                gap = Mathf.Min(gap, Shapes.BoxGap(hero, half, middle, new Vector2(ColumnHalfWidth, ColumnTop / 2f)));
            }
            return gap;
        }

        private void Shut()
        {
            Open = false;
            Soup.Hidden = true;
            _lidTimer = _tuning.bossShutTime; // the lid ring is gray for a moment
        }

        private void Announce(Vector2 hero)
        {
            int kinds = Angry ? 3 : 2;
            Attack = (PotAttack)(1 + _nextAttack % kinds);
            _nextAttack++;
            Warning = true;
            _attackTimer = Attack == PotAttack.SoupLob ? _tuning.bossLobWarning
                : Attack == PotAttack.ArmSlam ? _tuning.bossSlamWarning : _tuning.bossBoilWarning;

            ArmSide = hero.x < 0f ? -1 : 1;
            Arm = new Vector2(ArmSide * (_tuning.shaftHalfWidth - ArmHalfSize.x), Bottom + ArmTop);
            // The safe lane is always next to the hero, never under them.
            int lane = WickRow.LaneAt(hero.x, _tuning.shaftHalfWidth);
            SafeLane = lane != 1 ? 1 : _nextAttack % 2 == 0 ? 0 : 2;
        }

        private void Begin(Vector2 hero)
        {
            Warning = false;
            _attackTimer = Attack == PotAttack.SoupLob ? 0f : Attack == PotAttack.ArmSlam ? _tuning.bossSlamTime : _tuning.bossBoilTime;
            if (Attack != PotAttack.SoupLob) return;
            for (int i = -1; i <= 1; i++) Lob(hero, i * BlobSpread);
        }

        private void Lob(Vector2 hero, float side)
        {
            var from = new Vector2(0f, Bottom + SoupY);
            float limit = _tuning.shaftHalfWidth - BlobRadius;
            float x = Mathf.Clamp(hero.x + side, -limit, limit);
            float drop = Mathf.Max(0f, from.y - hero.y);
            float time = (BlobRise + Mathf.Sqrt(BlobRise * BlobRise + 2f * BlobGravity * drop)) / BlobGravity;
            _blobs.Add(new Blob { Position = from, Velocity = new Vector2(x / time, BlobRise) });
        }

        private void Finish()
        {
            Attack = PotAttack.None;
            _attackTimer = _tuning.bossAttackEvery;
        }

        private void StepBlobs(float dt)
        {
            for (int i = _blobs.Count - 1; i >= 0; i--)
            {
                Blob blob = _blobs[i];
                blob.Velocity.y -= BlobGravity * dt;
                blob.Position += blob.Velocity * dt;
                if (blob.Position.y < Bottom) _blobs.RemoveAt(i);
            }
        }
    }
}
