using System;
using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>The five lanterns: buy one with coins, or pick one he owns.</summary>
    public sealed class LanternShop : MonoBehaviour
    {
        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private Text coins;
        [Header("In the order of the LanternKind enum")]
        [SerializeField] private Button[] buttons;
        [SerializeField] private Text[] states;
        [SerializeField] private ShopLooks looks;

        /// <summary>A tap on one that can be bought or picked.</summary>
        public event Action<LanternKind> Chosen;

        private void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                var kind = (LanternKind)i;
                buttons[i].onClick.AddListener(() => Chosen?.Invoke(kind));
            }
        }

        public void Fill(PlayerSave save)
        {
            coins.text = AvatarWords.Number(save.coins);
            for (int i = 0; i < buttons.Length; i++)
            {
                var kind = (LanternKind)i;
                LanternNumbers numbers = tuning.lanterns[i];
                bool owned = save.Owns(kind), carried = save.Carried == kind, lent = save.loan != LanternKind.Tallow;
                bool lentThis = lent && kind == save.loan, hidden = save.bestHeight < numbers.unlockMeters;
                states[i].text = lentThis ? "NEXT RUN" : carried ? lent ? "AFTER IT" : "IN USE" : owned ? "USE" : hidden ? $"AT {AvatarWords.Number(numbers.unlockMeters)} M" : AvatarWords.Number(numbers.price);
                looks.Paint(buttons[i], states[i], !carried && (owned || save.CanBuy(kind, tuning)), !(lentThis || carried || owned || hidden));
            }
        }
    }
}
