using UnityEngine;

namespace EmberHook
{
    /// <summary>The Stockpot: the fight, and the moment it leans in to steal. Reads the run and never changes it.</summary>
    public sealed class StockpotView : MonoBehaviour
    {
        private const float Pixel = 1f / PixelScreen.PixelsPerUnit;
        private const float FlashRate = 10f;
        private const float HurtTime = 0.1f;
        private const float TheftTime = 1.6f;
        private const float ThiefHeight = 3f;
        private const float BoilWarningHeight = 2f;
        private const float BoilWidth = 36f * Pixel;
        private const float BarWidth = 80f * Pixel;
        private const float BarHeight = 6f * Pixel;

        // From the pot's center.
        private static readonly Vector2 LidShut = new(0f, 21f * Pixel);
        private static readonly Vector2 LidOff = new(38f * Pixel, 34f * Pixel);
        private static readonly Vector2 SoupAt = new(0f, 20f * Pixel);
        private static readonly Vector2 ShoulderAt = new(38f * Pixel, 4f * Pixel);
        private static readonly Vector2 BarAt = new(0f, -53f * Pixel);

        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private Camera viewCamera;

        [Header("Parts")]
        [SerializeField] private SpriteRenderer pot;
        [SerializeField] private SpriteRenderer lid;
        [SerializeField] private SpriteRenderer ring;
        [SerializeField] private SpriteRenderer soup;
        [Tooltip("Left ladle, right cleaver.")]
        [SerializeField] private SpriteRenderer[] arms;
        [SerializeField] private SpriteRenderer slam;
        [SerializeField] private SpriteRenderer barBack;
        [SerializeField] private SpriteRenderer barFill;

        [Header("Copied as needed")]
        [SerializeField] private SpriteRenderer blobPrefab;
        [SerializeField] private SpriteRenderer boilPrefab;
        [SerializeField] private SpriteRenderer warningPrefab;

        [Header("Looks")]
        [SerializeField] private SpriteClip idle;
        [SerializeField] private SpriteClip warn;
        [SerializeField] private SpriteClip angry;
        [SerializeField] private Sprite hurt;
        [SerializeField] private SpriteClip soupBoil;
        [SerializeField] private SpriteClip[] armIdle;
        [SerializeField] private Sprite[] slams;
        [SerializeField] private Sprite ringReady;
        [SerializeField] private Sprite ringNotNow;
        [SerializeField] private SpriteClip blobFalling;
        [SerializeField] private Sprite blobRising;
        [SerializeField] private SpriteClip boilOver;

        private SpritePool _blobs, _boils, _warnings;
        private int _notes;
        private float _theft;
        private float _health;
        private float _hurt;

        private void Awake()
        {
            _blobs = new SpritePool(blobPrefab);
            _boils = new SpritePool(boilPrefab);
            _warnings = new SpritePool(warningPrefab);
        }

        public void Begin(ClimbRun run)
        {
            _notes = run.NoteCount;
            _theft = _hurt = _health = 0f;
        }

        public void Draw(ClimbRun run)
        {
            if (run.NoteCount != _notes && run.Note == NoteKind.Stolen) _theft = TheftTime;
            _notes = run.NoteCount;
            _theft -= Time.deltaTime;

            Stockpot boss = run.Tower.Boss;
            bool here = boss != null && !boss.Beaten, fighting = here && run.Fight != null;
            pot.enabled = lid.enabled = arms[0].enabled = here || _theft > 0f;
            arms[1].enabled = ring.enabled = here;
            soup.enabled = here && boss.Open;
            slam.enabled = false;
            barBack.enabled = barFill.enabled = fighting;

            _blobs.Begin();
            _boils.Begin();
            _warnings.Begin();
            if (here) DrawPot(boss, run.Seconds);
            else if (_theft > 0f) DrawThief(run.Seconds);
            if (fighting) DrawFight(boss, run.Seconds);
            _blobs.End();
            _boils.End();
            _warnings.End();
        }

