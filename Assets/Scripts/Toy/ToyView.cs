using System;
using UnityEngine;

namespace EmberHook
{
    /// <summary>Draws a run with gray boxes. Reads the run and never changes it.</summary>
    public sealed class ToyView : MonoBehaviour
    {
        [Serializable]
        private struct EnemyLook
        {
            public EnemyKind type;
            public Sprite sprite;
        }

        private const float HeroAboveBottom = 8f;
        private const float CameraSpeed = 12f;
        private const float BelowArena = 1.5f;
        private const float FrameMoveTime = 0.05f;
        private const float BlinkRate = 12f;
        private const float TurnRate = 10f;
        private static readonly Vector2 LanternHand = new(0.55f, -0.2f);

        // Art Bible flame colors: E2, E3, E3 and L0.
        private static readonly Color32[] FlameColors =
        {
            new(0xDB, 0x7F, 0x1F, 255), new(0xFF, 0xC1, 0x3D, 255), new(0xFF, 0xC1, 0x3D, 255), new(0xFF, 0xFD, 0xF5, 255)
        };

        [SerializeField] private Camera viewCamera;
        [SerializeField] private WallLight wallLight;
        [SerializeField] private Transform walls;
        [SerializeField] private Transform blaze;
        [SerializeField] private LineRenderer rope;

        [Header("Hero")]
        [SerializeField] private Transform hero;
        [SerializeField] private GameObject heroBody;
        [SerializeField] private SpriteRenderer lantern;

        [Header("Target frame")]
        [SerializeField] private SpriteRenderer frame;
        [SerializeField] private SpriteRenderer blockedCross;

        [Header("Copied as needed")]
        [SerializeField] private SpriteRenderer ringPrefab;
        [SerializeField] private SpriteRenderer ledgePrefab;
        [SerializeField] private SpriteRenderer brazierPrefab;
        [SerializeField] private SpriteRenderer enemyPrefab;
        [SerializeField] private SpriteRenderer shieldPrefab;
        [SerializeField] private SpriteRenderer warningPrefab;
        [SerializeField] private SpriteRenderer sparkPrefab;
        [SerializeField] private SpriteRenderer coinPrefab;
        [SerializeField] private SpriteRenderer prizePrefab;

        [Header("Looks")]
        [SerializeField] private EnemyLook[] enemyLooks;
        [SerializeField] private Sprite brazierDark;
        [SerializeField] private Sprite brazierLit;
        [SerializeField] private Sprite fallenLantern;
        [SerializeField] private Sprite treasure;

        private SpritePool _rings, _ledges, _braziers, _enemies, _shields, _warnings, _sparks, _coins, _prizes;
        private SpritePool[] _pools;
        private Vector2 _heroBefore;
        private HookTarget _framed;
        private Vector2 _frameFrom;
        private float _frameTime;
        private float _cameraY;

        public Vector3 FramePosition => frame.transform.position;
        public bool FrameVisible => frame.enabled;

        private void Awake()
        {
            _pools = new[]
            {
                _rings = new SpritePool(ringPrefab), _ledges = new SpritePool(ledgePrefab), _braziers = new SpritePool(brazierPrefab),
                _enemies = new SpritePool(enemyPrefab), _shields = new SpritePool(shieldPrefab), _warnings = new SpritePool(warningPrefab),
                _sparks = new SpritePool(sparkPrefab), _coins = new SpritePool(coinPrefab), _prizes = new SpritePool(prizePrefab)
            };
        }

        public void Begin(ClimbRun run)
        {
            _heroBefore = run.Hero.Position;
            _framed = null;
            _cameraY = CameraGoal(run, run.Hero.Position.y);
        }

        public void BeforeStep(ClimbRun run) => _heroBefore = run.Hero.Position;

