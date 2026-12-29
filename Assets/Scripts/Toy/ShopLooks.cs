using System;
using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>Gold for a button that does something, stone for one that does not.</summary>
    [Serializable]
    public sealed class ShopLooks
    {
        [SerializeField] private Sprite gold;
        [SerializeField] private Sprite goldPressed;
        [SerializeField] private Sprite stone;
        [SerializeField] private Color onGold;
        [SerializeField] private Color onStone;

        public void Paint(Button button, Text label, bool works)
        {
            button.interactable = works;
            button.image.sprite = works ? gold : stone;
            button.spriteState = new SpriteState { pressedSprite = goldPressed }; // stone is never pressed
            label.color = works ? onGold : onStone;
        }
    }
}
