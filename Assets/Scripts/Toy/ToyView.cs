using System;
using UnityEngine;

namespace EmberHook
{
    /// <summary>Draws the tower, its enemies and the rope. Reads the run and never changes it.</summary>
    public sealed class ToyView : MonoBehaviour
    {
        [Serializable]
        private struct EnemyLook
        {
            public EnemyKind type;
            public SpriteClip idle;
            public SpriteClip warn;
            public Sprite hurled;
        }

        private const float CandleBob = 1.5f, CandleBobRate = 4f; // art pixels
        private const float HeroAboveBottom = 8f;
        private const float CameraSpeed = 12f;
        private const float BelowArena = 1.5f;
        private const float FrameMoveTime = 0.05f;
        private const float TurnRate = 10f;
        private const int InFrontOfPlay = 34; // above the hero, below the front layer and the Blaze
        private const int FirstMark = 100; // lower, it would stand in the first rooms
        private const float LedgeOutline = 2f / PixelScreen.PixelsPerUnit;

        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private FloorLooks looks;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private WallLight wallLight;
        [SerializeField] private Transform walls;
        [SerializeField] private SpriteRenderer backWall;
        [SerializeField] private WallProps props;
        [SerializeField] private HeroView hero;
        [SerializeField] private BlazeView blaze;
        [SerializeField] private LineRenderer rope;
        [Tooltip("Across the shaft where his best climb ended.")]
        [SerializeField] private SpriteRenderer bestMark;

        [Header("Target frame")]
        [SerializeField] private SpriteRenderer frame;
        [SerializeField] private SpriteRenderer blockedCross;
        [SerializeField] private Sprite frameReady;
        [Tooltip("The target is found, but a tap does not hook it yet: he is on the rope, or his hand is empty.")]
        [SerializeField] private Sprite frameWaiting;

        [Header("Copied as needed")]
        [SerializeField] private SpriteRenderer ringPrefab;
        [SerializeField] private SpriteRenderer gearPrefab;
        [SerializeField] private SpriteRenderer ledgePrefab;
        [SerializeField] private SpriteRenderer brazierPrefab;
        [SerializeField] private SpriteRenderer enemyPrefab;
        [SerializeField] private SpriteRenderer shieldPrefab;
        [SerializeField] private SpriteRenderer warningPrefab;
        [SerializeField] private SpriteRenderer sparkPrefab;
        [SerializeField] private SpriteRenderer coinPrefab;
        [SerializeField] private SpriteRenderer prizePrefab;
        [SerializeField] private SpriteClip candle;
        [SerializeField] private SpriteRenderer fireballPrefab;

        [Header("Looks")]
        [SerializeField] private EnemyLook[] enemyLooks;
        [Tooltip("Wood can burn, so it looks the same on every floor.")]
        [SerializeField] private Sprite[] woodLedges;
        [SerializeField] private SpriteClip burningLedge;
        [SerializeField] private Sprite liftingGear;
        [Tooltip("While its ring sinks. A gear that lifts is brighter, because that is the moment to let go.")]
        [SerializeField] private Sprite sinkingGear;
        [SerializeField] private SpriteClip fireball;
        [SerializeField] private SpriteClip brazierDark;
        [SerializeField] private SpriteClip brazierLit;
        [SerializeField] private Sprite fallenLantern;
        [SerializeField] private Sprite treasure;
        [SerializeField] private Sprite shutTreasure;
        [Tooltip("In the order of the LanternKind enum. The Tallow is never lent, so its place is not used.")]
        [SerializeField] private Sprite[] lentLanterns;
        [SerializeField] private Sprite spark;
        [Tooltip("Flies up to the right.")]
        [SerializeField] private Sprite slantedSpark;
        [SerializeField] private Sprite heavySpark;

        private const float HeavyFrom = 1.5f; // in Tallow sparks

        private SpritePool _rings, _ledges, _braziers, _enemies, _shields, _warnings, _sparks, _coins, _prizes, _fireballs, _gears;
        private SpritePool[] _pools;
        private Vector2 _heroBefore;
        private HookTarget _framed;
        private Vector2 _frameFrom;
        private float _frameTime;
        private float _cameraY;

        public Vector3 FramePosition => frame.transform.position;
        public bool FrameVisible => frame.enabled;
        /// <summary>Where the hero is drawn, between two steps.</summary>
        public Vector2 HeroAt { get; private set; }

        private void Awake()
        {
            _pools = new[]
            {
                _rings = new SpritePool(ringPrefab), _ledges = new SpritePool(ledgePrefab), _braziers = new SpritePool(brazierPrefab),
                _enemies = new SpritePool(enemyPrefab), _shields = new SpritePool(shieldPrefab), _warnings = new SpritePool(warningPrefab),
                _sparks = new SpritePool(sparkPrefab), _coins = new SpritePool(coinPrefab), _prizes = new SpritePool(prizePrefab),
                _fireballs = new SpritePool(fireballPrefab), _gears = new SpritePool(gearPrefab)
            };
        }

