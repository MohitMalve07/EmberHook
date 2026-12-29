using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>The hook button. Bright means a tap does something now, gray means there is nothing to hook, and it fills up while the hand is empty.</summary>
    public sealed class HookButton : MonoBehaviour
    {
        private const float MissTime = 0.2f;
        // Left, bottom, right, top. A thumb that slips in a fight still hits: a bit around the button, and all the way into the corner of the screen, which is far away on an open fold phone.
        private static readonly Vector4 Around = new(-14f, -128f, -128f, -14f);

        [SerializeField] private Image face;
        [Tooltip("The bright button, over the gray one. Cut off where the hand is not full yet.")]
        [SerializeField] private Image fill;
        [SerializeField] private Sprite up;
        [SerializeField] private Sprite down;
        [SerializeField] private Sprite dimUp;
        [SerializeField] private Sprite dimDown;
        [SerializeField] private Sprite missed;

        private float _missLeft;

        /// <summary>Whether a tap would do something, as the player sees it.</summary>
        public bool Bright { get; private set; }

        public bool Covers(Vector2 screenPoint) => RectTransformUtility.RectangleContainsScreenPoint(face.rectTransform, screenPoint, null, Around);

        public void Rest()
        {
            _missLeft = 0f;
            Show(true, false);
        }

        /// <param name="failed">He tapped since the last picture, and nothing was hooked.</param>
        public void Draw(Climber hero, bool held, bool failed)
        {
            _missLeft = failed ? MissTime : _missLeft - Time.deltaTime;
            Show(hero.State != HookState.Ready || hero.TapHooks, held);
            if (_missLeft > 0f) face.sprite = missed;
            fill.enabled = hero.Recharging;
            float height = fill.rectTransform.rect.height;
            fill.fillAmount = Mathf.Floor(hero.Recharged * height) / height; // whole pixels
        }

        private void Show(bool bright, bool held)
        {
            Bright = bright;
            face.sprite = bright ? held ? down : up : held ? dimDown : dimUp;
            fill.enabled = false;
        }
    }
}
