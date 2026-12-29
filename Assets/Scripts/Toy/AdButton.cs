using System;
using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>Purple with a play icon when it plays an ad. Gold and without the icon when the Lamplighter Pass gives the reward at once.</summary>
    public sealed class AdButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Text label;
        [SerializeField] private GameObject playIcon;
        [SerializeField] private Sprite ad;
        [SerializeField] private Sprite adPressed;
        [SerializeField] private Sprite gold;
        [SerializeField] private Sprite goldPressed;
        [SerializeField] private Color onAd;
        [SerializeField] private Color onGold;

        public event Action Pressed;

        private void Awake() => button.onClick.AddListener(() => Pressed?.Invoke());

        /// <param name="reward">Exactly what he gets.</param>
        public void Fill(bool offered, bool free, string reward)
        {
            gameObject.SetActive(offered);
            playIcon.SetActive(!free);
            button.image.sprite = free ? gold : ad;
            button.spriteState = new SpriteState { pressedSprite = free ? goldPressed : adPressed };
            label.color = free ? onGold : onAd;
            label.text = reward;
        }
    }
}