        /// <param name="best">His best height before this run in meters, or 0.</param>
        public void Begin(ClimbRun run, int best)
        {
            float at = run.Hero.Position.y + best / tuning.metersPerUnit;
            bestMark.transform.position = PixelScreen.Snap(new Vector2(0f, at));
            // His fallen lantern often hangs right there, and says the same.
            bestMark.enabled = best >= FirstMark;
            foreach (HookTarget target in run.Tower.Targets)
                if (target.Kind == TargetKind.FallenLantern && Mathf.Abs(target.Position.y - at) < 2f) bestMark.enabled = false;
            _heroBefore = HeroAt = run.Hero.Position;
            _framed = null;
            hero.Begin(run);
            blaze.Begin(run);
            wallLight.Begin(looks.IndexOf(run.Floor.name));
            _cameraY = CameraGoal(run, run.Hero.Position.y);
        }

        /// <summary>Bare bricks behind the results: everything in the shaft but the Blaze disappears.</summary>
        public void CoverPlay(bool covered)
        {
            backWall.sortingOrder = covered ? InFrontOfPlay : 0;
            frame.gameObject.SetActive(!covered);
        }

        public void Wear(AvatarKind avatar) => hero.Wear(avatar);

        public void BeforeStep(ClimbRun run) => _heroBefore = run.Hero.Position;

        /// <param name="blend">How far between the last two steps this frame falls, from 0 to 1.</param>
        public void Draw(ClimbRun run, float blend)
        {
            Vector2 heroAt = Vector2.Lerp(_heroBefore, run.Hero.Position, blend);
            HeroAt = heroAt;
            hero.Draw(run, heroAt);

            _cameraY = Mathf.Lerp(_cameraY, CameraGoal(run, heroAt.y), 1f - Mathf.Exp(-CameraSpeed * Time.deltaTime));
            viewCamera.transform.position = new Vector3(0f, _cameraY, -10f);
            walls.position = new Vector3(0f, Mathf.Floor(_cameraY / 1.25f) * 1.25f, 0f); // the brick pattern repeats every 20 px
            blaze.Draw(run, heroAt, _cameraY - viewCamera.orthographicSize);

            foreach (SpritePool pool in _pools) pool.Begin();
            Vector2 lanternAt = heroAt + HeroView.LanternHand;
            DrawTower(run, lanternAt);
            DrawEnemies(run);
            for (int i = 0; i < run.Lantern.Sparks.Count; i++) DrawSpark(run.Lantern.Sparks[i]);
            for (int i = 0; i < run.Coins.Count; i++) _coins.Place(run.Coins[i].Position);
            foreach (Vector2 at in run.Candles)
                _prizes.Place(at + Vector2.up * (Mathf.Round(CandleBob * Mathf.Sin(run.Seconds * CandleBobRate)) / PixelScreen.PixelsPerUnit)).sprite = candle.Loop(run.Seconds);
            foreach (Fireball ball in run.Fireballs) _fireballs.Place(ball.Position).sprite = fireball.Loop(run.Seconds);
            foreach (SpritePool pool in _pools) pool.End();

            wallLight.Draw(looks.IndexOf(run.Floor.name), lanternAt, run.Heat, run.Tower.Ledges, _cameraY, viewCamera.orthographicSize, run.Tower.Boss, run.Fight != null);
            props.Draw(run.Seed, run.Seconds);
            DrawFrame(run.Hero);
            DrawRope(run.Hero, hero.Hand);
        }

        /// <summary>Last of all, or the wall layers and the names on screen would move with it.</summary>
        public void Shake(Vector2 by) => viewCamera.transform.position += (Vector3)by;

        private void DrawTower(ClimbRun run, Vector2 lanternAt)
        {
            for (int i = 0; i < run.Tower.Targets.Count; i++)
            {
                HookTarget target = run.Tower.Targets[i];
                if (target.Gone) continue;
                if (target.Gear != null) DrawGear(target.Gear);
                if (target.Kind == TargetKind.Ring) _rings.Place(target.Position);
                else if (target is LentLantern lent) _prizes.Place(target.Position).sprite = lentLanterns[(int)lent.Lantern];
                else if (target.Kind is TargetKind.Treasure or TargetKind.FallenLantern)
                {
                    _prizes.Place(target.Position).sprite =
                        target.Kind != TargetKind.Treasure ? fallenLantern : target.Hidden ? shutTreasure : treasure;
                }
            }
            for (int i = 0; i < run.Tower.Ledges.Count; i++)
            {
                Ledge ledge = run.Tower.Ledges[i];
                SpriteRenderer drawn = _ledges.Place(ledge.Top);
                drawn.sprite = LedgeAt(ledge, run.Seconds);
                drawn.size = PixelScreen.Snap(new Vector2(ledge.HalfWidth * 2f + LedgeOutline, drawn.size.y));
                if (ledge.Brazier) _braziers.Place(ledge.Top).sprite = (ledge.Lit && !wallLight.Dimmed ? brazierLit : brazierDark).Loop(run.Seconds);
            }
            if (run.Heat < Heat.Bright) return;
            float inner = wallLight.Radii.y / PixelScreen.PixelsPerUnit;
            for (int i = 0; i < run.Tower.HiddenCoins.Count; i++)
                if (Vector2.Distance(run.Tower.HiddenCoins[i], lanternAt) <= inner) _coins.Place(run.Tower.HiddenCoins[i]);
        }

