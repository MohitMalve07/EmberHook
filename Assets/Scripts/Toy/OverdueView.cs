using UnityEngine;

namespace EmberHook
{
    /// <summary>The Overdue: a moth of library books, its bookcases, pages, dive and page storm. Reads the run and never changes it.</summary>
    public sealed class OverdueView : MonoBehaviour
    {
        private const float FlashRate = 10f;
        private const float HurtTime = 0.1f;
        private const float WingX = 0.6f; // the shoulder
        private const float WingFlap = 14f;
        private const float WingDroop = 35f;
        private const float CaseRise = 1.9f; // a waiting bookcase hangs this far above its bolt
        private const float CaseSpeed = 22f;
        private const float StormWarningHeight = 2f;

        [SerializeField] private ClimbTuning tuning;

        [Header("Parts")]
        [SerializeField] private SpriteRenderer body;
        [Tooltip("Left, right.")]
        [SerializeField] private SpriteRenderer[] wings;
        [SerializeField] private SpriteRenderer[] bookcases;
        [SerializeField] private SpriteRenderer[] bolts;
        [SerializeField] private SpriteRenderer ring;
        [Tooltip("Where the dive will pass.")]
        [SerializeField] private SpriteRenderer diveLine;

        [Header("Copied as needed")]
        [SerializeField] private SpriteRenderer pagePrefab;
        [SerializeField] private SpriteRenderer stormPrefab;
        [SerializeField] private SpriteRenderer warningPrefab;

        [Header("Looks")]
        [SerializeField] private SpriteClip idle;
        [SerializeField] private SpriteClip warn;
        [SerializeField] private SpriteClip angry;
        [SerializeField] private Sprite hurt;
        [Tooltip("To the right.")]
        [SerializeField] private SpriteClip dive;
        [SerializeField] private SpriteClip page;
        [SerializeField] private SpriteClip storm;
        [SerializeField] private Sprite ringReady;
        [SerializeField] private Sprite ringNotNow;

        private SpritePool _pages, _storms, _warnings;
        private Boss _drawn;
        private float _health;
        private float _hurt;

        private void Awake()
        {
            _pages = new SpritePool(pagePrefab);
            _storms = new SpritePool(stormPrefab);
            _warnings = new SpritePool(warningPrefab);
        }

        public void Draw(ClimbRun run)
        {
            var boss = run.Tower.Boss as Overdue;
            bool here = boss != null && !boss.Beaten;
            body.enabled = ring.enabled = here;
            for (int side = 0; side < 2; side++) wings[side].enabled = bookcases[side].enabled = bolts[side].enabled = here;
            diveLine.enabled = false;

            _pages.Begin();
            _storms.Begin();
            _warnings.Begin();
            if (here)
            {
                DrawMoth(boss, run.Seconds);
                DrawBookcases(boss);
                DrawAttack(boss, run.Seconds);
            }
            _pages.End();
            _storms.End();
            _warnings.End();
            _drawn = boss;
        }

        private void DrawMoth(Overdue boss, float seconds)
        {
            Vector2 at = PixelScreen.Snap(boss.Diving ? boss.Diver : boss.Center); // one snap for all parts, or they shake against each other
            if (boss != _drawn) _health = boss.Health;
            _hurt = boss.Health < _health ? HurtTime : _hurt - Time.deltaTime;
            _health = boss.Health;
            body.transform.position = at;
            body.sprite = _hurt > 0f ? hurt : (boss.Diving ? dive : boss.Warning ? warn : boss.Angry ? angry : idle).Loop(seconds);
            body.flipX = boss.Diving && boss.DiveWay < 0;
            for (int side = 0; side < 2; side++)
            {
                wings[side].enabled = !boss.Diving; // folded, so nothing is drawn that does not hurt
                float outward = side == 0 ? -1f : 1f;
                float turn = boss.Pinned(side) ? -WingDroop : WingFlap * Mathf.Sin(seconds * (boss.Angry ? 14f : 8f));
                wings[side].transform.SetPositionAndRotation(at + new Vector2(outward * WingX, 0f), Quaternion.Euler(0f, 0f, outward * turn));
            }
            ring.enabled = !boss.Diving;
            ring.transform.position = at;
            ring.sprite = boss.Body.Available ? ringReady : ringNotNow;
        }

        private void DrawBookcases(Overdue boss)
        {
            for (int side = 0; side < 2; side++)
            {
                HookTarget bolt = boss.Bolts[side];
                bolts[side].enabled = bolt.Available;
                bolts[side].transform.position = bolt.Position;
                Vector2 goal = bolt.Position + Vector2.up * (boss.Pinned(side) ? 0f : CaseRise);
                Transform bookcase = bookcases[side].transform;
                bookcase.position = boss == _drawn ? Vector2.MoveTowards(bookcase.position, goal, CaseSpeed * Time.deltaTime) : goal;
            }
        }

        private void DrawAttack(Overdue boss, float seconds)
        {
            for (int i = 0; i < boss.Pages.Count; i++) _pages.Place(boss.Pages[i].Position).sprite = page.Loop(seconds + i * 0.2f);

            bool flash = boss.Warning && Mathf.Repeat(Time.time * FlashRate, 2f) < 1f;
            if (boss.Attack == MothAttack.PageFall && boss.Warning) _warnings.Place(boss.Center + Vector2.down * 2.2f);
            else if (boss.Attack == MothAttack.Dive && boss.Warning)
            {
                diveLine.enabled = !flash;
                diveLine.transform.position = new Vector2(0f, boss.Diver.y);
                diveLine.size = new Vector2(tuning.shaftHalfWidth * 2f, 2f * Overdue.DiveHalfSize.y);
                for (int i = 0; i < 3; i++) _warnings.Place(new Vector2(-boss.DiveWay * (tuning.shaftHalfWidth - 0.6f - i * 0.8f), boss.Diver.y));
            }
            else if (boss.Attack == MothAttack.PageStorm) DrawStorm(boss, flash, seconds);
        }

        private void DrawStorm(Overdue boss, bool flash, float seconds)
        {
            // It comes from above, so the warning shows at the top. The marks stand at the bottom too, where he looks.
            float height = boss.Warning ? StormWarningHeight : boss.ColumnHeight;
            for (int lane = 0; lane < WickRow.Lanes; lane++)
            {
                if (lane == boss.SafeLane) continue;
                float x = WickRow.LaneX(lane, tuning.shaftHalfWidth), top = boss.Bottom + boss.ColumnHeight;
                if (boss.Warning)
                    for (float y = 3f; y < boss.ColumnHeight; y += 4f) _warnings.Place(new Vector2(x, boss.Bottom + y));
                if (flash) continue;
                SpriteRenderer column = _storms.Place(PixelScreen.Snap(new Vector2(x, top - height / 2f)));
                column.sprite = storm.Loop(seconds);
                column.size = new Vector2(column.sprite.bounds.size.x, height);
            }
        }
    }
}
