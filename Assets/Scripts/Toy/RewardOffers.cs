using System;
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

        private bool _free;
        private int _coins;
        private LanternKind _loan;
        private Wick[] _wicks;

        /// <summary>Null when there are no ads. Only the pass opens the rewards then.</summary>
        public IAdService Ads { get; set; }
        /// <summary>An ad covers the game.</summary>
        public bool Watching { get; private set; }

        /// <summary>He earned a reward. The number is the coins, the lantern or the wick.</summary>
        public event Action<AdPlace, int> Earned;
        public event Action HeadStartOpened;

        private void Awake()
        {
            if (playTestAds && TestAd.Allowed) Ads = testAd;
            secondWind.Pressed += () => Take(AdPlace.SecondWind, 0);
            doubleCoins.Pressed += () => Take(AdPlace.DoubleCoins, _coins);
            lanternLoan.Pressed += () => Take(AdPlace.LanternLoan, (int)_loan);
            nightCrate.Pressed += () => Take(AdPlace.NightCrate, tuning.crateCoins);
            headStart.Pressed += () => HeadStartOpened?.Invoke();
            for (int i = 0; i < wickButtons.Length; i++)
            {
                int lane = i;
                wickButtons[i].Pressed += () => Take(AdPlace.HeadStart, (int)_wicks[lane]);
            }
        }

        public bool IsOpen(AdPlace place, PlayerSave save) =>
            (save.pass || Ads is { Ready: true }) && save.AdsLeft(place, tuning, Rewards.Today) > 0;

        /// <param name="coinsToDouble">What the finished run brought, or 0.</param>
        public void Fill(PlayerSave save, int coinsToDouble)
        {
            int today = Rewards.Today;
            _free = save.pass;
            _coins = coinsToDouble;
            _loan = Rewards.Loan(save, today);
            _wicks = Rewards.FirstWicks(save, today);

            Draw(secondWind, AdPlace.SecondWind, true, "GO ON: 1 FLAME");
            Draw(doubleCoins, AdPlace.DoubleCoins, _coins > 0, "X2 COINS: +" + _coins);
            Draw(lanternLoan, AdPlace.LanternLoan, _loan != LanternKind.Tallow, "TRY " + LanternWords.Name(_loan) + ": 1 RUN");
            Draw(nightCrate, AdPlace.NightCrate, true, "CRATE: +" + tuning.crateCoins);
            // Not in the first runs: the fixed opening teaches the hook, and the first wick is met at its own height.
            bool wick = save.firstWicks.Count == 0 && save.runs >= tuning.openingRuns;
            Draw(headStart, AdPlace.HeadStart, wick, "START: +1 WICK");
            for (int i = 0; i < wickButtons.Length; i++)
            {
                Draw(wickButtons[i], AdPlace.HeadStart, wick, WickWords.Name(_wicks[i]));
                wickIcons[i].sprite = icons[(int)_wicks[i]];
                wickEffects[i].text = WickWords.Effect(_wicks[i], tuning).Replace('\n', ' ');
            }

            void Draw(AdButton button, AdPlace place, bool useful, string reward) => button.Fill(useful && IsOpen(place, save), _free, reward);
        }

        private void Take(AdPlace place, int what)
        {
            if (Watching) return;
            if (_free)
            {
                Earned?.Invoke(place, what);
                return;
            }
            if (Ads is not { Ready: true }) return;
            Watching = true;
            Ads.Show(place, seen =>
            {
                Watching = false;
                if (seen) Earned?.Invoke(place, what);
            });
        }
    }
}
