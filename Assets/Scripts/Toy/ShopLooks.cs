using System;
using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>Gold for a button that does something, stone for a price he cannot pay yet, and plain words for everything else.</summary>
    [Serializable]
    public sealed class ShopLooks
    {
        private const float CoinRoom = 5f; // a coin and its gap push the price aside by half their width

        [SerializeField] private Sprite gold;
        [SerializeField] private Sprite goldPressed;
        [SerializeField] private Sprite stone;
        [SerializeField] private Color onGold;
        [SerializeField] private Color onStone;
        [SerializeField] private Color onPanel;

        /// <param name="label">Has the coin as its child.</param>
        public void Paint(Button button, Text label, bool works, bool price)
        {
            button.interactable = works;
            button.image.enabled = works || price;
            button.image.sprite = works ? gold : stone;
            button.spriteState = new SpriteState { pressedSprite = goldPressed }; // stone is never pressed
            label.color = works ? onGold : price ? onStone : onPanel;

            Image coin = label.GetComponentInChildren<Image>(true);
            coin.enabled = price && !works; // gold on gold, only its outline shows and reads as a zero
            label.rectTransform.anchoredPosition = new Vector2(coin.enabled ? CoinRoom : 0f, 0f);
            coin.rectTransform.anchoredPosition = new Vector2(-Mathf.Ceil(label.preferredWidth / 2f) - CoinRoom - 1f, 0f);
        }
    }
}
