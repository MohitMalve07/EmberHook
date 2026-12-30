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
        private const float ArcTime = 0.18f;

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
        [SerializeField] private SpriteRenderer glowPrefab;
        [SerializeField] private SpriteRenderer oilPrefab;
        [SerializeField] private SpriteRenderer arcPrefab;
        [SerializeField] private SpriteRenderer beamPrefab;
        [Tooltip("Behind the rings, because it always points at what he wants to hook next.")]
        [SerializeField] private SpriteRenderer steadyBeamPrefab;

        [Header("Looks")]
        [SerializeField] private Sprite chandelier;
        [SerializeField] private Sprite panRack;
        [SerializeField] private Sprite crackedLedge;
        [SerializeField] private Sprite bookcase;
        [SerializeField] private Sprite clockWeight;
        [SerializeField] private Sprite cable;
        [SerializeField] private Sprite lanePost;
        [SerializeField] private SpriteClip wickFlame;
        [SerializeField] private SpriteClip wickGlow;
        [SerializeField] private SpriteClip oil;
        [SerializeField] private SpriteClip arc;
        [SerializeField] private SpriteClip beam;
        [Tooltip("The Bullseye lantern.")]
        [SerializeField] private SpriteClip steadyBeam;
        [Tooltip("In the order of the Wick enum.")]
        [SerializeField] private Sprite[] wickIcons;
        [SerializeField] private Color plainName;
        [SerializeField] private Color glowingName;
        [SerializeField] private Color effectWords;

        private WickRow _written;
        private SpritePool _bolts, _doors, _bodies, _cracks, _wicks, _icons, _lines, _glows, _oil, _arcs, _beams, _steadyBeams;
        private SpritePool[] _pools;

        private float ShaftHalfWidth => tuning.shaftHalfWidth;

        private void Awake()
        {
            _pools = new[]
            {
                _bolts = new SpritePool(boltPrefab), _doors = new SpritePool(doorPrefab), _bodies = new SpritePool(bodyPrefab),
                _cracks = new SpritePool(crackPrefab), _wicks = new SpritePool(wickPrefab), _icons = new SpritePool(iconPrefab),
                _lines = new SpritePool(linePrefab), _glows = new SpritePool(glowPrefab), _oil = new SpritePool(oilPrefab),
                _arcs = new SpritePool(arcPrefab), _beams = new SpritePool(beamPrefab), _steadyBeams = new SpritePool(steadyBeamPrefab)
            };
        }

        public void Draw(ClimbRun run)
        {
            foreach (SpritePool pool in _pools) pool.Begin();
            foreach (Topple topple in run.Tower.Topples) DrawTopple(topple);
            foreach (HookTarget door in run.Tower.SecretDoors)
                if (door.Available) _doors.Place(door.Position);
            DrawWicks(run.Row, run.Wicks, run.Seconds);
            foreach (OilDrop drop in run.Oil) _oil.Place(drop.Position).sprite = oil.Loop(run.Seconds);
            if (run.SinceArc < ArcTime)
                for (int i = 1; i < run.Arc.Count; i++) Ray(_arcs, arc.Loop(run.Seconds), run.Arc[0], run.Arc[i]);
            if (run.Lantern.Beaming) Ray(_beams, beam.Loop(run.Seconds), run.Lantern.BeamFrom, run.Lantern.BeamTo);
            if (run.Lantern.Shining && !run.Ended) Ray(_steadyBeams, steadyBeam.Loop(run.Seconds), run.Lantern.ShineFrom, run.Lantern.ShineTo);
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

        /// <summary>The name, and under it what the wick does: he chooses while he flies.</summary>
        private void WriteRow(WickRow row)
        {
            _written = row;
            if (row == null) return;
            for (int lane = 0; lane < WickRow.Lanes; lane++)
                wickNames[lane].text = $"{WickWords.Name(row.Wicks[lane]).Replace(' ', '\n')}\n<color=#{ColorUtility.ToHtmlStringRGB(effectWords)}>{WickWords.Effect(row.Wicks[lane], tuning)}</color>";
        }

        private void DrawWicks(WickRow row, WickSet burning, float seconds)
        {
            if (row != _written) WriteRow(row);
            for (int lane = 0; lane < WickRow.Lanes; lane++)
            {
                wickNames[lane].enabled = row != null;
                if (row == null) continue;
                var at = new Vector2(WickRow.LaneX(lane, ShaftHalfWidth), row.Y);
                bool fuses = burning.Completes(row.Wicks[lane]) != Fusion.None;
                if (fuses) _glows.Place(at + Vector2.up * WickIconHeight).sprite = wickGlow.Loop(seconds);
                wickNames[lane].color = fuses ? glowingName : plainName;
                _wicks.Place(at).sprite = wickFlame.Loop(seconds + lane * 0.1f);
                _icons.Place(at + Vector2.up * WickIconHeight).sprite = wickIcons[(int)row.Wicks[lane]];
                if (lane > 0) Post((WickRow.LaneX(lane - 1, ShaftHalfWidth) + at.x) / 2f, row.Y);
                Vector2 screen = viewCamera.WorldToScreenPoint(at + Vector2.down * 0.8f);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(uiFrame, screen, null, out Vector2 local);
                wickNames[lane].rectTransform.localPosition = new Vector2(Mathf.Round(local.x), Mathf.Round(local.y));
            }
        }

        private void Post(float x, float y) => Line(lanePost, new Vector2(x, y - 1f), new Vector2(x, y + 1f));

        /// <summary>At any angle. The picture is as wide as the line and is stretched along it.</summary>
        private static void Ray(SpritePool pool, Sprite sprite, Vector2 from, Vector2 to)
        {
            SpriteRenderer ray = pool.Place((from + to) / 2f);
            ray.sprite = sprite;
            ray.transform.rotation = Quaternion.FromToRotation(Vector3.up, to - from);
            ray.size = new Vector2(sprite.bounds.size.x, Vector2.Distance(from, to));
        }

        /// <summary>A thin line of whole pixels, straight up or straight across.</summary>
        private void Line(Sprite color, Vector2 from, Vector2 to)
        {
            SpriteRenderer line = _lines.Place(PixelScreen.Snap((from + to) / 2f));
            line.sprite = color;
            line.size = new Vector2(Mathf.Max(Pixel, Mathf.Abs(from.x - to.x)), Mathf.Max(Pixel, Mathf.Abs(from.y - to.y)));
        }
    }
}
