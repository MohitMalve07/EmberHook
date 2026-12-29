using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace EmberHook
{
    /// <summary>In the order of the groups in ToyGame.</summary>
    public enum GameScreen { Menu, Climb, Pause, Settings, Results, Lanterns, Upgrades, SecondWind, HeadStart }

    /// <summary>Runs the climb and decides which screen shows.</summary>
    public sealed class ToyGame : MonoBehaviour
    {
        private const int NoTouch = -1;
        private const float ResultDelay = 0.4f; // the last flame goes out first
        private const float PanelDelay = 0.8f;  // a panic tap must not skip the result
        private const float LongestFrame = 0.1f;

        /// <summary>The finished runs of players from before the save file. Tests point it elsewhere.</summary>
        public static string RunsKey { get; set; } = "runs_finished";

        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private ToyView view;
        [SerializeField] private KitchenView kitchen;
        [SerializeField] private StockpotView stockpot;
        [SerializeField] private OverdueView overdue;
        [SerializeField] private RegulatorView regulator;
        [SerializeField] private HookButton hookButton;
        [SerializeField] private ToyHud hud;
        [SerializeField] private ResultsView results;
        [SerializeField] private EffectView effects;
        [SerializeField] private RunSounds sounds;
        [SerializeField] private TiltInput tilt;
        [SerializeField] private LanternShop lanternShop;
        [SerializeField] private UpgradeShop upgradeShop;
        [SerializeField] private RewardOffers offers;

        [Header("Screens")]
        [Tooltip("In the order of the GameScreen enum.")]
        [SerializeField] private CanvasGroup[] screens;
        [Tooltip("The night and the tower. Outside the safe area, so it fills the display.")]
        [SerializeField] private GameObject menuBackdrop;
        [SerializeField] private ScreenChange change;
        [SerializeField] private Button climbButton;
        [SerializeField] private Button menuSettingsButton;
        [SerializeField] private Button lanternsButton;
        [SerializeField] private Button lanternsDoneButton;
        [SerializeField] private Button upgradesButton;
        [SerializeField] private Button upgradesDoneButton;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseSettingsButton;
        [SerializeField] private Button endRunButton;
        [SerializeField] private Button settingsDoneButton;
        [SerializeField] private Button climbAgainButton;
        [SerializeField] private Button resultsMenuButton;
        [SerializeField] private Button noSecondWindButton;
        [SerializeField] private Button noHeadStartButton;

        private readonly RunWatcher _watcher = new();
        private bool _playing;
        private bool _pressed;
        private int _hookTouch = NoTouch;
        private float _unspent;
        private float _slowLeft;
        private float _endedAt = -1f;
        private float _waitBefore;
        private bool _doubled;
        private PlayerSave _before; // this run
        private PlayerSave _latest; // with it. Kept here too, so a disk that refuses loses nothing until the game closes

        private ClimbTuning _raised; // the numbers of this run, with his upgrades in them

        public ClimbRun Run { get; private set; }
        public GameScreen Shown { get; private set; }
        /// <summary>A run is on, paused or not.</summary>
        public bool Playing => _playing;

        private static string PendingKey => RunsKey + "_pending_row";

        private void Awake()
        {
            climbButton.onClick.AddListener(Play);
            climbAgainButton.onClick.AddListener(Play);
            pauseButton.onClick.AddListener(Pause);
            resumeButton.onClick.AddListener(Resume);
            endRunButton.onClick.AddListener(GiveUp);
            resultsMenuButton.onClick.AddListener(() => Show(GameScreen.Menu));
            menuSettingsButton.onClick.AddListener(() => Show(GameScreen.Settings));
            pauseSettingsButton.onClick.AddListener(() => Show(GameScreen.Settings));
            settingsDoneButton.onClick.AddListener(CloseSettings);
            lanternsButton.onClick.AddListener(() => OpenShop(GameScreen.Lanterns));
            upgradesButton.onClick.AddListener(() => OpenShop(GameScreen.Upgrades));
            lanternsDoneButton.onClick.AddListener(() => Show(GameScreen.Menu));
            upgradesDoneButton.onClick.AddListener(() => Show(GameScreen.Menu));
            lanternShop.Chosen += kind => Keep(_latest.With(kind, tuning));
            upgradeShop.Chosen += kind => Keep(_latest.With(kind, tuning));
            offers.Earned += TakeReward;
            offers.HeadStartOpened += () => Show(GameScreen.HeadStart);
            noSecondWindButton.onClick.AddListener(LetItEnd);
            noHeadStartButton.onClick.AddListener(() => Show(GameScreen.Menu));
            _latest = SaveFile.Load();
            LogPendingRow(); // from a run the phone closed
            NewRun();
        }

        private void Start() => Show(GameScreen.Menu); // the songs are ready by now

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
#if UNITY_EDITOR || UNITY_STANDALONE
            TouchSimulation.Enable(); // the mouse acts as a finger
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            TouchSimulation.Disable();
#endif
            EnhancedTouchSupport.Disable();
        }

        private void OnDestroy()
        {
            if (_raised != null) Destroy(_raised);
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            PlayerPrefs.Save(); // the settings
            if (!_playing) return;
            if (Run.Started) SaveProgress("closed"); // Android often closes a paused game without a quit event
            Pause();
        }

        private void OnApplicationQuit()
        {
            if (_playing && Run.Started) End("quit");
        }

        public void Play()
        {
            if (_playing) return;
            _waitBefore = _endedAt < 0f ? -1f : Time.unscaledTime - _endedAt;
            if (Run.Ended || Run.Started) NewRun();
            foreach (Wick wick in _before.firstWicks)
                if (!Run.Wicks.Has(wick)) Run.LightWick(wick); // here and not in NewRun, so he sees and hears it
            _unspent = 0f;
            _slowLeft = 0f;
            _playing = true;
            sounds.StartClimb(Run);
            Resume();
        }

        public void Pause()
        {
            if (_playing && Shown == GameScreen.Climb) Show(GameScreen.Pause);
        }

        private void Resume()
        {
            // Fresh, because a finger that lifted during the pause was never seen to lift.
            _hookTouch = NoTouch;
            _pressed = false;
            Show(GameScreen.Climb);
        }

        private void GiveUp()
        {
            if (Run.Started)
            {
                End("gave up");
                Show(GameScreen.Results);
                return;
            }
            _playing = false;
            Show(GameScreen.Menu);
        }

        private void CloseSettings() => Show(_playing ? GameScreen.Pause : GameScreen.Menu);

        private void OpenShop(GameScreen which)
        {
            FillShops();
            Show(which);
        }

        private void FillShops()
        {
            lanternShop.Fill(_latest);
            upgradeShop.Fill(_latest);
        }

        /// <param name="next">The save after a purchase or a pick. Null when he could not.</param>
        private void Keep(PlayerSave next)
        {
            if (_playing || next == null) return;
            _latest = next;
            SaveFile.Write(_latest);
            NewRun(); // the run that waits still had the old things, and would save the old coins
            FillShops();
            FillOffers(); // he may own now what an ad would lend him
        }

        private void TakeReward(AdPlace place, int what)
        {
            if (place == AdPlace.SecondWind)
            {
                Run.Revive();
                Resume();
                return;
            }
            PlayerSave next = _latest.With(place, what, tuning, Rewards.Today);
            if (next == null) return;
            if (place == AdPlace.DoubleCoins)
            {
                // Not through Keep: a new run would change the wall and the song behind the results.
                _doubled = true;
                _latest = next;
                SaveFile.Write(_latest);
                results.ShowCoins(Run.Pot.Banked + what);
                FillOffers();
                return;
            }
            Keep(next);
            if (place == AdPlace.HeadStart) Play();
        }

        private void FillOffers() => offers.Fill(_latest, !_playing && Run.Started && !_doubled ? Run.Pot.Banked : 0);

        private void LetItEnd()
        {
            End(Run.EndCause);
            Show(GameScreen.Results);
        }

        /// <summary>Escape, which is also Android's back button.</summary>
        private void Back()
        {
            if (offers.Watching) return; // the ad has its own way out
            if (Shown == GameScreen.Climb) Pause();
            else if (Shown == GameScreen.Pause) Resume();
            else if (Shown == GameScreen.Settings) CloseSettings();
            else if (Shown is GameScreen.Lanterns or GameScreen.Upgrades or GameScreen.HeadStart) Show(GameScreen.Menu);
            else if (Shown == GameScreen.SecondWind && ScreenOf(GameScreen.SecondWind).interactable) LetItEnd();
            else if (Shown == GameScreen.Results && ScreenOf(GameScreen.Results).interactable) Show(GameScreen.Menu);
        }

        private void NewRun()
        {
            _before = _latest;
            _doubled = false;
            if (_raised != null) Destroy(_raised);
            _raised = Upgrades.Raise(tuning, _before);
            Run = new ClimbRun((uint)Guid.NewGuid().GetHashCode(), _raised, _before.lanterns, _before.runs < tuning.openingRuns, _before.NextLantern, _before.NotOwned());
            view.Begin(Run);
            stockpot.Begin(Run);
            hud.Begin(Run);
            effects.Clear();
            _watcher.Begin(Run);
        }

        private void End(string cause)
        {
            _playing = false;
            _endedAt = Time.unscaledTime;
            sounds.EndClimb();
            results.Fill(Run, SaveProgress(cause));
            LogPendingRow();
            hookButton.Rest();
        }

        /// <summary>
        /// Saves the run as if it ended now, and returns the lanterns that wait for the next one.
        /// Always counted from what was saved before the run, so saving again replaces the first save.
        /// </summary>
        private List<FallenLantern> SaveProgress(string cause)
        {
            if (Run.Ended) cause = Run.EndCause; // also when he leaves the app instead of choosing
            _latest = _before.After(Run, tuning);
            SaveFile.Write(_latest);
            PlayerPrefs.SetString(PendingKey, PlaytestLog.Row(Run, _latest, $"Tilt {tilt.Level + 1}", cause, _waitBefore));
            PlayerPrefs.Save();
            return _latest.lanterns;
        }

        private static void LogPendingRow()
        {
            string row = PlayerPrefs.GetString(PendingKey, "");
            if (row == "") return;
            PlaytestLog.Append(row);
            PlayerPrefs.DeleteKey(PendingKey);
            PlayerPrefs.Save();
        }

        private CanvasGroup ScreenOf(GameScreen screen) => screens[(int)screen];

        private void Show(GameScreen next)
        {
            bool wasTower = menuBackdrop.activeSelf, wasResults = Shown == GameScreen.Results;
            Shown = next;
            FillOffers();
            view.CoverPlay(next == GameScreen.Results);
            if (next == GameScreen.Results) effects.Clear();
            if (next == GameScreen.Menu) sounds.ShowMenu();
            else if (_playing) sounds.Hold(next != GameScreen.Climb);
            menuBackdrop.SetActive(next is GameScreen.Menu or GameScreen.Lanterns or GameScreen.Upgrades or GameScreen.HeadStart || next == GameScreen.Settings && !_playing);
            change.Show((RectTransform)ScreenOf(next).transform, next != GameScreen.Climb, wasTower != menuBackdrop.activeSelf || wasResults != (next == GameScreen.Results));
            foreach (GameScreen screen in Enum.GetValues(typeof(GameScreen)))
            {
                CanvasGroup group = ScreenOf(screen);
                bool front = screen == next;
                group.alpha = front || screen == GameScreen.Climb && _playing ? 1f : 0f; // the readouts stay up behind a pause
                group.blocksRaycasts = front;
                group.interactable = front && !ComesByItself(next);
            }
        }

        /// <summary>It may open under a finger that was still climbing, so its buttons wait for a moment.</summary>
        private static bool ComesByItself(GameScreen screen) => screen is GameScreen.Results or GameScreen.SecondWind;

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Back();
            if (ComesByItself(Shown) && Time.unscaledTime - _endedAt >= PanelDelay) ScreenOf(Shown).interactable = true;
            if (_playing)
            {
                if (Shown != GameScreen.Climb) return; // paused: the picture stands still too
                if (!Run.Ended) Advance();
                else if (Time.unscaledTime - _endedAt >= ResultDelay)
                {
                    SaveProgress(Run.EndCause); // he may never come back from the ad
                    Show(GameScreen.SecondWind);
                }
            }
            else if (Shown == GameScreen.Climb && Time.unscaledTime - _endedAt >= ResultDelay) Show(GameScreen.Results);

            effects.Take(_watcher.New, Run.Tower.Boss?.Name); // first, because a brazier dims the room before it is drawn
            view.Draw(Run, _unspent / ClimbRun.StepTime);
            kitchen.Draw(Run);
            stockpot.Draw(Run);
            overdue.Draw(Run);
            regulator.Draw(Run);
            hud.Draw(Run);
            sounds.Draw(Run, _watcher.New);
            effects.Draw(view.HeroAt, Run.Blaze.Y);
            view.Shake(effects.CameraShift);
            _watcher.Clear();
        }

        private void Advance()
        {
            ReadTouches();
            float steer = tilt.Steer;
            bool held = _hookTouch != NoTouch;

            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                float side = (keys.rightArrowKey.isPressed ? 1f : 0f) - (keys.leftArrowKey.isPressed ? 1f : 0f);
                if (side != 0f) steer = side;
                _pressed |= keys.spaceKey.wasPressedThisFrame;
                held |= keys.spaceKey.isPressed;
            }

            bool failed = false;
            float passed = Mathf.Min(Time.deltaTime, LongestFrame);
            float slow = Mathf.Min(passed, _slowLeft);
            _slowLeft -= slow;
            _unspent += passed - slow + slow * tuning.slowRate;
            while (_unspent >= ClimbRun.StepTime && !Run.Ended)
            {
                _unspent -= ClimbRun.StepTime;
                view.BeforeStep(Run);
                Run.Step(new ClimbInput { Steer = steer, HookPressed = _pressed, HookHeld = held });
                _pressed = false; // one tap is one press
                failed |= Run.Hero.Missed || Run.Hero.RopeBounced;
                _watcher.AfterStep(Run);
                _slowLeft = Mathf.Max(_slowLeft, Run.TakeSlow());
            }
            hookButton.Draw(Run.Hero, held, failed);
            if (!Run.Ended) return;
            if (Run.Stats.SecondWinds == 0 && offers.IsOpen(AdPlace.SecondWind, _latest))
            {
                hookButton.Rest();
                _endedAt = Time.unscaledTime; // the offer comes when the flame is out
            }
            else End(Run.EndCause);
        }

        /// <summary>
        /// The hook fires as a finger comes down on its button. Holding on swings.
        /// The newest finger counts, so a second thumb, or one that comes down before the other is up, is never lost.
        /// </summary>
        private void ReadTouches()
        {
            bool down = false;
            foreach (Touch touch in Touch.activeTouches)
            {
                if (touch.phase == TouchPhase.Began && hookButton.Covers(touch.screenPosition))
                {
                    _hookTouch = touch.touchId;
                    _pressed = true;
                    down = true;
                }
                else if (touch.touchId == _hookTouch) down = touch.inProgress;
            }
            if (!down) _hookTouch = NoTouch; // also when its end was never seen
        }
    }
}
