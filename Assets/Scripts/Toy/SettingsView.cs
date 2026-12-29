using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>The off switches for shake, flashes and vibration.</summary>
    public sealed class SettingsView : MonoBehaviour
    {
        [Tooltip("In the order of the GameSwitch enum.")]
        [SerializeField] private Button[] switches;

        private void Awake()
        {
            for (int i = 0; i < switches.Length; i++)
            {
                var which = (GameSwitch)i;
                var label = switches[i].GetComponentInChildren<Text>();
                switches[i].onClick.AddListener(() =>
                {
                    GameSettings.Set(which, !GameSettings.IsOn(which));
                    Write(label, which);
                });
                Write(label, which);
            }
        }

        private static void Write(Text label, GameSwitch which) =>
            label.text = which.ToString().ToUpperInvariant() + (GameSettings.IsOn(which) ? ": ON" : ": OFF");
    }
}
