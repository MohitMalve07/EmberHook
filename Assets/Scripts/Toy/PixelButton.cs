using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>A button whose words and icons move down one pixel together with its pressed picture. One that shows a price he cannot pay shakes its head.</summary>
    public sealed class PixelButton : Button
    {
        private const float ShakeTime = 0.25f;
        private const float ShakeRate = 30f; // sides a second
        private const float ShakeWidth = 2f;

        private bool _down;
        private float _home;
        private Coroutine _shaking;

        /// <summary>Any of them was tapped. False for a price he cannot pay.</summary>
        public static event Action<bool> Tapped;

        public override void OnPointerClick(PointerEventData finger)
        {
            bool tapped = IsActive() && finger.button == PointerEventData.InputButton.Left, works = IsInteractable();
            bool refused = !interactable; // the button itself, and not only its screen, which waits a moment before it takes taps
            base.OnPointerClick(finger);
            if (!tapped || !works && !refused) return;
            Tapped?.Invoke(works); // last, because a new screen stops the sounds of the old one
            if (refused) _shaking ??= StartCoroutine(Shake());
        }

        private IEnumerator Shake()
        {
            var place = (RectTransform)transform;
            _home = place.anchoredPosition.x;
            for (float age = 0f; age < ShakeTime; age += Time.unscaledDeltaTime)
            {
                place.anchoredPosition = new Vector2(_home + ((int)(age * ShakeRate) % 2 == 0 ? ShakeWidth : -ShakeWidth), place.anchoredPosition.y);
                yield return null;
            }
            Rest();
        }

        protected override void OnDisable()
        {
            Rest();
            base.OnDisable();
        }

        private void Rest()
        {
            if (_shaking == null) return;
            _shaking = null;
            var place = (RectTransform)transform;
            place.anchoredPosition = new Vector2(_home, place.anchoredPosition.y);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            bool down = state == SelectionState.Pressed;
            if (down == _down) return;
            _down = down;
            foreach (RectTransform child in transform) child.anchoredPosition += down ? Vector2.down : Vector2.up;
        }
    }
}
