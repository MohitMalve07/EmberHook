using System;
using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>The eight avatars, each in his alcove. Earned ones stand in the light. A tap tells more about one.</summary>
    public sealed class AvatarScreen : MonoBehaviour
    {
        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private HeroLooks heroes;
        [SerializeField] private Text found;

        [Header("In the order of the AvatarKind enum")]
        [SerializeField] private Button[] alcoves;
        [SerializeField] private HeroPortrait[] portraits;
        [SerializeField] private Image[] locks;
        [SerializeField] private RectTransform[] smallFills;
        [SerializeField] private float smallWidth;

        [SerializeField] private Sprite lit;
        [SerializeField] private Sprite dark;
        [Tooltip("Around the one that the words are about.")]
        [SerializeField] private RectTransform frame;
        [Tooltip("On the one he wears.")]
        [SerializeField] private RectTransform wornMark;

        [Header("The one in the frame")]
        [SerializeField] private Text nameText;
        [SerializeField] private Text lineText;
        [SerializeField] private Text taskText;
        [SerializeField] private Text progressText;
        [SerializeField] private RectTransform fill;
        [SerializeField] private float width;
        [SerializeField] private Button wearButton;
        [SerializeField] private Text wearText;
        [SerializeField] private ShopLooks looks;

        private PlayerSave _save;
        private AvatarKind _chosen;

        /// <summary>He wants to climb as this one, which is his.</summary>
        public event Action<AvatarKind> Picked;

        private void Awake()
        {
            for (int i = 0; i < alcoves.Length; i++)
            {
                var kind = (AvatarKind)i;
                alcoves[i].onClick.AddListener(() => Choose(kind));
            }
            wearButton.onClick.AddListener(() => Picked?.Invoke(_chosen));
        }

        public void Open(PlayerSave save)
        {
            _chosen = save.Worn;
            Fill(save);
        }

        public void Fill(PlayerSave save)
        {
            _save = save;
            found.text = $"{save.avatars.Count + 1}/{Avatars.All.Count} FOUND";
            foreach (AvatarKind kind in Avatars.All)
            {
                int i = (int)kind;
                bool has = save.Has(kind);
                alcoves[i].image.sprite = has ? lit : dark;
                portraits[i].Show(heroes.looks[i], !has);
                locks[i].enabled = !has;
                smallFills[i].parent.gameObject.SetActive(!has);
                SetFill(smallFills[i], smallWidth, kind);
            }
            wornMark.anchoredPosition = ((RectTransform)alcoves[(int)save.Worn].transform).anchoredPosition;
            Choose(_chosen);
        }

        private void Choose(AvatarKind kind)
        {
            _chosen = kind;
            frame.anchoredPosition = ((RectTransform)alcoves[(int)kind].transform).anchoredPosition;
            bool has = _save.Has(kind), worn = _save.Worn == kind;
            int needs = tuning.avatarNeeds[(int)kind], done = Mathf.Min(needs, Avatars.Done(kind, _save));
            nameText.text = AvatarWords.Name(kind);
            lineText.text = AvatarWords.Line(kind);
            taskText.text = AvatarWords.Task(kind, tuning);
            progressText.text = has ? "DONE" : $"{AvatarWords.Number(done)}/{AvatarWords.Number(needs)}";
            SetFill(fill, width, kind);
            wearText.text = worn ? "WEARING" : has ? "WEAR" : "LOCKED";
            looks.Paint(wearButton, wearText, has && !worn, false);
        }

        private void SetFill(RectTransform bar, float full, AvatarKind kind)
        {
            float share = _save.Has(kind) ? 1f : (float)Avatars.Done(kind, _save) / tuning.avatarNeeds[(int)kind];
            bar.sizeDelta = new Vector2(Mathf.Floor(full * share), bar.sizeDelta.y); // down, so only a finished one looks full
        }
    }
}
