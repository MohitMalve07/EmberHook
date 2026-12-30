using UnityEngine;

namespace EmberHook
{
    /// <summary>The Regulator: a clockwork owl, its clock, weights, pendulum and feathers. Reads the run and never changes it.</summary>
    public sealed class RegulatorView : MonoBehaviour
    {
        private const float FlashRate = 10f;
        private const float HourTurn = 40f; // degrees the hour hand moves between two meetings
        private const float HurtTime = 0.1f;
        private const int PathDots = 9;

        [SerializeField] private ClimbTuning tuning;

        [Header("Parts")]
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer hourHand;
        [SerializeField] private SpriteRenderer minuteHand;
        [SerializeField] private SpriteRenderer ring;
        [SerializeField] private SpriteRenderer bob;
        [SerializeField] private SpriteRenderer rod;

        [Header("Copied as needed")]
        [SerializeField] private SpriteRenderer weightPrefab;
        [SerializeField] private SpriteRenderer featherPrefab;
        [SerializeField] private SpriteRenderer warningPrefab;

        [Header("Looks")]
        [SerializeField] private SpriteClip idle;
        [SerializeField] private SpriteClip warn;
        [SerializeField] private SpriteClip angry;
        [SerializeField] private Sprite hurt;
        [SerializeField] private Sprite ringReady;
        [SerializeField] private Sprite ringNotNow;

        private SpritePool _weights, _feathers, _warnings;
        private Boss _drawn;
        private float _health;
        private float _hurt;

        private void Awake()
        {
            _weights = new SpritePool(weightPrefab);
            _feathers = new SpritePool(featherPrefab);
            _warnings = new SpritePool(warningPrefab);
        }

        public void Draw(ClimbRun run)
        {
            var boss = run.Tower.Boss as Regulator;
            bool here = boss != null && !boss.Beaten;
            body.enabled = hourHand.enabled = minuteHand.enabled = ring.enabled = here;
            bob.enabled = rod.enabled = here && boss.Swinging;

            _weights.Begin();
            _feathers.Begin();
            _warnings.Begin();
            if (here)
            {
                DrawOwl(boss, run.Seconds);
                foreach (Regulator.Weight weight in boss.Weights) _weights.Place(weight.Position);
                foreach (Regulator.Feather feather in boss.Feathers)
                    _feathers.Place(feather.Position).transform.rotation = Quaternion.FromToRotation(Vector3.down, feather.Velocity);
                if (boss.Swinging) DrawPendulum(boss);
                if (boss.Warning) DrawWarning(boss);
            }
            _weights.End();
            _feathers.End();
            _warnings.End();
            _drawn = boss;
        }

        private void DrawOwl(Regulator boss, float seconds)
        {
            if (boss != _drawn) _health = boss.Health;
            _hurt = boss.Health < _health ? HurtTime : _hurt - Time.deltaTime;
            _health = boss.Health;
            body.sprite = _hurt > 0f ? hurt : (boss.Warning ? warn : boss.Angry ? angry : idle).Loop(seconds);
            Vector2 at = PixelScreen.Snap(boss.Center); // one snap for all parts, or they shake against each other
            body.transform.position = at;
            float hour = -HourTurn * boss.Meetings;
            hourHand.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, hour));
            minuteHand.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, hour - 360f * boss.HandGap));
            ring.transform.position = at;
            ring.sprite = boss.Chest.Available ? ringReady : ringNotNow;
        }

        private void DrawPendulum(Regulator boss)
        {
            Vector2 along = boss.Bob - boss.Pivot;
            bob.transform.position = boss.Bob;
            rod.transform.SetPositionAndRotation(boss.Pivot + along / 2f, Quaternion.FromToRotation(Vector3.down, along));
            rod.size = new Vector2(rod.size.x, along.magnitude);
        }

        private void DrawWarning(Regulator boss)
        {
            if (boss.Attack == OwlAttack.Weights)
            {
                // One, two or three marks: the order in which the lanes are hit.
                for (int turn = 0; turn < WickRow.Lanes; turn++)
                    for (int mark = 0; mark <= turn; mark++)
                        for (float y = 3f; y < 12f; y += 4f)
                            _warnings.Place(new Vector2(WickRow.LaneX(boss.WeightLane(turn), tuning.shaftHalfWidth) + (mark - turn / 2f) * 0.6f, boss.Bottom + y));
            }
            else if (boss.Attack == OwlAttack.Feathers) _warnings.Place(boss.Center + Vector2.down * 2.8f);
            else if (Mathf.Repeat(Time.time * FlashRate, 2f) >= 1f)
                for (int i = 0; i < PathDots; i++) _warnings.Place(boss.BobAt((i + 1f) / (PathDots + 1f)));
        }
    }
}
