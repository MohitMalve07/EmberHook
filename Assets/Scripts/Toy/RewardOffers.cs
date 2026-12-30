using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>The five ad rewards: which are open now, what they give, and the ad before each. The player always chooses.</summary>
    public sealed class RewardOffers : MonoBehaviour
    {
        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private TestAd testAd;
        [Tooltip("Off: there are no ads, and none of their buttons shows.")]
        [SerializeField] private bool playTestAds;
        [SerializeField] private AdButton secondWind;
        [SerializeField] private AdButton doubleCoins;
        [SerializeField] private AdButton lanternLoan;
        [SerializeField] private AdButton nightCrate;

        [Header("Head Start")]
        [Tooltip("In the menu. It opens the choice, the ad comes after it.")]
        [SerializeField] private AdButton headStart;
        [SerializeField] private AdButton[] wickButtons;
        [SerializeField] private Image[] wickIcons;
        [SerializeField] private Text[] wickEffects;
        [Tooltip("In the order of the Wick enum.")]
        [SerializeField] private Sprite[] icons;

        private readonly Dictionary<AdButton, Reward> _open = new();
        private bool _free;

        /// <summary>Null when there are no ads. Only the pass opens the rewards then.</summary>
        public IAdService Ads { get; set; }
        /// <summary>An ad covers the game.</summary>
        public bool Watching { get; private set; }

        /// <summary>He saw the ad to its end, or has the pass. Comes once for each ad.</summary>
        public event Action<Reward> Earned;
        public event Action HeadStartOpened;

        private void Awake()
        {
            if (playTestAds && TestAd.Allowed) Ads = testAd;
            foreach (AdButton button in new[] { secondWind, doubleCoins, lanternLoan, nightCrate }.Concat(wickButtons))
                button.Pressed += () => { if (_open.TryGetValue(button, out Reward reward)) Take(reward); };
            headStart.Pressed += () => HeadStartOpened?.Invoke();
        }

        private bool CanPlay(PlayerSave save) => save.pass || Ads is { Ready: true };

        public bool IsOpen(AdPlace place, PlayerSave save, ClimbRun run) => CanPlay(save) && Reward.Offer(place, save, run, tuning, Rewards.Today) != null;

        /// <param name="run">The run that ended, for a Second Wind and for its coins. Null when there is none, or when its coins are doubled.</param>
        public void Fill(PlayerSave save, ClimbRun run)
        {
            int today = Rewards.Today;
            _free = save.pass;
            _open.Clear();

            Draw(secondWind, AdPlace.SecondWind, _ => "GO ON: 1 FLAME");
            Draw(doubleCoins, AdPlace.DoubleCoins, coins => "X2 COINS: +" + coins);
            Draw(lanternLoan, AdPlace.LanternLoan, kind => "TRY " + LanternWords.Name((LanternKind)kind) + ": 1 RUN");
            Draw(nightCrate, AdPlace.NightCrate, coins => "CRATE: +" + coins);
            Draw(headStart, AdPlace.HeadStart, _ => "START: +1 WICK");
            Wick[] wicks = Rewards.FirstWicks(save, today);
            for (int i = 0; i < wickButtons.Length; i++)
            {
                Draw(wickButtons[i], AdPlace.HeadStart, wick => WickWords.Name((Wick)wick), i);
                wickIcons[i].sprite = icons[(int)wicks[i]];
                wickEffects[i].text = WickWords.Effect(wicks[i], tuning).Replace('\n', ' ');
            }

            void Draw(AdButton button, AdPlace place, Func<int, string> words, int lane = 0)
            {
                Reward? reward = CanPlay(save) ? Reward.Offer(place, save, run, tuning, today, lane) : null;
                if (reward is { } open) _open[button] = open;
                button.Fill(reward != null, _free, reward is { } it ? words(it.What) : "");
            }
        }

        private void Take(Reward reward)
        {
            if (Watching) return;
            if (_free)
            {
                Earned?.Invoke(reward);
                return;
            }
            if (Ads is not { Ready: true }) return;
            Watching = true;
            bool answered = false;
            Ads.Show(reward.Place, seen =>
            {
                if (answered) return; // some services answer twice
                answered = true;
                Watching = false;
                if (seen) Earned?.Invoke(reward);
            });
        }
    }
}