        /// <summary>It leans in from the right, far enough to show its face, and out again.</summary>
        private void DrawThief(float seconds)
        {
            float half = pot.sprite.bounds.extents.x;
            float lean = Mathf.Sin(Mathf.Clamp01(_theft / TheftTime) * Mathf.PI);
            pot.sprite = idle.Loop(seconds);
            PlaceBody(PixelScreen.Snap(new Vector2(tuning.shaftHalfWidth + half - lean * half, viewCamera.transform.position.y + ThiefHeight)), seconds, false);
        }

        private void DrawPot(Stockpot boss, float seconds)
        {
            _hurt = boss.Health < _health ? HurtTime : _hurt - Time.deltaTime;
            _health = boss.Health;
            pot.sprite = _hurt > 0f ? hurt : (boss.Warning ? warn : boss.Angry ? angry : idle).Loop(seconds);
            PlaceBody(boss.Center, seconds, boss.Open);

            // The ring always sits on the part to hook.
            HookTarget part = boss.Open ? boss.Soup : boss.Lid;
            ring.transform.position = part.Position;
            ring.sprite = part.Available ? ringReady : ringNotNow;
            soup.sprite = soupBoil.Loop(seconds);
        }

        private void PlaceBody(Vector2 at, float seconds, bool open)
        {
            pot.transform.position = at;
            soup.transform.position = at + SoupAt;
            lid.transform.SetPositionAndRotation(at + (open ? LidOff : LidShut), Quaternion.Euler(0f, 0f, open ? -60f : 0f));
            lid.sortingOrder = open ? arms[0].sortingOrder - 1 : ring.sortingOrder - 2; // an open lid must not hide the cleaver
            for (int i = 0; i < arms.Length; i++)
            {
                arms[i].sprite = armIdle[i].Loop(seconds);
                arms[i].transform.position = at + new Vector2(i == 0 ? -ShoulderAt.x : ShoulderAt.x, ShoulderAt.y);
            }
        }

        private void DrawFight(Stockpot boss, float seconds)
        {
            Vector2 bar = boss.Center + BarAt;
            barBack.transform.position = bar;
            float filled = Mathf.Max(Pixel, Mathf.Round(BarWidth * boss.HealthShare / Pixel) * Pixel);
            barFill.size = new Vector2(filled, BarHeight);
            barFill.transform.position = bar + Vector2.left * ((BarWidth - filled) / 2f);

            foreach (Stockpot.Blob blob in boss.Blobs)
                _blobs.Place(blob.Position).sprite = blob.Falling ? blobFalling.Loop(seconds) : blobRising; // it only hurts on the way down

            bool flash = boss.Warning && Mathf.Repeat(Time.time * FlashRate, 2f) < 1f;
            if (boss.Attack == PotAttack.SoupLob && boss.Warning) _warnings.Place(boss.Soup.Position + Vector2.up * 1.5f);
            else if (boss.Attack == PotAttack.ArmSlam) DrawSlam(boss, flash);
            else if (boss.Attack == PotAttack.BoilOver) DrawBoilOver(boss, flash, seconds);
        }

        private void DrawSlam(Stockpot boss, bool flash)
        {
            int side = boss.ArmSide < 0 ? 0 : 1;
            arms[side].enabled = false; // this arm is up there, swinging
            slam.enabled = !flash;
            slam.sprite = slams[side];
            slam.transform.position = boss.Arm;
            if (!boss.Warning) return;
            for (int i = 1; i <= 3; i++) _warnings.Place(boss.Arm + Vector2.down * (2.5f * i));
        }

        private void DrawBoilOver(Stockpot boss, bool flash, float seconds)
        {
            float height = boss.Warning ? BoilWarningHeight : boss.ColumnHeight;
            for (int lane = 0; lane < WickRow.Lanes; lane++)
            {
                if (lane == boss.SafeLane) continue;
                var at = new Vector2(WickRow.LaneX(lane, tuning.shaftHalfWidth), boss.Bottom + height / 2f);
                if (boss.Warning) _warnings.Place(at + Vector2.up * 2f);
                if (flash) continue;
                SpriteRenderer column = _boils.Place(PixelScreen.Snap(at));
                column.sprite = boilOver.Loop(seconds);
                column.size = new Vector2(BoilWidth, height);
            }
        }
    }
}
