using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>A button whose words and icons move down one pixel together with its pressed picture.</summary>
    public sealed class PixelButton : Button
    {
        private bool _down;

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
