using System;
using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>Today's three tasks, and the ten windows of one floor of the tower. A tap on a window tells what lights it.</summary>
    public sealed class GoalScreen : MonoBehaviour
    {
        private static readonly string[] Floors = { "KITCHENS", "LIBRARY", "CLOCKWORK", "SPIRE" };

        [SerializeField] private ClimbTuning tuning;

        [Header("Today, the easy one first")]
        [SerializeField] private Text restText;
        [SerializeField] private Text[] taskWords;
        [SerializeField] private Text[] taskCounts;
        [SerializeField] private RectTransform[] taskFills;
        [SerializeField] private float taskWidth;

        [Header("One floor, from the lower left window")]
        [SerializeField] private Text floorText;
        [SerializeField] private Button lowerButton;
        [SerializeField] private Button higherButton;
        [SerializeField] private Button[] windows;
        [SerializeField] private Image[] signs;
        [Tooltip("In the order of the Feat enum.")]
        [SerializeField] private Sprite[] feats;
        [SerializeField] private Sprite lit;
        [SerializeField] private Sprite dark;
        [SerializeField] private Color signLit;
        [SerializeField] private Color signDark;
        [Tooltip("Around the one that the words are about.")]
        [SerializeField] private RectTransform frame;

        [Header("The one in the frame")]
        [SerializeField] private Text goalText;
        [SerializeField] private Text countText;
        [SerializeField] private Text coinText;
        [SerializeField] private RectTransform fill;
        [SerializeField] private float width;

        private PlayerSave _save;
        private int _floor;

        private void Awake()
        {
            for (int i = 0; i < windows.Length; i++)
            {
                int place = i;
                windows[i].onClick.AddListener(() => Choose(place));
            }
            lowerButton.onClick.AddListener(() => ShowFloor(_floor - 1));
            higherButton.onClick.AddListener(() => ShowFloor(_floor + 1));
        }

        public void Open(PlayerSave save)
        {
            _save = save;
            int hours = Mathf.CeilToInt((float)(DateTime.Today.AddDays(1) - DateTime.Now).TotalHours);
            restText.text = $"NEW IN {hours} H";
            for (int i = 0; i < taskWords.Length; i++)
            {
                DailyTask task = save.tasks[i];
                taskWords[i].text = task.Words;
                taskCounts[i].text = task.Finished ? "DONE" : "+" + task.coins;
                SetFill(taskFills[i], taskWidth, (float)task.done / task.needs);
            }
            int next = Windows.Closest(save) ?? 0;
            ShowFloor(next / Windows.PerFloor);
            Choose(next % Windows.PerFloor);
        }

        private void ShowFloor(int floor)
        {
            _floor = Mathf.Clamp(floor, 0, Floors.Length - 1);
            lowerButton.gameObject.SetActive(_floor > 0);
            higherButton.gameObject.SetActive(_floor < Floors.Length - 1);
            int burning = 0, closest = 0;
            for (int i = 0; i < windows.Length; i++)
            {
                int window = _floor * Windows.PerFloor + i;
                bool has = _save.windows.Contains(window);
                if (has) burning++;
                windows[i].image.sprite = has ? lit : dark;
                signs[i].sprite = feats[(int)Windows.All[window].feat];
                signs[i].color = has ? signLit : signDark;
                float Rank(int w) => _save.windows.Contains(w) ? -1f : Windows.Share(w, _save);
                if (Rank(window) > Rank(_floor * Windows.PerFloor + closest)) closest = i;
            }
            floorText.text = $"{Floors[_floor]} {burning}/{windows.Length}";
            Choose(closest);
        }

        private void Choose(int place)
        {
            int window = _floor * Windows.PerFloor + place;
            bool has = _save.windows.Contains(window);
            int needs = Windows.All[window].needs, done = has ? needs : Mathf.Min(needs, _save.Done(Windows.All[window].feat));
            frame.anchoredPosition = ((RectTransform)windows[place].transform).anchoredPosition;
            goalText.text = Windows.Words(window);
            countText.text = has ? "LIT" : $"{AvatarWords.Number(done)}/{AvatarWords.Number(needs)}";
            coinText.text = has ? "" : $"+{Windows.Coins(window, tuning)} COINS";
            SetFill(fill, width, Windows.Share(window, _save));
        }

        private static void SetFill(RectTransform bar, float full, float share) =>
            bar.sizeDelta = new Vector2(Mathf.Floor(full * Mathf.Clamp01(share)), bar.sizeDelta.y); // down, so only a finished one looks full
    }
}
