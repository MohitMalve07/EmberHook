using UnityEngine;

namespace EmberHook
{
    /// <summary>
    /// A new screen slides up a little, and a dark cover flies off when the place behind it changes too.
    /// Only for the eye: the new screen works from its first frame. No fades, because the Art Bible allows no soft transparency.
    /// </summary>
    public sealed class ScreenChange : MonoBehaviour
    {
        private const float SlideTime = 0.1f;
        private const float SlideFrom = -10f;
        private const float WipeTime = 0.2f;

        [Tooltip("As big as the screen, in front of everything, and never in the way of a finger.")]
        [SerializeField] private RectTransform cover;

        private RectTransform _screen;
        private float _age;

        public void Show(RectTransform screen, bool slides, bool newPlace)
        {
            if (_screen != null) _screen.anchoredPosition = Vector2.zero; // it may have left halfway
            _screen = slides ? screen : null;
            _age = 0f;
            cover.gameObject.SetActive(newPlace);
            Move();
        }

        private void Update()
        {
            if (_screen == null && !cover.gameObject.activeSelf) return;
            _age += Mathf.Min(Time.unscaledDeltaTime, 0.05f); // the frame after loading is long, and would skip it all
            Move();
        }

        private void Move()
        {
            if (cover.gameObject.activeSelf)
            {
                cover.anchoredPosition = new Vector2(0f, Mathf.Round(cover.rect.height * _age / WipeTime));
                if (_age >= WipeTime) cover.gameObject.SetActive(false);
            }
            if (_screen == null) return;
            _screen.anchoredPosition = new Vector2(0f, Mathf.Round(Mathf.Lerp(SlideFrom, 0f, _age / SlideTime)));
            if (_age >= SlideTime) _screen = null;
        }
    }
}
