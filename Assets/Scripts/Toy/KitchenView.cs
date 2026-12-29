using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>Topples, secret doors and wicks. Reads the run and never changes it.</summary>
    public sealed class KitchenView : MonoBehaviour
    {
        private const float Pixel = 1f / PixelScreen.PixelsPerUnit;
        private const float LeverCableHeight = 1.5f;
        private const float WickIconHeight = 1.3125f;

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
        [SerializeField] private SpriteRenderer iconPrefab;
        [SerializeField] private SpriteRenderer linePrefab;

        [Header("Looks")]
        [SerializeField] private Sprite chandelier;
        [SerializeField] private Sprite panRack;
        [SerializeField] private Sprite crackedLedge;
        [SerializeField] private Sprite bookcase;
        [SerializeField] private Sprite clockWeight;
        [SerializeField] private Sprite cable;
        [SerializeField] private Sprite lanePost;
        [SerializeField] private SpriteClip wickFlame;
        [Tooltip("In the order of the Wick enum.")]
        [SerializeField] private Sprite[] wickIcons;

        private SpritePool _bolts, _doors, _bodies, _cracks, _wicks, _icons, _lines;
        private SpritePool[] _pools;

        private float ShaftHalfWidth => tuning.shaftHalfWidth;

        private void Awake()
        {
            _pools = new[]
            {
                _bolts = new SpritePool(boltPrefab), _doors = new SpritePool(doorPrefab), _bodies = new SpritePool(bodyPrefab),
                _cracks = new SpritePool(crackPrefab), _wicks = new SpritePool(wickPrefab), _icons = new SpritePool(iconPrefab),
                _lines = new SpritePool(linePrefab)
            };
        }

        public void Draw(ClimbRun run)
        {
            foreach (SpritePool pool in _pools) pool.Begin();
            foreach (Topple topple in run.Tower.Topples) DrawTopple(topple);
            foreach (HookTarget door in run.Tower.SecretDoors)
                if (door.Available) _doors.Place(door.Position);
            DrawWicks(run.Row, run.Seconds);
            foreach (SpritePool pool in _pools) pool.End();
        }

        private void DrawTopple(Topple topple)
        {
            if (topple.Type == ToppleKind.CrackedLedge && !topple.Falling) _cracks.Place(topple.Body);
            else
            {
                SpriteRenderer body = _bodies.Place(topple.Body);
                body.sprite = topple.Type switch
                {
                    ToppleKind.Chandelier => chandelier,
                    ToppleKind.PanRack => panRack,
                    ToppleKind.Bookcase => bookcase,
                    ToppleKind.ClockWeight => clockWeight,
                    _ => crackedLedge
                };
            }
            if (topple.Falling) return;
            _bolts.Place(topple.Position);
            if (!topple.Lever) return;
            // The cable shows which bolt holds which body: up from the bolt and across. The body hangs from its own chains.
            float top = topple.Body.y + LeverCableHeight;
            Line(cable, topple.Position, new Vector2(topple.Position.x, top));
            Line(cable, new Vector2(topple.Position.x, top), new Vector2(topple.Body.x, top));
        }

        private void DrawWicks(WickRow row, float seconds)
        {
            for (int lane = 0; lane < WickRow.Lanes; lane++)
            {
                wickNames[lane].enabled = row != null;
                if (row == null) continue;
                var at = new Vector2(WickRow.LaneX(lane, ShaftHalfWidth), row.Y);
                _wicks.Place(at).sprite = wickFlame.Loop(seconds + lane * 0.1f);
                _icons.Place(at + Vector2.up * WickIconHeight).sprite = wickIcons[(int)row.Wicks[lane]];
                if (lane > 0) Post((WickRow.LaneX(lane - 1, ShaftHalfWidth) + at.x) / 2f, row.Y);
                wickNames[lane].text = WickWords.Name(row.Wicks[lane]).Replace(' ', '\n');
                Vector2 screen = viewCamera.WorldToScreenPoint(at + Vector2.down * 0.8f);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(uiFrame, screen, null, out Vector2 local);
                wickNames[lane].rectTransform.localPosition = new Vector2(Mathf.Round(local.x), Mathf.Round(local.y));
            }
        }

        private void Post(float x, float y) => Line(lanePost, new Vector2(x, y - 1f), new Vector2(x, y + 1f));

        /// <summary>A thin line of whole pixels, straight up or straight across.</summary>
        private void Line(Sprite color, Vector2 from, Vector2 to)
        {
            SpriteRenderer line = _lines.Place(PixelScreen.Snap((from + to) / 2f));
            line.sprite = color;
            line.size = new Vector2(Mathf.Max(Pixel, Mathf.Abs(from.x - to.x)), Mathf.Max(Pixel, Mathf.Abs(from.y - to.y)));
        }
    }
}
