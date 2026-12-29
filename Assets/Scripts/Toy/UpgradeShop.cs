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
        [SerializeField] private ShopLooks looks;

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
            coins.text = "COINS " + save.coins;
            foreach (UpgradeKind kind in Upgrades.All)
            {
                int i = (int)kind;
                UpgradeNumbers numbers = tuning.upgrades[i];
                bool open = save.IsOpen(kind, tuning), full = save.IsFull(kind, tuning);
                details[i].text = open
                    ? $"{UpgradeWords.Effect(kind, numbers.perLevel)}  {save.Level(kind, tuning)}/{numbers.prices.Length}"
                    : UpgradeWords.Task(kind, numbers.needs);
                states[i].text = !open ? "LOCKED" : full ? "FULL" : save.Price(kind, tuning).ToString();
                looks.Paint(buttons[i], states[i], save.CanBuy(kind, tuning), open && !full);
            }
        }
    }
}
