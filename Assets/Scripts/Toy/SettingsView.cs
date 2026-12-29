using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>The tilt settings, and the off switches for shake, flashes and vibration.</summary>
    public sealed class SettingsView : MonoBehaviour
    {
        [Tooltip("In the order of the GameSwitch enum.")]
        [SerializeField] private Button[] switches;
        [Tooltip("In the same order. Lit means on.")]
        [SerializeField] private Image[] flames;
        [SerializeField] private Sprite flameLit;
        [SerializeField] private Sprite flameOut;

        [Header("Tilt")]
        [SerializeField] private TiltInput tilt;
        [SerializeField] private Button levelButton;
        [SerializeField] private Button centerButton;
        [SerializeField] private Button resetButton;
        [Tooltip("Moves with the phone, so the player sees what each setting does.")]
        [SerializeField] private RectTransform marker;
        [Tooltip("How far the marker moves at full steering, in pixels.")]
        [SerializeField] private float markerRange;

        private void Awake()
        {
            for (int i = 0; i < switches.Length; i++)
            {
                var which = (GameSwitch)i;
                Image flame = flames[i];
                var label = switches[i].GetComponentInChildren<Text>();
                switches[i].onClick.AddListener(() =>
                {
                    GameSettings.Set(which, !GameSettings.IsOn(which));
                    Write(label, flame, which);
                });
                Write(label, flame, which);
            }
            centerButton.onClick.AddListener(tilt.SetCenter);
            resetButton.onClick.AddListener(tilt.ResetCenter);
            levelButton.onClick.AddListener(() =>
            {
                tilt.NextLevel();
                WriteLevel();
            });
        }

        private void Start() => WriteLevel(); // the level is loaded by now

        private void Update() => marker.anchoredPosition = new Vector2(Mathf.Round(tilt.Steer * markerRange), marker.anchoredPosition.y);

        private void WriteLevel() => levelButton.GetComponentInChildren<Text>().text = $"TILT SPEED: {tilt.Level + 1}/{tilt.Levels}";

        private void Write(Text label, Image flame, GameSwitch which)
        {
            bool on = GameSettings.IsOn(which);
            label.text = which.ToString().ToUpperInvariant() + (on ? ": ON" : ": OFF");
            flame.sprite = on ? flameLit : flameOut;
        }
    }
}
