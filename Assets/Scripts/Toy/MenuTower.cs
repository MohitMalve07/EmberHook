using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>The tower on the menu: one window burns for each goal he reached. New ones light up before his eyes.</summary>
    public sealed class MenuTower : MonoBehaviour
    {
        private const float FirstAfter = 0.4f; // the screen has settled by then
        private const float Every = 0.35f;
        private const float LongestShow = 2.5f; // an old save may light many at once
        private const float FlashTime = 1f / 14f;
        private const float FlickerFps = 3f;

        [Tooltip("In the order of Windows.All.")]
        [SerializeField] private Image[] windows;
        [SerializeField] private Sprite[] burning;
        [Tooltip("For the moment it catches.")]
        [SerializeField] private Sprite catching;
        [SerializeField] private Text count;
        [SerializeField] private Text best;
        [SerializeField] private Text coins;
        [SerializeField] private SoundPlayer sounds;

        private PlayerSave _save;
        private int _lit;
        private float _next, _every, _sinceLast;

        /// <summary>Windows that burn now, for tests.</summary>
        public int Lit => _lit;

        public void Show(PlayerSave save)
        {
            _save = save;
            _lit = Mathf.Min(save.windowsShown, save.windows.Count);
            _next = FirstAfter;
            _every = Mathf.Min(Every, LongestShow / Mathf.Max(1, save.windows.Count - _lit));
            _sinceLast = float.MaxValue;
            best.text = save.bestHeight > 0 ? $"BEST\n{AvatarWords.Number(save.bestHeight)} M" : "";
            coins.text = AvatarWords.Number(save.coins);
            Draw();
        }

        private void Update()
        {
            if (_save == null) return;
            _sinceLast += Time.unscaledDeltaTime;
            if (_lit < _save.windows.Count && (_next -= Time.unscaledDeltaTime) <= 0f)
            {
                _lit++;
                _next = _every;
                _sinceLast = 0f;
                sounds.Play(SoundId.Brazier, SoundRules.CoinPitch(_lit % 7));
                sounds.Play(SoundId.Coin, SoundRules.CoinPitch(_lit % 7), 0.1f);
                if (GameSettings.IsOn(GameSwitch.Vibration)) Vibration.Play(Buzz.Light);
            }
            Draw();
        }

        private void Draw()
        {
            count.text = $"WINDOWS RELIT {_lit}/{windows.Length}";
            foreach (Image window in windows) window.enabled = false;
            for (int i = 0; i < _lit; i++)
            {
                int place = _save.windows[i];
                windows[place].enabled = true;
                // Each flickers in its own time.
                windows[place].sprite = i == _lit - 1 && _sinceLast < FlashTime ? catching : burning[(int)(Time.unscaledTime * FlickerFps + place * 2.7f) % burning.Length];
            }
        }
    }
}
