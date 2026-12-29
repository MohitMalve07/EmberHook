using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>What the run was worth, what it changed for good, where the lantern waits, and the next goal. The numbers run up one after the other.</summary>
    public sealed class ResultsView : MonoBehaviour
    {
        private const float RowEvery = 0.08f;
        private const float RowTime = 0.35f;
        private const float BarTime = 0.4f;
        private const float PopTime = 0.12f;
        private const float NewsEvery = 0.22f;
        private const int Title = 16, Popped = 24; // the font at two and three times its size
        private const int CoinRow = 3;

        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private SoundPlayer sounds;
        [SerializeField] private Text title;
        [SerializeField] private Image lanternIcon;
        [SerializeField] private Text lanternText;
        [Tooltip("Height, best height, best chain, coins, braziers, hurled.")]
        [SerializeField] private Text[] values;

        [Header("News, in the place of the lantern")]
        [SerializeField] private Text[] newsTexts;
        [SerializeField] private Image[] newsIcons;
        [Tooltip("In the order of the NewsKind enum.")]
        [SerializeField] private Sprite[] newsSprites;

        [Header("Next goal")]
        [SerializeField] private Text goalHead;
        [SerializeField] private Text goalCount;
        [SerializeField] private Text goalText;
        [SerializeField] private GameObject goalBar;
        [SerializeField] private RectTransform goalFill;
        [SerializeField] private float goalWidth;
        [SerializeField] private Button shopButton;

        private readonly int[] _numbers = new int[6];
        private NextAim _aim;
        private RunNews _news;
        private float _age = float.MaxValue;

        /// <summary>He wants to buy what the goal names.</summary>
        public event Action<GameScreen> ShopOpened;

        /// <summary>When the last piece of news is there.</summary>
        private float NewsAt => RowEvery * (values.Length - 1) + RowTime;

        private void Awake() => shopButton.onClick.AddListener(() => { if (_aim.Shop is { } shop) ShopOpened?.Invoke(shop); });

        public void Fill(ClimbRun run, PlayerSave before, PlayerSave after)
        {
            _news = new RunNews(before, after, tuning);
            _aim = NextAim.For(run, before, after, tuning);
            _numbers[0] = run.Height;
            _numbers[1] = _news.Best;
            _numbers[2] = run.Hero.LongestChain;
            _numbers[CoinRow] = run.Pot.Banked;
            _numbers[4] = run.Stats.PotsAtBraziers;
            _numbers[5] = run.Stats.HookKills; // whatever the hook defeats is thrown

            // The newest is last. A run without coins leaves none, but an older one may still hang there.
            List<FallenLantern> waiting = after.lanterns;
            lanternText.text = waiting.Count > 0 ? $"YOUR LANTERN WAITS AT {AvatarWords.Number(waiting[waiting.Count - 1].height)} M" : "";
            lanternIcon.enabled = waiting.Count > 0 && _news.Lines.Count == 0; // no room for both

            title.text = _news.NewBest ? "NEW BEST!" : _aim.Close ? "SO CLOSE!" : "GOOD CLIMB!";
            goalHead.text = _aim.Head;
            goalCount.text = _aim.Count;
            goalText.text = _aim.Words;
            goalBar.SetActive(_aim.Shop == null);
            shopButton.gameObject.SetActive(_aim.Shop != null);
            for (int i = 0; i < newsTexts.Length; i++)
            {
                if (i >= _news.Lines.Count) continue;
                (NewsKind kind, string words) = _news.Lines[i];
                int more = _news.Lines.Count - newsTexts.Length;
                bool rest = i == newsTexts.Length - 1 && more > 0;
                newsTexts[i].text = rest ? $"AND {more + 1} MORE" : words;
                newsIcons[i].sprite = newsSprites[(int)kind];
            }
            _age = float.MaxValue;
            Draw();
        }

        /// <summary>From the moment he can see it.</summary>
        public void Begin()
        {
            _age = 0f;
            Draw();
        }

        public void ShowCoins(int coins)
        {
            _numbers[CoinRow] = coins;
            Draw();
        }

        private void Update()
        {
            if (_age == float.MaxValue) return;
            float before = _age;
            _age += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool Now(float at) => before < at && _age >= at;

            for (int i = 0; i < values.Length; i++)
                if (Now(i * RowEvery + RowTime) && _numbers[i] > 0) sounds.Play(SoundId.Coin, SoundRules.CoinPitch(i));
            if (_news.NewBest && Now(RowTime)) sounds.Play(SoundId.CoinRun);
            for (int i = 0; i < Mathf.Min(newsTexts.Length, _news.Lines.Count); i++)
                if (Now(NewsAt + i * NewsEvery)) sounds.Play(SoundId.HookHit, SoundRules.HookPitch(i * 2 + 1));
            Draw();
            if (_age > NewsAt + newsTexts.Length * NewsEvery + PopTime) _age = float.MaxValue;
        }

        private void Draw()
        {
            for (int i = 0; i < values.Length; i++)
            {
                float left = 1f - Mathf.Clamp01((_age - i * RowEvery) / RowTime);
                string number = AvatarWords.Number(Mathf.RoundToInt(_numbers[i] * (1f - left * left * left)));
                values[i].text = i < 2 ? number + " M" : i == 2 ? "X" + number : number;
                values[i].enabled = _age >= i * RowEvery;
            }
            // A record is known once the height has run up.
            float popAt = _news.NewBest ? RowTime : 0f;
            title.enabled = _age >= popAt;
            title.fontSize = _age < popAt + PopTime ? Popped : Title;
            goalFill.sizeDelta = new Vector2(Mathf.Round(goalWidth * _aim.Share * Mathf.Clamp01((_age - RowTime) / BarTime)), goalFill.sizeDelta.y);
            for (int i = 0; i < newsTexts.Length; i++)
            {
                bool there = i < _news.Lines.Count && _age >= NewsAt + i * NewsEvery;
                newsTexts[i].enabled = there;
                newsIcons[i].enabled = there && (i < newsTexts.Length - 1 || _news.Lines.Count == newsTexts.Length);
            }
        }
    }
}
