using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>He swings on his rope beside the tower on the menu, in the clothes he wears.</summary>
    public sealed class MenuHero : MonoBehaviour
    {
        private const float SwingRate = 1.7f;
        private const float Widest = 0.3f; // radians
        private const float ScarfFps = 6f;
        private const float ArmLength = 11f;
        private const float PixelsPerUnit = PixelScreen.PixelsPerUnit;
        private static readonly Vector2 Shoulder = new(4f, -2f);

        [SerializeField] private HeroLooks heroes;
        [SerializeField] private Image figure;
        [SerializeField] private Image arm;
        [SerializeField] private Image scarf;
        [SerializeField] private Image lantern;
        [Tooltip("From the beam down to his hand.")]
        [SerializeField] private RectTransform[] rope;
        [Tooltip("From the beam to his middle, in pixels.")]
        [SerializeField] private float length = 40f;

        private HeroLooks.Look _look;

        public void Wear(AvatarKind avatar) => _look = heroes.looks[(int)avatar];

        private void Update()
        {
            if (_look == null) return;
            float now = Time.unscaledTime, angle = Mathf.Sin(now * SwingRate) * Widest, speed = Mathf.Cos(now * SwingRate);
            var up = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle));
            Vector2 at = Whole(-up * length);
            ((RectTransform)transform).anchoredPosition = at;

            figure.sprite = _look.actions[(int)HeroAction.Swing].frames[HeroView.SwingFrame(up)];
            Vector2 shoulder = new(up.x < 0f ? -Shoulder.x : Shoulder.x, Shoulder.y);
            arm.sprite = _look.arms[HeroView.ArmFrame(up)];
            arm.rectTransform.pivot = arm.sprite.pivot / arm.sprite.rect.size;
            arm.rectTransform.anchoredPosition = shoulder;
            // It trails behind him, and hangs where he turns.
            scarf.sprite = _look.scarves[HeroView.ScarfDirection(new Vector2(speed * 3f, 0f)) * 2 + (int)Mathf.Repeat(now * ScarfFps, 2f)];
            scarf.rectTransform.anchoredPosition = HeroView.ScarfKnot * PixelsPerUnit;
            lantern.sprite = _look.lanterns[2 * 3 + (speed > 0.5f ? 2 : speed < -0.5f ? 0 : 1)]; // bright
            lantern.rectTransform.anchoredPosition = HeroView.LanternHandle * PixelsPerUnit;

            Vector2 beam = -at, hand = shoulder + up * ArmLength;
            for (int i = 0; i < rope.Length; i++) rope[i].anchoredPosition = Whole(Vector2.Lerp(beam, hand, (float)i / (rope.Length - 1)));
        }

        private static Vector2 Whole(Vector2 at) => new(Mathf.Round(at.x), Mathf.Round(at.y));
    }
}
