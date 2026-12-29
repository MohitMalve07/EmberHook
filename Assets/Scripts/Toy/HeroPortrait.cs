using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>An avatar on the interface, as big as in the climb. He stands there with his lantern, or cold and asleep.</summary>
    public sealed class HeroPortrait : MonoBehaviour
    {
        private const float ScarfFps = 4f;
        private const int ScarfDown = 5 * 2;  // down to the left, as when he stands still
        private const int LampLit = 2 * 3 + 1; // bright, and hanging straight

        [SerializeField] private Image figure;
        [SerializeField] private Image scarf;
        [SerializeField] private Image lantern;

        private HeroLooks.Look _look;
        private bool _asleep;

        public void Show(HeroLooks.Look look, bool asleep)
        {
            _look = look;
            _asleep = asleep;
            scarf.enabled = lantern.enabled = !asleep;
            lantern.sprite = look.lanterns[LampLit];
            Update();
        }

        private void Update()
        {
            if (_look == null) return;
            float now = Time.unscaledTime;
            figure.sprite = _asleep ? _look.locked : _look.actions[(int)HeroAction.Stand].Loop(now);
            scarf.sprite = _look.scarves[ScarfDown + (int)Mathf.Repeat(now * ScarfFps, 2f)];
        }
    }
}
