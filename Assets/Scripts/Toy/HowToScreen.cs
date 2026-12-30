using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>How to play, one page at a time: a moving picture and a few short lines.</summary>
    public sealed class HowToScreen : MonoBehaviour
    {
        [SerializeField] private ClimbTuning tuning;
        [Tooltip("The pictures, in the order of the HowToPage enum.")]
        [SerializeField] private GameObject[] pages;
        [SerializeField] private Text title;
        [SerializeField] private Text[] lines;
        [SerializeField] private Image[] icons;
        [Tooltip("As many for each page as there are lines. A page with fewer lines leaves the last ones empty.")]
        [SerializeField] private Sprite[] iconSprites;
        [SerializeField] private Button backButton;
        [SerializeField] private Button nextButton;
        [Tooltip("One for each page.")]
        [SerializeField] private Image[] pips;
        [SerializeField] private Sprite pipOn;
        [SerializeField] private Sprite pipOff;

        private int _page;

        private void Awake()
        {
            backButton.onClick.AddListener(() => Turn(_page - 1));
            nextButton.onClick.AddListener(() => Turn(_page + 1));
        }

        /// <summary>Always from the first page.</summary>
        public void Open() => Turn(0);

        /// <summary>A hidden screen is only transparent, so its pictures would go on turning behind the climb.</summary>
        public void Close()
        {
            foreach (GameObject page in pages) page.SetActive(false);
        }

        private void Turn(int page)
        {
            _page = Mathf.Clamp(page, 0, pages.Length - 1);
            backButton.gameObject.SetActive(_page > 0);
            nextButton.gameObject.SetActive(_page < pages.Length - 1);
            title.text = HowToWords.Title((HowToPage)_page);
            string[] words = HowToWords.Lines((HowToPage)_page, tuning);
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i].text = i < words.Length ? words[i] : "";
                icons[i].enabled = i < words.Length;
                if (i >= words.Length) continue;
                icons[i].sprite = iconSprites[_page * lines.Length + i];
                icons[i].rectTransform.sizeDelta = icons[i].sprite.rect.size;
            }
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].SetActive(i == _page);
                pips[i].sprite = i == _page ? pipOn : pipOff;
            }
        }
    }
}
