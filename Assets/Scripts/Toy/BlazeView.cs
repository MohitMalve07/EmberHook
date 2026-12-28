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
        private const float NearGap = 2f;
        private const float FarGap = 8f;
        private const float FaceFollow = 0.35f;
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

        private int _meals;
        private float _sinceMeal;

        public void Begin(ClimbRun run)
        {
            _meals = run.Blaze.Meals;
            _sinceMeal = 100f;
        }

        public void Draw(ClimbRun run, Vector2 hero)
        {
            _sinceMeal = run.Blaze.Meals != _meals ? 0f : _sinceMeal + Time.deltaTime;
            _meals = run.Blaze.Meals;
            bool flinching = _sinceMeal < FlinchTime;
            bool burping = !flinching && _sinceMeal < FlinchTime + BurpTime && _meals % tuning.mealsPerBurp == 0;

            transform.position = PixelScreen.Snap(new Vector2(0f, run.Blaze.Y));
            bands.sprite = burn.Loop(run.Seconds);
            face.sprite = flinching ? flinch : burping ? burp : hungry.Loop(run.Seconds);

            // The face rises as the fire comes closer.
            float below = Mathf.Lerp(FaceNear, FaceFar, Mathf.InverseLerp(NearGap, FarGap, run.Hero.FeetY - run.Blaze.Y));
            var at = new Vector2(hero.x * FaceFollow, -below - (flinching ? FlinchDrop : 0f));
            face.transform.localPosition = PixelScreen.Snap(at);

            leftPupil.enabled = rightPupil.enabled = !flinching && !burping;
            Look(leftPupil.transform, -1f, hero);
            Look(rightPupil.transform, 1f, hero);
        }

        private void Look(Transform pupil, float side, Vector2 hero)
        {
            var eye = new Vector2(Eye.x * side, Eye.y);
            Vector2 toward = (hero - (Vector2)face.transform.position - eye).normalized;
            pupil.localPosition = PixelScreen.Snap(eye + toward * PupilReach);
        }
    }
}
