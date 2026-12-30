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
        [Header("Mastery of the one he carries. A place of its own, so a quick second tap on USE never spends coins")]
        [SerializeField] private Text masteryName;
        [SerializeField] private Text masteryDetail;
        [SerializeField] private Image[] pips;
        [SerializeField] private Sprite pipFull;
        [SerializeField] private Sprite pipEmpty;
        [SerializeField] private Button masteryButton;
        [SerializeField] private Text masteryState;

        private LanternKind _carried;

        /// <summary>A tap on one that can be bought or picked.</summary>
        public event Action<LanternKind> Chosen;
        /// <summary>He pays for the next step with this one.</summary>
        public event Action<LanternKind> Mastered;

        private void Awake()
        {
            masteryButton.onClick.AddListener(() => Mastered?.Invoke(_carried));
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
            FillMastery(save);
        }

        private void FillMastery(PlayerSave save)
        {
            _carried = save.Carried;
            int step = save.Mastery(_carried, tuning);
            bool full = save.IsMastered(_carried, tuning), open = save.IsMasteryOpen(_carried, tuning);
            masteryName.text = LanternWords.Mastery(_carried);
            masteryDetail.text = open || full ? LanternWords.MasteryEffect(tuning) : LanternWords.MasteryTask(tuning.masteryFoes[step]);
            for (int i = 0; i < pips.Length; i++) pips[i].sprite = i < step ? pipFull : pipEmpty;
            masteryState.text = full ? "FULL" : open ? AvatarWords.Number(tuning.masteryPrices[step]) : $"{save.Sparked(_carried)}/{tuning.masteryFoes[step]}";
            looks.Paint(masteryButton, masteryState, save.CanMaster(_carried, tuning), open);
        }
    }
}
