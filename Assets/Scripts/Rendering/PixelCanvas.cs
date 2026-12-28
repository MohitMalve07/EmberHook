using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>
    /// Keeps an overlay canvas at the world's pixel scale and fits one child to the safe area.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class PixelCanvas : MonoBehaviour
    {
        [SerializeField] private RectTransform safeFrame;

        private Vector2Int _screen;
        private Rect _safeArea;

        private void OnEnable() => Apply();

        private void Update()
        {
            if (_screen.x != Screen.width || _screen.y != Screen.height || _safeArea != Screen.safeArea) Apply();
        }

        private void Apply()
        {
            _screen = new Vector2Int(Screen.width, Screen.height);
            _safeArea = Screen.safeArea;

            GetComponent<CanvasScaler>().scaleFactor = PixelScreen.Scale(_screen.x, _screen.y);

            Rect frame = PixelScreen.UiFrame(_safeArea, _screen.x, _screen.y);
            safeFrame.anchorMin = frame.min / _screen;
            safeFrame.anchorMax = frame.max / _screen;
            safeFrame.offsetMin = Vector2.zero;
            safeFrame.offsetMax = Vector2.zero;
        }
    }
}
