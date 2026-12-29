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

        [Header("Looks")]
        [SerializeField] private Sprite gold;
        [SerializeField] private Sprite goldPressed;
        [SerializeField] private Sprite stone;
        [SerializeField] private Sprite stonePressed;
        [SerializeField] private Color onGold;
        [SerializeField] private Color onStone;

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
            coins.text = "COINS " + save.coins;
            for (int i = 0; i < buttons.Length; i++)
            {
                var kind = (LanternKind)i;
                LanternNumbers numbers = tuning.lanterns[i];
                bool owned = save.Owns(kind), carried = save.Carried == kind;
                states[i].text = carried ? "IN USE" : owned ? "USE" : save.bestHeight < numbers.unlockMeters ? $"AT {numbers.unlockMeters} M" : numbers.price.ToString();
                buttons[i].interactable = !carried && (owned || save.CanBuy(kind, tuning));
                bool bright = buttons[i].interactable;
                buttons[i].image.sprite = bright ? gold : stone;
                buttons[i].spriteState = new SpriteState { pressedSprite = bright ? goldPressed : stonePressed };
                states[i].color = bright ? onGold : onStone;
            }
        }
    }
}