        /// <param name="blend">How far between the last two steps this frame falls, from 0 to 1.</param>
        public void Draw(ClimbRun run, float blend)
        {
            Vector2 heroAt = Vector2.Lerp(_heroBefore, run.Hero.Position, blend);
            hero.position = heroAt;
            heroBody.SetActive(!run.Safe || run.Ended || Mathf.Repeat(run.Seconds * BlinkRate, 2f) < 1f);
            lantern.color = FlameColors[(int)run.Heat];

            _cameraY = Mathf.Lerp(_cameraY, CameraGoal(run, heroAt.y), 1f - Mathf.Exp(-CameraSpeed * Time.deltaTime));
            viewCamera.transform.position = new Vector3(0f, _cameraY, -10f);
            walls.position = new Vector3(0f, Mathf.Floor(_cameraY / 1.25f) * 1.25f, 0f); // the brick pattern repeats every 20 px
            blaze.position = new Vector3(0f, run.Blaze.Y, 0f);

            foreach (SpritePool pool in _pools) pool.Begin();
            Vector2 lanternAt = heroAt + LanternHand;
            DrawTower(run, lanternAt);
            DrawEnemies(run);
            for (int i = 0; i < run.Lantern.Sparks.Count; i++) _sparks.Place(run.Lantern.Sparks[i].Position);
            for (int i = 0; i < run.Coins.Count; i++) _coins.Place(run.Coins[i].Position);
            foreach (SpritePool pool in _pools) pool.End();

            wallLight.Draw(lanternAt, run.Heat, run.Tower.Ledges, _cameraY - viewCamera.orthographicSize);
            DrawFrame(run.Hero);
            DrawRope(run.Hero, heroAt);
        }

        private void DrawTower(ClimbRun run, Vector2 lanternAt)
        {
            for (int i = 0; i < run.Tower.Targets.Count; i++)
            {
                HookTarget target = run.Tower.Targets[i];
                if (target.Gone) continue;
                if (target.Kind == TargetKind.Ring) _rings.Place(target.Position);
                else if (target.Kind == TargetKind.Treasure) _prizes.Place(target.Position).sprite = treasure;
                else if (target.Kind == TargetKind.FallenLantern) _prizes.Place(target.Position).sprite = fallenLantern;
            }
            for (int i = 0; i < run.Tower.Ledges.Count; i++)
            {
                Ledge ledge = run.Tower.Ledges[i];
                SpriteRenderer drawn = _ledges.Place(ledge.Top);
                drawn.size = new Vector2(ledge.HalfWidth * 2f, drawn.size.y);
                if (ledge.Brazier) _braziers.Place(ledge.Top).sprite = ledge.Lit ? brazierLit : brazierDark;
            }
            if (run.Heat < Heat.Bright) return;
            float inner = wallLight.Radii.y / PixelScreen.PixelsPerUnit;
            for (int i = 0; i < run.Tower.HiddenCoins.Count; i++)
                if (Vector2.Distance(run.Tower.HiddenCoins[i], lanternAt) <= inner) _coins.Place(run.Tower.HiddenCoins[i]);
        }

        private void DrawEnemies(ClimbRun run)
        {
            for (int i = 0; i < run.Tower.Enemies.Count; i++)
            {
                Enemy enemy = run.Tower.Enemies[i];
                if (enemy.Gone) continue;
                DrawEnemy(enemy.Type, enemy.Position, 0f);
                if (enemy.Shielded) _shields.Place(enemy.Position);
                if (enemy.Warning) _warnings.Place(enemy.Position + Vector2.up * 1.2f);
            }
            float quarterTurn = 90f * Mathf.Floor(run.Seconds * TurnRate);
            for (int i = 0; i < run.Bodies.Count; i++) DrawEnemy(run.Bodies[i].Type, run.Bodies[i].Position, quarterTurn);
        }

        private void DrawEnemy(EnemyKind type, Vector2 at, float turn)
        {
            SpriteRenderer drawn = _enemies.Place(at);
            drawn.transform.rotation = Quaternion.Euler(0f, 0f, turn);
            foreach (EnemyLook look in enemyLooks)
                if (look.type == type) drawn.sprite = look.sprite;
        }

        private void DrawFrame(Climber climber)
        {
            HookTarget target = climber.Recharging ? null : climber.Framed; // no frame while a tap does nothing
            if (target != _framed)
            {
                bool wasShown = _framed != null;
                _framed = target;
                _frameFrom = wasShown || _framed == null ? (Vector2)frame.transform.position : _framed.Position;
                _frameTime = 0f;
            }
            _frameTime += Time.deltaTime;
            frame.enabled = _framed != null;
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
