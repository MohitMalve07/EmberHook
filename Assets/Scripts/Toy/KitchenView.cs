using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>Gray boxes for what the Kitchens add: topples, secret doors, wicks and the Stockpot. Reads the run and never changes it.</summary>
    public sealed class KitchenView : MonoBehaviour
    {
        private const float Pixel = 1f / PixelScreen.PixelsPerUnit;
        private const float FlashRate = 10f;
        private const float SquashTime = 0.1f;
        private const float TheftTime = 1.6f;
        private const float LeverCableHeight = 1.5f;
        private const float BoilWarningHeight = 2f;
        private static readonly Color32 Cable = new(0x1E, 0x9B, 0xB2, 255);     // H2
        private static readonly Color32 Hookable = new(0x4F, 0xE9, 0xE2, 255);  // H3
        private static readonly Color32 NotNow = new(0x5C, 0x75, 0x96, 255);    // T4
        private static readonly Color32 Danger = new(0xFF, 0x3D, 0x66, 255);    // F3
        private static readonly Color32 DangerEdge = new(0xFF, 0xB0, 0xBC, 255); // F4
        private static readonly Color32 HealthEmpty = new(0x4C, 0x0E, 0x35, 255); // F1
        private static readonly Color32 WickLine = new(0x7A, 0x3D, 0x14, 255);  // E1

        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private RectTransform uiFrame;
        [SerializeField] private Text[] wickNames;

        [Header("Copied as needed")]
        [SerializeField] private SpriteRenderer boltPrefab;
        [SerializeField] private SpriteRenderer doorPrefab;
        [SerializeField] private SpriteRenderer bodyPrefab;
        [SerializeField] private SpriteRenderer crackPrefab;
        [SerializeField] private SpriteRenderer wickPrefab;
        [SerializeField] private SpriteRenderer blobPrefab;
        [SerializeField] private SpriteRenderer boxPrefab;
        [SerializeField] private SpriteRenderer warningPrefab;

        [Header("Looks")]
        [SerializeField] private Sprite chandelier;
        [SerializeField] private Sprite panRack;
        [SerializeField] private Sprite crackedLedge;

        [Header("Stockpot")]
        [SerializeField] private SpriteRenderer pot;
        [SerializeField] private SpriteRenderer lid;
        [SerializeField] private SpriteRenderer potRing;

        private SpritePool _bolts, _doors, _bodies, _cracks, _wicks, _blobs, _boxes, _warnings;
        private SpritePool[] _pools;
        private int _notes;
        private float _theft;
        private float _health;
        private float _squash;

        private float ShaftHalfWidth => tuning.shaftHalfWidth;

        private void Awake()
        {
            _pools = new[]
            {
                _bolts = new SpritePool(boltPrefab), _doors = new SpritePool(doorPrefab), _bodies = new SpritePool(bodyPrefab),
                _cracks = new SpritePool(crackPrefab), _wicks = new SpritePool(wickPrefab), _blobs = new SpritePool(blobPrefab),
                _boxes = new SpritePool(boxPrefab), _warnings = new SpritePool(warningPrefab)
            };
        }

        public void Begin(ClimbRun run)
        {
            _notes = run.NoteCount;
            _theft = 0f;
            _squash = 0f;
        }

        public void Draw(ClimbRun run)
        {
            foreach (SpritePool pool in _pools) pool.Begin();
            foreach (Topple topple in run.Tower.Topples) DrawTopple(topple);
            foreach (HookTarget door in run.Tower.SecretDoors)
                if (door.Available) _doors.Place(door.Position);
            DrawWicks(run.Row);
            DrawStockpot(run);
            foreach (SpritePool pool in _pools) pool.End();
        }

        private void DrawTopple(Topple topple)
        {
            if (topple.Type == ToppleKind.CrackedLedge && !topple.Falling) _cracks.Place(topple.Body);
            else
            {
                SpriteRenderer body = _bodies.Place(topple.Body);
                body.sprite = topple.Type == ToppleKind.Chandelier ? chandelier : topple.Type == ToppleKind.PanRack ? panRack : crackedLedge;
                body.size = new Vector2(topple.HalfWidth * 2f, body.sprite.bounds.size.y);
            }
            if (topple.Falling) return;
            _bolts.Place(topple.Position);
            if (!topple.Lever) return;
            // The cable shows which bolt holds which body: up from the bolt, across, and down.
            float top = topple.Body.y + LeverCableHeight;
            Box(new Vector2(topple.Position.x, (topple.Position.y + top) / 2f), new Vector2(Pixel, top - topple.Position.y), Cable);
            Box(new Vector2((topple.Position.x + topple.Body.x) / 2f, top), new Vector2(Mathf.Abs(topple.Position.x - topple.Body.x), Pixel), Cable);
            Box(new Vector2(topple.Body.x, topple.Body.y + LeverCableHeight / 2f), new Vector2(Pixel, LeverCableHeight), Cable);
        }

        private void DrawWicks(WickRow row)
        {
            for (int lane = 0; lane < WickRow.Lanes; lane++)
            {
                wickNames[lane].enabled = row != null;
                if (row == null) continue;
                var at = new Vector2(WickRow.LaneX(lane, ShaftHalfWidth), row.Y);
                _wicks.Place(at);
                if (lane > 0) Box(new Vector2((WickRow.LaneX(lane - 1, ShaftHalfWidth) + at.x) / 2f, row.Y), new Vector2(Pixel, 2f), WickLine);
                wickNames[lane].text = WickWords.Name(row.Wicks[lane]).Replace(' ', '\n');
                Vector2 screen = viewCamera.WorldToScreenPoint(at + Vector2.down * 0.8f);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(uiFrame, screen, null, out Vector2 local);
                wickNames[lane].rectTransform.localPosition = new Vector2(Mathf.Round(local.x), Mathf.Round(local.y));
            }
        }

        private void DrawStockpot(ClimbRun run)
        {
            if (run.NoteCount != _notes && run.Note == NoteKind.Stolen) _theft = TheftTime;
            _notes = run.NoteCount;
            _theft -= Time.deltaTime;

            Stockpot boss = run.Tower.Boss;
            bool here = boss != null && !boss.Beaten;
            pot.enabled = lid.enabled = here || _theft > 0f;
            potRing.enabled = here;
            if (here) DrawFight(boss, run.Fight != null);
            else if (_theft > 0f) DrawThief();
        }

        /// <summary>It leans in from the right, far enough to show its face, and out again.</summary>
        private void DrawThief()
        {
            float half = pot.sprite.bounds.extents.x;
            float lean = Mathf.Sin(Mathf.Clamp01(_theft / TheftTime) * Mathf.PI);
            var at = new Vector2(ShaftHalfWidth + half - lean * half, viewCamera.transform.position.y + 3f);
            pot.transform.position = at;
            pot.transform.localScale = Vector3.one;
            lid.transform.SetPositionAndRotation(at + Vector2.up * pot.sprite.bounds.extents.y, Quaternion.identity);
        }

        private void DrawFight(Stockpot boss, bool fighting)
        {
            if (boss.Health < _health) _squash = SquashTime;
            _health = boss.Health;
            _squash -= Time.deltaTime;
            pot.transform.position = boss.Center;
            pot.transform.localScale = _squash > 0f ? new Vector3(1.05f, 0.95f, 1f) : Vector3.one;

            // Open, the lid hangs off to the side. The ring always sits on the part to hook.
            Vector2 lidAt = boss.Open ? boss.Center + new Vector2(2.6f, 4f) : boss.Center + Vector2.up * pot.sprite.bounds.extents.y;
            lid.transform.SetPositionAndRotation(lidAt, Quaternion.Euler(0f, 0f, boss.Open ? -60f : 0f));
            HookTarget part = boss.Open ? boss.Soup : boss.Lid;
            potRing.transform.position = part.Position;
            potRing.color = part.Available ? Hookable : NotNow;
            if (!fighting) return;

            Vector2 bar = boss.Center + Vector2.down * 3.3f;
            const float barWidth = 5f;
            Box(bar, new Vector2(barWidth, 0.375f), HealthEmpty);
            Box(bar + Vector2.left * (barWidth * (1f - boss.HealthShare) / 2f), new Vector2(barWidth * boss.HealthShare, 0.25f), Danger, 1);

            foreach (Stockpot.Blob blob in boss.Blobs)
            {
                SpriteRenderer drawn = _blobs.Place(blob.Position);
                drawn.color = blob.Falling ? Color.white : (Color)NotNow; // it only hurts on the way down
            }
            DrawAttack(boss);
        }

        private void DrawAttack(Stockpot boss)
        {
            bool flash = boss.Warning && Mathf.Repeat(Time.time * FlashRate, 2f) < 1f;
            if (boss.Attack == PotAttack.SoupLob && boss.Warning) _warnings.Place(boss.Soup.Position + Vector2.up * 1.5f);
            else if (boss.Attack == PotAttack.ArmSlam)
            {
                if (!flash) Hurting(boss.Arm, Stockpot.ArmHalfSize * 2f);
                if (boss.Warning)
                    for (int i = 1; i <= 3; i++) _warnings.Place(boss.Arm + Vector2.down * (2.5f * i));
            }
            else if (boss.Attack == PotAttack.BoilOver)
            {
                float height = boss.Warning ? BoilWarningHeight : boss.ColumnHeight;
                for (int lane = 0; lane < WickRow.Lanes; lane++)
                {
                    if (lane == boss.SafeLane) continue;
                    var at = new Vector2(WickRow.LaneX(lane, ShaftHalfWidth), boss.Bottom + height / 2f);
                    if (!flash) Hurting(at, new Vector2(Stockpot.ColumnHalfWidth * 2f, height));
                    if (boss.Warning) _warnings.Place(at + Vector2.up * 2f);
                }
            }
        }

        /// <summary>Every danger has a bright edge.</summary>
        private void Hurting(Vector2 at, Vector2 size)
        {
            Box(at, size, DangerEdge);
            Box(at, size - Vector2.one * (4f * Pixel), Danger, 1);
        }

        /// <param name="layer">1 draws over boxes on 0. On one layer the order is not certain.</param>
        private void Box(Vector2 at, Vector2 size, Color32 color, int layer = 0)
        {
            SpriteRenderer box = _boxes.Place(at);
            box.transform.localScale = new Vector3(size.x, size.y, 1f);
            box.color = color;
            box.sortingOrder = boxPrefab.sortingOrder + layer;
        }
    }
}