        private void DrawSpark(in SparkGun.Spark shot)
        {
            SpriteRenderer drawn = _sparks.Place(shot.Position);
            bool slanted = Mathf.Abs(shot.Velocity.x) > 0.5f * shot.Velocity.y;
            drawn.sprite = slanted ? slantedSpark : shot.Power > HeavyFrom ? heavySpark : spark;
            drawn.flipX = shot.Velocity.x < 0f;
        }

        private Sprite LedgeAt(Ledge ledge, float seconds)
        {
            if (ledge.Burning) return burningLedge.Loop(seconds);
            string floor = tuning.FloorAt(Mathf.Max(0f, ledge.Top.y * tuning.metersPerUnit)).name;
            Sprite[] ledges = ledge.Wooden ? woodLedges : looks.floors[looks.IndexOf(floor)].ledges;
            return ledges[Mathf.Abs(Mathf.RoundToInt(ledge.Top.y * 7f)) % ledges.Length];
        }

        private void DrawGear(Gear gear)
        {
            SpriteRenderer drawn = _gears.Place(gear.Center);
            drawn.transform.rotation = Quaternion.Euler(0f, 0f, gear.Turn);
            drawn.sprite = gear.Velocity.y > 0f ? liftingGear : sinkingGear;
        }

        private void DrawEnemies(ClimbRun run)
        {
            for (int i = 0; i < run.Tower.Enemies.Count; i++)
            {
                Enemy enemy = run.Tower.Enemies[i];
                if (enemy.Gone) continue;
                EnemyLook look = LookOf(enemy.Type);
                PlaceEnemy((enemy.Warning || enemy.Blinking ? look.warn : look.idle).Loop(run.Seconds), enemy.Position, 0f);
                if (enemy.Shielded) _shields.Place(enemy.Position);
                if (enemy.Warning) _warnings.Place(enemy.Position + Vector2.up * 1.2f);
            }
            float quarterTurn = 90f * Mathf.Floor(run.Seconds * TurnRate);
            for (int i = 0; i < run.Bodies.Count; i++) PlaceEnemy(LookOf(run.Bodies[i].Type).hurled, run.Bodies[i].Position, quarterTurn, run.Bodies[i].Radius / HurledBody.StartRadius);
        }

        private void PlaceEnemy(Sprite sprite, Vector2 at, float turn, float size = 1f)
        {
            SpriteRenderer drawn = _enemies.Place(at);
            drawn.sprite = sprite;
            drawn.transform.rotation = Quaternion.Euler(0f, 0f, turn);
            drawn.transform.localScale = new Vector3(size, size, 1f);
        }

        private EnemyLook LookOf(EnemyKind type)
        {
            foreach (EnemyLook look in enemyLooks)
                if (look.type == type) return look;
            throw new ArgumentOutOfRangeException(nameof(type), type, "no look for this enemy");
        }

        private void DrawFrame(Climber climber)
        {
            HookTarget target = climber.Aim;
            if (target != _framed)
            {
                bool wasShown = _framed != null;
                _framed = target;
                _frameFrom = wasShown || _framed == null ? (Vector2)frame.transform.position : _framed.Position;
                _frameTime = 0f;
            }
            _frameTime += Time.deltaTime;
            frame.enabled = _framed != null;
            frame.sprite = climber.TapHooks ? frameReady : frameWaiting;
            blockedCross.enabled = _framed != null && climber.FrameBlocked;
            if (_framed != null)
                frame.transform.position = Vector2.Lerp(_frameFrom, _framed.Position, _frameTime / FrameMoveTime);
        }

        private void DrawRope(Climber climber, Vector2 from)
        {
            rope.enabled = climber.Hooked != null;
            if (climber.Hooked == null) return;
            float reached = climber.State == HookState.Flying ? climber.ThrowProgress : 1f;
            rope.SetPosition(0, from);
            rope.SetPosition(1, Vector2.Lerp(from, climber.Hooked.Position, reached));
        }

        private float CameraGoal(ClimbRun run, float heroY)
        {
            // A boss fight holds still. Taller screens show more above the arena, behind the chain and the pot.
            float bottom = run.Fight != null ? run.Fight.Bottom - BelowArena : heroY - HeroAboveBottom;
            return bottom + viewCamera.orthographicSize;
        }
    }
}
