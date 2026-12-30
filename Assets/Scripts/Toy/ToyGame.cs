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
    public enum GameScreen { Menu, Climb, Pause, Settings, Results, Lanterns, Upgrades, SecondWind, HeadStart, Avatars, NewAvatar, Goals, HowTo }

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
        [SerializeField] private AvatarScreen avatarScreen;
        [SerializeField] private AvatarUnlock avatarUnlock;
        [SerializeField] private RewardOffers offers;
        [SerializeField] private GoalScreen goalScreen;
        [SerializeField] private HowToScreen howToScreen;
        [SerializeField] private MenuTower menuTower;
        [SerializeField] private MenuHero menuHero;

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
        [SerializeField] private Button avatarsButton;
        [SerializeField] private Button avatarsDoneButton;
        [SerializeField] private Button goalsButton;
        [SerializeField] private Button goalsDoneButton;
        [SerializeField] private Button howToButton;
        [SerializeField] private Button howToDoneButton;
        [Tooltip("On a menu button that has something new behind it.")]
        [SerializeField] private Image goalsDot;
        [SerializeField] private Image lanternsDot;
        [SerializeField] private Image upgradesDot;
        [Tooltip("Until the first run, when he has not looked there.")]
        [SerializeField] private Image howToDot;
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
        private readonly HashSet<GameScreen> _seen = new(); // since there was last something new on them
        private bool _playing;
        private bool _pressed;
        private int _hookTouch = NoTouch;
        private float _unspent;
        private float _slowLeft;
        private float _endedAt = -1f;
        private float _waitBefore;
        private bool _doubled;
        private bool _covered; // the climb behind an ended run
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
            lanternShop.Chosen += kind => Buy(_latest.With(kind, tuning));
            lanternShop.Mastered += kind => Buy(_latest.WithMastery(kind, tuning));
            upgradeShop.Chosen += kind => Buy(_latest.With(kind, tuning));
            results.ShopOpened += OpenShop;
            goalsButton.onClick.AddListener(OpenGoals);
            goalsDoneButton.onClick.AddListener(() => Show(GameScreen.Menu));
            howToButton.onClick.AddListener(OpenHowTo);
            howToDoneButton.onClick.AddListener(() => Show(GameScreen.Menu));
            avatarsButton.onClick.AddListener(OpenAvatars);
            avatarsDoneButton.onClick.AddListener(() => Show(GameScreen.Menu));
            avatarScreen.Picked += Wear;
            avatarUnlock.Closed += CloseNewAvatar;
            offers.Earned += TakeReward;
            offers.HeadStartOpened += () => Show(GameScreen.HeadStart);
            noSecondWindButton.onClick.AddListener(LetItEnd);
            noHeadStartButton.onClick.AddListener(() => Show(GameScreen.Menu));
            _latest = SaveFile.Load().CaughtUp(tuning);
            LogPendingRow(); // from a run the phone closed
            NewRun();
        }

        private void Start() // the songs are ready by now
        {
            menuBackdrop.SetActive(false); // so the first screen comes out of the dark, as the studio's video ends in black
            ShowNext();
        }

        private void OnEnable()
        {
            PixelButton.Tapped += Tap;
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
            PixelButton.Tapped -= Tap;
        }

        private void OnDestroy()
        {
            if (_raised != null) Destroy(_raised);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) LeaveApp();
        }

#if !UNITY_EDITOR // where the game often runs behind other windows
        // Android pulls its notifications over a game that still runs, without a pause.
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) LeaveApp();
        }
