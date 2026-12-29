using System;
using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>The eight upgrades. One that he has not earned yet says what to do for it.</summary>
    public sealed class UpgradeShop : MonoBehaviour
    {
        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private Text coins;
        [Header("In the order of the UpgradeKind enum")]
        [SerializeField] private Button[] buttons;
        [SerializeField] private Text[] states;
        [SerializeField] private Text[] details;
        [Tooltip("As many for each upgrade as the longest one has levels.")]
        [SerializeField] private Image[] pips;
        [SerializeField] private Sprite pipFull;
        [SerializeField] private Sprite pipEmpty;
        [SerializeField] private ShopLooks looks;

        private const float BlinkTime = 0.7f;
        private const float BlinkRate = 10f;

        private PlayerSave _shown;
        private Image _bought;
        private float _sinceBought;

        /// <summary>A tap on one that he can pay.</summary>
        public event Action<UpgradeKind> Chosen;

        private void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                var kind = (UpgradeKind)i;
                buttons[i].onClick.AddListener(() => Chosen?.Invoke(kind));
            }
        }

        public void Fill(PlayerSave save)
        {
            coins.text = AvatarWords.Number(save.coins);
            int row = pips.Length / Upgrades.All.Count;
            foreach (UpgradeKind kind in Upgrades.All)
            {
                int i = (int)kind;
                UpgradeNumbers numbers = tuning.upgrades[i];
                bool open = save.IsOpen(kind, tuning), full = save.IsFull(kind, tuning);
                int level = save.Level(kind, tuning);
                details[i].text = open ? UpgradeWords.Effect(kind, numbers.perLevel) : UpgradeWords.Task(kind, numbers.needs);
                for (int p = 0; p < row; p++)
                {
                    Image pip = pips[i * row + p];
                    pip.enabled = open && p < numbers.prices.Length;
                    pip.sprite = p < level ? pipFull : pipEmpty;
                }
                if (_shown != null && level > _shown.Level(kind, tuning)) (_bought, _sinceBought) = (pips[i * row + level - 1], 0f);
                states[i].text = !open ? "LOCKED" : full ? "FULL" : AvatarWords.Number(save.Price(kind, tuning));
                looks.Paint(buttons[i], states[i], save.CanBuy(kind, tuning), open && !full);
            }
            _shown = save;
        }

        private void Update()
        {
            if (_bought == null) return;
            _sinceBought += Time.unscaledDeltaTime;
            _bought.sprite = _sinceBought >= BlinkTime || (int)(_sinceBought * BlinkRate) % 2 == 0 ? pipFull : pipEmpty;
            if (_sinceBought >= BlinkTime) _bought = null;
        }
    }
}
