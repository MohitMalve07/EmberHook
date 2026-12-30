using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    public enum NoteKind
    {
        Banked, Brazier, PotLost, HurlHit, Treasure, FallenLantern, RopeBounced,
        ToppleHit, Singed, SecretDoor, WickLit, CandleSpent, Stolen, BossBeaten, LetGo, NewFloor, Fused, Borrowed, SecondWind, Candle
    }

    /// <summary>A body the hero threw down.</summary>
    public sealed class HurledBody
    {
        public const float StartRadius = 0.5f;
        /// <summary>The Wrecking Ball fusion makes it grow.</summary>
        public float Radius = StartRadius;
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

    /// <summary>What a Bellows Imp shoots. It flies straight.</summary>
    public sealed class Fireball
    {
        public const float Radius = 0.3f;
        public Vector2 Position;
        public Vector2 Velocity;
    }

    /// <summary>A burning drop from a falling topple, with the Hot Oil wick. It never hurts the hero.</summary>
    public sealed class OilDrop
    {
        public const float Radius = 0.4f;
        public Vector2 Position;
        public Vector2 Velocity;
        public float Left;
        public Topple From;
        public readonly HashSet<Enemy> Hit = new();
    }

    public sealed class LooseCoin
    {
        /// <summary>A magnet has it. It flies to the hero and cannot be lost.</summary>
        public bool Pulled;
        public Vector2 Position;
        public Vector2 Velocity;
    }

    /// <summary>One climb, from the first hook to the last flame.</summary>
    public sealed partial class ClimbRun
    {
        public const float StepTime = 1f / 60f;
        private const float BuildAhead = 40f;
        private const float KeepBelow = 4f;
        private const float LentX = 2.6f; // to one side, or he would trade a lantern he paid for by accident
        private const float CandleRange = 15f; // in units, where one looks for a free spot
        private const float CandleClear = 1.8f;
        private const float KnockSpeed = 2f;
        private const float TreasureGravity = 10f;
        private const float TreasureRise = 5f;
        private const float SkippedAfter = 6f;
        private const float FireballLost = 20f; // beyond any screen
        // Smaller than the drawn hero, so a touch that looks close is a miss.
        private static readonly Vector2 HeroHalf = new(0.3f, 0.55f);

        private readonly ClimbTuning _tuning;
        private readonly float _startY;
        private readonly List<Enemy> _sparked = new();
        private readonly List<HurledBody> _bodies = new();
        private readonly List<LooseCoin> _coins = new();
        private readonly List<Vector2> _candles = new();
        private readonly List<Fireball> _fireballs = new();
        private readonly List<Vector2> _burst = new();
        private readonly List<OilDrop> _oil = new();
        private readonly List<Vector2> _arc = new();
        private readonly Dictionary<HookTarget, FallenLantern> _lanterns = new();
        private Enemy _struck;
        private HookTarget _treasure;
        private float _treasureSpeed;
        private float _safe;
        private float _slow;
        private float _nextWickY;
        private bool _nearMiss;
        private float _singedWait;
        private int _firesLit;
        private int _hurtsBeforeFight;
        private bool _candleSpent;
        private bool _stolen;
        private int _floor;
        private readonly IReadOnlyList<LanternKind> _lendable;
        private readonly SeededRng _lending; // its own, or the towers would change with what he owns
        private int _nextLentFloor;
        private readonly SeededRng _candleRng; // its own too, so the towers stay the same
        private float _nextCandleY;

        public uint Seed { get; }
        public Tower Tower { get; }
        public Climber Hero { get; }
        public Blaze Blaze { get; }
        public CoinPot Pot { get; }
        public SparkGun Lantern { get; }
        /// <summary>What he set out with. A borrowed lantern hangs in its place until the floor ends.</summary>
        public LanternKind Carried { get; }
        public RunStats Stats { get; } = new();
        public WickSet Wicks { get; }
        /// <summary>The row of three on its way down, or null.</summary>
        public WickRow Row { get; private set; }
        /// <summary>The boss being fought right now, or null. The camera is locked while it is set.</summary>
        public Boss Fight { get; private set; }
        /// <summary>This run started with the fixed opening.</summary>
        public bool Opening { get; }
        public IReadOnlyList<HurledBody> Bodies => _bodies;
        public IReadOnlyList<LooseCoin> Coins => _coins;
        /// <summary>Each gives a flame back when he touches it.</summary>
        public IReadOnlyList<Vector2> Candles => _candles;
        public IReadOnlyList<Fireball> Fireballs => _fireballs;
        /// <summary>Where enemies ended in this step without being thrown down.</summary>
        public IReadOnlyList<Vector2> Burst => _burst;
        public IReadOnlyList<OilDrop> Oil => _oil;
        /// <summary>The path of the last Chain Lightning, from the enemy he struck.</summary>
        public IReadOnlyList<Vector2> Arc => _arc;
        public float SinceArc { get; private set; } = float.MaxValue;
        /// <summary>Gold Fishing took something in this step.</summary>
        public bool Fished { get; private set; }
        /// <summary>Where the Blaze last ate a body.</summary>
        public Vector2 MealAt { get; private set; }

        public Heat Heat => LanternHeat.At(Hero.Chain);
        public int Flames { get; private set; }
        /// <summary>He can never have more. The Glass Lamp takes one away.</summary>
        public int MostFlames { get; private set; }
        public bool Safe => _safe > 0f;
        public float Seconds { get; private set; }
        public bool Started { get; private set; }
        public bool Ended { get; private set; }
        /// <summary>What took the last flame.</summary>
        public string EndCause { get; private set; } = "";

        /// <summary>Best height so far, in meters.</summary>
        public int Height { get; private set; }
        /// <summary>The floor of the best height.</summary>
        public Floor Floor => _tuning.FloorAt(Height);

        // The latest thing worth telling the player. NoteCount goes up with each one.
        public NoteKind Note { get; private set; }
        public int NoteCoins { get; private set; }
        public int NoteCount { get; private set; }
        public Wick NoteWick { get; private set; }
        public Fusion NoteFusion { get; private set; }
        /// <summary>The lanterns he took from their hooks, in order. The last one is the one a note tells of.</summary>
        public List<LanternKind> Borrowed { get; } = new();

        /// <param name="lendable">What may hang in the rooms: the lanterns he does not own. Null for none.</param>
        public ClimbRun(uint seed, ClimbTuning tuning, IReadOnlyList<FallenLantern> lanterns = null, bool opening = false,
            LanternKind carried = LanternKind.Tallow, IReadOnlyList<LanternKind> lendable = null)
        {
            Seed = seed;
            _tuning = tuning;
            _startY = tuning.heroHalfHeight;
            Flames = MostFlames = tuning.flames;
            Pot = new CoinPot(tuning.potBonus);
            Opening = opening;
            Tower = new Tower(seed, tuning, opening);
            Wicks = new WickSet(seed);
            _nextWickY = _startY + tuning.firstWickMeters / tuning.metersPerUnit;
            Hero = new Climber(new Vector2(0f, _startY), tuning);
            Blaze = new Blaze(Hero.FeetY, tuning);
            Lantern = new SparkGun(tuning, carried);
            Carried = carried;
            _lendable = lendable ?? System.Array.Empty<LanternKind>();
            _lending = new SeededRng(seed ^ 0x1A27E121u);
            _nextLentFloor = opening ? 1 : 0; // the first rooms teach one thing at a time
            _candleRng = new SeededRng(seed ^ 0xCA4D1E5u);
            _nextCandleY = Mathf.Max(_startY + tuning.firstCandleMeters / tuning.metersPerUnit, Tower.TaughtTo);

            if (lanterns != null) Hang(lanterns);
            Build(BuildAhead);
        }

        private void Hang(IReadOnlyList<FallenLantern> lanterns)
        {
            foreach (FallenLantern lantern in lanterns)
            {
                // The middle of the shaft is within reach from either wall.
                var target = new HookTarget(new Vector2(0f, _startY + lantern.height / _tuning.metersPerUnit), TargetKind.FallenLantern);
                _lanterns.Add(target, lantern);
                Tower.AddTarget(target);
            }
        }

        private void Build(float height)
        {
            Boss before = Tower.Boss;
            Tower.BuildTo(height);
            Lend(height);
            HangCandle(height);
            if (Tower.Boss == before) return;
            float top = ArenaTop;
            // A run that ended in the arena would leave its lantern inside the boss. It waits below the arena instead.
            foreach (HookTarget lantern in _lanterns.Keys)
                if (lantern.Position.y > Tower.Boss.Bottom && lantern.Position.y < top)
                    lantern.Position = new Vector2(lantern.Position.x, Tower.Boss.Bottom - 1f);
        }

        private float ArenaTop => Tower.Boss.Bottom + _tuning.FloorAt(Tower.Boss.Bottom * _tuning.metersPerUnit).arena.height;

        /// <summary>Hangs one lantern low on each floor, once those rooms are built.</summary>
        private void Lend(float builtTo)
        {
            if (_lendable.Count == 0) return;
            float floor = _nextLentFloor * _tuning.floorMeters;
            float from = (floor + _tuning.lentFromMeters) / _tuning.metersPerUnit, to = (floor + _tuning.lentToMeters) / _tuning.metersPerUnit;
            if (builtTo < to + Tower.WidestClear || Tower.Boss != null && !Tower.Boss.Beaten) return;
            _nextLentFloor++;
            LanternKind lantern = _lendable[_lending.NextInt(0, _lendable.Count)];
            if (FreeSpot(_lending.NextFloat(), from, to, _nextLentFloor % 2 == 0 ? 1f : -1f, out Vector2 at)) Tower.AddTarget(new LentLantern(at, lantern));
        }

        /// <summary>Hangs the next candle, once those rooms are built. Never in an arena: beating the boss heals already.</summary>
        private void HangCandle(float builtTo)
        {
            if (_tuning.candleEveryMeters <= 0f) return;
            float to = _nextCandleY + CandleRange;
            if (builtTo < to + Tower.WidestClear) return;
            if (Tower.Boss != null && to > Tower.Boss.Bottom)
            {
                _nextCandleY = Mathf.Max(_nextCandleY, ArenaTop);
                if (!Tower.Boss.Beaten || builtTo < _nextCandleY + CandleRange + Tower.WidestClear) return; // nothing is built up there yet
                to = _nextCandleY + CandleRange;
            }
            if (FreeSpot(_candleRng.NextFloat(), _nextCandleY, to, _candleRng.NextFloat() < 0.5f ? -1f : 1f, out Vector2 at)) _candles.Add(at);
            _nextCandleY += _tuning.candleEveryMeters / _tuning.metersPerUnit * Mathf.Lerp(0.8f, 1.2f, _candleRng.NextFloat());
        }

        /// <summary>The first place beside the middle that is clear of everything, searched upward from a random height.</summary>
        private bool FreeSpot(float start, float from, float to, float firstSide, out Vector2 at)
        {
            for (float up = 0f; up < 1f; up += 0.02f)
            {
                float y = Mathf.Lerp(from, to, Mathf.Repeat(start + up, 1f));
                for (int side = -1; side <= 1; side += 2)
                {
                    at = new Vector2(side * firstSide * LentX, y);
                    if (Tower.RoomFor(at) && !IsNearCandle(at)) return true;
                }
            }
            at = default;
            return false;
        }

        private bool IsNearCandle(Vector2 at)
        {
            foreach (Vector2 candle in _candles)
                if (Vector2.Distance(candle, at) < CandleClear) return true;
            return false;
        }

        /// <summary>Seconds of slow motion asked for since the last call. The simulation itself never slows.</summary>
        public float TakeSlow()
        {
            float slow = _slow;
            _slow = 0f;
            return slow;
        }

        public void Step(in ClimbInput input)
        {
            if (Ended) return;

            _burst.Clear();
            Fished = false;
            foreach (Enemy enemy in Tower.Enemies)
                enemy.Step(Hero.Position, Heat, StepTime, Fight == null && enemy.Position.y > Blaze.Y); // nothing attacks out of the fire, unseen, or during a boss fight
            if (Started) StepSparks();
            StepBodies();
            StepTopples();
            StepOil();
            SinceArc += StepTime;
            StepTreasure();
            ShowSecretDoors();
            Tower.StepChests();

            Tower.TurnGears(StepTime);
            HookTarget before = Hero.Hooked;
            Hero.Fighting = Fight != null;
            Hero.Step(input, Tower, StepTime);
            if (Hero.Hooked != before) Claim(before, Hero.Hooked);
            if (Hero.RopeBounced)
            {
                Stats.RopeBounces++;
                Tell(NoteKind.RopeBounced, 0);
            }
            if (Hero.LetGo) Tell(NoteKind.LetGo, 0);
            if (Hero.ArrivedAt != null) Arrive(Hero.ArrivedAt);
            if (Hero.LandedOn != null) Land(Hero.LandedOn);
            BurnLedges();
            if (Heat > Stats.BestHeat) Stats.BestHeat = Heat;

            StepCoins();
            StepCandles();
            StepWicks();
            CountSkippedLedges();
            Height = Mathf.Max(Height, Mathf.FloorToInt((Hero.Position.y - _startY) * _tuning.metersPerUnit));
            if (Stats.Hurts == 0) Stats.UnhurtMeters = Height;
            if (_tuning.FloorNumber(Height) > _floor)
            {
                _floor = _tuning.FloorNumber(Height);
                if (Lantern.Kind != Carried) Lantern.Kind = Carried;
                Tell(NoteKind.NewFloor, 0);
            }

            // The clock and the Blaze wait for the first hook.
            Started |= Hero.Hooks > 0;
            if (!Started) return;
            Seconds += StepTime;
            _safe = Mathf.Max(0f, _safe - StepTime);
            StepFight();
            if (Fight != null) Blaze.Wait(Fight.Bottom, Hero.FeetY, StepTime);
            else Blaze.Step(Hero.FeetY, _tuning.TierAt(Height), StepTime);
            StepTheft();
            TouchEnemies();
            StepFireballs();
            if (!Ended && Fight != null && Fight.Gap(Hero.Position, HeroHalf) <= 0f) Hurt(Fight.Name);
            if (!Ended && Hero.FeetY <= Blaze.Y) TouchBlaze();

            StepNearMiss();
            if (Ended) return;

            Build(Hero.Position.y + BuildAhead);
            Tower.RemoveBelow(Blaze.Y - KeepBelow);
        }

        private static void Claim(HookTarget before, HookTarget now)
        {
            if (before is Enemy left) left.Claimed = false;
            if (now is Enemy hooked) hooked.Claimed = true;
        }

        private void Arrive(HookTarget target)
        {
            bool liar = target is Enemy { Type: EnemyKind.FalseRing };
            switch (target.Kind)
            {
                case TargetKind.Ring:
                    if (Fight == null) Pot.HookRing(Hero.Chain); // or waiting in the arena would earn coins forever
                    break;
                case TargetKind.Bolt:
                    Pot.HookRing(Hero.Chain);
                    Pull((Topple)target);
                    break;
                case TargetKind.SecretDoor:
                    target.Gone = true;
                    Stats.DoorsOpened++;
                    Pay(NoteKind.SecretDoor, _tuning.treasureCoins);
                    break;
                case TargetKind.BossPart:
                    Tower.Boss.Pull(target);
                    _slow = _tuning.hitSlow;
                    break;
                case TargetKind.BossWeakPoint:
                    Stats.Strikes++;
                    Pot.HookEnemy(Hero.Chain);
                    _slow = _tuning.hitSlow;
                    if (Tower.Boss.Damage(_tuning.strikeDamage)) WinFight();
                    break;
                case TargetKind.Enemy when liar:
                    target.Gone = true; // it bites once and pays nothing
                    _burst.Add(target.Position);
                    Hurt(EnemyKind.FalseRing.ToString());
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
                case TargetKind.LentLantern:
                    target.Gone = true;
                    Lantern.Kind = ((LentLantern)target).Lantern;
                    Borrowed.Add(Lantern.Kind);
                    Tell(NoteKind.Borrowed, 0);
                    break;
                case TargetKind.Treasure when target is Chest chest:
                    Open(chest);
                    break;
                case TargetKind.Treasure:
                    TakeTreasure();
                    break;
            }
            if (Wicks.Has(Wick.MagnetTip) && !liar) PullCoins();
        }

        private void StepCoins()
        {
            for (int i = _coins.Count - 1; i >= 0; i--)
            {
                LooseCoin coin = _coins[i];
                if (coin.Pulled)
                {
                    coin.Position = Vector2.MoveTowards(coin.Position, Hero.Position, _tuning.magnetSpeed * StepTime);
                    if (coin.Position != Hero.Position) continue;
                    Pot.Bank(1);
                    _coins.RemoveAt(i);
                    continue;
                }
                coin.Velocity.y -= _tuning.gravity * StepTime;
                coin.Position += coin.Velocity * StepTime;
                bool rising = coin.Velocity.y > Hero.LaunchSpeed - 2f; // let them burst out before they can be caught
                float gap = Vector2.Distance(coin.Position, Hero.Position);
                bool caught = !rising && gap <= _tuning.coinPickupRadius;
                if (caught) Pot.Bank(1);
                else coin.Pulled = !rising && gap <= _tuning.coinPickupRadius + _tuning.coinMagnet;
                if (caught || !coin.Pulled && coin.Position.y < Blaze.Y) _coins.RemoveAt(i);
            }

            if (Heat < Heat.Bright) return;
            for (int i = Tower.HiddenCoins.Count - 1; i >= 0; i--)
            {
                Vector2 at = Tower.HiddenCoins[i];
                float gap = Vector2.Distance(at, Hero.Position);
                if (gap > _tuning.coinPickupRadius + _tuning.coinMagnet) continue;
                Tower.TakeHiddenCoin(i);
                if (gap <= _tuning.coinPickupRadius) Pot.Bank(1);
                else _coins.Add(new LooseCoin { Position = at, Pulled = true });
            }
        }

        private void StepCandles()
        {
            for (int i = _candles.Count - 1; i >= 0; i--)
            {
                bool taken = Vector2.Distance(_candles[i], Hero.Position) <= _tuning.candlePickupRadius;
                if (taken || _candles[i].y < Blaze.Y) _candles.RemoveAt(i);
                if (!taken) continue;
                if (Flames == MostFlames)
                {
                    Pay(NoteKind.Candle, _tuning.candleCoins);
                    continue;
                }
                Heal();
                Stats.CandlesTaken++;
                Tell(NoteKind.Candle, 0);
            }
        }

        private void Land(Ledge ledge)
        {
            bool ignites = ledge.Brazier && !ledge.Lit && Hero.Chain >= _tuning.brazierMinChain;
            ledge.Lit |= ignites;
            if (ignites) Stats.BraziersLit++;
            if (ignites && Wicks.Has(Wick.WarmHeart) && ++_firesLit % _tuning.warmHeartEvery == 0) Heal();
            if (!ledge.Landed) Stats.LedgesLanded++;
            ledge.Landed = ledge.Passed = true;
            ledge.Burning |= ledge.Wooden;
            Hero.EndChain(Wicks.Has(Wick.SlowBurn));
            bool shortFuse = Wicks.Has(Wick.ShortFuse);
            if (Pot.Held == 0 || shortFuse && !ignites) return;
            if (ignites) Stats.PotsAtBraziers++;
            else Stats.PotsAtLedges++;
            int paid = Pot.Pay(!ignites ? 1 : shortFuse ? 4 : 2);
            Stats.BestPot = Mathf.Max(Stats.BestPot, paid);
            Tell(ignites ? NoteKind.Brazier : NoteKind.Banked, paid);
        }

        private void BurnLedges()
        {
            for (int i = Tower.Ledges.Count - 1; i >= 0; i--)
            {
                Ledge ledge = Tower.Ledges[i];
                if (!ledge.Burning) continue;
                ledge.BurnedFor += StepTime;
                if (ledge.BurnedFor >= _tuning.ledgeBurnTime) Tower.RemoveLedge(ledge);
            }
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
            _slow = _tuning.hitSlow;
            Flames--;
            if (cause == "Blaze") Stats.HurtByBlaze++;
            else if (cause == Fight?.Name) Stats.HurtByBoss++;
            else Stats.HurtByEnemies++;
            int lost = Pot.Lose();
            if (lost > 0)
            {
                Stats.PotsLost++;
                Tell(NoteKind.PotLost, lost);
            }
            if (Flames > 0) return;
            if (Wicks.Has(Wick.SpareCandle) && !_candleSpent)
            {
                _candleSpent = true;
                Flames = 1;
                Tell(NoteKind.CandleSpent, 0);
                return;
            }
            Ended = true;
            EndCause = cause;
        }

        /// <summary>The Second Wind: he goes on from here with one flame, once per run. Only after the run has ended.</summary>
        public void Revive()
        {
            Ended = false;
            EndCause = "";
            Stats.SecondWinds++;
            Flames = 1;
            _safe = _tuning.safeTime;
            Claim(Hero.Hooked, null);
            // As high as the Blaze itself would throw him. From far above it a hop is enough, and keeps him in sight in an arena.
            Hero.Throw(Mathf.Max(_tuning.secondWindHop, _tuning.blazeThrowHeight - Mathf.Max(0f, Hero.FeetY - Blaze.Y)));
            Blaze.DropBack(_tuning.secondWindDrop);
            Tell(NoteKind.SecondWind, 0);
        }

        private void Heal() => Flames = Mathf.Min(Flames + 1, MostFlames);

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