#endif

        private void Tap(bool works)
        {
            sounds.Tap(works);
            if (!works && GameSettings.IsOn(GameSwitch.Vibration)) Vibration.Play(Buzz.Light);
        }

        private void LeaveApp()
        {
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
            _latest = Today(); // midnight may have passed on the results
            if (Run.Ended || Run.Started) NewRun();
            _before = _latest;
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
                ShowNext();
                return;
            }
            _playing = false;
            Show(GameScreen.Menu);
        }

        private void CloseSettings() => Show(_playing ? GameScreen.Pause : GameScreen.Menu);

        private void OpenShop(GameScreen which)
        {
            _seen.Add(which);
            FillShops();
            Show(which);
        }

        private void OpenGoals()
        {
            _seen.Add(GameScreen.Goals);
            goalScreen.Open(_latest);
            Show(GameScreen.Goals);
        }

        private void OpenHowTo()
        {
            _seen.Add(GameScreen.HowTo);
            howToScreen.Open();
            Show(GameScreen.HowTo);
        }

        private void OpenAvatars()
        {
            avatarScreen.Open(_latest);
            Show(GameScreen.Avatars);
        }

        /// <summary>Not through Keep: a look changes nothing in the run that waits, and nothing behind the results.</summary>
        private void Wear(AvatarKind kind)
        {
            PlayerSave next = _latest.Wearing(kind);
            if (_playing || next == null) return;
            KeepLook(next);
            view.Wear(kind);
            avatarScreen.Fill(_latest);
        }

        private void KeepLook(PlayerSave next)
        {
            _latest = _before = next; // the run that waits must not bring the old look back
            SaveFile.Write(_latest);
        }

        private void CloseNewAvatar(bool wear)
        {
            if (Shown != GameScreen.NewAvatar || _latest.NewAvatar is not { } kind) return;
            KeepLook(_latest.WithAvatarShown());
            if (wear) Wear(kind);
            ShowNext();
        }

        /// <summary>New avatars first, one after the other. Then the results of the run, or the menu when there was none.</summary>
        private void ShowNext()
        {
            if (_latest.NewAvatar is { } kind)
            {
                avatarUnlock.Begin(kind);
                Show(GameScreen.NewAvatar);
            }
            else Show(Run.Started ? GameScreen.Results : GameScreen.Menu);
        }

        private void FillShops()
        {
            lanternShop.Fill(_latest);
            upgradeShop.Fill(_latest);
        }

        /// <param name="next">The save after a purchase or a pick. Null when he could not.</param>
        private void Buy(PlayerSave next)
        {
            int had = _latest.coins;
            Keep(next);
            if (_latest.coins < had) sounds.Sold();
        }

        private void Keep(PlayerSave next)
        {
            if (_playing || next == null) return;
            _latest = next;
            SaveFile.Write(_latest);
            NewRun(); // the run that waits still had the old things, and would save the old coins
            FillShops();
            FillOffers(); // he may own now what an ad would lend him
        }

        private void TakeReward(Reward reward)
        {
            if (reward.Place == AdPlace.SecondWind)
            {
                if (Shown != GameScreen.SecondWind || !Run.Ended) return;
                Run.Revive();
                Resume();
                return;
            }
            if (_playing || reward.Place == AdPlace.DoubleCoins && _doubled) return;
            PlayerSave next = _latest.With(reward, tuning);
            if (next == null) return;
            if (reward.Place == AdPlace.DoubleCoins)
            {
                // Not through Keep: a new run would change the wall and the song behind the results.
                _doubled = true;
                _latest = next;
                SaveFile.Write(_latest);
                results.ShowCoins(Run.Pot.Banked + reward.What);
                FillOffers();
                return;
            }
            Keep(next);
            if (reward.Place == AdPlace.HeadStart) Play();
        }

        private void FillOffers() => offers.Fill(_latest, Run.Started && !_doubled ? Run : null);

        private void LetItEnd()
        {
            End(Run.EndCause);
            ShowNext();
        }

        /// <summary>Escape, which is also Android's back button.</summary>
        private void Back()
        {
            if (offers.Watching) return; // the ad has its own way out
            if (Shown == GameScreen.Climb) Pause();
            else if (Shown == GameScreen.Pause) Resume();
            else if (Shown == GameScreen.Settings) CloseSettings();
            else if (Shown is GameScreen.Lanterns or GameScreen.Upgrades or GameScreen.HeadStart or GameScreen.Avatars or GameScreen.Goals or GameScreen.HowTo) Show(GameScreen.Menu);
            else if (Shown == GameScreen.NewAvatar) avatarUnlock.Close(false);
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
            view.Wear(_before.Worn);
            view.Begin(Run, _before.bestHeight);
            stockpot.Begin(Run);
            hud.Begin(Run, _before.bestHeight);
            effects.Clear();
            _watcher.Begin(Run);
        }

        private void End(string cause)
        {
            _playing = false;
            _endedAt = Time.unscaledTime;
            sounds.EndClimb();
            SaveProgress(cause);
            results.Fill(Run, _before, _latest);
            _seen.Remove(GameScreen.Lanterns);
            _seen.Remove(GameScreen.Upgrades);
            LogPendingRow();
            hookButton.Rest();
        }

        /// <summary>
        /// Saves the run as if it ended now.
        /// Always counted from what was saved before the run, so saving again replaces the first save.
        /// </summary>
        private void SaveProgress(string cause)
        {
            if (Run.Ended) cause = Run.EndCause; // also when he leaves the app instead of choosing
            _latest = _before.After(Run, tuning);
            SaveFile.Write(_latest);
            PlayerPrefs.SetString(PendingKey, PlaytestLog.Row(Run, _latest, $"Tilt {tilt.Level + 1}", cause, _waitBefore));
            PlayerPrefs.Save();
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
            bool wasTower = menuBackdrop.activeSelf, wasCovered = _covered;
            Shown = next;
            _covered = next == GameScreen.Results || next == GameScreen.NewAvatar && Run.Started;
            if (next == GameScreen.Menu) FillMenu();
            menuHero.gameObject.SetActive(next == GameScreen.Menu); // he would swing out from behind a panel
            FillOffers();
            view.CoverPlay(_covered);
            if (_covered) effects.Clear();
            menuBackdrop.SetActive(next is GameScreen.Menu or GameScreen.Lanterns or GameScreen.Upgrades or GameScreen.HeadStart or GameScreen.Avatars or GameScreen.Goals or GameScreen.HowTo ||
                next == GameScreen.Settings && !_playing || next == GameScreen.NewAvatar && !Run.Started);
            if (menuBackdrop.activeSelf) sounds.ShowMenu();
            else if (_playing) sounds.Hold(next != GameScreen.Climb);
            if (next == GameScreen.Results) results.Begin();
            if (next != GameScreen.HowTo) howToScreen.Close();
            change.Show((RectTransform)ScreenOf(next).transform, next != GameScreen.Climb, wasTower != menuBackdrop.activeSelf || wasCovered != _covered);
            foreach (GameScreen screen in Enum.GetValues(typeof(GameScreen)))
            {
                CanvasGroup group = ScreenOf(screen);
                bool front = screen == next;
                group.alpha = front || screen == GameScreen.Climb && _playing ? 1f : 0f; // the readouts stay up behind a pause
                group.blocksRaycasts = front;
                group.interactable = front && !ComesByItself(next);
            }
        }

        private PlayerSave Today()
        {
            PlayerSave today = _latest.ForDay(Rewards.Today, tuning);
            if (today != _latest) _seen.Remove(GameScreen.Goals);
            return today;
        }

        private void FillMenu()
        {
            PlayerSave today = Today();
            menuTower.Show(today);
            menuHero.Wear(today.Worn);
            if (today.windowsShown < today.windows.Count) today = today.WithWindowsShown();
            if (today != _latest) KeepLook(today);
            goalsDot.enabled = !_seen.Contains(GameScreen.Goals) && today.tasks.Exists(task => !task.Finished);
            lanternsDot.enabled = !_seen.Contains(GameScreen.Lanterns) && Array.Exists((LanternKind[])Enum.GetValues(typeof(LanternKind)), kind => today.CanBuy(kind, tuning) || kind == today.Carried && today.CanMaster(kind, tuning));
            howToDot.enabled = !_seen.Contains(GameScreen.HowTo) && today.runs == 0;
            upgradesDot.enabled = !_seen.Contains(GameScreen.Upgrades) && Array.Exists((UpgradeKind[])Upgrades.All, kind => today.CanBuy(kind, tuning));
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
            else if (Shown == GameScreen.Climb && Time.unscaledTime - _endedAt >= ResultDelay) ShowNext();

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
            if (offers.IsOpen(AdPlace.SecondWind, _latest, Run))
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
