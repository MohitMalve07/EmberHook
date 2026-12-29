using UnityEngine;

namespace EmberHook
{
    /// <summary>The Blaze's moving fire and its face. Reads the run and never changes it.</summary>
    public sealed class BlazeView : MonoBehaviour
    {
        private const float Pixel = 1f / PixelScreen.PixelsPerUnit;
        private const float FlinchTime = 0.5f;
        private const float BurpTime = 0.7f;
        private const float FlinchDrop = 6f * Pixel;
        private const float FaceNear = 30f * Pixel;
        private const float FaceFar = 46f * Pixel;
        private const float FaceHighest = 8f * Pixel; // any higher and his eyes leave the flames
        private const float EyesTall = 15f * Pixel;
        private const float NearGap = 2f;
        private const float FarGap = 8f;
        private const float FaceFollow = 0.35f;
        private const int Sparks = 12;
        private const float SparkTime = 2f;
        private const float SparkRise = 4f;
        private static readonly Vector2 Eye = new(20f * Pixel, -10f * Pixel);
        private static readonly Vector2 PupilReach = new(3f * Pixel, 2f * Pixel);

        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private SpriteRenderer bands;
        [SerializeField] private SpriteRenderer face;
        [SerializeField] private SpriteRenderer leftPupil;
        [SerializeField] private SpriteRenderer rightPupil;
        [SerializeField] private SpriteClip burn;
        [SerializeField] private SpriteClip hungry;
        [SerializeField] private Sprite flinch;
        [SerializeField] private Sprite burp;
        [SerializeField] private SpriteRenderer sparkPrefab;
        [SerializeField] private Sprite[] sparks;

        private int _meals;
        private float _sinceMeal;
        private SpritePool _sparks;

        private void Awake() => _sparks = new SpritePool(sparkPrefab);

        public void Begin(ClimbRun run)
        {
            _meals = run.Blaze.Meals;
            _sinceMeal = 100f;
        }

        /// <param name="screenBottom">The lowest height that the camera shows.</param>
        public void Draw(ClimbRun run, Vector2 hero, float screenBottom)
        {
            _sinceMeal = run.Blaze.Meals != _meals ? 0f : _sinceMeal + Time.deltaTime;
            _meals = run.Blaze.Meals;
            bool flinching = _sinceMeal < FlinchTime;
            bool burping = !flinching && _sinceMeal < FlinchTime + BurpTime && _meals % tuning.mealsPerBurp == 0;

            transform.position = PixelScreen.Snap(new Vector2(0f, run.Blaze.Y));
            bands.sprite = burn.Loop(run.Seconds);
            face.sprite = flinching ? flinch : burping ? burp : hungry.Loop(run.Seconds);

            float below = FaceBelow(run.Hero.FeetY - run.Blaze.Y, run.Blaze.Y - screenBottom);
            var at = new Vector2(hero.x * FaceFollow, -below - (flinching ? FlinchDrop : 0f));
            face.transform.localPosition = PixelScreen.Snap(at);

            leftPupil.enabled = rightPupil.enabled = !flinching && !burping;
            Look(leftPupil.transform, -1f, hero);
            Look(rightPupil.transform, 1f, hero);
            DrawSparks(run.Blaze.Y, run.Seconds);
        }

        /// <summary>How far the face lies below the surface. It rises as the fire comes closer, and its eyes stay on the screen while there is fire enough around them.</summary>
        public static float FaceBelow(float gap, float fireOnScreen)
        {
            float below = Mathf.Lerp(FaceNear, FaceFar, Mathf.InverseLerp(NearGap, FarGap, gap));
            return Mathf.Clamp(fireOnScreen - EyesTall, FaceHighest, below);
        }

        /// <summary>They drift up out of the flames, each at its own time and place.</summary>
        private void DrawSparks(float bottom, float seconds)
        {
            _sparks.Begin();
            for (int i = 0; i < Sparks; i++)
            {
                float turns = seconds / SparkTime + i * 0.618f, age = Mathf.Repeat(turns, 1f);
                float x = Mathf.Repeat(i * 0.382f + Mathf.Floor(turns) * 0.271f, 1f) * 2f - 1f;
                var at = new Vector2(x * tuning.shaftHalfWidth + Mathf.Sin(turns * 9f) * 0.2f, bottom + age * SparkRise);
                SpriteRenderer spark = _sparks.Place(PixelScreen.Snap(at));
                spark.sprite = sparks[i % sparks.Length];
                spark.transform.localScale = Vector3.one * (age > 0.5f ? 0.5f : 1f); // two pixels, then one
            }
            _sparks.End();
        }

        private void Look(Transform pupil, float side, Vector2 hero)
        {
            var eye = new Vector2(Eye.x * side, Eye.y);
            Vector2 toward = (hero - (Vector2)face.transform.position - eye).normalized;
            pupil.localPosition = PixelScreen.Snap(eye + toward * PupilReach);
        }
    }
}
