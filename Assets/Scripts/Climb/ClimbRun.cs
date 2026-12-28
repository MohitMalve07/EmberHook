using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    public enum NoteKind { Banked, Brazier, PotLost, HurlHit, Treasure, FallenLantern, RopeBounced }

    /// <summary>A body the hero threw down.</summary>
    public sealed class HurledBody
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public readonly EnemyKind Type;
        public readonly HashSet<Enemy> Hit = new();

        public HurledBody(Enemy enemy, float speed)
        {
            Position = enemy.Position;
            Velocity = Vector2.down * speed;
            Type = enemy.Type;
            Hit.Add(enemy);
        }
    }

    public sealed class LooseCoin
    {
        public Vector2 Position;
        public Vector2 Velocity;
    }

    /// <summary>One climb, from the first hook to the last flame.</summary>
    public sealed class ClimbRun
    {
        public const float StepTime = 1f / 60f;
        private const float BuildAhead = 40f;
        private const float KeepBelow = 4f;
        private const float BodyRadius = 0.5f;
        private const float KnockSpeed = 2f;
        private const float TreasureGravity = 10f;
        private const float TreasureRise = 5f;
        private const float SkippedAfter = 6f;
        // Smaller than the drawn hero, so a touch that looks close is a miss.
        private const float HeroHitWidth = 0.3f;
        private const float HeroHitHeight = 0.55f;

        private readonly ClimbTuning _tuning;
        private readonly float _startY;
        private readonly List<Enemy> _sparked = new();
        private readonly List<HurledBody> _bodies = new();
        private readonly List<LooseCoin> _coins = new();
        private readonly Dictionary<HookTarget, FallenLantern> _lanterns = new();
        private Enemy _struck;
        private HookTarget _treasure;
        private float _treasureSpeed;
        private float _safe;

        public uint Seed { get; }
        public Tower Tower { get; }
        public Climber Hero { get; }
        public Blaze Blaze { get; }
        public CoinPot Pot { get; } = new();
        public SparkGun Lantern { get; }
        public RunStats Stats { get; } = new();
        public IReadOnlyList<HurledBody> Bodies => _bodies;
        public IReadOnlyList<LooseCoin> Coins => _coins;

        public Heat Heat => LanternHeat.At(Hero.Chain);
        public int Flames { get; private set; }
        public bool Safe => _safe > 0f;
        public float Seconds { get; private set; }
        public bool Started { get; private set; }
        public bool Ended { get; private set; }
        /// <summary>What took the last flame.</summary>
        public string EndCause { get; private set; } = "";

        /// <summary>Best height so far, in meters.</summary>
        public int Height { get; private set; }

        // The latest thing worth telling the player. NoteCount goes up with each one.
        public NoteKind Note { get; private set; }
        public int NoteCoins { get; private set; }
        public int NoteCount { get; private set; }

        public ClimbRun(uint seed, ClimbTuning tuning, IReadOnlyList<FallenLantern> lanterns = null)
        {
            Seed = seed;
            _tuning = tuning;
            _startY = tuning.heroHalfHeight;
            Flames = tuning.flames;
            Tower = new Tower(seed, tuning);
            Hero = new Climber(new Vector2(0f, _startY), tuning);
            Blaze = new Blaze(Hero.FeetY, tuning);
            Lantern = new SparkGun(tuning);
            Tower.BuildTo(BuildAhead);

            if (lanterns == null) return;
            foreach (FallenLantern lantern in lanterns)
            {
                // The middle of the shaft is within reach from either wall.
                var target = new HookTarget(new Vector2(0f, _startY + lantern.height / tuning.metersPerUnit), TargetKind.FallenLantern);
                _lanterns.Add(target, lantern);
                Tower.AddTarget(target);
            }
        }

        public void Step(in ClimbInput input)
        {
            if (Ended) return;

            for (int i = 0; i < Tower.Enemies.Count; i++) Tower.Enemies[i].Step(Hero.Position, Heat, StepTime);
            if (Started) StepSparks();
            StepBodies();
            StepTreasure();

            HookTarget before = Hero.Hooked;
            Hero.Step(input, Tower, StepTime);
            if (Hero.Hooked != before) Claim(before, Hero.Hooked);
            if (Hero.RopeBounced)
            {
                Stats.RopeBounces++;
                Tell(NoteKind.RopeBounced, 0);
            }
            if (Hero.ArrivedAt != null) Arrive(Hero.ArrivedAt);
            if (Hero.LandedOn != null) Land(Hero.LandedOn);
            if (Heat > Stats.BestHeat) Stats.BestHeat = Heat;

            StepCoins();
            CountSkippedLedges();
            Height = Mathf.Max(Height, Mathf.FloorToInt((Hero.Position.y - _startY) * _tuning.metersPerUnit));

            // The clock and the Blaze wait for the first hook.
            Started |= Hero.Hooks > 0;
            if (!Started) return;
            Seconds += StepTime;
            _safe = Mathf.Max(0f, _safe - StepTime);
            Blaze.Step(Hero.FeetY, _tuning.TierAt(Height), StepTime);
            TouchEnemies();
            if (!Ended && Hero.FeetY <= Blaze.Y) TouchBlaze();

            Tower.BuildTo(Hero.Position.y + BuildAhead);
            Tower.RemoveBelow(Blaze.Y - KeepBelow);
        }

        private static void Claim(HookTarget before, HookTarget now)
        {
            if (before is Enemy left) left.Claimed = false;
            if (now is Enemy hooked) hooked.Claimed = true;
        }

        private void Arrive(HookTarget target)
        {
            switch (target.Kind)
            {
                case TargetKind.Ring:
                    Pot.HookRing(Hero.Chain);
                    break;
                case TargetKind.Enemy:
                    Pot.HookEnemy(Hero.Chain);
                    Strike((Enemy)target);
                    break;
                case TargetKind.FallenLantern:
                    FallenLantern lantern = _lanterns[target];
                    lantern.Claimed = true;
                    target.Gone = true;
                    Stats.LanternsClaimed++;
                    Pay(NoteKind.FallenLantern, lantern.bonus);
                    break;
                case TargetKind.Treasure:
                    target.Gone = true;
                    _treasure = null;
                    Pay(NoteKind.Treasure, _tuning.treasureCoins);
                    break;
            }
        }

        private void Strike(Enemy enemy)
        {
            _struck = enemy;
            enemy.Claimed = false;
            enemy.Hook();
            if (enemy.Shielded) Strip(enemy);
            else if (enemy.Damage(_tuning.strikeDamage)) HookKill(enemy);
        }

        private void Strip(Enemy enemy)
        {
            enemy.Strip();
            for (int i = 0; i < _tuning.shieldCoins; i++)
            {
                float side = _tuning.shieldCoins == 1 ? 0f : 2f * i / (_tuning.shieldCoins - 1) - 1f;
                // They rise with the hero, who can steer into them.
                _coins.Add(new LooseCoin { Position = enemy.Position, Velocity = new Vector2(side * 2f, _tuning.launchSpeed + 1f) });
            }
        }

        private void HookKill(Enemy enemy)
        {
            enemy.Gone = true;
            Stats.HookKills++;
            _bodies.Add(new HurledBody(enemy, _tuning.hurlSpeed));
        }

        private void StepSparks()
        {
            Lantern.Step(Hero.Position, Heat, Tower, _sparked, StepTime);
            foreach (Enemy enemy in _sparked)
            {
                if (enemy.SinceHooked <= _tuning.hookKillTime) HookKill(enemy);
                else Stats.SparkKills++;
            }
        }

        private void StepBodies()
        {
            float limit = _tuning.shaftHalfWidth - BodyRadius;
            for (int b = _bodies.Count - 1; b >= 0; b--)
            {
                HurledBody body = _bodies[b];
                body.Velocity.y = Mathf.Max(body.Velocity.y - _tuning.gravity * StepTime, -_tuning.hurlMaxSpeed);
                body.Position += body.Velocity * StepTime;
                body.Position.x = Mathf.Clamp(body.Position.x, -limit, limit);

                for (int i = 0; i < Tower.Enemies.Count; i++)
                {
                    Enemy enemy = Tower.Enemies[i];
                    if (enemy.Gone || enemy.Claimed || !enemy.Hookable || !enemy.Touches(body.Position, BodyRadius) || !body.Hit.Add(enemy)) continue;
                    Stats.HurlHits++;
                    Pay(NoteKind.HurlHit, _tuning.hurlHitCoins);
                    body.Velocity.x = body.Position.x < enemy.Position.x ? -KnockSpeed : KnockSpeed;
                    if (enemy.Shielded) Strip(enemy);
                    else if (enemy.Damage(_tuning.strikeDamage)) enemy.Gone = true;
                }

                if (body.Position.y > Blaze.Y) continue;
                _bodies.RemoveAt(b);
                if (Blaze.Eat()) ThrowTreasure();
            }
        }

        private void ThrowTreasure()
        {
            if (_treasure != null) return; // one at a time
            float rise = Mathf.Max(TreasureRise, Hero.Position.y + TreasureRise - Blaze.Y);
            _treasureSpeed = Mathf.Sqrt(2f * TreasureGravity * rise);
            _treasure = new HookTarget(new Vector2(Hero.Position.x > 0f ? -1.5f : 1.5f, Blaze.Y), TargetKind.Treasure);
            Tower.AddTarget(_treasure);
        }

        private void StepTreasure()
        {
            if (_treasure == null || _treasure == Hero.Hooked) return; // it waits for the rope that caught it
            _treasureSpeed -= TreasureGravity * StepTime;
            _treasure.Position += Vector2.up * (_treasureSpeed * StepTime);
            if (_treasureSpeed > 0f || _treasure.Position.y > Blaze.Y) return;
            _treasure.Gone = true;
            _treasure = null;
        }

        private void StepCoins()
        {
            for (int i = _coins.Count - 1; i >= 0; i--)
            {
                LooseCoin coin = _coins[i];
                coin.Velocity.y -= _tuning.gravity * StepTime;
                coin.Position += coin.Velocity * StepTime;
                bool rising = coin.Velocity.y > _tuning.launchSpeed - 2f; // let them burst out before they can be caught
                bool caught = !rising && Vector2.Distance(coin.Position, Hero.Position) <= _tuning.coinPickupRadius;
                if (caught) Pot.Bank(1);
                if (caught || coin.Position.y < Blaze.Y) _coins.RemoveAt(i);
            }

            if (Heat < Heat.Bright) return;
            for (int i = Tower.HiddenCoins.Count - 1; i >= 0; i--)
            {
                if (Vector2.Distance(Tower.HiddenCoins[i], Hero.Position) > _tuning.coinPickupRadius) continue;
                Tower.TakeHiddenCoin(i);
                Pot.Bank(1);
            }
        }

        private void Land(Ledge ledge)
        {
            bool ignites = ledge.Brazier && !ledge.Lit && Hero.Chain >= _tuning.brazierMinChain;
            ledge.Lit |= ignites;
            if (!ledge.Landed) Stats.LedgesLanded++;
            ledge.Landed = ledge.Passed = true;
            Hero.EndChain();
            if (Pot.Held == 0) return;
            if (ignites) Stats.PotsAtBraziers++;
            else Stats.PotsAtLedges++;
            Tell(ignites ? NoteKind.Brazier : NoteKind.Banked, Pot.Pay(ignites));
        }

        private void CountSkippedLedges()
        {
            for (int i = 0; i < Tower.Ledges.Count; i++)
            {
                Ledge ledge = Tower.Ledges[i];
                if (ledge.Passed || Hero.FeetY < ledge.Top.y + SkippedAfter) continue;
                ledge.Passed = true;
                if (Pot.Held > 0) Stats.LedgesSkipped++;
            }
        }

        private void TouchEnemies()
        {
            if (_struck != null && (_struck.Gone || !Touching(_struck))) _struck = null;
            for (int i = 0; i < Tower.Enemies.Count; i++)
            {
                Enemy enemy = Tower.Enemies[i];
                if (enemy.Gone || enemy == _struck || !Touching(enemy)) continue;
                if (enemy.Hookable && Hero.State != HookState.Ready) continue; // the rope carries the hero past
                Hurt(enemy.Type.ToString());
                if (Ended) return;
            }
        }

        private bool Touching(Enemy enemy)
        {
            Vector2 offset = enemy.Position - Hero.Position;
            var nearest = new Vector2(Mathf.Clamp(offset.x, -HeroHitWidth, HeroHitWidth), Mathf.Clamp(offset.y, -HeroHitHeight, HeroHitHeight));
            return enemy.Touches(Hero.Position + nearest, 0f);
        }

        private void TouchBlaze()
        {
            Hurt("Blaze");
            if (Ended) return;
            Claim(Hero.Hooked, null);
            Hero.Throw(_tuning.blazeThrowHeight); // even during safe time, or the hero would sink in
        }

        private void Hurt(string cause)
        {
            if (Safe) return;
            _safe = _tuning.safeTime;
            Flames--;
            if (cause == "Blaze") Stats.HurtByBlaze++;
            else Stats.HurtByEnemies++;
            int lost = Pot.Lose();
            if (lost > 0)
            {
                Stats.PotsLost++;
                Tell(NoteKind.PotLost, lost);
            }
            if (Flames > 0) return;
            Ended = true;
            EndCause = cause;
        }

        private void Pay(NoteKind kind, int coins)
        {
            Pot.Bank(coins);
            Tell(kind, coins);
        }

        private void Tell(NoteKind kind, int coins)
        {
            Note = kind;
            NoteCoins = coins;
            NoteCount++;
        }
    }
}
